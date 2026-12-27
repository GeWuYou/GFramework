---
title: "GFramework.Godot.Networking API 参考"
description: "GeWuYou.GFramework.Godot.Networking 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Godot.Networking"
doc_type: "reference"
generated: true
---

# GFramework.Godot.Networking API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Godot.Networking` |
| 程序集 | `GFramework.Godot.Networking` |
| 目标框架 | `net10.0` |
| 命名空间数 | 2 |
| 已记录类型数 | 11 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Godot.Networking.Enet`](#ns-gframework-godot-networking-enet) | 5 |
| [`GFramework.Godot.Networking.Lan`](#ns-gframework-godot-networking-lan) | 6 |

## `GFramework.Godot.Networking.Enet` {#ns-gframework-godot-networking-enet}

### `GodotEnetPeerBackend` {#type-gframework-godot-networking-enet-godotenetpeerbackend}

`public sealed class GodotEnetPeerBackend`

基于 Godot 原生 `ENetMultiplayerPeer` 的默认传输后端实现。

> 线程安全：该类型直接封装 Godot `ENetMultiplayerPeer` 原生对象， 仅应在 Godot 主循环所在线程上创建、轮询、发送与释放。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotEnetPeerBackend()` | — |
| 方法 | `byte[] GetPacket()` | 继承自基类或接口文档。 |
| 方法 | `Error CreateClient(string hostAddress, int port, int channelCount)` | 继承自基类或接口文档。 |
| 方法 | `Error CreateServer(int port, int maxClients, int maxChannels)` | 继承自基类或接口文档。 |
| 方法 | `Error PutPacket(int targetPeerId, byte[] payload, MultiplayerPeer.TransferModeEnum transferMode, int transferChannel)` | 继承自基类或接口文档。 |
| 方法 | `int GetAvailablePacketCount()` | 继承自基类或接口文档。 |
| 方法 | `int GetPacketPeer()` | 继承自基类或接口文档。 |
| 方法 | `MultiplayerPeer.ConnectionStatus GetConnectionStatus()` | 继承自基类或接口文档。 |
| 方法 | `void Close()` | 继承自基类或接口文档。 |
| 方法 | `void DisconnectPeer(int peerId, bool force)` | 继承自基类或接口文档。 |
| 方法 | `void DisconnectPeerLater(int peerId)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void Poll()` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<GodotEnetPeerEventArgs>? PeerConnected` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<GodotEnetPeerEventArgs>? PeerDisconnected` | 继承自基类或接口文档。 |

### `GodotEnetPeerEventArgs` {#type-gframework-godot-networking-enet-godotenetpeereventargs}

`public sealed class GodotEnetPeerEventArgs`

封装底层 Godot ENet 对等体连接或断开回调传入的 64 位对等体标识。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotEnetPeerEventArgs(long peerId)` | 封装底层 Godot ENet 对等体连接或断开回调传入的 64 位对等体标识。 |
| 属性 | `long PeerId { get; }` | 获取底层信号报告的对等体标识。 |

### `GodotEnetPeerTransport<TEnvelope>` {#type-gframework-godot-networking-enet-godotenetpeertransport-1}

`public sealed class GodotEnetPeerTransport<TEnvelope>`

独立的 Godot ENet UDP 对等传输实现：自主管理 `ENetMultiplayerPeer`， 绝不修改 `SceneTree` 全局多人 API；内置超 MTU 自动升级可靠信道、 建连超时、客户端断连前冲刷已到达报文与快速重连支持。

> 线程安全：该传输面向 Godot 主线程游戏循环设计，不是线程安全类型。调用方应在统一线程上执行 `GodotEnetPeerTransport<T>.StartHost(int, int)`、`GodotEnetPeerTransport<T>.JoinHost(string, int)`、`GodotEnetPeerTransport<T>.Poll(double)`、`GodotEnetPeerTransport<T>.Send(T, int, bool)`、 `GodotEnetPeerTransport<T>.Close()` 与 `GodotEnetPeerTransport<T>.Dispose()`。
> 断连与冲刷语义：当客户端在同一次 `GodotEnetPeerTransport<T>.Poll(double)` 中同时收到远端最后的可靠终止报文并检测到连接断开时， 传输会先排空所有已到达报文并触发 `GodotEnetPeerTransport<T>.MessageReceived`；若事件处理方在回调内已主动调用 `GodotEnetPeerTransport<T>.Close()`，则不再补发重复的通用断连事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotEnetPeerTransport(IPacketCodec<TEnvelope> codec, Func<IGodotEnetPeerBackend> backendFactory, GodotEnetTransportOptions? options)` | 使用自定义后端工厂初始化 Godot ENet 传输实例，便于在无原生 Godot 环境下进行单元测试。 |
| 构造函数 | `GodotEnetPeerTransport(IPacketCodec<TEnvelope> codec, GodotEnetTransportOptions? options)` | 使用默认原生 `GodotEnetPeerBackend` 初始化 Godot ENet 传输实例。 |
| 属性 | `bool CanReconnect { get; }` | 当前无活动连接且上次成功建立过客户端后端时，允许手动重连。 |
| 属性 | `bool IsActive { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsConnected { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsConnecting { get; }` | 客户端后端已创建、尚未由 Poll 确认连通时为真。该值随轮询更新。 |
| 属性 | `bool IsHost { get; }` | 继承自基类或接口文档。 |
| 属性 | `int EndpointPort { get; }` | 继承自基类或接口文档。 |
| 属性 | `int MaxClients { get; }` | 获取当前允许同时连入的最大远程客户端数上限。 |
| 属性 | `int? RemotePeerId { get; }` | 继承自基类或接口文档。 |
| 属性 | `IReadOnlyCollection<int> ConnectedPeers { get; }` | 继承自基类或接口文档。 |
| 属性 | `PeerConnectionState ConnectionState { get; }` | 继承自基类或接口文档。 |
| 属性 | `string EndpointAddress { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool TryReconnect()` | 继承自基类或接口文档。 |
| 方法 | `Error JoinHost(string hostAddress, int port)` | 以客户端模式连接至指定主机与 UDP 端口。 返回：Godot `Error` 状态码。 |
| 方法 | `Error StartHost(int port, int maxClients)` | 启动局域网 ENet 主机监听。 返回：Godot `Error` 状态码。 |
| 方法 | `PeerSendResult TryBroadcast(TEnvelope envelope, ICollection<PeerSendOutcome> outcomes, bool reliable)` | 继承自基类或接口文档。 |
| 方法 | `PeerSendResult TrySend(TEnvelope envelope, int targetPeerId, bool reliable)` | 继承自基类或接口文档。 |
| 方法 | `void Close()` | 继承自基类或接口文档。 |
| 方法 | `void DisconnectPeer(int peerId, bool force)` | 继承自基类或接口文档。 |
| 方法 | `void DisconnectPeerAfterFlush(int peerId)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void Poll(double deltaSeconds)` | 继承自基类或接口文档。 |
| 方法 | `void Send(TEnvelope envelope, int targetPeerId, bool reliable)` | 继承自基类或接口文档。 |
| 方法 | `void SetMaxClients(int maxClients)` | 在主机运行期间动态调整后续接纳新客户端的数量上限（不会主动踢出已连入对等体）。 |
| 事件 | `event EventHandler<PeerConnectedEventArgs>? PeerConnected` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<PeerDisconnectedEventArgs>? PeerDisconnected` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<PeerMessageDecodeFailedEventArgs>? MessageDecodeFailed` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<PeerMessageReceivedEventArgs<TEnvelope>>? MessageReceived` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<PeerPacketSendFailedEventArgs>? PacketSendFailed` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<TransportDisconnectedEventArgs>? Disconnected` | 继承自基类或接口文档。 |

### `GodotEnetTransportOptions` {#type-gframework-godot-networking-enet-godotenettransportoptions}

`public sealed class GodotEnetTransportOptions`

配置 `GodotEnetPeerTransport<T>` 的超时、MTU 自动升级阈值、信道索引与默认断连本地化消息键。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotEnetTransportOptions()` | — |
| 属性 | `double ConnectTimeoutSeconds { get; init; }` | 获取或初始化客户端建连超时秒数（必须为有限正数，默认 8 秒）。 |
| 属性 | `int ChannelCount { get; init; }` | 获取或初始化底层 ENet 分配的信道总数（至少为 2，默认 2）。 |
| 属性 | `int MaxPacketsPerPoll { get; init; }` | 获取或初始化单次 `GodotEnetPeerTransport<T>.Poll(double)` 最多排空并派发的入站报文数 （0 表示不限制，小于 0 时校验失败；默认 256）。 |
| 属性 | `int MaxSupportedClients { get; init; }` | 获取或初始化主机模式允许配置的最大远程客户端上限（至少为 1，默认 32）。 |
| 属性 | `int ReliableChannel { get; init; }` | 获取或初始化可靠报文使用的 ENet 信道索引（默认 0）。 |
| 属性 | `int ReliableUpgradeThresholdBytes { get; init; }` | 获取或初始化不可靠报文自动升级为可靠有序传输的字节阈值（必须大于等于 0，默认 1200 字节）。 |
| 属性 | `int UnreliableChannel { get; init; }` | 获取或初始化不可靠有序报文使用的 ENet 信道索引（默认 1）。 |
| 属性 | `LocalizedMessage ConnectFailedDetail { get; init; }` | 获取或初始化客户端建连失败时的默认结构化本地化说明。 |
| 属性 | `LocalizedMessage ConnectTimeoutDetail { get; init; }` | 获取或初始化客户端建连超时时的默认结构化本地化说明。 |
| 属性 | `LocalizedMessage HostDisconnectedDetail { get; init; }` | 获取或初始化客户端已连入后与主机断开时的默认结构化本地化说明。 |
| 属性 | `LocalizedMessage PeerDisconnectedDetail { get; init; }` | 获取或初始化主机检测到远程对等体断开时的默认结构化本地化说明。 |

### `IGodotEnetPeerBackend` {#type-gframework-godot-networking-enet-igodotenetpeerbackend}

`public interface IGodotEnetPeerBackend`

隔离 `ENetMultiplayerPeer` 原生调用的薄后端接口，使 `GodotEnetPeerTransport<T>` 可以在无 Godot 原生运行时的单元测试中完整验证。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `byte[] GetPacket()` | 读取并出队队首报文的原始字节载荷。 返回：原始字节数组。 |
| 方法 | `Error CreateClient(string hostAddress, int port, int channelCount)` | 向指定主机与 UDP 端口发起 ENet 客户端连接。 返回：Godot `Error` 状态码。 |
| 方法 | `Error CreateServer(int port, int maxClients, int maxChannels)` | 在指定 UDP 端口启动 ENet 监听服务器。 返回：Godot `Error` 状态码。 |
| 方法 | `Error PutPacket(int targetPeerId, byte[] payload, MultiplayerPeer.TransferModeEnum transferMode, int transferChannel)` | 向指定目标对等体投递一条原始报文。 返回：Godot `Error` 状态码。 |
| 方法 | `int GetAvailablePacketCount()` | 获取当前接收队列中待读取的报文数量。 返回：待读报文数。 |
| 方法 | `int GetPacketPeer()` | 获取队首待读报文的发送方对等体标识。 返回：发送方对等体标识。 |
| 方法 | `MultiplayerPeer.ConnectionStatus GetConnectionStatus()` | 获取当前连接状态。 返回：底层 `ConnectionStatus`。 |
| 方法 | `void Close()` | 关闭底层 ENet 套接字并解除事件订阅。 |
| 方法 | `void DisconnectPeer(int peerId, bool force)` | 主动断开指定远程对等体。 |
| 方法 | `void DisconnectPeerLater(int peerId)` | 在已排队可靠报文冲刷完成后优雅断开指定远程对等体。 |
| 方法 | `void Poll()` | 驱动底层 ENet 事件轮询。 |
| 事件 | `event EventHandler<GodotEnetPeerEventArgs>? PeerConnected` | 当底层服务器接纳新对等体连接时触发。 |
| 事件 | `event EventHandler<GodotEnetPeerEventArgs>? PeerDisconnected` | 当底层服务器检测到对等体断开时触发。 |

## `GFramework.Godot.Networking.Lan` {#ns-gframework-godot-networking-lan}

### `GodotLanDiscovery<TBeacon>` {#type-gframework-godot-networking-lan-godotlandiscovery-1}

`public sealed class GodotLanDiscovery<TBeacon>`

基于 UDP 广播的轻量级泛型局域网房间自动发现服务：主机按固定间隔广播由 `IPacketCodec<T>` 编码的信标载荷，客机按魔数前缀校验并维护带超时淘汰的活跃房间列表；套接字受限或禁用时静默降级，不影响手动直连。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotLanDiscovery(IPacketCodec<TBeacon> codec, LanDiscoveryOptions? options, IEqualityComparer<TBeacon>? beaconComparer)` | 使用默认 Godot UDP 后端初始化局域网房间发现服务。 |
| 构造函数 | `GodotLanDiscovery(IPacketCodec<TBeacon> codec, LanDiscoveryOptions? options, IGodotUdpDiscoveryBackend backend, bool ownsBackend, IEqualityComparer<TBeacon>? beaconComparer)` | 使用可替换 UDP 后端初始化局域网房间发现服务（供单元测试或自定义传输注入）。 |
| 属性 | `bool IsBroadcasting { get; }` | 获取当前是否处于主机广播状态。 |
| 属性 | `bool IsListening { get; }` | 获取当前是否处于客机监听状态。 |
| 属性 | `IReadOnlyList<LanDiscoveredRoom<TBeacon>> ActiveRooms { get; }` | 获取按房间键排序的活跃局域网房间只读快照。 |
| 方法 | `bool StartClientListen(Func<string, TBeacon, string>? roomKeySelector)` | 启动客机局域网广播监听；若配置为禁用或端口绑定失败则静默降级返回 `false`。 返回：成功开启监听返回 `true`；被禁用或绑定失败时返回 `false`。 |
| 方法 | `bool StartHostBroadcast(Func<TBeacon> beaconProvider)` | 启动主机局域网广播；若配置为禁用或端口绑定失败则静默降级返回 `false`。 返回：成功开启广播返回 `true`；被禁用或绑定失败时返回 `false`。 |
| 方法 | `bool TryEncode(TBeacon? beacon, out byte[]? frame, out string? error)` | 尝试将房间信标编码并封装为带魔数前缀的 UDP 发现帧； 当信标为空、编解码失败、产生空载荷或总字节数超过 `LanDiscoveryOptions.MaxPacketBytes` 时返回 `false` 而非抛出异常。 返回：编码与封装成功返回 `true`；否则返回 `false`。 |
| 方法 | `IReadOnlyList<string> GetPreferredLanIpv4Addresses()` | 获取按局域网私网优先级排序的本机 IPv4 地址列表。 返回：优先本机私网 IPv4 地址列表（无私网时回退 `127.0.0.1`）。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void Poll(double deltaSeconds)` | 推进一次轮询（应在宿主主循环中定期调用）：主机按间隔发送信标，客机接收新包并清理超时房间。 |
| 方法 | `void Stop()` | 停止广播或监听并清空已缓存的局域网房间列表。 |
| 事件 | `event EventHandler? RoomsChanged` | 当活跃局域网房间集合发生变化（新增、载荷更新或超时移除）时触发。 |

### `GodotUdpDiscoveryBackend` {#type-gframework-godot-networking-lan-godotudpdiscoverybackend}

`public sealed class GodotUdpDiscoveryBackend`

基于 Godot 原生 `PacketPeerUdp` 与 `IP` 的默认局域网 UDP 后端实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotUdpDiscoveryBackend()` | — |
| 方法 | `bool TryOpenBroadcaster()` | 继承自基类或接口文档。 |
| 方法 | `bool TryOpenListener(int port)` | 继承自基类或接口文档。 |
| 方法 | `bool TryReceivePacket(out string senderIp, out byte[] payload)` | 继承自基类或接口文档。 |
| 方法 | `bool TrySendPacket(string address, int port, byte[] payload)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<string> GetLocalAddresses()` | 继承自基类或接口文档。 |
| 方法 | `void Close()` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |

### `IGodotUdpDiscoveryBackend` {#type-gframework-godot-networking-lan-igodotudpdiscoverybackend}

`public interface IGodotUdpDiscoveryBackend`

抽象局域网发现所需的最小 UDP 套接字与本机地址查询能力，便于在无原生 Godot 运行时下执行单元测试。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryOpenBroadcaster()` | 开启用于广播发送的 UDP 套接字并绑定临时端口。 返回：绑定成功返回 `true`；受沙箱或端口限制失败时返回 `false`。 |
| 方法 | `bool TryOpenListener(int port)` | 开启用于监听局域网广播的 UDP 套接字并绑定指定端口。 返回：绑定成功返回 `true`；端口被占用或受限时返回 `false`。 |
| 方法 | `bool TryReceivePacket(out string senderIp, out byte[] payload)` | 非阻塞尝试读取一条待处理的 UDP 数据报及其发送方 IP。 返回：读到数据包时返回 `true`；队列为空时返回 `false`。 |
| 方法 | `bool TrySendPacket(string address, int port, byte[] payload)` | 向指定目标地址与端口发送单个 UDP 数据报。 返回：发送成功返回 `true`。 |
| 方法 | `IReadOnlyList<string> GetLocalAddresses()` | 返回本机全部网络接口地址列表。 返回：原始地址序列。 |
| 方法 | `void Close()` | 关闭当前打开的广播与监听套接字。 |

### `LanAddressResolver` {#type-gframework-godot-networking-lan-lanaddressresolver}

`public static class LanAddressResolver`

从本机网卡地址列表中筛选并按局域网私网优先级排序的 IPv4 地址解析器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IReadOnlyList<string> SelectPreferredIpv4Addresses(IEnumerable<string> rawAddresses)` | 按 `192.168.*` 优先、`10.*` 与 `172.16–31.*` 次之的顺序筛选本机私网 IPv4 地址； 自动过滤 IPv6、回环地址（`127.*`）与链路本地地址（`169.254.*`），无可用私网时回退至 `127.0.0.1`。 返回：去重后的优先局域网 IPv4 地址只读列表。 |

### `LanDiscoveredRoom<TBeacon>` {#type-gframework-godot-networking-lan-landiscoveredroom-1}

`public sealed class LanDiscoveredRoom<TBeacon>`

客机嗅探到的活跃局域网房间记录。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LanDiscoveredRoom(string RoomKey, string HostIp, TBeacon Beacon, double LastSeenSeconds)` | 客机嗅探到的活跃局域网房间记录。 |
| 属性 | `double LastSeenSeconds { get; init; }` | 本地单调时钟记录的最后一次收到信标的秒数。 |
| 属性 | `string HostIp { get; init; }` | 发送该信标的主机来源 IPv4 地址。 |
| 属性 | `string RoomKey { get; init; }` | 唯一标识该房间的去重键（默认基于来源 IP 或由调用方自定义）。 |
| 属性 | `TBeacon Beacon { get; init; }` | 解码后的业务信标载荷。 |

### `LanDiscoveryOptions` {#type-gframework-godot-networking-lan-landiscoveryoptions}

`public sealed class LanDiscoveryOptions`

配置 `GodotLanDiscovery<T>` 的广播端口、协议魔数、心跳与过期参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LanDiscoveryOptions()` | — |
| 属性 | `bool Disabled { get; set; }` | 是否显式禁用局域网套接字（例如在无头冒烟或隔离验收模式下设置为 `true`）。 |
| 属性 | `double BroadcastIntervalSeconds { get; set; }` | 主机广播信标的发送间隔（秒），默认 `1.5`。 |
| 属性 | `double RoomTimeoutSeconds { get; set; }` | 客机判定已发现房间超时的静默时长（秒），默认 `4.5`。 |
| 属性 | `int MaxDiscoveredRooms { get; set; }` | 客机同时跟踪的活跃局域网房间上限，防止伪造广播无限膨胀内存，默认 `64`。 |
| 属性 | `int MaxPacketBytes { get; set; }` | 允许接收和发送的单包最大字节数，默认 `4096`。 |
| 属性 | `int MaxPacketsPerPoll { get; set; }` | 单次 `GodotLanDiscovery<T>.Poll(double)` 最多处理的 UDP 数据包数，默认 `32`。 |
| 属性 | `int Port { get; set; }` | UDP 局域网发现端口，默认 `7789`。 |
| 属性 | `string BroadcastAddress { get; set; }` | UDP 广播目标地址，默认 `"255.255.255.255"`。 |
| 属性 | `string ProtocolMagic { get; set; }` | 区分不同应用或协议版本的信标前缀标识，默认 `"GFRAMEWORK_LAN_V1"`。 |
| 方法 | `void Validate()` | 校验配置合法性，非法时抛出 `InvalidOperationException`。 |
