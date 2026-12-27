# GeWuYou.GFramework.Cqrs.SourceGenerators

[简体中文](#简体中文) · [English](#english)

## 简体中文

在编译期扫描 CQRS 处理器并生成零反射 `CqrsRegistration.CreateRegistry()` 注册工厂与可选单态化 `CqrsMediator`，让 CQRS 在 NativeAOT 与裁剪环境下保持零启动扫描开销。

请在声明处理器的同一个项目中同时安装 `GeWuYou.GFramework.Cqrs` 与本包，并在组合根调用 `AddCqrsHandlers(CqrsRegistration.CreateRegistry())`。

[CQRS 注册表生成器参考](https://gewuyou.github.io/GFramework/zh-CN/source-generators/cqrs-handler-registry-generator.html)

## English

Compile-time Roslyn source generator that emits reflection-free `CqrsRegistration.CreateRegistry()` factories and opt-in monomorphized `CqrsMediator` dispatchers for NativeAOT and trimming safety.

Install both `GeWuYou.GFramework.Cqrs` and this package in the assembly that declares your handlers, then register them via `AddCqrsHandlers(CqrsRegistration.CreateRegistry())` in the composition root.

[CQRS Handler Registry Generator Reference](https://gewuyou.github.io/GFramework/source-generators/cqrs-handler-registry-generator.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Cqrs
dotnet add package GeWuYou.GFramework.Cqrs.SourceGenerators
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Cqrs;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Generated.Cqrs;
using Microsoft.Extensions.DependencyInjection;

[assembly: GenerateCqrsMediator]

public static class CqrsBootstrap
{
    public static IServiceCollection Register(IServiceCollection services) =>
        services.AddCqrsRuntime()
            .AddCqrsHandlers(CqrsRegistration.CreateRegistry());
}
```
