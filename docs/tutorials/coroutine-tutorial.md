---
title: "Compose Frame-Based Gameplay"
description: "Drive CoroutineScheduler across Update, FixedUpdate, and Deferred phases, spawn structured child flows, and observe completion or cancellation."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Godot"]
host: ".NET 8 / 9 / 10 (Host-agnostic) & Godot 4.8 .NET"
key_apis: ["CoroutineScheduler", "CoroutineExecutionStage", "CoroutineContext", "CoroutineHandle", "SwitchTo", "Delay", "WaitOneFrame", "WaitForResultAsync"]
difficulty: "intermediate"
---

# Compose Frame-Based Gameplay {#overview}

Multi-step gameplay flows — casting an ability with windup, spawning an effect on a deferred tick, applying physics knockback on `FixedUpdate`, and cancelling cleanly if interrupted — quickly become tangled state flags when written inside `Update()`. GFramework's structured `CoroutineScheduler` lets you express cross-frame flows as readable C# iterators with explicit phase switching, parent-child ownership, and observable outcomes.

## Prerequisites & Goal

- **Prerequisites**: .NET 8 / 9 / 10 SDK (for `Samples/CoroutinePerformance`), or Godot 4.8 .NET when integrating with `Timing`.
- **Goal**: Drive a multi-phase `CoroutineScheduler`, compose a parent flow with two owned concurrent children that switch phases via `SwitchTo`, and cancel/observe completion deterministically.

```mermaid
flowchart TD
    Parent["PlaySkill(CoroutineContext) (Parent - FailFast)"] --> Child1["PlayEffect(): Delay(0.1s) -> SwitchTo(Deferred)"]
    Parent --> Child2["ApplyDamage(): SwitchTo(FixedUpdate) -> WaitOneFrame()"]
    Child1 --> Join["Parent Result Available Only After Both Children Complete"]
    Child2 --> Join
```

## Drive the scheduler {#host}

Declare the exact `CoroutineExecutionStage` set that your host will pump (`Update`, `FixedUpdate`, `Deferred`). Each tick passes that stage's scaled delta, real (unscaled) delta, and current pause flag. Dispose the scheduler during host shutdown before releasing engine objects:

<<< ../../Samples/CoroutinePerformance/CoroutineExamples.cs#Host{csharp}

## Start a flow {#flow}

Passing a `Func<CoroutineContext, IEnumerator<IYieldInstruction>>` factory gives the flow structured concurrency:
- `context.RunChild(...)` attaches `PlayEffect()` and `ApplyDamage()` to the parent's lifetime.
- Even though `PlaySkill` immediately reaches `yield break`, **the parent handle does not complete until every owned child finishes**.
- Under the default `FailFast` policy, if one child throws an unhandled exception, sibling children cancel automatically and the fault surfaces on the parent's `CoroutineResult`.
- `yield return new SwitchTo(CoroutineExecutionStage.FixedUpdate)` moves a coroutine onto the physics tick and keeps it there for subsequent ordinary waits (`WaitOneFrame`, `Delay`).

<<< ../../Samples/CoroutinePerformance/CoroutineExamples.cs#Flow{csharp}

## Observe completion {#completion}

Always call `WaitForResultAsync(handle)` **before** cancelling or letting the flow terminate so bounded terminal-result history cannot evict the outcome before you read it:

<<< ../../Samples/CoroutinePerformance/CoroutineExamples.cs#Observe{csharp}

::: tip Using Coroutines Inside Godot
In a Godot project, you do not need to pump `CoroutineScheduler` manually — `Timing` drives `Update`, `FixedUpdate`, and `Deferred` from `_Process`, `_PhysicsProcess`, and `CallDeferred`, and `this.RunCoroutine(...)` automatically binds your flow to the owning `Node`'s lifetime. See [Run coroutines in Godot](../godot/coroutine.md).
:::

## Verification

Compile the sample project from the repository root to verify all included snippets build cleanly:

```bash
dotnet build Samples/CoroutinePerformance/CoroutinePerformance.csproj -c Release
```

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Run Coroutines in Godot", "description": "Use Timing, Segment, and node.RunCoroutine() in Godot 4.8 .NET.", "href": "/godot/coroutine", "badge": "Godot" },
  { "title": "Core Coroutine System", "description": "Reference all yield instructions, CoroutineScope policies, and snapshots.", "href": "/core/coroutine", "badge": "Core" }
]' />
