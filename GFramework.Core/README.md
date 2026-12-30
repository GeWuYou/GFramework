# GeWuYou.GFramework.Core

[简体中文](#简体中文) · [English](#english)

## 简体中文

为 C# 与游戏项目提供建立在标准 .NET DI 之上的轻量核心运行时，解决生命周期协调、解耦事件通信、层级状态切换、本地化热切、对象池复用、协程调度与运行期性能诊断问题，且全面兼容 NativeAOT（`IsAotCompatible`）。

- **架构与生命周期**：`Architecture` 与 `AddComponent` 统一管理初始化与逆序停机（不传递引用 `Microsoft.Extensions.Logging.Console`，控制台项目按需显式安装）。
- **事件与响应式状态**：同步 `IEventBus` / `EventBus`、实例级 `EasyEvents`、`BindableProperty<T>`、`PriorityEvent<T>`、`FilterableEvent<T>` 与 `WeakEvent<T>`。
- **层级状态机（HFSM）**：`StateMachine` 支持 `IHierarchicalState` 父子状态、类型化载荷（`IPayloadState<TPayload>` / `IAsyncPayloadState<TPayload>`）、安全重入 `QueueTransition`、显式自转换与可取消 `StopAsync(CancellationToken)`。
- **本地化运行时**：`LocalizationManager` 支持可插拔 `ILocalizationTableSource`（文件/内存/JSON）、BCP-47 回退链、CLDR 复数规则与无锁不可变快照热重载。
- **对象池与协程**：通用泛型 `ObjectPool<T>` / `PooledObject<T>`、`StringBuilderPool.RentScoped`，以及池化 `ValueTask` 等待与分组时间倍率协程调度器（确定性模拟步长与动作手感原语请按需安装 `GeWuYou.GFramework.Gameplay.Timing`）。
- **运行时诊断**：`RuntimePerformanceMonitor`、`ExclusiveScopeTracker`、`EmaHitchDetector`、`DiagnosticSessionJournal`、`FrameTimeHistogram` 与受字节预算约束的 `ZipDiagnosticBundleWriter`。

本包自动引入 `GeWuYou.GFramework.Core.Abstractions`；仅需共享接口的类库可直接引用契约包，需要枚举/优先级代码生成时另装 `GeWuYou.GFramework.Core.SourceGenerators`。

[Core 核心手册](https://gewuyou.github.io/GFramework/zh-CN/core/) · [最小游戏循环样例](https://github.com/GeWuYou/GFramework/tree/main/Samples/MinimalGameLoop)

## English

A lightweight, NativeAOT-compatible (`IsAotCompatible`) game runtime built on standard .NET DI for lifecycle orchestration, decoupled events, hierarchical state machines, localization, object pooling, coroutines, and runtime diagnostics.

- **Architecture & lifecycle**: `Architecture` and `AddComponent` coordinate startup and reverse-order teardown (`Microsoft.Extensions.Logging.Console` is not pulled transitively—install it explicitly in console apps).
- **Events & reactive state**: synchronous `IEventBus` / `EventBus`, instance-scoped `EasyEvents`, `BindableProperty<T>`, `PriorityEvent<T>`, `FilterableEvent<T>`, and `WeakEvent<T>`.
- **Hierarchical state machine (HFSM)**: `StateMachine` with `IHierarchicalState`, typed payloads (`IPayloadState<TPayload>` / `IAsyncPayloadState<TPayload>`), re-entrant `QueueTransition`, opt-in self-transitions, and cancellable `StopAsync(CancellationToken)`.
- **Localization**: `LocalizationManager` with pluggable `ILocalizationTableSource` (file/memory/JSON), BCP-47 fallback chains, CLDR pluralization, and lock-free immutable snapshot reloads.
- **Object pools & coroutines**: generic `ObjectPool<T>` / `PooledObject<T>`, `StringBuilderPool.RentScoped`, and pooled `ValueTask` coroutine waits with per-group time scales (for deterministic step clocks and action-feel primitives, add `GeWuYou.GFramework.Gameplay.Timing`).
- **Diagnostics**: `RuntimePerformanceMonitor`, `ExclusiveScopeTracker`, `EmaHitchDetector`, `DiagnosticSessionJournal`, `FrameTimeHistogram`, and budget-bounded `ZipDiagnosticBundleWriter`.

Transitively brings in `GeWuYou.GFramework.Core.Abstractions`. Reference the abstractions package directly in shared libraries, and add `GeWuYou.GFramework.Core.SourceGenerators` for enum/priority code generation.

[Core Manual](https://gewuyou.github.io/GFramework/core/) · [Minimal Game Loop Sample](https://github.com/GeWuYou/GFramework/tree/main/Samples/MinimalGameLoop)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Core
```

## 最小示例 · Minimal Example

```csharp
using System;
using System.Collections.Generic;
using GFramework.Core.Events;
using GFramework.Core.Pool;

var bus = new EventBus();
using var sub = bus.Subscribe<int>(damage => Console.WriteLine($"HP -{damage}"));
bus.Publish(12);

using var pool = new ObjectPool<List<int>>(() => [], onRelease: list => list.Clear());
using (pool.Get(out var hits)) { hits.Add(12); }
```
