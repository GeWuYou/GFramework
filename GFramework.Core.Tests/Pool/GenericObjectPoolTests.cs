// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GFramework.Core.Pool;
using NUnit.Framework;

namespace GFramework.Core.Tests.Pool;

/// <summary>
///     验证通用泛型对象池 <see cref="ObjectPool{T}" /> 与值类型借用作用域 <see cref="PooledObject{T}" />
///     在单线程与线程安全模式下的生命周期、容量上限、异常隔离与并发契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GenericObjectPoolTests
{
    /// <summary>
    ///     验证 <see cref="ObjectPool{T}" /> 在线程安全与单线程模式下均能正确复用实例并触发回调。
    /// </summary>
    /// <param name="threadSafe">是否启用内部线程同步。</param>
    [TestCase(true)]
    [TestCase(false)]
    public void GetAndRelease_ShouldReuseInstancesAndInvokeLifecycleCallbacks(bool threadSafe)
    {
        var created = 0;
        var got = 0;
        var released = 0;
        var destroyed = 0;

        using var pool = new ObjectPool<PooledBox>(
            createFunc: () => new PooledBox(++created),
            onGet: box =>
            {
                got++;
                box.Active = true;
            },
            onRelease: box =>
            {
                released++;
                box.Active = false;
                box.Payload = 0;
            },
            onDestroy: _ => destroyed++,
            maxCapacity: 4,
            threadSafe: threadSafe);

        var first = pool.Get();
        first.Payload = 42;
        pool.Release(first);

        var second = pool.Get();
        var stats = pool.GetStatistics();

        Assert.Multiple(() =>
        {
            Assert.That(pool.IsThreadSafe, Is.EqualTo(threadSafe));
            Assert.That(second, Is.SameAs(first));
            Assert.That(second.Payload, Is.EqualTo(0));
            Assert.That(second.Active, Is.True);
            Assert.That(created, Is.EqualTo(1));
            Assert.That(got, Is.EqualTo(2));
            Assert.That(released, Is.EqualTo(1));
            Assert.That(destroyed, Is.EqualTo(0));
            Assert.That(pool.CountActive, Is.EqualTo(1));
            Assert.That(pool.CountInactive, Is.EqualTo(0));
            Assert.That(pool.CountAll, Is.EqualTo(1));
            Assert.That(stats.TotalAcquired, Is.EqualTo(2));
            Assert.That(stats.TotalReleased, Is.EqualTo(1));
        });

        pool.Release(second);
    }

    /// <summary>
    ///     验证 <see cref="PooledObject{T}" /> 在 <see langword="using" /> 退出时自动归还，且默认空值安全可释放但不可访问 <see cref="PooledObject{T}.Value" />。
    /// </summary>
    [Test]
    public void PooledObject_RentScope_ShouldReturnOnDisposeAndRejectDefaultValueAccess()
    {
        using var pool = new ObjectPool<PooledBox>(() => new PooledBox(1));

        PooledBox captured;
        using (var scope = pool.Get(out var box))
        {
            captured = box;
            Assert.That(scope.Value, Is.SameAs(box));
            Assert.That(pool.CountActive, Is.EqualTo(1));
        }

        Assert.That(pool.CountInactive, Is.EqualTo(1));

        using (var scoped = pool.GetScoped())
        {
            Assert.That(scoped.Value, Is.SameAs(captured));
            Assert.That(pool.CountInactive, Is.EqualTo(0));
        }

        Assert.That(pool.CountInactive, Is.EqualTo(1));

        var defaultScope = default(PooledObject<PooledBox>);
        Assert.DoesNotThrow(() => defaultScope.Dispose());
        Assert.Throws<InvalidOperationException>(() => _ = defaultScope.Value);
    }

    /// <summary>
    ///     验证容量上限会裁剪预热数量并在空闲栈满时销毁多余归还实例。
    /// </summary>
    [Test]
    public void MaxCapacity_ShouldClampPrewarmAndDestroyExcessReturns()
    {
        var destroyed = 0;
        var nextId = 0;

        using var pool = new ObjectPool<PooledBox>(
            createFunc: () => new PooledBox(++nextId),
            onDestroy: _ => destroyed++,
            maxCapacity: 2,
            threadSafe: false);

        pool.Prewarm(5);
        Assert.That(pool.CountInactive, Is.EqualTo(2));

        var a = pool.Get();
        var b = pool.Get();
        var c = pool.Get();

        pool.Release(a);
        pool.Release(b);
        pool.Release(c);

        Assert.Multiple(() =>
        {
            Assert.That(pool.CountInactive, Is.EqualTo(2));
            Assert.That(destroyed, Is.EqualTo(1));
            Assert.That(pool.GetStatistics().TotalDestroyed, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证重复归还同一实例会抛出 <see cref="InvalidOperationException" /> 以防止空闲栈污染。
    /// </summary>
    [Test]
    public void Release_WhenAlreadyInPool_ShouldThrowInvalidOperationException()
    {
        using var pool = new ObjectPool<PooledBox>(() => new PooledBox(1));
        var box = pool.Get();
        pool.Release(box);

        Assert.Throws<InvalidOperationException>(() => pool.Release(box));
    }

    /// <summary>
    ///     验证超出容量上限而被销毁淘汰的实例再次归还时抛出 <see cref="InvalidOperationException" />，且不重复触发回调。
    /// </summary>
    /// <param name="threadSafe">是否启用内部线程同步。</param>
    [TestCase(true)]
    [TestCase(false)]
    public void Release_WhenObjectWasDiscardedDueToMaxCapacity_SecondReleaseThrowsWithoutReinvokingCallbacks(
        bool threadSafe)
    {
        var nextId = 0;
        var releaseCount = 0;
        var destroyCount = 0;

        using var pool = new ObjectPool<PooledBox>(
            createFunc: () => new PooledBox(++nextId),
            onRelease: _ => releaseCount++,
            onDestroy: _ => destroyCount++,
            maxCapacity: 1,
            threadSafe: threadSafe);

        var kept = pool.Get();
        var discarded = pool.Get();

        pool.Release(kept);
        pool.Release(discarded);

        Assert.Throws<InvalidOperationException>(() => pool.Release(discarded));

        var stats = pool.GetStatistics();
        Assert.Multiple(() =>
        {
            Assert.That(releaseCount, Is.EqualTo(2));
            Assert.That(destroyCount, Is.EqualTo(1));
            Assert.That(pool.CountInactive, Is.EqualTo(1));
            Assert.That(pool.CountActive, Is.EqualTo(0));
            Assert.That(stats.TotalReleased, Is.EqualTo(2));
            Assert.That(stats.TotalDestroyed, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证池释放后迟到归还的实例若再次归还，会抛出 <see cref="InvalidOperationException" /> 且不重复触发销毁或重置回调。
    /// </summary>
    /// <param name="threadSafe">是否启用内部线程同步。</param>
    [TestCase(true)]
    [TestCase(false)]
    public void Release_AfterDispose_SecondReleaseThrowsWithoutReinvokingCallbacks(bool threadSafe)
    {
        var releaseCount = 0;
        var destroyCount = 0;

        var pool = new ObjectPool<PooledBox>(
            createFunc: () => new PooledBox(1),
            onRelease: _ => releaseCount++,
            onDestroy: _ => destroyCount++,
            threadSafe: threadSafe);

        var borrowed = pool.Get();
        pool.Dispose();

        pool.Release(borrowed);
        Assert.Throws<InvalidOperationException>(() => pool.Release(borrowed));

        var stats = pool.GetStatistics();
        Assert.Multiple(() =>
        {
            Assert.That(releaseCount, Is.EqualTo(1));
            Assert.That(destroyCount, Is.EqualTo(1));
            Assert.That(pool.CountActive, Is.EqualTo(0));
            Assert.That(pool.CountInactive, Is.EqualTo(0));
            Assert.That(stats.TotalReleased, Is.EqualTo(1));
            Assert.That(stats.TotalDestroyed, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证 <c>onGet</c>、<c>onRelease</c> 与 <c>onDestroy</c> 抛异常时池状态仍保持一致且聚合错误。
    /// </summary>
    [Test]
    public void CallbackExceptions_ShouldPreservePoolConsistency()
    {
        var destroyCalls = 0;
        var failGet = true;
        var failRelease = true;

        using var pool = new ObjectPool<PooledBox>(
            createFunc: () => new PooledBox(1),
            onGet: _ =>
            {
                if (failGet)
                {
                    throw new InvalidOperationException("get boom");
                }
            },
            onRelease: _ =>
            {
                if (failRelease)
                {
                    throw new InvalidOperationException("release boom");
                }
            },
            onDestroy: _ => destroyCalls++,
            threadSafe: false);

        Assert.Throws<InvalidOperationException>(() => _ = pool.Get());
        Assert.Multiple(() =>
        {
            Assert.That(pool.CountActive, Is.EqualTo(0));
            Assert.That(destroyCalls, Is.EqualTo(1));
        });

        failGet = false;
        var item = pool.Get();
        Assert.Throws<InvalidOperationException>(() => pool.Release(item));
        Assert.Multiple(() =>
        {
            Assert.That(pool.CountActive, Is.EqualTo(1));
            Assert.That(pool.CountInactive, Is.EqualTo(0));
        });

        failRelease = false;
        pool.Release(item);
        Assert.That(pool.CountInactive, Is.EqualTo(1));
    }

    /// <summary>
    ///     验证释放池后会销毁全部空闲实例、拒绝新的 <see cref="ObjectPool{T}.Get()" />，并将迟到归还的对象直接销毁。
    /// </summary>
    [Test]
    public void Dispose_ShouldDestroyIdleItemsRejectGetAndDestroyLateReturns()
    {
        var destroyed = new List<int>();
        var nextId = 0;

        var pool = new ObjectPool<PooledBox>(
            createFunc: () => new PooledBox(++nextId),
            onDestroy: box => destroyed.Add(box.Id));

        var borrowed = pool.Get();
        pool.Prewarm(2);
        pool.Dispose();
        pool.Dispose();

        Assert.Throws<ObjectDisposedException>(() => _ = pool.Get());

        pool.Release(borrowed);

        Assert.Multiple(() =>
        {
            Assert.That(pool.CountInactive, Is.EqualTo(0));
            Assert.That(destroyed, Has.Count.EqualTo(3));
            Assert.That(destroyed, Does.Contain(borrowed.Id));
        });
    }

    /// <summary>
    ///     验证线程安全模式在多线程并发借还下不会抛出异常且空闲保留数量不突破容量上限。
    /// </summary>
    [Test]
    public async Task ThreadSafeMode_ConcurrentRentAndReturn_ShouldRespectCapacity()
    {
        var nextId = 0;
        using var pool = new ObjectPool<PooledBox>(
            createFunc: () => new PooledBox(System.Threading.Interlocked.Increment(ref nextId)),
            maxCapacity: 8,
            threadSafe: true);

        var tasks = new Task[8];
        for (var i = 0; i < tasks.Length; i++)
        {
            tasks[i] = Task.Run(() =>
            {
                for (var j = 0; j < 200; j++)
                {
                    using var _ = pool.Get(out var box);
                    box.Payload = j;
                }
            });
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(pool.CountActive, Is.EqualTo(0));
            Assert.That(pool.CountInactive, Is.LessThanOrEqualTo(8));
        });
    }

    /// <summary>
    ///     用于验证泛型对象池生命周期回调的轻量测试对象。
    /// </summary>
    private sealed class PooledBox(int id)
    {
        /// <summary>
        ///     获取该测试实例的唯一递增编号。
        /// </summary>
        public int Id { get; } = id;

        /// <summary>
        ///     获取或设置实例是否处于活跃借出状态。
        /// </summary>
        public bool Active
        {
            get; set;
        }

        /// <summary>
        ///     获取或设置用于验证重置回调的负载值。
        /// </summary>
        public int Payload
        {
            get; set;
        }
    }
}
