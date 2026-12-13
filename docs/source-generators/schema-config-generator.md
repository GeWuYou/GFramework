---
title: "Schema config generator"
description: "Generate strongly typed C# config classes, lookup tables, bindings, and project catalogs from JSON schemas."
packages:
  - "GeWuYou.GFramework.Game.SourceGenerators"
  - "GeWuYou.GFramework.Game"
host: "any-dotnet-or-godot"
key_apis:
  - "GeneratedConfigCatalog"
  - "GeneratedConfigRegistrationOptions"
  - "GeneratedConfigRegistrationExtensions.RegisterAllGeneratedConfigTables"
  - "YamlConfigLoader"
difficulty: "intermediate"
---

# Schema config generator {#overview}

The schema config generator turns `*.schema.json` files in your game project into strongly typed C# configuration models, keyed table wrappers, optional secondary lookup indexes, `YamlConfigLoader` registration extensions, and a project-wide `GeneratedConfigCatalog`.

It shares the same validated schema subset across three layers—runtime `YamlConfigLoader`, compile-time `SchemaConfigGenerator`, and the VS Code configuration extension—so invalid schema shapes fail fast at build time rather than drifting silently between tools and runtime.

## Installation and MSBuild inputs {#inputs}

Install `GeWuYou.GFramework.Game.SourceGenerators` in the consuming project at the same version as `GeWuYou.GFramework.Game`:

```bash
dotnet add package GeWuYou.GFramework.Game
dotnet add package GeWuYou.GFramework.Game.SourceGenerators
```

The package's MSBuild `.targets` file automatically collects `$(GFrameworkConfigSchemaDirectory)/**/*.schema.json` (defaulting to `schemas/**/*.schema.json`) as `AdditionalFiles`. To place schemas in a different directory, override the property in your `.csproj`:

```xml
<PropertyGroup>
  <GFrameworkConfigSchemaDirectory>assets/config-schemas</GFrameworkConfigSchemaDirectory>
</PropertyGroup>
```

::: info Project-reference workflow
When referencing `GFramework.Game.SourceGenerators` via `<ProjectReference OutputItemType="Analyzer" ReferenceOutputAssembly="false" />` instead of NuGet, add `<AdditionalFiles Include="schemas\**\*.schema.json" />` explicitly in the consuming `.csproj`.
:::

## Schema example {#example}

Create `schemas/monster.schema.json`:

```json
{
  "type": "object",
  "title": "Monster Config",
  "description": "Combat stats and spawn metadata for monsters.",
  "x-gframework-config-path": "monsters",
  "additionalProperties": false,
  "required": ["id", "name", "faction", "hp"],
  "properties": {
    "id": {
      "type": "integer",
      "minimum": 1
    },
    "name": {
      "type": "string",
      "minLength": 1
    },
    "faction": {
      "type": "string",
      "enum": ["undead", "beast", "construct"],
      "x-gframework-index": true
    },
    "hp": {
      "type": "integer",
      "minimum": 1,
      "default": 100
    },
    "drop_table_id": {
      "type": "string",
      "x-gframework-ref-table": "drop_table"
    }
  }
}
```

## Generated artifacts {#generated-output}

All generated types are emitted in `namespace GFramework.Game.Config.Generated`.

| Generated file | Primary type | Purpose |
| --- | --- | --- |
| `<Entity>Config.g.cs` | `MonsterConfig` | Strongly typed CLR model (nested objects become `<Property>Config`, required scalars stay non-nullable, constraints appear in XML docs) |
| `<Entity>Table.g.cs` | `MonsterTable` | Keyed table wrapper exposing `Get`, `TryGet`, `All`, and generated lookup methods for `x-gframework-index: true` fields |
| `<Entity>ConfigBindings.g.cs` | `MonsterConfigBindings` | Table metadata (`ConfigDomain`, `TableName`, `ConfigRelativePath`, `SchemaRelativePath`) and `RegisterMonsterTable(...)` extension on `YamlConfigLoader` |
| `GeneratedConfigCatalog.g.cs` | `GeneratedConfigCatalog`, `GeneratedConfigRegistrationOptions`, `GeneratedConfigRegistrationExtensions` | Project-wide catalog and one-line `loader.RegisterAllGeneratedConfigTables(...)` bootstrap helper |

### Bootstrap registration example {#bootstrap}

```csharp
using GFramework.Game.Config;
using GFramework.Game.Config.Generated;

var loader = new YamlConfigLoader(configRootPath)
    .RegisterAllGeneratedConfigTables();

await loader.LoadAllAsync(cancellationToken);

// Optional filtering or custom key comparers:
var subsetLoader = new YamlConfigLoader(configRootPath)
    .RegisterAllGeneratedConfigTables(new GeneratedConfigRegistrationOptions
    {
        IncludedConfigDomains = ["monster"],
        MonsterComparer = EqualityComparer<int>.Default,
    });
```

## Custom GFramework schema extensions {#custom-metadata}

| Extension keyword | Location | Supported values | Purpose |
| --- | --- | --- | --- |
| `x-gframework-config-path` | Root schema object | Relative directory string | Overrides the YAML directory relative to the config root (defaults to the schema base name). |
| `x-gframework-index` | Top-level required non-key scalar property | `true` / `false` | Generates a read-only exact-match lookup index on `<Entity>Table`. Disallowed on `id`, optional fields, nested properties, arrays, objects, or `x-gframework-ref-table` properties. |
| `x-gframework-ref-table` | Scalar property | Target table name string | Documents and validates cross-table foreign key references against another config table. |

## Schema keywords {#keywords}

| Category | Supported keywords | CLR / generator behavior |
| --- | --- | --- |
| Types | `integer` (`int`/`int?`), `number` (`double`/`double?`), `boolean` (`bool`/`bool?`), `string` (`string`/`string?`), `object`, `array` | Required `id` on root must be `integer` or `string`. |
| Value | `default`, `enum`, `const`, `not` | Emits default initializers where applicable and documents value rules. |
| Number | `minimum`, `maximum`, `exclusiveMinimum`, `exclusiveMaximum`, `multipleOf` | Preserved in XML docs and enforced by runtime/tooling validators. |
| String | `minLength`, `maxLength`, `pattern`, `format` | Supported `format` values: `date`, `date-time`, `duration`, `email`, `time`, `uri`, `uuid`. |
| Array | Single object-valued `items`, `minItems`, `maxItems`, `uniqueItems`, `contains`, `minContains`, `maxContains` | Rejects tuple/open-array keywords (`prefixItems`, `additionalItems`, `unevaluatedItems`). |
| Object | `properties`, `required`, `additionalProperties: false`, `minProperties`, `maxProperties`, `dependentRequired`, `dependentSchemas` | Object schemas are closed; rejects `additionalProperties` other than `false`, `patternProperties`, `propertyNames`, `unevaluatedProperties`. |
| Composition | `allOf`, object-focused `if` / `then` / `else` | Rejects `oneOf` and `anyOf` so generated CLR shapes remain deterministic. |

::: warning Identifier normalization collisions
Schema property keys are normalized to PascalCase C# identifiers (for example `max_hp` → `MaxHp`). Declaring two sibling keys that normalize to the same identifier (such as `max_hp` and `maxHp`) triggers `GF_ConfigSchema_014`.
:::

## Diagnostics {#diagnostics}

| Diagnostic ID | Severity | Cause |
| --- | --- | --- |
| `GF_ConfigSchema_001` | Error | Schema file is unreadable or contains invalid JSON syntax |
| `GF_ConfigSchema_002` | Error | Root schema is not `"type": "object"` or lacks `"properties"` |
| `GF_ConfigSchema_003` | Error | Root schema does not declare a required `id` property |
| `GF_ConfigSchema_004` | Error | Property uses an unsupported or missing `type` (or invalid `object-ref`) |
| `GF_ConfigSchema_005` | Error | Root `id` property type is neither `integer` nor `string` |
| `GF_ConfigSchema_006` | Error | Schema file name or property key cannot be mapped to a valid C# identifier |
| `GF_ConfigSchema_007` | Error | Invalid `x-gframework-config-path` metadata |
| `GF_ConfigSchema_008` | Error | Invalid `x-gframework-index` metadata or applied to an ineligible field |
| `GF_ConfigSchema_009` | Error | Invalid or unsupported string `format` keyword |
| `GF_ConfigSchema_010` | Error | Invalid `dependentRequired` object metadata |
| `GF_ConfigSchema_011` | Error | Invalid `dependentSchemas` object metadata |
| `GF_ConfigSchema_012` | Error | Invalid `allOf` metadata |
| `GF_ConfigSchema_013` | Error | Invalid `if` / `then` / `else` conditional schema metadata |
| `GF_ConfigSchema_014` | Error | Two sibling schema keys collide after C# identifier normalization |
| `GF_ConfigSchema_015` | Error | Unsupported combinator keyword (`oneOf` or `anyOf`) |
| `GF_ConfigSchema_016` | Error | Unsupported open-object keyword (`additionalProperties != false`, `patternProperties`, `propertyNames`, `unevaluatedProperties`) |
| `GF_ConfigSchema_017` | Error | Unsupported array-shape keyword (`prefixItems`, `additionalItems`, `unevaluatedItems`) |

## Related pages {#related}

- [Typed game configuration](../game/config-system.md)
- [VS Code configuration tool](../game/config-tool.md)
- [DLC and data mods](../game/content-packs.md)
