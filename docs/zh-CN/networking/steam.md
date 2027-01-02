---
title: "Steam 联机、大厅与平台能力"
description: "通过引擎无关的 GeWuYou.GFramework.Networking.Steam 接入 Steamworks SDR 对等传输、大厅成员事件与聊天、Steam Cloud、统计成就、SDR 就绪检测与非破坏性 Rich Presence。"
packages: ["GeWuYou.GFramework.Networking.Steam", "GeWuYou.GFramework.Networking", "GeWuYou.GFramework.Networking.Abstractions"]
host: ".NET 10; Godot 4.8 (.NET 10)"
key_apis: ["ISteamPlatform", "SteamworksPlatform", "NullSteamPlatform", "LoopbackSteamPlatform", "SteamworksNativeResolver", "SteamPeerTransport<TEnvelope>", "SteamPeerTransportOptions", "IPeerTransportDiagnostics", "SteamworksSocketsBackend", "SteamLobbyVisibility", "ISteamRemoteStorage", "SteamCloudStorage", "SteamRelayNetworkStatus", "SteamRelayNetworkHelper", "SteamRichPresenceHelper", "ISteamLeaderboardClient", "SteamworksLeaderboardClient", "InMemorySteamLeaderboardClient", "ISteamUgcClient", "SteamworksUgcClient", "LoopbackDirectoryUgcClient", "PooledBinaryWriter", "BinarySpanReader"]
difficulty: "advanced"
---

# Steam 联机、大厅与平台能力 {#overview}

一旦游戏准备走 Steam 发行，你会马上撞上一连串和玩法本身无关、但每一项都能卡住发售的工程问题：玩家都在多层家庭 NAT 后面，不可能要求他们手动映射端口；好友想直接在 Steam 列表里点「加入游戏」；Windows/Linux/macOS 打包后 `steam_api` 原生库路径一不对就在静态构造阶段直接炸崩；更麻烦的是，CI 流水线里没有登录好的 Steam 客户端，难道联机功能每次只能靠人工双开测吗？

`GeWuYou.GFramework.Networking.Steam` 把这些问题整合成一套**零 `GodotSharp` 依赖**（`net10.0`）的纯 .NET 方案：它一边对接真实的 Steamworks SDK（Valve SDR 中继、大厅、聊天、Cloud、统计成就与 Rich Presence），一边提供与生产行为一致的 `LoopbackSteamPlatform` 本机回环运行时，让你在无 Steam 客户端的 CI 和本地终端里也能跑通端到端联机回归。

```bash
dotnet add package GeWuYou.GFramework.Networking.Steam
```

## 何时使用与何时不必使用 {#when-to-use}

- **适合使用**：
  - 计划上架 Steam 的合作或对战游戏，希望免费利用 Valve SDR（Steam Datagram Relay）做 NAT 穿透与中继保护，无需自建中继服务器；
  - 需要把 Steam 联机与局域网 ENet 统一到同一套 `IPeerTransport<TEnvelope>` 契约之下；
  - 即便是单机 Steam 游戏，也可以直接使用它的 `SteamCloudStorage`（实现 `IStorage`）、统计成就读写、DLC 权益判定和非破坏性 Rich Presence。
- **不必使用**：
  - 仅面向非 Steam 平台（纯移动端、网页或完全脱离 Steam 生态的独立发行）；
  - 只需要本地局域网直连（直接用[Godot ENet 与局域网发现](./enet-lan.md)即可）。

## 平台运行时选择与原生库加载 {#platform-runtime}

整个包围绕统一的 `ISteamPlatform` 接口提供三种可无缝切换的运行时实现：

| 实现类 | 命名空间 | `DiagnosticsMode` | 适用场景 |
| --- | --- | --- | --- |
| `SteamworksPlatform` | `GFramework.Networking.Steam.Lobby` | `"native"`（就绪）/ `"disabled"` | 真实 Steam 生产与联调环境（基于 `Steamworks.NET.AnyCPU`） |
| `LoopbackSteamPlatform` | `GFramework.Networking.Steam.Loopback` | `"mock"` | 无 Steam 客户端的单进程或双进程联机验收（本机 TCP 回环 + 共享目录协调） |
| `NullSteamPlatform` | `GFramework.Networking.Steam.Lobby` | `"disabled"` | 非 Steam 构建、离线降级或无需平台能力的纯单机测试桩 |

### 安全的跨平台原生库解析（`SteamworksNativeResolver`） {#native-resolver}

`Steamworks.NET.AnyCPU` 会在 `Steamworks.NativeMethods` 的静态构造函数中调用 `NativeLibrary.SetDllImportResolver`。如果宿主代码提前抢占了该程序集的解析器槽位，运行期会直接抛出 `TypeInitializationException`。

`SteamworksNativeResolver` 按安全顺序解决这一问题：先按当前 RID（`win-x64`、`linux-x64`、`osx-arm64` 等）从搜索根目录预加载原生 `steam_api` 库，再显式触发 `Steamworks.NativeMethods` 静态构造，最后仅在尚未注册解析器时挂载兜底解析器：

- 启动阶段或 CI 无头冒烟测试中，可调用 `SteamworksNativeResolver.VerifyNativeBindingsLoadable(additionalSearchRoots)` 验证原生绑定可正常加载（不要求本机启动了 Steam 客户端）；
- 调用 `platform.Initialize()` 后，若 `platform.IsAvailable` 为 `false`，可通过结构化的 `platform.InitFailureKind` 精确区分失败原因：`NotRunning`、`VersionMismatch`、`RestartRequired`、`NativeLoadFailed` 或 `Failed`，并直接把 `platform.StatusNotice`（`LocalizedMessage`）展示给玩家。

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
                SimulatedGameLanguage = "schinese"
            });
            mockPlatform.Initialize();
            return mockPlatform;
        }

        // 先验证跨平台原生 steam_api 动态库可加载（不要求 Steam 客户端已打开）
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

## Steam 大厅、成员事件与聊天 {#lobbies-and-chat}

`ISteamPlatform` 把大厅生命周期、公开房检索、好友邀请、成员进出事件和大厅聊天收口在同一套异步与事件接口下：

- **三种大厅可见性（`SteamLobbyVisibility`）**：
  - `FriendsOnly`：仅限好友可见，或凭邀请/64 位大厅码加入；
  - `Public`：可被 `RequestPublicLobbiesAsync(SteamLobbyQueryOptions)` 按字符串过滤条件检索；
  - `Private`：私有大厅，不对公开列表和好友浏览暴露，仅限受邀玩家通过好友邀请或大厅码加入。
- **两阶段公开大厅发布**：创建公开房时，推荐使用扩展方法 `SteamPlatformLobbyExtensions.CreateAndPublishPublicLobbyAsync`。它会先以非公开状态建房并写入完整初始元数据（游戏标识、协议版本、地图等），再切换为 `SteamLobbyVisibility.Public` 并开放加入，避免陌生玩家在元数据还没写完时误连进半成品房间。
- **实时成员变更与大厅聊天**：
  - 订阅 `LobbyMemberStateChanged`（事件载荷 `SteamLobbyMemberStateChangedEventArgs` 提供 `LobbyId`、`MemberSteamId`、`ActingSteamId` 与按位标志 `SteamLobbyMemberStateChange`：`Entered`、`Left`、`Disconnected`、`Kicked`、`Banned`）；
  - 订阅 `LobbyChatMessageReceived`（事件载荷 `SteamLobbyChatMessageEventArgs` 提供 `LobbyId`、`SenderSteamId`、`Message`、`RawPayload`、`ChatMessageId`），并通过 `SendLobbyChatMessageAsync(lobbyId, message)` 向大厅广播 UTF-8 文本消息；
  - 随时用 `IsLobbyMember(lobbyId, steamId)` 查询某位玩家是否仍在大厅内，用 `OpenInviteOverlay(lobbyId)` 拉起 Steam 好友邀请面板，并订阅 `LobbyJoinRequested` 处理玩家点击好友邀请进入房间的回调。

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

        // 发起异步大厅任务后，在等待完成期间必须持续泵取 RunCallbacks()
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

## SDR 对等传输与中继就绪 {#sdr-transport}

Valve SDR（Steam Datagram Relay）首次启动时需要拉取中继拓扑配置并完成节点测速。如果游戏刚启动就立刻发起对等连接，可能会在默认建连超时内来不及拿到中继路由。

```mermaid
flowchart LR
    Init["platform.Initialize()"] --> Warmup["EnsureRelayNetworkAccess() / WaitForRelayNetworkReadyAsync()"]
    Warmup --> Lobby["CreateLobbyAsync / JoinLobbyAsync"]
    Lobby --> Transport["CreateHostTransport / CreateClientTransport"]
    Transport --> Backend["SteamworksSocketsBackend (生产) 或 LoopbackSteamSocketsBackend (回环)"]
    Backend --> Loop["每帧 RunCallbacks() + transport.Poll(delta)"]
```

### 预热与查询 SDR 就绪状态 {#sdr-readiness}

- 尽早在进入联机大厅界面时调用 `platform.EnsureRelayNetworkAccess()` 触发后台预热；
- 随时调用 `platform.GetRelayNetworkStatus()` 读取 `SteamRelayNetworkStatus`（包含 `Availability`、`NetworkConfigAvailability`、`AnyRelayAvailability`、`IsPingMeasurementInProgress`、`IsReady`、`IsTerminalFailure`）；
- 或使用异步助手 `SteamRelayNetworkHelper.WaitForRelayNetworkReadyAsync(platform, timeout, pollInterval, pumpCallbacks, cancellationToken)` 等待中继就绪或进入终态失败。在主线程调用时传入 `pumpCallbacks: true` 即可自动泵取回调。

### `SteamPeerTransport<TEnvelope>` 与 `SteamworksSocketsBackend` {#peer-transport}

通过 `platform.CreateHostTransport(codec, lobbyId, maxClients, options)` 或 `CreateClientTransport(codec, lobbyId, hostSteamId, options)` 获取 `SteamPeerTransport<TEnvelope>`（生产环境下自动绑定 `SteamworksSocketsBackend`，回环环境下绑定 `LoopbackSteamSocketsBackend`）：

- **`Close()` 与 `Dispose()` 的关键区别**：`Close()` 仅关闭当前活跃套接字，**保留客机重连目标与 Steam 大厅归属**，专门配合局内断线重连宽限窗口使用；只有调用 `Dispose()` 才会触发关联大厅退房并释放底层后端。
- **重连自动顶替旧句柄**：当同一远端 SteamID 在主机还没检测到旧连接超时前就发起重连，主机会在 `maxClients` 满员检查之前，先以原因码 `1004` / `superseded_by_reconnect` 驱逐该 SteamID 的旧待握手或已连接句柄（若已连接会先派发 `PeerDisconnected` 与 `Disconnected`），避免满房会话因旧连接占坑而误报 `1001` / `room_full`。
- **底层 SDR 参数调优**：通过 `SteamPeerTransportOptions` 按需配置 `SendBufferSizeBytes`、`SendRateMinBytesPerSecond`、`SendRateMaxBytesPerSecond`、`TimeoutInitialMs`、`TimeoutConnectedMs`、`MaxPacketsPerPoll`（默认 `256`）与 `MaxDeferredInboundPacketsPerPeer`（默认 `512`，超出上限断开连接防止入站洪泛）。
- **实时诊断与 SteamID 反查**：
  - `SteamPeerTransport<TEnvelope>` 实现 `IPeerTransportDiagnostics`：可通过 `TryCapturePeerDiagnostics(peerId, out PeerTransportDiagnosticsSnapshot)` 与 `CaptureTransportDiagnostics()` 采集引擎无关的 RTT、EWMA 抖动、丢包率、发送队列深度、待发字节、吞吐速率与最近心跳/收包时间；
  - 原有 `TryGetPeerDiagnostics(peerId, out SteamConnectionDiagnostics diagnostics)` 保持 100% 兼容，继续提供底层 SDR 队列与链路质量原始字段；
  - `TryGetPeerSteamId(peerId, out ulong steamId)`：主机模式传入远端 `peerId`，客机模式传入 `NetworkingConstants.HostPeerId`，获取已连接对等体的非零 64 位 SteamID（未连接、已驱逐或未知对等体返回 `false` 与 `0`）；
  - 发送失败时 `PacketSendFailed` 上报精确错误码（如 `steam_limit_exceeded`），断连时 `Disconnected` / `PeerDisconnected` 的 `TransportErrorCode` 与 `DiagnosticReason` 可直接记入排障日志。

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
        // 在 Steam 主线程等待 SDR 中继就绪（开启 pumpCallbacks 自动泵取回调）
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
            // 放宽底层 SDR 初始握手超时时，同步提高客机侧 ConnectTimeoutSeconds（默认 12 秒）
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

## Steam Cloud 远端存储 {#cloud-storage}

`ISteamPlatform.RemoteStorage` 暴露了跨三种运行时一致的 `ISteamRemoteStorage`（分别由 `SteamworksRemoteStorage`、`InMemorySteamRemoteStorage` 与 `NullSteamRemoteStorage` 实现），支持文件读写、枚举（`ListFiles()` 返回 `SteamCloudFileInfo`）与配额查询（`TryGetQuota(out SteamCloudQuota)`）。

如果你已经在使用 GFramework 的 `IStorage` 存档体系（参见[持久化存储](../game/storage.md)），直接用 `SteamCloudStorage` 包装 `platform.RemoteStorage` 即可零改造成本接入 Steam Cloud：

- 读写 `byte[]` 与 `string` 无需注入序列化器；读写强类型存档 DTO 时传入 `ISerializer`；
- 可选 `keyPrefix`（如 `"saves"`）帮你隔离命名空间，所有路径都会经过规范化与路径穿越守卫（拒绝 `..`、`.` 以及含冒号 `:` 的非法路径）。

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

## 统计、成就、语言与非破坏性 Rich Presence {#stats-achievements-presence}

除了联机和云存档，`ISteamPlatform` 还统一封装了发售游戏最常用的平台外围能力，而且在 `LoopbackSteamPlatform` 上同样可被单元测试断言：

- **读写双侧统计与成就**：
  - 统计读写：`SetStat(string statName, int value, bool storeStats = true)`、`SetStat(string statName, float value, bool storeStats = true)`、`TryGetStat(string statName, out int value)`、`TryGetStat(string statName, out float value)`；
  - 成就管理：`UnlockAchievement(string achievementId)`、`SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)`、`GetAchievement(string achievementId, out bool achieved)`、`ClearAchievement(string achievementId, bool storeStats = true)`（适合开发期重置测试）以及触发 Steam 原生进度弹窗的 `IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress)`。
- **语言、DLC 权益与商店跳转**：`GetCurrentGameLanguage()`（返回如 `"schinese"`、`"english"`）、`IsSubscribedApp(uint appId)` 与 `OpenStoreOverlay(uint appId)`。
- **非破坏性 `steam_display` Rich Presence（`SteamRichPresenceHelper`）**：在 Steamworks 里，大厅的「通过好友列表加入游戏」依赖 Rich Presence 里的 `connect` 键。如果代码直接调用原生 `ClearRichPresence()`，好友加入按钮会瞬间消失。`SteamRichPresenceHelper`（以及底层 `SetRichPresenceKey`、`SetRichPresenceDisplay`、`ClearRichPresenceKeys`）只追踪和清理自己写入的展示令牌与替换键，**绝不覆写或误清 `connect` 或其他外部键**。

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

        // 仅更新 steam_display 与自定义替换令牌，保留大厅 connect 键不被破坏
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
        // 只清除本助手写入的展示令牌，绝不误清大厅 connect 键
        _richPresence.ClearDisplay();
    }
}
```

## Steam 排行榜客户端（`ISteamLeaderboardClient`） {#leaderboards}

通过 `ISteamPlatform.Leaderboards` 访问统一排行榜接口：生产环境自动绑定 `SteamworksLeaderboardClient`，无 Steam 客户端测试环境使用 `LoopbackSteamPlatform` 内置的 `InMemorySteamLeaderboardClient`，非 Steam 降级环境使用 `NullSteamLeaderboardClient`：

```csharp
using GFramework.Networking.Steam.Leaderboards;

var upload = await platform.Leaderboards.UploadScoreAsync(
    new SteamLeaderboardUploadRequest("daily_challenge", Score: 12500, SteamLeaderboardUploadMethod.KeepBest));

var entries = await platform.Leaderboards.QueryEntriesAsync(
    new SteamLeaderboardQueryRequest("daily_challenge", SteamLeaderboardQueryScope.Global, RangeStart: 1, RangeEnd: 10));
```

- **默认实现**：`ISteamPlatform.Leaderboards` 提供默认接口实现（返回 `NullSteamLeaderboardClient.Instance`），自定义 `ISteamPlatform` 实现可按需覆写。

## Steam 创意工坊 / UGC（`ISteamUgcClient`） {#ugc}

通过 `ISteamPlatform.Ugc` 统一访问 Steam 创意工坊订阅列表、安装信息、详情查询与安全内容目录读取：生产环境绑定 `SteamworksUgcClient`，本地回环平台绑定 `LoopbackDirectoryUgcClient`，非 Steam 降级环境回退为 `NullSteamUgcClient`：

- **安全离线降级**：未初始化或无 Steam 运行时环境时，`SteamworksUgcClient` 返回空集合与明确的 `SteamUgcFailureKind.Unavailable` 结构化失败，绝不崩溃。
- **零 Steam 本地目录回环（`LoopbackDirectoryUgcClient`）**：按 `<RootDirectory>/<PublishedFileId>/` 映射条目，支持 `SeedItem(...)` 与手工目录，并在 `ListContentFiles` / `ReadContentFile` 中严格防御 `..` 路径穿越与符号链接越界。

```csharp
using GFramework.Networking.Steam.Ugc;

var subscribedIds = platform.Ugc.GetSubscribedItemIds();
if (subscribedIds.Count > 0 && platform.Ugc.TryGetItemInstallInfo(subscribedIds[0], out var info))
{
    var files = platform.Ugc.ListContentFiles(info.PublishedFileId);
    var manifest = platform.Ugc.ReadContentFile(info.PublishedFileId, "manifest.json");
}
```

## 零 GC 池化二进制编解码器 {#binary-codec}

在自定义高频状态同步报文或回放流中，可使用 `GeWuYou.GFramework.Networking` 提供的 `PooledBinaryWriter`（基于 `ArrayPool<byte>`）与 `BinarySpanReader`（`ref struct`）：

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

- `WriteVarUInt` / `WriteVarUInt64` 按实际 LEB128 编码长度精确预留容量，所有定点数与变长读取均附带严格上下界与截断校验。

## 常见踩坑 {#common-pitfalls}

- **等待 Steam 异步任务时没有泵取 `platform.RunCallbacks()`**：`CreateLobbyAsync`、`JoinLobbyAsync`、`RequestPublicLobbiesAsync` 与好友邀请事件都依赖 Steamworks 回调队列；如果在等待 `Task` 期间阻塞主线程或忘记周期调用 `RunCallbacks()`，任务一定会一直挂到超时。
- **只调高 `TimeoutInitialMs` 却忘了同步调高 `ConnectTimeoutSeconds`**：`SteamPeerTransportOptions.ConnectTimeoutSeconds` 默认为 `12` 秒。在高 RTT 跨区中继场景里，如果只把底层 `TimeoutInitialMs` 调成 `20_000` 毫秒而没提高 `ConnectTimeoutSeconds`，客机状态机仍然会在第 12 秒提前判定建连超时。
- **客机临时掉线时误调 `Dispose()` 代替 `Close()`**：`Dispose()` 会立刻离开关联的 Steam 大厅并释放套接字后端，导致玩家无法在宽限窗口内重连回房。局内掉线等待重连时请使用 `Close()`，确认彻底离开房间时再调用 `Dispose()`。
- **提交 `steam_appid.txt` 或直接调用原生 `ClearRichPresence()`**：本地联调使用的 `steam_appid.txt` 必须保持在 `.gitignore` 中，且绝不要打进 Steam 正式发行包（正式包请改用 `SteamPlatformOptions.RequireSteamRestart` 与 `RestartAppId`）；更新 Rich Presence 时请始终通过 `SteamRichPresenceHelper` 或非破坏性接口操作，防止误删 `connect` 键让好友无法加入大厅。

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "主机席位权威、编解码与状态同步", "description": "将 SteamPeerTransport 与 HostSeatAuthority、重连宽限期与压缩快照结合。", "href": "/networking/authority", "badge": "核心机制"},
  {"title": "Godot ENet 与局域网发现", "description": "为游戏补充离线局域网联机与 UDP 房间广播发现。", "href": "/networking/enet-lan", "badge": "Godot / LAN"},
  {"title": "持久化存储", "description": "了解 IStorage 体系以及如何将 SteamCloudStorage 接入本地/云端存档。", "href": "/game/storage", "badge": "存储"},
  {"title": "接入游戏网络同步", "description": "回顾主机权威消息流、CQRS 边界与联机安全检查清单。", "href": "/best-practices/multiplayer", "badge": "架构实践"}
]' />
