---
title: "GFramework.Cqrs API 参考"
description: "GeWuYou.GFramework.Cqrs 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Cqrs"
doc_type: "reference"
generated: true
---

# GFramework.Cqrs API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Cqrs` |
| 程序集 | `GFramework.Cqrs` |
| 目标框架 | `net8.0;net9.0;net10.0` |
| 命名空间数 | 8 |
| 已记录类型数 | 37 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-cqrs)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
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

声明程序集内可供运行时直接调用的 CQRS 处理器注册器类型。

> 该特性通常由源码生成器自动添加到消费端程序集。 运行时读取到该特性后，会优先实例化对应的 `ICqrsHandlerRegistry`， 以常量时间获取处理器注册映射，而不是遍历程序集中的全部类型。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CqrsHandlerRegistryAttribute(Type registryType)` | 声明程序集内可供运行时直接调用的 CQRS 处理器注册器类型。 |
| 属性 | `Type RegistryType { get; }` | 获取承载 CQRS 处理器注册逻辑的注册器类型。 |

### `CqrsNotificationInvokerDescriptor` {#type-gframework-cqrs-cqrsnotificationinvokerdescriptor}

`public sealed class CqrsNotificationInvokerDescriptor`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CqrsNotificationInvokerDescriptor(Type handlerType, MethodInfo invokerMethod)` | — |
| 属性 | `Delegate? Invoker { get; }` | — |
| 属性 | `MethodInfo InvokerMethod { get; }` | — |
| 属性 | `Type HandlerType { get; }` | — |
| 方法 | `CqrsNotificationInvokerDescriptor Create(Type handlerType, Func<object, object, CancellationToken, ValueTask> invoker)` | — |
| 方法 | `CqrsNotificationInvokerDescriptor CreateDirect(Type handlerType, Func<object, object, CancellationToken, ValueTask> invoker)` | — |

### `CqrsNotificationInvokerDescriptorEntry` {#type-gframework-cqrs-cqrsnotificationinvokerdescriptorentry}

`public sealed class CqrsNotificationInvokerDescriptorEntry`

描述单个 notification 类型与其 generated invoker 元数据之间的映射条目。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CqrsNotificationInvokerDescriptorEntry(Type notificationType, CqrsNotificationInvokerDescriptor descriptor)` | 初始化 notification invoker 描述符映射条目。 |
| 属性 | `CqrsNotificationInvokerDescriptor Descriptor { get; }` | 获取对应的 generated notification invoker 描述符。 |
| 属性 | `Type NotificationType { get; }` | 获取通知运行时类型。 |

### `CqrsReflectionFallbackAttribute` {#type-gframework-cqrs-cqrsreflectionfallbackattribute}

`public sealed class CqrsReflectionFallbackAttribute`

标记程序集中的 CQRS 生成注册器仍需要运行时补充反射扫描。

> 该特性通常由源码生成器自动添加到消费端程序集。 当生成器只能安全生成部分 handler 映射时，运行时会先执行生成注册器，再补一次带去重的反射扫描， 以覆盖那些生成代码无法直接引用的 handler 类型。 允许同一程序集声明多个该特性实例，以便生成器把“可直接引用的 fallback handlers” 和“仍需按名称恢复的 fallback handlers”拆成独立元数据块，进一步减少运行时字符串查找成本。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CqrsReflectionFallbackAttribute()` | 初始化 `CqrsReflectionFallbackAttribute`，保留旧版“仅标记需要补扫”的语义。 |
| 构造函数 | `CqrsReflectionFallbackAttribute(params string[] fallbackHandlerTypeNames)` | 初始化 `CqrsReflectionFallbackAttribute`。 |
| 构造函数 | `CqrsReflectionFallbackAttribute(params Type[] fallbackHandlerTypes)` | 初始化 `CqrsReflectionFallbackAttribute`。 |
| 属性 | `IReadOnlyList<string> FallbackHandlerTypeNames { get; }` | 获取需要运行时补充反射注册的处理器类型全名集合。 |
| 属性 | `IReadOnlyList<Type> FallbackHandlerTypes { get; }` | 获取可直接供运行时补充反射注册的处理器类型集合。 |

### `CqrsRequestInvokerDescriptor` {#type-gframework-cqrs-cqrsrequestinvokerdescriptor}

`public sealed class CqrsRequestInvokerDescriptor`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CqrsRequestInvokerDescriptor(Type handlerType, MethodInfo invokerMethod)` | — |
| 属性 | `Delegate? Invoker { get; }` | — |
| 属性 | `MethodInfo InvokerMethod { get; }` | — |
| 属性 | `Type HandlerType { get; }` | — |
| 方法 | `CqrsRequestInvokerDescriptor Create<TResponse>(Type handlerType, Func<object, object, CancellationToken, ValueTask<TResponse>> invoker)` | — |

### `CqrsRequestInvokerDescriptorEntry` {#type-gframework-cqrs-cqrsrequestinvokerdescriptorentry}

`public sealed class CqrsRequestInvokerDescriptorEntry`

描述单个 request/response 类型对与其 generated invoker 元数据之间的映射条目。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CqrsRequestInvokerDescriptorEntry(Type requestType, Type responseType, CqrsRequestInvokerDescriptor descriptor)` | 初始化 request invoker 描述符映射条目。 |
| 属性 | `CqrsRequestInvokerDescriptor Descriptor { get; }` | 获取对应的 generated request invoker 描述符。 |
| 属性 | `Type RequestType { get; }` | 获取请求运行时类型。 |
| 属性 | `Type ResponseType { get; }` | 获取响应运行时类型。 |

### `CqrsRuntimeFactory` {#type-gframework-cqrs-cqrsruntimefactory}

`public static class CqrsRuntimeFactory`

提供 CQRS runtime 默认实现的跨程序集创建入口。

> 该工厂基于标准 `IServiceProvider` / `IServiceCollection` 工作， 使 CQRS runtime 可以脱离 Architecture 独立安装；架构集成入口见 `GFramework.Cqrs.CqrsRuntimeModule` 与 `GFramework.Cqrs.Extensions`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ICqrsHandlerRegistrar CreateHandlerRegistrar(IServiceCollection services, ILogger logger)` | 创建默认 CQRS 处理器注册器。 返回：默认 CQRS handler registrar。 |
| 方法 | `ICqrsRegistrationService CreateRegistrationService(ICqrsHandlerRegistrar registrar, ILogger logger)` | 创建默认的 CQRS 程序集注册协调器。 返回：默认 CQRS 程序集注册协调器。 |
| 方法 | `ICqrsRuntime CreateRuntime(IServiceProvider provider, ILogger logger)` | 创建默认 CQRS runtime 分发器。 返回：默认 CQRS runtime。 |
| 方法 | `ICqrsRuntime CreateRuntime(IServiceProvider provider, ILogger logger, INotificationPublisher? notificationPublisher)` | 创建默认 CQRS runtime 分发器，并允许调用方指定通知发布策略。 返回：默认 CQRS runtime。 |
| 方法 | `ICqrsRuntime CreateRuntime(IServiceProvider provider, INotificationPublisher? notificationPublisher)` | 创建默认 CQRS runtime 分发器，并从 provider 解析 runtime 诊断日志器。 返回：默认 CQRS runtime。 |

### `CqrsRuntimeModule` {#type-gframework-cqrs-cqrsruntimemodule}

`public sealed class CqrsRuntimeModule`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CqrsRuntimeModule()` | — |
| 构造函数 | `CqrsRuntimeModule(params Assembly[] handlerAssemblies)` | — |
| 构造函数 | `CqrsRuntimeModule(params ICqrsHandlerRegistry[] handlerRegistries)` | — |
| 方法 | `void ConfigureServices(IServiceCollection services)` | 继承自基类或接口文档。 |

### `CqrsServiceCollectionExtensions` {#type-gframework-cqrs-cqrsservicecollectionextensions}

`public static class CqrsServiceCollectionExtensions`

提供 CQRS runtime 的标准 `IServiceCollection` 组合根注册入口。 这些扩展不依赖 Architecture：任意使用标准 DI 的应用都可以独立安装并使用 request、notification、stream 与 pipeline 能力。

> 推荐接入顺序：先 `AddCqrsRuntime`，再按需 `AddCqrsPipelineBehavior` / `AddCqrsStreamPipelineBehavior` / `AddCqrsHandlersFromAssembly`。所有注册都发生在 provider 构建之前； 生命周期快照会在已构建的 `IServiceProvider` 首次解析运行时生成不可变副本且不再持有 `IServiceCollection`，请勿在解析已构建 provider 的同时并发修改原服务集合。
> Architecture 用户可直接在 `ConfigureServices` 中使用这些扩展， 或通过显式配置模块安装 `CqrsRuntimeModule`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IServiceCollection AddCqrsHandlers(IServiceCollection services, ICqrsHandlerRegistry registry, ILogger? logger)` | — |
| 方法 | `IServiceCollection AddCqrsHandlersFromAssemblies(IServiceCollection services, IEnumerable<Assembly> assemblies)` | 从多个程序集显式注册 CQRS 处理器。 同一程序集只会被接入一次，避免重复配置产生重复 handler 映射。 返回：同一个 `services`，便于链式配置。 |
| 方法 | `IServiceCollection AddCqrsHandlersFromAssembly(IServiceCollection services, Assembly assembly)` | 从指定程序集显式注册 CQRS 处理器。 运行时会优先使用程序集级源码生成注册器；若不存在可用注册器，则自动回退到反射扫描。 返回：同一个 `services`，便于链式配置。 |
| 方法 | `IServiceCollection AddCqrsObservability(IServiceCollection services, ServiceLifetime lifetime)` | 注册内置 `ObservabilityBehavior<T1, T2>`，启用零外部依赖的追踪、指标与 `ICqrsObserver` 回调管线。 返回：同一个 `services`，便于链式配置。 |
| 方法 | `IServiceCollection AddCqrsObserver(IServiceCollection services, ICqrsObserver observer)` | 向容器追加一个预先构造的 `ICqrsObserver` 单例观察者实例。 返回：同一个 `services`，便于链式配置。 |
| 方法 | `IServiceCollection AddCqrsObserver<TObserver>(IServiceCollection services, ServiceLifetime lifetime)` | 向容器追加一个基于类型激活的 `ICqrsObserver` 观察者实现。 返回：同一个 `services`，便于链式配置。 |
| 方法 | `IServiceCollection AddCqrsPerformanceBehavior(IServiceCollection services, Action<PerformanceBehaviorOptions>? configure, ServiceLifetime lifetime)` | 注册内置 `PerformanceBehavior<T1, T2>` 及其 `PerformanceBehaviorOptions` 配置。 返回：同一个 `services`，便于链式配置。 |
| 方法 | `IServiceCollection AddCqrsPipelineBehavior(IServiceCollection services, Type behaviorType, ServiceLifetime lifetime)` | — |
| 方法 | `IServiceCollection AddCqrsPipelineBehavior<TBehavior>(IServiceCollection services, ServiceLifetime lifetime)` | — |
| 方法 | `IServiceCollection AddCqrsRuntime(IServiceCollection services)` | 安装默认 CQRS runtime。 日志由宿主决定：CQRS 不创建也不拥有进程级日志工厂， runtime 会在首次解析时从容器解析 `ILogger<T>`， 未注册日志基础设施时回退到空实现。 返回：同一个 `services`，便于链式配置。 |
| 方法 | `IServiceCollection AddCqrsRuntime(IServiceCollection services, ILogger dispatcherLogger)` | 安装默认 CQRS runtime 单例，并显式指定 runtime 诊断日志器。 返回：同一个 `services`，便于链式配置。 |
| 方法 | `IServiceCollection AddCqrsRuntime(IServiceCollection services, ILoggerFactory? loggerFactory)` | 安装默认 CQRS runtime，并可选地把调用方提供的标准日志工厂登记到容器。 返回：同一个 `services`，便于链式配置。 |
| 方法 | `IServiceCollection AddCqrsStreamPipelineBehavior(IServiceCollection services, Type behaviorType, ServiceLifetime lifetime)` | — |
| 方法 | `IServiceCollection AddCqrsStreamPipelineBehavior<TBehavior>(IServiceCollection services, ServiceLifetime lifetime)` | — |
| 方法 | `IServiceCollection AddScopedCqrsRuntime(IServiceCollection services, ILoggerFactory? loggerFactory)` | 安装绑定到调用方 DI 作用域的 CQRS runtime，适用于具有 Scoped handler 或依赖的请求宿主。 返回：同一服务集合。 |

### `CqrsStreamInvokerDescriptor` {#type-gframework-cqrs-cqrsstreaminvokerdescriptor}

`public sealed class CqrsStreamInvokerDescriptor`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CqrsStreamInvokerDescriptor(Type handlerType, MethodInfo invokerMethod)` | — |
| 属性 | `Delegate? Invoker { get; }` | — |
| 属性 | `MethodInfo InvokerMethod { get; }` | — |
| 属性 | `Type HandlerType { get; }` | — |
| 方法 | `CqrsStreamInvokerDescriptor Create<TResponse>(Type handlerType, Func<object, object, CancellationToken, IAsyncEnumerable<TResponse>> invoker)` | — |

### `CqrsStreamInvokerDescriptorEntry` {#type-gframework-cqrs-cqrsstreaminvokerdescriptorentry}

`public sealed class CqrsStreamInvokerDescriptorEntry`

描述单个 stream request/response 类型对与其 generated invoker 元数据之间的映射条目。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `CqrsStreamInvokerDescriptorEntry(Type requestType, Type responseType, CqrsStreamInvokerDescriptor descriptor)` | 初始化 stream invoker 描述符映射条目。 |
| 属性 | `CqrsStreamInvokerDescriptor Descriptor { get; }` | 获取对应的 generated stream invoker 描述符。 |
| 属性 | `Type RequestType { get; }` | 获取流式请求运行时类型。 |
| 属性 | `Type ResponseType { get; }` | 获取流式响应元素类型。 |

### `ICqrsHandlerRegistry` {#type-gframework-cqrs-icqrshandlerregistry}

`public interface ICqrsHandlerRegistry`

定义由源码生成器产出的 CQRS 处理器注册器契约。

> 运行时会优先调用实现该接口的程序集级注册器，以避免在冷启动阶段对整个程序集执行反射扫描。 当目标程序集没有生成注册器，或生成注册器因兼容性原因不可用时，运行时仍会回退到反射扫描路径。 日志基于标准 `ILogger`，由运行时注册流水线传入。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void Register(IServiceCollection services, ILogger logger)` | 将当前程序集中的 CQRS 处理器映射注册到目标服务集合。 |

### `ICqrsNotificationInvokerProvider` {#type-gframework-cqrs-icqrsnotificationinvokerprovider}

`public interface ICqrsNotificationInvokerProvider`

定义由源码生成器或手写注册器提供的 notification invoker 元数据契约。

> 该 seam 允许运行时在首次创建 notification dispatch binding 时， 直接复用编译期已知的通知类型调用委托，而不是通过反射闭合泛型方法。 若 provider 希望被默认 runtime 自动接线，还必须同时实现 `IEnumeratesCqrsNotificationInvokerDescriptors`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryGetDescriptor(Type notificationType, out CqrsNotificationInvokerDescriptor? descriptor)` | 尝试为指定通知类型提供运行时调用元数据。 返回：若当前 provider 可处理该通知类型则返回 `true`；否则返回 `false`。 |

### `ICqrsRegistrationService` {#type-gframework-cqrs-icqrsregistrationservice}

`public interface ICqrsRegistrationService`

协调 CQRS 处理器程序集的接入流程。

> 该服务封装“程序集去重 + 生成注册器优先 + 反射回退”的默认接入语义， 让 `GFramework.Core` 的容器层只保留公开入口，而不再直接维护 CQRS handler 注册细节。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void RegisterHandlers(IEnumerable<Assembly> assemblies)` | 注册一个或多个程序集中的 CQRS 处理器。 |

### `ICqrsRequestInvokerProvider` {#type-gframework-cqrs-icqrsrequestinvokerprovider}

`public interface ICqrsRequestInvokerProvider`

定义由源码生成器或手写注册器提供的 request invoker 元数据契约。

> 该 seam 允许运行时在首次创建 request dispatch binding 时， 直接复用编译期已知的请求/响应类型映射，而不是总是通过反射闭合泛型方法生成调用委托。 当当前程序集没有提供匹配项时，dispatcher 仍会回退到既有的反射绑定创建路径。 当前默认 runtime 通过 `IEnumeratesCqrsRequestInvokerDescriptors` 在注册阶段一次性读取并缓存 provider 暴露的描述符；`ICqrsRequestInvokerProvider.TryGetDescriptor(Type, Type, ref CqrsRequestInvokerDescriptor)` 主要用于 provider 自检、测试和显式调用场景，而不是 dispatcher 在分发热路径上的二次回调入口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryGetDescriptor(Type requestType, Type responseType, out CqrsRequestInvokerDescriptor? descriptor)` | 尝试为指定请求/响应类型对提供运行时元数据。 返回：若当前 provider 可处理该请求/响应类型对则返回 `true`；否则返回 `false`。 |

### `ICqrsStreamInvokerProvider` {#type-gframework-cqrs-icqrsstreaminvokerprovider}

`public interface ICqrsStreamInvokerProvider`

定义由源码生成器或手写注册器提供的 stream invoker 元数据契约。

> 该 seam 允许运行时在首次创建 stream dispatch binding 时， 直接复用编译期已知的流式请求/响应类型映射，而不是总是通过反射闭合泛型方法生成调用委托。 当当前程序集没有提供匹配项时，dispatcher 仍会回退到既有的反射 binding 创建路径。 当前默认 runtime 通过 `IEnumeratesCqrsStreamInvokerDescriptors` 在注册阶段一次性读取并缓存 provider 暴露的描述符；`ICqrsStreamInvokerProvider.TryGetDescriptor(Type, Type, ref CqrsStreamInvokerDescriptor)` 主要用于 provider 自检、测试和显式调用场景，而不是 dispatcher 在建流热路径上的二次回调入口。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `bool TryGetDescriptor(Type requestType, Type responseType, out CqrsStreamInvokerDescriptor? descriptor)` | 尝试为指定流式请求/响应类型对提供运行时元数据。 返回：若当前 provider 可处理该流式请求/响应类型对则返回 `true`；否则返回 `false`。 |

### `IEnumeratesCqrsNotificationInvokerDescriptors` {#type-gframework-cqrs-ienumeratescqrsnotificationinvokerdescriptors}

`public interface IEnumeratesCqrsNotificationInvokerDescriptors`

为 generated notification invoker provider 暴露可枚举描述符集合的辅助契约。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IReadOnlyList<CqrsNotificationInvokerDescriptorEntry> GetDescriptors()` | 返回当前 provider 可声明的全部 notification invoker 描述符条目。 返回：按 provider 定义顺序枚举的描述符条目集合。 |

### `IEnumeratesCqrsRequestInvokerDescriptors` {#type-gframework-cqrs-ienumeratescqrsrequestinvokerdescriptors}

`public interface IEnumeratesCqrsRequestInvokerDescriptors`

为 generated request invoker provider 暴露可枚举描述符集合的内部辅助契约。

> registrar 在激活 generated registry 后，会通过该接口读取当前程序集声明的 request invoker 描述符， 并把它们登记到 dispatcher 的进程级弱缓存中。 该接口不改变公开分发语义，只服务于 generated invoker 元数据的运行时接线。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IReadOnlyList<CqrsRequestInvokerDescriptorEntry> GetDescriptors()` | 返回当前 provider 可声明的全部 request invoker 描述符条目。 返回：按 provider 定义顺序枚举的描述符条目集合。 |

### `IEnumeratesCqrsStreamInvokerDescriptors` {#type-gframework-cqrs-ienumeratescqrsstreaminvokerdescriptors}

`public interface IEnumeratesCqrsStreamInvokerDescriptors`

为 generated stream invoker provider 暴露可枚举描述符集合的内部辅助契约。

> registrar 在激活 generated registry 后，会通过该接口读取当前程序集声明的 stream invoker 描述符， 并把它们登记到 dispatcher 的进程级弱缓存中。 该接口不改变公开分发语义，只服务于 generated invoker 元数据的运行时接线。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IReadOnlyList<CqrsStreamInvokerDescriptorEntry> GetDescriptors()` | 返回当前 provider 可声明的全部 stream invoker 描述符条目。 返回：按 provider 定义顺序枚举的描述符条目集合。 |

## `GFramework.Cqrs.Cqrs.Behaviors` {#ns-gframework-cqrs-cqrs-behaviors}

### `LoggingBehavior<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-behaviors-loggingbehavior-2}

`public sealed class LoggingBehavior<TRequest, TResponse>`

在 CQRS 请求管道中记录请求开始、完成、取消与失败日志。

> 该行为已迁移到 `GFramework.Cqrs.Cqrs.Behaviors` 命名空间， 实现位于 `GFramework.Cqrs` 程序集，用于承载 CQRS runtime 细节并与旧层解耦。 日志基于标准 `ILogger`：DI 激活时通过构造函数注入 `ILogger<T>`；未注册日志基础设施时回退到空实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>>? logger)` | 在 CQRS 请求管道中记录请求开始、完成、取消与失败日志。 |
| 方法 | `ValueTask<TResponse> Handle(TRequest message, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | 执行日志包装后的下一段请求处理逻辑。 返回：请求处理结果。 |

### `ObservabilityBehavior<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-behaviors-observabilitybehavior-2}

`public sealed class ObservabilityBehavior<TRequest, TResponse>`

在 CQRS 请求管道中集成零外部依赖的追踪（`Activity`）、指标（`CqrsDiagnostics`） 与自定义 `ICqrsObserver` 生命周期回调。

> 当没有注册任何 `ICqrsObserver`，且当前进程没有附着追踪或指标监听器时， `ObservabilityBehavior<T1, T2>.Handle(T, MessageHandlerDelegate<T, T2>, CancellationToken)` 会直接调用下游委托并保持零额外分配。
> 单个 `ICqrsObserver` 回调内部抛出的异常会被安全隔离并记录到日志， 不会中断其余观察者或影响业务请求的返回结果与原始异常传播。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ObservabilityBehavior(IEnumerable<ICqrsObserver>? observers, ILogger<ObservabilityBehavior<TRequest, TResponse>>? logger)` | 在 CQRS 请求管道中集成零外部依赖的追踪（`Activity`）、指标（`CqrsDiagnostics`） 与自定义 `ICqrsObserver` 生命周期回调。 |
| 方法 | `ValueTask<TResponse> Handle(TRequest message, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | 执行带有追踪、指标记录与观察者回调包装的下游请求处理逻辑。 返回：请求处理结果。 |

### `PerformanceBehavior<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-behaviors-performancebehavior-2}

`public sealed class PerformanceBehavior<TRequest, TResponse>`

在 CQRS 请求管道中监控处理耗时，并对达到或超过配置阈值的慢请求发出警告日志与可选回调通知。

> 该行为保留现有公开命名空间以维持消费端兼容性，实现位于 `GFramework.Cqrs` 程序集。
> 日志基于标准 `ILogger`：DI 激活时通过构造函数注入 `ILogger<T>`；未注册日志基础设施时回退到空实现。
> 可通过 `PerformanceBehaviorOptions` 配置启用开关、慢请求阈值与 `PerformanceBehaviorOptions.OnSlowRequest` 回调；未提供选项时默认启用且阈值为 500 ms。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PerformanceBehavior(ILogger<PerformanceBehavior<TRequest, TResponse>>? logger, PerformanceBehaviorOptions? options)` | 在 CQRS 请求管道中监控处理耗时，并对达到或超过配置阈值的慢请求发出警告日志与可选回调通知。 |
| 方法 | `ValueTask<TResponse> Handle(TRequest message, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | 统计当前请求处理耗时，并在达到或超过阈值时记录警告日志与触发慢请求回调。 返回：请求处理结果。 |

### `PerformanceBehaviorOptions` {#type-gframework-cqrs-cqrs-behaviors-performancebehavioroptions}

`public sealed class PerformanceBehaviorOptions`

配置 `PerformanceBehavior<T1, T2>` 的慢请求告警阈值、启用开关与回调接收器。

> 默认启用监控，慢请求阈值为 `500 ms`（`PerformanceBehaviorOptions.DefaultWarningThreshold`），与既有行为保持完全兼容。
> 通常应在组合根完成配置并作为单例注册到依赖注入容器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PerformanceBehaviorOptions()` | — |
| 属性 | `Action<PerformanceBehaviorSlowRequestContext>? OnSlowRequest { get; set; }` | 获取或设置慢请求触发时的可选自定义回调。 该回调即使在未配置日志器或 `LogLevel.Warning` 被禁用时也会在超阈值后触发， 且回调内抛出的异常会被行为隔离以避免覆盖请求结果或原始异常。 |
| 属性 | `bool Enabled { get; set; }` | 获取或设置是否启用性能监控。 设为 `false` 时将完全绕过计时、日志与慢请求回调，直接调用下游委托。 |
| 属性 | `double WarningThresholdMilliseconds { get; set; }` | 以毫秒为单位获取或设置 `PerformanceBehaviorOptions.WarningThreshold`。 |
| 属性 | `TimeSpan WarningThreshold { get; set; }` | 获取或设置触发慢请求告警的耗时阈值。 当请求实际耗时大于或等于该阈值时触发警告日志与 `PerformanceBehaviorOptions.OnSlowRequest` 回调。 |
| 字段 | `static readonly TimeSpan DefaultWarningThreshold` | 默认的慢请求警告阈值（500 毫秒）。 |

### `PerformanceBehaviorSlowRequestContext` {#type-gframework-cqrs-cqrs-behaviors-performancebehaviorslowrequestcontext}

`public readonly struct PerformanceBehaviorSlowRequestContext`

描述一次触发 `PerformanceBehavior<T1, T2>` 慢请求告警的执行上下文快照。

> 该值类型在回调 `PerformanceBehaviorOptions.OnSlowRequest` 时按值传递， 提供请求类型、实际耗时、生效阈值与可选异常信息，避免额外堆分配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PerformanceBehaviorSlowRequestContext(string requestName, Type requestType, Type responseType, TimeSpan elapsed, TimeSpan threshold, Exception? exception)` | 初始化慢请求告警上下文快照。 |
| 属性 | `double ElapsedMilliseconds { get; }` | 获取本次请求实际耗时的毫秒表示。 |
| 属性 | `Exception? Exception { get; }` | 获取请求失败或取消时的异常实例；成功完成时为 `null`。 |
| 属性 | `string RequestName { get; }` | 获取请求类型的简短名称。 |
| 属性 | `TimeSpan Elapsed { get; }` | 获取本次请求的实际耗时。 |
| 属性 | `TimeSpan Threshold { get; }` | 获取触发本次告警的耗时阈值。 |
| 属性 | `Type RequestType { get; }` | 获取请求消息的类型。 |
| 属性 | `Type ResponseType { get; }` | 获取响应类型。 |

## `GFramework.Cqrs.Cqrs.Notification` {#ns-gframework-cqrs-cqrs-notification}

### `AbstractNotificationHandler<TNotification>` {#type-gframework-cqrs-cqrs-notification-abstractnotificationhandler-1}

`public abstract class AbstractNotificationHandler<TNotification>`

抽象通知处理器基类 通过显式构造依赖并实现INotificationHandler接口，为具体的通知处理器提供基础功能 用于处理CQRS模式中的通知消息，支持异步处理

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AbstractNotificationHandler()` | — |
| 方法 | `ValueTask Handle(TNotification notification, CancellationToken cancellationToken)` | 处理指定的通知消息 由具体的通知处理器子类实现通知处理逻辑 返回：表示异步操作完成的ValueTask |

## `GFramework.Cqrs.Cqrs.Request` {#ns-gframework-cqrs-cqrs-request}

### `AbstractRequestHandler<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-request-abstractrequesthandler-2}

`public abstract class AbstractRequestHandler<TRequest, TResponse>`

抽象请求处理器基类，用于处理需要返回具体响应的请求 通过显式构造依赖并实现IRequestHandler接口

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AbstractRequestHandler()` | — |
| 方法 | `ValueTask<TResponse> Handle(TRequest request, CancellationToken cancellationToken)` | 处理请求并返回响应的核心方法 返回：表示异步操作的ValueTask，完成时返回处理结果 |

### `AbstractRequestHandler<TRequest>` {#type-gframework-cqrs-cqrs-request-abstractrequesthandler-1}

`public abstract class AbstractRequestHandler<TRequest>`

抽象请求处理器基类，用于处理不返回具体响应的请求 通过显式构造依赖并实现IRequestHandler接口

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AbstractRequestHandler()` | — |
| 方法 | `ValueTask<Unit> Handle(TRequest request, CancellationToken cancellationToken)` | 处理请求的核心方法 返回：表示异步操作的ValueTask，完成时返回Unit值 |

### `AbstractStreamRequestHandler<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-request-abstractstreamrequesthandler-2}

`public abstract class AbstractStreamRequestHandler<TRequest, TResponse>`

抽象流式请求处理器基类 通过显式构造依赖并实现IStreamRequestHandler接口，为具体的流式请求处理器提供基础功能 支持流式处理请求并产生异步可枚举的响应序列，适用于需要逐步返回结果的请求处理场景

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `AbstractStreamRequestHandler()` | — |
| 方法 | `IAsyncEnumerable<TResponse> Handle(TRequest request, CancellationToken cancellationToken)` | 处理流式请求并返回异步可枚举的响应序列 由具体的流式请求处理器子类实现流式请求处理逻辑 返回：异步可枚举的响应序列，每个元素类型为TResponse |

## `GFramework.Cqrs.Diagnostics` {#ns-gframework-cqrs-diagnostics}

### `CqrsDiagnostics` {#type-gframework-cqrs-diagnostics-cqrsdiagnostics}

`public static class CqrsDiagnostics`

提供 CQRS 运行时内置的零外部依赖诊断原语（`ActivitySource` 与 `Meter`）。

> 所有追踪与指标设施均直接基于 .NET BCL 内置类型构建，不引入第三方可观测性 NuGet 包。
> 宿主可通过 `ActivityListener`、`MeterListener` 或任意 OpenTelemetry 导出器订阅 `CqrsDiagnostics.ActivitySourceName` 与 `CqrsDiagnostics.MeterName`。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `ActivitySource ActivitySource { get; }` | 获取 CQRS 请求追踪使用的共享 `ActivitySource`。 |
| 属性 | `bool HasActivityListeners { get; }` | 获取当前是否存在任何订阅了 `CqrsDiagnostics.ActivitySource` 的追踪监听器。 |
| 属性 | `bool HasMetricListeners { get; }` | 获取当前是否存在任何订阅了 CQRS 内置指标仪器的监听器。 |
| 属性 | `Counter<long> RequestCount { get; }` | 获取记录已处理 CQRS 请求总次数的计数器。 |
| 属性 | `Counter<long> RequestErrorCount { get; }` | 获取记录失败或取消 CQRS 请求次数的计数器。 |
| 属性 | `Histogram<double> RequestDurationMilliseconds { get; }` | 获取记录 CQRS 请求处理耗时（毫秒）的直方图。 |
| 属性 | `Meter Meter { get; }` | 获取 CQRS 运行时指标使用的共享 `Meter`。 |
| 字段 | `const string ActivitySourceName` | CQRS 分布式追踪 `ActivitySource` 的名称。 |
| 字段 | `const string ExceptionTypeTag` | 标记失败或取消时异常类型的追踪与指标标签键。 |
| 字段 | `const string MeterName` | CQRS 运行时指标 `Meter` 的名称。 |
| 字段 | `const string OutcomeCancelled` | 表示请求被取消的 `CqrsDiagnostics.OutcomeTag` 标签值。 |
| 字段 | `const string OutcomeError` | 表示请求因未处理异常失败的 `CqrsDiagnostics.OutcomeTag` 标签值。 |
| 字段 | `const string OutcomeSuccess` | 表示请求成功完成的 `CqrsDiagnostics.OutcomeTag` 标签值。 |
| 字段 | `const string OutcomeTag` | 标记请求执行结果的追踪与指标标签键。 |
| 字段 | `const string RequestCountInstrumentName` | 请求总次数计数器的指标名称。 |
| 字段 | `const string RequestDurationInstrumentName` | 请求处理耗时直方图的指标名称（单位：毫秒）。 |
| 字段 | `const string RequestErrorCountInstrumentName` | 请求失败或取消次数计数器的指标名称。 |
| 字段 | `const string RequestTypeTag` | 标记请求类型的追踪与指标标签键。 |
| 字段 | `const string ResponseTypeTag` | 标记响应类型的追踪与指标标签键。 |

## `GFramework.Cqrs.Extensions` {#ns-gframework-cqrs-extensions}

### `NotificationPublisherRegistrationExtensions` {#type-gframework-cqrs-extensions-notificationpublisherregistrationextensions}

`public static class NotificationPublisherRegistrationExtensions`

为 CQRS runtime 提供 notification publisher 策略的组合根注册入口。

> 默认 runtime 只会消费一个 `INotificationPublisher` 实例，因此该扩展类把“选择哪种策略”显式收敛到容器配置阶段。
> 这些入口应在 runtime 创建前调用；对于走标准 `GFramework.Core` 启动路径的架构，它们会被 `CqrsRuntimeModule` 自动复用。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IServiceCollection UseNotificationPublisher(IServiceCollection services, INotificationPublisher notificationPublisher)` | 将指定的 notification publisher 实例注册为当前容器唯一的发布策略。 返回：同一个 `services`，便于在组合根中继续链式配置。 |
| 方法 | `IServiceCollection UseNotificationPublisher<TNotificationPublisher>(IServiceCollection services)` | 将指定类型的 notification publisher 注册为当前容器唯一的发布策略。 返回：同一个 `services`，便于在组合根中继续链式配置。 |
| 方法 | `IServiceCollection UseSequentialContinueOnExceptionNotificationPublisher(IServiceCollection services)` | 将内置 `SequentialContinueOnExceptionNotificationPublisher` 注册为当前容器唯一的 notification publisher 策略。 返回：同一个 `services`，便于在组合根中继续链式配置。 |
| 方法 | `IServiceCollection UseSequentialNotificationPublisher(IServiceCollection services)` | 将内置 `SequentialNotificationPublisher` 注册为当前容器唯一的 notification publisher 策略。 返回：同一个 `services`，便于在组合根中继续链式配置。 |
| 方法 | `IServiceCollection UseTaskWhenAllNotificationPublisher(IServiceCollection services)` | 将内置 `TaskWhenAllNotificationPublisher` 注册为当前容器唯一的 notification publisher 策略。 返回：同一个 `services`，便于在组合根中继续链式配置。 |

## `GFramework.Cqrs.Notification` {#ns-gframework-cqrs-notification}

### `INotificationPublisher` {#type-gframework-cqrs-notification-inotificationpublisher}

`public interface INotificationPublisher`

定义默认 CQRS runtime 的通知发布策略。

> dispatcher 会先解析当前通知对应的处理器集合，再把本次发布上下文交给该抽象决定执行顺序。
> 实现应把 `NotificationPublishContext<T>.Handlers` 视为当前发布调用的瞬时数据， 不要跨发布缓存处理器实例或假设它们已经脱离当前上下文。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `ValueTask PublishAsync<TNotification>(NotificationPublishContext<TNotification> context, CancellationToken cancellationToken)` | 执行一次通知发布。 返回：表示通知发布完成的值任务。 |

### `NotificationBase<TInput>` {#type-gframework-cqrs-notification-notificationbase-1}

`public abstract class NotificationBase<TInput>`

为携带输入模型的 CQRS 通知提供统一基类。

> 可选的数据包装基类；直接实现消息接口同样有效，不要求 Architecture。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `NotificationBase(TInput input)` | 为携带输入模型的 CQRS 通知提供统一基类。 |
| 属性 | `TInput Input { get; }` | 获取通知广播时携带的输入对象。 |

### `NotificationPublishContext<TNotification>` {#type-gframework-cqrs-notification-notificationpublishcontext-1}

`public abstract class NotificationPublishContext<TNotification>`

表示一次通知发布调用的执行上下文。

> 该上下文把“当前通知”“已解析处理器集合”和“执行单个处理器”的入口收敛到同一对象中， 使发布策略只需决定遍历、排序或并发方式，而无需了解 dispatcher 的解析和调用细节。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `NotificationPublishContext(TNotification notification, IReadOnlyList<object> handlers)` | 初始化一次通知发布上下文。 |
| 属性 | `IReadOnlyList<object> Handlers { get; }` | 获取当前发布调用已解析到的处理器集合。 |
| 属性 | `TNotification Notification { get; }` | 获取当前要发布的通知。 |
| 方法 | `ValueTask InvokeHandlerAsync(object handler, CancellationToken cancellationToken)` | 执行单个通知处理器。 返回：表示当前处理器执行完成的值任务。 |

### `SequentialContinueOnExceptionNotificationPublisher` {#type-gframework-cqrs-notification-sequentialcontinueonexceptionnotificationpublisher}

`public sealed class SequentialContinueOnExceptionNotificationPublisher`

以顺序方式逐个执行全部通知处理器，并在单个或多个处理器抛出异常后继续执行剩余处理器。

> 与 `SequentialNotificationPublisher` 不同，该实现不会在首个处理器异常处中止后续处理器， 而是在全部处理器按既定顺序执行结束后将所有收集到的异常聚合为 `AggregateException` 抛出（即便仅有一个处理器失败）。
> 取消语义：当处理器抛出 `OperationCanceledException` 且调用方传入的 `cancellationToken` 已请求取消时，发布器会立即停止调用剩余处理器；若此前尚无其他处理器异常则保留原取消异常直接传播， 若此前已收集到其他处理器异常则会连同该取消异常一起聚合为 `AggregateException` 以避免丢失早期失败。 若调用方令牌未被取消而处理器因内部令牌抛出 `OperationCanceledException`，该异常会作为普通处理器失败收集并继续执行后续处理器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SequentialContinueOnExceptionNotificationPublisher()` | — |
| 方法 | `ValueTask PublishAsync<TNotification>(NotificationPublishContext<TNotification> context, CancellationToken cancellationToken)` | 按既定顺序依次执行当前通知的所有处理器，并在全部完成后聚合抛出所有异常。 返回：表示所有处理器都已按顺序执行完成的值任务。 |

### `SequentialNotificationPublisher` {#type-gframework-cqrs-notification-sequentialnotificationpublisher}

`public sealed class SequentialNotificationPublisher`

以内置顺序策略逐个分发通知处理器。

> 该实现完整保留默认 CQRS runtime 的既有通知语义：按已解析顺序逐个执行处理器。
> 当任意处理器抛出异常时，后续处理器不会继续执行，因此更适合存在顺序依赖或希望尽早暴露首个失败的场景。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SequentialNotificationPublisher()` | — |
| 方法 | `ValueTask PublishAsync<TNotification>(NotificationPublishContext<TNotification> context, CancellationToken cancellationToken)` | 按既定顺序逐个执行当前通知的处理器。 返回：表示通知发布完成的值任务。 |

### `TaskWhenAllNotificationPublisher` {#type-gframework-cqrs-notification-taskwhenallnotificationpublisher}

`public sealed class TaskWhenAllNotificationPublisher`

以内置 `Task.WhenAll(...)` 策略并行分发通知处理器。

> 该实现会先为当前发布调用中的每个处理器创建独立执行任务，再等待全部任务完成。
> 它不会保留默认顺序发布器的“首个异常立即停止”语义；如果多个处理器失败，返回任务会聚合这些异常。
> 适合处理器之间互不依赖，且调用方更关心总耗时而不是处理顺序的场景。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `TaskWhenAllNotificationPublisher()` | — |
| 方法 | `ValueTask PublishAsync<TNotification>(NotificationPublishContext<TNotification> context, CancellationToken cancellationToken)` | 并行启动当前通知的所有处理器，并等待它们全部结束。 返回：表示所有处理器都已完成的值任务。 |

## `GFramework.Cqrs.Request` {#ns-gframework-cqrs-request}

### `RequestBase<TInput, TResponse>` {#type-gframework-cqrs-request-requestbase-2}

`public abstract class RequestBase<TInput, TResponse>`

为携带输入模型的通用 CQRS 请求提供统一基类。

> 可选的数据包装基类；直接实现消息接口同样有效，不要求 Architecture。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RequestBase(TInput input)` | 为携带输入模型的通用 CQRS 请求提供统一基类。 |
| 属性 | `TInput Input { get; }` | 获取请求执行时携带的输入对象。 |
