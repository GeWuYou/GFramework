---
title: "First C# Application (7 Steps)"
description: "Step-by-step walkthrough of Samples/MinimalApp covering environment setup, standard DI, state services, domain rules, use cases, Architecture, and lifecycle components."
packages: ["GeWuYou.GFramework.Core"]
host: ".NET 8/9/10 Console"
key_apis: ["Architecture", "ConfigureServices", "AddComponent", "InitializeAsync", "DestroyAsync", "IInitializable", "IDestroyable"]
difficulty: "beginner"
---

# First C# Application (7 Steps) {#overview}

This seven-step series walks through every file in [`Samples/MinimalApp`](../../../Samples/MinimalApp) so you can see how GFramework builds directly on standard `.NET` dependency injection and logging without forcing framework base classes onto your domain logic.

## How `Samples/MinimalApp` Fits Together {#structure}

```mermaid
flowchart LR
    Program["Program.cs (Entry Point)"] --> PlainDI["ServiceCollection (Plain .NET)"]
    PlainDI --> Greeter["Greeter (ILogger<Greeter>)"]
    Program --> Arch["OrderArchitecture (Composition Root)"]
    Arch --> Proc["OrderProcessor (Use Case)"]
    Proc --> Svc["OrderService (State)"]
    Proc --> Log["ILogger<OrderProcessor>"]
    CoreLife["CoreOnlyLifecycle.cs"] --> Worker["Worker (AddComponent<Worker>)"]
```

## Seven-Step Learning Path {#steps}

| Step | Topic | Source File(s) Covered | Key Concept |
| --- | --- | --- | --- |
| 1 | [Prepare the Environment](./01-environment.md) | `global.json`, `MinimalApp.csproj` | `.NET` SDK verification and minimal package graph |
| 2 | [Understand the Entry Point](./02-project-setup.md) | `Program.cs`, `Greeter.cs` | Comparing plain `.NET` DI vs `Architecture` hosting |
| 3 | [Manage Order State](./03-counter-basic.md) | `OrderService.cs` | Keeping application state framework-free |
| 4 | [Define Domain Rules](./04-model-refactor.md) | `OrderService.cs` (rule evolution) | Protecting invariants and returning read-only snapshots |
| 5 | [Run an Application Use Case](./05-command-system.md) | `OrderProcessor.cs` | Constructor-injected use cases and structured logging |
| 6 | [Compose Dependencies](./06-utility-system.md) | `OrderArchitecture.cs`, `CoreOnlyLifecycle.cs` | Composition root, `ConfigureServices`, and `AddComponent<T>` lifecycle |
| 7 | [Summary & Next Steps](./07-summary.md) | Full `MinimalApp` recap | Transitioning to CQRS, Game, Arch ECS, or Godot 4.8 |

::: tip Prefer a 5-minute overview first?
Run the sample immediately via [Quickstart](../../getting-started/quick-start.md), then return here for the full step-by-step explanation.
:::

Start with [Step 1: Prepare the Environment](./01-environment.md).
