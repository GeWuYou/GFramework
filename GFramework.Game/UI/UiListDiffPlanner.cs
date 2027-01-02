// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.UI;

/// <summary>
///     纯 C# 确定性键值列表增量 diff 规划器（零反射、AOT 兼容）：
///     比较旧键序列与新键序列，规划最小化的移除、新增、复用与基于最长递增子序列（LIS）的重排操作，
///     供对象池化列表控件增量同步子节点，避免整表销毁重建。
/// </summary>
/// <typeparam name="TKey">项的唯一键类型。</typeparam>
/// <param name="comparer">可选键相等比较器；为空时使用 <see cref="EqualityComparer{T}.Default" />。</param>
public sealed class UiListDiffPlanner<TKey>(IEqualityComparer<TKey>? comparer = null)
    where TKey : notnull
{
    private readonly IEqualityComparer<TKey> _comparer = comparer ?? EqualityComparer<TKey>.Default;

    /// <summary>获取当前规划器使用的键比较器。</summary>
    public IEqualityComparer<TKey> Comparer => _comparer;

    /// <summary>计算从 <paramref name="previousKeys" /> 迁移到 <paramref name="nextKeys" /> 的确定性增量更新计划。</summary>
    /// <param name="previousKeys">当前已展示的键序列（键必须唯一）。</param>
    /// <param name="nextKeys">目标键序列（键必须唯一）。</param>
    /// <returns>包含移除、新增、复用与最小重排步骤的 <see cref="UiListDiffPlan{TKey}" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="previousKeys" /> 或 <paramref name="nextKeys" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException">任一输入序列中存在重复键时抛出。</exception>
    public UiListDiffPlan<TKey> Plan(IReadOnlyList<TKey> previousKeys, IReadOnlyList<TKey> nextKeys)
    {
        ArgumentNullException.ThrowIfNull(previousKeys);
        ArgumentNullException.ThrowIfNull(nextKeys);

        var prevIndexMap = BuildUniqueIndexMap(previousKeys, nameof(previousKeys));
        var nextIndexMap = BuildUniqueIndexMap(nextKeys, nameof(nextKeys));

        var removed = CollectRemoved(previousKeys, nextIndexMap);
        var (added, reused, targetOrder) = CollectAddedAndReused(nextKeys, prevIndexMap);
        var reordered = ComputeMinimalReorders(reused);

        return new UiListDiffPlan<TKey>(removed, added, reused, reordered, targetOrder);
    }

    private Dictionary<TKey, int> BuildUniqueIndexMap(IReadOnlyList<TKey> keys, string paramName)
    {
        var map = new Dictionary<TKey, int>(keys.Count, _comparer);
        for (var i = 0; i < keys.Count; i++)
        {
            var key = keys[i];
            if (!map.TryAdd(key, i))
            {
                throw new ArgumentException(
                    string.Create(CultureInfo.InvariantCulture, $"Duplicate key '{key}' detected at index {i}."),
                    paramName);
            }
        }

        return map;
    }

    private static List<UiListRemoveEntry<TKey>> CollectRemoved(
        IReadOnlyList<TKey> previousKeys,
        Dictionary<TKey, int> nextIndexMap)
    {
        var removed = new List<UiListRemoveEntry<TKey>>();
        for (var i = 0; i < previousKeys.Count; i++)
        {
            var key = previousKeys[i];
            if (!nextIndexMap.ContainsKey(key))
            {
                removed.Add(new UiListRemoveEntry<TKey>(key, i));
            }
        }

        return removed;
    }

    private static (List<UiListAddEntry<TKey>> Added, List<UiListReuseEntry<TKey>> Reused, TKey[] TargetOrder)
        CollectAddedAndReused(
            IReadOnlyList<TKey> nextKeys,
            Dictionary<TKey, int> prevIndexMap)
    {
        var added = new List<UiListAddEntry<TKey>>();
        var reused = new List<UiListReuseEntry<TKey>>();
        var targetOrder = new TKey[nextKeys.Count];

        for (var i = 0; i < nextKeys.Count; i++)
        {
            var key = nextKeys[i];
            targetOrder[i] = key;
            if (prevIndexMap.TryGetValue(key, out var prevIdx))
            {
                reused.Add(new UiListReuseEntry<TKey>(key, prevIdx, i));
            }
            else
            {
                added.Add(new UiListAddEntry<TKey>(key, i));
            }
        }

        return (added, reused, targetOrder);
    }

    private static List<UiListMoveEntry<TKey>> ComputeMinimalReorders(List<UiListReuseEntry<TKey>> reused)
    {
        var count = reused.Count;
        if (count <= 1)
        {
            return [];
        }

        var isStrictlyIncreasing = true;
        for (var i = 1; i < count; i++)
        {
            if (reused[i].PreviousIndex < reused[i - 1].PreviousIndex)
            {
                isStrictlyIncreasing = false;
                break;
            }
        }

        if (isStrictlyIncreasing)
        {
            return [];
        }

        var inLis = MarkLongestIncreasingSubsequence(reused);
        var moves = new List<UiListMoveEntry<TKey>>();
        for (var i = 0; i < count; i++)
        {
            if (!inLis[i])
            {
                var entry = reused[i];
                moves.Add(new UiListMoveEntry<TKey>(entry.Key, entry.PreviousIndex, entry.NewIndex));
            }
        }

        return moves;
    }

    private static bool[] MarkLongestIncreasingSubsequence(List<UiListReuseEntry<TKey>> reused)
    {
        var count = reused.Count;
        var tailIndices = new int[count];
        var predecessor = new int[count];
        var length = 0;

        for (var i = 0; i < count; i++)
        {
            var value = reused[i].PreviousIndex;
            var low = 0;
            var high = length;
            while (low < high)
            {
                var mid = low + ((high - low) / 2);
                if (reused[tailIndices[mid]].PreviousIndex < value)
                {
                    low = mid + 1;
                }
                else
                {
                    high = mid;
                }
            }

            predecessor[i] = low > 0 ? tailIndices[low - 1] : -1;
            tailIndices[low] = i;
            if (low == length)
            {
                length++;
            }
        }

        var inLis = new bool[count];
        for (var k = tailIndices[length - 1]; k >= 0; k = predecessor[k])
        {
            inLis[k] = true;
        }

        return inLis;
    }
}

/// <summary>
///     <see cref="UiListDiffPlanner{TKey}" /> 的静态便捷入口。
/// </summary>
public static class UiListDiffPlanner
{
    /// <summary>计算两个键序列之间的确定性列表增量更新计划。</summary>
    /// <typeparam name="TKey">项的唯一键类型。</typeparam>
    /// <param name="previousKeys">当前已展示的键序列。</param>
    /// <param name="nextKeys">目标键序列。</param>
    /// <param name="comparer">可选键相等比较器。</param>
    /// <returns>增量更新计划。</returns>
    public static UiListDiffPlan<TKey> Plan<TKey>(
        IReadOnlyList<TKey> previousKeys,
        IReadOnlyList<TKey> nextKeys,
        IEqualityComparer<TKey>? comparer = null)
        where TKey : notnull =>
        new UiListDiffPlanner<TKey>(comparer).Plan(previousKeys, nextKeys);
}
