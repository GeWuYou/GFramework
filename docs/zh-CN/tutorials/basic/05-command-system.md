---
title: "5. 执行业务用例"
description: "通过 OrderProcessor.cs 观察应用用例服务如何通过构造函数注入协调领域状态与标准结构化日志。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 控制台"
key_apis: ["OrderProcessor", "OrderService", "ILogger", "ICqrsRuntime"]
difficulty: "beginner"
---

# 5. 执行业务用例 {#overview}

## 学习目标 {#goal}

理解应用用例服务（`OrderProcessor`）如何通过标准构造函数注入获取协作依赖，协调状态写入与日志输出，同时避免向业务代码渗透任何 DI 容器查找逻辑。

## 核心概念与原因 {#concept}

像 `OrderService` 这样的领域状态对象应专注于保护自身不变量，而无需关心日志、埋点、持久化或通知广播。这些跨对象编排步骤应当由**应用服务 / 业务用例**（`System` 或命令处理器）承担。

在 GFramework 中：

- **构造函数注入优先于服务定位**：所有协作依赖（`OrderService`、`ILogger<OrderProcessor>`）都显式写在构造函数参数列表中。如果某个类依赖过多，构造函数签名会立刻暴露设计异味。
- **领域与用例代码禁止访问 `IServiceProvider`**：安装 `GeWuYou.GFramework.Analyzers` 后，规则 `GF_Arch_002` 会在编译期自动守护这条边界。
- **实例级标准日志**：`ILogger<T>` 来自标准 `Microsoft.Extensions.Logging` 而非静态全局日志器，因此每个 `Architecture` 实例都能独立拥有并释放自己的日志管线。

## 代码走读 {#walkthrough}

打开 `Samples/MinimalApp/OrderProcessor.cs`：

<<< ../../../../Samples/MinimalApp/OrderProcessor.cs

关键观察点：

1. **主构造函数依赖（`OrderService orders, ILogger<OrderProcessor> logger`）**：当 `OrderArchitecture` 激活 `OrderProcessor` 时，标准 DI 自动完成这两项依赖的解析与注入。
2. **`Process(string orderId)` 中的清晰编排顺序**：
   - 先更新领域状态（`orders.Register(orderId)`）。
   - 再在 `logger.IsEnabled(LogLevel.Information)` 保护下输出结构化日志（`logger.LogInformation("Order {OrderId} processed", orderId)`），避免在日志级别关闭时产生无谓的装箱开销。
3. **普通业务方法 vs CQRS**：当入口数量不多、调用方明确时，直接使用 `Process(string orderId)` 最简单清晰；当项目需要统一的校验、日志、权限或事务管道行为，或希望解耦请求发起方与处理器时，再按需引入 `GeWuYou.GFramework.Cqrs`（`ICqrsRuntime`）。

| 方式 | 依赖包 | 适用场景 |
| --- | --- | --- |
| 直接用例类（`OrderProcessor.Process`） | 纯 C# / `Core` | 中小型应用或调用关系明确的内部工作流 |
| 强类型 CQRS 命令/查询（`ICqrsRuntime`） | `GeWuYou.GFramework.Cqrs`（+ `Cqrs.SourceGenerators`） | 需要统一管道行为、请求作用域或解耦分发的大型应用 |

## 验证方式 {#verify}

由于 `OrderProcessor` 使用标准构造函数注入与 `ILogger<T>`，你可以直接传入 `NullLogger<OrderProcessor>.Instance` 做无宿主单元测试：

```csharp
using Microsoft.Extensions.Logging.Abstractions;

var orders = new OrderService();
var processor = new OrderProcessor(orders, NullLogger<OrderProcessor>.Instance);
processor.Process("test-0001");
```

随后运行完整示例，观察 `OrderProcessor` 在 `OrderArchitecture` 中执行：

```bash
dotnet run --project Samples/MinimalApp -c Release
```

控制台将在 `MinimalApp.OrderProcessor` 日志分类下依次输出 `Order boot processed` 与 `Order demo-0001 processed`。

## 下一步 {#next}

继续阅读[第 6 步：装配依赖与组合根](./06-utility-system.md)，深入拆解 `OrderArchitecture.cs` 与 `CoreOnlyLifecycle.cs`。
