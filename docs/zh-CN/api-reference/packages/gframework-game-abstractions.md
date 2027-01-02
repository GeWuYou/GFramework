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
| 目标框架 | `net10.0` |
| 命名空间数 | 16 |
| 已记录类型数 | 124 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-game-abstractions)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Game.Abstractions.Asset`](#ns-gframework-game-abstractions-asset) | 1 |
| [`GFramework.Game.Abstractions.Audio`](#ns-gframework-game-abstractions-audio) | 2 |
| [`GFramework.Game.Abstractions.Config`](#ns-gframework-game-abstractions-config) | 7 |
| [`GFramework.Game.Abstractions.Content`](#ns-gframework-game-abstractions-content) | 13 |
| [`GFramework.Game.Abstractions.Data`](#ns-gframework-game-abstractions-data) | 14 |
| [`GFramework.Game.Abstractions.Data.Events`](#ns-gframework-game-abstractions-data-events) | 4 |
| [`GFramework.Game.Abstractions.Enums`](#ns-gframework-game-abstractions-enums) | 3 |
| [`GFramework.Game.Abstractions.Input`](#ns-gframework-game-abstractions-input) | 12 |
| [`GFramework.Game.Abstractions.Modding`](#ns-gframework-game-abstractions-modding) | 4 |
| [`GFramework.Game.Abstractions.Routing`](#ns-gframework-game-abstractions-routing) | 3 |
| [`GFramework.Game.Abstractions.Runtime`](#ns-gframework-game-abstractions-runtime) | 1 |
| [`GFramework.Game.Abstractions.Scene`](#ns-gframework-game-abstractions-scene) | 17 |
| [`GFramework.Game.Abstractions.Setting`](#ns-gframework-game-abstractions-setting) | 8 |
| [`GFramework.Game.Abstractions.Setting.Data`](#ns-gframework-game-abstractions-setting-data) | 7 |
| [`GFramework.Game.Abstractions.Storage`](#ns-gframework-game-abstractions-storage) | 2 |
| [`GFramework.Game.Abstractions.UI`](#ns-gframework-game-abstractions-ui) | 26 |

## `GFramework.Game.Abstractions.Asset` {#ns-gframework-game-abstractions-asset}

### `IAssetRegistry<T>` {#type-gframework-game-abstractions-asset-iassetregistry-1}

`public interface IAssetRegistry<T>`

资源注册表接口，用于管理指定类型T的资源注册和查找

## `GFramework.Game.Abstractions.Audio` {#ns-gframework-game-abstractions-audio}

### `AudioCueOptions` {#type-gframework-game-abstractions-audio-audiocueoptions}

`public sealed class AudioCueOptions`

引擎无关的音效播放覆写选项，用于在不依赖具体引擎类型的前提下从领域或玩法层传递声道组、限流、增益与声像参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioCueOptions()` | — |
| 属性 | `float GainDb { get; set; }` | 获取或设置附加分贝增益偏移（dB），默认 `0f`。 |
| 属性 | `float Pan { get; set; }` | 获取或设置可选立体声声像位置（`-1` 最左，`0` 居中，`+1` 最右），默认 `0f`。 |
| 属性 | `float PitchScaleBias { get; set; }` | 获取或设置附加加性音高倍率偏移（例如 `+0.15f` 表示在基准 `1.0` 音高上额外提升 15%），默认 `0f`。 |
| 属性 | `float? PitchJitter { get; set; }` | 获取或设置音高对称抖动幅度覆写；为空时使用清单默认值。 |
| 属性 | `float? VolumeJitterDb { get; set; }` | 获取或设置分贝增益对称抖动幅度覆写；为空时使用清单默认值。 |
| 属性 | `int? MaxConcurrentSameCue { get; set; }` | 获取或设置同一音效在同声道组内的最大并发上限覆写；为空时使用清单默认值。 |
| 属性 | `int? Priority { get; set; }` | 获取或设置抢占优先级覆写；为空时使用音效清单或默认优先级。 |
| 属性 | `string? BusOverride { get; set; }` | 获取或设置音频总线覆写；为空时使用清单或声道组默认总线。 |
| 属性 | `string? VoiceGroup { get; set; }` | 获取或设置目标声道组名称；为空时使用服务端或音效清单的默认声道组。 |
| 属性 | `ulong? MinIntervalMsec { get; set; }` | 获取或设置同一音效的最小限流间隔覆写（毫秒）；为空时使用清单默认值。 |

### `IAudioCuePlayer` {#type-gframework-game-abstractions-audio-iaudiocueplayer}

`public interface IAudioCuePlayer`

引擎无关的全局音频播放契约：供纯托管业务与模拟层按语义化标识触发音效、背景音乐与环境底噪， 而无需直接依赖特定引擎音频节点实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsMuted { get; }` | 获取当前主音频总线是否处于静音状态。 |
| 方法 | `bool HasSfx(string cueId)` | 检查指定语义标识的音效是否已注册到当前音频库。 返回：已注册时返回 `true`。 |
| 方法 | `bool PlaySfx(string cueId, AudioCueOptions? options)` | 播放一条指定标识的音效，并按需应用单次播放覆写选项。 返回：成功通过限流并准入播放时返回 `true`。 |
| 方法 | `void SetAmbient(string? trackId, float targetGainDb)` | 平滑切换到目标环境底噪音轨；传入 `null` 或未注册标识时淡出静音。 |
| 方法 | `void SetBgm(string? trackId, float targetGainDb, float? fadeSeconds)` | 平滑切换到目标背景音乐音轨；传入 `null` 或未注册标识时淡出静音。 |
| 方法 | `void SetMuted(bool muted)` | 设置全局主总线静音状态。 |

## `GFramework.Game.Abstractions.Config` {#ns-gframework-game-abstractions-config}

### `ConfigLoadDiagnostic` {#type-gframework-game-abstractions-config-configloaddiagnostic}

`public sealed class ConfigLoadDiagnostic`

表示一次配置加载失败的结构化诊断信息。 该模型旨在为日志、测试断言、编辑器联动和热重载失败回调提供稳定字段， 避免调用方只能依赖异常消息文本做脆弱解析。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ConfigLoadDiagnostic(ConfigLoadFailureKind failureKind, string tableName, string? configDirectoryPath, string? yamlPath, string? schemaPath, string? displayPath, string? referencedTableName, string? rawValue, string? detail)` | 初始化一个配置加载诊断对象。 |
| 属性 | `ConfigLoadFailureKind FailureKind { get; }` | 获取失败类别。 |
| 属性 | `string TableName { get; }` | 获取所属配置表名称。 |
| 属性 | `string? ConfigDirectoryPath { get; }` | 获取配置目录绝对路径。 |
| 属性 | `string? Detail { get; }` | 获取补充细节。 当失败上下文无法拆成更多稳定字段时，该值用于保留关键说明。 |
| 属性 | `string? DisplayPath { get; }` | 获取便于展示的字段路径。 对于根级失败或文件级失败，该值可能为空。 |
| 属性 | `string? RawValue { get; }` | 获取与失败相关的原始值。 该字段通常用于 enum 违规、跨表引用缺失或类型转换失败等场景。 |
| 属性 | `string? ReferencedTableName { get; }` | 获取跨表引用目标表名称。 |
| 属性 | `string? SchemaPath { get; }` | 获取触发失败的 schema 文件绝对路径。 |
| 属性 | `string? YamlPath { get; }` | 获取触发失败的 YAML 文件绝对路径。 |

### `ConfigLoadException` {#type-gframework-game-abstractions-config-configloadexception}

`public sealed class ConfigLoadException`

表示配置加载流程中的结构化失败。 该异常保留原有异常链，同时通过 `ConfigLoadException.Diagnostic` 暴露稳定字段， 便于上层在不解析消息文本的情况下识别失败表、文件和字段位置。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ConfigLoadException(ConfigLoadDiagnostic diagnostic, string message, Exception? innerException)` | 初始化一个配置加载异常。 |
| 属性 | `ConfigLoadDiagnostic Diagnostic { get; }` | 获取结构化诊断信息。 |

### `ConfigLoadFailureKind` {#type-gframework-game-abstractions-config-configloadfailurekind}

`public enum ConfigLoadFailureKind`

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

`public interface IConfigLoader`

定义配置加载器契约。 具体实现负责从文件系统、资源包或其他配置源加载文本配置，并将解析结果注册到配置注册表。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task LoadAsync(IConfigRegistry registry, CancellationToken cancellationToken)` | 执行配置加载并将结果写入注册表。 实现应在同一次加载过程中保证注册结果的一致性，避免只加载部分配置后就暴露给运行时消费。 返回：表示异步加载流程的任务。 |

### `IConfigRegistry` {#type-gframework-game-abstractions-config-iconfigregistry}

`public interface IConfigRegistry`

定义配置注册表契约，用于统一保存和解析按名称注册的配置表。 注册表是运行时配置系统的入口，负责在加载阶段收集配置表，并在消费阶段提供类型安全查询。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `int Count { get; }` | 获取当前已注册配置表数量。 |
| 方法 | `bool HasTable(string name)` | 检查指定名称的配置表是否存在。 返回：存在时返回 `true`，否则返回 `false`。 |
| 方法 | `bool RemoveTable(string name)` | 移除指定名称的配置表。 返回：移除成功时返回 `true`，否则返回 `false`。 |
| 方法 | `bool TryGetTable(string name, out IConfigTable? table)` | 尝试获取指定名称的原始配置表。 该入口用于跨表校验或诊断场景，以便在不知道泛型参数时仍能访问表元数据。 返回：找到配置表时返回 `true`，否则返回 `false`。 |
| 方法 | `bool TryGetTable<TKey, TValue>(string name, out IConfigTable<TKey, TValue>? table)` | 尝试获取指定名称的配置表。 当名称存在但类型不匹配时返回 `false`，避免消费端将类型错误误判为加载成功。 返回：找到且类型匹配时返回 `true`，否则返回 `false`。 |
| 方法 | `IConfigTable<TKey, TValue> GetTable<TKey, TValue>(string name)` | 获取指定名称的配置表。 返回：匹配的强类型配置表实例。 |
| 方法 | `IReadOnlyCollection<string> GetTableNames()` | 获取所有已注册配置表名称。 返回：配置表名称集合。 |
| 方法 | `void Clear()` | 清空所有已注册配置表。 |
| 方法 | `void RegisterTable<TKey, TValue>(string name, IConfigTable<TKey, TValue> table)` | 注册指定名称的配置表。 若名称已存在，则替换旧表，以便开发期热重载使用同一入口刷新配置。 |

### `IConfigTable` {#type-gframework-game-abstractions-config-iconfigtable}

`public interface IConfigTable`

定义配置表的非泛型公共契约，用于在注册表中保存异构配置表实例。 该接口只暴露运行时发现和诊断所需的元数据，不提供具体类型访问能力。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `int Count { get; }` | 获取当前配置表中的条目数量。 |
| 属性 | `Type KeyType { get; }` | 获取配置表主键类型。 |
| 属性 | `Type ValueType { get; }` | 获取配置项值类型。 |
| 方法 | `bool ContainsKey(object? key)` | — |

### `IConfigTable<TKey, TValue>` {#type-gframework-game-abstractions-config-iconfigtable-2}

`public interface IConfigTable<TKey, TValue>`

定义强类型只读配置表契约。 运行时配置表应通过主键执行只读查询，而不是暴露可变集合接口， 以保持配置数据在加载完成后的稳定性和可预测性。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool ContainsKey(TKey key)` | 检查指定主键是否存在。 返回：主键存在时返回 `true`，否则返回 `false`。 |
| 方法 | `bool TryGet(TKey key, out TValue? value)` | 尝试获取指定主键的配置项。 返回：找到配置项时返回 `true`，否则返回 `false`。 |
| 方法 | `IReadOnlyCollection<TValue> All()` | 获取配置表中的所有配置项快照。 返回：只读配置项集合。 |
| 方法 | `TValue Get(TKey key)` | 获取指定主键的配置项。 返回：找到的配置项。 |

## `GFramework.Game.Abstractions.Content` {#ns-gframework-game-abstractions-content}

### `ContentCodeEntrypoint` {#type-gframework-game-abstractions-content-contentcodeentrypoint}

`public sealed class ContentCodeEntrypoint`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentCodeEntrypoint()` | — |
| 属性 | `ContentVersionRange ApiVersions { get; init; }` | — |
| 属性 | `IReadOnlyList<string> RequiredCapabilities { get; init; }` | — |
| 属性 | `string AssemblyPath { get; init; }` | — |
| 属性 | `string EntryType { get; init; }` | — |

### `ContentHostCompatibility` {#type-gframework-game-abstractions-content-contenthostcompatibility}

`public sealed class ContentHostCompatibility`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentHostCompatibility()` | — |
| 属性 | `string BasePackId { get; init; }` | — |
| 属性 | `string ContentApiVersion { get; init; }` | — |
| 属性 | `string GameId { get; init; }` | — |
| 属性 | `string GameVersion { get; init; }` | — |
| 属性 | `string? CodeApiVersion { get; init; }` | — |

### `ContentId` {#type-gframework-game-abstractions-content-contentid}

`public readonly struct ContentId`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentId(string value)` | — |
| 属性 | `string LocalId { get; }` | — |
| 属性 | `string PackId { get; }` | — |
| 方法 | `bool IsCanonicalSegment(string? value)` | — |
| 方法 | `string ToString()` | 继承自基类或接口文档。 |

### `ContentLoadDiagnostic` {#type-gframework-game-abstractions-content-contentloaddiagnostic}

`public sealed class ContentLoadDiagnostic`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentLoadDiagnostic()` | — |
| 属性 | `string Code { get; init; }` | — |
| 属性 | `string Detail { get; init; }` | — |
| 属性 | `string? ContentId { get; init; }` | — |
| 属性 | `string? FieldPath { get; init; }` | — |
| 属性 | `string? FilePath { get; init; }` | — |
| 属性 | `string? PackId { get; init; }` | — |
| 属性 | `string? PackVersion { get; init; }` | — |
| 属性 | `string? RelatedPackId { get; init; }` | — |
| 属性 | `string? TableName { get; init; }` | — |

### `ContentLoadException` {#type-gframework-game-abstractions-content-contentloadexception}

`public sealed class ContentLoadException`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentLoadException(ContentLoadDiagnostic diagnostic, Exception? innerException)` | — |
| 属性 | `ContentLoadDiagnostic Diagnostic { get; }` | — |

### `ContentPackDependency` {#type-gframework-game-abstractions-content-contentpackdependency}

`public sealed class ContentPackDependency`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentPackDependency()` | — |
| 属性 | `bool Optional { get; init; }` | — |
| 属性 | `ContentVersionRange Versions { get; init; }` | — |
| 属性 | `string Id { get; init; }` | — |

### `ContentPackManifest` {#type-gframework-game-abstractions-content-contentpackmanifest}

`public sealed class ContentPackManifest`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentPackManifest()` | — |
| 属性 | `ContentCodeEntrypoint? Code { get; init; }` | — |
| 属性 | `ContentVersionRange ContentApiVersions { get; init; }` | — |
| 属性 | `ContentVersionRange GameVersions { get; init; }` | — |
| 属性 | `ContentVersionRange? SaveCompatibleVersions { get; init; }` | — |
| 属性 | `int FormatVersion { get; init; }` | — |
| 属性 | `IReadOnlyList<ContentPackDependency> Dependencies { get; init; }` | — |
| 属性 | `IReadOnlyList<string> ContentFiles { get; init; }` | — |
| 属性 | `IReadOnlyList<string> IncompatiblePackages { get; init; }` | — |
| 属性 | `IReadOnlyList<string> ResourcePacks { get; init; }` | — |
| 属性 | `string GameId { get; init; }` | — |
| 属性 | `string Id { get; init; }` | — |
| 属性 | `string Name { get; init; }` | — |
| 属性 | `string Version { get; init; }` | — |

### `ContentPackProfile` {#type-gframework-game-abstractions-content-contentpackprofile}

`public sealed class ContentPackProfile`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentPackProfile()` | — |
| 属性 | `IReadOnlyList<string> EnabledPackages { get; init; }` | — |
| 属性 | `IReadOnlyList<string> LoadOrder { get; init; }` | — |

### `ContentPackStamp` {#type-gframework-game-abstractions-content-contentpackstamp}

`public sealed class ContentPackStamp`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentPackStamp(string Id, string Version, string Fingerprint)` | — |
| 属性 | `string Fingerprint { get; init; }` | — |
| 属性 | `string Id { get; init; }` | — |
| 属性 | `string Version { get; init; }` | — |

### `ContentReference` {#type-gframework-game-abstractions-content-contentreference}

`public sealed class ContentReference`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentReference(string TableName, ContentId Id)` | — |
| 属性 | `ContentId Id { get; init; }` | — |
| 属性 | `string TableName { get; init; }` | — |

### `ContentSnapshot` {#type-gframework-game-abstractions-content-contentsnapshot}

`public sealed class ContentSnapshot`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentSnapshot(IReadOnlyList<ContentPackStamp> packs)` | — |
| 属性 | `IReadOnlyList<ContentPackStamp> Packs { get; }` | — |

### `ContentSource` {#type-gframework-game-abstractions-content-contentsource}

`public sealed class ContentSource`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentSource(string PackId, string PackVersion, string FilePath, int OperationIndex)` | — |
| 属性 | `int OperationIndex { get; init; }` | — |
| 属性 | `string FilePath { get; init; }` | — |
| 属性 | `string PackId { get; init; }` | — |
| 属性 | `string PackVersion { get; init; }` | — |

### `ContentVersionRange` {#type-gframework-game-abstractions-content-contentversionrange}

`public sealed class ContentVersionRange`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentVersionRange()` | — |
| 属性 | `string? MaximumExclusive { get; init; }` | — |
| 属性 | `string? MinimumInclusive { get; init; }` | — |

## `GFramework.Game.Abstractions.Data` {#ns-gframework-game-abstractions-data}

### `DataRepositoryOptions` {#type-gframework-game-abstractions-data-datarepositoryoptions}

`public class DataRepositoryOptions`

数据仓库配置选项。

> 该选项描述的是仓库层的公开行为契约，而不是某一种固定的落盘格式。 因此不同实现可以分别使用“每项单文件”或“统一聚合文件”存储，只要对外遵守同一套备份与事件语义： `DataRepositoryOptions.AutoBackup` 在覆盖已有持久化数据前保留上一份可恢复快照。对于聚合型仓库，备份粒度是整个统一文件。; `DataRepositoryOptions.EnableEvents` 仅控制公开仓库操作产生的事件；内部缓存预热、迁移回写或批量保存中的子步骤不会额外发出单项事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DataRepositoryOptions()` | — |
| 属性 | `bool AutoBackup { get; set; }` | 获取或设置是否在覆盖已有持久化数据前自动创建备份。 |
| 属性 | `bool EnableEvents { get; set; }` | 获取或设置是否启用仓库层加载、保存、删除与批量保存事件。 |
| 属性 | `bool LatchReadOnlyOnCorruptLoad { get; set; }` | 获取或设置在统一设置文件（含备份）全部损坏或读取失败时，是否自动锁存只读降级模式（默认 `false`）。 |
| 属性 | `string BasePath { get; set; }` | 获取或设置仓库使用的基础存储路径。 |

### `DocumentDeleteResult` {#type-gframework-game-abstractions-data-documentdeleteresult}

`public sealed class DocumentDeleteResult`

表示单文件版本化文档删除操作的结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DocumentDeleteResult(bool Succeeded, Exception? Error)` | 表示单文件版本化文档删除操作的结果。 |
| 属性 | `bool Conflict { get; init; }` | 获取一个值，指示守卫删除是否因外部并发修改或目标已被提前移除而触发指纹冲突。 |
| 属性 | `bool Succeeded { get; init; }` | 是否成功删除（非守卫删除时目标本就不存在也视为成功）。 |
| 属性 | `Exception? Error { get; init; }` | 删除失败时的底层 I/O 或权限异常。 |

### `DocumentLoadResult<T>` {#type-gframework-game-abstractions-data-documentloadresult-1}

`public sealed class DocumentLoadResult<T>`

表示单文件版本化文档的完整加载结果，包含状态、业务对象、文件指纹与错误信息。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DocumentLoadResult(DocumentLoadStatus Status, T? Value, string? Fingerprint, string? Message, Exception? Error)` | 表示单文件版本化文档的完整加载结果，包含状态、业务对象、文件指纹与错误信息。 |
| 属性 | `bool CanWriteWithoutConfirmation { get; }` | 获取一个值，指示当前状态是否允许直接写入而无需用户确认覆盖受损或旧版文件。 |
| 属性 | `bool IsValid { get; }` | 获取一个值，指示文档是否加载且解析成功。 |
| 属性 | `bool RequiresRecoveryConfirmation { get; }` | 获取一个值，指示当前文件是否已被保留并需要用户确认后才能重建覆盖。 |
| 属性 | `DocumentLoadStatus Status { get; init; }` | 加载状态。 |
| 属性 | `Exception? Error { get; init; }` | 可选的原始异常。 |
| 属性 | `string? Fingerprint { get; init; }` | 成功读取文件字节时的 SHA-256 指纹，可用于乐观锁确认覆写。 |
| 属性 | `string? Message { get; init; }` | 可选的诊断或提示信息。 |
| 属性 | `T? Value { get; init; }` | 成功加载时的业务对象；其他状态下为默认值。 |

### `DocumentLoadStatus` {#type-gframework-game-abstractions-data-documentloadstatus}

`public enum DocumentLoadStatus`

表示单文件版本化文档的加载状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Corrupt` | 文件已成功读取，但内容为空、语法损坏或违反业务结构约束，需保留原文件等待恢复或确认重建。 |
| 字段 | `IncompatibleVersion` | 文件已成功读取，但声明的模式版本与当前运行期不兼容，需保留原文件等待恢复或确认重建。 |
| 字段 | `Missing` | 目标文件或父目录不存在，可直接创建新文档。 |
| 字段 | `ReadFailed` | 由于底层 I/O 或权限错误未能读取文件字节。 |
| 字段 | `Valid` | 文件读取与反序列化成功，且版本有效。 |

### `DocumentParseResult` {#type-gframework-game-abstractions-data-documentparseresult}

`public static class DocumentParseResult`

提供用于构造 `DocumentParseResult<T>` 的静态工厂方法，支持隐式泛型类型推断。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `DocumentParseResult<T> Corrupt<T>(string? message, Exception? error)` | 创建文档内容损坏的解析结果。 返回：状态为 `DocumentLoadStatus.Corrupt` 的解析结果。 |
| 方法 | `DocumentParseResult<T> IncompatibleVersion<T>(string? message, Exception? error)` | 创建版本不兼容的解析结果。 返回：状态为 `DocumentLoadStatus.IncompatibleVersion` 的解析结果。 |
| 方法 | `DocumentParseResult<T> Valid<T>(T value)` | 创建解析成功的结果。 返回：状态为 `DocumentLoadStatus.Valid` 的解析结果。 |

### `DocumentParseResult<T>` {#type-gframework-game-abstractions-data-documentparseresult-1}

`public sealed class DocumentParseResult<T>`

表示调用方反序列化委托对单文件文档原始文本的解析结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DocumentParseResult(DocumentLoadStatus Status, T? Value, string? Message, Exception? Error)` | 表示调用方反序列化委托对单文件文档原始文本的解析结果。 |
| 属性 | `DocumentLoadStatus Status { get; init; }` | 解析状态，仅允许 `DocumentLoadStatus.Valid`、`DocumentLoadStatus.IncompatibleVersion` 或 `DocumentLoadStatus.Corrupt`。 |
| 属性 | `Exception? Error { get; init; }` | 可选的原始解析异常。 |
| 属性 | `string? Message { get; init; }` | 可选的诊断或用户提示消息。 |
| 属性 | `T? Value { get; init; }` | 当状态为 `DocumentLoadStatus.Valid` 时解析得到的对象。 |

### `DocumentSaveResult` {#type-gframework-game-abstractions-data-documentsaveresult}

`public sealed class DocumentSaveResult`

表示单文件版本化文档保存的结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DocumentSaveResult(DocumentSaveStatus Status, string? Fingerprint, Exception? Error)` | 表示单文件版本化文档保存的结果。 |
| 属性 | `bool Succeeded { get; }` | 获取一个值，指示保存是否成功完成。 |
| 属性 | `DocumentSaveStatus Status { get; init; }` | 保存结果状态。 |
| 属性 | `Exception? Error { get; init; }` | 写入失败时的底层异常。 |
| 属性 | `string? Fingerprint { get; init; }` | 保存成功时为新写入字节的 SHA-256 指纹；发生 `DocumentSaveStatus.Conflict` 且目标仍存在时为当前磁盘指纹。 |

### `DocumentSaveStatus` {#type-gframework-game-abstractions-data-documentsavestatus}

`public enum DocumentSaveStatus`

表示单文件版本化文档保存操作的结果状态。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Conflict` | 乐观锁指纹校验失败：目标文件在确认期间被外部修改或删除，未执行覆盖。 |
| 字段 | `Saved` | 文档已原子写入成功。 |
| 字段 | `WriteFailed` | 底层存储发生 I/O 或权限错误导致写入失败。 |

### `IData` {#type-gframework-game-abstractions-data-idata}

`public interface IData`

通用数据标记接口

### `IDataLocation` {#type-gframework-game-abstractions-data-idatalocation}

`public interface IDataLocation`

数据位置接口，定义了数据存储的位置信息和相关属性

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IReadOnlyDictionary<string, string>? Metadata { get; }` | 扩展元数据（用于存储额外信息，如压缩、加密等） |
| 属性 | `StorageKinds Kinds { get; }` | 存储类型（Local / Remote / Database / Memory） |
| 属性 | `string Key { get; }` | 存储键（文件路径 / redis key / db key） |
| 属性 | `string? Namespace { get; }` | 命名空间/分区 |

### `IDataLocationProvider` {#type-gframework-game-abstractions-data-idatalocationprovider}

`public interface IDataLocationProvider`

定义数据位置提供者的接口，用于获取指定类型的数据位置信息

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IDataLocation GetLocation(Type type)` | 获取指定类型的数据位置 返回：与指定类型关联的数据位置对象 |

### `IRepository<TKey, TValue>` {#type-gframework-game-abstractions-data-irepository-2}

`public interface IRepository<TKey, TValue>`

定义数据仓储接口，提供键值对数据的基本操作功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool Contains(TKey key)` | 检查仓储中是否包含指定的键 返回：如果包含该键则返回true，否则返回false |
| 方法 | `bool TryGet(TKey key, out TValue value)` | 尝试根据键获取对应的值 返回：如果找到键则返回true，否则返回false |
| 方法 | `IReadOnlyCollection<TValue> GetAll()` | 获取仓储中的所有值 返回：包含所有值的只读集合 |
| 方法 | `TValue Get(TKey key)` | 根据键获取对应的值 返回：与指定键关联的值 |
| 方法 | `void Add(TKey key, TValue value)` | 添加键值对到仓储中 |
| 方法 | `void Clear()` | 清空仓储中的所有数据 |
| 方法 | `void Remove(TKey key)` | 从仓储中移除指定键的项 |

### `ISettingsDataRepository` {#type-gframework-game-abstractions-data-isettingsdatarepository}

`public interface ISettingsDataRepository`

定义设置数据仓库接口，用于管理应用程序设置数据的异步加载、保存、删除与类型注册。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken)` | 异步删除指定位置的设置数据。 返回：表示异步删除完成的任务。 |
| 方法 | `Task SaveAllAsync(IEnumerable<ValueTuple<IDataLocation, IData>> dataList, CancellationToken cancellationToken)` | 异步批量保存多个设置数据项。 返回：表示异步批量保存完成的任务。 |
| 方法 | `Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken)` | 异步保存指定位置的设置数据。 返回：表示异步保存完成的任务。 |
| 方法 | `Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken)` | 异步检查指定位置是否存在设置数据。 返回：如果存在则返回 `true`，否则返回 `false`。 |
| 方法 | `Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken)` | 异步加载所有已注册类型的设置项。 返回：包含所有已加载设置键值对的字典。 |
| 方法 | `Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken)` | 异步加载指定位置的设置数据。 返回：加载的设置数据对象；不存在时返回默认新实例。 |
| 方法 | `void RegisterDataType(IDataLocation location, Type type)` | 将指定设置位置与运行时数据类型注册到仓库类型映射表中。 |

### `IVersionedData` {#type-gframework-game-abstractions-data-iversioneddata}

`public interface IVersionedData`

版本化数据接口，继承自IData接口 提供版本控制和修改时间跟踪功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `DateTime LastModified { get; }` | 获取数据最后修改的时间 返回：DateTime类型的最后修改时间戳 |
| 属性 | `int Version { get; }` | 获取数据的版本号 返回：当前数据的版本号，用于标识数据的版本状态 |

## `GFramework.Game.Abstractions.Data.Events` {#ns-gframework-game-abstractions-data-events}

### `DataBatchSavedEvent` {#type-gframework-game-abstractions-data-events-databatchsavedevent}

`public sealed class DataBatchSavedEvent`

表示数据批次保存事件的记录类型

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DataBatchSavedEvent(ICollection<ValueTuple<IDataLocation, IData>> DataList)` | 表示数据批次保存事件的记录类型 |
| 属性 | `ICollection<ValueTuple<IDataLocation, IData>> DataList { get; init; }` | 包含已保存数据项的集合，实现了IData接口 |

### `DataDeletedEvent` {#type-gframework-game-abstractions-data-events-datadeletedevent}

`public sealed class DataDeletedEvent`

表示数据删除事件的记录类型

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DataDeletedEvent(IDataLocation Location)` | 表示数据删除事件的记录类型 |
| 属性 | `IDataLocation Location { get; init; }` | 数据位置信息，标识被删除数据的位置 |

### `DataLoadedEvent<T>` {#type-gframework-game-abstractions-data-events-dataloadedevent-1}

`public sealed class DataLoadedEvent<T>`

表示数据加载完成事件的泛型类

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DataLoadedEvent(T Data)` | 表示数据加载完成事件的泛型类 |
| 属性 | `T Data { get; init; }` | 加载完成的数据对象 |

### `DataSavedEvent<T>` {#type-gframework-game-abstractions-data-events-datasavedevent-1}

`public sealed class DataSavedEvent<T>`

表示数据保存事件的记录类型

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DataSavedEvent(T Data)` | 表示数据保存事件的记录类型 |
| 属性 | `T Data { get; init; }` | 保存的数据实例 |

## `GFramework.Game.Abstractions.Enums` {#ns-gframework-game-abstractions-enums}

### `SceneTransitionPhases` {#type-gframework-game-abstractions-enums-scenetransitionphases}

`public enum SceneTransitionPhases`

场景过渡阶段枚举，定义了场景切换过程中的不同执行阶段。 使用 Flags 特性支持组合多个阶段。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `AfterChange` | 场景切换后阶段（非阻塞执行）。 用于执行场景切换后的后续操作，如播放音效、记录日志、发送统计数据等。 此阶段的处理器异步执行，不会阻塞场景切换流程。 |
| 字段 | `All` | 所有阶段的组合标志。 表示处理器适用于场景切换的所有阶段。 |
| 字段 | `Around` | 中间件阶段（阻塞执行）。 用于包裹整个场景切换过程的逻辑，如性能监控、事务管理、权限验证等。 Around 处理器在变更前后都会执行，可以控制是否继续执行变更。 |
| 字段 | `BeforeChange` | 场景切换前阶段（阻塞执行）。 用于执行需要在场景切换前完成的操作，如显示加载动画、弹出确认对话框等。 此阶段的处理器会阻塞场景切换流程，直到所有处理器执行完成。 |

### `SceneTransitionType` {#type-gframework-game-abstractions-enums-scenetransitiontype}

`public enum SceneTransitionType`

场景过渡类型枚举，定义了场景切换的不同操作模式。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Clear` | 清空所有已加载的场景。 卸载场景栈中的所有场景，使系统回到无场景状态。 |
| 字段 | `Pop` | 弹出当前场景并恢复下一个场景。 当前场景会被卸载，栈中的下一个场景变为活动场景。 |
| 字段 | `Push` | 压入新场景到场景栈顶部。 当前场景会被暂停，新场景成为活动场景。 |
| 字段 | `Replace` | 替换所有场景，清空整个场景栈并加载新场景。 此操作会卸载所有现有场景，然后加载指定的新场景。 |

### `StorageKinds` {#type-gframework-game-abstractions-enums-storagekinds}

`public enum StorageKinds`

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

`public interface IInputBindingStore`

定义逻辑动作绑定的查询、修改与快照导入导出契约。

> 该接口承担框架输入系统的持久化与重绑定边界。 宿主层可以把自己的原生输入系统适配到这里，上层业务则只依赖动作名和绑定描述，不直接接触宿主输入事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `InputActionBinding GetBindings(string actionName)` | 获取指定动作的当前绑定。 返回：动作绑定快照。 |
| 方法 | `InputBindingSnapshot ExportSnapshot()` | 获取所有动作的当前绑定快照。 返回：全量输入绑定快照。 |
| 方法 | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 尝试把指定绑定设置为动作的主绑定，并返回包含变更标志、互换动作与原绑定的结构化结果。 返回：结构化重绑结果。 |
| 方法 | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | 导出相对默认绑定的主键覆盖（受可选作用域限制），单键模式也保留仅移除默认次键的动作，明确清空的动作使用 InputBindingKind.Unbound。 返回：可用于重新应用差量的动作覆盖字典。 |
| 方法 | `void ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)` | 将作用域内动作恢复默认后应用给定的主绑定差量覆盖，同时保持非作用域动作不被破坏。 |
| 方法 | `void ImportSnapshot(InputBindingSnapshot snapshot)` | 使用给定快照替换当前绑定。 |
| 方法 | `void MergeSnapshot(InputBindingSnapshot snapshot)` | 非破坏性地合并给定快照中出现的动作绑定，保留快照未列出的现有动作。 |
| 方法 | `void ResetAction(string actionName)` | 将指定动作恢复为默认绑定。 |
| 方法 | `void ResetAll()` | 将所有动作恢复为默认绑定。 |
| 方法 | `void SetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | 把指定绑定设置为动作的主绑定。 |
| 事件 | `event EventHandler? BindingsChanged` | 当任一动作绑定因写入、重绑、差量覆盖或重置而实际发生变化时触发。 |

### `IInputDeviceTracker` {#type-gframework-game-abstractions-input-iinputdevicetracker}

`public interface IInputDeviceTracker`

定义当前活跃输入设备上下文的查询入口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `InputDeviceContext CurrentDevice { get; }` | 获取当前输入设备上下文。 |

### `InputActionBinding` {#type-gframework-game-abstractions-input-inputactionbinding}

`public sealed class InputActionBinding`

描述一个逻辑动作当前持有的绑定集合。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputActionBinding(string actionName, IReadOnlyList<InputBindingDescriptor> bindings)` | 初始化一个动作绑定快照。 |
| 属性 | `IReadOnlyList<InputBindingDescriptor> Bindings { get; }` | 获取当前绑定列表。 |
| 属性 | `string ActionName { get; }` | 获取动作名称。 |

### `InputBindingDescriptor` {#type-gframework-game-abstractions-input-inputbindingdescriptor}

`public sealed class InputBindingDescriptor`

描述一个框架无关的动作绑定。

> 该模型是运行时输入系统与宿主适配层之间的稳定交换格式。 宿主层负责把原生输入事件转成此描述，抽象层和默认运行时只根据这些字段做查询、冲突检测和持久化。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputBindingDescriptor(InputDeviceKind deviceKind, InputBindingKind bindingKind, string code, string displayName, float? axisDirection)` | 初始化一个动作绑定描述。 |
| 属性 | `float? AxisDirection { get; }` | 获取轴向方向。 |
| 属性 | `InputBindingKind BindingKind { get; }` | 获取绑定类型。 |
| 属性 | `InputDeviceKind DeviceKind { get; }` | 获取设备族。 |
| 属性 | `string Code { get; }` | 获取宿主无关的物理码值。 |
| 属性 | `string DisplayName { get; }` | 获取用于展示的标签。 |

### `InputBindingKind` {#type-gframework-game-abstractions-input-inputbindingkind}

`public enum InputBindingKind`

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

`public sealed class InputBindingSnapshot`

描述一组动作绑定的可持久化快照。

> 初始化一个输入绑定快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputBindingSnapshot(IReadOnlyList<InputActionBinding> actions)` | 描述一组动作绑定的可持久化快照。 |
| 属性 | `IReadOnlyList<InputActionBinding> Actions { get; }` | 获取动作绑定集合。 |

### `InputDeviceContext` {#type-gframework-game-abstractions-input-inputdevicecontext}

`public sealed class InputDeviceContext`

描述当前活跃输入设备上下文。

> 初始化一个输入设备上下文。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputDeviceContext(InputDeviceKind deviceKind, int? deviceIndex, string? deviceName)` | 描述当前活跃输入设备上下文。 |
| 属性 | `InputDeviceKind DeviceKind { get; }` | 获取当前设备族。 |
| 属性 | `int? DeviceIndex { get; }` | 获取当前设备索引。 |
| 属性 | `string DeviceName { get; }` | 获取宿主归一化后的设备名称。 |

### `InputDeviceKind` {#type-gframework-game-abstractions-input-inputdevicekind}

`public enum InputDeviceKind`

描述框架级输入设备族。

> 该枚举用于跨宿主共享“当前输入来自哪一类设备”的语义。 它故意避免暴露 Godot、Unity 或平台 SDK 的原生事件类型，确保上层业务只依赖稳定的设备族判断。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Gamepad` | 游戏手柄输入。 |
| 字段 | `KeyboardMouse` | 键盘与鼠标输入。 |
| 字段 | `Touch` | 触摸输入。 |
| 字段 | `Unknown` | 未识别或尚未产生任何输入。 |

### `InputRebindOptions` {#type-gframework-game-abstractions-input-inputrebindoptions}

`public class InputRebindOptions`

配置输入重绑作用域与保留键过滤策略，避免误修改或误交换引擎内置动作与保留快捷键。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputRebindOptions()` | — |
| 属性 | `bool SingleBindingPerAction { get; init; }` | 重绑和应用覆盖时仅保留一个主绑定。默认保留次绑定；不修改原始快照或未参与的动作。 |
| 属性 | `Func<InputBindingDescriptor, bool>? IsReserved { get; init; }` | 获取用于判定绑定是否属于保留键（如 Escape 或单独修饰键）的谓词。 当谓词返回 `true` 时，重绑与差量导入将拒绝该绑定且不修改当前状态。 |
| 属性 | `Func<InputBindingDescriptor, InputBindingDescriptor, bool>? AreBindingsConflicting { get; init; }` | 获取用于判定两条输入绑定在运行时是否会产生按键冲突的可选等价谓词； 为 `null` 时仅按设备类型、绑定类型、编码字符串与轴方向精确比对。 当宿主为逻辑键盘绑定自动附加伴生纯物理键兜底事件时，可通过该谓词将同一键码的逻辑键与无位置物理键视为冲突对。 |
| 属性 | `Func<string, string, bool>? AreActionsMutuallyExclusive { get; init; }` | 获取用于判定两个动作是否互斥的谓词；返回 `true` 时两者不可共享同一绑定（触发冲突互换或拒绝）， 返回 `false` 时允许处于不同输入上下文的两个动作共享相同按键。 为 `null` 时默认所有允许重绑的动作两两互斥。 |
| 属性 | `IReadOnlyCollection<InputBindingDescriptor>? ReservedBindings { get; init; }` | 获取静态禁止重绑或覆盖的保留按键绑定集合（如系统返回键或调试热键）。 与 `InputRebindOptions.IsReserved` 共同生效，命中任一条件即拒绝修改。 |
| 属性 | `IReadOnlyCollection<InputDeviceKind>? AllowedDeviceKinds { get; init; }` | 获取允许参与重绑的输入设备类型白名单；为 `null` 或空时允许所有设备类型。 |
| 属性 | `IReadOnlyCollection<string>? AllowedActions { get; init; }` | 获取允许被重绑、参与冲突互换以及导出/应用差量覆盖的动作白名单。 为 `null` 时表示存储中的所有动作均可参与重绑。 |

### `InputRebindResult` {#type-gframework-game-abstractions-input-inputrebindresult}

`public sealed class InputRebindResult`

描述一次主绑定重绑尝试的结构化结果，便于设置界面提示冲突互换或拒绝原因。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputRebindResult(bool Changed, string ActionName, string? SwappedActionName, InputBindingDescriptor? PreviousBinding, InputBindingDescriptor NewBinding)` | 描述一次主绑定重绑尝试的结构化结果，便于设置界面提示冲突互换或拒绝原因。 |
| 属性 | `bool Changed { get; init; }` | 是否实际修改了绑定状态。 |
| 属性 | `InputBindingDescriptor NewBinding { get; init; }` | 请求设置的新主绑定。 |
| 属性 | `InputBindingDescriptor? PreviousBinding { get; init; }` | 操作前目标动作的主绑定（若不存在则为 `null`）。 |
| 属性 | `string ActionName { get; init; }` | 目标逻辑动作名称。 |
| 属性 | `string? SwappedActionName { get; init; }` | 当发生冲突并完成互换时为被交换的动作名称；当 `swapIfTaken` 为 `false` 而被占用拒绝时为占用该绑定的动作名称；否则为 `null`。 |

### `IUiInputActionMap` {#type-gframework-game-abstractions-input-iuiinputactionmap}

`public interface IUiInputActionMap`

定义逻辑动作名到 UI 语义动作的映射规则。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryMap(string actionName, out UiInputAction action)` | 尝试把逻辑动作映射为 UI 语义动作。 返回：如果映射成功则返回 `true`。 |

### `IUiInputDispatcher` {#type-gframework-game-abstractions-input-iuiinputdispatcher}

`public interface IUiInputDispatcher`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task<bool> DispatchAsync(string actionName, CancellationToken cancellationToken)` | — |

## `GFramework.Game.Abstractions.Modding` {#ns-gframework-game-abstractions-modding}

### `IGameMod` {#type-gframework-game-abstractions-modding-igamemod}

`public interface IGameMod`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task InitializeAsync(IGameModContext context, CancellationToken cancellationToken)` | — |
| 方法 | `Task StartAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task StopAsync(CancellationToken cancellationToken)` | — |

### `IGameModContext` {#type-gframework-game-abstractions-modding-igamemodcontext}

`public interface IGameModContext`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ContentPackStamp Package { get; }` | — |
| 属性 | `IGameDispatcher Dispatcher { get; }` | — |
| 属性 | `ILogger Logger { get; }` | — |
| 属性 | `IServiceProvider Services { get; }` | — |
| 属性 | `string GameId { get; }` | — |
| 方法 | `void Own(IDisposable resource)` | — |
| 方法 | `void OwnAsync(IAsyncDisposable resource)` | — |
| 方法 | `void OwnRegistration(IDisposable registration)` | — |

### `IGameModExtension` {#type-gframework-game-abstractions-modding-igamemodextension}

`public interface IGameModExtension`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IReadOnlyList<Assembly> SharedAssemblies { get; }` | — |
| 属性 | `string Capability { get; }` | — |
| 方法 | `IGameModServiceScope CreateScope(IGameModContext context)` | — |

### `IGameModServiceScope` {#type-gframework-game-abstractions-modding-igamemodservicescope}

`public interface IGameModServiceScope`

## `GFramework.Game.Abstractions.Routing` {#ns-gframework-game-abstractions-routing}

### `IRoute` {#type-gframework-game-abstractions-routing-iroute}

`public interface IRoute`

路由项接口,表示可路由的对象

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `string Key { get; }` | 路由键值,用于唯一标识路由项 |

### `IRouteContext` {#type-gframework-game-abstractions-routing-iroutecontext}

`public interface IRouteContext`

路由上下文接口,表示路由进入时的参数

> 这是一个标记接口,用于类型约束。 具体的路由上下文类型应该实现此接口。

### `IRouteGuard<TRoute>` {#type-gframework-game-abstractions-routing-irouteguard-1}

`public interface IRouteGuard<TRoute>`

路由守卫接口,用于控制路由的进入和离开

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool CanInterrupt { get; }` | 是否可以中断后续守卫的执行 |
| 属性 | `int Priority { get; }` | 守卫优先级,数值越小优先级越高 |
| 方法 | `ValueTask<bool> CanEnterAsync(string routeKey, IRouteContext? context, CancellationToken cancellationToken)` | 检查是否可以进入指定路由 返回：如果允许进入返回 true,否则返回 false |
| 方法 | `ValueTask<bool> CanLeaveAsync(string routeKey, CancellationToken cancellationToken)` | 检查是否可以离开指定路由 返回：如果允许离开返回 true,否则返回 false |

## `GFramework.Game.Abstractions.Runtime` {#ns-gframework-game-abstractions-runtime}

### `IGameDispatcher` {#type-gframework-game-abstractions-runtime-igamedispatcher}

`public interface IGameDispatcher`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken)` | — |

## `GFramework.Game.Abstractions.Scene` {#ns-gframework-game-abstractions-scene}

### `IGameSceneRegistry<T>` {#type-gframework-game-abstractions-scene-igamesceneregistry-1}

`public interface IGameSceneRegistry<T>`

游戏场景注册表接口，用于管理游戏场景的注册和查找

### `IScene` {#type-gframework-game-abstractions-scene-iscene}

`public interface IScene`

场景接口，定义了场景生命周期管理的核心方法。 实现此接口的类需要处理场景从加载到卸载的完整生命周期。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ValueTask OnEnterAsync(CancellationToken cancellationToken)` | 异步处理场景正式进入逻辑。 在资源加载完成后调用，启动场景的主要运行逻辑。 返回：表示进入操作完成的ValueTask。 |
| 方法 | `ValueTask OnExitAsync(CancellationToken cancellationToken)` | 异步处理场景退出逻辑。 在场景即将被替换或关闭时调用，执行清理工作。 返回：表示退出操作完成的ValueTask。 |
| 方法 | `ValueTask OnLoadAsync(ISceneEnterParam? param, CancellationToken cancellationToken)` | 异步加载场景所需资源。 在场景正式进入前调用，负责预加载场景所需的各类资源。 返回：表示加载操作完成的ValueTask。 |
| 方法 | `ValueTask OnPauseAsync(CancellationToken cancellationToken)` | 异步处理场景暂停逻辑。 当场景被其他场景覆盖或失去焦点时调用。 返回：表示暂停操作完成的ValueTask。 |
| 方法 | `ValueTask OnResumeAsync(CancellationToken cancellationToken)` | 异步处理场景恢复逻辑。 当场景重新获得焦点或从暂停状态恢复时调用。 返回：表示恢复操作完成的ValueTask。 |
| 方法 | `ValueTask OnUnloadAsync(CancellationToken cancellationToken)` | 异步卸载场景资源。 在场景完全退出后调用，释放占用的内存和资源。 返回：表示卸载操作完成的ValueTask。 |

### `ISceneAroundTransitionHandler` {#type-gframework-game-abstractions-scene-iscenearoundtransitionhandler}

`public interface ISceneAroundTransitionHandler`

场景切换中间件处理器接口，支持包裹整个变更过程的逻辑。 Around 处理器在变更前后都会执行，可以控制是否继续执行变更。 适用于：性能监控、事务管理、权限验证、日志记录等横切关注点。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `int Priority { get; }` | 获取处理器的执行优先级。 数值越小优先级越高，越先执行（外层）。 建议范围：-1000 到 1000。 |
| 方法 | `bool ShouldHandle(SceneTransitionEvent event)` | 判断处理器是否应该处理当前场景过渡事件。 返回：如果应该处理则返回 true，否则返回 false。 |
| 方法 | `Task HandleAsync(SceneTransitionEvent event, Func<Task> next, CancellationToken cancellationToken)` | 执行中间件逻辑。 返回：表示处理操作完成的异步任务。 |

### `ISceneBehavior` {#type-gframework-game-abstractions-scene-iscenebehavior}

`public interface ISceneBehavior`

场景行为接口，定义了场景生命周期管理的标准方法。 实现此接口的类需要处理场景的加载、激活、暂停、恢复和卸载等核心操作。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsActive { get; }` | 获取场景是否处于活跃运行状态。 true表示场景正在前台运行，false表示场景已暂停或未激活。 |
| 属性 | `bool IsLoaded { get; }` | 获取场景是否已加载完成的状态。 true表示场景资源已加载，false表示未加载或正在加载中。 |
| 属性 | `bool IsTransitioning { get; }` | 获取场景是否正在进行切换操作。 true表示场景正在加载、卸载或过渡中，false表示场景状态稳定。 |
| 属性 | `object Original { get; }` | 获取场景的原始对象。 |
| 方法 | `ValueTask OnEnterAsync(CancellationToken cancellationToken)` | 异步处理场景正式进入逻辑。 在资源加载完成后调用，启动场景的主要运行逻辑。 返回：表示进入操作完成的ValueTask。 |
| 方法 | `ValueTask OnExitAsync(CancellationToken cancellationToken)` | 异步处理场景退出逻辑。 在场景即将被替换或关闭时调用，执行清理工作。 返回：表示退出操作完成的ValueTask。 |
| 方法 | `ValueTask OnLoadAsync(ISceneEnterParam? param, CancellationToken cancellationToken)` | 异步加载场景所需资源。 在场景正式进入前调用，负责预加载场景所需的各类资源。 返回：表示加载操作完成的ValueTask。 |
| 方法 | `ValueTask OnPauseAsync(CancellationToken cancellationToken)` | 异步处理场景暂停逻辑。 当场景被其他场景覆盖或失去焦点时调用。 返回：表示暂停操作完成的ValueTask。 |
| 方法 | `ValueTask OnResumeAsync(CancellationToken cancellationToken)` | 异步处理场景恢复逻辑。 当场景重新获得焦点或从暂停状态恢复时调用。 返回：表示恢复操作完成的ValueTask。 |
| 方法 | `ValueTask OnUnloadAsync(CancellationToken cancellationToken)` | 异步卸载场景资源。 在场景完全退出后调用，释放占用的内存和资源。 返回：表示卸载操作完成的ValueTask。 |

### `ISceneBehaviorProvider` {#type-gframework-game-abstractions-scene-iscenebehaviorprovider}

`public interface ISceneBehaviorProvider`

场景行为提供者接口，用于获取场景行为实例。 实现此接口的类负责创建和提供具体的场景行为对象。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ISceneBehavior GetScene()` | 获取场景行为实例。 返回：场景行为对象，包含场景的具体实现逻辑。 |

### `ISceneEnterParam` {#type-gframework-game-abstractions-scene-isceneenterparam}

`public interface ISceneEnterParam`

场景进入参数接口 该接口用于定义场景跳转时传递的参数数据结构

### `ISceneFactory` {#type-gframework-game-abstractions-scene-iscenefactory}

`public interface ISceneFactory`

场景工厂接口，通过显式依赖创建场景。 负责根据场景键值创建对应的场景行为实例，是场景管理系统的核心工厂模式实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ISceneBehavior Create(string sceneKey)` | 根据指定的场景键值创建场景行为实例。 返回：创建的场景行为对象，如果无法创建则返回null。 |

### `ISceneLoadingProgress` {#type-gframework-game-abstractions-scene-isceneloadingprogress}

`public interface ISceneLoadingProgress`

场景加载进度接口，用于跟踪和报告场景资源的加载状态。 实现此接口的类可以提供场景加载的实时进度信息。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsCompleted { get; }` | 获取加载是否已完成的状态。 true 表示场景资源已全部加载完成，false 表示仍在加载中。 |
| 属性 | `float Progress { get; }` | 获取当前加载进度，范围为 0.0 到 1.0。 0.0 表示刚开始加载，1.0 表示加载完成。 |
| 属性 | `string SceneKey { get; }` | 获取正在加载的场景的唯一标识符。 |
| 属性 | `string? Message { get; }` | 获取当前加载阶段的描述信息。 例如："加载纹理资源"、"初始化场景对象"等。 如果没有具体信息则返回 null。 |

### `ISceneRoot` {#type-gframework-game-abstractions-scene-isceneroot}

`public interface ISceneRoot`

场景根接口，定义了场景树容器的基本操作。 职责单一：管理场景节点的添加和移除。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void AddScene(ISceneBehavior scene)` | 向场景树添加场景节点。 此方法仅负责将场景添加到场景树中，不涉及场景的加载逻辑。 |
| 方法 | `void RemoveScene(ISceneBehavior scene)` | 从场景树移除场景节点。 此方法仅负责从场景树中移除场景，不涉及场景的卸载逻辑。 |

### `ISceneRouteGuard` {#type-gframework-game-abstractions-scene-iscenerouteguard}

`public interface ISceneRouteGuard`

场景路由守卫接口，用于在场景切换前进行权限检查和条件验证。 实现此接口可以拦截场景的进入和离开操作。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ValueTask<bool> CanEnterAsync(string sceneKey, ISceneEnterParam? param, CancellationToken cancellationToken)` | 异步检查是否允许进入指定场景。 返回：如果允许进入则返回 true，否则返回 false。 |
| 方法 | `ValueTask<bool> CanLeaveAsync(string sceneKey, CancellationToken cancellationToken)` | 异步检查是否允许离开指定场景。 该成员显式细化了通用路由守卫的离开检查，使场景守卫在 API 文档中保持场景语义。 返回：如果允许离开则返回 true，否则返回 false。 |

### `ISceneRouter` {#type-gframework-game-abstractions-scene-iscenerouter}

`public interface ISceneRouter`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsTransitioning { get; }` | — |
| 属性 | `IEnumerable<ISceneBehavior> Stack { get; }` | — |
| 属性 | `ISceneBehavior? Current { get; }` | — |
| 属性 | `string? CurrentKey { get; }` | — |
| 方法 | `bool Contains(string sceneKey)` | — |
| 方法 | `Task StopAsync()` | — |
| 方法 | `Task<SceneOperationResult> ClearAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task<SceneOperationResult> PopAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task<SceneOperationResult> PushAsync(string sceneKey, ISceneEnterParam? param, CancellationToken cancellationToken)` | — |
| 方法 | `Task<SceneOperationResult> ReplaceAsync(string sceneKey, ISceneEnterParam? param, CancellationToken cancellationToken)` | — |

### `ISceneTransitionCoordinator` {#type-gframework-game-abstractions-scene-iscenetransitioncoordinator}

`public interface ISceneTransitionCoordinator`

协调跨层切换操作（如同时清理或替换 UI、切换 BGM 与替换游戏场景）， 在单一串行转场帷幕内原子执行，并支持在冒烟或无头模式下零延时直通。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsTransitioning { get; }` | 获取一个值，指示当前是否有协调转场正在执行。 |
| 方法 | `Task RunAsync(Func<CancellationToken, Task> transitionAction, bool skipAnimation, CancellationToken cancellationToken)` | 在可选的闭幕/开幕帷幕包裹下串行执行一次跨层切换动作。 返回：切换与开幕全部完成后的异步任务。 |
| 方法 | `Task StopAsync()` | 立即关闭新转场准入，向当前进行中的转场发送停机取消信号并等待其完整收尾（包含已闭幕帷幕的开幕恢复）。 返回：所有停止调用共享的同一完成任务。 |
| 方法 | `Task<TResult> RunAsync<TResult>(Func<CancellationToken, Task<TResult>> transitionAction, bool skipAnimation, CancellationToken cancellationToken)` | 在可选的闭幕/开幕帷幕包裹下串行执行一次带返回值的跨层切换动作。 返回：核心切换动作的返回值。 |
| 事件 | `event Action<bool>? TransitioningChanged` | 当转场活动状态发生变化时触发（进入转场时为 `true`，退出转场时为 `false`）， 即使本次调用跳过帷幕动画（`skipAnimation == true`）也会成对触发。 |

### `ISceneTransitionCurtain` {#type-gframework-game-abstractions-scene-iscenetransitioncurtain}

`public interface ISceneTransitionCurtain`

定义跨层场景转场期间由宿主表现层驱动的帷幕动画（如淡入淡出或着色器扫掠）契约。

> `ISceneTransitionCurtain.CloseAsync(CancellationToken)` 在实际切换动作前遮盖画面；若其在中途失败，实现方应负责自行复位局部遮罩状态。 一旦 `ISceneTransitionCurtain.CloseAsync(CancellationToken)` 成功返回，协调器保证无论核心切换动作成功或失败都会调用 `ISceneTransitionCurtain.OpenAsync(CancellationToken)` 揭幕。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task CloseAsync(CancellationToken cancellationToken)` | 执行闭幕动画以遮盖当前画面并阻断输入。 返回：闭幕完成后的异步任务。 |
| 方法 | `Task OpenAsync(CancellationToken cancellationToken)` | 执行开幕动画以显露切换后的画面并恢复输入。 返回：开幕完成后的异步任务。 |

### `ISceneTransitionHandler` {#type-gframework-game-abstractions-scene-iscenetransitionhandler}

`public interface ISceneTransitionHandler`

场景过渡处理器接口，定义了场景切换过程中的扩展点。 实现此接口可以在场景切换的不同阶段执行自定义逻辑。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `int Priority { get; }` | 获取处理器的执行优先级。 数值越小优先级越高，越先执行。 建议范围：-1000 到 1000。 |
| 属性 | `SceneTransitionPhases Phases { get; }` | 获取处理器适用的场景过渡阶段。 可以使用 Flags 组合多个阶段（如 BeforeChange \| AfterChange）。 |
| 方法 | `bool ShouldHandle(SceneTransitionEvent event, SceneTransitionPhases phases)` | 判断处理器是否应该处理当前场景过渡事件。 返回：如果应该处理则返回 true，否则返回 false。 |
| 方法 | `Task HandleAsync(SceneTransitionEvent event, CancellationToken cancellationToken)` | 异步处理场景过渡事件。 返回：表示处理操作完成的异步任务。 |

### `SceneOperationResult` {#type-gframework-game-abstractions-scene-sceneoperationresult}

`public enum SceneOperationResult`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Applied` | — |
| 字段 | `NoOp` | — |
| 字段 | `Rejected` | — |

### `SceneTransitionEvent` {#type-gframework-game-abstractions-scene-scenetransitionevent}

`public sealed class SceneTransitionEvent`

场景过渡事件，封装了场景切换过程中的上下文信息。 提供了场景切换的元数据和自定义上下文数据的存储能力。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SceneTransitionEvent()` | — |
| 属性 | `ISceneEnterParam? EnterParam { get; init; }` | 获取或初始化场景进入参数。 包含传递给新场景的初始化数据或上下文信息。 |
| 属性 | `SceneTransitionType TransitionType { get; init; }` | 获取或初始化场景过渡类型。 指示当前执行的是哪种场景切换操作（Push/Pop/Replace/Clear）。 |
| 属性 | `string? FromSceneKey { get; init; }` | 获取或初始化源场景的唯一标识符。 表示切换前的场景，如果是首次加载场景则为 null。 |
| 属性 | `string? ToSceneKey { get; init; }` | 获取或初始化目标场景的唯一标识符。 表示切换后的场景，如果是清空操作则为 null。 |
| 方法 | `bool Has(string key)` | 检查上下文中是否存在指定的键。 返回：如果键存在则返回 true，否则返回 false。 |
| 方法 | `bool Remove(string key)` | 从上下文中移除指定的键。 返回：如果键存在并成功移除则返回 true，否则返回 false。 |
| 方法 | `bool TryGet<T>(string key, out T value)` | 尝试从上下文中获取指定键的值。 返回：如果键存在且类型匹配则返回 true，否则返回 false。 |
| 方法 | `T Get<T>(string key, T defaultValue)` | 从上下文中获取指定键的值。 返回：上下文中存储的值，如果键不存在则返回默认值。 |
| 方法 | `void Set<T>(string key, T value)` | 设置上下文中指定键的值。 |

### `SceneTransitionHandlerOptions` {#type-gframework-game-abstractions-scene-scenetransitionhandleroptions}

`public class SceneTransitionHandlerOptions`

场景过渡处理器选项，定义了处理器执行时的配置参数。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SceneTransitionHandlerOptions(int TimeoutMs, bool ContinueOnError)` | 场景过渡处理器选项，定义了处理器执行时的配置参数。 |
| 属性 | `bool ContinueOnError { get; init; }` | 当处理器执行失败时是否继续执行后续处理器。 true 表示即使当前处理器失败，管道仍会继续执行后续处理器。 false 表示当前处理器失败时，管道会立即停止并抛出异常。 |
| 属性 | `int TimeoutMs { get; init; }` | 处理器执行的超时时间（毫秒）。 设置为 0 表示无超时限制。 如果处理器执行超过此时间，将触发超时异常。 |

## `GFramework.Game.Abstractions.Setting` {#ns-gframework-game-abstractions-setting}

### `IApplyAbleSettings` {#type-gframework-game-abstractions-setting-iapplyablesettings}

`public interface IApplyAbleSettings`

定义可应用设置的接口

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task ApplyAsync(CancellationToken cancellationToken)` | 异步应用当前设置到目标系统中。 返回：表示应用流程完成的任务。 对于仅执行同步引擎调用的实现，可以返回已完成任务。 |

### `IResetApplyAbleSettings` {#type-gframework-game-abstractions-setting-iresetapplyablesettings}

`public interface IResetApplyAbleSettings`

定义一个可重置且可应用设置的接口 该接口继承自IResettable和IApplyAbleSettings接口，组合了重置功能和应用设置功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ISettingsData Data { get; }` | 获取设置数据对象 返回：ISettingsData类型的设置数据 |
| 属性 | `Type DataType { get; }` | 获取数据类型信息 返回：表示数据类型的Type对象 |

### `IResettable` {#type-gframework-game-abstractions-setting-iresettable}

`public interface IResettable`

可重置设置接口，提供将设置重置为默认值的功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void Reset()` | 重置设置为默认值 |

### `ISettingsChangedEvent` {#type-gframework-game-abstractions-setting-isettingschangedevent}

`public interface ISettingsChangedEvent`

设置变更事件基类 定义了设置变更事件的基本结构和属性

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `DateTime ChangedAt { get; }` | 获取变更发生的时间 |
| 属性 | `object? Settings { get; }` | 获取变更的设置实例（批量事件中可为 `null`） |
| 属性 | `Type SettingsType { get; }` | 获取变更的设置类型 |

### `ISettingsData` {#type-gframework-game-abstractions-setting-isettingsdata}

`public interface ISettingsData`

定义游戏设置数据的接口 该接口继承自IData和IResettable接口，提供数据管理和重置功能

### `ISettingsModel` {#type-gframework-game-abstractions-setting-isettingsmodel}

`public interface ISettingsModel`

设置模型接口： - 管理 Settings Data 的生命周期（加载、合并写盘、冲刷、停止、放弃挂起变更与异步释放） - 管理并暴露 Settings Applicator 注册表（由 `ISettingsSystem` 统一编排应用）

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsAcceptingChanges { get; }` | 获取一个布尔值，指示当前设置模型是否仍在接收新的合并保存请求（未进入停止或释放阶段）。 |
| 属性 | `bool IsInitialized { get; }` | 获取一个布尔值，指示当前设置模型是否已完成初始化。 |
| 方法 | `IEnumerable<IResetApplyAbleSettings> AllApplicators()` | 获取所有已注册的设置应用器。 返回：所有设置应用器的集合。 |
| 方法 | `IEnumerable<ISettingsData> AllData()` | 获取所有已创建的设置数据。 返回：所有已创建的设置数据集合。 |
| 方法 | `ISettingsModel RegisterApplicator<T>(T applicator)` | 注册设置应用器。 返回：当前设置模型实例，支持链式调用。 |
| 方法 | `T GetData<T>()` | 获取指定类型的设置数据（唯一实例）。 返回：指定类型的设置数据实例。 |
| 方法 | `T? GetApplicator<T>()` | 获取指定类型的设置应用器。 返回：设置应用器实例，如果不存在则返回 `null`。 |
| 方法 | `Task FlushAsync(CancellationToken cancellationToken)` | 等待当前进行中的合并保存循环完成；若存在尚未持久化的待写修订（例如上次写入失败后），则立即发起一次写入并等待完成。 返回：所有已请求设置修订均已落盘后完成的任务。 |
| 方法 | `Task InitializeAsync(CancellationToken cancellationToken)` | 初始化所有设置数据（从底层仓库加载并回填至已注册设置实例）。 返回：表示初始化完成的异步任务。 |
| 方法 | `Task RequestSaveAsync(CancellationToken cancellationToken)` | 请求以合并写盘方式保存所有设置数据。 返回：在至少覆盖本次请求修订的写入完成后完成的任务。 |
| 方法 | `Task SaveAllAsync(CancellationToken cancellationToken)` | 立即保存所有设置数据。 返回：表示保存完成的异步任务。 |
| 方法 | `Task StopAsync(CancellationToken cancellationToken)` | 立即停止接收新的合并保存请求，等待在途初始化并冲刷最后一批待写设置；失败后可重复调用重试。 返回：在宿主退出前需要等待完成的任务。 |
| 方法 | `void DiscardPending()` | 放弃尚未落盘的挂起修改标记，使后续 `ISettingsModel.FlushAsync(CancellationToken)`、`ISettingsModel.StopAsync(CancellationToken)` 或 `IAsyncDisposable.DisposeAsync()` 可在明确放弃重试时顺利完成释放。 |
| 方法 | `void Reset<T>()` | 重置指定类型的设置数据。 |
| 方法 | `void ResetAll()` | 重置所有设置数据与应用器。 |

### `ISettingsSystem` {#type-gframework-game-abstractions-setting-isettingssystem}

`public interface ISettingsSystem`

定义设置系统的接口，提供应用各种设置的方法

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task ApplyAllAsync(CancellationToken cancellationToken)` | 应用所有可应用的设置 返回：表示异步操作的任务 |
| 方法 | `Task ApplyAsync<T>(CancellationToken cancellationToken)` | 应用指定类型的设置（泛型版本） 返回：表示异步操作的任务 |
| 方法 | `Task FlushAsync(CancellationToken cancellationToken)` | 冲刷并等待所有已请求的合并设置写入完成。 返回：表示冲刷完成的异步任务。 |
| 方法 | `Task RequestSaveAsync(CancellationToken cancellationToken)` | 请求以合并写盘方式保存所有设置。 返回：表示本次请求对应的合并保存周期完成的任务。 |
| 方法 | `Task ResetAllAsync(CancellationToken cancellationToken)` | 重置所有设置 返回：表示异步操作的任务 |
| 方法 | `Task ResetAsync<T>(CancellationToken cancellationToken)` | 重置指定类型的设置数据，并重新应用所有关联到该数据类型的已注册应用器。 返回：表示异步操作的任务。 |
| 方法 | `Task SaveAllAsync(CancellationToken cancellationToken)` | 保存所有设置 返回：表示异步操作的任务 |
| 方法 | `Task StopAsync(CancellationToken cancellationToken)` | 立即停止接收新的合并设置写入请求，等待初始化与最后一批待写修订落盘。 返回：在宿主退出前需要等待完成的异步任务。 |
| 方法 | `void DiscardPending()` | 放弃尚未落盘的挂起设置修订标记，允许后续停止或释放流程跳过失败重试。 |

### `SettingsShutdownFlushResult` {#type-gframework-game-abstractions-setting-settingsshutdownflushresult}

`public readonly struct SettingsShutdownFlushResult`

表示宿主退出阶段执行设置停止与重试冲刷后的结构化结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SettingsShutdownFlushResult(bool Succeeded, int Attempts, bool SkippedDueToWriteProtection, Exception? LastError)` | 表示宿主退出阶段执行设置停止与重试冲刷后的结构化结果。 |
| 属性 | `bool SkippedDueToWriteProtection { get; init; }` | 是否因读取失败写保护锁存而安全跳过磁盘写入。 |
| 属性 | `bool Succeeded { get; init; }` | 设置是否在退出前成功落盘（或因处于只读保护态安全跳过）。 |
| 属性 | `Exception? LastError { get; init; }` | 全部重试失败时的最近一次异常；成功或跳过时为 `null`。 |
| 属性 | `int Attempts { get; init; }` | 实际执行的落盘尝试次数（写保护跳过时为 `0`）。 |

## `GFramework.Game.Abstractions.Setting.Data` {#ns-gframework-game-abstractions-setting-data}

### `AccessibilitySettings` {#type-gframework-game-abstractions-setting-data-accessibilitysettings}

`public class AccessibilitySettings`

通用的无障碍与视觉舒适度设置数据节（覆盖减少动态、减少闪光、震屏倍率、界面缩放、高对比度与字号档位等跨游戏共享偏好）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AccessibilitySettings()` | — |
| 属性 | `bool EnableTypewriterText { get; set; }` | 获取或设置是否启用逐字打字机揭示效果（默认 `true`）。 |
| 属性 | `bool HighContrast { get; set; }` | 获取或设置是否启用高对比度色觉辅助模式。 |
| 属性 | `bool ReducedFlash { get; set; }` | 获取或设置是否减弱高亮闪烁与受击闪白特效。 |
| 属性 | `bool ReducedMotion { get; set; }` | 获取或设置是否启用全局减少动态模式（禁用或跳过非必要 UI 补间与立绘动态）。 |
| 属性 | `bool ShowDamageNumbers { get; set; }` | 获取或设置是否显示世界空间飘字数值（默认 `true`）。 |
| 属性 | `DateTime LastModified { get; set; }` | 继承自基类或接口文档。 |
| 属性 | `float ScreenShakeScale { get; set; }` | 获取或设置屏幕震动强度倍率（范围 `[0, 1]`，默认 `1.0f`）。 |
| 属性 | `float UiScale { get; set; }` | 获取或设置全局界面缩放倍率（范围 `[0.75, 1.5]`，默认 `1.0f`）。 |
| 属性 | `int TextScaleIndex { get; set; }` | 获取或设置全局文字缩放档位索引（非负整数，默认 `0`）。 |
| 属性 | `int Version { get; set; }` | 继承自基类或接口文档。 |
| 方法 | `object Clone()` | 创建脱离当前实例的无障碍设置独立副本。 返回：新的 `AccessibilitySettings` 副本。 |
| 方法 | `void LoadFrom(ISettingsData source)` | 继承自基类或接口文档。 |
| 方法 | `void Reset()` | 继承自基类或接口文档。 |

### `AudioSettings` {#type-gframework-game-abstractions-setting-data-audiosettings}

`public class AudioSettings`

音频设置类，用于管理游戏中的音频配置

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AudioSettings()` | — |
| 属性 | `bool MasterMuted { get; set; }` | 获取或设置全局主总线是否手动静音，默认值为 `false`。 |
| 属性 | `bool MuteWhenUnfocused { get; set; }` | 获取或设置宿主窗口失去焦点时是否自动静音主总线，默认值为 `false`。 |
| 属性 | `DateTime LastModified { get; set; }` | 获取或设置设置数据最后修改的时间 |
| 属性 | `float AmbientVolume { get; set; }` | 获取或设置环境底噪总线线性音量，默认值为 `1.0f`。 |
| 属性 | `float BgmVolume { get; set; }` | 获取或设置背景音乐音量，控制BGM的播放音量 |
| 属性 | `float MasterVolume { get; set; }` | 获取或设置主音量，控制所有音频的总体音量 |
| 属性 | `float SfxVolume { get; set; }` | 获取或设置音效音量，控制SFX的播放音量 |
| 属性 | `float UiVolume { get; set; }` | 获取或设置界面交互音效总线线性音量，默认值为 `1.0f`。 |
| 属性 | `int Version { get; set; }` | 获取或设置设置数据的版本号 |
| 方法 | `object Clone()` | 创建脱离当前实例的音频设置独立副本。 返回：新的 `AudioSettings` 副本。 |
| 方法 | `void LoadFrom(ISettingsData source)` | 从指定的数据源加载音频设置 |
| 方法 | `void Reset()` | 重置音频设置为默认值 |

### `GraphicsSettings` {#type-gframework-game-abstractions-setting-data-graphicssettings}

`public class GraphicsSettings`

图形设置类，用于管理游戏的图形相关配置

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GraphicsSettings()` | — |
| 属性 | `bool Fullscreen { get; set; }` | 获取或设置是否启用全屏模式。 |
| 属性 | `bool? VSync { get; set; }` | 获取或设置可选的垂直同步开关；为 `null` 时表示不修改当前引擎垂直同步状态。 |
| 属性 | `DateTime LastModified { get; set; }` | 获取或设置设置数据最后修改的时间 |
| 属性 | `int ResolutionHeight { get; set; }` | 获取或设置屏幕分辨率高度 |
| 属性 | `int ResolutionWidth { get; set; }` | 获取或设置屏幕分辨率宽度 |
| 属性 | `int Version { get; set; }` | 获取或设置设置数据的版本号 |
| 属性 | `int? MaxFps { get; set; }` | 获取或设置可选的最大帧率上限；为 `null` 时表示不修改引擎帧率上限，`0` 表示不限制。 |
| 属性 | `WindowDisplayMode WindowMode { get; set; }` | 获取或设置窗口显示模式。 |
| 方法 | `object Clone()` | 创建脱离当前实例的图形设置独立副本。 返回：新的 `GraphicsSettings` 副本。 |
| 方法 | `void LoadFrom(ISettingsData source)` | 从指定的数据源加载图形设置 |
| 方法 | `void Reset()` | 重置图形设置为默认值 |

### `InputBindingsSettings` {#type-gframework-game-abstractions-setting-data-inputbindingssettings}

`public sealed class InputBindingsSettings`

输入键位差量覆盖设置数据，用于将玩家自定义的快捷键覆盖接入统一设置模型持久化。

> 该类型实现 `ICloneable`，确保在后台异步保存设置时向仓储提供独立的深拷贝字典快照。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InputBindingsSettings()` | — |
| 属性 | `DateTime LastModified { get; set; }` | 获取或设置设置数据最后修改时间。 |
| 属性 | `IDictionary<string, InputBindingDescriptor> Overrides { get; set; }` | 获取或设置动作名称到自定义主绑定描述的差量覆盖字典。 |
| 属性 | `int Version { get; set; }` | 获取或设置设置数据的版本号。 |
| 方法 | `object Clone()` | 创建脱离当前实例字典引用的独立快照副本。 返回：新的 `InputBindingsSettings` 副本。 |
| 方法 | `void LoadFrom(ISettingsData source)` | 从指定设置数据源复制键位覆盖与版本元数据。 |
| 方法 | `void Reset()` | 清空所有自定义键位覆盖，恢复为默认键位状态。 |

### `LocalizationSettings` {#type-gframework-game-abstractions-setting-data-localizationsettings}

`public class LocalizationSettings`

本地化设置类，用于管理游戏的语言本地化配置 实现了ISettingsData接口提供设置数据功能，实现IVersioned接口提供版本控制功能

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocalizationSettings()` | 使用历史默认语言（`"简体中文"`）初始化本地化设置，保持既有构造与反序列化完全兼容。 |
| 构造函数 | `LocalizationSettings(LocalizationSettingsOptions? options)` | 使用可选配置初始化本地化设置，允许项目自定义默认语言与重置目标而不破坏既有默认值契约。 |
| 属性 | `DateTime LastModified { get; set; }` | 获取或设置设置数据最后修改的时间 |
| 属性 | `int Version { get; set; }` | 获取或设置设置数据的版本号 |
| 属性 | `string DefaultLanguage { get; }` | 获取当前实例配置的默认语言（由构造函数选项确定，默认 `"简体中文"`）。 |
| 属性 | `string Language { get; set; }` | 获取或设置当前使用的语言 |
| 方法 | `object Clone()` | 创建脱离当前实例的本地化设置独立副本。 返回：新的 `LocalizationSettings` 副本。 |
| 方法 | `void LoadFrom(ISettingsData source)` | 从指定的数据源加载本地化设置 |
| 方法 | `void Reset()` | 重置本地化设置到默认状态 将Language属性恢复为当前实例配置的默认语言（默认"简体中文"） |

### `LocalizationSettingsOptions` {#type-gframework-game-abstractions-setting-data-localizationsettingsoptions}

`public sealed class LocalizationSettingsOptions`

配置 `LocalizationSettings` 与本地化设置分组的默认语言及可选受支持语言列表。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LocalizationSettingsOptions()` | — |
| 属性 | `IReadOnlyList<string>? SupportedLanguages { get; init; }` | 获取或设置允许选择的语言标识白名单；为 `null` 或空集合时不限制语言集合。 |
| 属性 | `string DefaultLanguage { get; init; }` | 获取或设置默认语言标识（默认保持历史兼容值 `"简体中文"`；设置后新建与重置将采用该语言）。 |
| 方法 | `string ResolveDefaultLanguage()` | 解析规范化后的有效默认语言（空白时回退为 `LocalizationSettingsOptions.LegacyDefaultLanguage`）。 返回：非空默认语言标识。 |
| 字段 | `const string LegacyDefaultLanguage` | 未显式配置时的历史兼容默认语言值（`"简体中文"`）。 |

### `WindowDisplayMode` {#type-gframework-game-abstractions-setting-data-windowdisplaymode}

`public enum WindowDisplayMode`

定义引擎无关的窗口显示模式。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `BorderlessFullscreen` | 无边框全屏模式（在 Godot 4 中对应原生 `DisplayServer.WindowMode.Fullscreen`）。 |
| 字段 | `ExclusiveFullscreen` | 独占全屏模式（在 Godot 4 中对应原生 `DisplayServer.WindowMode.ExclusiveFullscreen`）。 |
| 字段 | `Windowed` | 常规窗口模式。 |

## `GFramework.Game.Abstractions.Storage` {#ns-gframework-game-abstractions-storage}

### `IFileStorage` {#type-gframework-game-abstractions-storage-ifilestorage}

`public interface IFileStorage`

文件存储接口，定义了文件存储操作的契约 继承自IStorage接口，提供专门针对文件的存储功能

### `IScopedStorage` {#type-gframework-game-abstractions-storage-iscopedstorage}

`public interface IScopedStorage`

表示作用域存储接口，继承自基础存储接口

## `GFramework.Game.Abstractions.UI` {#ns-gframework-game-abstractions-ui}

### `DialogResult<TResult>` {#type-gframework-game-abstractions-ui-dialogresult-1}

`public readonly struct DialogResult<TResult>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DialogResult(bool Accepted, TResult? Value)` | — |
| 属性 | `bool Accepted { get; init; }` | — |
| 属性 | `TResult? Value { get; init; }` | — |

### `IUiActionTarget` {#type-gframework-game-abstractions-ui-iuiactiontarget}

`public interface IUiActionTarget`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken)` | — |

### `IUiGuard` {#type-gframework-game-abstractions-ui-iuiguard}

`public interface IUiGuard`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task<bool> CanCloseAsync(UiViewSnapshot view, CancellationToken cancellationToken)` | — |
| 方法 | `Task<bool> CanOpenAsync(string routeKey, CancellationToken cancellationToken)` | — |

### `IUiHost` {#type-gframework-game-abstractions-ui-iuihost}

`public interface IUiHost`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `object? CaptureFocus()` | — |
| 方法 | `void Attach(IUiView view, int layer, long order)` | — |
| 方法 | `void Detach(IUiView view)` | — |
| 方法 | `void Focus(IUiView view)` | — |
| 方法 | `void RestoreFocus(object? bookmark)` | — |

### `IUiOptionsAwareView` {#type-gframework-game-abstractions-ui-iuioptionsawareview}

`public interface IUiOptionsAwareView`

可选视图契约：由原生视图租约实现，用于在挂载前接收经 `UiOpenOptions` 或弹性呈现合并后的生效路由策略。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void ApplyEffectiveOptions(UiRouteOptions options)` | 在视图挂载到宿主前写入本次打开实例的生效策略。 |

### `IUiService` {#type-gframework-game-abstractions-ui-iuiservice}

`public interface IUiService`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `UiSnapshot Snapshot { get; }` | — |
| 方法 | `bool IsOpen(string routeKey)` | — |
| 方法 | `Task StopAsync()` | — |
| 方法 | `Task<bool> DispatchActionAsync(UiInputAction action, CancellationToken cancellationToken)` | — |
| 方法 | `Task<DialogResult<TResult>> ShowDialogAsync<TArgs, TResult>(UiDialogRoute<TArgs, TResult> route, TArgs args, CancellationToken cancellationToken)` | — |
| 方法 | `Task<IAsyncDisposable> MountExternalViewAsync(IUiView view, string routeKey, UiRouteOptions? options, CancellationToken cancellationToken)` | — |
| 方法 | `Task<IAsyncDisposable> MountExternalViewAsync(IUiView view, UiRouteOptions? options, CancellationToken cancellationToken)` | — |
| 方法 | `Task<UiOperationResult> BackAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task<UiOperationResult> ClearAsync(bool includePersistentOverlays, CancellationToken cancellationToken)` | — |
| 方法 | `Task<UiOperationResult> ClearAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task<UiOperationResult> CloseAsync(UiInstanceHandle handle, CancellationToken cancellationToken)` | — |
| 方法 | `Task<UiOperationResult> CloseByRouteKeyAsync(string routeKey, CancellationToken cancellationToken)` | — |
| 方法 | `Task<UiOperationResult> PushAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | — |
| 方法 | `Task<UiOperationResult> ReplaceAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | — |
| 方法 | `Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, CancellationToken cancellationToken)` | — |
| 方法 | `Task<UiOperationResult> ShowAsync<TArgs>(UiRoute<TArgs> route, TArgs args, UiOpenOptions? openOptions, CancellationToken cancellationToken)` | — |
| 事件 | `event Action<UiStackSnapshot>? SnapshotChanged` | — |

### `IUiView` {#type-gframework-game-abstractions-ui-iuiview}

`public interface IUiView`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsAlive { get; }` | — |
| 方法 | `Task CloseAsync(CancellationToken cancellationToken)` | — |
| 方法 | `Task OpenAsync(CancellationToken cancellationToken)` | — |
| 方法 | `void SetActive(bool active)` | — |
| 方法 | `void SetVisible(bool visible)` | — |

### `UiDialogContext<TResult>` {#type-gframework-game-abstractions-ui-uidialogcontext-1}

`public sealed class UiDialogContext<TResult>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiDialogContext(UiInstanceHandle handle, Func<CancellationToken, Task<UiOperationResult>> close, Func<TResult, CancellationToken, Task<UiOperationResult>> complete)` | — |
| 方法 | `Task<UiOperationResult> CompleteAsync(TResult result, CancellationToken cancellationToken)` | — |

### `UiDialogRoute<TArgs, TResult>` {#type-gframework-game-abstractions-ui-uidialogroute-2}

`public class UiDialogRoute<TArgs, TResult>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiDialogRoute(string key, UiRouteOptions? options)` | — |

### `UiDialogRoute<TResult>` {#type-gframework-game-abstractions-ui-uidialogroute-1}

`public sealed class UiDialogRoute<TResult>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiDialogRoute(string key, UiRouteOptions? options)` | — |

### `UiInputAction` {#type-gframework-game-abstractions-ui-uiinputaction}

`public enum UiInputAction`

定义框架级 UI 语义动作。 这些动作由输入层映射后交给 UI 路由统一仲裁，避免页面直接依赖具体按键或设备事件。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Cancel` | 取消、返回或关闭当前 UI。 |
| 字段 | `Confirm` | 确认当前 UI 操作。 |
| 字段 | `None` | 未指定动作。 |

### `UiInputActionMask` {#type-gframework-game-abstractions-ui-uiinputactionmask}

`public enum UiInputActionMask`

以位标记形式声明 UI 页面要捕获的语义动作集合。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Cancel` | 捕获取消动作。 |
| 字段 | `Confirm` | 捕获确认动作。 |
| 字段 | `None` | 不捕获任何动作。 |

### `UiInstanceHandle` {#type-gframework-game-abstractions-ui-uiinstancehandle}

`public readonly struct UiInstanceHandle`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiInstanceHandle(Guid ServiceId, long InstanceId)` | — |
| 属性 | `Guid ServiceId { get; init; }` | — |
| 属性 | `long InstanceId { get; init; }` | — |

### `UiNoArgs` {#type-gframework-game-abstractions-ui-uinoargs}

`public readonly struct UiNoArgs`

表示无参 UI 路由与对话框路由的空参数标记值类型，替代调用方手写的哑元类型（如 `int`）。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `UiNoArgs Value { get; }` | 获取无参路由使用的默认空参数实例。 |

### `UiOpenOptions` {#type-gframework-game-abstractions-ui-uiopenoptions}

`public sealed class UiOpenOptions`

单次打开 UI 路由时的可选表现策略覆盖，允许在不重复注册路由的前提下动态调整模态、层级、暂停与返回行为。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiOpenOptions()` | — |
| 属性 | `bool? AllowBack { get; init; }` | 获取可选的默认返回键关闭策略覆盖值；为 `null` 时沿用路由默认配置。 |
| 属性 | `bool? Modal { get; init; }` | 获取可选的模态覆盖值；为 `null` 时沿用路由默认配置。 |
| 属性 | `bool? PauseWhileVisible { get; init; }` | 获取可选的可见期间暂停策略覆盖值；为 `null` 时沿用路由默认配置。 |
| 属性 | `bool? PersistentOverlay { get; init; }` | 获取可选的常驻玩法覆盖层标记覆盖值；为 `null` 时沿用路由默认配置。 |
| 属性 | `int? Layer { get; init; }` | 获取可选的视觉层级覆盖值；为 `null` 时沿用路由默认配置。 |

### `UiOperationResult` {#type-gframework-game-abstractions-ui-uioperationresult}

`public readonly struct UiOperationResult`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiOperationResult(UiOperationStatus Status, UiInstanceHandle? Handle)` | — |
| 属性 | `UiInstanceHandle? Handle { get; init; }` | — |
| 属性 | `UiOperationStatus Status { get; init; }` | — |

### `UiOperationStatus` {#type-gframework-game-abstractions-ui-uioperationstatus}

`public enum UiOperationStatus`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Applied` | — |
| 字段 | `NoOp` | — |
| 字段 | `Rejected` | — |

### `UiRoute` {#type-gframework-game-abstractions-ui-uiroute}

`public sealed class UiRoute`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiRoute(string key, UiRouteOptions? options)` | — |

### `UiRoute<TArgs>` {#type-gframework-game-abstractions-ui-uiroute-1}

`public class UiRoute<TArgs>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiRoute(string key, UiRouteOptions? options)` | — |
| 属性 | `string Key { get; }` | — |
| 属性 | `UiRouteOptions Options { get; }` | — |

### `UiRouteKind` {#type-gframework-game-abstractions-ui-uiroutekind}

`public enum UiRouteKind`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Page` | — |
| 字段 | `Window` | — |

### `UiRouteOptions` {#type-gframework-game-abstractions-ui-uirouteoptions}

`public sealed class UiRouteOptions`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiRouteOptions()` | — |
| 属性 | `bool AllowBack { get; init; }` | — |
| 属性 | `bool AllowFlexiblePresentation { get; init; }` | — |
| 属性 | `bool AllowMultiple { get; init; }` | — |
| 属性 | `bool BlocksWorldActionInput { get; init; }` | — |
| 属性 | `bool BlocksWorldPointerInput { get; init; }` | — |
| 属性 | `bool ContinueProcessingWhenPaused { get; init; }` | — |
| 属性 | `bool Modal { get; init; }` | — |
| 属性 | `bool PauseWhileVisible { get; init; }` | — |
| 属性 | `bool PersistentOverlay { get; init; }` | — |
| 属性 | `bool RetainInstance { get; init; }` | — |
| 属性 | `bool? DismissOnScrimClick { get; init; }` | — |
| 属性 | `bool? ShowScrim { get; init; }` | — |
| 属性 | `int Layer { get; init; }` | — |
| 属性 | `PauseGroup PauseGroup { get; init; }` | — |
| 属性 | `UiInputActionMask CapturedActions { get; init; }` | — |
| 属性 | `UiRouteKind Kind { get; init; }` | — |

### `UiServiceExtensions` {#type-gframework-game-abstractions-ui-uiserviceextensions}

`public static class UiServiceExtensions`

为 `IUiService` 提供无参 `UiRoute` 与 `UiDialogRoute<T>` 导航扩展方法。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task<DialogResult<TResult>> ShowDialogAsync<TResult>(IUiService service, UiDialogRoute<TResult> route, CancellationToken cancellationToken)` | 显示一个无参对话框并在变更队列之外等待其关闭结果。 返回：对话框确认值或取消结果。 |
| 方法 | `Task<UiOperationResult> PushAsync(IUiService service, UiRoute route, CancellationToken cancellationToken)` | 压入一个无参页面，隐藏上一页面并保留其导航历史。 返回：操作结果与实例句柄。 |
| 方法 | `Task<UiOperationResult> ReplaceAsync(IUiService service, UiRoute route, CancellationToken cancellationToken)` | 准备无参页面并替换当前页面历史，保持独立窗口打开。 返回：操作结果与实例句柄。 |
| 方法 | `Task<UiOperationResult> ShowAsync(IUiService service, UiRoute route, CancellationToken cancellationToken)` | 显示一个无参独立窗口。 返回：操作结果与实例句柄。 |
| 方法 | `Task<UiOperationResult> ShowAsync(IUiService service, UiRoute route, UiOpenOptions? openOptions, CancellationToken cancellationToken)` | 使用可选单次表现覆盖显示一个无参独立窗口（支持开启弹性呈现的路由）。 返回：操作结果与实例句柄。 |

### `UiSnapshot` {#type-gframework-game-abstractions-ui-uisnapshot}

`public sealed class UiSnapshot`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiSnapshot(IReadOnlyList<UiViewSnapshot> Views, bool IsBusy, bool IsStopping)` | — |
| 属性 | `bool BlocksWorldActionInput { get; }` | — |
| 属性 | `bool BlocksWorldPointerInput { get; }` | — |
| 属性 | `bool IsBusy { get; init; }` | — |
| 属性 | `bool IsStopping { get; init; }` | — |
| 属性 | `IReadOnlyList<UiViewSnapshot> Views { get; init; }` | — |

### `UiStackSnapshot` {#type-gframework-game-abstractions-ui-uistacksnapshot}

`public sealed class UiStackSnapshot`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiStackSnapshot(IReadOnlyList<UiViewSnapshot> Views, bool IsBusy, bool IsStopping)` | — |
| 属性 | `bool BlocksWorldActionInput { get; }` | — |
| 属性 | `bool BlocksWorldPointerInput { get; }` | — |
| 属性 | `bool HasModal { get; }` | — |
| 属性 | `bool IsBusy { get; init; }` | — |
| 属性 | `bool IsStopping { get; init; }` | — |
| 属性 | `IReadOnlyList<UiViewSnapshot> Views { get; init; }` | — |
| 属性 | `UiViewSnapshot? TopVisibleView { get; }` | — |
| 方法 | `UiSnapshot ToUiSnapshot()` | — |
| 方法 | `UiStackSnapshot FromSnapshot(UiSnapshot snapshot)` | — |

### `UiViewContext` {#type-gframework-game-abstractions-ui-uiviewcontext}

`public class UiViewContext`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiViewContext(UiInstanceHandle handle, Func<CancellationToken, Task<UiOperationResult>> close)` | — |
| 属性 | `UiInstanceHandle Handle { get; }` | — |
| 方法 | `Task<UiOperationResult> CloseAsync(CancellationToken cancellationToken)` | — |

### `UiViewSnapshot` {#type-gframework-game-abstractions-ui-uiviewsnapshot}

`public sealed class UiViewSnapshot`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `UiViewSnapshot(UiInstanceHandle Handle, string RouteKey, UiRouteOptions Options, bool Visible, bool Active)` | — |
| 属性 | `bool Active { get; init; }` | — |
| 属性 | `bool Visible { get; init; }` | — |
| 属性 | `string RouteKey { get; init; }` | — |
| 属性 | `UiInstanceHandle Handle { get; init; }` | — |
| 属性 | `UiRouteOptions Options { get; init; }` | — |
