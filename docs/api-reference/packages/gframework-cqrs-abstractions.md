---
title: "GFramework.Cqrs.Abstractions API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Cqrs.Abstractions."
packages:
  - "GeWuYou.GFramework.Cqrs.Abstractions"
doc_type: "reference"
generated: true
---

# GFramework.Cqrs.Abstractions {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Cqrs.Abstractions` |
| Assembly | `GFramework.Cqrs.Abstractions` |
| Target Frameworks | `netstandard2.1` |
| Namespaces | 3 |
| Documented Types | 25 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-cqrs-abstractions) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Cqrs.Abstractions.Cqrs`](#ns-gframework-cqrs-abstractions-cqrs) | 23 |
| [`GFramework.Cqrs.Abstractions.Cqrs.Notification`](#ns-gframework-cqrs-abstractions-cqrs-notification) | 1 |
| [`GFramework.Cqrs.Abstractions.Cqrs.Request`](#ns-gframework-cqrs-abstractions-cqrs-request) | 1 |

## `GFramework.Cqrs.Abstractions.Cqrs` {#ns-gframework-cqrs-abstractions-cqrs}

### `CqrsDirectNotificationMode` {#type-gframework-cqrs-abstractions-cqrs-cqrsdirectnotificationmode}

`public enum CqrsDirectNotificationMode`

Identifies the built-in notification dispatch strategy that a generated mediator may inline directly without allocating a publish context or invoking an `INotificationPublisher` abstraction.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `None` | No inline strategy is available; callers must delegate to the runtime `ICqrsRuntime.PublishAsync<T>(TMethod, CancellationToken)` path. |
| Field | `Sequential` | Invoke handlers sequentially in registration order and stop on the first failure. |
| Field | `TaskWhenAll` | Start every handler and complete only after all handlers finish, aggregating multiple failures into an `AggregateException`. |

### `CqrsExecutionContext` {#type-gframework-cqrs-abstractions-cqrs-cqrsexecutioncontext}

`public readonly struct CqrsExecutionContext`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsExecutionContext(string requestName, Type requestType, Type responseType)` | — |
| Property | `string RequestName { get; }` | — |
| Property | `Type RequestType { get; }` | — |
| Property | `Type ResponseType { get; }` | — |

### `CqrsHandlerLifetime` {#type-gframework-cqrs-abstractions-cqrs-cqrshandlerlifetime}

`public enum CqrsHandlerLifetime`

Specifies the dependency injection lifetime used when registering a CQRS handler.

> Unannotated handlers default to `CqrsHandlerLifetime.Transient` for backward compatibility.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Scoped` | Reuses a single handler instance within one DI scope. |
| Field | `Singleton` | Reuses a single handler instance for the lifetime of the root service provider. |
| Field | `Transient` | Creates a new handler instance for every dispatch resolution (default). |

### `CqrsHandlerLifetimeAttribute` {#type-gframework-cqrs-abstractions-cqrs-cqrshandlerlifetimeattribute}

`public sealed class CqrsHandlerLifetimeAttribute`

Declares the DI lifetime used to register CQRS handlers at assembly or class level.

> Class-level declarations override assembly-level declarations. Handlers without an annotation default to `CqrsHandlerLifetime.Transient`. Use `CqrsHandlerLifetime.Singleton` or `CqrsHandlerLifetime.Scoped` only for handlers whose dependencies and thread-safety guarantees match that lifetime.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsHandlerLifetimeAttribute(CqrsHandlerLifetime lifetime)` | Declares the DI lifetime used to register CQRS handlers at assembly or class level. |
| Property | `CqrsHandlerLifetime Lifetime { get; }` | Gets the configured handler DI lifetime. |

### `CqrsRuntimeExtensions` {#type-gframework-cqrs-abstractions-cqrs-cqrsruntimeextensions}

`public static class CqrsRuntimeExtensions`

Provides statically typed dispatch extensions for `ICqrsRuntime`.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IAsyncEnumerable<TResponse> CreateStream<TRequest, TResponse>(ICqrsRuntime runtime, TRequest request, CancellationToken cancellationToken)` | Creates a response stream for a statically typed request through `ICqrsTypedRuntime` when implemented by `runtime`, falling back to `ICqrsRuntime.CreateStream<T>(IStreamRequest<TMethod>, CancellationToken)` otherwise. Returns: The response sequence. |
| Method | `ValueTask<TResponse> SendAsync<TRequest, TResponse>(ICqrsRuntime runtime, TRequest request, CancellationToken cancellationToken)` | Dispatches a statically typed request through `ICqrsTypedRuntime` when implemented by `runtime`, falling back to `ICqrsRuntime.SendAsync<T>(IRequest<TMethod>, CancellationToken)` otherwise. Returns: The handler response. |

### `GenerateCqrsMediatorAttribute` {#type-gframework-cqrs-abstractions-cqrs-generatecqrsmediatorattribute}

`public sealed class GenerateCqrsMediatorAttribute`

Opts the assembly into generating a concrete, monomorphized CQRS mediator implementing `ICqrsTypedRuntime` with direct overloads for accessible requests, notifications, and streams.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GenerateCqrsMediatorAttribute()` | — |
| Property | `string? Namespace { get; set; }` | Gets or sets the generated mediator namespace. Defaults to `GFramework.Generated.Cqrs`. |
| Property | `string? TypeName { get; set; }` | Gets or sets the generated mediator type name. Defaults to `CqrsMediator`. |

### `ICqrsDirectDispatchRuntime` {#type-gframework-cqrs-abstractions-cqrs-icqrsdirectdispatchruntime}

`public interface ICqrsDirectDispatchRuntime`

Extends `ICqrsTypedRuntime` with low-level direct dispatch cache probes intended for source-generated concrete mediators.

> Implementations may expose cached handler references or pre-wired delegates only when lifetime, disposal, custom invoker, and collectible-assembly unload safety invariants remain intact. Callers must check `ICqrsDirectDispatchRuntime.IsDisposed` before reusing any cached reference and fall back to `ICqrsTypedRuntime` or `ICqrsRuntime` whenever a probe returns `false`.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsDisposed { get; }` | Gets a value indicating whether the runtime instance has been disposed and cached references must no longer be used. |
| Method | `bool TryGetDirectNotificationHandlers<TNotification>(out INotificationHandler<TNotification>[]? handlers, out CqrsDirectNotificationMode mode)` | Attempts to obtain a cached notification handler snapshot and its built-in dispatch mode for direct execution. Returns: `true` if direct notification dispatch may be used; otherwise `false`. |
| Method | `bool TryGetDirectRequestDelegate<TRequest, TResponse>(out Func<TRequest, CancellationToken, ValueTask<TResponse>>? invoker)` | Attempts to obtain a cached, lifetime-safe, pre-wired request delegate for the exact concrete request type. Returns: `true` if a cacheable direct delegate was obtained; otherwise `false`. |
| Method | `bool TryGetDirectStreamDelegate<TRequest, TResponse>(out Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>>? invoker)` | Attempts to obtain a cached, lifetime-safe, pre-wired stream delegate for the exact concrete stream request type. Returns: `true` if a cacheable direct delegate was obtained; otherwise `false`. |

### `ICqrsHandlerRegistrar` {#type-gframework-cqrs-abstractions-cqrs-icqrshandlerregistrar}

`public interface ICqrsHandlerRegistrar`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void RegisterHandlers(IEnumerable<Assembly> assemblies)` | — |

### `ICqrsObserver` {#type-gframework-cqrs-abstractions-cqrs-icqrsobserver}

`public interface ICqrsObserver`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void OnRequestCompleted(CqrsExecutionContext context, TimeSpan elapsed)` | — |
| Method | `void OnRequestFailed(CqrsExecutionContext context, TimeSpan elapsed, Exception exception)` | — |
| Method | `void OnRequestStarted(CqrsExecutionContext context)` | — |

### `ICqrsRuntime` {#type-gframework-cqrs-abstractions-cqrs-icqrsruntime}

`public interface ICqrsRuntime`

Dispatches requests, notifications and streams using explicitly registered standard DI handlers.

> Handlers and behaviors receive dependencies through constructors, never through per-dispatch context mutation.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken)` | Creates a response stream whose caller-owned DI scope must remain alive throughout enumeration. Returns: The response sequence. |
| Method | `ValueTask PublishAsync<TNotification>(TNotification notification, CancellationToken cancellationToken)` | Publishes to the configured notification strategy; zero handlers is valid. Returns: Completion of the configured strategy. |
| Method | `ValueTask<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken)` | Resolves and invokes one request handler through the configured pipeline. Returns: The handler response. |

### `ICqrsTypedRuntime` {#type-gframework-cqrs-abstractions-cqrs-icqrstypedruntime}

`public interface ICqrsTypedRuntime`

Extends `ICqrsRuntime` with statically typed dispatch overloads that avoid runtime type discovery.

> Callers that know the concrete request type at compile time can invoke these overloads to bypass polymorphic dispatch lookups while preserving the same lifetime and pipeline semantics as `ICqrsRuntime`.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IAsyncEnumerable<TResponse> CreateStream<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken)` | Creates a response stream using the statically known stream request type. Returns: The response sequence. |
| Method | `ValueTask<TResponse> SendAsync<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken)` | Resolves and invokes one request handler using the statically known request type. Returns: The handler response. |

### `IInput` {#type-gframework-cqrs-abstractions-cqrs-iinput}

`public interface IInput`

### `INotification` {#type-gframework-cqrs-abstractions-cqrs-inotification}

`public interface INotification`

### `INotificationHandler<TNotification>` {#type-gframework-cqrs-abstractions-cqrs-inotificationhandler-1}

`public interface INotificationHandler<TNotification>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ValueTask Handle(TNotification notification, CancellationToken cancellationToken)` | — |

### `IPipelineBehavior<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-ipipelinebehavior-2}

`public interface IPipelineBehavior<TRequest, TResponse>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ValueTask<TResponse> Handle(TRequest message, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | — |

### `IRequest<TResponse>` {#type-gframework-cqrs-abstractions-cqrs-irequest-1}

`public interface IRequest<TResponse>`

### `IRequestHandler<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-irequesthandler-2}

`public interface IRequestHandler<TRequest, TResponse>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ValueTask<TResponse> Handle(TRequest request, CancellationToken cancellationToken)` | — |

### `IStreamPipelineBehavior<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-istreampipelinebehavior-2}

`public interface IStreamPipelineBehavior<TRequest, TResponse>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IAsyncEnumerable<TResponse> Handle(TRequest message, StreamMessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | — |

### `IStreamRequest<TResponse>` {#type-gframework-cqrs-abstractions-cqrs-istreamrequest-1}

`public interface IStreamRequest<TResponse>`

### `IStreamRequestHandler<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-istreamrequesthandler-2}

`public interface IStreamRequestHandler<TRequest, TResponse>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IAsyncEnumerable<TResponse> Handle(TRequest request, CancellationToken cancellationToken)` | — |

### `MessageHandlerDelegate<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-messagehandlerdelegate-2}

`public delegate ValueTask<TResponse> MessageHandlerDelegate<TRequest, TResponse>(TRequest message, CancellationToken cancellationToken)`

### `StreamMessageHandlerDelegate<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-streammessagehandlerdelegate-2}

`public delegate IAsyncEnumerable<TResponse> StreamMessageHandlerDelegate<TRequest, TResponse>(TRequest message, CancellationToken cancellationToken)`

### `Unit` {#type-gframework-cqrs-abstractions-cqrs-unit}

`public readonly struct Unit`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Unit Value { get; }` | — |

## `GFramework.Cqrs.Abstractions.Cqrs.Notification` {#ns-gframework-cqrs-abstractions-cqrs-notification}

### `INotificationInput` {#type-gframework-cqrs-abstractions-cqrs-notification-inotificationinput}

`public interface INotificationInput`

## `GFramework.Cqrs.Abstractions.Cqrs.Request` {#ns-gframework-cqrs-abstractions-cqrs-request}

### `IRequestInput` {#type-gframework-cqrs-abstractions-cqrs-request-irequestinput}

`public interface IRequestInput`
