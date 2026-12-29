---
title: "GFramework.Game API 参考"
description: "GeWuYou.GFramework.Game 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Game"
doc_type: "reference"
generated: true
---

# GFramework.Game API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Game` |
| 程序集 | `GFramework.Game` |
| 目标框架 | `net8.0;net9.0;net10.0` |
| 命名空间数 | 14 |
| 已记录类型数 | 86 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-game)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Game.Config`](#ns-gframework-game-config) | 2 |
| [`GFramework.Game.Content`](#ns-gframework-game-content) | 11 |
| [`GFramework.Game.Data`](#ns-gframework-game-data) | 35 |
| [`GFramework.Game.Extensions`](#ns-gframework-game-extensions) | 1 |
| [`GFramework.Game.Input`](#ns-gframework-game-input) | 5 |
| [`GFramework.Game.Modding`](#ns-gframework-game-modding) | 4 |
| [`GFramework.Game.Runtime`](#ns-gframework-game-runtime) | 4 |
| [`GFramework.Game.Scene`](#ns-gframework-game-scene) | 4 |
| [`GFramework.Game.Scene.Handler`](#ns-gframework-game-scene-handler) | 2 |
| [`GFramework.Game.Serializer`](#ns-gframework-game-serializer) | 1 |
| [`GFramework.Game.Setting`](#ns-gframework-game-setting) | 3 |
| [`GFramework.Game.Setting.Events`](#ns-gframework-game-setting-events) | 7 |
| [`GFramework.Game.Storage`](#ns-gframework-game-storage) | 5 |
| [`GFramework.Game.UI`](#ns-gframework-game-ui) | 2 |

## `GFramework.Game.Config` {#ns-gframework-game-config}

### `ConfigRegistry` {#type-gframework-game-config-configregistry}

`public sealed class ConfigRegistry`

默认配置注册表实现。 该类型负责统一管理按名称注册的配置表，并在消费端提供类型安全的解析入口。 为了支持开发期热重载，注册行为采用覆盖策略而不是拒绝重复名称。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ConfigRegistry()` | — |
| 属性 | `int Count { get; }` | 获取已注册的配置表数量。 |
| 方法 | `bool HasTable(string name)` | 检查指定名称的配置表是否已注册。 返回：如果配置表已注册则返回 true，否则返回 false。 |
| 方法 | `bool RemoveTable(string name)` | 从注册表中移除指定名称的配置表。 返回：如果配置表存在并被成功移除则返回 true，否则返回 false。 |
| 方法 | `bool TryGetTable(string name, out IConfigTable? table)` | 尝试根据名称获取原始配置表。 返回：如果找到指定名称的配置表则返回 true，否则返回 false。 |
| 方法 | `bool TryGetTable<TKey, TValue>(string name, out IConfigTable<TKey, TValue>? table)` | 尝试根据名称获取配置表，操作失败时不会抛出异常。 返回：如果找到指定名称且类型匹配的配置表则返回 true，否则返回 false。 |
| 方法 | `IConfigTable<TKey, TValue> GetTable<TKey, TValue>(string name)` | 根据名称获取已注册的配置表，并进行类型验证。 返回：返回类型匹配的配置表实例。 |
| 方法 | `IReadOnlyCollection<string> GetTableNames()` | 获取所有已注册配置表的名称集合，按字典序排序。 返回：返回只读的配置表名称集合。 |
| 方法 | `void Clear()` | 清空注册表中的所有配置表。 |
| 方法 | `void RegisterTable<TKey, TValue>(string name, IConfigTable<TKey, TValue> table)` | 注册一个配置表到注册表中。 如果同名的配置表已存在，则会覆盖原有注册以支持热重载。 |

### `InMemoryConfigTable<TKey, TValue>` {#type-gframework-game-config-inmemoryconfigtable-2}

`public sealed class InMemoryConfigTable<TKey, TValue>`

基于内存字典的只读配置表实现。 该实现用于 Runtime MVP 阶段，为加载器和注册表提供稳定的只读查询对象。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemoryConfigTable(IEnumerable<TValue> values, Func<TValue, TKey> keySelector, IEqualityComparer<TKey>? comparer)` | 使用配置项序列和主键选择器创建内存配置表。 |
| 属性 | `int Count { get; }` | 获取配置表中配置项的数量。 |
| 属性 | `Type KeyType { get; }` | 获取配置表的主键类型。 |
| 属性 | `Type ValueType { get; }` | 获取配置表的值类型。 |
| 方法 | `bool ContainsKey(TKey key)` | 检查指定主键的配置项是否存在于配置表中。 返回：如果配置项已存在则返回 true，否则返回 false。 |
| 方法 | `bool TryGet(TKey key, out TValue? value)` | 尝试根据主键获取配置项的值，操作失败时不会抛出异常。 返回：如果找到指定主键的配置项则返回 true，否则返回 false。 |
| 方法 | `IReadOnlyCollection<TValue> All()` | 获取配置表中所有配置项的集合。 返回：返回所有配置项值的只读集合。 |
| 方法 | `TValue Get(TKey key)` | 根据主键获取配置项的值。 返回：返回对应主键的配置项值。 |

## `GFramework.Game.Content` {#ns-gframework-game-content}

### `ContentCatalog` {#type-gframework-game-content-contentcatalog}

`public sealed class ContentCatalog`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ContentSnapshot Snapshot { get; }` | — |
| 属性 | `IReadOnlyCollection<string> TableNames { get; }` | — |
| 属性 | `IReadOnlyList<ContentPack> Packages { get; }` | — |
| 方法 | `bool Contains(ContentReference reference)` | — |
| 方法 | `ContentSource? GetFieldSource(ContentReference reference, string fieldPath)` | — |
| 方法 | `IConfigTable<ContentId, T> GetTable<T>(string tableName)` | — |
| 方法 | `IReadOnlyList<ContentSource> GetSources(ContentReference reference)` | — |

### `ContentLoadPlan` {#type-gframework-game-content-contentloadplan}

`public sealed class ContentLoadPlan`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ContentSnapshot Snapshot { get; }` | — |
| 属性 | `IReadOnlyList<ContentPack> Packages { get; }` | — |

### `ContentPack` {#type-gframework-game-content-contentpack}

`public sealed class ContentPack`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentPack(string rootPath, ContentPackManifest manifest, string fingerprint)` | — |
| 属性 | `bool IsFingerprintComputed { get; }` | — |
| 属性 | `ContentPackManifest Manifest { get; }` | — |
| 属性 | `string Fingerprint { get; }` | — |
| 属性 | `string RootPath { get; }` | — |
| 方法 | `string GetFilePath(string relativePath)` | — |
| 方法 | `Task<string> ReadTextAsync(string relativePath, CancellationToken cancellationToken)` | — |
| 方法 | `void ValidateRelativePath(string relativePath)` | — |
| 字段 | `const string DeferredFingerprint` | 标记发现阶段因内容包处于禁用状态而跳过指纹计算的占位值； 该值永远不会通过加载期与代码模组宿主（`GameModHost`）的完整性校验。 |

### `ContentPackDiscovery` {#type-gframework-game-content-contentpackdiscovery}

`public sealed class ContentPackDiscovery`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentPackDiscovery()` | 使用默认策略创建内容包发现器（对全部已发现内容包计算指纹，并对超过默认阈值的 `.pck` 归档启用有界采样）。 |
| 构造函数 | `ContentPackDiscovery(ContentPackDiscoveryOptions? options)` | 使用指定发现策略创建内容包发现器。 |
| 方法 | `ContentPackDiscovery WithEntitlementFilter(Func<string, bool>? entitlementPredicate)` | 使用权益判定谓词创建内容包发现器（未获授权的内容包将在发现阶段被过滤并跳过文件哈希）。 返回：配置了权益过滤策略的内容包发现器实例。 |
| 方法 | `Task<IReadOnlyList<ContentPack>> DiscoverAsync(IEnumerable<string> roots, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `ContentPackDiscoveryOptions` {#type-gframework-game-content-contentpackdiscoveryoptions}

`public sealed class ContentPackDiscoveryOptions`

控制内容包发现阶段的指纹计算策略，允许跳过禁用包哈希并对超大不透明资源归档采用有界采样指纹。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentPackDiscoveryOptions()` | — |
| 属性 | `Func<string, bool>? EntitlementPredicate { get; init; }` | 获取或设置可选的内容包权益判定谓词（输入规范化内容包 ID，返回当前宿主/账号是否拥有加载权益）。 当谓词返回 `false` 时，发现阶段将跳过该内容包的文件哈希与结果收录。 |
| 属性 | `IReadOnlyCollection<string>? EnabledPackIds { get; init; }` | 获取或设置需要在发现阶段计算指纹的已启用内容包 ID 集合； 为 `null` 时对所有发现到的内容包计算指纹。 指定该集合后，未包含在内的禁用包仍会验证清单结构，但跳过文件哈希并标记为延迟指纹（`ContentPack.DeferredFingerprint`）。 |
| 属性 | `long MaxFullHashResourcePackBytes { get; init; }` | 获取或设置不透明 `.pck` 资源归档在发现阶段执行全量字节哈希的大小上限（字节）。 超过该阈值的 `.pck` 文件改为计算确定性的头部/中部/尾部有界采样指纹，避免重复读取超大资源归档； 非 `.pck` 文件（如清单、YAML 配置与托管程序集 DLL）始终执行 100% 全量字节哈希。 设为 `long.MaxValue` 可强制全量哈希所有 `.pck` 文件。 |
| 字段 | `const long DefaultMaxFullHashResourcePackBytes` | 默认对不透明 `.pck` 资源归档执行全量字节哈希的最大文件字节数（16 MiB）。 |

### `ContentPackResolver` {#type-gframework-game-content-contentpackresolver}

`public static class ContentPackResolver`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ContentLoadPlan Resolve(IEnumerable<ContentPack> packages, ContentPackProfile profile, ContentHostCompatibility host)` | — |
| 方法 | `ContentLoadPlan Resolve(IEnumerable<ContentPack> packages, ContentPackProfile profile, ContentHostCompatibility host, Func<string, bool>? entitlementPredicate)` | — |

### `ContentVersionRules` {#type-gframework-game-content-contentversionrules}

`public static class ContentVersionRules`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool Contains(string version, ContentVersionRange range)` | — |
| 方法 | `Version Parse(string value)` | — |
| 方法 | `void Validate(ContentVersionRange range)` | — |

### `IContentPackSource` {#type-gframework-game-content-icontentpacksource}

`public interface IContentPackSource`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task<IReadOnlyList<ContentPack>> DiscoverAsync(IEnumerable<string> roots, CancellationToken cancellationToken)` | — |

### `PeerContentCompatibilityReport` {#type-gframework-game-content-peercontentcompatibilityreport}

`public sealed class PeerContentCompatibilityReport`

描述单个远端对等端相对房主内容加载计划（`ContentLoadPlan`）的兼容性诊断报告。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerContentCompatibilityReport(string PeerId, bool IsCompatible, IReadOnlyList<string> MissingPackIds, IReadOnlyList<string> UnexpectedPackIds, IReadOnlyList<string> VersionMismatches, IReadOnlyList<string> FingerprintMismatches, IReadOnlyList<string> OrderMismatches)` | 描述单个远端对等端相对房主内容加载计划（`ContentLoadPlan`）的兼容性诊断报告。 |
| 属性 | `bool IsCompatible { get; init; }` | 是否与房主内容计划在集合、顺序、版本与指纹上完全兼容。 |
| 属性 | `IReadOnlyList<string> FingerprintMismatches { get; init; }` | 指纹不一致或未完成指纹校验的内容包 ID 列表。 |
| 属性 | `IReadOnlyList<string> MissingPackIds { get; init; }` | 对等端缺失的必需内容包 ID 列表。 |
| 属性 | `IReadOnlyList<string> OrderMismatches { get; init; }` | 相对房主加载顺序存在次序偏差的内容包 ID 列表。 |
| 属性 | `IReadOnlyList<string> UnexpectedPackIds { get; init; }` | 对等端额外声明但房主未启用的内容包 ID 列表。 |
| 属性 | `IReadOnlyList<string> VersionMismatches { get; init; }` | 版本号不匹配的内容包 ID 列表。 |
| 属性 | `string PeerId { get; init; }` | 远端对等端标识。 |

### `PeerContentPackEntry` {#type-gframework-game-content-peercontentpackentry}

`public sealed class PeerContentPackEntry`

描述远端对等端声明的单个内容包条目（包 ID、版本号与文件指纹），供联机握手期一致性核验。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerContentPackEntry(string PackId, string Version, string Fingerprint)` | 描述远端对等端声明的单个内容包条目（包 ID、版本号与文件指纹），供联机握手期一致性核验。 |
| 属性 | `string Fingerprint { get; init; }` | 内容包文件快照指纹（可为空串表示未提供）。 |
| 属性 | `string PackId { get; init; }` | 规范化内容包标识。 |
| 属性 | `string Version { get; init; }` | 内容包语义版本号。 |

### `PeerContentPackLedger` {#type-gframework-game-content-peercontentpackledger}

`public sealed class PeerContentPackLedger`

联机房主/对等端内容包账本： 跟踪各已连接对等端声明的已启用内容包集合，对比房主权威 `ContentLoadPlan` 输出结构化差异报告， 并可计算全员共同拥有的内容包交集，辅助联机大厅内容同步与入房校验。

> 本类型使用内部互斥锁保障并发读写安全；各对等端登记条目严格保留其声明加载顺序以检测加载次序漂移， 差异诊断列表按 `StringComparer.Ordinal` 稳定排序。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PeerContentPackLedger()` | — |
| 属性 | `int PeerCount { get; }` | 获取当前已登记的对等端数量。 |
| 方法 | `bool RemovePeer(string peerId)` | 移除指定对等端的内容包记录（例如断线或退房时）。 返回：存在并移除返回 `true`。 |
| 方法 | `bool TryGetPeerPacks(string peerId, out IReadOnlyList<PeerContentPackEntry> entries)` | 尝试获取指定对等端已登记的内容包列表。 返回：存在记录返回 `true`。 |
| 方法 | `IReadOnlyList<PeerContentCompatibilityReport> EvaluateAllPeers(ContentLoadPlan hostPlan, bool requireExactFingerprint)` | 批量评估当前账本内全部对等端与房主加载计划的兼容性（按对等端 ID 升序排列）。 返回：各对等端兼容性报告列表。 |
| 方法 | `IReadOnlyList<PeerContentPackEntry> FromLoadPlan(ContentLoadPlan plan)` | 从已解析的 `ContentLoadPlan` 构造可供联机握手广播的条目列表。 返回：按加载顺序排列的内容包条目只读列表。 |
| 方法 | `IReadOnlyList<string> ComputeSharedPackIds()` | 计算账本中全部已登记对等端共同声明的内容包 ID 交集（无对等端时返回空列表）。 返回：按字典序升序排列的共享内容包 ID 列表。 |
| 方法 | `PeerContentCompatibilityReport EvaluatePeerCompatibility(string peerId, ContentLoadPlan hostPlan, bool requireExactFingerprint)` | 评估指定对等端与房主权威 `ContentLoadPlan` 的兼容性。 返回：结构化兼容性诊断报告。 |
| 方法 | `void Clear()` | 清空全部对等端记录。 |
| 方法 | `void RecordPeer(string peerId, IEnumerable<PeerContentPackEntry> entries)` | 登记或覆盖指定对等端声明的内容包清单。 |

## `GFramework.Game.Data` {#ns-gframework-game-data}

### `AutoSaveDebounceOptions` {#type-gframework-game-data-autosavedebounceoptions}

`public sealed class AutoSaveDebounceOptions`

配置 `GuardedSaveWorkflow<T1, T2>` 的自动存档防抖与节流窗口参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AutoSaveDebounceOptions(double IdleSeconds, double MinIntervalSeconds, double MaxDirtyAgeSeconds)` | 配置 `GuardedSaveWorkflow<T1, T2>` 的自动存档防抖与节流窗口参数。 |
| 属性 | `double IdleSeconds { get; init; }` | 自最近一次脏标记后需静默等待的秒数（默认 `2.0` 秒），用于在连续编辑或高频战斗期间合并多次变更。 |
| 属性 | `double MaxDirtyAgeSeconds { get; init; }` | 数据处于脏状态的最长等待秒数（默认 `30.0` 秒；设为 `0` 表示不启用强制超时刷盘）， 防止持续高频变更导致自动存档无限期饥饿。 |
| 属性 | `double MinIntervalSeconds { get; init; }` | 相邻两次常规自动存档刷盘之间的最小间隔秒数（默认 `5.0` 秒），用于限制磁盘写入频率。 |
| 方法 | `void Validate(string paramName)` | 校验各项时间参数均为有限非负数。 |

### `ContentSaveIssue` {#type-gframework-game-data-contentsaveissue}

`public sealed class ContentSaveIssue`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentSaveIssue(ContentSaveIssueKind kind, string detail, bool blocking, string? packId, ContentReference? reference)` | — |
| 属性 | `bool Blocking { get; }` | — |
| 属性 | `ContentReference? Reference { get; }` | — |
| 属性 | `ContentSaveIssueKind Kind { get; }` | — |
| 属性 | `string Detail { get; }` | — |
| 属性 | `string? PackId { get; }` | — |

### `ContentSaveIssueKind` {#type-gframework-game-data-contentsaveissuekind}

`public enum ContentSaveIssueKind`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AdditionalPack` | — |
| 字段 | `IncompatiblePack` | — |
| 字段 | `LoadOrderChanged` | — |
| 字段 | `MissingContent` | — |
| 字段 | `MissingMetadata` | — |
| 字段 | `MissingPack` | — |

### `ContentSaveOptions` {#type-gframework-game-data-contentsaveoptions}

`public sealed class ContentSaveOptions`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentSaveOptions()` | — |
| 属性 | `Func<ContentCatalog> CurrentCatalog { get; init; }` | — |
| 属性 | `Func<ContentPackStamp, ContentPackStamp, bool>? IsPackCompatible { get; init; }` | — |
| 属性 | `Func<SaveDocument, ContentSaveReport, CancellationToken, Task<SaveDocument>>? RecoverAsync { get; init; }` | — |
| 属性 | `Func<SaveDocument, IEnumerable<ContentReference>> EnumerateReferences { get; init; }` | — |

### `ContentSaveReport` {#type-gframework-game-data-contentsavereport}

`public sealed class ContentSaveReport`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool HasChanges { get; }` | — |
| 属性 | `bool RequiresRecovery { get; }` | — |
| 属性 | `ContentSnapshot CurrentContent { get; }` | — |
| 属性 | `ContentSnapshot? SavedContent { get; }` | — |
| 属性 | `int Slot { get; }` | — |
| 属性 | `IReadOnlyList<ContentSaveIssue> Issues { get; }` | — |
| 属性 | `string SourceFingerprint { get; }` | — |

### `DataLocation` {#type-gframework-game-data-datalocation}

`public sealed class DataLocation`

不可变的数据位置值对象，描述持久化键、存储介质类别、命名空间与扩展元数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DataLocation(string key, StorageKinds kinds, string? namespace, IReadOnlyDictionary<string, string>? metadata)` | 初始化一个数据位置描述。 |
| 属性 | `IReadOnlyDictionary<string, string>? Metadata { get; }` | 继承自基类或接口文档。 |
| 属性 | `StorageKinds Kinds { get; }` | 继承自基类或接口文档。 |
| 属性 | `string Key { get; }` | 继承自基类或接口文档。 |
| 属性 | `string? Namespace { get; }` | 继承自基类或接口文档。 |

### `DataRepository` {#type-gframework-game-data-datarepository}

`public class DataRepository`

数据仓库类，用于管理游戏数据的存储和读取。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DataRepository(IStorage storage, DataRepositoryOptions? options, Action<object>? publishEvent, ILogger? observerLogger)` | 数据仓库类，用于管理游戏数据的存储和读取。 |
| 方法 | `DataRepository RegisterDataType<T>()` | — |
| 方法 | `Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | 异步删除指定位置的数据 |
| 方法 | `Task SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | 异步批量保存多个数据项 |
| 方法 | `Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | 异步保存数据到指定位置 |
| 方法 | `Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | 检查指定位置的数据是否存在 返回：如果数据存在返回true，否则返回false |
| 方法 | `Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | 异步加载指定位置的数据 返回：加载的数据对象 |

### `DefaultSettingsLocationProvider` {#type-gframework-game-data-defaultsettingslocationprovider}

`public sealed class DefaultSettingsLocationProvider`

基于约定的默认设置位置提供者，消除各游戏重复手写设置分区键映射样板。

> 默认规则会去除设置类型名尾部的 `Settings` 后缀（若剩余名称非空）并转换为小写 `snake_case` （例如 `AudioSettings` → `audio`、`InputBindingsSettings` → `input_bindings`）。 调用方可通过构造函数映射表或 `DefaultSettingsLocationProvider.Register<T>(string)` 显式覆盖特定类型的键名。 该类型线程安全并缓存解析后的 `IDataLocation` 实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DefaultSettingsLocationProvider(IReadOnlyDictionary<Type, string>? overrides, StorageKinds kinds, string? namespaceName)` | 初始化默认设置位置提供者。 |
| 方法 | `DefaultSettingsLocationProvider Register(Type type, string key)` | 为指定运行时类型显式注册持久化键名，覆盖默认约定。 返回：当前提供者实例，支持链式调用。 |
| 方法 | `DefaultSettingsLocationProvider Register<T>(string key)` | 为指定设置类型显式注册持久化键名，覆盖默认约定。 返回：当前提供者实例，支持链式调用。 |
| 方法 | `IDataLocation GetLocation(Type type)` | 继承自基类或接口文档。 |

### `DocumentStorageExtensions` {#type-gframework-game-data-documentstorageextensions}

`public static class DocumentStorageExtensions`

在一个服务容器中复用同一文档存储与按键锁。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IServiceCollection AddDocumentStorage(IServiceCollection services, IStorage storage)` | 为只公开基本存储接口的工厂结果登记同一个存储及其备份能力。释放仍由调用者负责。 返回：原服务集合。 |
| 方法 | `IServiceCollection AddDocumentStorage<TStorage>(IServiceCollection services, TStorage storage)` | 登记唯一的存储实例。实例由调用者持有并在所有文档停止后释放。 返回：原服务集合。 |

### `GuardedDocumentSlot<T>` {#type-gframework-game-data-guardeddocumentslot-1}

`public sealed class GuardedDocumentSlot<T>`

面向单文件版本化文档的有状态守卫槽：在 `VersionedDocumentStore<T>` 之上追踪最近一次观察到的 `DocumentLoadResult<T>` 指纹，统一串联安全读取、指纹守卫写入与指纹守卫删除。

> 适用于在宿主线程串行管理单个进度或断点文档的场景；保存或删除成功后自动刷新当前观察指纹， 拒绝覆写未成功加载、未确认恢复或已被外部并发修改的文档。 调用方保留底层存储的所有权，本类 `GuardedDocumentSlot<T>.Dispose()` 仅释放内部 `VersionedDocumentStore<T>`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GuardedDocumentSlot(IStorage storage, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | 使用存储实例、文档键与显式文本序列化/解析委托初始化单文件守卫槽。 |
| 构造函数 | `GuardedDocumentSlot(IStorageBackup backup, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | 使用 `IStorageBackup` 与零 UTF-16 中转的 UTF-8 `ReadOnlyMemory<T>` 编解码委托初始化单文件守卫槽。 |
| 构造函数 | `GuardedDocumentSlot(VersionedDocumentStore<T> store)` | 面向单文件版本化文档的有状态守卫槽：在 `VersionedDocumentStore<T>` 之上追踪最近一次观察到的 `DocumentLoadResult<T>` 指纹，统一串联安全读取、指纹守卫写入与指纹守卫删除。 |
| 属性 | `bool AllowLossyAutoMigration { get; set; }` | 获取或设置是否允许自动执行包含有损步骤（`SaveMigrationStep.IsLossy`）或降级步骤的迁移路径（默认 `false`）。 |
| 属性 | `bool OffloadSerialization { get; set; }` | 获取或设置是否在后台线程池执行序列化委托（透传至底层 `VersionedDocumentStore<T>.OffloadSerialization`）。 |
| 属性 | `DocumentLoadResult<T>? Observed { get; }` | 继承自基类或接口文档。 |
| 属性 | `DocumentLoadStatus Status { get; }` | 继承自基类或接口文档。 |
| 属性 | `int? TargetVersion { get; set; }` | 获取或设置配合 `GuardedDocumentSlot<T>.MigrationGraph` 使用的目标架构版本号。 |
| 属性 | `SaveMigrationGraph? MigrationGraph { get; set; }` | 获取或设置可选的版本迁移有向图（透传至底层 `VersionedDocumentStore<T>.MigrationGraph`）。 |
| 属性 | `string VersionPropertyName { get; set; }` | 获取或设置读取 JSON 文档版本号时优先检查的根属性名。 |
| 属性 | `T? Value { get; }` | 继承自基类或接口文档。 |
| 方法 | `Task<DocumentDeleteResult> DeleteObservedAsync(bool confirmRecovery, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<DocumentSaveResult> SaveAsync(T data, bool confirmRecovery, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |

### `GuardedSaveLoadSnapshot<TProfile, TCheckpoint>` {#type-gframework-game-data-guardedsaveloadsnapshot-2}

`public readonly struct GuardedSaveLoadSnapshot<TProfile, TCheckpoint>`

表示主档案槽与局内断点槽一次联合加载的不可变快照结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GuardedSaveLoadSnapshot(DocumentLoadResult<TProfile> Profile, DocumentLoadResult<TCheckpoint> Checkpoint)` | 表示主档案槽与局内断点槽一次联合加载的不可变快照结果。 |
| 属性 | `DocumentLoadResult<TCheckpoint> Checkpoint { get; init; }` | 局内断点槽的加载结果。 |
| 属性 | `DocumentLoadResult<TProfile> Profile { get; init; }` | 主档案槽的加载结果。 |

### `GuardedSaveWorkflow<TProfile, TCheckpoint>` {#type-gframework-game-data-guardedsaveworkflow-2}

`public sealed class GuardedSaveWorkflow<TProfile, TCheckpoint>`

协调主档案（Profile）与局内断点（Checkpoint）两个 `IGuardedDocumentSlot<T>` 的单文件守卫存档工作流， 统一管理加载、恢复确认状态、受保护保存、代际自动存档合并、防抖节流与高优先级直通刷盘、双阶段结算与断点清理， 避免游戏侧重复编排双槽状态机。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GuardedSaveWorkflow(GuardedDocumentSlot<TProfile> profileSlot, GuardedDocumentSlot<TCheckpoint> checkpointSlot, bool ownsSlots)` | 使用具体 `GuardedDocumentSlot<T>` 实例初始化单文件守卫存档工作流（保留 `v4.0.0` 二进制与源码签名兼容）。 |
| 构造函数 | `GuardedSaveWorkflow(IGuardedDocumentSlot<TProfile> profileSlot, IGuardedDocumentSlot<TCheckpoint> checkpointSlot, AutoSaveDebounceOptions? debounceOptions, Func<bool>? canSavePredicate, bool ownsSlots)` | 使用守卫槽位、可选自动存档防抖配置与可选保存门控谓词初始化单文件守卫存档工作流。 |
| 构造函数 | `GuardedSaveWorkflow(IGuardedDocumentSlot<TProfile> profileSlot, IGuardedDocumentSlot<TCheckpoint> checkpointSlot, bool ownsSlots)` | 协调主档案（Profile）与局内断点（Checkpoint）两个 `IGuardedDocumentSlot<T>` 的单文件守卫存档工作流， 统一管理加载、恢复确认状态、受保护保存、代际自动存档合并、防抖节流与高优先级直通刷盘、双阶段结算与断点清理， 避免游戏侧重复编排双槽状态机。 |
| 属性 | `AutoSaveDebounceOptions? AutoSaveDebounce { get; set; }` | 获取或设置可选的自动存档防抖与节流参数；为 `null` 时禁用防抖延迟。 |
| 属性 | `bool AnyRequiresRecovery { get; }` | 获取主档案或断点中是否任一项需要玩家确认恢复。 |
| 属性 | `bool CheckpointRequiresRecovery { get; }` | 获取局内断点槽是否处于损坏或不兼容版本、需要玩家确认恢复的状态。 |
| 属性 | `bool HasPendingCheckpointCleanup { get; }` | 获取上一轮双阶段结算是否因主档案已提交但断点清理未完成而仍存在待重试的断点清理。 |
| 属性 | `bool HasValidCheckpoint { get; }` | 获取当前是否存在有效的局内断点文档。 |
| 属性 | `bool IsAutoSaveDirty { get; }` | 获取当前是否存在尚未刷盘的自动存档脏标记。 |
| 属性 | `bool ProfileRequiresRecovery { get; }` | 获取主档案槽是否处于损坏或不兼容版本、需要玩家确认恢复的状态。 |
| 属性 | `Func<bool>? CanSavePredicate { get; set; }` | 获取或设置可选的保存允许谓词；返回 `false` 时阻止自动存档刷盘并保留脏标记等待条件恢复。 |
| 属性 | `GuardedDocumentSlot<TCheckpoint> CheckpointSlot { get; }` | 获取底层具体 `GuardedDocumentSlot<T>` 类型的局内断点守卫槽（保留 `v4.0.0` 源码与二进制属性签名兼容）。 |
| 属性 | `GuardedDocumentSlot<TProfile> ProfileSlot { get; }` | 获取底层具体 `GuardedDocumentSlot<T>` 类型的主档案守卫槽（保留 `v4.0.0` 源码与二进制属性签名兼容）。 |
| 属性 | `IGuardedDocumentSlot<TCheckpoint> CheckpointDocumentSlot { get; }` | 获取底层抽象接口类型的局内断点守卫槽，支持任意 `IGuardedDocumentSlot<T>` 实现。 |
| 属性 | `IGuardedDocumentSlot<TProfile> ProfileDocumentSlot { get; }` | 获取底层抽象接口类型的主档案守卫槽，支持任意 `IGuardedDocumentSlot<T>` 实现。 |
| 属性 | `long CheckpointGeneration { get; }` | 获取当前局内断点会话代际编号；每次调用 `GuardedSaveWorkflow<T1, T2>.BeginSessionAsync(CancellationToken)`、`GuardedSaveWorkflow<T1, T2>.ClearCheckpointAsync(bool, CancellationToken)` 或 `GuardedSaveWorkflow<T1, T2>.SettleAsync(T, bool, bool, CancellationToken)` 都会递增，使旧局内仍在队列中的自动存档自动失效。 |
| 属性 | `long LastFlushedAutoSaveRevision { get; }` | 获取最近一次已成功落盘的自动存档修订号；尚未成功落盘时为 `0`。 |
| 属性 | `Task PendingAutoSaveTask { get; }` | 获取当前在途自动存档队列的异步任务，供切场景或宿主退出前等待落盘完成。 |
| 属性 | `TCheckpoint? Checkpoint { get; }` | 获取最近一次有效加载或保存的局内断点实例。 |
| 属性 | `TProfile? Profile { get; }` | 获取最近一次有效加载或保存的主档案实例。 |
| 方法 | `bool ShouldFlushAutoSave(double deltaSeconds)` | 按确定性时间步长推进防抖计时器并判断是否满足自动存档刷盘条件（不消耗脏标记，便于纯判定与测试）。 返回：满足刷盘条件返回 `true`。 |
| 方法 | `bool TryEnqueueAutoSave(TCheckpoint checkpoint, long revision, out Task autoSaveTask, bool highPriority, Action<DocumentSaveResult>? onCompleted)` | 尝试以显式修订号与优先级策略入队自动存档： 修订号与最近已成功落盘版本一致时短路跳过；`highPriority` 为 `true` 时绕过全部防抖时间窗立即刷盘； 常规请求受 `GuardedSaveWorkflow<T1, T2>.AutoSaveDebounce` 最小间隔约束且统一受 `GuardedSaveWorkflow<T1, T2>.CanSavePredicate` 门控。 返回：成功入队返回 `true`；被短路、节流或谓词门控阻止时返回 `false`。 |
| 方法 | `bool TryFlushAutoSaveImmediate(Func<TCheckpoint> snapshotFactory, out Task autoSaveTask, long? revision, Action<DocumentSaveResult>? onCompleted)` | 执行高优先级立即刷盘：绕过防抖空闲与最小间隔限制，但仍遵循修订号短路、会话代际隔离与 `GuardedSaveWorkflow<T1, T2>.CanSavePredicate` 门控。 返回：成功入队返回 `true`；被修订号短路、代际切换或谓词门控阻止时返回 `false`。 |
| 方法 | `bool TryStepAutoSave(double deltaSeconds, Func<TCheckpoint> snapshotFactory, out Task autoSaveTask, Action<DocumentSaveResult>? onCompleted)` | 按确定性时间步长推进防抖策略并在满足条件时构造快照并入队自动存档； 若修订号未变化、尚在防抖窗口内、快照构造期间会话代际发生切换或 `GuardedSaveWorkflow<T1, T2>.CanSavePredicate` 返回 `false`， 则不触发写盘并将 `autoSaveTask` 置为 `Task.CompletedTask`。 返回：成功触发刷盘返回 `true`；未触发返回 `false`。 |
| 方法 | `Task EnqueueAutoSave(TCheckpoint checkpoint, Action<DocumentSaveResult>? onCompleted)` | 将局内断点加入代际合并自动存档队列；若当前已有在途写入则仅保留最新待写入快照， 且当会话代际变化（如已开新局或已进入结算）时自动跳过过期快照，不覆盖新局数据。 返回：表示当前自动存档排空批次的任务。 |
| 方法 | `Task<DocumentDeleteResult> ClearCheckpointAsync(bool confirmRecovery, CancellationToken cancellationToken)` | 在确认断点指纹未发生外部变更后安全删除当前局内断点；若断点本身已缺失则视为成功无操作。 返回：删除结果。 |
| 方法 | `Task<DocumentDeleteResult> RetryPendingCheckpointCleanupAsync(bool confirmRecovery, CancellationToken cancellationToken)` | 仅当待清理结算记录绑定的会话代际、断点写入版本与观察指纹仍与当前状态一致时，安全重试该次结算遗留的断点清理； 若已开启新会话或写入了新断点（即便内容指纹相同），则返回冲突而不删除未结算的新进度。 返回：重试删除结果。 |
| 方法 | `Task<DocumentSaveResult> SaveCheckpointAsync(TCheckpoint checkpoint, bool confirmRecovery, CancellationToken cancellationToken)` | 依据局内断点槽最近一次观察到的指纹执行受保护保存，并与后台自动存档队列串行化，避免并发写入交错破坏槽位状态。 返回：断点保存结果。 |
| 方法 | `Task<DocumentSaveResult> SaveProfileAsync(TProfile profile, bool confirmRecovery, CancellationToken cancellationToken)` | 依据主档案槽最近一次观察到的指纹执行受保护保存。 返回：主档案保存结果。 |
| 方法 | `Task<GuardedSaveLoadSnapshot<TProfile, TCheckpoint>> LoadAllAsync(CancellationToken cancellationToken)` | 顺序读取并刷新主档案槽与局内断点槽的当前状态与指纹。 返回：包含两个槽位完整加载结果的快照。 |
| 方法 | `Task<GuardedSettlementResult> SettleAsync(TProfile profile, bool clearCheckpoint, bool confirmRecovery, CancellationToken cancellationToken)` | 执行双阶段安全结算：先递增断点代际并等待在途自动存档结束，第一阶段持久化主档案； 仅在主档案保存成功后，第二阶段再按需清理局内断点。若清理失败则标记 `GuardedSaveWorkflow<T1, T2>.HasPendingCheckpointCleanup` 供调用方安全重试。 返回：包含主档案保存结果与可选断点清理结果的双阶段结算结果。 |
| 方法 | `Task<long> BeginSessionAsync(CancellationToken cancellationToken)` | 开启新的一局存档会话：递增断点代际、丢弃尚未执行的旧局自动存档队列并等待在途写入结束。 返回：新的断点会话代际编号。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void MarkAutoSaveDirty(bool highPriority)` | 使用内部递增修订号标记局内断点已变更。 |
| 方法 | `void MarkAutoSaveDirty(long revision, bool highPriority)` | 使用显式状态修订号标记局内断点已变更；若修订号与最近一次已成功落盘修订号一致则自动短路，不触发重复写盘。 |

### `GuardedSettlementResult` {#type-gframework-game-data-guardedsettlementresult}

`public sealed class GuardedSettlementResult`

双阶段结算（先提交主档案，再按需清理局内断点）的结构化结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GuardedSettlementResult(DocumentSaveResult ProfileSaveResult, DocumentDeleteResult? CheckpointDeleteResult)` | 双阶段结算（先提交主档案，再按需清理局内断点）的结构化结果。 |
| 属性 | `bool FullySettled { get; }` | 获取全部请求阶段（含可选断点清理）是否均已完成。 |
| 属性 | `bool ProfileSaved { get; }` | 获取主档案保存是否成功。 |
| 属性 | `DocumentDeleteResult? CheckpointDeleteResult { get; init; }` | 第二阶段局内断点的清理结果；未请求清理或第一阶段失败时为 `null`。 |
| 属性 | `DocumentSaveResult ProfileSaveResult { get; init; }` | 第一阶段主档案的受保护保存结果。 |

### `IGuardedDocumentSlot<T>` {#type-gframework-game-data-iguardeddocumentslot-1}

`public interface IGuardedDocumentSlot<T>`

定义单文件版本化文档有状态守卫槽的抽象契约，用于解耦 `GuardedSaveWorkflow<T1, T2>` 与具体存储实现，便于测试替身、自定义装饰器或不同序列化管线的注入。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `DocumentLoadResult<T>? Observed { get; }` | 获取最近一次完整观察到的加载结果（含状态、指纹与错误详情）。 |
| 属性 | `DocumentLoadStatus Status { get; }` | 获取最近一次观察到的文档加载状态；尚未调用 `IGuardedDocumentSlot<T>.LoadAsync(CancellationToken)` 前返回 `DocumentLoadStatus.ReadFailed`。 |
| 属性 | `T? Value { get; }` | 获取最近一次有效加载或保存的文档实例；无效或缺失时为 `null`。 |
| 方法 | `Task<DocumentDeleteResult> DeleteObservedAsync(bool confirmRecovery, CancellationToken cancellationToken)` | 在确认磁盘内容指纹与最近一次观察完全一致后删除文档，并将槽位重置为 `DocumentLoadStatus.Missing`。 返回：删除结果。 |
| 方法 | `Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken)` | 异步读取并刷新当前观察状态与指纹。 返回：完整加载结果。 |
| 方法 | `Task<DocumentSaveResult> SaveAsync(T data, bool confirmRecovery, CancellationToken cancellationToken)` | 依据最近一次观察到的文档指纹执行受保护保存，成功后同步更新当前观察值与指纹。 返回：保存结果。 |

### `ISaveDocumentCodec` {#type-gframework-game-data-isavedocumentcodec}

`public interface ISaveDocumentCodec`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `JsonObject SerializeData<T>(T data)` | — |
| 方法 | `SaveDocument Decode(StorageSnapshot snapshot)` | — |
| 方法 | `StorageSnapshot Encode(SaveDocument document)` | — |
| 方法 | `T DeserializeData<T>(JsonObject data)` | — |

### `JsonSaveDocumentCodec` {#type-gframework-game-data-jsonsavedocumentcodec}

`public sealed class JsonSaveDocumentCodec`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `JsonSaveDocumentCodec()` | — |
| 构造函数 | `JsonSaveDocumentCodec(IJsonTypeInfoResolver typeInfoResolver)` | — |
| 构造函数 | `JsonSaveDocumentCodec(JsonSerializerOptions options)` | — |
| 属性 | `JsonSerializerOptions PayloadOptions { get; }` | — |
| 方法 | `JsonObject SerializeData<T>(T data)` | 继承自基类或接口文档。 |
| 方法 | `JsonSaveDocumentCodec Create(IJsonTypeInfoResolver typeInfoResolver)` | — |
| 方法 | `JsonSaveDocumentCodec Create(JsonSerializerOptions options)` | — |
| 方法 | `SaveDocument Decode(StorageSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `StorageSnapshot Encode(SaveDocument document)` | 继承自基类或接口文档。 |
| 方法 | `T DeserializeData<T>(JsonObject data)` | 继承自基类或接口文档。 |

### `ModSavePolicy` {#type-gframework-game-data-modsavepolicy}

`public sealed class ModSavePolicy`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ModSavePolicy(string modId, int currentVersion, SaveMigrationGraph? migrations)` | — |
| 属性 | `int CurrentVersion { get; }` | — |
| 属性 | `IReadOnlyList<int>? VersionPath { get; init; }` | — |
| 属性 | `SaveMigrationGraph Migrations { get; }` | — |
| 属性 | `string ModId { get; }` | — |

### `ModSaveScope` {#type-gframework-game-data-modsavescope}

`public sealed class ModSaveScope`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `T? Read<T>()` | — |
| 方法 | `void Write<T>(T data)` | — |

### `ModSaveSession` {#type-gframework-game-data-modsavesession}

`public sealed class ModSaveSession`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ModSaveScope ForMod(string modId)` | — |

### `PreparedSave<TSaveData>` {#type-gframework-game-data-preparedsave-1}

`public sealed class PreparedSave<TSaveData>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool RequiresCommit { get; }` | — |
| 属性 | `bool RequiresConfirmation { get; }` | — |
| 属性 | `ContentSnapshot? SavedContent { get; }` | — |
| 属性 | `int Slot { get; }` | — |
| 属性 | `IReadOnlyList<ContentSaveIssue> Issues { get; }` | — |
| 属性 | `IReadOnlyList<SaveMigrationStep> MigrationPath { get; }` | — |
| 属性 | `ModSaveSession ModState { get; }` | — |
| 属性 | `SaveDocument Document { get; }` | — |
| 属性 | `string SourceFingerprint { get; }` | — |
| 属性 | `TSaveData Data { get; }` | — |

### `SaveCatalogSlotLoadResult<TEntry, TPayload>` {#type-gframework-game-data-savecatalogslotloadresult-2}

`public sealed class SaveCatalogSlotLoadResult<TEntry, TPayload>`

单个多槽位存档读取结果（隔离单个损坏或过期槽位，不阻断其他健康槽位）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveCatalogSlotLoadResult(SaveCatalogSlotStatus Status, TEntry? Entry, TPayload? Payload)` | 单个多槽位存档读取结果（隔离单个损坏或过期槽位，不阻断其他健康槽位）。 |
| 属性 | `SaveCatalogSlotStatus Status { get; init; }` | 该槽位的加载状态。 |
| 属性 | `TEntry? Entry { get; init; }` | 匹配的目录条目（目录缺失时为 `null`）。 |
| 属性 | `TPayload? Payload { get; init; }` | 加载成功时的槽位载荷（失败或缺失时为 `null`）。 |

### `SaveCatalogSlotStatus` {#type-gframework-game-data-savecatalogslotstatus}

`public enum SaveCatalogSlotStatus`

多槽位存档目录中单个槽位载荷的健康与加载状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Corrupt` | 槽位载荷损坏或读取失败。 |
| 字段 | `IncompatibleVersion` | 槽位载荷版本不兼容或已过期。 |
| 字段 | `Missing` | 槽位在目录中不存在或底层载荷文件缺失。 |
| 字段 | `Valid` | 槽位载荷有效且解析成功。 |

### `SaveCatalogStore<TEntry, TPayload>` {#type-gframework-game-data-savecatalogstore-2}

`public sealed class SaveCatalogStore<TEntry, TPayload>`

通用多槽位存档目录与独立槽位载荷协调器： 基于 `GuardedDocumentSlot<T>` 管理一份目录索引文档与多份独立槽位载荷文档， 写入时先落盘载荷再更新目录，删除时先持久化目录再清理载荷，避免出现指向缺失载荷的悬空目录项。

> 线程安全契约：约定在宿主串行流程（如主线程存档协调器）调用；底层文档写入由 `VersionedDocumentStore<T>` 按键串行保护。 调用方保留底层 `IStorage` 的所有权，`SaveCatalogStore<T1, T2>.Dispose()` 仅释放内部目录文档槽。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveCatalogStore(IStorage storage, string catalogKey, Func<IReadOnlyList<TEntry>, string> serializeCatalog, Func<string, DocumentParseResult<List<TEntry>>> parseCatalog, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, string> serializePayload, Func<string, DocumentParseResult<TPayload>> parsePayload, ILogger? logger)` | 使用共享存储、目录文档键以及目录/载荷编解码委托初始化多槽位存档目录存储器。 |
| 属性 | `bool OffloadSerialization { get; set; }` | 获取或设置是否在后台线程池执行目录索引与各槽位载荷的序列化委托，避免大体积存档阻塞渲染或 UI 线程（默认 `false`）。 |
| 属性 | `DocumentLoadStatus CatalogStatus { get; }` | 获取目录文档槽最近一次加载状态。 |
| 属性 | `IReadOnlyList<TEntry> Entries { get; }` | 获取当前内存缓存的目录条目只读视图。 |
| 方法 | `Task<bool> DeleteSlotAsync(string slotId, bool confirmRecovery, CancellationToken cancellationToken)` | 安全删除指定槽位：先持久化移除该槽位后的目录索引，再清理底层载荷文件； 若目录更新失败或发生取消/异常，则还原内存条目并保留底层载荷文件。 返回：成功移除并持久化目录返回 `true`。 |
| 方法 | `Task<bool> SaveSlotAsync(TEntry entry, TPayload payload, bool confirmRecovery, CancellationToken cancellationToken)` | 写入或覆盖指定槽位：首次操作前自动加载已有目录以防覆盖其他槽位，强制槽位标识与载荷存储键一对一归属， 先原子持久化独立载荷文档，再更新并持久化目录索引；若目录落盘失败或被取消/抛异常，则回滚内存目录并尽力恢复原载荷快照。 返回：载荷与目录均持久化成功返回 `true`。 |
| 方法 | `Task<DocumentLoadStatus> LoadCatalogAsync(CancellationToken cancellationToken)` | 从底层存储加载或刷新多槽位目录索引。 返回：目录文档加载状态。 |
| 方法 | `Task<IReadOnlyDictionary<string, SaveCatalogSlotStatus>> InspectAllSlotsAsync(CancellationToken cancellationToken)` | 批量巡检目录内所有槽位的载荷健康状态。 返回：以槽位标识为键、健康状态为值的只读字典。 |
| 方法 | `Task<SaveCatalogSlotLoadResult<TEntry, TPayload>> LoadSlotAsync(string slotId, CancellationToken cancellationToken)` | 按槽位标识加载并校验独立载荷文档，隔离损坏与过期版本而不抛出异常。 返回：包含槽位状态、目录条目与载荷的结构化结果。 |
| 方法 | `TEntry? FindEntry(string slotId)` | 按槽位标识查找当前目录条目（忽略大小写）。 返回：匹配的目录条目；未找到返回 `null`。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |

### `SaveCommitResult<TSaveData>` {#type-gframework-game-data-savecommitresult-1}

`public sealed class SaveCommitResult<TSaveData>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `string BackupKey { get; }` | — |
| 属性 | `TSaveData Data { get; }` | — |

### `SaveConfiguration` {#type-gframework-game-data-saveconfiguration}

`public sealed class SaveConfiguration`

存档系统配置

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveConfiguration()` | — |
| 属性 | `string SaveFileName { get; init; }` | 存档文件名 (如 "save.json") |
| 属性 | `string SaveRoot { get; init; }` | 存档根目录 (如 "user://saves") |
| 属性 | `string SaveSlotPrefix { get; init; }` | 存档槽位前缀 (如 "slot_") |

### `SaveDataBlock` {#type-gframework-game-data-savedatablock}

`public sealed class SaveDataBlock`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveDataBlock()` | — |
| 属性 | `int Version { get; set; }` | — |
| 属性 | `JsonObject Data { get; set; }` | — |
| 方法 | `SaveDataBlock Clone()` | — |

### `SaveDocument` {#type-gframework-game-data-savedocument}

`public sealed class SaveDocument`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveDocument()` | — |
| 属性 | `ContentSnapshot? Content { get; set; }` | — |
| 属性 | `IDictionary<string, SaveDataBlock> Mods { get; set; }` | — |
| 属性 | `int FormatVersion { get; set; }` | — |
| 属性 | `SaveDataBlock Game { get; set; }` | — |
| 属性 | `string GameId { get; set; }` | — |
| 方法 | `SaveDocument Clone()` | — |

### `SaveMigrationGraph` {#type-gframework-game-data-savemigrationgraph}

`public sealed class SaveMigrationGraph`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveMigrationGraph(IEnumerable<SaveMigrationStep>? steps)` | — |
| 方法 | `IReadOnlyList<SaveMigrationStep> Plan(int fromVersion, int toVersion, IReadOnlyList<int>? versionPath)` | — |

### `SaveMigrationStep` {#type-gframework-game-data-savemigrationstep}

`public sealed class SaveMigrationStep`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveMigrationStep(int fromVersion, int toVersion, string description, Func<SaveDataBlock, CancellationToken, Task<SaveDataBlock>> convertAsync, bool isLossy)` | — |
| 属性 | `bool IsLossy { get; }` | — |
| 属性 | `int FromVersion { get; }` | — |
| 属性 | `int ToVersion { get; }` | — |
| 属性 | `string Description { get; }` | — |

### `SavePreparationRequiredException<TSaveData>` {#type-gframework-game-data-savepreparationrequiredexception-1}

`public sealed class SavePreparationRequiredException<TSaveData>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SavePreparationRequiredException(PreparedSave<TSaveData> prepared)` | — |
| 属性 | `PreparedSave<TSaveData> Prepared { get; }` | — |

### `SaveRepository<TSaveData>` {#type-gframework-game-data-saverepository-1}

`public sealed class SaveRepository<TSaveData>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveRepository(IStorage storage, SaveConfiguration configuration, SaveRepositoryOptions<TSaveData> options)` | — |
| 方法 | `ModSaveSession CreateModState()` | — |
| 方法 | `Task DeleteAsync(int slot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task SaveAsync(int slot, TSaveData data, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task SaveDocumentAsync(int slot, TSaveData data, ModSaveSession modState, CancellationToken cancellationToken)` | — |
| 方法 | `Task<bool> ExistsAsync(int slot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IReadOnlyList<int>> ListSlotsAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<PreparedSave<TSaveData>> PrepareLoadAsync(int slot, CancellationToken cancellationToken)` | — |
| 方法 | `Task<PreparedSave<TSaveData>> PrepareLoadAsync(int slot, IReadOnlyList<int> versionPath, CancellationToken cancellationToken)` | — |
| 方法 | `Task<SaveCommitResult<TSaveData>> CommitPreparedAsync(int slot, PreparedSave<TSaveData> prepared, CancellationToken cancellationToken)` | — |
| 方法 | `Task<string?> RestoreBackupAsync(int slot, string backupKey, CancellationToken cancellationToken)` | — |
| 方法 | `Task<TSaveData> LoadAsync(int slot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `SaveRepositoryOptions<TSaveData>` {#type-gframework-game-data-saverepositoryoptions-1}

`public sealed class SaveRepositoryOptions<TSaveData>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveRepositoryOptions()` | — |
| 属性 | `Action<TSaveData>? Validate { get; init; }` | — |
| 属性 | `ContentSaveOptions? Content { get; init; }` | — |
| 属性 | `int CurrentVersion { get; init; }` | — |
| 属性 | `IReadOnlyList<ModSavePolicy> ModPolicies { get; init; }` | — |
| 属性 | `ISaveDocumentCodec Codec { get; init; }` | — |
| 属性 | `SaveMigrationGraph Migrations { get; init; }` | — |
| 属性 | `string GameId { get; init; }` | — |

### `UnifiedSettingsDataRepository` {#type-gframework-game-data-unifiedsettingsdatarepository}

`public class UnifiedSettingsDataRepository`

使用单一文件存储所有设置数据的仓库实现。

> 该仓库通过内存缓存聚合所有设置 section，并在公开的保存或删除操作发生时整文件回写。 虽然底层不是“一项一个文件”，但它仍遵循 `DataRepositoryOptions` 定义的统一契约： 启用自动备份时，覆盖写入前会为整个统一文件创建单份备份；批量保存只发出批量事件，不重复发出单项保存事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UnifiedSettingsDataRepository(IStorage storage, IRuntimeTypeSerializer serializer, DataRepositoryOptions? options, string fileName, Action<object>? publishEvent, ILogger? observerLogger)` | 使用单一文件存储所有设置数据的仓库实现。 |
| 属性 | `bool IsReadOnlyLatched { get; }` | 获取当前仓库是否因损坏加载而处于只读保护锁存状态。 |
| 属性 | `Exception? LastLoadFailure { get; }` | 获取触发只读保护锁存时的最近一次加载异常；未触发或已通过 `UnifiedSettingsDataRepository.ClearReadOnlyLatch(bool)` 清除时为 `null`。 |
| 方法 | `string GetUnifiedKey()` | 获取统一文件的存储键名。 返回：完整的存储键名。 |
| 方法 | `Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | 删除指定位置的数据 返回：异步操作任务 |
| 方法 | `Task SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | 批量保存多个数据项到存储 返回：异步操作任务 |
| 方法 | `Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | 异步保存数据到指定位置 返回：异步操作任务 |
| 方法 | `Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | 检查指定位置的数据是否存在 返回：如果数据存在则返回true，否则返回false |
| 方法 | `Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken)` | 加载所有存储的数据项 返回：包含所有数据项的字典，键为数据位置键，值为数据对象 |
| 方法 | `Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | 异步加载指定位置的数据 返回：加载的数据对象 |
| 方法 | `void ClearReadOnlyLatch(bool reloadFromStorage)` | 在仓库内部互斥锁保护下显式解除只读保护锁存，允许后续保存与删除重新落盘。 |
| 方法 | `void Dispose()` | 释放仓库持有的异步互斥信号量。 |
| 方法 | `void Dispose(bool disposing)` | 释放受托管资源。 |
| 方法 | `void RegisterDataType(IDataLocation location, Type type)` | 注册数据类型到类型注册表中 |

### `VersionedDocumentStore` {#type-gframework-game-data-versioneddocumentstore}

`public static class VersionedDocumentStore`

提供创建 `VersionedDocumentStore<T>` 实例的静态工厂方法，避免在泛型类型上声明公共静态成员。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `VersionedDocumentStore<T> CreateFromBackup<T>(IStorageBackup backup, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | 基于 `IStorageBackup` 创建使用文本编解码委托的文档存储实例。 返回：新的 `VersionedDocumentStore<T>` 实例。 |
| 方法 | `VersionedDocumentStore<T> CreateUtf8<T>(IStorage storage, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | 基于 `IStorage` 创建使用 UTF-8 `ReadOnlyMemory<T>` 编解码委托的文档存储实例。 返回：新的 `VersionedDocumentStore<T>` 实例。 |

### `VersionedDocumentStore<T>` {#type-gframework-game-data-versioneddocumentstore-1}

`public sealed class VersionedDocumentStore<T>`

面向单文件版本化文档（如战役进度、指挥官档案、局内断点存档）的轻量原子存储协调器。

> 该类型在调用方提供的 `IStorage`（必须同时实现 `IStorageBackup`）或直接传入的 `IStorageBackup` 之上，使用显式文本或 UTF-8 字节（`ReadOnlyMemory<T>`）序列化/解析委托 （天然支持 `System.Text.Json` 源生成且零反射），统一封装状态区分、可选 `SaveMigrationGraph` 自动迁移、 进程内按键串行化以及基于 SHA-256 指纹的乐观锁确认覆写。 所有共享同一底层存储实例与相同键的 `VersionedDocumentStore<T>` 会自动共享同一把按键串行闸门， 且序列化在加锁与指纹校验前完成，避免序列化期间或同进程多实例并发写导致的覆盖丢失；跨进程协调仍由外层或操作系统文件锁负责。 调用方保留底层存储的所有权；`VersionedDocumentStore<T>.Dispose()` 仅关闭当前协调器实例的访问权限。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `VersionedDocumentStore(IStorage storage, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | 使用文本序列化/解析委托初始化单文件版本化文档存储。 |
| 构造函数 | `VersionedDocumentStore(IStorageBackup backup, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | 使用零 UTF-16 中转的 UTF-8 `ReadOnlyMemory<T>` 编解码委托与 `IStorageBackup` 初始化单文件版本化文档存储。 |
| 属性 | `bool AllowLossyAutoMigration { get; set; }` | 获取或设置是否允许自动执行包含有损步骤（`SaveMigrationStep.IsLossy`）或降级步骤的迁移路径（默认 `false`）。 |
| 属性 | `bool OffloadSerialization { get; set; }` | 获取或设置是否在后台线程池执行序列化委托，避免大体积存档的 JSON 序列化阻塞宿主渲染或 UI 线程（默认 `false`）。 |
| 属性 | `int? TargetVersion { get; set; }` | 获取或设置配合 `VersionedDocumentStore<T>.MigrationGraph` 使用的目标架构版本号； 为 `null` 时自动推断迁移图中声明的最高目标版本。 |
| 属性 | `SaveMigrationGraph? MigrationGraph { get; set; }` | 获取或设置可选的版本迁移有向图；配置后加载旧版本 JSON 文档时将自动规划并执行迁移管线， 返回迁移后解析出的文档对象并保留原磁盘快照指纹以支持后续受保护写回。 |
| 属性 | `string VersionPropertyName { get; set; }` | 获取或设置读取 JSON 文档版本号时优先检查的根属性名（默认 `"version"`，不区分大小写，且默认兼容回退至 `"schemaVersion"`）。 |
| 方法 | `Task<DocumentDeleteResult> DeleteAsync(CancellationToken cancellationToken)` | 异步删除目标文档。 返回：表示删除是否成功及底层 I/O 错误的结果。 |
| 方法 | `Task<DocumentDeleteResult> DeleteGuardedAsync(DocumentLoadResult<T> original, CancellationToken cancellationToken)` | 在确认当前存储中的文档指纹与 `original` 完全一致后，再执行删除操作， 避免误删外部进程或并发写入替换后的较新文档。 返回：指纹一致且删除成功时返回 `Succeeded = true`；指纹已变化或文件已被外部移除时返回 `Succeeded = false, Conflict = true`；发生 I/O 异常时返回对应 `Error`。 |
| 方法 | `Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken)` | 异步读取并解析文档，返回包含完整状态与文件指纹的结果对象。 返回：包含加载状态、业务值（有效时）、SHA-256 指纹与错误详情的结果。 |
| 方法 | `Task<DocumentSaveResult> SaveAsync(T value, string? expectedFingerprint, CancellationToken cancellationToken)` | 异步原子保存文档；当提供 `expectedFingerprint` 时，仅在当前存储快照指纹完全一致时才允许覆盖。 返回：包含保存状态、新指纹或冲突/失败详情的结果。 |
| 方法 | `Task<DocumentSaveResult> SaveGuardedAsync(T value, DocumentLoadResult<T> original, bool confirmRecovery, CancellationToken cancellationToken)` | 按原始加载结果保护写入。缺失文档只允许新建，损坏与不兼容文档必须显式确认。 指纹检查与写入在同一存储实例、同一键的进程内锁中完成，不提供跨进程事务。 返回：保存状态以及可用的新指纹或异常。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |

## `GFramework.Game.Extensions` {#ns-gframework-game-extensions}

### `DataLocationExtensions` {#type-gframework-game-extensions-datalocationextensions}

`public static class DataLocationExtensions`

提供数据位置相关的扩展方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string ToStorageKey(IDataLocation location)` | 将数据位置转换为存储键 返回：格式化的存储键字符串，如果命名空间为空则返回键值，否则返回"命名空间/键值"格式 |

## `GFramework.Game.Input` {#ns-gframework-game-input}

### `InputBindingDraft` {#type-gframework-game-input-inputbindingdraft}

`public sealed class InputBindingDraft`

输入重绑事务草稿：在隔离的沙箱存储上支持多步键位编辑、冲突互换与恢复默认， 仅在显式调用 `InputBindingDraft.Commit()` 时一次性提交至宿主存储；取消时调用 `InputBindingDraft.Rollback()` 即可无副作用丢弃。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputBindingDraft(InputBindingSnapshot defaultSnapshot, InputBindingSnapshot baselineSnapshot, InputRebindOptions? options, Action<InputBindingSnapshot>? commitAction)` | 使用默认基线、当前快照与可选提交回调创建输入绑定草稿。 |
| 属性 | `bool HasPendingChanges { get; }` | 获取一个值，指示草稿相对基线快照是否存在未提交修改。 |
| 方法 | `bool Commit()` | 将草稿当前状态提交到关联的父存储，并推进基线快照使 `InputBindingDraft.HasPendingChanges` 归零。 返回：若存在变更并已提交返回 `true`；无待提交变更时返回 `false`。 |
| 方法 | `InputActionBinding GetBindings(string actionName)` | 获取草稿中指定动作的当前绑定列表。 返回：该动作在草稿中的绑定视图。 |
| 方法 | `InputBindingSnapshot ExportSnapshot()` | 导出草稿当前的完整绑定快照。 返回：当前草稿快照。 |
| 方法 | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 在草稿内尝试为指定动作设置主绑定（遵循作用域、保留键与冲突互换策略）。 返回：重绑结果。 |
| 方法 | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | 导出草稿相对默认基线的差量覆盖表。 返回：仅包含与默认基线不同的动作主绑定。 |
| 方法 | `void ResetAction(string actionName)` | 将草稿中指定动作恢复为默认绑定。 |
| 方法 | `void ResetAll()` | 将草稿中所有动作恢复为默认绑定。 |
| 方法 | `void Rollback()` | 丢弃所有未提交编辑并将草稿还原至基线快照。 |

### `InputBindingStore` {#type-gframework-game-input-inputbindingstore}

`public sealed class InputBindingStore`

提供基于内存快照的默认输入绑定存储实现。

> 该实现聚焦于框架级动作绑定管理语义：默认值恢复、受作用域保护的主绑定替换与冲突互换、 非破坏性局部合并、差量覆盖导出/应用以及变更通知。 它不依赖具体宿主输入事件，适合作为 `Game` 层默认运行时与单元测试基线。 该类型内部使用普通 `Dictionary` / `List` 保存可变状态，不提供额外同步原语。 宿主应在同一输入线程或受控的串行配置阶段访问它；如果存在跨线程读写需求，应由外层协调同步。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputBindingStore(InputBindingSnapshot defaultSnapshot)` | 使用默认快照初始化输入绑定存储。 |
| 构造函数 | `InputBindingStore(InputBindingSnapshot defaultSnapshot, InputRebindOptions? options)` | 使用默认快照与可选的重绑作用域/保留键选项初始化输入绑定存储。 |
| 方法 | `InputActionBinding GetBindings(string actionName)` | 继承自基类或接口文档。 |
| 方法 | `InputBindingDraft CreateDraft()` | 基于当前绑定快照与默认基线创建一份隔离的事务草稿，供设置界面在确认保存前自由编辑或一键回滚。 返回：可独立修改并在确认后提交回本存储的绑定草稿。 |
| 方法 | `InputBindingSnapshot ExportSnapshot()` | 继承自基类或接口文档。 |
| 方法 | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | 继承自基类或接口文档。 |
| 方法 | `void ApplyDraft(InputBindingDraft draft)` | 将指定草稿的当前绑定快照原子应用到本存储（仅在存在差异时触发一次 `InputBindingStore.BindingsChanged`）。 |
| 方法 | `void ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)` | 继承自基类或接口文档。 |
| 方法 | `void ImportSnapshot(InputBindingSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `void MergeSnapshot(InputBindingSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `void ResetAction(string actionName)` | 继承自基类或接口文档。 |
| 方法 | `void ResetAll()` | 继承自基类或接口文档。 |
| 方法 | `void SetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 继承自基类或接口文档。 |
| 事件 | `event EventHandler? BindingsChanged` | 继承自基类或接口文档。 |

### `InputDeviceTracker` {#type-gframework-game-input-inputdevicetracker}

`public sealed class InputDeviceTracker`

提供可由宿主侧更新的默认输入设备跟踪器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputDeviceTracker()` | 初始化输入设备跟踪器。 |
| 属性 | `InputDeviceContext CurrentDevice { get; }` | 继承自基类或接口文档。 |
| 方法 | `void Update(InputDeviceContext context)` | 使用新的宿主设备上下文覆盖当前状态。 |

### `UiInputActionMap` {#type-gframework-game-input-uiinputactionmap}

`public sealed class UiInputActionMap`

提供动作名称到 UI 语义动作的默认映射实现。

> 默认映射只负责桥接现有 `UiInputAction` 语义，并通过字符串别名兼容 Godot 常见 `ui_*` 动作命名。 更复杂的项目级 action map 可以通过自定义实现覆盖该行为。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiInputActionMap()` | — |
| 方法 | `bool TryMap(string actionName, out UiInputAction action)` | 继承自基类或接口文档。 |

### `UiInputDispatcher` {#type-gframework-game-input-uiinputdispatcher}

`public sealed class UiInputDispatcher`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiInputDispatcher(IUiInputActionMap actionMap, IUiService service)` | — |
| 方法 | `Task<bool> DispatchAsync(string actionName, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

## `GFramework.Game.Modding` {#ns-gframework-game-modding}

### `CodeModAdmission` {#type-gframework-game-modding-codemodadmission}

`public sealed class CodeModAdmission`

### `GameModException` {#type-gframework-game-modding-gamemodexception}

`public sealed class GameModException`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GameModException(string packId, string phase, Exception innerException)` | — |
| 属性 | `string PackId { get; }` | — |
| 属性 | `string Phase { get; }` | — |

### `GameModHost` {#type-gframework-game-modding-gamemodhost}

`public sealed class GameModHost`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsStarted { get; }` | — |
| 属性 | `CodeModAdmission Admission { get; }` | — |
| 属性 | `IReadOnlyList<ContentPackStamp> Packages { get; }` | — |
| 方法 | `Task StartAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task StopAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task<GameModHost> PrepareAsync(ContentLoadPlan plan, GameModHostOptions options, CancellationToken cancellationToken)` | — |
| 方法 | `ValueTask DisposeAsync()` | 继承自基类或接口文档。 |

### `GameModHostOptions` {#type-gframework-game-modding-gamemodhostoptions}

`public sealed class GameModHostOptions`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GameModHostOptions()` | — |
| 属性 | `Func<ContentPackStamp, bool>? TrustPolicy { get; init; }` | — |
| 属性 | `Func<IGameModContext, IServiceProvider>? CreateServices { get; init; }` | — |
| 属性 | `IGameDispatcher Dispatcher { get; init; }` | — |
| 属性 | `ILoggerFactory LoggerFactory { get; init; }` | — |
| 属性 | `IReadOnlyList<Assembly> SharedAssemblies { get; init; }` | — |
| 属性 | `IReadOnlyList<IGameModExtension> Extensions { get; init; }` | — |
| 属性 | `IServiceProvider Services { get; init; }` | — |
| 属性 | `string CodeApiVersion { get; init; }` | — |
| 属性 | `string GameId { get; init; }` | — |

## `GFramework.Game.Runtime` {#ns-gframework-game-runtime}

### `GameRuntimeModule` {#type-gframework-game-runtime-gameruntimemodule}

`public sealed class GameRuntimeModule`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GameRuntimeModule(IGameDispatcher dispatcher, Action<IServiceCollection> configure)` | — |
| 方法 | `void ConfigureServices(IServiceCollection services)` | 继承自基类或接口文档。 |

### `GameServiceCollectionExtensions` {#type-gframework-game-runtime-gameservicecollectionextensions}

`public static class GameServiceCollectionExtensions`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IServiceCollection AddGamePause(IServiceCollection services)` | — |
| 方法 | `IServiceCollection AddGameScenes(IServiceCollection services, ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher)` | — |
| 方法 | `IServiceCollection AddGameUi(IServiceCollection services, Action<UiRegistry, IServiceProvider> configureRoutes, IUiHost host, IGameDispatcher dispatcher)` | — |
| 方法 | `IServiceCollection AddGameUi(IServiceCollection services, UiRegistry routes, IUiHost host, IGameDispatcher dispatcher)` | — |
| 方法 | `IServiceCollection AddSceneTransitionCoordinator(IServiceCollection services, ISceneTransitionCurtain? curtain, bool defaultSkipAnimation, IGameDispatcher? dispatcher)` | — |
| 方法 | `IServiceCollection AddSceneTransitionCoordinator(IServiceCollection services, ISceneTransitionCurtain? curtain, bool defaultSkipAnimation, IGameDispatcher? dispatcher, bool pauseDuringTransition, PauseGroup pauseGroup)` | — |

### `InlineGameDispatcher` {#type-gframework-game-runtime-inlinegamedispatcher}

`public sealed class InlineGameDispatcher`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InlineGameDispatcher()` | — |
| 方法 | `Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `SynchronizationContextGameDispatcher` {#type-gframework-game-runtime-synchronizationcontextgamedispatcher}

`public sealed class SynchronizationContextGameDispatcher`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SynchronizationContextGameDispatcher(SynchronizationContext context)` | — |
| 方法 | `Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

## `GFramework.Game.Scene` {#ns-gframework-game-scene}

### `SceneRouter` {#type-gframework-game-scene-scenerouter}

`public sealed class SceneRouter`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SceneRouter(ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher)` | — |
| 构造函数 | `SceneRouter(ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher, ILogger<SceneRouter>? logger)` | — |

### `SceneRouterBase` {#type-gframework-game-scene-scenerouterbase}

`public abstract class SceneRouterBase`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SceneRouterBase(ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher)` | — |
| 构造函数 | `SceneRouterBase(ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher, ILogger? logger)` | — |
| 属性 | `bool IsTransitioning { get; }` | — |
| 属性 | `IEnumerable<ISceneBehavior> Stack { get; }` | — |
| 属性 | `int Count { get; }` | — |
| 属性 | `ISceneBehavior? Current { get; }` | — |
| 属性 | `string? CurrentKey { get; }` | — |
| 方法 | `bool Contains(string sceneKey)` | 继承自基类或接口文档。 |
| 方法 | `Task StopAsync()` | 继承自基类或接口文档。 |
| 方法 | `Task<SceneOperationResult> ClearAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SceneOperationResult> PopAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SceneOperationResult> PushAsync(string sceneKey, ISceneEnterParam? param, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SceneOperationResult> ReplaceAsync(string sceneKey, ISceneEnterParam? param, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `ValueTask DisposeAsync()` | 继承自基类或接口文档。 |
| 方法 | `void AddGuard(IRouteGuard<ISceneBehavior> guard)` | — |
| 方法 | `void RegisterAroundHandler(ISceneAroundTransitionHandler handler, SceneTransitionHandlerOptions? options)` | — |
| 方法 | `void RegisterHandler(ISceneTransitionHandler handler, SceneTransitionHandlerOptions? options)` | — |
| 方法 | `void RemoveGuard(IRouteGuard<ISceneBehavior> guard)` | — |
| 方法 | `void UnregisterAroundHandler(ISceneAroundTransitionHandler handler)` | — |
| 方法 | `void UnregisterHandler(ISceneTransitionHandler handler)` | — |

### `SceneTransitionCoordinator` {#type-gframework-game-scene-scenetransitioncoordinator}

`public sealed class SceneTransitionCoordinator`

`ISceneTransitionCoordinator` 的默认实现，串行化跨 UI 与场景路由的原子切换过程。

> 所有转场调用通过内部锁保护的异步任务链严格串行化，防止并发切场交错； 同时通过 `AsyncLocal<T>` 检测同链路重入调用并立即抛出 `InvalidOperationException`，避免自锁死锁。 所有等待均保留调用方同步上下文（`ConfigureAwait(true)`）；若显式注入 `IGameDispatcher`， 则闭幕、核心切换动作与开幕均经由该宿主调度器派发到拥有线程，确保 Godot 节点与转场动画不会脱离引擎主线程。 一旦帷幕闭幕成功，无论切换动作是否抛出异常，协调器均保证调用 `ISceneTransitionCurtain.OpenAsync(CancellationToken)`，避免画面永久黑屏锁死。 `SceneTransitionCoordinator.StopAsync()` 与 `SceneTransitionCoordinator.DisposeAsync()` 立即关闭新转场准入并等待在途转场收尾， 且调用方保留外部 `ISceneTransitionCurtain` 的所有权。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SceneTransitionCoordinator(ISceneTransitionCurtain? curtain, bool defaultSkipAnimation, ILogger? logger, IGameDispatcher? dispatcher)` | 为旧版本二进制调用方保留的四参数构造重载。 |
| 构造函数 | `SceneTransitionCoordinator(ISceneTransitionCurtain? curtain, bool defaultSkipAnimation, ILogger? logger, IGameDispatcher? dispatcher, IPauseStackManager? pauseManager, PauseGroup pauseGroup)` | `ISceneTransitionCoordinator` 的默认实现，串行化跨 UI 与场景路由的原子切换过程。 |
| 属性 | `bool IsTransitioning { get; }` | 继承自基类或接口文档。 |
| 方法 | `Task RunAsync(Func<CancellationToken, Task> transitionAction, bool skipAnimation, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task StopAsync()` | 继承自基类或接口文档。 |
| 方法 | `Task<TResult> RunAsync<TResult>(Func<CancellationToken, Task<TResult>> transitionAction, bool skipAnimation, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `ValueTask DisposeAsync()` | 继承自基类或接口文档。 |
| 事件 | `event Action<bool>? TransitioningChanged` | 继承自基类或接口文档。 |

### `SceneTransitionPipeline` {#type-gframework-game-scene-scenetransitionpipeline}

`public class SceneTransitionPipeline`

场景过渡处理器管道，负责管理和执行场景切换扩展点。 提供了处理器的注册、注销和按优先级顺序执行的功能。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SceneTransitionPipeline(ILogger? logger)` | 场景过渡处理器管道，负责管理和执行场景切换扩展点。 提供了处理器的注册、注销和按优先级顺序执行的功能。 |
| 方法 | `Task ExecuteAroundAsync(SceneTransitionEvent event, Func<Task> coreAction, CancellationToken cancellationToken)` | 执行 Around 中间件处理器，包裹核心操作。 返回：异步任务。 |
| 方法 | `Task ExecuteAsync(SceneTransitionEvent event, SceneTransitionPhases phases, CancellationToken cancellationToken)` | 执行指定阶段的所有处理器。 返回：异步任务。 |
| 方法 | `void RegisterAroundHandler(ISceneAroundTransitionHandler handler, SceneTransitionHandlerOptions? options)` | 注册 Around 中间件处理器。 |
| 方法 | `void RegisterHandler(ISceneTransitionHandler handler, SceneTransitionHandlerOptions? options)` | 注册场景过渡处理器。 |
| 方法 | `void UnregisterAroundHandler(ISceneAroundTransitionHandler handler)` | 注销 Around 中间件处理器。 |
| 方法 | `void UnregisterHandler(ISceneTransitionHandler handler)` | 注销场景过渡处理器。 |

## `GFramework.Game.Scene.Handler` {#ns-gframework-game-scene-handler}

### `LoggingTransitionHandler` {#type-gframework-game-scene-handler-loggingtransitionhandler}

`public sealed class LoggingTransitionHandler`

日志场景切换处理器，用于记录场景切换的详细信息。

> 创建日志切换处理器；未注入日志时使用空输出。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LoggingTransitionHandler(ILogger? logger)` | 日志场景切换处理器，用于记录场景切换的详细信息。 |
| 属性 | `int Priority { get; }` | 获取处理器优先级，数值越大优先级越低（最后执行）。 |
| 属性 | `SceneTransitionPhases Phases { get; }` | 获取处理器处理的场景切换阶段，处理所有阶段。 |
| 方法 | `Task HandleAsync(SceneTransitionEvent event, CancellationToken cancellationToken)` | 处理场景切换事件的异步方法。 返回：表示异步操作的任务。 |

### `SceneTransitionHandlerBase` {#type-gframework-game-scene-handler-scenetransitionhandlerbase}

`public abstract class SceneTransitionHandlerBase`

场景过渡处理器抽象基类，提供了 ISceneTransitionHandler 接口的默认实现。 派生类只需重写必要的方法即可快速实现自定义处理器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SceneTransitionHandlerBase()` | — |
| 属性 | `int Priority { get; }` | 获取处理器的执行优先级。 派生类必须实现此属性以指定优先级。 |
| 属性 | `SceneTransitionPhases Phases { get; }` | 获取处理器适用的场景过渡阶段。 默认为所有阶段（BeforeChange 和 AfterChange）。 |
| 方法 | `bool ShouldHandle(SceneTransitionEvent event, SceneTransitionPhases phases)` | 判断处理器是否应该处理当前场景过渡事件。 默认实现总是返回 true，派生类可以重写此方法以添加自定义过滤逻辑。 返回：默认返回 true，表示总是处理。 |
| 方法 | `Task HandleAsync(SceneTransitionEvent event, CancellationToken cancellationToken)` | 异步处理场景过渡事件。 派生类必须实现此方法以定义具体的处理逻辑。 返回：表示处理操作完成的异步任务。 |

## `GFramework.Game.Serializer` {#ns-gframework-game-serializer}

### `JsonSerializer` {#type-gframework-game-serializer-jsonserializer}

`public sealed class JsonSerializer`

基于 `Text.Json` 的运行时 JSON 序列化器，无需任何第三方 JSON 依赖。

> 该类型会直接持有并复用外部提供的 `JsonSerializerOptions` 实例及其转换器集合，而不会在构造时复制配置。 请在组合根或启动阶段完成全部配置，并在注册给其他组件后将这些配置视为只读； 首次执行序列化或反序列化后，`Text.Json` 会冻结该选项实例以保证并发读安全。 在 NativeAOT 或 IL 裁剪场景中，请向构造函数传入已配置源生成 `JsonSerializerContext` 的 `JsonSerializerOptions`，序列化器将优先通过 `JsonTypeInfo` 执行零反射路径。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `JsonSerializer(JsonSerializerOptions? options)` | 基于 `Text.Json` 的运行时 JSON 序列化器，无需任何第三方 JSON 依赖。 |
| 属性 | `IList<JsonConverter> Converters { get; }` | 获取当前序列化器使用的自定义转换器集合。 |
| 属性 | `JsonSerializerOptions Options { get; }` | 获取当前序列化器使用的 `JsonSerializerOptions` 配置实例。 |
| 方法 | `object Deserialize(string data, Type type)` | 继承自基类或接口文档。 |
| 方法 | `string Serialize(object obj, Type type)` | 继承自基类或接口文档。 |
| 方法 | `string Serialize<T>(T value)` | 继承自基类或接口文档。 |
| 方法 | `T Deserialize<T>(string data)` | 继承自基类或接口文档。 |

## `GFramework.Game.Setting` {#ns-gframework-game-setting}

### `SettingsDraftController<TDraft>` {#type-gframework-game-setting-settingsdraftcontroller-1}

`public sealed class SettingsDraftController<TDraft>`

通用的事务型设置弹窗草稿控制器： 管理打开弹窗时的基准快照（`SettingsDraftController<T>.Original`）与编辑态草稿（`SettingsDraftController<T>.Current`）， 提供实时预览（如音量滑条）、脏状态判定（`SettingsDraftController<T>.IsDirty`）、原子提交与取消回滚。

> 约定在 UI 主线程串行调用；若 `TDraft` 为可变引用类型，请在构造时传入 `cloner` 与 `comparer`，避免编辑态修改直接污染 `SettingsDraftController<T>.Original` 基准快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsDraftController(IEqualityComparer<TDraft>? comparer, Func<TDraft, TDraft>? cloner)` | 通用的事务型设置弹窗草稿控制器： 管理打开弹窗时的基准快照（`SettingsDraftController<T>.Original`）与编辑态草稿（`SettingsDraftController<T>.Current`）， 提供实时预览（如音量滑条）、脏状态判定（`SettingsDraftController<T>.IsDirty`）、原子提交与取消回滚。 |
| 属性 | `bool HasActiveDraft { get; }` | 获取当前是否处于激活的编辑会话中。 |
| 属性 | `bool HasLivePreview { get; }` | 获取当前编辑会话期间是否执行过实时预览（取消时需要回滚至基准快照）。 |
| 属性 | `bool IsDirty { get; }` | 获取当前草稿是否与基准快照存在未保存差异。 |
| 属性 | `TDraft Current { get; }` | 获取当前编辑态草稿快照；未开启会话时抛出 `InvalidOperationException`。 |
| 属性 | `TDraft Original { get; }` | 获取打开编辑会话时的基准快照；未开启会话时抛出 `InvalidOperationException`。 |
| 方法 | `Task CancelAsync(Func<TDraft, CancellationToken, Task>? revertPreviewAsync, CancellationToken cancellationToken)` | 放弃当前编辑草稿；若期间触发过实时预览且提供了回滚委托，则先将运行态恢复至 `SettingsDraftController<T>.Original`。 返回：表示异步回滚完成的任务。 |
| 方法 | `Task PreviewAsync(Func<TDraft, TDraft> mutator, Func<TDraft, CancellationToken, Task> applyPreviewAsync, CancellationToken cancellationToken)` | 更新当前草稿并同步触发实时预览回调（如音量实时试听），标记取消时需要回滚。 返回：表示异步预览完成的任务。 |
| 方法 | `Task<bool> CommitAsync(Func<TDraft, CancellationToken, Task> commitAsync, CancellationToken cancellationToken)` | 将当前草稿提交持久化；提交成功后以最新草稿推进基准快照并清除预览与脏标记。 返回：若存在差异或实时预览并完成提交返回 `true`；无变更时跳过提交并返回 `false`。 |
| 方法 | `TDraft Update(Func<TDraft, TDraft> mutator)` | 以纯变换委托更新当前草稿快照。 返回：更新后的当前草稿。 |
| 方法 | `void BeginEdit(TDraft committedSnapshot)` | 基于给定已提交快照开启或重置一次设置编辑会话。 |

### `SettingsModel<TRepository>` {#type-gframework-game-setting-settingsmodel-1}

`public class SettingsModel<TRepository>`

设置模型： - 管理 Settings Data 的生命周期（Load / Save / Reset / Migration） - 编排 Settings Applicator 的 Apply 行为

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsModel(IDataLocationProvider locationProvider, TRepository repository, ILogger? logger, Action<object>? publishEvent, IGameDispatcher? dispatcher)` | 设置模型： - 管理 Settings Data 的生命周期（Load / Save / Reset / Migration） - 编排 Settings Applicator 的 Apply 行为 |
| 属性 | `bool IsInitialized { get; }` | 获取一个布尔值，指示当前对象是否已初始化。 返回：如果对象已初始化则返回 true，否则返回 false。 |
| 方法 | `IEnumerable<IResetApplyAbleSettings> AllApplicators()` | 获取所有设置应用器的集合。 返回：返回一个包含所有设置应用器的可枚举集合。 |
| 方法 | `IEnumerable<ISettingsData> AllData()` | 获取所有设置数据实例的集合 返回：包含所有ISettingsData实例的可枚举集合 |
| 方法 | `ISettingsModel RegisterApplicator<T>(T applicator)` | 注册设置应用器，并为其持有的设置数据类型准备脱离快照克隆委托。 返回：返回当前 `ISettingsModel` 实例，支持链式调用。 |
| 方法 | `ISettingsModel RegisterMigration(ISettingsMigration migration)` | 注册一个设置迁移对象，并将其与指定的设置类型和版本关联。 返回：返回当前 ISettingsModel 实例，支持链式调用。 |
| 方法 | `T GetData<T>()` | 获取指定类型的设置数据实例（唯一实例） 返回：指定类型的设置数据实例 |
| 方法 | `T? GetApplicator<T>()` | 获取指定类型的设置应用器 返回：设置应用器实例，如果不存在则返回null |
| 方法 | `Task ApplyAllAsync(CancellationToken cancellationToken)` | 应用所有设置 |
| 方法 | `Task FlushAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task InitializeAsync(CancellationToken cancellationToken)` | 初始化设置模型： - 加载所有已存在的 Settings Data - 执行必要的迁移 |
| 方法 | `Task RequestSaveAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task SaveAllAsync(CancellationToken cancellationToken)` | 将所有 Settings Data 持久化。 |
| 方法 | `void Reset<T>()` | 重置指定类型的可重置对象 |
| 方法 | `void ResetAll()` | 重置所有设置 |

### `SettingsSystem` {#type-gframework-game-setting-settingssystem}

`public sealed class SettingsSystem`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsSystem(ISettingsModel model, Action<object>? publishEvent, IGameDispatcher? dispatcher, ILogger? observerLogger)` | — |
| 方法 | `Task ApplyAllAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task ApplyAsync<T>(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task FlushAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task RequestSaveAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task ResetAllAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task ResetAsync<T>(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task SaveAllAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

## `GFramework.Game.Setting.Events` {#ns-gframework-game-setting-events}

### `SettingsAppliedAllEvent` {#type-gframework-game-setting-events-settingsappliedallevent}

`public sealed class SettingsAppliedAllEvent`

表示所有设置已应用的事件。 此事件通常用于通知系统或组件，所有的设置配置已经完成并生效。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsAppliedAllEvent()` | — |

### `SettingsAppliedEvent<T>` {#type-gframework-game-setting-events-settingsappliedevent-1}

`public class SettingsAppliedEvent<T>`

表示设置应用完成事件

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsAppliedEvent(T settings, bool success, Exception? error)` | 表示设置应用完成事件 |
| 属性 | `bool Success { get; }` | 获取设置应用是否成功的状态 |
| 属性 | `DateTime ChangedAt { get; }` | 获取设置变更的时间戳（UTC时间） |
| 属性 | `Exception? Error { get; }` | 获取设置应用过程中发生的错误异常（如果有的话） |
| 属性 | `ISettingsSection Settings { get; }` | 获取应用的设置节实例 |
| 属性 | `T TypedSettings { get; }` | 获取类型化的设置节实例 |
| 属性 | `Type SettingsType { get; }` | 获取设置类型的Type信息 |

### `SettingsApplyingEvent<T>` {#type-gframework-game-setting-events-settingsapplyingevent-1}

`public class SettingsApplyingEvent<T>`

表示设置应用事件的泛型类

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsApplyingEvent(T settings)` | 表示设置应用事件的泛型类 |
| 属性 | `DateTime ChangedAt { get; }` | 获取设置变更的时间戳 |
| 属性 | `ISettingsSection Settings { get; }` | 获取设置节基接口实例 |
| 属性 | `T TypedSettings { get; }` | 获取类型化的设置对象 |
| 属性 | `Type SettingsType { get; }` | 获取设置类型的Type信息 |

### `SettingsInitializedEvent` {#type-gframework-game-setting-events-settingsinitializedevent}

`public sealed class SettingsInitializedEvent`

表示设置已初始化的事件。 此事件用于通知系统或组件，所有设置已完成初始化。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsInitializedEvent()` | — |

### `SettingsResetAllEvent` {#type-gframework-game-setting-events-settingsresetallevent}

`public class SettingsResetAllEvent`

表示所有设置重置完成事件

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsResetAllEvent(IEnumerable<ISettingsSection> newSettings)` | 表示所有设置重置完成事件 |
| 属性 | `DateTime ChangedAt { get; }` | 获取重置时间 |
| 属性 | `IReadOnlyCollection<ISettingsSection> NewSettings { get; }` | 获取重置后的所有设置 |
| 属性 | `ISettingsSection Settings { get; }` | 获取设置实例，批量事件中返回 null |
| 属性 | `Type SettingsType { get; }` | 获取设置类型，固定返回 ISettingsSection |

### `SettingsResetEvent<T>` {#type-gframework-game-setting-events-settingsresetevent-1}

`public class SettingsResetEvent<T>`

表示设置重置事件

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsResetEvent(T newSettings)` | 表示设置重置事件 |
| 属性 | `DateTime ChangedAt { get; }` | 获取重置时间 |
| 属性 | `ISettingsSection Settings { get; }` | 获取设置实例 |
| 属性 | `T NewSettings { get; }` | 获取重置后的新设置 |
| 属性 | `T TypedSettings { get; }` | 获取类型化的设置实例（返回新设置） |
| 属性 | `Type SettingsType { get; }` | 获取设置类型 |

### `SettingsSavedAllEvent` {#type-gframework-game-setting-events-settingssavedallevent}

`public sealed class SettingsSavedAllEvent`

表示所有设置已保存的事件。 此事件用于通知系统或组件，所有设置数据已成功保存。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsSavedAllEvent()` | — |

## `GFramework.Game.Storage` {#ns-gframework-game-storage}

### `BackupScopedStorage` {#type-gframework-game-storage-backupscopedstorage}

`public class BackupScopedStorage`

支持无损快照备份能力（`IStorageBackup`）的作用域存储包装器。

> 本类型在构造期强制要求底层存储支持 `IStorageBackup`，避免运行期抛出 `NotSupportedException`。当底层存储同时支持 `IExclusiveSnapshotStorage` 时， 请通过 `ScopedStorage.Create(IStorage, string)` 或 `ExclusiveBackupScopedStorage` 创建完整能力包装器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `BackupScopedStorage(IStorage inner, IStorageBackup backup, string prefix)` | 支持无损快照备份能力（`IStorageBackup`）的作用域存储包装器。 |
| 构造函数 | `BackupScopedStorage(IStorage inner, string prefix)` | 使用同时实现 `IStorage` 与 `IStorageBackup` 的底层存储初始化作用域存储包装器。 |
| 属性 | `IStorageBackup BackupInner { get; }` | 获取底层无损快照备份实现。 |
| 方法 | `IStorage Scope(string scope)` | 继承自基类或接口文档。 |
| 方法 | `IStorageBackup RequireBackup(IStorage inner)` | 校验底层存储实现 `IStorageBackup` 并在不满足时于构造期快速失败。 返回：强类型的 `IStorageBackup` 实例。 |
| 方法 | `T DeserializeSnapshot<T>(StorageSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `ExclusiveBackupScopedStorage` {#type-gframework-game-storage-exclusivebackupscopedstorage}

`public sealed class ExclusiveBackupScopedStorage`

同时支持无损快照备份（`IStorageBackup`）与原子排他创建快照（`IExclusiveSnapshotStorage`） 的作用域存储包装器。

> 使用显式提供的底层存储、快照备份实现与原子排他创建实现初始化作用域存储包装器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ExclusiveBackupScopedStorage(IStorage inner, IStorageBackup backup, IExclusiveSnapshotStorage exclusive, string prefix)` | 同时支持无损快照备份（`IStorageBackup`）与原子排他创建快照（`IExclusiveSnapshotStorage`） 的作用域存储包装器。 |
| 构造函数 | `ExclusiveBackupScopedStorage(IStorage inner, string prefix)` | 使用同时实现 `IStorage`、`IStorageBackup` 与 `IExclusiveSnapshotStorage` 的底层存储初始化作用域存储包装器。 |
| 方法 | `IStorage Scope(string scope)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `FileStorage` {#type-gframework-game-storage-filestorage}

`public sealed class FileStorage`

基于文件系统的存储实现，实现了IFileStorage接口，支持按key细粒度锁保证线程安全 使用异步安全的锁机制、原子写入和自动清理

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FileStorage(string rootPath, ISerializer serializer, string extension, int bufferSize, IAsyncKeyLockManager? lockManager)` | 初始化FileStorage实例 |
| 方法 | `bool Exists(string key)` | 检查指定键的存储项是否存在 返回：如果存储项存在则返回true，否则返回false |
| 方法 | `T DeserializeSnapshot<T>(StorageSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `T Read<T>(string key)` | 读取指定键的存储项 返回：反序列化后的对象 |
| 方法 | `T Read<T>(string key, T defaultValue)` | 读取指定键的存储项，如果不存在则返回默认值 返回：反序列化后的对象或默认值 |
| 方法 | `Task CreateDirectoryAsync(string path)` | 创建目录（递归创建父目录） 返回：表示异步操作的Task |
| 方法 | `Task DeleteAsync(string key)` | 异步删除指定键的存储项 返回：表示异步操作的任务 |
| 方法 | `Task WriteAsync<T>(string key, T value)` | 异步写入指定键的存储项，使用原子写入防止文件损坏 返回：表示异步操作的任务 |
| 方法 | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> DirectoryExistsAsync(string path)` | 检查指定路径的目录是否存在 返回：如果目录存在则返回true，否则返回false |
| 方法 | `Task<bool> ExistsAsync(string key)` | 异步检查指定键的存储项是否存在 返回：如果存储项存在则返回true，否则返回false |
| 方法 | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path)` | 列举指定路径下的所有子目录名称 返回：子目录名称列表 |
| 方法 | `Task<IReadOnlyList<string>> ListFilesAsync(string path)` | 列举指定路径下的所有文件名称 返回：文件名称列表 |
| 方法 | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<T> ReadAsync<T>(string key)` | 异步读取指定键的存储项 返回：反序列化后的对象 |
| 方法 | `void Delete(string key)` | 删除指定键的存储项 |
| 方法 | `void Dispose()` | 释放资源 |
| 方法 | `void Write<T>(string key, T value)` | 写入指定键的存储项 |

### `InMemoryStorage` {#type-gframework-game-storage-inmemorystorage}

`public sealed class InMemoryStorage`

提供线程安全的内存存储实现，同时实现 `IStorage` 与 `IStorageBackup`， 适用于单元测试与无头冒烟运行时的零磁盘隔离。

> 所有数据均以不可变 UTF-8 字节副本保存在内存中，使对象读写接口与快照备份接口互通， 并保持与 `FileStorage` 一致的键规范化与防路径逃逸语义（兼容 `user://` 等前缀键）。 若仅使用 `IStorageBackup` 快照接口，可省略 `ISerializer`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemoryStorage(ISerializer? serializer)` | 提供线程安全的内存存储实现，同时实现 `IStorage` 与 `IStorageBackup`， 适用于单元测试与无头冒烟运行时的零磁盘隔离。 |
| 属性 | `int Count { get; }` | 获取当前存储中的条目数量。 |
| 方法 | `bool Exists(string key)` | 继承自基类或接口文档。 |
| 方法 | `T DeserializeSnapshot<T>(StorageSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `T Read<T>(string key)` | 继承自基类或接口文档。 |
| 方法 | `T Read<T>(string key, T defaultValue)` | 继承自基类或接口文档。 |
| 方法 | `Task CreateDirectoryAsync(string path)` | 继承自基类或接口文档。 |
| 方法 | `Task DeleteAsync(string key)` | 继承自基类或接口文档。 |
| 方法 | `Task WriteAsync<T>(string key, T value)` | 继承自基类或接口文档。 |
| 方法 | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> DirectoryExistsAsync(string path)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> ExistsAsync(string key)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path)` | 继承自基类或接口文档。 |
| 方法 | `Task<IReadOnlyList<string>> ListFilesAsync(string path)` | 继承自基类或接口文档。 |
| 方法 | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<T> ReadAsync<T>(string key)` | 继承自基类或接口文档。 |
| 方法 | `void Clear()` | 清空所有内存条目与虚拟目录记录。 |
| 方法 | `void Delete(string key)` | 继承自基类或接口文档。 |
| 方法 | `void Write<T>(string key, T value)` | 继承自基类或接口文档。 |

### `ScopedStorage` {#type-gframework-game-storage-scopedstorage}

`public class ScopedStorage`

提供带有作用域前缀的基础存储包装器，将所有键都加上指定的前缀。

> 本类型仅实现 `IScopedStorage`（即基础 `IStorage` 契约）， 严格遵循里氏替换原则，绝不为不支持无损快照或排他创建的底层存储伪造 `IStorageBackup` 或 `IExclusiveSnapshotStorage` 能力。 若需保留底层存储的可选快照能力，请使用 `ScopedStorage.Create(IStorage, string)` 工厂方法，或直接构造 `BackupScopedStorage` / `ExclusiveBackupScopedStorage`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ScopedStorage(IStorage inner, string prefix)` | 提供带有作用域前缀的基础存储包装器，将所有键都加上指定的前缀。 |
| 属性 | `IStorage Inner { get; }` | 获取被包装的底层存储实例。 |
| 方法 | `bool Exists(string key)` | 检查指定键是否存在。 返回：如果键存在则返回 `true`，否则返回 `false`。 |
| 方法 | `IStorage Scope(string scope)` | 在当前作用域下创建一个嵌套子作用域存储实例，并保持当前包装器相同的能力契约。 返回：新的作用域存储实例。 |
| 方法 | `ScopedStorage Create(IStorage inner, string prefix)` | 根据底层存储实际实现的可选能力接口，创建精确匹配该能力集的作用域存储实例。 返回：底层同时实现 `IStorageBackup` 与 `IExclusiveSnapshotStorage` 时返回 `ExclusiveBackupScopedStorage`；仅实现 `IStorageBackup` 时返回 `BackupScopedStorage`；否则返回仅暴露底层实际能力的作用域包装器。 |
| 方法 | `string Key(string key)` | 为给定的键添加作用域前缀。 返回：添加前缀后的键。 |
| 方法 | `T Read<T>(string key)` | 读取指定键的值。 返回：键对应的值。 |
| 方法 | `T Read<T>(string key, T defaultValue)` | 读取指定键的值，如果键不存在则返回默认值。 返回：键对应的值或默认值。 |
| 方法 | `Task CreateDirectoryAsync(string path)` | 创建目录（递归创建父目录）。 返回：表示异步操作的任务。 |
| 方法 | `Task DeleteAsync(string key)` | 异步删除指定键。 返回：异步操作任务。 |
| 方法 | `Task WriteAsync<T>(string key, T value)` | 异步写入指定键值对。 返回：表示异步写入完成的任务。 |
| 方法 | `Task<bool> DirectoryExistsAsync(string path)` | 检查指定路径的目录是否存在。 返回：如果目录存在则返回 `true`，否则返回 `false`。 |
| 方法 | `Task<bool> ExistsAsync(string key)` | 异步检查指定键是否存在。 返回：如果键存在则返回 `true`，否则返回 `false`。 |
| 方法 | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path)` | 列举指定路径下的所有子目录名称。 返回：子目录名称列表。 |
| 方法 | `Task<IReadOnlyList<string>> ListFilesAsync(string path)` | 列举指定路径下的所有文件名称。 返回：文件名称列表。 |
| 方法 | `Task<T> ReadAsync<T>(string key)` | 异步读取指定键的值。 返回：键对应的值的任务。 |
| 方法 | `void Delete(string key)` | 删除指定键。 |
| 方法 | `void Write<T>(string key, T value)` | 写入指定键值对。 |

## `GFramework.Game.UI` {#ns-gframework-game-ui}

### `UiRegistry` {#type-gframework-game-ui-uiregistry}

`public sealed class UiRegistry`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiRegistry()` | — |
| 方法 | `UiRegistry Register(UiRoute route, Func<UiViewContext, CancellationToken, Task<IUiView>> factory)` | — |
| 方法 | `UiRegistry Register<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route, Func<TArgs, UiDialogContext<TResult>, CancellationToken, Task<IUiView>> factory)` | — |
| 方法 | `UiRegistry Register<TArgs>(UiRoute<TArgs> route, Func<TArgs, UiViewContext, CancellationToken, Task<IUiView>> factory)` | — |
| 方法 | `UiRegistry Register<TResult>(UiDialogRoute<TResult> route, Func<UiDialogContext<TResult>, CancellationToken, Task<IUiView>> factory)` | — |
| 方法 | `UiRegistry RegisterRetained(UiRoute route, Func<UiViewContext, CancellationToken, Task<IUiView>> factory, Func<IUiView, UiViewContext, CancellationToken, Task>? onRebind)` | — |
| 方法 | `UiRegistry RegisterRetained<TArgs>(UiRoute<TArgs> route, Func<TArgs, UiViewContext, CancellationToken, Task<IUiView>> factory, Func<IUiView, TArgs, UiViewContext, CancellationToken, Task>? onRebind)` | — |

### `UiService` {#type-gframework-game-ui-uiservice}

`public sealed class UiService`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiService(UiRegistry routes, IUiHost host, IGameDispatcher dispatcher, IPauseStackManager? pause, ILogger<UiService>? logger, IEnumerable<IUiGuard>? guards)` | — |
| 属性 | `UiSnapshot Snapshot { get; }` | 继承自基类或接口文档。 |
| 方法 | `Task StopAsync()` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> DispatchActionAsync(UiInputAction action, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<DialogResult<TResult>> ShowDialogAsync<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route, TArgs args, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> BackAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> ClearAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> CloseAsync(UiInstanceHandle handle, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> PushAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> ReplaceAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, UiOpenOptions? openOptions, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `ValueTask DisposeAsync()` | 继承自基类或接口文档。 |
