// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using GFramework.Game.UI;

namespace GFramework.Godot.UI;

/// <summary>
///     纯托管对象池化列表增量编排引擎（供 <see cref="UiPooledList{TKey, TItem, TRow}" /> 复用及纯单元测试验证）：
///     以 <see cref="UiListDiffPlanner{TKey}" /> 驱动增量移除、对象池复用、基于 LIS 的最小移动重排与异常安全追踪，
///     并在 <see cref="Dispose" /> 时完整释放全部活跃行与池内空闲行。
/// </summary>
/// <typeparam name="TKey">行项的唯一键类型。</typeparam>
/// <typeparam name="TItem">行项的数据模型类型。</typeparam>
/// <typeparam name="TRow">复用的行控件或抽象行对象类型。</typeparam>
internal sealed class PooledListEngine<TKey, TItem, TRow> : IDisposable
    where TKey : notnull
    where TRow : class
{
    private readonly Func<TItem, TKey> _keySelector;
    private readonly Func<TRow> _createRow;
    private readonly Action<TRow, TItem, int> _bindRow;
    private readonly Action<TRow>? _resetRow;
    private readonly Action<TRow> _attachRow;
    private readonly Action<TRow> _detachRow;
    private readonly Action<TRow, int> _moveRow;
    private readonly Action<TRow> _destroyRow;
    private readonly Func<TRow, bool> _isRowValid;
    private readonly IEqualityComparer<TKey> _keyComparer;
    private readonly UiListDiffPlanner<TKey> _planner;
    private readonly Dictionary<TKey, TRow> _activeRows;
    private readonly List<TKey> _activeKeys = [];
    private readonly Stack<TRow> _pool = [];
    private int _maxPoolSize;
    private bool _disposed;

    /// <summary>初始化对象池化列表增量编排引擎。</summary>
    /// <param name="keySelector">从数据项提取唯一键的委托。</param>
    /// <param name="createRow">当空闲对象池为空时创建新行的工厂委托。</param>
    /// <param name="bindRow">将数据项与目标索引绑定至行对象的更新委托。</param>
    /// <param name="resetRow">可选行对象归还池或销毁前的状态清理委托。</param>
    /// <param name="attachRow">将行对象附加到宿主容器尾部的委托。</param>
    /// <param name="detachRow">将行对象从宿主容器卸载以备池化的委托。</param>
    /// <param name="moveRow">将已附加行对象移动到指定容器索引的委托。</param>
    /// <param name="destroyRow">永久销毁行对象的委托（用于超池上限、清空池与 <see cref="Dispose" />）。</param>
    /// <param name="isRowValid">判定行对象实例是否仍有效且未销毁的谓词。</param>
    /// <param name="keyComparer">可选键相等比较器；为空时使用 <see cref="EqualityComparer{T}.Default" />。</param>
    /// <param name="maxPoolSize">对象池保留的最大离屏空闲行数量（默认 <c>64</c>，不得为负数）。</param>
    public PooledListEngine(
        Func<TItem, TKey> keySelector,
        Func<TRow> createRow,
        Action<TRow, TItem, int> bindRow,
        Action<TRow>? resetRow,
        Action<TRow> attachRow,
        Action<TRow> detachRow,
        Action<TRow, int> moveRow,
        Action<TRow> destroyRow,
        Func<TRow, bool> isRowValid,
        IEqualityComparer<TKey>? keyComparer = null,
        int maxPoolSize = 64)
    {
        ArgumentNullException.ThrowIfNull(keySelector);
        ArgumentNullException.ThrowIfNull(createRow);
        ArgumentNullException.ThrowIfNull(bindRow);
        ArgumentNullException.ThrowIfNull(attachRow);
        ArgumentNullException.ThrowIfNull(detachRow);
        ArgumentNullException.ThrowIfNull(moveRow);
        ArgumentNullException.ThrowIfNull(destroyRow);
        ArgumentNullException.ThrowIfNull(isRowValid);
        ArgumentOutOfRangeException.ThrowIfNegative(maxPoolSize);

        _keyComparer = keyComparer ?? EqualityComparer<TKey>.Default;
        _keySelector = keySelector;
        _createRow = createRow;
        _bindRow = bindRow;
        _resetRow = resetRow;
        _attachRow = attachRow;
        _detachRow = detachRow;
        _moveRow = moveRow;
        _destroyRow = destroyRow;
        _isRowValid = isRowValid;
        _planner = new UiListDiffPlanner<TKey>(_keyComparer);
        _activeRows = new Dictionary<TKey, TRow>(_keyComparer);
        _maxPoolSize = maxPoolSize;
    }

    /// <summary>获取当前已挂载展示的活跃行数量。</summary>
    public int ActiveCount => _activeRows.Count;

    /// <summary>获取当前保留在空闲对象池中的离屏行数量。</summary>
    public int PooledCount => _pool.Count;

    /// <summary>获取或设置对象池保留的最大空闲行数量；调低时立即销毁超出上限的空闲行。</summary>
    public int MaxPoolSize
    {
        get => _maxPoolSize;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _maxPoolSize = value;
            TrimPoolToLimit();
        }
    }

    /// <summary>获取当前与宿主容器顺序一致的活跃行键独立快照副本（不受后续 <see cref="Sync" /> 或 <see cref="Clear" /> 变更影响）。</summary>
    public IReadOnlyList<TKey> ActiveKeys => [.. _activeKeys];

    /// <summary>
    ///     按 <see cref="UiListDiffPlanner{TKey}" /> 将宿主容器增量同步至最新数据集合：
    ///     实时保持活跃键表与容器挂载状态同步（即便绑定回调抛出异常也不会遗失行追踪），
    ///     并仅对非最长递增子序列（LIS）项执行最小化排位移动。
    /// </summary>
    /// <param name="items">目标数据项集合（键必须唯一）。</param>
    /// <returns>本次同步执行的确定性增量更新计划。</returns>
    public UiListDiffPlan<TKey> Sync(IReadOnlyList<TItem> items)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(items);

        var nextKeys = new TKey[items.Count];
        for (var i = 0; i < items.Count; i++)
        {
            nextKeys[i] = _keySelector(items[i]);
        }

        var plan = _planner.Plan(_activeKeys, nextKeys);
        RecycleRemovedRows(plan.Removed);
        AcquireAddedRows(plan.Added);
        var replacedKeys = EnsureActiveRowsValid(plan.TargetOrder);
        ReorderRowsMinimally(plan, replacedKeys);
        BindRows(items, plan.TargetOrder);
        return plan;
    }

    /// <summary>按唯一键查找当前处于活跃展示状态的有效行对象。</summary>
    /// <param name="key">目标行键。</param>
    /// <param name="row">查找到的活跃行对象。</param>
    /// <returns>存在有效活跃行对象时返回 <see langword="true" />。</returns>
    public bool TryGetActiveRow(TKey key, [NotNullWhen(true)] out TRow? row)
    {
        if (_activeRows.TryGetValue(key, out var existing) && _isRowValid(existing))
        {
            row = existing;
            return true;
        }

        row = null;
        return false;
    }

    /// <summary>卸载全部活跃行并按 <see cref="MaxPoolSize" /> 归还对象池（超出上限部分直接销毁）。</summary>
    public void Clear()
    {
        if (_activeKeys.Count == 0 && _activeRows.Count == 0)
        {
            return;
        }

        for (var i = _activeKeys.Count - 1; i >= 0; i--)
        {
            var key = _activeKeys[i];
            _activeKeys.RemoveAt(i);
            if (_activeRows.Remove(key, out var row))
            {
                ReleaseRow(row);
            }
        }

        if (_activeRows.Count > 0)
        {
            TRow[] remaining = [.. _activeRows.Values];
            _activeRows.Clear();
            for (var i = 0; i < remaining.Length; i++)
            {
                ReleaseRow(remaining[i]);
            }
        }
    }

    /// <summary>立即销毁对象池中全部离屏空闲行对象。</summary>
    public void ClearPool()
    {
        while (_pool.Count > 0)
        {
            var row = _pool.Pop();
            if (_isRowValid(row))
            {
                _destroyRow(row);
            }
        }
    }

    /// <summary>
    ///     幂等释放列表引擎：先重置并销毁全部仍在活跃展示中的行（避免宿主容器存活时残留可见控件），
    ///     再销毁对象池中的全部空闲行，此后禁止继续调用 <see cref="Sync" />。
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            DestroyAllActiveRows();
        }
        finally
        {
            ClearPool();
        }
    }

    private void DestroyAllActiveRows()
    {
        if (_activeRows.Count == 0 && _activeKeys.Count == 0)
        {
            return;
        }

        TRow[] snapshot = [.. _activeRows.Values];
        _activeRows.Clear();
        _activeKeys.Clear();
        Exception? firstException = null;
        for (var i = 0; i < snapshot.Length; i++)
        {
            var row = snapshot[i];
            if (!_isRowValid(row))
            {
                continue;
            }

            try
            {
                _resetRow?.Invoke(row);
            }
            catch (Exception ex)
            {
                firstException ??= ex;
            }
            finally
            {
                _detachRow(row);
                _destroyRow(row);
            }
        }

        if (firstException is not null)
        {
            ExceptionDispatchInfo.Capture(firstException).Throw();
        }
    }

    private void RecycleRemovedRows(IReadOnlyList<UiListRemoveEntry<TKey>> removed)
    {
        for (var i = removed.Count - 1; i >= 0; i--)
        {
            var key = removed[i].Key;
            RemoveActiveKey(key);
            if (_activeRows.Remove(key, out var row))
            {
                ReleaseRow(row);
            }
        }
    }

    private void AcquireAddedRows(IReadOnlyList<UiListAddEntry<TKey>> added)
    {
        for (var i = 0; i < added.Count; i++)
        {
            var key = added[i].Key;
            var row = AcquireRow();
            _attachRow(row);
            _activeRows[key] = row;
            _activeKeys.Add(key);
        }
    }

    private List<TKey>? EnsureActiveRowsValid(IReadOnlyList<TKey> targetOrder)
    {
        List<TKey>? replaced = null;
        for (var i = 0; i < targetOrder.Count; i++)
        {
            var key = targetOrder[i];
            if (_activeRows.TryGetValue(key, out var existing) && _isRowValid(existing))
            {
                continue;
            }

            RemoveActiveKey(key);
            var replacement = AcquireRow();
            _attachRow(replacement);
            _activeRows[key] = replacement;
            _activeKeys.Add(key);
            replaced ??= [];
            replaced.Add(key);
        }

        return replaced;
    }

    private void ReorderRowsMinimally(UiListDiffPlan<TKey> plan, List<TKey>? replacedKeys)
    {
        var targetOrder = plan.TargetOrder;
        if (targetOrder.Count <= 1 ||
            (plan.Added.Count == 0 && plan.Reordered.Count == 0 && replacedKeys is null))
        {
            return;
        }

        var keysToMove = BuildMoveKeySet(plan, replacedKeys);
        for (var i = targetOrder.Count - 1; i >= 0; i--)
        {
            var key = targetOrder[i];
            if (!keysToMove.Contains(key))
            {
                continue;
            }

            var currentIndex = FindActiveKeyIndex(key);
            var targetIndex = ResolveMinimalMoveTargetIndex(targetOrder, i, currentIndex);
            if (currentIndex < 0 || currentIndex == targetIndex)
            {
                continue;
            }

            _moveRow(_activeRows[key], targetIndex);
            _activeKeys.RemoveAt(currentIndex);
            _activeKeys.Insert(targetIndex, key);
        }
    }

    private HashSet<TKey> BuildMoveKeySet(UiListDiffPlan<TKey> plan, List<TKey>? replacedKeys)
    {
        var capacity = plan.Added.Count + plan.Reordered.Count + (replacedKeys?.Count ?? 0);
        var set = new HashSet<TKey>(capacity, _keyComparer);
        for (var i = 0; i < plan.Added.Count; i++)
        {
            set.Add(plan.Added[i].Key);
        }

        for (var i = 0; i < plan.Reordered.Count; i++)
        {
            set.Add(plan.Reordered[i].Key);
        }

        if (replacedKeys is not null)
        {
            for (var i = 0; i < replacedKeys.Count; i++)
            {
                set.Add(replacedKeys[i]);
            }
        }

        return set;
    }

    private int ResolveMinimalMoveTargetIndex(IReadOnlyList<TKey> targetOrder, int orderIndex, int currentIndex)
    {
        if (orderIndex == targetOrder.Count - 1)
        {
            return _activeKeys.Count - 1;
        }

        var anchorIndex = FindActiveKeyIndex(targetOrder[orderIndex + 1]);
        if (anchorIndex < 0)
        {
            return _activeKeys.Count - 1;
        }

        return currentIndex < anchorIndex ? anchorIndex - 1 : anchorIndex;
    }

    private void BindRows(IReadOnlyList<TItem> items, IReadOnlyList<TKey> targetOrder)
    {
        for (var i = 0; i < targetOrder.Count; i++)
        {
            _bindRow(_activeRows[targetOrder[i]], items[i], i);
        }
    }

    private int FindActiveKeyIndex(TKey key)
    {
        for (var i = 0; i < _activeKeys.Count; i++)
        {
            if (_keyComparer.Equals(_activeKeys[i], key))
            {
                return i;
            }
        }

        return -1;
    }

    private void RemoveActiveKey(TKey key)
    {
        var index = FindActiveKeyIndex(key);
        if (index >= 0)
        {
            _activeKeys.RemoveAt(index);
        }
    }

    private TRow AcquireRow()
    {
        while (_pool.Count > 0)
        {
            var pooled = _pool.Pop();
            if (_isRowValid(pooled))
            {
                return pooled;
            }
        }

        return _createRow();
    }

    private void ReleaseRow(TRow row)
    {
        if (!_isRowValid(row))
        {
            return;
        }

        // 先从宿主容器卸载退场行，确保后续基于 _activeKeys 的最小移动索引与容器实际子节点索引严格一致（即便 maxPoolSize == 0 或采用延迟 QueueFree）。
        _detachRow(row);
        if (_resetRow is not null)
        {
            try
            {
                _resetRow(row);
            }
            catch
            {
                // resetRow 抛出异常后该行状态不可信，严禁回收入池复用，立即销毁避免游离或残留节点。
                _destroyRow(row);
                throw;
            }
        }

        if (_pool.Count < _maxPoolSize)
        {
            _pool.Push(row);
            return;
        }

        _destroyRow(row);
    }

    private void TrimPoolToLimit()
    {
        while (_pool.Count > _maxPoolSize)
        {
            var excess = _pool.Pop();
            if (_isRowValid(excess))
            {
                _destroyRow(excess);
            }
        }
    }
}
