---
title: "CQRS Requests, Notifications, and Streams"
description: "Separate Commands, Queries, Notifications, and Streams cleanly, use zero-reflection AOT dispatch with ICqrsTypedRuntime, configure v4.0 PerformanceBehavior, enable native ActivitySource/Meter observability, and handle multi-handler failures cleanly."
doc_type: "manual"
packages: ["GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Cqrs.Abstractions", "GeWuYou.GFramework.Cqrs.SourceGenerators"]
host: "any-dotnet"
key_apis: ["ICqrsRuntime", "ICqrsTypedRuntime", "AddCqrsRuntime", "AddScopedCqrsRuntime", "AddCqrsHandlers", "AddCqrsRequestHandler", "AddCqrsNotificationHandler", "AddCqrsStreamRequestHandler", "AddCqrsPipelineBehavior", "AddCqrsStreamPipelineBehavior", "AddCqrsPerformanceBehavior", "PerformanceBehaviorOptions", "AddCqrsObservability", "AddCqrsObserver", "ICqrsObserver", "CqrsDiagnostics", "SequentialContinueOnExceptionNotificationPublisher", "CqrsRuntimeModule"]
difficulty: "intermediate"
---

# CQRS Requests, Notifications, and Streams {#overview}

Once your game grows discrete gameplay actions—buying an item from a shop, crafting gear, saving a campaign slot, validating an authoritative multiplayer command, or streaming lobby search results—calling a method directly is only half the story. Every action also needs validation, timing checks, logging, tracing, error telemetry, and sometimes its own DI scope or unit of work. Copy-pasting that cross-cutting boilerplate into every UI button handler couples your presentation layer directly to domain services and turns maintenance into a slog.

`GeWuYou.GFramework.Cqrs` (`net8.0;net9.0;net10.0`) is an in-process CQRS runtime built directly on `Microsoft.Extensions.DependencyInjection` and `Microsoft.Extensions.Logging`. It has **zero dependency on `Architecture`**—use it in plain .NET consoles, authoritative game servers, or Godot hosts—and pairs with source generation for full **NativeAOT, zero-reflection** dispatch.

## When to Use vs When Not to Use {#when-to-use}

CQRS shines at discrete, high-value gameplay boundaries—it is **never** meant to replace ordinary method calls:

- **Use CQRS for:**
  - **Discrete write intents (Commands)**: crafting items, spending currency, completing quests, saving a slot, executing authoritative server commands—anywhere you want consistent validation, logging, slow-request alerts, or tracing middleware.
  - **Queries and async streams with cross-cutting needs or I/O**: filtered lobby listings, streaming match history, or catalog lookups.
  - **Async multicast notifications**: post-match settlement that concurrently triggers save persistence, telemetry reporting, and achievement unlocks involving async I/O.
- **Do NOT use CQRS for:**
  - **60Hz character movement, physics steps, collision resolution, projectile updates, or per-frame input polling**: pushing tight real-time simulation ticks through a CQRS pipeline adds unnecessary indirection and latency. Keep hot loops in direct methods, `FixedTimestepClock`, or [Arch ECS](../ecs/arch.md).
  - **Pure synchronous facts or input interception**: when you don't need async completion or return values, the [Synchronous Event Bus](./events.md) is leaner and more direct.

## Four Message Mental Models {#dispatch-patterns}

CQRS separates intents into clear contracts (write Commands and read Queries share the request/response runtime pipe; they differ in semantic intent and whether they mutate state):

| Mental Model | Runtime Call | Message Contract | Handler Contract | Handler Count | Middleware / Strategy |
| --- | --- | --- | --- | --- | --- |
| **Command (write)** | `SendAsync<TResponse>(cmd, ct)` | `IRequest<TResponse>` / `IRequest<Unit>` | `IRequestHandler<TRequest, TResponse>` | Exactly 1 required | `IPipelineBehavior<TRequest, TResponse>` |
| **Query (read)** | `SendAsync<TResponse>(query, ct)` | `IRequest<TResponse>` | `IRequestHandler<TRequest, TResponse>` | Exactly 1 required | `IPipelineBehavior<TRequest, TResponse>` |
| **Notification (async broadcast)** | `PublishAsync<TNotification>(evt, ct)` | `INotification` | `INotificationHandler<TNotification>` | 0 or more (0 is valid) | `INotificationPublisher` |
| **Stream (async pull)** | `CreateStream<TResponse>(req, ct)` | `IStreamRequest<TResponse>` | `IStreamRequestHandler<TRequest, TResponse>` | Exactly 1 required | `IStreamPipelineBehavior<TRequest, TResponse>` |

```mermaid
flowchart LR
    Caller["Caller (Root container or DI scope)"] --> Runtime["ICqrsRuntime / ICqrsTypedRuntime"]

    Runtime -- "SendAsync(cmd / query, ct)" --> ReqOuter["Outer IPipelineBehavior (Logging / Perf / Observability)"]
    ReqOuter --> ReqInner["Inner IPipelineBehavior (Validation / Scope)"]
    ReqInner --> ReqHandler["IRequestHandler (1)"]

    Runtime -- "PublishAsync(notification, ct)" --> Pub["INotificationPublisher (Sequential / ContinueOnException / TaskWhenAll)"]
    Pub --> NotifHandlers["INotificationHandler (0..N)"]

    Runtime -- "CreateStream(req, ct)" --> StreamOuter["Outer IStreamPipelineBehavior"]
    StreamOuter --> StreamHandler["IStreamRequestHandler (1)"]
    StreamHandler -. "Scope stays open during await foreach" .-> Caller
```

## Setup and AOT Typed Dispatch {#setup}

### Install NuGet Packages

Install the runtime in your host project and the source generator in projects declaring handlers for zero-reflection compile-time registration:

```bash
dotnet add package GeWuYou.GFramework.Cqrs
dotnet add package GeWuYou.GFramework.Cqrs.SourceGenerators
```

Shared domain assemblies that declare only message contracts (`IRequest<TResponse>`, `INotification`, `IStreamRequest<TResponse>`) need only `GeWuYou.GFramework.Cqrs.Abstractions`.

### Choose Singleton or Scoped Runtime

Pick **one** runtime mode before building your `ServiceProvider` (calling both or repeating throws `InvalidOperationException`):

- `services.AddCqrsRuntime(ILoggerFactory? loggerFactory = null)`: Registers a **Singleton** `ICqrsRuntime` (and forwards `ICqrsTypedRuntime`). Ideal for game clients and hosts whose handlers depend only on `Singleton` or `Transient` services.
- `services.AddScopedCqrsRuntime(ILoggerFactory? loggerFactory = null)`: Registers a **Scoped** `ICqrsRuntime` (and forwards `ICqrsTypedRuntime`). Required whenever handlers or behaviors depend on `Scoped` services (such as a per-request unit of work or database context). Always resolve it from a caller scope—never from the root provider.
- Inside `Architecture`, call these extensions directly in `ConfigureServices`, or install the default singleton runtime via `services.AddModule(new CqrsRuntimeModule(CqrsRegistration.CreateRegistry()))`.

Both modes install an immutable lifetime snapshot (`CqrsLifetimeRegistry`) on first dispatch: the `Singleton` dispatcher caches only `Singleton` instances, the `Scoped` dispatcher caches `Singleton` and `Scoped` instances, and `Transient` handlers/behaviors are always resolved fresh.

### AOT Typed Dispatch (`ICqrsTypedRuntime`) and Generated Registries

`GeWuYou.GFramework.Cqrs` ships with `<IsAotCompatible>true</IsAotCompatible>`. For trimmed and NativeAOT builds, eliminate reflection in two steps:

1. **Register handlers with the source-generated registry or explicit typed APIs**: Call `services.AddCqrsHandlers(GFramework.Generated.Cqrs.CqrsRegistration.CreateRegistry())` to register every handler without assembly scanning and pre-warm typed invoker descriptors. For dynamic or manually composed handlers (such as third-party plugins or tests), call the explicit AOT-safe registration extensions `AddCqrsRequestHandler<TRequest, TResponse, THandler>()`, `AddCqrsNotificationHandler<TNotification, THandler>()`, and `AddCqrsStreamRequestHandler<TRequest, TResponse, THandler>()` (or their factory overloads).
2. **Prefer `ICqrsTypedRuntime` at call sites**: When the concrete message type is known at compile time, inject `ICqrsTypedRuntime` (or call `runtime.SendAsync<TRequest, TResponse>(request, ct)` / `runtime.CreateStream<TRequest, TResponse>(request, ct)`) to skip runtime `GetType()` and dictionary lookups and hit static generic dispatch slots directly.

You can also opt into two compile-time attributes:

- `[assembly: GenerateCqrsMediator]` (optional `TypeName`, `Namespace`): Emits a monomorphized `CqrsMediator` implementing `ICqrsTypedRuntime` with concrete overloads and cached direct dispatch delegates for public messages, automatically falling back for `Transient` lifetimes, custom publishers, or non-`sealed` derived types.
- `[CqrsHandlerLifetime(CqrsHandlerLifetime.Singleton | Scoped | Transient)]`: Declares handler DI lifetime at the assembly or class level (class overrides assembly; default is `Transient`).

#### Registration Rollback Guarantee

Before executing a generated registry, `CqrsHandlerRegistrar` snapshots `IServiceCollection` and stages process-level invoker descriptors: if registration throws partway through, every appended descriptor is cleanly rolled back so partial registrations never leak into the container.

### Notification Publishers and Fault-Tolerant Sequential Delivery

By default, `PublishAsync` uses `SequentialNotificationPublisher`: handlers run in registration order and stop on the first exception (with a zero-allocation fast path when all handlers complete synchronously).

When multiple independent listeners react to a broadcast (for example, post-match settlement updating achievements, telemetry, and shop rotation), switch publishers via `GFramework.Cqrs.Extensions`:

- **`UseSequentialContinueOnExceptionNotificationPublisher()`** (`SequentialContinueOnExceptionNotificationPublisher`): Runs **every** handler in registration order even when one or more throw, then aggregates all failures in execution order into an `AggregateException` (even if only a single handler failed). If the caller's `CancellationToken` is canceled and triggers `OperationCanceledException`, remaining handlers are skipped immediately (propagating the cancellation directly if no prior handler failed, or bundling it into `AggregateException` alongside earlier failures so nothing is lost).
- **`UseTaskWhenAllNotificationPublisher()`** (`TaskWhenAllNotificationPublisher`): Starts all handlers concurrently and awaits them all; a single failure rethrows as-is, while multiple failures aggregate into `AggregateException`.

```csharp
using GFramework.Cqrs.Extensions;

// Let every post-match listener attempt to run, then report any failures together:
services.UseSequentialContinueOnExceptionNotificationPublisher();

// Or parallel execution:          services.UseTaskWhenAllNotificationPublisher();
// Or explicit stop-on-first:      services.UseSequentialNotificationPublisher();
// Or a custom publisher:          services.UseNotificationPublisher<MyNotificationPublisher>();
```

Only one `INotificationPublisher` may be registered per container; duplicate registrations throw `InvalidOperationException`.

## Pipelines, Observability, and Scopes {#pipeline}

Register request and stream behaviors from **outermost to innermost** with `AddCqrsPipelineBehavior` and `AddCqrsStreamPipelineBehavior`. v4.0 includes three built-in request behaviors in `GFramework.Cqrs.Cqrs.Behaviors`:

### 1. Logging and Configurable Slow-Request Monitoring (`PerformanceBehavior`)

- **`LoggingBehavior<TRequest, TResponse>`**: Logs request start, elapsed duration, cancellation warnings, and unhandled exceptions via `ILogger<LoggingBehavior<TRequest, TResponse>>` (falls back to `NullLogger` when no logging is configured).
- **`PerformanceBehavior<TRequest, TResponse>`**: Monitors request duration via `PerformanceBehaviorOptions`:
  - Defaults to `Enabled = true` and `WarningThreshold = 500 ms` (`PerformanceBehaviorOptions.DefaultWarningThreshold`).
  - Adjust thresholds via `WarningThreshold` (`TimeSpan`) or `WarningThresholdMilliseconds` (`double`), or set `Enabled = false` to bypass timing and callbacks entirely.
  - Hook `OnSlowRequest` (`Action<PerformanceBehaviorSlowRequestContext>`) to trigger custom alerts or in-game profiling overlays—fires even when `Warning` logs are disabled, with callback exceptions safely isolated.

### 2. Native Zero-Dependency Observability (`ObservabilityBehavior`, `ICqrsObserver`, `CqrsDiagnostics`)

`ObservabilityBehavior<TRequest, TResponse>` builds directly on .NET BCL `ActivitySource` and `Meter` (`GFramework.Cqrs.Diagnostics.CqrsDiagnostics`, both named `"GFramework.Cqrs"`), requiring **zero external OpenTelemetry NuGet packages**:

- **Built-in metrics & tracing**: Records `gframework.cqrs.requests` (request counter), `gframework.cqrs.request.errors` (error/cancellation counter), `gframework.cqrs.request.duration` (millisecond histogram), plus `Activity` spans tagged with `cqrs.request.type`, `cqrs.response.type`, `cqrs.outcome` (`success` / `cancelled` / `error`), and `error.type`. To export to OpenTelemetry, simply add `"GFramework.Cqrs"` as an activity and meter source.
- **Lightweight custom observers (`ICqrsObserver`)**: Register one or more observers via `services.AddCqrsObserver<TObserver>()` or `services.AddCqrsObserver(instance)` implementing `OnRequestStarted`, `OnRequestCompleted`, and `OnRequestFailed` (receiving the value-type `CqrsExecutionContext` with zero heap allocation and isolated exception handling).
- **Zero-overhead fast path**: When no `ICqrsObserver` is registered and no `ActivityListener` or `MeterListener` is attached, `ObservabilityBehavior` takes a zero-allocation passthrough path.

```csharp
using System;
using GFramework.Cqrs;
using GFramework.Cqrs.Abstractions.Cqrs;
using Microsoft.Extensions.DependencyInjection;

static void ConfigureCqrsMonitoring(IServiceCollection services)
{
    services.AddCqrsPerformanceBehavior(options =>
    {
        options.WarningThreshold = TimeSpan.FromMilliseconds(100);
        options.OnSlowRequest = ctx =>
            Console.WriteLine($"[Slow CQRS] {ctx.RequestName}: {ctx.ElapsedMilliseconds:F1} ms");
    });

    services.AddCqrsObservability();
    services.AddCqrsObserver<GameplayTelemetryObserver>();
}

public sealed class GameplayTelemetryObserver : ICqrsObserver
{
    public void OnRequestStarted(CqrsExecutionContext context) { }

    public void OnRequestCompleted(CqrsExecutionContext context, TimeSpan elapsed)
        => Console.WriteLine($"[CQRS OK] {context.RequestName} in {elapsed.TotalMilliseconds:F1} ms");

    public void OnRequestFailed(CqrsExecutionContext context, TimeSpan elapsed, Exception exception)
        => Console.WriteLine($"[CQRS ERR] {context.RequestName}: {exception.Message}");
}
```

### 3. Open-Generic Rules and Scope Alignment

- **Open-generic mapping**: Open-generic behaviors (such as `typeof(LoggingBehavior<,>)`) must declare exactly two generic parameters mapped in declaration order to `IPipelineBehavior<TRequest, TResponse>` (or `IStreamPipelineBehavior<TRequest, TResponse>`); otherwise registration throws `ArgumentException`.
- **Cancellation forwarding**: Always pass `cancellationToken` verbatim to `next(message, cancellationToken)` and downstream async calls.
- **End-to-end runnable sample**: `Samples/CqrsPipelineDemo/Program.cs` demonstrates generated registration, open-generic behaviors, and caller scope disposal:

<<< ../../Samples/CqrsPipelineDemo/Program.cs#scoped-pipeline

Run the sample to verify end-to-end pipeline execution:

```bash
dotnet run --project Samples/CqrsPipelineDemo -c Release
```

Seeing `CQRS_PIPELINE_PASS` confirms the generated handler returned `5`, `ScopeBehavior<,>` ran once inside the caller scope, and `RequestScope` was disposed cleanly when the scope exited.

## Key API and Contracts {#api-reference}

| API | Namespace | Responsibility | Lifecycle & Threading Contract |
| --- | --- | --- | --- |
| `ICqrsRuntime` / `ICqrsTypedRuntime` | `GFramework.Cqrs.Abstractions.Cqrs` | Dispatches `SendAsync`, `PublishAsync`, `CreateStream`, plus static-generic zero-lookup overloads | Safe for concurrent calls when handlers/behaviors avoid shared mutable state or use isolated scopes |
| `AddCqrsRuntime` / `AddScopedCqrsRuntime` | `GFramework.Cqrs` | Registers Singleton or Scoped runtime plus immutable lifetime snapshot | Mutually exclusive; duplicate registration throws `InvalidOperationException` |
| `AddCqrsHandlers(ICqrsHandlerRegistry)` | `GFramework.Cqrs` | Zero-reflection registration of source-generated handler registries (NativeAOT default) | Idempotent per registry type on the same `IServiceCollection`; rolls back on error |
| `AddCqrsRequestHandler` / `AddCqrsNotificationHandler` / `AddCqrsStreamRequestHandler` | `GFramework.Cqrs` | Explicit AOT-safe typed handler registration (type or factory overload) | Registers DI service and pre-warms typed invoker binding without reflection |
| `AddCqrsPipelineBehavior` / `AddCqrsStreamPipelineBehavior` | `GFramework.Cqrs` | Registers closed or open-generic pipeline behaviors | Executes outermost-to-innermost; defaults to `Transient` |
| `AddCqrsPerformanceBehavior` / `PerformanceBehaviorOptions` | `GFramework.Cqrs` / `GFramework.Cqrs.Cqrs.Behaviors` | Configures slow-request threshold, toggle, and `OnSlowRequest` callback | Options registered as Singleton; `Enabled = false` bypasses timing completely |
| `AddCqrsObservability` / `AddCqrsObserver` / `CqrsDiagnostics` | `GFramework.Cqrs` / `GFramework.Cqrs.Diagnostics` | Zero-dependency `ActivitySource`, `Meter`, and `ICqrsObserver` telemetry pipeline | Zero allocation when unmonitored; observer exceptions are isolated |
| `UseSequentialContinueOnExceptionNotificationPublisher` / `UseTaskWhenAllNotificationPublisher` / `UseSequentialNotificationPublisher` | `GFramework.Cqrs.Extensions` | Selects the container's single `INotificationPublisher` strategy | Only one publisher allowed per container; defaults to sequential stop-on-first |

## Common Pitfalls {#pitfalls}

::: danger Never resolve `AddScopedCqrsRuntime` from the root container
With `ValidateScopes = true`, resolving a Scoped `ICqrsRuntime` directly from the root `ServiceProvider` throws `InvalidOperationException`. Always create a scope with `CreateScope()` / `CreateAsyncScope()` and resolve from `scope.ServiceProvider`.
:::

::: warning Never route 60Hz movement or physics ticks through CQRS
Per-frame movement, collision, and projectile updates belong in tight direct loops. Pushing them through CQRS middleware adds overhead and obscures frame ordering. Reserve CQRS for discrete commands, async queries, and multi-subsystem async notifications.
:::

::: warning Keep DI scopes alive for the entire `CreateStream` enumeration
`CreateStream` pulls items lazily instead of buffering everything upfront. Disposing the caller's DI scope before `await foreach` completes causes subsequent iterations to hit disposed Scoped dependencies.
:::

::: warning Missing request handlers throw; missing notification handlers are a valid no-op
`SendAsync` and `CreateStream` require a registered handler and throw `InvalidOperationException` if none exists. `PublishAsync` with zero `INotificationHandler<T>` listeners completes silently—ideal for optional modules like telemetry.
:::

## Next Steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"CQRS Handler Registry Generator","description":"Configure zero-reflection compile-time registries and monomorphized CqrsMediator emission.","href":"/source-generators/cqrs-handler-registry-generator.html","badge":"Source Generators"},
  {"title":"Commands","description":"Structure write intents, Unit responses, and persistence boundaries.","href":"/core/command.html","badge":"Modeling"},
  {"title":"Queries","description":"Author side-effect-free single-value queries and async streams.","href":"/core/query.html","badge":"Modeling"},
  {"title":"Synchronous Event Bus and Lightweight Events","description":"Compare in-process synchronous broadcasts against async CQRS notifications.","href":"/core/events.html","badge":"Messaging"}
]' />
