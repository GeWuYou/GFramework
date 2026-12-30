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
| Documented Types | 4 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-godot-yaml) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Godot.Yaml.Config`](#ns-gframework-godot-yaml-config) | 4 |

## `GFramework.Godot.Yaml.Config` {#ns-gframework-godot-yaml-config}

### `GodotReadOnlyFileProvider` {#type-gframework-godot-yaml-config-godotreadonlyfileprovider}

`public sealed class GodotReadOnlyFileProvider`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotReadOnlyFileProvider()` | — |
| Property | `bool SupportsFileSystemWatching { get; }` | Inherited documentation. |
| Method | `bool DirectoryExists(string directoryPath)` | Inherited documentation. |
| Method | `bool FileExists(string filePath)` | Inherited documentation. |
| Method | `IEnumerable<string> EnumerateFiles(string directoryPath)` | Inherited documentation. |
| Method | `string CombinePath(string rootPath, string relativePath)` | Inherited documentation. |
| Method | `Task<string> ReadAllTextAsync(string filePath, CancellationToken cancellationToken)` | Inherited documentation. |

### `GodotYamlConfigLoader` {#type-gframework-godot-yaml-config-godotyamlconfigloader}

`public sealed class GodotYamlConfigLoader`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotYamlConfigLoader(GodotYamlConfigLoaderOptions options)` | — |
| Property | `bool CanEnableHotReload { get; }` | — |
| Property | `bool UsesDirectFileProvider { get; }` | — |
| Property | `string LoaderRootPath { get; }` | — |
| Property | `string RuntimeCacheRootPath { get; }` | — |
| Property | `string SourceRootPath { get; }` | — |
| Property | `YamlConfigLoader Loader { get; }` | — |
| Method | `IDisposable EnableHotReload(IConfigRegistry registry, YamlConfigHotReloadOptions? options)` | — |
| Method | `Task LoadAsync(IConfigRegistry registry, CancellationToken cancellationToken)` | — |

### `GodotYamlConfigLoaderOptions` {#type-gframework-godot-yaml-config-godotyamlconfigloaderoptions}

`public sealed class GodotYamlConfigLoaderOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotYamlConfigLoaderOptions()` | — |
| Property | `Action<YamlConfigLoader>? ConfigureLoader { get; init; }` | — |
| Property | `bool UseRuntimeCache { get; init; }` | — |
| Property | `IReadOnlyCollection<GodotYamlConfigTableSource> TableSources { get; init; }` | — |
| Property | `string RuntimeCacheRootPath { get; init; }` | — |
| Property | `string SourceRootPath { get; init; }` | — |

### `GodotYamlConfigTableSource` {#type-gframework-godot-yaml-config-godotyamlconfigtablesource}

`public sealed class GodotYamlConfigTableSource`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotYamlConfigTableSource(string tableName, string configRelativePath, string? schemaRelativePath)` | — |
| Property | `string ConfigRelativePath { get; }` | — |
| Property | `string TableName { get; }` | — |
| Property | `string? SchemaRelativePath { get; }` | — |
