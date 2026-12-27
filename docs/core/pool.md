---
title: "Object Pools"
description: "Reuse resettable reference objects by key with strict borrow tracking, bounded capacities, and StringBuilder pooling."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["ObjectPool<T>", "PooledObject<T>", "AbstractObjectPoolSystem<TKey, TObject>", "IObjectPoolSystem<TKey, TObject>", "IPoolableObject", "PoolStatistics", "StringBuilderPool"]
difficulty: "beginner"
---

# Object Pools {#overview}

`AbstractObjectPoolSystem<TKey, TObject>` manages keyed object pools for reusable reference types implementing `IPoolableObject`. Every borrowed instance is tracked by reference identity (`ReferenceEqualityComparer.Instance`) together with its original key so double returns, wrong-key returns, or foreign objects can never corrupt the idle stack.

## When to Use

Use keyed object pools when profiling shows measurable GC pressure or construction cost from frequently spawned and recycled objects (such as projectiles, damage popups, or transient combat effects). For temporary text assembly, use `StringBuilderPool`; for temporary arrays, use `ArrayPool<T>.Shared.GetScoped(...)` from [General Extensions](./extensions.md); for shared immutable assets, use [Resource Leases](./resource.md).

| Tool | Best For | Threading Model |
| --- | --- | --- |
| `ObjectPool<T>` & `PooledObject<T>` | Standalone generic object pooling for any reference type (no `IPoolableObject` requirement), with capacity cap and zero-alloc `using` rent scope | Configurable: thread-safe (`threadSafe: true`, default) or lock-free single-threaded (`threadSafe: false`) |
| `AbstractObjectPoolSystem<TKey, TObject>` | Keyed gameplay objects implementing `IPoolableObject` | Single owner thread (or externally synchronized by host) |
| `StringBuilderPool` | Short-lived string formatting without repeated buffer allocations | Thread-safe (`ConcurrentBag<StringBuilder>`, max retained capacity `4096`, max retained count `64`) |
| `ArrayPoolExtensions.GetScoped` | Temporary typed buffers (`ref struct ScopedArray<T>`) | Thread-safe via `ArrayPool<T>.Shared` |

## Setup

Install `GeWuYou.GFramework.Core` (targets `net8.0`, `net9.0`, and `net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Minimal Working Example

Implement `IPoolableObject` to prepare borrowed state in `OnAcquire`, clean mutable state in `OnRelease`, and dispose final resources in `OnPoolDestroy`. Derive from `AbstractObjectPoolSystem<TKey, TObject>` and override `Create(TKey)`:

```csharp
using System;
using GFramework.Core.Abstractions.Pool;
using GFramework.Core.Pool;

public sealed class Projectile(string kind) : IPoolableObject
{
    public string Kind { get; } = kind;
    public int Speed { get; set; }
    public bool IsActive { get; private set; }

    public void OnAcquire()
    {
        IsActive = true;
    }

    public void OnRelease()
    {
        IsActive = false;
        Speed = 0;
    }

    public void OnPoolDestroy()
    {
        IsActive = false;
    }
}

public sealed class ProjectilePool : AbstractObjectPoolSystem<string, Projectile>
{
    protected override Projectile Create(string key) => new(key);
}

public static class PoolDemo
{
    public static void Run()
    {
        var pool = new ProjectilePool();
        pool.Initialize();
        pool.SetMaxCapacity("arrow", maxCapacity: 32);
        pool.Prewarm("arrow", count: 8);

        Projectile arrow = pool.Acquire("arrow");
        arrow.Speed = 120;

        // Return the object once using the exact key it was acquired with.
        pool.Release("arrow", arrow);

        PoolStatistics stats = pool.GetStatistics("arrow");
        Console.WriteLine($"Available: {stats.AvailableCount}, Active: {stats.ActiveCount}, Created: {stats.TotalCreated}");

        // Zero-allocation value-type scope for hot paths (do not copy or double-dispose RentScope).
        using var hotSb = StringBuilderPool.RentScoped();
        hotSb.Value.Append("Shot ").Append(arrow.Kind);
        Console.WriteLine(hotSb.Value.ToString());

        // Reference-type scope when an alias-safe disposable handle is needed across boundaries.
        using var sb = StringBuilderPool.GetScoped();
        sb.Value.Append("Done ").Append(arrow.Kind);
        Console.WriteLine(sb.Value.ToString());

        pool.Destroy();
    }
}
```

### Generic `ObjectPool<T>` and `PooledObject<T>`

When you want to pool any reference type (such as `List<T>`, reusable buffers, or custom state objects) without subclassing `AbstractObjectPoolSystem` or implementing `IPoolableObject`, use `ObjectPool<T>` together with the value-type `PooledObject<T>` rent scope:

```csharp
using System.Collections.Generic;
using GFramework.Core.Pool;

using var listPool = new ObjectPool<List<int>>(
    createFunc: () => new List<int>(capacity: 16),
    onRelease: static list => list.Clear(),
    maxCapacity: 32,
    threadSafe: true);

using (var scope = listPool.Get(out var scratch))
{
    scratch.Add(10);
    scratch.Add(20);
} // Automatically returned and cleared on scope exit.
```

## Borrowing Rules {#ownership}

- **Exact reference and key tracking**: `Release(key, obj)` checks `_borrowed` using reference equality and verifies `key` matches the key used in `Acquire(key)`. Returning an unborrowed object, returning twice, or returning under a different key throws `InvalidOperationException` without modifying pool state or invoking `OnRelease`.
- **Single owner thread**: `AbstractObjectPoolSystem<TKey, TObject>` does not take internal locks. Perform `Acquire`, `Release`, `Prewarm`, `Clear`, and `Destroy` on one owner thread (such as the engine main thread), or synchronize access in the host.
- **Exception safety on `OnAcquire`**: If `OnAcquire()` throws, the pool decrements `ActiveCount`, calls `OnPoolDestroy()` to retire the broken instance (aggregating errors into `AggregateException` if cleanup also throws), and rethrows—never leaving a phantom borrow.
- **Exception safety on `OnRelease`**: If `OnRelease()` throws, the instance is **not** pushed back to the idle stack; it remains recorded as borrowed so the caller can fix the state and retry returning it.
- **`Clear()` and `Destroy()` scope**: `Clear()` (also invoked by `Destroy()`) calls `OnPoolDestroy()` on every currently **idle** instance and clears idle stacks, while keeping tracking records for still-outstanding borrows so late returns are still validated against their original keys.
- **Capacity capping**: `SetMaxCapacity(key, maxCapacity)` caps retained idle instances (`0` means unlimited). When a returned instance exceeds `MaxCapacity`, `OnPoolDestroy()` is invoked immediately instead of pushing it onto the stack.

## Key API & Contract

| API | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `ObjectPool<T>` / `PooledObject<T>` | `GFramework.Core.Pool` | Generic object pool with `Get()`, `Get(out T)`, `GetScoped()`, `Release(T)`, `Prewarm(int)`, `Clear()`, `GetStatistics()`, `Dispose()`, optional `onGet`/`onRelease`/`onDestroy`, and `maxCapacity`. | Configurable `threadSafe` (`true` by default; callbacks execute outside internal locks to prevent reentrant deadlocks). Rejects double releases with `InvalidOperationException`. |
| `IPoolableObject` | `GFramework.Core.Abstractions.Pool` | Lifecycle hooks: `OnAcquire()`, `OnRelease()`, `OnPoolDestroy()`. | Must leave the object clean and reusable after `OnRelease()`. |
| `AbstractObjectPoolSystem<TKey, TObject>` | `GFramework.Core.Pool` | Base class implementing `IObjectPoolSystem<TKey, TObject>` and `ILifecycle`. | Not thread-safe; single owner thread required. `Create(TKey)` must return a fresh unborrowed instance. |
| `Acquire(key)` / `Release(key, obj)` | `GFramework.Core.Abstractions.Pool` | Borrows or returns one instance for `key`. | Strictly one return per borrow with the original key. |
| `Prewarm(key, count)` / `SetMaxCapacity(key, maxCapacity)` | `GFramework.Core.Abstractions.Pool` | Pre-allocates idle instances (`Create` -> `OnRelease` -> push) or sets max idle retention. | Base prewarming and capacity on measured construction cost. |
| `GetStatistics(key)` / `GetPoolSize(key)` / `GetActiveCount(key)` | `GFramework.Core.Abstractions.Pool` | Reports `AvailableCount`, `ActiveCount`, `MaxCapacity`, `TotalCreated`, `TotalAcquired`, `TotalReleased`, `TotalDestroyed`. | Read on the owner thread. |
| `StringBuilderPool` | `GFramework.Core.Pool` | `Rent(capacity)`, `Return(builder)`, zero-allocation `RentScoped(capacity)` (`readonly struct RentScope`), and `GetScoped(capacity)` (`ScopedStringBuilder`). | Thread-safe pool; caps retained builders at `64` and drops buffers larger than `4096` chars. Never copy `RentScope` or dispose a copied value; use `GetScoped` if you need an alias-safe handle. |

## Pitfalls & Best Practices

::: warning Never Use an Object After Returning It
Once `Release(key, obj)` succeeds, another caller may receive the exact same reference from `Acquire(key)`. Clear references to returned instances immediately to avoid subtle cross-entity aliasing bugs.
:::

::: warning Never Reuse an Existing Reference Inside `Create(TKey)`
`Create(TKey)` must return a newly constructed instance that is not currently borrowed. Returning an already-borrowed instance throws `InvalidOperationException`.
:::

::: tip Engine Node Pools
For Godot scenes and `Node` instances that require scene-tree attachment/detachment, see [Godot Node Pools](../godot/pool.md).
:::

## Related Topics

- [Godot Node Pools](../godot/pool.md) — Engine-specific pooling for Godot nodes and packed scenes.
- [Resource Leases](./resource.md) — Reference-counted sharing for loaded immutable assets.
- [General Extensions](./extensions.md) — `ArrayPool<T>.Shared.GetScoped` for temporary arrays.
