// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.UI;

namespace GFramework.Godot.UI;

/// <summary>
///     纯托管对象池化列表增量编排引擎（供 <see cref="UiPooledList{TKey, TItem, TRow}" /> 复用及纯单元测试验证）。
/// </summary>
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
    private readonly UiListDiffPlanner<TKey> _planner;
    private readonly Dictionary<TKey, TRow> _activeRows;
    private readonly List<TKey> _activeKeys = [];
    private readonly Stack<TRow> _pool = [];
    private int _maxPoolSize;
    private bool _disposed;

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

        var comparer = keyComparer ?? EqualityComparer<TKey>.Default;
        _keySelector = keySelector;
        _createRow = createRow;
        _bindRow = bindRow;
        _resetRow = resetRow;
        _attachRow = attachRow;
        _detachRow = detachRow;
        _moveRow = moveRow;
        _destroyRow = destroyRow;
        _isRowValid = isRowValid;
        _planner = new UiListDiffPlanner<TKey>(comparer);
        _activeRows = new Dictionary<TKey, TRow>(comparer);
        _maxPoolSize = maxPoolSize;
    }

    public int ActiveCount => _activeRows.Count;

    public int PooledCount => _pool.Count;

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

    public IReadOnlyList<TKey> ActiveKeys => _activeKeys;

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
        BindAndOrderRows(items, plan.TargetOrder);

        _activeKeys.Clear();
        _activeKeys.AddRange(plan.TargetOrder);
        return plan;
    }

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

    public void Clear()
    {
        if (_activeKeys.Count == 0 && _activeRows.Count == 0)
        {
            return;
        }

        for (var i = 0; i < _activeKeys.Count; i++)
        {
            if (_activeRows.Remove(_activeKeys[i], out var row))
            {
                ReleaseRow(row);
            }
        }

        _activeRows.Clear();
        _activeKeys.Clear();
    }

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

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _activeRows.Clear();
        _activeKeys.Clear();
        ClearPool();
    }

    private void RecycleRemovedRows(IReadOnlyList<UiListRemoveEntry<TKey>> removed)
    {
        for (var i = 0; i < removed.Count; i++)
        {
            if (_activeRows.Remove(removed[i].Key, out var row))
            {
                ReleaseRow(row);
            }
        }
    }

    private void AcquireAddedRows(IReadOnlyList<UiListAddEntry<TKey>> added)
    {
        for (var i = 0; i < added.Count; i++)
        {
            var row = AcquireRow();
            _attachRow(row);
            _activeRows[added[i].Key] = row;
        }
    }

    private void BindAndOrderRows(IReadOnlyList<TItem> items, IReadOnlyList<TKey> targetOrder)
    {
        for (var i = 0; i < targetOrder.Count; i++)
        {
            var key = targetOrder[i];
            if (!_activeRows.TryGetValue(key, out var row) || !_isRowValid(row))
            {
                row = AcquireRow();
                _attachRow(row);
                _activeRows[key] = row;
            }

            _bindRow(row, items[i], i);
            _moveRow(row, i);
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

        _resetRow?.Invoke(row);
        if (_pool.Count < _maxPoolSize)
        {
            _detachRow(row);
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
