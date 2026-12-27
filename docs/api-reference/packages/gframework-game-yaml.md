---
title: "GFramework.Game.Yaml API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Game.Yaml."
packages:
  - "GeWuYou.GFramework.Game.Yaml"
doc_type: "reference"
generated: true
---

# GFramework.Game.Yaml {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Game.Yaml` |
| Assembly | `GFramework.Game.Yaml` |
| Target Frameworks | `net8.0;net9.0;net10.0` |
| Namespaces | 2 |
| Documented Types | 36 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Game.Config`](#ns-gframework-game-config) | 34 |
| [`GFramework.Game.Content`](#ns-gframework-game-content) | 2 |

## `GFramework.Game.Config` {#ns-gframework-game-config}

### `ConfigLoadExceptionFactory` {#type-gframework-game-config-configloadexceptionfactory}

负责在运行时配置系统内部构造结构化加载异常。 该工厂集中封装诊断字段填充，避免不同失败路径对同一语义产生不一致的消息和字段约定。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Create(ConfigLoadFailureKind failureKind, string tableName, string message, string configDirectoryPath, string yamlPath, string schemaPath, string displayPath, string referencedTableName, string rawValue, string detai...` | 创建一个包含结构化诊断信息的配置加载异常。 Returns: 构造完成的配置加载异常。 |

### `GameConfigBootstrap` {#type-gframework-game-config-gameconfigbootstrap}

提供官方的 C# 配置启动帮助器。 该类型负责把配置注册表、YAML 加载器与开发期热重载句柄收敛到一个长生命周期对象中， 让消费者项目可以通过一个稳定入口完成配置启动，而不是在多个脚本里重复拼装运行时细节。

> 生命周期转换会串行化执行，因此并发调用只会观察到已经提交完成的加载器与热重载句柄。 如果初始化或热重载启动在中途失败，当前实例会保留失败前的稳定状态，而不会公开半初始化对象。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameConfigBootstrap(GameConfigBootstrapOptions options)` | 使用指定选项创建配置启动帮助器。 |
| Property | `IsHotReloadEnabled` | 获取一个值，指示开发期热重载是否已启用。 只有当监听句柄已经成功创建并提交到当前生命周期后，该属性才会返回 `true`。 |
| Property | `IsInitialized` | 获取一个值，指示启动帮助器是否已经成功完成初次加载。 该状态只会在完整初始化链路（包括可选热重载启动）成功后才对外可见， 避免并发调用观察到半初始化生命周期。 |
| Property | `Loader` | 获取当前生效的 YAML 配置加载器。 只有在 `GameConfigBootstrap.InitializeAsync(CancellationToken)` 成功返回后该属性才可访问。 |
| Property | `Registry` | 获取当前配置生命周期共享的注册表。 默认情况下该实例由启动帮助器创建；如调用方传入自定义注册表，则返回同一个对象。 |
| Property | `RootPath` | 获取配置根目录。 |
| Method | `Dispose()` | 停止热重载并释放当前帮助器持有的资源。 |
| Method | `InitializeAsync(CancellationToken cancellationToken)` | 执行初次配置加载，并在需要时启动开发期热重载。 该方法只能成功调用一次，避免同一个生命周期对象在运行中被重新拼装为另一套加载约定。 Returns: 表示异步初始化流程的任务。 |
| Method | `StartHotReload(YamlConfigHotReloadOptions options)` | 启用开发期热重载。 该入口让调用方可以先完成一次确定性的初始加载，再按环境决定是否追加文件监听。 |
| Method | `StopHotReload()` | 停止开发期热重载并释放监听资源。 该方法是幂等的，允许启动层在销毁阶段无条件调用。 |

### `GameConfigBootstrapOptions` {#type-gframework-game-config-gameconfigbootstrapoptions}

描述官方配置启动帮助器的初始化约定。 该选项对象把配置根目录、表注册回调和热重载策略收敛到一个稳定入口， 让消费项目不必在多个启动脚本里重复拼装加载器细节。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ConfigureLoader` | 获取或设置用于配置 `YamlConfigLoader` 的回调。 调用方通常应在这里调用生成器产出的 `RegisterAllGeneratedConfigTables()`， 或显式注册当前场景所需的手写表定义。 |
| Property | `EnableHotReload` | 获取或设置是否在初次加载成功后立即启用开发期热重载。 |
| Property | `HotReloadOptions` | 获取或设置初始化阶段启用热重载时使用的选项。 当 `GameConfigBootstrapOptions.EnableHotReload` 为 `false` 时，该值会被忽略。 |
| Property | `Registry` | 获取或设置要复用的配置注册表。 为空时启动帮助器会创建默认的 `ConfigRegistry` 实例。 |
| Property | `RootPath` | 获取或设置配置根目录。 该路径会直接传给 `YamlConfigLoader` 作为 YAML 与 schema 的共同根目录。 |

### `GameConfigModule` {#type-gframework-game-config-gameconfigmodule}

Describes a game configuration registry and one asynchronous initial-load participant.

> The module is instance-bound. Initial load precedes normal components through explicit order -100.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameConfigModule(GameConfigBootstrapOptions options)` | Describes a game configuration registry and one asynchronous initial-load participant. |
| Property | `IsHotReloadEnabled` | Whether a development watcher is active. |
| Property | `IsInitialized` | Whether initial loading completed. |
| Property | `Loader` | The initialized YAML loader. |
| Property | `Registry` | The configured registry, populated before dependent participants start. |
| Method | `ConfigureServices(IServiceCollection)` | Inherited documentation. |
| Method | `StartHotReload(YamlConfigHotReloadOptions options)` | Starts explicit development hot reload after initial load. |
| Method | `StopHotReload()` | Stops the current watcher without disposing the registry owner. |

### `GameConfigModule.BootstrapEntry` {#type-gframework-game-config-gameconfigmodule-bootstrapentry}

One module-owned bootstrap selected during the description phase.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `BootstrapEntry(GameConfigBootstrap Bootstrap)` | One module-owned bootstrap selected during the description phase. |
| Property | `Bootstrap` | The resource that the lifetime group owns. |

### `GameConfigModule.ConfigLifetime` {#type-gframework-game-config-gameconfigmodule-configlifetime}

Starts multiple selected roots before ordinary components and owns their final release once.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ConfigLifetime(IEnumerable<BootstrapEntry> entries)` | Starts multiple selected roots before ordinary components and owns their final release once. |
| Method | `Destroy()` | Inherited documentation. |
| Method | `Dispose()` | Inherited documentation. |
| Method | `InitializeAsync(CancellationToken)` | Inherited documentation. |

### `YamlConfigAllowedValue` {#type-gframework-game-config-yamlconfigallowedvalue}

表示一个节点上声明的单个 `enum` 候选值。 该模型同时保留稳定比较键与原始 JSON 文本，分别供运行时匹配和诊断输出复用。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigAllowedValue(string comparableValue, string displayValue)` | 初始化一个枚举候选值模型。 |
| Property | `ComparableValue` | 获取用于运行时比较的稳定键。 |
| Property | `DisplayValue` | 获取用于诊断输出的原始 JSON 文本。 |

### `YamlConfigArrayConstraints` {#type-gframework-game-config-yamlconfigarrayconstraints}

表示一个数组节点上声明的元素数量、去重与 contains 匹配计数约束。 该模型与标量约束拆分保存，避免数组节点继续共享不适用的标量字段。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigArrayConstraints(int? minItems, int? maxItems, bool uniqueItems, YamlConfigArrayContainsConstraints containsConstraints)` | 初始化数组约束模型。 |
| Property | `ContainsConstraints` | 获取数组 contains 约束；未声明时返回空。 |
| Property | `MaxItems` | 获取最大元素数量约束。 |
| Property | `MinItems` | 获取最小元素数量约束。 |
| Property | `UniqueItems` | 获取是否要求数组元素唯一。 |

### `YamlConfigArrayContainsConstraints` {#type-gframework-game-config-yamlconfigarraycontainsconstraints}

表示数组节点声明的 `contains` 匹配约束。 该模型把 contains 子 schema 与匹配数量边界聚合在一起，避免数组节点再额外散落多组相关成员。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigArrayContainsConstraints(YamlConfigSchemaNode containsNode, int? minContains, int? maxContains)` | 初始化数组 contains 约束模型。 |
| Property | `ContainsNode` | 获取 contains 子 schema。 |
| Property | `MaxContains` | 获取最大匹配数量。 |
| Property | `MinContains` | 获取最小匹配数量；未显式声明时返回空，由调用方按默认值 1 解释。 |

### `YamlConfigConditionalSchemas` {#type-gframework-game-config-yamlconfigconditionalschemas}

表示一个对象节点上声明的 object-focused `if` / `then` / `else` 条件约束。 三个分支都共享父对象已声明字段集合，不会把分支 schema 扩展成新的生成类型形状。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigConditionalSchemas(YamlConfigSchemaNode ifSchema, YamlConfigSchemaNode thenSchema, YamlConfigSchemaNode elseSchema)` | 初始化条件分支约束模型。 |
| Property | `ElseSchema` | 获取条件未命中时需要满足的 schema。 |
| Property | `IfSchema` | 获取条件判断 schema。 |
| Property | `ThenSchema` | 获取条件命中时需要满足的 schema。 |

### `YamlConfigConstantValue` {#type-gframework-game-config-yamlconfigconstantvalue}

表示一个节点上声明的 `const` 约束。 该模型同时保留稳定比较键与原始 JSON 文本，分别供运行时匹配和诊断输出复用。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigConstantValue(string comparableValue, string displayValue)` | 初始化常量约束模型。 |
| Property | `ComparableValue` | 获取用于运行时比较的稳定键。 |
| Property | `DisplayValue` | 获取用于诊断输出的原始 JSON 常量文本。 |

### `YamlConfigHotReloadOptions` {#type-gframework-game-config-yamlconfighotreloadoptions}

描述开发期热重载的可选行为。 该选项对象集中承载回调和防抖等可扩展参数， 以避免后续继续在 `YamlConfigLoader.EnableHotReload(IConfigRegistry, YamlConfigHotReloadOptions)` 上堆叠额外重载。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `DebounceDelay` | 获取或设置文件系统事件的防抖延迟。 默认值为 200 毫秒，用于吸收编辑器保存时的短时间重复触发。 |
| Property | `OnTableReloaded` | 获取或设置单个配置表重载成功后的可选回调。 |
| Property | `OnTableReloadFailed` | 获取或设置单个配置表重载失败后的可选回调。 当失败来自加载器本身时，异常通常为 `ConfigLoadException`。 |

### `YamlConfigLoader` {#type-gframework-game-config-yamlconfigloader}

基于文件目录的 YAML 配置加载器。 该实现用于 Runtime MVP 的文本配置接入阶段，通过显式注册表定义描述要加载的配置域， 再在一次加载流程中统一解析并写入配置注册表。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigLoader(string rootPath)` | 使用指定配置根目录创建 YAML 配置加载器。 |
| Constructor | `YamlConfigLoader(string rootPath, Func<bool> canEnableHotReload, string hotReloadUnavailableMessage)` | 使用指定配置根目录与热重载可用性守卫创建 YAML 配置加载器。 |
| Property | `RegistrationCount` | 获取当前已注册的配置表定义数量。 |
| Property | `RootPath` | 获取配置根目录。 |
| Method | `EnableHotReload(IConfigRegistry registry, Action<string> onTableReloaded, Action<string, Exception> onTableReloadFailed, TimeSpan? debounceDelay)` | 启用开发期热重载。 该能力会监听已注册配置表对应的配置目录和 schema 文件，并在检测到文件变更后按表粒度重新加载。 重载失败时会保留注册表中的旧表，避免开发期错误配置直接破坏当前运行时状态。 Returns: 用于停止热重载监听的注销句柄。 |
| Method | `EnableHotReload(IConfigRegistry registry, YamlConfigHotReloadOptions options)` | 启用开发期热重载，并通过选项对象集中配置回调和防抖行为。 该入口用于减少继续堆叠位置参数重载的需要， 也为未来扩展过滤策略或日志钩子预留稳定形态。 Returns: 用于停止热重载监听的注销句柄。 |
| Method | `GetHotReloadWatcherCount(IDisposable session)` | 获取指定热重载会话当前持有的 `FileSystemWatcher` 实例数量，供测试验证按根目录复用的监听策略。 Returns: 活跃的文件系统监听器数量；非热重载会话返回 0。 |
| Method | `LoadAsync(IConfigRegistry, CancellationToken)` | Inherited documentation. |
| Method | `RegisterTable<TKey, TValue>(string tableName, string relativePath, Func<TValue, TKey> keySelector, IEqualityComparer<TKey> comparer)` | 注册一个 YAML 配置表定义。 主键提取逻辑由调用方显式提供，以避免在 Runtime MVP 阶段引入额外特性或约定推断。 Returns: 当前加载器实例，以便链式注册。 |
| Method | `RegisterTable<TKey, TValue>(string tableName, string relativePath, string schemaRelativePath, Func<TValue, TKey> keySelector, IEqualityComparer<TKey> comparer)` | 注册一个带 schema 校验的 YAML 配置表定义。 该重载会在 YAML 反序列化之前使用指定 schema 拒绝未知字段、缺失必填字段和基础类型错误， 以避免错误配置以默认值形式悄悄进入运行时。 Returns: 当前加载器实例，以便链式注册。 |
| Method | `RegisterTable<TKey, TValue>(YamlConfigTableRegistrationOptions<TKey, TValue> options)` | 使用选项对象注册一个 YAML 配置表定义。 该入口集中承载配置目录、schema 路径、主键提取器和比较器， 以避免未来继续为新增开关叠加更多重载。 Returns: 当前加载器实例，以便链式注册。 |
| Method | `WaitForHotReloadIdleAsync(IDisposable session, CancellationToken cancellationToken)` | 等待指定热重载会话当前所有在途后台重载任务结束，供测试确定性观察终态。 Returns: 所有在途后台任务退出时完成的任务。 |

### `YamlConfigLoader.CrossTableReferenceValidator` {#type-gframework-game-config-yamlconfigloader-crosstablereferencevalidator}

负责在所有注册项加载完成后执行跨表引用校验。 该阶段在真正写入注册表之前运行，确保任何缺失目标表、主键类型不兼容或目标行不存在的情况都会整体回滚。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Validate(IConfigRegistry registry, IReadOnlyCollection<YamlTableLoadResult> loadedTables)` | 使用本轮新加载结果与注册表中保留的旧表，一起验证跨表引用是否全部有效。 |

### `YamlConfigLoader.HotReloadSession` {#type-gframework-game-config-yamlconfigloader-hotreloadsession}

封装开发期热重载所需的文件监听与按表重载逻辑。 该会话只影响通过当前加载器注册的表，不尝试接管注册表中的其他来源数据。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HotReloadSession(string rootPath, IDeserializer deserializer, IConfigRegistry registry, IEnumerable<IYamlTableRegistration> registrations, IReadOnlyDictionary<string, IReadOnlyCollection<string>> initialDependencies...` | 初始化一个热重载会话并立即开始监听文件变更。 |
| Property | `WatcherCount` | 获取当前活跃的文件系统监听器数量。 |
| Method | `Dispose()` | 释放热重载会话持有的文件监听器与等待资源。 |
| Method | `WaitForIdleAsync(CancellationToken cancellationToken)` | 等待当前所有已排队的后台热重载任务结束并进入空闲态，供测试确定性观察终态。 Returns: 全部后台任务退出后完成的任务。 |

### `YamlConfigLoader.IYamlTableRegistration` {#type-gframework-game-config-yamlconfigloader-iyamltableregistration}

定义 YAML 配置表注册项的统一内部契约。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Name` | 获取配置表名称。 |
| Property | `RelativePath` | 获取相对配置根目录的子目录。 |
| Property | `SchemaRelativePath` | 获取相对配置根目录的 schema 文件路径；未启用 schema 校验时返回空。 |
| Method | `LoadAsync(string rootPath, IDeserializer deserializer, CancellationToken cancellationToken)` | 从指定根目录加载配置表。 Returns: 已加载的配置表结果。 |

### `YamlConfigLoader.YamlTableLoadResult` {#type-gframework-game-config-yamlconfigloader-yamltableloadresult}

表示单个注册项加载完成后的中间结果。 该结果同时携带配置表实例、schema 声明的依赖关系和 YAML 中提取出的实际引用，以便在批量提交前完成跨表一致性校验。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlTableLoadResult(string name, IConfigTable table, IReadOnlyCollection<string> referencedTableNames, IReadOnlyCollection<YamlConfigReferenceUsage> referenceUsages, Action<IConfigRegistry> register)` | 初始化一个表加载结果。 |
| Property | `Name` | 获取配置表名称。 |
| Property | `ReferencedTableNames` | 获取 schema 声明的依赖表名称集合。 |
| Property | `ReferenceUsages` | 获取 YAML 中提取出的实际引用集合。 |
| Property | `Table` | 获取已构建好的配置表。 |
| Method | `Register(IConfigRegistry registry)` | Commits the typed table only after the complete load batch has passed validation. |

### `YamlConfigLoader.YamlTableRegistration<TKey, TValue>` {#type-gframework-game-config-yamlconfigloader-yamltableregistration-2}

YAML 配置表注册项。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlTableRegistration(string name, string relativePath, string schemaRelativePath, Func<TValue, TKey> keySelector, IEqualityComparer<TKey> comparer)` | 初始化 YAML 配置表注册项。 |
| Property | `Name` | 获取配置表名称。 |
| Property | `RelativePath` | 获取相对配置根目录的子目录。 |
| Property | `SchemaRelativePath` | 获取相对配置根目录的 schema 文件路径；未启用 schema 校验时返回空。 |
| Method | `LoadAsync(string, IDeserializer, CancellationToken)` | Inherited documentation. |

### `YamlConfigNumericConstraints` {#type-gframework-game-config-yamlconfignumericconstraints}

表示标量节点上声明的数值范围与步进约束。 该类型只覆盖整数 / 浮点共享的关键字，避免字符串字段继续暴露不相关的成员。

> 初始化数值约束模型。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigNumericConstraints(double? minimum, double? maximum, double? exclusiveMinimum, double? exclusiveMaximum, double? multipleOf)` | 表示标量节点上声明的数值范围与步进约束。 该类型只覆盖整数 / 浮点共享的关键字，避免字符串字段继续暴露不相关的成员。 |
| Property | `ExclusiveMaximum` | 获取开区间最大值约束。 |
| Property | `ExclusiveMinimum` | 获取开区间最小值约束。 |
| Property | `Maximum` | 获取最大值约束。 |
| Property | `Minimum` | 获取最小值约束。 |
| Property | `MultipleOf` | 获取数值步进约束。 |

### `YamlConfigObjectConstraints` {#type-gframework-game-config-yamlconfigobjectconstraints}

表示一个对象节点上声明的属性数量约束、字段依赖约束、条件子 schema 与组合约束。 该模型将对象级约束与数组 / 标量约束拆开保存，避免运行时节点继续暴露无关成员。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigObjectConstraints(int? minProperties, int? maxProperties, IReadOnlyDictionary<string, IReadOnlyList<string>> dependentRequired, IReadOnlyDictionary<string, YamlConfigSchemaNode> dependentSchemas, IReadOnlyLi...` | 初始化对象约束模型。 |
| Property | `AllOfSchemas` | 获取对象内 `allOf` 组合约束。 每个条目都表示“当前对象还必须额外满足的 focused constraint block”。 |
| Property | `ConditionalSchemas` | 获取对象内 object-focused `if` / `then` / `else` 条件约束。 该模型会先用 `if` 试匹配当前对象，再只对命中的分支叠加 focused constraint block。 |
| Property | `DependentRequired` | 获取对象内字段依赖约束。 键表示“触发字段”，值表示“触发字段出现后还必须存在的同级字段集合”。 |
| Property | `DependentSchemas` | 获取对象内条件 schema 约束。 键表示“触发字段”，值表示“触发字段出现后当前对象还必须满足的额外 schema 子树”。 |
| Property | `MaxProperties` | 获取最大属性数量约束。 |
| Property | `MinProperties` | 获取最小属性数量约束。 |

### `YamlConfigReferenceUsage` {#type-gframework-game-config-yamlconfigreferenceusage}

表示单个 YAML 文件中提取出的跨表引用。 该模型保留源文件、字段路径和目标表等诊断信息，以便加载器在批量校验失败时给出可定位的错误。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigReferenceUsage(string yamlPath, string schemaPath, string propertyPath, string rawValue, string referencedTableName, YamlConfigSchemaPropertyType valueType)` | 初始化一个跨表引用使用记录。 |
| Property | `DisplayPath` | 获取便于诊断显示的字段路径。 |
| Property | `PropertyPath` | 获取声明引用的字段路径。 |
| Property | `RawValue` | 获取 YAML 中的原始标量值。 |
| Property | `ReferencedTableName` | 获取目标配置表名称。 |
| Property | `SchemaPath` | 获取定义该引用的 schema 文件路径。 |
| Property | `ValueType` | 获取引用值的 schema 标量类型。 |
| Property | `YamlPath` | 获取源 YAML 文件路径。 |

### `YamlConfigScalarConstraints` {#type-gframework-game-config-yamlconfigscalarconstraints}

聚合一个标量节点上声明的数值约束与字符串约束。 该包装层保留“标量字段有约束”的统一入口，同时把不同语义的约束分成更小的专用模型。

> 初始化标量约束模型。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigScalarConstraints(YamlConfigNumericConstraints numericConstraints, YamlConfigStringConstraints stringConstraints)` | 聚合一个标量节点上声明的数值约束与字符串约束。 该包装层保留“标量字段有约束”的统一入口，同时把不同语义的约束分成更小的专用模型。 |
| Property | `NumericConstraints` | 获取数值约束分组。 |
| Property | `StringConstraints` | 获取字符串约束分组。 |

### `YamlConfigSchema` {#type-gframework-game-config-yamlconfigschema}

表示已解析并可用于运行时校验的 JSON Schema。 该模型保留根节点与引用依赖集合，避免运行时引入完整 schema 引擎。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigSchema(string schemaPath, YamlConfigSchemaNode rootNode, IReadOnlyCollection<string> referencedTableNames)` | 初始化一个可用于运行时校验的 schema 模型。 |
| Property | `ReferencedTableNames` | 获取 schema 声明的目标引用表名称集合。 该信息用于热重载时推导受影响的依赖表闭包。 |
| Property | `RootNode` | 获取根节点模型。 |
| Property | `SchemaPath` | 获取 schema 文件路径。 |

### `YamlConfigSchemaNode` {#type-gframework-game-config-yamlconfigschemanode}

表示单个 schema 节点的最小运行时描述。 同一个模型同时覆盖对象、数组和标量，便于递归校验逻辑只依赖一种树结构。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `AllowedValues` | 获取节点允许值集合；未声明 `enum` 时返回空。 |
| Property | `ArrayConstraints` | 获取数组元素数量约束；未声明时返回空。 |
| Property | `ConstantValue` | 获取节点常量约束；未声明 `const` 时返回空。 |
| Property | `Constraints` | 获取标量范围与长度约束；未声明时返回空。 |
| Property | `ItemNode` | 获取数组元素节点；非数组节点时返回空。 |
| Property | `NegatedSchemaNode` | 获取节点声明的 `not` 子 schema；未声明时返回空。 |
| Property | `NodeType` | 获取节点类型。 |
| Property | `ObjectConstraints` | 获取对象属性数量约束；未声明时返回空。 |
| Property | `Properties` | 获取对象属性集合；非对象节点时返回空。 |
| Property | `ReferenceTableName` | 获取目标引用表名称；未声明跨表引用时返回空。 |
| Property | `RequiredProperties` | 获取对象必填属性集合；非对象节点时返回空。 |
| Property | `SchemaPathHint` | 获取用于诊断显示的 schema 路径提示。 当前节点本身不记录独立路径，因此对象校验会回退到所属根 schema 路径。 |
| Method | `CreateArray(YamlConfigSchemaNode itemNode, IReadOnlyCollection<YamlConfigAllowedValue> allowedValues, YamlConfigArrayConstraints arrayConstraints, string schemaPathHint)` | 创建数组节点描述。 Returns: 数组节点模型。 |
| Method | `CreateObject(IReadOnlyDictionary<string, YamlConfigSchemaNode> properties, IReadOnlyCollection<string> requiredProperties, YamlConfigObjectConstraints objectConstraints, string schemaPathHint)` | 创建对象节点描述。 Returns: 对象节点模型。 |
| Method | `CreateScalar(YamlConfigSchemaPropertyType nodeType, string referenceTableName, IReadOnlyCollection<YamlConfigAllowedValue> allowedValues, YamlConfigScalarConstraints constraints, string schemaPathHint)` | 创建标量节点描述。 Returns: 标量节点模型。 |
| Method | `WithAllowedValues(IReadOnlyCollection<YamlConfigAllowedValue> allowedValues)` | 基于当前节点复制一个只替换 `enum` 允许值集合的新节点。 Returns: 复制后的节点。 |
| Method | `WithConstantValue(YamlConfigConstantValue constantValue)` | 基于当前节点复制一个只替换常量约束的新节点。 Returns: 复制后的节点。 |
| Method | `WithNegatedSchemaNode(YamlConfigSchemaNode negatedSchemaNode)` | 基于当前节点复制一个只替换 `not` 子 schema 的新节点。 Returns: 复制后的节点。 |
| Method | `WithReferenceTable(string referenceTableName)` | 基于当前节点复制一个只替换引用表名称的新节点。 该方法用于把数组级别的 ref-table 语义挂接到元素节点上。 Returns: 复制后的节点。 |

### `YamlConfigSchemaPropertyType` {#type-gframework-game-config-yamlconfigschemapropertytype}

表示当前运行时 schema 校验器支持的属性类型。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Array` | 数组类型。 |
| Field | `Boolean` | 布尔类型。 |
| Field | `Integer` | 整数类型。 |
| Field | `Number` | 数值类型。 |
| Field | `Object` | 对象类型。 |
| Field | `String` | 字符串类型。 |

### `YamlConfigSchemaValidator` {#type-gframework-game-config-yamlconfigschemavalidator}

承载数组唯一性/contains/not 约束与可比较节点构造逻辑。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddUniqueReferenceUsages(ICollection<YamlConfigReferenceUsage> references, IEnumerable<YamlConfigReferenceUsage> matchedReferences)` | 将试匹配分支采集到的引用回写到外层集合，并按结构化标识去重。 |
| Method | `BuildComparableArrayValue(YamlNode node, YamlConfigSchemaNode schemaNode)` | 构建数组节点的可比较键。 数组仍保留元素顺序，因为 `uniqueItems` 只忽略对象字段顺序，不忽略数组顺序。 Returns: 数组节点的稳定比较键。 |
| Method | `BuildComparableConstantArrayValue(string tableName, string schemaPath, string propertyPath, string keywordName, JsonElement element, YamlConfigSchemaNode schemaNode)` | 构建数组常量的稳定比较键。 Returns: 数组常量的可比较键。 |
| Method | `BuildComparableConstantObjectValue(string tableName, string schemaPath, string propertyPath, string keywordName, JsonElement element, YamlConfigSchemaNode schemaNode)` | 构建对象常量的稳定比较键。 这里同样忽略 JSON 对象字段顺序，避免 schema 文本格式影响常量比较结果。 Returns: 对象常量的可比较键。 |
| Method | `BuildComparableConstantScalarValue(string tableName, string schemaPath, string propertyPath, string keywordName, JsonElement element, YamlConfigSchemaNode schemaNode)` | 构建标量常量的稳定比较键。 Returns: 标量常量的可比较键。 |
| Method | `BuildComparableConstantValue(string tableName, string schemaPath, string propertyPath, string keywordName, JsonElement element, YamlConfigSchemaNode schemaNode)` | 把 schema 中的 `const` JSON 值转换成与 YAML 运行时一致的比较键。 Returns: 可稳定比较的归一化键。 |
| Method | `BuildComparableNodeValue(YamlNode node, YamlConfigSchemaNode schemaNode)` | 将一个已通过结构校验的 YAML 节点归一化为可比较字符串。 该键同时服务于 `uniqueItems` 与 `const`， 因此要忽略对象字段顺序和字符串引号形式。 Returns: 可稳定比较的归一化键。 |
| Method | `BuildComparableObjectValue(YamlNode node, YamlConfigSchemaNode schemaNode)` | 构建对象节点的可比较键。 对象字段会先按属性名排序，避免 YAML 原始字段顺序影响 `uniqueItems` 的等价关系。 Returns: 对象节点的稳定比较键。 |
| Method | `BuildComparableScalarValue(YamlNode node, YamlConfigSchemaNode schemaNode)` | 构建标量节点的可比较键。 标量会沿用与 enum / 引用校验一致的归一化规则，避免数字格式和引号形式导致伪差异。 Returns: 标量节点的稳定比较键。 |
| Method | `BuildEnumDisplayValue(JsonElement element)` | 读取一个 `enum` 候选值的展示文本。 这里直接保留原始 JSON 字面量，避免字符串引号、对象字段顺序或数组结构在诊断中被二次格式化后丢失上下文。 Returns: 适合放入诊断消息的展示文本。 |
| Method | `BuildNestedSchemaPath(string propertyPath, string suffix)` | 为 `contains` / `not` / `dependentSchemas` 这类内联子 schema 构建稳定的诊断路径。 Returns: 带内联后缀的 schema 路径。 |
| Method | `CollectReferencedTableNames(YamlConfigSchemaNode node, ISet<string> referencedTableNames)` | 递归收集 schema 中声明的目标表名称。 |
| Method | `CollectScalarReferenceUsage(string, string, YamlConfigSchemaNode, ICollection<YamlConfigReferenceUsage>, string)` | 在标量值成功通过本地校验后，再把引用信息回写给外层收集器。 |
| Method | `CombineDisplayPath(string parentPath, string propertyName)` | 组合 YAML 诊断展示路径。 Returns: 组合后的路径。 |
| Method | `CombineSchemaPath(string parentPath, string propertyName)` | 组合 schema 中的逻辑路径，便于诊断时指出深层字段。 Returns: 组合后的路径。 |
| Method | `ContainsReferenceUsage(IEnumerable<YamlConfigReferenceUsage> references, YamlConfigReferenceUsage candidate)` | 判断外层引用集合中是否已经存在同一条引用使用记录。 Returns: 当集合中已存在语义相同的记录时返回 `true`。 |
| Method | `CountMatchingContainsItems(string tableName, string yamlPath, string displayPath, YamlSequenceNode sequenceNode, YamlConfigSchemaNode containsNode, ICollection<YamlConfigReferenceUsage> references)` | 统计当前数组中有多少元素满足 `contains` 子 schema。 非预期内部错误会继续抛出，只有正常的 schema 不匹配才会被当成“当前元素不计数”。 Returns: 匹配 `contains` 子 schema 的元素数量。 |
| Method | `CreateNumericScalarConstraints(double? minimum, double? maximum, double? exclusiveMinimum, double? exclusiveMaximum, double? multipleOf)` | 根据已读取的数值关键字创建数值约束对象。 该分组让调用方不必再维护一个超过 Sonar 默认阈值的长参数构造函数。 Returns: 数值约束对象；未声明任何数值约束时返回空。 |
| Method | `CreateParsedNodeForType(string, string, string, JsonElement, string, string, bool)` | 根据声明的 schema 类型分派到对应的节点解析器。 |
| Method | `CreateScalarNode(string tableName, string schemaPath, string propertyPath, YamlConfigSchemaPropertyType nodeType, JsonElement element, string referenceTableName)` | 创建标量节点，并在解析阶段就完成 enum 与引用约束的兼容性检查。 Returns: 标量节点模型。 |
| Method | `CreateStringScalarConstraints(int? minLength, int? maxLength, string pattern, YamlConfigStringFormatConstraint formatConstraint)` | 根据已读取的字符串关键字创建字符串约束对象。 正则会在 schema 解析阶段预编译，字符串 format 也会先归一化成共享枚举， 避免每次校验都重新解释 schema 原文。 Returns: 字符串约束对象；未声明任何字符串约束时返回空。 |
| Method | `DescribeObjectSchemaTarget(string propertyPath)` | 为对象级 schema 关键字构造稳定的诊断主体。 根对象不会再显示为空字符串属性名，避免坏 schema 诊断出现 `Property ''` 之类的文本。 Returns: 用于错误消息的对象主体描述。 |
| Method | `DescribeObjectSchemaTargetInClause(string propertyPath)` | 为插入句中位置的对象级 schema 关键字构造稳定描述。 这里只调整语法前缀大小写，不改变真实字段路径，避免诊断消息把 schema 作者声明的大小写一起改写。 Returns: 可直接拼接到句中介词后的对象主体描述。 |
| Method | `DescribeYamlNodeForDiagnostics(YamlNode node, YamlConfigSchemaNode schemaNode)` | 为唯一性诊断提取一个可读的节点摘要。 Returns: 诊断摘要。 |
| Method | `EnsureReferenceKeywordIsSupported(string tableName, string schemaPath, string propertyPath, YamlConfigSchemaPropertyType propertyType, string referenceTableName)` | 验证哪些 schema 类型允许声明跨表引用。 |
| Method | `GetDiagnosticPath(string path)` | 将内部路径转换为适合放入诊断对象的可选字段路径。 Returns: 可用于诊断的路径；根节点时返回空。 |
| Method | `GetObjectConstraintSubject(string)` | 为对象约束构造统一的诊断主语，保证根对象与嵌套对象的错误消息格式一致。 |
| Method | `GetObjectMappingNode(string, string, string, YamlNode, YamlConfigSchemaNode)` | 确认当前 YAML 节点确实是对象节点，避免后续属性枚举阶段再做重复判空与类型判断。 |
| Method | `GetScalarNodeOrThrow(string, string, string, YamlNode, YamlConfigSchemaNode)` | 确认 schema 期望的节点在 YAML 中仍然表现为标量。 |
| Method | `GetScalarValueOrThrow(string, string, string, YamlScalarNode, YamlConfigSchemaNode)` | 读取标量文本值，并把 YAML 显式 null 与普通空字符串区分开。 |
| Method | `GetTypeName(YamlConfigSchemaPropertyType type)` | 获取 schema 类型的可读名称，用于错误信息。 Returns: 可读类型名。 |
| Method | `IsMultipleOf(string normalizedValue, double value, double divisor)` | 判断数值是否满足 `multipleOf`。 优先按十进制字面量做精确整倍数判断， 以同时避免 0.1 / 0.01 这类十进制步进的伪失败和大数量级非整倍数的伪通过； 只有当值超出精确十进制路径时才退回双精度容差比较。 Returns: 是否满足整倍数关系。 |
| Method | `IsStringScalar(string tag)` | 判断当前标量是否应按字符串处理。 这里显式排除 YAML 的数字、布尔和 null 标签，避免未加引号的值被当成字符串混入运行时。 Returns: 是否为字符串标量。 |
| Method | `Load(string tableName, string schemaPath)` | 从磁盘同步加载并解析一个 JSON Schema 文件。 Returns: 解析后的 schema 模型。 |
| Method | `LoadAsync(string tableName, string schemaPath, CancellationToken cancellationToken)` | 从磁盘加载并解析一个 JSON Schema 文件。 Returns: 解析后的 schema 模型。 |
| Method | `MatchesSupportedDateFormat(string value)` | 判断字符串是否满足共享支持的 `date` 格式。 这里固定采用 `yyyy-MM-dd`，避免文化区域或宽松解析导致工具与运行时漂移。 Returns: 当前值是否是合法日期。 |
| Method | `MatchesSupportedDateTimeFormat(string value)` | 判断字符串是否满足共享支持的 `date-time` 格式。 该格式固定要求显式时区偏移，避免消费者误把本地时区文本当成跨进程稳定配置。 Returns: 当前值是否是合法时间戳。 |
| Method | `MatchesSupportedDurationFormat(string value)` | 判断字符串是否满足共享支持的 `duration` 格式。 当前共享子集只接受 day-time duration：可声明 `D/H/M/S`，秒允许小数， 但拒绝 `Y` / `M(月)` / `W` 等依赖日历语义的部分， 避免不同宿主对“一个月/一年到底多长”出现解释漂移。 Returns: 当前值是否是合法持续时间文本。 |
| Method | `MatchesSupportedStringFormat(string value, YamlConfigStringFormatKind formatKind)` | 判断一个字符串是否满足当前共享支持的 format 子集。 这里只接受 Runtime / Generator / Tooling 三端都能稳定解释的格式， 避免把 JSON Schema 的开放格式名直接当成“全部支持”。 Returns: 当前字符串是否满足指定 format。 |
| Method | `MatchesSupportedTimeFormat(string value)` | 判断字符串是否满足共享支持的 `time` 格式。 该格式固定要求显式时区偏移，并只接受 24 小时制的合法时分秒文本， 避免不同宿主对“time-only + offset”解析默认日期或时区时产生漂移。 Returns: 当前值是否是合法时间文本。 |
| Method | `MatchesSupportedUriFormat(string value)` | 判断字符串是否满足共享支持的 `uri` 格式。 这里要求输入显式包含 scheme，避免把普通路径意外解释成平台相关的绝对 URI。 Returns: 当前值是否是合法绝对 URI。 |
| Method | `NormalizeKeywordScalarValue(string tableName, string schemaPath, string propertyPath, string keywordName, YamlConfigSchemaPropertyType expectedType, JsonElement item)` | 将 schema 关键字中的标量值归一化到运行时比较字符串。 Returns: 归一化后的字符串值。 |
| Method | `NormalizeScalarValue(YamlConfigSchemaPropertyType expectedType, string value)` | 将 YAML 标量值规范化成运行时比较格式。 Returns: 归一化后的字符串。 |
| Method | `ParseAllOfConstraints(string tableName, string schemaPath, string propertyPath, JsonElement element, IReadOnlyDictionary<string, YamlConfigSchemaNode> properties)` | 解析对象节点声明的 `allOf` 组合约束。 当前实现仅接受 object-typed 内联 schema，并把每个条目当成 focused constraint block 叠加到当前对象上，而不是参与属性合并或改变生成类型形状。 Returns: 归一化后的 allOf schema 列表；未声明或为空时返回空。 |
| Method | `ParseAllOfSchemaConstraint(string tableName, string schemaPath, string propertyPath, JsonElement allOfSchemaElement, int allOfIndex, IReadOnlyDictionary<string, YamlConfigSchemaNode> properties)` | 解析 `allOf` 中的单个 object-focused schema 条目。 每个条目只允许约束父对象已声明的字段，并且必须保持 object-typed 语义。 Returns: 解析后的 object-typed schema。 |
| Method | `ParseArrayConstraints(string tableName, string schemaPath, string propertyPath, JsonElement element)` | 解析数组节点支持的元素数量、去重与 `contains` 匹配数量约束。 Returns: 数组约束模型；未声明时返回空。 |
| Method | `ParseArrayContainsConstraints(string tableName, string schemaPath, string propertyPath, JsonElement element)` | 解析数组节点声明的 `contains` 约束及其匹配数量边界。 运行时会把 `contains` 解析成独立的 schema 子树，后续逐项复用同一套递归校验逻辑判断“是否匹配”。 Returns: 数组 contains 约束模型；未声明时返回空。 |
| Method | `ParseArrayNode(string tableName, string schemaPath, string propertyPath, JsonElement element, string referenceTableName)` | 解析数组节点。 当前子集支持标量数组和对象数组，不支持数组嵌套数组。 当数组声明跨表引用时，会把引用语义挂到元素节点上，便于后续逐项校验。 Returns: 数组节点模型。 |
| Method | `ParseComparableNumericValue(string tableName, string yamlPath, string displayPath, string rawValue, string normalizedValue, YamlConfigSchemaNode schemaNode)` | 将归一化后的数值文本还原为双精度值，用于统一后续区间比较。 Returns: 可比较的双精度值。 |
| Method | `ParseConditionalObjectSchema(string tableName, string schemaPath, string propertyPath, string conditionalSchemaPath, string keywordName, JsonElement conditionalSchemaElement, IReadOnlyDictionary<string, YamlConfigSche...` | 解析单个条件分支的 object-focused 内联 schema。 Returns: 解析后的 object-typed schema。 |
| Method | `ParseConditionalSchemasConstraints(string tableName, string schemaPath, string propertyPath, JsonElement element, IReadOnlyDictionary<string, YamlConfigSchemaNode> properties)` | 解析对象节点声明的 object-focused `if` / `then` / `else` 条件约束。 当前共享子集要求三段内联 schema 都保持 object-typed focused block 语义， 既允许根据 sibling 值切换约束分支，又避免把条件 schema 扩展成新的生成类型形状。 Returns: 归一化后的条件约束；未声明时返回空。 |
| Method | `ParseConstantValue(string tableName, string schemaPath, string propertyPath, JsonElement element, YamlConfigSchemaNode schemaNode)` | 解析 `const`，并把 schema 常量预归一化成与运行时 YAML 相同的稳定比较键。 这样运行时只需要复用现有递归比较逻辑，而不必在每次加载时重新解释 JSON 常量。 Returns: 常量约束模型；未声明时返回空。 |
| Method | `ParseDependentRequiredConstraint(string tableName, string schemaPath, string propertyPath, JsonProperty dependency, IReadOnlyDictionary<string, YamlConfigSchemaNode> properties)` | 解析单个 `dependentRequired` 触发字段的依赖目标列表。 触发字段和目标字段必须都来自父对象已声明属性；重复目标会被去重以保持运行时约束稳定。 Returns: 去重后的依赖目标列表。 |
| Method | `ParseDependentRequiredConstraints(string tableName, string schemaPath, string propertyPath, JsonElement element, IReadOnlyDictionary<string, YamlConfigSchemaNode> properties)` | 解析对象节点声明的 `dependentRequired` 依赖关系。 该关键字只表达“当触发字段出现时，还必须同时声明哪些同级字段”， 因此这里会把触发字段与依赖字段都限制在当前对象已声明的属性集合内， 避免运行时与工具链对无效键名各自做隐式容错。 Returns: 归一化后的依赖关系表；未声明或只有空依赖时返回空。 |
| Method | `ParseDependentRequiredTargetName(string tableName, string schemaPath, string propertyPath, string dependencyName, JsonElement dependencyTarget, IReadOnlyDictionary<string, YamlConfigSchemaNode> properties)` | 读取并校验 `dependentRequired` 的单个目标字段名。 目标必须是非空字符串并已在同一个对象 schema 中声明，避免依赖关系指向不可满足字段。 Returns: 已校验的依赖目标字段名。 |
| Method | `ParseDependentSchemaConstraint(string tableName, string schemaPath, string propertyPath, JsonProperty dependency, IReadOnlyDictionary<string, YamlConfigSchemaNode> properties)` | 解析单个 `dependentSchemas` 触发字段关联的 object-typed schema。 触发字段必须属于当前对象，关联 schema 继续通过通用节点解析流程获得完整约束模型。 Returns: 解析后的 object-typed 条件 schema。 |
| Method | `ParseDependentSchemasConstraints(string tableName, string schemaPath, string propertyPath, JsonElement element, IReadOnlyDictionary<string, YamlConfigSchemaNode> properties)` | 解析对象节点声明的 `dependentSchemas` 条件 schema。 当前实现把它作为“当触发字段出现时，当前对象还必须额外满足一段内联 schema”来解释， 因此触发字段仍限制在当前对象已声明的属性内，而具体约束则继续复用现有递归节点解析逻辑。 Returns: 归一化后的触发字段到条件 schema 的映射；未声明时返回空。 |
| Method | `ParseEnumValues(string tableName, string schemaPath, string propertyPath, JsonElement element, YamlConfigSchemaNode schemaNode, string keywordName)` | 解析 `enum`，并在读取阶段将每个候选值预归一化成与运行时 YAML 相同的稳定比较键。 这样对象、数组和标量节点都可以复用同一套匹配逻辑，而不必在每次加载时重新解释 schema 字面量。 Returns: 归一化后的允许值集合；未声明时返回空。 |
| Method | `ParseLoadedSchema(string tableName, string schemaPath, string schemaText)` | 解析已读取到内存中的 schema 文本，并构造运行时最小模型。 Returns: 解析后的 schema 模型。 |
| Method | `ParseNegatedSchemaNode(string tableName, string schemaPath, string propertyPath, JsonElement element)` | 解析节点上的 `not` 约束。 该子 schema 继续复用同一套节点解析逻辑，保证 Runtime / Generator / Tooling 对深层结构与格式白名单的解释保持一致。 Returns: 解析后的 negated schema；未声明时返回空。 |
| Method | `ParseNode(string tableName, string schemaPath, string propertyPath, JsonElement element, bool isRoot)` | 递归解析 schema 节点，使运行时只保留校验真正需要的最小结构信息。 Returns: 可用于运行时校验的节点模型。 |
| Method | `ParseObjectConstraints(string tableName, string schemaPath, string propertyPath, JsonElement element, IReadOnlyDictionary<string, YamlConfigSchemaNode> properties)` | 解析对象节点支持的属性数量约束与对象关键字约束。 Returns: 对象约束模型；未声明时返回空。 |
| Method | `ParseObjectNode(string tableName, string schemaPath, string propertyPath, JsonElement element, bool isRoot)` | 解析对象节点，保留属性字典与必填集合，以便后续递归校验时逐层定位错误。 Returns: 对象节点模型。 |
| Method | `ParseObjectSchemaNode(string tableName, string schemaPath, string propertyPath, JsonElement element, string referenceTableName, bool isRoot)` | 解析对象类型 schema，并在进入对象节点解析前先校验 ref-table 是否兼容。 Returns: 对象节点模型。 |
| Method | `ParseOptionalConditionalObjectSchema(string tableName, string schemaPath, string propertyPath, string keywordName, bool hasKeyword, JsonElement keywordElement, IReadOnlyDictionary<string, YamlConfigSchemaNode> propert...` | 解析可选的 `then` 或 `else` 条件分支。 未声明的分支保留为空，声明的分支必须通过 object-focused schema 校验。 Returns: 解析后的条件分支；未声明时返回空。 |
| Method | `ParseScalarConstraints(string tableName, string schemaPath, string propertyPath, JsonElement element, YamlConfigSchemaPropertyType nodeType)` | 解析标量字段支持的范围、长度与模式约束。 当前共享子集支持： `integer/number` 上的 `minimum/maximum/exclusiveMinimum/exclusiveMaximum`， 以及 `string` 上的 `minLength/maxLength/pattern/format`。 Returns: 解析后的约束模型；未声明时返回空。 |
| Method | `ResolveNodeTypeName(string, string, string, JsonElement)` | 解析 schema 节点声明的类型名称，并在缺失或类型错误时立刻给出定位清晰的诊断。 |
| Method | `ScaleDecimalSignificand(BigInteger significand, int currentScale, int targetScale)` | 将十进制有效数字放大到目标尺度，便于在同一量纲下执行整数取模。 Returns: 放大到目标尺度后的有效数字。 |
| Method | `TryGetObjectOnlyKeywordName(JsonElement element)` | 返回当前节点上声明的“仅对象可用”关键字名称。 Returns: 命中的关键字名称；未命中时返回空。 |
| Method | `TryGetReferenceTableName(string tableName, string schemaPath, string propertyPath, JsonElement element)` | 解析跨表引用目标表名称。 Returns: 目标表名称；未声明时返回空。 |
| Method | `TryGetUnsupportedArrayShapeKeywordName(JsonElement element)` | 返回当前节点声明的首个未支持数组形状关键字。 Returns: 命中的关键字名称；未声明时返回空。 |
| Method | `TryGetUnsupportedCombinatorKeywordName(JsonElement element)` | 返回当前节点声明的首个未支持组合关键字。 Returns: 命中的关键字名称；未声明时返回空。 |
| Method | `TryGetUnsupportedOpenObjectKeywordName(JsonElement element)` | 返回当前节点声明的首个未支持开放对象关键字。 Returns: 命中的关键字名称；未声明时返回空。 |
| Method | `TryIsExactDecimalMultiple(string valueText, double divisor, ref bool isMultiple)` | 尝试按十进制字面量精确判断 `multipleOf`。 该路径直接对齐 YAML / JSON 中常见的有限十进制写法， 避免双精度舍入把明显的非整倍数误判为合法。 Returns: 是否成功进入精确十进制判断路径。 |
| Method | `TryMapSupportedStringFormat(string formatName, ref YamlConfigStringFormatKind kind)` | 将 schema 原文中的 format 名称映射为运行时共享枚举。 映射阶段统一使用大小写敏感比较，避免同一 schema 在不同环境下被“宽松容错”解释成不同语义。 Returns: 当前格式是否属于共享支持子集。 |
| Method | `TryMatchSchemaNode(string tableName, string yamlPath, string displayPath, YamlNode node, YamlConfigSchemaNode schemaNode, ICollection<YamlConfigReferenceUsage> references, bool allowUnknownObjectProperties)` | 判断当前 YAML 节点是否满足给定 schema 子树。 contains / not 都通过该路径复用主校验逻辑，因此普通约束失败会返回 `false`， 但内部意外状态仍会继续抛出。 Returns: 当前节点是否匹配指定 schema 子树。 |
| Method | `TryParseArrayLengthConstraint(string tableName, string schemaPath, string propertyPath, JsonElement element, string keywordName)` | 读取数组元素数量约束。 Returns: 数组元素数量约束；未声明时返回空。 |
| Method | `TryParseExactDecimal(string text, ref BigInteger significand, ref int scale)` | 将有限十进制或科学计数法文本拆成“整数有效数字 + 十进制位数”形式。 这样可以把整倍数判断转成同一尺度下的整数取模，避免浮点误差参与计算。 Returns: 是否成功解析为有限十进制数。 |
| Method | `TryParseFormatConstraint(string tableName, string schemaPath, string propertyPath, JsonElement element, YamlConfigSchemaPropertyType nodeType)` | 读取字符串 format 约束。 运行时只接受当前三端共享并已验证收益的稳定子集，避免把开放格式名误当成“全部支持”。 Returns: 归一化后的 format 约束；未声明时返回空。 |
| Method | `TryParseLengthConstraint(string tableName, string schemaPath, string propertyPath, JsonElement element, YamlConfigSchemaPropertyType nodeType, string keywordName)` | 读取字符串长度约束。 Returns: 长度约束；未声明时返回空。 |
| Method | `TryParseMultipleOfConstraint(string tableName, string schemaPath, string propertyPath, JsonElement element, YamlConfigSchemaPropertyType nodeType)` | 读取 `multipleOf` 约束。 Returns: 步进约束；未声明时返回空。 |
| Method | `TryParseNumericConstraint(string tableName, string schemaPath, string propertyPath, JsonElement element, YamlConfigSchemaPropertyType nodeType, string keywordName)` | 读取数值区间约束。 Returns: 数值约束；未声明时返回空。 |
| Method | `TryParseObjectPropertyCountConstraint(string tableName, string schemaPath, string propertyPath, JsonElement element, string keywordName)` | 读取对象属性数量约束。 Returns: 属性数量约束；未声明时返回空。 |
| Method | `TryParsePatternConstraint(string tableName, string schemaPath, string propertyPath, JsonElement element, YamlConfigSchemaPropertyType nodeType)` | 读取字符串正则约束。 Returns: 正则模式；未声明时返回空。 |
| Method | `TryParseUniqueItemsConstraint(string tableName, string schemaPath, string propertyPath, JsonElement element)` | 读取数组去重约束。 Returns: 是否启用 `uniqueItems`。 |
| Method | `Validate(string tableName, YamlConfigSchema schema, string yamlPath, string yamlText)` | 使用已解析的 schema 校验 YAML 文本。 |
| Method | `ValidateAllOfSchemas(string, string, string, YamlMappingNode, YamlConfigSchemaNode, YamlConfigObjectConstraints, ICollection<YamlConfigReferenceUsage>, string)` | 逐条校验 allOf 约束，保持与 dependentSchemas 相同的 focused object 匹配语义。 |
| Method | `ValidateAllowedValues(string tableName, string yamlPath, string displayPath, YamlNode node, YamlConfigSchemaNode schemaNode)` | 校验节点值是否命中声明的 `enum` 集合。 该实现与 `const` 共享同一套可比较键，保证对象字段顺序、数组顺序和数值归一化语义稳定一致。 |
| Method | `ValidateAndCollectReferences(string tableName, YamlConfigSchema schema, string yamlPath, string yamlText)` | 使用已解析的 schema 校验 YAML 文本，并提取声明过的跨表引用。 该方法让结构校验与引用采集共享同一份 YAML 解析结果，避免加载器重复解析同一文件。 Returns: 当前 YAML 文件中声明的跨表引用集合。 |
| Method | `ValidateArrayConstraints(string tableName, string yamlPath, string displayPath, int itemCount, YamlConfigSchemaNode schemaNode)` | 校验数组值是否满足元素数量约束。 |
| Method | `ValidateArrayContainsConstraints(string tableName, string yamlPath, string displayPath, YamlSequenceNode sequenceNode, YamlConfigSchemaNode schemaNode, ICollection<YamlConfigReferenceUsage> references)` | 校验数组是否满足 `contains` 声明的匹配数量边界。 该实现会对每个数组项复用同一套递归校验逻辑做“非抛出式匹配”，避免 contains 与主校验链各自维护不同的 schema 解释规则。 |
| Method | `ValidateArrayNode(string tableName, string yamlPath, string displayPath, YamlNode node, YamlConfigSchemaNode schemaNode, ICollection<YamlConfigReferenceUsage> references, bool allowUnknownObjectProperties)` | 校验数组节点，并递归验证每个元素。 |
| Method | `ValidateArrayUniqueItemsConstraint(string tableName, string yamlPath, string displayPath, YamlSequenceNode sequenceNode, YamlConfigSchemaNode schemaNode)` | 校验数组是否满足去重约束。 |
| Method | `ValidateConditionalObjectSchemas(string, string, string, YamlMappingNode, YamlConfigSchemaNode, YamlConfigObjectConstraints, ICollection<YamlConfigReferenceUsage>, string)` | 执行对象级 if/then/else 约束，并沿用 focused matcher 允许条件 schema 只声明关注字段。 |
| Method | `ValidateConditionalSchemaBranch(string, string, string, YamlMappingNode, YamlConfigSchemaNode, ICollection<YamlConfigReferenceUsage>, string, bool, YamlConfigSchemaNode, string, string)` | 校验 if/then/else 的单个分支，并在条件命中但分支未通过时提供统一诊断。 |
| Method | `ValidateConditionalSchemaKeywordPresence(string tableName, string schemaPath, string propertyPath, bool hasIf, bool hasThen, bool hasElse)` | 校验 object-focused 条件关键字的组合关系。 `then` 与 `else` 只能跟随 `if`，而单独的 `if` 没有可执行分支。 |
| Method | `ValidateConstantValue(string tableName, string yamlPath, string displayPath, YamlNode node, YamlConfigSchemaNode schemaNode)` | 校验节点值是否满足 `const` 约束。 该检查复用与 `uniqueItems` 相同的稳定比较键，保证对象字段顺序、数字字面量和布尔大小写不会造成伪差异。 |
| Method | `ValidateCore(string tableName, YamlConfigSchema schema, string yamlPath, string yamlText, ICollection<YamlConfigReferenceUsage> references)` | 执行共享的 YAML 结构校验流程，并按需收集跨表引用。 这样 `YamlConfigSchemaValidator.Validate(string, YamlConfigSchema, string, string)` 可以复用同一条校验链路，同时避免为“不关心引用结果”的调用方分配临时列表。 |
| Method | `ValidateDependentRequiredConstraints(string, string, string, YamlConfigSchemaNode, YamlConfigObjectConstraints, HashSet<string>)` | 使用已见 sibling 集合校验 dependentRequired，确保对象主路径与试匹配路径共用同一判定语义。 |
| Method | `ValidateDependentSchemas(string, string, string, YamlMappingNode, YamlConfigSchemaNode, YamlConfigObjectConstraints, ICollection<YamlConfigReferenceUsage>, HashSet<string>, string)` | 在触发字段出现时，以 focused matcher 语义试跑 dependentSchemas。 |
| Method | `ValidateInlineObjectSchemaPropertiesAgainstParentObject(string tableName, string schemaPath, string propertyPath, string inlineSchemaPath, string entryLabel, JsonElement inlineSchemaElement, IReadOnlyDictionary<string...` | 校验 object-focused 内联 schema 的 `properties` 只引用父对象字段。 focused block 不负责声明新字段，所以任何父对象未声明字段都会在 schema 加载时被拒绝。 |
| Method | `ValidateInlineObjectSchemaTargetsAgainstParentObject(string tableName, string schemaPath, string propertyPath, string inlineSchemaPath, string entryLabel, JsonElement inlineSchemaElement, IReadOnlyDictionary<string, Y...` | 验证 object-focused 内联 schema 只约束父对象已经声明过的同级字段。 当前 shared subset 不会把 focused block 内字段并回父对象形状，因此这里会提前拒绝 “在 focused block 里引入父对象未声明字段”的不可满足 schema。 |
| Method | `ValidateInlineRequiredPropertiesAgainstParentObject(string tableName, string schemaPath, string propertyPath, string inlineSchemaPath, string entryLabel, JsonElement inlineSchemaElement, IReadOnlyDictionary<string, Ya...` | 校验 object-focused 内联 schema 的 `required` 只引用父对象字段。 该校验在加载期暴露不可满足的条件块，而不是等到运行时才发现无效字段名。 |
| Method | `ValidateInlineRequiredPropertyAgainstParentObject(string tableName, string schemaPath, string propertyPath, string inlineSchemaPath, string entryLabel, JsonElement requiredProperty, IReadOnlyDictionary<string, YamlCon...` | 校验 object-focused 内联 schema 的单个 `required` 字段名。 字段名必须是非空字符串并且属于父对象声明范围，保持条件块与父对象形状一致。 |
| Method | `ValidateNegatedSchemaConstraint(string tableName, string yamlPath, string displayPath, YamlNode node, YamlConfigSchemaNode schemaNode)` | 校验节点是否命中了 `not` 声明的禁用 schema。 与 contains 不同，not 会沿用主校验链的严格对象语义，避免把“声明属性子集”误当成完整命中。 |
| Method | `ValidateNode(string tableName, string yamlPath, string displayPath, YamlNode node, YamlConfigSchemaNode schemaNode, ICollection<YamlConfigReferenceUsage> references, bool allowUnknownObjectProperties)` | 递归校验 YAML 节点。 每层都带上逻辑字段路径，这样深层对象与数组元素的错误也能直接定位。 |
| Method | `ValidateNumericConstraintRange(string tableName, string schemaPath, string propertyPath, double? minimum, double? maximum, double? exclusiveMinimum, double? exclusiveMaximum)` | 校验数值上下界组合不会形成空区间。 这里把闭区间与开区间统一折算为最强边界，避免 schema 进入“无任何合法值”的状态。 |
| Method | `ValidateNumericLowerBounds(string, string, string, string, YamlConfigSchemaNode, YamlConfigNumericConstraints, double)` | 校验数值的最小值与开区间下界。 |
| Method | `ValidateNumericMultipleOfConstraint(string, string, string, string, string, YamlConfigSchemaNode, YamlConfigNumericConstraints, double)` | 校验数值是否满足 multipleOf 步进约束。 |
| Method | `ValidateNumericScalarConstraints(string tableName, string yamlPath, string displayPath, string rawValue, string normalizedValue, YamlConfigSchemaNode schemaNode, YamlConfigNumericConstraints constraints)` | 校验数值标量的区间与步进约束。 该方法把解析失败、闭区间、开区间和步进诊断集中到数值路径，避免主调度方法继续增长。 |
| Method | `ValidateNumericUpperBounds(string, string, string, string, YamlConfigSchemaNode, YamlConfigNumericConstraints, double)` | 校验数值的最大值与开区间上界。 |
| Method | `ValidateObjectConstraints(string tableName, string yamlPath, string displayPath, YamlMappingNode mappingNode, HashSet<string> seenProperties, YamlConfigSchemaNode schemaNode, ICollection<YamlConfigReferenceUsage> refe...` | 校验对象节点声明的数量约束与条件对象约束。 该阶段除了检查 `minProperties` / `maxProperties`，还会复用同一份 sibling 集合处理 `dependentRequired`，并在 `dependentSchemas` 命中时以 focused constraint block 语义 对整个 `mappingNode` 做额外试匹配；若声明了 object-focused `if` / `then` / `else`，则先按同样的 focused matcher 判断条件分支，再只对命中的分支追加约束。 |
| Method | `ValidateObjectNode(string tableName, string yamlPath, string displayPath, YamlNode node, YamlConfigSchemaNode schemaNode, ICollection<YamlConfigReferenceUsage> references, bool allowUnknownObjectProperties)` | 校验对象节点，同时处理重复字段、未知字段和深层必填字段。 |
| Method | `ValidateObjectOnlyKeywords(string, string, string, JsonElement, string)` | 限制只允许对象 schema 使用对象专属关键字，避免后续分支在运行时才发现语义不兼容。 |
| Method | `ValidateObjectPropertyCountConstraints(string, string, string, YamlConfigSchemaNode, YamlConfigObjectConstraints, string, int)` | 校验对象属性数量上下限。 |
| Method | `ValidateObjectPropertyEntries(string, string, string, YamlMappingNode, YamlConfigSchemaNode, ICollection<YamlConfigReferenceUsage>, bool)` | 遍历对象属性并递归校验每个已声明字段，同时记录用于后续 required 与 dependency 判断的 sibling 集合。 |
| Method | `ValidateRequiredObjectProperties(string, string, string, YamlConfigSchemaNode, HashSet<string>)` | 在对象主体字段遍历结束后统一检查缺失的 required 字段，保证错误消息使用稳定的完整路径。 |
| Method | `ValidateScalarConstraints(string tableName, string yamlPath, string displayPath, string rawValue, string normalizedValue, YamlConfigSchemaNode schemaNode)` | 校验标量值是否满足范围与长度约束。 |
| Method | `ValidateScalarNode(string tableName, string yamlPath, string displayPath, YamlNode node, YamlConfigSchemaNode schemaNode, ICollection<YamlConfigReferenceUsage> references)` | 校验标量节点，并在值有效时收集跨表引用。 |
| Method | `ValidateScalarTypeOrThrow(string, string, string, YamlScalarNode, YamlConfigSchemaNode, string)` | 按 schema 声明的标量类型验证 YAML 文本值。 |
| Method | `ValidateStringScalarConstraints(string tableName, string yamlPath, string displayPath, string rawValue, YamlConfigSchemaNode schemaNode, YamlConfigStringConstraints constraints)` | 校验字符串标量的长度、模式与 format 约束。 |
| Method | `ValidateUnsupportedArrayShapeKeywords(string tableName, string schemaPath, string propertyPath, JsonElement element)` | 显式拒绝当前共享子集中尚未支持的数组形状关键字。 当前配置系统只接受单个 object-valued `items` schema， 并继续拒绝 tuple / open-array 关键字，避免 Runtime / Generator / Tooling 对数组元素形状产生静默漂移。 |
| Method | `ValidateUnsupportedCombinatorKeywords(string tableName, string schemaPath, string propertyPath, JsonElement element)` | 显式拒绝当前共享子集中尚未支持、且会改变生成类型形状的组合关键字。 这样 Runtime / Generator / Tooling 会对同一份 schema 给出一致失败， 而不是默默忽略 `oneOf` / `anyOf` 造成接受范围漂移。 |
| Method | `ValidateUnsupportedOpenObjectKeywords(string tableName, string schemaPath, string propertyPath, JsonElement element)` | 显式拒绝当前共享子集中尚未支持的开放对象关键字形状。 当前配置系统默认采用闭合对象字段集；这里只接受显式重复该语义的 `additionalProperties: false`，并继续拒绝 `patternProperties`、`propertyNames` 与 `unevaluatedProperties` 这类会重新打开对象形状的关键字。 |

### `YamlConfigStringConstraints` {#type-gframework-game-config-yamlconfigstringconstraints}

表示标量节点上声明的字符串长度、模式与 format 约束。 该模型将正则原文、预编译正则和共享 format 枚举绑定保存， 保证诊断内容与运行时匹配逻辑保持一致。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigStringConstraints(int? minLength, int? maxLength, string pattern, Regex patternRegex, YamlConfigStringFormatConstraint formatConstraint)` | 初始化字符串约束模型。 |
| Property | `FormatConstraint` | 获取字符串 format 约束。 |
| Property | `MaxLength` | 获取最大长度约束。 |
| Property | `MinLength` | 获取最小长度约束。 |
| Property | `Pattern` | 获取正则模式约束原文。 |
| Property | `PatternRegex` | 获取已编译的正则表达式。 |

### `YamlConfigStringFormatConstraint` {#type-gframework-game-config-yamlconfigstringformatconstraint}

表示一个已归一化的字符串 format 约束。 该模型同时保留 schema 原文与共享枚举，方便诊断信息稳定展示，又避免运行时校验反复解析字符串。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigStringFormatConstraint(string schemaName, YamlConfigStringFormatKind kind)` | 初始化字符串 format 约束模型。 |
| Property | `Kind` | 获取归一化后的共享 format 枚举。 |
| Property | `SchemaName` | 获取 schema 中声明的 format 名称。 |

### `YamlConfigStringFormatKind` {#type-gframework-game-config-yamlconfigstringformatkind}

表示当前 Runtime / Generator / Tooling 共享支持的字符串 format 子集。

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Date` | 表示 `yyyy-MM-dd` 形式的日期。 |
| Field | `DateTime` | 表示带显式时区偏移的 RFC 3339 日期时间。 |
| Field | `Duration` | 表示 day-time duration 形式的持续时间。 |
| Field | `Email` | 表示基础电子邮件地址格式。 |
| Field | `Time` | 表示带显式时区偏移的 RFC 3339 时间。 |
| Field | `Uri` | 表示绝对 URI。 |
| Field | `Uuid` | 表示连字符分隔的 UUID 文本。 |

### `YamlConfigTableRegistrationOptions<TKey, TValue>` {#type-gframework-game-config-yamlconfigtableregistrationoptions-2}

描述一个 YAML 配置表注册项的参数集合。 该选项对象用于替代不断增加的位置参数重载， 让消费者在启用 schema 校验、主键比较器或未来扩展项时仍能保持调用点可读。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigTableRegistrationOptions(string tableName, string relativePath, Func<TValue, TKey> keySelector)` | 使用最小必需参数创建配置表注册选项。 |
| Property | `Comparer` | 获取可选的主键比较器。 |
| Property | `KeySelector` | 获取配置项主键提取器。 |
| Property | `RelativePath` | 获取相对配置根目录的子目录。 |
| Property | `SchemaRelativePath` | 获取相对配置根目录的 schema 文件路径。 当该值为空时，当前注册项不会启用 schema 校验。 |
| Property | `TableName` | 获取运行时配置表名称。 |

### `YamlConfigTextSerializer` {#type-gframework-game-config-yamlconfigtextserializer}

提供可复用的 YAML 文本序列化入口，供生成配置绑定与宿主写回流程共享。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CreateSerializer()` | 创建与运行时配置绑定共享的 YAML 序列化器。 Returns: 复用统一命名与默认值策略的序列化器。 |
| Method | `Serialize<TValue>(TValue value)` | 将配置对象序列化为 YAML 文本，并统一以 LF 作为尾随换行。 该约定与底层 YamlDotNet 输出保持一致，避免不同操作系统的宿主行尾约定影响生成结果。 Returns: 带尾随 LF 换行的 YAML 文本。 |

### `YamlConfigTextValidator` {#type-gframework-game-config-yamlconfigtextvalidator}

提供面向宿主的 YAML 文本校验入口，使保存前校验可以复用运行时同一套 schema 规则。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CacheSchema(SchemaCacheKey cacheKey, DateTime lastWriteTimeUtc, YamlConfigSchema schema)` | 使用读取前捕获的文件时间戳刷新 schema 缓存。 这样即使 schema 在读取过程中发生变化，后续访问也会因时间戳变新而重新加载， 避免把“旧内容 + 新时间戳”写入缓存。 |
| Method | `CreateCacheKey(string tableName, string schemaPath)` | 创建 schema 缓存键，并提前执行与公开入口一致的参数契约检查。 Returns: 用于缓存查找的稳定键。 |
| Method | `GetOrLoadSchema(string tableName, string schemaPath)` | 获取可复用的 schema 模型，必要时从磁盘重新加载。 Returns: 与当前 schema 文件内容匹配的已解析模型。 |
| Method | `GetOrLoadSchemaAsync(string tableName, string schemaPath, CancellationToken cancellationToken)` | 异步获取可复用的 schema 模型，必要时从磁盘重新加载。 Returns: 与当前 schema 文件内容匹配的已解析模型。 |
| Method | `TryGetCachedSchema(SchemaCacheKey cacheKey, ref YamlConfigSchema schema)` | 尝试命中当前 schema 文件版本对应的缓存项。 Returns: 当缓存项仍与当前文件时间戳一致时返回 `true`。 |
| Method | `Validate(string tableName, string schemaPath, string yamlPath, string yamlText)` | 使用指定 schema 文件同步校验 YAML 文本。 |
| Method | `ValidateAsync(string tableName, string schemaPath, string yamlPath, string yamlText, CancellationToken cancellationToken)` | 使用指定 schema 文件异步校验 YAML 文本。 Returns: 表示异步校验操作的任务。 |

### `YamlConfigTextValidator.SchemaCacheEntry` {#type-gframework-game-config-yamlconfigtextvalidator-schemacacheentry}

表示一个带文件时间戳的 schema 缓存条目。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SchemaCacheEntry(DateTime LastWriteTimeUtc, YamlConfigSchema Schema)` | 表示一个带文件时间戳的 schema 缓存条目。 |
| Property | `LastWriteTimeUtc` | 加载时观察到的 schema 文件修改时间。 |
| Property | `Schema` | 已解析的 schema 模型。 |

### `YamlConfigTextValidator.SchemaCacheKey` {#type-gframework-game-config-yamlconfigtextvalidator-schemacachekey}

表示一个 schema 缓存键。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SchemaCacheKey(string TableName, string SchemaPath)` | 表示一个 schema 缓存键。 |
| Property | `SchemaPath` | Schema 文件绝对路径。 |
| Property | `TableName` | 所属配置表名称。 |

## `GFramework.Game.Content` {#ns-gframework-game-content}

### `ContentCatalogLoader` {#type-gframework-game-content-contentcatalogloader}

Builds an isolated content session from game-owned table definitions. Registration precedes loading; the returned catalog is published only when every package and cross-table reference validates. The loader is configured and used by one startup owner, not mutated concurrently.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `LoadAsync(ContentLoadPlan plan, CancellationToken cancellationToken)` | Applies a complete resolved plan and validates final data before returning it. Returns: A fully validated content session. |
| Method | `LoadAsync(ContentLoadPlan plan, CodeModAdmission admission, CancellationToken cancellationToken)` | Loads a plan whose code was approved and loaded before native resource preparation. Returns: A validated catalog. Start the mod host before publishing gameplay. |
| Method | `RegisterTable<T>(string tableName, string schemaPath, Func<T, string> keySelector)` | Registers the DTO and optional schema the game accepts for an extensible table. Returns: This loader for composition. |

### `ContentDocumentParser` {#type-gframework-game-content-contentdocumentparser}

Normalizes the data-only YAML subset into JSON values without resolving CLR types or aliases.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Parse(string text)` | Reads exactly one bounded YAML sequence of operation mappings. Returns: Normalized operations. |
