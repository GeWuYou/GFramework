---
title: "Compose a Godot host"
description: "Start services in the scene tree and stop native components in order."
---

# Compose a Godot host {#overview}

Create a host dispatcher on the main thread once the scene tree is ready. Use `AbstractArchitecture` when the architecture should attach to the tree. Register services in `InstallModules` and use `AddModule` for modules. Record registrations during configuration and mount the nodes you need after the host starts.

Give views their specific dependencies. On exit, await shutdown of scene, UI, pause, and other registered components before freeing the roots and dispatcher they use.

<<< ../../Samples/GodotIntegration/GettingStarted/QuickStartArchitecture.cs{csharp}

## Reuse root host lifecycle with `GodotGameHost` and `GodotThemeSync`

To reuse observed startup, mutually exclusive async actions, cancelable close confirmation, and shared graceful shutdown, inherit from `GodotGameHost` (backed by the engine-free `GodotHostLifecycle` coordinator):

- During `_Ready`, `GodotGameHost` configures `ProcessModeEnum.Always`, disables `AutoAcceptQuit`, subscribes to `CloseRequested`, creates the main-thread `IGameDispatcher` and borrowed `GodotUiRoot`, and applies `GodotThemeSync.ApplyWindowTheme` (including `ThemeDB` fallback font synchronization so `CanvasLayer` and popup controls keep the project font).
- Subclasses implement `OnHostStartupAsync` to initialize services and the architecture, and override `OnHostShutdownAsync` to stop them before `GodotGameHost` reclaims `UiRoot` and exits with `Lifecycle.ExitCode`.

```csharp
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

Continue with the [integration tutorial](../tutorials/godot-integration.md).

## Host registration and capture

Use AddGodotGameRuntime instead of separate dispatcher, UI and scene registrations. Use RequestQuit inside a managed callback. ForceQuit upgrades pending confirmation during a fatal failure. GodotAcceptance provides isolated storage, audio suppression and CaptureAsync for rendered tests. Pass the same serializer to CreateStorage and the settings model for typed writes.
