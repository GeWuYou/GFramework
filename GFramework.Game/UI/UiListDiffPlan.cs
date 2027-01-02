// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.UI;

/// <summary>
///     表示 <see cref="UiListDiffPlanner{TKey}" /> 生成的确定性列表增量更新计划：
///     包含移除列表、新增列表、复用列表、最小相对重排移动列表与目标键顺序。
/// </summary>
/// <typeparam name="TKey">项的唯一键类型。</typeparam>
public sealed class UiListDiffPlan<TKey>
    where TKey : notnull
{
    internal UiListDiffPlan(
        IReadOnlyList<UiListRemoveEntry<TKey>> removed,
        IReadOnlyList<UiListAddEntry<TKey>> added,
        IReadOnlyList<UiListReuseEntry<TKey>> reused,
        IReadOnlyList<UiListMoveEntry<TKey>> reordered,
        IReadOnlyList<TKey> targetOrder)
    {
        Removed = removed;
        Added = added;
        Reused = reused;
        Reordered = reordered;
        TargetOrder = targetOrder;
    }

    /// <summary>获取本次更新需要移除的项集合（按旧索引升序）。</summary>
    public IReadOnlyList<UiListRemoveEntry<TKey>> Removed
    {
        get;
    }

    /// <summary>获取本次更新需要新增的项集合（按新索引升序）。</summary>
    public IReadOnlyList<UiListAddEntry<TKey>> Added
    {
        get;
    }

    /// <summary>获取本次更新可原地复用的既有项集合（按新索引升序）。</summary>
    public IReadOnlyList<UiListReuseEntry<TKey>> Reused
    {
        get;
    }

    /// <summary>
    ///     获取在保留相对有序最长子序列（LIS）后仍需重排移动的复用项集合（按目标索引升序）。
    ///     纯粹在头部或中间插入/删除元素不会将未改变相对顺序的既有项误判为重排。
    /// </summary>
    public IReadOnlyList<UiListMoveEntry<TKey>> Reordered
    {
        get;
    }

    /// <summary>获取更新完成后的目标键顺序快照。</summary>
    public IReadOnlyList<TKey> TargetOrder
    {
        get;
    }

    /// <summary>获取本次 diff 是否包含任何结构或顺序变更。</summary>
    public bool HasChanges => Removed.Count > 0 || Added.Count > 0 || Reordered.Count > 0;

    /// <summary>获取复用项之间是否发生了相对顺序重排。</summary>
    public bool OrderChanged => Reordered.Count > 0;
}
