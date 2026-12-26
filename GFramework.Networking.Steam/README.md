# Networking.Steam

[简体中文](#简体中文) · [English](#english)

## 简体中文

为 GFramework 提供引擎无关的 Steamworks 对等传输（`SteamPeerTransport<TEnvelope>`）、通用大厅生命周期平台（`ISteamPlatform` / `SteamworksPlatform`）、跨平台原生库解析与绑定自检（`SteamworksNativeResolver`）以及零引擎依赖的纯 .NET 本机回环测试运行时（`LoopbackSteamPlatform` / `LoopbackSteamSocketsBackend`）。

`GFramework.Networking.Steam` 仅依赖 `GFramework.Networking.Abstractions` 与 `Steamworks.NET.AnyCPU`（SDK v1.62 兼容线），不依赖 `GodotSharp`，也不会向 `GFramework.Core`、`GFramework.Game`、`GFramework.Godot` 或 `GFramework.Networking` 引入任何 Steam 依赖。

Steam 传输实现可选的 `IPeerBroadcastReport<TEnvelope>`，提供主机广播中各原生连接的本地提交结果；可通过 `SteamPeerTransportOptions.TimeoutInitialMs` / `TimeoutConnectedMs` 按需放宽 Valve SDR 超时（放宽 `TimeoutInitialMs` 时需同步调整 `ConnectTimeoutSeconds`，默认 12 秒），并在 `Disconnected` / `PeerDisconnected` 事件中读取可选的 `TransportErrorCode` 与 `DiagnosticReason` 辅助排障。主机侧还支持通过 `SteamPeerTransport<TEnvelope>.TryGetPeerSteamId(int peerId, out ulong steamId)` 查询已连接对等体的非零 64 位 SteamID（客机模式传入 `NetworkingConstants.HostPeerId` 查询目标主机；待握手、断连、已驱逐、已释放或未知对等体均返回 `false` 与 `0`）；当同一远端 SteamID 在主机感知旧句柄超时前发起重连时，主机会在 `maxClients` 上限校验之前先驱逐陈旧的待握手或已连接句柄（原因码 `1004` / `superseded_by_reconnect`，已连接句柄先触发断连事件），避免满房会话因旧句柄占坑而误报 `1001` / `room_full`。

### 主要目录

- `Native/`：`SteamworksNativeResolver`，负责跨平台预加载 `steam_api` 原生库、按安全顺序初始化内置解析器，并提供 `VerifyNativeBindingsLoadable()` 供 CI 烟测。
- `Transport/`：`SteamPeerTransport<TEnvelope>`、`SteamPeerTransportOptions`、`SteamSocketConfigOptions`、`SteamConnectionDiagnostics`、`ISteamSocketsBackend`、`SteamworksSocketsBackend`、`SteamConnectionState`、`SteamSocketEvent` 以及 SDR 中继就绪快照与等待助手（`SteamRelayNetworkAvailability`、`SteamRelayNetworkStatus`、`SteamRelayNetworkHelper`）。
- `Lobby/`：`ISteamPlatform`（含 `FriendsOnly` / `Public` / `Private` 大厅生命周期、大厅成员变更事件 `LobbyMemberStateChanged`、实时大厅聊天 `LobbyChatMessageReceived` / `SendLobbyChatMessageAsync`、当前语言查询、大厅成员校验、AppID/DLC 权益查询、商店 Overlay、读写双侧统计与成就 `TryGetStat` / `GetAchievement` / `ClearAchievement` / `IndicateAchievementProgress`、SDR 就绪查询 `EnsureRelayNetworkAccess` / `GetRelayNetworkStatus` 以及非破坏性 `steam_display` Rich Presence 助手 `SteamRichPresenceHelper`）、`SteamworksPlatform`、`NullSteamPlatform`、`SteamPlatformOptions`、`SteamLobbyQueryOptions`、`SteamLobbySnapshot` 与 `SteamEndpointAddress`。
- `Storage/`：`ISteamRemoteStorage`、`SteamworksRemoteStorage`、`InMemorySteamRemoteStorage`、`NullSteamRemoteStorage`、`SteamCloudStorage`（实现 `IStorage`）、`SteamCloudFileInfo` 与 `SteamCloudQuota`。
- `Loopback/`：`LoopbackSteamPlatform`、`LoopbackSteamSocketsBackend`、`LoopbackSteamOptions` 与 `SteamAchievementProgress`，支持无 Steam 客户端环境下的单进程与双进程自动化联机验收。

### 最小接入路径

1. 共享领域工程保持只引用 `GeWuYou.GFramework.Networking.Abstractions`（或 `GeWuYou.GFramework.Networking`），面向 `IPeerTransport<TEnvelope>` 与 `IPacketCodec<TEnvelope>` 编程。
2. 宿主工程安装 `GeWuYou.GFramework.Networking.Steam`，在启动阶段创建 `SteamworksPlatform`（或测试模式下的 `LoopbackSteamPlatform`）并调用 `Initialize()`，主循环每帧调用 `RunCallbacks()`。
3. 宿主自行维护业务大厅元数据字典与 UI；通过 `CreateHostTransport<TEnvelope>` / `CreateClientTransport<TEnvelope>` 获取与 `IPeerTransport<TEnvelope>` 兼容的 Steam 传输实例。
4. 在本地无头验收中调用 `SteamworksNativeResolver.VerifyNativeBindingsLoadable(...)` 守卫原生库与 P/Invoke 绑定回归。

### 第三方许可说明

本包通过 NuGet 传递引用 `Steamworks.NET.AnyCPU`（MIT 许可），其发行包内含 Valve Steamworks SDK 原生可再分发二进制组件；分发最终游戏产物时请遵守 Valve Steamworks SDK 许可条款，且切勿将开发测试用 `steam_appid.txt` 提交至代码仓库或正式发行包。

[查看使用说明](https://gewuyou.github.io/GFramework/zh-CN/networking/#steam-transport)

## English

Provides an engine-independent Steamworks peer transport (`SteamPeerTransport<TEnvelope>`), generic lobby platform (`ISteamPlatform` / `SteamworksPlatform`), cross-platform native library resolver and binding self-check (`SteamworksNativeResolver`), and pure .NET local loopback test runtime (`LoopbackSteamPlatform` / `LoopbackSteamSocketsBackend`) for GFramework.

`GFramework.Networking.Steam` depends only on `GFramework.Networking.Abstractions` and `Steamworks.NET.AnyCPU` (SDK v1.62 compatibility baseline). It takes no `GodotSharp` dependency and keeps `GFramework.Core`, `GFramework.Game`, `GFramework.Godot`, and `GFramework.Networking` free of Steam dependencies.

The Steam transport implements the optional `IPeerBroadcastReport<TEnvelope>` capability to report the local submission outcome on each attempted native connection. It also supports optional Valve SDR timeout overrides (`TimeoutInitialMs` and `TimeoutConnectedMs` on `SteamPeerTransportOptions`—note that extending `TimeoutInitialMs` does not raise the default 12-second `ConnectTimeoutSeconds` guard) and exposes optional `TransportErrorCode` and `DiagnosticReason` fields on `Disconnected` and `PeerDisconnected` event arguments for diagnostics. Callers can query the non-zero 64-bit SteamID of any currently connected peer via `SteamPeerTransport<TEnvelope>.TryGetPeerSteamId(int peerId, out ulong steamId)` (using `NetworkingConstants.HostPeerId` on clients; returns `false` and `0` for pending, disconnected, evicted, disposed, or unknown peers). When the same remote SteamID reconnects before the host observes timeout on the previous handle, the host evicts the stale pending or connected handle (`1004` / `superseded_by_reconnect`, raising disconnect events for an evicted connected peer first) before checking the `maxClients` capacity limit so full-room reconnects are not rejected as `1001` / `room_full`.

### Main Subdirectories

- `Native/`: `SteamworksNativeResolver`, preloading native `steam_api` binaries across platforms, initializing the built-in resolver in safe static-constructor order, and exposing `VerifyNativeBindingsLoadable()` for CI smoke verification.
- `Transport/`: `SteamPeerTransport<TEnvelope>`, `SteamPeerTransportOptions`, `SteamSocketConfigOptions`, `SteamConnectionDiagnostics`, `ISteamSocketsBackend`, `SteamworksSocketsBackend`, `SteamConnectionState`, `SteamSocketEvent`, and SDR readiness helpers (`SteamRelayNetworkAvailability`, `SteamRelayNetworkStatus`, `SteamRelayNetworkHelper`).
- `Lobby/`: `ISteamPlatform` (`FriendsOnly` / `Public` / `Private` lobby lifecycle, live `LobbyMemberStateChanged` and `LobbyChatMessageReceived` / `SendLobbyChatMessageAsync`, game language query, lobby membership check, app/DLC subscription check, store overlay helper, read/write stats and achievements via `TryGetStat` / `GetAchievement` / `ClearAchievement` / `IndicateAchievementProgress`, SDR readiness via `EnsureRelayNetworkAccess` / `GetRelayNetworkStatus`, and non-destructive `steam_display` Rich Presence via `SteamRichPresenceHelper`), `SteamworksPlatform`, `NullSteamPlatform`, `SteamPlatformOptions`, `SteamLobbyQueryOptions`, `SteamLobbySnapshot`, and `SteamEndpointAddress`.
- `Storage/`: `ISteamRemoteStorage`, `SteamworksRemoteStorage`, `InMemorySteamRemoteStorage`, `NullSteamRemoteStorage`, `SteamCloudStorage` (implementing `IStorage`), `SteamCloudFileInfo`, and `SteamCloudQuota`.
- `Loopback/`: `LoopbackSteamPlatform`, `LoopbackSteamSocketsBackend`, `LoopbackSteamOptions`, and `SteamAchievementProgress` for deterministic single-process and multi-process automated multiplayer verification without a live Steam client.

### Minimal Adoption Path

1. Keep shared domain libraries referencing only `GeWuYou.GFramework.Networking.Abstractions` (or `GeWuYou.GFramework.Networking`) against `IPeerTransport<TEnvelope>` and `IPacketCodec<TEnvelope>`.
2. Install `GeWuYou.GFramework.Networking.Steam` in the host project, construct `SteamworksPlatform` (or `LoopbackSteamPlatform` in automated tests), call `Initialize()`, and pump `RunCallbacks()` once per main-loop tick.
3. Map application-specific lobby metadata dictionaries and UI in the host, and obtain `IPeerTransport<TEnvelope>` instances via `CreateHostTransport<TEnvelope>` and `CreateClientTransport<TEnvelope>`.
4. Invoke `SteamworksNativeResolver.VerifyNativeBindingsLoadable(...)` in headless smoke tests to guard against native library or resolver regressions.

### Third-Party Notice

This package transitively references `Steamworks.NET.AnyCPU` (MIT license), which bundles Valve Steamworks SDK native redistributables. Follow Valve's Steamworks SDK license terms when shipping game builds, and never commit development `steam_appid.txt` files into source control or production release exports.

[Read the guide](https://gewuyou.github.io/GFramework/networking/#steam-transport)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Networking.Steam
```
