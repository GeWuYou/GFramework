// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Testing.Simulation;

/// <summary>
///     单个仿真场景队列的汇总报告，包含胜率、健康区间达标判定、得分与耗时百分位及确定性顺序的结果列表。
/// </summary>
/// <typeparam name="TScenario">场景定义类型。</typeparam>
/// <typeparam name="TResult">单轮仿真输出类型。</typeparam>
/// <param name="Scenario">场景定义实例。</param>
/// <param name="ScenarioName">场景可读名称。</param>
/// <param name="TotalRuns">总运行次数。</param>
/// <param name="WinCount">胜利/达标次数。</param>
/// <param name="WinRate">胜率（<c>[0, 1]</c>）。</param>
/// <param name="WinBand">应用于本队列的胜率健康区间（如有）。</param>
/// <param name="IsWithinWinBand">胜率是否满足健康区间要求（无区间限制时始终为 <see langword="true" />）。</param>
/// <param name="ScorePercentiles">得分指标百分位摘要。</param>
/// <param name="DurationPercentiles">时长/回合指标百分位摘要。</param>
/// <param name="Results">按确定性轮次索引排列的全部原始结果。</param>
public sealed record SimulationCohortReport<TScenario, TResult>(
    TScenario Scenario,
    string ScenarioName,
    int TotalRuns,
    int WinCount,
    double WinRate,
    SimulationWinBand? WinBand,
    bool IsWithinWinBand,
    PercentileSummary ScorePercentiles,
    PercentileSummary DurationPercentiles,
    IReadOnlyList<TResult> Results);
