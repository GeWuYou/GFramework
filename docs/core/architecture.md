---
title: "Application composition and lifecycle"
description: "Compose application services with standard Microsoft DI and coordinate ordered startup, rollback, and shutdown with Architecture."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["Architecture", "IArchitecture", "IAsyncArchitectureHost", "IArchitectureModule", "ArchitectureConfiguration", "ArchitecturePhase", "AddComponent", "AddModule"]
difficulty: "beginner"
---

# Application composition and lifecycle {#overview}

`Architecture` (`GFramework.Core.Architectures.Architecture`) is an optional, single-use composition root that owns one `ServiceProvider` and orchestrates startup, host attachment, failure rollback, and reverse-order shutdown for explicitly registered lifecycle components.

Ordinary application services do **not** need a framework base class, marker interface, or reference to `Architecture`. If your application has no ordered startup or shutdown choreography, a plain `ServiceCollection` and `BuildServiceProvider()` is sufficient. Use `Architecture` when multiple services must initialize in deterministic order, support async startup with partial-failure rollback, and finish business shutdown before the DI provider disposes resources.

## Core-only console application {#core-only}

Create a .NET console project and install only `GeWuYou.GFramework.Core` as a direct dependency. NuGet pulls in its transitive dependencies automatically. Copy the [Core lifecycle example](../../Samples/MinimalApp/CoreOnlyLifecycle.cs) into the new project, replace `Program.cs` with the call below, and run `dotnet run`.

```bash
dotnet new console -n CoreLifecycle
cd CoreLifecycle
dotnet add package GeWuYou.GFramework.Core
```

```csharp
await MinimalApp.CoreOnlyLifecycle.RunAsync().ConfigureAwait(false);
```

<<< ../../Samples/MinimalApp/CoreOnlyLifecycle.cs{csharp}

Running the sample prints `Started`, `Application work`, `Stopped`, and `Disposed` in that exact order. `Architecture` invokes the `IDestroyable` callback to stop business work first, and only then disposes the DI provider, which calls `IDisposable.Dispose()` on instances it created.

For long-lived hosts, stop accepting new work and drain active operations before awaiting `DestroyAsync` at the host shutdown boundary.

## Register and start {#registration}

Override `ConfigureServices(IServiceCollection services)` to record service descriptions. This phase must only register descriptors—never perform I/O or resolve services here (accessing `Services` before the provider is built throws `InvalidOperationException`).

Before calling `ConfigureServices`, `Architecture` configures two built-in defaults:

1. **Logging**: If no `ILoggerFactory` is supplied through `IArchitectureConfiguration.LoggerProperties.LoggerFactory`, `Architecture` registers `AddLogging(builder => builder.AddConsole())` and owns that factory's disposal. If you supply an `ILoggerFactory`, `Architecture` borrows it via `AddSingleton` plus `TryAddSingleton(typeof(ILogger<>), typeof(Logger<>))` and leaves disposal to the caller.
2. **Event bus**: `services.TryAddSingleton<IEventBus, EventBus>()` provides an instance-local event bus unless your registrations provide a custom `IEventBus` first.

Use standard DI extensions (`AddSingleton`, `AddScoped`, `AddTransient`) for ordinary classes, `AddComponent` for singleton services that participate in startup/shutdown callbacks, and `AddModule(IArchitectureModule)` to group related service descriptions without introducing a second module lifecycle.

<<< ../../Samples/MinimalApp/OrderArchitecture.cs

When `ConfigureServices` completes, `Architecture` validates all `AddComponent` bindings and builds the provider with `new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }`, catching missing dependencies and captive scoped dependencies immediately at startup.

## Lifecycle {#lifecycle}

`Architecture` moves through well-defined `ArchitecturePhase` values (`Created`, `Configuring`, `Initializing`, `Ready`, `Stopping`, `Stopped`, `Faulted`) and publishes notifications on `PhaseChanged`. Observer failures on `PhaseChanged` are logged and isolated so they never alter lifecycle outcomes.

```mermaid
flowchart TD
    Created["Created"] --> Configuring["Configuring: ConfigureServices() + ValidateComponentRegistrations()"]
    Configuring --> Build["BuildServiceProvider (ValidateOnBuild + ValidateScopes)"]
    Build --> Initializing["Initializing: AddComponent Init (ascending order)"]
    Initializing --> HostAttach["Host Attach: StartHostAsync() or OnStarted()"]
    HostAttach --> Ready["Ready (Active: IsReady = true)"]
    Ready --> Stopping["Stopping: OnStoppingAsync()"]
    Stopping --> ReverseStop["DestroyAsync() / Destroy() (reverse started order)"]
    ReverseStop --> HostDetach["OnStoppedAsync()"]
    HostDetach --> DisposeProvider["ServiceProvider.DisposeAsync()"]
    DisposeProvider --> Stopped["Stopped"]

    Configuring -. "Error or Cancel" .-> Rollback["Rollback: Stopping -> Reverse Cleanup -> Dispose Provider"]
    Initializing -. "Error or Cancel" .-> Rollback
    HostAttach -. "Error or Cancel" .-> Rollback
    Rollback --> Faulted["Faulted"]
```

1. **Start**: Await `InitializeAsync(cancellationToken)` (or call synchronous `Initialize()` when neither the host nor any component is asynchronous). `Architecture` builds the provider once, resolves and starts each registered component in ascending `order` (ties follow registration order), and then invokes `IAsyncArchitectureHost.StartHostAsync(token)` if implemented, or `OnStarted()` otherwise.
2. **Operate**: Once `ArchitecturePhase.Ready` is reached (`IsReady == true`), enable user input or request handling. Create explicit DI scopes (`IServiceScopeFactory.CreateAsyncScope()`) for operations that use scoped services. Callers waiting concurrently can await `WaitUntilReadyAsync()`, which shares the exact completion, cancellation, or fault state of startup.
3. **Stop**: Await `DestroyAsync()` (or `await using` via `DisposeAsync()`, which delegates directly to `DestroyAsync()`). `Architecture` enters `Stopping`, cancels and joins any in-flight startup, calls `OnStoppingAsync()`, stops started components in **reverse** startup order, calls `OnStoppedAsync()`, and finally disposes the `ServiceProvider`.

Every cleanup step is attempted even if an earlier hook throws. All cleanup errors are collected into an `AggregateException`, transitioning the architecture to `Faulted`.

## Ownership {#ownership}

Resource ownership follows standard Microsoft DI rules with an explicit separation between business stop and resource disposal:

| Registration method | Business stop (`IDestroyable` / `IAsyncDestroyable`) | Resource disposal (`IDisposable` / `IAsyncDisposable`) |
| --- | --- | --- |
| `AddSingleton<T>()` / `AddComponent<T>()` | Executed by `Architecture` (for `AddComponent` only) | Owned and called by `ServiceProvider.DisposeAsync()` |
| `AddComponent<T>(Func<IServiceProvider, T>)` | Executed by `Architecture` | Owned and called by `ServiceProvider.DisposeAsync()` |
| `AddComponent<T>(existingInstance)` | Executed by `Architecture` | Retained by the caller that created `existingInstance` |
| `ArchitectureConfiguration.LoggerProperties.LoggerFactory` | N/A | Retained by the caller; default console factory is owned by `Architecture` |
| Scoped services via `IServiceScopeFactory` | Not managed by `Architecture` | Owned by the caller's scope (`using` / `await using`) |

`Architecture.Services` is exposed through a guarded proxy (`IKeyedServiceProvider`) that rejects external resolution during `Configuring` (`InvalidOperationException`) and once external shutdown begins (`ObjectDisposedException`), while allowing cleanup callbacks inside `OnStoppingAsync`, component `DestroyAsync`/`Destroy`, and `OnStoppedAsync` to resolve dependencies they need to shut down cleanly. Already-created scopes and cached `IServiceScopeFactory` instances follow standard DI lifetime rules and must be drained before disposing `Architecture`.

## Key API and contracts {#api-reference}

| API | Namespace | Responsibility | Lifecycle / Threading contract |
| --- | --- | --- | --- |
| `Architecture` | `GFramework.Core.Architectures` | Single-use owner of one `ServiceProvider` and ordered lifecycle orchestration | Cannot restart after `Stopped` or `Faulted`; `DestroyAsync()` and `DisposeAsync()` are idempotent |
| `IArchitecture` | `GFramework.Core.Abstractions.Architectures` | Public contract exposing `Services`, `Initialize`, `InitializeAsync`, `WaitUntilReadyAsync`, `DestroyAsync`, `DisposeAsync` | Root `Services` should only be accessed inside composition roots (`GF_Arch_002`) |
| `IAsyncArchitectureHost` | `GFramework.Core.Abstractions.Architectures` | Declares `ValueTask StartHostAsync(CancellationToken)` for async host attachment | Requires `InitializeAsync()`; calling synchronous `Initialize()` throws `InvalidOperationException` |
| `IArchitectureModule` | `GFramework.Core.Abstractions.Architectures` | Configuration-only grouping of `IServiceCollection` registrations | Runs synchronously during `Configuring`; has no runtime lifecycle of its own |
| `ArchitectureConfiguration` | `GFramework.Core.Architectures` | Optional constructor input supplying `LoggerProperties` | Instance-scoped; never mutates process-wide logging state |
| `ArchitecturePhase` | `GFramework.Core.Abstractions.Enums` | Enum representing `Created`, `Configuring`, `Initializing`, `Ready`, `Stopping`, `Stopped`, `Faulted` | Read safely via `CurrentPhase` (`Volatile.Read`) |

## Common pitfalls {#pitfalls}

::: warning Architecture is strictly single-use
Calling `Initialize()` or `InitializeAsync()` a second time on the same `Architecture` instance throws `InvalidOperationException`. Create a new instance when restarting a host or test fixture.
:::

::: danger Never await `DestroyAsync()` from inside a lifecycle callback
Calling `DestroyAsync()` or `DisposeAsync()` while inside `ConfigureServices`, component `Initialize`/`InitializeAsync`, `OnStarted`, `StartHostAsync`, or cleanup callbacks throws `InvalidOperationException` to prevent self-deadlock. Request shutdown from the external host boundary instead.
:::

::: warning Synchronous `Initialize()` rejects async components and hosts
If any registered component implements `IAsyncInitializable` or the architecture implements `IAsyncArchitectureHost`, calling synchronous `Initialize()` throws `InvalidOperationException`. Always prefer `await InitializeAsync(cancellationToken)`.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Dependency injection","description":"Choose Singleton, Scoped, and Transient lifetimes and manage caller-owned scopes.","href":"/core/ioc","badge":"Composition"},
  {"title":"Lifecycle components","description":"Learn AddComponent overloads, ordering, key uniqueness, and sync vs async precedence.","href":"/core/lifecycle","badge":"Lifecycle"},
  {"title":"Asynchronous initialization","description":"Handle startup I/O, cancellation tokens, and partial-initialization rollback.","href":"/core/async-initialization","badge":"Lifecycle"},
  {"title":"Service and node dependencies","description":"Keep IArchitecture.Services inside composition roots with GF_Arch_002.","href":"/core/context","badge":"Architecture"}
]' />
