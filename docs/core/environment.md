---
title: "Host Environment"
description: "Resolve runtime paths, environment names, platform details, and wall clocks in the composition root and pass explicit contracts to services."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10"
key_apis: ["IHostEnvironment", "ITimeProvider", "SystemTimeProvider", "Environment", "OperatingSystem"]
difficulty: "beginner"
---

# Host Environment {#overview}

GFramework deliberately avoids a framework-owned global `IEnvironment` singleton. Different hosts—console apps, ASP.NET / Generic Host servers, unit test runners, and Godot clients—expose environment names, content roots, and writable storage paths through different platform APIs. Resolve those values once in your **composition root** and inject explicit path/runtime contracts (or `ITimeProvider`) into services.

## When to Use

Apply this pattern whenever an adapter needs to locate read-only assets (such as localization tables or config directories), writable user storage (saves, logs, caches), or host metadata (development vs. production flags, OS checks).

| Host Type | Environment & Path Sources | What to Inject into Services |
| --- | --- | --- |
| .NET Generic Host / Worker / Server | `IHostEnvironment` (`EnvironmentName`, `ContentRootPath`), `AppContext.BaseDirectory`, `Environment.GetFolderPath(...)` | An immutable `AppPaths` / `HostRuntimeOptions` record + `ITimeProvider` |
| Godot Client | Host adapter resolving `res://` / `user://` (`ProjectSettings.GlobalizePath`, `OS.GetUserDataDir()`) or [Godot Storage](../godot/storage.md) | Resolved absolute paths or storage/path interfaces (`IStorage`) |
| Unit Tests | Temporary directories (`Path.GetTempPath()`) and fake `ITimeProvider` | Test-scoped `AppPaths` and deterministic fakes |

## Setup

Install `GeWuYou.GFramework.Core` for core runtime contracts such as `ITimeProvider` / `SystemTimeProvider`. Add `Microsoft.Extensions.Hosting.Abstractions` only in .NET Generic Host projects that consume `IHostEnvironment`.

## Minimal Working Example

Define a small, host-neutral runtime paths record in your application layer, resolve it in the composition root for each host, and register `ITimeProvider` using `SystemTimeProvider` for production (or a deterministic fake in tests):

```csharp
using System;
using System.IO;
using GFramework.Core.Abstractions.Time;
using GFramework.Core.Time;
using Microsoft.Extensions.DependencyInjection;

public sealed record HostPaths(
    string EnvironmentName,
    string ContentRoot,
    string UserDataRoot,
    bool IsDevelopment)
{
    public string LocalizationDirectory => Path.Combine(ContentRoot, "localization");
    public string SavesDirectory => Path.Combine(UserDataRoot, "saves");
}

public sealed class SaveIndexService(HostPaths paths, ITimeProvider timeProvider)
{
    public string GetLatestSavePath() => Path.Combine(paths.SavesDirectory, "latest.json");
    public DateTime GetTimestampUtc() => timeProvider.UtcNow;
}

public static class HostEnvironmentDemo
{
    public static ServiceProvider BuildStandaloneHost()
    {
        var envName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production";
        var contentRoot = AppContext.BaseDirectory;
        var userDataRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MyGame");

        var hostPaths = new HostPaths(
            EnvironmentName: envName,
            ContentRoot: contentRoot,
            UserDataRoot: userDataRoot,
            IsDevelopment: string.Equals(envName, "Development", StringComparison.OrdinalIgnoreCase));

        var services = new ServiceCollection();
        services.AddSingleton(hostPaths);
        services.AddSingleton<ITimeProvider, SystemTimeProvider>();
        services.AddSingleton<SaveIndexService>();
        return services.BuildServiceProvider();
    }
}
```

In a .NET Generic Host (`Host.CreateApplicationBuilder`), populate `HostPaths` directly from `builder.Environment.EnvironmentName`, `builder.Environment.ContentRootPath`, and `builder.Environment.IsDevelopment()`. In Godot, populate it in your Godot composition root or delegate file persistence to [Godot Storage](../godot/storage.md).

## Key API & Contract

| API | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `IHostEnvironment` | `Microsoft.Extensions.Hosting` | Standard .NET host metadata (`EnvironmentName`, `ApplicationName`, `ContentRootPath`, `ContentRootFileProvider`). | Read-only host service; keep resolution at the composition root. |
| `ITimeProvider` / `SystemTimeProvider` | `GFramework.Core.Abstractions.Time` / `GFramework.Core.Time` | Injectable UTC wall clock (`DateTime UtcNow`) for testable timestamping. | Stateless and thread-safe (`DateTime.UtcNow`). |
| `OperatingSystem` / `Environment` | `System` | Platform checks (`IsWindows()`, `IsLinux()`, `IsMacOS()`, `IsAndroid()`, `IsIOS()`) and standard OS folder resolution. | Prefer wrapping platform branching at host adapters rather than scattering checks across domain code. |

## Pitfalls & Best Practices

::: warning Keep Engine Virtual Paths Out of Pure Domain Services
Pure .NET libraries (including Core's `LocalizationManager` and `System.IO` adapters) cannot directly open Godot virtual URIs like `res://` or `user://` inside packed exports. Always resolve paths or inject an engine storage adapter (`IStorage`) from the host layer.
:::

::: warning Avoid Writing Inside the Content Root
Installed applications and mobile/sandboxed platforms often mount the content root (`AppContext.BaseDirectory` or `res://`) read-only. Always place saves, caches, and rolling logs under a writable user data directory.
:::

::: tip Make Time and Paths Injectable for Fast Tests
Injecting `HostPaths` and `ITimeProvider` lets unit tests run in isolated temp directories with deterministic timestamps without touching global environment variables or real user profiles.
:::

## Related Topics

- [Application Configuration](./configuration.md) — Loading and validating startup options at the composition root.
- [Godot Storage](../godot/storage.md) — Mapping `user://` storage and save files in Godot hosts.
- [Storage Abstraction](../game/storage.md) — Cross-host storage contracts in `GeWuYou.GFramework.Game`.
