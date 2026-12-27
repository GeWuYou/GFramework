# Cqrs

[简体中文](#简体中文) · [English](#english)

## 简体中文

使用标准 DI 分发异步请求、通知和流。安装 Cqrs 后在组合根添加 runtime（同时注册 `ICqrsRuntime`、`ICqrsTypedRuntime` 与延迟生命周期快照）、登记处理器，并把 `ICqrsRuntime` 或 `ICqrsTypedRuntime` 注入调用方。

支持 `[CqrsHandlerLifetime]` 配置处理器 DI 生命周期、`ICqrsTypedRuntime` 静态泛型零查表快路径、可选 `[assembly: GenerateCqrsMediator]` 生成的直连缓存单态化 `CqrsMediator`，以及同步处理器下零分配的 `Sequential`、`SequentialContinueOnException`（顺序执行全部处理器并聚合异常）与 `TaskWhenAll` 通知发布策略。

内置管道行为支持可配置阈值/开关/慢请求回调的 `PerformanceBehavior`（`AddCqrsPerformanceBehavior`），以及基于 .NET 内置 `ActivitySource` 与 `Meter`、零外部 NuGet 依赖的 `ObservabilityBehavior`（`CqrsDiagnostics`、`ICqrsObserver`、`AddCqrsObservability`、`AddCqrsObserver`）。

`GFramework.Cqrs` 已启用 `IsAotCompatible`（并向 `GFramework.Cqrs.Abstractions` 声明裁剪与 AOT 元数据）：`ICqrsTypedRuntime`、编译期注册表入口 `AddCqrsHandlers(ICqrsHandlerRegistry)` 以及 `CqrsRuntimeModule(params ICqrsHandlerRegistry[])` 均保持零反射 AOT 安全；反射式程序集扫描入口（`AddCqrsHandlersFromAssembly*`、`CqrsRuntimeModule(params Assembly[])`、`CqrsRuntimeFactory.CreateHandlerRegistrar`）已显式标注 `[RequiresUnreferencedCode]`。

安装 `GFramework.Cqrs` 时会带入 `GFramework.Cqrs.Abstractions` 和 `GFramework.Core.Abstractions`。共享消息的工程可单独引用 `GFramework.Cqrs.Abstractions`。需要在编译时生成处理器注册表时，在声明处理器的工程中同时安装 `GFramework.Cqrs` 和 `GFramework.Cqrs.SourceGenerators`。

[查看使用说明](https://gewuyou.github.io/GFramework/zh-CN/core/cqrs.html)

## English

Dispatch asynchronous requests, notifications, and streams with standard DI. Add the runtime in the composition root (registering `ICqrsRuntime`, `ICqrsTypedRuntime`, and the lazy lifetime snapshot), register handlers, and inject `ICqrsRuntime` or `ICqrsTypedRuntime` into callers.

Supports `[CqrsHandlerLifetime]` for handler DI lifetimes, the `ICqrsTypedRuntime` zero-lookup generic fast path, opt-in `[assembly: GenerateCqrsMediator]` monomorphized mediators with direct delegate/handler caching, and `Sequential`, `SequentialContinueOnException` (runs every handler in order and aggregates failures), and `TaskWhenAll` notification publishing strategies with zero-allocation synchronous fast paths.

Built-in pipeline behaviors include configurable `PerformanceBehavior` (`PerformanceBehaviorOptions`, `AddCqrsPerformanceBehavior`) with custom thresholds, enable/disable toggle, and slow-request callbacks, plus zero-dependency `ObservabilityBehavior` backed by BCL `ActivitySource`, `Meter` (`CqrsDiagnostics`), and `ICqrsObserver` hooks (`AddCqrsObservability`, `AddCqrsObserver`).

`GFramework.Cqrs` ships with `IsAotCompatible` enabled (with trim/AOT assembly metadata on `GFramework.Cqrs.Abstractions`): `ICqrsTypedRuntime`, generated registry registration via `AddCqrsHandlers(ICqrsHandlerRegistry)`, and `CqrsRuntimeModule(params ICqrsHandlerRegistry[])` are reflection-free and NativeAOT-safe, while reflective assembly-scanning entrypoints (`AddCqrsHandlersFromAssembly*`, `CqrsRuntimeModule(params Assembly[])`, `CqrsRuntimeFactory.CreateHandlerRegistrar`) are explicitly annotated with `[RequiresUnreferencedCode]`.

`GFramework.Cqrs` brings in `GFramework.Cqrs.Abstractions` and `GFramework.Core.Abstractions`. Reference `GFramework.Cqrs.Abstractions` directly from projects that share message contracts. For a generated handler registry, install both `GFramework.Cqrs` and `GFramework.Cqrs.SourceGenerators` in the project that declares the handlers.

[Read the guide](https://gewuyou.github.io/GFramework/core/cqrs.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Cqrs
```
