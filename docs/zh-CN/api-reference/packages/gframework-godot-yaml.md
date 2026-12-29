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
| 已记录类型数 | 3 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Godot.Yaml.Config`](#ns-gframework-godot-yaml-config) | 3 |

## `GFramework.Godot.Yaml.Config` {#ns-gframework-godot-yaml-config}

### `GodotYamlConfigLoader` {#type-gframework-godot-yaml-config-godotyamlconfigloader}

`public sealed class GodotYamlConfigLoader`

为 Godot 运行时提供 YAML 配置加载适配层。 编辑器态优先直接把项目目录交给 `YamlConfigLoader`， 导出态则把显式声明的 YAML 与 schema 文本同步到运行时缓存目录后再加载。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotYamlConfigLoader(GodotYamlConfigLoaderOptions options)` | 使用指定选项创建一个 Godot YAML 配置加载器。 |
| 属性 | `bool CanEnableHotReload { get; }` | 获取一个值，指示当前实例是否可直接针对源目录启用热重载。 |
| 属性 | `string LoaderRootPath { get; }` | 获取底层 `YamlConfigLoader` 实际使用的普通文件系统根目录。 |
| 属性 | `string RuntimeCacheRootPath { get; }` | 获取运行时缓存根目录。 |
| 属性 | `string SourceRootPath { get; }` | 获取配置源根目录。 |
| 属性 | `YamlConfigLoader Loader { get; }` | 获取底层 `YamlConfigLoader` 实例。 调用方可继续在该实例上追加注册表定义或读取注册数量。 |
| 方法 | `IDisposable EnableHotReload(IConfigRegistry registry, YamlConfigHotReloadOptions? options)` | 在当前环境允许的情况下启用底层 YAML 热重载。 返回：用于停止监听的注销句柄。 |
| 方法 | `Task LoadAsync(IConfigRegistry registry, CancellationToken cancellationToken)` | 执行 Godot 场景下的配置加载。 当源目录无法直接作为普通文件系统目录访问时，加载器会先把显式声明的 YAML 与 schema 文本同步到运行时缓存， 再委托底层 `YamlConfigLoader` 完成解析与注册。 返回：表示加载流程的异步任务。 |

### `GodotYamlConfigLoaderOptions` {#type-gframework-godot-yaml-config-godotyamlconfigloaderoptions}

`public sealed class GodotYamlConfigLoaderOptions`

描述 Godot YAML 配置加载器的初始化约定。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotYamlConfigLoaderOptions()` | — |
| 属性 | `Action<YamlConfigLoader>? ConfigureLoader { get; init; }` | 获取或设置用于配置底层 `YamlConfigLoader` 的回调。 调用方通常应在这里调用生成器产出的 `RegisterAllGeneratedConfigTables()`， 或显式注册当前场景所需的手写表定义。 |
| 属性 | `IReadOnlyCollection<GodotYamlConfigTableSource> TableSources { get; init; }` | 获取或设置本次启动会访问到的配置表来源描述。 Godot 导出态无法假设任意文本目录都可被枚举，因此调用方应显式提供参与本轮加载的配置目录与 schema 文件。 |
| 属性 | `string RuntimeCacheRootPath { get; init; }` | 获取或设置运行时缓存根目录。 当 `GodotYamlConfigLoaderOptions.SourceRootPath` 在当前环境下无法直接映射为普通文件系统目录时， 加载器会先把所需文本资产复制到这里，再交给底层 `YamlConfigLoader`。 |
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
