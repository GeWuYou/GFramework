// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace GFramework.Gameplay.Timing;

/// <summary>
///     纯 C# 确定性定时状态效果追踪器：支持叠加策略、最大层数钳制、周期性 DoT/HoT 触发回调、过期通知与无损快照恢复。
/// </summary>
/// <typeparam name="TKey">状态效果键类型。</typeparam>
/// <param name="comparer">可选键比较器。</param>
public sealed class TimedEffectTracker<TKey>(IEqualityComparer<TKey>? comparer = null)
    where TKey : notnull
{
    private readonly Dictionary<TKey, int> _indexByKey = new(comparer);
    private readonly List<EffectEntry> _entries = [];
    private readonly List<TKey> _tickKeySnapshot = [];
    private long _nextInstanceId;
    private int _version;
    private bool _isTicking;

    private struct EffectEntry
    {
        public TKey Key;
        public long InstanceId;
        public int Stacks;
        public int MaxStacks;
        public double Remaining;
        public double Interval;
        public double IntervalAccumulator;
        public bool DecayStacksOnTick;
        public int MinStacksAfterDecay;
    }

    /// <summary>周期触发效果允许的最小正间隔秒数（1 微秒），防止极小间隔在浮点容差下无限触发。</summary>
    public const double MinimumIntervalSeconds = 1e-6;

    /// <summary>获取当前生效中的状态效果数量。</summary>
    public int ActiveCount => _entries.Count;

    /// <summary>施加或刷新指定状态效果。</summary>
    /// <param name="key">效果键。</param>
    /// <param name="durationSeconds">持续秒数（必须大于 0）。</param>
    /// <param name="policy">重复施加时的叠加/续期策略。</param>
    /// <param name="stacks">本次施加层数（至少为 1）。</param>
    /// <param name="maxStacks">允许的最大层数（至少为 1）。</param>
    /// <param name="intervalSeconds">可选周期触发间隔秒数（0 表示非周期效果；正数必须大于等于 <see cref="MinimumIntervalSeconds" />）。</param>
    public void Apply(
        TKey key,
        double durationSeconds,
        TimedEffectStackPolicy policy = TimedEffectStackPolicy.RefreshDuration,
        int stacks = 1,
        int maxStacks = 1,
        double intervalSeconds = 0.0)
    {
        Apply(key, durationSeconds, policy, stacks, maxStacks, intervalSeconds, minStacksAfterDecay: 0);
    }

    /// <summary>施加或刷新指定状态效果，并支持配置周期衰减最低保留层数下限（如中毒衰减至 1 层后保持直至到期）。</summary>
    /// <param name="key">效果键。</param>
    /// <param name="durationSeconds">持续秒数（必须大于 0）。</param>
    /// <param name="policy">重复施加时的叠加/续期策略。</param>
    /// <param name="stacks">本次施加层数（至少为 1）。</param>
    /// <param name="maxStacks">允许的最大层数（至少为 1）。</param>
    /// <param name="intervalSeconds">可选周期触发间隔秒数（0 表示非周期效果；正数必须大于等于 <see cref="MinimumIntervalSeconds" />）。</param>
    /// <param name="minStacksAfterDecay">
    ///     周期衰减允许的最低保留层数（非负整数；<c>0</c> 表示衰减至 0 层时提前过期移除，
    ///     正整数如 <c>1</c> 表示衰减最多扣减到该下限并保持存活直至剩余持续时间归零）。
    /// </param>
    public void Apply(
        TKey key,
        double durationSeconds,
        TimedEffectStackPolicy policy,
        int stacks,
        int maxStacks,
        double intervalSeconds,
        int minStacksAfterDecay)
    {
        ValidatePositiveFinite(durationSeconds, nameof(durationSeconds));
        ValidateInterval(intervalSeconds, nameof(intervalSeconds));
        ArgumentOutOfRangeException.ThrowIfLessThan(stacks, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxStacks, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(minStacksAfterDecay);

        var clampedStacks = Math.Min(stacks, maxStacks);
        var clampedMinDecay = Math.Min(minStacksAfterDecay, maxStacks);
        if (!_indexByKey.TryGetValue(key, out var idx))
        {
            _indexByKey[key] = _entries.Count;
            _entries.Add(new EffectEntry
            {
                Key = key,
                InstanceId = ++_nextInstanceId,
                Stacks = clampedStacks,
                MaxStacks = maxStacks,
                Remaining = durationSeconds,
                Interval = intervalSeconds,
                IntervalAccumulator = 0.0,
                DecayStacksOnTick = policy == TimedEffectStackPolicy.DecayStacksOnTick,
                MinStacksAfterDecay = clampedMinDecay,
            });
            _version = unchecked(_version + 1);
            return;
        }

        var entry = _entries[idx];
        UpdateExistingEntry(ref entry, durationSeconds, policy, stacks, maxStacks, clampedStacks, intervalSeconds, clampedMinDecay);
        _entries[idx] = entry;
        _version = unchecked(_version + 1);
    }

    private void UpdateExistingEntry(
        ref EffectEntry entry,
        double durationSeconds,
        TimedEffectStackPolicy policy,
        int stacks,
        int maxStacks,
        int clampedStacks,
        double intervalSeconds,
        int clampedMinDecay)
    {
        entry.MaxStacks = Math.Max(entry.MaxStacks, maxStacks);
        switch (policy)
        {
            case TimedEffectStackPolicy.RefreshDuration:
                entry.Remaining = Math.Max(entry.Remaining, durationSeconds);
                break;
            case TimedEffectStackPolicy.ExtendDuration:
                entry.Remaining += durationSeconds;
                break;
            case TimedEffectStackPolicy.AddStackAndRefresh:
                entry.Stacks = (int)Math.Min((long)entry.Stacks + stacks, entry.MaxStacks);
                entry.Remaining = Math.Max(entry.Remaining, durationSeconds);
                break;
            case TimedEffectStackPolicy.Replace:
                entry.InstanceId = ++_nextInstanceId;
                entry.Stacks = clampedStacks;
                entry.MaxStacks = maxStacks;
                entry.Remaining = durationSeconds;
                entry.Interval = intervalSeconds;
                entry.IntervalAccumulator = 0.0;
                entry.DecayStacksOnTick = false;
                entry.MinStacksAfterDecay = clampedMinDecay;
                break;
            case TimedEffectStackPolicy.DecayStacksOnTick:
                entry.Stacks = (int)Math.Min((long)entry.Stacks + stacks, entry.MaxStacks);
                entry.Remaining = Math.Max(entry.Remaining, durationSeconds);
                entry.DecayStacksOnTick = true;
                entry.MinStacksAfterDecay = Math.Min(Math.Max(entry.MinStacksAfterDecay, clampedMinDecay), entry.MaxStacks);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(policy), policy, "Unknown stack policy.");
        }

        if (policy != TimedEffectStackPolicy.Replace && clampedMinDecay > 0)
        {
            entry.MinStacksAfterDecay = Math.Min(Math.Max(entry.MinStacksAfterDecay, clampedMinDecay), entry.MaxStacks);
        }

        if (intervalSeconds > 0.0 && entry.Interval <= 0.0)
        {
            entry.Interval = intervalSeconds;
        }
    }

    /// <summary>主动移除指定状态效果。</summary>
    /// <param name="key">效果键。</param>
    /// <returns>原本存在并成功移除返回 <see langword="true" />。</returns>
    public bool Remove(TKey key)
    {
        if (!_indexByKey.TryGetValue(key, out var idx))
        {
            return false;
        }

        RemoveAtSwapBack(idx);
        return true;
    }

    /// <summary>
    ///     动态增减已激活状态效果的叠加层数：正增量受 <c>MaxStacks</c> 上限约束；
    ///     若扣减后层数不大于 <c>0</c> 则立即移除该状态效果。
    /// </summary>
    /// <param name="key">效果键。</param>
    /// <param name="delta">层数变化量（正数为增加，负数为消耗/削减，0 保持不变）。</param>
    /// <returns>目标效果存在并完成调整返回 <see langword="true" />；效果不存在返回 <see langword="false" />。</returns>
    public bool TryAdjustStacks(TKey key, int delta) => TryAdjustStacks(key, delta, out _);

    /// <summary>
    ///     动态增减已激活状态效果的叠加层数并输出调整后的剩余层数；若扣减后层数不大于 <c>0</c> 则立即移除该效果并输出 <c>0</c>。
    /// </summary>
    /// <param name="key">效果键。</param>
    /// <param name="delta">层数变化量（正数为增加，负数为消耗/削减，0 保持不变）。</param>
    /// <param name="resultingStacks">调整后的剩余层数（不存在或已移除时为 <c>0</c>）。</param>
    /// <returns>目标效果存在并完成调整返回 <see langword="true" />；效果不存在返回 <see langword="false" />。</returns>
    public bool TryAdjustStacks(TKey key, int delta, out int resultingStacks)
    {
        if (!_indexByKey.TryGetValue(key, out var idx))
        {
            resultingStacks = 0;
            return false;
        }

        var entry = _entries[idx];
        if (delta == 0)
        {
            resultingStacks = entry.Stacks;
            return true;
        }

        var updated = (long)entry.Stacks + delta;
        if (updated <= 0)
        {
            RemoveAtSwapBack(idx);
            resultingStacks = 0;
            return true;
        }

        entry.Stacks = (int)Math.Min(updated, entry.MaxStacks);
        _entries[idx] = entry;
        _version = unchecked(_version + 1);
        resultingStacks = entry.Stacks;
        return true;
    }

    /// <summary>清空全部状态效果。</summary>
    public void Clear()
    {
        _entries.Clear();
        _indexByKey.Clear();
        _version = unchecked(_version + 1);
    }

    /// <summary>
    ///     推进全部活动状态效果，并在适当时机派发周期触发与过期回调。
    ///     稳态非重入调用复用内部键快照缓冲，不产生托管堆分配。
    /// </summary>
    /// <param name="deltaSeconds">推进的非负有限秒数。</param>
    /// <param name="onPeriodicTick">可选周期触发回调，参数为 <c>(效果键, 当前层数)</c>。</param>
    /// <param name="onExpired">可选过期回调，参数为到期效果键。</param>
    /// <returns>本次步进中过期的效果数量。</returns>
    public int Tick(
        double deltaSeconds,
        Action<TKey, int>? onPeriodicTick = null,
        Action<TKey>? onExpired = null)
    {
        ValidateNonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
        if (deltaSeconds == 0.0 || _entries.Count == 0)
        {
            return 0;
        }

        if (_isTicking)
        {
            return TickReentrant(deltaSeconds, onPeriodicTick, onExpired);
        }

        _isTicking = true;
        _tickKeySnapshot.Clear();
        if (_tickKeySnapshot.Capacity < _entries.Count)
        {
            _tickKeySnapshot.Capacity = _entries.Count;
        }

        for (var i = 0; i < _entries.Count; i++)
        {
            _tickKeySnapshot.Add(_entries[i].Key);
        }

        try
        {
            var expiredCount = 0;
            for (var i = 0; i < _tickKeySnapshot.Count; i++)
            {
                if (TickSingleEffect(_tickKeySnapshot[i], deltaSeconds, onPeriodicTick, onExpired))
                {
                    expiredCount++;
                }
            }

            return expiredCount;
        }
        finally
        {
            _tickKeySnapshot.Clear();
            _isTicking = false;
        }
    }

    private int TickReentrant(
        double deltaSeconds,
        Action<TKey, int>? onPeriodicTick,
        Action<TKey>? onExpired)
    {
        var count = _entries.Count;
        var rented = ArrayPool<TKey>.Shared.Rent(count);
        for (var i = 0; i < count; i++)
        {
            rented[i] = _entries[i].Key;
        }

        try
        {
            var expiredCount = 0;
            for (var i = 0; i < count; i++)
            {
                if (TickSingleEffect(rented[i], deltaSeconds, onPeriodicTick, onExpired))
                {
                    expiredCount++;
                }
            }

            return expiredCount;
        }
        finally
        {
            ArrayPool<TKey>.Shared.Return(rented, clearArray: RuntimeHelpers.IsReferenceOrContainsReferences<TKey>());
        }
    }

    private bool TickSingleEffect(
        TKey key,
        double deltaSeconds,
        Action<TKey, int>? onPeriodicTick,
        Action<TKey>? onExpired)
    {
        if (!_indexByKey.TryGetValue(key, out var idx))
        {
            return false;
        }

        var entry = _entries[idx];
        var instanceId = entry.InstanceId;
        var effectiveDelta = Math.Min(deltaSeconds, entry.Remaining);
        entry.Remaining -= deltaSeconds;
        if (entry.Interval > 0.0)
        {
            entry.IntervalAccumulator += effectiveDelta;
        }

        _entries[idx] = entry;
        _version = unchecked(_version + 1);

        while (entry.Interval > 0.0)
        {
            var tolerance = Math.Min(1e-12, entry.Interval * 1e-9);
            if (entry.IntervalAccumulator <= 0.0 || entry.IntervalAccumulator + tolerance < entry.Interval)
            {
                break;
            }

            entry.IntervalAccumulator = Math.Max(0.0, entry.IntervalAccumulator - entry.Interval);
            var tickStacks = entry.Stacks;
            _entries[idx] = entry;
            onPeriodicTick?.Invoke(key, tickStacks);

            if (!TryRefreshAfterPeriodicTick(key, instanceId, onExpired, out idx, out entry, out var expiredByDecay))
            {
                return expiredByDecay;
            }
        }

        if (entry.Remaining <= 0.0)
        {
            RemoveAtSwapBack(idx);
            onExpired?.Invoke(key);
            return true;
        }

        return false;
    }

    private bool TryRefreshAfterPeriodicTick(
        TKey key,
        long expectedInstanceId,
        Action<TKey>? onExpired,
        out int index,
        out EffectEntry entry,
        out bool expiredByDecay)
    {
        expiredByDecay = false;
        if (!_indexByKey.TryGetValue(key, out index))
        {
            entry = default;
            return false;
        }

        entry = _entries[index];
        if (entry.InstanceId != expectedInstanceId)
        {
            // 回调期间该键被移除并重新施加或替换，新效果实例不应承受旧实例的周期衰减或过期判定。
            return false;
        }

        if (entry.DecayStacksOnTick)
        {
            if (entry.MinStacksAfterDecay > 0)
            {
                if (entry.Stacks > entry.MinStacksAfterDecay)
                {
                    entry.Stacks--;
                    _entries[index] = entry;
                }
            }
            else
            {
                entry.Stacks--;
                if (entry.Stacks <= 0)
                {
                    RemoveAtSwapBack(index);
                    onExpired?.Invoke(key);
                    expiredByDecay = true;
                    return false;
                }

                _entries[index] = entry;
            }
        }

        return true;
    }

    /// <summary>判断指定状态效果当前是否处于激活状态。</summary>
    /// <param name="key">效果键。</param>
    /// <returns>处于激活状态返回 <see langword="true" />。</returns>
    public bool HasEffect(TKey key) => _indexByKey.ContainsKey(key);

    /// <summary>获取指定状态效果的当前叠加层数；不存在时返回 <c>0</c>。</summary>
    /// <param name="key">效果键。</param>
    /// <returns>当前层数。</returns>
    public int GetStacks(TKey key) => _indexByKey.TryGetValue(key, out var idx) ? _entries[idx].Stacks : 0;

    /// <summary>获取指定状态效果的剩余持续秒数；不存在时返回 <c>0</c>。</summary>
    /// <param name="key">效果键。</param>
    /// <returns>剩余秒数。</returns>
    public double GetRemaining(TKey key) => _indexByKey.TryGetValue(key, out var idx) ? _entries[idx].Remaining : 0.0;

    /// <summary>获取指定状态效果的周期衰减最低保留层数下限；不存在或未设置时返回 <c>0</c>。</summary>
    /// <param name="key">效果键。</param>
    /// <returns>最低保留层数下限。</returns>
    public int GetMinStacksAfterDecay(TKey key) =>
        _indexByKey.TryGetValue(key, out var idx) ? _entries[idx].MinStacksAfterDecay : 0;

    /// <summary>
    ///     零堆分配地遍历全部当前活动状态效果并回调 <paramref name="visitor" />。
    ///     遍历期间禁止对当前追踪器执行任何修改（如施加、移除、调层、清空、步进或恢复快照），
    ///     否则将通过版本守卫立即抛出 <see cref="InvalidOperationException" />。
    /// </summary>
    /// <typeparam name="TState">透传给回调的上下文状态类型。</typeparam>
    /// <param name="visitor">对每个活动效果快照执行的无状态回调。</param>
    /// <param name="state">透传给回调的上下文状态。</param>
    /// <exception cref="ArgumentNullException"><paramref name="visitor" /> 为空时抛出。</exception>
    /// <exception cref="InvalidOperationException">回调期间修改了当前追踪器时抛出。</exception>
    public void ForEachActive<TState>(Action<TimedEffectSnapshot<TKey>, TState> visitor, TState state)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        var expectedVersion = _version;
        var count = _entries.Count;
        for (var i = 0; i < count; i++)
        {
            visitor(CreateSnapshot(_entries[i]), state);
            if (_version != expectedVersion)
            {
                throw new InvalidOperationException(
                    "TimedEffectTracker was modified during ForEachActive enumeration.");
            }
        }
    }

    /// <summary>
    ///     零堆分配地将当前活动状态效果快照复制到调用方提供的目标切片（写满即停止）。
    /// </summary>
    /// <param name="destination">接收快照的调用方切片。</param>
    /// <returns>实际写入 <paramref name="destination" /> 的快照数量。</returns>
    public int CopyActiveTo(Span<TimedEffectSnapshot<TKey>> destination)
    {
        var count = Math.Min(_entries.Count, destination.Length);
        for (var i = 0; i < count; i++)
        {
            destination[i] = CreateSnapshot(_entries[i]);
        }

        return count;
    }

    /// <summary>导出当前全部活动状态效果的可序列化快照。</summary>
    /// <returns>状态效果快照数组。</returns>
    public TimedEffectSnapshot<TKey>[] CaptureState()
    {
        if (_entries.Count == 0)
        {
            return [];
        }

        var result = new TimedEffectSnapshot<TKey>[_entries.Count];
        for (var i = 0; i < _entries.Count; i++)
        {
            result[i] = CreateSnapshot(_entries[i]);
        }

        return result;
    }

    private static TimedEffectSnapshot<TKey> CreateSnapshot(EffectEntry e)
    {
        return new TimedEffectSnapshot<TKey>(
            e.Key,
            e.Stacks,
            e.MaxStacks,
            e.Remaining,
            e.Interval,
            e.IntervalAccumulator)
        {
            DecayStacksOnTick = e.DecayStacksOnTick,
            MinStacksAfterDecay = e.MinStacksAfterDecay,
        };
    }

    /// <summary>
    ///     从快照恢复全部活动状态效果。
    ///     若快照中存在重复键，则按确定性末项覆盖规则去重，确保内部索引与列表始终保持一对一映射；
    ///     任何空键都会在修改当前状态前被拒绝。
    /// </summary>
    /// <param name="snapshots">待恢复的状态快照集合。</param>
    public void RestoreState(ReadOnlySpan<TimedEffectSnapshot<TKey>> snapshots)
    {
        for (var i = 0; i < snapshots.Length; i++)
        {
            if (snapshots[i].Key is null)
            {
                throw new ArgumentException("Timed effect snapshot contains a null key.", nameof(snapshots));
            }
        }

        Clear();
        for (var i = 0; i < snapshots.Length; i++)
        {
            var s = snapshots[i];
            if (!double.IsFinite(s.RemainingSeconds) || s.RemainingSeconds <= 0.0)
            {
                continue;
            }

            var maxStacks = Math.Max(1, s.MaxStacks);
            var stacks = Math.Clamp(s.Stacks, 1, maxStacks);
            var interval = double.IsFinite(s.IntervalSeconds) && s.IntervalSeconds >= MinimumIntervalSeconds
                ? s.IntervalSeconds
                : 0.0;
            var acc = interval > 0.0 && double.IsFinite(s.IntervalAccumulatorSeconds) && s.IntervalAccumulatorSeconds > 0.0
                ? s.IntervalAccumulatorSeconds
                : 0.0;
            var entry = new EffectEntry
            {
                Key = s.Key,
                InstanceId = ++_nextInstanceId,
                Stacks = stacks,
                MaxStacks = maxStacks,
                Remaining = s.RemainingSeconds,
                Interval = interval,
                IntervalAccumulator = acc,
                DecayStacksOnTick = s.DecayStacksOnTick,
                MinStacksAfterDecay = Math.Clamp(s.MinStacksAfterDecay, 0, maxStacks),
            };

            if (_indexByKey.TryGetValue(s.Key, out var existingIndex))
            {
                _entries[existingIndex] = entry;
            }
            else
            {
                _indexByKey[s.Key] = _entries.Count;
                _entries.Add(entry);
            }
        }
    }

    private void RemoveAtSwapBack(int index)
    {
        var removedKey = _entries[index].Key;
        var lastIndex = _entries.Count - 1;
        if (index != lastIndex)
        {
            var moved = _entries[lastIndex];
            _entries[index] = moved;
            _indexByKey[moved.Key] = index;
        }

        _entries.RemoveAt(lastIndex);
        _indexByKey.Remove(removedKey);
        _version = unchecked(_version + 1);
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
}
