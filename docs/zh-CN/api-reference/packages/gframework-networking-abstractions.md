---
title: "GFramework.Networking.Abstractions API 参考"
description: "GeWuYou.GFramework.Networking.Abstractions 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Networking.Abstractions"
doc_type: "reference"
generated: true
---

# GFramework.Networking.Abstractions API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Networking.Abstractions` |
| 程序集 | `GFramework.Networking.Abstractions` |
| 目标框架 | `net10.0` |
| 命名空间数 | 2 |
| 已记录类型数 | 25 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Networking.Abstractions.Authority`](#ns-gframework-networking-abstractions-authority) | 7 |
| [`GFramework.Networking.Abstractions.Transport`](#ns-gframework-networking-abstractions-transport) | 18 |

## `GFramework.Networking.Abstractions.Authority` {#ns-gframework-networking-abstractions-authority}

### `HostPostMatchBarrierState` {#type-gframework-networking-abstractions-authority-hostpostmatchbarrierstate}

`public sealed class HostPostMatchBarrierState`

表示当前对局战后全员确认屏障的不可变状态快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HostPostMatchBarrierState(int generation, IReadOnlyList<int>? confirmedSeats, int requiredCount, bool allConfirmed)` | 初始化战后确认屏障状态快照。 |
| 属性 | `bool AllConfirmed { get; }` | 获取一个值，指示全部在线席位是否均已完成确认。 |
| 属性 | `int Generation { get; }` | 获取该屏障状态所属的对局代数。 |
| 属性 | `int RequiredCount { get; }` | 获取当前需要确认的在线席位总数。 |
| 属性 | `IReadOnlyList<int> ConfirmedSeats { get; }` | 获取已完成确认的在线席位只读列表。 |
| 方法 | `bool Equals(HostPostMatchBarrierState? other)` | 继承自基类或接口文档。 |
| 方法 | `int GetHashCode()` | 继承自基类或接口文档。 |

### `HostPostMatchDecision` {#type-gframework-networking-abstractions-authority-hostpostmatchdecision}

`public sealed class HostPostMatchDecision`

表示一次战后确认操作的权威裁决结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HostPostMatchDecision(bool Accepted, PostMatchConfirmationRejectReason RejectReason, HostPostMatchBarrierState? State)` | 表示一次战后确认操作的权威裁决结果。 |
| 属性 | `bool Accepted { get; init; }` | 本次确认状态变更是否被接受。 |
| 属性 | `HostPostMatchBarrierState? State { get; init; }` | 最新的屏障状态快照；当操作在校验早期被拒绝且无需返回状态时可为 `null`。 |
| 属性 | `PostMatchConfirmationRejectReason RejectReason { get; init; }` | 被拒绝时的标准原因；接受时为 `PostMatchConfirmationRejectReason.None`。 |

### `HostSeatRosterEntry` {#type-gframework-networking-abstractions-authority-hostseatrosterentry}

`public sealed class HostSeatRosterEntry`

表示权威房间席位名册中的单个席位快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HostSeatRosterEntry(int Seat, bool IsConnected, bool IsHost, int? PeerId)` | 表示权威房间席位名册中的单个席位快照。 |
| 属性 | `bool IsConnected { get; init; }` | 该席位当前是否在线。 |
| 属性 | `bool IsHost { get; init; }` | 该席位是否为权威主机。 |
| 属性 | `int Seat { get; init; }` | 1 起始的权威席位编号（主机固定为 1）。 |
| 属性 | `int? PeerId { get; init; }` | 当前绑定的传输对等体标识；离线席位为 `null`。 |

### `IHostSeatAuthority` {#type-gframework-networking-abstractions-authority-ihostseatauthority}

`public interface IHostSeatAuthority`

定义联机主机侧的席位绑定、断线重连令牌、对局代数与战后确认屏障权威契约。

> 所有远程命令都应通过 `IHostSeatAuthority.TryGetSeatForPeer(int, ref int)` 由受信任的传输对等体标识反查权威席位， 严禁采信客户端报文内自报的玩家或席位字段。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool HasRemotePeer { get; }` | 获取当前是否至少绑定了一名远程对等体。 |
| 属性 | `bool MatchStarted { get; }` | 获取当前是否处于已开局状态。 |
| 属性 | `int ActiveSeatCount { get; }` | 获取当前对局生效的席位总数；未开局时为 0。 |
| 属性 | `int Generation { get; }` | 获取单调递增的对局代数，用于过滤过期状态帧与旧局战后确认。 |
| 属性 | `int MaxSeats { get; }` | 获取当前房间允许的最大席位数（含主机，至少为 2）。 |
| 属性 | `int MaxSupportedSeats { get; }` | 获取该权威实例支持的席位上限。 |
| 属性 | `int? LowestRemotePeerId { get; }` | 获取当前最小的已绑定远程对等体标识；无远程对等体时为 `null`。 |
| 属性 | `IReadOnlyCollection<int> RemotePeerIds { get; }` | 获取当前已连接远程对等体标识的有序只读快照。 |
| 属性 | `IReadOnlyDictionary<int, int> ConnectedRemotePeers { get; }` | 获取当前已连接远程对等体标识到权威席位编号的只读快照。 |
| 方法 | `bool DetachRemotePeer(int peerId, out int detachedSeat, bool voluntaryLeave, bool clearPostMatchConfirmation)` | 释放已断开连接的远程对等体绑定。 返回：找到并释放绑定返回 `true`，否则返回 `false`。 |
| 方法 | `bool RemoveSeatMetadata(int seat, string key)` | 移除指定席位的单个元数据键。 返回：成功移除返回 `true`。 |
| 方法 | `bool RevokeReconnectToken(int seat)` | 吊销指定远程席位当前保留的断线重连令牌，使该席位不再接受旧令牌重连，并在离线时恢复为可普通接入的空位。 返回：该席位原先存在重连令牌并成功吊销时返回 `true`；否则返回 `false`。 |
| 方法 | `bool TryAttachRemotePeer(int peerId, out int assignedSeat)` | 将通过握手的远程对等体分配到最低空闲远程席位（开局前为 2..MaxSeats，开局后受限于 2..ActiveSeatCount， 且跳过已保留断线重连令牌的离线席位）。 返回：分配成功返回 `true`，否则返回 `false`。 |
| 方法 | `bool TryAttachRemotePeerToSeat(int peerId, int targetSeat)` | 将远程对等体直接绑定至指定的空闲远程席位（开局前为 2..MaxSeats，开局后受限于 2..ActiveSeatCount， 且开局后拒绝覆盖仍保留断线重连令牌的离线席位）。 返回：绑定成功返回 `true`，否则返回 `false`。 |
| 方法 | `bool TryGetPeerForSeat(int seat, out int peerId)` | 按席位编号反查当前绑定的传输对等体标识；席位 1 固定解析为主机保留标识。 返回：该席位当前在线返回 `true`，否则返回 `false`。 |
| 方法 | `bool TryGetSeatForPeer(int peerId, out int seat)` | 按受信任的对等体标识解析其权威绑定席位；主机保留标识固定解析为席位 1。 返回：找到有效绑定返回 `true`，否则返回 `false`。 |
| 方法 | `bool TryGetSeatMetadata(int seat, string key, out string value)` | 查询指定席位的元数据键值。 返回：存在该键返回 `true`。 |
| 方法 | `bool TryReconnectRemotePeer(int newPeerId, string? reconnectToken, bool matchEnded, out int reclaimedSeat, out SeatReconnectRejectReason rejectReason)` | 校验断线重连令牌并将新连入的远程对等体重新绑定到原离线席位。 返回：认领成功返回 `true`，否则返回 `false`。 |
| 方法 | `bool TrySetMaxSeats(int maxSeats)` | 在开局前动态调整房间最大席位数；不得小于当前已占用的最高席位。 返回：调整成功返回 `true`，否则返回 `false`。 |
| 方法 | `bool TrySetReconnectToken(int seat, string token)` | 显式为指定远程席位设置或替换断线重连令牌。 返回：设置成功返回 `true`，否则返回 `false`。 |
| 方法 | `HostPostMatchBarrierState GetPostMatchBarrierState()` | 获取当前战后全员确认屏障的权威快照。 返回：战后确认屏障状态。 |
| 方法 | `HostPostMatchDecision SetPostMatchConfirmation(int senderPeerId, int generation, bool confirmed, bool matchEnded, bool rejectWhenAlreadyCompleted)` | 记录或取消某个在线席位的战后退出确认状态，并返回当前权威屏障状态。 返回：战后确认裁决结果。 |
| 方法 | `int AdvanceGeneration(bool resetPostMatchConfirmations, bool reissueReconnectTokens)` | 在当前已开局会话内递增对局代数（如房主重开本局）。 返回：递增后的最新对局代数。 |
| 方法 | `int BeginMatch(int? activeSeatCount, bool issueReconnectTokens, IReadOnlyDictionary<int, string>? presetReconnectTokens)` | 标记对局正式开始、签发或应用断线重连令牌，并递增对局代数。 返回：递增后的最新对局代数。 |
| 方法 | `IReadOnlyDictionary<int, int> CompactLobbySeats()` | 在开局前将当前在线的远程席位紧缩到连续最低席位编号（`2..N`），并同步迁移对应席位元数据； 已开局或无需移动时返回空映射。 返回：发生变动的旧席位到新席位映射字典。 |
| 方法 | `IReadOnlyDictionary<string, string> GetSeatMetadataSnapshot(int seat)` | 获取指定席位全部元数据的只读快照副本。 返回：元数据只读字典快照。 |
| 方法 | `IReadOnlyList<HostSeatRosterEntry> BuildRoster(bool activeSeatsOnly)` | 构建当前房间席位名册的只读快照。 返回：按席位升序排列的只读名册。 |
| 方法 | `string? GetReconnectToken(int seat)` | 查询指定远程席位当前的断线重连令牌（仅供主机下发给对应席位，禁止写入日志）。 返回：令牌字符串；不存在时返回 `null`。 |
| 方法 | `void ClearSeatMetadata(int seat)` | 清空指定席位的全部元数据。 |
| 方法 | `void EndMatch(bool clearReconnectTokens)` | 结束当前对局并退回大厅态，清空战后确认状态。 |
| 方法 | `void ResetPostMatchConfirmations()` | 清空当前已记录的所有战后确认状态。 |
| 方法 | `void SetSeatMetadata(int seat, string key, string value)` | 为指定席位写入或覆盖键值展示元数据（例如昵称、准备状态、职业标识）。 |

### `PostMatchConfirmationRejectReason` {#type-gframework-networking-abstractions-authority-postmatchconfirmationrejectreason}

`public enum PostMatchConfirmationRejectReason`

表示主机权威拒绝一次战后全员确认操作的原因分类。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AlreadyCompleted` | 全部在线席位已完成确认，屏障不再接受状态变更。 |
| 字段 | `MatchNotEnded` | 对局尚未结束，当前不可提交战后确认。 |
| 字段 | `MatchNotStarted` | 对局尚未开始。 |
| 字段 | `None` | 操作已接受，无拒绝原因。 |
| 字段 | `StaleGeneration` | 请求携带的对局代数与当前权威代数不匹配。 |
| 字段 | `UnauthorizedPeer` | 发送方对等体未绑定至任何有效席位。 |

### `SeatReconnectRejectReason` {#type-gframework-networking-abstractions-authority-seatreconnectrejectreason}

`public enum SeatReconnectRejectReason`

表示主机权威拒绝远程对等体认领离线席位的原因分类。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `InvalidPeer` | 请求方的对等体标识无效（如小于等于主机保留标识）。 |
| 字段 | `InvalidToken` | 提供的重连令牌与任何席位均不匹配。 |
| 字段 | `MatchAlreadyEnded` | 对局已结束，不再允许重新接入。 |
| 字段 | `MatchNotStarted` | 对局尚未开始，当前不接受断线重连认领。 |
| 字段 | `MissingToken` | 未提供重连令牌。 |
| 字段 | `None` | 认领成功，无拒绝原因。 |
| 字段 | `PeerAlreadyBound` | 该对等体标识已绑定至某个席位。 |
| 字段 | `SeatAlreadyConnected` | 令牌对应的席位当前仍处于在线占用状态。 |

### `SequenceCheckOutcome` {#type-gframework-networking-abstractions-authority-sequencecheckoutcome}

`public enum SequenceCheckOutcome`

表示按席位单调序号检查一条远程命令请求时的结果分类。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Accepted` | 序号严格递增，允许执行命令。 |
| 字段 | `IdempotentReplay` | 序号等于最近一次已处理序号且存在缓存裁决，可直接返回幂等结果。 |
| 字段 | `InvalidSequence` | 序号本身非法（如小于等于 0 或等于 `long.MaxValue`）。 |
| 字段 | `Replayed` | 序号属于过期重放（小于最近已处理序号，或重复但无可用缓存裁决）。 |

## `GFramework.Networking.Abstractions.Transport` {#ns-gframework-networking-abstractions-transport}

### `IPacketCodec<TEnvelope>` {#type-gframework-networking-abstractions-transport-ipacketcodec-1}

`public interface IPacketCodec<TEnvelope>`

定义协议信封与原始字节载荷之间的双向编解码契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryDecode(ReadOnlySpan<byte> payload, out TEnvelope? envelope, out string? error)` | 尝试将原始字节载荷解码并校验为协议信封。 返回：解码与校验成功返回 `true`，否则返回 `false`。 |
| 方法 | `bool TryEncode(TEnvelope envelope, out byte[]? payload, out string? error)` | 尝试将协议信封编码为受上限约束的字节数组；超限或空载荷时返回 `false` 而非抛出异常。 返回：编码成功返回 `true`，否则返回 `false`。 |
| 方法 | `byte[] Encode(TEnvelope envelope)` | 将协议信封编码为受上限约束的字节数组。 返回：编码后的字节数组。 |

### `IPeerBroadcastReport<TEnvelope>` {#type-gframework-networking-abstractions-transport-ipeerbroadcastreport-1}

`public interface IPeerBroadcastReport<TEnvelope>`

可选的主机广播能力，向调用方报告每次广播中逐个对等体的传输提交结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `PeerSendResult TryBroadcast(TEnvelope envelope, ICollection<PeerSendOutcome> outcomes, bool reliable)` | 编码一次并向已连接对等体广播，同时填充实际尝试提交的目标结果。 返回：与 `IPeerTransport<T>.TrySend(T, int, bool)` 广播一致的汇总结果。 |

### `IPeerConnectionStatus` {#type-gframework-networking-abstractions-transport-ipeerconnectionstatus}

`public interface IPeerConnectionStatus`

可选的传输层状态查询。连接成功不代表上层握手或数据恢复完成。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool CanReconnect { get; }` | 当前传输是否允许尝试重新连接。业务层仍需检查凭证和会话资格。 |
| 属性 | `PeerConnectionState ConnectionState { get; }` | 读取当前传输状态，轮询型实现仅在宿主线程上查询。 |

### `IPeerTransport<TEnvelope>` {#type-gframework-networking-abstractions-transport-ipeertransport-1}

`public interface IPeerTransport<TEnvelope>`

定义引擎无关、按帧轮询驱动的对等体消息传输抽象。

> 实现应自主管理底层套接字或会话连接，避免隐式篡改宿主引擎的全局多人网络状态。 所有连接状态推进与入站事件回调均在调用方显式调用 `IPeerTransport<T>.Poll(double)` 时按确定性顺序触发； 出站发送失败事件 `IPeerTransport<T>.PacketSendFailed` 除外，它可在 `IPeerTransport<T>.Send(T, int, bool)` 返回前同步触发（即使不在 `IPeerTransport<T>.Poll(double)` 内）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsActive { get; }` | 获取底层监听或客户端连接句柄是否处于活动状态。 |
| 属性 | `bool IsConnected { get; }` | 获取主机侧是否至少连入一名远程对等体，或客户端侧是否已连上主机。 |
| 属性 | `bool IsHost { get; }` | 获取当前传输是否以权威主机模式运行。 |
| 属性 | `int EndpointPort { get; }` | 获取当前监听端口（主机模式）或目标端口（客户端模式）。 |
| 属性 | `int? RemotePeerId { get; }` | 获取主机侧当前最小的已连接远程对等体标识，或客户端侧连接后的 `NetworkingConstants.HostPeerId`。 |
| 属性 | `IReadOnlyCollection<int> ConnectedPeers { get; }` | 获取当前所有已连接远程对等体标识的有序快照。 |
| 属性 | `string EndpointAddress { get; }` | 获取用于席位持久化与断线重连的规范端点地址。 |
| 方法 | `bool TryReconnect()` | 在客户端断开后使用上次记录的端点重新发起连接。 返回：成功发起重连返回 `true`；主机模式、已激活或无历史端点时返回 `false`。 |
| 方法 | `PeerSendResult TrySend(TEnvelope envelope, int targetPeerId, bool reliable)` | 编码并发送协议信封，同步返回包含编码字节数与送达/失败计数的 `PeerSendResult`； 在主机模式下当 `targetPeerId` 为 `NetworkingConstants.BroadcastPeerId` 时向所有已连接对等体广播。 返回：本次发送的同步结构化结果。 |
| 方法 | `void Close()` | 关闭底层活动连接并清空运行时会话状态；客户端实现应保留上次端点以便后续调用 `IPeerTransport<T>.TryReconnect()`。 |
| 方法 | `void DisconnectPeer(int peerId, bool force)` | 在主机模式下主动断开指定的远程对等体。 |
| 方法 | `void DisconnectPeerAfterFlush(int peerId)` | 在主机模式下等待已排队可靠报文冲刷完成后再断开指定对等体，确保拒连或终止通知送达远端。 |
| 方法 | `void Poll(double deltaSeconds)` | 轮询底层网络事件并派发所有已到达报文；建议在主循环每帧或每固定步调用。 |
| 方法 | `void Send(TEnvelope envelope, int targetPeerId, bool reliable)` | 编码并发送协议信封；在主机模式下当 `targetPeerId` 为 `NetworkingConstants.BroadcastPeerId` 时向所有已连接对等体广播。 |
| 事件 | `event EventHandler<PeerConnectedEventArgs>? PeerConnected` | 当主机接纳新远程对等体，或客户端成功连上主机时触发。 |
| 事件 | `event EventHandler<PeerDisconnectedEventArgs>? PeerDisconnected` | 当主机侧某个已连接的远程对等体断开时触发。 |
| 事件 | `event EventHandler<PeerMessageDecodeFailedEventArgs>? MessageDecodeFailed` | 当收到的原始报文未能通过编解码或校验时触发。 |
| 事件 | `event EventHandler<PeerMessageReceivedEventArgs<TEnvelope>>? MessageReceived` | 当收到并成功解码一条协议信封时触发。 |
| 事件 | `event EventHandler<PeerPacketSendFailedEventArgs>? PacketSendFailed` | 当单个出站报文因 `IPacketCodec<T>.TryEncode(T, ref byte[], ref string)` 返回 `false` 而编码失败，或被底层传输拒绝发送时触发，避免因报文超限等常见失败直接打断宿主轮询主循环。 |
| 事件 | `event EventHandler<TransportDisconnectedEventArgs>? Disconnected` | 当已连接对等体掉线、主机断开、建连失败或建连超时时触发。 |

### `IPeerTransportDiagnostics` {#type-gframework-networking-abstractions-transport-ipeertransportdiagnostics}

`public interface IPeerTransportDiagnostics`

可选的传输层实时诊断能力契约，提供零反射、纯托管的单对等体与传输汇总诊断快照。

> 与 `IPeerConnectionStatus` 相同，轮询驱动的传输实现应在宿主轮询线程上查询本接口， 且不得因诊断查询改变连接生命周期状态或抛出未处理的底层网络异常。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryCapturePeerDiagnostics(int peerId, out PeerTransportDiagnosticsSnapshot snapshot)` | 尝试捕获指定已连接对等体的实时传输诊断快照。 返回：目标对等体当前在线且成功采集快照时返回 `true`；否则返回 `false`。 |
| 方法 | `PeerTransportDiagnosticsSnapshot CaptureTransportDiagnostics()` | 捕获当前传输实例的汇总诊断快照：客户端已连接时反映到主机的链路状态，主机已连接时聚合所有在线对等体指标。 返回：表示当前传输状态的诊断快照。 |

### `NetworkingConstants` {#type-gframework-networking-abstractions-transport-networkingconstants}

`public static class NetworkingConstants`

定义联机传输与主机席位权威共享的基础常量。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `const int BroadcastPeerId` | 在主机侧发送时表示广播给全部已连接远程对等体的目标标识。 |
| 字段 | `const int DefaultMaxPayloadBytes` | 单条协议报文允许的默认最大字节数（256 KiB）。 |
| 字段 | `const int DefaultReliableUpgradeThresholdBytes` | 不可靠报文自动升级为可靠传输的默认字节阈值，用于规避典型 UDP MTU 分片与丢包风险。 |
| 字段 | `const int HostPeerId` | 权威主机保留的本地对等体标识。 |
| 字段 | `const int HostSeat` | 权威主机固定的 1 起始席位编号。 |

### `PeerConnectedEventArgs` {#type-gframework-networking-abstractions-transport-peerconnectedeventargs}

`public sealed class PeerConnectedEventArgs`

表示对等体连接建立事件的数据载荷。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerConnectedEventArgs(int peerId)` | 表示对等体连接建立事件的数据载荷。 |
| 属性 | `int PeerId { get; }` | 获取已连接的对等体标识。 |

### `PeerConnectionState` {#type-gframework-networking-abstractions-transport-peerconnectionstate}

`public enum PeerConnectionState`

传输实例在本地观察到的连接状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Connected` | 至少有一个已连通的远端。 |
| 字段 | `Connecting` | 正在等待传输层确认连接。 |
| 字段 | `Disconnected` | 上次连接或监听已经结束。 |
| 字段 | `Disposed` | 实例已释放，不能再用。 |
| 字段 | `Idle` | 尚未建立过端点。 |
| 字段 | `Listening` | 主机正在监听，尚无对端。 |

### `PeerDisconnectedEventArgs` {#type-gframework-networking-abstractions-transport-peerdisconnectedeventargs}

`public sealed class PeerDisconnectedEventArgs`

表示主机侧单个远程对等体断开连接事件的数据载荷。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerDisconnectedEventArgs(int peerId, PeerDisconnectReason reason, LocalizedMessage? detail)` | 使用对等体标识、标准断连原因与可选本地化说明创建断连事件载荷（保留既有二进制构造函数签名）。 |
| 构造函数 | `PeerDisconnectedEventArgs(int peerId, PeerDisconnectReason reason, LocalizedMessage? detail, int? transportErrorCode, string? diagnosticReason)` | 表示主机侧单个远程对等体断开连接事件的数据载荷。 |
| 属性 | `int PeerId { get; }` | 获取断开连接的远程对等体标识。 |
| 属性 | `int? TransportErrorCode { get; }` | 获取可选的底层传输断开原因码。 |
| 属性 | `LocalizedMessage Detail { get; }` | 获取规范化后的结构化本地化说明消息。 |
| 属性 | `PeerDisconnectReason Reason { get; }` | 获取标准断连原因分类。 |
| 属性 | `string? DiagnosticReason { get; }` | 获取可选的底层传输诊断说明文本。 |

### `PeerDisconnectReason` {#type-gframework-networking-abstractions-transport-peerdisconnectreason}

`public enum PeerDisconnectReason`

表示对等连接断开或建立失败的标准原因分类。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AcceptFailed` | 主机底层套接字接受该入站连接请求失败。 |
| 字段 | `ClosedLocally` | 本地主动关闭传输连接。 |
| 字段 | `ConnectFailed` | 客户端在握手或建连阶段失败。 |
| 字段 | `ConnectTimeout` | 客户端在超时窗口内未能连上主机。 |
| 字段 | `HostDisconnected` | 客户端在建立连接后与主机断开。 |
| 字段 | `InboundQueueOverflow` | 单个连接的延迟入站报文队列超出容量上限而被强制断开。 |
| 字段 | `PeerDisconnected` | 主机侧检测到某个远程对等体断开连接。 |
| 字段 | `RoomFull` | 主机房间人数已达上限而拒绝新连接。 |
| 字段 | `SupersededByReconnect` | 原连接被同一远端标识发起的新重连会话替代并主动驱逐。 |
| 字段 | `Unknown` | 未分类或底层未提供具体原因。 |

### `PeerDisconnectReasonExtensions` {#type-gframework-networking-abstractions-transport-peerdisconnectreasonextensions}

`public static class PeerDisconnectReasonExtensions`

为 `PeerDisconnectReason` 提供可恢复性分类扩展方法， 协助上层断线重连策略区分瞬态网络故障与终态拒绝/替代语义。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool IsRecoverable(PeerDisconnectReason reason)` | 判定指定断连原因是否属于可尝试自动重连恢复的瞬态断连。 返回：当原因为 `PeerDisconnectReason.RoomFull`、 `PeerDisconnectReason.SupersededByReconnect`、 `PeerDisconnectReason.ClosedLocally` 或 `PeerDisconnectReason.AcceptFailed` 时返回 `false`； 其余瞬态断连原因返回 `true`。 |

### `PeerMessageDecodeFailedEventArgs` {#type-gframework-networking-abstractions-transport-peermessagedecodefailedeventargs}

`public sealed class PeerMessageDecodeFailedEventArgs`

表示收到的字节载荷未能通过编解码或结构校验时的诊断事件数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerMessageDecodeFailedEventArgs(int senderPeerId, string? errorCode, int payloadLength)` | 表示收到的字节载荷未能通过编解码或结构校验时的诊断事件数据。 |
| 属性 | `int PayloadLength { get; }` | 获取原始报文载荷字节数。 |
| 属性 | `int SenderPeerId { get; }` | 获取发送方对等体标识。 |
| 属性 | `string ErrorCode { get; }` | 获取机器可读的错误码。 |

### `PeerMessageReceivedEventArgs<TEnvelope>` {#type-gframework-networking-abstractions-transport-peermessagereceivedeventargs-1}

`public sealed class PeerMessageReceivedEventArgs<TEnvelope>`

表示成功解码一条远程协议信封后的事件数据载荷。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerMessageReceivedEventArgs(int senderPeerId, TEnvelope envelope)` | 初始化协议信封到达事件参数。 |
| 构造函数 | `PeerMessageReceivedEventArgs(int senderPeerId, TEnvelope envelope, int payloadLength)` | 初始化携带原始字节载荷长度的协议信封到达事件参数。 |
| 属性 | `int PayloadLength { get; }` | 获取解码前传输层接收到的原始字节载荷长度；若调用方未提供则为 0。 |
| 属性 | `int SenderPeerId { get; }` | 获取发送方对等体标识。 |
| 属性 | `TEnvelope Envelope { get; }` | 获取已解码的协议信封。 |

### `PeerPacketSendFailedEventArgs` {#type-gframework-networking-abstractions-transport-peerpacketsendfailedeventargs}

`public sealed class PeerPacketSendFailedEventArgs`

表示底层传输发送单个报文失败时的诊断事件数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerPacketSendFailedEventArgs(int targetPeerId, int payloadLength, bool reliable, string? errorCode)` | 表示底层传输发送单个报文失败时的诊断事件数据。 |
| 属性 | `bool Reliable { get; }` | 获取本次发送实际使用的信道是否可靠。 |
| 属性 | `int PayloadLength { get; }` | 获取编码后的载荷字节数。 |
| 属性 | `int TargetPeerId { get; }` | 获取目标对等体标识。 |
| 属性 | `string ErrorCode { get; }` | 获取底层传输返回的错误码字符串。 |

### `PeerSendOutcome` {#type-gframework-networking-abstractions-transport-peersendoutcome}

`public readonly struct PeerSendOutcome`

表示广播中一个对等体的本地传输提交结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerSendOutcome(int PeerId, bool Succeeded, string? Error)` | 表示广播中一个对等体的本地传输提交结果。 |
| 属性 | `bool Succeeded { get; init; }` | 本地传输是否接受报文。 |
| 属性 | `int PeerId { get; init; }` | 实际尝试提交的对等体标识。 |
| 属性 | `string? Error { get; init; }` | 拒绝提交的原因；成功时为 `null`。 |

### `PeerSendResult` {#type-gframework-networking-abstractions-transport-peersendresult}

`public readonly struct PeerSendResult`

表示一次出站报文编码与传输提交的同步结构化结果，无需通过可变标志位监听 `IPeerTransport<T>.PacketSendFailed` 即可获知编码字节数与发送成功/失败数量。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerSendResult(bool Succeeded, int EncodedByteCount, int SentPeerCount, int FailedPeerCount, string? Error)` | 表示一次出站报文编码与传输提交的同步结构化结果，无需通过可变标志位监听 `IPeerTransport<T>.PacketSendFailed` 即可获知编码字节数与发送成功/失败数量。 |
| 属性 | `bool Succeeded { get; init; }` | 编码与全部目标发送均成功时为 `true`；未激活、无目标或存在失败时为 `false`。 |
| 属性 | `int EncodedByteCount { get; init; }` | 本次编码后的线协议载荷字节数；编码失败或未进入编码阶段时为 0。 |
| 属性 | `int FailedPeerCount { get; init; }` | 发送被拒绝的目标对等体数量（编码失败时为 1）。 |
| 属性 | `int SentPeerCount { get; init; }` | 成功提交到底层传输的目标对等体数量。 |
| 属性 | `string? Error { get; init; }` | 首条错误码或原因说明；成功时为 `null`。 |
| 方法 | `PeerSendResult EncodeFailed(string? error)` | 创建编码失败结果。 返回：编码失败的发送结果。 |
| 方法 | `PeerSendResult NotSent(string? error)` | 获取未激活或无可达目标时的空结果。 |

### `PeerTransportDiagnosticsSnapshot` {#type-gframework-networking-abstractions-transport-peertransportdiagnosticssnapshot}

`public readonly struct PeerTransportDiagnosticsSnapshot`

封装单个对等连接或整个传输实例的纯托管实时诊断快照，用于在游戏循环与监控界面中观测延迟、抖动、丢包、发送队列积压与心跳活跃度。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerTransportDiagnosticsSnapshot(int PeerId, PeerConnectionState ConnectionState, double? RoundTripTimeMs, double? JitterMs, double? PacketLossRatio, int SendQueueDepth, long PendingSendBytes, double OutBytesPerSecond, double InBytesPerSecond, DateTimeOffset? LastHeartbeatUtc, DateTimeOffset? LastPacketReceivedUtc)` | 封装单个对等连接或整个传输实例的纯托管实时诊断快照，用于在游戏循环与监控界面中观测延迟、抖动、丢包、发送队列积压与心跳活跃度。 |
| 属性 | `DateTimeOffset? LastHeartbeatUtc { get; init; }` | 最近一次观察到心跳或状态保活的 UTC 时间；尚未记录时为 `null`。 |
| 属性 | `DateTimeOffset? LastPacketReceivedUtc { get; init; }` | 最近一次收到入站报文的 UTC 时间；尚未收包时为 `null`。 |
| 属性 | `double InBytesPerSecond { get; init; }` | 当前入站吞吐速率（字节/秒，非负）。 |
| 属性 | `double OutBytesPerSecond { get; init; }` | 当前出站吞吐速率（字节/秒，非负）。 |
| 属性 | `double? JitterMs { get; init; }` | 估算的往返延迟抖动（毫秒）；尚无足够样本或不可用时为 `null`。 |
| 属性 | `double? PacketLossRatio { get; init; }` | 估算的丢包率，范围 `[0.0, 1.0]`；不可用时为 `null`。 |
| 属性 | `double? RoundTripTimeMs { get; init; }` | 测得的往返延迟（毫秒）；底层未提供或尚无样本时为 `null`。 |
| 属性 | `int PeerId { get; init; }` | 目标对等体标识；客户端到主机连接为 `NetworkingConstants.HostPeerId`，主机侧远端客机为对应对等体标识， 传输级汇总快照或尚未连接时为 `0`。 |
| 属性 | `int SendQueueDepth { get; init; }` | 当前排队等待发送的出站报文数量（非负；底层仅报告待发字节时为 `0`）。 |
| 属性 | `long PendingSendBytes { get; init; }` | 当前排队等待发送或等待确认的出站字节数（非负）。 |
| 属性 | `PeerConnectionState ConnectionState { get; init; }` | 当前观察到的传输连接状态。 |

### `TransportDisconnectedEventArgs` {#type-gframework-networking-abstractions-transport-transportdisconnectedeventargs}

`public sealed class TransportDisconnectedEventArgs`

表示传输层断连、建连失败或超时事件的数据载荷。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TransportDisconnectedEventArgs(PeerDisconnectReason reason, LocalizedMessage? detail, int? peerId)` | 使用标准断连原因、可选本地化说明与可选对等体标识创建断连事件载荷（保留既有二进制构造函数签名）。 |
| 构造函数 | `TransportDisconnectedEventArgs(PeerDisconnectReason reason, LocalizedMessage? detail, int? peerId, int? transportErrorCode, string? diagnosticReason)` | 表示传输层断连、建连失败或超时事件的数据载荷。 |
| 属性 | `int? PeerId { get; }` | 获取关联的对等体标识。 |
| 属性 | `int? TransportErrorCode { get; }` | 获取可选的底层传输断开原因码。 |
| 属性 | `LocalizedMessage Detail { get; }` | 获取规范化后的结构化本地化说明消息。 |
| 属性 | `PeerDisconnectReason Reason { get; }` | 获取标准断连原因分类。 |
| 属性 | `string? DiagnosticReason { get; }` | 获取可选的底层传输诊断说明文本。 |
