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
| Namespaces | 9 |
| Documented Types | 96 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Cqrs`](#ns-gframework-cqrs) | 19 |
| [`GFramework.Cqrs.Cqrs.Behaviors`](#ns-gframework-cqrs-cqrs-behaviors) | 7 |
| [`GFramework.Cqrs.Cqrs.Notification`](#ns-gframework-cqrs-cqrs-notification) | 1 |
| [`GFramework.Cqrs.Cqrs.Request`](#ns-gframework-cqrs-cqrs-request) | 3 |
| [`GFramework.Cqrs.Diagnostics`](#ns-gframework-cqrs-diagnostics) | 1 |
| [`GFramework.Cqrs.Extensions`](#ns-gframework-cqrs-extensions) | 1 |
| [`GFramework.Cqrs.Internal`](#ns-gframework-cqrs-internal) | 55 |
| [`GFramework.Cqrs.Notification`](#ns-gframework-cqrs-notification) | 8 |
| [`GFramework.Cqrs.Request`](#ns-gframework-cqrs-request) | 1 |

## `GFramework.Cqrs` {#ns-gframework-cqrs}

### `CqrsHandlerRegistryAttribute` {#type-gframework-cqrs-cqrshandlerregistryattribute}

声明程序集内可供运行时直接调用的 CQRS 处理器注册器类型。

> 该特性通常由源码生成器自动添加到消费端程序集。 运行时读取到该特性后，会优先实例化对应的 `ICqrsHandlerRegistry`， 以常量时间获取处理器注册映射，而不是遍历程序集中的全部类型。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsHandlerRegistryAttribute(Type)` | 声明程序集内可供运行时直接调用的 CQRS 处理器注册器类型。 |
| Property | `RegistryType` | 获取承载 CQRS 处理器注册逻辑的注册器类型。 |

### `CqrsNotificationInvokerDescriptor` {#type-gframework-cqrs-cqrsnotificationinvokerdescriptor}

Describes a notification handler invocation without requiring generated method lookup.

> Generated consumers use `CqrsNotificationInvokerDescriptor.Create(Type, Func<object, object, CancellationToken, ValueTask>)` with a typed static delegate. The `MethodInfo` constructor is reserved for explicitly discovered runtime metadata.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsNotificationInvokerDescriptor(Type handlerType, MethodInfo invokerMethod)` | Describes a runtime-discovered static method for the explicit reflection path. |
| Constructor | `CqrsNotificationInvokerDescriptor(Type, Delegate, bool)` | Captures a single stateless delegate; process-wide metadata must never retain scoped services. |
| Property | `HandlerType` | The notification handler service type resolved from the current provider. |
| Property | `Invoker` | The compiled invocation delegate, or null for explicitly reflected metadata. |
| Property | `InvokerMethod` | The original static method metadata, retained for explicit dynamic consumers and diagnostics. |
| Property | `IsDirectHandlerInvocation` | Gets a value indicating whether `CqrsNotificationInvokerDescriptor.Invoker` is a generated pass-through forwarding directly to `INotificationHandler<TNotification>.Handle` without custom behavior. |
| Method | `Create(Type handlerType, Func<object, object, CancellationToken, ValueTask> invoker)` | Creates generated metadata from a typed static method group without reflective binding. Returns: Immutable invocation metadata. |
| Method | `CreateDirect(Type handlerType, Func<object, object, CancellationToken, ValueTask> invoker)` | Creates generated metadata marked as a pure direct `INotificationHandler<TNotification>.Handle` forwarding stub so runtime and mediator fast paths can bypass delegate indirection without bypassing custom invokers. Returns: Immutable invocation metadata flagged for direct handler invocation. |

### `CqrsNotificationInvokerDescriptorEntry` {#type-gframework-cqrs-cqrsnotificationinvokerdescriptorentry}

描述单个 notification 类型与其 generated invoker 元数据之间的映射条目。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsNotificationInvokerDescriptorEntry(Type notificationType, CqrsNotificationInvokerDescriptor descriptor)` | 初始化 notification invoker 描述符映射条目。 |
| Property | `Descriptor` | 获取对应的 generated notification invoker 描述符。 |
| Property | `NotificationType` | 获取通知运行时类型。 |

### `CqrsReflectionFallbackAttribute` {#type-gframework-cqrs-cqrsreflectionfallbackattribute}

标记程序集中的 CQRS 生成注册器仍需要运行时补充反射扫描。

> 该特性通常由源码生成器自动添加到消费端程序集。 当生成器只能安全生成部分 handler 映射时，运行时会先执行生成注册器，再补一次带去重的反射扫描， 以覆盖那些生成代码无法直接引用的 handler 类型。 允许同一程序集声明多个该特性实例，以便生成器把“可直接引用的 fallback handlers” 和“仍需按名称恢复的 fallback handlers”拆成独立元数据块，进一步减少运行时字符串查找成本。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsReflectionFallbackAttribute()` | 初始化 `CqrsReflectionFallbackAttribute`，保留旧版“仅标记需要补扫”的语义。 |
| Constructor | `CqrsReflectionFallbackAttribute(string[] fallbackHandlerTypeNames)` | 初始化 `CqrsReflectionFallbackAttribute`。 |
| Constructor | `CqrsReflectionFallbackAttribute(Type[] fallbackHandlerTypes)` | 初始化 `CqrsReflectionFallbackAttribute`。 |
| Property | `FallbackHandlerTypeNames` | 获取需要运行时补充反射注册的处理器类型全名集合。 |
| Property | `FallbackHandlerTypes` | 获取可直接供运行时补充反射注册的处理器类型集合。 |

### `CqrsRequestInvokerDescriptor` {#type-gframework-cqrs-cqrsrequestinvokerdescriptor}

Describes a request handler invocation without requiring generated method lookup.

> Generated consumers use Create with a typed static delegate. The MethodInfo constructor is reserved for explicitly discovered runtime metadata; it is not used by the generated registration path.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsRequestInvokerDescriptor(Type handlerType, MethodInfo invokerMethod)` | Describes a runtime-discovered static method for the explicit reflection path. |
| Constructor | `CqrsRequestInvokerDescriptor(Type, Delegate)` | Captures a single stateless delegate; process-wide metadata must never retain scoped services. |
| Property | `HandlerType` | The handler service type resolved from the current provider for every invocation. |
| Property | `Invoker` | The compiled invocation delegate, or null for explicitly reflected metadata. |
| Property | `InvokerMethod` | The original static method metadata, retained for explicit dynamic consumers and diagnostics. |
| Method | `Create<TResponse>(Type handlerType, Func<object, object, CancellationToken, ValueTask<TResponse>> invoker)` | Creates generated metadata from a typed method group without reflective binding. Returns: Immutable invocation metadata. |

### `CqrsRequestInvokerDescriptorEntry` {#type-gframework-cqrs-cqrsrequestinvokerdescriptorentry}

描述单个 request/response 类型对与其 generated invoker 元数据之间的映射条目。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsRequestInvokerDescriptorEntry(Type requestType, Type responseType, CqrsRequestInvokerDescriptor descriptor)` | 初始化 request invoker 描述符映射条目。 |
| Property | `Descriptor` | 获取对应的 generated request invoker 描述符。 |
| Property | `RequestType` | 获取请求运行时类型。 |
| Property | `ResponseType` | 获取响应运行时类型。 |

### `CqrsRuntimeFactory` {#type-gframework-cqrs-cqrsruntimefactory}

提供 CQRS runtime 默认实现的跨程序集创建入口。

> 该工厂基于标准 `IServiceProvider` / `IServiceCollection` 工作， 使 CQRS runtime 可以脱离 Architecture 独立安装；架构集成入口见 `GFramework.Cqrs.CqrsRuntimeModule` 与 `GFramework.Cqrs.Extensions`。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CreateHandlerRegistrar(IServiceCollection services, ILogger logger)` | 创建默认 CQRS 处理器注册器。 Returns: 默认 CQRS handler registrar。 |
| Method | `CreateRegistrationService(ICqrsHandlerRegistrar registrar, ILogger logger)` | 创建默认的 CQRS 程序集注册协调器。 Returns: 默认 CQRS 程序集注册协调器。 |
| Method | `CreateRuntime(IServiceProvider provider, ILogger logger)` | 创建默认 CQRS runtime 分发器。 Returns: 默认 CQRS runtime。 |
| Method | `CreateRuntime(IServiceProvider provider, ILogger logger, INotificationPublisher notificationPublisher)` | 创建默认 CQRS runtime 分发器，并允许调用方指定通知发布策略。 Returns: 默认 CQRS runtime。 |
| Method | `CreateRuntime(IServiceProvider provider, INotificationPublisher notificationPublisher)` | 创建默认 CQRS runtime 分发器，并从 provider 解析 runtime 诊断日志器。 Returns: 默认 CQRS runtime。 |

### `CqrsRuntimeModule` {#type-gframework-cqrs-cqrsruntimemodule}

Explicit configuration-only CQRS module; the runtime remains usable without Architecture.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsRuntimeModule()` | Creates a configuration-only CQRS module that registers the runtime without scanning assemblies. |
| Constructor | `CqrsRuntimeModule(Assembly[] handlerAssemblies)` | Creates a CQRS module that registers the runtime and discovers handlers from the specified assemblies. |
| Constructor | `CqrsRuntimeModule(ICqrsHandlerRegistry[] handlerRegistries)` | Creates an AOT-compatible CQRS module that registers the runtime and one or more source-generated handler registries without reflective assembly scanning. |
| Method | `ConfigureServices(IServiceCollection)` | Inherited documentation. |

### `CqrsServiceCollectionExtensions` {#type-gframework-cqrs-cqrsservicecollectionextensions}

提供 CQRS runtime 的标准 `IServiceCollection` 组合根注册入口。 这些扩展不依赖 Architecture：任意使用标准 DI 的应用都可以独立安装并使用 request、notification、stream 与 pipeline 能力。

> 推荐接入顺序：先 `AddCqrsRuntime`，再按需 `AddCqrsPipelineBehavior` / `AddCqrsStreamPipelineBehavior` / `AddCqrsHandlersFromAssembly`。所有注册都发生在 provider 构建之前； 生命周期快照会在已构建的 `IServiceProvider` 首次解析运行时生成不可变副本且不再持有 `IServiceCollection`，请勿在解析已构建 provider 的同时并发修改原服务集合。
> Architecture 用户可直接在 `ConfigureServices` 中使用这些扩展， 或通过显式配置模块安装 `CqrsRuntimeModule`。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddCqrsHandlers(IServiceCollection services, ICqrsHandlerRegistry registry, ILogger logger)` | Registers a generated instance without scanning assemblies or activating types reflectively. Returns: The same service collection; repeating the same registry type is idempotent. |
| Method | `AddCqrsHandlersFromAssemblies(IServiceCollection services, IEnumerable<Assembly> assemblies)` | 从多个程序集显式注册 CQRS 处理器。 同一程序集只会被接入一次，避免重复配置产生重复 handler 映射。 Returns: 同一个 `services`，便于链式配置。 |
| Method | `AddCqrsHandlersFromAssembly(IServiceCollection services, Assembly assembly)` | 从指定程序集显式注册 CQRS 处理器。 运行时会优先使用程序集级源码生成注册器；若不存在可用注册器，则自动回退到反射扫描。 Returns: 同一个 `services`，便于链式配置。 |
| Method | `AddCqrsObservability(IServiceCollection services, ServiceLifetime lifetime)` | 注册内置 `ObservabilityBehavior<T1, T2>`，启用零外部依赖的追踪、指标与 `ICqrsObserver` 回调管线。 Returns: 同一个 `services`，便于链式配置。 |
| Method | `AddCqrsObserver(IServiceCollection services, ICqrsObserver observer)` | 向容器追加一个预先构造的 `ICqrsObserver` 单例观察者实例。 Returns: 同一个 `services`，便于链式配置。 |
| Method | `AddCqrsObserver<TObserver>(IServiceCollection services, ServiceLifetime lifetime)` | 向容器追加一个基于类型激活的 `ICqrsObserver` 观察者实现。 Returns: 同一个 `services`，便于链式配置。 |
| Method | `AddCqrsPerformanceBehavior(IServiceCollection services, Action<PerformanceBehaviorOptions> configure, ServiceLifetime lifetime)` | 注册内置 `PerformanceBehavior<T1, T2>` 及其 `PerformanceBehaviorOptions` 配置。 Returns: 同一个 `services`，便于链式配置。 |
| Method | `AddCqrsPipelineBehavior(IServiceCollection services, Type behaviorType, ServiceLifetime lifetime)` | Registers a closed or open generic request behavior before building the provider. Returns: The original collection. |
| Method | `AddCqrsPipelineBehavior<TBehavior>(IServiceCollection services, ServiceLifetime lifetime)` | Registers a closed request behavior with an explicit DI lifetime. Returns: The original collection. |
| Method | `AddCqrsRuntime(IServiceCollection services)` | 安装默认 CQRS runtime。 日志由宿主决定：CQRS 不创建也不拥有进程级日志工厂， runtime 会在首次解析时从容器解析 `ILogger<T>`， 未注册日志基础设施时回退到空实现。 Returns: 同一个 `services`，便于链式配置。 |
| Method | `AddCqrsRuntime(IServiceCollection services, ILogger dispatcherLogger)` | 安装默认 CQRS runtime 单例，并显式指定 runtime 诊断日志器。 Returns: 同一个 `services`，便于链式配置。 |
| Method | `AddCqrsRuntime(IServiceCollection services, ILoggerFactory loggerFactory)` | 安装默认 CQRS runtime，并可选地把调用方提供的标准日志工厂登记到容器。 Returns: 同一个 `services`，便于链式配置。 |
| Method | `AddCqrsStreamPipelineBehavior(IServiceCollection services, Type behaviorType, ServiceLifetime lifetime)` | Registers a closed or open generic stream behavior before building the provider. Returns: The original collection. |
| Method | `AddCqrsStreamPipelineBehavior<TBehavior>(IServiceCollection services, ServiceLifetime lifetime)` | Registers a closed stream behavior with an explicit DI lifetime. Returns: The original collection. |
| Method | `AddScopedCqrsRuntime(IServiceCollection services, ILoggerFactory loggerFactory)` | 安装绑定到调用方 DI 作用域的 CQRS runtime，适用于具有 Scoped handler 或依赖的请求宿主。 Returns: 同一服务集合。 |
| Method | `RegisterPipelineBehavior(IServiceCollection, Type, Type, ServiceLifetime)` | Validates the complete mapping before adding any descriptors to the collection. |
| Method | `ResolveRegistrationService(IServiceCollection)` | 获取当前服务集合中的程序集注册协调器；尚未安装时按需创建并登记实例绑定。 实例绑定让后续多次 handler 注册共享同一份程序集去重状态。 注册阶段日志优先复用服务集合中已登记的标准 `ILoggerFactory` 实例；不存在时回退到空实现，注册期诊断默认静默。 |

### `CqrsStreamInvokerDescriptor` {#type-gframework-cqrs-cqrsstreaminvokerdescriptor}

Describes a stream handler invocation without requiring generated method lookup.

> Generated consumers use Create with a typed static delegate. The MethodInfo constructor is reserved for explicitly discovered runtime metadata; it is not used by the generated registration path.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsStreamInvokerDescriptor(Type handlerType, MethodInfo invokerMethod)` | Describes a runtime-discovered static method for the explicit reflection path. |
| Constructor | `CqrsStreamInvokerDescriptor(Type, Delegate)` | Captures a single stateless delegate; process-wide metadata must never retain scoped services. |
| Property | `HandlerType` | The handler service type resolved from the current provider for every invocation. |
| Property | `Invoker` | The compiled invocation delegate, or null for explicitly reflected metadata. |
| Property | `InvokerMethod` | The original static method metadata, retained for explicit dynamic consumers and diagnostics. |
| Method | `Create<TResponse>(Type handlerType, Func<object, object, CancellationToken, IAsyncEnumerable<TResponse>> invoker)` | Creates generated metadata from a typed method group without reflective binding. Returns: Immutable invocation metadata. |

### `CqrsStreamInvokerDescriptorEntry` {#type-gframework-cqrs-cqrsstreaminvokerdescriptorentry}

描述单个 stream request/response 类型对与其 generated invoker 元数据之间的映射条目。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsStreamInvokerDescriptorEntry(Type requestType, Type responseType, CqrsStreamInvokerDescriptor descriptor)` | 初始化 stream invoker 描述符映射条目。 |
| Property | `Descriptor` | 获取对应的 generated stream invoker 描述符。 |
| Property | `RequestType` | 获取流式请求运行时类型。 |
| Property | `ResponseType` | 获取流式响应元素类型。 |

### `ICqrsHandlerRegistry` {#type-gframework-cqrs-icqrshandlerregistry}

定义由源码生成器产出的 CQRS 处理器注册器契约。

> 运行时会优先调用实现该接口的程序集级注册器，以避免在冷启动阶段对整个程序集执行反射扫描。 当目标程序集没有生成注册器，或生成注册器因兼容性原因不可用时，运行时仍会回退到反射扫描路径。 日志基于标准 `ILogger`，由运行时注册流水线传入。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Register(IServiceCollection services, ILogger logger)` | 将当前程序集中的 CQRS 处理器映射注册到目标服务集合。 |

### `ICqrsNotificationInvokerProvider` {#type-gframework-cqrs-icqrsnotificationinvokerprovider}

定义由源码生成器或手写注册器提供的 notification invoker 元数据契约。

> 该 seam 允许运行时在首次创建 notification dispatch binding 时， 直接复用编译期已知的通知类型调用委托，而不是通过反射闭合泛型方法。 若 provider 希望被默认 runtime 自动接线，还必须同时实现 `IEnumeratesCqrsNotificationInvokerDescriptors`。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `TryGetDescriptor(Type notificationType, ref CqrsNotificationInvokerDescriptor descriptor)` | 尝试为指定通知类型提供运行时调用元数据。 Returns: 若当前 provider 可处理该通知类型则返回 `true`；否则返回 `false`。 |

### `ICqrsRegistrationService` {#type-gframework-cqrs-icqrsregistrationservice}

协调 CQRS 处理器程序集的接入流程。

> 该服务封装“程序集去重 + 生成注册器优先 + 反射回退”的默认接入语义， 让 `GFramework.Core` 的容器层只保留公开入口，而不再直接维护 CQRS handler 注册细节。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `RegisterHandlers(IEnumerable<Assembly> assemblies)` | 注册一个或多个程序集中的 CQRS 处理器。 |

### `ICqrsRequestInvokerProvider` {#type-gframework-cqrs-icqrsrequestinvokerprovider}

定义由源码生成器或手写注册器提供的 request invoker 元数据契约。

> 该 seam 允许运行时在首次创建 request dispatch binding 时， 直接复用编译期已知的请求/响应类型映射，而不是总是通过反射闭合泛型方法生成调用委托。 当当前程序集没有提供匹配项时，dispatcher 仍会回退到既有的反射绑定创建路径。 当前默认 runtime 通过 `IEnumeratesCqrsRequestInvokerDescriptors` 在注册阶段一次性读取并缓存 provider 暴露的描述符；`ICqrsRequestInvokerProvider.TryGetDescriptor(Type, Type, ref CqrsRequestInvokerDescriptor)` 主要用于 provider 自检、测试和显式调用场景，而不是 dispatcher 在分发热路径上的二次回调入口。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `TryGetDescriptor(Type requestType, Type responseType, ref CqrsRequestInvokerDescriptor descriptor)` | 尝试为指定请求/响应类型对提供运行时元数据。 Returns: 若当前 provider 可处理该请求/响应类型对则返回 `true`；否则返回 `false`。 |

### `ICqrsStreamInvokerProvider` {#type-gframework-cqrs-icqrsstreaminvokerprovider}

定义由源码生成器或手写注册器提供的 stream invoker 元数据契约。

> 该 seam 允许运行时在首次创建 stream dispatch binding 时， 直接复用编译期已知的流式请求/响应类型映射，而不是总是通过反射闭合泛型方法生成调用委托。 当当前程序集没有提供匹配项时，dispatcher 仍会回退到既有的反射 binding 创建路径。 当前默认 runtime 通过 `IEnumeratesCqrsStreamInvokerDescriptors` 在注册阶段一次性读取并缓存 provider 暴露的描述符；`ICqrsStreamInvokerProvider.TryGetDescriptor(Type, Type, ref CqrsStreamInvokerDescriptor)` 主要用于 provider 自检、测试和显式调用场景，而不是 dispatcher 在建流热路径上的二次回调入口。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `TryGetDescriptor(Type requestType, Type responseType, ref CqrsStreamInvokerDescriptor descriptor)` | 尝试为指定流式请求/响应类型对提供运行时元数据。 Returns: 若当前 provider 可处理该流式请求/响应类型对则返回 `true`；否则返回 `false`。 |

### `IEnumeratesCqrsNotificationInvokerDescriptors` {#type-gframework-cqrs-ienumeratescqrsnotificationinvokerdescriptors}

为 generated notification invoker provider 暴露可枚举描述符集合的辅助契约。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetDescriptors()` | 返回当前 provider 可声明的全部 notification invoker 描述符条目。 Returns: 按 provider 定义顺序枚举的描述符条目集合。 |

### `IEnumeratesCqrsRequestInvokerDescriptors` {#type-gframework-cqrs-ienumeratescqrsrequestinvokerdescriptors}

为 generated request invoker provider 暴露可枚举描述符集合的内部辅助契约。

> registrar 在激活 generated registry 后，会通过该接口读取当前程序集声明的 request invoker 描述符， 并把它们登记到 dispatcher 的进程级弱缓存中。 该接口不改变公开分发语义，只服务于 generated invoker 元数据的运行时接线。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetDescriptors()` | 返回当前 provider 可声明的全部 request invoker 描述符条目。 Returns: 按 provider 定义顺序枚举的描述符条目集合。 |

### `IEnumeratesCqrsStreamInvokerDescriptors` {#type-gframework-cqrs-ienumeratescqrsstreaminvokerdescriptors}

为 generated stream invoker provider 暴露可枚举描述符集合的内部辅助契约。

> registrar 在激活 generated registry 后，会通过该接口读取当前程序集声明的 stream invoker 描述符， 并把它们登记到 dispatcher 的进程级弱缓存中。 该接口不改变公开分发语义，只服务于 generated invoker 元数据的运行时接线。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GetDescriptors()` | 返回当前 provider 可声明的全部 stream invoker 描述符条目。 Returns: 按 provider 定义顺序枚举的描述符条目集合。 |

## `GFramework.Cqrs.Cqrs.Behaviors` {#ns-gframework-cqrs-cqrs-behaviors}

### `CqrsBehaviorLog` {#type-gframework-cqrs-cqrs-behaviors-cqrsbehaviorlog}

为 CQRS 管道内置日志与性能监控行为提供零装箱 `LoggerMessageAttribute` 静态日志方法。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `HandledRequest(ILogger logger, string requestName, double elapsedMilliseconds)` | 记录请求成功处理完成与耗时的调试日志。 |
| Method | `HandlingRequest(ILogger logger, string requestName)` | 记录请求开始处理的调试日志。 |
| Method | `LongRunningRequest(ILogger logger, string requestName, double elapsedMilliseconds)` | 记录超过耗时阈值的慢请求警告日志。 |
| Method | `ObserverCallbackFailed(ILogger logger, Exception exception, string requestName, string callbackName)` | 记录自定义观测回调执行失败的警告日志。 |
| Method | `RequestCancelled(ILogger logger, string requestName)` | 记录请求被取消的警告日志。 |
| Method | `RequestFailed(ILogger logger, Exception exception, string requestName, double elapsedMilliseconds)` | 记录请求处理抛出异常与耗时的错误日志。 |
| Method | `SlowRequestCallbackFailed(ILogger logger, Exception exception, string requestName)` | 记录慢请求自定义回调执行失败的警告日志。 |

### `CqrsBehaviorLog.__ObserverCallbackFailedStruct` {#type-gframework-cqrs-cqrs-behaviors-cqrsbehaviorlog-observercallbackfailedstruct}

This API supports the logging infrastructure and is not intended to be used directly from your code. It is subject to change in the future.

### `LoggingBehavior<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-behaviors-loggingbehavior-2}

在 CQRS 请求管道中记录请求开始、完成、取消与失败日志。

> 该行为已迁移到 `GFramework.Cqrs.Cqrs.Behaviors` 命名空间， 实现位于 `GFramework.Cqrs` 程序集，用于承载 CQRS runtime 细节并与旧层解耦。 日志基于标准 `ILogger`：DI 激活时通过构造函数注入 `ILogger<T>`；未注册日志基础设施时回退到空实现。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)` | 在 CQRS 请求管道中记录请求开始、完成、取消与失败日志。 |
| Method | `Handle(TRequest message, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | 执行日志包装后的下一段请求处理逻辑。 Returns: 请求处理结果。 |

### `ObservabilityBehavior<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-behaviors-observabilitybehavior-2}

在 CQRS 请求管道中集成零外部依赖的追踪（`Activity`）、指标（`CqrsDiagnostics`） 与自定义 `ICqrsObserver` 生命周期回调。

> 当没有注册任何 `ICqrsObserver`，且当前进程没有附着追踪或指标监听器时， `ObservabilityBehavior<T1, T2>.Handle(T, MessageHandlerDelegate<T, T2>, CancellationToken)` 会直接调用下游委托并保持零额外分配。
> 单个 `ICqrsObserver` 回调内部抛出的异常会被安全隔离并记录到日志， 不会中断其余观察者或影响业务请求的返回结果与原始异常传播。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ObservabilityBehavior(IEnumerable<ICqrsObserver> observers, ILogger<ObservabilityBehavior<TRequest, TResponse>> logger)` | 在 CQRS 请求管道中集成零外部依赖的追踪（`Activity`）、指标（`CqrsDiagnostics`） 与自定义 `ICqrsObserver` 生命周期回调。 |
| Method | `Handle(TRequest message, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | 执行带有追踪、指标记录与观察者回调包装的下游请求处理逻辑。 Returns: 请求处理结果。 |

### `PerformanceBehavior<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-behaviors-performancebehavior-2}

在 CQRS 请求管道中监控处理耗时，并对达到或超过配置阈值的慢请求发出警告日志与可选回调通知。

> 该行为保留现有公开命名空间以维持消费端兼容性，实现位于 `GFramework.Cqrs` 程序集。
> 日志基于标准 `ILogger`：DI 激活时通过构造函数注入 `ILogger<T>`；未注册日志基础设施时回退到空实现。
> 可通过 `PerformanceBehaviorOptions` 配置启用开关、慢请求阈值与 `PerformanceBehaviorOptions.OnSlowRequest` 回调；未提供选项时默认启用且阈值为 500 ms。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PerformanceBehavior(ILogger<PerformanceBehavior<TRequest, TResponse>> logger, PerformanceBehaviorOptions options)` | 在 CQRS 请求管道中监控处理耗时，并对达到或超过配置阈值的慢请求发出警告日志与可选回调通知。 |
| Method | `Handle(TRequest message, MessageHandlerDelegate<TRequest, TResponse> next, CancellationToken cancellationToken)` | 统计当前请求处理耗时，并在达到或超过阈值时记录警告日志与触发慢请求回调。 Returns: 请求处理结果。 |

### `PerformanceBehaviorOptions` {#type-gframework-cqrs-cqrs-behaviors-performancebehavioroptions}

配置 `PerformanceBehavior<T1, T2>` 的慢请求告警阈值、启用开关与回调接收器。

> 默认启用监控，慢请求阈值为 `500 ms`（`PerformanceBehaviorOptions.DefaultWarningThreshold`），与既有行为保持完全兼容。
> 通常应在组合根完成配置并作为单例注册到依赖注入容器。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Enabled` | 获取或设置是否启用性能监控。 设为 `false` 时将完全绕过计时、日志与慢请求回调，直接调用下游委托。 |
| Property | `OnSlowRequest` | 获取或设置慢请求触发时的可选自定义回调。 该回调即使在未配置日志器或 `LogLevel.Warning` 被禁用时也会在超阈值后触发， 且回调内抛出的异常会被行为隔离以避免覆盖请求结果或原始异常。 |
| Property | `WarningThreshold` | 获取或设置触发慢请求告警的耗时阈值。 当请求实际耗时大于或等于该阈值时触发警告日志与 `PerformanceBehaviorOptions.OnSlowRequest` 回调。 |
| Property | `WarningThresholdMilliseconds` | 以毫秒为单位获取或设置 `PerformanceBehaviorOptions.WarningThreshold`。 |
| Field | `DefaultWarningThreshold` | 默认的慢请求警告阈值（500 毫秒）。 |

### `PerformanceBehaviorSlowRequestContext` {#type-gframework-cqrs-cqrs-behaviors-performancebehaviorslowrequestcontext}

描述一次触发 `PerformanceBehavior<T1, T2>` 慢请求告警的执行上下文快照。

> 该值类型在回调 `PerformanceBehaviorOptions.OnSlowRequest` 时按值传递， 提供请求类型、实际耗时、生效阈值与可选异常信息，避免额外堆分配。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PerformanceBehaviorSlowRequestContext(string requestName, Type requestType, Type responseType, TimeSpan elapsed, TimeSpan threshold, Exception exception)` | 初始化慢请求告警上下文快照。 |
| Property | `Elapsed` | 获取本次请求的实际耗时。 |
| Property | `ElapsedMilliseconds` | 获取本次请求实际耗时的毫秒表示。 |
| Property | `Exception` | 获取请求失败或取消时的异常实例；成功完成时为 `null`。 |
| Property | `RequestName` | 获取请求类型的简短名称。 |
| Property | `RequestType` | 获取请求消息的类型。 |
| Property | `ResponseType` | 获取响应类型。 |
| Property | `Threshold` | 获取触发本次告警的耗时阈值。 |

## `GFramework.Cqrs.Cqrs.Notification` {#ns-gframework-cqrs-cqrs-notification}

### `AbstractNotificationHandler<TNotification>` {#type-gframework-cqrs-cqrs-notification-abstractnotificationhandler-1}

抽象通知处理器基类 通过显式构造依赖并实现INotificationHandler接口，为具体的通知处理器提供基础功能 用于处理CQRS模式中的通知消息，支持异步处理

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Handle(TNotification notification, CancellationToken cancellationToken)` | 处理指定的通知消息 由具体的通知处理器子类实现通知处理逻辑 Returns: 表示异步操作完成的ValueTask |

## `GFramework.Cqrs.Cqrs.Request` {#ns-gframework-cqrs-cqrs-request}

### `AbstractRequestHandler<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-request-abstractrequesthandler-2}

抽象请求处理器基类，用于处理需要返回具体响应的请求 通过显式构造依赖并实现IRequestHandler接口

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Handle(TRequest request, CancellationToken cancellationToken)` | 处理请求并返回响应的核心方法 Returns: 表示异步操作的ValueTask，完成时返回处理结果 |

### `AbstractRequestHandler<TRequest>` {#type-gframework-cqrs-cqrs-request-abstractrequesthandler-1}

抽象请求处理器基类，用于处理不返回具体响应的请求 通过显式构造依赖并实现IRequestHandler接口

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Handle(TRequest request, CancellationToken cancellationToken)` | 处理请求的核心方法 Returns: 表示异步操作的ValueTask，完成时返回Unit值 |

### `AbstractStreamRequestHandler<TRequest, TResponse>` {#type-gframework-cqrs-cqrs-request-abstractstreamrequesthandler-2}

抽象流式请求处理器基类 通过显式构造依赖并实现IStreamRequestHandler接口，为具体的流式请求处理器提供基础功能 支持流式处理请求并产生异步可枚举的响应序列，适用于需要逐步返回结果的请求处理场景

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Handle(TRequest request, CancellationToken cancellationToken)` | 处理流式请求并返回异步可枚举的响应序列 由具体的流式请求处理器子类实现流式请求处理逻辑 Returns: 异步可枚举的响应序列，每个元素类型为TResponse |

## `GFramework.Cqrs.Diagnostics` {#ns-gframework-cqrs-diagnostics}

### `CqrsDiagnostics` {#type-gframework-cqrs-diagnostics-cqrsdiagnostics}

提供 CQRS 运行时内置的零外部依赖诊断原语（`ActivitySource` 与 `Meter`）。

> 所有追踪与指标设施均直接基于 .NET BCL 内置类型构建，不引入第三方可观测性 NuGet 包。
> 宿主可通过 `ActivityListener`、`MeterListener` 或任意 OpenTelemetry 导出器订阅 `CqrsDiagnostics.ActivitySourceName` 与 `CqrsDiagnostics.MeterName`。

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ActivitySource` | 获取 CQRS 请求追踪使用的共享 `ActivitySource`。 |
| Property | `HasActivityListeners` | 获取当前是否存在任何订阅了 `CqrsDiagnostics.ActivitySource` 的追踪监听器。 |
| Property | `HasMetricListeners` | 获取当前是否存在任何订阅了 CQRS 内置指标仪器的监听器。 |
| Property | `Meter` | 获取 CQRS 运行时指标使用的共享 `Meter`。 |
| Property | `RequestCount` | 获取记录已处理 CQRS 请求总次数的计数器。 |
| Property | `RequestDurationMilliseconds` | 获取记录 CQRS 请求处理耗时（毫秒）的直方图。 |
| Property | `RequestErrorCount` | 获取记录失败或取消 CQRS 请求次数的计数器。 |
| Field | `ActivitySourceName` | CQRS 分布式追踪 `ActivitySource` 的名称。 |
| Field | `ExceptionTypeTag` | 标记失败或取消时异常类型的追踪与指标标签键。 |
| Field | `MeterName` | CQRS 运行时指标 `Meter` 的名称。 |
| Field | `OutcomeCancelled` | 表示请求被取消的 `CqrsDiagnostics.OutcomeTag` 标签值。 |
| Field | `OutcomeError` | 表示请求因未处理异常失败的 `CqrsDiagnostics.OutcomeTag` 标签值。 |
| Field | `OutcomeSuccess` | 表示请求成功完成的 `CqrsDiagnostics.OutcomeTag` 标签值。 |
| Field | `OutcomeTag` | 标记请求执行结果的追踪与指标标签键。 |
| Field | `RequestCountInstrumentName` | 请求总次数计数器的指标名称。 |
| Field | `RequestDurationInstrumentName` | 请求处理耗时直方图的指标名称（单位：毫秒）。 |
| Field | `RequestErrorCountInstrumentName` | 请求失败或取消次数计数器的指标名称。 |
| Field | `RequestTypeTag` | 标记请求类型的追踪与指标标签键。 |
| Field | `ResponseTypeTag` | 标记响应类型的追踪与指标标签键。 |

## `GFramework.Cqrs.Extensions` {#ns-gframework-cqrs-extensions}

### `NotificationPublisherRegistrationExtensions` {#type-gframework-cqrs-extensions-notificationpublisherregistrationextensions}

为 CQRS runtime 提供 notification publisher 策略的组合根注册入口。

> 默认 runtime 只会消费一个 `INotificationPublisher` 实例，因此该扩展类把“选择哪种策略”显式收敛到容器配置阶段。
> 这些入口应在 runtime 创建前调用；对于走标准 `GFramework.Core` 启动路径的架构，它们会被 `CqrsRuntimeModule` 自动复用。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ThrowIfNotificationPublisherAlreadyRegistered(IServiceCollection services)` | 在组合根阶段阻止多个 notification publisher 策略同时注册，避免 runtime 创建时出现歧义。 |
| Method | `UseNotificationPublisher(IServiceCollection services, INotificationPublisher notificationPublisher)` | 将指定的 notification publisher 实例注册为当前容器唯一的发布策略。 Returns: 同一个 `services`，便于在组合根中继续链式配置。 |
| Method | `UseNotificationPublisher<TNotificationPublisher>(IServiceCollection services)` | 将指定类型的 notification publisher 注册为当前容器唯一的发布策略。 Returns: 同一个 `services`，便于在组合根中继续链式配置。 |
| Method | `UseSequentialContinueOnExceptionNotificationPublisher(IServiceCollection services)` | 将内置 `SequentialContinueOnExceptionNotificationPublisher` 注册为当前容器唯一的 notification publisher 策略。 Returns: 同一个 `services`，便于在组合根中继续链式配置。 |
| Method | `UseSequentialNotificationPublisher(IServiceCollection services)` | 将内置 `SequentialNotificationPublisher` 注册为当前容器唯一的 notification publisher 策略。 Returns: 同一个 `services`，便于在组合根中继续链式配置。 |
| Method | `UseTaskWhenAllNotificationPublisher(IServiceCollection services)` | 将内置 `TaskWhenAllNotificationPublisher` 注册为当前容器唯一的 notification publisher 策略。 Returns: 同一个 `services`，便于在组合根中继续链式配置。 |

## `GFramework.Cqrs.Internal` {#ns-gframework-cqrs-internal}

### `CqrsDispatcher` {#type-gframework-cqrs-internal-cqrsdispatcher}

承载 CQRS 分发绑定构建、调用描述符注册与管道工厂逻辑。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsDispatcher(IServiceProvider provider, ILogger logger, INotificationPublisher notificationPublisher)` | GFramework 自有 CQRS 运行时分发器。 该类型基于标准 `IServiceProvider` 解析请求/通知/流式处理器与 pipeline 行为， 处理器和行为始终通过构造函数接收依赖，不执行可变上下文注入。 |
| Property | `IsDisposed` | Inherited documentation. |
| Method | `CanCacheNotificationPublisher()` | 判断当前容器中的 `INotificationPublisher` 注册是否允许在 dispatcher 生命周期内缓存。 仅显式传入实例，或 `CqrsLifetimeRegistry` 明确确认未注册策略（内置默认发布器）或全部为 `ServiceLifetime.Singleton` 时允许缓存；缺少生命周期元数据时（例如直接经由 `CqrsRuntimeFactory.CreateRuntime(IServiceProvider, INotificationPublisher)` 构造）默认按次解析，防止错误复用 Transient 发布器。 Returns: 允许缓存返回 `true`；否则返回 `false`。 |
| Method | `CanCacheTypedHandler(CqrsLifetimeRegistry, Type, Type, Type, ServiceLifetime)` | Determines whether the resolved handler registration for a typed slot can be safely cached for `dispatcherLifetime`, honoring concrete `bindingHandlerType` registrations. |
| Method | `ContinuePublishSequentialAsync(ValueTask, object, IReadOnlyList<object>, NotificationInvoker, int, CancellationToken)` | 当某个顺序通知处理器异步挂起时，继续依次执行剩余处理器并在首个失败处停止。 |
| Method | `CreateNotificationDispatchBinding(Type)` | 为指定通知类型构造完整分发绑定，把服务类型与调用委托聚合到同一缓存项。 |
| Method | `CreateNotificationInvoker(Type)` | 生成通知处理器调用委托，避免每次发布都重复反射。 |
| Method | `CreateNotificationPublishContext<TNotification>(TNotification notification, IReadOnlyList<object> handlers, NotificationInvoker invoker)` | 为当前通知发布调用创建发布上下文，把处理器集合与执行入口收敛到同一对象。 Returns: 供通知发布器消费的执行上下文。 |
| Method | `CreateRequestDispatchBinding<T>(Type)` | 为指定请求类型构造完整分发绑定，把服务类型与强类型调用委托一次性收敛到同一缓存项。 |
| Method | `CreateRequestDispatchBindingBox<T>(Type, Type)` | 为弱键请求缓存创建强类型 binding 盒子，避免 value-type 响应走 object 结果桥接。 |
| Method | `CreateRequestInvoker<T>(Type)` | 生成请求处理器调用委托，避免每次发送都重复反射。 |
| Method | `CreateRequestInvokerDescriptor<TResponse>(Type requestType, GeneratedRequestInvokerMetadata descriptor)` | 把 provider 返回的弱类型描述符转换为 dispatcher 内部使用的强类型 request invoker 描述符。 Returns: 可直接用于创建 request dispatch binding 的强类型描述符。 |
| Method | `CreateRequestPipelineExecutor<T>(int, RequestPipelineInvoker<TMethod>)` | 为指定请求/响应类型与固定行为数量创建 pipeline executor。 行为数量用于表达缓存形状，实际分发仍会消费本次容器解析出的 handler 与 behaviors 实例。 |
| Method | `CreateRequestPipelineInvoker<T>(Type)` | 为指定请求/响应类型创建可跨多个 behaviorCount 复用的 typed pipeline invoker。 |
| Method | `CreateStream<T1, T2>(TMethod, CancellationToken)` | Inherited documentation. |
| Method | `CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken)` | 创建流式请求并返回异步响应序列。 Returns: 异步响应序列。 |
| Method | `CreateStreamDispatchBinding<T>(Type)` | 为指定流式请求类型构造完整分发绑定，把服务类型与调用委托聚合到同一缓存项。 |
| Method | `CreateStreamDispatchBindingBox<TResponse>(Type requestType, Type responseType)` | 为弱键流式请求缓存创建强类型 binding 盒子，避免响应元素走 object 结果桥接。 Returns: 可放入弱键缓存的强类型 binding 盒子。 |
| Method | `CreateStreamInvoker<T>(Type)` | 生成流式处理器调用委托，避免每次创建流都重复反射。 |
| Method | `CreateStreamInvokerDescriptor<TResponse>(Type requestType, GeneratedStreamInvokerMetadata descriptor)` | 把 provider 返回的弱类型描述符转换为 dispatcher 内部使用的 stream invoker 描述符。 Returns: 可直接用于创建 stream dispatch binding 的描述符。 |
| Method | `CreateStreamPipelineExecutor<T>(int, StreamPipelineInvoker<TMethod>)` | 为指定流式请求/响应类型与固定行为数量创建 pipeline executor。 行为数量用于表达缓存形状，实际建流仍会消费本次容器解析出的 handler 与 behaviors 实例。 |
| Method | `CreateStreamPipelineInvoker<T>(Type)` | 为指定流式请求类型创建可跨多个 behaviorCount 复用的 typed pipeline invoker。 |
| Method | `CreateStreamTypedUncached<T1, T2>(TMethod, CancellationToken)` | 在无法缓存到 dense slot 时，沿编译期强类型路径创建流式响应，全程避免反射与值类型装箱； 当绑定携带 generated/custom invoker 描述符时优先按 `binding.HandlerType` 解析处理器并沿用该调用器。 |
| Method | `CreateTypedNotificationDispatchBinding<T>()` | 基于编译期泛型参数直接构造通知 dispatch binding，避免运行时反射。 |
| Method | `CreateTypedRequestDispatchBinding<T1, T2>()` | 基于编译期泛型参数直接构造请求 dispatch binding，避免调用 `Type.MakeGenericType(Type[])` 与 `MethodInfo.MakeGenericMethod(Type[])`。 |
| Method | `CreateTypedStreamDispatchBinding<T1, T2>()` | 基于编译期泛型参数直接构造流式请求 dispatch binding，避免调用 `Type.MakeGenericType(Type[])` 与 `MethodInfo.MakeGenericMethod(Type[])`。 |
| Method | `Dispose()` | Inherited documentation. |
| Method | `GetRequestDispatchBinding<T>(Type)` | 获取指定请求/响应类型对的 dispatch binding；若缓存未命中则按当前加载状态创建。 |
| Method | `GetStreamDispatchBinding<TResponse>(Type requestType)` | 获取指定流式请求/响应类型对的 dispatch binding；若缓存未命中则按当前加载状态创建。 Returns: 当前请求/响应类型对对应的强类型 stream dispatch binding。 |
| Method | `GetTypedNotificationDispatchBinding<T>()` | 为编译期已知的通知类型获取或创建零反射 dispatch binding。 |
| Method | `GetTypedRequestDispatchBinding<T1, T2>()` | 为编译期已知的请求/响应类型获取或创建零反射 dispatch binding。 |
| Method | `GetTypedStreamDispatchBinding<T1, T2>()` | 为编译期已知的流式请求/响应类型获取或创建零反射 dispatch binding。 |
| Method | `HasRegistration(IServiceProvider currentProvider, Type serviceType)` | 判断标准 provider 中是否存在指定服务类型的注册。 优先使用 `IServiceProviderIsService` 做非物化探测， 避免为只判断“是否有行为”的热路径实例化 Transient 行为。 Returns: 存在注册时返回 `true`；否则返回 `false`。 |
| Method | `HasRequestBehaviorRegistration(Type behaviorType)` | 读取当前 dispatcher provider 里是否存在指定 request pipeline 行为注册，并在首次命中后缓存结果。 Returns: 存在注册时返回 `true`；否则返回 `false`。 |
| Method | `HasStreamBehaviorRegistration(Type behaviorType)` | 读取当前 dispatcher provider 里是否存在指定 stream pipeline 行为注册，并在首次命中后缓存结果。 Returns: 存在注册时返回 `true`；否则返回 `false`。 |
| Method | `InvokeNotificationHandlerAsync<T>(object, object, CancellationToken)` | 执行已强类型化的通知处理器调用。 |
| Method | `InvokePublishedNotificationHandlerAsync<TNotification>(object handler, TNotification notification, NotificationDispatchState state, CancellationToken cancellationToken)` | 执行通知发布器选中的单个处理器，并在调用前注入当前分发上下文。 Returns: 表示当前处理器执行完成的值任务。 |
| Method | `InvokeRequestHandlerAsync<T1, T2>(object, object, CancellationToken)` | 执行已强类型化的请求处理器调用。 |
| Method | `InvokeRequestPipelineExecutorAsync<T1, T2>(object, IReadOnlyList<object>, RequestInvoker<TMethod2>, object, CancellationToken)` | 执行指定行为数量的强类型 request pipeline executor。 该入口本身是缓存的固定 executor 形状；每次分发只绑定当前 handler 与 behaviors 实例。 |
| Method | `InvokeStreamHandler<T1, T2>(object, object, CancellationToken)` | 执行已强类型化的流式处理器调用。 |
| Method | `InvokeStreamPipelineExecutor<T1, T2>(object, IReadOnlyList<object>, StreamInvoker<TMethod2>, object, CancellationToken)` | 执行指定行为数量的强类型 stream pipeline executor。 该入口本身是缓存的固定 executor 形状；每次建流只绑定当前 handler 与 behaviors 实例。 |
| Method | `IsCollectibleType(Type)` | Determines whether a type or any of its recursive generic/element types originates from a collectible assembly. Collectible types must never be retained inside dense static-slot arrays. |
| Method | `MakeClosedEnumerableType(Type)` | 为多态回退路径构造闭合的 `IEnumerable<T>` 服务类型。 |
| Method | `PublishAsync<TNotification>(TNotification notification, CancellationToken cancellationToken)` | 发布通知到所有已注册处理器。 |
| Method | `PublishSequentialAsync<T>(TMethod, IReadOnlyList<object>, NotificationInvoker, CancellationToken)` | 按顺序执行已解析通知处理器，在全部同步完成时保持零额外状态机与发布上下文分配。 |
| Method | `PublishTypedUncachedAsync<T>(TMethod, CancellationToken)` | 在通知类型无法缓存到 dense slot 时，沿编译期强类型路径解析并发布通知，避免反射构造泛型。 |
| Method | `RegisterGeneratedNotificationInvokerDescriptor(Type notificationType, CqrsNotificationInvokerDescriptor descriptor)` | 供 registrar 在 generated registry 激活后登记 notification invoker 元数据。 |
| Method | `RegisterGeneratedRequestInvokerDescriptor(Type requestType, Type responseType, CqrsRequestInvokerDescriptor descriptor)` | 供 registrar 在 generated registry 激活后登记 request invoker 元数据。 |
| Method | `RegisterGeneratedStreamInvokerDescriptor(Type requestType, Type responseType, CqrsStreamInvokerDescriptor descriptor)` | 供 registrar 在 generated registry 激活后登记 stream invoker 元数据。 |
| Method | `ResolveGeneratedRequestHandler<T1, T2>(RequestDispatchBinding<TMethod2>)` | Resolves a request handler for a binding with a generated or custom invoker, querying `binding.HandlerType` first and falling back to `IRequestHandler<T1, T2>` when distinct. |
| Method | `ResolveGeneratedStreamHandler<T1, T2>(StreamDispatchBinding<TMethod2>)` | Resolves a stream handler for a binding with a generated or custom invoker, querying `binding.HandlerType` first and falling back to `IStreamRequestHandler<T1, T2>` when distinct. |
| Method | `ResolveNotificationPublisher()` | 解析当前 publish 调用应使用的 notification publisher。 |
| Method | `ResolveServices(Type enumerableServiceType)` | 通过预缓存的 `IEnumerable<T>` 服务类型零拷贝解析全部非空实例。 Returns: 已解析的非空实例只读列表；无注册时返回空数组。 |
| Method | `SendAsync<T1, T2>(TMethod, CancellationToken)` | Inherited documentation. |
| Method | `SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken)` | 发送请求并返回结果。 Returns: 请求响应。 |
| Method | `SendTypedUncached<T1, T2>(TMethod, CancellationToken)` | 在无法缓存到 dense slot（如 Transient / Collectible 或无生命周期快照）时，仍沿编译期强类型路径执行请求分发， 全程避免 `Type.MakeGenericType(Type[])`、`MethodInfo.MakeGenericMethod(Type[])` 与值类型装箱； 当绑定携带 generated/custom invoker 描述符时优先按 `binding.HandlerType` 解析处理器并沿用该调用器。 |
| Method | `StoreBehaviorPresence(ConcurrentDictionary<Type, bool> cache, Type behaviorType, bool hasRegistration)` | 在未释放前提下写入行为存在性缓存，防止与 `CqrsDispatcher.Dispose()` 并发时残留条目。 |
| Method | `StorePolymorphicSlot(ConcurrentDictionary<MessageTypePair, object> target, MessageTypePair key, object slot)` | 在未释放前提下向多态槽位缓存插入条目，确保与 `CqrsDispatcher.Dispose()` 并发时不会残留已释放实例引用。 |
| Method | `ThrowCanceledAsync(OperationCanceledException)` | Preserves the exact `OperationCanceledException` instance and original token (including uncanceled tokens) while transitioning the returned `ValueTask` to canceled. |
| Method | `TryGetDirectNotificationHandlers<T>(ref INotificationHandler<TMethod>[], ref CqrsDirectNotificationMode)` | Inherited documentation. |
| Method | `TryGetDirectRequestDelegate<T1, T2>(ref Func<TMethod, CancellationToken, ValueTask<TMethod2>>)` | Inherited documentation. |
| Method | `TryGetDirectStreamDelegate<T1, T2>(ref Func<TMethod, CancellationToken, IAsyncEnumerable<TMethod2>>)` | Inherited documentation. |
| Method | `TryGetGeneratedRequestInvokerDescriptor<TResponse>(Type requestType)` | 尝试从容器已注册的 generated request invoker provider 中获取指定请求/响应类型对的元数据。 Returns: 命中时返回强类型化后的描述符；否则返回 `null`。 |
| Method | `TryGetGeneratedStreamInvokerDescriptor<TResponse>(Type requestType)` | 尝试从容器已注册的 generated stream invoker provider 中获取指定流式请求/响应类型对的元数据。 Returns: 命中时返回强类型化后的描述符；否则返回 `null`。 |

### `CqrsDispatcher.CachedTerminalRequestStep<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-cachedterminalrequeststep-2}

Terminal request pipeline node bound to a cached handler instance.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CachedTerminalRequestStep(IRequestHandler<T, T2>)` | Terminal request pipeline node bound to a cached handler instance. |
| Method | `InvokeAsync(T request, CancellationToken cancellationToken)` | Invokes the cached request handler directly. Returns: The handler response. |

### `CqrsDispatcher.CachedTerminalStreamStep<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-cachedterminalstreamstep-2}

Terminal stream pipeline node bound to a cached handler instance.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CachedTerminalStreamStep(IStreamRequestHandler<T, T2>)` | Terminal stream pipeline node bound to a cached handler instance. |
| Method | `Invoke(T request, CancellationToken cancellationToken)` | Invokes the cached stream handler directly. Returns: The response sequence. |

### `CqrsDispatcher.GeneratedNotificationInvokerMetadata` {#type-gframework-cqrs-internal-cqrsdispatcher-generatednotificationinvokermetadata}

记录 registrar 写入的 generated notification invoker 元数据。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GeneratedNotificationInvokerMetadata(Type HandlerType, MethodInfo InvokerMethod, Delegate Invoker, bool IsDirectHandlerInvocation)` | 记录 registrar 写入的 generated notification invoker 元数据。 |
| Property | `HandlerType` | 通知处理器在容器中的服务类型。 |
| Property | `Invoker` | Compiled generated delegate; null only for explicit runtime reflection metadata. |
| Property | `InvokerMethod` | 执行通知处理器的开放静态方法。 |
| Property | `IsDirectHandlerInvocation` | Whether the delegate is a pure generated forwarding stub. |

### `CqrsDispatcher.GeneratedRequestInvokerMetadata` {#type-gframework-cqrs-internal-cqrsdispatcher-generatedrequestinvokermetadata}

记录 registrar 写入的 generated request invoker 元数据。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GeneratedRequestInvokerMetadata(Type HandlerType, MethodInfo InvokerMethod, Delegate Invoker)` | 记录 registrar 写入的 generated request invoker 元数据。 |
| Property | `HandlerType` | 请求处理器在容器中的服务类型。 |
| Property | `Invoker` | Compiled generated delegate; null only for explicit runtime reflection metadata. |
| Property | `InvokerMethod` | 执行请求处理器的开放静态方法。 |

### `CqrsDispatcher.GeneratedStreamInvokerAdapter<TResponse>` {#type-gframework-cqrs-internal-cqrsdispatcher-generatedstreaminvokeradapter-1}

将 generated stream provider 的弱类型开放静态入口适配为 dispatcher 内部的强类型流式委托。 适配对象与 binding 同生命周期缓存，避免在每次建流时重复创建桥接闭包。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GeneratedStreamInvokerAdapter(WeakStreamInvoker)` | 将 generated stream provider 的弱类型开放静态入口适配为 dispatcher 内部的强类型流式委托。 适配对象与 binding 同生命周期缓存，避免在每次建流时重复创建桥接闭包。 |
| Method | `Invoke(object, object, CancellationToken)` | 调用 generated provider 暴露的弱类型入口，并把返回结果物化为当前响应类型的异步流。 |

### `CqrsDispatcher.GeneratedStreamInvokerMetadata` {#type-gframework-cqrs-internal-cqrsdispatcher-generatedstreaminvokermetadata}

记录 registrar 写入的 generated stream invoker 元数据。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GeneratedStreamInvokerMetadata(Type HandlerType, MethodInfo InvokerMethod, Delegate Invoker)` | 记录 registrar 写入的 generated stream invoker 元数据。 |
| Property | `HandlerType` | 流式请求处理器在容器中的服务类型。 |
| Property | `Invoker` | Compiled generated delegate; null only for explicit runtime reflection metadata. |
| Property | `InvokerMethod` | 执行流式请求处理器的开放静态方法。 |

### `CqrsDispatcher.MessageTypePair` {#type-gframework-cqrs-internal-cqrsdispatcher-messagetypepair}

Composite dictionary key separating polymorphic slots by request and response type.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MessageTypePair(Type, Type)` | Composite dictionary key separating polymorphic slots by request and response type. |

### `CqrsDispatcher.NotificationDispatchBinding` {#type-gframework-cqrs-internal-cqrsdispatcher-notificationdispatchbinding}

保存通知分发路径所需的服务类型与强类型调用委托。 该绑定把“容器解析哪个服务类型”与“如何调用处理器”聚合到同一缓存项中。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NotificationDispatchBinding(Type, Type, NotificationInvoker)` | 保存通知分发路径所需的服务类型与强类型调用委托。 该绑定把“容器解析哪个服务类型”与“如何调用处理器”聚合到同一缓存项中。 |
| Property | `EnumerableHandlerType` | 获取用于批量解析通知处理器的 `IEnumerable<T>` 服务类型。 |
| Property | `HandlerType` | 获取通知处理器在容器中的服务类型。 |
| Property | `Invoker` | 获取执行通知处理器的强类型调用委托。 |

### `CqrsDispatcher.NotificationDispatchState` {#type-gframework-cqrs-internal-cqrsdispatcher-notificationdispatchstate}

保存通知发布器执行单个 handler 时需要复用的 dispatcher 状态。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NotificationDispatchState(NotificationInvoker Invoker)` | 保存通知发布器执行单个 handler 时需要复用的 dispatcher 状态。 |
| Property | `Invoker` | 执行单个通知处理器的强类型调用委托。 |

### `CqrsDispatcher.NotificationInvokerDescriptor` {#type-gframework-cqrs-internal-cqrsdispatcher-notificationinvokerdescriptor}

保存 provider 返回的通知处理器服务类型与强类型 notification invoker。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NotificationInvokerDescriptor(Type, NotificationInvoker, bool)` | 保存 provider 返回的通知处理器服务类型与强类型 notification invoker。 |

### `CqrsDispatcher.NotificationSlotAllocator` {#type-gframework-cqrs-internal-cqrsdispatcher-notificationslotallocator}

Allocates dense slot indices for non-collectible typed notification dispatches.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Allocate()` | Allocates the next unique zero-based notification slot index. Returns: A monotonically increasing slot index. |

### `CqrsDispatcher.NotificationSlotEntry<T>` {#type-gframework-cqrs-internal-cqrsdispatcher-notificationslotentry-1}

Caches resolved notification handlers, publisher metadata, and optional custom invoker for a slot.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NotificationSlotEntry(CqrsDirectNotificationMode, INotificationHandler<T>[], INotificationPublisher, NotificationInvoker)` | Caches resolved notification handlers, publisher metadata, and optional custom invoker for a slot. |
| Property | `Handlers` | Gets the cached non-null notification handler instances. |
| Property | `Invoker` | Gets the registered custom notification invoker delegate, or `null` to call handlers directly. |
| Property | `Mode` | Gets the built-in dispatch mode for the configured publisher, or `CqrsDirectNotificationMode.None` for custom strategies. |
| Property | `Publisher` | Gets the cached publisher instance when required for custom strategies or custom invokers, or `null` for built-in sequential dispatch. |

### `CqrsDispatcher.PrewiredRequestEntry<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-prewiredrequestentry-2}

Adapts a strongly typed pre-wired request delegate for polymorphic `object` dispatch.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PrewiredRequestEntry(Func<T, CancellationToken, ValueTask<T2>>)` | Adapts a strongly typed pre-wired request delegate for polymorphic `object` dispatch. |
| Method | `InvokeObject(object request, CancellationToken cancellationToken)` | Casts the incoming request object and invokes the pre-wired delegate. Returns: The handler response. |

### `CqrsDispatcher.PrewiredStreamEntry<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-prewiredstreamentry-2}

Adapts a strongly typed pre-wired stream delegate for polymorphic `object` dispatch.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PrewiredStreamEntry(Func<T, CancellationToken, IAsyncEnumerable<T2>>)` | Adapts a strongly typed pre-wired stream delegate for polymorphic `object` dispatch. |
| Method | `InvokeObject(object request, CancellationToken cancellationToken)` | Casts the incoming stream request object and invokes the pre-wired delegate. Returns: The response sequence. |

### `CqrsDispatcher.RequestDispatchBinding<TResponse>` {#type-gframework-cqrs-internal-cqrsdispatcher-requestdispatchbinding-1}

保存普通请求分发路径所需的 handler 服务类型、pipeline 服务类型与强类型调用委托。 该绑定同时覆盖“直接请求处理”和“按行为数量缓存 pipeline executor 形状”的两条路径。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RequestDispatchBinding(Type, Type, Type, RequestInvoker<TResponse>, RequestPipelineInvoker<TResponse>, Type, bool)` | 保存普通请求分发路径所需的 handler 服务类型、pipeline 服务类型与强类型调用委托。 该绑定同时覆盖“直接请求处理”和“按行为数量缓存 pipeline executor 形状”的两条路径。 |
| Property | `BehaviorType` | 获取 pipeline 行为在容器中的服务类型。 |
| Property | `EnumerableBehaviorType` | 获取用于批量解析 pipeline 行为的 `IEnumerable<T>` 服务类型。 |
| Property | `HandlerType` | 获取请求处理器在容器中的服务类型。 |
| Property | `HasGeneratedInvoker` | 指示该绑定是否来自显式注册的 generated request invoker 描述符。 |
| Property | `RequestInvoker` | 获取直接调用请求处理器的强类型委托。 |
| Method | `GetPipelineExecutor(int)` | 获取指定行为数量对应的 pipeline executor。 executor 形状会按请求/响应类型与行为数量缓存，但不会缓存 handler 或 behavior 实例。 |
| Method | `GetPipelineExecutorForTesting(int)` | 仅供测试读取指定行为数量是否已存在缓存 executor。 |

### `CqrsDispatcher.RequestDispatchBindingBox` {#type-gframework-cqrs-internal-cqrsdispatcher-requestdispatchbindingbox}

将不同响应类型的 request dispatch binding 包装到统一弱缓存值中， 同时保留强类型委托，避免值类型响应退化为 object 桥接。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Create<T>(RequestDispatchBinding<TMethod>)` | 创建一个新的强类型 dispatch binding 盒子。 |
| Method | `Get<T>()` | 读取指定响应类型的 request dispatch binding。 |

### `CqrsDispatcher.RequestDispatchBindingBox<TResponse>` {#type-gframework-cqrs-internal-cqrsdispatcher-requestdispatchbindingbox-1}

保存特定响应类型的 request dispatch binding。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RequestDispatchBindingBox(RequestDispatchBinding<TResponse>)` | 保存特定响应类型的 request dispatch binding。 |
| Method | `Get<T>()` | 以原始强类型返回当前 binding；若请求的响应类型不匹配则抛出异常。 |

### `CqrsDispatcher.RequestInvokerDescriptor<TResponse>` {#type-gframework-cqrs-internal-cqrsdispatcher-requestinvokerdescriptor-1}

保存 provider 返回的请求处理器服务类型与强类型 request invoker。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RequestInvokerDescriptor(Type, RequestInvoker<TResponse>)` | 保存 provider 返回的请求处理器服务类型与强类型 request invoker。 |

### `CqrsDispatcher.RequestPipelineChain2<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-requestpipelinechain2-2}

将 2 层 Transient request pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RequestPipelineChain2(object, RequestInvoker<T2>, IPipelineBehavior<T, T2>)` | 将 2 层 Transient request pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。 |
| Method | `Invoke1(T, CancellationToken)` | 执行第 2 层行为并将终端处理器作为 `next` 传入。 |
| Method | `InvokeTerminal(T, CancellationToken)` | 调用最终请求处理器。 |

### `CqrsDispatcher.RequestPipelineChain3<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-requestpipelinechain3-2}

将 3 层 Transient request pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RequestPipelineChain3(object, RequestInvoker<T2>, IPipelineBehavior<T, T2>, IPipelineBehavior<T, T2>)` | 将 3 层 Transient request pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。 |
| Method | `Invoke1(T, CancellationToken)` | 执行第 2 层行为并推进到第 3 层。 |
| Method | `Invoke2(T, CancellationToken)` | 执行第 3 层行为并推进到终端处理器。 |
| Method | `InvokeTerminal(T, CancellationToken)` | 调用最终请求处理器。 |

### `CqrsDispatcher.RequestPipelineChain4<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-requestpipelinechain4-2}

将 4 层 Transient request pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RequestPipelineChain4(object, RequestInvoker<T2>, IPipelineBehavior<T, T2>, IPipelineBehavior<T, T2>, IPipelineBehavior<T, T2>)` | 将 4 层 Transient request pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。 |
| Method | `Invoke1(T, CancellationToken)` | 执行第 2 层行为并推进到第 3 层。 |
| Method | `Invoke2(T, CancellationToken)` | 执行第 3 层行为并推进到第 4 层。 |
| Method | `Invoke3(T, CancellationToken)` | 执行第 4 层行为并推进到终端处理器。 |
| Method | `InvokeTerminal(T, CancellationToken)` | 调用最终请求处理器。 |

### `CqrsDispatcher.RequestPipelineExecutor<TResponse>` {#type-gframework-cqrs-internal-cqrsdispatcher-requestpipelineexecutor-1}

保存固定行为数量下的 typed pipeline executor 形状。 该对象自身可跨分发复用，但每次调用都只绑定当前 handler 与 behavior 实例。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RequestPipelineExecutor(int, RequestPipelineInvoker<TResponse>)` | 保存固定行为数量下的 typed pipeline executor 形状。 该对象自身可跨分发复用，但每次调用都只绑定当前 handler 与 behavior 实例。 |
| Property | `BehaviorCount` | 获取此 executor 预期处理的行为数量。 |
| Method | `Invoke(object, IReadOnlyList<object>, RequestInvoker<TResponse>, object, CancellationToken)` | 使用当前 handler / behaviors / request 执行缓存的 pipeline 形状。 |

### `CqrsDispatcher.RequestPipelineExecutorFactoryState<TResponse>` {#type-gframework-cqrs-internal-cqrsdispatcher-requestpipelineexecutorfactorystate-1}

为 pipeline executor 缓存携带当前请求类型，避免按行为数量建缓存时创建闭包。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RequestPipelineExecutorFactoryState(RequestPipelineInvoker<TResponse>)` | 为 pipeline executor 缓存携带当前请求类型，避免按行为数量建缓存时创建闭包。 |

### `CqrsDispatcher.RequestPipelineStep<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-requestpipelinestep-2}

承载单个 request pipeline 行为与下游委托的不可变链表节点，避免数组与索引 0 continuation 分配。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RequestPipelineStep(IPipelineBehavior<T, T2>, MessageHandlerDelegate<T, T2>)` | 承载单个 request pipeline 行为与下游委托的不可变链表节点，避免数组与索引 0 continuation 分配。 |
| Method | `InvokeAsync(T, CancellationToken)` | 执行当前行为并向下游推进。 |

### `CqrsDispatcher.RequestSlotAllocator` {#type-gframework-cqrs-internal-cqrsdispatcher-requestslotallocator}

Allocates dense slot indices for non-collectible typed request dispatches.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Allocate()` | Allocates the next unique zero-based request slot index. Returns: A monotonically increasing slot index. |

### `CqrsDispatcher.ResolvedRequestSlot<T>` {#type-gframework-cqrs-internal-cqrsdispatcher-resolvedrequestslot-1}

Caches binding metadata, behavior presence, and optional pre-wired delegate for polymorphic requests.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ResolvedRequestSlot(RequestDispatchBinding<T>, bool, Func<object, CancellationToken, ValueTask<T>>)` | Caches binding metadata, behavior presence, and optional pre-wired delegate for polymorphic requests. |
| Property | `Binding` | Gets the request dispatch binding associated with the message type pair. |
| Property | `CachedInvoker` | Gets the pre-wired execution delegate when handler and behaviors are cacheable. |
| Property | `HasBehaviorRegistration` | Gets whether any pipeline behavior descriptor exists for this request/response pair. |

### `CqrsDispatcher.ResolvedStreamSlot<T>` {#type-gframework-cqrs-internal-cqrsdispatcher-resolvedstreamslot-1}

Caches binding metadata, behavior presence, and optional pre-wired delegate for polymorphic streams.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ResolvedStreamSlot(StreamDispatchBinding<T>, bool, Func<object, CancellationToken, IAsyncEnumerable<T>>)` | Caches binding metadata, behavior presence, and optional pre-wired delegate for polymorphic streams. |
| Property | `Binding` | Gets the stream dispatch binding associated with the message type pair. |
| Property | `CachedInvoker` | Gets the pre-wired execution delegate when handler and behaviors are cacheable. |
| Property | `HasBehaviorRegistration` | Gets whether any stream pipeline behavior descriptor exists for this request/response pair. |

### `CqrsDispatcher.StreamDispatchBinding<T>` {#type-gframework-cqrs-internal-cqrsdispatcher-streamdispatchbinding-1}

保存流式请求分发路径所需的服务类型与调用委托。 该绑定让建流热路径只需一次缓存命中即可获得解析与调用所需元数据。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StreamDispatchBinding(Type, Type, Type, StreamInvoker<T>, StreamPipelineInvoker<T>, Type, bool)` | 保存流式请求分发路径所需的服务类型与调用委托。 该绑定让建流热路径只需一次缓存命中即可获得解析与调用所需元数据。 |
| Property | `BehaviorType` | 获取 stream pipeline 行为在容器中的服务类型。 |
| Property | `EnumerableBehaviorType` | 获取用于批量解析 stream pipeline 行为的 `IEnumerable<T>` 服务类型。 |
| Property | `HandlerType` | 获取流式请求处理器在容器中的服务类型。 |
| Property | `HasGeneratedInvoker` | 指示该绑定是否来自显式注册的 generated stream invoker 描述符。 |
| Property | `StreamInvoker` | 获取执行流式请求处理器的调用委托。 |
| Method | `GetPipelineExecutor(int)` | 获取指定行为数量对应的 stream pipeline executor。 executor 形状会按行为数量缓存，但不会缓存 handler 或 behavior 实例。 |
| Method | `GetPipelineExecutorForTesting(int)` | 仅供测试读取指定行为数量是否已存在缓存 executor。 |

### `CqrsDispatcher.StreamDispatchBindingBox` {#type-gframework-cqrs-internal-cqrsdispatcher-streamdispatchbindingbox}

将不同响应类型的 stream dispatch binding 包装到统一弱缓存值中， 同时保留强类型流式委托，避免响应元素退化为 object 桥接。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Create<T>(StreamDispatchBinding<TMethod>)` | 创建一个新的强类型 stream dispatch binding 盒子。 |
| Method | `Get<T>()` | 读取指定响应类型的 stream dispatch binding。 |

### `CqrsDispatcher.StreamDispatchBindingBox<TResponse>` {#type-gframework-cqrs-internal-cqrsdispatcher-streamdispatchbindingbox-1}

保存特定响应类型的 stream dispatch binding。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StreamDispatchBindingBox(StreamDispatchBinding<TResponse>)` | 保存特定响应类型的 stream dispatch binding。 |
| Method | `Get<T>()` | 以原始强类型返回当前 binding；若请求的响应类型不匹配则抛出异常。 |

### `CqrsDispatcher.StreamInvokerDescriptor<T>` {#type-gframework-cqrs-internal-cqrsdispatcher-streaminvokerdescriptor-1}

保存 provider 返回的流式请求处理器服务类型与 stream invoker。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StreamInvokerDescriptor(Type HandlerType, StreamInvoker<T> Invoker)` | 保存 provider 返回的流式请求处理器服务类型与 stream invoker。 |
| Property | `HandlerType` | 流式请求处理器在容器中的服务类型。 |
| Property | `Invoker` | 执行流式请求处理器的调用委托。 |

### `CqrsDispatcher.StreamPipelineChain2<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-streampipelinechain2-2}

将 2 层 Transient stream pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StreamPipelineChain2(object, StreamInvoker<T2>, IStreamPipelineBehavior<T, T2>)` | 将 2 层 Transient stream pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。 |
| Method | `Invoke1(T, CancellationToken)` | 执行第 2 层流式行为并将终端处理器作为 `next` 传入。 |
| Method | `InvokeTerminal(T, CancellationToken)` | 调用最终流式请求处理器。 |

### `CqrsDispatcher.StreamPipelineChain3<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-streampipelinechain3-2}

将 3 层 Transient stream pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StreamPipelineChain3(object, StreamInvoker<T2>, IStreamPipelineBehavior<T, T2>, IStreamPipelineBehavior<T, T2>)` | 将 3 层 Transient stream pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。 |
| Method | `Invoke1(T, CancellationToken)` | 执行第 2 层流式行为并推进到第 3 层。 |
| Method | `Invoke2(T, CancellationToken)` | 执行第 3 层流式行为并推进到终端处理器。 |
| Method | `InvokeTerminal(T, CancellationToken)` | 调用最终流式请求处理器。 |

### `CqrsDispatcher.StreamPipelineChain4<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-streampipelinechain4-2}

将 4 层 Transient stream pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StreamPipelineChain4(object, StreamInvoker<T2>, IStreamPipelineBehavior<T, T2>, IStreamPipelineBehavior<T, T2>, IStreamPipelineBehavior<T, T2>)` | 将 4 层 Transient stream pipeline 的下游行为与终结调用收敛到单个不可变对象中，避免逐层分配节点与重试重复分配委托。 |
| Method | `Invoke1(T, CancellationToken)` | 执行第 2 层流式行为并推进到第 3 层。 |
| Method | `Invoke2(T, CancellationToken)` | 执行第 3 层流式行为并推进到第 4 层。 |
| Method | `Invoke3(T, CancellationToken)` | 执行第 4 层流式行为并推进到终端处理器。 |
| Method | `InvokeTerminal(T, CancellationToken)` | 调用最终流式请求处理器。 |

### `CqrsDispatcher.StreamPipelineExecutor<T>` {#type-gframework-cqrs-internal-cqrsdispatcher-streampipelineexecutor-1}

保存固定行为数量下的 typed stream pipeline executor 形状。 该对象自身可跨建流复用，但每次调用都只绑定当前 handler 与 behavior 实例。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StreamPipelineExecutor(int, StreamPipelineInvoker<T>)` | 保存固定行为数量下的 typed stream pipeline executor 形状。 该对象自身可跨建流复用，但每次调用都只绑定当前 handler 与 behavior 实例。 |
| Property | `BehaviorCount` | 获取此 executor 预期处理的行为数量。 |
| Method | `Invoke(object, IReadOnlyList<object>, StreamInvoker<T>, object, CancellationToken)` | 使用当前 handler / behaviors / request 执行缓存的 pipeline 形状。 |

### `CqrsDispatcher.StreamPipelineExecutorFactoryState<T>` {#type-gframework-cqrs-internal-cqrsdispatcher-streampipelineexecutorfactorystate-1}

为 stream pipeline executor 缓存携带 typed pipeline invoker，避免按行为数量建缓存时创建闭包。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StreamPipelineExecutorFactoryState(StreamPipelineInvoker<T>)` | 为 stream pipeline executor 缓存携带 typed pipeline invoker，避免按行为数量建缓存时创建闭包。 |

### `CqrsDispatcher.StreamPipelineStep<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-streampipelinestep-2}

承载单个 stream pipeline 行为与下游委托的不可变链表节点，避免数组与索引 0 continuation 分配。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StreamPipelineStep(IStreamPipelineBehavior<T, T2>, StreamMessageHandlerDelegate<T, T2>)` | 承载单个 stream pipeline 行为与下游委托的不可变链表节点，避免数组与索引 0 continuation 分配。 |
| Method | `Invoke(T, CancellationToken)` | 执行当前流式行为并向下游推进。 |

### `CqrsDispatcher.StreamSlotAllocator` {#type-gframework-cqrs-internal-cqrsdispatcher-streamslotallocator}

Allocates dense slot indices for non-collectible typed stream dispatches.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Allocate()` | Allocates the next unique zero-based stream slot index. Returns: A monotonically increasing slot index. |

### `CqrsDispatcher.TerminalRequestStep<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-terminalrequeststep-2}

承载 request pipeline 末端调用的不可变节点，继续复用当前 binding 缓存的 `RequestInvoker<T>`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TerminalRequestStep(object, RequestInvoker<T2>)` | 承载 request pipeline 末端调用的不可变节点，继续复用当前 binding 缓存的 `RequestInvoker<T>`。 |
| Method | `InvokeAsync(T, CancellationToken)` | 调用最终请求处理器。 |

### `CqrsDispatcher.TerminalStreamStep<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-terminalstreamstep-2}

承载 stream pipeline 末端调用的不可变节点，继续复用当前 binding 缓存的 `StreamInvoker<T>`。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TerminalStreamStep(object, StreamInvoker<T2>)` | 承载 stream pipeline 末端调用的不可变节点，继续复用当前 binding 缓存的 `StreamInvoker<T>`。 |
| Method | `Invoke(T, CancellationToken)` | 调用最终流式请求处理器。 |

### `CqrsDispatcher.TypedNotificationSlot<T>` {#type-gframework-cqrs-internal-cqrsdispatcher-typednotificationslot-1}

Holds the static dense slot identifier for a notification type.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `SlotId` | The assigned slot index, or `-1` when the notification type is collectible. |

### `CqrsDispatcher.TypedRequestSlot<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-typedrequestslot-2}

Holds the static dense slot identifier for a request/response type pair.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `SlotId` | The assigned slot index, or `-1` when either type is collectible. |

### `CqrsDispatcher.TypedStreamSlot<T1, T2>` {#type-gframework-cqrs-internal-cqrsdispatcher-typedstreamslot-2}

Holds the static dense slot identifier for a stream request/response type pair.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `SlotId` | The assigned slot index, or `-1` when either type is collectible. |

### `CqrsHandlerRegistrar` {#type-gframework-cqrs-internal-cqrshandlerregistrar}

在架构初始化期间扫描并注册 CQRS 处理器。 运行时会优先尝试使用源码生成的程序集级注册器，以减少冷启动阶段的反射开销； 当目标程序集没有生成注册器，或注册器不可用时，再回退到运行时反射扫描。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AnalyzeAssemblyRegistrationMetadata(Assembly, ILogger)` | 分析并缓存指定程序集上的 generated-registry 与 fallback 元数据。 |
| Method | `AnalyzeRegistryActivation(Type)` | 分析并缓存 registry 类型的可激活性，避免每次注册都重复检查接口实现与构造函数。 |
| Method | `AppendDirectFallbackTypes(IReadOnlyList<CqrsReflectionFallbackAttribute> fallbackAttributes, List<Type> resolvedTypes, string assemblyName, ILogger logger)` | 追加 attribute 里直接携带的 fallback 类型，并过滤掉跨程序集误声明的条目。 |
| Method | `AppendNamedFallbackTypes(Assembly assembly, IReadOnlyList<CqrsReflectionFallbackAttribute> fallbackAttributes, ICollection<Type> resolvedTypes, string assemblyName, ILogger logger)` | 追加 attribute 里以类型名声明的 fallback 条目，并保留逐项失败的诊断能力。 |
| Method | `BuildGeneratedRegistrationResult(ReflectionFallbackMetadata reflectionFallbackMetadata, string assemblyName, ILogger logger)` | 将 generated registry 的 fallback 元数据转换为统一的注册结果，并记录下一阶段是定向补扫还是整程序集扫描。 Returns: 描述 generated registry 是否已完全处理当前程序集的结果对象。 |
| Method | `CreateRegisteredHandlerMappings(IServiceCollection services)` | 根据当前服务集合创建已注册 handler 映射的快速索引，避免 reflection fallback 路径重复线性扫描服务描述符。 Returns: 已存在的 handler 映射集合。 |
| Method | `CreateRegistryFactory(ConstructorInfo constructor)` | Activates metadata only for explicitly selected assembly/type registration paths. Returns: A cached factory; generated consumers pass an instance and never enter this path. |
| Method | `GetAssemblySortKey(Assembly)` | 生成程序集排序键，保证跨运行环境的处理器注册顺序稳定。 |
| Method | `GetCandidateHandlerTypes(Assembly, ILogger, ReflectionFallbackMetadata)` | 根据生成器提供的 fallback 清单或整程序集扫描结果，获取本轮要注册的候选处理器类型。 |
| Method | `GetLoadableTypes(Assembly, ILogger)` | 安全获取程序集中的可加载类型，并在部分类型加载失败时保留其余处理器注册能力。 |
| Method | `GetReflectionFallbackMetadata(Assembly, ILogger)` | 获取生成注册器要求运行时继续补充反射扫描的 handler 元数据。 |
| Method | `GetSupportedHandlerInterfaces(Type implementationType)` | 获取指定实现类型上所有受支持的 CQRS handler 接口，并缓存筛选与排序结果。 Returns: 当前实现类型声明的受支持 handler 接口列表。 |
| Method | `GetTypeSortKey(Type)` | 生成类型排序键，保证同一程序集内的处理器与接口映射顺序稳定。 |
| Method | `IsConcreteHandlerType(Type)` | 判断指定类型是否可作为可实例化处理器。 |
| Method | `IsSupportedHandlerInterface(Type)` | 判断接口是否为当前运行时支持的 CQRS 处理器接口。 |
| Method | `LoadAndSortTypes(Assembly, ILogger)` | 首次命中未生成 registry 的程序集时加载并排序全部可扫描类型，后续复用缓存结果。 |
| Method | `ReadGeneratedRequestDescriptors(IEnumeratesCqrsRequestInvokerDescriptors descriptorSource, string assemblyName, ILogger logger)` | 读取生成描述符，并将枚举失败或空结果保留为明确的反射回退诊断。 Returns: 可见描述符；不能安全枚举时返回 null。 |
| Method | `ReadGeneratedStreamDescriptors(IEnumeratesCqrsStreamInvokerDescriptors descriptorSource, string assemblyName, ILogger logger)` | 读取生成描述符，并将枚举失败或空结果保留为明确的反射回退诊断。 Returns: 可见描述符；不能安全枚举时返回 null。 |
| Method | `RecoverLoadableTypes(Assembly, ReflectionTypeLoadException, ILogger)` | 记录部分类型加载失败，并返回仍然可用的类型集合。 |
| Method | `RegisterAssemblyHandlers(IServiceCollection, Assembly, ILogger, ReflectionFallbackMetadata)` | 注册单个程序集里的所有 CQRS 处理器映射。 |
| Method | `RegisterGeneratedNotificationInvokerProvider(IServiceCollection, ICqrsHandlerRegistry, string, ILogger, List<CqrsNotificationInvokerDescriptorEntry>)` | 当 generated registry 同时提供 notification invoker 元数据时，把该 provider 注册到当前容器中。 |
| Method | `RegisterGeneratedRegistries(IServiceCollection services, IReadOnlyList<ICqrsHandlerRegistry> registries, string assemblyName, ILogger logger)` | 调用所有已激活的 generated registry 完成 CQRS handler 注册，并保留稳定的调试日志顺序。 |
| Method | `RegisterGeneratedRegistry(IServiceCollection services, ICqrsHandlerRegistry registry, ILogger logger)` | Registers an explicitly created registry without assembly discovery or reflective activation. |
| Method | `RegisterGeneratedRegistry(IServiceCollection services, Type registryType, ILogger logger)` | 直接激活并注册单个 generated registry，避免调用方为了只接入一个 benchmark registry 而额外扫描同一程序集里的其他 registry / handler。 |
| Method | `RegisterGeneratedRequestInvokerDescriptors(ICqrsRequestInvokerProvider provider, string assemblyName, ILogger logger, List<CqrsRequestInvokerDescriptorEntry> pending)` | 读取 generated request invoker provider 中当前可见的描述符，并写入 dispatcher 的进程级弱缓存。 |
| Method | `RegisterGeneratedRequestInvokerProvider(IServiceCollection services, ICqrsHandlerRegistry registry, string assemblyName, ILogger logger, List<CqrsRequestInvokerDescriptorEntry> pending)` | 当 generated registry 同时提供 request invoker 元数据时，把该 provider 注册到当前容器中。 |
| Method | `RegisterGeneratedStreamInvokerDescriptors(ICqrsStreamInvokerProvider provider, string assemblyName, ILogger logger, List<CqrsStreamInvokerDescriptorEntry> pending)` | 读取 generated stream invoker provider 中当前可见的描述符，并写入 dispatcher 的进程级弱缓存。 |
| Method | `RegisterGeneratedStreamInvokerProvider(IServiceCollection services, ICqrsHandlerRegistry registry, string assemblyName, ILogger logger, List<CqrsStreamInvokerDescriptorEntry> pending)` | 当 generated registry 同时提供 stream invoker 元数据时，把该 provider 注册到当前容器中。 |
| Method | `RegisterHandlers(IServiceCollection services, IEnumerable<Assembly> assemblies, ILogger logger)` | 扫描指定程序集并注册所有 CQRS 请求/通知/流式处理器。 |
| Method | `TryAppendNamedFallbackType(Assembly assembly, ICollection<Type> resolvedTypes, string assemblyName, string typeName, ILogger logger)` | 解析并追加单个按名称声明的 fallback 类型，同时保留“找不到”与“加载异常”两类不同日志语义。 |
| Method | `TryCreateGeneratedRegistries(IReadOnlyList<Type> registryTypes, string assemblyName, ILogger logger, ref IReadOnlyList<ICqrsHandlerRegistry> registries)` | 激活当前程序集声明的所有 generated registry；若任一 registry 不满足运行时契约，则整批回退到反射扫描。 Returns: 当全部 registry 都可安全激活时返回 `true`；否则返回 `false`。 |
| Method | `TryCreateGeneratedRegistry(Type registryType, string assemblyName, ILogger logger, ref ICqrsHandlerRegistry registry)` | 激活单个 generated registry，并在契约不满足时输出与原先完全一致的回退诊断。 Returns: 当 registry 可安全使用时返回 `true`；否则返回 `false`。 |
| Method | `TryRegisterGeneratedHandlers(IServiceCollection services, Assembly assembly, ILogger logger)` | 优先使用程序集级源码生成注册器完成 CQRS 映射注册。 Returns: 生成注册器的使用结果。 |
| Method | `TryValidateEnumeratedRequestInvokerDescriptor(ICqrsRequestInvokerProvider provider, CqrsRequestInvokerDescriptorEntry descriptorEntry, string assemblyName, ILogger logger)` | 校验 request descriptor 枚举项是否与 provider 的显式查询结果保持一致。 Returns: 当该枚举项可安全写入 dispatcher 缓存时返回 `true`；否则返回 `false`。 |
| Method | `TryValidateEnumeratedStreamInvokerDescriptor(ICqrsStreamInvokerProvider provider, CqrsStreamInvokerDescriptorEntry descriptorEntry, string assemblyName, ILogger logger)` | 校验 stream descriptor 枚举项是否与 provider 的显式查询结果保持一致。 Returns: 当该枚举项可安全写入 dispatcher 缓存时返回 `true`；否则返回 `false`。 |

### `CqrsHandlerRegistrar.AssemblyRegistrationMetadata` {#type-gframework-cqrs-internal-cqrshandlerregistrar-assemblyregistrationmetadata}

描述单个程序集在注册阶段提取到的 generated registry 与 reflection fallback 元数据。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AssemblyRegistrationMetadata(IReadOnlyList<Type>, ReflectionFallbackMetadata)` | 描述单个程序集在注册阶段提取到的 generated registry 与 reflection fallback 元数据。 |
| Property | `ReflectionFallbackMetadata` | 获取该程序集是否还要求运行时补充 reflection fallback。 |
| Property | `RegistryTypes` | 获取程序集上声明的 generated registry 类型集合。 |

### `CqrsHandlerRegistrar.InvokerDescriptorKey` {#type-gframework-cqrs-internal-cqrshandlerregistrar-invokerdescriptorkey}

描述 generated invoker descriptor 在 registrar 预热阶段使用的 request/response 类型对键。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InvokerDescriptorKey(Type RequestType, Type ResponseType)` | 描述 generated invoker descriptor 在 registrar 预热阶段使用的 request/response 类型对键。 |
| Property | `RequestType` | 请求运行时类型。 |
| Property | `ResponseType` | 响应运行时类型。 |

### `CqrsHandlerRegistrar.ReflectionFallbackMetadata` {#type-gframework-cqrs-internal-cqrshandlerregistrar-reflectionfallbackmetadata}

描述某个程序集在生成注册器之后仍需运行时补扫的 handler 元数据。

> 该对象把“是否存在精确 fallback 类型列表”与“是否只能回退到整程序集扫描”收敛为同一份内部状态， 供注册流水线后续阶段统一判断。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ReflectionFallbackMetadata(IReadOnlyList<Type>)` | 描述某个程序集在生成注册器之后仍需运行时补扫的 handler 元数据。 |
| Property | `HasExplicitTypes` | 获取当前是否持有精确的 fallback 类型清单。 |
| Property | `Types` | 获取需要通过运行时反射补充注册的 handler 类型集合。 |

### `CqrsHandlerRegistrar.RegisteredRegistry` {#type-gframework-cqrs-internal-cqrshandlerregistrar-registeredregistry}

Records successful generated registration within one composition root.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RegisteredRegistry(Type RegistryType)` | Records successful generated registration within one composition root. |
| Property | `RegistryType` | The generated registry identity shared by every entrypoint. |

### `CqrsHandlerRegistrar.RegistryActivationMetadata` {#type-gframework-cqrs-internal-cqrshandlerregistrar-registryactivationmetadata}

缓存 generated registry 激活所需的类型判定结果与工厂委托。

> 该缓存把“是否实现契约”“是否为抽象类型”“是否已构建激活委托”封装为不可变快照， 避免对同一 registry 类型重复执行反射分析。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RegistryActivationMetadata(bool, bool, Func<ICqrsHandlerRegistry>)` | 缓存 generated registry 激活所需的类型判定结果与工厂委托。 |
| Property | `Factory` | 获取可用于实例化 registry 的工厂委托。 |
| Property | `ImplementsRegistryContract` | 获取目标类型是否实现了 `ICqrsHandlerRegistry`。 |
| Property | `IsAbstract` | 获取目标类型是否为抽象类型。 |

### `CqrsLifetimeRegistry` {#type-gframework-cqrs-internal-cqrslifetimeregistry}

Captures an immutable snapshot of DI service lifetimes from the composition root's `IServiceCollection` when the owning `IServiceProvider` resolves this service.

> Registered via a singleton factory so each `IServiceProvider` built from the same `IServiceCollection` gets its own independent snapshot covering handlers and behaviors registered before or after `AddCqrsRuntime()` / `AddScopedCqrsRuntime()`. The `IServiceCollection` reference is never retained by this instance.
> When no `CqrsLifetimeRegistry` is registered (e.g., direct `CqrsRuntimeFactory.CreateRuntime(provider)`), callers must fail closed and avoid caching handler or behavior instances.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CqrsLifetimeRegistry(IServiceCollection services, ServiceLifetime dispatcherLifetime)` | Initializes an immutable lifetime snapshot for the owning service provider. |
| Property | `DispatcherLifetime` | Gets the DI lifetime configured for the owning CQRS dispatcher. |
| Property | `Snapshot.Incomplete` | 表示因服务集合持续并发修改而回退的不完整快照（fail-closed）。 |
| Property | `Snapshot.IsComplete` | 获取该快照是否完整捕获了全部服务描述符。 |
| Method | `CanCacheEnumerableService(Type closedServiceType, Type openGenericServiceType, ServiceLifetime dispatcherLifetime)` | Determines whether an `IEnumerable<T>` resolution (all matching registrations, including open generics) can be safely cached as an instance array for the dispatcher's lifetime. Returns: `true` when every matching descriptor is cacheable (or zero registrations exist). |
| Method | `CanCacheSingleService(Type closedServiceType, Type openGenericServiceType, ServiceLifetime dispatcherLifetime)` | Determines whether a single-service lookup (`IServiceProvider.GetService(Type)`) can be safely cached for the lifetime of the dispatcher. Returns: `true` only when the resolved instance cannot outlive its DI lifetime. |
| Method | `HasAnyRegistration(Type closedServiceType, Type openGenericServiceType)` | Checks whether any non-keyed descriptor exists for the closed service type or its open-generic definition. Returns: `true` if at least one matching descriptor was registered. |
| Method | `Snapshot.Build(IServiceCollection)` | 从服务集合构建不可变生命周期快照；若并发修改重试耗尽则返回 `Snapshot.Incomplete`。 |
| Method | `Snapshot.Contains(Type)` | 判断快照中是否包含指定服务类型的注册摘要。 |
| Method | `Snapshot.HasExplicitEnumerableRegistration(Type)` | 判断是否显式注册了 `IEnumerable<elementType>` 服务，避免运行时调用 `MakeGenericType`。 |
| Method | `Snapshot.TryGet(Type, ref ServiceLifetimeSummary)` | 尝试获取指定服务类型的注册生命周期摘要。 |

### `DefaultCqrsHandlerRegistrar` {#type-gframework-cqrs-internal-defaultcqrshandlerregistrar}

默认的 CQRS 处理器注册器实现。 该适配器把标准 `IServiceCollection` 上的 handler 接入入口转发到现有注册流水线， 使组合根只依赖 `ICqrsHandlerRegistrar` 抽象。

> 初始化默认的 CQRS 处理器注册器。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DefaultCqrsHandlerRegistrar(IServiceCollection services, ILogger logger)` | 默认的 CQRS 处理器注册器实现。 该适配器把标准 `IServiceCollection` 上的 handler 接入入口转发到现有注册流水线， 使组合根只依赖 `ICqrsHandlerRegistrar` 抽象。 |
| Method | `RegisterHandlers(IEnumerable<Assembly> assemblies)` | 按当前 runtime 约定扫描并注册处理器程序集。 |

### `DefaultCqrsRegistrationService` {#type-gframework-cqrs-internal-defaultcqrsregistrationservice}

默认的 CQRS 程序集注册协调器。

> 该实现把“按稳定程序集键去重”和“委托给 handler registrar 执行实际映射注册”收敛到 CQRS runtime 内部， 避免外层容器继续了解 handler 注册流水线的内部结构。
> 该类型不是线程安全的。调用方应在外部同步边界内访问 `DefaultCqrsRegistrationService.RegisterHandlers(IEnumerable<Assembly>)`， 例如由容器写锁串行化程序集注册流程。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DefaultCqrsRegistrationService(ICqrsHandlerRegistrar registrar, ILogger logger)` | 默认的 CQRS 程序集注册协调器。 |
| Method | `GetAssemblyRegistrationKey(Assembly assembly)` | 生成稳定程序集键，避免相同程序集被不同 `Assembly` 实例重复接入。 Returns: 稳定的程序集标识。 |
| Method | `RegisterHandlers(IEnumerable<Assembly> assemblies)` | 注册指定程序集中的 CQRS handlers。 |

### `WeakKeyCache<TKey, TValue>` {#type-gframework-cqrs-internal-weakkeycache-2}

提供基于弱键语义的线程安全缓存。 该缓存用于跨容器复用与 `Assembly` 或 `Type` 绑定的派生元数据， 同时避免静态强引用阻止 collectible 程序集或热重载类型被卸载。

> 该缓存只保证“命中时复用”，不保证“永久保留”。 当键对象被 GC 回收后，条目会自然失效，后续访问会重新计算对应值。 这是 CQRS 运行时在卸载安全与热路径性能之间的显式权衡。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Clear()` | 清空当前缓存实例。 |
| Method | `GetOrAdd(TKey key, Func<TKey, TValue> valueFactory)` | 获取指定键对应的缓存值；若当前未命中，则在锁保护下创建并写入。 Returns: 已存在或新创建的缓存值。 |
| Method | `GetOrAdd<TState>(TKey key, TState state, Func<TKey, TState, TValue> valueFactory)` | 获取指定键对应的缓存值；若当前未命中，则在锁保护下使用附加状态创建并写入。 Returns: 已存在或新创建的缓存值。 |
| Method | `GetValueOrDefaultForTesting(TKey key)` | 返回指定键当前命中的缓存对象；若未命中则返回 `null`。 Returns: 当前缓存对象，或 `null`。 |
| Method | `TryGetValue(TKey key, ref TValue value)` | 尝试读取当前缓存中的值，而不触发新的创建逻辑。 Returns: 若命中当前缓存则为 `true`；否则为 `false`。 |
| Field | `CacheEntry.Value` | 获取或设置缓存的目标值。 |

### `WeakTypePairCache<TValue>` {#type-gframework-cqrs-internal-weaktypepaircache-1}

提供以两段 `Type` 为键的弱引用缓存。 适用于请求/响应或流请求/响应这类组合类型元数据的复用场景。

> 第一层和第二层键都使用弱键缓存，因此只要任一类型不再被外部引用， 对应条目都允许被 GC 清理，并在后续首次访问时重新建立。 线程安全：该类型支持并发访问，读写与清理由底层弱键缓存实现保证一致性。 失败模式：键被 GC 回收或调用 `WeakTypePairCache<T>.Clear()` 后，后续读取可能未命中并触发重建。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Clear()` | 清空当前缓存实例。 |
| Method | `GetOrAdd(Type primaryType, Type secondaryType, Func<Type, Type, TValue> valueFactory)` | 获取指定类型对对应的缓存值；若未命中则创建并写入。 Returns: 已存在或新创建的缓存值。 |
| Method | `GetValueOrDefaultForTesting(Type primaryType, Type secondaryType)` | 返回指定类型对当前命中的缓存对象；若未命中则返回 `null`。 Returns: 当前缓存对象，或 `null`。 |
| Method | `TryGetValue(Type primaryType, Type secondaryType, ref TValue value)` | 尝试读取指定类型对的缓存值，而不触发新的创建逻辑。 Returns: 若命中当前缓存则为 `true`；否则为 `false`。 |

## `GFramework.Cqrs.Notification` {#ns-gframework-cqrs-notification}

### `DelegatingNotificationPublishContext<TNotification, TState>` {#type-gframework-cqrs-notification-delegatingnotificationpublishcontext-2}

通过内部回调桥接 dispatcher 执行逻辑的通知发布上下文。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DelegatingNotificationPublishContext(TNotification notification, IReadOnlyList<object> handlers, TState state, NotificationHandlerExecutor<TNotification, TState> handlerExecutor)` | 初始化一个委托驱动的通知发布上下文。 |
| Method | `InvokeHandlerAsync(object handler, CancellationToken cancellationToken)` | 通过默认 dispatcher 提供的内部回调执行单个处理器。 Returns: 表示当前处理器执行完成的值任务。 |

### `INotificationPublisher` {#type-gframework-cqrs-notification-inotificationpublisher}

定义默认 CQRS runtime 的通知发布策略。

> dispatcher 会先解析当前通知对应的处理器集合，再把本次发布上下文交给该抽象决定执行顺序。
> 实现应把 `NotificationPublishContext<T>.Handlers` 视为当前发布调用的瞬时数据， 不要跨发布缓存处理器实例或假设它们已经脱离当前上下文。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `PublishAsync<TNotification>(NotificationPublishContext<TNotification> context, CancellationToken cancellationToken)` | 执行一次通知发布。 Returns: 表示通知发布完成的值任务。 |

### `NotificationBase<TInput>` {#type-gframework-cqrs-notification-notificationbase-1}

为携带输入模型的 CQRS 通知提供统一基类。

> 可选的数据包装基类；直接实现消息接口同样有效，不要求 Architecture。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NotificationBase(TInput input)` | 为携带输入模型的 CQRS 通知提供统一基类。 |
| Property | `Input` | 获取通知广播时携带的输入对象。 |

### `NotificationHandlerExecutor<TNotification, TState>` {#type-gframework-cqrs-notification-notificationhandlerexecutor-2}

表示默认 dispatcher 执行单个通知处理器时使用的内部回调。

### `NotificationPublishContext<TNotification>` {#type-gframework-cqrs-notification-notificationpublishcontext-1}

表示一次通知发布调用的执行上下文。

> 该上下文把“当前通知”“已解析处理器集合”和“执行单个处理器”的入口收敛到同一对象中， 使发布策略只需决定遍历、排序或并发方式，而无需了解 dispatcher 的解析和调用细节。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NotificationPublishContext(TNotification notification, IReadOnlyList<object> handlers)` | 初始化一次通知发布上下文。 |
| Property | `Handlers` | 获取当前发布调用已解析到的处理器集合。 |
| Property | `Notification` | 获取当前要发布的通知。 |
| Method | `InvokeHandlerAsync(object handler, CancellationToken cancellationToken)` | 执行单个通知处理器。 Returns: 表示当前处理器执行完成的值任务。 |

### `SequentialContinueOnExceptionNotificationPublisher` {#type-gframework-cqrs-notification-sequentialcontinueonexceptionnotificationpublisher}

以顺序方式逐个执行全部通知处理器，并在单个或多个处理器抛出异常后继续执行剩余处理器。

> 与 `SequentialNotificationPublisher` 不同，该实现不会在首个处理器异常处中止后续处理器， 而是在全部处理器按既定顺序执行结束后将所有收集到的异常聚合为 `AggregateException` 抛出（即便仅有一个处理器失败）。
> 取消语义：当处理器抛出 `OperationCanceledException` 且调用方传入的 `cancellationToken` 已请求取消时，发布器会立即停止调用剩余处理器；若此前尚无其他处理器异常则保留原取消异常直接传播， 若此前已收集到其他处理器异常则会连同该取消异常一起聚合为 `AggregateException` 以避免丢失早期失败。 若调用方令牌未被取消而处理器因内部令牌抛出 `OperationCanceledException`，该异常会作为普通处理器失败收集并继续执行后续处理器。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `PublishArrayAsync<T>(NotificationPublishContext<TMethod>, object[], CancellationToken)` | 针对数组存储的处理器集合执行同步零分配快路径；遇到异步挂起时无缝切换到异步顺序续传。 |
| Method | `PublishAsync<TNotification>(NotificationPublishContext<TNotification> context, CancellationToken cancellationToken)` | 按既定顺序依次执行当前通知的所有处理器，并在全部完成后聚合抛出所有异常。 Returns: 表示所有处理器都已按顺序执行完成的值任务。 |
| Method | `PublishListAsync<T>(NotificationPublishContext<TMethod>, IReadOnlyList<object>, CancellationToken)` | 针对一般只读列表执行同步零分配快路径；遇到异步挂起时无缝切换到异步顺序续传。 |
| Method | `ThrowCanceledAsync(OperationCanceledException)` | 保留原始 `OperationCanceledException` 实例及其关联令牌并以已取消状态结束返回值任务。 |

### `SequentialNotificationPublisher` {#type-gframework-cqrs-notification-sequentialnotificationpublisher}

以内置顺序策略逐个分发通知处理器。

> 该实现完整保留默认 CQRS runtime 的既有通知语义：按已解析顺序逐个执行处理器。
> 当任意处理器抛出异常时，后续处理器不会继续执行，因此更适合存在顺序依赖或希望尽早暴露首个失败的场景。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `PublishAsync<TNotification>(NotificationPublishContext<TNotification> context, CancellationToken cancellationToken)` | 按既定顺序逐个执行当前通知的处理器。 Returns: 表示通知发布完成的值任务。 |

### `TaskWhenAllNotificationPublisher` {#type-gframework-cqrs-notification-taskwhenallnotificationpublisher}

以内置 `Task.WhenAll(...)` 策略并行分发通知处理器。

> 该实现会先为当前发布调用中的每个处理器创建独立执行任务，再等待全部任务完成。
> 它不会保留默认顺序发布器的“首个异常立即停止”语义；如果多个处理器失败，返回任务会聚合这些异常。
> 适合处理器之间互不依赖，且调用方更关心总耗时而不是处理顺序的场景。

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ContinuePublishAsync<T>(NotificationPublishContext<TMethod>, IReadOnlyList<object>, int, ValueTask, Exception, List<Exception>, OperationCanceledException, CancellationToken)` | 先并发启动全部剩余处理器，再等待首个及后续挂起任务并按原契约聚合异常。 |
| Method | `PublishArrayAsync<T>(NotificationPublishContext<TMethod>, object[], CancellationToken)` | 针对数组存储的处理器集合执行零分配同步快路径；出现异步挂起时再切换至并发续传状态机。 |
| Method | `PublishAsync<TNotification>(NotificationPublishContext<TNotification> context, CancellationToken cancellationToken)` | 并行启动当前通知的所有处理器，并等待它们全部结束。 Returns: 表示所有处理器都已完成的值任务。 |
| Method | `PublishListAsync<T>(NotificationPublishContext<TMethod>, IReadOnlyList<object>, CancellationToken)` | 针对一般只读列表执行零分配同步快路径；出现异步挂起时再切换至并发续传状态机。 |
| Method | `ThrowCanceledAsync(OperationCanceledException)` | Preserves the exact `OperationCanceledException` instance and original `OperationCanceledException.CancellationToken` (even when uncanceled) while yielding a canceled `ValueTask`. |

## `GFramework.Cqrs.Request` {#ns-gframework-cqrs-request}

### `RequestBase<TInput, TResponse>` {#type-gframework-cqrs-request-requestbase-2}

为携带输入模型的通用 CQRS 请求提供统一基类。

> 可选的数据包装基类；直接实现消息接口同样有效，不要求 Architecture。

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RequestBase(TInput input)` | 为携带输入模型的通用 CQRS 请求提供统一基类。 |
| Property | `Input` | 获取请求执行时携带的输入对象。 |
