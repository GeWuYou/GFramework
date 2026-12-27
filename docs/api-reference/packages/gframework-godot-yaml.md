---
title: "GFramework.Godot.Yaml API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Godot.Yaml."
packages:
  - "GeWuYou.GFramework.Godot.Yaml"
doc_type: "reference"
generated: true
---

# GFramework.Godot.Yaml {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Godot.Yaml` |
| Assembly | `GFramework.Godot.Yaml` |
| Target Frameworks | `net10.0` |
| Namespaces | 1 |
| Documented Types | 5 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Godot.Config`](#ns-gframework-godot-config) | 5 |

## `GFramework.Godot.Config` {#ns-gframework-godot-config}

### `GodotYamlConfigDirectoryEntry` {#type-gframework-godot-config-godotyamlconfigdirectoryentry}

描述一次目录枚举返回的单个子项。

> 该结构只承载目录扫描阶段需要的最小信息。 `GodotYamlConfigDirectoryEntry.Name` 必须是单个目录项名称，而不是包含父目录的完整路径； 对于 Godot 路径和普通路径都遵循相同约定，便于加载器统一做后续拼接与过滤。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotYamlConfigDirectoryEntry(string name, bool isDirectory)` | 初始化一个目录枚举结果项。 |
| Property | `IsDirectory` | 获取一个值，指示当前目录项是否为子目录。 |
| Property | `Name` | 获取当前目录项的名称，不包含父目录路径。 |

### `GodotYamlConfigEnvironment` {#type-gframework-godot-config-godotyamlconfigenvironment}

抽象 `GodotYamlConfigLoader` 与具体宿主环境之间的 Godot 路径和文件访问边界。

> 该抽象存在的原因，是编辑器态与导出态对 `res://`、`user://` 的访问方式不同： 编辑器态通常可以把 Godot 特殊路径全局化后直接落到普通文件系统，而导出态往往只能通过 Godot API 读取原始文本资源， 再把它们复制到运行时缓存目录。`GodotYamlConfigEnvironment.EnumerateDirectory` 在目录不存在或当前环境无法枚举时必须返回 `null`，用来表达“不可访问”而不是抛出未找到异常；`GodotYamlConfigEnvironment.ReadAllBytes` 则应保留底层读取失败异常， 交由加载器包装成配置诊断。对于普通文件系统路径，应遵循 `Directory` / `File` 语义； 对于 Godot 特殊路径，则应使用引擎提供的路径解析和读取能力。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotYamlConfigEnvironment(Func<bool> isEditor, Func<string, string> globalizePath, Func<string, IReadOnlyList<GodotYamlConfigDirectoryEntry>> enumerateDirectory, Func<string, bool> fileExists, Func<string, byte[]> re...` | 抽象 `GodotYamlConfigLoader` 与具体宿主环境之间的 Godot 路径和文件访问边界。 |
| Property | `Default` | 获取默认的 Godot 运行时环境实现。 |
| Property | `EnumerateDirectory` | 获取用于枚举目录直接子项的委托。 |
| Property | `FileExists` | 获取用于检查文件是否存在的委托。 |
| Property | `GlobalizePath` | 获取把 Godot 特殊路径转换为普通绝对路径的委托。 |
| Property | `IsEditor` | 获取用于判断当前进程是否处于编辑器态的委托。 |
| Property | `ReadAllBytes` | 获取用于读取文件完整字节内容的委托。 |

### `GodotYamlConfigLoader` {#type-gframework-godot-config-godotyamlconfigloader}

为 Godot 运行时提供 YAML 配置加载适配层。 编辑器态优先直接把项目目录交给 `YamlConfigLoader`， 导出态则把显式声明的 YAML 与 schema 文本同步到运行时缓存目录后再加载。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotYamlConfigLoader(GodotYamlConfigLoaderOptions options)` | 使用指定选项创建一个 Godot YAML 配置加载器。 |
| Constructor | `GodotYamlConfigLoader(GodotYamlConfigLoaderOptions options, GodotYamlConfigEnvironment environment)` | 使用指定选项和宿主环境抽象创建一个 Godot YAML 配置加载器。 |
| Property | `CanEnableHotReload` | 获取一个值，指示当前实例是否可直接针对源目录启用热重载。 |
| Property | `Loader` | 获取底层 `YamlConfigLoader` 实例。 调用方可继续在该实例上追加注册表定义或读取注册数量。 |
| Property | `LoaderRootPath` | 获取底层 `YamlConfigLoader` 实际使用的普通文件系统根目录。 |
| Property | `RuntimeCacheRootPath` | 获取运行时缓存根目录。 |
| Property | `SourceRootPath` | 获取配置源根目录。 |
| Method | `EnableHotReload(IConfigRegistry registry, YamlConfigHotReloadOptions options)` | 在当前环境允许的情况下启用底层 YAML 热重载。 Returns: 用于停止监听的注销句柄。 |
| Method | `LoadAsync(IConfigRegistry registry, CancellationToken cancellationToken)` | 执行 Godot 场景下的配置加载。 当源目录无法直接作为普通文件系统目录访问时，加载器会先把显式声明的 YAML 与 schema 文本同步到运行时缓存， 再委托底层 `YamlConfigLoader` 完成解析与注册。 Returns: 表示加载流程的异步任务。 |

### `GodotYamlConfigLoaderOptions` {#type-gframework-godot-config-godotyamlconfigloaderoptions}

描述 Godot YAML 配置加载器的初始化约定。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ConfigureLoader` | 获取或设置用于配置底层 `YamlConfigLoader` 的回调。 调用方通常应在这里调用生成器产出的 `RegisterAllGeneratedConfigTables()`， 或显式注册当前场景所需的手写表定义。 |
| Property | `RuntimeCacheRootPath` | 获取或设置运行时缓存根目录。 当 `GodotYamlConfigLoaderOptions.SourceRootPath` 在当前环境下无法直接映射为普通文件系统目录时， 加载器会先把所需文本资产复制到这里，再交给底层 `YamlConfigLoader`。 |
| Property | `SourceRootPath` | 获取或设置配置源根目录。 默认值为 `res://`，表示从项目资源路径读取 YAML 与 schema 文本。 |
| Property | `TableSources` | 获取或设置本次启动会访问到的配置表来源描述。 Godot 导出态无法假设任意文本目录都可被枚举，因此调用方应显式提供参与本轮加载的配置目录与 schema 文件。 |

### `GodotYamlConfigTableSource` {#type-gframework-godot-config-godotyamlconfigtablesource}

描述一个 Godot YAML 配置表在资源目录中的来源信息。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotYamlConfigTableSource(string tableName, string configRelativePath, string schemaRelativePath)` | 初始化一个配置表来源描述。 |
| Property | `ConfigRelativePath` | 获取相对配置根目录的 YAML 目录路径。 该值始终保持为无根相对路径，不会包含 `.`、`..` 或 `:` 段。 |
| Property | `SchemaRelativePath` | 获取相对配置根目录的 schema 文件路径；未启用 schema 校验时为空。 该值在非空时始终保持为无根相对路径，不会包含 `.`、`..` 或 `:` 段。 |
| Property | `TableName` | 获取运行时表名称。 |
