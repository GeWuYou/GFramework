---
title: "Shared State"
description: "Manage immutable state trees with unidirectional actions, pure reducers, middleware, batching, selectors, and optional undo/redo history."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["Store<TState>", "IStore<TState>", "IReadonlyStore<TState>", "StoreBuilder<TState>", "IReducer<TState, TAction>", "IStoreMiddleware<TState>", "StoreSelection<TState, TSelected>"]
difficulty: "intermediate"
---

# Shared State {#overview}

`Store<TState>` provides a centralized, unidirectional state container built on immutable snapshots, typed actions, and pure reducers. It sits above `BindableProperty<T>` as an optional layer for cross-module state trees that need deterministic mutation order, collapsed batch notifications, selective UI bindings, or undo/redo time travel.

## When to Use

Use `Store<TState>` when multiple systems or views share coordinated state that must change atomically and remain auditable. Keep simple, isolated UI fields on [Bindable Properties](./property.md).

| Scenario | Recommended Tool | Reason |
| --- | --- | --- |
| Single independent value (e.g., tooltip visibility) | `BindableProperty<T>` | Minimal boilerplate, direct field binding |
| Coupled fields updated together (e.g., HP, shield, status flags) | `Store<TState>` | Atomic immutable snapshot prevents half-updated views |
| Editor tools, undo/redo, or state debugging | `Store<TState>` (`WithHistoryCapacity`) | Built-in `Undo`, `Redo`, `TimeTravelTo`, and `IStoreDiagnostics<TState>` |
| Cross-cutting audit logging or dispatch metrics | `Store<TState>` (`UseMiddleware`) | Intercepts every action in a deterministic pipeline |

## Dispatch Pipeline

Every `Dispatch` passes through a serialized gate so concurrent callers never interleave partial transitions, while reads and subscriptions only acquire a short internal lock:

```mermaid
flowchart LR
    Action["Dispatch(action)"] --> Gate["Serial Dispatch Gate"]
    Gate --> MW["Middleware Chain (IStoreMiddleware)"]
    MW --> Red["Matched Reducers (IReducer)"]
    Red --> Cmp{"State Changed? (IEqualityComparer)"}
    Cmp -- "No" --> Done["Record Diagnostics Only"]
    Cmp -- "Yes" --> Commit["Commit Snapshot & History"]
    Commit --> Batch{"Inside RunInBatch?"}
    Batch -- "Yes" --> Defer["Defer Final Snapshot"]
    Batch -- "No" --> Notify["Notify Subscribers & StoreSelection"]
```

## Setup

Install `GeWuYou.GFramework.Core` (targets `net8.0`, `net9.0`, and `net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Minimal Working Example

Use `Store<TState>.CreateBuilder()` to configure reducers, optional history capacity, action matching, custom equality comparers, and middleware. Use `Select` or `ToBindableProperty` (from `GFramework.Core.Extensions`) so views observe only the slice they care about:

```csharp
using System;
using GFramework.Core.Abstractions.Property;
using GFramework.Core.Abstractions.StateManagement;
using GFramework.Core.Extensions;
using GFramework.Core.StateManagement;

public sealed record PlayerUiState(int Health, int Shield, bool IsDefeated);
public sealed record ApplyDamage(int Amount);
public sealed record RestoreShield(int Amount);

public static class SharedStateDemo
{
    public static void Run()
    {
        IStore<PlayerUiState> store = Store<PlayerUiState>.CreateBuilder()
            .WithHistoryCapacity(16)
            .WithActionMatching(StoreActionMatchingMode.ExactTypeOnly)
            .AddReducer<ApplyDamage>((state, action) =>
            {
                var absorbed = Math.Min(state.Shield, action.Amount);
                var remainingDamage = action.Amount - absorbed;
                var nextHealth = Math.Max(0, state.Health - remainingDamage);
                return state with
                {
                    Shield = state.Shield - absorbed,
                    Health = nextHealth,
                    IsDefeated = nextHealth == 0,
                };
            })
            .AddReducer<RestoreShield>((state, action) =>
                state with { Shield = state.Shield + action.Amount })
            .Build(new PlayerUiState(Health: 100, Shield: 20, IsDefeated: false));

        // Project a single slice into IReadonlyBindableProperty<T> for UI binding.
        IReadonlyBindableProperty<int> healthView = store.ToBindableProperty(s => s.Health);
        using var healthSub = healthView.RegisterWithInitValue(
            hp => Console.WriteLine($"HP: {hp}"));

        // Collapse multiple dispatches into one subscriber notification.
        store.RunInBatch(() =>
        {
            store.Dispatch(new RestoreShield(10));
            store.Dispatch(new ApplyDamage(45));
        }); // Notifies healthView once with HP: 85

        if (store.CanUndo)
        {
            store.Undo(); // Reverts to the prior history entry
        }
    }
}
```

For frequently read model properties backed by a concrete `Store<TState>`, use `store.GetOrCreateSelection("health", s => s.Health)` (or `GetOrCreateBindableProperty`) to reuse a cached `StoreSelection<TState, TSelected>` instance instead of allocating a new projection on every getter call.

## Key API & Contract

| API | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `Store<TState>` | `GFramework.Core.StateManagement` | Thread-safe store implementing `IStore<TState>` and `IStoreDiagnostics<TState>`. | Serializes `Dispatch` and history jumps on a dispatch gate; notifies listeners outside internal locks. |
| `Store<TState>.CreateBuilder()` | `GFramework.Core.StateManagement` | Returns `StoreBuilder<TState>` (`IStoreBuilder<TState>`) for composing comparers, history capacity, matching mode, reducers, and middleware. | Default matching mode is `StoreActionMatchingMode.ExactTypeOnly`; default history capacity is `0` (disabled). |
| `IReadonlyStore<out TState>` | `GFramework.Core.Abstractions.StateManagement` | Read-only state snapshot (`State`), `Subscribe`, `SubscribeWithInitValue`, and `UnSubscribe`. | Caller owns every `IDisposable` returned by `Subscribe*` and must dispose it on view teardown. |
| `RunInBatch(Action)` | `GFramework.Core.Abstractions.StateManagement` | Executes multiple dispatches/undo/redo steps immediately while collapsing notifications until the outermost batch exits. | Supports nested batches; observers receive only the final committed snapshot. |
| `Undo()` / `Redo()` / `TimeTravelTo(int)` / `ClearHistory()` | `GFramework.Core.Abstractions.StateManagement` | Navigates recorded snapshots when `historyCapacity > 0`. | Throws `InvalidOperationException` if history is disabled or no entry exists in the requested direction. |
| `StoreSelection<TState, TSelected>` | `GFramework.Core.StateManagement` | Projects a slice of `IReadonlyStore<TState>` as `IReadonlyBindableProperty<TSelected>`. | Lazily subscribes to the underlying store only while it has at least one active listener, and detaches when the last listener unregisters. |
| `RegisterReducerHandle` / `RegisterMiddleware` | `GFramework.Core.StateManagement` | Dynamically registers reducers or middleware with an `IDisposable` handle. | Unregistering during an in-flight `Dispatch` affects subsequent dispatches only. |
| `BridgeToEventBus` | `GFramework.Core.Extensions` | Optional compatibility bridge (`StoreEventBusExtensions`) publishing `StoreDispatchedEvent<TState>` and `StoreStateChangedEvent<TState>` to `IEventBus`. | Returns an `IDisposable` handle; dispose it to tear down the bridge cleanly. |

## Pitfalls & Best Practices

::: warning No Re-entrant Dispatches
Calling `Dispatch`, `Undo`, `Redo`, `TimeTravelTo`, or `ClearHistory` on the same `Store<TState>` from inside a reducer or middleware throws `InvalidOperationException`. Keep reducers pure and run asynchronous or follow-up workflows in application services after the current dispatch completes.
:::

::: warning Keep State Immutable
`Store<TState>` detects changes using `IEqualityComparer<TState>` (defaulting to `EqualityComparer<TState>.Default`). Mutating a reference object in place and returning the same reference causes the store to treat the state as unchanged and skip subscriber notifications. Prefer C# `record` types and `with` expressions (or immutable collections).
:::

::: warning Always Dispose Subscriptions
Every call to `Subscribe`, `SubscribeWithInitValue`, or `StoreSelection.Register*` holds a strong reference until disposed. Dispose subscriptions when views close, and marshal UI updates onto the engine thread if dispatches can occur off the main thread.
:::

::: tip Exact vs. Polymorphic Action Matching
By default, `StoreActionMatchingMode.ExactTypeOnly` matches only reducers registered for the action's concrete runtime type, keeping execution fast and predictable. Enable `StoreActionMatchingMode.IncludeAssignableTypes` only when you intentionally share base-class or interface reducers (exact type runs first, then nearest base class, then interfaces).
:::

## Related Topics

- [Bindable Properties](./property.md) — Lightweight observation for single independent fields.
- [General Extensions](./extensions.md) — `Select`, `ToBindableProperty`, and `BridgeToEventBus` helpers.
- [Events](./events.md) — Event bus publishing and subscription lifecycles.
