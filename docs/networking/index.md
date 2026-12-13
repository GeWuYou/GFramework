---
title: "Networking"
description: "Compose optional host seat authority, source-generated packet codecs, and Godot ENet peer transport."
---

# Networking {#overview}

GFramework ships networking as four standalone optional packages so single-player games and existing `Core`, `Game`, and `Godot` consumers take zero transitive networking dependencies:

| Package | Target | Responsibility |
| --- | --- | --- |
| `GeWuYou.GFramework.Networking.Abstractions` | `netstandard2.1` | `IPeerTransport<TEnvelope>`, `IPacketCodec<TEnvelope>`, `IHostSeatAuthority`, disconnect reasons, and event arguments |
| `GeWuYou.GFramework.Networking` | `net8.0;net9.0;net10.0` | `HostSeatAuthority`, `PeerSeatRateLimiter`, `SeatCommandSequenceGuard<TVerdict>`, `JsonPacketCodec<TEnvelope>`, `DelegatePacketCodec<TEnvelope>`, `InMemoryPeerTransportHub<TEnvelope>` |
| `GeWuYou.GFramework.Godot.Networking` | `net10.0` | `GodotEnetPeerTransport<TEnvelope>`, `GodotEnetTransportOptions`, and `IGodotEnetPeerBackend` |
| `GeWuYou.GFramework.Networking.Steam` | `net8.0;net9.0;net10.0` | `SteamPeerTransport<TEnvelope>`, `ISteamPlatform`, `SteamworksPlatform`, `SteamworksNativeResolver`, and pure .NET loopback runtime `LoopbackSteamPlatform` |

## Host seat authority {#authority}

Use `HostSeatAuthority` on the authoritative host to bind trusted transport peer IDs to 1-based seats (`1` is reserved for the host, `2..MaxSeats` for remote peers), issue cryptographic reconnect tokens on `BeginMatch`, validate seat reclamation, and coordinate the post-match confirmation barrier across monotonic generations. During an active match, disconnected seats retaining a reconnect token are reserved for `TryReconnectRemotePeer` and cannot be reassigned via `TryAttachRemotePeer` or `TryAttachRemotePeerToSeat` until voluntary leave revokes the token or the match ends.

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

Use `JsonPacketCodec<TEnvelope>` with a source-generated `JsonTypeInfo<TEnvelope>` for zero-reflection serialization with strict maximum payload bounds and optional structural validation. Pair it with `InMemoryPeerTransportHub<TEnvelope>` to run deterministic host/client multiplayer tests in pure C# without launching Godot.

```csharp
using System.Text.Json.Serialization;
using GFramework.Networking.Codec;
using GFramework.Networking.Transport;

var codec = new JsonPacketCodec<MyEnvelope>(
    MyJsonContext.Default.MyEnvelope,
    maxPayloadBytes: 256 * 1024);

var hub = new InMemoryPeerTransportHub<MyEnvelope>(codec);
using var host = hub.CreateHost(maxClients: 3, port: 7788);
using var client = hub.CreateClient("127.0.0.1", port: 7788);
host.Poll();
client.Poll();
```

## Godot ENet transport {#godot-enet}

`GodotEnetPeerTransport<TEnvelope>` owns an isolated `ENetMultiplayerPeer` without mutating `SceneTree.Multiplayer`. Unreliable payloads exceeding `ReliableUpgradeThresholdBytes` (default `1200` bytes) automatically upgrade to reliable delivery, `MaxPacketsPerPoll` (default `0`, unlimited) caps inbound packets dispatched per `Poll` frame, and client disconnects drain queued packets before raising `Disconnected` so final reliable termination notices are delivered first.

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

For contract-only projects, see [Networking contracts](../abstractions/networking-abstractions.md). For architectural synchronization patterns, see [Integrate network synchronization](../best-practices/multiplayer.md).

## Connection state

Poll the GodotEnetPeerTransport regularly. IsConnecting remains true until polling observes the connection or failure. CanReconnect requires an inactive client with a known endpoint. TryReconnect starts a new attempt. Wait for PeerConnected before rejoining the room.

## Steam peer transport and lobby platform {#steam-transport}

`GeWuYou.GFramework.Networking.Steam` provides an engine-independent Steamworks transport and lobby lifecycle layer with no `GodotSharp` dependency:

- `SteamPeerTransport<TEnvelope>` implements `IPeerTransport<TEnvelope>` and `IPeerConnectionStatus` over `IPacketCodec<TEnvelope>`. `Close()` closes sockets only while preserving the reconnect target and lobby membership; `Dispose()` permanently tears down the transport and leaves the associated lobby.
- `SteamworksPlatform` surfaces structured `SteamInitFailureKind` diagnostics (distinguishing `VersionMismatch` from offline states), subscribes to both `GameLobbyJoinRequested_t` and `GameRichPresenceJoinRequested_t`, manages FriendsOnly and Public lobbies with key/value metadata and filtered public lobby discovery, and exposes Rich Presence and achievement helpers.
- `SteamworksNativeResolver` preloads cross-platform native `steam_api` binaries in safe static-constructor order and provides `VerifyNativeBindingsLoadable(...)` for headless CI smoke checks.
- `LoopbackSteamPlatform` and `LoopbackSteamSocketsBackend` provide a pure .NET TCP loopback runtime for deterministic single-process and multi-process automated testing without a running Steam client.

```csharp
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Native;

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
        using var transport = platform.CreateHostTransport(codec, lobby.LobbyId, maxClients: 3);
        while (running)
        {
            platform.RunCallbacks();
            transport.Poll(0.016);
            await Task.Delay(16);
        }
    }
}
```
