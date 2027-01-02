# GeWuYou.GFramework.Testing

[简体中文](#简体中文) · [English](#english)

## 简体中文

提供测试框架无关、兼容 NativeAOT 的游戏逻辑测试替身与宿主（`net10.0`），零 NUnit/xUnit/Moq 依赖，帮你稳定复现时间推进、存档写坏与事件顺序问题。

- **架构测试宿主（`Architectures`）**：`TestArchitectureHarness` 封装测试 `IArchitecture` 的注册、启停、服务解析与幂等释放，默认静默日志。
- **确定性时间源（`Time`）**：`ManualTimeSource` 继承 `TimeProvider` 并实现 `ITimeSource` / `ITimeProvider`，用 `Advance` 与 `StepFrames` 精确步进帧与计时器。
- **故障注入存储（`Storage`）**：`InMemoryStorage` 实现全异步 `IStorage`（含一等原始字节快照读写与排他建档），支持 `FailNext` / `FaultInjector` 模拟磁盘满或损坏恢复。
- **事件录制与设置替身（`Events`、`Settings`）**：`EventRecorder<TEvent>` 按序记录事件并自动退订；`InMemorySettingsRepository` 提供线程安全设置读写与故障注入。
- **模糊测试与平衡仿真（`Fuzzing`、`Simulation`）**：`MonkeyFuzzRunner<TState, TAction>` 驱动确定性种子动作流与不变量校验；`SimulationMatrixRunner<TScenario, TResult>` 与 `SimulationMatrixReportFormatter` 提供并行蒙特卡洛队列仿真、按维度分组聚合（`SimulationDimensionSummary`：局数/胜率/P10/P50/P90/异常计数/自定义指标均值）及 Markdown / 零反射 JSON 报告输出。
- **反射、AOT 与边界契约断言（`Contracts`）**：`ReflectionGateContractAssert` 静态扫描 C# 源码目录，一行断言禁止未豁免的 `dynamic`、运行时 `System.Reflection` 危险调用、缺少 `JsonTypeInfo`/`JsonSerializerContext` 的 `JsonSerializer.*` 以及纯领域层禁止 `using Godot` 等命名空间越界。

仅依赖 `Core`、`Game` 及其 `.Abstractions` 包，可配合任意 .NET 测试运行器。

[单元测试教程](https://gewuyou.github.io/GFramework/zh-CN/tutorials/unit-testing.html) · [Core 手册](https://gewuyou.github.io/GFramework/zh-CN/core/) · [Game 手册](https://gewuyou.github.io/GFramework/zh-CN/game/)

## English

Test-framework-agnostic, NativeAOT-compatible test doubles and harnesses for GFramework (`net10.0`) with zero NUnit, xUnit, or Moq dependencies—making time stepping, save corruption recovery, and event ordering deterministic to test.

- **Architecture harness (`Architectures`)**: `TestArchitectureHarness` builds, starts, queries, and idempotently tears down a test `IArchitecture` with silent logging.
- **Deterministic clock (`Time`)**: `ManualTimeSource` inherits `TimeProvider` and implements `ITimeSource` / `ITimeProvider`, with `Advance`, `StepFrames`, and deterministic timers.
- **Fault-injectable storage (`Storage`)**: `InMemoryStorage` implements async-only `IStorage` (including first-class raw snapshot reads/writes and exclusive creation) with `FailNext` / `FaultInjector` hooks.
- **Event recorder & settings double (`Events`, `Settings`)**: `EventRecorder<TEvent>` records ordered events with `IDisposable` cleanup; `InMemorySettingsRepository` backs `ISettingsDataRepository` with optional fault hooks.
- **Seeded fuzzing & balance simulation (`Fuzzing`, `Simulation`)**: `MonkeyFuzzRunner<TState, TAction>` drives seeded action streams with invariant checks; `SimulationMatrixRunner<TScenario, TResult>` and `SimulationMatrixReportFormatter` run parallel Monte-Carlo scenario cohorts, aggregate custom dimensions into `SimulationDimensionSummary` (runs, win rate, P10/P50/P90, anomaly count, custom metric means), and render Markdown or reflection-free JSON reports.
- **Reflection, AOT & boundary contract assertions (`Contracts`)**: `ReflectionGateContractAssert` scans C# source directories in one call to forbid unexempted `dynamic`, dangerous runtime `System.Reflection` calls, reflection-based `JsonSerializer.*` calls without `JsonTypeInfo`/`JsonSerializerContext`, and forbidden namespace imports such as `using Godot` in pure domain layers.

Depends only on `Core`, `Game`, and their `.Abstractions` packages, and works with any .NET test runner.

[Unit Testing Tutorial](https://gewuyou.github.io/GFramework/tutorials/unit-testing.html) · [Core Manual](https://gewuyou.github.io/GFramework/core/) · [Game Manual](https://gewuyou.github.io/GFramework/game/)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Testing
```

## 最小示例 · Minimal Example

```csharp
using System.IO;
using GFramework.Testing.Architectures;
using GFramework.Testing.Storage;
using GFramework.Testing.Time;
using Microsoft.Extensions.DependencyInjection;

await using var harness = await TestArchitectureHarness.CreateStartedAsync(s =>
    s.AddSingleton(new ManualTimeSource()));
using var events = harness.RecordEvents<int>();
harness.EventBus.Publish(100);
harness.GetRequiredService<ManualTimeSource>().StepFrames(60, 1.0 / 60.0);
var storage = new InMemoryStorage();
storage.FailNext(StorageOperation.WriteSnapshot, new IOException("Disk full"), "save.json");
```
