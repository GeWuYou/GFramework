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
| Documented Types | 12 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-ecs-arch) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Ecs.Arch`](#ns-gframework-ecs-arch) | 11 |
| [`GFramework.Ecs.Arch.Extensions`](#ns-gframework-ecs-arch-extensions) | 1 |

## `GFramework.Ecs.Arch` {#ns-gframework-ecs-arch}

### `ArchCommandBuffer` {#type-gframework-ecs-arch-archcommandbuffer}

`public sealed class ArchCommandBuffer`

Records deferred Arch structural changes safely while iterating queries and replays them in FIFO order during `ArchCommandBuffer.Playback(World)`.

> All operations use statically compiled generic delegates with no runtime reflection, preserving full NativeAOT and trimming compatibility. During playback, `ArchCommandBuffer.Destroy(Entity)`, `ArchCommandBuffer.Add<T>(Entity, TMethod)`, `ArchCommandBuffer.Set<T>(Entity, TMethod)`, and `ArchCommandBuffer.Remove<T>(Entity)` guard against dead entities so earlier structural commands in the same batch never crash later commands.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchCommandBuffer()` | — |
| Property | `bool IsEmpty { get; }` | Gets a value indicating whether no commands are currently queued. |
| Property | `int Count { get; }` | Gets the number of queued commands waiting for `ArchCommandBuffer.Playback(World)`. |
| Method | `DeferredEntity CreateEntity()` | Queues creation of an empty entity and returns a `DeferredEntity` handle that can be referenced by subsequent commands in the same batch. Returns: A placeholder handle valid until the next `ArchCommandBuffer.Playback(World)` or `ArchCommandBuffer.Clear()` call. |
| Method | `void Add<T>(DeferredEntity entity, T component)` | Queues adding `component` to a deferred entity created earlier in the same batch. |
| Method | `void Add<T>(Entity entity, T component)` | Queues adding `component` to `entity`. Updates the existing component if already present, and no-ops if the entity is no longer alive. |
| Method | `void Clear()` | Discards all queued commands and invalidates all `DeferredEntity` handles from the current batch. |
| Method | `void Create(Action<World, Entity>? configure)` | Queues creation of an empty entity and optionally invokes `configure` on the created entity during playback. |
| Method | `void Create<T0, T1, T2, T3>(T0 component0, T1 component1, T2 component2, T3 component3)` | Queues creation of an entity with four initial components. |
| Method | `void Create<T0, T1, T2>(T0 component0, T1 component1, T2 component2)` | Queues creation of an entity with three initial components. |
| Method | `void Create<T0, T1>(T0 component0, T1 component1)` | Queues creation of an entity with two initial components. |
| Method | `void Create<T0>(T0 component0)` | Queues creation of an entity with one initial component. |
| Method | `void Destroy(DeferredEntity entity)` | Queues destruction of a deferred entity created earlier in the same batch. |
| Method | `void Destroy(Entity entity)` | Queues destruction of `entity`. No-ops during playback if the entity is no longer alive. |
| Method | `void Playback(World world)` | Executes all queued commands against `world` in FIFO order. |
| Method | `void Remove<T>(DeferredEntity entity)` | Queues removal of component `T` from a deferred entity created earlier in the same batch. |
| Method | `void Remove<T>(Entity entity)` | Queues removal of component `T` from `entity`. No-ops during playback if the entity is not alive or does not have component `T`. |
| Method | `void Set<T>(DeferredEntity entity, T component)` | Queues replacing `component` on a deferred entity created earlier in the same batch. |
| Method | `void Set<T>(Entity entity, T component)` | Queues replacing `component` on `entity`. No-ops during playback if the entity is not alive or does not currently have component `T`. |

### `ArchEcsModule` {#type-gframework-ecs-arch-archecsmodule}

`public sealed class ArchEcsModule`

Configuration-only adapter joining the native runtime to one Architecture provider.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchEcsModule(ArchOptions? options, bool enabled, SynchronizationContext? hostContext, CancellationToken shutdownToken)` | Configuration-only adapter joining the native runtime to one Architecture provider. |
| Method | `void ConfigureServices(IServiceCollection services)` | Inherited documentation. |

### `ArchRuntime` {#type-gframework-ecs-arch-archruntime}

`public sealed class ArchRuntime`

Host-driven native Arch execution, independent of Architecture and DI.

> This object borrows its World and systems. It never disposes them. DI owns factory/type registrations; direct callers stop this runtime before disposing systems and then the World. A Group is one root owner of its children and must not share owning registrations for those children. Systems are ordered stably by (`EcsUpdatePhase`, `IPrioritized.Priority`, registration order). Any commands queued into `ArchRuntime.CommandBuffer` are automatically played back at each `EcsUpdatePhase` boundary.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchRuntime(World world, IEnumerable<ISystem<float>> systems, ArchOptions? options, ArchCommandBuffer? commandBuffer)` | Captures ordered native systems and the statistics policy without starting business work. |
| Property | `ArchCommandBuffer CommandBuffer { get; }` | Gets the deferred command buffer automatically played back after each `EcsUpdatePhase`. |
| Property | `bool IsPaused { get; }` | Gets a value indicating whether the runtime is currently paused. |
| Method | `ArchStatisticsSnapshot? GetStatistics()` | Inherited documentation. |
| Method | `bool GetPhaseRunWhilePaused(EcsUpdatePhase phase)` | Gets whether `phase` is configured to run while `ArchRuntime.IsPaused` is `true`. Returns: `true` if the phase runs while paused; otherwise `false`. |
| Method | `void FlushCommandBuffer()` | Manually plays back any pending commands queued in `ArchRuntime.CommandBuffer` against the borrowed world. |
| Method | `void Initialize()` | Inherited documentation. |
| Method | `void Pause()` | Pauses execution of systems whose phase and `IEcsPhaseSystem.RunWhilePaused` policy do not opt into running while paused. |
| Method | `void Resume()` | Resumes normal execution of all scheduled phases and systems. |
| Method | `void SetPaused(bool paused)` | Sets whether the runtime is paused. |
| Method | `void SetPhaseRunWhilePaused(EcsUpdatePhase phase, bool runWhilePaused)` | Configures whether all systems in `phase` continue executing while `ArchRuntime.IsPaused` is `true`. |
| Method | `void Stop()` | Inherited documentation. |
| Method | `void Update(float deltaTime)` | Executes all scheduled `EcsUpdatePhase` groups in ascending order (running BeforeUpdate, Update, and AfterUpdate per phase and flushing `ArchRuntime.CommandBuffer` at each phase boundary). |

### `ArchSystemAdapter<T>` {#type-gframework-ecs-arch-archsystemadapter-1}

`public abstract class ArchSystemAdapter<T>`

> Receives the owning world's explicit dependency; the adapter never resolves a container.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchSystemAdapter(World world)` | — |
| Property | `World World { get; }` | — |
| Method | `void Destroy()` | — |
| Method | `void Initialize()` | — |
| Method | `void OnAfterUpdate(in T t)` | — |
| Method | `void OnArchDispose()` | — |
| Method | `void OnArchInitialize()` | — |
| Method | `void OnArchStopped()` | Stops game work without disposing the world or dependencies owned by the provider. |
| Method | `void OnBeforeUpdate(in T t)` | — |
| Method | `void OnUpdate(in T t)` | — |
| Method | `void Update(in T t)` | — |

### `ArchWorldRegistry` {#type-gframework-ecs-arch-archworldregistry}

`public sealed class ArchWorldRegistry`

Thread-safe registry managing named Arch `World` instances alongside a default `World`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchWorldRegistry(World defaultWorld, bool ownsDefaultWorld)` | Thread-safe registry managing named Arch `World` instances alongside a default `World`. |
| Property | `int Count { get; }` | Inherited documentation. |
| Property | `IReadOnlyCollection<string> WorldNames { get; }` | Inherited documentation. |
| Property | `World DefaultWorld { get; }` | Inherited documentation. |
| Method | `bool RemoveWorld(string name, bool disposeIfOwned)` | Inherited documentation. |
| Method | `bool TryGetWorld(string name, out World? world)` | Inherited documentation. |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void RegisterWorld(string name, World world, bool ownsWorld)` | Inherited documentation. |
| Method | `World GetOrCreateWorld(string name, ArchOptions? options)` | Inherited documentation. |
| Method | `World GetWorld(string name)` | Inherited documentation. |

### `ContextRuntimeLifetime` {#type-gframework-ecs-arch-contextruntimelifetime}

`public sealed class ContextRuntimeLifetime`

Activates, initializes, and stops an `IArchRuntime` on an explicit host `SynchronizationContext` with cooperative `CancellationToken` support on both startup and shutdown.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ContextRuntimeLifetime(Func<IArchRuntime> runtimeFactory, SynchronizationContext hostContext, CancellationToken shutdownToken)` | Activates, initializes, and stops an `IArchRuntime` on an explicit host `SynchronizationContext` with cooperative `CancellationToken` support on both startup and shutdown. |
| Method | `Task InitializeAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task StopAsync(CancellationToken cancellationToken)` | Stops the initialized runtime on the owning host context with cooperative cancellation. Returns: A task that completes when the runtime has stopped or when waiting is canceled. |
| Method | `ValueTask DestroyAsync()` | Inherited documentation. |
| Method | `ValueTask DisposeAsync()` | Inherited documentation. |

### `DeferredEntity` {#type-gframework-ecs-arch-deferredentity}

`public readonly struct DeferredEntity`

Opaque placeholder handle representing an entity scheduled for deferred creation by an `ArchCommandBuffer`.

> A `DeferredEntity` is valid only for the owning `ArchCommandBuffer` batch that created it and becomes invalid once `ArchCommandBuffer.Playback(World)` or `ArchCommandBuffer.Clear()` runs.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsValid { get; }` | Gets a value indicating whether this handle was issued by an `ArchCommandBuffer`. |
| Method | `string ToString()` | Inherited documentation. |

### `EcsUpdatePhase` {#type-gframework-ecs-arch-ecsupdatephase}

`public enum EcsUpdatePhase`

Defines the ordered execution phases for top-level systems driven by `ArchRuntime`.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Input` | Input sampling and command translation phase. |
| Field | `PostSimulation` | Post-simulation reconciliation and state synchronization phase. |
| Field | `Presentation` | Presentation, rendering bridge, camera, and UI synchronization phase. |
| Field | `PreSimulation` | Pre-simulation preparation phase. |
| Field | `Simulation` | Core gameplay simulation phase (default for systems not implementing `IEcsPhaseSystem`). |

### `IArchWorldRegistry` {#type-gframework-ecs-arch-iarchworldregistry}

`public interface IArchWorldRegistry`

Manages named `World` instances alongside a canonical `IArchWorldRegistry.DefaultWorld`.

> Implementations dispose only worlds whose ownership they hold (such as worlds created through `IArchWorldRegistry.GetOrCreateWorld(string, ArchOptions)` or registered with `ownsWorld: true`), leaving borrowed worlds such as a DI-owned default world intact for their external owner.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int Count { get; }` | Gets the number of currently registered named worlds (excluding `IArchWorldRegistry.DefaultWorld`). |
| Property | `IReadOnlyCollection<string> WorldNames { get; }` | Gets a snapshot of all currently registered named world identifiers (excluding `IArchWorldRegistry.DefaultWorld`). |
| Property | `World DefaultWorld { get; }` | Gets the default Arch `World` associated with this registry. |
| Method | `bool RemoveWorld(string name, bool disposeIfOwned)` | Removes the named world from the registry and optionally disposes it when owned by the registry. Returns: `true` if a world with `name` was removed; otherwise `false`. |
| Method | `bool TryGetWorld(string name, out World? world)` | Attempts to retrieve the registered world with the specified `name`. Returns: `true` if a world with `name` exists; otherwise `false`. |
| Method | `void RegisterWorld(string name, World world, bool ownsWorld)` | Registers an existing `World` under `name`. |
| Method | `World GetOrCreateWorld(string name, ArchOptions? options)` | Returns the existing world registered under `name`, or creates and registers a new owned `World` configured by `options`. Returns: The existing or newly created `World` instance. |
| Method | `World GetWorld(string name)` | Gets the registered world with the specified `name`. Returns: The registered `World` instance. |

### `IEcsPhaseSystem` {#type-gframework-ecs-arch-iecsphasesystem}

`public interface IEcsPhaseSystem`

Opt-in metadata interface that assigns a top-level Arch system to an `EcsUpdatePhase` and declares whether it continues executing while `ArchRuntime.IsPaused` is `true`.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool RunWhilePaused { get; }` | Gets a value indicating whether this system continues executing while `ArchRuntime.IsPaused` is `true`. |
| Property | `EcsUpdatePhase Phase { get; }` | Gets the execution phase in which this system runs. |

### `PhasedArchSystemAdapter<T>` {#type-gframework-ecs-arch-phasedarchsystemadapter-1}

`public abstract class PhasedArchSystemAdapter<T>`

Arch system adapter that participates in `EcsUpdatePhase` scheduling and pause gating.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PhasedArchSystemAdapter(World world, EcsUpdatePhase phase, bool runWhilePaused)` | Arch system adapter that participates in `EcsUpdatePhase` scheduling and pause gating. |
| Property | `bool RunWhilePaused { get; }` | Inherited documentation. |
| Property | `EcsUpdatePhase Phase { get; }` | Inherited documentation. |

## `GFramework.Ecs.Arch.Extensions` {#ns-gframework-ecs-arch-extensions}

### `ArchExtensions` {#type-gframework-ecs-arch-extensions-archextensions}

`public static class ArchExtensions`

Standard composition-root extensions for optional Arch ECS adoption.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IServiceCollection AddArch(IServiceCollection services, Action<ArchOptions>? configure, SynchronizationContext? hostContext, CancellationToken shutdownToken)` | Describes one ECS World and its runtime participant. Returns: The original service collection. |
| Method | `IServiceCollection AddArchWorldRegistry(IServiceCollection services, Action<IArchWorldRegistry>? configure)` | Registers an `IArchWorldRegistry` backed by the composition root's canonical `World`. Returns: The original service collection. |
