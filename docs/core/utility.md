---
title: "Core Utilities"
description: "Focus on GeWuYou.GFramework.Core's built-in compact numeric formatting (NumericDisplayFormatter) and engine-agnostic time adapters (SystemTimeProvider, TimeProviderTimeSource), with clear pointers to standalone gameplay packages."
doc_type: "manual"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Core.Abstractions"]
host: "any-dotnet"
key_apis: ["NumericDisplay", "NumericDisplayFormatter", "NumericSuffixFormatRule", "NumericFormatOptions", "NumericSuffixThreshold", "SystemTimeProvider", "TimeProviderTimeSource", "ITimeProvider", "ITimeSource"]
difficulty: "beginner"
---

# Core Utilities {#overview}

Almost every game hits two deceptively small utility problems that break in subtle edge cases when rolled by hand:

- **Compact UI numbers**: When gold climbs from `999` to `12,500` to `1,499,999`, you want buttons to show `12.5K` and `1.5M` instead of overflowing—and when `999,950` rounds up at 1 decimal place, it must promote cleanly to `1M` rather than printing an awkward `1000K`.
- **Testable time**: If gameplay services call `DateTime.UtcNow` directly or hardwire coroutines to an engine tick loop, unit tests cannot jump 24 hours ahead to verify daily rewards, nor can headless servers drive coroutines without an engine.

`GeWuYou.GFramework.Core` keeps these two engine-agnostic infrastructure utilities in `GFramework.Core.Utility.Numeric` and `GFramework.Core.Time`—both NativeAOT-ready and free of hidden global state.

## When to Use vs When Not to Use {#when-to-use}

- **Included in `GeWuYou.GFramework.Core` utilities:**
  - Compact and custom-suffix numeric formatting (`NumericDisplay`, `NumericDisplayFormatter`, `NumericSuffixFormatRule`), also backing the `compact` formatter in [Game Text Localization](./localization.md).
  - Testable wall-clock and monotonic coroutine time adapters (`SystemTimeProvider`, `TimeProviderTimeSource`).
- **Located in standalone zero-engine gameplay packages (`GeWuYou.GFramework.Gameplay.*`):**
  - Fixed-timestep clocks, cooldowns, timed effects, ATB action clocks, input buffers, coyote time, deterministic RNG, shuffle bags, stat containers, grids, flow fields, A\*, and HPA\* pathfinding all live in independent `GFramework.Gameplay.*` packages. Head straight to [Standalone Gameplay Packages](../game/gameplay-packages.md) for their full guide—this page intentionally avoids duplicating that catalog.
- **Skip utility wrappers when:**
  - You are just printing raw debug numbers to logs—plain interpolated strings like `$"{hp}"` are simpler when you don't need suffix scaling or rounding promotion.

## Compact and Custom Numeric Display {#numeric-display}

`NumericDisplay` (static convenience entry point) and `NumericDisplayFormatter` (injectable/customizable instance) live in `GFramework.Core.Utility.Numeric`. They format any `INumber<T>` (integers, floats, `decimal`, `BigInteger`) and handle threshold promotion automatically so rounded values never stall at `1000K`.

The default rule `NumericSuffixFormatRule.InternationalCompact` applies standard `K` / `M` / `B` / `T` suffixes, and you can build custom suffix tables for any locale or game economy:

```csharp
using System;
using System.Globalization;
using GFramework.Core.Abstractions.Utility.Numeric;
using GFramework.Core.Utility.Numeric;

// 1. Default international compact display (K / M / B / T)
string gold = NumericDisplay.FormatCompact(12_500, maxDecimalPlaces: 1, CultureInfo.InvariantCulture); // "12.5K"
string dps = NumericDisplay.FormatCompact(1_999_999, maxDecimalPlaces: 1, CultureInfo.InvariantCulture); // "2M"

// 2. Custom suffix table—stateless once constructed and safe to share as a Singleton
var customRule = new NumericSuffixFormatRule(
    "tier-compact",
    [
        new NumericSuffixThreshold(1_000m, "k"),
        new NumericSuffixThreshold(1_000_000m, "m"),
    ]);

var customFormatter = new NumericDisplayFormatter(customRule);
string power = customFormatter.Format(256_800, new NumericFormatOptions
{
    MaxDecimalPlaces = 2,
    FormatProvider = CultureInfo.InvariantCulture,
}); // "256.8k"

Console.WriteLine($"{gold} | {dps} | {power}");
```

- **Inside localization templates**: Write `{coins:compact:1}` in JSON tables to use the built-in `CompactNumberLocalizationFormatter` (see [Game Text Localization](./localization.md)).
- **Extension shorthand**: Import `GFramework.Core.Extensions` for `12500.ToCompactString()` and `ToDisplayString(...)` (see [Extensions](./extensions.md)).

## Engine-Agnostic Time Adapters {#time-providers}

`GFramework.Core.Time` provides two lightweight adapters that keep domain logic and coroutines decoupled from `DateTime.UtcNow` and engine main loops:

- **`SystemTimeProvider`** (implements `GFramework.Core.Abstractions.Time.ITimeProvider`): Exposes `DateTime UtcNow`. Inject `ITimeProvider` in production with `SystemTimeProvider`, then swap in a fake clock in unit tests to verify daily resets, timed shops, or save timestamps instantaneously.
- **`TimeProviderTimeSource`** (implements `GFramework.Core.Abstractions.Coroutine.ITimeSource`): Drives `CurrentTime` and `DeltaTime` from standard .NET `System.TimeProvider` monotonic timestamps so [Coroutines](./coroutine.md) run cleanly without any game engine. The first `Update()` anchors the baseline (`DeltaTime == 0`), and subsequent calls advance monotonically while clamping backward jumps to `0`.

```csharp
using System;
using GFramework.Core.Time;

// Use TimeProvider.System in production, or pass a FakeTimeProvider in unit tests!
var timeSource = new TimeProviderTimeSource(TimeProvider.System);
timeSource.Update(); // Establishes baseline timestamp; DeltaTime = 0
timeSource.Update(); // Advances monotonic elapsed seconds

Console.WriteLine($"CurrentTime={timeSource.CurrentTime:F4}s, Delta={timeSource.DeltaTime:F4}s");
```

::: info Note on `FixedTimestepClock` Type Forwarding
If you see `GFramework.Core.Time.FixedTimestepClock` in a project referencing `GeWuYou.GFramework.Core`, the type lives in the standalone `GeWuYou.GFramework.Gameplay.Timing` package and is forwarded by Core via `[assembly: TypeForwardedTo(...)]` for namespace compatibility. See [Standalone Gameplay Packages](../game/gameplay-packages.md) for the complete `FixedTimestepClock` guide.
:::

## Sibling Core Manuals {#core-ecosystem}

Other general-purpose capabilities in `GeWuYou.GFramework.Core` each have their own focused manual:

| Need | Manual | Key Types |
| --- | --- | --- |
| String, collection, `Span`, and `ArrayPool` helpers | [Extensions](./extensions.md) | `ToCompactString`, `ArrayPoolExtensions.GetScoped`, `SpanExtensions` |
| Type-safe absence and failure handling | [Option and Result](./functional.md) | `Option<T>`, `Result<T>` |
| Multi-language text tables and deferred messages | [Game Text Localization](./localization.md) | `LocalizationManager`, `LocalizedMessage` |
| Reusable reference objects and `StringBuilder` pooling | [Object Pools](./pool.md) | `ObjectPool<T>`, `PooledObject<T>`, `StringBuilderPool` |
| Reference-counted shared read-only assets | [Resource Leases](./resource.md) | `ResourceManager`, `IResourceHandle<T>` |

## Standalone Gameplay Packages (Zero Engine Dependency) {#gameplay-packages-redirect}

Looking for **fixed-timestep clocks, cooldowns, input buffers, coyote time, deterministic RNG, shuffle bags, stat evaluation, or 2D grid / flow-field / A\* / HPA\* pathfinding**? Those live in independent, zero-engine, zero-DI `GeWuYou.GFramework.Gameplay.*` packages ready for pure C# rule libraries, dedicated servers, and headless tests:

| Gameplay Domain | NuGet Package | Highlights | Full Manual |
| --- | --- | --- | --- |
| **Timing & Game Feel** | `GeWuYou.GFramework.Gameplay.Timing` | `FixedTimestepClock`, `CooldownSet<TKey>`, `TimedEffectTracker<TKey>`, `ActionClock<TActorId>`, `InputBuffer`, `CoyoteTime` | [Standalone Gameplay Packages](../game/gameplay-packages.md) |
| **Stats & Modifiers** | `GeWuYou.GFramework.Gameplay.Stats` | `StatEvaluator`, `StatContainer`, `StatEvaluationTrace`, `StatContainerSnapshot` | [Gameplay Stat Evaluation](../game/gameplay-stats.md) |
| **2D Grids & Pathfinding** | `GeWuYou.GFramework.Gameplay.Grid` | `GridPoint`, `UniformSpatialHashGrid<T>`, `GridLineOfSight`, `FlowFieldWorkspace`, `FlatAStarWorkspace`, `HierarchicalGridPathfinder` | [Standalone Gameplay Packages](../game/gameplay-packages.md) |
| **Deterministic RNG & Rules** | `GeWuYou.GFramework.Gameplay.Common` | `DeterministicSeed`, `DeterministicRandom`, `ShuffleBag<T>`, `GameplayTag`, `EmbeddedRules`, `EventBuffer`, `BoundedExpressionEvaluator` | [Standalone Gameplay Packages](../game/gameplay-packages.md) |

## Key API and Contracts {#api-reference}

| API | Namespace | Responsibility | Threading & Ownership Contract |
| --- | --- | --- | --- |
| `NumericDisplay` / `NumericDisplayFormatter` | `GFramework.Core.Utility.Numeric` | Static and customizable compact `INumber<T>` formatters | Stateless after construction; safe for concurrent use |
| `NumericSuffixFormatRule` / `NumericSuffixThreshold` | `GFramework.Core.Utility.Numeric` / `GFramework.Core.Abstractions.Utility.Numeric` | Ascending threshold-based suffix rules (built-in `InternationalCompact`) | Validated on construction; immutable and thread-safe thereafter |
| `SystemTimeProvider` (`ITimeProvider`) | `GFramework.Core.Time` / `GFramework.Core.Abstractions.Time` | Injectable UTC wall-clock provider | Stateless and thread-safe |
| `TimeProviderTimeSource` (`ITimeSource`) | `GFramework.Core.Time` / `GFramework.Core.Abstractions.Coroutine` | Engine-free monotonic coroutine time source backed by `System.TimeProvider` | Holds mutable baseline state; update from a single simulation loop thread |

## Common Pitfalls {#pitfalls}

::: warning Validate `CompactThreshold` and decimal bounds in `NumericFormatOptions`
`NumericFormatOptions` requires `CompactThreshold > 0`, `MinDecimalPlaces >= 0`, and `MaxDecimalPlaces >= MinDecimalPlaces`. Invalid options throw `ArgumentOutOfRangeException` or `ArgumentException` at format time—define reusable options as static readonly instances and verify them early.
:::

::: warning The first `TimeProviderTimeSource.Update()` always produces `DeltaTime == 0`
The initial `Update()` anchors the monotonic clock so time elapsed since process startup never leaks into frame one. When driving coroutines with a `FakeTimeProvider` in tests, call `Update()` once to establish the baseline before advancing the fake clock.
:::

::: tip Keep pure rule assemblies lean—don't install all of `GeWuYou.GFramework.Core` unnecessarily
If a pure C# domain library only needs deterministic RNG, input buffering, stat evaluation, or grid pathfinding, install only the matching `GeWuYou.GFramework.Gameplay.*` package and stay completely free of DI dependencies.
:::

## Next Steps {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"Standalone Gameplay Packages","description":"Full guide and examples for Timing, Stats, Grid, and Common zero-engine packages.","href":"/game/gameplay-packages.html","badge":"Gameplay"},
  {"title":"Extensions","description":"Use ToCompactString, ArrayPoolExtensions.GetScoped, and SpanExtensions.","href":"/core/extensions.html","badge":"Core"},
  {"title":"Game Text Localization","description":"Reuse the built-in compact formatter directly inside multilingual text templates.","href":"/core/localization.html","badge":"Localization"},
  {"title":"Coroutines","description":"Wire TimeProviderTimeSource into headless coroutine schedulers for automated tests.","href":"/core/coroutine.html","badge":"Timing"}
]' />
