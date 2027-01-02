---
title: "Log to the Godot Console"
description: "Connect Microsoft.Extensions.Logging (ILoggerFactory and ILogger<T>) to Godot's console with GodotLog and GodotLoggerOptions."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotLog", "GodotLog.Provider", "GodotLog.Configure", "GodotLog.CreateLogger", "GodotLog.Shutdown", "GodotLoggerOptions", "GodotLoggerMode", "GodotDiagnosticsRuntime", "GodotDiagnosticsRuntimeOptions", "GodotFailureOverlay"]
difficulty: "beginner"
---

# Log to the Godot Console {#overview}

`GFramework.Godot.Logging.GodotLog` connects standard `Microsoft.Extensions.Logging` (`ILoggerFactory` and `ILogger<T>`) to Godot's console output (`GD.PrintRich` / `GD.Print` / `GD.PushWarning` / `GD.PushError`), with automatic `appsettings.json` discovery, hot reload, BBCode color templates in `Debug` mode, and plain-text templates in `Release` mode.

## Wiring `GodotLog.Provider` into an Architecture

GFramework deliberately avoids a process-wide default logger override so multiple architectures or test runs never pollute each other's logs. Attach `GodotLog.Provider` to each host's `ILoggerFactory` and inject `ILogger<T>` via standard constructors:

```csharp
using GFramework.Godot.Logging;
using Microsoft.Extensions.Logging;

// Optional: override formatting/level defaults BEFORE the first log message is written
GodotLog.Configure(options =>
{
    options.Mode = GodotLoggerMode.Debug;
    options.DebugMinLevel = LogLevel.Debug;
    options.ReleaseMinLevel = LogLevel.Information;
});

using var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.SetMinimumLevel(LogLevel.Debug);
    builder.AddProvider(GodotLog.Provider);
    // Add any additional providers (e.g., file sink) on the same factory
});

var logger = loggerFactory.CreateLogger<MyGameHost>();
logger.LogInformation("Host initialized from config {ConfigPath}", GodotLog.ConfigurationPath ?? "defaults");
```

For non-DI scripts or quick prototypes, call `GodotLog.CreateLogger<MyNode>()` or `GodotLog.CreateLogger("MyCategory")` directly.

## Configuration Lifecycle & Options

| Member | Behavior & Timing |
| --- | --- |
| `GodotLog.Configure(Action<GodotLoggerOptions>)` | Applies imperative overrides (`Mode`, `DebugMinLevel`, `ReleaseMinLevel`, `DebugOutputTemplate`, `ReleaseOutputTemplate`, `Colors`). Must be called **before** the first log entry triggers configuration materialization, or it throws `InvalidOperationException`. |
| `GodotLog.ConfigurationPath` | Reports the discovered `appsettings.json` path without locking in default configuration early. |
| `GodotLoggerOptions.Mode` | `GodotLoggerMode.Debug` renders BBCode color templates (`DebugOutputTemplate`); `GodotLoggerMode.Release` renders plain text (`ReleaseOutputTemplate`). |
| `GodotLog.Shutdown()` | Stops the configuration file watcher and disposes `GodotLog.Provider` for dedicated servers or tests. Do not call `Provider` or `CreateLogger` afterward (throws `ObjectDisposedException`). |

::: tip Verify Editor Output Early
During initial setup, emit one `LogInformation` message and one `LogError` with an exception in the Godot editor to verify that log level, category name, BBCode colors, and stack traces appear in the Output and Debugger Errors panels as expected.
:::

## One-Stop Runtime Diagnostics & Theme-Aware Failure Overlay {#diagnostics-runtime}

Use `GFramework.Godot.Diagnostics.GodotDiagnosticsRuntime` when you want a single `IDisposable` host entry that wires `GodotLog.Provider` (wrapped in a non-owning adapter so disposing the runtime's `ILoggerFactory` never disposes the process-wide provider), global unhandled exception / unobserved task capture (`GodotDiagnosticsCoordinator`), optional `GodotHostLifecycle.FailureObserved` forwarding, and a Theme-aware `GodotFailureOverlay`:

```csharp
using GFramework.Godot.Diagnostics;
using Godot;

var diagnostics = new GodotDiagnosticsRuntime(new GodotDiagnosticsRuntimeOptions
{
    RootDirectory = ProjectSettings.GlobalizePath("user://"),
    AppVersion = "1.0.0",
    AttachGlobalCrashHandlers = true,
});
RegisterOwnedDisposable(diagnostics);
diagnostics.AttachHostLifecycle(Lifecycle);
diagnostics.AttachFailureOverlay(this);
```

- **Theme-aware `GodotFailureOverlay`**: Resolves colors, panel style, border width, corner radius, and title font size from explicit `ThemeTokens` first, then the active window/project `Theme` via `GodotThemeTokens.FromTheme(...)` (supporting `PanelThemeTypeVariation`), and gracefully falls back to `GodotThemeTokens.CreateDefaultDark()`.
- **Main-thread safety**: Background `AppDomain` or `TaskScheduler` failures record crash reports and log immediately, while marshaling overlay display onto the Godot main thread through `Callable.CallDeferred`.

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Core Application Logging", "description": "Configure per-architecture logging, category filters, and structured log scopes.", "href": "/core/logging", "badge": "Core" },
  { "title": "Compose a Godot Host", "description": "Pass your ILoggerFactory configuration into your Godot host architecture.", "href": "/godot/architecture", "badge": "Host" },
  { "title": "Godot Storage Paths", "description": "Learn allowlist-based local diagnostics export without leaking raw exceptions.", "href": "/godot/storage#diagnostics-bundle", "badge": "Diagnostics" }
]' />
