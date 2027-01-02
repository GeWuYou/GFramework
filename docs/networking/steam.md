---
title: "Steam networking, lobbies, and platform services"
description: "Integrate engine-independent Steamworks SDR peer transport, lobby member events and chat, Steam Cloud storage, stats and achievements, SDR readiness checks, and non-destructive Rich Presence."
packages: ["GeWuYou.GFramework.Networking.Steam", "GeWuYou.GFramework.Networking", "GeWuYou.GFramework.Networking.Abstractions"]
host: ".NET 10; Godot 4.8 (.NET 10)"
key_apis: ["ISteamPlatform", "SteamworksPlatform", "NullSteamPlatform", "LoopbackSteamPlatform", "SteamworksNativeResolver", "SteamPeerTransport<TEnvelope>", "SteamPeerTransportOptions", "IPeerTransportDiagnostics", "SteamworksSocketsBackend", "SteamLobbyVisibility", "ISteamRemoteStorage", "SteamCloudStorage", "SteamRelayNetworkStatus", "SteamRelayNetworkHelper", "SteamRichPresenceHelper", "ISteamLeaderboardClient", "SteamworksLeaderboardClient", "InMemorySteamLeaderboardClient", "ISteamUgcClient", "SteamworksUgcClient", "LoopbackDirectoryUgcClient", "PooledBinaryWriter", "BinarySpanReader"]
difficulty: "advanced"
---

# Steam networking, lobbies, and platform services {#overview}

Shipping a multiplayer game on Steam brings a long list of non-gameplay blockers: players sit behind layered home NATs and will never configure port forwarding; friends expect "Join Game" in their Steam overlay to work out of the box; a misplaced `steam_api` native binary on Windows, Linux, or macOS crashes during static initialization; and CI runners do not have a logged-in Steam client, making automated multiplayer testing feel impossible.

`GeWuYou.GFramework.Networking.Steam` packages the entire Steam stack into a **zero-`GodotSharp`**, pure .NET library (`net10.0`). It drives real Steamworks SDK features (Valve SDR relays, lobbies, lobby chat, Steam Cloud, stats/achievements, and Rich Presence) behind `ISteamPlatform`, alongside a matching `LoopbackSteamPlatform` that runs the exact same transport and lobby flows over local TCP without a Steam client.

```bash
dotnet add package GeWuYou.GFramework.Networking.Steam
```

## When to use (and when not to) {#when-to-use}

- **Good fit**:
  - Steam co-op or PvP games that want Valve SDR (Steam Datagram Relay) NAT traversal and DDoS protection without operating your own relay servers;
  - Projects sharing a single `IPeerTransport<TEnvelope>` protocol across LAN ENet and Steam;
  - Even single-player Steam titles that want `SteamCloudStorage` (implementing `IStorage`), read/write stats & achievements, DLC checks, or safe `steam_display` Rich Presence.
- **Not the right fit**:
  - Non-Steam-only builds (mobile, web, or standalone stores with no Steam integration);
  - Local-only LAN play (use [Godot ENet and LAN discovery](./enet-lan.md) directly).

## Platform runtimes and native library loading {#platform-runtime}

Three implementations of `ISteamPlatform` let you switch smoothly between production, automated tests, and non-Steam builds:

| Implementation | Namespace | `DiagnosticsMode` | Purpose |
| --- | --- | --- | --- |
| `SteamworksPlatform` | `GFramework.Networking.Steam.Lobby` | `"native"` (ready) / `"disabled"` | Production Steamworks runtime over `Steamworks.NET.AnyCPU` |
| `LoopbackSteamPlatform` | `GFramework.Networking.Steam.Loopback` | `"mock"` | Zero-client single- or multi-process multiplayer tests over local TCP loopback + shared coordination directory |
| `NullSteamPlatform` | `GFramework.Networking.Steam.Lobby` | `"disabled"` | Safe no-op fallback for non-Steam builds, offline mode, or unit tests |

### Safe cross-platform native library loading (`SteamworksNativeResolver`) {#native-resolver}

`Steamworks.NET.AnyCPU` registers its own `NativeLibrary.SetDllImportResolver` inside `Steamworks.NativeMethods`'s static constructor. If host code claims the assembly's resolver slot first, .NET throws a `TypeInitializationException`.

`SteamworksNativeResolver` avoids that collision by enforcing a strict startup order: it preloads the platform `steam_api` library for the current RID (`win-x64`, `linux-x64`, `osx-arm64`, etc.) from registered search roots, triggers `Steamworks.NativeMethods`'s static constructor, and installs a fallback resolver only if the slot is still free:

- Call `SteamworksNativeResolver.VerifyNativeBindingsLoadable(additionalSearchRoots)` at startup or in headless CI to confirm native P/Invoke bindings load cleanly (no running Steam client required);
- After calling `platform.Initialize()`, inspect `platform.InitFailureKind` whenever `platform.IsAvailable` is `false` (`NotRunning`, `VersionMismatch`, `RestartRequired`, `NativeLoadFailed`, or `Failed`) and display `platform.StatusNotice` (`LocalizedMessage`) directly in UI.

```csharp
using System;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Loopback;
using GFramework.Networking.Steam.Native;

public static class SteamBootstrap
{
    public static ISteamPlatform CreatePlatform(bool useLoopbackForTests, string? mockDir = null)
    {
        if (useLoopbackForTests)
        {
            var mockPlatform = new LoopbackSteamPlatform(new LoopbackSteamOptions
            {
                MockDirectory = mockDir,
                PersonaName = "HostTester",
                SimulatedGameLanguage = "english"
            });
            mockPlatform.Initialize();
            return mockPlatform;
        }

        // Verify cross-platform native steam_api binaries load (no Steam client required)
        SteamworksNativeResolver.VerifyNativeBindingsLoadable();

        var platform = new SteamworksPlatform(new SteamPlatformOptions
        {
            MaxLobbyMembers = 4,
            LobbyOperationTimeout = TimeSpan.FromSeconds(10),
            Log = message => Console.WriteLine(message)
        });

        platform.Initialize();
        if (!platform.IsAvailable)
        {
            Console.WriteLine(
                $"Steam unavailable: kind={platform.InitFailureKind}, detail={platform.InitFailureDetail}");
        }

        return platform;
    }
}
```

## Steam lobbies, member events, and chat {#lobbies-and-chat}

`ISteamPlatform` exposes lobby creation, joining, filtered discovery, friend invites, live member updates, and lobby chat through one consistent API:

- **Three visibility modes (`SteamLobbyVisibility`)**:
  - `FriendsOnly`: visible to Steam friends or joinable by invite / 64-bit lobby ID;
  - `Public`: discoverable via `RequestPublicLobbiesAsync(SteamLobbyQueryOptions)` using string metadata filters;
  - `Private`: invite-only (hidden from both public searches and friend browsing; joinable only via invite or explicit lobby ID).
- **Two-phase public lobby publishing**: Use `SteamPlatformLobbyExtensions.CreateAndPublishPublicLobbyAsync` when opening a public room. It creates the lobby privately, writes all required metadata (game ID, protocol version, map), and only then flips visibility to `SteamLobbyVisibility.Public` and marks it joinable—preventing random players from joining half-initialized lobbies.
- **Live member events and lobby chat**:
  - Subscribe to `LobbyMemberStateChanged` (`SteamLobbyMemberStateChangedEventArgs`: `LobbyId`, `MemberSteamId`, `ActingSteamId`, and `[Flags]` enum `SteamLobbyMemberStateChange`: `Entered`, `Left`, `Disconnected`, `Kicked`, `Banned`);
  - Subscribe to `LobbyChatMessageReceived` (`SteamLobbyChatMessageEventArgs`: `LobbyId`, `SenderSteamId`, `Message`, `RawPayload`, `ChatMessageId`) and send UTF-8 chat messages with `SendLobbyChatMessageAsync(lobbyId, message)`;
  - Query live membership with `IsLobbyMember(lobbyId, steamId)`, open the Steam invite overlay via `OpenInviteOverlay(lobbyId)`, and handle friend invites through `LobbyJoinRequested`.

```csharp
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GFramework.Networking.Steam.Lobby;

public static class SteamLobbySession
{
    public static async Task<ulong?> HostPrivateLobbyAndGreetAsync(ISteamPlatform platform)
    {
        platform.LobbyMemberStateChanged += (_, e) =>
            Console.WriteLine($"Lobby {e.LobbyId}: member {e.MemberSteamId} changed ({e.StateChange})");

        platform.LobbyChatMessageReceived += (_, e) =>
            Console.WriteLine($"[Chat] {e.SenderSteamId}: {e.Message}");

        // Pump RunCallbacks() while awaiting any async Steam lobby task
        var createTask = platform.CreateLobbyAsync(
            maxMembers: 4,
            SteamLobbyVisibility.Private,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["game"] = "coop_demo",
                ["proto"] = "1"
            });

        while (!createTask.IsCompleted)
        {
            platform.RunCallbacks();
            await Task.Delay(16);
        }

        var result = await createTask;
        if (!result.Success || result.Lobby is not { } lobby)
        {
            return null;
        }

        var sendTask = platform.SendLobbyChatMessageAsync(lobby.LobbyId, "Room ready!");
        while (!sendTask.IsCompleted)
        {
            platform.RunCallbacks();
            await Task.Delay(16);
        }

        _ = await sendTask;
        return lobby.LobbyId;
    }
}
```

## SDR peer transport and relay readiness {#sdr-transport}

When Steamworks starts up, Valve SDR needs a moment to download relay network configuration and measure ping to nearby PoPs. If you dial a peer immediately at boot before SDR finishes warming up, slow routes can exhaust your client connect timeout.

```mermaid
flowchart LR
    Init["platform.Initialize()"] --> Warmup["EnsureRelayNetworkAccess() / WaitForRelayNetworkReadyAsync()"]
    Warmup --> Lobby["CreateLobbyAsync / JoinLobbyAsync"]
    Lobby --> Transport["CreateHostTransport / CreateClientTransport"]
    Transport --> Backend["SteamworksSocketsBackend (prod) or LoopbackSteamSocketsBackend (mock)"]
    Backend --> Loop["Per-frame RunCallbacks() + transport.Poll(delta)"]
```

### Warming up and checking SDR readiness {#sdr-readiness}

- Call `platform.EnsureRelayNetworkAccess()` as early as your multiplayer menu loads to begin SDR initialization in the background;
- Inspect `platform.GetRelayNetworkStatus()` anytime to read `SteamRelayNetworkStatus` (`Availability`, `NetworkConfigAvailability`, `AnyRelayAvailability`, `IsPingMeasurementInProgress`, `IsReady`, `IsTerminalFailure`);
- Or await `SteamRelayNetworkHelper.WaitForRelayNetworkReadyAsync(platform, timeout, pollInterval, pumpCallbacks, cancellationToken)` until SDR is ready, hits a terminal failure, or times out. Pass `pumpCallbacks: true` when awaiting from your Steam owning thread.

### `SteamPeerTransport<TEnvelope>` and `SteamworksSocketsBackend` {#peer-transport}

Create transports via `platform.CreateHostTransport(codec, lobbyId, maxClients, options)` or `CreateClientTransport(codec, lobbyId, hostSteamId, options)` (backed by `SteamworksSocketsBackend` in production and `LoopbackSteamSocketsBackend` in loopback mode):

- **`Close()` vs `Dispose()`**: `Close()` closes active sockets only while **preserving the client reconnect target and Steam lobby membership**, which is essential for mid-match reconnect grace windows. Calling `Dispose()` permanently tears down the transport, leaves the associated lobby, and disposes the backend.
- **Reconnect superseding**: If the same remote SteamID reconnects before the host notices the old socket timed out, the host evicts the stale pending/connected handle with code `1004` / `superseded_by_reconnect` *before* checking `maxClients` (firing `PeerDisconnected` and `Disconnected` if it was connected). Full lobbies will not falsely reject returning players with `1001` / `room_full`.
- **Valve SDR socket tuning**: Configure optional `SteamPeerTransportOptions` fields—`SendBufferSizeBytes`, `SendRateMinBytesPerSecond`, `SendRateMaxBytesPerSecond`, `TimeoutInitialMs`, `TimeoutConnectedMs`, `MaxPacketsPerPoll` (default `256`), and `MaxDeferredInboundPacketsPerPeer` (default `512`, disconnecting peers that overflow the deferred inbound buffer).
- **Live diagnostics and SteamID lookup**:
  - `SteamPeerTransport<TEnvelope>` implements `IPeerTransportDiagnostics`: call `TryCapturePeerDiagnostics(peerId, out PeerTransportDiagnosticsSnapshot)` or `CaptureTransportDiagnostics()` for engine-independent RTT, EWMA jitter, packet loss ratio, send queue depth, pending send bytes, throughput, and heartbeat/packet timestamps;
  - `TryGetPeerDiagnostics(peerId, out SteamConnectionDiagnostics diagnostics)` continues to report raw Steam SDR queue and quality metrics;
  - `TryGetPeerSteamId(peerId, out ulong steamId)` returns the connected peer's non-zero 64-bit SteamID (pass a remote `peerId` on host, or `NetworkingConstants.HostPeerId` on client; returns `false` and `0` for pending, disconnected, evicted, or unknown peers);
  - Send rejections surface mapped error codes (such as `steam_limit_exceeded`) on `PacketSendFailed`, and disconnects expose optional `TransportErrorCode` and `DiagnosticReason` fields on `Disconnected` and `PeerDisconnected`.

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Networking.Abstractions.Transport;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Transport;

public static class SteamTransportExample
{
    public static async Task<SteamPeerTransport<TEnvelope>?> StartSdrHostAsync<TEnvelope>(
        ISteamPlatform platform,
        IPacketCodec<TEnvelope> codec,
        ulong lobbyId,
        CancellationToken ct)
    {
        // Wait for SDR readiness on the Steam owning thread (pumpCallbacks pumps RunCallbacks automatically)
        var relayStatus = await platform.WaitForRelayNetworkReadyAsync(
            timeout: TimeSpan.FromSeconds(10),
            pumpCallbacks: true,
            cancellationToken: ct);

        if (!relayStatus.IsReady)
        {
            Console.WriteLine($"SDR not ready: {relayStatus.Availability} ({relayStatus.DebugMessage})");
        }

        var options = new SteamPeerTransportOptions
        {
            // When raising TimeoutInitialMs, also raise ConnectTimeoutSeconds (default 12s) on clients
            ConnectTimeoutSeconds = 20.0,
            TimeoutInitialMs = 20_000,
            TimeoutConnectedMs = 30_000,
            SendBufferSizeBytes = 2 * 1024 * 1024
        };

        var transport = platform.CreateHostTransport(codec, lobbyId, maxClients: 3, options: options);

        transport.PeerConnected += (_, e) =>
        {
            if (transport.TryGetPeerSteamId(e.PeerId, out var steamId))
            {
                Console.WriteLine($"Peer {e.PeerId} connected (SteamID={steamId})");
            }
        };

        transport.PeerDisconnected += (_, e) =>
        {
            Console.WriteLine(
                $"Peer {e.PeerId} left: reason={e.Reason} code={e.TransportErrorCode} diag={e.DiagnosticReason}");
        };

        return transport;
    }
}
```

## Steam Cloud remote storage {#cloud-storage}

`ISteamPlatform.RemoteStorage` exposes `ISteamRemoteStorage` uniformly across all three runtimes (`SteamworksRemoteStorage`, `InMemorySteamRemoteStorage`, and `NullSteamRemoteStorage`), supporting byte I/O, file listing (`ListFiles()` returning `SteamCloudFileInfo`), and quota checks (`TryGetQuota(out SteamCloudQuota)`).

If your game already uses GFramework's `IStorage` save layer (see [Storage](../game/storage.md)), wrap `platform.RemoteStorage` in `SteamCloudStorage` to drop Steam Cloud straight into your save pipeline:

- Reading and writing `byte[]` or `string` requires no serializer; inject an `ISerializer` for typed save DTOs;
- An optional `keyPrefix` (such as `"saves"`) scopes cloud keys cleanly, and every path passes strict traversal validation (rejecting `..`, `.`, and drive/scheme colons `:`).

```csharp
using System;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Networking.Steam.Lobby;
using GFramework.Networking.Steam.Storage;

public sealed class CloudSaveBridge
{
    private readonly SteamCloudStorage _cloud;

    public CloudSaveBridge(ISteamPlatform platform, ISerializer serializer)
    {
        _cloud = new SteamCloudStorage(platform.RemoteStorage, serializer, keyPrefix: "saves");
    }

    public void SaveProfile<TProfile>(string slotName, TProfile profile)
    {
        if (_cloud.RemoteStorage.TryGetQuota(out var quota))
        {
            Console.WriteLine($"Steam Cloud available: {quota.AvailableBytes}/{quota.TotalBytes} bytes");
        }

        _cloud.Write($"{slotName}.json", profile);
    }

    public TProfile LoadProfile<TProfile>(string slotName, TProfile fallback)
    {
        return _cloud.Read($"{slotName}.json", fallback);
    }
}
```

## Stats, achievements, language, and non-destructive Rich Presence {#stats-achievements-presence}

`ISteamPlatform` also unifies the platform features most Steam titles need—and all of them work identically on `LoopbackSteamPlatform` for automated tests:

- **Read/write stats and achievements**:
  - Stats: `SetStat(string statName, int value, bool storeStats = true)`, `SetStat(string statName, float value, bool storeStats = true)`, `TryGetStat(string statName, out int value)`, and `TryGetStat(string statName, out float value)`;
  - Achievements: `UnlockAchievement(string achievementId)`, `SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)`, `GetAchievement(string achievementId, out bool achieved)`, `ClearAchievement(string achievementId, bool storeStats = true)` (handy for QA/reset flows), and `IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress)` to pop Steam's native progress toast.
- **Language, DLC ownership, and store overlay**: `GetCurrentGameLanguage()` (e.g. `"english"`, `"schinese"`), `IsSubscribedApp(uint appId)`, and `OpenStoreOverlay(uint appId)`.
- **Non-destructive `steam_display` Rich Presence (`SteamRichPresenceHelper`)**: Steam's "Join Game" friend button relies on the lobby `connect` Rich Presence key. Calling Steam's raw `ClearRichPresence()` wipes `connect` and silently breaks friend joins. `SteamRichPresenceHelper` (built on `SetRichPresenceKey`, `SetRichPresenceDisplay`, and `ClearRichPresenceKeys`) tracks only the display token and template keys it owns and **never overwrites or clears `connect` or unrelated keys**.

```csharp
using System;
using System.Collections.Generic;
using GFramework.Networking.Steam.Lobby;

public sealed class SteamProfileService
{
    private readonly ISteamPlatform _platform;
    private readonly SteamRichPresenceHelper _richPresence;

    public SteamProfileService(ISteamPlatform platform)
    {
        _platform = platform;
        _richPresence = new SteamRichPresenceHelper(platform);
    }

    public void RecordBossVictory(string mapId, int wave)
    {
        var wins = _platform.TryGetStat("stat_boss_wins", out int current) ? current + 1 : 1;
        _platform.SetStat("stat_boss_wins", wins, storeStats: true);

        if (_platform.GetAchievement("ach_slay_10_bosses", out var unlocked) && !unlocked)
        {
            if (wins >= 10)
            {
                _platform.UnlockAchievement("ach_slay_10_bosses");
            }
            else
            {
                _platform.IndicateAchievementProgress("ach_slay_10_bosses", (uint)wins, maxProgress: 10);
            }
        }

        // Updates steam_display and custom tokens without disturbing the lobby connect key
        _richPresence.SetDisplay(
            "#Status_InCombat",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["map"] = mapId,
                ["wave"] = wave.ToString()
            });
    }

    public void ReturnToMainMenu()
    {
        // Clears only tokens written by this helper; preserves connect and external keys
        _richPresence.ClearDisplay();
    }
}
```

## Steam Leaderboards (`ISteamLeaderboardClient`) {#leaderboards}

Access Steam leaderboards uniformly through `ISteamPlatform.Leaderboards` (`SteamworksLeaderboardClient` in production, `InMemorySteamLeaderboardClient` in `LoopbackSteamPlatform`, and `NullSteamLeaderboardClient` in `NullSteamPlatform`):

```csharp
using GFramework.Networking.Steam.Leaderboards;

var upload = await platform.Leaderboards.UploadScoreAsync(
    new SteamLeaderboardUploadRequest("daily_challenge", Score: 12500, SteamLeaderboardUploadMethod.KeepBest));

var entries = await platform.Leaderboards.QueryEntriesAsync(
    new SteamLeaderboardQueryRequest("daily_challenge", SteamLeaderboardQueryScope.Global, RangeStart: 1, RangeEnd: 10));
```

- **Default implementation**: `ISteamPlatform.Leaderboards` ships with a default interface implementation returning `NullSteamLeaderboardClient.Instance` so custom `ISteamPlatform` implementations do not have to implement leaderboards unless needed.

## Steam Workshop / UGC (`ISteamUgcClient`) {#ugc}

Access Steam Workshop subscriptions, install metadata, and safe content-directory reading uniformly through `ISteamPlatform.Ugc` (`SteamworksUgcClient` in production, `LoopbackDirectoryUgcClient` in `LoopbackSteamPlatform`, and `NullSteamUgcClient` in `NullSteamPlatform`):

- **Safe offline degradation**: When Steamworks is uninitialized or unavailable, `SteamworksUgcClient` returns empty lists and structured `SteamUgcFailureKind.Unavailable` results without crashing.
- **Zero-Steam local loopback (`LoopbackDirectoryUgcClient`)**: Maps each workshop item to `<RootDirectory>/<PublishedFileId>/`, supports `SeedItem(...)` and plain item folders for CI and offline testing, and enforces strict path traversal and symlink containment checks on `ListContentFiles` and `ReadContentFile`.

```csharp
using GFramework.Networking.Steam.Ugc;

var subscribedIds = platform.Ugc.GetSubscribedItemIds();
if (subscribedIds.Count > 0 && platform.Ugc.TryGetItemInstallInfo(subscribedIds[0], out var info))
{
    var files = platform.Ugc.ListContentFiles(info.PublishedFileId);
    var manifest = platform.Ugc.ReadContentFile(info.PublishedFileId, "manifest.json");
}
```

## Zero-GC Pooled Binary Codec {#binary-codec}

For high-frequency state sync packets or deterministic replay streams, pair `PooledBinaryWriter` (`ArrayPool<byte>`-backed) with `BinarySpanReader` (`ref struct`) from `GeWuYou.GFramework.Networking`:

```csharp
using GFramework.Networking.Codec;

using var writer = new PooledBinaryWriter(initialCapacity: 64, maxCapacity: 4096);
writer.WriteVarUInt(42U);
writer.WriteZigZag(-12);
writer.WriteFixed16(0.75f, min: -1.0f, max: 1.0f);

var reader = new BinarySpanReader(writer.WrittenSpan);
var entityId = reader.ReadVarUInt();
var delta = reader.ReadZigZag();
var normalized = reader.ReadFixed16(min: -1.0f, max: 1.0f);
```

- `WriteVarUInt` / `WriteVarUInt64` reserve the exact LEB128 byte length, and all fixed-point and varint readers enforce strict bounds and truncation checks.

## Common pitfalls {#common-pitfalls}

- **Forgetting to pump `platform.RunCallbacks()` while awaiting Steam tasks**: `CreateLobbyAsync`, `JoinLobbyAsync`, `RequestPublicLobbiesAsync`, and friend invites only complete when `RunCallbacks()` runs on the owning thread. Blocking the main thread or skipping callback pumping guarantees timeouts.
- **Raising `TimeoutInitialMs` without also raising `ConnectTimeoutSeconds`**: `SteamPeerTransportOptions.ConnectTimeoutSeconds` defaults to `12` seconds. On high-RTT relay routes, raising `TimeoutInitialMs` to `20_000` ms alone will still trip the client's 12-second connect timeout unless you raise both.
- **Calling `Dispose()` instead of `Close()` on a temporary disconnect**: `Dispose()` leaves the associated Steam lobby and destroys the sockets backend, breaking mid-match reconnect grace windows. Use `Close()` while awaiting reconnect, and `Dispose()` only when permanently leaving the session.
- **Shipping `steam_appid.txt` or calling raw `ClearRichPresence()`**: Keep local development `steam_appid.txt` untracked in `.gitignore` and never bundle it in retail builds (use `SteamPlatformOptions.RequireSteamRestart` and `RestartAppId` instead). Always manage display strings through `SteamRichPresenceHelper` or the non-destructive methods so you never wipe the lobby `connect` key.

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "Host seat authority, codecs, and state sync", "description": "Combine SteamPeerTransport with HostSeatAuthority, reconnect grace windows, and compressed snapshots.", "href": "/networking/authority", "badge": "Core"},
  {"title": "Godot ENet and LAN discovery", "description": "Add offline LAN multiplayer and UDP room discovery alongside Steam.", "href": "/networking/enet-lan", "badge": "Godot / LAN"},
  {"title": "Storage", "description": "See how IStorage unifies local saves and SteamCloudStorage.", "href": "/game/storage", "badge": "Storage"},
  {"title": "Multiplayer synchronization guide", "description": "Review host-authoritative architecture, CQRS boundaries, and the security checklist.", "href": "/best-practices/multiplayer", "badge": "Architecture"}
]' />
