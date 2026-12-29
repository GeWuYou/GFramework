---
title: "Game"
description: "Integrate static game configuration, content packs, code mods, versioned saves, settings, scenes, UI, input, and standalone gameplay rule packages."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Game.Modding", "GeWuYou.GFramework.Game.SourceGenerators", "GeWuYou.GFramework.Game.Harmony", "GeWuYou.GFramework.Gameplay.Stats", "GeWuYou.GFramework.Gameplay.Timing", "GeWuYou.GFramework.Gameplay.Grid", "GeWuYou.GFramework.Gameplay.Common"]
host: ".NET 10"
key_apis: ["ConfigRegistry", "VersionedDocumentStore<T>", "GuardedSaveWorkflow", "SaveCatalogStore<TEntry, TPayload>", "SettingsModel<TRepository>", "SceneRouter", "UiService", "InputBindingStore", "GameModHost"]
difficulty: "beginner"
---

# Game {#overview}

The Game layer provides engine-independent runtime systems for data-driven games: typed YAML configuration, DLC and mod loading, versioned persistence, player settings, scene routing, layered UI navigation, rebindable input, and standalone gameplay rule utilities.

Install `GeWuYou.GFramework.Game` (targeting `net10.0`) and wire host-specific adapters—such as filesystem paths, scene roots, UI mounting, or main-thread dispatchers—in your composition root. For Godot 4.8 .NET projects, pair it with [Godot integration](../godot/index.md).

## Package architecture

GFramework separates the Game layer into a core runtime package, optional extensions, and zero-dependency gameplay rule libraries so headless simulations and shared contract assemblies take only what they need.

```mermaid
flowchart TD
    CoreAbs["GeWuYou.GFramework.Core.Abstractions (net10.0)"]
    GameAbs["GeWuYou.GFramework.Game.Abstractions (net10.0)"]
    Core["GeWuYou.GFramework.Core (net10.0)"]
    Game["GeWuYou.GFramework.Game (net10.0)"]
    Modding["GeWuYou.GFramework.Game.Modding (net10.0)"]
    Gen["GeWuYou.GFramework.Game.SourceGenerators (Analyzer)"]
    Harmony["GeWuYou.GFramework.Game.Harmony (net10.0)"]
    Godot["GeWuYou.GFramework.Godot (net10.0)"]
    GP["GeWuYou.GFramework.Gameplay.* (Stats / Timing / Grid / Common)"]

    CoreAbs --> GameAbs
    CoreAbs --> Core
    GameAbs --> Game
    Core --> Game
    Game --> Modding
    Modding --> Harmony
    Game --> Godot
    Gen -. "Build-time codegen" .-> Game
```

| Package | Target | Dependencies | Purpose |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Game.Abstractions` | `net10.0` | `Core.Abstractions` | Shared interfaces, DTOs, route types, and event contracts for domain libraries and mod APIs |
| `GeWuYou.GFramework.Game` | `net10.0` | `Core`, `Game.Abstractions` (`System.Text.Json`, zero third-party JSON/YAML deps) | Content packs, async storage, saves, settings, scenes, UI, and input |
| `GeWuYou.GFramework.Game.Modding` | `net10.0` | `Game`, `Game.Abstractions` | Isolated desktop code-mod host (`GameModHost`, `CodeModAdmission`, `GameModLoadContext`) |
| `GeWuYou.GFramework.Game.Yaml` | `net10.0` | `Game`, `YamlDotNet` | Optional schema-validated YAML config loader and content-pack catalog loader |
| `GeWuYou.GFramework.Game.SourceGenerators` | Roslyn analyzer (`netstandard2.0`) | Build-time only | Generates strongly typed config records, tables, loader registration, and `[GenerateSettingsData]` |
| `GeWuYou.GFramework.Game.Harmony` | `net10.0` | `Game.Modding`, `Lib.Harmony` | Opt-in Harmony patch extension (`HarmonyModExtension`) for desktop code mods |
| `GeWuYou.GFramework.Gameplay.Stats` | `net10.0` | None | Zero-allocation ordered stat modifier evaluation and `StatContainer` |
| `GeWuYou.GFramework.Gameplay.Timing` | `net10.0` | None | Deterministic `FixedTimestepClock`, `InputBuffer<T>`, and `CoyoteTime` |
| `GeWuYou.GFramework.Gameplay.Grid` | `net10.0` | None | Integer `GridPoint` coordinates, distance metrics, and orthogonal neighbors |
| `GeWuYou.GFramework.Gameplay.Common` | `net10.0` | None | `GameplayTag`, `EmbeddedRules`, `EventBuffer`, `DeterministicSeed`, `DeterministicRandom`, and `ShuffleBag<T>` |

::: tip Incremental adoption
You do not need to adopt every subsystem at once. All Game runtime services (`ConfigRegistry`, `VersionedDocumentStore<T>`, `GuardedSaveWorkflow`, `SaveCatalogStore<TEntry, TPayload>`, `SettingsSystem`, `SceneRouter`, `UiService`, `InputBindingStore`) accept explicit constructor dependencies and work with or without an `Architecture` container.
:::

## Subsystem guide

| Task | Guide | Primary APIs |
| --- | --- | --- |
| Define and load typed YAML tables | [Typed configuration](./config-system.md) · [VS Code configuration tool](./config-tool.md) | `YamlConfigLoader`, `ConfigRegistry`, `GameConfigBootstrap` |
| Extend content with DLC and data mods | [DLC and data mods](./content-packs.md) | `ContentPackDiscovery`, `ContentPackResolver`, `ContentCatalogLoader` |
| Load trusted desktop DLL code mods | [Code mods and Harmony](./code-mods.md) | `IGameMod`, `GameModHost`, `HarmonyModExtension` |
| Persist versioned documents and save slots | [Data and versioned saves](./data.md) | `VersionedDocumentStore<T>`, `GuardedDocumentSlot<T>`, `GuardedSaveWorkflow`, `SaveCatalogStore<TEntry, TPayload>` |
| Manage local files and byte-exact backups | [File storage](./storage.md) · [JSON serialization](./serialization.md) | `FileStorage`, `ScopedStorage`, `InMemoryStorage`, `StorageSnapshot`, `JsonSerializer` |
| Load, apply, and coalesce player preferences | [Player settings](./setting.md) | `SettingsModel<TRepository>`, `SettingsSystem`, `UnifiedSettingsDataRepository` |
| Route scenes and coordinate transitions | [Scene routing](./scene.md) | `SceneRouter`, `SceneTransitionCoordinator`, `ISceneTransitionCurtain` |
| Manage pages, modal windows, and typed dialogs | [UI routes and dialogs](./ui.md) | `UiService`, `UiRegistry`, `UiRoute<TArgs>`, `UiDialogRoute<TArgs, TResult>` |
| Rebind actions and dispatch semantic UI input | [Input bindings and UI actions](./input.md) | `InputBindingStore`, `IInputBindingStore`, `IUiInputDispatcher` |
| Use zero-engine rule libraries | [Standalone gameplay packages](./gameplay-packages.md) · [Gameplay stat evaluation](./gameplay-stats.md) | `StatEvaluator`, `FixedTimestepClock`, `GridPoint`, `DeterministicRandom` |

## Composition root wiring

`GFramework.Game.Runtime.GameServiceCollectionExtensions` provides standard `Microsoft.Extensions.DependencyInjection` helpers so you can compose pause stacks, UI, scenes, and transition curtains cleanly:

```csharp
using GFramework.Game.Data;
using GFramework.Game.Runtime;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;
using Microsoft.Extensions.DependencyInjection;

var storage = new FileStorage("GameData", new JsonSerializer(AppJsonContext.Default), ".json");
var dispatcher = new InlineGameDispatcher(); // Use GodotGameDispatcher in Godot hosts

var services = new ServiceCollection();
services
    .AddDocumentStorage(storage)
    .AddGamePause()
    .AddGameScenes(sceneFactory, sceneRoot, dispatcher)
    .AddGameUi((routes, provider) => RegisterRoutes(routes, provider), uiHost, dispatcher)
    .AddSceneTransitionCoordinator(curtain, defaultSkipAnimation: false, dispatcher: dispatcher);
```

::: warning Resource ownership
Host-supplied adapters (`IStorage`, `ISceneFactory`, `ISceneRoot`, `IUiHost`, `IGameDispatcher`, `ISceneTransitionCurtain`) remain owned by the caller. Stop `IUiService`, `ISceneRouter`, and `ISceneTransitionCoordinator` before disposing native roots, dispatchers, or storage instances.
:::

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Typed game configuration", "description": "Generate strongly typed YAML tables from JSON Schema with hot reload.", "href": "/game/config-system", "badge": "Data"},
  {"title": "Data and versioned saves", "description": "Use SHA-256 guarded documents or full slot-based saves with migrations.", "href": "/game/data", "badge": "Persistence"},
  {"title": "Standalone gameplay packages", "description": "Adopt zero-engine Stats, Timing, Grid, and Common libraries in pure C#.", "href": "/game/gameplay-packages", "badge": "Zero-Engine"},
  {"title": "Godot integration", "description": "Connect Game services to Godot 4.8 scenes, Control UI, storage, and InputMap.", "href": "/godot/index", "badge": "Engine"}
]' />
