---
title: "应用装配与生命周期"
description: "用标准 Microsoft DI 注册应用服务，并在需要时由 Architecture 协调有序启动、失败回滚与逆序关闭。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["Architecture", "IArchitecture", "IAsyncArchitectureHost", "IArchitectureModule", "ArchitectureConfiguration", "ArchitecturePhase", "AddComponent", "AddModule"]
difficulty: "beginner"
---

# 应用装配与生命周期 {#overview}

`Architecture`（`GFramework.Core.Architectures.Architecture`）是一个可选的、一次性使用的组合根基类。它拥有单个 `ServiceProvider`，并为显式注册的生命周期组件协调按序启动、宿主接线、启动失败回滚以及逆序关闭。

普通应用服务**不需要**继承任何框架基类、实现角色标记接口或持有 `Architecture` 引用。如果应用不需要多组件启停编排，直接使用标准 `ServiceCollection` 与 `BuildServiceProvider()` 即可；当多个服务需要确定性的启动顺序、异步初始化失败回滚，以及“先停止业务、再释放 DI 资源”的关闭边界时，使用 `Architecture`。

## 仅使用 Core 的控制台应用 {#core-only}

创建一个 .NET 控制台项目，直接依赖仅安装 `GeWuYou.GFramework.Core`，NuGet 会自动解析其传递依赖。将 [Core 启停示例](../../../Samples/MinimalApp/CoreOnlyLifecycle.cs) 复制到新项目，把 `Program.cs` 替换为下面一行代码，然后运行 `dotnet run`。

```bash
dotnet new console -n CoreLifecycle
cd CoreLifecycle
dotnet add package GeWuYou.GFramework.Core
```

```csharp
await MinimalApp.CoreOnlyLifecycle.RunAsync().ConfigureAwait(false);
```

<<< ../../../Samples/MinimalApp/CoreOnlyLifecycle.cs{csharp}

运行后将严格按顺序输出 `Started`、`Application work`、`Stopped` 和 `Disposed`。`Architecture` 先调用 `IDestroyable.Destroy()` 停止业务，再释放 DI 容器，由容器触发其所创建实例的 `IDisposable.Dispose()`。

对于长时间运行的宿主，关闭前应先停止接收新操作并等待在途操作结束，再在宿主退出边界等待 `DestroyAsync`。

## 注册和启动 {#registration}

重写 `ConfigureServices(IServiceCollection services)` 来声明服务描述。该阶段只允许登记服务描述符，禁止执行 I/O 或解析服务（在容器构建完成前访问 `Services` 会抛出 `InvalidOperationException`）。

在调用 `ConfigureServices` 之前，`Architecture` 会配置两项内置默认服务：

1. **日志基础设施**：如果未通过 `IArchitectureConfiguration.LoggerProperties.LoggerFactory` 传入外部工厂，`Architecture` 会注册 `AddLogging(builder => builder.AddConsole())` 并负责释放该默认工厂；如果传入了外部 `ILoggerFactory`，`Architecture` 通过 `AddSingleton` 与 `TryAddSingleton(typeof(ILogger<>), typeof(Logger<>))` 借用它，释放责任仍归原调用方。
2. **事件总线**：通过 `services.TryAddSingleton<IEventBus, EventBus>()` 注册实例级事件总线；若业务代码提前注册了自定义 `IEventBus`，则保持自定义实现。

普通服务直接使用标准 DI 扩展方法（`AddSingleton`、`AddScoped`、`AddTransient`）；需要参与启动和停止回调的单例服务使用 `AddComponent`；需要分组复用注册逻辑时使用 `AddModule(IArchitectureModule)`（仅执行描述阶段，没有独立于组件的模块生命周期）。

<<< ../../../Samples/MinimalApp/OrderArchitecture.cs

`ConfigureServices` 结束后，`Architecture` 会校验所有 `AddComponent` 绑定，并以 `new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }` 构建容器，在启动期立即暴露缺失依赖和作用域捕获错误。

## 生命周期 {#lifecycle}

`Architecture` 按确定的 `ArchitecturePhase` 阶段推进（`Created`、`Configuring`、`Initializing`、`Ready`、`Stopping`、`Stopped`、`Faulted`），并在每次切换时触发 `PhaseChanged`。`PhaseChanged` 订阅者抛出的异常会被记录并隔离，不会改变或中断生命周期结果。

```mermaid
flowchart TD
    Created["Created"] --> Configuring["Configuring: ConfigureServices() + 校验组件绑定"]
    Configuring --> Build["BuildServiceProvider (ValidateOnBuild + ValidateScopes)"]
    Build --> Initializing["Initializing: AddComponent 按 order 升序初始化"]
    Initializing --> HostAttach["宿主接线: StartHostAsync() 或 OnStarted()"]
    HostAttach --> Ready["Ready (运行中: IsReady = true)"]
    Ready --> Stopping["Stopping: OnStoppingAsync()"]
    Stopping --> ReverseStop["DestroyAsync() / Destroy() (按启动逆序停止)"]
    ReverseStop --> HostDetach["OnStoppedAsync()"]
    HostDetach --> DisposeProvider["ServiceProvider.DisposeAsync()"]
    DisposeProvider --> Stopped["Stopped"]

    Configuring -. "异常或取消" .-> Rollback["回滚: Stopping -> 逆序清理已启动组件 -> 释放 Provider"]
    Initializing -. "异常或取消" .-> Rollback
    HostAttach -. "异常或取消" .-> Rollback
    Rollback --> Faulted["Faulted"]
```

1. **启动**：等待 `InitializeAsync(cancellationToken)`（仅当宿主与全部组件都为同步时才可调用 `Initialize()`）。`Architecture` 构建一次容器，按 `order` 升序（同值按注册顺序）解析并初始化已登记组件，随后调用 `IAsyncArchitectureHost.StartHostAsync(token)`（若已实现）或 `OnStarted()`。
2. **运行**：进入 `ArchitecturePhase.Ready`（`IsReady == true`）后开放用户输入或请求处理。需要 scoped 服务时通过 `IServiceScopeFactory.CreateAsyncScope()` 创建显式作用域。并发等待就绪的调用方可以等待 `WaitUntilReadyAsync()`，它与启动操作共享同一完成、取消或失败结果。
3. **停止**：退出时等待 `DestroyAsync()`（或通过 `await using` 触发 `DisposeAsync()`，二者返回同一个幂等终端任务）。`Architecture` 进入 `Stopping`，取消并等待尚未结束的启动流程，执行 `OnStoppingAsync()`，按启动**逆序**停止已启动组件，执行 `OnStoppedAsync()`，最后释放 `ServiceProvider`。

即便某个清理阶段抛出异常，后续清理阶段仍会全部尝试执行；所有清理异常会聚合为 `AggregateException` 并将架构置为 `Faulted`。

## 所有权 {#ownership}

资源释放遵循标准 Microsoft DI 所有权约定，并明确区分业务停止与底层资源释放：

| 注册方式 | 业务停止（`IDestroyable` / `IAsyncDestroyable`） | 资源释放（`IDisposable` / `IAsyncDisposable`） |
| --- | --- | --- |
| `AddSingleton<T>()` / `AddComponent<T>()` | 由 `Architecture` 执行（仅限 `AddComponent`） | 归容器所有，由 `ServiceProvider.DisposeAsync()` 释放 |
| `AddComponent<T>(Func<IServiceProvider, T>)` | 由 `Architecture` 执行 | 归容器所有，由 `ServiceProvider.DisposeAsync()` 释放 |
| `AddComponent<T>(existingInstance)` | 由 `Architecture` 执行 | 归创建 `existingInstance` 的调用方自行释放 |
| `ArchitectureConfiguration.LoggerProperties.LoggerFactory` | 不适用 | 归传入方所有；默认控制台工厂归 `Architecture` 释放 |
| 通过 `IServiceScopeFactory` 解析的 Scoped 服务 | 不由 `Architecture` 编排 | 归调用方创建的作用域所有（`using` / `await using`） |

`Architecture.Services` 背后是一个受守卫保护的 `IKeyedServiceProvider` 代理：在 `Configuring` 阶段拒绝访问（`InvalidOperationException`），外部发起停止后拒绝新解析（`ObjectDisposedException`），但允许 `OnStoppingAsync`、组件 `DestroyAsync`/`Destroy` 与 `OnStoppedAsync` 清理回调在停止窗口内解析所需依赖。已经创建的独立作用域和缓存的 `IServiceScopeFactory` 遵循标准 DI 语义，应在销毁 `Architecture` 之前结束并释放。

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 生命周期 / 线程契约 |
| --- | --- | --- | --- |
| `Architecture` | `GFramework.Core.Architectures` | 拥有单个 `ServiceProvider` 并编排有序启停的一次性基类 | 进入 `Stopped` 或 `Faulted` 后不可重启；`DestroyAsync()` 与 `DisposeAsync()` 幂等共享结果 |
| `IArchitecture` | `GFramework.Core.Abstractions.Architectures` | 暴露 `Services`、`Initialize`、`InitializeAsync`、`WaitUntilReadyAsync`、`DestroyAsync`、`DisposeAsync` | `Services` 仅应在组合根内部访问（受 `GF_Arch_002` 保护） |
| `IAsyncArchitectureHost` | `GFramework.Core.Abstractions.Architectures` | 声明异步宿主接线入口 `ValueTask StartHostAsync(CancellationToken)` | 必须通过 `InitializeAsync()` 启动；调用同步 `Initialize()` 将抛出 `InvalidOperationException` |
| `IArchitectureModule` | `GFramework.Core.Abstractions.Architectures` | 仅用于分组描述 `IServiceCollection` 注册的模块接口 | 在 `Configuring` 阶段同步执行，没有独立运行时生命周期 |
| `ArchitectureConfiguration` | `GFramework.Core.Architectures` | 可选构造配置，用于传入 `LoggerProperties` | 仅作用于当前架构实例，不影响进程内其他实例 |
| `ArchitecturePhase` | `GFramework.Core.Abstractions.Enums` | 表示 `Created`、`Configuring`、`Initializing`、`Ready`、`Stopping`、`Stopped`、`Faulted` | 通过 `CurrentPhase` 以 `Volatile.Read` 线程安全读取 |

## 常见陷阱 {#pitfalls}

::: warning Architecture 是一次性实例
对同一个 `Architecture` 实例第二次调用 `Initialize()` 或 `InitializeAsync()` 会抛出 `InvalidOperationException`。重启宿主或运行下一个测试用例时请创建新实例。
:::

::: danger 禁止在生命周期回调内部等待 `DestroyAsync()`
在 `ConfigureServices`、组件 `Initialize`/`InitializeAsync`、`OnStarted`、`StartHostAsync` 或清理回调内部调用 `DestroyAsync()` / `DisposeAsync()` 会立即抛出 `InvalidOperationException`，以防止自死锁。应在外部宿主边界发起停止请求。
:::

::: warning 同步 `Initialize()` 不接受异步组件或异步宿主
只要任意组件实现了 `IAsyncInitializable`，或架构实现了 `IAsyncArchitectureHost`，调用同步 `Initialize()` 就会抛出 `InvalidOperationException`。默认请始终使用 `await InitializeAsync(cancellationToken)`。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"依赖注入","description":"掌握 Singleton、Scoped、Transient 生命周期以及调用方作用域管理。","href":"/core/ioc","badge":"装配"},
  {"title":"生命周期组件","description":"了解 AddComponent 重载、启动排序、服务键唯一性与同步/异步优先级。","href":"/core/lifecycle","badge":"生命周期"},
  {"title":"异步初始化","description":"处理启动期 I/O、取消令牌传递与部分初始化失败回滚。","href":"/core/async-initialization","badge":"生命周期"},
  {"title":"声明服务与节点依赖","description":"借助 GF_Arch_002 将 IArchitecture.Services 收敛在组合根内。","href":"/core/context","badge":"架构边界"}
]' />
