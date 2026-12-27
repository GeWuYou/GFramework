---
title: "GFramework.Gameplay.Stats API 参考"
description: "GeWuYou.GFramework.Gameplay.Stats 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Gameplay.Stats"
doc_type: "reference"
generated: true
---

# GFramework.Gameplay.Stats API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Gameplay.Stats` |
| 程序集 | `GFramework.Gameplay.Stats` |
| 目标框架 | `net8.0;net9.0;net10.0` |
| 命名空间数 | 1 |
| 已记录类型数 | 10 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-gameplay-stats)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Gameplay.Stats`](#ns-gframework-gameplay-stats) | 10 |

## `GFramework.Gameplay.Stats` {#ns-gframework-gameplay-stats}

### `StatContainer` {#type-gframework-gameplay-stats-statcontainer}

`public sealed class StatContainer`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatContainer(IEqualityComparer<string>? comparer)` | — |
| 属性 | `int ModifierCount { get; }` | — |
| 属性 | `int StatCount { get; }` | — |
| 属性 | `IReadOnlyCollection<string> StatKeys { get; }` | — |
| 方法 | `bool ContainsStat(string statKey)` | — |
| 方法 | `bool IsDirty(string statKey)` | — |
| 方法 | `bool RemoveModifier(StatModifierHandle handle)` | — |
| 方法 | `bool RemoveStat(string statKey)` | — |
| 方法 | `bool TryGetBaseValue(string statKey, out float baseValue)` | — |
| 方法 | `bool TryGetValue(string statKey, out float value)` | — |
| 方法 | `float GetBaseValue(string statKey)` | — |
| 方法 | `float GetValue(string statKey)` | — |
| 方法 | `float GetValue(string statKey, out StatEvaluationTrace trace)` | — |
| 方法 | `int ClearModifiers()` | — |
| 方法 | `int ClearModifiers(string statKey)` | — |
| 方法 | `int ClearSource(string sourceId)` | — |
| 方法 | `int GetDefaultOrder(StatOperationKind kind)` | — |
| 方法 | `IReadOnlyList<StatModifierEntry> GetModifiers(string statKey)` | — |
| 方法 | `StatContainerSnapshot CaptureSnapshot()` | — |
| 方法 | `StatEvaluationTrace EvaluateWithTrace(string statKey)` | — |
| 方法 | `StatModifierHandle AddModifier(string statKey, StatOperation operation, StatOperationSource source, int? order)` | — |
| 方法 | `void Clear()` | — |
| 方法 | `void SetBaseValue(string statKey, float baseValue)` | — |

### `StatContainerSnapshot` {#type-gframework-gameplay-stats-statcontainersnapshot}

`public sealed class StatContainerSnapshot`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatContainerSnapshot(IReadOnlyDictionary<string, float> values, IReadOnlyDictionary<string, float> baseValues, IEqualityComparer<string>? comparer)` | — |
| 属性 | `int Count { get; }` | — |
| 属性 | `IReadOnlyDictionary<string, float> BaseValues { get; }` | — |
| 属性 | `IReadOnlyDictionary<string, float> Values { get; }` | — |
| 方法 | `bool ContainsStat(string statKey)` | — |
| 方法 | `bool TryGetBaseValue(string statKey, out float baseValue)` | — |
| 方法 | `bool TryGetValue(string statKey, out float value)` | — |
| 方法 | `float GetBaseValue(string statKey)` | — |
| 方法 | `float GetValue(string statKey)` | — |

### `StatEvaluationTrace` {#type-gframework-gameplay-stats-statevaluationtrace}

`public sealed class StatEvaluationTrace`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatEvaluationTrace(float baseValue, float finalValue, IReadOnlyList<StatTraceEntry> steps)` | — |
| 属性 | `float BaseValue { get; }` | — |
| 属性 | `float FinalValue { get; }` | — |
| 属性 | `IReadOnlyList<StatTraceEntry> Steps { get; }` | — |

### `StatEvaluator` {#type-gframework-gameplay-stats-statevaluator}

`public static class StatEvaluator`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `float Evaluate(float baseValue, ReadOnlySpan<StatOperation> operations)` | — |
| 方法 | `StatEvaluationTrace EvaluateWithSourceTrace(float baseValue, ReadOnlySpan<StatOperation> operations, ReadOnlySpan<StatOperationSource> sources)` | — |
| 方法 | `StatEvaluationTrace EvaluateWithTrace(float baseValue, ReadOnlySpan<StatOperation> operations, ReadOnlySpan<string?> labels)` | — |

### `StatModifierEntry` {#type-gframework-gameplay-stats-statmodifierentry}

`public readonly struct StatModifierEntry`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatModifierEntry(StatModifierHandle Handle, string StatKey, StatOperation Operation, int Order, StatOperationSource Source)` | — |
| 属性 | `int Order { get; init; }` | — |
| 属性 | `StatModifierHandle Handle { get; init; }` | — |
| 属性 | `StatOperation Operation { get; init; }` | — |
| 属性 | `StatOperationSource Source { get; init; }` | — |
| 属性 | `string StatKey { get; init; }` | — |

### `StatModifierHandle` {#type-gframework-gameplay-stats-statmodifierhandle}

`public readonly struct StatModifierHandle`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatModifierHandle(long Id)` | — |
| 属性 | `bool IsValid { get; }` | — |
| 属性 | `long Id { get; init; }` | — |
| 属性 | `StatModifierHandle Empty { get; }` | — |

### `StatOperation` {#type-gframework-gameplay-stats-statoperation}

`public readonly struct StatOperation`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatOperation(StatOperationKind Kind, float Operand)` | — |
| 属性 | `float Operand { get; init; }` | — |
| 属性 | `StatOperationKind Kind { get; init; }` | — |
| 方法 | `StatOperation Add(float operand)` | — |
| 方法 | `StatOperation Max(float operand)` | — |
| 方法 | `StatOperation Min(float operand)` | — |
| 方法 | `StatOperation Multiply(float operand)` | — |
| 方法 | `StatOperation Override(float operand)` | — |
| 方法 | `StatOperation PercentAdd(float operand)` | — |

### `StatOperationKind` {#type-gframework-gameplay-stats-statoperationkind}

`public enum StatOperationKind`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `Add` | — |
| 字段 | `Maximum` | — |
| 字段 | `Minimum` | — |
| 字段 | `Multiply` | — |
| 字段 | `Override` | — |
| 字段 | `PercentAdd` | — |

### `StatOperationSource` {#type-gframework-gameplay-stats-statoperationsource}

`public readonly struct StatOperationSource`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatOperationSource(string? Label, string? SourceId, string? Category)` | — |
| 属性 | `string? Category { get; init; }` | — |
| 属性 | `string? Label { get; init; }` | — |
| 属性 | `string? SourceId { get; init; }` | — |

### `StatTraceEntry` {#type-gframework-gameplay-stats-stattraceentry}

`public readonly struct StatTraceEntry`

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatTraceEntry(int Index, StatOperation Operation, float InputValue, float OutputValue, string? Label)` | — |
| 属性 | `float Delta { get; }` | — |
| 属性 | `float InputValue { get; init; }` | — |
| 属性 | `float OutputValue { get; init; }` | — |
| 属性 | `int Index { get; init; }` | — |
| 属性 | `StatOperation Operation { get; init; }` | — |
| 属性 | `string? Category { get; init; }` | — |
| 属性 | `string? Label { get; init; }` | — |
| 属性 | `string? SourceId { get; init; }` | — |
