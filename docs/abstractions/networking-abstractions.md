---
title: "Networking contracts"
description: "Reference map for GeWuYou.GFramework.Networking.Abstractions peer transport, zero-reflection codecs, and host seat authority contracts."
packages:
  - "GeWuYou.GFramework.Networking.Abstractions"
  - "GeWuYou.GFramework.Core.Abstractions"
host: "any-dotnet-netstandard21"
key_apis:
  - "IPeerTransport<TEnvelope>"
  - "IPacketCodec<TEnvelope>"
  - "IHostSeatAuthority"
  - "NetworkingConstants"
  - "PeerDisconnectReason"
difficulty: "intermediate"
---

# Networking contracts {#overview}

`GeWuYou.GFramework.Networking.Abstractions` (`netstandard2.1`) defines transport-agnostic multiplayer contracts shared across pure-C# simulation libraries, custom network protocols, and concrete transports (`GeWuYou.GFramework.Godot.Networking` for Godot ENet, `GeWuYou.GFramework.Networking.Steam` for Steam Networking Sockets/Lobbies).

```bash
dotnet add package GeWuYou.GFramework.Networking.Abstractions
```

**Package dependencies**: `GeWuYou.GFramework.Core.Abstractions` (used so disconnect and protocol diagnostics can carry `LocalizedMessage` payloads across engine-independent layers).

## Namespace & contract map {#namespace-map}

### Transport & codec (`GFramework.Networking.Abstractions.Transport`) {#transport}

| Type | Kind | Responsibility |
| --- | --- | --- |
| `IPeerTransport<TEnvelope>` | Interface | Engine-independent peer-to-peer / client-host transport contract for connecting, sending typed envelopes, polling, and disconnecting. |
| `IPacketCodec<TEnvelope>` | Interface | Zero-reflection binary encoder/decoder converting strongly typed `TEnvelope` messages to/from byte payloads. |
| `IPeerConnectionStatus` | Interface | Read-only connection state and peer metadata snapshot. |
| `PeerConnectionState` | Enum | Connection lifecycle state machine (`Disconnected`, `Connecting`, `Connected`, etc.). |
| `PeerDisconnectReason` | Enum | Categorized disconnect reason for deterministic client UI handling and reconnection policy. |
| `NetworkingConstants` | Static class | Shared protocol constants (default bounds, limits, and identifiers). |
| `PeerConnectedEventArgs`, `PeerDisconnectedEventArgs`, `TransportDisconnectedEventArgs` | Event args | Peer and transport lifecycle notifications. |
| `PeerMessageReceivedEventArgs<TEnvelope>`, `PeerMessageDecodeFailedEventArgs`, `PeerPacketSendFailedEventArgs` | Event args | Inbound message delivery and encode/decode/send failure notifications. |

### Host seat authority (`GFramework.Networking.Abstractions.Authority`) {#authority}

| Type | Kind | Responsibility |
| --- | --- | --- |
| `IHostSeatAuthority` | Interface | Authoritative host contract managing player seat assignment, reconnect validation, monotonic sequence checks, and post-match barriers. |
| `HostSeatRosterEntry` | Record / Struct | Authoritative roster record mapping a seat to its active peer identity and connection state. |
| `SeatReconnectRejectReason` | Enum | Explicit reason a reconnection attempt was rejected by the host authority. |
| `SequenceCheckOutcome` | Enum | Result of validating an incoming packet sequence number (accepted, duplicate, out-of-order, or stale). |
| `HostPostMatchBarrierState`, `HostPostMatchDecision`, `PostMatchConfirmationRejectReason` | Types / Enums | Synchronized post-match confirmation barrier so host and clients agree before returning to lobby or rematching. |

## Why keep simulation on `Networking.Abstractions`? {#why-abstractions}

By coding your multiplayer rules and message codecs against `IPeerTransport<TEnvelope>`, `IPacketCodec<TEnvelope>`, and `IHostSeatAuthority`, the exact same gameplay and authority logic runs over:
- In-memory loopback transports in deterministic NUnit integration tests
- Godot ENet (`GeWuYou.GFramework.Godot.Networking`) for LAN / direct IP
- Steam Networking Sockets & Lobbies (`GeWuYou.GFramework.Networking.Steam`) for NAT-traversed Steam lobbies

## Related pages {#related}

- [Networking and transports](../networking/index.md)
- [Integrate network synchronization](../best-practices/multiplayer.md)
- [Abstractions overview](./index.md)
