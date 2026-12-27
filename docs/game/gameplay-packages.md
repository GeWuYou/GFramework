---
title: "Standalone Gameplay Packages"
description: "Adopt zero-engine, zero-container C# gameplay rule libraries for ordered stats, fixed-step timing, integer grids, and deterministic helpers."
packages: ["GeWuYou.GFramework.Gameplay.Stats", "GeWuYou.GFramework.Gameplay.Timing", "GeWuYou.GFramework.Gameplay.Grid", "GeWuYou.GFramework.Gameplay.Common"]
host: ".NET 8/9/10"
key_apis: ["StatEvaluator", "StatContainer", "StatModifierHandle", "StatContainerSnapshot", "FixedTimestepClock", "FixedTimestepOptions", "CooldownSet<TKey>", "TimedEffectTracker<TKey>", "ActionClock<TActorId>", "InputBuffer", "InputBuffer<TAction>", "CoyoteTime", "GridPoint", "GridFootprint", "CircleSpanCache", "UniformSpatialHashGrid<TItem>", "SparseRowGrid<T>", "GridLineOfSight", "GridVisibilityMask", "FlatAStarWorkspace", "FlowFieldWorkspace", "GameplayTag", "GameplayTagSet", "GameplayTagQuery", "GameplayTagQueryBuilder", "EmbeddedRules", "EventBuffer", "DeterministicSeed", "DeterministicRandom", "ShuffleBag<T>", "FrameBudgetOptions", "BoundedExpressionEvaluator", "SlashCommandRegistry"]
difficulty: "beginner"
---

# Standalone Gameplay Packages {#overview}

The `GFramework.Gameplay.*` packages have **zero dependencies** on any game engine, DI container, serialization framework, or source generator. Each targets `net8.0;net9.0;net10.0` using plain CLR types, making them ideal for headless combat simulations, authoritative multiplayer servers, unit tests, and shared domain libraries.

| Package | Namespace | Responsibility |
| --- | --- | --- |
| `GeWuYou.GFramework.Gameplay.Stats` | `GFramework.Gameplay.Stats` | Ordered, zero-allocation numeric modifier evaluation (`StatEvaluator`) and stateful bucketed, dirty-cached `StatContainer` with handle/source tracking and immutable `StatContainerSnapshot` (Native AOT compatible; see [Gameplay Stat Evaluation](./gameplay-stats.md)) |
| `GeWuYou.GFramework.Gameplay.Timing` | `GFramework.Core.Time` | Deterministic fixed-step accumulator (`FixedTimestepClock`), `CooldownSet<TKey>`, `TimedEffectTracker<TKey>`, turn/ATB `ActionClock<TActorId>`, `InputBuffer` / `InputBuffer<TAction>`, and `CoyoteTime` (Native AOT compatible) |
| `GeWuYou.GFramework.Gameplay.Grid` | `GFramework.Gameplay.Grid` | `GridPoint`, continuous `GridFootprint` geometry/separation, `CircleSpanCache`, `UniformSpatialHashGrid<TItem>`, `SparseRowGrid<T>`, `GridLineOfSight` + `GridVisibilityMask`, multi-goal `FlatAStarWorkspace`, and weighted incremental `FlowFieldWorkspace` |
| `GeWuYou.GFramework.Gameplay.Common` | `GFramework.Gameplay.Common` | Hierarchical `GameplayTag` / `GameplayTagSet` / `GameplayTagQuery`, AOT `EmbeddedRules`, `EventBuffer`, `DeterministicSeed`, `DeterministicRandom` (`NextRange`/`NextChance`/`Pick`/`Shuffle`/`PickWeightedIndex`), snapshot-capable `ShuffleBag<T>`, `FrameBudgetOptions.ForRefreshRate`, `BoundedExpressionEvaluator`, and `SlashCommandRegistry` |

::: tip Namespace note for `Gameplay.Timing`
`GeWuYou.GFramework.Gameplay.Timing` intentionally preserves the `GFramework.Core.Time` namespace for `FixedTimestepClock`, `FixedTimestepOptions`, `FixedTimestepOverflow`, and `FixedTimestepState` to maintain compatibility across core and standalone consumers.
:::

## Stats (`GeWuYou.GFramework.Gameplay.Stats`)

Evaluate ordered `StatOperation` sequences (`Add`, `PercentAdd`, `Multiply`, `Min`, `Max`, `Override`) with zero heap allocations on `StatEvaluator.Evaluate`, or capture per-step deltas and structured `StatOperationSource` provenance with `StatEvaluator.EvaluateWithTrace` / `EvaluateWithSourceTrace`.

For entity-owned stat sheets, `StatContainer` layers bucketed modifier ordering, per-stat dirty-flag caching, handle-based removal (`StatModifierHandle`), source-based bulk cleanup (`ClearSource`), trace capture (`EvaluateWithTrace`), and immutable `StatContainerSnapshot` export directly over `StatEvaluator`:

```csharp
using GFramework.Gameplay.Stats;

var stats = new StatContainer();
stats.SetBaseValue("Attack", 100f);

var sword = stats.AddModifier(
    "Attack",
    StatOperation.Add(20f),
    new StatOperationSource("Iron Sword", SourceId: "gear.sword", Category: "Equipment"));
stats.AddModifier(
    "Attack",
    StatOperation.PercentAdd(0.25f),
    new StatOperationSource("Battle Shout", SourceId: "buff.shout", Category: "Buff"));

float attack = stats.GetValue("Attack", out StatEvaluationTrace trace); // 150
StatContainerSnapshot snapshot = stats.CaptureSnapshot();

stats.RemoveModifier(sword);
stats.ClearSource("buff.shout");
```

See [Gameplay Stat Evaluation](./gameplay-stats.md) for the complete guide and the runnable `Samples/TurnBasedStats` walkthrough.

## Fixed-step timing (`GeWuYou.GFramework.Gameplay.Timing`)

`FixedTimestepClock` slices variable host frame deltas into deterministic fixed simulation steps while preventing spiral-of-death catch-up spikes.

```csharp
using GFramework.Core.Time;

var clock = new FixedTimestepClock(new FixedTimestepOptions
{
    StepSeconds = 1.0 / 60.0,
    MaxStepsPerAdvance = 4,
    MaxDeltaSeconds = 0.25,
    Overflow = FixedTimestepOverflow.DropOverflow
});

int executed = clock.Advance(frameDeltaSeconds, dt => StepSimulation(dt));
double alpha = clock.InterpolationAlpha; // [0, 1] render interpolation factor

// Save/restore clock state for mid-run checkpoints or deterministic replays
FixedTimestepState snapshot = clock.CaptureState();
clock.RestoreState(snapshot);
```

- **Callbacks and early stop**: Use `Advance(delta)` to get the step count, `Advance(delta, Action<double>)` to step via callback, or `AdvanceWhile(delta, Func<double, bool>)` to stop mid-frame (for example, when a match ends or pauses) while preserving remaining accumulated time.
- **Overflow strategies (`FixedTimestepOverflow`)**:
  - `DropOverflow` (default): Retains sub-step remainder; drops excess backlog beyond `MaxStepsPerAdvance`.
  - `KeepOneStep`: Retains up to one full step of backlog after hitting `MaxStepsPerAdvance`.
  - `ClampBeforeAdvance`: Clamps available time to `MaxStepsPerAdvance * StepSeconds` before stepping.
- **Threading**: `FixedTimestepClock` has no internal locks; drive it from the simulation's owning thread or outer synchronization boundary. Per-call `maxStepsOverride` overloads let callers override the step cap for specific ticks.
- **Cooldowns, Timed Effects, Action Clocks, Input Buffering & Coyote Time (`GFramework.Core.Time`)**:
  - `CooldownSet<TKey>` (`CooldownSnapshot<TKey>`): deterministic cooldown start, extend, reduce, tick, and snapshot restore.
  - `TimedEffectTracker<TKey>` (`TimedEffectStackPolicy`, `TimedEffectSnapshot<TKey>`): stack policies, max-stack clamping, periodic DoT/HoT tick callbacks, expiry callbacks, and lossless snapshots.
  - `ActionClock<TActorId>` (`ActionClockActorState<TActorId>`): deterministic turn-based/ATB energy gauge scheduler with turn order prediction and snapshot persistence.
  - `InputBuffer` / `InputBuffer<TAction>`: retains recent action presses for a configurable expiration window (`Buffer`, `TryConsume`, `HasBuffered`, `GetRemaining`, `Advance`, `Clear`).
  - `CoyoteTime`: tracks a grace window after leaving ground/state (`MarkGrounded`, `LeaveGround`, `Advance`, `TryConsume`, `Reset`) while preventing repeated resets in midair or double-triggers after consumption.

```csharp
using GFramework.Core.Time;

var inputBuffer = new InputBuffer(defaultDurationSeconds: 0.12);
var coyote = new CoyoteTime(duration: 0.10, initiallyGrounded: true);

coyote.LeaveGround();
coyote.Advance(0.04);
inputBuffer.Buffer("jump");

if (coyote.CanTrigger && inputBuffer.TryConsume("jump") && coyote.TryConsume())
{
    // Execute responsive ledge jump once
}
```

## Integer grids (`GeWuYou.GFramework.Gameplay.Grid`)

`GridPoint` is a `readonly record struct` (`Sequential` layout) for orthogonal 2D tile maps and tactical grids, using `checked` integer arithmetic so extreme coordinates throw `OverflowException` instead of silently wrapping.

```csharp
using System;
using GFramework.Gameplay.Grid;

var origin = new GridPoint(3, 4);
var target = origin.Offset(2, -1); // (5, 3)

int manhattan = origin.ManhattanTo(target);         // 3
int chebyshev = origin.ChebyshevTo(target);         // 2
int distSq = origin.DistanceSquaredTo(target);      // 5

Span<GridPoint> neighbors = stackalloc GridPoint[4];
origin.WriteNeighbors(neighbors); // Right (4,4), Left (2,4), Down (3,5), Up (3,3)
```

`WriteNeighbors(Span<GridPoint>)` writes the four orthogonal neighbors in deterministic order (Right, Left, Down, Up) without allocating an array.

Advanced spatial indexing, visibility, and pathfinding helpers:
- **Continuous geometry & disk span cache**: `GridFootprint` adds `ContainsContinuous`, `EuclideanDistanceToContinuous`, and `TryResolveOverlapSeparation`; `CircleSpanCache.GetRowSpans(radius)` caches symmetric `CircleRowSpan` horizontal spans per integer radius.
- **Spatial hashing & sparse storage**: `UniformSpatialHashGrid<TItem>` provides generation-cleared zero-steady-state-allocation spatial hashing; `SparseRowGrid<T>` lazily allocates rows for sparse layers; `CopyOnWriteColumnGrid<T>.SharesColumnWith` checks column sharing.
- **Line-of-sight & visibility mask**: `GridLineOfSight` provides Bresenham/Supercover line-of-sight and symmetric recursive shadowcasting FOV paired with reusable tri-state `GridVisibilityMask` (`VisibilityCellState`: `Unexplored`, `Explored`, `Visible`). Call `CaptureState()` and `RestoreState(GridVisibilityMaskState)` to persist explored/visible cells across saves; `RestoreState` validates matching `Width`/`Height`, cell array length (`Width * Height`), and valid `VisibilityCellState` values before mutating the mask:

```csharp
var mask = new GridVisibilityMask(width: 32, height: 32);
mask.BeginFrame();
mask.MarkVisible(4, 5);

GridVisibilityMaskState snapshot = mask.CaptureState();

var loadedMask = new GridVisibilityMask(width: 32, height: 32);
loadedMask.RestoreState(snapshot); // Validates dimensions, array length, and cell enum values
```
- **Multi-goal A* & weighted incremental flow fields**: `FlatAStarWorkspace.TryFindPathToAny` searches to the nearest target in one pass; `FlowFieldWorkspace` supports centered-difference direction baking (`BakeDirections(bool)` and partial `BakeDirections(GridRect, bool)`) and weighted incremental relaxation (`OpenRegionWeighted` / `OpenRegionsWeighted`).

## Deterministic simulation helpers (`GeWuYou.GFramework.Gameplay.Common`)

`GeWuYou.GFramework.Gameplay.Common` bundles lightweight, allocation-conscious utilities commonly needed across pure C# simulation sessions:

| Type | Purpose | Key contracts |
| --- | --- | --- |
| `GameplayTag` / `GameplayTagSet` / `GameplayTagQuery` | Canonical dot-separated hierarchical tags (`Status.Debuff.Burn`), O(1) reference-counted tag sets, and composable `RequireAll`/`RequireAny`/`BlockAny` + `And`/`Or`/`Not` queries (`GameplayTagQueryBuilder`) | Zero-allocation span validation (`IsValid`/`TryParse`), exact vs. hierarchical matching, and full Native AOT compatibility |
| `DeterministicSeed` | Cross-process, cross-architecture stable seed hashing (`FNV-1a` + `Murmur3`/`SplitMix64` finalizers) | Unlike `string.GetHashCode()`, `FromString`, `FromString64`, `Combine`, and `Combine64` produce identical seeds across restarts and platforms |
| `DeterministicRandom` | Lightweight SplitMix64 PRNG with lossless `CaptureState()` / `RestoreState(DeterministicRandomState)` | Zero-allocation `NextUInt64`, unbiased `NextInt`, `NextSingle`, `NextDouble`, plus `NextRange`, `NextChance`, `Pick`, `Shuffle`, and `PickWeightedIndex`; **not** cryptographically secure |
| `ShuffleBag<T>` | Fisher-Yates draw-without-replacement bag backed by `DeterministicRandom` | Supports `avoidConsecutiveRepeat: true` across refills, `Reset(ulong? seed)`, and lossless `CaptureState()` / `RestoreState(ShuffleBagState)` |
| `EventBuffer` | `EventBuffer.Drain<T>(IList<T>)` snapshots an ordered event list into an independent `T[]` and clears the list while preserving its capacity | Caller owns list synchronization |
| `EmbeddedRules` | Loads embedded assembly manifest resources via `ReadBytes`, `ReadJson<T>`, and AOT-friendly `ReadJsonWithTypeInfo<T>` | Holds no streams or global state; throws `InvalidDataException` if missing or empty |
| `FrameBudgetOptions` | `FrameBudgetOptions.ForRefreshRate(targetFps, ...)` derives refresh-rate-proportional degrade/recover thresholds | Pairs with `FrameBudgetGovernor` for 30/60/120/144 Hz targets |
| `BoundedExpressionEvaluator` | Pure C#, AOT-compatible math/comparison/boolean expression evaluator with depth and token limits | Guards against pathological formulas exhausting stack or CPU |
| `SlashCommandRegistry` | Slash command parser and completion registry (`SlashCommandDefinition` supports `IsHidden` and `ArgumentCompleter`) | Exposes `GetVisibleDefinitions`, `Complete`, and `CompleteArguments` |

```csharp
using System.Collections.Generic;
using GFramework.Gameplay.Common;

// Stable seed derivation per subsystem
int worldSeed = DeterministicSeed.FromString("campaign-alpha");
int lootSeed = DeterministicSeed.Combine(worldSeed, "loot", 3);

// Losslessly saveable deterministic RNG
var rng = new DeterministicRandom(lootSeed);
var savedRng = rng.CaptureState();
int roll1 = rng.NextInt(1, 101);
rng.RestoreState(savedRng);
int roll1Again = rng.NextInt(1, 101); // Identical to roll1

// Draw-without-replacement bag (music tracks, tips, encounter decks)
var tracks = new ShuffleBag<string>(["theme_a", "theme_b", "theme_c"], seed: (ulong)lootSeed, avoidConsecutiveRepeat: true);
string nextTrack = tracks.Next();

// Drain ordered domain events after a simulation tick
var pending = new List<string> { "spawned", "scored" };
string[] batch = EventBuffer.Drain(pending);

// Hierarchical gameplay tags, reference-counted sets, and composable queries
var alive = GameplayTag.Parse("State.Alive");
var burn = GameplayTag.Parse("Status.Debuff.Burn");
var debuff = GameplayTag.Parse("Status.Debuff");

var tags = new GameplayTagSet();
tags.Add(alive);
tags.Add(burn, count: 2);

var canCleanse = GameplayTagQuery.CreateBuilder()
    .RequireAll(alive)
    .RequireAny(debuff)
    .BlockAny(GameplayTag.Parse("Status.Immune"))
    .Build();

bool eligible = canCleanse.Matches(tags); // true (burn matches ancestor Status.Debuff)
```

::: warning `DeterministicRandom` is not cryptographic
Never use `DeterministicRandom` or `DeterministicSeed` for security tokens, session secrets, or reconnect tokens. For multiplayer reconnect tokens, use [HostSeatAuthority](../networking/index.md#authority).
:::

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Gameplay Stat Evaluation", "description": "Compose ordered modifiers with zero-allocation Evaluate and EvaluateWithTrace.", "href": "/game/gameplay-stats", "badge": "Stats"},
  {"title": "Game layer overview", "description": "Pair standalone gameplay rules with typed config tables, saves, UI, and scenes.", "href": "/game/index", "badge": "Game"}
]' />
