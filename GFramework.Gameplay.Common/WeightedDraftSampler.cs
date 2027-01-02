// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers;

namespace GFramework.Gameplay.Common;

/// <summary>
///     确定性无放回加权抽样器：支持按候选正整数权重不重复抽取多项结果，
///     并可选提供末槽保底谓词（当所有前序槽均未命中目标条件且剩余合法候选中存在满足条件的项时，
///     末槽强制从满足条件的子集中按权重抽取）。
/// </summary>
/// <remarks>
///     当候选数不超过 <c>128</c> 时完全在栈上完成临时缓冲分配，稳态严格产生 0 字节托管堆分配；
///     大规模候选池自动回退至 <see cref="ArrayPool{T}.Shared" /> 复用缓冲。
/// </remarks>
public static class WeightedDraftSampler
{
    private const int StackAllocThreshold = 128;

    /// <summary>
    ///     从 <paramref name="candidates" /> 中按整数权重确定性无放回抽取至多 <c>destination.Length</c> 项写入
    ///     <paramref name="destination" />；当有效正权重候选不足时安全截断并返回实际抽取数量。
    /// </summary>
    /// <typeparam name="T">候选项类型。</typeparam>
    /// <typeparam name="TState">透传给权重与保底谓词回调的无闭包上下文类型。</typeparam>
    /// <param name="rng">用于本次抽取的确定性随机数流。</param>
    /// <param name="candidates">只读候选切片（不应与 <paramref name="destination" /> 重叠）。</param>
    /// <param name="destination">接收抽取结果的调用方缓冲区。</param>
    /// <param name="weightSelector">返回候选项整数权重的无状态回调；权重为 <c>0</c> 的项被跳过，负权重将抛出异常。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <param name="guaranteePredicate">
    ///     可选保底谓词：若前 <c>targetCount - 1</c> 个槽位均未命中该谓词，且剩余合法候选中仍存在满足该谓词的正权重项，
    ///     则末槽强制从该子集中按权重抽取。
    /// </param>
    /// <returns>实际写入 <paramref name="destination" /> 的唯一候选项数量（位于 <c>[0, destination.Length]</c>）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="rng" /> 或 <paramref name="weightSelector" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="weightSelector" /> 返回负数权重时抛出。</exception>
    public static int DrawDistinct<T, TState>(
        DeterministicRandom rng,
        ReadOnlySpan<T> candidates,
        Span<T> destination,
        Func<T, TState, int> weightSelector,
        TState state,
        Func<T, TState, bool>? guaranteePredicate = null)
    {
        ArgumentNullException.ThrowIfNull(rng);
        ArgumentNullException.ThrowIfNull(weightSelector);

        if (candidates.IsEmpty || destination.IsEmpty)
        {
            return 0;
        }

        if (candidates.Length <= StackAllocThreshold)
        {
            Span<int> indices = stackalloc int[candidates.Length];
            Span<int> weights = stackalloc int[candidates.Length];
            Span<byte> guaranteed = guaranteePredicate is not null
                ? stackalloc byte[candidates.Length]
                : [];
            return DrawDistinctCore(
                rng,
                candidates,
                destination,
                weightSelector,
                state,
                guaranteePredicate,
                indices,
                weights,
                guaranteed);
        }

        return DrawDistinctPooled(rng, candidates, destination, weightSelector, state, guaranteePredicate);
    }

    private static int DrawDistinctPooled<T, TState>(
        DeterministicRandom rng,
        ReadOnlySpan<T> candidates,
        Span<T> destination,
        Func<T, TState, int> weightSelector,
        TState state,
        Func<T, TState, bool>? guaranteePredicate)
    {
        var count = candidates.Length;
        var rentedInts = ArrayPool<int>.Shared.Rent(checked(count * 2));
        byte[]? rentedFlags = guaranteePredicate is not null
            ? ArrayPool<byte>.Shared.Rent(count)
            : null;
        try
        {
            var indices = rentedInts.AsSpan(0, count);
            var weights = rentedInts.AsSpan(count, count);
            var guaranteed = rentedFlags is not null ? rentedFlags.AsSpan(0, count) : default;
            return DrawDistinctCore(
                rng,
                candidates,
                destination,
                weightSelector,
                state,
                guaranteePredicate,
                indices,
                weights,
                guaranteed);
        }
        finally
        {
            ArrayPool<int>.Shared.Return(rentedInts, clearArray: false);
            if (rentedFlags is not null)
            {
                ArrayPool<byte>.Shared.Return(rentedFlags, clearArray: false);
            }
        }
    }

    private static int DrawDistinctCore<T, TState>(
        DeterministicRandom rng,
        ReadOnlySpan<T> candidates,
        Span<T> destination,
        Func<T, TState, int> weightSelector,
        TState state,
        Func<T, TState, bool>? guaranteePredicate,
        Span<int> indices,
        Span<int> weights,
        Span<byte> guaranteed)
    {
        var eligibleCount = BuildEligiblePool(
            candidates,
            weightSelector,
            state,
            guaranteePredicate,
            indices,
            weights,
            guaranteed,
            out var totalWeight,
            out var guaranteedCount,
            out var guaranteedWeight);

        var targetCount = Math.Min(destination.Length, eligibleCount);
        if (targetCount == 0)
        {
            return 0;
        }

        var remaining = eligibleCount;
        var hasGuaranteedHit = false;
        var hasPredicate = guaranteePredicate is not null;

        for (var slot = 0; slot < targetCount; slot++)
        {
            var forceGuaranteed = hasPredicate && slot == targetCount - 1 && !hasGuaranteedHit && guaranteedCount > 0;
            var chosenPos = forceGuaranteed
                ? PickWeightedGuaranteed(rng, weights[..remaining], guaranteed[..remaining], guaranteedWeight)
                : PickWeightedAny(rng, weights[..remaining], totalWeight);

            destination[slot] = candidates[indices[chosenPos]];

            var chosenWeight = (ulong)weights[chosenPos];
            totalWeight -= chosenWeight;
            if (hasPredicate && guaranteed[chosenPos] != 0)
            {
                hasGuaranteedHit = true;
                guaranteedCount--;
                guaranteedWeight -= chosenWeight;
            }

            SwapRemove(indices, weights, guaranteed, hasPredicate, chosenPos, --remaining);
        }

        return targetCount;
    }

    private static int BuildEligiblePool<T, TState>(
        ReadOnlySpan<T> candidates,
        Func<T, TState, int> weightSelector,
        TState state,
        Func<T, TState, bool>? guaranteePredicate,
        Span<int> indices,
        Span<int> weights,
        Span<byte> guaranteed,
        out ulong totalWeight,
        out int guaranteedCount,
        out ulong guaranteedWeight)
    {
        var eligibleCount = 0;
        totalWeight = 0;
        guaranteedCount = 0;
        guaranteedWeight = 0;
        var hasPredicate = guaranteePredicate is not null;

        for (var i = 0; i < candidates.Length; i++)
        {
            var weight = weightSelector(candidates[i], state);
            if (weight < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(weightSelector), weight, "Candidate weights cannot be negative.");
            }

            if (weight == 0)
            {
                continue;
            }

            indices[eligibleCount] = i;
            weights[eligibleCount] = weight;
            totalWeight = checked(totalWeight + (ulong)weight);

            if (hasPredicate)
            {
                if (guaranteePredicate!(candidates[i], state))
                {
                    guaranteed[eligibleCount] = 1;
                    guaranteedCount++;
                    guaranteedWeight = checked(guaranteedWeight + (ulong)weight);
                }
                else
                {
                    guaranteed[eligibleCount] = 0;
                }
            }

            eligibleCount++;
        }

        return eligibleCount;
    }

    private static int PickWeightedAny(DeterministicRandom rng, ReadOnlySpan<int> weights, ulong totalWeight)
    {
        var threshold = rng.NextUInt64Unbiased(totalWeight);
        ulong cumulative = 0;
        for (var i = 0; i < weights.Length; i++)
        {
            cumulative += (ulong)weights[i];
            if (threshold < cumulative)
            {
                return i;
            }
        }

        return weights.Length - 1;
    }

    private static int PickWeightedGuaranteed(
        DeterministicRandom rng,
        ReadOnlySpan<int> weights,
        ReadOnlySpan<byte> guaranteed,
        ulong guaranteedWeight)
    {
        var threshold = rng.NextUInt64Unbiased(guaranteedWeight);
        ulong cumulative = 0;
        var lastGuaranteed = -1;
        for (var i = 0; i < weights.Length; i++)
        {
            if (guaranteed[i] == 0)
            {
                continue;
            }

            lastGuaranteed = i;
            cumulative += (ulong)weights[i];
            if (threshold < cumulative)
            {
                return i;
            }
        }

        return lastGuaranteed;
    }

    private static void SwapRemove(
        Span<int> indices,
        Span<int> weights,
        Span<byte> guaranteed,
        bool hasPredicate,
        int index,
        int lastIndex)
    {
        if (index == lastIndex)
        {
            return;
        }

        indices[index] = indices[lastIndex];
        weights[index] = weights[lastIndex];
        if (hasPredicate)
        {
            guaranteed[index] = guaranteed[lastIndex];
        }
    }
}
