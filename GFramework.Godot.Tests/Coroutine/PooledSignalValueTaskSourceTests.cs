// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading.Tasks.Sources;
using GFramework.Godot.Coroutine;
using Godot;

namespace GFramework.Godot.Tests.Coroutine;

/// <summary>
///     验证 <see cref="PooledSignalValueTaskSource" /> 的令牌守卫、池回收保护与跨线程取消异步续体契约。
/// </summary>
[TestFixture]
[Category("Unit")]
[NonParallelizable]
public sealed class PooledSignalValueTaskSourceTests
{
    /// <summary>验证 Pending 与过期令牌读取均抛出 <see cref="InvalidOperationException" /> 且不破坏池化等待器。</summary>
    [Test]
    public void StaleToken_And_PendingGetResult_Should_Throw_Without_Corrupting_Pool()
    {
        var source = PooledSignalValueTaskSource.Rent();
        source.BeginManagedWaitForTests();
        var firstToken = source.Token;

        // Pending 状态下读取不得清空状态或误回池。
        Assert.Throws<InvalidOperationException>(() => source.GetResult(firstToken));

        source.CompleteSignal([]);
        var result = source.GetResult(firstToken);
        Assert.That(result, Is.Empty);

        // 过期令牌重复读取不得损坏实例或导致重复入池。
        Assert.Throws<InvalidOperationException>(() => source.GetResult(firstToken));

        var second = PooledSignalValueTaskSource.Rent();
        second.BeginManagedWaitForTests();
        var secondToken = second.Token;
        Assert.Throws<InvalidOperationException>(() => source.GetResult(firstToken));
        Assert.That(second.GetStatus(secondToken), Is.EqualTo(ValueTaskSourceStatus.Pending));

        second.CompleteSignal([]);
        Assert.That(second.GetResult(secondToken), Is.Empty);
    }

    /// <summary>验证后台线程触发取消时不会在取消线程内联执行续体，且保留终结标记不回池。</summary>
    [Test]
    public void OffThreadCancellation_Should_Not_Run_Continuation_Inline_And_Should_Not_Recycle()
    {
        using var cts = new CancellationTokenSource();
        var source = PooledSignalValueTaskSource.Rent();
        source.BeginManagedWaitForTests(cts.Token);
        var token = source.Token;

        using var continuationDone = new ManualResetEventSlim(initialState: false);
        var continuationThreadId = 0;
        var cancelThreadId = 0;
        Exception? observedException = null;

        source.OnCompleted(
            _ =>
            {
                continuationThreadId = System.Environment.CurrentManagedThreadId;
                try
                {
                    source.GetResult(token);
                }
                catch (Exception ex)
                {
                    observedException = ex;
                }
                finally
                {
                    continuationDone.Set();
                }
            },
            state: null,
            token,
            ValueTaskSourceOnCompletedFlags.None);

        var cancelThread = new Thread(() =>
        {
            cancelThreadId = System.Environment.CurrentManagedThreadId;
            cts.Cancel();
        })
        {
            IsBackground = true,
        };
        cancelThread.Start();
        cancelThread.Join();

        Assert.That(continuationDone.Wait(TimeSpan.FromSeconds(5), CancellationToken.None), Is.True);
        Assert.That(continuationThreadId, Is.Not.EqualTo(0));
        Assert.That(continuationThreadId, Is.Not.EqualTo(cancelThreadId));
        Assert.That(observedException, Is.InstanceOf<OperationCanceledException>());

        // 未回收实例仍保持已完成状态，晚到的信号触发必须被忽略而不得抛出或修改核心状态。
        Assert.DoesNotThrow(() => source.CompleteSignal([]));
        Assert.That(source.GetStatus(token), Is.EqualTo(ValueTaskSourceStatus.Canceled));
    }
}
