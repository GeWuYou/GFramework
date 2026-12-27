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

**改造前**（启动期通过反射扫描程序集，增加冷启动扫描开销，并因依赖 `RequiresUnreferencedCode` 与 NativeAOT 裁剪不兼容）：

```csharp
using System.Reflection;
using GFramework.Cqrs;
using Microsoft.Extensions.DependencyInjection;

namespace MyGame.Composition;

public static class ManualCqrsSetup
{
    public static void Configure(IServiceCollection services, Assembly handlerAssembly)
    {
        services.AddCqrsRuntime();
        // 启动期通过反射扫描处理器类型
        services.AddCqrsHandlersFromAssembly(handlerAssembly);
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

- 程序集级 `[assembly: CqrsHandlerRegistryAttribute(typeof(GFramework.Generated.Cqrs.__GFrameworkGeneratedCqrsHandlerRegistry))]`，使 `AddCqrsHandlersFromAssembly(...)` 也能优先命中生成注册表。
- `internal sealed class __GFrameworkGeneratedCqrsHandlerRegistry`，实现 `ICqrsHandlerRegistry`、`ICqrsRequestInvokerProvider`、`IEnumeratesCqrsRequestInvokerDescriptors`、`ICqrsStreamInvokerProvider`、`IEnumeratesCqrsStreamInvokerDescriptors`；当运行时提供通知调用契约时，还会实现 `ICqrsNotificationInvokerProvider` 与 `IEnumeratesCqrsNotificationInvokerDescriptors`。
- 静态强类型桥接方法（`InvokeRequestHandler0`、`InvokeStreamHandler0`、`InvokeNotificationHandler0` 等），在分发阶段直接强转并调用处理器，无需运行时反射编译。
- 支持 `[CqrsHandlerLifetime]`：在处理器类或程序集级别声明 `Transient`、`Scoped` 或 `Singleton`（类级别覆盖程序集级别，未标注默认 `AddTransient`）。
- 可选单态化 Mediator：在程序集上标注 `[assembly: GenerateCqrsMediator]`（可选 `TypeName`、`Namespace`）后，额外生成 `CqrsMediator.g.cs`，暴露实现 `ICqrsTypedRuntime` 的公开 `CqrsMediator` 及其具体消息重载（自动跳过非 `public` 消息类型）。
- `internal static class CqrsRegistration` 及其 `CreateRegistry()` 工厂方法。
- 当遇到不可直接引用或特殊形态的处理器时，按需附带程序集级 `[assembly: CqrsReflectionFallbackAttribute(...)]` 元数据以供运行时定向补全。

::: info 无处理器项目不会生成多余代码
如果项目未声明任何具体 CQRS 处理器（或未引用 `GeWuYou.GFramework.Cqrs`），生成器会自动跳过发射 `CqrsHandlerRegistry.g.cs`。
:::

## 反射回退与动态程序集 {#fallback}

对于运行时动态加载的插件/模组程序集，或触发了回退元数据的场景，请使用 `services.AddCqrsHandlersFromAssembly(assembly)`。若目标程序集编译时启用了 `GeWuYou.GFramework.Cqrs.SourceGenerators`，该方法仍会优先使用生成注册表，仅对必要类型执行定向回退。

::: warning 开放泛型与抽象处理器
生成器会有意忽略 `abstract` 类型以及开放泛型处理器声明（例如 `class GenericHandler<T> : IRequestHandler<...>`）。如需使用开放泛型处理器，请在 DI 容器中显式注册。
:::

## 诊断规则 {#diagnostics}

| 诊断 ID | 级别 | 原因 | 修复方式 |
| --- | --- | --- | --- |
| `GF_Cqrs_001` | Error | 存在需要反射回退元数据的处理器，但当前引用的 `GFramework.Cqrs` 缺少或不支持 `CqrsReflectionFallbackAttribute` | 升级 `GeWuYou.GFramework.Cqrs` 使其与生成器版本匹配 |
| `GF_Cqrs_002` | Error | 当前引用的 `GFramework.Cqrs` 运行时不提供生成器所需的强类型调用描述符工厂签名 | 同步升级 `GeWuYou.GFramework.Cqrs` 与 `GeWuYou.GFramework.Cqrs.SourceGenerators` 至同一版本 |

## 相关文档 {#related}

- [CQRS 请求、通知与流](../core/cqrs.md)
- [依赖注入](../core/ioc.md)
- [源码生成器概览](./index.md)
