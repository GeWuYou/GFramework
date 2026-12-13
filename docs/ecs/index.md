---
title: "Arch ECS"
description: "Run Arch.Core.World and native Arch.System systems inside standalone hosts, standard DI containers, or Godot main loops."
packages: ["GeWuYou.GFramework.Ecs.Arch", "GeWuYou.GFramework.Ecs.Arch.Abstractions"]
host: ".NET 8/9/10"
key_apis: ["IArchRuntime", "ArchRuntime", "ArchOptions", "ArchEcsModule", "ArchExtensions", "ArchStatisticsSnapshot", "IArchSystemAdapter<T>"]
difficulty: "intermediate"
---

# Arch ECS {#overview}

GFramework's Arch ECS integration wraps [Arch](https://github.com/genaray/Arch) (`Arch.Core.World` and `Arch.System.ISystem<float>`) with a deterministic host-driven runtime (`IArchRuntime`) that enforces thread affinity, priority-ordered 3-phase execution, safe failure shutdown, and optional zero-overhead-when-disabled frame statistics.

## Packages

| Package | Target | Dependencies | Purpose |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Ecs.Arch.Abstractions` | `netstandard2.1` | `Core.Abstractions` | Contracts (`IArchRuntime`, `ArchOptions`, `ArchUpdatePhase`, `ArchStatisticsSnapshot`, `ArchSystemStatistics`, `IArchSystemAdapter<T>`) for shared domain libraries |
| `GeWuYou.GFramework.Ecs.Arch` | `net8.0;net9.0;net10.0` | `Core`, `Ecs.Arch.Abstractions`, `Arch`, `Arch.System` | `ArchRuntime`, `ArchEcsModule`, `AddArch` DI extension, `ArchSystemAdapter`, and sample components/systems |

## Adoption modes

| Mode | When to use | Ownership boundary |
| --- | --- | --- |
| Direct construction (`new ArchRuntime(world, systems, options)`) | Headless simulations, benchmarks, unit tests, or hosts without DI | `ArchRuntime` borrows `World` and systems without disposing them; caller calls `Stop()`, disposes systems, then disposes `World` |
| Standard DI / `Architecture` (`services.AddArch(...)`) | Applications composing ECS alongside Game or Godot services | DI container owns singleton `World`, systems, and `IArchRuntime`; `ArchEcsModule` registers lifecycle startup/stop (optionally marshaled via `hostContext`) |

::: tip Native Arch performance preserved
When `ArchOptions.EnableStatistics` is `false` (the default), `ArchRuntime.Update(deltaTime)` takes the direct native path with zero timer calls and zero per-frame measurement allocations.
:::

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Run Arch ECS systems", "description": "Walk through direct construction, 3-phase updates, Group ownership, DI, and SynchronizationContext marshaling.", "href": "/ecs/arch", "badge": "Guide"},
  {"title": "Standalone gameplay packages", "description": "Pair FixedTimestepClock and StatEvaluator with your Arch simulation loop.", "href": "/game/gameplay-packages", "badge": "Gameplay"}
]' />
