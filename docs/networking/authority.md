---
title: "Host seat authority, codecs, and state sync"
description: "Build a resilient host-authoritative multiplayer core with HostSeatAuthority, PeerSeatRateLimiter, SeatCommandSequenceGuard, reconnect coordinators, zero-reflection codecs, and replication tracking."
packages: ["GeWuYou.GFramework.Networking.Abstractions", "GeWuYou.GFramework.Networking"]
host: "any-dotnet"
key_apis: ["HostSeatAuthority", "HostSeatAuthorityOptions", "PeerSeatRateLimiter", "SeatCommandSequenceGuard<TVerdict>", "ReconnectGraceWindow", "PeerReconnectCoordinator", "PeerHeartbeatMonitor", "AutoReconnectPolicy", "PeerBackpressureController", "IPeerTransportDiagnostics", "JsonPacketCodec<TEnvelope>", "DelegatePacketCodec<TEnvelope>", "CompressedPacketCodec<TEnvelope>", "AuthoritativePeerReplicationTracker", "IPeerBroadcastReport<TEnvelope>"]
difficulty: "advanced"
---

# Host seat authority, codecs, and state sync {#overview}

The hardest multiplayer bugs rarely happen during "connect two clients on localhost." They show up in real player networks: a modified client spoofs another player's seat ID; a player drops off Wi-Fi for three seconds and comes back to find a stranger sitting in their slot; a retried skill packet fires twice and double-spends mana; or one player spams map pings hard enough to stall the host loop.

`GeWuYou.GFramework.Networking` is a pure .NET, engine-independent package that packages these defenses into composable building blocks. You can keep them inside your domain assembly, test every edge case deterministically in NUnit, and plug them into any `IPeerTransport<TEnvelope>`.

## When to use (and when not to) {#when-to-use}

- **Good fit**:
  - Host-authoritative multiplayer games that need seat authentication, replay protection, mid-match reconnects, and synchronized post-match confirmations;
  - Protocols requiring zero-reflection, NativeAOT-compatible serialization with transparent compression and size guards for large snapshots;
  - Hosts that track full-vs-delta sync state per connected peer and inspect per-peer broadcast outcomes.
- **Not the right fit**:
  - Local couch co-op / split-screen with no remote transport peers or packet loss;
  - Games delegating all room membership, command validation, and state authority to an external managed backend or lockstep relay service.

## Host seat authority and match lifecycle {#seat-authority}

`HostSeatAuthority` maintains a thread-safe mapping between trusted transport `peerId` values and 1-based authoritative seats:

- Seat `1` (`NetworkingConstants.HostSeat`) is permanently reserved for the host (`NetworkingConstants.HostPeerId == 1`);
- Remote clients claim seats `2..MaxSeats` through `TryAttachRemotePeer` or `TryAttachRemotePeerToSeat`;
- Attach lightweight metadata (such as player names or team IDs) with `SetSeatMetadata` / `TryGetSeatMetadata`, and call `CompactLobbySeats()` before match start to close gaps while automatically migrating seat metadata;
- Calling `BeginMatch()` increments the monotonic `Generation` counter and issues cryptographic reconnect tokens for online remote seats via `RandomNumberGenerator` (default 16 random bytes rendered as 32 hex chars; tune `HostSeatAuthorityOptions.ReconnectTokenByteLength` between `6..64` bytes or supply a custom `ReconnectTokenFactory`).

::: warning Never trust `PlayerId` or `Seat` fields inside a packet
Before executing any remote command, pass the transport's `e.SenderPeerId` into `authority.TryGetSeatForPeer(e.SenderPeerId, out var seat)`. Reject any packet whose sender is not bound to an active seat.
:::

When a remote peer drops mid-match:

- Calling `DetachRemotePeer(peerId, out var seat, voluntaryLeave: false)` unbinds the old `peerId` while **retaining the seat's reconnect token**. Until the token is revoked or `EndMatch()` runs, `TryAttachRemotePeer` will not hand that seat to a new player.
- When the player reconnects under a fresh `newPeerId`, call `TryReconnectRemotePeer(newPeerId, token, matchEnded: false, out var reclaimedSeat, out var rejectReason)`. Tokens are scanned in constant time with `CryptographicOperations.FixedTimeEquals`; rejections return an explicit `SeatReconnectRejectReason` (`MissingToken`, `InvalidToken`, `SeatAlreadyConnected`, `MatchAlreadyEnded`, etc.).
- When a grace window expires or the host kicks an offline seat, call `RevokeReconnectToken(seat)` to free the slot (or pass `voluntaryLeave: true` to `DetachRemotePeer` to clear token and metadata immediately).
- After a match concludes, coordinate "play again" or "return to lobby" barriers via `SetPostMatchConfirmation(senderPeerId, generation, confirmed, matchEnded)`, using `generation` (and `AdvanceGeneration()` for rematches) so stale packets from a previous round cannot trigger the next one.

```csharp
using System;
using GFramework.Networking.Abstractions.Authority;
using GFramework.Networking.Authority;

public sealed class HostRoomController
{
    private readonly HostSeatAuthority _authority = new(new HostSeatAuthorityOptions
    {
        MaxSeats = 4,
        MaxSupportedSeats = 4,
        ReconnectTokenByteLength = 16
    });

    public int StartMatch()
    {
        // Close any lobby seat gaps before starting the match
        _authority.CompactLobbySeats();
        return _authority.BeginMatch(issueReconnectTokens: true);
    }

    public bool OnRemoteJoinedLobby(int peerId, string nickname, out int seat)
    {
        if (!_authority.TryAttachRemotePeer(peerId, out seat))
        {
            return false;
        }

        _authority.SetSeatMetadata(seat, "name", nickname);
        return true;
    }

    public bool OnRemoteDisconnected(int peerId, bool voluntaryLeave, out int seat)
    {
        return _authority.DetachRemotePeer(
            peerId,
            out seat,
            voluntaryLeave: voluntaryLeave,
            clearPostMatchConfirmation: true);
    }

    public bool OnReconnectHandshake(
        int newPeerId,
        string? token,
        bool matchEnded,
        out int reclaimedSeat,
        out SeatReconnectRejectReason rejectReason)
    {
        return _authority.TryReconnectRemotePeer(
            newPeerId,
            token,
            matchEnded,
            out reclaimedSeat,
            out rejectReason);
    }

    public void OnGraceExpired(int offlineSeat)
    {
        // Revoke the token once the grace window expires so the seat can be freed or handed to AI
        _authority.RevokeReconnectToken(offlineSeat);
    }

    public HostPostMatchDecision OnPostMatchReady(int senderPeerId, int generation, bool confirmed)
    {
        return _authority.SetPostMatchConfirmation(
            senderPeerId,
            generation,
            confirmed,
            matchEnded: true);
    }
}
```

## Rate limiting and replay protection {#rate-limiting-and-replay}

Once a packet passes seat lookup, protect your host command entry points against spam and duplicate delivery:

1. **Per-seat cooldowns (`PeerSeatRateLimiter`)**: Construct with a `TimeSpan cooldown` and call `TryConsume(seat, nowUtcTicks)`. If the system clock ever rolls backward (`nowUtcTicks < lastTicks`), the limiter refreshes the baseline and allows the request so a seat is never stuck permanently locked.
2. **Monotonic sequence guard with idempotent verdicts (`SeatCommandSequenceGuard<TVerdict>`)**: Have each client attach a strictly increasing `long sequence` (`> 0` and `< long.MaxValue`) to side-effecting gameplay commands (casting spells, purchasing items, opening chests). Call `TryAccept(seat, sequence, out var cachedVerdict, out var acceptHandle)`:
   - `SequenceCheckOutcome.Accepted`: execute the domain action and commit its result with `TryRecordVerdict(acceptHandle, verdict)`;
   - `SequenceCheckOutcome.IdempotentReplay`: the client retried the last sequence after missing your response—return `cachedVerdict` directly without re-running side effects;
   - `SequenceCheckOutcome.Replayed` or `InvalidSequence`: drop the packet.

`SeatCommandAcceptHandle` carries a unique monotonic token: if `Reset()` or `RestoreSeatState(seat, lastSequence)` runs before an older flow finishes, a late `TryRecordVerdict` safely returns `false` without corrupting newer state.

```csharp
using System;
using GFramework.Networking.Abstractions.Authority;
using GFramework.Networking.Authority;

public sealed class HostCommandGate
{
    private readonly HostSeatAuthority _authority;
    private readonly PeerSeatRateLimiter _pingLimiter = new(TimeSpan.FromMilliseconds(400));
    private readonly SeatCommandSequenceGuard<ActionVerdict> _sequenceGuard = new();

    public HostCommandGate(HostSeatAuthority authority) => _authority = authority;

    public bool TryAllowPing(int senderPeerId, long nowUtcTicks)
    {
        return _authority.TryGetSeatForPeer(senderPeerId, out var seat)
               && _pingLimiter.TryConsume(seat, nowUtcTicks);
    }

    public ActionVerdict HandlePlayerAction(
        int senderPeerId,
        long sequence,
        Func<int, ActionVerdict> executeDomainAction)
    {
        if (!_authority.TryGetSeatForPeer(senderPeerId, out var seat))
        {
            return new ActionVerdict(Accepted: false, "unauthorized_peer");
        }

        var outcome = _sequenceGuard.TryAccept(
            seat,
            sequence,
            out var cachedVerdict,
            out var handle);

        switch (outcome)
        {
            case SequenceCheckOutcome.IdempotentReplay when cachedVerdict is not null:
                return cachedVerdict;

            case SequenceCheckOutcome.Accepted:
                var verdict = executeDomainAction(seat);
                _sequenceGuard.TryRecordVerdict(handle, verdict);
                return verdict;

            default:
                return new ActionVerdict(Accepted: false, "invalid_or_replayed_sequence");
        }
    }
}

public sealed record ActionVerdict(bool Accepted, string Code);
```

## Reconnect grace windows and client coordination {#reconnection}

Reconnection bugs are almost always race conditions: a player clicks "Retry" while a stale timeout or socket callback from the previous attempt is still in flight, knocking the new session into an invalid phase. GFramework provides focused, poll-driven coordinators for both sides:

```mermaid
stateDiagram-v2
    [*] --> Connected: Session joined
    Connected --> Disconnected: Disconnect()
    Disconnected --> Connecting: TryStart(connect, status)
    Failed --> Connecting: TryStart(connect, status)
    Connecting --> AwaitingHandshake: OnConnected(attempt)
    AwaitingHandshake --> Restoring: BeginRestore(attempt)
    Restoring --> Connected: Complete(attempt)
    Connecting --> Failed: Fail(attempt) / Advance timeout
    AwaitingHandshake --> Failed: Fail(attempt) / Advance timeout
    Restoring --> Failed: Fail(attempt) / Advance timeout
    Connected --> Stopped: Stop()
    Disconnected --> Stopped: Stop()
    Failed --> Stopped: Stop()
    Stopped --> [*]
```

- **Host-side `ReconnectGraceWindow`**: Hold one window per disconnected seat. Call `Start(seat, seconds)` on disconnect, `Cancel(seat)` once the host validates a reconnect token, and `Advance(deltaSeconds)` on the host polling loop. `Advance` returns `true` exactly once on expiration so your game can call `RevokeReconnectToken(seat)`, hand off to AI, or end the match. `SecondsRemaining` exposes a ceiling integer ready for countdown UI.
- **Client-side `PeerReconnectCoordinator`**: Tracks a single shared timeout budget (default `15` seconds) across connect → handshake → snapshot restore, assigning a monotonically increasing local `Attempt` ID on every `TryStart`. **It never subscribes to transport events, sends packets, or auto-retries**—your session layer stays fully in control.

```csharp
using System;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Authority;
using GFramework.Networking.Transport;

public sealed class ReconnectFlowSample
{
    private readonly ReconnectGraceWindow _hostGrace = new();
    private readonly PeerReconnectCoordinator _clientReconnect = new(timeoutSeconds: 15);

    public void TickHostGrace(double deltaSeconds, HostSeatAuthority authority)
    {
        if (_hostGrace.IsWaiting && _hostGrace.Seat is { } seat && _hostGrace.Advance(deltaSeconds))
        {
            authority.RevokeReconnectToken(seat);
        }
    }

    public bool TryClientReconnect<TEnvelope>(
        IPeerTransport<TEnvelope> transport,
        Action<long> subscribeForAttempt)
    {
        // Capture session.Attempt inside the TryStart delegate before subscribing and dialing
        return _clientReconnect.TryStart(() =>
        {
            var attempt = _clientReconnect.Attempt;
            subscribeForAttempt(attempt);
            return transport.TryReconnect();
        }, transport as IPeerConnectionStatus);
    }

    public void OnTransportConnected(long capturedAttempt, Action sendReconnectHandshake)
    {
        if (_clientReconnect.OnConnected(capturedAttempt))
        {
            sendReconnectHandshake();
        }
    }

    public void OnHostSnapshotAccepted(long capturedAttempt, Action applySnapshot)
    {
        if (_clientReconnect.BeginRestore(capturedAttempt))
        {
            applySnapshot();
            _clientReconnect.Complete(capturedAttempt);
        }
    }

    public void TickClientReconnect<TEnvelope>(double deltaSeconds, IPeerTransport<TEnvelope> transport)
    {
        if (_clientReconnect.Advance(deltaSeconds))
        {
            transport.Close();
        }
    }
}
```

::: tip Understanding `IPeerConnectionStatus.CanReconnect`
ENet, in-memory loopback, and Steam transports all implement `IPeerConnectionStatus`. `CanReconnect` only checks transport eligibility (an inactive client with a saved endpoint); your game must still verify reconnect tokens, room state, and seat eligibility. When leaving a session permanently, call `_clientReconnect.Stop()` and `Dispose()` the transport.
:::

## Zero-reflection packet codecs and compression {#codecs}

Every transport encodes and decodes packets through `IPacketCodec<TEnvelope>`. Choose or stack the three built-in codecs based on your bandwidth and latency budget:

| Codec | Wire format | Best for | Built-in safety guards |
| --- | --- | --- | --- |
| `JsonPacketCodec<TEnvelope>` | UTF-8 JSON (source-generated `JsonTypeInfo<TEnvelope>`) | Turn-based, co-op, lobby, and readable debug protocols | Zero reflection, `maxPayloadBytes` cap, optional `validator` callback |
| `DelegatePacketCodec<TEnvelope>` | Custom compact binary | High-frequency input frames, bit-packed snapshots, custom wire formats | Non-empty check, `maxPayloadBytes` cap |
| `CompressedPacketCodec<TEnvelope>` | 1-byte frame header (`0x00` raw / `0x01` Brotli) + payload | Full reconnect snapshots, large maps or inventories | Small-packet passthrough (default `< 512` bytes), decompression-bomb cap (`maxUncompressedBytes`) |

```csharp
using System;
using System.Buffers.Binary;
using System.IO.Compression;
using System.Text.Json.Serialization;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;

public static class CodecFactory
{
    public static IPacketCodec<GamePacket> CreateCompressedJsonCodec()
    {
        // Align inner codec limit with CompressedPacketCodec.MaxUncompressedBytes,
        // while maxWirePayloadBytes enforces the actual on-the-wire ceiling.
        var inner = new JsonPacketCodec<GamePacket>(
            GamePacketJsonContext.Default.GamePacket,
            maxPayloadBytes: 4 * 1024 * 1024,
            validator: packet => packet.ProtocolVersion == 1 ? null : "unsupported_protocol");

        return new CompressedPacketCodec<GamePacket>(
            inner,
            maxWirePayloadBytes: 256 * 1024,
            maxUncompressedBytes: 4 * 1024 * 1024,
            compressionThresholdBytes: 512,
            compressionLevel: CompressionLevel.Fastest);
    }

    public static IPacketCodec<InputFrame> CreateBinaryInputCodec()
    {
        return new DelegatePacketCodec<InputFrame>(
            encoder: frame =>
            {
                var buffer = new byte[12];
                BinaryPrimitives.WriteInt64LittleEndian(buffer.AsSpan(0, 8), frame.Tick);
                BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(8, 4), frame.Buttons);
                return buffer;
            },
            decoder: (ReadOnlySpan<byte> payload, out InputFrame? frame, out string? error) =>
            {
                if (payload.Length != 12)
                {
                    frame = null;
                    error = "invalid_input_frame_length";
                    return false;
                }

                var tick = BinaryPrimitives.ReadInt64LittleEndian(payload[..8]);
                var buttons = BinaryPrimitives.ReadInt32LittleEndian(payload[8..12]);
                frame = new InputFrame(tick, buttons);
                error = null;
                return true;
            },
            maxPayloadBytes: 64);
    }
}

public sealed record GamePacket(int ProtocolVersion, string Kind, string Payload);

public sealed record InputFrame(long Tick, int Buttons);

[JsonSerializable(typeof(GamePacket))]
internal partial class GamePacketJsonContext : JsonSerializerContext;
```

## Authoritative replication and per-peer broadcasts {#replication}

When a host serves three remote clients simultaneously, their sync states quickly diverge: peer A just reconnected and needs a full baseline snapshot, peers B and C only need a delta frame, and if peer B's delta submission fails at the transport layer, peer B must automatically fall back to a full snapshot on the next tick.

`AuthoritativePeerReplicationTracker` (in `GFramework.Networking.Replication`) pairs cleanly with the optional `IPeerBroadcastReport<TEnvelope>` transport capability to automate that loop:

- Call `TrackPeer(peerId)` when a peer connects (marks `RequiresFullSync == true` by default), and `MarkAllFullSyncRequired()` on level transitions, save loads, or match restarts;
- Call `RecordDelivery(peerId, tick, isFullSync, succeeded, encodedByteCount)` after each send: when `succeeded` is `false`, the tracker increments `ConsecutiveSendFailures` and flips `RequiresFullSync = true` automatically;
- Call `RecordAck(peerId, acknowledgedTick)` when a client acknowledges a tick, and inspect `TryGetState` / `CaptureSnapshots()` (`PeerReplicationState`) for HUD diagnostics or desync eviction;
- When broadcasting a shared delta frame, call `IPeerBroadcastReport<TEnvelope>.TryBroadcast(envelope, outcomes, reliable)` with a reusable `List<PeerSendOutcome>` so the host encodes once and still records per-peer submission outcomes.

```csharp
using System.Collections.Generic;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Replication;

public sealed class HostReplicationLoop<TEnvelope>
{
    private readonly AuthoritativePeerReplicationTracker _tracker = new();
    private readonly List<PeerSendOutcome> _broadcastOutcomes = [];

    public void OnPeerConnected(int peerId) => _tracker.TrackPeer(peerId);

    public void OnPeerDisconnected(int peerId) => _tracker.RemovePeer(peerId);

    public void SyncTick(
        IPeerTransport<TEnvelope> hostTransport,
        long tick,
        TEnvelope fullSnapshot,
        TEnvelope deltaFrame)
    {
        // 1. Send full baseline snapshots to peers that require a fresh sync
        foreach (var state in _tracker.CaptureSnapshots())
        {
            if (!state.RequiresFullSync)
            {
                continue;
            }

            var result = hostTransport.TrySend(fullSnapshot, state.PeerId, reliable: true);
            _tracker.RecordDelivery(
                state.PeerId,
                tick,
                isFullSync: true,
                result.Succeeded,
                result.EncodedByteCount);
        }

        // 2. Encode delta frames once and record per-peer submission results
        if (hostTransport is IPeerBroadcastReport<TEnvelope> reporter)
        {
            var summary = reporter.TryBroadcast(deltaFrame, _broadcastOutcomes, reliable: false);
            foreach (var outcome in _broadcastOutcomes)
            {
                _tracker.RecordDelivery(
                    outcome.PeerId,
                    tick,
                    isFullSync: false,
                    outcome.Succeeded,
                    summary.EncodedByteCount);
            }
        }
    }
}
```

::: info Use a separate outcomes list for nested broadcasts
`TryBroadcast` clears the provided `outcomes` list on every call. If a `PacketSendFailed` handler starts another broadcast, pass a separate `List<PeerSendOutcome>` for the nested call. Remember that a successful submission only means the local transport accepted the packet; use application-level acknowledgments (`RecordAck`) to confirm remote receipt.
:::

## Reliability primitives: heartbeat, auto-reconnect, and backpressure {#reliability-primitives}

`GFramework.Networking.Reliability` adds three deterministic, clock-injectable building blocks that pair with `IPeerTransportDiagnostics` (`PeerTransportDiagnosticsSnapshot`) without pulling in engine or socket dependencies:

- **`PeerHeartbeatMonitor`**: Schedules periodic heartbeat pings (`TryConsumeDueHeartbeat`), tracks EWMA RTT and RFC 3550 jitter on `RecordHeartbeatReceived(sequence)`, and classifies peer silence into `Healthy`, `Suspect`, and `TimedOut` while guarding against wall-clock rollbacks and `TimeSpan` overflow.
- **`AutoReconnectPolicy`**: Drives exponential backoff (`BaseDelay`, `MaxDelay`, `BackoffMultiplier`), deterministic injectable jitter, maximum retry budgets, immediate termination on non-recoverable `PeerDisconnectReason` values, and stable-connection cooldown resets (`NotifyConnected` / `TryResetCooldownIfStable`).
- **`PeerBackpressureController`**: Evaluates dual-dimension hysteresis watermarks (in-flight message count and pending send bytes) to emit `Normal`, `Throttle`, `DropNonCritical`, or `DisconnectProtection` guidance—directly accepting `PeerTransportDiagnosticsSnapshot` from any `IPeerTransportDiagnostics` transport.

```csharp
using System;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Reliability;

public sealed class PeerHealthController
{
    private readonly PeerHeartbeatMonitor _heartbeat = new(new PeerHeartbeatOptions
    {
        Interval = TimeSpan.FromSeconds(2),
        SuspectThreshold = TimeSpan.FromSeconds(5),
        TimeoutThreshold = TimeSpan.FromSeconds(10),
    });

    private readonly AutoReconnectPolicy _reconnect = new(new AutoReconnectPolicyOptions
    {
        BaseDelay = TimeSpan.FromSeconds(1),
        MaxDelay = TimeSpan.FromSeconds(16),
        MaxAttempts = 5,
    });

    private readonly PeerBackpressureController _backpressure = new();

    public BackpressureAction SamplePeer(IPeerTransportDiagnostics diagnostics, int peerId)
    {
        if (diagnostics.TryCapturePeerDiagnostics(peerId, out var snapshot))
        {
            return _backpressure.Update(snapshot).Action;
        }

        return BackpressureAction.Normal;
    }

    public AutoReconnectDecision OnDisconnected(PeerDisconnectReason reason)
        => _reconnect.ScheduleNextAttempt(reason);

    public PeerHeartbeatStatus PollHeartbeat(Action<long> sendPing)
    {
        if (_heartbeat.TryConsumeDueHeartbeat(out var sequence))
        {
            sendPing(sequence);
        }

        return _heartbeat.Evaluate();
    }
}
```

## Common pitfalls {#common-pitfalls}

- **Reading `session.Attempt` inside async callbacks instead of a captured local**: If the player clicks Retry, `session.Attempt` advances immediately. Any stale callback that reads `session.Attempt` instead of the `attempt` captured inside `TryStart` will corrupt the new attempt's state machine.
- **Forgetting `RevokeReconnectToken(seat)` when a grace window expires**: During an active match, any offline seat with a retained reconnect token stays locked against `TryAttachRemotePeer`. Call `RevokeReconnectToken(seat)` as soon as `ReconnectGraceWindow.Advance` returns `true` if you want the slot released before `EndMatch()`.
- **Setting the inner codec limit lower than `MaxUncompressedBytes`**: If you want to transmit a 1 MiB uncompressed snapshot (which compresses down to ~120 KiB), your inner `JsonPacketCodec.maxPayloadBytes` must also be `>= 1 MiB`; otherwise the inner codec rejects the packet with `payload_too_large` before compression ever runs.
- **Using `DeterministicRandom` for reconnect tokens**: Deterministic RNG is for simulation replay, never security credentials. Stick with `HostSeatAuthority`'s default `RandomNumberGenerator` token issuance.

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "Godot ENet and LAN discovery", "description": "Connect your host authority and codecs to GodotEnetPeerTransport and UDP LAN discovery.", "href": "/networking/enet-lan", "badge": "Godot / LAN"},
  {"title": "Steam networking, lobbies, and platform services", "description": "Extend the exact same protocol over SteamPeerTransport and Valve SDR.", "href": "/networking/steam", "badge": "Steam"},
  {"title": "Multiplayer synchronization guide", "description": "Combine host authority with CQRS, EventBus boundaries, and the protocol checklist.", "href": "/best-practices/multiplayer", "badge": "Architecture"},
  {"title": "Networking contracts", "description": "Browse the full type reference for GeWuYou.GFramework.Networking.Abstractions.", "href": "/abstractions/networking-abstractions", "badge": "Reference"}
]' />
