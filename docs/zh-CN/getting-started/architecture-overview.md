---
title: "架构与核心概念"
description: "理解 GFramework 的设计原则、四层包依赖、不同角色的学习路线以及消息、存档与宿主的核心选型矩阵。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Networking.Steam"]
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis: ["Architecture", "AddComponent", "IAsyncArchitectureHost", "GodotGameHost", "IEventBus", "ICqrsRuntime", "BindableProperty", "Store", "VersionedDocumentStore", "SaveCatalogStore", "GuardedSaveWorkflow"]
difficulty: "beginner"
---

# 架构与核心概念 {#overview}

游戏代码库在迭代中常面临全局单例扩散、领域逻辑与引擎强耦合、初始化顺序隐式失控以及订阅或原生节点泄漏等问题。GFramework 将**纯 C# 玩法规则**、**标准 DI 组合根**、**游戏基础设施**与**引擎/网络宿主适配器**拆分为严格单向依赖的 NuGet 包，让每个边界清晰可测。

## 设计原则 {#principles}

| 原则 | 工程落点 |
| --- | --- |
| **显式组合根** | 普通业务类采用标准构造函数注入，不强制继承框架基类、也不引入全局服务定位器。容器访问（`IServiceCollection` / `Architecture.Services`）严格限制在组合根（`Architecture`、`IArchitectureModule`、`IAsyncArchitectureHost` 或宿主接线处）。 |
| **引擎无关核心** | `Core`、`Cqrs`、`Game`、`Networking`、`Networking.Steam`、`Ecs.Arch` 与 `Gameplay.*` 均零引用 Godot。你可以在普通 `dotnet test` 中直接运行并验证玩法规则、配置、存档与联机逻辑。 |
| **零反射 / AOT 友好路径** | 启动与高频路径依赖标准 DI 注册、Roslyn 源码生成器（`*.SourceGenerators`）和零反射 JSON 编解码，避免隐式程序集扫描。动态反射仅保留在调用方显式选择的边界（如代码模组激活、Harmony 桥接、显式扫描）。 |
| **确定性所有权与释放** | `Architecture` 启动为一次性操作；`AddComponent<T>(order)` 按 `order` 升序启动生命周期组件，按实际启动的逆序停止（包含启动中途失败的组件）。`DestroyAsync()` 与 `DisposeAsync()` 共享同一次幂等结果，且业务停止始终早于 DI 容器释放。 |
| **宿主线程亲和纪律** | Godot 等有主线程约束的宿主通过 `IGameDispatcher` / `SynchronizationContext` 将场景树与 `Control` 访问派发回拥有线程。DI 解析安全不等于引擎原生线程安全。 |

## 四层包依赖图 {#layers}

GFramework 划分为四个运行时层级与仅进入消费项目的编译期工具层。依赖严格自上而下单向流动——运行时、契约与聚合包绝不引用源码生成器或分析器。

```mermaid
flowchart TB
    subgraph L5["编译期工具层（仅安装在消费项目 - netstandard2.0）"]
        SG["*.SourceGenerators (Core / Cqrs / Game / Godot)"]
        AZ["GeWuYou.GFramework.Analyzers (GF_* 静态规则)"]
    end

    subgraph L4["第 4 层：宿主、ECS 与传输适配层"]
        Godot["GFramework.Godot (net10.0)"]
        GodotNet["GFramework.Godot.Networking (net10.0)"]
        Steam["GFramework.Networking.Steam (net8/9/10)"]
        Arch["GFramework.Ecs.Arch (net8/9/10)"]
    end

    subgraph L3["第 3 层：游戏业务系统与独立规则层"]
        Game["GFramework.Game (net8/9/10)"]
        Harmony["GFramework.Game.Harmony (net8/9/10)"]
        Net["GFramework.Networking (net8/9/10)"]
        Gameplay["Gameplay.Stats / Timing / Grid / Common (net8/9/10)"]
    end

    subgraph L2["第 2 层：核心基座与消息管道层"]
        Core["GFramework.Core (net8/9/10)"]
        Cqrs["GFramework.Cqrs (net8/9/10)"]
    end

    subgraph L1["第 1 层：稳定契约层 (netstandard2.1)"]
        CoreAbs["Core.Abstractions"]
        CqrsAbs["Cqrs.Abstractions"]
        GameAbs["Game.Abstractions"]
        ArchAbs["Ecs.Arch.Abstractions"]
        NetAbs["Networking.Abstractions"]
    end

    Godot --> Game
    Godot --> GameAbs
    GodotNet --> NetAbs
    Steam --> NetAbs
    Arch --> Core
    Arch --> ArchAbs
    Game --> Core
    Game --> GameAbs
    Harmony --> Game
    Net --> NetAbs
    Core --> Gameplay
    Core --> CoreAbs
    Cqrs --> CqrsAbs
    Cqrs --> CoreAbs
    GameAbs --> CoreAbs
    ArchAbs --> CoreAbs
    NetAbs --> CoreAbs
```

::: info `GFramework.Core` 对 `Gameplay.Timing` 的依赖原因
`GFramework.Core` 通过类型转发保持对既有时钟类型的兼容性；而 `Gameplay.Timing`、`Gameplay.Stats`、`Gameplay.Grid` 与 `Gameplay.Common` 本身均无 Core、DI 容器或引擎依赖，均可单独引用。
:::

## 生命周期与所有权时序 {#lifecycle}

`Architecture` 拥有唯一的 `IServiceProvider`，且仅对显式通过 `AddComponent<T>(order)` 登记的组件执行生命周期启停。使用标准 `AddSingleton`、`AddScoped` 或 `AddTransient` 注册的普通服务不会被自动启动。

```mermaid
sequenceDiagram
    participant Host as "应用入口 / GodotGameHost"
    participant Arch as "Architecture (组合根)"
    participant DI as "IServiceProvider (架构拥有)"
    participant Comp as "AddComponent<T> 生命周期组件"

    Host->>Arch: "InitializeAsync(ct)"
    Arch->>Arch: "ConfigureServices(IServiceCollection)"
    Arch->>Arch: "ValidateComponentRegistrations()"
    Arch->>DI: "BuildServiceProvider(ValidateOnBuild, ValidateScopes)"
    Arch->>Comp: "按 order 升序执行 Initialize / InitializeAsync"
    Arch->>Host: "StartHostAsync (IAsyncArchitectureHost) 或 OnStarted()"
    Note over Arch: "阶段 = Ready"
    Host->>Arch: "DestroyAsync() / DisposeAsync()"
    Arch->>Host: "OnStoppingAsync()"
    Arch->>Comp: "按实际启动逆序执行 Destroy / DestroyAsync"
    Arch->>Host: "OnStoppedAsync()"
    Arch->>DI: "DisposeAsync() (释放 DI 创建的资源)"
    Note over Arch: "阶段 = Stopped"
```

::: warning 所有权边界
通过 `AddSingleton(existingInstance)` 或 `AddComponent(existingInstance)` 传入的外部实例仍由**调用方拥有**，容器不会代为释放；由 DI 通过类型或工厂创建的资源由**容器拥有**。避免通过工厂别名把同一资源重复注册为多个被容器拥有的单例。
:::

## 按角色划分的学习路线 {#roadmaps}

### 1. 纯 C# 规则、模拟或后端服务

适合需要可单元测试的玩法规则、确定性固定步模拟或无引擎 `.NET` 服务的开发者。

1. 如果只需零容器开销的规则算法，直接单独引用 `Gameplay.*`（`Stats`、`Timing`、`Grid`、`Common`）。
2. 需要显式应用启停编排、事件总线、状态机、协程或资源租约时，安装 `GeWuYou.GFramework.Core`。
3. 运行[5 分钟快速开始](./quick-start.md)，并完成[第一个 C# 应用（7 步教程）](../tutorials/basic/index.md)。
4. 按需叠加 `GeWuYou.GFramework.Cqrs`（配合 `Cqrs.SourceGenerators`）或 `GeWuYou.GFramework.Ecs.Arch`。

### 2. Godot 4.8 `.NET` 完整游戏开发

适合在 Godot 4.8 `.NET`（`net10.0`）上开发桌面或移动端完整游戏的团队。

1. 将核心规则放在纯 C# 类库中（仅引用 `Core.Abstractions` / `Gameplay.*`），确保不启动引擎也能运行单元测试。
2. 在 Godot `.csproj` 中安装 `GeWuYou.GFramework.Godot`（自动带入 `Game` 与 `Core`），并按需添加 `GeWuYou.GFramework.Godot.SourceGenerators` 与 `GeWuYou.GFramework.Analyzers`。
3. 先完成[接入 Godot（最小场景）](../tutorials/godot-integration.md)（`Samples/GodotIntegration/GettingStarted`），再对照学习[制作 Godot 完整小游戏](../tutorials/godot-complete-project.md)（`Samples/DodgeTheCreeps`）与[组织进阶 Godot 分层项目](../tutorials/godot-advanced-project.md)（`Samples/DodgeTheCreeps.Advanced`）。
4. 需要多人联机时，组合 `GeWuYou.GFramework.Networking` 与 `GeWuYou.GFramework.Godot.Networking`（ENet）和/或 `GeWuYou.GFramework.Networking.Steam`。

### 3. AI 编码助手与 Agent 接入

适合将 GFramework 文档接入 Cursor、Claude Code、Codex 或 MCP 客户端的团队。

1. 在[AI 辅助开发与爬取接入](../ai-docs.md)中选择 `/GFramework/zh-CN/llms.txt` 或 6 个分模块低 Token 索引包之一。
2. 参照[将指南固定到依赖版本](../guides/index.md#pinning)，把仓库协作提示固定到与已安装 NuGet 包对应的发布标签。
3. 启用 `GeWuYou.GFramework.Analyzers`，让编译器在生成代码后即时拦截分层越界（`GF_Arch_001`）、容器泄露（`GF_Arch_002`）与句柄未释放（`GF_Life_001`–`GF_Life_003`）。

## 核心机制选型矩阵 {#matrices}

### 消息与状态管理

| 机制 | 所属包 | 适用场景 | 线程与投递契约 | 清理与所有权 |
| --- | --- | --- | --- | --- |
| `IEventBus` | `Core` | 进程内互不直接引用的模块之间的解耦通知 | 每事件类型一个同步通道；优先级与普通监听统一快照；订阅者异常按原契约传播 | 每次 `Subscribe` 返回独立 `IDisposable`，必须显式释放（`GF_Life_002`） |
| `BindableProperty<T>` | `Core` | 轻量标量状态（如生命值、选中页签、音量）的响应式绑定 | 在调用线程同步触发；值未变化时不通知 | 观察者退出时释放返回的注销句柄 |
| `Store<TState>` | `Core` | 需要集中管理、Reducer 归约、中间件钩子与可诊断变更的不可变状态 | 受控分发管道；提交后的状态变更观察者异常逐个隔离 | 释放订阅句柄；Store 随所属服务生命周期管理 |
| `ICqrsRuntime` | `Cqrs` | 带 DI 管道行为的强类型命令、查询、通知与 `IAsyncEnumerable<T>` 流式处理 | 异步（`ValueTask`/`Task`）；`Scoped` 运行时与管道行为共享调用方作用域 | 请求或流枚举结束时随作用域自动释放 |

### 数据持久化与存档

| 机制 | 所属包 | 适用场景 | 并发与安全保障 | 何时选择 |
| --- | --- | --- | --- | --- |
| `VersionedDocumentStore<T>` | `Game` | 单文档或按键存储的 UTF-8 JSON 持久化，带 Schema 版本迁移、原子写入与指纹校验 | 进程内按键锁 + `IStorage` 原始快照；能检测损坏或版本不兼容文档 | 设置文档、玩家档案或需要安全恢复的自定义版本化文档 |
| `SaveCatalogStore<TEntry, TPayload>` | `Game` | 目录索引文档 + 独立槽位 UTF-8/文本载荷文件的事务式多槽位存储 | 唯一归一化载荷键；目录写入失败或取消时自动回滚 | 需要轻量槽位列表头与独立槽位载荷的多槽存档浏览器（槽位 1..N） |
| `GuardedSaveWorkflow` | `Game` | 通用多槽位异构文档守卫与两阶段结算（泛型版附带代际防抖断点自动存档） | 槽位级互斥闸门 + 结算前指纹捕获；并发新进度受保护不误删 | 长期主档案 + 局内断点或 3 个以上命名槽位需要统一加载与恢复巡检的场景 |

### 宿主组合根

| 宿主入口 | 所属包 | 目标环境 | 管理内容 | 生命周期钩子 |
| --- | --- | --- | --- | --- |
| `Architecture` | `Core` | 控制台应用、无头服务器、单元测试、Worker 服务或自定义宿主 | 唯一 DI `IServiceProvider`、`IEventBus`、可选实例级 `ILoggerFactory`、`AddComponent<T>` 顺序启动与逆序停止 | 覆写 `ConfigureServices`、`OnStarted`（或实现 `IAsyncArchitectureHost.StartHostAsync`）、`OnStoppingAsync`、`OnStoppedAsync` |
| `GodotGameHost` | `Godot` | Godot 4.8 `.NET`（`net10.0`）根场景（`Control, ISceneRoot`） | `ProcessMode = Always`、`AutoAcceptQuit = false`、窗口关闭拦截、暂停感知 `SceneMountRoot`、借出并回收 `GodotUiRoot`、主线程 `IGameDispatcher`、`GodotHostLifecycle` 动作互斥与优雅退出 | 覆写 `OnHostStartupAsync(IGameDispatcher)`、`OnPostStartup`、`OnHostProcess`、`ConfirmShutdownAsync`、`OnHostShutdownAsync` |

## 下一步 {#next}

<NextStepCards :columns="2" :items='[{"badge":"选包","title":"安装与选包","description":"查阅全部 NuGet 包、目标框架、源码生成器及 Godot 4.8 迁移详情。","href":"/getting-started/installation.html"},{"badge":"上手","title":"5 分钟快速开始","description":"运行 Samples/MinimalApp，对照阅读 OrderArchitecture 与 Program.cs。","href":"/getting-started/quick-start.html"}]' />
