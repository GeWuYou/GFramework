---
title: "CQRS requests, notifications, and streams"
description: "Configure ICqrsRuntime on standard DI, register handlers via source-generated registries or assembly discovery, and compose request, notification, and stream pipelines."
packages: ["GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Cqrs.Abstractions", "GeWuYou.GFramework.Cqrs.SourceGenerators"]
host: "any-dotnet"
key_apis: ["ICqrsRuntime", "AddCqrsRuntime", "AddScopedCqrsRuntime", "AddCqrsHandlers", "AddCqrsHandlersFromAssembly", "AddCqrsPipelineBehavior", "AddCqrsStreamPipelineBehavior", "AddCqrsPerformanceBehavior", "AddCqrsObservability", "AddCqrsObserver", "IPipelineBehavior<TRequest, TResponse>", "IStreamPipelineBehavior<TRequest, TResponse>", "INotificationPublisher", "SequentialContinueOnExceptionNotificationPublisher", "ICqrsObserver", "CqrsDiagnostics", "PerformanceBehaviorOptions", "CqrsRuntimeModule"]
difficulty: "intermediate"
---

# CQRS requests, notifications, and streams {#overview}

`GeWuYou.GFramework.Cqrs` (`net8.0;net9.0;net10.0`) provides an in-process CQRS runtime built directly on `Microsoft.Extensions.DependencyInjection` and `Microsoft.Extensions.Logging`. It has **no dependency on `Architecture`**—you can install it in any plain .NET host, worker, ASP.NET Core service, or Godot host (or wire it inside `Architecture` via `CqrsRuntimeModule`).

Handlers and behaviors receive all collaborators strictly through constructor injection; the dispatcher never mutates ambient context state per call.

## Three dispatch patterns {#dispatch-patterns}

| Pattern | Runtime call | Message contract | Handler contract | Handler cardinality | Pipeline behaviors |
| --- | --- | --- | --- | --- | --- |
| **Request / Response** | `SendAsync<TResponse>(request, ct)` | `IRequest<TResponse>` | `IRequestHandler<TRequest, TResponse>` | Exactly one (0 throws `InvalidOperationException`) | `IPipelineBehavior<TRequest, TResponse>` |
| **Notification** | `PublishAsync<TNotification>(notification, ct)` | `INotification` | `INotificationHandler<TNotification>` | Zero or more (0 succeeds as no-op) | Notification publisher strategy (`INotificationPublisher`) |
| **Async Stream** | `CreateStream<TResponse>(request, ct)` | `IStreamRequest<TResponse>` | `IStreamRequestHandler<TRequest, TResponse>` | Exactly one (0 throws `InvalidOperationException`) | `IStreamPipelineBehavior<TRequest, TResponse>` |

```mermaid
flowchart LR
    Caller["Caller (Root or DI Scope)"] --> Runtime["ICqrsRuntime (Singleton or Scoped)"]

    Runtime -- "SendAsync(request, ct)" --> ReqOuter["Outer IPipelineBehavior"]
    ReqOuter --> ReqInner["Inner IPipelineBehavior"]
    ReqInner --> ReqHandler["IRequestHandler (1)"]

    Runtime -- "PublishAsync(notification, ct)" --> Pub["INotificationPublisher (Sequential, SequentialContinueOnException, or TaskWhenAll)"]
    Pub --> NotifHandlers["INotificationHandler (0..N)"]

    Runtime -- "CreateStream(request, ct)" --> StreamOuter["Outer IStreamPipelineBehavior"]
    StreamOuter --> StreamHandler["IStreamRequestHandler (1)"]
    StreamHandler -. "Scope stays open during await foreach" .-> Caller
```

## Set up the runtime {#setup}

### Install packages

Install the runtime in the host (and optionally the source generator in projects that declare handlers):

```bash
dotnet add package GeWuYou.GFramework.Cqrs
dotnet add package GeWuYou.GFramework.Cqrs.SourceGenerators
```

Shared message-only assemblies (records implementing `IRequest<TResponse>`, `INotification`, or `IStreamRequest<TResponse>`) can reference only `GeWuYou.GFramework.Cqrs.Abstractions`.

### Choose Singleton vs Scoped runtime

Register **one** runtime mode before building the `ServiceProvider` (calling both or registering twice throws `InvalidOperationException`):

- `services.AddCqrsRuntime(ILoggerFactory? loggerFactory = null)` — registers `ICqrsRuntime` (and forwards `ICqrsTypedRuntime`) as a **Singleton** resolved from the root provider. Suitable when handlers and behaviors depend only on `Singleton` or `Transient` services.
- `services.AddScopedCqrsRuntime(ILoggerFactory? loggerFactory = null)` — registers `ICqrsRuntime` (and forwards `ICqrsTypedRuntime`) as **Scoped**. Required when any handler or pipeline behavior depends on `Scoped` services (such as per-request database contexts or transaction scopes). Resolve `ICqrsRuntime` from each caller scope, never from the root provider.
- Both install a lazy lifetime snapshot (`CqrsLifetimeRegistry`) captured on first dispatch after `BuildServiceProvider()`, covering handlers and behaviors registered before *or after* `AddCqrsRuntime()`. A `Singleton` dispatcher caches only `Singleton` instances; a `Scoped` dispatcher caches `Singleton`/`Scoped` instances within that scope; `Transient` registrations always resolve fresh instances. Direct `CqrsRuntimeFactory.CreateRuntime(provider)` calls without these extensions fail closed and never cache handler or behavior instances.
- Inside `Architecture`, you can call the same `IServiceCollection` extensions directly in `ConfigureServices`, or call `services.AddModule(new CqrsRuntimeModule(assemblies))` for the default singleton runtime.

### Typed dispatch and opt-in generated mediator

- Inject `ICqrsTypedRuntime` (or call `CqrsRuntimeExtensions` `runtime.SendAsync<TRequest, TResponse>(request, ct)` / `runtime.CreateStream<TRequest, TResponse>(request, ct)`) to bypass runtime `GetType()` and dictionary lookups when the concrete message type is known at compile time.
- Add `[assembly: GenerateCqrsMediator]` (optional `TypeName` and `Namespace`) to emit a public monomorphized `CqrsMediator` implementing `ICqrsTypedRuntime` with concrete overloads for publicly accessible requests, notifications, and streams. When targeting a runtime that implements `ICqrsDirectDispatchRuntime`, the generated mediator caches lifetime-safe direct delegates or handler arrays per concrete message type (omitting redundant type/null checks for `sealed` and value-type messages) and falls back to `ICqrsTypedRuntime` / `ICqrsRuntime` after `Dispose()` or for transient, custom-publisher, custom-invoker, collectible, or derived polymorphic messages.
- Use `[CqrsHandlerLifetime(CqrsHandlerLifetime.Singleton | Scoped | Transient)]` on an assembly or handler class to control DI lifetime; class-level overrides assembly-level, defaulting to `Transient`.

### Register handlers: generated registry vs assembly discovery

All handler registration must finish before `BuildServiceProvider()`:

| Strategy | API | How it works | When to choose |
| --- | --- | --- | --- |
| **Source-generated registry (recommended)** | `services.AddCqrsHandlers(GFramework.Generated.Cqrs.CqrsRegistration.CreateRegistry())` | Direct, zero-reflection registration plus pre-warmed request/stream invoker descriptors. Idempotent per registry type per `IServiceCollection`. | Default for all statically referenced application and game assemblies |
| **Assembly discovery** | `services.AddCqrsHandlersFromAssembly(assembly)` / `AddCqrsHandlersFromAssemblies(assemblies)` | Looks for `[CqrsHandlerRegistry]` first; honors `[CqrsReflectionFallback]` targeted types or falls back to deterministic sorted reflection scan (`Transient` handlers). Deduplicates assemblies per `IServiceCollection`. | Dynamically loaded plugin/mod assemblies or when runtime reflection fallback is needed |

#### Registration rollback guarantees

Before invoking a batch of generated registries, `CqrsHandlerRegistrar` snapshots the current `IServiceCollection` descriptors (`services.ToArray()`) and buffers generated invoker descriptors until the batch succeeds:

- If a generated registry throws during registration, `services` is restored to its exact pre-batch descriptors and ordering, and buffered process-wide invoker descriptors are discarded.
- Direct `AddCqrsHandlers(registry)` propagates the exception to the caller after rollback.
- `AddCqrsHandlersFromAssembly(...)` logs a warning after rollback and falls back to reflection scanning for that assembly.
- External side effects performed by a custom registry outside `IServiceCollection` remain the caller's responsibility to clean up.

### Configure notification publishing strategy

By default, `PublishAsync` uses `SequentialNotificationPublisher`, which invokes notification handlers in registration order, stops at the first exception, and takes a zero-allocation fast path when all handlers complete synchronously.

Two additional built-in strategies are available in `GFramework.Cqrs.Extensions`:

- `UseSequentialContinueOnExceptionNotificationPublisher()` (`SequentialContinueOnExceptionNotificationPublisher`): runs every handler strictly in registration order even when one or more handlers fail, then throws an `AggregateException` containing all collected failures in execution order (including when only a single handler fails). When a handler throws `OperationCanceledException` while the caller's `CancellationToken` is cancelled, remaining handlers are not invoked; the `OperationCanceledException` is propagated directly when no earlier failure occurred, or aggregated alongside prior failures into `AggregateException` so earlier errors are not lost. An internal `OperationCanceledException` thrown when the caller's token is not cancelled is treated as a regular handler failure and execution continues.
- `UseTaskWhenAllNotificationPublisher()` (`TaskWhenAllNotificationPublisher`): runs all notification handlers concurrently and waits for every handler to complete. When every handler completes synchronously without error, both `TaskWhenAllNotificationPublisher` and the dispatcher's cached notification slot take a zero-allocation fast path; when any handler throws synchronously or yields asynchronously, all remaining handlers still run, a single failure is preserved as-is, and multiple failures are aggregated into `AggregateException`.

```csharp
using GFramework.Cqrs.Extensions;

services.UseTaskWhenAllNotificationPublisher();
// Or sequential continue-on-exception: services.UseSequentialContinueOnExceptionNotificationPublisher();
// Or explicitly sequential stop-first: services.UseSequentialNotificationPublisher();
// Or custom:                           services.UseNotificationPublisher<MyNotificationPublisher>();
```

Only one `INotificationPublisher` may be registered per container; registering a second strategy throws `InvalidOperationException`.

## Pipelines and scopes {#pipeline}

Register request behaviors with `AddCqrsPipelineBehavior` and stream behaviors with `AddCqrsStreamPipelineBehavior` in **outermost-to-innermost** order:

- Built-in request behaviors in `GFramework.Cqrs.Cqrs.Behaviors`:
  - `LoggingBehavior<TRequest, TResponse>` — logs debug start/completion timing, cancellation warnings, and errors via `ILogger<LoggingBehavior<TRequest, TResponse>>` (falls back to `NullLogger` if no logging is registered).
  - `PerformanceBehavior<TRequest, TResponse>` — monitors request duration using `PerformanceBehaviorOptions` (defaults to `Enabled = true` and `WarningThreshold = 500 ms`). Supports setting `WarningThreshold` / `WarningThresholdMilliseconds`, disabling timing completely with `Enabled = false`, and subscribing to `OnSlowRequest` (`Action<PerformanceBehaviorSlowRequestContext>`) even when warning logs are disabled. Register directly or via `services.AddCqrsPerformanceBehavior(options => ...)`.
  - `ObservabilityBehavior<TRequest, TResponse>` — zero-dependency observability behavior backed by BCL `ActivitySource` and `Meter` (`GFramework.Cqrs.Diagnostics.CqrsDiagnostics`, source/meter name `"GFramework.Cqrs"`) plus registered `IEnumerable<ICqrsObserver>` hooks (`OnRequestStarted`, `OnRequestCompleted`, `OnRequestFailed`). When no `ActivityListener`, `MeterListener`, or `ICqrsObserver` is active, it bypasses instrumentation with zero heap allocations. Register via `services.AddCqrsObservability()` and `services.AddCqrsObserver<TObserver>()` / `services.AddCqrsObserver(instance)`.

```csharp
using GFramework.Cqrs;

services.AddCqrsPerformanceBehavior(options =>
{
    options.WarningThreshold = TimeSpan.FromMilliseconds(200);
    options.OnSlowRequest = ctx => Console.WriteLine($"{ctx.RequestName}: {ctx.ElapsedMilliseconds:F1} ms");
});

services.AddCqrsObservability();
services.AddCqrsObserver<MyCqrsObserver>();
```
- **Open generic parameter constraint**: When registering an open generic behavior such as `typeof(LoggingBehavior<,>)` or `typeof(ScopeBehavior<,>)`, the behavior must have exactly two generic type parameters mapped to `IPipelineBehavior<TRequest, TResponse>` (or `IStreamPipelineBehavior<TRequest, TResponse>`) in exact declaration order; otherwise registration throws `ArgumentException`.
- **Cancellation propagation**: Always forward `cancellationToken` into `next(message, cancellationToken)` inside behaviors and into downstream async calls inside handlers.
- **Scoped lifetime alignment**: Behaviors default to `ServiceLifetime.Transient`. If a behavior or handler depends on a `Scoped` service, register the runtime via `AddScopedCqrsRuntime()`, register the behavior with `ServiceLifetime.Scoped` (or `Transient`), and resolve `ICqrsRuntime` from the caller's `AsyncServiceScope`. For `CreateStream`, keep that scope open until `await foreach` completes.

<<< ../../Samples/CqrsPipelineDemo/Program.cs#scoped-pipeline

Run the sample to verify generated registration, open-generic behaviors, and scope disposal:

```bash
dotnet run --project Samples/CqrsPipelineDemo -c Release
```

`CQRS_PIPELINE_PASS` confirms that the generated handler returned `5`, `ScopeBehavior<,>` ran once inside the caller scope, and `RequestScope` was disposed immediately when the scope exited.

## Key API and contracts {#api-reference}

| API | Namespace | Responsibility | Lifetime / Threading contract |
| --- | --- | --- | --- |
| `ICqrsRuntime` / `ICqrsTypedRuntime` | `GFramework.Cqrs.Abstractions.Cqrs` | Dispatches `SendAsync`, `PublishAsync`, `CreateStream`, plus statically typed zero-lookup overloads | Thread-safe for concurrent dispatch when handlers/behaviors are stateless or properly scoped |
| `ICqrsDirectDispatchRuntime` / `CqrsDirectNotificationMode` | `GFramework.Cqrs.Abstractions.Cqrs` | Low-level direct dispatch cache probe contract consumed by generated `CqrsMediator` (`EditorBrowsable(Never)`) | Exposes handles only when undisposed, non-collectible, cacheable by lifetime, and without custom invokers/publishers |
| `CqrsHandlerLifetimeAttribute` | `GFramework.Cqrs.Abstractions.Cqrs` | Configures handler DI lifetime at assembly or class level | Class overrides assembly; defaults to `Transient` |
| `GenerateCqrsMediatorAttribute` | `GFramework.Cqrs.Abstractions.Cqrs` | Opts into generating a concrete monomorphized `CqrsMediator` | Assembly-level only; defaults to `GFramework.Generated.Cqrs.CqrsMediator` |
| `AddCqrsRuntime` / `AddScopedCqrsRuntime` | `GFramework.Cqrs` | Registers `ICqrsRuntime`, `ICqrsTypedRuntime`, and the lifetime snapshot | Mutually exclusive; duplicate registration throws `InvalidOperationException` |
| `AddCqrsHandlers(ICqrsHandlerRegistry)` | `GFramework.Cqrs` | Registers source-generated handler registry without assembly scan | Idempotent per registry type per `IServiceCollection`; rolls back descriptors on error |
| `AddCqrsHandlersFromAssembly(Assembly)` | `GFramework.Cqrs` | Discovers generated registry or falls back to reflection scan | Deduplicates assemblies per collection; registers handlers as `Transient` |
| `AddCqrsPipelineBehavior` / `AddCqrsStreamPipelineBehavior` | `GFramework.Cqrs` | Registers closed or open generic behaviors | Executed outermost to innermost; open generics must preserve `<TRequest, TResponse>` order |
| `AddCqrsPerformanceBehavior` / `PerformanceBehaviorOptions` | `GFramework.Cqrs` / `GFramework.Cqrs.Cqrs.Behaviors` | Configures threshold, enable toggle, and `OnSlowRequest` callback for `PerformanceBehavior<,>` | Options registered as Singleton; behavior defaults to `Transient`; `Enabled = false` bypasses timing |
| `AddCqrsObservability` / `AddCqrsObserver` / `CqrsDiagnostics` | `GFramework.Cqrs` / `GFramework.Cqrs.Diagnostics` | Enables built-in `ActivitySource`, `Meter`, and `ICqrsObserver` lifecycle hooks with zero extra packages | Zero allocation when no listeners/observers are attached; observer callback errors are isolated and logged |
| `ICqrsObserver` / `CqrsExecutionContext` | `GFramework.Cqrs.Abstractions.Cqrs` | Lightweight `netstandard2.1` observer contract for request start/completion/failure | Struct context avoids heap allocation; observers must be thread-safe |
| `UseTaskWhenAllNotificationPublisher` / `UseSequentialNotificationPublisher` / `UseSequentialContinueOnExceptionNotificationPublisher` | `GFramework.Cqrs.Extensions` | Selects single `INotificationPublisher` strategy | Single registration per container; defaults to sequential stop-on-first-error when omitted |

## Common pitfalls {#pitfalls}

::: danger Do not resolve `AddScopedCqrsRuntime` from the root provider
With `ValidateScopes = true`, resolving a scoped `ICqrsRuntime` from the root `ServiceProvider` throws `InvalidOperationException`. Always create a scope via `CreateScope()` / `CreateAsyncScope()` and resolve `ICqrsRuntime` from `scope.ServiceProvider`.
:::

::: warning Keep caller scopes alive through full stream enumeration
`CreateStream` does not buffer elements eagerly. Disposing the DI scope before `await foreach` finishes disposes scoped dependencies while the stream handler is still running.
:::

::: warning Zero request handlers is an error; zero notification handlers is valid
`SendAsync` and `CreateStream` require a registered handler and return a faulted `ValueTask` / throw `InvalidOperationException` when none exists. `PublishAsync` treats zero `INotificationHandler<T>` registrations as a valid no-op.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"CQRS handler registry generator","description":"Set up compile-time registry generation across host and separate handler libraries.","href":"/source-generators/cqrs-handler-registry-generator","badge":"Source Generator"},
  {"title":"Write requests (Command)","description":"Structure write requests, Unit responses, and persistence ordering.","href":"/core/command","badge":"Modeling"},
  {"title":"Read requests (Query)","description":"Build side-effect-free query and async stream handlers.","href":"/core/query","badge":"Modeling"},
  {"title":"Synchronous event bus","description":"Compare in-process synchronous events with async CQRS notifications.","href":"/core/events","badge":"Messaging"}
]' />
