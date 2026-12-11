// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using GFramework.Godot.Host;

namespace GFramework.Godot.Tests.Host;

/// <summary>
///     验证 <see cref="GodotHostLifecycle" /> 的单次启动、动作准入互斥、首次故障观测、
///     可取消关闭以及共享优雅关闭序列。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotHostLifecycleTests
{
    /// <summary>
    ///     验证启动前拒绝受控动作、重复启动抛出异常、启动完成后互斥调度异步动作。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task StartupAndActionGating_Should_EnforceSingleStartAndMutualExclusion()
    {
        var lifecycle = new GodotHostLifecycle();
        var startupGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var actionGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var executedCount = 0;

        Assert.That(lifecycle.TryRequestAction(static () => Task.CompletedTask), Is.False);

        var startupTask = lifecycle.StartAsync(() => startupGate.Task);
        Assert.Throws<InvalidOperationException>(() =>
        {
            _ = lifecycle.StartAsync(static () => Task.CompletedTask);
        });
        Assert.That(lifecycle.TryRequestAction(static () => Task.CompletedTask), Is.False);

        startupGate.SetResult();
        await startupTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(lifecycle.IsStartupCompleted, Is.True);
            Assert.That(lifecycle.TryRequestAction(async () =>
            {
                executedCount++;
                await actionGate.Task.ConfigureAwait(false);
            }), Is.True);
            Assert.That(lifecycle.IsActionRunning, Is.True);
            Assert.That(lifecycle.TryRequestAction(static () => Task.CompletedTask), Is.False);
        });

        actionGate.SetResult();
        await lifecycle.WaitForCurrentActionAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(executedCount, Is.EqualTo(1));
            Assert.That(lifecycle.IsActionRunning, Is.False);
        });
    }

    /// <summary>
    ///     验证观测边界捕获异常后设置非零退出码、仅触发一次首次故障事件并阻断后续普通动作。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task ObserveAsync_WhenFailuresOccur_Should_RecordExitCodeAndNotifyFirstFailureOnce()
    {
        var lifecycle = new GodotHostLifecycle();
        var notifications = new List<Exception>();
        lifecycle.FailureObserved += (_, args) => notifications.Add(args.Exception);

        await lifecycle.StartAsync(static () => Task.CompletedTask).ConfigureAwait(false);

        var firstError = new InvalidOperationException("first-failure");
        var secondError = new InvalidOperationException("second-failure");
        await lifecycle.ObserveAsync(() => Task.FromException(firstError)).ConfigureAwait(false);
        await lifecycle.ObserveAsync(() => Task.FromException(secondError)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(lifecycle.HasFailed, Is.True);
            Assert.That(lifecycle.ExitCode, Is.EqualTo(1));
            Assert.That(lifecycle.LastError, Is.SameAs(secondError));
            Assert.That(notifications, Has.Count.EqualTo(1));
            Assert.That(notifications[0], Is.SameAs(firstError));
            Assert.That(lifecycle.TryRequestAction(static () => Task.CompletedTask), Is.False);
        });
    }

    /// <summary>
    ///     验证优雅关闭会等待进行中的动作，并支持通过确认回调取消关闭后恢复交互状态。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task RequestShutdownAsync_WhenConfirmationCancels_Should_AwaitInFlightActionAndRestoreRunningState()
    {
        var lifecycle = new GodotHostLifecycle();
        await lifecycle.StartAsync(static () => Task.CompletedTask).ConfigureAwait(false);

        var actionGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var events = new List<string>();
        Assert.That(lifecycle.TryRequestAction(async () =>
        {
            await actionGate.Task.ConfigureAwait(false);
            events.Add("action-done");
        }), Is.True);

        var cancelableShutdown = lifecycle.RequestShutdownAsync(
            () =>
            {
                events.Add("confirm-false");
                return Task.FromResult(false);
            },
            () =>
            {
                events.Add("should-not-run");
                return Task.CompletedTask;
            },
            _ => events.Add("quit-canceled"));

        actionGate.SetResult();
        await cancelableShutdown.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(lifecycle.IsClosing, Is.False);
            Assert.That(events, Is.EqualTo((string[])["action-done", "confirm-false"]));
            Assert.That(lifecycle.TryRequestAction(static () => Task.CompletedTask), Is.True);
        });
    }

    /// <summary>
    ///     验证并发重复调用优雅关闭复用同一个共享任务，并按序广播开始与完成事件。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task RequestShutdownAsync_WhenConfirmed_Should_ShareSingleQuitTaskAndRaiseEvents()
    {
        var lifecycle = new GodotHostLifecycle();
        await lifecycle.StartAsync(static () => Task.CompletedTask).ConfigureAwait(false);

        var events = new List<string>();
        lifecycle.ShutdownStarting += (_, _) => events.Add("starting");
        lifecycle.ShutdownCompleted += (_, args) =>
            events.Add(string.Create(CultureInfo.InvariantCulture, $"completed:{args.ExitCode}"));

        var quitCode = -1;
        var shutdownCoreCalls = 0;
        var shutdownGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstQuit = lifecycle.RequestShutdownAsync(
            static () => Task.FromResult(true),
            async () =>
            {
                shutdownCoreCalls++;
                await shutdownGate.Task.ConfigureAwait(false);
            },
            code => quitCode = code);
        var secondQuit = lifecycle.RequestShutdownAsync(
            static () => Task.FromResult(true),
            static () => Task.CompletedTask,
            _ => Assert.Fail("Duplicate shutdown should reuse the first task."));

        Assert.That(secondQuit, Is.SameAs(firstQuit));
        shutdownGate.SetResult();
        await firstQuit.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(shutdownCoreCalls, Is.EqualTo(1));
            Assert.That(quitCode, Is.Zero);
            Assert.That(events, Is.EqualTo((string[])["starting", "completed:0"]));
        });
    }

    /// <summary>
    ///     验证空闲宿主上同步取消关闭后不会残留已完成关闭任务，后续再次请求关闭仍可正常确认并执行退出。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task RequestShutdownAsync_WhenSynchronouslyCanceledOnIdleHost_Should_AllowSubsequentQuit()
    {
        var lifecycle = new GodotHostLifecycle();
        await lifecycle.StartAsync(static () => Task.CompletedTask).ConfigureAwait(false);

        var confirmCalls = 0;
        var coreCalls = 0;
        var quitCalls = 0;

        await lifecycle.RequestShutdownAsync(
            () =>
            {
                confirmCalls++;
                return Task.FromResult(false);
            },
            () =>
            {
                coreCalls++;
                return Task.CompletedTask;
            },
            _ => quitCalls++).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(lifecycle.IsClosing, Is.False);
            Assert.That(confirmCalls, Is.EqualTo(1));
            Assert.That(coreCalls, Is.Zero);
            Assert.That(quitCalls, Is.Zero);
            Assert.That(lifecycle.TryRequestAction(static () => Task.CompletedTask), Is.True);
        });

        await lifecycle.RequestShutdownAsync(
            () =>
            {
                confirmCalls++;
                return Task.FromResult(true);
            },
            () =>
            {
                coreCalls++;
                return Task.CompletedTask;
            },
            _ => quitCalls++).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(confirmCalls, Is.EqualTo(2));
            Assert.That(coreCalls, Is.EqualTo(1));
            Assert.That(quitCalls, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证启动委托与受控动作在其同步阶段嵌套调用 <see cref="GodotHostLifecycle.TryRequestAction" /> 时均会被互斥守卫拒绝。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task NestedSyncActionRequests_InsideStartupOrAction_Should_BeRejected()
    {
        var lifecycle = new GodotHostLifecycle();
        var nestedDuringStartupAccepted = true;
        var nestedDuringActionAccepted = true;
        var nestedExecuted = 0;

        await lifecycle.StartAsync(() =>
        {
            nestedDuringStartupAccepted = lifecycle.TryRequestAction(() =>
            {
                nestedExecuted++;
                return Task.CompletedTask;
            });
            return Task.CompletedTask;
        }).ConfigureAwait(false);

        var acceptedOuter = lifecycle.TryRequestAction(() =>
        {
            nestedDuringActionAccepted = lifecycle.TryRequestAction(() =>
            {
                nestedExecuted++;
                return Task.CompletedTask;
            });
            return Task.CompletedTask;
        });
        await lifecycle.WaitForCurrentActionAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(acceptedOuter, Is.True);
            Assert.That(nestedDuringStartupAccepted, Is.False);
            Assert.That(nestedDuringActionAccepted, Is.False);
            Assert.That(nestedExecuted, Is.Zero);
        });
    }

    /// <summary>
    ///     验证关闭事件订阅方抛出异常时会被逐个隔离记录，不会阻断核心销毁回调、其余订阅方与最终退出回调。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task RequestShutdownAsync_WhenEventSubscribersThrow_ShouldIsolateFailuresAndStillCompleteQuit()
    {
        var lifecycle = new GodotHostLifecycle();
        await lifecycle.StartAsync(static () => Task.CompletedTask).ConfigureAwait(false);

        var secondStartingCalled = false;
        var coreCalled = false;
        var secondCompletedCalled = false;
        var completedExitCode = -1;
        var quitExitCode = -1;

        lifecycle.ShutdownStarting += static (_, _) => throw new InvalidOperationException("starting-boom");
        lifecycle.ShutdownStarting += (_, _) => secondStartingCalled = true;
        lifecycle.ShutdownCompleted += static (_, _) => throw new InvalidOperationException("completed-boom");
        lifecycle.ShutdownCompleted += (_, args) =>
        {
            secondCompletedCalled = true;
            completedExitCode = args.ExitCode;
        };

        await lifecycle.RequestShutdownAsync(
            static () => Task.FromResult(true),
            () =>
            {
                coreCalled = true;
                return Task.CompletedTask;
            },
            code => quitExitCode = code).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(secondStartingCalled, Is.True);
            Assert.That(coreCalled, Is.True);
            Assert.That(secondCompletedCalled, Is.True);
            Assert.That(lifecycle.HasFailed, Is.True);
            Assert.That(lifecycle.ExitCode, Is.EqualTo(1));
            Assert.That(completedExitCode, Is.EqualTo(1));
            Assert.That(quitExitCode, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证仅在 <see cref="GodotHostLifecycle.ShutdownCompleted" /> 首个订阅方抛出异常时，
    ///     后续订阅方与最终退出回调都能观测到更新后的非零退出码而非过期的成功值。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task RequestShutdownAsync_WhenOnlyShutdownCompletedSubscriberThrows_ShouldExposeUpdatedExitCodeToLaterSubscribersAndQuit()
    {
        var lifecycle = new GodotHostLifecycle();
        await lifecycle.StartAsync(static () => Task.CompletedTask).ConfigureAwait(false);

        var secondCompletedExitCode = -1;
        var quitExitCode = -1;

        lifecycle.ShutdownCompleted += static (_, _) => throw new InvalidOperationException("completed-only-boom");
        lifecycle.ShutdownCompleted += (_, args) => secondCompletedExitCode = args.ExitCode;

        await lifecycle.RequestShutdownAsync(
            static () => Task.FromResult(true),
            static () => Task.CompletedTask,
            code => quitExitCode = code).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(lifecycle.HasFailed, Is.True);
            Assert.That(lifecycle.ExitCode, Is.EqualTo(1));
            Assert.That(secondCompletedExitCode, Is.EqualTo(1));
            Assert.That(quitExitCode, Is.EqualTo(1));
        });
    }
}
