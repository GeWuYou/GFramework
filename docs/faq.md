---
title: "Frequently asked questions"
description: "Answers to common questions on GFramework packages, TFM requirements, DI, CQRS vs EventBus, saves/config, Godot 4.8 threading, source generators, and AI docs."
packages:
  - "GeWuYou.GFramework"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Cqrs"
  - "GeWuYou.GFramework.Analyzers"
host: "any-dotnet-or-godot"
key_apis:
  - "Architecture"
  - "AddComponent"
  - "IEventBus"
  - "ICqrsRuntime"
  - "IGameDispatcher"
difficulty: "beginner"
---

# Frequently asked questions {#overview}

## Packages & Target Frameworks {#packages}

### Which NuGet packages do I need?

Pick the minimal set for your host from [Installation & packages](./getting-started/installation.md):
- **Pure C# console/server/library**: `GeWuYou.GFramework.Core` (or `GeWuYou.GFramework` meta-package for Core + CQRS + Game; install `GeWuYou.GFramework.Game.Yaml` or `GeWuYou.GFramework.Game.Modding` explicitly when needed).
- **Godot 4.8 game**: `GeWuYou.GFramework.Godot.All` (all-in-one bundle including `Godot`, `Godot.Acceptance`, `Godot.Vfx`, `Godot.Networking`, `Game.SourceGenerators`, `Godot.SourceGenerators`, and `Analyzers`), or install `GeWuYou.GFramework.Godot` individually plus optional `GeWuYou.GFramework.Godot.Yaml` (for `res://` YAML configs), `GeWuYou.GFramework.Godot.Vfx`, and `GeWuYou.GFramework.Godot.SourceGenerators`.
- **Shared domain or mod API library**: reference `GeWuYou.GFramework.*.Abstractions` (`net10.0`) only.

### What target frameworks (TFMs) are supported?

- All runtime and `*.Abstractions` packages (`Core`, `Cqrs`, `Game`, `Game.Modding`, `Game.Yaml`, `Game.Harmony`, `Ecs.Arch`, `Gameplay.*`, `Networking`, `Networking.Steam`, `Testing`, `Godot.*`, meta-packages `GFramework` & `Godot.All`, and all `*.Abstractions`) target **`net10.0`** (Godot packages match Godot 4.8 .NET).
- All `*.SourceGenerators` and `GeWuYou.GFramework.Analyzers` packages target **`netstandard2.0`** as build-time Roslyn analyzers (with zero runtime DLLs via `RegisterPostInitializationOutput`).

### Do runtime packages include source generators automatically?

No. GFramework follows a **consumer-only generator installation rule**. Install each `GeWuYou.GFramework.*.SourceGenerators` package directly in the `.csproj` that declares the target types, CQRS handlers, schemas, or `project.godot`. See [Source generators](./source-generators/index.md).

## Architecture, Lifecycle & DI {#lifecycle}

### Does every service need to participate in architecture lifecycle management?

No. Register ordinary stateless or DI-managed services with standard `IServiceCollection` extensions (`AddSingleton`, `AddScoped`, `AddTransient`). Only register components that require coordinated startup or shutdown ordering via `AddComponent(...)` (implementing `IInitializable` / `IAsyncInitializable` / `IDestroyable` / `IAsyncDestroyable`). See [Application composition & lifecycle](./core/architecture.md).

### Can I inject `IArchitecture` or `IServiceProvider` into gameplay services?

Avoid doing so outside composition roots. Pulling dependencies from `IArchitecture.Services` turns DI into an anti-pattern service locator, hides dependencies from tests, and triggers `GF_Arch_002` when `GeWuYou.GFramework.Analyzers` is enabled. Pass required interfaces through constructors instead.

### How does GFramework work without Godot?

Everything outside the Godot integration packages (`GFramework.Godot`, `GFramework.Godot.Yaml`, `GFramework.Godot.Vfx`, and `GFramework.Godot.Networking`) is 100% engine-agnostic C#. You can run full architectures, CQRS pipelines, Arch ECS worlds, save repositories, and networking authority inside console apps, ASP.NET / dedicated servers, or NUnit tests. See [Core-only composition](./core/architecture.md#core-only).

## CQRS vs EventBus {#messages}

### When should I use synchronous EventBus vs CQRS requests/notifications?

| Need | Choose | Why |
| --- | --- | --- |
| Notify local in-process observers (HUD, audio, achievements) immediately after state changes | [Synchronous EventBus](./core/events.md) (`IEventBus`) | Lightweight, zero-pipeline-overhead publish/subscribe with priority and propagation control. |
| Execute a command or query with a return value, async I/O, or cross-cutting pipeline behaviors (logging, validation, transactions) | [CQRS](./core/cqrs.md) (`ICqrsRuntime`) | Supports `ValueTask<TResponse>`, `IAsyncEnumerable<T>`, DI scopes, and `IPipelineBehavior<TRequest, TResponse>`. |
| Direct internal helper call inside the same module | Plain C# method | Do not wrap trivial local calls in CQRS messages or events. |

### Why is `GFramework.Cqrs` no longer pulled in by `GFramework.Core`?

Separating `GFramework.Cqrs` lets `Core`-only consumers avoid CQRS abstractions and runtime overhead unless they opt in. The all-in-one `GeWuYou.GFramework` meta-package aggregates `Core`, `Cqrs`, `Cqrs.Abstractions`, and `Game` (keeping `Game.Yaml` opt-in for AOT cleanliness).

## Saves, Config & Mods {#saves-config}

### Why does versioned save loading separate prepare/inspect from commit?

Two-phase loading lets your game inspect schema version differences, run migrations, or ask the player for confirmation (for example when loading a save created with missing mods or an older schema) **before** mutating live game state or overwriting disk files. See [Data and versioned saves](./game/data.md).

### Why are `oneOf`, `anyOf`, and open `additionalProperties` rejected by the Schema Config Generator?

GFramework enforces one shared JSON Schema subset across `YamlConfigLoader`, `SchemaConfigGenerator`, and the VS Code Config Tool. Disallowing open/polymorphic schema shapes guarantees deterministic, strongly typed C# config classes without runtime reflection. Model variants using explicit object properties and `if` / `then` / `else` constraints.

### How do I share contracts with third-party code mods safely?

Create a dedicated `ModApi` class library (targeting `net10.0`) referencing `GeWuYou.GFramework.Game.Abstractions` and your game's public mod interfaces. Keep `GodotSharp` and internal game assemblies out of the Mod API. See [Code mods & Harmony](./game/code-mods.md).

## Godot 4.8, Threading & UI {#godot-threading}

### Why did Godot throw a thread/main-loop error after an `await`?

Godot scene tree mutations (`AddChild`, modifying `Label.Text`, changing scenes) must run on Godot's main thread. Avoid `ConfigureAwait(false)` inside Godot nodes, UI views, or scene behaviors (checked by `GF_Life_003`), and marshal background callbacks back through `IGameDispatcher`. See [Compose a Godot host](./godot/architecture.md).

### How do I prevent memory leaks when Godot UI pages subscribe to `IEventBus` or signals?

- Track `IEventBus.Subscribe(...)` handles (or use page subscription helpers in [Mount Godot UI](./godot/ui.md#page-subscriptions)) and dispose them on close/exit.
- For Godot node signals, use [`[BindNodeSignal]`](./source-generators/bind-node-signal-generator.md) so `__BindNodeSignals_Generated()` in `_Ready()` is always paired with `__UnbindNodeSignals_Generated()` in `_ExitTree()`.

### Why do I need to rebuild after editing `project.godot`?

`GodotProjectMetadataGenerator` reads `project.godot` at C# compile time to emit `AutoLoads` and `InputActions`. After adding or renaming an AutoLoad or InputMap action in Godot Project Settings, run a C# build so the generated classes update.

## Source Generators & AOT {#generators-aot}

### Is GFramework compatible with trimming and NativeAOT / reduced-reflection exports?

The core design favors compile-time code generation (`CqrsHandlerRegistryGenerator`, `SchemaConfigGenerator`, `GetNodeGenerator`, `BindNodeSignalGenerator`, `GodotProjectMetadataGenerator`), explicit typed handler registration (`AddCqrsHandlers`, `AddCqrsRequestHandler`, `AddCqrsNotificationHandler`, `AddCqrsStreamRequestHandler`), and zero-reflection `IPacketCodec<TEnvelope>` implementations to eliminate startup reflection scans and runtime delegate emit.

## AI Documentation & Agent Integration {#ai-docs}

### How can AI coding assistants consume GFramework documentation efficiently?

Every published page has a clean Markdown mirror (`.md`) alongside modular `llms-*.txt` bundles (`llms-getting-started.txt`, `llms-core.txt`, `llms-game.txt`, `llms-godot.txt`, `llms-tooling.txt`, `llms-networking-ecs.txt`) and a machine-readable `llms-manifest.json`. See [AI & LLM Docs Guide](./ai-docs.md).
