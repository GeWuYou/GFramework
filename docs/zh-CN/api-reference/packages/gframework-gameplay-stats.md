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
| 目标框架 | `net10.0` |
| 命名空间数 | 1 |
| 已记录类型数 | 13 |

::: info 源码 XML 注释语言说明
该程序集的部分源码 XML 注释目前以英文撰写。下方已列出精确的公开 C# 签名；完整源码注释请查看[英文 API 参考](/api-reference/packages/gframework-gameplay-stats)或 IDE IntelliSense。
:::

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Gameplay.Stats`](#ns-gframework-gameplay-stats) | 13 |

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
| 方法 | `float EvaluateInto(float baseValue, ReadOnlySpan<StatOperation> operations, Span<StatTraceEntry> destination, out int writtenCount, ReadOnlySpan<StatOperationSource> sources)` | — |
| 方法 | `StatEvaluationTrace EvaluateWithSourceTrace(float baseValue, ReadOnlySpan<StatOperation> operations, ReadOnlySpan<StatOperationSource> sources)` | — |
| 方法 | `StatEvaluationTrace EvaluateWithTrace(float baseValue, ReadOnlySpan<StatOperation> operations, ReadOnlySpan<string?> labels)` | — |
| 方法 | `StatTraceBuilder CreateTraceBuilder(float baseValue, Span<StatTraceEntry> buffer)` | — |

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
| 方法 | `StatOperation Ceiling(float value)` | — |
| 方法 | `StatOperation Floor(float value)` | — |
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

### `StatTraceBuffer16` {#type-gframework-gameplay-stats-stattracebuffer16}

`public struct StatTraceBuffer16`

16 槽栈内联数值追踪缓冲区：允许在栈上承载含引用字段（`string`）的 `StatTraceEntry`， 配合 `StatTraceBuilder` 实现真正的 0 字节托管堆分配数值分解求值。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `const int Capacity` | 当前栈内联缓冲区可容纳的追踪步数上限。 |

### `StatTraceBuffer32` {#type-gframework-gameplay-stats-stattracebuffer32}

`public struct StatTraceBuffer32`

32 槽栈内联数值追踪缓冲区：适用于包含较多词条、增益或光环叠加的复杂数值面板分解。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `const int Capacity` | 当前栈内联缓冲区可容纳的追踪步数上限。 |

### `StatTraceBuilder` {#type-gframework-gameplay-stats-stattracebuilder}

`public ref struct StatTraceBuilder`

零托管堆分配的栈上流式数值求值与追踪构建器： 由调用方传入栈内联或复用的 `Span<T>`（例如 `StatTraceBuffer16`）， 在高频战斗路径传入空跨度时仅计算最终数值，在检视器/提示框路径传入缓冲区时同步记录每步来源分解， 完全消除中间 `List<T>` 与 `ToArray()` 分配。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `StatTraceBuilder(float baseValue, Span<StatTraceEntry> buffer)` | 使用初始基准值与可选目标追踪缓冲区初始化流式数值求值构建器。 |
| 属性 | `bool IsTruncated { get; }` | 获取当调用方提供了非空缓冲区时，是否因步骤数超过缓冲区容量而发生了截断。 |
| 属性 | `float BaseValue { get; }` | 获取未应用任何运算前的初始基准值。 |
| 属性 | `float CurrentValue { get; }` | 获取截至当前的累计求值结果。 |
| 属性 | `int OperationCount { get; }` | 获取累计已应用的运算步数（不受缓冲区容量截断影响）。 |
| 属性 | `int RecordedCount { get; }` | 获取实际写入目标缓冲区的追踪步数。 |
| 属性 | `ReadOnlySpan<StatTraceEntry> RecordedSteps { get; }` | 获取当前已写入目标缓冲区的只读追踪步骤视图。 |
| 方法 | `StatEvaluationTrace ToTrace()` | 在需要长期保留或跨异步边界传递给 UI 检视器时，将已记录的栈上追踪步骤物化为不可变 `StatEvaluationTrace`。 返回：包含基准值、当前最终值与已记录步骤副本的不可变追踪对象。 |
| 方法 | `void Add(float operand, in StatOperationSource source)` | 累加固定数值修正并记录结构化来源。 |
| 方法 | `void Add(float operand, string? label)` | 累加固定数值修正。 |
| 方法 | `void Apply(StatOperation operation, in StatOperationSource source)` | 应用单个数值运算并记录结构化来源元数据（标签、来源 ID 与分类）。 |
| 方法 | `void Apply(StatOperation operation, string? label)` | 应用单个数值运算并可选记录标签说明。 |
| 方法 | `void Maximum(float operand, in StatOperationSource source)` | 应用下限钳制并记录结构化来源。 |
| 方法 | `void Maximum(float operand, string? label)` | 应用下限钳制（取当前值与操作数的较大值）。 |
| 方法 | `void Minimum(float operand, in StatOperationSource source)` | 应用上限钳制并记录结构化来源。 |
| 方法 | `void Minimum(float operand, string? label)` | 应用上限钳制（取当前值与操作数的较小值）。 |
| 方法 | `void Multiply(float operand, in StatOperationSource source)` | 应用乘算倍率修正并记录结构化来源。 |
| 方法 | `void Multiply(float operand, string? label)` | 应用乘算倍率修正。 |
| 方法 | `void Override(float operand, in StatOperationSource source)` | 使用指定值直接覆写当前数值并记录结构化来源。 |
| 方法 | `void Override(float operand, string? label)` | 使用指定值直接覆写当前数值。 |
| 方法 | `void PercentAdd(float operand, in StatOperationSource source)` | 累加百分比修正并记录结构化来源。 |
| 方法 | `void PercentAdd(float operand, string? label)` | 累加百分比修正（连续多项共享同一基准值叠加）。 |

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
