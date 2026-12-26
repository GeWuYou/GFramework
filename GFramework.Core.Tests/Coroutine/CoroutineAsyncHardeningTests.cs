// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine;
using GFramework.Core.Time;
using NUnit.Framework;

namespace GFramework.Core.Tests.Coroutine;

/// <summary>
///     验证 <see cref="CoroutineScheduler" /> 异步等待器在续体抛异常、谓词自毁与销毁重入场景下的快照清理与池安全性。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class CoroutineAsyncHardeningTests
{
    /// <summary>
    ///     验证某个内联续体抛出异常后，快照仍会在 finally 中清空，后续新租赁的等待器不会因旧快照残留而被提前完成。
    /// </summary>
    [Test]
    public async Task AdvanceAsyncWaiters_WhenContinuationThrows_ShouldClearSnapshotsWithoutCorruptingPool()
    {
        using var scheduler = new CoroutineScheduler(new FakeTimeSource());
        var throwingTask = scheduler.WaitNextFrameAsync();
        var siblingTask = scheduler.WaitNextFrameAsync();
        throwingTask.ConfigureAwait(false).GetAwaiter().OnCompleted(() => throw new InvalidOperationException("inline boom"));

        Assert.Throws<InvalidOperationException>(() =>
            scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016));

        Assert.That(siblingTask.IsCompletedSuccessfully, Is.True, "同帧其它等待器不应因前序续体异常而永久挂起");
        await siblingTask.ConfigureAwait(false);

        var nextWait = scheduler.WaitFramesAsync(2);
        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        Assert.That(nextWait.IsCompleted, Is.False, "两帧等待在第一帧推进后不应因上一帧快照残留而被提前完成");

        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);
        Assert.That(nextWait.IsCompleted, Is.True);
        await nextWait.ConfigureAwait(false);
    }

    /// <summary>
    ///     验证谓词在推进求值期间销毁调度器或抛出异常时不会遍历悬空节点，且其余等待器被安全取消。
    /// </summary>
    [Test]
    public void WaitUntilAsync_WhenPredicateThrowsOrDisposesScheduler_ShouldNotThrowNullReference()
    {
        var scheduler = new CoroutineScheduler(new FakeTimeSource());
        var firstCalls = 0;
        var secondCalls = 0;
        var first = scheduler.WaitUntilAsync(() =>
        {
            if (++firstCalls > 1)
            {
                throw new InvalidOperationException("predicate boom");
            }

            return false;
        });
        var second = scheduler.WaitUntilAsync(() =>
        {
            if (++secondCalls > 1)
            {
                scheduler.Dispose();
            }

            return false;
        });
        var third = scheduler.WaitUntilAsync(() => false);

        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);

        Assert.Multiple(() =>
        {
            Assert.That(first.IsFaulted || first.IsCanceled, Is.True);
            Assert.That(second.IsCanceled, Is.True);
            Assert.That(third.IsCanceled, Is.True);
        });
    }

    /// <summary>
    ///     验证谓词在首次同步注册求值期间直接销毁调度器时返回已取消任务而非向已释放队列入队。
    /// </summary>
    [Test]
    public void WaitUntilAsync_WhenInitialPredicateDisposesScheduler_ShouldReturnCanceledWithoutEnqueuing()
    {
        var scheduler = new CoroutineScheduler(new FakeTimeSource());
        var waitTask = scheduler.WaitUntilAsync(() =>
        {
            scheduler.Dispose();
            return false;
        });

        Assert.That(waitTask.IsCanceled, Is.True);
    }

    /// <summary>
    ///     验证就绪续体在推进循环中销毁调度器时，同批快照中尚未派发的后续等待器收到取消而非完成。
    /// </summary>
    [Test]
    public void AdvanceAsyncWaiters_WhenContinuationDisposesScheduler_ShouldCancelRemainingWaiters()
    {
        var scheduler = new CoroutineScheduler(new FakeTimeSource());
        var first = scheduler.WaitNextFrameAsync();
        var second = scheduler.WaitNextFrameAsync();
        first.ConfigureAwait(false).GetAwaiter().OnCompleted(() => scheduler.Dispose());

        scheduler.Update(CoroutineExecutionStage.Update, 0.016, 0.016);

        Assert.Multiple(() =>
        {
            Assert.That(first.IsCompletedSuccessfully, Is.True);
            Assert.That(second.IsCanceled, Is.True);
        });
    }
}
