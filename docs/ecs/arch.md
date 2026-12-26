---
title: "Run Arch ECS systems"
description: "Set up an Arch World, drive multi-phase systems with deferred command buffers, pause gating, multi-world registries, and cancellable host-context DI."
packages: ["GeWuYou.GFramework.Ecs.Arch", "GeWuYou.GFramework.Ecs.Arch.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ArchRuntime", "IArchRuntime", "ArchOptions", "ArchUpdatePhase", "EcsUpdatePhase", "IEcsPhaseSystem", "PhasedArchSystemAdapter", "ArchCommandBuffer", "DeferredEntity", "IArchWorldRegistry", "ArchWorldRegistry", "ContextRuntimeLifetime", "ArchStatisticsSnapshot", "ArchExtensions", "ArchEcsModule", "IPrioritized", "IDestroyable"]
difficulty: "intermediate"
---

# Run Arch ECS systems {#overview}

`ArchRuntime` drives one `Arch.Core.World` and an ordered sequence of top-level `Arch.System.ISystem<float>` roots on a single owning host thread. Systems are partitioned by `EcsUpdatePhase` (`Input`, `PreSimulation`, `Simulation`, `PostSimulation`, `Presentation`) and ordered stably by `(Phase, Priority, RegistrationOrder)`. Within each phase, `Update(float deltaTime)` runs `BeforeUpdate`, `Update`, and `AfterUpdate`, then automatically plays back any commands recorded in `ArchRuntime.CommandBuffer` before entering the next phase.

```mermaid
flowchart TD
    Init["Initialize() (Stable Phase -> Priority Order)"] --> Ready["State: Ready (Owning Thread Captured)"]
    Ready --> Loop["For each EcsUpdatePhase (Input -> PreSimulation -> Simulation -> PostSimulation -> Presentation)"]
    Loop --> PauseCheck{"IsPaused & phase/system not opted in?"}
    PauseCheck -->|Skip| Flush
    PauseCheck -->|Run| P1["BeforeUpdate -> Update -> AfterUpdate"]
    P1 --> Flush["Flush ArchCommandBuffer (if non-empty)"]
    Flush -->|Next Phase / Frame| Ready
    P1 -->|Exception| Failed["State: Failed (Updates Blocked)"]
    Flush -->|Exception| Failed
    Init -->|Exception| Failed
    Ready --> Stop["Stop() (Reverse IDestroyable.Destroy)"]
    Failed --> Stop
    Stop --> Stopped["State: Stopped (No Restart; Caller Disposes Systems -> World)"]
```

## Direct construction {#direct}

The `Samples/ArchRuntimeDemo` project demonstrates constructing a `World`, a native `BaseSystem<World, float>`, and `ArchRuntime` directly without DI:

<<< ../../Samples/ArchRuntimeDemo/Program.cs#native-runtime

Run the demo (add `-- --benchmark` to compare `EnableStatistics = false` vs `true`):

```bash
dotnet run --project Samples/ArchRuntimeDemo -c Release
```

Seeing `ARCH_RUNTIME_PASS` confirms that all three native callbacks (`BeforeUpdate`, `Update`, `AfterUpdate`) ran and the entity moved as expected.

::: info Breaking change in v4.0
The built-in demo types `Position`, `Velocity`, and `MovementSystem` were removed in v4.0. Define domain-specific component structs and systems in application code.
:::

### Lifecycle, scheduling, and failure contracts

- **Multi-phase and priority ordering**: Systems implementing `IEcsPhaseSystem` (or inheriting `PhasedArchSystemAdapter<T>`) are assigned to an `EcsUpdatePhase` (`Input`, `PreSimulation`, `Simulation`, `PostSimulation`, `Presentation`). Systems without `IEcsPhaseSystem` default to `EcsUpdatePhase.Simulation` and `RunWhilePaused = false`. Within each phase, systems implementing `GFramework.Core.Abstractions.Bases.IPrioritized` execute in ascending `Priority` order (default `0`), preserving registration enumeration order on ties. Each top-level system instance may only be registered once.
- **One-way lifecycle & failure latch**: If `Initialize()`, any phase callback inside `Update(deltaTime)`, or command buffer playback throws, the runtime enters `Failed` state and propagates the exception. Subsequent `Update` or `FlushCommandBuffer` calls throw `InvalidOperationException`; only `Stop()` is permitted. A failed or stopped runtime cannot be restarted.
- **Reverse business stop vs disposal**: `Stop()` invokes `IDestroyable.Destroy()` in **reverse order** over every system that was attempted during `Initialize()` (even if initialization failed partway), aggregating any exceptions into an `AggregateException`. `ArchRuntime` borrows `World` and systems and **never disposes them**: always call `runtime.Stop()`, then dispose systems, and finally dispose `World`.
- **Single-thread and reentrancy guard**: Accessing `Initialize`, `Update`, `Stop`, `FlushCommandBuffer`, or `GetStatistics` from another thread or recursively inside a system callback throws `InvalidOperationException`.
- **`Group<float>` ownership**: An `Arch.System.Group<float>` is a single top-level root owner of its child systems. Register **only** the `Group<float>` itself with `ArchRuntime` or DI—never register both a `Group<float>` and its children as top-level `ISystem<float>` services.

## Deferred structural changes with `ArchCommandBuffer` {#command-buffer}

Mutating archetypes directly while iterating an Arch query invalidates chunk iteration. Record structural operations into `ArchCommandBuffer` (accessible via `runtime.CommandBuffer` or injected as a singleton when using `AddArch`) and let `ArchRuntime` play them back automatically at each `EcsUpdatePhase` boundary, or invoke `buffer.Playback(world)` / `runtime.FlushCommandBuffer()` manually:

```csharp
using Arch.Core;
using GFramework.Ecs.Arch;

var buffer = runtime.CommandBuffer;

// Defer creation and chain mutations using a DeferredEntity placeholder:
var spawned = buffer.CreateEntity();
buffer.Add(spawned, new HealthComponent(100));
buffer.Set(spawned, new HealthComponent(80));

// Defer direct component/entity mutations on existing entities:
buffer.Create(new HealthComponent(50), new ActiveTag());
buffer.Remove<ActiveTag>(existingEntity);
buffer.Destroy(expiredEntity);
```

- **AOT-safe**: Uses statically compiled generic delegates with no runtime reflection.
- **Dead-entity guards**: `Destroy`, `Add<T>`, `Set<T>`, and `Remove<T>` safely no-op if the target entity is no longer alive (and `Set<T>`/`Remove<T>` no-op if the component is absent; `Add<T>` updates in place if the component is already attached).
- **Zero-allocation steady state**: When no commands are queued (`CommandBuffer.IsEmpty == true`) and statistics are disabled, `ArchRuntime.Update` allocates 0 bytes per frame.

## Pause gating {#pause}

Control simulation pausing on `ArchRuntime` via `Pause()`, `Resume()`, `SetPaused(bool)`, and `IsPaused`:

```csharp
// Keep the entire Presentation phase active while paused:
runtime.SetPhaseRunWhilePaused(EcsUpdatePhase.Presentation, true);

// Pause gameplay simulation; systems opted in via IEcsPhaseSystem.RunWhilePaused
// or SetPhaseRunWhilePaused(...) continue ticking.
runtime.Pause();
runtime.Update(deltaTime);
runtime.Resume();
```

Systems can also opt in individually by overriding `IEcsPhaseSystem.RunWhilePaused` (or passing `runWhilePaused: true` to `PhasedArchSystemAdapter<T>`).

## Multi-world management {#multi-world}

Use `IArchWorldRegistry` / `ArchWorldRegistry` to manage named auxiliary `World` instances (such as physics, UI, or staging worlds) alongside the canonical `DefaultWorld`:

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

- `AddArchWorldRegistry` borrows the DI-owned default `World` (`ownsDefaultWorld: false`) so container teardown never double-disposes it.
- Worlds created via `GetOrCreateWorld` (or registered with `ownsWorld: true`) are disposed when removed (`RemoveWorld(name, disposeIfOwned: true)`) or when the registry is disposed; borrowed worlds (`ownsWorld: false`) remain owned by their caller.

## Use DI and cancellable host-context lifecycle {#di}

Call `services.AddArch(...)` from `GFramework.Ecs.Arch.Extensions` in your composition root to register a singleton `World`, `ArchCommandBuffer`, `IArchRuntime`, and the `Architecture` lifecycle participant, then register each top-level `Arch.System.ISystem<float>` singleton:

```csharp
using System.Threading;
using Arch.Core;
using Arch.System;
using GFramework.Ecs.Arch;
using GFramework.Ecs.Arch.Abstractions;
using GFramework.Ecs.Arch.Extensions;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
using var shutdownCts = new CancellationTokenSource();

// In threaded/native hosts, pass SynchronizationContext.Current captured on the main thread
// and an optional shutdownToken so stalled host teardown can cancel cleanly.
services.AddArch(
    options =>
    {
        options.WorldCapacity = 2048;
        options.EnableStatistics = false;
        options.Priority = 50;
    },
    hostContext: SynchronizationContext.Current,
    shutdownToken: shutdownCts.Token);

services.AddSingleton<ISystem<float>, MySimulationSystem>();
```

### Why `hostContext` and `shutdownToken` matter in async hosts

When an `Architecture` has earlier asynchronous startup participants (`IAsyncInitializable`), startup continuations may resume on a ThreadPool thread. Passing `hostContext: SynchronizationContext.Current` instructs `ArchEcsModule` to register `ContextRuntimeLifetime`, marshaling `World`/system resolution, `IArchRuntime.Initialize()`, and `IArchRuntime.Stop()` back onto the owning host thread—matching the thread that drives `IArchRuntime.Update(deltaTime)` each frame.

`ContextRuntimeLifetime` supports cooperative `CancellationToken` cancellation on both `InitializeAsync(CancellationToken)` and `StopAsync(CancellationToken)` (as well as `DestroyAsync()` / `DisposeAsync()` via `shutdownToken`): if the host dispatcher stops pumping before a posted callback begins executing, waiting cancels promptly without running late native work; once a callback has begun executing on the host thread, cancellation joins its completion so native work is never abandoned mid-flight.

::: warning Keep the host dispatcher alive through shutdown
When `hostContext` is supplied to `AddArch`, keep the host `SynchronizationContext` alive and pumping until `Architecture` teardown (`DestroyAsync`) completes `IArchRuntime.Stop()`, or cancel `shutdownToken` if the host dispatcher has already terminated.
:::

### Statistics and performance

When `ArchOptions.EnableStatistics` is `true`, call `runtime.GetStatistics()` on the owning thread to obtain an immutable `ArchStatisticsSnapshot` containing `EntityCount`, `SystemCount`, `CompletedFrames`, `FailedFrames`, `LastFrameDuration`, and per-system `ArchSystemStatistics` (`Before`, `Update`, `After`, `FailedPhase`). Systems skipped due to pause report `null` callback durations for that frame. The returned snapshot is defensively copied and safe to publish to UI or telemetry threads.

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `ArchRuntime` | `GFramework.Ecs.Arch` | Implements `IArchRuntime` with 5-phase scheduling, pause gating, command-buffer flushing, failure latch, and optional measurements | Single owning thread; borrows `World` and systems (never disposes them) |
| `EcsUpdatePhase` / `IEcsPhaseSystem` / `PhasedArchSystemAdapter<T>` | `GFramework.Ecs.Arch` | Declares system execution phase (`Input`..`Presentation`) and `RunWhilePaused` opt-in | Defaults to `Simulation` and `RunWhilePaused = false` |
| `ArchCommandBuffer` / `DeferredEntity` | `GFramework.Ecs.Arch` | Records AOT-safe deferred entity/component mutations replayed in FIFO order at phase boundaries | Plays back on owning thread; clears queue before executing batch |
| `IArchWorldRegistry` / `ArchWorldRegistry` | `GFramework.Ecs.Arch` | Thread-safe named `World` registry alongside `DefaultWorld` | Disposes owned worlds only; respects borrowed world ownership |
| `ContextRuntimeLifetime` | `GFramework.Ecs.Arch` | Marshals `IArchRuntime` initialization and stop onto a host `SynchronizationContext` with `CancellationToken` support | Joins in-flight host callbacks; cancels pending waits promptly |
| `ArchOptions` | `GFramework.Ecs.Arch.Abstractions` | Configures `WorldCapacity` (default `1000`), `ChunkSizeInBytes`, `MinimumEntitiesPerChunk`, `EntityCapacity`, `EnableStatistics` (default `false`), and `Priority` (default `50`) | Copied and validated at registration/construction |
| `ArchEcsModule` | `GFramework.Ecs.Arch` | `IArchitectureModule` registering singleton `World`, `ArchCommandBuffer`, `IArchRuntime`, and sync or cancellable `ContextRuntimeLifetime` | Rejects duplicate `World` / `IArchRuntime` registrations |
| `ArchExtensions` | `GFramework.Ecs.Arch.Extensions` | `AddArch(...)` and `AddArchWorldRegistry(...)` composition-root helpers | Pass `SynchronizationContext.Current` and optional `shutdownToken` on threaded native hosts |
| `ArchStatisticsSnapshot` | `GFramework.Ecs.Arch.Abstractions` | Immutable frame and per-system timing copy (`GetStatistics()` returns `null` when disabled) | Capture on owning thread; safe to share across threads |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Arch ECS overview", "description": "Review package layout and adoption modes.", "href": "/ecs/index", "badge": "Overview"},
  {"title": "Standalone gameplay packages", "description": "Use FixedTimestepClock to drive deterministic ArchRuntime.Update steps.", "href": "/game/gameplay-packages", "badge": "Timing"}
]' />
