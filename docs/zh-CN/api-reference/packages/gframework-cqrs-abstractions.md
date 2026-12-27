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

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-cqrs-abstractions)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Cqrs.Abstractions.Cqrs`](#ns-gframework-cqrs-abstractions-cqrs) | 23 |
| [`GFramework.Cqrs.Abstractions.Cqrs.Notification`](#ns-gframework-cqrs-abstractions-cqrs-notification) | 1 |
| [`GFramework.Cqrs.Abstractions.Cqrs.Request`](#ns-gframework-cqrs-abstractions-cqrs-request) | 1 |

## `GFramework.Cqrs.Abstractions.Cqrs` {#ns-gframework-cqrs-abstractions-cqrs}

### `CqrsDirectNotificationMode` {#type-gframework-cqrs-abstractions-cqrs-cqrsdirectnotificationmode}

`public enum CqrsDirectNotificationMode`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `None` | — |
| 字段 | `Sequential` | — |
| 字段 | `TaskWhenAll` | — |

### `CqrsExecutionContext` {#type-gframework-cqrs-abstractions-cqrs-cqrsexecutioncontext}

`public readonly struct CqrsExecutionContext`

描述一次 CQRS 请求执行在观测生命周期中的轻量级元数据快照。

> 该值类型避免在观测回调热路径上产生额外堆分配，并可在 `netstandard2.1` 抽象层与运行时实现之间安全传递。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CqrsExecutionContext(string requestName, Type requestType, Type responseType)` | 描述一次 CQRS 请求执行在观测生命周期中的轻量级元数据快照。 |
| 属性 | `string RequestName { get; }` | 获取请求类型的简短名称。 |
| 属性 | `Type RequestType { get; }` | 获取请求消息的类型。 |
| 属性 | `Type ResponseType { get; }` | 获取请求响应的类型。 |

### `CqrsHandlerLifetime` {#type-gframework-cqrs-abstractions-cqrs-cqrshandlerlifetime}

`public enum CqrsHandlerLifetime`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Scoped` | — |
| 字段 | `Singleton` | — |
| 字段 | `Transient` | — |

### `CqrsHandlerLifetimeAttribute` {#type-gframework-cqrs-abstractions-cqrs-cqrshandlerlifetimeattribute}

`public sealed class CqrsHandlerLifetimeAttribute`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CqrsHandlerLifetimeAttribute(CqrsHandlerLifetime lifetime)` | — |
| 属性 | `CqrsHandlerLifetime Lifetime { get; }` | — |

### `CqrsRuntimeExtensions` {#type-gframework-cqrs-abstractions-cqrs-cqrsruntimeextensions}

`public static class CqrsRuntimeExtensions`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IAsyncEnumerable<TResponse> CreateStream<TRequest, TResponse>(ICqrsRuntime runtime, TRequest request, CancellationToken cancellationToken)` | — |
| 方法 | `ValueTask<TResponse> SendAsync<TRequest, TResponse>(ICqrsRuntime runtime, TRequest request, CancellationToken cancellationToken)` | — |

### `GenerateCqrsMediatorAttribute` {#type-gframework-cqrs-abstractions-cqrs-generatecqrsmediatorattribute}

`public sealed class GenerateCqrsMediatorAttribute`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GenerateCqrsMediatorAttribute()` | — |
| 属性 | `string? Namespace { get; set; }` | — |
| 属性 | `string? TypeName { get; set; }` | — |

### `ICqrsDirectDispatchRuntime` {#type-gframework-cqrs-abstractions-cqrs-icqrsdirectdispatchruntime}

`public interface ICqrsDirectDispatchRuntime`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsDisposed { get; }` | — |
| 方法 | `bool TryGetDirectNotificationHandlers<TNotification>(out INotificationHandler<TNotification>[]? handlers, out CqrsDirectNotificationMode mode)` | — |
| 方法 | `bool TryGetDirectRequestDelegate<TRequest, TResponse>(out Func<TRequest, CancellationToken, ValueTask<TResponse>>? invoker)` | — |
| 方法 | `bool TryGetDirectStreamDelegate<TRequest, TResponse>(out Func<TRequest, CancellationToken, IAsyncEnumerable<TResponse>>? invoker)` | — |

### `ICqrsHandlerRegistrar` {#type-gframework-cqrs-abstractions-cqrs-icqrshandlerregistrar}

`public interface ICqrsHandlerRegistrar`

定义 CQRS 处理器程序集接入的 runtime seam。 该抽象负责承接“生成注册器优先、反射扫描回退”的处理器注册流程， 让容器与架构启动链不再直接依赖固定的注册实现类型。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void RegisterHandlers(IEnumerable<Assembly> assemblies)` | 扫描并注册指定程序集集合中的 CQRS 处理器。 |

### `ICqrsObserver` {#type-gframework-cqrs-abstractions-cqrs-icqrsobserver}

`public interface ICqrsObserver`

定义 CQRS 请求执行的轻量级观测回调契约。

> 实现可通过 DI 注册为一个或多个观察者，由运行时观测管道行为在请求开始、成功完成及失败/取消时调用。
> 观察者实现应保持轻量、非阻塞与线程安全；回调内部抛出的异常会被观测管道隔离，避免中断主业务请求。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void OnRequestCompleted(CqrsExecutionContext context, TimeSpan elapsed)` | 在请求成功完成时调用。 |
| 方法 | `void OnRequestFailed(CqrsExecutionContext context, TimeSpan elapsed, Exception exception)` | 在请求抛出异常或被取消时调用。 |
| 方法 | `void OnRequestStarted(CqrsExecutionContext context)` | 在请求进入下游管道或处理器前调用。 |

### `ICqrsRuntime` {#type-gframework-cqrs-abstractions-cqrs-icqrsruntime}

`public interface ICqrsRuntime`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken)` | — |
| 方法 | `ValueTask PublishAsync<TNotification>(TNotification notification, CancellationToken cancellationToken)` | — |
| 方法 | `ValueTask<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken)` | — |

### `ICqrsTypedRuntime` {#type-gframework-cqrs-abstractions-cqrs-icqrstypedruntime}

`public interface ICqrsTypedRuntime`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IAsyncEnumerable<TResponse> CreateStream<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken)` | — |
| 方法 | `ValueTask<TResponse> SendAsync<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken)` | — |

### `IInput` {#type-gframework-cqrs-abstractions-cqrs-iinput}

`public interface IInput`

表示输入数据的标记接口。 该接口用于标识各类CQRS模式中的输入参数类型。

### `INotification` {#type-gframework-cqrs-abstractions-cqrs-inotification}

`public interface INotification`

表示一个一对多发布的通知消息。 通知不要求返回值，允许被零个或多个处理器消费。

### `INotificationHandler<TNotification>` {#type-gframework-cqrs-abstractions-cqrs-inotificationhandler-1}

`public interface INotificationHandler<TNotification>`

表示处理通知消息的处理器契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ValueTask Handle(TNotification notification, CancellationToken cancellationToken)` | 处理通知消息。 返回：异步处理任务。 |

### `IPipelineBehavior<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-ipipelinebehavior-2}

`public interface IPipelineBehavior<TRequest, TResponse>`

定义 CQRS 请求处理前后的管道行为。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ValueTask<TResponse> Handle(TRequest message, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | 处理当前请求，并决定是否继续调用后续行为或最终处理器。 返回：请求响应。 |

### `IRequest<TResponse>` {#type-gframework-cqrs-abstractions-cqrs-irequest-1}

`public interface IRequest<TResponse>`

表示一个有响应的 CQRS 请求。 该接口是命令、查询以及其他请求语义的统一基接口。

### `IRequestHandler<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-irequesthandler-2}

`public interface IRequestHandler<TRequest, TResponse>`

表示处理单个 CQRS 请求的处理器契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ValueTask<TResponse> Handle(TRequest request, CancellationToken cancellationToken)` | 处理指定请求并返回结果。 返回：请求结果。 |

### `IStreamPipelineBehavior<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-istreampipelinebehavior-2}

`public interface IStreamPipelineBehavior<TRequest, TResponse>`

定义流式 CQRS 请求在建流阶段使用的管道行为。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IAsyncEnumerable<TResponse> Handle(TRequest message, StreamMessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | 处理当前流式请求，并决定是否继续调用后续行为或最终处理器。 返回：异步响应序列。 |

### `IStreamRequest<TResponse>` {#type-gframework-cqrs-abstractions-cqrs-istreamrequest-1}

`public interface IStreamRequest<TResponse>`

表示一个流式 CQRS 请求。 请求处理器可以逐步产生响应序列，而不是一次性返回完整结果。

### `IStreamRequestHandler<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-istreamrequesthandler-2}

`public interface IStreamRequestHandler<TRequest, TResponse>`

表示处理流式 CQRS 请求的处理器契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IAsyncEnumerable<TResponse> Handle(TRequest request, CancellationToken cancellationToken)` | 处理流式请求并返回异步响应序列。 返回：异步响应序列。 |

### `MessageHandlerDelegate<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-messagehandlerdelegate-2}

`public delegate ValueTask<TResponse> MessageHandlerDelegate<TRequest, TResponse>(TRequest message, CancellationToken cancellationToken)`

表示 CQRS 请求在管道中继续向下执行的处理委托。

> 管道行为可以通过不调用该委托来短路请求处理。
> 除显式实现重试等高级语义外，行为通常应最多调用一次该委托，以维持单次请求分发的确定性。
> 调用方应传递当前收到的 `cancellationToken`，确保取消信号沿整条管道一致传播。

### `StreamMessageHandlerDelegate<TRequest, TResponse>` {#type-gframework-cqrs-abstractions-cqrs-streammessagehandlerdelegate-2}

`public delegate IAsyncEnumerable<TResponse> StreamMessageHandlerDelegate<TRequest, TResponse>(TRequest message, CancellationToken cancellationToken)`

表示流式 CQRS 请求在管道中继续向下执行的处理委托。

> stream 行为可以通过不调用该委托来短路整个流式处理链。
> 除显式实现重试、回放或分支等高级语义外，行为通常应最多调用一次该委托，以维持单次建流的确定性。
> 调用方应传递当前收到的 `cancellationToken`，确保取消信号沿建流入口与后续枚举链路一致传播。

### `Unit` {#type-gframework-cqrs-abstractions-cqrs-unit}

`public readonly struct Unit`

表示没有实际返回值的 CQRS 响应类型。 该类型用于统一命令与请求的泛型签名，避免引入外部库的 `Unit` 定义。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Unit Value { get; }` | 获取默认的空响应实例。 |

## `GFramework.Cqrs.Abstractions.Cqrs.Notification` {#ns-gframework-cqrs-abstractions-cqrs-notification}

### `INotificationInput` {#type-gframework-cqrs-abstractions-cqrs-notification-inotificationinput}

`public interface INotificationInput`

表示通知输入数据的标记接口。 该接口继承自 IInput，用于标识CQRS模式中通知类型的输入参数。

## `GFramework.Cqrs.Abstractions.Cqrs.Request` {#ns-gframework-cqrs-abstractions-cqrs-request}

### `IRequestInput` {#type-gframework-cqrs-abstractions-cqrs-request-irequestinput}

`public interface IRequestInput`

表示请求输入数据的标记接口。 该接口继承自 IInput，用于标识CQRS模式中请求类型的输入参数。
