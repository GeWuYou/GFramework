---
title: "网络"
description: "按需组合独立可选的主机席位权威、零反射报文编解码与 Godot ENet 传输适配器。"
---

# 网络 {#overview}

GFramework 将联机网络能力拆分为四个独立可选包，单机项目与既有 `Core`、`Game`、`Godot` 消费者不会引入任何传递性网络依赖：

| 包 | 目标框架 | 职责 |
| --- | --- | --- |
| `GeWuYou.GFramework.Networking.Abstractions` | `netstandard2.1` | `IPeerTransport<TEnvelope>`、`IPacketCodec<TEnvelope>`、`IHostSeatAuthority`、断连原因与事件参数 |
| `GeWuYou.GFramework.Networking` | `net8.0;net9.0;net10.0` | `HostSeatAuthority`、`PeerSeatRateLimiter`、`SeatCommandSequenceGuard<TVerdict>`、`JsonPacketCodec<TEnvelope>`、`DelegatePacketCodec<TEnvelope>`、`InMemoryPeerTransportHub<TEnvelope>` |
| `GeWuYou.GFramework.Godot.Networking` | `net10.0` | `GodotEnetPeerTransport<TEnvelope>`、`GodotEnetTransportOptions`、`IGodotEnetPeerBackend` 与局域网 UDP 发现 `GodotLanDiscovery<TBeacon>` |
| `GeWuYou.GFramework.Networking.Steam` | `net8.0;net9.0;net10.0` | `SteamPeerTransport<TEnvelope>`、`ISteamPlatform`、`SteamworksPlatform`、`SteamworksNativeResolver` 与纯 .NET 本机回环测试运行时 `LoopbackSteamPlatform` |

## 主机席位权威 {#authority}

在权威主机侧使用 `HostSeatAuthority`，将受信任的传输对等体标识绑定到 1 起始席位（`1` 固定为主机，`2..MaxSeats` 分配给远程客机），在 `BeginMatch` 时签发密码学随机重连令牌，校验离线席位认领，并按单调递增的对局代数协调战后全员确认屏障。对局进行期间，仍保留断线重连令牌的离线席位仅允许通过 `TryReconnectRemotePeer` 凭令牌认领，在主动离开吊销令牌或对局结束前不会被 `TryAttachRemotePeer` / `TryAttachRemotePeerToSeat` 分配给新连接。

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

使用 `JsonPacketCodec<TEnvelope>` 配合源生成的 `JsonTypeInfo<TEnvelope>` 实现零反射编解码、最大报文体积拦截与可选结构校验；配合 `InMemoryPeerTransportHub<TEnvelope>` 可在不启动 Godot 的纯 C# 环境中确定性地测试主机与多客机联机闭环。

```csharp
using System.Text.Json.Serialization;
using GFramework.Networking.Codec;
using GFramework.Networking.Transport;

var codec = new JsonPacketCodec<MyEnvelope>(
    MyJsonContext.Default.MyEnvelope,
    maxPayloadBytes: 256 * 1024);

var hub = new InMemoryPeerTransportHub<MyEnvelope>(codec);
using var host = hub.CreateHost(maxClients: 3, port: 7788);
using var client = hub.CreateClient("127.0.0.1", port: 7788);
host.Poll();
client.Poll();
```

## Godot ENet 传输适配 {#godot-enet}

`GodotEnetPeerTransport<TEnvelope>` 自主管理独立的 `ENetMultiplayerPeer`，绝不篡改 `SceneTree.Multiplayer`。超过 `ReliableUpgradeThresholdBytes`（默认 `1200` 字节）的不可靠报文会自动升级为可靠有序信道；可通过 `MaxPacketsPerPoll`（默认 `0`，不限制）限制单次 `Poll` 最多派发的入站报文数；客户端在断连帧会先排空已到达报文再触发 `Disconnected`，确保主机最后发出的可靠终止通知不被吞掉。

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

若共享工程只需引用接口契约，请查看[网络接口](../abstractions/networking-abstractions.md)；联机同步架构实践见[接入游戏网络同步](../best-practices/multiplayer.md)。

## 客户端重连

`IPeerTransport<TEnvelope>` 保留原有接口。ENet 和内存环回都额外实现了 `IPeerConnectionStatus`。
`ConnectionState` 区分尚未使用、监听、连接中、已连接、断开和释放。
`CanReconnect` 只表示底层允许尝试，业务仍须确认凭证、房间与席位有效。
`GodotEnetPeerTransport.IsConnecting` 在传输连通后即结束，随后还需要应用协议握手。

在已进入房间的客户端持有一个 `GFramework.Networking.Transport.PeerReconnectCoordinator`。
确认当前连接意外断开后调用 `Disconnect()`。玩家选择重试时，在连接委托内订阅事件，捕获本次编号，
再调用传输的 `TryReconnect()`。下面的函数假设调用前已经检查过业务资格。

```csharp
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Transport;

static bool Reconnect<T>(PeerReconnectCoordinator session, IPeerTransport<T> transport,
    Action<long> attach)
{
    return session.TryStart(() =>
    {
        attach(session.Attempt);
        return transport.TryReconnect();
    }, transport as IPeerConnectionStatus);
}
```

- 只在 `OnConnected(attempt)` 首次返回真时发送握手。收到预期主机的响应后，先检查协议与凭证，再以
  `BeginRestore(attempt)` 的返回值决定是否应用快照。恢复成功后调用 `Complete(attempt)`。
- 在轮询线程用 `Advance(deltaSeconds)` 推进连接、握手与恢复共用的时限，默认 15 秒。到期仅返回一次真。
  连接委托异常会向上传递；握手被拒或恢复失败时调用 `Fail(attempt)`。手动重试前应先解除旧事件订阅并关闭旧连接。
- 在异步回调里使用订阅时捕获的编号，不能读取当前编号来代替它。编号只标识本地尝试，不能验证网络消息来源。
  永久离开会话时调用 `Stop()` 并释放传输。协调器不订阅事件、不发送报文，也不自动重试。

主机可为每个席位持有一个 `GFramework.Networking.Authority.ReconnectGraceWindow`。
掉线时调用 `Start(seat, seconds)`，席位从 1 开始。重连凭证经主机验证后调用 `Cancel(seat)`。
在主机轮询中推进 `Advance(deltaSeconds)`，仅到期当次触发业务处理。换局时调用 `Reset()`。
等待期间是否暂停、何时结算以及各席位的时限由游戏决定。

## 局域网房间自动发现 {#lan-discovery}

`GFramework.Godot.Networking.Lan` 提供泛型 UDP 广播发现服务 `GodotLanDiscovery<TBeacon>`，复用了 `IPacketCodec<TBeacon>`（如 `JsonPacketCodec<TBeacon>`）对应用自定义的房间信标载荷进行零反射编解码。

- 主机侧调用 `StartHostBroadcast(beaconProvider)` 按 `LanDiscoveryOptions.BroadcastIntervalSeconds` 周期性广播带魔数前缀的 UDP 报文；客机侧调用 `StartClientListen(roomKeySelector)` 接收并按 `RoomTimeoutSeconds` 自动淘汰超时房间，活跃列表变更时触发 `RoomsChanged`。
- 可通过 `GetPreferredLanIpv4Addresses()` / `LanAddressResolver.SelectPreferredIpv4Addresses` 按私网网段优先级（`192.168.*` > `10.*` > `172.16-31.*` > `127.0.0.1`）列出本机局域网地址。
- 当操作系统禁用广播、端口被占用或 `LanDiscoveryOptions.Disabled = true` 时静默降级返回 `false`，不影响手动直连；单元测试可注入 `IGodotUdpDiscoveryBackend`。

## Steam 对等传输与大厅平台 {#steam-transport}

`GeWuYou.GFramework.Networking.Steam` 提供引擎无关的 Steamworks 联机传输与大厅管理实现，不依赖 `GodotSharp`：

- `SteamPeerTransport<TEnvelope>` 实现 `IPeerTransport<TEnvelope>` 与 `IPeerConnectionStatus`，通过 `IPacketCodec<TEnvelope>` 复用同一套业务协议编解码。`Close()` 仅关闭活跃套接字以支持断线重连宽限窗口，`Dispose()` 才触发关联大厅退房并释放底层后端。
- `SteamworksPlatform` 统一处理 `SteamAPI.InitEx` 结构化失败分类（区分 `SteamInitFailureKind.VersionMismatch` 与离线降级）、`GameLobbyJoinRequested_t` 与 `GameRichPresenceJoinRequested_t` 好友邀请回调、好友/公开大厅建房与按字符串条件过滤的公开房间检索、Rich Presence 及成就同步。
- `SteamworksNativeResolver` 解决跨平台原生库定位与静态构造顺序冲突；在自动化无头验收中调用 `SteamworksNativeResolver.VerifyNativeBindingsLoadable(...)` 即可守卫原生绑定回归。
- `LoopbackSteamPlatform` 与 `LoopbackSteamSocketsBackend` 基于本机 TCP 回环与共享目录协调文件，支持在无真实 Steam 客户端环境下运行单进程或双进程联机验收。

```csharp
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Native;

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
        using var transport = platform.CreateHostTransport(codec, lobby.LobbyId, maxClients: 3);
        while (running)
        {
            platform.RunCallbacks();
            transport.Poll(0.016);
            await Task.Delay(16);
        }
    }
}
```
