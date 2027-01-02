---
title: "GFramework.Networking API 参考"
description: "GeWuYou.GFramework.Networking 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Networking"
doc_type: "reference"
generated: true
---

# GFramework.Networking API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Networking` |
| 程序集 | `GFramework.Networking` |
| 目标框架 | `net10.0` |
| 命名空间数 | 5 |
| 已记录类型数 | 30 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Networking.Authority`](#ns-gframework-networking-authority) | 6 |
| [`GFramework.Networking.Codec`](#ns-gframework-networking-codec) | 6 |
| [`GFramework.Networking.Reliability`](#ns-gframework-networking-reliability) | 12 |
| [`GFramework.Networking.Replication`](#ns-gframework-networking-replication) | 2 |
| [`GFramework.Networking.Transport`](#ns-gframework-networking-transport) | 4 |

## `GFramework.Networking.Authority` {#ns-gframework-networking-authority}

### `HostSeatAuthority` {#type-gframework-networking-authority-hostseatauthority}

`public sealed class HostSeatAuthority`

线程安全的联机主机席位权威实现，负责将传输对等体标识绑定到 1 起始席位、管理断线重连令牌、 维护单调递增的对局代数并协调战后全员确认屏障。

> 线程安全：全部公开属性与方法均由内部互斥锁保护，返回的集合与名册均为调用时刻的只读快照， 可在主循环与后台网络回调之间安全共享，但调用方仍需避免在外部持锁回调时重入产生死锁。
> 安全边界与失败模式：断线重连令牌默认使用 `RandomNumberGenerator` 生成并以 `CryptographicOperations.FixedTimeEquals(ReadOnlySpan<byte>, ReadOnlySpan<byte>)` 执行常量时间比对，避免时序侧信道； 权威层不会记录或输出任何令牌原文。若自定义令牌工厂返回空白或与其他席位重复的令牌， `HostSeatAuthority.BeginMatch(int?, bool, IReadOnlyDictionary<int, string>)` 与 `HostSeatAuthority.AdvanceGeneration(bool, bool)` 将抛出 `InvalidOperationException` 并保持既有对局状态不被部分破坏。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HostSeatAuthority(HostSeatAuthorityOptions options)` | 使用完整配置对象初始化主机席位权威。 |
| 构造函数 | `HostSeatAuthority(int maxSeats, int maxSupportedSeats)` | 使用指定的最大席位数与席位上限初始化主机席位权威。 |
| 属性 | `bool HasRemotePeer { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool MatchStarted { get; }` | 继承自基类或接口文档。 |
| 属性 | `int ActiveSeatCount { get; }` | 继承自基类或接口文档。 |
| 属性 | `int Generation { get; }` | 继承自基类或接口文档。 |
| 属性 | `int MaxSeats { get; }` | 继承自基类或接口文档。 |
| 属性 | `int MaxSupportedSeats { get; }` | 继承自基类或接口文档。 |
| 属性 | `int? LowestRemotePeerId { get; }` | 继承自基类或接口文档。 |
| 属性 | `IReadOnlyCollection<int> RemotePeerIds { get; }` | 继承自基类或接口文档。 |
| 属性 | `IReadOnlyDictionary<int, int> ConnectedRemotePeers { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool DetachRemotePeer(int peerId, out int detachedSeat, bool voluntaryLeave, bool clearPostMatchConfirmation)` | 继承自基类或接口文档。 |
| 方法 | `bool RemoveSeatMetadata(int seat, string key)` | 继承自基类或接口文档。 |
| 方法 | `bool RevokeReconnectToken(int seat)` | 继承自基类或接口文档。 |
| 方法 | `bool TryAttachRemotePeer(int peerId, out int assignedSeat)` | 继承自基类或接口文档。 |
| 方法 | `bool TryAttachRemotePeerToSeat(int peerId, int targetSeat)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetPeerForSeat(int seat, out int peerId)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetSeatForPeer(int peerId, out int seat)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetSeatMetadata(int seat, string key, out string value)` | 继承自基类或接口文档。 |
| 方法 | `bool TryReconnectRemotePeer(int newPeerId, string? reconnectToken, bool matchEnded, out int reclaimedSeat, out SeatReconnectRejectReason rejectReason)` | 继承自基类或接口文档。 |
| 方法 | `bool TrySetMaxSeats(int maxSeats)` | 继承自基类或接口文档。 |
| 方法 | `bool TrySetReconnectToken(int seat, string token)` | 继承自基类或接口文档。 |
| 方法 | `HostPostMatchBarrierState GetPostMatchBarrierState()` | 继承自基类或接口文档。 |
| 方法 | `HostPostMatchDecision SetPostMatchConfirmation(int senderPeerId, int generation, bool confirmed, bool matchEnded, bool rejectWhenAlreadyCompleted)` | 继承自基类或接口文档。 |
| 方法 | `int AdvanceGeneration(bool resetPostMatchConfirmations, bool reissueReconnectTokens)` | 继承自基类或接口文档。 |
| 方法 | `int BeginMatch(int? activeSeatCount, bool issueReconnectTokens, IReadOnlyDictionary<int, string>? presetReconnectTokens)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyDictionary<int, int> CompactLobbySeats()` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyDictionary<string, string> GetSeatMetadataSnapshot(int seat)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<HostSeatRosterEntry> BuildRoster(bool activeSeatsOnly)` | 继承自基类或接口文档。 |
| 方法 | `string? GetReconnectToken(int seat)` | 继承自基类或接口文档。 |
| 方法 | `void ClearSeatMetadata(int seat)` | 继承自基类或接口文档。 |
| 方法 | `void EndMatch(bool clearReconnectTokens)` | 继承自基类或接口文档。 |
| 方法 | `void ResetPostMatchConfirmations()` | 继承自基类或接口文档。 |
| 方法 | `void SetSeatMetadata(int seat, string key, string value)` | 继承自基类或接口文档。 |

### `HostSeatAuthorityOptions` {#type-gframework-networking-authority-hostseatauthorityoptions}

`public sealed class HostSeatAuthorityOptions`

配置 `HostSeatAuthority` 的席位上限与断线重连令牌签发参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HostSeatAuthorityOptions()` | — |
| 属性 | `Func<int, string>? ReconnectTokenFactory { get; init; }` | 获取或初始化可选的自定义重连令牌工厂，入参为 1 起始远程席位编号。 |
| 属性 | `int MaxSeats { get; init; }` | 获取或初始化房间初始最大席位数（含主机，默认 2）。 |
| 属性 | `int MaxSupportedSeats { get; init; }` | 获取或初始化权威实例支持的最大席位上限（默认 4）。 |
| 属性 | `int ReconnectTokenByteLength { get; init; }` | 获取或初始化默认密码学随机重连令牌的字节长度（6..64，默认 16）。 |
| 字段 | `const int DefaultReconnectTokenByteLength` | 获取默认断线重连令牌随机字节长度（16 字节，对应 32 位十六进制字符串）。 |
| 字段 | `const int MaxReconnectTokenByteLength` | 获取允许配置的最大令牌随机字节长度。 |
| 字段 | `const int MinReconnectTokenByteLength` | 获取允许配置的最小令牌随机字节长度。 |

### `PeerSeatRateLimiter` {#type-gframework-networking-authority-peerseatratelimiter}

`public sealed class PeerSeatRateLimiter`

按席位隔离的冷却时间限频器，适用于战术信号标点、聊天气泡或高频控制请求的权威节流。

> 线程安全：全部方法均通过内部互斥锁同步。若外部时钟出现回拨（当前 ticks 小于上次记录值）， 限频器将放行本次请求并刷新基准时间，避免单个席位被永久锁定。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerSeatRateLimiter(TimeSpan cooldown)` | 使用指定冷却时长初始化按席位限频器。 |
| 属性 | `TimeSpan Cooldown { get; }` | 获取当前配置的冷却时长。 |
| 方法 | `bool ResetSeat(int seat)` | 清除指定席位的冷却记录。 返回：若存在记录并成功移除返回 `true`。 |
| 方法 | `bool TryConsume(int seat, long nowUtcTicks)` | 尝试在指定时间戳为某席位消耗一次配额。 返回：允许通过并已更新记录返回 `true`；处于冷却期内返回 `false`。 |
| 方法 | `void Reset()` | 清除全部席位的冷却记录。 |

### `ReconnectGraceWindow` {#type-gframework-networking-authority-reconnectgracewindow}

`public sealed class ReconnectGraceWindow`

在主机轮询线程跟踪一个席位的重连期限。多席位可各自持有窗口，暂停与结算由宿主决定。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ReconnectGraceWindow()` | — |
| 属性 | `bool IsWaiting { get; }` | 等待尚未取消或到期。 |
| 属性 | `double RemainingSeconds { get; }` | 剩余的精确秒数。 |
| 属性 | `int SecondsRemaining { get; }` | 用于显示倒计时的向上取整秒数。 |
| 属性 | `int? Seat { get; }` | 当前等待的正数席位，空闲时为空。 |
| 方法 | `bool Advance(double deltaSeconds)` | 在等待期间推进真实时间。 返回：仅到期的那次调用返回真，之后窗口为空闲状态。 |
| 方法 | `bool Cancel(int seat)` | 仅取消匹配席位的等待。 返回：是否取消了等待。 |
| 方法 | `void Reset()` | 切换会话或结束等待时清除计时。 |
| 方法 | `void Start(int seat, double seconds)` | 用新的席位和时限替换当前等待窗口。 |

### `SeatCommandAcceptHandle` {#type-gframework-networking-authority-seatcommandaccepthandle}

`public readonly struct SeatCommandAcceptHandle`

标识一次被 `SeatCommandSequenceGuard<T>` 接受的命令序号记录， 用于确保 `SeatCommandSequenceGuard<T>.TryRecordVerdict(SeatCommandAcceptHandle, T)` 只能写入对应的接受代际， 避免在重置或恢复状态后被旧请求的迟到裁决覆盖。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SeatCommandAcceptHandle(int Seat, long Sequence, long AcceptToken)` | 标识一次被 `SeatCommandSequenceGuard<T>` 接受的命令序号记录， 用于确保 `SeatCommandSequenceGuard<T>.TryRecordVerdict(SeatCommandAcceptHandle, T)` 只能写入对应的接受代际， 避免在重置或恢复状态后被旧请求的迟到裁决覆盖。 |
| 属性 | `int Seat { get; init; }` | 权威席位编号。 |
| 属性 | `long AcceptToken { get; init; }` | 单调递增的唯一接受代际标识。 |
| 属性 | `long Sequence { get; init; }` | 被接受的单调命令序号。 |

### `SeatCommandSequenceGuard<TVerdict>` {#type-gframework-networking-authority-seatcommandsequenceguard-1}

`public sealed class SeatCommandSequenceGuard<TVerdict>`

按席位维护单调递增命令序号与最近裁决缓存的权威防重放保护器。

> 线程安全：全部方法均通过内部互斥锁保护。每次 `SeatCommandSequenceGuard<T>.TryAccept(int, long, ref T, ref SeatCommandAcceptHandle)` 接受新序号时都会签发一个唯一的 `SeatCommandAcceptHandle`；调用方在完成领域执行后通过 `SeatCommandSequenceGuard<T>.TryRecordVerdict(SeatCommandAcceptHandle, T)` 提交该句柄，从而保证 `SeatCommandSequenceGuard<T>.Reset()` 或 `SeatCommandSequenceGuard<T>.RestoreSeatState(int, long)` 之前的迟到裁决无法覆盖重置后的新条目。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SeatCommandSequenceGuard()` | — |
| 方法 | `bool TryRecordVerdict(SeatCommandAcceptHandle acceptHandle, TVerdict verdict)` | 使用 `SeatCommandSequenceGuard<T>.TryAccept(int, long, ref T, ref SeatCommandAcceptHandle)` 签发的唯一句柄记录权威裁决；若该条目已被后续序号、 `SeatCommandSequenceGuard<T>.Reset()` 或 `SeatCommandSequenceGuard<T>.RestoreSeatState(int, long)` 替换，则安全忽略并返回 `false`。 返回：成功写入当前条目返回 `true`；句柄过期或无效返回 `false`。 |
| 方法 | `long GetLastSequence(int seat)` | 查询指定席位最近一次被接受的命令序号；尚无记录时返回 0。 返回：最近已接受的序号。 |
| 方法 | `SequenceCheckOutcome TryAccept(int seat, long sequence, out TVerdict? cachedVerdict, out SeatCommandAcceptHandle acceptHandle)` | 检查指定席位提交的命令序号是否有效、可接受或命中幂等重放缓存。 返回：序号检查结果分类。 |
| 方法 | `void Reset()` | 清空全部席位的序号与裁决缓存（并使此前签发的句柄全部失效）。 |
| 方法 | `void RestoreSeatState(int seat, long lastSequence)` | 从检查点或持久化存档恢复某席位的最近已处理序号（不含旧裁决缓存，并使此前签发的句柄全部失效）。 |

## `GFramework.Networking.Codec` {#ns-gframework-networking-codec}

### `BinarySpanReader` {#type-gframework-networking-codec-binaryspanreader}

`public ref struct BinarySpanReader`

零堆分配的 `ReadOnlySpan<T>` 网络二进制读取器： 与 `PooledBinaryWriter` 严格对称，对所有定长原语、LEB128 变长整数、ZigZag 有符号整数、 16 位定点数与长度前缀载荷执行完整边界与溢出校验，防止畸形网络报文引发越界读取或 DoS 分配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `BinarySpanReader(ReadOnlySpan<byte> buffer)` | 使用指定只读字节切片初始化二进制读取器。 |
| 属性 | `bool IsAtEnd { get; }` | 获取是否已读取至切片末尾。 |
| 属性 | `int Length { get; }` | 获取底层切片总字节数。 |
| 属性 | `int Position { get; }` | 获取当前已读取字节偏移。 |
| 属性 | `int Remaining { get; }` | 获取尚未读取的剩余字节数。 |
| 方法 | `bool ReadBool()` | 读取布尔值字节（仅接受 `0` 或 `1`）。 返回：解码后的布尔值。 |
| 方法 | `byte ReadByte()` | 读取单个无符号字节。 返回：字节值。 |
| 方法 | `double ReadDouble()` | 按 IEEE-754 小端序读取双精度浮点数。 返回：双精度浮点数。 |
| 方法 | `float ReadFixed16(float min, float max)` | 按范围 `[min, max]` 读取并反量化无符号 16 位定点数。 返回：还原后的单精度浮点数（严格落于 `[min, max]` 内）。 |
| 方法 | `float ReadFixed16(float scale)` | 按比例因子 `scale` 读取并反量化有符号 16 位定点数。 返回：还原后的单精度浮点数。 |
| 方法 | `float ReadSingle()` | 按 IEEE-754 小端序读取单精度浮点数。 返回：单精度浮点数。 |
| 方法 | `int ReadInt32()` | 按小端序读取 32 位有符号整数。 返回：32 位有符号整数。 |
| 方法 | `int ReadZigZag()` | 读取 ZigZag + LEB128 编码的 32 位有符号整数。 返回：解码后的 32 位有符号整数。 |
| 方法 | `long ReadInt64()` | 按小端序读取 64 位有符号整数。 返回：64 位有符号整数。 |
| 方法 | `long ReadZigZag64()` | 读取 ZigZag + LEB128 编码的 64 位有符号整数。 返回：解码后的 64 位有符号整数。 |
| 方法 | `ReadOnlySpan<byte> ReadBytes(int count)` | 零拷贝切出指定长度的字节视图并推进游标。 返回：长度为 `count` 的只读切片。 |
| 方法 | `ReadOnlySpan<byte> ReadLengthPrefixedBytes(int maxLength)` | 读取带 LEB128 长度前缀的字节切片，并强制校验最大允许长度与剩余缓冲区边界。 返回：零拷贝只读字节切片。 |
| 方法 | `short ReadInt16()` | 按小端序读取 16 位有符号整数。 返回：16 位有符号整数。 |
| 方法 | `string ReadString(int maxByteLength)` | 读取带 LEB128 字节长度前缀的 UTF-8 字符串。 返回：解码后的字符串。 |
| 方法 | `uint ReadUInt32()` | 按小端序读取 32 位无符号整数。 返回：32 位无符号整数。 |
| 方法 | `uint ReadVarUInt()` | 读取无符号 LEB128 变长编码的 32 位无符号整数（严格拒绝超过 5 字节或第 5 字节高位溢出的编码）。 返回：解码后的 32 位无符号整数。 |
| 方法 | `ulong ReadUInt64()` | 按小端序读取 64 位无符号整数。 返回：64 位无符号整数。 |
| 方法 | `ulong ReadVarUInt64()` | 读取无符号 LEB128 变长编码的 64 位无符号整数（严格拒绝超过 10 字节或第 10 字节高位溢出的编码）。 返回：解码后的 64 位无符号整数。 |
| 方法 | `ushort ReadUInt16()` | 按小端序读取 16 位无符号整数。 返回：16 位无符号整数。 |
| 方法 | `void Skip(int count)` | 跳过指定数量的字节并校验边界。 |

### `CompressedPacketCodec<TEnvelope>` {#type-gframework-networking-codec-compressedpacketcodec-1}

`public sealed class CompressedPacketCodec<TEnvelope>`

为任意 `IPacketCodec<T>` 增加透明 Brotli 压缩分帧与解压炸弹防护的通用编解码装饰器。

> 线格式由 1 字节帧标志头与载荷主体构成：`0x00` 表示未经压缩的原始内层载荷（低于压缩阈值或压缩后未缩小时自动直通）； `0x01` 表示使用 Brotli 压缩的内层载荷。
> 当用于压缩大型权威状态快照时，建议将内层编解码器（例如 `JsonPacketCodec<T>`）的上限配置为 与 `CompressedPacketCodec<T>.MaxUncompressedBytes` 一致，并由本装饰器的 `CompressedPacketCodec<T>.MaxWirePayloadBytes` 约束实际网络传输字节数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CompressedPacketCodec(IPacketCodec<TEnvelope> innerCodec, int maxWirePayloadBytes, int maxUncompressedBytes, int compressionThresholdBytes, CompressionLevel compressionLevel)` | 使用内层编解码器与压缩边界配置初始化压缩编解码装饰器。 |
| 属性 | `CompressionLevel CompressionLevel { get; }` | 获取当前使用的 Brotli 压缩级别。 |
| 属性 | `int CompressionThresholdBytes { get; }` | 获取启用压缩所需的最小原始载荷字节数。 |
| 属性 | `int MaxUncompressedBytes { get; }` | 获取单条报文允许的最大未压缩字节数。 |
| 属性 | `int MaxWirePayloadBytes { get; }` | 获取单条线上传输报文允许的最大字节数（含 1 字节帧头）。 |
| 方法 | `bool TryDecode(ReadOnlySpan<byte> payload, out TEnvelope? envelope, out string? error)` | 继承自基类或接口文档。 |
| 方法 | `bool TryEncode(TEnvelope envelope, out byte[]? payload, out string? error)` | 继承自基类或接口文档。 |
| 方法 | `byte[] Encode(TEnvelope envelope)` | 继承自基类或接口文档。 |

### `DelegatePacketCodec<TEnvelope>` {#type-gframework-networking-codec-delegatepacketcodec-1}

`public sealed class DelegatePacketCodec<TEnvelope>`

基于自定义编码与解码委托实现的轻量级协议编解码器，统一执行非空与最大载荷字节上限校验。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DelegatePacketCodec(Func<TEnvelope, byte[]> encoder, PacketDecodeDelegate<TEnvelope> decoder, int maxPayloadBytes)` | 使用自定义编码与解码委托初始化编解码器。 |
| 属性 | `int MaxPayloadBytes { get; }` | 获取单条协议报文允许的最大字节数。 |
| 方法 | `bool TryDecode(ReadOnlySpan<byte> payload, out TEnvelope? envelope, out string? error)` | 继承自基类或接口文档。 |
| 方法 | `bool TryEncode(TEnvelope envelope, out byte[]? payload, out string? error)` | 继承自基类或接口文档。 |
| 方法 | `byte[] Encode(TEnvelope envelope)` | 继承自基类或接口文档。 |

### `JsonPacketCodec<TEnvelope>` {#type-gframework-networking-codec-jsonpacketcodec-1}

`public sealed class JsonPacketCodec<TEnvelope>`

基于 `JsonTypeInfo<T>` 的零反射、AOT 友好 UTF-8 JSON 协议报文编解码器。

> 该编解码器不调用基于反射的 `JsonSerializer` 重载，要求调用方显式传入由 `JsonSerializerContext` 生成的 `JsonTypeInfo<T>`，并在编码与解码边界统一施加最大载荷限制与可选结构校验。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `JsonPacketCodec(JsonTypeInfo<TEnvelope> typeInfo, int maxPayloadBytes, Func<TEnvelope, string?>? validator)` | 使用源生成的 JSON 类型元数据与可选结构校验器初始化编解码器。 |
| 属性 | `int MaxPayloadBytes { get; }` | 获取单条报文允许的最大 UTF-8 字节数。 |
| 方法 | `bool TryDecode(ReadOnlySpan<byte> payload, out TEnvelope? envelope, out string? error)` | 继承自基类或接口文档。 |
| 方法 | `bool TryEncode(TEnvelope envelope, out byte[]? payload, out string? error)` | 继承自基类或接口文档。 |
| 方法 | `byte[] Encode(TEnvelope envelope)` | 继承自基类或接口文档。 |

### `PacketDecodeDelegate<TEnvelope>` {#type-gframework-networking-codec-packetdecodedelegate-1}

`public delegate bool PacketDecodeDelegate<TEnvelope>(ReadOnlySpan<byte> payload, out TEnvelope? envelope, out string? error)`

表示将原始字节载荷安全解码为强类型协议信封的委托签名。

### `PooledBinaryWriter` {#type-gframework-networking-codec-pooledbinarywriter}

`public sealed class PooledBinaryWriter`

基于 `ArrayPool<T>` 的零 GC 压力网络二进制写入器： 支持定长小端序原语、无符号 LEB128 变长整数（`PooledBinaryWriter.WriteVarUInt(uint)`）、 ZigZag 有符号变长整数（`PooledBinaryWriter.WriteZigZag(int)`）、带严格越界校验的 16 位定点数（`PooledBinaryWriter.WriteFixed16(float, float, float)`） 以及长度前缀字节/UTF-8 字符串。

> 调用方必须通过 `using` 或显式调用 `PooledBinaryWriter.Dispose()` 归还池化缓冲区； 此类型非线程安全，应在单条序列化管线上独占使用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PooledBinaryWriter(int initialCapacity, int maxCapacity, ArrayPool<byte>? pool)` | 使用指定初始容量、上限与数组池创建池化二进制写入器。 |
| 属性 | `int WrittenCount { get; }` | 获取当前已写入的总字节数。 |
| 属性 | `ReadOnlyMemory<byte> WrittenMemory { get; }` | 获取指向当前已写入字节区间的只读内存视图。 |
| 属性 | `ReadOnlySpan<byte> WrittenSpan { get; }` | 获取指向当前已写入字节区间的只读切片。 |
| 方法 | `byte[] ToArray()` | 将当前已写入内容复制为一个独立字节数组。 返回：长度为 `PooledBinaryWriter.WrittenCount` 的新数组。 |
| 方法 | `void Dispose()` | 归还底层池化数组并标记写入器已释放。 |
| 方法 | `void Reset()` | 将写入游标归零以复用当前池化缓冲区。 |
| 方法 | `void WriteBool(bool value)` | 将布尔值编码为单字节（`1` 或 `0`）写入。 |
| 方法 | `void WriteByte(byte value)` | 写入单个无符号字节。 |
| 方法 | `void WriteBytes(ReadOnlySpan<byte> bytes)` | 直接写入一段原始字节切片。 |
| 方法 | `void WriteDouble(double value)` | 按 IEEE-754 小端序写入双精度浮点数。 |
| 方法 | `void WriteFixed16(float value, float min, float max)` | 将处于闭区间 `[min, max]` 内的有限浮点数线性量化为无符号 16 位定点数（`0..65535`）， 并在范围非法或值越界时抛出异常。 |
| 方法 | `void WriteFixed16(float value, float scale)` | 将有限浮点数按比例因子 `scale` 量化为有符号 16 位定点数（`short`）并执行严格上下界检查。 |
| 方法 | `void WriteInt16(short value)` | 按小端序写入 16 位有符号整数。 |
| 方法 | `void WriteInt32(int value)` | 按小端序写入 32 位有符号整数。 |
| 方法 | `void WriteInt64(long value)` | 按小端序写入 64 位有符号整数。 |
| 方法 | `void WriteLengthPrefixedBytes(ReadOnlySpan<byte> bytes)` | 写入以 LEB128 长度前缀开头的字节块。 |
| 方法 | `void WriteSingle(float value)` | 按 IEEE-754 小端序写入单精度浮点数。 |
| 方法 | `void WriteString(string value)` | 将字符串按 LEB128 字节长度前缀 + UTF-8 字节序列写入。 |
| 方法 | `void WriteUInt16(ushort value)` | 按小端序写入 16 位无符号整数。 |
| 方法 | `void WriteUInt32(uint value)` | 按小端序写入 32 位无符号整数。 |
| 方法 | `void WriteUInt64(ulong value)` | 按小端序写入 64 位无符号整数。 |
| 方法 | `void WriteVarUInt(uint value)` | 按无符号 LEB128 变长编码写入 32 位无符号整数（占 1..5 字节）。 |
| 方法 | `void WriteVarUInt64(ulong value)` | 按无符号 LEB128 变长编码写入 64 位无符号整数（占 1..10 字节）。 |
| 方法 | `void WriteZigZag(int value)` | 对 32 位有符号整数执行 ZigZag 映射后以 LEB128 变长编码写入，使小绝对值负数仅占 1 字节。 |
| 方法 | `void WriteZigZag64(long value)` | 对 64 位有符号整数执行 ZigZag 映射后以 LEB128 变长编码写入。 |
| 字段 | `const int DefaultInitialCapacity` | 默认初始池化缓冲区字节容量。 |
| 字段 | `const int DefaultMaxCapacity` | 默认单报文最大允许写入字节上限（4 MiB），防止异常载荷导致内存耗尽。 |

## `GFramework.Networking.Reliability` {#ns-gframework-networking-reliability}

### `AutoReconnectDecision` {#type-gframework-networking-reliability-autoreconnectdecision}

`public readonly struct AutoReconnectDecision`

封装 `AutoReconnectPolicy.ScheduleNextAttempt(PeerDisconnectReason?)` 产出的单次重试调度裁决。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AutoReconnectDecision(bool ShouldRetry, int AttemptNumber, TimeSpan Delay, AutoReconnectState State)` | 封装 `AutoReconnectPolicy.ScheduleNextAttempt(PeerDisconnectReason?)` 产出的单次重试调度裁决。 |
| 属性 | `AutoReconnectState State { get; init; }` | 调度后的策略状态。 |
| 属性 | `bool ShouldRetry { get; init; }` | 允许继续自动重连时为 `true`；已停止、已耗尽或断连不可恢复时为 `false`。 |
| 属性 | `int AttemptNumber { get; init; }` | 本次调度对应的 1 起始重试编号；拒绝重试时为当前累计重试次数。 |
| 属性 | `TimeSpan Delay { get; init; }` | 本次需等待的退避延迟（已包含抖动与上限钳位）；拒绝重试时为 `TimeSpan.Zero`。 |

### `AutoReconnectPolicy` {#type-gframework-networking-reliability-autoreconnectpolicy}

`public sealed class AutoReconnectPolicy`

实现指数退避、可注入确定性抖动、最大重试上限与稳定在线冷却重置的自动重连策略状态机。

> 本类型仅负责退避与重试预算决策，不直接操作套接字或自动发起网络调用；建议与 `PeerReconnectCoordinator` 组合使用以协调底层建连与快照恢复阶段。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AutoReconnectPolicy(AutoReconnectPolicyOptions? options, Func<double>? jitterProvider, TimeProvider? timeProvider)` | 使用指定配置、可选确定性抖动源与可选时钟提供器创建自动重连策略实例。 |
| 属性 | `AutoReconnectState State { get; }` | 获取当前自动重连状态。 |
| 属性 | `int AttemptCount { get; }` | 获取当前周期内已调度的累计重试次数。 |
| 属性 | `int RemainingAttempts { get; }` | 获取当前周期内剩余允许的重试次数。 |
| 属性 | `TimeSpan RemainingBackoff { get; }` | 获取当前退避窗口剩余等待时长；非 `AutoReconnectState.WaitingBackoff` 状态时为 `TimeSpan.Zero`。 |
| 属性 | `TimeSpan? CurrentDelay { get; }` | 获取最近一次调度生成的退避延迟；尚未调度或已重置时为 `null`。 |
| 方法 | `AutoReconnectDecision ScheduleNextAttempt(PeerDisconnectReason? reason)` | 按当前状态与可选断连原因调度下一次自动重连。 返回：包含是否继续重试、尝试编号、本次退避时长与新状态的裁决。 |
| 方法 | `bool Advance(double deltaSeconds)` | 以秒数推进退避倒计时；仅在本次调用恰好将状态从 `AutoReconnectState.WaitingBackoff` 推进至 `AutoReconnectState.Attempting` 时返回 `true`。 返回：退避刚到期并允许发起重连时返回 `true`；否则返回 `false`。 |
| 方法 | `bool Advance(TimeSpan delta)` | 推进退避倒计时；仅在本次调用恰好将状态从 `AutoReconnectState.WaitingBackoff` 推进至 `AutoReconnectState.Attempting` 时返回 `true`。 返回：退避刚到期并允许发起重连时返回 `true`；否则返回 `false`。 |
| 方法 | `bool TryResetCooldownIfStable()` | 基于单调时钟检查连接稳定在线时长是否已达到冷却重置阈值；达到后自动清零重试计数与当前退避记录。 返回：本次调用触发了冷却重置时返回 `true`；否则返回 `false`。 |
| 方法 | `void NotifyConnected()` | 通知策略底层连接已恢复；若配置的稳定重置时长为 0 则立即清零重试计数，否则开始稳定在线冷却计时。 |
| 方法 | `void Reset()` | 完全重置策略状态、重试计数与计时器，恢复到初始 `AutoReconnectState.Idle` 状态。 |
| 方法 | `void Stop()` | 主动停止后续自动重连调度，直至显式调用 `AutoReconnectPolicy.Reset()`。 |

### `AutoReconnectPolicyOptions` {#type-gframework-networking-reliability-autoreconnectpolicyoptions}

`public sealed class AutoReconnectPolicyOptions`

配置 `AutoReconnectPolicy` 的指数退避、抖动比例、最大重试次数与稳定连接冷却重置时长。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AutoReconnectPolicyOptions()` | — |
| 属性 | `double BackoffMultiplier { get; init; }` | 获取或初始化每次失败后的指数退避倍率（必须为有限值且大于等于 1.0，默认 2.0）。 |
| 属性 | `double JitterRatio { get; init; }` | 获取或初始化对称抖动比例（必须在 `[0.0, 1.0]` 范围内，默认 0.2，表示在 `±20%` 范围内抖动并钳位到 `[0, MaxDelay]`）。 |
| 属性 | `int MaxAttempts { get; init; }` | 获取或初始化连续失败允许的最大重连次数（必须大于等于 0，默认 5；设为 0 表示禁用自动重连）。 |
| 属性 | `TimeSpan BaseDelay { get; init; }` | 获取或初始化首次重连的基础退避延迟（必须大于 `TimeSpan.Zero`，默认 1 秒）。 |
| 属性 | `TimeSpan MaxDelay { get; init; }` | 获取或初始化单次退避延迟上限（必须大于等于 `AutoReconnectPolicyOptions.BaseDelay`，默认 30 秒）。 |
| 属性 | `TimeSpan StableConnectionResetDuration { get; init; }` | 获取或初始化重连成功后持续稳定在线多长时间即自动清零重试计数与退避阶梯（必须大于等于 `TimeSpan.Zero`，默认 30 秒）。 |

### `AutoReconnectState` {#type-gframework-networking-reliability-autoreconnectstate}

`public enum AutoReconnectState`

表示 `AutoReconnectPolicy` 当前所处的自动重连状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Attempting` | 退避已到期，等待调用方执行本次重连并反馈成功或再次失败。 |
| 字段 | `Exhausted` | 已耗尽允许的最大重试次数，不再调度后续重连。 |
| 字段 | `Idle` | 未处于退避或尝试状态（例如已连接或尚未调度重连）。 |
| 字段 | `Stopped` | 因主动停止或不可恢复断连而终止自动重连，直至显式重置。 |
| 字段 | `WaitingBackoff` | 正在等待本次退避倒计时到期。 |

### `BackpressureAction` {#type-gframework-networking-reliability-backpressureaction}

`public enum BackpressureAction`

表示基于发送队列与待发字节水位产出的背压可控降级建议。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `DisconnectProtection` | 积压突破断开保护上限，建议主动断开滞后对等体或回退全量同步以保护主机与内存。 |
| 字段 | `DropNonCritical` | 积压持续攀升，建议丢弃不可靠或非关键同步报文仅保留关键指令与可靠状态。 |
| 字段 | `Normal` | 发送队列与待发字节处于健康水位，正常发送全部报文。 |
| 字段 | `Throttle` | 触发高水位背压，建议降低快照或状态同步发送频率。 |

### `PeerBackpressureController` {#type-gframework-networking-reliability-peerbackpressurecontroller}

`public sealed class PeerBackpressureController`

基于在途消息数与待发字节双维度低/高水位迟滞阈值的对等背压控制器，输出稳定且防抖动的可控降级建议。

> 任一维度触及更高水位时立即升级降级建议；仅当消息数与待发字节两个维度同时回落到对应迟滞低水位以下时才逐步解除背压， 避免在阈值附近频繁在正常与限流之间抖动切换。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerBackpressureController(PeerBackpressureOptions? options)` | 使用指定水位配置创建背压控制器实例。 |
| 属性 | `PeerBackpressureState CurrentState { get; }` | 获取最近一次评估产出的背压状态快照。 |
| 方法 | `PeerBackpressureState Update(int inFlightMessages, long pendingSendBytes)` | 根据当前在途消息数与待发字节数更新背压状态机并返回最新降级建议。 返回：更新后的背压状态快照。 |
| 方法 | `PeerBackpressureState Update(PeerTransportDiagnosticsSnapshot diagnostics)` | 使用 `PeerTransportDiagnosticsSnapshot` 中的发送队列深度与待发字节数更新背压状态机。 返回：更新后的背压状态快照。 |
| 方法 | `void Reset()` | 将背压控制器重置回 `BackpressureAction.Normal` 初始状态。 |

### `PeerBackpressureOptions` {#type-gframework-networking-reliability-peerbackpressureoptions}

`public sealed class PeerBackpressureOptions`

配置 `PeerBackpressureController` 的消息数与待发字节迟滞水位及分级降级阈值。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerBackpressureOptions()` | — |
| 属性 | `int DisconnectMessages { get; init; }` | 获取或初始化触发 `BackpressureAction.DisconnectProtection` 的在途消息数上限（必须大于等于 `PeerBackpressureOptions.DropNonCriticalMessages`，默认 512）。 |
| 属性 | `int DropNonCriticalMessages { get; init; }` | 获取或初始化触发 `BackpressureAction.DropNonCritical` 的在途消息数阈值（必须大于等于 `PeerBackpressureOptions.HighWatermarkMessages`，默认 256）。 |
| 属性 | `int HighWatermarkMessages { get; init; }` | 获取或初始化触发 `BackpressureAction.Throttle` 的在途消息数高水位（必须大于 `PeerBackpressureOptions.LowWatermarkMessages`，默认 128）。 |
| 属性 | `int LowWatermarkMessages { get; init; }` | 获取或初始化退出背压回到 `BackpressureAction.Normal` 的在途消息数低水位（非负，默认 32）。 |
| 属性 | `long DisconnectBytes { get; init; }` | 获取或初始化触发 `BackpressureAction.DisconnectProtection` 的待发字节上限（必须大于等于 `PeerBackpressureOptions.DropNonCriticalBytes`，默认 1 MiB）。 |
| 属性 | `long DropNonCriticalBytes { get; init; }` | 获取或初始化触发 `BackpressureAction.DropNonCritical` 的待发字节阈值（必须大于等于 `PeerBackpressureOptions.HighWatermarkBytes`，默认 512 KiB）。 |
| 属性 | `long HighWatermarkBytes { get; init; }` | 获取或初始化触发 `BackpressureAction.Throttle` 的待发字节高水位（必须大于 `PeerBackpressureOptions.LowWatermarkBytes`，默认 256 KiB）。 |
| 属性 | `long LowWatermarkBytes { get; init; }` | 获取或初始化退出背压回到 `BackpressureAction.Normal` 的待发字节低水位（非负，默认 64 KiB）。 |

### `PeerBackpressureState` {#type-gframework-networking-reliability-peerbackpressurestate}

`public readonly struct PeerBackpressureState`

封装 `PeerBackpressureController` 在某次水位观测后的背压状态与降级建议。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerBackpressureState(BackpressureAction Action, int InFlightMessages, long PendingSendBytes)` | 封装 `PeerBackpressureController` 在某次水位观测后的背压状态与降级建议。 |
| 属性 | `BackpressureAction Action { get; init; }` | 当前建议采取的背压降级动作。 |
| 属性 | `bool IsPressured { get; }` | 获取当前是否处于任何背压降级状态。 |
| 属性 | `bool ShouldDisconnect { get; }` | 获取当前是否已触发断开保护建议。 |
| 属性 | `bool ShouldDropNonCritical { get; }` | 获取当前是否建议丢弃不可靠或非关键报文。 |
| 属性 | `int InFlightMessages { get; init; }` | 本次观测的在途或排队消息数量。 |
| 属性 | `long PendingSendBytes { get; init; }` | 本次观测的待发送字节数。 |

### `PeerHeartbeatMonitor` {#type-gframework-networking-reliability-peerheartbeatmonitor}

`public sealed class PeerHeartbeatMonitor`

支持可注入时钟的确定性对等心跳监控器：负责心跳发送调度、疑似失联/超时判定与防倒退 RTT/抖动样本追踪。

> 面向单线程轮询循环设计。内部经过时长全部基于单调时间戳（`TimeProvider.GetTimestamp()`）计算， 仅在快照展示字段记录 UTC 壁钟时间，避免系统校时向前或向后跳变导致误超时、负 RTT 或 `TimeSpan` 溢出。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerHeartbeatMonitor(PeerHeartbeatOptions? options, TimeProvider? timeProvider)` | 使用指定配置与可选时钟提供器创建心跳监控器实例。 |
| 属性 | `double? JitterMs { get; }` | 获取估算的往返延迟抖动（毫秒）；尚无样本时为 `null`。 |
| 属性 | `double? LastRttMs { get; }` | 获取当前测得的最近一次往返延迟样本（毫秒）；尚无样本时为 `null`。 |
| 属性 | `double? SmoothedRttMs { get; }` | 获取 EWMA 平滑后的往返延迟（毫秒）；尚无样本时为 `null`。 |
| 属性 | `long LastAcknowledgedSequence { get; }` | 获取最近一次确认的心跳序号；尚未确认时为 `0`。 |
| 属性 | `long LastSentSequence { get; }` | 获取最近一次发出的心跳序号；尚未发出时为 `0`。 |
| 方法 | `bool RecordHeartbeatReceived(long? acknowledgedSequence)` | 记录收到对端心跳响应或保活报文；若携带与在途探测匹配的 `acknowledgedSequence` 则同步更新 RTT 与抖动统计。 返回：当成功匹配在途序号并记录新 RTT 样本时返回 `true`；仅刷新活跃时间时返回 `false`。 |
| 方法 | `bool TryConsumeDueHeartbeat(out long sequence)` | 检查当前是否已到达心跳发送时机；若已到期则分配下一个单调递增序号并记录发送时间。 返回：应立即发送一次心跳返回 `true`；否则返回 `false`。 |
| 方法 | `PeerHeartbeatSnapshot CaptureSnapshot()` | 捕获当前心跳监控器的完整只读诊断快照。 返回：包含健康状态、序号、RTT、抖动与时间戳的不可变快照。 |
| 方法 | `PeerHeartbeatStatus Evaluate()` | 按当前单调时钟评估对端健康状态。 返回：当前的心跳健康状态。 |
| 方法 | `void RecordActivity()` | 记录收到任意业务入站报文以刷新对端活跃时间，不改动心跳确认序号与 RTT 统计。 |
| 方法 | `void Reset()` | 重置心跳状态与样本统计，并以当前单调时钟重新锚定计时起点。 |

### `PeerHeartbeatOptions` {#type-gframework-networking-reliability-peerheartbeatoptions}

`public sealed class PeerHeartbeatOptions`

配置 `PeerHeartbeatMonitor` 的发送周期、疑似失联阈值、超时阈值与 RTT 平滑参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerHeartbeatOptions()` | — |
| 属性 | `double RttSmoothingFactor { get; init; }` | 获取或初始化指数加权移动平均（EWMA）RTT 平滑因子（必须在 `(0, 1]` 内，默认 0.25）。 |
| 属性 | `int MaxTrackedPendingPings { get; init; }` | 获取或初始化最多保留的未确认在途心跳序号记录数（必须大于等于 1，默认 64）。 |
| 属性 | `TimeSpan Interval { get; init; }` | 获取或初始化心跳发送间隔（必须大于 `TimeSpan.Zero`，默认 2 秒）。 |
| 属性 | `TimeSpan SuspectThreshold { get; init; }` | 获取或初始化进入 `PeerHeartbeatStatus.Suspect` 状态的静默时长阈值（必须大于 `TimeSpan.Zero`，默认 5 秒）。 |
| 属性 | `TimeSpan TimeoutThreshold { get; init; }` | 获取或初始化进入 `PeerHeartbeatStatus.TimedOut` 状态的静默时长阈值（必须大于等于 `PeerHeartbeatOptions.SuspectThreshold`，默认 10 秒）。 |

### `PeerHeartbeatSnapshot` {#type-gframework-networking-reliability-peerheartbeatsnapshot}

`public readonly struct PeerHeartbeatSnapshot`

封装 `PeerHeartbeatMonitor` 当前的健康状态、心跳序号、RTT/抖动样本与最近通信时间快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerHeartbeatSnapshot(PeerHeartbeatStatus Status, long LastSentSequence, long LastAcknowledgedSequence, double? LastRttMs, double? SmoothedRttMs, double? JitterMs, TimeSpan TimeSinceLastReceive, DateTimeOffset? LastSentUtc, DateTimeOffset? LastReceivedUtc)` | 封装 `PeerHeartbeatMonitor` 当前的健康状态、心跳序号、RTT/抖动样本与最近通信时间快照。 |
| 属性 | `DateTimeOffset? LastReceivedUtc { get; init; }` | 最近一次收到心跳或活跃报文的 UTC 时间；尚未收到时为 `null`。 |
| 属性 | `DateTimeOffset? LastSentUtc { get; init; }` | 最近一次发出心跳的 UTC 时间；尚未发出时为 `null`。 |
| 属性 | `double? JitterMs { get; init; }` | 估算的往返延迟抖动（毫秒）；尚无样本时为 `null`。 |
| 属性 | `double? LastRttMs { get; init; }` | 最近一次测得的往返延迟样本（毫秒）；尚无样本时为 `null`。 |
| 属性 | `double? SmoothedRttMs { get; init; }` | EWMA 平滑后的往返延迟（毫秒）；尚无样本时为 `null`。 |
| 属性 | `long LastAcknowledgedSequence { get; init; }` | 最近一次确认的心跳序号；尚未确认时为 `0`。 |
| 属性 | `long LastSentSequence { get; init; }` | 最近一次发出的心跳序号；尚未发出时为 `0`。 |
| 属性 | `PeerHeartbeatStatus Status { get; init; }` | 当前心跳健康状态。 |
| 属性 | `TimeSpan TimeSinceLastReceive { get; init; }` | 自上次收到心跳或活跃报文以来经过的防倒退单调时长。 |

### `PeerHeartbeatStatus` {#type-gframework-networking-reliability-peerheartbeatstatus}

`public enum PeerHeartbeatStatus`

表示对等连接心跳健康度评估结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Healthy` | 对端在预期窗口内有活跃响应或收包，链路健康。 |
| 字段 | `Suspect` | 超过疑似失联阈值但尚未超时，适合触发界面告警或探测重试。 |
| 字段 | `TimedOut` | 超过超时阈值仍未收到任何响应，判定对端已失联。 |

## `GFramework.Networking.Replication` {#ns-gframework-networking-replication}

### `AuthoritativePeerReplicationTracker` {#type-gframework-networking-replication-authoritativepeerreplicationtracker}

`public sealed class AuthoritativePeerReplicationTracker`

引擎无关的权威主机对等体复制状态追踪器：按对等体维护全量基线需求标记、已发送与已确认逻辑刻、 连续发送失败计数及累计出站流量，供主机复制引擎决定向每个客机下发全量快照还是增量帧。

> 线程安全：全部公开属性与方法均由内部互斥锁同步，返回的快照集合均为调用时刻的不可变副本， 可安全在主仿真线程与网络轮询/诊断线程之间并发访问。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AuthoritativePeerReplicationTracker()` | — |
| 属性 | `int TrackedPeerCount { get; }` | 获取当前追踪的远程对等体数量。 |
| 方法 | `bool RemovePeer(int peerId)` | 停止追踪已断开连接的远程对等体。 返回：曾被追踪并成功移除返回 `true`。 |
| 方法 | `bool RequiresFullSync(int peerId)` | 查询指定对等体当前是否需要发送全量快照。 返回：未追踪或需要全量同步时返回 `true`。 |
| 方法 | `bool TryGetState(int peerId, out PeerReplicationState snapshot)` | 获取指定对等体的当前复制状态快照。 返回：对等体正在被追踪返回 `true`。 |
| 方法 | `IReadOnlyList<PeerReplicationState> CaptureSnapshots()` | 获取所有已追踪对等体的只读状态快照（按 PeerId 升序）。 返回：只读状态列表。 |
| 方法 | `void Clear()` | 清空全部对等体追踪记录。 |
| 方法 | `void MarkAllFullSyncRequired()` | 标记全部已追踪对等体均需重新接收全量快照（如切图、读档或重开对局）。 |
| 方法 | `void MarkFullSyncRequired(int peerId)` | 标记指定对等体下一次必须接收全量快照。 |
| 方法 | `void RecordAck(int peerId, long acknowledgedTick)` | 记录远端对等体确认收到的最新逻辑刻（单调不减）。 |
| 方法 | `void RecordDelivery(int peerId, long tick, bool isFullSync, bool succeeded, int encodedByteCount)` | 记录一次出站快照或增量帧的发送结果；若发送失败则自动递增连续失败计数并按需回退到全量同步。 |
| 方法 | `void TrackPeer(int peerId)` | 开始追踪一个新连入的远程对等体（默认标记需要发送初始全量快照）。 |

### `PeerReplicationState` {#type-gframework-networking-replication-peerreplicationstate}

`public readonly struct PeerReplicationState`

单个远程对等体在权威主机同步引擎中的只读状态快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerReplicationState(int PeerId, long LastSentTick, long LastAcknowledgedTick, bool RequiresFullSync, int ConsecutiveSendFailures, long TotalBytesSent)` | 单个远程对等体在权威主机同步引擎中的只读状态快照。 |
| 属性 | `bool RequiresFullSync { get; init; }` | 下一次同步是否必须发送完整基线快照而非增量补丁。 |
| 属性 | `int ConsecutiveSendFailures { get; init; }` | 连续发送失败次数。 |
| 属性 | `int PeerId { get; init; }` | 远程对等体标识。 |
| 属性 | `long LastAcknowledgedTick { get; init; }` | 远端已确认收到的最新逻辑刻。 |
| 属性 | `long LastSentTick { get; init; }` | 最近一次成功发送的逻辑刻。 |
| 属性 | `long TotalBytesSent { get; init; }` | 累计成功发送的字节数。 |

## `GFramework.Networking.Transport` {#ns-gframework-networking-transport}

### `InMemoryPeerTransport<TEnvelope>` {#type-gframework-networking-transport-inmemorypeertransport-1}

`public sealed class InMemoryPeerTransport<TEnvelope>`

由 `InMemoryPeerTransportHub<T>` 创建的单个进程内环回对等传输端。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool CanReconnect { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsActive { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsConnected { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsHost { get; }` | 继承自基类或接口文档。 |
| 属性 | `int EndpointPort { get; }` | 继承自基类或接口文档。 |
| 属性 | `int? AssignedPeerId { get; }` | 获取客户端端由枢纽分配的对等体标识；主机端或未连接时为 `null`。 |
| 属性 | `int? RemotePeerId { get; }` | 继承自基类或接口文档。 |
| 属性 | `IReadOnlyCollection<int> ConnectedPeers { get; }` | 继承自基类或接口文档。 |
| 属性 | `PeerConnectionState ConnectionState { get; }` | 继承自基类或接口文档。 |
| 属性 | `string EndpointAddress { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool TryReconnect()` | 继承自基类或接口文档。 |
| 方法 | `PeerSendResult TryBroadcast(TEnvelope envelope, ICollection<PeerSendOutcome> outcomes, bool reliable)` | 继承自基类或接口文档。 |
| 方法 | `PeerSendResult TrySend(TEnvelope envelope, int targetPeerId, bool reliable)` | 继承自基类或接口文档。 |
| 方法 | `void Close()` | 继承自基类或接口文档。 |
| 方法 | `void DisconnectPeer(int peerId, bool force)` | 继承自基类或接口文档。 |
| 方法 | `void DisconnectPeerAfterFlush(int peerId)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void Poll(double deltaSeconds)` | 继承自基类或接口文档。 |
| 方法 | `void Send(TEnvelope envelope, int targetPeerId, bool reliable)` | 继承自基类或接口文档。 |
| 方法 | `void SetMaxClients(int maxClients)` | 在主机模式下调整可接纳的客户端上限。 |
| 事件 | `event EventHandler<PeerConnectedEventArgs>? PeerConnected` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<PeerDisconnectedEventArgs>? PeerDisconnected` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<PeerMessageDecodeFailedEventArgs>? MessageDecodeFailed` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<PeerMessageReceivedEventArgs<TEnvelope>>? MessageReceived` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<PeerPacketSendFailedEventArgs>? PacketSendFailed` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<TransportDisconnectedEventArgs>? Disconnected` | 继承自基类或接口文档。 |

### `InMemoryPeerTransportHub<TEnvelope>` {#type-gframework-networking-transport-inmemorypeertransporthub-1}

`public sealed class InMemoryPeerTransportHub<TEnvelope>`

基于真实 `IPacketCodec<T>` 编解码的进程内环回传输枢纽， 用于在无引擎、无真实套接字的纯 C# 测试中确定性地验证主机与多客机联机流程。

> 线程安全：该测试与模拟枢纽面向单线程确定性测试循环设计，不保证跨线程并发调用的安全性。 所有报文均先经由 `IPacketCodec<T>` 序列化为独立字节数组并写入接收队列， 再在接收方显式调用 `IPeerTransport<T>.Poll(double)` 时解码并派发事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemoryPeerTransportHub(IPacketCodec<TEnvelope> codec)` | 使用指定协议编解码器初始化内存环回传输枢纽。 |
| 属性 | `InMemoryPeerTransport<TEnvelope>? Host { get; }` | 获取当前已绑定的活动主机传输；无主机时为 `null`。 |
| 属性 | `IPacketCodec<TEnvelope> Codec { get; }` | 获取枢纽使用的协议报文编解码器。 |
| 方法 | `InMemoryPeerTransport<TEnvelope> CreateClient(string hostAddress, int port, double connectTimeoutSeconds)` | 创建一个客户端环回传输端，并尝试连接当前活动主机。 返回：新的客户端环回传输实例。 |
| 方法 | `InMemoryPeerTransport<TEnvelope> CreateHost(int maxClients, int port)` | 创建并激活一个新的主机环回传输端（自动关闭旧主机）。 返回：新的主机环回传输实例。 |
| 方法 | `void InjectRawPacket(InMemoryPeerTransport<TEnvelope> target, int senderPeerId, byte[] rawPayload)` | 向指定目标端注入原始字节载荷，用于测试损坏报文与 `IPeerTransport<T>.MessageDecodeFailed` 路径。 |

### `PeerReconnectCoordinator` {#type-gframework-networking-transport-peerreconnectcoordinator}

`public sealed class PeerReconnectCoordinator`

管理已建立会话的手动重连。游戏负责凭证、消息验证、订阅解绑及传输关闭。

> 仅在轮询线程使用。每次订阅应捕获该次尝试编号，避免迟到回调推进新的尝试。不同阶段共用一次超时预算。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerReconnectCoordinator(double timeoutSeconds)` | 为已连接的客户端创建协调器。 |
| 属性 | `bool IsReconnecting { get; }` | 连接、握手或状态恢复正在进行。 |
| 属性 | `long Attempt { get; }` | 每次发起时递增的本地编号，不需要写入网络协议。 |
| 属性 | `PeerReconnectPhase Phase { get; }` | 当前会话的恢复阶段。 |
| 方法 | `bool Advance(double deltaSeconds)` | 以主机循环的真实时间推进超时。到期后由调用者关闭传输并报告错误。 返回：仅发生超时的那次调用返回真。 |
| 方法 | `bool BeginRestore(long attempt)` | 握手内容通过应用校验后开始恢复。 返回：是否允许应用此次恢复数据。 |
| 方法 | `bool CanStart(IPeerConnectionStatus? status)` | 查询手动尝试的可用性，调用方另行检查业务资格。 返回：仅掉线或失败且底层允许时为真。 |
| 方法 | `bool Complete(long attempt)` | 应用已恢复所有状态时重新开放会话。 返回：是否完成当前尝试。 |
| 方法 | `bool Fail(long attempt)` | 拒绝或取消当前尝试，不自动重试。 返回：是否终止了当前尝试。 |
| 方法 | `bool OnConnected(long attempt)` | 接收底层连通通知，仅首次成功转换时发送握手。 返回：是否进入握手阶段。 |
| 方法 | `bool TryStart(Func<bool> connect, IPeerConnectionStatus? status)` | 尝试连接一次，保留同步回调产生的阶段变化。连接异常在标记失败后向上传播。 返回：本次尝试已启动且未被同步取消或拒绝。 |
| 方法 | `void Disconnect()` | 报告当前会话掉线。仅针对当前传输调用；尝试的异步失败请使用带编号的 Fail。 |
| 方法 | `void Stop()` | 永久停止此协调器。新会话应使用新实例。 |

### `PeerReconnectPhase` {#type-gframework-networking-transport-peerreconnectphase}

`public enum PeerReconnectPhase`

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
