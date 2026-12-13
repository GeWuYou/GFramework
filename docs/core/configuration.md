---
title: "Application Configuration"
description: "Load, validate, and inject startup settings with standard Microsoft.Extensions.Configuration and strongly typed Options at the composition root."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10"
key_apis: ["IConfiguration", "ConfigurationBuilder", "IOptions<T>"]
difficulty: "beginner"
---

# Application Configuration {#overview}

GFramework intentionally does **not** introduce a proprietary wrapper around application startup settings. Instead, applications read deployment and runtime parameters in the composition root using standard `Microsoft.Extensions.Configuration` (`IConfiguration`) and pass validated, strongly typed options objects to services through constructors.

## When to Use

Keep startup configuration, game content tables, and player preferences separated because each has a different ownership model and persistence schedule:

| Data Kind | Mechanism | Typical Contents | Mutability & Persistence |
| --- | --- | --- | --- |
| Application / host startup settings | `Microsoft.Extensions.Configuration` + typed options | Server endpoints, feature flags, log levels, simulation tick rate | Read-only after startup; sourced from JSON, env vars, CLI args |
| Static gameplay content tables | [Typed Config System](../game/config-system.md) | Weapons, enemies, drop tables, YAML/JSON schemas | Read-only runtime content; validated against schemas & reloadable |
| Player preferences | [Settings Service](../game/setting.md) | Audio volume, graphics resolution, key bindings, language | Mutable at runtime; persisted to user profile storage |

## Setup

Add the standard .NET configuration packages you need in your host project (for example, JSON files and environment variables):

```bash
dotnet add package Microsoft.Extensions.Configuration
dotnet add package Microsoft.Extensions.Configuration.Binder
dotnet add package Microsoft.Extensions.Configuration.Json
dotnet add package Microsoft.Extensions.Configuration.EnvironmentVariables
```

## Minimal Working Example

Bind a configuration section to a plain C# options class, validate required fields and ranges **before** constructing dependent services, and inject the typed options rather than raw `IConfiguration`:

```csharp
using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public sealed class SimulationOptions
{
    public const string SectionName = "Simulation";

    public double FixedStepSeconds { get; set; } = 0.05;
    public int MaxStepsPerFrame { get; set; } = 8;
    public string Region { get; set; } = "default";

    public void Validate()
    {
        if (!double.IsFinite(FixedStepSeconds) || FixedStepSeconds <= 0)
        {
            throw new InvalidOperationException("Simulation:FixedStepSeconds must be a positive finite number.");
        }

        if (MaxStepsPerFrame is < 1 or > 60)
        {
            throw new InvalidOperationException("Simulation:MaxStepsPerFrame must be between 1 and 60.");
        }

        if (string.IsNullOrWhiteSpace(Region))
        {
            throw new InvalidOperationException("Simulation:Region is required.");
        }
    }
}

public sealed class MatchSimulation(SimulationOptions options)
{
    public double StepSeconds => options.FixedStepSeconds;
}

public static class ConfigurationDemo
{
    public static ServiceProvider BuildCompositionRoot(string[] args)
    {
        // Build configuration from layered sources in the composition root.
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Simulation:FixedStepSeconds"] = "0.02",
                ["Simulation:MaxStepsPerFrame"] = "5",
                ["Simulation:Region"] = "ap-east",
            })
            .AddEnvironmentVariables(prefix: "MYGAME_")
            .Build();

        // Bind and validate eagerly so invalid startup config fails fast.
        var simOptions = configuration
            .GetSection(SimulationOptions.SectionName)
            .Get<SimulationOptions>() ?? new SimulationOptions();
        simOptions.Validate();

        var services = new ServiceCollection();
        services.AddSingleton(simOptions);
        services.AddSingleton<MatchSimulation>();
        return services.BuildServiceProvider();
    }
}
```

If you host your application on `Microsoft.Extensions.Hosting`, you can equivalently use `services.AddOptions<SimulationOptions>().BindConfiguration(SimulationOptions.SectionName).Validate(...).ValidateOnStart()`.

## Key API & Contract

| API | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `ConfigurationBuilder` | `Microsoft.Extensions.Configuration` | Composes layered sources (JSON files, environment variables, command line, in-memory test dictionaries). | Used once in the composition root during startup. |
| `IConfiguration` | `Microsoft.Extensions.Configuration` | Hierarchical key/value lookup and `GetSection(...)` binding entry point. | Keep inside the composition root; avoid injecting raw `IConfiguration` into domain services. |
| Typed options POCO / `IOptions<T>` | Application / `Microsoft.Extensions.Options` | Strongly typed immutable or startup-validated parameter object consumed by services. | Safe for concurrent reads once validated at startup. |

## Pitfalls & Best Practices

::: warning Fail Fast Before Building Gameplay State
Always validate required keys, non-empty strings, and numeric bounds during composition-root startup. Discovering a missing endpoint or invalid `0` tick step minutes into a session produces harder-to-diagnose failures than failing immediately on launch.
:::

::: warning Do Not Inject `IConfiguration` Everywhere
Passing raw `IConfiguration` deep into domain models hides dependencies, couples unit tests to string keys, and invites typo bugs. Bind once at the composition root and inject typed options objects.
:::

::: tip Separate Secrets from Tracked Files
Keep API keys, relay tokens, and local overrides in environment variables or user secrets rather than committing them to tracked `appsettings.json` files.
:::

## Related Topics

- [Host Environment](./environment.md) — Resolving content roots, user data directories, and environment names at startup.
- [Typed Config System](../game/config-system.md) — Schema-validated gameplay data tables (`GeWuYou.GFramework.Game`).
- [Settings Service](../game/setting.md) — Runtime-mutable player preferences with persistence.
- [Application Logging](./logging.md) — Configuring log levels and appenders.
