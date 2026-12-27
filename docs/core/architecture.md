---
title: "Application Composition and Lifecycle"
description: "Build a single composition root on standard Microsoft DI, orchestrate ordered AddComponent startup, failure rollback, explicit logging setup, and NativeAOT boundaries with Architecture."
doc_type: "manual"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["Architecture", "IArchitecture", "IAsyncArchitectureHost", "IArchitectureModule", "ArchitectureConfiguration", "ArchitecturePhase", "AddComponent", "AddModule"]
difficulty: "beginner"
---

# Application Composition and Lifecycle {#overview}

Midway through building a game, the hardest bugs are rarely individual algorithms—they are **startup and teardown order**. The main menu asks the audio manager to play music before settings have loaded; or when a player returns to the title screen and starts a fresh run, services from the previous run haven't shut down cleanly and stray timers or event handlers keep mutating disposed objects.

`Architecture` (`GFramework.Core.Architectures.Architecture`) consolidates that entire boot–run–shutdown choreography into a **single composition root**. It owns one standard `ServiceProvider`, starts explicitly registered lifecycle components in deterministic order, rolls back partial initialization automatically if anything fails or cancels, and tears everything down in strict reverse order—stopping gameplay work first, then disposing DI-owned resources.

## When to Use vs When Not to Use {#when-to-use}

`Architecture` is completely optional. Ordinary gameplay services **do not** need to inherit from any framework base class or hold a reference to `Architecture`—standard constructor injection is all they need.

- **Use `Architecture` when:**
  - Your game or standalone host coordinates multiple stateful subsystems (saves, audio, state machines, ECS runtimes, network sessions) that must initialize asynchronously in a known order, roll back cleanly on startup failure, and shut down in reverse order.
  - You want the exact same gameplay services to run inside Godot, a headless dedicated server, and NUnit integration tests, swapping only the engine adapter and logging provider at the composition root.
- **Skip `Architecture` when:**
  - You are building a two-script game jam prototype or tiny tool—constructing objects directly or calling `new ServiceCollection().BuildServiceProvider()` is lighter and faster.
  - You are writing pure rules or headless simulation libraries (combat math, pathfinding, stat evaluation)—keep domain code as plain C# types with zero container coupling.

## Core-Only Console Application {#core-only}

You can run the full deterministic lifecycle with just `GeWuYou.GFramework.Core` and no game engine installed. Create a console project to see the minimal boot-and-teardown loop in action:

```bash
dotnet new console -n CoreLifecycle
cd CoreLifecycle
dotnet add package GeWuYou.GFramework.Core
```

If your standalone console app prints logs to the terminal, starting in **v4.0** you should also add the console logging provider explicitly:

```bash
dotnet add package Microsoft.Extensions.Logging.Console
```

::: info v4.0 Breaking Change: Standalone Apps Opt Into Console Logging Explicitly
Starting in v4.0, `GeWuYou.GFramework.Core` no longer bundles `Microsoft.Extensions.Logging.Console` or calls `AddConsole()` behind the scenes. `Architecture` registers only the standard `AddLogging()` abstractions:
- **Standalone console / worker hosts**: Install `Microsoft.Extensions.Logging.Console` and register `services.AddLogging(builder => builder.AddSimpleConsole())` (or `AddConsole()`) inside `ConfigureServices`.
- **Godot hosts**: Register `GodotLoggerProvider` at the engine boundary without pulling in an unused console logging dependency.
- **Externally owned logger factory**: Pass an existing `ILoggerFactory` via `ArchitectureConfiguration.LoggerProperties.LoggerFactory`.
:::

Copy `Samples/MinimalApp/CoreOnlyLifecycle.cs` into your project and invoke `await MinimalApp.CoreOnlyLifecycle.RunAsync().ConfigureAwait(false);` from `Program.cs`:

<<< ../../Samples/MinimalApp/CoreOnlyLifecycle.cs{csharp}

Running the sample outputs `Started` → `Application work` → `Stopped` → `Disposed` in exact order: `Architecture` invokes `IDestroyable.Destroy()` to stop business logic first, then disposes the DI container so it triggers `IDisposable.Dispose()`.

In a real game, you wire reactive state, the event bus, input buffering, and the state machine together in one composition root. Here is `Samples/MinimalGameLoop/GameArchitecture.cs`:

<<< ../../Samples/MinimalGameLoop/GameArchitecture.cs#game-architecture{csharp}

## Register and Start {#registration}

Override `ConfigureServices(IServiceCollection services)` to declare your application's services. Keep one rule in mind: **configuration only writes the blueprint—it never executes work**. Do not perform file I/O or touch `Services` here (accessing `Services` before the container is built throws `InvalidOperationException`).

Before your `ConfigureServices` override runs, `Architecture` registers two defaults:

1. **Standard logging abstractions**: If no external `ILoggerFactory` is supplied via `ArchitectureConfiguration.LoggerProperties.LoggerFactory`, `Architecture` calls `services.AddLogging()`. If you do pass an external factory, `Architecture` borrows it and fills in `ILogger<>` forwarding while leaving disposal ownership with you.
2. **Instance-scoped event bus**: `services.TryAddSingleton<IEventBus, EventBus>()` provides a default event bus unless you register your own `IEventBus` first.

Choose the registration helper that matches each service's role:

- **Ordinary services**: Use standard DI (`AddSingleton`, `AddScoped`, `AddTransient`). Passive services such as `PlayerState`, `CombatService`, and `InputBuffer` belong on `AddSingleton`.
- **Lifecycle components**: Reserve `AddComponent<T>(order: ...)` for singletons that actually need ordered startup and reverse-order teardown (such as `StateMachine`, save coordinators, or network hosts).
- **Registration modules**: When `ConfigureServices` grows long, group related registrations into an `IArchitectureModule` and apply it via `services.AddModule(...)`. Modules run synchronously once during configuration and have no separate runtime lifecycle.

Once `ConfigureServices` finishes, `Architecture` validates every `AddComponent` binding and builds the container once with `new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }`. Missing dependencies and captive scoped services fail immediately at boot instead of crashing three levels into a playtest.

## Lifecycle {#lifecycle}

`Architecture` moves through a deterministic `ArchitecturePhase` progression—`Created` → `Configuring` → `Initializing` → `Ready` → `Stopping` → `Stopped` (or `Faulted` on failure)—and raises `PhaseChanged` on every transition. Exceptions thrown by `PhaseChanged` subscribers are logged and isolated so observers never derail the lifecycle.

```mermaid
flowchart TD
    Created["Created"] --> Configuring["Configuring: ConfigureServices() + Validate component bindings"]
    Configuring --> Build["BuildServiceProvider (ValidateOnBuild + ValidateScopes)"]
    Build --> Initializing["Initializing: Start AddComponent participants by ascending order"]
    Initializing --> HostAttach["Host hook: StartHostAsync() or OnStarted()"]
    HostAttach --> Ready["Ready (Running: IsReady = true)"]
    Ready --> Stopping["Stopping: OnStoppingAsync()"]
    Stopping --> ReverseStop["DestroyAsync() / Destroy() (reverse startup order)"]
    ReverseStop --> HostDetach["OnStoppedAsync()"]
    HostDetach --> DisposeProvider["ServiceProvider.DisposeAsync()"]
    DisposeProvider --> Stopped["Stopped"]

    Configuring -. "Exception or cancel" .-> Rollback["Rollback: Stopping -> reverse cleanup of started components -> dispose Provider"]
    Initializing -. "Exception or cancel" .-> Rollback
    HostAttach -. "Exception or cancel" .-> Rollback
    Rollback --> Faulted["Faulted"]
```

1. **Startup (`InitializeAsync`)**: Default to `await app.InitializeAsync(cancellationToken)` (only call synchronous `Initialize()` when both the host and every component are strictly synchronous). After building the provider, `Architecture` resolves and starts each `AddComponent` participant in ascending `order` (ties preserve registration order), invoking `IAsyncInitializable.InitializeAsync` or `IInitializable.Initialize`, and then calls `IAsyncArchitectureHost.StartHostAsync(token)` or `OnStarted()`.
2. **Running (`Ready`)**: Once `ArchitecturePhase.Ready` is reached (`IsReady == true`), open gameplay loops and input handling. Multiple callers waiting on boot can await `WaitUntilReadyAsync()`, which shares the exact completion, cancellation, or fault outcome of `InitializeAsync`.
3. **Shutdown (`DestroyAsync` / `DisposeAsync`)**: Await `DestroyAsync()` or use `await using` (`DisposeAsync()`); both return the same idempotent terminal task. `Architecture` cancels and awaits any in-flight startup, calls `OnStoppingAsync()`, stops started components in **reverse startup order**, invokes `OnStoppedAsync()`, and finally disposes the `ServiceProvider`.

Even if one cleanup step throws, every remaining cleanup step still runs; all cleanup failures are aggregated into an `AggregateException` and the architecture transitions to `Faulted`.

## Ownership {#ownership}

Knowing who stops business logic and who calls `Dispose` prevents double-disposal bugs and silent leaks at exit:

| Registration | Business stop (`IDestroyable` / `IAsyncDestroyable`) | Disposal (`IDisposable` / `IAsyncDisposable`) |
| --- | --- | --- |
| `AddSingleton<T>()` | Not applicable | Owned by DI (`ServiceProvider.DisposeAsync()`) |
| `AddComponent<T>()` / `AddComponent<T>(factory)` | Run in reverse order by `Architecture` | Owned by DI (`ServiceProvider.DisposeAsync()`) |
| `AddComponent<T>(existingInstance)` | Run in reverse order by `Architecture` | Owned by the caller that constructed `existingInstance` |
| `ArchitectureConfiguration.LoggerProperties.LoggerFactory` | Not applicable | Owned by the caller; default `AddLogging()` factory is disposed by DI |
| Scoped services resolved from `IServiceScopeFactory` | Not orchestrated by `Architecture` | Owned by the caller's scope (`using` / `await using`) |

`Architecture.Services` is backed by a guarded `IKeyedServiceProvider` proxy: it rejects calls during `Configuring` (`InvalidOperationException`) and rejects new resolutions once external shutdown begins (`ObjectDisposedException`), while allowing cleanup callbacks (`OnStoppingAsync`, component `Destroy*`, `OnStoppedAsync`) to resolve dependencies needed during teardown.

## NativeAOT and Trimming Readiness {#aot}

`GeWuYou.GFramework.Core` ships with `<IsAotCompatible>true</IsAotCompatible>`. `Architecture` performs zero assembly scanning or reflection-based service discovery—all service and `AddComponent<T>` registrations rely on explicit generic types and constructor injection, pairing cleanly with .NET NativeAOT, IL trimming, and source-generated CQRS or JSON serializers.

::: tip Keeping Your Composition Root AOT-Clean
Stick to explicit registrations inside `ConfigureServices` alongside source-generated `AddCqrsHandlers(...)` and `JsonSerializerContext`. Avoid hand-written `Assembly.GetTypes()` loops at startup and your core game assembly will publish cleanly under NativeAOT.
:::

## Key API and Contracts {#api-reference}

| API | Namespace | Responsibility | Lifecycle / Threading Contract |
| --- | --- | --- | --- |
| `Architecture` | `GFramework.Core.Architectures` | Single-use composition root owning one `ServiceProvider` and ordered lifecycle orchestration | Cannot restart after `Stopped` or `Faulted`; `DestroyAsync()` and `DisposeAsync()` share one idempotent task |
| `IArchitecture` | `GFramework.Core.Abstractions.Architectures` | Exposes `Services`, `Initialize`, `InitializeAsync`, `WaitUntilReadyAsync`, `DestroyAsync`, `DisposeAsync` | Keep `Services` access inside the composition root (enforced by `GF_Arch_002`) |
| `IAsyncArchitectureHost` | `GFramework.Core.Abstractions.Architectures` | Declares async host attachment hook `ValueTask StartHostAsync(CancellationToken)` | Must start via `InitializeAsync()`; calling synchronous `Initialize()` throws `InvalidOperationException` |
| `IArchitectureModule` | `GFramework.Core.Abstractions.Architectures` | Groups reusable `IServiceCollection` registrations | Runs synchronously during `Configuring`; has no independent runtime lifecycle |
| `ArchitectureConfiguration` | `GFramework.Core.Architectures` | Optional constructor options for supplying an external `LoggerProperties.LoggerFactory` | Scoped to that single `Architecture` instance |
| `ArchitecturePhase` | `GFramework.Core.Abstractions.Enums` | `Created`, `Configuring`, `Initializing`, `Ready`, `Stopping`, `Stopped`, `Faulted` | Read thread-safely via `CurrentPhase` (`Volatile.Read`) |

## Common Pitfalls {#pitfalls}

::: warning Missing console logs or `AddSimpleConsole` compile errors after upgrading to v4.0
v4.0 removed the transitive `Microsoft.Extensions.Logging.Console` dependency from `GeWuYou.GFramework.Core`. Standalone console hosts should install `Microsoft.Extensions.Logging.Console` explicitly and add `services.AddLogging(builder => builder.AddSimpleConsole());` inside `ConfigureServices`.
:::

::: warning `Architecture` is single-use—never initialize the same instance twice
Calling `Initialize()` or `InitializeAsync()` a second time on the same instance throws `InvalidOperationException`. Create a fresh `Architecture` instance when restarting a run, reloading a save, or starting the next test case.
:::

::: danger Never await `DestroyAsync()` inside a lifecycle callback
Calling `DestroyAsync()` or `DisposeAsync()` from inside `ConfigureServices`, component `Initialize`/`InitializeAsync`, `OnStarted`, `StartHostAsync`, or any teardown callback throws `InvalidOperationException` immediately to prevent self-deadlock. Always initiate shutdown from the outer host boundary.
:::

::: warning Synchronous `Initialize()` rejects async components and async hosts
If any registered component implements `IAsyncInitializable`, or the architecture implements `IAsyncArchitectureHost`, calling synchronous `Initialize()` throws `InvalidOperationException`. Prefer `await InitializeAsync(cancellationToken)` by default.
:::

## Next Steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Dependency Injection","description":"Master Singleton, Scoped, and Transient lifetimes along with caller-owned scopes.","href":"/core/ioc.html","badge":"Composition"},
  {"title":"Lifecycle Components","description":"Learn AddComponent overloads, startup ordering, service-key uniqueness, and sync/async precedence.","href":"/core/lifecycle.html","badge":"Lifecycle"},
  {"title":"Async Initialization","description":"Handle startup I/O, cancellation token propagation, and partial-startup rollback.","href":"/core/async-initialization.html","badge":"Lifecycle"},
  {"title":"Declaring Service & Node Dependencies","description":"Keep IArchitecture.Services confined to your composition root with GF_Arch_002.","href":"/core/context.html","badge":"Boundaries"}
]' />
