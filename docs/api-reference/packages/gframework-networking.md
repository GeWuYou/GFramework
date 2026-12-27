---
title: "GFramework.Networking API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Networking."
packages:
  - "GeWuYou.GFramework.Networking"
doc_type: "reference"
generated: true
---

# GFramework.Networking {#overview}

Engine-independent host seat authority, packet framing codecs, and loopback transport utilities for GFramework.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Networking` |
| Assembly | `GFramework.Networking` |
| Target Frameworks | `net8.0;net9.0;net10.0` |
| Namespaces | 4 |
| Documented Types | 17 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Networking.Authority`](#ns-gframework-networking-authority) | 6 |
| [`GFramework.Networking.Codec`](#ns-gframework-networking-codec) | 4 |
| [`GFramework.Networking.Replication`](#ns-gframework-networking-replication) | 2 |
| [`GFramework.Networking.Transport`](#ns-gframework-networking-transport) | 5 |

## `GFramework.Networking.Authority` {#ns-gframework-networking-authority}

### `HostSeatAuthority` {#type-gframework-networking-authority-hostseatauthority}

线程安全的联机主机席位权威实现，负责将传输对等体标识绑定到 1 起始席位、管理断线重连令牌、 维护单调递增的对局代数并协调战后全员确认屏障。

> 线程安全：全部公开属性与方法均由内部互斥锁保护，返回的集合与名册均为调用时刻的只读快照， 可在主循环与后台网络回调之间安全共享，但调用方仍需避免在外部持锁回调时重入产生死锁。
> 安全边界与失败模式：断线重连令牌默认使用 `RandomNumberGenerator` 生成并以 `CryptographicOperations.FixedTimeEquals(ReadOnlySpan<byte>, ReadOnlySpan<byte>)` 执行常量时间比对，避免时序侧信道； 权威层不会记录或输出任何令牌原文。若自定义令牌工厂返回空白或与其他席位重复的令牌， `HostSeatAuthority.BeginMatch(int?, bool, IReadOnlyDictionary<int, string>)` 与 `HostSeatAuthority.AdvanceGeneration(bool, bool)` 将抛出 `InvalidOperationException` 并保持既有对局状态不被部分破坏。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HostSeatAuthority(HostSeatAuthorityOptions options)` | 使用完整配置对象初始化主机席位权威。 |
| Constructor | `HostSeatAuthority(int maxSeats, int maxSupportedSeats)` | 使用指定的最大席位数与席位上限初始化主机席位权威。 |
| Property | `ActiveSeatCount` | Inherited documentation. |
| Property | `ConnectedRemotePeers` | Inherited documentation. |
| Property | `Generation` | Inherited documentation. |
| Property | `HasRemotePeer` | Inherited documentation. |
| Property | `LowestRemotePeerId` | Inherited documentation. |
| Property | `MatchStarted` | Inherited documentation. |
| Property | `MaxSeats` | Inherited documentation. |
| Property | `MaxSupportedSeats` | Inherited documentation. |
| Property | `RemotePeerIds` | Inherited documentation. |
| Method | `AdvanceGeneration(bool, bool)` | Inherited documentation. |
| Method | `BeginMatch(int?, bool, IReadOnlyDictionary<int, string>)` | Inherited documentation. |
| Method | `BuildRoster(bool)` | Inherited documentation. |
| Method | `ClearSeatMetadata(int)` | Inherited documentation. |
| Method | `CompactLobbySeats()` | Inherited documentation. |
| Method | `DetachRemotePeer(int, ref int, bool, bool)` | Inherited documentation. |
| Method | `EndMatch(bool)` | Inherited documentation. |
| Method | `GetPostMatchBarrierState()` | Inherited documentation. |
| Method | `GetReconnectToken(int)` | Inherited documentation. |
| Method | `GetSeatMetadataSnapshot(int)` | Inherited documentation. |
| Method | `RemoveSeatMetadata(int, string)` | Inherited documentation. |
| Method | `ResetPostMatchConfirmations()` | Inherited documentation. |
| Method | `RevokeReconnectToken(int)` | Inherited documentation. |
| Method | `SetPostMatchConfirmation(int, int, bool, bool, bool)` | Inherited documentation. |
| Method | `SetSeatMetadata(int, string, string)` | Inherited documentation. |
| Method | `TryAttachRemotePeer(int, ref int)` | Inherited documentation. |
| Method | `TryAttachRemotePeerToSeat(int, int)` | Inherited documentation. |
| Method | `TryGetPeerForSeat(int, ref int)` | Inherited documentation. |
| Method | `TryGetSeatForPeer(int, ref int)` | Inherited documentation. |
| Method | `TryGetSeatMetadata(int, string, ref string)` | Inherited documentation. |
| Method | `TryReconnectRemotePeer(int, string, bool, ref int, ref SeatReconnectRejectReason)` | Inherited documentation. |
| Method | `TrySetMaxSeats(int)` | Inherited documentation. |
| Method | `TrySetReconnectToken(int, string)` | Inherited documentation. |

### `HostSeatAuthorityOptions` {#type-gframework-networking-authority-hostseatauthorityoptions}

配置 `HostSeatAuthority` 的席位上限与断线重连令牌签发参数。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `MaxSeats` | 获取或初始化房间初始最大席位数（含主机，默认 2）。 |
| Property | `MaxSupportedSeats` | 获取或初始化权威实例支持的最大席位上限（默认 4）。 |
| Property | `ReconnectTokenByteLength` | 获取或初始化默认密码学随机重连令牌的字节长度（6..64，默认 16）。 |
| Property | `ReconnectTokenFactory` | 获取或初始化可选的自定义重连令牌工厂，入参为 1 起始远程席位编号。 |
| Method | `Validate(HostSeatAuthorityOptions options)` | 校验配置项边界是否合法。 |
| Field | `DefaultReconnectTokenByteLength` | 获取默认断线重连令牌随机字节长度（16 字节，对应 32 位十六进制字符串）。 |
| Field | `MaxReconnectTokenByteLength` | 获取允许配置的最大令牌随机字节长度。 |
| Field | `MinReconnectTokenByteLength` | 获取允许配置的最小令牌随机字节长度。 |

### `PeerSeatRateLimiter` {#type-gframework-networking-authority-peerseatratelimiter}

按席位隔离的冷却时间限频器，适用于战术信号标点、聊天气泡或高频控制请求的权威节流。

> 线程安全：全部方法均通过内部互斥锁同步。若外部时钟出现回拨（当前 ticks 小于上次记录值）， 限频器将放行本次请求并刷新基准时间，避免单个席位被永久锁定。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerSeatRateLimiter(TimeSpan cooldown)` | 使用指定冷却时长初始化按席位限频器。 |
| Property | `Cooldown` | 获取当前配置的冷却时长。 |
| Method | `Reset()` | 清除全部席位的冷却记录。 |
| Method | `ResetSeat(int seat)` | 清除指定席位的冷却记录。 Returns: 若存在记录并成功移除返回 `true`。 |
| Method | `TryConsume(int seat, long nowUtcTicks)` | 尝试在指定时间戳为某席位消耗一次配额。 Returns: 允许通过并已更新记录返回 `true`；处于冷却期内返回 `false`。 |

### `ReconnectGraceWindow` {#type-gframework-networking-authority-reconnectgracewindow}

在主机轮询线程跟踪一个席位的重连期限。多席位可各自持有窗口，暂停与结算由宿主决定。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `IsWaiting` | 等待尚未取消或到期。 |
| Property | `RemainingSeconds` | 剩余的精确秒数。 |
| Property | `Seat` | 当前等待的正数席位，空闲时为空。 |
| Property | `SecondsRemaining` | 用于显示倒计时的向上取整秒数。 |
| Method | `Advance(double deltaSeconds)` | 在等待期间推进真实时间。 Returns: 仅到期的那次调用返回真，之后窗口为空闲状态。 |
| Method | `Cancel(int seat)` | 仅取消匹配席位的等待。 Returns: 是否取消了等待。 |
| Method | `Reset()` | 切换会话或结束等待时清除计时。 |
| Method | `Start(int seat, double seconds)` | 用新的席位和时限替换当前等待窗口。 |

### `SeatCommandAcceptHandle` {#type-gframework-networking-authority-seatcommandaccepthandle}

标识一次被 `SeatCommandSequenceGuard<T>` 接受的命令序号记录， 用于确保 `SeatCommandSequenceGuard<T>.TryRecordVerdict(SeatCommandAcceptHandle, T)` 只能写入对应的接受代际， 避免在重置或恢复状态后被旧请求的迟到裁决覆盖。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SeatCommandAcceptHandle(int Seat, long Sequence, long AcceptToken)` | 标识一次被 `SeatCommandSequenceGuard<T>` 接受的命令序号记录， 用于确保 `SeatCommandSequenceGuard<T>.TryRecordVerdict(SeatCommandAcceptHandle, T)` 只能写入对应的接受代际， 避免在重置或恢复状态后被旧请求的迟到裁决覆盖。 |
| Property | `AcceptToken` | 单调递增的唯一接受代际标识。 |
| Property | `Seat` | 权威席位编号。 |
| Property | `Sequence` | 被接受的单调命令序号。 |

### `SeatCommandSequenceGuard<TVerdict>` {#type-gframework-networking-authority-seatcommandsequenceguard-1}

按席位维护单调递增命令序号与最近裁决缓存的权威防重放保护器。

> 线程安全：全部方法均通过内部互斥锁保护。每次 `SeatCommandSequenceGuard<T>.TryAccept(int, long, ref T, ref SeatCommandAcceptHandle)` 接受新序号时都会签发一个唯一的 `SeatCommandAcceptHandle`；调用方在完成领域执行后通过 `SeatCommandSequenceGuard<T>.TryRecordVerdict(SeatCommandAcceptHandle, T)` 提交该句柄，从而保证 `SeatCommandSequenceGuard<T>.Reset()` 或 `SeatCommandSequenceGuard<T>.RestoreSeatState(int, long)` 之前的迟到裁决无法覆盖重置后的新条目。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetLastSequence(int seat)` | 查询指定席位最近一次被接受的命令序号；尚无记录时返回 0。 Returns: 最近已接受的序号。 |
| Method | `Reset()` | 清空全部席位的序号与裁决缓存（并使此前签发的句柄全部失效）。 |
| Method | `RestoreSeatState(int seat, long lastSequence)` | 从检查点或持久化存档恢复某席位的最近已处理序号（不含旧裁决缓存，并使此前签发的句柄全部失效）。 |
| Method | `TryAccept(int seat, long sequence, ref TVerdict cachedVerdict, ref SeatCommandAcceptHandle acceptHandle)` | 检查指定席位提交的命令序号是否有效、可接受或命中幂等重放缓存。 Returns: 序号检查结果分类。 |
| Method | `TryRecordVerdict(SeatCommandAcceptHandle acceptHandle, TVerdict verdict)` | 使用 `SeatCommandSequenceGuard<T>.TryAccept(int, long, ref T, ref SeatCommandAcceptHandle)` 签发的唯一句柄记录权威裁决；若该条目已被后续序号、 `SeatCommandSequenceGuard<T>.Reset()` 或 `SeatCommandSequenceGuard<T>.RestoreSeatState(int, long)` 替换，则安全忽略并返回 `false`。 Returns: 成功写入当前条目返回 `true`；句柄过期或无效返回 `false`。 |

## `GFramework.Networking.Codec` {#ns-gframework-networking-codec}

### `CompressedPacketCodec<TEnvelope>` {#type-gframework-networking-codec-compressedpacketcodec-1}

为任意 `IPacketCodec<T>` 增加透明 Brotli 压缩分帧与解压炸弹防护的通用编解码装饰器。

> 线格式由 1 字节帧标志头与载荷主体构成：`0x00` 表示未经压缩的原始内层载荷（低于压缩阈值或压缩后未缩小时自动直通）； `0x01` 表示使用 Brotli 压缩的内层载荷。
> 当用于压缩大型权威状态快照时，建议将内层编解码器（例如 `JsonPacketCodec<T>`）的上限配置为 与 `CompressedPacketCodec<T>.MaxUncompressedBytes` 一致，并由本装饰器的 `CompressedPacketCodec<T>.MaxWirePayloadBytes` 约束实际网络传输字节数。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CompressedPacketCodec(IPacketCodec<TEnvelope> innerCodec, int maxWirePayloadBytes, int maxUncompressedBytes, int compressionThresholdBytes, CompressionLevel compressionLevel)` | 使用内层编解码器与压缩边界配置初始化压缩编解码装饰器。 |
| Property | `CompressionLevel` | 获取当前使用的 Brotli 压缩级别。 |
| Property | `CompressionThresholdBytes` | 获取启用压缩所需的最小原始载荷字节数。 |
| Property | `MaxUncompressedBytes` | 获取单条报文允许的最大未压缩字节数。 |
| Property | `MaxWirePayloadBytes` | 获取单条线上传输报文允许的最大字节数（含 1 字节帧头）。 |
| Method | `Encode(TEnvelope)` | Inherited documentation. |
| Method | `TryDecode(ReadOnlySpan<byte>, ref TEnvelope, ref string)` | Inherited documentation. |
| Method | `TryEncode(TEnvelope, ref byte[], ref string)` | Inherited documentation. |

### `DelegatePacketCodec<TEnvelope>` {#type-gframework-networking-codec-delegatepacketcodec-1}

基于自定义编码与解码委托实现的轻量级协议编解码器，统一执行非空与最大载荷字节上限校验。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DelegatePacketCodec(Func<TEnvelope, byte[]> encoder, PacketDecodeDelegate<TEnvelope> decoder, int maxPayloadBytes)` | 使用自定义编码与解码委托初始化编解码器。 |
| Property | `MaxPayloadBytes` | 获取单条协议报文允许的最大字节数。 |
| Method | `Encode(TEnvelope)` | Inherited documentation. |
| Method | `TryDecode(ReadOnlySpan<byte>, ref TEnvelope, ref string)` | Inherited documentation. |
| Method | `TryEncode(TEnvelope, ref byte[], ref string)` | Inherited documentation. |

### `JsonPacketCodec<TEnvelope>` {#type-gframework-networking-codec-jsonpacketcodec-1}

基于 `JsonTypeInfo<T>` 的零反射、AOT 友好 UTF-8 JSON 协议报文编解码器。

> 该编解码器不调用基于反射的 `JsonSerializer` 重载，要求调用方显式传入由 `JsonSerializerContext` 生成的 `JsonTypeInfo<T>`，并在编码与解码边界统一施加最大载荷限制与可选结构校验。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `JsonPacketCodec(JsonTypeInfo<TEnvelope> typeInfo, int maxPayloadBytes, Func<TEnvelope, string> validator)` | 使用源生成的 JSON 类型元数据与可选结构校验器初始化编解码器。 |
| Property | `MaxPayloadBytes` | 获取单条报文允许的最大 UTF-8 字节数。 |
| Method | `Encode(TEnvelope)` | Inherited documentation. |
| Method | `TryDecode(ReadOnlySpan<byte>, ref TEnvelope, ref string)` | Inherited documentation. |
| Method | `TryEncode(TEnvelope, ref byte[], ref string)` | Inherited documentation. |

### `PacketDecodeDelegate<TEnvelope>` {#type-gframework-networking-codec-packetdecodedelegate-1}

表示将原始字节载荷安全解码为强类型协议信封的委托签名。

## `GFramework.Networking.Replication` {#ns-gframework-networking-replication}

### `AuthoritativePeerReplicationTracker` {#type-gframework-networking-replication-authoritativepeerreplicationtracker}

引擎无关的权威主机对等体复制状态追踪器：按对等体维护全量基线需求标记、已发送与已确认逻辑刻、 连续发送失败计数及累计出站流量，供主机复制引擎决定向每个客机下发全量快照还是增量帧。

> 线程安全：全部公开属性与方法均由内部互斥锁同步，返回的快照集合均为调用时刻的不可变副本， 可安全在主仿真线程与网络轮询/诊断线程之间并发访问。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `TrackedPeerCount` | 获取当前追踪的远程对等体数量。 |
| Method | `CaptureSnapshots()` | 获取所有已追踪对等体的只读状态快照（按 PeerId 升序）。 Returns: 只读状态列表。 |
| Method | `Clear()` | 清空全部对等体追踪记录。 |
| Method | `MarkAllFullSyncRequired()` | 标记全部已追踪对等体均需重新接收全量快照（如切图、读档或重开对局）。 |
| Method | `MarkFullSyncRequired(int peerId)` | 标记指定对等体下一次必须接收全量快照。 |
| Method | `MutablePeerState.ToSnapshot()` | 将当前可变状态投影为不可变快照结构体。 Returns: 只读状态快照。 |
| Method | `RecordAck(int peerId, long acknowledgedTick)` | 记录远端对等体确认收到的最新逻辑刻（单调不减）。 |
| Method | `RecordDelivery(int peerId, long tick, bool isFullSync, bool succeeded, int encodedByteCount)` | 记录一次出站快照或增量帧的发送结果；若发送失败则自动递增连续失败计数并按需回退到全量同步。 |
| Method | `RemovePeer(int peerId)` | 停止追踪已断开连接的远程对等体。 Returns: 曾被追踪并成功移除返回 `true`。 |
| Method | `RequiresFullSync(int peerId)` | 查询指定对等体当前是否需要发送全量快照。 Returns: 未追踪或需要全量同步时返回 `true`。 |
| Method | `TrackPeer(int peerId)` | 开始追踪一个新连入的远程对等体（默认标记需要发送初始全量快照）。 |
| Method | `TryGetState(int peerId, ref PeerReplicationState snapshot)` | 获取指定对等体的当前复制状态快照。 Returns: 对等体正在被追踪返回 `true`。 |
| Field | `MutablePeerState.ConsecutiveSendFailures` | 连续发送失败次数。 |
| Field | `MutablePeerState.LastAcknowledgedTick` | 远端已确认的最新逻辑刻。 |
| Field | `MutablePeerState.LastSentTick` | 最近一次成功发送的逻辑刻。 |
| Field | `MutablePeerState.PeerId` | 对等体标识。 |
| Field | `MutablePeerState.RequiresFullSync` | 下一次下发是否需要全量基线快照。 |
| Field | `MutablePeerState.TotalBytesSent` | 累计成功发送字节总数。 |

### `PeerReplicationState` {#type-gframework-networking-replication-peerreplicationstate}

单个远程对等体在权威主机同步引擎中的只读状态快照。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerReplicationState(int PeerId, long LastSentTick, long LastAcknowledgedTick, bool RequiresFullSync, int ConsecutiveSendFailures, long TotalBytesSent)` | 单个远程对等体在权威主机同步引擎中的只读状态快照。 |
| Property | `ConsecutiveSendFailures` | 连续发送失败次数。 |
| Property | `LastAcknowledgedTick` | 远端已确认收到的最新逻辑刻。 |
| Property | `LastSentTick` | 最近一次成功发送的逻辑刻。 |
| Property | `PeerId` | 远程对等体标识。 |
| Property | `RequiresFullSync` | 下一次同步是否必须发送完整基线快照而非增量补丁。 |
| Property | `TotalBytesSent` | 累计成功发送的字节数。 |

## `GFramework.Networking.Transport` {#ns-gframework-networking-transport}

### `InMemoryPeerTransport<TEnvelope>` {#type-gframework-networking-transport-inmemorypeertransport-1}

由 `InMemoryPeerTransportHub<T>` 创建的单个进程内环回对等传输端。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `AssignedPeerId` | 获取客户端端由枢纽分配的对等体标识；主机端或未连接时为 `null`。 |
| Property | `CanReconnect` | Inherited documentation. |
| Property | `ConnectedPeers` | Inherited documentation. |
| Property | `ConnectionState` | Inherited documentation. |
| Property | `EndpointAddress` | Inherited documentation. |
| Property | `EndpointPort` | Inherited documentation. |
| Property | `Hub` | 获取创建并托管当前环回传输端的所属枢纽实例。 |
| Property | `IsActive` | Inherited documentation. |
| Property | `IsConnected` | Inherited documentation. |
| Property | `IsHost` | Inherited documentation. |
| Property | `MaxClients` | 获取主机端当前允许同时连接的最大远程客户端数量。 |
| Property | `RemotePeerId` | Inherited documentation. |
| Method | `Close()` | Inherited documentation. |
| Method | `CreateClient(InMemoryPeerTransportHub<TEnvelope> hub, string hostAddress, int port, double connectTimeoutSeconds)` | 创建绑定到指定枢纽的客户端侧环回传输实例。 Returns: 新的客户端侧环回传输实例。 |
| Method | `CreateHost(InMemoryPeerTransportHub<TEnvelope> hub, int maxClients, int port)` | 创建绑定到指定枢纽的主机侧环回传输实例。 Returns: 新的主机侧环回传输实例。 |
| Method | `DiscardQueuedPackets()` | 清空尚未投递的待读报文（用于强制断开语义）。 |
| Method | `DisconnectPeer(int, bool)` | Inherited documentation. |
| Method | `DisconnectPeerAfterFlush(int)` | Inherited documentation. |
| Method | `Dispose()` | Inherited documentation. |
| Method | `EnqueueHostPeerConnected(int peerId)` | 在主机事件队列中排入一条远程对等体连入通知。 |
| Method | `EnqueueHostPeerDisconnected(int peerId, PeerDisconnectReason reason)` | 在主机事件队列中排入一条远程对等体断开通知。 |
| Method | `EnqueuePacket(int senderPeerId, byte[] payload)` | 将一条编码后的原始字节载荷写入接收队列。 |
| Method | `MarkPendingConnected(int assignedPeerId)` | 标记客户端已被主机接纳，等待下次 `InMemoryPeerTransport<T>.Poll(double)` 触发连接建立事件。 |
| Method | `Poll(double)` | Inherited documentation. |
| Method | `ScheduleConnectFailure(PeerDisconnectReason reason)` | 排入一次客户端建连失败事件，将在下次 `InMemoryPeerTransport<T>.Poll(double)` 时触发。 |
| Method | `ScheduleHostDisconnect(PeerDisconnectReason reason)` | 排入一次主机侧断开通知，将在客户端排空现有收件箱后于 `InMemoryPeerTransport<T>.Poll(double)` 时触发。 |
| Method | `Send(TEnvelope, int, bool)` | Inherited documentation. |
| Method | `SetMaxClients(int maxClients)` | 在主机模式下调整可接纳的客户端上限。 |
| Method | `TryBroadcast(TEnvelope, ICollection<PeerSendOutcome>, bool)` | Inherited documentation. |
| Method | `TryReconnect()` | Inherited documentation. |
| Method | `TrySend(TEnvelope, int, bool)` | Inherited documentation. |
| Event | `Disconnected` | Inherited documentation. |
| Event | `MessageDecodeFailed` | Inherited documentation. |
| Event | `MessageReceived` | Inherited documentation. |
| Event | `PacketSendFailed` | Inherited documentation. |
| Event | `PeerConnected` | Inherited documentation. |
| Event | `PeerDisconnected` | Inherited documentation. |

### `InMemoryPeerTransportHub<TEnvelope>` {#type-gframework-networking-transport-inmemorypeertransporthub-1}

基于真实 `IPacketCodec<T>` 编解码的进程内环回传输枢纽， 用于在无引擎、无真实套接字的纯 C# 测试中确定性地验证主机与多客机联机流程。

> 线程安全：该测试与模拟枢纽面向单线程确定性测试循环设计，不保证跨线程并发调用的安全性。 所有报文均先经由 `IPacketCodec<T>` 序列化为独立字节数组并写入接收队列， 再在接收方显式调用 `IPeerTransport<T>.Poll(double)` 时解码并派发事件。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemoryPeerTransportHub(IPacketCodec<TEnvelope> codec)` | 使用指定协议编解码器初始化内存环回传输枢纽。 |
| Property | `Codec` | 获取枢纽使用的协议报文编解码器。 |
| Property | `Host` | 获取当前已绑定的活动主机传输；无主机时为 `null`。 |
| Method | `CreateClient(string hostAddress, int port, double connectTimeoutSeconds)` | 创建一个客户端环回传输端，并尝试连接当前活动主机。 Returns: 新的客户端环回传输实例。 |
| Method | `CreateHost(int maxClients, int port)` | 创建并激活一个新的主机环回传输端（自动关闭旧主机）。 Returns: 新的主机环回传输实例。 |
| Method | `DisconnectClientFromHost(int peerId, bool flushQueuedPackets)` | 由主机侧发起断开指定客户端，并按冲刷策略保留或丢弃其尚未读取的收件箱报文。 |
| Method | `InjectRawPacket(InMemoryPeerTransport<TEnvelope> target, int senderPeerId, byte[] rawPayload)` | 向指定目标端注入原始字节载荷，用于测试损坏报文与 `IPeerTransport<T>.MessageDecodeFailed` 路径。 |
| Method | `NotifyClientClosed(InMemoryPeerTransport<TEnvelope> client)` | 在客户端主动关闭时将其从枢纽移除并通知主机。 |
| Method | `NotifyHostClosed(InMemoryPeerTransport<TEnvelope> host)` | 在主机主动关闭时解除枢纽绑定并向所有在线客户端排入主机断开事件。 |
| Method | `TryConnectClient(InMemoryPeerTransport<TEnvelope> client)` | 尝试将客户端环回端接入当前活动主机，并在房间满员时排入拒连通知。 Returns: 接入成功返回 `true`，否则返回 `false`。 |
| Method | `TrySendFromClient(InMemoryPeerTransport<TEnvelope> client, byte[] payload)` | 将客户端编码后的字节报文投递至当前活动主机收件箱。 Returns: 成功入队返回 `true`；主机关闭或客户端席位已移除时返回 `false`。 |
| Method | `TrySendFromHostToPeer(int targetPeerId, byte[] payload)` | 将主机编码后的字节报文投递至指定客户端收件箱。 Returns: 成功入队返回 `true`；目标客户端已关闭或不存在时返回 `false`。 |

### `PeerReconnectCoordinator` {#type-gframework-networking-transport-peerreconnectcoordinator}

管理已建立会话的手动重连。游戏负责凭证、消息验证、订阅解绑及传输关闭。

> 仅在轮询线程使用。每次订阅应捕获该次尝试编号，避免迟到回调推进新的尝试。不同阶段共用一次超时预算。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerReconnectCoordinator(double timeoutSeconds)` | 为已连接的客户端创建协调器。 |
| Property | `Attempt` | 每次发起时递增的本地编号，不需要写入网络协议。 |
| Property | `IsReconnecting` | 连接、握手或状态恢复正在进行。 |
| Property | `Phase` | 当前会话的恢复阶段。 |
| Method | `Advance(double deltaSeconds)` | 以主机循环的真实时间推进超时。到期后由调用者关闭传输并报告错误。 Returns: 仅发生超时的那次调用返回真。 |
| Method | `BeginRestore(long attempt)` | 握手内容通过应用校验后开始恢复。 Returns: 是否允许应用此次恢复数据。 |
| Method | `CanStart(IPeerConnectionStatus status)` | 查询手动尝试的可用性，调用方另行检查业务资格。 Returns: 仅掉线或失败且底层允许时为真。 |
| Method | `Complete(long attempt)` | 应用已恢复所有状态时重新开放会话。 Returns: 是否完成当前尝试。 |
| Method | `Disconnect()` | 报告当前会话掉线。仅针对当前传输调用；尝试的异步失败请使用带编号的 Fail。 |
| Method | `Fail(long attempt)` | 拒绝或取消当前尝试，不自动重试。 Returns: 是否终止了当前尝试。 |
| Method | `OnConnected(long attempt)` | 接收底层连通通知，仅首次成功转换时发送握手。 Returns: 是否进入握手阶段。 |
| Method | `Stop()` | 永久停止此协调器。新会话应使用新实例。 |
| Method | `TryStart(Func<bool> connect, IPeerConnectionStatus status)` | 尝试连接一次，保留同步回调产生的阶段变化。连接异常在标记失败后向上传播。 Returns: 本次尝试已启动且未被同步取消或拒绝。 |

### `PeerReconnectPhase` {#type-gframework-networking-transport-peerreconnectphase}

区分底层连接、协议握手与应用状态恢复。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AwaitingHandshake` | 等待业务握手确认。 |
| Field | `Connected` | 会话可用。 |
| Field | `Connecting` | 等待底层连接。 |
| Field | `Disconnected` | 意外掉线，等待手动操作。 |
| Field | `Failed` | 尝试失败，可重新检查资格。 |
| Field | `Restoring` | 正在恢复状态。 |
| Field | `Stopped` | 不再接受任何尝试。 |

### `ReconnectTimer` {#type-gframework-networking-transport-reconnecttimer}

为主机与客户端提供一致的重连倒计时边界。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Advance(double remaining, double deltaSeconds)` | 扣除本轮耗时；按本次耗时的相对精度吸收倒计时尾差。 Returns: 非负剩余秒数。 |
