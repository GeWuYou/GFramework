// Copyright (c) 2025 GeWuYou
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System.Collections.Concurrent;
using GFramework.Core.Abstractions.Concurrency;

namespace GFramework.Core.Concurrency;

/// <summary>
///     工业级异步键锁管理器，支持自动清理、统计和调试
/// </summary>
public sealed class AsyncKeyLockManager : IAsyncKeyLockManager
{
    private readonly Timer _cleanupTimer;
    private readonly ConcurrentDictionary<string, LockEntry> _locks = new(StringComparer.Ordinal);
    private readonly long _lockTimeoutMs;
    private int _disposed;

    // 统计计数器
    private int _totalAcquired;
    private int _totalCleaned;
    private int _totalReleased;

    /// <summary>
    ///     初始化锁管理器
    /// </summary>
    /// <param name="cleanupInterval">清理间隔，默认 60 秒</param>
    /// <param name="lockTimeout">锁超时时间，默认 300 秒</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     当 <paramref name="cleanupInterval" /> 小于或等于零，或 <paramref name="lockTimeout" /> 小于零时抛出。
    /// </exception>
    public AsyncKeyLockManager(TimeSpan? cleanupInterval = null, TimeSpan? lockTimeout = null)
    {
        var cleanupIntervalValue = cleanupInterval ?? TimeSpan.FromSeconds(60);
        var lockTimeoutValue = lockTimeout ?? TimeSpan.FromSeconds(300);

        if (cleanupIntervalValue <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(cleanupInterval),
                cleanupIntervalValue,
                "Cleanup interval must be greater than zero.");
        }

        if (lockTimeoutValue < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(lockTimeout),
                lockTimeoutValue,
                "Lock timeout cannot be negative.");
        }

        _lockTimeoutMs = (long)lockTimeoutValue.TotalMilliseconds;

        _cleanupTimer = new Timer(CleanupUnusedLocks, state: null, cleanupIntervalValue, cleanupIntervalValue);
    }

    /// <summary>
    ///     异步获取指定键的锁
    /// </summary>
    /// <param name="key">锁键名，不可为 <see langword="null" /> 或空字符串。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>锁句柄，释放后归还对应键的互斥锁。</returns>
    public async ValueTask<IAsyncLockHandle> AcquireLockAsync(string key, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        ArgumentException.ThrowIfNullOrEmpty(key);

        LockEntry entry;
        while (true)
        {
            entry = _locks.GetOrAdd(key, static _ => new LockEntry());
            if (entry.TryAcquireReference())
            {
                break;
            }

            // 条目在获取引用前已被清理或标记销毁，移除该精确映射并重试。
            _locks.TryRemove(new KeyValuePair<string, LockEntry>(key, entry));
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        }

        entry.LastAccessTicks = System.Environment.TickCount64;

        // 再次检查 disposed（防止在 GetOrAdd 后 Dispose）
        if (Volatile.Read(ref _disposed) != 0)
        {
            if (_locks.TryRemove(new KeyValuePair<string, LockEntry>(key, entry)))
            {
                entry.MarkForDisposal();
            }

            entry.ReleaseReference();
            ObjectDisposedException.ThrowIf(condition: true, this);
        }

        try
        {
            await entry.Semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // 如果等待失败（取消或异常），递减引用计数以防止泄漏，并在已标记销毁时安全回收信号量。
            entry.ReleaseReference();
            throw;
        }

        Interlocked.Increment(ref _totalAcquired);
        return new AsyncLockHandle(this, key, entry, System.Environment.TickCount64);
    }

    /// <summary>
    ///     同步获取指定键的锁（同步阻塞调用，优先使用 AcquireLockAsync）
    /// </summary>
    /// <remarks>
    ///     此方法通过同步等待异步操作完成，可能在具有同步上下文的环境（例如 UI 线程、经典 ASP.NET）中导致死锁。
    ///     仅在无法使用异步 API 时，作为低级逃生口（escape hatch）使用。
    ///     如果可能，请优先使用 <see cref="AcquireLockAsync(string,System.Threading.CancellationToken)"/>。
    /// </remarks>
    public IAsyncLockHandle AcquireLock(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        // 使用 ConfigureAwait(false) 以避免在具有同步上下文的环境中捕获上下文，降低死锁风险
        return AcquireLockAsync(key).AsTask().ConfigureAwait(false).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     获取统计信息
    /// </summary>
    public LockStatistics GetStatistics()
    {
        return new LockStatistics
        {
            ActiveLockCount = _locks.Count,
            TotalAcquired = Volatile.Read(ref _totalAcquired),
            TotalReleased = Volatile.Read(ref _totalReleased),
            TotalCleaned = Volatile.Read(ref _totalCleaned),
        };
    }

    /// <summary>
    ///     获取活跃锁信息
    /// </summary>
    public IReadOnlyDictionary<string, LockInfo> GetActiveLocks()
    {
        var snapshot = new Dictionary<string, LockInfo>(StringComparer.Ordinal);
        foreach (var (key, entry) in _locks)
        {
            var referenceCount = entry.ReferenceCount;
            snapshot[key] = new LockInfo
            {
                Key = key,
                ReferenceCount = referenceCount,
                LastAccessTicks = entry.LastAccessTicks,
                WaitingCount = Math.Max(0, referenceCount - 1),
            };
        }

        return snapshot;
    }

    /// <summary>
    ///     释放资源
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        _cleanupTimer.Dispose();

        // 将所有仍在表中的条目标记为销毁：无活跃引用时立即释放信号量，有活跃持有者或等待者时延后到最后一次归还释放。
        foreach (var (key, entry) in _locks)
        {
            if (_locks.TryRemove(new KeyValuePair<string, LockEntry>(key, entry)))
            {
                entry.MarkForDisposal();
            }
        }
    }

    /// <summary>
    ///     释放指定键的锁
    /// </summary>
    internal void ReleaseLock(string key, LockEntry entry)
    {
        _ = key; // Retain the lease identity parameter without changing the existing internal release contract.
        entry.LastAccessTicks = System.Environment.TickCount64;
        entry.Semaphore.Release();
        Interlocked.Increment(ref _totalReleased);
        entry.ReleaseReference();
    }

    /// <summary>
    ///     清理未使用的锁；仅对引用计数原子归零并成功驱逐的条目执行精确移除与销毁。
    /// </summary>
    private void CleanupUnusedLocks(object? state)
    {
        if (Volatile.Read(ref _disposed) != 0)
            return;

        var now = System.Environment.TickCount64;

        foreach (var (key, entry) in _locks)
        {
            if (entry.ReferenceCount == 0 &&
                now - entry.LastAccessTicks > _lockTimeoutMs &&
                entry.TryEvict())
            {
                if (_locks.TryRemove(new KeyValuePair<string, LockEntry>(key, entry)))
                {
                    Interlocked.Increment(ref _totalCleaned);
                }

                entry.Dispose();
            }
        }
    }

    /// <summary>
    ///     锁条目，包含信号量、访问时间戳以及位打包的引用计数与销毁状态。
    /// </summary>
    internal sealed class LockEntry : IDisposable
    {
        private const int DisposedBit = 1 << 30;
        public readonly SemaphoreSlim Semaphore = new(1, 1);
        private long _lastAccessTicks = System.Environment.TickCount64;
        private int _state;

        /// <summary>
        ///     获取或设置最后一次访问时间戳。
        /// </summary>
        public long LastAccessTicks
        {
            get => Volatile.Read(ref _lastAccessTicks);
            set => Volatile.Write(ref _lastAccessTicks, value);
        }

        /// <summary>
        ///     获取当前活跃引用计数。
        /// </summary>
        public int ReferenceCount => Volatile.Read(ref _state) & ~DisposedBit;

        /// <summary>
        ///     在条目尚未被驱逐或销毁的前提下原子增加引用计数。
        /// </summary>
        /// <returns>成功获取引用返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
        public bool TryAcquireReference()
        {
            while (true)
            {
                var current = Volatile.Read(ref _state);
                if ((current & DisposedBit) != 0)
                {
                    return false;
                }

                if (Interlocked.CompareExchange(ref _state, current + 1, current) == current)
                {
                    return true;
                }
            }
        }

        /// <summary>
        ///     仅当引用计数为 0 时原子将条目置为已驱逐状态，阻止并发获取复用该条目。
        /// </summary>
        /// <returns>成功驱逐返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
        public bool TryEvict()
        {
            return Interlocked.CompareExchange(ref _state, DisposedBit, 0) == 0;
        }

        /// <summary>
        ///     标记条目进入销毁状态；若当前无活跃引用则立即释放信号量，否则延后至最后一次引用释放时销毁。
        /// </summary>
        public void MarkForDisposal()
        {
            while (true)
            {
                var current = Volatile.Read(ref _state);
                if ((current & DisposedBit) != 0)
                {
                    return;
                }

                if (Interlocked.CompareExchange(ref _state, current | DisposedBit, current) == current)
                {
                    if (current == 0)
                    {
                        Dispose();
                    }

                    return;
                }
            }
        }

        /// <summary>
        ///     归还一次引用计数；若条目已标记销毁且本次归还使计数归零，则安全释放信号量。
        /// </summary>
        public void ReleaseReference()
        {
            if (Interlocked.Decrement(ref _state) == DisposedBit)
            {
                Dispose();
            }
        }

        /// <summary>
        ///     释放底层信号量资源。
        /// </summary>
        public void Dispose()
        {
            Semaphore.Dispose();
        }
    }
}
