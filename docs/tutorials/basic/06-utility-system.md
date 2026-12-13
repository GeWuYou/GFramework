---
title: "6. Compose Dependencies"
description: "Examine OrderArchitecture.cs and CoreOnlyLifecycle.cs to master composition roots, ConfigureServices, and ordered AddComponent<T> lifecycle management."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 Console"
key_apis: ["Architecture", "ConfigureServices", "OnStarted", "Services", "AddComponent", "IInitializable", "IDestroyable", "DestroyAsync"]
difficulty: "beginner"
---

# 6. Compose Dependencies {#overview}

## Learning Goal {#goal}

Understand how the composition root (`Architecture`) wires all dependencies in one place, why `ConfigureServices` only records descriptors, and when to choose `AddSingleton<T>()` versus `AddComponent<T>(order)`.

## Concept & Why {#concept}

A **composition root** is the single place near the application entry point where concrete types are bound to interfaces and assembled into an object graph. Keeping all DI wiring in `Architecture` guarantees:

1. **Strict phase boundaries**: `Services` throws `InvalidOperationException` if accessed during `ConfigureServices`, and throws `ObjectDisposedException` once external stop begins.
2. **Fail-fast DI validation**: `Architecture` builds its provider with `ValidateOnBuild = true` and `ValidateScopes = true`, catching missing registrations or captive scoped dependencies immediately at startup.
3. **Explicit lifecycle opt-in**: Ordinary services registered with `AddSingleton<T>()` are lazily resolved when needed and never auto-started. Only services registered with `AddComponent<T>(order)` run `Initialize` / `InitializeAsync` in ascending order and `Destroy` / `DestroyAsync` in reverse actual start order.

## Code Walkthrough {#walkthrough}

### Part A: Ordinary Services in `OrderArchitecture.cs`

<<< ../../../Samples/MinimalApp/OrderArchitecture.cs

Key contract points in `OrderArchitecture`:

- **`ConfigureServices(IServiceCollection services)`**: Registers `OrderService` and `OrderProcessor` as plain singletons. `Architecture` automatically registers `IEventBus` and an instance-owned console `ILoggerFactory` (unless you supply your own via `IArchitectureConfiguration`).
- **`OnStarted()`**: Invoked synchronously after the provider is built and all `AddComponent<T>` participants have started. If your host needs async startup work (such as opening a Godot root or network socket), implement `IAsyncArchitectureHost.StartHostAsync` instead.
- **`PlaceDemoOrder(string orderId)`**: Exposes a narrow, typed application method on the composition root rather than handing out `IServiceProvider` to callers.

### Part B: Ordered Lifecycle Components in `CoreOnlyLifecycle.cs`

When a service **does** need guaranteed startup and reverse-order teardown callbacks (for example, background workers, resource caches, or storage coordinators), register it with `services.AddComponent<T>(order)`:

<<< ../../../Samples/MinimalApp/CoreOnlyLifecycle.cs

Trace the exact execution sequence of `CoreOnlyLifecycle.RunAsync()`:

```mermaid
sequenceDiagram
    participant App as "CoreOnlyLifecycle.RunAsync"
    participant Arch as "ConsoleArchitecture"
    participant Worker as "Worker (AddComponent)"

    App->>Arch: "await InitializeAsync()"
    Arch->>Worker: "Initialize() -> prints Started"
    App->>App: "Console.WriteLine(\"Application work\")"
    App->>Arch: "await DestroyAsync() (in finally)"
    Arch->>Worker: "Destroy() -> prints Stopped"
    Arch->>Worker: "Dispose() -> prints Disposed (via provider.DisposeAsync)"
```

Notice the deterministic order on shutdown:
1. **Business stop (`Destroy` / `DestroyAsync`) runs first**—in reverse order of actual startup, even for components whose initialization partially failed—while dependencies are still alive.
2. **Resource disposal (`Dispose` / `DisposeAsync`) runs second**—when the owned `ServiceProvider` is disposed after `OnStoppedAsync()`.

::: warning `AddComponent<T>` uniqueness rule
Before building the provider, `Architecture` verifies that every `AddComponent<T>` service key still has exactly one unkeyed `Singleton` registration retaining its original descriptor. Subsequent modules cannot silently replace a registered lifecycle component with a transient or duplicate binding.
:::

## How to Verify {#verify}

1. Verify `MinimalApp` compiles and runs cleanly:

```bash
dotnet run --project Samples/MinimalApp -c Release
```

2. Review both composition files side by side:
   - `OrderArchitecture.cs` uses `AddSingleton<T>()` because `OrderService` and `OrderProcessor` have no startup/shutdown callbacks.
   - `CoreOnlyLifecycle.cs` uses `AddComponent<Worker>()` because `Worker` implements `IInitializable`, `IDestroyable`, and `IDisposable`.
   - Confirm in `CoreOnlyLifecycle.RunAsync()` that `DestroyAsync()` sits inside a `finally` block so cleanup always runs.

## Next Step {#next}

Continue to [Step 7: Summary & Next Steps](./07-summary.md) to review the core takeaways and choose your next project track.
