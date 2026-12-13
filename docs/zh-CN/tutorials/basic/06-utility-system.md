---
title: "6. 装配依赖与组合根"
description: "对照阅读 OrderArchitecture.cs 与 CoreOnlyLifecycle.cs，掌握组合根、ConfigureServices 与 AddComponent<T> 有序生命周期管理。"
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 控制台"
key_apis: ["Architecture", "ConfigureServices", "OnStarted", "Services", "AddComponent", "IInitializable", "IDestroyable", "DestroyAsync"]
difficulty: "beginner"
---

# 6. 装配依赖与组合根 {#overview}

## 学习目标 {#goal}

理解组合根（`Architecture`）如何将全部依赖装配收口在一处，为什么 `ConfigureServices` 阶段只能记录描述符，以及何时选用 `AddSingleton<T>()` 与 `AddComponent<T>(order)`。

## 核心概念与原因 {#concept}

**组合根（Composition Root）**是靠近应用入口的唯一装配边界，负责把具体实现绑定到契约并构造对象图。将 DI 装配统一留在 `Architecture` 中可以带来三项保障：

1. **严格的阶段边界**：在 `ConfigureServices` 阶段访问 `Services` 会抛出 `InvalidOperationException`；外部停止启动后访问会抛出 `ObjectDisposedException`。
2. **启动期快速失败校验**：`Architecture` 以 `ValidateOnBuild = true` 和 `ValidateScopes = true` 构建容器，在启动瞬间即可暴露缺失注册或作用域捕获错误。
3. **显式声明生命周期参与**：通过标准 `AddSingleton<T>()` 注册的普通服务仅在被解析时按需创建，绝不会自动启动；只有通过 `AddComponent<T>(order)` 登记的服务才会按 `order` 升序执行 `Initialize` / `InitializeAsync`，并按实际启动逆序执行 `Destroy` / `DestroyAsync`。

## 代码走读 {#walkthrough}

### A 部分：`OrderArchitecture.cs` 中的普通服务注册

<<< ../../../../Samples/MinimalApp/OrderArchitecture.cs

`OrderArchitecture` 的关键契约点：

- **`ConfigureServices(IServiceCollection services)`**：以普通单例注册 `OrderService` 与 `OrderProcessor`。`Architecture` 会自动注册默认 `IEventBus` 与实例级控制台 `ILoggerFactory`（除非你通过 `IArchitectureConfiguration` 传入外部调用方拥有的工厂）。
- **`OnStarted()`**：在容器构建完成且所有 `AddComponent<T>` 组件启动后同步触发。如果宿主启动需要异步操作（如接入 Godot 或网络连接），请显式实现 `IAsyncArchitectureHost.StartHostAsync`。
- **`PlaceDemoOrder(string orderId)`**：在组合根上暴露窄而清晰的强类型业务入口，而不是把 `IServiceProvider` 透传给外部调用方。

### B 部分：`CoreOnlyLifecycle.cs` 中的有序生命周期组件

当某个服务**确实需要**确定的启动回调与逆序业务停止（例如后台工作器、资源缓存管理器或存储协调器）时，使用 `services.AddComponent<T>(order)` 注册：

<<< ../../../../Samples/MinimalApp/CoreOnlyLifecycle.cs

跟踪 `CoreOnlyLifecycle.RunAsync()` 的精确执行时序：

```mermaid
sequenceDiagram
    participant App as "CoreOnlyLifecycle.RunAsync"
    participant Arch as "ConsoleArchitecture"
    participant Worker as "Worker (AddComponent)"

    App->>Arch: "await InitializeAsync()"
    Arch->>Worker: "Initialize() -> 输出 Started"
    App->>App: "Console.WriteLine(\"Application work\")"
    App->>Arch: "await DestroyAsync() (位于 finally)"
    Arch->>Worker: "Destroy() -> 输出 Stopped"
    Arch->>Worker: "Dispose() -> 输出 Disposed (经 provider.DisposeAsync)"
```

注意关闭阶段严格的两步顺序：
1. **业务停止（`Destroy` / `DestroyAsync`）优先执行**：按实际启动的逆序依次停止（包含启动中途失败的组件），此时它依赖的底层服务尚未被释放。
2. **资源释放（`Dispose` / `DisposeAsync`）最后执行**：在 `OnStoppedAsync()` 之后释放架构拥有的 `ServiceProvider`，统一回收由 DI 创建的资源。

::: warning `AddComponent<T>` 唯一性校验规则
在构建容器之前，`Architecture` 会校验每个通过 `AddComponent<T>` 注册的服务键，确保其仅存在一条非 keyed 的 `Singleton` 描述符且未被后续模块替换。这避免了后加载模块悄悄篡改生命周期组件身份。
:::

## 验证方式 {#verify}

1. 运行示例确认工程构建与运行正常：

```bash
dotnet run --project Samples/MinimalApp -c Release
```

2. 并排对照两个组合根文件：
   - `OrderArchitecture.cs` 使用 `AddSingleton<T>()`，因为 `OrderService` 与 `OrderProcessor` 无需启停回调。
   - `CoreOnlyLifecycle.cs` 使用 `AddComponent<Worker>()`，因为 `Worker` 实现了 `IInitializable`、`IDestroyable` 与 `IDisposable`。
   - 确认 `CoreOnlyLifecycle.RunAsync()` 将 `DestroyAsync()` 放在 `finally` 块中，确保异常退出也能闭合清理。

## 下一步 {#next}

继续阅读[第 7 步：总结与进阶路线](./07-summary.md)，回顾本系列核心原则并选择下一阶段的实战主题。
