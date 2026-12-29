---
title: "Get Started"
description: "Understand in 3 minutes where GFramework v5.0 shines, where to keep things simple, and choose between Godot 4, pure .NET, or v4.x upgrade tracks."
packages: ["GeWuYou.GFramework.Godot.All", "GeWuYou.GFramework.Core", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Testing"]
host: ".NET 10 & Godot 4.8 .NET"
key_apis: ["Architecture", "AddComponent", "GodotGameHost", "IEventBus", "StateMachine", "TestArchitectureHarness"]
difficulty: "beginner"
---

# Welcome to GFramework v5.0 {#overview}

If you are building anything bigger than a weekend prototype in **Godot 4 (C#)** or **pure .NET**, you will eventually hit the same set of structural headaches: Autoload singletons snowballing into god objects, game state scattered across scenes, a Settings modal breaking Pause when closed, save-file schema upgrades threatening player progress, or combat formulas glued so tightly to `Node` that you cannot run a single unit test without launching the engine.

**GFramework v5.0** is a modular C# framework built specifically to clear those mid-to-late-production bottlenecks upfront. It never tries to take over your engine or force every plain C# class to inherit from a framework base type—you install only the layers your game actually needs.

## 3-Minute Check: Where GFramework Shines (and Where It Doesn't) {#fit}

Before installing anything, check honestly whether GFramework fits the game you are making right now:

| Dimension | Great Fit for GFramework v5.0 | Probably Overkill / Keep It Simple |
| --- | --- | --- |
| **Project scope & lifespan** | Full indie games, multi-scene or multi-run games with saves/settings, long-lived titles, or games planning DLC/mod support | 48-hour game-jam prototypes or single-screen experiments under a few hundred lines (plain Godot scripts are faster) |
| **Code & testing goals** | Keeping gameplay rules in a pure C# library tested in milliseconds with `dotnet test`, while wiring cleanly into Godot | Pure GDScript teams, or projects that do not plan to invest in C# static typing and automated tests |
| **Engine boundary philosophy** | Letting **Godot own scenes, physics, and rendering** while **GFramework owns state, flow, saves, and input feel** | Wanting a framework that wraps the entire Godot scene tree into a custom engine abstraction |
| **Runtime targets** | Godot 4.8 `.NET` (`net10.0`) games, pure `.NET 10` deterministic simulations / authoritative servers, zero-reflection NativeAOT cores | Projects staying on Godot 3.x or Godot 4.7 without upgrading (Godot 4.7 projects should stay pinned on `1.5.x` Godot packages) |

::: tip One-sentence rule of thumb
If your game is one character jumping around a single screen, plain Godot is already wonderful. The moment you start wiring **main menu + HUD + pause stacked with settings + versioned saves + gamepad glyph switching + engine-free unit tests**, GFramework v5.0 saves you weeks of rewrites.
:::

## Three Starting Tracks: Pick Your Path {#tracks}

You do not need to read every manual up front. Pick the track that matches what you are building today:

### Track 1: Godot 4.8 .NET Game Development (Most Common) {#track-godot}

Want the full Godot 4.8 C# runtime stack, acceptance tools, source generators, and compile-time guardrails in one shot?

1. Install the all-in-one meta-package **`GeWuYou.GFramework.Godot.All`** and turn on `<GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>` (or `GodotStrict`) in your `.csproj` (see [Installation & Packages](./installation.md#godot-one-line)).
2. Spend 5 minutes running the [5-Minute Quickstart](./quick-start.md) to get a feel for `Architecture`, reactive state, `IEventBus`, and `StateMachine`.
3. Follow [Integrate Godot](../tutorials/godot-integration.md) and [Build a Godot Game](../tutorials/godot-complete-project.md) to wire scene routing, threaded scene loading, gamepad input bridging, settings, saves, and zero-Godot unit tests.

### Track 2: Pure .NET Simulation, Server, or Standalone Rule Core {#track-dotnet}

Building an engine-free combat engine, turn-based simulator, authoritative multiplayer server, or NativeAOT binary?

1. Start with just **`GeWuYou.GFramework.Core`** (add `GeWuYou.GFramework.Game` when you need saves/settings/configs, `GeWuYou.GFramework.Game.Modding` for isolated code mods, or install zero-DI `GeWuYou.GFramework.Gameplay.*` packages on their own).
2. If you target NativeAOT or deterministic simulation, add `GeWuYou.GFramework.Analyzers` and enable `<GFrameworkAnalyzerPreset>CoreAot</GFrameworkAnalyzerPreset>`.
3. Jump straight into the [5-Minute Quickstart](./quick-start.md), then explore the [Core Manual](../core/index.md), [Standalone Gameplay Packages](../game/gameplay-packages.md), and [Arch ECS](../ecs/arch.md).

### Track 3: Upgrading from GFramework v4.x {#track-upgrade}

Already shipping on v4.x? Version 5.0 converges every runtime and `.Abstractions` package onto `net10.0`, removes reflection fallbacks across CQRS/JSON/networking, consolidates async-only `IStorage` and `SettingsModel<UnifiedSettingsDataRepository>`, splits `Godot.Acceptance` and `Game.Modding`, switches generators to zero-DLL `RegisterPostInitializationOutput`, normalizes 97 `GF_*` diagnostics, and adds 2 more Roslyn CodeFixes (7 total) plus `GodotGameStrict`.

- Head straight to the [v5.0.0 Migration Guide](../guides/migration-v5.md) and work through the quick upgrade checklist and diagnostic mapping table.

## The Honest Mental Model in One Diagram {#mental-model}

The most common concern newcomers have is: *"If I adopt GFramework, do I have to route every frame of character movement through the framework?"* **No.** GFramework encourages a very grounded boundary:

```mermaid
flowchart TB
    subgraph Engine["Presentation & Engine Layer (Godot 4.8 SceneTree / Console Host)"]
        Node["Character movement / Physics / Animations & Shaders / SceneTree nodes"]
        Host["GodotGameHost / SceneRouter / GodotUiRoot / GodotUiInputBridge"]
    end

    subgraph App["Game Infrastructure Layer (GFramework.Game + GFramework.Core)"]
        Flow["Architecture Composition Root / StateMachine Flow / PauseStackManager"]
        Infra["IEventBus / BindableProperty / VersionedDocumentStore / ISettingsSystem / ConfigRegistry"]
    end

    subgraph Domain["Pure C# Gameplay Rules (Zero Engine Dependencies, Millisecond Tests)"]
        Rules["Combat math / Wave progression / Economy / Gameplay.Stats / Gameplay.Timing"]
        Tests["GeWuYou.GFramework.Testing (TestArchitectureHarness / ManualTimeSource / InMemoryStorage)"]
    end

    Node -->|"Player input & collision facts"| Host
    Host -->|"Drives flow & state"| Flow
    Flow -->|"Coordinates persistence & signals"| Infra
    Flow -->|"Calls pure rules"| Rules
    Infra -.->|"Reactive state & events update visuals"| Node
    Tests -.->|"Verifies rules without launching Godot"| Rules
    Tests -.->|"Injects manual clocks & faultable storage"| Infra
```

- **High-frequency per-frame physics and visuals** (like `_PhysicsProcess` movement, hitboxes, particles) stay right inside Godot nodes—fast and idiomatic.
- **Cross-scene flow, state transitions, nested pause, saves, settings, and decoupled events** live in GFramework instead of sprawling global statics.
- **Core numbers and gameplay rules** live in pure C# assemblies where hundreds of unit tests run without ever opening the Godot editor.

## Jump Straight to What You Need {#paths}

| Your Immediate Goal | Recommended Package | Where to Start |
| --- | --- | --- |
| Run a real playable mini game loop in 5 minutes (HP, waves, combat events, state machine) | `GeWuYou.GFramework.Core` | [5-Minute Quickstart](./quick-start.md) |
| Install the Godot 4.8 all-in-one bundle or browse every modular NuGet package | `GeWuYou.GFramework.Godot.All` | [Installation & Packages](./installation.md) |
| Build a complete Godot 4 project skeleton (async loading, gamepad, saves, unit tests) | `GeWuYou.GFramework.Godot.All` | [Build a Godot Game](../tutorials/godot-complete-project.md) |
| Master the 4-layer dependency graph, composition root rules, and mechanism tradeoffs | All modules | [Architecture & Concepts](./architecture-overview.md) |
| Upgrade an existing v4.x codebase to v5.0.0 | Existing packages at `5.0.0` | [v5.0.0 Migration Guide](../guides/migration-v5.md) |
| Walk through `Samples/MinimalApp` as a pure non-game DI host reference | `GeWuYou.GFramework.Core` | [First C# Application (7 Steps)](../tutorials/basic/index.md) |
| Look up APIs by task or wire low-token docs into your AI coding agent | All modules | [Task Index & Guides](../guides/index.md) · [AI & LLM Docs](../ai-docs.md) |

## Three Things to Check Before You Install {#prerequisites}

1. **All runtime & contract packages** (`Core`, `Cqrs`, `Game`, `Game.Modding`, `Game.Yaml`, `Game.Harmony`, `Gameplay.*`, `Ecs.Arch`, `Networking`, `Networking.Steam`, `Testing`, `GeWuYou.GFramework`, and all `*.Abstractions`) target **`net10.0`**.
2. **Godot integration packages** (`GeWuYou.GFramework.Godot.All`, `Godot`, `Godot.Acceptance`, `Godot.Testing`, `Godot.Yaml`, `Godot.Vfx`, and `Godot.Networking`) target **`net10.0`** for **Godot .NET 4.8**.
3. **Source generators and analyzers** target `netstandard2.0`, emit zero runtime DLLs (`RegisterPostInitializationOutput`), and run only inside consumer projects at compile time.

::: tip Still on Godot 4.7 or older `.NET` runtimes?
If your host is not moving to Godot 4.8 / `.NET 10` yet, read [Upgrading from Godot 4.7 / 1.x](./installation.md#migration-godot-4-8) first for version-pinning guidance.
:::

## Common Pitfalls for Newcomers {#pitfalls}

- **Passing `Architecture.Services` around as a global service locator**: Keep `Services` strictly inside your composition root (your `GameArchitecture` or `GodotGameHost`). Ordinary gameplay systems should receive collaborators through constructor injection. With `GeWuYou.GFramework.Analyzers` installed, `GF_Arch_002` guards this automatically at compile time.
- **Routing per-frame movement through CQRS commands or an event bus**: CQRS shines for low-frequency, validated player intents like "start run", "buy item", or "save game". Keep 60 Hz movement polling inside your Godot node or ECS system.
- **Installing `GeWuYou.GFramework.Godot.All` into a pure domain class library**: `Godot.All` belongs in the final Godot executable project. Keep your shared gameplay library referencing only `GeWuYou.GFramework.Core.Abstractions` or `GeWuYou.GFramework.Gameplay.*` so your unit tests stay completely engine-free.

## Where to Go Next {#navigation}

<NextStepCards :columns="2" :items='[{"badge":"Step 1","title":"Installation & Packages","description":"Add GeWuYou.GFramework.Godot.All in one command, or compose a minimal modular package set with analyzer presets.","href":"/getting-started/installation.html"},{"badge":"Step 2","title":"5-Minute Quickstart","description":"Run Samples/MinimalGameLoop to see reactive HP & wave state, combat event subscriptions, and StateMachine transitions.","href":"/getting-started/quick-start.html"},{"badge":"Godot Hands-on","title":"Build a Godot Game","description":"Walk through a full Godot 4 project skeleton with async loading, gamepad focus & glyphs, settings, saves, and unit tests.","href":"/tutorials/godot-complete-project.html"},{"badge":"v5.0 Upgrade","title":"v5.0.0 Migration Guide","description":"Follow the v5.0.0 breaking-change checklist, net10.0 convergence, and 97 normalized GF_* diagnostic mappings.","href":"/guides/migration-v5.html"}]' />
