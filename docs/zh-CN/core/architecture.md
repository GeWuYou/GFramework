---
title: "应用装配与生命周期"
description: "用标准 Microsoft DI 搭建游戏组合根，借助 Architecture 编排 AddComponent 有序启停、失败回滚、显式日志装配与 NativeAOT 兼容边界。"
doc_type: "manual"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["Architecture", "IArchitecture", "IAsyncArchitectureHost", "IArchitectureModule", "ArchitectureConfiguration", "ArchitecturePhase", "AddComponent", "AddModule"]
difficulty: "beginner"
---

# 应用装配与生命周期 {#overview}

做游戏做到中后期，最容易失控的往往不是单个算法，而是**启动与退出顺序**：音频管理器还没加载完配置文件，主菜单就发出了播放请求；切回标题界面或重开一局时，旧对局里的服务没按正确顺序停下来，残留的定时器和事件回调还在后台往已经销毁的对象里写状态。

`Architecture`（`GFramework.Core.Architectures.Architecture`）就是为了把这层“开机—运行—关机”的秩序收敛到**唯一的组合根**里。它在内部拥有单个标准 `ServiceProvider`，帮你把显式登记的生命周期组件按确定顺序启动，在任意一步失败或取消时自动回滚清理，并在退出时严格按“先停业务、再释资源”的逆序收尾。

## 何时使用与何时不用 {#when-to-use}

`Architecture` 是可选的。普通业务类**不需要**继承任何框架基类，也**不需要**持有 `Architecture` 引用——只要通过标准构造函数注入依赖就能正常协作。

- **适合使用 `Architecture` 的场景**：
  - 你的游戏或独立宿主有多个有状态子系统（存档、音频、状态机、ECS 运行时、网络会话），它们必须按明确顺序异步初始化、在启动失败时干净回滚，并在退出时按逆序停机。
  - 你想让同一套玩法服务同时跑在 Godot 宿主、无头专用服务器和 NUnit 集成测试里，只在组合根切换引擎适配与日志提供程序。
- **不适合使用 `Architecture` 的场景**：
  - 只有两三个脚本的 Game Jam 原型或极简工具——直接 `new` 对象或用原生 `ServiceCollection` + `BuildServiceProvider()` 更轻快。
  - 纯规则库或无头数值模拟模块（例如战斗公式、寻路、属性计算）——直接保持普通 C# 类与静态/实例函数，不要把领域代码绑到容器上。

## 仅使用 Core 的控制台应用 {#core-only}

即使不装 Godot，只安装 `GeWuYou.GFramework.Core` 也能跑起完整的确定性生命周期。新建一个控制台项目体验最小启停闭环：

```bash
dotnet new console -n CoreLifecycle
cd CoreLifecycle
dotnet add package GeWuYou.GFramework.Core
```

如果你的独立控制台应用需要把日志输出到终端，从 **v4.0** 起请同时显式安装控制台日志包：

```bash
dotnet add package Microsoft.Extensions.Logging.Console
```

::: info v4.0 变更：独立应用需显式注册控制台日志
v4.0 起，`GeWuYou.GFramework.Core` 不再默认携带 `Microsoft.Extensions.Logging.Console`，也不再在后台静默调用 `AddConsole()`。`Architecture` 只注册标准的 `AddLogging()` 抽象基础设施：
- **独立控制台 / Worker 宿主**：自行安装 `Microsoft.Extensions.Logging.Console`，并在 `ConfigureServices` 中调用 `services.AddLogging(builder => builder.AddSimpleConsole())`（或 `AddConsole()`）。
- **Godot 宿主**：按引擎接入方式注册 `GodotLoggerProvider`，不再多拉一份用不上的控制台日志依赖。
- **外部共享日志工厂**：也可通过 `ArchitectureConfiguration.LoggerProperties.LoggerFactory` 直接传入你已建好的 `ILoggerFactory`。
:::

将 `Samples/MinimalApp/CoreOnlyLifecycle.cs` 放入项目并在 `Program.cs` 中执行 `await MinimalApp.CoreOnlyLifecycle.RunAsync().ConfigureAwait(false);`，即可看到严格的启停顺序：

<<< ../../../Samples/MinimalApp/CoreOnlyLifecycle.cs{csharp}

运行输出会严格按 `Started` → `Application work` → `Stopped` → `Disposed` 排列：`Architecture` 会先调用 `IDestroyable.Destroy()` 让业务安全停下来，最后再释放 DI 容器去触发 `IDisposable.Dispose()`。

在真实游戏里，你通常会把响应式状态、事件总线、输入缓冲和状态机装配到同一个组合根中。下面是 `Samples/MinimalGameLoop/GameArchitecture.cs` 的完整写法：

<<< ../../../Samples/MinimalGameLoop/GameArchitecture.cs#game-architecture{csharp}

## 注册与启动 {#registration}

重写 `ConfigureServices(IServiceCollection services)` 声明所有服务。请牢记这一条铁律：**配置阶段只“写清单”，不“干活”**——不要在这里执行文件 I/O，也不要试图提前访问 `Services`（容器构建前读取 `Services` 会立刻抛出 `InvalidOperationException`）。

在你自己的 `ConfigureServices` 执行之前，`Architecture` 会先准备好两项内置基础能力：

1. **标准日志抽象**：若未通过 `ArchitectureConfiguration.LoggerProperties.LoggerFactory` 传入外部工厂，`Architecture` 会调用 `services.AddLogging()` 注册标准日志基础设施；若传入了外部 `ILoggerFactory`，则借用该实例并补充 `ILogger<>` 映射（释放责任仍归原调用方）。
2. **实例级事件总线**：通过 `services.TryAddSingleton<IEventBus, EventBus>()` 提供默认事件总线；如果你提前注册了自己的 `IEventBus`，框架会保留你的实现。

注册服务时，按职责区分三种常见写法：

- **普通服务**：直接用标准 DI 扩展方法 `AddSingleton`、`AddScoped`、`AddTransient`。例如 `PlayerState`、`CombatService`、`InputBuffer` 这类被动服务，保持 `AddSingleton` 即可。
- **生命周期组件**：只有需要在启动时按序初始化、在关闭时按逆序停止的组件（例如 `StateMachine`、存档协调器、网络会话宿主），才用 `AddComponent<T>(order: ...)` 注册。
- **注册分组模块**：当组合根越来越长，可以把一组相关的服务注册抽进 `IArchitectureModule`，在 `ConfigureServices` 中通过 `services.AddModule(...)` 复用。模块只在配置阶段执行一次，没有独立于组件的运行时生命周期。

`ConfigureServices` 返回后，`Architecture` 会校验所有 `AddComponent` 绑定，并以 `new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }` 一次性构建容器——缺失依赖和作用域捕获错误在启动瞬间就会暴露，不会藏到玩家玩到第三关才炸。

## 生命周期 {#lifecycle}

`Architecture` 沿着确定的 `ArchitecturePhase` 推进：`Created` → `Configuring` → `Initializing` → `Ready` → `Stopping` → `Stopped`（任意启动或清理故障则进入 `Faulted`）。每次状态切换都会触发 `PhaseChanged`，订阅者抛出的异常会被记录并隔离，不会反过来破坏生命周期状态机。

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

1. **启动（`InitializeAsync`）**：默认始终使用 `await app.InitializeAsync(cancellationToken)`（仅当宿主与所有组件全是纯同步时才可调用 `Initialize()`）。容器构建完成后，所有 `AddComponent` 参与者按 `order` 升序（同值按注册顺序）解析并执行 `IAsyncInitializable.InitializeAsync` 或 `IInitializable.Initialize`；全部就绪后再回调 `IAsyncArchitectureHost.StartHostAsync(token)` 或 `OnStarted()`。
2. **运行（`Ready`）**：进入 `ArchitecturePhase.Ready`（`IsReady == true`）后开放输入与游戏循环。多个启动协程需要等待初始化完成时，可共同等待 `WaitUntilReadyAsync()`，它与 `InitializeAsync` 共享同一完成、取消或异常结果。
3. **关闭（`DestroyAsync` / `DisposeAsync`）**：退出时等待 `DestroyAsync()` 或通过 `await using` 触发 `DisposeAsync()`（两者返回同一个幂等终端任务）。流程依次为：取消并等待尚未结束的启动 → 执行 `OnStoppingAsync()` → 按启动**逆序**停止已启动组件 → 执行 `OnStoppedAsync()` → 释放 `ServiceProvider`。

即便某个清理步骤抛出异常，后续清理步骤依然会全部尝试执行；所有清理异常会汇总为 `AggregateException`，并把架构置为 `Faulted`。

## 所有权 {#ownership}

明确“谁负责停业务、谁负责 `Dispose`”，能避免绝大多数退出期双重释放或资源泄漏：

| 注册方式 | 业务停止（`IDestroyable` / `IAsyncDestroyable`） | 资源释放（`IDisposable` / `IAsyncDisposable`） |
| --- | --- | --- |
| `AddSingleton<T>()` | 不适用 | 归 DI 容器所有，由 `ServiceProvider.DisposeAsync()` 释放 |
| `AddComponent<T>()` / `AddComponent<T>(factory)` | 由 `Architecture` 按逆序执行 | 归 DI 容器所有，由 `ServiceProvider.DisposeAsync()` 释放 |
| `AddComponent<T>(existingInstance)` | 由 `Architecture` 按逆序执行 | 归创建 `existingInstance` 的调用方自行释放 |
| `ArchitectureConfiguration.LoggerProperties.LoggerFactory` | 不适用 | 归外部传入方所有；默认由 `AddLogging()` 创建的日志工厂归 DI 容器释放 |
| 通过 `IServiceScopeFactory` 解析的 Scoped 服务 | 不由 `Architecture` 编排 | 归调用方创建的作用域所有（`using` / `await using`） |

`Architecture.Services` 背后是一个受守卫保护的 `IKeyedServiceProvider` 代理：配置阶段拒绝解析（`InvalidOperationException`），外部停机后拒绝新解析（`ObjectDisposedException`），仅在停止清理窗口（`OnStoppingAsync`、组件 `Destroy*`、`OnStoppedAsync`）内放行清理所需的依赖解析。

## NativeAOT 与裁剪就绪 {#aot}

`GeWuYou.GFramework.Core` 已开启 `<IsAotCompatible>true</IsAotCompatible>`。`Architecture` 本身不执行任何程序集扫描或反射服务发现——所有普通服务和 `AddComponent<T>` 注册都基于显式泛型类型与构造函数注入，可直接与 .NET NativeAOT、IL 裁剪以及源生成的 CQRS/JSON 序列化器配合使用。

::: tip 保持组合根 AOT 友好
在 `ConfigureServices` 中坚持显式注册每个服务与组件，搭配源生成的 `AddCqrsHandlers(...)` 与 `JsonSerializerContext`，不要在启动期手写 `Assembly.GetTypes()` 反射扫包，你的游戏核心就能零警告通过 NativeAOT 发布。
:::

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 生命周期 / 线程契约 |
| --- | --- | --- | --- |
| `Architecture` | `GFramework.Core.Architectures` | 拥有单个 `ServiceProvider` 并编排有序启停的一次性组合根基类 | 进入 `Stopped` 或 `Faulted` 后不可重启；`DestroyAsync()` 与 `DisposeAsync()` 幂等共享结果 |
| `IArchitecture` | `GFramework.Core.Abstractions.Architectures` | 暴露 `Services`、`Initialize`、`InitializeAsync`、`WaitUntilReadyAsync`、`DestroyAsync`、`DisposeAsync` | `Services` 仅应在组合根内部访问（受 `GF_Arch_002` 保护） |
| `IAsyncArchitectureHost` | `GFramework.Core.Abstractions.Architectures` | 声明异步宿主接线入口 `ValueTask StartHostAsync(CancellationToken)` | 必须通过 `InitializeAsync()` 启动；调用同步 `Initialize()` 将抛出 `InvalidOperationException` |
| `IArchitectureModule` | `GFramework.Core.Abstractions.Architectures` | 用于分组复用 `IServiceCollection` 描述的模块接口 | 仅在 `Configuring` 阶段同步执行，没有独立运行时生命周期 |
| `ArchitectureConfiguration` | `GFramework.Core.Architectures` | 可选构造配置，用于传入外部 `LoggerProperties.LoggerFactory` | 仅作用于当前架构实例，不影响进程内其他实例 |
| `ArchitecturePhase` | `GFramework.Core.Abstractions.Enums` | 表示 `Created`、`Configuring`、`Initializing`、`Ready`、`Stopping`、`Stopped`、`Faulted` | 通过 `CurrentPhase` 以 `Volatile.Read` 线程安全读取 |

## 常见踩坑 {#pitfalls}

::: warning 独立控制台应用升级 v4.0 后看不到日志或编译报 `AddSimpleConsole` 缺失
v4.0 从 `GeWuYou.GFramework.Core` 移除了 `Microsoft.Extensions.Logging.Console` 传递依赖。独立控制台宿主请显式安装 `Microsoft.Extensions.Logging.Console`，并在 `ConfigureServices` 中添加 `services.AddLogging(builder => builder.AddSimpleConsole());`。
:::

::: warning `Architecture` 是一次性实例，不能重复启动
对同一个 `Architecture` 第二次调用 `Initialize()` 或 `InitializeAsync()` 会抛出 `InvalidOperationException`。重开新局、重载存档或运行下一条测试用例时，请直接构造新的 `Architecture` 实例。
:::

::: danger 禁止在生命周期回调内部等待 `DestroyAsync()`
在 `ConfigureServices`、组件 `Initialize`/`InitializeAsync`、`OnStarted`、`StartHostAsync` 或清理回调内部调用 `DestroyAsync()` / `DisposeAsync()` 会立即抛出 `InvalidOperationException` 以防止自死锁。停止请求必须从外部宿主边界发起。
:::

::: warning 同步 `Initialize()` 不接受异步组件或异步宿主
只要任意已登记组件实现了 `IAsyncInitializable`，或架构本身实现了 `IAsyncArchitectureHost`，调用同步 `Initialize()` 就会抛出 `InvalidOperationException`。除非明确需要同步宿主，默认一律使用 `await InitializeAsync(cancellationToken)`。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"依赖注入","description":"掌握 Singleton、Scoped、Transient 生命周期以及调用方作用域管理。","href":"/core/ioc.html","badge":"装配"},
  {"title":"生命周期组件","description":"了解 AddComponent 重载、启动排序、服务键唯一性与同步/异步优先级。","href":"/core/lifecycle.html","badge":"生命周期"},
  {"title":"异步初始化","description":"处理启动期 I/O、取消令牌传递与部分初始化失败回滚。","href":"/core/async-initialization.html","badge":"生命周期"},
  {"title":"声明服务与节点依赖","description":"借助 GF_Arch_002 将 IArchitecture.Services 收敛在组合根内。","href":"/core/context.html","badge":"架构边界"}
]' />
