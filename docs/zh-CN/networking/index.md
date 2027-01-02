---
title: "网络"
description: "按需组合零反射报文编解码、主机席位权威、客户端重连协调、Godot ENet 局域网传输以及 Steamworks 大厅与 SDR 对等通信。"
packages: ["GeWuYou.GFramework.Networking.Abstractions", "GeWuYou.GFramework.Networking", "GeWuYou.GFramework.Godot.Networking", "GeWuYou.GFramework.Networking.Steam"]
host: ".NET 10; Godot 4.8 (.NET 10)"
key_apis: ["IPeerTransport<TEnvelope>", "IPeerBroadcastReport<TEnvelope>", "IPeerTransportDiagnostics", "IPacketCodec<TEnvelope>", "IPeerConnectionStatus", "HostSeatAuthority", "PeerSeatRateLimiter", "SeatCommandSequenceGuard<TVerdict>", "PeerHeartbeatMonitor", "AutoReconnectPolicy", "PeerBackpressureController", "JsonPacketCodec<TEnvelope>", "CompressedPacketCodec<TEnvelope>", "InMemoryPeerTransportHub<TEnvelope>", "PeerReconnectCoordinator", "ReconnectGraceWindow", "AuthoritativePeerReplicationTracker", "GodotEnetPeerTransport<TEnvelope>", "GodotLanDiscovery<TBeacon>", "SteamPeerTransport<TEnvelope>", "SteamworksPlatform", "LoopbackSteamPlatform", "ISteamUgcClient", "LoopbackDirectoryUgcClient"]
difficulty: "advanced"
---

# 网络 {#overview}

很多游戏在做到联机阶段时都会踩同一个坑：一开始把 `SceneTree.Multiplayer` 或 Steamworks SDK 直接写进角色脚本和战斗逻辑里，等你想给多人玩法写自动化测试时，发现必须同时拉起两个游戏窗口；等你想同时支持「局域网直连」和「Steam 好友邀请」时，又不得不把收发逻辑和权限判断重写一遍。

GFramework 把联机网络设计为四个完全独立的可选包——单机项目与既有 `Core`、`Game`、`Godot` 消费者不会引入任何传递性网络依赖。所有传输层都实现同一套轮询驱动契约 `IPeerTransport<TEnvelope>` 并共享 `IPacketCodec<TEnvelope>`，你可以先在纯内存里把联机规则测通，再无缝切换到 Godot ENet 局域网或 Steamworks SDR 中继，业务协议代码一行不用改。

```mermaid
flowchart TD
    Abs["GeWuYou.GFramework.Networking.Abstractions (net10.0)"]
    CoreNet["GeWuYou.GFramework.Networking (net10.0)"]
    GodotNet["GeWuYou.GFramework.Godot.Networking (net10.0)"]
    SteamNet["GeWuYou.GFramework.Networking.Steam (net10.0)"]

    Abs --> CoreNet
    Abs --> GodotNet
    Abs --> SteamNet

    CoreNet --> Auth["HostSeatAuthority / 限频 / 防重放 / 重连协调 / 复制追踪"]
    CoreNet --> Codec["JsonPacketCodec / DelegatePacketCodec / CompressedPacketCodec / 内存环回"]
    GodotNet --> Enet["GodotEnetPeerTransport (独立 ENetMultiplayerPeer)"]
    GodotNet --> Lan["GodotLanDiscovery (UDP 局域网信标发现)"]
    SteamNet --> SteamProd["SteamPeerTransport + SteamworksPlatform + Cloud / 成就 / Rich Presence"]
    SteamNet --> SteamLoop["LoopbackSteamPlatform + LoopbackSteamSocketsBackend"]
```

| NuGet 包 | 目标框架 | 职责 |
| --- | --- | --- |
| `GeWuYou.GFramework.Networking.Abstractions` | `net10.0` | 传输与权威契约：`IPeerTransport<TEnvelope>`、`IPeerBroadcastReport<TEnvelope>`、`IPeerTransportDiagnostics`、`IPacketCodec<TEnvelope>`、`IPeerConnectionStatus`、`IHostSeatAuthority`、断连原因与事件参数 |
| `GeWuYou.GFramework.Networking` | `net10.0` | 主机权威、可靠性与编解码：`HostSeatAuthority`、`PeerSeatRateLimiter`、`SeatCommandSequenceGuard<TVerdict>`、`PeerHeartbeatMonitor`、`AutoReconnectPolicy`、`PeerBackpressureController`、`ReconnectGraceWindow`、`PeerReconnectCoordinator`、`AuthoritativePeerReplicationTracker`、编解码器与 `InMemoryPeerTransportHub<TEnvelope>` |
| `GeWuYou.GFramework.Godot.Networking` | `net10.0` | Godot 局域网传输：隔离的 `GodotEnetPeerTransport<TEnvelope>`、`GodotEnetTransportOptions` 与 UDP 信标发现 `GodotLanDiscovery<TBeacon>` |
| `GeWuYou.GFramework.Networking.Steam` | `net10.0` | 引擎无关 Steam 运行时：`SteamPeerTransport<TEnvelope>`、`ISteamPlatform`、`SteamworksPlatform`、`LoopbackSteamPlatform`、`NullSteamPlatform`、`SteamCloudStorage`、`ISteamUgcClient`（`SteamworksUgcClient` / `LoopbackDirectoryUgcClient`）与 SDR/Rich Presence 助手 |

## 何时使用与何时不必使用 {#when-to-use}

在安装这些包之前，先确认它们是否贴合你项目的联机形态：

- **适合使用**：
  - 2–32 人的合作闯关、回合制、卡牌、局域网/好友房联机，希望采用清晰的**主机权威（Host-Authoritative）**架构；
  - 需要同时支持局域网 ENet 与 Steam 联机，或者希望在纯 C# 单元测试中确定性验证断线重连、包重放与席位切换；
  - 希望保持玩法模拟与 Godot `SceneTree` 解耦，且协议层零反射、适配 NativeAOT。
- **不必使用**：
  - **纯单机游戏**（即便只需要 Steam 成就或 Steam Cloud，也只需按需单独引用 `GeWuYou.GFramework.Networking.Steam` 的平台能力，不必引入整套多人同步）；
  - **超大规模 MMO 或需要自定义专服集群/状态分片的实时竞技后端**，这类场景更适合专用服务器框架；
  - **48 小时 Game Jam 原型**，如果你只打算靠 Godot 原生 `MultiplayerSpawner` 和 `[Rpc]` 同步几个节点位置，直接用引擎内置方案会更快。

## 选择你的传输层 {#choosing-transport}

所有传输层对外暴露的都是 `IPeerTransport<TEnvelope>`，你可以按开发阶段与发行渠道自由组合：

| 传输实现 | 所属包 | 适用场景 | 核心特点 |
| --- | --- | --- | --- |
| `InMemoryPeerTransportHub<TEnvelope>` | `Networking` | 单元测试、无头规则验证、确定性重放 | 零套接字、纯内存直连、支持 `InjectRawPacket` 注入畸形包 |
| `GodotEnetPeerTransport<TEnvelope>` | `Godot.Networking` | 局域网联机、直连 IP、脱离 Steam 的独立发行版 | 独立 `ENetMultiplayerPeer`（不改 `SceneTree.Multiplayer`）、超 MTU 自动可靠升级、配套 `GodotLanDiscovery<TBeacon>` |
| `SteamPeerTransport<TEnvelope>` | `Networking.Steam` | Steam 互联网联机、好友邀请、跨 NAT 穿透 | 基于 Valve SDR 中继、零 `GodotSharp` 依赖、配套 `LoopbackSteamPlatform` 无客户端回归测试 |

::: tip 推荐的演进路线
1. 先只引用 `Networking.Abstractions` 与 `Networking`，在 `InMemoryPeerTransportHub<TEnvelope>` 上把指令鉴权、快照同步和断线重连写成确定性测试；
2. 接入 `Godot.Networking`，用 `GodotEnetPeerTransport<TEnvelope>` 和 `GodotLanDiscovery<TBeacon>` 跑通本地局域网双开；
3. 准备上架 Steam 时再接入 `Networking.Steam`，把传输层替换为 `SteamPeerTransport<TEnvelope>`，业务协议与主机权威代码无需改动。
:::

## 零反射报文编解码与内存环回 {#codec-and-loopback}

联机协议最忌讳在热路径上走反射序列化，也最忌讳被一个畸形超大包直接炸穿主循环。GFramework 用 `IPacketCodec<TEnvelope>` 把编码、体积上限与结构校验统一收口：

- `JsonPacketCodec<TEnvelope>` 接收 System.Text.Json 源生成的 `JsonTypeInfo<TEnvelope>`，全程零反射，可配置 `maxPayloadBytes` 与自定义业务校验器；
- 需要自定义紧凑二进制帧格式时，可用 `DelegatePacketCodec<TEnvelope>` 接入你自己的读写委托；
- 同步大型权威状态快照时，用 `CompressedPacketCodec<TEnvelope>` 包裹内层编解码器，自动获得透明 Brotli 压缩（小包直通）与解压炸弹上限守卫；
- 编码超限或底层拒绝发送时，所有传输都会触发 `PacketSendFailed` 事件并返回结构化的 `PeerSendResult`，不会用未处理异常中断主循环。

下面这段纯 C# 代码不依赖 Godot 也不依赖 Steam，就能跑通“压缩编解码 + 内存环回主机/客机收发 + 逐目标广播结果”：

```csharp
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;
using GFramework.Networking.Transport;

public static class LoopbackQuickStart
{
    public static void Run()
    {
        var innerCodec = new JsonPacketCodec<MatchEnvelope>(
            MatchJsonContext.Default.MatchEnvelope,
            maxPayloadBytes: 4 * 1024 * 1024);
        var codec = new CompressedPacketCodec<MatchEnvelope>(
            innerCodec,
            maxWirePayloadBytes: 256 * 1024,
            maxUncompressedBytes: 4 * 1024 * 1024);

        var hub = new InMemoryPeerTransportHub<MatchEnvelope>(codec);
        using var host = hub.CreateHost(maxClients: 3, port: 7788);
        using var client = hub.CreateClient("127.0.0.1", port: 7788);

        host.PacketSendFailed += (_, e) =>
            Console.WriteLine($"Send failed: peer={e.TargetPeerId} error={e.ErrorCode}");
        client.MessageReceived += (_, e) =>
            Console.WriteLine($"Client received: kind={e.Envelope.Kind} tick={e.Envelope.Tick}");

        // 轮询一次完成建连握手
        host.Poll();
        client.Poll();

        // 主机可复用 outcomes 列表收集逐对等体提交结果
        var outcomes = new List<PeerSendOutcome>();
        var snapshot = new MatchEnvelope("snapshot", Tick: 1);
        if (host is IPeerBroadcastReport<MatchEnvelope> reporter)
        {
            reporter.TryBroadcast(snapshot, outcomes, reliable: true);
        }

        client.Poll();
    }
}

public sealed record MatchEnvelope(string Kind, long Tick);

[JsonSerializable(typeof(MatchEnvelope))]
internal partial class MatchJsonContext : JsonSerializerContext;
```

关于 `DelegatePacketCodec<TEnvelope>`、压缩帧头约定与 `AuthoritativePeerReplicationTracker` 增量同步配合方式，请参阅[主机席位权威、编解码与状态同步](./authority.md#codecs)。

## 主机席位权威与重连概览 {#authority}

只要联机游戏存在远程客户端，就有一条铁律：**永远不要相信客户端在报文体里自报的 `playerId` 或 `seat`**。真正可信的只有传输层投递出来的 `senderPeerId`。

`HostSeatAuthority` 帮你把受信任的 `senderPeerId` 映射到 1 起始权威席位（`1` 固定为主机，`2..MaxSeats` 分配给远程客机），并在对局生命周期内统一守住三条防线：

1. **席位绑定与重连令牌**：`BeginMatch()` 会为在线远程席位签发密码学随机重连令牌（使用 `RandomNumberGenerator` 与常量时间比对）；对局中意外断线的席位在吊销令牌或对局结束前会被锁定，不会被新连入的玩家抢占。
2. **入口节流与防重放**：配合 `PeerSeatRateLimiter`（按席位冷却限频）和 `SeatCommandSequenceGuard<TVerdict>`（严格递增指令序号 + 幂等裁决缓存），阻止高频刷包和重复施法。
3. **重连宽限期与战后确认屏障**：主机用 `ReconnectGraceWindow` 管理掉线倒计时，客户端用 `PeerReconnectCoordinator` 推进“重连 → 握手 → 恢复快照”状态机，战后则通过 `SetPostMatchConfirmation` 协调全员确认。

```csharp
using GFramework.Networking.Abstractions.Authority;
using GFramework.Networking.Authority;

public static class AuthorityQuickPreview
{
    public static void Run()
    {
        var authority = new HostSeatAuthority(new HostSeatAuthorityOptions
        {
            MaxSeats = 4,
            MaxSupportedSeats = 4
        });

        if (authority.TryAttachRemotePeer(peerId: 2, out var seat))
        {
            var generation = authority.BeginMatch();
            var token = authority.GetReconnectToken(seat);

            // 模拟客机意外断线（voluntaryLeave: false 保留令牌与席位）
            authority.DetachRemotePeer(peerId: 2, out _, voluntaryLeave: false);

            // 客机使用新 peerId 凭令牌认领原席位
            if (authority.TryReconnectRemotePeer(
                    newPeerId: 7,
                    token,
                    matchEnded: false,
                    out var reclaimedSeat,
                    out var rejectReason))
            {
                var decision = authority.SetPostMatchConfirmation(
                    senderPeerId: 7,
                    generation,
                    confirmed: true,
                    matchEnded: true);
            }
        }
    }
}
```

完整的主机权威用法、限频与防重放示例、重连状态机与复制追踪详见[主机席位权威、编解码与状态同步](./authority.md)。

## 常见踩坑 {#common-pitfalls}

- **忘记按帧调用 `Poll(delta)`**：所有传输实现都是显式轮询驱动的——如果不每帧调用 `Poll`，连接成功、收到报文、断连排空和建连超时都不会触发。
- **以为发送超限会抛异常而忽略 `PacketSendFailed`**：当报文体积超过 `MaxPayloadBytes` 或底层缓冲区满时，`Send` / `TrySend` 不会炸掉你的主循环，而是同步触发 `PacketSendFailed` 并返回 `PeerSendResult.Succeeded == false`。务必订阅该事件打日志或回退全量同步。
- **把 ENet 或 Steam 类型直接渗透到核心玩法层**：玩法模拟与领域规则应只依赖 `IPeerTransport<TEnvelope>`、`IPacketCodec<TEnvelope>` 和 `IHostSeatAuthority`，否则后续切换传输或写纯 C# 联机测试都会非常痛苦。

## 下一步 {#next-steps}

按你当前正在落地的模块，继续阅读对应的专题手册：

<NextStepCards :columns="2" :items='[
  {"title": "主机席位权威、编解码与状态同步", "description": "深入 HostSeatAuthority、限频与防重放、重连协调、零反射压缩编解码与权威复制追踪。", "href": "/networking/authority", "badge": "核心机制"},
  {"title": "Godot ENet 与局域网发现", "description": "在 Godot 4 中接入隔离的 ENet 传输与零配置 UDP 局域网房间广播发现。", "href": "/networking/enet-lan", "badge": "Godot / LAN"},
  {"title": "Steam 联机、大厅与平台能力", "description": "完整接入 Steamworks SDR、大厅聊天与成员事件、Steam Cloud、成就统计与 Rich Presence。", "href": "/networking/steam", "badge": "Steam"},
  {"title": "接入游戏网络同步", "description": "了解主机权威同步、CQRS/EventBus 职责边界与协议安全检查清单。", "href": "/best-practices/multiplayer", "badge": "架构实践"}
]' />
