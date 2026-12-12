---
title: "Mount Godot UI"
description: "Open native Control scenes, pass arguments, and confirm dialog results."
---

# Mount Godot UI {#overview}

## Create the host {#host}

Add `GodotUiRoot` to the scene tree on the engine thread. Create `UiService` with the host's `IGameDispatcher`, and register routes and native view factories in `UiRegistry`. Share one pause manager with the UI if you use pause menus.

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

Use `RegisterGodotScene<TControl, TArgs>` to bind data to a typed `PackedScene` root. In the quick start, `root.PageScene` is an exported scene reference and the callback receives a `QuickStartPage`.

```csharp
routes.RegisterGodotScene<QuickStartPage, int>(QuickStartRoot.PageRoute, root.PageScene, (page, _, _) =>
    page.Configure(resources.Get("welcome"), root.RequestConfirmation));
```

You can also infer both types from a callback such as `(QuickStartPage page, int args, UiViewContext context) => …`. For routes without opening arguments (`UiRoute`), use `RegisterGodot`, `RegisterGodotScene(route, scene, bind)`, or `RegisterGodotScene<TControl>(route, scene, bind)` without placeholder arguments. For `PackedScene`-backed dialogs (`UiDialogRoute<TResult>` or `UiDialogRoute<TArgs, TResult>`), use `RegisterGodotDialogScene`.

Use `GodotUiMotion` (`AnimateEntrance`, `AnimatePopup`, `StaggerReveal`, `PulseHighlight`) after controls enter the scene tree (for example in `_Ready` or `IGodotUiLifecycle.OpenAsync`, rather than in pre-mount scene binding callbacks). Pass either the `reducedMotion` flag or a shared `GodotUiMotionOptions` (`new GodotUiMotionOptions { ReducedMotion = reducedMotion }`); when `ReducedMotion` is enabled, tweens are skipped and controls settle immediately into their resting state.

The factory checks the root type each time it instantiates the scene. It runs the callback while the root is detached and frees the new node if the type check or binding fails. Use `_Ready` or `IGodotUiLifecycle.OpenAsync` for work that requires a mounted node. After binding, leave the node detached so the UI service can mount and dispose it.

## Open a page or dialog {#navigation}

Build views from regular `Control` scenes. Pages receive arguments and actions and can close themselves through `UiViewContext`. A dialog uses its context to complete a typed result.

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartConfirm.cs{csharp}

## View lifecycle {#view-lifecycle}

<span id="可选生命周期"></span>

Implement `IGodotUiLifecycle` to prepare state in `OpenAsync` and release application subscriptions in `CloseAsync`. The view is mounted and hidden when it opens. Its lease handles node cleanup.

<a id="page-subscriptions" name="page-subscriptions"></a>

## Subscribe while a typed page is open

Install `GeWuYou.GFramework.Godot` in a Godot .NET project. In the host described above, use a [`PackedScene` with a `ScorePage` root](../../Samples/GodotIntegration/GettingStarted/ScorePage.tscn). Keep the page's event producer on the Godot thread, or dispatch its updates to that thread before touching a `Control`.

See [`ScorePage` script](../../Samples/GodotIntegration/GettingStarted/ScorePage.cs).

<<< ../../Samples/GodotIntegration/GettingStarted/ScorePage.cs{csharp}

In the composition root, register that scene as `scoreScene`. Create the host's `UiService` with this registry, mounted root, and dispatcher. The binding callback only stores the typed data. The mounted page subscribes during `OpenAsync` and owns the returned `IDisposable`. Both the service's `CloseAsync` callback and the node's `_ExitTree` release it safely, even when both run.

```csharp
var scoreChanged = new Event<int>();
var scoreRoute = new UiRoute<int>("score");
var routes = new UiRegistry();
routes.RegisterGodotScene<ScorePage, int>(scoreRoute, scoreScene,
    (page, score, _) => page.Configure(scoreChanged, score));
```

Run at least two open, update, and close cycles with the same route and event. Check the initial argument and the display after each update. Await `ui.CloseAsync(handle)`, check that the listener count returns to zero, and trigger another event to confirm the closed page receives no update. Run these scenarios in the [native smoke example](../../Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs).

- Navigating back from the page has the same cleanup boundary as closing the handle. Pushing another page can hide this one while retaining it in history. Its open-lifetime subscription stays active until it actually closes.
- With the page open, have the host await `ui.StopAsync()` before removing the mount root or quitting. The listener count returns to zero. In a separate disposable run, removing the mount subtree directly should also drop the listener via `_ExitTree`. Use the service to manage navigation and shutdown so its state and the scene tree stay aligned.

Use `GodotUiInputBridge` to dispatch semantic actions from Godot. Await UI shutdown before removing the mount root. See [the integration tutorial](../tutorials/godot-integration.md) for the full interaction.

## Button feedback

GodotButtonFeedback.Attach returns the existing binding when called again. Dispose it to reconfigure the button. GodotSurfaceMotion tracks hover and sweep independently during a single tree lifetime.
