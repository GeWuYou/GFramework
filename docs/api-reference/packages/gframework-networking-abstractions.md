---
title: "GFramework.Networking.Abstractions API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Networking.Abstractions."
packages:
  - "GeWuYou.GFramework.Networking.Abstractions"
doc_type: "reference"
generated: true
---

# GFramework.Networking.Abstractions {#overview}

Engine-independent peer transport, packet codec, and host seat authority contracts for GFramework.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Networking.Abstractions` |
| Assembly | `GFramework.Networking.Abstractions` |
| Target Frameworks | `net10.0` |
| Namespaces | 2 |
| Documented Types | 25 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-networking-abstractions) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Networking.Abstractions.Authority`](#ns-gframework-networking-abstractions-authority) | 7 |
| [`GFramework.Networking.Abstractions.Transport`](#ns-gframework-networking-abstractions-transport) | 18 |

## `GFramework.Networking.Abstractions.Authority` {#ns-gframework-networking-abstractions-authority}

### `HostPostMatchBarrierState` {#type-gframework-networking-abstractions-authority-hostpostmatchbarrierstate}

`public sealed class HostPostMatchBarrierState`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HostPostMatchBarrierState(int generation, IReadOnlyList<int>? confirmedSeats, int requiredCount, bool allConfirmed)` | — |
| Property | `bool AllConfirmed { get; }` | — |
| Property | `int Generation { get; }` | — |
| Property | `int RequiredCount { get; }` | — |
| Property | `IReadOnlyList<int> ConfirmedSeats { get; }` | — |
| Method | `bool Equals(HostPostMatchBarrierState? other)` | Inherited documentation. |
| Method | `int GetHashCode()` | Inherited documentation. |

### `HostPostMatchDecision` {#type-gframework-networking-abstractions-authority-hostpostmatchdecision}

`public sealed class HostPostMatchDecision`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HostPostMatchDecision(bool Accepted, PostMatchConfirmationRejectReason RejectReason, HostPostMatchBarrierState? State)` | — |
| Property | `bool Accepted { get; init; }` | — |
| Property | `HostPostMatchBarrierState? State { get; init; }` | — |
| Property | `PostMatchConfirmationRejectReason RejectReason { get; init; }` | — |

### `HostSeatRosterEntry` {#type-gframework-networking-abstractions-authority-hostseatrosterentry}

`public sealed class HostSeatRosterEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HostSeatRosterEntry(int Seat, bool IsConnected, bool IsHost, int? PeerId)` | — |
| Property | `bool IsConnected { get; init; }` | — |
| Property | `bool IsHost { get; init; }` | — |
| Property | `int Seat { get; init; }` | — |
| Property | `int? PeerId { get; init; }` | — |

### `IHostSeatAuthority` {#type-gframework-networking-abstractions-authority-ihostseatauthority}

`public interface IHostSeatAuthority`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool HasRemotePeer { get; }` | — |
| Property | `bool MatchStarted { get; }` | — |
| Property | `int ActiveSeatCount { get; }` | — |
| Property | `int Generation { get; }` | — |
| Property | `int MaxSeats { get; }` | — |
| Property | `int MaxSupportedSeats { get; }` | — |
| Property | `int? LowestRemotePeerId { get; }` | — |
| Property | `IReadOnlyCollection<int> RemotePeerIds { get; }` | — |
| Property | `IReadOnlyDictionary<int, int> ConnectedRemotePeers { get; }` | — |
| Method | `bool DetachRemotePeer(int peerId, out int detachedSeat, bool voluntaryLeave, bool clearPostMatchConfirmation)` | — |
| Method | `bool RemoveSeatMetadata(int seat, string key)` | — |
| Method | `bool RevokeReconnectToken(int seat)` | — |
| Method | `bool TryAttachRemotePeer(int peerId, out int assignedSeat)` | — |
| Method | `bool TryAttachRemotePeerToSeat(int peerId, int targetSeat)` | — |
| Method | `bool TryGetPeerForSeat(int seat, out int peerId)` | — |
| Method | `bool TryGetSeatForPeer(int peerId, out int seat)` | — |
| Method | `bool TryGetSeatMetadata(int seat, string key, out string value)` | — |
| Method | `bool TryReconnectRemotePeer(int newPeerId, string? reconnectToken, bool matchEnded, out int reclaimedSeat, out SeatReconnectRejectReason rejectReason)` | — |
| Method | `bool TrySetMaxSeats(int maxSeats)` | — |
| Method | `bool TrySetReconnectToken(int seat, string token)` | — |
| Method | `HostPostMatchBarrierState GetPostMatchBarrierState()` | — |
| Method | `HostPostMatchDecision SetPostMatchConfirmation(int senderPeerId, int generation, bool confirmed, bool matchEnded, bool rejectWhenAlreadyCompleted)` | — |
| Method | `int AdvanceGeneration(bool resetPostMatchConfirmations, bool reissueReconnectTokens)` | — |
| Method | `int BeginMatch(int? activeSeatCount, bool issueReconnectTokens, IReadOnlyDictionary<int, string>? presetReconnectTokens)` | — |
| Method | `IReadOnlyDictionary<int, int> CompactLobbySeats()` | — |
| Method | `IReadOnlyDictionary<string, string> GetSeatMetadataSnapshot(int seat)` | — |
| Method | `IReadOnlyList<HostSeatRosterEntry> BuildRoster(bool activeSeatsOnly)` | — |
| Method | `string? GetReconnectToken(int seat)` | — |
| Method | `void ClearSeatMetadata(int seat)` | — |
| Method | `void EndMatch(bool clearReconnectTokens)` | — |
| Method | `void ResetPostMatchConfirmations()` | — |
| Method | `void SetSeatMetadata(int seat, string key, string value)` | — |

### `PostMatchConfirmationRejectReason` {#type-gframework-networking-abstractions-authority-postmatchconfirmationrejectreason}

`public enum PostMatchConfirmationRejectReason`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AlreadyCompleted` | — |
| Field | `MatchNotEnded` | — |
| Field | `MatchNotStarted` | — |
| Field | `None` | — |
| Field | `StaleGeneration` | — |
| Field | `UnauthorizedPeer` | — |

### `SeatReconnectRejectReason` {#type-gframework-networking-abstractions-authority-seatreconnectrejectreason}

`public enum SeatReconnectRejectReason`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `InvalidPeer` | — |
| Field | `InvalidToken` | — |
| Field | `MatchAlreadyEnded` | — |
| Field | `MatchNotStarted` | — |
| Field | `MissingToken` | — |
| Field | `None` | — |
| Field | `PeerAlreadyBound` | — |
| Field | `SeatAlreadyConnected` | — |

### `SequenceCheckOutcome` {#type-gframework-networking-abstractions-authority-sequencecheckoutcome}

`public enum SequenceCheckOutcome`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Accepted` | — |
| Field | `IdempotentReplay` | — |
| Field | `InvalidSequence` | — |
| Field | `Replayed` | — |

## `GFramework.Networking.Abstractions.Transport` {#ns-gframework-networking-abstractions-transport}

### `IPacketCodec<TEnvelope>` {#type-gframework-networking-abstractions-transport-ipacketcodec-1}

`public interface IPacketCodec<TEnvelope>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryDecode(ReadOnlySpan<byte> payload, out TEnvelope? envelope, out string? error)` | — |
| Method | `bool TryEncode(TEnvelope envelope, out byte[]? payload, out string? error)` | — |
| Method | `byte[] Encode(TEnvelope envelope)` | — |

### `IPeerBroadcastReport<TEnvelope>` {#type-gframework-networking-abstractions-transport-ipeerbroadcastreport-1}

`public interface IPeerBroadcastReport<TEnvelope>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `PeerSendResult TryBroadcast(TEnvelope envelope, ICollection<PeerSendOutcome> outcomes, bool reliable)` | — |

### `IPeerConnectionStatus` {#type-gframework-networking-abstractions-transport-ipeerconnectionstatus}

`public interface IPeerConnectionStatus`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool CanReconnect { get; }` | — |
| Property | `PeerConnectionState ConnectionState { get; }` | — |

### `IPeerTransport<TEnvelope>` {#type-gframework-networking-abstractions-transport-ipeertransport-1}

`public interface IPeerTransport<TEnvelope>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsActive { get; }` | — |
| Property | `bool IsConnected { get; }` | — |
| Property | `bool IsHost { get; }` | — |
| Property | `int EndpointPort { get; }` | — |
| Property | `int? RemotePeerId { get; }` | — |
| Property | `IReadOnlyCollection<int> ConnectedPeers { get; }` | — |
| Property | `string EndpointAddress { get; }` | — |
| Method | `bool TryReconnect()` | — |
| Method | `PeerSendResult TrySend(TEnvelope envelope, int targetPeerId, bool reliable)` | — |
| Method | `void Close()` | — |
| Method | `void DisconnectPeer(int peerId, bool force)` | — |
| Method | `void DisconnectPeerAfterFlush(int peerId)` | — |
| Method | `void Poll(double deltaSeconds)` | — |
| Method | `void Send(TEnvelope envelope, int targetPeerId, bool reliable)` | — |
| Event | `event EventHandler<PeerConnectedEventArgs>? PeerConnected` | — |
| Event | `event EventHandler<PeerDisconnectedEventArgs>? PeerDisconnected` | — |
| Event | `event EventHandler<PeerMessageDecodeFailedEventArgs>? MessageDecodeFailed` | — |
| Event | `event EventHandler<PeerMessageReceivedEventArgs<TEnvelope>>? MessageReceived` | — |
| Event | `event EventHandler<PeerPacketSendFailedEventArgs>? PacketSendFailed` | — |
| Event | `event EventHandler<TransportDisconnectedEventArgs>? Disconnected` | — |

### `IPeerTransportDiagnostics` {#type-gframework-networking-abstractions-transport-ipeertransportdiagnostics}

`public interface IPeerTransportDiagnostics`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryCapturePeerDiagnostics(int peerId, out PeerTransportDiagnosticsSnapshot snapshot)` | — |
| Method | `PeerTransportDiagnosticsSnapshot CaptureTransportDiagnostics()` | — |

### `NetworkingConstants` {#type-gframework-networking-abstractions-transport-networkingconstants}

`public static class NetworkingConstants`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `const int BroadcastPeerId` | — |
| Field | `const int DefaultMaxPayloadBytes` | — |
| Field | `const int DefaultReliableUpgradeThresholdBytes` | — |
| Field | `const int HostPeerId` | — |
| Field | `const int HostSeat` | — |

### `PeerConnectedEventArgs` {#type-gframework-networking-abstractions-transport-peerconnectedeventargs}

`public sealed class PeerConnectedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerConnectedEventArgs(int peerId)` | — |
| Property | `int PeerId { get; }` | — |

### `PeerConnectionState` {#type-gframework-networking-abstractions-transport-peerconnectionstate}

`public enum PeerConnectionState`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Connected` | — |
| Field | `Connecting` | — |
| Field | `Disconnected` | — |
| Field | `Disposed` | — |
| Field | `Idle` | — |
| Field | `Listening` | — |

### `PeerDisconnectedEventArgs` {#type-gframework-networking-abstractions-transport-peerdisconnectedeventargs}

`public sealed class PeerDisconnectedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerDisconnectedEventArgs(int peerId, PeerDisconnectReason reason, LocalizedMessage? detail)` | — |
| Constructor | `PeerDisconnectedEventArgs(int peerId, PeerDisconnectReason reason, LocalizedMessage? detail, int? transportErrorCode, string? diagnosticReason)` | — |
| Property | `int PeerId { get; }` | — |
| Property | `int? TransportErrorCode { get; }` | — |
| Property | `LocalizedMessage Detail { get; }` | — |
| Property | `PeerDisconnectReason Reason { get; }` | — |
| Property | `string? DiagnosticReason { get; }` | — |

### `PeerDisconnectReason` {#type-gframework-networking-abstractions-transport-peerdisconnectreason}

`public enum PeerDisconnectReason`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AcceptFailed` | — |
| Field | `ClosedLocally` | — |
| Field | `ConnectFailed` | — |
| Field | `ConnectTimeout` | — |
| Field | `HostDisconnected` | — |
| Field | `InboundQueueOverflow` | — |
| Field | `PeerDisconnected` | — |
| Field | `RoomFull` | — |
| Field | `SupersededByReconnect` | — |
| Field | `Unknown` | — |

### `PeerDisconnectReasonExtensions` {#type-gframework-networking-abstractions-transport-peerdisconnectreasonextensions}

`public static class PeerDisconnectReasonExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool IsRecoverable(PeerDisconnectReason reason)` | — |

### `PeerMessageDecodeFailedEventArgs` {#type-gframework-networking-abstractions-transport-peermessagedecodefailedeventargs}

`public sealed class PeerMessageDecodeFailedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerMessageDecodeFailedEventArgs(int senderPeerId, string? errorCode, int payloadLength)` | — |
| Property | `int PayloadLength { get; }` | — |
| Property | `int SenderPeerId { get; }` | — |
| Property | `string ErrorCode { get; }` | — |

### `PeerMessageReceivedEventArgs<TEnvelope>` {#type-gframework-networking-abstractions-transport-peermessagereceivedeventargs-1}

`public sealed class PeerMessageReceivedEventArgs<TEnvelope>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerMessageReceivedEventArgs(int senderPeerId, TEnvelope envelope)` | — |
| Constructor | `PeerMessageReceivedEventArgs(int senderPeerId, TEnvelope envelope, int payloadLength)` | — |
| Property | `int PayloadLength { get; }` | — |
| Property | `int SenderPeerId { get; }` | — |
| Property | `TEnvelope Envelope { get; }` | — |

### `PeerPacketSendFailedEventArgs` {#type-gframework-networking-abstractions-transport-peerpacketsendfailedeventargs}

`public sealed class PeerPacketSendFailedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerPacketSendFailedEventArgs(int targetPeerId, int payloadLength, bool reliable, string? errorCode)` | — |
| Property | `bool Reliable { get; }` | — |
| Property | `int PayloadLength { get; }` | — |
| Property | `int TargetPeerId { get; }` | — |
| Property | `string ErrorCode { get; }` | — |

### `PeerSendOutcome` {#type-gframework-networking-abstractions-transport-peersendoutcome}

`public readonly struct PeerSendOutcome`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerSendOutcome(int PeerId, bool Succeeded, string? Error)` | — |
| Property | `bool Succeeded { get; init; }` | — |
| Property | `int PeerId { get; init; }` | — |
| Property | `string? Error { get; init; }` | — |

### `PeerSendResult` {#type-gframework-networking-abstractions-transport-peersendresult}

`public readonly struct PeerSendResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerSendResult(bool Succeeded, int EncodedByteCount, int SentPeerCount, int FailedPeerCount, string? Error)` | — |
| Property | `bool Succeeded { get; init; }` | — |
| Property | `int EncodedByteCount { get; init; }` | — |
| Property | `int FailedPeerCount { get; init; }` | — |
| Property | `int SentPeerCount { get; init; }` | — |
| Property | `string? Error { get; init; }` | — |
| Method | `PeerSendResult EncodeFailed(string? error)` | — |
| Method | `PeerSendResult NotSent(string? error)` | — |

### `PeerTransportDiagnosticsSnapshot` {#type-gframework-networking-abstractions-transport-peertransportdiagnosticssnapshot}

`public readonly struct PeerTransportDiagnosticsSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PeerTransportDiagnosticsSnapshot(int PeerId, PeerConnectionState ConnectionState, double? RoundTripTimeMs, double? JitterMs, double? PacketLossRatio, int SendQueueDepth, long PendingSendBytes, double OutBytesPerSecond, double InBytesPerSecond, DateTimeOffset? LastHeartbeatUtc, DateTimeOffset? LastPacketReceivedUtc)` | — |
| Property | `DateTimeOffset? LastHeartbeatUtc { get; init; }` | — |
| Property | `DateTimeOffset? LastPacketReceivedUtc { get; init; }` | — |
| Property | `double InBytesPerSecond { get; init; }` | — |
| Property | `double OutBytesPerSecond { get; init; }` | — |
| Property | `double? JitterMs { get; init; }` | — |
| Property | `double? PacketLossRatio { get; init; }` | — |
| Property | `double? RoundTripTimeMs { get; init; }` | — |
| Property | `int PeerId { get; init; }` | — |
| Property | `int SendQueueDepth { get; init; }` | — |
| Property | `long PendingSendBytes { get; init; }` | — |
| Property | `PeerConnectionState ConnectionState { get; init; }` | — |

### `TransportDisconnectedEventArgs` {#type-gframework-networking-abstractions-transport-transportdisconnectedeventargs}

`public sealed class TransportDisconnectedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TransportDisconnectedEventArgs(PeerDisconnectReason reason, LocalizedMessage? detail, int? peerId)` | — |
| Constructor | `TransportDisconnectedEventArgs(PeerDisconnectReason reason, LocalizedMessage? detail, int? peerId, int? transportErrorCode, string? diagnosticReason)` | — |
| Property | `int? PeerId { get; }` | — |
| Property | `int? TransportErrorCode { get; }` | — |
| Property | `LocalizedMessage Detail { get; }` | — |
| Property | `PeerDisconnectReason Reason { get; }` | — |
| Property | `string? DiagnosticReason { get; }` | — |
