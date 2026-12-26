# Testing

[简体中文](#简体中文) · [English](#english)

## 简体中文

`GeWuYou.GFramework.Testing` 提供测试框架无关、兼容 NativeAOT / Trimming 的 GFramework 测试替身与测试宿主，支持 `net8.0`、`net9.0` 与 `net10.0`，不依赖 NUnit、xUnit 或 Moq，可直接配合任意 .NET 测试框架使用。

该包仅依赖 `GFramework.Core`、`GFramework.Core.Abstractions`、`GFramework.Game` 与 `GFramework.Game.Abstractions`，主要提供以下子模块：

- **架构测试宿主（`GFramework.Testing.Architectures`）**：`TestArchitectureHarness` 封装测试用 `IArchitecture` 的注册、启动（同步/异步）、服务解析、事件录制与幂等释放（`IAsyncDisposable` / `IDisposable`），默认使用静默日志工厂避免测试控制台噪声。
- **确定性时间源（`GFramework.Testing.Time`）**：`ManualTimeSource` 同时实现 `ITimeSource`、`ITimeProvider` 并继承 BCL `TimeProvider`（含确定性 `CreateTimer` 支持），通过 `Advance`、`StepFrames` 与 `Reset` 精确控制帧步进与计时器触发。
- **可注入故障的内存存储（`GFramework.Testing.Storage`）**：`InMemoryStorage` 同时实现 `IStorage`、`IStorageBackup` 与 `IExclusiveSnapshotStorage`，支持一次或持续故障注入（`FailNext` / `FaultInjector`）、操作计数追踪与原始字节预置，便于测试存档失败、损坏恢复与并发锁逻辑。
- **有序事件录制器（`GFramework.Testing.Events`）**：`EventRecorder<TEvent>` 可订阅 `IEventBus`、`Event<TEvent>`、`PriorityEvent<TEvent>`、`FilterableEvent<TEvent>` 或自定义订阅委托，按触发顺序记录事件并暴露 `Events`、`Count`、`Last`、`Single()`、`Clear()` 与自动退订的 `Dispose()`。
- **内存设置仓库（`GFramework.Testing.Settings`）**：`InMemorySettingsRepository` 是线程安全的 `ISettingsDataRepository` 测试替身，支持类型注册、读写/删除故障注入与调用计数验证。

[安装与选包](https://gewuyou.github.io/GFramework/zh-CN/getting-started/installation) · [Core 文档](https://gewuyou.github.io/GFramework/zh-CN/core/) · [Game 文档](https://gewuyou.github.io/GFramework/zh-CN/game/)

## English

`GeWuYou.GFramework.Testing` provides test-framework-agnostic, NativeAOT- and trimming-compatible test doubles and harnesses for GFramework targeting `net8.0`, `net9.0`, and `net10.0`. It has zero dependency on NUnit, xUnit, or Moq and works with any .NET test runner.

It depends only on `GFramework.Core`, `GFramework.Core.Abstractions`, `GFramework.Game`, and `GFramework.Game.Abstractions`, and organizes its utilities into focused namespaces:

- **Architecture harness (`GFramework.Testing.Architectures`)**: `TestArchitectureHarness` builds, initializes, queries, and idempotently tears down a test `IArchitecture` (`IAsyncDisposable` / `IDisposable`) with silent logging by default.
- **Deterministic clock (`GFramework.Testing.Time`)**: `ManualTimeSource` inherits BCL `TimeProvider` (including deterministic `CreateTimer` scheduling) and implements `ITimeSource` and `ITimeProvider`, with `Advance`, `StepFrames`, and `Reset`.
- **Fault-injectable storage double (`GFramework.Testing.Storage`)**: `InMemoryStorage` implements `IStorage`, `IStorageBackup`, and `IExclusiveSnapshotStorage` with one-shot (`FailNext`) and rule-based (`FaultInjector`) fault injection, operation logs, and raw byte seeding/inspection.
- **Ordered event recorder (`GFramework.Testing.Events`)**: `EventRecorder<TEvent>` subscribes to `IEventBus`, `Event<TEvent>`, `PriorityEvent<TEvent>`, `FilterableEvent<TEvent>`, or a custom subscription delegate, exposing `Events`, `Count`, `Last`, `Single()`, `Clear()`, and `IDisposable` cleanup.
- **In-memory settings repository (`GFramework.Testing.Settings`)**: `InMemorySettingsRepository` implements `ISettingsDataRepository` with thread-safe in-memory storage, type registration tracking, optional fault hooks, and operation counters.

[Installation & Packages](https://gewuyou.github.io/GFramework/getting-started/installation) · [Core Docs](https://gewuyou.github.io/GFramework/core/) · [Game Docs](https://gewuyou.github.io/GFramework/game/)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Testing
```

## 快速上手 · Quick Start

```csharp
using GFramework.Game.Data;
using GFramework.Testing.Architectures;
using GFramework.Testing.Events;
using GFramework.Testing.Settings;
using GFramework.Testing.Storage;
using GFramework.Testing.Time;

// 1. Architecture harness + event recorder
await using var harness = await TestArchitectureHarness.CreateStartedAsync(services =>
{
    services.AddSingleton(new ManualTimeSource());
    services.AddSingleton(new InMemorySettingsRepository());
});
using var recorder = harness.RecordEvents<ScoreChanged>();
harness.EventBus.Publish(new ScoreChanged(100));
var last = recorder.Last; // ScoreChanged(100)

// 2. Deterministic time stepping
var clock = harness.GetRequiredService<ManualTimeSource>();
clock.StepFrames(60, 1.0 / 60.0);

// 3. Fault-injectable in-memory storage
var storage = new InMemoryStorage();
storage.FailNext(StorageOperation.WriteSnapshot, new IOException("Disk full"), keyFilter: "save.json");
```
