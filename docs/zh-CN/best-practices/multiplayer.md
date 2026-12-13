---
title: "接入游戏网络同步"
description: "基于零反射编解码器、主机席位权威、重连校验与清晰的 CQRS/EventBus 边界设计联机同步。"
packages:
  - "GeWuYou.GFramework.Networking"
  - "GeWuYou.GFramework.Networking.Abstractions"
  - "GeWuYou.GFramework.Godot.Networking"
  - "GeWuYou.GFramework.Networking.Steam"
host: "any-dotnet-or-godot"
key_apis:
  - "IPeerTransport<TEnvelope>"
  - "IPacketCodec<TEnvelope>"
  - "IHostSeatAuthority"
  - "HostSeatAuthority"
  - "GodotEnetPeerTransport"
  - "SteamPeerTransport"
difficulty: "advanced"
---

# 接入游戏网络同步 {#overview}

GFramework 将联机网络视为显式的宿主适配边界，而不是在领域模型内部隐藏隐式 RPC。纯 C# 玩法模拟继续保持确定性与可测试性，而可选的 `GeWuYou.GFramework.Networking*` 包提供可复用的主机席位权威、重连令牌校验、限流、零反射编解码器以及可插拔传输实现（Godot ENet 与 Steam）。

## 主机权威消息流 {#message-flow}

```mermaid
sequenceDiagram
    participant Client as "客户端视图 / 输入"
    participant CTrans as "IPeerTransport (客户端)"
    participant HTrans as "IPeerTransport (主机)"
    participant Auth as "IHostSeatAuthority"
    participant Domain as "CQRS / 领域规则 (主机)"
    participant Views as "本地 EventBus / 快照"

    Client->>CTrans: "发送版本化输入封包"
    CTrans->>HTrans: "经 IPacketCodec 编码的二进制载荷"
    HTrans->>Auth: "校验对端身份、席位与单调序号"
    Auth-->>Domain: "分发已授权命令"
    Domain->>Views: "提交权威状态并发布本地事件"
    Domain->>HTrans: "广播权威状态增量 / 快照"
    HTrans->>CTrans: "向各客户端投递快照"
    CTrans->>Client: "应用快照并刷新本地视图"
```

## 核心职责边界 {#boundaries}

| 职责 | 归属位置 | 原因 |
| --- | --- | --- |
| 线协议与二进制编解码 | 显式实现 `IPacketCodec<TEnvelope>` | 零运行时反射、受控的载荷大小上限与版本化协议头。 |
| 传输生命周期（连接/轮询/发送/断线） | `IPeerTransport<TEnvelope>`（`GodotEnetPeerTransport`、`SteamPeerTransport` 或内存回环替身） | 同一套玩法逻辑无缝运行在局域网、Steam 大厅与确定性单元测试中。 |
| 席位归属、重连令牌、序号检查与限流 | `IHostSeatAuthority` / `HostSeatAuthority` 与 `PeerSeatRateLimiter` | 防止身份冒用、重复/乱序重放包，以及重连与赛后切换竞态。 |
| 进程内用例编排 | 进程内 [CQRS 管道](../core/cqrs.md) | 保持鉴权、校验与领域执行显式清晰；不要把内部 CQRS 请求盲目自动广播到网络。 |
| 本地表现层更新 | [同步事件总线](../core/events.md) 或只读状态快照 | 视图只在权威状态提交后响应变化，不直接篡改共享对局状态。 |

## 协议与安全检查清单 {#protocol-checklist}

1. **为每个线协议封包标注版本号**：握手时携带协议版本常量（`NetworkingConstants` + 游戏自定义协议版本），不兼容构建立即以本地化断线原因快速拒绝。
2. **在主机端校验每一条远端消息**：
   - 验证发送对端确实拥有其声明的席位（`IHostSeatAuthority`）。
   - 执行单调序号检查（`SequenceCheckOutcome`），丢弃重复或过期重放包。
   - 启用单对端限流（`PeerSeatRateLimiter`），并在 `IPacketCodec<TEnvelope>` 中强制校验载荷长度边界。
   - 在主机领域规则中校验回合归属、冷却与资源消耗等前置条件——永不信任客户端上报的结算结果。
3. **预先设计重连与赛后确认屏障**：
   - 通过 `HostSeatAuthority` 签发加密重连令牌，让短时掉线的客户端安全取回原席位。
   - 使用主机赛后确认屏障（`HostPostMatchBarrierState`）协调“再来一局”或“返回大厅”，避免对端状态分叉。
4. **区分确定性模拟测试与真实传输冒烟测试**：
   - 使用内存回环传输（`LoopbackSteamPlatform` / Mock `IPeerTransport<TEnvelope>`）在 NUnit 中高速验证规则与权威逻辑。
   - 发布前借助[开发工具集](../tools/index.md)中的 `test_runners` 运行双进程无头联机冒烟测试，验证真实 Godot ENet 套接字收发。

::: warning 将传输回调切回游戏主线程
如果底层传输或 Steam 回调可能在 Godot 主循环之外触发，请通过 `IGameDispatcher` 切回主线程（或在 `_Process` / `_PhysicsProcess` 中显式轮询传输层），保证玩法状态与场景树访问始终单线程无竞态。
:::

## 相关文档 {#related}

- [联机网络与传输适配](../networking/index.md)
- [网络接口契约](../abstractions/networking-abstractions.md)
- [CQRS 请求、通知与流](../core/cqrs.md)
- [同步事件总线](../core/events.md)
