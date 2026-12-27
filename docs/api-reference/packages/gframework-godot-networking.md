---
title: "GFramework.Godot.Networking API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Godot.Networking."
packages:
  - "GeWuYou.GFramework.Godot.Networking"
doc_type: "reference"
generated: true
---

# GFramework.Godot.Networking {#overview}

Standalone Godot ENet peer transport adapter for GFramework.Networking without mutating SceneTree multiplayer state.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Godot.Networking` |
| Assembly | `GFramework.Godot.Networking` |
| Target Frameworks | `net10.0` |
| Namespaces | 2 |
| Documented Types | 11 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-godot-networking) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Godot.Networking.Enet`](#ns-gframework-godot-networking-enet) | 5 |
| [`GFramework.Godot.Networking.Lan`](#ns-gframework-godot-networking-lan) | 6 |

## `GFramework.Godot.Networking.Enet` {#ns-gframework-godot-networking-enet}

### `GodotEnetPeerBackend` {#type-gframework-godot-networking-enet-godotenetpeerbackend}

`public sealed class GodotEnetPeerBackend`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotEnetPeerBackend()` | — |
| Method | `byte[] GetPacket()` | Inherited documentation. |
| Method | `Error CreateClient(string hostAddress, int port, int channelCount)` | Inherited documentation. |
| Method | `Error CreateServer(int port, int maxClients, int maxChannels)` | Inherited documentation. |
| Method | `Error PutPacket(int targetPeerId, byte[] payload, MultiplayerPeer.TransferModeEnum transferMode, int transferChannel)` | Inherited documentation. |
| Method | `int GetAvailablePacketCount()` | Inherited documentation. |
| Method | `int GetPacketPeer()` | Inherited documentation. |
| Method | `MultiplayerPeer.ConnectionStatus GetConnectionStatus()` | Inherited documentation. |
| Method | `void Close()` | Inherited documentation. |
| Method | `void DisconnectPeer(int peerId, bool force)` | Inherited documentation. |
| Method | `void DisconnectPeerLater(int peerId)` | Inherited documentation. |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void Poll()` | Inherited documentation. |
| Event | `event EventHandler<GodotEnetPeerEventArgs>? PeerConnected` | Inherited documentation. |
| Event | `event EventHandler<GodotEnetPeerEventArgs>? PeerDisconnected` | Inherited documentation. |

### `GodotEnetPeerEventArgs` {#type-gframework-godot-networking-enet-godotenetpeereventargs}

`public sealed class GodotEnetPeerEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotEnetPeerEventArgs(long peerId)` | — |
| Property | `long PeerId { get; }` | — |

### `GodotEnetPeerTransport<TEnvelope>` {#type-gframework-godot-networking-enet-godotenetpeertransport-1}

`public sealed class GodotEnetPeerTransport<TEnvelope>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotEnetPeerTransport(IPacketCodec<TEnvelope> codec, Func<IGodotEnetPeerBackend> backendFactory, GodotEnetTransportOptions? options)` | — |
| Constructor | `GodotEnetPeerTransport(IPacketCodec<TEnvelope> codec, GodotEnetTransportOptions? options)` | — |
| Property | `bool CanReconnect { get; }` | — |
| Property | `bool IsActive { get; }` | Inherited documentation. |
| Property | `bool IsConnected { get; }` | Inherited documentation. |
| Property | `bool IsConnecting { get; }` | — |
| Property | `bool IsHost { get; }` | Inherited documentation. |
| Property | `int EndpointPort { get; }` | Inherited documentation. |
| Property | `int MaxClients { get; }` | — |
| Property | `int? RemotePeerId { get; }` | Inherited documentation. |
| Property | `IReadOnlyCollection<int> ConnectedPeers { get; }` | Inherited documentation. |
| Property | `PeerConnectionState ConnectionState { get; }` | Inherited documentation. |
| Property | `string EndpointAddress { get; }` | Inherited documentation. |
| Method | `bool TryReconnect()` | Inherited documentation. |
| Method | `Error JoinHost(string hostAddress, int port)` | — |
| Method | `Error StartHost(int port, int maxClients)` | — |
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

### `GodotEnetTransportOptions` {#type-gframework-godot-networking-enet-godotenettransportoptions}

`public sealed class GodotEnetTransportOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotEnetTransportOptions()` | — |
| Property | `double ConnectTimeoutSeconds { get; init; }` | — |
| Property | `int ChannelCount { get; init; }` | — |
| Property | `int MaxPacketsPerPoll { get; init; }` | — |
| Property | `int MaxSupportedClients { get; init; }` | — |
| Property | `int ReliableChannel { get; init; }` | — |
| Property | `int ReliableUpgradeThresholdBytes { get; init; }` | — |
| Property | `int UnreliableChannel { get; init; }` | — |
| Property | `LocalizedMessage ConnectFailedDetail { get; init; }` | — |
| Property | `LocalizedMessage ConnectTimeoutDetail { get; init; }` | — |
| Property | `LocalizedMessage HostDisconnectedDetail { get; init; }` | — |
| Property | `LocalizedMessage PeerDisconnectedDetail { get; init; }` | — |

### `IGodotEnetPeerBackend` {#type-gframework-godot-networking-enet-igodotenetpeerbackend}

`public interface IGodotEnetPeerBackend`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `byte[] GetPacket()` | — |
| Method | `Error CreateClient(string hostAddress, int port, int channelCount)` | — |
| Method | `Error CreateServer(int port, int maxClients, int maxChannels)` | — |
| Method | `Error PutPacket(int targetPeerId, byte[] payload, MultiplayerPeer.TransferModeEnum transferMode, int transferChannel)` | — |
| Method | `int GetAvailablePacketCount()` | — |
| Method | `int GetPacketPeer()` | — |
| Method | `MultiplayerPeer.ConnectionStatus GetConnectionStatus()` | — |
| Method | `void Close()` | — |
| Method | `void DisconnectPeer(int peerId, bool force)` | — |
| Method | `void DisconnectPeerLater(int peerId)` | — |
| Method | `void Poll()` | — |
| Event | `event EventHandler<GodotEnetPeerEventArgs>? PeerConnected` | — |
| Event | `event EventHandler<GodotEnetPeerEventArgs>? PeerDisconnected` | — |

## `GFramework.Godot.Networking.Lan` {#ns-gframework-godot-networking-lan}

### `GodotLanDiscovery<TBeacon>` {#type-gframework-godot-networking-lan-godotlandiscovery-1}

`public sealed class GodotLanDiscovery<TBeacon>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLanDiscovery(IPacketCodec<TBeacon> codec, LanDiscoveryOptions? options, IEqualityComparer<TBeacon>? beaconComparer)` | — |
| Constructor | `GodotLanDiscovery(IPacketCodec<TBeacon> codec, LanDiscoveryOptions? options, IGodotUdpDiscoveryBackend backend, bool ownsBackend, IEqualityComparer<TBeacon>? beaconComparer)` | — |
| Property | `bool IsBroadcasting { get; }` | — |
| Property | `bool IsListening { get; }` | — |
| Property | `IReadOnlyList<LanDiscoveredRoom<TBeacon>> ActiveRooms { get; }` | — |
| Method | `bool StartClientListen(Func<string, TBeacon, string>? roomKeySelector)` | — |
| Method | `bool StartHostBroadcast(Func<TBeacon> beaconProvider)` | — |
| Method | `bool TryEncode(TBeacon? beacon, out byte[]? frame, out string? error)` | — |
| Method | `IReadOnlyList<string> GetPreferredLanIpv4Addresses()` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void Poll(double deltaSeconds)` | — |
| Method | `void Stop()` | — |
| Event | `event EventHandler? RoomsChanged` | — |

### `GodotUdpDiscoveryBackend` {#type-gframework-godot-networking-lan-godotudpdiscoverybackend}

`public sealed class GodotUdpDiscoveryBackend`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUdpDiscoveryBackend()` | — |
| Method | `bool TryOpenBroadcaster()` | Inherited documentation. |
| Method | `bool TryOpenListener(int port)` | Inherited documentation. |
| Method | `bool TryReceivePacket(out string senderIp, out byte[] payload)` | Inherited documentation. |
| Method | `bool TrySendPacket(string address, int port, byte[] payload)` | Inherited documentation. |
| Method | `IReadOnlyList<string> GetLocalAddresses()` | Inherited documentation. |
| Method | `void Close()` | Inherited documentation. |
| Method | `void Dispose()` | Inherited documentation. |

### `IGodotUdpDiscoveryBackend` {#type-gframework-godot-networking-lan-igodotudpdiscoverybackend}

`public interface IGodotUdpDiscoveryBackend`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryOpenBroadcaster()` | — |
| Method | `bool TryOpenListener(int port)` | — |
| Method | `bool TryReceivePacket(out string senderIp, out byte[] payload)` | — |
| Method | `bool TrySendPacket(string address, int port, byte[] payload)` | — |
| Method | `IReadOnlyList<string> GetLocalAddresses()` | — |
| Method | `void Close()` | — |

### `LanAddressResolver` {#type-gframework-godot-networking-lan-lanaddressresolver}

`public static class LanAddressResolver`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IReadOnlyList<string> SelectPreferredIpv4Addresses(IEnumerable<string> rawAddresses)` | — |

### `LanDiscoveredRoom<TBeacon>` {#type-gframework-godot-networking-lan-landiscoveredroom-1}

`public sealed class LanDiscoveredRoom<TBeacon>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LanDiscoveredRoom(string RoomKey, string HostIp, TBeacon Beacon, double LastSeenSeconds)` | — |
| Property | `double LastSeenSeconds { get; init; }` | — |
| Property | `string HostIp { get; init; }` | — |
| Property | `string RoomKey { get; init; }` | — |
| Property | `TBeacon Beacon { get; init; }` | — |

### `LanDiscoveryOptions` {#type-gframework-godot-networking-lan-landiscoveryoptions}

`public sealed class LanDiscoveryOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LanDiscoveryOptions()` | — |
| Property | `bool Disabled { get; set; }` | — |
| Property | `double BroadcastIntervalSeconds { get; set; }` | — |
| Property | `double RoomTimeoutSeconds { get; set; }` | — |
| Property | `int MaxDiscoveredRooms { get; set; }` | — |
| Property | `int MaxPacketBytes { get; set; }` | — |
| Property | `int MaxPacketsPerPoll { get; set; }` | — |
| Property | `int Port { get; set; }` | — |
| Property | `string BroadcastAddress { get; set; }` | — |
| Property | `string ProtocolMagic { get; set; }` | — |
| Method | `void Validate()` | — |
