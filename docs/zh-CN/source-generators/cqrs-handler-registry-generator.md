---
title: "CQRS 处理器注册表生成器"
description: "在编译期发现 CQRS 请求、通知与流处理器并生成零反射调用描述符。"
doc_type: "reference"
packages:
  - "GeWuYou.GFramework.Cqrs.SourceGenerators"
  - "GeWuYou.GFramework.Cqrs"
  - "GeWuYou.GFramework.Cqrs.Abstractions"
host: "any-dotnet"
key_apis:
  - "CqrsRegistration.CreateRegistry"
  - "ICqrsHandlerRegistry"
  - "IRequestHandler<TRequest, TResponse>"
  - "INotificationHandler<TNotification>"
  - "IStreamRequestHandler<TRequest, TResponse>"
difficulty: "intermediate"
---

# CQRS 处理器注册表生成器 {#overview}

CQRS 处理器注册表生成器在编译期扫描当前程序集中所有具体、非泛型的处理器类型，生成 `ICqrsHandlerRegistry` 实现以及强类型请求、通知与流式调用描述符。

`GFramework.Cqrs` 可直接通过生成的注册表完成 DI 注册与分发，无需在启动时通过反射遍历程序集，也无需在热路径上动态构建泛型委托，既缩短启动时间又天然兼容 NativeAOT。

```mermaid
flowchart LR
    H["处理器类 (IRequestHandler / INotificationHandler / IStreamRequestHandler)"] --> GEN["CqrsHandlerRegistryGenerator"]
    GEN --> FILE["CqrsHandlerRegistry.g.cs (internal)"]
    FILE --> REG["CqrsRegistration.CreateRegistry()"]
    REG --> DI["services.AddCqrsHandlers(registry)"]
    FILE --> INV["强类型请求与流调用描述符"]
    INV --> DISP["零反射分发调用"]
```

## 安装包 {#install}

在每个声明 CQRS 处理器的项目中同时安装运行时与源码生成器包：

```bash
dotnet add package GeWuYou.GFramework.Cqrs
dotnet add package GeWuYou.GFramework.Cqrs.SourceGenerators
```

`GeWuYou.GFramework.Cqrs` 提供生成器所需的运行时注册契约（`ICqrsHandlerRegistry`、`CqrsHandlerRegistryAttribute`、调用描述符），并自动引入 `GeWuYou.GFramework.Cqrs.Abstractions`（包含 `IRequestHandler<TRequest, TResponse>`、`INotificationHandler<TNotification>`、`IStreamRequestHandler<TRequest, TResponse>`）。

如果某个共享契约项目仅声明消息记录（请求/通知）而不包含处理器实现，只需直接引用 `GeWuYou.GFramework.Cqrs.Abstractions`。

## 改造前后对比 {#before-after}

**改造前**（在组合根逐个手动注册每个处理器与生命周期，随着业务规模增长会变得冗长且容易遗漏）：

```csharp
using GFramework.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace MyGame.Composition;

public static class ManualCqrsSetup
{
    public static void Configure(IServiceCollection services)
    {
        services.AddCqrsRuntime();
        // 逐个手动接线每个处理器
        services.AddCqrsRequestHandler<AddCommand, int, AddCommandHandler>();
        services.AddCqrsNotificationHandler<ItemCraftedNotification, ItemCraftedHandler>();
    }
}
```

**改造后**（零反射编译期注册表与作用域管线，来自 `Samples/CqrsPipelineDemo/Program.cs`）：

<<< ../../../Samples/CqrsPipelineDemo/Program.cs#scoped-pipeline{csharp}

## 注册处理器 {#register}

当宿主与处理器位于同一项目时，直接在组合根调用生成的 `CqrsRegistration.CreateRegistry()`：

```csharp
using GFramework.Cqrs;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddCqrsRuntime();
services.AddCqrsHandlers(
    GFramework.Generated.Cqrs.CqrsRegistration.CreateRegistry());
```

## 注册独立处理器库 {#separate-library}

由于生成的注册表类型与 `CqrsRegistration` 工厂方法在处理器程序集中为 `internal`，请在独立处理器库中暴露一个公开注册门面方法：

```csharp
using GFramework.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace MyGame.Handlers;

public static class HandlerRegistration
{
    public static IServiceCollection AddHandlers(IServiceCollection services)
        => services.AddCqrsHandlers(
            GFramework.Generated.Cqrs.CqrsRegistration.CreateRegistry());
}
```

在宿主项目中引用该处理器库，并在构建服务提供程序前调用运行时与库注册方法：

```csharp
using GFramework.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace MyGame.Host;

public static class HostComposition
{
    public static IServiceCollection Configure(IServiceCollection services)
    {
        services.AddCqrsRuntime();
        return MyGame.Handlers.HandlerRegistration.AddHandlers(services);
    }
}
```

## 生成产物说明 {#generated-output}

当程序集包含至少一个实现 `IRequestHandler<,>`、`INotificationHandler<>` 或 `IStreamRequestHandler<,>` 的具体封闭类型时，生成器会发射 `CqrsHandlerRegistry.g.cs`：

- 程序集级 `[assembly: CqrsHandlerRegistryAttribute(typeof(GFramework.Generated.Cqrs.__GFrameworkGeneratedCqrsHandlerRegistry))]`，标识该程序集对应的生成注册表类型。
- `internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry`，实现 `ICqrsHandlerRegistry`、`ICqrsRequestInvokerProvider`、`IEnumeratesCqrsRequestInvokerDescriptors`、`ICqrsStreamInvokerProvider`、`IEnumeratesCqrsStreamInvokerDescriptors`；当运行时提供通知调用契约时，还会实现 `ICqrsNotificationInvokerProvider` 与 `IEnumeratesCqrsNotificationInvokerDescriptors`。
- 静态强类型桥接方法（`InvokeRequestHandler0`、`InvokeStreamHandler0`、`InvokeNotificationHandler0` 等），在分发阶段直接强转并调用处理器，无需运行时反射编译。
- 支持 `[CqrsHandlerLifetime]`：在处理器类或程序集级别声明 `Transient`、`Scoped` 或 `Singleton`（类级别覆盖程序集级别，未标注默认 `AddTransient`）。
- 可选单态化 Mediator：在程序集上标注 `[assembly: GenerateCqrsMediator]`（可选 `TypeName`、`Namespace`）后，额外生成 `CqrsMediator.g.cs`，暴露实现 `ICqrsTypedRuntime` 的公开 `CqrsMediator` 及其具体消息重载（自动跳过非 `public` 消息类型）。
- `internal static class CqrsRegistration` 及其 `CreateRegistry()` 工厂方法。

::: info 无处理器项目不会生成多余代码
如果项目未声明任何具体 CQRS 处理器（或未引用 `GeWuYou.GFramework.Cqrs`），生成器会自动跳过发射 `CqrsHandlerRegistry.g.cs`。
:::

## 显式强类型注册与不支持的处理器形态 {#fallback}

`GFramework.Cqrs` 不执行运行期反射扫描。当需要手动挂载处理器（例如测试替身、工厂实例或动态装配模块）时，请调用零反射的强类型扩展方法：`services.AddCqrsRequestHandler<TRequest, TResponse, THandler>()`、`services.AddCqrsNotificationHandler<TNotification, THandler>()` 或 `services.AddCqrsStreamRequestHandler<TRequest, TResponse, THandler>()`（以及各自的工厂委托重载）。

::: warning 开放泛型与抽象处理器
生成器会有意忽略 `abstract` 类型以及开放泛型处理器声明（例如 `class GenericHandler<T> : IRequestHandler<...>`）。对于无法在编译期静态表示的处理器（例如 `private`/`protected` 嵌套处理器或引用不可访问消息类型），生成器会在编译期报 `GF_Cqrs_001`——请将其调整为 `internal`/`public`，或改用显式强类型注册 API。
:::

## 诊断规则 {#diagnostics}

| 诊断 ID | 级别 | 原因 | 修复方式 |
| --- | --- | --- | --- |
| `GF_Cqrs_001` | Error | 存在无法在生成注册表中静态表示的具体 CQRS 处理器（例如不可访问的嵌套处理器/消息类型，或缺少可访问构造函数） | 将处理器与消息类型调整为可访问的 `internal`/`public` 并提供可访问构造函数，或改用 `AddCqrsRequestHandler` / `AddCqrsNotificationHandler` / `AddCqrsStreamRequestHandler` 显式注册 |
| `GF_Cqrs_002` | Error | 当前引用的 `GFramework.Cqrs` 运行时不提供生成器所需的强类型调用描述符工厂签名 | 同步升级 `GeWuYou.GFramework.Cqrs` 与 `GeWuYou.GFramework.Cqrs.SourceGenerators` 至同一版本 |

## 相关文档 {#related}

- [CQRS 请求、通知与流](../core/cqrs.md)
- [依赖注入](../core/ioc.md)
- [源码生成器概览](./index.md)
