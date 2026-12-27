---
title: "GFramework.Godot.Networking API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Godot.Networking."
packages:
  - "GeWuYou.GFramework.Godot.Networking"
doc_type: "reference"
generated: true
---

# GFramework.Godot.Networking {#overview}

Standalone Godot ENet peer transport adapter for GFramework.Networking without mutating SceneTree multiplayer state.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Godot.Networking` |
| Assembly | `GFramework.Godot.Networking` |
| Target Frameworks | `net10.0` |
| Namespaces | 2 |
| Documented Types | 11 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Godot.Networking.Enet`](#ns-gframework-godot-networking-enet) | 5 |
| [`GFramework.Godot.Networking.Lan`](#ns-gframework-godot-networking-lan) | 6 |

## `GFramework.Godot.Networking.Enet` {#ns-gframework-godot-networking-enet}

### `GodotEnetPeerBackend` {#type-gframework-godot-networking-enet-godotenetpeerbackend}

基于 Godot 原生 `ENetMultiplayerPeer` 的默认传输后端实现。

> 线程安全：该类型直接封装 Godot `ENetMultiplayerPeer` 原生对象， 仅应在 Godot 主循环所在线程上创建、轮询、发送与释放。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Close()` | Inherited documentation. |
| Method | `CreateClient(string, int, int)` | Inherited documentation. |
| Method | `CreateServer(int, int, int)` | Inherited documentation. |
| Method | `DisconnectPeer(int, bool)` | Inherited documentation. |
| Method | `DisconnectPeerLater(int)` | Inherited documentation. |
| Method | `Dispose()` | Inherited documentation. |
| Method | `GetAvailablePacketCount()` | Inherited documentation. |
| Method | `GetConnectionStatus()` | Inherited documentation. |
| Method | `GetPacket()` | Inherited documentation. |
| Method | `GetPacketPeer()` | Inherited documentation. |
| Method | `Poll()` | Inherited documentation. |
| Method | `PutPacket(int, byte[], TransferModeEnum, int)` | Inherited documentation. |
| Event | `PeerConnected` | Inherited documentation. |
| Event | `PeerDisconnected` | Inherited documentation. |

### `GodotEnetPeerEventArgs` {#type-gframework-godot-networking-enet-godotenetpeereventargs}

封装底层 Godot ENet 对等体连接或断开回调传入的 64 位对等体标识。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotEnetPeerEventArgs(long peerId)` | 封装底层 Godot ENet 对等体连接或断开回调传入的 64 位对等体标识。 |
| Property | `PeerId` | 获取底层信号报告的对等体标识。 |

### `GodotEnetPeerTransport<TEnvelope>` {#type-gframework-godot-networking-enet-godotenetpeertransport-1}

独立的 Godot ENet UDP 对等传输实现：自主管理 `ENetMultiplayerPeer`， 绝不修改 `SceneTree` 全局多人 API；内置超 MTU 自动升级可靠信道、 建连超时、客户端断连前冲刷已到达报文与快速重连支持。

> 线程安全：该传输面向 Godot 主线程游戏循环设计，不是线程安全类型。调用方应在统一线程上执行 `GodotEnetPeerTransport<T>.StartHost(int, int)`、`GodotEnetPeerTransport<T>.JoinHost(string, int)`、`GodotEnetPeerTransport<T>.Poll(double)`、`GodotEnetPeerTransport<T>.Send(T, int, bool)`、 `GodotEnetPeerTransport<T>.Close()` 与 `GodotEnetPeerTransport<T>.Dispose()`。
> 断连与冲刷语义：当客户端在同一次 `GodotEnetPeerTransport<T>.Poll(double)` 中同时收到远端最后的可靠终止报文并检测到连接断开时， 传输会先排空所有已到达报文并触发 `GodotEnetPeerTransport<T>.MessageReceived`；若事件处理方在回调内已主动调用 `GodotEnetPeerTransport<T>.Close()`，则不再补发重复的通用断连事件。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotEnetPeerTransport(IPacketCodec<TEnvelope> codec, Func<IGodotEnetPeerBackend> backendFactory, GodotEnetTransportOptions options)` | 使用自定义后端工厂初始化 Godot ENet 传输实例，便于在无原生 Godot 环境下进行单元测试。 |
| Constructor | `GodotEnetPeerTransport(IPacketCodec<TEnvelope> codec, GodotEnetTransportOptions options)` | 使用默认原生 `GodotEnetPeerBackend` 初始化 Godot ENet 传输实例。 |
| Property | `CanReconnect` | 当前无活动连接且上次成功建立过客户端后端时，允许手动重连。 |
| Property | `ConnectedPeers` | Inherited documentation. |
| Property | `ConnectionState` | Inherited documentation. |
| Property | `EndpointAddress` | Inherited documentation. |
| Property | `EndpointPort` | Inherited documentation. |
| Property | `IsActive` | Inherited documentation. |
| Property | `IsConnected` | Inherited documentation. |
| Property | `IsConnecting` | 客户端后端已创建、尚未由 Poll 确认连通时为真。该值随轮询更新。 |
| Property | `IsHost` | Inherited documentation. |
| Property | `MaxClients` | 获取当前允许同时连入的最大远程客户端数上限。 |
| Property | `RemotePeerId` | Inherited documentation. |
| Method | `Close()` | Inherited documentation. |
| Method | `DisconnectPeer(int, bool)` | Inherited documentation. |
| Method | `DisconnectPeerAfterFlush(int)` | Inherited documentation. |
| Method | `Dispose()` | Inherited documentation. |
| Method | `JoinHost(string hostAddress, int port)` | 以客户端模式连接至指定主机与 UDP 端口。 Returns: Godot `Error` 状态码。 |
| Method | `Poll(double)` | Inherited documentation. |
| Method | `Send(TEnvelope, int, bool)` | Inherited documentation. |
| Method | `SetMaxClients(int maxClients)` | 在主机运行期间动态调整后续接纳新客户端的数量上限（不会主动踢出已连入对等体）。 |
| Method | `StartHost(int port, int maxClients)` | 启动局域网 ENet 主机监听。 Returns: Godot `Error` 状态码。 |
| Method | `TryBroadcast(TEnvelope, ICollection<PeerSendOutcome>, bool)` | Inherited documentation. |
| Method | `TryReconnect()` | Inherited documentation. |
| Method | `TrySend(TEnvelope, int, bool)` | Inherited documentation. |
| Event | `Disconnected` | Inherited documentation. |
| Event | `MessageDecodeFailed` | Inherited documentation. |
| Event | `MessageReceived` | Inherited documentation. |
| Event | `PacketSendFailed` | Inherited documentation. |
| Event | `PeerConnected` | Inherited documentation. |
| Event | `PeerDisconnected` | Inherited documentation. |

### `GodotEnetTransportOptions` {#type-gframework-godot-networking-enet-godotenettransportoptions}

配置 `GodotEnetPeerTransport<T>` 的超时、MTU 自动升级阈值、信道索引与默认断连本地化消息键。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ChannelCount` | 获取或初始化底层 ENet 分配的信道总数（至少为 2，默认 2）。 |
| Property | `ConnectFailedDetail` | 获取或初始化客户端建连失败时的默认结构化本地化说明。 |
| Property | `ConnectTimeoutDetail` | 获取或初始化客户端建连超时时的默认结构化本地化说明。 |
| Property | `ConnectTimeoutSeconds` | 获取或初始化客户端建连超时秒数（必须为有限正数，默认 8 秒）。 |
| Property | `HostDisconnectedDetail` | 获取或初始化客户端已连入后与主机断开时的默认结构化本地化说明。 |
| Property | `MaxPacketsPerPoll` | 获取或初始化单次 `GodotEnetPeerTransport<T>.Poll(double)` 最多排空并派发的入站报文数 （0 表示不限制，小于 0 时校验失败；默认 256）。 |
| Property | `MaxSupportedClients` | 获取或初始化主机模式允许配置的最大远程客户端上限（至少为 1，默认 32）。 |
| Property | `PeerDisconnectedDetail` | 获取或初始化主机检测到远程对等体断开时的默认结构化本地化说明。 |
| Property | `ReliableChannel` | 获取或初始化可靠报文使用的 ENet 信道索引（默认 0）。 |
| Property | `ReliableUpgradeThresholdBytes` | 获取或初始化不可靠报文自动升级为可靠有序传输的字节阈值（必须大于等于 0，默认 1200 字节）。 |
| Property | `UnreliableChannel` | 获取或初始化不可靠有序报文使用的 ENet 信道索引（默认 1）。 |
| Method | `Validate(GodotEnetTransportOptions options)` | 校验传输配置项边界是否合法。 |

### `IGodotEnetPeerBackend` {#type-gframework-godot-networking-enet-igodotenetpeerbackend}

隔离 `ENetMultiplayerPeer` 原生调用的薄后端接口，使 `GodotEnetPeerTransport<T>` 可以在无 Godot 原生运行时的单元测试中完整验证。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Close()` | 关闭底层 ENet 套接字并解除事件订阅。 |
| Method | `CreateClient(string hostAddress, int port, int channelCount)` | 向指定主机与 UDP 端口发起 ENet 客户端连接。 Returns: Godot `Error` 状态码。 |
| Method | `CreateServer(int port, int maxClients, int maxChannels)` | 在指定 UDP 端口启动 ENet 监听服务器。 Returns: Godot `Error` 状态码。 |
| Method | `DisconnectPeer(int peerId, bool force)` | 主动断开指定远程对等体。 |
| Method | `DisconnectPeerLater(int peerId)` | 在已排队可靠报文冲刷完成后优雅断开指定远程对等体。 |
| Method | `GetAvailablePacketCount()` | 获取当前接收队列中待读取的报文数量。 Returns: 待读报文数。 |
| Method | `GetConnectionStatus()` | 获取当前连接状态。 Returns: 底层 `ConnectionStatus`。 |
| Method | `GetPacket()` | 读取并出队队首报文的原始字节载荷。 Returns: 原始字节数组。 |
| Method | `GetPacketPeer()` | 获取队首待读报文的发送方对等体标识。 Returns: 发送方对等体标识。 |
| Method | `Poll()` | 驱动底层 ENet 事件轮询。 |
| Method | `PutPacket(int targetPeerId, byte[] payload, TransferModeEnum transferMode, int transferChannel)` | 向指定目标对等体投递一条原始报文。 Returns: Godot `Error` 状态码。 |
| Event | `PeerConnected` | 当底层服务器接纳新对等体连接时触发。 |
| Event | `PeerDisconnected` | 当底层服务器检测到对等体断开时触发。 |

## `GFramework.Godot.Networking.Lan` {#ns-gframework-godot-networking-lan}

### `GodotLanDiscovery<TBeacon>` {#type-gframework-godot-networking-lan-godotlandiscovery-1}

基于 UDP 广播的轻量级泛型局域网房间自动发现服务：主机按固定间隔广播由 `IPacketCodec<T>` 编码的信标载荷，客机按魔数前缀校验并维护带超时淘汰的活跃房间列表；套接字受限或禁用时静默降级，不影响手动直连。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLanDiscovery(IPacketCodec<TBeacon> codec, LanDiscoveryOptions options, IEqualityComparer<TBeacon> beaconComparer)` | 使用默认 Godot UDP 后端初始化局域网房间发现服务。 |
| Constructor | `GodotLanDiscovery(IPacketCodec<TBeacon> codec, LanDiscoveryOptions options, IGodotUdpDiscoveryBackend backend, bool ownsBackend, IEqualityComparer<TBeacon> beaconComparer)` | 使用可替换 UDP 后端初始化局域网房间发现服务（供单元测试或自定义传输注入）。 |
| Property | `ActiveRooms` | 获取按房间键排序的活跃局域网房间只读快照。 |
| Property | `IsBroadcasting` | 获取当前是否处于主机广播状态。 |
| Property | `IsListening` | 获取当前是否处于客机监听状态。 |
| Method | `Dispose()` | Inherited documentation. |
| Method | `GetPreferredLanIpv4Addresses()` | 获取按局域网私网优先级排序的本机 IPv4 地址列表。 Returns: 优先本机私网 IPv4 地址列表（无私网时回退 `127.0.0.1`）。 |
| Method | `Poll(double deltaSeconds)` | 推进一次轮询（应在宿主主循环中定期调用）：主机按间隔发送信标，客机接收新包并清理超时房间。 |
| Method | `StartClientListen(Func<string, TBeacon, string> roomKeySelector)` | 启动客机局域网广播监听；若配置为禁用或端口绑定失败则静默降级返回 `false`。 Returns: 成功开启监听返回 `true`；被禁用或绑定失败时返回 `false`。 |
| Method | `StartHostBroadcast(Func<TBeacon> beaconProvider)` | 启动主机局域网广播；若配置为禁用或端口绑定失败则静默降级返回 `false`。 Returns: 成功开启广播返回 `true`；被禁用或绑定失败时返回 `false`。 |
| Method | `Stop()` | 停止广播或监听并清空已缓存的局域网房间列表。 |
| Method | `TryEncode(TBeacon beacon, ref byte[] frame, ref string error)` | 尝试将房间信标编码并封装为带魔数前缀的 UDP 发现帧； 当信标为空、编解码失败、产生空载荷或总字节数超过 `LanDiscoveryOptions.MaxPacketBytes` 时返回 `false` 而非抛出异常。 Returns: 编码与封装成功返回 `true`；否则返回 `false`。 |
| Event | `RoomsChanged` | 当活跃局域网房间集合发生变化（新增、载荷更新或超时移除）时触发。 |

### `GodotUdpDiscoveryBackend` {#type-gframework-godot-networking-lan-godotudpdiscoverybackend}

基于 Godot 原生 `PacketPeerUdp` 与 `IP` 的默认局域网 UDP 后端实现。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Close()` | Inherited documentation. |
| Method | `Dispose()` | Inherited documentation. |
| Method | `GetLocalAddresses()` | Inherited documentation. |
| Method | `TryOpenBroadcaster()` | Inherited documentation. |
| Method | `TryOpenListener(int)` | Inherited documentation. |
| Method | `TryReceivePacket(ref string, ref byte[])` | Inherited documentation. |
| Method | `TrySendPacket(string, int, byte[])` | Inherited documentation. |

### `IGodotUdpDiscoveryBackend` {#type-gframework-godot-networking-lan-igodotudpdiscoverybackend}

抽象局域网发现所需的最小 UDP 套接字与本机地址查询能力，便于在无原生 Godot 运行时下执行单元测试。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Close()` | 关闭当前打开的广播与监听套接字。 |
| Method | `GetLocalAddresses()` | 返回本机全部网络接口地址列表。 Returns: 原始地址序列。 |
| Method | `TryOpenBroadcaster()` | 开启用于广播发送的 UDP 套接字并绑定临时端口。 Returns: 绑定成功返回 `true`；受沙箱或端口限制失败时返回 `false`。 |
| Method | `TryOpenListener(int port)` | 开启用于监听局域网广播的 UDP 套接字并绑定指定端口。 Returns: 绑定成功返回 `true`；端口被占用或受限时返回 `false`。 |
| Method | `TryReceivePacket(ref string senderIp, ref byte[] payload)` | 非阻塞尝试读取一条待处理的 UDP 数据报及其发送方 IP。 Returns: 读到数据包时返回 `true`；队列为空时返回 `false`。 |
| Method | `TrySendPacket(string address, int port, byte[] payload)` | 向指定目标地址与端口发送单个 UDP 数据报。 Returns: 发送成功返回 `true`。 |

### `LanAddressResolver` {#type-gframework-godot-networking-lan-lanaddressresolver}

从本机网卡地址列表中筛选并按局域网私网优先级排序的 IPv4 地址解析器。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `SelectPreferredIpv4Addresses(IEnumerable<string> rawAddresses)` | 按 `192.168.*` 优先、`10.*` 与 `172.16–31.*` 次之的顺序筛选本机私网 IPv4 地址； 自动过滤 IPv6、回环地址（`127.*`）与链路本地地址（`169.254.*`），无可用私网时回退至 `127.0.0.1`。 Returns: 去重后的优先局域网 IPv4 地址只读列表。 |

### `LanDiscoveredRoom<TBeacon>` {#type-gframework-godot-networking-lan-landiscoveredroom-1}

客机嗅探到的活跃局域网房间记录。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LanDiscoveredRoom(string RoomKey, string HostIp, TBeacon Beacon, double LastSeenSeconds)` | 客机嗅探到的活跃局域网房间记录。 |
| Property | `Beacon` | 解码后的业务信标载荷。 |
| Property | `HostIp` | 发送该信标的主机来源 IPv4 地址。 |
| Property | `LastSeenSeconds` | 本地单调时钟记录的最后一次收到信标的秒数。 |
| Property | `RoomKey` | 唯一标识该房间的去重键（默认基于来源 IP 或由调用方自定义）。 |

### `LanDiscoveryOptions` {#type-gframework-godot-networking-lan-landiscoveryoptions}

配置 `GodotLanDiscovery<T>` 的广播端口、协议魔数、心跳与过期参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `BroadcastAddress` | UDP 广播目标地址，默认 `"255.255.255.255"`。 |
| Property | `BroadcastIntervalSeconds` | 主机广播信标的发送间隔（秒），默认 `1.5`。 |
| Property | `Disabled` | 是否显式禁用局域网套接字（例如在无头冒烟或隔离验收模式下设置为 `true`）。 |
| Property | `MaxDiscoveredRooms` | 客机同时跟踪的活跃局域网房间上限，防止伪造广播无限膨胀内存，默认 `64`。 |
| Property | `MaxPacketBytes` | 允许接收和发送的单包最大字节数，默认 `4096`。 |
| Property | `MaxPacketsPerPoll` | 单次 `GodotLanDiscovery<T>.Poll(double)` 最多处理的 UDP 数据包数，默认 `32`。 |
| Property | `Port` | UDP 局域网发现端口，默认 `7789`。 |
| Property | `ProtocolMagic` | 区分不同应用或协议版本的信标前缀标识，默认 `"GFRAMEWORK_LAN_V1"`。 |
| Property | `RoomTimeoutSeconds` | 客机判定已发现房间超时的静默时长（秒），默认 `4.5`。 |
| Method | `Validate()` | 校验配置合法性，非法时抛出 `InvalidOperationException`。 |
