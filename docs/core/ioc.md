---
title: "Dependency injection"
description: "Compose services with standard Microsoft.Extensions.DependencyInjection lifetimes, scopes, keyed services, and configuration modules."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["IServiceCollection", "IServiceProvider", "IServiceScopeFactory", "IKeyedServiceProvider", "AddSingleton", "AddScoped", "AddTransient", "AddComponent", "AddModule", "IArchitectureModule"]
difficulty: "beginner"
---

# Dependency injection {#overview}

GFramework does not ship a proprietary IoC container. It uses `Microsoft.Extensions.DependencyInjection` directly so every standard .NET registration pattern, lifetime rule, keyed service, and third-party integration works without wrappers.

Register services in the composition root (`ConfigureServices` when using `Architecture`, or directly on a `ServiceCollection` in standalone hosts) and inject concrete interfaces through constructors everywhere else. When `Architecture` builds its `ServiceProvider`, it enables `ValidateOnBuild = true` and `ValidateScopes = true` by default so missing registrations and captive scoped dependencies fail fast at startup.

## Choosing a service lifetime {#lifetimes}

Pick the shortest lifetime that matches how long a service's state should live:

| Lifetime | Registration API | Instance scope | Disposal owner | Typical use cases |
| --- | --- | --- | --- | --- |
| `Singleton` | `AddSingleton` / `AddComponent` | One instance per `ServiceProvider` | `ServiceProvider` (except pre-created instances) | `IEventBus`, domain session state, config/resource managers, stateless services |
| `Scoped` | `AddScoped` | One instance per `IServiceScope` / `AsyncServiceScope` | The caller-owned scope (`using` / `await using`) | Per-request transaction state, per-turn/per-save unit of work, scoped CQRS handlers |
| `Transient` | `AddTransient` | New instance on every resolution | The resolving provider or scope if `IDisposable` | Stateless handlers, lightweight validators, short-lived builders |

::: warning Beware captive dependencies
Never inject a `Scoped` service into a `Singleton` service. With `ValidateScopes = true` (enabled automatically by `Architecture`), resolving that singleton throws `InvalidOperationException` immediately. If a long-lived service needs scoped collaborators per operation, inject `IServiceScopeFactory` inside the composition root or run the operation through a scoped entry point such as `AddScopedCqrsRuntime()`.
:::

## Creating explicit scopes {#scopes}

Resolve `Scoped` services only from an explicit scope created via `IServiceScopeFactory.CreateScope()` or `CreateAsyncScope()`. Always dispose the scope when the operation finishes so scoped `IDisposable` / `IAsyncDisposable` services are released deterministically.

```csharp
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

public sealed class SaveTransaction : IAsyncDisposable
{
    public bool Committed { get; private set; }
    public void Commit() => Committed = true;
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

public sealed class SaveWorkflow(SaveTransaction transaction)
{
    public void Execute() => transaction.Commit();
}

var services = new ServiceCollection();
services.AddScoped<SaveTransaction>();
services.AddScoped<SaveWorkflow>();

await using var provider = services.BuildServiceProvider(
    new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();
await using (var scope = scopeFactory.CreateAsyncScope())
{
    var workflow = scope.ServiceProvider.GetRequiredService<SaveWorkflow>();
    workflow.Execute();
}
```

## Keyed services and configuration modules {#modules-and-keyed}

### Keyed services

`Architecture.Services` implements `IKeyedServiceProvider`, so standard keyed registrations (`AddKeyedSingleton`, `AddKeyedScoped`, `AddKeyedTransient`) and `[FromKeyedServices("...")]` constructor parameters work out of the box.

```csharp
using Microsoft.Extensions.DependencyInjection;

services.AddKeyedSingleton<ISerializer, JsonSerializer>("json");
services.AddKeyedSingleton<ISerializer, BinarySerializer>("binary");
```

Note that `AddComponent` requires an **unkeyed** canonical singleton registration; use standard `AddKeyed*` for keyed ordinary services.

### Organizing registrations with `IArchitectureModule`

To split large composition roots into cohesive feature groups without introducing a second runtime lifecycle, implement `IArchitectureModule` (`GFramework.Core.Abstractions.Architectures.IArchitectureModule`) and register it via `services.AddModule(...)`:

```csharp
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Architectures;
using Microsoft.Extensions.DependencyInjection;

public sealed class AudioModule : IArchitectureModule
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IAudioMixer, DefaultAudioMixer>();
        services.AddComponent<AudioBootstrap>(order: 10);
    }
}

// Inside Architecture.ConfigureServices or standalone ServiceCollection:
services.AddModule(new AudioModule());
```

`AddModule` runs synchronously during service description. It has no separate startup or shutdown hooks—put runtime startup work in an `AddComponent` participant instead.

## Disposal ownership rules {#ownership}

Understanding who calls `Dispose()` / `DisposeAsync()` prevents double disposal and leaked handles:

| Registration style | Who creates the instance | Who disposes the instance |
| --- | --- | --- |
| `AddSingleton<T>()` / `AddSingleton<TService, TImpl>()` | DI container | Root `ServiceProvider` |
| `AddSingleton<T>(sp => new T(...))` | Factory invoked by DI container | Root `ServiceProvider` |
| `AddSingleton<T>(existingInstance)` / `AddComponent<T>(existingInstance)` | Caller | **Caller** (container does **not** dispose externally supplied instances) |
| `AddScoped<T>()` / `AddTransient<T>()` (resolved in scope) | DI scope | That `IServiceScope` / `AsyncServiceScope` |
| `AddTransient<T>()` implementing `IDisposable` resolved from root | Root `ServiceProvider` | Root `ServiceProvider` (held until shutdown — avoid root-resolved disposable transients!) |

## Key API and contracts {#api-reference}

| API | Namespace | Responsibility | Contract / Constraint |
| --- | --- | --- | --- |
| `IServiceCollection` | `Microsoft.Extensions.DependencyInjection` | Mutable descriptor collection configured before provider build | Mutate only during composition; never after `BuildServiceProvider()` |
| `IServiceScopeFactory` | `Microsoft.Extensions.DependencyInjection` | Creates isolated `IServiceScope` / `AsyncServiceScope` boundaries | Keep outside domain types (`GF_Arch_002`); dispose every created scope |
| `IKeyedServiceProvider` | `Microsoft.Extensions.DependencyInjection` | Resolves services registered with a service key | Supported by `Architecture.Services` within the active access window |
| `AddModule(IArchitectureModule)` | `GFramework.Core.Architectures` | Executes one module's `ConfigureServices` synchronously | Configuration-only; must not perform I/O or resolve services |
| `AddComponent<T>(order)` | `GFramework.Core.Architectures` | Registers a singleton lifecycle participant under one canonical key | Rejects duplicate unkeyed keys for `TService` |

## Common pitfalls {#pitfalls}

::: warning Do not resolve disposable `Transient` services from the root provider
Microsoft DI tracks every `IDisposable` transient resolved from the root provider until the entire application shuts down, causing steady memory growth. Resolve disposable transients inside a short-lived `IServiceScope` or manage them with an explicit factory/object pool.
:::

::: warning Keep container interfaces out of application code
Injecting `IServiceProvider` or `IServiceScopeFactory` into domain models, gameplay services, or UI views hides dependencies and triggers analyzer diagnostic `GF_Arch_002`. Resolve only at the composition root and pass explicit interfaces through constructors.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Application composition and lifecycle","description":"Combine standard DI with Architecture startup ordering and reverse shutdown.","href":"/core/architecture","badge":"Lifecycle"},
  {"title":"Service and node dependencies","description":"Enforce constructor injection and composition-root boundaries with GF_Arch_002.","href":"/core/context","badge":"Architecture"},
  {"title":"Lifecycle components","description":"Add explicit Initialize and Destroy hooks to singleton services with AddComponent.","href":"/core/lifecycle","badge":"Lifecycle"},
  {"title":"Quickstart","description":"Compare standalone ServiceCollection and Architecture side by side in MinimalApp.","href":"/getting-started/quick-start","badge":"Sample"}
]' />
