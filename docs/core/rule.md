---
title: "Domain rules (Rule)"
description: "Express invariants, stateless validation, and swappable gameplay policies as pure, deterministic C# code with zero engine or I/O dependencies."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["RunRules", "SettingsRules", "Result", "Result<T>", "Option<T>"]
difficulty: "beginner"
---

# Domain rules (Rule) {#overview}

GFramework has no framework `IRule` base interface or rule-engine container. A **Domain Rule** is simply pure, deterministic C# logic that enforces invariants, validates portable data, or computes gameplay outcomes without touching files, scenes, clocks, or DI containers.

Keeping rules pure ensures that the exact same validation runs before saving, during load/recovery, and in fast unit tests.

## Choosing where a rule lives {#rule-patterns}

| Rule shape | Where to put it | Example | When to use |
| --- | --- | --- | --- |
| **State-coupled invariant** | Method on the owning [domain model](./model.md) | `GameSession.RequireStartAllowed(contentReady, restore)` | Rule depends directly on the object's internal state transitions |
| **Stateless validation or formula** | Pure static helper class | `RunRules.ValidateSnapshot(save)`, `SettingsRules.Validate(prefs)` | Shared validation across save, load, UI drafts, or pure math formulas |
| **Swappable policy / difficulty mode** | Small plain C# interface injected via constructor | `IScoringPolicy.CalculateScore(...)` | Multiple game modes, mods, or A/B balance variants share one service |

## Reference example: `RunRules` {#example}

`Samples/DodgeTheCreeps.Advanced.Core/Gameplay/RunRules.cs` validates every finite coordinate, timer range, facing sector, enemy cap (`RunSnapshot.MaxSavedEnemies`), and package-qualified arena ID (`package:name`) before either persistence or restoration accepts a snapshot:

<<< ../../Samples/DodgeTheCreeps.Advanced.Core/Gameplay/RunRules.cs

Notice that `RunRules` also separates `ValidateLegacyValues` from full `ValidateSnapshot` so older sparse saves remain checkable without inventing missing fields. Similarly, `SettingsRules.Validate(DodgePreferences)` in the same sample checks finite audio volumes (`0..1`), non-negative best scores, and supported resolution presets before writing preferences or applying them to Godot.

## Expressing a replaceable policy {#policy-example}

When gameplay rules vary by difficulty, game mode, or mod configuration, define a narrow interface with explicit inputs and register the chosen implementation in the composition root:

```csharp
using System;
using Microsoft.Extensions.DependencyInjection;

public interface IScoringPolicy
{
    int AwardSurvivalPoints(int elapsedSeconds, int activeEnemies);
}

public sealed class StandardScoringPolicy : IScoringPolicy
{
    public int AwardSurvivalPoints(int elapsedSeconds, int activeEnemies)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(elapsedSeconds);
        ArgumentOutOfRangeException.ThrowIfNegative(activeEnemies);
        return elapsedSeconds;
    }
}

public sealed class HardcoreScoringPolicy : IScoringPolicy
{
    public int AwardSurvivalPoints(int elapsedSeconds, int activeEnemies)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(elapsedSeconds);
        ArgumentOutOfRangeException.ThrowIfNegative(activeEnemies);
        return elapsedSeconds + (activeEnemies * 2);
    }
}

// Composition root selects the active policy:
services.AddSingleton<IScoringPolicy, HardcoreScoringPolicy>();
```

## Exceptions vs `Result<T>` for rule outcomes {#exceptions-vs-result}

- **Throw (`InvalidOperationException` / `ArgumentOutOfRangeException`)**: Use for programmer errors, corrupted save invariants, or violated preconditions that should abort the current workflow (as in `RunRules.ValidateSnapshot`).
- **Return `Result` / `Result<T>`** ([Option and Result](./functional.md)): Use for expected user-facing rejections (insufficient gold, cooldown active, invalid player input) where callers display feedback rather than handling exceptions.

## Key responsibilities and contracts {#contracts}

| Responsibility | Contract | Notes |
| --- | --- | --- |
| Determinism | Given the same inputs, always return the same output | Pass `DateTimeOffset`, random state, or elapsed time as parameters—never read `DateTime.Now` or `Random.Shared` inside rules |
| Zero side effects | Never write files, mutate unrelated services, or publish events inside a rule | Let [application services](./system.md) orchestrate side effects after rules pass |
| Single source of truth | Reuse the same validation helper across UI drafts, save commit, and load restore | Prevents drift between what UI accepts and what persistence allows |

## Common pitfalls {#pitfalls}

::: warning Do not read ambient system clocks or RNG inside domain rules
Calling `DateTime.UtcNow` or `Random.Shared` inside a rule makes replay, checkpoint restoration, and unit tests non-deterministic. Pass `ITimeProvider` (or explicit timestamps/RNG state) as inputs.
:::

::: warning Do not duplicate validation in views and storage adapters
If a UI slider clamps volume to `0..1` while a save loader trusts arbitrary floats from disk, corrupted or hand-edited files can slip through. Centralize validation in one pure rule class such as `SettingsRules` or `RunRules`.
:::

## Next steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Domain state (Model)","description":"Keep state-coupled invariants directly inside owning models like GameSession.","href":"/core/model","badge":"Modeling"},
  {"title":"Application services (System)","description":"Invoke domain rules before committing storage or scene effects.","href":"/core/system","badge":"Modeling"},
  {"title":"Option and Result","description":"Return explicit Result values for expected validation rejections.","href":"/core/functional","badge":"Functional"},
  {"title":"Unit testing","description":"Write fast, deterministic plain C# tests for rules and policies.","href":"/tutorials/unit-testing","badge":"Testing"}
]' />
