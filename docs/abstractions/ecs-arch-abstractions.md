---
title: "Arch ECS contracts"
description: "Reference map for GeWuYou.GFramework.Ecs.Arch.Abstractions runtime, adapter, and statistics contracts."
packages:
  - "GeWuYou.GFramework.Ecs.Arch.Abstractions"
  - "GeWuYou.GFramework.Core.Abstractions"
host: "any-dotnet-netstandard21"
key_apis:
  - "IArchRuntime"
  - "IArchSystemAdapter<T>"
  - "ArchOptions"
  - "ArchUpdatePhase"
  - "ArchStatisticsSnapshot"
difficulty: "intermediate"
---

# Arch ECS contracts {#overview}

`GeWuYou.GFramework.Ecs.Arch.Abstractions` (`netstandard2.1`) defines the host-facing ECS runtime contract, update phase model, configuration options, and diagnostic snapshots shared between application hosts and `GeWuYou.GFramework.Ecs.Arch`.

Reference it directly when host modules or diagnostics tools need to trigger ECS ticks, inspect runtime metrics, or register system adapters without taking a direct compile-time dependency on the concrete `Arch` ECS implementation package.

```bash
dotnet add package GeWuYou.GFramework.Ecs.Arch.Abstractions
```

**Package dependencies**: `GeWuYou.GFramework.Core.Abstractions`.

## Contract map (`GFramework.Ecs.Arch.Abstractions`) {#contract-map}

| Type | Kind | Responsibility |
| --- | --- | --- |
| `IArchRuntime` | Interface | Host-controlled ECS runtime entrypoint for driving phased updates, managing world lifecycle, and retrieving statistics snapshots. |
| `IArchSystemAdapter<T>` | Interface | Bridges a strongly typed ECS system `T` into `IArchRuntime` scheduling and update phases. |
| `ArchUpdatePhase` | Enum | Categorizes system execution phases so the host controls when simulation, fixed-step, or presentation-sync systems run. |
| `ArchOptions` | Class / Options | Configures runtime behavior (world creation, threading/scheduling policies, and statistics collection) during composition. |
| `ArchStatisticsSnapshot` | Record / Snapshot | Immutable point-in-time summary of ECS runtime execution metrics. |
| `ArchSystemStatistics` | Record / Snapshot | Per-system execution timing and invocation metrics included in `ArchStatisticsSnapshot`. |

## Ownership boundaries {#ownership}

- **The host owns scheduling**: `IArchRuntime` does not spawn a hidden game loop thread. Your host (for example Godot `_Process` / `_PhysicsProcess` or a dedicated server loop) decides when each `ArchUpdatePhase` ticks and when shutdown occurs.
- **Deterministic testing**: Because `IArchRuntime` is explicit and host-driven, simulation tests can step ECS phases synchronously with fixed deltas.

## Related pages {#related}

- [Run Arch ECS systems](../ecs/arch.md)
- [Arch ECS overview](../ecs/index.md)
- [Abstractions overview](./index.md)
