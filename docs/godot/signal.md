---
title: "Connect Godot Signals"
description: "Configure native Godot signal connections fluently with SignalFluentExtensions and SignalBuilder, or choose static BindNodeSignal bindings."
packages: ["GeWuYou.GFramework.Godot"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["SignalFluentExtensions.Signal", "SignalBuilder", "SignalBuilder.WithFlags", "SignalBuilder.To", "SignalBuilder.ToAndCall", "SignalBuilder.End"]
difficulty: "beginner"
---

# Connect Godot Signals {#overview}

`GFramework.Godot.Extensions.Signal` provides a lightweight fluent wrapper (`SignalFluentExtensions.Signal` + `SignalBuilder`) around Godot's native `GodotObject.Connect` API. Use it when you want chainable connection flags (`Deferred`, `OneShot`) or an immediate initial callback invocation (`ToAndCall`) without verbose boilerplate.

## Choosing a Signal Binding Approach

| Approach | Best For | Lifecycle Cleanup |
| --- | --- | --- |
| `SignalFluentExtensions.Signal(...)` + `SignalBuilder` | Dynamic runtime connections, `OneShot` / `Deferred` flags, or immediate `ToAndCall` synchronization | Managed by the owning `GodotObject` or explicit `Disconnect` |
| C# Godot signal events (`button.Pressed += ...`) | Simple local handlers inside a single `Control` / `Node` script | Unsubscribe in `_ExitTree` or `CloseAsync` if the target outlives the subscriber |
| `[BindNodeSignal]` source generator | Static scene-node signal bindings authored in the Godot editor | Generated binding/unbinding hooks (see [BindNodeSignal generator](../source-generators/bind-node-signal-generator.md)) |
| GFramework `Event<T>` + `DisposeWhenNodeExits(node)` | Decoupled application-layer events bridging services to Godot nodes | Automatic disposal on `TreeExiting` (see [Godot extensions](./extensions.md)) |

## Fluent Connection Example

Start from any `GodotObject` and `StringName` with `.Signal(signalName)`, configure optional `ConnectFlags` with `WithFlags(...)`, attach one or more `Callable` targets via `To(...)` or `ToAndCall(...)`, and optionally return the target object with `End()`:

```csharp
using GFramework.Godot.Extensions.Signal;
using Godot;

public partial class ConfirmPanel : Control
{
    public override void _Ready()
    {
        var acceptButton = GetNode<Button>("AcceptButton");
        acceptButton
            .Signal(BaseButton.SignalName.Pressed)
            .WithFlags(GodotObject.ConnectFlags.Deferred)
            .To(Callable.From(OnAcceptPressed))
            .End();

        var slider = GetNode<HSlider>("VolumeSlider");
        slider
            .Signal(Godot.Range.SignalName.ValueChanged)
            .ToAndCall(Callable.From<double>(OnVolumeChanged), args: [slider.Value]);
    }

    private void OnAcceptPressed() => GD.Print("Accepted");

    private void OnVolumeChanged(double value) => GD.Print($"Volume: {value:F2}");
}
```

::: warning Lifetime & Main-Thread Affinity
- Call `Signal(...)`, `To(...)`, and `ToAndCall(...)` on the **Godot main thread**.
- `ToAndCall` invokes the `Callable` synchronously immediately after connecting, which is ideal for pushing initial slider/toggle state into a label on `_Ready`.
- If the signal emitter outlives the subscriber node (for example an autoload or root service emitting signals to a transient UI page), disconnect the `Callable` in `_ExitTree` / `IGodotUiLifecycle.CloseAsync` or use `ConnectFlags.OneShot` when appropriate.
:::

## Key APIs & Contracts

| Member | Signature | Behavior |
| --- | --- | --- |
| `SignalFluentExtensions.Signal` | `Signal(this GodotObject @object, StringName signal)` | Creates a `SignalBuilder` targeting the given object and signal name. |
| `SignalBuilder.WithFlags` | `WithFlags(GodotObject.ConnectFlags flags)` | Sets default connection flags for subsequent `To` / `ToAndCall` calls on this builder. |
| `SignalBuilder.To` | `To(Callable callable, GodotObject.ConnectFlags? flags = null)` | Connects `callable` using explicit `flags` if supplied, otherwise the builder's `WithFlags` setting. |
| `SignalBuilder.ToAndCall` | `ToAndCall(Callable callable, GodotObject.ConnectFlags? flags = null, params Variant[] args)` | Connects `callable` and immediately invokes `callable.Call(args)`. |
| `SignalBuilder.End` | `End()` | Ends the fluent chain and returns the original `GodotObject`. |

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "BindNodeSignal Generator", "description": "Generate zero-boilerplate static signal bindings for scene child nodes.", "href": "/source-generators/bind-node-signal-generator", "badge": "Generator" },
  { "title": "Godot Extensions", "description": "Tie Event subscriptions to node tree lifetimes with DisposeWhenNodeExits.", "href": "/godot/extensions", "badge": "Extensions" },
  { "title": "Mount Godot UI", "description": "Manage open-lifetime subscriptions cleanly with IGodotUiLifecycle.", "href": "/godot/ui#page-subscriptions", "badge": "UI" }
]' />
