---
title: "GFramework.Game.Yaml API 参考"
description: "GeWuYou.GFramework.Game.Yaml 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Game.Yaml"
doc_type: "reference"
generated: true
---

# GFramework.Game.Yaml API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Game.Yaml` |
| 程序集 | `GFramework.Game.Yaml` |
| 目标框架 | `net10.0` |
| 命名空间数 | 2 |
| 已记录类型数 | 11 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-game-yaml)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Game.Yaml.Config`](#ns-gframework-game-yaml-config) | 10 |
| [`GFramework.Game.Yaml.Content`](#ns-gframework-game-yaml-content) | 1 |

## `GFramework.Game.Yaml.Config` {#ns-gframework-game-yaml-config}

### `GameConfigBootstrap` {#type-gframework-game-yaml-config-gameconfigbootstrap}

`public sealed class GameConfigBootstrap`

提供官方的 C# 配置启动帮助器。 该类型负责把配置注册表、YAML 加载器与开发期热重载句柄收敛到一个长生命周期对象中， 让消费者项目可以通过一个稳定入口完成配置启动，而不是在多个脚本里重复拼装运行时细节。

> 生命周期转换会串行化执行，因此并发调用只会观察到已经提交完成的加载器与热重载句柄。 如果初始化或热重载启动在中途失败，当前实例会保留失败前的稳定状态，而不会公开半初始化对象。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GameConfigBootstrap(GameConfigBootstrapOptions options)` | 使用指定选项创建配置启动帮助器。 |
| 属性 | `bool IsHotReloadEnabled { get; }` | 获取一个值，指示开发期热重载是否已启用。 只有当监听句柄已经成功创建并提交到当前生命周期后，该属性才会返回 `true`。 |
| 属性 | `bool IsInitialized { get; }` | 获取一个值，指示启动帮助器是否已经成功完成初次加载。 该状态只会在完整初始化链路（包括可选热重载启动）成功后才对外可见， 避免并发调用观察到半初始化生命周期。 |
| 属性 | `IConfigRegistry Registry { get; }` | 获取当前配置生命周期共享的注册表。 默认情况下该实例由启动帮助器创建；如调用方传入自定义注册表，则返回同一个对象。 |
| 属性 | `string RootPath { get; }` | 获取配置根目录。 |
| 属性 | `YamlConfigLoader Loader { get; }` | 获取当前生效的 YAML 配置加载器。 只有在 `GameConfigBootstrap.InitializeAsync(CancellationToken)` 成功返回后该属性才可访问。 |
| 方法 | `Task InitializeAsync(CancellationToken cancellationToken)` | 执行初次配置加载，并在需要时启动开发期热重载。 该方法只能成功调用一次，避免同一个生命周期对象在运行中被重新拼装为另一套加载约定。 返回：表示异步初始化流程的任务。 |
| 方法 | `void Dispose()` | 停止热重载并释放当前帮助器持有的资源。 |
| 方法 | `void StartHotReload(YamlConfigHotReloadOptions? options)` | 启用开发期热重载。 该入口让调用方可以先完成一次确定性的初始加载，再按环境决定是否追加文件监听。 |
| 方法 | `void StopHotReload()` | 停止开发期热重载并释放监听资源。 该方法是幂等的，允许启动层在销毁阶段无条件调用。 |

### `GameConfigBootstrapOptions` {#type-gframework-game-yaml-config-gameconfigbootstrapoptions}

`public sealed class GameConfigBootstrapOptions`

描述官方配置启动帮助器的初始化约定。 该选项对象把配置根目录、表注册回调和热重载策略收敛到一个稳定入口， 让消费项目不必在多个启动脚本里重复拼装加载器细节。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GameConfigBootstrapOptions()` | — |
| 属性 | `Action<YamlConfigLoader>? ConfigureLoader { get; init; }` | 获取或设置用于配置 `YamlConfigLoader` 的回调。 调用方通常应在这里调用生成器产出的 `RegisterAllGeneratedConfigTables()`， 或显式注册当前场景所需的手写表定义。 |
| 属性 | `bool EnableHotReload { get; init; }` | 获取或设置是否在初次加载成功后立即启用开发期热重载。 |
| 属性 | `IConfigRegistry? Registry { get; init; }` | 获取或设置要复用的配置注册表。 为空时启动帮助器会创建默认的 `ConfigRegistry` 实例。 |
| 属性 | `string RootPath { get; init; }` | 获取或设置配置根目录。 该路径会直接传给 `YamlConfigLoader` 作为 YAML 与 schema 的共同根目录。 |
| 属性 | `YamlConfigHotReloadOptions? HotReloadOptions { get; init; }` | 获取或设置初始化阶段启用热重载时使用的选项。 当 `GameConfigBootstrapOptions.EnableHotReload` 为 `false` 时，该值会被忽略。 |

### `GameConfigModule` {#type-gframework-game-yaml-config-gameconfigmodule}

`public sealed class GameConfigModule`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GameConfigModule(GameConfigBootstrapOptions options)` | — |
| 属性 | `bool IsHotReloadEnabled { get; }` | — |
| 属性 | `bool IsInitialized { get; }` | — |
| 属性 | `IConfigRegistry Registry { get; }` | — |
| 属性 | `YamlConfigLoader Loader { get; }` | — |
| 方法 | `void ConfigureServices(IServiceCollection services)` | 继承自基类或接口文档。 |
| 方法 | `void StartHotReload(YamlConfigHotReloadOptions? options)` | — |
| 方法 | `void StopHotReload()` | — |

### `IReadOnlyFileProvider` {#type-gframework-game-yaml-config-ireadonlyfileprovider}

`public interface IReadOnlyFileProvider`

抽象只读配置目录与文本文件访问边界，使 `YamlConfigLoader` 既可读取常规物理文件系统， 也可直接读取打包资源容器（如 Godot 导出 `.pck` 内的 `res://` 虚拟文件系统）而无需先复制到磁盘缓存。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool SupportsFileSystemWatching { get; }` | 获取一个值，指示底层文件源是否对应可由 `FileSystemWatcher` 直接监听的常规物理文件系统。 |
| 方法 | `bool DirectoryExists(string directoryPath)` | 检查指定目录是否存在且可访问。 返回：存在返回 `true`；否则返回 `false`。 |
| 方法 | `bool FileExists(string filePath)` | 检查指定文件是否存在。 返回：存在返回 `true`；否则返回 `false`。 |
| 方法 | `IEnumerable<string> EnumerateFiles(string directoryPath)` | 枚举指定目录顶层的全部文件路径（不含子目录）。 返回：目录顶层文件路径序列。 |
| 方法 | `string CombinePath(string rootPath, string relativePath)` | 将配置根目录与相对路径组合为当前文件提供器可识别的完整路径。 返回：组合后的完整路径。 |
| 方法 | `Task<string> ReadAllTextAsync(string filePath, CancellationToken cancellationToken)` | 异步读取指定文件的完整 UTF-8 文本内容。 返回：文件完整文本内容。 |

### `PhysicalFileProvider` {#type-gframework-game-yaml-config-physicalfileprovider}

`public sealed class PhysicalFileProvider`

基于托管物理文件系统（`Directory` / `File`）的默认 `IReadOnlyFileProvider` 实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PhysicalFileProvider()` | — |
| 属性 | `bool SupportsFileSystemWatching { get; }` | 继承自基类或接口文档。 |
| 属性 | `PhysicalFileProvider Instance { get; }` | 获取无状态的默认物理文件提供器共享实例。 |
| 方法 | `bool DirectoryExists(string directoryPath)` | 继承自基类或接口文档。 |
| 方法 | `bool FileExists(string filePath)` | 继承自基类或接口文档。 |
| 方法 | `IEnumerable<string> EnumerateFiles(string directoryPath)` | 继承自基类或接口文档。 |
| 方法 | `string CombinePath(string rootPath, string relativePath)` | 继承自基类或接口文档。 |
| 方法 | `Task<string> ReadAllTextAsync(string filePath, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `YamlConfigHotReloadOptions` {#type-gframework-game-yaml-config-yamlconfighotreloadoptions}

`public sealed class YamlConfigHotReloadOptions`

描述开发期热重载的可选行为。 该选项对象集中承载回调和防抖等可扩展参数， 以避免后续继续在 `YamlConfigLoader.EnableHotReload(IConfigRegistry, YamlConfigHotReloadOptions)` 上堆叠额外重载。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `YamlConfigHotReloadOptions()` | — |
| 属性 | `Action<string, Exception>? OnTableReloadFailed { get; init; }` | 获取或设置单个配置表重载失败后的可选回调。 当失败来自加载器本身时，异常通常为 `ConfigLoadException`。 |
| 属性 | `Action<string>? OnTableReloaded { get; init; }` | 获取或设置单个配置表重载成功后的可选回调。 |
| 属性 | `TimeSpan DebounceDelay { get; init; }` | 获取或设置文件系统事件的防抖延迟。 默认值为 200 毫秒，用于吸收编辑器保存时的短时间重复触发。 |

### `YamlConfigLoader` {#type-gframework-game-yaml-config-yamlconfigloader}

`public sealed class YamlConfigLoader`

基于文件目录的 YAML 配置加载器。 该实现用于 Runtime MVP 的文本配置接入阶段，通过显式注册表定义描述要加载的配置域， 再在一次加载流程中统一解析并写入配置注册表。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `YamlConfigLoader(string rootPath)` | 使用指定配置根目录创建 YAML 配置加载器（默认使用 `PhysicalFileProvider.Instance`）。 |
| 构造函数 | `YamlConfigLoader(string rootPath, IReadOnlyFileProvider fileProvider)` | 使用指定配置根目录与自定义只读文件提供器创建 YAML 配置加载器， 支持直接从只读虚拟文件系统（如打包资源归档或内存测试替身）加载 YAML 与 JSON Schema 而无需磁盘缓存拷贝。 |
| 属性 | `int RegistrationCount { get; }` | 获取当前已注册的配置表定义数量。 |
| 属性 | `IReadOnlyFileProvider FileProvider { get; }` | 获取当前加载器使用的只读文件提供器。 |
| 属性 | `string RootPath { get; }` | 获取配置根目录。 |
| 方法 | `IDisposable EnableHotReload(IConfigRegistry registry, Action<string>? onTableReloaded, Action<string, Exception>? onTableReloadFailed, TimeSpan? debounceDelay)` | 启用开发期热重载。 该能力会监听已注册配置表对应的配置目录和 schema 文件，并在检测到文件变更后按表粒度重新加载。 重载失败时会保留注册表中的旧表，避免开发期错误配置直接破坏当前运行时状态。 返回：用于停止热重载监听的注销句柄。 |
| 方法 | `IDisposable EnableHotReload(IConfigRegistry registry, YamlConfigHotReloadOptions? options)` | 启用开发期热重载，并通过选项对象集中配置回调和防抖行为。 该入口用于减少继续堆叠位置参数重载的需要， 也为未来扩展过滤策略或日志钩子预留稳定形态。 返回：用于停止热重载监听的注销句柄。 |
| 方法 | `Task LoadAsync(IConfigRegistry registry, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `YamlConfigLoader RegisterTable<TKey, TValue>(string tableName, string relativePath, Func<TValue, TKey> keySelector, IEqualityComparer<TKey>? comparer)` | 注册一个 YAML 配置表定义。 主键提取逻辑由调用方显式提供，以避免在 Runtime MVP 阶段引入额外特性或约定推断。 返回：当前加载器实例，以便链式注册。 |
| 方法 | `YamlConfigLoader RegisterTable<TKey, TValue>(string tableName, string relativePath, string schemaRelativePath, Func<TValue, TKey> keySelector, IEqualityComparer<TKey>? comparer)` | 注册一个带 schema 校验的 YAML 配置表定义。 该重载会在 YAML 反序列化之前使用指定 schema 拒绝未知字段、缺失必填字段和基础类型错误， 以避免错误配置以默认值形式悄悄进入运行时。 返回：当前加载器实例，以便链式注册。 |
| 方法 | `YamlConfigLoader RegisterTable<TKey, TValue>(YamlConfigTableRegistrationOptions<TKey, TValue> options)` | 使用选项对象注册一个 YAML 配置表定义。 该入口集中承载配置目录、schema 路径、主键提取器和比较器， 以避免未来继续为新增开关叠加更多重载。 返回：当前加载器实例，以便链式注册。 |

### `YamlConfigTableRegistrationOptions<TKey, TValue>` {#type-gframework-game-yaml-config-yamlconfigtableregistrationoptions-2}

`public sealed class YamlConfigTableRegistrationOptions<TKey, TValue>`

描述一个 YAML 配置表注册项的参数集合。 该选项对象用于替代不断增加的位置参数重载， 让消费者在启用 schema 校验、主键比较器或未来扩展项时仍能保持调用点可读。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `YamlConfigTableRegistrationOptions(string tableName, string relativePath, Func<TValue, TKey> keySelector)` | 使用最小必需参数创建配置表注册选项。 |
| 属性 | `Func<TValue, TKey> KeySelector { get; }` | 获取配置项主键提取器。 |
| 属性 | `IEqualityComparer<TKey>? Comparer { get; init; }` | 获取可选的主键比较器。 |
| 属性 | `string RelativePath { get; }` | 获取相对配置根目录的子目录。 |
| 属性 | `string TableName { get; }` | 获取运行时配置表名称。 |
| 属性 | `string? SchemaRelativePath { get; init; }` | 获取相对配置根目录的 schema 文件路径。 当该值为空时，当前注册项不会启用 schema 校验。 |

### `YamlConfigTextSerializer` {#type-gframework-game-yaml-config-yamlconfigtextserializer}

`public static class YamlConfigTextSerializer`

提供可复用的 YAML 文本序列化入口，供生成配置绑定与宿主写回流程共享。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `string Serialize<TValue>(TValue value)` | 将配置对象序列化为 YAML 文本，并统一以 LF 作为尾随换行。 该约定与底层 YamlDotNet 输出保持一致，避免不同操作系统的宿主行尾约定影响生成结果。 返回：带尾随 LF 换行的 YAML 文本。 |

### `YamlConfigTextValidator` {#type-gframework-game-yaml-config-yamlconfigtextvalidator}

`public static class YamlConfigTextValidator`

提供面向宿主的 YAML 文本校验入口，使保存前校验可以复用运行时同一套 schema 规则。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Task ValidateAsync(string tableName, string schemaPath, string yamlPath, string yamlText, CancellationToken cancellationToken)` | 使用指定 schema 文件异步校验 YAML 文本。 返回：表示异步校验操作的任务。 |
| 方法 | `void Validate(string tableName, string schemaPath, string yamlPath, string yamlText)` | 使用指定 schema 文件同步校验 YAML 文本。 |

## `GFramework.Game.Yaml.Content` {#ns-gframework-game-yaml-content}

### `ContentCatalogLoader` {#type-gframework-game-yaml-content-contentcatalogloader}

`public sealed class ContentCatalogLoader`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContentCatalogLoader()` | — |
| 方法 | `ContentCatalogLoader RegisterTable<T>(string tableName, string? schemaPath, Func<T, string> keySelector)` | — |
| 方法 | `Task<ContentCatalog> LoadAsync(ContentLoadPlan plan, CancellationToken cancellationToken)` | — |
| 方法 | `Task<ContentCatalog> LoadAsync(ContentLoadPlan plan, CodeModAdmission? admission, CancellationToken cancellationToken)` | — |
