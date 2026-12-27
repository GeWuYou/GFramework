# Core

[简体中文](#简体中文) · [English](#english)

## 简体中文

标准 DI 上的生命周期、同步事件（`IEventBus` / `EventBus` 与实例级 `EasyEvents`）、层级状态机（`StateMachine`：HFSM 父子状态、`IPayloadState<TPayload>` / `IAsyncPayloadState<TPayload>` 类型化载荷、`QueueTransition` 安全重入队列、显式自转换与可取消 `StopAsync(CancellationToken)`）、本地化服务（`LocalizationManager`：可插拔 `ILocalizationTableSource`、BCP-47 回退链、CLDR 复数规则与原子不可变快照重载）、资源、对象池（通用泛型 `ObjectPool<T>` / `PooledObject<T>`、按键 `AbstractObjectPoolSystem<TKey, TObject>` 与零分配 `StringBuilderPool.RentScoped`）、固定步长时钟（`FixedTimestepClock`）、低消耗运行时性能监控（含嵌套作用域独占耗时统计）、结构化遥测原语（`DiagnosticEventRingBuffer` / `HitchRingBuffer<TSample>` / `FrameTimeHistogram` / `NamedLatencyTracker` / `DiagnosticExportWatermark`）、跨会话诊断留痕与字节预算受控的 ZIP 诊断包导出（`RuntimePerformanceMonitor` / `DiagnosticSessionJournal` / `DiagnosticTextSanitizer` / `ZipDiagnosticBundleWriter` / `DiagnosticBundleBudgetOptions`）以及协程。安装 Core 后，可在现有组合根逐项采用。需要协调启停时，使用 Architecture 与 AddComponent。

`GFramework.Core` 引用 `Microsoft.Extensions.Logging`，但不再传递依赖 `Microsoft.Extensions.Logging.Console`；独立应用若需 `AddConsole()` / `AddSimpleConsole()`，请显式安装 `Microsoft.Extensions.Logging.Console`。

`GFramework.Core` 会安装提供生命周期、事件、状态、资源和本地化契约的 `GFramework.Core.Abstractions`。只需要共享接口的项目可以直接引用契约包。需要枚举扩展或优先级生成时，在声明对应类型的项目中另装 `GFramework.Core.SourceGenerators`。

`GFramework.Core` 已启用 `IsAotCompatible`（并向 `GFramework.Core.Abstractions` 声明裁剪与 AOT 元数据）：`LoggingConfigurationLoader` 采用源生成 `System.Text.Json` 上下文，`JsonLogFormatter` 直接使用 `Utf8JsonWriter`，`WeakEvent<T>`、`AddComponent`、状态机载荷分发与本地化 JSON 表加载均已完成裁剪与 NativeAOT 适配。

协程子系统还提供无状态等待单例（`CoroutineYield.NextFrame`、`SwitchToUpdate` / `SwitchToFixedUpdate` / `SwitchToDeferred`）、`O(1)` 查询 `HasStageWork` / `CountCoroutines`、`SetGroupTimeScale` 分组时间倍率控制、`WaitForEvent<TEvent>` 推模式停泊、结构化 `WhenAny` / `WithTimeout` / `TryWithTimeout`、`WaitForAnyCoroutine`、无引擎依赖的 `TimeProviderTimeSource`，以及基于池化 `IValueTaskSource` 的单次消费异步等待 API（`WaitNextFrameAsync`、`WaitFramesAsync`、`DelayAsync`、`WaitUntilAsync`，均须在调度器驱动线程调用且返回的 `ValueTask` 仅可消费一次）。

[查看使用说明](https://gewuyou.github.io/GFramework/zh-CN/core/)

## English

Lifecycle coordination, synchronous events (`IEventBus` / `EventBus` and instance-scoped `EasyEvents`), hierarchical state machines (`StateMachine`: HFSM parent/child nesting, typed payloads via `IPayloadState<TPayload>` / `IAsyncPayloadState<TPayload>`, re-entrant `QueueTransition`, opt-in self-transitions, and cancellable `StopAsync(CancellationToken)`), localization (`LocalizationManager`: pluggable `ILocalizationTableSource`, BCP-47 fallback chains, CLDR pluralization, and atomic immutable snapshot `Reload()`), resources, object pools (generic `ObjectPool<T>` / `PooledObject<T>`, keyed `AbstractObjectPoolSystem<TKey, TObject>`, and zero-allocation `StringBuilderPool.RentScoped`), fixed-timestep simulation timing (`FixedTimestepClock`), low-overhead runtime performance monitoring (including nested exclusive scope timings), structured telemetry primitives (`DiagnosticEventRingBuffer`, `HitchRingBuffer<TSample>`, `FrameTimeHistogram`, `NamedLatencyTracker`, `DiagnosticExportWatermark`), cross-session diagnostic journaling, and budget-bounded bundle export (`RuntimePerformanceMonitor` / `DiagnosticSessionJournal` / `DiagnosticTextSanitizer` / `ZipDiagnosticBundleWriter` / `DiagnosticBundleBudgetOptions`), and coroutines on standard DI. Install Core and adopt the services you need in an existing composition root. Use Architecture and AddComponent to coordinate startup and shutdown.

`GFramework.Core` references `Microsoft.Extensions.Logging` and does **not** pull `Microsoft.Extensions.Logging.Console` transitively. Standalone apps that call `AddConsole()` / `AddSimpleConsole()` should install `Microsoft.Extensions.Logging.Console` explicitly.

`GFramework.Core` brings in `GFramework.Core.Abstractions` for lifecycle, event, state, resource, and localization contracts. Reference the contract package directly from a project that only shares interfaces. For enum extensions or generated priorities, add `GFramework.Core.SourceGenerators` to the project that declares the types.

`GFramework.Core` ships with `IsAotCompatible` enabled (with trim/AOT assembly metadata on `GFramework.Core.Abstractions`): `LoggingConfigurationLoader` uses a source-generated `System.Text.Json` context, `JsonLogFormatter` writes directly via `Utf8JsonWriter`, and `WeakEvent<T>`, `AddComponent`, state-machine payload dispatch, and JSON localization table loading are trim- and NativeAOT-compatible.

The coroutine subsystem also provides stateless yield singletons (`CoroutineYield.NextFrame`, `SwitchToUpdate` / `SwitchToFixedUpdate` / `SwitchToDeferred`), `O(1)` `HasStageWork` / `CountCoroutines` queries, per-group `SetGroupTimeScale` control, push-mode parking for `WaitForEvent<TEvent>`, structured `WhenAny` / `WithTimeout` / `TryWithTimeout`, `WaitForAnyCoroutine`, the engine-free `TimeProviderTimeSource`, and pooled single-consumption `ValueTask` waits (`WaitNextFrameAsync`, `WaitFramesAsync`, `DelayAsync`, and `WaitUntilAsync`; driver-thread only).

[Read the guide](https://gewuyou.github.io/GFramework/core/)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Core
```

The clock is forwarded to Gameplay.Timing. [Timing options and recovery](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/core/utility.md).
