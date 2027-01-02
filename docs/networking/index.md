---
title: "Networking"
description: "Compose zero-reflection packet codecs, host seat authority, client reconnect coordination, Godot ENet LAN transport, and Steamworks lobbies with SDR peer transport."
packages: ["GeWuYou.GFramework.Networking.Abstractions", "GeWuYou.GFramework.Networking", "GeWuYou.GFramework.Godot.Networking", "GeWuYou.GFramework.Networking.Steam"]
host: ".NET 10; Godot 4.8 (.NET 10)"
key_apis: ["IPeerTransport<TEnvelope>", "IPeerBroadcastReport<TEnvelope>", "IPeerTransportDiagnostics", "IPacketCodec<TEnvelope>", "IPeerConnectionStatus", "HostSeatAuthority", "PeerSeatRateLimiter", "SeatCommandSequenceGuard<TVerdict>", "PeerHeartbeatMonitor", "AutoReconnectPolicy", "PeerBackpressureController", "JsonPacketCodec<TEnvelope>", "CompressedPacketCodec<TEnvelope>", "InMemoryPeerTransportHub<TEnvelope>", "PeerReconnectCoordinator", "ReconnectGraceWindow", "AuthoritativePeerReplicationTracker", "GodotEnetPeerTransport<TEnvelope>", "GodotLanDiscovery<TBeacon>", "SteamPeerTransport<TEnvelope>", "SteamworksPlatform", "LoopbackSteamPlatform", "ISteamUgcClient", "LoopbackDirectoryUgcClient"]
difficulty: "advanced"
---

# Networking {#overview}

Most games hit the same wall the first time multiplayer enters the picture: networking code gets wired straight into character scripts through `SceneTree.Multiplayer` or raw Steamworks calls. Suddenly you need two game windows open just to test a combat rule, and adding both LAN direct-connect and Steam friend invites means rewriting packet dispatch and authorization twice.

GFramework ships networking as four standalone, opt-in packages—single-player projects and existing `Core`, `Game`, and `Godot` consumers take zero transitive networking dependencies. Every transport implements the same poll-driven `IPeerTransport<TEnvelope>` contract over `IPacketCodec<TEnvelope>`, so you can verify your multiplayer rules deterministically in memory, then switch to Godot ENet on a LAN or Valve SDR on Steam without changing a line of gameplay protocol code.

```mermaid
flowchart TD
    Abs["GeWuYou.GFramework.Networking.Abstractions (net10.0)"]
    CoreNet["GeWuYou.GFramework.Networking (net10.0)"]
    GodotNet["GeWuYou.GFramework.Godot.Networking (net10.0)"]
    SteamNet["GeWuYou.GFramework.Networking.Steam (net10.0)"]

    Abs --> CoreNet
    Abs --> GodotNet
    Abs --> SteamNet

    CoreNet --> Auth["HostSeatAuthority / RateLimiter / SequenceGuard / Reconnect / Replication"]
    CoreNet --> Codec["JsonPacketCodec / DelegatePacketCodec / CompressedPacketCodec / In-Memory Hub"]
    GodotNet --> Enet["GodotEnetPeerTransport (Isolated ENetMultiplayerPeer)"]
    GodotNet --> Lan["GodotLanDiscovery (UDP LAN Beacon Discovery)"]
    SteamNet --> SteamProd["SteamPeerTransport + SteamworksPlatform + Cloud / Achievements / Rich Presence"]
    SteamNet --> SteamLoop["LoopbackSteamPlatform + LoopbackSteamSocketsBackend"]
```

| NuGet package | Target framework | Responsibility |
| --- | --- | --- |
| `GeWuYou.GFramework.Networking.Abstractions` | `net10.0` | Transport and authority contracts: `IPeerTransport<TEnvelope>`, `IPeerBroadcastReport<TEnvelope>`, `IPeerTransportDiagnostics`, `IPacketCodec<TEnvelope>`, `IPeerConnectionStatus`, `IHostSeatAuthority`, disconnect reasons, and event arguments |
| `GeWuYou.GFramework.Networking` | `net10.0` | Host authority, reliability, and codecs: `HostSeatAuthority`, `PeerSeatRateLimiter`, `SeatCommandSequenceGuard<TVerdict>`, `PeerHeartbeatMonitor`, `AutoReconnectPolicy`, `PeerBackpressureController`, `ReconnectGraceWindow`, `PeerReconnectCoordinator`, `AuthoritativePeerReplicationTracker`, packet codecs, and `InMemoryPeerTransportHub<TEnvelope>` |
| `GeWuYou.GFramework.Godot.Networking` | `net10.0` | Godot LAN transport: isolated `GodotEnetPeerTransport<TEnvelope>`, `GodotEnetTransportOptions`, and UDP beacon discovery `GodotLanDiscovery<TBeacon>` |
| `GeWuYou.GFramework.Networking.Steam` | `net10.0` | Engine-independent Steam runtime: `SteamPeerTransport<TEnvelope>`, `ISteamPlatform`, `SteamworksPlatform`, `LoopbackSteamPlatform`, `NullSteamPlatform`, `SteamCloudStorage`, `ISteamUgcClient` (`SteamworksUgcClient` / `LoopbackDirectoryUgcClient`), and SDR / Rich Presence helpers |

## When to use (and when not to) {#when-to-use}

Before adding these packages, check whether they match your multiplayer architecture:

- **Good fit**:
  - 2–32 player co-op, turn-based, card, or lobby-based games built on a clean **host-authoritative** model;
  - Projects that need both LAN ENet and Steam networking, or want deterministic pure-C# tests for disconnects, packet replays, and seat handoffs;
  - Teams keeping simulation decoupled from Godot's `SceneTree` with zero-reflection, NativeAOT-friendly serialization.
- **Not the right fit**:
  - **Pure single-player games** (if you only want Steam Cloud saves or achievements, you can reference `GeWuYou.GFramework.Networking.Steam` for platform services alone without adding multiplayer sync);
  - **Large-scale MMOs or custom sharded dedicated-server clusters**, where a specialized server architecture is a better match;
  - **48-hour Game Jam prototypes**, where Godot's built-in `MultiplayerSpawner` and `[Rpc]` attributes will get a handful of synced nodes moving faster.

## Choosing your transport {#choosing-transport}

Every transport adapter exposes `IPeerTransport<TEnvelope>`, so you can mix and match by development phase or distribution channel:

| Transport | Package | Best for | Highlights |
| --- | --- | --- | --- |
| `InMemoryPeerTransportHub<TEnvelope>` | `Networking` | Unit tests, headless rule checks, deterministic replay | Zero sockets, synchronous poll queues, `InjectRawPacket` for malformed-packet tests |
| `GodotEnetPeerTransport<TEnvelope>` | `Godot.Networking` | LAN play, direct IP, DRM-free / non-Steam builds | Isolated `ENetMultiplayerPeer` (never mutates `SceneTree.Multiplayer`), MTU reliable auto-upgrade, paired with `GodotLanDiscovery<TBeacon>` |
| `SteamPeerTransport<TEnvelope>` | `Networking.Steam` | Internet co-op on Steam, friend invites, NAT traversal | Valve SDR relays, zero `GodotSharp` dependency, paired with `LoopbackSteamPlatform` for client-free CI |

::: tip Recommended progression
1. Start with `Networking.Abstractions` and `Networking`, and verify your command authority, snapshots, and reconnect flows on `InMemoryPeerTransportHub<TEnvelope>`;
2. Add `Godot.Networking` to run two local Godot instances over `GodotEnetPeerTransport<TEnvelope>` and `GodotLanDiscovery<TBeacon>`;
3. When you are ready for Steam, drop in `Networking.Steam` and swap the transport to `SteamPeerTransport<TEnvelope>`—your gameplay protocol and authority layer stay untouched.
:::

## Zero-reflection codecs and in-memory loopback {#codec-and-loopback}

Multiplayer hot paths should never pay reflection overhead, and a single oversized or malformed packet should never crash your host tick loop. GFramework funnels serialization, size limits, and structural validation through `IPacketCodec<TEnvelope>`:

- `JsonPacketCodec<TEnvelope>` takes a source-generated `JsonTypeInfo<TEnvelope>` for zero-reflection UTF-8 JSON with configurable `maxPayloadBytes` and an optional validation callback;
- `DelegatePacketCodec<TEnvelope>` plugs in custom compact binary encoders and decoders while enforcing the same size bounds;
- `CompressedPacketCodec<TEnvelope>` wraps any inner codec with transparent Brotli framing (passing small packets through uncompressed) and a strict decompression-bomb ceiling;
- Whenever encoding exceeds limits or the underlying socket rejects a send, transports raise `PacketSendFailed` and return a structured `PeerSendResult` instead of throwing out of your game loop.

This self-contained C# snippet runs without Godot or Steam, exercising compressed JSON framing, an in-memory host/client loopback, and per-peer broadcast outcomes:

```csharp
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Codec;
using GFramework.Networking.Transport;

public static class LoopbackQuickStart
{
    public static void Run()
    {
        var innerCodec = new JsonPacketCodec<MatchEnvelope>(
            MatchJsonContext.Default.MatchEnvelope,
            maxPayloadBytes: 4 * 1024 * 1024);
        var codec = new CompressedPacketCodec<MatchEnvelope>(
            innerCodec,
            maxWirePayloadBytes: 256 * 1024,
            maxUncompressedBytes: 4 * 1024 * 1024);

        var hub = new InMemoryPeerTransportHub<MatchEnvelope>(codec);
        using var host = hub.CreateHost(maxClients: 3, port: 7788);
        using var client = hub.CreateClient("127.0.0.1", port: 7788);

        host.PacketSendFailed += (_, e) =>
            Console.WriteLine($"Send failed: peer={e.TargetPeerId} error={e.ErrorCode}");
        client.MessageReceived += (_, e) =>
            Console.WriteLine($"Client received: kind={e.Envelope.Kind} tick={e.Envelope.Tick}");

        // Poll once to complete the loopback connection handshake
        host.Poll();
        client.Poll();

        // Reuse an outcomes list on the host to inspect per-peer submission results
        var outcomes = new List<PeerSendOutcome>();
        var snapshot = new MatchEnvelope("snapshot", Tick: 1);
        if (host is IPeerBroadcastReport<MatchEnvelope> reporter)
        {
            reporter.TryBroadcast(snapshot, outcomes, reliable: true);
        }

        client.Poll();
    }
}

public sealed record MatchEnvelope(string Kind, long Tick);

[JsonSerializable(typeof(MatchEnvelope))]
internal partial class MatchJsonContext : JsonSerializerContext;
```

See [Host seat authority, codecs, and state sync](./authority.md#codecs) for `DelegatePacketCodec<TEnvelope>`, compression frame headers, and pairing broadcasts with `AuthoritativePeerReplicationTracker`.

## Host seat authority and reconnection overview {#authority}

Once remote clients can send packets to your host, one rule comes before everything else: **never trust a `playerId` or `seat` claimed inside a packet payload**. The only identity you can trust is the transport-supplied `senderPeerId`.

`HostSeatAuthority` binds trusted `senderPeerId` values to 1-based authoritative seats (`1` is always the host; `2..MaxSeats` belong to remote peers) and defends three critical boundaries across a match:

1. **Seat binding and reconnect tokens**: `BeginMatch()` issues cryptographic random reconnect tokens (via `RandomNumberGenerator`, compared in constant time). Disconnected seats stay reserved during an active match until the token is revoked or the match ends.
2. **Per-seat throttling and replay protection**: Pair `PeerSeatRateLimiter` (per-seat cooldowns resilient to clock rollbacks) with `SeatCommandSequenceGuard<TVerdict>` (strictly increasing command sequences plus idempotent verdict caching) to block packet spam and duplicate ability triggers.
3. **Grace windows and post-match barriers**: Use `ReconnectGraceWindow` on the host to time out offline seats, `PeerReconnectCoordinator` on the client to drive the connect → handshake → restore state machine, and `SetPostMatchConfirmation` to synchronize end-of-match ready checks.

```csharp
using GFramework.Networking.Abstractions.Authority;
using GFramework.Networking.Authority;

public static class AuthorityQuickPreview
{
    public static void Run()
    {
        var authority = new HostSeatAuthority(new HostSeatAuthorityOptions
        {
            MaxSeats = 4,
            MaxSupportedSeats = 4
        });

        if (authority.TryAttachRemotePeer(peerId: 2, out var seat))
        {
            var generation = authority.BeginMatch();
            var token = authority.GetReconnectToken(seat);

            // Unexpected disconnect (voluntaryLeave: false retains the token and reserves the seat)
            authority.DetachRemotePeer(peerId: 2, out _, voluntaryLeave: false);

            // Reconnecting client arrives with a new peerId and reclaims its seat via token
            if (authority.TryReconnectRemotePeer(
                    newPeerId: 7,
                    token,
                    matchEnded: false,
                    out var reclaimedSeat,
                    out var rejectReason))
            {
                var decision = authority.SetPostMatchConfirmation(
                    senderPeerId: 7,
                    generation,
                    confirmed: true,
                    matchEnded: true);
            }
        }
    }
}
```

Dive into the full authority lifecycle, rate limiting, replay guards, reconnect state machine, and replication tracking in [Host seat authority, codecs, and state sync](./authority.md).

## Common pitfalls {#common-pitfalls}

- **Forgetting to call `Poll(delta)` every frame**: Every transport is explicitly poll-driven. Without regular `Poll` calls, connection handshakes, inbound messages, disconnect drains, and connect timeouts never advance.
- **Expecting `Send` to throw on oversize packets and ignoring `PacketSendFailed`**: When a payload exceeds `MaxPayloadBytes` or a socket rejects a write, `Send` / `TrySend` keeps your tick loop alive, fires `PacketSendFailed` synchronously, and returns `PeerSendResult.Succeeded == false`. Subscribe to it for logging or full-sync fallback.
- **Leaking ENet or Steam types into core gameplay code**: Keep simulation and rules bound only to `IPeerTransport<TEnvelope>`, `IPacketCodec<TEnvelope>`, and `IHostSeatAuthority` so switching transports or running headless NUnit tests stays effortless.

## Where to go next {#next-steps}

Pick the focused manual that matches the layer you are building next:

<NextStepCards :columns="2" :items='[
  {"title": "Host seat authority, codecs, and state sync", "description": "Master HostSeatAuthority, rate limiting, replay protection, reconnect coordination, compressed codecs, and replication tracking.", "href": "/networking/authority", "badge": "Core"},
  {"title": "Godot ENet and LAN discovery", "description": "Set up isolated ENet peer transport and zero-config UDP LAN room discovery in Godot 4.", "href": "/networking/enet-lan", "badge": "Godot / LAN"},
  {"title": "Steam networking, lobbies, and platform services", "description": "Integrate Steamworks SDR, lobby chat and member events, Steam Cloud, stats/achievements, and Rich Presence.", "href": "/networking/steam", "badge": "Steam"},
  {"title": "Multiplayer synchronization guide", "description": "Review host-authoritative data flow, CQRS/EventBus boundaries, and the protocol security checklist.", "href": "/best-practices/multiplayer", "badge": "Architecture"}
]' />
