// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine.Instructions;
using NUnit.Framework;

namespace GFramework.Core.Tests.Coroutine;

/// <summary>
///     WaitForTask 与 WaitForTask&lt;T&gt; 的单元测试类。
/// </summary>
[TestFixture]
[Category("Unit")]
public class WaitForTaskTests
{
    /// <summary>
    ///     验证 WaitForTask 初始状态为未完成
    /// </summary>
    [Test]
    public void WaitForTask_Should_Not_Be_Done_Initially()
    {
        var tcs = new TaskCompletionSource<object?>();
        var wait = new WaitForTask(tcs.Task);

        Assert.That(wait.IsDone, Is.False);
    }

    /// <summary>
    ///     验证 WaitForTask 应该在 Task 完成后立即反映完成状态
    /// </summary>
    [Test]
    public void WaitForTask_Should_Be_Done_After_Task_Completes()
    {
        var tcs = new TaskCompletionSource<object?>();
        var wait = new WaitForTask(tcs.Task);

        Assert.That(wait.IsDone, Is.False);

        tcs.SetResult(null);

        Assert.That(wait.IsDone, Is.True);
    }

    /// <summary>
    ///     验证 WaitForTask 应该处理已完成的 Task
    /// </summary>
    [Test]
    public void WaitForTask_Should_Handle_Already_Completed_Task()
    {
        var wait = new WaitForTask(Task.CompletedTask);

        Assert.That(wait.IsDone, Is.True);
    }

    /// <summary>
    ///     验证 WaitForTask 应该处理失败的 Task
    /// </summary>
    [Test]
    public void WaitForTask_Should_Handle_Faulted_Task()
    {
        var tcs = new TaskCompletionSource<object?>();
        var wait = new WaitForTask(tcs.Task);

        tcs.SetException(new InvalidOperationException("Test exception"));

        Assert.That(wait.IsDone, Is.True);
    }

    /// <summary>
    ///     验证 WaitForTask 应该处理取消的 Task
    /// </summary>
    [Test]
    public void WaitForTask_Should_Handle_Cancelled_Task()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var task = Task.FromCanceled(cts.Token);
        var wait = new WaitForTask(task);

        Assert.That(wait.IsDone, Is.True);
    }

    /// <summary>
    ///     验证 WaitForTask 在 task 为 null 时抛出 ArgumentNullException
    /// </summary>
    [Test]
    public void WaitForTask_Should_Throw_ArgumentNullException_When_Task_Is_Null()
    {
        Assert.Throws<ArgumentNullException>(() => new WaitForTask(null!));
    }

    /// <summary>
    ///     验证 WaitForTask&lt;T&gt; 初始状态为未完成
    /// </summary>
    [Test]
    public void WaitForTaskOfT_Should_Not_Be_Done_Initially()
    {
        var tcs = new TaskCompletionSource<int>();
        var wait = new WaitForTask<int>(tcs.Task);

        Assert.That(wait.IsDone, Is.False);
    }

    /// <summary>
    ///     验证 WaitForTask&lt;T&gt; 应该在 Task 完成后立即反映完成状态
    /// </summary>
    [Test]
    public void WaitForTaskOfT_Should_Be_Done_After_Task_Completes()
    {
        var tcs = new TaskCompletionSource<int>();
        var wait = new WaitForTask<int>(tcs.Task);

        Assert.That(wait.IsDone, Is.False);

        tcs.SetResult(42);

        Assert.That(wait.IsDone, Is.True);
    }

    /// <summary>
    ///     验证 WaitForTask&lt;T&gt; 应该返回 Task 的结果
    /// </summary>
    [Test]
    public void WaitForTaskOfT_Should_Return_Task_Result()
    {
        var tcs = new TaskCompletionSource<int>();
        var wait = new WaitForTask<int>(tcs.Task);

        tcs.SetResult(42);

        Assert.That(wait.Result, Is.EqualTo(42));
    }

    /// <summary>
    ///     验证 WaitForTask&lt;T&gt; 应该处理已完成的 Task
    /// </summary>
    [Test]
    public void WaitForTaskOfT_Should_Handle_Already_Completed_Task()
    {
        var wait = new WaitForTask<int>(Task.FromResult(42));

        Assert.That(wait.IsDone, Is.True);
        Assert.That(wait.Result, Is.EqualTo(42));
    }

    /// <summary>
    ///     验证 WaitForTask&lt;T&gt; 应该处理失败的 Task
    /// </summary>
    [Test]
    public void WaitForTaskOfT_Should_Handle_Faulted_Task()
    {
        var tcs = new TaskCompletionSource<int>();
        var wait = new WaitForTask<int>(tcs.Task);

        tcs.SetException(new InvalidOperationException("Test exception"));

        Assert.That(wait.IsDone, Is.True);

        Assert.Throws<InvalidOperationException>(() =>
        {
            _ = wait.Result;
        });
    }

    /// <summary>
    ///     验证 WaitForTask&lt;T&gt; 在 task 为 null 时抛出 ArgumentNullException
    /// </summary>
    [Test]
    public void WaitForTaskOfT_Should_Throw_ArgumentNullException_When_Task_Is_Null()
    {
        Assert.Throws<ArgumentNullException>(() => new WaitForTask<int>(null!));
    }

    /// <summary>
    ///     验证 WaitForTask 实现 IYieldInstruction 接口
    /// </summary>
    [Test]
    public void WaitForTask_Should_Implement_IYieldInstruction()
    {
        var wait = new WaitForTask(Task.CompletedTask);

        Assert.That(wait, Is.InstanceOf<IYieldInstruction>());
    }

    /// <summary>
    ///     验证 WaitForTask&lt;T&gt; 实现 IYieldInstruction 接口
    /// </summary>
    [Test]
    public void WaitForTaskOfT_Should_Implement_IYieldInstruction()
    {
        var wait = new WaitForTask<int>(Task.FromResult(42));

        Assert.That(wait, Is.InstanceOf<IYieldInstruction>());
    }

    /// <summary>
    ///     验证 WaitForTask 的 Update 方法不影响状态
    /// </summary>
    [Test]
    public void WaitForTask_Update_Should_Not_Affect_State()
    {
        var tcs = new TaskCompletionSource<object?>();
        var wait = new WaitForTask(tcs.Task);

        wait.Update(0.1);
        Assert.That(wait.IsDone, Is.False);

        wait.Update(1.0);
        Assert.That(wait.IsDone, Is.False);
    }

    /// <summary>
    ///     验证 WaitForTask&lt;T&gt; 的 Update 方法不影响状态
    /// </summary>
    [Test]
    public void WaitForTaskOfT_Update_Should_Not_Affect_State()
    {
        var tcs = new TaskCompletionSource<int>();
        var wait = new WaitForTask<int>(tcs.Task);

        wait.Update(0.1);
        Assert.That(wait.IsDone, Is.False);

        wait.Update(1.0);
        Assert.That(wait.IsDone, Is.False);
    }

    /// <summary>
    ///     验证 WaitForTask 在异步信号完成后能够正确转为已完成状态
    /// </summary>
    [Test]
    public async Task WaitForTask_Should_Complete_When_Async_Task_Completes()
    {
        var gate = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var task = Task.Run(async () => await gate.Task.ConfigureAwait(false));
        var wait = new WaitForTask(task);

        Assert.That(wait.IsDone, Is.False);

        gate.SetResult(null);
        await task.ConfigureAwait(false);

        Assert.That(wait.IsDone, Is.True);
    }

    /// <summary>
    ///     验证 WaitForTask&lt;T&gt; 在异步操作完成后能够正确获取结果
    /// </summary>
    [Test]
    public async Task WaitForTaskOfT_Should_Get_Result_From_Async_Operation()
    {
        const int expectedValue = 123;
        var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var task = Task.Run(async () => await gate.Task.ConfigureAwait(false));
        var wait = new WaitForTask<int>(task);

        Assert.That(wait.IsDone, Is.False);

        gate.SetResult(expectedValue);
        await task.ConfigureAwait(false);

        Assert.That(wait.IsDone, Is.True);
        Assert.That(wait.Result, Is.EqualTo(expectedValue));
    }
}
