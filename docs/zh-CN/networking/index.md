---
title: "网络"
description: "按需组合独立可选的主机席位权威、零反射报文编解码、客户端重连协调、Godot ENet 与局域网发现以及 Steamworks 对等传输。"
packages: ["GeWuYou.GFramework.Networking.Abstractions", "GeWuYou.GFramework.Networking", "GeWuYou.GFramework.Godot.Networking", "GeWuYou.GFramework.Networking.Steam"]
host: ".NET 8/9/10; Godot 4.8 (.NET 10)"
key_apis: ["IPeerTransport<TEnvelope>", "IPeerBroadcastReport<TEnvelope>", "IPacketCodec<TEnvelope>", "IPeerConnectionStatus", "HostSeatAuthority", "PeerSeatRateLimiter", "SeatCommandSequenceGuard<TVerdict>", "JsonPacketCodec<TEnvelope>", "CompressedPacketCodec<TEnvelope>", "InMemoryPeerTransportHub<TEnvelope>", "PeerReconnectCoordinator", "ReconnectGraceWindow", "GodotEnetPeerTransport<TEnvelope>", "GodotLanDiscovery<TBeacon>", "SteamPeerTransport<TEnvelope>", "SteamPeerTransportOptions", "SteamworksPlatform", "SteamworksNativeResolver", "LoopbackSteamPlatform", "ISteamRemoteStorage", "SteamCloudStorage", "SteamRichPresenceHelper", "SteamRelayNetworkStatus", "SteamRelayNetworkHelper"]
difficulty: "advanced"
---

# 网络 {#overview}

GFramework 将联机网络能力拆分为四个独立可选包，单机项目与既有 `Core`、`Game`、`Godot` 消费者不会引入任何传递性网络依赖。所有传输适配器均实现统一的轮询驱动契约 `IPeerTransport<TEnvelope>` 并复用同一套 `IPacketCodec<TEnvelope>`，可在纯内存环回测试、Godot ENet 直连/局域网与 Steamworks SDR 大厅之间无缝切换，无需重写业务协议。

```mermaid
flowchart TD
    Abs["GeWuYou.GFramework.Networking.Abstractions (netstandard2.1)"]
    CoreNet["GeWuYou.GFramework.Networking (net8.0/9.0/10.0)"]
    GodotNet["GeWuYou.GFramework.Godot.Networking (net10.0)"]
    SteamNet["GeWuYou.GFramework.Networking.Steam (net8.0/9.0/10.0)"]

    Abs --> CoreNet
    Abs --> GodotNet
    Abs --> SteamNet

    CoreNet --> Auth["HostSeatAuthority / RateLimiter / SequenceGuard / 重连协调"]
    CoreNet --> Codec["JsonPacketCodec / DelegatePacketCodec / InMemoryPeerTransportHub"]
    GodotNet --> Enet["GodotEnetPeerTransport (独立 ENetMultiplayerPeer)"]
    GodotNet --> Lan["GodotLanDiscovery (UDP 局域网信标广播与发现)"]
    SteamNet --> SteamProd["SteamPeerTransport + SteamworksPlatform + SteamworksNativeResolver"]
    SteamNet --> SteamLoop["LoopbackSteamPlatform + LoopbackSteamSocketsBackend"]
```

| NuGet 包 | 目标框架 | 职责 |
| --- | --- | --- |
| `GeWuYou.GFramework.Networking.Abstractions` | `netstandard2.1` | `IPeerTransport<TEnvelope>`、`IPeerBroadcastReport<TEnvelope>`、`IPacketCodec<TEnvelope>`、`IPeerConnectionStatus`、`IHostSeatAuthority`、断连原因与事件参数 |
| `GeWuYou.GFramework.Networking` | `net8.0;net9.0;net10.0` | `HostSeatAuthority`、`PeerSeatRateLimiter`、`SeatCommandSequenceGuard<TVerdict>`、`ReconnectGraceWindow`、`PeerReconnectCoordinator`、`JsonPacketCodec<TEnvelope>`、`DelegatePacketCodec<TEnvelope>`、`CompressedPacketCodec<TEnvelope>`、`InMemoryPeerTransportHub<TEnvelope>` |
| `GeWuYou.GFramework.Godot.Networking` | `net10.0` | `GodotEnetPeerTransport<TEnvelope>`、`GodotEnetTransportOptions`、`IGodotEnetPeerBackend` 与局域网 UDP 发现 `GodotLanDiscovery<TBeacon>` |
| `GeWuYou.GFramework.Networking.Steam` | `net8.0;net9.0;net10.0` | `SteamPeerTransport<TEnvelope>`、`ISteamPlatform`、`SteamworksPlatform`、`SteamworksNativeResolver` 与纯 .NET 本机回环测试运行时 `LoopbackSteamPlatform` |

## 主机席位权威 {#authority}

在权威主机侧使用 `HostSeatAuthority`，将受信任的传输对等体标识绑定到 1 起始席位（`1` 固定为主机，`2..MaxSeats` 分配给远程客机），在 `BeginMatch` 时签发密码学随机重连令牌，校验离线席位认领，并按单调递增的对局代数协调战后全员确认屏障。

- 严禁采信客户端报文内自报的玩家或席位字段：所有远程命令都应通过 `TryGetSeatForPeer(senderPeerId, out var seat)` 从受信任的传输对等体标识反查权威席位。
- 对局进行期间，仍保留断线重连令牌的离线席位仅允许通过 `TryReconnectRemotePeer` 凭令牌认领，在主动离开吊销令牌或对局结束前不会被 `TryAttachRemotePeer` / `TryAttachRemotePeerToSeat` 分配给新连接。
- 配合 `PeerSeatRateLimiter`（按席位冷却限频，兼容时钟回拨）与 `SeatCommandSequenceGuard<TVerdict>`（按席位单调递增命令序号防重放，支持幂等裁决缓存）保护主机命令入口。

```csharp
using GFramework.Networking.Abstractions.Authority;
using GFramework.Networking.Authority;

var authority = new HostSeatAuthority(maxSeats: 4, maxSupportedSeats: 4);
if (authority.TryAttachRemotePeer(peerId: 2, out var seat))
{
    var generation = authority.BeginMatch();
    var token = authority.GetReconnectToken(seat);

    authority.DetachRemotePeer(peerId: 2, out _, voluntaryLeave: false);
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
```

## 报文编解码与内存环回测试 {#codec-and-loopback}

使用 `JsonPacketCodec<TEnvelope>` 配合源生成的 `JsonTypeInfo<TEnvelope>` 实现零反射编解码、最大报文体积拦截与可选结构校验（需要自定义二进制格式时可使用 `DelegatePacketCodec<TEnvelope>`）；对大型权威状态快照，可外包 `CompressedPacketCodec<TEnvelope>` 启用透明 Brotli 压缩（含小包直通阈值与解压炸弹上限守卫）。所有传输均通过 `IPacketCodec<TEnvelope>.TryEncode` 编码，超限或发送被拒时统一触发 `IPeerTransport<TEnvelope>.PacketSendFailed` 而不会以未处理异常打断主循环；配合 `InMemoryPeerTransportHub<TEnvelope>` 可在不启动 Godot 或 Steam 的纯 C# 环境中确定性地测试主机与多客机联机闭环。

```csharp
using System.Text.Json.Serialization;
using GFramework.Networking.Codec;
using GFramework.Networking.Transport;

var innerCodec = new JsonPacketCodec<MyEnvelope>(
    MyJsonContext.Default.MyEnvelope,
    maxPayloadBytes: 4 * 1024 * 1024);
var codec = new CompressedPacketCodec<MyEnvelope>(
    innerCodec,
    maxWirePayloadBytes: 256 * 1024,
    maxUncompressedBytes: 4 * 1024 * 1024);

var hub = new InMemoryPeerTransportHub<MyEnvelope>(codec);
using var host = hub.CreateHost(maxClients: 3, port: 7788);
using var client = hub.CreateClient("127.0.0.1", port: 7788);
host.PacketSendFailed += (_, e) => Console.WriteLine($"Send failed: peer={e.TargetPeerId} error={e.ErrorCode}");
host.Poll();
client.Poll();
```

## 主机广播的逐目标结果 {#broadcast-outcomes}

内存环回、Godot ENet 和 Steam 传输均实现可选的 `IPeerBroadcastReport<TEnvelope>`。主机一次编码，逐个向已连接的对等体提交报文。需要根据提交结果更新每个对等体的发送状态时，可复用列表接收逐目标结果。

```csharp
using System.Collections.Generic;
using GFramework.Networking.Abstractions.Transport;

// 在主机创建时分配一次。
var outcomes = new List<PeerSendOutcome>();
if (transport is IPeerBroadcastReport<MyEnvelope> reporter)
{
    reporter.TryBroadcast(envelope, outcomes, reliable: true);
    foreach (var outcome in outcomes)
    {
        if (outcome.Succeeded)
        {
            RecordLocalSubmission(outcome.PeerId);
        }
    }
}
```

每次调用先清空列表，再写入实际提交过的对等体及其结果。编码失败、没有目标或传输未激活时，汇总结果记录原因，列表为空。广播途中被跳过的对等体不会出现在列表中。提交成功只表示本地传输接受报文，应用层仍需用自己的协议判断远端确认。

调用方负责持有结果列表。若在 `PacketSendFailed` 回调中再次发起广播，请为嵌套调用提供独立列表。只需汇总结果或使用未提供逐目标能力的自定义传输时，可继续使用 `IPeerTransport<TEnvelope>.TrySend`。既有失败事件仍可用于诊断。

## Godot ENet 传输适配 {#godot-enet}

`GodotEnetPeerTransport<TEnvelope>` 自主管理独立的 `ENetMultiplayerPeer`，绝不篡改 `SceneTree.Multiplayer`：

- 超过 `ReliableUpgradeThresholdBytes`（默认 `1200` 字节）的不可靠报文会自动升级为可靠有序信道。
- 可通过 `MaxPacketsPerPoll`（默认 `256`，显式设为 `0` 时不限制）限制单次 `Poll` 最多派发的入站报文数，防止单帧尖峰卡顿与洪泛攻击。
- 客户端在断连帧会先排空已到达报文再触发 `Disconnected`，确保主机最后发出的可靠终止通知不被吞掉。
- 实现 `IPeerConnectionStatus`，在轮询观察到连通或失败前 `IsConnecting` 保持为真。

```csharp
using GFramework.Godot.Networking.Enet;
using GFramework.Networking.Abstractions.Transport;
using Godot;

public partial class CoopNetworkNode : Node
{
    private GodotEnetPeerTransport<MyEnvelope>? _transport;

    public bool StartHosting(IPacketCodec<MyEnvelope> codec)
    {
        _transport?.Dispose();
        _transport = new GodotEnetPeerTransport<MyEnvelope>(
            codec,
            new GodotEnetTransportOptions
            {
                ConnectTimeoutSeconds = 8.0,
                ReliableUpgradeThresholdBytes = 1200
            });

        Error startError = _transport.StartHost(port: 7788, maxClients: 3);
        if (startError != Error.Ok)
        {
            _transport.Dispose();
            _transport = null;
            return false;
        }

        return true;
    }

    public override void _Process(double delta)
    {
        _transport?.Poll(delta);
    }

    public override void _ExitTree()
    {
        _transport?.Dispose();
        _transport = null;
    }
}
```

::: warning 切勿篡改 `SceneTree.Multiplayer` 或遗漏轮询
`GodotEnetPeerTransport<TEnvelope>` 刻意隔离管理自有的 `ENetMultiplayerPeer`，请勿将其挂载到 `GetTree().Multiplayer`。必须在主循环每帧调用 `_transport.Poll(delta)`，以确保建连超时、入站派发与断连排空按确定性顺序推进。
:::

## 客户端重连 {#reconnection}

`IPeerTransport<TEnvelope>` 保留原有接口，ENet、内存环回与 Steam 传输均额外实现了 `IPeerConnectionStatus`（`PeerConnectionState` 区分 `Idle`、`Listening`、`Connecting`、`Connected`、`Disconnected`、`Disposed`，并提供 `CanReconnect`）。`CanReconnect` 只表示底层允许尝试（未激活且保留历史端点的客机），业务层仍须确认重连凭证、房间与席位资格；`IsConnecting` 在底层传输连通后即结束，随后仍需完成应用协议握手与状态恢复。

```mermaid
stateDiagram-v2
    [*] --> Connected: 已进入房间
    Connected --> Disconnected: Disconnect()
    Disconnected --> Connecting: TryStart(connect, status)
    Failed --> Connecting: TryStart(connect, status)
    Connecting --> AwaitingHandshake: OnConnected(attempt)
    AwaitingHandshake --> Restoring: BeginRestore(attempt)
    Restoring --> Connected: Complete(attempt)
    Connecting --> Failed: Fail(attempt) / Advance 超时
    AwaitingHandshake --> Failed: Fail(attempt) / Advance 超时
    Restoring --> Failed: Fail(attempt) / Advance 超时
    Connected --> Stopped: Stop()
    Disconnected --> Stopped: Stop()
    Failed --> Stopped: Stop()
    Stopped --> [*]
```

在已进入房间的客户端持有一个 `GFramework.Networking.Transport.PeerReconnectCoordinator`。确认当前连接意外断开后调用 `Disconnect()`；玩家选择重试时，在连接委托内订阅事件、捕获本次尝试编号 `session.Attempt`，再调用传输的 `TryReconnect()`：

```csharp
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Transport;

static bool Reconnect<T>(
    PeerReconnectCoordinator session,
    IPeerTransport<T> transport,
    Action<long> attach)
{
    return session.TryStart(() =>
    {
        attach(session.Attempt);
        return transport.TryReconnect();
    }, transport as IPeerConnectionStatus);
}
```

- 只在 `OnConnected(attempt)` 首次返回 `true` 时发送重连握手。收到预期主机的响应后，先检查协议与凭证，再以 `BeginRestore(attempt)` 的返回值决定是否应用快照，恢复成功后调用 `Complete(attempt)`。
- 在轮询线程用 `Advance(deltaSeconds)` 推进连接、握手与恢复共用的超时预算（默认 `15` 秒），到期仅返回一次 `true`。连接委托异常会向上传播；握手被拒或恢复失败时调用 `Fail(attempt)`。手动重试前应先解除旧事件订阅并关闭旧连接。
- 在异步回调里必须使用订阅时捕获的 `attempt`，不可读取当前的 `session.Attempt` 代替。编号仅用于隔离本地尝试，不能验证网络消息来源。永久离开会话时调用 `Stop()` 并释放传输。协调器不订阅事件、不发送报文，也不自动重试。

主机可为每个席位持有一个 `GFramework.Networking.Authority.ReconnectGraceWindow`：掉线时调用 `Start(seat, seconds)`（席位从 `1` 开始），重连凭证经主机验证后调用 `Cancel(seat)`，在主机轮询中推进 `Advance(deltaSeconds)`（仅到期当次返回 `true`），换局时调用 `Reset()`。等待期间是否暂停、何时结算以及各席位时限由游戏决定。

## 局域网房间自动发现 {#lan-discovery}

`GFramework.Godot.Networking.Lan` 提供泛型 UDP 广播发现服务 `GodotLanDiscovery<TBeacon>`，复用 `IPacketCodec<TBeacon>`（如 `JsonPacketCodec<TBeacon>`）对应用自定义的房间信标载荷进行零反射编解码：

- 主机侧调用 `StartHostBroadcast(beaconProvider)` 按 `LanDiscoveryOptions.BroadcastIntervalSeconds`（默认 `1.5` 秒、端口 `7789`、魔数 `"GFRAMEWORK_LAN_V1"`）周期性广播带魔数前缀的 UDP 报文。
- 客机侧调用 `StartClientListen(roomKeySelector)` 接收并按 `RoomTimeoutSeconds`（默认 `4.5` 秒）自动淘汰超时房间，活跃列表变更时触发 `RoomsChanged`。
- 可通过 `GetPreferredLanIpv4Addresses()` / `LanAddressResolver.SelectPreferredIpv4Addresses` 按私网网段优先级（`192.168.*` > `10.*` > `172.16-31.*` > `127.0.0.1`）列出本机局域网地址。
- 当操作系统禁用广播、端口被占用或 `LanDiscoveryOptions.Disabled = true` 时静默降级返回 `false`，不影响手动直连；单元测试可注入 `IGodotUdpDiscoveryBackend`。

## Steam 对等传输与大厅平台 {#steam-transport}

`GeWuYou.GFramework.Networking.Steam` 提供引擎无关的 Steamworks 联机传输与大厅管理实现，不依赖 `GodotSharp`：

- `SteamPeerTransport<TEnvelope>` 实现 `IPeerTransport<TEnvelope>` 与 `IPeerConnectionStatus`，通过 `IPacketCodec<TEnvelope>` 复用同一套业务协议编解码。`Close()` 仅关闭活跃套接字以支持断线重连宽限窗口，保留客机重连目标与大厅归属；`Dispose()` 才触发关联大厅退房并释放底层后端。可通过 `SteamPeerTransportOptions` 配置可选的 Valve SDR 发送缓冲区、速率上限与连接超时（`SendBufferSizeBytes`、`SendRateMinBytesPerSecond`、`SendRateMaxBytesPerSecond`、`TimeoutInitialMs`、`TimeoutConnectedMs`），通过 `TryGetPeerDiagnostics(peerId, out SteamConnectionDiagnostics)` 查询底层 SDR 实时可靠队列积压、延迟、吞吐与链路质量，通过 `TryGetPeerSteamId(int peerId, out ulong steamId)` 查询已连接对等体的非零 64 位 SteamID（主机模式传入远端对等体标识，客机模式传入 `NetworkingConstants.HostPeerId`；待握手、断连、已驱逐、已释放或未知对等体均返回 `false` 与 `0`），并在发送失败时通过 `PacketSendFailed` 获取精准错误码（如 `steam_limit_exceeded`）。高 RTT 中继路由场景中，仅增大 `TimeoutInitialMs` 不会自动延长客机默认的 12 秒 `ConnectTimeoutSeconds` 建连上限，需按需同步调高；当同一远端 SteamID 在主机感知旧句柄超时前发起重连时，主机在 `maxClients` 名额上限校验前先以 `1004` / `superseded_by_reconnect` 驱逐旧的待握手或已连接句柄（若为已连接对等体则先触发 `PeerDisconnected` 与 `Disconnected`），避免满房会话因旧连接占坑而误报 `1001` / `room_full`（其他 SteamID 在满房时仍按 `1001` / `room_full` 拒绝）；断连与建连失败时均可在 `Disconnected` / `PeerDisconnected` 事件载荷中读取可选的 `TransportErrorCode` 与 `DiagnosticReason` 用于排障日志。
- `SteamworksPlatform` 统一处理 `SteamAPI.InitEx` 结构化失败分类（`SteamInitFailureKind`：`None`、`NotRunning`、`VersionMismatch`、`RestartRequired`、`NativeLoadFailed`、`Failed`）、`GameLobbyJoinRequested_t`、`GameRichPresenceJoinRequested_t`、`LobbyChatUpdate_t` 与 `LobbyChatMsg_t` 回调、`FriendsOnly` / `Public` / `Private` 大厅建房、按字符串条件过滤的公开房间检索、实时成员状态事件（`LobbyMemberStateChanged`）与大厅聊天（`LobbyChatMessageReceived` / `SendLobbyChatMessageAsync`）；同时在 `ISteamPlatform` 上提供跨 `SteamworksPlatform`、`LoopbackSteamPlatform` 与 `NullSteamPlatform` 一致的通用平台能力：Steam Cloud 远端存储（`RemoteStorage` 搭配实现 `IStorage` 的 `SteamCloudStorage`）、当前游戏语言查询（`GetCurrentGameLanguage`）、大厅成员归属查询（`IsLobbyMember`）、AppID/DLC 权益查询（`IsSubscribedApp`）、商店 Overlay 跳转（`OpenStoreOverlay`）、读写双侧统计与成就接口（`SetStat`、`TryGetStat`、`UnlockAchievement`、`SyncUnlockedAchievements`、`GetAchievement`、`ClearAchievement`、`IndicateAchievementProgress`）、SDR 中继就绪查询与等待助手（`EnsureRelayNetworkAccess`、`GetRelayNetworkStatus`、`SteamRelayNetworkHelper.WaitForRelayNetworkReadyAsync`）以及非破坏性 `steam_display` Rich Presence 工具（`SetRichPresenceKey`、`SetRichPresenceDisplay`、`ClearRichPresenceKeys` 与 `SteamRichPresenceHelper`，绝不误清大厅 `connect` 或其他无关键）。
- `SteamworksNativeResolver` 按安全静态构造顺序预加载跨平台原生 `steam_api` 动态库（避免与 `Steamworks.NET.AnyCPU` 解析器冲突），并提供 `VerifyNativeBindingsLoadable(...)` 用于自动化无头 CI 回归守卫。
- `LoopbackSteamPlatform` 与 `LoopbackSteamSocketsBackend` 基于本机 TCP 回环与共享目录协调文件，支持在无真实 Steam 客户端环境下运行单进程或双进程联机验收。

```csharp
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Native;
using GFramework.Networking.Steam.Transport;

SteamworksNativeResolver.VerifyNativeBindingsLoadable();

using var platform = new SteamworksPlatform(new SteamPlatformOptions
{
    MaxLobbyMembers = 4,
    Log = message => Console.WriteLine(message)
});

platform.Initialize();
if (platform.IsAvailable)
{
    // 必须在等待任何异步 Steam 大厅任务完成前持续泵取 RunCallbacks()，否则不会触发 Steam 回调。
    var createTask = platform.CreateLobbyAsync(
        maxMembers: 4,
        SteamLobbyVisibility.FriendsOnly,
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["game"] = "sample_coop",
            ["proto"] = "1"
        });

    while (!createTask.IsCompleted)
    {
        platform.RunCallbacks();
        await Task.Delay(16);
    }

    var created = await createTask;
    if (created.Success && created.Lobby is { } lobby)
    {
        var transportOptions = new SteamPeerTransportOptions
        {
            // 放宽底层 SDR 初始握手超时时，需同步提高客机侧 ConnectTimeoutSeconds（默认 12 秒）。
            ConnectTimeoutSeconds = 20.0,
            TimeoutInitialMs = 20_000,
            TimeoutConnectedMs = 30_000
        };

        using var transport = platform.CreateHostTransport(
            codec,
            lobby.LobbyId,
            maxClients: 3,
            options: transportOptions);
        // 在 Disconnected（客机与主机均触发）或 PeerDisconnected（仅主机）中读取可选的底层诊断信息。
        transport.Disconnected += (_, args) =>
        {
            Console.WriteLine($"reason={args.Reason} code={args.TransportErrorCode} diag={args.DiagnosticReason}");
        };

        while (running)
        {
            platform.RunCallbacks();
            transport.Poll(0.016);
            await Task.Delay(16);
        }
    }
}
```

::: warning Steam 运行时注意事项
1. **必须持续泵取 `platform.RunCallbacks()`**：Steamworks 的建房、入房、公开大厅检索与好友邀请异步任务只有在拥有线程持续调用 `RunCallbacks()` 时才会触发回调，等待任务期间与对局运行期间均不可中断。
2. **切勿提交 `steam_appid.txt`**：本地调试使用的 `steam_appid.txt` 应保持在 `.gitignore` 中不被提交，也不要打入正式 Steam 发行包；正式发行启动请通过 `SteamPlatformOptions.RequireSteamRestart` 与 `RestartAppId` 接入 Steam 客户端校验。
:::

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `IPeerTransport<TEnvelope>` | `GFramework.Networking.Abstractions.Transport` | 轮询驱动的对等消息传输（`Poll`、`Send`、`DisconnectPeer`、`DisconnectPeerAfterFlush`、`TryReconnect`、`Close`） | 单一轮询线程；由调用方释放 |
| `HostSeatAuthority` | `GFramework.Networking.Authority` | 1 起始权威席位映射、密码学重连令牌与战后确认屏障 | 主机权威侧；仅按 `senderPeerId` 解析席位 |
| `PeerReconnectCoordinator` | `GFramework.Networking.Transport` | 客户端本地重连阶段与超时状态机（`TryStart`、`OnConnected`、`BeginRestore`、`Complete`、`Fail`、`Advance`） | 仅在轮询线程调用；不发包、不自动重试 |
| `GodotEnetPeerTransport<TEnvelope>` | `GFramework.Godot.Networking.Enet` | 独立 Godot `ENetMultiplayerPeer` 适配，带 MTU 自动可靠升级与断连排空 | 主循环/轮询线程；绝不修改 `SceneTree.Multiplayer` |
| `GodotLanDiscovery<TBeacon>` | `GFramework.Godot.Networking.Lan` | UDP 局域网广播/监听服务，支持超时淘汰与静默降级 | 主循环/轮询线程；由调用方释放 |
| `SteamPeerTransport<TEnvelope>` | `GFramework.Networking.Steam.Transport` | 引擎无关 Steamworks SDR 对等传输（`Close` 保留重连目标与大厅，`Dispose` 退房） | 单一轮询线程；配合 `platform.RunCallbacks()` |
| `SteamworksPlatform` / `LoopbackSteamPlatform` | `GFramework.Networking.Steam.Lobby` / `.Loopback` | `ISteamPlatform` 生产 Steamworks 运行时与无客户端 TCP 回环测试运行时（大厅、聊天、统计与成就、SDR 就绪、Rich Presence、云存储） | 拥有线程；周期泵取 `RunCallbacks()`，退出时释放 |
| `SteamCloudStorage` / `ISteamRemoteStorage` | `GFramework.Networking.Steam.Storage` | 基于 Steam Remote Storage 实现 `IStorage`（含 `SteamworksRemoteStorage`、`InMemorySteamRemoteStorage` 与 `NullSteamRemoteStorage`） | 带路径穿越守卫；读写 DTO 时注入 `ISerializer` |
| `SteamRichPresenceHelper` / `SteamRelayNetworkHelper` | `GFramework.Networking.Steam.Lobby` / `.Transport` | 非破坏性 `steam_display` 令牌管理与异步 SDR 中继就绪轮询 | 开启 `pumpCallbacks: true` 时在拥有线程调用 |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "网络接口契约", "description": "在共享协议工程中引用 GeWuYou.GFramework.Networking.Abstractions。", "href": "/abstractions/networking-abstractions", "badge": "契约"},
  {"title": "接入游戏网络同步", "description": "了解权威主机/客机同步、快照恢复与断线重连架构实践。", "href": "/best-practices/multiplayer", "badge": "架构"}
]' />
