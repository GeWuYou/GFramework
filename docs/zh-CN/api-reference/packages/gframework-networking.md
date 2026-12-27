---
title: "GFramework.Networking API 参考"
description: "GeWuYou.GFramework.Networking 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Networking"
doc_type: "reference"
generated: true
---

# GFramework.Networking API 参考 {#overview}

Engine-independent host seat authority, packet framing codecs, and loopback transport utilities for GFramework.

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Networking` |
| 程序集 | `GFramework.Networking` |
| 目标框架 | `net8.0;net9.0;net10.0` |
| 命名空间数 | 4 |
| 已记录类型数 | 17 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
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

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HostSeatAuthority(HostSeatAuthorityOptions options)` | 使用完整配置对象初始化主机席位权威。 |
| 构造函数 | `HostSeatAuthority(int maxSeats, int maxSupportedSeats)` | 使用指定的最大席位数与席位上限初始化主机席位权威。 |
| 属性 | `ActiveSeatCount` | 继承自基类或接口文档。 |
| 属性 | `ConnectedRemotePeers` | 继承自基类或接口文档。 |
| 属性 | `Generation` | 继承自基类或接口文档。 |
| 属性 | `HasRemotePeer` | 继承自基类或接口文档。 |
| 属性 | `LowestRemotePeerId` | 继承自基类或接口文档。 |
| 属性 | `MatchStarted` | 继承自基类或接口文档。 |
| 属性 | `MaxSeats` | 继承自基类或接口文档。 |
| 属性 | `MaxSupportedSeats` | 继承自基类或接口文档。 |
| 属性 | `RemotePeerIds` | 继承自基类或接口文档。 |
| 方法 | `AdvanceGeneration(bool, bool)` | 继承自基类或接口文档。 |
| 方法 | `BeginMatch(int?, bool, IReadOnlyDictionary<int, string>)` | 继承自基类或接口文档。 |
| 方法 | `BuildRoster(bool)` | 继承自基类或接口文档。 |
| 方法 | `ClearSeatMetadata(int)` | 继承自基类或接口文档。 |
| 方法 | `CompactLobbySeats()` | 继承自基类或接口文档。 |
| 方法 | `DetachRemotePeer(int, ref int, bool, bool)` | 继承自基类或接口文档。 |
| 方法 | `EndMatch(bool)` | 继承自基类或接口文档。 |
| 方法 | `GetPostMatchBarrierState()` | 继承自基类或接口文档。 |
| 方法 | `GetReconnectToken(int)` | 继承自基类或接口文档。 |
| 方法 | `GetSeatMetadataSnapshot(int)` | 继承自基类或接口文档。 |
| 方法 | `RemoveSeatMetadata(int, string)` | 继承自基类或接口文档。 |
| 方法 | `ResetPostMatchConfirmations()` | 继承自基类或接口文档。 |
| 方法 | `RevokeReconnectToken(int)` | 继承自基类或接口文档。 |
| 方法 | `SetPostMatchConfirmation(int, int, bool, bool, bool)` | 继承自基类或接口文档。 |
| 方法 | `SetSeatMetadata(int, string, string)` | 继承自基类或接口文档。 |
| 方法 | `TryAttachRemotePeer(int, ref int)` | 继承自基类或接口文档。 |
| 方法 | `TryAttachRemotePeerToSeat(int, int)` | 继承自基类或接口文档。 |
| 方法 | `TryGetPeerForSeat(int, ref int)` | 继承自基类或接口文档。 |
| 方法 | `TryGetSeatForPeer(int, ref int)` | 继承自基类或接口文档。 |
| 方法 | `TryGetSeatMetadata(int, string, ref string)` | 继承自基类或接口文档。 |
| 方法 | `TryReconnectRemotePeer(int, string, bool, ref int, ref SeatReconnectRejectReason)` | 继承自基类或接口文档。 |
| 方法 | `TrySetMaxSeats(int)` | 继承自基类或接口文档。 |
| 方法 | `TrySetReconnectToken(int, string)` | 继承自基类或接口文档。 |

### `HostSeatAuthorityOptions` {#type-gframework-networking-authority-hostseatauthorityoptions}

配置 `HostSeatAuthority` 的席位上限与断线重连令牌签发参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `MaxSeats` | 获取或初始化房间初始最大席位数（含主机，默认 2）。 |
| 属性 | `MaxSupportedSeats` | 获取或初始化权威实例支持的最大席位上限（默认 4）。 |
| 属性 | `ReconnectTokenByteLength` | 获取或初始化默认密码学随机重连令牌的字节长度（6..64，默认 16）。 |
| 属性 | `ReconnectTokenFactory` | 获取或初始化可选的自定义重连令牌工厂，入参为 1 起始远程席位编号。 |
| 方法 | `Validate(HostSeatAuthorityOptions options)` | 校验配置项边界是否合法。 |
| 字段 | `DefaultReconnectTokenByteLength` | 获取默认断线重连令牌随机字节长度（16 字节，对应 32 位十六进制字符串）。 |
| 字段 | `MaxReconnectTokenByteLength` | 获取允许配置的最大令牌随机字节长度。 |
| 字段 | `MinReconnectTokenByteLength` | 获取允许配置的最小令牌随机字节长度。 |

### `PeerSeatRateLimiter` {#type-gframework-networking-authority-peerseatratelimiter}

按席位隔离的冷却时间限频器，适用于战术信号标点、聊天气泡或高频控制请求的权威节流。

> 线程安全：全部方法均通过内部互斥锁同步。若外部时钟出现回拨（当前 ticks 小于上次记录值）， 限频器将放行本次请求并刷新基准时间，避免单个席位被永久锁定。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerSeatRateLimiter(TimeSpan cooldown)` | 使用指定冷却时长初始化按席位限频器。 |
| 属性 | `Cooldown` | 获取当前配置的冷却时长。 |
| 方法 | `Reset()` | 清除全部席位的冷却记录。 |
| 方法 | `ResetSeat(int seat)` | 清除指定席位的冷却记录。 返回：若存在记录并成功移除返回 `true`。 |
| 方法 | `TryConsume(int seat, long nowUtcTicks)` | 尝试在指定时间戳为某席位消耗一次配额。 返回：允许通过并已更新记录返回 `true`；处于冷却期内返回 `false`。 |

### `ReconnectGraceWindow` {#type-gframework-networking-authority-reconnectgracewindow}

在主机轮询线程跟踪一个席位的重连期限。多席位可各自持有窗口，暂停与结算由宿主决定。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsWaiting` | 等待尚未取消或到期。 |
| 属性 | `RemainingSeconds` | 剩余的精确秒数。 |
| 属性 | `Seat` | 当前等待的正数席位，空闲时为空。 |
| 属性 | `SecondsRemaining` | 用于显示倒计时的向上取整秒数。 |
| 方法 | `Advance(double deltaSeconds)` | 在等待期间推进真实时间。 返回：仅到期的那次调用返回真，之后窗口为空闲状态。 |
| 方法 | `Cancel(int seat)` | 仅取消匹配席位的等待。 返回：是否取消了等待。 |
| 方法 | `Reset()` | 切换会话或结束等待时清除计时。 |
| 方法 | `Start(int seat, double seconds)` | 用新的席位和时限替换当前等待窗口。 |

### `SeatCommandAcceptHandle` {#type-gframework-networking-authority-seatcommandaccepthandle}

标识一次被 `SeatCommandSequenceGuard<T>` 接受的命令序号记录， 用于确保 `SeatCommandSequenceGuard<T>.TryRecordVerdict(SeatCommandAcceptHandle, T)` 只能写入对应的接受代际， 避免在重置或恢复状态后被旧请求的迟到裁决覆盖。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SeatCommandAcceptHandle(int Seat, long Sequence, long AcceptToken)` | 标识一次被 `SeatCommandSequenceGuard<T>` 接受的命令序号记录， 用于确保 `SeatCommandSequenceGuard<T>.TryRecordVerdict(SeatCommandAcceptHandle, T)` 只能写入对应的接受代际， 避免在重置或恢复状态后被旧请求的迟到裁决覆盖。 |
| 属性 | `AcceptToken` | 单调递增的唯一接受代际标识。 |
| 属性 | `Seat` | 权威席位编号。 |
| 属性 | `Sequence` | 被接受的单调命令序号。 |

### `SeatCommandSequenceGuard<TVerdict>` {#type-gframework-networking-authority-seatcommandsequenceguard-1}

按席位维护单调递增命令序号与最近裁决缓存的权威防重放保护器。

> 线程安全：全部方法均通过内部互斥锁保护。每次 `SeatCommandSequenceGuard<T>.TryAccept(int, long, ref T, ref SeatCommandAcceptHandle)` 接受新序号时都会签发一个唯一的 `SeatCommandAcceptHandle`；调用方在完成领域执行后通过 `SeatCommandSequenceGuard<T>.TryRecordVerdict(SeatCommandAcceptHandle, T)` 提交该句柄，从而保证 `SeatCommandSequenceGuard<T>.Reset()` 或 `SeatCommandSequenceGuard<T>.RestoreSeatState(int, long)` 之前的迟到裁决无法覆盖重置后的新条目。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GetLastSequence(int seat)` | 查询指定席位最近一次被接受的命令序号；尚无记录时返回 0。 返回：最近已接受的序号。 |
| 方法 | `Reset()` | 清空全部席位的序号与裁决缓存（并使此前签发的句柄全部失效）。 |
| 方法 | `RestoreSeatState(int seat, long lastSequence)` | 从检查点或持久化存档恢复某席位的最近已处理序号（不含旧裁决缓存，并使此前签发的句柄全部失效）。 |
| 方法 | `TryAccept(int seat, long sequence, ref TVerdict cachedVerdict, ref SeatCommandAcceptHandle acceptHandle)` | 检查指定席位提交的命令序号是否有效、可接受或命中幂等重放缓存。 返回：序号检查结果分类。 |
| 方法 | `TryRecordVerdict(SeatCommandAcceptHandle acceptHandle, TVerdict verdict)` | 使用 `SeatCommandSequenceGuard<T>.TryAccept(int, long, ref T, ref SeatCommandAcceptHandle)` 签发的唯一句柄记录权威裁决；若该条目已被后续序号、 `SeatCommandSequenceGuard<T>.Reset()` 或 `SeatCommandSequenceGuard<T>.RestoreSeatState(int, long)` 替换，则安全忽略并返回 `false`。 返回：成功写入当前条目返回 `true`；句柄过期或无效返回 `false`。 |

## `GFramework.Networking.Codec` {#ns-gframework-networking-codec}

### `CompressedPacketCodec<TEnvelope>` {#type-gframework-networking-codec-compressedpacketcodec-1}

为任意 `IPacketCodec<T>` 增加透明 Brotli 压缩分帧与解压炸弹防护的通用编解码装饰器。

> 线格式由 1 字节帧标志头与载荷主体构成：`0x00` 表示未经压缩的原始内层载荷（低于压缩阈值或压缩后未缩小时自动直通）； `0x01` 表示使用 Brotli 压缩的内层载荷。
> 当用于压缩大型权威状态快照时，建议将内层编解码器（例如 `JsonPacketCodec<T>`）的上限配置为 与 `CompressedPacketCodec<T>.MaxUncompressedBytes` 一致，并由本装饰器的 `CompressedPacketCodec<T>.MaxWirePayloadBytes` 约束实际网络传输字节数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CompressedPacketCodec(IPacketCodec<TEnvelope> innerCodec, int maxWirePayloadBytes, int maxUncompressedBytes, int compressionThresholdBytes, CompressionLevel compressionLevel)` | 使用内层编解码器与压缩边界配置初始化压缩编解码装饰器。 |
| 属性 | `CompressionLevel` | 获取当前使用的 Brotli 压缩级别。 |
| 属性 | `CompressionThresholdBytes` | 获取启用压缩所需的最小原始载荷字节数。 |
| 属性 | `MaxUncompressedBytes` | 获取单条报文允许的最大未压缩字节数。 |
| 属性 | `MaxWirePayloadBytes` | 获取单条线上传输报文允许的最大字节数（含 1 字节帧头）。 |
| 方法 | `Encode(TEnvelope)` | 继承自基类或接口文档。 |
| 方法 | `TryDecode(ReadOnlySpan<byte>, ref TEnvelope, ref string)` | 继承自基类或接口文档。 |
| 方法 | `TryEncode(TEnvelope, ref byte[], ref string)` | 继承自基类或接口文档。 |

### `DelegatePacketCodec<TEnvelope>` {#type-gframework-networking-codec-delegatepacketcodec-1}

基于自定义编码与解码委托实现的轻量级协议编解码器，统一执行非空与最大载荷字节上限校验。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DelegatePacketCodec(Func<TEnvelope, byte[]> encoder, PacketDecodeDelegate<TEnvelope> decoder, int maxPayloadBytes)` | 使用自定义编码与解码委托初始化编解码器。 |
| 属性 | `MaxPayloadBytes` | 获取单条协议报文允许的最大字节数。 |
| 方法 | `Encode(TEnvelope)` | 继承自基类或接口文档。 |
| 方法 | `TryDecode(ReadOnlySpan<byte>, ref TEnvelope, ref string)` | 继承自基类或接口文档。 |
| 方法 | `TryEncode(TEnvelope, ref byte[], ref string)` | 继承自基类或接口文档。 |

### `JsonPacketCodec<TEnvelope>` {#type-gframework-networking-codec-jsonpacketcodec-1}

基于 `JsonTypeInfo<T>` 的零反射、AOT 友好 UTF-8 JSON 协议报文编解码器。

> 该编解码器不调用基于反射的 `JsonSerializer` 重载，要求调用方显式传入由 `JsonSerializerContext` 生成的 `JsonTypeInfo<T>`，并在编码与解码边界统一施加最大载荷限制与可选结构校验。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `JsonPacketCodec(JsonTypeInfo<TEnvelope> typeInfo, int maxPayloadBytes, Func<TEnvelope, string> validator)` | 使用源生成的 JSON 类型元数据与可选结构校验器初始化编解码器。 |
| 属性 | `MaxPayloadBytes` | 获取单条报文允许的最大 UTF-8 字节数。 |
| 方法 | `Encode(TEnvelope)` | 继承自基类或接口文档。 |
| 方法 | `TryDecode(ReadOnlySpan<byte>, ref TEnvelope, ref string)` | 继承自基类或接口文档。 |
| 方法 | `TryEncode(TEnvelope, ref byte[], ref string)` | 继承自基类或接口文档。 |

### `PacketDecodeDelegate<TEnvelope>` {#type-gframework-networking-codec-packetdecodedelegate-1}

表示将原始字节载荷安全解码为强类型协议信封的委托签名。

## `GFramework.Networking.Replication` {#ns-gframework-networking-replication}

### `AuthoritativePeerReplicationTracker` {#type-gframework-networking-replication-authoritativepeerreplicationtracker}

引擎无关的权威主机对等体复制状态追踪器：按对等体维护全量基线需求标记、已发送与已确认逻辑刻、 连续发送失败计数及累计出站流量，供主机复制引擎决定向每个客机下发全量快照还是增量帧。

> 线程安全：全部公开属性与方法均由内部互斥锁同步，返回的快照集合均为调用时刻的不可变副本， 可安全在主仿真线程与网络轮询/诊断线程之间并发访问。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `TrackedPeerCount` | 获取当前追踪的远程对等体数量。 |
| 方法 | `CaptureSnapshots()` | 获取所有已追踪对等体的只读状态快照（按 PeerId 升序）。 返回：只读状态列表。 |
| 方法 | `Clear()` | 清空全部对等体追踪记录。 |
| 方法 | `MarkAllFullSyncRequired()` | 标记全部已追踪对等体均需重新接收全量快照（如切图、读档或重开对局）。 |
| 方法 | `MarkFullSyncRequired(int peerId)` | 标记指定对等体下一次必须接收全量快照。 |
| 方法 | `MutablePeerState.ToSnapshot()` | 将当前可变状态投影为不可变快照结构体。 返回：只读状态快照。 |
| 方法 | `RecordAck(int peerId, long acknowledgedTick)` | 记录远端对等体确认收到的最新逻辑刻（单调不减）。 |
| 方法 | `RecordDelivery(int peerId, long tick, bool isFullSync, bool succeeded, int encodedByteCount)` | 记录一次出站快照或增量帧的发送结果；若发送失败则自动递增连续失败计数并按需回退到全量同步。 |
| 方法 | `RemovePeer(int peerId)` | 停止追踪已断开连接的远程对等体。 返回：曾被追踪并成功移除返回 `true`。 |
| 方法 | `RequiresFullSync(int peerId)` | 查询指定对等体当前是否需要发送全量快照。 返回：未追踪或需要全量同步时返回 `true`。 |
| 方法 | `TrackPeer(int peerId)` | 开始追踪一个新连入的远程对等体（默认标记需要发送初始全量快照）。 |
| 方法 | `TryGetState(int peerId, ref PeerReplicationState snapshot)` | 获取指定对等体的当前复制状态快照。 返回：对等体正在被追踪返回 `true`。 |
| 字段 | `MutablePeerState.ConsecutiveSendFailures` | 连续发送失败次数。 |
| 字段 | `MutablePeerState.LastAcknowledgedTick` | 远端已确认的最新逻辑刻。 |
| 字段 | `MutablePeerState.LastSentTick` | 最近一次成功发送的逻辑刻。 |
| 字段 | `MutablePeerState.PeerId` | 对等体标识。 |
| 字段 | `MutablePeerState.RequiresFullSync` | 下一次下发是否需要全量基线快照。 |
| 字段 | `MutablePeerState.TotalBytesSent` | 累计成功发送字节总数。 |

### `PeerReplicationState` {#type-gframework-networking-replication-peerreplicationstate}

单个远程对等体在权威主机同步引擎中的只读状态快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerReplicationState(int PeerId, long LastSentTick, long LastAcknowledgedTick, bool RequiresFullSync, int ConsecutiveSendFailures, long TotalBytesSent)` | 单个远程对等体在权威主机同步引擎中的只读状态快照。 |
| 属性 | `ConsecutiveSendFailures` | 连续发送失败次数。 |
| 属性 | `LastAcknowledgedTick` | 远端已确认收到的最新逻辑刻。 |
| 属性 | `LastSentTick` | 最近一次成功发送的逻辑刻。 |
| 属性 | `PeerId` | 远程对等体标识。 |
| 属性 | `RequiresFullSync` | 下一次同步是否必须发送完整基线快照而非增量补丁。 |
| 属性 | `TotalBytesSent` | 累计成功发送的字节数。 |

## `GFramework.Networking.Transport` {#ns-gframework-networking-transport}

### `InMemoryPeerTransport<TEnvelope>` {#type-gframework-networking-transport-inmemorypeertransport-1}

由 `InMemoryPeerTransportHub<T>` 创建的单个进程内环回对等传输端。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `AssignedPeerId` | 获取客户端端由枢纽分配的对等体标识；主机端或未连接时为 `null`。 |
| 属性 | `CanReconnect` | 继承自基类或接口文档。 |
| 属性 | `ConnectedPeers` | 继承自基类或接口文档。 |
| 属性 | `ConnectionState` | 继承自基类或接口文档。 |
| 属性 | `EndpointAddress` | 继承自基类或接口文档。 |
| 属性 | `EndpointPort` | 继承自基类或接口文档。 |
| 属性 | `Hub` | 获取创建并托管当前环回传输端的所属枢纽实例。 |
| 属性 | `IsActive` | 继承自基类或接口文档。 |
| 属性 | `IsConnected` | 继承自基类或接口文档。 |
| 属性 | `IsHost` | 继承自基类或接口文档。 |
| 属性 | `MaxClients` | 获取主机端当前允许同时连接的最大远程客户端数量。 |
| 属性 | `RemotePeerId` | 继承自基类或接口文档。 |
| 方法 | `Close()` | 继承自基类或接口文档。 |
| 方法 | `CreateClient(InMemoryPeerTransportHub<TEnvelope> hub, string hostAddress, int port, double connectTimeoutSeconds)` | 创建绑定到指定枢纽的客户端侧环回传输实例。 返回：新的客户端侧环回传输实例。 |
| 方法 | `CreateHost(InMemoryPeerTransportHub<TEnvelope> hub, int maxClients, int port)` | 创建绑定到指定枢纽的主机侧环回传输实例。 返回：新的主机侧环回传输实例。 |
| 方法 | `DiscardQueuedPackets()` | 清空尚未投递的待读报文（用于强制断开语义）。 |
| 方法 | `DisconnectPeer(int, bool)` | 继承自基类或接口文档。 |
| 方法 | `DisconnectPeerAfterFlush(int)` | 继承自基类或接口文档。 |
| 方法 | `Dispose()` | 继承自基类或接口文档。 |
| 方法 | `EnqueueHostPeerConnected(int peerId)` | 在主机事件队列中排入一条远程对等体连入通知。 |
| 方法 | `EnqueueHostPeerDisconnected(int peerId, PeerDisconnectReason reason)` | 在主机事件队列中排入一条远程对等体断开通知。 |
| 方法 | `EnqueuePacket(int senderPeerId, byte[] payload)` | 将一条编码后的原始字节载荷写入接收队列。 |
| 方法 | `MarkPendingConnected(int assignedPeerId)` | 标记客户端已被主机接纳，等待下次 `InMemoryPeerTransport<T>.Poll(double)` 触发连接建立事件。 |
| 方法 | `Poll(double)` | 继承自基类或接口文档。 |
| 方法 | `ScheduleConnectFailure(PeerDisconnectReason reason)` | 排入一次客户端建连失败事件，将在下次 `InMemoryPeerTransport<T>.Poll(double)` 时触发。 |
| 方法 | `ScheduleHostDisconnect(PeerDisconnectReason reason)` | 排入一次主机侧断开通知，将在客户端排空现有收件箱后于 `InMemoryPeerTransport<T>.Poll(double)` 时触发。 |
| 方法 | `Send(TEnvelope, int, bool)` | 继承自基类或接口文档。 |
| 方法 | `SetMaxClients(int maxClients)` | 在主机模式下调整可接纳的客户端上限。 |
| 方法 | `TryBroadcast(TEnvelope, ICollection<PeerSendOutcome>, bool)` | 继承自基类或接口文档。 |
| 方法 | `TryReconnect()` | 继承自基类或接口文档。 |
| 方法 | `TrySend(TEnvelope, int, bool)` | 继承自基类或接口文档。 |
| 事件 | `Disconnected` | 继承自基类或接口文档。 |
| 事件 | `MessageDecodeFailed` | 继承自基类或接口文档。 |
| 事件 | `MessageReceived` | 继承自基类或接口文档。 |
| 事件 | `PacketSendFailed` | 继承自基类或接口文档。 |
| 事件 | `PeerConnected` | 继承自基类或接口文档。 |
| 事件 | `PeerDisconnected` | 继承自基类或接口文档。 |

### `InMemoryPeerTransportHub<TEnvelope>` {#type-gframework-networking-transport-inmemorypeertransporthub-1}

基于真实 `IPacketCodec<T>` 编解码的进程内环回传输枢纽， 用于在无引擎、无真实套接字的纯 C# 测试中确定性地验证主机与多客机联机流程。

> 线程安全：该测试与模拟枢纽面向单线程确定性测试循环设计，不保证跨线程并发调用的安全性。 所有报文均先经由 `IPacketCodec<T>` 序列化为独立字节数组并写入接收队列， 再在接收方显式调用 `IPeerTransport<T>.Poll(double)` 时解码并派发事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemoryPeerTransportHub(IPacketCodec<TEnvelope> codec)` | 使用指定协议编解码器初始化内存环回传输枢纽。 |
| 属性 | `Codec` | 获取枢纽使用的协议报文编解码器。 |
| 属性 | `Host` | 获取当前已绑定的活动主机传输；无主机时为 `null`。 |
| 方法 | `CreateClient(string hostAddress, int port, double connectTimeoutSeconds)` | 创建一个客户端环回传输端，并尝试连接当前活动主机。 返回：新的客户端环回传输实例。 |
| 方法 | `CreateHost(int maxClients, int port)` | 创建并激活一个新的主机环回传输端（自动关闭旧主机）。 返回：新的主机环回传输实例。 |
| 方法 | `DisconnectClientFromHost(int peerId, bool flushQueuedPackets)` | 由主机侧发起断开指定客户端，并按冲刷策略保留或丢弃其尚未读取的收件箱报文。 |
| 方法 | `InjectRawPacket(InMemoryPeerTransport<TEnvelope> target, int senderPeerId, byte[] rawPayload)` | 向指定目标端注入原始字节载荷，用于测试损坏报文与 `IPeerTransport<T>.MessageDecodeFailed` 路径。 |
| 方法 | `NotifyClientClosed(InMemoryPeerTransport<TEnvelope> client)` | 在客户端主动关闭时将其从枢纽移除并通知主机。 |
| 方法 | `NotifyHostClosed(InMemoryPeerTransport<TEnvelope> host)` | 在主机主动关闭时解除枢纽绑定并向所有在线客户端排入主机断开事件。 |
| 方法 | `TryConnectClient(InMemoryPeerTransport<TEnvelope> client)` | 尝试将客户端环回端接入当前活动主机，并在房间满员时排入拒连通知。 返回：接入成功返回 `true`，否则返回 `false`。 |
| 方法 | `TrySendFromClient(InMemoryPeerTransport<TEnvelope> client, byte[] payload)` | 将客户端编码后的字节报文投递至当前活动主机收件箱。 返回：成功入队返回 `true`；主机关闭或客户端席位已移除时返回 `false`。 |
| 方法 | `TrySendFromHostToPeer(int targetPeerId, byte[] payload)` | 将主机编码后的字节报文投递至指定客户端收件箱。 返回：成功入队返回 `true`；目标客户端已关闭或不存在时返回 `false`。 |

### `PeerReconnectCoordinator` {#type-gframework-networking-transport-peerreconnectcoordinator}

管理已建立会话的手动重连。游戏负责凭证、消息验证、订阅解绑及传输关闭。

> 仅在轮询线程使用。每次订阅应捕获该次尝试编号，避免迟到回调推进新的尝试。不同阶段共用一次超时预算。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerReconnectCoordinator(double timeoutSeconds)` | 为已连接的客户端创建协调器。 |
| 属性 | `Attempt` | 每次发起时递增的本地编号，不需要写入网络协议。 |
| 属性 | `IsReconnecting` | 连接、握手或状态恢复正在进行。 |
| 属性 | `Phase` | 当前会话的恢复阶段。 |
| 方法 | `Advance(double deltaSeconds)` | 以主机循环的真实时间推进超时。到期后由调用者关闭传输并报告错误。 返回：仅发生超时的那次调用返回真。 |
| 方法 | `BeginRestore(long attempt)` | 握手内容通过应用校验后开始恢复。 返回：是否允许应用此次恢复数据。 |
| 方法 | `CanStart(IPeerConnectionStatus status)` | 查询手动尝试的可用性，调用方另行检查业务资格。 返回：仅掉线或失败且底层允许时为真。 |
| 方法 | `Complete(long attempt)` | 应用已恢复所有状态时重新开放会话。 返回：是否完成当前尝试。 |
| 方法 | `Disconnect()` | 报告当前会话掉线。仅针对当前传输调用；尝试的异步失败请使用带编号的 Fail。 |
| 方法 | `Fail(long attempt)` | 拒绝或取消当前尝试，不自动重试。 返回：是否终止了当前尝试。 |
| 方法 | `OnConnected(long attempt)` | 接收底层连通通知，仅首次成功转换时发送握手。 返回：是否进入握手阶段。 |
| 方法 | `Stop()` | 永久停止此协调器。新会话应使用新实例。 |
| 方法 | `TryStart(Func<bool> connect, IPeerConnectionStatus status)` | 尝试连接一次，保留同步回调产生的阶段变化。连接异常在标记失败后向上传播。 返回：本次尝试已启动且未被同步取消或拒绝。 |

### `PeerReconnectPhase` {#type-gframework-networking-transport-peerreconnectphase}

区分底层连接、协议握手与应用状态恢复。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AwaitingHandshake` | 等待业务握手确认。 |
| 字段 | `Connected` | 会话可用。 |
| 字段 | `Connecting` | 等待底层连接。 |
| 字段 | `Disconnected` | 意外掉线，等待手动操作。 |
| 字段 | `Failed` | 尝试失败，可重新检查资格。 |
| 字段 | `Restoring` | 正在恢复状态。 |
| 字段 | `Stopped` | 不再接受任何尝试。 |

### `ReconnectTimer` {#type-gframework-networking-transport-reconnecttimer}

为主机与客户端提供一致的重连倒计时边界。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Advance(double remaining, double deltaSeconds)` | 扣除本轮耗时；按本次耗时的相对精度吸收倒计时尾差。 返回：非负剩余秒数。 |
