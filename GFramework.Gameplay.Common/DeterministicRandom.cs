// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Gameplay.Common;

/// <summary>
///     轻量、零分配且状态可无损导出与恢复的确定性伪随机数发生器（基于 SplitMix64）。
/// </summary>
/// <remarks>
///     适用于需要在纯 C# 规则模拟中进行局内存档恢复、确定性回放或跨平台一致随机序列的场景。
///     该实现非加密安全，请勿用于安全令牌或密钥生成。
/// </remarks>
public sealed class DeterministicRandom
{
    private const ulong Increment = 0x9E3779B97F4A7C15UL;
    private ulong _state;

    /// <summary>
    ///     使用 64 位种子初始化确定性伪随机数发生器。
    /// </summary>
    /// <param name="seed">64 位初始种子。</param>
    public DeterministicRandom(ulong seed)
    {
        _state = seed;
    }

    /// <summary>
    ///     使用 32 位有符号种子初始化确定性伪随机数发生器。
    /// </summary>
    /// <param name="seed">32 位初始种子。</param>
    public DeterministicRandom(int seed)
        : this(DeterministicSeed.Mix64(unchecked((uint)seed)))
    {
    }

    /// <summary>
    ///     从已保存的状态快照恢复确定性伪随机数发生器。
    /// </summary>
    /// <param name="state">之前由 <see cref="CaptureState" /> 导出的状态快照。</param>
    public DeterministicRandom(DeterministicRandomState state)
    {
        _state = state.State;
    }

    /// <summary>
    ///     导出当前内部状态快照以便序列化保存。
    /// </summary>
    /// <returns>当前状态快照。</returns>
    public DeterministicRandomState CaptureState() => new(_state);

    /// <summary>
    ///     将内部状态恢复到指定快照，后续随机序列将与保存时刻完全一致。
    /// </summary>
    /// <param name="state">目标状态快照。</param>
    public void RestoreState(DeterministicRandomState state)
    {
        _state = state.State;
    }

    /// <summary>
    ///     生成下一个均匀分布的 64 位无符号随机整数。
    /// </summary>
    /// <returns>64 位无符号随机值。</returns>
    public ulong NextUInt64()
    {
        _state = unchecked(_state + Increment);
        return DeterministicSeed.Mix64(_state);
    }

    /// <summary>
    ///     生成位于 <c>[0, maxExclusive)</c> 内的无偏随机整数。
    /// </summary>
    /// <param name="maxExclusive">严格大于 0 的排他上界。</param>
    /// <returns>位于 <c>[0, maxExclusive)</c> 内的随机整数。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxExclusive" /> 小于等于 0 时抛出。</exception>
    public int NextInt(int maxExclusive)
    {
        if (maxExclusive <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "Upper bound must be positive.");
        }

        var bound = (ulong)maxExclusive;
        var threshold = (0UL - bound) % bound;
        while (true)
        {
            var sample = NextUInt64();
            if (sample >= threshold)
            {
                return (int)(sample % bound);
            }
        }
    }

    /// <summary>
    ///     生成位于 <c>[minInclusive, maxExclusive)</c> 内的无偏随机整数。
    /// </summary>
    /// <param name="minInclusive">包含下界。</param>
    /// <param name="maxExclusive">排他上界（必须大于 <paramref name="minInclusive" />）。</param>
    /// <returns>位于区间内的随机整数。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxExclusive" /> 小于等于 <paramref name="minInclusive" /> 时抛出。</exception>
    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "Upper bound must exceed lower bound.");
        }

        var span = (ulong)((long)maxExclusive - minInclusive);
        var threshold = (0UL - span) % span;
        while (true)
        {
            var sample = NextUInt64();
            if (sample >= threshold)
            {
                return (int)(minInclusive + (long)(sample % span));
            }
        }
    }

    /// <summary>
    ///     生成位于 <c>[0.0, 1.0)</c> 内的单精度随机浮点数（24 位尾数精度）。
    /// </summary>
    /// <returns>单精度随机值。</returns>
    public float NextSingle()
    {
        return (NextUInt64() >> 40) * (1f / (1u << 24));
    }

    /// <summary>
    ///     生成位于 <c>[0.0, 1.0)</c> 内的双精度随机浮点数（53 位尾数精度）。
    /// </summary>
    /// <returns>双精度随机值。</returns>
    public double NextDouble()
    {
        return (NextUInt64() >> 11) * (1.0 / (1UL << 53));
    }
}
