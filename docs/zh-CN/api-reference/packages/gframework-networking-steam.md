---
title: "GFramework.Networking.Steam API 参考"
description: "GeWuYou.GFramework.Networking.Steam 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Networking.Steam"
doc_type: "reference"
generated: true
---

# GFramework.Networking.Steam API 参考 {#overview}

Engine-independent Steamworks peer transport, lobby platform, native library resolver, and local loopback test runtime for GFramework.Networking.

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Networking.Steam` |
| 程序集 | `GFramework.Networking.Steam` |
| 目标框架 | `net8.0;net9.0;net10.0` |
| 命名空间数 | 5 |
| 已记录类型数 | 49 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Networking.Steam.Lobby`](#ns-gframework-networking-steam-lobby) | 23 |
| [`GFramework.Networking.Steam.Loopback`](#ns-gframework-networking-steam-loopback) | 5 |
| [`GFramework.Networking.Steam.Native`](#ns-gframework-networking-steam-native) | 1 |
| [`GFramework.Networking.Steam.Storage`](#ns-gframework-networking-steam-storage) | 7 |
| [`GFramework.Networking.Steam.Transport`](#ns-gframework-networking-steam-transport) | 13 |

## `GFramework.Networking.Steam.Lobby` {#ns-gframework-networking-steam-lobby}

### `ISteamPlatform` {#type-gframework-networking-steam-lobby-isteamplatform}

引擎无关的 Steam 联机平台服务契约：统一管理 Steamworks 生命周期、回调泵取、大厅创建/加入/公开检索、 Overlay 好友邀请、Rich Presence、成就同步与对等传输构造。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ActiveLobbyId` | 获取当前加入的 64 位 Steam 大厅标识，未入房时为 0。 |
| 属性 | `DiagnosticsMode` | 获取简短诊断模式标识（`native`、`mock` 或 `disabled`）。 |
| 属性 | `InitFailureDetail` | 获取最近一次初始化失败的底层详情文本（无错误或无详情时为空字符串）。 |
| 属性 | `InitFailureKind` | 获取最近一次初始化失败的结构化分类。 |
| 属性 | `IsAvailable` | 获取 Steam 平台运行时是否已初始化并可用于大厅与对等通信。 |
| 属性 | `IsMockMode` | 获取当前是否运行在显式激活的本地回环模拟模式。 |
| 属性 | `LocalPersonaName` | 获取本地玩家的 Steam 昵称，不可用时为空字符串。 |
| 属性 | `LocalSteamId` | 获取本地玩家的 64 位 SteamID，不可用时为 0。 |
| 属性 | `RemoteStorage` | 获取当前平台关联的 Steam Cloud（Remote Storage）底层存储访问入口。 |
| 属性 | `StatusNotice` | 获取描述当前可用性或离线降级原因的结构化本地化提示。 |
| 方法 | `ClearAchievement(string achievementId, bool storeStats)` | 清除指定 Steam 成就的解锁状态（常用于开发测试或存档重置），并可选立即提交持久化。 返回：清除成功返回 `true`；平台不可用或名称为空返回 `false`。 |
| 方法 | `ClearRichPresenceKeys(IEnumerable<string> keys)` | 非破坏性地批量移除指定 Rich Presence 键，不影响未列出的其他键。 |
| 方法 | `CreateClientTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, ulong hostSteamId, SteamPeerTransportOptions options)` | 创建连向 `hostSteamId` 的客机侧对等传输实例。 返回：已发起拨号的客机侧 `SteamPeerTransport<T>`。 |
| 方法 | `CreateHostTransport<TEnvelope>(IPacketCodec<TEnvelope> codec, ulong lobbyId, int maxClients, SteamPeerTransportOptions options)` | 创建绑定到 `lobbyId` 的房主侧对等传输实例。 返回：已启动监听的房主侧 `SteamPeerTransport<T>`。 |
| 方法 | `CreateLobbyAsync(int maxMembers, SteamLobbyVisibility visibility, IReadOnlyDictionary<string, string> metadata, CancellationToken cancellationToken)` | 按指定人数上限、可见性与初始键值元数据异步创建 Steam 大厅。 返回：包含创建结果与大厅快照的异步任务。 |
| 方法 | `EnsureRelayNetworkAccess()` | 触发或确保 Steam Datagram Relay（SDR）中继网络访问已开始初始化。 |
| 方法 | `GetAchievement(string achievementId, ref bool achieved)` | 读取指定 Steam 成就的解锁状态。 返回：查询成功返回 `true`；平台不可用或查询失败返回 `false`。 |
| 方法 | `GetCurrentGameLanguage()` | 获取 Steam 客户端为当前应用配置的语言标识（不可用或未就绪时返回 `null`）。 返回：Steam 语言代码（如 `schinese`、`english`）或 `null`。 |
| 方法 | `GetRelayNetworkStatus()` | 查询当前 Steam Datagram Relay（SDR）中继网络就绪状态快照。 返回：包含总体可用性、配置可用性与测速状态的 `SteamRelayNetworkStatus`。 |
| 方法 | `IndicateAchievementProgress(string achievementId, uint currentProgress, uint maxProgress)` | 向 Steam 客户端报告指定成就的当前进度，触发原生进度弹窗提示。 返回：提交成功返回 `true`；平台不可用或参数非法返回 `false`。 |
| 方法 | `Initialize()` | 在宿主主线程初始化底层 Steamworks 或回环模拟运行时。 |
| 方法 | `IsLobbyMember(ulong lobbyId, ulong steamId)` | 查询指定 64 位 SteamID 当前是否为目标大厅成员（平台不可用或无法查询时返回 `null`）。 返回：属于成员返回 `true`，不属于返回 `false`，无法判定返回 `null`。 |
| 方法 | `IsSubscribedApp(uint appId)` | 查询当前 Steam 账号是否拥有或订阅指定 AppID（可用于 DLC 与扩展包权益判定）。 返回：已拥有返回 `true`；平台不可用或未拥有返回 `false`。 |
| 方法 | `JoinLobbyAsync(ulong lobbyId, CancellationToken cancellationToken)` | 按 64 位大厅 ID 异步加入已有 Steam 大厅并读取其元数据快照。 返回：包含加入结果与大厅快照的异步任务。 |
| 方法 | `LeaveLobby(ulong lobbyId)` | 离开指定大厅并清理 Rich Presence 中的 `connect` 字段。 |
| 方法 | `OpenInviteOverlay(ulong lobbyId)` | 打开 Steam Overlay 好友邀请面板（在本地模拟模式下发送广播邀请）。 返回：请求已成功发起返回 `true`。 |
| 方法 | `OpenStoreOverlay(uint appId)` | 打开 Steam Overlay 指向指定 AppID 的商店页面。 返回：请求已发起返回 `true`；平台不可用或 AppID 无效返回 `false`。 |
| 方法 | `RequestPublicLobbiesAsync(SteamLobbyQueryOptions query, CancellationToken cancellationToken)` | 按给定过滤条件异步检索公开 Steam 大厅列表。 返回：包含匹配大厅快照集合的异步任务。 |
| 方法 | `RunCallbacks()` | 在宿主主线程周期性泵取 Steam 回调或本地模拟邀请事件。 |
| 方法 | `SendLobbyChatMessageAsync(ulong lobbyId, string message, CancellationToken cancellationToken)` | 向指定活跃 Steam 大厅广播一条 UTF-8 聊天消息。 返回：发送成功返回 `true`；平台不可用、参数无效或超长返回 `false`。 |
| 方法 | `SetLobbyJoinable(ulong lobbyId, bool joinable)` | 控制是否允许新玩家加入指定大厅。 |
| 方法 | `SetLobbyMemberLimit(ulong lobbyId, int maxMembers)` | 动态调整指定大厅的最大成员人数上限。 |
| 方法 | `SetLobbyVisibility(ulong lobbyId, SteamLobbyVisibility visibility)` | 动态切换指定大厅的可见性（仅好友或公开）。 |
| 方法 | `SetRichPresenceDisplay(string displayToken, IReadOnlyDictionary<string, string> tokens)` | 非破坏性地更新 `steam_display` 本地化展示令牌及可选替换键值，保留 `connect`、`status` 与其他外部键。 |
| 方法 | `SetRichPresenceKey(string key, string value)` | 非破坏性地写入或移除单个 Rich Presence 键值对；将 `value` 设为 `null` 或空字符串时仅移除该键而不影响其他键。 返回：操作已受理返回 `true`；平台不可用或键为空返回 `false`。 |
| 方法 | `SetRichPresenceStatus(string statusKey, string detail)` | 发布玩家当前 Rich Presence 状态，不覆盖活跃大厅的 `connect` 字段。 |
| 方法 | `SetStat(string statName, float value, bool storeStats)` | 更新指定浮点型 Steam 用户统计项，并可选择立即提交至 Steam 后端。 返回：设置成功返回 `true`；平台不可用、名称为空或值非有限返回 `false`。 |
| 方法 | `SetStat(string statName, int value, bool storeStats)` | 更新指定整数型 Steam 用户统计项，并可选择立即提交至 Steam 后端。 返回：设置成功返回 `true`；平台不可用或名称为空返回 `false`。 |
| 方法 | `Shutdown()` | 退出当前大厅并安全关闭底层运行时。 |
| 方法 | `SyncUnlockedAchievements(IReadOnlyCollection<string> achievementIds)` | 在平台可用时批量同步本地已解锁的 Steam 成就标识集合。 |
| 方法 | `TryGetStat(string statName, ref float value)` | 尝试读取指定浮点型 Steam 用户统计项。 返回：读取成功返回 `true`；平台不可用、名称为空或统计项不存在返回 `false`。 |
| 方法 | `TryGetStat(string statName, ref int value)` | 尝试读取指定整数型 Steam 用户统计项。 返回：读取成功返回 `true`；平台不可用、名称为空或统计项不存在返回 `false`。 |
| 方法 | `UnlockAchievement(string achievementId)` | 在平台可用时解锁并持久化单项 Steam 成就。 |
| 方法 | `UpdateLobbyMetadata(ulong lobbyId, IReadOnlyDictionary<string, string> metadata)` | 将键值元数据字典写入指定活跃大厅。 |
| 事件 | `LobbyChatMessageReceived` | 当活跃大厅收到聊天消息时在轮询线程触发。 |
| 事件 | `LobbyJoinRequested` | 当玩家接受好友邀请或从好友列表发起加入大厅请求时在轮询线程触发。 |
| 事件 | `LobbyMemberStateChanged` | 当活跃大厅中有成员加入、离开、断线或被移出时在轮询线程触发。 |
| 事件 | `OverlayActivated` | 当 Steam Overlay 打开或关闭时触发。 |

### `NullSteamPlatform` {#type-gframework-networking-steam-lobby-nullsteamplatform}

禁用或非 Steam 自动化测试模式下使用的空操作 `ISteamPlatform` 实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `NullSteamPlatform(SteamPlatformOptions options)` | 创建空操作 Steam 平台实例。 |
| 属性 | `ActiveLobbyId` | 继承自基类或接口文档。 |
| 属性 | `DiagnosticsMode` | 继承自基类或接口文档。 |
| 属性 | `InitFailureDetail` | 继承自基类或接口文档。 |
| 属性 | `InitFailureKind` | 继承自基类或接口文档。 |
| 属性 | `IsAvailable` | 继承自基类或接口文档。 |
| 属性 | `IsMockMode` | 继承自基类或接口文档。 |
| 属性 | `LocalPersonaName` | 继承自基类或接口文档。 |
| 属性 | `LocalSteamId` | 继承自基类或接口文档。 |
| 属性 | `RemoteStorage` | 继承自基类或接口文档。 |
| 属性 | `StatusNotice` | 继承自基类或接口文档。 |
| 方法 | `ClearAchievement(string, bool)` | 继承自基类或接口文档。 |
| 方法 | `ClearRichPresenceKeys(IEnumerable<string>)` | 继承自基类或接口文档。 |
| 方法 | `CreateClientTransport<T>(IPacketCodec<TMethod>, ulong, ulong, SteamPeerTransportOptions)` | 继承自基类或接口文档。 |
| 方法 | `CreateHostTransport<T>(IPacketCodec<TMethod>, ulong, int, SteamPeerTransportOptions)` | 继承自基类或接口文档。 |
| 方法 | `CreateLobbyAsync(int, SteamLobbyVisibility, IReadOnlyDictionary<string, string>, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Dispose()` | 继承自基类或接口文档。 |
| 方法 | `EnsureRelayNetworkAccess()` | 继承自基类或接口文档。 |
| 方法 | `GetAchievement(string, ref bool)` | 继承自基类或接口文档。 |
| 方法 | `GetCurrentGameLanguage()` | 继承自基类或接口文档。 |
| 方法 | `GetRelayNetworkStatus()` | 继承自基类或接口文档。 |
| 方法 | `IndicateAchievementProgress(string, uint, uint)` | 继承自基类或接口文档。 |
| 方法 | `Initialize()` | 继承自基类或接口文档。 |
| 方法 | `IsLobbyMember(ulong, ulong)` | 继承自基类或接口文档。 |
| 方法 | `IsSubscribedApp(uint)` | 继承自基类或接口文档。 |
| 方法 | `JoinLobbyAsync(ulong, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `LeaveLobby(ulong)` | 继承自基类或接口文档。 |
| 方法 | `OpenInviteOverlay(ulong)` | 继承自基类或接口文档。 |
| 方法 | `OpenStoreOverlay(uint)` | 继承自基类或接口文档。 |
| 方法 | `RequestPublicLobbiesAsync(SteamLobbyQueryOptions, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `RunCallbacks()` | 继承自基类或接口文档。 |
| 方法 | `SendLobbyChatMessageAsync(ulong, string, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `SetLobbyJoinable(ulong, bool)` | 继承自基类或接口文档。 |
| 方法 | `SetLobbyMemberLimit(ulong, int)` | 继承自基类或接口文档。 |
| 方法 | `SetLobbyVisibility(ulong, SteamLobbyVisibility)` | 继承自基类或接口文档。 |
| 方法 | `SetRichPresenceDisplay(string, IReadOnlyDictionary<string, string>)` | 继承自基类或接口文档。 |
| 方法 | `SetRichPresenceKey(string, string)` | 继承自基类或接口文档。 |
| 方法 | `SetRichPresenceStatus(string, string)` | 继承自基类或接口文档。 |
| 方法 | `SetStat(string, float, bool)` | 继承自基类或接口文档。 |
| 方法 | `SetStat(string, int, bool)` | 继承自基类或接口文档。 |
| 方法 | `Shutdown()` | 继承自基类或接口文档。 |
| 方法 | `SyncUnlockedAchievements(IReadOnlyCollection<string>)` | 继承自基类或接口文档。 |
| 方法 | `TryGetStat(string, ref float)` | 继承自基类或接口文档。 |
| 方法 | `TryGetStat(string, ref int)` | 继承自基类或接口文档。 |
| 方法 | `UnlockAchievement(string)` | 继承自基类或接口文档。 |
| 方法 | `UpdateLobbyMetadata(ulong, IReadOnlyDictionary<string, string>)` | 继承自基类或接口文档。 |
| 事件 | `LobbyChatMessageReceived` | 继承自基类或接口文档。 |
| 事件 | `LobbyJoinRequested` | 继承自基类或接口文档。 |
| 事件 | `LobbyMemberStateChanged` | 继承自基类或接口文档。 |
| 事件 | `OverlayActivated` | 继承自基类或接口文档。 |

### `SteamEndpointAddress` {#type-gframework-networking-steam-lobby-steamendpointaddress}

提供 Steam 房主规范地址、64 位房间码以及 Rich Presence / 命令行 `+connect_lobby` 参数的纯解析与格式化工具。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `FormatHostAddress(ulong hostSteamId)` | 将房主 64 位 SteamID 格式化为规范端点地址 `steam:<steamId64>`。 返回：格式化后的规范端点地址。 |
| 方法 | `TryParseConnectLobbyArgs(IReadOnlyList<string> args, ref ulong lobbyId)` | 从命令行参数序列中解析 `+connect_lobby <id>` 或 `+connect_lobby=<id>` 携带的 64 位大厅 ID。 返回：找到合法大厅 ID 返回 `true`。 |
| 方法 | `TryParseConnectString(string connectString, ref ulong lobbyId)` | 解析 Steam Rich Presence 连接串（如 `+connect_lobby 109775241234567890` 或 `+connect_lobby=...`）中的 64 位大厅 ID。 返回：解析成功返回 `true`。 |
| 方法 | `TryParseHostAddress(string address, ref ulong hostSteamId)` | 解析规范端点地址 `steam:<steamId64>`。 返回：解析成功返回 `true`。 |
| 方法 | `TryParseLobbyId(string rawCode, ref ulong lobbyId)` | 解析玩家输入的 Steam 大厅房间码（支持纯数字以及 `steam:`、`lobby:`、`#` 前缀）。 返回：解析成功返回 `true`。 |
| 字段 | `ConnectLobbyToken` | Steam 命令行与 Rich Presence 加入大厅参数键。 |
| 字段 | `LobbyCodePrefix` | 大厅房间码可选前缀（`lobby:`）。 |
| 字段 | `SteamAddressPrefix` | Steam 房主规范端点地址前缀（`steam:`）。 |

### `SteamInitFailureKind` {#type-gframework-networking-steam-lobby-steaminitfailurekind}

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

解析 Steam 客户端启动参数（如 `+connect_lobby <lobbyId>`）与可选的本地回环模拟参数， 使游戏宿主无需重复手写命令行解析逻辑。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ConnectLobbyId` | 获取 Steam 好友邀请或“加入游戏”传入的 64 位目标大厅 ID；未提供或非法时为 `null`。 |
| 属性 | `MockDirectoryPath` | 获取模拟模式下的可选共享状态目录路径。 |
| 属性 | `MockPersonaName` | 获取模拟模式下的可选本地昵称覆盖。 |
| 属性 | `MockSteamId` | 获取模拟模式下的可选本地 64 位 SteamID 覆盖。 |
| 属性 | `UseLoopbackMock` | 获取是否通过命令行显式启用了本地回环模拟模式。 |
| 方法 | `Parse(IReadOnlyList<string> arguments)` | 从命令行参数列表解析 Steam 启动参数。 返回：解析完成的不可变参数对象。 |

### `SteamLobbyChatMessageEventArgs` {#type-gframework-networking-steam-lobby-steamlobbychatmessageeventargs}

当 Steam 大厅收到聊天消息时触发的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLobbyChatMessageEventArgs(ulong lobbyId, ulong senderSteamId, string message, byte[] rawPayload, int chatMessageId)` | 当 Steam 大厅收到聊天消息时触发的事件参数。 |
| 属性 | `ChatMessageId` | 获取底层大厅聊天消息序号。 |
| 属性 | `LobbyId` | 获取消息所属的 64 位大厅 ID。 |
| 属性 | `Message` | 获取按 UTF-8 解码后的文本消息。 |
| 属性 | `RawPayload` | 获取消息原始字节载荷。 |
| 属性 | `SenderSteamId` | 获取发送者的 64 位 SteamID。 |

### `SteamLobbyDistanceFilter` {#type-gframework-networking-steam-lobby-steamlobbydistancefilter}

公开 Steam 大厅检索时使用的地理距离过滤范围。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Close` | 仅返回同一区域的最近大厅。 |
| 字段 | `Default` | Steam 默认区域范围。 |
| 字段 | `Far` | 较远区域范围。 |
| 字段 | `Worldwide` | 全球范围不限距离。 |

### `SteamLobbyJoinRequestedEventArgs` {#type-gframework-networking-steam-lobby-steamlobbyjoinrequestedeventargs}

表示收到 Steam 好友邀请或好友列表加入大厅请求时的事件数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLobbyJoinRequestedEventArgs(ulong lobbyId)` | 表示收到 Steam 好友邀请或好友列表加入大厅请求时的事件数据。 |
| 属性 | `LobbyId` | 获取目标 64 位 Steam 大厅标识。 |

### `SteamLobbyListResult` {#type-gframework-networking-steam-lobby-steamlobbylistresult}

异步检索公开 Steam 大厅列表的操作结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLobbyListResult(bool Success, IReadOnlyList<SteamLobbySnapshot> Lobbies, LocalizedMessage Error)` | 异步检索公开 Steam 大厅列表的操作结果。 |
| 属性 | `Error` | 失败时返回的结构化本地化错误提示。 |
| 属性 | `Lobbies` | 符合过滤条件的公开大厅快照集合。 |
| 属性 | `Success` | 检索是否成功。 |

### `SteamLobbyMemberStateChange` {#type-gframework-networking-steam-lobby-steamlobbymemberstatechange}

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

当 Steam 大厅成员加入、离开、断线或被移出时触发的事件参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLobbyMemberStateChangedEventArgs(ulong lobbyId, ulong memberSteamId, ulong actingSteamId, SteamLobbyMemberStateChange stateChange)` | 当 Steam 大厅成员加入、离开、断线或被移出时触发的事件参数。 |
| 属性 | `ActingSteamId` | 获取触发该变更的操作者 64 位 SteamID。 |
| 属性 | `LobbyId` | 获取发生变更的 64 位大厅 ID。 |
| 属性 | `MemberSteamId` | 获取状态发生变化的成员 64 位 SteamID。 |
| 属性 | `StateChange` | 获取成员状态变更标志。 |

### `SteamLobbyOperationResult` {#type-gframework-networking-steam-lobby-steamlobbyoperationresult}

异步创建或加入 Steam 大厅的操作结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLobbyOperationResult(bool Success, SteamLobbySnapshot Lobby, LocalizedMessage Error)` | 异步创建或加入 Steam 大厅的操作结果。 |
| 属性 | `Error` | 失败时返回的结构化本地化错误提示。 |
| 属性 | `Lobby` | 成功时返回的大厅快照。 |
| 属性 | `Success` | 操作是否成功。 |

### `SteamLobbyQueryOptions` {#type-gframework-networking-steam-lobby-steamlobbyqueryoptions}

公开 Steam 大厅列表检索过滤条件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `DistanceFilter` | 获取或初始化大厅检索地理距离过滤范围（默认 `SteamLobbyDistanceFilter.Worldwide`）。 |
| 属性 | `ExcludeActiveLobby` | 获取或初始化是否排除当前本地玩家已经加入的大厅（默认 `true`）。 |
| 属性 | `ExcludeSelfHosted` | 获取或初始化是否排除当前本地玩家自己担任房主的大厅（默认 `true`）。 |
| 属性 | `MaxResults` | 获取或初始化单次检索最多返回的大厅数量（必须为正数，默认 25）。 |
| 属性 | `MetadataKeys` | 获取或初始化需要显式读取的大厅元数据键集合；留空时自动枚举大厅内的全部键值对。 |
| 属性 | `MinimumAvailableSlots` | 获取或初始化最少剩余空位数量（默认 1，0 表示不按空位过滤）。 |
| 属性 | `StringFilters` | 获取或初始化精确字符串键值过滤条件（例如游戏标识键与协议版本键，建议在共享测试 AppID 下必填）。 |
| 方法 | `Validate(SteamLobbyQueryOptions options)` | 校验公开大厅检索条件边界。 |

### `SteamLobbySnapshot` {#type-gframework-networking-steam-lobby-steamlobbysnapshot}

由 Steam 平台返回的通用大厅快照，不耦合任何具体游戏的房间元数据模式。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamLobbySnapshot(ulong LobbyId, ulong OwnerSteamId, int MemberCount, int MaxMembers, IReadOnlyDictionary<string, string> Metadata)` | 由 Steam 平台返回的通用大厅快照，不耦合任何具体游戏的房间元数据模式。 |
| 属性 | `LobbyId` | 64 位 Steam 大厅标识。 |
| 属性 | `MaxMembers` | 当前大厅允许的最大成员数量。 |
| 属性 | `MemberCount` | 当前大厅成员数量。 |
| 属性 | `Metadata` | 大厅键值元数据只读字典。 |
| 属性 | `OwnerSteamId` | 当前大厅拥有者（权威房主）的 64 位 SteamID。 |

### `SteamLobbyVisibility` {#type-gframework-networking-steam-lobby-steamlobbyvisibility}

Steam 联机大厅的可见性策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `FriendsOnly` | 仅限好友加入（或通过好友邀请 / 64 位大厅码直连）。 |
| 字段 | `Private` | 私有大厅（仅限受邀玩家通过好友邀请或大厅码加入，不对公开列表及好友浏览暴露）。 |
| 字段 | `Public` | 公开大厅（可被 Steam 大厅列表检索并返回）。 |

### `SteamMainThreadDispatcher` {#type-gframework-networking-steam-lobby-steammainthreaddispatcher}

维护 Steamworks 原生调用的主线程亲和性调度器：在已绑定的 Steam 主线程上直接执行清理逻辑， 在后台线程池线程恢复时将原生清理动作入队，等待主线程 `SteamworksPlatform.RunCallbacks()` 或 `SteamworksPlatform.Shutdown()` 泵取执行。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsOnOwnerThread` | 获取当前调用线程是否为已绑定的 Steam 主线程（尚未绑定线程时视为当前线程可直接执行）。 |
| 属性 | `PendingActionCount` | 获取当前等待主线程排空的待执行原生动作数量。 |
| 方法 | `BindCurrentThread()` | 将当前托管线程绑定为 Steamworks 原生 API 所属主线程。 |
| 方法 | `Drain(Action<Exception> onError)` | 在主线程按先进先出顺序排空并执行全部已入队的延迟动作。 |
| 方法 | `InvokeOrEnqueue(Action action)` | 若当前位于 Steam 主线程则立即同步执行 `action`，否则入队等待主线程排空。 |
| 方法 | `Reset()` | 清空队列并解除主线程绑定，通常在 `SteamworksPlatform.Shutdown()` 结束阶段调用。 |

### `SteamOverlayActivatedEventArgs` {#type-gframework-networking-steam-lobby-steamoverlayactivatedeventargs}

表示 Steam Overlay 打开或关闭状态变更时的事件数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamOverlayActivatedEventArgs(bool isActive)` | 表示 Steam Overlay 打开或关闭状态变更时的事件数据。 |
| 属性 | `IsActive` | 获取当前 Steam Overlay 是否处于激活显示状态。 |

### `SteamPlatformLobbyExtensions` {#type-gframework-networking-steam-lobby-steamplatformlobbyextensions}

为 `ISteamPlatform` 提供高层两阶段公开大厅就绪发布辅助方法， 防止公开房间在尚未写齐协议版本与房间元数据前就被外部大厅列表检索并误连。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CreateAndPublishPublicLobbyAsync(ISteamPlatform platform, int maxMembers, IReadOnlyDictionary<string, string> metadata, CancellationToken cancellationToken)` | 按两阶段流程创建并发布公开大厅：先以非公开状态创建并临时关闭可加入标记， 写入完整初始元数据后再切换为 `SteamLobbyVisibility.Public` 并开放加入。 返回：包含创建结果与最新大厅快照的异步任务。 |

### `SteamPlatformOptions` {#type-gframework-networking-steam-lobby-steamplatformoptions}

配置 `SteamworksPlatform` 与 `LoopbackSteamPlatform` 的超时、人数上限、 日志输出回调、默认传输选项及可覆盖的本地化消息键。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `AdditionalNativeSearchRoots` | 获取或初始化传递给 `SteamworksNativeResolver` 的额外原生库搜索根目录。 |
| 属性 | `LobbyCreateFailedKey` | 获取或初始化创建大厅失败的本地化消息键。 |
| 属性 | `LobbyFullKey` | 获取或初始化大厅已满的本地化消息键。 |
| 属性 | `LobbyInvalidKey` | 获取或初始化大厅标识或元数据无效的本地化消息键。 |
| 属性 | `LobbyJoinFailedKey` | 获取或初始化加入大厅失败的本地化消息键。 |
| 属性 | `LobbyListFailedKey` | 获取或初始化检索公开大厅列表失败的本地化消息键。 |
| 属性 | `LobbyMetadataKeys` | 获取或初始化加入大厅时额外显式读取的元数据键集合；留空时自动枚举大厅内的全部键值对。 |
| 属性 | `LobbyOperationTimeout` | 获取或初始化异步创建/加入/检索大厅的超时时间（必须为正数，默认 10 秒）。 |
| 属性 | `LobbyTimeoutKey` | 获取或初始化大厅异步操作超时的本地化消息键。 |
| 属性 | `Log` | 获取或初始化诊断日志输出委托（例如宿主引擎打印函数）；为 `null` 时静默。 |
| 属性 | `MaxLobbyMembers` | 获取或初始化平台允许设置的最大大厅成员上限（至少为 2，默认 32）。 |
| 属性 | `MockReadyNoticeKey` | 获取或初始化本地回环模拟运行时就绪时的本地化消息键（接收 1 个参数：模拟昵称）。 |
| 属性 | `ReadyNoticeKey` | 获取或初始化 Steam 生产运行时就绪时的本地化消息键（接收 1 个参数：本地昵称）。 |
| 属性 | `RequireSteamRestart` | 获取或初始化是否在初始化前检查 `SteamAPI.RestartAppIfNecessary`（默认 `false`）。 |
| 属性 | `RestartAppId` | 获取或初始化配合 `SteamPlatformOptions.RequireSteamRestart` 使用的 Steam AppID（0 表示不触发重启检查）。 |
| 属性 | `TransportOptions` | 获取或初始化创建对等传输时使用的默认 `SteamPeerTransportOptions`。 |
| 属性 | `UnavailableNoticeKey` | 获取或初始化 Steam 不可用或未启动客户端时的本地化消息键。 |
| 属性 | `VersionMismatchGenericNoticeKey` | 获取或初始化无详细原因的 Steam 客户端版本过旧本地化消息键。 |
| 属性 | `VersionMismatchNoticeKey` | 获取或初始化带详细原因的 Steam 客户端版本过旧本地化消息键（接收 1 个参数：错误详情）。 |
| 方法 | `ResolveInitFailureNotice(SteamInitFailureKind failureKind, string errorDetail)` | 根据初始化失败分类与原生详情构造结构化本地化状态提示。 返回：供界面展示的 `LocalizedMessage`。 |
| 方法 | `Validate(SteamPlatformOptions options)` | 校验平台配置项边界。 |

### `SteamRichPresenceHelper` {#type-gframework-networking-steam-lobby-steamrichpresencehelper}

非破坏性 Steam `steam_display` Rich Presence 管理助手： 在更新本地化展示令牌与替换参数时仅清理自身先前写入的过期键，绝不覆盖或清空大厅 `connect`、`status` 或其他外部键。

> 使用目标 Steam 平台实例初始化非破坏性 Rich Presence 助手。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamRichPresenceHelper(ISteamPlatform platform)` | 非破坏性 Steam `steam_display` Rich Presence 管理助手： 在更新本地化展示令牌与替换参数时仅清理自身先前写入的过期键，绝不覆盖或清空大厅 `connect`、`status` 或其他外部键。 |
| 属性 | `CurrentDisplayToken` | 获取当前由本助手设置的 `steam_display` 令牌；已清空时为 `null`。 |
| 属性 | `ManagedTokenKeys` | 获取当前由本助手托管的附加替换令牌键集合。 |
| 方法 | `ClearDisplay()` | 仅清理 `steam_display` 与本助手写入的全部托管令牌键，保留 `connect`、`status` 及外部键不受影响。 |
| 方法 | `SetDisplay(string displayToken, IReadOnlyDictionary<string, string> tokens)` | 非破坏性地更新 `steam_display` 与对应替换令牌字典： 先清理不再存在于新集合中的历史托管令牌，再写入新令牌与 `steam_display`，同时保留 `connect` 及其他外部键。 |
| 方法 | `SetToken(string key, string value)` | 非破坏性地新增、更新或删除单个托管替换令牌键。 |
| 字段 | `ConnectKey` | 由大厅会话管理的保留连接键名，本助手永不覆写或清空该键。 |
| 字段 | `DisplayKey` | Steam 本地化 Rich Presence 展示令牌键名。 |

### `SteamworksPlatform` {#type-gframework-networking-steam-lobby-steamworksplatform}

生产环境 Steamworks 联机平台服务（基于 `Steamworks.NET.AnyCPU` / SDK v1.62）： 负责 SteamAPI 生命周期、回调泵取、Rich Presence、成就同步与 Valve SDR 对等传输构造。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamworksPlatform(SteamPlatformOptions options)` | 使用可选配置创建生产 Steamworks 平台实例。 |
| 构造函数 | `SteamworksPlatform(SteamPlatformOptions options, Action shutdownSteamApi)` | 使用可替换的原生关闭委托创建平台实例，供纯内存单元测试验证关闭顺序与后端失效语义。 |
| 属性 | `ActiveBackendCount` | 获取当前仍在追踪中的活跃原生套接字后端数量（供单元测试验证关闭清理契约）。 |
| 属性 | `ActiveLobbyId` | 继承自基类或接口文档。 |
| 属性 | `DiagnosticsMode` | 继承自基类或接口文档。 |
| 属性 | `InitFailureDetail` | 继承自基类或接口文档。 |
| 属性 | `InitFailureKind` | 继承自基类或接口文档。 |
| 属性 | `IsAvailable` | 继承自基类或接口文档。 |
| 属性 | `IsMockMode` | 继承自基类或接口文档。 |
| 属性 | `LocalPersonaName` | 继承自基类或接口文档。 |
| 属性 | `LocalSteamId` | 继承自基类或接口文档。 |
| 属性 | `PendingMainThreadActionCount` | 获取当前等待主线程排空的原生清理动作数量（供单元测试验证线程亲和性调度）。 |
| 属性 | `RemoteStorage` | 继承自基类或接口文档。 |
| 属性 | `StatusNotice` | 继承自基类或接口文档。 |
| 方法 | `AreLobbyMetadataEntriesValid(IReadOnlyDictionary<string, string> metadata)` | 校验大厅元数据键值是否满足 SteamMatchmaking 的 UTF-8 字节长度上限。 返回：全部非空键值均在限制范围内时返回 `true`。 |
| 方法 | `ClearAchievement(string, bool)` | 继承自基类或接口文档。 |
| 方法 | `ClearRichPresenceKeys(IEnumerable<string>)` | 继承自基类或接口文档。 |
| 方法 | `CreateClientTransport<T>(IPacketCodec<TMethod>, ulong, ulong, SteamPeerTransportOptions)` | 继承自基类或接口文档。 |
| 方法 | `CreateHostTransport<T>(IPacketCodec<TMethod>, ulong, int, SteamPeerTransportOptions)` | 继承自基类或接口文档。 |
| 方法 | `CreateLobbyAsync(int, SteamLobbyVisibility, IReadOnlyDictionary<string, string>, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Dispose()` | 继承自基类或接口文档。 |
| 方法 | `DrainMainThreadActions()` | 在单元测试中手动排空主线程调度队列，模拟 `SteamworksPlatform.RunCallbacks()` 泵取阶段。 |
| 方法 | `EnsureRelayNetworkAccess()` | 继承自基类或接口文档。 |
| 方法 | `GetAchievement(string, ref bool)` | 继承自基类或接口文档。 |
| 方法 | `GetCurrentGameLanguage()` | 继承自基类或接口文档。 |
| 方法 | `GetRelayNetworkStatus()` | 继承自基类或接口文档。 |
| 方法 | `IndicateAchievementProgress(string, uint, uint)` | 继承自基类或接口文档。 |
| 方法 | `Initialize()` | 继承自基类或接口文档。 |
| 方法 | `IsLobbyMember(ulong, ulong)` | 继承自基类或接口文档。 |
| 方法 | `IsSubscribedApp(uint)` | 继承自基类或接口文档。 |
| 方法 | `JoinLobbyAsync(ulong, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `LeaveLobby(ulong)` | 继承自基类或接口文档。 |
| 方法 | `MapMemberStateChange(uint rawFlags)` | 将 Steamworks 成员状态变更位掩码转换为框架枚举。 返回：映射后的 `SteamLobbyMemberStateChange`。 |
| 方法 | `MapRelayAvailability(ESteamNetworkingAvailability availability)` | 将 Steamworks SDR 可用性枚举转换为框架枚举。 返回：映射后的 `SteamRelayNetworkAvailability`。 |
| 方法 | `MarkInitializedForTesting(SteamworksSocketsBackend activeBackend)` | 在无需原生 Steam 客户端的单元测试中将平台标记为已初始化并绑定当前线程为主线程。 |
| 方法 | `OpenInviteOverlay(ulong)` | 继承自基类或接口文档。 |
| 方法 | `OpenStoreOverlay(uint)` | 继承自基类或接口文档。 |
| 方法 | `ReleaseCallResult(IDisposable callResult)` | 以主线程亲和方式释放已追踪的异步调用句柄：若在后台线程调用则转入主线程队列， 避免在线程池上触发原生 Steamworks 析构。 |
| 方法 | `RequestPublicLobbiesAsync(SteamLobbyQueryOptions, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `RunCallbacks()` | 继承自基类或接口文档。 |
| 方法 | `SendLobbyChatMessageAsync(ulong, string, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `SetLobbyJoinable(ulong, bool)` | 继承自基类或接口文档。 |
| 方法 | `SetLobbyMemberLimit(ulong, int)` | 继承自基类或接口文档。 |
| 方法 | `SetLobbyVisibility(ulong, SteamLobbyVisibility)` | 继承自基类或接口文档。 |
| 方法 | `SetRichPresenceDisplay(string, IReadOnlyDictionary<string, string>)` | 继承自基类或接口文档。 |
| 方法 | `SetRichPresenceKey(string, string)` | 继承自基类或接口文档。 |
| 方法 | `SetRichPresenceStatus(string, string)` | 继承自基类或接口文档。 |
| 方法 | `SetStat(string, float, bool)` | 继承自基类或接口文档。 |
| 方法 | `SetStat(string, int, bool)` | 继承自基类或接口文档。 |
| 方法 | `Shutdown()` | 继承自基类或接口文档。 |
| 方法 | `SyncUnlockedAchievements(IReadOnlyCollection<string>)` | 继承自基类或接口文档。 |
| 方法 | `TrackCallResult(IDisposable callResult)` | 在单元测试中追踪一个待释放的异步调用句柄。 |
| 方法 | `TryGetStat(string, ref float)` | 继承自基类或接口文档。 |
| 方法 | `TryGetStat(string, ref int)` | 继承自基类或接口文档。 |
| 方法 | `UnlockAchievement(string)` | 继承自基类或接口文档。 |
| 方法 | `UpdateLobbyMetadata(ulong, IReadOnlyDictionary<string, string>)` | 继承自基类或接口文档。 |
| 事件 | `LobbyChatMessageReceived` | 继承自基类或接口文档。 |
| 事件 | `LobbyJoinRequested` | 继承自基类或接口文档。 |
| 事件 | `LobbyMemberStateChanged` | 继承自基类或接口文档。 |
| 事件 | `OverlayActivated` | 继承自基类或接口文档。 |

### `SteamworksPlatform.LobbyOperationToken` {#type-gframework-networking-steam-lobby-steamworksplatform-lobbyoperationtoken}

代表单次异步大厅创建或加入操作的所有权令牌，与 `LobbyOwnershipCoordinator` 配合避免并发重试误退新会话。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Canceled` | 该操作是否已被调用方取消或超时。 |
| 字段 | `CommittedGeneration` | 该操作提交时获得的单调会话代次。 |
| 字段 | `CommittedLobbyId` | 该操作已提交的大厅标识；未提交或已释放时为 0。 |

### `SteamworksPlatform.LobbyOwnershipCoordinator` {#type-gframework-networking-steam-lobby-steamworksplatform-lobbyownershipcoordinator}

平台级活跃大厅所有权协调器：通过单调会话代次协调异步提交、超时取消与显式退房， 既防止晚到回调遗留幽灵大厅，也避免旧超时清理误退并发建立的新大厅会话。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ActiveLobbyId` | 获取当前活跃大厅标识。 |
| 方法 | `BeginOperation()` | 开始一次新的异步大厅操作并分配独立令牌。 返回：新的操作令牌。 |
| 方法 | `CancelOperation(LobbyOperationToken token, Action onReleased)` | 标记操作已取消；仅当当前活跃大厅仍归属本次操作代次时才释放活跃状态并返回需退出的大厅标识。 返回：仍归属本操作且需退出的大厅标识；若未提交或已被更新会话接管则返回 0。 |
| 方法 | `CancelOperation(LobbyOperationToken token, ref long cancelGeneration, Action onReleased)` | 标记操作已取消并输出取消生效时的会话代次，供延迟至主线程执行的退房清理校验所有权代次。 返回：仍归属本操作且需退出的大厅标识；若未提交或已被更新会话接管则返回 0。 |
| 方法 | `IsAtGeneration(long generation)` | 检查协调器当前是否仍停留在指定会话代次。 返回：当前代次一致返回 `true`。 |
| 方法 | `IsCanceled(LobbyOperationToken token)` | 查询指定操作令牌是否已被取消。 返回：已取消返回 `true`。 |
| 方法 | `ShouldLeaveCanceledLobby(ulong lobbyId, long cancelGeneration)` | 检查延迟执行的主线程退房清理是否仍应离开 `lobbyId`： 若取消后已有更新代次的并发会话重新加入同一大厅，则返回 `false` 以防误退新会话。 返回：可安全离开该大厅返回 `true`；已被更新代次重新接管同一大厅返回 `false`。 |
| 方法 | `TryCommitOperation(LobbyOperationToken token, ulong lobbyId, ref ulong displacedLobbyId, Action onCommitted)` | 在令牌未被取消的前提下原子提交活跃大厅并分配新会话代次。 返回：成功取得提交所有权返回 `true`；若令牌已取消返回 `false`。 |
| 方法 | `TryReleaseActiveLobby(ulong lobbyId, Action onReleased)` | 显式离开大厅时尝试释放匹配的活跃大厅记录并推进会话代次。 返回：匹配并清除当前活跃大厅返回 `true`。 |

## `GFramework.Networking.Steam.Loopback` {#ns-gframework-networking-steam-loopback}

### `LoopbackSteamOptions` {#type-gframework-networking-steam-loopback-loopbacksteamoptions}

配置离线本地回环 `LoopbackSteamPlatform` 的端口、共享协调目录、模拟身份与平台选项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `CloudQuotaBytes` | 获取或初始化回环模拟 Steam Cloud 的总存储配额（字节），默认 100 MiB。 |
| 属性 | `LocalSteamId` | 获取或初始化模拟本地玩家的 64 位 SteamID；留空时使用默认模拟房主 ID。 |
| 属性 | `MockDirectory` | 获取或初始化多进程共享的模拟协调目录路径；留空时自动创建并由平台释放临时目录。 |
| 属性 | `PersonaName` | 获取或初始化模拟本地玩家的展示昵称；留空时按 SteamID 生成确定性昵称。 |
| 属性 | `PlatformOptions` | 获取或初始化底层共享平台选项（超时、人数上限、日志委托与本地化文案键）。 |
| 属性 | `PreferredPort` | 获取或初始化房主优先绑定的本机回环 TCP 端口（0 表示自动分配临时端口）。 |
| 属性 | `SimulatedGameLanguage` | 获取或初始化回环模拟返回的 Steam 客户端语言标识（如 `schinese`、`english`）。 |
| 属性 | `SimulatedRelayAvailability` | 获取或初始化回环模式初始化完成后的模拟 SDR 中继可用性状态，默认 `SteamRelayNetworkAvailability.Current`。 |
| 属性 | `SubscribedAppIds` | 获取或初始化回环模拟已拥有/订阅的 Steam AppID 或 DLC AppID 集合。 |

### `LoopbackSteamPlatform` {#type-gframework-networking-steam-loopback-loopbacksteamplatform}

离线本机回环 `ISteamPlatform` 实现：基于共享目录的原子 JSON 协调文件与 `LoopbackSteamSocketsBackend`，在无真实 Steam 客户端环境下驱动同一套生产级 `SteamPeerTransport<T>`、公开大厅检索、好友邀请、Rich Presence、成就同步与 Overlay 模拟。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LoopbackSteamPlatform(LoopbackSteamOptions options)` | 使用指定选项创建本机回环 Steam 模拟平台实例。 |
| 属性 | `AchievementProgress` | 获取回环模式下通过 `IndicateAchievementProgress` 上报的成就进度记录。 |
| 属性 | `ActiveLobbyId` | 继承自基类或接口文档。 |
| 属性 | `DiagnosticsMode` | 继承自基类或接口文档。 |
| 属性 | `FloatStats` | 获取回环模式下已写入的浮点型 Steam 统计字典，供自动化测试断言。 |
| 属性 | `InitFailureDetail` | 继承自基类或接口文档。 |
| 属性 | `InitFailureKind` | 继承自基类或接口文档。 |
| 属性 | `IntStats` | 获取回环模式下已写入的整数型 Steam 统计字典，供自动化测试断言。 |
| 属性 | `IsAvailable` | 继承自基类或接口文档。 |
| 属性 | `IsMockMode` | 继承自基类或接口文档。 |
| 属性 | `LocalPersonaName` | 继承自基类或接口文档。 |
| 属性 | `LocalSteamId` | 继承自基类或接口文档。 |
| 属性 | `MockDirectory` | 获取回环模拟协调目录的绝对路径。 |
| 属性 | `OpenedStoreAppIds` | 获取回环模式下已模拟打开商店页的 AppID 记录列表，供自动化测试断言。 |
| 属性 | `RelayAccessRequested` | 获取是否已调用过 `LoopbackSteamPlatform.EnsureRelayNetworkAccess()`。 |
| 属性 | `RemoteStorage` | 继承自基类或接口文档。 |
| 属性 | `RichPresence` | 获取当前本地模拟 Rich Presence 键值只读视图，供自动化测试断言。 |
| 属性 | `StatusNotice` | 继承自基类或接口文档。 |
| 属性 | `SyncedAchievements` | 获取本地已记录同步的 Steam 成就 API 名称集合，供自动化测试断言。 |
| 方法 | `ClearAchievement(string, bool)` | 继承自基类或接口文档。 |
| 方法 | `ClearRichPresenceKeys(IEnumerable<string>)` | 继承自基类或接口文档。 |
| 方法 | `CreateClientTransport<T>(IPacketCodec<TMethod>, ulong, ulong, SteamPeerTransportOptions)` | 继承自基类或接口文档。 |
| 方法 | `CreateHostTransport<T>(IPacketCodec<TMethod>, ulong, int, SteamPeerTransportOptions)` | 继承自基类或接口文档。 |
| 方法 | `CreateLobbyAsync(int, SteamLobbyVisibility, IReadOnlyDictionary<string, string>, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Dispose()` | 继承自基类或接口文档。 |
| 方法 | `EnsureRelayNetworkAccess()` | 继承自基类或接口文档。 |
| 方法 | `GetAchievement(string, ref bool)` | 继承自基类或接口文档。 |
| 方法 | `GetCurrentGameLanguage()` | 继承自基类或接口文档。 |
| 方法 | `GetRelayNetworkStatus()` | 继承自基类或接口文档。 |
| 方法 | `HostRoutePath(string dir, ulong hostSteamId)` | 生成指定模拟房主对应的路由协调文件路径。 返回：完整文件路径。 |
| 方法 | `IndicateAchievementProgress(string, uint, uint)` | 继承自基类或接口文档。 |
| 方法 | `Initialize()` | 继承自基类或接口文档。 |
| 方法 | `IsLobbyMember(ulong, ulong)` | 继承自基类或接口文档。 |
| 方法 | `IsSubscribedApp(uint)` | 继承自基类或接口文档。 |
| 方法 | `JoinLobbyAsync(ulong, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `LeaveLobby(ulong)` | 继承自基类或接口文档。 |
| 方法 | `OpenInviteOverlay(ulong)` | 继承自基类或接口文档。 |
| 方法 | `OpenStoreOverlay(uint)` | 继承自基类或接口文档。 |
| 方法 | `ReadJson<T>(string path)` | 安全读取并反序列化 JSON 协调记录；文件不存在或损坏时返回 `null`。 返回：反序列化结果，失败时返回 `null`。 |
| 方法 | `RequestPublicLobbiesAsync(SteamLobbyQueryOptions, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `RunCallbacks()` | 继承自基类或接口文档。 |
| 方法 | `SendLobbyChatMessageAsync(ulong, string, CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `SendMockInvite(ulong lobbyId, ulong targetSteamId)` | 向指定模拟 SteamID 投递定向大厅邀请，供双进程自动化测试确定性触发 `LoopbackSteamPlatform.LobbyJoinRequested`。 |
| 方法 | `SetLobbyJoinable(ulong, bool)` | 继承自基类或接口文档。 |
| 方法 | `SetLobbyMemberLimit(ulong, int)` | 继承自基类或接口文档。 |
| 方法 | `SetLobbyVisibility(ulong, SteamLobbyVisibility)` | 继承自基类或接口文档。 |
| 方法 | `SetRichPresenceDisplay(string, IReadOnlyDictionary<string, string>)` | 继承自基类或接口文档。 |
| 方法 | `SetRichPresenceKey(string, string)` | 继承自基类或接口文档。 |
| 方法 | `SetRichPresenceStatus(string, string)` | 继承自基类或接口文档。 |
| 方法 | `SetSimulatedRelayStatus(SteamRelayNetworkStatus status)` | 在回环测试中手动覆盖模拟 SDR 中继网络状态，用于验证等待就绪、超时和失败分支。 |
| 方法 | `SetStat(string, float, bool)` | 继承自基类或接口文档。 |
| 方法 | `SetStat(string, int, bool)` | 继承自基类或接口文档。 |
| 方法 | `Shutdown()` | 继承自基类或接口文档。 |
| 方法 | `SimulateOverlayActivated(bool active)` | 模拟 Steam Overlay 打开或关闭事件，供自动化测试验证暂停策略。 |
| 方法 | `SyncUnlockedAchievements(IReadOnlyCollection<string>)` | 继承自基类或接口文档。 |
| 方法 | `TryDeleteFile(string path)` | 尽力删除指定协调文件，忽略瞬时 I/O 争用异常。 |
| 方法 | `TryGetStat(string, ref float)` | 继承自基类或接口文档。 |
| 方法 | `TryGetStat(string, ref int)` | 继承自基类或接口文档。 |
| 方法 | `UnlockAchievement(string)` | 继承自基类或接口文档。 |
| 方法 | `UpdateLobbyMetadata(ulong, IReadOnlyDictionary<string, string>)` | 继承自基类或接口文档。 |
| 方法 | `WithFileLock(string lockPath, Action action, TimeSpan? timeout, CancellationToken cancellationToken)` | 在独占锁文件保护下执行无返回值跨进程互斥操作。 |
| 方法 | `WithFileLock<T>(string lockPath, Func<T> action, TimeSpan? timeout, CancellationToken cancellationToken)` | 在独占锁文件保护下执行带返回值的跨进程互斥操作。 返回：临界区回调返回值。 |
| 方法 | `WriteJsonAtomic<T>(string path, T value)` | 通过临时文件替换的方式原子写入 JSON 协调记录。 |
| 事件 | `LobbyChatMessageReceived` | 继承自基类或接口文档。 |
| 事件 | `LobbyJoinRequested` | 继承自基类或接口文档。 |
| 事件 | `LobbyMemberStateChanged` | 继承自基类或接口文档。 |
| 事件 | `OverlayActivated` | 继承自基类或接口文档。 |

### `LoopbackSteamSocketsBackend` {#type-gframework-networking-steam-loopback-loopbacksteamsocketsbackend}

引擎无关的纯 .NET 本机 TCP 回环 `ISteamSocketsBackend` 实现，采用 4 字节小端长度前缀分帧， 支持在纯 .NET 集成测试与跨进程无头冒烟中确定性验证完整的 Steam 对等传输状态机。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LoopbackSteamSocketsBackend(string mockDirectory, ulong localSteamId, int preferredPort)` | 创建本机 TCP 回环套接字后端实例。 |
| 方法 | `AcceptConnection(uint)` | 继承自基类或接口文档。 |
| 方法 | `CloseConnection(uint, int, string, bool)` | 继承自基类或接口文档。 |
| 方法 | `CloseListenSocket(uint)` | 继承自基类或接口文档。 |
| 方法 | `Connect(ulong, int)` | 继承自基类或接口文档。 |
| 方法 | `CreateListenSocket(int)` | 继承自基类或接口文档。 |
| 方法 | `Dispose()` | 继承自基类或接口文档。 |
| 方法 | `DrainEvents(Action<SteamSocketEvent>)` | 继承自基类或接口文档。 |
| 方法 | `FlushMessages(uint)` | 继承自基类或接口文档。 |
| 方法 | `ReceiveAllPendingMessages(uint, Action<byte[]>)` | 继承自基类或接口文档。 |
| 方法 | `ReceiveMessages(uint, Action<byte[]>)` | 继承自基类或接口文档。 |
| 方法 | `ReceiveMessages(uint, int, Action<byte[]>)` | 继承自基类或接口文档。 |
| 方法 | `SendMessage(uint, ReadOnlySpan<byte>, bool)` | 继承自基类或接口文档。 |

### `LoopbackSteamSocketsBackend.LoopbackConnection` {#type-gframework-networking-steam-loopback-loopbacksteamsocketsbackend-loopbackconnection}

封装单个本机回环 TCP 连接及其可变接收缓冲区，负责维护未消费字节窗口并按需压缩或扩容。

> 所有权与复用策略：实例独占底层 `TcpClient` 与内部字节数组 `_buffer`。 已消费字节通过推进 `_offset` 实现零拷贝滑动；仅当尾部剩余空间不足以容纳新到达字节时， 才将有效窗口搬移回索引 0 或按二倍策略扩容；全部消费完毕后立即重置 `_offset = 0` 以复用整块缓冲区。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LoopbackConnection(TcpClient client, bool accepted)` | 使用已建立的 `TcpClient` 创建回环连接封装。 |
| 属性 | `Accepted` | 获取或设置该连接是否已被房主接受（客机出站连接创建即已接受）。 |
| 属性 | `BufferedLength` | 获取当前接收缓冲区内尚未解析消费的有效字节长度。 |
| 属性 | `BufferedSpan` | 获取当前接收缓冲区中有效未消费数据的只读切片视图。 |
| 属性 | `ClosedNotified` | 获取或设置是否已向传输层派发过对端断开事件，防止重复通知。 |
| 属性 | `Socket` | 获取底层已连接 `LoopbackConnection.Socket` 实例。 |
| 方法 | `AppendBytes(byte[] source, int length)` | 将新读取到的字节追加到接收缓冲区尾部，在必要时先压缩前部已消费空洞，再按需扩容。 |
| 方法 | `Consume(int byteCount)` | 从接收窗口头部消费指定字节数；当剩余有效长度为 0 时重置偏移以复用整个缓冲区。 |
| 方法 | `Dispose()` | 释放底层 `TcpClient` 资源。 |

### `SteamAchievementProgress` {#type-gframework-networking-steam-loopback-steamachievementprogress}

记录本地回环模式下通过 `IndicateAchievementProgress` 上报的成就进度快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamAchievementProgress(uint CurrentProgress, uint MaxProgress)` | 记录本地回环模式下通过 `IndicateAchievementProgress` 上报的成就进度快照。 |
| 属性 | `CurrentProgress` | 当前已完成进度值。 |
| 属性 | `MaxProgress` | 解锁所需最大进度值。 |

## `GFramework.Networking.Steam.Native` {#ns-gframework-networking-steam-native}

### `SteamworksNativeResolver` {#type-gframework-networking-steam-native-steamworksnativeresolver}

为 `Steamworks.NET.AnyCPU` 提供跨平台原生库预加载、解析器安全注册与 P/Invoke 绑定自检。

> `Steamworks.NET.AnyCPU 2025.x` 在 `Steamworks.NativeMethods` 的静态构造函数中调用 `NativeLibrary.SetDllImportResolver(Assembly, DllImportResolver)`。若调用方先占用同一程序集的解析器槽位， 会触发 `InvalidOperationException` 并被包装为 `TypeInitializationException`。
> 因此本类按固定顺序执行：先从已登记搜索目录预加载原生 `steam_api` 动态库，再显式触发 `Steamworks.NativeMethods` 静态构造，最后仅在尚未注册解析器时挂载兜底解析器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `EnsureRegistered(IEnumerable<string> additionalSearchRoots)` | 幂等地预加载原生 Steam 动态库并确保 `Steamworks.NET` 解析器已安全初始化。 |
| 方法 | `GetCurrentRuntimeIdentifier()` | 获取当前进程对应的 Steamworks 原生库运行时标识符（如 `win-x64`、`linux-x64`、`osx-arm64`）。 返回：匹配的 RID；不支持的平台返回空字符串。 |
| 方法 | `RegisterSearchRoots(IEnumerable<string> searchRoots)` | 注册额外的原生 Steam 库搜索根目录（例如宿主可执行文件目录或引擎构建输出目录）。 |
| 方法 | `ResolveRuntimeIdentifier(bool isWindows, bool isLinux, bool isMacOS, Architecture architecture)` | 按给定平台与体系结构解析运行时标识符。 返回：匹配的 RID，未识别时返回空字符串。 |
| 方法 | `TryResolveBinaryNames(string libraryName, bool isWindows, bool isLinux, bool isMacOS, bool is64BitProcess, ref string fileName, ref string simpleName)` | 按给定平台参数解析 Steamworks 原生库文件名与简名（便于跨平台单元测试）。 返回：若识别成功则返回 `true`。 |
| 方法 | `TryResolveBinaryNames(string libraryName, ref string fileName, ref string simpleName)` | 将 `Steamworks.NET.AnyCPU` 的原生库名解析为当前平台对应的文件名与简名。 返回：若 `libraryName` 属于受支持的 Steamworks 原生库则返回 `true`。 |
| 方法 | `VerifyNativeBindingsLoadable(IEnumerable<string> additionalSearchRoots)` | 验证当前进程的原生 Steamworks P/Invoke 绑定可正常加载并调用，不要求本机已运行 Steam 客户端。 返回：调用 `SteamAPI.IsSteamRunning()` 返回的当前 Steam 客户端运行状态。 |

## `GFramework.Networking.Steam.Storage` {#ns-gframework-networking-steam-storage}

### `InMemorySteamRemoteStorage` {#type-gframework-networking-steam-storage-inmemorysteamremotestorage}

线程安全的纯内存 `ISteamRemoteStorage` 实现，供本地回环模拟与单元测试验证云存档读写和配额语义。

> 创建内存云存储后端实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemorySteamRemoteStorage(ulong totalQuotaBytes, Func<bool> availabilityGate)` | 线程安全的纯内存 `ISteamRemoteStorage` 实现，供本地回环模拟与单元测试验证云存档读写和配额语义。 |
| 属性 | `IsAvailable` | 继承自基类或接口文档。 |
| 属性 | `IsCloudEnabledForAccount` | 继承自基类或接口文档。 |
| 属性 | `IsCloudEnabledForApp` | 继承自基类或接口文档。 |
| 属性 | `IsEnabled` | 获取或设置本地可用性开关（在无外部判定委托时生效）。 |
| 属性 | `TotalQuotaBytes` | 获取或设置模拟的云端总配额（字节）。 |
| 方法 | `DeleteFile(string)` | 继承自基类或接口文档。 |
| 方法 | `FileExists(string)` | 继承自基类或接口文档。 |
| 方法 | `GetFileSize(string)` | 继承自基类或接口文档。 |
| 方法 | `ListFiles()` | 继承自基类或接口文档。 |
| 方法 | `ReadAllBytes(string)` | 继承自基类或接口文档。 |
| 方法 | `TryGetQuota(ref SteamCloudQuota)` | 继承自基类或接口文档。 |
| 方法 | `WriteAllBytes(string, byte[])` | 继承自基类或接口文档。 |
| 字段 | `DefaultQuotaBytes` | 默认模拟云端总配额（100 MiB）。 |

### `ISteamRemoteStorage` {#type-gframework-networking-steam-storage-isteamremotestorage}

抽象 Steamworks Remote Storage（Steam Cloud）的底层文件读写与配额查询契约， 以便在生产 Steamworks、本地回环模式与纯内存单元测试之间无缝切换。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsAvailable` | 获取当前远端存储后端是否处于可用状态。 |
| 属性 | `IsCloudEnabledForAccount` | 获取当前 Steam 账号是否启用了 Steam Cloud。 |
| 属性 | `IsCloudEnabledForApp` | 获取当前应用是否启用了 Steam Cloud。 |
| 方法 | `DeleteFile(string fileName)` | 删除指定云端文件。 返回：删除成功返回 `true`。 |
| 方法 | `FileExists(string fileName)` | 检查指定云端文件是否存在。 返回：文件存在时返回 `true`。 |
| 方法 | `GetFileSize(string fileName)` | 获取指定云端文件的字节大小；不存在或不可用时返回 `0`。 返回：文件字节数。 |
| 方法 | `ListFiles()` | 枚举当前云端存储中的全部文件信息列表。 返回：云端文件信息只读列表。 |
| 方法 | `ReadAllBytes(string fileName)` | 读取指定云端文件的全部原始字节；不存在、读取失败或不可用时返回 `null`。 返回：原始字节数组，或 `null`。 |
| 方法 | `TryGetQuota(ref SteamCloudQuota quota)` | 尝试查询当前云端存储的总配额与可用空间。 返回：查询成功返回 `true`。 |
| 方法 | `WriteAllBytes(string fileName, byte[] data)` | 将原始字节内容写入指定云端文件。 返回：写入成功返回 `true`。 |

### `NullSteamRemoteStorage` {#type-gframework-networking-steam-storage-nullsteamremotestorage}

禁用或离线降级模式下使用的空操作 `ISteamRemoteStorage` 实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Instance` | 获取无状态的默认单例实例。 |
| 属性 | `IsAvailable` | 继承自基类或接口文档。 |
| 属性 | `IsCloudEnabledForAccount` | 继承自基类或接口文档。 |
| 属性 | `IsCloudEnabledForApp` | 继承自基类或接口文档。 |
| 方法 | `DeleteFile(string)` | 继承自基类或接口文档。 |
| 方法 | `FileExists(string)` | 继承自基类或接口文档。 |
| 方法 | `GetFileSize(string)` | 继承自基类或接口文档。 |
| 方法 | `ListFiles()` | 继承自基类或接口文档。 |
| 方法 | `ReadAllBytes(string)` | 继承自基类或接口文档。 |
| 方法 | `TryGetQuota(ref SteamCloudQuota)` | 继承自基类或接口文档。 |
| 方法 | `WriteAllBytes(string, byte[])` | 继承自基类或接口文档。 |

### `SteamCloudFileInfo` {#type-gframework-networking-steam-storage-steamcloudfileinfo}

描述 Steam Cloud（Remote Storage）中单个文件的元数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamCloudFileInfo(string Name, int SizeBytes)` | 描述 Steam Cloud（Remote Storage）中单个文件的元数据。 |
| 属性 | `Name` | Steam Cloud 文件相对路径名称。 |
| 属性 | `SizeBytes` | 文件大小（字节）。 |

### `SteamCloudQuota` {#type-gframework-networking-steam-storage-steamcloudquota}

描述当前用户在 Steam Cloud（Remote Storage）中的总配额与剩余可用字节数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamCloudQuota(ulong TotalBytes, ulong AvailableBytes)` | 描述当前用户在 Steam Cloud（Remote Storage）中的总配额与剩余可用字节数。 |
| 属性 | `AvailableBytes` | 当前剩余可用空间（字节）。 |
| 属性 | `TotalBytes` | 云存储总配额（字节）。 |
| 属性 | `UsedBytes` | 获取已使用的字节数。 |

### `SteamCloudStorage` {#type-gframework-networking-steam-storage-steamcloudstorage}

基于 `ISteamRemoteStorage` 的 `IStorage` 实现： 将框架标准键值存储契约映射到 Steam Cloud 扁平/虚拟路径文件空间，支持原始字节、UTF-8 文本与自定义 `ISerializer`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamCloudStorage(ISteamRemoteStorage remoteStorage, ISerializer serializer, string keyPrefix)` | 基于 `ISteamRemoteStorage` 的 `IStorage` 实现： 将框架标准键值存储契约映射到 Steam Cloud 扁平/虚拟路径文件空间，支持原始字节、UTF-8 文本与自定义 `ISerializer`。 |
| 属性 | `RemoteStorage` | 获取底层 `ISteamRemoteStorage` 实例。 |
| 方法 | `CreateDirectoryAsync(string)` | 继承自基类或接口文档。 |
| 方法 | `Delete(string)` | 继承自基类或接口文档。 |
| 方法 | `DeleteAsync(string)` | 继承自基类或接口文档。 |
| 方法 | `DirectoryExistsAsync(string)` | 继承自基类或接口文档。 |
| 方法 | `Exists(string)` | 继承自基类或接口文档。 |
| 方法 | `ExistsAsync(string)` | 继承自基类或接口文档。 |
| 方法 | `ListDirectoriesAsync(string)` | 继承自基类或接口文档。 |
| 方法 | `ListFilesAsync(string)` | 继承自基类或接口文档。 |
| 方法 | `Read<T>(string)` | 继承自基类或接口文档。 |
| 方法 | `Read<T>(string, TMethod)` | 继承自基类或接口文档。 |
| 方法 | `ReadAsync<T>(string)` | 继承自基类或接口文档。 |
| 方法 | `Write<T>(string, TMethod)` | 继承自基类或接口文档。 |
| 方法 | `WriteAsync<T>(string, TMethod)` | 继承自基类或接口文档。 |

### `SteamworksRemoteStorage` {#type-gframework-networking-steam-storage-steamworksremotestorage}

基于原生 `Steamworks.SteamRemoteStorage` 的生产环境 Steam Cloud 后端实现。

> 创建生产环境 Steam Remote Storage 包装实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamworksRemoteStorage(Func<bool> isPlatformAvailable, Action<string> log)` | 基于原生 `Steamworks.SteamRemoteStorage` 的生产环境 Steam Cloud 后端实现。 |
| 属性 | `IsAvailable` | 继承自基类或接口文档。 |
| 属性 | `IsCloudEnabledForAccount` | 继承自基类或接口文档。 |
| 属性 | `IsCloudEnabledForApp` | 继承自基类或接口文档。 |
| 方法 | `DeleteFile(string)` | 继承自基类或接口文档。 |
| 方法 | `FileExists(string)` | 继承自基类或接口文档。 |
| 方法 | `GetFileSize(string)` | 继承自基类或接口文档。 |
| 方法 | `ListFiles()` | 继承自基类或接口文档。 |
| 方法 | `ReadAllBytes(string)` | 继承自基类或接口文档。 |
| 方法 | `TryGetQuota(ref SteamCloudQuota)` | 继承自基类或接口文档。 |
| 方法 | `WriteAllBytes(string, byte[])` | 继承自基类或接口文档。 |

## `GFramework.Networking.Steam.Transport` {#ns-gframework-networking-steam-transport}

### `ISteamSocketsBackend` {#type-gframework-networking-steam-transport-isteamsocketsbackend}

最小 Steam 对等套接字原语抽象，将 `SteamPeerTransport<T>` 与原生 Steamworks 绑定解耦， 支持在纯内存单元测试与本地跨进程回环环境中确定性验证完整传输状态机。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `AcceptConnection(uint connection)` | 接受一个入站对等连接请求。 返回：接受成功返回 `true`。 |
| 方法 | `CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)` | 关闭指定对等连接，可选启用 linger 以冲刷待发可靠报文。 |
| 方法 | `CloseListenSocket(uint listenSocket)` | 关闭已创建的对等监听套接字。 |
| 方法 | `ConfigureSocketOptions(SteamSocketConfigOptions options)` | 配置后续创建监听套接字或发起出站连接时应用的可选底层 SDR 传输参数。 |
| 方法 | `Connect(ulong remoteSteamId, int virtualPort)` | 向远端 64 位 SteamID 发起对等连接，失败时返回 0。 返回：非零连接句柄，或失败时返回 0。 |
| 方法 | `CreateListenSocket(int virtualPort)` | 在指定虚拟端口创建对等监听套接字，失败时返回 0。 返回：非零监听句柄，或失败时返回 0。 |
| 方法 | `DrainEvents(Action<SteamSocketEvent> onEvent)` | 在调用线程排空全部排队的连接状态变更事件。 |
| 方法 | `FlushMessages(uint connection)` | 立即冲刷指定连接上缓冲的出站报文。 |
| 方法 | `ReceiveAllPendingMessages(uint connection, Action<byte[]> onPayload)` | 在连接关闭前按有界原生批次循环排空已到达的全部入站载荷，避免截断断连前已入队的可靠报文。 |
| 方法 | `ReceiveMessages(uint connection, Action<byte[]> onPayload)` | 排空指定连接上已到达的入站载荷（受后端默认单次轮询上限保护）。 |
| 方法 | `ReceiveMessages(uint connection, int maxMessages, Action<byte[]> onPayload)` | 排空指定连接上最多 `maxMessages` 条已到达的入站载荷（小于等于 0 时使用后端默认单次上限）。 |
| 方法 | `SendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable)` | 向指定连接发送一条原始字节载荷。 返回：压入底层发送队列成功返回 `true`。 |
| 方法 | `TryGetConnectionDiagnostics(uint connection, ref SteamConnectionDiagnostics diagnostics)` | 尝试读取指定连接句柄的实时队列积压、吞吐速率与链路质量诊断指标。 返回：成功获取实时诊断信息返回 `true`；否则返回 `false`。 |
| 方法 | `TrySendMessage(uint connection, ReadOnlySpan<byte> payload, bool reliable, ref string errorCode)` | 尝试向指定连接发送一条原始字节载荷，并在失败时输出机器可读的底层错误码。 返回：压入底层发送队列成功返回 `true`。 |

### `ISteamworksNativeSockets` {#type-gframework-networking-steam-transport-isteamworksnativesockets}

封装 `SteamworksSocketsBackend` 对原生 `SteamNetworkingSockets` 与 `SteamNetworkingMessage_t` 的最小调用边界，便于在纯托管单元测试中验证关闭顺序、 释放后零原生调用、单次轮询条数上限与超限载荷零分配释放契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `AcceptConnection(uint connection)` | 接受入站连接。 返回：原生结果码。 |
| 方法 | `CloseConnection(uint connection, int reason, string debugReason, bool enableLinger)` | 关闭指定连接。 |
| 方法 | `CloseListenSocket(uint listenSocket)` | 关闭监听套接字。 |
| 方法 | `ConnectP2P(ulong remoteSteamId, int virtualPort, SteamNetworkingConfigValue_t[] options)` | 向远端 SteamID 发起 P2P 连接。 返回：原生连接句柄。 |
| 方法 | `CopyPayload(nint payloadPtr, byte[] destination, int length)` | 将原生消息载荷拷贝至已分配的托管字节数组。 |
| 方法 | `CreateListenSocketP2P(int virtualPort, SteamNetworkingConfigValue_t[] options)` | 创建 P2P 监听套接字。 返回：原生监听套接字句柄。 |
| 方法 | `FlushMessagesOnConnection(uint connection)` | 立即冲刷指定连接的待发消息。 |
| 方法 | `GetConnectionRealTimeStatus(uint connection, ref SteamNetConnectionRealTimeStatus_t status)` | 查询连接实时状态。 返回：原生结果码。 |
| 方法 | `ReceiveMessagesOnConnection(uint connection, nint[] buffer, int maxMessages)` | 从指定连接批量拉取至多 `maxMessages` 条原生消息指针。 返回：实际写入 `buffer` 的消息条数。 |
| 方法 | `ReleaseMessage(nint messagePtr)` | 释放原生 `SteamNetworkingMessage_t` 消息句柄。 |
| 方法 | `SendMessageToConnection(uint connection, nint data, uint size, int sendFlags)` | 向连接提交已固定内存的发送缓冲区。 返回：原生结果码。 |
| 方法 | `TryReadMessageMetadata(nint messagePtr, ref nint payloadPtr, ref int payloadSize)` | 读取原生消息指针对应的载荷首地址与字节长度，不执行载荷拷贝。 返回：成功读取有效消息头返回 `true`。 |

### `NativeSteamworksSockets` {#type-gframework-networking-steam-transport-nativesteamworkssockets}

直接转发至 `Steamworks.NET` 原生静态接口的生产级 `ISteamworksNativeSockets` 单例实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Instance` | 共享生产单例实例。 |
| 方法 | `AcceptConnection(uint)` | 继承自基类或接口文档。 |
| 方法 | `CloseConnection(uint, int, string, bool)` | 继承自基类或接口文档。 |
| 方法 | `CloseListenSocket(uint)` | 继承自基类或接口文档。 |
| 方法 | `ConnectP2P(ulong, int, SteamNetworkingConfigValue_t[])` | 继承自基类或接口文档。 |
| 方法 | `CopyPayload(nint, byte[], int)` | 继承自基类或接口文档。 |
| 方法 | `CreateListenSocketP2P(int, SteamNetworkingConfigValue_t[])` | 继承自基类或接口文档。 |
| 方法 | `FlushMessagesOnConnection(uint)` | 继承自基类或接口文档。 |
| 方法 | `GetConnectionRealTimeStatus(uint, ref SteamNetConnectionRealTimeStatus_t)` | 继承自基类或接口文档。 |
| 方法 | `ReceiveMessagesOnConnection(uint, nint[], int)` | 继承自基类或接口文档。 |
| 方法 | `ReleaseMessage(nint)` | 继承自基类或接口文档。 |
| 方法 | `SendMessageToConnection(uint, nint, uint, int)` | 继承自基类或接口文档。 |
| 方法 | `TryReadMessageMetadata(nint, ref nint, ref int)` | 继承自基类或接口文档。 |

### `SteamConnectionDiagnostics` {#type-gframework-networking-steam-transport-steamconnectiondiagnostics}

封装单条 Steamworks SDR 连接的实时队列与链路质量诊断快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamConnectionDiagnostics(int PingMs, int PendingReliableBytes, int PendingUnreliableBytes, float OutBytesPerSecond, float InBytesPerSecond, float LocalConnectionQuality, float RemoteConnectionQuality)` | 封装单条 Steamworks SDR 连接的实时队列与链路质量诊断快照。 |
| 属性 | `InBytesPerSecond` | 当前入站吞吐速率（字节/秒）。 |
| 属性 | `LocalConnectionQuality` | 本地侧评估的连接质量（`[0, 1]`，越接近 1 越稳定）。 |
| 属性 | `OutBytesPerSecond` | 当前出站吞吐速率（字节/秒）。 |
| 属性 | `PendingReliableBytes` | 尚未发送或已排队等待重传的可靠数据字节数（不含已发送仅待确认的字节）。 |
| 属性 | `PendingUnreliableBytes` | 尚未发送的不可靠队列积压字节数。 |
| 属性 | `PingMs` | 底层 SDR 测得的当前往返延迟（毫秒）。 |
| 属性 | `RemoteConnectionQuality` | 远端侧反馈的连接质量（`[0, 1]`，越接近 1 越稳定）。 |

### `SteamConnectionState` {#type-gframework-networking-steam-transport-steamconnectionstate}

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

承载 `SteamPeerTransport<T>` 的套接字状态事件回调、连接跟踪与资源关闭逻辑。

> 线程安全：该传输面向单线程游戏循环或专用轮询线程设计，不是线程安全类型。调用方应在统一线程上执行 `SteamPeerTransport<T>.StartHost(ulong, int, int)`、`SteamPeerTransport<T>.JoinHost(ulong, int)`、`SteamPeerTransport<T>.Poll(double)`、`SteamPeerTransport<T>.Send(T, int, bool)`、 `SteamPeerTransport<T>.Close()` 与 `SteamPeerTransport<T>.Dispose()`。
> 重连与退房语义：`SteamPeerTransport<T>.Close()` 仅关闭当前活跃套接字，保留客机重连目标且不触发 `onDisposed` 退房清理回调，以便在局内断线重连宽限窗口内保留 Steam 大厅归属； `SteamPeerTransport<T>.Dispose()` 负责永久销毁传输、触发一次退房回调并释放底层后端。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamPeerTransport(IPacketCodec<TEnvelope> codec, ISteamSocketsBackend backend, SteamPeerTransportOptions options, Action onDisposed)` | 使用指定协议编解码器、套接字后端与可选配置创建 Steam 对等传输实例。 |
| 属性 | `CanReconnect` | 继承自基类或接口文档。 |
| 属性 | `ConnectedPeers` | 继承自基类或接口文档。 |
| 属性 | `ConnectionState` | 继承自基类或接口文档。 |
| 属性 | `EndpointAddress` | 继承自基类或接口文档。 |
| 属性 | `EndpointPort` | 继承自基类或接口文档。 |
| 属性 | `EvictedHistoryCount` | 获取当前保留的已驱逐连接句柄历史条目数量（用于回归测试验证历史队列有界性）。 |
| 属性 | `IsActive` | 继承自基类或接口文档。 |
| 属性 | `IsConnected` | 继承自基类或接口文档。 |
| 属性 | `IsHost` | 继承自基类或接口文档。 |
| 属性 | `MaxClients` | 获取当前允许接入的最大远程客机数量。 |
| 属性 | `RemotePeerId` | 继承自基类或接口文档。 |
| 方法 | `Close()` | 仅关闭当前活跃套接字，保留客机重连目标与 Steam 房间归属；永久退房与后端释放由 `SteamPeerTransport<T>.Dispose()` 负责。 |
| 方法 | `DisconnectPeer(int, bool)` | 继承自基类或接口文档。 |
| 方法 | `DisconnectPeerAfterFlush(int)` | 继承自基类或接口文档。 |
| 方法 | `Dispose()` | 永久销毁传输实例：关闭全部套接字、触发一次退房清理回调并释放底层后端。 |
| 方法 | `JoinHost(ulong hostSteamId, int virtualPort)` | 作为客机向目标房主的 64 位 SteamID 发起对等连接。 返回：连接请求成功提交返回 `true`。 |
| 方法 | `Poll(double)` | 继承自基类或接口文档。 |
| 方法 | `Send(TEnvelope, int, bool)` | 继承自基类或接口文档。 |
| 方法 | `SetMaxClients(int maxClients)` | 建房后动态调整房主允许接入的最大远程客机数量（不强踢已连入对等体）。 |
| 方法 | `StartHost(ulong localSteamId, int maxClients, int virtualPort)` | 启动房主监听，接受来自远端 Steam 对等体的入站连接。 返回：监听创建成功返回 `true`。 |
| 方法 | `TryBroadcast(TEnvelope, ICollection<PeerSendOutcome>, bool)` | 继承自基类或接口文档。 |
| 方法 | `TryGetPeerDiagnostics(int peerId, ref SteamConnectionDiagnostics diagnostics)` | 尝试获取指定对等体底层 SDR 连接的实时发送队列积压、延迟与吞吐诊断快照。 返回：成功获取实时诊断信息返回 `true`；否则返回 `false`。 |
| 方法 | `TryGetPeerSteamId(int peerId, ref ulong steamId)` | 尝试获取指定已连接对等体关联的 64 位 SteamID。 返回：目标对等体当前处于已连接状态且存在非零 SteamID 记录时返回 `true`；否则返回 `false`。 |
| 方法 | `TryReconnect()` | 继承自基类或接口文档。 |
| 方法 | `TrySend(TEnvelope, int, bool)` | 继承自基类或接口文档。 |
| 事件 | `Disconnected` | 继承自基类或接口文档。 |
| 事件 | `MessageDecodeFailed` | 继承自基类或接口文档。 |
| 事件 | `MessageReceived` | 继承自基类或接口文档。 |
| 事件 | `PacketSendFailed` | 继承自基类或接口文档。 |
| 事件 | `PeerConnected` | 继承自基类或接口文档。 |
| 事件 | `PeerDisconnected` | 继承自基类或接口文档。 |
| 字段 | `DefaultVirtualPort` | Steam 对等监听与拨号的默认虚拟端口索引。 |

### `SteamPeerTransportOptions` {#type-gframework-networking-steam-transport-steampeertransportoptions}

配置 `SteamPeerTransport<T>` 的超时、MTU 自动升级阈值、并发上限与默认断连本地化消息键。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ConnectFailedDetail` | 获取或初始化客户端建连失败时的默认结构化本地化说明。 |
| 属性 | `ConnectTimeoutDetail` | 获取或初始化客户端建连超时时的默认结构化本地化说明。 |
| 属性 | `ConnectTimeoutSeconds` | 获取或初始化客户端建连超时秒数（必须为有限正数，默认 12 秒，为首次 Valve SDR 中继路由协商预留窗口）。 |
| 属性 | `HostDisconnectedDetail` | 获取或初始化客户端已连入后与主机断开时的默认结构化本地化说明。 |
| 属性 | `MaxDeferredInboundPacketsPerPeer` | 获取或初始化单个对等连接在超出 `SteamPeerTransportOptions.MaxPacketsPerPoll` 预算后最多允许暂存的延迟入站报文数 （必须为正数，默认 512；超出上限时断开对应连接并上报诊断原因，防止恶意洪泛导致无界内存增长）。 |
| 属性 | `MaxPacketsPerPoll` | 获取或初始化单次 `SteamPeerTransport<T>.Poll(double)` 最多排空并派发的入站报文数 （0 表示不限制，小于 0 时校验失败；默认 256）。 |
| 属性 | `MaxSupportedClients` | 获取或初始化主机模式允许配置的最大远程客户端上限（至少为 1，默认 32）。 |
| 属性 | `PeerDisconnectedDetail` | 获取或初始化主机检测到远程对等体断开时的默认结构化本地化说明。 |
| 属性 | `ReliableUpgradeThresholdBytes` | 获取或初始化不可靠报文自动升级为可靠传输的字节阈值（必须大于等于 0，默认 1200 字节）。 |
| 属性 | `SendBufferSizeBytes` | 获取或初始化可选的底层 Valve SDR 单连接发送缓冲区字节上限（默认 `null` 表示保留 Steamworks 默认值； 为高吞吐权威状态快照同步可配置例如 `2 * 1024 * 1024`）。 |
| 属性 | `SendRateMaxBytesPerSecond` | 获取或初始化可选的底层 Valve SDR 最大发送速率（字节/秒；默认 `null` 表示保留 Steamworks 默认值）。 |
| 属性 | `SendRateMinBytesPerSecond` | 获取或初始化可选的底层 Valve SDR 最小发送速率（字节/秒；默认 `null` 表示保留 Steamworks 默认值）。 |
| 属性 | `TimeoutConnectedMs` | 获取或初始化可选的底层 Valve SDR 已建立连接超时（毫秒；默认 `null` 表示保留 Steamworks 默认值， 高 RTT 或易抖动的跨区域对等会话可按需放宽以避免误判失联）。 |
| 属性 | `TimeoutInitialMs` | 获取或初始化可选的底层 Valve SDR 建连握手初始超时（毫秒；默认 `null` 表示保留 Steamworks 默认值， 高 RTT 中继路由场景可按需放宽）。 |
| 方法 | `ToSocketConfigOptions()` | 将当前配置中的底层 SDR 套接字调优项投影为只读值对象。 返回：供 `ISteamSocketsBackend.ConfigureSocketOptions(SteamSocketConfigOptions)` 使用的套接字配置值对象。 |
| 方法 | `Validate(SteamPeerTransportOptions options)` | 校验传输配置项边界是否合法。 |

### `SteamRelayNetworkAvailability` {#type-gframework-networking-steam-transport-steamrelaynetworkavailability}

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

提供 Steam Datagram Relay（SDR）中继网络预热与异步就绪等待辅助方法。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `WaitForRelayNetworkReadyAsync(ISteamPlatform platform, TimeSpan timeout, TimeSpan? pollInterval, bool pumpCallbacks, CancellationToken cancellationToken)` | 触发 SDR 中继网络预热并轮询等待其进入 `SteamRelayNetworkStatus.IsReady` 状态， 在就绪、进入终态失败或超时后立即返回最新状态快照。 返回：等待结束时的最新 `SteamRelayNetworkStatus` 快照。 |
| 字段 | `DefaultPollInterval` | 默认 SDR 状态轮询间隔（50 毫秒）。 |

### `SteamRelayNetworkStatus` {#type-gframework-networking-steam-transport-steamrelaynetworkstatus}

表示 Steam Datagram Relay（SDR）中继网络就绪状态快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamRelayNetworkStatus(SteamRelayNetworkAvailability Availability, SteamRelayNetworkAvailability NetworkConfigAvailability, SteamRelayNetworkAvailability AnyRelayAvailability, bool IsPingMeasurementInProgress, string...` | 表示 Steam Datagram Relay（SDR）中继网络就绪状态快照。 |
| 属性 | `AnyRelayAvailability` | 至少一个可用 Valve 中继节点的连通可用性。 |
| 属性 | `Availability` | SDR 中继网络总体可用性。 |
| 属性 | `DebugMessage` | 底层 Steamworks 诊断消息文本。 |
| 属性 | `IsPingMeasurementInProgress` | 当前是否正在执行中继节点延迟测速。 |
| 属性 | `IsReady` | 获取一个布尔值，指示 SDR 中继网络是否已达到 `SteamRelayNetworkAvailability.Current` 就绪状态。 |
| 属性 | `IsTerminalFailure` | 获取一个布尔值，指示 SDR 中继网络是否已进入不可恢复的失败状态。 |
| 属性 | `NetworkConfigAvailability` | SDR 配置文件下载与校验可用性。 |
| 属性 | `Unavailable` | 获取平台不可用时的默认不可达状态快照。 |

### `SteamSocketConfigOptions` {#type-gframework-networking-steam-transport-steamsocketconfigoptions}

封装传递给底层 Valve SDR 套接字后端的可选传输缓冲区、发送速率与连接超时调优参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamSocketConfigOptions(int? sendBufferSizeBytes, int? sendRateMinBytesPerSecond, int? sendRateMaxBytesPerSecond)` | 仅指定缓冲区与发送速率参数创建配置（保留既有三参数构造函数签名）。 |
| 构造函数 | `SteamSocketConfigOptions(int? SendBufferSizeBytes, int? SendRateMinBytesPerSecond, int? SendRateMaxBytesPerSecond, int? TimeoutInitialMs, int? TimeoutConnectedMs)` | 封装传递给底层 Valve SDR 套接字后端的可选传输缓冲区、发送速率与连接超时调优参数。 |
| 属性 | `HasAnyOption` | 获取当前配置是否至少启用了一项底层套接字调优参数。 |
| 属性 | `SendBufferSizeBytes` | 可选的单个连接发送缓冲区字节上限（对应 `k_ESteamNetworkingConfig_SendBufferSize`）。 |
| 属性 | `SendRateMaxBytesPerSecond` | 可选的最大发送速率（字节/秒，对应 `k_ESteamNetworkingConfig_SendRateMax`）。 |
| 属性 | `SendRateMinBytesPerSecond` | 可选的最小发送速率（字节/秒，对应 `k_ESteamNetworkingConfig_SendRateMin`）。 |
| 属性 | `TimeoutConnectedMs` | 可选的已建立连接保活超时毫秒数（对应 `k_ESteamNetworkingConfig_TimeoutConnected`）。 |
| 属性 | `TimeoutInitialMs` | 可选的建连握手初始超时毫秒数（对应 `k_ESteamNetworkingConfig_TimeoutInitial`）。 |
| 方法 | `Deconstruct(ref int? SendBufferSizeBytes, ref int? SendRateMinBytesPerSecond, ref int? SendRateMaxBytesPerSecond)` | 解构缓冲区与发送速率三项配置（保留既有三元组解构签名与命名参数）。 |

### `SteamSocketEvent` {#type-gframework-networking-steam-transport-steamsocketevent}

由 `ISteamSocketsBackend` 上报的单个连接生命周期状态变更事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamSocketEvent(uint ConnectionHandle, uint ListenSocketHandle, ulong RemoteSteamId, SteamConnectionState OldState, SteamConnectionState NewState, int EndReason, string DebugReason)` | 由 `ISteamSocketsBackend` 上报的单个连接生命周期状态变更事件。 |
| 属性 | `ConnectionHandle` | 后端分配的不透明连接句柄。 |
| 属性 | `DebugReason` | 简短诊断说明文本。 |
| 属性 | `EndReason` | 后端特定的断开原因码。 |
| 属性 | `ListenSocketHandle` | 房主入站监听套接字句柄（客机出站连接为 0）。 |
| 属性 | `NewState` | 变更后的连接状态。 |
| 属性 | `OldState` | 变更前的连接状态。 |
| 属性 | `RemoteSteamId` | 远端对等体的 64 位 SteamID。 |

### `SteamworksSocketsBackend` {#type-gframework-networking-steam-transport-steamworkssocketsbackend}

基于 Valve SDR `SteamNetworkingSockets` 的生产级 `ISteamSocketsBackend` 实现。

> 线程安全：事件队列使用 `ConcurrentQueue<T>`，其余套接字调用遵循 Steamworks 主线程轮询模型。
> DoS 与关闭防护：单次 `SteamworksSocketsBackend.ReceiveMessages(uint, int, Action<byte[]>)` 强制受报文条数预算与单条载荷字节上限约束， 超限原生消息会在托管字节数组分配之前直接丢弃并释放；`SteamworksSocketsBackend.Dispose()` 会主动关闭已追踪的监听与连接句柄， 释放后一切后端调用均短路返回，避免在 `SteamAPI.Shutdown` 之后触碰原生套接字接口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SteamworksSocketsBackend(Action<SteamworksSocketsBackend> onDisposed)` | 使用默认单次轮询条数上限与单条载荷字节上限创建 Valve SDR 套接字后端实例。 |
| 构造函数 | `SteamworksSocketsBackend(Action<SteamworksSocketsBackend> onDisposed, int maxMessagesPerReceive, int maxMessageSizeBytes)` | 使用显式单次轮询条数上限与单条载荷字节上限创建 Valve SDR 套接字后端实例。 |
| 构造函数 | `SteamworksSocketsBackend(Action<SteamworksSocketsBackend> onDisposed, int maxMessagesPerReceive, int maxMessageSizeBytes, ISteamworksNativeSockets native)` | 使用可替换原生接口创建套接字后端实例，供纯托管单元测试验证资源清理与边界防护逻辑。 |
| 属性 | `IsDisposed` | 获取后端是否已被释放并禁止继续调用原生套接字接口。 |
| 方法 | `AcceptConnection(uint)` | 继承自基类或接口文档。 |
| 方法 | `CloseConnection(uint, int, string, bool)` | 继承自基类或接口文档。 |
| 方法 | `CloseListenSocket(uint)` | 继承自基类或接口文档。 |
| 方法 | `ConfigureSocketOptions(SteamSocketConfigOptions)` | 继承自基类或接口文档。 |
| 方法 | `Connect(ulong, int)` | 继承自基类或接口文档。 |
| 方法 | `CreateListenSocket(int)` | 继承自基类或接口文档。 |
| 方法 | `Dispose()` | 继承自基类或接口文档。 |
| 方法 | `DrainEvents(Action<SteamSocketEvent>)` | 继承自基类或接口文档。 |
| 方法 | `EnqueueEvent(SteamSocketEvent socketEvent)` | 将 Steamworks 回调层收到的连接状态变更压入本后端事件队列。 |
| 方法 | `FlushMessages(uint)` | 继承自基类或接口文档。 |
| 方法 | `ReceiveAllPendingMessages(uint, Action<byte[]>)` | 继承自基类或接口文档。 |
| 方法 | `ReceiveMessages(uint, Action<byte[]>)` | 继承自基类或接口文档。 |
| 方法 | `ReceiveMessages(uint, int, Action<byte[]>)` | 继承自基类或接口文档。 |
| 方法 | `SendMessage(uint, ReadOnlySpan<byte>, bool)` | 继承自基类或接口文档。 |
| 方法 | `TryGetConnectionDiagnostics(uint, ref SteamConnectionDiagnostics)` | 继承自基类或接口文档。 |
| 方法 | `TrySendMessage(uint, ReadOnlySpan<byte>, bool, ref string)` | 继承自基类或接口文档。 |
| 字段 | `DefaultMaxMessageSizeBytes` | 单条入站原生消息允许拷贝到托管堆的默认最大字节数（1 MiB）。 |
| 字段 | `DefaultMaxMessagesPerReceive` | 单次 `SteamworksSocketsBackend.ReceiveMessages(uint, Action<byte[]>)` 轮询默认允许提取的最大原生报文条数。 |
