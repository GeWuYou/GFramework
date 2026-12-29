---
title: "Tutorials & Runnable Examples"
description: "Hands-on tutorials and runnable repository samples covering pure C# Core apps, CQRS, Arch ECS, Godot 4.8 projects, saves, and coroutines."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Ecs.Arch"]
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis: ["Architecture", "AddComponent", "ICqrsRuntime", "GodotGameHost", "ArchRuntime", "VersionedDocumentStore", "GuardedSaveWorkflow"]
difficulty: "beginner"
---

# Tutorials & Runnable Examples {#overview}

Every tutorial below corresponds to verified, compilable source code in this repository under `Samples/` or automated behavior tests. Pick the track that matches your current host and goal.

## 1. Pure C# & Runtime Foundations {#foundations}

| Tutorial | Sample / Reference | What You Will Build & Verify | Difficulty |
| --- | --- | --- | --- |
| [First C# Application (7 Steps)](./basic/index.md) | `Samples/MinimalApp` | Constructor injection, domain state, use-case coordination, `Architecture` composition root, and `AddComponent<T>` lifecycle | Beginner |
| [5-Minute Quickstart](../getting-started/quick-start.md) | `Samples/MinimalApp` | Fast-track build, run, and lifecycle overview of `MinimalApp` | Beginner |
| [CQRS Pipeline](../core/cqrs.md#pipeline) | `GFramework.Cqrs` | Source-generated handler registration, request scoping, pipeline behaviors, and disposal | Intermediate |
| [Run Arch ECS Systems](../ecs/arch.md) | `GFramework.Ecs.Arch` | Three-phase native system updates, priority ordering, and `hostContext` threading | Intermediate |

## 2. Godot 4.8 `.NET` Projects {#godot-projects}

| Tutorial | Sample Project | What You Will Build & Verify | Difficulty |
| --- | --- | --- | --- |
| [Integrate Godot (Minimal Scene)](./godot-integration.md) | `Samples/GodotIntegration/GettingStarted` | Resource indexing, typed UI page registration, confirmation dialog, and `Architecture` shutdown | Beginner |
| [Build a Complete Godot Game](./godot-complete-project.md) | `Samples/DodgeTheCreeps` | Direct gameplay adoption with pause stack, audio/settings, saving, and resuming | Intermediate |
| [Structure an Advanced Godot Project](./godot-advanced-project.md) | `Samples/DodgeTheCreeps.Advanced` | Separating pure C# domain rules and use cases from Godot engine adapters with isolated persistence | Advanced |

## 3. Focused Topic Tutorials {#topics}

| Topic | Tutorial | Key Capabilities |
| --- | --- | --- |
| Persistence & Recovery | [Implement Versioned Saves](./save-system.md) · [Migrate Versioned Saves](./data-migration.md) | `VersionedDocumentStore<T>`, `GuardedSaveWorkflow`, `SaveCatalogStore<TEntry, TPayload>`, `StorageSnapshot`, schema migration & confirmation |
| Gameplay Flow Control | [Implement Nested Pause Menus](./pause-system.md) · [Compose Frame-Based Gameplay](./coroutine-tutorial.md) · [Coordinate Game State Transitions](./state-machine-tutorial.md) | `IPauseStackManager` scopes, coroutines, async `StateMachine` |
| Resources & Correctness | [Manage Resources Between Scenes](./resource-management.md) · [Compose Fallible Computations](./functional-programming.md) · [Test Game Rules & Use Cases](./unit-testing.md) | `IResourceHandle<T>` leases, `Option`/`Result`, unit testing without an engine |
| Scaling Up | [Extend an Existing Game](./advanced-patterns.md) · [Organize a Large Game Project](./large-project-organization.md) | Content packs, code mods, feature-oriented project layout |

## Recommended First Step {#next}

<NextStepCards :columns="2" :items='[{"badge":"Start Here (C#)","title":"First C# Application (7 Steps)","description":"Walk through every file in Samples/MinimalApp from SDK verification to ordered component teardown.","href":"/tutorials/basic/index.html"},{"badge":"Start Here (Godot 4.8)","title":"Integrate Godot (Minimal Scene)","description":"Run Samples/GodotIntegration/GettingStarted to mount your first typed page and dialog.","href":"/tutorials/godot-integration.html"}]' />
