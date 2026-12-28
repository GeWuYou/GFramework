// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Testing.Simulation;

/// <summary>
///     从单次仿真结果中提取的标准化核心指标，供队列汇总计算胜率与百分位统计。
/// </summary>
/// <param name="IsWin">本轮仿真是否判定胜利/达标。</param>
/// <param name="Score">主评分或资源结算指标。</param>
/// <param name="Duration">对局耗时、回合数或步数指标。</param>
public readonly record struct SimulationRunMetrics(
    bool IsWin,
    double Score = 0d,
    double Duration = 0d);
