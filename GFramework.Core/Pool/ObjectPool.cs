// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using GFramework.Core.Abstractions.Pool;

namespace GFramework.Core.Pool;

/// <summary>
///     通用泛型对象池，支持容量上限、可选的获取/归还/销毁回调、预热、统计信息、
///     零分配 <see cref="PooledObject{T}" /> 借用作用域，以及线程安全与单线程两种运行模式。
/// </summary>
/// <typeparam name="T">池化引用对象类型。</typeparam>
/// <remarks>
///     当 <c>threadSafe</c> 为 <see langword="true" /> 时，所有公共成员均线程安全，且用户回调
///     （<c>createFunc</c>、<c>onGet</c>、<c>onRelease</c>、<c>onDestroy</c>）均在锁外执行以避免重入死锁。
///     当 <c>threadSafe</c> 为 <see langword="false" /> 时，池跳过同步开销，调用方须将所有访问限制在单一拥有者线程。
/// </remarks>
public sealed class ObjectPool<T> : IDisposable where T : class
{
    private readonly Func<T> _createFunc;
    private readonly Action<T>? _onGet;
    private readonly Action<T>? _onRelease;
    private readonly Action<T>? _onDestroy;
    private readonly int _maxCapacity;
    private readonly object? _syncRoot;
    private readonly Stack<T> _inactive = new();
    private readonly HashSet<T> _inactiveSet = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<T> _activeRentals = new(ReferenceEqualityComparer.Instance);
    private int _activeCount;
    private int _totalCreated;
    private int _totalAcquired;
    private int _totalReleased;
    private int _totalDestroyed;
    private bool _disposed;

    /// <summary>
    ///     初始化一个新的通用泛型对象池。
    /// </summary>
    /// <param name="createFunc">池为空时用于创建新实例的工厂委托。</param>
    /// <param name="onGet">每次实例被租借给调用方前执行的可选初始化回调。</param>
    /// <param name="onRelease">每次实例归还到池前（及预热入池前）执行的可选重置回调。</param>
    /// <param name="onDestroy">当实例因超出容量上限、池被清空或池被释放而被淘汰时执行的可选销毁回调。</param>
    /// <param name="maxCapacity">空闲对象最大保留数量；<c>0</c> 表示不限制容量。</param>
    /// <param name="threadSafe">为 <see langword="true" /> 时启用内部线程同步；为 <see langword="false" /> 时运行在无锁单线程模式。</param>
    /// <exception cref="ArgumentNullException">当 <paramref name="createFunc" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">当 <paramref name="maxCapacity" /> 小于 0 时抛出。</exception>
    public ObjectPool(
        Func<T> createFunc,
        Action<T>? onGet = null,
        Action<T>? onRelease = null,
        Action<T>? onDestroy = null,
        int maxCapacity = 0,
        bool threadSafe = true)
    {
        ArgumentNullException.ThrowIfNull(createFunc);
        ArgumentOutOfRangeException.ThrowIfNegative(maxCapacity);

        _createFunc = createFunc;
        _onGet = onGet;
        _onRelease = onRelease;
        _onDestroy = onDestroy;
        _maxCapacity = maxCapacity;
        _syncRoot = threadSafe ? new object() : null;
    }

    /// <summary>
    ///     获取空闲对象保留上限；<c>0</c> 表示不限制。
    /// </summary>
    public int MaxCapacity => _maxCapacity;

    /// <summary>
    ///     获取一个值，指示该对象池是否启用了内部线程安全同步。
    /// </summary>
    public bool IsThreadSafe => _syncRoot is not null;

    /// <summary>
    ///     获取当前保留在池中可供复用的空闲对象数量。
    /// </summary>
    public int CountInactive
    {
        get
        {
            var lockTaken = false;
            try
            {
                EnterLock(ref lockTaken);
                return _inactive.Count;
            }
            finally
            {
                ExitLock(lockTaken);
            }
        }
    }

    /// <summary>
    ///     获取当前已借出尚未归还的活跃对象数量。
    /// </summary>
    public int CountActive
    {
        get
        {
            var lockTaken = false;
            try
            {
                EnterLock(ref lockTaken);
                return _activeCount;
            }
            finally
            {
                ExitLock(lockTaken);
            }
        }
    }

    /// <summary>
    ///     获取当前存活对象总数（<see cref="CountActive" /> 与 <see cref="CountInactive" /> 之和）。
    /// </summary>
    public int CountAll
    {
        get
        {
            var lockTaken = false;
            try
            {
                EnterLock(ref lockTaken);
                return _activeCount + _inactive.Count;
            }
            finally
            {
                ExitLock(lockTaken);
            }
        }
    }

    /// <summary>
    ///     从对象池租借一个实例；若空闲栈为空则调用工厂委托创建新实例。
    /// </summary>
    /// <returns>已准备就绪的对象实例。</returns>
    /// <exception cref="ObjectDisposedException">对象池已释放时抛出。</exception>
    /// <exception cref="InvalidOperationException">工厂委托返回 <see langword="null" /> 或返回已由池管理的实例时抛出。</exception>
    public T Get()
    {
        T? item;
        var lockTaken = false;
        try
        {
            EnterLock(ref lockTaken);
            ObjectDisposedException.ThrowIf(_disposed, this);
            item = TryPopInactiveAndRecordBorrowCore();
        }
        finally
        {
            ExitLock(lockTaken);
        }

        if (item is null)
        {
            item = _createFunc()
                ?? throw new InvalidOperationException("Pool createFunc must return a non-null instance.");
            RecordCreatedBorrow(item);
        }

        InvokeOnGetOrRetire(item);
        return item;
    }

    /// <summary>
    ///     租借一个实例并返回一个 <see cref="PooledObject{T}" /> 作用域，在作用域释放时自动归还该实例。
    /// </summary>
    /// <param name="value">输出租借到的对象实例。</param>
    /// <returns>管理此次借用生命周期的 <see cref="PooledObject{T}" /> 值类型作用域。</returns>
    public PooledObject<T> Get(out T value)
    {
        value = Get();
        return new PooledObject<T>(this, value);
    }

    /// <summary>
    ///     租借一个实例并返回携带该实例的 <see cref="PooledObject{T}" /> 作用域。
    /// </summary>
    /// <returns>管理此次借用生命周期的 <see cref="PooledObject{T}" /> 值类型作用域。</returns>
    public PooledObject<T> GetScoped()
    {
        return new PooledObject<T>(this, Get());
    }

    /// <summary>
    ///     将对象归还到对象池；若池已满或已释放，则调用销毁回调淘汰该对象。
    /// </summary>
    /// <param name="item">要归还的对象实例。</param>
    /// <exception cref="ArgumentNullException">当 <paramref name="item" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">当 <paramref name="item" /> 未从当前对象池借出或已归还（包括已因超容或池释放被淘汰的实例）时抛出。</exception>
    public void Release(T item)
    {
        ArgumentNullException.ThrowIfNull(item);

        ClaimRentalForRelease(item);

        // 在锁外执行重置回调；若重置抛错，恢复活跃借出归属，对象仍由调用方持有且不会污染空闲栈。
        if (_onRelease is not null)
        {
            try
            {
                _onRelease(item);
            }
            catch
            {
                RestoreClaimedRental(item);
                throw;
            }
        }

        var shouldDestroy = StoreOrMarkForDestruction(item);
        if (shouldDestroy)
        {
            _onDestroy?.Invoke(item);
        }
    }

    /// <summary>
    ///     预先创建并重置指定数量的空闲对象放入池中；若设置了 <see cref="MaxCapacity" />，预热数量会自动受剩余空闲容量钳制。
    /// </summary>
    /// <param name="count">期望预创建的空闲对象数量。</param>
    /// <exception cref="ArgumentOutOfRangeException">当 <paramref name="count" /> 小于 0 时抛出。</exception>
    /// <exception cref="ObjectDisposedException">对象池已释放时抛出。</exception>
    public void Prewarm(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (count == 0)
        {
            return;
        }

        var targetCount = ComputePrewarmCount(count);
        for (var i = 0; i < targetCount; i++)
        {
            PrewarmSingleItem();
        }
    }

    /// <summary>
    ///     清空池中全部空闲对象并对每个空闲对象执行销毁回调；单个对象销毁失败不会中断其余对象的清理。
    /// </summary>
    public void Clear()
    {
        var itemsToDestroy = DrainInactiveItems(resetStatistics: true);
        DestroyItemsAggregatingErrors(itemsToDestroy, "One or more pooled objects failed during pool clear.");
    }

    /// <summary>
    ///     获取当前对象池的统计信息快照。
    /// </summary>
    /// <returns>包含空闲数、活跃数、容量上限与累计计数的 <see cref="PoolStatistics" /> 实例。</returns>
    public PoolStatistics GetStatistics()
    {
        var lockTaken = false;
        try
        {
            EnterLock(ref lockTaken);
            return new PoolStatistics
            {
                AvailableCount = _inactive.Count,
                ActiveCount = _activeCount,
                MaxCapacity = _maxCapacity,
                TotalCreated = _totalCreated,
                TotalAcquired = _totalAcquired,
                TotalReleased = _totalReleased,
                TotalDestroyed = _totalDestroyed,
            };
        }
        finally
        {
            ExitLock(lockTaken);
        }
    }

    /// <summary>
    ///     释放对象池并销毁所有空闲对象；此操作幂等。释放后再次调用 <see cref="Get()" /> 将抛出
    ///     <see cref="ObjectDisposedException" />，迟到归还的对象将被直接销毁。
    /// </summary>
    public void Dispose()
    {
        List<T>? itemsToDestroy = null;
        var lockTaken = false;
        try
        {
            EnterLock(ref lockTaken);
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            itemsToDestroy = DetachInactiveItemsCore(resetStatistics: false);
        }
        finally
        {
            ExitLock(lockTaken);
        }

        DestroyItemsAggregatingErrors(itemsToDestroy, "One or more pooled objects failed during pool disposal.");
    }

    private T? TryPopInactiveAndRecordBorrowCore()
    {
        if (_inactive.Count == 0)
        {
            return null;
        }

        var item = _inactive.Pop();
        _inactiveSet.Remove(item);
        _activeRentals.Add(item);
        _totalAcquired++;
        _activeCount++;
        return item;
    }

    private void RecordCreatedBorrow(T item)
    {
        var lockTaken = false;
        try
        {
            EnterLock(ref lockTaken);
            if (_inactiveSet.Contains(item) || !_activeRentals.Add(item))
            {
                throw new InvalidOperationException("Pool createFunc must not return an instance already stored in the pool.");
            }

            _totalCreated++;
            _totalAcquired++;
            _activeCount++;
        }
        finally
        {
            ExitLock(lockTaken);
        }
    }

    private void InvokeOnGetOrRetire(T item)
    {
        if (_onGet is null)
        {
            return;
        }

        try
        {
            _onGet(item);
        }
        catch (Exception getError)
        {
            RecordFailedAcquireRetirement(item);
            try
            {
                _onDestroy?.Invoke(item);
            }
            catch (Exception destroyError)
            {
                throw new AggregateException("Pool acquisition and cleanup failed.", getError, destroyError);
            }

            throw;
        }
    }

    private void RecordFailedAcquireRetirement(T item)
    {
        var lockTaken = false;
        try
        {
            EnterLock(ref lockTaken);
            _activeRentals.Remove(item);
            if (_activeCount > 0)
            {
                _activeCount--;
            }

            _totalDestroyed++;
        }
        finally
        {
            ExitLock(lockTaken);
        }
    }

    private void ClaimRentalForRelease(T item)
    {
        var lockTaken = false;
        try
        {
            EnterLock(ref lockTaken);
            if (_inactiveSet.Contains(item))
            {
                throw new InvalidOperationException("The object has already been released to this pool.");
            }

            if (!_activeRentals.Remove(item))
            {
                throw new InvalidOperationException(
                    "The object is not currently checked out from this pool or has already been released.");
            }
        }
        finally
        {
            ExitLock(lockTaken);
        }
    }

    private void RestoreClaimedRental(T item)
    {
        var lockTaken = false;
        try
        {
            EnterLock(ref lockTaken);
            _activeRentals.Add(item);
        }
        finally
        {
            ExitLock(lockTaken);
        }
    }

    private bool StoreOrMarkForDestruction(T item)
    {
        var lockTaken = false;
        try
        {
            EnterLock(ref lockTaken);
            if (_inactiveSet.Contains(item))
            {
                throw new InvalidOperationException("The object has already been released to this pool.");
            }

            _totalReleased++;
            if (_activeCount > 0)
            {
                _activeCount--;
            }

            if (_disposed || (_maxCapacity > 0 && _inactive.Count >= _maxCapacity))
            {
                _totalDestroyed++;
                return true;
            }

            _inactive.Push(item);
            _inactiveSet.Add(item);
            return false;
        }
        finally
        {
            ExitLock(lockTaken);
        }
    }

    private int ComputePrewarmCount(int requestedCount)
    {
        var lockTaken = false;
        try
        {
            EnterLock(ref lockTaken);
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _maxCapacity > 0
                ? Math.Min(requestedCount, Math.Max(0, _maxCapacity - _inactive.Count))
                : requestedCount;
        }
        finally
        {
            ExitLock(lockTaken);
        }
    }

    private void PrewarmSingleItem()
    {
        var item = _createFunc()
            ?? throw new InvalidOperationException("Pool createFunc must return a non-null instance.");

        try
        {
            _onRelease?.Invoke(item);
        }
        catch (Exception releaseError)
        {
            RecordPrewarmFailure();
            try
            {
                _onDestroy?.Invoke(item);
            }
            catch (Exception destroyError)
            {
                throw new AggregateException("Pool prewarm release and cleanup failed.", releaseError, destroyError);
            }

            throw;
        }

        var shouldDestroy = TryPushPrewarmedItem(item);
        if (shouldDestroy)
        {
            _onDestroy?.Invoke(item);
        }
    }

    private void RecordPrewarmFailure()
    {
        var lockTaken = false;
        try
        {
            EnterLock(ref lockTaken);
            _totalCreated++;
            _totalDestroyed++;
        }
        finally
        {
            ExitLock(lockTaken);
        }
    }

    private bool TryPushPrewarmedItem(T item)
    {
        var lockTaken = false;
        try
        {
            EnterLock(ref lockTaken);
            if (_activeRentals.Contains(item) || _inactiveSet.Contains(item))
            {
                throw new InvalidOperationException("Pool createFunc must return distinct instances during prewarm.");
            }

            _totalCreated++;
            if (_disposed || (_maxCapacity > 0 && _inactive.Count >= _maxCapacity))
            {
                _totalDestroyed++;
                return true;
            }

            _inactiveSet.Add(item);
            _inactive.Push(item);
            return false;
        }
        finally
        {
            ExitLock(lockTaken);
        }
    }

    private List<T>? DrainInactiveItems(bool resetStatistics)
    {
        var lockTaken = false;
        try
        {
            EnterLock(ref lockTaken);
            return DetachInactiveItemsCore(resetStatistics);
        }
        finally
        {
            ExitLock(lockTaken);
        }
    }

    private List<T>? DetachInactiveItemsCore(bool resetStatistics)
    {
        List<T>? items = null;
        if (_inactive.Count > 0)
        {
            items = new List<T>(_inactive.Count);
            while (_inactive.Count > 0)
            {
                items.Add(_inactive.Pop());
            }

            _inactiveSet.Clear();
            _totalDestroyed += items.Count;
        }

        if (resetStatistics)
        {
            _totalCreated = 0;
            _totalAcquired = 0;
            _totalReleased = 0;
            _totalDestroyed = 0;
        }

        return items;
    }

    private void DestroyItemsAggregatingErrors(List<T>? items, string aggregateMessage)
    {
        if (items is null || _onDestroy is null)
        {
            return;
        }

        List<Exception>? errors = null;
        for (var i = 0; i < items.Count; i++)
        {
            try
            {
                _onDestroy(items[i]);
            }
            catch (Exception ex)
            {
                (errors ??= []).Add(ex);
            }
        }

        if (errors is { Count: 1 })
        {
            ExceptionDispatchInfo.Capture(errors[0]).Throw();
        }

        if (errors is { Count: > 1 })
        {
            throw new AggregateException(aggregateMessage, errors);
        }
    }

    private void EnterLock(ref bool lockTaken)
    {
        if (_syncRoot is not null)
        {
            Monitor.Enter(_syncRoot, ref lockTaken);
        }
    }

    private void ExitLock(bool lockTaken)
    {
        if (lockTaken && _syncRoot is not null)
        {
            Monitor.Exit(_syncRoot);
        }
    }
}
