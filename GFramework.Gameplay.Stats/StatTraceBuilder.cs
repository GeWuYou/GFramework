// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Stats;

/// <summary>
///     零托管堆分配的栈上流式数值求值与追踪构建器：
///     由调用方传入栈内联或复用的 <see cref="Span{T}" />（例如 <see cref="StatTraceBuffer16" />），
///     在高频战斗路径传入空跨度时仅计算最终数值，在检视器/提示框路径传入缓冲区时同步记录每步来源分解，
///     完全消除中间 <see cref="System.Collections.Generic.List{T}" /> 与 <c>ToArray()</c> 分配。
/// </summary>
public ref struct StatTraceBuilder
{
    private readonly Span<StatTraceEntry> _buffer;
    private readonly float _baseValue;
    private float _value;
    private float _percentBase;
    private bool _inPercentRun;
    private int _operationCount;
    private int _recordedCount;
    private bool _isTruncated;

    /// <summary>
    ///     使用初始基准值与可选目标追踪缓冲区初始化流式数值求值构建器。
    /// </summary>
    /// <param name="baseValue">应用任何修正项之前的基准值。</param>
    /// <param name="buffer">
    ///     可选的目标追踪缓冲区；为空时仅执行纯数值计算且不记录明细步骤，
    ///     非空时按顺序写入最多 <c>buffer.Length</c> 条 <see cref="StatTraceEntry" />。
    /// </param>
    public StatTraceBuilder(float baseValue, Span<StatTraceEntry> buffer = default)
    {
        _baseValue = baseValue;
        _value = baseValue;
        _buffer = buffer;
        _percentBase = 0f;
        _inPercentRun = false;
        _operationCount = 0;
        _recordedCount = 0;
        _isTruncated = false;
    }

    /// <summary>获取未应用任何运算前的初始基准值。</summary>
    public readonly float BaseValue => _baseValue;

    /// <summary>获取截至当前的累计求值结果。</summary>
    public readonly float CurrentValue => _value;

    /// <summary>获取累计已应用的运算步数（不受缓冲区容量截断影响）。</summary>
    public readonly int OperationCount => _operationCount;

    /// <summary>获取实际写入目标缓冲区的追踪步数。</summary>
    public readonly int RecordedCount => _recordedCount;

    /// <summary>获取当调用方提供了非空缓冲区时，是否因步骤数超过缓冲区容量而发生了截断。</summary>
    public readonly bool IsTruncated => _isTruncated;

    /// <summary>获取当前已写入目标缓冲区的只读追踪步骤视图。</summary>
    public readonly ReadOnlySpan<StatTraceEntry> RecordedSteps => _buffer[.._recordedCount];

    /// <summary>应用单个数值运算并可选记录标签说明。</summary>
    /// <param name="operation">要应用的数值运算。</param>
    /// <param name="label">可选来源展示标签。</param>
    public void Apply(StatOperation operation, string? label = null)
    {
        var previous = _value;
        var next = StatEvaluator.ApplyOperation(previous, operation, ref _percentBase, ref _inPercentRun, nameof(operation));
        var index = _operationCount++;
        _value = next;

        if (_buffer.IsEmpty)
        {
            return;
        }

        if (_recordedCount < _buffer.Length)
        {
            _buffer[_recordedCount++] = new StatTraceEntry(index, operation, previous, next, label);
        }
        else
        {
            _isTruncated = true;
        }
    }

    /// <summary>应用单个数值运算并记录结构化来源元数据（标签、来源 ID 与分类）。</summary>
    /// <param name="operation">要应用的数值运算。</param>
    /// <param name="source">结构化来源元数据。</param>
    public void Apply(StatOperation operation, in StatOperationSource source)
    {
        var previous = _value;
        var next = StatEvaluator.ApplyOperation(previous, operation, ref _percentBase, ref _inPercentRun, nameof(operation));
        var index = _operationCount++;
        _value = next;

        if (_buffer.IsEmpty)
        {
            return;
        }

        if (_recordedCount < _buffer.Length)
        {
            _buffer[_recordedCount++] = new StatTraceEntry(index, operation, previous, next, source.Label)
            {
                SourceId = source.SourceId,
                Category = source.Category,
            };
        }
        else
        {
            _isTruncated = true;
        }
    }

    /// <summary>累加固定数值修正。</summary>
    /// <param name="operand">加法操作数。</param>
    /// <param name="label">可选来源展示标签。</param>
    public void Add(float operand, string? label = null) => Apply(StatOperation.Add(operand), label);

    /// <summary>累加固定数值修正并记录结构化来源。</summary>
    /// <param name="operand">加法操作数。</param>
    /// <param name="source">结构化来源元数据。</param>
    public void Add(float operand, in StatOperationSource source) => Apply(StatOperation.Add(operand), in source);

    /// <summary>累加百分比修正（连续多项共享同一基准值叠加）。</summary>
    /// <param name="operand">百分比增量（例如 <c>0.25f</c> 表示 +25%）。</param>
    /// <param name="label">可选来源展示标签。</param>
    public void PercentAdd(float operand, string? label = null) => Apply(StatOperation.PercentAdd(operand), label);

    /// <summary>累加百分比修正并记录结构化来源。</summary>
    /// <param name="operand">百分比增量。</param>
    /// <param name="source">结构化来源元数据。</param>
    public void PercentAdd(float operand, in StatOperationSource source) => Apply(StatOperation.PercentAdd(operand), in source);

    /// <summary>应用乘算倍率修正。</summary>
    /// <param name="operand">乘法倍率。</param>
    /// <param name="label">可选来源展示标签。</param>
    public void Multiply(float operand, string? label = null) => Apply(StatOperation.Multiply(operand), label);

    /// <summary>应用乘算倍率修正并记录结构化来源。</summary>
    /// <param name="operand">乘法倍率。</param>
    /// <param name="source">结构化来源元数据。</param>
    public void Multiply(float operand, in StatOperationSource source) => Apply(StatOperation.Multiply(operand), in source);

    /// <summary>应用上限钳制（取当前值与操作数的较小值）。</summary>
    /// <param name="operand">上界值。</param>
    /// <param name="label">可选来源展示标签。</param>
    public void Minimum(float operand, string? label = null) => Apply(StatOperation.Min(operand), label);

    /// <summary>应用上限钳制并记录结构化来源。</summary>
    /// <param name="operand">上界值。</param>
    /// <param name="source">结构化来源元数据。</param>
    public void Minimum(float operand, in StatOperationSource source) => Apply(StatOperation.Min(operand), in source);

    /// <summary>应用下限钳制（取当前值与操作数的较大值）。</summary>
    /// <param name="operand">下界值。</param>
    /// <param name="label">可选来源展示标签。</param>
    public void Maximum(float operand, string? label = null) => Apply(StatOperation.Max(operand), label);

    /// <summary>应用下限钳制并记录结构化来源。</summary>
    /// <param name="operand">下界值。</param>
    /// <param name="source">结构化来源元数据。</param>
    public void Maximum(float operand, in StatOperationSource source) => Apply(StatOperation.Max(operand), in source);

    /// <summary>使用指定值直接覆写当前数值。</summary>
    /// <param name="operand">覆写目标值。</param>
    /// <param name="label">可选来源展示标签。</param>
    public void Override(float operand, string? label = null) => Apply(StatOperation.Override(operand), label);

    /// <summary>使用指定值直接覆写当前数值并记录结构化来源。</summary>
    /// <param name="operand">覆写目标值。</param>
    /// <param name="source">结构化来源元数据。</param>
    public void Override(float operand, in StatOperationSource source) => Apply(StatOperation.Override(operand), in source);

    /// <summary>
    ///     在需要长期保留或跨异步边界传递给 UI 检视器时，将已记录的栈上追踪步骤物化为不可变 <see cref="StatEvaluationTrace" />。
    /// </summary>
    /// <returns>包含基准值、当前最终值与已记录步骤副本的不可变追踪对象。</returns>
    public readonly StatEvaluationTrace ToTrace()
    {
        if (_recordedCount == 0)
        {
            return new StatEvaluationTrace(_baseValue, _value, []);
        }

        var copy = new StatTraceEntry[_recordedCount];
        _buffer[.._recordedCount].CopyTo(copy);
        return new StatEvaluationTrace(_baseValue, _value, copy);
    }
}
