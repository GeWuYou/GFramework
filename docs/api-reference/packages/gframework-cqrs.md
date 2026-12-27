---
title: "GFramework.Cqrs API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Cqrs."
packages:
  - "GeWuYou.GFramework.Cqrs"
doc_type: "reference"
generated: true
---

# GFramework.Cqrs {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Cqrs` |
| Assembly | `GFramework.Cqrs` |
| Target Frameworks | `net8.0;net9.0;net10.0` |
| Namespaces | 8 |
| Documented Types | 37 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-cqrs) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Cqrs`](#ns-gframework-cqrs) | 19 |
| [`GFramework.Cqrs.Cqrs.Behaviors`](#ns-gframework-cqrs-cqrs-behaviors) | 5 |
| [`GFramework.Cqrs.Cqrs.Notification`](#ns-gframework-cqrs-cqrs-notification) | 1 |
| [`GFramework.Cqrs.Cqrs.Request`](#ns-gframework-cqrs-cqrs-request) | 3 |
| [`GFramework.Cqrs.Diagnostics`](#ns-gframework-cqrs-diagnostics) | 1 |
| [`GFramework.Cqrs.Extensions`](#ns-gframework-cqrs-extensions) | 1 |
| [`GFramework.Cqrs.Notification`](#ns-gframework-cqrs-notification) | 6 |
| [`GFramework.Cqrs.Request`](#ns-gframework-cqrs-request) | 1 |

## `GFramework.Cqrs` {#ns-gframework-cqrs}

### `CqrsHandlerRegistryAttribute` {#type-gframework-cqrs-cqrshandlerregistryattribute}

`public sealed class CqrsHandlerRegistryAttribute`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsHandlerRegistryAttribute(Type registryType)` | — |
| Property | `Type RegistryType { get; }` | — |

### `CqrsNotificationInvokerDescriptor` {#type-gframework-cqrs-cqrsnotificationinvokerdescriptor}

`public sealed class CqrsNotificationInvokerDescriptor`

Describes a notification handler invocation without requiring generated method lookup.

> Generated consumers use `CqrsNotificationInvokerDescriptor.Create(Type, Func<object, object, CancellationToken, ValueTask>)` with a typed static delegate. The `MethodInfo` constructor is reserved for explicitly discovered runtime metadata.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsNotificationInvokerDescriptor(Type handlerType, MethodInfo invokerMethod)` | Describes a runtime-discovered static method for the explicit reflection path. |
| Property | `Delegate? Invoker { get; }` | The compiled invocation delegate, or null for explicitly reflected metadata. |
| Property | `MethodInfo InvokerMethod { get; }` | The original static method metadata, retained for explicit dynamic consumers and diagnostics. |
| Property | `Type HandlerType { get; }` | The notification handler service type resolved from the current provider. |
| Method | `CqrsNotificationInvokerDescriptor Create(Type handlerType, Func<object, object, CancellationToken, ValueTask> invoker)` | Creates generated metadata from a typed static method group without reflective binding. Returns: Immutable invocation metadata. |
| Method | `CqrsNotificationInvokerDescriptor CreateDirect(Type handlerType, Func<object, object, CancellationToken, ValueTask> invoker)` | Creates generated metadata marked as a pure direct `INotificationHandler<TNotification>.Handle` forwarding stub so runtime and mediator fast paths can bypass delegate indirection without bypassing custom invokers. Returns: Immutable invocation metadata flagged for direct handler invocation. |

### `CqrsNotificationInvokerDescriptorEntry` {#type-gframework-cqrs-cqrsnotificationinvokerdescriptorentry}

`public sealed class CqrsNotificationInvokerDescriptorEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsNotificationInvokerDescriptorEntry(Type notificationType, CqrsNotificationInvokerDescriptor descriptor)` | — |
| Property | `CqrsNotificationInvokerDescriptor Descriptor { get; }` | — |
| Property | `Type NotificationType { get; }` | — |

### `CqrsReflectionFallbackAttribute` {#type-gframework-cqrs-cqrsreflectionfallbackattribute}

`public sealed class CqrsReflectionFallbackAttribute`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsReflectionFallbackAttribute()` | — |
| Constructor | `CqrsReflectionFallbackAttribute(params string[] fallbackHandlerTypeNames)` | — |
| Constructor | `CqrsReflectionFallbackAttribute(params Type[] fallbackHandlerTypes)` | — |
| Property | `IReadOnlyList<string> FallbackHandlerTypeNames { get; }` | — |
| Property | `IReadOnlyList<Type> FallbackHandlerTypes { get; }` | — |

### `CqrsRequestInvokerDescriptor` {#type-gframework-cqrs-cqrsrequestinvokerdescriptor}

`public sealed class CqrsRequestInvokerDescriptor`

Describes a request handler invocation without requiring generated method lookup.

> Generated consumers use Create with a typed static delegate. The MethodInfo constructor is reserved for explicitly discovered runtime metadata; it is not used by the generated registration path.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsRequestInvokerDescriptor(Type handlerType, MethodInfo invokerMethod)` | Describes a runtime-discovered static method for the explicit reflection path. |
| Property | `Delegate? Invoker { get; }` | The compiled invocation delegate, or null for explicitly reflected metadata. |
| Property | `MethodInfo InvokerMethod { get; }` | The original static method metadata, retained for explicit dynamic consumers and diagnostics. |
| Property | `Type HandlerType { get; }` | The handler service type resolved from the current provider for every invocation. |
| Method | `CqrsRequestInvokerDescriptor Create<TResponse>(Type handlerType, Func<object, object, CancellationToken, ValueTask<TResponse>> invoker)` | Creates generated metadata from a typed method group without reflective binding. Returns: Immutable invocation metadata. |

### `CqrsRequestInvokerDescriptorEntry` {#type-gframework-cqrs-cqrsrequestinvokerdescriptorentry}

`public sealed class CqrsRequestInvokerDescriptorEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsRequestInvokerDescriptorEntry(Type requestType, Type responseType, CqrsRequestInvokerDescriptor descriptor)` | — |
| Property | `CqrsRequestInvokerDescriptor Descriptor { get; }` | — |
| Property | `Type RequestType { get; }` | — |
| Property | `Type ResponseType { get; }` | — |

### `CqrsRuntimeFactory` {#type-gframework-cqrs-cqrsruntimefactory}

`public static class CqrsRuntimeFactory`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ICqrsHandlerRegistrar CreateHandlerRegistrar(IServiceCollection services, ILogger logger)` | — |
| Method | `ICqrsRegistrationService CreateRegistrationService(ICqrsHandlerRegistrar registrar, ILogger logger)` | — |
| Method | `ICqrsRuntime CreateRuntime(IServiceProvider provider, ILogger logger)` | — |
| Method | `ICqrsRuntime CreateRuntime(IServiceProvider provider, ILogger logger, INotificationPublisher? notificationPublisher)` | — |
| Method | `ICqrsRuntime CreateRuntime(IServiceProvider provider, INotificationPublisher? notificationPublisher)` | — |

### `CqrsRuntimeModule` {#type-gframework-cqrs-cqrsruntimemodule}

`public sealed class CqrsRuntimeModule`

Explicit configuration-only CQRS module; the runtime remains usable without Architecture.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsRuntimeModule()` | Creates a configuration-only CQRS module that registers the runtime without scanning assemblies. |
| Constructor | `CqrsRuntimeModule(params Assembly[] handlerAssemblies)` | Creates a CQRS module that registers the runtime and discovers handlers from the specified assemblies. |
| Constructor | `CqrsRuntimeModule(params ICqrsHandlerRegistry[] handlerRegistries)` | Creates an AOT-compatible CQRS module that registers the runtime and one or more source-generated handler registries without reflective assembly scanning. |
| Method | `void ConfigureServices(IServiceCollection services)` | Inherited documentation. |

### `CqrsServiceCollectionExtensions` {#type-gframework-cqrs-cqrsservicecollectionextensions}

`public static class CqrsServiceCollectionExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IServiceCollection AddCqrsHandlers(IServiceCollection services, ICqrsHandlerRegistry registry, ILogger? logger)` | Registers a generated instance without scanning assemblies or activating types reflectively. Returns: The same service collection; repeating the same registry type is idempotent. |
| Method | `IServiceCollection AddCqrsHandlersFromAssemblies(IServiceCollection services, IEnumerable<Assembly> assemblies)` | — |
| Method | `IServiceCollection AddCqrsHandlersFromAssembly(IServiceCollection services, Assembly assembly)` | — |
| Method | `IServiceCollection AddCqrsObservability(IServiceCollection services, ServiceLifetime lifetime)` | — |
| Method | `IServiceCollection AddCqrsObserver(IServiceCollection services, ICqrsObserver observer)` | — |
| Method | `IServiceCollection AddCqrsObserver<TObserver>(IServiceCollection services, ServiceLifetime lifetime)` | — |
| Method | `IServiceCollection AddCqrsPerformanceBehavior(IServiceCollection services, Action<PerformanceBehaviorOptions>? configure, ServiceLifetime lifetime)` | — |
| Method | `IServiceCollection AddCqrsPipelineBehavior(IServiceCollection services, Type behaviorType, ServiceLifetime lifetime)` | Registers a closed or open generic request behavior before building the provider. Returns: The original collection. |
| Method | `IServiceCollection AddCqrsPipelineBehavior<TBehavior>(IServiceCollection services, ServiceLifetime lifetime)` | Registers a closed request behavior with an explicit DI lifetime. Returns: The original collection. |
| Method | `IServiceCollection AddCqrsRuntime(IServiceCollection services)` | — |
| Method | `IServiceCollection AddCqrsRuntime(IServiceCollection services, ILogger dispatcherLogger)` | — |
| Method | `IServiceCollection AddCqrsRuntime(IServiceCollection services, ILoggerFactory? loggerFactory)` | — |
| Method | `IServiceCollection AddCqrsStreamPipelineBehavior(IServiceCollection services, Type behaviorType, ServiceLifetime lifetime)` | Registers a closed or open generic stream behavior before building the provider. Returns: The original collection. |
| Method | `IServiceCollection AddCqrsStreamPipelineBehavior<TBehavior>(IServiceCollection services, ServiceLifetime lifetime)` | Registers a closed stream behavior with an explicit DI lifetime. Returns: The original collection. |
| Method | `IServiceCollection AddScopedCqrsRuntime(IServiceCollection services, ILoggerFactory? loggerFactory)` | — |

### `CqrsStreamInvokerDescriptor` {#type-gframework-cqrs-cqrsstreaminvokerdescriptor}

`public sealed class CqrsStreamInvokerDescriptor`

Describes a stream handler invocation without requiring generated method lookup.

> Generated consumers use Create with a typed static delegate. The MethodInfo constructor is reserved for explicitly discovered runtime metadata; it is not used by the generated registration path.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsStreamInvokerDescriptor(Type handlerType, MethodInfo invokerMethod)` | Describes a runtime-discovered static method for the explicit reflection path. |
| Property | `Delegate? Invoker { get; }` | The compiled invocation delegate, or null for explicitly reflected metadata. |
| Property | `MethodInfo InvokerMethod { get; }` | The original static method metadata, retained for explicit dynamic consumers and diagnostics. |
| Property | `Type HandlerType { get; }` | The handler service type resolved from the current provider for every invocation. |
| Method | `CqrsStreamInvokerDescriptor Create<TResponse>(Type handlerType, Func<object, object, CancellationToken, IAsyncEnumerable<TResponse>> invoker)` | Creates generated metadata from a typed method group without reflective binding. Returns: Immutable invocation metadata. |

### `CqrsStreamInvokerDescriptorEntry` {#type-gframework-cqrs-cqrsstreaminvokerdescriptorentry}

`public sealed class CqrsStreamInvokerDescriptorEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsStreamInvokerDescriptorEntry(Type requestType, Type responseType, CqrsStreamInvokerDescriptor descriptor)` | — |
| Property | `CqrsStreamInvokerDescriptor Descriptor { get; }` | — |
| Property | `Type RequestType { get; }` | — |
| Property | `Type ResponseType { get; }` | — |

### `ICqrsHandlerRegistry` {#type-gframework-cqrs-icqrshandlerregistry}

`public interface ICqrsHandlerRegistry`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void Register(IServiceCollection services, ILogger logger)` | — |

### `ICqrsNotificationInvokerProvider` {#type-gframework-cqrs-icqrsnotificationinvokerprovider}

`public interface ICqrsNotificationInvokerProvider`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryGetDescriptor(Type notificationType, out CqrsNotificationInvokerDescriptor? descriptor)` | — |

### `ICqrsRegistrationService` {#type-gframework-cqrs-icqrsregistrationservice}

`public interface ICqrsRegistrationService`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void RegisterHandlers(IEnumerable<Assembly> assemblies)` | — |

### `ICqrsRequestInvokerProvider` {#type-gframework-cqrs-icqrsrequestinvokerprovider}

`public interface ICqrsRequestInvokerProvider`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor? descriptor)` | — |

### `ICqrsStreamInvokerProvider` {#type-gframework-cqrs-icqrsstreaminvokerprovider}

`public interface ICqrsStreamInvokerProvider`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryGetDescriptor(Type requestType, Type responseType, out CqrsStreamInvokerDescriptor? descriptor)` | — |

### `IEnumeratesCqrsNotificationInvokerDescriptors` {#type-gframework-cqrs-ienumeratescqrsnotificationinvokerdescriptors}

`public interface IEnumeratesCqrsNotificationInvokerDescriptors`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IReadOnlyList<CqrsNotificationInvokerDescriptorEntry> GetDescriptors()` | — |

### `IEnumeratesCqrsRequestInvokerDescriptors` {#type-gframework-cqrs-ienumeratescqrsrequestinvokerdescriptors}

`public interface IEnumeratesCqrsRequestInvokerDescriptors`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IReadOnlyList<CqrsRequestInvokerDescriptorEntry> GetDescriptors()` | — |

### `IEnumeratesCqrsStreamInvokerDescriptors` {#type-gframework-cqrs-ienumeratescqrsstreaminvokerdescriptors}

`public interface IEnumeratesCqrsStreamInvokerDescriptors`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IReadOnlyList<CqrsStreamInvokerDescriptorEntry> GetDescriptors()` | — |

## `GFramework.Cqrs.Cqrs.Behaviors` {#ns-gframework-cqrs-cqrs-behaviors}

### `LoggingBehavior<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-behaviors-loggingbehavior-2}

`public sealed class LoggingBehavior<TRequest, TResponse>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>>? logger)` | — |
| Method | `ValueTask<TResponse> Handle(TRequest message, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | — |

### `ObservabilityBehavior<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-behaviors-observabilitybehavior-2}

`public sealed class ObservabilityBehavior<TRequest, TResponse>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ObservabilityBehavior(IEnumerable<ICqrsObserver>? observers, ILogger<ObservabilityBehavior<TRequest, TResponse>>? logger)` | — |
| Method | `ValueTask<TResponse> Handle(TRequest message, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | — |

### `PerformanceBehavior<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-behaviors-performancebehavior-2}

`public sealed class PerformanceBehavior<TRequest, TResponse>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PerformanceBehavior(ILogger<PerformanceBehavior<TRequest, TResponse>>? logger, PerformanceBehaviorOptions? options)` | — |
| Method | `ValueTask<TResponse> Handle(TRequest message, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | — |

### `PerformanceBehaviorOptions` {#type-gframework-cqrs-cqrs-behaviors-performancebehavioroptions}

`public sealed class PerformanceBehaviorOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PerformanceBehaviorOptions()` | — |
| Property | `Action<PerformanceBehaviorSlowRequestContext>? OnSlowRequest { get; set; }` | — |
| Property | `bool Enabled { get; set; }` | — |
| Property | `double WarningThresholdMilliseconds { get; set; }` | — |
| Property | `TimeSpan WarningThreshold { get; set; }` | — |
| Field | `static readonly TimeSpan DefaultWarningThreshold` | — |

### `PerformanceBehaviorSlowRequestContext` {#type-gframework-cqrs-cqrs-behaviors-performancebehaviorslowrequestcontext}

`public readonly struct PerformanceBehaviorSlowRequestContext`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PerformanceBehaviorSlowRequestContext(string requestName, Type requestType, Type responseType, TimeSpan elapsed, TimeSpan threshold, Exception? exception)` | — |
| Property | `double ElapsedMilliseconds { get; }` | — |
| Property | `Exception? Exception { get; }` | — |
| Property | `string RequestName { get; }` | — |
| Property | `TimeSpan Elapsed { get; }` | — |
| Property | `TimeSpan Threshold { get; }` | — |
| Property | `Type RequestType { get; }` | — |
| Property | `Type ResponseType { get; }` | — |

## `GFramework.Cqrs.Cqrs.Notification` {#ns-gframework-cqrs-cqrs-notification}

### `AbstractNotificationHandler<TNotification>` {#type-gframework-cqrs-cqrs-notification-abstractnotificationhandler-1}

`public abstract class AbstractNotificationHandler<TNotification>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AbstractNotificationHandler()` | — |
| Method | `ValueTask Handle(TNotification notification, CancellationToken cancellationToken)` | — |

## `GFramework.Cqrs.Cqrs.Request` {#ns-gframework-cqrs-cqrs-request}

### `AbstractRequestHandler<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-request-abstractrequesthandler-2}

`public abstract class AbstractRequestHandler<TRequest, TResponse>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AbstractRequestHandler()` | — |
| Method | `ValueTask<TResponse> Handle(TRequest request, CancellationToken cancellationToken)` | — |

### `AbstractRequestHandler<TRequest>` {#type-gframework-cqrs-cqrs-request-abstractrequesthandler-1}

`public abstract class AbstractRequestHandler<TRequest>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AbstractRequestHandler()` | — |
| Method | `ValueTask<Unit> Handle(TRequest request, CancellationToken cancellationToken)` | — |

### `AbstractStreamRequestHandler<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-request-abstractstreamrequesthandler-2}

`public abstract class AbstractStreamRequestHandler<TRequest, TResponse>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AbstractStreamRequestHandler()` | — |
| Method | `IAsyncEnumerable<TResponse> Handle(TRequest request, CancellationToken cancellationToken)` | — |

## `GFramework.Cqrs.Diagnostics` {#ns-gframework-cqrs-diagnostics}

### `CqrsDiagnostics` {#type-gframework-cqrs-diagnostics-cqrsdiagnostics}

`public static class CqrsDiagnostics`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ActivitySource ActivitySource { get; }` | — |
| Property | `bool HasActivityListeners { get; }` | — |
| Property | `bool HasMetricListeners { get; }` | — |
| Property | `Counter<long> RequestCount { get; }` | — |
| Property | `Counter<long> RequestErrorCount { get; }` | — |
| Property | `Histogram<double> RequestDurationMilliseconds { get; }` | — |
| Property | `Meter Meter { get; }` | — |
| Field | `const string ActivitySourceName` | — |
| Field | `const string ExceptionTypeTag` | — |
| Field | `const string MeterName` | — |
| Field | `const string OutcomeCancelled` | — |
| Field | `const string OutcomeError` | — |
| Field | `const string OutcomeSuccess` | — |
| Field | `const string OutcomeTag` | — |
| Field | `const string RequestCountInstrumentName` | — |
| Field | `const string RequestDurationInstrumentName` | — |
| Field | `const string RequestErrorCountInstrumentName` | — |
| Field | `const string RequestTypeTag` | — |
| Field | `const string ResponseTypeTag` | — |

## `GFramework.Cqrs.Extensions` {#ns-gframework-cqrs-extensions}

### `NotificationPublisherRegistrationExtensions` {#type-gframework-cqrs-extensions-notificationpublisherregistrationextensions}

`public static class NotificationPublisherRegistrationExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IServiceCollection UseNotificationPublisher(IServiceCollection services, INotificationPublisher notificationPublisher)` | — |
| Method | `IServiceCollection UseNotificationPublisher<TNotificationPublisher>(IServiceCollection services)` | — |
| Method | `IServiceCollection UseSequentialContinueOnExceptionNotificationPublisher(IServiceCollection services)` | — |
| Method | `IServiceCollection UseSequentialNotificationPublisher(IServiceCollection services)` | — |
| Method | `IServiceCollection UseTaskWhenAllNotificationPublisher(IServiceCollection services)` | — |

## `GFramework.Cqrs.Notification` {#ns-gframework-cqrs-notification}

### `INotificationPublisher` {#type-gframework-cqrs-notification-inotificationpublisher}

`public interface INotificationPublisher`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ValueTask PublishAsync<TNotification>(NotificationPublishContext<TNotification> context, CancellationToken cancellationToken)` | — |

### `NotificationBase<TInput>` {#type-gframework-cqrs-notification-notificationbase-1}

`public abstract class NotificationBase<TInput>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NotificationBase(TInput input)` | — |
| Property | `TInput Input { get; }` | — |

### `NotificationPublishContext<TNotification>` {#type-gframework-cqrs-notification-notificationpublishcontext-1}

`public abstract class NotificationPublishContext<TNotification>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NotificationPublishContext(TNotification notification, IReadOnlyList<object> handlers)` | — |
| Property | `IReadOnlyList<object> Handlers { get; }` | — |
| Property | `TNotification Notification { get; }` | — |
| Method | `ValueTask InvokeHandlerAsync(object handler, CancellationToken cancellationToken)` | — |

### `SequentialContinueOnExceptionNotificationPublisher` {#type-gframework-cqrs-notification-sequentialcontinueonexceptionnotificationpublisher}

`public sealed class SequentialContinueOnExceptionNotificationPublisher`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SequentialContinueOnExceptionNotificationPublisher()` | — |
| Method | `ValueTask PublishAsync<TNotification>(NotificationPublishContext<TNotification> context, CancellationToken cancellationToken)` | — |

### `SequentialNotificationPublisher` {#type-gframework-cqrs-notification-sequentialnotificationpublisher}

`public sealed class SequentialNotificationPublisher`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SequentialNotificationPublisher()` | — |
| Method | `ValueTask PublishAsync<TNotification>(NotificationPublishContext<TNotification> context, CancellationToken cancellationToken)` | — |

### `TaskWhenAllNotificationPublisher` {#type-gframework-cqrs-notification-taskwhenallnotificationpublisher}

`public sealed class TaskWhenAllNotificationPublisher`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TaskWhenAllNotificationPublisher()` | — |
| Method | `ValueTask PublishAsync<TNotification>(NotificationPublishContext<TNotification> context, CancellationToken cancellationToken)` | — |

## `GFramework.Cqrs.Request` {#ns-gframework-cqrs-request}

### `RequestBase<TInput, TResponse>` {#type-gframework-cqrs-request-requestbase-2}

`public abstract class RequestBase<TInput, TResponse>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RequestBase(TInput input)` | — |
| Property | `TInput Input { get; }` | — |
