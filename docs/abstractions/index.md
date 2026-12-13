---
title: "Abstractions"
description: "Choose netstandard2.1 interface packages for engine-independent domain layers, mod APIs, adapters, and test doubles."
packages:
  - "GeWuYou.GFramework.Core.Abstractions"
  - "GeWuYou.GFramework.Cqrs.Abstractions"
  - "GeWuYou.GFramework.Game.Abstractions"
  - "GeWuYou.GFramework.Ecs.Arch.Abstractions"
  - "GeWuYou.GFramework.Networking.Abstractions"
host: "any-dotnet-netstandard21"
key_apis:
  - "IArchitecture"
  - "IEventBus"
  - "IRequest<TResponse>"
  - "IStorage"
  - "IArchRuntime"
  - "IPeerTransport<TEnvelope>"
difficulty: "intermediate"
---

# Abstractions {#overview}

GFramework separates public contracts (`GeWuYou.GFramework.*.Abstractions`) from concrete runtime implementations (`GeWuYou.GFramework.*`). Every abstractions package targets `netstandard2.1` and carries minimal dependencies, allowing shared domain libraries, mod SDKs, host adapters, and test doubles to depend on interfaces without pulling in engine SDKs or concrete runtime internals.

## Dependency boundary {#dependency-boundary}

```mermaid
flowchart TD
    CORE_ABS["Core.Abstractions (netstandard2.1)"]
    CQRS_ABS["Cqrs.Abstractions (netstandard2.1, zero deps)"]
    GAME_ABS["Game.Abstractions (netstandard2.1)"] --> CORE_ABS
    ECS_ABS["Ecs.Arch.Abstractions (netstandard2.1)"] --> CORE_ABS
    NET_ABS["Networking.Abstractions (netstandard2.1)"] --> CORE_ABS

    DOMAIN["Shared Domain / Mod API / Contracts"] --> CORE_ABS
    DOMAIN --> CQRS_ABS
    DOMAIN --> GAME_ABS
    HOST["Host Composition Root (Godot / Console / Server)"] --> RUNTIME["Concrete Runtime Packages (net8.0–net10.0)"]
    RUNTIME --> CORE_ABS
    RUNTIME --> GAME_ABS
    RUNTIME --> NET_ABS
```

## Why `netstandard2.1`? {#netstandard-rationale}

- **Broad library compatibility**: Shared contract libraries, mod APIs (such as `Samples/DodgeTheCreeps.ModApi`), and server/client shared assemblies can target `netstandard2.1` or any modern `.NET` TFM (`net8.0`, `net9.0`, `net10.0`).
- **Engine isolation**: Domain logic compiles cleanly without referencing `GodotSharp`, `Arch`, `Steamworks`, or `YamlDotNet`.
- **Testability**: Unit tests can construct lightweight fakes or test doubles against focused interfaces (`ITimeProvider`, `IStorage`, `IPeerTransport<TEnvelope>`) without booting a full host.

## Package map {#package-map}

| Package | Dependencies | Key contract areas | Reference |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Core.Abstractions` | `Microsoft.Extensions.DependencyInjection.Abstractions`, `Microsoft.Extensions.Logging.Abstractions` | Lifecycle, architecture modules, EventBus, coroutines, state machine, store, resources, localization, storage, time | [Core contracts](./core-abstractions.md) |
| `GeWuYou.GFramework.Cqrs.Abstractions` | None | `IRequest<TResponse>`, `IRequestHandler<TRequest, TResponse>`, `INotification`, `INotificationHandler<TNotification>`, `IStreamRequest<TResponse>`, `IStreamRequestHandler<TRequest, TResponse>`, `IPipelineBehavior<TRequest, TResponse>`, `ICqrsRuntime` | [CQRS requests, notifications, and streams](../core/cqrs.md) |
| `GeWuYou.GFramework.Game.Abstractions` | `Core.Abstractions` | Config tables, content packs, versioned saves, input bindings, modding (`IGameMod`), scene & UI routing, settings, snapshots | [Game contracts](./game-abstractions.md) |
| `GeWuYou.GFramework.Ecs.Arch.Abstractions` | `Core.Abstractions` | `IArchRuntime`, `IArchSystemAdapter<T>`, `ArchOptions`, `ArchUpdatePhase`, statistics snapshots | [Arch ECS contracts](./ecs-arch-abstractions.md) |
| `GeWuYou.GFramework.Networking.Abstractions` | `Core.Abstractions` | `IPeerTransport<TEnvelope>`, `IPacketCodec<TEnvelope>`, `IHostSeatAuthority`, disconnect/roster/barrier contracts | [Networking contracts](./networking-abstractions.md) |

## When to reference `.Abstractions` directly {#when-to-use}

| Scenario | Recommended reference |
| --- | --- |
| Application host / Godot executable / composition root | Concrete runtime packages (`GeWuYou.GFramework.Core`, `Game`, `Cqrs`, `Godot`, `Networking`, etc.) — they bring in matching `.Abstractions` transitively. |
| Shared domain or gameplay rules library | `Core.Abstractions`, `Cqrs.Abstractions`, and `Game.Abstractions` (plus standalone `Gameplay.*` packages if needed). |
| Public mod SDK / plugin contract assembly | `Game.Abstractions` (`IGameMod`, `IGameModContext`, `IGameModExtension`) and `Core.Abstractions`. |
| Custom engine adapter or transport plugin | Only the matching `.Abstractions` package (for example `Networking.Abstractions` for a custom relay transport). |

::: tip Enforce contract-only boundaries automatically
Pair `.Abstractions`-only domain projects with [Roslyn analyzers](../analyzers/index.md) (`GF_Arch_001` and `GF_Arch_002`) so concrete engine or DI-container namespaces cannot leak into shared libraries.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Core Contracts","description":"Explore lifecycle, EventBus, coroutine, store, resource, and localization interfaces.","href":"/abstractions/core-abstractions","badge":"Core"},
  {"title":"Game Contracts","description":"Explore storage, save data, UI/scene routing, input, settings, and mod contracts.","href":"/abstractions/game-abstractions","badge":"Game"},
  {"title":"Arch ECS Contracts","description":"Explore ECS runtime, update phases, and adapter interfaces.","href":"/abstractions/ecs-arch-abstractions","badge":"ECS"},
  {"title":"Networking Contracts","description":"Explore peer transport, zero-reflection codecs, and host seat authority.","href":"/abstractions/networking-abstractions","badge":"Net"}
]' />
