# GeWuYou.GFramework.Networking.Steam

[简体中文](#简体中文) · [English](#english)

## 简体中文

为 GFramework 提供引擎无关的 Steamworks 对等传输、大厅与云存档平台以及纯 .NET 无头回环测试运行时，让你无需在共享逻辑层引入 `GodotSharp`，即可在 CI 中验证 Steam 联机与云存行为。

- **Steam 传输与 SDR（`Transport/`）**：`SteamPeerTransport<TEnvelope>` 支持 `IPeerBroadcastReport<TEnvelope>`、`IPeerTransportDiagnostics`、`TryGetPeerSteamId`、`ISteamSocketsBackend.IsDisposed`、半开握手超时驱逐（`PendingHandshakeTimeoutSeconds`）、重连陈旧句柄先驱逐（`1004` / `SupersededByReconnect`），以及 SDR 中继就绪等待助手 `SteamRelayNetworkHelper`。
- **大厅、统计成就、排行榜、工坊与 Rich Presence（`Lobby/`、`Leaderboards/`、`Ugc/`）**：`ISteamPlatform` / `SteamworksPlatform` 覆盖 `FriendsOnly`/`Public`/`Private` 大厅（支持 `CreateLobbyAsync(..., initiallyJoinable)` 与切房失败保留原大厅）、`LobbyMemberStateChanged`、实时大厅聊天、读写双侧统计成就与显式 `StoreStats()`、`SteamLeaderboardFailureKind` 结构化排行榜、创意工坊 `ISteamUgcClient`（`SteamworksUgcClient` / `LoopbackDirectoryUgcClient`），以及非破坏性 `SteamRichPresenceHelper`。
- **Steam 云存档（`Storage/`）**：`ISteamRemoteStorage`、`SteamworksRemoteStorage`、`SteamCloudStorage`（实现全异步 `IStorage`）与测试用 `InMemorySteamRemoteStorage`。
- **原生自检与回环验收（`Native/`、`Loopback/`）**：`SteamworksNativeResolver.VerifyNativeBindingsLoadable()` 与 `LoopbackSteamPlatform` / `LoopbackSteamSocketsBackend`。

仅依赖 `GeWuYou.GFramework.Networking.Abstractions` 与 `Steamworks.NET.AnyCPU`（发行最终产物请遵守 Valve Steamworks SDK 许可，切勿提交开发用 `steam_appid.txt`）。

[Steam 联机与平台手册](https://gewuyou.github.io/GFramework/zh-CN/networking/steam.html) · [网络联机总览](https://gewuyou.github.io/GFramework/zh-CN/networking/index.html)

## English

Engine-independent Steamworks peer transport, lobby/achievements/Rich Presence platform, Steam Cloud storage, and pure-.NET loopback test runtime—keeping `GodotSharp` out of networking code while enabling headless CI multiplayer tests.

- **Steam transport & SDR (`Transport/`)**: `SteamPeerTransport<TEnvelope>` with `IPeerBroadcastReport<TEnvelope>`, `IPeerTransportDiagnostics`, `TryGetPeerSteamId`, `ISteamSocketsBackend.IsDisposed`, half-open handshake timeout eviction (`PendingHandshakeTimeoutSeconds`), stale-handle eviction on reconnect (`1004` / `SupersededByReconnect`), and `SteamRelayNetworkHelper`.
- **Lobbies, stats, leaderboards, Workshop UGC & Rich Presence (`Lobby/`, `Leaderboards/`, `Ugc/`)**: `ISteamPlatform` / `SteamworksPlatform` covering `FriendsOnly`/`Public`/`Private` lobbies (`CreateLobbyAsync(..., initiallyJoinable)` and active-lobby preservation), `LobbyMemberStateChanged`, lobby chat, read/write stats & achievements with `StoreStats()`, structured `SteamLeaderboardFailureKind`, Workshop `ISteamUgcClient` (`SteamworksUgcClient` / `LoopbackDirectoryUgcClient`), and `SteamRichPresenceHelper`.
- **Steam Cloud storage (`Storage/`)**: `ISteamRemoteStorage`, `SteamworksRemoteStorage`, `SteamCloudStorage` (implementing async-only `IStorage`), and `InMemorySteamRemoteStorage`.
- **Native self-check & loopback (`Native/`, `Loopback/`)**: `SteamworksNativeResolver.VerifyNativeBindingsLoadable()` plus `LoopbackSteamPlatform` / `LoopbackSteamSocketsBackend`.

Depends only on `GeWuYou.GFramework.Networking.Abstractions` and `Steamworks.NET.AnyCPU` (comply with Valve Steamworks SDK redistribution terms when shipping, and never commit `steam_appid.txt`).

[Steam Networking & Platform Manual](https://gewuyou.github.io/GFramework/networking/steam.html) · [Networking Overview](https://gewuyou.github.io/GFramework/networking/index.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Networking.Steam
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Networking.Steam.Storage;

var remote = new InMemorySteamRemoteStorage(); // Replace with SteamworksRemoteStorage in production.
var storage = new SteamCloudStorage(remote, keyPrefix: "saves");
await storage.WriteAsync("slot1.json", "{\"level\":1}");
string payload = await storage.ReadAsync<string>("slot1.json");
```
