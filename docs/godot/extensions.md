---
title: "Godot Extensions"
description: "Runtime helper extensions for Godot paths, safe node operations, fluent signal connections, and node-scoped subscription disposal."
packages: ["GeWuYou.GFramework.Godot"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotPathExtensions", "NodeExtensions", "SubscriptionExtensions.DisposeWhenNodeExits", "SignalFluentExtensions.Signal"]
difficulty: "beginner"
---

# Godot Extensions {#overview}

`GFramework.Godot.Extensions` provides focused, main-thread runtime extension methods that eliminate repetitive null/validity checks and tie GFramework subscriptions directly to Godot node lifetimes.

## Extension Map

| Task | Entry Point | Key Methods |
| --- | --- | --- |
| Classify Godot virtual paths | `GodotPathExtensions` | `IsResPath()`, `IsUserPath()`, `IsGodotPath()` |
| Safe node lifecycle & queries | `NodeExtensions` | `QueueFreeX()`, `FreeX()`, `IsValidNode()`, `IsInvalidNode()`, `WaitUntilReadyAsync()`, `AddChildXAsync()`, `FindChildX<T>()`, `GetOrCreateNode<T>()`, `GetParentX<T>()`, `ForEachChild<T>()`, `SafeCallDeferred()`, `OfType<T>()` |
| Bind `IDisposable` subscriptions to a node | `SubscriptionExtensions` | `DisposeWhenNodeExits(Node)` |
| Configure native signals fluently | [SignalFluentExtensions](./signal.md) | `Signal(StringName)`, `WithFlags(...)`, `To(...)`, `ToAndCall(...)` |

## Usage Examples

### Bind Application Event Subscriptions to a Node's Tree Lifetime

Use `DisposeWhenNodeExits(this IDisposable, Node)` to dispose an `Event<T>` subscription automatically when the node emits `TreeExiting`, while still returning a composite `IDisposable` you can dispose earlier without double-unsubscribing:

```csharp
using System;
using GFramework.Core.Events;
using GFramework.Godot.Extensions;
using Godot;

public partial class ScoreHud : Label
{
    private IDisposable? _scoreBinding;

    public void Bind(Event<int> scoreChanged)
    {
        _scoreBinding?.Dispose();
        _scoreBinding = scoreChanged
            .Register(score => Text = $"Score: {score}")
            .DisposeWhenNodeExits(this);
    }
}
```

### Safe Node Cleanup, Async Mounting, and Path Checks

```csharp
using GFramework.Godot.Extensions;
using Godot;

if ("user://saves/slot1.json".IsUserPath())
{
    // Writable per-user path
}

var hud = this.GetOrCreateNode<Control>("HudRoot");
await this.AddChildXAsync(new Label { Name = "Title", Text = "Ready" });

// Safely skips null, already-freed, or already-queued nodes
oldPanel.QueueFreeX();
```

::: warning Prefer `PauseStackManager` Over Direct `NodeExtensions.Paused`
`NodeExtensions` includes `node.Paused(bool)` as a thin convenience wrapper over `GetTree().Paused`. Whenever multiple menus or gameplay systems can pause concurrently, use [`PauseStackManager` + `GodotPauseHandler`](./pause.md) instead so closing one menu never unpauses another.
:::

For compile-time node field injection (`[GetNode]`) and static signal wiring (`[BindNodeSignal]`), see [Godot source generators](../source-generators/index.md).

## Key APIs & Contracts

| Type | Namespace | Threading | Notes |
| --- | --- | --- | --- |
| `GodotPathExtensions` | `GFramework.Godot.Extensions` | Thread-safe pure string helpers | Uses `StringComparison.Ordinal` checks for `res://` and `user://`. |
| `NodeExtensions` | `GFramework.Godot.Extensions` | Godot main thread | `QueueFreeX` / `FreeX` / `IsValidNode` guard against null and disposed instances; `WaitUntilReadyAsync` resolves immediately if already in tree. |
| `SubscriptionExtensions` | `GFramework.Godot.Extensions` | Godot main thread | Detaches both `node.TreeExiting` and the wrapped `IDisposable` exactly once. |

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Connect Godot Signals", "description": "Use SignalFluentExtensions and SignalBuilder for chainable native connections.", "href": "/godot/signal", "badge": "Signals" },
  { "title": "Godot Source Generators", "description": "Generate node bindings, signal wiring, and InputActions constants at compile time.", "href": "/source-generators/index", "badge": "Generators" },
  { "title": "Mount Godot UI", "description": "Manage view-lifetime subscriptions inside typed UI pages.", "href": "/godot/ui#page-subscriptions", "badge": "UI" }
]' />
