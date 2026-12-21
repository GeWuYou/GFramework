---
title: "Run Coroutines in Godot"
description: "Drive structured, node-owned coroutines across Godot process, pause-ignoring UI, physics, and deferred phases with Timing and Segment."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["Timing", "Segment", "CoroutineNodeExtensions", "CoroutineHandle", "CoroutineScope", "CoroutineContext", "SwitchTo"]
difficulty: "intermediate"
---

# Run Coroutines in Godot {#overview}

`GFramework.Godot.Coroutine.Timing` is a `Node` host that drives GFramework's engine-neutral `CoroutineScheduler` from Godot's `_Process`, `_PhysicsProcess`, and `CallDeferred` callbacks. Combined with `CoroutineNodeExtensions`, coroutines started on a `Node` live inside a node-owned Supervisor scope so leaving the scene tree automatically cancels the coroutine and all of its child tasks.

## Engine Timing Segments (`Segment`)

Every Godot coroutine starts on a `Segment` that selects both its initial `CoroutineExecutionStage` and its pause policy:

| `Segment` | Mapped `CoroutineExecutionStage` | Godot Callback | Pause Behavior |
| --- | --- | --- | --- |
| `Segment.Process` (default) | `Update` | `_Process(delta)` | Freezes while `SceneTree.Paused` is `true` |
| `Segment.ProcessIgnorePause` | `Update` (`ignorePause: true`) | `_Process(delta)` | Keeps running while `SceneTree.Paused` is `true` (ideal for pause menus / UI) |
| `Segment.PhysicsProcess` | `FixedUpdate` | `_PhysicsProcess(delta)` | Freezes while `SceneTree.Paused` is `true` |
| `Segment.DeferredProcess` | `Deferred` | Coalesced `CallDeferred` idle dispatch | Freezes while `SceneTree.Paused` is `true` |

::: info What `Segment.DeferredProcess` Guarantees
`Segment.DeferredProcess` corresponds to Godot's deferred idle dispatch (`CallDeferred`), **not** render completion. If you need to wait until the viewport has finished drawing a frame (for example before capturing a screenshot), use `RenderingServer.FramePostDraw` or `GodotAcceptance.CaptureAsync`.
:::

## Node-Owned Coroutines & Phase Switching

After a node enters the scene tree (`_Ready` or later), prefer `this.RunCoroutine(...)` over global `Timing.RunCoroutine(...)` so the coroutine cannot outlive its node:

```csharp
using System.Collections.Generic;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine.Instructions;
using GFramework.Godot.Coroutine;
using Godot;

public partial class AbilityRunner : Node2D
{
    private CoroutineHandle _castHandle;

    public override void _Ready()
    {
        // Bound to this node's Supervisor scope; exiting the scene tree cancels it automatically
        _castHandle = this.RunCoroutine(CastSequence(), Segment.Process, tag: "ability");
    }

    private IEnumerator<IYieldInstruction> CastSequence()
    {
        yield return new Delay(0.2);

        // Switch explicitly to physics before applying an impulse or checking physics state
        yield return new SwitchTo(CoroutineExecutionStage.FixedUpdate);
        ApplyPhysicsKnockback();

        // Switch back to regular frame updates
        yield return new SwitchTo(CoroutineExecutionStage.Update);
        PlayRecoveryFeedback();
    }

    public void InterruptCast() => Timing.KillCoroutine(_castHandle);

    private void ApplyPhysicsKnockback() { }
    private void PlayRecoveryFeedback() { }
}
```

### Additional Host & Ownership Helpers

- **Structured child tasks**: Call `this.RunCoroutine(ctx => ParentFlow(ctx), Segment.Process)` to spawn owned children via `ctx.RunChild(...)`, or create an isolated scope via `this.CreateCoroutineScope(CoroutineFailurePolicy.Supervisor)`.
- **Multi-node cancellation**: Wrap an iterator with `coroutine.CancelWith(nodeA, nodeB)` when a flow must cancel as soon as **any** participating node leaves `SceneTree` (even mid-wait).
- **Delayed one-shot actions**: Use `Timing.CallDelayed(seconds, action, cancelWith: this, Segment.Process)` for node-bound delayed callbacks, or `Timing.RunUiCoroutine(...)` for pause-immune UI flows.
- **Control & observation**: Use `Timing.PauseCoroutine(handle)`, `Timing.ResumeCoroutine(handle)`, `Timing.KillCoroutine(handle)`, `Timing.KillCoroutines(tag)`, `Timing.TryGetCoroutineSnapshot(handle, out var snapshot)`, and `await Timing.WaitForResultAsync(handle)` (acquire the task before host exit if you need the result after teardown).
- **Prewarming**: Call `Timing.Prewarm()` during host startup to mount the default `Timing` node eagerly before gameplay begins.
- **Pooled `ValueTask` frame & signal waits**: Await `Timing.WaitNextFrameAsync(segment, ct)`, `Timing.WaitFramesAsync(frames, segment, ct)`, and `Timing.DelayAsync(seconds, segment, realtime, ct)` on the main thread using pooled wait sources. Use `node.GetTreeExitCancellationToken()` for a cached tree-exit token cancelled on `TreeExiting` and disposed on `TreeExited`, and `await node.WaitForSignalAsync(signal, ct)` for one-shot signal awaiting with automatic disconnect on cancellation or tree exit.
- **Conditional deferred dispatch & `O(1)` counts**: `Timing._Process` caches `ProcessDeferred` as a `StringName` and invokes `CallDeferred` only when `CoroutineExecutionStage.Deferred` has active, timer, or async wait work; `ProcessCoroutines`, `PhysicsCoroutines`, and `DeferredCoroutines` query `O(1)` scheduler counters instead of allocating snapshots.

::: warning Main-Thread Control APIs
All `Timing` and `CoroutineNodeExtensions` control methods must be called on the Godot main thread. External `CancellationToken`s passed to `RunCoroutine` are safely drained on the host thread during tick updates.
:::

## Key APIs & Contracts

| Type / Member | Namespace | Threading | Ownership / Disposal |
| --- | --- | --- | --- |
| `Timing` | `GFramework.Godot.Coroutine` | Godot main thread (`ProcessMode.Always`) | Singleton auto-mounted under `SceneTree.Root`; `_ExitTree` disposes its scheduler and owned scopes. |
| `Segment` | `GFramework.Godot.Coroutine` | Value enum | Selects initial stage (`Process`, `ProcessIgnorePause`, `PhysicsProcess`, `DeferredProcess`). |
| `CoroutineNodeExtensions` | `GFramework.Godot.Coroutine` | Godot main thread | Binds coroutines/scopes to node lifetimes (`RunCoroutine`, `CreateCoroutineScope`, `CancelWith`). |
| `GodotCoroutineAsyncExtensions` | `GFramework.Godot.Coroutine` | Godot main thread | Provides cached node tree-exit tokens (`GetTreeExitCancellationToken`) and auto-disconnecting pooled one-shot signal awaiting (`WaitForSignalAsync`). |

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Compose Frame-Based Gameplay Tutorial", "description": "Walk through structured child tasks, SwitchTo phase transitions, and completion observation.", "href": "/tutorials/coroutine-tutorial", "badge": "Tutorial" },
  { "title": "Core Coroutine System", "description": "Explore built-in yield instructions, FailFast vs Supervisor scopes, and custom ITimeSource.", "href": "/core/coroutine", "badge": "Core" },
  { "title": "Pause the Godot Scene Tree", "description": "Coordinate Segment.Process vs Segment.ProcessIgnorePause with GodotPauseHandler.", "href": "/godot/pause", "badge": "Pause" }
]' />
