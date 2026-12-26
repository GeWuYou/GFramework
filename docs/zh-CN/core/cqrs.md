---
title: "CQRS 请求、通知与流"
description: "在标准 DI 上配置 ICqrsRuntime，结合源码生成注册表或程序集发现注册处理器，并组装请求、通知与流式管道行为。"
packages: ["GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Cqrs.Abstractions", "GeWuYou.GFramework.Cqrs.SourceGenerators"]
host: "any-dotnet"
key_apis: ["ICqrsRuntime", "AddCqrsRuntime", "AddScopedCqrsRuntime", "AddCqrsHandlers", "AddCqrsHandlersFromAssembly", "AddCqrsPipelineBehavior", "AddCqrsStreamPipelineBehavior", "AddCqrsPerformanceBehavior", "AddCqrsObservability", "AddCqrsObserver", "IPipelineBehavior<TRequest, TResponse>", "IStreamPipelineBehavior<TRequest, TResponse>", "INotificationPublisher", "SequentialContinueOnExceptionNotificationPublisher", "ICqrsObserver", "CqrsDiagnostics", "PerformanceBehaviorOptions", "CqrsRuntimeModule"]
difficulty: "intermediate"
---

# CQRS 请求、通知与流 {#overview}

`GeWuYou.GFramework.Cqrs`（`net8.0;net9.0;net10.0`）是直接构建在 `Microsoft.Extensions.DependencyInjection` 与 `Microsoft.Extensions.Logging` 之上的进程内 CQRS 运行时。它**不依赖 `Architecture`**——你可以将其用于任意纯 .NET 控制台程序、后台 Worker、Web 服务或 Godot 宿主（在 `Architecture` 中也可以直接使用标准扩展方法或 `CqrsRuntimeModule`）。

所有处理器与管道行为均通过构造函数接收依赖，分发器不会在每次调用时向可变上下文注入状态。

## 三种分发模式 {#dispatch-patterns}

| 模式 | 运行时调用 | 消息契约 | 处理器契约 | 处理器数量要求 | 管道 / 策略 |
| --- | --- | --- | --- | --- | --- |
| **请求 / 响应** | `SendAsync<TResponse>(request, ct)` | `IRequest<TResponse>` | `IRequestHandler<TRequest, TResponse>` | 必须存在 1 个（0 个抛出 `InvalidOperationException`） | `IPipelineBehavior<TRequest, TResponse>` |
| **通知广播** | `PublishAsync<TNotification>(notification, ct)` | `INotification` | `INotificationHandler<TNotification>` | 0 个或多个（0 个合法且静默完成） | 通知发布策略（`INotificationPublisher`） |
| **异步流** | `CreateStream<TResponse>(request, ct)` | `IStreamRequest<TResponse>` | `IStreamRequestHandler<TRequest, TResponse>` | 必须存在 1 个（0 个抛出 `InvalidOperationException`） | `IStreamPipelineBehavior<TRequest, TResponse>` |

```mermaid
flowchart LR
    Caller["调用方 (根容器或 DI 作用域)"] --> Runtime["ICqrsRuntime (Singleton 或 Scoped)"]

    Runtime -- "SendAsync(request, ct)" --> ReqOuter["外层 IPipelineBehavior"]
    ReqOuter --> ReqInner["内层 IPipelineBehavior"]
    ReqInner --> ReqHandler["IRequestHandler (1 个)"]

    Runtime -- "PublishAsync(notification, ct)" --> Pub["INotificationPublisher (Sequential、SequentialContinueOnException 或 TaskWhenAll)"]
    Pub --> NotifHandlers["INotificationHandler (0..N 个)"]

    Runtime -- "CreateStream(request, ct)" --> StreamOuter["外层 IStreamPipelineBehavior"]
    StreamOuter --> StreamHandler["IStreamRequestHandler (1 个)"]
    StreamHandler -. "await foreach 期间作用域保持打开" .-> Caller
```

## 接入 {#setup}

### 安装 NuGet 包

在宿主项目中安装运行时；在声明处理器的项目中同时安装源码生成器以启用零反射注册：

```bash
dotnet add package GeWuYou.GFramework.Cqrs
dotnet add package GeWuYou.GFramework.Cqrs.SourceGenerators
```

仅声明消息契约（`IRequest<TResponse>`、`INotification`、`IStreamRequest<TResponse>`）的共享程序集只需引用 `GeWuYou.GFramework.Cqrs.Abstractions`。

### 选择 Singleton 或 Scoped 运行时

在构建 `ServiceProvider` 前只能选择**一种**运行时模式（重复调用或混用会抛出 `InvalidOperationException`）：

- `services.AddCqrsRuntime(ILoggerFactory? loggerFactory = null)`：以 **Singleton** 注册 `ICqrsRuntime`（同时转发 `ICqrsTypedRuntime`），从根容器解析，适合处理器与行为只依赖 `Singleton` 或 `Transient` 服务的场景。
- `services.AddScopedCqrsRuntime(ILoggerFactory? loggerFactory = null)`：以 **Scoped** 注册 `ICqrsRuntime`（同时转发 `ICqrsTypedRuntime`），当处理器或管道行为依赖 `Scoped` 服务（例如单次请求的工作单元、数据库上下文）时必须使用该模式，并从每个调用方作用域解析 `ICqrsRuntime`，切勿从根容器解析。
- 两者都会安装内部生命周期快照（`CqrsLifetimeRegistry`），在容器构建后的首次分发时读取所有已注册服务（包括在 `AddCqrsRuntime` 之后注册的处理器与行为）的生命周期：`Singleton` 调度器仅缓存 `Singleton` 实例，`Scoped` 调度器仅缓存 `Singleton`/`Scoped` 实例，`Transient` 始终每次解析新建实例。直接调用 `CqrsRuntimeFactory.CreateRuntime(provider)` 且未经过上述扩展时默认不缓存处理器/行为实例。
- 在 `Architecture` 中，既可在 `ConfigureServices` 直接调用上述扩展方法，也可以通过 `services.AddModule(new CqrsRuntimeModule(assemblies))` 安装默认单例运行时。

### 强类型分发与可选生成器 Mediator

- 注入 `ICqrsTypedRuntime`（或使用 `CqrsRuntimeExtensions` 的 `runtime.SendAsync<TRequest, TResponse>(request, ct)` / `runtime.CreateStream<TRequest, TResponse>(request, ct)`）可在编译期已知具体消息类型时跳过运行时 `GetType()` 与字典查找，直接命中静态泛型槽位。
- 在处理器程序集上声明 `[assembly: GenerateCqrsMediator]`（可选 `TypeName`、`Namespace`）后，源码生成器会额外发射公开的强类型单态化 `CqrsMediator`（实现 `ICqrsTypedRuntime`），为可公开访问的请求、通知与流提供具体重载。在支持 `ICqrsDirectDispatchRuntime` 的运行时上，生成的 mediator 会按具体消息类型缓存生命周期安全的直连委托或处理器数组（并跳过 `sealed` / 值类型消息的多余类型与空值检查）；在 `Dispose()`、Transient、自定义发布策略、自定义通知 invoker、collectible 程序集或非 `sealed` 派生消息场景下会自动回退到 `ICqrsTypedRuntime` / `ICqrsRuntime`。
- 使用 `[CqrsHandlerLifetime(CqrsHandlerLifetime.Singleton | Scoped | Transient)]` 可在程序集或处理器类级别声明注册生命周期；类级别覆盖程序集级别，未标注时默认保持 `Transient`。

### 注册处理器：源码生成注册表 vs 程序集发现

所有处理器注册都必须在 `BuildServiceProvider()` 之前完成：

| 注册方式 | API | 工作机制 | 适用场景 |
| --- | --- | --- | --- |
| **源码生成注册表（推荐）** | `services.AddCqrsHandlers(GFramework.Generated.Cqrs.CqrsRegistration.CreateRegistry())` | 零反射直接注册处理器，并预热强类型请求/流 invoker 描述符。同一 `IServiceCollection` 下对同一注册表类型幂等。 | 所有静态引用的应用与游戏程序集的默认首选 |
| **程序集发现** | `services.AddCqrsHandlersFromAssembly(assembly)` / `AddCqrsHandlersFromAssemblies(assemblies)` | 优先使用程序集级 `[CqrsHandlerRegistry]`；支持 `[CqrsReflectionFallback]` 定向补扫，或在无生成注册表时回退到确定性排序的反射扫描（处理器注册为 `Transient`）。同一容器内按程序集去重。 | 运行时动态加载的插件/模组程序集，或需要反射回退的程序集 |

#### 注册异常回滚保障

执行生成注册器批次前，`CqrsHandlerRegistrar` 会先对当前 `IServiceCollection` 做完整快照（`services.ToArray()`），并在整个批次成功前暂存进程级 invoker 描述符：

- 如果生成注册器抛出异常，框架会把 `services` 完整恢复到本批次执行前的服务描述符及顺序，暂存的 invoker 描述符也不会提交。
- 直接调用 `AddCqrsHandlers(registry)` 会在回滚后把异常继续传给调用方。
- 通过 `AddCqrsHandlersFromAssembly(...)` 发现程序集时，回滚后会记录警告并自动回退到反射扫描。
- 注册器在 `IServiceCollection` 之外自行执行的外部副作用仍由调用方负责清理。

### 配置通知发布策略

默认情况下，`PublishAsync` 使用 `SequentialNotificationPublisher`：按注册顺序逐个执行处理器，遇到首个异常立即停止，并在所有处理器同步完成时走零额外分配快速路径。

`GFramework.Cqrs.Extensions` 还提供两种内置策略：

- `UseSequentialContinueOnExceptionNotificationPublisher()`（`SequentialContinueOnExceptionNotificationPublisher`）：严格按注册顺序依次执行所有处理器，即使一个或多个处理器抛出异常仍继续执行剩余处理器，全部完成后将所有异常按执行顺序聚合为 `AggregateException` 抛出（即便仅有一个处理器失败）。当处理器抛出 `OperationCanceledException` 且调用方传入的 `CancellationToken` 已取消时，会立即停止调用剩余处理器：若此前无其他失败则直接传播该取消异常，若此前已有处理器失败则会一并聚合进 `AggregateException` 以免丢失早期异常；若调用方令牌未被取消而处理器抛出内部取消异常，则按普通处理器失败收集并继续执行后续处理器。
- `UseTaskWhenAllNotificationPublisher()`（`TaskWhenAllNotificationPublisher`）：并行启动全部通知处理器并等待全部完成。当全部处理器同步成功完成时，`TaskWhenAllNotificationPublisher` 与运行时缓存槽位均走零额外分配快路径；出现任一同步异常或异步挂起时仍会启动并等待全部处理器结束，单异常原样重抛、多异常聚合为 `AggregateException`。

```csharp
using GFramework.Cqrs.Extensions;

services.UseTaskWhenAllNotificationPublisher();
// 或顺序继续执行并聚合异常：services.UseSequentialContinueOnExceptionNotificationPublisher();
// 或显式指定顺序遇错即停：  services.UseSequentialNotificationPublisher();
// 或自定义发布策略：        services.UseNotificationPublisher<MyNotificationPublisher>();
```

同一容器只允许注册一个 `INotificationPublisher`；重复注册会抛出 `InvalidOperationException`。

## 管道与作用域 {#pipeline}

使用 `AddCqrsPipelineBehavior` 与 `AddCqrsStreamPipelineBehavior` 按**外层到内层**的顺序注册管道行为：

- `GFramework.Cqrs.Cqrs.Behaviors` 提供的内置请求行为：
  - `LoggingBehavior<TRequest, TResponse>`：通过 `ILogger<LoggingBehavior<TRequest, TResponse>>` 记录请求开始、完成耗时、取消警告与异常日志（容器未注册日志时自动回退到 `NullLogger`）。
  - `PerformanceBehavior<TRequest, TResponse>`：通过 `PerformanceBehaviorOptions` 监控单次请求耗时（默认 `Enabled = true`、`WarningThreshold = 500 ms`）。支持自定义 `WarningThreshold` / `WarningThresholdMilliseconds`、`Enabled = false` 完全绕过计时，以及配置 `OnSlowRequest`（`Action<PerformanceBehaviorSlowRequestContext>`）慢请求回调（即使关闭警告日志也可触发）。可通过 `services.AddCqrsPerformanceBehavior(options => ...)` 注册。
  - `ObservabilityBehavior<TRequest, TResponse>`：零外部 NuGet 依赖的可观测性行为，内置基于 .NET BCL 的 `ActivitySource` 与 `Meter`（`GFramework.Cqrs.Diagnostics.CqrsDiagnostics`，名称 `"GFramework.Cqrs"`），并安全调用容器中注册的 `IEnumerable<ICqrsObserver>`（`OnRequestStarted`、`OnRequestCompleted`、`OnRequestFailed`）。当未注册观察者且进程未附着追踪或指标监听器时直接走零分配透传快路径。可通过 `services.AddCqrsObservability()` 与 `services.AddCqrsObserver<TObserver>()` / `services.AddCqrsObserver(instance)` 注册。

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
- **开放泛型参数约束**：注册开放泛型行为（如 `typeof(LoggingBehavior<,>)` 或 `typeof(ScopeBehavior<,>)`）时，行为类型必须声明恰好两个泛型参数，并按声明顺序原样映射到 `IPipelineBehavior<TRequest, TResponse>`（或 `IStreamPipelineBehavior<TRequest, TResponse>`）；否则会抛出 `ArgumentException`。
- **取消令牌传播**：行为内必须把收到的 `cancellationToken` 原样传递给 `next(message, cancellationToken)`，处理器内也必须继续透传给下游异步操作。
- **作用域生命周期对齐**：管道行为默认使用 `ServiceLifetime.Transient`。若行为或处理器依赖 `Scoped` 服务，需使用 `AddScopedCqrsRuntime()`、为对应行为指定 `ServiceLifetime.Scoped`（或 `Transient`），并从调用方的 `AsyncServiceScope` 解析 `ICqrsRuntime`。流式调用 `CreateStream` 的作用域必须覆盖完整的 `await foreach` 枚举过程。

<<< ../../../Samples/CqrsPipelineDemo/Program.cs#scoped-pipeline

运行示例以验证生成注册表、开放泛型行为与作用域释放：

```bash
dotnet run --project Samples/CqrsPipelineDemo -c Release
```

输出 `CQRS_PIPELINE_PASS` 表示生成处理器返回了预期结果 `5`，`ScopeBehavior<,>` 在调用方作用域内执行了一次，且退出作用域时 `RequestScope` 已完成释放。

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 生命周期与线程契约 |
| --- | --- | --- | --- |
| `ICqrsRuntime` / `ICqrsTypedRuntime` | `GFramework.Cqrs.Abstractions.Cqrs` | 分发 `SendAsync`、`PublishAsync`、`CreateStream`（及静态泛型零查表重载） | 当处理器与行为无共享可变状态或正确隔离作用域时支持并发调用 |
| `ICqrsDirectDispatchRuntime` / `CqrsDirectNotificationMode` | `GFramework.Cqrs.Abstractions.Cqrs` | 供源生成 `CqrsMediator` 使用的底层直连缓存探测契约（`EditorBrowsable(Never)`） | 仅在非释放、非 collectible、生命周期可缓存且无自定义 invoker/发布器时返回句柄 |
| `CqrsHandlerLifetimeAttribute` | `GFramework.Cqrs.Abstractions.Cqrs` | 在程序集或处理器类级别声明 DI 生命周期 | 类级别覆盖程序集级别，默认 `Transient` |
| `GenerateCqrsMediatorAttribute` | `GFramework.Cqrs.Abstractions.Cqrs` | 显式启用单态化 `CqrsMediator` 代码生成 | 仅在程序集级标注时生效；默认 `GFramework.Generated.Cqrs.CqrsMediator` |
| `AddCqrsRuntime` / `AddScopedCqrsRuntime` | `GFramework.Cqrs` | 以 Singleton 或 Scoped 注册 `ICqrsRuntime`、`ICqrsTypedRuntime` 与生命周期快照 | 互斥；同一容器重复注册抛出 `InvalidOperationException` |
| `AddCqrsHandlers(ICqrsHandlerRegistry)` | `GFramework.Cqrs` | 直接注册源码生成注册表，不扫描程序集 | 同一 `IServiceCollection` 下按注册表类型幂等；失败自动回滚描述符 |
| `AddCqrsHandlersFromAssembly(Assembly)` | `GFramework.Cqrs` | 优先启用生成注册表，必要时回退反射扫描 | 同容器内按程序集去重；处理器按 `Transient` 注册 |
| `AddCqrsPipelineBehavior` / `AddCqrsStreamPipelineBehavior` | `GFramework.Cqrs` | 注册闭合或开放泛型管道行为 | 按注册顺序由外向内执行；开放泛型必须保持 `<TRequest, TResponse>` 顺序 |
| `AddCqrsPerformanceBehavior` / `PerformanceBehaviorOptions` | `GFramework.Cqrs` / `GFramework.Cqrs.Cqrs.Behaviors` | 为 `PerformanceBehavior<,>` 配置阈值、启停开关与 `OnSlowRequest` 回调 | 选项以 Singleton 注册；行为默认 `Transient`；`Enabled = false` 完全绕过计时 |
| `AddCqrsObservability` / `AddCqrsObserver` / `CqrsDiagnostics` | `GFramework.Cqrs` / `GFramework.Cqrs.Diagnostics` | 启用零外部依赖的 `ActivitySource`、`Meter` 与 `ICqrsObserver` 生命周期回调 | 无监听器与观察者时零分配；观察者异常会被隔离并记录警告 |
| `ICqrsObserver` / `CqrsExecutionContext` | `GFramework.Cqrs.Abstractions.Cqrs` | 面向 `netstandard2.1` 的轻量请求观测回调与值类型元数据上下文 | 值类型避免堆分配；观察者实现需保持线程安全 |
| `UseTaskWhenAllNotificationPublisher` / `UseSequentialNotificationPublisher` / `UseSequentialContinueOnExceptionNotificationPublisher` | `GFramework.Cqrs.Extensions` | 指定容器唯一的 `INotificationPublisher` 策略 | 同一容器只允许注册一个策略；未指定时默认顺序遇错即停 |

## 常见陷阱 {#pitfalls}

::: danger 禁止从根容器解析 `AddScopedCqrsRuntime`
开启 `ValidateScopes = true` 后，从根 `ServiceProvider` 直接解析 Scoped `ICqrsRuntime` 会抛出 `InvalidOperationException`。必须通过 `CreateScope()` / `CreateAsyncScope()` 创建作用域，并从 `scope.ServiceProvider` 解析。
:::

::: warning 流式查询期间不要提前释放作用域
`CreateStream` 不会预先缓存所有元素。若在 `await foreach` 结束前释放了 DI 作用域，流处理器继续拉取后续元素时会访问到已释放的 Scoped 依赖。
:::

::: warning 请求无处理器会抛错，通知无处理器属于合法空操作
`SendAsync` 与 `CreateStream` 必须存在已注册的处理器，否则返回失败任务或抛出 `InvalidOperationException`；`PublishAsync` 在零个 `INotificationHandler<T>` 时直接正常完成。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"CQRS 处理器注册表生成器","description":"在宿主与独立处理器类库中配置编译期零反射注册表。","href":"/source-generators/cqrs-handler-registry-generator","badge":"源码生成器"},
  {"title":"写入请求（Command）","description":"组织写入请求、Unit 响应与持久化提交顺序。","href":"/core/command","badge":"领域建模"},
  {"title":"读取请求（Query）","description":"编写无副作用单值查询与异步流处理器。","href":"/core/query","badge":"领域建模"},
  {"title":"同步事件总线","description":"对比进程内同步事件广播与异步 CQRS 通知。","href":"/core/events","badge":"消息通信"}
]' />
