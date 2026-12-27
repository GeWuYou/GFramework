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
| 已记录类型数 | 12 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-ecs-arch)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Ecs.Arch`](#ns-gframework-ecs-arch) | 11 |
| [`GFramework.Ecs.Arch.Extensions`](#ns-gframework-ecs-arch-extensions) | 1 |

## `GFramework.Ecs.Arch` {#ns-gframework-ecs-arch}

### `ArchCommandBuffer` {#type-gframework-ecs-arch-archcommandbuffer}

`public sealed class ArchCommandBuffer`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchCommandBuffer()` | — |
| 属性 | `bool IsEmpty { get; }` | — |
| 属性 | `int Count { get; }` | — |
| 方法 | `DeferredEntity CreateEntity()` | — |
| 方法 | `void Add<T>(DeferredEntity entity, T component)` | — |
| 方法 | `void Add<T>(Entity entity, T component)` | — |
| 方法 | `void Clear()` | — |
| 方法 | `void Create(Action<World, Entity>? configure)` | — |
| 方法 | `void Create<T0, T1, T2, T3>(T0 component0, T1 component1, T2 component2, T3 component3)` | — |
| 方法 | `void Create<T0, T1, T2>(T0 component0, T1 component1, T2 component2)` | — |
| 方法 | `void Create<T0, T1>(T0 component0, T1 component1)` | — |
| 方法 | `void Create<T0>(T0 component0)` | — |
| 方法 | `void Destroy(DeferredEntity entity)` | — |
| 方法 | `void Destroy(Entity entity)` | — |
| 方法 | `void Playback(World world)` | — |
| 方法 | `void Remove<T>(DeferredEntity entity)` | — |
| 方法 | `void Remove<T>(Entity entity)` | — |
| 方法 | `void Set<T>(DeferredEntity entity, T component)` | — |
| 方法 | `void Set<T>(Entity entity, T component)` | — |

### `ArchEcsModule` {#type-gframework-ecs-arch-archecsmodule}

`public sealed class ArchEcsModule`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchEcsModule(ArchOptions? options, bool enabled, SynchronizationContext? hostContext, CancellationToken shutdownToken)` | — |
| 方法 | `void ConfigureServices(IServiceCollection services)` | 继承自基类或接口文档。 |

### `ArchRuntime` {#type-gframework-ecs-arch-archruntime}

`public sealed class ArchRuntime`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchRuntime(World world, IEnumerable<ISystem<float>> systems, ArchOptions? options, ArchCommandBuffer? commandBuffer)` | — |
| 属性 | `ArchCommandBuffer CommandBuffer { get; }` | — |
| 属性 | `bool IsPaused { get; }` | — |
| 方法 | `ArchStatisticsSnapshot? GetStatistics()` | 继承自基类或接口文档。 |
| 方法 | `bool GetPhaseRunWhilePaused(EcsUpdatePhase phase)` | — |
| 方法 | `void FlushCommandBuffer()` | — |
| 方法 | `void Initialize()` | 继承自基类或接口文档。 |
| 方法 | `void Pause()` | — |
| 方法 | `void Resume()` | — |
| 方法 | `void SetPaused(bool paused)` | — |
| 方法 | `void SetPhaseRunWhilePaused(EcsUpdatePhase phase, bool runWhilePaused)` | — |
| 方法 | `void Stop()` | 继承自基类或接口文档。 |
| 方法 | `void Update(float deltaTime)` | — |

### `ArchSystemAdapter<T>` {#type-gframework-ecs-arch-archsystemadapter-1}

`public abstract class ArchSystemAdapter<T>`

Arch 系统适配器 - 通过显式 World 依赖桥接 Arch.System.ISystem&lt;T&gt;

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchSystemAdapter(World world)` | Arch 系统适配器 - 通过显式 World 依赖桥接 Arch.System.ISystem&lt;T&gt; |
| 属性 | `World World { get; }` | 获取调用方拥有的 Arch ECS 世界实例 |
| 方法 | `void Destroy()` | 系统销毁方法 停止后的资源由拥有该实例的 DI provider 或外部调用者释放，不在此处重复 Dispose |
| 方法 | `void Initialize()` | 系统初始化方法 在此方法中使用构造时传入的 World 并调用 Arch 系统的初始化逻辑 |
| 方法 | `void OnAfterUpdate(in T t)` | 更新后处理的受保护虚方法 子类可重写此方法以实现自定义的后处理逻辑 |
| 方法 | `void OnArchDispose()` | Arch 系统资源释放的受保护虚方法 子类可重写此方法以实现自定义的资源清理逻辑 |
| 方法 | `void OnArchInitialize()` | Arch 系统初始化的受保护虚方法 子类可重写此方法以实现自定义的 Arch 系统初始化逻辑 |
| 方法 | `void OnArchStopped()` | — |
| 方法 | `void OnBeforeUpdate(in T t)` | 更新前处理的受保护虚方法 子类可重写此方法以实现自定义的预处理逻辑 |
| 方法 | `void OnUpdate(in T t)` | 受保护虚方法，在系统更新时被调用。 默认实现不执行任何操作，子类可以根据需要选择性地重写此方法以实现具体的系统逻辑。 |
| 方法 | `void Update(in T t)` | 显式实现 Arch.System.ISystem&lt;T&gt; 的主更新方法 调用受保护的虚方法 OnUpdate 以强制子类实现核心更新逻辑 |

### `ArchWorldRegistry` {#type-gframework-ecs-arch-archworldregistry}

`public sealed class ArchWorldRegistry`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ArchWorldRegistry(World defaultWorld, bool ownsDefaultWorld)` | — |
| 属性 | `int Count { get; }` | 继承自基类或接口文档。 |
| 属性 | `IReadOnlyCollection<string> WorldNames { get; }` | 继承自基类或接口文档。 |
| 属性 | `World DefaultWorld { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool RemoveWorld(string name, bool disposeIfOwned)` | 继承自基类或接口文档。 |
| 方法 | `bool TryGetWorld(string name, out World? world)` | 继承自基类或接口文档。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |
| 方法 | `void RegisterWorld(string name, World world, bool ownsWorld)` | 继承自基类或接口文档。 |
| 方法 | `World GetOrCreateWorld(string name, ArchOptions? options)` | 继承自基类或接口文档。 |
| 方法 | `World GetWorld(string name)` | 继承自基类或接口文档。 |

### `ContextRuntimeLifetime` {#type-gframework-ecs-arch-contextruntimelifetime}

`public sealed class ContextRuntimeLifetime`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `ContextRuntimeLifetime(Func<IArchRuntime> runtimeFactory, SynchronizationContext hostContext, CancellationToken shutdownToken)` | — |
| 方法 | `Task InitializeAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task StopAsync(CancellationToken cancellationToken)` | — |
| 方法 | `ValueTask DestroyAsync()` | 继承自基类或接口文档。 |
| 方法 | `ValueTask DisposeAsync()` | 继承自基类或接口文档。 |

### `DeferredEntity` {#type-gframework-ecs-arch-deferredentity}

`public readonly struct DeferredEntity`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool IsValid { get; }` | — |
| 方法 | `string ToString()` | 继承自基类或接口文档。 |

### `EcsUpdatePhase` {#type-gframework-ecs-arch-ecsupdatephase}

`public enum EcsUpdatePhase`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Input` | — |
| 字段 | `PostSimulation` | — |
| 字段 | `Presentation` | — |
| 字段 | `PreSimulation` | — |
| 字段 | `Simulation` | — |

### `IArchWorldRegistry` {#type-gframework-ecs-arch-iarchworldregistry}

`public interface IArchWorldRegistry`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `int Count { get; }` | — |
| 属性 | `IReadOnlyCollection<string> WorldNames { get; }` | — |
| 属性 | `World DefaultWorld { get; }` | — |
| 方法 | `bool RemoveWorld(string name, bool disposeIfOwned)` | — |
| 方法 | `bool TryGetWorld(string name, out World? world)` | — |
| 方法 | `void RegisterWorld(string name, World world, bool ownsWorld)` | — |
| 方法 | `World GetOrCreateWorld(string name, ArchOptions? options)` | — |
| 方法 | `World GetWorld(string name)` | — |

### `IEcsPhaseSystem` {#type-gframework-ecs-arch-iecsphasesystem}

`public interface IEcsPhaseSystem`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `bool RunWhilePaused { get; }` | — |
| 属性 | `EcsUpdatePhase Phase { get; }` | — |

### `PhasedArchSystemAdapter<T>` {#type-gframework-ecs-arch-phasedarchsystemadapter-1}

`public abstract class PhasedArchSystemAdapter<T>`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `PhasedArchSystemAdapter(World world, EcsUpdatePhase phase, bool runWhilePaused)` | — |
| 属性 | `bool RunWhilePaused { get; }` | 继承自基类或接口文档。 |
| 属性 | `EcsUpdatePhase Phase { get; }` | 继承自基类或接口文档。 |

## `GFramework.Ecs.Arch.Extensions` {#ns-gframework-ecs-arch-extensions}

### `ArchExtensions` {#type-gframework-ecs-arch-extensions-archextensions}

`public static class ArchExtensions`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `IServiceCollection AddArch(IServiceCollection services, Action<ArchOptions>? configure, SynchronizationContext? hostContext, CancellationToken shutdownToken)` | — |
| 方法 | `IServiceCollection AddArchWorldRegistry(IServiceCollection services, Action<IArchWorldRegistry>? configure)` | — |
