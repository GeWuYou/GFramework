---
title: "Networking"
description: "Compose optional host seat authority, source-generated packet codecs, client reconnect coordination, Godot ENet + LAN discovery, and Steamworks peer transport."
packages: ["GeWuYou.GFramework.Networking.Abstractions", "GeWuYou.GFramework.Networking", "GeWuYou.GFramework.Godot.Networking", "GeWuYou.GFramework.Networking.Steam"]
host: ".NET 8/9/10; Godot 4.8 (.NET 10)"
key_apis: ["IPeerTransport<TEnvelope>", "IPeerBroadcastReport<TEnvelope>", "IPacketCodec<TEnvelope>", "IPeerConnectionStatus", "HostSeatAuthority", "PeerSeatRateLimiter", "SeatCommandSequenceGuard<TVerdict>", "JsonPacketCodec<TEnvelope>", "CompressedPacketCodec<TEnvelope>", "InMemoryPeerTransportHub<TEnvelope>", "PeerReconnectCoordinator", "ReconnectGraceWindow", "GodotEnetPeerTransport<TEnvelope>", "GodotLanDiscovery<TBeacon>", "SteamPeerTransport<TEnvelope>", "SteamPeerTransportOptions", "SteamworksPlatform", "SteamworksNativeResolver", "LoopbackSteamPlatform", "ISteamRemoteStorage", "SteamCloudStorage", "SteamRichPresenceHelper", "SteamRelayNetworkStatus", "SteamRelayNetworkHelper"]
difficulty: "advanced"
---

# Networking {#overview}

GFramework ships networking as four standalone optional packages so single-player games and existing `Core`, `Game`, and `Godot` consumers take zero transitive networking dependencies. Every transport adapter implements the same poll-driven `IPeerTransport<TEnvelope>` contract over `IPacketCodec<TEnvelope>`, allowing you to switch between in-memory loopback tests, Godot ENet LAN/direct connections, and Steamworks SDR lobbies without rewriting gameplay protocol logic.

```mermaid
flowchart TD
    Abs["GeWuYou.GFramework.Networking.Abstractions (netstandard2.1)"]
    CoreNet["GeWuYou.GFramework.Networking (net8.0/9.0/10.0)"]
    GodotNet["GeWuYou.GFramework.Godot.Networking (net10.0)"]
    SteamNet["GeWuYou.GFramework.Networking.Steam (net8.0/9.0/10.0)"]

    Abs --> CoreNet
    Abs --> GodotNet
    Abs --> SteamNet

    CoreNet --> Auth["HostSeatAuthority / RateLimiter / SequenceGuard / Reconnect"]
    CoreNet --> Codec["JsonPacketCodec / DelegatePacketCodec / InMemoryPeerTransportHub"]
    GodotNet --> Enet["GodotEnetPeerTransport (Isolated ENetMultiplayerPeer)"]
    GodotNet --> Lan["GodotLanDiscovery (UDP Beacon Broadcast & Listen)"]
    SteamNet --> SteamProd["SteamPeerTransport + SteamworksPlatform + SteamworksNativeResolver"]
    SteamNet --> SteamLoop["LoopbackSteamPlatform + LoopbackSteamSocketsBackend"]
```

| Package | Target | Responsibility |
| --- | --- | --- |
| `GeWuYou.GFramework.Networking.Abstractions` | `netstandard2.1` | `IPeerTransport<TEnvelope>`, `IPeerBroadcastReport<TEnvelope>`, `IPacketCodec<TEnvelope>`, `IPeerConnectionStatus`, `IHostSeatAuthority`, disconnect reasons, and event arguments |
| `GeWuYou.GFramework.Networking` | `net8.0;net9.0;net10.0` | `HostSeatAuthority`, `PeerSeatRateLimiter`, `SeatCommandSequenceGuard<TVerdict>`, `ReconnectGraceWindow`, `PeerReconnectCoordinator`, `JsonPacketCodec<TEnvelope>`, `DelegatePacketCodec<TEnvelope>`, `CompressedPacketCodec<TEnvelope>`, `InMemoryPeerTransportHub<TEnvelope>` |
| `GeWuYou.GFramework.Godot.Networking` | `net10.0` | `GodotEnetPeerTransport<TEnvelope>`, `GodotEnetTransportOptions`, `IGodotEnetPeerBackend`, and UDP LAN discovery `GodotLanDiscovery<TBeacon>` |
| `GeWuYou.GFramework.Networking.Steam` | `net8.0;net9.0;net10.0` | `SteamPeerTransport<TEnvelope>`, `ISteamPlatform`, `SteamworksPlatform`, `SteamworksNativeResolver`, and pure .NET loopback runtime `LoopbackSteamPlatform` |

## Host seat authority {#authority}

Use `HostSeatAuthority` on the authoritative host to bind trusted transport peer IDs to 1-based seats (`1` is reserved for the host, `2..MaxSeats` for remote peers), issue cryptographic reconnect tokens on `BeginMatch`, validate seat reclamation, and coordinate the post-match confirmation barrier across monotonic generations.

- Never trust a client-reported player or seat field inside a packet: always resolve the authoritative seat from the transport `senderPeerId` via `TryGetSeatForPeer`.
- During an active match, disconnected seats retaining a reconnect token are reserved for `TryReconnectRemotePeer` and cannot be reassigned via `TryAttachRemotePeer` or `TryAttachRemotePeerToSeat` until voluntary leave revokes the token or the match ends.
- Pair `HostSeatAuthority` with `PeerSeatRateLimiter` (per-seat cooldown throttling resilient to clock rollbacks) and `SeatCommandSequenceGuard<TVerdict>` (strictly increasing command sequence replay protection with idempotent verdict caching).

```csharp
using GFramework.Networking.Abstractions.Authority;
using GFramework.Networking.Authority;

var authority = new HostSeatAuthority(maxSeats: 4, maxSupportedSeats: 4);
if (authority.TryAttachRemotePeer(peerId: 2, out var seat))
{
    var generation = authority.BeginMatch();
    var token = authority.GetReconnectToken(seat);

    authority.DetachRemotePeer(peerId: 2, out _, voluntaryLeave: false);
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
```

## Packet codecs and loopback testing {#codec-and-loopback}

Use `JsonPacketCodec<TEnvelope>` with a source-generated `JsonTypeInfo<TEnvelope>` for zero-reflection serialization with strict maximum payload bounds and optional structural validation (or `DelegatePacketCodec<TEnvelope>` for custom binary framing). For large authoritative state snapshots, wrap the inner codec in `CompressedPacketCodec<TEnvelope>` to add transparent Brotli framing with small-payload passthrough and bounded decompression guards. Transports encode via `IPacketCodec<TEnvelope>.TryEncode` and surface oversize or rejected sends through `IPeerTransport<TEnvelope>.PacketSendFailed` without aborting the host tick loop. Pair with `InMemoryPeerTransportHub<TEnvelope>` to run deterministic host/client multiplayer tests in pure C# without launching Godot or Steam.

```csharp
using System.Text.Json.Serialization;
using GFramework.Networking.Codec;
using GFramework.Networking.Transport;

var innerCodec = new JsonPacketCodec<MyEnvelope>(
    MyJsonContext.Default.MyEnvelope,
    maxPayloadBytes: 4 * 1024 * 1024);
var codec = new CompressedPacketCodec<MyEnvelope>(
    innerCodec,
    maxWirePayloadBytes: 256 * 1024,
    maxUncompressedBytes: 4 * 1024 * 1024);

var hub = new InMemoryPeerTransportHub<MyEnvelope>(codec);
using var host = hub.CreateHost(maxClients: 3, port: 7788);
using var client = hub.CreateClient("127.0.0.1", port: 7788);
host.PacketSendFailed += (_, e) => Console.WriteLine($"Send failed: peer={e.TargetPeerId} error={e.ErrorCode}");
host.Poll();
client.Poll();
```

## Host broadcast outcomes per peer {#broadcast-outcomes}

In-memory, Godot ENet, and Steam transports expose the optional `IPeerBroadcastReport<TEnvelope>` capability. The host encodes once and submits the broadcast to individual peers. Use a reusable list to track which peers accepted a local submission.

```csharp
using System.Collections.Generic;
using GFramework.Networking.Abstractions.Transport;

// Allocate once for the host.
var outcomes = new List<PeerSendOutcome>();
if (transport is IPeerBroadcastReport<MyEnvelope> reporter)
{
    reporter.TryBroadcast(envelope, outcomes, reliable: true);
    foreach (var outcome in outcomes)
    {
        if (outcome.Succeeded)
        {
            RecordLocalSubmission(outcome.PeerId);
        }
    }
}
```

Each call clears the list and reports the peers for which it attempted a submission. A skipped peer has no entry. When encoding fails, the transport is inactive, or there are no targets, the aggregate result reports the cause and the list is empty. A successful submission indicates local transport acceptance. Use application-level acknowledgments when you need to confirm remote receipt.

The caller owns the list. Use a separate list for nested broadcasts started in a `PacketSendFailed` callback. Keep using `IPeerTransport<TEnvelope>.TrySend` for aggregate results or custom transports that lack this capability. Send failure events remain available for diagnostics.

## Godot ENet transport {#godot-enet}

`GodotEnetPeerTransport<TEnvelope>` owns an isolated `ENetMultiplayerPeer` without mutating `SceneTree.Multiplayer`:

- Unreliable payloads exceeding `ReliableUpgradeThresholdBytes` (default `1200` bytes) automatically upgrade to reliable delivery.
- `MaxPacketsPerPoll` (default `256`; set to `0` to disable the per-poll cap) limits inbound packets dispatched per `Poll` frame to prevent frame spikes and packet floods.
- Client disconnects drain queued packets before raising `Disconnected` so final reliable termination notices from the host are delivered first.
- `GodotEnetPeerTransport<TEnvelope>` implements `IPeerConnectionStatus`; `IsConnecting` remains true until polling observes connection or failure.

```csharp
using GFramework.Godot.Networking.Enet;
using GFramework.Networking.Abstractions.Transport;
using Godot;

public partial class CoopNetworkNode : Node
{
    private GodotEnetPeerTransport<MyEnvelope>? _transport;

    public bool StartHosting(IPacketCodec<MyEnvelope> codec)
    {
        _transport?.Dispose();
        _transport = new GodotEnetPeerTransport<MyEnvelope>(
            codec,
            new GodotEnetTransportOptions
            {
                ConnectTimeoutSeconds = 8.0,
                ReliableUpgradeThresholdBytes = 1200
            });

        Error startError = _transport.StartHost(port: 7788, maxClients: 3);
        if (startError != Error.Ok)
        {
            _transport.Dispose();
            _transport = null;
            return false;
        }

        return true;
    }

    public override void _Process(double delta)
    {
        _transport?.Poll(delta);
    }

    public override void _ExitTree()
    {
        _transport?.Dispose();
        _transport = null;
    }
}
```

::: warning Do not mutate `SceneTree.Multiplayer` or skip polling
`GodotEnetPeerTransport<TEnvelope>` intentionally manages its own isolated `ENetMultiplayerPeer`—never attach it to `GetTree().Multiplayer`. Poll `_transport.Poll(delta)` every frame on the owning thread so connection timeouts, inbound envelopes, and disconnect drains advance deterministically.
:::

## Client reconnection {#reconnection}

`IPeerTransport<TEnvelope>` preserves its core contract while ENet, in-memory loopback, and Steam transports also implement `IPeerConnectionStatus` (`PeerConnectionState`: `Idle`, `Listening`, `Connecting`, `Connected`, `Disconnected`, `Disposed`, plus `CanReconnect`). Note that `CanReconnect` only reports transport eligibility (an inactive client with a saved endpoint); your game must still verify reconnect tokens, room state, and seat eligibility, and wait for `PeerConnected` followed by application handshake and state restore.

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

Hold one `GFramework.Networking.Transport.PeerReconnectCoordinator` per joined client session. Call `Disconnect()` when an unexpected disconnect occurs. When the player initiates a retry, subscribe events and capture `session.Attempt` inside the `TryStart` delegate before calling `transport.TryReconnect()`:

```csharp
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Transport;

static bool Reconnect<T>(
    PeerReconnectCoordinator session,
    IPeerTransport<T> transport,
    Action<long> attach)
{
    return session.TryStart(() =>
    {
        attach(session.Attempt);
        return transport.TryReconnect();
    }, transport as IPeerConnectionStatus);
}
```

- Send the reconnect handshake only when `OnConnected(attempt)` returns `true` for the first time. After validating the host response and token, apply the snapshot only if `BeginRestore(attempt)` returns `true`, then call `Complete(attempt)`.
- Advance the shared connect + handshake + restore timeout budget (default `15` seconds) on the polling thread via `Advance(deltaSeconds)`; expiration returns `true` once. Call `Fail(attempt)` on rejected handshakes or failed restores, and unsubscribe old event handlers and close the old connection before retrying.
- Always compare using the `attempt` captured when subscribing—never read `session.Attempt` inside an async callback. `Attempt` identifies local attempts only and never authenticates network senders. Call `Stop()` and dispose the transport when permanently leaving a session.

On the host, hold a `GFramework.Networking.Authority.ReconnectGraceWindow` per seat: call `Start(seat, seconds)` on disconnect (1-based seat), `Cancel(seat)` once a verified reconnect arrives, `Advance(deltaSeconds)` on the host polling loop (returns `true` once on expiry), and `Reset()` when switching matches.

## LAN room discovery {#lan-discovery}

`GFramework.Godot.Networking.Lan` provides the generic UDP broadcast discovery service `GodotLanDiscovery<TBeacon>`, reusing any `IPacketCodec<TBeacon>` (such as `JsonPacketCodec<TBeacon>`) for zero-reflection room beacons:

- Hosts call `StartHostBroadcast(beaconProvider)` to periodically broadcast magic-prefixed UDP frames every `LanDiscoveryOptions.BroadcastIntervalSeconds` (default `1.5s`, port `7789`, magic `"GFRAMEWORK_LAN_V1"`).
- Clients call `StartClientListen(roomKeySelector)` to collect active rooms, automatically expiring silent hosts after `RoomTimeoutSeconds` (default `4.5s`) and raising `RoomsChanged`.
- Call `GetPreferredLanIpv4Addresses()` (or `LanAddressResolver.SelectPreferredIpv4Addresses`) to rank local IPv4 addresses by private LAN priority (`192.168.*` > `10.*` > `172.16-31.*` > `127.0.0.1`).
- If OS broadcast is disabled, the UDP port is busy, or `LanDiscoveryOptions.Disabled = true`, discovery degrades silently by returning `false` without impacting manual IP direct connect. Inject `IGodotUdpDiscoveryBackend` for pure unit tests.

## Steam peer transport and lobby platform {#steam-transport}

`GeWuYou.GFramework.Networking.Steam` provides an engine-independent Steamworks transport and lobby lifecycle layer with zero `GodotSharp` dependency:

- `SteamPeerTransport<TEnvelope>` implements `IPeerTransport<TEnvelope>` and `IPeerConnectionStatus` over `IPacketCodec<TEnvelope>`. `Close()` closes active sockets only while preserving the client reconnect target and lobby membership (supporting reconnect grace windows); `Dispose()` permanently tears down the transport, leaves the associated lobby, and disposes the backend. Optional Valve SDR tuning (`SendBufferSizeBytes`, `SendRateMinBytesPerSecond`, `SendRateMaxBytesPerSecond`, `TimeoutInitialMs`, `TimeoutConnectedMs`) can be configured on `SteamPeerTransportOptions`; live SDR queue backlog, RTT, throughput, and connection quality can be inspected via `TryGetPeerDiagnostics(peerId, out SteamConnectionDiagnostics)`, and send rejections report mapped error codes (such as `steam_limit_exceeded`) through `PacketSendFailed`. Increasing `TimeoutInitialMs` alone does not extend the client's default 12-second `ConnectTimeoutSeconds` limit—adjust both when tuning slow relay handshakes. On disconnect or connect failure, read the optional `TransportErrorCode` and `DiagnosticReason` properties on `Disconnected` and `PeerDisconnected` event arguments for diagnostic logging.
- `SteamworksPlatform` surfaces structured `SteamInitFailureKind` diagnostics (`None`, `NotRunning`, `VersionMismatch`, `RestartRequired`, `NativeLoadFailed`, `Failed`), subscribes to `GameLobbyJoinRequested_t`, `GameRichPresenceJoinRequested_t`, `LobbyChatUpdate_t`, and `LobbyChatMsg_t`, manages `FriendsOnly`, `Public`, and `Private` lobbies with metadata, filtered discovery, live member-state events (`LobbyMemberStateChanged`), and lobby chat (`LobbyChatMessageReceived` / `SendLobbyChatMessageAsync`). `ISteamPlatform` also exposes universal platform APIs across `SteamworksPlatform`, `LoopbackSteamPlatform`, and `NullSteamPlatform`: Steam Cloud remote storage (`RemoteStorage` + `SteamCloudStorage` implementing `IStorage`), current game language lookup (`GetCurrentGameLanguage`), lobby membership query (`IsLobbyMember`), DLC/app ownership check (`IsSubscribedApp`), store overlay helper (`OpenStoreOverlay`), read/write user stats & achievements (`SetStat`, `TryGetStat`, `UnlockAchievement`, `SyncUnlockedAchievements`, `GetAchievement`, `ClearAchievement`, `IndicateAchievementProgress`), SDR readiness checks (`EnsureRelayNetworkAccess`, `GetRelayNetworkStatus`, and `SteamRelayNetworkHelper.WaitForRelayNetworkReadyAsync`), and non-destructive `steam_display` Rich Presence helpers (`SetRichPresenceKey`, `SetRichPresenceDisplay`, `ClearRichPresenceKeys`, and `SteamRichPresenceHelper`) that preserve lobby `connect` and unrelated keys.
- `SteamworksNativeResolver` preloads cross-platform native `steam_api` binaries in safe static-constructor order (preventing `Steamworks.NET.AnyCPU` resolver collisions) and exposes `VerifyNativeBindingsLoadable(...)` for headless CI smoke verification.
- `LoopbackSteamPlatform` and `LoopbackSteamSocketsBackend` provide a pure .NET TCP loopback runtime coordinated via a temp/shared directory so you can run single-process or multi-process automated Steam multiplayer tests without a running Steam client.

```csharp
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Native;
using GFramework.Networking.Steam.Transport;

SteamworksNativeResolver.VerifyNativeBindingsLoadable();

using var platform = new SteamworksPlatform(new SteamPlatformOptions
{
    MaxLobbyMembers = 4,
    Log = message => Console.WriteLine(message)
});

platform.Initialize();
if (platform.IsAvailable)
{
    // Pump RunCallbacks() while awaiting Steam lobby tasks; callbacks will not fire without pumping.
    var createTask = platform.CreateLobbyAsync(
        maxMembers: 4,
        SteamLobbyVisibility.FriendsOnly,
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["game"] = "sample_coop",
            ["proto"] = "1"
        });

    while (!createTask.IsCompleted)
    {
        platform.RunCallbacks();
        await Task.Delay(16);
    }

    var created = await createTask;
    if (created.Success && created.Lobby is { } lobby)
    {
        var transportOptions = new SteamPeerTransportOptions
        {
            // When raising TimeoutInitialMs, also raise ConnectTimeoutSeconds (default 12s) on the client.
            ConnectTimeoutSeconds = 20.0,
            TimeoutInitialMs = 20_000,
            TimeoutConnectedMs = 30_000
        };

        using var transport = platform.CreateHostTransport(
            codec,
            lobby.LobbyId,
            maxClients: 3,
            options: transportOptions);
        // Read optional low-level diagnostics on Disconnected (host and client) or PeerDisconnected (host).
        transport.Disconnected += (_, args) =>
        {
            Console.WriteLine($"reason={args.Reason} code={args.TransportErrorCode} diag={args.DiagnosticReason}");
        };

        while (running)
        {
            platform.RunCallbacks();
            transport.Poll(0.016);
            await Task.Delay(16);
        }
    }
}
```

::: warning Steam runtime pitfalls to avoid
1. **Always pump `platform.RunCallbacks()`**: Steamworks asynchronous lobby creation, joins, queries, and friend invite callbacks will never complete unless `RunCallbacks()` is pumped regularly on the owning thread—both while awaiting tasks and during active gameplay.
2. **Never commit `steam_appid.txt`**: Keep any local development `steam_appid.txt` untracked (`.gitignore`) and never ship it inside Steam retail builds; configure `SteamPlatformOptions.RequireSteamRestart` and `RestartAppId` for Steam client launches instead.
:::

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `IPeerTransport<TEnvelope>` | `GFramework.Networking.Abstractions.Transport` | Poll-driven peer messaging (`Poll`, `Send`, `DisconnectPeer`, `DisconnectPeerAfterFlush`, `TryReconnect`, `Close`) | Single polling thread; caller disposes |
| `HostSeatAuthority` | `GFramework.Networking.Authority` | Authoritative 1-based seat map, cryptographic reconnect tokens, and post-match confirmation barrier | Host-side authority; resolve seats by `senderPeerId` only |
| `PeerReconnectCoordinator` | `GFramework.Networking.Transport` | Local client reconnect phase & timeout state machine (`TryStart`, `OnConnected`, `BeginRestore`, `Complete`, `Fail`, `Advance`) | Polling thread only; does not send packets or auto-retry |
| `GodotEnetPeerTransport<TEnvelope>` | `GFramework.Godot.Networking.Enet` | Isolated Godot `ENetMultiplayerPeer` adapter with MTU reliable upgrade and disconnect packet draining | Main/polling thread; never mutates `SceneTree.Multiplayer` |
| `GodotLanDiscovery<TBeacon>` | `GFramework.Godot.Networking.Lan` | UDP broadcast beacon host/listener with timeout expiration and silent fallback | Main/polling thread; caller disposes |
| `SteamPeerTransport<TEnvelope>` | `GFramework.Networking.Steam.Transport` | Engine-independent Steamworks SDR peer transport (`Close` keeps lobby/target; `Dispose` leaves lobby) | Single polling thread; pair with `platform.RunCallbacks()` |
| `SteamworksPlatform` / `LoopbackSteamPlatform` | `GFramework.Networking.Steam.Lobby` / `.Loopback` | `ISteamPlatform` production Steamworks runtime and zero-client TCP loopback test runtime (lobbies, chat, stats/achievements, SDR readiness, Rich Presence, Remote Storage) | Owning thread; pump `RunCallbacks()` and `Dispose()` on exit |
| `SteamCloudStorage` / `ISteamRemoteStorage` | `GFramework.Networking.Steam.Storage` | Implements `IStorage` over Steamworks Remote Storage (`SteamworksRemoteStorage`, `InMemorySteamRemoteStorage`, `NullSteamRemoteStorage`) | Path-escape guarded; optional `ISerializer` for typed DTOs |
| `SteamRichPresenceHelper` / `SteamRelayNetworkHelper` | `GFramework.Networking.Steam.Lobby` / `.Transport` | Non-destructive `steam_display` token management and async SDR relay readiness polling | Owning platform thread when `pumpCallbacks: true` |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Networking contracts", "description": "Reference GeWuYou.GFramework.Networking.Abstractions in shared contract assemblies.", "href": "/abstractions/networking-abstractions", "badge": "Contracts"},
  {"title": "Multiplayer synchronization guide", "description": "Design authoritative host/client simulation, snapshots, and reconnect flows.", "href": "/best-practices/multiplayer", "badge": "Architecture"}
]' />
