---
title: "GFramework.Gameplay.Stats API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Gameplay.Stats."
packages:
  - "GeWuYou.GFramework.Gameplay.Stats"
doc_type: "reference"
generated: true
---

# GFramework.Gameplay.Stats {#overview}

Engine-independent ordered evaluation of gameplay statistics.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Gameplay.Stats` |
| Assembly | `GFramework.Gameplay.Stats` |
| Target Frameworks | `net10.0` |
| Namespaces | 1 |
| Documented Types | 13 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-gameplay-stats) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Gameplay.Stats`](#ns-gframework-gameplay-stats) | 13 |

## `GFramework.Gameplay.Stats` {#ns-gframework-gameplay-stats}

### `StatContainer` {#type-gframework-gameplay-stats-statcontainer}

`public sealed class StatContainer`

Stateful, bucketed stat container managing base values, handle-tracked modifiers, per-stat dirty-flag caching, source-based bulk removal, traced evaluation, and immutable snapshots backed by `StatEvaluator`.

> Modifiers on each stat are deterministically ordered by bucket `Order` ascending and then by insertion sequence (`StatModifierHandle.Id`) ascending. When no explicit order is supplied, `StatContainer.GetDefaultOrder(StatOperationKind)` groups operations in standard gameplay phases (`Add` -&gt; `PercentAdd` -&gt; `Multiply` -&gt; `Maximum` -&gt; `Minimum` -&gt; `Override`) so consecutive `PercentAdd` modifiers stack additively. This container has no internal locks; drive it from the owning simulation thread.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatContainer(IEqualityComparer<string>? comparer)` | Initializes an empty `StatContainer`. |
| Property | `int ModifierCount { get; }` | Gets the total number of active modifiers across all stats. |
| Property | `int StatCount { get; }` | Gets the number of stats currently registered in this container. |
| Property | `IReadOnlyCollection<string> StatKeys { get; }` | Gets a live read-only view of all registered stat keys. |
| Method | `bool ContainsStat(string statKey)` | Determines whether `statKey` exists in this container. Returns: `true` if registered; otherwise `false`. |
| Method | `bool IsDirty(string statKey)` | Determines whether `statKey` currently requires re-evaluation. Returns: `true` if the stat is dirty; otherwise `false`. |
| Method | `bool RemoveModifier(StatModifierHandle handle)` | Removes a previously registered modifier by its handle. Returns: `true` if the modifier was found and removed; otherwise `false`. |
| Method | `bool RemoveStat(string statKey)` | Removes `statKey` and all modifiers currently attached to it. Returns: `true` if the stat existed and was removed; otherwise `false`. |
| Method | `bool TryGetBaseValue(string statKey, out float baseValue)` | Attempts to retrieve the base value of `statKey`. Returns: `true` if `statKey` is registered; otherwise `false`. |
| Method | `bool TryGetValue(string statKey, out float value)` | Attempts to get the evaluated value of `statKey`, returning the cached value when not dirty. Returns: `true` if `statKey` is registered; otherwise `false`. |
| Method | `float GetBaseValue(string statKey)` | Gets the base value of `statKey`. Returns: The base value before modifiers. |
| Method | `float GetValue(string statKey)` | Gets the evaluated value of `statKey`, returning the cached value when the stat is not dirty. Returns: The evaluated stat value. |
| Method | `float GetValue(string statKey, out StatEvaluationTrace trace)` | Evaluates `statKey` and captures its full step-by-step `StatEvaluationTrace`. Returns: The evaluated final stat value. |
| Method | `int ClearModifiers()` | Removes all modifiers across every stat while preserving all registered base values. Returns: The total number of modifiers removed. |
| Method | `int ClearModifiers(string statKey)` | Removes all modifiers attached to `statKey` while preserving its base value. Returns: The number of modifiers removed. |
| Method | `int ClearSource(string sourceId)` | Removes all modifiers across all stats whose `StatOperationSource.SourceId` matches `sourceId`. Returns: The number of modifiers removed. |
| Method | `int GetDefaultOrder(StatOperationKind kind)` | Returns the default bucket evaluation order for `kind`. Returns: The default bucket order value (lower values evaluate earlier). |
| Method | `IReadOnlyList<StatModifierEntry> GetModifiers(string statKey)` | Returns a read-only snapshot of active modifiers on `statKey` in evaluation order. Returns: An immutable ordered list of active modifiers (empty if the stat has none). |
| Method | `StatContainerSnapshot CaptureSnapshot()` | Evaluates all dirty stats and captures an immutable `StatContainerSnapshot` of all current evaluated and base values. Returns: An immutable snapshot independent of subsequent mutations to this container. |
| Method | `StatEvaluationTrace EvaluateWithTrace(string statKey)` | Evaluates `statKey` via `StatEvaluator.EvaluateWithSourceTrace(float, ReadOnlySpan<StatOperation>, ReadOnlySpan<StatOperationSource>)`, refreshes the per-stat cache, and returns the detailed provenance trace. Returns: An immutable `StatEvaluationTrace` detailing every applied modifier step. |
| Method | `StatModifierHandle AddModifier(string statKey, StatOperation operation, StatOperationSource source, int? order)` | Registers a modifier on `statKey` (creating the stat with a base value of `0` if needed) and returns a unique `StatModifierHandle`. Returns: The unique handle assigned to this modifier. |
| Method | `void Clear()` | Removes all stats, base values, and modifiers from the container. |
| Method | `void SetBaseValue(string statKey, float baseValue)` | Sets or updates the base value for `statKey` and marks the stat dirty if the value changed. |

### `StatContainerSnapshot` {#type-gframework-gameplay-stats-statcontainersnapshot}

`public sealed class StatContainerSnapshot`

Immutable snapshot of evaluated stat values and base values captured from a `StatContainer`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatContainerSnapshot(IReadOnlyDictionary<string, float> values, IReadOnlyDictionary<string, float> baseValues, IEqualityComparer<string>? comparer)` | Initializes a `StatContainerSnapshot` by defensively copying the supplied evaluated and base value maps. |
| Property | `int Count { get; }` | Gets the number of stats captured in this snapshot. |
| Property | `IReadOnlyDictionary<string, float> BaseValues { get; }` | Gets an immutable map of stat keys to their base values. |
| Property | `IReadOnlyDictionary<string, float> Values { get; }` | Gets an immutable map of stat keys to their evaluated values. |
| Method | `bool ContainsStat(string statKey)` | Determines whether this snapshot contains `statKey`. Returns: `true` if `statKey` is present; otherwise `false`. |
| Method | `bool TryGetBaseValue(string statKey, out float baseValue)` | Attempts to retrieve the base value of `statKey`. Returns: `true` if `statKey` is present; otherwise `false`. |
| Method | `bool TryGetValue(string statKey, out float value)` | Attempts to retrieve the evaluated value of `statKey`. Returns: `true` if `statKey` is present; otherwise `false`. |
| Method | `float GetBaseValue(string statKey)` | Gets the base value of `statKey`. Returns: The base stat value. |
| Method | `float GetValue(string statKey)` | Gets the evaluated value of `statKey`. Returns: The evaluated stat value. |

### `StatEvaluationTrace` {#type-gframework-gameplay-stats-statevaluationtrace}

`public sealed class StatEvaluationTrace`

Captures the base value, per-step intermediate results, and final value of a stat evaluation.

> Use this diagnostic result for inspector panels and tooltips; hot simulation paths should continue calling `StatEvaluator.Evaluate(float, ReadOnlySpan<StatOperation>)` to stay allocation-free.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatEvaluationTrace(float baseValue, float finalValue, IReadOnlyList<StatTraceEntry> steps)` | Initializes an immutable stat evaluation trace by defensively copying `steps`. |
| Property | `float BaseValue { get; }` | Gets the initial value before any operations. |
| Property | `float FinalValue { get; }` | Gets the final value after all operations have been applied. |
| Property | `IReadOnlyList<StatTraceEntry> Steps { get; }` | Gets the ordered per-step evaluation entries. |

### `StatEvaluator` {#type-gframework-gameplay-stats-statevaluator}

`public static class StatEvaluator`

Evaluates numeric gameplay modifiers in the order chosen by the caller.

> The caller owns rule order, effect eligibility, timing and state. This stateless evaluator has no engine or service requirements and makes no allocations on its successful path.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `float Evaluate(float baseValue, ReadOnlySpan<StatOperation> operations)` | Applies each operation to the running value and returns the final value. Returns: The evaluated value using standard single-precision floating-point arithmetic. |
| Method | `float EvaluateInto(float baseValue, ReadOnlySpan<StatOperation> operations, Span<StatTraceEntry> destination, out int writtenCount, ReadOnlySpan<StatOperationSource> sources)` | Applies each operation to the running value and writes intermediate `StatTraceEntry` steps directly into `destination` with zero heap allocations. Returns: The evaluated final stat value. |
| Method | `StatEvaluationTrace EvaluateWithSourceTrace(float baseValue, ReadOnlySpan<StatOperation> operations, ReadOnlySpan<StatOperationSource> sources)` | Applies each operation to the running value and records every intermediate step together with structured `StatOperationSource` provenance metadata (label, source ID, and category). Returns: An immutable trace containing the base value, final value, and ordered step details. |
| Method | `StatEvaluationTrace EvaluateWithTrace(float baseValue, ReadOnlySpan<StatOperation> operations, ReadOnlySpan<string?> labels)` | Applies each operation to the running value and records every intermediate step for breakdown or inspector UI. Returns: An immutable trace containing the base value, final value, and ordered step details. |
| Method | `StatTraceBuilder CreateTraceBuilder(float baseValue, Span<StatTraceEntry> buffer)` | Creates a stack-only, zero-allocation `StatTraceBuilder` over an optional caller-owned `Span<T>` trace buffer (leave empty to evaluate without recording trace entries). Returns: A zero-allocation `StatTraceBuilder` initialized at `baseValue`. |

### `StatModifierEntry` {#type-gframework-gameplay-stats-statmodifierentry}

`public readonly struct StatModifierEntry`

Immutable view of an active modifier registered in a `StatContainer`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatModifierEntry(StatModifierHandle Handle, string StatKey, StatOperation Operation, int Order, StatOperationSource Source)` | Immutable view of an active modifier registered in a `StatContainer`. |
| Property | `int Order { get; init; }` | Bucket evaluation order (lower values evaluate first). |
| Property | `StatModifierHandle Handle { get; init; }` | Unique handle identifying the modifier registration. |
| Property | `StatOperation Operation { get; init; }` | The numeric stat operation performed by this modifier. |
| Property | `StatOperationSource Source { get; init; }` | Structured provenance metadata associated with the modifier. |
| Property | `string StatKey { get; init; }` | The stat key to which this modifier applies. |

### `StatModifierHandle` {#type-gframework-gameplay-stats-statmodifierhandle}

`public readonly struct StatModifierHandle`

Opaque value-type handle uniquely identifying a modifier registered in a `StatContainer`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatModifierHandle(long Id)` | Opaque value-type handle uniquely identifying a modifier registered in a `StatContainer`. |
| Property | `bool IsValid { get; }` | Gets a value indicating whether this handle represents a valid positive identifier. |
| Property | `long Id { get; init; }` | Monotonically assigned positive modifier identifier; `0` denotes `StatModifierHandle.Empty`. |
| Property | `StatModifierHandle Empty { get; }` | Gets an empty (unassigned) modifier handle. |

### `StatOperation` {#type-gframework-gameplay-stats-statoperation}

`public readonly struct StatOperation`

A single step in an ordered stat calculation.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatOperation(StatOperationKind Kind, float Operand)` | A single step in an ordered stat calculation. |
| Property | `float Operand { get; init; }` | The operand combined with the current value. |
| Property | `StatOperationKind Kind { get; init; }` | The operation applied to the current value. |
| Method | `StatOperation Add(float operand)` | Creates an additive operation that adds `operand` to the running value. Returns: An additive `StatOperation`. |
| Method | `StatOperation Ceiling(float value)` | Creates an upper-bound (ceiling) clamping operation that guarantees the running value is at most `value` (equivalent to `MathF.Min(current, value)`, i.e. `StatOperationKind.Minimum`). Returns: An upper-bound clamping `StatOperation`. |
| Method | `StatOperation Floor(float value)` | Creates a lower-bound (floor) clamping operation that guarantees the running value is at least `value` (equivalent to `MathF.Max(current, value)`, i.e. `StatOperationKind.Maximum`). Returns: A lower-bound clamping `StatOperation`. |
| Method | `StatOperation Max(float operand)` | Creates a lower-bound operation that keeps the larger of the running value and `operand`. Returns: A maximum-clamping `StatOperation`. |
| Method | `StatOperation Min(float operand)` | Creates an upper-bound operation that keeps the smaller of the running value and `operand`. Returns: A minimum-clamping `StatOperation`. |
| Method | `StatOperation Multiply(float operand)` | Creates a multiplicative operation that scales the running value by `operand`. Returns: A multiplicative `StatOperation`. |
| Method | `StatOperation Override(float operand)` | Creates an override operation that replaces the running value with `operand`. Returns: An override `StatOperation`. |
| Method | `StatOperation PercentAdd(float operand)` | Creates an additive percentage operation (e.g. `0.25f` for `+25%`) that stacks additively across consecutive `StatOperationKind.PercentAdd` entries. Returns: An additive-percentage `StatOperation`. |

### `StatOperationKind` {#type-gframework-gameplay-stats-statoperationkind}

`public enum StatOperationKind`

Selects how a single operand combines with the current value.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Add` | Adds the operand to the current value. |
| Field | `Maximum` | Keeps the larger of the current value and the operand. |
| Field | `Minimum` | Keeps the smaller of the current value and the operand. |
| Field | `Multiply` | Multiplies the current value by the operand. |
| Field | `Override` | Replaces the current value directly with the operand. |
| Field | `PercentAdd` | Applies an additive percentage modifier relative to the value at the start of a consecutive `StatOperationKind.PercentAdd` run (e.g., consecutive `+0.2` and `+0.3` yield `+50%` total). |

### `StatOperationSource` {#type-gframework-gameplay-stats-statoperationsource}

`public readonly struct StatOperationSource`

Describes structured provenance metadata for a single `StatOperation` in a traced evaluation.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatOperationSource(string? Label, string? SourceId, string? Category)` | Describes structured provenance metadata for a single `StatOperation` in a traced evaluation. |
| Property | `string? Category { get; init; }` | Optional grouping category (e.g., `"Equipment"`, `"Buff"`, `"Aura"`). |
| Property | `string? Label { get; init; }` | Human-readable display label (e.g., buff or equipment name). |
| Property | `string? SourceId { get; init; }` | Optional stable identifier of the rule, item, or effect source. |

### `StatTraceBuffer16` {#type-gframework-gameplay-stats-stattracebuffer16}

`public struct StatTraceBuffer16`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `const int Capacity` | — |

### `StatTraceBuffer32` {#type-gframework-gameplay-stats-stattracebuffer32}

`public struct StatTraceBuffer32`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `const int Capacity` | — |

### `StatTraceBuilder` {#type-gframework-gameplay-stats-stattracebuilder}

`public ref struct StatTraceBuilder`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatTraceBuilder(float baseValue, Span<StatTraceEntry> buffer)` | — |
| Property | `bool IsTruncated { get; }` | — |
| Property | `float BaseValue { get; }` | — |
| Property | `float CurrentValue { get; }` | — |
| Property | `int OperationCount { get; }` | — |
| Property | `int RecordedCount { get; }` | — |
| Property | `ReadOnlySpan<StatTraceEntry> RecordedSteps { get; }` | — |
| Method | `StatEvaluationTrace ToTrace()` | — |
| Method | `void Add(float operand, in StatOperationSource source)` | — |
| Method | `void Add(float operand, string? label)` | — |
| Method | `void Apply(StatOperation operation, in StatOperationSource source)` | — |
| Method | `void Apply(StatOperation operation, string? label)` | — |
| Method | `void Maximum(float operand, in StatOperationSource source)` | — |
| Method | `void Maximum(float operand, string? label)` | — |
| Method | `void Minimum(float operand, in StatOperationSource source)` | — |
| Method | `void Minimum(float operand, string? label)` | — |
| Method | `void Multiply(float operand, in StatOperationSource source)` | — |
| Method | `void Multiply(float operand, string? label)` | — |
| Method | `void Override(float operand, in StatOperationSource source)` | — |
| Method | `void Override(float operand, string? label)` | — |
| Method | `void PercentAdd(float operand, in StatOperationSource source)` | — |
| Method | `void PercentAdd(float operand, string? label)` | — |

### `StatTraceEntry` {#type-gframework-gameplay-stats-stattraceentry}

`public readonly struct StatTraceEntry`

Records one evaluated step in a traced stat calculation.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatTraceEntry(int Index, StatOperation Operation, float InputValue, float OutputValue, string? Label)` | Records one evaluated step in a traced stat calculation. |
| Property | `float Delta { get; }` | Gets the net change introduced by this step (`OutputValue - InputValue`). |
| Property | `float InputValue { get; init; }` | The running stat value immediately before this step. |
| Property | `float OutputValue { get; init; }` | The running stat value immediately after this step. |
| Property | `int Index { get; init; }` | Zero-based index of the operation in the evaluated sequence. |
| Property | `StatOperation Operation { get; init; }` | The operation that was applied. |
| Property | `string? Category { get; init; }` | Gets the optional grouping category of the modifier source. |
| Property | `string? Label { get; init; }` | Optional caller-supplied source label for inspector or tooltip display. |
| Property | `string? SourceId { get; init; }` | Gets the optional stable identifier of the modifier source. |
