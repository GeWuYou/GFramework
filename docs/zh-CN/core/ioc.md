---
title: "依赖注入"
description: "使用标准 Microsoft.Extensions.DependencyInjection 的生命周期、作用域、键值服务与配置模块装配应用。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["IServiceCollection", "IServiceProvider", "IServiceScopeFactory", "IKeyedServiceProvider", "AddSingleton", "AddScoped", "AddTransient", "AddComponent", "AddModule", "IArchitectureModule"]
difficulty: "beginner"
---

# 依赖注入 {#overview}

GFramework 不引入自研 IoC 容器，而是直接使用 `Microsoft.Extensions.DependencyInjection`。所有标准 .NET 服务注册、生命周期规则、键值服务与第三方库扩展都可以零封装接入。

在组合根（使用 `Architecture` 时为 `ConfigureServices`，独立宿主中直接操作 `ServiceCollection`）注册依赖，在其余业务代码中始终通过构造函数注入所需接口。`Architecture` 构建 `ServiceProvider` 时默认开启 `ValidateOnBuild = true` 和 `ValidateScopes = true`，让缺失注册与作用域捕获错误在启动阶段立即暴露。

## 选择服务生命周期 {#lifetimes}

选择与服务状态存活时间相匹配的最短生命周期：

| 生命周期 | 注册方法 | 实例范围 | 释放责任方 | 典型场景 |
| --- | --- | --- | --- | --- |
| `Singleton` | `AddSingleton` / `AddComponent` | 每个 `ServiceProvider` 一个实例 | `ServiceProvider`（外部传入的已有实例除外） | `IEventBus`、领域会话状态、配置/资源管理器、无状态服务 |
| `Scoped` | `AddScoped` | 每个 `IServiceScope` / `AsyncServiceScope` 一个实例 | 创建作用域的调用方（`using` / `await using`） | 单次请求事务状态、单次存档/回合工作单元、Scoped CQRS 处理器 |
| `Transient` | `AddTransient` | 每次解析创建新实例 | 解析它的容器或作用域（若实现了 `IDisposable`） | 无状态处理器、轻量校验器、短生命周期构建器 |

::: warning 避免捕获依赖（Captive Dependency）
切勿把 `Scoped` 服务直接注入到 `Singleton` 服务中。在开启 `ValidateScopes = true`（`Architecture` 默认开启）时，解析该单例会直接抛出 `InvalidOperationException`。若长生命周期协调器需要按操作隔离依赖，应在组合根使用 `IServiceScopeFactory` 或接入 `AddScopedCqrsRuntime()`。
:::

## 创建显式作用域 {#scopes}

`Scoped` 服务必须从 `IServiceScopeFactory.CreateScope()` 或 `CreateAsyncScope()` 创建的作用域中解析，并在操作结束时及时释放作用域，确保其中的 `IDisposable` / `IAsyncDisposable` 依赖被确定性回收。

```csharp
using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

public sealed class SaveTransaction : IAsyncDisposable
{
    public bool Committed { get; private set; }
    public void Commit() => Committed = true;
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

public sealed class SaveWorkflow(SaveTransaction transaction)
{
    public void Execute() => transaction.Commit();
}

var services = new ServiceCollection();
services.AddScoped<SaveTransaction>();
services.AddScoped<SaveWorkflow>();

await using var provider = services.BuildServiceProvider(
    new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();
await using (var scope = scopeFactory.CreateAsyncScope())
{
    var workflow = scope.ServiceProvider.GetRequiredService<SaveWorkflow>();
    workflow.Execute();
}
```

## 键值服务与配置模块 {#modules-and-keyed}

### 键值服务（Keyed Services）

`Architecture.Services` 实现了 `IKeyedServiceProvider`，因此标准键值注册（`AddKeyedSingleton`、`AddKeyedScoped`、`AddKeyedTransient`）以及 `[FromKeyedServices("...")]` 构造函数参数可直接工作。

```csharp
using Microsoft.Extensions.DependencyInjection;

services.AddKeyedSingleton<ISerializer, JsonSerializer>("json");
services.AddKeyedSingleton<ISerializer, BinarySerializer>("binary");
```

注意：`AddComponent` 要求使用唯一的**非键值**单例服务键；键值服务适用于不需要 `Architecture` 启停编排的普通服务。

### 使用 `IArchitectureModule` 分组注册

当组合根注册项较多时，可以实现 `IArchitectureModule`（`GFramework.Core.Abstractions.Architectures.IArchitectureModule`）并通过 `services.AddModule(...)` 按功能域分组，而无需引入第二套模块生命周期：

```csharp
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Architectures;
using Microsoft.Extensions.DependencyInjection;

public sealed class AudioModule : IArchitectureModule
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IAudioMixer, DefaultAudioMixer>();
        services.AddComponent<AudioBootstrap>(order: 10);
    }
}

// 在 Architecture.ConfigureServices 或独立 ServiceCollection 中调用：
services.AddModule(new AudioModule());
```

`AddModule` 在服务描述阶段同步执行，本身没有独立的启动或停止钩子；需要运行时启停回调的服务请通过 `AddComponent` 登记。

## 释放所有权规则 {#ownership}

明确谁负责调用 `Dispose()` / `DisposeAsync()` 可以避免重复释放与句柄泄漏：

| 注册形式 | 实例创建者 | 实例释放者 |
| --- | --- | --- |
| `AddSingleton<T>()` / `AddSingleton<TService, TImpl>()` | DI 容器 | 根 `ServiceProvider` |
| `AddSingleton<T>(sp => new T(...))` | DI 容器调用的工厂 | 根 `ServiceProvider` |
| `AddSingleton<T>(existingInstance)` / `AddComponent<T>(existingInstance)` | 调用方 | **调用方**（容器**不会**释放外部传入的已有实例） |
| 在作用域中解析的 `AddScoped<T>()` / `AddTransient<T>()` | DI 作用域 | 对应 `IServiceScope` / `AsyncServiceScope` |
| 从根容器解析且实现 `IDisposable` 的 `AddTransient<T>()` | 根 `ServiceProvider` | 根 `ServiceProvider`（会一直滞留到应用关闭，应避免） |

## 核心 API 与契约 {#api-reference}

| API | 命名空间 | 职责 | 契约与约束 |
| --- | --- | --- | --- |
| `IServiceCollection` | `Microsoft.Extensions.DependencyInjection` | 构建容器前记录服务描述的可变集合 | 仅在装配期修改，容器构建后不可再修改 |
| `IServiceScopeFactory` | `Microsoft.Extensions.DependencyInjection` | 创建隔离的 `IServiceScope` / `AsyncServiceScope` 边界 | 应留在组合根外边界（受 `GF_Arch_002` 约束），每次创建都必须释放 |
| `IKeyedServiceProvider` | `Microsoft.Extensions.DependencyInjection` | 按服务键解析依赖 | `Architecture.Services` 在有效访问窗口内完整支持 |
| `AddModule(IArchitectureModule)` | `GFramework.Core.Architectures` | 同步执行单个模块的 `ConfigureServices` | 仅做描述注册，禁止执行 I/O 或解析服务 |
| `AddComponent<T>(order)` | `GFramework.Core.Architectures` | 以唯一规范服务键注册单例生命周期组件 | 拒绝同一 `TService` 的重复非键值注册 |

## 常见陷阱 {#pitfalls}

::: warning 避免从根容器反复解析可释放的 `Transient` 服务
Microsoft DI 会追踪从根 `ServiceProvider` 解析出的每个 `IDisposable` 瞬态实例，直到根容器释放才会回收，长期运行会导致内存持续增长。请在短生命周期 `IServiceScope` 内解析，或改用显式工厂与对象池。
:::

::: warning 不要在业务代码中注入容器接口
向领域模型、玩法服务或视图注入 `IServiceProvider` / `IServiceScopeFactory` 会隐藏真实依赖，并触发分析器规则 `GF_Arch_002`。请将解析收敛在组合根，对业务代码只做构造注入。
:::

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"应用装配与生命周期","description":"将标准 DI 与 Architecture 的按序启动和逆序停止结合起来。","href":"/core/architecture","badge":"生命周期"},
  {"title":"声明服务与节点依赖","description":"通过 GF_Arch_002 保持构造注入与组合根边界清晰。","href":"/core/context","badge":"架构边界"},
  {"title":"生命周期组件","description":"使用 AddComponent 为单例服务添加显式 Initialize 与 Destroy 回调。","href":"/core/lifecycle","badge":"生命周期"},
  {"title":"5 分钟快速开始","description":"在 MinimalApp 中并排对比纯标准容器与 Architecture 启动方式。","href":"/getting-started/quick-start","badge":"示例"}
]' />
