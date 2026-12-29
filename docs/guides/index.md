---
title: "Task Index & Guides"
description: "Find integration guides by task across Core, CQRS, Game, Gameplay.*, Godot 4.8, Networking, Arch ECS, Analyzers, and pin docs to a release tag."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Networking", "GeWuYou.GFramework.Ecs.Arch", "GeWuYou.GFramework.Analyzers"]
host: ".NET 10 & Godot 4.8 .NET"
key_apis: ["Architecture", "AddComponent", "ICqrsRuntime", "StorageSnapshot", "VersionedDocumentStore", "GuardedSaveWorkflow", "GodotGameHost", "IGodotUiLifecycle", "ArchRuntime"]
difficulty: "intermediate"
---

# Task Index & Guides {#overview}

Use this index to jump straight from a concrete engineering task to the required package, public entry points, and runnable repository sample.

## Find an Integration by Task {#tasks}

| Task | Package & Host | Public Entry Points & Examples |
| --- | --- | --- |
| Start and stop application services in plain `.NET` | `GeWuYou.GFramework.Core` (console, worker, or test host) | `Architecture.InitializeAsync`, `DestroyAsync`, `AddComponent<T>`. [Core-only program](../core/architecture.md#core-only) · [MinimalApp sample](../../Samples/MinimalApp) |
| Dispatch typed commands, queries, notifications, and streams with DI scopes | `GeWuYou.GFramework.Cqrs` + `GeWuYou.GFramework.Cqrs.SourceGenerators` | `ICqrsRuntime`, `IRequest<TResponse>`, `IPipelineBehavior<TRequest, TResponse>`. [CQRS pipeline guide](../core/cqrs.md#pipeline) |
| Load schema-validated YAML configs, DLC content packs, or code mods | `GeWuYou.GFramework.Game` (+ optional `Game.SourceGenerators` / `Game.Harmony`) | Typed config loaders, `ContentPack`, Harmony patch bridge. [Typed configuration](../game/config-system.md) · [DLC & data mods](../game/content-packs.md) · [Code mods & Harmony](../game/code-mods.md) |
| Preserve serialized saves, guard against corruption, and confirm migration | `GeWuYou.GFramework.Game` (add `GeWuYou.GFramework.Godot` for native `user://` paths) | `IStorage.ReadSnapshotAsync`, `WriteSnapshotAsync`, `VersionedDocumentStore<T>`, `GuardedSaveWorkflow`, `SaveCatalogStore<TEntry, TPayload>`. [Raw snapshot & safe-write](../game/storage.md#snapshots) · [Versioned save tutorial](../tutorials/save-system.md) · [Godot storage paths](../godot/storage.md) · [Persistence smoke source](../../Samples/DodgeTheCreeps.Advanced/GameApplication.PersistenceSmoke.cs) |
| Route scenes, layered UI pages, and confirmation dialogs | `GeWuYou.GFramework.Game` (engine-independent) or `GeWuYou.GFramework.Godot` | Scene router, UI router, dialog stack. [Scene routing](../game/scene.md) · [UI routes & dialogs](../game/ui.md) |
| Evaluate stats, advance fixed timesteps, read embedded JSON rules, or compute grid distances | Standalone `.NET 10` packages: `Gameplay.Stats`, `Gameplay.Timing`, `Gameplay.Common`, `Gameplay.Grid` | Zero DI/engine dependencies. [Standalone gameplay packages](../game/gameplay-packages.md) · [Gameplay stat evaluation](../game/gameplay-stats.md) · [Utilities & simulation helpers](../core/utility.md) |
| Compose a Godot 4.8 host, main-thread dispatch, and isolated acceptance runs | `GeWuYou.GFramework.Godot` (`net10.0`, Godot 4.8 `.NET`) | `GodotGameHost`, `IGameDispatcher`, `GodotHostLifecycle`. [Host registration & capture](../godot/architecture.md) · [Godot quickstart tutorial](../tutorials/godot-integration.md) |
| Register a typed Godot page and release subscriptions on close or tree exit | `GeWuYou.GFramework.Godot` (`net10.0`, Godot 4.8 `.NET`) | `RegisterGodotScene<TControl, TArgs>`, `IGodotUiLifecycle`. [Page registration & subscription example](../godot/ui.md#page-subscriptions) · [Godot GettingStarted sample](../../Samples/GodotIntegration/GettingStarted) |
| Configure audio buses, player settings, button feedback, and resource cache invalidation | `GeWuYou.GFramework.Godot` (`net10.0`, Godot 4.8 `.NET`) | Audio & settings adapters, atlas/variant cache invalidation. [Audio & settings](../godot/setting.md) · [Button feedback](../godot/ui.md) · [Resource cache](../godot/resource.md) |
| Build multiplayer sessions over ENet or Steamworks with host seat authority | `GeWuYou.GFramework.Networking` + `GeWuYou.GFramework.Godot.Networking` (`net10.0`) and/or `GeWuYou.GFramework.Networking.Steam` (`net10.0`) | Seat authority, zero-reflection JSON codecs, ENet peer adapter, Steam transport & lobby platform. [Networking & transports](../networking/index.md) · [Multiplayer practices](../best-practices/multiplayer.md) |
| Run Arch ECS systems with 3-phase updates and host thread dispatch | `GeWuYou.GFramework.Ecs.Arch` (`net10.0`) | `ArchEcsModule`, `ArchRuntime`, `AddArch(..., hostContext)`. [Arch ECS integration](../ecs/arch.md) |
| Upgrade an existing v4.x project to v5.0.0 | All v5.0.0 runtime, generator, analyzer, and `gframework-game-tools v2.0.0` packages (`net10.0`) | Breaking changes, 97 normalized `GF_*` diagnostic IDs, and step-by-step upgrade checklist. [v5.0.0 Migration Guide](./migration-v5.md) |
| Enforce file size, layer boundaries, composition-root discipline, and handle disposal at compile time | `GeWuYou.GFramework.Analyzers` (consumer project, zero runtime dependency) | `GF_Size_*`, `GF_Arch_*`, `GF_Life_*`, `GF_Config_*` via `.editorconfig`. [Roslyn analyzers guide](../analyzers/index.md) |

## Pin the Guide to Your Dependencies {#pinning}

Read the versions resolved in your project first. On GitHub, open this Guides page at the corresponding release tag and follow its relative links to guides and examples at that same revision. This documentation site follows the published site revision and may be ahead of your packages. Use the tagged GitHub pages to confirm API and dependency compatibility.

Copy this one entry into your repository instructions. Replace `<tag>` with a verified release tag containing the task index and set the actual installed package version.

```text
For service startup or shutdown, save persistence or cleanup, and Godot page registration or subscription lifetime that involve GFramework, start at https://github.com/GeWuYou/GFramework/blob/<tag>/docs/guides/index.md.
Check the resolved packages, host, and local examples first. Follow this project's conventions and use the public APIs of the installed versions.
```

You can use an immutable documentation commit containing the task index before it reaches a release tag. Record which package tag the commit was checked against, and resolve version-specific source from that package tag. If you keep a local mirror, the single entry can point to the corresponding guide in a checkout pinned to that tag or commit.

<a id="legacy-1-1-0" name="legacy-1-1-0"></a>

When upgrading, read the release notes, update the pinned URL, and inspect the call sites affected by the changes.

### Package version 1.1.0

The [v1.1.0 guide landing page](https://github.com/GeWuYou/GFramework/blob/v1.1.0/docs/guides/index.md) has module navigation. Use these direct paths for the three tasks:

- **Core** — [Application composition](https://github.com/GeWuYou/GFramework/blob/v1.1.0/docs/core/architecture.md) and [the MinimalApp project](https://github.com/GeWuYou/GFramework/tree/v1.1.0/Samples/MinimalApp).
- **Game** — [File storage](https://github.com/GeWuYou/GFramework/blob/v1.1.0/docs/game/storage.md), [persistence smoke source](https://github.com/GeWuYou/GFramework/blob/v1.1.0/Samples/DodgeTheCreeps.Advanced/GameApplication.PersistenceSmoke.cs), and [Godot storage paths](https://github.com/GeWuYou/GFramework/blob/v1.1.0/docs/godot/storage.md).
- **Godot** — [UI registration and lifecycle](https://github.com/GeWuYou/GFramework/blob/v1.1.0/docs/godot/ui.md), [the native quick start](https://github.com/GeWuYou/GFramework/tree/v1.1.0/Samples/GodotIntegration/GettingStarted) and [its registration smoke](https://github.com/GeWuYou/GFramework/blob/v1.1.0/Samples/GodotIntegration/GettingStarted/QuickStartSmoke.cs).

## Browse by Module {#modules}

| Module | Guide |
| --- | --- |
| Application composition, DI, events, state, coroutines, resources | [Core Framework](../core/index.md) |
| Typed requests, notifications, streams, and pipeline behaviors | [CQRS](../core/cqrs.md) |
| Configs, content packs, code mods, saves, scenes, UI, and `Gameplay.*` | [Game & Gameplay Systems](../game/index.md) |
| Godot 4.8 `.NET` host, scenes, UI, input, signals, resources, settings | [Godot 4.8 Integration](../godot/index.md) |
| Host seat authority, JSON codecs, ENet, and Steamworks transport/lobby | [Networking & Transports](../networking/index.md) |
| Native Arch ECS lifecycle and frame telemetry | [Arch ECS](../ecs/index.md) |
| Compile-time enum, config, CQRS, and Godot code generation | [Source Generators](../source-generators/index.md) |
| Compile-time size, layer, composition-root, and lifecycle rules | [Roslyn Analyzers](../analyzers/index.md) |
| Companion VS Code config tool and Python Godot dev toolkit | [Developer Tools](../tools/index.md) |

Browse [runnable examples](../tutorials/index.md), review [AI & LLM Docs Guide](../ai-docs.md), or consult [troubleshooting](../troubleshooting.md) when diagnosing an issue.

## Standalone Development Tools {#game-tools}

GFramework provides two companion developer tools that stay completely decoupled from your runtime C# packages:

- **Godot Game Tools (`tools/gframework-game-tools`)**: A zero-dependency Python 3.11+ installable wheel and declarative `gft` CLI for pinned `.NET`/Godot toolchain resolution, isolated Linux Xvfb capture and UI readability audits, export stamping, multi-domain `.po` localization catalog tooling, auto-tagging, and snapshot releases.
- **VS Code Configuration Tool (`gframework-config-tool`)**: Visual schema-driven YAML editor for game configuration tables.

See [Developer Tools](../tools/index.md) for wheel installation, `game_tools.toml` setup, `gft` CLI usage, and module documentation, or view the [tool source directory](https://github.com/GeWuYou/GFramework/tree/main/tools/gframework-game-tools).
