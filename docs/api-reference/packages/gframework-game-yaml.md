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
| Target Frameworks | `net10.0` |
| Namespaces | 2 |
| Documented Types | 11 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-game-yaml) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Game.Yaml.Config`](#ns-gframework-game-yaml-config) | 10 |
| [`GFramework.Game.Yaml.Content`](#ns-gframework-game-yaml-content) | 1 |

## `GFramework.Game.Yaml.Config` {#ns-gframework-game-yaml-config}

### `GameConfigBootstrap` {#type-gframework-game-yaml-config-gameconfigbootstrap}

`public sealed class GameConfigBootstrap`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameConfigBootstrap(GameConfigBootstrapOptions options)` | — |
| Property | `bool IsHotReloadEnabled { get; }` | — |
| Property | `bool IsInitialized { get; }` | — |
| Property | `IConfigRegistry Registry { get; }` | — |
| Property | `string RootPath { get; }` | — |
| Property | `YamlConfigLoader Loader { get; }` | — |
| Method | `Task InitializeAsync(CancellationToken cancellationToken)` | — |
| Method | `void Dispose()` | — |
| Method | `void StartHotReload(YamlConfigHotReloadOptions? options)` | — |
| Method | `void StopHotReload()` | — |

### `GameConfigBootstrapOptions` {#type-gframework-game-yaml-config-gameconfigbootstrapoptions}

`public sealed class GameConfigBootstrapOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameConfigBootstrapOptions()` | — |
| Property | `Action<YamlConfigLoader>? ConfigureLoader { get; init; }` | — |
| Property | `bool EnableHotReload { get; init; }` | — |
| Property | `IConfigRegistry? Registry { get; init; }` | — |
| Property | `string RootPath { get; init; }` | — |
| Property | `YamlConfigHotReloadOptions? HotReloadOptions { get; init; }` | — |

### `GameConfigModule` {#type-gframework-game-yaml-config-gameconfigmodule}

`public sealed class GameConfigModule`

Describes a game configuration registry and one asynchronous initial-load participant.

> The module is instance-bound. Initial load precedes normal components through explicit order -100.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GameConfigModule(GameConfigBootstrapOptions options)` | Describes a game configuration registry and one asynchronous initial-load participant. |
| Property | `bool IsHotReloadEnabled { get; }` | Whether a development watcher is active. |
| Property | `bool IsInitialized { get; }` | Whether initial loading completed. |
| Property | `IConfigRegistry Registry { get; }` | The configured registry, populated before dependent participants start. |
| Property | `YamlConfigLoader Loader { get; }` | The initialized YAML loader. |
| Method | `void ConfigureServices(IServiceCollection services)` | Inherited documentation. |
| Method | `void StartHotReload(YamlConfigHotReloadOptions? options)` | Starts explicit development hot reload after initial load. |
| Method | `void StopHotReload()` | Stops the current watcher without disposing the registry owner. |

### `IReadOnlyFileProvider` {#type-gframework-game-yaml-config-ireadonlyfileprovider}

`public interface IReadOnlyFileProvider`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool SupportsFileSystemWatching { get; }` | — |
| Method | `bool DirectoryExists(string directoryPath)` | — |
| Method | `bool FileExists(string filePath)` | — |
| Method | `IEnumerable<string> EnumerateFiles(string directoryPath)` | — |
| Method | `string CombinePath(string rootPath, string relativePath)` | — |
| Method | `Task<string> ReadAllTextAsync(string filePath, CancellationToken cancellationToken)` | — |

### `PhysicalFileProvider` {#type-gframework-game-yaml-config-physicalfileprovider}

`public sealed class PhysicalFileProvider`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PhysicalFileProvider()` | — |
| Property | `bool SupportsFileSystemWatching { get; }` | Inherited documentation. |
| Property | `PhysicalFileProvider Instance { get; }` | — |
| Method | `bool DirectoryExists(string directoryPath)` | Inherited documentation. |
| Method | `bool FileExists(string filePath)` | Inherited documentation. |
| Method | `IEnumerable<string> EnumerateFiles(string directoryPath)` | Inherited documentation. |
| Method | `string CombinePath(string rootPath, string relativePath)` | Inherited documentation. |
| Method | `Task<string> ReadAllTextAsync(string filePath, CancellationToken cancellationToken)` | Inherited documentation. |

### `YamlConfigHotReloadOptions` {#type-gframework-game-yaml-config-yamlconfighotreloadoptions}

`public sealed class YamlConfigHotReloadOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigHotReloadOptions()` | — |
| Property | `Action<string, Exception>? OnTableReloadFailed { get; init; }` | — |
| Property | `Action<string>? OnTableReloaded { get; init; }` | — |
| Property | `TimeSpan DebounceDelay { get; init; }` | — |

### `YamlConfigLoader` {#type-gframework-game-yaml-config-yamlconfigloader}

`public sealed class YamlConfigLoader`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigLoader(string rootPath)` | — |
| Constructor | `YamlConfigLoader(string rootPath, IReadOnlyFileProvider fileProvider)` | — |
| Property | `int RegistrationCount { get; }` | — |
| Property | `IReadOnlyFileProvider FileProvider { get; }` | — |
| Property | `string RootPath { get; }` | — |
| Method | `IDisposable EnableHotReload(IConfigRegistry registry, Action<string>? onTableReloaded, Action<string, Exception>? onTableReloadFailed, TimeSpan? debounceDelay)` | — |
| Method | `IDisposable EnableHotReload(IConfigRegistry registry, YamlConfigHotReloadOptions? options)` | — |
| Method | `Task LoadAsync(IConfigRegistry registry, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `YamlConfigLoader RegisterTable<TKey, TValue>(string tableName, string relativePath, Func<TValue, TKey> keySelector, IEqualityComparer<TKey>? comparer)` | — |
| Method | `YamlConfigLoader RegisterTable<TKey, TValue>(string tableName, string relativePath, string schemaRelativePath, Func<TValue, TKey> keySelector, IEqualityComparer<TKey>? comparer)` | — |
| Method | `YamlConfigLoader RegisterTable<TKey, TValue>(YamlConfigTableRegistrationOptions<TKey, TValue> options)` | — |

### `YamlConfigTableRegistrationOptions<TKey, TValue>` {#type-gframework-game-yaml-config-yamlconfigtableregistrationoptions-2}

`public sealed class YamlConfigTableRegistrationOptions<TKey, TValue>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `YamlConfigTableRegistrationOptions(string tableName, string relativePath, Func<TValue, TKey> keySelector)` | — |
| Property | `Func<TValue, TKey> KeySelector { get; }` | — |
| Property | `IEqualityComparer<TKey>? Comparer { get; init; }` | — |
| Property | `string RelativePath { get; }` | — |
| Property | `string TableName { get; }` | — |
| Property | `string? SchemaRelativePath { get; init; }` | — |

### `YamlConfigTextSerializer` {#type-gframework-game-yaml-config-yamlconfigtextserializer}

`public static class YamlConfigTextSerializer`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string Serialize<TValue>(TValue value)` | — |

### `YamlConfigTextValidator` {#type-gframework-game-yaml-config-yamlconfigtextvalidator}

`public static class YamlConfigTextValidator`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task ValidateAsync(string tableName, string schemaPath, string yamlPath, string yamlText, CancellationToken cancellationToken)` | — |
| Method | `void Validate(string tableName, string schemaPath, string yamlPath, string yamlText)` | — |

## `GFramework.Game.Yaml.Content` {#ns-gframework-game-yaml-content}

### `ContentCatalogLoader` {#type-gframework-game-yaml-content-contentcatalogloader}

`public sealed class ContentCatalogLoader`

Builds an isolated content session from game-owned table definitions. Registration precedes loading; the returned catalog is published only when every package and cross-table reference validates. The loader is configured and used by one startup owner, not mutated concurrently.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContentCatalogLoader()` | — |
| Method | `ContentCatalogLoader RegisterTable<T>(string tableName, string? schemaPath, Func<T, string> keySelector)` | Registers the DTO and optional schema the game accepts for an extensible table. Returns: This loader for composition. |
| Method | `Task<ContentCatalog> LoadAsync(ContentLoadPlan plan, CancellationToken cancellationToken)` | Applies a complete resolved plan and validates final data before returning it. Returns: A fully validated content session. |
| Method | `Task<ContentCatalog> LoadAsync(ContentLoadPlan plan, CodeModAdmission? admission, CancellationToken cancellationToken)` | Loads a plan whose code was approved and loaded before native resource preparation. Returns: A validated catalog. Start the mod host before publishing gameplay. |
