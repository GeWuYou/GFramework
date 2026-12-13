---
title: "Reuse Godot Nodes"
description: "Borrow, reset, prewarm, and return PackedScene nodes on the Godot main thread using AbstractNodePoolSystem and IPoolableNode."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["AbstractNodePoolSystem<TKey, TNode>", "IPoolableNode", "IPoolableObject", "IObjectPoolSystem<TKey, TObject>"]
difficulty: "intermediate"
---

# Reuse Godot Nodes {#overview}

Instantiating and freeing high-frequency `PackedScene` objects (projectiles, particles, damage popups, enemies) every few frames can create frame spikes. `GFramework.Godot.Pool.AbstractNodePoolSystem<TKey, TNode>` builds on Core's reference-tracked `AbstractObjectPoolSystem<TKey, TObject>` so you can borrow, reset, and return Godot `Node` instances by key on the main thread.

## Create a node pool {#setup}

1. Implement `IPoolableNode` on your pooled `Node` script (`OnAcquire`, `OnRelease`, `OnPoolDestroy`, and `AsNode`).
2. Derive a pool from `AbstractNodePoolSystem<TKey, TNode>` and override `LoadScene(TKey key)` to return the `PackedScene` for each key. `AbstractNodePoolSystem` overrides `Create(key)` to call `LoadScene(key).Instantiate<TNode>()`.

```csharp
using System.Collections.Generic;
using GFramework.Godot.Pool;
using Godot;

public partial class ProjectileNode : Area2D, IPoolableNode
{
    public Vector2 Velocity { get; set; }

    public Node AsNode() => this;

    public void OnAcquire()
    {
        Visible = true;
        SetProcess(true);
        SetPhysicsProcess(true);
    }

    public void OnRelease()
    {
        Velocity = Vector2.Zero;
        Visible = false;
        SetProcess(false);
        SetPhysicsProcess(false);
        GetParent()?.RemoveChild(this);
    }

    public void OnPoolDestroy()
    {
        if (GodotObject.IsInstanceValid(this) && !IsQueuedForDeletion())
        {
            QueueFree();
        }
    }
}

public sealed class ProjectilePool(IReadOnlyDictionary<string, PackedScene> scenes)
    : AbstractNodePoolSystem<string, ProjectileNode>
{
    protected override PackedScene LoadScene(string key) => scenes[key];
}
```

Use prewarming during a loading phase (`Prewarm(key, count)`) when you want instantiation cost paid up front instead of on the first combat frame.

## Manage borrowed nodes {#ownership}

- **Main-thread affinity**: Perform `Acquire(key)`, `Release(key, node)`, `Prewarm(...)`, `Clear()`, and all node callbacks strictly on the Godot main thread.
- **Exact-once return by original key**: `AbstractObjectPoolSystem` tracks outstanding borrows by reference identity. Returning a node twice, returning an unborrowed node, or returning it under a different key throws `InvalidOperationException`.
- **Clean reset on release**: Clear velocities, timers, transient signal/event subscriptions, and collision state inside `OnRelease()` so reused nodes never leak state from previous spawns.
- **Safe shutdown order**: Stop spawning first, return every active node to the pool, and then call `Clear()` / `Destroy()` (which invokes `OnPoolDestroy()` on idle pooled instances; active unreturned nodes are not destroyed automatically by `Clear()`).

::: tip Measure Before Pooling Everything
Pooling trades allocation spikes for retained memory and reset discipline. Profile frame time, GC allocations, and retained node count in Godot's Profiler before pooling low-frequency objects.
:::

## Key APIs & Contracts

| Type / Member | Namespace | Threading | Responsibility |
| --- | --- | --- | --- |
| `AbstractNodePoolSystem<TKey, TNode>` | `GFramework.Godot.Pool` | Godot main thread | Instantiates `PackedScene` via `LoadScene(key)` and manages keyed node pools. |
| `IPoolableNode` | `GFramework.Godot.Pool` | Godot main thread | Extends `IPoolableObject` (`OnAcquire`, `OnRelease`, `OnPoolDestroy`) with `AsNode()`. |

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Core Object Pool", "description": "Inspect Prewarm, pool capacity limits, and diagnostic counters in AbstractObjectPoolSystem.", "href": "/core/pool", "badge": "Core" },
  { "title": "Run Coroutines in Godot", "description": "Combine pooled entities with node-owned coroutines or explicit cancellation.", "href": "/godot/coroutine", "badge": "Coroutines" },
  { "title": "Build a Godot Game", "description": "See enemy spawning and cleanup lifecycle in Dodge the Creeps.", "href": "/tutorials/godot-complete-project", "badge": "Tutorial" }
]' />
