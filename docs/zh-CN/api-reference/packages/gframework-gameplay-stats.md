---
title: "GFramework.Gameplay.Stats API 参考"
description: "GeWuYou.GFramework.Gameplay.Stats 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Gameplay.Stats"
doc_type: "reference"
generated: true
---

# GFramework.Gameplay.Stats API 参考 {#overview}

Engine-independent ordered evaluation of gameplay statistics.

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Gameplay.Stats` |
| 程序集 | `GFramework.Gameplay.Stats` |
| 目标框架 | `net8.0;net9.0;net10.0` |
| 命名空间数 | 1 |
| 已记录类型数 | 11 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Gameplay.Stats`](#ns-gframework-gameplay-stats) | 11 |

## `GFramework.Gameplay.Stats` {#ns-gframework-gameplay-stats}

### `StatContainer` {#type-gframework-gameplay-stats-statcontainer}

Stateful, bucketed stat container managing base values, handle-tracked modifiers, per-stat dirty-flag caching, source-based bulk removal, traced evaluation, and immutable snapshots backed by `StatEvaluator`.

> Modifiers on each stat are deterministically ordered by bucket `Order` ascending and then by insertion sequence (`StatModifierHandle.Id`) ascending. When no explicit order is supplied, `StatContainer.GetDefaultOrder(StatOperationKind)` groups operations in standard gameplay phases (`Add` -&gt; `PercentAdd` -&gt; `Multiply` -&gt; `Maximum` -&gt; `Minimum` -&gt; `Override`) so consecutive `PercentAdd` modifiers stack additively. This container has no internal locks; drive it from the owning simulation thread.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatContainer(IEqualityComparer<string> comparer)` | Initializes an empty `StatContainer`. |
| 属性 | `ModifierCount` | Gets the total number of active modifiers across all stats. |
| 属性 | `StatBucket.Modifiers` | Gets the active modifiers attached to this stat. |
| 属性 | `StatCount` | Gets the number of stats currently registered in this container. |
| 属性 | `StatKeys` | Gets a live read-only view of all registered stat keys. |
| 方法 | `AddModifier(string statKey, StatOperation operation, StatOperationSource source, int? order)` | Registers a modifier on `statKey` (creating the stat with a base value of `0` if needed) and returns a unique `StatModifierHandle`. 返回：The unique handle assigned to this modifier. |
| 方法 | `CaptureSnapshot()` | Evaluates all dirty stats and captures an immutable `StatContainerSnapshot` of all current evaluated and base values. 返回：An immutable snapshot independent of subsequent mutations to this container. |
| 方法 | `Clear()` | Removes all stats, base values, and modifiers from the container. |
| 方法 | `ClearModifiers()` | Removes all modifiers across every stat while preserving all registered base values. 返回：The total number of modifiers removed. |
| 方法 | `ClearModifiers(string statKey)` | Removes all modifiers attached to `statKey` while preserving its base value. 返回：The number of modifiers removed. |
| 方法 | `ClearSource(string sourceId)` | Removes all modifiers across all stats whose `StatOperationSource.SourceId` matches `sourceId`. 返回：The number of modifiers removed. |
| 方法 | `ContainsStat(string statKey)` | Determines whether `statKey` exists in this container. 返回：`true` if registered; otherwise `false`. |
| 方法 | `EvaluateWithTrace(string statKey)` | Evaluates `statKey` via `StatEvaluator.EvaluateWithSourceTrace(float, ReadOnlySpan<StatOperation>, ReadOnlySpan<StatOperationSource>)`, refreshes the per-stat cache, and returns the detailed provenance trace. 返回：An immutable `StatEvaluationTrace` detailing every applied modifier step. |
| 方法 | `GetBaseValue(string statKey)` | Gets the base value of `statKey`. 返回：The base value before modifiers. |
| 方法 | `GetDefaultOrder(StatOperationKind kind)` | Returns the default bucket evaluation order for `kind`. 返回：The default bucket order value (lower values evaluate earlier). |
| 方法 | `GetModifiers(string statKey)` | Returns a read-only snapshot of active modifiers on `statKey` in evaluation order. 返回：An immutable ordered list of active modifiers (empty if the stat has none). |
| 方法 | `GetValue(string statKey)` | Gets the evaluated value of `statKey`, returning the cached value when the stat is not dirty. 返回：The evaluated stat value. |
| 方法 | `GetValue(string statKey, ref StatEvaluationTrace trace)` | Evaluates `statKey` and captures its full step-by-step `StatEvaluationTrace`. 返回：The evaluated final stat value. |
| 方法 | `IsDirty(string statKey)` | Determines whether `statKey` currently requires re-evaluation. 返回：`true` if the stat is dirty; otherwise `false`. |
| 方法 | `RemoveModifier(StatModifierHandle handle)` | Removes a previously registered modifier by its handle. 返回：`true` if the modifier was found and removed; otherwise `false`. |
| 方法 | `RemoveStat(string statKey)` | Removes `statKey` and all modifiers currently attached to it. 返回：`true` if the stat existed and was removed; otherwise `false`. |
| 方法 | `SetBaseValue(string statKey, float baseValue)` | Sets or updates the base value for `statKey` and marks the stat dirty if the value changed. |
| 方法 | `TryGetBaseValue(string statKey, ref float baseValue)` | Attempts to retrieve the base value of `statKey`. 返回：`true` if `statKey` is registered; otherwise `false`. |
| 方法 | `TryGetValue(string statKey, ref float value)` | Attempts to get the evaluated value of `statKey`, returning the cached value when not dirty. 返回：`true` if `statKey` is registered; otherwise `false`. |
| 字段 | `StatBucket.BaseValue` | Gets or sets the base value for this stat. |
| 字段 | `StatBucket.CachedValue` | Gets or sets the last evaluated value for this stat. |
| 字段 | `StatBucket.IsDirty` | Gets or sets a value indicating whether the cached value needs re-evaluation. |
| 字段 | `StatBucket.IsOrderDirty` | Gets or sets a value indicating whether modifiers need re-sorting before evaluation. |
| 字段 | `StatBucket.OperationBuffer` | Gets or sets the reusable operation buffer passed to `StatEvaluator`. |

### `StatContainer.InternalModifier` {#type-gframework-gameplay-stats-statcontainer-internalmodifier}

Initializes an internal modifier record.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `InternalModifier(StatModifierHandle handle, StatOperation operation, int order, StatOperationSource source)` | Initializes an internal modifier record. |
| 属性 | `Handle` | Gets the unique modifier handle. |
| 属性 | `Operation` | Gets the stat operation. |
| 属性 | `Order` | Gets the bucket evaluation order. |
| 属性 | `Source` | Gets the provenance metadata. |

### `StatContainerSnapshot` {#type-gframework-gameplay-stats-statcontainersnapshot}

Immutable snapshot of evaluated stat values and base values captured from a `StatContainer`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatContainerSnapshot(Dictionary<string, float> ownedValues, Dictionary<string, float> ownedBaseValues)` | Initializes a snapshot directly over freshly allocated dictionaries owned exclusively by this instance. |
| 构造函数 | `StatContainerSnapshot(IReadOnlyDictionary<string, float> values, IReadOnlyDictionary<string, float> baseValues, IEqualityComparer<string> comparer)` | Initializes a `StatContainerSnapshot` by defensively copying the supplied evaluated and base value maps. |
| 属性 | `BaseValues` | Gets an immutable map of stat keys to their base values. |
| 属性 | `Count` | Gets the number of stats captured in this snapshot. |
| 属性 | `Values` | Gets an immutable map of stat keys to their evaluated values. |
| 方法 | `ContainsStat(string statKey)` | Determines whether this snapshot contains `statKey`. 返回：`true` if `statKey` is present; otherwise `false`. |
| 方法 | `GetBaseValue(string statKey)` | Gets the base value of `statKey`. 返回：The base stat value. |
| 方法 | `GetValue(string statKey)` | Gets the evaluated value of `statKey`. 返回：The evaluated stat value. |
| 方法 | `TryGetBaseValue(string statKey, ref float baseValue)` | Attempts to retrieve the base value of `statKey`. 返回：`true` if `statKey` is present; otherwise `false`. |
| 方法 | `TryGetValue(string statKey, ref float value)` | Attempts to retrieve the evaluated value of `statKey`. 返回：`true` if `statKey` is present; otherwise `false`. |

### `StatEvaluationTrace` {#type-gframework-gameplay-stats-statevaluationtrace}

Captures the base value, per-step intermediate results, and final value of a stat evaluation.

> Use this diagnostic result for inspector panels and tooltips; hot simulation paths should continue calling `StatEvaluator.Evaluate(float, ReadOnlySpan<StatOperation>)` to stay allocation-free.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatEvaluationTrace(float baseValue, float finalValue, IReadOnlyList<StatTraceEntry> steps)` | Initializes an immutable stat evaluation trace by defensively copying `steps`. |
| 构造函数 | `StatEvaluationTrace(float baseValue, float finalValue, StatTraceEntry[] ownedSteps)` | Initializes a trace directly over a freshly allocated array owned exclusively by this instance. |
| 属性 | `BaseValue` | Gets the initial value before any operations. |
| 属性 | `FinalValue` | Gets the final value after all operations have been applied. |
| 属性 | `Steps` | Gets the ordered per-step evaluation entries. |

### `StatEvaluator` {#type-gframework-gameplay-stats-statevaluator}

Evaluates numeric gameplay modifiers in the order chosen by the caller.

> The caller owns rule order, effect eligibility, timing and state. This stateless evaluator has no engine or service requirements and makes no allocations on its successful path.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `Evaluate(float baseValue, ReadOnlySpan<StatOperation> operations)` | Applies each operation to the running value and returns the final value. 返回：The evaluated value using standard single-precision floating-point arithmetic. |
| 方法 | `EvaluateWithSourceTrace(float baseValue, ReadOnlySpan<StatOperation> operations, ReadOnlySpan<StatOperationSource> sources)` | Applies each operation to the running value and records every intermediate step together with structured `StatOperationSource` provenance metadata (label, source ID, and category). 返回：An immutable trace containing the base value, final value, and ordered step details. |
| 方法 | `EvaluateWithTrace(float baseValue, ReadOnlySpan<StatOperation> operations, ReadOnlySpan<string> labels)` | Applies each operation to the running value and records every intermediate step for breakdown or inspector UI. 返回：An immutable trace containing the base value, final value, and ordered step details. |

### `StatModifierEntry` {#type-gframework-gameplay-stats-statmodifierentry}

Immutable view of an active modifier registered in a `StatContainer`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatModifierEntry(StatModifierHandle Handle, string StatKey, StatOperation Operation, int Order, StatOperationSource Source)` | Immutable view of an active modifier registered in a `StatContainer`. |
| 属性 | `Handle` | Unique handle identifying the modifier registration. |
| 属性 | `Operation` | The numeric stat operation performed by this modifier. |
| 属性 | `Order` | Bucket evaluation order (lower values evaluate first). |
| 属性 | `Source` | Structured provenance metadata associated with the modifier. |
| 属性 | `StatKey` | The stat key to which this modifier applies. |

### `StatModifierHandle` {#type-gframework-gameplay-stats-statmodifierhandle}

Opaque value-type handle uniquely identifying a modifier registered in a `StatContainer`.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatModifierHandle(long Id)` | Opaque value-type handle uniquely identifying a modifier registered in a `StatContainer`. |
| 属性 | `Empty` | Gets an empty (unassigned) modifier handle. |
| 属性 | `Id` | Monotonically assigned positive modifier identifier; `0` denotes `StatModifierHandle.Empty`. |
| 属性 | `IsValid` | Gets a value indicating whether this handle represents a valid positive identifier. |

### `StatOperation` {#type-gframework-gameplay-stats-statoperation}

A single step in an ordered stat calculation.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatOperation(StatOperationKind Kind, float Operand)` | A single step in an ordered stat calculation. |
| 属性 | `Kind` | The operation applied to the current value. |
| 属性 | `Operand` | The operand combined with the current value. |
| 方法 | `Add(float operand)` | Creates an additive operation that adds `operand` to the running value. 返回：An additive `StatOperation`. |
| 方法 | `Max(float operand)` | Creates a lower-bound operation that keeps the larger of the running value and `operand`. 返回：A maximum-clamping `StatOperation`. |
| 方法 | `Min(float operand)` | Creates an upper-bound operation that keeps the smaller of the running value and `operand`. 返回：A minimum-clamping `StatOperation`. |
| 方法 | `Multiply(float operand)` | Creates a multiplicative operation that scales the running value by `operand`. 返回：A multiplicative `StatOperation`. |
| 方法 | `Override(float operand)` | Creates an override operation that replaces the running value with `operand`. 返回：An override `StatOperation`. |
| 方法 | `PercentAdd(float operand)` | Creates an additive percentage operation (e.g. `0.25f` for `+25%`) that stacks additively across consecutive `StatOperationKind.PercentAdd` entries. 返回：An additive-percentage `StatOperation`. |

### `StatOperationKind` {#type-gframework-gameplay-stats-statoperationkind}

Selects how a single operand combines with the current value.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Add` | Adds the operand to the current value. |
| 字段 | `Maximum` | Keeps the larger of the current value and the operand. |
| 字段 | `Minimum` | Keeps the smaller of the current value and the operand. |
| 字段 | `Multiply` | Multiplies the current value by the operand. |
| 字段 | `Override` | Replaces the current value directly with the operand. |
| 字段 | `PercentAdd` | Applies an additive percentage modifier relative to the value at the start of a consecutive `StatOperationKind.PercentAdd` run (e.g., consecutive `+0.2` and `+0.3` yield `+50%` total). |

### `StatOperationSource` {#type-gframework-gameplay-stats-statoperationsource}

Describes structured provenance metadata for a single `StatOperation` in a traced evaluation.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatOperationSource(string Label, string SourceId, string Category)` | Describes structured provenance metadata for a single `StatOperation` in a traced evaluation. |
| 属性 | `Category` | Optional grouping category (e.g., `"Equipment"`, `"Buff"`, `"Aura"`). |
| 属性 | `Label` | Human-readable display label (e.g., buff or equipment name). |
| 属性 | `SourceId` | Optional stable identifier of the rule, item, or effect source. |

### `StatTraceEntry` {#type-gframework-gameplay-stats-stattraceentry}

Records one evaluated step in a traced stat calculation.

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatTraceEntry(int Index, StatOperation Operation, float InputValue, float OutputValue, string Label)` | Records one evaluated step in a traced stat calculation. |
| 属性 | `Category` | Gets the optional grouping category of the modifier source. |
| 属性 | `Delta` | Gets the net change introduced by this step (`OutputValue - InputValue`). |
| 属性 | `Index` | Zero-based index of the operation in the evaluated sequence. |
| 属性 | `InputValue` | The running stat value immediately before this step. |
| 属性 | `Label` | Optional caller-supplied source label for inspector or tooltip display. |
| 属性 | `Operation` | The operation that was applied. |
| 属性 | `OutputValue` | The running stat value immediately after this step. |
| 属性 | `SourceId` | Gets the optional stable identifier of the modifier source. |
