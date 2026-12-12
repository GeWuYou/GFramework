---
title: "Guides"
description: "Find adoption paths for Core, Game, Godot, ECS, and source generators."
---

# Guides {#overview}

## Find an integration by task {#tasks}

| Task | Install and run in | Public entry points and example |
| --- | --- | --- |
| Start and stop application services in plain .NET | `GeWuYou.GFramework.Core` in a console app or worker | `Architecture.InitializeAsync`, `DestroyAsync` and `AddComponent`. [Core-only program](../core/architecture.md#core-only) · [MinimalApp source project](../../Samples/MinimalApp) |
| Preserve serialized saves and replace a file safely | `GeWuYou.GFramework.Game` in a .NET game or utility. Use `GeWuYou.GFramework.Godot` for native paths | `IStorageBackup.ReadSnapshotAsync` and `WriteSnapshotAsync`. [Raw snapshot and safe-write example](../game/storage.md#snapshots) · [Versioned save tutorial](../tutorials/save-system.md) · [Godot storage paths](../godot/storage.md) · [Save and recovery smoke](../../Samples/DodgeTheCreeps.Advanced/GameApplication.PersistenceSmoke.cs) |
| Register a typed Godot page and release subscriptions on close or tree exit | `GeWuYou.GFramework.Godot` in Godot .NET | `RegisterGodotScene<TControl, TArgs>` and `IGodotUiLifecycle`. [Page registration and subscription example](../godot/ui.md#page-subscriptions) · [Godot native example](../../Samples/GodotIntegration/GettingStarted) |
| Advance a simulation, read embedded rules or measure grid distances | Standalone .NET 8+ packages Gameplay.Timing, Gameplay.Common and Gameplay.Grid | [Fixed steps and rules](../core/utility.md) |
| Protect saved progress and confirm recovery | Game | [Guarded document saves](../game/storage.md) |
| Compose a Godot host and isolate acceptance runs | Godot | [Host registration and capture](../godot/architecture.md) |
| Generate audio, map buses and bind buttons | Godot | [Audio and settings](../godot/setting.md) · [Button feedback](../godot/ui.md) |
| Invalidate atlas metadata and variants | Godot | [Resource cache](../godot/resource.md) |
| Check connection and reconnect state | Godot.Networking | [Networking](../networking/index.md) |

## Pin the guide to your dependencies {#pinning}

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

## Browse by module {#modules}

| Task | Guide |
| --- | --- |
| Organize services and application lifetime | [Core](../core/index.md) |
| Process requests and notifications | [CQRS](../core/cqrs.md) |
| Manage content, saves, scenes, and UI | [Game](../game/index.md) |
| Connect framework services to native nodes | [Godot](../godot/index.md) |
| Run entity systems | [Arch ECS](../ecs/index.md) |
| Generate integration code at build time | [Source generators](../source-generators/index.md) |

Browse [runnable examples](../tutorials/index.md) or consult [troubleshooting](../troubleshooting.md) when you encounter an issue.

## Standalone development tools {#game-tools}

[Godot game tools](https://github.com/GeWuYou/GFramework/tree/main/tools/gframework-game-tools) require Python 3.11 or later.
From the tool directory, install the pinned snapshot next to your project's dev.py and check its contents.

~~~bash
python3 vendor.py /path/to/game/scripts --version 1.0.1
python3 vendor.py /path/to/game/scripts --version 1.0.1 --check
~~~

Keep cache names, export presets and smoke markers in your game. A dedicated Linux supervisor using
`enable_subreaper()` must supply its own process ID and birth identity to `started()`.
