---
title: "7. Summary & Next Steps"
description: "Review the architectural takeaways from Samples/MinimalApp and pick your next track across Godot 4.8, CQRS, Game systems, Arch ECS, or Analyzers."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Ecs.Arch", "GeWuYou.GFramework.Analyzers"]
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis: ["Architecture", "AddComponent", "ICqrsRuntime", "GodotGameHost", "ArchRuntime", "VersionedDocumentStore"]
difficulty: "beginner"
---

# 7. Summary & Next Steps {#overview}

## Learning Goal {#goal}

Consolidate the six core patterns demonstrated in `Samples/MinimalApp` into a reusable checklist for your own projects, and choose the right next package or tutorial track.

## Architectural Checklist {#concept}

Before scaling up to scenes, saves, or multiplayer, keep these five habits from `MinimalApp` intact:

| Principle | What You Practiced in `MinimalApp` | How It Scales to Larger Games |
| --- | --- | --- |
| **Plain C# domain types** | `OrderService` and `Greeter` have zero `using GFramework.*` directives | Pure domain assemblies stay unit-testable in `dotnet test` without launching Godot |
| **Constructor injection** | `OrderProcessor(OrderService orders, ILogger<OrderProcessor> logger)` | Dependencies stay explicit; `GF_Arch_002` blocks accidental `IServiceProvider` leaks |
| **Single composition root** | `OrderArchitecture` owns `ConfigureServices` and `Services` | Modular projects add `IArchitectureModule` registrations without creating a second container |
| **Explicit lifecycle opt-in** | `AddSingleton<T>()` for passive services; `AddComponent<T>(order)` in `CoreOnlyLifecycle` for startup/stop callbacks | Ordered startup and reverse-order `Destroy`/`DestroyAsync` prevent half-initialized or dangling shutdowns |
| **Deterministic teardown** | `DestroyAsync()` inside `finally` (or `await using`) | Business stop always finishes before `ServiceProvider.DisposeAsync()` releases resources |

## From `MinimalApp` to Full Capabilities {#walkthrough}

| When Your Project Needs... | Add Package(s) | Recommended Next Tutorial or Guide |
| --- | --- | --- |
| Godot 4.8 `.NET` root host, typed UI pages, and scene routing | `GeWuYou.GFramework.Godot` (`net10.0`) + `Godot.SourceGenerators` | [Integrate Godot (Minimal Scene)](../godot-integration.md) |
| Complete playable Godot game with pause, settings, and saves | `GeWuYou.GFramework.Godot` (`net10.0`) | [Build a Complete Godot Game](../godot-complete-project.md) · [Advanced Godot Project](../godot-advanced-project.md) |
| Typed commands, queries, notifications, and DI middleware pipelines | `GeWuYou.GFramework.Cqrs` + `Cqrs.SourceGenerators` | [CQRS Requests, Notifications & Streams](../../core/cqrs.md#pipeline) |
| Versioned saves, raw backup snapshots, and schema migration | `GeWuYou.GFramework.Game` | [Implement Versioned Saves](../save-system.md) · [Migrate Versioned Saves](../data-migration.md) |
| High-throughput entity systems in a game loop | `GeWuYou.GFramework.Ecs.Arch` | [Run Arch ECS Systems](../../ecs/arch.md) |
| Multiplayer over Godot ENet or Steamworks | `GeWuYou.GFramework.Networking` + `Godot.Networking` / `Networking.Steam` | [Networking & Transports](../../networking/index.md) |
| Compile-time guardrails on size, layers, DI, and handle disposal | `GeWuYou.GFramework.Analyzers` | [Roslyn Analyzers](../../analyzers/index.md) |

## How to Verify Your Understanding {#verify}

You are ready to move on when you can answer "yes" to all four checks:

1. You can run `dotnet run --project Samples/MinimalApp -c Release` and trace all three output lines back to `Greeter`, `OrderArchitecture.OnStarted()`, and `PlaceDemoOrder()`.
2. You know why `OrderService` and `OrderProcessor` use `AddSingleton<T>()` while `CoreOnlyLifecycle.Worker` uses `AddComponent<Worker>()`.
3. You know why `ConfigureServices` must never resolve services and why `DestroyAsync()` runs business stop before disposing the DI provider.
4. You can explain how to unit-test `OrderService` and `OrderProcessor` without instantiating `OrderArchitecture`.

## Next Step {#next}

<NextStepCards :columns="2" :items='[{"badge":"Godot 4.8","title":"Integrate Godot (Minimal Scene)","description":"Mount your first typed Godot UI page, confirmation dialog, and resource index in Samples/GodotIntegration/GettingStarted.","href":"/tutorials/godot-integration.html"},{"badge":"Messaging","title":"CQRS Pipelines","description":"Set up source-generated CQRS handler registration, request scoping, and pipeline behaviors.","href":"/core/cqrs.html"},{"badge":"ECS","title":"Run Arch ECS Systems","description":"Wire ArchEcsModule, 3-phase system updates, and Godot host SynchronizationContext dispatch.","href":"/ecs/arch.html"},{"badge":"Reference","title":"Task Index & Guides","description":"Browse every GFramework module by engineering task and pin docs to a release tag.","href":"/guides/index.html"}]' />
