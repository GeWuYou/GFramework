---
title: "Application services (System)"
description: "Coordinate complete user workflows across domain state and explicit host ports using constructor-injected plain C# services."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["RunUseCases", "IRunBoard", "IRunStore", "AddSingleton", "AddScoped", "AddComponent"]
difficulty: "beginner"
---

# Application services (System) {#overview}

In GFramework, an **Application Service** (often called a **System** in game architecture) is a plain C# class that orchestrates one cohesive set of user operations—such as starting a run, saving a checkpoint, retiring a finished run, or applying player settings.

No framework base class or system marker interface is required. Declare domain models and external ports (`IRunBoard`, `IRunStore`, `IEventBus`, `ILogger<T>`) in the constructor, let the composition root wire concrete adapters, and register the service with standard DI (`AddSingleton` / `AddScoped`). Only add `AddComponent` when the service genuinely needs `Initialize` / `Destroy` lifecycle hooks.

## Ports and adapters boundary {#ports-and-adapters}

Application services sit between callers (UI views, CLI commands, network endpoints) and host-specific adapters (Godot scenes, file storage, audio servers):

```mermaid
flowchart LR
    Caller["UI / Input / Host Trigger"] --> UseCase["Application Service: RunUseCases"]
    UseCase --> Model["Domain Model: GameSession"]
    UseCase --> Rules["Domain Rules: RunRules"]
    UseCase --> BoardPort["Port: IRunBoard"]
    UseCase --> StorePort["Port: IRunStore"]
    BoardPort -. "Implemented by host" .-> GodotBoard["Godot Scene Adapter"]
    StorePort -. "Implemented by host" .-> FileStore["File Persistence Adapter"]
```

Because `RunUseCases` depends only on `IRunBoard` and `IRunStore` interfaces, the entire workflow can be unit-tested in milliseconds with lightweight in-memory fakes.

## Reference example: `RunUseCases` {#example}

`Samples/DodgeTheCreeps.Advanced.Core/Gameplay/RunUseCases.cs` demonstrates production-grade application service design: constructor injection of `GameSession`, `IRunBoard`, and `IRunStore`; an operation gate (`SemaphoreSlim`) that serializes conflicting mutations (`StartAsync`, `SaveAsync`, `RetireAsync`, `LeaveAsync`); generation checking so stale queued operations cannot mutate a newer run; and `IDisposable` cleanup owned by DI.

<<< ../../Samples/DodgeTheCreeps.Advanced.Core/Gameplay/RunUseCases.cs

Notice how `RunUseCases` coordinates effects in strict safety order:

1. **Validate before I/O**: `StartAsync` calls `session.RequireStartAllowed(contentReady, restore)` before loading storage or preparing a board.
2. **Validate before commit**: `SaveAsync` captures `snapshot = board.Capture()`, validates it with `RunRules.ValidateSnapshot(snapshot)`, awaits `store.SaveAsync(...)`, and only then calls `session.MarkSaved(...)`.
3. **Fail-safe retirement**: `RetireAsync` calls `session.Retire()` *before* `store.RetireAsync(...)`, so even if disk deletion fails, the ended run cannot be continued in-memory; `session.MarkCheckpointDeleted()` runs only after storage confirms deletion.

## Choosing direct calls vs events vs CQRS {#communication-choice}

| Mechanism | When to use it | Caller awaits result? | Pipeline support |
| --- | --- | --- | --- |
| **Direct service method** (`runUseCases.SaveAsync(ct)`) | Default for routine user actions and cohesive workflows | Yes (`Task` / `ValueTask`) | Explicit code inside the service |
| **Synchronous event bus** (`IEventBus.Publish`) | Broadcasting a fact to zero or more decoupled observers on the same thread | No (synchronous void) | Priority & `EventPropagation` |
| **CQRS runtime** (`ICqrsRuntime.SendAsync`) | Cross-cutting pipelines (logging, telemetry, validation, scoped transactions) or decoupled command/query dispatch | Yes (`ValueTask<TResponse>`) | `IPipelineBehavior<TRequest, TResponse>` |

## Key responsibilities and contracts {#contracts}

| Responsibility | Contract | Notes |
| --- | --- | --- |
| Dependency wiring | Constructor injection only; never inject `IServiceProvider` (`GF_Arch_002`) | Register in composition root via `AddSingleton` or `AddScoped` |
| Concurrency safety | Serialize mutually exclusive async operations (e.g., `SemaphoreSlim` + generation guard) | Prevents overlapping save/retire/leave races |
| Cancellation propagation | Accept and forward `CancellationToken` to every awaited port call | Keep cancellation responsive during navigation or host shutdown |
| Resource cleanup | Implement `IDisposable` / `IAsyncDisposable` if owning primitives like `SemaphoreSlim` | DI container disposes container-created services automatically |

## Common pitfalls {#pitfalls}

::: warning Do not commit domain state before external I/O succeeds
If you call `session.MarkSaved(...)` before `await store.SaveAsync(...)`, a disk write failure leaves the in-memory session claiming the run is safely saved. Update domain state after the port confirms success (unless the domain invariant intentionally requires preemptive retirement like `session.Retire()`).
:::

::: warning Avoid god-services that combine unrelated domains
Split workflows along domain boundaries (for example, `RunUseCases` for survival runs vs a dedicated settings service for `DodgePreferences`). Keep each service focused on one coherent state boundary.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Domain state (Model)","description":"See how GameSession protects invariants without I/O or engine dependencies.","href":"/core/model","badge":"Modeling"},
  {"title":"Domain rules (Rule)","description":"Keep snapshot validation and replaceable formulas pure and deterministic.","href":"/core/rule","badge":"Modeling"},
  {"title":"Write requests (Command)","description":"Wrap write use cases in CQRS IRequest handlers when you need shared pipelines.","href":"/core/command","badge":"Messaging"},
  {"title":"Synchronous event bus","description":"Notify independent observers after a service commits a state change.","href":"/core/events","badge":"Messaging"}
]' />
