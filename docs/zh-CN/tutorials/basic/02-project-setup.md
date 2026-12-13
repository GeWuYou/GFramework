---
title: "2. 理解启动入口"
description: "通过 Program.cs 与 Greeter.cs 对比纯标准 Microsoft.Extensions.DependencyInjection 与 GFramework Architecture 编排路径。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 控制台"
key_apis: ["ServiceCollection", "ILogger", "Architecture", "InitializeAsync", "DestroyAsync"]
difficulty: "beginner"
---

# 2. 理解启动入口 {#overview}

## 学习目标 {#goal}

理解 `Program.cs` 中并排演示的两条独立路径——纯标准 `.NET` DI（`Greeter`）与 GFramework `Architecture`（`OrderArchitecture`），并明确何时值得引入 `Architecture`。

## 核心概念与原因 {#concept}

GFramework **不会**接管应用的 `Main` 入口，也不强迫你把所有小型工具都包进框架宿主。

| 采用路径 | 适用场景 | 调用方自行管理的内容 |
| --- | --- | --- |
| **纯标准 `ServiceCollection`**（第 15–21 行） | 简单命令行工具、独立小工具或不需要多组件有序启停的类库 | 手动构建并释放 `ServiceProvider`、手动配置日志 |
| **`Architecture` 组合根**（第 25–28 行） | 需要按序启停（`AddComponent<T>`）、阶段校验、幂等关闭与宿主钩子（`OnStarted` / `IAsyncArchitectureHost`）的游戏或模块化应用 | 继承 `Architecture`，在宿主边界调用 `InitializeAsync` 与 `DestroyAsync` |

## 代码走读 {#walkthrough}

### `Samples/MinimalApp/Program.cs`

<<< ../../../../Samples/MinimalApp/Program.cs

逐段解析：

- **第 15–21 行（纯标准 `.NET` DI）**：将 `Greeter` 注册为单例、配置 `AddSimpleConsole()`、通过 `await using` 构建并释放容器，最后调用 `greeter.Greet("standalone")`。整个过程完全不涉及 GFramework。
- **第 25–28 行（`Architecture` 编排路径）**：
  - `new OrderArchitecture()` 仅创建组合根实例，尚不激活任何服务。
  - `await architecture.InitializeAsync()` 构建内部 `IServiceProvider`（开启 `ValidateOnBuild = true` 与 `ValidateScopes = true`）、创建默认由架构拥有的控制台 `ILoggerFactory`、执行 `OnStarted()` 并进入 `ArchitecturePhase.Ready`。
  - `architecture.PlaceDemoOrder("demo-0001")` 通过组合根暴露的显式入口触发业务操作。
  - `await architecture.DestroyAsync()` 按启动逆序停止已启动的生命周期组件，并释放由 DI 创建的 `ILoggerFactory` 与服务。

### `Samples/MinimalApp/Greeter.cs`

<<< ../../../../Samples/MinimalApp/Greeter.cs

可以看到，`Greeter` 仅通过主构造函数注入标准的 `Microsoft.Extensions.Logging.ILogger<Greeter>`，并在记录日志前检查 `logger.IsEnabled(LogLevel.Information)`，全文没有任何 `using GFramework.*`。

::: tip 生产代码中务必保护 `DestroyAsync()`
在实际应用里，请用 `try { ... } finally { await architecture.DestroyAsync(); }`（或 `await using var architecture = new OrderArchitecture();`）包裹运行期逻辑，确保发生异常时也能可靠执行业务停止与容器释放。
:::

## 验证方式 {#verify}

在仓库根目录运行示例：

```bash
dotnet run --project Samples/MinimalApp -c Release
```

将 `Program.cs` 的两段逻辑与控制台输出一一对应：

```text
info: MinimalApp.Greeter[0]
      Hello standalone
info: MinimalApp.OrderProcessor[0]
      Order boot processed
info: MinimalApp.OrderProcessor[0]
      Order demo-0001 processed
```

1. `Hello standalone` 来自纯标准 `ServiceCollection` 路径。
2. `Order boot processed` 在 `OrderArchitecture.OnStarted()` 阶段输出。
3. `Order demo-0001 processed` 由 `architecture.PlaceDemoOrder("demo-0001")` 输出。

## 下一步 {#next}

继续阅读[第 3 步：管理订单状态](./03-counter-basic.md)，查看 `OrderService.cs` 如何以零框架耦合的方式管理状态。
