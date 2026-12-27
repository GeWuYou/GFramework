---
title: "GFramework.Game API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Game."
packages:
  - "GeWuYou.GFramework.Game"
doc_type: "reference"
generated: true
---

# GFramework.Game {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Game` |
| Assembly | `GFramework.Game` |
| Target Frameworks | `net8.0;net9.0;net10.0` |
| Namespaces | 16 |
| Documented Types | 104 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Game.Config`](#ns-gframework-game-config) | 2 |
| [`GFramework.Game.Content`](#ns-gframework-game-content) | 9 |
| [`GFramework.Game.Data`](#ns-gframework-game-data) | 35 |
| [`GFramework.Game.Extensions`](#ns-gframework-game-extensions) | 1 |
| [`GFramework.Game.Input`](#ns-gframework-game-input) | 5 |
| [`GFramework.Game.Internal`](#ns-gframework-game-internal) | 2 |
| [`GFramework.Game.Modding`](#ns-gframework-game-modding) | 10 |
| [`GFramework.Game.Routing`](#ns-gframework-game-routing) | 1 |
| [`GFramework.Game.Runtime`](#ns-gframework-game-runtime) | 6 |
| [`GFramework.Game.Scene`](#ns-gframework-game-scene) | 5 |
| [`GFramework.Game.Scene.Handler`](#ns-gframework-game-scene-handler) | 2 |
| [`GFramework.Game.Serializer`](#ns-gframework-game-serializer) | 1 |
| [`GFramework.Game.Setting`](#ns-gframework-game-setting) | 4 |
| [`GFramework.Game.Setting.Events`](#ns-gframework-game-setting-events) | 7 |
| [`GFramework.Game.Storage`](#ns-gframework-game-storage) | 7 |
| [`GFramework.Game.UI`](#ns-gframework-game-ui) | 7 |

## `GFramework.Game.Config` {#ns-gframework-game-config}

### `ConfigRegistry` {#type-gframework-game-config-configregistry}

默认配置注册表实现。 该类型负责统一管理按名称注册的配置表，并在消费端提供类型安全的解析入口。 为了支持开发期热重载，注册行为采用覆盖策略而不是拒绝重复名称。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Count` | 获取已注册的配置表数量。 |
| Method | `Clear()` | 清空注册表中的所有配置表。 |
| Method | `GetTable<TKey, TValue>(string name)` | 根据名称获取已注册的配置表，并进行类型验证。 Returns: 返回类型匹配的配置表实例。 |
| Method | `GetTableNames()` | 获取所有已注册配置表的名称集合，按字典序排序。 Returns: 返回只读的配置表名称集合。 |
| Method | `HasTable(string name)` | 检查指定名称的配置表是否已注册。 Returns: 如果配置表已注册则返回 true，否则返回 false。 |
| Method | `RegisterTable<TKey, TValue>(string name, IConfigTable<TKey, TValue> table)` | 注册一个配置表到注册表中。 如果同名的配置表已存在，则会覆盖原有注册以支持热重载。 |
| Method | `RemoveTable(string name)` | 从注册表中移除指定名称的配置表。 Returns: 如果配置表存在并被成功移除则返回 true，否则返回 false。 |
| Method | `TryGetTable(string name, ref IConfigTable table)` | 尝试根据名称获取原始配置表。 Returns: 如果找到指定名称的配置表则返回 true，否则返回 false。 |
| Method | `TryGetTable<TKey, TValue>(string name, ref IConfigTable<TKey, TValue> table)` | 尝试根据名称获取配置表，操作失败时不会抛出异常。 Returns: 如果找到指定名称且类型匹配的配置表则返回 true，否则返回 false。 |

### `InMemoryConfigTable<TKey, TValue>` {#type-gframework-game-config-inmemoryconfigtable-2}

基于内存字典的只读配置表实现。 该实现用于 Runtime MVP 阶段，为加载器和注册表提供稳定的只读查询对象。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemoryConfigTable(IEnumerable<TValue> values, Func<TValue, TKey> keySelector, IEqualityComparer<TKey> comparer)` | 使用配置项序列和主键选择器创建内存配置表。 |
| Property | `Count` | 获取配置表中配置项的数量。 |
| Property | `KeyType` | 获取配置表的主键类型。 |
| Property | `ValueType` | 获取配置表的值类型。 |
| Method | `All()` | 获取配置表中所有配置项的集合。 Returns: 返回所有配置项值的只读集合。 |
| Method | `ContainsKey(object)` | Inherited documentation. |
| Method | `ContainsKey(TKey key)` | 检查指定主键的配置项是否存在于配置表中。 Returns: 如果配置项已存在则返回 true，否则返回 false。 |
| Method | `Get(TKey key)` | 根据主键获取配置项的值。 Returns: 返回对应主键的配置项值。 |
| Method | `TryGet(TKey key, ref TValue value)` | 尝试根据主键获取配置项的值，操作失败时不会抛出异常。 Returns: 如果找到指定主键的配置项则返回 true，否则返回 false。 |

## `GFramework.Game.Content` {#ns-gframework-game-content}

### `ContentCatalog` {#type-gframework-game-content-contentcatalog}

A fully validated, structurally immutable session catalog. Create another session after restart to change content. DTOs are game-owned and must be treated as read-only by consumers.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentCatalog(ContentLoadPlan, IReadOnlyDictionary<string, IConfigTable>, IReadOnlySet<ContentReference>, IReadOnlyDictionary<ContentReference, IReadOnlyList<ContentSource>>, IReadOnlyDictionary<ValueTuple<ContentRef...` | Publishes a prepared catalog only after all operations and validations succeed. |
| Property | `Packages` | Gets package declarations for diagnostics and explicit save compatibility decisions. |
| Property | `Snapshot` | Gets the exact content set and effective load sequence. |
| Property | `TableNames` | Gets registered table names in stable order. |
| Method | `Contains(ContentReference reference)` | Checks whether a game or save reference resolves in this session. Returns: Whether the referenced row exists. |
| Method | `GetFieldSource(ContentReference reference, string fieldPath)` | Finds the last operation supplying a field; array elements inherit the array's source. Returns: The effective source, or null if no field is known. |
| Method | `GetSources(ContentReference reference)` | Gets every add, replacement, patch or removal contribution to a record. Returns: Contributions in effective application order. |
| Method | `GetTable<T>(string tableName)` | Gets a typed read-only table; content does not select CLR types. Returns: The complete table for this session. |

### `ContentLoadPlan` {#type-gframework-game-content-contentloadplan}

A complete dependency-resolved session plan; native mounting remains the host's responsibility.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentLoadPlan(IEnumerable<ContentPack> packages)` | Captures actual package order after dependency and player-preference resolution. |
| Property | `Packages` | Gets the actual immutable package sequence. |
| Property | `Snapshot` | Gets the exact set and order for save compatibility checks. |

### `ContentPack` {#type-gframework-game-content-contentpack}

A discovered package with scoped file access; paths never grant script execution or host trust.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentPack(string rootPath, ContentPackManifest manifest, string fingerprint)` | Creates a package descriptor, normally through discovery. |
| Constructor | `ContentPack(string rootPath, ContentPackManifest manifest, string fingerprint, bool isFingerprintComputed, long maxFullHashResourcePackBytes)` | Creates a package descriptor with explicit discovery fingerprint metadata. |
| Property | `Fingerprint` | Gets the exact discovered file fingerprint, or `ContentPack.DeferredFingerprint` when hashing was skipped. |
| Property | `IsFingerprintComputed` | Gets whether a file fingerprint was computed during discovery (always `false` for skipped disabled packs). |
| Property | `Manifest` | Gets package declarations; these are data, not a trust decision. |
| Property | `MaxFullHashResourcePackBytes` | Gets the opaque `.pck` full-hash byte threshold applied when computing `ContentPack.Fingerprint`. |
| Property | `RootPath` | Gets the physical package root, for host-specific loading only. |
| Method | `GetFilePath(string relativePath)` | Resolves a package-relative file after rejecting rooted paths, traversal and symbolic links. Returns: Validated physical file path. |
| Method | `ReadTextAsync(string relativePath, CancellationToken cancellationToken)` | Reads a bounded data document from this package without interpreting runtime types. Returns: Document text. |
| Method | `RejectLink(string path)` | Rejects filesystem redirects, including links to otherwise valid package files. |
| Method | `ValidateRelativePath(string relativePath)` | Checks a path's portable syntax before any filesystem access. |
| Field | `DeferredFingerprint` | 标记发现阶段因内容包处于禁用状态而跳过指纹计算的占位值； 该值永远不会通过加载期与代码模组宿主（`GameModHost`）的完整性校验。 |

### `ContentPackDiscovery` {#type-gframework-game-content-contentpackdiscovery}

Discovers local directory packages and fingerprints enabled packages before resolution.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentPackDiscovery()` | 使用默认策略创建内容包发现器（对全部已发现内容包计算指纹，并对超过默认阈值的 `.pck` 归档启用有界采样）。 |
| Constructor | `ContentPackDiscovery(ContentPackDiscoveryOptions options)` | 使用指定发现策略创建内容包发现器。 |
| Method | `ComputeFingerprintAsync(string root, CancellationToken cancellationToken)` | Recomputes the installed file snapshot using the default opaque `.pck` threshold. Returns: Canonical SHA-256 fingerprint. |
| Method | `ComputeFingerprintAsync(string root, long maxFullHashResourcePackBytes, CancellationToken cancellationToken)` | 重新计算指定内容包根目录的确定性指纹；所有非 `.pck` 文件始终全量哈希， 超过 `maxFullHashResourcePackBytes` 的不透明 `.pck` 归档使用有界头/中/尾采样。 Returns: 规范小写 SHA-256 十六进制指纹。 |
| Method | `DiscoverAsync(IEnumerable<string>, CancellationToken)` | Inherited documentation. |
| Method | `ValidateManifest(ContentPackManifest manifest)` | Validates declarations both for disk discovery and explicit host-created descriptors. |

### `ContentPackDiscoveryOptions` {#type-gframework-game-content-contentpackdiscoveryoptions}

控制内容包发现阶段的指纹计算策略，允许跳过禁用包哈希并对超大不透明资源归档采用有界采样指纹。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `EnabledPackIds` | 获取或设置需要在发现阶段计算指纹的已启用内容包 ID 集合； 为 `null` 时对所有发现到的内容包计算指纹。 指定该集合后，未包含在内的禁用包仍会验证清单结构，但跳过文件哈希并标记为延迟指纹（`ContentPack.DeferredFingerprint`）。 |
| Property | `MaxFullHashResourcePackBytes` | 获取或设置不透明 `.pck` 资源归档在发现阶段执行全量字节哈希的大小上限（字节）。 超过该阈值的 `.pck` 文件改为计算确定性的头部/中部/尾部有界采样指纹，避免重复读取超大资源归档； 非 `.pck` 文件（如清单、YAML 配置与托管程序集 DLL）始终执行 100% 全量字节哈希。 设为 `long.MaxValue` 可强制全量哈希所有 `.pck` 文件。 |
| Field | `DefaultMaxFullHashResourcePackBytes` | 默认对不透明 `.pck` 资源归档执行全量字节哈希的最大文件字节数（16 MiB）。 |

### `ContentPackManifestJsonContext` {#type-gframework-game-content-contentpackmanifestjsoncontext}

为 `ContentPackDiscovery` 的清单解析提供 NativeAOT 与裁剪安全的 `Text.Json` 源生成上下文。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentPackManifestJsonContext()` | Inherited documentation. |
| Constructor | `ContentPackManifestJsonContext(JsonSerializerOptions)` | Inherited documentation. |
| Property | `Boolean` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `ContentCodeEntrypoint` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `ContentPackDependency` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `ContentPackManifest` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `ContentVersionRange` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `Default` | The default `JsonSerializerContext` associated with a default `JsonSerializerOptions` instance. |
| Property | `GeneratedSerializerOptions` | The source-generated options associated with this context. |
| Property | `Int32` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `IReadOnlyListContentPackDependency` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `IReadOnlyListString` | Defines the source generated JSON serialization contract metadata for a given type. |
| Property | `String` | Defines the source generated JSON serialization contract metadata for a given type. |
| Method | `GetTypeInfo(Type)` | Inherited documentation. |

### `ContentPackResolver` {#type-gframework-game-content-contentpackresolver}

Resolves one deterministic startup content set. Dependencies always precede their users; player preferences determine the remaining order, and discovery never enables optional content.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Resolve(IEnumerable<ContentPack> packages, ContentPackProfile profile, ContentHostCompatibility host)` | Validates activation and compatibility before constructing an effective load plan. Returns: A complete ordered plan; no package is silently omitted to make it succeed. |

### `ContentVersionRules` {#type-gframework-game-content-contentversionrules}

Validates the deliberately small three-component content version contract.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Contains(string version, ContentVersionRange range)` | Tests a version against inclusive minimum and exclusive maximum bounds. Returns: Whether the version falls within the range. |
| Method | `Parse(string value)` | Parses a canonical release version; prerelease and abbreviated versions are not accepted. Returns: Comparable release version. |
| Method | `Validate(ContentVersionRange range)` | Rejects malformed or empty compatibility ranges before loading any package content. |

### `IContentPackSource` {#type-gframework-game-content-icontentpacksource}

Discovers package descriptors without enabling them or loading native resources.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `DiscoverAsync(IEnumerable<string> roots, CancellationToken cancellationToken)` | Discovers packages from configured roots; malformed packages remain explicit failures. Returns: Discovered packages; newly discovered optional packages are not implicitly enabled. |

## `GFramework.Game.Data` {#ns-gframework-game-data}

### `ContentSaveIssue` {#type-gframework-game-data-contentsaveissue}

Provides a structured difference suitable for a game's load/recovery dialog.

> Creates one content difference.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentSaveIssue(ContentSaveIssueKind kind, string detail, bool blocking, string packId, ContentReference reference)` | Provides a structured difference suitable for a game's load/recovery dialog. |
| Property | `Blocking` | Gets whether the game must use explicit recovery/import before loading. |
| Property | `Detail` | Gets the explanation for logs or a load dialog. |
| Property | `Kind` | Gets the stable difference category. |
| Property | `PackId` | Gets the affected package identifier. |
| Property | `Reference` | Gets the unresolved content reference. |

### `ContentSaveIssueKind` {#type-gframework-game-data-contentsaveissuekind}

Identifies a content difference between a save and the running content session.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AdditionalPack` | A new package is enabled; this is advisory. |
| Field | `IncompatiblePack` | A package version or fingerprint is not declared compatible. |
| Field | `LoadOrderChanged` | The order of retained packages changed; this is advisory. |
| Field | `MissingContent` | A stored content reference no longer resolves. |
| Field | `MissingMetadata` | The envelope lacks content metadata and requires an explicit game-owned recovery decision. |
| Field | `MissingPack` | A previously used package is no longer enabled. |

### `ContentSaveOptions` {#type-gframework-game-data-contentsaveoptions}

Game-owned content policy operating on current-schema documents before CLR DTO conversion. Preparation callbacks must be pure: no world mutation, file writes, or calls to unavailable mod code are permitted.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CurrentCatalog` | Gets the game's immutable active content session. |
| Property | `EnumerateReferences` | Gets every content reference across current-schema game and mod blocks. |
| Property | `IsPackCompatible` | Gets a compatibility override; otherwise exact stamps or declared old-version ranges apply. |
| Property | `RecoverAsync` | Gets a pure recovery transformation; absent means blocking differences cannot be repaired. |

### `ContentSaveReport` {#type-gframework-game-data-contentsavereport}

Read-only source content differences supplied to pure document recovery during preparation. This report does not authorize writes; confirmation applies to the complete immutable prepared candidate.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentSaveReport(int, string, ContentSnapshot, ContentSnapshot, IReadOnlyList<ContentSaveIssue>)` | Creates a report issued by one repository instance. |
| Property | `CurrentContent` | Gets the active content session used during preparation. |
| Property | `HasChanges` | Gets whether any blocking or advisory differences were found. |
| Property | `Issues` | Gets all blocking and advisory differences in deterministic order. |
| Property | `RequiresRecovery` | Gets whether ordinary loading is blocked. |
| Property | `SavedContent` | Gets the save's previous content metadata. |
| Property | `Slot` | Gets the inspected slot. |
| Property | `SourceFingerprint` | Gets the exact original serialized-file hash for source diagnostics. |

### `DataLocation` {#type-gframework-game-data-datalocation}

不可变的数据位置值对象，描述持久化键、存储介质类别、命名空间与扩展元数据。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DataLocation(string key, StorageKinds kinds, string namespace, IReadOnlyDictionary<string, string> metadata)` | 初始化一个数据位置描述。 |
| Property | `Key` | Inherited documentation. |
| Property | `Kinds` | Inherited documentation. |
| Property | `Metadata` | Inherited documentation. |
| Property | `Namespace` | Inherited documentation. |

### `DataRepository` {#type-gframework-game-data-datarepository}

数据仓库类，用于管理游戏数据的存储和读取。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DataRepository(IStorage storage, DataRepositoryOptions options, Action<object> publishEvent, ILogger observerLogger)` | 数据仓库类，用于管理游戏数据的存储和读取。 |
| Method | `BackupIfNeededAsync<T>(string key, CancellationToken cancellationToken)` | 在覆盖旧值前为当前存储键创建备份；当底层存储支持 `IStorageBackup` 时直接复制原始字节快照以实现无损备份， 否则回退到按当前类型的读写备份。 |
| Method | `DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | 异步删除指定位置的数据 |
| Method | `ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | 检查指定位置的数据是否存在 Returns: 如果数据存在返回true，否则返回false |
| Method | `LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | 异步加载指定位置的数据 Returns: 加载的数据对象 |
| Method | `RegisterDataType<T>()` | Registers an exact runtime data type for heterogeneous batches using a compiled generic writer. Returns: This repository for composition-time chaining. |
| Method | `SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | 异步批量保存多个数据项 |
| Method | `SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | 异步保存数据到指定位置 |
| Method | `SaveCoreAsync<T>(IDataLocation location, T data, bool emitSavedEvent, CancellationToken cancellationToken)` | 执行单项保存的共享流程，并根据调用入口决定是否发送单项保存事件。 |

### `DefaultSettingsLocationProvider` {#type-gframework-game-data-defaultsettingslocationprovider}

基于约定的默认设置位置提供者，消除各游戏重复手写设置分区键映射样板。

> 默认规则会去除设置类型名尾部的 `Settings` 后缀（若剩余名称非空）并转换为小写 `snake_case` （例如 `AudioSettings` → `audio`、`InputBindingsSettings` → `input_bindings`）。 调用方可通过构造函数映射表或 `DefaultSettingsLocationProvider.Register<T>(string)` 显式覆盖特定类型的键名。 该类型线程安全并缓存解析后的 `IDataLocation` 实例。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DefaultSettingsLocationProvider(IReadOnlyDictionary<Type, string> overrides, StorageKinds kinds, string namespaceName)` | 初始化默认设置位置提供者。 |
| Method | `GetLocation(Type)` | Inherited documentation. |
| Method | `Register(Type type, string key)` | 为指定运行时类型显式注册持久化键名，覆盖默认约定。 Returns: 当前提供者实例，支持链式调用。 |
| Method | `Register<T>(string key)` | 为指定设置类型显式注册持久化键名，覆盖默认约定。 Returns: 当前提供者实例，支持链式调用。 |

### `DocumentStorageExtensions` {#type-gframework-game-data-documentstorageextensions}

在一个服务容器中复用同一文档存储与按键锁。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddDocumentStorage(IServiceCollection services, IStorage storage)` | 为只公开基本存储接口的工厂结果登记同一个存储及其备份能力。释放仍由调用者负责。 Returns: 原服务集合。 |
| Method | `AddDocumentStorage<TStorage>(IServiceCollection services, TStorage storage)` | 登记唯一的存储实例。实例由调用者持有并在所有文档停止后释放。 Returns: 原服务集合。 |

### `GuardedDocumentSlot<T>` {#type-gframework-game-data-guardeddocumentslot-1}

面向单文件版本化文档的有状态守卫槽：在 `VersionedDocumentStore<T>` 之上追踪最近一次观察到的 `DocumentLoadResult<T>` 指纹，统一串联安全读取、指纹守卫写入与指纹守卫删除。

> 适用于在宿主线程串行管理单个进度或断点文档的场景；保存或删除成功后自动刷新当前观察指纹， 拒绝覆写未成功加载、未确认恢复或已被外部并发修改的文档。 调用方保留底层 `IStorage` 的所有权，本类 `GuardedDocumentSlot<T>.Dispose()` 仅释放内部 `VersionedDocumentStore<T>`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedDocumentSlot(IStorage storage, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger logger, Func<string, CancellationToken, Task> deleteOverride)` | 面向单文件版本化文档的有状态守卫槽：在 `VersionedDocumentStore<T>` 之上追踪最近一次观察到的 `DocumentLoadResult<T>` 指纹，统一串联安全读取、指纹守卫写入与指纹守卫删除。 |
| Property | `Observed` | 获取最近一次完整观察到的加载结果（含状态、指纹与错误详情）。 |
| Property | `Status` | 获取最近一次观察到的文档加载状态；尚未调用 `GuardedDocumentSlot<T>.LoadAsync(CancellationToken)` 前返回 `DocumentLoadStatus.ReadFailed`。 |
| Property | `Value` | 获取最近一次有效加载或保存的文档实例；无效或缺失时为 `null`。 |
| Method | `DeleteObservedAsync(bool confirmRecovery, CancellationToken cancellationToken)` | 在确认磁盘内容指纹与最近一次观察完全一致后删除文档，并将槽位重置为 `DocumentLoadStatus.Missing`。 Returns: 删除结果；若当前并非有效已观察文档（或未确认恢复）或磁盘已被外部改动，则返回 `Conflict = true`。 |
| Method | `Dispose()` | Inherited documentation. |
| Method | `LoadAsync(CancellationToken cancellationToken)` | 异步读取并刷新当前观察状态与指纹。 Returns: 完整加载结果。 |
| Method | `SaveAsync(T data, bool confirmRecovery, CancellationToken cancellationToken)` | 依据最近一次观察到的文档指纹执行受保护保存，成功后同步更新当前观察值与指纹。 Returns: 保存结果；若尚未成功读取则返回 `DocumentSaveStatus.WriteFailed`，若未确认恢复则返回 `DocumentSaveStatus.Conflict`。 |

### `GuardedSaveLoadSnapshot<TProfile, TCheckpoint>` {#type-gframework-game-data-guardedsaveloadsnapshot-2}

表示主档案槽与局内断点槽一次联合加载的不可变快照结果。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedSaveLoadSnapshot(DocumentLoadResult<TProfile> Profile, DocumentLoadResult<TCheckpoint> Checkpoint)` | 表示主档案槽与局内断点槽一次联合加载的不可变快照结果。 |
| Property | `Checkpoint` | 局内断点槽的加载结果。 |
| Property | `Profile` | 主档案槽的加载结果。 |

### `GuardedSaveWorkflow<TProfile, TCheckpoint>` {#type-gframework-game-data-guardedsaveworkflow-2}

协调主档案（Profile）与局内断点（Checkpoint）两个 `GuardedDocumentSlot<T>` 的单文件守卫存档工作流， 统一管理加载、恢复确认状态、受保护保存、代际自动存档合并、双阶段结算与断点清理，避免游戏侧重复编排双槽状态机。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedSaveWorkflow(GuardedDocumentSlot<TProfile> profileSlot, GuardedDocumentSlot<TCheckpoint> checkpointSlot, bool ownsSlots)` | 协调主档案（Profile）与局内断点（Checkpoint）两个 `GuardedDocumentSlot<T>` 的单文件守卫存档工作流， 统一管理加载、恢复确认状态、受保护保存、代际自动存档合并、双阶段结算与断点清理，避免游戏侧重复编排双槽状态机。 |
| Property | `AnyRequiresRecovery` | 获取主档案或断点中是否任一项需要玩家确认恢复。 |
| Property | `Checkpoint` | 获取最近一次有效加载或保存的局内断点实例。 |
| Property | `CheckpointGeneration` | 获取当前局内断点会话代际编号；每次调用 `GuardedSaveWorkflow<T1, T2>.BeginSessionAsync(CancellationToken)`、`GuardedSaveWorkflow<T1, T2>.ClearCheckpointAsync(bool, CancellationToken)` 或 `GuardedSaveWorkflow<T1, T2>.SettleAsync(T, bool, bool, CancellationToken)` 都会递增，使旧局内仍在队列中的自动存档自动失效。 |
| Property | `CheckpointRequiresRecovery` | 获取局内断点槽是否处于损坏或不兼容版本、需要玩家确认恢复的状态。 |
| Property | `CheckpointSlot` | 获取底层局内断点守卫槽。 |
| Property | `HasPendingCheckpointCleanup` | 获取上一轮双阶段结算是否因主档案已提交但断点清理未完成而仍存在待重试的断点清理。 |
| Property | `HasValidCheckpoint` | 获取当前是否存在有效的局内断点文档。 |
| Property | `PendingAutoSaveTask` | 获取当前在途自动存档队列的异步任务，供切场景或宿主退出前等待落盘完成。 |
| Property | `Profile` | 获取最近一次有效加载或保存的主档案实例。 |
| Property | `ProfileRequiresRecovery` | 获取主档案槽是否处于损坏或不兼容版本、需要玩家确认恢复的状态。 |
| Property | `ProfileSlot` | 获取底层主档案守卫槽。 |
| Method | `BeginSessionAsync(CancellationToken cancellationToken)` | 开启新的一局存档会话：递增断点代际、丢弃尚未执行的旧局自动存档队列并等待在途写入结束。 Returns: 新的断点会话代际编号。 |
| Method | `ClearCheckpointAsync(bool confirmRecovery, CancellationToken cancellationToken)` | 在确认断点指纹未发生外部变更后安全删除当前局内断点；若断点本身已缺失则视为成功无操作。 Returns: 删除结果。 |
| Method | `Dispose()` | Inherited documentation. |
| Method | `EnqueueAutoSave(TCheckpoint checkpoint, Action<DocumentSaveResult> onCompleted)` | 将局内断点加入代际合并自动存档队列；若当前已有在途写入则仅保留最新待写入快照， 且当会话代际变化（如已开新局或已进入结算）时自动跳过过期快照，不覆盖新局数据。 Returns: 表示当前自动存档排空批次的任务。 |
| Method | `LoadAllAsync(CancellationToken cancellationToken)` | 顺序读取并刷新主档案槽与局内断点槽的当前状态与指纹。 Returns: 包含两个槽位完整加载结果的快照。 |
| Method | `RetryPendingCheckpointCleanupAsync(bool confirmRecovery, CancellationToken cancellationToken)` | 仅当待清理结算记录绑定的会话代际、断点写入版本与观察指纹仍与当前状态一致时，安全重试该次结算遗留的断点清理； 若已开启新会话或写入了新断点（即便内容指纹相同），则返回冲突而不删除未结算的新进度。 Returns: 重试删除结果。 |
| Method | `SaveCheckpointAsync(TCheckpoint checkpoint, bool confirmRecovery, CancellationToken cancellationToken)` | 依据局内断点槽最近一次观察到的指纹执行受保护保存，并与后台自动存档队列串行化，避免并发写入交错破坏槽位状态。 Returns: 断点保存结果。 |
| Method | `SaveProfileAsync(TProfile profile, bool confirmRecovery, CancellationToken cancellationToken)` | 依据主档案槽最近一次观察到的指纹执行受保护保存。 Returns: 主档案保存结果。 |
| Method | `SettleAsync(TProfile profile, bool clearCheckpoint, bool confirmRecovery, CancellationToken cancellationToken)` | 执行双阶段安全结算：先递增断点代际并等待在途自动存档结束，第一阶段持久化主档案； 仅在主档案保存成功后，第二阶段再按需清理局内断点。若清理失败则标记 `GuardedSaveWorkflow<T1, T2>.HasPendingCheckpointCleanup` 供调用方安全重试。 Returns: 包含主档案保存结果与可选断点清理结果的双阶段结算结果。 |

### `GuardedSettlementResult` {#type-gframework-game-data-guardedsettlementresult}

双阶段结算（先提交主档案，再按需清理局内断点）的结构化结果。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GuardedSettlementResult(DocumentSaveResult ProfileSaveResult, DocumentDeleteResult CheckpointDeleteResult)` | 双阶段结算（先提交主档案，再按需清理局内断点）的结构化结果。 |
| Property | `CheckpointDeleteResult` | 第二阶段局内断点的清理结果；未请求清理或第一阶段失败时为 `null`。 |
| Property | `FullySettled` | 获取全部请求阶段（含可选断点清理）是否均已完成。 |
| Property | `ProfileSaved` | 获取主档案保存是否成功。 |
| Property | `ProfileSaveResult` | 第一阶段主档案的受保护保存结果。 |

### `ISaveDocumentCodec` {#type-gframework-game-data-isavedocumentcodec}

Separates document storage encoding and plain DTO conversion from repository orchestration.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Decode(StorageSnapshot snapshot)` | Decodes and validates an envelope without deserializing its game payload. Returns: A privately owned mutable document. |
| Method | `DeserializeData<T>(JsonObject data)` | Constructs the current DTO only after document transformations have succeeded. Returns: A newly constructed DTO. |
| Method | `Encode(SaveDocument document)` | Encodes a complete document for one atomic storage replacement. Returns: Immutable encoded bytes. |
| Method | `SerializeData<T>(T data)` | Converts a game DTO into plain data without CLR type metadata. Returns: A newly owned JSON object. |

### `JsonSaveDocumentCodec` {#type-gframework-game-data-jsonsavedocumentcodec}

Encodes the stable save envelope as UTF-8 JSON using `Text.Json`. Duplicate property names, trailing tokens, and depths beyond 64 are rejected; no file-controlled CLR type activation is used. Unknown payload fields survive conversion.

> For trimmed and NativeAOT builds, construct this codec with a source-generated `JsonSerializerContext` (via `JsonSaveDocumentCodec(IJsonTypeInfoResolver)` or `JsonSaveDocumentCodec.Create(IJsonTypeInfoResolver)`) or a `JsonSerializerOptions` configured with `JsonSerializerOptions.TypeInfoResolver` so payload DTO serialization never falls back to reflection.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `JsonSaveDocumentCodec()` | Creates a codec using default `Text.Json` payload options. |
| Constructor | `JsonSaveDocumentCodec(IJsonTypeInfoResolver typeInfoResolver)` | Creates a NativeAOT- and trim-safe codec backed by an explicit `IJsonTypeInfoResolver` such as a source-generated `JsonSerializerContext`. |
| Constructor | `JsonSaveDocumentCodec(JsonSerializerOptions options)` | Creates a codec using caller-supplied `JsonSerializerOptions` for payload DTO conversion. |
| Property | `PayloadOptions` | Gets the `JsonSerializerOptions` used for payload DTO conversion. |
| Method | `Create(IJsonTypeInfoResolver typeInfoResolver)` | Creates a NativeAOT- and trim-safe codec backed by the specified `IJsonTypeInfoResolver` or `JsonSerializerContext`. Returns: A configured `JsonSaveDocumentCodec` instance. |
| Method | `Create(JsonSerializerOptions options)` | Creates a codec backed by the specified `JsonSerializerOptions`. Returns: A configured `JsonSaveDocumentCodec` instance. |
| Method | `Decode(StorageSnapshot)` | Inherited documentation. |
| Method | `DeserializeData<T>(JsonObject)` | Inherited documentation. |
| Method | `Encode(SaveDocument)` | Inherited documentation. |
| Method | `ParseStrictJsonObject(string)` | Parses a single UTF-8 JSON object while rejecting duplicate property names and trailing data. |
| Method | `SerializeData<T>(TMethod)` | Inherited documentation. |
| Method | `ValidateEnvelopeShape(JsonObject)` | Requires explicit metadata instead of interpreting missing fields through CLR property defaults. |

### `ModSavePolicy` {#type-gframework-game-data-modsavepolicy}

Declares one active mod's independent data schema and pure conversion graph.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ModSavePolicy(string modId, int currentVersion, SaveMigrationGraph migrations)` | Creates an active mod policy. |
| Property | `CurrentVersion` | Gets the current schema version. |
| Property | `Migrations` | Gets the owner's immutable conversion graph. |
| Property | `ModId` | Gets the owning mod ID. |
| Property | `VersionPath` | Gets an optional complete version path to resolve equal shortest routes. |

### `ModSaveScope` {#type-gframework-game-data-modsavescope}

A mod-bound state capability; the game must expose only the matching handle to each mod.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ModSaveScope(ModSaveSession, string)` | Creates a handle for an already validated active owner. |
| Method | `Read<T>()` | Reads an independent current-schema state DTO. Returns: Stored data or null when absent. |
| Method | `Write<T>(T data)` | Writes a draft without persisting the enclosing save. |

### `ModSaveSession` {#type-gframework-game-data-modsavesession}

Game-owned complete mod snapshot for one run. A loaded session retains that run's unavailable owners; a new session starts empty. A scoped handle can only address its assigned mod namespace. Use on the game's owning thread; persistence takes a deep snapshot and never stores runtime mod objects.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ModSaveSession(Guid, IEnumerable<KeyValuePair<string, SaveDataBlock>>, IReadOnlyDictionary<string, ModSavePolicy>, ISaveDocumentCodec)` | Creates a private draft, retaining inactive blocks but only exposing active owners. |
| Property | `Owner` | Gets the issuing repository, preventing cross-game draft substitution. |
| Method | `ForMod(string modId)` | Returns a capability bound to one active mod; callers cannot choose another namespace on that handle. Returns: A scoped data handle. |
| Method | `Read<T>(string)` | Returns a fresh DTO for the current owner or null when that owner has not saved any state. |
| Method | `Snapshot()` | Captures all blocks, including unavailable mod data, without sharing mutable state. |
| Method | `Write<T>(string, TMethod)` | Replaces only this active owner's payload; unavailable blocks cannot be implicitly deleted. |

### `PreparedSave<TSaveData>` {#type-gframework-game-data-preparedsave-1}

Immutable approval candidate. Public DTO/document/session access returns independent copies; commit uses the private encoded candidate, never a caller-mutated object. Preparing never persists or activates gameplay.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PreparedSave(SavePreparationState, ISaveDocumentCodec, IReadOnlyDictionary<string, ModSavePolicy>)` | Captures exact candidate bytes and the inspection inputs. |
| Property | `Candidate` | Gets the private prepared bytes, inaccessible to game mutation. |
| Property | `CurrentContent` | Gets the active session bound to this decision. |
| Property | `Data` | Gets a fresh current DTO; editing it does not change the approved candidate. |
| Property | `Document` | Gets an independent document for inspection. |
| Property | `Issues` | Gets structured original content differences. |
| Property | `MigrationPath` | Gets selected game and mod conversion steps in execution order. |
| Property | `ModState` | Gets an independent mod draft, including opaque data from unavailable mods. |
| Property | `Original` | Gets the original lossless file. |
| Property | `Owner` | Gets the issuing repository identity. |
| Property | `RequiresCommit` | Gets whether transformed or updated metadata must be explicitly committed before ordinary loading. |
| Property | `RequiresConfirmation` | Gets whether downgrade, lossy conversion or content repair needs an explicit player decision. |
| Property | `SavedContent` | Gets the original package stamps for displaying source versions without exposing raw source bytes. |
| Property | `Slot` | Gets the inspected slot. |
| Property | `SourceFingerprint` | Gets the exact source file identity. |

### `SaveCatalogSlotLoadResult<TEntry, TPayload>` {#type-gframework-game-data-savecatalogslotloadresult-2}

单个多槽位存档读取结果（隔离单个损坏或过期槽位，不阻断其他健康槽位）。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveCatalogSlotLoadResult(SaveCatalogSlotStatus Status, TEntry Entry, TPayload Payload)` | 单个多槽位存档读取结果（隔离单个损坏或过期槽位，不阻断其他健康槽位）。 |
| Property | `Entry` | 匹配的目录条目（目录缺失时为 `null`）。 |
| Property | `Payload` | 加载成功时的槽位载荷（失败或缺失时为 `null`）。 |
| Property | `Status` | 该槽位的加载状态。 |

### `SaveCatalogSlotStatus` {#type-gframework-game-data-savecatalogslotstatus}

多槽位存档目录中单个槽位载荷的健康与加载状态。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Corrupt` | 槽位载荷损坏或读取失败。 |
| Field | `IncompatibleVersion` | 槽位载荷版本不兼容或已过期。 |
| Field | `Missing` | 槽位在目录中不存在或底层载荷文件缺失。 |
| Field | `Valid` | 槽位载荷有效且解析成功。 |

### `SaveCatalogStore<TEntry, TPayload>` {#type-gframework-game-data-savecatalogstore-2}

通用多槽位存档目录与独立槽位载荷协调器： 基于 `GuardedDocumentSlot<T>` 管理一份目录索引文档与多份独立槽位载荷文档， 写入时先落盘载荷再更新目录，删除时先持久化目录再清理载荷，避免出现指向缺失载荷的悬空目录项。

> 线程安全契约：约定在宿主串行流程（如主线程存档协调器）调用；底层文档写入由 `VersionedDocumentStore<T>` 按键串行保护。 调用方保留底层 `IStorage` 的所有权，`SaveCatalogStore<T1, T2>.Dispose()` 仅释放内部目录文档槽。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveCatalogStore(IStorage storage, string catalogKey, Func<IReadOnlyList<TEntry>, string> serializeCatalog, Func<string, DocumentParseResult<List<TEntry>>> parseCatalog, Func<TEntry, string> getSlotId, Func<TEntry, st...` | 使用共享存储、目录文档键以及目录/载荷编解码委托初始化多槽位存档目录存储器。 |
| Property | `CatalogStatus` | 获取目录文档槽最近一次加载状态。 |
| Property | `Entries` | 获取当前内存缓存的目录条目只读视图。 |
| Method | `DeleteSlotAsync(string slotId, bool confirmRecovery, CancellationToken cancellationToken)` | 安全删除指定槽位：先持久化移除该槽位后的目录索引，再清理底层载荷文件； 若目录更新失败或发生取消/异常，则还原内存条目并保留底层载荷文件。 Returns: 成功移除并持久化目录返回 `true`。 |
| Method | `Dispose()` | Inherited documentation. |
| Method | `FindEntry(string slotId)` | 按槽位标识查找当前目录条目（忽略大小写）。 Returns: 匹配的目录条目；未找到返回 `null`。 |
| Method | `InspectAllSlotsAsync(CancellationToken cancellationToken)` | 批量巡检目录内所有槽位的载荷健康状态。 Returns: 以槽位标识为键、健康状态为值的只读字典。 |
| Method | `LoadCatalogAsync(CancellationToken cancellationToken)` | 从底层存储加载或刷新多槽位目录索引。 Returns: 目录文档加载状态。 |
| Method | `LoadSlotAsync(string slotId, CancellationToken cancellationToken)` | 按槽位标识加载并校验独立载荷文档，隔离损坏与过期版本而不抛出异常。 Returns: 包含槽位状态、目录条目与载荷的结构化结果。 |
| Method | `SaveSlotAsync(TEntry entry, TPayload payload, bool confirmRecovery, CancellationToken cancellationToken)` | 写入或覆盖指定槽位：首次操作前自动加载已有目录以防覆盖其他槽位，强制槽位标识与载荷存储键一对一归属， 先原子持久化独立载荷文档，再更新并持久化目录索引；若目录落盘失败或被取消/抛异常，则回滚内存目录并尽力恢复原载荷快照。 Returns: 载荷与目录均持久化成功返回 `true`。 |

### `SaveCommitResult<TSaveData>` {#type-gframework-game-data-savecommitresult-1}

A committed current save and the lossless original backup location.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveCommitResult(TSaveData, string)` | Creates a completed commit result. |
| Property | `BackupKey` | Gets the slot-relative backup key. |
| Property | `Data` | Gets a fresh game DTO decoded from the approved candidate. |

### `SaveConfiguration` {#type-gframework-game-data-saveconfiguration}

存档系统配置

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `SaveFileName` | 存档文件名 (如 "save.json") |
| Property | `SaveRoot` | 存档根目录 (如 "user://saves") |
| Property | `SaveSlotPrefix` | 存档槽位前缀 (如 "slot_") |

### `SaveDataBlock` {#type-gframework-game-data-savedatablock}

A versioned plain-data payload. Conversion works on this block before a current CLR DTO exists.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Data` | Gets or sets the complete JSON object, including fields unknown to the current DTO. |
| Property | `Version` | Gets or sets the game- or mod-owned schema version. |
| Method | `Clone()` | Creates an independent block for pure preparation or caller-owned inspection. Returns: A deep copy. |

### `SaveDocument` {#type-gframework-game-data-savedocument}

Stable outer save envelope. Metadata can be inspected without constructing game DTOs or loading missing mods. Payload versions belong to their game/mod owners; FormatVersion belongs to this envelope codec.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Content` | Gets or sets the effective content set, independently of game data. |
| Property | `FormatVersion` | Gets or sets the envelope format; this implementation understands format 1 only. |
| Property | `Game` | Gets or sets the versioned game payload. |
| Property | `GameId` | Gets or sets the owning game's stable identity. |
| Property | `Mods` | Gets or sets namespaced mod payloads. Unavailable mods remain represented as plain data. |
| Method | `Clone()` | Creates a completely independent document for transformation. Returns: A deep copy without sharing mutable payloads. |

### `SaveMigrationGraph` {#type-gframework-game-data-savemigrationgraph}

Immutable directed schema graph shared by game and mod payloads. Only monotonic routes toward the target are legal. A unique shortest route is selected; equal shortest routes require an explicit version path.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveMigrationGraph(IEnumerable<SaveMigrationStep> steps)` | Captures all declared edges; later caller collection changes cannot alter this policy. |
| Method | `ConvertAsync(SaveDataBlock, IReadOnlyList<SaveMigrationStep>, CancellationToken)` | Executes only the planned edges on private block copies and verifies every declared output version. |
| Method | `FindShortestPath(int, int)` | Visits each schema node once and counts shortest routes up to two. This avoids enumerating exponentially many paths in a branching schema DAG, including the important missing-target case. |
| Method | `MovesToward(int, int, int)` | Restricts conversion to progress toward the target without overshooting or reversing direction. |
| Method | `Plan(int fromVersion, int toVersion, IReadOnlyList<int> versionPath)` | Plans a deterministic monotonic conversion without running any callbacks. Returns: Immutable selected conversion edges. |
| Method | `ResolveExplicitPath(int, int, IReadOnlyList<int>)` | Validates every explicit edge instead of treating a caller-selected route as trusted configuration. |

### `SaveMigrationStep` {#type-gframework-game-data-savemigrationstep}

One explicitly implemented schema edge. The callback is a pure document transformation: it must not persist data, mutate a live game, or depend on unavailable mod code. Opposite edges are registered separately.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveMigrationStep(int fromVersion, int toVersion, string description, Func<SaveDataBlock, CancellationToken, Task<SaveDataBlock>> convertAsync, bool isLossy)` | Creates a forward or backward conversion edge. |
| Property | `ConvertAsync` | Gets the owner-provided pure asynchronous conversion. |
| Property | `Description` | Gets the explanation displayed in preparation results. |
| Property | `FromVersion` | Gets the source schema version. |
| Property | `IsLossy` | Gets whether this conversion can discard information. |
| Property | `ToVersion` | Gets the destination schema version. |

### `SavePreparationRequiredException<TSaveData>` {#type-gframework-game-data-savepreparationrequiredexception-1}

Stops ordinary load when explicit preparation/commit is required; the file remains unchanged.

> Creates a load decision carrying the immutable prepared candidate.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SavePreparationRequiredException(PreparedSave<TSaveData> prepared)` | Stops ordinary load when explicit preparation/commit is required; the file remains unchanged. |
| Property | `Prepared` | Gets the prepared load decision. |

### `SavePreparationState` {#type-gframework-game-data-savepreparationstate}

Groups immutable preparation evidence without a positional constructor spanning unrelated concerns.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Candidate` | Gets validated candidate bytes. |
| Property | `CurrentContent` | Gets the selected content session. |
| Property | `Issues` | Gets original content diagnostics. |
| Property | `MigrationPath` | Gets selected transformation edges. |
| Property | `Original` | Gets original bytes. |
| Property | `Owner` | Gets the issuing repository. |
| Property | `RequiresCommit` | Gets whether a transformed file must be explicitly committed. |
| Property | `RequiresConfirmation` | Gets whether the full candidate needs a player decision. |
| Property | `Slot` | Gets the inspected slot. |

### `SaveRepository<TSaveData>` {#type-gframework-game-data-saverepository-1}

Envelope-level content checks, independent of current game DTO construction.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SaveRepository(IStorage storage, SaveConfiguration configuration, SaveRepositoryOptions<TSaveData> options)` | Creates an explicitly configured document repository; storage must support lossless atomic snapshots. |
| Method | `BuildContentReport(int, string, SaveDocument, ContentCatalog)` | Collects original package differences and current-schema references without activation or writes. |
| Method | `CollectPackageIssues(ContentSnapshot, ContentCatalog, List<ContentSaveIssue>)` | Compares exact package stamps with explicit host/declaration compatibility and preserves order diagnostics. |
| Method | `CommitPreparedAsync(int slot, PreparedSave<TSaveData> prepared, CancellationToken cancellationToken)` | Commits exactly the candidate shown to and accepted by the caller. The caller must obtain explicit confirmation when RequiresConfirmation is true. No callbacks are rerun and no mutable public DTO is trusted. Returns: The committed DTO and original backup location. |
| Method | `CreateBackupKey(string)` | Creates collision-resistant keys within the selected slot. |
| Method | `CreateModState()` | Creates a new run's empty mod snapshot, independent of any existing slot or prior run. Returns: A game-owned draft for a new session. |
| Method | `DeleteAsync(int, CancellationToken)` | Inherited documentation. |
| Method | `EnumerateReferences(SaveDocument)` | Rejects a broken host enumerator instead of silently omitting reference validation. |
| Method | `ExistsAsync(int, CancellationToken)` | Inherited documentation. |
| Method | `GetCurrentCatalog()` | Gets the immutable startup catalog; changing the session invalidates preparation. |
| Method | `GetSlotGate(int)` | Gets the repository-lifetime operation gate for one slot. |
| Method | `GetSlotStorage(int)` | Creates a slot scope after rejecting negative or malformed layouts at the storage boundary. |
| Method | `IsPackCompatible(ContentPackStamp, ContentPackStamp, ContentCatalog)` | Accepts exact identity or an explicit compatibility contract; same-version edits never use version ranges. |
| Method | `ListSlotsAsync(CancellationToken)` | Inherited documentation. |
| Method | `LoadAsync(int, CancellationToken)` | Inherited documentation. |
| Method | `PackStampsEqual(ContentPackStamp, ContentPackStamp)` | Uses ordinal identity for stable comparison across cultures. |
| Method | `PrepareCoreAsync(int, IReadOnlyList<int>, CancellationToken)` | Joins slot admission, pure block conversion and final candidate validation. |
| Method | `PrepareLoadAsync(int slot, CancellationToken cancellationToken)` | Prepares a complete private document without writes or live-world mutation. Conversion and recovery hooks must be pure. Only the successfully transformed document is deserialized as the current game DTO. Returns: An immutable candidate; display its losses before explicitly committing it. |
| Method | `PrepareLoadAsync(int slot, IReadOnlyList<int> versionPath, CancellationToken cancellationToken)` | Prepares using an explicitly selected complete game-version route. Returns: An immutable candidate. |
| Method | `PrepareLockedAsync(int, IReadOnlyList<int>, CancellationToken)` | Prepares a snapshot while the caller owns slot admission, including any existence check. |
| Method | `ReadDocument(StorageSnapshot)` | Decodes outer metadata before any DTO or conversion callback can execute. |
| Method | `RestoreBackupAsync(int slot, string backupKey, CancellationToken cancellationToken)` | Restores exact bytes while first preserving the currently occupied slot in a separate backup. Returns: The displaced file's backup key, or null for an originally empty slot. |
| Method | `SaveAsync(int, TSaveData, CancellationToken)` | Inherited documentation. |
| Method | `SaveCoreAsync(int, TSaveData, Dictionary<string, SaveDataBlock>, CancellationToken)` | Writes one run snapshot, or preserves slot mod blocks only for the game-only convenience API. |
| Method | `SaveDocumentAsync(int slot, TSaveData data, ModSaveSession modState, CancellationToken cancellationToken)` | Atomically writes game state and an explicitly captured mod draft together. Returns: Completion after the whole document is committed. |
| Method | `SnapshotsEqual(ContentSnapshot, ContentSnapshot)` | Compares full immutable startup package order and identity. |
| Method | `ValidateApproval(int, PreparedSave<TSaveData>, StorageSnapshot)` | Rejects cross-slot, cross-repository, source-file and target-session substitution. |
| Method | `ValidateBackupKey(string)` | Limits restoration to this slot's namespace. |
| Method | `ValidateDocumentForCurrentGame(SaveDocument)` | Validates plain references first and current business data only after every document transformation. |

### `SaveRepositoryOptions<TSaveData>` {#type-gframework-game-data-saverepositoryoptions-1}

Explicit immutable-at-composition save policy. No version is inferred by constructing a DTO.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Codec` | Gets the outer document codec and plain DTO converter. |
| Property | `Content` | Gets optional immutable startup content policy. |
| Property | `CurrentVersion` | Gets the schema accepted by the current game. |
| Property | `GameId` | Gets the owning game's stable identity. |
| Property | `Migrations` | Gets separately declared upward and downward game transformations. |
| Property | `ModPolicies` | Gets active mod schema policies; missing owners' blocks are preserved without executing their code. |
| Property | `Validate` | Gets current-DTO business validation performed before any write or game activation. |

### `UnifiedSettingsDataRepository` {#type-gframework-game-data-unifiedsettingsdatarepository}

使用单一文件存储所有设置数据的仓库实现。

> 该仓库通过内存缓存聚合所有设置 section，并在公开的保存或删除操作发生时整文件回写。 虽然底层不是“一项一个文件”，但它仍遵循 `DataRepositoryOptions` 定义的统一契约： 启用自动备份时，覆盖写入前会为整个统一文件创建单份备份；批量保存只发出批量事件，不重复发出单项保存事件。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UnifiedSettingsDataRepository(IStorage storage, IRuntimeTypeSerializer serializer, DataRepositoryOptions options, string fileName, Action<object> publishEvent, ILogger observerLogger)` | 使用单一文件存储所有设置数据的仓库实现。 |
| Property | `IsReadOnlyLatched` | 获取当前仓库是否因损坏加载而处于只读保护锁存状态。 |
| Property | `LastLoadFailure` | 获取触发只读保护锁存时的最近一次加载异常；未触发或已通过 `UnifiedSettingsDataRepository.ClearReadOnlyLatch(bool)` 清除时为 `null`。 |
| Method | `ClearReadOnlyLatch(bool reloadFromStorage)` | 在仓库内部互斥锁保护下显式解除只读保护锁存，允许后续保存与删除重新落盘。 |
| Method | `CloneFile(UnifiedSettingsFile source)` | 复制当前统一文件快照，确保未提交修改不会污染内存中的已提交状态。 Returns: 包含独立 section 映射副本的新快照。 |
| Method | `DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | 删除指定位置的数据 Returns: 异步操作任务 |
| Method | `Dispose()` | 释放仓库持有的异步互斥信号量。 |
| Method | `Dispose(bool disposing)` | 释放受托管资源。 |
| Method | `EnsureLoadedAsync(CancellationToken cancellationToken)` | 确保数据已从存储中加载到缓存，并返回当前已提交快照的本地引用。 Returns: 当前统一设置文件快照。 |
| Method | `EnsureLoadedLockedAsync(CancellationToken cancellationToken)` | 在调用方已持有 `UnifiedSettingsDataRepository._lock` 的前提下确保统一文件已加载。 Returns: 当前统一设置文件快照。 |
| Method | `ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | 检查指定位置的数据是否存在 Returns: 如果数据存在则返回true，否则返回false |
| Method | `GetUnifiedKey()` | 获取统一文件的存储键名。 Returns: 完整的存储键名。 |
| Method | `LoadAllAsync(CancellationToken cancellationToken)` | 加载所有存储的数据项 Returns: 包含所有数据项的字典，键为数据位置键，值为数据对象 |
| Method | `LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | 异步加载指定位置的数据 Returns: 加载的数据对象 |
| Method | `MutateAndPersistAsync(Action<UnifiedSettingsFile> cancellationToken, CancellationToken mutation)` | 将缓存中的所有数据保存到统一文件 |
| Method | `RegisterDataType(IDataLocation location, Type type)` | 注册数据类型到类型注册表中 |
| Method | `SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | 批量保存多个数据项到存储 Returns: 异步操作任务 |
| Method | `SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | 异步保存数据到指定位置 Returns: 异步操作任务 |
| Method | `WriteUnifiedFileCoreAsync(UnifiedSettingsFile currentFile, UnifiedSettingsFile nextFile)` | 将当前缓存快照写回底层存储，并在需要时创建整个文件的备份。 |

### `UnifiedSettingsFile` {#type-gframework-game-data-unifiedsettingsfile}

统一设置文件类，用于管理应用程序的配置设置 实现了版本控制接口，支持配置文件的版本管理

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Sections` | 配置节映射，存储不同类型的配置数据。 |
| Property | `Version` | 配置文件版本号，用于版本控制和兼容性检查 |

### `VersionedDocumentStore<T>` {#type-gframework-game-data-versioneddocumentstore-1}

面向单文件版本化文档（如战役进度、指挥官档案、局内断点存档）的轻量原子存储协调器。

> 该类型在调用方提供的 `IStorage`（必须同时实现 `IStorageBackup`）之上， 使用显式序列化/解析委托（天然支持 `System.Text.Json` 源生成且零反射），统一封装状态区分、 进程内按键串行化以及基于 SHA-256 指纹的乐观锁确认覆写。 所有共享同一 `IStorage` 实例与相同键的 `VersionedDocumentStore<T>` 会自动共享同一把按键串行闸门， 且序列化在加锁与指纹校验前完成，避免序列化期间或同进程多实例并发写导致的覆盖丢失；跨进程协调仍由外层或操作系统文件锁负责。 调用方保留底层 `IStorage` 的所有权；`VersionedDocumentStore<T>.Dispose()` 仅关闭当前协调器实例的访问权限。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `VersionedDocumentStore(IStorage storage, string key, Func<T, string> serialize, Func<string, DocumentParseResult<T>> parse, ILogger logger, Func<string, CancellationToken, Task> deleteOverride)` | 初始化单文件版本化文档存储。 |
| Property | `OffloadSerialization` | 获取或设置是否在后台线程池执行序列化委托，避免大体积存档的 JSON 序列化阻塞宿主渲染或 UI 线程（默认 `false`）。 |
| Method | `DeleteAsync(CancellationToken cancellationToken)` | 异步删除目标文档。 Returns: 表示删除是否成功及底层 I/O 错误的结果。 |
| Method | `DeleteGuardedAsync(DocumentLoadResult<T> original, CancellationToken cancellationToken)` | 在确认当前存储中的文档指纹与 `original` 完全一致后，再执行删除操作， 避免误删外部进程或并发写入替换后的较新文档。 Returns: 指纹一致且删除成功时返回 `Succeeded = true`；指纹已变化或文件已被外部移除时返回 `Succeeded = false, Conflict = true`；发生 I/O 异常时返回对应 `Error`。 |
| Method | `Dispose()` | Inherited documentation. |
| Method | `LoadAsync(CancellationToken cancellationToken)` | 异步读取并解析文档，返回包含完整状态与文件指纹的结果对象。 Returns: 包含加载状态、业务值（有效时）、SHA-256 指纹与错误详情的结果。 |
| Method | `SaveAsync(T value, string expectedFingerprint, CancellationToken cancellationToken)` | 异步原子保存文档；当提供 `expectedFingerprint` 时，仅在当前存储快照指纹完全一致时才允许覆盖。 Returns: 包含保存状态、新指纹或冲突/失败详情的结果。 |
| Method | `SaveGuardedAsync(T value, DocumentLoadResult<T> original, bool confirmRecovery, CancellationToken cancellationToken)` | 按原始加载结果保护写入。缺失文档只允许新建，损坏与不兼容文档必须显式确认。 指纹检查与写入在同一存储实例、同一键的进程内锁中完成，不提供跨进程事务。 Returns: 保存状态以及可用的新指纹或异常。 |

### `VersionedDocumentStoreLocks` {#type-gframework-game-data-versioneddocumentstorelocks}

为共享同一 `IStorage` 实例与文档键的 `VersionedDocumentStore<T>` 提供进程内按键串行化闸门。

> 使用 `ConditionalWeakTable<T1, T2>` 将按键信号量表绑定到存储实例生命周期， 既能防止同一进程内多个文档存储实例针对同一键并发通过相同指纹检查并互相覆盖，也不会在存储释放后滞留内存。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetGate(IStorage storage, string key)` | 获取指定存储实例与规范化文档键对应的进程内串行化信号量。 Returns: 共享的 `SemaphoreSlim` 实例。 |

## `GFramework.Game.Extensions` {#ns-gframework-game-extensions}

### `DataLocationExtensions` {#type-gframework-game-extensions-datalocationextensions}

提供数据位置相关的扩展方法

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ToStorageKey(IDataLocation location)` | 将数据位置转换为存储键 Returns: 格式化的存储键字符串，如果命名空间为空则返回键值，否则返回"命名空间/键值"格式 |

## `GFramework.Game.Input` {#ns-gframework-game-input}

### `InputBindingDraft` {#type-gframework-game-input-inputbindingdraft}

输入重绑事务草稿：在隔离的沙箱存储上支持多步键位编辑、冲突互换与恢复默认， 仅在显式调用 `InputBindingDraft.Commit()` 时一次性提交至宿主存储；取消时调用 `InputBindingDraft.Rollback()` 即可无副作用丢弃。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputBindingDraft(InputBindingSnapshot defaultSnapshot, InputBindingSnapshot baselineSnapshot, InputRebindOptions options, Action<InputBindingSnapshot> commitAction)` | 使用默认基线、当前快照与可选提交回调创建输入绑定草稿。 |
| Property | `HasPendingChanges` | 获取一个值，指示草稿相对基线快照是否存在未提交修改。 |
| Method | `Commit()` | 将草稿当前状态提交到关联的父存储，并推进基线快照使 `InputBindingDraft.HasPendingChanges` 归零。 Returns: 若存在变更并已提交返回 `true`；无待提交变更时返回 `false`。 |
| Method | `ExportOverrides()` | 导出草稿相对默认基线的差量覆盖表。 Returns: 仅包含与默认基线不同的动作主绑定。 |
| Method | `ExportSnapshot()` | 导出草稿当前的完整绑定快照。 Returns: 当前草稿快照。 |
| Method | `GetBindings(string actionName)` | 获取草稿中指定动作的当前绑定列表。 Returns: 该动作在草稿中的绑定视图。 |
| Method | `ResetAction(string actionName)` | 将草稿中指定动作恢复为默认绑定。 |
| Method | `ResetAll()` | 将草稿中所有动作恢复为默认绑定。 |
| Method | `Rollback()` | 丢弃所有未提交编辑并将草稿还原至基线快照。 |
| Method | `TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 在草稿内尝试为指定动作设置主绑定（遵循作用域、保留键与冲突互换策略）。 Returns: 重绑结果。 |

### `InputBindingStore` {#type-gframework-game-input-inputbindingstore}

提供基于内存快照的默认输入绑定存储实现。

> 该实现聚焦于框架级动作绑定管理语义：默认值恢复、受作用域保护的主绑定替换与冲突互换、 非破坏性局部合并、差量覆盖导出/应用以及变更通知。 它不依赖具体宿主输入事件，适合作为 `Game` 层默认运行时与单元测试基线。 该类型内部使用普通 `Dictionary` / `List` 保存可变状态，不提供额外同步原语。 宿主应在同一输入线程或受控的串行配置阶段访问它；如果存在跨线程读写需求，应由外层协调同步。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputBindingStore(InputBindingSnapshot defaultSnapshot)` | 使用默认快照初始化输入绑定存储。 |
| Constructor | `InputBindingStore(InputBindingSnapshot defaultSnapshot, InputRebindOptions options)` | 使用默认快照与可选的重绑作用域/保留键选项初始化输入绑定存储。 |
| Method | `ApplyDraft(InputBindingDraft draft)` | 将指定草稿的当前绑定快照原子应用到本存储（仅在存在差异时触发一次 `InputBindingStore.BindingsChanged`）。 |
| Method | `ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor>)` | Inherited documentation. |
| Method | `AreBindingListsEqual(IReadOnlyList<InputBindingDescriptor> left, IReadOnlyList<InputBindingDescriptor> right)` | 比较两个绑定列表是否在顺序与字段上完全一致。 Returns: 完全一致时返回 `true`。 |
| Method | `AreSnapshotsEqual(InputBindingSnapshot left, InputBindingSnapshot right)` | 比较两份输入绑定快照是否在动作集合与每个动作的绑定序列上完全一致。 Returns: 完全一致时返回 `true`，否则返回 `false`。 |
| Method | `CreateDraft()` | 基于当前绑定快照与默认基线创建一份隔离的事务草稿，供设置界面在确认保存前自由编辑或一键回滚。 Returns: 可独立修改并在确认后提交回本存储的绑定草稿。 |
| Method | `ExportDefaultSnapshot()` | 导出当前存储记录的默认基线快照。 Returns: 默认绑定快照。 |
| Method | `ExportOverrides()` | Inherited documentation. |
| Method | `ExportSnapshot()` | Inherited documentation. |
| Method | `GetBindings(string)` | Inherited documentation. |
| Method | `ImportSnapshot(InputBindingSnapshot)` | Inherited documentation. |
| Method | `MergeSnapshot(InputBindingSnapshot)` | Inherited documentation. |
| Method | `ResetAction(string)` | Inherited documentation. |
| Method | `ResetAll()` | Inherited documentation. |
| Method | `SetPrimaryBinding(string, InputBindingDescriptor, bool)` | Inherited documentation. |
| Method | `SyncFromExternalSnapshot(InputBindingSnapshot snapshot)` | 使用宿主外部快照同步内部镜像，不触发 `InputBindingStore.BindingsChanged` 事件。 |
| Method | `TrySetPrimaryBinding(string, InputBindingDescriptor, bool)` | Inherited documentation. |
| Event | `BindingsChanged` | Inherited documentation. |

### `InputDeviceTracker` {#type-gframework-game-input-inputdevicetracker}

提供可由宿主侧更新的默认输入设备跟踪器。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputDeviceTracker()` | 初始化输入设备跟踪器。 |
| Property | `CurrentDevice` | Inherited documentation. |
| Method | `Update(InputDeviceContext context)` | 使用新的宿主设备上下文覆盖当前状态。 |

### `UiInputActionMap` {#type-gframework-game-input-uiinputactionmap}

提供动作名称到 UI 语义动作的默认映射实现。

> 默认映射只负责桥接现有 `UiInputAction` 语义，并通过字符串别名兼容 Godot 常见 `ui_*` 动作命名。 更复杂的项目级 action map 可以通过自定义实现覆盖该行为。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `TryMap(string, ref UiInputAction)` | Inherited documentation. |

### `UiInputDispatcher` {#type-gframework-game-input-uiinputdispatcher}

Bridges logical input mappings to the standalone UI service's ordered asynchronous dispatch.

> Creates an explicit input bridge; neither dependency requires an Architecture.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiInputDispatcher(IUiInputActionMap actionMap, IUiService service)` | Bridges logical input mappings to the standalone UI service's ordered asynchronous dispatch. |
| Method | `DispatchAsync(string, CancellationToken)` | Inherited documentation. |

## `GFramework.Game.Internal` {#ns-gframework-game-internal}

### `VersionedMigrationRunner` {#type-gframework-game-internal-versionedmigrationrunner}

提供版本化数据迁移链的共享执行逻辑。

> 该运行器只负责“按版本号推进”的公共约束，包括： 前向注册校验、缺失链路失败、声明目标版本与实际结果版本一致性，以及避免版本回退或死循环。 它不关心具体存储、日志、回写或异常吞吐策略；这些由调用方负责。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ApplyMigrationStep<TData, TMigration>(TMigration migration, TData current, int currentVersion, int targetVersion, ref MigrationExecutionContext<TData, TMigration> context)` | 执行单步迁移并验证声明目标版本、结果版本与运行时上限之间的一致性。 Returns: 迁移后的数据与新版本号。 |
| Method | `EnsureRuntimeVersionIsSupported(int currentVersion, int targetVersion, string subjectName)` | 拒绝比当前运行时更高的数据版本，避免迁移器在未知版本上继续执行。 |
| Method | `GetRequiredMigration<TData, TMigration>(Func<int, TMigration> resolveMigration, int currentVersion, ref MigrationExecutionContext<TData, TMigration> context)` | 解析当前版本必须存在的下一步迁移器，避免在调用循环中重复拼接相同错误。 Returns: 已解析的迁移器。 |
| Method | `MigrateToTargetVersion<TData, TMigration>(TData data, int targetVersion, Func<TData, int> getVersion, Func<int, TMigration> resolveMigration, Func<TMigration, int> getToVersion, Func<TMigration, TData, TData> applyMig...` | 按目标运行时版本执行连续迁移。 Returns: 迁移到目标版本后的数据；如果已经是最新版本，则返回原对象。 |
| Method | `ValidateForwardOnlyRegistration(string subjectName, string migrationKind, int fromVersion, int toVersion, string paramName)` | 校验迁移注册是否表示一次有效的前向升级。 |
| Method | `ValidateMigrationResult<TData, TMigration>(int currentVersion, int targetVersion, int migratedVersion, int declaredTargetVersion, ref MigrationExecutionContext<TData, TMigration> context)` | 校验单步迁移结果与声明目标版本一致，并确保版本严格单调递增且不越过运行时版本。 |

### `VersionedMigrationRunner.MigrationExecutionContext<TData, TMigration>` {#type-gframework-game-internal-versionedmigrationrunner-migrationexecutioncontext-2}

复用一次迁移链执行期间不会变化的上下文，避免多个 helper 重复传递同一组委托和消息元数据。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MigrationExecutionContext(Func<TData, int>, Func<TMigration, int>, Func<TMigration, TData, TData>, string, string)` | 复用一次迁移链执行期间不会变化的上下文，避免多个 helper 重复传递同一组委托和消息元数据。 |

## `GFramework.Game.Modding` {#ns-gframework-game-modding}

### `CodeModAdmission` {#type-gframework-game-modding-codemodadmission}

Opaque proof that a particular content plan's code packages were approved and loaded by a live host.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CodeModAdmission(ContentLoadPlan, GameModHost)` | Creates admission only after all packages passed approval. |
| Method | `Validate(ContentLoadPlan)` | Rejects foreign plans and failed/stopped hosts; admission cannot silently bypass mod initialization. |

### `EmptyModServices` {#type-gframework-game-modding-emptymodservices}

Default provider for hosts that expose no game-specific extension services.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Instance` | Gets the stateless provider. |
| Method | `GetService(Type)` | Inherited documentation. |

### `GameModContext` {#type-gframework-game-modding-gamemodcontext}

Owns one mod's subscriptions and extension scopes, independently of shared host service ownership.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameModContext(ContentPackStamp, GameModHostOptions)` | Creates identity and services without invoking any mod entrypoint. |
| Property | `Dispatcher` | Inherited documentation. |
| Property | `GameId` | Inherited documentation. |
| Property | `Logger` | Inherited documentation. |
| Property | `Package` | Inherited documentation. |
| Property | `Services` | Inherited documentation. |
| Method | `Configure(GameModHostOptions, IReadOnlyList<IGameModExtension>)` | Configures host adapters before the mod receives its context. |
| Method | `DisposeAsync()` | Inherited documentation. |
| Method | `GetService(Type)` | Inherited documentation. |
| Method | `Own(IDisposable)` | Inherited documentation. |
| Method | `OwnAsync(IAsyncDisposable)` | Inherited documentation. |
| Method | `OwnRegistration(IDisposable)` | Inherited documentation. |
| Method | `Track(Func<ValueTask>)` | Serializes registration against shutdown so no accepted resource escapes cleanup. |

### `GameModException` {#type-gframework-game-modding-gamemodexception}

Identifies the exact mod and lifecycle phase that failed without hiding its original exception.

> Creates a package-local lifecycle failure.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameModException(string packId, string phase, Exception innerException)` | Identifies the exact mod and lifecycle phase that failed without hiding its original exception. |
| Property | `PackId` | Gets the responsible package. |
| Property | `Phase` | Gets the failed lifecycle phase. |

### `GameModHost` {#type-gframework-game-modding-gamemodhost}

Prepares trusted DLLs once, then starts and stops game-owned extension contracts on the host thread.

> Prepare before native resource loading; start after the catalog and native resources validate. Stop gameplay before stopping this host. Host service providers and dispatcher remain caller-owned. A changed selection or failed startup requires a new process, not an attempted hot reload.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameModHost(ContentLoadPlan, GameModHostOptions, IReadOnlyList<IGameModExtension>)` | Creates a private session that cannot be used until preparation completes. |
| Property | `Admission` | Gets the proof required by ContentCatalogLoader when a plan contains code. |
| Property | `IsStarted` | Gets whether all selected mods reached startup. |
| Property | `IsUsable` | Gets whether admission still belongs to a usable preparing or running session. |
| Property | `Packages` | Gets approved code packages in dependency-resolved order. |
| Method | `ApprovePackageAsync(ContentPack, GameModHostOptions, HashSet<string>, CancellationToken)` | Checks capabilities, trust and actual bytes before any selected mod assembly is loaded. |
| Method | `BuildSharedAssemblies(IReadOnlyList<Assembly>, IReadOnlyList<IGameModExtension>)` | Fixes shared contract identity, refusing conflicting copies before user code can execute. |
| Method | `CleanupOnDispatcherAsync()` | Joins cleanup on the native host thread without abandoning callbacks after cancellation. |
| Method | `DisposeAsync()` | Inherited documentation. |
| Method | `Failure(string, ContentPack, string, Exception)` | Builds structured package-local admission diagnostics. |
| Method | `PrepareAsync(ContentLoadPlan plan, GameModHostOptions options, CancellationToken cancellationToken)` | Approves the whole selection before loading any DLL; no mod lifecycle callbacks run here. Returns: A prepared host; call StartAsync only after native resources are prepared. |
| Method | `StartAsync(CancellationToken cancellationToken)` | Initializes and starts selected mods in effective order; partial failure cleans every entered scope. |
| Method | `StopAsync(CancellationToken cancellationToken)` | Stops each entered mod and scope in reverse order, continuing after cleanup failures. |

### `GameModHost.HostState` {#type-gframework-game-modding-gamemodhost-hoststate}

Encodes the single-start process-lifetime state machine.

### `GameModHost.LoadedMod` {#type-gframework-game-modding-gamemodhost-loadedmod}

Records the process-lifetime entry constructor and at most one entered lifecycle scope.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LoadedMod(ContentPack, ConstructorInfo)` | Captures immutable public package identity and the validated entry constructor. |
| Property | `Context` | Gets or sets the scope as soon as initialization enters, including partial failure. |
| Property | `EntryConstructor` | Gets the validated parameterless constructor for the mod entry type. |
| Property | `Instance` | Gets or sets the instance after constructor admission. |
| Property | `Stamp` | Gets the approved package identity. |

### `GameModHostOptions` {#type-gframework-game-modding-gamemodhostoptions}

Startup-owned mod configuration; configure once before preparing a session.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CodeApiVersion` | Gets the running game's explicitly published code API version. |
| Property | `CreateServices` | Gets an optional per-mod provider, resolved before shared services; its ownership stays with the game. |
| Property | `Dispatcher` | Gets the native host dispatcher; standalone .NET hosts can use InlineGameDispatcher. |
| Property | `Extensions` | Gets optional adapters, such as HarmonyModExtension. |
| Property | `GameId` | Gets the host game identity. |
| Property | `LoggerFactory` | Gets a caller-owned logger factory. |
| Property | `Services` | Gets shared, caller-owned game services. The mod host never disposes this provider. |
| Property | `SharedAssemblies` | Gets host-owned API assemblies shared with all mods; private dependencies remain isolated. |
| Property | `TrustPolicy` | Gets the exact-stamp approval policy. A missing policy denies all code. |

### `GameModLoadContext` {#type-gframework-game-modding-gamemodloadcontext}

Isolates private managed dependencies while preserving explicitly shared host contract identity.

> The context is intentionally non-collectible: trusted code and patching are process-lifetime. Resolver paths remain package-scoped; this boundary is dependency hygiene, not a security sandbox.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameModLoadContext(ContentPack, string, IReadOnlyDictionary<string, Assembly>, IReadOnlySet<string>)` | Captures a validated entry path and a fixed host assembly map. |
| Method | `Load(AssemblyName)` | Inherited documentation. |
| Method | `LoadUnmanagedDll(string)` | Inherited documentation. |

### `GameModPlatformAssemblies` {#type-gframework-game-modding-gamemodplatformassemblies}

Identifies genuine .NET runtime assemblies from runtime-pack metadata, never from application co-location.

> Self-contained hosts put framework and application DLLs together. TPA membership and physical directory therefore cannot identify BCL ownership. Only managed assets declared by the actual NETCore runtime pack qualify.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Discover()` | Reads the owning runtime metadata for both framework-dependent and self-contained desktop hosts. |
| Method | `Read(IEnumerable<string> platformPaths, IEnumerable<string> dependencyFiles)` | Intersects actual runtime-pack assets with TPA names; package and project assets never become platform. Returns: A complete runtime-name set suitable only for fallback after private package resolution. |
| Method | `ReadRuntimeAssets(JsonElement, HashSet<string>)` | Visits every RID target because a neutral target may contain no runtime assets. |

## `GFramework.Game.Routing` {#ns-gframework-game-routing}

### `RouterCallbackDispatcher` {#type-gframework-game-routing-routercallbackdispatcher}

Marshals framework-owned callbacks without assuming a particular engine or creating a global dispatcher.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `InvokeAsync(SynchronizationContext context, Func<Task> operation)` | Dispatches the whole asynchronous callback onto the original host context. Returns: The callback completion, including cancellation or failure. |

## `GFramework.Game.Runtime` {#ns-gframework-game-runtime}

### `GameRuntimeModule` {#type-gframework-game-runtime-gameruntimemodule}

Configuration-only adapter for ordinary game services and their ordered business shutdown.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameRuntimeModule(IGameDispatcher dispatcher, Action<IServiceCollection> configure)` | Configuration-only adapter for ordinary game services and their ordered business shutdown. |
| Method | `ConfigureServices(IServiceCollection)` | Inherited documentation. |

### `GameRuntimeModule.GameRuntimeLifetime` {#type-gframework-game-runtime-gameruntimemodule-gameruntimelifetime}

Joins scene transitions, UI and scene shutdown before the host is detached; resources remain owned by DI.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameRuntimeLifetime(IGameDispatcher, ISceneTransitionCoordinator, IUiService, ISceneRouter, IPauseStackManager)` | Joins scene transitions, UI and scene shutdown before the host is detached; resources remain owned by DI. |
| Method | `AttemptAsync(Func<Task>, List<Exception>)` | Attempts every business stop and retains all errors for the owner. |
| Method | `DestroyAsync()` | Inherited documentation. |

### `GameServiceCollectionExtensions` {#type-gframework-game-runtime-gameservicecollectionextensions}

Composes game services through standard DI without requiring framework component roles.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddGamePause(IServiceCollection services)` | Registers one provider-owned pause manager, respecting an explicitly registered implementation. Returns: The same collection. |
| Method | `AddGameScenes(IServiceCollection services, ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher)` | Registers one scene navigator whose host and factory remain caller-owned. Returns: The same collection. |
| Method | `AddGameUi(IServiceCollection services, Action<UiRegistry, IServiceProvider> configureRoutes, IUiHost host, IGameDispatcher dispatcher)` | Registers one UI service with a deferred route configuration callback that receives the built `IServiceProvider`. Returns: The same collection. |
| Method | `AddGameUi(IServiceCollection services, UiRegistry routes, IUiHost host, IGameDispatcher dispatcher)` | Registers one UI service; its native host and dispatcher remain owned by the caller. Returns: The same collection. |
| Method | `AddSceneTransitionCoordinator(IServiceCollection services, ISceneTransitionCurtain curtain, bool defaultSkipAnimation, IGameDispatcher dispatcher)` | Registers one cross-layer scene transition coordinator, respecting an explicitly registered implementation. Returns: The same collection. |

### `InlineGameDispatcher` {#type-gframework-game-runtime-inlinegamedispatcher}

Executes operations directly for hosts without thread-affine engine objects.

> Do not use this dispatcher to access an engine scene tree from arbitrary threads.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `InvokeAsync(Func<Task>, CancellationToken)` | Inherited documentation. |

### `SynchronizationContextGameDispatcher` {#type-gframework-game-runtime-synchronizationcontextgamedispatcher}

Dispatches game operations to an explicitly supplied host synchronization context.

> Create this dispatcher on the host thread. Pending callbacks are cancellable; started callbacks always complete before ownership can be released.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SynchronizationContextGameDispatcher(SynchronizationContext context)` | Dispatches game operations to an explicitly supplied host synchronization context. |
| Method | `InvokeAsync(Func<Task>, CancellationToken)` | Inherited documentation. |

### `SynchronizationContextGameDispatcher.PendingOperation` {#type-gframework-game-runtime-synchronizationcontextgamedispatcher-pendingoperation}

Arbitrates cancellation and start without completing ahead of an active callback.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PendingOperation(Func<Task>, ExecutionContext, CancellationToken)` | Creates a pending callback and registers cancellation before posting. |
| Property | `Completion` | Gets the observed operation task. |
| Method | `CompleteAsync()` | Disposes the cancellation registration only after the operation has settled. |
| Method | `Execute()` | Observes asynchronous callbacks at the synchronization-context boundary. |
| Method | `Fail(Exception)` | Reports posting failures without interfering with an already running callback. |
| Method | `Start()` | Enters the caller's execution context so queue reentrancy markers propagate. |

## `GFramework.Game.Scene` {#ns-gframework-game-scene}

### `SceneOperationQueue` {#type-gframework-game-scene-sceneoperationqueue}

Serializes scene callbacks on an explicit host and shares one ordered shutdown task.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneOperationQueue(IGameDispatcher)` | Serializes scene callbacks on an explicit host and shares one ordered shutdown task. |
| Method | `EnsureAdmission()` | Checks synchronous admission without taking ownership of an operation. |
| Method | `RejectReentrancy()` | Prevents a lifecycle hook from waiting behind its own operation. |
| Method | `RunAsync(Func<Task> operation, CancellationToken cancellationToken)` | Accepts a navigation operation while the host is available. Returns: The complete operation task. |
| Method | `RunCoreAsync(Func<Task>, CancellationToken, bool)` | Keeps host and operation ownership until callbacks have actually finished. |
| Method | `StopAsync(Func<Task> cleanup)` | Rejects queued navigation from a callback and closes admission immediately. Returns: The same task on every stop request. |

### `SceneRouter` {#type-gframework-game-scene-scenerouter}

Default constructor-injected scene navigator. Register optional guards and transitions at composition time, navigate after the host is ready, and await disposal before releasing the root or dispatcher.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneRouter(ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher)` | Creates the navigator with optional transition extensions. |
| Constructor | `SceneRouter(ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher, ILogger<SceneRouter> logger)` | Creates the navigator with standard DI-compatible transition diagnostics. |

### `SceneRouterBase` {#type-gframework-game-scene-scenerouterbase}

Owns a scene stack with explicit factory, root and dispatcher dependencies. Preparation preserves old scenes; destructive cleanup completes even after caller cancellation. Use SceneRouter directly unless a project needs to register custom handlers in a derived type.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneRouterBase(ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher)` | Creates an idle router; construction does not attach or load scenes. |
| Constructor | `SceneRouterBase(ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher, ILogger logger)` | Creates a navigator whose transition diagnostics use the host-configured logger. |
| Property | `Count` | Gets the number of retained scenes. |
| Property | `Current` | Gets the current scene or null when empty. |
| Property | `CurrentKey` | Gets the current scene identifier. |
| Property | `IsTransitioning` | Gets whether a transition is currently executing. |
| Property | `Stack` | Gets a bottom-to-top snapshot. |
| Method | `AddGuard(IRouteGuard<ISceneBehavior> guard)` | Adds a guard before navigation starts. Lower priority numbers run first. |
| Method | `AttemptAsync(Func<ValueTask>, List<Exception>)` | Collects a callback error without skipping later cleanup. |
| Method | `CanEnterAsync(string, ISceneEnterParam, CancellationToken)` | Checks policies before preparing any target. |
| Method | `CanLeaveAsync(IEnumerable<ISceneBehavior>, CancellationToken)` | Checks leave policies without changing stack ownership. |
| Method | `CleanupSceneAsync(ISceneBehavior, bool, List<Exception>)` | Attempts exit, unload and removal independently using non-cancelable cleanup. |
| Method | `ClearAsync(CancellationToken)` | Inherited documentation. |
| Method | `ClearCoreAsync(CancellationToken)` | Checks every leave guard before draining any scene. |
| Method | `ClearWithoutGuardsAsync()` | Drains all scenes without resuming scenes which are about to be removed. |
| Method | `CompleteAsync(Task, Func<SceneOperationResult>)` | Returns the outcome after the host operation has actually completed. |
| Method | `CompleteStopAsync()` | Completes the one admitted shutdown before suppressing finalization; failed or reentrant aliases do not suppress it. |
| Method | `Contains(string)` | Inherited documentation. |
| Method | `DisposeAsync()` | Inherited documentation. |
| Method | `EnterSceneAsync(ISceneBehavior, CancellationToken)` | Compensates a failed pause or enter and restores the previous active scene. |
| Method | `PopAsync(CancellationToken)` | Inherited documentation. |
| Method | `PopCoreAsync(CancellationToken)` | Commits a pop only after admission; cleanup and resume then run to completion. |
| Method | `PrepareSceneAsync(string, ISceneEnterParam, CancellationToken)` | Loads a target while retaining the previous stack, reclaiming partial targets on failure. |
| Method | `PushAsync(string, ISceneEnterParam, CancellationToken)` | Inherited documentation. |
| Method | `PushCoreAsync(string, ISceneEnterParam, CancellationToken)` | Retains the old scene until the prepared target enters successfully. |
| Method | `RegisterAroundHandler(ISceneAroundTransitionHandler handler, SceneTransitionHandlerOptions options)` | Registers middleware around navigation. |
| Method | `RegisterHandler(ISceneTransitionHandler handler, SceneTransitionHandlerOptions options)` | Registers a transition notification/effect before navigation starts. |
| Method | `RemoveGuard(IRouteGuard<ISceneBehavior> guard)` | Removes a registered guard. |
| Method | `ReplaceAsync(string, ISceneEnterParam, CancellationToken)` | Inherited documentation. |
| Method | `ReplaceCoreAsync(string, ISceneEnterParam, CancellationToken)` | Prepares the target before destructive commit of replacement. |
| Method | `StopAsync()` | Inherited documentation. |
| Method | `ThrowCleanupErrors(List<Exception>)` | Reports all errors after ownership has been released. |
| Method | `TransitionAsync(string, SceneTransitionType, ISceneEnterParam, Func<Task<SceneOperationResult>>, CancellationToken)` | Serializes transition policy and publishes after-change only for committed changes. |
| Method | `UnregisterAroundHandler(ISceneAroundTransitionHandler handler)` | Removes navigation middleware. |
| Method | `UnregisterHandler(ISceneTransitionHandler handler)` | Removes a transition stage handler. |

### `SceneTransitionCoordinator` {#type-gframework-game-scene-scenetransitioncoordinator}

`ISceneTransitionCoordinator` 的默认实现，串行化跨 UI 与场景路由的原子切换过程。

> 所有转场调用通过内部锁保护的异步任务链严格串行化，防止并发切场交错； 同时通过 `AsyncLocal<T>` 检测同链路重入调用并立即抛出 `InvalidOperationException`，避免自锁死锁。 所有等待均保留调用方同步上下文（`ConfigureAwait(true)`）；若显式注入 `IGameDispatcher`， 则闭幕、核心切换动作与开幕均经由该宿主调度器派发到拥有线程，确保 Godot 节点与转场动画不会脱离引擎主线程。 一旦帷幕闭幕成功，无论切换动作是否抛出异常，协调器均保证调用 `ISceneTransitionCurtain.OpenAsync(CancellationToken)`，避免画面永久黑屏锁死。 `SceneTransitionCoordinator.StopAsync()` 与 `SceneTransitionCoordinator.DisposeAsync()` 立即关闭新转场准入并等待在途转场收尾， 且调用方保留外部 `ISceneTransitionCurtain` 的所有权。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneTransitionCoordinator(ISceneTransitionCurtain curtain, bool defaultSkipAnimation, ILogger logger, IGameDispatcher dispatcher)` | `ISceneTransitionCoordinator` 的默认实现，串行化跨 UI 与场景路由的原子切换过程。 |
| Property | `IsTransitioning` | Inherited documentation. |
| Method | `DisposeAsync()` | Inherited documentation. |
| Method | `RunAsync(Func<CancellationToken, Task>, bool, CancellationToken)` | Inherited documentation. |
| Method | `RunAsync<T>(Func<CancellationToken, Task<TMethod>>, bool, CancellationToken)` | Inherited documentation. |
| Method | `StopAsync()` | Inherited documentation. |

### `SceneTransitionPipeline` {#type-gframework-game-scene-scenetransitionpipeline}

场景过渡处理器管道，负责管理和执行场景切换扩展点。 提供了处理器的注册、注销和按优先级顺序执行的功能。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneTransitionPipeline(ILogger)` | 场景过渡处理器管道，负责管理和执行场景切换扩展点。 提供了处理器的注册、注销和按优先级顺序执行的功能。 |
| Method | `ExecuteAroundAsync(SceneTransitionEvent event, Func<Task> coreAction, CancellationToken cancellationToken)` | 执行 Around 中间件处理器，包裹核心操作。 Returns: 异步任务。 |
| Method | `ExecuteAsync(SceneTransitionEvent event, SceneTransitionPhases phases, CancellationToken cancellationToken)` | 执行指定阶段的所有处理器。 Returns: 异步任务。 |
| Method | `LogHandlerStarting(ISceneTransitionHandler handler)` | Defers diagnostic argument evaluation until the configured factory enables stage-start logging. |
| Method | `LogHandlerTimeout(ISceneTransitionHandler handler, int timeoutMs)` | Reports an independently timed-out handler without changing timeout or continuation policy. |
| Method | `RegisterAroundHandler(ISceneAroundTransitionHandler handler, SceneTransitionHandlerOptions options)` | 注册 Around 中间件处理器。 |
| Method | `RegisterHandler(ISceneTransitionHandler handler, SceneTransitionHandlerOptions options)` | 注册场景过渡处理器。 |
| Method | `UnregisterAroundHandler(ISceneAroundTransitionHandler handler)` | 注销 Around 中间件处理器。 |
| Method | `UnregisterHandler(ISceneTransitionHandler handler)` | 注销场景过渡处理器。 |

## `GFramework.Game.Scene.Handler` {#ns-gframework-game-scene-handler}

### `LoggingTransitionHandler` {#type-gframework-game-scene-handler-loggingtransitionhandler}

日志场景切换处理器，用于记录场景切换的详细信息。

> 创建日志切换处理器；未注入日志时使用空输出。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LoggingTransitionHandler(ILogger logger)` | 日志场景切换处理器，用于记录场景切换的详细信息。 |
| Property | `Phases` | 获取处理器处理的场景切换阶段，处理所有阶段。 |
| Property | `Priority` | 获取处理器优先级，数值越大优先级越低（最后执行）。 |
| Method | `HandleAsync(SceneTransitionEvent event, CancellationToken cancellationToken)` | 处理场景切换事件的异步方法。 Returns: 表示异步操作的任务。 |

### `SceneTransitionHandlerBase` {#type-gframework-game-scene-handler-scenetransitionhandlerbase}

场景过渡处理器抽象基类，提供了 ISceneTransitionHandler 接口的默认实现。 派生类只需重写必要的方法即可快速实现自定义处理器。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Phases` | 获取处理器适用的场景过渡阶段。 默认为所有阶段（BeforeChange 和 AfterChange）。 |
| Property | `Priority` | 获取处理器的执行优先级。 派生类必须实现此属性以指定优先级。 |
| Method | `HandleAsync(SceneTransitionEvent event, CancellationToken cancellationToken)` | 异步处理场景过渡事件。 派生类必须实现此方法以定义具体的处理逻辑。 Returns: 表示处理操作完成的异步任务。 |
| Method | `ShouldHandle(SceneTransitionEvent event, SceneTransitionPhases phases)` | 判断处理器是否应该处理当前场景过渡事件。 默认实现总是返回 true，派生类可以重写此方法以添加自定义过滤逻辑。 Returns: 默认返回 true，表示总是处理。 |

## `GFramework.Game.Serializer` {#ns-gframework-game-serializer}

### `JsonSerializer` {#type-gframework-game-serializer-jsonserializer}

基于 `Text.Json` 的运行时 JSON 序列化器，无需任何第三方 JSON 依赖。

> 该类型会直接持有并复用外部提供的 `JsonSerializerOptions` 实例及其转换器集合，而不会在构造时复制配置。 请在组合根或启动阶段完成全部配置，并在注册给其他组件后将这些配置视为只读； 首次执行序列化或反序列化后，`Text.Json` 会冻结该选项实例以保证并发读安全。 在 NativeAOT 或 IL 裁剪场景中，请向构造函数传入已配置源生成 `JsonSerializerContext` 的 `JsonSerializerOptions`，序列化器将优先通过 `JsonTypeInfo` 执行零反射路径。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `JsonSerializer(JsonSerializerOptions options)` | 基于 `Text.Json` 的运行时 JSON 序列化器，无需任何第三方 JSON 依赖。 |
| Property | `Converters` | 获取当前序列化器使用的自定义转换器集合。 |
| Property | `Options` | 获取当前序列化器使用的 `JsonSerializerOptions` 配置实例。 |
| Method | `Deserialize(string, Type)` | Inherited documentation. |
| Method | `Deserialize<T>(string)` | Inherited documentation. |
| Method | `Serialize(object, Type)` | Inherited documentation. |
| Method | `Serialize<T>(TMethod)` | Inherited documentation. |

## `GFramework.Game.Setting` {#ns-gframework-game-setting}

### `SettingsDraftController<TDraft>` {#type-gframework-game-setting-settingsdraftcontroller-1}

通用的事务型设置弹窗草稿控制器： 管理打开弹窗时的基准快照（`SettingsDraftController<T>.Original`）与编辑态草稿（`SettingsDraftController<T>.Current`）， 提供实时预览（如音量滑条）、脏状态判定（`SettingsDraftController<T>.IsDirty`）、原子提交与取消回滚。

> 约定在 UI 主线程串行调用；若 `TDraft` 为可变引用类型，请在构造时传入 `cloner` 与 `comparer`，避免编辑态修改直接污染 `SettingsDraftController<T>.Original` 基准快照。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsDraftController(IEqualityComparer<TDraft> comparer, Func<TDraft, TDraft> cloner)` | 通用的事务型设置弹窗草稿控制器： 管理打开弹窗时的基准快照（`SettingsDraftController<T>.Original`）与编辑态草稿（`SettingsDraftController<T>.Current`）， 提供实时预览（如音量滑条）、脏状态判定（`SettingsDraftController<T>.IsDirty`）、原子提交与取消回滚。 |
| Property | `Current` | 获取当前编辑态草稿快照；未开启会话时抛出 `InvalidOperationException`。 |
| Property | `HasActiveDraft` | 获取当前是否处于激活的编辑会话中。 |
| Property | `HasLivePreview` | 获取当前编辑会话期间是否执行过实时预览（取消时需要回滚至基准快照）。 |
| Property | `IsDirty` | 获取当前草稿是否与基准快照存在未保存差异。 |
| Property | `Original` | 获取打开编辑会话时的基准快照；未开启会话时抛出 `InvalidOperationException`。 |
| Method | `BeginEdit(TDraft committedSnapshot)` | 基于给定已提交快照开启或重置一次设置编辑会话。 |
| Method | `CancelAsync(Func<TDraft, CancellationToken, Task> revertPreviewAsync, CancellationToken cancellationToken)` | 放弃当前编辑草稿；若期间触发过实时预览且提供了回滚委托，则先将运行态恢复至 `SettingsDraftController<T>.Original`。 Returns: 表示异步回滚完成的任务。 |
| Method | `CommitAsync(Func<TDraft, CancellationToken, Task> commitAsync, CancellationToken cancellationToken)` | 将当前草稿提交持久化；提交成功后以最新草稿推进基准快照并清除预览与脏标记。 Returns: 若存在差异或实时预览并完成提交返回 `true`；无变更时跳过提交并返回 `false`。 |
| Method | `PreviewAsync(Func<TDraft, TDraft> mutator, Func<TDraft, CancellationToken, Task> applyPreviewAsync, CancellationToken cancellationToken)` | 更新当前草稿并同步触发实时预览回调（如音量实时试听），标记取消时需要回滚。 Returns: 表示异步预览完成的任务。 |
| Method | `Update(Func<TDraft, TDraft> mutator)` | 以纯变换委托更新当前草稿快照。 Returns: 更新后的当前草稿。 |

### `SettingsModel<T>` {#type-gframework-game-setting-settingsmodel-1}

设置模型： - 管理 Settings Data 的生命周期（Load / Save / Reset / Migration） - 编排 Settings Applicator 的 Apply 行为

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsModel(IDataLocationProvider, T, ILogger, Action<object>, IGameDispatcher)` | 设置模型： - 管理 Settings Data 的生命周期（Load / Save / Reset / Migration） - 编排 Settings Applicator 的 Apply 行为 |
| Property | `IsInitialized` | 获取一个布尔值，指示当前对象是否已初始化。 Returns: 如果对象已初始化则返回 true，否则返回 false。 |
| Method | `AllApplicators()` | 获取所有设置应用器的集合。 Returns: 返回一个包含所有设置应用器的可枚举集合。 |
| Method | `AllData()` | 获取所有设置数据实例的集合 Returns: 包含所有ISettingsData实例的可枚举集合 |
| Method | `ApplyAllAsync(CancellationToken cancellationToken)` | 应用所有设置 |
| Method | `ApplySettingsMigration(ISettingsMigration migration, ISettingsData currentData)` | 执行单步设置迁移，并验证迁移结果仍然属于已注册的设置类型。 Returns: 迁移后的设置数据。 |
| Method | `CaptureSaveItems()` | 在宿主线程上为当前全部设置项生成脱离实时对象的快照元组数组。 Returns: 包含位置与独立快照副本的数据项数组。 |
| Method | `EnsureCoalescedSaveCycleLocked()` | 在已持有 `SettingsModel<T>._saveCoalesceLock` 的前提下确保存在唯一的活动合并保存循环。 Returns: 当前活动保存周期的共享完成任务。 |
| Method | `FlushAsync(CancellationToken)` | Inherited documentation. |
| Method | `GetApplicator<T>()` | 获取指定类型的设置应用器 Returns: 设置应用器实例，如果不存在则返回null |
| Method | `GetData<T>()` | 获取指定类型的设置数据实例（唯一实例） Returns: 指定类型的设置数据实例 |
| Method | `InitializeAsync(CancellationToken cancellationToken)` | 初始化设置模型： - 加载所有已存在的 Settings Data - 执行必要的迁移 |
| Method | `MigrateIfNeeded(ISettingsData data, ISettingsData latestData)` | 将已加载的设置数据迁移到当前运行时实例声明的目标版本。 Returns: 迁移后的设置数据；如果无需迁移则返回原对象。 |
| Method | `RegisterApplicator<T>(T applicator)` | 注册设置应用器，并为其持有的设置数据类型准备脱离快照克隆委托。 Returns: 返回当前 `ISettingsModel` 实例，支持链式调用。 |
| Method | `RegisterMigration(ISettingsMigration migration)` | 注册一个设置迁移对象，并将其与指定的设置类型和版本关联。 Returns: 返回当前 ISettingsModel 实例，支持链式调用。 |
| Method | `RequestSaveAsync(CancellationToken)` | Inherited documentation. |
| Method | `Reset<T>()` | 重置指定类型的可重置对象 |
| Method | `ResetAll()` | 重置所有设置 |
| Method | `RunCoalescedSaveLoopAsync(TaskCompletionSource completion)` | 串行消费合并保存修订队列，直至所有新提交的修改均成功持久化，或在写入失败时保留脏修订供后续重试。 |
| Method | `SaveAllAsync(CancellationToken cancellationToken)` | 将所有 Settings Data 持久化。 |

### `SettingsSnapshotCloner` {#type-gframework-game-setting-settingssnapshotcloner}

基于框架显式克隆与加载契约为设置数据构造脱离实时对象的快照克隆委托。

> 优先使用 `ICloneable.Clone()`（并校验返回结果非空、类型匹配且与实时实例引用隔离）； 泛型入口 `SettingsSnapshotCloner.Create<T>()` 直接执行 `new T()` + `ILoadableFrom<T>.LoadFrom(T)`，全程零反射且完全兼容 NativeAOT； 运行时类型入口 `SettingsSnapshotCloner.Create(Type)` 不使用 `Expression.Compile()`，在未实现 `ICloneable` 时 通过公开无参构造函数或值类型默认实例创建副本，并调用 `ILoadableFrom<T>.LoadFrom(T)`； 若两者均不可用，则在捕获快照时抛出 `NotSupportedException`。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Create(Type dataType)` | 为运行时设置数据类型创建快照克隆委托。 Returns: 返回与实时对象隔离的快照克隆委托；当类型既未实现 `ICloneable` 也无公开无参构造函数（且非值类型）时，调用将抛出 `NotSupportedException`。 |
| Method | `Create<T>()` | 为泛型无参构造设置数据类型创建快照克隆委托，优先遵循 `ICloneable` 契约。 Returns: 返回与实时对象隔离的快照克隆委托。 |

### `SettingsSystem` {#type-gframework-game-setting-settingssystem}

Applies and persists settings through an explicitly supplied model. Notifications are optional constructor dependencies; no architecture or global context is consulted.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsSystem(ISettingsModel model, Action<object> publishEvent, IGameDispatcher dispatcher, ILogger observerLogger)` | Creates the coordinator without starting I/O or applying settings. |
| Method | `ApplyAllAsync(CancellationToken)` | Inherited documentation. |
| Method | `ApplyAsync<T>(CancellationToken)` | Inherited documentation. |
| Method | `FlushAsync(CancellationToken)` | Inherited documentation. |
| Method | `RequestSaveAsync(CancellationToken)` | Inherited documentation. |
| Method | `ResetAllAsync(CancellationToken)` | Inherited documentation. |
| Method | `ResetAsync<T>(CancellationToken)` | Inherited documentation. |
| Method | `SaveAllAsync(CancellationToken)` | Inherited documentation. |
| Method | `TryApplyAsync(ISettingsSection section, CancellationToken cancellationToken)` | Publishes application results while allowing independent applicators to continue after failure. |

## `GFramework.Game.Setting.Events` {#ns-gframework-game-setting-events}

### `SettingsAppliedAllEvent` {#type-gframework-game-setting-events-settingsappliedallevent}

表示所有设置已应用的事件。 此事件通常用于通知系统或组件，所有的设置配置已经完成并生效。

### `SettingsAppliedEvent<T>` {#type-gframework-game-setting-events-settingsappliedevent-1}

表示设置应用完成事件

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsAppliedEvent(T, bool, Exception)` | 表示设置应用完成事件 |
| Property | `ChangedAt` | 获取设置变更的时间戳（UTC时间） |
| Property | `Error` | 获取设置应用过程中发生的错误异常（如果有的话） |
| Property | `Settings` | 获取应用的设置节实例 |
| Property | `SettingsType` | 获取设置类型的Type信息 |
| Property | `Success` | 获取设置应用是否成功的状态 |
| Property | `TypedSettings` | 获取类型化的设置节实例 |

### `SettingsApplyingEvent<T>` {#type-gframework-game-setting-events-settingsapplyingevent-1}

表示设置应用事件的泛型类

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsApplyingEvent(T)` | 表示设置应用事件的泛型类 |
| Property | `ChangedAt` | 获取设置变更的时间戳 |
| Property | `Settings` | 获取设置节基接口实例 |
| Property | `SettingsType` | 获取设置类型的Type信息 |
| Property | `TypedSettings` | 获取类型化的设置对象 |

### `SettingsInitializedEvent` {#type-gframework-game-setting-events-settingsinitializedevent}

表示设置已初始化的事件。 此事件用于通知系统或组件，所有设置已完成初始化。

### `SettingsResetAllEvent` {#type-gframework-game-setting-events-settingsresetallevent}

表示所有设置重置完成事件

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsResetAllEvent(IEnumerable<ISettingsSection> newSettings)` | 表示所有设置重置完成事件 |
| Property | `ChangedAt` | 获取重置时间 |
| Property | `NewSettings` | 获取重置后的所有设置 |
| Property | `Settings` | 获取设置实例，批量事件中返回 null |
| Property | `SettingsType` | 获取设置类型，固定返回 ISettingsSection |

### `SettingsResetEvent<T>` {#type-gframework-game-setting-events-settingsresetevent-1}

表示设置重置事件

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsResetEvent(T)` | 表示设置重置事件 |
| Property | `ChangedAt` | 获取重置时间 |
| Property | `NewSettings` | 获取重置后的新设置 |
| Property | `Settings` | 获取设置实例 |
| Property | `SettingsType` | 获取设置类型 |
| Property | `TypedSettings` | 获取类型化的设置实例（返回新设置） |

### `SettingsSavedAllEvent` {#type-gframework-game-setting-events-settingssavedallevent}

表示所有设置已保存的事件。 此事件用于通知系统或组件，所有设置数据已成功保存。

## `GFramework.Game.Storage` {#ns-gframework-game-storage}

### `AtomicFileWriter` {#type-gframework-game-storage-atomicfilewriter}

Writes a complete text file beside its destination before replacing that destination. Storage implementations retain responsibility for serialization and per-path locking.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `TryCreateExclusiveAsync(string path, byte[] bytes, int bufferSize, CancellationToken cancellationToken)` | 先将完整字节写入同目录临时文件并落盘，再以非覆写排他重命名发布至目标路径；目标已存在时返回 `false` 且不修改原文件。 Returns: 首次创建并完整发布成功返回 `true`；目标文件已存在返回 `false`。 |
| Method | `WriteAllTextAsync(string path, string content, int bufferSize)` | Writes UTF-8 content to a unique sibling temporary file and replaces the destination only after closing it. Returns: A task that completes after replacement or reports the original write failure. |
| Method | `WriteAsync(string path, Func<Stream, Task> writeAsync, int bufferSize)` | Runs a complete write against a temporary stream and commits it only when the writer succeeds. Returns: A task that preserves the original destination if writing or replacement fails. |

### `BackupScopedStorage` {#type-gframework-game-storage-backupscopedstorage}

支持无损快照备份能力（`IStorageBackup`）的作用域存储包装器。

> 本类型在构造期强制要求底层存储支持 `IStorageBackup`，避免运行期抛出 `NotSupportedException`。当底层存储同时支持 `IExclusiveSnapshotStorage` 时， 请通过 `ScopedStorage.Create(IStorage, string)` 或 `ExclusiveBackupScopedStorage` 创建完整能力包装器。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `BackupScopedStorage(IStorage inner, IStorageBackup backup, string prefix)` | 支持无损快照备份能力（`IStorageBackup`）的作用域存储包装器。 |
| Constructor | `BackupScopedStorage(IStorage inner, string prefix)` | 使用同时实现 `IStorage` 与 `IStorageBackup` 的底层存储初始化作用域存储包装器。 |
| Property | `BackupInner` | 获取底层无损快照备份实现。 |
| Method | `DeserializeSnapshot<T>(StorageSnapshot)` | Inherited documentation. |
| Method | `ReadSnapshotAsync(string, CancellationToken)` | Inherited documentation. |
| Method | `RequireBackup(IStorage inner)` | 校验底层存储实现 `IStorageBackup` 并在不满足时于构造期快速失败。 Returns: 强类型的 `IStorageBackup` 实例。 |
| Method | `Scope(string)` | Inherited documentation. |
| Method | `WriteSnapshotAsync(string, StorageSnapshot, CancellationToken)` | Inherited documentation. |

### `ExclusiveBackupScopedStorage` {#type-gframework-game-storage-exclusivebackupscopedstorage}

同时支持无损快照备份（`IStorageBackup`）与原子排他创建快照（`IExclusiveSnapshotStorage`） 的作用域存储包装器。

> 使用显式提供的底层存储、快照备份实现与原子排他创建实现初始化作用域存储包装器。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ExclusiveBackupScopedStorage(IStorage inner, IStorageBackup backup, IExclusiveSnapshotStorage exclusive, string prefix)` | 同时支持无损快照备份（`IStorageBackup`）与原子排他创建快照（`IExclusiveSnapshotStorage`） 的作用域存储包装器。 |
| Constructor | `ExclusiveBackupScopedStorage(IStorage inner, string prefix)` | 使用同时实现 `IStorage`、`IStorageBackup` 与 `IExclusiveSnapshotStorage` 的底层存储初始化作用域存储包装器。 |
| Method | `Scope(string)` | Inherited documentation. |
| Method | `TryCreateSnapshotAsync(string, StorageSnapshot, CancellationToken)` | Inherited documentation. |

### `FileStorage` {#type-gframework-game-storage-filestorage}

基于文件系统的存储实现，实现了IFileStorage接口，支持按key细粒度锁保证线程安全 使用异步安全的锁机制、原子写入和自动清理

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FileStorage(string rootPath, ISerializer serializer, string extension, int bufferSize, IAsyncKeyLockManager lockManager)` | 初始化FileStorage实例 |
| Method | `CreateDirectoryAsync(string path)` | 创建目录（递归创建父目录） Returns: 表示异步操作的Task |
| Method | `Delete(string key)` | 删除指定键的存储项 |
| Method | `DeleteAsync(string key)` | 异步删除指定键的存储项 Returns: 表示异步操作的任务 |
| Method | `DeserializeSnapshot<T>(StorageSnapshot)` | Inherited documentation. |
| Method | `DirectoryExistsAsync(string path)` | 检查指定路径的目录是否存在 Returns: 如果目录存在则返回true，否则返回false |
| Method | `Dispose()` | 释放资源 |
| Method | `EnsureTrailingSeparator(string path)` | 确保目录路径以目录分隔符结尾，防止同前缀兄弟目录误匹配。 Returns: 以分隔符结尾的路径。 |
| Method | `Exists(string key)` | 检查指定键的存储项是否存在 Returns: 如果存储项存在则返回true，否则返回false |
| Method | `ExistsAsync(string key)` | 异步检查指定键的存储项是否存在 Returns: 如果存储项存在则返回true，否则返回false |
| Method | `IsWithinRoot(string fullPath)` | 判断给定规范路径是否等于存储根目录或位于其子树内。 Returns: 位于根目录范围内返回 `true`，否则返回 `false`。 |
| Method | `ListDirectoriesAsync(string path)` | 列举指定路径下的所有子目录名称 Returns: 子目录名称列表 |
| Method | `ListFilesAsync(string path)` | 列举指定路径下的所有文件名称 Returns: 文件名称列表 |
| Method | `Read<T>(string key)` | 读取指定键的存储项 Returns: 反序列化后的对象 |
| Method | `Read<T>(string key, T defaultValue)` | 读取指定键的存储项，如果不存在则返回默认值 Returns: 反序列化后的对象或默认值 |
| Method | `ReadAsync<T>(string key)` | 异步读取指定键的存储项 Returns: 反序列化后的对象 |
| Method | `ReadSnapshotAsync(string, CancellationToken)` | Inherited documentation. |
| Method | `ResolveDirectoryPath(string path)` | 解析并校验相对目录路径，确保目标目录严格位于存储根目录内。 Returns: 规范化的绝对目录路径。 |
| Method | `SanitizeSegment(string segment)` | 清理文件段字符串，将其中的无效文件名字符替换为下划线 Returns: 清理后的字符串，其中所有无效文件名字符都被替换为下划线 |
| Method | `ToPath(string key)` | 将存储键转换为文件路径 Returns: 对应的文件路径 |
| Method | `TryCreateSnapshotAsync(string, StorageSnapshot, CancellationToken)` | Inherited documentation. |
| Method | `Write<T>(string key, T value)` | 写入指定键的存储项 |
| Method | `WriteAsync<T>(string key, T value)` | 异步写入指定键的存储项，使用原子写入防止文件损坏 Returns: 表示异步操作的任务 |
| Method | `WriteSnapshotAsync(string, StorageSnapshot, CancellationToken)` | Inherited documentation. |

### `InMemoryStorage` {#type-gframework-game-storage-inmemorystorage}

提供线程安全的内存存储实现，同时实现 `IStorage` 与 `IStorageBackup`， 适用于单元测试与无头冒烟运行时的零磁盘隔离。

> 所有数据均以不可变 UTF-8 字节副本保存在内存中，使对象读写接口与快照备份接口互通， 并保持与 `FileStorage` 一致的键规范化与防路径逃逸语义（兼容 `user://` 等前缀键）。 若仅使用 `IStorageBackup` 快照接口，可省略 `ISerializer`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InMemoryStorage(ISerializer serializer)` | 提供线程安全的内存存储实现，同时实现 `IStorage` 与 `IStorageBackup`， 适用于单元测试与无头冒烟运行时的零磁盘隔离。 |
| Property | `Count` | 获取当前存储中的条目数量。 |
| Method | `Clear()` | 清空所有内存条目与虚拟目录记录。 |
| Method | `CreateDirectoryAsync(string)` | Inherited documentation. |
| Method | `Delete(string)` | Inherited documentation. |
| Method | `DeleteAsync(string)` | Inherited documentation. |
| Method | `DeserializeSnapshot<T>(StorageSnapshot)` | Inherited documentation. |
| Method | `DirectoryExistsAsync(string)` | Inherited documentation. |
| Method | `Exists(string)` | Inherited documentation. |
| Method | `ExistsAsync(string)` | Inherited documentation. |
| Method | `ListDirectoriesAsync(string)` | Inherited documentation. |
| Method | `ListFilesAsync(string)` | Inherited documentation. |
| Method | `Read<T>(string)` | Inherited documentation. |
| Method | `Read<T>(string, TMethod)` | Inherited documentation. |
| Method | `ReadAsync<T>(string)` | Inherited documentation. |
| Method | `ReadSnapshotAsync(string, CancellationToken)` | Inherited documentation. |
| Method | `TryCreateSnapshotAsync(string, StorageSnapshot, CancellationToken)` | Inherited documentation. |
| Method | `Write<T>(string, TMethod)` | Inherited documentation. |
| Method | `WriteAsync<T>(string, TMethod)` | Inherited documentation. |
| Method | `WriteSnapshotAsync(string, StorageSnapshot, CancellationToken)` | Inherited documentation. |

### `ScopedStorage` {#type-gframework-game-storage-scopedstorage}

提供带有作用域前缀的基础存储包装器，将所有键都加上指定的前缀。

> 本类型仅实现 `IScopedStorage`（即基础 `IStorage` 契约）， 严格遵循里氏替换原则，绝不为不支持无损快照或排他创建的底层存储伪造 `IStorageBackup` 或 `IExclusiveSnapshotStorage` 能力。 若需保留底层存储的可选快照能力，请使用 `ScopedStorage.Create(IStorage, string)` 工厂方法，或直接构造 `BackupScopedStorage` / `ExclusiveBackupScopedStorage`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ScopedStorage(IStorage inner, string prefix)` | 提供带有作用域前缀的基础存储包装器，将所有键都加上指定的前缀。 |
| Property | `Inner` | 获取被包装的底层存储实例。 |
| Method | `Create(IStorage inner, string prefix)` | 根据底层存储实际实现的可选能力接口，创建精确匹配该能力集的作用域存储实例。 Returns: 底层同时实现 `IStorageBackup` 与 `IExclusiveSnapshotStorage` 时返回 `ExclusiveBackupScopedStorage`；仅实现 `IStorageBackup` 时返回 `BackupScopedStorage`；否则返回仅暴露底层实际能力的作用域包装器。 |
| Method | `CreateDirectoryAsync(string path)` | 创建目录（递归创建父目录）。 Returns: 表示异步操作的任务。 |
| Method | `Delete(string key)` | 删除指定键。 |
| Method | `DeleteAsync(string key)` | 异步删除指定键。 Returns: 异步操作任务。 |
| Method | `DirectoryExistsAsync(string path)` | 检查指定路径的目录是否存在。 Returns: 如果目录存在则返回 `true`，否则返回 `false`。 |
| Method | `Exists(string key)` | 检查指定键是否存在。 Returns: 如果键存在则返回 `true`，否则返回 `false`。 |
| Method | `ExistsAsync(string key)` | 异步检查指定键是否存在。 Returns: 如果键存在则返回 `true`，否则返回 `false`。 |
| Method | `Key(string key)` | 为给定的键添加作用域前缀。 Returns: 添加前缀后的键。 |
| Method | `ListDirectoriesAsync(string path)` | 列举指定路径下的所有子目录名称。 Returns: 子目录名称列表。 |
| Method | `ListFilesAsync(string path)` | 列举指定路径下的所有文件名称。 Returns: 文件名称列表。 |
| Method | `Read<T>(string key)` | 读取指定键的值。 Returns: 键对应的值。 |
| Method | `Read<T>(string key, T defaultValue)` | 读取指定键的值，如果键不存在则返回默认值。 Returns: 键对应的值或默认值。 |
| Method | `ReadAsync<T>(string key)` | 异步读取指定键的值。 Returns: 键对应的值的任务。 |
| Method | `Scope(string scope)` | 在当前作用域下创建一个嵌套子作用域存储实例，并保持当前包装器相同的能力契约。 Returns: 新的作用域存储实例。 |
| Method | `Write<T>(string key, T value)` | 写入指定键值对。 |
| Method | `WriteAsync<T>(string key, T value)` | 异步写入指定键值对。 Returns: 表示异步写入完成的任务。 |

### `ScopedStorage.ExclusiveOnlyScopedStorage` {#type-gframework-game-storage-scopedstorage-exclusiveonlyscopedstorage}

仅当底层存储实现 `IExclusiveSnapshotStorage` 而不实现 `IStorageBackup` 时使用的内部作用域包装器。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ExclusiveOnlyScopedStorage(IStorage, IExclusiveSnapshotStorage, string)` | 仅当底层存储实现 `IExclusiveSnapshotStorage` 而不实现 `IStorageBackup` 时使用的内部作用域包装器。 |
| Method | `Scope(string)` | Inherited documentation. |
| Method | `TryCreateSnapshotAsync(string, StorageSnapshot, CancellationToken)` | Inherited documentation. |

## `GFramework.Game.UI` {#ns-gframework-game-ui}

### `IUiDialogCompletion` {#type-gframework-game-ui-iuidialogcompletion}

Completes a typed dialog only after all owned cleanup has finished.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Cancel(CancellationToken cancellationToken)` | Publishes caller cancellation after reclaiming the dialog. |
| Method | `Fail(Exception exception)` | Publishes a lifecycle or cleanup failure. |
| Method | `Finish(bool accepted, object value)` | Publishes a submitted business value or normal dismissal. |

### `UiDialogCompletion<TResult>` {#type-gframework-game-ui-uidialogcompletion-1}

Keeps dialog result typing at its public boundary without reflection or dynamic activation.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Task` | Gets the shared result task for a single-instance dialog. |
| Method | `Cancel(CancellationToken)` | Inherited documentation. |
| Method | `Fail(Exception)` | Inherited documentation. |
| Method | `Finish(bool, object)` | Inherited documentation. |

### `UiRegistration` {#type-gframework-game-ui-uiregistration}

Erases factory argument types only inside the runtime after typed route identity is checked.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiRegistration(string Key, object Definition, UiRouteOptions Options, Func<object, UiInstanceHandle, UiService, Func<object, CancellationToken, Task<UiOperationResult>>, CancellationToken, Task<IUiView>> Create, Func<...` | Erases factory argument types only inside the runtime after typed route identity is checked. |
| Property | `Create` | Typed factory adapter. |
| Property | `CreateDialog` | Optional typed dialog completion factory. |
| Property | `Definition` | Exact registered definition object. |
| Property | `Key` | Stable route key. |
| Property | `Options` | Immutable route policies. |

### `UiRegistry` {#type-gframework-game-ui-uiregistry}

Registers typed view factories at the composition root. A service takes a stable copy, so later registrations cannot change an existing host. Factories must reclaim native objects if they fail before returning a view lease.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Add(UiRegistration)` | Rejects duplicate keys at registration time rather than during gameplay. |
| Method | `CopyRegistrations()` | Copies registrations so an existing service has a deterministic definition set. |
| Method | `Register(UiRoute route, Func<UiViewContext, CancellationToken, Task<IUiView>> factory)` | Registers a page or window that opens without caller arguments. Returns: This registry for composition. |
| Method | `Register<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route, Func<TArgs, UiDialogContext<TResult>, CancellationToken, Task<IUiView>> factory)` | Registers a dialog whose view submits a typed result through its explicit context. Returns: This registry for composition. |
| Method | `Register<TArgs>(UiRoute<TArgs> route, Func<TArgs, UiViewContext, CancellationToken, Task<IUiView>> factory)` | Registers a page or window with typed arguments and an instance-specific close context. Returns: This registry for composition. |
| Method | `Register<TResult>(UiDialogRoute<TResult> route, Func<UiDialogContext<TResult>, CancellationToken, Task<IUiView>> factory)` | Registers a parameterless dialog whose view submits a typed result through its explicit context. Returns: This registry for composition. |

### `UiService` {#type-gframework-game-ui-uiservice}

Standalone UI runtime with explicit factories, host, dispatcher and optional pause manager. The runtime owns view leases until close/stop; the host owns native mounting and focus. A task chain orders all mutations, including dialog completion, while waiting for a user's dialog result never holds that chain.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiService(UiRegistry routes, IUiHost host, IGameDispatcher dispatcher, IPauseStackManager pause, ILogger<UiService> logger, IEnumerable<IUiGuard> guards)` | Creates an independent UI host. Dependencies are externally owned; view leases are service-owned. |
| Property | `Snapshot` | Inherited documentation. |
| Method | `AppendAsync<T>(Func<CancellationToken, Task<TMethod>>, CancellationToken)` | Links tasks in submission order. A failed predecessor cannot poison later independent requests. |
| Method | `BackAsync(CancellationToken)` | Inherited documentation. |
| Method | `BackCoreAsync(CancellationToken)` | Selects one frontmost return target, skipping HUDs while respecting a non-backable modal barrier. |
| Method | `CanCloseAllAsync(IEnumerable<Entry>, CancellationToken)` | Checks every leave guard before changing any member of a multi-view operation. |
| Method | `Captures(UiRouteOptions, UiInputAction)` | Maps semantic actions without depending on any engine event type. |
| Method | `CleanupEntryAsync(Entry, List<Exception>)` | Attempts all cleanup phases exactly once, including when opening only partially succeeded. |
| Method | `ClearAsync(CancellationToken)` | Inherited documentation. |
| Method | `CloseAllCoreAsync(IEnumerable<Entry>)` | Cleans every requested instance even if a preceding callback or native release fails. |
| Method | `CloseAsync(UiInstanceHandle, CancellationToken)` | Inherited documentation. |
| Method | `CloseEntryAsync(Entry, bool, object, CancellationToken)` | Removes tracking before callbacks, then restores remaining native and pause state. |
| Method | `CloseGuardedAsync(Entry, bool, object, CancellationToken)` | Applies guarded close once; cleanup after admission is intentionally uncancelled. |
| Method | `CompleteDialogAsync(UiInstanceHandle, object, CancellationToken)` | Queues dialog business completion like every other state mutation. |
| Method | `DispatchActionAsync(UiInputAction, CancellationToken)` | Inherited documentation. |
| Method | `DisposeAsync()` | Inherited documentation. |
| Method | `Find(UiInstanceHandle)` | Finds one service-owned instance on the mutation dispatcher. |
| Method | `InFrontOrder()` | Orders visible interaction candidates using the same visual ordering passed to the host. |
| Method | `IsOwnAction(UiInstanceHandle)` | Limits inline close permission to the view whose semantic callback is still executing. |
| Method | `ObserveCancellationCleanupAsync(Task)` | Observes cleanup errors; the dialog completion also receives the same failure. |
| Method | `OpenCoreAsync(UiRegistration, UiRouteOptions, object, bool, CancellationToken)` | Prepares a target before changing page history or native interaction. |
| Method | `PrepareAsync(UiRegistration, UiRouteOptions, object, CancellationToken)` | Mounts a hidden lease and opens it before publishing any navigation state. |
| Method | `PublishSnapshot()` | Publishes an immutable state copy for callers on any thread. |
| Method | `PushAsync<T>(UiRoute<TMethod>, TMethod, CancellationToken)` | Inherited documentation. |
| Method | `QueueAsync<T>(Func<CancellationToken, Task<TMethod>>, CancellationToken)` | Appends one operation while synchronously closing admission after stop begins. |
| Method | `RecomputePresentation()` | Calculates page visibility, modal interaction barriers and pause requests from one committed state. |
| Method | `RejectReentrancy()` | Rejects self-dependent lifecycle navigation instead of indefinitely waiting behind the current operation. |
| Method | `ReleasePause(Entry)` | Releases the token owned by this exact view, never another view's pause request. |
| Method | `ReplaceAsync<T>(UiRoute<TMethod>, TMethod, CancellationToken)` | Inherited documentation. |
| Method | `RequestDialogCancellation(UiInstanceHandle, CancellationToken)` | Observes cancellation cleanup without allowing cancellation callbacks to throw into their caller. |
| Method | `Resolve<T>(UiRoute<TMethod>, UiRouteKind, UiOpenOptions)` | Checks typed definition identity before erasing its factory arguments. |
| Method | `RestoreOrFallbackFocus(object)` | Restores the closed view's bookmark when still focusable; otherwise falls back to the frontmost active view. |
| Method | `RunAfterAsync<T>(Task, Func<CancellationToken, Task<TMethod>>, CancellationToken)` | Joins the predecessor, then executes the complete operation on the explicit host dispatcher. |
| Method | `RunOwnActionCloseAsync(Func<Task<UiOperationResult>>, CancellationToken)` | Allows a semantic callback to close itself while preserving the host dispatcher after context-free awaits. |
| Method | `ShowAsync<T>(UiRoute<TMethod>, TMethod, CancellationToken)` | Inherited documentation. |
| Method | `ShowAsync<T>(UiRoute<TMethod>, TMethod, UiOpenOptions, CancellationToken)` | Inherited documentation. |
| Method | `ShowDialogAsync<T1, T2>(UiDialogRoute<TMethod, TMethod2>, TMethod, CancellationToken)` | Inherited documentation. |
| Method | `StopAsync()` | Inherited documentation. |
| Method | `ThrowOperationFailure(Exception, List<Exception>)` | Preserves standard cancellation when cleanup succeeded, while retaining additional cleanup failures. |
| Method | `ToSnapshot(Entry)` | Copies current state without exposing mutable native objects or runtime collections. |
| Method | `TryAction(Action, List<Exception>)` | Records cleanup errors while preserving later release attempts. |
| Method | `ValidateHandle(UiInstanceHandle)` | Rejects cross-host handles even when the local numeric identity happens to match. |

### `UiService.ActionScope` {#type-gframework-game-ui-uiservice-actionscope}

Revocable capability shared with child execution contexts of one semantic action.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ActionScope(UiInstanceHandle)` | Revocable capability shared with child execution contexts of one semantic action. |
| Property | `Handle` | Gets the only instance the callback may close inline. |
| Field | `Active` | Tracks callback lifetime so escaped execution contexts cannot mutate later operations. |

### `UiService.Entry` {#type-gframework-game-ui-uiservice-entry}

Holds exactly one view lease and its independent navigation, focus and pause responsibilities.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Entry(UiInstanceHandle, UiRegistration, UiRouteOptions, IUiView, long, IUiDialogCompletion)` | Holds exactly one view lease and its independent navigation, focus and pause responsibilities. |
| Property | `Active` | Gets or sets its committed input eligibility. |
| Property | `Dialog` | Gets its optional typed dialog completion. |
| Property | `FocusBookmark` | Gets or sets its native focus restoration bookmark. |
| Property | `Handle` | Gets the instance identity. |
| Property | `Options` | Gets effective immutable policies for this opened instance. |
| Property | `Order` | Gets or sets its presentation order. |
| Property | `PauseToken` | Gets or sets its pause token. |
| Property | `Released` | Gets or sets whether cleanup already consumed the lease. |
| Property | `Route` | Gets its registered definition. |
| Property | `View` | Gets the owned view lease. |
| Property | `Visible` | Gets or sets its committed visibility. |
