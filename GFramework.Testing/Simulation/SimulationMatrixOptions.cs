// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Testing.Simulation;

/// <summary>
///     配置 <see cref="SimulationMatrixRunner{TScenario, TResult}" /> 的并发度、队列规模与默认胜率健康区间。
/// </summary>
public sealed record SimulationMatrixOptions
{
    private int _runsPerScenario = 100;
    private int _maxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount);

    /// <summary>获取或设置每个场景的蒙特卡洛仿真运行次数（默认 100，必须大于 0）。</summary>
    public int RunsPerScenario
    {
        get => _runsPerScenario;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _runsPerScenario = value;
        }
    }

    /// <summary>获取或设置并行执行上限（默认等于逻辑 CPU 核心数，至少为 1）。</summary>
    public int MaxDegreeOfParallelism
    {
        get => _maxDegreeOfParallelism;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _maxDegreeOfParallelism = value;
        }
    }

    /// <summary>获取或设置用于为各场景与轮次派生确定性种子的 64 位基种子（默认 1）。</summary>
    public ulong BaseSeed { get; init; } = 1UL;

    /// <summary>获取或设置默认胜率健康区间（可选；可在场景级别覆盖）。</summary>
    public SimulationWinBand? DefaultWinBand
    {
        get; init;
    }

    /// <summary>
    ///     根据基种子、场景索引与轮次索引派生无碰撞的确定性 64 位种子（SplitMix64 混合）。
    /// </summary>
    /// <param name="baseSeed">矩阵基种子。</param>
    /// <param name="scenarioIndex">场景序号。</param>
    /// <param name="runIndex">轮次序号。</param>
    /// <returns>派生后的 64 位种子。</returns>
    public static ulong DeriveSeed(ulong baseSeed, int scenarioIndex, int runIndex)
    {
        unchecked
        {
            var mixed = baseSeed
                        ^ ((ulong)(uint)scenarioIndex * 0x9E3779B97F4A7C15UL)
                        ^ (((ulong)(uint)runIndex + 1UL) * 0xBF58476D1CE4E5B9UL);
            mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
            mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
            return mixed ^ (mixed >> 31);
        }
    }
}
