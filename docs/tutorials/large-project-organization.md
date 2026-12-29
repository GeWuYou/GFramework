---
title: "Organize a Game Project by Feature"
description: "Structure large GFramework and Godot solutions into feature slices, engine-free Core libraries, explicit ports, and a single composition root."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot"]
host: "Godot 4.8 .NET (net10.0) / .NET"
key_apis: ["Architecture", "IAsyncArchitectureHost", "IServiceCollection"]
difficulty: "advanced"
---

# Organize a Game Project by Feature {#overview}

Organizing a growing game project by technical layer alone (`Scripts/Models`, `Scripts/Systems`, `Scripts/Views`) scatters every single feature across half a dozen folders and makes dependencies hard to trace. Organizing by **feature slices** — paired with a strict dependency boundary between pure C# domain code and Godot adapters — keeps related code together and preserves fast unit tests as the team and feature count grow.

```mermaid
flowchart TD
    Root["Composition Root (AdvancedGameArchitecture)"] --> Features["Feature Adapters (Gameplay / Progress / Settings / Content / Modding / Presentation)"]
    Features --> Core["Pure C# Domain Library (Rules / Session / Snapshots / Ports)"]
    Features --> Engine["Godot 4.8 .NET & GFramework.Godot Adapters"]
    Tests["Unit Tests (NUnit)"] --> Core
```

## Recommended Solution Layout

Modeled directly on `Samples/DodgeTheCreeps.Advanced`, split your solution into three focused projects:

```text
MyGame/
├── MyGame.Core/                  # net10.0 (or multi-targeted); ZERO Godot or GFramework refs
│   ├── Gameplay/                 # Rules, GameSession, RunSnapshot, RunUseCases, IRunBoard
│   ├── Progress/                 # IRunStore, migration invariants
│   └── Settings/                 # Preferences DTO, SettingsRules
├── MyGame.Godot/                 # Godot 4.8 .NET (net10.0) + GeWuYou.GFramework.Godot
│   ├── Composition/              # Single Architecture composition root + grouped service records
│   ├── Gameplay/                 # DodgeWorld, DodgePlayer, GameBoardAdapter, GameSceneFactory
│   ├── Presentation/             # Menus, HUD, GamePresentationState
│   ├── Progress/                 # SaveService (adapts DodgeSaveStore / JsonSaveDocumentCodec to IRunStore)
│   ├── Settings/                 # SettingsService (adapts GodotSettings & audio/graphics)
│   └── Content/                  # Content packs & selection services
└── MyGame.Tests/                 # Fast pure-C# NUnit tests targeting MyGame.Core
    └── RunUseCasesTests.cs
```

## Four Rules That Keep Large Projects Maintainable

1. **One composition root**: Only `Composition/*Architecture.cs` touches `IServiceCollection` or `IServiceProvider`. Every feature receives explicit constructor parameters so dependencies are obvious at a glance.
2. **Group cohesive constructor dependencies**: When a host orchestrator (like `GameApplication`) coordinates many features, group related dependencies into small immutable records (`GameRuntimeServices`, `GameFeatureServices`, `RunServices`) instead of passing 15 loose arguments or falling back to a service locator.
3. **Define ports only at real boundaries**: Create interfaces (`IRunBoard`, `IRunStore`) where a pure C# use case crosses into Godot nodes, filesystem I/O, or external networks — not for every single internal class.
4. **Verify dependency direction automatically**: Keep a unit test checking `Assembly.GetReferencedAssemblies()` on `MyGame.Core` so no `Godot*` or `GFramework*` reference slips into domain code during a rushed PR.

## Verification

Inspect and run the full reference layout in `Samples/DodgeTheCreeps.Advanced`:

```bash
dotnet test Samples/DodgeTheCreeps.Advanced.Tests -c Release
```

## Next Steps

<NextStepCards :columns="2" :items='[
  { "title": "Structure an Advanced Godot Project", "description": "Walk through RunUseCases and AdvancedGameArchitecture line by line.", "href": "/tutorials/godot-advanced-project", "badge": "Walkthrough" },
  { "title": "Architecture Patterns Best Practices", "description": "Compare composition patterns and dependency boundaries across project sizes.", "href": "/best-practices/architecture-patterns", "badge": "Best Practices" },
  { "title": "Test Game Rules and Use Cases", "description": "Learn how to test pure Core use cases and enforce assembly boundaries.", "href": "/tutorials/unit-testing", "badge": "Testing" }
]' />
