---
title: "Get Started"
description: "Choose a starting path for pure C# simulation, Godot 4.8 .NET games, or AI-assisted development with GFramework."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot"]
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis: ["Architecture", "AddComponent", "GodotGameHost", "IEventBus", "ICqrsRuntime"]
difficulty: "beginner"
---

# Get Started {#overview}

GFramework is a modular C# framework for games and `.NET` applications. Every package follows a strict one-way dependency graph, so you can adopt a standalone pure-C# rule library, a standard DI lifecycle host, or a complete Godot 4.8 `.NET` game runtime without pulling in unused subsystems.

## Choose a Starting Path {#paths}

| Role or Goal | Recommended Packages | Where to Start |
| --- | --- | --- |
| Understand package boundaries and mechanism tradeoffs | `Core`, `Game`, `Godot`, `Gameplay.*` | [Architecture & Concepts](./architecture-overview.md) |
| Run a minimal C# console sample in 5 minutes | `GeWuYou.GFramework.Core` | [Quickstart](./quick-start.md) |
| Select NuGet packages, check TFMs, or upgrade from Godot 4.7 | Any GFramework package | [Installation & Packages](./installation.md) |
| Follow a step-by-step C# walkthrough of `Samples/MinimalApp` | `GeWuYou.GFramework.Core` | [First C# Application (7 Steps)](../tutorials/basic/index.md) |
| Open a typed Godot 4.8 scene and UI page | `GeWuYou.GFramework.Godot` | [Integrate Godot](../tutorials/godot-integration.md) |
| Locate an API by development task or pin docs to a release tag | All modules | [Task Index & Guides](../guides/index.md) |
| Feed GFramework docs to an AI coding agent or MCP client | All modules | [AI & LLM Docs Guide](../ai-docs.md) |

## Quick Navigation {#navigation}

<NextStepCards :columns="2" :items='[{"badge":"Step 1","title":"Architecture & Concepts","description":"Learn the 4-layer package hierarchy, composition root rules, and mechanism selection matrices.","href":"/getting-started/architecture-overview.html"},{"badge":"Step 2","title":"Installation & Packages","description":"Browse all NuGet packages, target frameworks, source generators, analyzers, and Godot 4.8 migration steps.","href":"/getting-started/installation.html"},{"badge":"Step 3","title":"5-Minute Quickstart","description":"Run Samples/MinimalApp to see standard DI, Architecture startup, and deterministic shutdown in action.","href":"/getting-started/quick-start.html"},{"badge":"Godot 4.8","title":"Integrate Godot","description":"Wire GodotGameHost, typed UI pages, resource indexing, and main-thread dispatch in Godot 4.8 .NET.","href":"/tutorials/godot-integration.html"}]' />

## What to Check Before Installing {#prerequisites}

- **Non-Godot runtime packages** (`Core`, `Cqrs`, `Game`, `Game.Yaml`, `Game.Harmony`, `Gameplay.*`, `Ecs.Arch`, `Networking`, `Networking.Steam`, and meta-package `GeWuYou.GFramework`) multi-target `net8.0`, `net9.0`, and `net10.0`.
- **Godot integration packages** (`GeWuYou.GFramework.Godot`, `GeWuYou.GFramework.Godot.Yaml`, `GeWuYou.GFramework.Godot.Vfx`, and `GeWuYou.GFramework.Godot.Networking`) target `net10.0` for **Godot .NET 4.8**.
- **Contract packages** (`*.Abstractions`) target `netstandard2.1`; **source generators and analyzers** target `netstandard2.0` and belong strictly in consumer projects.

::: tip Godot 4.7 and `net8.0` / `net9.0` compatibility
If your Godot host is still on 4.7.x, see [Upgrading from Godot 4.7 / 1.x](./installation.md#migration-godot-4-8) for version pinning guidance before adding packages.
:::
