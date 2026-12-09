// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using GFramework.Gameplay.Stats;

namespace GFramework.Benchmarks.Gameplay;

/// <summary>
///     测量 <see cref="StatEvaluator.Evaluate" /> 在不同修饰符序列长度下的栈上求值性能与零分配特性。
/// </summary>
[BenchmarkCategory("Micro", "Allocation")]
public class StatEvaluatorBenchmarks
{
    private StatOperation[] _operations = null!;

    /// <summary>
    ///     获取或设置待求值的属性运算条目数。
    /// </summary>
    [Params(4, 16, 64)]
    public int OperationCount
    {
        get; set;
    }

    /// <summary>
    ///     预分配混合加、乘、上限与下限运算的 <see cref="StatOperation" /> 数组。
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _operations = new StatOperation[OperationCount];
        for (var i = 0; i < OperationCount; i++)
        {
            _operations[i] = (i % 4) switch
            {
                0 => new StatOperation(StatOperationKind.Add, 2.5f),
                1 => new StatOperation(StatOperationKind.Multiply, 1.05f),
                2 => new StatOperation(StatOperationKind.Maximum, 10f),
                _ => new StatOperation(StatOperationKind.Minimum, 50_000f),
            };
        }
    }

    /// <summary>
    ///     测量 <see cref="StatEvaluator.Evaluate" /> 遍历只读跨度求值的吞吐与分配。
    /// </summary>
    /// <returns>最终属性计算结果。</returns>
    [Benchmark]
    public float Evaluate_ReadOnlySpan()
    {
        return StatEvaluator.Evaluate(100f, _operations);
    }
}
