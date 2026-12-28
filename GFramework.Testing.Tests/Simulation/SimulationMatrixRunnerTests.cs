// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using System.Text.Json;
using GFramework.Testing.Fuzzing;
using GFramework.Testing.Simulation;
using NUnit.Framework;

namespace GFramework.Testing.Tests.Simulation;

/// <summary>
///     验证 <see cref="SimulationMatrixRunner{TScenario, TResult}" /> 并行蒙特卡洛队列的确定性、胜率区间与百分位统计。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SimulationMatrixRunnerTests
{
    /// <summary>验证并行与串行执行产出完全一致的结果序列、胜率与百分位报告。</summary>
    [Test]
    public void Run_ParallelAndSerial_Should_ProduceIdenticalDeterministicReports()
    {
        var runner = new SimulationMatrixRunner<BalanceScenario, BalanceRun>(
            executor: static (scenario, seed, _) =>
            {
                var rng = new FuzzRandom(seed);
                var win = rng.NextDouble() < scenario.WinProbability;
                var score = win ? 100.0 + rng.NextInt(0, 50) : rng.NextInt(10, 60);
                var turns = 5.0 + rng.NextInt(0, 15);
                return new BalanceRun(seed, win, score, turns);
            },
            metricsExtractor: static run => new SimulationRunMetrics(run.Win, run.Score, run.Turns),
            scenarioNameSelector: static s => s.Name,
            winBandSelector: static s => s.Band);

        var scenarios = new[]
        {
            new BalanceScenario("Balanced", 0.55, new SimulationWinBand(0.35, 0.75)),
            new BalanceScenario("TooHard", 0.05, new SimulationWinBand(0.40, 0.60)),
        };

        var serial = runner.Run(scenarios, new SimulationMatrixOptions
        {
            BaseSeed = 12345UL,
            RunsPerScenario = 80,
            MaxDegreeOfParallelism = 1,
        });
        var parallel = runner.Run(scenarios, new SimulationMatrixOptions
        {
            BaseSeed = 12345UL,
            RunsPerScenario = 80,
            MaxDegreeOfParallelism = 4,
        });

        Assert.Multiple(() =>
        {
            Assert.That(parallel.Cohorts, Has.Count.EqualTo(2));
            Assert.That(parallel.Cohorts[0].IsWithinWinBand, Is.True);
            Assert.That(parallel.Cohorts[1].IsWithinWinBand, Is.False);
            Assert.That(parallel.AllWithinWinBand, Is.False);
            Assert.That(parallel.Cohorts[0].WinRate, Is.EqualTo(serial.Cohorts[0].WinRate));
            Assert.That(parallel.Cohorts[0].ScorePercentiles, Is.EqualTo(serial.Cohorts[0].ScorePercentiles));
            Assert.That(
                parallel.Cohorts[0].Results.Select(static r => r.Seed),
                Is.EqualTo(serial.Cohorts[0].Results.Select(static r => r.Seed)));
            Assert.That(parallel.ToMarkdownSummary(), Does.Contain("Balanced"));
        });

        using var doc = JsonDocument.Parse(parallel.ToJson());
        Assert.That(doc.RootElement.GetProperty("allWithinWinBand").GetBoolean(), Is.False);
        Assert.That(doc.RootElement.GetProperty("cohorts").GetArrayLength(), Is.EqualTo(2));
    }

    /// <summary>验证百分位线性插值计算对已知有序样本产出精确分位值。</summary>
    [Test]
    public void PercentileSummary_Should_ComputeExactLinearInterpolation()
    {
        var summary = PercentileSummary.Compute([10d, 20d, 30d, 40d, 50d]);
        Assert.Multiple(() =>
        {
            Assert.That(summary.Count, Is.EqualTo(5));
            Assert.That(summary.Min, Is.EqualTo(10d));
            Assert.That(summary.P25, Is.EqualTo(20d));
            Assert.That(summary.P50, Is.EqualTo(30d));
            Assert.That(summary.P75, Is.EqualTo(40d));
            Assert.That(summary.Max, Is.EqualTo(50d));
            Assert.That(summary.Mean, Is.EqualTo(30d));
        });
    }

    private sealed record BalanceScenario(string Name, double WinProbability, SimulationWinBand Band);

    private sealed record BalanceRun(ulong Seed, bool Win, double Score, double Turns);
}
