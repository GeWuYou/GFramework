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
| Target Frameworks | `net10.0` |
| Namespaces | 5 |
| Documented Types | 30 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-networking) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Networking.Authority`](#ns-gframework-networking-authority) | 6 |
| [`GFramework.Networking.Codec`](#ns-gframework-networking-codec) | 6 |
| [`GFramework.Networking.Reliability`](#ns-gframework-networking-reliability) | 12 |
| [`GFramework.Networking.Replication`](#ns-gframework-networking-replication) | 2 |
| [`GFramework.Networking.Transport`](#ns-gframework-networking-transport) | 4 |

## `GFramework.Networking.Authority` {#ns-gframework-networking-authority}

### `HostSeatAuthority` {#type-gframework-networking-authority-hostseatauthority}

`public sealed class HostSeatAuthority`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HostSeatAuthority(HostSeatAuthorityOptions options)` | — |
| Constructor | `HostSeatAuthority(int maxSeats, int maxSupportedSeats)` | — |
| Property | `bool HasRemotePeer { get; }` | Inherited documentation. |
| Property | `bool MatchStarted { get; }` | Inherited documentation. |
| Property | `int ActiveSeatCount { get; }` | Inherited documentation. |
| Property | `int Generation { get; }` | Inherited documentation. |
| Property | `int MaxSeats { get; }` | Inherited documentation. |
| Property | `int MaxSupportedSeats { get; }` | Inherited documentation. |
| Property | `int? LowestRemotePeerId { get; }` | Inherited documentation. |
| Property | `IReadOnlyCollection<int> RemotePeerIds { get; }` | Inherited documentation. |
| Property | `IReadOnlyDictionary<int, int> ConnectedRemotePeers { get; }` | Inherited documentation. |
| Method | `bool DetachRemotePeer(int peerId, out int detachedSeat, bool voluntaryLeave, bool clearPostMatchConfirmation)` | Inherited documentation. |
| Method | `bool RemoveSeatMetadata(int seat, string key)` | Inherited documentation. |
| Method | `bool RevokeReconnectToken(int seat)` | Inherited documentation. |
| Method | `bool TryAttachRemotePeer(int peerId, out int assignedSeat)` | Inherited documentation. |
| Method | `bool TryAttachRemotePeerToSeat(int peerId, int targetSeat)` | Inherited documentation. |
| Method | `bool TryGetPeerForSeat(int seat, out int peerId)` | Inherited documentation. |
| Method | `bool TryGetSeatForPeer(int peerId, out int seat)` | Inherited documentation. |
| Method | `bool TryGetSeatMetadata(int seat, string key, out string value)` | Inherited documentation. |
| Method | `bool TryReconnectRemotePeer(int newPeerId, string? reconnectToken, bool matchEnded, out int reclaimedSeat, out SeatReconnectRejectReason rejectReason)` | Inherited documentation. |
| Method | `bool TrySetMaxSeats(int maxSeats)` | Inherited documentation. |
| Method | `bool TrySetReconnectToken(int seat, string token)` | Inherited documentation. |
| Method | `HostPostMatchBarrierState GetPostMatchBarrierState()` | Inherited documentation. |
| Method | `HostPostMatchDecision SetPostMatchConfirmation(int senderPeerId, int generation, bool confirmed, bool matchEnded, bool rejectWhenAlreadyCompleted)` | Inherited documentation. |
| Method | `int AdvanceGeneration(bool resetPostMatchConfirmations, bool reissueReconnectTokens)` | Inherited documentation. |
| Method | `int BeginMatch(int? activeSeatCount, bool issueReconnectTokens, IReadOnlyDictionary<int, string>? presetReconnectTokens)` | Inherited documentation. |
| Method | `IReadOnlyDictionary<int, int> CompactLobbySeats()` | Inherited documentation. |
| Method | `IReadOnlyDictionary<string, string> GetSeatMetadataSnapshot(int seat)` | Inherited documentation. |
| Method | `IReadOnlyList<HostSeatRosterEntry> BuildRoster(bool activeSeatsOnly)` | Inherited documentation. |
| Method | `string? GetReconnectToken(int seat)` | Inherited documentation. |
| Method | `void ClearSeatMetadata(int seat)` | Inherited documentation. |
| Method | `void EndMatch(bool clearReconnectTokens)` | Inherited documentation. |
| Method | `void ResetPostMatchConfirmations()` | Inherited documentation. |
| Method | `void SetSeatMetadata(int seat, string key, string value)` | Inherited documentation. |

### `HostSeatAuthorityOptions` {#type-gframework-networking-authority-hostseatauthorityoptions}

`public sealed class HostSeatAuthorityOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HostSeatAuthorityOptions()` | — |
| Property | `Func<int, string>? ReconnectTokenFactory { get; init; }` | — |
| Property | `int MaxSeats { get; init; }` | — |
| Property | `int MaxSupportedSeats { get; init; }` | — |
| Property | `int ReconnectTokenByteLength { get; init; }` | — |
| Field | `const int DefaultReconnectTokenByteLength` | — |
| Field | `const int MaxReconnectTokenByteLength` | — |
| Field | `const int MinReconnectTokenByteLength` | — |

### `PeerSeatRateLimiter` {#type-gframework-networking-authority-peerseatratelimiter}

`public sealed class PeerSeatRateLimiter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerSeatRateLimiter(TimeSpan cooldown)` | — |
| Property | `TimeSpan Cooldown { get; }` | — |
| Method | `bool ResetSeat(int seat)` | — |
| Method | `bool TryConsume(int seat, long nowUtcTicks)` | — |
| Method | `void Reset()` | — |

### `ReconnectGraceWindow` {#type-gframework-networking-authority-reconnectgracewindow}

`public sealed class ReconnectGraceWindow`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ReconnectGraceWindow()` | — |
| Property | `bool IsWaiting { get; }` | — |
| Property | `double RemainingSeconds { get; }` | — |
| Property | `int SecondsRemaining { get; }` | — |
| Property | `int? Seat { get; }` | — |
| Method | `bool Advance(double deltaSeconds)` | — |
| Method | `bool Cancel(int seat)` | — |
| Method | `void Reset()` | — |
| Method | `void Start(int seat, double seconds)` | — |

### `SeatCommandAcceptHandle` {#type-gframework-networking-authority-seatcommandaccepthandle}

`public readonly struct SeatCommandAcceptHandle`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SeatCommandAcceptHandle(int Seat, long Sequence, long AcceptToken)` | — |
| Property | `int Seat { get; init; }` | — |
| Property | `long AcceptToken { get; init; }` | — |
| Property | `long Sequence { get; init; }` | — |

### `SeatCommandSequenceGuard<TVerdict>` {#type-gframework-networking-authority-seatcommandsequenceguard-1}

`public sealed class SeatCommandSequenceGuard<TVerdict>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SeatCommandSequenceGuard()` | — |
| Method | `bool TryRecordVerdict(SeatCommandAcceptHandle acceptHandle, TVerdict verdict)` | — |
| Method | `long GetLastSequence(int seat)` | — |
| Method | `SequenceCheckOutcome TryAccept(int seat, long sequence, out TVerdict? cachedVerdict, out SeatCommandAcceptHandle acceptHandle)` | — |
| Method | `void Reset()` | — |
| Method | `void RestoreSeatState(int seat, long lastSequence)` | — |

## `GFramework.Networking.Codec` {#ns-gframework-networking-codec}

### `BinarySpanReader` {#type-gframework-networking-codec-binaryspanreader}

`public ref struct BinarySpanReader`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `BinarySpanReader(ReadOnlySpan<byte> buffer)` | — |
| Property | `bool IsAtEnd { get; }` | — |
| Property | `int Length { get; }` | — |
| Property | `int Position { get; }` | — |
| Property | `int Remaining { get; }` | — |
| Method | `bool ReadBool()` | — |
| Method | `byte ReadByte()` | — |
| Method | `double ReadDouble()` | — |
| Method | `float ReadFixed16(float min, float max)` | — |
| Method | `float ReadFixed16(float scale)` | — |
| Method | `float ReadSingle()` | — |
| Method | `int ReadInt32()` | — |
| Method | `int ReadZigZag()` | — |
| Method | `long ReadInt64()` | — |
| Method | `long ReadZigZag64()` | — |
| Method | `ReadOnlySpan<byte> ReadBytes(int count)` | — |
| Method | `ReadOnlySpan<byte> ReadLengthPrefixedBytes(int maxLength)` | — |
| Method | `short ReadInt16()` | — |
| Method | `string ReadString(int maxByteLength)` | — |
| Method | `uint ReadUInt32()` | — |
| Method | `uint ReadVarUInt()` | — |
| Method | `ulong ReadUInt64()` | — |
| Method | `ulong ReadVarUInt64()` | — |
| Method | `ushort ReadUInt16()` | — |
| Method | `void Skip(int count)` | — |

### `CompressedPacketCodec<TEnvelope>` {#type-gframework-networking-codec-compressedpacketcodec-1}

`public sealed class CompressedPacketCodec<TEnvelope>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CompressedPacketCodec(IPacketCodec<TEnvelope> innerCodec, int maxWirePayloadBytes, int maxUncompressedBytes, int compressionThresholdBytes, CompressionLevel compressionLevel)` | — |
| Property | `CompressionLevel CompressionLevel { get; }` | — |
| Property | `int CompressionThresholdBytes { get; }` | — |
| Property | `int MaxUncompressedBytes { get; }` | — |
| Property | `int MaxWirePayloadBytes { get; }` | — |
| Method | `bool TryDecode(ReadOnlySpan<byte> payload, out TEnvelope? envelope, out string? error)` | Inherited documentation. |
| Method | `bool TryEncode(TEnvelope envelope, out byte[]? payload, out string? error)` | Inherited documentation. |
| Method | `byte[] Encode(TEnvelope envelope)` | Inherited documentation. |

### `DelegatePacketCodec<TEnvelope>` {#type-gframework-networking-codec-delegatepacketcodec-1}

`public sealed class DelegatePacketCodec<TEnvelope>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DelegatePacketCodec(Func<TEnvelope, byte[]> encoder, PacketDecodeDelegate<TEnvelope> decoder, int maxPayloadBytes)` | — |
| Property | `int MaxPayloadBytes { get; }` | — |
| Method | `bool TryDecode(ReadOnlySpan<byte> payload, out TEnvelope? envelope, out string? error)` | Inherited documentation. |
| Method | `bool TryEncode(TEnvelope envelope, out byte[]? payload, out string? error)` | Inherited documentation. |
| Method | `byte[] Encode(TEnvelope envelope)` | Inherited documentation. |

### `JsonPacketCodec<TEnvelope>` {#type-gframework-networking-codec-jsonpacketcodec-1}

`public sealed class JsonPacketCodec<TEnvelope>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `JsonPacketCodec(JsonTypeInfo<TEnvelope> typeInfo, int maxPayloadBytes, Func<TEnvelope, string?>? validator)` | — |
| Property | `int MaxPayloadBytes { get; }` | — |
| Method | `bool TryDecode(ReadOnlySpan<byte> payload, out TEnvelope? envelope, out string? error)` | Inherited documentation. |
| Method | `bool TryEncode(TEnvelope envelope, out byte[]? payload, out string? error)` | Inherited documentation. |
| Method | `byte[] Encode(TEnvelope envelope)` | Inherited documentation. |

### `PacketDecodeDelegate<TEnvelope>` {#type-gframework-networking-codec-packetdecodedelegate-1}

`public delegate bool PacketDecodeDelegate<TEnvelope>(ReadOnlySpan<byte> payload, out TEnvelope? envelope, out string? error)`

### `PooledBinaryWriter` {#type-gframework-networking-codec-pooledbinarywriter}

`public sealed class PooledBinaryWriter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PooledBinaryWriter(int initialCapacity, int maxCapacity, ArrayPool<byte>? pool)` | — |
| Property | `int WrittenCount { get; }` | — |
| Property | `ReadOnlyMemory<byte> WrittenMemory { get; }` | — |
| Property | `ReadOnlySpan<byte> WrittenSpan { get; }` | — |
| Method | `byte[] ToArray()` | — |
| Method | `void Dispose()` | — |
| Method | `void Reset()` | — |
| Method | `void WriteBool(bool value)` | — |
| Method | `void WriteByte(byte value)` | — |
| Method | `void WriteBytes(ReadOnlySpan<byte> bytes)` | — |
| Method | `void WriteDouble(double value)` | — |
| Method | `void WriteFixed16(float value, float min, float max)` | — |
| Method | `void WriteFixed16(float value, float scale)` | — |
| Method | `void WriteInt16(short value)` | — |
| Method | `void WriteInt32(int value)` | — |
| Method | `void WriteInt64(long value)` | — |
| Method | `void WriteLengthPrefixedBytes(ReadOnlySpan<byte> bytes)` | — |
| Method | `void WriteSingle(float value)` | — |
| Method | `void WriteString(string value)` | — |
| Method | `void WriteUInt16(ushort value)` | — |
| Method | `void WriteUInt32(uint value)` | — |
| Method | `void WriteUInt64(ulong value)` | — |
| Method | `void WriteVarUInt(uint value)` | — |
| Method | `void WriteVarUInt64(ulong value)` | — |
| Method | `void WriteZigZag(int value)` | — |
| Method | `void WriteZigZag64(long value)` | — |
| Field | `const int DefaultInitialCapacity` | — |
| Field | `const int DefaultMaxCapacity` | — |

## `GFramework.Networking.Reliability` {#ns-gframework-networking-reliability}

### `AutoReconnectDecision` {#type-gframework-networking-reliability-autoreconnectdecision}

`public readonly struct AutoReconnectDecision`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AutoReconnectDecision(bool ShouldRetry, int AttemptNumber, TimeSpan Delay, AutoReconnectState State)` | — |
| Property | `AutoReconnectState State { get; init; }` | — |
| Property | `bool ShouldRetry { get; init; }` | — |
| Property | `int AttemptNumber { get; init; }` | — |
| Property | `TimeSpan Delay { get; init; }` | — |

### `AutoReconnectPolicy` {#type-gframework-networking-reliability-autoreconnectpolicy}

`public sealed class AutoReconnectPolicy`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AutoReconnectPolicy(AutoReconnectPolicyOptions? options, Func<double>? jitterProvider, TimeProvider? timeProvider)` | — |
| Property | `AutoReconnectState State { get; }` | — |
| Property | `int AttemptCount { get; }` | — |
| Property | `int RemainingAttempts { get; }` | — |
| Property | `TimeSpan RemainingBackoff { get; }` | — |
| Property | `TimeSpan? CurrentDelay { get; }` | — |
| Method | `AutoReconnectDecision ScheduleNextAttempt(PeerDisconnectReason? reason)` | — |
| Method | `bool Advance(double deltaSeconds)` | — |
| Method | `bool Advance(TimeSpan delta)` | — |
| Method | `bool TryResetCooldownIfStable()` | — |
| Method | `void NotifyConnected()` | — |
| Method | `void Reset()` | — |
| Method | `void Stop()` | — |

### `AutoReconnectPolicyOptions` {#type-gframework-networking-reliability-autoreconnectpolicyoptions}

`public sealed class AutoReconnectPolicyOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AutoReconnectPolicyOptions()` | — |
| Property | `double BackoffMultiplier { get; init; }` | — |
| Property | `double JitterRatio { get; init; }` | — |
| Property | `int MaxAttempts { get; init; }` | — |
| Property | `TimeSpan BaseDelay { get; init; }` | — |
| Property | `TimeSpan MaxDelay { get; init; }` | — |
| Property | `TimeSpan StableConnectionResetDuration { get; init; }` | — |

### `AutoReconnectState` {#type-gframework-networking-reliability-autoreconnectstate}

`public enum AutoReconnectState`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Attempting` | — |
| Field | `Exhausted` | — |
| Field | `Idle` | — |
| Field | `Stopped` | — |
| Field | `WaitingBackoff` | — |

### `BackpressureAction` {#type-gframework-networking-reliability-backpressureaction}

`public enum BackpressureAction`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `DisconnectProtection` | — |
| Field | `DropNonCritical` | — |
| Field | `Normal` | — |
| Field | `Throttle` | — |

### `PeerBackpressureController` {#type-gframework-networking-reliability-peerbackpressurecontroller}

`public sealed class PeerBackpressureController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerBackpressureController(PeerBackpressureOptions? options)` | — |
| Property | `PeerBackpressureState CurrentState { get; }` | — |
| Method | `PeerBackpressureState Update(int inFlightMessages, long pendingSendBytes)` | — |
| Method | `PeerBackpressureState Update(PeerTransportDiagnosticsSnapshot diagnostics)` | — |
| Method | `void Reset()` | — |

### `PeerBackpressureOptions` {#type-gframework-networking-reliability-peerbackpressureoptions}

`public sealed class PeerBackpressureOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerBackpressureOptions()` | — |
| Property | `int DisconnectMessages { get; init; }` | — |
| Property | `int DropNonCriticalMessages { get; init; }` | — |
| Property | `int HighWatermarkMessages { get; init; }` | — |
| Property | `int LowWatermarkMessages { get; init; }` | — |
| Property | `long DisconnectBytes { get; init; }` | — |
| Property | `long DropNonCriticalBytes { get; init; }` | — |
| Property | `long HighWatermarkBytes { get; init; }` | — |
| Property | `long LowWatermarkBytes { get; init; }` | — |

### `PeerBackpressureState` {#type-gframework-networking-reliability-peerbackpressurestate}

`public readonly struct PeerBackpressureState`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerBackpressureState(BackpressureAction Action, int InFlightMessages, long PendingSendBytes)` | — |
| Property | `BackpressureAction Action { get; init; }` | — |
| Property | `bool IsPressured { get; }` | — |
| Property | `bool ShouldDisconnect { get; }` | — |
| Property | `bool ShouldDropNonCritical { get; }` | — |
| Property | `int InFlightMessages { get; init; }` | — |
| Property | `long PendingSendBytes { get; init; }` | — |

### `PeerHeartbeatMonitor` {#type-gframework-networking-reliability-peerheartbeatmonitor}

`public sealed class PeerHeartbeatMonitor`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerHeartbeatMonitor(PeerHeartbeatOptions? options, TimeProvider? timeProvider)` | — |
| Property | `double? JitterMs { get; }` | — |
| Property | `double? LastRttMs { get; }` | — |
| Property | `double? SmoothedRttMs { get; }` | — |
| Property | `long LastAcknowledgedSequence { get; }` | — |
| Property | `long LastSentSequence { get; }` | — |
| Method | `bool RecordHeartbeatReceived(long? acknowledgedSequence)` | — |
| Method | `bool TryConsumeDueHeartbeat(out long sequence)` | — |
| Method | `PeerHeartbeatSnapshot CaptureSnapshot()` | — |
| Method | `PeerHeartbeatStatus Evaluate()` | — |
| Method | `void RecordActivity()` | — |
| Method | `void Reset()` | — |

### `PeerHeartbeatOptions` {#type-gframework-networking-reliability-peerheartbeatoptions}

`public sealed class PeerHeartbeatOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerHeartbeatOptions()` | — |
| Property | `double RttSmoothingFactor { get; init; }` | — |
| Property | `int MaxTrackedPendingPings { get; init; }` | — |
| Property | `TimeSpan Interval { get; init; }` | — |
| Property | `TimeSpan SuspectThreshold { get; init; }` | — |
| Property | `TimeSpan TimeoutThreshold { get; init; }` | — |

### `PeerHeartbeatSnapshot` {#type-gframework-networking-reliability-peerheartbeatsnapshot}

`public readonly struct PeerHeartbeatSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerHeartbeatSnapshot(PeerHeartbeatStatus Status, long LastSentSequence, long LastAcknowledgedSequence, double? LastRttMs, double? SmoothedRttMs, double? JitterMs, TimeSpan TimeSinceLastReceive, DateTimeOffset? LastSentUtc, DateTimeOffset? LastReceivedUtc)` | — |
| Property | `DateTimeOffset? LastReceivedUtc { get; init; }` | — |
| Property | `DateTimeOffset? LastSentUtc { get; init; }` | — |
| Property | `double? JitterMs { get; init; }` | — |
| Property | `double? LastRttMs { get; init; }` | — |
| Property | `double? SmoothedRttMs { get; init; }` | — |
| Property | `long LastAcknowledgedSequence { get; init; }` | — |
| Property | `long LastSentSequence { get; init; }` | — |
| Property | `PeerHeartbeatStatus Status { get; init; }` | — |
| Property | `TimeSpan TimeSinceLastReceive { get; init; }` | — |

### `PeerHeartbeatStatus` {#type-gframework-networking-reliability-peerheartbeatstatus}

`public enum PeerHeartbeatStatus`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Healthy` | — |
| Field | `Suspect` | — |
| Field | `TimedOut` | — |

## `GFramework.Networking.Replication` {#ns-gframework-networking-replication}

### `AuthoritativePeerReplicationTracker` {#type-gframework-networking-replication-authoritativepeerreplicationtracker}

`public sealed class AuthoritativePeerReplicationTracker`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AuthoritativePeerReplicationTracker()` | — |
| Property | `int TrackedPeerCount { get; }` | — |
| Method | `bool RemovePeer(int peerId)` | — |
| Method | `bool RequiresFullSync(int peerId)` | — |
| Method | `bool TryGetState(int peerId, out PeerReplicationState snapshot)` | — |
| Method | `IReadOnlyList<PeerReplicationState> CaptureSnapshots()` | — |
| Method | `void Clear()` | — |
| Method | `void MarkAllFullSyncRequired()` | — |
| Method | `void MarkFullSyncRequired(int peerId)` | — |
| Method | `void RecordAck(int peerId, long acknowledgedTick)` | — |
| Method | `void RecordDelivery(int peerId, long tick, bool isFullSync, bool succeeded, int encodedByteCount)` | — |
| Method | `void TrackPeer(int peerId)` | — |

### `PeerReplicationState` {#type-gframework-networking-replication-peerreplicationstate}

`public readonly struct PeerReplicationState`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerReplicationState(int PeerId, long LastSentTick, long LastAcknowledgedTick, bool RequiresFullSync, int ConsecutiveSendFailures, long TotalBytesSent)` | — |
| Property | `bool RequiresFullSync { get; init; }` | — |
| Property | `int ConsecutiveSendFailures { get; init; }` | — |
| Property | `int PeerId { get; init; }` | — |
| Property | `long LastAcknowledgedTick { get; init; }` | — |
| Property | `long LastSentTick { get; init; }` | — |
| Property | `long TotalBytesSent { get; init; }` | — |

## `GFramework.Networking.Transport` {#ns-gframework-networking-transport}

### `InMemoryPeerTransport<TEnvelope>` {#type-gframework-networking-transport-inmemorypeertransport-1}

`public sealed class InMemoryPeerTransport<TEnvelope>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool CanReconnect { get; }` | Inherited documentation. |
| Property | `bool IsActive { get; }` | Inherited documentation. |
| Property | `bool IsConnected { get; }` | Inherited documentation. |
| Property | `bool IsHost { get; }` | Inherited documentation. |
| Property | `int EndpointPort { get; }` | Inherited documentation. |
| Property | `int? AssignedPeerId { get; }` | — |
| Property | `int? RemotePeerId { get; }` | Inherited documentation. |
| Property | `IReadOnlyCollection<int> ConnectedPeers { get; }` | Inherited documentation. |
| Property | `PeerConnectionState ConnectionState { get; }` | Inherited documentation. |
| Property | `string EndpointAddress { get; }` | Inherited documentation. |
| Method | `bool TryReconnect()` | Inherited documentation. |
| Method | `PeerSendResult TryBroadcast(TEnvelope envelope, ICollection<PeerSendOutcome> outcomes, bool reliable)` | Inherited documentation. |
| Method | `PeerSendResult TrySend(TEnvelope envelope, int targetPeerId, bool reliable)` | Inherited documentation. |
| Method | `void Close()` | Inherited documentation. |
| Method | `void DisconnectPeer(int peerId, bool force)` | Inherited documentation. |
| Method | `void DisconnectPeerAfterFlush(int peerId)` | Inherited documentation. |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void Poll(double deltaSeconds)` | Inherited documentation. |
| Method | `void Send(TEnvelope envelope, int targetPeerId, bool reliable)` | Inherited documentation. |
| Method | `void SetMaxClients(int maxClients)` | — |
| Event | `event EventHandler<PeerConnectedEventArgs>? PeerConnected` | Inherited documentation. |
| Event | `event EventHandler<PeerDisconnectedEventArgs>? PeerDisconnected` | Inherited documentation. |
| Event | `event EventHandler<PeerMessageDecodeFailedEventArgs>? MessageDecodeFailed` | Inherited documentation. |
| Event | `event EventHandler<PeerMessageReceivedEventArgs<TEnvelope>>? MessageReceived` | Inherited documentation. |
| Event | `event EventHandler<PeerPacketSendFailedEventArgs>? PacketSendFailed` | Inherited documentation. |
| Event | `event EventHandler<TransportDisconnectedEventArgs>? Disconnected` | Inherited documentation. |

### `InMemoryPeerTransportHub<TEnvelope>` {#type-gframework-networking-transport-inmemorypeertransporthub-1}

`public sealed class InMemoryPeerTransportHub<TEnvelope>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemoryPeerTransportHub(IPacketCodec<TEnvelope> codec)` | — |
| Property | `InMemoryPeerTransport<TEnvelope>? Host { get; }` | — |
| Property | `IPacketCodec<TEnvelope> Codec { get; }` | — |
| Method | `InMemoryPeerTransport<TEnvelope> CreateClient(string hostAddress, int port, double connectTimeoutSeconds)` | — |
| Method | `InMemoryPeerTransport<TEnvelope> CreateHost(int maxClients, int port)` | — |
| Method | `void InjectRawPacket(InMemoryPeerTransport<TEnvelope> target, int senderPeerId, byte[] rawPayload)` | — |

### `PeerReconnectCoordinator` {#type-gframework-networking-transport-peerreconnectcoordinator}

`public sealed class PeerReconnectCoordinator`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerReconnectCoordinator(double timeoutSeconds)` | — |
| Property | `bool IsReconnecting { get; }` | — |
| Property | `long Attempt { get; }` | — |
| Property | `PeerReconnectPhase Phase { get; }` | — |
| Method | `bool Advance(double deltaSeconds)` | — |
| Method | `bool BeginRestore(long attempt)` | — |
| Method | `bool CanStart(IPeerConnectionStatus? status)` | — |
| Method | `bool Complete(long attempt)` | — |
| Method | `bool Fail(long attempt)` | — |
| Method | `bool OnConnected(long attempt)` | — |
| Method | `bool TryStart(Func<bool> connect, IPeerConnectionStatus? status)` | — |
| Method | `void Disconnect()` | — |
| Method | `void Stop()` | — |

### `PeerReconnectPhase` {#type-gframework-networking-transport-peerreconnectphase}

`public enum PeerReconnectPhase`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AwaitingHandshake` | — |
| Field | `Connected` | — |
| Field | `Connecting` | — |
| Field | `Disconnected` | — |
| Field | `Failed` | — |
| Field | `Restoring` | — |
| Field | `Stopped` | — |
