---
title: "应用服务（System）"
description: "通过构造注入的纯 C# 应用服务跨领域状态与显式宿主端口编排完整用户用例。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["RunUseCases", "IRunBoard", "IRunStore", "AddSingleton", "AddScoped", "AddComponent"]
difficulty: "beginner"
---

# 应用服务（System） {#overview}

在 GFramework 中，**应用服务（Application Service，游戏架构中常称为 System）** 是普通 C# 类，用于编排一组高内聚的用户操作——例如开始对局、保存检查点、结束并清理死亡存档，或应用玩家设置。

应用服务不要求继承任何框架基类或系统标记接口。只需在构造函数中声明领域模型与外部端口（如 `IRunBoard`、`IRunStore`、`IEventBus`、`ILogger<T>`），由组合根装配具体适配器，并使用标准 DI（`AddSingleton` / `AddScoped`）注册即可。仅当服务确实需要 `Initialize` / `Destroy` 启停钩子时才使用 `AddComponent`。

## 端口与适配器边界 {#ports-and-adapters}

应用服务位于调用方（界面视图、命令行、网络入口）与宿主具体适配器（Godot 场景、文件存储、音频服务）之间：

```mermaid
flowchart LR
    Caller["UI / 输入 / 宿主触发"] --> UseCase["应用服务: RunUseCases"]
    UseCase --> Model["领域模型: GameSession"]
    UseCase --> Rules["业务规则: RunRules"]
    UseCase --> BoardPort["端口: IRunBoard"]
    UseCase --> StorePort["端口: IRunStore"]
    BoardPort -. "由宿主实现" .-> GodotBoard["Godot 场景适配器"]
    StorePort -. "由宿主实现" .-> FileStore["文件持久化适配器"]
```

由于 `RunUseCases` 只依赖 `IRunBoard` 和 `IRunStore` 接口，整套业务流程可以用轻量内存替身在毫秒内完成单元测试。

## 参考示例：`RunUseCases` {#example}

`Samples/DodgeTheCreeps.Advanced.Core/Gameplay/RunUseCases.cs` 展示了完整的应用服务实践：通过构造函数接收 `GameSession`、`IRunBoard` 和 `IRunStore`；使用 `SemaphoreSlim` 串行化相互冲突的写操作（`StartAsync`、`SaveAsync`、`RetireAsync`、`LeaveAsync`）；通过世代号校验阻止排队中的陈旧操作影响新一局游戏；并实现 `IDisposable` 交由 DI 容器释放。

<<< ../../../Samples/DodgeTheCreeps.Advanced.Core/Gameplay/RunUseCases.cs

注意 `RunUseCases` 严格的副作用顺序设计：

1. **I/O 前先做业务校验**：`StartAsync` 先调用 `session.RequireStartAllowed(contentReady, restore)`，通过后才读取存档或准备场景板。
2. **落盘前先校验快照**：`SaveAsync` 先捕获 `snapshot = board.Capture()`，经 `RunRules.ValidateSnapshot(snapshot)` 校验并等待 `store.SaveAsync(...)` 成功后，才调用 `session.MarkSaved(...)`。
3. **故障安全的退役流程**：`RetireAsync` 在调用 `store.RetireAsync(...)` **之前**先执行 `session.Retire()`，这样即便磁盘删除失败，内存中也绝不允许继续已结束的对局；仅在存储确认删除后才调用 `session.MarkCheckpointDeleted()`。

## 在直接调用、事件总线与 CQRS 之间选择 {#communication-choice}

| 通信方式 | 适用场景 | 调用方是否等待结果 | 管道能力 |
| --- | --- | --- | --- |
| **直接调用应用服务**（`runUseCases.SaveAsync(ct)`） | 常规用户操作与高内聚用例的默认选择 | 是（`Task` / `ValueTask`） | 服务内部显式编写 |
| **同步事件总线**（`IEventBus.Publish`） | 同线程向零个或多个解耦观察者广播已发生的事实 | 否（同步 `void`） | 优先级与 `EventPropagation` |
| **CQRS 运行时**（`ICqrsRuntime.SendAsync`） | 需要横切管道（日志、耗时监控、校验、作用域事务）或统一命令/查询分发 | 是（`ValueTask<TResponse>`） | `IPipelineBehavior<TRequest, TResponse>` |

## 核心职责与契约 {#contracts}

| 职责 | 契约 | 说明 |
| --- | --- | --- |
| 依赖装配 | 仅使用构造注入，不注入 `IServiceProvider`（受 `GF_Arch_002` 保护） | 在组合根通过 `AddSingleton` 或 `AddScoped` 注册 |
| 并发安全 | 对互斥异步操作加串行闸门（如 `SemaphoreSlim` + 世代校验） | 防止存档、退局与死亡清理相互竞态 |
| 取消传播 | 接收并将 `CancellationToken` 透传给每个异步端口调用 | 确保界面切换或宿主退出时能及时取消在途操作 |
| 资源释放 | 若持有 `SemaphoreSlim` 等原生资源，实现 `IDisposable` / `IAsyncDisposable` | 容器创建的服务由 DI 在关闭时自动释放 |

## 常见陷阱 {#pitfalls}

::: warning 不要在外部 I/O 成功前过早提交领域状态
如果在 `await store.SaveAsync(...)` 之前就调用 `session.MarkSaved(...)`，一旦写盘失败，内存状态就会错误地认为进度已保存。除明确要求先行封禁状态的场景（如 `session.Retire()`）外，都应在端口确认成功后再更新领域模型。
:::

::: warning 避免把不相关业务塞进同一个“上帝服务”
按领域边界拆分服务（例如 `RunUseCases` 专注单局玩法生命周期，另建设置服务负责 `DodgePreferences`），让每个应用服务只围绕一个清晰的状态边界工作。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"领域状态（Model）","description":"查看 GameSession 如何在无 I/O 与引擎依赖下守住业务不变量。","href":"/core/model","badge":"领域建模"},
  {"title":"业务规则（Rule）","description":"把快照校验与可替换公式保持为纯 C# 确定性规则。","href":"/core/rule","badge":"领域建模"},
  {"title":"写入请求（Command）","description":"在需要共享横切管道时将写入用例包装为 CQRS IRequest 处理器。","href":"/core/command","badge":"消息通信"},
  {"title":"同步事件总线","description":"在应用服务提交状态后向独立观察者广播事实通知。","href":"/core/events","badge":"消息通信"}
]' />
