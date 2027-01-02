// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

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
    ///     基于当前状态与 64 位盐值派生一个统计独立的确定性子随机流（不修改当前发生器的内部状态，
    ///     因此以任意顺序派生多个子流均产生完全一致的结果）。
    /// </summary>
    /// <param name="salt">用于隔离不同子系统、区块或实体的 64 位盐值。</param>
    /// <returns>新的确定性子伪随机数发生器实例。</returns>
    public DeterministicRandom Fork(ulong salt)
    {
        return new DeterministicRandom(DeterministicSeed.Combine64(_state, salt));
    }

    /// <summary>
    ///     基于当前状态与语义字符串盐值派生一个统计独立的确定性子随机流（不修改当前发生器的内部状态）。
    /// </summary>
    /// <param name="salt">语义盐值标签（如子系统名、关卡名或实体键）。</param>
    /// <returns>新的确定性子伪随机数发生器实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="salt" /> 为 <see langword="null" /> 时抛出。</exception>
    public DeterministicRandom Derive(string salt)
    {
        ArgumentNullException.ThrowIfNull(salt);
        return Fork(DeterministicSeed.FromString64(salt));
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

    /// <summary>
    ///     生成位于 <c>[minInclusive, maxExclusive)</c> 内的单精度随机浮点数。
    /// </summary>
    /// <param name="minInclusive">包含下界（有限值）。</param>
    /// <param name="maxExclusive">排他上界（有限值且严格大于下界）。</param>
    /// <returns>位于区间内的单精度随机值。</returns>
    public float NextRange(float minInclusive, float maxExclusive)
    {
        if (!float.IsFinite(minInclusive))
        {
            throw new ArgumentOutOfRangeException(nameof(minInclusive), minInclusive, "Lower bound must be finite.");
        }

        if (!float.IsFinite(maxExclusive) || maxExclusive <= minInclusive)
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "Upper bound must be finite and greater than lower bound.");
        }

        var width = (double)maxExclusive - minInclusive;
        var value = (float)(minInclusive + (NextDouble() * width));
        return value >= maxExclusive ? MathF.BitDecrement(maxExclusive) : MathF.Max(value, minInclusive);
    }

    /// <summary>
    ///     生成位于 <c>[minInclusive, maxExclusive)</c> 内的双精度随机浮点数。
    /// </summary>
    /// <param name="minInclusive">包含下界（有限值）。</param>
    /// <param name="maxExclusive">排他上界（有限值且严格大于下界）。</param>
    /// <returns>位于区间内的双精度随机值。</returns>
    public double NextRange(double minInclusive, double maxExclusive)
    {
        if (!double.IsFinite(minInclusive))
        {
            throw new ArgumentOutOfRangeException(nameof(minInclusive), minInclusive, "Lower bound must be finite.");
        }

        if (!double.IsFinite(maxExclusive) || maxExclusive <= minInclusive)
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), maxExclusive, "Upper bound must be finite and greater than lower bound.");
        }

        var width = maxExclusive - minInclusive;
        double value;
        if (double.IsFinite(width))
        {
            value = minInclusive + (NextDouble() * width);
        }
        else
        {
            var halfMin = minInclusive * 0.5;
            var halfMax = maxExclusive * 0.5;
            value = (halfMin + (NextDouble() * (halfMax - halfMin))) * 2.0;
        }

        return value >= maxExclusive ? Math.BitDecrement(maxExclusive) : Math.Max(value, minInclusive);
    }

    /// <summary>
    ///     按给定概率执行伯努利判定（<c>&lt;= 0</c> 恒为 <see langword="false" />，<c>&gt;= 1</c> 恒为 <see langword="true" />）。
    /// </summary>
    /// <param name="probability">命中概率（必须非 NaN）。</param>
    /// <returns>命中返回 <see langword="true" />。</returns>
    public bool NextChance(double probability)
    {
        if (double.IsNaN(probability))
        {
            throw new ArgumentOutOfRangeException(nameof(probability), probability, "Probability cannot be NaN.");
        }

        if (probability <= 0.0)
        {
            return false;
        }

        if (probability >= 1.0)
        {
            return true;
        }

        return NextDouble() < probability;
    }

    /// <summary>
    ///     按给定单精度概率执行伯努利判定。
    /// </summary>
    /// <param name="probability">命中概率（必须非 NaN）。</param>
    /// <returns>命中返回 <see langword="true" />。</returns>
    public bool NextChance(float probability)
    {
        if (float.IsNaN(probability))
        {
            throw new ArgumentOutOfRangeException(nameof(probability), probability, "Probability cannot be NaN.");
        }

        if (probability <= 0f)
        {
            return false;
        }

        if (probability >= 1f)
        {
            return true;
        }

        return NextSingle() < probability;
    }

    /// <summary>
    ///     从非空只读切片中均匀随机抽取一个元素。
    /// </summary>
    /// <typeparam name="T">元素类型。</typeparam>
    /// <param name="items">候选元素切片。</param>
    /// <returns>随机抽取的元素。</returns>
    public T Pick<T>(ReadOnlySpan<T> items)
    {
        if (items.IsEmpty)
        {
            throw new ArgumentException("Cannot pick from an empty span.", nameof(items));
        }

        return items[NextInt(items.Length)];
    }

    /// <summary>
    ///     从非空只读列表中均匀随机抽取一个元素。
    /// </summary>
    /// <typeparam name="T">元素类型。</typeparam>
    /// <param name="items">候选元素列表。</param>
    /// <returns>随机抽取的元素。</returns>
    public T Pick<T>(IReadOnlyList<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0)
        {
            throw new ArgumentException("Cannot pick from an empty list.", nameof(items));
        }

        return items[NextInt(items.Count)];
    }

    /// <summary>
    ///     使用 Fisher-Yates 算法原地打乱切片顺序。
    /// </summary>
    /// <typeparam name="T">元素类型。</typeparam>
    /// <param name="items">待打乱的切片。</param>
    public void Shuffle<T>(Span<T> items)
    {
        for (var i = items.Length - 1; i > 0; i--)
        {
            var j = NextInt(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    /// <summary>
    ///     使用 Fisher-Yates 算法原地打乱列表顺序。
    /// </summary>
    /// <typeparam name="T">元素类型。</typeparam>
    /// <param name="items">待打乱的列表。</param>
    public void Shuffle<T>(IList<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = NextInt(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    /// <summary>
    ///     按非负整数权重分布使用无偏拒绝采样随机抽取一个索引。
    /// </summary>
    /// <param name="weights">非负权重切片（总和必须大于 0）。</param>
    /// <returns>选中的正权重元素索引。</returns>
    /// <exception cref="ArgumentException"><paramref name="weights" /> 为空或权重总和为 0 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">任意权重小于 0 时抛出。</exception>
    public int PickWeightedIndex(ReadOnlySpan<int> weights)
    {
        if (weights.IsEmpty)
        {
            throw new ArgumentException("Weights cannot be empty.", nameof(weights));
        }

        ulong total = 0;
        var lastPositive = -1;
        for (var i = 0; i < weights.Length; i++)
        {
            var weight = weights[i];
            if (weight < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(weights), weight, "Weights cannot be negative.");
            }

            if (weight > 0)
            {
                total = checked(total + (ulong)weight);
                lastPositive = i;
            }
        }

        if (lastPositive < 0 || total == 0)
        {
            throw new ArgumentException("Total weight must be positive.", nameof(weights));
        }

        var threshold = NextUInt64Unbiased(total);
        ulong cumulative = 0;
        for (var i = 0; i < weights.Length; i++)
        {
            var weight = weights[i];
            if (weight == 0)
            {
                continue;
            }

            cumulative += (ulong)weight;
            if (threshold < cumulative)
            {
                return i;
            }
        }

        return lastPositive;
    }

    /// <summary>
    ///     按非负有限浮点权重分布随机抽取一个索引（双精度累加以消除单精度和舍入漂移）。
    /// </summary>
    /// <param name="weights">非负有限权重切片（总和必须大于 0）。</param>
    /// <returns>选中的正权重元素索引。</returns>
    /// <exception cref="ArgumentException"><paramref name="weights" /> 为空或权重总和不为有限正数时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">任意权重为负数、<see cref="float.NaN" /> 或无穷大时抛出。</exception>
    public int PickWeightedIndex(ReadOnlySpan<float> weights)
    {
        if (weights.IsEmpty)
        {
            throw new ArgumentException("Weights cannot be empty.", nameof(weights));
        }

        var total = 0.0;
        var lastPositive = -1;
        for (var i = 0; i < weights.Length; i++)
        {
            var weight = weights[i];
            if (!float.IsFinite(weight) || weight < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(weights), weight, "Weights must be finite and non-negative.");
            }

            if (weight > 0f)
            {
                total += weight;
                lastPositive = i;
            }
        }

        if (lastPositive < 0 || !double.IsFinite(total) || total <= 0.0)
        {
            throw new ArgumentException("Total weight must be positive.", nameof(weights));
        }

        var roll = NextDouble() * total;
        var cumulative = 0.0;
        for (var i = 0; i < weights.Length; i++)
        {
            var weight = weights[i];
            if (weight <= 0f)
            {
                continue;
            }

            cumulative += weight;
            if (roll < cumulative)
            {
                return i;
            }
        }

        return lastPositive;
    }

    /// <summary>
    ///     使用无闭包回调投影按非负整数权重分布执行零堆分配的无偏拒绝采样并返回一个索引。
    /// </summary>
    /// <typeparam name="TState">透传给权重投影回调的上下文状态类型。</typeparam>
    /// <param name="count">候选总数（必须为正整数）。</param>
    /// <param name="weightSelector">根据索引与上下文返回非负整数权重的无状态回调（权重为 <c>0</c> 的项被跳过）。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <returns>选中的正权重元素索引。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="weightSelector" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count" /> 小于 0 或任意权重小于 0 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="count" /> 为 0 或权重总和为 0 时抛出。</exception>
    public int PickWeightedIndex<TState>(int count, Func<int, TState, int> weightSelector, TState state)
    {
        ArgumentNullException.ThrowIfNull(weightSelector);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (count == 0)
        {
            throw new ArgumentException("Weights cannot be empty.", nameof(count));
        }

        ulong total = 0;
        var lastPositive = -1;
        for (var i = 0; i < count; i++)
        {
            var weight = weightSelector(i, state);
            if (weight < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(weightSelector), weight, "Weights cannot be negative.");
            }

            if (weight > 0)
            {
                total = checked(total + (ulong)weight);
                lastPositive = i;
            }
        }

        if (lastPositive < 0 || total == 0)
        {
            throw new ArgumentException("Total weight must be positive.", nameof(weightSelector));
        }

        var threshold = NextUInt64Unbiased(total);
        ulong cumulative = 0;
        for (var i = 0; i < count; i++)
        {
            var weight = weightSelector(i, state);
            if (weight <= 0)
            {
                continue;
            }

            cumulative += (ulong)weight;
            if (threshold < cumulative)
            {
                return i;
            }
        }

        return lastPositive;
    }

    /// <summary>
    ///     使用无闭包回调投影按非负有限双精度权重分布执行零堆分配抽样并返回一个索引。
    /// </summary>
    /// <typeparam name="TState">透传给权重投影回调的上下文状态类型。</typeparam>
    /// <param name="count">候选总数（必须为正整数）。</param>
    /// <param name="weightSelector">根据索引与上下文返回非负有限双精度权重的无状态回调（权重为 <c>0</c> 的项被跳过）。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <returns>选中的正权重元素索引。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="weightSelector" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="count" /> 小于 0，或任意权重为负数、<see cref="double.NaN" /> 或无穷大时抛出。
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="count" /> 为 0 或权重总和不为有限正数时抛出。</exception>
    public int PickWeightedIndex<TState>(int count, Func<int, TState, double> weightSelector, TState state)
    {
        ArgumentNullException.ThrowIfNull(weightSelector);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (count == 0)
        {
            throw new ArgumentException("Weights cannot be empty.", nameof(count));
        }

        var total = 0.0;
        var lastPositive = -1;
        for (var i = 0; i < count; i++)
        {
            var weight = weightSelector(i, state);
            if (!double.IsFinite(weight) || weight < 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(weightSelector),
                    weight,
                    "Weights must be finite and non-negative.");
            }

            if (weight > 0.0)
            {
                total += weight;
                lastPositive = i;
            }
        }

        if (lastPositive < 0 || !double.IsFinite(total) || total <= 0.0)
        {
            throw new ArgumentException("Total weight must be positive.", nameof(weightSelector));
        }

        var roll = NextDouble() * total;
        var cumulative = 0.0;
        for (var i = 0; i < count; i++)
        {
            var weight = weightSelector(i, state);
            if (!double.IsFinite(weight) || weight <= 0.0)
            {
                continue;
            }

            cumulative += weight;
            if (roll < cumulative)
            {
                return i;
            }
        }

        return lastPositive;
    }

    /// <summary>
    ///     返回 <c>[0, bound)</c> 内无模偏置的 64 位无符号随机整数。
    /// </summary>
    /// <param name="bound">上界（必须大于 0）。</param>
    /// <returns>均匀分布的随机整数。</returns>
    internal ulong NextUInt64Unbiased(ulong bound)
    {
        var threshold = (0UL - bound) % bound;
        while (true)
        {
            var sample = NextUInt64();
            if (sample >= threshold)
            {
                return sample % bound;
            }
        }
    }
}
