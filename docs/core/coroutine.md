---
title: "Coroutine Scheduling"
description: "Drive deterministic, frame-based gameplay flows with explicit host execution stages, yield instructions, structured scopes, and completion tracking."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["CoroutineScheduler", "CoroutineScope", "CoroutineContext", "CoroutineHandle", "CoroutineExecutionStage", "IYieldInstruction"]
difficulty: "intermediate"
---

# Coroutine Scheduling {#overview}

`CoroutineScheduler` runs cooperative C# iterator flows (`IEnumerator<IYieldInstruction>`) driven explicitly by a host loop. Unlike thread-pool tasks, coroutines execute deterministically on the scheduler's driver thread, respect scaled vs. real time, pause cleanly, and organize child flows under structured lifetimes.

## When to Use

Use coroutines for multi-frame gameplay sequences—such as skill wind-ups, dialogue beats, camera transitions, or wave spawners—that depend on frame counts, scaled game time, or host pause state. Use standard `async`/`await` `Task` for I/O-bound work (file reads, HTTP requests, asset loading), and bridge them with `WaitForTask` when needed.

| Criterion | `CoroutineScheduler` | `async` / `await` (`Task`) |
| --- | --- | --- |
| Driving mechanism | Explicit host `Update(...)` calls per stage | .NET thread pool / `SynchronizationContext` |
| Time & pause semantics | Native scaled time, real time, and `ignorePause` | Manual cancellation / timers |
| Frame & stage alignment | `WaitOneFrame`, `WaitForFrames`, `SwitchTo` (`Update`, `FixedUpdate`, `Deferred`) | No native frame-stage concept |
| Structured child lifetimes | `CoroutineScope` & `CoroutineContext.RunChild` (`FailFast` / `Supervisor`) | Manual `CancellationTokenSource` wiring |

## Setup

Install `GeWuYou.GFramework.Core` (targets `net8.0`, `net9.0`, and `net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Waits and Stages {#stages}

A host declares the `CoroutineExecutionStage` values it actually drives (`Update`, `FixedUpdate`, and/or `Deferred`) when constructing `CoroutineScheduler`, and calls `Update(stage, deltaTime, realtimeDeltaTime, isPaused)` on the driver thread for each matching phase:

```mermaid
flowchart LR
    Tick["Host Tick (Driver Thread)"] --> Drain["Drain Cross-Thread Pending Kills"]
    Drain --> Snap["Snapshot Handles by Priority (4..0)"]
    Snap --> Filter{"Matching Stage & Not Paused?"}
    Filter -- "No" --> Skip["Defer to Next Tick"]
    Filter -- "Yes" --> Wait["Update(IYieldInstruction)"]
    Wait --> Ready{"Instruction IsDone?"}
    Ready -- "No" --> Keep["Stay Queued"]
    Ready -- "Yes" --> Step["MoveNext() Iterator"]
    Step --> Next{"Yielded / Finished / Faulted?"}
    Next -- "Yield SwitchTo" --> Move["Move to Target Stage Queue"]
    Next -- "Yield Instruction" --> Keep
    Next -- "Done / Error" --> End["Unwind Children & Publish CoroutineResult"]
```

### Common Yield Instructions

All built-in instructions live in `GFramework.Core.Coroutine.Instructions`:

| Instruction | Behavior | Time / Stage Source |
| --- | --- | --- |
| `Delay(double seconds)` / `WaitForSecondsScaled(double seconds)` | Waits in scaled game seconds. | `deltaTime` (scaled) |
| `WaitForSecondsRealtime(double seconds)` | Waits in unscaled wall-clock seconds (suitable for UI or pause-spanning waits). | `realtimeDeltaTime` |
| `WaitOneFrame()` / `WaitForFrames(int frames)` | Waits one or `N` updates of the current stage. | Stage ticks |
| `CoroutineYield.NextFrame` / `SwitchToUpdate` / `SwitchToFixedUpdate` / `SwitchToDeferred` | Stateless reusable wait singletons (plus `CoroutineYield.SwitchTo(stage)`) for allocation-free hot loops. | Current / target stage |
| `WaitForEvent<TEvent>` | Push-mode event wait that parks out of active queues until the event fires (`WaitForEventWithTimeout` stays active to track timeouts). | Event bus callback |
| `WaitForAnyCoroutine` | Allocation-free index loop waiting for the first completed handle, exposing `CompletedIndex` and `CompletedHandle`. | Scheduler |
| `WaitUntil(Func<bool>)` / `WaitWhile(Func<bool>)` | Polls a predicate each tick until `true` / `false`. | Current stage |
| `SwitchTo(CoroutineExecutionStage)` | Moves the coroutine to a supported stage (`Update`, `FixedUpdate`, or `Deferred`) and stays there until switched again. | Target stage |
| `WaitForTask(Task)` / `WaitForTask<T>(Task<T>)` | Observes an external `Task` on the driver thread without blocking or owning/canceling it. | Current stage |
| `scheduler.Join(handle)` / `scheduler.Await(handle)` | Non-owning wait for another coroutine (`Await` propagates failure/cancellation; `Join` exposes the result without propagating). | Scheduler |

## Minimal Working Example

`Run` executes synchronously up to the first `yield return` and returns a generation-bearing `CoroutineHandle`. Use `CoroutineScope` to tie a group of flows to a scene or component lifetime:

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine;
using GFramework.Core.Coroutine.Instructions;

public sealed class FixedStepTimeSource(double stepSeconds) : ITimeSource
{
    public double DeltaTime { get; private set; }
    public double CurrentTime { get; private set; }
    public void Update()
    {
        DeltaTime = stepSeconds;
        CurrentTime += stepSeconds;
    }
}

public static class CoroutineDemo
{
    public static void Run()
    {
        var timeSource = new FixedStepTimeSource(0.05);
        using var scheduler = new CoroutineScheduler(
            timeSource,
            supportedStages:
            [
                CoroutineExecutionStage.Update,
                CoroutineExecutionStage.FixedUpdate,
                CoroutineExecutionStage.Deferred,
            ]);

        // Supervisor scope keeps independent component coroutines isolated if one faults.
        using var scope = scheduler.CreateScope(CoroutineFailurePolicy.Supervisor);
        using var cts = new CancellationTokenSource();

        CoroutineHandle handle = scope.Run(
            context => CastSkill(context),
            tag: "CastSkill",
            cancellationToken: cts.Token);

        for (var i = 0; i < 6; i++)
        {
            scheduler.Update(CoroutineExecutionStage.Update, deltaTime: 0.05, realtimeDeltaTime: 0.05, isPaused: false);
            scheduler.Update(CoroutineExecutionStage.FixedUpdate, deltaTime: 0.05, realtimeDeltaTime: 0.05, isPaused: false);
            scheduler.Update(CoroutineExecutionStage.Deferred, deltaTime: 0.05, realtimeDeltaTime: 0.05, isPaused: false);
        }

        if (scheduler.TryGetResult(handle, out var result))
        {
            Console.WriteLine($"Final status: {result.Status}");
        }
    }

    private static IEnumerator<IYieldInstruction> CastSkill(CoroutineContext context)
    {
        // Parent waits for owned children to finish even after its own body hits yield break.
        context.RunChild(PlayWindup());
        context.RunChild(ApplyPhysicsHit());
        yield break;
    }

    private static IEnumerator<IYieldInstruction> PlayWindup()
    {
        yield return new Delay(0.1);
        yield return new SwitchTo(CoroutineExecutionStage.Deferred);
        Console.WriteLine("Windup finished in Deferred stage");
    }

    private static IEnumerator<IYieldInstruction> ApplyPhysicsHit()
    {
        yield return new SwitchTo(CoroutineExecutionStage.FixedUpdate);
        yield return new WaitOneFrame();
        Console.WriteLine("Hit applied in FixedUpdate stage");
    }
}
```

For a complete compiled sample showing host loop wiring and `WaitForResultAsync`, see the [runnable coroutine tutorial](../tutorials/coroutine-tutorial.md) (backed by `Samples/CoroutinePerformance/CoroutineExamples.cs`).

## Observe Completion {#completion}

`CoroutineScheduler` retains terminal results (`CoroutineResult` containing `Status` and `Exception`) for up to `1024` completed handles:

- **Synchronous inspection**: Call `TryGetResult(handle, out var result)` or `TryGetCompletionStatus(handle, out var status)`.
- **Asynchronous observation**: Call `WaitForResultAsync(handle)` or `WaitForCompletionAsync(handle)` **while the coroutine is alive** (or before history evicts it). Tasks obtained while alive survive bounded history eviction.
- **Events**: Subscribe to `OnCoroutineException` and `OnCoroutineFinished` on the driver thread for centralized diagnostics.
- **Scopes & failure policies**:
  - `CoroutineFailurePolicy.FailFast` (default for `CreateScope` and `RunChild`): a single faulting member disposes the scope and cancels its peers.
  - `CoroutineFailurePolicy.Supervisor` (used by `RootScope`): one member's failure does not cancel sibling coroutines.

## Key API & Contract

| API | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `CoroutineScheduler` | `GFramework.Core.Coroutine` | Single-driver scheduler managing queues per `(CoroutineExecutionStage, CoroutinePriority)` and reusable slot generations. | All control and `Update` APIs assert the construction (driver) thread. Only `CancellationToken` callbacks may enter from other threads (they enqueue kills for the next host `Update`). |
| `Run(...)` | `GFramework.Core.Coroutine` | Starts a coroutine on `RootScope`, executing synchronously to the first wait. | Returns a generation-bearing `CoroutineHandle` (or `default` if input is null or already canceled). |
| `Update()` / `Update(stage, deltaTime, realtimeDeltaTime, isPaused)` | `GFramework.Core.Coroutine` | Advances active coroutines for a declared host stage; drains pending cancellations even when `isPaused` is `true`. | Non-reentrant; throws `InvalidOperationException` if called recursively from inside an advancing coroutine. |
| `CoroutineScope` | `GFramework.Core.Coroutine` | Owns a group of coroutines and their descendants with `Cancel()` (reusable) and `Dispose()` (permanent close). | Driver thread only; disposing closes the scope before canceling so cleanup cannot launch replacement work. |
| `CoroutineContext` | `GFramework.Core.Coroutine` | Passed to factory coroutines for spawning owned children (`RunChild`, `WhenAll`, `WhenAny`, `WithTimeout`, `TryWithTimeout`) and attaching external tokens (`CancelWhen`). | Do not retain beyond the owning coroutine's lifetime. |
| `Kill` / `Pause` / `Resume` / `*Group` / `KillByTag` | `GFramework.Core.Coroutine` | Cancels or pauses individual handles, groups, or tags using lazy `O(K)` indexes backed by `ArrayPool` scratch buffers. | Generation check prevents stale handles from affecting a newer coroutine reusing the same slot. |
| `SetGroupTimeScale` / `GetGroupTimeScale` / `ResetGroupTimeScale` | `GFramework.Core.Coroutine` | Dynamically sets or queries per-group time scales (`1.0` restores min-heap parking; non-`1.0` advances scaled waits in active queues by `DeltaTime * scale`; `WaitForSecondsRealtime` is unaffected). | Driver thread only; group must be non-null and scale must be finite and nonnegative. |
| `HasStageWork` / `CountCoroutines` | `GFramework.Core.Coroutine` | Allocation-free `O(1)` checks for stage work and active coroutine counts (with optional `ignorePause` filter). | Driver thread only; avoids snapshot allocation for idle checks and counters. |
| `WaitNextFrameAsync` / `WaitFramesAsync` / `DelayAsync` / `WaitUntilAsync` | `GFramework.Core.Coroutine` | Returns pooled `ValueTask` waits backed by `ManualResetValueTaskSourceCore` without allocating iterator state machines or `TaskCompletionSource`. | Supports `stage`, `ignorePause`, `realtime`, and `cancellationToken`; cross-thread cancellation drains on the next `Update`. |

## Pooling & Active-Only Scheduling

- **Compact slot pooling & intrusive queues**: `CoroutineSlot` packs boolean flags into a single `ushort` bitmask with hot-path fields ordered at the front; active queues use intrusive doubly-linked lists on pooled slots (capped at `1024`), resetting all reference fields on finalization. Child and waiter sets are allocated lazily only when used.
- **Four-clock min-heap timers & push-mode parking**: `Delay`, `WaitForSecondsScaled`, and `WaitForSecondsRealtime` park out of active queues in per-stage four-clock min-heaps (scaled/realtime × game/ignore-pause), preserving remaining time across direct or ancestor pauses and `1.0 ↔ != 1.0` group time-scale transitions. `WaitForCoroutine`, `JoinCoroutine`, and `WaitForEvent<TEvent>` park until target completion or event arrival.
- **Closure-free cleanup & buffer reuse**: Finalization uses direct `try/catch` helpers without `Action` closures; same-tick deferred async timers reuse a scheduler-owned buffer; bulk group/tag operations and `Clear()` rent from `ArrayPool<CoroutineHandle>`; cross-thread cancellation registers a static callback with a generation-bearing handle only when `CanBeCanceled` is `true`.
- **Engine-free time source**: For non-engine hosts, pass `TimeProviderTimeSource` (backed by monotonic `System.TimeProvider` timestamps) directly to `CoroutineScheduler`.

## Pitfalls & Best Practices

::: warning Single-Driver Thread Enforcement
Every control method (`Run`, `Update`, `Kill`, `Pause`, `CreateScope`, `WaitForResultAsync`, `Dispose`) throws `InvalidOperationException` if invoked off the thread that constructed `CoroutineScheduler`. To cancel a coroutine from a background thread, trigger the `CancellationToken` passed to `Run` (or `CancelWhen`), and let the driver thread process termination on the next `Update`.
:::

::: warning Declare All Used Stages Up Front
Yielding `new SwitchTo(CoroutineExecutionStage.FixedUpdate)` fails if the host did not include `FixedUpdate` in `supportedStages` when creating the scheduler. Declare only the stages your host loop actually ticks.
:::

::: warning `WaitForTask` Does Not Cancel External Tasks
Stopping or disposing a coroutine waiting on `WaitForTask(task)` stops observing the task but does **not** cancel the underlying `Task`. Pass `context.CancellationToken` to the async operation if you want coroutine cancellation to abort the underlying work.
:::

::: tip Always Dispose Scopes and Schedulers on Shutdown
Dispose component `CoroutineScope` instances when scenes or views unload, and dispose `CoroutineScheduler` during host shutdown before native engine objects disappear.
:::

## Related Topics

- [Compose Frame-Based Gameplay](../tutorials/coroutine-tutorial.md) — Runnable sample from `Samples/CoroutinePerformance/CoroutineExamples.cs`.
- [Godot Coroutine Integration](../godot/coroutine.md) — Wiring `Update`, `FixedUpdate`, and `Deferred` to Godot's `_Process`, `_PhysicsProcess`, and deferred callbacks.
- [Asynchronous State Machines](./state-machine.md) — Mode-level lifecycle orchestration.
