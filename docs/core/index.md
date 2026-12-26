---
title: "Core"
description: "Compose engine-independent lifecycle, dependency injection, domain modeling, messaging, state, flow control, and runtime utilities for .NET applications and games."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Cqrs.Abstractions"]
host: "any-dotnet"
key_apis: ["Architecture", "IServiceCollection", "AddComponent", "IEventBus", "ICqrsRuntime", "IAsyncInitializable", "IResourceManager"]
difficulty: "beginner"
---

# Core {#overview}

`GeWuYou.GFramework.Core` provides engine-independent foundational building blocks for .NET 8, .NET 9, and .NET 10 applications and games (`net8.0;net9.0;net10.0`). It is built directly on standard `Microsoft.Extensions.DependencyInjection` and `Microsoft.Extensions.Logging`, allowing you to adopt only the capabilities your project needs without mandatory base classes or process-wide singletons.

## When to use Core {#when-to-use}

Use `GeWuYou.GFramework.Core` when you want pure C# game logic or application services that remain decoupled from Godot or any specific UI framework.

| Need | Recommended package | Notes |
| --- | --- | --- |
| Lifecycle, events, state, coroutines, pools, resources, localization | `GeWuYou.GFramework.Core` | Pulls in `GeWuYou.GFramework.Core.Abstractions` transitively |
| Domain contracts only (shared libraries, interfaces, DTOs) | `GeWuYou.GFramework.Core.Abstractions` | Minimal dependency surface; no runtime implementations |
| Request/response, notification, and stream pipelines | `GeWuYou.GFramework.Cqrs` | Works standalone on `IServiceCollection` or inside `Architecture` |
| Compile-time CQRS handler registration | `GeWuYou.GFramework.Cqrs.SourceGenerators` | Eliminates startup reflection scanning |
| Compile-time architecture and lifecycle checks | `GeWuYou.GFramework.Analyzers` | Pure build-time Roslyn analyzers (`GF_Arch_*`, `GF_Life_*`, `GF_Size_*`) |

## Installation {#installation}

Install `GeWuYou.GFramework.Core` in your application or host project:

```bash
dotnet add package GeWuYou.GFramework.Core
```

If you also use CQRS request, notification, or stream pipelines:

```bash
dotnet add package GeWuYou.GFramework.Cqrs
```

## Architecture map {#architecture-map}

Core is organized into five complementary sub-areas that layer cleanly from composition down to pure utilities:

```mermaid
flowchart TD
    Host["Host Composition Root (Console / Worker / Godot)"] --> Comp["1. Composition and Lifecycle"]
    Comp --> Domain["2. Domain Modeling and Messaging"]
    Domain --> State["3. State and Flow Control"]
    Domain --> Infra["4. Resources and Runtime Facilities"]
    State --> Util["5. Functional and Utilities"]
    Infra --> Util
```

## Feature guides {#feature-guides}

### 1. Composition and lifecycle

Wire dependencies with standard Microsoft DI and add explicit startup and shutdown coordination only for services that need it.

| Topic | Guide | Primary APIs |
| --- | --- | --- |
| Application host composition and phase orchestration | [Application composition and lifecycle](./architecture.md) | `Architecture`, `IArchitecture`, `IAsyncArchitectureHost`, `AddModule` |
| Standard DI lifetimes, scopes, and keyed services | [Dependency injection](./ioc.md) | `IServiceCollection`, `IServiceScopeFactory`, `IKeyedServiceProvider` |
| Ordered startup and reverse shutdown hooks | [Lifecycle components](./lifecycle.md) | `AddComponent`, `IInitializable`, `IDestroyable`, `ILifecycle` |
| Startup I/O, cancellation, and partial rollback | [Asynchronous initialization](./async-initialization.md) | `IAsyncInitializable`, `IAsyncDestroyable`, `IAsyncLifecycle` |
| Constructor injection and composition-root boundaries | [Service and node dependencies](./context.md) | `IArchitecture.Services`, `GF_Arch_002` |

### 2. Domain modeling and messaging

Keep domain state and business rules in plain C# types, coordinate workflows through constructor-injected services, and choose synchronous events or async CQRS pipelines by intent.

| Topic | Guide | Primary APIs |
| --- | --- | --- |
| Domain state and invariants | [Domain state (Model)](./model.md) | Plain C# models, detached snapshots |
| Use-case orchestration across ports | [Application services (System)](./system.md) | Constructor-injected services, explicit ports |
| Pure validation and replaceable policies | [Domain rules (Rule)](./rule.md) | Pure rule helpers, small policy interfaces |
| State-changing operations and write handlers | [Write requests (Command)](./command.md) | `IRequest<TResponse>`, `Unit`, `IRequestHandler<TRequest, TResponse>` |
| Side-effect-free projections and streams | [Read requests (Query)](./query.md) | `IRequest<TResponse>`, `IStreamRequest<TResponse>` |
| Request, notification, and stream pipelines | [CQRS requests, notifications, and streams](./cqrs.md) | `ICqrsRuntime`, `IPipelineBehavior<TRequest, TResponse>`, `INotificationPublisher` |
| In-process synchronous pub/sub channels | [Synchronous event bus](./events.md) | `IEventBus`, `EventBus`, `SubscriptionScope`, `EventPropagation` |

### 3. State and flow control

Observe state changes reactively, manage predictable transitions, and drive time-based gameplay flows.

| Topic | Guide | Primary APIs |
| --- | --- | --- |
| Observable scalar and collection properties | [Bindable properties](./property.md) | `IBindableProperty<T>`, `IReadonlyBindableProperty<T>` |
| Unidirectional centralized state container | [Shared state management](./state-management.md) | `IStore<TState>`, `IReadonlyStore<TState>`, `IReducer<TState, TAction>` |
| Explicit synchronous and async state transitions | [Asynchronous state machines](./state-machine.md) | `IStateMachine`, `IState`, `IAsyncState` |
| Deterministic step-driven coroutines | [Coroutine scheduling](./coroutine.md) | `ITimeSource`, `IYieldInstruction`, `CoroutinePriority` |
| Layered gameplay and UI pause management | [Pause request stack](./pause.md) | `IPauseStackManager`, `IPauseHandler`, `PauseToken` |

### 4. Resources and runtime facilities

Control asset leases, object reuse, localized text, structured logging, configuration, and host environment state.

| Topic | Guide | Primary APIs |
| --- | --- | --- |
| Reference-counted resource leases | [Resource leases](./resource.md) | `IResourceManager`, `IResourceHandle<T>`, `IResourceLoader<T>` |
| Reusable pooled object lifecycles | [Object pools](./pool.md) | `IObjectPoolSystem`, `IPoolableObject` |
| Multi-table formatted text localization | [Game text localization](./localization.md) | `ILocalizationService`, `ITableLocalizationService`, `ILocalizationTable` |
| Structured logging integration | [Application logging](./logging.md) | `ILogger<T>`, `ILoggerFactory`, `LoggerProperties` |
| Runtime frame monitoring and diagnostic bundles | [Runtime performance monitoring](./runtime-performance.md) | `IRuntimePerformanceMonitor`, `DiagnosticSessionJournal`, `ZipDiagnosticBundleWriter`, `GodotDiagnosticsCoordinator` |
| Application configuration loading | [Application configuration](./configuration.md) | Configuration utilities |
| Host and runtime environment detection | [Host environment](./environment.md) | Environment utilities |

### 5. Functional and utilities

Model explicit success/failure and optional values without exceptions, and reuse tested collection, timing, and formatting helpers.

| Topic | Guide | Primary APIs |
| --- | --- | --- |
| Explicit absence and error values | [Option and Result](./functional.md) | `Option<T>`, `Result`, `Result<T>`, `ResultError` |
| Collection, guard, span, and async helpers | [General extensions](./extensions.md) | Guard, collection, async, and span extensions |
| Fixed-timestep clocks and numeric display | [Utilities and simulation helpers](./utility.md) | `FixedTimestepClock`, `SystemTimeProvider`, `NumericDisplayFormatter` |

## Guidance and boundaries {#guidance}

::: tip Keep domain assemblies lightweight
Reference `GeWuYou.GFramework.Core.Abstractions` (or no framework package at all) in pure domain libraries, and reference `GeWuYou.GFramework.Core` in the composition root or host project. This makes domain types trivial to test without spinning up a host or engine.
:::

::: info Opt-in adoption
You do not need `Architecture` to use `EventBus`, `ICqrsRuntime`, `BindableProperty`, or `Result<T>`. Every facility in Core works either standalone or composed through standard `IServiceCollection`.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Application composition and lifecycle","description":"Build a core-only console host with Architecture, ordered component startup, and deterministic shutdown.","href":"/core/architecture","badge":"Start here"},
  {"title":"Dependency injection","description":"Choose Singleton, Scoped, and Transient lifetimes with standard Microsoft DI.","href":"/core/ioc","badge":"Composition"},
  {"title":"Synchronous event bus","description":"Publish priority-ordered in-process notifications with safe subscription disposal.","href":"/core/events","badge":"Messaging"},
  {"title":"CQRS runtime","description":"Compose request, notification, and stream pipelines with source-generated handler registration.","href":"/core/cqrs","badge":"Messaging"}
]' />
