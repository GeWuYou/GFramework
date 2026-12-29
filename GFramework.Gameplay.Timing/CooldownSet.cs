// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Timing;

/// <summary>
///     纯 C# 确定性冷却集合管理器：统一管理技能、动作或交互冷却的启动、延长、缩减、进度查询、批量步进与快照恢复。
/// </summary>
/// <typeparam name="TKey">冷却键类型（如技能 ID 字符串或枚举）。</typeparam>
/// <param name="comparer">可选键比较器；为空时使用默认比较器。</param>
/// <remarks>
///     该类型不提供内部锁，约定在所属模拟会话线程驱动；稳态 <see cref="Tick" /> 复用内部列表，不产生托管堆分配。
/// </remarks>
public sealed class CooldownSet<TKey>(IEqualityComparer<TKey>? comparer = null)
    where TKey : notnull
{
    private readonly Dictionary<TKey, int> _indexByKey = new(comparer);
    private readonly List<CooldownEntry> _entries = [];

    private struct CooldownEntry
    {
        public TKey Key;
        public double Remaining;
        public double Total;
    }

    /// <summary>获取当前仍在冷却中的条目数量。</summary>
    public int ActiveCount => _entries.Count;

    /// <summary>启动或重置指定键的冷却时长；若 <paramref name="durationSeconds" /> 小于等于 0 则立即清除该冷却。</summary>
    /// <param name="key">冷却键。</param>
    /// <param name="durationSeconds">冷却总秒数（必须为有限数）。</param>
    public void Start(TKey key, double durationSeconds)
    {
        ValidateFinite(durationSeconds, nameof(durationSeconds));
        if (durationSeconds <= 0.0)
        {
            Clear(key);
            return;
        }

        if (_indexByKey.TryGetValue(key, out var idx))
        {
            _entries[idx] = new CooldownEntry { Key = key, Remaining = durationSeconds, Total = durationSeconds };
            return;
        }

        _indexByKey[key] = _entries.Count;
        _entries.Add(new CooldownEntry { Key = key, Remaining = durationSeconds, Total = durationSeconds });
    }

    /// <summary>仅当新冷却时长大于当前剩余冷却时更新，避免短冷却覆盖长冷却。</summary>
    /// <param name="key">冷却键。</param>
    /// <param name="durationSeconds">期望最小冷却秒数。</param>
    public void StartOrExtend(TKey key, double durationSeconds)
    {
        ValidateFinite(durationSeconds, nameof(durationSeconds));
        if (durationSeconds <= 0.0)
        {
            return;
        }

        if (_indexByKey.TryGetValue(key, out var idx))
        {
            var current = _entries[idx];
            if (durationSeconds > current.Remaining)
            {
                current.Remaining = durationSeconds;
                current.Total = Math.Max(current.Total, durationSeconds);
                _entries[idx] = current;
            }

            return;
        }

        Start(key, durationSeconds);
    }

    /// <summary>缩减指定键的剩余冷却时间；减至 0 或以下时自动移除冷却。</summary>
    /// <param name="key">冷却键。</param>
    /// <param name="deltaSeconds">要减少的非负有限秒数。</param>
    /// <returns>若该冷却因此次缩减而就绪则返回 <see langword="true" />。</returns>
    public bool Reduce(TKey key, double deltaSeconds)
    {
        ValidateNonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
        if (!_indexByKey.TryGetValue(key, out var idx))
        {
            return false;
        }

        var entry = _entries[idx];
        entry.Remaining -= deltaSeconds;
        if (entry.Remaining <= 0.0)
        {
            RemoveAtSwapBack(idx);
            return true;
        }

        _entries[idx] = entry;
        return false;
    }

    /// <summary>立即清除指定键的冷却。</summary>
    /// <param name="key">冷却键。</param>
    /// <returns>原本处于冷却中并被移除返回 <see langword="true" />。</returns>
    public bool Clear(TKey key)
    {
        if (!_indexByKey.TryGetValue(key, out var idx))
        {
            return false;
        }

        RemoveAtSwapBack(idx);
        return true;
    }

    /// <summary>清空全部活动冷却。</summary>
    public void ClearAll()
    {
        _entries.Clear();
        _indexByKey.Clear();
    }

    /// <summary>推进全部活动冷却并返回本次到期的冷却数量。</summary>
    /// <param name="deltaSeconds">推进的非负有限秒数。</param>
    /// <param name="expiredKeys">可选输出集合；若提供则追加本次到期的冷却键。</param>
    /// <returns>本次步进中到期的冷却条目数量。</returns>
    public int Tick(double deltaSeconds, ICollection<TKey>? expiredKeys = null)
    {
        ValidateNonNegativeFinite(deltaSeconds, nameof(deltaSeconds));
        if (deltaSeconds == 0.0 || _entries.Count == 0)
        {
            return 0;
        }

        var expiredCount = 0;
        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            var entry = _entries[i];
            entry.Remaining -= deltaSeconds;
            if (entry.Remaining <= 0.0)
            {
                expiredKeys?.Add(entry.Key);
                RemoveAtSwapBack(i);
                expiredCount++;
            }
            else
            {
                _entries[i] = entry;
            }
        }

        return expiredCount;
    }

    /// <summary>判断指定键是否已就绪（无活动冷却）。</summary>
    /// <param name="key">冷却键。</param>
    /// <returns>未在冷却中返回 <see langword="true" />。</returns>
    public bool IsReady(TKey key) => !_indexByKey.ContainsKey(key);

    /// <summary>获取指定键的当前剩余冷却秒数；已就绪时返回 <c>0</c>。</summary>
    /// <param name="key">冷却键。</param>
    /// <returns>剩余秒数。</returns>
    public double GetRemaining(TKey key) => _indexByKey.TryGetValue(key, out var idx) ? _entries[idx].Remaining : 0.0;

    /// <summary>获取指定键的归一化冷却完成进度（<c>0</c> 表示刚开始冷却，<c>1</c> 表示已完全就绪）。</summary>
    /// <param name="key">冷却键。</param>
    /// <returns>位于 <c>[0, 1]</c> 的进度值。</returns>
    public double GetNormalizedProgress(TKey key)
    {
        if (!_indexByKey.TryGetValue(key, out var idx))
        {
            return 1.0;
        }

        var entry = _entries[idx];
        return entry.Total > 0.0 ? Math.Clamp(1.0 - (entry.Remaining / entry.Total), 0.0, 1.0) : 1.0;
    }

    /// <summary>导出全部活动冷却的可序列化快照。</summary>
    /// <returns>冷却快照数组。</returns>
    public CooldownSnapshot<TKey>[] CaptureState()
    {
        if (_entries.Count == 0)
        {
            return [];
        }

        var result = new CooldownSnapshot<TKey>[_entries.Count];
        for (var i = 0; i < _entries.Count; i++)
        {
            var e = _entries[i];
            result[i] = new CooldownSnapshot<TKey>(e.Key, e.Remaining, e.Total);
        }

        return result;
    }

    /// <summary>从先前导出的冷却快照恢复全部活动冷却状态。</summary>
    /// <param name="snapshots">待恢复的快照集合。</param>
    public void RestoreState(ReadOnlySpan<CooldownSnapshot<TKey>> snapshots)
    {
        ClearAll();
        for (var i = 0; i < snapshots.Length; i++)
        {
            var s = snapshots[i];
            ValidateFinite(s.RemainingSeconds, nameof(snapshots));
            ValidateFinite(s.TotalSeconds, nameof(snapshots));
            if (s.RemainingSeconds <= 0.0)
            {
                continue;
            }

            var total = Math.Max(s.RemainingSeconds, s.TotalSeconds);
            if (_indexByKey.TryGetValue(s.Key, out var idx))
            {
                _entries[idx] = new CooldownEntry { Key = s.Key, Remaining = s.RemainingSeconds, Total = total };
            }
            else
            {
                _indexByKey[s.Key] = _entries.Count;
                _entries.Add(new CooldownEntry { Key = s.Key, Remaining = s.RemainingSeconds, Total = total });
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
    }

    private static void ValidateFinite(double value, string paramName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Duration must be finite.");
        }
    }

    private static void ValidateNonNegativeFinite(double value, string paramName)
    {
        if (!double.IsFinite(value) || value < 0.0)
        {
            throw new ArgumentOutOfRangeException(paramName, value, "Delta seconds must be finite and non-negative.");
        }
    }
}
