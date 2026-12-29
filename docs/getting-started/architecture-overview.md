---
title: "Architecture & Concepts"
description: "Understand GFramework's design principles, 4-layer package hierarchy, role-based adoption roadmaps, and core selection matrices."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Networking.Steam"]
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis: ["Architecture", "AddComponent", "IAsyncArchitectureHost", "GodotGameHost", "IEventBus", "ICqrsRuntime", "BindableProperty", "Store", "VersionedDocumentStore", "SaveCatalogStore", "GuardedSaveWorkflow"]
difficulty: "beginner"
---

# Architecture & Concepts {#overview}

Game codebases often drift toward global singletons, engine-coupled domain logic, hidden initialization order, and leaked subscriptions or native resources. GFramework prevents those failure modes by separating **pure C# rules**, **standard DI composition**, **game infrastructure**, and **engine/transport adapters** into explicit, one-way NuGet packages.

## Design Principles {#principles}

| Principle | What It Means in Practice |
| --- | --- |
| **Explicit composition root** | Ordinary domain classes use plain constructor injection with no framework base class or service locator. Container access (`IServiceCollection` / `Architecture.Services`) stays strictly inside composition roots (`Architecture`, `IArchitectureModule`, `IAsyncArchitectureHost`, or host wiring). |
| **Engine-independent core** | `Core`, `Cqrs`, `Game`, `Networking`, `Networking.Steam`, `Ecs.Arch`, and `Gameplay.*` have zero reference to Godot. You can run and unit-test domain rules, saves, configs, and multiplayer logic in plain `dotnet test`. |
| **Zero-reflection / AOT-friendly paths** | Standard DI registration, Roslyn source generators (`*.SourceGenerators`), and zero-reflection JSON codecs replace runtime assembly scanning on hot and startup paths. Dynamic reflection is isolated to explicit opt-in paths (code mod activation, Harmony bridging, explicit assembly scanning). |
| **Deterministic ownership & disposal** | Startup is single-use; `AddComponent<T>(order)` starts lifecycle participants in ascending order and stops them in exact reverse order (including partially initialized components). `DestroyAsync()` and `DisposeAsync()` share one idempotent result, and business stop always finishes before the DI provider is disposed. |
| **Thread-affine host discipline** | Thread-constrained hosts such as Godot keep native scene-tree and `Control` mutations on the owning main thread via `IGameDispatcher` / `SynchronizationContext`. DI resolution safety does not imply engine thread safety. |

## Four-Layer Package Dependency Graph {#layers}

GFramework is organized into four runtime layers plus consumer-only compile-time tooling. Dependencies only point downward—runtime and abstraction packages never reference source generators or analyzers.

```mermaid
flowchart TB
    subgraph L5["Compile-Time Tooling (Consumer Projects Only - netstandard2.0)"]
        SG["*.SourceGenerators (Core / Cqrs / Game / Godot)"]
        AZ["GeWuYou.GFramework.Analyzers (GF_* Rules)"]
    end

    subgraph L4["Layer 4: Host, ECS & Transport Adapters"]
        Godot["GFramework.Godot (net10.0)"]
        GodotNet["GFramework.Godot.Networking (net10.0)"]
        Steam["GFramework.Networking.Steam (net8/9/10)"]
        Arch["GFramework.Ecs.Arch (net8/9/10)"]
    end

    subgraph L3["Layer 3: Game Systems & Standalone Rules"]
        Game["GFramework.Game (net8/9/10)"]
        Harmony["GFramework.Game.Harmony (net8/9/10)"]
        Net["GFramework.Networking (net8/9/10)"]
        Gameplay["Gameplay.Stats / Timing / Grid / Common (net8/9/10)"]
    end

    subgraph L2["Layer 2: Core Foundation & Messaging"]
        Core["GFramework.Core (net8/9/10)"]
        Cqrs["GFramework.Cqrs (net8/9/10)"]
    end

    subgraph L1["Layer 1: Stable Contracts (netstandard2.1)"]
        CoreAbs["Core.Abstractions"]
        CqrsAbs["Cqrs.Abstractions"]
        GameAbs["Game.Abstractions"]
        ArchAbs["Ecs.Arch.Abstractions"]
        NetAbs["Networking.Abstractions"]
    end

    Godot --> Game
    Godot --> GameAbs
    GodotNet --> NetAbs
    Steam --> NetAbs
    Arch --> Core
    Arch --> ArchAbs
    Game --> Core
    Game --> GameAbs
    Harmony --> Game
    Net --> NetAbs
    Core --> Gameplay
    Core --> CoreAbs
    Cqrs --> CqrsAbs
    Cqrs --> CoreAbs
    GameAbs --> CoreAbs
    ArchAbs --> CoreAbs
    NetAbs --> CoreAbs
```

::: info Why `GFramework.Core` points to `Gameplay.Timing`
`GFramework.Core` forwards compatible simulation clock types from `GFramework.Gameplay.Timing` so existing Core consumers stay compatible, while `Gameplay.Timing`, `Gameplay.Stats`, `Gameplay.Grid`, and `Gameplay.Common` can each be referenced standalone with zero Core, DI, or engine dependencies.
:::

## Lifecycle & Ownership Sequence {#lifecycle}

An `Architecture` owns a single `IServiceProvider` and orchestrates only the services explicitly registered with `AddComponent<T>(order)`. Ordinary services registered via `AddSingleton`, `AddScoped`, or `AddTransient` are never auto-started.

```mermaid
sequenceDiagram
    participant Host as "Application / GodotGameHost"
    participant Arch as "Architecture (Composition Root)"
    participant DI as "IServiceProvider (Owned)"
    participant Comp as "AddComponent<T> Participants"

    Host->>Arch: "InitializeAsync(ct)"
    Arch->>Arch: "ConfigureServices(IServiceCollection)"
    Arch->>Arch: "ValidateComponentRegistrations()"
    Arch->>DI: "BuildServiceProvider(ValidateOnBuild, ValidateScopes)"
    Arch->>Comp: "Initialize / InitializeAsync (ascending order)"
    Arch->>Host: "StartHostAsync (IAsyncArchitectureHost) or OnStarted()"
    Note over Arch: "Phase = Ready"
    Host->>Arch: "DestroyAsync() / DisposeAsync()"
    Arch->>Host: "OnStoppingAsync()"
    Arch->>Comp: "Destroy / DestroyAsync (reverse actual start order)"
    Arch->>Host: "OnStoppedAsync()"
    Arch->>DI: "DisposeAsync() (disposes DI-created resources)"
    Note over Arch: "Phase = Stopped"
```

::: warning Ownership boundary
Instances passed into DI via `AddSingleton(existingInstance)` or `AddComponent(existingInstance)` remain **caller-owned** and are not disposed by the provider. Resources created by DI (by type or factory) are **provider-owned**. Avoid registering the same object twice via factory aliases as separate owned singletons.
:::

## Role-Based Learning Roadmaps {#roadmaps}

### 1. Pure C# Rules, Simulation, or Backend Services

Use this path when you want testable domain rules, deterministic ticks, or a non-engine `.NET` service.

1. Start with standalone `Gameplay.*` packages (`Stats`, `Timing`, `Grid`, `Common`) if you need zero DI overhead.
2. Add `GeWuYou.GFramework.Core` when you want explicit startup/shutdown orchestration, events, state machines, coroutines, or resource leases.
3. Run [Quickstart](./quick-start.md) and walk through [First C# Application (7 Steps)](../tutorials/basic/index.md).
4. Optionally add `GeWuYou.GFramework.Cqrs` (plus `Cqrs.SourceGenerators`) for typed request/notification pipelines, or `GeWuYou.GFramework.Ecs.Arch` for ECS simulation.

### 2. Godot 4.8 `.NET` Full Game

Use this path when building a desktop or mobile game on Godot 4.8 `.NET` (`net10.0`).

1. Keep gameplay rules in a pure C# class library referencing `Core.Abstractions` / `Gameplay.*` so rules remain unit-testable without launching the engine.
2. Add `GeWuYou.GFramework.Godot` (which brings in `Game` and `Core`) to your Godot `.csproj`, plus `GeWuYou.GFramework.Godot.SourceGenerators` and `GeWuYou.GFramework.Analyzers`.
3. Follow [Integrate Godot](../tutorials/godot-integration.md) (`Samples/GodotIntegration/GettingStarted`), then study [Build a Complete Godot Game](../tutorials/godot-complete-project.md) (`Samples/DodgeTheCreeps`) and [Structure an Advanced Godot Project](../tutorials/godot-advanced-project.md) (`Samples/DodgeTheCreeps.Advanced`).
4. Add `GeWuYou.GFramework.Networking` with `GeWuYou.GFramework.Godot.Networking` (ENet) and/or `GeWuYou.GFramework.Networking.Steam` when you need multiplayer.

### 3. AI Coding Assistant & Agent Integration

Use this path when pairing with an AI coding assistant or configuring repository rules.

1. Point your agent to `/GFramework/llms.txt` (or `/GFramework/zh-CN/llms.txt`) or one of the 6 modular low-token bundles documented in [AI & LLM Docs Guide](../ai-docs.md).
2. Pin your repository's agent instructions to the release tag matching your installed NuGet packages via [Pin the guide to your dependencies](../guides/index.md#pinning).
3. Enable `GeWuYou.GFramework.Analyzers` so the compiler catches layer violations (`GF_Arch_001`), container leaks (`GF_Arch_002`), and undisposed handles (`GF_Life_001`–`GF_Life_003`) immediately during generation.

## Core Mechanism Selection Matrices {#matrices}

### Messaging & State

| Mechanism | Package | Primary Use Case | Threading & Delivery | Cleanup / Ownership |
| --- | --- | --- | --- | --- |
| `IEventBus` | `Core` | Decoupled in-process domain or runtime notifications between unrelated components | Synchronous per-event-type channel; priority and regular listeners share one snapshot; subscriber exceptions propagate | Every `Subscribe` returns an `IDisposable` handle that must be disposed (`GF_Life_002`) |
| `BindableProperty<T>` | `Core` | Lightweight observable scalar value (e.g., HP, selected tab, volume) bound to UI or listeners | Synchronous on caller thread; skips notification when value is unchanged | Dispose the returned unregister handle when the observer exits |
| `Store<TState>` | `Core` | Centralized immutable state with reducers, middleware/hooks, and undoable or inspectable transitions | Controlled dispatch pipeline; state-change observer failures are isolated after commit | Dispose subscriptions; store lives as a managed service |
| `ICqrsRuntime` | `Cqrs` | Typed commands, queries, notifications, and `IAsyncEnumerable<T>` streams with cross-cutting DI pipeline behaviors | Async (`ValueTask`/`Task`) with standard DI scopes (`Scoped` runtime & behaviors share caller scope) | Scoped handlers and stream scopes dispose when the request/enumeration finishes |

### Persistence & Saves

| Mechanism | Package | Primary Use Case | Concurrency & Safety | When to Choose |
| --- | --- | --- | --- | --- |
| `VersionedDocumentStore<T>` | `Game` | Single-document or keyed UTF-8 JSON persistence with schema version migration, atomic writes, and fingerprint guards | In-process per-key locking + `IStorage` snapshots; detects corrupted or incompatible documents | Settings documents, player profiles, or custom versioned JSON documents requiring safe recovery |
| `SaveCatalogStore<TEntry, TPayload>` | `Game` | Multi-slot catalog index paired with per-slot UTF-8/text payload files and transactional rollback | Unique normalized payload keys; rolls back in-memory catalog and previous payload on failure | Save slot browsers (`Slot 1..N`) with lightweight catalog headers and isolated slot payloads |
| `GuardedSaveWorkflow` | `Game` | Multi-slot heterogeneous guarded orchestration and two-phase settlement (generic variant adds debounced checkpoint auto-save) | Per-slot gates + pre-settlement fingerprint capture; preserves newer progress on concurrent writes | Campaign profiles paired with checkpoints or 3+ named slots requiring unified recovery inspection |

### Host Composition

| Host Entry Point | Package | Target Environment | What It Manages | Lifecycle Hook |
| --- | --- | --- | --- | --- |
| `Architecture` | `Core` | Console apps, headless servers, unit tests, worker services, custom hosts | Single DI `IServiceProvider`, `IEventBus`, optional `ILoggerFactory`, ordered `AddComponent<T>` startup & reverse shutdown | Override `ConfigureServices`, `OnStarted` (or implement `IAsyncArchitectureHost.StartHostAsync`), `OnStoppingAsync`, `OnStoppedAsync` |
| `GodotGameHost` | `Godot` | Godot 4.8 `.NET` (`net10.0`) root scene (`Control, ISceneRoot`) | `ProcessMode = Always`, `AutoAcceptQuit = false`, window close interception, pause-aware `SceneMountRoot`, borrowed `GodotUiRoot`, main-thread `IGameDispatcher`, `GodotHostLifecycle` action gating & graceful quit | Override `OnHostStartupAsync(IGameDispatcher)`, `OnPostStartup`, `OnHostProcess`, `ConfirmShutdownAsync`, `OnHostShutdownAsync` |

## Next Steps {#next}

<NextStepCards :columns="2" :items='[{"badge":"Packages","title":"Installation & Packages","description":"Review every NuGet package, target framework, generator, and Godot 4.8 migration detail.","href":"/getting-started/installation.html"},{"badge":"Hands-on","title":"5-Minute Quickstart","description":"Run Samples/MinimalApp and inspect OrderArchitecture and Program.cs.","href":"/getting-started/quick-start.html"}]' />
