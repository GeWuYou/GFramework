---
title: "Service and node dependencies"
description: "Use constructor injection for services, explicit initialization methods for engine-created nodes, and GF_Arch_002 to enforce the composition-root boundary."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions", "GeWuYou.GFramework.Analyzers"]
host: "any-dotnet"
key_apis: ["IArchitecture.Services", "IServiceProvider", "IServiceScopeFactory", "IKeyedServiceProvider", "GF_Arch_002"]
difficulty: "beginner"
---

# Service and node dependencies {#overview}

GFramework rejects the Service Locator anti-pattern. Application services, domain models, CQRS handlers, and UI views should never query `IArchitecture.Services` or inject `IServiceProvider` to fetch collaborators dynamically. Instead, keep all container resolution strictly inside the **composition root**, and pass concrete dependencies explicitly through constructors (for DI-created classes) or initialization methods (for engine-created nodes).

## Why constructor injection beats service locator {#why-constructor-injection}

| Aspect | Constructor injection | Service locator (`IServiceProvider` / `IArchitecture.Services`) |
| --- | --- | --- |
| Dependency visibility | Every collaborator is declared in the constructor signature | Dependencies are hidden inside method bodies |
| Startup verification | `ValidateOnBuild = true` catches missing registrations at boot | Missing dependencies fail late when a code path finally executes |
| Unit testing | Instantiate directly with `new MyService(fakeStore, fakeBoard)` | Requires building or mocking a DI container for every test |
| Layer isolation | Domain assemblies need zero reference to DI or `Architecture` | Couples business types to container abstractions |

```mermaid
flowchart LR
    subgraph Root["Composition Root (Allowed: Architecture / IArchitectureModule / IAsyncArchitectureHost)"]
        DI["IServiceCollection & Architecture.Services"]
    end

    subgraph App["Application & Domain (No IServiceProvider — GF_Arch_002)"]
        Svc["RunUseCases(GameSession, IRunBoard, IRunStore)"]
        Model["GameSession"]
    end

    subgraph Views["Engine-Created Nodes / Views"]
        Node["HudView.Bind(state, onSaveClicked)"]
    end

    DI -- "Constructor injection" --> Svc
    Svc --> Model
    DI -- "Explicit Bind / Initialize after IsReady" --> Node
```

## Long-lived dependencies vs operation data {#dependency-vs-data}

- **Constructor parameters**: Declare long-lived collaborators and ports (`GameSession`, `IRunStore`, `IEventBus`, `ILogger<T>`) that the service needs across its lifetime.
- **Method parameters**: Pass per-operation inputs (`arenaId`, `snapshot`, `CancellationToken`) into individual methods instead of mutating shared context fields on the service.

## Enforcing the boundary with `GF_Arch_002` {#gf-arch-002}

Install `GeWuYou.GFramework.Analyzers` to enforce composition-root discipline at compile time. Whenever `GFramework.Core.Abstractions` is referenced, `CompositionRootAnalyzer` activates rule `GF_Arch_002` automatically and reports a warning if non-composition-root code:

1. Accesses `IArchitecture.Services`.
2. Declares fields, properties, or method/constructor parameters typed as `IServiceProvider`, `IServiceScopeFactory`, or `IKeyedServiceProvider`.
3. Invokes container resolution methods (`GetService`, `GetRequiredService`, `GetKeyedService`, `GetRequiredKeyedService`, `GetServices`, `GetKeyedServices`, `CreateScope`, or `CreateAsyncScope`).

`GF_Arch_002` automatically permits container access inside:

- Subclasses of `Architecture`
- Implementations of `IArchitectureModule` and `IAsyncArchitectureHost`
- `IServiceCollection` extension methods
- Files explicitly marked `gframework_arch.composition_root = true` in `.editorconfig` (for example, `Program.cs`, scene bootstrap scripts, or integration test helpers)

```ini
# .editorconfig
[**/Composition/**.cs]
gframework_arch.composition_root = true
```

## Wiring engine-created nodes (Godot) {#engine-nodes}

Game engines like Godot instantiate `Node` scenes using parameterless constructors, so standard DI constructor injection cannot run when the scene tree creates a node. Instead, let the scene's composition root resolve services once `Architecture.IsReady` is `true`, and pass narrow interfaces or callbacks into an explicit `Bind` / `Initialize` method on the node:

```csharp
using System;
using System.Threading;
using System.Threading.Tasks;

// Engine-created view: depends only on explicit data and action delegates, never IServiceProvider.
public sealed class HudController
{
    private Func<CancellationToken, Task>? _saveAction;

    public void Bind(Func<CancellationToken, Task> saveAction)
    {
        _saveAction = saveAction ?? throw new ArgumentNullException(nameof(saveAction));
    }

    public Task OnSaveButtonPressedAsync(CancellationToken cancellationToken)
    {
        if (_saveAction is null)
            throw new InvalidOperationException("HudController must be bound before receiving input.");
        return _saveAction(cancellationToken);
    }
}
```

In the host composition root (after `await architecture.InitializeAsync()`):

```csharp
var runUseCases = architecture.Services.GetRequiredService<RunUseCases>();
hudController.Bind(ct => runUseCases.SaveAsync(ct));
```

## Key API and contracts {#api-reference}

| API / Diagnostic | Package | Responsibility | Constraint |
| --- | --- | --- | --- |
| `IArchitecture.Services` | `GeWuYou.GFramework.Core.Abstractions` | Guarded root `IServiceProvider` (also `IKeyedServiceProvider`) | Use only inside composition roots; throws during `Configuring` and external `Stopping` |
| `GF_Arch_002` | `GeWuYou.GFramework.Analyzers` | Compile-time guard against Service Locator outside composition roots | Active by default when `GFramework.Core.Abstractions` is referenced; configurable via `.editorconfig` |
| `gframework_arch.composition_root` | `.editorconfig` option | Marks explicit host entry files or test harnesses as composition roots | Keep restricted to true entrypoints—never enable globally across domain folders |

## Common pitfalls {#pitfalls}

::: danger Never store `IArchitecture` or `IServiceProvider` in a static global
A static `App.Services` accessor bypasses constructor clarity, makes parallel tests interfere with each other, and hides disposal windows. Keep one `Architecture` instance owned by the host and wire collaborators explicitly.
:::

::: warning Do not pass `Architecture` into views just to resolve two services
Passing the whole container to a UI node turns every view into an implicit composition root. Pass only the specific use-case interface, read-only state, or callback delegate that the view actually requires.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Application services (System)","description":"See how RunUseCases receives GameSession, IRunBoard, and IRunStore via constructor injection.","href":"/core/system","badge":"Modeling"},
  {"title":"Analyzers","description":"Configure GF_Arch_001, GF_Arch_002, and layer boundary rules in .editorconfig.","href":"/analyzers/index","badge":"Diagnostics"},
  {"title":"Dependency injection","description":"Review Singleton, Scoped, Transient, and IServiceScopeFactory ownership.","href":"/core/ioc","badge":"Composition"},
  {"title":"Advanced Godot project tutorial","description":"Walk through scene composition and explicit node binding in Godot 4.8.","href":"/tutorials/godot-advanced-project","badge":"Tutorial"}
]' />
