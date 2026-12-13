---
title: "Domain state (Model)"
description: "Model game and application state as plain C# objects that own invariants and expose read-only views or portable snapshots."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["GameSession", "RunSnapshot", "DodgePreferences", "IBindableProperty<T>", "IReadonlyBindableProperty<T>"]
difficulty: "beginner"
---

# Domain state (Model) {#overview}

In GFramework, a **Model** is an architectural responsibility, not a mandatory framework base class or marker interface. Keep domain state in plain C# classes that enforce their own invariants through explicit domain methods, expose read-only properties or detached snapshots to callers, and hold zero references to Godot nodes, file I/O, or DI containers.

Because models are ordinary C# objects, your core gameplay project can compile without engine packages and every state transition can be tested directly with `new`.

## Separating domain state, snapshots, and presentation state {#state-boundaries}

Keeping three representations distinct avoids leaking persistence schemas or UI widgets into core gameplay rules:

| Representation | Role | Example in `Samples/DodgeTheCreeps.Advanced.Core` | Mutability & dependencies |
| --- | --- | --- | --- |
| **Domain model** | Owns live rules, generation counters, and invariant transitions | `GameSession` | Private/guarded setters; mutated only via domain methods; zero engine or I/O dependencies |
| **Portable snapshot / DTO** | Detached serializable data for saves, checkpoints, or network transfer | `RunSnapshot`, `DodgePreferences` | Plain data properties (no native nodes or engine vectors); validated by [domain rules](./rule.md) |
| **Presentation state** | UI-facing reactive view state (formatted labels, toggles, bindings) | `IBindableProperty<T>` / view models | Derived from domain state or snapshots; updated on the UI/engine thread |

## Reference example: `GameSession` {#example}

`GameSession` in `Samples/DodgeTheCreeps.Advanced.Core` demonstrates a pure domain model. Notice how it tracks `Generation`, `ChangeVersion`, `IsRetired`, `IsCheckpointRetired`, and `HasChanges` exclusively through intent-revealing methods (`Begin`, `MarkChanged`, `MarkSaved`, `Retire`, `MarkCheckpointDeleted`, `RequireStartAllowed`) without touching storage or scene APIs:

<<< ../../Samples/DodgeTheCreeps.Advanced.Core/Gameplay/GameSession.cs

Key design patterns illustrated by `GameSession`:

- **Encapsulated mutation**: Every boolean flag uses `private set`, so callers cannot accidentally set `HasChanges = false` without going through `MarkSaved` or `MarkClean`.
- **Commit-after-effect semantics**: `MarkSaved(snapshot, observedChangeVersion)` and `MarkCheckpointDeleted()` are called by the application service (`RunUseCases`) only *after* storage succeeds, and `HasChanges` compares `_changeVersion != observedChangeVersion` so edits made while an async save was in flight are never silently lost.
- **Explicit guardrails**: `RequireStartAllowed(contentReady, restore)` rejects continuing a retired run *before* any board or file side effect executes.

## Registering models in the composition root {#registration}

Register long-lived session models as standard singletons (or scoped services for per-request workflows) in `ConfigureServices`:

```csharp
using DodgeTheCreeps.Advanced.Core.Gameplay;
using Microsoft.Extensions.DependencyInjection;

services.AddSingleton<GameSession>();
```

No `AddComponent` registration is required unless the model itself participates in startup/shutdown callbacks.

## Key responsibilities and contracts {#contracts}

| Responsibility | Contract | Rationale |
| --- | --- | --- |
| State ownership | Keep setters `private` or `init`; expose methods describing domain transitions | Guarantees invariants cannot be bypassed by callers or views |
| Detached drafts | Provide explicit copy helpers (such as `DodgePreferences.Copy()`) when views edit settings | Canceling a settings dialog never leaves half-edited live state behind |
| Zero I/O and engine types | Never inject `IRunStore`, `IServiceProvider`, or `Godot.Node` into a domain model | Keeps domain logic deterministic and runnable in plain `dotnet test` |
| Reactive observation (optional) | Use `IBindableProperty<T>` / `IReadonlyBindableProperty<T>` only where UI needs live scalar change notifications | Avoids polluting pure domain state with UI coupling when snapshots suffice |

## Common pitfalls {#pitfalls}

::: warning Do not turn models into anemic public-setter bags
When every property has a public setter, invariant checks scatter across views and services. Put rules like `Retire()` and `RequireStartAllowed(...)` directly on the object that owns the state.
:::

::: warning Do not mutate live domain models directly from UI editors
For editable screens such as settings or loadouts, copy the current state into an independent draft (`preferences.Copy()`), validate the draft with a [domain rule](./rule.md), persist it, and commit only after validation and persistence succeed.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Application services (System)","description":"Coordinate domain models with engine and storage ports using constructor injection.","href":"/core/system","badge":"Modeling"},
  {"title":"Domain rules (Rule)","description":"Extract stateless snapshot validation and replaceable policies into pure helpers.","href":"/core/rule","badge":"Modeling"},
  {"title":"Bindable properties","description":"Expose read-only reactive properties when views need live scalar updates.","href":"/core/property","badge":"State"},
  {"title":"Unit testing","description":"Test pure domain models and rules without launching a host or engine.","href":"/tutorials/unit-testing","badge":"Testing"}
]' />
