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
| 目标框架 | `net10.0` |
| 命名空间数 | 13 |
| 已记录类型数 | 107 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-game)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Game.Config`](#ns-gframework-game-config) | 2 |
| [`GFramework.Game.Content`](#ns-gframework-game-content) | 11 |
| [`GFramework.Game.Data`](#ns-gframework-game-data) | 38 |
| [`GFramework.Game.Extensions`](#ns-gframework-game-extensions) | 1 |
| [`GFramework.Game.Input`](#ns-gframework-game-input) | 7 |
| [`GFramework.Game.Runtime`](#ns-gframework-game-runtime) | 4 |
| [`GFramework.Game.Scene`](#ns-gframework-game-scene) | 4 |
| [`GFramework.Game.Scene.Handler`](#ns-gframework-game-scene-handler) | 2 |
| [`GFramework.Game.Serializer`](#ns-gframework-game-serializer) | 1 |
| [`GFramework.Game.Setting`](#ns-gframework-game-setting) | 9 |
| [`GFramework.Game.Setting.Events`](#ns-gframework-game-setting-events) | 7 |
| [`GFramework.Game.Storage`](#ns-gframework-game-storage) | 3 |
| [`GFramework.Game.UI`](#ns-gframework-game-ui) | 18 |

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

### `AotJsonDocumentCodec` {#type-gframework-game-data-aotjsondocumentcodec}

`public static class AotJsonDocumentCodec`

提供面向 NativeAOT 与 IL 裁剪的零反射 UTF-8 JSON 版本化文档编解码辅助方法， 将根版本号预检、源生成反序列化与语义校验收敛为可直接接入 `VersionedDocumentStore<T>`、 `GuardedDocumentSlot<T>` 与 `CoalescedCheckpointSlot<T>` 的委托对。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `JsonSerializerOptions WithRelaxedUtf8Escaping(JsonSerializerOptions source)` | 基于已有 `JsonSerializerOptions` 创建启用 `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` 的可变副本， 避免非 ASCII 字符（如中文文本）在 UTF-8 持久化中被转义为 `\uXXXX` 造成体积膨胀。 返回：保留源配置并启用宽松 UTF-8 转义的新 `JsonSerializerOptions` 实例。 |
| 方法 | `ValueTuple<Func<T, ReadOnlyMemory<byte>>, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>>> CreateVersionedUtf8<T>(JsonTypeInfo<T> typeInfo, Func<T, int> getVersion, int currentVersion, Func<int, bool>? isCompatibleVersion, Action<T>? validate, string versionProperty)` | 使用源生成 `JsonTypeInfo<T>` 创建零反射 UTF-8 序列化与带根版本预检/语义校验的反序列化委托元组。 返回：可直接传入版本化文档存储与守卫槽的 `(SerializeUtf8, ParseUtf8)` 委托元组。 |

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

### `CoalescedCheckpointSlot<T>` {#type-gframework-game-data-coalescedcheckpointslot-1}

`public sealed class CoalescedCheckpointSlot<T>`

开箱即用的单文件持久化检查点门面：统一封装 `IStorage`、`VersionedDocumentStore<T>`、 `GuardedDocumentSlot<T>`、确定性防抖与最新优先合并写入以及 `.bak`/`.corrupt` 侧车保护， 将常见游戏局内断点与进度检查点服务壳收敛至极简调用面。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CoalescedCheckpointSlot(GuardedDocumentSlot<T> slot, bool ownsSlot, CoalescedCheckpointSlotOptions<T>? options)` | 包装既有的 `GuardedDocumentSlot<T>` 实例创建检查点门面。 |
| 构造函数 | `CoalescedCheckpointSlot(IStorage storage, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, CoalescedCheckpointSlotOptions<T>? options)` | 使用 `IStorage` 与零反射 UTF-8 编解码委托初始化检查点门面。 |
| 构造函数 | `CoalescedCheckpointSlot(IStorage storage, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, CoalescedCheckpointSlotOptions<T>? options)` | 使用 `IStorage` 与文本编解码委托初始化检查点门面。 |
| 构造函数 | `CoalescedCheckpointSlot(IStorage storage, string key, ValueTuple<Func<T, ReadOnlyMemory<byte>>, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>>> codec, CoalescedCheckpointSlotOptions<T>? options)` | 使用 `IStorage` 与 `AotJsonDocumentCodec.CreateVersionedUtf8<T>(JsonTypeInfo<TMethod>, Func<TMethod, int>, int, Func<int, bool>, Action<TMethod>, string)` 返回的编解码元组初始化检查点门面。 |
| 属性 | `bool HasPendingWrites { get; }` | 获取后台最新优先合并写入器当前是否存在在途或待写快照。 |
| 属性 | `bool IsDirty { get; }` | 获取当前是否存在尚未完成入队落盘的脏状态。 |
| 属性 | `DocumentLoadResult<T>? Observed { get; }` | 获取最近一次完整观察到的加载结果（含 SHA-256 指纹与错误详情）。 |
| 属性 | `DocumentLoadStatus Status { get; }` | 获取最近一次观察到的文档加载状态。 |
| 属性 | `GuardedDocumentSlot<T> Slot { get; }` | 获取底层有状态守卫槽实例。 |
| 属性 | `long LastFlushedRevision { get; }` | 获取最近一次通过合并写入通道成功提交的修订号；尚未成功提交时为 `0`。 |
| 属性 | `string BackupSidecarKey { get; }` | 获取覆写前备份侧车存储键（默认 `<key>.bak`）。 |
| 属性 | `string CorruptSidecarKey { get; }` | 获取损坏/被拒字节侧车存储键（默认 `<key>.corrupt`）。 |
| 属性 | `T? Value { get; }` | 获取最近一次有效加载或保存的检查点文档实例。 |
| 方法 | `bool TryEnqueueSave(T snapshot, bool confirmRecovery)` | 将一份不可变或独立检查点快照直接非阻塞入队至后台最新优先合并写入器。 返回：成功入队返回 `true`；被写前谓词拒绝返回 `false`。 |
| 方法 | `bool TryStepAutosave(double deltaSeconds, Func<T> snapshotFactory, bool confirmRecovery)` | 以非阻塞方式按确定性时间步长推进防抖计时器，并在满足刷盘条件时采样快照入队至后台合并写入器。 返回：成功入队返回 `true`；未到期、无脏变更或被门控谓词拒绝返回 `false`。 |
| 方法 | `long MarkDirty(bool highPriority)` | 使用内部单调递增修订号将检查点标记为脏。 返回：分配的新修订号。 |
| 方法 | `Task FlushAsync(CancellationToken cancellationToken)` | 异步等待截至调用时刻全部已入队的后台合并写入完成落盘。 返回：在待写快照完成落盘后完成的异步任务。 |
| 方法 | `Task<bool> FlushAsync(Func<T> snapshotFactory, bool confirmRecovery, CancellationToken cancellationToken)` | 立即绕过防抖窗口刷盘当前脏态（若存在），并等待全部待写快照完成落盘。 当检查点非脏时不会调用 `snapshotFactory`，仅等待既有在途写入完成。 返回：实际触发并落盘了脏态快照返回 `true`；无脏态或被写前谓词阻止返回 `false`。 |
| 方法 | `Task<bool> StepAutosaveAsync(double deltaSeconds, Func<T> snapshotFactory, bool confirmRecovery, CancellationToken cancellationToken)` | 按确定性时间步长推进防抖计时器；若满足刷盘条件则采样快照、通过最新优先合并通道落盘并等待本次写入完成。 返回：本次步进触发并完成落盘返回 `true`；未触发返回 `false`。 |
| 方法 | `Task<DocumentDeleteResult> ClearAsync(bool confirmRecovery, CancellationToken cancellationToken)` | 排空当前在途合并写入、清除待写脏态，并在确认观察指纹一致后安全删除磁盘检查点文档。 若目标文档本身缺失，则视为无操作成功。 返回：删除操作结果。 |
| 方法 | `Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken)` | 异步读取并解析主检查点文档，同时更新观察指纹；当启用损坏侧车且遇到损坏或不兼容文档时自动留存原始字节。 返回：包含状态、值、指纹与错误的加载结果。 |
| 方法 | `Task<DocumentLoadResult<T>> LoadBackupAsync(CancellationToken cancellationToken)` | 异步读取并解析 `CoalescedCheckpointSlot<T>.BackupSidecarKey` 对应的备份侧车文档（不改变主文档当前观察指纹）。 返回：备份侧车加载结果。 |
| 方法 | `Task<DocumentLoadResult<T>> LoadWithRecoveryAsync(Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>? recoveryResolver, int maxRecoveryAttempts, CancellationToken cancellationToken)` | 异步加载主检查点文档，并在遇到损坏、不兼容或读取失败时通过恢复决策回调执行重试、保留、覆写或删除。 返回：恢复处置完成后的最新文档加载结果。 |
| 方法 | `ValueTask DisposeAsync()` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void MarkDirty(long revision, bool highPriority)` | 使用调用方维护的单调修订号将检查点标记为脏；若不高于最近已落盘修订号则自动短路跳过。 |

### `CoalescedCheckpointSlotOptions<T>` {#type-gframework-game-data-coalescedcheckpointslotoptions-1}

`public sealed class CoalescedCheckpointSlotOptions<T>`

配置 `CoalescedCheckpointSlot<T>` 的防抖节流、底层版本化存储选项、 侧车快照保护、写前门控谓词与保存回调。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CoalescedCheckpointSlotOptions()` | — |
| 属性 | `Action<DocumentSaveResult>? OnSaveCompleted { get; set; }` | 获取或设置可选的每次合并保存结果回调。 |
| 属性 | `Action<Exception>? OnSaveError { get; set; }` | 获取或设置可选的后台写入异常回调。 |
| 属性 | `AutoSaveDebounceOptions? DebounceOptions { get; set; }` | 获取或设置自动存档防抖与节流参数；为 `null` 时使用默认 `AutoSaveDebounceOptions`。 |
| 属性 | `bool ConfirmRecoveryOnWrite { get; set; }` | 获取或设置是否在后台写入与清理时默认允许覆盖损坏或不兼容旧档（默认 `false`）。 |
| 属性 | `bool PreserveBackupSnapshot { get; set; }` | 获取或设置是否在常规覆写前将上一份已知内容尽力保留至 `.bak` 侧车（默认 `true`）。 |
| 属性 | `bool PreserveCorruptSnapshot { get; set; }` | 获取或设置是否在加载遇到损坏或不兼容字节时尽力保留原始字节至 `.corrupt` 侧车（默认 `true`）。 |
| 属性 | `Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>? RecoveryResolver { get; set; }` | 获取或设置可选的损坏/不兼容恢复决策回调。 |
| 属性 | `Func<string, CancellationToken, Task>? DeleteOverride { get; set; }` | 获取或设置可选的自定义删除覆盖委托。 |
| 属性 | `Func<T, bool>? CanWritePredicate { get; set; }` | 获取或设置可选的写前门控谓词；返回 `false` 时阻止保存并保持脏态以便后续重试。 |
| 属性 | `ILogger? Logger { get; set; }` | 获取或设置可选日志记录器，用于记录底层存储与侧车警告。 |
| 属性 | `VersionedDocumentStoreOptions<T>? StoreOptions { get; set; }` | 获取或设置可选的底层 `VersionedDocumentStore<T>` 选项 （支持配置 `SaveMigrationGraph`、兼容读取版本快路径与后台序列化卸载）。 |

### `CoalescingDocumentWriter` {#type-gframework-game-data-coalescingdocumentwriter}

`public static class CoalescingDocumentWriter`

提供面向 `VersionedDocumentStore<T>` 与 `IGuardedDocumentSlot<T>` 的 `CoalescingDocumentWriter<T>` 静态工厂方法。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CoalescingDocumentWriter<T> ForSlot<T>(IGuardedDocumentSlot<T> slot, bool confirmRecovery, Action<DocumentSaveResult>? onSaved, Action<Exception>? onWriteError, ILogger? logger)` | 基于 `IGuardedDocumentSlot<T>` 创建合并写入器；当守卫保存未成功时自动抛出异常以便刷盘调用方感知。 返回：新的 `CoalescingDocumentWriter<T>` 实例。 |
| 方法 | `CoalescingDocumentWriter<T> ForStore<T>(VersionedDocumentStore<T> store, Action<DocumentSaveResult>? onSaved, Action<Exception>? onWriteError, ILogger? logger)` | 基于 `VersionedDocumentStore<T>` 创建合并写入器；当底层保存未成功时自动抛出异常以便刷盘调用方感知。 返回：新的 `CoalescingDocumentWriter<T>` 实例。 |

### `CoalescingDocumentWriter<T>` {#type-gframework-game-data-coalescingdocumentwriter-1}

`public sealed class CoalescingDocumentWriter<T>`

单通道、最新快照优先（latest-wins）的后台文档合并写入器。

> 当业务侧高频提交文档状态（例如连续属性变化或高频自动存档）时，本类将尚未开始落盘的中间快照自动合并为最新一份， 仅由单一后台工作者串行执行写入，确保不丢失最终状态且避免并发写盘抖动。
> 生命周期与线程安全：所有公共成员均线程安全；调用 `CoalescingDocumentWriter<T>.FlushPendingWritesAsync(CancellationToken)` 可等待截至调用时刻所有已入队快照完成写入； `CoalescingDocumentWriter<T>.DisposeAsync()` 会优雅排空最后一份待写快照后再结束后台任务；同步 `CoalescingDocumentWriter<T>.Dispose()` 会取消后台写入并不阻塞调用线程。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CoalescingDocumentWriter(Func<T, CancellationToken, Task> writeAsync, Action<Exception>? onWriteError, ILogger? logger)` | 使用异步写入委托初始化合并写入器。 |
| 属性 | `bool HasPendingWrites { get; }` | 获取当前是否存在尚未完成落盘的入队写入。 |
| 属性 | `Exception? LastError { get; }` | 获取最近一次后台写入失败时捕获的异常；若后续写入成功则返回 `null`。 |
| 属性 | `long CompletedCount { get; }` | 获取已完成持久化或已被后续快照覆盖完成的最大序号。 |
| 属性 | `long EnqueuedCount { get; }` | 获取累计已入队的文档写入请求总数（包含被合并跳过的中间快照）。 |
| 方法 | `Task FlushPendingWritesAsync(CancellationToken cancellationToken)` | 异步等待截至调用时刻已入队的所有写入全部完成；若对应写入失败则向调用方传播失败异常。 返回：在目标序号完成写入后完成的异步任务。 |
| 方法 | `ValueTask DisposeAsync()` | 优雅关闭写入器：拒绝新入队请求，等待后台工作者排空最后一份待写快照并释放内部资源。 返回：在后台工作者完全退出后完成的异步释放任务。 |
| 方法 | `void Dispose()` | 同步释放写入器：立即关闭写入通道并请求取消正在执行的后台写入，避免在具备同步上下文的线程上阻塞死锁。 |
| 方法 | `void Enqueue(T document)` | 非阻塞入队一份文档快照；若存在尚未开始写入的较旧快照则以最新快照直接覆盖合并。 |
| 方法 | `void EnqueueWrite(T document)` | `CoalescingDocumentWriter<T>.Enqueue(T)` 的显式别名：非阻塞入队文档快照并合并未落盘的较旧版本。 |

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
| 方法 | `IServiceCollection AddDocumentStorage(IServiceCollection services, IStorage storage)` | 登记唯一的 `IStorage` 单例；实例由调用者持有并在所有文档停止后释放。 返回：原服务集合。 |

### `GuardedDocumentRecoveryAction` {#type-gframework-game-data-guardeddocumentrecoveryaction}

`public enum GuardedDocumentRecoveryAction`

定义守卫文档加载遇到损坏、不兼容版本或读取失败时的恢复处置动作。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `DeleteCorrupt` | 在确认恢复后删除损坏或不兼容主文档（配合 `PreserveCorruptSnapshot` 保留侧车）。 |
| 字段 | `OverwriteWithReplacement` | 在确认恢复后，使用调用方提供的新默认值或重建对象覆写损坏/不兼容文档。 |
| 字段 | `Preserve` | 保留原文件与当前观察结果，不覆盖也不删除磁盘内容。 |
| 字段 | `Retry` | 重新执行一次加载尝试（适用于瞬态文件锁或外部恢复后的重试）。 |

### `GuardedDocumentRecoveryDecision` {#type-gframework-game-data-guardeddocumentrecoverydecision}

`public static class GuardedDocumentRecoveryDecision`

提供用于构造 `GuardedDocumentRecoveryDecision<T>` 的静态工厂方法，支持泛型类型推断。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GuardedDocumentRecoveryDecision<T> DeleteCorrupt<T>()` | 创建删除损坏/不兼容文档的恢复决策。 返回：删除决策。 |
| 方法 | `GuardedDocumentRecoveryDecision<T> Overwrite<T>(T replacement)` | 创建使用指定替代文档覆写损坏/不兼容文档的恢复决策。 返回：覆写决策。 |
| 方法 | `GuardedDocumentRecoveryDecision<T> Preserve<T>()` | 创建保留原文档不作写入/删除的恢复决策。 返回：保留决策。 |
| 方法 | `GuardedDocumentRecoveryDecision<T> Retry<T>()` | 创建重新尝试加载的恢复决策。 返回：重试决策。 |

### `GuardedDocumentRecoveryDecision<T>` {#type-gframework-game-data-guardeddocumentrecoverydecision-1}

`public readonly struct GuardedDocumentRecoveryDecision<T>`

表示面向强类型守卫文档槽的恢复决策结果，可在选择覆写策略时携带替代文档实例。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GuardedDocumentRecoveryDecision(GuardedDocumentRecoveryAction Action, T? Replacement)` | 表示面向强类型守卫文档槽的恢复决策结果，可在选择覆写策略时携带替代文档实例。 |
| 属性 | `GuardedDocumentRecoveryAction Action { get; init; }` | 要执行的恢复动作。 |
| 属性 | `T? Replacement { get; init; }` | 当 `Action` 为 `GuardedDocumentRecoveryAction.OverwriteWithReplacement` 时使用的替代文档实例。 |

### `GuardedDocumentSlot<T>` {#type-gframework-game-data-guardeddocumentslot-1}

`public sealed class GuardedDocumentSlot<T>`

为 `GuardedDocumentSlot<T>` 提供内置的最新优先后台合并写入、确定性防抖节流、 写前门控谓词与交互式恢复决策回调能力，无需在业务侧额外堆叠包装类。

> 适用于在宿主线程串行管理单个进度或断点文档的场景；保存或删除成功后自动刷新当前观察指纹， 拒绝覆写未成功加载、未确认恢复或已被外部并发修改的文档。 调用方保留底层存储的所有权，本类 `GuardedDocumentSlot<T>.Dispose()` 仅释放内部 `VersionedDocumentStore<T>`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GuardedDocumentSlot(IStorage storage, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | 使用 `IStorage` 与零 UTF-16 中转的 UTF-8 `ReadOnlyMemory<T>` 编解码委托初始化单文件守卫槽。 |
| 构造函数 | `GuardedDocumentSlot(IStorage storage, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | 使用存储实例、文档键与显式文本序列化/解析委托初始化单文件守卫槽。 |
| 构造函数 | `GuardedDocumentSlot(VersionedDocumentStore<T> store)` | 面向单文件版本化文档的有状态守卫槽：在 `VersionedDocumentStore<T>` 之上追踪最近一次观察到的 `DocumentLoadResult<T>` 指纹，统一串联安全读取、指纹守卫写入与指纹守卫删除。 |
| 属性 | `AutoSaveDebounceOptions? CoalesceDebounceOptions { get; set; }` | 获取或设置可选的确定性防抖与节流参数（配合 `GuardedDocumentSlot<T>.MarkDirty(long, bool)` 与 `GuardedDocumentSlot<T>.TryStepCoalescedSave(double, Func<T>, bool, Action<DocumentSaveResult>, Action<Exception>)` 使用）； 为 `null` 时表示无延迟立即刷盘。 |
| 属性 | `bool AllowLossyAutoMigration { get; set; }` | 获取或设置是否允许自动执行包含有损步骤（`SaveMigrationStep.IsLossy`）或降级步骤的迁移路径（默认 `false`）。 |
| 属性 | `bool HasPendingCoalescedWrites { get; }` | 获取后台最新优先合并写入器当前是否存在尚未完成的待写快照。 |
| 属性 | `bool IsCoalescedDirty { get; }` | 获取当前是否存在尚未入队落盘的脏标记。 |
| 属性 | `bool OffloadSerialization { get; set; }` | 获取或设置是否在后台线程池执行序列化委托（透传至底层 `VersionedDocumentStore<T>.OffloadSerialization`）。 |
| 属性 | `bool PreserveBackupSnapshot { get; set; }` | 获取或设置是否在常规覆写前将上一份已知内容保留至备份侧车文件（透传至底层 `VersionedDocumentStore<T>.PreserveBackupSnapshot`）。 |
| 属性 | `bool PreserveCorruptSnapshot { get; set; }` | 获取或设置是否在加载遇到损坏或不兼容字节时保留原始字节至损坏侧车文件（透传至底层 `VersionedDocumentStore<T>.PreserveCorruptSnapshot`）。 |
| 属性 | `DocumentLoadResult<T>? Observed { get; }` | 继承自基类或接口文档。 |
| 属性 | `DocumentLoadStatus Status { get; }` | 继承自基类或接口文档。 |
| 属性 | `Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>? RecoveryResolver { get; set; }` | 获取或设置可选的恢复决策回调，供 `GuardedDocumentSlot<T>.LoadWithRecoveryAsync(Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>, int, CancellationToken)` 在遇到损坏、不兼容或读盘失败时交互决定处置方式。 |
| 属性 | `Func<int, bool>? IsCompatibleReadVersion { get; set; }` | 获取或设置可选的兼容读取版本判定谓词（透传至底层 `VersionedDocumentStore<T>.IsCompatibleReadVersion`）。 |
| 属性 | `Func<T, bool>? CanWritePredicate { get; set; }` | 获取或设置可选的写前门控谓词；返回 `false` 时阻止 `GuardedDocumentSlot<T>.SaveAsync(T, bool, CancellationToken)` 与合并刷盘写入。 |
| 属性 | `Func<T, int, T>? PostDeserializeMigrate { get; set; }` | 获取或设置可选的反序列化后增量迁移钩子（透传至底层 `VersionedDocumentStore<T>.PostDeserializeMigrate`）。 |
| 属性 | `int? TargetVersion { get; set; }` | 获取或设置配合 `GuardedDocumentSlot<T>.MigrationGraph` 使用的目标架构版本号。 |
| 属性 | `long LastFlushedRevision { get; }` | 获取最近一次通过合并写盘通道成功提交的修订号；尚未成功落盘时为 `0`。 |
| 属性 | `SaveMigrationGraph? MigrationGraph { get; set; }` | 获取或设置可选的版本迁移有向图（透传至底层 `VersionedDocumentStore<T>.MigrationGraph`）。 |
| 属性 | `string BackupSidecarKey { get; }` | 获取当前槽位对应的备份侧车存储键。 |
| 属性 | `string BackupSidecarSuffix { get; set; }` | 获取或设置覆写前备份侧车后缀（默认 `".bak"`）。 |
| 属性 | `string CorruptSidecarKey { get; }` | 获取当前槽位对应的损坏/被拒字节侧车存储键。 |
| 属性 | `string CorruptSidecarSuffix { get; set; }` | 获取或设置损坏/被拒字节侧车后缀（默认 `".corrupt"`）。 |
| 属性 | `string VersionPropertyName { get; set; }` | 获取或设置读取 JSON 文档版本号时优先检查的根属性名。 |
| 属性 | `T? Value { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool ShouldFlushDirty(double deltaSeconds)` | 按确定性时间步长推进防抖计时器并无副作用地判断是否满足合并刷盘条件。 返回：满足刷盘条件返回 `true`。 |
| 方法 | `bool TryEnqueueCoalescedSave(T data, bool confirmRecovery, Action<DocumentSaveResult>? onCompleted, Action<Exception>? onError)` | 将不可变或独立文档快照非阻塞入队至内置最新优先合并写入器；若 `GuardedDocumentSlot<T>.CanWritePredicate` 拒绝则跳过不写入。 返回：成功入队返回 `true`；被 `GuardedDocumentSlot<T>.CanWritePredicate` 阻止时返回 `false`。 |
| 方法 | `bool TryStepCoalescedSave(double deltaSeconds, Func<T> snapshotFactory, bool confirmRecovery, Action<DocumentSaveResult>? onCompleted, Action<Exception>? onError)` | 按确定性时间步长推进防抖策略并在满足条件时构造快照入队至最新优先合并写入器； 若落盘失败、冲突或被写前谓词拒绝，将自动恢复脏标记以便后续安全重试。 返回：成功入队返回 `true`；未触发或被门控阻止返回 `false`。 |
| 方法 | `long MarkDirty(bool highPriority)` | 使用槽位内部递增修订号标记当前槽位已变脏并返回新分配的修订号。 返回：本次分配的新修订号。 |
| 方法 | `Task FlushCoalescedWritesAsync(CancellationToken cancellationToken)` | 异步等待截至调用时刻全部已入队的合并写入操作完成落盘。 返回：在待写快照完成落盘后完成的异步任务。 |
| 方法 | `Task<DocumentDeleteResult> DeleteObservedAsync(bool confirmRecovery, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<DocumentLoadResult<T>> LoadBackupAsync(CancellationToken cancellationToken)` | 异步读取并解析当前槽位对应的备份侧车文档（不修改当前主文档观察指纹）。 返回：备份侧车文档的完整加载结果。 |
| 方法 | `Task<DocumentLoadResult<T>> LoadWithRecoveryAsync(Func<DocumentLoadResult<T>, CancellationToken, Task<GuardedDocumentRecoveryDecision<T>>>? recoveryResolver, int maxRecoveryAttempts, CancellationToken cancellationToken)` | 异步加载文档并在遇到损坏、不兼容或读取失败时通过恢复决策回调驱动重试、保留、覆写替代文档或删除损坏文件。 返回：恢复处置完成后的最新文档加载结果。 |
| 方法 | `Task<DocumentSaveResult> SaveAsync(T data, bool confirmRecovery, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `ValueTask DisposeAsync()` | 优雅排空后台合并写入队列的最后一份快照并释放底层版本化文档存储器。 返回：在队列排空且资源释放完成后完成的异步释放任务。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void EnqueueCoalescedSave(T data, bool confirmRecovery, Action<DocumentSaveResult>? onCompleted, Action<Exception>? onError)` | 将文档快照非阻塞入队至内置最新优先合并写入器（受 `GuardedDocumentSlot<T>.CanWritePredicate` 约束）。 |
| 方法 | `void MarkDirty(long revision, bool highPriority)` | 使用显式单调修订号标记当前槽位已变脏；若修订号不高于已落盘修订号则短路跳过。 |
| 方法 | `void ResetDebounceState()` | 重置防抖脏态与计时器（保留当前 `GuardedDocumentSlot<T>.CoalesceDebounceOptions` 配置）。 递增防抖代次以隔离重置前仍在途的旧写入完成回调，防止旧修订号覆盖新基线。 |

### `GuardedSaveLoadSnapshot<TProfile, TCheckpoint>` {#type-gframework-game-data-guardedsaveloadsnapshot-2}

`public readonly struct GuardedSaveLoadSnapshot<TProfile, TCheckpoint>`

表示主档案槽与局内断点槽一次联合加载的不可变快照结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GuardedSaveLoadSnapshot(DocumentLoadResult<TProfile> Profile, DocumentLoadResult<TCheckpoint> Checkpoint)` | 表示主档案槽与局内断点槽一次联合加载的不可变快照结果。 |
| 属性 | `DocumentLoadResult<TCheckpoint> Checkpoint { get; init; }` | 局内断点槽的加载结果。 |
| 属性 | `DocumentLoadResult<TProfile> Profile { get; init; }` | 主档案槽的加载结果。 |

### `GuardedSaveWorkflow` {#type-gframework-game-data-guardedsaveworkflow}

`public sealed class GuardedSaveWorkflow`

为非泛型多槽位 `GuardedSaveWorkflow` 提供按槽位维度的最新优先后台合并写入、 确定性防抖节流、写前门控谓词、批量加载恢复决策回调与优雅异步排空释放。

> 所有类型擦除均通过静态泛型适配器在注册期完成，全程零反射且完全兼容 NativeAOT。 每个已注册槽位拥有独立异步串行闸门，并追踪槽位写入版本与观察指纹以防止跨会话误删新写入数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GuardedSaveWorkflow()` | — |
| 属性 | `bool AnyRequiresRecovery { get; }` | 获取任意已注册槽位是否处于损坏或不兼容版本、需要玩家确认恢复的状态。 |
| 属性 | `bool HasPendingCleanups { get; }` | 获取是否存在上一轮两阶段结算遗留的待重试槽位清理。 |
| 属性 | `Func<string, bool>? CanSaveSlotPredicate { get; set; }` | 获取或设置可选的按槽位写前门控谓词；返回 `false` 时阻止对应槽位的保存与合并刷盘写入。 |
| 属性 | `Func<string, DocumentLoadStatus, CancellationToken, Task<GuardedDocumentRecoveryAction>>? RecoveryResolver { get; set; }` | 获取或设置可选的按槽位恢复决策回调，供 `GuardedSaveWorkflow.LoadAllWithRecoveryAsync(Func<string, DocumentLoadStatus, CancellationToken, Task<GuardedDocumentRecoveryAction>>, int, CancellationToken)` 在遇到损坏、不兼容或读取失败时决定处置方式。 |
| 属性 | `IReadOnlyList<string> PendingCleanupSlotIds { get; }` | 获取当前待重试清理的槽位标识只读列表。 |
| 属性 | `IReadOnlyList<string> SlotIds { get; }` | 获取按注册顺序排列的只读槽位标识列表。 |
| 属性 | `IReadOnlyList<string> SlotsRequiringRecovery { get; }` | 获取当前全部处于需要确认恢复状态的槽位标识列表。 |
| 方法 | `bool ContainsSlot(string slotId)` | 检查指定标识的槽位是否已注册。 返回：已注册返回 `true`，否则返回 `false`。 |
| 方法 | `bool IsSlotDirty(string slotId)` | 获取指定槽位当前是否存在尚未入队落盘的脏标记。 返回：处于脏态返回 `true`。 |
| 方法 | `bool ShouldFlushSlot(string slotId, double deltaSeconds)` | 按确定性时间步长推进指定槽位的防抖计时器并无副作用地判断是否满足刷盘条件（含 `GuardedSaveWorkflow.CanSaveSlotPredicate` 门控）。 返回：满足刷盘条件返回 `true`。 |
| 方法 | `bool SlotRequiresRecovery(string slotId)` | 检查指定槽位是否处于需要确认恢复的状态。 返回：处于损坏或不兼容版本状态时返回 `true`。 |
| 方法 | `bool TryEnqueueCoalescedSave<T>(string slotId, T data, bool confirmRecovery, Action<DocumentSaveResult>? onCompleted, Action<Exception>? onError)` | 将指定命名槽位的文档快照非阻塞入队至最新优先后台合并写入通道（受 `GuardedSaveWorkflow.CanSaveSlotPredicate` 约束）。 返回：成功入队返回 `true`；被 `GuardedSaveWorkflow.CanSaveSlotPredicate` 拒绝返回 `false`。 |
| 方法 | `bool TryGetSlot<T>(string slotId, out IGuardedDocumentSlot<T>? slot)` | 尝试按标识与期望文档类型获取已注册的守卫槽位。 返回：槽位存在且类型匹配时返回 `true`。 |
| 方法 | `bool TryStepCoalescedSave<T>(string slotId, double deltaSeconds, Func<T> snapshotFactory, bool confirmRecovery, Action<DocumentSaveResult>? onCompleted, Action<Exception>? onError)` | 按确定性时间步长推进指定槽位的防抖策略并在满足条件时构造快照入队至最新优先后台合并写入通道； 落盘失败或冲突时自动恢复该槽位脏态以便后续安全重试。 返回：成功入队返回 `true`；未触发或被门控阻止返回 `false`。 |
| 方法 | `bool UnregisterSlot(string slotId, bool disposeIfOwned)` | 按标识移除已注册的守卫文档槽位。 返回：成功移除返回 `true`；未找到返回 `false`。 |
| 方法 | `DocumentLoadStatus GetSlotStatus(string slotId)` | 获取指定槽位最近一次观察到的文档加载状态。 返回：槽位当前状态。 |
| 方法 | `GuardedSaveWorkflow ConfigureSlotDebounce(string slotId, AutoSaveDebounceOptions? options)` | 为指定命名槽位配置自动合并刷盘防抖与节流窗口参数；传入 `null` 表示无延迟立即刷盘。 返回：当前工作流实例，支持链式调用。 |
| 方法 | `GuardedSaveWorkflow RegisterSlot<T>(string slotId, IGuardedDocumentSlot<T> slot, bool ownsSlot)` | 注册一个命名守卫文档槽位，支持链式调用。 返回：当前工作流实例。 |
| 方法 | `IGuardedDocumentSlot<T> GetSlot<T>(string slotId)` | 按标识与期望文档类型获取已注册的守卫槽位。 返回：对应的强类型 `IGuardedDocumentSlot<T>` 实例。 |
| 方法 | `long MarkSlotDirty(string slotId, bool highPriority)` | 使用内部递增修订号标记指定槽位已变脏并返回新分配的修订号。 返回：新分配的单调修订号。 |
| 方法 | `T? GetValue<T>(string slotId)` | 获取指定槽位最近一次有效加载或保存的文档实例。 返回：当前有效文档实例；缺失或无效时返回 `null`。 |
| 方法 | `Task FlushAllCoalescedWritesAsync(CancellationToken cancellationToken)` | 异步等待全部已注册槽位当前已入队的后台合并写入完成落盘。 返回：所有槽位排空后完成的异步任务。 |
| 方法 | `Task FlushSlotCoalescedWritesAsync(string slotId, CancellationToken cancellationToken)` | 异步等待指定槽位当前已入队的全部后台合并写入完成落盘。 返回：等待完成的异步任务。 |
| 方法 | `Task<DocumentDeleteResult> DeleteSlotAsync(string slotId, bool confirmRecovery, CancellationToken cancellationToken)` | 在确认槽位指纹未发生外部变更后安全删除指定命名槽位；若槽位已缺失则视为成功无操作。 返回：删除结果。 |
| 方法 | `Task<DocumentLoadResult<T>> LoadSlotAsync<T>(string slotId, CancellationToken cancellationToken)` | 异步加载指定命名槽位并刷新其观察状态与指纹。 返回：完整的文档加载结果。 |
| 方法 | `Task<DocumentSaveResult> SaveSlotAsync<T>(string slotId, T data, bool confirmRecovery, CancellationToken cancellationToken)` | 依据指定命名槽位最近一次观察到的指纹执行受保护保存。 返回：保存结果。 |
| 方法 | `Task<GuardedSlotSettlementResult> SettleAsync<TPrimary>(string primarySlotId, TPrimary primaryData, IReadOnlyList<string>? clearSlotIds, bool confirmRecovery, CancellationToken cancellationToken)` | 执行多槽位两阶段安全结算：先在写入主槽位前捕获待清理槽位的写入版本与观察指纹， 第一阶段受保护持久化主槽位；仅当主槽位保存成功后，第二阶段依次校验并清理 `clearSlotIds` 中版本与指纹仍未发生变化的临时/断点槽位。 若某槽位在主槽位写入期间已被更新，将返回冲突并保留较新进度； 若删除本身因 I/O 失败，将登记待重试清理记录供 `GuardedSaveWorkflow.RetryPendingCleanupsAsync(bool, CancellationToken)` 安全重试。 返回：包含主槽位保存结果与各清理槽位结果的两阶段结算结果。 |
| 方法 | `Task<IReadOnlyDictionary<string, DocumentDeleteResult>> RetryPendingCleanupsAsync(bool confirmRecovery, CancellationToken cancellationToken)` | 仅当各待清理槽位的注册实例、写入版本与观察指纹仍与结算记录一致时，安全重试所有待清理槽位的删除； 若某槽位已被注销或替换，将自动剪除过期记录；若已被重新写入新进度，则返回冲突并保留新进度。 返回：各待清理槽位的重试删除结果映射。 |
| 方法 | `Task<IReadOnlyDictionary<string, DocumentLoadStatus>> LoadAllAsync(CancellationToken cancellationToken)` | 按注册顺序加载全部已注册槽位，并返回各槽位的加载状态快照。 返回：槽位标识到加载状态的只读字典。 |
| 方法 | `Task<IReadOnlyDictionary<string, DocumentLoadStatus>> LoadAllWithRecoveryAsync(Func<string, DocumentLoadStatus, CancellationToken, Task<GuardedDocumentRecoveryAction>>? recoveryResolver, int maxRecoveryAttempts, CancellationToken cancellationToken)` | 按注册顺序加载全部已注册槽位，并对状态为损坏、不兼容版本或读取失败的槽位依次执行恢复决策回调 （支持保留、重试与确认删除损坏主文档）。 返回：各槽位完成恢复处置后的最终加载状态映射。 |
| 方法 | `ValueTask DisposeAsync()` | 优雅排空全部槽位的后台合并写入队列，再关闭并按所有权释放所有已注册槽位。 返回：排空并释放完成后结束的异步释放任务。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void EnqueueCoalescedSave<T>(string slotId, T data, bool confirmRecovery, Action<DocumentSaveResult>? onCompleted, Action<Exception>? onError)` | 将指定命名槽位的文档快照非阻塞入队至最新优先后台合并写入通道。 |
| 方法 | `void MarkSlotDirty(string slotId, long revision, bool highPriority)` | 使用显式单调修订号标记指定槽位已变脏；若不高于该槽位最近已落盘修订号则短路跳过。 |

### `GuardedSaveWorkflow<TProfile, TCheckpoint>` {#type-gframework-game-data-guardedsaveworkflow-2}

`public sealed class GuardedSaveWorkflow<TProfile, TCheckpoint>`

协调主档案（Profile）与局内断点（Checkpoint）两个 `IGuardedDocumentSlot<T>` 的单文件守卫存档工作流， 统一管理加载、恢复确认状态、受保护保存、代际自动存档合并、防抖节流与高优先级直通刷盘、双阶段结算与断点清理， 避免游戏侧重复编排双槽状态机。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GuardedSaveWorkflow(IGuardedDocumentSlot<TProfile> profileSlot, IGuardedDocumentSlot<TCheckpoint> checkpointSlot, AutoSaveDebounceOptions? debounceOptions, Func<bool>? canSavePredicate, bool ownsSlots)` | 使用守卫槽位、可选自动存档防抖配置与可选保存门控谓词初始化单文件守卫存档工作流。 |
| 构造函数 | `GuardedSaveWorkflow(IGuardedDocumentSlot<TProfile> profileSlot, IGuardedDocumentSlot<TCheckpoint> checkpointSlot, bool ownsSlots)` | 协调主档案（Profile）与局内断点（Checkpoint）两个 `IGuardedDocumentSlot<T>` 的单文件守卫存档工作流， 统一管理加载、恢复确认状态、受保护保存、代际自动存档合并、防抖节流与高优先级直通刷盘、双阶段结算与断点清理， 避免游戏侧重复编排双槽状态机。 |
| 属性 | `AutoSaveDebounceOptions? AutoSaveDebounce { get; set; }` | 获取或设置可选的自动存档防抖与节流参数；为 `null` 时禁用防抖延迟。 |
| 属性 | `bool AnyRequiresRecovery { get; }` | 获取主档案、断点或任意已注册扩展槽位中是否任一项需要玩家确认恢复。 |
| 属性 | `bool CheckpointRequiresRecovery { get; }` | 获取局内断点槽是否处于损坏或不兼容版本、需要玩家确认恢复的状态。 |
| 属性 | `bool HasPendingCheckpointCleanup { get; }` | 获取上一轮双阶段结算是否因主档案已提交但断点清理未完成而仍存在待重试的断点清理。 |
| 属性 | `bool HasValidCheckpoint { get; }` | 获取当前是否存在有效的局内断点文档。 |
| 属性 | `bool IsAutoSaveDirty { get; }` | 获取当前是否存在尚未刷盘的自动存档脏标记。 |
| 属性 | `bool ProfileRequiresRecovery { get; }` | 获取主档案槽是否处于损坏或不兼容版本、需要玩家确认恢复的状态。 |
| 属性 | `Func<bool>? CanSavePredicate { get; set; }` | 获取或设置可选的保存允许谓词；返回 `false` 时阻止自动存档刷盘并保留脏标记等待条件恢复。 |
| 属性 | `IGuardedDocumentSlot<TCheckpoint> CheckpointSlot { get; }` | 获取底层抽象接口类型的局内断点守卫槽，支持任意 `IGuardedDocumentSlot<T>` 实现。 |
| 属性 | `IGuardedDocumentSlot<TProfile> ProfileSlot { get; }` | 获取底层抽象接口类型的主档案守卫槽，支持任意 `IGuardedDocumentSlot<T>` 实现。 |
| 属性 | `IReadOnlyList<string> AuxiliarySlotIds { get; }` | 获取已注册扩展槽位的只读标识列表。 |
| 属性 | `long CheckpointGeneration { get; }` | 获取当前局内断点会话代际编号；每次调用 `GuardedSaveWorkflow<T1, T2>.BeginSessionAsync(CancellationToken)`、`GuardedSaveWorkflow<T1, T2>.ClearCheckpointAsync(bool, CancellationToken)` 或 `GuardedSaveWorkflow<T1, T2>.SettleAsync(T, bool, bool, CancellationToken)` 都会递增，使旧局内仍在队列中的自动存档自动失效。 |
| 属性 | `long LastFlushedAutoSaveRevision { get; }` | 获取最近一次已成功落盘的自动存档修订号；尚未成功落盘时为 `0`。 |
| 属性 | `Task PendingAutoSaveTask { get; }` | 获取当前在途自动存档队列的异步任务，供切场景或宿主退出前等待落盘完成。 |
| 属性 | `TCheckpoint? Checkpoint { get; }` | 获取最近一次有效加载或保存的局内断点实例。 |
| 属性 | `TProfile? Profile { get; }` | 获取最近一次有效加载或保存的主档案实例。 |
| 方法 | `bool ShouldFlushAutoSave(double deltaSeconds)` | 按确定性时间步长推进防抖计时器并判断是否满足自动存档刷盘条件（不消耗脏标记，便于纯判定与测试）。 返回：满足刷盘条件返回 `true`。 |
| 方法 | `bool TryEnqueueAutoSave(TCheckpoint checkpoint, long revision, out Task autoSaveTask, bool highPriority, Action<DocumentSaveResult>? onCompleted)` | 尝试以显式修订号与优先级策略入队自动存档： 修订号与最近已成功落盘版本一致时短路跳过；`highPriority` 为 `true` 时绕过全部防抖时间窗立即刷盘； 常规请求受 `GuardedSaveWorkflow<T1, T2>.AutoSaveDebounce` 最小间隔约束且统一受 `GuardedSaveWorkflow<T1, T2>.CanSavePredicate` 门控。 返回：成功入队返回 `true`；被短路、节流或谓词门控阻止时返回 `false`。 |
| 方法 | `bool TryFlushAutoSaveImmediate(Func<TCheckpoint> snapshotFactory, out Task autoSaveTask, long? revision, Action<DocumentSaveResult>? onCompleted)` | 执行高优先级立即刷盘：绕过防抖空闲与最小间隔限制，但仍遵循修订号短路、会话代际隔离与 `GuardedSaveWorkflow<T1, T2>.CanSavePredicate` 门控。 返回：成功入队返回 `true`；被修订号短路、代际切换或谓词门控阻止时返回 `false`。 |
| 方法 | `bool TryStepAutoSave(double deltaSeconds, Func<TCheckpoint> snapshotFactory, out Task autoSaveTask, Action<DocumentSaveResult>? onCompleted)` | 按确定性时间步长推进防抖策略并在满足条件时构造快照并入队自动存档； 若修订号未变化、尚在防抖窗口内、快照构造期间会话代际发生切换或 `GuardedSaveWorkflow<T1, T2>.CanSavePredicate` 返回 `false`， 则不触发写盘并将 `autoSaveTask` 置为 `Task.CompletedTask`。 返回：成功触发刷盘返回 `true`；未触发返回 `false`。 |
| 方法 | `GuardedSaveWorkflow<TProfile, TCheckpoint> RegisterSlot<TSlot>(string slotId, IGuardedDocumentSlot<TSlot> slot, bool ownsSlot)` | 向当前双槽工作流注册额外的命名守卫文档槽位（如 MetaProgress、Campaign、Codex）， 使其参与 `GuardedSaveWorkflow<T1, T2>.LoadAllAsync(CancellationToken)`、`GuardedSaveWorkflow<T1, T2>.AnyRequiresRecovery` 与统一释放生命周期。 返回：当前工作流实例，支持链式调用。 |
| 方法 | `IGuardedDocumentSlot<TSlot> GetSlot<TSlot>(string slotId)` | 获取已注册的命名扩展守卫槽位。 返回：对应的强类型守卫槽位实例。 |
| 方法 | `Task EnqueueAutoSave(TCheckpoint checkpoint, Action<DocumentSaveResult>? onCompleted)` | 将局内断点加入代际合并自动存档队列；若当前已有在途写入则仅保留最新待写入快照， 且当会话代际变化（如已开新局或已进入结算）时自动跳过过期快照，不覆盖新局数据。 返回：表示当前自动存档排空批次的任务。 |
| 方法 | `Task<DocumentDeleteResult> ClearCheckpointAsync(bool confirmRecovery, CancellationToken cancellationToken)` | 在确认断点指纹未发生外部变更后安全删除当前局内断点；若断点本身已缺失则视为成功无操作。 返回：删除结果。 |
| 方法 | `Task<DocumentDeleteResult> DeleteSlotAsync(string slotId, bool confirmRecovery, CancellationToken cancellationToken)` | 安全删除已注册的命名扩展槽位。 返回：删除结果。 |
| 方法 | `Task<DocumentDeleteResult> RetryPendingCheckpointCleanupAsync(bool confirmRecovery, CancellationToken cancellationToken)` | 仅当待清理结算记录绑定的会话代际、断点写入版本与观察指纹仍与当前状态一致时，安全重试该次结算遗留的断点清理； 若已开启新会话或写入了新断点（即便内容指纹相同），则返回冲突而不删除未结算的新进度。 返回：重试删除结果。 |
| 方法 | `Task<DocumentSaveResult> SaveCheckpointAsync(TCheckpoint checkpoint, bool confirmRecovery, CancellationToken cancellationToken)` | 依据局内断点槽最近一次观察到的指纹执行受保护保存，并与后台自动存档队列串行化，避免并发写入交错破坏槽位状态。 返回：断点保存结果。 |
| 方法 | `Task<DocumentSaveResult> SaveProfileAsync(TProfile profile, bool confirmRecovery, CancellationToken cancellationToken)` | 依据主档案槽最近一次观察到的指纹执行受保护保存。 返回：主档案保存结果。 |
| 方法 | `Task<DocumentSaveResult> SaveSlotAsync<TSlot>(string slotId, TSlot data, bool confirmRecovery, CancellationToken cancellationToken)` | 对已注册的命名扩展槽位执行受保护保存。 返回：保存结果。 |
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

### `GuardedSlotSettlementResult` {#type-gframework-game-data-guardedslotsettlementresult}

`public sealed class GuardedSlotSettlementResult`

多槽位两阶段结算（先受保护提交主槽位，再按需清理指定临时或断点槽位）的结构化结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GuardedSlotSettlementResult(DocumentSaveResult PrimarySaveResult, IReadOnlyDictionary<string, DocumentDeleteResult> CleanupResults)` | 多槽位两阶段结算（先受保护提交主槽位，再按需清理指定临时或断点槽位）的结构化结果。 |
| 属性 | `bool FullySettled { get; }` | 获取主槽位保存与全部请求清理槽位是否均已完成。 |
| 属性 | `bool PrimarySaved { get; }` | 获取第一阶段主槽位是否保存成功。 |
| 属性 | `DocumentSaveResult PrimarySaveResult { get; init; }` | 第一阶段主槽位的受保护保存结果。 |
| 属性 | `IReadOnlyDictionary<string, DocumentDeleteResult> CleanupResults { get; init; }` | 第二阶段各待清理槽位标识到删除结果的映射；未请求清理或第一阶段失败时为空映射。 |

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

使用 `Text.Json` 源生成元数据将稳定存档信封编码为 UTF-8 JSON，完全零反射并兼容 NativeAOT 与裁剪。 拒绝重复属性名、尾随令牌及超过 64 层的嵌套，不启用任何受文件控制的 CLR 类型激活；未知载荷字段在转换期间得以保留。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `JsonSaveDocumentCodec(IJsonTypeInfoResolver typeInfoResolver)` | 使用显式 `IJsonTypeInfoResolver`（例如源生成 `JsonSerializerContext`）创建零反射存档编解码器。 |
| 构造函数 | `JsonSaveDocumentCodec(JsonSerializerOptions options)` | 使用已配置显式 `IJsonTypeInfoResolver` 的 `JsonSerializerOptions` 创建零反射存档编解码器。 |
| 属性 | `JsonSerializerOptions PayloadOptions { get; }` | 获取用于载荷 DTO 转换的 `JsonSerializerOptions`。 |
| 方法 | `JsonObject SerializeData<T>(T data)` | 继承自基类或接口文档。 |
| 方法 | `JsonObject SerializeData<T>(T data, JsonTypeInfo<T> jsonTypeInfo)` | 使用调用方显式提供的 `JsonTypeInfo<T>` 将游戏 DTO 转换为 JSON 对象。 返回：拥有独立所有权的 `JsonObject`。 |
| 方法 | `JsonSaveDocumentCodec Create(IJsonTypeInfoResolver typeInfoResolver)` | 使用指定的 `IJsonTypeInfoResolver` 创建零反射存档编解码器。 返回：配置完成的 `JsonSaveDocumentCodec` 实例。 |
| 方法 | `JsonSaveDocumentCodec Create(JsonSerializerOptions options)` | 使用已配置类型解析器的 `JsonSerializerOptions` 创建零反射存档编解码器。 返回：配置完成的 `JsonSaveDocumentCodec` 实例。 |
| 方法 | `SaveDocument Decode(StorageSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `StorageSnapshot Encode(SaveDocument document)` | 继承自基类或接口文档。 |
| 方法 | `T DeserializeData<T>(JsonObject data)` | 继承自基类或接口文档。 |
| 方法 | `T DeserializeData<T>(JsonObject data, JsonTypeInfo<T> jsonTypeInfo)` | 使用调用方显式提供的 `JsonTypeInfo<T>` 将 JSON 对象反序列化为当前 DTO。 返回：新构造的非空 DTO 实例。 |

### `SaveCatalogDocument` {#type-gframework-game-data-savecatalogdocument}

`public static class SaveCatalogDocument`

提供 AOT 兼容且向后兼容旧版裸数组 JSON 的 `SaveCatalogDocument<T>` 编解码辅助方法。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `DocumentParseResult<SaveCatalogDocument<TEntry>> ParseJsonEnvelope<TEntry>(string rawJson, Func<string, DocumentParseResult<List<TEntry>>> parseEntriesJson)` | 解析带头部封装或旧版无头部 JSON（如裸数组 `[...]`）为 `SaveCatalogDocument<T>`。 返回：文档解析结果。 |
| 方法 | `DocumentParseResult<SaveCatalogDocument<TEntry>> ParseJsonEnvelopeUtf8<TEntry>(ReadOnlyMemory<byte> rawJsonUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<List<TEntry>>> parseEntriesJsonUtf8)` | 从 UTF-8 字节解析带头部封装或旧版无头部 JSON 为 `SaveCatalogDocument<T>`。 返回：文档解析结果。 |
| 方法 | `ReadOnlyMemory<byte> SerializeJsonEnvelopeUtf8<TEntry>(SaveCatalogDocument<TEntry> document, Func<IReadOnlyList<TEntry>, ReadOnlyMemory<byte>> serializeEntriesJsonUtf8)` | 将 `SaveCatalogDocument<T>` 序列化为包含 `header` 与 `entries` 的 UTF-8 字节序列。 返回：封装后的 UTF-8 JSON 字节序列。 |
| 方法 | `string SerializeJsonEnvelope<TEntry>(SaveCatalogDocument<TEntry> document, Func<IReadOnlyList<TEntry>, string> serializeEntriesJson)` | 将 `SaveCatalogDocument<T>` 序列化为包含 `header` 与 `entries` 的 UTF-8 JSON 字符串。 返回：封装后的 JSON 字符串。 |

### `SaveCatalogDocument<TEntry>` {#type-gframework-game-data-savecatalogdocument-1}

`public sealed class SaveCatalogDocument<TEntry>`

表示包含可选 `SaveCatalogHeader` 与目录条目列表的完整存档目录文档。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveCatalogDocument()` | — |
| 属性 | `IReadOnlyList<TEntry> Entries { get; set; }` | 获取或设置目录索引条目列表。 |
| 属性 | `SaveCatalogHeader Header { get; set; }` | 获取或设置目录头部元数据。 |

### `SaveCatalogHeader` {#type-gframework-game-data-savecatalogheader}

`public sealed class SaveCatalogHeader`

表示多槽位存档目录的可选头部元数据，用于随目录索引一并持久化格式版本、当前活跃槽位与扩展键值元数据。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveCatalogHeader()` | — |
| 属性 | `DateTimeOffset? UpdatedAtUtc { get; set; }` | 获取或设置目录头部最近一次更新的 UTC 时间戳（可选）。 |
| 属性 | `IDictionary<string, string> Metadata { get; set; }` | 获取或设置自定义扩展元数据键值表（按序比较键名）。 |
| 属性 | `int FormatVersion { get; set; }` | 获取或设置目录头部的格式版本号（默认 `1`）。 |
| 属性 | `string? ActiveSlotId { get; set; }` | 获取或设置最近活跃或选中的槽位标识（可选）。 |
| 方法 | `SaveCatalogHeader Clone()` | 创建当前目录头部的深拷贝副本，避免调用方修改影响存储器内部快照。 返回：独立的 `SaveCatalogHeader` 副本。 |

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

通用多槽位存档目录与独立槽位载荷协调器： 基于 `GuardedDocumentSlot<T>` 管理一份目录索引文档（支持可选 `SaveCatalogHeader` 头部元数据） 与多份独立槽位载荷文档，写入时先落盘载荷再更新目录，删除时先持久化目录再清理载荷，避免出现指向缺失载荷的悬空目录项。

> 线程安全契约：内部通过内置非重入 `SemaphoreSlim` 与基于规范化底层存储与目录键的进程内跨实例协调锁 串行化所有异步读写与维护操作，防止并发保存与孤立载荷清理之间出现 TOCTOU 竞态； 同时通过不可变快照暴露 `SaveCatalogStore<T1, T2>.Entries`、`SaveCatalogStore<T1, T2>.Header` 与 `SaveCatalogStore<T1, T2>.FindEntry(string)` 的无锁只读视图。 调用方保留底层 `IStorage` 的所有权，`SaveCatalogStore<T1, T2>.Dispose()` 仅释放内部目录文档槽与并发闸门。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveCatalogStore(IStorage storage, string catalogKey, Func<IReadOnlyList<TEntry>, ReadOnlyMemory<byte>> serializeCatalogUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<List<TEntry>>> parseCatalogUtf8, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, ReadOnlyMemory<byte>> serializePayloadUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<TPayload>> parsePayloadUtf8, ILogger? logger)` | 使用共享存储、目录文档键以及零 UTF-16 中转的 UTF-8 `ReadOnlyMemory<T>` 编解码委托初始化多槽位存档目录存储器。 |
| 构造函数 | `SaveCatalogStore(IStorage storage, string catalogKey, Func<IReadOnlyList<TEntry>, string> serializeCatalog, Func<string, DocumentParseResult<List<TEntry>>> parseCatalog, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, string> serializePayload, Func<string, DocumentParseResult<TPayload>> parsePayload, ILogger? logger)` | 使用共享存储、目录文档键以及文本编解码委托初始化多槽位存档目录存储器。 |
| 构造函数 | `SaveCatalogStore(IStorage storage, string catalogKey, SaveCatalogStoreCodec<TEntry, TPayload> codec, ILogger? logger)` | 使用 `SaveCatalogStoreCodec<T1, T2>` 初始化支持可选目录头部元数据的多槽位存档目录存储器。 |
| 属性 | `bool AllowLossyPayloadAutoMigration { get; set; }` | 获取或设置是否允许对槽位载荷自动执行有损或降级迁移路径（默认 `false`）。 |
| 属性 | `bool OffloadSerialization { get; set; }` | 获取或设置是否在后台线程池执行目录索引与各槽位载荷的序列化委托，避免大体积存档阻塞渲染或 UI 线程（默认 `false`）。 |
| 属性 | `bool SupportsHeaderPersistence { get; }` | 获取当前存储实例是否支持持久化 `SaveCatalogHeader` 目录头部元数据 （使用 `SaveCatalogStoreCodec<T1, T2>` 构造时为 `true`，使用旧版仅条目委托构造函数时为 `false`）。 |
| 属性 | `DocumentLoadStatus CatalogStatus { get; }` | 获取目录文档槽最近一次加载状态。 |
| 属性 | `Func<TEntry, bool>? IsPinnedPredicate { get; set; }` | 获取或设置用于判定目录条目是否被固定（不可被保留策略驱逐）的可选谓词；返回 `true` 的条目受保护不被驱逐。 |
| 属性 | `IComparer<TEntry>? EvictionOrderComparer { get; set; }` | 获取或设置可选的保留驱逐排序比较器；较小（较旧）的未固定条目将优先被驱逐。 为 `null` 时按目录条目的登记先后顺序（FIFO）从最早条目开始驱逐。 |
| 属性 | `int? MaxEntries { get; set; }` | 获取或设置目录允许保留的最大条目数量上限；为 `null` 时不限制条目数。 |
| 属性 | `int? PayloadTargetVersion { get; set; }` | 获取或设置配合 `SaveCatalogStore<T1, T2>.PayloadMigrationGraph` 使用的目标槽位载荷版本号； 为 `null` 时自动推断迁移图中声明的最高目标版本。 |
| 属性 | `IReadOnlyList<TEntry> Entries { get; }` | 获取当前内存缓存的目录条目不可变只读视图。 |
| 属性 | `SaveCatalogHeader Header { get; }` | 获取当前目录头部元数据的深拷贝副本。 |
| 属性 | `SaveMigrationGraph? PayloadMigrationGraph { get; set; }` | 获取或设置可选的槽位载荷版本迁移有向图；配置后在 `SaveCatalogStore<T1, T2>.LoadSlotAsync(string, CancellationToken)` 与 `SaveCatalogStore<T1, T2>.InspectAllSlotsAsync(CancellationToken)` 读取旧版本 JSON 载荷时透明执行内存迁移。 |
| 属性 | `string PayloadVersionPropertyName { get; set; }` | 获取或设置读取槽位载荷 JSON 版本号时优先检查的根属性名（默认 `"version"`）。 |
| 方法 | `Task<bool> DeleteSlotAsync(string slotId, bool confirmRecovery, CancellationToken cancellationToken)` | 安全删除指定槽位：先持久化移除该槽位后的目录索引，再清理底层载荷文件； 若目录更新失败或发生取消/异常，则还原内存条目并保留底层载荷文件。 返回：成功移除并持久化目录返回 `true`。 |
| 方法 | `Task<bool> SaveSlotAsync(TEntry entry, TPayload payload, bool confirmRecovery, CancellationToken cancellationToken)` | 写入或覆盖指定槽位：首次操作前自动加载已有目录以防覆盖其他槽位，强制槽位标识与载荷存储键一对一归属， 先原子持久化独立载荷文档，再更新并持久化目录索引；若配置了 `SaveCatalogStore<T1, T2>.MaxEntries` 则自动执行未固定条目保留驱逐。 若目录落盘失败或被取消/抛异常，则回滚内存目录并尽力恢复原载荷快照。 返回：载荷与目录均持久化成功返回 `true`。 |
| 方法 | `Task<bool> UpdateCatalogHeaderAsync(Action<SaveCatalogHeader> updateHeader, bool confirmRecovery, CancellationToken cancellationToken)` | 仅更新目录头部元数据（`SaveCatalogHeader`）并持久化目录索引，不读取也不重写任何槽位载荷文件。 返回：目录头部更新并持久化成功返回 `true`。 |
| 方法 | `Task<bool> UpdateEntryMetadataAsync(string slotId, Func<TEntry, TEntry> updateEntry, bool confirmRecovery, CancellationToken cancellationToken)` | 仅更新目录中指定槽位的条目元数据并持久化目录索引，不读取也不重写对应的底层载荷文件。 返回：成功更新并持久化目录返回 `true`；槽位不存在或目录写入失败返回 `false`。 |
| 方法 | `Task<DocumentLoadStatus> LoadCatalogAsync(CancellationToken cancellationToken)` | 从底层存储加载或刷新多槽位目录索引与头部元数据。 返回：目录文档加载状态。 |
| 方法 | `Task<DocumentSaveResult> SaveSlotWithResultAsync(TEntry entry, TPayload payload, bool confirmRecovery, CancellationToken cancellationToken)` | 写入或覆盖指定槽位并返回完整的 `DocumentSaveResult`（区分 `DocumentSaveStatus.Saved`、 `DocumentSaveStatus.Conflict` 与 `DocumentSaveStatus.WriteFailed` 及底层异常）， 便于上层向玩家展示精确的保存冲突或磁盘 I/O 失败原因。 返回：包含保存状态、指纹与可选异常详情的结构化结果。 |
| 方法 | `Task<IReadOnlyDictionary<string, SaveCatalogSlotStatus>> InspectAllSlotsAsync(CancellationToken cancellationToken)` | 批量巡检目录内所有槽位的载荷健康状态。 返回：以槽位标识为键、健康状态为值的只读字典。 |
| 方法 | `Task<IReadOnlyList<string>> ApplyRetentionAsync(bool confirmRecovery, CancellationToken cancellationToken)` | 按当前 `SaveCatalogStore<T1, T2>.MaxEntries`、`SaveCatalogStore<T1, T2>.IsPinnedPredicate` 与 `SaveCatalogStore<T1, T2>.EvictionOrderComparer` 执行一次显式保留策略驱逐，仅移除未固定的较旧条目并清理其载荷文件。 返回：本次成功驱逐的槽位标识列表（按驱逐先后顺序）。 |
| 方法 | `Task<SaveCatalogSlotLoadResult<TEntry, TPayload>> LoadSlotAsync(string slotId, CancellationToken cancellationToken)` | 按槽位标识加载并校验独立载荷文档（支持透明迁移），隔离损坏与过期版本而不抛出异常。 返回：包含槽位状态、目录条目与载荷的结构化结果。 |
| 方法 | `Task<SaveCatalogSweepResult> SweepOrphanPayloadsAsync(string payloadDirectory, Func<string, bool>? predicate, CancellationToken cancellationToken)` | 扫描指定存储目录，清理未被任何当前活跃目录条目引用且非目录索引自身的孤立载荷文件。 返回：包含扫描总数、已清理键列表与失败键列表的结果对象。 |
| 方法 | `TEntry? FindEntry(string slotId)` | 按槽位标识查找当前目录条目（忽略大小写，线程安全无锁读取）。 返回：匹配的目录条目；未找到返回 `null`。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |

### `SaveCatalogStoreCodec` {#type-gframework-game-data-savecatalogstorecodec}

`public static class SaveCatalogStoreCodec`

提供创建 `SaveCatalogStoreCodec<T1, T2>` 的静态工厂方法，支持自定义文档编解码与向后兼容 JSON 头部封装。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `SaveCatalogStoreCodec<TEntry, TPayload> CreateDocumentText<TEntry, TPayload>(Func<SaveCatalogDocument<TEntry>, string> serializeCatalog, Func<string, DocumentParseResult<SaveCatalogDocument<TEntry>>> parseCatalog, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, string> serializePayload, Func<string, DocumentParseResult<TPayload>> parsePayload)` | 使用显式文本 `SaveCatalogDocument<T>` 编解码委托创建目录编解码器。 返回：新的 `SaveCatalogStoreCodec<T1, T2>` 实例。 |
| 方法 | `SaveCatalogStoreCodec<TEntry, TPayload> CreateDocumentUtf8<TEntry, TPayload>(Func<SaveCatalogDocument<TEntry>, ReadOnlyMemory<byte>> serializeCatalogUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<SaveCatalogDocument<TEntry>>> parseCatalogUtf8, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, ReadOnlyMemory<byte>> serializePayloadUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<TPayload>> parsePayloadUtf8)` | 使用显式 UTF-8 `SaveCatalogDocument<T>` 编解码委托创建目录编解码器。 返回：新的 `SaveCatalogStoreCodec<T1, T2>` 实例。 |
| 方法 | `SaveCatalogStoreCodec<TEntry, TPayload> CreateJsonEnvelopeText<TEntry, TPayload>(Func<IReadOnlyList<TEntry>, string> serializeEntriesJson, Func<string, DocumentParseResult<List<TEntry>>> parseEntriesJson, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, string> serializePayload, Func<string, DocumentParseResult<TPayload>> parsePayload)` | 基于已有条目列表 JSON 编解码委托创建带头部封装的文本目录编解码器，同时向后兼容读取旧版无头部 JSON。 返回：新的 `SaveCatalogStoreCodec<T1, T2>` 实例。 |
| 方法 | `SaveCatalogStoreCodec<TEntry, TPayload> CreateJsonEnvelopeUtf8<TEntry, TPayload>(Func<IReadOnlyList<TEntry>, ReadOnlyMemory<byte>> serializeEntriesJsonUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<List<TEntry>>> parseEntriesJsonUtf8, Func<TEntry, string> getSlotId, Func<TEntry, string> getPayloadKey, Func<TPayload, ReadOnlyMemory<byte>> serializePayloadUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<TPayload>> parsePayloadUtf8)` | 基于已有条目列表 UTF-8 JSON 编解码委托创建带头部封装的 UTF-8 目录编解码器，同时向后兼容读取旧版无头部 JSON。 返回：新的 `SaveCatalogStoreCodec<T1, T2>` 实例。 |

### `SaveCatalogStoreCodec<TEntry, TPayload>` {#type-gframework-game-data-savecatalogstorecodec-2}

`public sealed class SaveCatalogStoreCodec<TEntry, TPayload>`

封装 `SaveCatalogStore<T1, T2>` 所需的目录文档（含可选头部元数据）与槽位载荷编解码委托。

### `SaveCatalogSweepResult` {#type-gframework-game-data-savecatalogsweepresult}

`public sealed class SaveCatalogSweepResult`

表示多槽位存档目录执行孤立载荷清理（Orphan Payload Sweep）后的统计结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveCatalogSweepResult(int ScannedCount, IReadOnlyList<string> SweptKeys, IReadOnlyList<string> FailedKeys)` | 表示多槽位存档目录执行孤立载荷清理（Orphan Payload Sweep）后的统计结果。 |
| 属性 | `int ScannedCount { get; init; }` | 在目标目录中扫描到的文件总数。 |
| 属性 | `int SweptCount { get; }` | 获取本次成功清理的孤立载荷文件数量。 |
| 属性 | `IReadOnlyList<string> FailedKeys { get; init; }` | 因 I/O 或权限异常未能清理的孤立载荷存储键列表。 |
| 属性 | `IReadOnlyList<string> SweptKeys { get; init; }` | 已成功清理的孤立载荷存储键列表。 |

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
| 方法 | `bool TryPlan(int fromVersion, int toVersion, out IReadOnlyList<SaveMigrationStep> plan, IReadOnlyList<int>? versionPath)` | — |
| 方法 | `IReadOnlyList<SaveMigrationStep> Plan(int fromVersion, int toVersion, IReadOnlyList<int>? versionPath)` | — |
| 方法 | `SaveDataBlock ConvertInPlace(SaveDataBlock workingBlock, IReadOnlyList<SaveMigrationStep> path)` | — |
| 方法 | `SaveMigrationGraph WithInPlaceStep(int fromVersion, int toVersion, string description, Func<JsonObject, JsonObject> convertInPlace, bool isLossy)` | — |
| 方法 | `Task<SaveDataBlock> ConvertAsync(SaveDataBlock source, IReadOnlyList<SaveMigrationStep> path, CancellationToken cancellationToken)` | — |

### `SaveMigrationStep` {#type-gframework-game-data-savemigrationstep}

`public sealed class SaveMigrationStep`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SaveMigrationStep(int fromVersion, int toVersion, string description, Func<JsonObject, JsonObject> convertInPlace, bool isLossy)` | — |
| 构造函数 | `SaveMigrationStep(int fromVersion, int toVersion, string description, Func<SaveDataBlock, CancellationToken, Task<SaveDataBlock>> convertAsync, bool isLossy)` | — |
| 属性 | `bool IsLossy { get; }` | — |
| 属性 | `bool IsSynchronousInPlace { get; }` | — |
| 属性 | `int FromVersion { get; }` | — |
| 属性 | `int ToVersion { get; }` | — |
| 属性 | `string Description { get; }` | — |
| 方法 | `SaveMigrationStep InPlace(int fromVersion, int toVersion, string description, Func<JsonObject, JsonObject> convertInPlace, bool isLossy)` | — |

### `UnifiedSettingsDataRepository` {#type-gframework-game-data-unifiedsettingsdatarepository}

`public class UnifiedSettingsDataRepository`

基于 UTF-8 `VersionedDocumentStore<T>` 与 `SaveMigrationGraph` 的单文件统一设置数据仓库。

> 所有设置节直接以单层嵌套 JSON 对象存储于统一文档的 `sections` 节点下（消除双层 JSON 字符串转义）， 底层持久化与架构迁移统一交由 UTF-8 `VersionedDocumentStore<T>` 与 `SaveMigrationGraph` 协调。 启用 `DataRepositoryOptions.AutoBackup` 时，覆盖写入前会为整个统一设置文档写入单份备份； 启用 `DataRepositoryOptions.LatchReadOnlyOnCorruptLoad` 时，损坏加载会进入只读锁存态， 需显式异步调用 `UnifiedSettingsDataRepository.ClearReadOnlyLatchAsync(bool, CancellationToken)` 解除（无同步锁阻塞）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UnifiedSettingsDataRepository(IStorage storage, IJsonTypeInfoResolver typeInfoResolver, DataRepositoryOptions? options, string fileName, SaveMigrationGraph? migrationGraph, int targetVersion, Action<object>? publishEvent, ILogger? observerLogger)` | 使用指定存储与源生成 `IJsonTypeInfoResolver`（例如 `JsonSerializerContext`）初始化统一设置数据仓库。 |
| 构造函数 | `UnifiedSettingsDataRepository(IStorage storage, IRuntimeTypeSerializer serializer, DataRepositoryOptions? options, string fileName, SaveMigrationGraph? migrationGraph, int targetVersion, Action<object>? publishEvent, ILogger? observerLogger)` | 使用指定存储、运行时类型序列化器与可选迁移图初始化统一设置数据仓库。 |
| 属性 | `bool IsReadOnlyLatched { get; }` | 获取当前仓库是否因损坏加载而处于只读保护锁存状态。 |
| 属性 | `Exception? LastLoadFailure { get; }` | 获取触发只读保护锁存时的最近一次加载异常；未触发或已清除时为 `null`。 |
| 方法 | `string GetUnifiedKey()` | 获取统一设置文件的存储键名。 返回：完整的存储键名。 |
| 方法 | `Task ClearReadOnlyLatchAsync(bool reloadFromStorage, CancellationToken cancellationToken)` | 在仓库内部异步互斥锁保护下显式解除只读保护锁存，允许后续保存与删除重新落盘。 返回：解除锁存完成的异步任务。 |
| 方法 | `Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void Dispose(bool disposing)` | 释放受托管资源。 |
| 方法 | `void RegisterDataType(IDataLocation location, Type type)` | 继承自基类或接口文档。 |

### `VersionedDocumentStore` {#type-gframework-game-data-versioneddocumentstore}

`public static class VersionedDocumentStore`

提供创建 `VersionedDocumentStore<T>` 实例的静态工厂方法，避免在泛型类型上声明公共静态成员。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `VersionedDocumentStore<T> CreateUtf8<T>(IStorage storage, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | 基于 `IStorage` 创建使用 UTF-8 `ReadOnlyMemory<T>` 编解码委托的文档存储实例。 返回：新的 `VersionedDocumentStore<T>` 实例。 |
| 方法 | `VersionedDocumentStore<T> CreateUtf8<T>(IStorage storage, string key, VersionedDocumentStoreOptions<T> options, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | 基于 `IStorage` 与显式 `VersionedDocumentStoreOptions<T>` 创建 UTF-8 文档存储实例。 返回：新的 `VersionedDocumentStore<T>` 实例。 |

### `VersionedDocumentStore<T>` {#type-gframework-game-data-versioneddocumentstore-1}

`public sealed class VersionedDocumentStore<T>`

面向单文件版本化文档（如战役进度、指挥官档案、局内断点存档）的轻量原子存储协调器。

> 该类型在调用方提供的 `IStorage` 之上，使用显式文本或 UTF-8 字节（`ReadOnlyMemory<T>`）序列化/解析委托 （天然支持 `System.Text.Json` 源生成且零反射），统一封装状态区分、可选 `SaveMigrationGraph` 自动迁移、 进程内按键串行化以及基于 SHA-256 指纹的乐观锁确认覆写。 所有共享同一底层存储实例与相同键的 `VersionedDocumentStore<T>` 会自动共享同一把按键串行闸门， 且序列化在加锁与指纹校验前完成，避免序列化期间或同进程多实例并发写导致的覆盖丢失；跨进程协调仍由外层或操作系统文件锁负责。 调用方保留底层存储的所有权；`VersionedDocumentStore<T>.Dispose()` 仅关闭当前协调器实例的访问权限。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `VersionedDocumentStore(IStorage storage, string key, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride, SaveMigrationGraph? migrationGraph)` | 使用零 UTF-16 中转的 UTF-8 `ReadOnlyMemory<T>` 编解码委托与 `IStorage` 初始化单文件版本化文档存储。 |
| 构造函数 | `VersionedDocumentStore(IStorage storage, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | 使用文本序列化/解析委托初始化单文件版本化文档存储。 |
| 构造函数 | `VersionedDocumentStore(IStorage storage, string key, VersionedDocumentStoreOptions<T> options, Func<T, ReadOnlyMemory<byte>> serializeUtf8, Func<ReadOnlyMemory<byte>, DocumentParseResult<T>> parseUtf8, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | 使用显式配置选项与零 UTF-16 中转的 UTF-8 `ReadOnlyMemory<T>` 编解码委托初始化单文件版本化文档存储。 |
| 构造函数 | `VersionedDocumentStore(IStorage storage, string key, VersionedDocumentStoreOptions<T> options, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger? logger, Func<string, CancellationToken, Task>? deleteOverride)` | 使用显式配置选项与文本编解码委托初始化单文件版本化文档存储。 |
| 属性 | `bool AllowLossyAutoMigration { get; set; }` | 获取或设置是否允许自动执行包含有损步骤（`SaveMigrationStep.IsLossy`）或降级步骤的迁移路径（默认 `false`）。 |
| 属性 | `bool OffloadSerialization { get; set; }` | 获取或设置是否在后台线程池执行序列化委托，避免大体积存档的 JSON 序列化阻塞宿主渲染或 UI 线程（默认 `false`）。 |
| 属性 | `bool PreserveBackupSnapshot { get; set; }` | 获取或设置是否在非恢复覆写主文档前，将上一份已知内容尽力保留至 `VersionedDocumentStore<T>.BackupSidecarKey` （默认 `false`，保持历史行为不变）。 |
| 属性 | `bool PreserveCorruptSnapshot { get; set; }` | 获取或设置是否在加载遇到损坏或不兼容字节（以及确认恢复覆盖前）时，将原始字节尽力保留至 `VersionedDocumentStore<T>.CorruptSidecarKey`（默认 `false`，保持历史行为不变）。 |
| 属性 | `Func<int, bool>? IsCompatibleReadVersion { get; set; }` | 获取或设置可选的兼容读取版本判定谓词。 当磁盘文档的根版本号满足该谓词（例如仅新增向后兼容字段的旧版本）时，跳过全量 `JsonNode` DOM 迁移往返， 直接反序列化并在随后触发 `VersionedDocumentStore<T>.PostDeserializeMigrate` 完成轻量内存态升级。 |
| 属性 | `Func<T, int, T>? PostDeserializeMigrate { get; set; }` | 获取或设置可选的反序列化后增量迁移钩子（接收反序列化得到的文档实例与原始磁盘版本号，返回升级后的文档实例）。 |
| 属性 | `int? TargetVersion { get; set; }` | 获取或设置配合 `VersionedDocumentStore<T>.MigrationGraph` 或兼容版本快路径使用的目标架构版本号； 为 `null` 时自动推断迁移图中声明的最高目标版本。 |
| 属性 | `SaveMigrationGraph? MigrationGraph { get; set; }` | 获取或设置可选的版本迁移有向图；配置后加载旧版本 JSON 文档时将自动规划并执行迁移管线， 返回迁移后解析出的文档对象并保留原磁盘快照指纹以支持后续受保护写回。 |
| 属性 | `string BackupSidecarKey { get; }` | 获取当前主文档对应的最近有效备份侧车存储键。 |
| 属性 | `string BackupSidecarSuffix { get; set; }` | 获取或设置覆写前备份侧车后缀（默认 `".bak"`）。 |
| 属性 | `string CorruptSidecarKey { get; }` | 获取当前主文档对应的损坏/被拒字节侧车存储键。 |
| 属性 | `string CorruptSidecarSuffix { get; set; }` | 获取或设置损坏/被拒字节侧车后缀（默认 `".corrupt"`）。 |
| 属性 | `string VersionPropertyName { get; set; }` | 获取或设置读取 JSON 文档版本号时优先检查的根属性名（默认 `"version"`，不区分大小写，且默认兼容回退至 `"schemaVersion"`）。 |
| 方法 | `Task<DocumentDeleteResult> DeleteAsync(CancellationToken cancellationToken)` | 异步删除目标文档。 返回：表示删除是否成功及底层 I/O 错误的结果。 |
| 方法 | `Task<DocumentDeleteResult> DeleteGuardedAsync(DocumentLoadResult<T> original, CancellationToken cancellationToken)` | 在确认当前存储中的文档指纹与 `original` 完全一致后，再执行删除操作， 避免误删外部进程或并发写入替换后的较新文档。 返回：指纹一致且删除成功时返回 `Succeeded = true`；指纹已变化或文件已被外部移除时返回 `Succeeded = false, Conflict = true`；发生 I/O 异常时返回对应 `Error`。 |
| 方法 | `Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken)` | 异步读取并解析文档，返回包含完整状态与文件指纹的结果对象。 返回：包含加载状态、业务值（有效时）、SHA-256 指纹与错误详情的结果。 |
| 方法 | `Task<DocumentLoadResult<T>> LoadBackupAsync(CancellationToken cancellationToken)` | 异步读取并解析 `VersionedDocumentStore<T>.BackupSidecarKey` 对应的备份侧车文档，便于主文档损坏时进行显式回退恢复。 返回：备份侧车文档的完整加载结果（不存在时返回 `DocumentLoadStatus.Missing`）。 |
| 方法 | `Task<DocumentSaveResult> SaveAsync(T value, string? expectedFingerprint, CancellationToken cancellationToken)` | 异步原子保存文档；当提供 `expectedFingerprint` 时，仅在当前存储快照指纹完全一致时才允许覆盖。 返回：包含保存状态、新指纹或冲突/失败详情的结果。 |
| 方法 | `Task<DocumentSaveResult> SaveGuardedAsync(T value, DocumentLoadResult<T> original, bool confirmRecovery, CancellationToken cancellationToken)` | 按原始加载结果保护写入。缺失文档只允许新建，损坏与不兼容文档必须显式确认。 指纹检查与写入在同一存储实例、同一键的进程内锁中完成，不提供跨进程事务。 返回：保存状态以及可用的新指纹或异常。 |
| 方法 | `void ApplyOptions(VersionedDocumentStoreOptions<T> options)` | 将 `VersionedDocumentStoreOptions<T>` 中的全部配置批量应用至当前存储器实例。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |

### `VersionedDocumentStoreOptions<T>` {#type-gframework-game-data-versioneddocumentstoreoptions-1}

`public sealed class VersionedDocumentStoreOptions<T>`

配置 `VersionedDocumentStore<T>` 的读取版本兼容性、反序列化后增量迁移、 结构迁移图、后台序列化与侧车快照保护选项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `VersionedDocumentStoreOptions()` | — |
| 属性 | `bool AllowLossyAutoMigration { get; set; }` | 获取或设置是否允许自动执行包含有损步骤或降级步骤的迁移路径（默认 `false`）。 |
| 属性 | `bool OffloadSerialization { get; set; }` | 获取或设置是否在后台线程池执行序列化委托，避免大体积存档阻塞宿主线程（默认 `false`）。 |
| 属性 | `bool PreserveBackupSnapshot { get; set; }` | 获取或设置是否在常规覆写前将上一份已知内容尽力保留至备份侧车文件（默认 `false`）。 |
| 属性 | `bool PreserveCorruptSnapshot { get; set; }` | 获取或设置是否在加载遇到损坏或不兼容字节时尽力保留原始字节至损坏侧车文件（默认 `false`）。 |
| 属性 | `Func<int, bool>? IsCompatibleReadVersion { get; set; }` | 获取或设置可选的兼容读取版本判定谓词。 当磁盘文档的根版本号满足该谓词（例如纯增量字段版本升级）时，将跳过全量 `JsonNode` DOM 迁移往返， 直接反序列化为 `T` 并交由 `VersionedDocumentStoreOptions<T>.PostDeserializeMigrate` 完成轻量内存态升级。 |
| 属性 | `Func<T, int, T>? PostDeserializeMigrate { get; set; }` | 获取或设置可选的反序列化后增量迁移钩子（接收已反序列化的文档实例与原始磁盘版本号，返回升级后的文档实例）。 与 `VersionedDocumentStoreOptions<T>.IsCompatibleReadVersion` 配合使用时，可在零 `JsonNode` 分配的前提下补齐新增字段默认值。 |
| 属性 | `int? TargetVersion { get; set; }` | 获取或设置目标架构版本号；为 `null` 时尝试从 `VersionedDocumentStoreOptions<T>.MigrationGraph` 推断最高目标版本。 |
| 属性 | `SaveMigrationGraph? MigrationGraph { get; set; }` | 获取或设置可选的文档结构迁移有向图，用于在版本存在结构性变更时执行 JSON 块转换。 |
| 属性 | `string BackupSidecarSuffix { get; set; }` | 获取或设置覆写前备份侧车后缀（默认 `".bak"`）。 |
| 属性 | `string CorruptSidecarSuffix { get; set; }` | 获取或设置损坏/被拒字节侧车后缀（默认 `".corrupt"`）。 |
| 属性 | `string VersionPropertyName { get; set; }` | 获取或设置读取 JSON 文档版本号时优先检查的根属性名（默认 `"version"`，并兼容回退至 `"schemaVersion"`）。 |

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
| 方法 | `InputRebindResult RebindWithConflictSwap(string actionName, InputBindingDescriptor binding, int slotIndex, bool swapIfTaken)` | 在草稿内按指定绑定槽位（主/次键）执行无重复冲突互换重绑。 返回：重绑结果。 |
| 方法 | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 在草稿内尝试为指定动作设置主绑定（遵循作用域、保留键与冲突互换策略）。 返回：重绑结果。 |
| 方法 | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | 导出草稿相对默认基线的差量覆盖表（仅包含主绑定槽位差异）。 返回：仅包含与默认基线不同的动作主绑定。 |
| 方法 | `IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> ExportAllSlotOverrides()` | 导出草稿相对默认基线的所有槽位（含主绑定与副绑定）差量覆盖表。 返回：发生任意槽位变更的动作名称到完整绑定列表映射。 |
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
| 属性 | `InputRebindOptions? RebindOptions { get; }` | 获取初始化当前存储时生效的重绑作用域与保留键选项（未配置时为 `null`）。 |
| 方法 | `InputActionBinding GetBindings(string actionName)` | 继承自基类或接口文档。 |
| 方法 | `InputBindingDraft CreateDraft()` | 基于当前绑定快照与默认基线创建一份隔离的事务草稿，供设置界面在确认保存前自由编辑或一键回滚。 返回：可独立修改并在确认后提交回本存储的绑定草稿。 |
| 方法 | `InputBindingSnapshot ExportSnapshot()` | 继承自基类或接口文档。 |
| 方法 | `InputRebindResult RebindWithConflictSwap(string actionName, InputBindingDescriptor binding, int slotIndex, bool swapIfTaken)` | 在指定绑定槽位（主绑定槽位 `0` 或次绑定槽位 `>= 1`）上执行无重复冲突互换重绑： 当目标键被其他互斥动作的主绑定或次绑定占用时，将该冲突槽位与当前槽位旧绑定精确互换， 同时避免在源动作中遗留重复旧键，确保主/次键全局互斥清晰。 返回：包含是否实际变更、冲突/互换动作名与前后绑定的重绑结果。 |
| 方法 | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 继承自基类或接口文档。 |
| 方法 | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | 导出作用域内相对默认基线发生变更的主绑定差量覆盖表（仅覆盖主绑定槽位 `0`）。 如需持久化副绑定或全槽位变更，请改用 `InputBindingStore.ExportAllSlotOverrides()` 与 `InputBindingStore.ApplyAllSlotOverrides(IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>>)`。 返回：动作名称到自定义主绑定描述的只读字典。 |
| 方法 | `IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> ExportAllSlotOverrides()` | 导出作用域内相对默认基线发生任意槽位变化（包含主绑定、副绑定增删改与槽位顺序调整）的完整槽位覆盖表， 避免仅导出主绑定时静默丢失副键重绑修改。 返回：动作名称到当前完整绑定序列的只读字典。 |
| 方法 | `void ApplyAllSlotOverrides(IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> slotOverrides)` | 应用由 `InputBindingStore.ExportAllSlotOverrides()` 导出的完整多槽位覆盖表： 先将作用域内动作恢复默认，再逐项恢复每个动作的完整主/副绑定列表，自动过滤非作用域动作、无效占位与保留键。 |
| 方法 | `void ApplyDraft(InputBindingDraft draft)` | 将指定草稿的当前绑定快照原子应用到本存储（仅在存在差异时触发一次 `InputBindingStore.BindingsChanged`）。 |
| 方法 | `void ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)` | 继承自基类或接口文档。 |
| 方法 | `void ImportSnapshot(InputBindingSnapshot snapshot)` | 继承自基类或接口文档。 |
| 方法 | `void MergeDefaultSnapshot(InputBindingSnapshot snapshot)` | 非破坏性地将快照中的动作绑定合并至默认基线（`_defaultBindings`）， 并同步补充尚未配置或仍处于旧默认值的当前绑定，避免后续 `InputBindingStore.ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor>)` 或 `InputBindingStore.ResetAll()` 抹除新增默认动作。 |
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

### `InputPromptTokenExpander` {#type-gframework-game-input-inputprompttokenexpander}

`public sealed class InputPromptTokenExpander`

零引擎、零反射、无正则表达式分配的输入提示符令牌展开器： 单趟线性扫描本地化模板文本并将 `{action:<name>}`（或自定义分隔符与前缀） 展开为当前输入设备的可读键标或富文本提示标签；支持双分隔符与反斜杠转义、安全处理嵌套分隔符与未知动作回退。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputPromptTokenExpander(InputPromptTokenOptions? options)` | 使用指定或默认配置初始化输入提示符令牌展开器。 |
| 属性 | `InputPromptTokenExpander Default { get; }` | 获取使用默认 `{action:<name>}` 语法的共享展开器实例。 |
| 属性 | `string CloseDelimiter { get; }` | 获取当前生效的结束分隔符。 |
| 属性 | `string OpenDelimiter { get; }` | 获取当前生效的起始分隔符。 |
| 属性 | `string TokenPrefix { get; }` | 获取当前生效的动作令牌前缀。 |
| 方法 | `string Expand(string? template, Func<string, string?> actionResolver)` | 使用无设备上下文参数的动作解析回调展开模板中的输入提示符令牌。 返回：展开后的最终展示文本。 |
| 方法 | `string Expand(string? template, IInputBindingStore bindingStore, IInputDeviceTracker deviceTracker, Func<InputBindingDescriptor, InputDeviceContext, string?>? bindingFormatter)` | 结合 `IInputBindingStore` 与 `IInputDeviceTracker` 展开模板中的输入提示符令牌。 返回：展开后的最终展示文本。 |
| 方法 | `string Expand(string? template, IInputBindingStore bindingStore, InputDeviceContext? deviceContext, Func<InputBindingDescriptor, InputDeviceContext, string?>? bindingFormatter)` | 直接从 `IInputBindingStore` 按目标设备上下文选择最佳绑定并展开模板中的输入提示符令牌。 返回：展开后的最终展示文本。 |
| 方法 | `string Expand(string? template, InputDeviceContext? deviceContext, Func<string, InputDeviceContext, string?> actionResolver)` | 使用指定设备上下文与动作解析回调展开模板中的输入提示符令牌。 返回：展开后的最终展示文本；模板为空或 `null` 时返回空字符串。 |
| 方法 | `string Expand(string? template, InputDeviceKind deviceKind, Func<string, InputDeviceKind, string?> actionResolver)` | 使用指定输入设备族与动作解析回调展开模板中的输入提示符令牌。 返回：展开后的最终展示文本。 |

### `InputPromptTokenOptions` {#type-gframework-game-input-inputprompttokenoptions}

`public sealed class InputPromptTokenOptions`

配置 `InputPromptTokenExpander` 识别和展开输入动作提示占位符的语法、装饰器与安全回退策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputPromptTokenOptions()` | — |
| 属性 | `bool PrefixCaseSensitive { get; set; }` | 获取或设置令牌前缀匹配是否区分大小写（默认 `false`）。 |
| 属性 | `Func<string, string, InputDeviceContext, string>? PromptDecorator { get; set; }` | 获取或设置将已解析的键帽或手柄短标签包装为可读展示或富文本标签（例如 `[b][E][/b]`）的可选装饰回调； 参数依次为 `(动作名, 解析后的短标签, 当前设备上下文)`。 |
| 属性 | `Func<string, string>? UnknownActionFallbackFactory { get; set; }` | 获取或设置动作未找到或解析为空时的动态回退文本工厂； 优先级高于 `InputPromptTokenOptions.UnknownActionFallback`，两者均为空时原样保留原始占位符。 |
| 属性 | `string CloseDelimiter { get; set; }` | 获取或设置占位符结束分隔符（默认 `"}"`）。 |
| 属性 | `string OpenDelimiter { get; set; }` | 获取或设置占位符起始分隔符（默认 `"{"`）。 |
| 属性 | `string TokenPrefix { get; set; }` | 获取或设置动作令牌前缀（默认 `"action:"`，构成 `{action:<name>}`）。 |
| 属性 | `string? UnknownActionFallback { get; set; }` | 获取或设置动作未找到或解析为空时的固定回退文本； 为 `null` 且未设置 `InputPromptTokenOptions.UnknownActionFallbackFactory` 时原样保留原始占位符。 |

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

基于 `Text.Json` 源生成元数据的零反射运行时 JSON 序列化器，完全兼容 NativeAOT 与 IL 裁剪。

> 本类型严格禁止反射回退：构造时必须显式提供 `IJsonTypeInfoResolver`（通常为源生成 `JsonSerializerContext`）或已配置 `JsonSerializerOptions.TypeInfoResolver` / `JsonSerializerOptions.TypeInfoResolverChain` 的 `JsonSerializerOptions`。 首次执行序列化或反序列化时，`Text.Json` 会冻结选项实例以保证并发读安全。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `JsonSerializer(IJsonTypeInfoResolver typeInfoResolver)` | 使用显式 `IJsonTypeInfoResolver`（例如源生成 `JsonSerializerContext`）初始化零反射 JSON 序列化器。 |
| 构造函数 | `JsonSerializer(JsonSerializerOptions options)` | 使用已配置显式 `IJsonTypeInfoResolver` 的 `JsonSerializerOptions` 初始化零反射 JSON 序列化器。 |
| 属性 | `IList<JsonConverter> Converters { get; }` | 获取当前序列化器使用的自定义转换器集合。 |
| 属性 | `JsonSerializerOptions Options { get; }` | 获取当前序列化器使用的 `JsonSerializerOptions` 配置实例。 |
| 方法 | `object Deserialize(string data, Type type)` | 继承自基类或接口文档。 |
| 方法 | `string Serialize(object obj, Type type)` | 继承自基类或接口文档。 |
| 方法 | `string Serialize<T>(T value)` | 继承自基类或接口文档。 |
| 方法 | `string Serialize<T>(T value, JsonTypeInfo<T> jsonTypeInfo)` | 使用调用方显式提供的 `JsonTypeInfo<T>` 将指定对象序列化为 JSON 字符串。 返回：序列化后的 JSON 字符串。 |
| 方法 | `T Deserialize<T>(string data)` | 继承自基类或接口文档。 |
| 方法 | `T Deserialize<T>(string data, JsonTypeInfo<T> jsonTypeInfo)` | 使用调用方显式提供的 `JsonTypeInfo<T>` 将 JSON 字符串反序列化为目标类型实例。 返回：反序列化后的非空对象实例。 |

## `GFramework.Game.Setting` {#ns-gframework-game-setting}

### `AccessibilitySettingsSectionController` {#type-gframework-game-setting-accessibilitysettingssectioncontroller}

`public sealed class AccessibilitySettingsSectionController`

无头、可组合的无障碍设置分组控制器： 管理 `AccessibilitySettings` 的草稿绑定、缩放与震屏倍率校验、实时预览、恢复默认、原子提交与取消回滚。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AccessibilitySettingsSectionController(Func<AccessibilitySettings> readSource, Func<AccessibilitySettings, CancellationToken, Task> commitAsync, Func<AccessibilitySettings, CancellationToken, Task>? previewAsync, Func<AccessibilitySettings>? createDefaults)` | 使用自定义读写与提交委托初始化无障碍设置分组控制器。 |
| 构造函数 | `AccessibilitySettingsSectionController(ISettingsModel model, Func<AccessibilitySettings, CancellationToken, Task>? applyRuntimeAsync, bool saveOnCommit, Func<AccessibilitySettings>? createDefaults)` | 使用 `ISettingsModel` 及可选应用/预览委托初始化无障碍设置分组控制器。 |
| 属性 | `AccessibilitySettings Current { get; }` | 获取当前编辑态的无障碍设置草稿。 |
| 属性 | `AccessibilitySettings Original { get; }` | 获取开启编辑会话时的基准无障碍设置。 |
| 属性 | `bool IsDirty { get; }` | 获取当前是否存在未保存的无障碍修改或待回滚预览。 |
| 方法 | `AccessibilitySettings ResetToDefaults()` | 将当前草稿重置为默认无障碍设置。 返回：重置后的草稿快照。 |
| 方法 | `AccessibilitySettings SetEnableTypewriterText(bool enabled)` | 设置是否启用逐字打字机揭示效果。 返回：更新后的草稿快照。 |
| 方法 | `AccessibilitySettings SetHighContrast(bool enabled)` | 设置高对比度模式。 返回：更新后的草稿快照。 |
| 方法 | `AccessibilitySettings SetReducedFlash(bool enabled)` | 设置减少闪光模式。 返回：更新后的草稿快照。 |
| 方法 | `AccessibilitySettings SetReducedMotion(bool enabled)` | 设置减少动态模式。 返回：更新后的草稿快照。 |
| 方法 | `AccessibilitySettings SetScreenShakeScale(float scale)` | 设置屏幕震动倍率（自动夹取至 `[0, 1]`）。 返回：更新后的草稿快照。 |
| 方法 | `AccessibilitySettings SetShowDamageNumbers(bool enabled)` | 设置是否显示伤害/飘字数值。 返回：更新后的草稿快照。 |
| 方法 | `AccessibilitySettings SetTextScaleIndex(int index)` | 设置文字缩放档位索引（非负整数）。 返回：更新后的草稿快照。 |
| 方法 | `AccessibilitySettings SetUiScale(float scale)` | 设置界面缩放倍率（自动夹取至 `[0.75, 1.5]`）。 返回：更新后的草稿快照。 |
| 方法 | `IReadOnlyList<string> Validate()` | 校验当前无障碍设置草稿字段合法性。 返回：校验失败原因列表；全部合法时返回空列表。 |
| 方法 | `Task PreviewAsync(Action<AccessibilitySettings> mutator, CancellationToken cancellationToken)` | 更新草稿并触发可选实时预览回调。 返回：表示预览完成的异步任务。 |
| 方法 | `Task RevertAsync(CancellationToken cancellationToken)` | 放弃当前无障碍草稿并在执行过预览时回滚至基准快照。 返回：表示回滚完成的异步任务。 |
| 方法 | `Task<bool> CommitAsync(CancellationToken cancellationToken)` | 提交并应用当前无障碍草稿。 返回：存在变更并完成提交返回 `true`；无变更时返回 `false`。 |
| 方法 | `void BeginEdit()` | 从当前生效源重新载入基准快照并开始新的编辑会话。 |
| 事件 | `event EventHandler? StateChanged` | 当无障碍草稿或脏状态发生变化时触发。 |

### `AudioSettingsSectionController` {#type-gframework-game-setting-audiosettingssectioncontroller}

`public sealed class AudioSettingsSectionController`

无头、可组合的音频设置分组控制器： 管理 `AudioSettings` 的草稿绑定、数值范围夹取与校验、实时试听预览、恢复默认、原子提交与取消回滚， 不强绑任何具体 UI 皮肤或弹窗外壳。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioSettingsSectionController(Func<AudioSettings> readSource, Func<AudioSettings, CancellationToken, Task> commitAsync, Func<AudioSettings, CancellationToken, Task>? previewAsync, Func<AudioSettings>? createDefaults)` | 使用自定义读写与提交委托初始化音频设置分组控制器。 |
| 构造函数 | `AudioSettingsSectionController(ISettingsModel model, Func<AudioSettings, CancellationToken, Task>? applyRuntimeAsync, bool saveOnCommit, Func<AudioSettings>? createDefaults)` | 使用 `ISettingsModel` 及可选应用/预览委托初始化音频设置分组控制器。 |
| 属性 | `AudioSettings Current { get; }` | 获取当前编辑态的音频草稿快照。 |
| 属性 | `AudioSettings Original { get; }` | 获取开启编辑会话时的基准音频快照。 |
| 属性 | `bool IsDirty { get; }` | 获取当前是否存在未保存的音频修改或待回滚的实时预览。 |
| 方法 | `AudioSettings ResetToDefaults()` | 将当前编辑草稿恢复为默认音频配置（保留基准快照以支持脏状态与取消回滚）。 返回：恢复默认后的草稿快照。 |
| 方法 | `AudioSettings SetAmbientVolume(float volume)` | 更新环境底噪音轨音量（自动夹取至 `[0, 1]`）。 返回：更新后的草稿快照。 |
| 方法 | `AudioSettings SetBgmVolume(float volume)` | 更新背景音乐音量（自动夹取至 `[0, 1]`）。 返回：更新后的草稿快照。 |
| 方法 | `AudioSettings SetMasterMuted(bool muted)` | 更新主总线手动静音开关。 返回：更新后的草稿快照。 |
| 方法 | `AudioSettings SetMasterVolume(float volume)` | 更新主音量（自动夹取至 `[0, 1]`）。 返回：更新后的草稿快照。 |
| 方法 | `AudioSettings SetMuteWhenUnfocused(bool muteWhenUnfocused)` | 更新窗口失焦自动静音开关。 返回：更新后的草稿快照。 |
| 方法 | `AudioSettings SetSfxVolume(float volume)` | 更新音效音量（自动夹取至 `[0, 1]`）。 返回：更新后的草稿快照。 |
| 方法 | `AudioSettings SetUiVolume(float volume)` | 更新界面交互音效音量（自动夹取至 `[0, 1]`）。 返回：更新后的草稿快照。 |
| 方法 | `IReadOnlyList<string> Validate()` | 校验当前音频草稿各通道音量是否处于有效有限区间 `[0, 1]`。 返回：校验失败原因列表；全部合法时返回空列表。 |
| 方法 | `Task PreviewAsync(Action<AudioSettings> mutator, CancellationToken cancellationToken)` | 更新音频草稿并在配置了实时预览委托时立即触发预览试听。 返回：表示预览完成的异步任务。 |
| 方法 | `Task RevertAsync(CancellationToken cancellationToken)` | 放弃当前音频草稿并在执行过实时预览时回滚至基准快照。 返回：表示回滚完成的异步任务。 |
| 方法 | `Task<bool> CommitAsync(CancellationToken cancellationToken)` | 提交并应用当前音频草稿。 返回：存在变更并完成提交返回 `true`；无变更时返回 `false`。 |
| 方法 | `void BeginEdit()` | 从当前生效源重新载入基准快照并开始新的编辑会话。 |
| 事件 | `event EventHandler? StateChanged` | 当音频草稿状态、脏状态或会话生命周期发生变化时触发。 |

### `ControlsSettingsSectionController` {#type-gframework-game-setting-controlssettingssectioncontroller}

`public sealed class ControlsSettingsSectionController`

无头、可组合的控制/键位设置分组控制器： 基于 `InputBindingDraft` 管理多动作键位草稿、主/次键冲突互换重绑、单项与全量恢复默认、 提交持久化与取消回滚，不依赖任何具体 UI 控件树。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ControlsSettingsSectionController(Func<InputBindingDraft> createDraft, Func<InputBindingSnapshot, CancellationToken, Task>? onCommittedAsync)` | 使用自定义草稿工厂与可选提交回调初始化控制设置分组控制器（兼容 `GodotInputBindingStore.CreateDraft` 等任意后端）。 |
| 构造函数 | `ControlsSettingsSectionController(InputBindingStore store, Func<InputBindingSnapshot, CancellationToken, Task>? onCommittedAsync)` | 使用 `InputBindingStore` 与可选提交后持久化回调初始化控制设置分组控制器。 |
| 属性 | `bool IsDirty { get; }` | 获取当前草稿相对基线是否存在未提交或尚未完成持久化回调的键位变更。 |
| 属性 | `InputBindingDraft Draft { get; }` | 获取当前活动的输入绑定事务草稿。 |
| 方法 | `InputActionBinding GetBindings(string actionName)` | 查询草稿中指定动作的当前绑定列表。 返回：该动作在草稿中的绑定视图。 |
| 方法 | `InputBindingSnapshot ExportSnapshot()` | 导出草稿当前的完整输入绑定快照。 返回：当前草稿快照。 |
| 方法 | `InputRebindResult RebindWithConflictSwap(string actionName, InputBindingDescriptor binding, int slotIndex, bool swapIfTaken)` | 在草稿内按指定槽位（主/次键）执行无重复冲突互换重绑。 返回：重绑结果。 |
| 方法 | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 在草稿内为指定动作设置主绑定。 返回：重绑结果。 |
| 方法 | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | 导出草稿相对默认基线的主绑定差量覆盖字典（仅覆盖主绑定槽位 `0`）。 若需持久化副绑定变更，请使用 `ControlsSettingsSectionController.ExportAllSlotOverrides()` 或 `ControlsSettingsSectionController.ExportSnapshot()`。 返回：主绑定差量覆盖映射。 |
| 方法 | `IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> ExportAllSlotOverrides()` | 导出草稿相对默认基线的全槽位（主绑定与副绑定）差量覆盖字典，确保次键修改在持久化往返中完整保留。 返回：发生任意槽位变更的动作名称到完整绑定列表映射。 |
| 方法 | `IReadOnlyList<string> Validate()` | 校验草稿中每个动作是否均包含有效绑定（无 null 描述符）。 返回：校验错误列表；全部合法时返回空列表。 |
| 方法 | `Task RevertAsync(CancellationToken cancellationToken)` | 回滚草稿中的所有未提交修改并恢复至编辑基线。 返回：已完成的异步任务。 |
| 方法 | `Task<bool> CommitAsync(CancellationToken cancellationToken)` | 提交草稿变更到底层存储，并触发可选异步持久化回调。 若持久化回调失败或被取消，控制器会保留待持久化脏态（`ControlsSettingsSectionController.IsDirty` 仍为 `true`）， 允许调用方直接重试 `ControlsSettingsSectionController.CommitAsync(CancellationToken)` 而不会丢失持久化。 返回：存在变更或待重试持久化并完成提交返回 `true`；无变更时返回 `false`。 |
| 方法 | `void BeginEdit()` | 从底层存储重新拉取快照并开启新的键位编辑草稿会话。 |
| 方法 | `void ResetAction(string actionName)` | 将草稿中单个动作恢复为默认绑定。 |
| 方法 | `void ResetToDefaults()` | 将草稿中全部动作恢复为默认绑定。 |
| 事件 | `event EventHandler? StateChanged` | 当键位草稿发生修改、重置、提交或回滚时触发。 |

### `DisplaySettingsSectionController` {#type-gframework-game-setting-displaysettingssectioncontroller}

`public sealed class DisplaySettingsSectionController`

无头、可组合的显示/图形设置分组控制器： 管理 `GraphicsSettings` 的草稿编辑、分辨率/帧率校验、恢复默认、原子提交与取消回滚， 并区分本次提交是否仅变更非几何参数（如垂直同步与帧率上限）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DisplaySettingsSectionController(Func<GraphicsSettings> readSource, Func<GraphicsSettings, CancellationToken, Task> commitAsync, Func<GraphicsSettings>? createDefaults)` | 使用自定义读写与提交委托初始化显示设置分组控制器。 |
| 构造函数 | `DisplaySettingsSectionController(ISettingsModel model, Func<GraphicsSettings, CancellationToken, Task>? applyRuntimeAsync, bool saveOnCommit, Func<GraphicsSettings>? createDefaults)` | 使用 `ISettingsModel` 及可选应用委托初始化显示设置分组控制器。 |
| 属性 | `bool HasGeometryChanges { get; }` | 获取当前草稿相对基准快照是否涉及窗口模式或分辨率等几何变更。 |
| 属性 | `bool IsDirty { get; }` | 获取当前是否存在未保存的显示设置修改。 |
| 属性 | `GraphicsSettings Current { get; }` | 获取当前编辑态的图形设置草稿。 |
| 属性 | `GraphicsSettings Original { get; }` | 获取开启编辑会话时的基准图形设置。 |
| 方法 | `GraphicsSettings ResetToDefaults()` | 将当前显示草稿恢复为默认图形设置。 返回：恢复默认后的草稿快照。 |
| 方法 | `GraphicsSettings SetFullscreen(bool fullscreen)` | 更新全屏开关（保留独占全屏兼容语义）。 返回：更新后的草稿快照。 |
| 方法 | `GraphicsSettings SetMaxFps(int? maxFps)` | 更新最大帧率上限（`0` 表示不限制，`null` 表示不修改）。 返回：更新后的草稿快照。 |
| 方法 | `GraphicsSettings SetResolution(int width, int height)` | 更新目标分辨率（宽高均须为正整数）。 返回：更新后的草稿快照。 |
| 方法 | `GraphicsSettings SetVSync(bool? vsync)` | 更新垂直同步开关。 返回：更新后的草稿快照。 |
| 方法 | `GraphicsSettings SetWindowMode(WindowDisplayMode mode)` | 更新窗口显示模式。 返回：更新后的草稿快照。 |
| 方法 | `IReadOnlyList<string> Validate()` | 校验当前显示设置草稿的分辨率与帧率约束。 返回：校验失败原因列表；全部合法时返回空列表。 |
| 方法 | `Task RevertAsync(CancellationToken cancellationToken)` | 放弃未保存的显示草稿并还原至基准快照。 返回：表示回滚完成的异步任务。 |
| 方法 | `Task<bool> CommitAsync(CancellationToken cancellationToken)` | 校验并提交当前显示草稿。 返回：存在变更并完成提交返回 `true`；无变更时返回 `false`。 |
| 方法 | `void BeginEdit()` | 从当前生效源重新载入基准快照并开始新的编辑会话。 |
| 事件 | `event EventHandler? StateChanged` | 当显示草稿或脏状态发生变化时触发。 |

### `LocalizationSettingsSectionController` {#type-gframework-game-setting-localizationsettingssectioncontroller}

`public sealed class LocalizationSettingsSectionController`

无头、可组合的语言/本地化设置分组控制器： 管理 `LocalizationSettings` 的草稿编辑、可选受支持语言校验、可配置默认语言重置、原子提交与取消回滚。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocalizationSettingsSectionController(Func<LocalizationSettings> readSource, Func<LocalizationSettings, CancellationToken, Task> commitAsync, LocalizationSettingsOptions? options)` | 使用自定义读写与提交委托初始化语言设置分组控制器。 |
| 构造函数 | `LocalizationSettingsSectionController(ISettingsModel model, LocalizationSettingsOptions? options, Func<LocalizationSettings, CancellationToken, Task>? applyRuntimeAsync, bool saveOnCommit)` | 使用 `ISettingsModel` 及可选本地化配置初始化语言设置分组控制器。 |
| 属性 | `bool IsDirty { get; }` | 获取当前是否存在未保存的语言修改。 |
| 属性 | `LocalizationSettings Current { get; }` | 获取当前编辑态的语言设置草稿。 |
| 属性 | `LocalizationSettings Original { get; }` | 获取开启编辑会话时的基准语言设置。 |
| 属性 | `LocalizationSettingsOptions Options { get; }` | 获取生效的本地化配置选项。 |
| 方法 | `bool TrySetLanguage(string? language)` | 尝试在草稿中切换目标语言（若配置了受支持语言白名单，则仅接受白名单内语言）。 返回：语言有效并已更新草稿返回 `true`；为空或不在受支持列表中返回 `false`。 |
| 方法 | `IReadOnlyList<string> Validate()` | 校验当前语言草稿非空且（若配置了白名单）位于受支持语言集合中。 返回：校验失败原因列表；全部合法时返回空列表。 |
| 方法 | `LocalizationSettings ResetToDefaults()` | 将当前草稿重置为 `LocalizationSettingsSectionController.Options` 指定的默认语言。 返回：重置后的草稿快照。 |
| 方法 | `Task RevertAsync(CancellationToken cancellationToken)` | 放弃当前未保存语言草稿并还原至基准快照。 返回：表示回滚完成的异步任务。 |
| 方法 | `Task<bool> CommitAsync(CancellationToken cancellationToken)` | 校验并提交当前语言草稿。 返回：存在变更并完成提交返回 `true`；无变更时返回 `false`。 |
| 方法 | `void BeginEdit()` | 从当前生效源重新载入基准快照并开始新的编辑会话。 |
| 事件 | `event EventHandler? StateChanged` | 当语言设置草稿或脏状态发生变化时触发。 |

### `SettingsDiagnosticSnapshot` {#type-gframework-game-setting-settingsdiagnosticsnapshot}

`public sealed class SettingsDiagnosticSnapshot`

表示统一设置模型在某一时刻的脱离运行态脱敏诊断快照（全托管、零反射、NativeAOT 兼容）， 便于诊断包导出或日志转储而不暴露宿主文件路径或破坏线程安全。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsDiagnosticSnapshot(bool isInitialized, bool isAcceptingChanges, bool isWriteProtected, bool hasSessionOnlyChanges, bool hasPendingSave, string? lastLoadFailureType, string? lastLoadFailureMessage, IReadOnlyDictionary<string, ISettingsData> sections)` | 初始化设置诊断快照。 |
| 属性 | `bool HasPendingSave { get; }` | 获取是否存在尚未落盘的挂起保存或防抖请求。 |
| 属性 | `bool HasSessionOnlyChanges { get; }` | 获取是否存在因写保护而仅保留于当前会话内存的修改。 |
| 属性 | `bool IsAcceptingChanges { get; }` | 获取设置模型当前是否仍接收新的变更保存请求。 |
| 属性 | `bool IsInitialized { get; }` | 获取设置模型是否已完成初始化。 |
| 属性 | `bool IsWriteProtected { get; }` | 获取设置模型是否处于读取失败写保护锁存态。 |
| 属性 | `IReadOnlyDictionary<string, ISettingsData> Sections { get; }` | 获取按位置键索引的脱离引用设置节快照映射。 |
| 属性 | `string? LastLoadFailureMessage { get; }` | 获取最近一次触发写保护的异常摘要消息；无故障时为 `null`。 为避免绝对宿主路径泄露，默认不会写入 `SettingsDiagnosticSnapshot.ToSanitizedJson(Action<string, ISettingsData, Utf8JsonWriter>, IReadOnlySet<string>, bool, bool)` 输出，仅在显式开启 `includeFailureMessage` 时包含。 |
| 属性 | `string? LastLoadFailureType { get; }` | 获取最近一次触发写保护的异常类型名；无故障时为 `null`。 |
| 方法 | `string ToSanitizedJson(Action<string, ISettingsData, Utf8JsonWriter>? customSectionWriter, IReadOnlySet<string>? redactedSectionKeys, bool indented, bool includeFailureMessage)` | 以零反射、NativeAOT 兼容方式将当前设置诊断快照序列化为脱敏 JSON 文本： 内置支持所有框架标准设置节，并允许通过 `customSectionWriter` 扩展自定义设置节输出、 通过 `redactedSectionKeys` 将指定敏感节脱敏为 `"[REDACTED]"`。 默认仅输出 `SettingsDiagnosticSnapshot.LastLoadFailureType` 而不输出原始 `SettingsDiagnosticSnapshot.LastLoadFailureMessage`，防止泄露本地文件路径。 返回：脱敏后的 UTF-8 JSON 字符串。 |

### `SettingsDraftController<TDraft>` {#type-gframework-game-setting-settingsdraftcontroller-1}

`public sealed class SettingsDraftController<TDraft>`

通用的事务型设置弹窗草稿控制器： 管理打开弹窗时的基准快照（`SettingsDraftController<T>.Original`）与编辑态草稿（`SettingsDraftController<T>.Current`）， 提供跨设置分组共享的实时预览、脏状态判定（`SettingsDraftController<T>.IsDirty`）、原子提交、取消回滚与恢复默认。

> 约定在 UI 主线程串行调用；若 `TDraft` 为可变引用类型，请在构造时传入 `cloner` 与 `comparer`，避免编辑态修改直接污染 `SettingsDraftController<T>.Original` 基准快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsDraftController(IEqualityComparer<TDraft>? comparer, Func<TDraft, TDraft>? cloner)` | 通用的事务型设置弹窗草稿控制器： 管理打开弹窗时的基准快照（`SettingsDraftController<T>.Original`）与编辑态草稿（`SettingsDraftController<T>.Current`）， 提供跨设置分组共享的实时预览、脏状态判定（`SettingsDraftController<T>.IsDirty`）、原子提交、取消回滚与恢复默认。 |
| 属性 | `bool HasActiveDraft { get; }` | 获取当前是否处于激活的编辑会话中。 |
| 属性 | `bool HasLivePreview { get; }` | 获取当前编辑会话期间是否执行过实时预览（取消时需要回滚至基准快照）。 |
| 属性 | `bool IsDirty { get; }` | 获取当前草稿是否与基准快照存在未保存差异。 |
| 属性 | `TDraft Current { get; }` | 获取当前编辑态草稿快照；未开启会话时抛出 `InvalidOperationException`。 |
| 属性 | `TDraft Original { get; }` | 获取打开编辑会话时的基准快照；未开启会话时抛出 `InvalidOperationException`。 |
| 方法 | `Task CancelAsync(Func<TDraft, CancellationToken, Task>? revertPreviewAsync, CancellationToken cancellationToken)` | 放弃当前编辑草稿；若期间触发过实时预览且提供了回滚委托，则先将运行态恢复至 `SettingsDraftController<T>.Original`。 返回：表示异步回滚完成的任务。 |
| 方法 | `Task PreviewAsync(Func<TDraft, TDraft> mutator, Func<TDraft, CancellationToken, Task> applyPreviewAsync, CancellationToken cancellationToken)` | 更新当前草稿并同步触发实时预览回调（如音量实时试听），标记取消时需要回滚。 返回：表示异步预览完成的任务。 |
| 方法 | `Task<bool> CommitAsync(Func<TDraft, CancellationToken, Task> commitAsync, CancellationToken cancellationToken)` | 将当前草稿提交持久化；提交成功后以已落盘快照推进 `SettingsDraftController<T>.Original` 基准。 若在异步提交等待期间未发生新的编辑，则同步重置 `SettingsDraftController<T>.Current` 与脏标记； 若期间产生了较新编辑，则完整保留新的 `SettingsDraftController<T>.Current` 与未保存脏态，绝不静默丢弃用户输入。 返回：若存在差异或实时预览并完成提交返回 `true`；无变更时跳过提交并返回 `false`。 |
| 方法 | `TDraft ResetDraft(TDraft defaultSnapshot)` | 将当前编辑草稿整体替换为给定默认快照（保留 `SettingsDraftController<T>.Original` 基准以便脏状态追踪与取消回滚）。 返回：更新后的当前草稿。 |
| 方法 | `TDraft Update(Func<TDraft, TDraft> mutator)` | 以纯变换委托更新当前草稿快照。 返回：更新后的当前草稿。 |
| 方法 | `void BeginEdit(TDraft committedSnapshot)` | 基于给定已提交快照开启或重置一次设置编辑会话。 |
| 事件 | `event EventHandler? StateChanged` | 当编辑会话开启、草稿更新、实时预览、提交、取消或恢复默认导致状态变化时触发。 |

### `SettingsModel<TRepository>` {#type-gframework-game-setting-settingsmodel-1}

`public class SettingsModel<TRepository>`

设置模型： - 管理 Settings Data 的生命周期（加载、合并写盘、冲刷、停止、放弃挂起变更与异步释放） - 注册并维护 Settings Applicator（由 `SettingsSystem` 统一编排应用）

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsModel(IDataLocationProvider locationProvider, TRepository repository, ILogger? logger, Action<object>? publishEvent, IGameDispatcher? dispatcher, IDisposable? ownedResource)` | 设置模型： - 管理 Settings Data 的生命周期（加载、合并写盘、冲刷、停止、放弃挂起变更与异步释放） - 注册并维护 Settings Applicator（由 `SettingsSystem` 统一编排应用） |
| 属性 | `bool HasPendingSave { get; }` | 获取当前是否存在尚未完成落盘的合并保存或防抖保存请求。 |
| 属性 | `bool HasSessionOnlyChanges { get; }` | 获取当前会话中是否存在因写保护锁存而尚未落盘、仅在内存生效的设置修改。 |
| 属性 | `bool IsAcceptingChanges { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsInitialized { get; }` | 继承自基类或接口文档。 |
| 属性 | `bool IsWriteProtected { get; }` | 获取当前设置模型是否处于读取失败写保护锁存态（含底层 `UnifiedSettingsDataRepository.IsReadOnlyLatched`）。 为 `true` 时所有持久化保存操作将安全跳过磁盘写入并标记 `SettingsModel<T>.HasSessionOnlyChanges`。 |
| 属性 | `bool ProtectExistingFileOnLoadFailure { get; set; }` | 获取或设置在 `SettingsModel<T>.InitializeAsync(CancellationToken)` 加载设置失败时是否自动锁存只读写保护并保留默认内存设置继续运行 （默认 `false`，保持既有抛异常行为不变）。 |
| 属性 | `Exception? LastLoadFailure { get; }` | 获取触发写保护锁存时的最近一次加载异常；未触发或已清除时返回 `null`。 |
| 属性 | `TimeSpan DebounceInterval { get; set; }` | 获取或设置 `SettingsModel<T>.RequestSaveDebouncedAsync(CancellationToken)` 使用的默认防抖等待时间间隔（默认 `250ms`）。 设为 `TimeSpan.Zero` 时退化为立即合并写盘，上限为 `int.MaxValue` 毫秒。 |
| 方法 | `IEnumerable<IResetApplyAbleSettings> AllApplicators()` | 继承自基类或接口文档。 |
| 方法 | `IEnumerable<ISettingsData> AllData()` | 继承自基类或接口文档。 |
| 方法 | `ISettingsModel RegisterApplicator<T>(T applicator)` | 继承自基类或接口文档。 |
| 方法 | `SettingsDiagnosticSnapshot CaptureDiagnosticSnapshot()` | 捕获当前所有已注册设置节与生命周期保护状态的脱离引用脱敏诊断快照（零反射、NativeAOT 兼容）。 返回：脱离当前可变设置对象的诊断快照。 |
| 方法 | `string FormatSanitizedDiagnosticJson(Action<string, ISettingsData, Utf8JsonWriter>? customSectionWriter, IReadOnlySet<string>? redactedSectionKeys, bool indented, bool includeFailureMessage)` | 直接格式化当前设置模型的脱敏诊断 JSON 文本（零反射、NativeAOT 兼容）。 默认仅包含异常类型名而不包含原始异常消息，以避免泄露宿主绝对路径。 返回：脱敏后的 UTF-8 JSON 字符串。 |
| 方法 | `T GetData<T>()` | 继承自基类或接口文档。 |
| 方法 | `T? GetApplicator<T>()` | 继承自基类或接口文档。 |
| 方法 | `Task ClearWriteProtectionAsync(bool reloadFromStorage, CancellationToken cancellationToken)` | 显式解除读取失败写保护锁存，使后续保存操作重新允许写入磁盘； 若底层仓库为 `UnifiedSettingsDataRepository`，会同步解除仓库只读锁存。 返回：解除写保护完成的异步任务。 |
| 方法 | `Task FlushAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task InitializeAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task RequestSaveAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task RequestSaveDebouncedAsync(CancellationToken cancellationToken)` | 以当前配置的 `SettingsModel<T>.DebounceInterval` 预约一次防抖合并写盘；在静默窗口内再次调用会重置计时器， 避免滑条连续拖动触发高频磁盘写入；调用 `SettingsModel<T>.FlushAsync(CancellationToken)` 或 `SettingsModel<T>.StopAsync(CancellationToken)` 会立即触发落盘而不丢失变更。 返回：在本次防抖窗口到期并完成对应落盘（或被显式 `SettingsModel<T>.FlushAsync(CancellationToken)` 提前落盘）后完成的任务。 |
| 方法 | `Task RequestSaveDebouncedAsync(TimeSpan delay, CancellationToken cancellationToken)` | 使用指定静默时间窗口预约一次防抖合并写盘；窗口内到达的新请求将重置计时器并合并为单次快照写入。 返回：在覆盖本次请求的落盘完成后完成的任务。 |
| 方法 | `Task SaveAllAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task StopAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SettingsShutdownFlushResult> FlushOnShutdownAsync(int maxAttempts, TimeSpan? retryDelay, bool discardPendingOnFailure, CancellationToken cancellationToken)` | 宿主退出阶段的健壮停止与重试落盘辅助： 当处于 `SettingsModel<T>.IsWriteProtected` 状态时停止接收变更并安全跳过磁盘覆盖； 否则执行 `SettingsModel<T>.StopAsync(CancellationToken)` 并在瞬态 I/O 失败时按 `maxAttempts` 重试 `SettingsModel<T>.FlushAsync(CancellationToken)`， 防止宿主退出阶段因单次文件锁抖动丢失设置或在最终失败时阻塞进程释放。 返回：结构化退出冲刷结果。 |
| 方法 | `ValueTask DisposeAsync()` | 继承自基类或接口文档。 |
| 方法 | `void DiscardPending()` | 继承自基类或接口文档。 |
| 方法 | `void Reset<T>()` | 继承自基类或接口文档。 |
| 方法 | `void ResetAll()` | 继承自基类或接口文档。 |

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
| 方法 | `Task StopAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<SettingsShutdownFlushResult> FlushOnShutdownAsync(int maxAttempts, TimeSpan? retryDelay, bool discardPendingOnFailure, CancellationToken cancellationToken)` | 宿主退出阶段的健壮停止与重试落盘辅助： 若底层模型支持写保护感知则直接委托执行；否则按 `maxAttempts` 重试 `ISettingsModel.StopAsync(CancellationToken)` / `ISettingsModel.FlushAsync(CancellationToken)`，并在需要时放弃失败挂起修订。 返回：结构化退出冲刷结果。 |
| 方法 | `void DiscardPending()` | 继承自基类或接口文档。 |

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
| 属性 | `object? Settings { get; }` | 获取应用的设置实例 |
| 属性 | `T TypedSettings { get; }` | 获取类型化的设置应用器实例 |
| 属性 | `Type SettingsType { get; }` | 获取设置类型的Type信息 |

### `SettingsApplyingEvent<T>` {#type-gframework-game-setting-events-settingsapplyingevent-1}

`public class SettingsApplyingEvent<T>`

表示设置应用事件的泛型类

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsApplyingEvent(T settings)` | 表示设置应用事件的泛型类 |
| 属性 | `DateTime ChangedAt { get; }` | 获取设置变更的时间戳 |
| 属性 | `object? Settings { get; }` | 获取设置实例 |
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
| 构造函数 | `SettingsResetAllEvent(IEnumerable<ISettingsData> newSettings)` | 表示所有设置重置完成事件 |
| 属性 | `DateTime ChangedAt { get; }` | 获取重置时间 |
| 属性 | `IReadOnlyCollection<ISettingsData> NewSettings { get; }` | 获取重置后的所有设置 |
| 属性 | `object? Settings { get; }` | 获取设置实例，批量事件中返回 `null` |
| 属性 | `Type SettingsType { get; }` | 获取设置类型，固定返回 `ISettingsData` |

### `SettingsResetEvent<T>` {#type-gframework-game-setting-events-settingsresetevent-1}

`public class SettingsResetEvent<T>`

表示设置重置事件

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsResetEvent(T newSettings)` | 表示设置重置事件 |
| 属性 | `DateTime ChangedAt { get; }` | 获取重置时间 |
| 属性 | `object? Settings { get; }` | 获取设置实例 |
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

### `FileStorage` {#type-gframework-game-storage-filestorage}

`public sealed class FileStorage`

基于文件系统的全异步存储实现，实现了 `IFileStorage` 接口，支持按 key 细粒度锁保证线程安全， 使用异步安全锁机制、原子临时文件替换和自动清理。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `FileStorage(string rootPath, ISerializer? serializer, string extension, int bufferSize, IAsyncKeyLockManager? lockManager)` | 初始化 `FileStorage` 实例。 |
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
| 方法 | `void Dispose()` | 释放内部持有的锁管理器资源。 |

### `InMemoryStorage` {#type-gframework-game-storage-inmemorystorage}

`public sealed class InMemoryStorage`

提供线程安全的全异步内存存储实现，适用于单元测试与无头冒烟运行时的零磁盘隔离。

> 所有数据均以不可变 UTF-8 字节副本保存在内存中，使类型化对象读写与原始字节快照接口互通， 并保持与 `FileStorage` 一致的键规范化与防路径逃逸语义（兼容 `user://` 等前缀键）。 若仅使用原始字节快照接口，可省略 `ISerializer`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InMemoryStorage(ISerializer? serializer)` | 提供线程安全的全异步内存存储实现，适用于单元测试与无头冒烟运行时的零磁盘隔离。 |
| 属性 | `int Count { get; }` | 获取当前存储中的条目数量。 |
| 方法 | `bool TryGetSnapshot(string key, out StorageSnapshot? snapshot)` | 非阻塞读取内存中指定键的不可变原始字节快照副本，供测试替身或内存巡检使用。 返回：键存在返回 `true`，否则返回 `false`。 |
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
| 方法 | `void Clear()` | 清空所有内存条目与虚拟目录记录。 |
| 方法 | `void SetSnapshot(string key, StorageSnapshot snapshot)` | 非阻塞写入指定键的原始字节快照到内存存储中，供测试数据预置使用。 |

### `ScopedStorage` {#type-gframework-game-storage-scopedstorage}

`public sealed class ScopedStorage`

提供带有作用域前缀的全异步存储包装器，将所有键与目录路径统一拼接指定前缀后委托给底层 `IStorage`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ScopedStorage(IStorage inner, string prefix)` | 提供带有作用域前缀的全异步存储包装器，将所有键与目录路径统一拼接指定前缀后委托给底层 `IStorage`。 |
| 方法 | `ScopedStorage Scope(string scope)` | 在当前作用域下创建一个嵌套子作用域存储实例。 返回：新的作用域存储实例。 |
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

## `GFramework.Game.UI` {#ns-gframework-game-ui}

### `CollectionFilterPaginator` {#type-gframework-game-ui-collectionfilterpaginator}

`public static class CollectionFilterPaginator`

`CollectionFilterPaginator<T>` 的非泛型分页数学辅助入口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `int CalculateTotalPages(int itemCount, int pageSize)` | 计算给定条目总数与每页条数对应的总页数。 返回：总页数；当 `itemCount` 小于等于 `0` 时返回 `0`。 |
| 方法 | `int ClampPageIndex(int pageIndex, int totalPages)` | 将目标 0 基页码夹取至合法区间 `[0, Max(0, totalPages - 1)]`。 返回：合法的 0 基页码。 |

### `CollectionFilterPaginator<T>` {#type-gframework-game-ui-collectionfilterpaginator-1}

`public sealed class CollectionFilterPaginator<T>`

纯 C# 集合过滤与分页状态机： 管理原始数据集合、可选过滤谓词、页大小、总页数计算与页码越界自动夹取， 在筛选条件变更、数据刷新或每页条数调整后始终保持页码与当前页切片处于合法一致状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CollectionFilterPaginator(int pageSize)` | 初始化集合过滤与分页状态机。 |
| 属性 | `bool HasNextPage { get; }` | 获取当前页是否存在下一页。 |
| 属性 | `bool HasPreviousPage { get; }` | 获取当前页是否存在上一页。 |
| 属性 | `bool IsEmpty { get; }` | 获取过滤结果是否为空。 |
| 属性 | `int CurrentPage { get; }` | 获取当前页的 0 基索引（过滤结果为空时恒为 `0`）。 |
| 属性 | `int CurrentPageNumber { get; }` | 获取适合 UI 显示的 1 基页码（过滤结果为空时返回 `0`）。 |
| 属性 | `int FilteredCount { get; }` | 获取应用当前过滤谓词后的条目总数。 |
| 属性 | `int PageSize { get; }` | 获取每页展示的最大条数。 |
| 属性 | `int TotalItems { get; }` | 获取原始未过滤数据源的条目总数。 |
| 属性 | `int TotalPages { get; }` | 获取根据 `CollectionFilterPaginator<T>.FilteredCount` 与 `CollectionFilterPaginator<T>.PageSize` 计算得到的总页数。 |
| 属性 | `IReadOnlyList<T> CurrentPageItems { get; }` | 获取当前页条目的只读切片视图（实时反映后续翻页与过滤变更）。 |
| 属性 | `IReadOnlyList<T> FilteredItems { get; }` | 获取过滤后的完整只读视图（实时反映后续状态变更）。 |
| 方法 | `bool FirstPage()` | 跳转到第一页。 返回：页码发生变化返回 `true`。 |
| 方法 | `bool GoToPage(int pageIndex)` | 跳转到指定 0 基页码（自动夹取至合法页码范围）。 返回：若当前页码发生实际变化则返回 `true`。 |
| 方法 | `bool LastPage()` | 跳转到最后一页。 返回：页码发生变化返回 `true`。 |
| 方法 | `bool NextPage()` | 前进到下一页。 返回：成功翻页返回 `true`。 |
| 方法 | `bool PreviousPage()` | 返回上一页。 返回：成功翻页返回 `true`。 |
| 方法 | `IReadOnlyList<T> GetCurrentPageSlice()` | 返回当前页条目的只读视图。 返回：当前页切片。 |
| 方法 | `void ClearFilter(bool resetToFirstPage)` | 清除当前过滤谓词并恢复展示全部数据。 |
| 方法 | `void CopyCurrentPageTo(IList<T> destination)` | 将当前页条目复制到调用方提供的目标列表，便于零额外分配的 UI 同步循环。 |
| 方法 | `void Refresh()` | 重新对当前数据源执行过滤谓词与分页夹取（适用于原地修改元素属性后主动刷新）。 |
| 方法 | `void SetFilter(Func<T, bool>? predicate, bool resetToFirstPage)` | 设置或替换过滤谓词并重新计算过滤结果与当前页切片。 |
| 方法 | `void SetPageSize(int pageSize)` | 调整每页展示条数并自动夹取当前页码。 |
| 方法 | `void SetSource(IEnumerable<T> items)` | 替换底层数据源、重新应用当前过滤谓词并夹取当前页码。 |
| 事件 | `event EventHandler? Changed` | 当数据源、过滤条件、每页条数或当前页码发生变化并完成状态重算时触发。 |

### `DockedCardAnchor` {#type-gframework-game-ui-dockedcardanchor}

`public enum DockedCardAnchor`

停靠检查卡片的首选停靠锚位策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AnchorTarget` | 优先停靠于指定目标矩形旁，空间不足或被 HUD 遮挡时自动翻边与避让。 |
| 字段 | `BottomCenter` | 停靠于安全区底部居中。 |
| 字段 | `BottomLeft` | 停靠于安全区左下角。 |
| 字段 | `BottomRight` | 停靠于安全区右下角。 |
| 字段 | `MiddleLeft` | 停靠于安全区左侧居中。 |
| 字段 | `MiddleRight` | 停靠于安全区右侧居中。 |
| 字段 | `TopCenter` | 停靠于安全区顶部居中。 |
| 字段 | `TopLeft` | 停靠于安全区左上角。 |
| 字段 | `TopRight` | 停靠于安全区右上角。 |

### `DockedCardLayoutRequest` {#type-gframework-game-ui-dockedcardlayoutrequest}

`public sealed class DockedCardLayoutRequest`

停靠卡片布局求解请求。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DockedCardLayoutRequest(UiLayoutSize CardSize, UiLayoutRect ViewportRect)` | 停靠卡片布局求解请求。 |
| 属性 | `bool ClampSizeToViewport { get; init; }` | 获取或设置是否将超出安全区宽高的卡片尺寸同步夹取到安全区内部（默认 `false`）。 |
| 属性 | `DockedCardAnchor Anchor { get; init; }` | 获取或设置首选停靠锚位（默认 `DockedCardAnchor.BottomRight`）。 |
| 属性 | `float ObstacleGap { get; init; }` | 获取或设置卡片与避让障碍物或目标锚点之间的最小间距（像素，默认 `8f`）。 |
| 属性 | `IReadOnlyList<UiLayoutRect>? AvoidRects { get; init; }` | 获取或设置需要避让的常驻 HUD 或障碍矩形集合。 |
| 属性 | `UiLayoutInsets SafeInsets { get; init; }` | 获取或设置四边视口安全留白（默认四边 `12f`）。 |
| 属性 | `UiLayoutRect ViewportRect { get; init; }` | 当前逻辑视口矩形。 |
| 属性 | `UiLayoutRect? TargetRect { get; init; }` | 获取或设置当 `DockedCardLayoutRequest.Anchor` 为 `DockedCardAnchor.AnchorTarget` 时的目标锚点矩形。 |
| 属性 | `UiLayoutSize CardSize { get; init; }` | 待停靠卡片的逻辑尺寸。 |

### `DockedCardLayoutResult` {#type-gframework-game-ui-dockedcardlayoutresult}

`public readonly struct DockedCardLayoutResult`

停靠卡片布局求解结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DockedCardLayoutResult(UiLayoutRect Rect, float OverlapArea, bool WasShifted)` | 停靠卡片布局求解结果。 |
| 属性 | `bool WasShifted { get; init; }` | 是否因障碍物避让偏离了初始首选停靠位置。 |
| 属性 | `float OverlapArea { get; init; }` | 最终落点与所有避让矩形的剩余重叠面积（理想无遮挡时为 `0`）。 |
| 属性 | `UiLayoutRect Rect { get; init; }` | 最终停靠并避让后的卡片矩形。 |

### `DockedCardLayoutSolver` {#type-gframework-game-ui-dockedcardlayoutsolver}

`public static class DockedCardLayoutSolver`

纯 C# 停靠卡片与 HUD 避让布局求解器（无引擎依赖）： 在逻辑视口安全区内计算首选停靠位置，并针对任意常驻 HUD 避让矩形集合进行确定性位移探测， 在无真实重叠优先、满足 `DockedCardLayoutRequest.ObstacleGap` 间距次之、距首选落点最近兜底的准则下选出稳定落点。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `DockedCardLayoutResult Solve(DockedCardLayoutRequest request)` | 根据请求计算停靠卡片的安全视口落点与 HUD 避让结果。 返回：包含最终矩形、剩余真实重叠面积与是否发生避让偏移的 `DockedCardLayoutResult`。 |

### `UiLayoutInsets` {#type-gframework-game-ui-uilayoutinsets}

`public readonly struct UiLayoutInsets`

纯托管四边安全留白值类型。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiLayoutInsets(float Left, float Top, float Right, float Bottom)` | 纯托管四边安全留白值类型。 |
| 属性 | `float Bottom { get; init; }` | 底部留白。 |
| 属性 | `float Left { get; init; }` | 左侧留白。 |
| 属性 | `float Right { get; init; }` | 右侧留白。 |
| 属性 | `float Top { get; init; }` | 顶部留白。 |
| 方法 | `UiLayoutInsets Uniform(float margin)` | 创建四边相等的安全留白。 返回：四边均为 `margin` 的留白结构。 |

### `UiLayoutRect` {#type-gframework-game-ui-uilayoutrect}

`public readonly struct UiLayoutRect`

纯托管二维布局矩形值类型（无引擎依赖，供无头 UI 布局求解器复用）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiLayoutRect(float X, float Y, float Width, float Height)` | 纯托管二维布局矩形值类型（无引擎依赖，供无头 UI 布局求解器复用）。 |
| 属性 | `bool IsEmpty { get; }` | 获取矩形是否为空或非正面积。 |
| 属性 | `float Bottom { get; }` | 获取底边界 Y 坐标。 |
| 属性 | `float Height { get; init; }` | 高度。 |
| 属性 | `float Right { get; }` | 获取右边界 X 坐标。 |
| 属性 | `float Width { get; init; }` | 宽度。 |
| 属性 | `float X { get; init; }` | 左上角 X 坐标。 |
| 属性 | `float Y { get; init; }` | 左上角 Y 坐标。 |
| 方法 | `bool Intersects(UiLayoutRect other)` | 判断当前矩形是否与另一个矩形存在正面积交集。 返回：相交且交集面积大于 0 时返回 `true`。 |
| 方法 | `float IntersectionArea(UiLayoutRect other)` | 计算当前矩形与另一个矩形的交集面积。 返回：非负交集面积（像素平方）。 |

### `UiLayoutSize` {#type-gframework-game-ui-uilayoutsize}

`public readonly struct UiLayoutSize`

纯托管二维布局尺寸值类型。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiLayoutSize(float Width, float Height)` | 纯托管二维布局尺寸值类型。 |
| 属性 | `float Height { get; init; }` | 高度。 |
| 属性 | `float Width { get; init; }` | 宽度。 |

### `UiListAddEntry<TKey>` {#type-gframework-game-ui-uilistaddentry-1}

`public readonly struct UiListAddEntry<TKey>`

表示列表增量 diff 中需要新创建或从节点池取出的项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiListAddEntry(TKey Key, int NewIndex)` | 表示列表增量 diff 中需要新创建或从节点池取出的项。 |
| 属性 | `int NewIndex { get; init; }` | 该项在目标序列中的索引位置。 |
| 属性 | `TKey Key { get; init; }` | 项的唯一键。 |

### `UiListDiffPlan<TKey>` {#type-gframework-game-ui-uilistdiffplan-1}

`public sealed class UiListDiffPlan<TKey>`

表示 `UiListDiffPlanner<T>` 生成的确定性列表增量更新计划： 包含移除列表、新增列表、复用列表、最小相对重排移动列表与目标键顺序。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool HasChanges { get; }` | 获取本次 diff 是否包含任何结构或顺序变更。 |
| 属性 | `bool OrderChanged { get; }` | 获取复用项之间是否发生了相对顺序重排。 |
| 属性 | `IReadOnlyList<TKey> TargetOrder { get; }` | 获取更新完成后的目标键顺序快照。 |
| 属性 | `IReadOnlyList<UiListAddEntry<TKey>> Added { get; }` | 获取本次更新需要新增的项集合（按新索引升序）。 |
| 属性 | `IReadOnlyList<UiListMoveEntry<TKey>> Reordered { get; }` | 获取在保留相对有序最长子序列（LIS）后仍需重排移动的复用项集合（按目标索引升序）。 纯粹在头部或中间插入/删除元素不会将未改变相对顺序的既有项误判为重排。 |
| 属性 | `IReadOnlyList<UiListRemoveEntry<TKey>> Removed { get; }` | 获取本次更新需要移除的项集合（按旧索引升序）。 |
| 属性 | `IReadOnlyList<UiListReuseEntry<TKey>> Reused { get; }` | 获取本次更新可原地复用的既有项集合（按新索引升序）。 |

### `UiListDiffPlanner` {#type-gframework-game-ui-uilistdiffplanner}

`public static class UiListDiffPlanner`

`UiListDiffPlanner<T>` 的静态便捷入口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `UiListDiffPlan<TKey> Plan<TKey>(IReadOnlyList<TKey> previousKeys, IReadOnlyList<TKey> nextKeys, IEqualityComparer<TKey>? comparer)` | 计算两个键序列之间的确定性列表增量更新计划。 返回：增量更新计划。 |

### `UiListDiffPlanner<TKey>` {#type-gframework-game-ui-uilistdiffplanner-1}

`public sealed class UiListDiffPlanner<TKey>`

纯 C# 确定性键值列表增量 diff 规划器（零反射、AOT 兼容）： 比较旧键序列与新键序列，规划最小化的移除、新增、复用与基于最长递增子序列（LIS）的重排操作， 供对象池化列表控件增量同步子节点，避免整表销毁重建。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiListDiffPlanner(IEqualityComparer<TKey>? comparer)` | 纯 C# 确定性键值列表增量 diff 规划器（零反射、AOT 兼容）： 比较旧键序列与新键序列，规划最小化的移除、新增、复用与基于最长递增子序列（LIS）的重排操作， 供对象池化列表控件增量同步子节点，避免整表销毁重建。 |
| 属性 | `IEqualityComparer<TKey> Comparer { get; }` | 获取当前规划器使用的键比较器。 |
| 方法 | `UiListDiffPlan<TKey> Plan(IReadOnlyList<TKey> previousKeys, IReadOnlyList<TKey> nextKeys)` | 计算从 `previousKeys` 迁移到 `nextKeys` 的确定性增量更新计划。 返回：包含移除、新增、复用与最小重排步骤的 `UiListDiffPlan<T>`。 |

### `UiListMoveEntry<TKey>` {#type-gframework-game-ui-uilistmoveentry-1}

`public readonly struct UiListMoveEntry<TKey>`

表示列表增量 diff 中因相对顺序变化而需要重新排位移动的复用项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiListMoveEntry(TKey Key, int FromIndex, int ToIndex)` | 表示列表增量 diff 中因相对顺序变化而需要重新排位移动的复用项。 |
| 属性 | `int FromIndex { get; init; }` | 该项在旧序列中的原始索引。 |
| 属性 | `int ToIndex { get; init; }` | 该项在目标序列中的目标索引。 |
| 属性 | `TKey Key { get; init; }` | 项的唯一键。 |

### `UiListRemoveEntry<TKey>` {#type-gframework-game-ui-uilistremoveentry-1}

`public readonly struct UiListRemoveEntry<TKey>`

表示列表增量 diff 中需要卸载或归还对象池的移除项。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiListRemoveEntry(TKey Key, int PreviousIndex)` | 表示列表增量 diff 中需要卸载或归还对象池的移除项。 |
| 属性 | `int PreviousIndex { get; init; }` | 该项在旧序列中的索引位置。 |
| 属性 | `TKey Key { get; init; }` | 项的唯一键。 |

### `UiListReuseEntry<TKey>` {#type-gframework-game-ui-uilistreuseentry-1}

`public readonly struct UiListReuseEntry<TKey>`

表示列表增量 diff 中保留并复用的既有项及其新旧索引映射。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiListReuseEntry(TKey Key, int PreviousIndex, int NewIndex)` | 表示列表增量 diff 中保留并复用的既有项及其新旧索引映射。 |
| 属性 | `int NewIndex { get; init; }` | 该项在新序列中的索引位置。 |
| 属性 | `int PreviousIndex { get; init; }` | 该项在旧序列中的索引位置。 |
| 属性 | `TKey Key { get; init; }` | 项的唯一键。 |

### `UiRegistry` {#type-gframework-game-ui-uiregistry}

`public sealed class UiRegistry`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiRegistry()` | — |
| 方法 | `UiRegistry Register(UiRoute route, Func<UiViewContext, CancellationToken, Task<IUiView>> factory)` | — |
| 方法 | `UiRegistry Register<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route, Func<TArgs, UiDialogContext<TResult>, CancellationToken, Task<IUiView>> factory)` | — |
| 方法 | `UiRegistry Register<TArgs>(UiRoute<TArgs> route, Func<TArgs, UiViewContext, CancellationToken, Task<IUiView>> factory)` | — |
| 方法 | `UiRegistry Register<TResult>(UiDialogRoute<TResult> route, Func<UiDialogContext<TResult>, CancellationToken, Task<IUiView>> factory)` | — |
| 方法 | `UiRegistry RegisterRetained(UiRoute route, Func<UiViewContext, CancellationToken, Task<IUiView>> factory, Func<IUiView, UiViewContext, CancellationToken, Task>? onRebind, Func<CancellationToken, ValueTask>? onDisposeUnused, Func<CancellationToken, ValueTask>? onDisposeOnStop)` | — |
| 方法 | `UiRegistry RegisterRetained<TArgs>(UiRoute<TArgs> route, Func<TArgs, UiViewContext, CancellationToken, Task<IUiView>> factory, Func<IUiView, TArgs, UiViewContext, CancellationToken, Task>? onRebind, Func<CancellationToken, ValueTask>? onDisposeUnused, Func<CancellationToken, ValueTask>? onDisposeOnStop)` | — |

### `UiService` {#type-gframework-game-ui-uiservice}

`public sealed class UiService`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiService(UiRegistry routes, IUiHost host, IGameDispatcher dispatcher, IPauseStackManager? pause, ILogger<UiService>? logger, IEnumerable<IUiGuard>? guards)` | — |
| 属性 | `UiSnapshot Snapshot { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool IsOpen(string routeKey)` | 继承自基类或接口文档。 |
| 方法 | `Task StopAsync()` | 继承自基类或接口文档。 |
| 方法 | `Task<bool> DispatchActionAsync(UiInputAction action, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<DialogResult<TResult>> ShowDialogAsync<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route, TArgs args, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IAsyncDisposable> MountExternalViewAsync(IUiView view, string routeKey, UiRouteOptions? options, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<IAsyncDisposable> MountExternalViewAsync(IUiView view, UiRouteOptions? options, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> BackAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> ClearAsync(bool includePersistentOverlays, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> ClearAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> CloseAsync(UiInstanceHandle handle, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> CloseByRouteKeyAsync(string routeKey, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> PushAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> ReplaceAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, UiOpenOptions? openOptions, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `ValueTask DisposeAsync()` | 继承自基类或接口文档。 |
| 事件 | `event Action<UiStackSnapshot>? SnapshotChanged` | 继承自基类或接口文档。 |
