---
title: "Lifecycle components"
description: "Register singleton services with AddComponent to coordinate ordered initialization, business shutdown, failure cleanup, and DI resource disposal."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["AddComponent", "IInitializable", "IAsyncInitializable", "IDestroyable", "IAsyncDestroyable", "ILifecycle", "IAsyncLifecycle"]
difficulty: "beginner"
---

# Lifecycle components {#overview}

Constructors should wire dependencies quickly and without side effects. When a singleton service must open connections, warm caches, subscribe to external systems, or flush state before shutdown, register it with `AddComponent` (`GFramework.Core.Architectures.ArchitectureServiceCollectionExtensions`) and implement only the lifecycle interfaces it needs.

`Architecture` keeps **business lifecycle** (`Initialize` / `Destroy`) strictly separate from **resource disposal** (`IDisposable` / `IAsyncDisposable`). Business shutdown always completes for every started component in reverse order *before* the DI provider disposes container-owned instances.

## Lifecycle interfaces {#interfaces}

Implement any combination of the four atomic interfaces or the two convenience composites in `GFramework.Core.Abstractions.Lifecycle`:

| Capability | Interface | Method signature | Notes |
| --- | --- | --- | --- |
| Synchronous initialization | `IInitializable` | `void Initialize()` | Skipped if the same type also implements `IAsyncInitializable` |
| Asynchronous initialization | `IAsyncInitializable` | `Task InitializeAsync(CancellationToken cancellationToken = default)` | Takes precedence over `IInitializable`; requires `Architecture.InitializeAsync()` |
| Synchronous business stop | `IDestroyable` | `void Destroy()` | Skipped if the same type also implements `IAsyncDestroyable` |
| Asynchronous business stop | `IAsyncDestroyable` | `ValueTask DestroyAsync()` | Takes precedence over `IDestroyable` |
| Sync start + stop composite | `ILifecycle` | Inherits `IInitializable`, `IDestroyable` | Shorthand for synchronous components |
| Async start + stop composite | `IAsyncLifecycle` | Inherits `IAsyncInitializable`, `IAsyncDestroyable` | Shorthand for asynchronous components |

::: info Async interfaces take precedence over sync interfaces
During startup, `Architecture` checks `if (component is IAsyncInitializable) ... else if (component is IInitializable) ...`. During shutdown, it checks `if (component is IAsyncDestroyable) ... else if (component is IDestroyable) ...`. Do not implement both sync and async variants expecting both to execute.
:::

## Registering components with `AddComponent` {#registration-overloads}

`AddComponent` registers a **Singleton** binding in `IServiceCollection` and records a `ComponentRegistration` with an integer `order` (default `0`):

| Overload | Ownership of `IDisposable` / `IAsyncDisposable` | Typical usage |
| --- | --- | --- |
| `AddComponent<T>(int order = 0)` | DI container (`ServiceProvider`) | Concrete singleton component |
| `AddComponent<TService, TImplementation>(int order = 0)` | DI container (`ServiceProvider`) | Interface-backed singleton component |
| `AddComponent<TService>(Func<IServiceProvider, TService> factory, int order = 0)` | DI container (`ServiceProvider`) | Custom construction using already-registered services |
| `AddComponent<TService>(TService instance, int order = 0)` | **Caller** (borrowed instance) | Host-created object whose disposal is controlled externally |

## Ordering, uniqueness, and failure cleanup {#contracts}

```mermaid
flowchart LR
    A["Component A (order: -10)"] --> B["Component B (order: 0)"]
    B --> C["Component C (order: 10)"]
    C --> Active["Ready / Active"]
    Active --> StopC["Stop C"]
    StopC --> StopB["Stop B"]
    StopB --> StopA["Stop A"]
    StopA --> Dispose["ServiceProvider.DisposeAsync()"]
```

1. **Deterministic ordering**: Startup sorts registered components by `order` ascending (`OrderBy(item => item.Order)`), preserving registration order for equal `order` values. Shutdown always runs in the exact reverse order of the started list.
2. **One canonical unkeyed singleton key**: `AddComponent` immediately rejects a `TService` that is already registered (`InvalidOperationException`). Before building the provider, `Architecture` also runs `ValidateComponentRegistrations` to guarantee each component still has exactly one unkeyed `Singleton` descriptor retaining its original `ServiceDescriptor` instance. Replacing or removing a component descriptor later in `ConfigureServices` fails fast with `InvalidOperationException`.
3. **Reference deduplication**: If two registrations resolve to the exact same object reference (`ReferenceEqualityComparer.Instance`), `Architecture` starts and stops that instance only once.
4. **Partial-startup cleanup**: `Architecture` records each component in its started list *before* invoking `Initialize` / `InitializeAsync`. If initialization throws or is canceled midway, that partially initialized component and every previously started component still receive `DestroyAsync` / `Destroy` in reverse order.
5. **Best-effort error aggregation**: If one component throws during shutdown, `Architecture` still invokes cleanup on all remaining components, runs `OnStoppedAsync`, and disposes the provider, then surfaces all errors together in an `AggregateException`.

## Minimal working example {#example}

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Architectures;
using Microsoft.Extensions.DependencyInjection;

public sealed class ConfigComponent : IAsyncLifecycle
{
    public string EnvironmentName { get; private set; } = "unloaded";

    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnvironmentName = "production";
        Console.WriteLine("1. Config initialized");
        return Task.CompletedTask;
    }

    public ValueTask DestroyAsync()
    {
        Console.WriteLine("4. Config stopped");
        return ValueTask.CompletedTask;
    }
}

public sealed class TelemetryComponent(ConfigComponent config) : ILifecycle, IDisposable
{
    public void Initialize() => Console.WriteLine($"2. Telemetry started for {config.EnvironmentName}");
    public void Destroy() => Console.WriteLine("3. Telemetry flushed and stopped");
    public void Dispose() => Console.WriteLine("5. Telemetry buffer disposed by DI");
}

public sealed class AppArchitecture : Architecture
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddComponent<ConfigComponent>(order: -10);
        services.AddComponent<TelemetryComponent>(order: 0);
    }
}

var app = new AppArchitecture();
await app.InitializeAsync().ConfigureAwait(false);
await app.DestroyAsync().ConfigureAwait(false);
```

Expected output order:

1. `1. Config initialized`
2. `2. Telemetry started for production`
3. `3. Telemetry flushed and stopped`
4. `4. Config stopped`
5. `5. Telemetry buffer disposed by DI`

## Key API and contracts {#api-reference}

| API | Namespace | Responsibility | Ordering / Ownership contract |
| --- | --- | --- | --- |
| `AddComponent<T>(order)` | `GFramework.Core.Architectures` | Registers a container-owned lifecycle singleton | Must be unique unkeyed singleton; ascending `order` startup |
| `AddComponent<TService>(instance, order)` | `GFramework.Core.Architectures` | Registers a caller-owned lifecycle singleton | `Architecture` runs `Destroy`/`DestroyAsync`; caller owns `Dispose` |
| `IInitializable` | `GFramework.Core.Abstractions.Lifecycle` | Synchronous startup hook | Invoked after DI construction, before `OnStarted`/`StartHostAsync` |
| `IAsyncInitializable` | `GFramework.Core.Abstractions.Lifecycle` | Asynchronous startup hook with `CancellationToken` | Requires `InitializeAsync()`; overrides `IInitializable` |
| `IDestroyable` | `GFramework.Core.Abstractions.Lifecycle` | Synchronous business shutdown hook | Invoked in reverse startup order before provider disposal |
| `IAsyncDestroyable` | `GFramework.Core.Abstractions.Lifecycle` | Asynchronous business shutdown hook | Invoked in reverse startup order; overrides `IDestroyable` |

## Common pitfalls {#pitfalls}

::: warning Do not replace a component registration after `AddComponent`
Calling `services.Replace(...)` or registering a second descriptor for the same `TService` after `AddComponent<TService>(...)` causes `ValidateComponentRegistrations` to throw `InvalidOperationException` during startup. Register overrides or test doubles before or instead of the original `AddComponent` call.
:::

::: warning Keep `Destroy` / `DestroyAsync` safe for partial initialization
Because `Architecture` tracks a component as started immediately before calling `InitializeAsync`, a failed or canceled initialization will still trigger `DestroyAsync` / `Destroy` on that component. Guard nullable handles and flags so cleanup never throws `NullReferenceException` on partially initialized state.
:::

::: tip Only use `AddComponent` when lifecycle callbacks are needed
Ordinary stateless services and domain models do not need `AddComponent`. Register them with `AddSingleton`, `AddScoped`, or `AddTransient` to keep startup graphs minimal.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Asynchronous initialization","description":"Dive into CancellationToken propagation, IAsyncArchitectureHost, and rollback semantics.","href":"/core/async-initialization","badge":"Lifecycle"},
  {"title":"Application composition and lifecycle","description":"Review the full Architecture phase state machine and host hooks.","href":"/core/architecture","badge":"Composition"},
  {"title":"Dependency injection","description":"Understand Singleton, Scoped, Transient, and disposal ownership.","href":"/core/ioc","badge":"Composition"},
  {"title":"Synchronous event bus","description":"Detach event subscriptions safely in Destroy or Dispose with SubscriptionScope.","href":"/core/events","badge":"Messaging"}
]' />
