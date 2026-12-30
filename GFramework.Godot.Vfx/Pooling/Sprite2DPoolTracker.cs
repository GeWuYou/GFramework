// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Godot.Vfx.Pooling;

/// <summary>
///     纯托管通用对象池状态追踪内核（供 <see cref="GodotSprite2DPool" /> 复用并在无原生 Godot 引擎时单元测试）。
/// </summary>
/// <typeparam name="T">被池化管理的引用类型。</typeparam>
internal sealed class Sprite2DPoolTracker<T> : IDisposable
    where T : class
{
    private readonly int _maxCapacity;
    private readonly Func<T?> _create;
    private readonly Func<T, bool> _isValid;
    private readonly Action<T> _onRelease;
    private readonly Action<T> _onDisposeItem;
    private readonly HashSet<T> _active = new(ReferenceEqualityComparer.Instance);
    private readonly Stack<T> _idle = new();
    private bool _disposed;

    /// <summary>初始化对象池状态追踪内核。</summary>
    /// <param name="maxCapacity">最大实例容量。</param>
    /// <param name="create">新实例创建回调。</param>
    /// <param name="isValid">实例有效性判定回调。</param>
    /// <param name="onRelease">归还空闲池时的复位回调。</param>
    /// <param name="onDisposeItem">清空或销毁池时的元素释放回调。</param>
    public Sprite2DPoolTracker(
        int maxCapacity,
        Func<T?> create,
        Func<T, bool> isValid,
        Action<T> onRelease,
        Action<T> onDisposeItem)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxCapacity, 1);
        _maxCapacity = maxCapacity;
        _create = create ?? throw new ArgumentNullException(nameof(create));
        _isValid = isValid ?? throw new ArgumentNullException(nameof(isValid));
        _onRelease = onRelease ?? throw new ArgumentNullException(nameof(onRelease));
        _onDisposeItem = onDisposeItem ?? throw new ArgumentNullException(nameof(onDisposeItem));
    }

    /// <summary>获取最大容量。</summary>
    public int MaxCapacity => _maxCapacity;

    /// <summary>获取当前活跃实例数。</summary>
    public int ActiveCount => _active.Count;

    /// <summary>获取当前空闲实例数。</summary>
    public int IdleCount => _idle.Count;

    /// <summary>获取总追踪实例数。</summary>
    public int TotalCount => _active.Count + _idle.Count;

    /// <summary>获取是否已释放。</summary>
    public bool IsDisposed => _disposed;

    /// <summary>预先创建指定数量空闲实例（受 <see cref="MaxCapacity" /> 限制）。</summary>
    /// <param name="count">期望预热数。</param>
    public void Prewarm(int count)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (count <= 0)
        {
            return;
        }

        PruneInvalidActive();
        var target = Math.Min(count, _maxCapacity);
        while (TotalCount < target)
        {
            var created = _create();
            if (created is null)
            {
                break;
            }

            _onRelease(created);
            _idle.Push(created);
        }
    }

    /// <summary>借出一个有效实例；若已达容量上限则返回 <see langword="null" />。</summary>
    /// <returns>活跃实例或 <see langword="null" />。</returns>
    public T? Acquire()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        while (_idle.Count > 0)
        {
            var candidate = _idle.Pop();
            if (_isValid(candidate))
            {
                _active.Add(candidate);
                return candidate;
            }
        }

        if (_active.Count >= _maxCapacity)
        {
            PruneInvalidActive();
        }

        if (_active.Count >= _maxCapacity)
        {
            return null;
        }

        var created = _create();
        if (created is null)
        {
            return null;
        }

        _active.Add(created);
        return created;
    }

    /// <summary>归还活跃实例至空闲池。</summary>
    /// <param name="item">待归还实例。</param>
    /// <returns>成功从活跃集合归还返回 <see langword="true" />。</returns>
    public bool Release(T item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (!_active.Remove(item))
        {
            return false;
        }

        if (_disposed || !_isValid(item) || TotalCount >= _maxCapacity)
        {
            _onDisposeItem(item);
            return true;
        }

        _onRelease(item);
        _idle.Push(item);
        return true;
    }

    /// <summary>归还全部活跃实例。</summary>
    public void ReleaseAll()
    {
        if (_active.Count == 0)
        {
            return;
        }

        var snapshot = new T[_active.Count];
        _active.CopyTo(snapshot);
        for (var i = 0; i < snapshot.Length; i++)
        {
            _ = Release(snapshot[i]);
        }
    }

    /// <summary>清空并销毁所有活跃与空闲实例。</summary>
    public void Clear()
    {
        if (_active.Count > 0)
        {
            var snapshot = new T[_active.Count];
            _active.CopyTo(snapshot);
            _active.Clear();
            for (var i = 0; i < snapshot.Length; i++)
            {
                _onDisposeItem(snapshot[i]);
            }
        }

        while (_idle.Count > 0)
        {
            _onDisposeItem(_idle.Pop());
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Clear();
    }

    private void PruneInvalidActive()
    {
        if (_active.Count == 0)
        {
            return;
        }

        List<T>? invalid = null;
        foreach (var item in _active)
        {
            if (!_isValid(item))
            {
                invalid ??= [];
                invalid.Add(item);
            }
        }

        if (invalid is null)
        {
            return;
        }

        for (var i = 0; i < invalid.Count; i++)
        {
            _active.Remove(invalid[i]);
        }
    }
}
