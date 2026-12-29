---
title: "Game contracts"
description: "Reference map for GeWuYou.GFramework.Game.Abstractions namespaces covering storage, saves, config, content packs, modding, UI, scenes, input, and settings."
packages:
  - "GeWuYou.GFramework.Game.Abstractions"
  - "GeWuYou.GFramework.Core.Abstractions"
host: "any-dotnet-netstandard21"
key_apis:
  - "ISettingsDataRepository"
  - "IFileStorage"
  - "IConfigRegistry"
  - "IGameMod"
  - "ISceneRouter"
  - "IUiService"
  - "IGameDispatcher"
  - "ISettingsSystem"
difficulty: "intermediate"
---

# Game contracts {#overview}

`GeWuYou.GFramework.Game.Abstractions` (`netstandard2.1`) declares the game-domain and host-adapter contracts implemented by `GeWuYou.GFramework.Game` and bridged by engine packages such as `GeWuYou.GFramework.Godot`.

Reference it directly in shared gameplay libraries, engine-specific adapters, or public mod API assemblies (such as `Samples/DodgeTheCreeps.ModApi`) that must stay decoupled from `GodotSharp` and concrete storage/config implementations.

```bash
dotnet add package GeWuYou.GFramework.Game.Abstractions
```

**Package dependencies**: `GeWuYou.GFramework.Core.Abstractions`.

## Namespace & interface map {#namespace-map}

| Namespace (`GFramework.Game.Abstractions.*`) | Key public contracts | Purpose |
| --- | --- | --- |
| `.Config` | `IConfigLoader`, `IConfigRegistry`, `IConfigTable`, `IConfigTable<TKey, TValue>`, `ConfigLoadDiagnostic`, `ConfigLoadException` | Typed configuration loading, lookup tables, and structured load diagnostics |
| `.Content` | `ContentId`, `ContentReference`, `ContentPackManifest`, `ContentPackDependency`, `ContentPackProfile`, `ContentSnapshot`, `ContentLoadDiagnostic` | DLC and data-mod content pack identity, dependency resolution, and layered snapshots |
| `.Modding` | `IGameMod`, `IGameModContext`, `IGameModExtension`, `IGameModServiceScope` | Code-mod entrypoints and sandboxed service/extension registration |
| `.Data` & `.Data.Events` | `IData`, `ISettingsDataRepository`, `IDataLocation`, `IDataLocationProvider`, `DataRepositoryOptions`, `DocumentLoadResult<T>`, `DocumentSaveResult`, `IGuardedDocumentSlot<T>`, `DataLoadedEvent<T>`, `DataSavedEvent<T>` | Versioned save documents, guarded slots, structured load/save outcomes, and persistence events |
| `.Storage` | `IFileStorage`, `IScopedStorage` | File and prefix-scoped storage abstractions (async-only `IStorage` and `StorageSnapshot` live in `GFramework.Core.Abstractions.Storage`) |
| `.Scene` & `.Routing` | `ISceneRouter`, `IScene`, `ISceneRoot`, `ISceneBehavior`, `ISceneFactory`, `ISceneRouteGuard`, `ISceneTransitionCoordinator`, `ISceneLoadingProgress`, `IRoute`, `IRouteGuard<TRoute>` | Declarative scene navigation, transition guards, and progress reporting |
| `.UI` | `IUiService`, `IUiHost`, `IUiView`, `IUiGuard`, `IUiActionTarget`, `UiDialogRoute<TResult>`, `UiDialogRoute<TArgs, TResult>`, `DialogResult<TResult>`, `UiInstanceHandle`, `UiInputAction` | Layered UI navigation, typed modal dialogs, and UI action dispatch |
| `.Input` | `IInputBindingStore`, `IInputDeviceTracker`, `IUiInputActionMap`, `IUiInputDispatcher`, `InputActionBinding`, `InputBindingSnapshot`, `InputDeviceContext`, `InputRebindResult` | Rebindable input maps, device switching (keyboard/mouse/gamepad), and UI input actions |
| `.Setting` & `.Setting.Data` | `ISettingsSystem`, `ISettingsModel`, `ISettingsSection`, `ISettingsData`, `IApplyAbleSettings`, `AudioSettings`, `GraphicsSettings`, `InputBindingsSettings`, `LocalizationSettings`, `AccessibilitySettings` | Versioned player settings sections and host-applied settings pipelines |
| `.Runtime` | `IGameDispatcher` | Main-thread marshaling boundary between async/background tasks and the game loop host |
| `.Asset` | `IAssetRegistry<T>` | Keyed runtime asset catalog contract |

## Typical separation pattern {#separation-pattern}

- **Gameplay / Domain project** references `Game.Abstractions`: calls `ISceneRouter`, `IUiService`, `IGuardedDocumentSlot<T>`, `IConfigRegistry`, and `IGameDispatcher` through constructor-injected interfaces.
- **Mod API project** references `Game.Abstractions`: exposes your game's mod hooks alongside `IGameMod` and `IGameModContext` without leaking engine types to third-party modders.
- **Godot Host project** references `GeWuYou.GFramework.Game` + `GeWuYou.GFramework.Godot`: registers concrete `GodotFileStorage`, `GodotSceneRoot`, `GodotUiHost`, and `GodotGameDispatcher` in the composition root.

## Related pages {#related}

- [Game overview](../game/index.md)
- [Code mods and Harmony](../game/code-mods.md)
- [Abstractions overview](./index.md)
