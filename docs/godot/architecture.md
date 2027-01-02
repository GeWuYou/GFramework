---
title: "Compose a Godot Host"
description: "Start GFramework services on the Godot main thread, manage graceful shutdown with GodotGameHost, and run isolated acceptance tests."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotGameHost", "GodotHostLifecycle", "GodotRuntimeExtensions.AddGodotGameRuntime", "GodotRuntimeOptions", "IGodotUiInputBridgeAccessor", "GodotThemeSync", "GodotDiagnosticsRuntime", "GodotAcceptance", "ModalTightnessAuditOptions", "UiBorderAuditOptions", "FormWidthAuditOptions"]
difficulty: "intermediate"
---

# Compose a Godot Host {#overview}

A Godot host bridges the engine's `SceneTree` lifecycle with GFramework's dependency injection container and asynchronous services. Create the main-thread `IGameDispatcher` once the scene tree is ready, keep `ConfigureServices` / `InstallModules` strictly declarative (no native tree mutations during configuration), mount the required host roots before services start, and await every registered service's shutdown before freeing native nodes or exiting the tree.

Derive your composition root from `Architecture` (implementing `IAsyncArchitectureHost` when async host startup is needed) and compose it inside `GodotGameHost`, registering modules via `services.AddModule(...)` and runtime services via `services.AddGodotGameRuntime(...)`. For direct `Architecture` + `IAsyncArchitectureHost` composition, see the minimal quick start below:

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

## Host Lifecycle with `GodotGameHost` and `GodotThemeSync`

Instead of hand-writing quit interception, theme synchronization, mutually exclusive async action gating, and graceful teardown in every game, inherit your root scene script from `GFramework.Godot.Host.GodotGameHost` (which implements `ISceneRoot` and delegates state transitions to the engine-free `GodotHostLifecycle` coordinator):

```mermaid
flowchart TD
    Ready["_Ready() on Main Thread"] --> Setup["Set ProcessMode.Always & AutoAcceptQuit = false"]
    Setup --> Theme["ApplyWindowTheme & ThemeDB Fallback Font"]
    Theme --> Mount["Create SceneMountRoot (Pausable) & GodotUiRoot"]
    Mount --> Startup["Lifecycle.StartAsync -> OnHostStartupAsync(dispatcher)"]
    Startup --> ReadyCheck{"Startup Succeeded?"}
    ReadyCheck -- "Yes" --> Running["IsReady = true -> OnPostStartup() once in _Process"]
    ReadyCheck -- "No (Exception)" --> Failure["FailureObserved -> OnHostFailure -> ForceQuit()"]
    Running --> Actions["RequestAction(Func<Task>) (Mutually Exclusive)"]
    Running --> Close["CloseRequested / RequestQuit() / RequestQuitAsync()"]
    Close --> Drain["Await StartupTask & CurrentActionTask"]
    Drain --> Confirm{"ConfirmShutdownAsync()?"}
    Confirm -- "false or throws" --> Resume["CancelShutdown (IsClosing = false, retryable)"]
    Confirm -- "true or ForceQuit" --> Teardown["OnHostShutdownAsync() -> DetachUiRootAsync() -> GetTree().Quit(ExitCode)"]
    Failure --> Drain
```

During `_Ready`, `GodotGameHost` automatically:
- Sets `ProcessMode = ProcessModeEnum.Always` so the host and pause UI keep running while gameplay is paused, while creating a separate `SceneMountRoot` with `ProcessMode = ProcessModeEnum.Pausable` so gameplay scenes inherit pause behavior automatically.
- Disables `GetTree().AutoAcceptQuit` and subscribes `GetWindow().CloseRequested` to `RequestQuit`.
- Applies `GodotThemeSync.ApplyWindowTheme(GetWindow(), Theme, SyncDefaultThemeFallback)` when a `Theme` is assigned, synchronizing `ThemeDB` fallback fonts so `CanvasLayer` overlays and popups keep the project's font instead of falling back to Godot's built-in font.
- Creates a `SynchronizationContextGameDispatcher` bound to the Godot main thread and a borrowed `GodotUiRoot`, then launches `OnHostStartupAsync(Dispatcher)`.
- Exposes `ObserveNonFatalUiAction` (sync and async overloads) to observe non-fatal UI callbacks without writing `async void` or triggering fatal host shutdown, and `RegisterOwnedDisposable` / `RegisterOwnedNode` for idempotent reverse-order cleanup during graceful shutdown or `_ExitTree`.

```csharp
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Godot.Host;

public partial class MyGameHost : GodotGameHost
{
    private MyArchitecture? _architecture;

    protected override async Task OnHostStartupAsync(IGameDispatcher dispatcher)
    {
        _architecture = new MyArchitecture(this, UiRoot, dispatcher);
        await _architecture.InitializeAsync().ConfigureAwait(true);
    }

    protected override async Task OnHostShutdownAsync()
    {
        if (_architecture is not null)
        {
            await _architecture.DestroyAsync().ConfigureAwait(true);
        }
    }
}
```

## Runtime Composition and Shutdown Rules

### Register Runtime Services with `AddGodotGameRuntime`

In your single composition root, call `services.AddGodotGameRuntime(dispatcher, routes, uiRoot, factory, sceneRoot, curtain, skipAnimation, options)` instead of registering the dispatcher, `AddGameUi`, `AddGameScenes`, and `AddSceneTransitionCoordinator` separately.

- `AddGodotGameRuntime` wraps registrations inside `GameRuntimeModule` so UI, scenes, pause handlers, input bridge, and optional transition curtains stop in deterministic lifecycle order.
- Pass `GodotRuntimeOptions` to toggle automatic bridge wiring (`WireUiInputBridge`, `true` by default) and declaratively configure `GodotUiInputBridgeOptions` (`CancelAction`, `ConfirmAction`, `NavigationActions`, `EnableFocusRecovery`, `UnhandledCancelAsync`, `RunAction`, and `Configure`).
- When `UiInputBridge.RunAction` is omitted and `sceneRoot` derives from `GodotGameHost`, UI actions automatically route through `GodotGameHost.RequestAction`. Access the attached bridge with typed properties (`GodotGameHost.UiInputBridge`, `GodotUiRoot.InputBridge`) or DI (`IGodotUiInputBridgeAccessor`) instead of looking up nodes by string name.
- Remove any prior standalone dispatcher, `AddGameUi`, `AddGameScenes`, or transition registrations before adopting it; duplicate UI or scene service registrations throw `InvalidOperationException` without leaving partial services in the container.
- Business services, settings, saves, and domain models remain explicitly registered by your application.

```csharp
using GFramework.Godot.Host;
using GFramework.Godot.UI;
using Microsoft.Extensions.DependencyInjection;

services.AddGodotGameRuntime(
    dispatcher,
    routes,
    uiRoot,
    sceneFactory,
    sceneRoot,
    curtain: transitionCurtain,
    skipAnimation: isHeadless,
    options: new GodotRuntimeOptions
    {
        WireUiInputBridge = true,
        UiInputBridge = new GodotUiInputBridgeOptions
        {
            CancelAction = "ui_cancel",
            ConfirmAction = "ui_accept",
            EnableFocusRecovery = true,
            UnhandledCancelAsync = openPauseMenuAsync,
        },
    });
```

### Observe Readiness, Quit Confirmation, and Fatal Failures

`GodotHostLifecycle` governs startup, mutually exclusive user actions, and shutdown without any native Godot dependency (so all state transitions are unit-testable in plain C#):

| Member | Behavior & Contract |
| --- | --- |
| `IsReady` | `true` only when startup succeeded, no failure was recorded, and shutdown has not begun. `OnPostStartup()` runs once on the next `_Process` frame while `IsReady` is `true`. |
| `RequestAction(Func<Task>)` | Admits one mutually exclusive async action (such as opening a menu, saving, or switching scenes) when ready and idle; returns `false` if already busy, failed, or closing. |
| `RequestQuit()` | Synchronous entry point (safe for signals, buttons, and inside `OnHostStartupAsync` or `RequestAction` callbacks). Schedules deferred shutdown after the active callback finishes. |
| `RequestQuitAsync()` | Shared awaitable shutdown task for external callers. Calling it from inside an active startup or managed action callback throws `InvalidOperationException` to prevent self-deadlock. |
| `ConfirmShutdownAsync()` | Returning `false` cancels shutdown and restores `IsClosing = false`. Throwing records the exception in `ConfirmationError`, faults the awaiting task, and keeps the session open so the user can retry. |
| `ForceQuit()` | Upgrades an in-progress shutdown (including a pending confirmation dialog) or starts an unconfirmed shutdown during an unrecoverable fatal failure. Still awaits active startup/actions and runs `OnHostShutdownAsync` exactly once. |

::: warning Never Await `RequestQuitAsync()` Inside a Managed Callback
If code running inside `OnHostStartupAsync` or `RequestAction(...)` needs to exit the application, call synchronous **`RequestQuit()`** (or `ForceQuit()` on fatal failure). Awaiting `RequestQuitAsync()` from inside a managed callback is rejected with `InvalidOperationException` because shutdown waits for that very callback to complete.
:::

## Isolated Acceptance Testing (`GodotAcceptance`)

`GFramework.Godot.Acceptance.GodotAcceptance` (shipped in `GeWuYou.GFramework.Godot.Acceptance` and included in `GeWuYou.GFramework.Godot.All`) helps you run headless smoke tests and rendered screenshot checks inside your real Godot project without polluting player saves or blasting audio on CI machines.

```csharp
using System;
using System.Threading.Tasks;
using GFramework.Game.Serializer;
using GFramework.Godot.Acceptance;
using Godot;

var acceptance = new GodotAcceptance(OS.GetCmdlineUserArgs(), "--my-custom-smoke");
var serializer = new JsonSerializer(MyAppJsonContext.Default);
using var storage = acceptance.CreateStorage(serializer);
acceptance.ConfigureAudio(audioService); // Suppresses playback when acceptance.IsIsolated is true

var exitCode = await GodotAcceptance.RunAsync(
    Lifecycle,
    async ct =>
    {
        await GodotAcceptance.WaitFramesAsync(this, count: 2, ct).ConfigureAwait(true);
        if (acceptance.Has("--capture"))
        {
            await GodotAcceptance.CaptureAsync(GetViewport(), "artifacts/menu.png", ct).ConfigureAwait(true);
        }
    },
    timeout: TimeSpan.FromSeconds(15)).ConfigureAwait(true);
```

- **Isolation triggers & non-throwing parsing**: `IsIsolated` becomes `true` automatically when `--smoke`, `--capture`, `--capture-dir`, or any project-specific `additionalFlags` are passed in user arguments. Use `GodotAcceptance.TryParse(...)` for non-throwing validation with blank-value rejection (unless `AcceptanceFlagSpec.AllowBlankValue = true`) and mutually-exclusive flag groups (`AcceptanceFlagSpec.ExclusiveGroup` or explicit group collections).
- **4 Runtime UI Audit Option Suites**: Pair `GodotUiReadabilityProbe` (`UiReadabilityOptions.CreateDesktopStandard()` / `CreateCompactViewport()` / `CreateStrictAccessibility()`, including `MinLineHeightRatio`), `ModalTightnessAudit` (`ModalTightnessAuditOptions`), `UiBorderAuditProbe` (`UiBorderAuditOptions` with corner-radius and sibling-overlap checks), and `FormWidthAudit` (`FormWidthAuditOptions` / `FormRowWidthMetrics` with column-alignment drift checks), each with a `FormatDiagnostics(...)` formatter.
- **Storage & serializer parity**: `CreateStorage()` returns an `InMemoryStorage` when isolated or `GodotFileStorage` in normal runs. Pass the same `ISerializer` (`CreateStorage(serializer)`) whenever settings or typed save repositories perform typed reads/writes.
- **Audio suppression**: Call `ConfigureAudio(audioService)` before mounting `GodotAudioService` so isolated runs suppress playback cleanly.
- **Timeouts & rendering**: `RunAsync` records timeouts and unhandled exceptions on `GodotHostLifecycle` and returns the resulting exit code; test delegates must honor the supplied `CancellationToken`. Use `WaitFramesAsync` in headless smoke runs and `CaptureAsync` only in a rendered display environment (such as a virtual framebuffer), where it waits for `RenderingServer.FramePostDraw` and verifies PNG output.

### Non-Interactive Dev Script Probes (`GodotDevScriptRunner`)

Use `GFramework.Godot.Acceptance.GodotDevScriptRunner` when CI, virtual framebuffers (such as Xvfb), or automated agent workflows need to chain "jump to state → wait frames → capture PNG → UI readability audit → dump runtime JSON state" in a single run:

- Built-in verbs: `wait <N>f|<N>ms|<N>`, `capture <pngPath>`, `ui-audit <jsonPath> [pngPath] [--strict]`, `dump-state <jsonPath>`, and `quit`.
- Any other verb delegates to `GodotDevScriptOptions.ExecuteCommandAsync`, state dumps delegate to `DumpStateJsonAsync`, and the runner outputs a zero-reflection JSON `GodotDevScriptReport`.

::: tip Follow the Minimal Integration Walkthrough
Continue with the [minimal Godot integration tutorial](../tutorials/godot-integration.md) to run `QuickStartArchitecture` end to end.
:::

## Key APIs & Contracts

| Type | Namespace | Threading | Ownership / Disposal |
| --- | --- | --- | --- |
| `GodotGameHost` | `GFramework.Godot.Host` | Godot main thread | Inherits `Control`, implements `ISceneRoot`; owns `SceneMountRoot`, `UiRoot`, and `Lifecycle`. |
| `GodotHostLifecycle` | `GFramework.Godot.Host` | Host `SynchronizationContext` (engine-free) | Pure managed coordinator; reusable in unit tests. |
| `GodotRuntimeExtensions` | `GFramework.Godot.Host` | Composition root | Registers `GameRuntimeModule`, `IGodotUiInputBridgeAccessor`, and ordered UI/scene/curtain/bridge stop. |
| `GodotRuntimeOptions` | `GFramework.Godot.Host` | Composition root | Declaratively toggles and configures `GodotUiInputBridge` (`WireUiInputBridge`, `UiInputBridge`). |
| `IGodotUiInputBridgeAccessor` | `GFramework.Godot.Host` | Thread-safe read | Provides typed DI access (`Current`, `IsAttached`) to the runtime-attached `GodotUiInputBridge`. |
| `GodotThemeSync` | `GFramework.Godot.Host` | Godot main thread | Static helper; applies window theme and `ThemeDB` fallback font. |
| `GodotAcceptance` | `GFramework.Godot.Acceptance` | Godot main thread | Non-throwing `TryParse`, exclusive flag groups, blank-value rejection; caller disposes storage from `CreateStorage(...)`. |
| `GodotDevScriptRunner` | `GFramework.Godot.Acceptance` | Godot main thread | Executes scripted dev probes, captures, UI audits, and state dumps into a `GodotDevScriptReport`. |
| `ModalTightnessAuditOptions` / `UiBorderAuditOptions` / `FormWidthAuditOptions` / `UiReadabilityOptions` | `GFramework.Godot.Acceptance` | Pure managed / Godot main thread | Preset option suites (`CreateDefault`, `CreateCompactViewport`, `CreateStrict` / `CreateHighDpi` / `CreateStrictAccessibility`) with structured `FormatDiagnostics(...)`. |

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Mount Godot UI", "description": "Register typed PackedScene pages, dialogs, and view-lifetime subscriptions.", "href": "/godot/ui", "badge": "UI" },
  { "title": "Mount Godot Scenes", "description": "Connect PackedScene gameplay worlds, transition curtains, and startup splash overlays.", "href": "/godot/scene", "badge": "Scenes" },
  { "title": "Minimal Godot Tutorial", "description": "Step through QuickStartArchitecture and run the headless quickstart smoke test.", "href": "/tutorials/godot-integration", "badge": "Tutorial" },
  { "title": "Apply Godot Settings", "description": "Wire audio, graphics, localization, and input binding persistence on the main thread.", "href": "/godot/setting", "badge": "Settings" }
]' />
