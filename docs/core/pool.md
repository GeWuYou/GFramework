---
title: "Object Pools"
description: "Reuse high-churn reference objects with v4.0 generic ObjectPool<T> and zero-allocation PooledObject<T> scopes, thread-safe vs single-threaded modes, duplicate-return protection, StringBuilderPool.RentScoped, and keyed pools—while avoiding over-pooling pitfalls."
doc_type: "manual"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["ObjectPool<T>", "PooledObject<T>", "StringBuilderPool", "AbstractObjectPoolSystem<TKey, TObject>", "IObjectPoolSystem<TKey, TObject>", "IPoolableObject", "PoolStatistics"]
difficulty: "beginner"
---

# Object Pools {#overview}

In bullet-hell shooters, action RPG damage popups, or dense particle bursts, allocating and discarding thousands of buffer-backed reference objects every second eventually pushes Gen0/Gen1 GC into visible frame hitches. Yet pooling everything blindly backfires just as fast: over-pooling tiny short-lived objects rarely speeds anything up, and invites nasty bugs like stale fields leaking between enemies or returning the same instance twice and handing it to two callers at once.

`GFramework.Core.Pool` provides three focused pooling primitives: the v4.0 generic **`ObjectPool<T>`** (paired with zero-allocation **`PooledObject<T>`** `using` scopes), **`StringBuilderPool`** for hot-path string formatting, and **`AbstractObjectPoolSystem<TKey, TObject>`** for keyed pools. Every pool tracks active rentals strictly by reference identity so duplicate returns and foreign instances fail fast during development.

## When to Use vs When Not to Use {#when-to-use}

Always profile before adding a pool:

- **Pool these objects:**
  - **Objects with expensive construction or internal backing buffers**: `List<T>`, `Dictionary<TKey, TValue>`, `StringBuilder`, pathfinding workspaces, network packet buffers, or multi-collection projectile contexts.
  - **High-churn hot paths** (hundreds to thousands of rentals per second) where profiling (`dotnet-trace` or allocation counters) confirms measurable GC pressure.
- **Do NOT pool these objects (anti-pattern!):**
  - **Tiny short-lived objects** (small DTOs, 2–3 field event payloads, infrequent UI click records): .NET's bump-pointer Gen0 allocator takes only a few CPU instructions and beats pool locking, active-set tracking, field reset logic, and Gen2 promotion overhead.
  - **Value types (`struct` / `readonly record struct`)**: already stack-allocated or stored inline; they never belong in a reference object pool.
  - **Shared read-only assets** (textures, audio banks, config blobs): multiple consumers share them concurrently, so use reference-counted [Resource Leases](./resource.md) instead.

| Tool | Best Fit | Threading Model |
| --- | --- | --- |
| `ObjectPool<T>` + `PooledObject<T>` | Any reference type (no `IPoolableObject` required), with capacity cap, `onGet`/`onRelease`/`onDestroy` hooks, and `using` auto-return | Configurable: thread-safe (default `threadSafe: true`, callbacks run outside lock) or lock-free single-threaded (`threadSafe: false`) |
| `StringBuilderPool` | High-frequency combat logs, HUD strings, and formatting | Thread-safe (retains up to `64` builders, drops capacities above `4096`) |
| `AbstractObjectPoolSystem<TKey, TObject>` | Keyed business objects implementing `IPoolableObject` | Single owning thread (or explicit host synchronization) |
| `ArrayPool<T>.Shared.GetScoped(...)` | Temporary typed array buffers (see [Extensions](./extensions.md)) | Thread-safe |

## Installation {#install}

Install `GeWuYou.GFramework.Core` (`net8.0`, `net9.0`, `net10.0`):

```bash
dotnet add package GeWuYou.GFramework.Core
```

## Generic Pooling: `ObjectPool<T>` and `PooledObject<T>` {#generic-pool}

New in v4.0, `ObjectPool<T>` pools any reference type (`List<int>`, `HashSet<Entity>`, scratch buffers) without requiring base classes or interface implementations.

Pairing it with the readonly value-type scope `PooledObject<T>` (via `GetScoped()` or `Get(out var value)`) keeps the borrow–return cycle **zero-allocation on the managed heap** and guarantees `onRelease` cleanup runs automatically when exiting the `using` block:

```csharp
using System;
using System.Collections.Generic;
using GFramework.Core.Pool;

using var hitListPool = new ObjectPool<List<int>>(
    createFunc: () => new List<int>(capacity: 32),
    onRelease: static list => list.Clear(),
    maxCapacity: 16,
    threadSafe: false); // Disable locking when confined to the main simulation thread

hitListPool.Prewarm(4);

// Style 1: GetScoped() — access the borrowed instance through lease.Value
using (var lease = hitListPool.GetScoped())
{
    lease.Value.Add(101);
    lease.Value.Add(202);
    Console.WriteLine($"Hits collected: {lease.Value.Count}");
} // Automatically invokes onRelease and returns to pool

// Style 2: Get(out var scratch) — bind the borrowed variable directly
using (hitListPool.Get(out var scratch))
{
    scratch.Add(303);
    Console.WriteLine($"Second pass: {scratch.Count}");
}
```

### Thread-Safe vs Single-Threaded Modes

- **`threadSafe: true` (default)**: Built for background jobs, networking threads, or shared worker buffers. The internal lock wraps only the brief stack/tracking updates—**`createFunc`, `onGet`, `onRelease`, and `onDestroy` all run outside the lock**, eliminating re-entrant deadlocks.
- **`threadSafe: false`**: Skips locking completely for single-threaded hot loops (such as a per-frame main-thread collision scratch list). Callers must guarantee single-threaded access.

### Duplicate-Return and Foreign-Object Protection

`ObjectPool<T>` tracks both active rentals and inactive pooled instances by reference identity (`ReferenceEqualityComparer.Instance`):

- Returning the same instance twice, returning an object never borrowed from this pool, or returning an instance that was already retired due to capacity or disposal throws **`InvalidOperationException`** immediately instead of corrupting the idle stack.
- If `onRelease` throws, the object stays checked out as an active rental rather than entering the idle stack in a half-reset state; if `onGet` throws, the instance is retired cleanly via `onDestroy` with no phantom active count.

## Hot-Path String Formatting: `StringBuilderPool` {#string-builder-pool}

Avoid repeated `char[]` buffer allocations when building combat logs, HUD banners, or debug overlays:

```csharp
using System;
using GFramework.Core.Pool;

// 1. Hot-path choice: RentScoped() returns readonly struct RentScope (zero heap allocation)
using (var hotSb = StringBuilderPool.RentScoped(capacity: 128))
{
    hotSb.Value.Append("Wave ").Append(3).Append(" cleared!");
    Console.WriteLine(hotSb.Value.ToString());
}

// 2. When passing across scopes or guarding aliased disposal: GetScoped() returns ScopedStringBuilder
using (var safeSb = StringBuilderPool.GetScoped())
{
    safeSb.Value.Append("Combat log entry");
    Console.WriteLine(safeSb.Value.ToString());
}
```

When a returned builder's `Capacity` exceeds `4096`—or the pool already retains `64` builders—`StringBuilderPool.Return` drops it for GC collection so one giant log line never pins megabytes forever.

::: warning Never copy value-type scope structs
Both `PooledObject<T>` and `StringBuilderPool.RentScope` are readonly `struct`s meant strictly for local `using var lease = ...;` blocks. **Do not** copy them into another variable or pass them by value where both copies might call `Dispose()`. For cross-scope handles, use `StringBuilderPool.GetScoped()` or manage explicit `Get()` / `Release(item)` pairs on `ObjectPool<T>`.
:::

## Keyed Pools: `AbstractObjectPoolSystem<TKey, TObject>` {#keyed-pool}

When you need separate idle stacks per key (such as `"arrow"`, `"fireball"`, `"ice_shard"`) and want pooled classes to own their lifecycle hooks via `IPoolableObject`, subclass `AbstractObjectPoolSystem<TKey, TObject>`:

```csharp
using System;
using GFramework.Core.Abstractions.Pool;
using GFramework.Core.Pool;

public sealed class Projectile(string kind) : IPoolableObject
{
    public string Kind { get; } = kind;
    public int Speed { get; set; }
    public bool IsActive { get; private set; }

    public void OnAcquire() => IsActive = true;

    public void OnRelease()
    {
        IsActive = false;
        Speed = 0;
    }

    public void OnPoolDestroy() => IsActive = false;
}

public sealed class ProjectilePool : AbstractObjectPoolSystem<string, Projectile>
{
    protected override Projectile Create(string key) => new(key);
}

public static class KeyedPoolDemo
{
    public static void Run()
    {
        var pool = new ProjectilePool();
        pool.Initialize();
        pool.SetMaxCapacity("arrow", maxCapacity: 32);
        pool.Prewarm("arrow", count: 8);

        Projectile arrow = pool.Acquire("arrow");
        arrow.Speed = 120;

        // Return exactly once using the same key that acquired it.
        pool.Release("arrow", arrow);

        PoolStatistics stats = pool.GetStatistics("arrow");
        Console.WriteLine($"Available: {stats.AvailableCount}, Active: {stats.ActiveCount}, Created: {stats.TotalCreated}");

        pool.Destroy();
    }
}
```

## Borrowing Rules and Exception Safety {#ownership}

Both `ObjectPool<T>` and `AbstractObjectPoolSystem<TKey, TObject>` enforce consistent ownership guarantees:

- **Relinquish ownership on release**: Once `Release` returns (or `PooledObject<T>` exits `using`), the next `Get` / `Acquire` can immediately hand that exact instance to another caller. Never touch an instance after returning it.
- **Wrong-key & duplicate-return checks**: `AbstractObjectPoolSystem` verifies both reference identity and the originating key, throwing `InvalidOperationException` on wrong-key or duplicate returns.
- **Capacity caps and retirement**: Returning an instance when the idle stack is already at `maxCapacity` (`0` = unbounded) invokes `onDestroy` / `OnPoolDestroy()` immediately instead of pushing it back.
- **`Clear()` and `Dispose()` / `Destroy()` scope**: Destroys every currently **idle** instance and clears the idle stack while preserving active-rental tracking so late returns are cleanly retired rather than re-pooled.

## Key API and Contracts {#api-reference}

| API | Namespace | Responsibility | Threading & Ownership Contract |
| --- | --- | --- | --- |
| `ObjectPool<T>` / `PooledObject<T>` | `GFramework.Core.Pool` | Generic pool (`Get`, `Get(out T)`, `GetScoped`, `Release`, `Prewarm`, `Clear`, `GetStatistics`, `Dispose`) | `threadSafe` defaults to `true` (callbacks run outside lock); rejects duplicate/foreign returns; `PooledObject<T>` is a zero-alloc readonly struct |
| `StringBuilderPool` | `GFramework.Core.Pool` | `Rent`, `Return`, zero-alloc `RentScoped` (`RentScope`), and reference-wrapped `GetScoped` (`ScopedStringBuilder`) | Thread-safe; caps retained count at `64` and retained capacity at `4096` |
| `AbstractObjectPoolSystem<TKey, TObject>` | `GFramework.Core.Pool` | Keyed `IObjectPoolSystem<TKey, TObject>` + `ILifecycle` base class | Single owning thread; `Create(TKey)` must return a fresh unpooled instance |
| `IPoolableObject` | `GFramework.Core.Abstractions.Pool` | `OnAcquire()`, `OnRelease()`, and `OnPoolDestroy()` lifecycle hooks | `OnRelease()` must reset all mutable fields for safe reuse |
| `PoolStatistics` | `GFramework.Core.Abstractions.Pool` | Snapshot of `AvailableCount`, `ActiveCount`, `MaxCapacity`, `TotalCreated`, `TotalAcquired`, `TotalReleased`, `TotalDestroyed` | Reflects point-in-time pool telemetry |

## Common Pitfalls {#pitfalls}

::: warning Touching an object after release causes cross-entity "ghost corruption"
If any field still holds a reference to a released projectile or `List<int>` and mutates it, the next entity borrowing that instance inherits corrupted state. Null out local fields immediately on release, or keep lifetimes tightly scoped inside `using var lease = pool.GetScoped();`.
:::

::: warning Don't pool tiny 10-byte short-lived objects
Unless profiling shows a real GC allocation spike, allocating tiny short-lived objects with `new` is faster, simpler, and far less bug-prone than pooling them. Reserve pools for buffer-backed, expensive-to-construct, or multi-thousand-per-second hot objects.
:::

::: warning `createFunc` / `Create(TKey)` must always construct a brand-new instance
Returning an instance that is already pooled or actively borrowed throws `InvalidOperationException` immediately.
:::

::: tip Pooling Godot nodes and packed scenes?
For `Node` instances that attach to and detach from the Godot scene tree, see [Godot Node Pools](../godot/pool.md).
:::

## Next Steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Godot Node Pools","description":"Engine-specific pooling for Godot nodes and PackedScene instances.","href":"/godot/pool.html","badge":"Godot"},
  {"title":"Resource Leases","description":"Use reference-counted ResourceManager handles for shared read-only assets.","href":"/core/resource.html","badge":"Resources"},
  {"title":"Extensions","description":"Reuse temporary typed arrays with ArrayPool<T>.Shared.GetScoped.","href":"/core/extensions.html","badge":"Performance"},
  {"title":"Runtime Performance Boundaries","description":"Review allocation budgets and benchmark verification across core hot paths.","href":"/core/runtime-performance.html","badge":"Performance"}
]' />
