---
title: "Installation & Packages"
description: "Complete NuGet package catalog, decision tree, target frameworks, source generators, analyzers, and Godot 4.8 migration guide."
packages: ["GeWuYou.GFramework", "GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Godot.All", "GeWuYou.GFramework.Testing", "GeWuYou.GFramework.Analyzers"]
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis: ["EnableGFrameworkGlobalUsings", "GFrameworkExcludedUsing", "Architecture", "GodotGameHost"]
difficulty: "beginner"
---

# Installation & Packages {#overview}

GFramework publishes focused NuGet packages under the `GeWuYou.GFramework.*` prefix. Install only the layer your project needs; higher-level runtime packages pull in their required lower-level runtimes automatically, while compile-time generators and analyzers stay strictly opt-in in consumer projects.

## Package Selection Decision Tree {#decision-tree}

```mermaid
flowchart TD
    Start["What are you building?"] --> Q1{"Need Godot 4.8 .NET engine integration?"}
    Q1 -- "Yes (net10.0)" --> GodotChoice{"Want the full Godot bundle in one package?"}
    GodotChoice -- "Yes (all-in-one)" --> GodotAll["Install GeWuYou.GFramework.Godot.All"]
    GodotChoice -- "No (modular)" --> Godot["Install GeWuYou.GFramework.Godot"]
    Godot --> GodotOpt["Optional: Godot.Yaml / Godot.Vfx / Godot.SourceGenerators / Analyzers"]
    Godot --> GodotNet{"Need multiplayer?"}
    GodotNet -- "ENet" --> AddEnet["Add GeWuYou.GFramework.Networking + Godot.Networking"]
    GodotNet -- "Steam" --> AddSteam["Add GeWuYou.GFramework.Networking + Networking.Steam"]
    Q1 -- "No (net8.0 / net9.0 / net10.0)" --> Q2{"Need configs, saves, mods, or UI/scene routing?"}
    Q2 -- "Yes" --> GameOrMeta{"Also want CQRS out of the box?"}
    GameOrMeta -- "Yes" --> Meta["Install GeWuYou.GFramework (Meta-Package)"]
    GameOrMeta -- "No" --> Game["Install GeWuYou.GFramework.Game"]
    Q2 -- "No" --> Q3{"Need Architecture lifecycle, events, or coroutines?"}
    Q3 -- "Yes" --> Core["Install GeWuYou.GFramework.Core"]
    Core --> CoreOpt["Optional: Cqrs / Ecs.Arch / Networking"]
    Q3 -- "No (zero DI / zero framework)" --> Gameplay["Install Gameplay.Stats / Timing / Grid / Common"]
```

## Complete Package Catalog {#packages}

### Runtime & Meta Packages

| Package ID | Target Frameworks | Direct Dependencies | Responsibility |
| --- | --- | --- | --- |
| `GeWuYou.GFramework` | `net8.0;net9.0;net10.0` | `Core`, `Cqrs`, `Cqrs.Abstractions`, `Game`, `Game.Yaml` | Meta-package aggregating the standard engine-independent runtime stack (`Core` + `Cqrs` + `Game` + `Game.Yaml`) |
| `GeWuYou.GFramework.Core` | `net8.0;net9.0;net10.0` | `Core.Abstractions`, `Gameplay.Timing` | `Architecture` lifecycle & DI orchestration, `IEventBus`, `StateMachine`, `BindableProperty<T>`, `Store<TState>`, coroutines, resource leases, pause stack, object pools, localization, `Option`/`Result` |
| `GeWuYou.GFramework.Cqrs` | `net8.0;net9.0;net10.0` | `Cqrs.Abstractions`, `Core.Abstractions` | `ICqrsRuntime`, commands, queries, notifications, streaming (`IAsyncEnumerable<T>`), and standard DI pipeline behaviors |
| `GeWuYou.GFramework.Game` | `net8.0;net9.0;net10.0` | `Core`, `Game.Abstractions` | `ConfigRegistry`, content pack discovery/resolution, code mods, versioned saves (`VersionedDocumentStore<T>`, `SaveRepository<TSaveData>`, `DataRepository`, `IStorageBackup`), player settings, UI/scene/input routing (no `YamlDotNet` dependency) |
| `GeWuYou.GFramework.Game.Yaml` | `net8.0;net9.0;net10.0` | `Game`, `Core`, `Game.Abstractions`, `Core.Abstractions` | Optional YAML configuration loading (`YamlConfigLoader`, `GameConfigBootstrap`, `GameConfigModule`), JSON Schema & cross-table validation, hot reload, and multi-pack YAML content patching (`ContentCatalogLoader`) |
| `GeWuYou.GFramework.Game.Harmony` | `net8.0;net9.0;net10.0` | `Game` | Harmony method-patching bridge for runtime code mods |
| `GeWuYou.GFramework.Gameplay.Stats` | `net8.0;net9.0;net10.0` | None (standalone) | Engine-independent ordered evaluation of gameplay statistics |
| `GeWuYou.GFramework.Gameplay.Timing` | `net8.0;net9.0;net10.0` | None (standalone) | Fixed timing and deterministic simulation steps |
| `GeWuYou.GFramework.Gameplay.Grid` | `net8.0;net9.0;net10.0` | None (standalone) | Grid coordinates and distance calculations |
| `GeWuYou.GFramework.Gameplay.Common` | `net8.0;net9.0;net10.0` | None (standalone) | Embedded JSON data loading and lightweight event buffers |
| `GeWuYou.GFramework.Godot` | `net10.0` | `Game`, `Game.Abstractions`, `Core.Abstractions` | Godot 4.8 `.NET` host (`GodotGameHost`), main-thread `IGameDispatcher`, scene/UI/splash mounting, InputMap, signal binding, node pools, Godot storage/settings/logging |
| `GeWuYou.GFramework.Godot.All` | `net10.0` | `Godot`, `Godot.Vfx`, `Godot.Yaml`, `Godot.Networking`, `Godot.SourceGenerators`, `Analyzers` | Consumer-facing Godot 4.8 `.NET` meta-package aggregating the full Godot runtime stack, source generators, and analyzers in one package reference |
| `GeWuYou.GFramework.Godot.Yaml` | `net10.0` | `Godot`, `Game.Yaml` | Optional Godot `res://` / `user://` YAML config loader (`GodotYamlConfigLoader`) with editor hot reload and exported-build runtime cache synchronization |
| `GeWuYou.GFramework.Godot.Vfx` | `net10.0` | `Godot`, `Gameplay.Common` | Optional Godot 4.8 VFX, sprite-sheet manifests, act choreography, hitstop/camera trauma, floating text, budgeted VFX pooling, `gl_compatibility` shaders, and zero-SDK layered mesh portraits |
| `GeWuYou.GFramework.Ecs.Arch` | `net8.0;net9.0;net10.0` | `Core`, `Ecs.Arch.Abstractions` | Arch ECS runtime (`ArchEcsModule`, `ArchRuntime`, `AddArch`) with 3-phase update and deterministic teardown |
| `GeWuYou.GFramework.Networking` | `net8.0;net9.0;net10.0` | `Networking.Abstractions` | Engine-independent host seat authority, zero-reflection JSON packet framing codecs, and in-memory loopback transport |
| `GeWuYou.GFramework.Godot.Networking` | `net10.0` | `Networking.Abstractions` | Standalone Godot 4.8 ENet peer transport adapter without mutating `SceneTree` multiplayer state |
| `GeWuYou.GFramework.Networking.Steam` | `net8.0;net9.0;net10.0` | `Networking.Abstractions` | Engine-independent Steamworks peer transport, lobby platform, native library resolver, and local loopback test runtime |
| `GeWuYou.GFramework.Testing` | `net8.0;net9.0;net10.0` | `Core`, `Core.Abstractions`, `Game`, `Game.Abstractions` | Test-framework-agnostic, AOT-compatible test doubles and harnesses (`TestArchitectureHarness`, `ManualTimeSource`, fault-injectable `InMemoryStorage`, `EventRecorder<TEvent>`, `InMemorySettingsRepository`) |

### Contract Packages (`.Abstractions`)

Reference `.Abstractions` directly in pure domain or shared contract class libraries that should not take a dependency on concrete implementations.

| Package ID | Target Framework | Purpose |
| --- | --- | --- |
| `GeWuYou.GFramework.Core.Abstractions` | `netstandard2.1` | Core lifecycle, DI, event bus, state, coroutine, resource, pause, pool, and localization contracts |
| `GeWuYou.GFramework.Cqrs.Abstractions` | `netstandard2.1` | CQRS request, notification, stream, handler, pipeline behavior, and `ICqrsRuntime` contracts |
| `GeWuYou.GFramework.Game.Abstractions` | `netstandard2.1` | Configuration, storage, backup, data/save, setting, scene, UI, input, and mod contracts |
| `GeWuYou.GFramework.Ecs.Arch.Abstractions` | `netstandard2.1` | Arch ECS runtime, system lifecycle, and telemetry snapshot contracts |
| `GeWuYou.GFramework.Networking.Abstractions` | `netstandard2.1` | Peer transport, packet codec, lobby, and host seat authority contracts |

### Compile-Time Packages (Source Generators & Analyzers)

::: warning Install only in consumer projects
Never reference `*.SourceGenerators` or `GeWuYou.GFramework.Analyzers` from shared contract libraries expecting them to flow transitively as runtime dependencies. All five packages target `netstandard2.0` and run exclusively inside the C# compiler (`PrivateAssets="all"`).
:::

| Package ID | Target Framework | Purpose |
| --- | --- | --- |
| `GeWuYou.GFramework.Core.SourceGenerators` | `netstandard2.0` | Compile-time enum extensions and priority property generation |
| `GeWuYou.GFramework.Cqrs.SourceGenerators` | `netstandard2.0` | Compile-time CQRS handler registry generation (eliminates runtime assembly scanning) |
| `GeWuYou.GFramework.Game.SourceGenerators` | `netstandard2.0` | JSON Schema to typed C# configuration loader generation |
| `GeWuYou.GFramework.Godot.SourceGenerators` | `netstandard2.0` | Godot project metadata, typed node lookup, signal binding, scene wrapper, and exported collection registration |
| `GeWuYou.GFramework.Analyzers` | `netstandard2.0` | Zero-runtime-dependency Roslyn analyzers (`GF_Size_*`, `GF_Arch_*`, `GF_Life_*`, `GF_Godot_*`, `GF_Reflect_001`, `GF_Det_001`, `GF_Config_001`) configured via `.editorconfig` |

### Install via CLI

```bash
# Minimal pure-C# host
dotnet add package GeWuYou.GFramework.Core

# Or full non-engine stack (Core + Cqrs + Game)
dotnet add package GeWuYou.GFramework

# Or Godot 4.8 .NET all-in-one bundle (Godot + Vfx + Yaml + Networking + SourceGenerators + Analyzers)
dotnet add package GeWuYou.GFramework.Godot.All

# Or modular Godot 4.8 .NET project (brings in Game + Core)
dotnet add package GeWuYou.GFramework.Godot
dotnet add package GeWuYou.GFramework.Godot.SourceGenerators
dotnet add package GeWuYou.GFramework.Analyzers

# Test project helper package (test-framework agnostic, AOT-compatible)
dotnet add package GeWuYou.GFramework.Testing
```

`Game` transitively brings in `Core`, and `Godot` transitively brings in `Game` (and `Core`). `Cqrs`, `Game.Yaml`, `Godot.Yaml`, `Godot.Vfx`, `Ecs.Arch`, `Networking`, `Godot.Networking`, and `Networking.Steam` are explicitly opt-in (the meta-package `GeWuYou.GFramework` aggregates `Core`, `Cqrs`, `Game`, and `Game.Yaml`).

## Requirements {#requirements}

| Component | Requirement | Notes |
| --- | --- | --- |
| Non-Godot runtime packages | `net8.0`, `net9.0`, or `net10.0` | Includes `Core`, `Cqrs`, `Game`, `Game.Yaml`, `Game.Harmony`, `Gameplay.*`, `Ecs.Arch`, `Networking`, `Networking.Steam`, `Testing`, and `GeWuYou.GFramework` |
| Godot integration packages | `net10.0` + **Godot .NET 4.8** | Applies to `GeWuYou.GFramework.Godot`, `GeWuYou.GFramework.Godot.All`, `GeWuYou.GFramework.Godot.Yaml`, `GeWuYou.GFramework.Godot.Vfx`, and `GeWuYou.GFramework.Godot.Networking` |
| Building this repository / running `Samples/` | .NET SDK `10.0.403` (or newer patch in the `10.0.4xx` feature band) | Enforced by repository root `global.json` (`rollForward: "latestPatch"`) |
| Standalone Python dev tools (`tools/gframework-game-tools`) | Python 3.11+ (standard library only) | Optional; see [Developer Tools](../tools/index.md) |

Existing Godot 4.7 or `net8.0` / `net9.0` Godot projects should read [Upgrading from Godot 4.7 / 1.x](#migration-godot-4-8) below.

## Upgrading from Godot 4.7 / 1.x {#migration-godot-4-8}

- **Previous usage**: `GeWuYou.GFramework.Godot` and `GeWuYou.GFramework.Godot.Networking` `1.5.x` and earlier targeted Godot .NET 4.7.x with `net8.0`, `net9.0`, and `net10.0`.
- **When it applies**:
  - Projects staying on Godot .NET 4.7.x or `net8.0` / `net9.0` should remain pinned on `1.5.x` (for example, `1.5.2`); non-Godot runtime packages continue to support `net8.0`, `net9.0`, and `net10.0`.
  - Upgrading to `2.0.0` or later for the Godot integration packages requires upgrading the Godot host to Godot .NET 4.8 and targeting `net10.0` in the Godot project and any project that directly references those packages.
- **Migration example**:

```xml
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="GeWuYou.GFramework.Godot" Version="2.0.0" />
    <!-- Optional standalone ENet peer transport adapter -->
    <PackageReference Include="GeWuYou.GFramework.Godot.Networking" Version="2.0.0" />
  </ItemGroup>
</Project>
```

```ini
; project.godot
config/features=PackedStringArray("4.8", "C#")
```

After upgrading, follow [Integrate Godot](../tutorials/godot-integration.md) to verify scene composition and the smoke workflow.

## Source Generation, Analyzers & Global Usings {#generators}

### Roslyn Source Generators

Add the `.SourceGenerators` package matching the feature you use in each consumer project. See the [Source Generators Guide](../source-generators/index.md) for every attribute and generated entry point across enums, priority metadata, JSON Schema configs, CQRS handler registries, and Godot node/signal/scene helpers.

### Static Analyzers

Install `GeWuYou.GFramework.Analyzers` to enforce file and `partial`-type size ceilings (`GF_Size_001`–`003`), namespace layer boundaries (`GF_Arch_001`), composition-root discipline (`GF_Arch_002`), and resource/subscription/`SynchronizationContext` safety (`GF_Life_001`–`003`) via `.editorconfig`. See the [Roslyn Analyzers Guide](../analyzers/index.md).

### Optional Package Global Usings

NuGet consumers can opt into package-provided transitive global usings in their `.csproj` and exclude individual namespaces when avoiding name collisions:

```xml
<PropertyGroup>
  <EnableGFrameworkGlobalUsings>true</EnableGFrameworkGlobalUsings>
</PropertyGroup>

<ItemGroup>
  <GFrameworkExcludedUsing Include="GFramework.Core.Extensions" />
</ItemGroup>
```

## Next Steps {#next}

<NextStepCards :columns="2" :items='[{"badge":"Hands-on","title":"5-Minute Quickstart","description":"Run Samples/MinimalApp and walk through Program.cs and OrderArchitecture.cs.","href":"/getting-started/quick-start.html"},{"badge":"Godot 4.8","title":"Integrate Godot","description":"Set up GodotGameHost, typed UI pages, and resource indexing in Godot 4.8 .NET.","href":"/tutorials/godot-integration.html"}]' />
