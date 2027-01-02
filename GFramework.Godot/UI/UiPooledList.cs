// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.UI;

namespace GFramework.Godot.UI;

/// <summary>
///     基于 <see cref="UiListDiffPlanner{TKey}" /> 的对象池化 Godot 列表管理器：
///     在数据列表更新时复用已挂载行节点与离屏空闲节点池，按最小 diff 执行增量新增、原地重绑、重排与回收，
///     消除整表 <c>QueueFree()</c> 与重复重建造成的布局抖动与 GC 压力。
/// </summary>
/// <typeparam name="TKey">行项的唯一键类型。</typeparam>
/// <typeparam name="TItem">行项的数据模型类型。</typeparam>
/// <typeparam name="TRow">复用的行控件节点类型。</typeparam>
[ExcludeFromCodeCoverage(Justification = "Orchestrates live Godot Container and Control node hierarchy.")]
public sealed class UiPooledList<TKey, TItem, TRow> : IDisposable
    where TKey : notnull
    where TRow : Control
{
    private readonly Container _container;
    private readonly PooledListEngine<TKey, TItem, TRow> _engine;

    /// <summary>初始化对象池化列表管理器。</summary>
    /// <param name="container">承载行控件的宿主 <see cref="Container" />。</param>
    /// <param name="keySelector">从数据项提取唯一键的委托。</param>
    /// <param name="createRow">当对象池为空时创建新行控件的工厂委托。</param>
    /// <param name="bindRow">将数据项与目标索引绑定至行控件的更新委托。</param>
    /// <param name="resetRow">可选行控件归还对象池前的状态重置委托。</param>
    /// <param name="keyComparer">可选键相等比较器。</param>
    /// <param name="maxPoolSize">对象池保留的离屏空闲节点上限（默认 <c>64</c>，设为 <c>0</c> 表示不缓存空闲节点）。</param>
    public UiPooledList(
        Container container,
        Func<TItem, TKey> keySelector,
        Func<TRow> createRow,
        Action<TRow, TItem, int> bindRow,
        Action<TRow>? resetRow = null,
        IEqualityComparer<TKey>? keyComparer = null,
        int maxPoolSize = 64)
    {
        ArgumentNullException.ThrowIfNull(container);
        ArgumentNullException.ThrowIfNull(keySelector);
        ArgumentNullException.ThrowIfNull(createRow);
        ArgumentNullException.ThrowIfNull(bindRow);

        _container = container;
        _engine = new PooledListEngine<TKey, TItem, TRow>(
            keySelector,
            createRow,
            bindRow,
            resetRow,
            attachRow: AttachRowToContainer,
            detachRow: DetachRowFromContainer,
            moveRow: MoveRowInContainer,
            destroyRow: DestroyRowSafely,
            isRowValid: static row => GodotObject.IsInstanceValid(row) && !row.IsQueuedForDeletion(),
            keyComparer,
            maxPoolSize);
    }

    /// <summary>获取当前已挂载展示的活跃行数量。</summary>
    public int ActiveCount => _engine.ActiveCount;

    /// <summary>获取当前缓存于空闲对象池中的离屏行节点数量。</summary>
    public int PooledCount => _engine.PooledCount;

    /// <summary>获取或设置对象池保留的最大空闲行节点数量（调低时立即裁剪多余空闲节点）。</summary>
    public int MaxPoolSize
    {
        get => _engine.MaxPoolSize;
        set => _engine.MaxPoolSize = value;
    }

    /// <summary>获取当前活跃行对应的有序键独立快照副本（不受后续同步或清空影响）。</summary>
    public IReadOnlyList<TKey> ActiveKeys => _engine.ActiveKeys;

    /// <summary>使用 <see cref="UiListDiffPlanner{TKey}" /> 将宿主容器中的行控件增量同步至最新数据集合。</summary>
    /// <param name="items">目标数据项列表（键必须唯一）。</param>
    /// <returns>本次同步执行的确定性增量更新计划。</returns>
    public UiListDiffPlan<TKey> Sync(IReadOnlyList<TItem> items) => _engine.Sync(items);

    /// <summary>按唯一键查找当前处于活跃展示状态的行控件。</summary>
    /// <param name="key">目标行键。</param>
    /// <param name="row">找到的活跃行控件。</param>
    /// <returns>存在有效活跃行控件时返回 <see langword="true" />。</returns>
    public bool TryGetActiveRow(TKey key, [NotNullWhen(true)] out TRow? row) =>
        _engine.TryGetActiveRow(key, out row);

    /// <summary>移除全部活跃行并按 <see cref="MaxPoolSize" /> 归还对象池（超出上限部分安全销毁）。</summary>
    public void Clear() => _engine.Clear();

    /// <summary>立即释放对象池中全部离屏空闲行节点。</summary>
    public void ClearPool() => _engine.ClearPool();

    /// <inheritdoc />
    public void Dispose() => _engine.Dispose();

    private void AttachRowToContainer(TRow row)
    {
        if (!GodotObject.IsInstanceValid(_container) || !GodotObject.IsInstanceValid(row))
        {
            return;
        }

        row.Visible = true;
        if (row.GetParent() != _container)
        {
            row.GetParent()?.RemoveChild(row);
            _container.AddChild(row);
        }
    }

    private void DetachRowFromContainer(TRow row)
    {
        if (!GodotObject.IsInstanceValid(row))
        {
            return;
        }

        row.Visible = false;
        if (GodotObject.IsInstanceValid(_container) && row.GetParent() == _container)
        {
            _container.RemoveChild(row);
        }
    }

    private void MoveRowInContainer(TRow row, int targetIndex)
    {
        if (!GodotObject.IsInstanceValid(_container) ||
            !GodotObject.IsInstanceValid(row) ||
            row.GetParent() != _container)
        {
            return;
        }

        if (row.GetIndex() != targetIndex)
        {
            _container.MoveChild(row, targetIndex);
        }
    }

    private void DestroyRowSafely(TRow row)
    {
        if (!GodotObject.IsInstanceValid(row) || row.IsQueuedForDeletion())
        {
            return;
        }

        row.Visible = false;
        var wasInTree = row.IsInsideTree();
        if (row.GetParent() is { } parent && GodotObject.IsInstanceValid(parent))
        {
            parent.RemoveChild(row);
        }

        if (wasInTree || (GodotObject.IsInstanceValid(_container) && _container.IsInsideTree()))
        {
            row.QueueFree();
        }
        else
        {
            row.Free();
        }
    }
}
