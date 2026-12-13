---
title: "5 分钟快速开始"
description: "在 5 分钟内运行 Samples/MinimalApp，观察标准 DI、Architecture 组合根、预期输出与确定性关闭流程。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 控制台"
key_apis: ["Architecture", "ConfigureServices", "InitializeAsync", "OnStarted", "DestroyAsync", "Services"]
difficulty: "beginner"
---

# 5 分钟快速开始 {#overview}

`Samples/MinimalApp` 是一个精简的可运行控制台工程，并排展示了两条相互独立的采用路径：

1. **纯标准 `.NET` 依赖注入**（`ServiceCollection` + `ILogger<T>`）——说明普通业务类不需要感知或依赖 GFramework。
2. **可选 `Architecture` 生命周期编排**——拥有唯一的 `IServiceProvider`、实例级默认控制台日志工厂、显式启动以及幂等关闭。

## 第 1 步：运行 `MinimalApp` {#run}

在仓库根目录执行以下命令（构建所需 `.NET` SDK 版本见[环境要求](./installation.md#requirements)与仓库根目录 `global.json`）：

```bash
dotnet run --project Samples/MinimalApp -c Release
```

### 预期控制台输出

运行后会看到三条日志：一条来自独立容器中的 `Greeter`，一条来自 `OrderArchitecture.OnStarted()` 启动回调，一条来自外部调用 `PlaceDemoOrder`：

```text
info: MinimalApp.Greeter[0]
      Hello standalone
info: MinimalApp.OrderProcessor[0]
      Order boot processed
info: MinimalApp.OrderProcessor[0]
      Order demo-0001 processed
```

## 第 2 步：阅读运行入口 {#program}

`Program.cs` 先用普通容器运行 `Greeter`，随后创建 `OrderArchitecture`，等待 `InitializeAsync()` 完成后调用示例入口，并在退出前等待 `DestroyAsync()` 完成清理。

<<< ../../../Samples/MinimalApp/Program.cs

## 第 3 步：注册业务服务 {#services}

`OrderArchitecture` 充当组合根。`ConfigureServices` 只负责记录标准 DI 描述符（该阶段禁止解析实例）。容器构建完成且所有 `AddComponent<T>` 组件启动后，架构调用 `OnStarted`，此时可通过受阶段检查的 `Services` 解析业务入口。

<<< ../../../Samples/MinimalApp/OrderArchitecture.cs

## 第 4 步：对照生命周期执行顺序 {#lifecycle}

```mermaid
sequenceDiagram
    participant Main as "Program.cs"
    participant Arch as "OrderArchitecture"
    participant DI as "IServiceProvider"
    participant Proc as "OrderProcessor"

    Main->>Arch: "new OrderArchitecture()"
    Main->>Arch: "await InitializeAsync()"
    Arch->>Arch: "ConfigureServices(services)"
    Arch->>DI: "BuildServiceProvider (ValidateOnBuild + ValidateScopes)"
    Arch->>Arch: "OnStarted()"
    Arch->>Proc: "Process(\"boot\")"
    Main->>Arch: "PlaceDemoOrder(\"demo-0001\")"
    Arch->>Proc: "Process(\"demo-0001\")"
    Main->>Arch: "await DestroyAsync()"
    Arch->>DI: "DisposeAsync() (释放 DI 拥有的日志工厂与服务)"
```

| 阶段 | 方法 | 职责 |
| --- | --- | --- |
| 配置阶段 | `ConfigureServices(IServiceCollection)` | 仅声明 `AddSingleton` / `AddScoped` / `AddTransient` / `AddComponent<T>` 描述符 |
| 启动阶段 | `InitializeAsync(CancellationToken)` | 校验组件描述符、一次性构建容器、按 `order` 升序启动 `AddComponent<T>` 参与者，再执行 `OnStarted()`（或 `IAsyncArchitectureHost.StartHostAsync`） |
| 运行阶段 | `Services.GetRequiredService<T>()` | 仅在组合根（`OrderArchitecture`）内部访问；普通领域服务一律通过构造函数注入获取协作依赖 |
| 关闭阶段 | `DestroyAsync()` / `DisposeAsync()` | 按实际启动的逆序停止组件，再释放架构拥有的 `IServiceProvider`，重复调用共享同一结果 |

::: tip 什么时候需要使用 `AddComponent<T>()`？
`OrderService` 与 `OrderProcessor` 是被动调用的普通服务，因此直接使用标准 `AddSingleton<T>()` 即可。只有当服务实现 `IInitializable` / `IAsyncInitializable` / `IDestroyable` / `IAsyncDestroyable` 且需要参与顺序启动与逆序停止时，才使用 `services.AddComponent<T>(order)`。参见[仅使用 Core 的生命周期示例](../core/architecture.md#core-only)。
:::

## 第 5 步：在全新项目中复刻 {#new-project}

在仓库外的新建 `.NET` 8/9/10 项目中复刻相同结构：

```bash
dotnet new console -n MyGameApp
cd MyGameApp
dotnet add package GeWuYou.GFramework.Core
```

随后新建继承自 `GFramework.Core.Architectures.Architecture` 的组合根类，在 `ConfigureServices` 中注册普通 C# 服务，启动时调用 `await app.InitializeAsync()`，并在 `try`/`finally`（或 `await using`）中确保调用 `await app.DestroyAsync()`。

## 下一步 {#next}

<NextStepCards :columns="2" :items='[{"badge":"7 步详读","title":"第一个 C# 应用","description":"逐文件拆解 Samples/MinimalApp，完整掌握 OrderService、OrderProcessor 与 CoreOnlyLifecycle。","href":"/tutorials/basic/index.html"},{"badge":"Godot 4.8","title":"接入 Godot","description":"从控制台宿主迈向 Godot 4.8 .NET 场景装配、强类型 UI 页面与主线程调度。","href":"/tutorials/godot-integration.html"}]' />
