// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Testing.Simulation;

/// <summary>
///     按指定业务维度（例如阵营、难度、地图或构筑流派）聚合后的蒙特卡洛仿真统计摘要，
///     包含总对局数、胜率、得分与耗时分位数（P10/P50/P90）、异常局计数及自定义数值指标均值。
/// </summary>
/// <param name="DimensionKey">维度分组键值。</param>
/// <param name="TotalRuns">落入本维度的总仿真局数。</param>
/// <param name="WinCount">本维度内的胜利/达标局数。</param>
/// <param name="WinRate">本维度胜率（<c>[0, 1]</c>；总对局数为 <c>0</c> 时为 <c>0</c>）。</param>
/// <param name="ScorePercentiles">本维度全部样本聚合后的主评分百分位统计摘要。</param>
/// <param name="DurationPercentiles">本维度全部样本聚合后的时长/回合数百分位统计摘要。</param>
/// <param name="AnomalyCount">命中异常判定谓词的仿真局数。</param>
/// <param name="CustomMetricMeans">按指标名映射的有限值算术平均结果。</param>
public sealed record SimulationDimensionSummary(
    string DimensionKey,
    int TotalRuns,
    int WinCount,
    double WinRate,
    PercentileSummary ScorePercentiles,
    PercentileSummary DurationPercentiles,
    int AnomalyCount,
    IReadOnlyDictionary<string, double> CustomMetricMeans)
{
    /// <summary>获取本维度主评分的第 10 百分位数（P10）。</summary>
    public double P10 => ScorePercentiles.P10;

    /// <summary>获取本维度主评分的中位数（P50）。</summary>
    public double P50 => ScorePercentiles.P50;

    /// <summary>获取本维度主评分的第 90 百分位数（P90）。</summary>
    public double P90 => ScorePercentiles.P90;
}
