---
title: "GFramework.Cqrs.Abstractions API 参考"
description: "GeWuYou.GFramework.Cqrs.Abstractions 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Cqrs.Abstractions"
doc_type: "reference"
generated: true
---

# GFramework.Cqrs.Abstractions API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Cqrs.Abstractions` |
| 程序集 | `GFramework.Cqrs.Abstractions` |
| 目标框架 | `netstandard2.1` |
| 命名空间数 | 3 |
| 已记录类型数 | 25 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Cqrs.Abstractions.Cqrs`](#ns-gframework-cqrs-abstractions-cqrs) | 23 |
| [`GFramework.Cqrs.Abstractions.Cqrs.Notification`](#ns-gframework-cqrs-abstractions-cqrs-notification) | 1 |
| [`GFramework.Cqrs.Abstractions.Cqrs.Request`](#ns-gframework-cqrs-abstractions-cqrs-request) | 1 |

## `GFramework.Cqrs.Abstractions.Cqrs` {#ns-gframework-cqrs-abstractions-cqrs}

### `CqrsDirectNotificationMode` {#type-gframework-cqrs-abstractions-cqrs-cqrsdirectnotificationmode}

Identifies the built-in notification dispatch strategy that a generated mediator may inline directly without allocating a publish context or invoking an `INotificationPublisher` abstraction.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `None` | No inline strategy is available; callers must delegate to the runtime `ICqrsRuntime.PublishAsync<T>(TMethod, CancellationToken)` path. |
| 字段 | `Sequential` | Invoke handlers sequentially in registration order and stop on the first failure. |
| 字段 | `TaskWhenAll` | Start every handler and complete only after all handlers finish, aggregating multiple failures into an `AggregateException`. |

### `CqrsExecutionContext` {#type-gframework-cqrs-abstractions-cqrs-cqrsexecutioncontext}

描述一次 CQRS 请求执行在观测生命周期中的轻量级元数据快照。

> 该值类型避免在观测回调热路径上产生额外堆分配，并可在 `netstandard2.1` 抽象层与运行时实现之间安全传递。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CqrsExecutionContext(string requestName, Type requestType, Type responseType)` | 描述一次 CQRS 请求执行在观测生命周期中的轻量级元数据快照。 |
| 属性 | `RequestName` | 获取请求类型的简短名称。 |
| 属性 | `RequestType` | 获取请求消息的类型。 |
| 属性 | `ResponseType` | 获取请求响应的类型。 |

### `CqrsHandlerLifetime` {#type-gframework-cqrs-abstractions-cqrs-cqrshandlerlifetime}

Specifies the dependency injection lifetime used when registering a CQRS handler.

> Unannotated handlers default to `CqrsHandlerLifetime.Transient` for backward compatibility.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Scoped` | Reuses a single handler instance within one DI scope. |
| 字段 | `Singleton` | Reuses a single handler instance for the lifetime of the root service provider. |
| 字段 | `Transient` | Creates a new handler instance for every dispatch resolution (default). |

### `CqrsHandlerLifetimeAttribute` {#type-gframework-cqrs-abstractions-cqrs-cqrshandlerlifetimeattribute}

Declares the DI lifetime used to register CQRS handlers at assembly or class level.

> Class-level declarations override assembly-level declarations. Handlers without an annotation default to `CqrsHandlerLifetime.Transient`. Use `CqrsHandlerLifetime.Singleton` or `CqrsHandlerLifetime.Scoped` only for handlers whose dependencies and thread-safety guarantees match that lifetime.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CqrsHandlerLifetimeAttribute(CqrsHandlerLifetime lifetime)` | Declares the DI lifetime used to register CQRS handlers at assembly or class level. |
| 属性 | `Lifetime` | Gets the configured handler DI lifetime. |

### `CqrsRuntimeExtensions` {#type-gframework-cqrs-abstractions-cqrs-cqrsruntimeextensions}

Provides statically typed dispatch extensions for `ICqrsRuntime`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CreateStream<TRequest, TResponse>(ICqrsRuntime runtime, TRequest request, CancellationToken cancellationToken)` | Creates a response stream for a statically typed request through `ICqrsTypedRuntime` when implemented by `runtime`, falling back to `ICqrsRuntime.CreateStream<T>(IStreamRequest<TMethod>, CancellationToken)` otherwise. 返回：The response sequence. |
| 方法 | `SendAsync<TRequest, TResponse>(ICqrsRuntime runtime, TRequest request, CancellationToken cancellationToken)` | Dispatches a statically typed request through `ICqrsTypedRuntime` when implemented by `runtime`, falling back to `ICqrsRuntime.SendAsync<T>(IRequest<TMethod>, CancellationToken)` otherwise. 返回：The handler response. |

### `GenerateCqrsMediatorAttribute` {#type-gframework-cqrs-abstractions-cqrs-generatecqrsmediatorattribute}

Opts the assembly into generating a concrete, monomorphized CQRS mediator implementing `ICqrsTypedRuntime` with direct overloads for accessible requests, notifications, and streams.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Namespace` | Gets or sets the generated mediator namespace. Defaults to `GFramework.Generated.Cqrs`. |
| 属性 | `TypeName` | Gets or sets the generated mediator type name. Defaults to `CqrsMediator`. |

### `ICqrsDirectDispatchRuntime` {#type-gframework-cqrs-abstractions-cqrs-icqrsdirectdispatchruntime}

Extends `ICqrsTypedRuntime` with low-level direct dispatch cache probes intended for source-generated concrete mediators.

> Implementations may expose cached handler references or pre-wired delegates only when lifetime, disposal, custom invoker, and collectible-assembly unload safety invariants remain intact. Callers must check `ICqrsDirectDispatchRuntime.IsDisposed` before reusing any cached reference and fall back to `ICqrsTypedRuntime` or `ICqrsRuntime` whenever a probe returns `false`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `IsDisposed` | Gets a value indicating whether the runtime instance has been disposed and cached references must no longer be used. |
| 方法 | `TryGetDirectNotificationHandlers<TNotification>(ref INotificationHandler<TNotification>[] handlers, ref CqrsDirectNotificationMode mode)` | Attempts to obtain a cached notification handler snapshot and its built-in dispatch mode for direct execution. 返回：`true` if direct notification dispatch may be used; otherwise `false`. |
| 方法 | `TryGetDirectRequestDelegate<TRequest, TResponse>(ref Func<TRequest, CancellationToken, ValueTask<TResponse>> invoker)` | Attempts to obtain a cached, lifetime-safe, pre-wired request delegate for the exact concrete request type. 返回：`true` if a cacheable direct delegate was obtained; otherwise `false`. |
| 方法 | `TryGetDirectStreamDelegate<TRequest, TResponse>(ref Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>> invoker)` | Attempts to obtain a cached, lifetime-safe, pre-wired stream delegate for the exact concrete stream request type. 返回：`true` if a cacheable direct delegate was obtained; otherwise `false`. |

### `ICqrsHandlerRegistrar` {#type-gframework-cqrs-abstractions-cqrs-icqrshandlerregistrar}

定义 CQRS 处理器程序集接入的 runtime seam。 该抽象负责承接“生成注册器优先、反射扫描回退”的处理器注册流程， 让容器与架构启动链不再直接依赖固定的注册实现类型。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `RegisterHandlers(IEnumerable<Assembly> assemblies)` | 扫描并注册指定程序集集合中的 CQRS 处理器。 |

### `ICqrsObserver` {#type-gframework-cqrs-abstractions-cqrs-icqrsobserver}

定义 CQRS 请求执行的轻量级观测回调契约。

> 实现可通过 DI 注册为一个或多个观察者，由运行时观测管道行为在请求开始、成功完成及失败/取消时调用。
> 观察者实现应保持轻量、非阻塞与线程安全；回调内部抛出的异常会被观测管道隔离，避免中断主业务请求。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `OnRequestCompleted(CqrsExecutionContext context, TimeSpan elapsed)` | 在请求成功完成时调用。 |
| 方法 | `OnRequestFailed(CqrsExecutionContext context, TimeSpan elapsed, Exception exception)` | 在请求抛出异常或被取消时调用。 |
| 方法 | `OnRequestStarted(CqrsExecutionContext context)` | 在请求进入下游管道或处理器前调用。 |

### `ICqrsRuntime` {#type-gframework-cqrs-abstractions-cqrs-icqrsruntime}

Dispatches requests, notifications and streams using explicitly registered standard DI handlers.

> Handlers and behaviors receive dependencies through constructors, never through per-dispatch context mutation.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken)` | Creates a response stream whose caller-owned DI scope must remain alive throughout enumeration. 返回：The response sequence. |
| 方法 | `PublishAsync<TNotification>(TNotification notification, CancellationToken cancellationToken)` | Publishes to the configured notification strategy; zero handlers is valid. 返回：Completion of the configured strategy. |
| 方法 | `SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken)` | Resolves and invokes one request handler through the configured pipeline. 返回：The handler response. |

### `ICqrsTypedRuntime` {#type-gframework-cqrs-abstractions-cqrs-icqrstypedruntime}

Extends `ICqrsRuntime` with statically typed dispatch overloads that avoid runtime type discovery.

> Callers that know the concrete request type at compile time can invoke these overloads to bypass polymorphic dispatch lookups while preserving the same lifetime and pipeline semantics as `ICqrsRuntime`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `CreateStream<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken)` | Creates a response stream using the statically known stream request type. 返回：The response sequence. |
| 方法 | `SendAsync<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken)` | Resolves and invokes one request handler using the statically known request type. 返回：The handler response. |

### `IInput` {#type-gframework-cqrs-abstractions-cqrs-iinput}

表示输入数据的标记接口。 该接口用于标识各类CQRS模式中的输入参数类型。

### `INotification` {#type-gframework-cqrs-abstractions-cqrs-inotification}

表示一个一对多发布的通知消息。 通知不要求返回值，允许被零个或多个处理器消费。

### `INotificationHandler<TNotification>` {#type-gframework-cqrs-abstractions-cqrs-inotificationhandler-1}

表示处理通知消息的处理器契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Handle(TNotification notification, CancellationToken cancellationToken)` | 处理通知消息。 返回：异步处理任务。 |

### `IPipelineBehavior<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-ipipelinebehavior-2}

定义 CQRS 请求处理前后的管道行为。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Handle(TRequest message, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | 处理当前请求，并决定是否继续调用后续行为或最终处理器。 返回：请求响应。 |

### `IRequest<TResponse>` {#type-gframework-cqrs-abstractions-cqrs-irequest-1}

表示一个有响应的 CQRS 请求。 该接口是命令、查询以及其他请求语义的统一基接口。

### `IRequestHandler<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-irequesthandler-2}

表示处理单个 CQRS 请求的处理器契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Handle(TRequest request, CancellationToken cancellationToken)` | 处理指定请求并返回结果。 返回：请求结果。 |

### `IStreamPipelineBehavior<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-istreampipelinebehavior-2}

定义流式 CQRS 请求在建流阶段使用的管道行为。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Handle(TRequest message, StreamMessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | 处理当前流式请求，并决定是否继续调用后续行为或最终处理器。 返回：异步响应序列。 |

### `IStreamRequest<TResponse>` {#type-gframework-cqrs-abstractions-cqrs-istreamrequest-1}

表示一个流式 CQRS 请求。 请求处理器可以逐步产生响应序列，而不是一次性返回完整结果。

### `IStreamRequestHandler<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-istreamrequesthandler-2}

表示处理流式 CQRS 请求的处理器契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Handle(TRequest request, CancellationToken cancellationToken)` | 处理流式请求并返回异步响应序列。 返回：异步响应序列。 |

### `MessageHandlerDelegate<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-messagehandlerdelegate-2}

表示 CQRS 请求在管道中继续向下执行的处理委托。

> 管道行为可以通过不调用该委托来短路请求处理。
> 除显式实现重试等高级语义外，行为通常应最多调用一次该委托，以维持单次请求分发的确定性。
> 调用方应传递当前收到的 `cancellationToken`，确保取消信号沿整条管道一致传播。

### `StreamMessageHandlerDelegate<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-streammessagehandlerdelegate-2}

表示流式 CQRS 请求在管道中继续向下执行的处理委托。

> stream 行为可以通过不调用该委托来短路整个流式处理链。
> 除显式实现重试、回放或分支等高级语义外，行为通常应最多调用一次该委托，以维持单次建流的确定性。
> 调用方应传递当前收到的 `cancellationToken`，确保取消信号沿建流入口与后续枚举链路一致传播。

### `Unit` {#type-gframework-cqrs-abstractions-cqrs-unit}

表示没有实际返回值的 CQRS 响应类型。 该类型用于统一命令与请求的泛型签名，避免引入外部库的 `Unit` 定义。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Value` | 获取默认的空响应实例。 |

## `GFramework.Cqrs.Abstractions.Cqrs.Notification` {#ns-gframework-cqrs-abstractions-cqrs-notification}

### `INotificationInput` {#type-gframework-cqrs-abstractions-cqrs-notification-inotificationinput}

表示通知输入数据的标记接口。 该接口继承自 IInput，用于标识CQRS模式中通知类型的输入参数。

## `GFramework.Cqrs.Abstractions.Cqrs.Request` {#ns-gframework-cqrs-abstractions-cqrs-request}

### `IRequestInput` {#type-gframework-cqrs-abstractions-cqrs-request-irequestinput}

表示请求输入数据的标记接口。 该接口继承自 IInput，用于标识CQRS模式中请求类型的输入参数。
