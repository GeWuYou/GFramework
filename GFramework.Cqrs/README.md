# GeWuYou.GFramework.Cqrs

[简体中文](#简体中文) · [English](#english)

## 简体中文

在标准 .NET DI 上提供原生兼容 NativeAOT（`IsAotCompatible`）的命令、查询、通知与流式消息分发管道，适合编排背包交易、存档提交、任务结算等应用层用例（请勿将每帧物理或移动热路径塞入 CQRS）。

- **AOT 零反射快路径**：`ICqrsTypedRuntime` 静态泛型直达分发、编译期注册入口 `AddCqrsHandlers(ICqrsHandlerRegistry)`，以及可选 `[assembly: GenerateCqrsMediator]` 生成的单态化 `CqrsMediator`。
- **通知发布策略**：内置 `Sequential`、`SequentialContinueOnException`（完整执行并聚合异常）与 `TaskWhenAll`，同步处理器走零分配路径。
- **内置可观测性与性能守卫**：可配置阈值与慢请求回调的 `PerformanceBehavior`（`AddCqrsPerformanceBehavior`），以及零外部依赖、基于 BCL `ActivitySource`/`Meter` 与 `ICqrsObserver` 的 `ObservabilityBehavior`（`AddCqrsObservability`）。

本包自动引入 `GeWuYou.GFramework.Cqrs.Abstractions` 与 `GeWuYou.GFramework.Core.Abstractions`；配合 `GeWuYou.GFramework.Cqrs.SourceGenerators` 可在编译期生成无反射处理器注册表。

[CQRS 使用手册](https://gewuyou.github.io/GFramework/zh-CN/core/cqrs.html)

## English

NativeAOT-compatible (`IsAotCompatible`) command, query, notification, and stream dispatching built on standard .NET DI—ideal for structured application workflows such as inventory transactions, save commits, or quest resolution (avoid routing 60Hz movement or physics through CQRS).

- **Reflection-free AOT fast paths**: static-generic `ICqrsTypedRuntime`, generated registry registration via `AddCqrsHandlers(ICqrsHandlerRegistry)`, and opt-in `[assembly: GenerateCqrsMediator]` monomorphized mediators.
- **Notification publishing strategies**: `Sequential`, `SequentialContinueOnException` (runs every handler and aggregates failures), and `TaskWhenAll` with zero-allocation synchronous paths.
- **Built-in performance & observability**: configurable `PerformanceBehavior` (`AddCqrsPerformanceBehavior`) and zero-dependency `ObservabilityBehavior` (`AddCqrsObservability`) backed by BCL `ActivitySource`, `Meter`, and `ICqrsObserver`.

Transitively includes `GeWuYou.GFramework.Cqrs.Abstractions` and `GeWuYou.GFramework.Core.Abstractions`. Pair with `GeWuYou.GFramework.Cqrs.SourceGenerators` for compile-time handler registries.

[CQRS Manual](https://gewuyou.github.io/GFramework/core/cqrs.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Cqrs
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Cqrs;
using Microsoft.Extensions.DependencyInjection;

services.AddCqrsRuntime()
    .AddCqrsHandlers(CqrsRegistration.CreateRegistry())
    .AddCqrsObservability();
```
