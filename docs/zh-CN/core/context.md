---
title: "声明服务与节点依赖"
description: "对普通服务使用构造注入，对引擎创建的节点使用显式初始化入口，并借助 GF_Arch_002 守住组合根边界。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions", "GeWuYou.GFramework.Analyzers"]
host: "any-dotnet"
key_apis: ["IArchitecture.Services", "IServiceProvider", "IServiceScopeFactory", "IKeyedServiceProvider", "GF_Arch_002"]
difficulty: "beginner"
---

# 声明服务与节点依赖 {#overview}

GFramework 明确反对服务定位器（Service Locator）模式。应用服务、领域模型、CQRS 处理器和界面视图都不应直接查询 `IArchitecture.Services` 或注入 `IServiceProvider` 来动态拉取依赖；所有容器解析必须收敛在**组合根（Composition Root）**内部，普通类通过构造函数声明依赖，引擎创建的节点通过显式初始化方法接收所需状态与动作。

## 为什么选择构造注入而非服务定位器 {#why-constructor-injection}

| 维度 | 构造注入 | 服务定位器（`IServiceProvider` / `IArchitecture.Services`） |
| --- | --- | --- |
| 依赖可见性 | 所有协作者一目了然地列在构造函数签名中 | 真实依赖隐藏在方法体深处 |
| 启动期校验 | `ValidateOnBuild = true` 在启动瞬间捕获缺失注册 | 只有执行到具体分支时才在运行时崩溃 |
| 单元测试 | 直接 `new MyService(fakeStore, fakeBoard)` 即可测试 | 每个测试都要搭建或模拟 DI 容器 |
| 层级隔离 | 领域程序集无需引用任何 DI 或 `Architecture` 类型 | 业务类型被迫耦合容器抽象 |

```mermaid
flowchart LR
    subgraph Root["组合根 (允许访问: Architecture / IArchitectureModule / IAsyncArchitectureHost)"]
        DI["IServiceCollection 与 Architecture.Services"]
    end

    subgraph App["应用与领域层 (禁止 IServiceProvider — GF_Arch_002)"]
        Svc["RunUseCases(GameSession, IRunBoard, IRunStore)"]
        Model["GameSession"]
    end

    subgraph Views["引擎创建的节点 / 视图"]
        Node["HudView.Bind(state, onSaveClicked)"]
    end

    DI -- "构造函数注入" --> Svc
    Svc --> Model
    DI -- "就绪后显式调用 Bind / Initialize" --> Node
```

## 长期依赖与单次操作数据 {#dependency-vs-data}

- **构造函数参数**：声明服务在整个生命周期内持续依赖的协作者与端口（如 `GameSession`、`IRunStore`、`IEventBus`、`ILogger<T>`）。
- **方法参数**：传入单次调用的输入数据（如 `arenaId`、`snapshot`、`CancellationToken`），切勿在服务实例上通过可变上下文属性来传递请求参数。

## 使用 `GF_Arch_002` 守住组合根边界 {#gf-arch-002}

安装 `GeWuYou.GFramework.Analyzers` 后，只要项目引用了 `GFramework.Core.Abstractions`，`CompositionRootAnalyzer` 就会自动启用 `GF_Arch_002` 诊断，在非组合根代码中捕获以下违规行为：

1. 访问 `IArchitecture.Services`。
2. 在字段、属性、方法或构造函数参数中声明 `IServiceProvider`、`IServiceScopeFactory` 或 `IKeyedServiceProvider`。
3. 调用容器解析方法（`GetService`、`GetRequiredService`、`GetKeyedService`、`GetRequiredKeyedService`、`GetServices`、`GetKeyedServices`、`CreateScope`、`CreateAsyncScope`）。

`GF_Arch_002` 自动豁免以下组合根上下文：

- `Architecture` 的子类
- `IArchitectureModule` 与 `IAsyncArchitectureHost` 的实现类
- `IServiceCollection` 扩展方法
- 在 `.editorconfig` 中显式标记 `gframework_arch.composition_root = true` 的文件（例如 `Program.cs`、场景引导脚本或集成测试辅助类）

```ini
# .editorconfig
[**/Composition/**.cs]
gframework_arch.composition_root = true
```

## 为引擎创建的节点接线（Godot） {#engine-nodes}

Godot 等游戏引擎会通过无参构造函数实例化场景中的 `Node`，因此无法在场景树创建节点时走标准 DI 构造注入。正确做法是由拥有该节点的场景组合根在 `Architecture.IsReady` 为 `true` 后解析所需服务，再调用节点的显式 `Bind` / `Initialize` 方法传入精简接口或回调委托：

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;

// 引擎创建的视图：只依赖显式数据与动作委托，绝不接触 IServiceProvider。
public sealed class HudController
{
    private Func<CancellationToken, Task>? _saveAction;

    public void Bind(Func<CancellationToken, Task> saveAction)
    {
        _saveAction = saveAction ?? throw new ArgumentNullException(nameof(saveAction));
    }

    public Task OnSaveButtonPressedAsync(CancellationToken cancellationToken)
    {
        if (_saveAction is null)
            throw new InvalidOperationException("HudController must be bound before receiving input.");
        return _saveAction(cancellationToken);
    }
}
```

在宿主组合根中（等待 `await architecture.InitializeAsync()` 之后）：

```csharp
var runUseCases = architecture.Services.GetRequiredService<RunUseCases>();
hudController.Bind(ct => runUseCases.SaveAsync(ct));
```

## 核心 API 与契约 {#api-reference}

| API / 诊断规则 | 所属包 | 职责 | 约束 |
| --- | --- | --- | --- |
| `IArchitecture.Services` | `GeWuYou.GFramework.Core.Abstractions` | 受守卫保护的根 `IServiceProvider`（同时实现 `IKeyedServiceProvider`） | 仅在组合根使用；`Configuring` 与外部 `Stopping` 期间访问将抛出异常 |
| `GF_Arch_002` | `GeWuYou.GFramework.Analyzers` | 编译期禁止在组合根之外使用服务定位器 | 引用 `GFramework.Core.Abstractions` 时默认启用，可通过 `.editorconfig` 配置 |
| `gframework_arch.composition_root` | `.editorconfig` 选项 | 显式声明入口文件或集成测试夹具属于组合根 | 仅应标注真正的入口文件，切勿在领域目录全局开启 |

## 常见陷阱 {#pitfalls}

::: danger 切勿把 `IArchitecture` 或 `IServiceProvider` 存进静态全局字段
类似 `App.Services` 的静态入口会破坏依赖透明度、让并行测试互相污染，并掩盖容器释放窗口。应由宿主明确持有单个 `Architecture` 实例并显式装配协作者。
:::

::: warning 不要为了少传两个参数就把整个 `Architecture` 塞进视图
把容器传给 UI 节点会让每个视图演变成隐式组合根。只向视图传入它真正需要的用例接口、只读状态或动作委托。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"应用服务（System）","description":"查看 RunUseCases 如何通过构造注入组合 GameSession、IRunBoard 与 IRunStore。","href":"/core/system","badge":"领域建模"},
  {"title":"编译期分析器","description":"在 .editorconfig 中配置 GF_Arch_001、GF_Arch_002 与层级边界规则。","href":"/analyzers/index","badge":"诊断"},
  {"title":"依赖注入","description":"回顾 Singleton、Scoped、Transient 与 IServiceScopeFactory 的释放责任。","href":"/core/ioc","badge":"装配"},
  {"title":"进阶 Godot 项目教程","description":"在 Godot 4.8 中演练完整的场景装配与显式节点绑定。","href":"/tutorials/godot-advanced-project","badge":"教程"}
]' />
