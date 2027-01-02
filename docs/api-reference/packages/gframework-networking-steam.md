---
title: "GFramework.Networking.Steam API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Networking.Steam."
packages:
  - "GeWuYou.GFramework.Networking.Steam"
doc_type: "reference"
generated: true
---

# GFramework.Networking.Steam {#overview}

Engine-independent Steamworks peer transport, lobby platform, native library resolver, and local loopback test runtime for GFramework.Networking.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Networking.Steam` |
| Assembly | `GFramework.Networking.Steam` |
| Target Frameworks | `net10.0` |
| Namespaces | 7 |
| Documented Types | 68 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-networking-steam) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Networking.Steam.Leaderboards`](#ns-gframework-networking-steam-leaderboards) | 14 |
| [`GFramework.Networking.Steam.Lobby`](#ns-gframework-networking-steam-lobby) | 20 |
| [`GFramework.Networking.Steam.Loopback`](#ns-gframework-networking-steam-loopback) | 4 |
| [`GFramework.Networking.Steam.Native`](#ns-gframework-networking-steam-native) | 1 |
| [`GFramework.Networking.Steam.Storage`](#ns-gframework-networking-steam-storage) | 7 |
| [`GFramework.Networking.Steam.Transport`](#ns-gframework-networking-steam-transport) | 11 |
| [`GFramework.Networking.Steam.Ugc`](#ns-gframework-networking-steam-ugc) | 11 |

## `GFramework.Networking.Steam.Leaderboards` {#ns-gframework-networking-steam-leaderboards}

### `InMemorySteamLeaderboardClient` {#type-gframework-networking-steam-leaderboards-inmemorysteamleaderboardclient}

`public sealed class InMemorySteamLeaderboardClient`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemorySteamLeaderboardClient(Func<bool>? availabilityProbe, Func<ulong>? localSteamIdProvider, Func<string>? localPersonaNameProvider)` | — |
| Property | `bool IsAvailable { get; }` | Inherited documentation. |
| Method | `Task<SteamLeaderboardQueryResult> QueryEntriesAsync(SteamLeaderboardQueryRequest request, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLeaderboardUploadResult> UploadScoreAsync(SteamLeaderboardUploadRequest request, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void Clear()` | — |
| Method | `void EnsureLeaderboard(string leaderboardName, SteamLeaderboardSortMethod sortMethod, SteamLeaderboardDisplayType displayType)` | — |
| Method | `void SeedEntry(string leaderboardName, ulong steamId, string personaName, int score, IReadOnlyList<int>? details, SteamLeaderboardSortMethod sortMethod)` | — |
| Method | `void SetFriendSteamIds(IEnumerable<ulong> friendSteamIds)` | — |

### `ISteamLeaderboardClient` {#type-gframework-networking-steam-leaderboards-isteamleaderboardclient}

`public interface ISteamLeaderboardClient`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsAvailable { get; }` | — |
| Method | `Task<SteamLeaderboardQueryResult> QueryEntriesAsync(SteamLeaderboardQueryRequest request, CancellationToken cancellationToken)` | — |
| Method | `Task<SteamLeaderboardUploadResult> UploadScoreAsync(SteamLeaderboardUploadRequest request, CancellationToken cancellationToken)` | — |

### `NullSteamLeaderboardClient` {#type-gframework-networking-steam-leaderboards-nullsteamleaderboardclient}

`public sealed class NullSteamLeaderboardClient`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsAvailable { get; }` | Inherited documentation. |
| Property | `NullSteamLeaderboardClient Instance { get; }` | — |
| Method | `Task<SteamLeaderboardQueryResult> QueryEntriesAsync(SteamLeaderboardQueryRequest request, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLeaderboardUploadResult> UploadScoreAsync(SteamLeaderboardUploadRequest request, CancellationToken cancellationToken)` | Inherited documentation. |

### `SteamLeaderboardDisplayType` {#type-gframework-networking-steam-leaderboards-steamleaderboarddisplaytype}

`public enum SteamLeaderboardDisplayType`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Numeric` | — |
| Field | `TimeMilliseconds` | — |
| Field | `TimeSeconds` | — |

### `SteamLeaderboardEntry` {#type-gframework-networking-steam-leaderboards-steamleaderboardentry}

`public sealed class SteamLeaderboardEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamLeaderboardEntry(ulong SteamId, string PersonaName, int GlobalRank, int Score, IReadOnlyList<int> Details)` | — |
| Property | `int GlobalRank { get; init; }` | — |
| Property | `int Score { get; init; }` | — |
| Property | `IReadOnlyList<int> Details { get; init; }` | — |
| Property | `string PersonaName { get; init; }` | — |
| Property | `ulong SteamId { get; init; }` | — |

### `SteamLeaderboardFailureKind` {#type-gframework-networking-steam-leaderboards-steamleaderboardfailurekind}

`public enum SteamLeaderboardFailureKind`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Cancelled` | — |
| Field | `InvalidRequest` | — |
| Field | `IoFailure` | — |
| Field | `None` | — |
| Field | `NotFound` | — |
| Field | `Timeout` | — |
| Field | `Unavailable` | — |
| Field | `Unknown` | — |

### `SteamLeaderboardQueryRequest` {#type-gframework-networking-steam-leaderboards-steamleaderboardqueryrequest}

`public sealed class SteamLeaderboardQueryRequest`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamLeaderboardQueryRequest(string LeaderboardName, SteamLeaderboardQueryScope Scope, int RangeStart, int RangeEnd, int MaxDetailCount)` | — |
| Property | `int MaxDetailCount { get; init; }` | — |
| Property | `int RangeEnd { get; init; }` | — |
| Property | `int RangeStart { get; init; }` | — |
| Property | `SteamLeaderboardQueryScope Scope { get; init; }` | — |
| Property | `string LeaderboardName { get; init; }` | — |
| Method | `void Validate()` | — |

### `SteamLeaderboardQueryResult` {#type-gframework-networking-steam-leaderboards-steamleaderboardqueryresult}

`public sealed class SteamLeaderboardQueryResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamLeaderboardQueryResult(bool Success, string LeaderboardName, IReadOnlyList<SteamLeaderboardEntry> Entries, int TotalEntryCount, string? ErrorMessage)` | — |
| Property | `bool Success { get; init; }` | — |
| Property | `int TotalEntryCount { get; init; }` | — |
| Property | `IReadOnlyList<SteamLeaderboardEntry> Entries { get; init; }` | — |
| Property | `SteamLeaderboardFailureKind FailureKind { get; init; }` | — |
| Property | `string LeaderboardName { get; init; }` | — |
| Property | `string? ErrorMessage { get; init; }` | — |

### `SteamLeaderboardQueryScope` {#type-gframework-networking-steam-leaderboards-steamleaderboardqueryscope}

`public enum SteamLeaderboardQueryScope`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Friends` | — |
| Field | `Global` | — |
| Field | `GlobalAroundUser` | — |

### `SteamLeaderboardSortMethod` {#type-gframework-networking-steam-leaderboards-steamleaderboardsortmethod}

`public enum SteamLeaderboardSortMethod`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Ascending` | — |
| Field | `Descending` | — |

### `SteamLeaderboardUploadMethod` {#type-gframework-networking-steam-leaderboards-steamleaderboarduploadmethod}

`public enum SteamLeaderboardUploadMethod`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `ForceUpdate` | — |
| Field | `KeepBest` | — |

### `SteamLeaderboardUploadRequest` {#type-gframework-networking-steam-leaderboards-steamleaderboarduploadrequest}

`public sealed class SteamLeaderboardUploadRequest`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamLeaderboardUploadRequest(string LeaderboardName, int Score, SteamLeaderboardUploadMethod UploadMethod, IReadOnlyList<int>? Details, SteamLeaderboardSortMethod SortMethod, SteamLeaderboardDisplayType DisplayType, bool CreateIfMissing)` | — |
| Property | `bool CreateIfMissing { get; init; }` | — |
| Property | `int Score { get; init; }` | — |
| Property | `IReadOnlyList<int>? Details { get; init; }` | — |
| Property | `SteamLeaderboardDisplayType DisplayType { get; init; }` | — |
| Property | `SteamLeaderboardSortMethod SortMethod { get; init; }` | — |
| Property | `SteamLeaderboardUploadMethod UploadMethod { get; init; }` | — |
| Property | `string LeaderboardName { get; init; }` | — |
| Method | `void Validate()` | — |
| Field | `const int MaxDetailCount` | — |

### `SteamLeaderboardUploadResult` {#type-gframework-networking-steam-leaderboards-steamleaderboarduploadresult}

`public sealed class SteamLeaderboardUploadResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamLeaderboardUploadResult(bool Success, string LeaderboardName, int Score, bool ScoreChanged, int NewGlobalRank, int PreviousGlobalRank, string? ErrorMessage)` | — |
| Property | `bool ScoreChanged { get; init; }` | — |
| Property | `bool Success { get; init; }` | — |
| Property | `int NewGlobalRank { get; init; }` | — |
| Property | `int PreviousGlobalRank { get; init; }` | — |
| Property | `int Score { get; init; }` | — |
| Property | `string LeaderboardName { get; init; }` | — |
| Property | `string? ErrorMessage { get; init; }` | — |

### `SteamworksLeaderboardClient` {#type-gframework-networking-steam-leaderboards-steamworksleaderboardclient}

`public sealed class SteamworksLeaderboardClient`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamworksLeaderboardClient(Func<bool> availabilityProbe, TimeSpan? operationTimeout, Action<string>? log)` | — |
| Property | `bool IsAvailable { get; }` | Inherited documentation. |
| Method | `Task<SteamLeaderboardQueryResult> QueryEntriesAsync(SteamLeaderboardQueryRequest request, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLeaderboardUploadResult> UploadScoreAsync(SteamLeaderboardUploadRequest request, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void ClearCache()` | — |

## `GFramework.Networking.Steam.Lobby` {#ns-gframework-networking-steam-lobby}

### `ISteamPlatform` {#type-gframework-networking-steam-lobby-isteamplatform}

`public interface ISteamPlatform`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsAvailable { get; }` | — |
| Property | `bool IsMockMode { get; }` | — |
| Property | `ISteamLeaderboardClient Leaderboards { get; }` | — |
| Property | `ISteamRemoteStorage RemoteStorage { get; }` | — |
| Property | `ISteamUgcClient Ugc { get; }` | — |
| Property | `LocalizedMessage StatusNotice { get; }` | — |
| Property | `SteamInitFailureKind InitFailureKind { get; }` | — |
| Property | `string DiagnosticsMode { get; }` | — |
| Property | `string InitFailureDetail { get; }` | — |
| Property | `string LocalPersonaName { get; }` | — |
| Property | `ulong ActiveLobbyId { get; }` | — |
| Property | `ulong LocalSteamId { get; }` | — |
| Method | `bool ClearAchievement(string achievementId, bool storeStats)` | — |
| Method | `bool GetAchievement(string achievementId, out bool achieved)` | — |
| Method | `bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress)` | — |
| Method | `bool IsSubscribedApp(uint appId)` | — |
| Method | `bool OpenInviteOverlay(ulong lobbyId)` | — |
| Method | `bool OpenStoreOverlay(uint appId)` | — |
| Method | `bool SetRichPresenceKey(string key, string? value)` | — |
| Method | `bool SetStat(string statName, float value, bool storeStats)` | — |
| Method | `bool SetStat(string statName, int value, bool storeStats)` | — |
| Method | `bool StoreStats()` | — |
| Method | `bool TryGetStat(string statName, out float value)` | — |
| Method | `bool TryGetStat(string statName, out int value)` | — |
| Method | `bool? IsLobbyMember(ulong lobbyId, ulong steamId)` | — |
| Method | `SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, ulong hostSteamId, SteamPeerTransportOptions? options)` | — |
| Method | `SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, int maxClients, SteamPeerTransportOptions? options)` | — |
| Method | `SteamRelayNetworkStatus GetRelayNetworkStatus()` | — |
| Method | `string? GetCurrentGameLanguage()` | — |
| Method | `Task<bool> SendLobbyChatMessageAsync(ulong lobbyId, string message, CancellationToken cancellationToken)` | — |
| Method | `Task<SteamLobbyListResult> RequestPublicLobbiesAsync(SteamLobbyQueryOptions? query, CancellationToken cancellationToken)` | — |
| Method | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, bool initiallyJoinable, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | — |
| Method | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | — |
| Method | `Task<SteamLobbyOperationResult> JoinLobbyAsync(ulong lobbyId, CancellationToken cancellationToken)` | — |
| Method | `void ClearRichPresenceKeys(IEnumerable<string> keys)` | — |
| Method | `void EnsureRelayNetworkAccess()` | — |
| Method | `void Initialize()` | — |
| Method | `void LeaveLobby(ulong lobbyId)` | — |
| Method | `void RunCallbacks()` | — |
| Method | `void SetLobbyJoinable(ulong lobbyId, bool joinable)` | — |
| Method | `void SetLobbyMemberLimit(ulong lobbyId, int maxMembers)` | — |
| Method | `void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)` | — |
| Method | `void SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens)` | — |
| Method | `void SetRichPresenceStatus(string statusKey, string? detail)` | — |
| Method | `void Shutdown()` | — |
| Method | `void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)` | — |
| Method | `void UnlockAchievement(string achievementId)` | — |
| Method | `void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)` | — |
| Event | `event EventHandler<SteamLobbyChatMessageEventArgs>? LobbyChatMessageReceived` | — |
| Event | `event EventHandler<SteamLobbyJoinRequestedEventArgs>? LobbyJoinRequested` | — |
| Event | `event EventHandler<SteamLobbyMemberStateChangedEventArgs>? LobbyMemberStateChanged` | — |
| Event | `event EventHandler<SteamOverlayActivatedEventArgs>? OverlayActivated` | — |

### `NullSteamPlatform` {#type-gframework-networking-steam-lobby-nullsteamplatform}

`public sealed class NullSteamPlatform`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NullSteamPlatform(SteamPlatformOptions? options)` | — |
| Property | `bool IsAvailable { get; }` | Inherited documentation. |
| Property | `bool IsMockMode { get; }` | Inherited documentation. |
| Property | `ISteamLeaderboardClient Leaderboards { get; }` | Inherited documentation. |
| Property | `ISteamRemoteStorage RemoteStorage { get; }` | Inherited documentation. |
| Property | `ISteamUgcClient Ugc { get; }` | Inherited documentation. |
| Property | `LocalizedMessage StatusNotice { get; }` | Inherited documentation. |
| Property | `SteamInitFailureKind InitFailureKind { get; }` | Inherited documentation. |
| Property | `string DiagnosticsMode { get; }` | Inherited documentation. |
| Property | `string InitFailureDetail { get; }` | Inherited documentation. |
| Property | `string LocalPersonaName { get; }` | Inherited documentation. |
| Property | `ulong ActiveLobbyId { get; }` | Inherited documentation. |
| Property | `ulong LocalSteamId { get; }` | Inherited documentation. |
| Method | `bool ClearAchievement(string achievementId, bool storeStats)` | Inherited documentation. |
| Method | `bool GetAchievement(string achievementId, out bool achieved)` | Inherited documentation. |
| Method | `bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress)` | Inherited documentation. |
| Method | `bool IsSubscribedApp(uint appId)` | Inherited documentation. |
| Method | `bool OpenInviteOverlay(ulong lobbyId)` | Inherited documentation. |
| Method | `bool OpenStoreOverlay(uint appId)` | Inherited documentation. |
| Method | `bool SetRichPresenceKey(string key, string? value)` | Inherited documentation. |
| Method | `bool SetStat(string statName, float value, bool storeStats)` | Inherited documentation. |
| Method | `bool SetStat(string statName, int value, bool storeStats)` | Inherited documentation. |
| Method | `bool StoreStats()` | Inherited documentation. |
| Method | `bool TryGetStat(string statName, out float value)` | Inherited documentation. |
| Method | `bool TryGetStat(string statName, out int value)` | Inherited documentation. |
| Method | `bool? IsLobbyMember(ulong lobbyId, ulong steamId)` | Inherited documentation. |
| Method | `SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, ulong hostSteamId, SteamPeerTransportOptions? options)` | Inherited documentation. |
| Method | `SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, int maxClients, SteamPeerTransportOptions? options)` | Inherited documentation. |
| Method | `SteamRelayNetworkStatus GetRelayNetworkStatus()` | Inherited documentation. |
| Method | `string? GetCurrentGameLanguage()` | Inherited documentation. |
| Method | `Task<bool> SendLobbyChatMessageAsync(ulong lobbyId, string message, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLobbyListResult> RequestPublicLobbiesAsync(SteamLobbyQueryOptions? query, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, bool initiallyJoinable, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLobbyOperationResult> JoinLobbyAsync(ulong lobbyId, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void ClearRichPresenceKeys(IEnumerable<string> keys)` | Inherited documentation. |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void EnsureRelayNetworkAccess()` | Inherited documentation. |
| Method | `void Initialize()` | Inherited documentation. |
| Method | `void LeaveLobby(ulong lobbyId)` | Inherited documentation. |
| Method | `void RunCallbacks()` | Inherited documentation. |
| Method | `void SetLobbyJoinable(ulong lobbyId, bool joinable)` | Inherited documentation. |
| Method | `void SetLobbyMemberLimit(ulong lobbyId, int maxMembers)` | Inherited documentation. |
| Method | `void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)` | Inherited documentation. |
| Method | `void SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens)` | Inherited documentation. |
| Method | `void SetRichPresenceStatus(string statusKey, string? detail)` | Inherited documentation. |
| Method | `void Shutdown()` | Inherited documentation. |
| Method | `void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)` | Inherited documentation. |
| Method | `void UnlockAchievement(string achievementId)` | Inherited documentation. |
| Method | `void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)` | Inherited documentation. |
| Event | `event EventHandler<SteamLobbyChatMessageEventArgs>? LobbyChatMessageReceived` | Inherited documentation. |
| Event | `event EventHandler<SteamLobbyJoinRequestedEventArgs>? LobbyJoinRequested` | Inherited documentation. |
| Event | `event EventHandler<SteamLobbyMemberStateChangedEventArgs>? LobbyMemberStateChanged` | Inherited documentation. |
| Event | `event EventHandler<SteamOverlayActivatedEventArgs>? OverlayActivated` | Inherited documentation. |

### `SteamEndpointAddress` {#type-gframework-networking-steam-lobby-steamendpointaddress}

`public static class SteamEndpointAddress`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryParseConnectLobbyArgs(IReadOnlyList<string>? args, out ulong lobbyId)` | — |
| Method | `bool TryParseConnectString(string? connectString, out ulong lobbyId)` | — |
| Method | `bool TryParseHostAddress(string? address, out ulong hostSteamId)` | — |
| Method | `bool TryParseLobbyId(string? rawCode, out ulong lobbyId)` | — |
| Method | `string FormatHostAddress(ulong hostSteamId)` | — |
| Field | `const string ConnectLobbyToken` | — |
| Field | `const string LobbyCodePrefix` | — |
| Field | `const string SteamAddressPrefix` | — |

### `SteamInitFailureKind` {#type-gframework-networking-steam-lobby-steaminitfailurekind}

`public enum SteamInitFailureKind`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Failed` | — |
| Field | `NativeLoadFailed` | — |
| Field | `None` | — |
| Field | `NotRunning` | — |
| Field | `RestartRequired` | — |
| Field | `VersionMismatch` | — |

### `SteamLaunchArguments` {#type-gframework-networking-steam-lobby-steamlauncharguments}

`public sealed class SteamLaunchArguments`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamLaunchArguments()` | — |
| Property | `bool UseLoopbackMock { get; init; }` | — |
| Property | `string? MockDirectoryPath { get; init; }` | — |
| Property | `string? MockPersonaName { get; init; }` | — |
| Property | `ulong? ConnectLobbyId { get; init; }` | — |
| Property | `ulong? MockSteamId { get; init; }` | — |
| Method | `SteamLaunchArguments Parse(IReadOnlyList<string>? arguments)` | — |

### `SteamLobbyChatMessageEventArgs` {#type-gframework-networking-steam-lobby-steamlobbychatmessageeventargs}

`public sealed class SteamLobbyChatMessageEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamLobbyChatMessageEventArgs(ulong lobbyId, ulong senderSteamId, string message, byte[] rawPayload, int chatMessageId)` | — |
| Property | `int ChatMessageId { get; }` | — |
| Property | `ReadOnlyMemory<byte> RawPayload { get; }` | — |
| Property | `string Message { get; }` | — |
| Property | `ulong LobbyId { get; }` | — |
| Property | `ulong SenderSteamId { get; }` | — |

### `SteamLobbyDistanceFilter` {#type-gframework-networking-steam-lobby-steamlobbydistancefilter}

`public enum SteamLobbyDistanceFilter`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Close` | — |
| Field | `Default` | — |
| Field | `Far` | — |
| Field | `Worldwide` | — |

### `SteamLobbyJoinRequestedEventArgs` {#type-gframework-networking-steam-lobby-steamlobbyjoinrequestedeventargs}

`public sealed class SteamLobbyJoinRequestedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamLobbyJoinRequestedEventArgs(ulong lobbyId)` | — |
| Property | `ulong LobbyId { get; }` | — |

### `SteamLobbyListResult` {#type-gframework-networking-steam-lobby-steamlobbylistresult}

`public sealed class SteamLobbyListResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamLobbyListResult(bool Success, IReadOnlyList<SteamLobbySnapshot> Lobbies, LocalizedMessage? Error)` | — |
| Property | `bool Success { get; init; }` | — |
| Property | `IReadOnlyList<SteamLobbySnapshot> Lobbies { get; init; }` | — |
| Property | `LocalizedMessage? Error { get; init; }` | — |

### `SteamLobbyMemberStateChange` {#type-gframework-networking-steam-lobby-steamlobbymemberstatechange}

`public enum SteamLobbyMemberStateChange`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Banned` | — |
| Field | `Disconnected` | — |
| Field | `Entered` | — |
| Field | `Kicked` | — |
| Field | `Left` | — |
| Field | `None` | — |

### `SteamLobbyMemberStateChangedEventArgs` {#type-gframework-networking-steam-lobby-steamlobbymemberstatechangedeventargs}

`public sealed class SteamLobbyMemberStateChangedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamLobbyMemberStateChangedEventArgs(ulong lobbyId, ulong memberSteamId, ulong actingSteamId, SteamLobbyMemberStateChange stateChange)` | — |
| Property | `SteamLobbyMemberStateChange StateChange { get; }` | — |
| Property | `ulong ActingSteamId { get; }` | — |
| Property | `ulong LobbyId { get; }` | — |
| Property | `ulong MemberSteamId { get; }` | — |

### `SteamLobbyOperationResult` {#type-gframework-networking-steam-lobby-steamlobbyoperationresult}

`public sealed class SteamLobbyOperationResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamLobbyOperationResult(bool Success, SteamLobbySnapshot? Lobby, LocalizedMessage? Error)` | — |
| Property | `bool Success { get; init; }` | — |
| Property | `LocalizedMessage? Error { get; init; }` | — |
| Property | `SteamLobbySnapshot? Lobby { get; init; }` | — |

### `SteamLobbyQueryOptions` {#type-gframework-networking-steam-lobby-steamlobbyqueryoptions}

`public sealed class SteamLobbyQueryOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamLobbyQueryOptions()` | — |
| Property | `bool ExcludeActiveLobby { get; init; }` | — |
| Property | `bool ExcludeSelfHosted { get; init; }` | — |
| Property | `int MaxResults { get; init; }` | — |
| Property | `int MinimumAvailableSlots { get; init; }` | — |
| Property | `IReadOnlyCollection<string>? MetadataKeys { get; init; }` | — |
| Property | `IReadOnlyDictionary<string, string>? StringFilters { get; init; }` | — |
| Property | `SteamLobbyDistanceFilter DistanceFilter { get; init; }` | — |

### `SteamLobbySnapshot` {#type-gframework-networking-steam-lobby-steamlobbysnapshot}

`public sealed class SteamLobbySnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamLobbySnapshot(ulong LobbyId, ulong OwnerSteamId, int MemberCount, int MaxMembers, IReadOnlyDictionary<string, string> Metadata)` | — |
| Property | `int MaxMembers { get; init; }` | — |
| Property | `int MemberCount { get; init; }` | — |
| Property | `IReadOnlyDictionary<string, string> Metadata { get; init; }` | — |
| Property | `ulong LobbyId { get; init; }` | — |
| Property | `ulong OwnerSteamId { get; init; }` | — |

### `SteamLobbyVisibility` {#type-gframework-networking-steam-lobby-steamlobbyvisibility}

`public enum SteamLobbyVisibility`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `FriendsOnly` | — |
| Field | `Private` | — |
| Field | `Public` | — |

### `SteamOverlayActivatedEventArgs` {#type-gframework-networking-steam-lobby-steamoverlayactivatedeventargs}

`public sealed class SteamOverlayActivatedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamOverlayActivatedEventArgs(bool isActive)` | — |
| Property | `bool IsActive { get; }` | — |

### `SteamPlatformLobbyExtensions` {#type-gframework-networking-steam-lobby-steamplatformlobbyextensions}

`public static class SteamPlatformLobbyExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task<SteamLobbyOperationResult> CreateAndPublishPublicLobbyAsync(ISteamPlatform platform, int maxMembers, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | — |

### `SteamPlatformOptions` {#type-gframework-networking-steam-lobby-steamplatformoptions}

`public sealed class SteamPlatformOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamPlatformOptions()` | — |
| Property | `Action<string>? Log { get; init; }` | — |
| Property | `bool RequireSteamRestart { get; init; }` | — |
| Property | `int MaxLobbyMembers { get; init; }` | — |
| Property | `IReadOnlyCollection<string>? AdditionalNativeSearchRoots { get; init; }` | — |
| Property | `IReadOnlyCollection<string>? LobbyMetadataKeys { get; init; }` | — |
| Property | `SteamPeerTransportOptions? TransportOptions { get; init; }` | — |
| Property | `string LobbyCreateFailedKey { get; init; }` | — |
| Property | `string LobbyFullKey { get; init; }` | — |
| Property | `string LobbyInvalidKey { get; init; }` | — |
| Property | `string LobbyJoinFailedKey { get; init; }` | — |
| Property | `string LobbyListFailedKey { get; init; }` | — |
| Property | `string LobbyTimeoutKey { get; init; }` | — |
| Property | `string MockReadyNoticeKey { get; init; }` | — |
| Property | `string ReadyNoticeKey { get; init; }` | — |
| Property | `string UnavailableNoticeKey { get; init; }` | — |
| Property | `string VersionMismatchGenericNoticeKey { get; init; }` | — |
| Property | `string VersionMismatchNoticeKey { get; init; }` | — |
| Property | `TimeSpan LobbyOperationTimeout { get; init; }` | — |
| Property | `uint RestartAppId { get; init; }` | — |
| Method | `LocalizedMessage ResolveInitFailureNotice(SteamInitFailureKind failureKind, string? errorDetail)` | — |

### `SteamRichPresenceHelper` {#type-gframework-networking-steam-lobby-steamrichpresencehelper}

`public sealed class SteamRichPresenceHelper`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamRichPresenceHelper(ISteamPlatform platform)` | — |
| Property | `IReadOnlyCollection<string> ManagedTokenKeys { get; }` | — |
| Property | `string? CurrentDisplayToken { get; }` | — |
| Method | `void ClearDisplay()` | — |
| Method | `void SetDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens)` | — |
| Method | `void SetToken(string key, string? value)` | — |
| Field | `const string ConnectKey` | — |
| Field | `const string DisplayKey` | — |

### `SteamworksPlatform` {#type-gframework-networking-steam-lobby-steamworksplatform}

`public sealed class SteamworksPlatform`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamworksPlatform(SteamPlatformOptions? options)` | — |
| Property | `bool IsAvailable { get; }` | Inherited documentation. |
| Property | `bool IsMockMode { get; }` | Inherited documentation. |
| Property | `ISteamLeaderboardClient Leaderboards { get; }` | Inherited documentation. |
| Property | `ISteamRemoteStorage RemoteStorage { get; }` | Inherited documentation. |
| Property | `ISteamUgcClient Ugc { get; }` | Inherited documentation. |
| Property | `LocalizedMessage StatusNotice { get; }` | Inherited documentation. |
| Property | `SteamInitFailureKind InitFailureKind { get; }` | Inherited documentation. |
| Property | `string DiagnosticsMode { get; }` | Inherited documentation. |
| Property | `string InitFailureDetail { get; }` | Inherited documentation. |
| Property | `string LocalPersonaName { get; }` | Inherited documentation. |
| Property | `ulong ActiveLobbyId { get; }` | Inherited documentation. |
| Property | `ulong LocalSteamId { get; }` | Inherited documentation. |
| Method | `bool ClearAchievement(string achievementId, bool storeStats)` | Inherited documentation. |
| Method | `bool GetAchievement(string achievementId, out bool achieved)` | Inherited documentation. |
| Method | `bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress)` | Inherited documentation. |
| Method | `bool IsSubscribedApp(uint appId)` | Inherited documentation. |
| Method | `bool OpenInviteOverlay(ulong lobbyId)` | Inherited documentation. |
| Method | `bool OpenStoreOverlay(uint appId)` | Inherited documentation. |
| Method | `bool SetRichPresenceKey(string key, string? value)` | Inherited documentation. |
| Method | `bool SetStat(string statName, float value, bool storeStats)` | Inherited documentation. |
| Method | `bool SetStat(string statName, int value, bool storeStats)` | Inherited documentation. |
| Method | `bool StoreStats()` | Inherited documentation. |
| Method | `bool TryGetStat(string statName, out float value)` | Inherited documentation. |
| Method | `bool TryGetStat(string statName, out int value)` | Inherited documentation. |
| Method | `bool? IsLobbyMember(ulong lobbyId, ulong steamId)` | Inherited documentation. |
| Method | `SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, ulong hostSteamId, SteamPeerTransportOptions? options)` | Inherited documentation. |
| Method | `SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, int maxClients, SteamPeerTransportOptions? options)` | Inherited documentation. |
| Method | `SteamRelayNetworkStatus GetRelayNetworkStatus()` | Inherited documentation. |
| Method | `string? GetCurrentGameLanguage()` | Inherited documentation. |
| Method | `Task<bool> SendLobbyChatMessageAsync(ulong lobbyId, string message, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLobbyListResult> RequestPublicLobbiesAsync(SteamLobbyQueryOptions? query, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, bool initiallyJoinable, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLobbyOperationResult> JoinLobbyAsync(ulong lobbyId, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void ClearRichPresenceKeys(IEnumerable<string> keys)` | Inherited documentation. |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void EnsureRelayNetworkAccess()` | Inherited documentation. |
| Method | `void Initialize()` | Inherited documentation. |
| Method | `void LeaveLobby(ulong lobbyId)` | Inherited documentation. |
| Method | `void RunCallbacks()` | Inherited documentation. |
| Method | `void SetLobbyJoinable(ulong lobbyId, bool joinable)` | Inherited documentation. |
| Method | `void SetLobbyMemberLimit(ulong lobbyId, int maxMembers)` | Inherited documentation. |
| Method | `void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)` | Inherited documentation. |
| Method | `void SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens)` | Inherited documentation. |
| Method | `void SetRichPresenceStatus(string statusKey, string? detail)` | Inherited documentation. |
| Method | `void Shutdown()` | Inherited documentation. |
| Method | `void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)` | Inherited documentation. |
| Method | `void UnlockAchievement(string achievementId)` | Inherited documentation. |
| Method | `void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)` | Inherited documentation. |
| Event | `event EventHandler<SteamLobbyChatMessageEventArgs>? LobbyChatMessageReceived` | Inherited documentation. |
| Event | `event EventHandler<SteamLobbyJoinRequestedEventArgs>? LobbyJoinRequested` | Inherited documentation. |
| Event | `event EventHandler<SteamLobbyMemberStateChangedEventArgs>? LobbyMemberStateChanged` | Inherited documentation. |
| Event | `event EventHandler<SteamOverlayActivatedEventArgs>? OverlayActivated` | Inherited documentation. |

## `GFramework.Networking.Steam.Loopback` {#ns-gframework-networking-steam-loopback}

### `LoopbackSteamOptions` {#type-gframework-networking-steam-loopback-loopbacksteamoptions}

`public sealed class LoopbackSteamOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LoopbackSteamOptions()` | — |
| Property | `int PreferredPort { get; init; }` | — |
| Property | `IReadOnlyCollection<uint>? SubscribedAppIds { get; init; }` | — |
| Property | `SteamPlatformOptions? PlatformOptions { get; init; }` | — |
| Property | `SteamRelayNetworkAvailability SimulatedRelayAvailability { get; init; }` | — |
| Property | `string? MockDirectory { get; init; }` | — |
| Property | `string? PersonaName { get; init; }` | — |
| Property | `string? SimulatedGameLanguage { get; init; }` | — |
| Property | `ulong CloudQuotaBytes { get; init; }` | — |
| Property | `ulong? LocalSteamId { get; init; }` | — |

### `LoopbackSteamPlatform` {#type-gframework-networking-steam-loopback-loopbacksteamplatform}

`public sealed class LoopbackSteamPlatform`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LoopbackSteamPlatform(LoopbackSteamOptions? options)` | — |
| Property | `bool IsAvailable { get; }` | Inherited documentation. |
| Property | `bool IsMockMode { get; }` | Inherited documentation. |
| Property | `bool RelayAccessRequested { get; }` | — |
| Property | `InMemorySteamLeaderboardClient MockLeaderboards { get; }` | — |
| Property | `IReadOnlyDictionary<string, float> FloatStats { get; }` | — |
| Property | `IReadOnlyDictionary<string, int> IntStats { get; }` | — |
| Property | `IReadOnlyDictionary<string, SteamAchievementProgress> AchievementProgress { get; }` | — |
| Property | `IReadOnlyDictionary<string, string> RichPresence { get; }` | — |
| Property | `IReadOnlyList<uint> OpenedStoreAppIds { get; }` | — |
| Property | `IReadOnlySet<string> SyncedAchievements { get; }` | — |
| Property | `ISteamLeaderboardClient Leaderboards { get; }` | Inherited documentation. |
| Property | `ISteamRemoteStorage RemoteStorage { get; }` | Inherited documentation. |
| Property | `ISteamUgcClient Ugc { get; }` | Inherited documentation. |
| Property | `LocalizedMessage StatusNotice { get; }` | Inherited documentation. |
| Property | `LoopbackDirectoryUgcClient MockUgc { get; }` | — |
| Property | `SteamInitFailureKind InitFailureKind { get; }` | Inherited documentation. |
| Property | `string DiagnosticsMode { get; }` | Inherited documentation. |
| Property | `string InitFailureDetail { get; }` | Inherited documentation. |
| Property | `string LocalPersonaName { get; }` | Inherited documentation. |
| Property | `string MockDirectory { get; }` | — |
| Property | `ulong ActiveLobbyId { get; }` | Inherited documentation. |
| Property | `ulong LocalSteamId { get; }` | Inherited documentation. |
| Method | `bool ClearAchievement(string achievementId, bool storeStats)` | Inherited documentation. |
| Method | `bool GetAchievement(string achievementId, out bool achieved)` | Inherited documentation. |
| Method | `bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress)` | Inherited documentation. |
| Method | `bool IsSubscribedApp(uint appId)` | Inherited documentation. |
| Method | `bool OpenInviteOverlay(ulong lobbyId)` | Inherited documentation. |
| Method | `bool OpenStoreOverlay(uint appId)` | Inherited documentation. |
| Method | `bool SetRichPresenceKey(string key, string? value)` | Inherited documentation. |
| Method | `bool SetStat(string statName, float value, bool storeStats)` | Inherited documentation. |
| Method | `bool SetStat(string statName, int value, bool storeStats)` | Inherited documentation. |
| Method | `bool StoreStats()` | Inherited documentation. |
| Method | `bool TryGetStat(string statName, out float value)` | Inherited documentation. |
| Method | `bool TryGetStat(string statName, out int value)` | Inherited documentation. |
| Method | `bool? IsLobbyMember(ulong lobbyId, ulong steamId)` | Inherited documentation. |
| Method | `SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, ulong hostSteamId, SteamPeerTransportOptions? options)` | Inherited documentation. |
| Method | `SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, int maxClients, SteamPeerTransportOptions? options)` | Inherited documentation. |
| Method | `SteamRelayNetworkStatus GetRelayNetworkStatus()` | Inherited documentation. |
| Method | `string? GetCurrentGameLanguage()` | Inherited documentation. |
| Method | `Task<bool> SendLobbyChatMessageAsync(ulong lobbyId, string message, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLobbyListResult> RequestPublicLobbiesAsync(SteamLobbyQueryOptions? query, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, bool initiallyJoinable, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamLobbyOperationResult> JoinLobbyAsync(ulong lobbyId, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void ClearRichPresenceKeys(IEnumerable<string> keys)` | Inherited documentation. |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void EnsureRelayNetworkAccess()` | Inherited documentation. |
| Method | `void Initialize()` | Inherited documentation. |
| Method | `void LeaveLobby(ulong lobbyId)` | Inherited documentation. |
| Method | `void RunCallbacks()` | Inherited documentation. |
| Method | `void SendMockInvite(ulong lobbyId, ulong targetSteamId)` | — |
| Method | `void SetLobbyJoinable(ulong lobbyId, bool joinable)` | Inherited documentation. |
| Method | `void SetLobbyMemberLimit(ulong lobbyId, int maxMembers)` | Inherited documentation. |
| Method | `void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)` | Inherited documentation. |
| Method | `void SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens)` | Inherited documentation. |
| Method | `void SetRichPresenceStatus(string statusKey, string? detail)` | Inherited documentation. |
| Method | `void SetSimulatedRelayStatus(SteamRelayNetworkStatus status)` | — |
| Method | `void Shutdown()` | Inherited documentation. |
| Method | `void SimulateOverlayActivated(bool active)` | — |
| Method | `void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)` | Inherited documentation. |
| Method | `void UnlockAchievement(string achievementId)` | Inherited documentation. |
| Method | `void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)` | Inherited documentation. |
| Event | `event EventHandler<SteamLobbyChatMessageEventArgs>? LobbyChatMessageReceived` | Inherited documentation. |
| Event | `event EventHandler<SteamLobbyJoinRequestedEventArgs>? LobbyJoinRequested` | Inherited documentation. |
| Event | `event EventHandler<SteamLobbyMemberStateChangedEventArgs>? LobbyMemberStateChanged` | Inherited documentation. |
| Event | `event EventHandler<SteamOverlayActivatedEventArgs>? OverlayActivated` | Inherited documentation. |

### `LoopbackSteamSocketsBackend` {#type-gframework-networking-steam-loopback-loopbacksteamsocketsbackend}

`public sealed class LoopbackSteamSocketsBackend`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LoopbackSteamSocketsBackend(string mockDirectory, ulong localSteamId, int preferredPort)` | — |
| Property | `bool IsDisposed { get; }` | Inherited documentation. |
| Method | `bool AcceptConnection(uint connection)` | Inherited documentation. |
| Method | `bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable)` | Inherited documentation. |
| Method | `uint Connect(ulong remoteSteamId, int virtualPort)` | Inherited documentation. |
| Method | `uint CreateListenSocket(int virtualPort)` | Inherited documentation. |
| Method | `void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)` | Inherited documentation. |
| Method | `void CloseListenSocket(uint listenSocket)` | Inherited documentation. |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void DrainEvents(Action<SteamSocketEvent> onEvent)` | Inherited documentation. |
| Method | `void FlushMessages(uint connection)` | Inherited documentation. |
| Method | `void ReceiveAllPendingMessages(uint connection, Action<byte[]> onPayload)` | Inherited documentation. |
| Method | `void ReceiveMessages(uint connection, Action<byte[]> onPayload)` | Inherited documentation. |
| Method | `void ReceiveMessages(uint connection, int maxMessages, Action<byte[]> onPayload)` | Inherited documentation. |

### `SteamAchievementProgress` {#type-gframework-networking-steam-loopback-steamachievementprogress}

`public readonly struct SteamAchievementProgress`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamAchievementProgress(uint CurrentProgress, uint MaxProgress)` | — |
| Property | `uint CurrentProgress { get; init; }` | — |
| Property | `uint MaxProgress { get; init; }` | — |

## `GFramework.Networking.Steam.Native` {#ns-gframework-networking-steam-native}

### `SteamworksNativeResolver` {#type-gframework-networking-steam-native-steamworksnativeresolver}

`public static class SteamworksNativeResolver`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryResolveBinaryNames(string? libraryName, out string fileName, out string simpleName)` | — |
| Method | `bool VerifyNativeBindingsLoadable(IEnumerable<string>? additionalSearchRoots)` | — |
| Method | `string GetCurrentRuntimeIdentifier()` | — |
| Method | `void EnsureRegistered(IEnumerable<string>? additionalSearchRoots)` | — |
| Method | `void RegisterSearchRoots(IEnumerable<string>? searchRoots)` | — |

## `GFramework.Networking.Steam.Storage` {#ns-gframework-networking-steam-storage}

### `InMemorySteamRemoteStorage` {#type-gframework-networking-steam-storage-inmemorysteamremotestorage}

`public sealed class InMemorySteamRemoteStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemorySteamRemoteStorage(ulong totalQuotaBytes, Func<bool>? availabilityGate)` | — |
| Property | `bool IsAvailable { get; }` | Inherited documentation. |
| Property | `bool IsCloudEnabledForAccount { get; set; }` | Inherited documentation. |
| Property | `bool IsCloudEnabledForApp { get; set; }` | Inherited documentation. |
| Property | `bool IsEnabled { get; set; }` | — |
| Property | `ulong TotalQuotaBytes { get; set; }` | — |
| Method | `bool DeleteFile(string fileName)` | Inherited documentation. |
| Method | `bool FileExists(string fileName)` | Inherited documentation. |
| Method | `bool TryGetQuota(out SteamCloudQuota quota)` | Inherited documentation. |
| Method | `bool WriteAllBytes(string fileName, byte[] data)` | Inherited documentation. |
| Method | `byte[]? ReadAllBytes(string fileName)` | Inherited documentation. |
| Method | `int GetFileSize(string fileName)` | Inherited documentation. |
| Method | `IReadOnlyList<SteamCloudFileInfo> ListFiles()` | Inherited documentation. |
| Field | `const ulong DefaultQuotaBytes` | — |

### `ISteamRemoteStorage` {#type-gframework-networking-steam-storage-isteamremotestorage}

`public interface ISteamRemoteStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsAvailable { get; }` | — |
| Property | `bool IsCloudEnabledForAccount { get; }` | — |
| Property | `bool IsCloudEnabledForApp { get; }` | — |
| Method | `bool DeleteFile(string fileName)` | — |
| Method | `bool FileExists(string fileName)` | — |
| Method | `bool TryGetQuota(out SteamCloudQuota quota)` | — |
| Method | `bool WriteAllBytes(string fileName, byte[] data)` | — |
| Method | `byte[]? ReadAllBytes(string fileName)` | — |
| Method | `int GetFileSize(string fileName)` | — |
| Method | `IReadOnlyList<SteamCloudFileInfo> ListFiles()` | — |

### `NullSteamRemoteStorage` {#type-gframework-networking-steam-storage-nullsteamremotestorage}

`public sealed class NullSteamRemoteStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsAvailable { get; }` | Inherited documentation. |
| Property | `bool IsCloudEnabledForAccount { get; }` | Inherited documentation. |
| Property | `bool IsCloudEnabledForApp { get; }` | Inherited documentation. |
| Property | `NullSteamRemoteStorage Instance { get; }` | — |
| Method | `bool DeleteFile(string fileName)` | Inherited documentation. |
| Method | `bool FileExists(string fileName)` | Inherited documentation. |
| Method | `bool TryGetQuota(out SteamCloudQuota quota)` | Inherited documentation. |
| Method | `bool WriteAllBytes(string fileName, byte[] data)` | Inherited documentation. |
| Method | `byte[]? ReadAllBytes(string fileName)` | Inherited documentation. |
| Method | `int GetFileSize(string fileName)` | Inherited documentation. |
| Method | `IReadOnlyList<SteamCloudFileInfo> ListFiles()` | Inherited documentation. |

### `SteamCloudFileInfo` {#type-gframework-networking-steam-storage-steamcloudfileinfo}

`public readonly struct SteamCloudFileInfo`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamCloudFileInfo(string Name, int SizeBytes)` | — |
| Property | `int SizeBytes { get; init; }` | — |
| Property | `string Name { get; init; }` | — |

### `SteamCloudQuota` {#type-gframework-networking-steam-storage-steamcloudquota}

`public readonly struct SteamCloudQuota`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamCloudQuota(ulong TotalBytes, ulong AvailableBytes)` | — |
| Property | `ulong AvailableBytes { get; init; }` | — |
| Property | `ulong TotalBytes { get; init; }` | — |
| Property | `ulong UsedBytes { get; }` | — |

### `SteamCloudStorage` {#type-gframework-networking-steam-storage-steamcloudstorage}

`public sealed class SteamCloudStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamCloudStorage(ISteamRemoteStorage remoteStorage, ISerializer? serializer, string? keyPrefix)` | — |
| Property | `ISteamRemoteStorage RemoteStorage { get; }` | — |
| Method | `Task CreateDirectoryAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task DeleteAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListFilesAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken)` | Inherited documentation. |

### `SteamworksRemoteStorage` {#type-gframework-networking-steam-storage-steamworksremotestorage}

`public sealed class SteamworksRemoteStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamworksRemoteStorage(Func<bool> isPlatformAvailable, Action<string>? log)` | — |
| Property | `bool IsAvailable { get; }` | Inherited documentation. |
| Property | `bool IsCloudEnabledForAccount { get; }` | Inherited documentation. |
| Property | `bool IsCloudEnabledForApp { get; }` | Inherited documentation. |
| Method | `bool DeleteFile(string fileName)` | Inherited documentation. |
| Method | `bool FileExists(string fileName)` | Inherited documentation. |
| Method | `bool TryGetQuota(out SteamCloudQuota quota)` | Inherited documentation. |
| Method | `bool WriteAllBytes(string fileName, byte[] data)` | Inherited documentation. |
| Method | `byte[]? ReadAllBytes(string fileName)` | Inherited documentation. |
| Method | `int GetFileSize(string fileName)` | Inherited documentation. |
| Method | `IReadOnlyList<SteamCloudFileInfo> ListFiles()` | Inherited documentation. |

## `GFramework.Networking.Steam.Transport` {#ns-gframework-networking-steam-transport}

### `ISteamSocketsBackend` {#type-gframework-networking-steam-transport-isteamsocketsbackend}

`public interface ISteamSocketsBackend`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsDisposed { get; }` | — |
| Method | `bool AcceptConnection(uint connection)` | — |
| Method | `bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable)` | — |
| Method | `bool TryGetConnectionDiagnostics(uint connection, out SteamConnectionDiagnostics diagnostics)` | — |
| Method | `bool TrySendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable, out string? errorCode)` | — |
| Method | `uint Connect(ulong remoteSteamId, int virtualPort)` | — |
| Method | `uint CreateListenSocket(int virtualPort)` | — |
| Method | `void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)` | — |
| Method | `void CloseListenSocket(uint listenSocket)` | — |
| Method | `void ConfigureSocketOptions(SteamSocketConfigOptions options)` | — |
| Method | `void DrainEvents(Action<SteamSocketEvent> onEvent)` | — |
| Method | `void FlushMessages(uint connection)` | — |
| Method | `void ReceiveAllPendingMessages(uint connection, Action<byte[]> onPayload)` | — |
| Method | `void ReceiveMessages(uint connection, Action<byte[]> onPayload)` | — |
| Method | `void ReceiveMessages(uint connection, int maxMessages, Action<byte[]> onPayload)` | — |

### `SteamConnectionDiagnostics` {#type-gframework-networking-steam-transport-steamconnectiondiagnostics}

`public readonly struct SteamConnectionDiagnostics`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamConnectionDiagnostics(int PingMs, int PendingReliableBytes, int PendingUnreliableBytes, float OutBytesPerSecond, float InBytesPerSecond, float LocalConnectionQuality, float RemoteConnectionQuality)` | — |
| Property | `float InBytesPerSecond { get; init; }` | — |
| Property | `float LocalConnectionQuality { get; init; }` | — |
| Property | `float OutBytesPerSecond { get; init; }` | — |
| Property | `float RemoteConnectionQuality { get; init; }` | — |
| Property | `int PendingReliableBytes { get; init; }` | — |
| Property | `int PendingUnreliableBytes { get; init; }` | — |
| Property | `int PingMs { get; init; }` | — |

### `SteamConnectionState` {#type-gframework-networking-steam-transport-steamconnectionstate}

`public enum SteamConnectionState`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `ClosedByPeer` | — |
| Field | `Connected` | — |
| Field | `Connecting` | — |
| Field | `FindingRoute` | — |
| Field | `None` | — |
| Field | `ProblemDetectedLocally` | — |

### `SteamPeerTransport<TEnvelope>` {#type-gframework-networking-steam-transport-steampeertransport-1}

`public sealed class SteamPeerTransport<TEnvelope>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamPeerTransport(IPacketCodec<TEnvelope> codec, ISteamSocketsBackend backend, SteamPeerTransportOptions? options, Action? onDisposed)` | — |
| Property | `bool CanReconnect { get; }` | Inherited documentation. |
| Property | `bool IsActive { get; }` | Inherited documentation. |
| Property | `bool IsConnected { get; }` | Inherited documentation. |
| Property | `bool IsHost { get; }` | Inherited documentation. |
| Property | `int EndpointPort { get; }` | Inherited documentation. |
| Property | `int MaxClients { get; }` | — |
| Property | `int? RemotePeerId { get; }` | Inherited documentation. |
| Property | `IReadOnlyCollection<int> ConnectedPeers { get; }` | Inherited documentation. |
| Property | `PeerConnectionState ConnectionState { get; }` | Inherited documentation. |
| Property | `string EndpointAddress { get; }` | Inherited documentation. |
| Method | `bool JoinHost(ulong hostSteamId, int virtualPort)` | — |
| Method | `bool StartHost(ulong localSteamId, int maxClients, int virtualPort)` | — |
| Method | `bool TryCapturePeerDiagnostics(int peerId, out PeerTransportDiagnosticsSnapshot snapshot)` | Inherited documentation. |
| Method | `bool TryGetPeerDiagnostics(int peerId, out SteamConnectionDiagnostics diagnostics)` | — |
| Method | `bool TryGetPeerSteamId(int peerId, out ulong steamId)` | — |
| Method | `bool TryReconnect()` | Inherited documentation. |
| Method | `PeerSendResult TryBroadcast(TEnvelope envelope, ICollection<PeerSendOutcome> outcomes, bool reliable)` | Inherited documentation. |
| Method | `PeerSendResult TrySend(TEnvelope envelope, int targetPeerId, bool reliable)` | Inherited documentation. |
| Method | `PeerTransportDiagnosticsSnapshot CaptureTransportDiagnostics()` | Inherited documentation. |
| Method | `void Close()` | — |
| Method | `void DisconnectPeer(int peerId, bool force)` | Inherited documentation. |
| Method | `void DisconnectPeerAfterFlush(int peerId)` | Inherited documentation. |
| Method | `void Dispose()` | — |
| Method | `void Poll(double deltaSeconds)` | Inherited documentation. |
| Method | `void Send(TEnvelope envelope, int targetPeerId, bool reliable)` | Inherited documentation. |
| Method | `void SetMaxClients(int maxClients)` | — |
| Event | `event EventHandler<PeerConnectedEventArgs>? PeerConnected` | Inherited documentation. |
| Event | `event EventHandler<PeerDisconnectedEventArgs>? PeerDisconnected` | Inherited documentation. |
| Event | `event EventHandler<PeerMessageDecodeFailedEventArgs>? MessageDecodeFailed` | Inherited documentation. |
| Event | `event EventHandler<PeerMessageReceivedEventArgs<TEnvelope>>? MessageReceived` | Inherited documentation. |
| Event | `event EventHandler<PeerPacketSendFailedEventArgs>? PacketSendFailed` | Inherited documentation. |
| Event | `event EventHandler<TransportDisconnectedEventArgs>? Disconnected` | Inherited documentation. |
| Field | `const int DefaultVirtualPort` | — |

### `SteamPeerTransportOptions` {#type-gframework-networking-steam-transport-steampeertransportoptions}

`public sealed class SteamPeerTransportOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamPeerTransportOptions()` | — |
| Property | `double ConnectTimeoutSeconds { get; init; }` | — |
| Property | `double PendingHandshakeTimeoutSeconds { get; init; }` | — |
| Property | `int MaxDeferredInboundPacketsPerPeer { get; init; }` | — |
| Property | `int MaxPacketsPerPoll { get; init; }` | — |
| Property | `int MaxSupportedClients { get; init; }` | — |
| Property | `int ReliableUpgradeThresholdBytes { get; init; }` | — |
| Property | `int? SendBufferSizeBytes { get; init; }` | — |
| Property | `int? SendRateMaxBytesPerSecond { get; init; }` | — |
| Property | `int? SendRateMinBytesPerSecond { get; init; }` | — |
| Property | `int? TimeoutConnectedMs { get; init; }` | — |
| Property | `int? TimeoutInitialMs { get; init; }` | — |
| Property | `LocalizedMessage ConnectFailedDetail { get; init; }` | — |
| Property | `LocalizedMessage ConnectTimeoutDetail { get; init; }` | — |
| Property | `LocalizedMessage HostDisconnectedDetail { get; init; }` | — |
| Property | `LocalizedMessage PeerDisconnectedDetail { get; init; }` | — |
| Property | `TimeProvider? TimeProvider { get; init; }` | — |

### `SteamRelayNetworkAvailability` {#type-gframework-networking-steam-transport-steamrelaynetworkavailability}

`public enum SteamRelayNetworkAvailability`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Attempting` | — |
| Field | `CannotTry` | — |
| Field | `Current` | — |
| Field | `Failed` | — |
| Field | `NeverTried` | — |
| Field | `Previously` | — |
| Field | `Retrying` | — |
| Field | `Unknown` | — |
| Field | `Waiting` | — |

### `SteamRelayNetworkHelper` {#type-gframework-networking-steam-transport-steamrelaynetworkhelper}

`public static class SteamRelayNetworkHelper`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task<SteamRelayNetworkStatus> WaitForRelayNetworkReadyAsync(ISteamPlatform platform, TimeSpan timeout, TimeSpan? pollInterval, bool pumpCallbacks, CancellationToken cancellationToken)` | — |
| Field | `static readonly TimeSpan DefaultPollInterval` | — |

### `SteamRelayNetworkStatus` {#type-gframework-networking-steam-transport-steamrelaynetworkstatus}

`public sealed class SteamRelayNetworkStatus`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamRelayNetworkStatus(SteamRelayNetworkAvailability Availability, SteamRelayNetworkAvailability NetworkConfigAvailability, SteamRelayNetworkAvailability AnyRelayAvailability, bool IsPingMeasurementInProgress, string DebugMessage)` | — |
| Property | `bool IsPingMeasurementInProgress { get; init; }` | — |
| Property | `bool IsReady { get; }` | — |
| Property | `bool IsTerminalFailure { get; }` | — |
| Property | `SteamRelayNetworkAvailability AnyRelayAvailability { get; init; }` | — |
| Property | `SteamRelayNetworkAvailability Availability { get; init; }` | — |
| Property | `SteamRelayNetworkAvailability NetworkConfigAvailability { get; init; }` | — |
| Property | `SteamRelayNetworkStatus Unavailable { get; }` | — |
| Property | `string DebugMessage { get; init; }` | — |

### `SteamSocketConfigOptions` {#type-gframework-networking-steam-transport-steamsocketconfigoptions}

`public readonly struct SteamSocketConfigOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamSocketConfigOptions(int? sendBufferSizeBytes, int? sendRateMinBytesPerSecond, int? sendRateMaxBytesPerSecond)` | — |
| Constructor | `SteamSocketConfigOptions(int? SendBufferSizeBytes, int? SendRateMinBytesPerSecond, int? SendRateMaxBytesPerSecond, int? TimeoutInitialMs, int? TimeoutConnectedMs)` | — |
| Property | `bool HasAnyOption { get; }` | — |
| Property | `int? SendBufferSizeBytes { get; init; }` | — |
| Property | `int? SendRateMaxBytesPerSecond { get; init; }` | — |
| Property | `int? SendRateMinBytesPerSecond { get; init; }` | — |
| Property | `int? TimeoutConnectedMs { get; init; }` | — |
| Property | `int? TimeoutInitialMs { get; init; }` | — |
| Method | `void Deconstruct(out int? SendBufferSizeBytes, out int? SendRateMinBytesPerSecond, out int? SendRateMaxBytesPerSecond)` | — |

### `SteamSocketEvent` {#type-gframework-networking-steam-transport-steamsocketevent}

`public readonly struct SteamSocketEvent`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamSocketEvent(uint ConnectionHandle, uint ListenSocketHandle, ulong RemoteSteamId, SteamConnectionState OldState, SteamConnectionState NewState, int EndReason, string DebugReason)` | — |
| Property | `int EndReason { get; init; }` | — |
| Property | `SteamConnectionState NewState { get; init; }` | — |
| Property | `SteamConnectionState OldState { get; init; }` | — |
| Property | `string DebugReason { get; init; }` | — |
| Property | `uint ConnectionHandle { get; init; }` | — |
| Property | `uint ListenSocketHandle { get; init; }` | — |
| Property | `ulong RemoteSteamId { get; init; }` | — |

### `SteamworksSocketsBackend` {#type-gframework-networking-steam-transport-steamworkssocketsbackend}

`public sealed class SteamworksSocketsBackend`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamworksSocketsBackend(Action<SteamworksSocketsBackend>? onDisposed)` | — |
| Constructor | `SteamworksSocketsBackend(Action<SteamworksSocketsBackend>? onDisposed, int maxMessagesPerReceive, int maxMessageSizeBytes)` | — |
| Property | `bool IsDisposed { get; }` | Inherited documentation. |
| Method | `bool AcceptConnection(uint connection)` | Inherited documentation. |
| Method | `bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable)` | Inherited documentation. |
| Method | `bool TryGetConnectionDiagnostics(uint connection, out SteamConnectionDiagnostics diagnostics)` | Inherited documentation. |
| Method | `bool TrySendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable, out string? errorCode)` | Inherited documentation. |
| Method | `uint Connect(ulong remoteSteamId, int virtualPort)` | Inherited documentation. |
| Method | `uint CreateListenSocket(int virtualPort)` | Inherited documentation. |
| Method | `void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)` | Inherited documentation. |
| Method | `void CloseListenSocket(uint listenSocket)` | Inherited documentation. |
| Method | `void ConfigureSocketOptions(SteamSocketConfigOptions options)` | Inherited documentation. |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void DrainEvents(Action<SteamSocketEvent> onEvent)` | Inherited documentation. |
| Method | `void FlushMessages(uint connection)` | Inherited documentation. |
| Method | `void ReceiveAllPendingMessages(uint connection, Action<byte[]> onPayload)` | Inherited documentation. |
| Method | `void ReceiveMessages(uint connection, Action<byte[]> onPayload)` | Inherited documentation. |
| Method | `void ReceiveMessages(uint connection, int maxMessages, Action<byte[]> onPayload)` | Inherited documentation. |
| Field | `const int DefaultMaxMessageSizeBytes` | — |
| Field | `const int DefaultMaxMessagesPerReceive` | — |

## `GFramework.Networking.Steam.Ugc` {#ns-gframework-networking-steam-ugc}

### `ISteamUgcClient` {#type-gframework-networking-steam-ugc-isteamugcclient}

`public interface ISteamUgcClient`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsAvailable { get; }` | — |
| Method | `bool TryGetItemInstallInfo(ulong publishedFileId, out SteamUgcItemInstallInfo installInfo)` | — |
| Method | `IReadOnlyList<string> ListContentFiles(ulong publishedFileId, string? relativeSubdirectory)` | — |
| Method | `IReadOnlyList<ulong> GetSubscribedItemIds(bool includeLocallyDisabled)` | — |
| Method | `SteamUgcContentReadResult ReadContentFile(ulong publishedFileId, string relativePath)` | — |
| Method | `SteamUgcItemState GetItemState(ulong publishedFileId)` | — |
| Method | `Task<SteamUgcOperationResult> DownloadItemAsync(ulong publishedFileId, bool highPriority, CancellationToken cancellationToken)` | — |
| Method | `Task<SteamUgcOperationResult> SubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | — |
| Method | `Task<SteamUgcOperationResult> UnsubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | — |
| Method | `Task<SteamUgcQueryResult> QueryItemsAsync(IReadOnlyList<ulong> publishedFileIds, CancellationToken cancellationToken)` | — |

### `LoopbackDirectoryUgcClient` {#type-gframework-networking-steam-ugc-loopbackdirectoryugcclient}

`public sealed class LoopbackDirectoryUgcClient`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LoopbackDirectoryUgcClient(string rootDirectory, Func<bool>? availabilityProbe, ulong defaultOwnerSteamId)` | — |
| Property | `bool IsAvailable { get; }` | Inherited documentation. |
| Property | `string RootDirectory { get; }` | — |
| Method | `bool SetItemLocallyDisabled(ulong publishedFileId, bool disabled)` | — |
| Method | `bool TryGetItemInstallInfo(ulong publishedFileId, out SteamUgcItemInstallInfo installInfo)` | Inherited documentation. |
| Method | `IReadOnlyList<string> ListContentFiles(ulong publishedFileId, string? relativeSubdirectory)` | Inherited documentation. |
| Method | `IReadOnlyList<ulong> GetSubscribedItemIds(bool includeLocallyDisabled)` | Inherited documentation. |
| Method | `SteamUgcContentReadResult ReadContentFile(ulong publishedFileId, string relativePath)` | Inherited documentation. |
| Method | `SteamUgcItemState GetItemState(ulong publishedFileId)` | Inherited documentation. |
| Method | `string SeedItem(ulong publishedFileId, string title, string description, IReadOnlyDictionary<string, byte[]>? files, IReadOnlyList<string>? tags, bool subscribed, bool installed, bool disabledLocally, ulong? ownerSteamId)` | — |
| Method | `Task<SteamUgcOperationResult> DownloadItemAsync(ulong publishedFileId, bool highPriority, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamUgcOperationResult> SubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamUgcOperationResult> UnsubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamUgcQueryResult> QueryItemsAsync(IReadOnlyList<ulong> publishedFileIds, CancellationToken cancellationToken)` | Inherited documentation. |

### `NullSteamUgcClient` {#type-gframework-networking-steam-ugc-nullsteamugcclient}

`public sealed class NullSteamUgcClient`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsAvailable { get; }` | Inherited documentation. |
| Property | `NullSteamUgcClient Instance { get; }` | — |
| Method | `bool TryGetItemInstallInfo(ulong publishedFileId, out SteamUgcItemInstallInfo installInfo)` | Inherited documentation. |
| Method | `IReadOnlyList<string> ListContentFiles(ulong publishedFileId, string? relativeSubdirectory)` | Inherited documentation. |
| Method | `IReadOnlyList<ulong> GetSubscribedItemIds(bool includeLocallyDisabled)` | Inherited documentation. |
| Method | `SteamUgcContentReadResult ReadContentFile(ulong publishedFileId, string relativePath)` | Inherited documentation. |
| Method | `SteamUgcItemState GetItemState(ulong publishedFileId)` | Inherited documentation. |
| Method | `Task<SteamUgcOperationResult> DownloadItemAsync(ulong publishedFileId, bool highPriority, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamUgcOperationResult> SubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamUgcOperationResult> UnsubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamUgcQueryResult> QueryItemsAsync(IReadOnlyList<ulong> publishedFileIds, CancellationToken cancellationToken)` | Inherited documentation. |

### `SteamUgcContentReadResult` {#type-gframework-networking-steam-ugc-steamugccontentreadresult}

`public sealed class SteamUgcContentReadResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamUgcContentReadResult(bool Success, ulong PublishedFileId, string RelativePath, byte[]? Content, SteamUgcFailureKind FailureKind, string? ErrorMessage)` | — |
| Property | `bool Success { get; init; }` | — |
| Property | `byte[]? Content { get; init; }` | — |
| Property | `SteamUgcFailureKind FailureKind { get; init; }` | — |
| Property | `string RelativePath { get; init; }` | — |
| Property | `string? ErrorMessage { get; init; }` | — |
| Property | `ulong PublishedFileId { get; init; }` | — |

### `SteamUgcFailureKind` {#type-gframework-networking-steam-ugc-steamugcfailurekind}

`public enum SteamUgcFailureKind`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AccessDenied` | — |
| Field | `Cancelled` | — |
| Field | `InvalidRequest` | — |
| Field | `IoFailure` | — |
| Field | `None` | — |
| Field | `NotFound` | — |
| Field | `NotInstalled` | — |
| Field | `Timeout` | — |
| Field | `Unavailable` | — |
| Field | `Unknown` | — |

### `SteamUgcItemDetails` {#type-gframework-networking-steam-ugc-steamugcitemdetails}

`public sealed class SteamUgcItemDetails`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamUgcItemDetails(ulong PublishedFileId, string Title, string Description, ulong OwnerSteamId, IReadOnlyList<string> Tags, DateTimeOffset? CreatedAtUtc, DateTimeOffset? UpdatedAtUtc, ulong TotalFileSizeBytes, SteamUgcItemState State, string? InstallDirectory)` | — |
| Property | `DateTimeOffset? CreatedAtUtc { get; init; }` | — |
| Property | `DateTimeOffset? UpdatedAtUtc { get; init; }` | — |
| Property | `IReadOnlyList<string> Tags { get; init; }` | — |
| Property | `SteamUgcItemState State { get; init; }` | — |
| Property | `string Description { get; init; }` | — |
| Property | `string Title { get; init; }` | — |
| Property | `string? InstallDirectory { get; init; }` | — |
| Property | `ulong OwnerSteamId { get; init; }` | — |
| Property | `ulong PublishedFileId { get; init; }` | — |
| Property | `ulong TotalFileSizeBytes { get; init; }` | — |

### `SteamUgcItemInstallInfo` {#type-gframework-networking-steam-ugc-steamugciteminstallinfo}

`public readonly struct SteamUgcItemInstallInfo`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamUgcItemInstallInfo(ulong PublishedFileId, bool IsInstalled, string InstallDirectory, ulong SizeOnDiskBytes, DateTimeOffset? UpdatedAtUtc, SteamUgcItemState State)` | — |
| Property | `bool IsInstalled { get; init; }` | — |
| Property | `DateTimeOffset? UpdatedAtUtc { get; init; }` | — |
| Property | `SteamUgcItemState State { get; init; }` | — |
| Property | `string InstallDirectory { get; init; }` | — |
| Property | `ulong PublishedFileId { get; init; }` | — |
| Property | `ulong SizeOnDiskBytes { get; init; }` | — |

### `SteamUgcItemState` {#type-gframework-networking-steam-ugc-steamugcitemstate}

`public enum SteamUgcItemState`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `DisabledLocally` | — |
| Field | `Downloading` | — |
| Field | `DownloadPending` | — |
| Field | `Installed` | — |
| Field | `LegacyItem` | — |
| Field | `NeedsUpdate` | — |
| Field | `None` | — |
| Field | `Subscribed` | — |

### `SteamUgcOperationResult` {#type-gframework-networking-steam-ugc-steamugcoperationresult}

`public readonly struct SteamUgcOperationResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamUgcOperationResult(bool Success, ulong PublishedFileId, SteamUgcFailureKind FailureKind, string? ErrorMessage)` | — |
| Property | `bool Success { get; init; }` | — |
| Property | `SteamUgcFailureKind FailureKind { get; init; }` | — |
| Property | `string? ErrorMessage { get; init; }` | — |
| Property | `ulong PublishedFileId { get; init; }` | — |
| Method | `SteamUgcOperationResult Failed(ulong publishedFileId, SteamUgcFailureKind failureKind, string? errorMessage)` | — |
| Method | `SteamUgcOperationResult Succeeded(ulong publishedFileId)` | — |

### `SteamUgcQueryResult` {#type-gframework-networking-steam-ugc-steamugcqueryresult}

`public sealed class SteamUgcQueryResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamUgcQueryResult(bool Success, IReadOnlyList<SteamUgcItemDetails> Items, SteamUgcFailureKind FailureKind, string? ErrorMessage)` | — |
| Property | `bool Success { get; init; }` | — |
| Property | `IReadOnlyList<SteamUgcItemDetails> Items { get; init; }` | — |
| Property | `SteamUgcFailureKind FailureKind { get; init; }` | — |
| Property | `string? ErrorMessage { get; init; }` | — |

### `SteamworksUgcClient` {#type-gframework-networking-steam-ugc-steamworksugcclient}

`public sealed class SteamworksUgcClient`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SteamworksUgcClient(Func<bool> availabilityProbe, TimeSpan? operationTimeout, Action<string>? log)` | — |
| Property | `bool IsAvailable { get; }` | Inherited documentation. |
| Method | `bool TryGetItemInstallInfo(ulong publishedFileId, out SteamUgcItemInstallInfo installInfo)` | Inherited documentation. |
| Method | `IReadOnlyList<string> ListContentFiles(ulong publishedFileId, string? relativeSubdirectory)` | Inherited documentation. |
| Method | `IReadOnlyList<ulong> GetSubscribedItemIds(bool includeLocallyDisabled)` | Inherited documentation. |
| Method | `SteamUgcContentReadResult ReadContentFile(ulong publishedFileId, string relativePath)` | Inherited documentation. |
| Method | `SteamUgcItemState GetItemState(ulong publishedFileId)` | Inherited documentation. |
| Method | `Task<SteamUgcOperationResult> DownloadItemAsync(ulong publishedFileId, bool highPriority, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamUgcOperationResult> SubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamUgcOperationResult> UnsubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<SteamUgcQueryResult> QueryItemsAsync(IReadOnlyList<ulong> publishedFileIds, CancellationToken cancellationToken)` | Inherited documentation. |
