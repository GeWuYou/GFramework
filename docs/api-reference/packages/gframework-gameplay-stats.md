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
| Target Frameworks | `net8.0;net9.0;net10.0` |
| Namespaces | 1 |
| Documented Types | 11 |

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Gameplay.Stats`](#ns-gframework-gameplay-stats) | 11 |

## `GFramework.Gameplay.Stats` {#ns-gframework-gameplay-stats}

### `StatContainer` {#type-gframework-gameplay-stats-statcontainer}

Stateful, bucketed stat container managing base values, handle-tracked modifiers, per-stat dirty-flag caching, source-based bulk removal, traced evaluation, and immutable snapshots backed by `StatEvaluator`.

> Modifiers on each stat are deterministically ordered by bucket `Order` ascending and then by insertion sequence (`StatModifierHandle.Id`) ascending. When no explicit order is supplied, `StatContainer.GetDefaultOrder(StatOperationKind)` groups operations in standard gameplay phases (`Add` -&gt; `PercentAdd` -&gt; `Multiply` -&gt; `Maximum` -&gt; `Minimum` -&gt; `Override`) so consecutive `PercentAdd` modifiers stack additively. This container has no internal locks; drive it from the owning simulation thread.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatContainer(IEqualityComparer<string> comparer)` | Initializes an empty `StatContainer`. |
| Property | `ModifierCount` | Gets the total number of active modifiers across all stats. |
| Property | `StatBucket.Modifiers` | Gets the active modifiers attached to this stat. |
| Property | `StatCount` | Gets the number of stats currently registered in this container. |
| Property | `StatKeys` | Gets a live read-only view of all registered stat keys. |
| Method | `AddModifier(string statKey, StatOperation operation, StatOperationSource source, int? order)` | Registers a modifier on `statKey` (creating the stat with a base value of `0` if needed) and returns a unique `StatModifierHandle`. Returns: The unique handle assigned to this modifier. |
| Method | `CaptureSnapshot()` | Evaluates all dirty stats and captures an immutable `StatContainerSnapshot` of all current evaluated and base values. Returns: An immutable snapshot independent of subsequent mutations to this container. |
| Method | `Clear()` | Removes all stats, base values, and modifiers from the container. |
| Method | `ClearModifiers()` | Removes all modifiers across every stat while preserving all registered base values. Returns: The total number of modifiers removed. |
| Method | `ClearModifiers(string statKey)` | Removes all modifiers attached to `statKey` while preserving its base value. Returns: The number of modifiers removed. |
| Method | `ClearSource(string sourceId)` | Removes all modifiers across all stats whose `StatOperationSource.SourceId` matches `sourceId`. Returns: The number of modifiers removed. |
| Method | `ContainsStat(string statKey)` | Determines whether `statKey` exists in this container. Returns: `true` if registered; otherwise `false`. |
| Method | `EvaluateWithTrace(string statKey)` | Evaluates `statKey` via `StatEvaluator.EvaluateWithSourceTrace(float, ReadOnlySpan<StatOperation>, ReadOnlySpan<StatOperationSource>)`, refreshes the per-stat cache, and returns the detailed provenance trace. Returns: An immutable `StatEvaluationTrace` detailing every applied modifier step. |
| Method | `GetBaseValue(string statKey)` | Gets the base value of `statKey`. Returns: The base value before modifiers. |
| Method | `GetDefaultOrder(StatOperationKind kind)` | Returns the default bucket evaluation order for `kind`. Returns: The default bucket order value (lower values evaluate earlier). |
| Method | `GetModifiers(string statKey)` | Returns a read-only snapshot of active modifiers on `statKey` in evaluation order. Returns: An immutable ordered list of active modifiers (empty if the stat has none). |
| Method | `GetValue(string statKey)` | Gets the evaluated value of `statKey`, returning the cached value when the stat is not dirty. Returns: The evaluated stat value. |
| Method | `GetValue(string statKey, ref StatEvaluationTrace trace)` | Evaluates `statKey` and captures its full step-by-step `StatEvaluationTrace`. Returns: The evaluated final stat value. |
| Method | `IsDirty(string statKey)` | Determines whether `statKey` currently requires re-evaluation. Returns: `true` if the stat is dirty; otherwise `false`. |
| Method | `RemoveModifier(StatModifierHandle handle)` | Removes a previously registered modifier by its handle. Returns: `true` if the modifier was found and removed; otherwise `false`. |
| Method | `RemoveStat(string statKey)` | Removes `statKey` and all modifiers currently attached to it. Returns: `true` if the stat existed and was removed; otherwise `false`. |
| Method | `SetBaseValue(string statKey, float baseValue)` | Sets or updates the base value for `statKey` and marks the stat dirty if the value changed. |
| Method | `TryGetBaseValue(string statKey, ref float baseValue)` | Attempts to retrieve the base value of `statKey`. Returns: `true` if `statKey` is registered; otherwise `false`. |
| Method | `TryGetValue(string statKey, ref float value)` | Attempts to get the evaluated value of `statKey`, returning the cached value when not dirty. Returns: `true` if `statKey` is registered; otherwise `false`. |
| Field | `StatBucket.BaseValue` | Gets or sets the base value for this stat. |
| Field | `StatBucket.CachedValue` | Gets or sets the last evaluated value for this stat. |
| Field | `StatBucket.IsDirty` | Gets or sets a value indicating whether the cached value needs re-evaluation. |
| Field | `StatBucket.IsOrderDirty` | Gets or sets a value indicating whether modifiers need re-sorting before evaluation. |
| Field | `StatBucket.OperationBuffer` | Gets or sets the reusable operation buffer passed to `StatEvaluator`. |

### `StatContainer.InternalModifier` {#type-gframework-gameplay-stats-statcontainer-internalmodifier}

Initializes an internal modifier record.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InternalModifier(StatModifierHandle handle, StatOperation operation, int order, StatOperationSource source)` | Initializes an internal modifier record. |
| Property | `Handle` | Gets the unique modifier handle. |
| Property | `Operation` | Gets the stat operation. |
| Property | `Order` | Gets the bucket evaluation order. |
| Property | `Source` | Gets the provenance metadata. |

### `StatContainerSnapshot` {#type-gframework-gameplay-stats-statcontainersnapshot}

Immutable snapshot of evaluated stat values and base values captured from a `StatContainer`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatContainerSnapshot(Dictionary<string, float> ownedValues, Dictionary<string, float> ownedBaseValues)` | Initializes a snapshot directly over freshly allocated dictionaries owned exclusively by this instance. |
| Constructor | `StatContainerSnapshot(IReadOnlyDictionary<string, float> values, IReadOnlyDictionary<string, float> baseValues, IEqualityComparer<string> comparer)` | Initializes a `StatContainerSnapshot` by defensively copying the supplied evaluated and base value maps. |
| Property | `BaseValues` | Gets an immutable map of stat keys to their base values. |
| Property | `Count` | Gets the number of stats captured in this snapshot. |
| Property | `Values` | Gets an immutable map of stat keys to their evaluated values. |
| Method | `ContainsStat(string statKey)` | Determines whether this snapshot contains `statKey`. Returns: `true` if `statKey` is present; otherwise `false`. |
| Method | `GetBaseValue(string statKey)` | Gets the base value of `statKey`. Returns: The base stat value. |
| Method | `GetValue(string statKey)` | Gets the evaluated value of `statKey`. Returns: The evaluated stat value. |
| Method | `TryGetBaseValue(string statKey, ref float baseValue)` | Attempts to retrieve the base value of `statKey`. Returns: `true` if `statKey` is present; otherwise `false`. |
| Method | `TryGetValue(string statKey, ref float value)` | Attempts to retrieve the evaluated value of `statKey`. Returns: `true` if `statKey` is present; otherwise `false`. |

### `StatEvaluationTrace` {#type-gframework-gameplay-stats-statevaluationtrace}

Captures the base value, per-step intermediate results, and final value of a stat evaluation.

> Use this diagnostic result for inspector panels and tooltips; hot simulation paths should continue calling `StatEvaluator.Evaluate(float, ReadOnlySpan<StatOperation>)` to stay allocation-free.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatEvaluationTrace(float baseValue, float finalValue, IReadOnlyList<StatTraceEntry> steps)` | Initializes an immutable stat evaluation trace by defensively copying `steps`. |
| Constructor | `StatEvaluationTrace(float baseValue, float finalValue, StatTraceEntry[] ownedSteps)` | Initializes a trace directly over a freshly allocated array owned exclusively by this instance. |
| Property | `BaseValue` | Gets the initial value before any operations. |
| Property | `FinalValue` | Gets the final value after all operations have been applied. |
| Property | `Steps` | Gets the ordered per-step evaluation entries. |

### `StatEvaluator` {#type-gframework-gameplay-stats-statevaluator}

Evaluates numeric gameplay modifiers in the order chosen by the caller.

> The caller owns rule order, effect eligibility, timing and state. This stateless evaluator has no engine or service requirements and makes no allocations on its successful path.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Evaluate(float baseValue, ReadOnlySpan<StatOperation> operations)` | Applies each operation to the running value and returns the final value. Returns: The evaluated value using standard single-precision floating-point arithmetic. |
| Method | `EvaluateWithSourceTrace(float baseValue, ReadOnlySpan<StatOperation> operations, ReadOnlySpan<StatOperationSource> sources)` | Applies each operation to the running value and records every intermediate step together with structured `StatOperationSource` provenance metadata (label, source ID, and category). Returns: An immutable trace containing the base value, final value, and ordered step details. |
| Method | `EvaluateWithTrace(float baseValue, ReadOnlySpan<StatOperation> operations, ReadOnlySpan<string> labels)` | Applies each operation to the running value and records every intermediate step for breakdown or inspector UI. Returns: An immutable trace containing the base value, final value, and ordered step details. |

### `StatModifierEntry` {#type-gframework-gameplay-stats-statmodifierentry}

Immutable view of an active modifier registered in a `StatContainer`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatModifierEntry(StatModifierHandle Handle, string StatKey, StatOperation Operation, int Order, StatOperationSource Source)` | Immutable view of an active modifier registered in a `StatContainer`. |
| Property | `Handle` | Unique handle identifying the modifier registration. |
| Property | `Operation` | The numeric stat operation performed by this modifier. |
| Property | `Order` | Bucket evaluation order (lower values evaluate first). |
| Property | `Source` | Structured provenance metadata associated with the modifier. |
| Property | `StatKey` | The stat key to which this modifier applies. |

### `StatModifierHandle` {#type-gframework-gameplay-stats-statmodifierhandle}

Opaque value-type handle uniquely identifying a modifier registered in a `StatContainer`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatModifierHandle(long Id)` | Opaque value-type handle uniquely identifying a modifier registered in a `StatContainer`. |
| Property | `Empty` | Gets an empty (unassigned) modifier handle. |
| Property | `Id` | Monotonically assigned positive modifier identifier; `0` denotes `StatModifierHandle.Empty`. |
| Property | `IsValid` | Gets a value indicating whether this handle represents a valid positive identifier. |

### `StatOperation` {#type-gframework-gameplay-stats-statoperation}

A single step in an ordered stat calculation.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatOperation(StatOperationKind Kind, float Operand)` | A single step in an ordered stat calculation. |
| Property | `Kind` | The operation applied to the current value. |
| Property | `Operand` | The operand combined with the current value. |
| Method | `Add(float operand)` | Creates an additive operation that adds `operand` to the running value. Returns: An additive `StatOperation`. |
| Method | `Max(float operand)` | Creates a lower-bound operation that keeps the larger of the running value and `operand`. Returns: A maximum-clamping `StatOperation`. |
| Method | `Min(float operand)` | Creates an upper-bound operation that keeps the smaller of the running value and `operand`. Returns: A minimum-clamping `StatOperation`. |
| Method | `Multiply(float operand)` | Creates a multiplicative operation that scales the running value by `operand`. Returns: A multiplicative `StatOperation`. |
| Method | `Override(float operand)` | Creates an override operation that replaces the running value with `operand`. Returns: An override `StatOperation`. |
| Method | `PercentAdd(float operand)` | Creates an additive percentage operation (e.g. `0.25f` for `+25%`) that stacks additively across consecutive `StatOperationKind.PercentAdd` entries. Returns: An additive-percentage `StatOperation`. |

### `StatOperationKind` {#type-gframework-gameplay-stats-statoperationkind}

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

Describes structured provenance metadata for a single `StatOperation` in a traced evaluation.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatOperationSource(string Label, string SourceId, string Category)` | Describes structured provenance metadata for a single `StatOperation` in a traced evaluation. |
| Property | `Category` | Optional grouping category (e.g., `"Equipment"`, `"Buff"`, `"Aura"`). |
| Property | `Label` | Human-readable display label (e.g., buff or equipment name). |
| Property | `SourceId` | Optional stable identifier of the rule, item, or effect source. |

### `StatTraceEntry` {#type-gframework-gameplay-stats-stattraceentry}

Records one evaluated step in a traced stat calculation.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `StatTraceEntry(int Index, StatOperation Operation, float InputValue, float OutputValue, string Label)` | Records one evaluated step in a traced stat calculation. |
| Property | `Category` | Gets the optional grouping category of the modifier source. |
| Property | `Delta` | Gets the net change introduced by this step (`OutputValue - InputValue`). |
| Property | `Index` | Zero-based index of the operation in the evaluated sequence. |
| Property | `InputValue` | The running stat value immediately before this step. |
| Property | `Label` | Optional caller-supplied source label for inspector or tooltip display. |
| Property | `Operation` | The operation that was applied. |
| Property | `OutputValue` | The running stat value immediately after this step. |
| Property | `SourceId` | Gets the optional stable identifier of the modifier source. |
