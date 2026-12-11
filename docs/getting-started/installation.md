---
title: "Installation"
description: "Choose NuGet packages and set up the source build and Godot environment."
---

# Installation {#overview}

## Choose a runtime {#packages}

| Need | NuGet package |
| --- | --- |
| Lifecycle, events, state, resources, and coroutines | `GeWuYou.GFramework.Core` |
| Requests, notifications, and streams | `GeWuYou.GFramework.Cqrs` |
| Configuration, content packs, mods, saves, scenes, and UI | `GeWuYou.GFramework.Game` |
| Use Game features in Godot | `GeWuYou.GFramework.Godot` |
| Run ECS systems on Arch | `GeWuYou.GFramework.Ecs.Arch` |
| Add Harmony method patches to code mods | `GeWuYou.GFramework.Game.Harmony` |
| Host seat authority, JSON packet codecs, and loopback transport | `GeWuYou.GFramework.Networking` |
| Standalone Godot ENet peer transport adapter | `GeWuYou.GFramework.Godot.Networking` |

```bash
dotnet add package GeWuYou.GFramework.Core
```

`Game` brings in `Core`, and `Godot` brings in `Game`. A project that defines contracts can reference the relevant `.Abstractions` package directly. The `GeWuYou.GFramework` metapackage bundles the Core, Game, and CQRS runtimes.

## Requirements {#requirements}

Non-Godot runtime packages target `net8.0`, `net9.0`, and `net10.0`; `GeWuYou.GFramework.Godot` and `GeWuYou.GFramework.Godot.Networking` target `net10.0` to match the Godot 4.8 .NET baseline. Check the target frameworks and dependencies of the NuGet version you choose. To build the repository or run its examples, use .NET SDK 10.0.403 or a newer patch in the same feature band, as specified in `global.json`. The Godot examples use Godot .NET 4.8.

## Source generation {#generators}

Add the `.SourceGenerators` package for the feature you use. The [generator guide](../source-generators/index.md) lists the entry points for enums, configuration, CQRS, and Godot.

To enforce file and partial-type size budgets, namespace layer boundaries, composition-root discipline, and resource/subscription lifecycle safety at compile time, install the zero-runtime-dependency analyzer package `GeWuYou.GFramework.Analyzers` and configure rules in `.editorconfig`. See the [analyzer guide](../analyzers/index.md).

NuGet consumers can set `<EnableGFrameworkGlobalUsings>true</EnableGFrameworkGlobalUsings>` in the project properties to enable package-provided global imports. Exclude a namespace with a `GFrameworkExcludedUsing` item.

Next, [run the minimal example](../getting-started/quick-start.md).
