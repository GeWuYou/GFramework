---
title: "Typed game configuration"
description: "Define, generate, validate, load, and hot-reload static game content with YAML files and JSON Schema."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Game.Yaml", "GeWuYou.GFramework.Game.SourceGenerators", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Godot.Yaml"]
host: ".NET 8/9/10; Godot 4.8 (.NET 10)"
key_apis: ["ConfigRegistry", "IConfigRegistry", "YamlConfigLoader", "GameConfigBootstrap", "GameConfigBootstrapOptions", "ConfigLoadException", "GodotYamlConfigLoader"]
difficulty: "beginner"
---

# Typed game configuration {#overview}

The typed configuration pipeline separates designer-editable YAML records from C# runtime code while keeping both strictly validated against shared JSON Schemas. Compile-time source generation eliminates manual boilerplate DTOs, and runtime schema validation catches bad ranges, missing fields, and broken cross-table references before data enters gameplay.

```mermaid
flowchart LR
    Schema["schemas/*.schema.json"] --> Gen["Game.SourceGenerators (Build Time)"]
    Gen --> Generated["GFramework.Game.Config.Generated (DTOs, Tables, Extensions)"]
    Schema --> Loader["YamlConfigLoader / GodotYamlConfigLoader"]
    Yaml["config/**/*.yaml"] --> Loader
    Generated --> Loader
    Loader --> Validate["Schema & Cross-Table Validation"]
    Validate --> Registry["ConfigRegistry (IConfigRegistry)"]
    Reload["Hot Reload Watcher (Dev Only)"] -. "Atomic table swap on success" .-> Registry
```

## Files and project setup {#project}

1. Install `GeWuYou.GFramework.Game`, `GeWuYou.GFramework.Game.Yaml` (for `YamlConfigLoader`, `GameConfigBootstrap`, and `GameConfigModule`), and `GeWuYou.GFramework.Game.SourceGenerators`. For Godot 4.8 `res://` loading, also install `GeWuYou.GFramework.Godot.Yaml`.
2. Place JSON Schema files under `schemas/` (named `*.schema.json`). Place YAML data files inside the directory specified by `x-gframework-config-path`, storing one record per YAML file.
3. When referencing the generator via NuGet, `schemas/**/*.schema.json` files are included automatically as compilation inputs. When using a local `<ProjectReference>`, add them explicitly as `AdditionalFiles` in your `.csproj`:

```xml
<ItemGroup>
  <AdditionalFiles Include="schemas\**\*.schema.json" />
</ItemGroup>
```

4. Build the project. The generator emits strongly typed config types, table wrappers, and `RegisterAllGeneratedConfigTables()` under the `GFramework.Game.Config.Generated` namespace.

## Schema and data {#schema}

The `GodotIntegration` sample defines an integer ID and a validated speed range for each gameplay record:

<<< ../../Samples/GodotIntegration/schemas/gameplay.schema.json{json}

<<< ../../Samples/GodotIntegration/config/gameplay/default.yaml{yaml}

Follow these schema rules so both the source generator and runtime validator interpret the contract identically:

- Always set `"additionalProperties": false` on object definitions to catch typoed YAML keys.
- Declare a single `items` schema for arrays.
- Represent record variants with explicit object fields and supported object-level validation conditions rather than dynamic untyped maps.
- See the [configuration generator reference](../source-generators/schema-config-generator.md) for the complete list of supported JSON Schema keywords and generator diagnostics.

## Load and read tables {#load}

For direct loading in console tools, tests, or simple hosts, construct a `ConfigRegistry` and register all generated tables on `YamlConfigLoader`:

```csharp
using GFramework.Game.Abstractions.Config;
using GFramework.Game.Config;
using GFramework.Game.Config.Generated;

var registry = new ConfigRegistry();
var loader = new YamlConfigLoader("config-root")
    .RegisterAllGeneratedConfigTables();

try
{
    await loader.LoadAsync(registry).ConfigureAwait(false);
}
catch (ConfigLoadException error)
{
    Console.Error.WriteLine(error.Message);
    throw;
}

var table = registry.GetTable<int, GameplayConfig>("gameplay");
var defaults = table.Get(1);
```

Set `config-root` to the directory that contains both `config/` and `schemas/`. Pass `IConfigRegistry` to gameplay consumers as an explicit instance dependency rather than through static globals.

### Managed bootstrap and hot reload

Use `GameConfigBootstrap` when you want one long-lived object to coordinate initial loading, loader registration, and optional development-time hot reload:

```csharp
using GFramework.Game.Config;
using GFramework.Game.Config.Generated;

using var bootstrap = new GameConfigBootstrap(new GameConfigBootstrapOptions
{
    RootPath = "config-root",
    ConfigureLoader = static loader => loader.RegisterAllGeneratedConfigTables(),
    EnableHotReload = isDevelopment
});

await bootstrap.InitializeAsync().ConfigureAwait(false);
var registry = bootstrap.Registry;
```

Lifecycle transitions in `GameConfigBootstrap` are serialized: if initialization or hot-reload startup fails midway, the bootstrap instance retains its prior stable state instead of exposing half-initialized tables.

## Godot exports and reloads {#godot}

In Godot 4.8 projects, exported builds pack files inside `res://` PCK archives rather than loose OS directories:

- Install `GeWuYou.GFramework.Godot.Yaml` and use `GodotYamlConfigLoader` (`GFramework.Godot.Config`) to read schema and YAML files from `res://` (`GeWuYou.GFramework.Godot` itself stays free of `YamlDotNet`).
- Add `*.yaml` and `*.schema.json` to the non-resource export filters in your Godot export preset so raw text files are included in exported builds.
- During local development, enable hot reload against an accessible OS filesystem path (resolved outside the packed archive). If an edited YAML file fails validation, log the diagnostics and retain the previously loaded table.
- Dispose the reload handle (or `GameConfigBootstrap`) when the game session ends.

::: warning Never assume loose files in exported builds
`YamlConfigLoader` reads via standard .NET filesystem APIs (`System.IO`). Inside an exported Godot build, reading `res://` paths requires `GodotYamlConfigLoader`.
:::

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `ConfigRegistry` | `GFramework.Game.Config` | Stores loaded `IConfigTable` instances by table name | Read-safe after load; pass as singleton `IConfigRegistry` |
| `YamlConfigLoader` | `GFramework.Game.Config` | Reads YAML + schemas from disk, validates records, and populates a registry (`GeWuYou.GFramework.Game.Yaml`) | Configure once before `LoadAsync`; caller owns lifetime |
| `GameConfigBootstrap` | `GFramework.Game.Config` | Manages initial load, `Registry`, and optional hot-reload watcher together (`GeWuYou.GFramework.Game.Yaml`) | Serialized transitions; caller disposes on shutdown |
| `ConfigLoadException` | `GFramework.Game.Abstractions.Config` | Reports structured `ConfigLoadDiagnostic` errors (`ConfigLoadFailureKind`) | Thrown on parse, schema, or reference failure |
| `GodotYamlConfigLoader` | `GFramework.Godot.Config` | Reads schema and YAML text via Godot's virtual filesystem (`res://`, `GeWuYou.GFramework.Godot.Yaml`) | Main-thread/Godot FileAccess compatible |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "VS Code configuration tool", "description": "Browse domains, edit records with schema-backed forms, and batch-edit scalars.", "href": "/game/config-tool", "badge": "Tooling"},
  {"title": "DLC and data mods", "description": "Layer base tables with patch-based content packs and save snapshots.", "href": "/game/content-packs", "badge": "Extensibility"},
  {"title": "Schema config generator reference", "description": "Check supported JSON Schema keywords, types, and Roslyn diagnostics.", "href": "/source-generators/schema-config-generator", "badge": "Reference"},
  {"title": "Gameplay stat evaluation", "description": "See TurnBasedStats combine generated potion tables with StatEvaluator.", "href": "/game/gameplay-stats", "badge": "Sample"}
]' />
