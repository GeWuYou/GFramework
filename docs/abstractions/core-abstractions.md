---
title: "Core contracts"
description: "Reference map for GeWuYou.GFramework.Core.Abstractions namespaces and engine-independent runtime contracts."
packages:
  - "GeWuYou.GFramework.Core.Abstractions"
host: "any-dotnet-netstandard21"
key_apis:
  - "IArchitecture"
  - "IArchitectureModule"
  - "IInitializable"
  - "IAsyncInitializable"
  - "IEventBus"
  - "IResourceManager"
  - "IStore<TState>"
  - "ITimeProvider"
difficulty: "intermediate"
---

# Core contracts {#overview}

`GeWuYou.GFramework.Core.Abstractions` (`netstandard2.1`) defines the engine-independent contracts implemented by `GeWuYou.GFramework.Core`. Reference it directly in shared domain libraries, custom host adapters, or unit test doubles when you do not need concrete runtime implementations.

```bash
dotnet add package GeWuYou.GFramework.Core.Abstractions
```

**Package dependencies**: `Microsoft.Extensions.DependencyInjection.Abstractions` and `Microsoft.Extensions.Logging.Abstractions`.

## Namespace & interface map {#namespace-map}

| Namespace (`GFramework.Core.Abstractions.*`) | Key public contracts | Typical consumer |
| --- | --- | --- |
| `.Architectures` | `IArchitecture`, `IArchitectureModule`, `IArchitectureConfiguration`, `IAsyncArchitectureHost`, `ArchitecturePhaseChangedEventArgs` | Composition roots, reusable feature modules, host bridges |
| `.Lifecycle` | `IInitializable`, `IDestroyable`, `ILifecycle`, `IAsyncInitializable`, `IAsyncDestroyable`, `IAsyncLifecycle` | Domain services, models, and systems with startup/teardown hooks |
| `.Events` | `IEventBus`, `IEvent`, `EventContext<T>`, `EventPropagation`, `IEventFilter<T>`, `IEventStatistics` | Synchronous decoupled publish/subscribe communication |
| `.Property` | `IBindableProperty<T>`, `IReadonlyBindableProperty<T>` | Observable reactive state exposed to UI or presentation layers |
| `.State` | `IState`, `IAsyncState`, `IStateMachine` | High-level application/gameplay mode transitions |
| `.StateManagement` | `IStore<TState>`, `IReadonlyStore<TState>`, `IReducer<TState, TAction>`, `IStoreMiddleware<TState>`, `IStateSelector<TState, TResult>`, `IStoreBuilder<TState>` | Redux-style immutable shared state with selectors and middleware |
| `.Coroutine` | `IYieldInstruction`, `ITimeSource`, `ICoroutineCancellationSource`, `ICoroutineStatistics`, `CoroutineExecutionStage`, `CoroutineFailurePolicy`, `CoroutinePriority` | Frame-paced cooperative routines independent of engine timers |
| `.Pause` | `IPauseStackManager`, `IPauseHandler`, `PauseGroup`, `PauseToken`, `PauseStateChangedEventArgs` | Nested pause stacks scoped by simulation/audio/UI group |
| `.Resource` | `IResourceManager`, `IResourceHandle<T>`, `IResourceLoader<T>`, `IResourceReleaseStrategy` | Reference-counted resource leases and custom asset loaders |
| `.Pool` | `IObjectPoolSystem<TKey, TValue>`, `IPoolableObject`, `PoolStatistics` | Pooled allocations and reusable gameplay objects |
| `.Localization` | `ILocalizationService`, `ITableLocalizationService`, `LocaleChangedEventArgs`, `ILocalizationTable`, `ILocalizationString`, `ILocalizationFormatter`, `LocalizedMessage`, `LocalizedMessageArg` | Engine-neutral unified localization contracts and structured arguments |
| `.Logging` | `ILogAppender`, `ILogFormatter`, `ILogFilter`, `LogEntry` | Custom log sinks (such as Godot console appenders) |
| `.Storage` | `IStorage` | Basic key/path persistence abstraction |
| `.Serializer` | `ISerializer`, `IRuntimeTypeSerializer` | Pluggable serialization formats |
| `.Time` | `ITimeProvider` | Deterministic virtual/test clocks |
| `.Concurrency` | `IAsyncKeyLockManager`, `IAsyncLockHandle`, `LockInfo`, `LockStatistics` | Per-key async mutual exclusion (for example per-slot save locking) |
| `.Bases` & `.Registries` & `.Versioning` | `IPrioritized`, `PriorityGroup`, `IHasKey<TKey>`, `IRegistry<TKey, TValue>`, `IVersioned` | Priority ordering, keyed registries, and schema/data versioning |
| `.Utility.Numeric` | `INumericDisplayFormatter`, `INumericFormatRule`, `NumericFormatOptions`, `NumericDisplayStyle` | Compact/localized numeric display formatting |

## Contract design conventions {#conventions}

- **Read-only exposure**: Prefer exposing `IReadonlyBindableProperty<T>` or `IReadonlyStore<TState>` across module boundaries so only the owning system mutates state.
- **Explicit disposal ownership**: `IResourceHandle<T>`, `IAsyncLockHandle`, and `IEventBus.Subscribe(...)` / `IPauseStackManager.PauseScope(...)` return `IDisposable` handles that must be captured and disposed (enforced by `GF_Life_001` and `GF_Life_002`).
- **No CQRS transitively**: CQRS contracts live in `GeWuYou.GFramework.Cqrs.Abstractions` (`GFramework.Cqrs.Abstractions.Cqrs`), keeping `Core.Abstractions` focused on core lifecycle and runtime infrastructure.

## Related pages {#related}

- [Core framework overview](../core/index.md)
- [Abstractions overview](./index.md)
- [CQRS requests, notifications, and streams](../core/cqrs.md)
