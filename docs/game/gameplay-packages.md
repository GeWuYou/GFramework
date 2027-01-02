---
title: "Standalone Gameplay Packages"
description: "Use GFramework.Gameplay.Common, Stats, Timing, and Grid in pure C# domain libraries, authoritative servers, or headless combat simulations with zero engine or DI dependencies."
packages: ["GeWuYou.GFramework.Gameplay.Common", "GeWuYou.GFramework.Gameplay.Stats", "GeWuYou.GFramework.Gameplay.Timing", "GeWuYou.GFramework.Gameplay.Grid"]
host: ".NET 10"
key_apis: ["GameplayTag", "GameplayTagSet", "GameplayTagQuery", "GameplayTagQueryBuilder", "DeterministicSeed", "DeterministicRandom", "WeightedDraftSampler", "ShuffleBag<T>", "EventBuffer", "EmbeddedRules", "FrameBudgetOptions", "BoundedExpressionEvaluator", "SlashCommandRegistry", "StatContainer", "StatEvaluator", "StatOperation", "StatModifierHandle", "StatContainerSnapshot", "FixedTimestepClock", "FixedTimestepOptions", "InputBuffer", "InputBuffer<TAction>", "CoyoteTime", "CooldownSet<TKey>", "TimedEffectTracker<TKey>", "TimedEffectSlot<TKey, TMetadata>", "TimedEffectStepper", "ActionClock<TActorId>", "GridPoint", "GridFootprint", "CircleSpanCache", "BoundedSpatialGrid<TItem>", "UniformSpatialHashGrid<TItem>", "SparseRowGrid<T>", "GridLineOfSight", "GridVisibilityMask", "FlatAStarWorkspace", "FlowFieldWorkspace"]
difficulty: "beginner"
---

# Standalone Gameplay Packages {#overview}

The hardest part of prototyping or scaling gameplay systems is rarely the algorithm itself—it's that core mechanics get tangled into engine nodes. Input buffering and coyote time end up glued inside `CharacterBody2D`, making pure C# unit tests impossible; RPG stats and status flags sprawl across a dozen scripts until adding "immune to burn" breaks five `if` statements; spatial hashing, fog of war, and RNG seeds drift across platforms and ruin deterministic replays.

The four `GFramework.Gameplay.*` packages extract these everyday gameplay building blocks into pure `.NET 10` libraries with **zero engine, zero DI container, and zero serialization dependencies**, fully compatible with NativeAOT. Drop them straight into a domain library, an authoritative multiplayer server, a test project, or any C# game—even if you never use `Architecture`.

## When to use (and when not to use) {#when-to-use}

- **When to use them**:
  - You want combat math, cooldowns, action-feel timing windows, deterministic RNG, spatial queries, or fog of war in a **pure C# domain layer** with millisecond unit tests and deterministic snapshots;
  - You need shared simulation code that runs identically on a Godot client and a headless authoritative server.
- **When NOT to use them**:
  - If your 2D game only checks proximity among five nodes and Godot's physics queries already cover it, you don't need to maintain a parallel `UniformSpatialHashGrid<TItem>`;
  - Never use `DeterministicRandom` for cryptographic tokens, session secrets, or reconnect tokens (use [Host Seat Authority](../networking/authority.md) for multiplayer reconnect tokens).

## Package map {#package-overview}

| NuGet package | Public namespace | Real game problems it solves |
| --- | --- | --- |
| `GeWuYou.GFramework.Gameplay.Common` | `GFramework.Gameplay.Common` | Hierarchical tags (`GameplayTag` / `GameplayTagSet` / `GameplayTagQuery`), stable seeds & snapshot-capable PRNG (`DeterministicSeed` / `DeterministicRandom` / `ShuffleBag<T>`), event draining, embedded rules, frame budgets, bounded formulas, and slash commands |
| `GeWuYou.GFramework.Gameplay.Stats` | `GFramework.Gameplay.Stats` | Stateful bucketed stat container (`StatContainer`) and zero-allocation evaluation (`StatEvaluator`) with source-based bulk removal and breakdown traces (see [Gameplay Stat Evaluation](./gameplay-stats.md)) |
| `GeWuYou.GFramework.Gameplay.Timing` | `GFramework.Gameplay.Timing` | Fixed-timestep clock (`FixedTimestepClock`), action-feel windows (`InputBuffer` / `CoyoteTime`), skill cooldowns (`CooldownSet<TKey>`), timed effects (`TimedEffectTracker<TKey>`), and turn/ATB clocks (`ActionClock<TActorId>`) |
| `GeWuYou.GFramework.Gameplay.Grid` | `GFramework.Gameplay.Grid` | Orthogonal coordinates & continuous footprints, zero-steady-state-allocation spatial hashing (`UniformSpatialHashGrid<TItem>`), tri-state fog of war (`GridVisibilityMask`), LOS/FOV, multi-goal A*, and incremental flow fields |

::: tip Clean package-to-namespace alignment
All four `GeWuYou.GFramework.Gameplay.*` packages align their public namespace directly with the package name (`GFramework.Gameplay.Common`, `GFramework.Gameplay.Stats`, `GFramework.Gameplay.Timing`, `GFramework.Gameplay.Grid`), with zero reverse dependency from `GFramework.Core`.
:::

## Common gameplay utilities & hierarchical tags (`GFramework.Gameplay.Common`) {#common}

### Hierarchical gameplay tags: `GameplayTag` / `GameplayTagSet` / `GameplayTagQuery` {#gameplay-tags}

Once character states grow beyond two booleans into categories like "crowd-control debuffs", "elemental DoTs", and "immune to all debuffs", flat enums turn brittle fast. Dot-separated hierarchical tags (such as `Status.Debuff.Burn`) keep complex state predicates composable:

- **`GameplayTag`**: immutable value type with case-sensitive ordinal comparison (ASCII letters, digits, `_`, `-`) and zero-allocation `IsValid(ReadOnlySpan<char>)` / `TryParse`.
- **`GameplayTagSet`**: **reference-counted** container with `O(1)` exact (`HasExactTag`) and hierarchical (`HasTag`) lookups. Adding `Status.Debuff.Burn` automatically satisfies `HasTag("Status.Debuff")`; removing one of two burn stacks keeps the tag active until its reference count reaches zero.
- **`GameplayTagQuery` / `GameplayTagQueryBuilder`**: compiles reusable immutable predicates from `RequireAll`, `RequireAny`, `BlockAny`, and nested sub-queries.

```csharp
using GFramework.Gameplay.Common;

var alive = GameplayTag.Parse("State.Alive");
var burn = GameplayTag.Parse("Status.Debuff.Burn");
var debuff = GameplayTag.Parse("Status.Debuff");
var immune = GameplayTag.Parse("Status.Immune");

var actorTags = new GameplayTagSet();
actorTags.Add(alive);
actorTags.Add(burn, count: 2); // Two stacked burn sources

// Cleanse is allowed only when alive, carrying any debuff, and not immune
var canCleanse = GameplayTagQuery.CreateBuilder()
    .RequireAll(alive)
    .RequireAny(debuff)
    .BlockAny(immune)
    .Build();

bool eligible = canCleanse.Matches(actorTags); // true (Burn matches ancestor Status.Debuff)
```

### Deterministic RNG & shuffle bags: `DeterministicRandom` and `ShuffleBag<T>` {#deterministic-random}

.NET randomizes `string.GetHashCode()` on every process restart, making it unsafe for level seeds, and `System.Random` cannot snapshot its internal state into mid-run checkpoints.

- **`DeterministicSeed`**: stable cross-process, cross-platform seed derivation (`FNV-1a` + `Murmur3`/`SplitMix64`) via `FromString`, `FromString64`, `Combine`, and `Combine64`.
- **`DeterministicRandom`**: lightweight SplitMix64 PRNG with zero-allocation `NextUInt64`, unbiased `NextInt`, `NextSingle`, `NextDouble`, pure order-independent child stream derivation (`Fork(ulong salt)` / `Derive(string salt)`), plus gameplay helpers (`NextRange`, `NextChance`, `Pick`, `Shuffle`, `PickWeightedIndex`, and zero-allocation selector `PickWeightedIndex<TState>`) and lossless `CaptureState()` / `RestoreState(...)`.
- **`WeightedDraftSampler`**: deterministic without-replacement weighted draw (`DrawDistinct<T, TState>`) with an optional final-slot guarantee predicate, safe exhaustion truncation, stack-allocated scratch buffers up to 128 candidates, and `ArrayPool<int>.Shared` fallback for larger pools.
- **`DeterministicStateHasher`**: zero-allocation streaming FNV-1a 64-bit value-type hasher (`Add(int/long/ulong/float/double/bool/ReadOnlySpan<char>)`, `Value`) with `-0.0`/`NaN` canonicalization and length-prefixed UTF-8 spans for replay and desync verification.
- **`ShuffleBag<T>`**: draw-without-replacement bag (great for music tracks, voice barks, and roguelike encounter decks) with `avoidConsecutiveRepeat: true` across reshuffles and full state snapshot/restore.

```csharp
using System.Collections.Generic;
using GFramework.Gameplay.Common;

// Derive isolated per-subsystem seeds so loot rolls never perturb world generation
int worldSeed = DeterministicSeed.FromString("expedition-042");
int lootSeed = DeterministicSeed.Combine(worldSeed, "loot", 3);

var rng = new DeterministicRandom(lootSeed);
var savedState = rng.CaptureState();
int firstRoll = rng.NextInt(1, 101);

// Restore exact RNG state on reload or replay
rng.RestoreState(savedState);
int replayRoll = rng.NextInt(1, 101); // Identical to firstRoll

// Draw without replacement; reshuffle cleanly without repeating the previous cycle's last item
var voiceLines = new ShuffleBag<string>(
    ["charge_01", "charge_02", "charge_03"],
    seed: (ulong)lootSeed,
    avoidConsecutiveRepeat: true);
string line = voiceLines.Next();

// Drain ordered domain events at the end of a simulation step
var pendingEvents = new List<string> { "enemy_spawned", "wave_cleared" };
string[] drained = EventBuffer.Drain(pendingEvents);
```

### Other lightweight tools in `Gameplay.Common` {#common-extras}

- **`EmbeddedRules`**: loads embedded assembly rule data via `ReadBytes` and zero-reflection NativeAOT `ReadJson<T>(..., JsonTypeInfo<T>)`.
- **`FrameBudgetOptions` / `FrameBudgetGovernor`**: derives downgrade/recovery thresholds for 30/60/120/144 Hz displays via `FrameBudgetOptions.ForRefreshRate(targetFps, ...)`.
- **`ZoomLodEvaluator` / `ZoomLodOptions` / `ZoomLodSnapshot`**: lives in `GFramework.Gameplay.Common.Display` and provides resolution-normalized (720p/1080p/1440p/4K) 4-tier hysteresis 2D zoom LOD (`Close` / `Medium` / `Far` / `Strategic`), supporting `Auto` / `HighDetail` / `Performance` preference biases, `FrameBudgetGovernor.CurrentTier > 0` frame-pressure tightening, and optional `MaxStrategicHeightRatio` clamping so high-DPI displays still reach `Strategic` overview at minimum zoom; on Godot, pair with `GodotUiLayoutMeasure.ResolveEffectiveViewportHeightPx(viewport)` to normalize stretched windows, `SubViewport`s, and headless renderers.
- **`BoundedExpressionEvaluator`**: pure C#, AOT-compatible math/comparison/boolean evaluator capped by token and depth limits, with custom numeric (`BoundedExpressionFunctionResolver`), string-argument (`BoundedExpressionStringFunctionResolver`), and static syntax validation (`TryValidate(expression, out error)`) hooks so malformed mod formulas can't blow the stack.
- **`SlashCommandRegistry`**: slash-command parser and completion registry supporting `IsHidden` commands and custom `ArgumentCompleter` delegates.

## Stateful stat containers & evaluation (`GFramework.Gameplay.Stats`) {#stats}

When a character wears equipment, receives percentage auras, and hits min/max clamps or overrides simultaneously, hand-written stat formulas quickly go out of order—and unequipping an item becomes a hunt for every modifier it added.

**`StatContainer`** builds on the zero-allocation `StatEvaluator` to give every entity a clean, deterministic stat sheet:

- **Default bucketed phases**: orders modifiers deterministically as `Add (100)` → `PercentAdd (200)` → `Multiply (300)` → `Maximum / Floor (400)` → `Minimum / Ceiling (500)` → `Override (600)`, with insertion-order tie-breaking inside each bucket. Use `StatOperation.Floor(value)` for lower bounds and `StatOperation.Ceiling(value)` for upper bounds to avoid `Min`/`Max` inversion mistakes.
- **Per-stat dirty caching**: only stats whose base value or modifiers changed are re-evaluated.
- **Handle & source removal**: remove individual entries by `StatModifierHandle`, or clear every stat affected by an item or buff in one call via `ClearSource(sourceId)`.
- **Traced breakdowns & immutable snapshots**: call `GetValue("Attack", out StatEvaluationTrace trace)` for UI tooltips, and `CaptureSnapshot()` for saves or network state sync.

```csharp
using GFramework.Gameplay.Stats;

var stats = new StatContainer();
stats.SetBaseValue("Attack", 100f);

var swordHandle = stats.AddModifier(
    "Attack",
    StatOperation.Add(20f),
    new StatOperationSource("Iron Sword", SourceId: "gear.sword", Category: "Equipment"));

stats.AddModifier(
    "Attack",
    StatOperation.PercentAdd(0.25f),
    new StatOperationSource("Battle Shout", SourceId: "buff.shout", Category: "Buff"));

// (100 + 20) * (1 + 0.25) = 150, with step-by-step provenance for UI tooltips
float finalAttack = stats.GetValue("Attack", out StatEvaluationTrace trace);
StatContainerSnapshot snapshot = stats.CaptureSnapshot();

// Clean up cleanly on unequip or dispel
stats.RemoveModifier(swordHandle);
stats.ClearSource("buff.shout");
```

See [Gameplay Stat Evaluation](./gameplay-stats.md) for the complete rule guide and the `Samples/TurnBasedStats` walkthrough.

## Deterministic timing, action feel, and status clocks (`GFramework.Gameplay.Timing`) {#timing}

### Input buffering & coyote time: `InputBuffer` and `CoyoteTime` {#input-buffer-coyote}

Whether an action or platformer game feels crisp or frustrating usually comes down to a 100-millisecond window: pressing jump 3 frames before touching the ground (**input buffering**), or pressing jump 2 frames after walking off a ledge (**coyote time**). Both ship as pure C# timers:

- **`InputBuffer` / `InputBuffer<TAction>`**: remembers buffered actions across a configurable expiration window (`Buffer`, `TryConsume`, `HasBuffered`, `GetRemaining`, `Advance`, `Clear`).
- **`CoyoteTime`**: tracks grounded/ledge grace windows (`MarkGrounded`, `LeaveGround`, `Advance`, `TryConsume`, `Reset`). Calling `LeaveGround()` while already airborne never resets the timer, and consuming the window closes it until `MarkGrounded()` is called again—preventing accidental mid-air double jumps.

```csharp
using GFramework.Gameplay.Timing;

var inputBuffer = new InputBuffer(defaultDurationSeconds: 0.12);
var coyote = new CoyoteTime(duration: 0.10, initiallyGrounded: true);

// Actor steps off a ledge; 40 ms later the player presses jump
coyote.LeaveGround();
coyote.Advance(0.04);
inputBuffer.Buffer("jump");

// Overlap between grace window and buffered input triggers one clean jump
if (coyote.CanTrigger && inputBuffer.TryConsume("jump") && coyote.TryConsume())
{
    // Apply jump impulse
}
```

### Fixed timesteps, cooldowns, timed effects, and turn clocks {#clocks-and-trackers}

- **`FixedTimestepClock`**: slices variable render frame deltas into deterministic logic ticks (e.g., `1.0 / 60.0`), caps catch-up spikes via `MaxStepsPerAdvance` and `FixedTimestepOverflow` (`DropOverflow`, `KeepOneStep`, `ClampBeforeAdvance`), supports deterministic single-step `StepOnce()`, exposes `[0, 1]` `InterpolationAlpha`, and supports `CaptureState()` / `RestoreState(...)`.
- **`CooldownSet<TKey>`**: manages skill and interaction cooldowns (`Start`, `StartOrExtend`, `Reduce`, `Tick`, snapshots) with zero steady-state heap allocations during `Tick`.
- **`TimedEffectTracker<TKey>`** / **`TimedEffectTracker<TKey, TMetadata>`**: tracks stackable timed effects (`RefreshDuration`, `ExtendDuration`, `AddStackAndRefresh`, `Replace`, and per-tick stack decay `DecayStacksOnTick`), dynamic stack adjustment (`TryAdjustStacks`), periodic DoT/HoT and expiration callbacks, version-guarded zero-allocation `ForEachActive<TState>` / `CopyActiveTo(Span<...>)`, and lossless snapshots. For entities carrying small status lists (`N <= 8`), **`TimedEffectSlot<TKey, TMetadata>`** + **`TimedEffectStepper`** step a plain `List` without dictionaries or steady-state allocations and remain safe under in-place callback mutations.
- **`ActionClock<TActorId>`**: deterministic turn-based / ATB gauge scheduler accumulating energy by actor speed toward `ActionThreshold`, with deterministic tie-breaking and `PeekTurnOrder`.

```csharp
using GFramework.Gameplay.Timing;

var clock = new FixedTimestepClock(new FixedTimestepOptions
{
    StepSeconds = 1.0 / 60.0,
    MaxStepsPerAdvance = 4,
    MaxDeltaSeconds = 0.25,
    Overflow = FixedTimestepOverflow.DropOverflow,
});

var cooldowns = new CooldownSet<string>();
var effects = new TimedEffectTracker<string>();
var turnClock = new ActionClock<string>(actionThreshold: 100.0);

cooldowns.Start("dash", 1.5);
effects.Apply(
    "poison",
    durationSeconds: 6.0,
    policy: TimedEffectStackPolicy.AddStackAndRefresh,
    stacks: 1,
    maxStacks: 5,
    intervalSeconds: 1.0);
turnClock.Register("hero", speed: 12.0);
turnClock.Register("boss", speed: 9.0);

int steps = clock.Advance(deltaSeconds: 0.05, dt =>
{
    cooldowns.Tick(dt);
    effects.Tick(dt);
});
```

## Spatial indexing, fog of war, and pathfinding (`GFramework.Gameplay.Grid`) {#grid}

In tactics, tower defense, survival, or horde-action games, allocating fresh lists and coordinate buffers every frame quickly turns GC pauses into visible stutters. `GFramework.Gameplay.Grid` provides allocation-conscious hot-path primitives:

- **`GridPoint` / `GridFootprint` / `QuantizedGridCullWindow` / `CircleSpanCache`**: `checked` orthogonal coordinates (`Zero`, `CardinalDirections`, `AllDirections`, `Center`, `+`/`-`, `EuclideanTo`, `NormalizeCardinal`/`NormalizeOctant`, zero-allocation `WriteNeighbors`), multi-tile footprints (`IsMultiTile`, `GetOrigin`, `ClosestEdgePoint`, `DistanceBetween`, overlap separation), chunk-aligned hysteresis viewport culling via `QuantizedGridCullWindow` (stabilizes `GridRect` bounds during smooth pan/zoom to avoid per-pixel static batch rebuilds), and cached circle row spans.
- **`BoundedSpatialGrid<TItem>` & `UniformSpatialHashGrid<TItem>`**: choose `BoundedSpatialGrid<TItem>` for fixed `[0..Width) × [0..Height)` maps with zero hash collisions, value-type `QueryCell` iteration, and zero-closure `QueryRect<TState>` / `QueryRadius<TState>`; choose `UniformSpatialHashGrid<TItem>` for unbounded continuous worlds with `O(1)` generation clearing, deterministic FIFO ordering, and zero-closure `Action<TItem, TState>` / `Span<TItem>` queries.
- **`GridVisibilityMask` + `GridLineOfSight`**: Bresenham / Supercover line-of-sight and symmetric 8-octant recursive shadowcasting FOV (including exact float-radius `RevealFieldOfView(GridPoint, float, ...)` and continuous-center `RevealCircle(float cx, float cy, float radius)`). `GridVisibilityMask` uses per-frame generation stamps so `BeginFrame()` downgrades previous `Visible` cells to `Explored` in `O(1)` without scanning the whole map; for zero-allocation exploration-only reveals (preserving current-frame `Visible` cells) or first-discovery checks, use `TryMarkVisible`, `MarkExplored`, `RevealExploredRect`, and integer/float `RevealExploredCircle`, alongside `CaptureState()` / `RestoreState(GridVisibilityMaskState)` for saving fog of war.
- **Sparse layers & pathfinding**: `SparseRowGrid<T>` lazily allocates sparse overlays per row; `FlatAStarWorkspace.TryFindPathToAny` searches to the nearest goal in one pass; `FlowFieldWorkspace` exposes a read-only `Distances` span, supports optional 8-way propagation with corner-cutting protection (4-way default), bakes central-difference directions, and supports weighted incremental relaxation.

```csharp
using System.Collections.Generic;
using GFramework.Gameplay.Grid;

// 1) Zero-steady-state-allocation spatial hash: clear and query nearby enemies each frame
var spatial = new UniformSpatialHashGrid<int>(cellSize: 64f, bucketCount: 1024, initialCapacity: 256);
var hits = new List<int>(32);

spatial.Clear();
spatial.Insert(item: 101, x: 120f, y: 80f);
spatial.Insert(item: 102, x: 145f, y: 92f);

hits.Clear(); // QueryRadius appends rather than clearing, allowing multi-query composition
int nearbyCount = spatial.QueryRadius(centerX: 130f, centerY: 85f, radius: 40f, results: hits);

// 2) Tri-state fog of war: O(1) frame rollover + validated persistence snapshots
var fog = new GridVisibilityMask(width: 32, height: 32);
fog.BeginFrame();
fog.RevealCircle(new GridPoint(8, 8), radius: 5);

GridVisibilityMaskState fogSnapshot = fog.CaptureState();
var restoredFog = new GridVisibilityMask(width: 32, height: 32);
restoredFog.RestoreState(fogSnapshot);
```

## Common pitfalls {#common-pitfalls}

::: warning Pitfall 1: Using `DeterministicRandom` for security or reconnect tokens
`DeterministicRandom` uses SplitMix64 for fast deterministic replays—it is **not** cryptographically secure. Always use `RandomNumberGenerator` or [Host Seat Authority](../networking/authority.md) for session secrets and multiplayer reconnect tokens.
:::

- **Pitfall 2: Forgetting to clear `results` before calling `UniformSpatialHashGrid.QueryRadius` / `QueryRect`**
  Both methods intentionally append to `results` without calling `Clear()` so you can combine multiple spatial queries into one reused buffer. Clear your list yourself before each standalone query.
- **Pitfall 3: Mutating gameplay containers from multiple threads simultaneously**
  To keep hot paths lock-free, `StatContainer`, `GameplayTagSet`, `FixedTimestepClock`, `CooldownSet<TKey>`, and `UniformSpatialHashGrid<TItem>` have **no internal locks**. Drive them from one simulation thread or an outer synchronization boundary.
- **Pitfall 4: Comparing `GameplayTag.Value` strings instead of using hierarchical lookups**
  When checking whether an actor has any debuff, call `tags.HasTag(GameplayTag.Parse("Status.Debuff"))`. Reserve `HasExactTag` for cases where you specifically require an exact leaf match.

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title": "Gameplay Stat Evaluation", "description": "Deep dive into StatEvaluator, StatContainer buckets, traces, and the TurnBasedStats sample.", "href": "/game/gameplay-stats", "badge": "Stats"},
  {"title": "Host Seat Authority & Sync", "description": "Run deterministic gameplay rules inside an authoritative room with secure reconnect tokens.", "href": "/networking/authority", "badge": "Networking"},
  {"title": "Game Systems Overview", "description": "Combine standalone gameplay packages with typed configs, saves, UI, and scene routing.", "href": "/game/index", "badge": "Game"}
]' />
