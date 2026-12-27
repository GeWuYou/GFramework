---
title: "GFramework.Game.Abstractions API 参考"
description: "GeWuYou.GFramework.Game.Abstractions 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Game.Abstractions"
doc_type: "reference"
generated: true
---

# GFramework.Game.Abstractions API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Game.Abstractions` |
| 程序集 | `GFramework.Game.Abstractions` |
| 目标框架 | `netstandard2.1` |
| 命名空间数 | 17 |
| 已记录类型数 | 129 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Game.Abstractions.Asset`](#ns-gframework-game-abstractions-asset) | 1 |
| [`GFramework.Game.Abstractions.Audio`](#ns-gframework-game-abstractions-audio) | 2 |
| [`GFramework.Game.Abstractions.Config`](#ns-gframework-game-abstractions-config) | 7 |
| [`GFramework.Game.Abstractions.Content`](#ns-gframework-game-abstractions-content) | 13 |
| [`GFramework.Game.Abstractions.Data`](#ns-gframework-game-abstractions-data) | 16 |
| [`GFramework.Game.Abstractions.Data.Events`](#ns-gframework-game-abstractions-data-events) | 4 |
| [`GFramework.Game.Abstractions.Enums`](#ns-gframework-game-abstractions-enums) | 3 |
| [`GFramework.Game.Abstractions.Input`](#ns-gframework-game-abstractions-input) | 12 |
| [`GFramework.Game.Abstractions.Modding`](#ns-gframework-game-abstractions-modding) | 4 |
| [`GFramework.Game.Abstractions.Routing`](#ns-gframework-game-abstractions-routing) | 3 |
| [`GFramework.Game.Abstractions.Runtime`](#ns-gframework-game-abstractions-runtime) | 1 |
| [`GFramework.Game.Abstractions.Scene`](#ns-gframework-game-abstractions-scene) | 17 |
| [`GFramework.Game.Abstractions.Setting`](#ns-gframework-game-abstractions-setting) | 9 |
| [`GFramework.Game.Abstractions.Setting.Data`](#ns-gframework-game-abstractions-setting-data) | 6 |
| [`GFramework.Game.Abstractions.Storage`](#ns-gframework-game-abstractions-storage) | 5 |
| [`GFramework.Game.Abstractions.UI`](#ns-gframework-game-abstractions-ui) | 25 |
| [`System.Runtime.CompilerServices`](#ns-system-runtime-compilerservices) | 1 |

## `GFramework.Game.Abstractions.Asset` {#ns-gframework-game-abstractions-asset}

### `IAssetRegistry<T>` {#type-gframework-game-abstractions-asset-iassetregistry-1}

资源注册表接口，用于管理指定类型T的资源注册和查找

## `GFramework.Game.Abstractions.Audio` {#ns-gframework-game-abstractions-audio}

### `AudioCueOptions` {#type-gframework-game-abstractions-audio-audiocueoptions}

引擎无关的音效播放覆写选项，用于在不依赖具体引擎类型的前提下从领域或玩法层传递声道组、限流、增益与声像参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `BusOverride` | 获取或设置音频总线覆写；为空时使用清单或声道组默认总线。 |
| 属性 | `GainDb` | 获取或设置附加分贝增益偏移（dB），默认 `0f`。 |
| 属性 | `MaxConcurrentSameCue` | 获取或设置同一音效在同声道组内的最大并发上限覆写；为空时使用清单默认值。 |
| 属性 | `MinIntervalMsec` | 获取或设置同一音效的最小限流间隔覆写（毫秒）；为空时使用清单默认值。 |
| 属性 | `Pan` | 获取或设置可选立体声声像位置（`-1` 最左，`0` 居中，`+1` 最右），默认 `0f`。 |
| 属性 | `PitchJitter` | 获取或设置音高对称抖动幅度覆写；为空时使用清单默认值。 |
| 属性 | `Priority` | 获取或设置抢占优先级覆写；为空时使用音效清单或默认优先级。 |
| 属性 | `VoiceGroup` | 获取或设置目标声道组名称；为空时使用服务端或音效清单的默认声道组。 |
| 属性 | `VolumeJitterDb` | 获取或设置分贝增益对称抖动幅度覆写；为空时使用清单默认值。 |

### `IAudioCuePlayer` {#type-gframework-game-abstractions-audio-iaudiocueplayer}

引擎无关的全局音频播放契约：供纯托管业务与模拟层按语义化标识触发音效、背景音乐与环境底噪， 而无需直接依赖特定引擎音频节点实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsMuted` | 获取当前主音频总线是否处于静音状态。 |
| 方法 | `HasSfx(string cueId)` | 检查指定语义标识的音效是否已注册到当前音频库。 返回：已注册时返回 `true`。 |
| 方法 | `PlaySfx(string cueId, AudioCueOptions options)` | 播放一条指定标识的音效，并按需应用单次播放覆写选项。 返回：成功通过限流并准入播放时返回 `true`。 |
| 方法 | `SetAmbient(string trackId, float targetGainDb)` | 平滑切换到目标环境底噪音轨；传入 `null` 或未注册标识时淡出静音。 |
| 方法 | `SetBgm(string trackId, float targetGainDb, float? fadeSeconds)` | 平滑切换到目标背景音乐音轨；传入 `null` 或未注册标识时淡出静音。 |
| 方法 | `SetMuted(bool muted)` | 设置全局主总线静音状态。 |

## `GFramework.Game.Abstractions.Config` {#ns-gframework-game-abstractions-config}

### `ConfigLoadDiagnostic` {#type-gframework-game-abstractions-config-configloaddiagnostic}

表示一次配置加载失败的结构化诊断信息。 该模型旨在为日志、测试断言、编辑器联动和热重载失败回调提供稳定字段， 避免调用方只能依赖异常消息文本做脆弱解析。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ConfigLoadDiagnostic(ConfigLoadFailureKind failureKind, string tableName, string configDirectoryPath, string yamlPath, string schemaPath, string displayPath, string referencedTableName, string rawValue, string detail)` | 初始化一个配置加载诊断对象。 |
| 属性 | `ConfigDirectoryPath` | 获取配置目录绝对路径。 |
| 属性 | `Detail` | 获取补充细节。 当失败上下文无法拆成更多稳定字段时，该值用于保留关键说明。 |
| 属性 | `DisplayPath` | 获取便于展示的字段路径。 对于根级失败或文件级失败，该值可能为空。 |
| 属性 | `FailureKind` | 获取失败类别。 |
| 属性 | `RawValue` | 获取与失败相关的原始值。 该字段通常用于 enum 违规、跨表引用缺失或类型转换失败等场景。 |
| 属性 | `ReferencedTableName` | 获取跨表引用目标表名称。 |
| 属性 | `SchemaPath` | 获取触发失败的 schema 文件绝对路径。 |
| 属性 | `TableName` | 获取所属配置表名称。 |
| 属性 | `YamlPath` | 获取触发失败的 YAML 文件绝对路径。 |

### `ConfigLoadException` {#type-gframework-game-abstractions-config-configloadexception}

表示配置加载流程中的结构化失败。 该异常保留原有异常链，同时通过 `ConfigLoadException.Diagnostic` 暴露稳定字段， 便于上层在不解析消息文本的情况下识别失败表、文件和字段位置。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ConfigLoadException(ConfigLoadDiagnostic diagnostic, string message, Exception innerException)` | 初始化一个配置加载异常。 |
| 属性 | `Diagnostic` | 获取结构化诊断信息。 |

### `ConfigLoadFailureKind` {#type-gframework-game-abstractions-config-configloadfailurekind}

表示配置加载过程中可稳定断言的失败类别。 该枚举用于把文件系统、schema 校验、反序列化和跨表引用错误从自由文本消息中抽离出来， 便于日志、测试和上层工具以结构化方式处理失败原因。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `ConfigDirectoryNotFound` | 配置目录不存在。 |
| 字段 | `ConfigFileReadFailed` | 读取配置文件失败。 |
| 字段 | `ConstraintViolation` | YAML 标量值违反了 schema 声明的最小值、最大值或长度约束。 |
| 字段 | `DeserializationFailed` | YAML 可被读取，但无法成功反序列化到目标 CLR 类型。 |
| 字段 | `DuplicateProperty` | 对象中出现了重复字段。 |
| 字段 | `EnumValueNotAllowed` | YAML 标量值不在 schema 声明的 enum 集合中。 |
| 字段 | `InvalidYamlDocument` | YAML 文档数量或结构不符合运行时约束。 |
| 字段 | `MissingRequiredProperty` | YAML 缺失 schema 要求的字段。 |
| 字段 | `NullScalarValue` | YAML 标量值为 null，但 schema 不允许。 |
| 字段 | `PropertyTypeMismatch` | YAML 值类型与 schema 声明不匹配。 |
| 字段 | `ReferencedKeyNotFound` | 跨表引用值在目标表中不存在。 |
| 字段 | `ReferencedTableNotFound` | 跨表引用声明的目标表不可用。 |
| 字段 | `ReferenceKeyTypeMismatch` | 跨表引用值无法转换到目标表主键类型。 |
| 字段 | `SchemaFileNotFound` | 绑定的 schema 文件不存在。 |
| 字段 | `SchemaInvalidJson` | schema 文件不是合法 JSON。 |
| 字段 | `SchemaReadFailed` | 读取 schema 文件失败。 |
| 字段 | `SchemaUnsupported` | schema 内容超出了当前运行时支持的子集或不满足最小约束。 |
| 字段 | `TableBuildFailed` | 已解析的配置项无法构造成运行时配置表。 |
| 字段 | `UnexpectedFailure` | 兜底的未分类失败。 |
| 字段 | `UnknownProperty` | YAML 中出现了 schema 未声明的字段。 |
| 字段 | `YamlParseFailed` | YAML 文本在进入 schema 校验阶段前无法被解析。 |

### `IConfigLoader` {#type-gframework-game-abstractions-config-iconfigloader}

定义配置加载器契约。 具体实现负责从文件系统、资源包或其他配置源加载文本配置，并将解析结果注册到配置注册表。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `LoadAsync(IConfigRegistry registry, CancellationToken cancellationToken)` | 执行配置加载并将结果写入注册表。 实现应在同一次加载过程中保证注册结果的一致性，避免只加载部分配置后就暴露给运行时消费。 返回：表示异步加载流程的任务。 |

### `IConfigRegistry` {#type-gframework-game-abstractions-config-iconfigregistry}

定义配置注册表契约，用于统一保存和解析按名称注册的配置表。 注册表是运行时配置系统的入口，负责在加载阶段收集配置表，并在消费阶段提供类型安全查询。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Count` | 获取当前已注册配置表数量。 |
| 方法 | `Clear()` | 清空所有已注册配置表。 |
| 方法 | `GetTable<TKey, TValue>(string name)` | 获取指定名称的配置表。 返回：匹配的强类型配置表实例。 |
| 方法 | `GetTableNames()` | 获取所有已注册配置表名称。 返回：配置表名称集合。 |
| 方法 | `HasTable(string name)` | 检查指定名称的配置表是否存在。 返回：存在时返回 `true`，否则返回 `false`。 |
| 方法 | `RegisterTable<TKey, TValue>(string name, IConfigTable<TKey, TValue> table)` | 注册指定名称的配置表。 若名称已存在，则替换旧表，以便开发期热重载使用同一入口刷新配置。 |
| 方法 | `RemoveTable(string name)` | 移除指定名称的配置表。 返回：移除成功时返回 `true`，否则返回 `false`。 |
| 方法 | `TryGetTable(string name, ref IConfigTable table)` | 尝试获取指定名称的原始配置表。 该入口用于跨表校验或诊断场景，以便在不知道泛型参数时仍能访问表元数据。 返回：找到配置表时返回 `true`，否则返回 `false`。 |
| 方法 | `TryGetTable<TKey, TValue>(string name, ref IConfigTable<TKey, TValue> table)` | 尝试获取指定名称的配置表。 当名称存在但类型不匹配时返回 `false`，避免消费端将类型错误误判为加载成功。 返回：找到且类型匹配时返回 `true`，否则返回 `false`。 |

### `IConfigTable` {#type-gframework-game-abstractions-config-iconfigtable}

定义配置表的非泛型公共契约，用于在注册表中保存异构配置表实例。 该接口只暴露运行时发现和诊断所需的元数据，不提供具体类型访问能力。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Count` | 获取当前配置表中的条目数量。 |
| 属性 | `KeyType` | 获取配置表主键类型。 |
| 属性 | `ValueType` | 获取配置项值类型。 |
| 方法 | `ContainsKey(object key)` | Checks a heterogeneous key without reflection or numeric/string coercion. 返回：False for null, incompatible types or missing keys; otherwise uses the table's comparer. |

### `IConfigTable<TKey, TValue>` {#type-gframework-game-abstractions-config-iconfigtable-2}

定义强类型只读配置表契约。 运行时配置表应通过主键执行只读查询，而不是暴露可变集合接口， 以保持配置数据在加载完成后的稳定性和可预测性。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `All()` | 获取配置表中的所有配置项快照。 返回：只读配置项集合。 |
| 方法 | `ContainsKey(TKey key)` | 检查指定主键是否存在。 返回：主键存在时返回 `true`，否则返回 `false`。 |
| 方法 | `Get(TKey key)` | 获取指定主键的配置项。 返回：找到的配置项。 |
| 方法 | `TryGet(TKey key, ref TValue value)` | 尝试获取指定主键的配置项。 返回：找到配置项时返回 `true`，否则返回 `false`。 |

## `GFramework.Game.Abstractions.Content` {#ns-gframework-game-abstractions-content}

### `ContentCodeEntrypoint` {#type-gframework-game-abstractions-content-contentcodeentrypoint}

Declares one managed mod entrypoint; it does not grant permission to execute it.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ApiVersions` | Gets the game-owned code API versions accepted by this mod. |
| 属性 | `AssemblyPath` | Gets the package-relative managed DLL path. |
| 属性 | `EntryType` | Gets the exact full name of the public, parameterless IGameMod implementation. |
| 属性 | `RequiredCapabilities` | Gets explicitly required host extension capability names, such as harmony. |

### `ContentHostCompatibility` {#type-gframework-game-abstractions-content-contenthostcompatibility}

Host-owned compatibility identity; package authors cannot redefine these requirements.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `BasePackId` | Gets the package that is mandatory and always loads first. |
| 属性 | `CodeApiVersion` | Gets the game-owned code API version, or null when this host does not support code mods. |
| 属性 | `ContentApiVersion` | Gets the game-owned data interpretation API version. |
| 属性 | `GameId` | Gets the target game's stable identity. |
| 属性 | `GameVersion` | Gets the running game's numeric content compatibility version. |

### `ContentId` {#type-gframework-game-abstractions-content-contentid}

A persistent, case-sensitive identity independent of paths, display names and load order.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentId(string value)` | Creates an identity using canonical lowercase `pack:local` syntax. |
| 属性 | `LocalId` | Gets the stable identifier inside the owning package. |
| 属性 | `PackId` | Gets the package that originally owns this identifier. |
| 方法 | `IsCanonicalSegment(string value)` | Checks package and local names without treating them as filesystem paths. 返回：Whether all characters satisfy the canonical identifier contract. |
| 方法 | `ToString()` | 继承自基类或接口文档。 |

### `ContentLoadDiagnostic` {#type-gframework-game-abstractions-content-contentloaddiagnostic}

Stable, package-local error data for logs and mod-management interfaces.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Code` | Gets a stable error category. |
| 属性 | `ContentId` | Gets the stable record identity, if applicable. |
| 属性 | `Detail` | Gets details suitable for presenting alongside the structured fields. |
| 属性 | `FieldPath` | Gets the field path, if applicable. |
| 属性 | `FilePath` | Gets the source file, if applicable. |
| 属性 | `PackId` | Gets the package responsible for the failure, if known. |
| 属性 | `PackVersion` | Gets its declared version, if available. |
| 属性 | `RelatedPackId` | Gets another package participating in a dependency or conflict. |
| 属性 | `TableName` | Gets the extensible table name, if applicable. |

### `ContentLoadException` {#type-gframework-game-abstractions-content-contentloadexception}

Rejects a content session without silently skipping the failing package.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentLoadException(ContentLoadDiagnostic diagnostic, Exception innerException)` | Creates a structured content failure. |
| 属性 | `Diagnostic` | Gets the structured failure details. |

### `ContentPackDependency` {#type-gframework-game-abstractions-content-contentpackdependency}

Declares a package dependency and the versions its content author accepts.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Id` | Gets the canonical dependency ID. |
| 属性 | `Optional` | Gets whether absence is allowed; an enabled optional dependency still constrains order and version. |
| 属性 | `Versions` | Gets the accepted version range. |

### `ContentPackManifest` {#type-gframework-game-abstractions-content-contentpackmanifest}

Declares data, resource and optional code entrypoints; declarations never establish execution trust.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Code` | Gets an optional trusted-code entrypoint, approved separately by the host. |
| 属性 | `ContentApiVersions` | Gets the accepted game-owned content API version range. |
| 属性 | `ContentFiles` | Gets package-relative YAML operation files, applied in declared order. |
| 属性 | `Dependencies` | Gets explicitly declared dependencies. |
| 属性 | `FormatVersion` | Gets the manifest format understood by this framework. |
| 属性 | `GameId` | Gets the target game's identity. |
| 属性 | `GameVersions` | Gets the accepted game version range. |
| 属性 | `Id` | Gets the stable canonical package identity. |
| 属性 | `IncompatiblePackages` | Gets package IDs that must not be enabled alongside this package. |
| 属性 | `Name` | Gets the player-facing display name. |
| 属性 | `ResourcePacks` | Gets package-relative PCK paths for an explicitly trusted host adapter; declaration is not trust. |
| 属性 | `SaveCompatibleVersions` | Gets old package versions explicitly accepted for saves; absent means exact version and fingerprint. |
| 属性 | `Version` | Gets the package's three-component numeric version. |

### `ContentPackProfile` {#type-gframework-game-abstractions-content-contentpackprofile}

Player-owned activation choices, applied only when starting a new content session.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `EnabledPackages` | Gets enabled optional package IDs; the host's base package remains enabled independently. |
| 属性 | `LoadOrder` | Gets preferred order; dependencies constrain this preference, and later packages win field conflicts. |

### `ContentPackStamp` {#type-gframework-game-abstractions-content-contentpackstamp}

Records one exact loaded package without embedding installation paths in saves.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentPackStamp(string Id, string Version, string Fingerprint)` | Records one exact loaded package without embedding installation paths in saves. |
| 属性 | `Fingerprint` | SHA-256 fingerprint of package files. |
| 属性 | `Id` | Canonical package identity. |
| 属性 | `Version` | Declared content version. |

### `ContentReference` {#type-gframework-game-abstractions-content-contentreference}

Identifies a row in a game-owned extensible table.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentReference(string TableName, ContentId Id)` | Identifies a row in a game-owned extensible table. |
| 属性 | `Id` | Stable content identity. |
| 属性 | `TableName` | Registered table name. |

### `ContentSnapshot` {#type-gframework-game-abstractions-content-contentsnapshot}

Records the exact effective content set; package sequence is significant.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentSnapshot(IReadOnlyList<ContentPackStamp> packs)` | Copies an effective package sequence so later profile changes cannot change the snapshot. |
| 属性 | `Packs` | Gets packages in effective load order. |

### `ContentSource` {#type-gframework-game-abstractions-content-contentsource}

Identifies one operation or field contribution without relying on exception message parsing.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentSource(string PackId, string PackVersion, string FilePath, int OperationIndex)` | Identifies one operation or field contribution without relying on exception message parsing. |
| 属性 | `FilePath` | Operation source file. |
| 属性 | `OperationIndex` | Zero-based index within the file. |
| 属性 | `PackId` | Contributing package. |
| 属性 | `PackVersion` | Its declared version. |

### `ContentVersionRange` {#type-gframework-game-abstractions-content-contentversionrange}

A declared content compatibility range; omitted endpoints are unbounded.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `MaximumExclusive` | Gets the exclusive upper bound in three-component numeric version syntax. |
| 属性 | `MinimumInclusive` | Gets the inclusive lower bound in three-component numeric version syntax. |

## `GFramework.Game.Abstractions.Data` {#ns-gframework-game-abstractions-data}

### `DataRepositoryOptions` {#type-gframework-game-abstractions-data-datarepositoryoptions}

数据仓库配置选项。

> 该选项描述的是仓库层的公开行为契约，而不是某一种固定的落盘格式。 因此不同实现可以分别使用“每项单文件”或“统一聚合文件”存储，只要对外遵守同一套备份与事件语义： `DataRepositoryOptions.AutoBackup` 在覆盖已有持久化数据前保留上一份可恢复快照。对于聚合型仓库，备份粒度是整个统一文件。; `DataRepositoryOptions.EnableEvents` 仅控制公开仓库操作产生的事件；内部缓存预热、迁移回写或批量保存中的子步骤不会额外发出单项事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `AutoBackup` | 获取或设置是否在覆盖已有持久化数据前自动创建备份。 |
| 属性 | `BasePath` | 获取或设置仓库使用的基础存储路径。 |
| 属性 | `EnableEvents` | 获取或设置是否启用仓库层加载、保存、删除与批量保存事件。 |
| 属性 | `LatchReadOnlyOnCorruptLoad` | 获取或设置在统一设置文件（含备份）全部损坏或读取失败时，是否自动锁存只读降级模式（默认 `false`）。 |

### `DocumentDeleteResult` {#type-gframework-game-abstractions-data-documentdeleteresult}

表示单文件版本化文档删除操作的结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DocumentDeleteResult(bool Succeeded, Exception Error)` | 表示单文件版本化文档删除操作的结果。 |
| 属性 | `Conflict` | 获取一个值，指示守卫删除是否因外部并发修改或目标已被提前移除而触发指纹冲突。 |
| 属性 | `Error` | 删除失败时的底层 I/O 或权限异常。 |
| 属性 | `Succeeded` | 是否成功删除（非守卫删除时目标本就不存在也视为成功）。 |

### `DocumentLoadResult<T>` {#type-gframework-game-abstractions-data-documentloadresult-1}

表示单文件版本化文档的完整加载结果，包含状态、业务对象、文件指纹与错误信息。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DocumentLoadResult(DocumentLoadStatus Status, T Value, string Fingerprint, string Message, Exception Error)` | 表示单文件版本化文档的完整加载结果，包含状态、业务对象、文件指纹与错误信息。 |
| 属性 | `CanWriteWithoutConfirmation` | 获取一个值，指示当前状态是否允许直接写入而无需用户确认覆盖受损或旧版文件。 |
| 属性 | `Error` | 可选的原始异常。 |
| 属性 | `Fingerprint` | 成功读取文件字节时的 SHA-256 指纹，可用于乐观锁确认覆写。 |
| 属性 | `IsValid` | 获取一个值，指示文档是否加载且解析成功。 |
| 属性 | `Message` | 可选的诊断或提示信息。 |
| 属性 | `RequiresRecoveryConfirmation` | 获取一个值，指示当前文件是否已被保留并需要用户确认后才能重建覆盖。 |
| 属性 | `Status` | 加载状态。 |
| 属性 | `Value` | 成功加载时的业务对象；其他状态下为默认值。 |

### `DocumentLoadStatus` {#type-gframework-game-abstractions-data-documentloadstatus}

表示单文件版本化文档的加载状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Corrupt` | 文件已成功读取，但内容为空、语法损坏或违反业务结构约束，需保留原文件等待恢复或确认重建。 |
| 字段 | `IncompatibleVersion` | 文件已成功读取，但声明的模式版本与当前运行期不兼容，需保留原文件等待恢复或确认重建。 |
| 字段 | `Missing` | 目标文件或父目录不存在，可直接创建新文档。 |
| 字段 | `ReadFailed` | 由于底层 I/O 或权限错误未能读取文件字节。 |
| 字段 | `Valid` | 文件读取与反序列化成功，且版本有效。 |

### `DocumentParseResult` {#type-gframework-game-abstractions-data-documentparseresult}

提供用于构造 `DocumentParseResult<T>` 的静态工厂方法，支持隐式泛型类型推断。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Corrupt<T>(string message, Exception error)` | 创建文档内容损坏的解析结果。 返回：状态为 `DocumentLoadStatus.Corrupt` 的解析结果。 |
| 方法 | `IncompatibleVersion<T>(string message, Exception error)` | 创建版本不兼容的解析结果。 返回：状态为 `DocumentLoadStatus.IncompatibleVersion` 的解析结果。 |
| 方法 | `Valid<T>(T value)` | 创建解析成功的结果。 返回：状态为 `DocumentLoadStatus.Valid` 的解析结果。 |

### `DocumentParseResult<T>` {#type-gframework-game-abstractions-data-documentparseresult-1}

表示调用方反序列化委托对单文件文档原始文本的解析结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DocumentParseResult(DocumentLoadStatus Status, T Value, string Message, Exception Error)` | 表示调用方反序列化委托对单文件文档原始文本的解析结果。 |
| 属性 | `Error` | 可选的原始解析异常。 |
| 属性 | `Message` | 可选的诊断或用户提示消息。 |
| 属性 | `Status` | 解析状态，仅允许 `DocumentLoadStatus.Valid`、`DocumentLoadStatus.IncompatibleVersion` 或 `DocumentLoadStatus.Corrupt`。 |
| 属性 | `Value` | 当状态为 `DocumentLoadStatus.Valid` 时解析得到的对象。 |

### `DocumentSaveResult` {#type-gframework-game-abstractions-data-documentsaveresult}

表示单文件版本化文档保存的结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DocumentSaveResult(DocumentSaveStatus Status, string Fingerprint, Exception Error)` | 表示单文件版本化文档保存的结果。 |
| 属性 | `Error` | 写入失败时的底层异常。 |
| 属性 | `Fingerprint` | 保存成功时为新写入字节的 SHA-256 指纹；发生 `DocumentSaveStatus.Conflict` 且目标仍存在时为当前磁盘指纹。 |
| 属性 | `Status` | 保存结果状态。 |
| 属性 | `Succeeded` | 获取一个值，指示保存是否成功完成。 |

### `DocumentSaveStatus` {#type-gframework-game-abstractions-data-documentsavestatus}

表示单文件版本化文档保存操作的结果状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Conflict` | 乐观锁指纹校验失败：目标文件在确认期间被外部修改或删除，未执行覆盖。 |
| 字段 | `Saved` | 文档已原子写入成功。 |
| 字段 | `WriteFailed` | 底层存储发生 I/O 或权限错误导致写入失败。 |

### `IData` {#type-gframework-game-abstractions-data-idata}

通用数据标记接口

### `IDataLocation` {#type-gframework-game-abstractions-data-idatalocation}

数据位置接口，定义了数据存储的位置信息和相关属性

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Key` | 存储键（文件路径 / redis key / db key） |
| 属性 | `Kinds` | 存储类型（Local / Remote / Database / Memory） |
| 属性 | `Metadata` | 扩展元数据（用于存储额外信息，如压缩、加密等） |
| 属性 | `Namespace` | 命名空间/分区 |

### `IDataLocationProvider` {#type-gframework-game-abstractions-data-idatalocationprovider}

定义数据位置提供者的接口，用于获取指定类型的数据位置信息

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GetLocation(Type type)` | 获取指定类型的数据位置 返回：与指定类型关联的数据位置对象 |

### `IDataRepository` {#type-gframework-game-abstractions-data-idatarepository}

定义数据仓库接口，提供异步的数据加载、保存、检查存在性和删除操作

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | 异步删除指定位置的数据 返回：返回异步操作任务 |
| 方法 | `ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | 异步检查指定位置是否存在数据 返回：返回布尔值，表示数据是否存在 |
| 方法 | `LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | 异步加载指定位置的数据 返回：返回加载的数据对象 |
| 方法 | `SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | 异步批量保存多个数据项到各自的位置 返回：返回异步操作任务 |
| 方法 | `SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | 异步保存数据到指定位置 返回：返回异步操作任务 |

### `IRepository<TKey, TValue>` {#type-gframework-game-abstractions-data-irepository-2}

定义数据仓储接口，提供键值对数据的基本操作功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Add(TKey key, TValue value)` | 添加键值对到仓储中 |
| 方法 | `Clear()` | 清空仓储中的所有数据 |
| 方法 | `Contains(TKey key)` | 检查仓储中是否包含指定的键 返回：如果包含该键则返回true，否则返回false |
| 方法 | `Get(TKey key)` | 根据键获取对应的值 返回：与指定键关联的值 |
| 方法 | `GetAll()` | 获取仓储中的所有值 返回：包含所有值的只读集合 |
| 方法 | `Remove(TKey key)` | 从仓储中移除指定键的项 |
| 方法 | `TryGet(TKey key, ref TValue value)` | 尝试根据键获取对应的值 返回：如果找到键则返回true，否则返回false |

### `ISaveRepository<TSaveData>` {#type-gframework-game-abstractions-data-isaverepository-1}

存档仓库接口，管理基于槽位的存档系统

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `DeleteAsync(int slot, CancellationToken cancellationToken)` | 删除指定槽位的存档 |
| 方法 | `ExistsAsync(int slot, CancellationToken cancellationToken)` | 检查指定槽位是否存在存档 返回：如果存档存在返回true，否则返回false |
| 方法 | `ListSlotsAsync(CancellationToken cancellationToken)` | 列出所有有效的存档槽位 返回：包含所有有效存档槽位编号的只读列表，按升序排列 |
| 方法 | `LoadAsync(int slot, CancellationToken cancellationToken)` | 加载指定槽位的存档 返回：存档数据对象，如果不存在则返回新实例 |
| 方法 | `SaveAsync(int slot, TSaveData data, CancellationToken cancellationToken)` | 保存存档到指定槽位 |

### `ISettingsDataRepository` {#type-gframework-game-abstractions-data-isettingsdatarepository}

定义设置数据仓库接口，用于管理应用程序设置数据的存储和检索

> 该接口继承自IDataRepository，专门用于处理配置设置相关的数据操作

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `LoadAllAsync(CancellationToken cancellationToken)` | 异步加载所有设置项 返回：返回一个包含所有设置键值对的字典，其中键为设置名称，值为对应的设置数据对象 |
| 方法 | `RegisterDataType(IDataLocation location, Type type)` | 注册数据类型到类型注册表中 |

### `IVersionedData` {#type-gframework-game-abstractions-data-iversioneddata}

版本化数据接口，继承自IData接口 提供版本控制和修改时间跟踪功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `LastModified` | 获取数据最后修改的时间 返回：DateTime类型的最后修改时间戳 |
| 属性 | `Version` | 获取数据的版本号 返回：当前数据的版本号，用于标识数据的版本状态 |

## `GFramework.Game.Abstractions.Data.Events` {#ns-gframework-game-abstractions-data-events}

### `DataBatchSavedEvent` {#type-gframework-game-abstractions-data-events-databatchsavedevent}

表示数据批次保存事件的记录类型

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DataBatchSavedEvent(ICollection<ValueTuple<IDataLocation, IData>> DataList)` | 表示数据批次保存事件的记录类型 |
| 属性 | `DataList` | 包含已保存数据项的集合，实现了IData接口 |

### `DataDeletedEvent` {#type-gframework-game-abstractions-data-events-datadeletedevent}

表示数据删除事件的记录类型

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DataDeletedEvent(IDataLocation Location)` | 表示数据删除事件的记录类型 |
| 属性 | `Location` | 数据位置信息，标识被删除数据的位置 |

### `DataLoadedEvent<T>` {#type-gframework-game-abstractions-data-events-dataloadedevent-1}

表示数据加载完成事件的泛型类

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DataLoadedEvent(T Data)` | 表示数据加载完成事件的泛型类 |
| 属性 | `Data` | 加载完成的数据对象 |

### `DataSavedEvent<T>` {#type-gframework-game-abstractions-data-events-datasavedevent-1}

表示数据保存事件的记录类型

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DataSavedEvent(T Data)` | 表示数据保存事件的记录类型 |
| 属性 | `Data` | 保存的数据实例 |

## `GFramework.Game.Abstractions.Enums` {#ns-gframework-game-abstractions-enums}

### `SceneTransitionPhases` {#type-gframework-game-abstractions-enums-scenetransitionphases}

场景过渡阶段枚举，定义了场景切换过程中的不同执行阶段。 使用 Flags 特性支持组合多个阶段。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AfterChange` | 场景切换后阶段（非阻塞执行）。 用于执行场景切换后的后续操作，如播放音效、记录日志、发送统计数据等。 此阶段的处理器异步执行，不会阻塞场景切换流程。 |
| 字段 | `All` | 所有阶段的组合标志。 表示处理器适用于场景切换的所有阶段。 |
| 字段 | `Around` | 中间件阶段（阻塞执行）。 用于包裹整个场景切换过程的逻辑，如性能监控、事务管理、权限验证等。 Around 处理器在变更前后都会执行，可以控制是否继续执行变更。 |
| 字段 | `BeforeChange` | 场景切换前阶段（阻塞执行）。 用于执行需要在场景切换前完成的操作，如显示加载动画、弹出确认对话框等。 此阶段的处理器会阻塞场景切换流程，直到所有处理器执行完成。 |

### `SceneTransitionType` {#type-gframework-game-abstractions-enums-scenetransitiontype}

场景过渡类型枚举，定义了场景切换的不同操作模式。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Clear` | 清空所有已加载的场景。 卸载场景栈中的所有场景，使系统回到无场景状态。 |
| 字段 | `Pop` | 弹出当前场景并恢复下一个场景。 当前场景会被卸载，栈中的下一个场景变为活动场景。 |
| 字段 | `Push` | 压入新场景到场景栈顶部。 当前场景会被暂停，新场景成为活动场景。 |
| 字段 | `Replace` | 替换所有场景，清空整个场景栈并加载新场景。 此操作会卸载所有现有场景，然后加载指定的新场景。 |

### `StorageKinds` {#type-gframework-game-abstractions-enums-storagekinds}

存储类型枚举，用于标识不同的存储方式 此枚举使用 Flags 特性，支持位运算组合多个存储类型

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Database` | 数据库存储 |
| 字段 | `Local` | 本地文件系统存储 |
| 字段 | `Memory` | 内存存储 |
| 字段 | `None` | 无存储类型 |
| 字段 | `Remote` | 远程存储 |

## `GFramework.Game.Abstractions.Input` {#ns-gframework-game-abstractions-input}

### `IInputBindingStore` {#type-gframework-game-abstractions-input-iinputbindingstore}

定义逻辑动作绑定的查询、修改与快照导入导出契约。

> 该接口承担框架输入系统的持久化与重绑定边界。 宿主层可以把自己的原生输入系统适配到这里，上层业务则只依赖动作名和绑定描述，不直接接触宿主输入事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)` | 将作用域内动作恢复默认后应用给定的主绑定差量覆盖，同时保持非作用域动作不被破坏。 |
| 方法 | `ExportOverrides()` | 导出相对默认绑定的主键覆盖（受可选作用域限制），单键模式也保留仅移除默认次键的动作，明确清空的动作使用 InputBindingKind.Unbound。 返回：可用于重新应用差量的动作覆盖字典。 |
| 方法 | `ExportSnapshot()` | 获取所有动作的当前绑定快照。 返回：全量输入绑定快照。 |
| 方法 | `GetBindings(string actionName)` | 获取指定动作的当前绑定。 返回：动作绑定快照。 |
| 方法 | `ImportSnapshot(InputBindingSnapshot snapshot)` | 使用给定快照替换当前绑定。 |
| 方法 | `MergeSnapshot(InputBindingSnapshot snapshot)` | 非破坏性地合并给定快照中出现的动作绑定，保留快照未列出的现有动作。 |
| 方法 | `ResetAction(string actionName)` | 将指定动作恢复为默认绑定。 |
| 方法 | `ResetAll()` | 将所有动作恢复为默认绑定。 |
| 方法 | `SetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 把指定绑定设置为动作的主绑定。 |
| 方法 | `TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 尝试把指定绑定设置为动作的主绑定，并返回包含变更标志、互换动作与原绑定的结构化结果。 返回：结构化重绑结果。 |
| 事件 | `BindingsChanged` | 当任一动作绑定因写入、重绑、差量覆盖或重置而实际发生变化时触发。 |

### `IInputDeviceTracker` {#type-gframework-game-abstractions-input-iinputdevicetracker}

定义当前活跃输入设备上下文的查询入口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `CurrentDevice` | 获取当前输入设备上下文。 |

### `InputActionBinding` {#type-gframework-game-abstractions-input-inputactionbinding}

描述一个逻辑动作当前持有的绑定集合。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputActionBinding(string actionName, IReadOnlyList<InputBindingDescriptor> bindings)` | 初始化一个动作绑定快照。 |
| 属性 | `ActionName` | 获取动作名称。 |
| 属性 | `Bindings` | 获取当前绑定列表。 |

### `InputBindingDescriptor` {#type-gframework-game-abstractions-input-inputbindingdescriptor}

描述一个框架无关的动作绑定。

> 该模型是运行时输入系统与宿主适配层之间的稳定交换格式。 宿主层负责把原生输入事件转成此描述，抽象层和默认运行时只根据这些字段做查询、冲突检测和持久化。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputBindingDescriptor(InputDeviceKind deviceKind, InputBindingKind bindingKind, string code, string displayName, float? axisDirection)` | 初始化一个动作绑定描述。 |
| 属性 | `AxisDirection` | 获取轴向方向。 |
| 属性 | `BindingKind` | 获取绑定类型。 |
| 属性 | `Code` | 获取宿主无关的物理码值。 |
| 属性 | `DeviceKind` | 获取设备族。 |
| 属性 | `DisplayName` | 获取用于展示的标签。 |

### `InputBindingKind` {#type-gframework-game-abstractions-input-inputbindingkind}

描述一个逻辑绑定使用的物理输入类型。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `GamepadAxis` | 手柄轴向。 |
| 字段 | `GamepadButton` | 手柄按钮。 |
| 字段 | `Key` | 键盘按键。 |
| 字段 | `MouseButton` | 鼠标按钮。 |
| 字段 | `Unbound` | 仅用于单绑定差量的显式清空标记，不是可分配的设备输入。 |
| 字段 | `Unknown` | 未指定。 |

### `InputBindingSnapshot` {#type-gframework-game-abstractions-input-inputbindingsnapshot}

描述一组动作绑定的可持久化快照。

> 初始化一个输入绑定快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputBindingSnapshot(IReadOnlyList<InputActionBinding> actions)` | 描述一组动作绑定的可持久化快照。 |
| 属性 | `Actions` | 获取动作绑定集合。 |

### `InputDeviceContext` {#type-gframework-game-abstractions-input-inputdevicecontext}

描述当前活跃输入设备上下文。

> 初始化一个输入设备上下文。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputDeviceContext(InputDeviceKind deviceKind, int? deviceIndex, string deviceName)` | 描述当前活跃输入设备上下文。 |
| 属性 | `DeviceIndex` | 获取当前设备索引。 |
| 属性 | `DeviceKind` | 获取当前设备族。 |
| 属性 | `DeviceName` | 获取宿主归一化后的设备名称。 |

### `InputDeviceKind` {#type-gframework-game-abstractions-input-inputdevicekind}

描述框架级输入设备族。

> 该枚举用于跨宿主共享“当前输入来自哪一类设备”的语义。 它故意避免暴露 Godot、Unity 或平台 SDK 的原生事件类型，确保上层业务只依赖稳定的设备族判断。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Gamepad` | 游戏手柄输入。 |
| 字段 | `KeyboardMouse` | 键盘与鼠标输入。 |
| 字段 | `Touch` | 触摸输入。 |
| 字段 | `Unknown` | 未识别或尚未产生任何输入。 |

### `InputRebindOptions` {#type-gframework-game-abstractions-input-inputrebindoptions}

配置输入重绑作用域与保留键过滤策略，避免误修改或误交换引擎内置动作与保留快捷键。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `AllowedActions` | 获取允许被重绑、参与冲突互换以及导出/应用差量覆盖的动作白名单。 为 `null` 时表示存储中的所有动作均可参与重绑。 |
| 属性 | `AllowedDeviceKinds` | 获取允许参与重绑的输入设备类型白名单；为 `null` 或空时允许所有设备类型。 |
| 属性 | `IsReserved` | 获取用于判定绑定是否属于保留键（如 Escape 或单独修饰键）的谓词。 当谓词返回 `true` 时，重绑与差量导入将拒绝该绑定且不修改当前状态。 |
| 属性 | `ReservedBindings` | 获取静态禁止重绑或覆盖的保留按键绑定集合（如系统返回键或调试热键）。 与 `InputRebindOptions.IsReserved` 共同生效，命中任一条件即拒绝修改。 |
| 属性 | `SingleBindingPerAction` | 重绑和应用覆盖时仅保留一个主绑定。默认保留次绑定；不修改原始快照或未参与的动作。 |

### `InputRebindResult` {#type-gframework-game-abstractions-input-inputrebindresult}

描述一次主绑定重绑尝试的结构化结果，便于设置界面提示冲突互换或拒绝原因。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputRebindResult(bool Changed, string ActionName, string SwappedActionName, InputBindingDescriptor PreviousBinding, InputBindingDescriptor NewBinding)` | 描述一次主绑定重绑尝试的结构化结果，便于设置界面提示冲突互换或拒绝原因。 |
| 属性 | `ActionName` | 目标逻辑动作名称。 |
| 属性 | `Changed` | 是否实际修改了绑定状态。 |
| 属性 | `NewBinding` | 请求设置的新主绑定。 |
| 属性 | `PreviousBinding` | 操作前目标动作的主绑定（若不存在则为 `null`）。 |
| 属性 | `SwappedActionName` | 当发生冲突并完成互换时为被交换的动作名称；当 `swapIfTaken` 为 `false` 而被占用拒绝时为占用该绑定的动作名称；否则为 `null`。 |

### `IUiInputActionMap` {#type-gframework-game-abstractions-input-iuiinputactionmap}

定义逻辑动作名到 UI 语义动作的映射规则。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `TryMap(string actionName, ref UiInputAction action)` | 尝试把逻辑动作映射为 UI 语义动作。 返回：如果映射成功则返回 `true`。 |

### `IUiInputDispatcher` {#type-gframework-game-abstractions-input-iuiinputdispatcher}

Maps logical action names to the standalone UI service without native engine event dependencies.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `DispatchAsync(string actionName, CancellationToken cancellationToken)` | Dispatches a logical action through the same asynchronous queue used for UI navigation. 返回：Whether a visible UI captured the mapped action. |

## `GFramework.Game.Abstractions.Modding` {#ns-gframework-game-abstractions-modding}

### `IGameMod` {#type-gframework-game-abstractions-modding-igamemod}

A trusted process-lifetime game extension, initialized and stopped on the host dispatcher.

> Instances are created once after approval. Initialize and Start must await their work; Stop must release business activity even when Initialize failed partway. Changing the mod set requires restart.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `InitializeAsync(IGameModContext context, CancellationToken cancellationToken)` | Registers game extensions without entering gameplay. |
| 方法 | `StartAsync(CancellationToken cancellationToken)` | Starts an initialized mod after native resources and the content catalog are ready. |
| 方法 | `StopAsync(CancellationToken cancellationToken)` | Stops activity before tracked resources are released; called even after partial initialization. |

### `IGameModContext` {#type-gframework-game-abstractions-modding-igamemodcontext}

Per-mod host capabilities and reverse-order resource ownership; this is not a security sandbox.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Dispatcher` | Gets the dispatcher for operations that touch the native host. |
| 属性 | `GameId` | Gets the game identity used to namespace integration state. |
| 属性 | `Logger` | Gets a logger categorized with the mod identity. |
| 属性 | `Package` | Gets the exact approved package snapshot. |
| 属性 | `Services` | Gets host-selected services, with per-mod services preceding shared services. |
| 方法 | `Own(IDisposable resource)` | Transfers a disposable resource to this mod scope for reverse-order cleanup. |
| 方法 | `OwnAsync(IAsyncDisposable resource)` | Transfers an asynchronously disposable resource to the mod scope. |
| 方法 | `OwnRegistration(IDisposable registration)` | Tracks an existing framework event subscription without creating a second event mechanism. |

### `IGameModExtension` {#type-gframework-game-abstractions-modding-igamemodextension}

An optional host adapter that contributes shared contract assemblies and per-mod services.

> The host owns this adapter; each created scope is disposed before the native host detaches.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Capability` | Gets the canonical capability name accepted by code manifests. |
| 属性 | `SharedAssemblies` | Gets assemblies that must share host type identity instead of loading private mod copies. |
| 方法 | `CreateScope(IGameModContext context)` | Creates one scope; constructors must not patch or otherwise start the mod. 返回：A scope whose services are visible only to this mod. |

### `IGameModServiceScope` {#type-gframework-game-abstractions-modding-igamemodservicescope}

One optional extension's mod-local services, disposed after the mod stops.

## `GFramework.Game.Abstractions.Routing` {#ns-gframework-game-abstractions-routing}

### `IRoute` {#type-gframework-game-abstractions-routing-iroute}

路由项接口,表示可路由的对象

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Key` | 路由键值,用于唯一标识路由项 |

### `IRouteContext` {#type-gframework-game-abstractions-routing-iroutecontext}

路由上下文接口,表示路由进入时的参数

> 这是一个标记接口,用于类型约束。 具体的路由上下文类型应该实现此接口。

### `IRouteGuard<TRoute>` {#type-gframework-game-abstractions-routing-irouteguard-1}

路由守卫接口,用于控制路由的进入和离开

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `CanInterrupt` | 是否可以中断后续守卫的执行 |
| 属性 | `Priority` | 守卫优先级,数值越小优先级越高 |
| 方法 | `CanEnterAsync(string routeKey, IRouteContext context, CancellationToken cancellationToken)` | 检查是否可以进入指定路由 返回：如果允许进入返回 true,否则返回 false |
| 方法 | `CanLeaveAsync(string routeKey, CancellationToken cancellationToken)` | 检查是否可以离开指定路由 返回：如果允许离开返回 true,否则返回 false |

## `GFramework.Game.Abstractions.Runtime` {#ns-gframework-game-abstractions-runtime}

### `IGameDispatcher` {#type-gframework-game-abstractions-runtime-igamedispatcher}

Runs a complete asynchronous game operation on its owning host context.

> The caller retains ownership until the returned task completes. Cancellation must not abandon a started callback.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `InvokeAsync(Func<Task> callback, CancellationToken cancellationToken)` | Dispatches an operation and observes its completion, including failures. 返回：The callback's completion. |

## `GFramework.Game.Abstractions.Scene` {#ns-gframework-game-abstractions-scene}

### `IGameSceneRegistry<T>` {#type-gframework-game-abstractions-scene-igamesceneregistry-1}

游戏场景注册表接口，用于管理游戏场景的注册和查找

### `IScene` {#type-gframework-game-abstractions-scene-iscene}

场景接口，定义了场景生命周期管理的核心方法。 实现此接口的类需要处理场景从加载到卸载的完整生命周期。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `OnEnterAsync(CancellationToken cancellationToken)` | 异步处理场景正式进入逻辑。 在资源加载完成后调用，启动场景的主要运行逻辑。 返回：表示进入操作完成的ValueTask。 |
| 方法 | `OnExitAsync(CancellationToken cancellationToken)` | 异步处理场景退出逻辑。 在场景即将被替换或关闭时调用，执行清理工作。 返回：表示退出操作完成的ValueTask。 |
| 方法 | `OnLoadAsync(ISceneEnterParam param, CancellationToken cancellationToken)` | 异步加载场景所需资源。 在场景正式进入前调用，负责预加载场景所需的各类资源。 返回：表示加载操作完成的ValueTask。 |
| 方法 | `OnPauseAsync(CancellationToken cancellationToken)` | 异步处理场景暂停逻辑。 当场景被其他场景覆盖或失去焦点时调用。 返回：表示暂停操作完成的ValueTask。 |
| 方法 | `OnResumeAsync(CancellationToken cancellationToken)` | 异步处理场景恢复逻辑。 当场景重新获得焦点或从暂停状态恢复时调用。 返回：表示恢复操作完成的ValueTask。 |
| 方法 | `OnUnloadAsync(CancellationToken cancellationToken)` | 异步卸载场景资源。 在场景完全退出后调用，释放占用的内存和资源。 返回：表示卸载操作完成的ValueTask。 |

### `ISceneAroundTransitionHandler` {#type-gframework-game-abstractions-scene-iscenearoundtransitionhandler}

场景切换中间件处理器接口，支持包裹整个变更过程的逻辑。 Around 处理器在变更前后都会执行，可以控制是否继续执行变更。 适用于：性能监控、事务管理、权限验证、日志记录等横切关注点。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Priority` | 获取处理器的执行优先级。 数值越小优先级越高，越先执行（外层）。 建议范围：-1000 到 1000。 |
| 方法 | `HandleAsync(SceneTransitionEvent event, Func<Task> next, CancellationToken cancellationToken)` | 执行中间件逻辑。 返回：表示处理操作完成的异步任务。 |
| 方法 | `ShouldHandle(SceneTransitionEvent event)` | 判断处理器是否应该处理当前场景过渡事件。 返回：如果应该处理则返回 true，否则返回 false。 |

### `ISceneBehavior` {#type-gframework-game-abstractions-scene-iscenebehavior}

场景行为接口，定义了场景生命周期管理的标准方法。 实现此接口的类需要处理场景的加载、激活、暂停、恢复和卸载等核心操作。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsActive` | 获取场景是否处于活跃运行状态。 true表示场景正在前台运行，false表示场景已暂停或未激活。 |
| 属性 | `IsLoaded` | 获取场景是否已加载完成的状态。 true表示场景资源已加载，false表示未加载或正在加载中。 |
| 属性 | `IsTransitioning` | 获取场景是否正在进行切换操作。 true表示场景正在加载、卸载或过渡中，false表示场景状态稳定。 |
| 属性 | `Original` | 获取场景的原始对象。 |
| 方法 | `OnEnterAsync(CancellationToken cancellationToken)` | 异步处理场景正式进入逻辑。 在资源加载完成后调用，启动场景的主要运行逻辑。 返回：表示进入操作完成的ValueTask。 |
| 方法 | `OnExitAsync(CancellationToken cancellationToken)` | 异步处理场景退出逻辑。 在场景即将被替换或关闭时调用，执行清理工作。 返回：表示退出操作完成的ValueTask。 |
| 方法 | `OnLoadAsync(ISceneEnterParam param, CancellationToken cancellationToken)` | 异步加载场景所需资源。 在场景正式进入前调用，负责预加载场景所需的各类资源。 返回：表示加载操作完成的ValueTask。 |
| 方法 | `OnPauseAsync(CancellationToken cancellationToken)` | 异步处理场景暂停逻辑。 当场景被其他场景覆盖或失去焦点时调用。 返回：表示暂停操作完成的ValueTask。 |
| 方法 | `OnResumeAsync(CancellationToken cancellationToken)` | 异步处理场景恢复逻辑。 当场景重新获得焦点或从暂停状态恢复时调用。 返回：表示恢复操作完成的ValueTask。 |
| 方法 | `OnUnloadAsync(CancellationToken cancellationToken)` | 异步卸载场景资源。 在场景完全退出后调用，释放占用的内存和资源。 返回：表示卸载操作完成的ValueTask。 |

### `ISceneBehaviorProvider` {#type-gframework-game-abstractions-scene-iscenebehaviorprovider}

场景行为提供者接口，用于获取场景行为实例。 实现此接口的类负责创建和提供具体的场景行为对象。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `GetScene()` | 获取场景行为实例。 返回：场景行为对象，包含场景的具体实现逻辑。 |

### `ISceneEnterParam` {#type-gframework-game-abstractions-scene-isceneenterparam}

场景进入参数接口 该接口用于定义场景跳转时传递的参数数据结构

### `ISceneFactory` {#type-gframework-game-abstractions-scene-iscenefactory}

场景工厂接口，通过显式依赖创建场景。 负责根据场景键值创建对应的场景行为实例，是场景管理系统的核心工厂模式实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Create(string sceneKey)` | 根据指定的场景键值创建场景行为实例。 返回：创建的场景行为对象，如果无法创建则返回null。 |

### `ISceneLoadingProgress` {#type-gframework-game-abstractions-scene-isceneloadingprogress}

场景加载进度接口，用于跟踪和报告场景资源的加载状态。 实现此接口的类可以提供场景加载的实时进度信息。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsCompleted` | 获取加载是否已完成的状态。 true 表示场景资源已全部加载完成，false 表示仍在加载中。 |
| 属性 | `Message` | 获取当前加载阶段的描述信息。 例如："加载纹理资源"、"初始化场景对象"等。 如果没有具体信息则返回 null。 |
| 属性 | `Progress` | 获取当前加载进度，范围为 0.0 到 1.0。 0.0 表示刚开始加载，1.0 表示加载完成。 |
| 属性 | `SceneKey` | 获取正在加载的场景的唯一标识符。 |

### `ISceneRoot` {#type-gframework-game-abstractions-scene-isceneroot}

场景根接口，定义了场景树容器的基本操作。 职责单一：管理场景节点的添加和移除。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `AddScene(ISceneBehavior scene)` | 向场景树添加场景节点。 此方法仅负责将场景添加到场景树中，不涉及场景的加载逻辑。 |
| 方法 | `RemoveScene(ISceneBehavior scene)` | 从场景树移除场景节点。 此方法仅负责从场景树中移除场景，不涉及场景的卸载逻辑。 |

### `ISceneRouteGuard` {#type-gframework-game-abstractions-scene-iscenerouteguard}

场景路由守卫接口，用于在场景切换前进行权限检查和条件验证。 实现此接口可以拦截场景的进入和离开操作。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CanEnterAsync(string sceneKey, ISceneEnterParam param, CancellationToken cancellationToken)` | 异步检查是否允许进入指定场景。 返回：如果允许进入则返回 true，否则返回 false。 |
| 方法 | `CanLeaveAsync(string sceneKey, CancellationToken cancellationToken)` | 异步检查是否允许离开指定场景。 该成员显式细化了通用路由守卫的离开检查，使场景守卫在 API 文档中保持场景语义。 返回：如果允许离开则返回 true，否则返回 false。 |

### `ISceneRouter` {#type-gframework-game-abstractions-scene-iscenerouter}

Owns guarded scene navigation independently of an architecture or engine. The host supplies scene construction, root attachment and dispatch; dispose before releasing the host.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Current` | Gets the current scene, or null for an empty stack. |
| 属性 | `CurrentKey` | Gets the current scene identifier. |
| 属性 | `IsTransitioning` | Gets whether a transition is currently executing. |
| 属性 | `Stack` | Gets a bottom-to-top snapshot of the scene stack. |
| 方法 | `ClearAsync(CancellationToken cancellationToken)` | Clears the stack after all leave guards accept. 返回：The completed transition outcome. |
| 方法 | `Contains(string sceneKey)` | Checks whether an identifier exists in the current stack. 返回：Whether the scene is present. |
| 方法 | `PopAsync(CancellationToken cancellationToken)` | Closes the top scene and resumes the previous one. 返回：The completed transition outcome. |
| 方法 | `PushAsync(string sceneKey, ISceneEnterParam param, CancellationToken cancellationToken)` | Pushes a scene while retaining the previous stack. 返回：The completed transition outcome. |
| 方法 | `ReplaceAsync(string sceneKey, ISceneEnterParam param, CancellationToken cancellationToken)` | Prepares a scene before clearing the previous stack. 返回：The completed transition outcome. |
| 方法 | `StopAsync()` | Closes admission, joins navigation and cleans every scene without user guards. 返回：The shared stop task, including any cleanup errors. |

### `ISceneTransitionCoordinator` {#type-gframework-game-abstractions-scene-iscenetransitioncoordinator}

协调跨层切换操作（如同时清理或替换 UI、切换 BGM 与替换游戏场景）， 在单一串行转场帷幕内原子执行，并支持在冒烟或无头模式下零延时直通。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsTransitioning` | 获取一个值，指示当前是否有协调转场正在执行。 |
| 方法 | `RunAsync(Func<CancellationToken, Task> transitionAction, bool skipAnimation, CancellationToken cancellationToken)` | 在可选的闭幕/开幕帷幕包裹下串行执行一次跨层切换动作。 返回：切换与开幕全部完成后的异步任务。 |
| 方法 | `RunAsync<TResult>(Func<CancellationToken, Task<TResult>> transitionAction, bool skipAnimation, CancellationToken cancellationToken)` | 在可选的闭幕/开幕帷幕包裹下串行执行一次带返回值的跨层切换动作。 返回：核心切换动作的返回值。 |
| 方法 | `StopAsync()` | 立即关闭新转场准入，向当前进行中的转场发送停机取消信号并等待其完整收尾（包含已闭幕帷幕的开幕恢复）。 返回：所有停止调用共享的同一完成任务。 |

### `ISceneTransitionCurtain` {#type-gframework-game-abstractions-scene-iscenetransitioncurtain}

定义跨层场景转场期间由宿主表现层驱动的帷幕动画（如淡入淡出或着色器扫掠）契约。

> `ISceneTransitionCurtain.CloseAsync(CancellationToken)` 在实际切换动作前遮盖画面；若其在中途失败，实现方应负责自行复位局部遮罩状态。 一旦 `ISceneTransitionCurtain.CloseAsync(CancellationToken)` 成功返回，协调器保证无论核心切换动作成功或失败都会调用 `ISceneTransitionCurtain.OpenAsync(CancellationToken)` 揭幕。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CloseAsync(CancellationToken cancellationToken)` | 执行闭幕动画以遮盖当前画面并阻断输入。 返回：闭幕完成后的异步任务。 |
| 方法 | `OpenAsync(CancellationToken cancellationToken)` | 执行开幕动画以显露切换后的画面并恢复输入。 返回：开幕完成后的异步任务。 |

### `ISceneTransitionHandler` {#type-gframework-game-abstractions-scene-iscenetransitionhandler}

场景过渡处理器接口，定义了场景切换过程中的扩展点。 实现此接口可以在场景切换的不同阶段执行自定义逻辑。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Phases` | 获取处理器适用的场景过渡阶段。 可以使用 Flags 组合多个阶段（如 BeforeChange \| AfterChange）。 |
| 属性 | `Priority` | 获取处理器的执行优先级。 数值越小优先级越高，越先执行。 建议范围：-1000 到 1000。 |
| 方法 | `HandleAsync(SceneTransitionEvent event, CancellationToken cancellationToken)` | 异步处理场景过渡事件。 返回：表示处理操作完成的异步任务。 |
| 方法 | `ShouldHandle(SceneTransitionEvent event, SceneTransitionPhases phases)` | 判断处理器是否应该处理当前场景过渡事件。 返回：如果应该处理则返回 true，否则返回 false。 |

### `SceneOperationResult` {#type-gframework-game-abstractions-scene-sceneoperationresult}

Describes the observable outcome of a completed scene operation.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Applied` | The requested transition changed the scene stack. |
| 字段 | `NoOp` | The requested stack state already existed. |
| 字段 | `Rejected` | A guard refused the transition; the scene stack was retained. |

### `SceneTransitionEvent` {#type-gframework-game-abstractions-scene-scenetransitionevent}

场景过渡事件，封装了场景切换过程中的上下文信息。 提供了场景切换的元数据和自定义上下文数据的存储能力。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `EnterParam` | 获取或初始化场景进入参数。 包含传递给新场景的初始化数据或上下文信息。 |
| 属性 | `FromSceneKey` | 获取或初始化源场景的唯一标识符。 表示切换前的场景，如果是首次加载场景则为 null。 |
| 属性 | `ToSceneKey` | 获取或初始化目标场景的唯一标识符。 表示切换后的场景，如果是清空操作则为 null。 |
| 属性 | `TransitionType` | 获取或初始化场景过渡类型。 指示当前执行的是哪种场景切换操作（Push/Pop/Replace/Clear）。 |
| 方法 | `Get<T>(string key, T defaultValue)` | 从上下文中获取指定键的值。 返回：上下文中存储的值，如果键不存在则返回默认值。 |
| 方法 | `Has(string key)` | 检查上下文中是否存在指定的键。 返回：如果键存在则返回 true，否则返回 false。 |
| 方法 | `Remove(string key)` | 从上下文中移除指定的键。 返回：如果键存在并成功移除则返回 true，否则返回 false。 |
| 方法 | `Set<T>(string key, T value)` | 设置上下文中指定键的值。 |
| 方法 | `TryGet<T>(string key, ref T value)` | 尝试从上下文中获取指定键的值。 返回：如果键存在且类型匹配则返回 true，否则返回 false。 |

### `SceneTransitionHandlerOptions` {#type-gframework-game-abstractions-scene-scenetransitionhandleroptions}

场景过渡处理器选项，定义了处理器执行时的配置参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SceneTransitionHandlerOptions(int TimeoutMs, bool ContinueOnError)` | 场景过渡处理器选项，定义了处理器执行时的配置参数。 |
| 属性 | `ContinueOnError` | 当处理器执行失败时是否继续执行后续处理器。 true 表示即使当前处理器失败，管道仍会继续执行后续处理器。 false 表示当前处理器失败时，管道会立即停止并抛出异常。 |
| 属性 | `TimeoutMs` | 处理器执行的超时时间（毫秒）。 设置为 0 表示无超时限制。 如果处理器执行超过此时间，将触发超时异常。 |

## `GFramework.Game.Abstractions.Setting` {#ns-gframework-game-abstractions-setting}

### `IApplyAbleSettings` {#type-gframework-game-abstractions-setting-iapplyablesettings}

定义可应用设置的接口，继承自ISettingsSection

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ApplyAsync(CancellationToken cancellationToken)` | 异步应用当前设置到目标系统中。 返回：表示应用流程完成的任务。 对于仅执行同步引擎调用的实现，可以返回已完成任务。 |

### `IResetApplyAbleSettings` {#type-gframework-game-abstractions-setting-iresetapplyablesettings}

定义一个可重置且可应用设置的接口 该接口继承自IResettable和IApplyAbleSettings接口，组合了重置功能和应用设置功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Data` | 获取设置数据对象 返回：ISettingsData类型的设置数据 |
| 属性 | `DataType` | 获取数据类型信息 返回：表示数据类型的Type对象 |

### `IResettable` {#type-gframework-game-abstractions-setting-iresettable}

可重置设置接口，继承自ISettingsSection接口 提供将设置重置为默认值的功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Reset()` | 重置设置为默认值 |

### `ISettingsChangedEvent` {#type-gframework-game-abstractions-setting-isettingschangedevent}

设置变更事件基类 定义了设置变更事件的基本结构和属性

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ChangedAt` | 获取变更发生的时间 |
| 属性 | `Settings` | 获取变更的设置实例 |
| 属性 | `SettingsType` | 获取变更的设置类型 |

### `ISettingsData` {#type-gframework-game-abstractions-setting-isettingsdata}

定义游戏设置数据的接口 该接口继承自IData和IResettable接口，提供数据管理和重置功能

### `ISettingsMigration` {#type-gframework-game-abstractions-setting-isettingsmigration}

定义设置数据迁移接口，用于处理不同版本设置数据之间的转换

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `FromVersion` | 获取源版本号（迁移前的版本） |
| 属性 | `SettingsType` | 获取要迁移的设置类型 |
| 属性 | `ToVersion` | 获取目标版本号（迁移后的版本） |
| 方法 | `Migrate(ISettingsSection oldData)` | 执行设置数据迁移操作 返回：迁移后的新版设置数据 |

### `ISettingsModel` {#type-gframework-game-abstractions-setting-isettingsmodel}

设置模型接口： - 管理 Settings Data 的生命周期 - 管理并编排 Settings Applicator - 管理 Settings Migration

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsInitialized` | 获取一个布尔值，指示当前对象是否已初始化。 返回：如果对象已初始化，则返回 true；否则返回 false。 |
| 方法 | `AllApplicators()` | 获取所有设置应用器 返回：所有设置应用器的集合 |
| 方法 | `AllData()` | 获取所有已创建的设置数据 返回：所有已创建的设置数据集合 |
| 方法 | `ApplyAllAsync(CancellationToken cancellationToken)` | 应用所有设置 返回：异步操作任务 |
| 方法 | `FlushAsync(CancellationToken cancellationToken)` | 等待当前进行中的合并保存循环完成；若存在尚未持久化的待写修订（例如上次写入失败后），则立即发起一次写入并等待完成。 返回：所有已请求设置修订均已落盘后完成的任务。 |
| 方法 | `GetApplicator<T>()` | 获取指定类型的设置应用器 返回：设置应用器实例，如果不存在则返回null |
| 方法 | `GetData<T>()` | 获取指定类型的设置数据（唯一实例） 返回：指定类型的设置数据实例 |
| 方法 | `InitializeAsync(CancellationToken cancellationToken)` | 初始化所有设置数据（加载 + 迁移） 返回：异步操作任务 |
| 方法 | `RegisterApplicator<T>(T applicator)` | 注册设置应用器 返回：当前设置模型实例，支持链式调用 |
| 方法 | `RegisterMigration(ISettingsMigration migration)` | 注册设置迁移器 返回：当前设置模型实例，支持链式调用 |
| 方法 | `RequestSaveAsync(CancellationToken cancellationToken)` | 请求以合并写盘方式保存所有设置数据。 返回：在至少覆盖本次请求修订的写入完成后完成的任务。 |
| 方法 | `Reset<T>()` | 重置指定类型的设置 |
| 方法 | `ResetAll()` | 重置所有设置数据与应用器 |
| 方法 | `SaveAllAsync(CancellationToken cancellationToken)` | 保存所有设置数据 返回：异步操作任务 |

### `ISettingsSection` {#type-gframework-game-abstractions-setting-isettingssection}

表示游戏设置的一个配置节接口 该接口定义了设置配置节的基本契约，用于管理游戏中的各种配置选项

### `ISettingsSystem` {#type-gframework-game-abstractions-setting-isettingssystem}

定义设置系统的接口，提供应用各种设置的方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ApplyAllAsync(CancellationToken cancellationToken)` | 应用所有可应用的设置 返回：表示异步操作的任务 |
| 方法 | `ApplyAsync<T>(CancellationToken cancellationToken)` | 应用指定类型的设置（泛型版本） 返回：表示异步操作的任务 |
| 方法 | `FlushAsync(CancellationToken cancellationToken)` | 冲刷并等待所有已请求的合并设置写入完成。 返回：表示冲刷完成的异步任务。 |
| 方法 | `RequestSaveAsync(CancellationToken cancellationToken)` | 请求以合并写盘方式保存所有设置。 返回：表示本次请求对应的合并保存周期完成的任务。 |
| 方法 | `ResetAllAsync(CancellationToken cancellationToken)` | 重置所有设置 返回：表示异步操作的任务 |
| 方法 | `ResetAsync<T>(CancellationToken cancellationToken)` | 重置指定类型的设置数据，并重新应用所有关联到该数据类型的已注册应用器。 返回：表示异步操作的任务。 |
| 方法 | `SaveAllAsync(CancellationToken cancellationToken)` | 保存所有设置 返回：表示异步操作的任务 |

## `GFramework.Game.Abstractions.Setting.Data` {#ns-gframework-game-abstractions-setting-data}

### `AccessibilitySettings` {#type-gframework-game-abstractions-setting-data-accessibilitysettings}

通用的无障碍与视觉舒适度设置数据节（覆盖减少动态、减少闪光、震屏倍率、界面缩放、高对比度与字号档位等跨游戏共享偏好）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `EnableTypewriterText` | 获取或设置是否启用逐字打字机揭示效果（默认 `true`）。 |
| 属性 | `HighContrast` | 获取或设置是否启用高对比度色觉辅助模式。 |
| 属性 | `LastModified` | 继承自基类或接口文档。 |
| 属性 | `ReducedFlash` | 获取或设置是否减弱高亮闪烁与受击闪白特效。 |
| 属性 | `ReducedMotion` | 获取或设置是否启用全局减少动态模式（禁用或跳过非必要 UI 补间与立绘动态）。 |
| 属性 | `ScreenShakeScale` | 获取或设置屏幕震动强度倍率（范围 `[0, 1]`，默认 `1.0f`）。 |
| 属性 | `ShowDamageNumbers` | 获取或设置是否显示世界空间飘字数值（默认 `true`）。 |
| 属性 | `TextScaleIndex` | 获取或设置全局文字缩放档位索引（非负整数，默认 `0`）。 |
| 属性 | `UiScale` | 获取或设置全局界面缩放倍率（范围 `[0.75, 1.5]`，默认 `1.0f`）。 |
| 属性 | `Version` | 继承自基类或接口文档。 |
| 方法 | `LoadFrom(ISettingsData)` | 继承自基类或接口文档。 |
| 方法 | `Reset()` | 继承自基类或接口文档。 |

### `AudioSettings` {#type-gframework-game-abstractions-setting-data-audiosettings}

音频设置类，用于管理游戏中的音频配置

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `AmbientVolume` | 获取或设置环境底噪总线线性音量，默认值为 `1.0f`。 |
| 属性 | `BgmVolume` | 获取或设置背景音乐音量，控制BGM的播放音量 |
| 属性 | `LastModified` | 获取或设置设置数据最后修改的时间 |
| 属性 | `MasterMuted` | 获取或设置全局主总线是否手动静音，默认值为 `false`。 |
| 属性 | `MasterVolume` | 获取或设置主音量，控制所有音频的总体音量 |
| 属性 | `MuteWhenUnfocused` | 获取或设置宿主窗口失去焦点时是否自动静音主总线，默认值为 `false`。 |
| 属性 | `SfxVolume` | 获取或设置音效音量，控制SFX的播放音量 |
| 属性 | `UiVolume` | 获取或设置界面交互音效总线线性音量，默认值为 `1.0f`。 |
| 属性 | `Version` | 获取或设置设置数据的版本号 |
| 方法 | `LoadFrom(ISettingsData source)` | 从指定的数据源加载音频设置 |
| 方法 | `Reset()` | 重置音频设置为默认值 |

### `GraphicsSettings` {#type-gframework-game-abstractions-setting-data-graphicssettings}

图形设置类，用于管理游戏的图形相关配置

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Fullscreen` | 获取或设置是否启用全屏模式。 |
| 属性 | `LastModified` | 获取或设置设置数据最后修改的时间 |
| 属性 | `MaxFps` | 获取或设置可选的最大帧率上限；为 `null` 时表示不修改引擎帧率上限，`0` 表示不限制。 |
| 属性 | `ResolutionHeight` | 获取或设置屏幕分辨率高度 |
| 属性 | `ResolutionWidth` | 获取或设置屏幕分辨率宽度 |
| 属性 | `Version` | 获取或设置设置数据的版本号 |
| 属性 | `VSync` | 获取或设置可选的垂直同步开关；为 `null` 时表示不修改当前引擎垂直同步状态。 |
| 属性 | `WindowMode` | 获取或设置窗口显示模式。 |
| 方法 | `LoadFrom(ISettingsData source)` | 从指定的数据源加载图形设置 |
| 方法 | `Reset()` | 重置图形设置为默认值 |

### `InputBindingsSettings` {#type-gframework-game-abstractions-setting-data-inputbindingssettings}

输入键位差量覆盖设置数据，用于将玩家自定义的快捷键覆盖接入统一设置模型持久化。

> 该类型实现 `ICloneable`，确保在后台异步保存设置时向仓储提供独立的深拷贝字典快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `LastModified` | 获取或设置设置数据最后修改时间。 |
| 属性 | `Overrides` | 获取或设置动作名称到自定义主绑定描述的差量覆盖字典。 |
| 属性 | `Version` | 获取或设置设置数据的版本号。 |
| 方法 | `Clone()` | 创建脱离当前实例字典引用的独立快照副本。 返回：新的 `InputBindingsSettings` 副本。 |
| 方法 | `LoadFrom(ISettingsData source)` | 从指定设置数据源复制键位覆盖与版本元数据。 |
| 方法 | `Reset()` | 清空所有自定义键位覆盖，恢复为默认键位状态。 |

### `LocalizationSettings` {#type-gframework-game-abstractions-setting-data-localizationsettings}

本地化设置类，用于管理游戏的语言本地化配置 实现了ISettingsData接口提供设置数据功能，实现IVersioned接口提供版本控制功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Language` | 获取或设置当前使用的语言 |
| 属性 | `LastModified` | 获取或设置设置数据最后修改的时间 |
| 属性 | `Version` | 获取或设置设置数据的版本号 |
| 方法 | `LoadFrom(ISettingsData source)` | 从指定的数据源加载本地化设置 |
| 方法 | `Reset()` | 重置本地化设置到默认状态 将Language属性恢复为默认的"简体中文"值 |

### `WindowDisplayMode` {#type-gframework-game-abstractions-setting-data-windowdisplaymode}

定义引擎无关的窗口显示模式。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `BorderlessFullscreen` | 无边框全屏模式（在 Godot 4 中对应原生 `DisplayServer.WindowMode.Fullscreen`）。 |
| 字段 | `ExclusiveFullscreen` | 独占全屏模式（在 Godot 4 中对应原生 `DisplayServer.WindowMode.ExclusiveFullscreen`）。 |
| 字段 | `Windowed` | 常规窗口模式。 |

## `GFramework.Game.Abstractions.Storage` {#ns-gframework-game-abstractions-storage}

### `IExclusiveSnapshotStorage` {#type-gframework-game-abstractions-storage-iexclusivesnapshotstorage}

可选的原子排他创建快照能力：在目标键尚不存在时一次性创建文档，若目标已存在则原子拒绝且不覆写现有内容。

> 该接口独立于 `IStorageBackup`，避免破坏仅实现快照读写的自定义或测试存储； 物理文件存储应借助操作系统级 `FileMode.CreateNew` 语义消除跨进程首次建档竞态窗口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | 仅当指定存储键尚不存在时，原子写入快照字节内容。 返回：目标原先不存在且创建成功时返回 `true`；目标已存在时返回 `false`（不修改原内容）。 |

### `IFileStorage` {#type-gframework-game-abstractions-storage-ifilestorage}

文件存储接口，定义了文件存储操作的契约 继承自IStorage接口，提供专门针对文件的存储功能

### `IScopedStorage` {#type-gframework-game-abstractions-storage-iscopedstorage}

表示作用域存储接口，继承自基础存储接口

### `IStorageBackup` {#type-gframework-game-abstractions-storage-istoragebackup}

Optional lossless snapshot capability. Ordinary `IStorage` implementers need not implement it; content recovery requires it before invoking any destructive game repair hook. Implementations serialize access with their normal per-key lock and atomically replace destination files.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `DeserializeSnapshot<T>(StorageSnapshot snapshot)` | Interprets the captured bytes with this storage's configured serializer. 返回：A new object, never an in-memory active game instance. |
| 方法 | `ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | Captures the complete serialized file without interpreting or migrating it. 返回：An immutable snapshot and fingerprint. |
| 方法 | `WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Atomically writes the exact snapshot bytes to another storage key. 返回：Completion after the replacement has finished. |

### `StorageSnapshot` {#type-gframework-game-abstractions-storage-storagesnapshot}

Owns an immutable copy of a serialized file, including fields unknown to a game DTO. Used for recovery approval fingerprints and lossless backups rather than reserializing old data.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StorageSnapshot(byte[] bytes)` | Copies bytes so later caller mutation cannot change an approved snapshot. |
| 属性 | `Fingerprint` | Gets the SHA-256 fingerprint of the original file bytes. |
| 方法 | `ReadText()` | Decodes serialized text using the same BOM detection as ordinary file storage reads. 返回：Serialized text, without changing the original backup bytes. |
| 方法 | `ToArray()` | Returns a copy suitable for an atomic raw-file write. 返回：Original bytes, with independent ownership. |

## `GFramework.Game.Abstractions.UI` {#ns-gframework-game-abstractions-ui}

### `DialogResult<TResult>` {#type-gframework-game-abstractions-ui-dialogresult-1}

Describes the business outcome of a closed dialog.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DialogResult(bool Accepted, TResult Value)` | Describes the business outcome of a closed dialog. |
| 属性 | `Accepted` | Whether the view submitted a business result. |
| 属性 | `Value` | Submitted value; inspect Accepted before using it. |

### `IUiActionTarget` {#type-gframework-game-abstractions-ui-iuiactiontarget}

Optional semantic input handler on a view lease.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `HandleActionAsync(UiInputAction action, CancellationToken cancellationToken)` | Handles an action after the service has selected its eligible owner. 返回：Whether business logic handled the action. Unhandled captured actions remain consumed. |

### `IUiGuard` {#type-gframework-game-abstractions-ui-iuiguard}

Optional admission and leave policy, evaluated before any destructive state change.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CanCloseAsync(UiViewSnapshot view, CancellationToken cancellationToken)` | Checks whether closing the current instance is allowed. 返回：Whether to continue closing. |
| 方法 | `CanOpenAsync(string routeKey, CancellationToken cancellationToken)` | Checks whether opening the route is allowed. 返回：Whether to continue opening. |

### `IUiHost` {#type-gframework-game-abstractions-ui-iuihost}

Owns native mounting, ordering, and focus while the service owns view lifetimes.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Attach(IUiView view, int layer, long order)` | Mounts a hidden view, or reorders a view already attached to this host without remounting its lifecycle. Higher layers and then higher order values are in front. Singleton-window reuse calls this method again. |
| 方法 | `CaptureFocus()` | Captures an opaque focus bookmark for restoration after a modal closes. 返回：Bookmark owned by the host, or null if no focus exists. |
| 方法 | `Detach(IUiView view)` | Detaches a view without disposing its lease. |
| 方法 | `Focus(IUiView view)` | Moves focus to a newly active view using the host's native navigation rules. |
| 方法 | `RestoreFocus(object bookmark)` | Restores a previously captured bookmark if its native target remains valid. |

### `IUiOptionsAwareView` {#type-gframework-game-abstractions-ui-iuioptionsawareview}

可选视图契约：由原生视图租约实现，用于在挂载前接收经 `UiOpenOptions` 或弹性呈现合并后的生效路由策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ApplyEffectiveOptions(UiRouteOptions options)` | 在视图挂载到宿主前写入本次打开实例的生效策略。 |

### `IUiService` {#type-gframework-game-abstractions-ui-iuiservice}

Owns UI state, guarded navigation, window order and cleanup independently of an engine or Architecture. Mutations are serialized; lifecycle callbacks must not await another operation on this service.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Snapshot` | Gets an immutable copy of committed state and operation diagnostics. |
| 方法 | `BackAsync(CancellationToken cancellationToken)` | Closes the top back-enabled window, then the top back-enabled page when no window exists. 返回：Back outcome. |
| 方法 | `ClearAsync(CancellationToken cancellationToken)` | Closes every view only if all leave guards accept. 返回：Clear outcome. |
| 方法 | `CloseAsync(UiInstanceHandle handle, CancellationToken cancellationToken)` | Closes one owned instance after its leave guards accept. 返回：Close outcome after cleanup. |
| 方法 | `DispatchActionAsync(UiInputAction action, CancellationToken cancellationToken)` | Dispatches to the highest eligible capturing view, using normal back behavior for unhandled Cancel. 返回：Whether any view captured the action. |
| 方法 | `PushAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | Pushes a page, hiding the previous page while retaining its navigation history. 返回：Operation outcome and page identity. |
| 方法 | `ReplaceAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | Prepares a page, then replaces page history; independent windows remain open. 返回：Operation outcome and page identity. |
| 方法 | `ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | Shows an independent window, reusing the current instance unless multiple instances are enabled. 返回：Operation outcome and window identity. |
| 方法 | `ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, UiOpenOptions openOptions, CancellationToken cancellationToken)` | Shows an independent window with optional per-open presentation overrides (layer, modality, pause, back behavior). 返回：Operation outcome and window identity. |
| 方法 | `ShowDialogAsync<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route, TArgs args, CancellationToken cancellationToken)` | Shows a dialog and waits outside the mutation queue until it closes. 返回：Accepted business value or a dismissed result. |
| 方法 | `StopAsync()` | Closes admission, joins accepted work, then cleans all instances without guards. Repeated calls share one result. 返回：Completion of cleanup. |

### `IUiView` {#type-gframework-game-abstractions-ui-iuiview}

An owned native view lease. The service calls lifecycle methods on the host dispatcher and disposes the lease once. Implementations release partial native state if their factory throws before returning the lease.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsAlive` | Gets whether the underlying view remains valid. |
| 方法 | `CloseAsync(CancellationToken cancellationToken)` | Stops business subscriptions before detachment and disposal; must tolerate partial opening. 返回：Business cleanup completion. |
| 方法 | `OpenAsync(CancellationToken cancellationToken)` | Prepares a mounted, hidden view before state is committed. 返回：Preparation completion. |
| 方法 | `SetActive(bool active)` | Changes interaction eligibility independently of visibility and gameplay pause. |
| 方法 | `SetVisible(bool visible)` | Changes native visibility without implicitly activating the view. |

### `UiDialogContext<TResult>` {#type-gframework-game-abstractions-ui-uidialogcontext-1}

Allows a dialog view to submit one typed result through its owning service.

> Creates a typed dialog context.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiDialogContext(UiInstanceHandle handle, Func<CancellationToken, Task<UiOperationResult>> close, Func<TResult, CancellationToken, Task<UiOperationResult>> complete)` | Allows a dialog view to submit one typed result through its owning service. |
| 方法 | `CompleteAsync(TResult result, CancellationToken cancellationToken)` | Closes this dialog with a business result, completing its waiter after cleanup. 返回：Close outcome. |

### `UiDialogRoute<TArgs, TResult>` {#type-gframework-game-abstractions-ui-uidialogroute-2}

A window route whose accepted result is delivered after its view has been cleaned up.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiDialogRoute(string key, UiRouteOptions options)` | Creates a dialog definition. Dialogs must use window presentation. |

### `UiDialogRoute<TResult>` {#type-gframework-game-abstractions-ui-uidialogroute-1}

A dialog route that opens without caller arguments and yields a typed business result.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiDialogRoute(string key, UiRouteOptions options)` | A dialog route that opens without caller arguments and yields a typed business result. |

### `UiInputAction` {#type-gframework-game-abstractions-ui-uiinputaction}

定义框架级 UI 语义动作。 这些动作由输入层映射后交给 UI 路由统一仲裁，避免页面直接依赖具体按键或设备事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Cancel` | 取消、返回或关闭当前 UI。 |
| 字段 | `Confirm` | 确认当前 UI 操作。 |
| 字段 | `None` | 未指定动作。 |

### `UiInputActionMask` {#type-gframework-game-abstractions-ui-uiinputactionmask}

以位标记形式声明 UI 页面要捕获的语义动作集合。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Cancel` | 捕获取消动作。 |
| 字段 | `Confirm` | 捕获确认动作。 |
| 字段 | `None` | 不捕获任何动作。 |

### `UiInstanceHandle` {#type-gframework-game-abstractions-ui-uiinstancehandle}

Identifies an instance within the service that owns its entire lifecycle.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiInstanceHandle(Guid ServiceId, long InstanceId)` | Identifies an instance within the service that owns its entire lifecycle. |
| 属性 | `InstanceId` | Monotonic identifier within that service. |
| 属性 | `ServiceId` | Identity of the owning service, preventing cross-host operations. |

### `UiNoArgs` {#type-gframework-game-abstractions-ui-uinoargs}

表示无参 UI 路由与对话框路由的空参数标记值类型，替代调用方手写的哑元类型（如 `int`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Value` | 获取无参路由使用的默认空参数实例。 |

### `UiOpenOptions` {#type-gframework-game-abstractions-ui-uiopenoptions}

单次打开 UI 路由时的可选表现策略覆盖，允许在不重复注册路由的前提下动态调整模态、层级、暂停与返回行为。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `AllowBack` | 获取可选的默认返回键关闭策略覆盖值；为 `null` 时沿用路由默认配置。 |
| 属性 | `Layer` | 获取可选的视觉层级覆盖值；为 `null` 时沿用路由默认配置。 |
| 属性 | `Modal` | 获取可选的模态覆盖值；为 `null` 时沿用路由默认配置。 |
| 属性 | `PauseWhileVisible` | 获取可选的可见期间暂停策略覆盖值；为 `null` 时沿用路由默认配置。 |

### `UiOperationResult` {#type-gframework-game-abstractions-ui-uioperationresult}

Reports an operation's outcome and the affected instance when applicable.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiOperationResult(UiOperationStatus Status, UiInstanceHandle? Handle)` | Reports an operation's outcome and the affected instance when applicable. |
| 属性 | `Handle` | Affected instance, if one exists. |
| 属性 | `Status` | Committed, refused, or unchanged outcome. |

### `UiOperationStatus` {#type-gframework-game-abstractions-ui-uioperationstatus}

Describes a successfully evaluated operation, separate from failures and cancellation.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Applied` | The requested state change was committed. |
| 字段 | `NoOp` | The requested state already exists or the target is no longer open. |
| 字段 | `Rejected` | A guard refused the request without changing state. |

### `UiRoute` {#type-gframework-game-abstractions-ui-uiroute}

Identifies a registered page or window that opens without caller arguments.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiRoute(string key, UiRouteOptions options)` | Identifies a registered page or window that opens without caller arguments. |

### `UiRoute<TArgs>` {#type-gframework-game-abstractions-ui-uiroute-1}

Identifies a registered view and its strongly typed opening arguments.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiRoute(string key, UiRouteOptions options)` | Creates a stable route definition to register and reuse at call sites. |
| 属性 | `Key` | Gets the stable registration identifier. |
| 属性 | `Options` | Gets immutable presentation and interaction policy. |

### `UiRouteKind` {#type-gframework-game-abstractions-ui-uiroutekind}

Determines whether a route participates in page navigation or is an independent window.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Page` | A page in navigation history; only the top page is visible. |
| 字段 | `Window` | An independent view, such as a HUD, popup, or notification. |

### `UiRouteOptions` {#type-gframework-game-abstractions-ui-uirouteoptions}

Declares a route's presentation and interaction policy once, independently of its native view. Higher layers appear above lower layers; newer instances win within a layer. Visual order does not imply modality.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `AllowBack` | Gets whether the default back operation may close this view. |
| 属性 | `AllowFlexiblePresentation` | Gets whether this route may be opened either as a `UiRouteKind.Page` (via Push/Replace) or as an independent `UiRouteKind.Window` (via Show) without registering duplicate routes. |
| 属性 | `AllowMultiple` | Gets whether a window route may have multiple instances. Page pushes always create history entries. |
| 属性 | `BlocksWorldActionInput` | Gets whether visible instances prevent gameplay action input. |
| 属性 | `BlocksWorldPointerInput` | Gets whether visible instances prevent gameplay pointer input. |
| 属性 | `CapturedActions` | Gets semantic actions captured by this route. Cancel defaults to normal back behavior. |
| 属性 | `ContinueProcessingWhenPaused` | Gets whether the native view should continue processing while gameplay is paused. |
| 属性 | `Kind` | Gets whether the route is a page or an independent window. |
| 属性 | `Layer` | Gets the visual layer; higher values appear above lower values. |
| 属性 | `Modal` | Gets whether lower visible views lose interaction while this view is open. |
| 属性 | `PauseGroup` | Gets the group affected by the optional pause request. |
| 属性 | `PauseWhileVisible` | Gets whether visibility owns a pause request, released when hidden or closed. |

### `UiServiceExtensions` {#type-gframework-game-abstractions-ui-uiserviceextensions}

为 `IUiService` 提供无参 `UiRoute` 与 `UiDialogRoute<T>` 导航扩展方法。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `PushAsync(IUiService service, UiRoute route, CancellationToken cancellationToken)` | 压入一个无参页面，隐藏上一页面并保留其导航历史。 返回：操作结果与实例句柄。 |
| 方法 | `ReplaceAsync(IUiService service, UiRoute route, CancellationToken cancellationToken)` | 准备无参页面并替换当前页面历史，保持独立窗口打开。 返回：操作结果与实例句柄。 |
| 方法 | `ShowAsync(IUiService service, UiRoute route, CancellationToken cancellationToken)` | 显示一个无参独立窗口。 返回：操作结果与实例句柄。 |
| 方法 | `ShowAsync(IUiService service, UiRoute route, UiOpenOptions openOptions, CancellationToken cancellationToken)` | 使用可选单次表现覆盖显示一个无参独立窗口（支持开启弹性呈现的路由）。 返回：操作结果与实例句柄。 |
| 方法 | `ShowDialogAsync<TResult>(IUiService service, UiDialogRoute<TResult> route, CancellationToken cancellationToken)` | 显示一个无参对话框并在变更队列之外等待其关闭结果。 返回：对话框确认值或取消结果。 |

### `UiSnapshot` {#type-gframework-game-abstractions-ui-uisnapshot}

A stable copy of committed UI state, safe to inspect without accessing native objects.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiSnapshot(IReadOnlyList<UiViewSnapshot> Views, bool IsBusy, bool IsStopping)` | A stable copy of committed UI state, safe to inspect without accessing native objects. |
| 属性 | `BlocksWorldActionInput` | Gets whether visible UI blocks gameplay action input. |
| 属性 | `BlocksWorldPointerInput` | Gets whether visible UI blocks gameplay pointer input. |
| 属性 | `IsBusy` | Whether a queued operation is currently executing. |
| 属性 | `IsStopping` | Whether admission is closed. |
| 属性 | `Views` | Views in mounting order, copied when state changes. |

### `UiViewContext` {#type-gframework-game-abstractions-ui-uiviewcontext}

Gives a view instance explicit access to its own close operation without global service resolution.

> Creates a context connected to the owning service.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiViewContext(UiInstanceHandle handle, Func<CancellationToken, Task<UiOperationResult>> close)` | Gives a view instance explicit access to its own close operation without global service resolution. |
| 属性 | `Handle` | Gets the view instance identity. |
| 方法 | `CloseAsync(CancellationToken cancellationToken)` | Requests normal guarded closure from an event callback, outside lifecycle callbacks. 返回：Close outcome after cleanup. |

### `UiViewSnapshot` {#type-gframework-game-abstractions-ui-uiviewsnapshot}

An immutable, engine-independent description of one tracked view.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiViewSnapshot(UiInstanceHandle Handle, string RouteKey, UiRouteOptions Options, bool Visible, bool Active)` | An immutable, engine-independent description of one tracked view. |
| 属性 | `Active` | Current committed interaction eligibility. |
| 属性 | `Handle` | Owning service and instance identity. |
| 属性 | `Options` | Immutable route policies. |
| 属性 | `RouteKey` | Registered route key. |
| 属性 | `Visible` | Current committed visibility. |

## `System.Runtime.CompilerServices` {#ns-system-runtime-compilerservices}

### `IsExternalInit` {#type-system-runtime-compilerservices-isexternalinit}

提供一个占位符类型，用于支持 C# 9.0 的 init 访问器功能。 该类型在 .NET 5.0 及更高版本中已内置，因此仅在较低版本的 .NET 中定义。
