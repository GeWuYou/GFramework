---
title: "Bindable Properties"
description: "Observe single-field value changes with thread-safe subscriptions and deterministic IDisposable cleanup."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["BindableProperty<T>", "IBindableProperty<T>", "IReadonlyBindableProperty<T>", "BindablePropertyUnRegister<T>"]
difficulty: "beginner"
---

# Bindable Properties {#overview}

`BindableProperty<T>` wraps a single mutable value and notifies subscribers whenever the value changes according to an equality check. It is designed for lightweight, field-level observation between domain models and UI views without introducing a full action/reducer store.

## When to Use

Choose `BindableProperty<T>` for independent values that change directly (such as score, health, or selected tab). Choose [Shared State](./state-management.md) (`Store<TState>`) when multiple fields must transition atomically as a single immutable snapshot or require undo/redo history and middleware.

| Criterion | `BindableProperty<T>` | `Store<TState>` |
| --- | --- | --- |
| Scope | Single field or scalar value | Multi-field immutable state tree |
| Mutation model | Direct assignment (`Value = ...`) | Unidirectional `Dispatch(action)` + pure reducers |
| Atomic multi-field updates | Not built in (each property notifies separately) | Single snapshot update + `RunInBatch` collapsing |
| History / Undo / Redo | Not built in | Built-in bounded history buffer (`Undo`, `Redo`, `TimeTravelTo`) |
| Read-only view exposure | `IReadonlyBindableProperty<T>` | `IReadonlyStore<TState>` or `StoreSelection<TState, TSelected>` |

## Setup

Install `GeWuYou.GFramework.Core` (which transitively references `GeWuYou.GFramework.Core.Abstractions` and targets `net8.0`, `net9.0`, and `net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Minimal Working Example

Expose `IReadonlyBindableProperty<T>` to views or presentation layers while keeping the writable `BindableProperty<T>` inside the owning model or service:

```csharp
using System;
using GFramework.Core.Abstractions.Property;
using GFramework.Core.Property;

public sealed class ScoreModel
{
    private readonly BindableProperty<int> _score = new(0);

    public IReadonlyBindableProperty<int> Score => _score;

    public void AddPoints(int points)
    {
        if (points <= 0)
        {
            return;
        }

        _score.Value += points;
    }

    public void ResetSilently()
    {
        // Updates the stored value without notifying observers.
        _score.SetValueWithoutEvent(0);
    }
}

public static class ScoreDemo
{
    public static void Run()
    {
        var model = new ScoreModel();

        // RegisterWithInitValue immediately invokes the callback with the current value (0),
        // then subscribes to subsequent changes.
        using var subscription = model.Score.RegisterWithInitValue(
            value => Console.WriteLine($"Score: {value}"));

        model.AddPoints(10); // Prints "Score: 10"
        model.AddPoints(0);  // Unchanged; no notification
    } // Disposing subscription automatically unregisters the callback
}
```

Use `Register(Action<T>)` instead of `RegisterWithInitValue(Action<T>)` when you only want to observe future changes and skip the initial replay.

## Key API & Contract

| API | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `BindableProperty<T>(T defaultValue = default!, ILogger? observerLogger = null)` | `GFramework.Core.Property` | Thread-safe observable value container implementing `IBindableProperty<T>`. | Internal lock protects reads, writes, and delegate list mutations; notifications run outside the lock on the writer's thread. |
| `Value` | `GFramework.Core.Property` | Reads or updates the value. Skips notification if the new value equals the current value. | Observer exceptions are isolated and logged to `observerLogger` (if supplied) so one failing observer does not block others. |
| `SetValueWithoutEvent(T newValue)` | `GFramework.Core.Abstractions.Property` | Replaces the underlying value without invoking subscribers. | Thread-safe; useful during deserialization or silent resets. |
| `Register(Action<T>)` / `RegisterWithInitValue(Action<T>)` | `GFramework.Core.Abstractions.Property` | Registers a change callback and returns an `IDisposable` (`BindablePropertyUnRegister<T>`). | Caller owns the returned `IDisposable` and must dispose it (or call `UnRegister`) when the subscriber's lifetime ends. |
| `IReadonlyBindableProperty<out T>` | `GFramework.Core.Abstractions.Property` | Covariant read-only view implementing `IEvent` for views and queries. | Prevents consumers from mutating state directly. |
| `WithComparer(...)` | `GFramework.Core.Property` | Configures an instance-scoped equality predicate used to suppress redundant notifications (defaults to `EqualityComparer<T>.Default`). | Stored per `BindableProperty<T>` instance; mutating it does not affect other instances of the same type `T`. |
| `BindableProperty<T>.Comparer` *(Obsolete)* | `GFramework.Core.Property` | Legacy static fallback equality predicate per closed type `T` used only when an instance has not called `WithComparer(...)`. | Stored as a static property per closed type `T`; marked `[Obsolete]` — prefer instance-level `WithComparer(...)`. |

## Pitfalls & Best Practices

::: warning Dispose Every Subscription
Failing to dispose the `IDisposable` returned by `Register` or `RegisterWithInitValue` keeps a strong reference from the property to the subscriber delegate (and any captured view or node), causing memory leaks and stale callbacks after a view closes. Store subscriptions in the view's lifecycle scope and dispose them on exit.
:::

::: warning Thread Affinity for Native UI
Callbacks execute synchronously on the thread that assigns `Value`. If a background worker updates a `BindableProperty<T>` observed by a UI control (for example, a Godot `Node`), marshal the UI update onto the engine's main thread or ensure mutations happen on the engine thread.
:::

::: warning Instance vs. Obsolete Static Comparer
Use `WithComparer(...)` to configure custom equality per `BindableProperty<T>` instance — it only affects that instance and does not leak to other properties of the same type `T`. The legacy static `BindableProperty<T>.Comparer` property is marked `[Obsolete]` and retained only as a fallback for instances without an instance comparer; avoid mutating it for primitive types like `int` or `string` in shared libraries.
:::

::: tip Prefer Read-Only Interfaces at Boundaries
Keep `BindableProperty<T>` private inside models and expose `IReadonlyBindableProperty<T>` publicly. This enforces clear write ownership while letting views bind cleanly.
:::

## Related Topics

- [Shared State](./state-management.md) — Manage multi-field immutable snapshots with actions, reducers, batching, and selectors.
- [Events](./events.md) — Publish decoupled domain notifications across systems.
- [General Extensions](./extensions.md) — Project `IReadonlyStore<TState>` slices into `IReadonlyBindableProperty<T>` via `ToBindableProperty`.
