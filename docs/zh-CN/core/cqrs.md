---
title: "CQRS 请求、通知与流"
description: "掌握 Command/Query/Notification/Stream 边界与适用范围，使用 ICqrsTypedRuntime 零反射 AOT 分发、v4.0 可配置 PerformanceBehavior、原生 ActivitySource/Meter 可观测性与容错通知发布器。"
doc_type: "manual"
packages: ["GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Cqrs.Abstractions", "GeWuYou.GFramework.Cqrs.SourceGenerators"]
host: "any-dotnet"
key_apis: ["ICqrsRuntime", "ICqrsTypedRuntime", "AddCqrsRuntime", "AddScopedCqrsRuntime", "AddCqrsHandlers", "AddCqrsRequestHandler", "AddCqrsNotificationHandler", "AddCqrsStreamRequestHandler", "AddCqrsPipelineBehavior", "AddCqrsStreamPipelineBehavior", "AddCqrsPerformanceBehavior", "PerformanceBehaviorOptions", "AddCqrsObservability", "AddCqrsObserver", "ICqrsObserver", "CqrsDiagnostics", "SequentialContinueOnExceptionNotificationPublisher", "CqrsRuntimeModule"]
difficulty: "intermediate"
---

# CQRS 请求、通知与流 {#overview}

当你的游戏开始出现“商店购买道具”“合成装备”“保存进度到槽位”“校验联机房间指令”“分页拉取排行榜”这类离散业务动作时，问题很快就不只是“把方法调通”那么简单：每个动作前面都要做参数校验、耗时监控、日志追踪、异常观测，有的还要包裹独立的 DI 作用域或事务。把这些横切逻辑直接复制粘贴进每一个按钮点击回调里，既难维护，又会把 UI 层和领域服务死死绑在一起。

`GeWuYou.GFramework.Cqrs`（`net8.0;net9.0;net10.0`）是直接建在 `Microsoft.Extensions.DependencyInjection` 与 `Microsoft.Extensions.Logging` 上的进程内 CQRS 运行时。它**不依赖 `Architecture`**——无论是纯 .NET 控制台、权威联机服务器还是 Godot 宿主都能直接使用，而且通过源码生成器提供完整的 **NativeAOT 零反射**分发体验。

## 何时使用与何时不用 {#when-to-use}

CQRS 很擅长管理离散、高价值的业务边界，但**绝对不是用来替代普通方法调用的**：

- **适合使用 CQRS 的场景**：
  - **离散写入动作（Command）**：合成物品、消耗货币、提交任务、写入存档槽位、执行权威服务器指令——需要统一走校验、日志、慢请求告警或分布式追踪管道。
  - **带横切需求或异步 I/O 的查询（Query / Stream）**：按筛选条件拉取大厅房间列表、异步流式加载关卡目录或战绩记录。
  - **异步多播通知（Notification）**：一局战斗结算后，同时通知存档服务写盘、遥测服务上报、成就系统检查解锁，且各自包含异步 I/O。
- **绝对不要把这些放进 CQRS**：
  - **60Hz 角色移动、物理步进、碰撞检测、弹幕位置更新与每帧输入采样**：这些属于紧致实时模拟热循环，强行包成 Command 通过管道分发只会制造无意义的抽象层与延迟。请直接用普通方法、`FixedTimestepClock` 或 [Arch ECS](../ecs/arch.md)。
  - **纯同步瞬时事件广播与输入拦截**：不需要异步等待或返回值时，[同步事件总线](./events.md)更直接、开销更低。

## 四种消息心智模型 {#dispatch-patterns}

CQRS 把所有交互拆成清晰的读写与多播契约（写入 Command 与读取 Query 在运行时共用请求/响应契约，差别在于语义与是否修改状态）：

| 心智模型 | 运行时调用 | 消息契约 | 处理器契约 | 处理器数量 | 中间件 / 策略 |
| --- | --- | --- | --- | --- | --- |
| **Command（写入请求）** | `SendAsync<TResponse>(cmd, ct)` | `IRequest<TResponse>` / `IRequest<Unit>` | `IRequestHandler<TRequest, TResponse>` | 必须恰好 1 个 | `IPipelineBehavior<TRequest, TResponse>` |
| **Query（读取请求）** | `SendAsync<TResponse>(query, ct)` | `IRequest<TResponse>` | `IRequestHandler<TRequest, TResponse>` | 必须恰好 1 个 | `IPipelineBehavior<TRequest, TResponse>` |
| **Notification（异步广播）** | `PublishAsync<TNotification>(evt, ct)` | `INotification` | `INotificationHandler<TNotification>` | 0 个或多个（0 个合法） | `INotificationPublisher` |
| **Stream（异步流查询）** | `CreateStream<TResponse>(req, ct)` | `IStreamRequest<TResponse>` | `IStreamRequestHandler<TRequest, TResponse>` | 必须恰好 1 个 | `IStreamPipelineBehavior<TRequest, TResponse>` |

```mermaid
flowchart LR
    Caller["调用方 (根容器或 DI 作用域)"] --> Runtime["ICqrsRuntime / ICqrsTypedRuntime"]

    Runtime -- "SendAsync(cmd / query, ct)" --> ReqOuter["外层 IPipelineBehavior (日志 / 性能 / 观测)"]
    ReqOuter --> ReqInner["内层 IPipelineBehavior (校验 / 作用域)"]
    ReqInner --> ReqHandler["IRequestHandler (1 个)"]

    Runtime -- "PublishAsync(notification, ct)" --> Pub["INotificationPublisher (Sequential / ContinueOnException / TaskWhenAll)"]
    Pub --> NotifHandlers["INotificationHandler (0..N 个)"]

    Runtime -- "CreateStream(req, ct)" --> StreamOuter["外层 IStreamPipelineBehavior"]
    StreamOuter --> StreamHandler["IStreamRequestHandler (1 个)"]
    StreamHandler -. "await foreach 期间作用域保持打开" .-> Caller
```

## 接入与 AOT 强类型分发 {#setup}

### 安装 NuGet 包

在宿主项目安装运行时，在声明处理器的项目同时安装源码生成器以获得编译期零反射注册：

```bash
dotnet add package GeWuYou.GFramework.Cqrs
dotnet add package GeWuYou.GFramework.Cqrs.SourceGenerators
```

只定义消息契约（`IRequest<TResponse>`、`INotification`、`IStreamRequest<TResponse>`）的共享领域程序集只需引用 `GeWuYou.GFramework.Cqrs.Abstractions`。

### 选择 Singleton 或 Scoped 运行时

在构建 `ServiceProvider` 前只能选择**一种**运行时模式（重复注册或混用会抛出 `InvalidOperationException`）：

- `services.AddCqrsRuntime(ILoggerFactory? loggerFactory = null)`：注册 **Singleton** `ICqrsRuntime`（同时转发 `ICqrsTypedRuntime`），适合游戏客户端与所有依赖均为 `Singleton` / `Transient` 的宿主。
- `services.AddScopedCqrsRuntime(ILoggerFactory? loggerFactory = null)`：注册 **Scoped** `ICqrsRuntime`（同时转发 `ICqrsTypedRuntime`），当处理器或行为依赖 `Scoped` 服务（如单次联机请求的工作单元、数据库会话）时必须选用此模式，并从每个调用方作用域解析，切勿从根容器解析。
- 在 `Architecture` 中，可直接在 `ConfigureServices` 调用上述扩展，或通过 `services.AddModule(new CqrsRuntimeModule(CqrsRegistration.CreateRegistry()))` 安装默认单例运行时。

两者都会安装生命周期快照（`CqrsLifetimeRegistry`），在首次分发时捕获容器内所有已注册处理器与行为的生命周期：`Singleton` 调度器只缓存 `Singleton` 实例，`Scoped` 调度器缓存 `Singleton` / `Scoped` 实例，`Transient` 每次重新解析。

### AOT 强类型分发（`ICqrsTypedRuntime`）与生成注册表

`GeWuYou.GFramework.Cqrs` 已全面开启 `<IsAotCompatible>true</IsAotCompatible>`。在裁剪和 NativeAOT 环境下，按以下两步即可彻底避开反射：

1. **用源码生成注册表或显式强类型 API 注册处理器**：调用 `services.AddCqrsHandlers(GFramework.Generated.Cqrs.CqrsRegistration.CreateRegistry())`，直接以编译期生成代码注册全部处理器并预热强类型 invoker 描述符。对于需要手动装配的场景（如测试替身或独立模块显式挂载），使用零反射的强类型扩展 `AddCqrsRequestHandler<TRequest, TResponse, THandler>()`、`AddCqrsNotificationHandler<TNotification, THandler>()` 与 `AddCqrsStreamRequestHandler<TRequest, TResponse, THandler>()`（及其工厂重载）。
2. **优先通过 `ICqrsTypedRuntime` 分发**：当调用点在编译期已知具体请求类型时，直接注入 `ICqrsTypedRuntime`（或调用 `runtime.SendAsync<TRequest, TResponse>(request, ct)` / `runtime.CreateStream<TRequest, TResponse>(request, ct)`），跳过运行期 `GetType()` 和字典查找，直达静态泛型槽位。

此外，你还可以借助两个编译期特性进一步优化热路径与生命周期：

- `[assembly: GenerateCqrsMediator]`（可选 `TypeName`、`Namespace`）：让源码生成器额外发射单态化 `CqrsMediator`（实现 `ICqrsTypedRuntime`），为公开请求、通知和流提供具体重载并缓存直连委托，遇到 `Transient`、自定义发布器或非 `sealed` 派生消息时自动回退。
- `[CqrsHandlerLifetime(CqrsHandlerLifetime.Singleton | Scoped | Transient)]`：在程序集或处理器类上声明 DI 生命周期（类级覆盖程序集级，未标注默认 `Transient`）。

#### 注册异常回滚保障

执行生成注册器前，`CqrsHandlerRegistrar` 会先对 `IServiceCollection` 做完整快照，并在批次全部成功前暂存进程级 invoker 描述符：若中途抛错，所有已追加描述符会完整回滚，避免半成品注册泄漏到容器中。

### 通知发布策略与容错顺序发布器

默认情况下，`PublishAsync` 使用 `SequentialNotificationPublisher`：按注册顺序逐个调用处理器，遇到首个异常立即中断（全同步完成时零额外分配）。

当你的通知有多个独立观察者（例如结算后同时触发“写成就”“上报统计”“刷新商店”）时，可以在 `GFramework.Cqrs.Extensions` 中切换内置策略：

- **`UseSequentialContinueOnExceptionNotificationPublisher()`**（`SequentialContinueOnExceptionNotificationPublisher`）：严格按注册顺序跑完**每一个**处理器，即便前面的处理器抛了异常也不跳过后续处理器，最终把所有异常按执行顺序汇总为 `AggregateException` 抛出（哪怕仅有一个失败）。若调用方的 `CancellationToken` 已取消并引发 `OperationCanceledException`，则会立即停止调用剩余处理器（无先前失败时原样抛出取消异常，有先前失败时一并聚合进 `AggregateException` 以免丢失早期错误）。
- **`UseTaskWhenAllNotificationPublisher()`**（`TaskWhenAllNotificationPublisher`）：并行启动全部处理器并等待全部完成；单异常原样重抛，多异常聚合为 `AggregateException`。

```csharp
using GFramework.Cqrs.Extensions;

// 结算广播希望每个子系统都有机会跑完，失败统一汇总上报：
services.UseSequentialContinueOnExceptionNotificationPublisher();

// 或并行执行：          services.UseTaskWhenAllNotificationPublisher();
// 或显式顺序遇错即停：  services.UseSequentialNotificationPublisher();
// 或自定义发布策略：    services.UseNotificationPublisher<MyNotificationPublisher>();
```

同一容器只能注册一个 `INotificationPublisher`，重复注册会抛出 `InvalidOperationException`。

## 管道、可观测性与作用域 {#pipeline}

使用 `AddCqrsPipelineBehavior` 与 `AddCqrsStreamPipelineBehavior` 按**外层到内层**的顺序组装横切中间件。v4.0 内置了三个开箱即用的请求行为（位于 `GFramework.Cqrs.Cqrs.Behaviors`）：

### 1. 日志与可配置慢请求监控（`PerformanceBehavior`）

- **`LoggingBehavior<TRequest, TResponse>`**：通过 `ILogger<LoggingBehavior<TRequest, TResponse>>` 记录请求开始、完成耗时、取消警告与异常（未配置日志器时自动回退到 `NullLogger`）。
- **`PerformanceBehavior<TRequest, TResponse>`**：通过 `PerformanceBehaviorOptions` 灵活监控慢请求：
  - 默认 `Enabled = true`、`WarningThreshold = 500 ms`（`PerformanceBehaviorOptions.DefaultWarningThreshold`）。
  - 支持按 `WarningThreshold`（`TimeSpan`）或 `WarningThresholdMilliseconds`（`double`）调整阈值；设 `Enabled = false` 时完全绕过计时与回调。
  - 配置 `OnSlowRequest`（`Action<PerformanceBehaviorSlowRequestContext>`）可在超阈值时触发自定义告警或游戏内性能面板埋点——即使关闭了 `Warning` 日志级别也会触发，且回调异常会被安全隔离。

### 2. 原生零依赖可观测性（`ObservabilityBehavior`、`ICqrsObserver`、`CqrsDiagnostics`）

`ObservabilityBehavior<TRequest, TResponse>` 完全基于 .NET BCL 的 `ActivitySource` 与 `Meter`（定义在 `GFramework.Cqrs.Diagnostics.CqrsDiagnostics`，名称均为 `"GFramework.Cqrs"`），**不引入任何第三方 OpenTelemetry NuGet 依赖**：

- **内置指标与追踪**：自动记录 `gframework.cqrs.requests`（总次数）、`gframework.cqrs.request.errors`（失败/取消次数）、`gframework.cqrs.request.duration`（毫秒耗时直方图），以及带 `cqrs.request.type`、`cqrs.response.type`、`cqrs.outcome`（`success` / `cancelled` / `error`）与 `error.type` 标签的 `Activity`。宿主要对接 OpenTelemetry 时，只需把 `"GFramework.Cqrs"` 加入监听源即可。
- **轻量自定义观察者（`ICqrsObserver`）**：通过 `services.AddCqrsObserver<TObserver>()` 或 `services.AddCqrsObserver(instance)` 挂入实现 `OnRequestStarted`、`OnRequestCompleted`、`OnRequestFailed` 的观察者（接收值类型 `CqrsExecutionContext`，无堆分配，单个观察者异常自动隔离）。
- **零开销快路径**：当既没有注册 `ICqrsObserver`，进程也未附加任何 `ActivityListener` 或 `MeterListener` 时，`ObservabilityBehavior` 直接走零分配透传路径。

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

### 3. 开放泛型约束与作用域对齐

- **开放泛型映射**：注册开放泛型行为（如 `typeof(LoggingBehavior<,>)`）时，行为必须声明恰好两个泛型参数并按声明顺序映射到 `IPipelineBehavior<TRequest, TResponse>`（或 `IStreamPipelineBehavior<TRequest, TResponse>`），否则抛出 `ArgumentException`。
- **取消令牌透传**：行为与处理器都必须把收到的 `cancellationToken` 原样传递给 `next(message, cancellationToken)` 及下游异步操作。
- **完整可运行样例**：`Samples/CqrsPipelineDemo/Program.cs` 展示了生成注册表、开放泛型行为与调用方作用域释放的完整配合：

<<< ../../../Samples/CqrsPipelineDemo/Program.cs#scoped-pipeline

运行样例验证端到端管道行为：

```bash
dotnet run --project Samples/CqrsPipelineDemo -c Release
```

输出 `CQRS_PIPELINE_PASS` 表示生成处理器返回了预期结果 `5`，`ScopeBehavior<,>` 在调用方作用域内执行了一次，且离开作用域时 `RequestScope` 已被正常释放。

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 生命周期与线程契约 |
| --- | --- | --- | --- |
| `ICqrsRuntime` / `ICqrsTypedRuntime` | `GFramework.Cqrs.Abstractions.Cqrs` | 分发 `SendAsync`、`PublishAsync`、`CreateStream`（及静态泛型零查表重载） | 处理器与行为无共享可变状态或正确隔离作用域时支持并发调用 |
| `AddCqrsRuntime` / `AddScopedCqrsRuntime` | `GFramework.Cqrs` | 以 Singleton 或 Scoped 注册运行时与生命周期快照 | 互斥；同一容器重复注册抛出 `InvalidOperationException` |
| `AddCqrsHandlers(ICqrsHandlerRegistry)` | `GFramework.Cqrs` | 零反射注册源码生成注册表（NativeAOT 首选） | 同一 `IServiceCollection` 下按注册表类型幂等；失败自动回滚 |
| `AddCqrsRequestHandler` / `AddCqrsNotificationHandler` / `AddCqrsStreamRequestHandler` | `GFramework.Cqrs` | 零反射的显式强类型处理器注册（支持类型或工厂委托重载） | 注册 DI 服务并预热强类型调用绑定，无反射依赖 |
| `AddCqrsPipelineBehavior` / `AddCqrsStreamPipelineBehavior` | `GFramework.Cqrs` | 注册闭合或开放泛型管道行为 | 按注册顺序由外向内执行；默认 `Transient` |
| `AddCqrsPerformanceBehavior` / `PerformanceBehaviorOptions` | `GFramework.Cqrs` / `GFramework.Cqrs.Cqrs.Behaviors` | 配置慢请求阈值、启停开关与 `OnSlowRequest` 回调 | 选项为 Singleton；`Enabled = false` 完全绕过计时 |
| `AddCqrsObservability` / `AddCqrsObserver` / `CqrsDiagnostics` | `GFramework.Cqrs` / `GFramework.Cqrs.Diagnostics` | 零外部依赖的 `ActivitySource`、`Meter` 与 `ICqrsObserver` 观测管道 | 无监听器与观察者时零分配；观察者异常会被隔离 |
| `UseSequentialContinueOnExceptionNotificationPublisher` / `UseTaskWhenAllNotificationPublisher` / `UseSequentialNotificationPublisher` | `GFramework.Cqrs.Extensions` | 选择容器唯一的 `INotificationPublisher` 策略 | 同一容器仅允许注册一个；默认顺序遇错即停 |

## 常见踩坑 {#pitfalls}

::: danger 禁止从根容器解析 `AddScopedCqrsRuntime`
开启 `ValidateScopes = true` 后，从根 `ServiceProvider` 直接解析 Scoped `ICqrsRuntime` 会抛出 `InvalidOperationException`。必须先 `CreateScope()` / `CreateAsyncScope()`，再从 `scope.ServiceProvider` 解析。
:::

::: warning 不要把 60Hz 移动或物理步进塞进 CQRS
每一帧的移动、碰撞和粒子更新属于紧耦合热循环，通过 CQRS 管道分发不仅增加不必要的开销，还让帧时序变得难以追踪。把 CQRS 留给离散业务指令、异步查询与跨子系统异步通知。
:::

::: warning 流式查询期间不要提前释放 DI 作用域
`CreateStream` 是惰性拉取的，不会预先把所有元素缓存进内存。如果在 `await foreach` 结束前释放了作用域，处理器拉取下一批数据时就会访问到已释放的 Scoped 依赖。
:::

::: warning 请求无处理器会抛错，通知无处理器是合法空操作
`SendAsync` 与 `CreateStream` 必须找到对应的处理器，否则抛出 `InvalidOperationException`；而 `PublishAsync` 在 0 个 `INotificationHandler<T>` 时会静默完成——这让可选观察者（如未安装的遥测模块）天然解耦。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"CQRS 处理器注册表生成器","description":"深入了解编译期零反射注册表与单态化 CqrsMediator 配置。","href":"/source-generators/cqrs-handler-registry-generator.html","badge":"源码生成器"},
  {"title":"写入请求（Command）","description":"组织写入指令、Unit 响应与持久化提交顺序。","href":"/core/command.html","badge":"领域建模"},
  {"title":"读取请求（Query）","description":"编写无副作用单值查询与异步流处理器。","href":"/core/query.html","badge":"领域建模"},
  {"title":"同步事件总线与轻量事件","description":"对比进程内同步广播与异步 CQRS 通知的适用边界。","href":"/core/events.html","badge":"消息通信"}
]' />
