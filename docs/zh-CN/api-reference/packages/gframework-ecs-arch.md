---
title: "GFramework.Ecs.Arch API 参考"
description: "GeWuYou.GFramework.Ecs.Arch 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Ecs.Arch"
doc_type: "reference"
generated: true
---

# GFramework.Ecs.Arch API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Ecs.Arch` |
| 程序集 | `GFramework.Ecs.Arch` |
| 目标框架 | `net8.0;net9.0;net10.0` |
| 命名空间数 | 2 |
| 已记录类型数 | 18 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Ecs.Arch`](#ns-gframework-ecs-arch) | 17 |
| [`GFramework.Ecs.Arch.Extensions`](#ns-gframework-ecs-arch-extensions) | 1 |

## `GFramework.Ecs.Arch` {#ns-gframework-ecs-arch}

### `ArchCommandBuffer` {#type-gframework-ecs-arch-archcommandbuffer}

Records deferred Arch structural changes safely while iterating queries and replays them in FIFO order during `ArchCommandBuffer.Playback(World)`.

> All operations use statically compiled generic delegates with no runtime reflection, preserving full NativeAOT and trimming compatibility. During playback, `ArchCommandBuffer.Destroy(Entity)`, `ArchCommandBuffer.Add<T>(Entity, TMethod)`, `ArchCommandBuffer.Set<T>(Entity, TMethod)`, and `ArchCommandBuffer.Remove<T>(Entity)` guard against dead entities so earlier structural commands in the same batch never crash later commands.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Count` | Gets the number of queued commands waiting for `ArchCommandBuffer.Playback(World)`. |
| 属性 | `IsEmpty` | Gets a value indicating whether no commands are currently queued. |
| 方法 | `Add<T>(DeferredEntity entity, T component)` | Queues adding `component` to a deferred entity created earlier in the same batch. |
| 方法 | `Add<T>(Entity entity, T component)` | Queues adding `component` to `entity`. Updates the existing component if already present, and no-ops if the entity is no longer alive. |
| 方法 | `ApplyAdd<T>(World, Entity, TMethod)` | Adds or updates a component on an entity only when it is still alive. |
| 方法 | `ApplyDestroy(World, Entity)` | Destroys an entity only when it is still alive. |
| 方法 | `ApplyRemove<T>(World, Entity)` | Removes a component from an entity only when it is alive and currently owns the component. |
| 方法 | `ApplySet<T>(World, Entity, TMethod)` | Updates an existing component on an entity only when it is alive and already owns the component. |
| 方法 | `Clear()` | Discards all queued commands and invalidates all `DeferredEntity` handles from the current batch. |
| 方法 | `Create(Action<World, Entity> configure)` | Queues creation of an empty entity and optionally invokes `configure` on the created entity during playback. |
| 方法 | `Create<T0, T1, T2, T3>(T0 component0, T1 component1, T2 component2, T3 component3)` | Queues creation of an entity with four initial components. |
| 方法 | `Create<T0, T1, T2>(T0 component0, T1 component1, T2 component2)` | Queues creation of an entity with three initial components. |
| 方法 | `Create<T0, T1>(T0 component0, T1 component1)` | Queues creation of an entity with two initial components. |
| 方法 | `Create<T0>(T0 component0)` | Queues creation of an entity with one initial component. |
| 方法 | `CreateEntity()` | Queues creation of an empty entity and returns a `DeferredEntity` handle that can be referenced by subsequent commands in the same batch. 返回：A placeholder handle valid until the next `ArchCommandBuffer.Playback(World)` or `ArchCommandBuffer.Clear()` call. |
| 方法 | `Destroy(DeferredEntity entity)` | Queues destruction of a deferred entity created earlier in the same batch. |
| 方法 | `Destroy(Entity entity)` | Queues destruction of `entity`. No-ops during playback if the entity is no longer alive. |
| 方法 | `Playback(World world)` | Executes all queued commands against `world` in FIFO order. |
| 方法 | `Remove<T>(DeferredEntity entity)` | Queues removal of component `T` from a deferred entity created earlier in the same batch. |
| 方法 | `Remove<T>(Entity entity)` | Queues removal of component `T` from `entity`. No-ops during playback if the entity is not alive or does not have component `T`. |
| 方法 | `Set<T>(DeferredEntity entity, T component)` | Queues replacing `component` on a deferred entity created earlier in the same batch. |
| 方法 | `Set<T>(Entity entity, T component)` | Queues replacing `component` on `entity`. No-ops during playback if the entity is not alive or does not currently have component `T`. |
| 方法 | `ValidateDeferredEntity(DeferredEntity entity)` | Validates that a deferred entity handle belongs to the current unflushed batch of this buffer. 返回：The validated batch slot index. |

### `ArchEcsModule` {#type-gframework-ecs-arch-archecsmodule}

Configuration-only adapter joining the native runtime to one Architecture provider.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchEcsModule(ArchOptions options, bool enabled, SynchronizationContext hostContext, CancellationToken shutdownToken)` | Configuration-only adapter joining the native runtime to one Architecture provider. |
| 方法 | `CaptureOptions(ArchOptions options)` | Copies and validates caller options before adding any service descriptions. 返回：The validated composition-local snapshot. |
| 方法 | `ConfigureServices(IServiceCollection)` | 继承自基类或接口文档。 |

### `ArchEcsModule.RuntimeLifetime` {#type-gframework-ecs-arch-archecsmodule-runtimelifetime}

Owns business start/stop only; the provider owns systems and World final disposal.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RuntimeLifetime(IArchRuntime runtime)` | Owns business start/stop only; the provider owns systems and World final disposal. |
| 方法 | `Destroy()` | 继承自基类或接口文档。 |
| 方法 | `Initialize()` | 继承自基类或接口文档。 |

### `ArchRuntime` {#type-gframework-ecs-arch-archruntime}

Host-driven native Arch execution, independent of Architecture and DI.

> This object borrows its World and systems. It never disposes them. DI owns factory/type registrations; direct callers stop this runtime before disposing systems and then the World. A Group is one root owner of its children and must not share owning registrations for those children. Systems are ordered stably by (`EcsUpdatePhase`, `IPrioritized.Priority`, registration order). Any commands queued into `ArchRuntime.CommandBuffer` are automatically played back at each `EcsUpdatePhase` boundary.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchRuntime(World world, IEnumerable<ISystem<float>> systems, ArchOptions options, ArchCommandBuffer commandBuffer)` | Captures ordered native systems and the statistics policy without starting business work. |
| 属性 | `CommandBuffer` | Gets the deferred command buffer automatically played back after each `EcsUpdatePhase`. |
| 属性 | `IsPaused` | Gets a value indicating whether the runtime is currently paused. |
| 方法 | `BuildOrderedSystems(IEnumerable<ISystem<float>>)` | Validates, deduplicates, and stably orders systems by phase, priority, and registration order. |
| 方法 | `BuildPhaseSlices(ISystem<float>[], IEcsPhaseSystem[])` | Builds contiguous phase slices over the already phase-sorted system array. |
| 方法 | `CheckOwnerThread()` | Rejects cross-thread access after initialization has captured the owning host thread. |
| 方法 | `CheckThreadAndReentrancy()` | Rejects cross-thread or callback reentry that would invalidate the native lifecycle and snapshot. |
| 方法 | `CompleteFrameMeasurement(long)` | Records end-of-frame elapsed duration and entity count when statistics are enabled. |
| 方法 | `ExecuteAllPhases(float)` | Runs all five phases in ascending order, flushing pending commands at each phase boundary. |
| 方法 | `FlushCommandBuffer()` | Manually plays back any pending commands queued in `ArchRuntime.CommandBuffer` against the borrowed world. |
| 方法 | `GetPhaseRunWhilePaused(EcsUpdatePhase phase)` | Gets whether `phase` is configured to run while `ArchRuntime.IsPaused` is `true`. 返回：`true` if the phase runs while paused; otherwise `false`. |
| 方法 | `GetStatistics()` | 继承自基类或接口文档。 |
| 方法 | `GetSystemPhase(ISystem<float>)` | Resolves the effective execution phase for a system, defaulting to Simulation. |
| 方法 | `Initialize()` | 继承自基类或接口文档。 |
| 方法 | `InvokeSystemPhase(int, ArchUpdatePhase, float)` | Invokes one native callback on a single system, recording timing when statistics are enabled. |
| 方法 | `Pause()` | Pauses execution of systems whose phase and `IEcsPhaseSystem.RunWhilePaused` policy do not opt into running while paused. |
| 方法 | `RecordMeasurement(int, ArchUpdatePhase, TimeSpan)` | Stores elapsed duration for a single native callback stage. |
| 方法 | `Resume()` | Resumes normal execution of all scheduled phases and systems. |
| 方法 | `RunPhase(PhaseSlice, ArchUpdatePhase, float, bool)` | Runs one native callback stage over every active system within a phase slice. |
| 方法 | `SetPaused(bool paused)` | Sets whether the runtime is paused. |
| 方法 | `SetPhaseRunWhilePaused(EcsUpdatePhase phase, bool runWhilePaused)` | Configures whether all systems in `phase` continue executing while `ArchRuntime.IsPaused` is `true`. |
| 方法 | `Stop()` | 继承自基类或接口文档。 |
| 方法 | `Update(float deltaTime)` | Executes all scheduled `EcsUpdatePhase` groups in ascending order (running BeforeUpdate, Update, and AfterUpdate per phase and flushing `ArchRuntime.CommandBuffer` at each phase boundary). |
| 方法 | `ValidateDeltaTime(float)` | Validates that the frame delta time is finite and non-negative. |
| 方法 | `ValidatePhase(EcsUpdatePhase)` | Validates that a phase enum value is within the defined `EcsUpdatePhase` range. |

### `ArchRuntime.Measurement` {#type-gframework-ecs-arch-archruntime-measurement}

Reusable mutable storage; immutable public objects are allocated only when a snapshot is requested.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `After` | Post-update elapsed time; `null` means not invoked. |
| 字段 | `Before` | Pre-update elapsed time; `null` means not invoked. |
| 字段 | `FailedPhase` | The failed phase, if any. |
| 字段 | `Update` | Update elapsed time; `null` means not invoked. |

### `ArchRuntime.PhaseSlice` {#type-gframework-ecs-arch-archruntime-phaseslice}

Contiguous slice of phase-sorted systems inside the flat runtime array.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PhaseSlice(int Start, int Length)` | Contiguous slice of phase-sorted systems inside the flat runtime array. |
| 属性 | `Length` | Number of systems assigned to the phase. |
| 属性 | `Start` | Start index in the runtime system array. |

### `ArchRuntime.RuntimeState` {#type-gframework-ecs-arch-archruntime-runtimestate}

The one-way business lifetime; final resource ownership is external.

### `ArchSystemAdapter<T>` {#type-gframework-ecs-arch-archsystemadapter-1}

Arch 系统适配器 - 通过显式 World 依赖桥接 Arch.System.ISystem&lt;T&gt;

> Receives the owning world's explicit dependency; the adapter never resolves a container.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchSystemAdapter(World world)` | Arch 系统适配器 - 通过显式 World 依赖桥接 Arch.System.ISystem&lt;T&gt; |
| 属性 | `World` | 获取调用方拥有的 Arch ECS 世界实例 |
| 方法 | `AfterUpdate(ref T t)` | 显式实现 Arch.System.ISystem&lt;T&gt; 的更新后回调方法 调用受保护的虚方法 OnAfterUpdate 以允许子类自定义后处理逻辑 |
| 方法 | `BeforeUpdate(ref T t)` | 显式实现 Arch.System.ISystem&lt;T&gt; 的更新前回调方法 调用受保护的虚方法 OnBeforeUpdate 以允许子类自定义预处理逻辑 |
| 方法 | `Destroy()` | 系统销毁方法 停止后的资源由拥有该实例的 DI provider 或外部调用者释放，不在此处重复 Dispose |
| 方法 | `Dispose()` | 显式实现 IDisposable 的资源释放方法 调用受保护的虚方法 OnArchDispose 以允许子类自定义资源清理逻辑 |
| 方法 | `Initialize()` | 显式实现 Arch.System.ISystem&lt;T&gt; 的初始化方法 调用受保护的虚方法 OnArchInitialize 以允许子类自定义初始化逻辑 |
| 方法 | `Initialize()` | 系统初始化方法 在此方法中使用构造时传入的 World 并调用 Arch 系统的初始化逻辑 |
| 方法 | `OnAfterUpdate(ref T t)` | 更新后处理的受保护虚方法 子类可重写此方法以实现自定义的后处理逻辑 |
| 方法 | `OnArchDispose()` | Arch 系统资源释放的受保护虚方法 子类可重写此方法以实现自定义的资源清理逻辑 |
| 方法 | `OnArchInitialize()` | Arch 系统初始化的受保护虚方法 子类可重写此方法以实现自定义的 Arch 系统初始化逻辑 |
| 方法 | `OnArchStopped()` | Stops game work without disposing the world or dependencies owned by the provider. |
| 方法 | `OnBeforeUpdate(ref T t)` | 更新前处理的受保护虚方法 子类可重写此方法以实现自定义的预处理逻辑 |
| 方法 | `OnUpdate(ref T t)` | 受保护虚方法，在系统更新时被调用。 默认实现不执行任何操作，子类可以根据需要选择性地重写此方法以实现具体的系统逻辑。 |
| 方法 | `Update(ref T t)` | 显式实现 Arch.System.ISystem&lt;T&gt; 的主更新方法 调用受保护的虚方法 OnUpdate 以强制子类实现核心更新逻辑 |

### `ArchWorldRegistry` {#type-gframework-ecs-arch-archworldregistry}

Thread-safe registry managing named Arch `World` instances alongside a default `World`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchWorldRegistry(World defaultWorld, bool ownsDefaultWorld)` | Thread-safe registry managing named Arch `World` instances alongside a default `World`. |
| 属性 | `Count` | 继承自基类或接口文档。 |
| 属性 | `DefaultWorld` | 继承自基类或接口文档。 |
| 属性 | `WorldNames` | 继承自基类或接口文档。 |
| 方法 | `Dispose()` | 继承自基类或接口文档。 |
| 方法 | `DisposeWorlds(List<World> ownedWorlds, World ownedDefaultWorld)` | Disposes all owned worlds outside the lock, aggregating any exceptions so no world is leaked. |
| 方法 | `GetOrCreateWorld(string, ArchOptions)` | 继承自基类或接口文档。 |
| 方法 | `GetWorld(string)` | 继承自基类或接口文档。 |
| 方法 | `RegisterWorld(string, World, bool)` | 继承自基类或接口文档。 |
| 方法 | `RemoveWorld(string, bool)` | 继承自基类或接口文档。 |
| 方法 | `TryDisposeWorld(World, ref List<Exception>)` | Attempts to dispose a single world and records any exception without interrupting remaining disposals. |
| 方法 | `TryGetWorld(string, ref World)` | 继承自基类或接口文档。 |
| 方法 | `ValidateOwnership(World world, bool ownsWorld)` | Rejects duplicate ownership claims on the same `World` instance to prevent double disposal. |

### `ArchWorldRegistry.WorldEntry` {#type-gframework-ecs-arch-archworldregistry-worldentry}

Stores a registered world alongside its disposal ownership flag.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `WorldEntry(World World, bool Owned)` | Stores a registered world alongside its disposal ownership flag. |
| 属性 | `Owned` | Whether this registry owns disposal of `World`. |
| 属性 | `World` | The registered world instance. |

### `ContextRuntimeLifetime` {#type-gframework-ecs-arch-contextruntimelifetime}

Activates, initializes, and stops an `IArchRuntime` on an explicit host `SynchronizationContext` with cooperative `CancellationToken` support on both startup and shutdown.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContextRuntimeLifetime(Func<IArchRuntime> runtimeFactory, SynchronizationContext hostContext, CancellationToken shutdownToken)` | Activates, initializes, and stops an `IArchRuntime` on an explicit host `SynchronizationContext` with cooperative `CancellationToken` support on both startup and shutdown. |
| 方法 | `DestroyAsync()` | 继承自基类或接口文档。 |
| 方法 | `DisposeAsync()` | 继承自基类或接口文档。 |
| 方法 | `InitializeAsync(CancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `InvokeAsync(Action action, CancellationToken cancellationToken)` | Marshals `action` onto the owning host context, honoring pre-execution cancellation while joining any callback that has already started running on the host thread. 返回：A task representing completion or cancellation of the marshaled action. |
| 方法 | `PostAndAwaitAsync(Action, CancellationToken)` | Posts an invocation to the host context and links cancellation registration for the lifetime of the wait. |
| 方法 | `StopAsync(CancellationToken cancellationToken)` | Stops the initialized runtime on the owning host context with cooperative cancellation. 返回：A task that completes when the runtime has stopped or when waiting is canceled. |
| 方法 | `StopCoreAsync(CancellationToken cancellationToken)` | Executes runtime stop on the host context when a runtime has been created. 返回：A task representing the asynchronous stop operation. |

### `ContextRuntimeLifetime.PendingInvocation` {#type-gframework-ecs-arch-contextruntimelifetime-pendinginvocation}

Coordinates atomic cancellation versus host-thread execution for a single posted callback.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PendingInvocation(Action action, CancellationToken cancellationToken)` | Coordinates atomic cancellation versus host-thread execution for a single posted callback. |
| 属性 | `Task` | Gets the task that completes when execution finishes or pending wait is canceled. |
| 方法 | `Execute()` | Runs the action on the host thread unless cancellation already claimed the pending invocation. |
| 方法 | `TryCancel()` | Attempts to cancel the invocation before the host thread begins executing it. |

### `DeferredEntity` {#type-gframework-ecs-arch-deferredentity}

Opaque placeholder handle representing an entity scheduled for deferred creation by an `ArchCommandBuffer`.

> A `DeferredEntity` is valid only for the owning `ArchCommandBuffer` batch that created it and becomes invalid once `ArchCommandBuffer.Playback(World)` or `ArchCommandBuffer.Clear()` runs.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DeferredEntity(long bufferId, int index, int version)` | Initializes a deferred entity placeholder bound to one command buffer batch. |
| 属性 | `BufferId` | Gets the owning command buffer identity. |
| 属性 | `Index` | Gets the zero-based slot index within the current deferred creation batch. |
| 属性 | `IsValid` | Gets a value indicating whether this handle was issued by an `ArchCommandBuffer`. |
| 属性 | `Version` | Gets the command buffer batch version that issued this placeholder. |
| 方法 | `ToString()` | 继承自基类或接口文档。 |

### `EcsUpdatePhase` {#type-gframework-ecs-arch-ecsupdatephase}

Defines the ordered execution phases for top-level systems driven by `ArchRuntime`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Input` | Input sampling and command translation phase. |
| 字段 | `PostSimulation` | Post-simulation reconciliation and state synchronization phase. |
| 字段 | `Presentation` | Presentation, rendering bridge, camera, and UI synchronization phase. |
| 字段 | `PreSimulation` | Pre-simulation preparation phase. |
| 字段 | `Simulation` | Core gameplay simulation phase (default for systems not implementing `IEcsPhaseSystem`). |

### `IArchWorldRegistry` {#type-gframework-ecs-arch-iarchworldregistry}

Manages named `World` instances alongside a canonical `IArchWorldRegistry.DefaultWorld`.

> Implementations dispose only worlds whose ownership they hold (such as worlds created through `IArchWorldRegistry.GetOrCreateWorld(string, ArchOptions)` or registered with `ownsWorld: true`), leaving borrowed worlds such as a DI-owned default world intact for their external owner.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Count` | Gets the number of currently registered named worlds (excluding `IArchWorldRegistry.DefaultWorld`). |
| 属性 | `DefaultWorld` | Gets the default Arch `World` associated with this registry. |
| 属性 | `WorldNames` | Gets a snapshot of all currently registered named world identifiers (excluding `IArchWorldRegistry.DefaultWorld`). |
| 方法 | `GetOrCreateWorld(string name, ArchOptions options)` | Returns the existing world registered under `name`, or creates and registers a new owned `World` configured by `options`. 返回：The existing or newly created `World` instance. |
| 方法 | `GetWorld(string name)` | Gets the registered world with the specified `name`. 返回：The registered `World` instance. |
| 方法 | `RegisterWorld(string name, World world, bool ownsWorld)` | Registers an existing `World` under `name`. |
| 方法 | `RemoveWorld(string name, bool disposeIfOwned)` | Removes the named world from the registry and optionally disposes it when owned by the registry. 返回：`true` if a world with `name` was removed; otherwise `false`. |
| 方法 | `TryGetWorld(string name, ref World world)` | Attempts to retrieve the registered world with the specified `name`. 返回：`true` if a world with `name` exists; otherwise `false`. |

### `IEcsPhaseSystem` {#type-gframework-ecs-arch-iecsphasesystem}

Opt-in metadata interface that assigns a top-level Arch system to an `EcsUpdatePhase` and declares whether it continues executing while `ArchRuntime.IsPaused` is `true`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `Phase` | Gets the execution phase in which this system runs. |
| 属性 | `RunWhilePaused` | Gets a value indicating whether this system continues executing while `ArchRuntime.IsPaused` is `true`. |

### `PhasedArchSystemAdapter<T>` {#type-gframework-ecs-arch-phasedarchsystemadapter-1}

Arch system adapter that participates in `EcsUpdatePhase` scheduling and pause gating.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PhasedArchSystemAdapter(World world, EcsUpdatePhase phase, bool runWhilePaused)` | Arch system adapter that participates in `EcsUpdatePhase` scheduling and pause gating. |
| 属性 | `Phase` | 继承自基类或接口文档。 |
| 属性 | `RunWhilePaused` | 继承自基类或接口文档。 |
| 方法 | `ValidatePhase(EcsUpdatePhase phase)` | Validates that the supplied phase is a defined `EcsUpdatePhase` member. 返回：The validated phase value. |

## `GFramework.Ecs.Arch.Extensions` {#ns-gframework-ecs-arch-extensions}

### `ArchExtensions` {#type-gframework-ecs-arch-extensions-archextensions}

Standard composition-root extensions for optional Arch ECS adoption.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `AddArch(IServiceCollection services, Action<ArchOptions> configure, SynchronizationContext hostContext, CancellationToken shutdownToken)` | Describes one ECS World and its runtime participant. 返回：The original service collection. |
| 方法 | `AddArchWorldRegistry(IServiceCollection services, Action<IArchWorldRegistry> configure)` | Registers an `IArchWorldRegistry` backed by the composition root's canonical `World`. 返回：The original service collection. |
