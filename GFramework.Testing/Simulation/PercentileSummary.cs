// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;

namespace GFramework.Testing.Simulation;

/// <summary>
///     一组连续指标样本的百分位与分布统计摘要（线性插值分位数），
///     用于蒙特卡洛仿真队列中对得分、回合数、存活时长等核心指标进行定量回归评估。
/// </summary>
/// <param name="Count">参与统计的有限样本数。</param>
/// <param name="Min">最小值。</param>
/// <param name="P10">第 10 百分位数。</param>
/// <param name="P25">第 25 百分位数。</param>
/// <param name="P50">中位数（第 50 百分位数）。</param>
/// <param name="P75">第 75 百分位数。</param>
/// <param name="P90">第 90 百分位数。</param>
/// <param name="P95">第 95 百分位数。</param>
/// <param name="P99">第 99 百分位数。</param>
/// <param name="Max">最大值。</param>
/// <param name="Mean">算术平均值。</param>
/// <param name="StandardDeviation">总体标准差。</param>
public sealed record PercentileSummary(
    int Count,
    double Min,
    double P10,
    double P25,
    double P50,
    double P75,
    double P90,
    double P95,
    double P99,
    double Max,
    double Mean,
    double StandardDeviation)
{
    /// <summary>表示空样本集的零值统计摘要。</summary>
    public static PercentileSummary Empty { get; } = new(0, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d, 0d);

    /// <summary>从样本集合计算确定性百分位与均值/标准差摘要（自动忽略非有限值）。</summary>
    /// <param name="samples">原始指标样本序列。</param>
    /// <returns>计算完成的 <see cref="PercentileSummary" />；无有效样本时返回 <see cref="Empty" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="samples" /> 为空引用时抛出。</exception>
    public static PercentileSummary Compute(IEnumerable<double> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        var sorted = samples.Where(static value => double.IsFinite(value)).ToArray();
        if (sorted.Length == 0)
        {
            return Empty;
        }

        Array.Sort(sorted);
        var sum = 0d;
        foreach (var value in sorted)
        {
            sum += value;
        }

        var mean = sum / sorted.Length;
        var varianceSum = 0d;
        foreach (var value in sorted)
        {
            var delta = value - mean;
            varianceSum += delta * delta;
        }

        var stdDev = Math.Sqrt(varianceSum / sorted.Length);
        return new PercentileSummary(
            Count: sorted.Length,
            Min: sorted[0],
            P10: InterpolatePercentile(sorted, 0.10d),
            P25: InterpolatePercentile(sorted, 0.25d),
            P50: InterpolatePercentile(sorted, 0.50d),
            P75: InterpolatePercentile(sorted, 0.75d),
            P90: InterpolatePercentile(sorted, 0.90d),
            P95: InterpolatePercentile(sorted, 0.95d),
            P99: InterpolatePercentile(sorted, 0.99d),
            Max: sorted[^1],
            Mean: mean,
            StandardDeviation: stdDev);
    }

    /// <summary>在已升序排列的非空数组上按线性插值法计算指定分位点（<c>p ∈ [0, 1]</c>）。</summary>
    /// <param name="sortedValues">已排序数组。</param>
    /// <param name="percentile">目标分位比例。</param>
    /// <returns>插值后的分位数值。</returns>
    public static double InterpolatePercentile(double[] sortedValues, double percentile)
    {
        ArgumentNullException.ThrowIfNull(sortedValues);
        if (sortedValues.Length == 0)
        {
            return 0d;
        }

        var clamped = Math.Clamp(percentile, 0d, 1d);
        if (sortedValues.Length == 1)
        {
            return sortedValues[0];
        }

        var rank = clamped * (sortedValues.Length - 1);
        var lowerIndex = (int)Math.Floor(rank);
        var upperIndex = (int)Math.Ceiling(rank);
        if (lowerIndex == upperIndex)
        {
            return sortedValues[lowerIndex];
        }

        var fraction = rank - lowerIndex;
        return sortedValues[lowerIndex] + ((sortedValues[upperIndex] - sortedValues[lowerIndex]) * fraction);
    }
}
