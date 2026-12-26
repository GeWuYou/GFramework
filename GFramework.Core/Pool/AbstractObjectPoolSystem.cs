// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.ExceptionServices;
using GFramework.Core.Abstractions.Pool;
using GFramework.Core.Abstractions.Lifecycle;

namespace GFramework.Core.Pool;

/// <summary>
///     按键复用引用对象，记录借出身份，防止错误归还污染空闲对象栈。
/// </summary>
/// <remarks>所有操作集中在拥有者线程。Clear/Destroy 只清理空闲对象，活动对象仍由借用者归还。</remarks>
/// <typeparam name="TKey">对象池的键类型，必须不为null</typeparam>
/// <typeparam name="TObject">按引用身份跟踪的池化对象类型。</typeparam>
public abstract class AbstractObjectPoolSystem<TKey, TObject>
    : ILifecycle, IObjectPoolSystem<TKey, TObject> where TObject : class, IPoolableObject where TKey : notnull
{
    // Value equality is not ownership: distinct game objects may compare equal.
    // Keep outstanding borrows across Clear so a late return is still checked against its original key.
    private readonly Dictionary<TObject, TKey> _borrowed = new(ReferenceEqualityComparer.Instance);

    /// <summary>Starts the optional object-pool participant.</summary>
    public void Initialize() => OnInit();

    /// <summary>Allows a pool to prepare game-specific state without requiring a framework role.</summary>
    protected virtual void OnInit()
    {
    }

    /// <summary>
    ///     存储对象池的字典，键为池标识，值为池信息
    /// </summary>
    protected readonly IDictionary<TKey, PoolInfo> Pools = new Dictionary<TKey, PoolInfo>();

    /// <summary>
    ///     获取对象池中的对象，如果池中没有可用对象则创建新的对象
    /// </summary>
    /// <param name="key">对象池的键值</param>
    /// <returns>获取到的对象实例</returns>
    public TObject Acquire(TKey key)
    {
        if (!Pools.TryGetValue(key, out var poolInfo))
        {
            poolInfo = new PoolInfo();
            Pools[key] = poolInfo;
        }

        TObject obj;
        if (poolInfo.Stack.Count > 0)
        {
            obj = poolInfo.Stack.Pop();
        }
        else
        {
            obj = Create(key);
            poolInfo.TotalCreated++;
        }

        if (_borrowed.ContainsKey(obj))
            throw new InvalidOperationException("Create must return a new object that is not already borrowed.");

        poolInfo.TotalAcquired++;
        poolInfo.ActiveCount++;
        try
        {
            obj.OnAcquire();
            // Only a successful reset publishes a borrow; OnAcquire cannot return an object still being prepared.
            _borrowed.Add(obj, key);
        }
        catch (Exception acquireError)
        {
            // A failed acquisition has no caller to return it. Retire it rather than retain a phantom borrow.
            poolInfo.ActiveCount--;
            try
            {
                obj.OnPoolDestroy();
                poolInfo.TotalDestroyed++;
            }
            catch (Exception cleanupError)
            {
                throw new AggregateException("Pool acquisition and cleanup failed.", acquireError, cleanupError);
            }
            throw;
        }
        return obj;
    }

    /// <summary>
    ///     将对象释放回对象池中
    /// </summary>
    /// <param name="key">对象池的键值</param>
    /// <param name="obj">需要释放的对象</param>
    /// <exception cref="InvalidOperationException">对象不是此池在该键下尚未归还的借出对象。</exception>
    public void Release(TKey key, TObject obj)
    {
        ArgumentNullException.ThrowIfNull(obj);
        if (!_borrowed.TryGetValue(obj, out var borrowedKey) || !EqualityComparer<TKey>.Default.Equals(key, borrowedKey))
            throw new InvalidOperationException("Return an object exactly once to the pool and key it was borrowed from.");

        // Remove admission before invoking user code so a reentrant return cannot enqueue the same object twice.
        _borrowed.Remove(obj);
        try
        {
            obj.OnRelease();
        }
        catch
        {
            // A failed reset leaves the object with its caller, who may correct the failure and retry.
            _borrowed.Add(obj, borrowedKey);
            throw;
        }

        if (!Pools.TryGetValue(key, out var poolInfo))
        {
            poolInfo = new PoolInfo();
            Pools[key] = poolInfo;
        }

        poolInfo.TotalReleased++;

        // Clear resets pool statistics but deliberately leaves outstanding borrows with their callers.
        if (poolInfo.ActiveCount > 0)
        {
            poolInfo.ActiveCount--;
        }

        // 检查容量限制
        if (poolInfo.MaxCapacity > 0 && poolInfo.Stack.Count >= poolInfo.MaxCapacity)
        {
            // 超过容量限制，销毁对象
            obj.OnPoolDestroy();
            poolInfo.TotalDestroyed++;
        }
        else
        {
            poolInfo.Stack.Push(obj);
        }
    }

    /// <summary>
    ///     清空所有对象池中的空闲对象并重置计数统计；已配置的 <see cref="PoolInfo.MaxCapacity" /> 限制会被保留，
    ///     以确保此前借出对象稍后归还时仍遵守容量上限。
    ///     单个空闲对象在 <see cref="IPoolableObject.OnPoolDestroy" /> 抛出异常时不会中断其余对象和池的清理，
    ///     所有异常将在全部清理完成后重新抛出（单异常保留原类型与堆栈，多异常聚合为 <see cref="AggregateException" />）。
    /// </summary>
    public void Clear()
    {
        List<TKey>? removableKeys = null;
        List<Exception>? destroyErrors = null;

        // 遍历所有对象池，隔离每个空闲对象的销毁异常，确保所有池都能完成清空与统计重置
        foreach (var pair in Pools)
        {
            var poolInfo = pair.Value;
            while (poolInfo.Stack.Count > 0)
            {
                var obj = poolInfo.Stack.Pop();
                try
                {
                    obj.OnPoolDestroy();
                }
                catch (Exception ex)
                {
                    (destroyErrors ??= []).Add(ex);
                }
            }

            if (poolInfo.MaxCapacity == 0 && poolInfo.ActiveCount == 0)
            {
                (removableKeys ??= []).Add(pair.Key);
            }
            else
            {
                poolInfo.TotalCreated = 0;
                poolInfo.TotalAcquired = 0;
                poolInfo.TotalReleased = 0;
                poolInfo.TotalDestroyed = 0;
            }
        }

        if (removableKeys is not null)
        {
            for (var i = 0; i < removableKeys.Count; i++)
            {
                Pools.Remove(removableKeys[i]);
            }
        }

        if (destroyErrors is { Count: 1 })
        {
            ExceptionDispatchInfo.Capture(destroyErrors[0]).Throw();
        }

        if (destroyErrors is { Count: > 1 })
        {
            throw new AggregateException("One or more pooled objects failed during pool clear.", destroyErrors);
        }
    }

    /// <summary>
    ///     获取指定池的当前大小
    /// </summary>
    /// <param name="key">对象池的键</param>
    /// <returns>池中可用对象的数量</returns>
    public int GetPoolSize(TKey key)
    {
        return Pools.TryGetValue(key, out var poolInfo) ? poolInfo.Stack.Count : 0;
    }

    /// <summary>
    ///     获取指定池的活跃对象数量
    /// </summary>
    /// <param name="key">对象池的键</param>
    /// <returns>已被获取但未释放的对象数量</returns>
    public int GetActiveCount(TKey key)
    {
        return Pools.TryGetValue(key, out var poolInfo) ? poolInfo.ActiveCount : 0;
    }

    /// <summary>
    ///     设置指定池的最大容量，并立即裁剪超出新上限的空闲缓存对象。
    /// </summary>
    /// <param name="key">对象池的键</param>
    /// <param name="maxCapacity">池中保留的最大对象数量。超过此数量时，多余对象将被销毁。设置为 0 表示无限制。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxCapacity" /> 小于 0。</exception>
    public void SetMaxCapacity(TKey key, int maxCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxCapacity);

        if (!Pools.TryGetValue(key, out var poolInfo))
        {
            poolInfo = new PoolInfo();
            Pools[key] = poolInfo;
        }

        poolInfo.MaxCapacity = maxCapacity;

        if (maxCapacity > 0)
        {
            while (poolInfo.Stack.Count > maxCapacity)
            {
                var excess = poolInfo.Stack.Pop();
                excess.OnPoolDestroy();
                poolInfo.TotalDestroyed++;
            }
        }
    }

    /// <summary>
    ///     预热对象池，提前创建并初始化空闲对象。
    ///     当该键已配置大于 <c>0</c> 的 <see cref="PoolInfo.MaxCapacity" /> 时，实际预热数量会自动钳制在剩余空闲容量内，
    ///     确保空闲对象数不超过容量上限。
    /// </summary>
    /// <param name="key">对象池的键</param>
    /// <param name="count">期望预创建的对象数量</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="count" /> 小于 0。</exception>
    public void Prewarm(TKey key, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (count == 0)
        {
            return;
        }

        if (!Pools.TryGetValue(key, out var poolInfo))
        {
            poolInfo = new PoolInfo();
            Pools[key] = poolInfo;
        }

        var targetCount = poolInfo.MaxCapacity > 0
            ? Math.Min(count, Math.Max(0, poolInfo.MaxCapacity - poolInfo.Stack.Count))
            : count;
        if (targetCount == 0)
        {
            return;
        }

        for (var i = 0; i < targetCount; i++)
        {
            var obj = Create(key);
            poolInfo.TotalCreated++;
            try
            {
                obj.OnRelease();
            }
            catch (Exception releaseError)
            {
                try
                {
                    obj.OnPoolDestroy();
                    poolInfo.TotalDestroyed++;
                }
                catch (Exception destroyError)
                {
                    throw new AggregateException("Pool prewarm release and cleanup failed.", releaseError, destroyError);
                }

                throw;
            }

            poolInfo.Stack.Push(obj);
        }
    }

    /// <summary>
    ///     获取指定池的统计信息
    /// </summary>
    /// <param name="key">对象池的键</param>
    /// <returns>池的统计信息</returns>
    public PoolStatistics GetStatistics(TKey key)
    {
        if (!Pools.TryGetValue(key, out var poolInfo))
        {
            return new PoolStatistics
            {
                AvailableCount = 0,
                ActiveCount = 0,
                MaxCapacity = 0,
                TotalCreated = 0,
                TotalAcquired = 0,
                TotalReleased = 0,
                TotalDestroyed = 0,
            };
        }

        return new PoolStatistics
        {
            AvailableCount = poolInfo.Stack.Count,
            ActiveCount = poolInfo.ActiveCount,
            MaxCapacity = poolInfo.MaxCapacity,
            TotalCreated = poolInfo.TotalCreated,
            TotalAcquired = poolInfo.TotalAcquired,
            TotalReleased = poolInfo.TotalReleased,
            TotalDestroyed = poolInfo.TotalDestroyed,
        };
    }

    /// <summary>
    ///     创建一个新的对象实例（由子类决定怎么创建）
    /// </summary>
    /// <param name="key">用于创建对象的键值</param>
    /// <returns>新创建且未被此池或其他调用方使用的独立对象实例。</returns>
    protected abstract TObject Create(TKey key);

    /// <summary>
    ///     系统销毁时的清理操作，清空所有对象池
    /// </summary>
    public void Destroy()
    {
        Clear();
    }

    /// <summary>
    ///     池信息类，用于管理对象池的核心数据结构和统计信息。
    ///     包含对象栈、容量限制以及各类操作的统计计数。
    /// </summary>
    protected class PoolInfo
    {
        /// <summary>
        ///     对象栈，用于存储可复用的对象实例。
        /// </summary>
        public Stack<TObject> Stack { get; } = new();

        /// <summary>
        ///     池中保留的最大对象数量。当释放对象时，如果池中对象数已达到此限制，
        ///     对象将被销毁而不是放回池中。设置为 0 表示无限制。
        /// </summary>
        public int MaxCapacity
        {
            get; set;
        }

        /// <summary>
        ///     总共创建的对象数量统计。
        /// </summary>
        public int TotalCreated
        {
            get; set;
        }

        /// <summary>
        ///     总共从池中获取的对象数量统计。
        /// </summary>
        public int TotalAcquired
        {
            get; set;
        }

        /// <summary>
        ///     总共归还到池中的对象数量统计。
        /// </summary>
        public int TotalReleased
        {
            get; set;
        }

        /// <summary>
        ///     总共销毁的对象数量统计。
        /// </summary>
        public int TotalDestroyed
        {
            get; set;
        }

        /// <summary>
        ///     当前活跃（正在使用）的对象数量统计。
        /// </summary>
        public int ActiveCount
        {
            get; set;
        }
    }
}
