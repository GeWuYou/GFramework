---
title: "Structure an Advanced Godot Project"
description: "Separate pure C# gameplay rules and use cases from Godot adapters, compose everything in one Architecture, and test rules without Godot."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0) / .NET"
key_apis: ["Architecture", "IAsyncArchitectureHost", "IServiceCollection", "UiService", "SceneRouter", "PauseStackManager", "GodotFileStorage"]
difficulty: "advanced"
---

# Structure an Advanced Godot Project {#overview}

As a Godot game grows past a single prototype, mixing domain rules, save state policies, and Godot `Node` code makes regressions expensive to catch because every test requires launching the engine. `Samples/DodgeTheCreeps.Advanced` demonstrates how to isolate pure C# rules and use cases in an engine-free class library (`DodgeTheCreeps.Advanced.Core`), test them in milliseconds with NUnit, and keep all Godot adapters and container wiring in one explicit composition root.

```mermaid
flowchart LR
    GodotProj["DodgeTheCreeps.Advanced (Godot 4.8 + GFramework)"] --> CoreProj["DodgeTheCreeps.Advanced.Core (Pure C# Rules & Ports)"]
    TestsProj["DodgeTheCreeps.Advanced.Tests (NUnit Unit Tests)"] --> CoreProj
```

## Prerequisites & Goal

- **Prerequisites**: Godot 4.8 .NET (`net10.0`) and the repository .NET SDK.
- **Goal**: Build and run the multi-project sample, inspect how `RunUseCases` coordinates `IRunBoard` and `IRunStore` without referencing Godot or GFramework, and verify both unit tests and headless Godot smoke tests.

## Run the example {#run}

From the repository root, build the mod assemblies, compile the Godot project, import assets, and launch:

```bash
bash scripts/prepare-dodge-advanced-mods.sh
dotnet build Samples/DodgeTheCreeps.Advanced/DodgeTheCreeps.Advanced.csproj -c Debug
godot --headless --editor --path Samples/DodgeTheCreeps.Advanced --import
godot --path Samples/DodgeTheCreeps.Advanced
```

## Organize features {#features}

Split the solution by dependency direction, and organize code inside each project by feature (`Gameplay`, `Progress`, `Settings`, `Content`, `Modding`, `Presentation`, `Composition`):

| Project | Responsibility | External Dependencies |
| --- | --- | --- |
| `DodgeTheCreeps.Advanced.Core` | Game rules (`RunRules`, `SettingsRules`), session policy (`GameSession`), snapshots (`RunSnapshot`), and ports (`IRunBoard`, `IRunStore`) | **None** — zero Godot or GFramework references (enforced by unit test `CoreHasNoEngineOrFrameworkReferences`) |
| `DodgeTheCreeps.Advanced` | Composition root (`AdvancedGameArchitecture`), native UI/scene adapters (`GameBoardAdapter`, `DodgeMenus`), persistence (`SaveService`), settings (`SettingsService`), and content/mod adapters | `GeWuYou.GFramework.Godot`, `GodotSharp` |
| `DodgeTheCreeps.Advanced.Tests` | Fast pure-C# NUnit tests verifying serialization order, save failures, death retirement, and validation rules | NUnit + `DodgeTheCreeps.Advanced.Core` |

`RunUseCases` serializes run mutations behind one `SemaphoreSlim`, validates run generation and snapshot invariants before calling ports, and leaves interactive UI dialogs outside the lock so confirmation prompts never deadlock:

<<< ../../Samples/DodgeTheCreeps.Advanced.Core/Gameplay/RunUseCases.cs{csharp}

## Compose dependencies {#composition}

`AdvancedGameArchitecture` is the **only** place that touches `IServiceCollection` or `IServiceProvider`. Every feature service receives explicit constructor dependencies, startup preloading runs via ordered components (`order: -100`), and `OnStoppingAsync` / `OnStoppedAsync` stop application services before draining native views:

<<< ../../Samples/DodgeTheCreeps.Advanced/Composition/AdvancedGameArchitecture.cs#advanced-composition{csharp}

::: tip Keep Container Access Out of Feature Code
When every service takes concrete interfaces or types through its constructor (for example `RunUseCases(GameSession, IRunBoard, IRunStore)`), you can instantiate any feature directly in unit tests without spinning up a DI container or Godot scene tree.
:::

## Verify behavior {#verify}

Run the fast pure-C# unit test suite (verifying use cases, failure handling, and the zero-engine-dependency boundary):

```bash
dotnet test Samples/DodgeTheCreeps.Advanced.Tests -c Release
```

Then run the native headless smoke flow and pass its printed run ID into `--smoke-continue=<id>` to verify cross-process persistence:

```bash
godot --headless --path Samples/DodgeTheCreeps.Advanced -- --smoke
```

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Test Game Rules and Use Cases", "description": "Explore the unit testing patterns and test doubles in RunUseCasesTests.", "href": "/tutorials/unit-testing", "badge": "Testing" },
  { "title": "Organize a Large Project by Feature", "description": "Review feature-slice layout, port boundaries, and composition root conventions.", "href": "/tutorials/large-project-organization", "badge": "Architecture" },
  { "title": "Architecture Patterns", "description": "Compare dependency organization trade-offs across project sizes.", "href": "/best-practices/architecture-patterns", "badge": "Best Practices" }
]' />
