---
title: "GFramework.Networking.Abstractions API 参考"
description: "GeWuYou.GFramework.Networking.Abstractions 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Networking.Abstractions"
doc_type: "reference"
generated: true
---

# GFramework.Networking.Abstractions API 参考 {#overview}

Engine-independent peer transport, packet codec, and host seat authority contracts for GFramework.

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Networking.Abstractions` |
| 程序集 | `GFramework.Networking.Abstractions` |
| 目标框架 | `netstandard2.1` |
| 命名空间数 | 11 |
| 已记录类型数 | 71 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Networking.Abstractions.Authority`](#ns-gframework-networking-abstractions-authority) | 7 |
| [`GFramework.Networking.Abstractions.Transport`](#ns-gframework-networking-abstractions-transport) | 15 |
| [`System.Collections.Generic`](#ns-system-collections-generic) | 4 |
| [`System.Diagnostics`](#ns-system-diagnostics) | 2 |
| [`System.Diagnostics.CodeAnalysis`](#ns-system-diagnostics-codeanalysis) | 13 |
| [`System.Runtime.CompilerServices`](#ns-system-runtime-compilerservices) | 13 |
| [`System.Runtime.InteropServices`](#ns-system-runtime-interopservices) | 2 |
| [`System.Runtime.Versioning`](#ns-system-runtime-versioning) | 7 |
| [`System.Threading.Tasks`](#ns-system-threading-tasks) | 2 |
| [`System.Threading.Tasks.TaskToAsyncResult`](#ns-system-threading-tasks-tasktoasyncresult) | 1 |
| [`(Global)`](#ns-global) | 5 |

## `GFramework.Networking.Abstractions.Authority` {#ns-gframework-networking-abstractions-authority}

### `HostPostMatchBarrierState` {#type-gframework-networking-abstractions-authority-hostpostmatchbarrierstate}

表示当前对局战后全员确认屏障的不可变状态快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HostPostMatchBarrierState(int generation, IReadOnlyList<int> confirmedSeats, int requiredCount, bool allConfirmed)` | 初始化战后确认屏障状态快照。 |
| 属性 | `AllConfirmed` | 获取一个值，指示全部在线席位是否均已完成确认。 |
| 属性 | `ConfirmedSeats` | 获取已完成确认的在线席位只读列表。 |
| 属性 | `Generation` | 获取该屏障状态所属的对局代数。 |
| 属性 | `RequiredCount` | 获取当前需要确认的在线席位总数。 |
| 方法 | `Equals(HostPostMatchBarrierState)` | 继承自基类或接口文档。 |
| 方法 | `GetHashCode()` | 继承自基类或接口文档。 |

### `HostPostMatchDecision` {#type-gframework-networking-abstractions-authority-hostpostmatchdecision}

表示一次战后确认操作的权威裁决结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HostPostMatchDecision(bool Accepted, PostMatchConfirmationRejectReason RejectReason, HostPostMatchBarrierState State)` | 表示一次战后确认操作的权威裁决结果。 |
| 属性 | `Accepted` | 本次确认状态变更是否被接受。 |
| 属性 | `RejectReason` | 被拒绝时的标准原因；接受时为 `PostMatchConfirmationRejectReason.None`。 |
| 属性 | `State` | 最新的屏障状态快照；当操作在校验早期被拒绝且无需返回状态时可为 `null`。 |

### `HostSeatRosterEntry` {#type-gframework-networking-abstractions-authority-hostseatrosterentry}

表示权威房间席位名册中的单个席位快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HostSeatRosterEntry(int Seat, bool IsConnected, bool IsHost, int? PeerId)` | 表示权威房间席位名册中的单个席位快照。 |
| 属性 | `IsConnected` | 该席位当前是否在线。 |
| 属性 | `IsHost` | 该席位是否为权威主机。 |
| 属性 | `PeerId` | 当前绑定的传输对等体标识；离线席位为 `null`。 |
| 属性 | `Seat` | 1 起始的权威席位编号（主机固定为 1）。 |

### `IHostSeatAuthority` {#type-gframework-networking-abstractions-authority-ihostseatauthority}

定义联机主机侧的席位绑定、断线重连令牌、对局代数与战后确认屏障权威契约。

> 所有远程命令都应通过 `IHostSeatAuthority.TryGetSeatForPeer(int, ref int)` 由受信任的传输对等体标识反查权威席位， 严禁采信客户端报文内自报的玩家或席位字段。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ActiveSeatCount` | 获取当前对局生效的席位总数；未开局时为 0。 |
| 属性 | `ConnectedRemotePeers` | 获取当前已连接远程对等体标识到权威席位编号的只读快照。 |
| 属性 | `Generation` | 获取单调递增的对局代数，用于过滤过期状态帧与旧局战后确认。 |
| 属性 | `HasRemotePeer` | 获取当前是否至少绑定了一名远程对等体。 |
| 属性 | `LowestRemotePeerId` | 获取当前最小的已绑定远程对等体标识；无远程对等体时为 `null`。 |
| 属性 | `MatchStarted` | 获取当前是否处于已开局状态。 |
| 属性 | `MaxSeats` | 获取当前房间允许的最大席位数（含主机，至少为 2）。 |
| 属性 | `MaxSupportedSeats` | 获取该权威实例支持的席位上限。 |
| 属性 | `RemotePeerIds` | 获取当前已连接远程对等体标识的有序只读快照。 |
| 方法 | `AdvanceGeneration(bool resetPostMatchConfirmations, bool reissueReconnectTokens)` | 在当前已开局会话内递增对局代数（如房主重开本局）。 返回：递增后的最新对局代数。 |
| 方法 | `BeginMatch(int? activeSeatCount, bool issueReconnectTokens, IReadOnlyDictionary<int, string> presetReconnectTokens)` | 标记对局正式开始、签发或应用断线重连令牌，并递增对局代数。 返回：递增后的最新对局代数。 |
| 方法 | `BuildRoster(bool activeSeatsOnly)` | 构建当前房间席位名册的只读快照。 返回：按席位升序排列的只读名册。 |
| 方法 | `ClearSeatMetadata(int seat)` | 清空指定席位的全部元数据。 |
| 方法 | `CompactLobbySeats()` | 在开局前将当前在线的远程席位紧缩到连续最低席位编号（`2..N`），并同步迁移对应席位元数据； 已开局或无需移动时返回空映射。 返回：发生变动的旧席位到新席位映射字典。 |
| 方法 | `DetachRemotePeer(int peerId, ref int detachedSeat, bool voluntaryLeave, bool clearPostMatchConfirmation)` | 释放已断开连接的远程对等体绑定。 返回：找到并释放绑定返回 `true`，否则返回 `false`。 |
| 方法 | `EndMatch(bool clearReconnectTokens)` | 结束当前对局并退回大厅态，清空战后确认状态。 |
| 方法 | `GetPostMatchBarrierState()` | 获取当前战后全员确认屏障的权威快照。 返回：战后确认屏障状态。 |
| 方法 | `GetReconnectToken(int seat)` | 查询指定远程席位当前的断线重连令牌（仅供主机下发给对应席位，禁止写入日志）。 返回：令牌字符串；不存在时返回 `null`。 |
| 方法 | `GetSeatMetadataSnapshot(int seat)` | 获取指定席位全部元数据的只读快照副本。 返回：元数据只读字典快照。 |
| 方法 | `RemoveSeatMetadata(int seat, string key)` | 移除指定席位的单个元数据键。 返回：成功移除返回 `true`。 |
| 方法 | `ResetPostMatchConfirmations()` | 清空当前已记录的所有战后确认状态。 |
| 方法 | `RevokeReconnectToken(int seat)` | 吊销指定远程席位当前保留的断线重连令牌，使该席位不再接受旧令牌重连，并在离线时恢复为可普通接入的空位。 返回：该席位原先存在重连令牌并成功吊销时返回 `true`；否则返回 `false`。 |
| 方法 | `SetPostMatchConfirmation(int senderPeerId, int generation, bool confirmed, bool matchEnded, bool rejectWhenAlreadyCompleted)` | 记录或取消某个在线席位的战后退出确认状态，并返回当前权威屏障状态。 返回：战后确认裁决结果。 |
| 方法 | `SetSeatMetadata(int seat, string key, string value)` | 为指定席位写入或覆盖键值展示元数据（例如昵称、准备状态、职业标识）。 |
| 方法 | `TryAttachRemotePeer(int peerId, ref int assignedSeat)` | 将通过握手的远程对等体分配到最低空闲远程席位（开局前为 2..MaxSeats，开局后受限于 2..ActiveSeatCount， 且跳过已保留断线重连令牌的离线席位）。 返回：分配成功返回 `true`，否则返回 `false`。 |
| 方法 | `TryAttachRemotePeerToSeat(int peerId, int targetSeat)` | 将远程对等体直接绑定至指定的空闲远程席位（开局前为 2..MaxSeats，开局后受限于 2..ActiveSeatCount， 且开局后拒绝覆盖仍保留断线重连令牌的离线席位）。 返回：绑定成功返回 `true`，否则返回 `false`。 |
| 方法 | `TryGetPeerForSeat(int seat, ref int peerId)` | 按席位编号反查当前绑定的传输对等体标识；席位 1 固定解析为主机保留标识。 返回：该席位当前在线返回 `true`，否则返回 `false`。 |
| 方法 | `TryGetSeatForPeer(int peerId, ref int seat)` | 按受信任的对等体标识解析其权威绑定席位；主机保留标识固定解析为席位 1。 返回：找到有效绑定返回 `true`，否则返回 `false`。 |
| 方法 | `TryGetSeatMetadata(int seat, string key, ref string value)` | 查询指定席位的元数据键值。 返回：存在该键返回 `true`。 |
| 方法 | `TryReconnectRemotePeer(int newPeerId, string reconnectToken, bool matchEnded, ref int reclaimedSeat, ref SeatReconnectRejectReason rejectReason)` | 校验断线重连令牌并将新连入的远程对等体重新绑定到原离线席位。 返回：认领成功返回 `true`，否则返回 `false`。 |
| 方法 | `TrySetMaxSeats(int maxSeats)` | 在开局前动态调整房间最大席位数；不得小于当前已占用的最高席位。 返回：调整成功返回 `true`，否则返回 `false`。 |
| 方法 | `TrySetReconnectToken(int seat, string token)` | 显式为指定远程席位设置或替换断线重连令牌。 返回：设置成功返回 `true`，否则返回 `false`。 |

### `PostMatchConfirmationRejectReason` {#type-gframework-networking-abstractions-authority-postmatchconfirmationrejectreason}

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

表示按席位单调序号检查一条远程命令请求时的结果分类。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Accepted` | 序号严格递增，允许执行命令。 |
| 字段 | `IdempotentReplay` | 序号等于最近一次已处理序号且存在缓存裁决，可直接返回幂等结果。 |
| 字段 | `InvalidSequence` | 序号本身非法（如小于等于 0 或等于 `long.MaxValue`）。 |
| 字段 | `Replayed` | 序号属于过期重放（小于最近已处理序号，或重复但无可用缓存裁决）。 |

## `GFramework.Networking.Abstractions.Transport` {#ns-gframework-networking-abstractions-transport}

### `IPacketCodec<TEnvelope>` {#type-gframework-networking-abstractions-transport-ipacketcodec-1}

定义协议信封与原始字节载荷之间的双向编解码契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Encode(TEnvelope envelope)` | 将协议信封编码为受上限约束的字节数组。 返回：编码后的字节数组。 |
| 方法 | `TryDecode(ReadOnlySpan<byte> payload, ref TEnvelope envelope, ref string error)` | 尝试将原始字节载荷解码并校验为协议信封。 返回：解码与校验成功返回 `true`，否则返回 `false`。 |
| 方法 | `TryEncode(TEnvelope envelope, ref byte[] payload, ref string error)` | 尝试将协议信封编码为受上限约束的字节数组；超限或空载荷时返回 `false` 而非抛出异常。 返回：编码成功返回 `true`，否则返回 `false`。 |

### `IPeerBroadcastReport<TEnvelope>` {#type-gframework-networking-abstractions-transport-ipeerbroadcastreport-1}

可选的主机广播能力，向调用方报告每次广播中逐个对等体的传输提交结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `TryBroadcast(TEnvelope envelope, ICollection<PeerSendOutcome> outcomes, bool reliable)` | 编码一次并向已连接对等体广播，同时填充实际尝试提交的目标结果。 返回：与 `IPeerTransport<T>.TrySend(T, int, bool)` 广播一致的汇总结果。 |

### `IPeerConnectionStatus` {#type-gframework-networking-abstractions-transport-ipeerconnectionstatus}

可选的传输层状态查询。连接成功不代表上层握手或数据恢复完成。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `CanReconnect` | 当前传输是否允许尝试重新连接。业务层仍需检查凭证和会话资格。 |
| 属性 | `ConnectionState` | 读取当前传输状态，轮询型实现仅在宿主线程上查询。 |

### `IPeerTransport<TEnvelope>` {#type-gframework-networking-abstractions-transport-ipeertransport-1}

定义引擎无关、按帧轮询驱动的对等体消息传输抽象。

> 实现应自主管理底层套接字或会话连接，避免隐式篡改宿主引擎的全局多人网络状态。 所有连接状态推进与入站事件回调均在调用方显式调用 `IPeerTransport<T>.Poll(double)` 时按确定性顺序触发； 出站发送失败事件 `IPeerTransport<T>.PacketSendFailed` 除外，它可在 `IPeerTransport<T>.Send(T, int, bool)` 返回前同步触发（即使不在 `IPeerTransport<T>.Poll(double)` 内）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ConnectedPeers` | 获取当前所有已连接远程对等体标识的有序快照。 |
| 属性 | `EndpointAddress` | 获取用于席位持久化与断线重连的规范端点地址。 |
| 属性 | `EndpointPort` | 获取当前监听端口（主机模式）或目标端口（客户端模式）。 |
| 属性 | `IsActive` | 获取底层监听或客户端连接句柄是否处于活动状态。 |
| 属性 | `IsConnected` | 获取主机侧是否至少连入一名远程对等体，或客户端侧是否已连上主机。 |
| 属性 | `IsHost` | 获取当前传输是否以权威主机模式运行。 |
| 属性 | `RemotePeerId` | 获取主机侧当前最小的已连接远程对等体标识，或客户端侧连接后的 `NetworkingConstants.HostPeerId`。 |
| 方法 | `Close()` | 关闭底层活动连接并清空运行时会话状态；客户端实现应保留上次端点以便后续调用 `IPeerTransport<T>.TryReconnect()`。 |
| 方法 | `DisconnectPeer(int peerId, bool force)` | 在主机模式下主动断开指定的远程对等体。 |
| 方法 | `DisconnectPeerAfterFlush(int peerId)` | 在主机模式下等待已排队可靠报文冲刷完成后再断开指定对等体，确保拒连或终止通知送达远端。 |
| 方法 | `Poll(double deltaSeconds)` | 轮询底层网络事件并派发所有已到达报文；建议在主循环每帧或每固定步调用。 |
| 方法 | `Send(TEnvelope envelope, int targetPeerId, bool reliable)` | 编码并发送协议信封；在主机模式下当 `targetPeerId` 为 `NetworkingConstants.BroadcastPeerId` 时向所有已连接对等体广播。 |
| 方法 | `TryReconnect()` | 在客户端断开后使用上次记录的端点重新发起连接。 返回：成功发起重连返回 `true`；主机模式、已激活或无历史端点时返回 `false`。 |
| 方法 | `TrySend(TEnvelope envelope, int targetPeerId, bool reliable)` | 编码并发送协议信封，同步返回包含编码字节数与送达/失败计数的 `PeerSendResult`； 在主机模式下当 `targetPeerId` 为 `NetworkingConstants.BroadcastPeerId` 时向所有已连接对等体广播。 返回：本次发送的同步结构化结果。 |
| 事件 | `Disconnected` | 当已连接对等体掉线、主机断开、建连失败或建连超时时触发。 |
| 事件 | `MessageDecodeFailed` | 当收到的原始报文未能通过编解码或校验时触发。 |
| 事件 | `MessageReceived` | 当收到并成功解码一条协议信封时触发。 |
| 事件 | `PacketSendFailed` | 当单个出站报文因 `IPacketCodec<T>.TryEncode(T, ref byte[], ref string)` 返回 `false` 而编码失败，或被底层传输拒绝发送时触发，避免因报文超限等常见失败直接打断宿主轮询主循环。 |
| 事件 | `PeerConnected` | 当主机接纳新远程对等体，或客户端成功连上主机时触发。 |
| 事件 | `PeerDisconnected` | 当主机侧某个已连接的远程对等体断开时触发。 |

### `NetworkingConstants` {#type-gframework-networking-abstractions-transport-networkingconstants}

定义联机传输与主机席位权威共享的基础常量。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `BroadcastPeerId` | 在主机侧发送时表示广播给全部已连接远程对等体的目标标识。 |
| 字段 | `DefaultMaxPayloadBytes` | 单条协议报文允许的默认最大字节数（256 KiB）。 |
| 字段 | `DefaultReliableUpgradeThresholdBytes` | 不可靠报文自动升级为可靠传输的默认字节阈值，用于规避典型 UDP MTU 分片与丢包风险。 |
| 字段 | `HostPeerId` | 权威主机保留的本地对等体标识。 |
| 字段 | `HostSeat` | 权威主机固定的 1 起始席位编号。 |

### `PeerConnectedEventArgs` {#type-gframework-networking-abstractions-transport-peerconnectedeventargs}

表示对等体连接建立事件的数据载荷。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerConnectedEventArgs(int peerId)` | 表示对等体连接建立事件的数据载荷。 |
| 属性 | `PeerId` | 获取已连接的对等体标识。 |

### `PeerConnectionState` {#type-gframework-networking-abstractions-transport-peerconnectionstate}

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

表示主机侧单个远程对等体断开连接事件的数据载荷。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerDisconnectedEventArgs(int peerId, PeerDisconnectReason reason, LocalizedMessage detail)` | 使用对等体标识、标准断连原因与可选本地化说明创建断连事件载荷（保留既有二进制构造函数签名）。 |
| 构造函数 | `PeerDisconnectedEventArgs(int peerId, PeerDisconnectReason reason, LocalizedMessage detail, int? transportErrorCode, string diagnosticReason)` | 表示主机侧单个远程对等体断开连接事件的数据载荷。 |
| 属性 | `Detail` | 获取规范化后的结构化本地化说明消息。 |
| 属性 | `DiagnosticReason` | 获取可选的底层传输诊断说明文本。 |
| 属性 | `PeerId` | 获取断开连接的远程对等体标识。 |
| 属性 | `Reason` | 获取标准断连原因分类。 |
| 属性 | `TransportErrorCode` | 获取可选的底层传输断开原因码。 |

### `PeerDisconnectReason` {#type-gframework-networking-abstractions-transport-peerdisconnectreason}

表示对等连接断开或建立失败的标准原因分类。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `ClosedLocally` | 本地主动关闭传输连接。 |
| 字段 | `ConnectFailed` | 客户端在握手或建连阶段失败。 |
| 字段 | `ConnectTimeout` | 客户端在超时窗口内未能连上主机。 |
| 字段 | `HostDisconnected` | 客户端在建立连接后与主机断开。 |
| 字段 | `PeerDisconnected` | 主机侧检测到某个远程对等体断开连接。 |
| 字段 | `RoomFull` | 主机房间人数已达上限而拒绝新连接。 |
| 字段 | `Unknown` | 未分类或底层未提供具体原因。 |

### `PeerMessageDecodeFailedEventArgs` {#type-gframework-networking-abstractions-transport-peermessagedecodefailedeventargs}

表示收到的字节载荷未能通过编解码或结构校验时的诊断事件数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerMessageDecodeFailedEventArgs(int senderPeerId, string errorCode, int payloadLength)` | 表示收到的字节载荷未能通过编解码或结构校验时的诊断事件数据。 |
| 属性 | `ErrorCode` | 获取机器可读的错误码。 |
| 属性 | `PayloadLength` | 获取原始报文载荷字节数。 |
| 属性 | `SenderPeerId` | 获取发送方对等体标识。 |

### `PeerMessageReceivedEventArgs<TEnvelope>` {#type-gframework-networking-abstractions-transport-peermessagereceivedeventargs-1}

表示成功解码一条远程协议信封后的事件数据载荷。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerMessageReceivedEventArgs(int senderPeerId, TEnvelope envelope)` | 初始化协议信封到达事件参数。 |
| 构造函数 | `PeerMessageReceivedEventArgs(int senderPeerId, TEnvelope envelope, int payloadLength)` | 初始化携带原始字节载荷长度的协议信封到达事件参数。 |
| 属性 | `Envelope` | 获取已解码的协议信封。 |
| 属性 | `PayloadLength` | 获取解码前传输层接收到的原始字节载荷长度；若调用方未提供则为 0。 |
| 属性 | `SenderPeerId` | 获取发送方对等体标识。 |

### `PeerPacketSendFailedEventArgs` {#type-gframework-networking-abstractions-transport-peerpacketsendfailedeventargs}

表示底层传输发送单个报文失败时的诊断事件数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerPacketSendFailedEventArgs(int targetPeerId, int payloadLength, bool reliable, string errorCode)` | 表示底层传输发送单个报文失败时的诊断事件数据。 |
| 属性 | `ErrorCode` | 获取底层传输返回的错误码字符串。 |
| 属性 | `PayloadLength` | 获取编码后的载荷字节数。 |
| 属性 | `Reliable` | 获取本次发送实际使用的信道是否可靠。 |
| 属性 | `TargetPeerId` | 获取目标对等体标识。 |

### `PeerSendOutcome` {#type-gframework-networking-abstractions-transport-peersendoutcome}

表示广播中一个对等体的本地传输提交结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerSendOutcome(int PeerId, bool Succeeded, string Error)` | 表示广播中一个对等体的本地传输提交结果。 |
| 属性 | `Error` | 拒绝提交的原因；成功时为 `null`。 |
| 属性 | `PeerId` | 实际尝试提交的对等体标识。 |
| 属性 | `Succeeded` | 本地传输是否接受报文。 |

### `PeerSendResult` {#type-gframework-networking-abstractions-transport-peersendresult}

表示一次出站报文编码与传输提交的同步结构化结果，无需通过可变标志位监听 `IPeerTransport<T>.PacketSendFailed` 即可获知编码字节数与发送成功/失败数量。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerSendResult(bool Succeeded, int EncodedByteCount, int SentPeerCount, int FailedPeerCount, string Error)` | 表示一次出站报文编码与传输提交的同步结构化结果，无需通过可变标志位监听 `IPeerTransport<T>.PacketSendFailed` 即可获知编码字节数与发送成功/失败数量。 |
| 属性 | `EncodedByteCount` | 本次编码后的线协议载荷字节数；编码失败或未进入编码阶段时为 0。 |
| 属性 | `Error` | 首条错误码或原因说明；成功时为 `null`。 |
| 属性 | `FailedPeerCount` | 发送被拒绝的目标对等体数量（编码失败时为 1）。 |
| 属性 | `SentPeerCount` | 成功提交到底层传输的目标对等体数量。 |
| 属性 | `Succeeded` | 编码与全部目标发送均成功时为 `true`；未激活、无目标或存在失败时为 `false`。 |
| 方法 | `EncodeFailed(string error)` | 创建编码失败结果。 返回：编码失败的发送结果。 |
| 方法 | `NotSent(string)` | 获取未激活或无可达目标时的空结果。 |

### `TransportDisconnectedEventArgs` {#type-gframework-networking-abstractions-transport-transportdisconnectedeventargs}

表示传输层断连、建连失败或超时事件的数据载荷。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TransportDisconnectedEventArgs(PeerDisconnectReason reason, LocalizedMessage detail, int? peerId)` | 使用标准断连原因、可选本地化说明与可选对等体标识创建断连事件载荷（保留既有二进制构造函数签名）。 |
| 构造函数 | `TransportDisconnectedEventArgs(PeerDisconnectReason reason, LocalizedMessage detail, int? peerId, int? transportErrorCode, string diagnosticReason)` | 表示传输层断连、建连失败或超时事件的数据载荷。 |
| 属性 | `Detail` | 获取规范化后的结构化本地化说明消息。 |
| 属性 | `DiagnosticReason` | 获取可选的底层传输诊断说明文本。 |
| 属性 | `PeerId` | 获取关联的对等体标识。 |
| 属性 | `Reason` | 获取标准断连原因分类。 |
| 属性 | `TransportErrorCode` | 获取可选的底层传输断开原因码。 |

## `System.Collections.Generic` {#ns-system-collections-generic}

### `PriorityQueue<T1, T2>.UnorderedItemsCollection` {#type-system-collections-generic-priorityqueue-2-unordereditemscollection}

Enumerates the contents of a `PriorityQueue<T1, T2>`, without any ordering guarantees.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GetEnumerator()` | Returns an enumerator that iterates through the `PriorityQueue<T1, T2>.UnorderedItems`. 返回：An `Enumerator` for the `PriorityQueue<T1, T2>.UnorderedItems`. |

### `PriorityQueue<T1, T2>.UnorderedItemsCollection.Enumerator` {#type-system-collections-generic-priorityqueue-2-unordereditemscollection-enumerator}

Enumerates the element and priority pairs of a `PriorityQueue<T1, T2>`, without any ordering guarantees.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Current` | Gets the element at the current position of the enumerator. |
| 方法 | `Dispose()` | Releases all resources used by the `Enumerator`. |
| 方法 | `MoveNext()` | Advances the enumerator to the next element of the `PriorityQueue<T1, T2>.UnorderedItems`. 返回：`true` if the enumerator was successfully advanced to the next element; `false` if the enumerator has passed the end of the collection. |

### `PriorityQueue<TElement, TPriority>` {#type-system-collections-generic-priorityqueue-2}

Represents a min priority queue.

> Implements an array-backed quaternary min-heap. Each element is enqueued with an associated priority that determines the dequeue order: elements with the lowest priority get dequeued first.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PriorityQueue()` | Initializes a new instance of the `PriorityQueue<T1, T2>` class. |
| 构造函数 | `PriorityQueue(IComparer<TPriority> comparer)` | Initializes a new instance of the `PriorityQueue<T1, T2>` class with the specified custom priority comparer. |
| 构造函数 | `PriorityQueue(IEnumerable<ValueTuple<TElement, TPriority>> items)` | Initializes a new instance of the `PriorityQueue<T1, T2>` class that is populated with the specified elements and priorities. |
| 构造函数 | `PriorityQueue(IEnumerable<ValueTuple<TElement, TPriority>> items, IComparer<TPriority> comparer)` | Initializes a new instance of the `PriorityQueue<T1, T2>` class that is populated with the specified elements and priorities, and with the specified custom priority comparer. |
| 构造函数 | `PriorityQueue(int initialCapacity)` | Initializes a new instance of the `PriorityQueue<T1, T2>` class with the specified initial capacity. |
| 构造函数 | `PriorityQueue(int initialCapacity, IComparer<TPriority> comparer)` | Initializes a new instance of the `PriorityQueue<T1, T2>` class with the specified initial capacity and custom priority comparer. |
| 属性 | `Comparer` | Gets the priority comparer used by the `PriorityQueue<T1, T2>`. |
| 属性 | `Count` | Gets the number of elements contained in the `PriorityQueue<T1, T2>`. |
| 属性 | `UnorderedItems` | Gets a collection that enumerates the elements of the queue in an unordered manner. |
| 方法 | `Clear()` | Removes all items from the `PriorityQueue<T1, T2>`. |
| 方法 | `Dequeue()` | Removes and returns the minimal element from the `PriorityQueue<T1, T2>`. 返回：The minimal element of the `PriorityQueue<T1, T2>`. |
| 方法 | `DequeueEnqueue(TElement element, TPriority priority)` | Removes the minimal element and then immediately adds the specified element with associated priority to the `PriorityQueue<T1, T2>`, 返回：The minimal element removed before performing the enqueue operation. |
| 方法 | `Enqueue(TElement element, TPriority priority)` | Adds the specified element with associated priority to the `PriorityQueue<T1, T2>`. |
| 方法 | `EnqueueDequeue(TElement element, TPriority priority)` | Adds the specified element with associated priority to the `PriorityQueue<T1, T2>`, and immediately removes the minimal element, returning the result. 返回：The minimal element removed after the enqueue operation. |
| 方法 | `EnqueueRange(IEnumerable<TElement> elements, TPriority priority)` | Enqueues a sequence of elements pairs to the `PriorityQueue<T1, T2>`, all associated with the specified priority. |
| 方法 | `EnqueueRange(IEnumerable<ValueTuple<TElement, TPriority>> items)` | Enqueues a sequence of element/priority pairs to the `PriorityQueue<T1, T2>`. |
| 方法 | `EnsureCapacity(int capacity)` | Ensures that the `PriorityQueue<T1, T2>` can hold up to `capacity` items without further expansion of its backing storage. 返回：The current capacity of the `PriorityQueue<T1, T2>`. |
| 方法 | `GetFirstChildIndex(int)` | Gets the index of the first child of an element. |
| 方法 | `GetParentIndex(int)` | Gets the index of an element's parent. |
| 方法 | `Grow(int)` | Grows the priority queue to match the specified min capacity. |
| 方法 | `Heapify()` | Converts an unordered list into a heap. |
| 方法 | `InitializeComparer(IComparer<TPriority>)` | Initializes the custom comparer to be used internally by the heap. |
| 方法 | `MoveDownCustomComparer(ValueTuple<TElement, TPriority>, int)` | Moves a node down in the tree to restore heap order. |
| 方法 | `MoveDownDefaultComparer(ValueTuple<TElement, TPriority>, int)` | Moves a node down in the tree to restore heap order. |
| 方法 | `MoveUpCustomComparer(ValueTuple<TElement, TPriority>, int)` | Moves a node up in the tree to restore heap order. |
| 方法 | `MoveUpDefaultComparer(ValueTuple<TElement, TPriority>, int)` | Moves a node up in the tree to restore heap order. |
| 方法 | `Peek()` | Returns the minimal element from the `PriorityQueue<T1, T2>` without removing it. 返回：The minimal element of the `PriorityQueue<T1, T2>`. |
| 方法 | `RemoveRootNode()` | Removes the node from the root of the heap |
| 方法 | `TrimExcess()` | Sets the capacity to the actual number of items in the `PriorityQueue<T1, T2>`, if that is less than 90 percent of current capacity. |
| 方法 | `TryDequeue(ref TElement element, ref TPriority priority)` | Removes the minimal element from the `PriorityQueue<T1, T2>`, and copies it to the `element` parameter, and its associated priority to the `priority` parameter. 返回：`true` if the element is successfully removed; `false` if the `PriorityQueue<T1, T2>` is empty. |
| 方法 | `TryPeek(ref TElement element, ref TPriority priority)` | Returns a value that indicates whether there is a minimal element in the `PriorityQueue<T1, T2>`, and if one is present, copies it to the `element` parameter, and its associated priority to the `priority` parameter. The element is not removed from the `PriorityQueue<T1, T2>`. 返回：`true` if there is a minimal element; `false` if the `PriorityQueue<T1, T2>` is empty. |
| 字段 | `_comparer` | Custom comparer used to order the heap. |
| 字段 | `_nodes` | Represents an implicit heap-ordered complete d-ary tree, stored as an array. |
| 字段 | `_size` | The number of nodes in the heap. |
| 字段 | `_unorderedItems` | Lazily-initialized collection used to expose the contents of the queue. |
| 字段 | `_version` | Version updated on mutation to help validate enumerators operate on a consistent state. |
| 字段 | `Arity` | Specifies the arity of the d-ary heap, which here is quaternary. It is assumed that this value is a power of 2. |
| 字段 | `Log2Arity` | The binary logarithm of `PriorityQueue<T1, T2>.Arity`. |

### `ReferenceEqualityComparer` {#type-system-collections-generic-referenceequalitycomparer}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Instance` | Gets the singleton `ReferenceEqualityComparer` instance. |
| 方法 | `Equals(object x, object y)` | Determines whether two object references refer to the same object instance. 返回：`true` if both `x` and `y` refer to the same object instance or if both are `null`; otherwise, `false`. |
| 方法 | `GetHashCode(object obj)` | Returns a hash code for the specified object. The returned hash code is based on the object identity, not on the contents of the object. 返回：A hash code for the identity of `obj`. |

## `System.Diagnostics` {#ns-system-diagnostics}

### `StackTraceHiddenAttribute` {#type-system-diagnostics-stacktracehiddenattribute}

Types and Methods attributed with StackTraceHidden will be omitted from the stack trace text shown in StackTrace.ToString() and Exception.StackTrace

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StackTraceHiddenAttribute()` | Initializes a new instance of the `StackTraceHiddenAttribute` class. |

### `UnreachableException` {#type-system-diagnostics-unreachableexception}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UnreachableException()` | Initializes a new instance of the `UnreachableException` class with the default error message. |
| 构造函数 | `UnreachableException(string message)` | Initializes a new instance of the `UnreachableException` class with a specified error message. |
| 构造函数 | `UnreachableException(string message, Exception innerException)` | Initializes a new instance of the `UnreachableException` class with a specified error message and a reference to the inner exception that is the cause of this exception. |

## `System.Diagnostics.CodeAnalysis` {#ns-system-diagnostics-codeanalysis}

### `DynamicallyAccessedMembersAttribute` {#type-system-diagnostics-codeanalysis-dynamicallyaccessedmembersattribute}

Indicates that certain members on a specified `Type` are accessed dynamically, for example through `System.Reflection`.

> This allows tools to understand which members are being accessed during the execution of a program.
> This attribute is valid on members whose type is `Type` or `string`.
> When this attribute is applied to a location of type `string`, the assumption is that the string represents a fully qualified type name.
> When this attribute is applied to a class, interface, or struct, the members specified can be accessed dynamically on `Type` instances returned from calling `object.GetType()` on instances of that class, interface, or struct.
> If the attribute is applied to a method it's treated as a special case and it implies the attribute should be applied to the "this" parameter of the method. As such the attribute should only be used on instance methods of types assignable to System.Type (or string, but no methods will use it there).

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DynamicallyAccessedMembersAttribute(DynamicallyAccessedMemberTypes memberTypes)` | Initializes a new instance of the `DynamicallyAccessedMembersAttribute` class with the specified member types. |
| 属性 | `MemberTypes` | Gets the `DynamicallyAccessedMemberTypes` which specifies the type of members dynamically accessed. |

### `DynamicallyAccessedMemberTypes` {#type-system-diagnostics-codeanalysis-dynamicallyaccessedmembertypes}

Specifies the types of members that are dynamically accessed.

This enumeration has a `FlagsAttribute` attribute that allows a bitwise combination of its member values.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `All` | Specifies all members. |
| 字段 | `Interfaces` | Specifies all interfaces implemented by the type. |
| 字段 | `None` | Specifies no members. |
| 字段 | `NonPublicConstructors` | Specifies all non-public constructors. |
| 字段 | `NonPublicEvents` | Specifies all non-public events. |
| 字段 | `NonPublicFields` | Specifies all non-public fields. |
| 字段 | `NonPublicMethods` | Specifies all non-public methods. |
| 字段 | `NonPublicNestedTypes` | Specifies all non-public nested types. |
| 字段 | `NonPublicProperties` | Specifies all non-public properties. |
| 字段 | `PublicConstructors` | Specifies all public constructors. |
| 字段 | `PublicEvents` | Specifies all public events. |
| 字段 | `PublicFields` | Specifies all public fields. |
| 字段 | `PublicMethods` | Specifies all public methods. |
| 字段 | `PublicNestedTypes` | Specifies all public nested types. |
| 字段 | `PublicParameterlessConstructor` | Specifies the default, parameterless public constructor. |
| 字段 | `PublicProperties` | Specifies all public properties. |

### `DynamicDependencyAttribute` {#type-system-diagnostics-codeanalysis-dynamicdependencyattribute}

States a dependency that one member has on another.

> This can be used to inform tooling of a dependency that is otherwise not evident purely from metadata and IL, for example a member relied on via reflection.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DynamicDependencyAttribute(DynamicallyAccessedMemberTypes memberTypes, string typeName, string assemblyName)` | Initializes a new instance of the `DynamicDependencyAttribute` class with the specified types of members on a type in an assembly. |
| 构造函数 | `DynamicDependencyAttribute(DynamicallyAccessedMemberTypes memberTypes, Type type)` | Initializes a new instance of the `DynamicDependencyAttribute` class with the specified types of members on a `Type`. |
| 构造函数 | `DynamicDependencyAttribute(string memberSignature)` | Initializes a new instance of the `DynamicDependencyAttribute` class with the specified signature of a member on the same type as the consumer. |
| 构造函数 | `DynamicDependencyAttribute(string memberSignature, string typeName, string assemblyName)` | Initializes a new instance of the `DynamicDependencyAttribute` class with the specified signature of a member on a type in an assembly. |
| 构造函数 | `DynamicDependencyAttribute(string memberSignature, Type type)` | Initializes a new instance of the `DynamicDependencyAttribute` class with the specified signature of a member on a `Type`. |
| 属性 | `AssemblyName` | Gets the assembly name of the specified type. |
| 属性 | `Condition` | Gets or sets the condition in which the dependency is applicable, e.g. "DEBUG". |
| 属性 | `MemberSignature` | Gets the signature of the member depended on. |
| 属性 | `MemberTypes` | Gets the `DynamicallyAccessedMemberTypes` which specifies the type of members depended on. |
| 属性 | `Type` | Gets the `Type` containing the specified member. |
| 属性 | `TypeName` | Gets the full name of the type containing the specified member. |

### `ExperimentalAttribute` {#type-system-diagnostics-codeanalysis-experimentalattribute}

Indicates that an API is experimental and it may change in the future.

> This attribute allows call sites to be flagged with a diagnostic that indicates that an experimental feature is used. Authors can use this attribute to ship preview features in their assemblies.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ExperimentalAttribute(string diagnosticId)` | Initializes a new instance of the `ExperimentalAttribute` class, specifying the ID that the compiler will use when reporting a use of the API the attribute applies to. |
| 属性 | `DiagnosticId` | Gets the ID that the compiler will use when reporting a use of the API the attribute applies to. |
| 属性 | `UrlFormat` | Gets or sets the URL for corresponding documentation. The API accepts a format string instead of an actual URL, creating a generic URL that includes the diagnostic ID. |

### `MemberNotNullAttribute` {#type-system-diagnostics-codeanalysis-membernotnullattribute}

Specifies that the method or property will ensure that the listed field and property members have not-null values.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MemberNotNullAttribute(string member)` | Initializes the attribute with a field or property member. |
| 构造函数 | `MemberNotNullAttribute(string[] members)` | Initializes the attribute with the list of field and property members. |
| 属性 | `Members` | Gets field or property member names. |

### `MemberNotNullWhenAttribute` {#type-system-diagnostics-codeanalysis-membernotnullwhenattribute}

Specifies that the method or property will ensure that the listed field and property members have not-null values when returning with the specified return value condition.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `MemberNotNullWhenAttribute(bool returnValue, string member)` | Initializes the attribute with the specified return value condition and a field or property member. |
| 构造函数 | `MemberNotNullWhenAttribute(bool returnValue, string[] members)` | Initializes the attribute with the specified return value condition and list of field and property members. |
| 属性 | `Members` | Gets field or property member names. |
| 属性 | `ReturnValue` | Gets the return value condition. |

### `RequiresAssemblyFilesAttribute` {#type-system-diagnostics-codeanalysis-requiresassemblyfilesattribute}

Indicates that the specified member requires assembly files to be on disk.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RequiresAssemblyFilesAttribute()` | Initializes a new instance of the `global::System.RequiresAssemblyFilesAttribute` class. |
| 构造函数 | `RequiresAssemblyFilesAttribute(string message)` | Initializes a new instance of the `global::System.RequiresAssemblyFilesAttribute` class. |
| 属性 | `Message` | Gets an optional message that contains information about the need for assembly files to be on disk. |
| 属性 | `Url` | Gets or sets an optional URL that contains more information about the member, why it requires assembly files to be on disk, and what options a consumer has to deal with it. |

### `RequiresDynamicCodeAttribute` {#type-system-diagnostics-codeanalysis-requiresdynamiccodeattribute}

Indicates that the specified method requires the ability to generate new code at runtime, for example through `System.Reflection`.

> This allows tools to understand which methods are unsafe to call when compiling ahead of time.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RequiresDynamicCodeAttribute(string message)` | Initializes a new instance of the `RequiresDynamicCodeAttribute` class with the specified message. |
| 属性 | `Message` | Gets a message that contains information about the usage of dynamic code. |
| 属性 | `Url` | Gets or sets an optional URL that contains more information about the method, why it requires dynamic code, and what options a consumer has to deal with it. |

### `RequiresUnreferencedCodeAttribute` {#type-system-diagnostics-codeanalysis-requiresunreferencedcodeattribute}

Indicates that the specified method requires dynamic access to code that is not referenced statically, for example through `System.Reflection`.

> This allows tools to understand which methods are unsafe to call when removing unreferenced code from an application.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RequiresUnreferencedCodeAttribute(string message)` | Initializes a new instance of the `RequiresUnreferencedCodeAttribute` class with the specified message. |
| 属性 | `Message` | Gets a message that contains information about the usage of unreferenced code. |
| 属性 | `Url` | Gets or sets an optional URL that contains more information about the method, why it requires unreferenced code, and what options a consumer has to deal with it. |

### `SetsRequiredMembersAttribute` {#type-system-diagnostics-codeanalysis-setsrequiredmembersattribute}

Specifies that this constructor sets all required members for the current type, and callers do not need to set any required members themselves.

### `StringSyntaxAttribute` {#type-system-diagnostics-codeanalysis-stringsyntaxattribute}

Specifies the syntax used in a string.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StringSyntaxAttribute(string syntax)` | Initializes the `StringSyntaxAttribute` with the identifier of the syntax used. |
| 构造函数 | `StringSyntaxAttribute(string syntax, object[] arguments)` | Initializes the `StringSyntaxAttribute` with the identifier of the syntax used. |
| 属性 | `Arguments` | Optional arguments associated with the specific syntax employed. |
| 属性 | `Syntax` | Gets the identifier of the syntax used. |
| 字段 | `CompositeFormat` | The syntax identifier for strings containing composite formats for string formatting. |
| 字段 | `CSharp` | The syntax identifier for strings containing C# code. |
| 字段 | `DateOnlyFormat` | The syntax identifier for strings containing date format specifiers. |
| 字段 | `DateTimeFormat` | The syntax identifier for strings containing date and time format specifiers. |
| 字段 | `EnumFormat` | The syntax identifier for strings containing `Enum` format specifiers. |
| 字段 | `FSharp` | The syntax identifier for strings containing F# code. |
| 字段 | `GuidFormat` | The syntax identifier for strings containing `Guid` format specifiers. |
| 字段 | `Json` | The syntax identifier for strings containing JavaScript Object Notation (JSON). |
| 字段 | `NumericFormat` | The syntax identifier for strings containing numeric format specifiers. |
| 字段 | `Regex` | The syntax identifier for strings containing regular expressions. |
| 字段 | `TimeOnlyFormat` | The syntax identifier for strings containing time format specifiers. |
| 字段 | `TimeSpanFormat` | The syntax identifier for strings containing `TimeSpan` format specifiers. |
| 字段 | `Uri` | The syntax identifier for strings containing URIs. |
| 字段 | `VisualBasic` | The syntax identifier for strings containing Visual Basic code. |
| 字段 | `Xml` | The syntax identifier for strings containing XML. |

### `UnconditionalSuppressMessageAttribute` {#type-system-diagnostics-codeanalysis-unconditionalsuppressmessageattribute}

Suppresses reporting of a specific rule violation, allowing multiple suppressions on a single code artifact.

> `UnconditionalSuppressMessageAttribute` is different than `SuppressMessageAttribute` in that it doesn't have a `ConditionalAttribute`. So it is always preserved in the compiled assembly.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UnconditionalSuppressMessageAttribute(string category, string checkId)` | Initializes a new instance of the `UnconditionalSuppressMessageAttribute` class, specifying the category of the tool and the identifier for an analysis rule. |
| 属性 | `Category` | Gets the category identifying the classification of the attribute. |
| 属性 | `CheckId` | Gets the identifier of the analysis tool rule to be suppressed. |
| 属性 | `Justification` | Gets or sets the justification for suppressing the code analysis message. |
| 属性 | `MessageId` | Gets or sets an optional argument expanding on exclusion criteria. |
| 属性 | `Scope` | Gets or sets the scope of the code that is relevant for the attribute. |
| 属性 | `Target` | Gets or sets a fully qualified path that represents the target of the attribute. |

### `UnscopedRefAttribute` {#type-system-diagnostics-codeanalysis-unscopedrefattribute}

Used to indicate a byref escapes and is not scoped.

> There are several cases where the C# compiler treats a `ref` as implicitly `scoped` - where the compiler does not allow the `ref` to escape the method.
> For example: `this` for `struct` instance methods.; `ref` parameters that refer to `ref` `struct` types.; `out` parameters.
> This attribute is used in those instances where the `ref` should be allowed to escape.
> Applying this attribute, in any form, has impact on consumers of the applicable API. It is necessary for API authors to understand the lifetime implications of applying this attribute and how it may impact their users.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UnscopedRefAttribute()` | Initializes a new instance of the `UnscopedRefAttribute` class. |

## `System.Runtime.CompilerServices` {#ns-system-runtime-compilerservices}

### `CallerArgumentExpressionAttribute` {#type-system-runtime-compilerservices-callerargumentexpressionattribute}

An attribute that allows parameters to receive the expression of other parameters.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CallerArgumentExpressionAttribute(string parameterName)` | Initializes a new instance of the `CallerArgumentExpressionAttribute` class. |
| 属性 | `ParameterName` | Gets the parameter name the expression is retrieved from. |

### `CollectionBuilderAttribute` {#type-system-runtime-compilerservices-collectionbuilderattribute}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CollectionBuilderAttribute(Type builderType, string methodName)` | Initialize the attribute to refer to the `methodName` method on the `builderType` type. |
| 属性 | `BuilderType` | Gets the type of the builder to use to construct the collection. |
| 属性 | `MethodName` | Gets the name of the method on the builder to use to construct the collection. |

### `CompilerFeatureRequiredAttribute` {#type-system-runtime-compilerservices-compilerfeaturerequiredattribute}

Indicates that compiler support for a particular feature is required for the location where this attribute is applied.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CompilerFeatureRequiredAttribute(string featureName)` | Creates a new instance of the `CompilerFeatureRequiredAttribute` type. |
| 属性 | `FeatureName` | The name of the compiler feature. |
| 属性 | `IsOptional` | If true, the compiler can choose to allow access to the location where this attribute is applied if it does not understand `CompilerFeatureRequiredAttribute.FeatureName`. |
| 字段 | `RefStructs` | The `CompilerFeatureRequiredAttribute.FeatureName` used for the ref structs C# feature. |
| 字段 | `RequiredMembers` | The `CompilerFeatureRequiredAttribute.FeatureName` used for the required members C# feature. |

### `DefaultInterpolatedStringHandler` {#type-system-runtime-compilerservices-defaultinterpolatedstringhandler}

Provides a handler used by the language compiler to process interpolated strings into `string` instances.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DefaultInterpolatedStringHandler(int literalLength, int formattedCount)` | Creates a handler used to translate an interpolated string into a `string`. |
| 构造函数 | `DefaultInterpolatedStringHandler(int literalLength, int formattedCount, IFormatProvider provider)` | Creates a handler used to translate an interpolated string into a `string`. |
| 构造函数 | `DefaultInterpolatedStringHandler(int literalLength, int formattedCount, IFormatProvider provider, Span<char> initialBuffer)` | Creates a handler used to translate an interpolated string into a `string`. |
| 属性 | `Text` | Gets a span of the characters appended to the handler. |
| 方法 | `AppendCustomFormatter<T>(T value, string format)` | Formats the value using the custom formatter from the provider. |
| 方法 | `AppendFormatted(object value, int alignment, string format)` | Writes the specified value to the handler. |
| 方法 | `AppendFormatted(ReadOnlySpan<char> value)` | Writes the specified character span to the handler. |
| 方法 | `AppendFormatted(ReadOnlySpan<char> value, int alignment, string format)` | Writes the specified string of chars to the handler. |
| 方法 | `AppendFormatted(string value)` | Writes the specified value to the handler. |
| 方法 | `AppendFormatted(string value, int alignment, string format)` | Writes the specified value to the handler. |
| 方法 | `AppendFormatted<T>(T value)` | Writes the specified value to the handler. |
| 方法 | `AppendFormatted<T>(T value, int alignment)` | Writes the specified value to the handler. |
| 方法 | `AppendFormatted<T>(T value, int format, string alignment)` | Writes the specified value to the handler. |
| 方法 | `AppendFormatted<T>(T value, string format)` | Writes the specified value to the handler. |
| 方法 | `AppendFormattedSlow(string value)` | Writes the specified value to the handler. |
| 方法 | `AppendLiteral(string value)` | Writes the specified string to the handler. |
| 方法 | `AppendOrInsertAlignmentIfNeeded(int startingPos, int alignment)` | Handles adding any padding required for aligning a formatted value in an interpolation expression. |
| 方法 | `Clear()` | Clears the handler. |
| 方法 | `EnsureCapacityForAdditionalChars(int)` | Ensures `DefaultInterpolatedStringHandler._chars` has the capacity to store `additionalChars` beyond `DefaultInterpolatedStringHandler._pos`. |
| 方法 | `GetDefaultLength(int literalLength, int formattedCount)` | Derives a default length with which to seed the handler. |
| 方法 | `Grow()` | Grows the size of `DefaultInterpolatedStringHandler._chars`. |
| 方法 | `Grow(int)` | Grows `DefaultInterpolatedStringHandler._chars` to have the capacity to store at least `additionalChars` beyond `DefaultInterpolatedStringHandler._pos`. |
| 方法 | `GrowCore(uint)` | Grow the size of `DefaultInterpolatedStringHandler._chars` to at least the specified `requiredMinCapacity`. |
| 方法 | `GrowThenCopySpan(ReadOnlySpan<char> value)` | Fallback for `DefaultInterpolatedStringHandler.AppendFormatted(ReadOnlySpan<char>)` for when not enough space exists in the current buffer. |
| 方法 | `GrowThenCopyString(string value)` | Fallback for fast path in `DefaultInterpolatedStringHandler.AppendLiteral(string)` when there's not enough space in the destination. |
| 方法 | `HasCustomFormatter(IFormatProvider)` | Gets whether the provider provides a custom formatter. |
| 方法 | `ToString()` | Gets the built `string`. 返回：The built string. |
| 方法 | `ToStringAndClear()` | Gets the built `string` and clears the handler. 返回：The built string. |
| 字段 | `_chars` | The span to write into. |
| 字段 | `_hasCustomFormatter` | Whether `DefaultInterpolatedStringHandler._provider` provides an ICustomFormatter. |
| 字段 | `_pos` | Position at which to write the next character. |
| 字段 | `_provider` | Optional provider to pass to IFormattable.ToString or ISpanFormattable.TryFormat calls. |
| 字段 | `GuessedLengthPerHole` | Expected average length of formatted data used for an individual interpolation expression result. |
| 字段 | `MinimumArrayPoolLength` | Minimum size array to rent from the pool. |

### `DisableRuntimeMarshallingAttribute` {#type-system-runtime-compilerservices-disableruntimemarshallingattribute}

Disables the built-in runtime managed/unmanaged marshalling subsystem for P/Invokes, Delegate types, and unmanaged function pointer invocations.

> The built-in marshalling subsystem has some behaviors that cannot be changed due to backward-compatibility requirements. This attribute allows disabling the built-in subsystem and instead uses the following rules for P/Invokes, Delegates, and unmanaged function pointer invocations:
> - All value types that do not contain reference type fields recursively (`unmanaged` in C#) are blittable - Value types that recursively have any fields that have `[StructLayout(LayoutKind.Auto)]` are disallowed from interop. - All reference types are disallowed from usage in interop scenarios. - SetLastError support in P/Invokes is disabled. - varargs support is disabled. - LCIDConversionAttribute support is disabled.

### `InterpolatedStringHandlerArgumentAttribute` {#type-system-runtime-compilerservices-interpolatedstringhandlerargumentattribute}

Indicates which arguments to a method involving an interpolated string handler should be passed to that handler.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InterpolatedStringHandlerArgumentAttribute(string argument)` | Initializes a new instance of the `InterpolatedStringHandlerArgumentAttribute` class. |
| 构造函数 | `InterpolatedStringHandlerArgumentAttribute(string[] arguments)` | Initializes a new instance of the `InterpolatedStringHandlerArgumentAttribute` class. |
| 属性 | `Arguments` | Gets the names of the arguments that should be passed to the handler. |

### `InterpolatedStringHandlerAttribute` {#type-system-runtime-compilerservices-interpolatedstringhandlerattribute}

Indicates the attributed type is to be used as an interpolated string handler.

### `IsClosedTypeAttribute` {#type-system-runtime-compilerservices-isclosedtypeattribute}

Reserved for use by a compiler for tracking metadata. This attribute should not be used by developers in source code.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `IsClosedTypeAttribute()` | Initializes the attribute. |
| 属性 | `DerivedTypes` | Gets or sets the derived types of the closed type. |

### `IsExternalInit` {#type-system-runtime-compilerservices-isexternalinit}

Reserved to be used by the compiler for tracking metadata. This class should not be used by developers in source code.

### `ModuleInitializerAttribute` {#type-system-runtime-compilerservices-moduleinitializerattribute}

Used to indicate to the compiler that a method should be called in its containing module's initializer.

> When one or more valid methods with this attribute are found in a compilation, the compiler will emit a module initializer which calls each of the attributed methods.
> Certain requirements are imposed on any method targeted with this attribute: - The method must be `static`. - The method must be an ordinary member method, as opposed to a property accessor, constructor, local function, etc. - The method must be parameterless. - The method must return `void`. - The method must not be generic or be contained in a generic type. - The method's effective accessibility must be `internal` or `public`.
> The specification for module initializers in the .NET runtime can be found here: https://github.com/dotnet/runtime/blob/main/docs/design/specs/Ecma-335-Augments.md#module-initializer

### `OverloadResolutionPriorityAttribute` {#type-system-runtime-compilerservices-overloadresolutionpriorityattribute}

Specifies the priority of a member in overload resolution. When unspecified, the default priority is 0.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `OverloadResolutionPriorityAttribute(int priority)` | Initializes a new instance of the `OverloadResolutionPriorityAttribute` class. |
| 属性 | `Priority` | The priority of the member. |

### `RequiredMemberAttribute` {#type-system-runtime-compilerservices-requiredmemberattribute}

Specifies that a type has required members or that a member is required.

### `SkipLocalsInitAttribute` {#type-system-runtime-compilerservices-skiplocalsinitattribute}

Used to indicate to the compiler that the `.locals init` flag should not be set in method headers.

## `System.Runtime.InteropServices` {#ns-system-runtime-interopservices}

### `SuppressGCTransitionAttribute` {#type-system-runtime-interopservices-suppressgctransitionattribute}

An attribute used to indicate a GC transition should be skipped when making an unmanaged function call.

> This attribute is ignored if applied to a method without the `DllImportAttribute`.
> Forgoing this transition can yield benefits when the cost of the transition is more than the execution time of the unmanaged function. However, avoiding this transition removes some of the guarantees the runtime provides through a normal P/Invoke. When exiting the managed runtime to enter an unmanaged function the GC must transition from Cooperative mode into Preemptive mode. Full details on these modes can be found at https://github.com/dotnet/runtime/blob/main/docs/coding-guidelines/clr-code-guide.md#2.1.8. Suppressing the GC transition is an advanced scenario and should not be done without fully understanding potential consequences.
> One of these consequences is an impact to Mixed-mode debugging (https://docs.microsoft.com/visualstudio/debugger/how-to-debug-in-mixed-mode). During Mixed-mode debugging, it is not possible to step into or set breakpoints in a P/Invoke that has been marked with this attribute. A workaround is to switch to native debugging and set a breakpoint in the native function. In general, usage of this attribute is not recommended if debugging the P/Invoke is important, for example stepping through the native code or diagnosing an exception thrown from the native code.
> The runtime may load the native library for method marked with this attribute in advance before the method is called for the first time. Usage of this attribute is not recommended for platform neutral libraries with conditional platform specific code.
> The P/Invoke method that this attribute is applied to must have all of the following properties: * Native function always executes for a trivial amount of time (less than 1 microsecond). * Native function does not perform a blocking syscall (e.g. any type of I/O). * Native function does not call back into the runtime (e.g. Reverse P/Invoke). * Native function does not throw exceptions. * Native function does not manipulate locks or other concurrency primitives.
> Consequences of invalid uses of this attribute: * GC starvation. * Immediate runtime termination. * Data corruption.

### `UnmanagedCallersOnlyAttribute` {#type-system-runtime-interopservices-unmanagedcallersonlyattribute}

Any method marked with `UnmanagedCallersOnlyAttribute` can be directly called from native code. The function token can be loaded to a local variable using the [address-of](https://docs.microsoft.com/dotnet/csharp/language-reference/operators/pointer-related-operators#address-of-operator-) operator in C# and passed as a callback to a native method.

> Methods marked with this attribute have the following restrictions: * Method must be marked "static". * Must not be called from managed code. * Must only have [blittable](https://docs.microsoft.com/dotnet/framework/interop/blittable-and-non-blittable-types) arguments.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `CallConvs` | Optional. If omitted, the runtime will use the default platform calling convention. |
| 字段 | `EntryPoint` | Optional. If omitted, no named export is emitted during compilation. |

## `System.Runtime.Versioning` {#ns-system-runtime-versioning}

### `ObsoletedOSPlatformAttribute` {#type-system-runtime-versioning-obsoletedosplatformattribute}

Marks APIs that were obsoleted in a given operating system version.

> Primarily used by OS bindings to indicate APIs that should not be used anymore.

### `RequiresPreviewFeaturesAttribute` {#type-system-runtime-versioning-requirespreviewfeaturesattribute}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RequiresPreviewFeaturesAttribute()` | Initializes a new instance of the `RequiresPreviewFeaturesAttribute` class. |
| 构造函数 | `RequiresPreviewFeaturesAttribute(string message)` | Initializes a new instance of the `RequiresPreviewFeaturesAttribute` class with the specified message. |
| 属性 | `Message` | Returns the optional message associated with this attribute instance. |
| 属性 | `Url` | Returns the optional URL associated with this attribute instance. |

### `SupportedOSPlatformAttribute` {#type-system-runtime-versioning-supportedosplatformattribute}

Records the operating system (and minimum version) that supports an API. Multiple attributes can be applied to indicate support on multiple operating systems.

> Callers can apply a `SupportedOSPlatformAttribute` or use guards to prevent calls to APIs on unsupported operating systems.
> A given platform should only be specified once.

### `SupportedOSPlatformGuardAttribute` {#type-system-runtime-versioning-supportedosplatformguardattribute}

Annotates a custom guard field, property or method with a supported platform name and optional version. Multiple attributes can be applied to indicate guard for multiple supported platforms.

> Callers can apply a `SupportedOSPlatformGuardAttribute` to a field, property or method and use that field, property or method in a conditional or assert statements in order to safely call platform specific APIs.
> The type of the field or property should be boolean, the method return type should be boolean in order to be used as platform guard.

### `TargetPlatformAttribute` {#type-system-runtime-versioning-targetplatformattribute}

Records the platform that the project targeted.

### `UnsupportedOSPlatformAttribute` {#type-system-runtime-versioning-unsupportedosplatformattribute}

Marks APIs that were removed in a given operating system version.

> Primarily used by OS bindings to indicate APIs that are only available in earlier versions.

### `UnsupportedOSPlatformGuardAttribute` {#type-system-runtime-versioning-unsupportedosplatformguardattribute}

Annotates the custom guard field, property or method with an unsupported platform name and optional version. Multiple attributes can be applied to indicate guard for multiple unsupported platforms.

> Callers can apply a `UnsupportedOSPlatformGuardAttribute` to a field, property or method and use that field, property or method in a conditional or assert statements as a guard to safely call APIs unsupported on those platforms.
> The type of the field or property should be boolean, the method return type should be boolean in order to be used as platform guard.

## `System.Threading.Tasks` {#ns-system-threading-tasks}

### `PolyfillExtensions` {#type-system-threading-tasks-polyfillextensions}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `get_CompletedTask()` | 继承自基类或接口文档。 |

### `TaskToAsyncResult` {#type-system-threading-tasks-tasktoasyncresult}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Begin(Task task, AsyncCallback callback, object state)` | Creates a new `IAsyncResult` from the specified `Task`, optionally invoking `callback` when the task has completed. 返回：An `IAsyncResult` to represent the task's asynchronous operation. This instance will also be passed to `callback` when it's invoked. |
| 方法 | `End(IAsyncResult asyncResult)` | Waits for the `Task` wrapped by the `IAsyncResult` returned by `TaskToAsyncResult.Begin(Task, AsyncCallback, object)` to complete. |
| 方法 | `End<T>(IAsyncResult asyncResult)` | Waits for the `Task<T>` wrapped by the `IAsyncResult` returned by `TaskToAsyncResult.Begin(Task, AsyncCallback, object)` to complete. 返回：The result of the `Task<T>` wrapped by the `IAsyncResult`. |
| 方法 | `Unwrap(IAsyncResult asyncResult)` | Extracts the underlying `Task` from an `IAsyncResult` created by `TaskToAsyncResult.Begin(Task, AsyncCallback, object)`. 返回：The `Task` wrapped by the `IAsyncResult`. |
| 方法 | `Unwrap<T>(IAsyncResult asyncResult)` | Extracts the underlying `Task<T>` from an `IAsyncResult` created by `TaskToAsyncResult.Begin(Task, AsyncCallback, object)`. 返回：The `Task<T>` wrapped by the `IAsyncResult`. |

## `System.Threading.Tasks.TaskToAsyncResult` {#ns-system-threading-tasks-tasktoasyncresult}

### `TaskAsyncResult` {#type-system-threading-tasks-tasktoasyncresult-taskasyncresult}

Provides a simple `IAsyncResult` that wraps a `Task`.

> We could use the Task as the IAsyncResult if the Task's AsyncState is the same as the object state, but that's very rare, in particular in a situation where someone cares about allocation, and always using TaskAsyncResult simplifies things and enables additional optimizations.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TaskAsyncResult(Task task, object state, AsyncCallback callback)` | Initializes the IAsyncResult with the Task to wrap and the associated object state. |
| 属性 | `AsyncState` | 继承自基类或接口文档。 |
| 属性 | `AsyncWaitHandle` | 继承自基类或接口文档。 |
| 属性 | `CompletedSynchronously` | 继承自基类或接口文档。 |
| 属性 | `IsCompleted` | 继承自基类或接口文档。 |
| 字段 | `_callback` | Callback to invoke when the wrapped task completes. |
| 字段 | `_task` | The wrapped Task. |

## `(Global)` {#ns-global}

### `Helpers` {#type-helpers}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `MaxAsync(IAsyncEnumerable<double> source, CancellationToken cancellationToken)` | Returns the maximum value in a sequence of values. 返回：The maximum value in the sequence. |
| 方法 | `MaxAsync(IAsyncEnumerable<double?> source, CancellationToken cancellationToken)` | Returns the maximum value in a sequence of nullable values. 返回：The maximum value in the sequence. |
| 方法 | `MaxAsync(IAsyncEnumerable<float?> source, CancellationToken cancellationToken)` | Returns the maximum value in a sequence of nullable values. 返回：The maximum value in the sequence. |
| 方法 | `MinAsync(IAsyncEnumerable<double> source, CancellationToken cancellationToken)` | Returns the minimum value in a sequence of values. 返回：The minimum value in the sequence. |
| 方法 | `MinAsync(IAsyncEnumerable<double?> source, CancellationToken cancellationToken)` | Returns the minimum value in a sequence of nullable values. 返回：The minimum value in the sequence. |
| 方法 | `MinAsync(IAsyncEnumerable<float?> source, CancellationToken cancellationToken)` | Returns the minimum value in a sequence of nullable values. 返回：The minimum value in the sequence. |

### `PolyfillExtensions` {#type-polyfillextensions}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `AddRange<T>(List<T> list, ReadOnlySpan<T> source)` | Adds the elements of the specified span to the end of the `List<T>`. |
| 方法 | `WaitAsync(Task task, CancellationToken cancellationToken)` | Gets a `Task` that will complete when the `task` completes or when the specified `cancellationToken` has cancellation requested. 返回：The `Task` representing the asynchronous wait. |
| 方法 | `WaitAsync(Task task, TimeSpan timeout)` | Gets a `Task` that will complete when the `task` completes or when the specified `cancellationToken` has cancellation requested. 返回：The `Task` representing the asynchronous wait. |
| 方法 | `WaitAsync(Task task, TimeSpan timeout, CancellationToken cancellationToken)` | Gets a `Task` that will complete when the `task` completes or when the specified `cancellationToken` has cancellation requested. 返回：The `Task` representing the asynchronous wait. |
| 方法 | `WaitAsync<TResult>(Task<TResult> task, CancellationToken cancellationToken)` | Gets a `Task<T>` that will complete when the `task` completes or when the specified `cancellationToken` has cancellation requested. 返回：The `Task<T>` representing the asynchronous wait. |

### `PolyfillExtensions_IntPtr` {#type-polyfillextensions-intptr}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Clamp(nint, nint, nint)` | 继承自基类或接口文档。 |

### `PolyfillExtensions_Task` {#type-polyfillextensions-task}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `WhenAll(ReadOnlySpan<Task>)` | 继承自基类或接口文档。 |
| 方法 | `WhenAll<T>(ReadOnlySpan<Task<TMethod>>)` | 继承自基类或接口文档。 |
| 方法 | `WhenAny(ReadOnlySpan<Task>)` | 继承自基类或接口文档。 |
| 方法 | `WhenAny<T>(ReadOnlySpan<Task<TMethod>>)` | 继承自基类或接口文档。 |
| 方法 | `WhenEach(IEnumerable<Task>)` | 继承自基类或接口文档。 |
| 方法 | `WhenEach<T>(IEnumerable<Task<TMethod>>)` | 继承自基类或接口文档。 |

### `PolyfillExtensions_UIntPtr` {#type-polyfillextensions-uintptr}

*类型*

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Clamp(nuint, nuint, nuint)` | 继承自基类或接口文档。 |
