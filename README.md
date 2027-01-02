<div align="center">

<!--
  Absolute URLs are intentional: this file is packed as the NuGet package readme,
  and nuget.org does not resolve repository-relative paths.
-->
<a href="https://gewuyou.github.io/GFramework/">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/GeWuYou/GFramework/main/docs/public/logo-dark.png">
    <img src="https://raw.githubusercontent.com/GeWuYou/GFramework/main/docs/public/logo.png" alt="GFramework" width="420">
  </picture>
</a>

**Modular C# architecture for Godot 4.8 .NET and engine-independent games (`v5.6.0`).**

Let Godot handle scenes, physics, and rendering while GFramework structures lifecycle, state machines, gameplay rules, typed YAML config, versioned saves, UI routing, Arch ECS, and ENet / Steam networking — all backed by a `.NET 10` NativeAOT-ready core, zero-reflection CQRS & storage, dedicated test doubles, 8 Roslyn CodeFixes, and offline NuGet-bundled AI skills.

[![NuGet](https://img.shields.io/nuget/v/GeWuYou.GFramework?style=flat-square&label=NuGet&logo=nuget)](https://www.nuget.org/packages/GeWuYou.GFramework)
[![Downloads](https://img.shields.io/nuget/dt/GeWuYou.GFramework.Core?style=flat-square&label=downloads)](https://www.nuget.org/packages/GeWuYou.GFramework.Core)
[![CI](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/ci.yml?branch=main&style=flat-square&label=CI)](https://github.com/GeWuYou/GFramework/actions/workflows/ci.yml)
[![CodeQL](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/codeql.yml?branch=main&style=flat-square&label=CodeQL)](https://github.com/GeWuYou/GFramework/actions/workflows/codeql.yml)
[![Docs](https://img.shields.io/github/actions/workflow/status/GeWuYou/GFramework/publish-docs.yml?branch=main&style=flat-square&label=docs)](https://gewuyou.github.io/GFramework/)
[![License](https://img.shields.io/badge/license-Apache%202.0-blue?style=flat-square)](https://github.com/GeWuYou/GFramework/blob/main/LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10%20%7C%20NativeAOT-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![Godot](https://img.shields.io/badge/Godot-4.8%20.NET-478CBF?style=flat-square&logo=godotengine&logoColor=white)](https://godotengine.org/)

**English** · [简体中文](https://github.com/GeWuYou/GFramework/blob/main/README.zh-CN.md)

[Getting Started](https://gewuyou.github.io/GFramework/getting-started/) ·
[Tutorials](https://gewuyou.github.io/GFramework/tutorials/) ·
[Manual](https://gewuyou.github.io/GFramework/guides/) ·
[Reference](https://gewuyou.github.io/GFramework/api-reference/) ·
[v5.0.0 Migration](https://gewuyou.github.io/GFramework/guides/migration-v5.html)

</div>

---

## What's New in v5.6.0

- **Compile-Time Analyzers, One-Way Metadata Generators & Core Primitives**: Expands `GFramework.Analyzers` to 111 active `GF_*` diagnostics (`GF_Life_004`–`005`, `GF_Godot_007`–`009` wired into `GodotStrict`/`GodotGameStrict`), adds one-way `AudioManifestGenerator`, `GodotShaderMetadataGenerator`, and `PoLocalizationGenerator` arity metadata, and upgrades `Gameplay.Grid` (`BoundedSpatialGrid`, 8-way `FlowFieldWorkspace`, `GridFootprint`, `UniformSpatialHashGrid`), `Gameplay.Common` (`WeightedDraftSampler`), `Gameplay.Timing` (`TimedEffectStepper`), `Game` (`AotJsonDocumentCodec`, `CoalescedCheckpointSlot`, `SaveMigrationGraph`), and `Testing` (`ReflectionGateContractAssert`, `SimulationMatrixReportFormatter`).
- **Godot UI Containers, Cross-Device Input & Host/Acceptance Shell**: Adds `UiListDiffPlanner<TKey>`, `UiPooledList<TKey, TItem, TRow>`, `CollectionFilterPaginator<T>`, `DockedCardLayoutSolver`, `GodotDockedInspectorCard`, priority/exclusive `UiModalStackCoordinator`, `InputPromptTokenExpander` / `GodotInputPromptFormatter`, re-entry-safe `GodotLocalizedControlBinder`, `GodotGameHost` non-fatal UI observation & reverse owned-resource teardown, `GodotFadeTransitionCurtain`, async `GodotSceneRegistry.RegisterGodotSceneAsync`, one-stop `GodotDiagnosticsRuntime` + theme-aware `GodotFailureOverlay`, and structured presets across `GodotAcceptance` and the 4 UI audit probes.
- **Audio, 2D Camera, VFX, Networking Reliability, Steam UGC & `gft 2.5.0`**: Adds BGM midpoint/phase-aligned crossfade (`BgmSeekMode`), zoom-aware zero-alloc `AudioSpatialCalculator`, `IsDummyAudioDriver` / `TryPlayPreview`, `GodotTopDownCamera2D` target-follow / HUD margin compensation / headless probe, `CombatFeelCoordinator` immediate kick & density curve, `GodotPingPongBlurBuffer`, `GodotVisualAssetRegistry<TAsset>`, 3 `gl_compatibility` engine shaders, `IPeerTransportDiagnostics`, `PeerHeartbeatMonitor`, `AutoReconnectPolicy`, `PeerBackpressureController`, `ISteamUgcClient` (`SteamworksUgcClient` + `LoopbackDirectoryUgcClient`), and `gframework-game-tools 2.5.0` (`AUD010`/`AUD011`, `net-smoke --steam-mock`, `run --coop`, `windows_pe_icon`).

Upgrading from `v4.x`? Walk through the [v5.0.0 Migration Guide](https://gewuyou.github.io/GFramework/guides/migration-v5.html).

## Why GFramework

- **Adopt only the layers you need.** Every capability ships as a focused NuGet package with `.Abstractions` contracts where boundaries matter, so small prototypes stay light and larger projects scale cleanly.
- **Engine-free gameplay rules.** `Gameplay.Common` (`GameplayTag`), `Gameplay.Stats` (`StatContainer`), `Gameplay.Timing` (`InputBuffer`, `CoyoteTime`), `Gameplay.Grid`, `Core`, and the networking core run in plain C# unit tests and dedicated servers.
- **Data-driven content & safe saves.** Typed YAML/Schema configuration, content packs, code mods, async-only snapshot storage (`IStorage`, `new ScopedStorage(...)`), and versioned UTF-8 document migrations are built into `GeWuYou.GFramework.Game`.
- **First-class Godot 4.8 integration.** Native scene & UI routing, threaded resource loading, controller glyph detection, safe-area containers, VFX choreography, and ENet / Steam adapters sit cleanly above the same engine-free core.
- **Compile-time safety without ceremony.** Roslyn source generators eliminate boilerplate, while configurable analyzers and CodeFixes guard architectural boundaries and lifecycle safety.

## Packages

| Layer | Packages |
| --- | --- |
| **Core & Testing (NativeAOT)** | `GeWuYou.GFramework.Core` (composition root, events, HFSM state machines, coroutines, localization, object pools, resource leases) · `GeWuYou.GFramework.Cqrs` (requests, notifications, streams, observability) · `GeWuYou.GFramework.Testing` (test harness & deterministic doubles) · `.Abstractions` contract packages |
| **Game systems & standalone rules** | `GeWuYou.GFramework.Game` (versioned saves, `SaveCatalogStore`, `GuardedSaveWorkflow`, `SettingsModel<UnifiedSettingsDataRepository>`, content packs, scoped storage, scene & UI routing) · `Game.Modding` · `Game.Yaml` · `Gameplay.Common` · `Gameplay.Stats` · `Gameplay.Timing` · `Gameplay.Grid` |
| **Godot 4.8, ECS & networking** | **`GeWuYou.GFramework.Godot.All`** (all-in-one Godot 4.8 / `net10.0` meta-package) · `Godot` · `Godot.Acceptance` · `Godot.Vfx` · `Godot.Yaml` · `Godot.Networking` · `Godot.Testing` · `Networking` · `Networking.Steam` · `Ecs.Arch` |
| **Compile-time & developer tools** | Per-module `.SourceGenerators` (zero runtime DLLs via `RegisterPostInitializationOutput`) · `GeWuYou.GFramework.Analyzers` (with 8 CodeFixes, 111 `GF_*` rules, `GodotGameStrict` / `GodotStrict` / `CoreAot` presets & NuGet AI skills) · `gframework-game-tools 2.5.0` (`gft` CLI) |

All runtime and `.Abstractions` packages target `net10.0` (Godot packages target Godot 4.8 `.NET` / `net10.0`); Roslyn source generators and analyzers target `netstandard2.0`. See [Installation & Packages](https://gewuyou.github.io/GFramework/getting-started/installation.html) for the full selection matrix.

### Architecture Paradigm & Optional Maintenance-Frozen Layer

- **Headless Core First-Class Paradigm**: Put domain rules, simulation state, persistence, and gameplay math in pure `.NET 10` (`Core`, `Gameplay.*`, `Game`, `Networking`) with zero engine dependencies so deterministic NUnit tests run directly without launching Godot; keep Godot (`Godot` / `Godot.Acceptance`) as a thin host presentation shell.
- **12 Optional Maintenance-Frozen Packages**: `GeWuYou.GFramework` (umbrella shell), `Core.SourceGenerators`, `Cqrs` / `Cqrs.Abstractions` / `Cqrs.SourceGenerators`, `Ecs.Arch` / `Ecs.Arch.Abstractions`, `Game.Yaml`, `Godot.Yaml`, `Game.Modding`, `Game.Harmony`, and `Godot.Testing`.
- **5 Optional Maintenance-Frozen Node Generators**: `[GetNode]`, `[BindNodeSignal]`, `[AutoScene]`, `[AutoLoad]`, and `[AutoRegisterExportedCollections]`.
- All 12 packages and 5 node generators remain published, tested, and fully retained throughout `v5.x` with no breaking removals; active feature work focuses on the headless Core / Gameplay / Data stack, thin Godot host/UI/Acceptance tooling, analyzers, and one-way asset metadata generators.

## Quick start

For a Godot 4.8 C# project, start with one package:

```bash
dotnet add package GeWuYou.GFramework.Godot.All
```

For a pure C# game core, simulation, or console prototype (install `Microsoft.Extensions.Logging.Console` explicitly for console hosts and `GeWuYou.GFramework.Gameplay.Timing` for `InputBuffer`):

```bash
dotnet add package GeWuYou.GFramework.Core
dotnet add package GeWuYou.GFramework.Gameplay.Timing
dotnet add package Microsoft.Extensions.Logging.Console
```

Compose your game's state, input buffer, services, and state machine inside an `Architecture` composition root, then let `InitializeAsync()` / `DestroyAsync()` manage deterministic startup and reverse teardown:

```csharp
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.State;
using GFramework.Core.Architectures;
using GFramework.Core.Events;
using GFramework.Core.State;
using GFramework.Gameplay.Timing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

internal sealed class GameArchitecture : Architecture
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(builder => builder.AddSimpleConsole());
        services.TryAddSingleton<IEventBus, EventBus>();

        services.AddSingleton<PlayerState>();
        services.AddSingleton(_ => new InputBuffer(defaultDurationSeconds: 0.20));
        services.AddSingleton<CombatService>();

        services.AddSingleton<ExploringState>();
        services.AddSingleton<CombatState>();
        services.AddSingleton<VictoryState>();
        services.AddSingleton<GameOverState>();

        services.AddComponent<IStateMachine>(sp =>
        {
            var machine = new StateMachine();
            machine.Register(sp.GetRequiredService<ExploringState>())
                .Register(sp.GetRequiredService<CombatState>())
                .Register(sp.GetRequiredService<VictoryState>())
                .Register(sp.GetRequiredService<GameOverState>());
            return machine;
        });
    }
}
```

Run the complete runnable wave-defense loop right away:

```bash
dotnet run --project Samples/MinimalGameLoop -c Release
```

Read [Introduction](https://gewuyou.github.io/GFramework/getting-started/), walk through the [5-Minute Quickstart](https://gewuyou.github.io/GFramework/getting-started/quick-start.html), or jump straight into [Build a Complete Godot Game](https://gewuyou.github.io/GFramework/tutorials/godot-complete-project.html).

## Samples

Runnable projects live in [`Samples/`](https://github.com/GeWuYou/GFramework/tree/main/Samples):

| Sample | What it shows |
| --- | --- |
| [MinimalGameLoop](https://github.com/GeWuYou/GFramework/tree/main/Samples/MinimalGameLoop) | Wave-defense game loop with `Architecture`, reactive `BindableProperty<int>`, `IEventBus`, `InputBuffer`, and `StateMachine` |
| [GodotIntegration](https://github.com/GeWuYou/GFramework/tree/main/Samples/GodotIntegration) | Movement, collection, pause, settings, UI routing, and saves in Godot 4.8 |
| [DodgeTheCreeps](https://github.com/GeWuYou/GFramework/tree/main/Samples/DodgeTheCreeps) · [Advanced](https://github.com/GeWuYou/GFramework/tree/main/Samples/DodgeTheCreeps.Advanced) | A complete Godot game, then the same game with domain rules and use cases in plain C# projects plus mods |
| [TurnBasedStats](https://github.com/GeWuYou/GFramework/tree/main/Samples/TurnBasedStats) | Standalone `Gameplay.Stats` evaluation without any engine dependency |
| [CqrsPipelineDemo](https://github.com/GeWuYou/GFramework/tree/main/Samples/CqrsPipelineDemo) | Generated CQRS registry, open-generic behaviors, and scoped dependencies |
| [ArchRuntimeDemo](https://github.com/GeWuYou/GFramework/tree/main/Samples/ArchRuntimeDemo) | Multi-phase native Arch ECS system updating entities |
| [MinimalApp](https://github.com/GeWuYou/GFramework/tree/main/Samples/MinimalApp) | Pure non-game DI host reference for `Architecture` lifecycle |

## Documentation

The documentation site is organized into four pillars inspired by the Godot official docs:

- **[Getting Started](https://gewuyou.github.io/GFramework/getting-started/)**: introduction, architecture & concepts, installation (`Godot.All`), 5-minute quickstart, and [v5.0.0 migration](https://gewuyou.github.io/GFramework/guides/migration-v5.html)
- **[Tutorials](https://gewuyou.github.io/GFramework/tutorials/)**: step-by-step Godot projects, gameplay & system tutorials, and the 7-step pure C# series
- **[Manual](https://gewuyou.github.io/GFramework/guides/)**: in-depth manuals for [Core](https://gewuyou.github.io/GFramework/core/) · [Game & Gameplay](https://gewuyou.github.io/GFramework/game/) · [Godot 4.8](https://gewuyou.github.io/GFramework/godot/) · [Arch ECS](https://gewuyou.github.io/GFramework/ecs/) · [Networking (ENet / Steam)](https://gewuyou.github.io/GFramework/networking/) · [Project Practices](https://gewuyou.github.io/GFramework/best-practices/)
- **[Reference](https://gewuyou.github.io/GFramework/api-reference/)**: [API map](https://gewuyou.github.io/GFramework/api-reference/) · [Abstractions](https://gewuyou.github.io/GFramework/abstractions/) · [Source Generators](https://gewuyou.github.io/GFramework/source-generators/) · [Analyzers & CodeFixes](https://gewuyou.github.io/GFramework/analyzers/) · [Developer Tools](https://gewuyou.github.io/GFramework/tools/) · [FAQ](https://gewuyou.github.io/GFramework/faq.html) · [Troubleshooting](https://gewuyou.github.io/GFramework/troubleshooting.html)

## For AI coding assistants

The documentation site also publishes machine-friendly indexes and clean Markdown mirrors for coding assistants:

- Offline NuGet AI SSOT (`ai/capability-map.json` + `skills/gframework-*`) queried via `gft api search/show` and synced via `gft ai sync --check`.
- [`llms.txt`](https://gewuyou.github.io/GFramework/llms.txt) · [`llms-full.txt`](https://gewuyou.github.io/GFramework/llms-full.txt) · [`llms-manifest.json`](https://gewuyou.github.io/GFramework/llms-manifest.json)
- See the [AI & LLM Docs Guide](https://gewuyou.github.io/GFramework/ai-docs.html) for offline NuGet discovery, modular low-token bundles, page-level `.md` mirrors, and Context7 setup.

## Contributing

Issues and pull requests are welcome. Start with the [contributing guide](https://gewuyou.github.io/GFramework/contributing.html).

## License

Released under the [Apache License 2.0](https://github.com/GeWuYou/GFramework/blob/main/LICENSE).
