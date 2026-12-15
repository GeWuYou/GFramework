---
title: "Core 接口契约"
description: "GeWuYou.GFramework.Core.Abstractions 命名空间与引擎无关运行时契约速查。"
packages:
  - "GeWuYou.GFramework.Core.Abstractions"
host: "any-dotnet-netstandard21"
key_apis:
  - "IArchitecture"
  - "IArchitectureModule"
  - "IInitializable"
  - "IAsyncInitializable"
  - "IEventBus"
  - "IResourceManager"
  - "IStore<TState>"
  - "ITimeProvider"
difficulty: "intermediate"
---

# Core 接口 {#overview}

`GeWuYou.GFramework.Core.Abstractions`（`netstandard2.1`）定义了由 `GeWuYou.GFramework.Core` 实现的引擎无关契约。当共享领域库、自定义宿主适配器或单元测试替身只需面向接口编程而不需要具体运行时实现时，可直接引用此包。

```bash
dotnet add package GeWuYou.GFramework.Core.Abstractions
```

**包依赖**：`Microsoft.Extensions.DependencyInjection.Abstractions` 与 `Microsoft.Extensions.Logging.Abstractions`。

## 命名空间与接口地图 {#namespace-map}

| 命名空间（`GFramework.Core.Abstractions.*`） | 核心公开契约 | 典型使用方 |
| --- | --- | --- |
| `.Architectures` | `IArchitecture`、`IArchitectureModule`、`IArchitectureConfiguration`、`IAsyncArchitectureHost`、`ArchitecturePhaseChangedEventArgs` | 组合根、可复用功能模块、宿主桥接层 |
| `.Lifecycle` | `IInitializable`、`IDestroyable`、`ILifecycle`、`IAsyncInitializable`、`IAsyncDestroyable`、`IAsyncLifecycle` | 带初始化/销毁钩子的领域服务、Model 与 System |
| `.Events` | `IEventBus`、`IEvent`、`EventContext<T>`、`EventPropagation`、`IEventFilter<T>`、`IEventStatistics` | 同步解耦的发布/订阅通信 |
| `.Property` | `IBindableProperty<T>`、`IReadonlyBindableProperty<T>` | 面向 UI 或表现层暴露的可观测响应式状态 |
| `.State` | `IState`、`IAsyncState`、`IStateMachine` | 高层应用状态与玩法模式切换 |
| `.StateManagement` | `IStore<TState>`、`IReadonlyStore<TState>`、`IReducer<TState, TAction>`、`IStoreMiddleware<TState>`、`IStateSelector<TState, TResult>`、`IStoreBuilder<TState>` | 支持选择器与中间件的 Redux 风格不可变共享状态 |
| `.Coroutine` | `IYieldInstruction`、`ITimeSource`、`ICoroutineCancellationSource`、`ICoroutineStatistics`、`CoroutineExecutionStage`、`CoroutineFailurePolicy`、`CoroutinePriority` | 独立于引擎计时器的帧驱动协作式协程 |
| `.Pause` | `IPauseStackManager`、`IPauseHandler`、`PauseGroup`、`PauseToken`、`PauseStateChangedEventArgs` | 按模拟/音频/UI 分组隔离的嵌套暂停栈 |
| `.Resource` | `IResourceManager`、`IResourceHandle<T>`、`IResourceLoader<T>`、`IResourceReleaseStrategy` | 引用计数资源租约与自定义资产加载器 |
| `.Pool` | `IObjectPoolSystem<TKey, TValue>`、`IPoolableObject`、`PoolStatistics` | 对象池与可复用玩法对象 |
| `.Localization` | `ILocalizationService`、`ITableLocalizationService`、`LocaleChangedEventArgs`、`ILocalizationTable`、`ILocalizationString`、`ILocalizationFormatter`、`LocalizedMessage`、`LocalizedMessageArg` | 引擎无关的统一本地化契约与结构化参数 |
| `.Logging` | `ILogAppender`、`ILogFormatter`、`ILogFilter`、`LogEntry` | 自定义日志输出目标（例如 Godot 控制台输出器） |
| `.Storage` | `IStorage` | 基础键值/路径持久化抽象 |
| `.Serializer` | `ISerializer`、`IRuntimeTypeSerializer` | 可插拔序列化格式契约 |
| `.Time` | `ITimeProvider` | 确定性虚拟时钟与测试时钟 |
| `.Concurrency` | `IAsyncKeyLockManager`、`IAsyncLockHandle`、`LockInfo`、`LockStatistics` | 按键隔离的异步互斥锁（例如按存档槽位加锁） |
| `.Bases`、`.Registries`、`.Versioning` | `IPrioritized`、`PriorityGroup`、`IHasKey<TKey>`、`IRegistry<TKey, TValue>`、`IVersioned` | 优先级排序、键控注册表与数据版本标记 |
| `.Utility.Numeric` | `INumericDisplayFormatter`、`INumericFormatRule`、`NumericFormatOptions`、`NumericDisplayStyle` | 紧凑/本地化数值展示格式化 |

## 契约设计约定 {#conventions}

- **优先暴露只读视图**：跨模块边界尽量暴露 `IReadonlyBindableProperty<T>` 或 `IReadonlyStore<TState>`，把状态写入权限收敛在归属系统内部。
- **显式释放所有权**：`IResourceHandle<T>`、`IAsyncLockHandle` 以及 `IEventBus.Subscribe(...)` / `IPauseStackManager.PauseScope(...)` 返回的 `IDisposable` 句柄必须妥善持有并释放（由 `GF_Life_001` 与 `GF_Life_002` 静态检查）。
- **不传递 CQRS 契约**：CQRS 接口独立位于 `GeWuYou.GFramework.Cqrs.Abstractions`（`GFramework.Cqrs.Abstractions.Cqrs`），确保 `Core.Abstractions` 保持精简。

## 相关文档 {#related}

- [Core 概览](../core/index.md)
- [抽象契约概览](./index.md)
- [CQRS 请求、通知与流](../core/cqrs.md)
