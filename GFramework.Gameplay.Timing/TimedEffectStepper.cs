// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace GFramework.Gameplay.Timing;

/// <summary>
///     面向小规模实体状态列表（典型 <c>N &lt;= 8</c>）的无字典、无状态确定性状态步进算法：
///     直接操作调用方持有的 <see cref="List{T}" />（元素为值类型 <see cref="TimedEffectSlot{TKey, TMetadata}" />），
///     在数量不超过 16 时使用栈内联键快照缓冲实现严格 0 字节托管堆分配，并原生安全支持周期/过期回调期间对列表的原地增删改。
/// </summary>
[SuppressMessage(
    "Design",
    "MA0016:Prefer using collection abstraction instead of implementation",
    Justification = "Requires concrete List<T> for CollectionsMarshal.AsSpan contiguous zero-allocation stepping.")]
public static class TimedEffectStepper
{
    private const int InlineSnapshotCapacity = 16;

    /// <summary>周期触发效果允许的最小正间隔秒数（1 微秒），与 <see cref="TimedEffectTracker{TKey}.MinimumIntervalSeconds" /> 对齐。</summary>
    public const double MinimumIntervalSeconds = TimedEffectTracker<int>.MinimumIntervalSeconds;

    /// <summary>在状态列表中线性查找指定键的索引；未找到返回 <c>-1</c>。</summary>
    /// <typeparam name="TKey">效果键类型。</typeparam>
    /// <typeparam name="TMetadata">元数据类型。</typeparam>
    /// <param name="slots">状态槽列表。</param>
    /// <param name="key">目标效果键。</param>
    /// <param name="comparer">可选键相等比较器。</param>
    /// <returns>命中索引或 <c>-1</c>。</returns>
    public static int FindIndex<TKey, TMetadata>(
        List<TimedEffectSlot<TKey, TMetadata>> slots,
        TKey key,
        IEqualityComparer<TKey>? comparer = null)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(slots);
        var cmp = comparer ?? EqualityComparer<TKey>.Default;
        var span = CollectionsMarshal.AsSpan(slots);
        for (var i = 0; i < span.Length; i++)
        {
            if (cmp.Equals(span[i].Key, key))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>向无字典状态列表施加或刷新指定状态效果。</summary>
    /// <typeparam name="TKey">效果键类型。</typeparam>
    /// <typeparam name="TMetadata">元数据类型。</typeparam>
    /// <param name="slots">状态槽列表。</param>
    /// <param name="key">效果键。</param>
    /// <param name="durationSeconds">持续秒数（必须为有限正数）。</param>
    /// <param name="metadata">附着于该效果的元数据载荷。</param>
    /// <param name="nextInstanceId">调用方维护的单调递增实例代际计数器。</param>
    /// <param name="policy">重复施加时的叠加/续期策略。</param>
    /// <param name="stacks">本次施加层数（至少为 1）。</param>
    /// <param name="maxStacks">允许的最大层数（至少为 1）。</param>
    /// <param name="intervalSeconds">可选周期触发间隔秒数（0 表示非周期效果）。</param>
    /// <param name="minStacksAfterDecay">周期衰减最低保留层数下限（非负整数）。</param>
    /// <param name="updateMetadataOnRefresh">非替换策略刷新时是否覆盖元数据。</param>
    /// <param name="comparer">可选键相等比较器。</param>
    public static void Apply<TKey, TMetadata>(
        List<TimedEffectSlot<TKey, TMetadata>> slots,
        TKey key,
        double durationSeconds,
        TMetadata metadata,
        ref long nextInstanceId,
        TimedEffectStackPolicy policy = TimedEffectStackPolicy.RefreshDuration,
        int stacks = 1,
        int maxStacks = 1,
        double intervalSeconds = 0.0,
        int minStacksAfterDecay = 0,
        bool updateMetadataOnRefresh = true,
        IEqualityComparer<TKey>? comparer = null)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(slots);
        ValidatePositiveFinite(durationSeconds, nameof(durationSeconds));
        ValidateInterval(intervalSeconds, nameof(intervalSeconds));
        ArgumentOutOfRangeException.ThrowIfLessThan(stacks, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxStacks, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(minStacksAfterDecay);

        var clampedStacks = Math.Min(stacks, maxStacks);
        var clampedMinDecay = Math.Min(minStacksAfterDecay, maxStacks);
        var idx = FindIndex(slots, key, comparer);
        if (idx < 0)
        {
            slots.Add(new TimedEffectSlot<TKey, TMetadata>(
                key,
                clampedStacks,
                maxStacks,
                durationSeconds,
                intervalSeconds,
                intervalAccumulatorSeconds: 0.0,
                metadata,
                decayStacksOnTick: policy == TimedEffectStackPolicy.DecayStacksOnTick,
                minStacksAfterDecay: clampedMinDecay,
                instanceId: ++nextInstanceId));
            return;
        }

        var slot = slots[idx];
        UpdateExistingSlot(
            ref slot,
            durationSeconds,
            metadata,
            ref nextInstanceId,
            policy,
            stacks,
            maxStacks,
            clampedStacks,
            intervalSeconds,
            clampedMinDecay,
            updateMetadataOnRefresh);
        slots[idx] = slot;
    }

    /// <summary>从状态列表中按 swap-back 方式移除指定效果键（不保留列表尾部顺序，零额外分配）。</summary>
    /// <typeparam name="TKey">效果键类型。</typeparam>
    /// <typeparam name="TMetadata">元数据类型。</typeparam>
    /// <param name="slots">状态槽列表。</param>
    /// <param name="key">效果键。</param>
    /// <param name="comparer">可选键相等比较器。</param>
    /// <returns>原本存在并成功移除返回 <see langword="true" />。</returns>
    public static bool Remove<TKey, TMetadata>(
        List<TimedEffectSlot<TKey, TMetadata>> slots,
        TKey key,
        IEqualityComparer<TKey>? comparer = null)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(slots);
        var idx = FindIndex(slots, key, comparer);
        if (idx < 0)
        {
            return false;
        }

        RemoveAtSwapBack(slots, idx);
        return true;
    }

    /// <summary>
    ///     无字典、零堆分配地推进实体状态列表，并安全支持回调期间对 <paramref name="slots" /> 的原地增删改。
    /// </summary>
    /// <typeparam name="TKey">效果键类型。</typeparam>
    /// <typeparam name="TMetadata">元数据类型。</typeparam>
    /// <param name="slots">调用方持有的状态槽列表。</param>
    /// <param name="deltaSeconds">非负有限步进秒数。</param>
    /// <param name="onPeriodicTick">可选周期触发回调，参数为 <c>(效果键, 当前层数, 元数据)</c>。</param>
    /// <param name="onExpired">可选过期回调，参数为 <c>(到期效果键, 元数据)</c>。</param>
    /// <param name="comparer">可选键相等比较器。</param>
    /// <returns>本次步进中过期的效果数量。</returns>
    public static int Tick<TKey, TMetadata>(
        List<TimedEffectSlot<TKey, TMetadata>> slots,
        double deltaSeconds,
        Action<TKey, int, TMetadata>? onPeriodicTick = null,
        Action<TKey, TMetadata>? onExpired = null,
        IEqualityComparer<TKey>? comparer = null)
        where TKey : notnull
    {
        return Tick(
            slots,
            deltaSeconds,
            new CallbackPair<TKey, TMetadata>(onPeriodicTick, onExpired),
            onPeriodicTick is not null ? DelegateCache<TKey, TMetadata>.InvokePeriodic : null,
            onExpired is not null ? DelegateCache<TKey, TMetadata>.InvokeExpired : null,
            comparer);
    }

    /// <summary>
    ///     使用显式状态上下文无闭包、无字典、零堆分配地推进实体状态列表，
    ///     并原生安全支持周期/过期回调期间对 <paramref name="slots" /> 的原地增删改。
    /// </summary>
    /// <typeparam name="TKey">效果键类型。</typeparam>
    /// <typeparam name="TMetadata">元数据类型。</typeparam>
    /// <typeparam name="TState">透传给回调的上下文状态类型。</typeparam>
    /// <param name="slots">调用方持有的状态槽列表。</param>
    /// <param name="deltaSeconds">非负有限步进秒数。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <param name="onPeriodicTick">可选周期触发无状态回调，参数为 <c>(效果键, 当前层数, 元数据, 上下文)</c>。</param>
    /// <param name="onExpired">可选过期无状态回调，参数为 <c>(到期效果键, 元数据, 上下文)</c>。</param>
    /// <param name="comparer">可选键相等比较器。</param>
    /// <returns>本次步进中过期的效果数量。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="slots" /> 为空时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deltaSeconds" /> 为负数或非有限数时抛出。</exception>
    public static int Tick<TKey, TMetadata, TState>(
        List<TimedEffectSlot<TKey, TMetadata>> slots,
        double deltaSeconds,
        TState state,
        Action<TKey, int, TMetadata, TState>? onPeriodicTick = null,
        Action<TKey, TMetadata, TState>? onExpired = null,
        IEqualityComparer<TKey>? comparer = null)
        where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(slots);
        ValidateNonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
        var initialCount = slots.Count;
        if (deltaSeconds == 0.0 || initialCount == 0)
        {
            return 0;
        }

        var cmp = comparer ?? EqualityComparer<TKey>.Default;
        if (initialCount <= InlineSnapshotCapacity)
        {
            SlotIdentityBuffer16<TKey> buffer = default;
            Span<SlotIdentity<TKey>> snapshot = buffer;
            return TickWithSnapshot(
                slots,
                snapshot[..initialCount],
                deltaSeconds,
                state,
                onPeriodicTick,
                onExpired,
                cmp);
        }

        return TickPooled(slots, initialCount, deltaSeconds, state, onPeriodicTick, onExpired, cmp);
    }

    private static int TickPooled<TKey, TMetadata, TState>(
        List<TimedEffectSlot<TKey, TMetadata>> slots,
        int initialCount,
        double deltaSeconds,
        TState state,
        Action<TKey, int, TMetadata, TState>? onPeriodicTick,
        Action<TKey, TMetadata, TState>? onExpired,
        IEqualityComparer<TKey> comparer)
        where TKey : notnull
    {
        var rented = ArrayPool<SlotIdentity<TKey>>.Shared.Rent(initialCount);
        try
        {
            return TickWithSnapshot(
                slots,
                rented.AsSpan(0, initialCount),
                deltaSeconds,
                state,
                onPeriodicTick,
                onExpired,
                comparer);
        }
        finally
        {
            ArrayPool<SlotIdentity<TKey>>.Shared.Return(
                rented,
                clearArray: RuntimeHelpers.IsReferenceOrContainsReferences<TKey>());
        }
    }

    private static int TickWithSnapshot<TKey, TMetadata, TState>(
        List<TimedEffectSlot<TKey, TMetadata>> slots,
        Span<SlotIdentity<TKey>> snapshot,
        double deltaSeconds,
        TState state,
        Action<TKey, int, TMetadata, TState>? onPeriodicTick,
        Action<TKey, TMetadata, TState>? onExpired,
        IEqualityComparer<TKey> comparer)
        where TKey : notnull
    {
        var span = CollectionsMarshal.AsSpan(slots);
        for (var i = 0; i < snapshot.Length; i++)
        {
            snapshot[i] = new SlotIdentity<TKey>(span[i].Key, span[i].InstanceId);
        }

        var expiredCount = 0;
        for (var i = 0; i < snapshot.Length; i++)
        {
            if (TickSingleSlot(slots, snapshot[i], deltaSeconds, state, onPeriodicTick, onExpired, comparer))
            {
                expiredCount++;
            }
        }

        return expiredCount;
    }

    private static bool TickSingleSlot<TKey, TMetadata, TState>(
        List<TimedEffectSlot<TKey, TMetadata>> slots,
        SlotIdentity<TKey> identity,
        double deltaSeconds,
        TState state,
        Action<TKey, int, TMetadata, TState>? onPeriodicTick,
        Action<TKey, TMetadata, TState>? onExpired,
        IEqualityComparer<TKey> comparer)
        where TKey : notnull
    {
        var idx = FindSlotIndex(slots, identity, comparer);
        if (idx < 0)
        {
            return false;
        }

        var slot = slots[idx];
        var effectiveDelta = Math.Min(deltaSeconds, Math.Max(0.0, slot.RemainingSeconds));
        slot.RemainingSeconds -= deltaSeconds;
        if (slot.IntervalSeconds >= MinimumIntervalSeconds)
        {
            slot.IntervalAccumulatorSeconds += effectiveDelta;
        }

        slots[idx] = slot;

        while (slot.IntervalSeconds >= MinimumIntervalSeconds)
        {
            var tolerance = Math.Min(1e-12, slot.IntervalSeconds * 1e-9);
            if (slot.IntervalAccumulatorSeconds <= 0.0 ||
                slot.IntervalAccumulatorSeconds + tolerance < slot.IntervalSeconds)
            {
                break;
            }

            slot.IntervalAccumulatorSeconds = Math.Max(0.0, slot.IntervalAccumulatorSeconds - slot.IntervalSeconds);
            var tickStacks = slot.Stacks;
            var tickMeta = slot.Metadata;
            slots[idx] = slot;
            onPeriodicTick?.Invoke(identity.Key, tickStacks, tickMeta, state);

            if (!TryRefreshSlotAfterPeriodicTick(
                    slots,
                    identity,
                    state,
                    onExpired,
                    comparer,
                    out idx,
                    out slot,
                    out var expiredByDecay))
            {
                return expiredByDecay;
            }
        }

        if (slot.RemainingSeconds <= 0.0)
        {
            var expiredMeta = slot.Metadata;
            RemoveAtSwapBack(slots, idx);
            onExpired?.Invoke(identity.Key, expiredMeta, state);
            return true;
        }

        return false;
    }

    private static bool TryRefreshSlotAfterPeriodicTick<TKey, TMetadata, TState>(
        List<TimedEffectSlot<TKey, TMetadata>> slots,
        SlotIdentity<TKey> identity,
        TState state,
        Action<TKey, TMetadata, TState>? onExpired,
        IEqualityComparer<TKey> comparer,
        out int idx,
        out TimedEffectSlot<TKey, TMetadata> slot,
        out bool expiredByDecay)
        where TKey : notnull
    {
        expiredByDecay = false;
        idx = FindSlotIndex(slots, identity, comparer);
        if (idx < 0)
        {
            slot = default;
            return false;
        }

        slot = slots[idx];
        if (!slot.DecayStacksOnTick)
        {
            return true;
        }

        if (slot.MinStacksAfterDecay > 0)
        {
            if (slot.Stacks > slot.MinStacksAfterDecay)
            {
                slot.Stacks--;
                slots[idx] = slot;
            }

            return true;
        }

        slot.Stacks--;
        if (slot.Stacks <= 0)
        {
            var expiredMeta = slot.Metadata;
            RemoveAtSwapBack(slots, idx);
            onExpired?.Invoke(identity.Key, expiredMeta, state);
            expiredByDecay = true;
            return false;
        }

        slots[idx] = slot;
        return true;
    }

    private static void UpdateExistingSlot<TKey, TMetadata>(
        ref TimedEffectSlot<TKey, TMetadata> slot,
        double durationSeconds,
        TMetadata metadata,
        ref long nextInstanceId,
        TimedEffectStackPolicy policy,
        int stacks,
        int maxStacks,
        int clampedStacks,
        double intervalSeconds,
        int clampedMinDecay,
        bool updateMetadataOnRefresh)
        where TKey : notnull
    {
        slot.MaxStacks = Math.Max(slot.MaxStacks, maxStacks);
        switch (policy)
        {
            case TimedEffectStackPolicy.RefreshDuration:
                slot.RemainingSeconds = Math.Max(slot.RemainingSeconds, durationSeconds);
                break;
            case TimedEffectStackPolicy.ExtendDuration:
                slot.RemainingSeconds += durationSeconds;
                break;
            case TimedEffectStackPolicy.AddStackAndRefresh:
                slot.Stacks = (int)Math.Min((long)slot.Stacks + stacks, slot.MaxStacks);
                slot.RemainingSeconds = Math.Max(slot.RemainingSeconds, durationSeconds);
                break;
            case TimedEffectStackPolicy.Replace:
                slot.InstanceId = ++nextInstanceId;
                slot.Stacks = clampedStacks;
                slot.MaxStacks = maxStacks;
                slot.RemainingSeconds = durationSeconds;
                slot.IntervalSeconds = intervalSeconds;
                slot.IntervalAccumulatorSeconds = 0.0;
                slot.DecayStacksOnTick = false;
                slot.MinStacksAfterDecay = clampedMinDecay;
                slot.Metadata = metadata;
                break;
            case TimedEffectStackPolicy.DecayStacksOnTick:
                slot.Stacks = (int)Math.Min((long)slot.Stacks + stacks, slot.MaxStacks);
                slot.RemainingSeconds = Math.Max(slot.RemainingSeconds, durationSeconds);
                slot.DecayStacksOnTick = true;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(policy), policy, "Unknown stack policy.");
        }

        if (policy != TimedEffectStackPolicy.Replace)
        {
            if (updateMetadataOnRefresh)
            {
                slot.Metadata = metadata;
            }

            if (clampedMinDecay > 0)
            {
                slot.MinStacksAfterDecay = Math.Min(Math.Max(slot.MinStacksAfterDecay, clampedMinDecay), slot.MaxStacks);
            }
        }

        if (intervalSeconds > 0.0 && slot.IntervalSeconds <= 0.0)
        {
            slot.IntervalSeconds = intervalSeconds;
        }
    }

    private static int FindSlotIndex<TKey, TMetadata>(
        List<TimedEffectSlot<TKey, TMetadata>> slots,
        SlotIdentity<TKey> identity,
        IEqualityComparer<TKey> comparer)
        where TKey : notnull
    {
        var span = CollectionsMarshal.AsSpan(slots);
        for (var i = 0; i < span.Length; i++)
        {
            if (span[i].InstanceId == identity.InstanceId && comparer.Equals(span[i].Key, identity.Key))
            {
                return i;
            }
        }

        return -1;
    }

    private static void RemoveAtSwapBack<TKey, TMetadata>(List<TimedEffectSlot<TKey, TMetadata>> slots, int index)
        where TKey : notnull
    {
        var lastIndex = slots.Count - 1;
        if (index != lastIndex)
        {
            slots[index] = slots[lastIndex];
        }

        slots.RemoveAt(lastIndex);
    }

    private static void ValidatePositiveFinite(double value, string paramName)
    {
        if (!double.IsFinite(value) || value <= 0.0)
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Value must be finite and positive.");
        }
    }

    private static void ValidateInterval(double value, string paramName)
    {
        ValidateNonNegativeFinite(value, paramName);
        if (value > 0.0 && value < MinimumIntervalSeconds)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value,
                string.Create(CultureInfo.InvariantCulture, $"Positive interval must be at least {MinimumIntervalSeconds} seconds."));
        }
    }

    private static void ValidateNonNegativeFinite(double value, string paramName)
    {
        if (!double.IsFinite(value) || value < 0.0)
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Value must be finite and non-negative.");
        }
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct SlotIdentity<TKey>(TKey Key, long InstanceId)
        where TKey : notnull;

    [InlineArray(InlineSnapshotCapacity)]
    private struct SlotIdentityBuffer16<TKey>
        where TKey : notnull
    {
        private SlotIdentity<TKey> _element0;
    }

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct CallbackPair<TKey, TMetadata>(
        Action<TKey, int, TMetadata>? OnPeriodicTick,
        Action<TKey, TMetadata>? OnExpired)
        where TKey : notnull;

    private static class DelegateCache<TKey, TMetadata>
        where TKey : notnull
    {
        public static readonly Action<TKey, int, TMetadata, CallbackPair<TKey, TMetadata>> InvokePeriodic =
            static (key, stacks, metadata, callbacks) => callbacks.OnPeriodicTick?.Invoke(key, stacks, metadata);

        public static readonly Action<TKey, TMetadata, CallbackPair<TKey, TMetadata>> InvokeExpired =
            static (key, metadata, callbacks) => callbacks.OnExpired?.Invoke(key, metadata);
    }
}
