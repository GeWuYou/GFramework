---
title: "Integrate network synchronization"
description: "Design host-authoritative multiplayer with zero-reflection packet codecs, seat authority, reconnect safety, and clean CQRS/EventBus boundaries."
packages:
  - "GeWuYou.GFramework.Networking"
  - "GeWuYou.GFramework.Networking.Abstractions"
  - "GeWuYou.GFramework.Godot.Networking"
  - "GeWuYou.GFramework.Networking.Steam"
host: "any-dotnet-or-godot"
key_apis:
  - "IPeerTransport<TEnvelope>"
  - "IPacketCodec<TEnvelope>"
  - "IHostSeatAuthority"
  - "HostSeatAuthority"
  - "GodotEnetPeerTransport"
  - "SteamPeerTransport"
difficulty: "advanced"
---

# Integrate network synchronization {#overview}

GFramework treats networking as an explicit host-adapter boundary rather than hiding RPC magic inside domain models. Your pure-C# simulation stays deterministic and testable, while the optional `GeWuYou.GFramework.Networking*` packages provide reusable host seat authority, reconnect validation, rate limiting, zero-reflection codecs, and pluggable transports (Godot ENet and Steam).

## Host-authoritative message flow {#message-flow}

```mermaid
sequenceDiagram
    participant Client as "Client View / Input"
    participant CTrans as "IPeerTransport (Client)"
    participant HTrans as "IPeerTransport (Host)"
    participant Auth as "IHostSeatAuthority"
    participant Domain as "CQRS / Domain Rules (Host)"
    participant Views as "Local EventBus / Snapshots"

    Client->>CTrans: "Send Versioned Input Envelope"
    CTrans->>HTrans: "Binary Payload via IPacketCodec"
    HTrans->>Auth: "Validate Peer, Seat & Sequence"
    Auth-->>Domain: "Dispatch Authorized Command"
    Domain->>Views: "Update Authoritative State & Publish Local Events"
    Domain->>HTrans: "Broadcast Authoritative State Delta / Snapshot"
    HTrans->>CTrans: "Deliver Snapshot to Clients"
    CTrans->>Client: "Apply Snapshot & Refresh UI"
```

## Core architectural boundaries {#boundaries}

| Responsibility | Where it belongs | Why |
| --- | --- | --- |
| Wire protocol & serialization | Explicit `IPacketCodec<TEnvelope>` implementation | Zero runtime reflection, bounded payload sizes, and versioned protocol headers. |
| Transport lifecycle (connect/poll/send/disconnect) | `IPeerTransport<TEnvelope>` (`GodotEnetPeerTransport`, `SteamPeerTransport`, or loopback test double) | Same game logic runs in LAN, Steam lobbies, and deterministic dual-process/loopback tests. |
| Seat ownership, reconnect tokens, sequence checks & rate limits | `IHostSeatAuthority` / `HostSeatAuthority` & `PeerSeatRateLimiter` | Prevents spoofing, duplicate/stale replay packets, and race conditions during reconnects or post-match transitions. |
| Local use-case orchestration | In-process [CQRS pipeline](../core/cqrs.md) | Keeps authorization, validation, and domain execution explicit; never auto-broadcast internal CQRS requests blindly over the wire. |
| Local presentation updates | [Synchronous EventBus](../core/events.md) or read-only snapshots | Local views react only after authoritative state commits; never let UI mutate shared match state directly. |

## Protocol & security checklist {#protocol-checklist}

1. **Version every wire envelope**: Include a protocol version constant (`NetworkingConstants` + your game's protocol version) during handshake so incompatible builds fail fast with a clear localized disconnect reason.
2. **Validate every remote message on the host**:
   - Check that the sending peer owns the seat it claims (`IHostSeatAuthority`).
   - Check monotonic sequence numbers (`SequenceCheckOutcome`) to drop duplicates or stale packets.
   - Enforce per-peer rate limits (`PeerSeatRateLimiter`) and strict payload size limits inside `IPacketCodec<TEnvelope>`.
   - Validate domain preconditions (for example turn ownership, cooldowns, resource costs) inside host rules—never trust client-computed outcomes.
3. **Design for reconnects and post-match barriers**:
   - Issue cryptographic reconnect tokens via `HostSeatAuthority` so dropped clients can reclaim their seat safely.
   - Use the host post-match barrier (`HostPostMatchBarrierState`) to coordinate rematch vs return-to-lobby transitions without desyncing peers.
4. **Separate deterministic simulation tests from transport smoke tests**:
   - Run gameplay and authority logic in fast NUnit tests using in-memory loopback transports (`LoopbackSteamPlatform` / mock `IPeerTransport<TEnvelope>`).
   - Run automated dual-process headless smoke tests (see `test_runners` in [Developer tools](../tools/index.md)) against real Godot ENet sockets before release.

::: warning Marshal transport callbacks onto the game thread
If a transport or Steam callback can fire outside Godot's main loop, marshal state mutations and Godot scene updates through `IGameDispatcher` (or poll the transport explicitly inside `_Process` / `_PhysicsProcess`) so gameplay state remains single-threaded and race-free.
:::

## Related pages {#related}

- [Networking and transports](../networking/index.md)
- [Networking contracts](../abstractions/networking-abstractions.md)
- [CQRS requests, notifications, and streams](../core/cqrs.md)
- [Synchronous event bus](../core/events.md)
