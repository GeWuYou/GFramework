// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Globalization;
using GFramework.Core.Concurrency;

namespace GFramework.Core.Tests.Concurrency;

/// <summary>
///     验证 <see cref="AsyncKeyLockManager" /> 的按 Key 互斥、并发隔离、自动清理与释放语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class AsyncKeyLockManagerTests
{
    [Test]
    public async Task AcquireLockAsync_Should_ReturnValidHandle()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager();

        // Act
        await using var handle = await manager.AcquireLockAsync("test-key").ConfigureAwait(false);

        // Assert
        Assert.That(handle, Is.Not.Null);
        Assert.That(handle.Key, Is.EqualTo("test-key"));
        Assert.That(handle.AcquiredTicks, Is.GreaterThan(0));
    }

    [Test]
    public async Task AcquireLockAsync_WithSameKey_Should_SerializeAccess()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager();
        var executionOrder = new List<int>();
        var activeHolders = 0;
        var maxConcurrentHolders = 0;
        var tasks = new List<Task>();

        // Act
        for (var i = 0; i < 8; i++)
        {
            var index = i;
            tasks.Add(Task.Run(async () =>
            {
                await using ((await manager.AcquireLockAsync("same-key").ConfigureAwait(false)).ConfigureAwait(false))
                {
                    var current = Interlocked.Increment(ref activeHolders);
                    UpdateMax(ref maxConcurrentHolders, current);
                    executionOrder.Add(index);
                    await Task.Yield();
                    Interlocked.Decrement(ref activeHolders);
                }
            }));
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);

        // Assert
        Assert.That(maxConcurrentHolders, Is.EqualTo(1));
        Assert.That(executionOrder, Has.Count.EqualTo(8));
        Assert.That(executionOrder.Distinct().Count(), Is.EqualTo(8));
    }

    [Test]
    public async Task AcquireLockAsync_WithDifferentKeys_Should_AllowConcurrentAccess()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager();
        var bothAcquired = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var arrivedCount = 0;

        async Task RunKeyAsync(string key)
        {
            await using ((await manager.AcquireLockAsync(key).ConfigureAwait(false)).ConfigureAwait(false))
            {
                if (Interlocked.Increment(ref arrivedCount) == 2)
                {
                    bothAcquired.TrySetResult();
                }

                await bothAcquired.Task.WaitAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
            }
        }

        // Act & Assert - 两个不同 key 必须能同时进入临界区，否则 barrier 等待会超时失败
        await Task.WhenAll(RunKeyAsync("key-a"), RunKeyAsync("key-b")).ConfigureAwait(false);
        Assert.That(arrivedCount, Is.EqualTo(2));
    }

    [Test]
    public async Task Dispose_Should_ReleaseHandle()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager();
        var handle = await manager.AcquireLockAsync("test-key").ConfigureAwait(false);

        // Act
        await handle.DisposeAsync().ConfigureAwait(false);

        // Assert - 应该能再次获取锁
        var handle2 = await manager.AcquireLockAsync("test-key").ConfigureAwait(false);
        await using var handle2Scope = handle2.ConfigureAwait(false);
        Assert.That(handle2, Is.Not.Null);
    }

    [Test]
    public async Task ConcurrentAcquire_Should_EnforcePerKeyMutualExclusion()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager();
        const int keyCount = 10;
        const int totalOperations = 100;
        var activePerKey = new int[keyCount];
        var maxPerKey = new int[keyCount];
        var completed = 0;
        var tasks = new List<Task>(totalOperations);

        // Act
        for (var i = 0; i < totalOperations; i++)
        {
            var bucket = i % keyCount;
            var key = string.Create(CultureInfo.InvariantCulture, $"key-{bucket}");
            tasks.Add(Task.Run(async () =>
            {
                await using ((await manager.AcquireLockAsync(key).ConfigureAwait(false)).ConfigureAwait(false))
                {
                    var current = Interlocked.Increment(ref activePerKey[bucket]);
                    UpdateMax(ref maxPerKey[bucket], current);
                    await Task.Yield();
                    Interlocked.Decrement(ref activePerKey[bucket]);
                    Interlocked.Increment(ref completed);
                }
            }));
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
        var stats = manager.GetStatistics();

        // Assert
        Assert.That(completed, Is.EqualTo(totalOperations));
        Assert.That(maxPerKey, Has.All.EqualTo(1));
        Assert.That(stats.TotalAcquired, Is.EqualTo(totalOperations));
        Assert.That(stats.TotalReleased, Is.EqualTo(totalOperations));
        Assert.That(manager.GetActiveLocks().Values.Select(static info => info.ReferenceCount), Has.All.EqualTo(0));
    }

    [Test]
    public async Task ConcurrentAcquireSameKey_Should_SerializeAccess()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager();
        var counter = 0;
        var tasks = new List<Task>(100);

        // Act
        for (var i = 0; i < 100; i++)
        {
            tasks.Add(Task.Run(async () =>
            {
                await using ((await manager.AcquireLockAsync("same-key").ConfigureAwait(false)).ConfigureAwait(false))
                {
                    var temp = counter;
                    await Task.Yield();
                    counter = temp + 1;
                }
            }));
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);

        // Assert
        Assert.That(counter, Is.EqualTo(100));
    }

    [Test]
    public async Task Cleanup_Should_RemoveUnusedLocks()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager(
            cleanupInterval: TimeSpan.FromMilliseconds(20),
            lockTimeout: TimeSpan.FromMilliseconds(30));

        // Act
        await using (await manager.AcquireLockAsync("temp-key").ConfigureAwait(false))
        {
            // 持有并立即释放锁，等待后台清理回收
        }

        var cleaned = await WaitUntilAsync(
            () => manager.GetStatistics().TotalCleaned > 0,
            TimeSpan.FromSeconds(2)).ConfigureAwait(false);

        // Assert
        Assert.That(cleaned, Is.True);
        Assert.That(manager.GetStatistics().TotalCleaned, Is.GreaterThan(0));
    }

    [Test]
    public async Task Cleanup_Should_NotRemoveActiveLocks()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager(
            cleanupInterval: TimeSpan.FromMilliseconds(20),
            lockTimeout: TimeSpan.FromMilliseconds(30));

        // Act - 同时持有活跃锁并制造一个已释放锁，确保清理周期真实执行后再断言活跃锁仍被保留
        await using var activeHandle = await manager.AcquireLockAsync("active-key").ConfigureAwait(false);
        await using ((await manager.AcquireLockAsync("temp-key").ConfigureAwait(false)).ConfigureAwait(false))
        {
        }

        var cleaned = await WaitUntilAsync(
            () => manager.GetStatistics().TotalCleaned > 0,
            TimeSpan.FromSeconds(2)).ConfigureAwait(false);

        var activeLocks = manager.GetActiveLocks();

        // Assert
        Assert.That(cleaned, Is.True);
        Assert.That(activeLocks.ContainsKey("active-key"), Is.True);
        Assert.That(activeLocks.ContainsKey("temp-key"), Is.False);
    }

    [Test]
    public async Task GetStatistics_Should_ReturnCorrectCounts()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager();

        // Act
        await using (await manager.AcquireLockAsync("key1").ConfigureAwait(false))
        {
            var handle2 = await manager.AcquireLockAsync("key2").ConfigureAwait(false);
            await using var handle2Scope = handle2.ConfigureAwait(false);
            var stats = manager.GetStatistics();

            // Assert
            Assert.That(stats.TotalAcquired, Is.EqualTo(2));
            Assert.That(stats.ActiveLockCount, Is.EqualTo(2));
        }

        var finalStats = manager.GetStatistics();
        Assert.That(finalStats.TotalReleased, Is.EqualTo(2));
    }

    [Test]
    public async Task GetActiveLocks_Should_ReturnCurrentLocks()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager();

        // Act
        await using var handle1 = await manager.AcquireLockAsync("key1").ConfigureAwait(false);
        var handle2 = await manager.AcquireLockAsync("key2").ConfigureAwait(false);
        await using var handle2Scope = handle2.ConfigureAwait(false);

        var activeLocks = manager.GetActiveLocks();

        // Assert
        Assert.That(activeLocks.Count, Is.EqualTo(2));
        Assert.That(activeLocks.ContainsKey("key1"), Is.True);
        Assert.That(activeLocks.ContainsKey("key2"), Is.True);
        Assert.That(activeLocks["key1"].ReferenceCount, Is.EqualTo(1));
    }

    [Test]
    public async Task AcquireLockAsync_AfterDispose_Should_ThrowObjectDisposedException()
    {
        // Arrange
        var manager = new AsyncKeyLockManager();
        manager.Dispose();

        // Act & Assert
        await Assert.ThrowsAsync<ObjectDisposedException>(() => manager.AcquireLockAsync("test-key").AsTask());
    }

    [Test]
    public async Task AcquireLockAsync_WithCancellation_Should_ThrowOperationCanceledException()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager();
        using var cts = new CancellationTokenSource();

        // 先获取锁
        await using var handle = await manager.AcquireLockAsync("test-key", cts.Token).ConfigureAwait(false);

        // Act
        await cts.CancelAsync().ConfigureAwait(false);

        // Assert
        await Assert.CatchAsync<OperationCanceledException>(() =>
            manager.AcquireLockAsync("test-key", cts.Token).AsTask()).ConfigureAwait(false);
    }

    [Test]
    public void AcquireLock_Sync_Should_Work()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager();

        // Act
        using var handle = manager.AcquireLock("test-key");

        // Assert
        Assert.That(handle, Is.Not.Null);
        Assert.That(handle.Key, Is.EqualTo("test-key"));
    }

    [Test]
    public async Task CleanupDuringAcquire_Should_NotCauseRaceCondition()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager(
            cleanupInterval: TimeSpan.FromMilliseconds(15),
            lockTimeout: TimeSpan.FromMilliseconds(20));

        // 预先释放一个临时键，确保定时清理在并发工作期间有可回收目标并真实触发
        await using ((await manager.AcquireLockAsync("stale-seed").ConfigureAwait(false)).ConfigureAwait(false))
        {
        }

        const int workerCount = 12;
        const int minIterationsPerWorker = 10;
        var activePerKey = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);
        var maxConcurrent = 0;
        var completed = 0;
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(2);
        var tasks = new List<Task>(workerCount);

        // Act - 并发获取/释放锁直至至少完成规定轮次且后台定时清理已真实执行
        for (var i = 0; i < workerCount; i++)
        {
            tasks.Add(Task.Run(async () =>
            {
                var iteration = 0;
                while (iteration < minIterationsPerWorker ||
                       (manager.GetStatistics().TotalCleaned == 0 && DateTime.UtcNow < deadline))
                {
                    var key = string.Create(CultureInfo.InvariantCulture, $"key-{iteration % 5}");
                    await using ((await manager.AcquireLockAsync(key).ConfigureAwait(false)).ConfigureAwait(false))
                    {
                        var current = activePerKey.AddOrUpdate(key, 1, static (_, value) => value + 1);
                        UpdateMax(ref maxConcurrent, current);
                        await Task.Yield();
                        activePerKey.AddOrUpdate(key, 0, static (_, value) => value - 1);
                        Interlocked.Increment(ref completed);
                    }

                    iteration++;
                }
            }));
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
        var stats = manager.GetStatistics();

        // Assert
        Assert.That(stats.TotalCleaned, Is.GreaterThan(0));
        Assert.That(completed, Is.GreaterThanOrEqualTo(workerCount * minIterationsPerWorker));
        Assert.That(maxConcurrent, Is.EqualTo(1));
        Assert.That(stats.TotalAcquired, Is.EqualTo(completed + 1));
        Assert.That(stats.TotalReleased, Is.EqualTo(completed + 1));
        Assert.That(manager.GetActiveLocks().Values.Select(static info => info.ReferenceCount), Has.All.EqualTo(0));
    }

    [Test]
    public void MultipleDispose_Should_BeSafe()
    {
        // Arrange
        var manager = new AsyncKeyLockManager();

        // Act & Assert
        Assert.DoesNotThrow(() =>
        {
            manager.Dispose();
            manager.Dispose();
        });
        Assert.Throws<ObjectDisposedException>(() => manager.AcquireLock("test-key"));
    }

    [Test]
    public async Task HandleDispose_MultipleTimes_Should_ReleaseOnce()
    {
        // Arrange
        using var manager = new AsyncKeyLockManager();
        var handle = await manager.AcquireLockAsync("test-key").ConfigureAwait(false);

        // Act
        await handle.DisposeAsync().ConfigureAwait(false);
        await handle.DisposeAsync().ConfigureAwait(false);
        handle.Dispose();

        // Assert - 多次释放同一句柄只应释放一次，且不影响后续重新获取
        var stats = manager.GetStatistics();
        Assert.That(stats.TotalAcquired, Is.EqualTo(1));
        Assert.That(stats.TotalReleased, Is.EqualTo(1));
        Assert.That(manager.GetActiveLocks()["test-key"].ReferenceCount, Is.EqualTo(0));

        var reacquired = await manager.AcquireLockAsync("test-key").ConfigureAwait(false);
        await using var reacquiredScope = reacquired.ConfigureAwait(false);
        Assert.That(reacquired.Key, Is.EqualTo("test-key"));
    }

    [Test]
    public void Constructor_WithInvalidIntervals_Should_ThrowArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = new AsyncKeyLockManager(cleanupInterval: TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = new AsyncKeyLockManager(cleanupInterval: TimeSpan.FromMilliseconds(-1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => _ = new AsyncKeyLockManager(lockTimeout: TimeSpan.FromMilliseconds(-1)));
    }

    [Test]
    public async Task AcquireLock_WithNullOrEmptyKey_Should_ThrowArgumentException()
    {
        using var manager = new AsyncKeyLockManager();

        Assert.Throws<ArgumentNullException>(() => manager.AcquireLock(null!));
        Assert.Throws<ArgumentException>(() => manager.AcquireLock(string.Empty));
        await Assert.ThrowsAsync<ArgumentNullException>(() => manager.AcquireLockAsync(null!).AsTask()).ConfigureAwait(false);
        await Assert.ThrowsAsync<ArgumentException>(() => manager.AcquireLockAsync(string.Empty).AsTask()).ConfigureAwait(false);
    }

    [Test]
    public async Task Dispose_WhileLockIsHeld_Should_DeferSemaphoreDisposalUntilHandleReleases()
    {
        var manager = new AsyncKeyLockManager();
        var handle = await manager.AcquireLockAsync("in-flight-key").ConfigureAwait(false);

        manager.Dispose();

        // 管理器已释放后，现有持有者释放句柄不应抛出 ObjectDisposedException。
        await Assert.DoesNotThrowAsync(async () => await handle.DisposeAsync().ConfigureAwait(false)).ConfigureAwait(false);
        Assert.That(manager.GetStatistics().TotalReleased, Is.EqualTo(1));
    }

    [Test]
    public async Task AggressiveCleanup_WithContendedSameKey_Should_PreserveStrictMutualExclusion()
    {
        using var manager = new AsyncKeyLockManager(
            cleanupInterval: TimeSpan.FromMilliseconds(1),
            lockTimeout: TimeSpan.Zero);

        var activeHolders = 0;
        var maxConcurrentHolders = 0;
        var tasks = new List<Task>(16);

        for (var i = 0; i < 16; i++)
        {
            tasks.Add(Task.Run(async () =>
            {
                for (var round = 0; round < 30; round++)
                {
                    await using ((await manager.AcquireLockAsync("hot-key").ConfigureAwait(false)).ConfigureAwait(false))
                    {
                        var current = Interlocked.Increment(ref activeHolders);
                        UpdateMax(ref maxConcurrentHolders, current);
                        await Task.Yield();
                        Interlocked.Decrement(ref activeHolders);
                    }
                }
            }));
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);

        Assert.That(maxConcurrentHolders, Is.EqualTo(1));
    }

    private static void UpdateMax(ref int target, int candidate)
    {
        int current;
        while (candidate > (current = Volatile.Read(ref target)))
        {
            if (Interlocked.CompareExchange(ref target, candidate, current) == current)
            {
                break;
            }
        }
    }

    private static async Task<bool> WaitUntilAsync(Func<bool> predicate, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (!predicate())
        {
            if (DateTime.UtcNow >= deadline)
            {
                return false;
            }

            await Task.Delay(10).ConfigureAwait(false);
        }

        return true;
    }
}
