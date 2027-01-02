---
title: "GFramework.Networking.Steam API 参考"
description: "GeWuYou.GFramework.Networking.Steam 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Networking.Steam"
doc_type: "reference"
generated: true
---

# GFramework.Networking.Steam API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Networking.Steam` |
| 程序集 | `GFramework.Networking.Steam` |
| 目标框架 | `net10.0` |
| 命名空间数 | 7 |
| 已记录类型数 | 68 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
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

线程安全的纯内存 Steam 排行榜模拟实现，由 `LoopbackSteamPlatform` 托管并可直接用于自动化测试， 完整支持升/降序排名、保留最佳/强制覆盖、全球/周围/好友查询及附加详情裁剪。

> 创建内存排行榜模拟客户端。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemorySteamLeaderboardClient(Func<bool>? availabilityProbe, Func<ulong>? localSteamIdProvider, Func<string>? localPersonaNameProvider)` | 线程安全的纯内存 Steam 排行榜模拟实现，由 `LoopbackSteamPlatform` 托管并可直接用于自动化测试， 完整支持升/降序排名、保留最佳/强制覆盖、全球/周围/好友查询及附加详情裁剪。 |
| 属性 | `bool IsAvailable { get; }` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLeaderboardQueryResult> QueryEntriesAsync(SteamLeaderboardQueryRequest request, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLeaderboardUploadResult> UploadScoreAsync(SteamLeaderboardUploadRequest request, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void Clear()` | 清空全部内存排行榜与好友配置。 |
| 方法 | `void EnsureLeaderboard(string leaderboardName, SteamLeaderboardSortMethod sortMethod, SteamLeaderboardDisplayType displayType)` | 预先创建或声明一个具有指定排序与展示方式的排行榜（用于测试 `CreateIfMissing = false` 场景）。 |
| 方法 | `void SeedEntry(string leaderboardName, ulong steamId, string personaName, int score, IReadOnlyList<int>? details, SteamLeaderboardSortMethod sortMethod)` | 向指定排行榜预置任意玩家的测试成绩条目（排行榜不存在时自动创建）。 |
| 方法 | `void SetFriendSteamIds(IEnumerable<ulong> friendSteamIds)` | 配置用于 `SteamLeaderboardQueryScope.Friends` 查询的模拟好友 SteamID 集合。 |

### `ISteamLeaderboardClient` {#type-gframework-networking-steam-leaderboards-isteamleaderboardclient}

`public interface ISteamLeaderboardClient`

引擎无关的 Steam 排行榜客户端契约：统一抽象分数上传与全球/周围/好友榜单查询， 便于在真实 Steamworks 运行时、本地回环模拟模式与纯内存单元测试之间无缝切换。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsAvailable { get; }` | 获取当前排行榜客户端后端是否可用。 |
| 方法 | `Task<SteamLeaderboardQueryResult> QueryEntriesAsync(SteamLeaderboardQueryRequest request, CancellationToken cancellationToken)` | 异步从指定 Steam 排行榜查询榜单条目列表。 返回：包含匹配条目与总榜人数的结构化查询结果。 |
| 方法 | `Task<SteamLeaderboardUploadResult> UploadScoreAsync(SteamLeaderboardUploadRequest request, CancellationToken cancellationToken)` | 异步向指定 Steam 排行榜提交一条玩家成绩。 返回：包含是否变更及前后排名的结构化上传结果。 |

### `NullSteamLeaderboardClient` {#type-gframework-networking-steam-leaderboards-nullsteamleaderboardclient}

`public sealed class NullSteamLeaderboardClient`

离线或禁用的 Steam 平台所使用的空操作排行榜客户端实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsAvailable { get; }` | 继承自基类或接口文档。 |
| 属性 | `NullSteamLeaderboardClient Instance { get; }` | 获取共享单例实例。 |
| 方法 | `Task<SteamLeaderboardQueryResult> QueryEntriesAsync(SteamLeaderboardQueryRequest request, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLeaderboardUploadResult> UploadScoreAsync(SteamLeaderboardUploadRequest request, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `SteamLeaderboardDisplayType` {#type-gframework-networking-steam-leaderboards-steamleaderboarddisplaytype}

`public enum SteamLeaderboardDisplayType`

定义 Steam 排行榜在社区与客户端中的分数展示格式。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Numeric` | 纯整数数值。 |
| 字段 | `TimeMilliseconds` | 以毫秒为单位的时间值。 |
| 字段 | `TimeSeconds` | 以秒为单位的时间值。 |

### `SteamLeaderboardEntry` {#type-gframework-networking-steam-leaderboards-steamleaderboardentry}

`public sealed class SteamLeaderboardEntry`

表示 Steam 排行榜中的单条玩家成绩记录。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLeaderboardEntry(ulong SteamId, string PersonaName, int GlobalRank, int Score, IReadOnlyList<int> Details)` | 表示 Steam 排行榜中的单条玩家成绩记录。 |
| 属性 | `int GlobalRank { get; init; }` | 1-based 全球名次。 |
| 属性 | `int Score { get; init; }` | 上榜分数。 |
| 属性 | `IReadOnlyList<int> Details { get; init; }` | 随成绩附加的 32 位整数字段详情列表（最多 64 项）。 |
| 属性 | `string PersonaName { get; init; }` | 玩家 Steam 昵称（解析失败或离线时可能为空字符串）。 |
| 属性 | `ulong SteamId { get; init; }` | 玩家 64 位 SteamID。 |

### `SteamLeaderboardFailureKind` {#type-gframework-networking-steam-leaderboards-steamleaderboardfailurekind}

`public enum SteamLeaderboardFailureKind`

表示 Steam 排行榜查询操作失败的结构化分类，便于上层区分目标榜单缺失与离线、网络 I/O、超时或取消故障。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Cancelled` | 排行榜查询被调用方取消令牌或平台关闭取消。 |
| 字段 | `InvalidRequest` | 排行榜查询请求参数不合法。 |
| 字段 | `IoFailure` | Steamworks 底层通信、I/O 失败或返回无效原生调用句柄。 |
| 字段 | `None` | 查询成功或无失败分类。 |
| 字段 | `NotFound` | 指定名称的排行榜不存在或未能找到。 |
| 字段 | `Timeout` | 排行榜查询超过配置的操作超时窗口。 |
| 字段 | `Unavailable` | Steam 平台未初始化、已关闭或排行榜服务当前不可用。 |
| 字段 | `Unknown` | 发生未归类的异常或未知失败。 |

### `SteamLeaderboardQueryRequest` {#type-gframework-networking-steam-leaderboards-steamleaderboardqueryrequest}

`public sealed class SteamLeaderboardQueryRequest`

封装从指定 Steam 排行榜拉取榜单条目的查询参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLeaderboardQueryRequest(string LeaderboardName, SteamLeaderboardQueryScope Scope, int RangeStart, int RangeEnd, int MaxDetailCount)` | 封装从指定 Steam 排行榜拉取榜单条目的查询参数。 |
| 属性 | `int MaxDetailCount { get; init; }` | 每条记录最多拉取的整数详情数量（默认 0，上限 64）。 |
| 属性 | `int RangeEnd { get; init; }` | 结束名次或相对偏移（默认 10，须大于等于 `RangeStart`）。 |
| 属性 | `int RangeStart { get; init; }` | 起始名次或相对偏移（默认 1）。 |
| 属性 | `SteamLeaderboardQueryScope Scope { get; init; }` | 查询范围（全球、当前玩家周围或好友榜）。 |
| 属性 | `string LeaderboardName { get; init; }` | 目标排行榜名称。 |
| 方法 | `void Validate()` | 校验查询参数合法性。 |

### `SteamLeaderboardQueryResult` {#type-gframework-networking-steam-leaderboards-steamleaderboardqueryresult}

`public sealed class SteamLeaderboardQueryResult`

描述一次 Steam 排行榜条目查询的结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLeaderboardQueryResult(bool Success, string LeaderboardName, IReadOnlyList<SteamLeaderboardEntry> Entries, int TotalEntryCount, string? ErrorMessage)` | 描述一次 Steam 排行榜条目查询的结果。 |
| 属性 | `bool Success { get; init; }` | 查询是否成功完成。 |
| 属性 | `int TotalEntryCount { get; init; }` | 该排行榜当前总上榜人数。 |
| 属性 | `IReadOnlyList<SteamLeaderboardEntry> Entries { get; init; }` | 命中的排行榜条目只读列表。 |
| 属性 | `SteamLeaderboardFailureKind FailureKind { get; init; }` | 获取或初始化查询失败时的结构化分类；查询成功时为 `SteamLeaderboardFailureKind.None`。 |
| 属性 | `string LeaderboardName { get; init; }` | 目标排行榜名称。 |
| 属性 | `string? ErrorMessage { get; init; }` | 失败时的诊断错误说明；成功时为 `null`。 |

### `SteamLeaderboardQueryScope` {#type-gframework-networking-steam-leaderboards-steamleaderboardqueryscope}

`public enum SteamLeaderboardQueryScope`

定义从 Steam 排行榜拉取榜单条目时的查询范围。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Friends` | 仅查询当前玩家及其 Steam 好友的榜单条目。 |
| 字段 | `Global` | 按全球绝对名次区间（1-based）查询。 |
| 字段 | `GlobalAroundUser` | 围绕当前登录玩家所在名次按相对偏移区间查询。 |

### `SteamLeaderboardSortMethod` {#type-gframework-networking-steam-leaderboards-steamleaderboardsortmethod}

`public enum SteamLeaderboardSortMethod`

定义 Steam 排行榜按分数排序的方向。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Ascending` | 升序排列（数值越小排名越前，适合竞速耗时榜）。 |
| 字段 | `Descending` | 降序排列（数值越大排名越前，适合积分/波次榜）。 |

### `SteamLeaderboardUploadMethod` {#type-gframework-networking-steam-leaderboards-steamleaderboarduploadmethod}

`public enum SteamLeaderboardUploadMethod`

定义向 Steam 排行榜提交分数时的覆盖策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `ForceUpdate` | 无论历史分数如何均强制覆盖为新分数。 |
| 字段 | `KeepBest` | 仅当新分数优于历史最佳记录时更新。 |

### `SteamLeaderboardUploadRequest` {#type-gframework-networking-steam-leaderboards-steamleaderboarduploadrequest}

`public sealed class SteamLeaderboardUploadRequest`

封装向指定 Steam 排行榜提交成绩的请求参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLeaderboardUploadRequest(string LeaderboardName, int Score, SteamLeaderboardUploadMethod UploadMethod, IReadOnlyList<int>? Details, SteamLeaderboardSortMethod SortMethod, SteamLeaderboardDisplayType DisplayType, bool CreateIfMissing)` | 封装向指定 Steam 排行榜提交成绩的请求参数。 |
| 属性 | `bool CreateIfMissing { get; init; }` | 排行榜尚未存在时是否自动调用 `FindOrCreateLeaderboard` 创建（默认 `false`）。 |
| 属性 | `int Score { get; init; }` | 待提交的 32 位整数分数。 |
| 属性 | `IReadOnlyList<int>? Details { get; init; }` | 可选附加 32 位整数详情数组（Steamworks 上限为 64 个整数）。 |
| 属性 | `SteamLeaderboardDisplayType DisplayType { get; init; }` | 当排行榜不存在且允许自动创建时使用的展示格式（默认数值）。 |
| 属性 | `SteamLeaderboardSortMethod SortMethod { get; init; }` | 当排行榜不存在且允许自动创建时使用的排序方式（默认降序）。 |
| 属性 | `SteamLeaderboardUploadMethod UploadMethod { get; init; }` | 覆盖策略（默认保留最佳成绩）。 |
| 属性 | `string LeaderboardName { get; init; }` | Steamworks 后台配置的排行榜名称。 |
| 方法 | `void Validate()` | 校验请求参数合法性。 |
| 字段 | `const int MaxDetailCount` | Steamworks 单条成绩允许附加的最大 32 位整数详情数量。 |

### `SteamLeaderboardUploadResult` {#type-gframework-networking-steam-leaderboards-steamleaderboarduploadresult}

`public sealed class SteamLeaderboardUploadResult`

描述一次 Steam 排行榜成绩上传的结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLeaderboardUploadResult(bool Success, string LeaderboardName, int Score, bool ScoreChanged, int NewGlobalRank, int PreviousGlobalRank, string? ErrorMessage)` | 描述一次 Steam 排行榜成绩上传的结果。 |
| 属性 | `bool ScoreChanged { get; init; }` | 排行榜上的记录是否因本次提交发生变更。 |
| 属性 | `bool Success { get; init; }` | 操作是否成功完成。 |
| 属性 | `int NewGlobalRank { get; init; }` | 提交后的最新 1-based 全球排名（失败时为 0）。 |
| 属性 | `int PreviousGlobalRank { get; init; }` | 提交前的 1-based 全球排名（首次上榜或失败时为 0）。 |
| 属性 | `int Score { get; init; }` | 实际提交的分数。 |
| 属性 | `string LeaderboardName { get; init; }` | 目标排行榜名称。 |
| 属性 | `string? ErrorMessage { get; init; }` | 失败时的诊断错误说明；成功时为 `null`。 |

### `SteamworksLeaderboardClient` {#type-gframework-networking-steam-leaderboards-steamworksleaderboardclient}

`public sealed class SteamworksLeaderboardClient`

生产环境 Steamworks 排行榜客户端实现（基于 `SteamUserStats` 与 `CallResult<T>`）， 内部缓存已解析的排行榜句柄，通过 `SteamMainThreadDispatcher` 保证全部原生 Steamworks API 与 `CallResult<T>` 生命周期调用在主线程执行，并在平台不可用、返回无效调用句柄或超时时返回结构化失败结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamworksLeaderboardClient(Func<bool> availabilityProbe, TimeSpan? operationTimeout, Action<string>? log)` | 创建生产环境 Steamworks 排行榜客户端。 |
| 属性 | `bool IsAvailable { get; }` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLeaderboardQueryResult> QueryEntriesAsync(SteamLeaderboardQueryRequest request, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLeaderboardUploadResult> UploadScoreAsync(SteamLeaderboardUploadRequest request, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void ClearCache()` | 清空已缓存的排行榜句柄（通常在平台关闭或重连时调用）。 |

## `GFramework.Networking.Steam.Lobby` {#ns-gframework-networking-steam-lobby}

### `ISteamPlatform` {#type-gframework-networking-steam-lobby-isteamplatform}

`public interface ISteamPlatform`

引擎无关的 Steam 联机平台服务契约：统一管理 Steamworks 生命周期、回调泵取、大厅创建/加入/公开检索、 Overlay 好友邀请、Rich Presence、成就同步与对等传输构造。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsAvailable { get; }` | 获取 Steam 平台运行时是否已初始化并可用于大厅与对等通信。 |
| 属性 | `bool IsMockMode { get; }` | 获取当前是否运行在显式激活的本地回环模拟模式。 |
| 属性 | `ISteamLeaderboardClient Leaderboards { get; }` | 获取当前平台关联的 Steam 排行榜客户端入口（默认回退为空实现以保持 4.x 向后兼容）。 |
| 属性 | `ISteamRemoteStorage RemoteStorage { get; }` | 获取当前平台关联的 Steam Cloud（Remote Storage）底层存储访问入口。 |
| 属性 | `ISteamUgcClient Ugc { get; }` | 获取当前平台关联的 Steam Workshop / UGC 客户端入口（默认回退为空实现以保持向后兼容）。 |
| 属性 | `LocalizedMessage StatusNotice { get; }` | 获取描述当前可用性或离线降级原因的结构化本地化提示。 |
| 属性 | `SteamInitFailureKind InitFailureKind { get; }` | 获取最近一次初始化失败的结构化分类。 |
| 属性 | `string DiagnosticsMode { get; }` | 获取简短诊断模式标识（`native`、`mock` 或 `disabled`）。 |
| 属性 | `string InitFailureDetail { get; }` | 获取最近一次初始化失败的底层详情文本（无错误或无详情时为空字符串）。 |
| 属性 | `string LocalPersonaName { get; }` | 获取本地玩家的 Steam 昵称，不可用时为空字符串。 |
| 属性 | `ulong ActiveLobbyId { get; }` | 获取当前加入的 64 位 Steam 大厅标识，未入房时为 0。 |
| 属性 | `ulong LocalSteamId { get; }` | 获取本地玩家的 64 位 SteamID，不可用时为 0。 |
| 方法 | `bool ClearAchievement(string achievementId, bool storeStats)` | 清除指定 Steam 成就的解锁状态（常用于开发测试或存档重置），并可选立即提交持久化。 返回：清除成功返回 `true`；平台不可用或名称为空返回 `false`。 |
| 方法 | `bool GetAchievement(string achievementId, out bool achieved)` | 读取指定 Steam 成就的解锁状态。 返回：查询成功返回 `true`；平台不可用或查询失败返回 `false`。 |
| 方法 | `bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress)` | 向 Steam 客户端报告指定成就的当前进度，触发原生进度弹窗提示。 返回：提交成功返回 `true`；平台不可用或参数非法返回 `false`。 |
| 方法 | `bool IsSubscribedApp(uint appId)` | 查询当前 Steam 账号是否拥有或订阅指定 AppID（可用于 DLC 与扩展包权益判定）。 返回：已拥有返回 `true`；平台不可用或未拥有返回 `false`。 |
| 方法 | `bool OpenInviteOverlay(ulong lobbyId)` | 打开 Steam Overlay 好友邀请面板（在本地模拟模式下发送广播邀请）。 返回：请求已成功发起返回 `true`。 |
| 方法 | `bool OpenStoreOverlay(uint appId)` | 打开 Steam Overlay 指向指定 AppID 的商店页面。 返回：请求已发起返回 `true`；平台不可用或 AppID 无效返回 `false`。 |
| 方法 | `bool SetRichPresenceKey(string key, string? value)` | 非破坏性地写入或移除单个 Rich Presence 键值对；将 `value` 设为 `null` 或空字符串时仅移除该键而不影响其他键。 返回：操作已受理返回 `true`；平台不可用或键为空返回 `false`。 |
| 方法 | `bool SetStat(string statName, float value, bool storeStats)` | 更新指定浮点型 Steam 用户统计项，并可选择立即提交至 Steam 后端。 返回：设置成功返回 `true`；平台不可用、名称为空或值非有限返回 `false`。 |
| 方法 | `bool SetStat(string statName, int value, bool storeStats)` | 更新指定整数型 Steam 用户统计项，并可选择立即提交至 Steam 后端。 返回：设置成功返回 `true`；平台不可用或名称为空返回 `false`。 |
| 方法 | `bool StoreStats()` | 将本地已修改的 Steam 用户统计项与成就状态立即提交至 Steam 后端持久化。 返回：提交请求已受理返回 `true`；平台不可用或后端不支持返回 `false`。 |
| 方法 | `bool TryGetStat(string statName, out float value)` | 尝试读取指定浮点型 Steam 用户统计项。 返回：读取成功返回 `true`；平台不可用、名称为空或统计项不存在返回 `false`。 |
| 方法 | `bool TryGetStat(string statName, out int value)` | 尝试读取指定整数型 Steam 用户统计项。 返回：读取成功返回 `true`；平台不可用、名称为空或统计项不存在返回 `false`。 |
| 方法 | `bool? IsLobbyMember(ulong lobbyId, ulong steamId)` | 查询指定 64 位 SteamID 当前是否为目标大厅成员（平台不可用或无法查询时返回 `null`）。 返回：属于成员返回 `true`，不属于返回 `false`，无法判定返回 `null`。 |
| 方法 | `SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, ulong hostSteamId, SteamPeerTransportOptions? options)` | 创建连向 `hostSteamId` 的客机侧对等传输实例。 返回：已发起拨号的客机侧 `SteamPeerTransport<T>`。 |
| 方法 | `SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, int maxClients, SteamPeerTransportOptions? options)` | 创建绑定到 `lobbyId` 的房主侧对等传输实例。 返回：已启动监听的房主侧 `SteamPeerTransport<T>`。 |
| 方法 | `SteamRelayNetworkStatus GetRelayNetworkStatus()` | 查询当前 Steam Datagram Relay（SDR）中继网络就绪状态快照。 返回：包含总体可用性、配置可用性与测速状态的 `SteamRelayNetworkStatus`。 |
| 方法 | `string? GetCurrentGameLanguage()` | 获取 Steam 客户端为当前应用配置的语言标识（不可用或未就绪时返回 `null`）。 返回：Steam 语言代码（如 `schinese`、`english`）或 `null`。 |
| 方法 | `Task<bool> SendLobbyChatMessageAsync(ulong lobbyId, string message, CancellationToken cancellationToken)` | 向指定活跃 Steam 大厅广播一条 UTF-8 聊天消息。 返回：发送成功返回 `true`；平台不可用、参数无效或超长返回 `false`。 |
| 方法 | `Task<SteamLobbyListResult> RequestPublicLobbiesAsync(SteamLobbyQueryOptions? query, CancellationToken cancellationToken)` | 按给定过滤条件异步检索公开 Steam 大厅列表。 返回：包含匹配大厅快照集合的异步任务。 |
| 方法 | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, bool initiallyJoinable, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | 按指定人数上限、可见性、初始可加入状态与初始键值元数据异步创建 Steam 大厅。 返回：包含创建结果与大厅快照的异步任务。 |
| 方法 | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | 按指定人数上限、可见性与初始键值元数据异步创建 Steam 大厅。 返回：包含创建结果与大厅快照的异步任务。 |
| 方法 | `Task<SteamLobbyOperationResult> JoinLobbyAsync(ulong lobbyId, CancellationToken cancellationToken)` | 按 64 位大厅 ID 异步加入已有 Steam 大厅并读取其元数据快照。 返回：包含加入结果与大厅快照的异步任务。 |
| 方法 | `void ClearRichPresenceKeys(IEnumerable<string> keys)` | 非破坏性地批量移除指定 Rich Presence 键，不影响未列出的其他键。 |
| 方法 | `void EnsureRelayNetworkAccess()` | 触发或确保 Steam Datagram Relay（SDR）中继网络访问已开始初始化。 |
| 方法 | `void Initialize()` | 在宿主主线程初始化底层 Steamworks 或回环模拟运行时。 |
| 方法 | `void LeaveLobby(ulong lobbyId)` | 离开指定大厅并清理 Rich Presence 中的 `connect` 字段。 |
| 方法 | `void RunCallbacks()` | 在宿主主线程周期性泵取 Steam 回调或本地模拟邀请事件。 |
| 方法 | `void SetLobbyJoinable(ulong lobbyId, bool joinable)` | 控制是否允许新玩家加入指定大厅。 |
| 方法 | `void SetLobbyMemberLimit(ulong lobbyId, int maxMembers)` | 动态调整指定大厅的最大成员人数上限。 |
| 方法 | `void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)` | 动态切换指定大厅的可见性（仅好友或公开）。 |
| 方法 | `void SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens)` | 非破坏性地更新 `steam_display` 本地化展示令牌及可选替换键值，保留 `connect`、`status` 与其他外部键。 |
| 方法 | `void SetRichPresenceStatus(string statusKey, string? detail)` | 发布玩家当前 Rich Presence 状态，不覆盖活跃大厅的 `connect` 字段。 |
| 方法 | `void Shutdown()` | 退出当前大厅并安全关闭底层运行时。 |
| 方法 | `void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)` | 在平台可用时批量同步本地已解锁的 Steam 成就标识集合。 |
| 方法 | `void UnlockAchievement(string achievementId)` | 在平台可用时解锁并持久化单项 Steam 成就。 |
| 方法 | `void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)` | 将键值元数据字典写入指定活跃大厅。 |
| 事件 | `event EventHandler<SteamLobbyChatMessageEventArgs>? LobbyChatMessageReceived` | 当活跃大厅收到聊天消息时在轮询线程触发。 |
| 事件 | `event EventHandler<SteamLobbyJoinRequestedEventArgs>? LobbyJoinRequested` | 当玩家接受好友邀请或从好友列表发起加入大厅请求时在轮询线程触发。 |
| 事件 | `event EventHandler<SteamLobbyMemberStateChangedEventArgs>? LobbyMemberStateChanged` | 当活跃大厅中有成员加入、离开、断线或被移出时在轮询线程触发。 |
| 事件 | `event EventHandler<SteamOverlayActivatedEventArgs>? OverlayActivated` | 当 Steam Overlay 打开或关闭时触发。 |

### `NullSteamPlatform` {#type-gframework-networking-steam-lobby-nullsteamplatform}

`public sealed class NullSteamPlatform`

禁用或非 Steam 自动化测试模式下使用的空操作 `ISteamPlatform` 实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `NullSteamPlatform(SteamPlatformOptions? options)` | 创建空操作 Steam 平台实例。 |
| 属性 | `bool IsAvailable { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsMockMode { get; }` | 继承自基类或接口文档。 |
| 属性 | `ISteamLeaderboardClient Leaderboards { get; }` | 继承自基类或接口文档。 |
| 属性 | `ISteamRemoteStorage RemoteStorage { get; }` | 继承自基类或接口文档。 |
| 属性 | `ISteamUgcClient Ugc { get; }` | 继承自基类或接口文档。 |
| 属性 | `LocalizedMessage StatusNotice { get; }` | 继承自基类或接口文档。 |
| 属性 | `SteamInitFailureKind InitFailureKind { get; }` | 继承自基类或接口文档。 |
| 属性 | `string DiagnosticsMode { get; }` | 继承自基类或接口文档。 |
| 属性 | `string InitFailureDetail { get; }` | 继承自基类或接口文档。 |
| 属性 | `string LocalPersonaName { get; }` | 继承自基类或接口文档。 |
| 属性 | `ulong ActiveLobbyId { get; }` | 继承自基类或接口文档。 |
| 属性 | `ulong LocalSteamId { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool ClearAchievement(string achievementId, bool storeStats)` | 继承自基类或接口文档。 |
| 方法 | `bool GetAchievement(string achievementId, out bool achieved)` | 继承自基类或接口文档。 |
| 方法 | `bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress)` | 继承自基类或接口文档。 |
| 方法 | `bool IsSubscribedApp(uint appId)` | 继承自基类或接口文档。 |
| 方法 | `bool OpenInviteOverlay(ulong lobbyId)` | 继承自基类或接口文档。 |
| 方法 | `bool OpenStoreOverlay(uint appId)` | 继承自基类或接口文档。 |
| 方法 | `bool SetRichPresenceKey(string key, string? value)` | 继承自基类或接口文档。 |
| 方法 | `bool SetStat(string statName, float value, bool storeStats)` | 继承自基类或接口文档。 |
| 方法 | `bool SetStat(string statName, int value, bool storeStats)` | 继承自基类或接口文档。 |
| 方法 | `bool StoreStats()` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetStat(string statName, out float value)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetStat(string statName, out int value)` | 继承自基类或接口文档。 |
| 方法 | `bool? IsLobbyMember(ulong lobbyId, ulong steamId)` | 继承自基类或接口文档。 |
| 方法 | `SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, ulong hostSteamId, SteamPeerTransportOptions? options)` | 继承自基类或接口文档。 |
| 方法 | `SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, int maxClients, SteamPeerTransportOptions? options)` | 继承自基类或接口文档。 |
| 方法 | `SteamRelayNetworkStatus GetRelayNetworkStatus()` | 继承自基类或接口文档。 |
| 方法 | `string? GetCurrentGameLanguage()` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> SendLobbyChatMessageAsync(ulong lobbyId, string message, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLobbyListResult> RequestPublicLobbiesAsync(SteamLobbyQueryOptions? query, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, bool initiallyJoinable, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLobbyOperationResult> JoinLobbyAsync(ulong lobbyId, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void ClearRichPresenceKeys(IEnumerable<string> keys)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void EnsureRelayNetworkAccess()` | 继承自基类或接口文档。 |
| 方法 | `void Initialize()` | 继承自基类或接口文档。 |
| 方法 | `void LeaveLobby(ulong lobbyId)` | 继承自基类或接口文档。 |
| 方法 | `void RunCallbacks()` | 继承自基类或接口文档。 |
| 方法 | `void SetLobbyJoinable(ulong lobbyId, bool joinable)` | 继承自基类或接口文档。 |
| 方法 | `void SetLobbyMemberLimit(ulong lobbyId, int maxMembers)` | 继承自基类或接口文档。 |
| 方法 | `void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)` | 继承自基类或接口文档。 |
| 方法 | `void SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens)` | 继承自基类或接口文档。 |
| 方法 | `void SetRichPresenceStatus(string statusKey, string? detail)` | 继承自基类或接口文档。 |
| 方法 | `void Shutdown()` | 继承自基类或接口文档。 |
| 方法 | `void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)` | 继承自基类或接口文档。 |
| 方法 | `void UnlockAchievement(string achievementId)` | 继承自基类或接口文档。 |
| 方法 | `void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SteamLobbyChatMessageEventArgs>? LobbyChatMessageReceived` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SteamLobbyJoinRequestedEventArgs>? LobbyJoinRequested` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SteamLobbyMemberStateChangedEventArgs>? LobbyMemberStateChanged` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SteamOverlayActivatedEventArgs>? OverlayActivated` | 继承自基类或接口文档。 |

### `SteamEndpointAddress` {#type-gframework-networking-steam-lobby-steamendpointaddress}

`public static class SteamEndpointAddress`

提供 Steam 房主规范地址、64 位房间码以及 Rich Presence / 命令行 `+connect_lobby` 参数的纯解析与格式化工具。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryParseConnectLobbyArgs(IReadOnlyList<string>? args, out ulong lobbyId)` | 从命令行参数序列中解析 `+connect_lobby <id>` 或 `+connect_lobby=<id>` 携带的 64 位大厅 ID。 返回：找到合法大厅 ID 返回 `true`。 |
| 方法 | `bool TryParseConnectString(string? connectString, out ulong lobbyId)` | 解析 Steam Rich Presence 连接串（如 `+connect_lobby 109775241234567890` 或 `+connect_lobby=...`）中的 64 位大厅 ID。 返回：解析成功返回 `true`。 |
| 方法 | `bool TryParseHostAddress(string? address, out ulong hostSteamId)` | 解析规范端点地址 `steam:<steamId64>`。 返回：解析成功返回 `true`。 |
| 方法 | `bool TryParseLobbyId(string? rawCode, out ulong lobbyId)` | 解析玩家输入的 Steam 大厅房间码（支持纯数字以及 `steam:`、`lobby:`、`#` 前缀）。 返回：解析成功返回 `true`。 |
| 方法 | `string FormatHostAddress(ulong hostSteamId)` | 将房主 64 位 SteamID 格式化为规范端点地址 `steam:<steamId64>`。 返回：格式化后的规范端点地址。 |
| 字段 | `const string ConnectLobbyToken` | Steam 命令行与 Rich Presence 加入大厅参数键。 |
| 字段 | `const string LobbyCodePrefix` | 大厅房间码可选前缀（`lobby:`）。 |
| 字段 | `const string SteamAddressPrefix` | Steam 房主规范端点地址前缀（`steam:`）。 |

### `SteamInitFailureKind` {#type-gframework-networking-steam-lobby-steaminitfailurekind}

`public enum SteamInitFailureKind`

结构化的 Steamworks 运行时初始化失败分类，用于在界面上区分客户端版本不匹配与常规离线降级。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Failed` | 其他 Steamworks 初始化错误。 |
| 字段 | `NativeLoadFailed` | 原生 Steamworks 动态库缺失、架构不匹配或类型初始化失败。 |
| 字段 | `None` | 未发生初始化失败（尚未初始化或已就绪）。 |
| 字段 | `NotRunning` | 本机未启动 Steam 客户端或当前处于离线状态。 |
| 字段 | `RestartRequired` | 已通过 `RestartAppIfNecessary` 请求由 Steam 客户端重新拉起进程。 |
| 字段 | `VersionMismatch` | 本机 Steam 客户端接口版本与当前 SDK 不匹配（如缺少所需接口版本）。 |

### `SteamLaunchArguments` {#type-gframework-networking-steam-lobby-steamlauncharguments}

`public sealed class SteamLaunchArguments`

解析 Steam 客户端启动参数（如 `+connect_lobby <lobbyId>`）与可选的本地回环模拟参数， 使游戏宿主无需重复手写命令行解析逻辑。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLaunchArguments()` | — |
| 属性 | `bool UseLoopbackMock { get; init; }` | 获取是否通过命令行显式启用了本地回环模拟模式。 |
| 属性 | `string? MockDirectoryPath { get; init; }` | 获取模拟模式下的可选共享状态目录路径。 |
| 属性 | `string? MockPersonaName { get; init; }` | 获取模拟模式下的可选本地昵称覆盖。 |
| 属性 | `ulong? ConnectLobbyId { get; init; }` | 获取 Steam 好友邀请或“加入游戏”传入的 64 位目标大厅 ID；未提供或非法时为 `null`。 |
| 属性 | `ulong? MockSteamId { get; init; }` | 获取模拟模式下的可选本地 64 位 SteamID 覆盖。 |
| 方法 | `SteamLaunchArguments Parse(IReadOnlyList<string>? arguments)` | 从命令行参数列表解析 Steam 启动参数。 返回：解析完成的不可变参数对象。 |

### `SteamLobbyChatMessageEventArgs` {#type-gframework-networking-steam-lobby-steamlobbychatmessageeventargs}

`public sealed class SteamLobbyChatMessageEventArgs`

当 Steam 大厅收到聊天消息时触发的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLobbyChatMessageEventArgs(ulong lobbyId, ulong senderSteamId, string message, byte[] rawPayload, int chatMessageId)` | 当 Steam 大厅收到聊天消息时触发的事件参数。 |
| 属性 | `int ChatMessageId { get; }` | 获取底层大厅聊天消息序号。 |
| 属性 | `ReadOnlyMemory<byte> RawPayload { get; }` | 获取消息原始字节载荷。 |
| 属性 | `string Message { get; }` | 获取按 UTF-8 解码后的文本消息。 |
| 属性 | `ulong LobbyId { get; }` | 获取消息所属的 64 位大厅 ID。 |
| 属性 | `ulong SenderSteamId { get; }` | 获取发送者的 64 位 SteamID。 |

### `SteamLobbyDistanceFilter` {#type-gframework-networking-steam-lobby-steamlobbydistancefilter}

`public enum SteamLobbyDistanceFilter`

公开 Steam 大厅检索时使用的地理距离过滤范围。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Close` | 仅返回同一区域的最近大厅。 |
| 字段 | `Default` | Steam 默认区域范围。 |
| 字段 | `Far` | 较远区域范围。 |
| 字段 | `Worldwide` | 全球范围不限距离。 |

### `SteamLobbyJoinRequestedEventArgs` {#type-gframework-networking-steam-lobby-steamlobbyjoinrequestedeventargs}

`public sealed class SteamLobbyJoinRequestedEventArgs`

表示收到 Steam 好友邀请或好友列表加入大厅请求时的事件数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLobbyJoinRequestedEventArgs(ulong lobbyId)` | 表示收到 Steam 好友邀请或好友列表加入大厅请求时的事件数据。 |
| 属性 | `ulong LobbyId { get; }` | 获取目标 64 位 Steam 大厅标识。 |

### `SteamLobbyListResult` {#type-gframework-networking-steam-lobby-steamlobbylistresult}

`public sealed class SteamLobbyListResult`

异步检索公开 Steam 大厅列表的操作结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLobbyListResult(bool Success, IReadOnlyList<SteamLobbySnapshot> Lobbies, LocalizedMessage? Error)` | 异步检索公开 Steam 大厅列表的操作结果。 |
| 属性 | `bool Success { get; init; }` | 检索是否成功。 |
| 属性 | `IReadOnlyList<SteamLobbySnapshot> Lobbies { get; init; }` | 符合过滤条件的公开大厅快照集合。 |
| 属性 | `LocalizedMessage? Error { get; init; }` | 失败时返回的结构化本地化错误提示。 |

### `SteamLobbyMemberStateChange` {#type-gframework-networking-steam-lobby-steamlobbymemberstatechange}

`public enum SteamLobbyMemberStateChange`

表示 Steam 大厅成员状态变更位标志，与 Steamworks `EChatMemberStateChange` 对齐。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Banned` | 成员被封禁并移出大厅。 |
| 字段 | `Disconnected` | 成员异常断线离开大厅。 |
| 字段 | `Entered` | 成员加入大厅。 |
| 字段 | `Kicked` | 成员被移出大厅。 |
| 字段 | `Left` | 成员主动离开大厅。 |
| 字段 | `None` | 无状态变更。 |

### `SteamLobbyMemberStateChangedEventArgs` {#type-gframework-networking-steam-lobby-steamlobbymemberstatechangedeventargs}

`public sealed class SteamLobbyMemberStateChangedEventArgs`

当 Steam 大厅成员加入、离开、断线或被移出时触发的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLobbyMemberStateChangedEventArgs(ulong lobbyId, ulong memberSteamId, ulong actingSteamId, SteamLobbyMemberStateChange stateChange)` | 当 Steam 大厅成员加入、离开、断线或被移出时触发的事件参数。 |
| 属性 | `SteamLobbyMemberStateChange StateChange { get; }` | 获取成员状态变更标志。 |
| 属性 | `ulong ActingSteamId { get; }` | 获取触发该变更的操作者 64 位 SteamID。 |
| 属性 | `ulong LobbyId { get; }` | 获取发生变更的 64 位大厅 ID。 |
| 属性 | `ulong MemberSteamId { get; }` | 获取状态发生变化的成员 64 位 SteamID。 |

### `SteamLobbyOperationResult` {#type-gframework-networking-steam-lobby-steamlobbyoperationresult}

`public sealed class SteamLobbyOperationResult`

异步创建或加入 Steam 大厅的操作结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLobbyOperationResult(bool Success, SteamLobbySnapshot? Lobby, LocalizedMessage? Error)` | 异步创建或加入 Steam 大厅的操作结果。 |
| 属性 | `bool Success { get; init; }` | 操作是否成功。 |
| 属性 | `LocalizedMessage? Error { get; init; }` | 失败时返回的结构化本地化错误提示。 |
| 属性 | `SteamLobbySnapshot? Lobby { get; init; }` | 成功时返回的大厅快照。 |

### `SteamLobbyQueryOptions` {#type-gframework-networking-steam-lobby-steamlobbyqueryoptions}

`public sealed class SteamLobbyQueryOptions`

公开 Steam 大厅列表检索过滤条件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLobbyQueryOptions()` | — |
| 属性 | `bool ExcludeActiveLobby { get; init; }` | 获取或初始化是否排除当前本地玩家已经加入的大厅（默认 `true`）。 |
| 属性 | `bool ExcludeSelfHosted { get; init; }` | 获取或初始化是否排除当前本地玩家自己担任房主的大厅（默认 `true`）。 |
| 属性 | `int MaxResults { get; init; }` | 获取或初始化单次检索最多返回的大厅数量（必须为正数，默认 25）。 |
| 属性 | `int MinimumAvailableSlots { get; init; }` | 获取或初始化最少剩余空位数量（默认 1，0 表示不按空位过滤）。 |
| 属性 | `IReadOnlyCollection<string>? MetadataKeys { get; init; }` | 获取或初始化需要显式读取的大厅元数据键集合；留空时自动枚举大厅内的全部键值对。 |
| 属性 | `IReadOnlyDictionary<string, string>? StringFilters { get; init; }` | 获取或初始化精确字符串键值过滤条件（例如游戏标识键与协议版本键，建议在共享测试 AppID 下必填）。 |
| 属性 | `SteamLobbyDistanceFilter DistanceFilter { get; init; }` | 获取或初始化大厅检索地理距离过滤范围（默认 `SteamLobbyDistanceFilter.Worldwide`）。 |

### `SteamLobbySnapshot` {#type-gframework-networking-steam-lobby-steamlobbysnapshot}

`public sealed class SteamLobbySnapshot`

由 Steam 平台返回的通用大厅快照，不耦合任何具体游戏的房间元数据模式。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLobbySnapshot(ulong LobbyId, ulong OwnerSteamId, int MemberCount, int MaxMembers, IReadOnlyDictionary<string, string> Metadata)` | 由 Steam 平台返回的通用大厅快照，不耦合任何具体游戏的房间元数据模式。 |
| 属性 | `int MaxMembers { get; init; }` | 当前大厅允许的最大成员数量。 |
| 属性 | `int MemberCount { get; init; }` | 当前大厅成员数量。 |
| 属性 | `IReadOnlyDictionary<string, string> Metadata { get; init; }` | 大厅键值元数据只读字典。 |
| 属性 | `ulong LobbyId { get; init; }` | 64 位 Steam 大厅标识。 |
| 属性 | `ulong OwnerSteamId { get; init; }` | 当前大厅拥有者（权威房主）的 64 位 SteamID。 |

### `SteamLobbyVisibility` {#type-gframework-networking-steam-lobby-steamlobbyvisibility}

`public enum SteamLobbyVisibility`

Steam 联机大厅的可见性策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `FriendsOnly` | 仅限好友加入（或通过好友邀请 / 64 位大厅码直连）。 |
| 字段 | `Private` | 私有大厅（仅限受邀玩家通过好友邀请或大厅码加入，不对公开列表及好友浏览暴露）。 |
| 字段 | `Public` | 公开大厅（可被 Steam 大厅列表检索并返回）。 |

### `SteamOverlayActivatedEventArgs` {#type-gframework-networking-steam-lobby-steamoverlayactivatedeventargs}

`public sealed class SteamOverlayActivatedEventArgs`

表示 Steam Overlay 打开或关闭状态变更时的事件数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamOverlayActivatedEventArgs(bool isActive)` | 表示 Steam Overlay 打开或关闭状态变更时的事件数据。 |
| 属性 | `bool IsActive { get; }` | 获取当前 Steam Overlay 是否处于激活显示状态。 |

### `SteamPlatformLobbyExtensions` {#type-gframework-networking-steam-lobby-steamplatformlobbyextensions}

`public static class SteamPlatformLobbyExtensions`

为 `ISteamPlatform` 提供高层两阶段公开大厅就绪发布辅助方法， 防止公开房间在尚未写齐协议版本与房间元数据前就被外部大厅列表检索并误连。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task<SteamLobbyOperationResult> CreateAndPublishPublicLobbyAsync(ISteamPlatform platform, int maxMembers, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | 按两阶段流程创建并发布公开大厅：先以非公开状态创建并临时关闭可加入标记， 写入完整初始元数据后再切换为 `SteamLobbyVisibility.Public` 并开放加入。 返回：包含创建结果与最新大厅快照的异步任务。 |

### `SteamPlatformOptions` {#type-gframework-networking-steam-lobby-steamplatformoptions}

`public sealed class SteamPlatformOptions`

配置 `SteamworksPlatform` 与 `LoopbackSteamPlatform` 的超时、人数上限、 日志输出回调、默认传输选项及可覆盖的本地化消息键。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamPlatformOptions()` | — |
| 属性 | `Action<string>? Log { get; init; }` | 获取或初始化诊断日志输出委托（例如宿主引擎打印函数）；为 `null` 时静默。 |
| 属性 | `bool RequireSteamRestart { get; init; }` | 获取或初始化是否在初始化前检查 `SteamAPI.RestartAppIfNecessary`（默认 `false`）。 |
| 属性 | `int MaxLobbyMembers { get; init; }` | 获取或初始化平台允许设置的最大大厅成员上限（至少为 2，默认 32）。 |
| 属性 | `IReadOnlyCollection<string>? AdditionalNativeSearchRoots { get; init; }` | 获取或初始化传递给 `SteamworksNativeResolver` 的额外原生库搜索根目录。 |
| 属性 | `IReadOnlyCollection<string>? LobbyMetadataKeys { get; init; }` | 获取或初始化加入大厅时额外显式读取的元数据键集合；留空时自动枚举大厅内的全部键值对。 |
| 属性 | `SteamPeerTransportOptions? TransportOptions { get; init; }` | 获取或初始化创建对等传输时使用的默认 `SteamPeerTransportOptions`。 |
| 属性 | `string LobbyCreateFailedKey { get; init; }` | 获取或初始化创建大厅失败的本地化消息键。 |
| 属性 | `string LobbyFullKey { get; init; }` | 获取或初始化大厅已满的本地化消息键。 |
| 属性 | `string LobbyInvalidKey { get; init; }` | 获取或初始化大厅标识或元数据无效的本地化消息键。 |
| 属性 | `string LobbyJoinFailedKey { get; init; }` | 获取或初始化加入大厅失败的本地化消息键。 |
| 属性 | `string LobbyListFailedKey { get; init; }` | 获取或初始化检索公开大厅列表失败的本地化消息键。 |
| 属性 | `string LobbyTimeoutKey { get; init; }` | 获取或初始化大厅异步操作超时的本地化消息键。 |
| 属性 | `string MockReadyNoticeKey { get; init; }` | 获取或初始化本地回环模拟运行时就绪时的本地化消息键（接收 1 个参数：模拟昵称）。 |
| 属性 | `string ReadyNoticeKey { get; init; }` | 获取或初始化 Steam 生产运行时就绪时的本地化消息键（接收 1 个参数：本地昵称）。 |
| 属性 | `string UnavailableNoticeKey { get; init; }` | 获取或初始化 Steam 不可用或未启动客户端时的本地化消息键。 |
| 属性 | `string VersionMismatchGenericNoticeKey { get; init; }` | 获取或初始化无详细原因的 Steam 客户端版本过旧本地化消息键。 |
| 属性 | `string VersionMismatchNoticeKey { get; init; }` | 获取或初始化带详细原因的 Steam 客户端版本过旧本地化消息键（接收 1 个参数：错误详情）。 |
| 属性 | `TimeSpan LobbyOperationTimeout { get; init; }` | 获取或初始化异步创建/加入/检索大厅的超时时间（必须为正数，默认 10 秒）。 |
| 属性 | `uint RestartAppId { get; init; }` | 获取或初始化配合 `SteamPlatformOptions.RequireSteamRestart` 使用的 Steam AppID（0 表示不触发重启检查）。 |
| 方法 | `LocalizedMessage ResolveInitFailureNotice(SteamInitFailureKind failureKind, string? errorDetail)` | 根据初始化失败分类与原生详情构造结构化本地化状态提示。 返回：供界面展示的 `LocalizedMessage`。 |

### `SteamRichPresenceHelper` {#type-gframework-networking-steam-lobby-steamrichpresencehelper}

`public sealed class SteamRichPresenceHelper`

非破坏性 Steam `steam_display` Rich Presence 管理助手： 在更新本地化展示令牌与替换参数时仅清理自身先前写入的过期键，绝不覆盖或清空大厅 `connect`、`status` 或其他外部键。

> 使用目标 Steam 平台实例初始化非破坏性 Rich Presence 助手。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamRichPresenceHelper(ISteamPlatform platform)` | 非破坏性 Steam `steam_display` Rich Presence 管理助手： 在更新本地化展示令牌与替换参数时仅清理自身先前写入的过期键，绝不覆盖或清空大厅 `connect`、`status` 或其他外部键。 |
| 属性 | `IReadOnlyCollection<string> ManagedTokenKeys { get; }` | 获取当前由本助手托管的附加替换令牌键集合。 |
| 属性 | `string? CurrentDisplayToken { get; }` | 获取当前由本助手设置的 `steam_display` 令牌；已清空时为 `null`。 |
| 方法 | `void ClearDisplay()` | 仅清理 `steam_display` 与本助手写入的全部托管令牌键，保留 `connect`、`status` 及外部键不受影响。 |
| 方法 | `void SetDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens)` | 非破坏性地更新 `steam_display` 与对应替换令牌字典： 先清理不再存在于新集合中的历史托管令牌，再写入新令牌与 `steam_display`，同时保留 `connect` 及其他外部键。 |
| 方法 | `void SetToken(string key, string? value)` | 非破坏性地新增、更新或删除单个托管替换令牌键。 |
| 字段 | `const string ConnectKey` | 由大厅会话管理的保留连接键名，本助手永不覆写或清空该键。 |
| 字段 | `const string DisplayKey` | Steam 本地化 Rich Presence 展示令牌键名。 |

### `SteamworksPlatform` {#type-gframework-networking-steam-lobby-steamworksplatform}

`public sealed class SteamworksPlatform`

生产环境 Steamworks 联机平台服务（基于 `Steamworks.NET.AnyCPU` / SDK v1.62）： 负责 SteamAPI 生命周期、回调泵取、Rich Presence、成就同步与 Valve SDR 对等传输构造。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamworksPlatform(SteamPlatformOptions? options)` | 使用可选配置创建生产 Steamworks 平台实例。 |
| 属性 | `bool IsAvailable { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsMockMode { get; }` | 继承自基类或接口文档。 |
| 属性 | `ISteamLeaderboardClient Leaderboards { get; }` | 继承自基类或接口文档。 |
| 属性 | `ISteamRemoteStorage RemoteStorage { get; }` | 继承自基类或接口文档。 |
| 属性 | `ISteamUgcClient Ugc { get; }` | 继承自基类或接口文档。 |
| 属性 | `LocalizedMessage StatusNotice { get; }` | 继承自基类或接口文档。 |
| 属性 | `SteamInitFailureKind InitFailureKind { get; }` | 继承自基类或接口文档。 |
| 属性 | `string DiagnosticsMode { get; }` | 继承自基类或接口文档。 |
| 属性 | `string InitFailureDetail { get; }` | 继承自基类或接口文档。 |
| 属性 | `string LocalPersonaName { get; }` | 继承自基类或接口文档。 |
| 属性 | `ulong ActiveLobbyId { get; }` | 继承自基类或接口文档。 |
| 属性 | `ulong LocalSteamId { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool ClearAchievement(string achievementId, bool storeStats)` | 继承自基类或接口文档。 |
| 方法 | `bool GetAchievement(string achievementId, out bool achieved)` | 继承自基类或接口文档。 |
| 方法 | `bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress)` | 继承自基类或接口文档。 |
| 方法 | `bool IsSubscribedApp(uint appId)` | 继承自基类或接口文档。 |
| 方法 | `bool OpenInviteOverlay(ulong lobbyId)` | 继承自基类或接口文档。 |
| 方法 | `bool OpenStoreOverlay(uint appId)` | 继承自基类或接口文档。 |
| 方法 | `bool SetRichPresenceKey(string key, string? value)` | 继承自基类或接口文档。 |
| 方法 | `bool SetStat(string statName, float value, bool storeStats)` | 继承自基类或接口文档。 |
| 方法 | `bool SetStat(string statName, int value, bool storeStats)` | 继承自基类或接口文档。 |
| 方法 | `bool StoreStats()` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetStat(string statName, out float value)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetStat(string statName, out int value)` | 继承自基类或接口文档。 |
| 方法 | `bool? IsLobbyMember(ulong lobbyId, ulong steamId)` | 继承自基类或接口文档。 |
| 方法 | `SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, ulong hostSteamId, SteamPeerTransportOptions? options)` | 继承自基类或接口文档。 |
| 方法 | `SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, int maxClients, SteamPeerTransportOptions? options)` | 继承自基类或接口文档。 |
| 方法 | `SteamRelayNetworkStatus GetRelayNetworkStatus()` | 继承自基类或接口文档。 |
| 方法 | `string? GetCurrentGameLanguage()` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> SendLobbyChatMessageAsync(ulong lobbyId, string message, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLobbyListResult> RequestPublicLobbiesAsync(SteamLobbyQueryOptions? query, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, bool initiallyJoinable, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLobbyOperationResult> JoinLobbyAsync(ulong lobbyId, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void ClearRichPresenceKeys(IEnumerable<string> keys)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void EnsureRelayNetworkAccess()` | 继承自基类或接口文档。 |
| 方法 | `void Initialize()` | 继承自基类或接口文档。 |
| 方法 | `void LeaveLobby(ulong lobbyId)` | 继承自基类或接口文档。 |
| 方法 | `void RunCallbacks()` | 继承自基类或接口文档。 |
| 方法 | `void SetLobbyJoinable(ulong lobbyId, bool joinable)` | 继承自基类或接口文档。 |
| 方法 | `void SetLobbyMemberLimit(ulong lobbyId, int maxMembers)` | 继承自基类或接口文档。 |
| 方法 | `void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)` | 继承自基类或接口文档。 |
| 方法 | `void SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens)` | 继承自基类或接口文档。 |
| 方法 | `void SetRichPresenceStatus(string statusKey, string? detail)` | 继承自基类或接口文档。 |
| 方法 | `void Shutdown()` | 继承自基类或接口文档。 |
| 方法 | `void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)` | 继承自基类或接口文档。 |
| 方法 | `void UnlockAchievement(string achievementId)` | 继承自基类或接口文档。 |
| 方法 | `void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SteamLobbyChatMessageEventArgs>? LobbyChatMessageReceived` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SteamLobbyJoinRequestedEventArgs>? LobbyJoinRequested` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SteamLobbyMemberStateChangedEventArgs>? LobbyMemberStateChanged` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SteamOverlayActivatedEventArgs>? OverlayActivated` | 继承自基类或接口文档。 |

## `GFramework.Networking.Steam.Loopback` {#ns-gframework-networking-steam-loopback}

### `LoopbackSteamOptions` {#type-gframework-networking-steam-loopback-loopbacksteamoptions}

`public sealed class LoopbackSteamOptions`

配置离线本地回环 `LoopbackSteamPlatform` 的端口、共享协调目录、模拟身份与平台选项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LoopbackSteamOptions()` | — |
| 属性 | `int PreferredPort { get; init; }` | 获取或初始化房主优先绑定的本机回环 TCP 端口（0 表示自动分配临时端口）。 |
| 属性 | `IReadOnlyCollection<uint>? SubscribedAppIds { get; init; }` | 获取或初始化回环模拟已拥有/订阅的 Steam AppID 或 DLC AppID 集合。 |
| 属性 | `SteamPlatformOptions? PlatformOptions { get; init; }` | 获取或初始化底层共享平台选项（超时、人数上限、日志委托与本地化文案键）。 |
| 属性 | `SteamRelayNetworkAvailability SimulatedRelayAvailability { get; init; }` | 获取或初始化回环模式初始化完成后的模拟 SDR 中继可用性状态，默认 `SteamRelayNetworkAvailability.Current`。 |
| 属性 | `string? MockDirectory { get; init; }` | 获取或初始化多进程共享的模拟协调目录路径；留空时自动创建并由平台释放临时目录。 |
| 属性 | `string? PersonaName { get; init; }` | 获取或初始化模拟本地玩家的展示昵称；留空时按 SteamID 生成确定性昵称。 |
| 属性 | `string? SimulatedGameLanguage { get; init; }` | 获取或初始化回环模拟返回的 Steam 客户端语言标识（如 `schinese`、`english`）。 |
| 属性 | `ulong CloudQuotaBytes { get; init; }` | 获取或初始化回环模拟 Steam Cloud 的总存储配额（字节），默认 100 MiB。 |
| 属性 | `ulong? LocalSteamId { get; init; }` | 获取或初始化模拟本地玩家的 64 位 SteamID；留空时使用默认模拟房主 ID。 |

### `LoopbackSteamPlatform` {#type-gframework-networking-steam-loopback-loopbacksteamplatform}

`public sealed class LoopbackSteamPlatform`

离线本机回环 `ISteamPlatform` 实现：基于共享目录的原子 JSON 协调文件与 `LoopbackSteamSocketsBackend`，在无真实 Steam 客户端环境下驱动同一套生产级 `SteamPeerTransport<T>`、公开大厅检索、好友邀请、Rich Presence、成就同步与 Overlay 模拟。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LoopbackSteamPlatform(LoopbackSteamOptions? options)` | 使用指定选项创建本机回环 Steam 模拟平台实例。 |
| 属性 | `bool IsAvailable { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsMockMode { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool RelayAccessRequested { get; }` | 获取是否已调用过 `LoopbackSteamPlatform.EnsureRelayNetworkAccess()`。 |
| 属性 | `InMemorySteamLeaderboardClient MockLeaderboards { get; }` | 获取可预置条目与好友集合的内存排行榜模拟实例，供自动化测试断言。 |
| 属性 | `IReadOnlyDictionary<string, float> FloatStats { get; }` | 获取回环模式下已写入的浮点型 Steam 统计字典，供自动化测试断言。 |
| 属性 | `IReadOnlyDictionary<string, int> IntStats { get; }` | 获取回环模式下已写入的整数型 Steam 统计字典，供自动化测试断言。 |
| 属性 | `IReadOnlyDictionary<string, SteamAchievementProgress> AchievementProgress { get; }` | 获取回环模式下通过 `IndicateAchievementProgress` 上报的成就进度记录。 |
| 属性 | `IReadOnlyDictionary<string, string> RichPresence { get; }` | 获取当前本地模拟 Rich Presence 键值只读视图，供自动化测试断言。 |
| 属性 | `IReadOnlyList<uint> OpenedStoreAppIds { get; }` | 获取回环模式下已模拟打开商店页的 AppID 记录列表，供自动化测试断言。 |
| 属性 | `IReadOnlySet<string> SyncedAchievements { get; }` | 获取本地已记录同步的 Steam 成就 API 名称集合，供自动化测试断言。 |
| 属性 | `ISteamLeaderboardClient Leaderboards { get; }` | 继承自基类或接口文档。 |
| 属性 | `ISteamRemoteStorage RemoteStorage { get; }` | 继承自基类或接口文档。 |
| 属性 | `ISteamUgcClient Ugc { get; }` | 继承自基类或接口文档。 |
| 属性 | `LocalizedMessage StatusNotice { get; }` | 继承自基类或接口文档。 |
| 属性 | `LoopbackDirectoryUgcClient MockUgc { get; }` | 获取可预置条目与内容文件的本地目录回环 UGC 模拟实例，供自动化测试断言。 |
| 属性 | `SteamInitFailureKind InitFailureKind { get; }` | 继承自基类或接口文档。 |
| 属性 | `string DiagnosticsMode { get; }` | 继承自基类或接口文档。 |
| 属性 | `string InitFailureDetail { get; }` | 继承自基类或接口文档。 |
| 属性 | `string LocalPersonaName { get; }` | 继承自基类或接口文档。 |
| 属性 | `string MockDirectory { get; }` | 获取回环模拟协调目录的绝对路径。 |
| 属性 | `ulong ActiveLobbyId { get; }` | 继承自基类或接口文档。 |
| 属性 | `ulong LocalSteamId { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool ClearAchievement(string achievementId, bool storeStats)` | 继承自基类或接口文档。 |
| 方法 | `bool GetAchievement(string achievementId, out bool achieved)` | 继承自基类或接口文档。 |
| 方法 | `bool IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress)` | 继承自基类或接口文档。 |
| 方法 | `bool IsSubscribedApp(uint appId)` | 继承自基类或接口文档。 |
| 方法 | `bool OpenInviteOverlay(ulong lobbyId)` | 继承自基类或接口文档。 |
| 方法 | `bool OpenStoreOverlay(uint appId)` | 继承自基类或接口文档。 |
| 方法 | `bool SetRichPresenceKey(string key, string? value)` | 继承自基类或接口文档。 |
| 方法 | `bool SetStat(string statName, float value, bool storeStats)` | 继承自基类或接口文档。 |
| 方法 | `bool SetStat(string statName, int value, bool storeStats)` | 继承自基类或接口文档。 |
| 方法 | `bool StoreStats()` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetStat(string statName, out float value)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetStat(string statName, out int value)` | 继承自基类或接口文档。 |
| 方法 | `bool? IsLobbyMember(ulong lobbyId, ulong steamId)` | 继承自基类或接口文档。 |
| 方法 | `SteamPeerTransport<TEnvelope> CreateClientTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, ulong hostSteamId, SteamPeerTransportOptions? options)` | 继承自基类或接口文档。 |
| 方法 | `SteamPeerTransport<TEnvelope> CreateHostTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, int maxClients, SteamPeerTransportOptions? options)` | 继承自基类或接口文档。 |
| 方法 | `SteamRelayNetworkStatus GetRelayNetworkStatus()` | 继承自基类或接口文档。 |
| 方法 | `string? GetCurrentGameLanguage()` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> SendLobbyChatMessageAsync(ulong lobbyId, string message, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLobbyListResult> RequestPublicLobbiesAsync(SteamLobbyQueryOptions? query, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, bool initiallyJoinable, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLobbyOperationResult> CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, IReadOnlyDictionary<string, string>? metadata, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamLobbyOperationResult> JoinLobbyAsync(ulong lobbyId, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void ClearRichPresenceKeys(IEnumerable<string> keys)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void EnsureRelayNetworkAccess()` | 继承自基类或接口文档。 |
| 方法 | `void Initialize()` | 继承自基类或接口文档。 |
| 方法 | `void LeaveLobby(ulong lobbyId)` | 继承自基类或接口文档。 |
| 方法 | `void RunCallbacks()` | 继承自基类或接口文档。 |
| 方法 | `void SendMockInvite(ulong lobbyId, ulong targetSteamId)` | 向指定模拟 SteamID 投递定向大厅邀请，供双进程自动化测试确定性触发 `LoopbackSteamPlatform.LobbyJoinRequested`。 |
| 方法 | `void SetLobbyJoinable(ulong lobbyId, bool joinable)` | 继承自基类或接口文档。 |
| 方法 | `void SetLobbyMemberLimit(ulong lobbyId, int maxMembers)` | 继承自基类或接口文档。 |
| 方法 | `void SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)` | 继承自基类或接口文档。 |
| 方法 | `void SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string>? tokens)` | 继承自基类或接口文档。 |
| 方法 | `void SetRichPresenceStatus(string statusKey, string? detail)` | 继承自基类或接口文档。 |
| 方法 | `void SetSimulatedRelayStatus(SteamRelayNetworkStatus status)` | 在回环测试中手动覆盖模拟 SDR 中继网络状态，用于验证等待就绪、超时和失败分支。 |
| 方法 | `void Shutdown()` | 继承自基类或接口文档。 |
| 方法 | `void SimulateOverlayActivated(bool active)` | 模拟 Steam Overlay 打开或关闭事件，供自动化测试验证暂停策略。 |
| 方法 | `void SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)` | 继承自基类或接口文档。 |
| 方法 | `void UnlockAchievement(string achievementId)` | 继承自基类或接口文档。 |
| 方法 | `void UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SteamLobbyChatMessageEventArgs>? LobbyChatMessageReceived` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SteamLobbyJoinRequestedEventArgs>? LobbyJoinRequested` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SteamLobbyMemberStateChangedEventArgs>? LobbyMemberStateChanged` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<SteamOverlayActivatedEventArgs>? OverlayActivated` | 继承自基类或接口文档。 |

### `LoopbackSteamSocketsBackend` {#type-gframework-networking-steam-loopback-loopbacksteamsocketsbackend}

`public sealed class LoopbackSteamSocketsBackend`

引擎无关的纯 .NET 本机 TCP 回环 `ISteamSocketsBackend` 实现，采用 4 字节小端长度前缀分帧， 支持在纯 .NET 集成测试与跨进程无头冒烟中确定性验证完整的 Steam 对等传输状态机。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LoopbackSteamSocketsBackend(string mockDirectory, ulong localSteamId, int preferredPort)` | 创建本机 TCP 回环套接字后端实例。 |
| 属性 | `bool IsDisposed { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool AcceptConnection(uint connection)` | 继承自基类或接口文档。 |
| 方法 | `bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable)` | 继承自基类或接口文档。 |
| 方法 | `uint Connect(ulong remoteSteamId, int virtualPort)` | 继承自基类或接口文档。 |
| 方法 | `uint CreateListenSocket(int virtualPort)` | 继承自基类或接口文档。 |
| 方法 | `void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)` | 继承自基类或接口文档。 |
| 方法 | `void CloseListenSocket(uint listenSocket)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void DrainEvents(Action<SteamSocketEvent> onEvent)` | 继承自基类或接口文档。 |
| 方法 | `void FlushMessages(uint connection)` | 继承自基类或接口文档。 |
| 方法 | `void ReceiveAllPendingMessages(uint connection, Action<byte[]> onPayload)` | 继承自基类或接口文档。 |
| 方法 | `void ReceiveMessages(uint connection, Action<byte[]> onPayload)` | 继承自基类或接口文档。 |
| 方法 | `void ReceiveMessages(uint connection, int maxMessages, Action<byte[]> onPayload)` | 继承自基类或接口文档。 |

### `SteamAchievementProgress` {#type-gframework-networking-steam-loopback-steamachievementprogress}

`public readonly struct SteamAchievementProgress`

记录本地回环模式下通过 `IndicateAchievementProgress` 上报的成就进度快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamAchievementProgress(uint CurrentProgress, uint MaxProgress)` | 记录本地回环模式下通过 `IndicateAchievementProgress` 上报的成就进度快照。 |
| 属性 | `uint CurrentProgress { get; init; }` | 当前已完成进度值。 |
| 属性 | `uint MaxProgress { get; init; }` | 解锁所需最大进度值。 |

## `GFramework.Networking.Steam.Native` {#ns-gframework-networking-steam-native}

### `SteamworksNativeResolver` {#type-gframework-networking-steam-native-steamworksnativeresolver}

`public static class SteamworksNativeResolver`

为 `Steamworks.NET.AnyCPU` 提供跨平台原生库预加载、解析器安全注册与 P/Invoke 绑定自检。

> `Steamworks.NET.AnyCPU 2025.x` 在 `Steamworks.NativeMethods` 的静态构造函数中调用 `NativeLibrary.SetDllImportResolver(Assembly, DllImportResolver)`。若调用方先占用同一程序集的解析器槽位， 会触发 `InvalidOperationException` 并被包装为 `TypeInitializationException`。
> 因此本类按固定顺序执行：先从已登记搜索目录预加载原生 `steam_api` 动态库，再显式触发 `Steamworks.NativeMethods` 静态构造，最后仅在尚未注册解析器时挂载兜底解析器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryResolveBinaryNames(string? libraryName, out string fileName, out string simpleName)` | 将 `Steamworks.NET.AnyCPU` 的原生库名解析为当前平台对应的文件名与简名。 返回：若 `libraryName` 属于受支持的 Steamworks 原生库则返回 `true`。 |
| 方法 | `bool VerifyNativeBindingsLoadable(IEnumerable<string>? additionalSearchRoots)` | 验证当前进程的原生 Steamworks P/Invoke 绑定可正常加载并调用，不要求本机已运行 Steam 客户端。 返回：调用 `SteamAPI.IsSteamRunning()` 返回的当前 Steam 客户端运行状态。 |
| 方法 | `string GetCurrentRuntimeIdentifier()` | 获取当前进程对应的 Steamworks 原生库运行时标识符（如 `win-x64`、`linux-x64`、`osx-arm64`）。 返回：匹配的 RID；不支持的平台返回空字符串。 |
| 方法 | `void EnsureRegistered(IEnumerable<string>? additionalSearchRoots)` | 幂等地预加载原生 Steam 动态库并确保 `Steamworks.NET` 解析器已安全初始化。 |
| 方法 | `void RegisterSearchRoots(IEnumerable<string>? searchRoots)` | 注册额外的原生 Steam 库搜索根目录（例如宿主可执行文件目录或引擎构建输出目录）。 |

## `GFramework.Networking.Steam.Storage` {#ns-gframework-networking-steam-storage}

### `InMemorySteamRemoteStorage` {#type-gframework-networking-steam-storage-inmemorysteamremotestorage}

`public sealed class InMemorySteamRemoteStorage`

线程安全的纯内存 `ISteamRemoteStorage` 实现，供本地回环模拟与单元测试验证云存档读写和配额语义。

> 创建内存云存储后端实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemorySteamRemoteStorage(ulong totalQuotaBytes, Func<bool>? availabilityGate)` | 线程安全的纯内存 `ISteamRemoteStorage` 实现，供本地回环模拟与单元测试验证云存档读写和配额语义。 |
| 属性 | `bool IsAvailable { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsCloudEnabledForAccount { get; set; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsCloudEnabledForApp { get; set; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsEnabled { get; set; }` | 获取或设置本地可用性开关（在无外部判定委托时生效）。 |
| 属性 | `ulong TotalQuotaBytes { get; set; }` | 获取或设置模拟的云端总配额（字节）。 |
| 方法 | `bool DeleteFile(string fileName)` | 继承自基类或接口文档。 |
| 方法 | `bool FileExists(string fileName)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetQuota(out SteamCloudQuota quota)` | 继承自基类或接口文档。 |
| 方法 | `bool WriteAllBytes(string fileName, byte[] data)` | 继承自基类或接口文档。 |
| 方法 | `byte[]? ReadAllBytes(string fileName)` | 继承自基类或接口文档。 |
| 方法 | `int GetFileSize(string fileName)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<SteamCloudFileInfo> ListFiles()` | 继承自基类或接口文档。 |
| 字段 | `const ulong DefaultQuotaBytes` | 默认模拟云端总配额（100 MiB）。 |

### `ISteamRemoteStorage` {#type-gframework-networking-steam-storage-isteamremotestorage}

`public interface ISteamRemoteStorage`

抽象 Steamworks Remote Storage（Steam Cloud）的底层文件读写与配额查询契约， 以便在生产 Steamworks、本地回环模式与纯内存单元测试之间无缝切换。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsAvailable { get; }` | 获取当前远端存储后端是否处于可用状态。 |
| 属性 | `bool IsCloudEnabledForAccount { get; }` | 获取当前 Steam 账号是否启用了 Steam Cloud。 |
| 属性 | `bool IsCloudEnabledForApp { get; }` | 获取当前应用是否启用了 Steam Cloud。 |
| 方法 | `bool DeleteFile(string fileName)` | 删除指定云端文件。 返回：删除成功返回 `true`。 |
| 方法 | `bool FileExists(string fileName)` | 检查指定云端文件是否存在。 返回：文件存在时返回 `true`。 |
| 方法 | `bool TryGetQuota(out SteamCloudQuota quota)` | 尝试查询当前云端存储的总配额与可用空间。 返回：查询成功返回 `true`。 |
| 方法 | `bool WriteAllBytes(string fileName, byte[] data)` | 将原始字节内容写入指定云端文件。 返回：写入成功返回 `true`。 |
| 方法 | `byte[]? ReadAllBytes(string fileName)` | 读取指定云端文件的全部原始字节；不存在、读取失败或不可用时返回 `null`。 返回：原始字节数组，或 `null`。 |
| 方法 | `int GetFileSize(string fileName)` | 获取指定云端文件的字节大小；不存在或不可用时返回 `0`。 返回：文件字节数。 |
| 方法 | `IReadOnlyList<SteamCloudFileInfo> ListFiles()` | 枚举当前云端存储中的全部文件信息列表。 返回：云端文件信息只读列表。 |

### `NullSteamRemoteStorage` {#type-gframework-networking-steam-storage-nullsteamremotestorage}

`public sealed class NullSteamRemoteStorage`

禁用或离线降级模式下使用的空操作 `ISteamRemoteStorage` 实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsAvailable { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsCloudEnabledForAccount { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsCloudEnabledForApp { get; }` | 继承自基类或接口文档。 |
| 属性 | `NullSteamRemoteStorage Instance { get; }` | 获取无状态的默认单例实例。 |
| 方法 | `bool DeleteFile(string fileName)` | 继承自基类或接口文档。 |
| 方法 | `bool FileExists(string fileName)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetQuota(out SteamCloudQuota quota)` | 继承自基类或接口文档。 |
| 方法 | `bool WriteAllBytes(string fileName, byte[] data)` | 继承自基类或接口文档。 |
| 方法 | `byte[]? ReadAllBytes(string fileName)` | 继承自基类或接口文档。 |
| 方法 | `int GetFileSize(string fileName)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<SteamCloudFileInfo> ListFiles()` | 继承自基类或接口文档。 |

### `SteamCloudFileInfo` {#type-gframework-networking-steam-storage-steamcloudfileinfo}

`public readonly struct SteamCloudFileInfo`

描述 Steam Cloud（Remote Storage）中单个文件的元数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamCloudFileInfo(string Name, int SizeBytes)` | 描述 Steam Cloud（Remote Storage）中单个文件的元数据。 |
| 属性 | `int SizeBytes { get; init; }` | 文件大小（字节）。 |
| 属性 | `string Name { get; init; }` | Steam Cloud 文件相对路径名称。 |

### `SteamCloudQuota` {#type-gframework-networking-steam-storage-steamcloudquota}

`public readonly struct SteamCloudQuota`

描述当前用户在 Steam Cloud（Remote Storage）中的总配额与剩余可用字节数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamCloudQuota(ulong TotalBytes, ulong AvailableBytes)` | 描述当前用户在 Steam Cloud（Remote Storage）中的总配额与剩余可用字节数。 |
| 属性 | `ulong AvailableBytes { get; init; }` | 当前剩余可用空间（字节）。 |
| 属性 | `ulong TotalBytes { get; init; }` | 云存储总配额（字节）。 |
| 属性 | `ulong UsedBytes { get; }` | 获取已使用的字节数。 |

### `SteamCloudStorage` {#type-gframework-networking-steam-storage-steamcloudstorage}

`public sealed class SteamCloudStorage`

基于 `ISteamRemoteStorage` 的全异步 `IStorage` 实现： 将框架标准键值存储与无损快照契约映射到 Steam Cloud 扁平/虚拟路径文件空间，支持原始字节快照、UTF-8 文本与自定义 `ISerializer`。

> `SteamCloudStorage.TryCreateSnapshotAsync(string, StorageSnapshot, CancellationToken)` 的排他建档原子性在进程内按底层 `ISteamRemoteStorage` 实例串行协调， 即使多个 `SteamCloudStorage` 包装共享同一后端实例也不会并发互相覆写； 跨进程 Steam Cloud 同步一致性仍受 Steam 后端能力边界约束。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamCloudStorage(ISteamRemoteStorage remoteStorage, ISerializer? serializer, string? keyPrefix)` | 基于 `ISteamRemoteStorage` 的全异步 `IStorage` 实现： 将框架标准键值存储与无损快照契约映射到 Steam Cloud 扁平/虚拟路径文件空间，支持原始字节快照、UTF-8 文本与自定义 `ISerializer`。 |
| 属性 | `ISteamRemoteStorage RemoteStorage { get; }` | 获取底层 `ISteamRemoteStorage` 实例。 |
| 方法 | `Task CreateDirectoryAsync(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task DeleteAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IReadOnlyList<string>> ListFilesAsync(string path, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `SteamworksRemoteStorage` {#type-gframework-networking-steam-storage-steamworksremotestorage}

`public sealed class SteamworksRemoteStorage`

基于原生 `Steamworks.SteamRemoteStorage` 的生产环境 Steam Cloud 后端实现， 通过 `SteamMainThreadDispatcher` 保证全部原生远程存储 API 在 Steam 主线程执行。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamworksRemoteStorage(Func<bool> isPlatformAvailable, Action<string>? log)` | 创建生产环境 Steam Remote Storage 包装实例。 |
| 属性 | `bool IsAvailable { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsCloudEnabledForAccount { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsCloudEnabledForApp { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool DeleteFile(string fileName)` | 继承自基类或接口文档。 |
| 方法 | `bool FileExists(string fileName)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetQuota(out SteamCloudQuota quota)` | 继承自基类或接口文档。 |
| 方法 | `bool WriteAllBytes(string fileName, byte[] data)` | 继承自基类或接口文档。 |
| 方法 | `byte[]? ReadAllBytes(string fileName)` | 继承自基类或接口文档。 |
| 方法 | `int GetFileSize(string fileName)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<SteamCloudFileInfo> ListFiles()` | 继承自基类或接口文档。 |

## `GFramework.Networking.Steam.Transport` {#ns-gframework-networking-steam-transport}

### `ISteamSocketsBackend` {#type-gframework-networking-steam-transport-isteamsocketsbackend}

`public interface ISteamSocketsBackend`

最小 Steam 对等套接字原语抽象，将 `SteamPeerTransport<T>` 与原生 Steamworks 绑定解耦， 支持在纯内存单元测试与本地跨进程回环环境中确定性验证完整传输状态机。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsDisposed { get; }` | 获取当前套接字后端是否已释放并禁止继续访问底层连接或监听句柄。 |
| 方法 | `bool AcceptConnection(uint connection)` | 接受一个入站对等连接请求。 返回：接受成功返回 `true`。 |
| 方法 | `bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable)` | 向指定连接发送一条原始字节载荷。 返回：压入底层发送队列成功返回 `true`。 |
| 方法 | `bool TryGetConnectionDiagnostics(uint connection, out SteamConnectionDiagnostics diagnostics)` | 尝试读取指定连接句柄的实时队列积压、吞吐速率与链路质量诊断指标。 返回：成功获取实时诊断信息返回 `true`；否则返回 `false`。 |
| 方法 | `bool TrySendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable, out string? errorCode)` | 尝试向指定连接发送一条原始字节载荷，并在失败时输出机器可读的底层错误码。 返回：压入底层发送队列成功返回 `true`。 |
| 方法 | `uint Connect(ulong remoteSteamId, int virtualPort)` | 向远端 64 位 SteamID 发起对等连接，失败时返回 0。 返回：非零连接句柄，或失败时返回 0。 |
| 方法 | `uint CreateListenSocket(int virtualPort)` | 在指定虚拟端口创建对等监听套接字，失败时返回 0。 返回：非零监听句柄，或失败时返回 0。 |
| 方法 | `void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)` | 关闭指定对等连接，可选启用 linger 以冲刷待发可靠报文。 |
| 方法 | `void CloseListenSocket(uint listenSocket)` | 关闭已创建的对等监听套接字。 |
| 方法 | `void ConfigureSocketOptions(SteamSocketConfigOptions options)` | 配置后续创建监听套接字或发起出站连接时应用的可选底层 SDR 传输参数。 |
| 方法 | `void DrainEvents(Action<SteamSocketEvent> onEvent)` | 在调用线程排空全部排队的连接状态变更事件。 |
| 方法 | `void FlushMessages(uint connection)` | 立即冲刷指定连接上缓冲的出站报文。 |
| 方法 | `void ReceiveAllPendingMessages(uint connection, Action<byte[]> onPayload)` | 在连接关闭前按有界原生批次循环排空已到达的全部入站载荷，避免截断断连前已入队的可靠报文。 |
| 方法 | `void ReceiveMessages(uint connection, Action<byte[]> onPayload)` | 排空指定连接上已到达的入站载荷（受后端默认单次轮询上限保护）。 |
| 方法 | `void ReceiveMessages(uint connection, int maxMessages, Action<byte[]> onPayload)` | 排空指定连接上最多 `maxMessages` 条已到达的入站载荷（小于等于 0 时使用后端默认单次上限）。 |

### `SteamConnectionDiagnostics` {#type-gframework-networking-steam-transport-steamconnectiondiagnostics}

`public readonly struct SteamConnectionDiagnostics`

封装单条 Steamworks SDR 连接的实时队列与链路质量诊断快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamConnectionDiagnostics(int PingMs, int PendingReliableBytes, int PendingUnreliableBytes, float OutBytesPerSecond, float InBytesPerSecond, float LocalConnectionQuality, float RemoteConnectionQuality)` | 封装单条 Steamworks SDR 连接的实时队列与链路质量诊断快照。 |
| 属性 | `float InBytesPerSecond { get; init; }` | 当前入站吞吐速率（字节/秒）。 |
| 属性 | `float LocalConnectionQuality { get; init; }` | 本地侧评估的连接质量（`[0, 1]`，越接近 1 越稳定）。 |
| 属性 | `float OutBytesPerSecond { get; init; }` | 当前出站吞吐速率（字节/秒）。 |
| 属性 | `float RemoteConnectionQuality { get; init; }` | 远端侧反馈的连接质量（`[0, 1]`，越接近 1 越稳定）。 |
| 属性 | `int PendingReliableBytes { get; init; }` | 尚未发送或已排队等待重传的可靠数据字节数（不含已发送仅待确认的字节）。 |
| 属性 | `int PendingUnreliableBytes { get; init; }` | 尚未发送的不可靠队列积压字节数。 |
| 属性 | `int PingMs { get; init; }` | 底层 SDR 测得的当前往返延迟（毫秒）。 |

### `SteamConnectionState` {#type-gframework-networking-steam-transport-steamconnectionstate}

`public enum SteamConnectionState`

映射自 Steamworks `ESteamNetworkingConnectionState` 的标准化对等连接状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `ClosedByPeer` | 远端对等体已关闭连接。 |
| 字段 | `Connected` | 连接已建立并可收发协议报文。 |
| 字段 | `Connecting` | 房主收到入站连接请求或客机正在发起出站握手。 |
| 字段 | `FindingRoute` | 正在通过 Valve SDR 协商中继路由。 |
| 字段 | `None` | 无活跃连接状态。 |
| 字段 | `ProblemDetectedLocally` | 本地网络异常、超时或中继故障导致连接终止。 |

### `SteamPeerTransport<TEnvelope>` {#type-gframework-networking-steam-transport-steampeertransport-1}

`public sealed class SteamPeerTransport<TEnvelope>`

承载 `SteamPeerTransport<T>` 的套接字状态事件回调、连接跟踪与资源关闭逻辑。

> 线程安全：该传输面向单线程游戏循环或专用轮询线程设计，不是线程安全类型。调用方应在统一线程上执行 `SteamPeerTransport<T>.StartHost(ulong, int, int)`、`SteamPeerTransport<T>.JoinHost(ulong, int)`、`SteamPeerTransport<T>.Poll(double)`、`SteamPeerTransport<T>.Send(T, int, bool)`、 `SteamPeerTransport<T>.Close()` 与 `SteamPeerTransport<T>.Dispose()`。
> 重连与退房语义：`SteamPeerTransport<T>.Close()` 仅关闭当前活跃套接字，保留客机重连目标且不触发 `onDisposed` 退房清理回调，以便在局内断线重连宽限窗口内保留 Steam 大厅归属； `SteamPeerTransport<T>.Dispose()` 负责永久销毁传输、触发一次退房回调并释放底层后端。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamPeerTransport(IPacketCodec<TEnvelope> codec, ISteamSocketsBackend backend, SteamPeerTransportOptions? options, Action? onDisposed)` | 使用指定协议编解码器、套接字后端与可选配置创建 Steam 对等传输实例。 |
| 属性 | `bool CanReconnect { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsActive { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsConnected { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsHost { get; }` | 继承自基类或接口文档。 |
| 属性 | `int EndpointPort { get; }` | 继承自基类或接口文档。 |
| 属性 | `int MaxClients { get; }` | 获取当前允许接入的最大远程客机数量。 |
| 属性 | `int? RemotePeerId { get; }` | 继承自基类或接口文档。 |
| 属性 | `IReadOnlyCollection<int> ConnectedPeers { get; }` | 继承自基类或接口文档。 |
| 属性 | `PeerConnectionState ConnectionState { get; }` | 继承自基类或接口文档。 |
| 属性 | `string EndpointAddress { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool JoinHost(ulong hostSteamId, int virtualPort)` | 作为客机向目标房主的 64 位 SteamID 发起对等连接。 返回：连接请求成功提交返回 `true`。 |
| 方法 | `bool StartHost(ulong localSteamId, int maxClients, int virtualPort)` | 启动房主监听，接受来自远端 Steam 对等体的入站连接。 返回：监听创建成功返回 `true`。 |
| 方法 | `bool TryCapturePeerDiagnostics(int peerId, out PeerTransportDiagnosticsSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetPeerDiagnostics(int peerId, out SteamConnectionDiagnostics diagnostics)` | 尝试获取指定对等体底层 SDR 连接的实时发送队列积压、延迟与吞吐诊断快照。 返回：成功获取实时诊断信息返回 `true`；否则返回 `false`。 |
| 方法 | `bool TryGetPeerSteamId(int peerId, out ulong steamId)` | 尝试获取指定已连接对等体关联的 64 位 SteamID。 返回：目标对等体当前处于已连接状态且存在非零 SteamID 记录时返回 `true`；否则返回 `false`。 |
| 方法 | `bool TryReconnect()` | 继承自基类或接口文档。 |
| 方法 | `PeerSendResult TryBroadcast(TEnvelope envelope, ICollection<PeerSendOutcome> outcomes, bool reliable)` | 继承自基类或接口文档。 |
| 方法 | `PeerSendResult TrySend(TEnvelope envelope, int targetPeerId, bool reliable)` | 继承自基类或接口文档。 |
| 方法 | `PeerTransportDiagnosticsSnapshot CaptureTransportDiagnostics()` | 继承自基类或接口文档。 |
| 方法 | `void Close()` | 仅关闭当前活跃套接字，保留客机重连目标与 Steam 房间归属；永久退房与后端释放由 `SteamPeerTransport<T>.Dispose()` 负责。 |
| 方法 | `void DisconnectPeer(int peerId, bool force)` | 继承自基类或接口文档。 |
| 方法 | `void DisconnectPeerAfterFlush(int peerId)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 永久销毁传输实例：关闭全部套接字、触发一次退房清理回调并释放底层后端。 |
| 方法 | `void Poll(double deltaSeconds)` | 继承自基类或接口文档。 |
| 方法 | `void Send(TEnvelope envelope, int targetPeerId, bool reliable)` | 继承自基类或接口文档。 |
| 方法 | `void SetMaxClients(int maxClients)` | 建房后动态调整房主允许接入的最大远程客机数量（不强踢已连入对等体）。 |
| 事件 | `event EventHandler<PeerConnectedEventArgs>? PeerConnected` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<PeerDisconnectedEventArgs>? PeerDisconnected` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<PeerMessageDecodeFailedEventArgs>? MessageDecodeFailed` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<PeerMessageReceivedEventArgs<TEnvelope>>? MessageReceived` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<PeerPacketSendFailedEventArgs>? PacketSendFailed` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler<TransportDisconnectedEventArgs>? Disconnected` | 继承自基类或接口文档。 |
| 字段 | `const int DefaultVirtualPort` | Steam 对等监听与拨号的默认虚拟端口索引。 |

### `SteamPeerTransportOptions` {#type-gframework-networking-steam-transport-steampeertransportoptions}

`public sealed class SteamPeerTransportOptions`

配置 `SteamPeerTransport<T>` 的超时、MTU 自动升级阈值、并发上限与默认断连本地化消息键。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamPeerTransportOptions()` | — |
| 属性 | `double ConnectTimeoutSeconds { get; init; }` | 获取或初始化客户端建连超时秒数（必须为有限正数，默认 12 秒，为首次 Valve SDR 中继路由协商预留窗口）。 |
| 属性 | `double PendingHandshakeTimeoutSeconds { get; init; }` | 获取或初始化主机侧已接受但尚未完成握手的半开入站连接超时秒数（必须为有限正数，默认 15 秒； 超时后主机将驱逐该半开句柄并释放并发名额，避免永久占用 `MaxClients` 席位）。 |
| 属性 | `int MaxDeferredInboundPacketsPerPeer { get; init; }` | 获取或初始化单个对等连接在超出 `SteamPeerTransportOptions.MaxPacketsPerPoll` 预算后最多允许暂存的延迟入站报文数 （必须为正数，默认 512；超出上限时断开对应连接并上报诊断原因，防止恶意洪泛导致无界内存增长）。 |
| 属性 | `int MaxPacketsPerPoll { get; init; }` | 获取或初始化单次 `SteamPeerTransport<T>.Poll(double)` 最多排空并派发的入站报文数 （0 表示不限制，小于 0 时校验失败；默认 256）。 |
| 属性 | `int MaxSupportedClients { get; init; }` | 获取或初始化主机模式允许配置的最大远程客户端上限（至少为 1，默认 32）。 |
| 属性 | `int ReliableUpgradeThresholdBytes { get; init; }` | 获取或初始化不可靠报文自动升级为可靠传输的字节阈值（必须大于等于 0，默认 1200 字节）。 |
| 属性 | `int? SendBufferSizeBytes { get; init; }` | 获取或初始化可选的底层 Valve SDR 单连接发送缓冲区字节上限（默认 `null` 表示保留 Steamworks 默认值； 为高吞吐权威状态快照同步可配置例如 `2 * 1024 * 1024`）。 |
| 属性 | `int? SendRateMaxBytesPerSecond { get; init; }` | 获取或初始化可选的底层 Valve SDR 最大发送速率（字节/秒；默认 `null` 表示保留 Steamworks 默认值）。 |
| 属性 | `int? SendRateMinBytesPerSecond { get; init; }` | 获取或初始化可选的底层 Valve SDR 最小发送速率（字节/秒；默认 `null` 表示保留 Steamworks 默认值）。 |
| 属性 | `int? TimeoutConnectedMs { get; init; }` | 获取或初始化可选的底层 Valve SDR 已建立连接超时（毫秒；默认 `null` 表示保留 Steamworks 默认值， 高 RTT 或易抖动的跨区域对等会话可按需放宽以避免误判失联）。 |
| 属性 | `int? TimeoutInitialMs { get; init; }` | 获取或初始化可选的底层 Valve SDR 建连握手初始超时（毫秒；默认 `null` 表示保留 Steamworks 默认值， 高 RTT 中继路由场景可按需放宽）。 |
| 属性 | `LocalizedMessage ConnectFailedDetail { get; init; }` | 获取或初始化客户端建连失败时的默认结构化本地化说明。 |
| 属性 | `LocalizedMessage ConnectTimeoutDetail { get; init; }` | 获取或初始化客户端建连超时时的默认结构化本地化说明。 |
| 属性 | `LocalizedMessage HostDisconnectedDetail { get; init; }` | 获取或初始化客户端已连入后与主机断开时的默认结构化本地化说明。 |
| 属性 | `LocalizedMessage PeerDisconnectedDetail { get; init; }` | 获取或初始化主机检测到远程对等体断开时的默认结构化本地化说明。 |
| 属性 | `TimeProvider? TimeProvider { get; init; }` | 获取或初始化用于记录诊断时间戳（最近心跳与最近收包时间）的可选时钟提供器； 默认 `null` 表示使用 `TimeProvider.System`。 |

### `SteamRelayNetworkAvailability` {#type-gframework-networking-steam-transport-steamrelaynetworkavailability}

`public enum SteamRelayNetworkAvailability`

表示 Steam Datagram Relay（SDR）中继网络的可用性阶段，与 Steamworks `ESteamNetworkingAvailability` 对齐。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Attempting` | 正在尝试获取 SDR 网络配置与中继测速。 |
| 字段 | `CannotTry` | 当前环境无法尝试访问 SDR 中继网络（如离线或禁用状态）。 |
| 字段 | `Current` | SDR 中继网络已就绪，可用于路由连接。 |
| 字段 | `Failed` | SDR 中继网络初始化或连接失败。 |
| 字段 | `NeverTried` | 尚未请求初始化 SDR 中继网络。 |
| 字段 | `Previously` | 此前曾就绪，当前处于陈旧或重新验证状态。 |
| 字段 | `Retrying` | 此前尝试失败，正在后台重试。 |
| 字段 | `Unknown` | 状态未知或底层平台未初始化。 |
| 字段 | `Waiting` | 正在等待前置网络依赖就绪。 |

### `SteamRelayNetworkHelper` {#type-gframework-networking-steam-transport-steamrelaynetworkhelper}

`public static class SteamRelayNetworkHelper`

提供 Steam Datagram Relay（SDR）中继网络预热与异步就绪等待辅助方法。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task<SteamRelayNetworkStatus> WaitForRelayNetworkReadyAsync(ISteamPlatform platform, TimeSpan timeout, TimeSpan? pollInterval, bool pumpCallbacks, CancellationToken cancellationToken)` | 触发 SDR 中继网络预热并轮询等待其进入 `SteamRelayNetworkStatus.IsReady` 状态， 在就绪、进入终态失败或超时后立即返回最新状态快照。 返回：等待结束时的最新 `SteamRelayNetworkStatus` 快照。 |
| 字段 | `static readonly TimeSpan DefaultPollInterval` | 默认 SDR 状态轮询间隔（50 毫秒）。 |

### `SteamRelayNetworkStatus` {#type-gframework-networking-steam-transport-steamrelaynetworkstatus}

`public sealed class SteamRelayNetworkStatus`

表示 Steam Datagram Relay（SDR）中继网络就绪状态快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamRelayNetworkStatus(SteamRelayNetworkAvailability Availability, SteamRelayNetworkAvailability NetworkConfigAvailability, SteamRelayNetworkAvailability AnyRelayAvailability, bool IsPingMeasurementInProgress, string DebugMessage)` | 表示 Steam Datagram Relay（SDR）中继网络就绪状态快照。 |
| 属性 | `bool IsPingMeasurementInProgress { get; init; }` | 当前是否正在执行中继节点延迟测速。 |
| 属性 | `bool IsReady { get; }` | 获取一个布尔值，指示 SDR 中继网络是否已达到 `SteamRelayNetworkAvailability.Current` 就绪状态。 |
| 属性 | `bool IsTerminalFailure { get; }` | 获取一个布尔值，指示 SDR 中继网络是否已进入不可恢复的失败状态。 |
| 属性 | `SteamRelayNetworkAvailability AnyRelayAvailability { get; init; }` | 至少一个可用 Valve 中继节点的连通可用性。 |
| 属性 | `SteamRelayNetworkAvailability Availability { get; init; }` | SDR 中继网络总体可用性。 |
| 属性 | `SteamRelayNetworkAvailability NetworkConfigAvailability { get; init; }` | SDR 配置文件下载与校验可用性。 |
| 属性 | `SteamRelayNetworkStatus Unavailable { get; }` | 获取平台不可用时的默认不可达状态快照。 |
| 属性 | `string DebugMessage { get; init; }` | 底层 Steamworks 诊断消息文本。 |

### `SteamSocketConfigOptions` {#type-gframework-networking-steam-transport-steamsocketconfigoptions}

`public readonly struct SteamSocketConfigOptions`

封装传递给底层 Valve SDR 套接字后端的可选传输缓冲区、发送速率与连接超时调优参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamSocketConfigOptions(int? sendBufferSizeBytes, int? sendRateMinBytesPerSecond, int? sendRateMaxBytesPerSecond)` | 仅指定缓冲区与发送速率参数创建配置（保留既有三参数构造函数签名）。 |
| 构造函数 | `SteamSocketConfigOptions(int? SendBufferSizeBytes, int? SendRateMinBytesPerSecond, int? SendRateMaxBytesPerSecond, int? TimeoutInitialMs, int? TimeoutConnectedMs)` | 封装传递给底层 Valve SDR 套接字后端的可选传输缓冲区、发送速率与连接超时调优参数。 |
| 属性 | `bool HasAnyOption { get; }` | 获取当前配置是否至少启用了一项底层套接字调优参数。 |
| 属性 | `int? SendBufferSizeBytes { get; init; }` | 可选的单个连接发送缓冲区字节上限（对应 `k_ESteamNetworkingConfig_SendBufferSize`）。 |
| 属性 | `int? SendRateMaxBytesPerSecond { get; init; }` | 可选的最大发送速率（字节/秒，对应 `k_ESteamNetworkingConfig_SendRateMax`）。 |
| 属性 | `int? SendRateMinBytesPerSecond { get; init; }` | 可选的最小发送速率（字节/秒，对应 `k_ESteamNetworkingConfig_SendRateMin`）。 |
| 属性 | `int? TimeoutConnectedMs { get; init; }` | 可选的已建立连接保活超时毫秒数（对应 `k_ESteamNetworkingConfig_TimeoutConnected`）。 |
| 属性 | `int? TimeoutInitialMs { get; init; }` | 可选的建连握手初始超时毫秒数（对应 `k_ESteamNetworkingConfig_TimeoutInitial`）。 |
| 方法 | `void Deconstruct(out int? SendBufferSizeBytes, out int? SendRateMinBytesPerSecond, out int? SendRateMaxBytesPerSecond)` | 解构缓冲区与发送速率三项配置（保留既有三元组解构签名与命名参数）。 |

### `SteamSocketEvent` {#type-gframework-networking-steam-transport-steamsocketevent}

`public readonly struct SteamSocketEvent`

由 `ISteamSocketsBackend` 上报的单个连接生命周期状态变更事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamSocketEvent(uint ConnectionHandle, uint ListenSocketHandle, ulong RemoteSteamId, SteamConnectionState OldState, SteamConnectionState NewState, int EndReason, string DebugReason)` | 由 `ISteamSocketsBackend` 上报的单个连接生命周期状态变更事件。 |
| 属性 | `int EndReason { get; init; }` | 后端特定的断开原因码。 |
| 属性 | `SteamConnectionState NewState { get; init; }` | 变更后的连接状态。 |
| 属性 | `SteamConnectionState OldState { get; init; }` | 变更前的连接状态。 |
| 属性 | `string DebugReason { get; init; }` | 简短诊断说明文本。 |
| 属性 | `uint ConnectionHandle { get; init; }` | 后端分配的不透明连接句柄。 |
| 属性 | `uint ListenSocketHandle { get; init; }` | 房主入站监听套接字句柄（客机出站连接为 0）。 |
| 属性 | `ulong RemoteSteamId { get; init; }` | 远端对等体的 64 位 SteamID。 |

### `SteamworksSocketsBackend` {#type-gframework-networking-steam-transport-steamworkssocketsbackend}

`public sealed class SteamworksSocketsBackend`

基于 Valve SDR `SteamNetworkingSockets` 的生产级 `ISteamSocketsBackend` 实现。

> 线程安全：事件队列使用 `ConcurrentQueue<T>`，其余套接字调用遵循 Steamworks 主线程轮询模型。
> DoS 与关闭防护：单次 `SteamworksSocketsBackend.ReceiveMessages(uint, int, Action<byte[]>)` 强制受报文条数预算与单条载荷字节上限约束， 超限原生消息会在托管字节数组分配之前直接丢弃并释放；`SteamworksSocketsBackend.Dispose()` 会主动关闭已追踪的监听与连接句柄， 释放后一切后端调用均短路返回，避免在 `SteamAPI.Shutdown` 之后触碰原生套接字接口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamworksSocketsBackend(Action<SteamworksSocketsBackend>? onDisposed)` | 使用默认单次轮询条数上限与单条载荷字节上限创建 Valve SDR 套接字后端实例。 |
| 构造函数 | `SteamworksSocketsBackend(Action<SteamworksSocketsBackend>? onDisposed, int maxMessagesPerReceive, int maxMessageSizeBytes)` | 使用显式单次轮询条数上限与单条载荷字节上限创建 Valve SDR 套接字后端实例。 |
| 属性 | `bool IsDisposed { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool AcceptConnection(uint connection)` | 继承自基类或接口文档。 |
| 方法 | `bool SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetConnectionDiagnostics(uint connection, out SteamConnectionDiagnostics diagnostics)` | 继承自基类或接口文档。 |
| 方法 | `bool TrySendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable, out string? errorCode)` | 继承自基类或接口文档。 |
| 方法 | `uint Connect(ulong remoteSteamId, int virtualPort)` | 继承自基类或接口文档。 |
| 方法 | `uint CreateListenSocket(int virtualPort)` | 继承自基类或接口文档。 |
| 方法 | `void CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)` | 继承自基类或接口文档。 |
| 方法 | `void CloseListenSocket(uint listenSocket)` | 继承自基类或接口文档。 |
| 方法 | `void ConfigureSocketOptions(SteamSocketConfigOptions options)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void DrainEvents(Action<SteamSocketEvent> onEvent)` | 继承自基类或接口文档。 |
| 方法 | `void FlushMessages(uint connection)` | 继承自基类或接口文档。 |
| 方法 | `void ReceiveAllPendingMessages(uint connection, Action<byte[]> onPayload)` | 继承自基类或接口文档。 |
| 方法 | `void ReceiveMessages(uint connection, Action<byte[]> onPayload)` | 继承自基类或接口文档。 |
| 方法 | `void ReceiveMessages(uint connection, int maxMessages, Action<byte[]> onPayload)` | 继承自基类或接口文档。 |
| 字段 | `const int DefaultMaxMessageSizeBytes` | 单条入站原生消息允许拷贝到托管堆的默认最大字节数（1 MiB）。 |
| 字段 | `const int DefaultMaxMessagesPerReceive` | 单次 `SteamworksSocketsBackend.ReceiveMessages(uint, Action<byte[]>)` 轮询默认允许提取的最大原生报文条数。 |

## `GFramework.Networking.Steam.Ugc` {#ns-gframework-networking-steam-ugc}

### `ISteamUgcClient` {#type-gframework-networking-steam-ugc-isteamugcclient}

`public interface ISteamUgcClient`

引擎无关的 Steam Workshop / UGC 客户端契约：封装已订阅条目列表、安装信息查询、条目详情查询、 订阅/退订、下载以及安全的内容目录枚举与文件读取能力。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsAvailable { get; }` | 获取当前 UGC 客户端后端是否可用。 |
| 方法 | `bool TryGetItemInstallInfo(ulong publishedFileId, out SteamUgcItemInstallInfo installInfo)` | 尝试查询指定工坊条目的本地安装目录、磁盘占用与时间戳快照。 返回：条目已安装且成功读取安装目录信息时返回 `true`；否则返回 `false`。 |
| 方法 | `IReadOnlyList<string> ListContentFiles(ulong publishedFileId, string? relativeSubdirectory)` | 枚举已安装工坊条目内容目录下的相对文件路径列表（使用正斜杠分隔），并校验子目录无路径穿越。 返回：按序排列的条目内相对路径只读列表；不可用、未安装、子目录非法或不存在时返回空列表。 |
| 方法 | `IReadOnlyList<ulong> GetSubscribedItemIds(bool includeLocallyDisabled)` | 获取当前用户已订阅的 64 位工坊条目 ID 列表；平台不可用时返回空列表。 返回：按确定性顺序排列的已订阅条目 ID 只读列表。 |
| 方法 | `SteamUgcContentReadResult ReadContentFile(ulong publishedFileId, string relativePath)` | 安全读取已安装工坊条目内容目录内指定相对路径文件的原始字节，并拒绝任何路径穿越或符号链接越界。 返回：包含读取字节或结构化失败分类的读取结果。 |
| 方法 | `SteamUgcItemState GetItemState(ulong publishedFileId)` | 获取指定工坊条目当前的按位状态标志；平台不可用或条目 ID 为 0 时返回 `SteamUgcItemState.None`。 返回：条目的按位状态标志。 |
| 方法 | `Task<SteamUgcOperationResult> DownloadItemAsync(ulong publishedFileId, bool highPriority, CancellationToken cancellationToken)` | 触发并异步等待指定 Steam Workshop 条目的内容下载完成。 返回：包含下载结果与结构化失败分类的异步任务。 |
| 方法 | `Task<SteamUgcOperationResult> SubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | 异步订阅指定 Steam Workshop 条目。 返回：包含订阅结果与结构化失败分类的异步任务。 |
| 方法 | `Task<SteamUgcOperationResult> UnsubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | 异步取消订阅指定 Steam Workshop 条目。 返回：包含退订结果与结构化失败分类的异步任务。 |
| 方法 | `Task<SteamUgcQueryResult> QueryItemsAsync(IReadOnlyList<ulong> publishedFileIds, CancellationToken cancellationToken)` | 按 64 位工坊条目 ID 列表异步查询条目元数据详情。 返回：包含查询结果与结构化失败分类的异步任务。 |

### `LoopbackDirectoryUgcClient` {#type-gframework-networking-steam-ugc-loopbackdirectoryugcclient}

`public sealed class LoopbackDirectoryUgcClient`

基于本地目录的零 Steam 依赖 `ISteamUgcClient` 测试与离线模拟实现。

> 每个工坊条目映射到 `<RootDirectory>/<PublishedFileId>/` 子目录，支持通过 `LoopbackDirectoryUgcClient.SeedItem(ulong, string, string, IReadOnlyDictionary<string, byte[]>, IReadOnlyList<string>, bool, bool, bool, ulong?)` 预置内容或在磁盘上直接准备条目文件夹，并在全部路径枚举与文件读取操作中严格校验路径穿越与符号链接越界。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LoopbackDirectoryUgcClient(string rootDirectory, Func<bool>? availabilityProbe, ulong defaultOwnerSteamId)` | 使用指定根目录创建本地目录回环 UGC 客户端实例。 |
| 属性 | `bool IsAvailable { get; }` | 继承自基类或接口文档。 |
| 属性 | `string RootDirectory { get; }` | 获取本地回环 UGC 根目录的绝对路径。 |
| 方法 | `bool SetItemLocallyDisabled(ulong publishedFileId, bool disabled)` | 设置指定本地回环条目的本地禁用状态（用于测试 `LoopbackDirectoryUgcClient.GetSubscribedItemIds(bool)` 的过滤行为）。 返回：条目存在并更新成功返回 `true`；否则返回 `false`。 |
| 方法 | `bool TryGetItemInstallInfo(ulong publishedFileId, out SteamUgcItemInstallInfo installInfo)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<string> ListContentFiles(ulong publishedFileId, string? relativeSubdirectory)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<ulong> GetSubscribedItemIds(bool includeLocallyDisabled)` | 继承自基类或接口文档。 |
| 方法 | `SteamUgcContentReadResult ReadContentFile(ulong publishedFileId, string relativePath)` | 继承自基类或接口文档。 |
| 方法 | `SteamUgcItemState GetItemState(ulong publishedFileId)` | 继承自基类或接口文档。 |
| 方法 | `string SeedItem(ulong publishedFileId, string title, string description, IReadOnlyDictionary<string, byte[]>? files, IReadOnlyList<string>? tags, bool subscribed, bool installed, bool disabledLocally, ulong? ownerSteamId)` | 在本地目录中预置或更新一个模拟工坊条目及其内容文件，供自动化测试或离线开发使用。 返回：预置条目的本地目录绝对路径。 |
| 方法 | `Task<SteamUgcOperationResult> DownloadItemAsync(ulong publishedFileId, bool highPriority, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamUgcOperationResult> SubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamUgcOperationResult> UnsubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamUgcQueryResult> QueryItemsAsync(IReadOnlyList<ulong> publishedFileIds, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `NullSteamUgcClient` {#type-gframework-networking-steam-ugc-nullsteamugcclient}

`public sealed class NullSteamUgcClient`

禁用或非 Steam 环境下使用的空操作 `ISteamUgcClient` 实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsAvailable { get; }` | 继承自基类或接口文档。 |
| 属性 | `NullSteamUgcClient Instance { get; }` | 获取全局共享的空 UGC 客户端单例。 |
| 方法 | `bool TryGetItemInstallInfo(ulong publishedFileId, out SteamUgcItemInstallInfo installInfo)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<string> ListContentFiles(ulong publishedFileId, string? relativeSubdirectory)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<ulong> GetSubscribedItemIds(bool includeLocallyDisabled)` | 继承自基类或接口文档。 |
| 方法 | `SteamUgcContentReadResult ReadContentFile(ulong publishedFileId, string relativePath)` | 继承自基类或接口文档。 |
| 方法 | `SteamUgcItemState GetItemState(ulong publishedFileId)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamUgcOperationResult> DownloadItemAsync(ulong publishedFileId, bool highPriority, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamUgcOperationResult> SubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamUgcOperationResult> UnsubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamUgcQueryResult> QueryItemsAsync(IReadOnlyList<ulong> publishedFileIds, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `SteamUgcContentReadResult` {#type-gframework-networking-steam-ugc-steamugccontentreadresult}

`public sealed class SteamUgcContentReadResult`

封装从已安装 Steam Workshop / UGC 条目内容目录读取单个文件的结构化结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamUgcContentReadResult(bool Success, ulong PublishedFileId, string RelativePath, byte[]? Content, SteamUgcFailureKind FailureKind, string? ErrorMessage)` | 封装从已安装 Steam Workshop / UGC 条目内容目录读取单个文件的结构化结果。 |
| 属性 | `bool Success { get; init; }` | 读取成功时为 `true`；路径非法、未安装、缺失或发生 I/O 错误时为 `false`。 |
| 属性 | `byte[]? Content { get; init; }` | 读取成功的原始字节内容；失败时为 `null`。 |
| 属性 | `SteamUgcFailureKind FailureKind { get; init; }` | 失败时的结构化分类；成功时为 `SteamUgcFailureKind.None`。 |
| 属性 | `string RelativePath { get; init; }` | 规范化或请求的条目内相对路径。 |
| 属性 | `string? ErrorMessage { get; init; }` | 可选诊断错误信息；成功时为 `null`。 |
| 属性 | `ulong PublishedFileId { get; init; }` | 目标 64 位工坊条目唯一标识。 |

### `SteamUgcFailureKind` {#type-gframework-networking-steam-ugc-steamugcfailurekind}

`public enum SteamUgcFailureKind`

表示 Steam Workshop / UGC 操作的结构化失败分类，供调用方按类型区分离线、缺失、未安装、路径非法或超时等错误。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AccessDenied` | 无权限访问指定工坊条目或本地目录。 |
| 字段 | `Cancelled` | 操作被外部取消令牌或平台关闭流程取消。 |
| 字段 | `InvalidRequest` | 请求参数非法（例如条目 ID 为 0、空查询列表或包含非法路径穿越片段）。 |
| 字段 | `IoFailure` | Steamworks 远端或本地文件系统发生 I/O 错误。 |
| 字段 | `None` | 操作成功，无失败原因。 |
| 字段 | `NotFound` | 指定的工坊条目或条目内文件不存在。 |
| 字段 | `NotInstalled` | 指定的工坊条目尚未下载或安装到本地目录。 |
| 字段 | `Timeout` | 等待 Steamworks 异步回调超出操作时限。 |
| 字段 | `Unavailable` | Steam UGC 服务当前不可用或平台尚未初始化。 |
| 字段 | `Unknown` | 未归类的其他错误。 |

### `SteamUgcItemDetails` {#type-gframework-networking-steam-ugc-steamugcitemdetails}

`public sealed class SteamUgcItemDetails`

封装单个 Steam Workshop / UGC 条目的不可变元数据与本地状态详情。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamUgcItemDetails(ulong PublishedFileId, string Title, string Description, ulong OwnerSteamId, IReadOnlyList<string> Tags, DateTimeOffset? CreatedAtUtc, DateTimeOffset? UpdatedAtUtc, ulong TotalFileSizeBytes, SteamUgcItemState State, string? InstallDirectory)` | 封装单个 Steam Workshop / UGC 条目的不可变元数据与本地状态详情。 |
| 属性 | `DateTimeOffset? CreatedAtUtc { get; init; }` | 条目创建 UTC 时间；未知时为 `null`。 |
| 属性 | `DateTimeOffset? UpdatedAtUtc { get; init; }` | 条目最后更新 UTC 时间；未知时为 `null`。 |
| 属性 | `IReadOnlyList<string> Tags { get; init; }` | 条目关联的标签只读列表。 |
| 属性 | `SteamUgcItemState State { get; init; }` | 条目当前的按位状态标志。 |
| 属性 | `string Description { get; init; }` | 条目描述正文。 |
| 属性 | `string Title { get; init; }` | 条目标题。 |
| 属性 | `string? InstallDirectory { get; init; }` | 条目本地安装目录绝对路径；未安装时为 `null`。 |
| 属性 | `ulong OwnerSteamId { get; init; }` | 条目作者的 64 位 SteamID。 |
| 属性 | `ulong PublishedFileId { get; init; }` | 64 位工坊条目唯一标识。 |
| 属性 | `ulong TotalFileSizeBytes { get; init; }` | 条目内容总字节大小。 |

### `SteamUgcItemInstallInfo` {#type-gframework-networking-steam-ugc-steamugciteminstallinfo}

`public readonly struct SteamUgcItemInstallInfo`

封装单个 Steam Workshop / UGC 条目的本地安装目录、磁盘占用与时间戳快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamUgcItemInstallInfo(ulong PublishedFileId, bool IsInstalled, string InstallDirectory, ulong SizeOnDiskBytes, DateTimeOffset? UpdatedAtUtc, SteamUgcItemState State)` | 封装单个 Steam Workshop / UGC 条目的本地安装目录、磁盘占用与时间戳快照。 |
| 属性 | `bool IsInstalled { get; init; }` | 条目内容是否已完整安装到本地目录。 |
| 属性 | `DateTimeOffset? UpdatedAtUtc { get; init; }` | 条目最后安装或更新的 UTC 时间戳；未知时为 `null`。 |
| 属性 | `SteamUgcItemState State { get; init; }` | 条目当前的按位状态标志。 |
| 属性 | `string InstallDirectory { get; init; }` | 条目内容根目录的本地绝对路径；未安装时为空字符串。 |
| 属性 | `ulong PublishedFileId { get; init; }` | 64 位工坊条目唯一标识。 |
| 属性 | `ulong SizeOnDiskBytes { get; init; }` | 条目在本地磁盘上占用的字节数。 |

### `SteamUgcItemState` {#type-gframework-networking-steam-ugc-steamugcitemstate}

`public enum SteamUgcItemState`

表示 Steam Workshop / UGC 条目的按位状态标志，镜像原生 `EItemState` 语义且不向调用方暴露原生类型。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `DisabledLocally` | 条目已在本地被用户禁用。 |
| 字段 | `Downloading` | 条目内容当前正在下载。 |
| 字段 | `DownloadPending` | 条目已排队等待下载。 |
| 字段 | `Installed` | 条目内容已安装到本地磁盘。 |
| 字段 | `LegacyItem` | 条目为旧版 Steam Cloud / Legacy Workshop 格式。 |
| 字段 | `NeedsUpdate` | 已安装内容存在可用更新。 |
| 字段 | `None` | 条目未订阅、未安装且无进行中的下载。 |
| 字段 | `Subscribed` | 当前用户已订阅该工坊条目。 |

### `SteamUgcOperationResult` {#type-gframework-networking-steam-ugc-steamugcoperationresult}

`public readonly struct SteamUgcOperationResult`

封装单个 Steam Workshop / UGC 订阅、退订或下载操作的结构化结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamUgcOperationResult(bool Success, ulong PublishedFileId, SteamUgcFailureKind FailureKind, string? ErrorMessage)` | 封装单个 Steam Workshop / UGC 订阅、退订或下载操作的结构化结果。 |
| 属性 | `bool Success { get; init; }` | 操作成功完成时为 `true`；否则为 `false`。 |
| 属性 | `SteamUgcFailureKind FailureKind { get; init; }` | 失败时的结构化分类；成功时为 `SteamUgcFailureKind.None`。 |
| 属性 | `string? ErrorMessage { get; init; }` | 可选诊断错误信息；成功时为 `null`。 |
| 属性 | `ulong PublishedFileId { get; init; }` | 目标 64 位工坊条目唯一标识。 |
| 方法 | `SteamUgcOperationResult Failed(ulong publishedFileId, SteamUgcFailureKind failureKind, string? errorMessage)` | 创建表示失败的工坊操作结果。 返回：失败结果值对象。 |
| 方法 | `SteamUgcOperationResult Succeeded(ulong publishedFileId)` | 创建表示成功的工坊操作结果。 返回：成功结果值对象。 |

### `SteamUgcQueryResult` {#type-gframework-networking-steam-ugc-steamugcqueryresult}

`public sealed class SteamUgcQueryResult`

封装一次 Steam Workshop / UGC 条目详情查询的不可变结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamUgcQueryResult(bool Success, IReadOnlyList<SteamUgcItemDetails> Items, SteamUgcFailureKind FailureKind, string? ErrorMessage)` | 封装一次 Steam Workshop / UGC 条目详情查询的不可变结果。 |
| 属性 | `bool Success { get; init; }` | 查询成功完成时为 `true`；否则为 `false`。 |
| 属性 | `IReadOnlyList<SteamUgcItemDetails> Items { get; init; }` | 查询返回的不可变条目详情集合；失败时为空列表。 |
| 属性 | `SteamUgcFailureKind FailureKind { get; init; }` | 失败时的结构化分类；成功时为 `SteamUgcFailureKind.None`。 |
| 属性 | `string? ErrorMessage { get; init; }` | 可选诊断错误信息；成功时为 `null`。 |

### `SteamworksUgcClient` {#type-gframework-networking-steam-ugc-steamworksugcclient}

`public sealed class SteamworksUgcClient`

生产环境 Steamworks Workshop / UGC 客户端实现（基于 `Steamworks.SteamUGC` 与 `CallResult<T>`）， 通过 `SteamMainThreadDispatcher` 保证原生 Steamworks 调用的主线程亲和性，并在未初始化、无 Steam 运行时、 参数非法或超时时安全返回结构化失败或空结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamworksUgcClient(Func<bool> availabilityProbe, TimeSpan? operationTimeout, Action<string>? log)` | 创建生产环境 Steamworks UGC 客户端实例。 |
| 属性 | `bool IsAvailable { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetItemInstallInfo(ulong publishedFileId, out SteamUgcItemInstallInfo installInfo)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<string> ListContentFiles(ulong publishedFileId, string? relativeSubdirectory)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyList<ulong> GetSubscribedItemIds(bool includeLocallyDisabled)` | 继承自基类或接口文档。 |
| 方法 | `SteamUgcContentReadResult ReadContentFile(ulong publishedFileId, string relativePath)` | 继承自基类或接口文档。 |
| 方法 | `SteamUgcItemState GetItemState(ulong publishedFileId)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamUgcOperationResult> DownloadItemAsync(ulong publishedFileId, bool highPriority, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamUgcOperationResult> SubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamUgcOperationResult> UnsubscribeItemAsync(ulong publishedFileId, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SteamUgcQueryResult> QueryItemsAsync(IReadOnlyList<ulong> publishedFileIds, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
