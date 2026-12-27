---
title: "Godot ENet 与局域网发现"
description: "在 Godot 4 中使用隔离的 GodotEnetPeerTransport 与零配置 UDP 局域网信标发现服务 GodotLanDiscovery，不篡改 SceneTree.Multiplayer。"
packages: ["GeWuYou.GFramework.Godot.Networking", "GeWuYou.GFramework.Networking", "GeWuYou.GFramework.Networking.Abstractions"]
host: "Godot 4.8 (.NET 10)"
key_apis: ["GodotEnetPeerTransport<TEnvelope>", "GodotEnetTransportOptions", "IGodotEnetPeerBackend", "GodotLanDiscovery<TBeacon>", "LanDiscoveryOptions", "LanDiscoveredRoom<TBeacon>", "LanAddressResolver", "IGodotUdpDiscoveryBackend"]
difficulty: "intermediate"
---

# Godot ENet 与局域网发现 {#overview}

在 Godot 4 里直接用 `SceneTree.Multiplayer` 做联机时，有两个痛点很快会找上门：第一，节点路径和 `[Rpc]` 会把网络层死死绑在场景树结构上，一旦想抽离纯 C# 领域逻辑或者同时支持 Steam SDR，几乎得推倒重来；第二，玩家在宿舍或客厅局域网联机时，谁也不想手敲 `192.168.31.104:7788`，但系统防火墙或虚拟机网卡又经常让手写的 UDP 广播代码把界面直接卡死或抛错。

`GeWuYou.GFramework.Godot.Networking` 专门解决这两件事：它用独立的 `ENetMultiplayerPeer` 包装出实现 `IPeerTransport<TEnvelope>` 的 `GodotEnetPeerTransport<TEnvelope>`，同时提供复用 `IPacketCodec<TBeacon>` 的零配置局域网发现服务 `GodotLanDiscovery<TBeacon>`，完全不碰你的 `SceneTree.Multiplayer`。

```bash
dotnet add package GeWuYou.GFramework.Godot.Networking
```

## 何时使用与何时不必使用 {#when-to-use}

- **适合使用**：
  - 局域网联机、直连 IP 联机、或者需要同时提供“局域网 + Steam”双模式入口的 Godot 4 (.NET 10) 游戏；
  - 希望与[主机席位权威](./authority.md)及 `InMemoryPeerTransportHub<TEnvelope>` 共享同一套协议信封与编解码器；
  - 需要在无真实 Godot 运行时的 NUnit 测试里通过 `IGodotEnetPeerBackend` / `IGodotUdpDiscoveryBackend` 模拟底层行为。
- **不必使用**：
  - 需要跨越家庭路由器 NAT、免端口映射的互联网好友联机（这类场景请看[Steam 联机、大厅与平台能力](./steam.md)）；
  - 只打算使用 Godot 内置 `MultiplayerSynchronizer` / `MultiplayerSpawner` 同步场景树节点的小型原型。

## 独立 ENet 对等传输 {#enet-transport}

`GodotEnetPeerTransport<TEnvelope>` 自主创建并管理私有的 `ENetMultiplayerPeer`，并内置了联机实战中最容易漏掉的保护机制：

- **绝不污染 `SceneTree.Multiplayer`**：你可以在同一个 Godot 工程里安心运行独立对等传输，不改变场景树的全局多人状态。
- **超 MTU 自动升级可靠信道**：当你以 `reliable: false` 发送高频更新，而编码后字节数超过 `ReliableUpgradeThresholdBytes`（默认 `1200` 字节）时，传输会自动将其升级到可靠有序信道，规避 UDP 分片丢包。
- **单帧入站限流**：`MaxPacketsPerPoll`（默认 `256`，设为 `0` 表示不限制）限制单次 `Poll` 最多派发的入站报文数，防止单帧尖峰卡顿或洪泛包拖死主循环。
- **断连前排空终止通知**：客机在检测到连接断开的同一帧，会先把底层队列里已到达的报文全部派发给 `MessageReceived`，再触发 `Disconnected`；主机侧也可以用 `DisconnectPeerAfterFlush(peerId)` 确保踢人/房满提示送达后再断开连接。
- **动态房间人数上限**：主机启动时底层按 `GodotEnetTransportOptions.MaxSupportedClients`（默认 `32`）预分配槽位，运行期可随时调用 `SetMaxClients(int)` 调整接纳上限而无需重建监听套接字。

| `GodotEnetTransportOptions` 属性 | 默认值 | 说明 |
| --- | --- | --- |
| `ConnectTimeoutSeconds` | `8.0` | 客机建连超时秒数（随 `Poll(delta)` 累计） |
| `ReliableUpgradeThresholdBytes` | `1200` | 不可靠包自动升级可靠传输的字节阈值 |
| `ChannelCount` / `ReliableChannel` / `UnreliableChannel` | `2` / `0` / `1` | ENet 底层信道总数与可靠/不可靠有序信道索引 |
| `MaxSupportedClients` | `32` | 主机预分配的最大客机容量，支持运行期 `SetMaxClients` |
| `MaxPacketsPerPoll` | `256` | 单次 `Poll` 最多处理的入站包数量（`0` 为不限制） |

下面展示一个贴近真实 Godot 4 项目的联机桥接节点，覆盖开房、加入、每帧轮询、事件订阅与退出清理：

```csharp
using GFramework.Godot.Networking.Enet;
using GFramework.Networking.Abstractions.Transport;
using Godot;

public partial class LanSessionNode : Node
{
    private GodotEnetPeerTransport<SessionEnvelope>? _transport;

    public bool StartHosting(IPacketCodec<SessionEnvelope> codec, int port = 7788, int maxClients = 3)
    {
        DisposeTransport();
        var transport = CreateTransport(codec);

        Error error = transport.StartHost(port, maxClients);
        if (error != Error.Ok)
        {
            GD.PushWarning($"Failed to start ENet host on port {port}: {error}");
            transport.Dispose();
            return false;
        }

        _transport = transport;
        return true;
    }

    public bool JoinHost(IPacketCodec<SessionEnvelope> codec, string hostAddress, int port = 7788)
    {
        DisposeTransport();
        var transport = CreateTransport(codec);

        Error error = transport.JoinHost(hostAddress, port);
        if (error != Error.Ok)
        {
            GD.PushWarning($"Failed to join ENet host {hostAddress}:{port}: {error}");
            transport.Dispose();
            return false;
        }

        _transport = transport;
        return true;
    }

    public override void _Process(double delta)
    {
        _transport?.Poll(delta);
    }

    public override void _ExitTree()
    {
        DisposeTransport();
    }

    private GodotEnetPeerTransport<SessionEnvelope> CreateTransport(IPacketCodec<SessionEnvelope> codec)
    {
        var transport = new GodotEnetPeerTransport<SessionEnvelope>(
            codec,
            new GodotEnetTransportOptions
            {
                ConnectTimeoutSeconds = 8.0,
                ReliableUpgradeThresholdBytes = 1200,
                MaxPacketsPerPoll = 256
            });

        transport.PeerConnected += (_, e) => GD.Print($"Peer connected: {e.PeerId}");
        transport.MessageReceived += (_, e) => HandleEnvelope(e.SenderPeerId, e.Envelope);
        transport.Disconnected += (_, e) => GD.Print($"Disconnected: {e.Reason} ({e.Detail.Key})");
        transport.PacketSendFailed += (_, e) =>
            GD.PushWarning($"Packet send failed: peer={e.TargetPeerId} error={e.ErrorCode}");
        return transport;
    }

    private void HandleEnvelope(int senderPeerId, SessionEnvelope envelope)
    {
        // 在此处通过 HostSeatAuthority.TryGetSeatForPeer 校验席位后再分发给领域层
    }

    private void DisposeTransport()
    {
        _transport?.Dispose();
        _transport = null;
    }
}

public sealed record SessionEnvelope(string Kind, long Tick);
```

## 局域网 UDP 信标发现 {#lan-discovery}

手动输入局域网 IP 对普通玩家并不友好。`GFramework.Godot.Networking.Lan` 提供了泛型的 `GodotLanDiscovery<TBeacon>`（要求 `where TBeacon : class`），直接复用你已有的 `IPacketCodec<TBeacon>`（如 `JsonPacketCodec<TBeacon>`）来广播和解析房间信标：

```mermaid
sequenceDiagram
    participant Host as "房主 GodotLanDiscovery"
    participant LAN as "局域网 UDP 广播 (端口 7789)"
    participant Client as "客机 GodotLanDiscovery"

    loop 每 BroadcastIntervalSeconds (默认 1.5s)
        Host->>LAN: "魔数前缀 + IPacketCodec 编码的房间信标"
        LAN->>Client: "UDP 报文 (含来源 IP)"
        Client->>Client: "校验魔数与编解码，按 RoomKey 更新 ActiveRooms"
        Client-->>Client: "列表变化时触发 RoomsChanged"
    end
    Note over Client: "超过 RoomTimeoutSeconds (默认 4.5s) 未收到心跳则自动淘汰"
```

- **主机侧**：调用 `StartHostBroadcast(beaconProvider)`，每次到达 `BroadcastIntervalSeconds`（默认 `1.5` 秒）时生成最新信标并广播到 `BroadcastAddress`（默认 `255.255.255.255`）与 `Port`（默认 `7789`），报文头部自动附加 2 字节大端长度与 `ProtocolMagic`（默认 `"GFRAMEWORK_LAN_V1"`）。
- **客机侧**：调用 `StartClientListen(roomKeySelector)`，收到合法信标后按 `roomKeySelector(senderIp, beacon)` 去重（省略时默认以 `senderIp` 为键），维护受 `MaxDiscoveredRooms`（默认 `64`）保护的活跃列表 `ActiveRooms`（元素类型为 `LanDiscoveredRoom<TBeacon>`，包含 `RoomKey`、`HostIp`、`Beacon`、`LastSeenSeconds`），并在新增、内容变化或超时淘汰（默认 `4.5` 秒）时触发 `RoomsChanged`。
- **智能本机 IPv4 排序**：想在建房界面给玩家展示“你的局域网 IP”，直接调用 `discovery.GetPreferredLanIpv4Addresses()` 或静态方法 `LanAddressResolver.SelectPreferredIpv4Addresses(rawAddresses)`。它会自动过滤 IPv6、回环地址（`127.*`）与链路本地地址（`169.254.*`），并按 `192.168.*` > `10.*` > `172.16–31.*` 排序，无可用私网时回退 `127.0.0.1`。
- **静默降级不阻断主流程**：若系统策略禁止广播、UDP 端口被占用，或者你在自动化无头测试中显式设置 `LanDiscoveryOptions.Disabled = true`，`StartHostBroadcast` / `StartClientListen` 会安静地返回 `false`，绝不影响玩家继续使用手动 IP 直连。

```csharp
using System.Text.Json.Serialization;
using GFramework.Godot.Networking.Lan;
using GFramework.Networking.Codec;
using Godot;

public partial class LanLobbyBrowserNode : Node
{
    private GodotLanDiscovery<LanRoomBeacon>? _discovery;

    public void InitializeDiscovery()
    {
        var beaconCodec = new JsonPacketCodec<LanRoomBeacon>(
            LanBeaconJsonContext.Default.LanRoomBeacon,
            maxPayloadBytes: 2048);

        _discovery = new GodotLanDiscovery<LanRoomBeacon>(
            beaconCodec,
            new LanDiscoveryOptions
            {
                Port = 7789,
                ProtocolMagic = "MYGAME_LAN_V1",
                BroadcastIntervalSeconds = 1.5,
                RoomTimeoutSeconds = 4.5
            });

        _discovery.RoomsChanged += (_, _) =>
        {
            foreach (var room in _discovery.ActiveRooms)
            {
                GD.Print($"{room.Beacon.RoomName} ({room.HostIp}:{room.Beacon.GamePort}) " +
                         $"{room.Beacon.CurrentPlayers}/{room.Beacon.MaxPlayers}");
            }
        };
    }

    public bool BeginAdvertising(string roomName, int gamePort, int currentPlayers, int maxPlayers)
    {
        if (_discovery is null)
        {
            return false;
        }

        // 展示给房主看的首选局域网 IP
        var preferredIps = _discovery.GetPreferredLanIpv4Addresses();
        GD.Print($"Preferred LAN IP: {preferredIps[0]}");

        return _discovery.StartHostBroadcast(() => new LanRoomBeacon(
            roomName,
            gamePort,
            currentPlayers,
            maxPlayers));
    }

    public bool BeginScanning()
    {
        // 用 "IP:游戏端口" 去重，允许同一台机器在开发期开多个不同端口的测试房
        return _discovery?.StartClientListen((ip, beacon) => $"{ip}:{beacon.GamePort}") ?? false;
    }

    public override void _Process(double delta)
    {
        _discovery?.Poll(delta);
    }

    public override void _ExitTree()
    {
        _discovery?.Dispose();
        _discovery = null;
    }
}

public sealed record LanRoomBeacon(string RoomName, int GamePort, int CurrentPlayers, int MaxPlayers);

[JsonSerializable(typeof(LanRoomBeacon))]
internal partial class LanBeaconJsonContext : JsonSerializerContext;
```

## 轮询与主线程生命周期 {#polling-lifecycle}

`GodotEnetPeerTransport<TEnvelope>` 与 `GodotLanDiscovery<TBeacon>` 均面向 Godot 主线程游戏循环设计，**不是线程安全类型**：

- **统一在主线程操作**：`StartHost`、`JoinHost`、`Poll`、`Send` / `TrySend`、`Close`、`Dispose` 都必须在同一线程（通常是主线程 `_Process` 或固定步 `_PhysicsProcess`）调用。
- **`_Process` 优先于 `_PhysicsProcess` 做传输轮询**：在 `_Process(double delta)` 中调用 `Poll(delta)` 可以把入站延迟压到最低，并让 `ConnectTimeoutSeconds` 与局域网房间超时按真实挂钟时间推进；若你的仿真运行在固定步，把解码后的命令排入队列，在 `_PhysicsProcess` 里消费即可。
- **区分 `Close()` 与 `Dispose()`**：客机断线后如果还打算允许玩家通过 `PeerReconnectCoordinator` + `TryReconnect()` 重连到上次的 `EndpointAddress:EndpointPort`，请调用 `Close()`（它释放底层套接字但保留历史端点）；彻底退出联机或节点离开场景树（`_ExitTree`）时再调用 `Dispose()`。

::: warning 切勿挂载到 `SceneTree.Multiplayer`
`GodotEnetPeerTransport<TEnvelope>` 的设计前提是完全独占底层 `ENetMultiplayerPeer`。如果外部代码又去修改 `GetTree().Multiplayer`，会导致连接状态与事件派发失控。
:::

## 常见踩坑 {#common-pitfalls}

- **把 `TBeacon` 定义为 `struct`**：`GodotLanDiscovery<TBeacon>` 具有 `where TBeacon : class` 泛型约束，请使用 `sealed record` 或普通引用类型作为信标载荷。
- **忘记处理 `StartClientListen()` 返回 `false`**：在部分校园网、公司内网或同一台电脑双开客户端抢占 `7789` 端口时，UDP 监听会静默降级返回 `false`。界面上应始终保留「手动输入 IP 与端口」入口，不要因为自动发现不可用就挡住玩家进房。
- **把 `ProtocolMagic` 留成默认值而与其他应用串台**：同一局域网下若同时运行多个基于 GFramework 的原型，请把 `LanDiscoveryOptions.ProtocolMagic` 改成你自己游戏专属的协议标识和版本号（例如 `"MYGAME_LAN_V1"`）。
- **在 `_ExitTree()` 漏掉 `Dispose()`**：离开房间场景时若未释放 `GodotEnetPeerTransport` 与 `GodotLanDiscovery`，底层 UDP 端口可能被残留占用，导致玩家再次开房时收到端口绑定错误。

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "主机席位权威、编解码与状态同步", "description": "为 ENet 传输接上席位鉴权、重连宽限期、限频防重放与压缩快照。", "href": "/networking/authority", "badge": "核心机制"},
  {"title": "Steam 联机、大厅与平台能力", "description": "无需修改玩法协议，为同一款游戏接入 Steamworks 好友邀请与 SDR 中继。", "href": "/networking/steam", "badge": "Steam"},
  {"title": "网络概览", "description": "回到网络总览页对比各传输层的选型边界。", "href": "/networking/index", "badge": "概览"},
  {"title": "接入游戏网络同步", "description": "查看完整的联机架构分层与协议安全检查清单。", "href": "/best-practices/multiplayer", "badge": "架构实践"}
]' />
