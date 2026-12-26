// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     单个性能阶段的滚动耗时统计（包含含子作用域的包容耗时与扣除嵌套子作用域后的独占耗时）。
/// </summary>
/// <param name="Name">阶段标识名。</param>
/// <param name="LastMs">最近一次记录的包容耗时（毫秒）。</param>
/// <param name="AverageMs">累计平均包容耗时（毫秒）。</param>
/// <param name="MaxMs">观测到的峰值包容耗时（毫秒）。</param>
/// <param name="SampleCount">累计采样次数。</param>
public readonly record struct PerformanceScopeStats(
    string Name,
    double LastMs,
    double AverageMs,
    double MaxMs,
    long SampleCount)
{
    /// <summary>
    ///     获取最近一次记录扣除嵌套子作用域后的独占耗时（毫秒）。
    /// </summary>
    public double ExclusiveLastMs
    {
        get;
        init;
    }

    /// <summary>
    ///     获取累计平均扣除嵌套子作用域后的独占耗时（毫秒）。
    /// </summary>
    public double ExclusiveAverageMs
    {
        get;
        init;
    }

    /// <summary>
    ///     获取观测到的峰值独占耗时（毫秒）。
    /// </summary>
    public double ExclusiveMaxMs
    {
        get;
        init;
    }
}
