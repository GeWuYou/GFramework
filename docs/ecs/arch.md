---
title: "Running Arch ECS Systems"
description: "Compose pure Arch ECS worlds with v4.0 five-phase EcsUpdatePhase scheduling, zero-reflection ArchCommandBuffer deferred mutations, pause gating, IArchWorldRegistry multi-world management, and cancellable ContextRuntimeLifetime."
doc_type: "manual"
packages: ["GeWuYou.GFramework.Ecs.Arch", "GeWuYou.GFramework.Ecs.Arch.Abstractions"]
host: "any-dotnet"
key_apis: ["ArchRuntime", "IArchRuntime", "ArchOptions", "EcsUpdatePhase", "IEcsPhaseSystem", "PhasedArchSystemAdapter<T>", "ArchCommandBuffer", "DeferredEntity", "IArchWorldRegistry", "ArchWorldRegistry", "ContextRuntimeLifetime", "ArchStatisticsSnapshot", "ArchExtensions", "ArchEcsModule", "IPrioritized", "IDestroyable"]
difficulty: "intermediate"
---

# Running Arch ECS Systems {#overview}

When your game has a few dozen characters on screen, giving each one a standard C# object or a Godot scene-tree node works great. Once your design scales up to 5,000 bullets, 2,000 flocking enemies, and dense collision sweeps every frame, traditional object graphs quickly hit CPU cache misses and scene-tree overhead. Even after adopting Arch ECS directly, four real-world integration headaches show up right away: mutating entities during query iteration corrupts chunks, input/simulation/presentation systems need deterministic phase ordering, opening a pause menu should freeze simulation while keeping camera and presentation systems alive, and async startup hosts must marshal ECS lifecycle calls back to the owning thread.

`GeWuYou.GFramework.Ecs.Arch` is a thin, high-performance host layer over native **Arch ECS**. Instead of hiding Arch behind a competing wrapper, it drives native `Arch.Core.World` and `Arch.System.ISystem<float>` directly while adding v4.0 **five-phase scheduling (`EcsUpdatePhase`)**, **zero-reflection deferred structural changes (`ArchCommandBuffer`)**, **granular pause gating**, **multi-world management (`IArchWorldRegistry`)**, and **cancellable host-context lifecycles (`ContextRuntimeLifetime`)**.

::: info v4.0 Breaking Change: Built-In Demo Components and Systems Removed
v4.0 removed the legacy sample types `Position`, `Velocity`, and `MovementSystem` so `GeWuYou.GFramework.Ecs.Arch` stays a pure Arch runtime integration package. Define your own domain component structs (such as `Transform2D`, `Velocity2D`, `Health`) and systems directly in your gameplay assemblies.
:::

## When to Use vs When Not to Use {#when-to-use}

ECS is a sharp scalpel—use it where data-oriented batching pays off, not everywhere:

- **Use `GeWuYou.GFramework.Ecs.Arch` when:**
  - Hundreds to tens of thousands of homogeneous entities update together every frame (bullet hells, horde survivors, RTS armies, particle simulations, tower-defense waves).
  - You want cache-friendly chunk iteration for a headless authoritative combat server or simulation decoupled from Godot rendering.
- **Do NOT use ECS for:**
  - **Ten UI buttons, settings panels, dialogue trees, or save menus**: plain C# services with `BindableProperty<T>` and `IEventBus` are dramatically simpler.
  - **High-level singleton mode flows** (title screen, level loader, victory screen): use [Asynchronous State Machines (HFSM)](../core/state-machine.md).

## Direct Composition (Zero DI) {#direct}

`Samples/ArchRuntimeDemo` creates a native `World`, defines its own domain structs and `BaseSystem<World, float>`, and drives them through `ArchRuntime` with no DI container required:

<<< ../../Samples/ArchRuntimeDemo/Program.cs#native-runtime

Run the sample to verify `BeforeUpdate` → `Update` → `AfterUpdate` execution and entity movement (append `-- --benchmark` to compare per-frame cost with `EnableStatistics` off vs on):

```bash
dotnet run --project Samples/ArchRuntimeDemo -c Release
```

Seeing `ARCH_RUNTIME_PASS` confirms all three native callbacks executed and entity movement succeeded.

## Five-Phase Scheduling and Priority (`EcsUpdatePhase`) {#phases}

`ArchRuntime` groups top-level `ISystem<float>` instances into five deterministic `EcsUpdatePhase` buckets, sorted stably by `(Phase, Priority, RegistrationOrder)`:

1. **`Input`**: Sample player commands or buffered inputs.
2. **`PreSimulation`**: Prepare per-frame context, spawn waves, or sync external state.
3. **`Simulation`** (default): Core movement, physics, collision, damage, and AI ticks.
4. **`PostSimulation`**: Clean up defeated entities, tally scores, and run post-step rules.
5. **`Presentation`**: Push simulation snapshots to renderers, cameras, or audio cues.

```mermaid
flowchart TD
    Init["Initialize() (stable sort by Phase -> Priority -> Registration)"] --> Ready["State: Ready (locks owning thread)"]
    Ready --> Loop["Run EcsUpdatePhase in order (Input -> PreSimulation -> Simulation -> PostSimulation -> Presentation)"]
    Loop --> PauseCheck{"IsPaused and phase/system not opted in?"}
    PauseCheck -->|Skip| Flush
    PauseCheck -->|Execute| P1["BeforeUpdate -> Update -> AfterUpdate"]
    P1 --> Flush["Auto-playback ArchCommandBuffer (if non-empty)"]
    Flush -->|Next phase / next frame| Ready
    P1 -->|Throws| Failed["State: Failed (locked; Stop() only)"]
    Flush -->|Throws| Failed
    Init -->|Throws| Failed
    Ready --> Stop["Stop() (reverse IDestroyable.Destroy)"]
    Failed --> Stop
    Stop --> Stopped["State: Stopped (no restart; caller disposes systems -> World)"]
```

- **Assigning a phase**: Implement `IEcsPhaseSystem` or subclass **`PhasedArchSystemAdapter<T>`** (e.g., `PhasedArchSystemAdapter<float>`) to choose `phase` and `runWhilePaused`. Plain `ISystem<float>` implementations default to `EcsUpdatePhase.Simulation` and `RunWhilePaused = false`.
- **Within-phase priority**: Systems implementing `GFramework.Core.Abstractions.Bases.IPrioritized` execute in ascending `Priority` order (default `0`), preserving registration order on ties.
- **One-way lifecycle & borrowed ownership**: Any exception inside a phase callback or command-buffer playback locks the runtime in `Failed` (only `Stop()` is allowed; stopped/failed runtimes cannot restart). `Stop()` invokes optional `IDestroyable.Destroy()` in reverse order across all attempted systems, but **never disposes `World` or system instances**—always finish in order: `runtime.Stop()` → dispose systems → dispose `World`.

```csharp
using Arch.Core;
using GFramework.Ecs.Arch;

public readonly record struct Position2D(float X, float Y);
public readonly record struct Velocity2D(float Vx, float Vy);

public sealed class CameraSyncSystem(World world)
    : PhasedArchSystemAdapter<float>(
        world,
        phase: EcsUpdatePhase.Presentation,
        runWhilePaused: true)
{
    protected override void OnUpdate(in float deltaTime)
    {
        // Sync simulation transforms to rendering in Presentation; keeps running while paused.
    }
}
```

## Deferred Structural Changes (`ArchCommandBuffer` and `DeferredEntity`) {#command-buffer}

Creating or destroying entities or adding/removing components directly while iterating an Arch query invalidates the active chunk iterator. Record structural mutations into **`ArchCommandBuffer`** instead (via `runtime.CommandBuffer` or by injecting singleton `ArchCommandBuffer` from DI). `ArchRuntime` replays it automatically at the end of every `EcsUpdatePhase`, or you can flush manually via `buffer.Playback(world)` / `runtime.FlushCommandBuffer()`:

```csharp
using Arch.Core;
using GFramework.Ecs.Arch;

public readonly record struct Health(int Current);
public readonly record struct ActiveTag;

public static class CommandBufferExample
{
    public static void QueueSpawnAndCleanup(ArchRuntime runtime, Entity existingEntity, Entity expiredEntity)
    {
        var buffer = runtime.CommandBuffer;

        // 1. Chain component mutations on a newly spawned entity using a DeferredEntity handle
        DeferredEntity spawned = buffer.CreateEntity();
        buffer.Add(spawned, new Health(100));
        buffer.Set(spawned, new Health(80));

        // 2. Spawn directly with initial components, or mutate/destroy existing entities
        buffer.Create(new Health(50), new ActiveTag());
        buffer.Remove<ActiveTag>(existingEntity);
        buffer.Destroy(expiredEntity);
    }
}
```

- **Zero-reflection NativeAOT**: All queued commands use statically compiled generic delegates with zero runtime reflection.
- **Dead-entity safety**: During playback, `Destroy`, `Add<T>`, `Set<T>`, and `Remove<T>` guard against entities already destroyed earlier in the same batch; `Add<T>` updates in place if the component already exists.
- **Zero steady-state allocation**: When `CommandBuffer.IsEmpty == true` and statistics are off, `ArchRuntime.Update` allocates 0 bytes per frame.

## Granular Pause Gating {#pause}

When opening a pause menu, you typically want `Simulation` frozen while `Presentation` cameras or highlight animations stay responsive. Control pause gating with `Pause()`, `Resume()`, `SetPaused(bool)`, `IsPaused`, and `SetPhaseRunWhilePaused(EcsUpdatePhase, bool)`:

```csharp
using GFramework.Ecs.Arch;

static void TickWithPause(ArchRuntime runtime, float deltaTime)
{
    // Allow the entire Presentation phase to keep running while paused
    runtime.SetPhaseRunWhilePaused(EcsUpdatePhase.Presentation, true);

    runtime.Pause();
    runtime.Update(deltaTime); // Skips Simulation; runs Presentation and RunWhilePaused systems
    runtime.Resume();
}
```

Individual systems can also opt in via `IEcsPhaseSystem.RunWhilePaused` or `PhasedArchSystemAdapter<T>(..., runWhilePaused: true)` without unpausing an entire phase.

## Multi-World Management (`IArchWorldRegistry`) {#multi-world}

When your project needs auxiliary worlds alongside `DefaultWorld` (for example, a dedicated physics probe world, cutscene preview world, or level-preloading staging world), use `IArchWorldRegistry` / `ArchWorldRegistry`:

```csharp
using GFramework.Ecs.Arch;
using GFramework.Ecs.Arch.Extensions;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddArch();
services.AddArchWorldRegistry(registry =>
{
    registry.GetOrCreateWorld("staging");
});
```

- **Clean disposal ownership**: `AddArchWorldRegistry` borrows the DI-owned `DefaultWorld` with `ownsDefaultWorld: false` so container teardown never double-disposes it.
- Named worlds created via `GetOrCreateWorld(name)` (or registered with `ownsWorld: true`) are automatically disposed on `RemoveWorld(name, disposeIfOwned: true)` or registry `Dispose()`; borrowed worlds (`ownsWorld: false`) stay caller-owned.

## DI Integration and Cancellable `ContextRuntimeLifetime` {#di}

Calling `services.AddArch(...)` (`GFramework.Ecs.Arch.Extensions`) installs `ArchEcsModule`—registering singleton `World`, `ArchCommandBuffer`, `IArchRuntime`, and the `Architecture` lifecycle participant—so you only need to register your top-level `ISystem<float>` singletons:

```csharp
using System.Threading;
using Arch.Core;
using Arch.System;
using GFramework.Ecs.Arch;
using GFramework.Ecs.Arch.Extensions;
using Microsoft.Extensions.DependencyInjection;

static void ConfigureEcs(IServiceCollection services, CancellationToken shutdownToken)
{
    // On hosts with main-thread affinity (such as Godot), pass SynchronizationContext.Current
    // and an optional shutdownToken so startup/stop marshal onto the owning thread and remain cancellable.
    services.AddArch(
        options =>
        {
            options.WorldCapacity = 2048;
            options.EnableStatistics = false;
            options.Priority = 50;
        },
        hostContext: SynchronizationContext.Current,
        shutdownToken: shutdownToken);

    services.AddSingleton<ISystem<float>, MovementSimulationSystem>();
}

public sealed class MovementSimulationSystem(World world)
    : PhasedArchSystemAdapter<float>(world, EcsUpdatePhase.Simulation)
{
    protected override void OnUpdate(in float deltaTime)
    {
        // Write your domain Arch queries and simulation ticks here.
    }
}
```

### Why Async Hosts Need `hostContext` and `shutdownToken`

When an `Architecture` runs earlier `IAsyncInitializable` components, async continuations can resume on a thread-pool thread. Passing the main thread's `SynchronizationContext.Current` into `AddArch` activates **`ContextRuntimeLifetime`**, marshaling `World`/system activation, `IArchRuntime.Initialize()`, and `IArchRuntime.Stop()` onto the exact same owning thread that drives `Update(deltaTime)` every frame.

`ContextRuntimeLifetime` supports cooperative cancellation across `InitializeAsync(CancellationToken)`, `StopAsync(CancellationToken)`, and `shutdownToken`-driven `DestroyAsync()` / `DisposeAsync()`:

- If the host dispatcher stops pumping and cancels the token **before** the posted callback begins running, waiting cancels immediately and the native callback is never executed late.
- If the callback has **already** begun running on the host thread, cancellation waits for it to finish cleanly so native teardown is never abandoned mid-flight.

### Frame Statistics Snapshots

Set `ArchOptions.EnableStatistics = true` and call `runtime.GetStatistics()` on the owning thread to obtain an immutable defensive copy `ArchStatisticsSnapshot` (`EntityCount`, `SystemCount`, `CompletedFrames`, `FailedFrames`, `LastFrameDuration`, and per-system `Before`/`Update`/`After`/`FailedPhase` timings—paused systems report `null` timings). Snapshots are safe to publish to UI or monitoring threads.

## Key API and Contracts {#api-reference}

| Type | Namespace | Responsibility | Threading & Ownership Contract |
| --- | --- | --- | --- |
| `ArchRuntime` (`IArchRuntime`) | `GFramework.Ecs.Arch` | Five-phase scheduling, pause gating, auto command playback, failure lock, optional stats | Single owning thread; borrows `World` and systems (never disposes them); non-reentrant |
| `EcsUpdatePhase` / `IEcsPhaseSystem` / `PhasedArchSystemAdapter<T>` | `GFramework.Ecs.Arch` | Declares system update phase (`Input`..`Presentation`) and `RunWhilePaused` | Plain `ISystem<float>` defaults to `Simulation` and `RunWhilePaused = false` |
| `ArchCommandBuffer` / `DeferredEntity` | `GFramework.Ecs.Arch` | Zero-reflection deferred entity/component mutations replayed in FIFO order | Replayed on owning thread; guards against dead entities |
| `IArchWorldRegistry` / `ArchWorldRegistry` | `GFramework.Ecs.Arch` | Thread-safe named `World` registry alongside `DefaultWorld` | Disposes only owned worlds; preserves borrowed-world ownership |
| `ContextRuntimeLifetime` | `GFramework.Ecs.Arch` | Marshals `IArchRuntime` startup/stop onto host `SynchronizationContext` with cancellation | Awaits already-started host callbacks cleanly; cancels unstarted waits immediately |
| `ArchOptions` | `GFramework.Ecs.Arch.Abstractions` | Configures `WorldCapacity` (default `1000`), `ChunkSizeInBytes`, `MinimumEntitiesPerChunk`, `EntityCapacity`, `EnableStatistics` (default `false`), `Priority` (default `50`) | Cloned and validated on registration |
| `ArchEcsModule` / `ArchExtensions` | `GFramework.Ecs.Arch` / `GFramework.Ecs.Arch.Extensions` | `AddArch(...)` and `AddArchWorldRegistry(...)` composition-root helpers | Rejects duplicate `World` or `IArchRuntime` registrations |

## Common Pitfalls {#pitfalls}

::: warning Never access `ArchRuntime` from another thread or re-enter it inside a system callback
Calling `Update`, `Stop`, `FlushCommandBuffer`, or `GetStatistics` off the owning thread—or calling `FlushCommandBuffer()` / `Update()` recursively from inside a system's `Update`—throws `InvalidOperationException` immediately. Queue structural mutations into `CommandBuffer` and let phase boundaries flush them.
:::

::: warning Never register both a `Group<float>` and its child systems as top-level `ISystem<float>`
`Arch.System.Group<float>` is the sole top-level owner of its child systems. Register only the `Group<float>` with `ArchRuntime` or DI; registering children as top-level services too executes them twice every frame.
:::

::: warning Keep the host dispatcher pumping during shutdown (or cancel `shutdownToken`)
When passing `hostContext` to `AddArch`, keep the host `SynchronizationContext` alive until `Architecture.DestroyAsync()` finishes `IArchRuntime.Stop()`. If the host loop exits early, cancel `shutdownToken` so teardown does not hang indefinitely.
:::

::: warning Don't retain `DeferredEntity` handles across frames or `Playback` calls
A `DeferredEntity` placeholder is valid only for the current command batch before `Playback` or `Clear`. Using a stale handle in a later batch throws `ArgumentException`; capture real `Entity` values inside a creation callback or query instead.
:::

## Next Steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Arch ECS Overview","description":"Review package layout and direct vs DI adoption paths.","href":"/ecs/index.html","badge":"Overview"},
  {"title":"Standalone Gameplay Packages","description":"Drive deterministic ArchRuntime.Update ticks using FixedTimestepClock.","href":"/game/gameplay-packages.html","badge":"Timing"},
  {"title":"Application Composition and Lifecycle","description":"See how AddArch initializes in order and tears down cleanly inside Architecture.","href":"/core/architecture.html","badge":"Composition"},
  {"title":"CQRS Requests, Notifications, and Streams","description":"Keep discrete gameplay commands in CQRS and 60Hz batch simulations in Arch ECS.","href":"/core/cqrs.html","badge":"Boundaries"}
]' />
