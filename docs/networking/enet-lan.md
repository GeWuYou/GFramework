---
title: "Godot ENet and LAN discovery"
description: "Use isolated GodotEnetPeerTransport and zero-config UDP LAN beacon discovery (GodotLanDiscovery) in Godot 4 without mutating SceneTree.Multiplayer."
packages: ["GeWuYou.GFramework.Godot.Networking", "GeWuYou.GFramework.Networking", "GeWuYou.GFramework.Networking.Abstractions"]
host: "Godot 4.8 (.NET 10)"
key_apis: ["GodotEnetPeerTransport<TEnvelope>", "GodotEnetTransportOptions", "IGodotEnetPeerBackend", "GodotLanDiscovery<TBeacon>", "LanDiscoveryOptions", "LanDiscoveredRoom<TBeacon>", "LanAddressResolver", "IGodotUdpDiscoveryBackend"]
difficulty: "intermediate"
---

# Godot ENet and LAN discovery {#overview}

Building multiplayer directly on Godot's `SceneTree.Multiplayer` tends to surface two headaches quickly. First, `[Rpc]` methods and node paths tightly couple networking to your scene hierarchy, making pure-C# simulation testing or adding a second transport like Steam painful. Second, players sitting on the same living-room Wi-Fi hate typing `192.168.31.104:7788` by hand—yet naive UDP broadcast code breaks or throws whenever a firewall, campus router, or virtual network adapter gets in the way.

`GeWuYou.GFramework.Godot.Networking` solves both cleanly: `GodotEnetPeerTransport<TEnvelope>` wraps an isolated `ENetMultiplayerPeer` behind `IPeerTransport<TEnvelope>` without touching `SceneTree.Multiplayer`, and `GodotLanDiscovery<TBeacon>` provides zero-config UDP LAN room discovery over any `IPacketCodec<TBeacon>`.

```bash
dotnet add package GeWuYou.GFramework.Godot.Networking
```

## When to use (and when not to) {#when-to-use}

- **Good fit**:
  - Godot 4 (.NET 10) games supporting LAN play, direct IP connect, or a dual "LAN + Steam" multiplayer menu;
  - Projects sharing one envelope schema and codec across [host seat authority](./authority.md), `InMemoryPeerTransportHub<TEnvelope>`, and Godot ENet;
  - Teams wanting to unit-test ENet and UDP discovery logic without launching Godot by injecting `IGodotEnetPeerBackend` or `IGodotUdpDiscoveryBackend`.
- **Not the right fit**:
  - Internet co-op across home NAT routers without manual port forwarding (use [Steam networking, lobbies, and platform services](./steam.md) instead);
  - Small prototypes that intentionally rely on Godot's built-in `MultiplayerSynchronizer` and `MultiplayerSpawner`.

## Isolated ENet peer transport {#enet-transport}

`GodotEnetPeerTransport<TEnvelope>` creates and owns a private `ENetMultiplayerPeer` and bakes in the runtime safeguards real multiplayer games need:

- **Never mutates `SceneTree.Multiplayer`**: Your scene tree's global multiplayer API remains untouched.
- **Automatic MTU reliable upgrade**: Unreliable packets (`reliable: false`) whose encoded payload exceeds `ReliableUpgradeThresholdBytes` (default `1200` bytes) automatically upgrade to reliable ordered delivery to avoid UDP fragmentation loss.
- **Per-poll packet cap**: `MaxPacketsPerPoll` (default `256`; set `0` to disable) bounds how many inbound packets are dispatched per `Poll`, preventing frame spikes and packet floods.
- **Disconnect packet draining**: On a client disconnect frame, queued inbound packets are drained into `MessageReceived` before `Disconnected` fires so final host termination notices are never swallowed. On the host, `DisconnectPeerAfterFlush(peerId)` flushes queued reliable packets before closing the peer.
- **Dynamic lobby capacity**: The underlying ENet server allocates slots for `GodotEnetTransportOptions.MaxSupportedClients` (default `32`), so you can raise or lower the active cap anytime via `SetMaxClients(int)` without recreating the socket.

| `GodotEnetTransportOptions` property | Default | Purpose |
| --- | --- | --- |
| `ConnectTimeoutSeconds` | `8.0` | Client connection timeout in seconds (accumulated via `Poll(delta)`) |
| `ReliableUpgradeThresholdBytes` | `1200` | Byte threshold above which unreliable packets upgrade to reliable ordered |
| `ChannelCount` / `ReliableChannel` / `UnreliableChannel` | `2` / `0` / `1` | Total ENet channels and channel indices for reliable vs unreliable ordered traffic |
| `MaxSupportedClients` | `32` | Pre-allocated ENet server capacity enabling live `SetMaxClients` updates |
| `MaxPacketsPerPoll` | `256` | Maximum inbound packets dispatched per `Poll` (`0` = unlimited) |

Here is a practical Godot 4 bridge node covering hosting, joining, per-frame polling, event subscriptions, and cleanup:

```csharp
using GFramework.Godot.Networking.Enet;
using GFramework.Networking.Abstractions.Transport;
using Godot;

public partial class LanSessionNode : Node
{
    private GodotEnetPeerTransport<SessionEnvelope>? _transport;

    public bool StartHosting(IPacketCodec<SessionEnvelope> codec, int port = 7788, int maxClients = 3)
    {
        DisposeTransport();
        var transport = CreateTransport(codec);

        Error error = transport.StartHost(port, maxClients);
        if (error != Error.Ok)
        {
            GD.PushWarning($"Failed to start ENet host on port {port}: {error}");
            transport.Dispose();
            return false;
        }

        _transport = transport;
        return true;
    }

    public bool JoinHost(IPacketCodec<SessionEnvelope> codec, string hostAddress, int port = 7788)
    {
        DisposeTransport();
        var transport = CreateTransport(codec);

        Error error = transport.JoinHost(hostAddress, port);
        if (error != Error.Ok)
        {
            GD.PushWarning($"Failed to join ENet host {hostAddress}:{port}: {error}");
            transport.Dispose();
            return false;
        }

        _transport = transport;
        return true;
    }

    public override void _Process(double delta)
    {
        _transport?.Poll(delta);
    }

    public override void _ExitTree()
    {
        DisposeTransport();
    }

    private GodotEnetPeerTransport<SessionEnvelope> CreateTransport(IPacketCodec<SessionEnvelope> codec)
    {
        var transport = new GodotEnetPeerTransport<SessionEnvelope>(
            codec,
            new GodotEnetTransportOptions
            {
                ConnectTimeoutSeconds = 8.0,
                ReliableUpgradeThresholdBytes = 1200,
                MaxPacketsPerPoll = 256
            });

        transport.PeerConnected += (_, e) => GD.Print($"Peer connected: {e.PeerId}");
        transport.MessageReceived += (_, e) => HandleEnvelope(e.SenderPeerId, e.Envelope);
        transport.Disconnected += (_, e) => GD.Print($"Disconnected: {e.Reason} ({e.Detail.Key})");
        transport.PacketSendFailed += (_, e) =>
            GD.PushWarning($"Packet send failed: peer={e.TargetPeerId} error={e.ErrorCode}");
        return transport;
    }

    private void HandleEnvelope(int senderPeerId, SessionEnvelope envelope)
    {
        // Resolve the authoritative seat via HostSeatAuthority.TryGetSeatForPeer before dispatching
    }

    private void DisposeTransport()
    {
        _transport?.Dispose();
        _transport = null;
    }
}

public sealed record SessionEnvelope(string Kind, long Tick);
```

## LAN UDP beacon discovery {#lan-discovery}

Asking players to read IP addresses aloud slows down every LAN session. `GFramework.Godot.Networking.Lan` provides the generic `GodotLanDiscovery<TBeacon>` (constrained to `where TBeacon : class`), reusing any `IPacketCodec<TBeacon>` (such as `JsonPacketCodec<TBeacon>`) to broadcast and decode room beacons:

```mermaid
sequenceDiagram
    participant Host as "Host GodotLanDiscovery"
    participant LAN as "LAN UDP Broadcast (Port 7789)"
    participant Client as "Client GodotLanDiscovery"

    loop Every BroadcastIntervalSeconds (default 1.5s)
        Host->>LAN: "Magic prefix + IPacketCodec-encoded beacon"
        LAN->>Client: "UDP datagram (with sender IP)"
        Client->>Client: "Validate magic & decode; update ActiveRooms by RoomKey"
        Client-->>Client: "Raise RoomsChanged when the room list changes"
    end
    Note over Client: "Silent rooms expire automatically after RoomTimeoutSeconds (default 4.5s)"
```

- **Host broadcasting**: Call `StartHostBroadcast(beaconProvider)` to send fresh magic-prefixed UDP frames every `BroadcastIntervalSeconds` (default `1.5s`) to `BroadcastAddress` (`255.255.255.255`) on `Port` (`7789`), prefixed with a 2-byte big-endian length and `ProtocolMagic` (default `"GFRAMEWORK_LAN_V1"`).
- **Client listening**: Call `StartClientListen(roomKeySelector)` to receive beacons, deduplicate them with `roomKeySelector(senderIp, beacon)` (defaults to `senderIp`), maintain a bounded `ActiveRooms` snapshot (`MaxDiscoveredRooms`, default `64`, entries of `LanDiscoveredRoom<TBeacon>` with `RoomKey`, `HostIp`, `Beacon`, `LastSeenSeconds`), expire silent hosts after `RoomTimeoutSeconds` (default `4.5s`), and emit `RoomsChanged`.
- **Smart local IPv4 ranking**: When displaying the host's LAN IP in UI, call `discovery.GetPreferredLanIpv4Addresses()` or `LanAddressResolver.SelectPreferredIpv4Addresses(rawAddresses)`. It filters out IPv6, loopback (`127.*`), and link-local (`169.254.*`) addresses, ranking `192.168.*` > `10.*` > `172.16–31.*`, with a `127.0.0.1` fallback if no private LAN interface exists.
- **Silent fallback**: If OS policy blocks broadcast, the UDP port is busy, or `LanDiscoveryOptions.Disabled = true` (useful in headless CI), `StartHostBroadcast` and `StartClientListen` return `false` quietly without breaking manual IP direct connect.

```csharp
using System.Text.Json.Serialization;
using GFramework.Godot.Networking.Lan;
using GFramework.Networking.Codec;
using Godot;

public partial class LanLobbyBrowserNode : Node
{
    private GodotLanDiscovery<LanRoomBeacon>? _discovery;

    public void InitializeDiscovery()
    {
        var beaconCodec = new JsonPacketCodec<LanRoomBeacon>(
            LanBeaconJsonContext.Default.LanRoomBeacon,
            maxPayloadBytes: 2048);

        _discovery = new GodotLanDiscovery<LanRoomBeacon>(
            beaconCodec,
            new LanDiscoveryOptions
            {
                Port = 7789,
                ProtocolMagic = "MYGAME_LAN_V1",
                BroadcastIntervalSeconds = 1.5,
                RoomTimeoutSeconds = 4.5
            });

        _discovery.RoomsChanged += (_, _) =>
        {
            foreach (var room in _discovery.ActiveRooms)
            {
                GD.Print($"{room.Beacon.RoomName} ({room.HostIp}:{room.Beacon.GamePort}) " +
                         $"{room.Beacon.CurrentPlayers}/{room.Beacon.MaxPlayers}");
            }
        };
    }

    public bool BeginAdvertising(string roomName, int gamePort, int currentPlayers, int maxPlayers)
    {
        if (_discovery is null)
        {
            return false;
        }

        // Display the best local LAN IP to the host player
        var preferredIps = _discovery.GetPreferredLanIpv4Addresses();
        GD.Print($"Preferred LAN IP: {preferredIps[0]}");

        return _discovery.StartHostBroadcast(() => new LanRoomBeacon(
            roomName,
            gamePort,
            currentPlayers,
            maxPlayers));
    }

    public bool BeginScanning()
    {
        // Key by "IP:GamePort" so multiple local dev hosts on different ports can coexist
        return _discovery?.StartClientListen((ip, beacon) => $"{ip}:{beacon.GamePort}") ?? false;
    }

    public override void _Process(double delta)
    {
        _discovery?.Poll(delta);
    }

    public override void _ExitTree()
    {
        _discovery?.Dispose();
        _discovery = null;
    }
}

public sealed record LanRoomBeacon(string RoomName, int GamePort, int CurrentPlayers, int MaxPlayers);

[JsonSerializable(typeof(LanRoomBeacon))]
internal partial class LanBeaconJsonContext : JsonSerializerContext;
```

## Polling and main-thread lifecycle {#polling-lifecycle}

Both `GodotEnetPeerTransport<TEnvelope>` and `GodotLanDiscovery<TBeacon>` are designed for Godot's main-thread loop and are **not thread-safe**:

- **Keep all calls on one thread**: Execute `StartHost`, `JoinHost`, `Poll`, `Send` / `TrySend`, `Close`, and `Dispose` on the same owning thread (normally Godot's main thread).
- **Prefer `_Process` over `_PhysicsProcess` for polling**: Calling `Poll(delta)` in `_Process` keeps inbound latency low and advances `ConnectTimeoutSeconds` and LAN room expiration in wall-clock time. If your simulation runs at a fixed timestep, queue decoded commands and consume them in `_PhysicsProcess`.
- **Know `Close()` vs `Dispose()`**: Call `Close()` when a client disconnects and may still retry via `PeerReconnectCoordinator` and `TryReconnect()` (it closes the active socket while preserving `EndpointAddress` and `EndpointPort`). Call `Dispose()` when permanently leaving multiplayer or inside `_ExitTree()`.

::: warning Do not attach to `SceneTree.Multiplayer`
`GodotEnetPeerTransport<TEnvelope>` assumes exclusive ownership of its internal `ENetMultiplayerPeer`. Attaching it to `GetTree().Multiplayer` or mutating global multiplayer state alongside it will cause undefined connection lifecycle behavior.
:::

## Common pitfalls {#common-pitfalls}

- **Declaring `TBeacon` as a `struct`**: `GodotLanDiscovery<TBeacon>` requires `where TBeacon : class`. Use a `sealed record` or reference type for your room beacon.
- **Assuming `StartClientListen()` always succeeds**: Restrictive routers, firewalls, or a second local client holding port `7789` will cause `StartClientListen()` to return `false`. Always keep a manual IP + port entry available as fallback.
- **Leaving `ProtocolMagic` at the default string**: Change `LanDiscoveryOptions.ProtocolMagic` to an app- and version-specific identifier (e.g. `"MYGAME_LAN_V1"`) so multiple GFramework prototypes on the same LAN do not discover each other's rooms.
- **Forgetting `Dispose()` in `_ExitTree()`**: Leaving an active `GodotEnetPeerTransport` or `GodotLanDiscovery` undisposed can keep UDP ports bound after a scene transition, causing the next host attempt to fail with a bind error.

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "Host seat authority, codecs, and state sync", "description": "Layer seat authorization, reconnect grace windows, rate limiting, and compressed snapshots over ENet.", "href": "/networking/authority", "badge": "Core"},
  {"title": "Steam networking, lobbies, and platform services", "description": "Add Steamworks friend invites and Valve SDR relay transport without changing your gameplay protocol.", "href": "/networking/steam", "badge": "Steam"},
  {"title": "Networking overview", "description": "Return to the overview page to compare transport trade-offs.", "href": "/networking/index", "badge": "Overview"},
  {"title": "Multiplayer synchronization guide", "description": "Review full architecture layering and the protocol security checklist.", "href": "/best-practices/multiplayer", "badge": "Architecture"}
]' />
