---
title: "网络接口契约"
description: "GeWuYou.GFramework.Networking.Abstractions 传输层、零反射编解码器与主机席位权威契约速查。"
packages:
  - "GeWuYou.GFramework.Networking.Abstractions"
  - "GeWuYou.GFramework.Core.Abstractions"
host: "any-dotnet-netstandard21"
key_apis:
  - "IPeerTransport<TEnvelope>"
  - "IPacketCodec<TEnvelope>"
  - "IHostSeatAuthority"
  - "NetworkingConstants"
  - "PeerDisconnectReason"
difficulty: "intermediate"
---

# 网络接口 {#overview}

`GeWuYou.GFramework.Networking.Abstractions`（`netstandard2.1`）定义了与传输实现解耦的多人联机契约，供纯 C# 模拟库、自定义网络协议以及具体传输适配包（基于 Godot ENet 的 `GeWuYou.GFramework.Godot.Networking`、基于 Steam Networking Sockets/Lobbies 的 `GeWuYou.GFramework.Networking.Steam`）共同实现。

```bash
dotnet add package GeWuYou.GFramework.Networking.Abstractions
```

**包依赖**：仅依赖 `GeWuYou.GFramework.Core.Abstractions`（使断线与协议诊断事件可在引擎无关的领域层直接携带 `LocalizedMessage`）。

## 命名空间与契约地图 {#namespace-map}

### 传输与编解码（`GFramework.Networking.Abstractions.Transport`） {#transport}

| 类型 | 类别 | 职责 |
| --- | --- | --- |
| `IPeerTransport<TEnvelope>` | 接口 | 引擎无关的对等/主机-客户端传输契约，覆盖连接、发送强类型封包、轮询与断开。 |
| `IPacketCodec<TEnvelope>` | 接口 | 零反射二进制编解码器，在强类型 `TEnvelope` 消息与字节载荷之间转换。 |
| `IPeerConnectionStatus` | 接口 | 只读连接状态与对端元数据快照。 |
| `PeerConnectionState` | 枚举 | 连接生命周期状态（`Disconnected`、`Connecting`、`Connected` 等）。 |
| `PeerDisconnectReason` | 枚举 | 规范化断线原因，驱动确定的客户端提示与重连策略。 |
| `NetworkingConstants` | 静态类 | 共享协议常量（默认上限、边界与标识）。 |
| `PeerConnectedEventArgs`、`PeerDisconnectedEventArgs`、`TransportDisconnectedEventArgs` | 事件参数 | 对端与传输层生命周期通知。 |
| `PeerMessageReceivedEventArgs<TEnvelope>`、`PeerMessageDecodeFailedEventArgs`、`PeerPacketSendFailedEventArgs` | 事件参数 | 入站消息送达以及编解码/发送失败通知。 |

### 主机席位权威（`GFramework.Networking.Abstractions.Authority`） {#authority}

| 类型 | 类别 | 职责 |
| --- | --- | --- |
| `IHostSeatAuthority` | 接口 | 主机端权威契约，管理玩家席位分配、重连校验、单调序号检查与赛后确认屏障。 |
| `HostSeatRosterEntry` | 记录/结构 | 将席位与当前活跃对端标识及连接状态绑定的权威名册条目。 |
| `SeatReconnectRejectReason` | 枚举 | 主机权威拒绝某次重连请求的明确原因。 |
| `SequenceCheckOutcome` | 枚举 | 入站封包序号校验结果（接受、重复、乱序或过期）。 |
| `HostPostMatchBarrierState`、`HostPostMatchDecision`、`PostMatchConfirmationRejectReason` | 类型/枚举 | 同步赛后确认屏障，确保主机与客户端在返回大厅或再来一局前状态一致。 |

## 为何在模拟层面向 `Networking.Abstractions` 编程？ {#why-abstractions}

只要游戏同步逻辑与编解码器基于 `IPeerTransport<TEnvelope>`、`IPacketCodec<TEnvelope>` 和 `IHostSeatAuthority` 编写，同一套玩法与主机权威代码即可无缝运行在以下环境中：
- NUnit 确定性集成测试中的内存回环传输
- 局域网 / 直连 IP 场景下的 Godot ENet（`GeWuYou.GFramework.Godot.Networking`）
- 支持 NAT 穿透与好友邀请的 Steam Networking Sockets 与大厅（`GeWuYou.GFramework.Networking.Steam`）

## 相关文档 {#related}

- [联机网络与传输适配](../networking/index.md)
- [接入游戏网络同步](../best-practices/multiplayer.md)
- [抽象契约概览](./index.md)
