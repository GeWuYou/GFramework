---
title: "Organize project dependencies"
description: "Establish clean dependency boundaries across domain logic, application use cases, host adapters, and composition roots."
packages:
  - "GeWuYou.GFramework.Core"
  - "GeWuYou.GFramework.Core.Abstractions"
  - "GeWuYou.GFramework.Analyzers"
host: "any-dotnet-or-godot"
key_apis:
  - "Architecture"
  - "IArchitectureModule"
  - "IEventBus"
  - "IServiceCollection"
difficulty: "intermediate"
---

# Organize project dependencies {#overview}

As a game grows beyond a prototype, the highest maintenance cost comes from engine types (`Godot.Node`, `SceneTree`), static singletons, and DI service locators leaking into gameplay rules. Separating code into four explicit layers keeps gameplay testable in pure .NET while letting the host remain thin and declarative.

## Layered dependency model {#layered-model}

```mermaid
flowchart TD
    ROOT["Composition Root (Godot Bootstrap / Program.cs)"] --> APP["Application Layer (CQRS Handlers, Systems, Orchestration)"]
    ROOT --> HOST["Host Adapters (Godot UI, Scenes, Storage, Transports)"]
    APP --> DOMAIN["Domain Layer (Models, Rules, Gameplay.* — Pure C#)"]
    HOST --> ABS["Abstractions (*.Abstractions, netstandard2.1)"]
    APP --> ABS
    DOMAIN --> ABS
```

| Layer | Allowed dependencies | Forbidden dependencies | Typical examples |
| --- | --- | --- | --- |
| **Domain** | `*.Abstractions`, `Gameplay.*`, BCL | `Godot.*`, `GFramework.Godot.*`, `IServiceProvider`, `System.IO` | Run state models, combat stat formulas, turn rules, invariants |
| **Application** | Domain, `*.Abstractions`, `GFramework.Cqrs.Abstractions` | `Godot.*`, concrete file/socket adapters, `IArchitecture.Services` | Start/resume/save use cases, CQRS handlers, state transitions |
| **Host Adapters** | `*.Abstractions`, `GFramework.Godot`, engine/platform SDKs | Direct mutation of domain internals bypassing commands/services | `GodotUiView`, `GodotSceneRoot`, `GodotFileStorage`, ENet/Steam transports |
| **Composition Root** | All layers and concrete packages | Business logic or per-frame simulation rules | `Architecture` subclass, `IArchitectureModule` registrations, startup/shutdown |

## Constructor injection vs service locator {#di-discipline}

Pass collaborators explicitly through constructors instead of pulling services out of `IArchitecture.Services` or injecting `IServiceProvider` into gameplay code.

### Avoid: Service locator inside gameplay services {#avoid-service-locator}

```csharp
// DON'T: Hides dependencies and triggers GF_Arch_002
using GFramework.Core.Abstractions.Architectures;
using Microsoft.Extensions.DependencyInjection;

public sealed class RewardService(IArchitecture architecture)
{
    public void GrantBonus(int amount)
    {
        var wallet = architecture.Services.GetRequiredService<IWalletModel>();
        wallet.AddGold(amount);
    }
}
```

### Prefer: Explicit constructor dependencies {#prefer-constructor-injection}

```csharp
// DO: Dependencies are visible, testable, and validated at composition time
using GFramework.Core.Abstractions.Events;

public sealed class RewardService(IWalletModel wallet, IEventBus eventBus)
{
    public void GrantBonus(int amount)
    {
        wallet.AddGold(amount);
        eventBus.Publish(new BonusGrantedEvent(amount));
    }
}
```

## Organizing modular features {#feature-modules}

Group related registrations into cohesive `IArchitectureModule` classes rather than growing one monolithic startup file:

```csharp
using GFramework.Core.Abstractions.Architectures;
using Microsoft.Extensions.DependencyInjection;

namespace MyGame.Economy;

public sealed class EconomyModule : IArchitectureModule
{
    public void Register(IServiceCollection services)
    {
        services.AddSingleton<IWalletModel, WalletModel>();
        services.AddSingleton<RewardService>();
    }
}
```

For medium-to-large Godot games, split the repository into at least two C# projects (following `Samples/DodgeTheCreeps.Advanced.Core` + `Samples/DodgeTheCreeps.Advanced`):
1. `MyGame.Core` (`net8.0`/`net10.0`, zero Godot references) — domain models, rules, CQRS handlers, and `IArchitectureModule` definitions.
2. `MyGame.Godot` (`net10.0`, `Godot.NET.Sdk`) — scenes, UI views, input/storage adapters, and the composition root.
3. `MyGame.Tests` — fast NUnit tests targeting `MyGame.Core` directly.

## Enforcing boundaries at compile time {#compile-time-enforcement}

Install `GeWuYou.GFramework.Analyzers` and declare forbidden namespaces per folder in `.editorconfig`:

```ini
[src/MyGame.Core/**.cs]
gframework_size.max_file_lines = 500
gframework_arch.forbidden_namespaces = Godot.*, GFramework.Godot.*, Microsoft.Extensions.DependencyInjection.*
dotnet_diagnostic.GF_Arch_001.severity = error
dotnet_diagnostic.GF_Arch_002.severity = error
```

::: tip Avoid premature abstractions
Define an interface where a real boundary exists (engine APIs, I/O, network transports, clocks, or mod hooks). Concrete domain value objects and internal rules rarely need one-to-one interfaces.
:::

## Related pages {#related}

- [Roslyn analyzers](../analyzers/index.md)
- [Structure an advanced Godot project](../tutorials/godot-advanced-project.md)
- [Organize a large game project](../tutorials/large-project-organization.md)
- [Abstractions overview](../abstractions/index.md)
