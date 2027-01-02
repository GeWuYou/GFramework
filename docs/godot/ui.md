---
title: "Mount Godot UI"
description: "Build typed pages and dialogs from regular Control PackedScenes while GodotUiRoot, GodotUiView, IGodotUiLifecycle, IGodotUiActivation, and IGodotUiInitialFocus manage layers, modal shields, focus, and subscriptions."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotUiRoot", "GodotUiRootOptions", "GodotUiView", "GodotUiRegistrationExtensions", "IGodotUiLifecycle", "IGodotUiActivation", "IGodotUiInitialFocus"]
difficulty: "intermediate"
---

# Mount Godot UI {#overview}

Almost every Godot team hits the same UI tangle around screen number five: a pause overlay sits over the HUD, yet clicks still leak through to buttons underneath; closing a confirm dialog leaves gamepad focus stranded nowhere; reopening an inventory screen throws `ObjectDisposedException` on the next score update because an earlier event subscription was never released.

`GeWuYou.GFramework.Godot` lets you **keep authoring ordinary Godot `Control` scenes (`PackedScene`)** with no special base class and no generated page-provider boilerplate, while `UiService`, `GodotUiRoot`, and `GodotUiView` own canvas layering, modal shields, input blocking, initial focus and restoration, pause integration, and clean teardown.

## When to use—and when not to {#when-to-use}

- **Use it when**: your game has stacked pages and dialogs (title, HUD, inventory, settings, pause, confirm prompts), needs deterministic keyboard/gamepad focus restoration, or pauses gameplay via `PauseStackManager` while menus are open.
- **Skip it when**: you are rendering world-space enemy health bars, floating damage numbers, or tiny local tooltips that live and die with a world node—attach those directly under their 2D/3D node (or see [Godot VFX, Choreography & Shaders](./vfx.md)) instead of routing them through `UiService`.

::: info Related Godot UI & presentation manuals
This page focuses on **UI routing architecture, lifecycle, and open-lifetime subscriptions**. Native widgets and related presentation systems live in dedicated manuals:
- Input bridge, focus recovery, controller glyphs, safe-area layout, live localization, confirm dialogs, toasts, popovers & UI motion → [UI Input & Components](./ui-components.md)
- Shader prewarming, MSAA probing, SubViewport baking & resolution sync → [Godot Rendering & Viewports](./rendering.md)
- Top-down 2D camera controls & trauma camera shake → [Godot Camera & Screen Shake](./camera.md)
:::

```mermaid
flowchart LR
    Reg["RegisterGodotScene / RegisterGodotDialogScene"] --> Inst["Instantiate PackedScene & Type-Check Root"]
    Inst --> Bind["Bind Detached Control (Failure -> Free)"]
    Bind --> Mount["GodotUiRoot.Attach (CanvasLayer + Optional ModalShield)"]
    Mount --> Open["IGodotUiLifecycle.OpenAsync (Mounted & Hidden)"]
    Open --> Show["SetVisible(true) -> SetActive(true) -> Focus IGodotUiInitialFocus"]
    Show --> Close["CloseAsync() or Node._ExitTree()"]
    Close --> Dispose["GodotUiRoot.Detach -> GodotUiView.DisposeAsync (QueueFree)"]
```

## Create the host & register routes {#host}

Add `GodotUiRoot` to the scene tree on the Godot main thread before constructing `UiService`. Pass the host's `IGameDispatcher` to `UiService`, register routes and native view factories in `UiRegistry`, and share the same `PauseStackManager` if any route pauses gameplay while open.

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

If you want clicks on the dimmed backdrop behind a modal dialog to dismiss it automatically, configure `GodotUiRoot.Options` and assign `UiService` in your composition root:

```csharp
using GFramework.Game.Abstractions.UI;
using GFramework.Godot.UI;
using Godot;

public static class UiRootSetup
{
    public static void ConfigureModalShield(GodotUiRoot uiRoot, IUiService uiService)
    {
        uiRoot.UiService = uiService;
        uiRoot.Options = new GodotUiRootOptions
        {
            ModalShieldColor = new Color(0f, 0f, 0f, 0.6f),
            ClickShieldToDismissModal = true,
        };
    }
}
```

### Choose the right registration helper {#registration-helpers}

Use `RegisterGodotScene<TControl, TArgs>` to bind strongly typed arguments and callbacks to a `PackedScene` whose root derives from `TControl`. In the quick start, `root.PageScene` binds `QuickStartPage`:

```csharp
routes.RegisterGodotScene<QuickStartPage, int>(QuickStartRoot.PageRoute, root.PageScene, (page, _, _) =>
    page.Configure(resources.Get("welcome"), root.RequestConfirmation));
```

Pick the overload that matches your route signature (all overloads also have `IServiceProvider`-forwarding variants for DI):

| Route type | `PackedScene` helper | Code-factory helper |
| --- | --- | --- |
| Parameterless `UiRoute` | `RegisterGodotScene(route, scene, bind)` / `RegisterGodotScene<TControl>(route, scene, bind)` | `RegisterGodot(route, create)` |
| Typed `UiRoute<TArgs>` | `RegisterGodotScene<TArgs>(route, scene, bind)` / `RegisterGodotScene<TControl, TArgs>(route, scene, bind)` | `RegisterGodot<TArgs>(route, create)` |
| Parameterless `UiDialogRoute<TResult>` | `RegisterGodotDialogScene<TResult>(route, scene, bind)` / `RegisterGodotDialogScene<TControl, TResult>(route, scene, bind)` | `RegisterGodotDialog<TResult>(route, create)` |
| Typed `UiDialogRoute<TArgs, TResult>` | `RegisterGodotDialogScene<TArgs, TResult>(route, scene, bind)` / `RegisterGodotDialogScene<TControl, TArgs, TResult>(route, scene, bind)` | `RegisterGodotDialog<TArgs, TResult>(route, create)` |
| Built-in `UiDialogRoute<ConfirmDialogArgs, bool>` / `<ConfirmDialogArgs, ConfirmDialogChoice>` | — | `RegisterGodotConfirmDialog(route, options)` |
| Retained `UiRoute` / `UiRoute<TArgs>` | — | `RegisterGodotRetained(routeKey, instance, options, ownsControl)` / `RegisterGodotRetained(route, instance, onBind, ownsControl)` / `RegisterGodotRetained(route, create, onRebind, ownsControl)` |

You can also let C# infer generic type parameters by explicitly typing your lambda parameters, such as `(QuickStartPage page, int args, UiViewContext context) => ...`.

::: warning Pre-mount binding rules
The factory checks the instantiated root type on every open and runs your binding callback **while the node is still detached**. If the type does not match or the callback throws, the factory frees the new node immediately.
- Never start `Tween`s or call `GodotUiMotion` inside the pre-mount binding callback; place tree-dependent work in `_Ready()` or `IGodotUiLifecycle.OpenAsync`.
- Leave the bound control detached so `GodotUiRoot` and `GodotUiView` own mounting and disposal.
:::

### Retained views & ownership boundaries {#retained-views}

For heavy panels opened repeatedly where preserving scroll state or child widget state matters (such as inventory or settings overlays), register the route with `UiRegistry.RegisterRetained(...)` (for factory-created views) or `RegisterGodotRetained(...)` (for a pre-existing `Control`); `UiRegistry.Register(...)` rejects routes with `RetainInstance = true` so retained views always receive live close contexts and per-open rebinding:

- **Close / pop semantics**: Calling `BackAsync()`, `CloseAsync()`, or `ClearAsync()` runs `SetActive(false)`, `SetVisible(false)`, and `CloseAsync()` and releases any pause lease **without** detaching or calling `QueueFree()`. Reopening reuses the same instance, keeps captured `UiViewContext.CloseAsync` callbacks targeting the currently active open handle, and runs the per-open `onBind` / `RegisterRetained` rebind callback with fresh arguments and a fresh `UiViewContext`.
- **Ownership & shutdown cleanup**: Pre-existing `Control` instances registered via `RegisterGodotRetained(..., instance, ..., ownsControl: false)` (the default) stay caller-owned—during `UiService.StopAsync()`, the host detaches the control from `GodotUiRoot`, restores its authored `MouseFilter` and `FocusMode`, and hides it without calling `QueueFree()`. Pass `ownsControl: true` (or use the lazy factory `RegisterGodotRetained(route, create, onRebind, ownsControl: true)` overloads) to transfer ownership so `UiService.StopAsync()` safely frees the control via `QueueFree()` (including framework-owned pre-created controls that were never opened, while guarding against already-freed or already-queued nodes). Inspect ownership at runtime through `GodotUiView.OwnsControl`.
- **Constraints**: Retained routes force `AllowMultiple = false` and cannot be combined with single-shot `UiDialogRoute` definitions.

## Open pages, dialogs & input navigation {#navigation}

Pages and dialogs are regular `Control` scenes. Pages close themselves through `UiViewContext`; dialogs receive `UiDialogContext<TResult>` to return a typed result (`CompleteAsync(result)`) or cancel (`CloseAsync()`).

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartConfirm.cs{csharp}

When composing the runtime via `AddGodotGameRuntime(..., options)`, automatic wiring (`GodotRuntimeOptions.WireUiInputBridge = true`, the default) attaches a `GodotUiInputBridge` beneath `GodotUiRoot` (configured through `GodotRuntimeOptions.UiInputBridge`, hooking `RunAction` into `GodotGameHost.RequestAction` by default) and exposes typed access via `GodotUiRoot.InputBridge`, `GodotGameHost.UiInputBridge`, and `IGodotUiInputBridgeAccessor`. Pass `options: new GodotRuntimeOptions { WireUiInputBridge = false }` if your host mounts and configures its own `GodotUiInputBridge` manually to avoid attaching a duplicate bridge. See [UI Input & Components: Input bridge, focus recovery & controller glyphs](./ui-components.md#input-bridge) for full setup and examples.

## View lifecycle, activation & initial focus {#view-lifecycle}

Any `Control` script can opt into three lightweight interfaces to hook open/close cleanup, topmost activation, and keyboard/gamepad focus:

1. **`IGodotUiLifecycle` (open & close)**:
   - `OpenAsync(CancellationToken)`: Runs after the `Control` is mounted into `GodotUiRoot` while still hidden. Before calling `OpenAsync`, `GodotUiView` resolves the root `ProcessMode` from `UiRouteOptions.ContinueProcessingWhenPaused` (`Always` when `true`, otherwise `Pausable` for `Inherit` controls) so pause menus keep animating while background HUDs pause.
   - `CloseAsync(CancellationToken)`: Runs before `GodotUiRoot.Detach` removes the control—ideal for releasing event subscriptions and cancelling view-scoped work.
2. **`IGodotUiActivation` (topmost / covered)**:
   - `OnActivated()` / `OnDeactivated()`: Invoked when another modal covers the view or closes to expose it again.
   - `GodotUiView.SetActive(false)` automatically snapshots every descendant's authored `MouseFilter` and `FocusMode`, sets them to `Ignore` / `None`, releases focus, and restores the exact original values on reactivation.
3. **`IGodotUiInitialFocus` (deterministic initial focus)**:
   - Implement `GetInitialFocusControl()` to choose which control receives keyboard/gamepad focus first (for example, focusing **Cancel** rather than **Delete Save** on a destructive prompt).
   - If it returns `null` or an unfocusable control, `GodotUiRoot.Focus` falls back to the first visible, enabled descendant with `FocusMode == All`.

```csharp
using GFramework.Godot.UI;
using Godot;

public partial class InventoryPanel : Control, IGodotUiActivation, IGodotUiInitialFocus
{
    private Button _firstSlotButton = null!;

    public Control? GetInitialFocusControl() => _firstSlotButton;

    public void OnActivated()
    {
        // Restore highlight or prompt bar when returning to the top of the stack
    }

    public void OnDeactivated()
    {
        // Hide transient tooltips while a child modal covers this panel
    }
}
```

## Manage subscriptions while a typed page is open {#page-subscriptions}

One of the fastest ways to crash a Godot C# game in production is leaving an event handler subscribed after a page closes, then writing to a freed `Label`. Split **argument wiring** from **subscription lifetime**: store event references and initial values in the pre-mount binding callback, subscribe inside `IGodotUiLifecycle.OpenAsync`, and release idempotently from both `CloseAsync` and `_ExitTree`.

<<< ../../Samples/GodotIntegration/GettingStarted/ScorePage.cs{csharp}

Register `ScorePage` with `UiRegistry` in your composition root (keep event publishers on the Godot main thread, or marshal updates back before touching any `Control`):

```csharp
using GFramework.Core.Events;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;
using GFramework.Godot.UI;
using Godot;

public static class ScoreRouteRegistration
{
    public static void Register(UiRegistry routes, PackedScene scoreScene, Event<int> scoreChanged)
    {
        var scoreRoute = new UiRoute<int>("score");
        routes.RegisterGodotScene<ScorePage, int>(
            scoreRoute,
            scoreScene,
            (page, score, _) => page.Configure(scoreChanged, score));
    }
}
```

Use [QuickStartSmoke](../../Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs) as a reference for verifying subscription boundaries:
- Run at least two open → publish → close cycles on the same route and `Event<int>`, asserting zero listeners after `await ui.CloseAsync(handle)` and verifying subsequent events do not reach closed pages.
- Pushing another page may hide the previous page while keeping it in history; its open-lifetime subscription stays alive until the page is actually closed or `ui.StopAsync()` runs.
- Always `await ui.StopAsync()` before freeing `GodotUiRoot` or quitting the tree; even if an external subtree removal occurs, `_ExitTree()` still cleans up the handle safely.

## Core APIs & contracts {#api-contracts}

| Type | Namespace | Threading | Ownership & disposal |
| --- | --- | --- | --- |
| `GodotUiRoot` | `GFramework.Godot.UI` | Godot main thread | Mounted by host; stop `UiService` before freeing this root. `ClearPersistentOverlays(queueFree: true)` hides and queues in-tree overlays without detaching first (and frees detached controls immediately) to avoid shutdown ObjectDB leaks. |
| `GodotUiRootOptions` | `GFramework.Godot.UI` | Godot main thread | Configures modal shield tint and click-outside dismissal. |
| `GodotUiView` | `GFramework.Godot.UI` | Godot main thread | Owns a single `Control` lease; `DisposeAsync()` calls `QueueFree()`. |
| `GodotUiRegistrationExtensions` | `GFramework.Godot.UI` | Registered at composition root; factory runs on main thread | Frees detached nodes immediately if root type mismatches or binding throws. |
| `IGodotUiLifecycle` | `GFramework.Godot.UI` | Godot main thread | Optional interface for async open/close prep and subscription scope. |
| `IGodotUiActivation` | `GFramework.Godot.UI` | Godot main thread | Optional interface for topmost activation/deactivation callbacks. |
| `IGodotUiInitialFocus` | `GFramework.Godot.UI` | Godot main thread | Optional interface declaring the preferred initial focus control. |

## Common pitfalls {#pitfalls}

1. **Starting `Tween`s or reading `GetViewport()` inside the `RegisterGodotScene` bind callback**: The node has not been attached to `GodotUiRoot` yet, so `GetViewport()` is `null` and `CreateTween()` fails. Move tree-dependent animations and subscriptions to `_Ready()` or `OpenAsync()`.
2. **Calling `QueueFree()` directly on a `UiService`-managed view**: Destroying a managed node behind the router's back breaks stack tracking and focus restoration. Always close views through `UiViewContext.CloseAsync()`, `UiDialogContext<TResult>.CompleteAsync()`, or `IUiService.CloseAsync(handle)`.
3. **Unsubscribing only in `CloseAsync` without `_ExitTree` fallback**: Normal closes work, but abrupt tree teardown during hard scene swaps or tests can skip `CloseAsync`. Factor cleanup into an idempotent `ReleaseSubscription()` called from both places.
4. **Forgetting `UiRouteOptions.ContinueProcessingWhenPaused = true` on pause or settings overlays**: By default, `GodotUiView` maps `Inherit` controls to `Pausable`, freezing a pause menu's own tweens and `_Process` when the tree pauses. Enable `ContinueProcessingWhenPaused = true` for any overlay meant to run while paused.

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  { "title": "UI Input & Components", "description": "Add GodotUiInputBridge focus recovery, safe-area containers, live localization, dialogs, toasts, and UI motion.", "href": "/godot/ui-components", "badge": "Next Up" },
  { "title": "Godot Rendering & Viewports", "description": "Sync HiDPI SubViewport resolution, gate offscreen baking, and prewarm shaders.", "href": "/godot/rendering", "badge": "Rendering" },
  { "title": "Pause the Godot Scene Tree", "description": "Coordinate nested pause menus and settings overlays with GodotPauseHandler.", "href": "/godot/pause", "badge": "Pause" },
  { "title": "Minimal Godot Integration Tutorial", "description": "Walk through QuickStart.tscn with typed pages, confirm dialogs, and headless smoke checks.", "href": "/tutorials/godot-integration", "badge": "Tutorial" }
]' />
