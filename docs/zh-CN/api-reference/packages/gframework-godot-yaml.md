---
title: "GFramework.Godot.Yaml API 参考"
description: "GeWuYou.GFramework.Godot.Yaml 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Godot.Yaml"
doc_type: "reference"
generated: true
---

# GFramework.Godot.Yaml API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Godot.Yaml` |
| 程序集 | `GFramework.Godot.Yaml` |
| 目标框架 | `net10.0` |
| 命名空间数 | 1 |
| 已记录类型数 | 4 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Godot.Yaml.Config`](#ns-gframework-godot-yaml-config) | 4 |

## `GFramework.Godot.Yaml.Config` {#ns-gframework-godot-yaml-config}

### `GodotReadOnlyFileProvider` {#type-gframework-godot-yaml-config-godotreadonlyfileprovider}

`public sealed class GodotReadOnlyFileProvider`

基于 Godot 原生 `DirAccess` 与 `FileAccess` 的只读文件提供器， 使 `YamlConfigLoader` 可在导出 `.pck` 环境中直接读取 `res://` YAML 与 JSON Schema 资产， 彻底消除每次启动向 `user://` 递归清空并复制整份配置目录的磁盘 I/O 开销。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotReadOnlyFileProvider()` | 使用默认 Godot 运行时环境创建只读文件提供器。 |
| 属性 | `bool SupportsFileSystemWatching { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool DirectoryExists(string directoryPath)` | 继承自基类或接口文档。 |
| 方法 | `bool FileExists(string filePath)` | 继承自基类或接口文档。 |
| 方法 | `IEnumerable<string> EnumerateFiles(string directoryPath)` | 继承自基类或接口文档。 |
| 方法 | `string CombinePath(string rootPath, string relativePath)` | 继承自基类或接口文档。 |
| 方法 | `Task<string> ReadAllTextAsync(string filePath, CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `GodotYamlConfigLoader` {#type-gframework-godot-yaml-config-godotyamlconfigloader}

`public sealed class GodotYamlConfigLoader`

为 Godot 运行时提供 YAML 配置加载适配层。 编辑器态与普通物理目录优先直接交给 `YamlConfigLoader`（支持热重载）； 导出态默认通过 `GodotReadOnlyFileProvider` 直接读取 `res://` YAML 与 schema 文本（零 `user://` 磁盘拷贝）， 仅当显式启用 `GodotYamlConfigLoaderOptions.UseRuntimeCache` 时才回退到同步至运行时缓存目录后加载。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotYamlConfigLoader(GodotYamlConfigLoaderOptions options)` | 使用指定选项创建一个 Godot YAML 配置加载器。 |
| 属性 | `bool CanEnableHotReload { get; }` | 获取一个值，指示当前实例是否可直接针对源目录启用热重载。 |
| 属性 | `bool UsesDirectFileProvider { get; }` | 获取一个值，指示当前实例在导出态是否直接通过 `GodotReadOnlyFileProvider` 读取 `res://` 而跳过 `user://` 磁盘缓存拷贝。 |
| 属性 | `string LoaderRootPath { get; }` | 获取底层 `YamlConfigLoader` 实际使用的根目录（编辑器/物理路径为绝对路径，导出直读模式为 `res://` 源路径，缓存模式为缓存目录路径）。 |
| 属性 | `string RuntimeCacheRootPath { get; }` | 获取运行时缓存根目录。 |
| 属性 | `string SourceRootPath { get; }` | 获取配置源根目录。 |
| 属性 | `YamlConfigLoader Loader { get; }` | 获取底层 `YamlConfigLoader` 实例。 调用方可继续在该实例上追加注册表定义或读取注册数量。 |
| 方法 | `IDisposable EnableHotReload(IConfigRegistry registry, YamlConfigHotReloadOptions? options)` | 在当前环境允许的情况下启用底层 YAML 热重载。 返回：用于停止监听的注销句柄。 |
| 方法 | `Task LoadAsync(IConfigRegistry registry, CancellationToken cancellationToken)` | 执行 Godot 场景下的配置加载。 当源目录无法直接作为普通文件系统目录访问时：默认校验声明的表路径并通过 `GodotReadOnlyFileProvider` 直接从 `res://` 读取 YAML 与 schema 文本（零 `user://` 缓存拷贝）； 仅当显式启用 `GodotYamlConfigLoaderOptions.UseRuntimeCache` 时，才会先把声明的文本资产同步到运行时缓存后再加载。 返回：表示加载流程的异步任务。 |

### `GodotYamlConfigLoaderOptions` {#type-gframework-godot-yaml-config-godotyamlconfigloaderoptions}

`public sealed class GodotYamlConfigLoaderOptions`

描述 Godot YAML 配置加载器的初始化约定。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotYamlConfigLoaderOptions()` | — |
| 属性 | `Action<YamlConfigLoader>? ConfigureLoader { get; init; }` | 获取或设置用于配置底层 `YamlConfigLoader` 的回调。 调用方通常应在这里调用生成器产出的 `RegisterAllGeneratedConfigTables()`， 或显式注册当前场景所需的手写表定义。 |
| 属性 | `bool UseRuntimeCache { get; init; }` | 获取或设置导出态（非编辑器 `res://`）是否回退到旧版运行时磁盘缓存复制模式（默认 `false`）。 为 `false` 时，加载器通过 `GodotReadOnlyFileProvider` 直接从 `res://` 读取 YAML 与 JSON Schema，零 `user://` 磁盘拷贝开销；仅在需要兼容依赖物理磁盘副本的旧工具链时设为 `true`。 |
| 属性 | `IReadOnlyCollection<GodotYamlConfigTableSource> TableSources { get; init; }` | 获取或设置本次启动会访问到的配置表来源描述。 Godot 导出态无法假设任意文本目录都可被枚举，因此调用方应显式提供参与本轮加载的配置目录与 schema 文件。 |
| 属性 | `string RuntimeCacheRootPath { get; init; }` | 获取或设置运行时缓存根目录。 仅当显式启用 `GodotYamlConfigLoaderOptions.UseRuntimeCache` 且 `GodotYamlConfigLoaderOptions.SourceRootPath` 无法直接作为普通文件系统目录访问时， 加载器才会将所需文本资产同步复制到此目录后再读取。 |
| 属性 | `string SourceRootPath { get; init; }` | 获取或设置配置源根目录。 默认值为 `res://`，表示从项目资源路径读取 YAML 与 schema 文本。 |

### `GodotYamlConfigTableSource` {#type-gframework-godot-yaml-config-godotyamlconfigtablesource}

`public sealed class GodotYamlConfigTableSource`

描述一个 Godot YAML 配置表在资源目录中的来源信息。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotYamlConfigTableSource(string tableName, string configRelativePath, string? schemaRelativePath)` | 初始化一个配置表来源描述。 |
| 属性 | `string ConfigRelativePath { get; }` | 获取相对配置根目录的 YAML 目录路径。 该值始终保持为无根相对路径，不会包含 `.`、`..` 或 `:` 段。 |
| 属性 | `string TableName { get; }` | 获取运行时表名称。 |
| 属性 | `string? SchemaRelativePath { get; }` | 获取相对配置根目录的 schema 文件路径；未启用 schema 校验时为空。 该值在非空时始终保持为无根相对路径，不会包含 `.`、`..` 或 `:` 段。 |
