---
title: "Source generators"
description: "Choose and configure GFramework Roslyn source generators by compile-time task."
doc_type: "reference"
packages:
  - "GeWuYou.GFramework.Core.SourceGenerators"
  - "GeWuYou.GFramework.Game.SourceGenerators"
  - "GeWuYou.GFramework.Cqrs.SourceGenerators"
  - "GeWuYou.GFramework.Godot.SourceGenerators"
host: "any-dotnet-or-godot"
key_apis:
  - "GenerateEnumExtensionsAttribute"
  - "PriorityAttribute"
  - "GeneratedConfigCatalog"
  - "CqrsRegistration.CreateRegistry"
  - "GetNodeAttribute"
  - "BindNodeSignalAttribute"
  - "AutoSceneAttribute"
  - "AutoRegisterExportedCollectionsAttribute"
difficulty: "intermediate"
---

# Source generators {#overview}

Stringly typed node paths (`GetNode<Label>("Panel/Title")`), forgotten `-=` signal unsubscriptions, hand-typed `InputMap` action names, reflection-heavy CQRS handler scanning, and hand-synced config DTOs all share the same flaw: they fail **at runtime** instead of **at compile time**.

GFramework ships incremental Roslyn source generators in dedicated `GeWuYou.GFramework.*.SourceGenerators` packages. For Godot projects, `GeWuYou.GFramework.Godot.All` aggregates only the Godot runtime and Godot source generators; Core, Game, and CQRS generators are still installed directly in the projects that use them. Together, they turn scene trees, `project.godot`, JSON schemas, and CQRS handlers into AOT-friendly C# code and actionable `GF_*` diagnostics during compilation.

## Consumer-only installation model {#consumer-only}

Runtime packages (`GeWuYou.GFramework.Core`, `GeWuYou.GFramework.Game`, `GeWuYou.GFramework.Cqrs`, `GeWuYou.GFramework.Godot`) do **not** bundle source generators transitively. Install each generator package directly in the consuming project that declares the target types, handlers, schemas, or `project.godot` file, and keep its version aligned with the matching runtime package.

```mermaid
flowchart LR
    P["Consuming Project (.csproj)"] --> R["Runtime Package (Core / Game / Cqrs / Godot)"]
    P --> G["Generator Package (*.SourceGenerators)"]
    G --> A["Bundled Attributes & MSBuild Targets"]
    G --> S["Generated *.g.cs + GF_* Diagnostics"]
    S --> C["C# Compilation (No Runtime Reflection)"]
```

::: warning Keep runtime and generator versions aligned
Generator packages target `netstandard2.0` as Roslyn analyzers, but the code they emit binds to specific runtime contracts (such as `ICqrsHandlerRegistry`, `YamlConfigLoader`, or `SceneBehaviorFactory`). Mismatched versions can trigger compile-time contract diagnostics (for example `GF_Cqrs_002`).
:::

## Generator catalog {#catalog}

| Generator package | Target host | Generators & capabilities | Guide |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Core.SourceGenerators` | Any .NET (`net10.0`) | Enum test helpers (`IsXxx`, `IsIn`, plus opt-in zero-alloc `ToStringFast` / `TryParseFast` / `IsDefinedFast` / `GetValues`) | [Enum Extensions Generator](./enum-generator.md) |
| `GeWuYou.GFramework.Core.SourceGenerators` | Any .NET (`net10.0`) | Attribute-driven `IPrioritized` implementation | [Priority Property Generator](./priority-generator.md) |
| `GeWuYou.GFramework.Game.SourceGenerators` | Any .NET (`net10.0`) | Strongly typed config classes, tables, bindings, `GeneratedConfigCatalog` (`*.schema.json`), and `[GenerateSettingsData]` (`GF_SettingsData_001..006`) | [Schema Config Generator](./schema-config-generator.md) |
| `GeWuYou.GFramework.Cqrs.SourceGenerators` | Any .NET (`net10.0`) | Assembly-level CQRS handler registry and zero-reflection invoker descriptors | [CQRS Handler Registry Generator](./cqrs-handler-registry-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET (`net10.0`) | Strongly typed `AutoLoads`, `InputActions`, `LayerNames`, `AudioBuses`, `ThemeVariations` / `ThemeColors` / `ThemeConstants` / `ThemeFontSizes` / `ThemeFonts` (`<GFrameworkPrimaryThemeFile>`), `ShaderParams` (`.gdshader`), and `AudioCues` (`*audio_manifest*.json`) | [Godot Project Metadata Generator](./godot-project-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET (`net10.0`) | Strongly typed `LocalizationKeys` (with `[LocalizationArity(N)]` metadata) and arity-checked `TypedLocalizationAccessor` from `.po` catalogs | [PO Localization Generator](./po-localization-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET (`net10.0`) | Strongly typed, lazily cached `Nodes` accessor from `.tscn` scenes (`[SceneTree]`) | [Scene Tree Generator](./scene-tree-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET (`net10.0`) | Compile-time `GetNode` / `GetNodeOrNull` field injection with `.tscn` validation | [Node Lookup Generator](./get-node-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET (`net10.0`) | Declarative Godot CLR signal subscribe/unsubscribe wiring | [Node Signal Binding Generator](./bind-node-signal-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET (`net10.0`) | Keyed `ISceneBehavior` wrapper (`SceneKeyStr`, `GetScene()`) | [Scene Wrapper Generator](./auto-scene-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET (`net10.0`) | Batch registration of `[Export]` collections into a host registry | [Exported Collections Generator](./auto-register-exported-collections-generator.md) |

## Inspecting generated source files {#inspect-generated-code}

To inspect the exact `.g.cs` files emitted during compilation, enable compiler output emission in the consuming `.csproj`:

```xml
<PropertyGroup>
  <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
  <CompilerGeneratedFilesOutputPath>$(BaseIntermediateOutputPath)Generated</CompilerGeneratedFilesOutputPath>
</PropertyGroup>
```

You can also view generated files directly under **Dependencies → Analyzers** in Rider or Visual Studio without writing files to disk.

## Common diagnostics {#common-diagnostics}

Shared structural rules apply across multiple generators:

| Diagnostic ID | Severity | Cause | Fix |
| --- | --- | --- | --- |
| `GF_Common_001` | Error | Target type is not declared `partial` | Add the `partial` modifier to all declarations of the type |
| `GF_Common_002` | Error | User code defines a zero-parameter method or member with a reserved generated name (such as `__InjectGetNodes_Generated` or `GetScene`) | Rename or remove the conflicting member |

::: tip Zero runtime attribute DLLs (`RegisterPostInitializationOutput`)
As of v5.0, `GeWuYou.GFramework.Core.SourceGenerators`, `GeWuYou.GFramework.Game.SourceGenerators`, and `GeWuYou.GFramework.Godot.SourceGenerators` emit all compile-time attributes as `internal` source files via `RegisterPostInitializationOutput`. No `*.SourceGenerators.Abstractions` assemblies are shipped or copied to build output.
:::

## Common pitfalls {#pitfalls}

1. **Forgetting to opt into `.tscn` / `.tres` / `.po` / `.gdshader` / `*audio_manifest*.json` `AdditionalFiles`**: `project.godot` is included automatically, whereas `.tscn`, `.tres`, `.po`, `.gdshader`, and `*audio_manifest*.json` collection is opt-in (`<GFrameworkAutoIncludeGodotScenes>true</GFrameworkAutoIncludeGodotScenes>`, `<GFrameworkAutoIncludeGodotShaders>true</GFrameworkAutoIncludeGodotShaders>`, etc.) to keep builds lean. Enable the matching MSBuild switch or add explicit `<AdditionalFiles>` entries when using `[SceneTree]`, `[GetNode]` `.tscn` validation, `AudioBuses`, `ShaderParams`, `AudioCues`, or PO localization generation.
2. **Expecting transitive generators from a shared library**: Installing a generator in `MyGame.Core` does not run it on `MyGame.Godot`. Add the generator package directly to each `.csproj` that declares annotated types or handlers.
3. **Editing `project.godot` or `.tscn` without rebuilding**: Incremental generators refresh when Roslyn observes updated `AdditionalFiles`; trigger a C# build after editing scenes or Project Settings so IntelliSense reflects renamed nodes or input actions.

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"CQRS Handler Registry Generator","description":"Replace runtime assembly scanning with compile-time handler registration and typed invokers.","href":"/source-generators/cqrs-handler-registry-generator","badge":"CQRS"},
  {"title":"Schema Config Generator","description":"Generate C# config models, lookup tables, and catalog helpers from JSON schemas.","href":"/source-generators/schema-config-generator","badge":"Game"},
  {"title":"Node Lookup Generator","description":"Eliminate stringly typed GetNode boilerplate in Godot C# nodes.","href":"/source-generators/get-node-generator","badge":"Godot"},
  {"title":"Roslyn Analyzers","description":"Enforce architectural boundaries and framework rules at compile time.","href":"/analyzers/","badge":"Analyzers"}
]' />
