---
title: "生命周期组件"
description: "通过 AddComponent 注册单例组件，协调按序初始化、业务停止、启动失败回滚与 DI 资源释放。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["AddComponent", "IInitializable", "IAsyncInitializable", "IDestroyable", "IAsyncDestroyable", "ILifecycle", "IAsyncLifecycle"]
difficulty: "beginner"
---

# 生命周期组件 {#overview}

构造函数应只做轻量依赖赋值，不执行 I/O 或外部副作用。当某个单例服务需要在应用启动时建立连接、预热缓存、订阅外部通道，或在关闭前优雅落盘与停止业务时，使用 `AddComponent`（`GFramework.Core.Architectures.ArchitectureServiceCollectionExtensions`）登记该组件，并按需实现对应的生命周期接口。

`Architecture` 将**业务生命周期**（`Initialize` / `Destroy`）与**底层资源释放**（`IDisposable` / `IAsyncDisposable`）严格分离：所有已启动组件总是先按启动逆序完成业务停止，随后 DI 容器才会释放其创建的实例资源。

## 生命周期接口 {#interfaces}

按需实现 `GFramework.Core.Abstractions.Lifecycle` 下的四个原子接口或两个组合接口：

| 能力 | 接口 | 方法签名 | 说明 |
| --- | --- | --- | --- |
| 同步初始化 | `IInitializable` | `void Initialize()` | 若同一类型同时实现 `IAsyncInitializable`，该同步方法会被跳过 |
| 异步初始化 | `IAsyncInitializable` | `Task InitializeAsync(CancellationToken cancellationToken = default)` | 优先于 `IInitializable`；要求通过 `Architecture.InitializeAsync()` 启动 |
| 同步业务停止 | `IDestroyable` | `void Destroy()` | 若同一类型同时实现 `IAsyncDestroyable`，该同步方法会被跳过 |
| 异步业务停止 | `IAsyncDestroyable` | `ValueTask DestroyAsync()` | 优先于 `IDestroyable` |
| 同步完整生命周期 | `ILifecycle` | 组合 `IInitializable`、`IDestroyable` | 同步组件简写接口 |
| 异步完整生命周期 | `IAsyncLifecycle` | 组合 `IAsyncInitializable`、`IAsyncDestroyable` | 异步组件简写接口 |

::: info 异步接口优先于同步接口
启动阶段，`Architecture` 按 `if (component is IAsyncInitializable) ... else if (component is IInitializable) ...` 执行；停止阶段按 `if (component is IAsyncDestroyable) ... else if (component is IDestroyable) ...` 执行。切勿同时实现同步与异步版本并期望两者依次调用。
:::

## `AddComponent` 注册重载 {#registration-overloads}

`AddComponent` 会在 `IServiceCollection` 中写入一条 **Singleton** 服务描述符，并附带带整数 `order`（默认 `0`）的 `ComponentRegistration` 元数据：

| 重载 | `IDisposable` / `IAsyncDisposable` 所有权 | 适用场景 |
| --- | --- | --- |
| `AddComponent<T>(int order = 0)` | DI 容器（`ServiceProvider`） | 具体类型单例组件 |
| `AddComponent<TService, TImplementation>(int order = 0)` | DI 容器（`ServiceProvider`） | 通过接口暴露的单例组件 |
| `AddComponent<TService>(Func<IServiceProvider, TService> factory, int order = 0)` | DI 容器（`ServiceProvider`） | 需要基于已注册服务自定义构造流程 |
| `AddComponent<TService>(TService instance, int order = 0)` | **原调用方**（借用实例） | 宿主外部创建并自行控制最终释放的对象 |

## 排序、唯一性与失败清理契约 {#contracts}

```mermaid
flowchart LR
    A["组件 A (order: -10)"] --> B["组件 B (order: 0)"]
    B --> C["组件 C (order: 10)"]
    C --> Active["Ready / 运行中"]
    Active --> StopC["停止 C"]
    StopC --> StopB["停止 B"]
    StopB --> StopA["停止 A"]
    StopA --> Dispose["ServiceProvider.DisposeAsync()"]
```

1. **确定性排序**：启动按 `order` 升序执行（`OrderBy(item => item.Order)`），相同 `order` 保持注册先后顺序；停止严格按已启动列表的逆序执行。
2. **唯一规范非键值单例键**：若 `TService` 已存在注册，`AddComponent` 会立即抛出 `InvalidOperationException`。在构建容器前，`Architecture` 还会执行 `ValidateComponentRegistrations`，确认每个组件仍保持唯一的非键值 `Singleton` 注册且保留原始 `ServiceDescriptor` 实例；若后续代码替换或移除了该描述符，启动期会直接抛出 `InvalidOperationException`。
3. **引用去重**：若多个注册最终解析到同一对象引用（`ReferenceEqualityComparer.Instance`），`Architecture` 只启动和停止一次。
4. **部分启动失败清理**：`Architecture` 在调用 `Initialize` / `InitializeAsync` **之前**就把组件记录到已启动列表。若初始化中途抛异常或被取消，该部分初始化的组件以及此前已启动的所有组件都会按逆序收到 `DestroyAsync` / `Destroy`。
5. **尽力清理与异常聚合**：停止阶段即便某个组件抛异常，`Architecture` 仍会继续执行其余组件的清理、`OnStoppedAsync` 与容器释放，最后将全部异常汇总为 `AggregateException`。

## 最小可运行示例 {#example}

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Architectures;
using Microsoft.Extensions.DependencyInjection;

public sealed class ConfigComponent : IAsyncLifecycle
{
    public string EnvironmentName { get; private set; } = "unloaded";

    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnvironmentName = "production";
        Console.WriteLine("1. Config initialized");
        return Task.CompletedTask;
    }

    public ValueTask DestroyAsync()
    {
        Console.WriteLine("4. Config stopped");
        return ValueTask.CompletedTask;
    }
}

public sealed class TelemetryComponent(ConfigComponent config) : ILifecycle, IDisposable
{
    public void Initialize() => Console.WriteLine($"2. Telemetry started for {config.EnvironmentName}");
    public void Destroy() => Console.WriteLine("3. Telemetry flushed and stopped");
    public void Dispose() => Console.WriteLine("5. Telemetry buffer disposed by DI");
}

public sealed class AppArchitecture : Architecture
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddComponent<ConfigComponent>(order: -10);
        services.AddComponent<TelemetryComponent>(order: 0);
    }
}

var app = new AppArchitecture();
await app.InitializeAsync().ConfigureAwait(false);
await app.DestroyAsync().ConfigureAwait(false);
```

预期输出顺序：

1. `1. Config initialized`
2. `2. Telemetry started for production`
3. `3. Telemetry flushed and stopped`
4. `4. Config stopped`
5. `5. Telemetry buffer disposed by DI`

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 排序与所有权契约 |
| --- | --- | --- | --- |
| `AddComponent<T>(order)` | `GFramework.Core.Architectures` | 注册容器拥有的生命周期单例 | 唯一非键值单例；按 `order` 升序启动 |
| `AddComponent<TService>(instance, order)` | `GFramework.Core.Architectures` | 注册调用方拥有的生命周期单例 | `Architecture` 负责 `Destroy`/`DestroyAsync`；调用方负责 `Dispose` |
| `IInitializable` | `GFramework.Core.Abstractions.Lifecycle` | 同步启动回调 | DI 构造之后、`OnStarted`/`StartHostAsync` 之前调用 |
| `IAsyncInitializable` | `GFramework.Core.Abstractions.Lifecycle` | 支持 `CancellationToken` 的异步启动回调 | 必须通过 `InitializeAsync()` 启动；覆盖 `IInitializable` |
| `IDestroyable` | `GFramework.Core.Abstractions.Lifecycle` | 同步业务停止回调 | 按启动逆序执行，早于容器资源释放 |
| `IAsyncDestroyable` | `GFramework.Core.Abstractions.Lifecycle` | 异步业务停止回调 | 按启动逆序执行；覆盖 `IDestroyable` |

## 常见陷阱 {#pitfalls}

::: warning 不要在 `AddComponent` 之后替换服务描述符
在 `AddComponent<TService>(...)` 之后调用 `services.Replace(...)` 或追加同类型注册，会在构建容器前的 `ValidateComponentRegistrations` 阶段抛出 `InvalidOperationException`。测试替身应直接替换对应的 `AddComponent` 注册。
:::

::: warning 让 `Destroy` / `DestroyAsync` 能安全处理部分初始化状态
由于组件在进入 `InitializeAsync` 前就会记入已启动列表，初始化失败或取消时仍会收到 `DestroyAsync` / `Destroy`。请对尚未分配的可空句柄做空值判断，避免清理期抛出二次 `NullReferenceException`。
:::

::: tip 仅在确实需要启停编排时使用 `AddComponent`
普通无状态服务和领域模型直接使用 `AddSingleton`、`AddScoped` 或 `AddTransient` 即可，保持启动编排图简洁清晰。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"异步初始化","description":"深入理解取消令牌传播、IAsyncArchitectureHost 与部分启动失败回滚。","href":"/core/async-initialization","badge":"生命周期"},
  {"title":"应用装配与生命周期","description":"查看完整的 Architecture 阶段状态机与宿主钩子。","href":"/core/architecture","badge":"装配"},
  {"title":"依赖注入","description":"理清 Singleton、Scoped、Transient 与释放所有权边界。","href":"/core/ioc","badge":"装配"},
  {"title":"同步事件总线","description":"配合 SubscriptionScope 在 Destroy 或 Dispose 中安全退订事件。","href":"/core/events","badge":"消息通信"}
]' />
