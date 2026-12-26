---
title: "Core"
description: "组合引擎无关的生命周期、依赖注入、领域建模、消息通信、状态流程与运行时基础设施，适用于各类 .NET 应用与游戏。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Cqrs.Abstractions"]
host: "any-dotnet"
key_apis: ["Architecture", "IServiceCollection", "AddComponent", "IEventBus", "ICqrsRuntime", "IAsyncInitializable", "IResourceManager"]
difficulty: "beginner"
---

# Core {#overview}

`GeWuYou.GFramework.Core` 为 .NET 8、.NET 9 和 .NET 10 应用与游戏提供引擎无关的基础设施（`net8.0;net9.0;net10.0`）。它直接构建在标准 `Microsoft.Extensions.DependencyInjection` 和 `Microsoft.Extensions.Logging` 之上，不要求业务类继承框架基类，也不依赖进程级全局单例，可按需逐步引入。

## 适用场景 {#when-to-use}

当你需要把游戏核心玩法逻辑或应用服务保持为纯 C# 代码，与 Godot 或具体界面框架彻底解耦时，选择 `GeWuYou.GFramework.Core`。

| 需求 | 推荐安装包 | 说明 |
| --- | --- | --- |
| 生命周期、事件、状态、协程、对象池、资源租约、本地化 | `GeWuYou.GFramework.Core` | 自动传递引入 `GeWuYou.GFramework.Core.Abstractions` |
| 仅声明领域契约（共享库、接口、DTO） | `GeWuYou.GFramework.Core.Abstractions` | 最小依赖面，不含运行时实现 |
| 请求/响应、通知与异步流管道 | `GeWuYou.GFramework.Cqrs` | 可在标准 `IServiceCollection` 上独立使用，也可接入 `Architecture` |
| 编译期 CQRS 处理器注册 | `GeWuYou.GFramework.Cqrs.SourceGenerators` | 消除冷启动反射扫描 |
| 编译期架构与生命周期规则检查 | `GeWuYou.GFramework.Analyzers` | 纯构建期 Roslyn 分析器（`GF_Arch_*`、`GF_Life_*`、`GF_Size_*`） |

## 安装 {#installation}

在宿主或应用项目中安装 `GeWuYou.GFramework.Core`：

```bash
dotnet add package GeWuYou.GFramework.Core
```

如果需要使用 CQRS 请求、通知或流式管道，额外安装：

```bash
dotnet add package GeWuYou.GFramework.Cqrs
```

## 核心能力地图 {#architecture-map}

Core 划分为五个相互协作的子领域，从宿主装配逐层下沉到纯工具能力：

```mermaid
flowchart TD
    Host["宿主组合根 (Console / Worker / Godot)"] --> Comp["1. 应用装配与生命周期"]
    Comp --> Domain["2. 领域建模与消息通信"]
    Domain --> State["3. 状态与流程控制"]
    Domain --> Infra["4. 资源与运行基础设施"]
    State --> Util["5. 函数式与通用工具"]
    Infra --> Util
```

## 专题导航 {#feature-guides}

### 1. 应用装配与生命周期

通过标准 Microsoft DI 装配依赖，仅在服务确实需要启动顺序和业务停止时引入生命周期协调。

| 主题 | 指南 | 核心 API |
| --- | --- | --- |
| 宿主装配与阶段编排 | [应用装配与生命周期](./architecture.md) | `Architecture`、`IArchitecture`、`IAsyncArchitectureHost`、`AddModule` |
| 标准 DI 生命周期、作用域与键值服务 | [依赖注入](./ioc.md) | `IServiceCollection`、`IServiceScopeFactory`、`IKeyedServiceProvider` |
| 按序启动与逆序停止契约 | [生命周期组件](./lifecycle.md) | `AddComponent`、`IInitializable`、`IDestroyable`、`ILifecycle` |
| 启动期 I/O、取消与部分失败回滚 | [异步初始化](./async-initialization.md) | `IAsyncInitializable`、`IAsyncDestroyable`、`IAsyncLifecycle` |
| 构造注入与组合根边界约束 | [声明服务与节点依赖](./context.md) | `IArchitecture.Services`、`GF_Arch_002` |

### 2. 领域建模与消息通信

用普通 C# 类型承载领域状态与不变量，用构造注入的服务编排完整用例，并按调用语义在同步事件与异步 CQRS 管道间做选择。

| 主题 | 指南 | 核心 API |
| --- | --- | --- |
| 领域状态与不变量 | [领域状态（Model）](./model.md) | 纯 C# 模型、脱离引擎的快照 |
| 跨端口编排用户操作 | [应用服务（System）](./system.md) | 构造注入服务、显式端口接口 |
| 纯函数校验与可替换策略 | [业务规则（Rule）](./rule.md) | 纯静态规则辅助类、小型策略接口 |
| 状态变更操作与写入处理器 | [写入请求（Command）](./command.md) | `IRequest<TResponse>`、`Unit`、`IRequestHandler<TRequest, TResponse>` |
| 无副作用查询投影与异步流 | [读取请求（Query）](./query.md) | `IRequest<TResponse>`、`IStreamRequest<TResponse>` |
| 请求、通知与流式管道运行时 | [CQRS 请求、通知与流](./cqrs.md) | `ICqrsRuntime`、`IPipelineBehavior<TRequest, TResponse>`、`INotificationPublisher` |
| 进程内同步发布/订阅通道 | [同步事件总线](./events.md) | `IEventBus`、`EventBus`、`SubscriptionScope`、`EventPropagation` |

### 3. 状态与流程控制

响应式观察状态变化、驱动可预测的状态迁移，以及推进基于时间步长的游戏流程。

| 主题 | 指南 | 核心 API |
| --- | --- | --- |
| 可观察标量与集合属性 | [可绑定属性](./property.md) | `IBindableProperty<T>`、`IReadonlyBindableProperty<T>` |
| 单向数据流集中状态容器 | [集中状态管理](./state-management.md) | `IStore<TState>`、`IReadonlyStore<TState>`、`IReducer<TState, TAction>` |
| 显式同步与异步状态迁移 | [异步状态机](./state-machine.md) | `IStateMachine`、`IState`、`IAsyncState` |
| 确定性步进协程调度 | [协程调度](./coroutine.md) | `ITimeSource`、`IYieldInstruction`、`CoroutinePriority` |
| 分层玩法与界面暂停栈 | [暂停请求栈](./pause.md) | `IPauseStackManager`、`IPauseHandler`、`PauseToken` |

### 4. 资源与运行基础设施

管理资源引用计数租约、对象池复用、本地化文本、结构化日志、应用配置与宿主环境。

| 主题 | 指南 | 核心 API |
| --- | --- | --- |
| 引用计数资源租约 | [资源租约管理](./resource.md) | `IResourceManager`、`IResourceHandle<T>`、`IResourceLoader<T>` |
| 可复用对象生命周期池 | [对象池](./pool.md) | `IObjectPoolSystem`、`IPoolableObject` |
| 多表格式化文本本地化 | [游戏文本本地化](./localization.md) | `ILocalizationService`、`ITableLocalizationService`、`ILocalizationTable` |
| 标准结构化日志接入 | [应用日志](./logging.md) | `ILogger<T>`、`ILoggerFactory`、`LoggerProperties` |
| 运行时帧性能监控与诊断包导出 | [运行时性能监控与诊断包导出](./runtime-performance.md) | `IRuntimePerformanceMonitor`、`DiagnosticSessionJournal`、`ZipDiagnosticBundleWriter`、`GodotDiagnosticsCoordinator` |
| 应用配置加载 | [应用配置](./configuration.md) | 配置工具 |
| 宿主与运行环境信息 | [宿主环境](./environment.md) | 环境工具 |

### 5. 函数式与通用工具

用显式值类型表达缺失与预期失败，并复用经过验证的集合、守卫、时钟与数值格式化辅助能力。

| 主题 | 指南 | 核心 API |
| --- | --- | --- |
| 显式空值与错误结果建模 | [Option 与 Result](./functional.md) | `Option<T>`、`Result`、`Result<T>`、`ResultError` |
| 集合、参数守卫、Span 与异步扩展 | [通用扩展方法](./extensions.md) | Guard、集合、异步与 Span 扩展 |
| 固定时间步时钟与数值显示 | [通用工具与时钟](./utility.md) | `FixedTimestepClock`、`SystemTimeProvider`、`NumericDisplayFormatter` |

## 设计边界与建议 {#guidance}

::: tip 保持领域程序集轻量
纯领域类库建议只引用 `GeWuYou.GFramework.Core.Abstractions`（甚至不引用任何框架包），仅在宿主组合根引用 `GeWuYou.GFramework.Core`。这样领域对象可以直接通过 `new` 进行快速单元测试，无需启动容器或游戏引擎。
:::

::: info 按需引入，无强制绑定
使用 `EventBus`、`ICqrsRuntime`、`BindableProperty` 或 `Result<T>` 并不强制要求继承 `Architecture`。Core 中的各项基础设施既可独立实例化，也可直接注册到任意标准 `IServiceCollection` 中。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"应用装配与生命周期","description":"构建仅依赖 Core 的控制台宿主，掌握 Architecture 的有序启动与确定性关闭。","href":"/core/architecture","badge":"从此开始"},
  {"title":"依赖注入","description":"使用标准 Microsoft DI 选择 Singleton、Scoped 与 Transient 生命周期。","href":"/core/ioc","badge":"装配"},
  {"title":"同步事件总线","description":"发布按优先级排序的进程内通知，并安全管理订阅释放。","href":"/core/events","badge":"消息通信"},
  {"title":"CQRS 运行时","description":"结合源码生成器注册表组装请求、通知与异步流管道。","href":"/core/cqrs","badge":"消息通信"}
]' />
