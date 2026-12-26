---
title: "Utilities"
description: "Standalone formatting, deterministic fixed-timestep simulation clocks, embedded rules, event buffers, deterministic randomness, and grid coordinate helpers."
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Gameplay.Timing", "GeWuYou.GFramework.Gameplay.Common", "GeWuYou.GFramework.Gameplay.Grid"]
host: ".NET 8/9/10"
key_apis: ["FixedTimestepClock", "FixedTimestepOptions", "FixedTimestepOverflow", "FixedTimestepState", "EmbeddedRules", "EventBuffer", "DeterministicSeed", "DeterministicRandom", "ShuffleBag<T>", "GridPoint", "FlowFieldWorkspace", "FlatAStarWorkspace", "HierarchicalGridPathfinder", "HierarchicalPathQueryWorkspace", "NumericDisplayFormatter"]
difficulty: "intermediate"
---

# Utilities {#overview}

Write stateless calculations as plain C# functions, and pass clocks, loaders, and storage through constructors to services that touch runtime resources. GFramework keeps general-purpose helpers decoupled from engine loops so pure domain rules and headless simulations can adopt only the packages they need.

## Entry Point Index

| Need | Entry Point | Package |
| --- | --- | --- |
| Compact & custom numeric display | `NumericDisplayFormatter`, `NumericDisplay`, [General Extensions](./extensions.md) | `GeWuYou.GFramework.Core` |
| Deterministic fixed-step simulation clock | `FixedTimestepClock` (`GFramework.Core.Time`) | `GeWuYou.GFramework.Gameplay.Timing` (forwarded by `GeWuYou.GFramework.Core`) |
| Embedded JSON/binary rule assets & event buffers | `EmbeddedRules`, `EventBuffer` (`GFramework.Gameplay.Common`) | `GeWuYou.GFramework.Gameplay.Common` |
| Cross-platform deterministic seeds, PRNG, and shuffle bags | `DeterministicSeed`, `DeterministicRandom`, `ShuffleBag<T>` (`GFramework.Gameplay.Common`) | `GeWuYou.GFramework.Gameplay.Common` |
| Integer grid coordinates, flow fields, flat A*, and hierarchical HPA* pathfinding | `GridPoint`, `FlowFieldWorkspace`, `FlatAStarWorkspace`, `HierarchicalGridPathfinder` (`GFramework.Gameplay.Grid`) | `GeWuYou.GFramework.Gameplay.Grid` |
| Localized text tables & deferred messages | [Game Text Localization](./localization.md) | `GeWuYou.GFramework.Core` |
| Explicit absence or failure values | [Option and Result](./functional.md) | `GeWuYou.GFramework.Core` |
| Reusable objects or shared assets | [Object Pools](./pool.md) · [Resource Leases](./resource.md) | `GeWuYou.GFramework.Core` |

All packages listed above target `net8.0`, `net9.0`, and `net10.0`. See [Standalone Gameplay Packages](../game/gameplay-packages.md) for the zero-engine gameplay package overview.

## Fixed-Step Simulation Clock

Pure rule libraries can install `GeWuYou.GFramework.Gameplay.Timing` directly without referencing `GeWuYou.GFramework.Core`. Projects already referencing `GeWuYou.GFramework.Core` continue using the `GFramework.Core.Time` namespace seamlessly via `[assembly: TypeForwardedTo(typeof(FixedTimestepClock))]` (ensure the matching version of `GeWuYou.GFramework.Gameplay.Timing` is deployed alongside Core).

```bash
dotnet add package GeWuYou.GFramework.Gameplay.Timing
```

```csharp
using System;
using GFramework.Core.Time;

var clock = new FixedTimestepClock(new FixedTimestepOptions
{
    StepSeconds = 0.05,
    MaxStepsPerAdvance = 8,
    MaxDeltaSeconds = 0.25,
    Overflow = FixedTimestepOverflow.ClampBeforeAdvance,
    DrainOnZeroDelta = false,
});

// Advance by frame seconds and run fixed simulation ticks.
int executed = clock.AdvanceWhile(0.15, stepSeconds =>
{
    Console.WriteLine($"Step {clock.TotalSteps}, dt={stepSeconds}");
    // Returning false pauses early while leaving remaining backlog inside the clock.
    return clock.TotalSteps < 2;
});

// Capture and restore full state, including multi-step backlog, TimeScale, and IsPaused.
FixedTimestepState snapshot = clock.CaptureState();
clock.RestoreState(snapshot);

Console.WriteLine($"Executed={executed}, Remaining={clock.Accumulator:F3}, Alpha={clock.InterpolationAlpha:F2}");
```

### Overflow & Backlog Rules

Input `deltaSeconds` is clamped by `MaxDeltaSeconds` **first**, then multiplied by `TimeScale`. While `IsPaused` is `true` or `TimeScale == 0`, no new time is accumulated.

| `FixedTimestepOverflow` | Behavior When `MaxStepsPerAdvance` Is Hit with Full Steps Remaining |
| --- | --- |
| `DropOverflow` (default) | Preserves sub-step remainder; drops all remaining overflow if a full step still remains after reaching `MaxStepsPerAdvance`. |
| `KeepOneStep` | Caps leftover backlog to at most one `StepSeconds`. |
| `ClampBeforeAdvance` | Clamps total available time to `MaxStepsPerAdvance * StepSeconds` before entering the step loop. |

Additional contracts:

- **`AdvanceWhile`**: If the callback returns `false` (or pauses/resets the clock), the already-executed step counts toward the returned total, and unconsumed backlog remains in `Accumulator`.
- **`DrainOnZeroDelta`**: When `true`, passing `0.0` seconds still drains any existing accumulated backlog; when `false` (default), `0.0` returns `0` immediately.
- **`Reset` vs. `RestoreState`**: `Reset(totalSteps, accumulator)` requires `0 <= accumulator < StepSeconds`. To restore a mid-pause multi-step backlog, use `RestoreState(FixedTimestepState)` on a clock configured with the exact same `StepSeconds`. When upgrading replay versions, verify boundary-frame step counts and event ordering first.

## Embedded Rules, Event Buffers, and Deterministic Randomness

Install `GeWuYou.GFramework.Gameplay.Common` for zero-dependency rule-loading, event batching, and deterministic PRNG primitives:

```bash
dotnet add package GeWuYou.GFramework.Gameplay.Common
```

- **`EmbeddedRules.ReadBytes(assembly, name)` & `ReadJson<T>(assembly, name, options, validate)`**: Reads manifest-embedded resources by assembly and full logical resource name without holding streams or global state. Hash the raw bytes from `ReadBytes` when you need content fingerprints; pass `validate` to `ReadJson<T>` to enforce domain invariants before returning.
- **`EventBuffer.Drain<T>(IList<T> events)`**: Copies a caller-owned ordered list into an independent `T[]` batch and clears the list while preserving its capacity. Call inside your simulation session's synchronization boundary.
- **`DeterministicSeed`**: Cross-process, cross-platform seed derivation using FNV-1a and Murmur3 (`Mix32`) / SplitMix64 (`Mix64`) avalanche mixing across integers (`Combine`, `Combine64`) and UTF-8 strings (`FromString`, `FromString64`). Unlike `string.GetHashCode()`, outputs stay identical across restarts and CPU architectures.
- **`DeterministicRandom`**: Lightweight, zero-allocation SplitMix64 PRNG supporting unbiased `NextInt`, `NextUInt64`, `NextSingle`, `NextDouble`, and lossless checkpointing via `CaptureState()` / `RestoreState(DeterministicRandomState)`.
- **`ShuffleBag<T>`**: Fisher-Yates draw-without-replacement bag backed by `DeterministicRandom`. Automatically reshuffles when a cycle finishes and, when `avoidConsecutiveRepeat` is `true` (default), swaps the first draw of a new cycle when distinct items exist so consecutive cycles do not repeat back-to-back.

```csharp
using System;
using System.Collections.Generic;
using GFramework.Gameplay.Common;

// Derive isolated deterministic subsystem seeds from a readable run code.
ulong runSeed = DeterministicSeed.FromString64("DAILY-2026-04-15");
ulong lootSeed = DeterministicSeed.Combine64(runSeed, 1UL, 42UL);

var rng = new DeterministicRandom(lootSeed);
DeterministicRandomState checkpoint = rng.CaptureState();
int rollA = rng.NextInt(1, 101);

rng.RestoreState(checkpoint);
int rollB = rng.NextInt(1, 101); // Guaranteed equal to rollA

var bag = new ShuffleBag<string>(["fire", "ice", "lightning"], seed: lootSeed);
string firstDraw = bag.Next();

// Drain an ordered simulation event list into an independent snapshot array.
var pendingEvents = new List<string> { "Spawned", "Hit" };
string[] batch = EventBuffer.Drain(pendingEvents);
Console.WriteLine($"Rolls={rollA}/{rollB}, Draw={firstDraw}, Batch={batch.Length}, Pending={pendingEvents.Count}");
```

## Grid Coordinates

Install `GeWuYou.GFramework.Gameplay.Grid` for lightweight 2D integer grid coordinates:

```bash
dotnet add package GeWuYou.GFramework.Gameplay.Grid
```

`GridPoint(int X, int Y)` is a `readonly record struct` providing checked arithmetic (`Offset`), `ManhattanTo`, `ChebyshevTo`, `DistanceSquaredTo`, and zero-allocation orthogonal neighbor generation via `WriteNeighbors(Span<GridPoint>)` in deterministic order: **right `(X+1, Y)`**, **left `(X-1, Y)`**, **down `(X, Y+1)`**, **up `(X, Y-1)`**. Map bounds, obstacles, and persistence schemas remain owned by the caller.

```csharp
using System;
using GFramework.Gameplay.Grid;

var origin = new GridPoint(3, 4);
var target = origin.Offset(2, -1); // (5, 3)
int manhattan = origin.ManhattanTo(target);           // 3
int chebyshev = origin.ChebyshevTo(target);           // 2
int distSq = origin.DistanceSquaredTo(target);        // 5

Span<GridPoint> neighbors = stackalloc GridPoint[4];
origin.WriteNeighbors(neighbors); // (4,4), (2,4), (3,5), (3,3)
Console.WriteLine($"M={manhattan}, C={chebyshev}, D2={distSq}, Right={neighbors[0]}");
```

### Flow Fields, Flat A*, and Hierarchical Pathfinding

`FlowFieldWorkspace` reuses flat buffers for multi-source orthogonal distance fields with optional `activeBounds` clipping, reverse weighted fields (`ComputeWeighted`, using Dial buckets or binary-heap Dijkstra for high `maxStepCost`, paying the destination cell's entry cost when stepping toward a goal so `GetDistance` returns minimum remaining to-goal cost), incremental relaxation (`OpenRegion` / `OpenRegions`, restricted to unweighted fields and scoped to the active bounds of the latest `Compute`), zero-allocation `TState` overloads, and optional cached direction baking (`BakeDirections` / `TryGetBakedDirection`).

`FlatAStarWorkspace` uses generation-stamped resets and a 64-bit packed binary min-heap for 4/8-way movement, corner-cutting prevention, integer step-cost multipliers, node evaluation budgets, `activeBounds` clipping, and zero steady-state allocation output into `List<GridPoint>` or `Span<GridPoint>`.

`HierarchicalGridPathfinder` provides pure C#, AOT-compatible HPA* (Hierarchical A*) pathfinding on 4-way weighted grids (`byte` cost: `0` = blocked, `1..255` = step cost). It partitions large maps into fixed-size clusters, extracts optimal shared-border entrances into an immutable CSR snapshot, supports incremental updates via `SetCellCost` + `RebuildDirtyClusters()`, and serves lock-free concurrent read-only queries with zero steady-state heap allocations per caller-owned `HierarchicalPathQueryWorkspace`.

| Scenario | Recommended Type | Key Characteristics |
| --- | --- | --- |
| Many units sharing a few goals | `FlowFieldWorkspace` | Single distance field sampled by all units; supports reverse weighted fields and direction baking. |
| Small-to-medium grids, exact global optimality, or 8-way movement | `FlatAStarWorkspace` | Generation-stamped resets, 64-bit packed min-heap, corner-cutting control, and `activeBounds` clipping. |
| High-frequency, long-distance point-to-point queries on large 4-way weighted grids | `HierarchicalGridPathfinder` | Hierarchical CSR abstract graph, dirty-cluster incremental rebuilds, and lock-free zero-allocation workspaces. |

```csharp
using System;
using System.Collections.Generic;
using GFramework.Gameplay.Grid;

var flow = new FlowFieldWorkspace(8, 8);
GridPoint[] goals = [new(0, 0), new(7, 7)];
flow.Compute(goals, static (_, _) => true, new GridRect(0, 0, 8, 8));
flow.OpenRegions([new GridRect(3, 3, 2, 2)], static (_, _) => true); // Unweighted fields only; respects activeBounds
flow.BakeDirections();
bool hasDir = flow.TryGetBakedDirection(2, 2, out float dx, out float dy);

flow.ComputeWeighted(goals, static (_, _) => true, static (x, y) => x == 4 ? 10 : 1, maxStepCost: 31);
var weightedDir = flow.GetCellDirection(3, 0);

var astar = new FlatAStarWorkspace(8, 8);
var path = new List<GridPoint>(32);
bool found = astar.TryFindPath(
    new GridPoint(0, 0),
    new GridPoint(7, 7),
    static (_, _) => true,
    path,
    allowDiagonal: true,
    preventCornerCutting: true,
    getStepCost: static (x, y) => x == 4 ? 5 : 1,
    maxEvaluatedNodes: 256,
    activeBounds: new GridRect(0, 0, 8, 8));

var hpa = new HierarchicalGridPathfinder(128, 128, clusterSize: 32, maxEntranceWidth: 16);
hpa.LoadPassability(static (x, y) => !(x == 64 && y is >= 10 and <= 90));
hpa.Build();
var hpaWorkspace = hpa.CreateQueryWorkspace();
var hpaPath = new List<GridPoint>(256);
bool hpaFound = hpa.TryFindPath(new GridPoint(4, 20), new GridPoint(120, 80), hpaWorkspace, hpaPath);
hpa.SetCellCost(64, 50, 1);
int rebuiltClusters = hpa.RebuildDirtyClusters();

Console.WriteLine($"Baked={hasDir} ({dx},{dy}), WeightedDir={weightedDir}, Found={found}, Steps={path.Count}, Hpa={hpaFound} ({hpaPath.Count}), Rebuilt={rebuiltClusters}");
```

## Key API & Contract

| API | Namespace | Responsibility | Threading & Ownership |
| --- | --- | --- | --- |
| `FixedTimestepClock` | `GFramework.Core.Time` | Fixed-step accumulator with `Advance`, `AdvanceWhile`, `CaptureState`, `RestoreState`, `Reset`, and `InterpolationAlpha`. | Not internally locked; drive on the simulation session's single thread or synchronization boundary. |
| `EmbeddedRules` / `EventBuffer` | `GFramework.Gameplay.Common` | Stateless embedded resource reader and caller-owned list drainer (`Drain` / zero-allocation `DrainTo`). | `EventBuffer.Drain` and `DrainTo` require external synchronization if lists are accessed concurrently. |
| `DeterministicSeed` / `DeterministicRandom` / `ShuffleBag<T>` | `GFramework.Gameplay.Common` | Cross-platform deterministic seed derivation, SplitMix64 PRNG, and no-repeat shuffle bag. | Non-cryptographic; `DeterministicRandom` and `ShuffleBag<T>` are stateful and not thread-safe. |
| `GridPoint` | `GFramework.Gameplay.Grid` | Immutable 2D integer coordinate with checked distance calculations and `WriteNeighbors`. | Pure value type; throws `OverflowException` on `Int32` overflow and `ArgumentException` if `output.Length < 4`. |
| `FlowFieldWorkspace` | `GFramework.Gameplay.Grid` | Reusable multi-source orthogonal flow field: `Compute` (optional `activeBounds`), `ComputeWeighted`, `OpenRegion`/`OpenRegions` (unweighted fields within `activeBounds`), `TState` overloads, `BakeDirections`. | Not thread-safe; use one instance per thread or worker. |
| `FlatAStarWorkspace` | `GFramework.Gameplay.Grid` | Reusable flat-array A* pathfinder with 4/8-way movement, corner cutting, cost multipliers, budgets, bounds, and `List`/`Span` output. | Not thread-safe; zero steady-state heap allocation with pre-sized buffers and non-capturing delegates. |
| `HierarchicalGridPathfinder` / `HierarchicalPathQueryWorkspace` | `GFramework.Gameplay.Grid` | 4-way weighted HPA* hierarchical pathfinding, dirty-cluster incremental rebuilds, and abstract waypoint queries (`TryFindAbstractPath`). | Immutable snapshots enable lock-free concurrent read-only queries with zero steady-state allocations per workspace; synchronize writers externally. |
| `NumericDisplayFormatter` | `GFramework.Core.Utility.Numeric` | Formats `INumber<T>` values with suffix rules (`NumericSuffixFormatRule.InternationalCompact` by default). | Stateless once constructed; safe for concurrent formatting. |

## Pitfalls & Best Practices

::: warning Never Use `DeterministicRandom` for Security
`DeterministicRandom` and `DeterministicSeed` are designed for reproducible gameplay simulation and replays, **not** cryptography. Never use them for auth tokens, session IDs, or encryption keys.
:::

::: warning Do Not Use `string.GetHashCode()` for Replay Seeds
.NET randomizes `string.GetHashCode()` per process for hash-flood protection. Always use `DeterministicSeed.FromString` or `FromString64` when deriving seeds from level names or player-entered codes.
:::

::: warning Match `StepSeconds` on `RestoreState`
`FixedTimestepClock.RestoreState(state)` throws `ArgumentOutOfRangeException` if `state.StepSeconds != clock.StepSeconds`, preventing silent physics drift when loading snapshots from incompatible tick rates.
:::

## Related Topics

- [Standalone Gameplay Packages](../game/gameplay-packages.md) — Overview of all zero-engine `GFramework.Gameplay.*` packages including `StatEvaluator`.
- [General Extensions](./extensions.md) — `ToCompactString`, `ToDisplayString`, `ArrayPoolExtensions`, and `SpanExtensions`.
- [Game Text Localization](./localization.md) — Text tables and `LocalizedMessage`.
- [Option and Result](./functional.md) — Functional absence and failure handling.
