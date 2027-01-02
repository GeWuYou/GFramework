---
title: "Installation & Packages"
description: "Start Godot 4.8 .NET projects in one line with GeWuYou.GFramework.Godot.All, or compose modular v5.0 NuGet packages, analyzer presets, console logging, and .NET 10 SDK requirements."
packages: ["GeWuYou.GFramework.Godot.All", "GeWuYou.GFramework", "GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Godot.Acceptance", "GeWuYou.GFramework.Game.Modding", "GeWuYou.GFramework.Testing", "GeWuYou.GFramework.Analyzers"]
host: ".NET 10 & Godot 4.8 .NET"
key_apis: ["GFrameworkAnalyzerPreset", "EnableGFrameworkGlobalUsings", "GFrameworkExcludedUsing", "Architecture", "GodotGameHost"]
difficulty: "beginner"
---

# Installation & Packages {#overview}

GFramework v5.0 publishes focused `net10.0` NuGet packages under the `GeWuYou.GFramework.*` prefix. Whether you want **one command to wire up a complete Godot 4 project** or a single zero-dependency gameplay math library for a pure C# assembly, you can pick the exact footprint you need.

## Godot 4.8 .NET Developers: Start with One Line {#godot-one-line}

If you are building a Godot 4.8 `.NET` (`net10.0`) game, you do not have to cherry-pick a dozen individual packages. Run this single command inside your Godot game project directory:

```bash
dotnet add package GeWuYou.GFramework.Godot.All
```

That one reference bundles everything a Godot 4.8 game project typically needs:

- **Runtime stack**: `Godot` (transitively bringing in `Game` and `Core`), `Godot.Acceptance` (acceptance isolation, dev scripts, UI readability probe, debug console), `Godot.Vfx` (VFX, portraits, hitstop/trauma), and `Godot.Networking` (ENet peer transport). Add `GeWuYou.GFramework.Godot.Yaml` separately when you need YAML config loading (keeping the default meta-package free of `YamlDotNet`).
- **Compile-time productivity & guardrails**: `Game.SourceGenerators` (schema configs & `[GenerateSettingsData]`), `Godot.SourceGenerators` (typed node lookup, signal binding, `InputActions` & `LocalizationKeys` constants — zero runtime DLLs via `RegisterPostInitializationOutput`), and `GeWuYou.GFramework.Analyzers` (Roslyn static checks + 8 built-in CodeFixes + passive NuGet AI skills).

Next, add one property to your game `.csproj` to turn on the recommended strict Godot + NativeAOT analyzer preset so the compiler catches reflection, determinism, main-thread, and lifecycle mistakes from day one:

```xml
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="GeWuYou.GFramework.Godot.All" Version="5.6.0" />
  </ItemGroup>
</Project>
```

::: tip When NOT to install `Godot.All`
If your solution separates a **pure C# gameplay core (`MyGame.Core`)** from your **Godot presentation project (`MyGame.Godot`)**, install `GeWuYou.GFramework.Godot.All` only in `MyGame.Godot`. Keep `MyGame.Core` referencing only `GeWuYou.GFramework.Core` (or `*.Abstractions` / `Gameplay.*`) so your unit tests continue running in milliseconds without Godot.
:::

## Package Selection Decision Tree {#decision-tree}

Not sure which package combination fits your project? Follow this decision tree:

```mermaid
flowchart TD
    Start["What are you building?"] --> Q1{"Need Godot 4.8 .NET engine integration?"}
    Q1 -- "Yes (net10.0)" --> GodotChoice{"Want the full Godot bundle in one package?"}
    GodotChoice -- "Yes (recommended default)" --> GodotAll["Install GeWuYou.GFramework.Godot.All"]
    GodotChoice -- "No (fine-grained)" --> Godot["Install GeWuYou.GFramework.Godot"]
    Godot --> GodotOpt["Optional: Godot.Yaml / Godot.Vfx / Godot.SourceGenerators / Analyzers"]
    Godot --> GodotNet{"Need multiplayer?"}
    GodotNet -- "ENet" --> AddEnet["Add GeWuYou.GFramework.Networking + Godot.Networking"]
    GodotNet -- "Steam" --> AddSteam["Add GeWuYou.GFramework.Networking + Networking.Steam"]
    Q1 -- "No (net10.0)" --> Q2{"Need configs, saves, mods, or UI/scene routing?"}
    Q2 -- "Yes" --> GameOrMeta{"Also want CQRS out of the box?"}
    GameOrMeta -- "Yes" --> Meta["Install GeWuYou.GFramework (Meta-Package)"]
    GameOrMeta -- "No" --> Game["Install GeWuYou.GFramework.Game"]
    Q2 -- "No" --> Q3{"Need Architecture lifecycle, events, state machine, or coroutines?"}
    Q3 -- "Yes" --> Core["Install GeWuYou.GFramework.Core"]
    Core --> CoreOpt["Optional: Cqrs / Ecs.Arch / Networking / Analyzers"]
    Q3 -- "No (zero DI / zero framework)" --> Gameplay["Install Gameplay.Stats / Timing / Grid / Common"]
```

## Modular Adoption: Complete Package Catalog {#packages}

### Runtime & Meta Packages {#runtime-packages}

Higher-level runtime packages transitively bring in their required core runtime (`Game` brings in `Core`; `Godot` brings in `Game` and `Core`), while optional subsystems stay explicitly opt-in:

| Package ID | Target Frameworks | Direct Dependencies | Responsibility |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Godot.All` | `net10.0` | `Godot`, `Godot.Acceptance`, `Godot.Vfx`, `Godot.Networking`, `Game.SourceGenerators`, `Godot.SourceGenerators`, `Analyzers` | **All-in-one Godot 4.8 bundle**: single-line consumer meta-package combining the Godot runtime stack, acceptance tools, source generators, and analyzers |
| `GeWuYou.GFramework` | `net10.0` | `Core`, `Cqrs`, `Cqrs.Abstractions`, `Game` | **Engine-free meta-package**: aggregates `Core` + `Cqrs` + `Game` (AOT-clean; add `Game.Yaml` or `Game.Modding` only when needed) |
| `GeWuYou.GFramework.Core` | `net10.0` | `Core.Abstractions` | `Architecture` lifecycle & DI orchestration, `IEventBus`, HFSM `StateMachine`, `BindableProperty<T>`, `Store<TState>`, coroutines, resource leases, pause stack, generic `ObjectPool<T>`, BCP-47/CLDR localization, `Option`/`Result` (NativeAOT-compatible) |
| `GeWuYou.GFramework.Cqrs` | `net10.0` | `Cqrs.Abstractions`, `Core.Abstractions` | Zero-reflection `ICqrsRuntime`, commands, queries, notifications, streaming (`IAsyncEnumerable<T>`), explicit typed handler registration, performance & observability pipeline behaviors (NativeAOT-compatible) |
| `GeWuYou.GFramework.Game` | `net10.0` | `Core`, `Game.Abstractions` | `ConfigRegistry`, content packs, versioned saves (`VersionedDocumentStore<T>`, `SaveCatalogStore<TEntry, TPayload>`, `GuardedSaveWorkflow`, `ScopedStorage`), player settings (`SettingsModel<UnifiedSettingsDataRepository>`, `SettingsSystem`), UI/scene/input routing (no `YamlDotNet`, NativeAOT-compatible) |
| `GeWuYou.GFramework.Game.Modding` | `net10.0` | `Game`, `Game.Abstractions` | Isolated desktop code-mod host (`GameModHost`, `CodeModAdmission`, `GameModLoadContext`) kept separate from pure AOT cores |
| `GeWuYou.GFramework.Game.Yaml` | `net10.0` | `Game`, `Core`, `Game.Abstractions`, `Core.Abstractions` | Optional YAML config loading (`YamlConfigLoader`, `GameConfigBootstrap`), JSON Schema & cross-table validation, hot reload, and multi-pack YAML patching (`ContentCatalogLoader`) |
| `GeWuYou.GFramework.Game.Harmony` | `net10.0` | `Game.Modding` | Harmony method-patching bridge for runtime code mods |
| `GeWuYou.GFramework.Gameplay.Stats` | `net10.0` | None (standalone) | Engine-independent ordered stat evaluation engine and dirty-cached `StatContainer` |
| `GeWuYou.GFramework.Gameplay.Timing` | `net10.0` | None (standalone) | Fixed-step simulation clocks, `InputBuffer<T>`, and `CoyoteTime` action-feel windows |
| `GeWuYou.GFramework.Gameplay.Grid` | `net10.0` | None (standalone) | Grid coordinates and distance math |
| `GeWuYou.GFramework.Gameplay.Common` | `net10.0` | None (standalone) | Hierarchical gameplay tags (`GameplayTag` / `GameplayTagSet` / `GameplayTagQuery`), `DirtyFlushDebouncePolicy` autosave debouncing, zero-reflection embedded JSON reading, and lightweight event buffers |
| `GeWuYou.GFramework.Godot` | `net10.0` | `Game`, `Game.Abstractions`, `Core.Abstractions` | Godot 4.8 `.NET` host (`GodotGameHost`, `GodotRuntimeOptions`), main-thread `IGameDispatcher`, scene/UI routing, `GodotThreadedResourceLoader`, `GodotUiInputBridge`, `GodotSafeAreaContainer`, audio/settings/storage/logging |
| `GeWuYou.GFramework.Godot.Acceptance` | `net10.0` | `Godot`, `Game`, `Core` | Runtime acceptance isolation (`GodotAcceptance`), dev-script runner, UI readability probe, and in-game debug console overlay |
| `GeWuYou.GFramework.Godot.Testing` | `net10.0` | `Godot`, `Testing` | Headless Godot scene-tree driver and native input helpers for Godot unit/integration tests |
| `GeWuYou.GFramework.Godot.Yaml` | `net10.0` | `Godot`, `Game.Yaml` | Optional Godot `res://` / `user://` YAML config loader (`GodotYamlConfigLoader`) with editor hot reload, zero-copy exported `res://` direct reads via `GodotReadOnlyFileProvider`, and opt-in runtime cache sync |
| `GeWuYou.GFramework.Godot.Vfx` | `net10.0` | `Godot`, `Gameplay.Common` | Optional Godot 4.8 VFX, sprite-sheet manifests, act choreography, hitstop/camera trauma, floating text, `gl_compatibility` shaders, and zero-SDK layered portraits |
| `GeWuYou.GFramework.Ecs.Arch` | `net10.0` | `Core`, `Ecs.Arch.Abstractions` | Arch ECS runtime (`ArchEcsModule`, `ArchRuntime`, 5-phase update pipeline, `ArchCommandBuffer`, pause gating, multi-world registry, NativeAOT-compatible) |
| `GeWuYou.GFramework.Networking` | `net10.0` | `Networking.Abstractions` | Engine-independent host seat authority, zero-reflection JSON packet framing codecs, and in-memory loopback transport (NativeAOT-compatible) |
| `GeWuYou.GFramework.Godot.Networking` | `net10.0` | `Networking.Abstractions` | Standalone Godot 4.8 ENet peer transport adapter without mutating `SceneTree` multiplayer state |
| `GeWuYou.GFramework.Networking.Steam` | `net10.0` | `Networking.Abstractions` | Engine-independent Steamworks peer transport, lobbies (including private lobbies & chat), Steam Cloud (`SteamCloudStorage`), achievements/stats, SDR readiness, and local loopback test runtime |

### Contract Packages (`.Abstractions`) {#abstraction-packages}

Reference `.Abstractions` directly in pure domain libraries or Mod SDK contract projects so you never pull concrete runtime implementations into shared interfaces:

| Package ID | Target Framework | Purpose |
| --- | --- | --- |
| `GeWuYou.GFramework.Core.Abstractions` | `net10.0` | Core lifecycle, DI, event bus, state, coroutine, async `IStorage` / `StorageSnapshot`, resource, pause, pool, and localization contracts |
| `GeWuYou.GFramework.Cqrs.Abstractions` | `net10.0` | CQRS request, notification, stream, handler, pipeline behavior, and `ICqrsRuntime` contracts |
| `GeWuYou.GFramework.Game.Abstractions` | `net10.0` | Configuration, data/save, setting, scene, UI, input, and mod contracts |
| `GeWuYou.GFramework.Ecs.Arch.Abstractions` | `net10.0` | Arch ECS runtime, system lifecycle, and telemetry snapshot contracts |
| `GeWuYou.GFramework.Networking.Abstractions` | `net10.0` | Peer transport, packet codec, lobby, and host seat authority contracts |

### Compile-Time Packages (Source Generators & Analyzers) {#compile-time-packages}

::: warning Install only in consumer projects
Do not reference `*.SourceGenerators` or `GeWuYou.GFramework.Analyzers` from shared contract libraries expecting them to flow as runtime dependencies. All five packages target `netstandard2.0`, emit zero runtime DLLs (attributes are injected at compile time via `RegisterPostInitializationOutput`), and run exclusively inside the C# compiler (`PrivateAssets="all"`). (`GeWuYou.GFramework.Godot.All` explicitly forwards `Game.SourceGenerators`, `Godot.SourceGenerators`, and `Analyzers` for final Godot projects.)
:::

| Package ID | Target Framework | Purpose |
| --- | --- | --- |
| `GeWuYou.GFramework.Core.SourceGenerators` | `netstandard2.0` | Compile-time enum extensions and priority property generation |
| `GeWuYou.GFramework.Cqrs.SourceGenerators` | `netstandard2.0` | Compile-time CQRS handler registry generation (eliminates runtime assembly scanning for NativeAOT) |
| `GeWuYou.GFramework.Game.SourceGenerators` | `netstandard2.0` | JSON Schema to typed C# configuration loader generation & `[GenerateSettingsData]` |
| `GeWuYou.GFramework.Godot.SourceGenerators` | `netstandard2.0` | Godot project metadata, `InputActions` constants, typed node lookup, signal binding, scene wrappers, and exported collection registration |
| `GeWuYou.GFramework.Analyzers` | `netstandard2.0` | Zero-runtime-dependency Roslyn static analyzers, 8 built-in CodeFixes, passive NuGet AI capability map/skills, and `GodotStrict`/`CoreAot`/`GodotGameStrict` presets |

### Testing Package (`GeWuYou.GFramework.Testing`) {#testing-package}

**`GeWuYou.GFramework.Testing`** (`net10.0`) is a test-helper package that is completely test-framework agnostic (works with NUnit, xUnit, MSTest, TUnit) and NativeAOT-compatible:

- `TestArchitectureHarness`: starts an isolated, silent-logging `Architecture` in one line and tears it down deterministically.
- `ManualTimeSource`: implements BCL `TimeProvider`, `ITimeSource`, and `ITimeProvider` simultaneously—drive cooldowns and coroutines deterministically via `Advance(...)` / `StepFrames(...)` with zero `Task.Delay` flakiness.
- `InMemoryStorage`: implements the full async-only `IStorage` contract (including first-class `StorageSnapshot` reads/writes and exclusive creation) with built-in `FailNext(...)` / `FaultInjector` hooks to test disk-full and mid-write save failures.
- `EventRecorder<TEvent>` and `InMemorySettingsRepository`: zero-boilerplate event assertions and in-memory settings storage.

### Common CLI Install Combinations {#cli-examples}

```bash
# 1. Godot 4.8 .NET game (recommended all-in-one)
dotnet add package GeWuYou.GFramework.Godot.All

# 2. Godot 4.8 .NET game (minimal modular setup)
dotnet add package GeWuYou.GFramework.Godot
dotnet add package GeWuYou.GFramework.Godot.SourceGenerators
dotnet add package GeWuYou.GFramework.Analyzers

# 3. Minimal pure-C# core (add Microsoft.Extensions.Logging.Console for console apps; see below)
dotnet add package GeWuYou.GFramework.Core

# 4. Full engine-free runtime stack (Core + Cqrs + Game)
dotnet add package GeWuYou.GFramework

# 5. Multiplayer (ENet or Steam, independently or together)
dotnet add package GeWuYou.GFramework.Networking
dotnet add package GeWuYou.GFramework.Networking.Steam

# 6. Unit test project (zero Godot dependency)
dotnet add package GeWuYou.GFramework.Testing
```

## Roslyn Analyzer Presets & 8 Built-in CodeFixes {#analyzers}

After installing `GeWuYou.GFramework.Analyzers` (or `GeWuYou.GFramework.Godot.All`), you do not have to hand-author a huge `.editorconfig` from scratch. Set `<GFrameworkAnalyzerPreset>` in your `.csproj` to opt into bundled `.globalconfig` presets (`global_level = -10`, so your project `.editorconfig` always wins for local overrides):

```xml
<PropertyGroup>
  <!-- Valid values: GodotStrict, CoreAot, GodotGameStrict, or semicolon-separated combinations -->
  <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```

| Preset | Best For | Key Guardrails |
| --- | --- | --- |
| **`GodotStrict`** | Godot 4.8 presentation & host projects | Elevates composition-root leaks (`GF_Arch_002`), handle/lease leaks & main-thread `ConfigureAwait(false)` (`GF_Life_001..003`), and `SetAnchorsPreset` (`GF_Godot_001`) to errors; enables warnings for hardcoded input actions (`GF_Godot_002`), inline theme overrides (`GF_Godot_003`), `_Process`/`_PhysicsProcess` hot-path allocations & resource loads (`GF_Godot_004`), hardcoded localization keys (`GF_Godot_005`), and direct `System.IO.File` writes (`GF_Godot_006`) |
| **`CoreAot`** | Pure C# rule cores, simulations, NativeAOT apps | Enables compile-time reflection gate (`GF_Reflect_001` as error), determinism guard (`GF_Det_001` catching `Random`/`DateTime.Now`/`Guid.NewGuid`), and strict layer/lifecycle enforcement |
| **`GodotGameStrict`** | Full Godot 4.8 + NativeAOT production game repositories | Combines reflection (`GF_Reflect_001`), determinism (`GF_Det_001`), layer/composition-root (`GF_Arch_001..002`), lifecycle (`GF_Life_001..003`), config (`GF_Config_001`), and Godot (`GF_Godot_001..006`) rules at `error`, plus `GF_Size_003` at `warning` |

In Rider, Visual Studio, or VS Code C# Dev Kit, 8 high-frequency diagnostics ship with one-click CodeFixes: `GF_Godot_001` (rewrites to `SetAnchorsAndOffsetsPreset`), `GF_Godot_002` (replaces with generated `InputActions.<Constant>`), `GF_Godot_005` (replaces with generated `LocalizationKeys.<Constant>`), `GF_Life_001` (captures/extracts `using var` resource lease), `GF_Life_002` (captures handle or inserts explicit `_ =`), `GF_Life_003` (removes `.ConfigureAwait(false)`), `GF_Det_001` (rewrites to `TimeProvider`/`DeterministicRandom` or auditable pragma), and `GF_Common_001` (adds missing `partial`). See the full [Roslyn Analyzers Guide](../analyzers/index.md).

## Logging for Standalone Console Apps {#console-logging}

`GeWuYou.GFramework.Core` **does not transitively depend on `Microsoft.Extensions.Logging.Console`**, and `Architecture` does not register a console logging provider by default.

Why? Godot hosts use `GodotLoggerProvider`, and mobile or NativeAOT binaries do not want an extra background console-logging thread or package weight.

If you are building a **standalone .NET console app or CLI tool** and want logs printed to your terminal, add the console provider explicitly in two quick steps:

```bash
dotnet add package Microsoft.Extensions.Logging.Console
```

```csharp
using GFramework.Core.Architectures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

internal sealed class MyConsoleArchitecture : Architecture
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(builder => builder.AddSimpleConsole());
        // Register your game services...
    }
}
```

## Environment & SDK Requirements {#requirements}

| Component | Requirement | Notes |
| --- | --- | --- |
| All runtime, `.Abstractions`, & `Testing` packages | `net10.0` | Covers `Core`, `Cqrs`, `Game`, `Game.Modding`, `Game.Yaml`, `Game.Harmony`, `Gameplay.*`, `Ecs.Arch`, `Networking`, `Networking.Steam`, `Testing`, `GeWuYou.GFramework`, and all `*.Abstractions` |
| Godot integration packages | `net10.0` + **Godot .NET 4.8** | Applies to `GeWuYou.GFramework.Godot.All`, `Godot`, `Godot.Acceptance`, `Godot.Testing`, `Godot.Yaml`, `Godot.Vfx`, and `Godot.Networking` |
| Source generators & analyzers | `netstandard2.0` (compile-time only) | Zero runtime DLLs; run inside Roslyn during build |
| Building this repository / running `Samples/` | .NET SDK `10.0.403` (or newer patch in the `10.0.4xx` band) | Enforced by repository root `global.json` (`rollForward: "latestPatch"`) |
| Standalone Python dev tools (`tools/gframework-game-tools`) | Python 3.11+ (`gframework-game-tools 2.5.0` / `gft` CLI) | Optional; see [Developer Tools](../tools/index.md) |

## Upgrading from Godot 4.7 / 1.x {#migration-godot-4-8}

- **Previous usage**: `GeWuYou.GFramework.Godot` and `GeWuYou.GFramework.Godot.Networking` `1.5.x` and earlier targeted Godot .NET 4.7.x with multi-TFM builds.
- **When it applies**:
  - Projects staying on Godot .NET 4.7.x should remain pinned on `1.5.x` (for example, `1.5.2`); projects staying on earlier `.NET` TFMs should stay on the `v4.x` package line.
  - Upgrading to **`v5.0.0`** requires **`.NET 10` (`net10.0`)** across all runtime and `.Abstractions` packages, and **Godot .NET 4.8** for Godot integration packages.
- **Migration example**:

```xml
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
  </PropertyGroup>
  <ItemGroup>
    <!-- Recommended all-in-one bundle, or reference GeWuYou.GFramework.Godot individually -->
    <PackageReference Include="GeWuYou.GFramework.Godot.All" Version="5.6.0" />
  </ItemGroup>
</Project>
```

```ini
; project.godot
config/features=PackedStringArray("4.8", "C#")
```

After upgrading, follow [Integrate Godot](../tutorials/godot-integration.md) to verify scene composition and the smoke workflow. If you are moving from v4.x to v5.0.0, check the [v5.0.0 Migration Guide](../guides/migration-v5.md).

## Optional Package Global Usings {#generators}

If you want fewer repetitive `using` directives, opt into package-provided transitive global usings in your `.csproj` and exclude individual namespaces whenever a name collision occurs:

```xml
<PropertyGroup>
  <EnableGFrameworkGlobalUsings>true</EnableGFrameworkGlobalUsings>
</PropertyGroup>

<ItemGroup>
  <GFrameworkExcludedUsing Include="GFramework.Core.Extensions" />
</ItemGroup>
```

See the [Source Generators Guide](../source-generators/index.md) for the complete catalog of attributes and generated entry points.

## Common Pitfalls {#pitfalls}

- **Console app prints zero logs**: `GeWuYou.GFramework.Core` does not pull `Microsoft.Extensions.Logging.Console` transitively. Follow [Logging for Standalone Console Apps](#console-logging) to install it and call `builder.AddSimpleConsole()`.
- **Installing `Godot.All` into a shared rules library forces unit tests onto `Godot.NET.Sdk`**: Keep `Godot.All` strictly in the final Godot executable project. Keep your shared rules library on `Core` / `*.Abstractions` / `Gameplay.*`, and install `GeWuYou.GFramework.Testing` in your test project.
- **Wanting to relax a single rule inside `<GFrameworkAnalyzerPreset>`**: You never need to disable the whole preset. Presets run at `global_level = -10`, so adding `dotnet_diagnostic.GF_Godot_003.severity = none` to your repository `.editorconfig` cleanly overrides just that rule.

## Where to Go Next {#next}

<NextStepCards :columns="2" :items='[{"badge":"Hands-on","title":"5-Minute Quickstart","description":"Run Samples/MinimalGameLoop to see reactive state, combat event subscriptions, and StateMachine transitions.","href":"/getting-started/quick-start.html"},{"badge":"Godot Walkthrough","title":"Build a Godot Game","description":"Assemble a complete Godot 4 project skeleton on GeWuYou.GFramework.Godot.All with engine-free unit tests.","href":"/tutorials/godot-complete-project.html"},{"badge":"Guardrails","title":"Roslyn Analyzers Guide","description":"Explore every GF_* rule, built-in CodeFixes, and layered .editorconfig templates.","href":"/analyzers/index.html"},{"badge":"v5 Upgrade","title":"v5.0.0 Migration Guide","description":"Review breaking changes, 97 normalized GF_* IDs, and the quick upgrade checklist.","href":"/guides/migration-v5.html"}]' />
