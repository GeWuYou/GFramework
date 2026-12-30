---
name: gframework-gameplay-determinism
description: Use when writing engine-free gameplay rules, tags, stats, input buffers, spatial/pathfinding grids, deterministic clocks/RNG, NativeAOT JSON boundaries, or pure C# NUnit tests with GFramework.
---

# GFramework Engine-Free Gameplay & Determinism

## Mandatory Discovery First

Check existing pure-C# gameplay primitives before implementing custom rules or data structures:

```bash
gft api search "gameplay"
gft api show StatContainer --signatures
gft api show TestArchitectureHarness --signatures
```

## Core Architecture & Determinism Rules

1. **Keep Rules Engine-Free (`net10.0`)**
   - Place domain rules, simulation loops, combat math, and persistence schemas in plain C# class libraries referencing `GeWuYou.GFramework.Core`, `Game`, and `Gameplay.*` — never `GodotSharp`.
   - Keep DI container access strictly inside composition roots (`Architecture`, `IArchitectureModule`, `IAsyncArchitectureHost`, or `IServiceCollection` extensions). Use constructor injection everywhere else; never inject `IServiceProvider` into domain services.
   - Register ordinary stateless/stateful services with standard `Microsoft.Extensions.DependencyInjection` (`AddSingleton`/`AddScoped`); reserve `AddComponent<T>()` for ordered `Initialize`/`Destroy` lifecycle participants.

2. **Reuse Built-in `Gameplay.*` & Core Packages**
   - **Tags, input math, display & locale rules** (`GeWuYou.GFramework.Gameplay.Common`): `GameplayTag`, `GameplayTagSet`, `GameplayTagQuery`, `DirtyFlushDebouncePolicy`, `GamepadStickMath`, `DisplayErgonomicsRules`, `LocaleDetectionRules`, `LocalizedDataText`.
   - **Shared ref-counted pause scopes & zero-alloc diagnostics** (`GeWuYou.GFramework.Core`): `PauseStackManager` + `SharedPauseScope` (`PushShared`/`PopShared`/`AcquireSharedScope`/`HasReason`), `RuntimePerformanceMonitor`, `ExclusiveScopeTracker` (`ExclusiveScopeToken`), and `EmaHitchDetector` (`EmaHitchDetectorOptions`).
   - **Stats & modifiers** (`GeWuYou.GFramework.Gameplay.Stats`): `StatContainer`, `StatContainerSnapshot`, `StatEvaluator`, and zero-allocation inline trace builders (`StatTraceBuilder`, `StatTraceBuffer16`, `StatTraceBuffer32`).
   - **Action timing & timed effects** (`GeWuYou.GFramework.Gameplay.Timing`): `InputBuffer`, `InputBuffer<TAction>`, `CoyoteTime`, `TimedEffectTracker<TKey>`, and metadata-bearing `TimedEffectTracker<TKey, TMetadata>` (`TimedEffectSnapshot<TKey, TMetadata>`).
   - **2D grids & pathfinding** (`GeWuYou.GFramework.Gameplay.Grid`): `UniformSpatialHashGrid<TItem>`, `FlatAStarWorkspace`, `FlowFieldWorkspace`, `HierarchicalGridPathfinder`, `GridLineOfSight`, `GridVisibilityMask`.

3. **Strict Determinism (`GF_Det_001`)**
   - Never call `DateTime.Now`, `DateTime.UtcNow`, `DateTimeOffset.Now`, `Environment.TickCount*`, `Random.Shared`, or `Guid.NewGuid()` inside gameplay/simulation code (`GF_Det_001`, with built-in Roslyn CodeFix).
   - Inject explicit time sources (`ITimeSource` / `ManualTimeSource`) and seeded deterministic RNG interfaces so replays, saves, and unit tests are 100% reproducible.

4. **NativeAOT & Zero-Reflection Discipline**
   - Pass source-generated `JsonTypeInfo<T>` / `JsonSerializerContext` across all JSON persistence and network codec boundaries.
   - Avoid runtime reflection (`Activator.CreateInstance`, `Assembly.GetTypes`, unannotated `JsonSerializer.Serialize<T>`). Enable `CoreAot` or `GodotGameStrict` analyzer presets to enforce this at compile time.

5. **Unit Testing Without Godot (`GeWuYou.GFramework.Testing`)**
   - Host architectures via `TestArchitectureHarness`, advance clocks via `ManualTimeSource`, and assert persistence via `InMemoryStorage` — zero engine launch, zero `Task.Delay` flakiness.
   - Use opt-in packages (`GeWuYou.GFramework.Ecs.Arch`, `GeWuYou.GFramework.Networking`, `GeWuYou.GFramework.Cqrs`) only when their paradigm clearly pays off; keep small models plain C#.
