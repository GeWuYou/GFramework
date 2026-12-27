---
title: "GFramework.Ecs.Arch API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Ecs.Arch."
packages:
  - "GeWuYou.GFramework.Ecs.Arch"
doc_type: "reference"
generated: true
---

# GFramework.Ecs.Arch {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Ecs.Arch` |
| Assembly | `GFramework.Ecs.Arch` |
| Target Frameworks | `net8.0;net9.0;net10.0` |
| Namespaces | 2 |
| Documented Types | 18 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Ecs.Arch`](#ns-gframework-ecs-arch) | 17 |
| [`GFramework.Ecs.Arch.Extensions`](#ns-gframework-ecs-arch-extensions) | 1 |

## `GFramework.Ecs.Arch` {#ns-gframework-ecs-arch}

### `ArchCommandBuffer` {#type-gframework-ecs-arch-archcommandbuffer}

Records deferred Arch structural changes safely while iterating queries and replays them in FIFO order during `ArchCommandBuffer.Playback(World)`.

> All operations use statically compiled generic delegates with no runtime reflection, preserving full NativeAOT and trimming compatibility. During playback, `ArchCommandBuffer.Destroy(Entity)`, `ArchCommandBuffer.Add<T>(Entity, TMethod)`, `ArchCommandBuffer.Set<T>(Entity, TMethod)`, and `ArchCommandBuffer.Remove<T>(Entity)` guard against dead entities so earlier structural commands in the same batch never crash later commands.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Count` | Gets the number of queued commands waiting for `ArchCommandBuffer.Playback(World)`. |
| Property | `IsEmpty` | Gets a value indicating whether no commands are currently queued. |
| Method | `Add<T>(DeferredEntity entity, T component)` | Queues adding `component` to a deferred entity created earlier in the same batch. |
| Method | `Add<T>(Entity entity, T component)` | Queues adding `component` to `entity`. Updates the existing component if already present, and no-ops if the entity is no longer alive. |
| Method | `ApplyAdd<T>(World, Entity, TMethod)` | Adds or updates a component on an entity only when it is still alive. |
| Method | `ApplyDestroy(World, Entity)` | Destroys an entity only when it is still alive. |
| Method | `ApplyRemove<T>(World, Entity)` | Removes a component from an entity only when it is alive and currently owns the component. |
| Method | `ApplySet<T>(World, Entity, TMethod)` | Updates an existing component on an entity only when it is alive and already owns the component. |
| Method | `Clear()` | Discards all queued commands and invalidates all `DeferredEntity` handles from the current batch. |
| Method | `Create(Action<World, Entity> configure)` | Queues creation of an empty entity and optionally invokes `configure` on the created entity during playback. |
| Method | `Create<T0, T1, T2, T3>(T0 component0, T1 component1, T2 component2, T3 component3)` | Queues creation of an entity with four initial components. |
| Method | `Create<T0, T1, T2>(T0 component0, T1 component1, T2 component2)` | Queues creation of an entity with three initial components. |
| Method | `Create<T0, T1>(T0 component0, T1 component1)` | Queues creation of an entity with two initial components. |
| Method | `Create<T0>(T0 component0)` | Queues creation of an entity with one initial component. |
| Method | `CreateEntity()` | Queues creation of an empty entity and returns a `DeferredEntity` handle that can be referenced by subsequent commands in the same batch. Returns: A placeholder handle valid until the next `ArchCommandBuffer.Playback(World)` or `ArchCommandBuffer.Clear()` call. |
| Method | `Destroy(DeferredEntity entity)` | Queues destruction of a deferred entity created earlier in the same batch. |
| Method | `Destroy(Entity entity)` | Queues destruction of `entity`. No-ops during playback if the entity is no longer alive. |
| Method | `Playback(World world)` | Executes all queued commands against `world` in FIFO order. |
| Method | `Remove<T>(DeferredEntity entity)` | Queues removal of component `T` from a deferred entity created earlier in the same batch. |
| Method | `Remove<T>(Entity entity)` | Queues removal of component `T` from `entity`. No-ops during playback if the entity is not alive or does not have component `T`. |
| Method | `Set<T>(DeferredEntity entity, T component)` | Queues replacing `component` on a deferred entity created earlier in the same batch. |
| Method | `Set<T>(Entity entity, T component)` | Queues replacing `component` on `entity`. No-ops during playback if the entity is not alive or does not currently have component `T`. |
| Method | `ValidateDeferredEntity(DeferredEntity entity)` | Validates that a deferred entity handle belongs to the current unflushed batch of this buffer. Returns: The validated batch slot index. |

### `ArchEcsModule` {#type-gframework-ecs-arch-archecsmodule}

Configuration-only adapter joining the native runtime to one Architecture provider.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchEcsModule(ArchOptions options, bool enabled, SynchronizationContext hostContext, CancellationToken shutdownToken)` | Configuration-only adapter joining the native runtime to one Architecture provider. |
| Method | `CaptureOptions(ArchOptions options)` | Copies and validates caller options before adding any service descriptions. Returns: The validated composition-local snapshot. |
| Method | `ConfigureServices(IServiceCollection)` | Inherited documentation. |

### `ArchEcsModule.RuntimeLifetime` {#type-gframework-ecs-arch-archecsmodule-runtimelifetime}

Owns business start/stop only; the provider owns systems and World final disposal.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RuntimeLifetime(IArchRuntime runtime)` | Owns business start/stop only; the provider owns systems and World final disposal. |
| Method | `Destroy()` | Inherited documentation. |
| Method | `Initialize()` | Inherited documentation. |

### `ArchRuntime` {#type-gframework-ecs-arch-archruntime}

Host-driven native Arch execution, independent of Architecture and DI.

> This object borrows its World and systems. It never disposes them. DI owns factory/type registrations; direct callers stop this runtime before disposing systems and then the World. A Group is one root owner of its children and must not share owning registrations for those children. Systems are ordered stably by (`EcsUpdatePhase`, `IPrioritized.Priority`, registration order). Any commands queued into `ArchRuntime.CommandBuffer` are automatically played back at each `EcsUpdatePhase` boundary.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchRuntime(World world, IEnumerable<ISystem<float>> systems, ArchOptions options, ArchCommandBuffer commandBuffer)` | Captures ordered native systems and the statistics policy without starting business work. |
| Property | `CommandBuffer` | Gets the deferred command buffer automatically played back after each `EcsUpdatePhase`. |
| Property | `IsPaused` | Gets a value indicating whether the runtime is currently paused. |
| Method | `BuildOrderedSystems(IEnumerable<ISystem<float>>)` | Validates, deduplicates, and stably orders systems by phase, priority, and registration order. |
| Method | `BuildPhaseSlices(ISystem<float>[], IEcsPhaseSystem[])` | Builds contiguous phase slices over the already phase-sorted system array. |
| Method | `CheckOwnerThread()` | Rejects cross-thread access after initialization has captured the owning host thread. |
| Method | `CheckThreadAndReentrancy()` | Rejects cross-thread or callback reentry that would invalidate the native lifecycle and snapshot. |
| Method | `CompleteFrameMeasurement(long)` | Records end-of-frame elapsed duration and entity count when statistics are enabled. |
| Method | `ExecuteAllPhases(float)` | Runs all five phases in ascending order, flushing pending commands at each phase boundary. |
| Method | `FlushCommandBuffer()` | Manually plays back any pending commands queued in `ArchRuntime.CommandBuffer` against the borrowed world. |
| Method | `GetPhaseRunWhilePaused(EcsUpdatePhase phase)` | Gets whether `phase` is configured to run while `ArchRuntime.IsPaused` is `true`. Returns: `true` if the phase runs while paused; otherwise `false`. |
| Method | `GetStatistics()` | Inherited documentation. |
| Method | `GetSystemPhase(ISystem<float>)` | Resolves the effective execution phase for a system, defaulting to Simulation. |
| Method | `Initialize()` | Inherited documentation. |
| Method | `InvokeSystemPhase(int, ArchUpdatePhase, float)` | Invokes one native callback on a single system, recording timing when statistics are enabled. |
| Method | `Pause()` | Pauses execution of systems whose phase and `IEcsPhaseSystem.RunWhilePaused` policy do not opt into running while paused. |
| Method | `RecordMeasurement(int, ArchUpdatePhase, TimeSpan)` | Stores elapsed duration for a single native callback stage. |
| Method | `Resume()` | Resumes normal execution of all scheduled phases and systems. |
| Method | `RunPhase(PhaseSlice, ArchUpdatePhase, float, bool)` | Runs one native callback stage over every active system within a phase slice. |
| Method | `SetPaused(bool paused)` | Sets whether the runtime is paused. |
| Method | `SetPhaseRunWhilePaused(EcsUpdatePhase phase, bool runWhilePaused)` | Configures whether all systems in `phase` continue executing while `ArchRuntime.IsPaused` is `true`. |
| Method | `Stop()` | Inherited documentation. |
| Method | `Update(float deltaTime)` | Executes all scheduled `EcsUpdatePhase` groups in ascending order (running BeforeUpdate, Update, and AfterUpdate per phase and flushing `ArchRuntime.CommandBuffer` at each phase boundary). |
| Method | `ValidateDeltaTime(float)` | Validates that the frame delta time is finite and non-negative. |
| Method | `ValidatePhase(EcsUpdatePhase)` | Validates that a phase enum value is within the defined `EcsUpdatePhase` range. |

### `ArchRuntime.Measurement` {#type-gframework-ecs-arch-archruntime-measurement}

Reusable mutable storage; immutable public objects are allocated only when a snapshot is requested.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `After` | Post-update elapsed time; `null` means not invoked. |
| Field | `Before` | Pre-update elapsed time; `null` means not invoked. |
| Field | `FailedPhase` | The failed phase, if any. |
| Field | `Update` | Update elapsed time; `null` means not invoked. |

### `ArchRuntime.PhaseSlice` {#type-gframework-ecs-arch-archruntime-phaseslice}

Contiguous slice of phase-sorted systems inside the flat runtime array.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PhaseSlice(int Start, int Length)` | Contiguous slice of phase-sorted systems inside the flat runtime array. |
| Property | `Length` | Number of systems assigned to the phase. |
| Property | `Start` | Start index in the runtime system array. |

### `ArchRuntime.RuntimeState` {#type-gframework-ecs-arch-archruntime-runtimestate}

The one-way business lifetime; final resource ownership is external.

### `ArchSystemAdapter<T>` {#type-gframework-ecs-arch-archsystemadapter-1}

Arch 系统适配器 - 通过显式 World 依赖桥接 Arch.System.ISystem&lt;T&gt;

> Receives the owning world's explicit dependency; the adapter never resolves a container.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchSystemAdapter(World world)` | Arch 系统适配器 - 通过显式 World 依赖桥接 Arch.System.ISystem&lt;T&gt; |
| Property | `World` | 获取调用方拥有的 Arch ECS 世界实例 |
| Method | `AfterUpdate(ref T t)` | 显式实现 Arch.System.ISystem&lt;T&gt; 的更新后回调方法 调用受保护的虚方法 OnAfterUpdate 以允许子类自定义后处理逻辑 |
| Method | `BeforeUpdate(ref T t)` | 显式实现 Arch.System.ISystem&lt;T&gt; 的更新前回调方法 调用受保护的虚方法 OnBeforeUpdate 以允许子类自定义预处理逻辑 |
| Method | `Destroy()` | 系统销毁方法 停止后的资源由拥有该实例的 DI provider 或外部调用者释放，不在此处重复 Dispose |
| Method | `Dispose()` | 显式实现 IDisposable 的资源释放方法 调用受保护的虚方法 OnArchDispose 以允许子类自定义资源清理逻辑 |
| Method | `Initialize()` | 显式实现 Arch.System.ISystem&lt;T&gt; 的初始化方法 调用受保护的虚方法 OnArchInitialize 以允许子类自定义初始化逻辑 |
| Method | `Initialize()` | 系统初始化方法 在此方法中使用构造时传入的 World 并调用 Arch 系统的初始化逻辑 |
| Method | `OnAfterUpdate(ref T t)` | 更新后处理的受保护虚方法 子类可重写此方法以实现自定义的后处理逻辑 |
| Method | `OnArchDispose()` | Arch 系统资源释放的受保护虚方法 子类可重写此方法以实现自定义的资源清理逻辑 |
| Method | `OnArchInitialize()` | Arch 系统初始化的受保护虚方法 子类可重写此方法以实现自定义的 Arch 系统初始化逻辑 |
| Method | `OnArchStopped()` | Stops game work without disposing the world or dependencies owned by the provider. |
| Method | `OnBeforeUpdate(ref T t)` | 更新前处理的受保护虚方法 子类可重写此方法以实现自定义的预处理逻辑 |
| Method | `OnUpdate(ref T t)` | 受保护虚方法，在系统更新时被调用。 默认实现不执行任何操作，子类可以根据需要选择性地重写此方法以实现具体的系统逻辑。 |
| Method | `Update(ref T t)` | 显式实现 Arch.System.ISystem&lt;T&gt; 的主更新方法 调用受保护的虚方法 OnUpdate 以强制子类实现核心更新逻辑 |

### `ArchWorldRegistry` {#type-gframework-ecs-arch-archworldregistry}

Thread-safe registry managing named Arch `World` instances alongside a default `World`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchWorldRegistry(World defaultWorld, bool ownsDefaultWorld)` | Thread-safe registry managing named Arch `World` instances alongside a default `World`. |
| Property | `Count` | Inherited documentation. |
| Property | `DefaultWorld` | Inherited documentation. |
| Property | `WorldNames` | Inherited documentation. |
| Method | `Dispose()` | Inherited documentation. |
| Method | `DisposeWorlds(List<World> ownedWorlds, World ownedDefaultWorld)` | Disposes all owned worlds outside the lock, aggregating any exceptions so no world is leaked. |
| Method | `GetOrCreateWorld(string, ArchOptions)` | Inherited documentation. |
| Method | `GetWorld(string)` | Inherited documentation. |
| Method | `RegisterWorld(string, World, bool)` | Inherited documentation. |
| Method | `RemoveWorld(string, bool)` | Inherited documentation. |
| Method | `TryDisposeWorld(World, ref List<Exception>)` | Attempts to dispose a single world and records any exception without interrupting remaining disposals. |
| Method | `TryGetWorld(string, ref World)` | Inherited documentation. |
| Method | `ValidateOwnership(World world, bool ownsWorld)` | Rejects duplicate ownership claims on the same `World` instance to prevent double disposal. |

### `ArchWorldRegistry.WorldEntry` {#type-gframework-ecs-arch-archworldregistry-worldentry}

Stores a registered world alongside its disposal ownership flag.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `WorldEntry(World World, bool Owned)` | Stores a registered world alongside its disposal ownership flag. |
| Property | `Owned` | Whether this registry owns disposal of `World`. |
| Property | `World` | The registered world instance. |

### `ContextRuntimeLifetime` {#type-gframework-ecs-arch-contextruntimelifetime}

Activates, initializes, and stops an `IArchRuntime` on an explicit host `SynchronizationContext` with cooperative `CancellationToken` support on both startup and shutdown.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContextRuntimeLifetime(Func<IArchRuntime> runtimeFactory, SynchronizationContext hostContext, CancellationToken shutdownToken)` | Activates, initializes, and stops an `IArchRuntime` on an explicit host `SynchronizationContext` with cooperative `CancellationToken` support on both startup and shutdown. |
| Method | `DestroyAsync()` | Inherited documentation. |
| Method | `DisposeAsync()` | Inherited documentation. |
| Method | `InitializeAsync(CancellationToken)` | Inherited documentation. |
| Method | `InvokeAsync(Action action, CancellationToken cancellationToken)` | Marshals `action` onto the owning host context, honoring pre-execution cancellation while joining any callback that has already started running on the host thread. Returns: A task representing completion or cancellation of the marshaled action. |
| Method | `PostAndAwaitAsync(Action, CancellationToken)` | Posts an invocation to the host context and links cancellation registration for the lifetime of the wait. |
| Method | `StopAsync(CancellationToken cancellationToken)` | Stops the initialized runtime on the owning host context with cooperative cancellation. Returns: A task that completes when the runtime has stopped or when waiting is canceled. |
| Method | `StopCoreAsync(CancellationToken cancellationToken)` | Executes runtime stop on the host context when a runtime has been created. Returns: A task representing the asynchronous stop operation. |

### `ContextRuntimeLifetime.PendingInvocation` {#type-gframework-ecs-arch-contextruntimelifetime-pendinginvocation}

Coordinates atomic cancellation versus host-thread execution for a single posted callback.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PendingInvocation(Action action, CancellationToken cancellationToken)` | Coordinates atomic cancellation versus host-thread execution for a single posted callback. |
| Property | `Task` | Gets the task that completes when execution finishes or pending wait is canceled. |
| Method | `Execute()` | Runs the action on the host thread unless cancellation already claimed the pending invocation. |
| Method | `TryCancel()` | Attempts to cancel the invocation before the host thread begins executing it. |

### `DeferredEntity` {#type-gframework-ecs-arch-deferredentity}

Opaque placeholder handle representing an entity scheduled for deferred creation by an `ArchCommandBuffer`.

> A `DeferredEntity` is valid only for the owning `ArchCommandBuffer` batch that created it and becomes invalid once `ArchCommandBuffer.Playback(World)` or `ArchCommandBuffer.Clear()` runs.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DeferredEntity(long bufferId, int index, int version)` | Initializes a deferred entity placeholder bound to one command buffer batch. |
| Property | `BufferId` | Gets the owning command buffer identity. |
| Property | `Index` | Gets the zero-based slot index within the current deferred creation batch. |
| Property | `IsValid` | Gets a value indicating whether this handle was issued by an `ArchCommandBuffer`. |
| Property | `Version` | Gets the command buffer batch version that issued this placeholder. |
| Method | `ToString()` | Inherited documentation. |

### `EcsUpdatePhase` {#type-gframework-ecs-arch-ecsupdatephase}

Defines the ordered execution phases for top-level systems driven by `ArchRuntime`.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Input` | Input sampling and command translation phase. |
| Field | `PostSimulation` | Post-simulation reconciliation and state synchronization phase. |
| Field | `Presentation` | Presentation, rendering bridge, camera, and UI synchronization phase. |
| Field | `PreSimulation` | Pre-simulation preparation phase. |
| Field | `Simulation` | Core gameplay simulation phase (default for systems not implementing `IEcsPhaseSystem`). |

### `IArchWorldRegistry` {#type-gframework-ecs-arch-iarchworldregistry}

Manages named `World` instances alongside a canonical `IArchWorldRegistry.DefaultWorld`.

> Implementations dispose only worlds whose ownership they hold (such as worlds created through `IArchWorldRegistry.GetOrCreateWorld(string, ArchOptions)` or registered with `ownsWorld: true`), leaving borrowed worlds such as a DI-owned default world intact for their external owner.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Count` | Gets the number of currently registered named worlds (excluding `IArchWorldRegistry.DefaultWorld`). |
| Property | `DefaultWorld` | Gets the default Arch `World` associated with this registry. |
| Property | `WorldNames` | Gets a snapshot of all currently registered named world identifiers (excluding `IArchWorldRegistry.DefaultWorld`). |
| Method | `GetOrCreateWorld(string name, ArchOptions options)` | Returns the existing world registered under `name`, or creates and registers a new owned `World` configured by `options`. Returns: The existing or newly created `World` instance. |
| Method | `GetWorld(string name)` | Gets the registered world with the specified `name`. Returns: The registered `World` instance. |
| Method | `RegisterWorld(string name, World world, bool ownsWorld)` | Registers an existing `World` under `name`. |
| Method | `RemoveWorld(string name, bool disposeIfOwned)` | Removes the named world from the registry and optionally disposes it when owned by the registry. Returns: `true` if a world with `name` was removed; otherwise `false`. |
| Method | `TryGetWorld(string name, ref World world)` | Attempts to retrieve the registered world with the specified `name`. Returns: `true` if a world with `name` exists; otherwise `false`. |

### `IEcsPhaseSystem` {#type-gframework-ecs-arch-iecsphasesystem}

Opt-in metadata interface that assigns a top-level Arch system to an `EcsUpdatePhase` and declares whether it continues executing while `ArchRuntime.IsPaused` is `true`.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Phase` | Gets the execution phase in which this system runs. |
| Property | `RunWhilePaused` | Gets a value indicating whether this system continues executing while `ArchRuntime.IsPaused` is `true`. |

### `PhasedArchSystemAdapter<T>` {#type-gframework-ecs-arch-phasedarchsystemadapter-1}

Arch system adapter that participates in `EcsUpdatePhase` scheduling and pause gating.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PhasedArchSystemAdapter(World world, EcsUpdatePhase phase, bool runWhilePaused)` | Arch system adapter that participates in `EcsUpdatePhase` scheduling and pause gating. |
| Property | `Phase` | Inherited documentation. |
| Property | `RunWhilePaused` | Inherited documentation. |
| Method | `ValidatePhase(EcsUpdatePhase phase)` | Validates that the supplied phase is a defined `EcsUpdatePhase` member. Returns: The validated phase value. |

## `GFramework.Ecs.Arch.Extensions` {#ns-gframework-ecs-arch-extensions}

### `ArchExtensions` {#type-gframework-ecs-arch-extensions-archextensions}

Standard composition-root extensions for optional Arch ECS adoption.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AddArch(IServiceCollection services, Action<ArchOptions> configure, SynchronizationContext hostContext, CancellationToken shutdownToken)` | Describes one ECS World and its runtime participant. Returns: The original service collection. |
| Method | `AddArchWorldRegistry(IServiceCollection services, Action<IArchWorldRegistry> configure)` | Registers an `IArchWorldRegistry` backed by the composition root's canonical `World`. Returns: The original service collection. |
