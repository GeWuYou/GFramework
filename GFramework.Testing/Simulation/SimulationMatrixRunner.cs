// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Testing.Simulation;

/// <summary>
///     通用的并行蒙特卡洛仿真队列运行器：
///     对一组场景按确定性派生种子并发执行多轮模拟，并汇总胜率健康区间与百分位统计报告。
/// </summary>
/// <typeparam name="TScenario">仿真场景参数类型。</typeparam>
/// <typeparam name="TResult">单轮仿真输出类型。</typeparam>
/// <remarks>
///     使用单轮执行委托、指标提取器与可选场景命名/胜率区间选择器初始化仿真矩阵运行器。
/// </remarks>
/// <param name="executor">线程安全的单轮仿真执行委托（接收场景、确定性 64 位种子与取消令牌）。</param>
/// <param name="metricsExtractor">从单轮结果提取胜负、得分与时长指标的委托。</param>
/// <param name="scenarioNameSelector">可选的场景可读名称选择器。</param>
/// <param name="winBandSelector">可选的场景级胜率健康区间选择器（优先于全局默认区间）。</param>
public sealed class SimulationMatrixRunner<TScenario, TResult>(
    Func<TScenario, ulong, CancellationToken, TResult> executor,
    Func<TResult, SimulationRunMetrics> metricsExtractor,
    Func<TScenario, string>? scenarioNameSelector = null,
    Func<TScenario, SimulationWinBand?>? winBandSelector = null)
{
    private readonly Func<TScenario, ulong, CancellationToken, TResult> _executor = executor ?? throw new ArgumentNullException(nameof(executor));
    private readonly Func<TResult, SimulationRunMetrics> _metricsExtractor = metricsExtractor ?? throw new ArgumentNullException(nameof(metricsExtractor));
    private readonly Func<TScenario, string> _scenarioNameSelector = scenarioNameSelector ?? (static scenario => scenario?.ToString() ?? "UnnamedScenario");
    private readonly Func<TScenario, SimulationWinBand?>? _winBandSelector = winBandSelector;

    /// <summary>
    ///     对给定场景集合并行执行蒙特卡洛队列仿真并生成确定性顺序的矩阵报告。
    /// </summary>
    /// <param name="scenarios">要评估的场景集合。</param>
    /// <param name="options">可选的并发与队列配置；为空时使用默认值。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>包含全部场景队列统计与胜率区间判定的矩阵报告。</returns>
    public SimulationMatrixReport<TScenario, TResult> Run(
        IEnumerable<TScenario> scenarios,
        SimulationMatrixOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scenarios);
        var resolved = options ?? new SimulationMatrixOptions();
        resolved.DefaultWinBand?.Validate();

        var scenarioList = new List<TScenario>(scenarios);
        var stopwatch = Stopwatch.StartNew();
        var cohorts = new SimulationCohortReport<TScenario, TResult>[scenarioList.Count];

        for (var s = 0; s < scenarioList.Count; s++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            cohorts[s] = RunCohort(scenarioList[s], s, resolved, cancellationToken);
        }

        stopwatch.Stop();
        return new SimulationMatrixReport<TScenario, TResult>(cohorts, resolved.BaseSeed, stopwatch.Elapsed);
    }

    private SimulationCohortReport<TScenario, TResult> RunCohort(
        TScenario scenario,
        int scenarioIndex,
        SimulationMatrixOptions options,
        CancellationToken cancellationToken)
    {
        var runs = options.RunsPerScenario;
        var winBand = _winBandSelector?.Invoke(scenario) ?? options.DefaultWinBand;
        winBand?.Validate();

        var results = new TResult[runs];
        var metrics = new SimulationRunMetrics[runs];
        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = options.MaxDegreeOfParallelism,
            CancellationToken = cancellationToken,
        };

        Parallel.For(0, runs, parallelOptions, runIndex =>
        {
            var seed = SimulationMatrixOptions.DeriveSeed(options.BaseSeed, scenarioIndex, runIndex);
            var result = _executor(scenario, seed, parallelOptions.CancellationToken);
            results[runIndex] = result;
            metrics[runIndex] = _metricsExtractor(result);
        });

        var winCount = 0;
        var scores = new double[runs];
        var durations = new double[runs];
        for (var i = 0; i < runs; i++)
        {
            if (metrics[i].IsWin)
            {
                winCount++;
            }

            scores[i] = metrics[i].Score;
            durations[i] = metrics[i].Duration;
        }

        var winRate = (double)winCount / runs;
        var withinBand = winBand is null || winBand.Contains(winRate);

        return new SimulationCohortReport<TScenario, TResult>(
            Scenario: scenario,
            ScenarioName: _scenarioNameSelector(scenario),
            TotalRuns: runs,
            WinCount: winCount,
            WinRate: winRate,
            WinBand: winBand,
            IsWithinWinBand: withinBand,
            ScorePercentiles: PercentileSummary.Compute(scores),
            DurationPercentiles: PercentileSummary.Compute(durations),
            Results: results);
    }
}
