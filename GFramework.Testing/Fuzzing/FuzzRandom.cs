// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Numerics;

namespace GFramework.Testing.Fuzzing;

/// <summary>
///     基于 SplitMix64 播种的确定性 Xoshiro256** 伪随机数生成器，
///     确保同一 64 位种子在任意操作系统与 .NET 版本下产出完全一致的模糊测试动作序列。
/// </summary>
public sealed class FuzzRandom
{
    private ulong _s0;
    private ulong _s1;
    private ulong _s2;
    private ulong _s3;

    /// <summary>使用 64 位无符号种子初始化确定性随机数流。</summary>
    /// <param name="seed">64 位种子。</param>
    public FuzzRandom(ulong seed)
    {
        Seed = seed;
        var state = seed;
        _s0 = NextSplitMix64(ref state);
        _s1 = NextSplitMix64(ref state);
        _s2 = NextSplitMix64(ref state);
        _s3 = NextSplitMix64(ref state);
    }

    /// <summary>获取初始化此随机数流时使用的原始种子。</summary>
    public ulong Seed
    {
        get;
    }

    /// <summary>生成下一个 64 位无符号随机整数。</summary>
    /// <returns>均匀分布的 64 位无符号整数。</returns>
    public ulong NextUInt64()
    {
        var result = BitOperations.RotateLeft(_s1 * 5UL, 7) * 9UL;
        var t = _s1 << 17;

        _s2 ^= _s0;
        _s3 ^= _s1;
        _s1 ^= _s2;
        _s0 ^= _s3;
        _s2 ^= t;
        _s3 = BitOperations.RotateLeft(_s3, 45);

        return result;
    }

    /// <summary>生成 <c>[0, maxExclusive)</c> 范围内的非负整数。</summary>
    /// <param name="maxExclusive">上界（不含，必须大于 0）。</param>
    /// <returns>均匀分布的整数。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxExclusive" /> 小于等于 0 时抛出。</exception>
    public int NextInt(int maxExclusive)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxExclusive);
        return (int)(NextUInt64() % (ulong)maxExclusive);
    }

    /// <summary>生成 <c>[minInclusive, maxExclusive)</c> 范围内的整数。</summary>
    /// <param name="minInclusive">下界（含）。</param>
    /// <param name="maxExclusive">上界（不含，必须大于下界）。</param>
    /// <returns>均匀分布的整数。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxExclusive" /> 小于等于 <paramref name="minInclusive" /> 时抛出。</exception>
    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be greater than minInclusive.");
        }

        var span = (ulong)((long)maxExclusive - minInclusive);
        return (int)((long)(NextUInt64() % span) + minInclusive);
    }

    /// <summary>生成 <c>[0.0, 1.0)</c> 范围内的双精度浮点数。</summary>
    /// <returns>均匀分布的双精度浮点数。</returns>
    public double NextDouble()
    {
        return (NextUInt64() >> 11) * (1.0 / (1UL << 53));
    }

    /// <summary>以指定概率返回 <see langword="true" />。</summary>
    /// <param name="probability">返回 <see langword="true" /> 的概率（夹取至 <c>[0, 1]</c>）。</param>
    /// <returns>伯努利采样结果。</returns>
    public bool NextBool(double probability = 0.5)
    {
        if (probability <= 0d)
        {
            return false;
        }

        if (probability >= 1d)
        {
            return true;
        }

        return NextDouble() < probability;
    }

    /// <summary>从非空候选集合中等概率随机挑选一项。</summary>
    /// <typeparam name="T">候选元素类型。</typeparam>
    /// <param name="items">非空候选列表。</param>
    /// <returns>选中的元素。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="items" /> 为空引用时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="items" /> 为空集合时抛出。</exception>
    public T Pick<T>(IReadOnlyList<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0)
        {
            throw new ArgumentException("Cannot pick an element from an empty list.", nameof(items));
        }

        return items[NextInt(items.Count)];
    }

    private static ulong NextSplitMix64(ref ulong state)
    {
        state += 0x9E3779B97F4A7C15UL;
        var z = state;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
}
