---
title: "Run Arch ECS systems"
description: "Set up an Arch World, drive priority-ordered 3-phase native systems, handle failure shutdown, and configure DI with host SynchronizationContext."
packages: ["GeWuYou.GFramework.Ecs.Arch", "GeWuYou.GFramework.Ecs.Arch.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ArchRuntime", "IArchRuntime", "ArchOptions", "ArchUpdatePhase", "ArchStatisticsSnapshot", "ArchExtensions", "ArchEcsModule", "IPrioritized", "IDestroyable"]
difficulty: "intermediate"
---

# Run Arch ECS systems {#overview}

`ArchRuntime` drives one `Arch.Core.World` and a priority-ordered sequence of top-level `Arch.System.ISystem<float>` roots on a single owning host thread. Every `Update(float deltaTime)` executes three distinct native phases across all systems before returning.

```mermaid
flowchart TD
    Init["Initialize() (Stable IPrioritized Order)"] --> Ready["State: Ready (Owning Thread Captured)"]
    Ready --> P1["Phase 1: BeforeUpdate(in dt) for all systems"]
    P1 --> P2["Phase 2: Update(in dt) for all systems"]
    P2 --> P3["Phase 3: AfterUpdate(in dt) for all systems"]
    P3 -->|Next Frame| Ready
    P1 -->|Exception| Failed["State: Failed (Updates Blocked)"]
    P2 -->|Exception| Failed
    P3 -->|Exception| Failed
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

Seeing `ARCH_RUNTIME_PASS` confirms that all three native phases (`BeforeUpdate`, `Update`, `AfterUpdate`) ran and the entity moved as expected.

### Lifecycle, priority, and failure contracts

- **Priority ordering**: Systems implementing `GFramework.Core.Abstractions.Bases.IPrioritized` execute in ascending `Priority` order (systems without `IPrioritized` default to `0`). Ties preserve registration enumeration order. Each top-level system instance may only be registered once.
- **One-way lifecycle & failure latch**: If `Initialize()` or any phase inside `Update(deltaTime)` throws, the runtime enters `Failed` state and propagates the exception. Subsequent `Update` calls throw `InvalidOperationException`; only `Stop()` is permitted. A failed or stopped runtime cannot be restarted.
- **Reverse business stop vs disposal**: `Stop()` invokes `IDestroyable.Destroy()` in **reverse order** over every system that was attempted during `Initialize()` (even if initialization failed partway), aggregating any exceptions into an `AggregateException`. `ArchRuntime` borrows `World` and systems and **never disposes them**: always call `runtime.Stop()`, then dispose systems, and finally dispose `World`.
- **Single-thread and reentrancy guard**: Accessing `Initialize`, `Update`, `Stop`, or `GetStatistics` from another thread or recursively inside a system callback throws `InvalidOperationException`.
- **`Group<float>` ownership**: An `Arch.System.Group<float>` is a single top-level root owner of its child systems. Register **only** the `Group<float>` itself with `ArchRuntime` or DI—never register both a `Group<float>` and its children as top-level `ISystem<float>` services.

## Use DI {#di}

Call `services.AddArch(...)` from `GFramework.Ecs.Arch.Extensions` in your composition root to register a singleton `World`, `IArchRuntime`, and the `Architecture` lifecycle participant, then register each top-level `Arch.System.ISystem<float>` singleton:

```csharp
using System.Threading;
using Arch.System;
using GFramework.Ecs.Arch.Abstractions;
using GFramework.Ecs.Arch.Extensions;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();

// In threaded/native hosts (such as Godot), pass SynchronizationContext.Current captured on the main thread.
services.AddArch(
    options =>
    {
        options.WorldCapacity = 2048;
        options.EnableStatistics = false;
        options.Priority = 50;
    },
    hostContext: SynchronizationContext.Current);

services.AddSingleton<ISystem<float>, MovementSystem>();
```

### Why `hostContext` matters in Godot and async hosts

When an `Architecture` has earlier asynchronous startup participants (`IAsyncInitializable`), startup continuations may resume on a ThreadPool thread. Passing `hostContext: SynchronizationContext.Current` (captured on the host's main thread during composition) instructs `ArchEcsModule` to marshal `World`/system resolution, `IArchRuntime.Initialize()`, and `IArchRuntime.Stop()` back onto the owning host thread—matching the thread that drives `IArchRuntime.Update(deltaTime)` each frame.

::: warning Keep the host dispatcher alive through shutdown
When `hostContext` is supplied to `AddArch`, keep the host `SynchronizationContext` alive and pumping until `Architecture` teardown (`DestroyAsync`) completes `IArchRuntime.Stop()`.
:::

### Statistics and performance

When `ArchOptions.EnableStatistics` is `true`, call `runtime.GetStatistics()` on the owning thread to obtain an immutable `ArchStatisticsSnapshot` containing `EntityCount`, `SystemCount`, `CompletedFrames`, `FailedFrames`, `LastFrameDuration`, and per-system `ArchSystemStatistics` (`Before`, `Update`, `After`, `FailedPhase`). The returned snapshot is defensively copied and safe to publish to UI or telemetry threads. Measure overhead in your own workload before enabling statistics in release builds.

## Key APIs and contracts

| Type | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `ArchRuntime` | `GFramework.Ecs.Arch` | Implements `IArchRuntime` with 3-phase execution, failure latch, and optional measurements | Single owning thread; borrows `World` and systems (never disposes them) |
| `ArchOptions` | `GFramework.Ecs.Arch.Abstractions` | Configures `WorldCapacity` (default `1000`), `EnableStatistics` (default `false`), and `Priority` (default `50`) | Copied and validated at registration/construction |
| `ArchEcsModule` | `GFramework.Ecs.Arch` | `IArchitectureModule` registering singleton `World`, `IArchRuntime`, and sync or `SynchronizationContext` lifecycle | Rejects duplicate `World` / `IArchRuntime` registrations |
| `ArchExtensions.AddArch` | `GFramework.Ecs.Arch.Extensions` | Standard `IServiceCollection` helper accepting `Action<ArchOptions>?` and optional `SynchronizationContext? hostContext` | Pass `SynchronizationContext.Current` on threaded native hosts |
| `ArchStatisticsSnapshot` | `GFramework.Ecs.Arch.Abstractions` | Immutable frame and per-system timing copy (`GetStatistics()` returns `null` when disabled) | Capture on owning thread; safe to share across threads |

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Arch ECS overview", "description": "Review package layout and adoption modes.", "href": "/ecs/index", "badge": "Overview"},
  {"title": "Standalone gameplay packages", "description": "Use FixedTimestepClock to drive deterministic ArchRuntime.Update steps.", "href": "/game/gameplay-packages", "badge": "Timing"}
]' />
