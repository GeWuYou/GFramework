// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using GFramework.Core.Architectures;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Scene;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Runtime;
using GFramework.Game.Scene;
using GFramework.Game.UI;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Game.Tests.Scene;

/// <summary>
///     验证 <see cref="SceneTransitionCoordinator" /> 的帷幕顺序、动画跳过、故障揭幕保障、并发串行与重入拒绝语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SceneTransitionCoordinatorTests
{
    /// <summary>
    ///     验证正常转场严格按“闭幕 -> 核心动作 -> 开幕”顺序执行，并在执行期间暴露 <see cref="ISceneTransitionCoordinator.IsTransitioning" />。
    /// </summary>
    [Test]
    public async Task RunAsync_Should_ExecuteCurtainCloseActionAndOpenInOrder()
    {
        var steps = new List<string>();
        var curtain = new RecordingCurtain(steps);
        var coordinator = new SceneTransitionCoordinator(curtain);
        await using var coordinatorScope = coordinator.ConfigureAwait(false);
        var activeDuringAction = false;

        var result = await coordinator.RunAsync(ct =>
        {
            activeDuringAction = coordinator.IsTransitioning;
            steps.Add("action");
            return Task.FromResult(123);
        }).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(123));
            Assert.That(activeDuringAction, Is.True);
            Assert.That(coordinator.IsTransitioning, Is.False);
            Assert.That(steps, Is.EqualTo((string[])["close", "action", "open"]));
        });
    }

    /// <summary>
    ///     验证 <c>skipAnimation</c> 与默认跳过配置均会绕过帷幕动画直接执行核心动作。
    /// </summary>
    [Test]
    public async Task RunAsync_WhenSkipped_Should_BypassCurtain()
    {
        var steps = new List<string>();
        var curtain = new RecordingCurtain(steps);
        var perCallCoordinator = new SceneTransitionCoordinator(curtain);
        await using var perCallCoordinatorScope = perCallCoordinator.ConfigureAwait(false);
        await perCallCoordinator.RunAsync(_ =>
        {
            steps.Add("per_call_skip");
            return Task.CompletedTask;
        }, skipAnimation: true).ConfigureAwait(false);

        var services = new ServiceCollection();
        services.AddSceneTransitionCoordinator(curtain, defaultSkipAnimation: true);
        var provider = services.BuildServiceProvider();
        await using var configuredProvider = provider.ConfigureAwait(false);
        var defaultSkipCoordinator = provider.GetRequiredService<ISceneTransitionCoordinator>();
        await defaultSkipCoordinator.RunAsync(_ =>
        {
            steps.Add("default_skip");
            return Task.CompletedTask;
        }).ConfigureAwait(false);

        Assert.That(steps, Is.EqualTo((string[])["per_call_skip", "default_skip"]));
    }

    /// <summary>
    ///     验证核心动作抛异常时仍会调用 <see cref="ISceneTransitionCurtain.OpenAsync" /> 揭幕；若揭幕也失败则抛出聚合异常。
    /// </summary>
    [Test]
    public async Task RunAsync_WhenActionFails_Should_AlwaysOpenCurtain()
    {
        var steps = new List<string>();
        var curtain = new RecordingCurtain(steps);
        var coordinator = new SceneTransitionCoordinator(curtain);
        await using var coordinatorScope = coordinator.ConfigureAwait(false);

        var actionException = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            coordinator.RunAsync(_ => throw new InvalidOperationException("Action boom"))).ConfigureAwait(false);
        Assert.That(actionException, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(steps, Is.EqualTo((string[])["close", "open"]));
            Assert.That(coordinator.IsTransitioning, Is.False);
        });

        var failingCurtain = new RecordingCurtain(steps) { FailOpen = true };
        var failingCoordinator = new SceneTransitionCoordinator(failingCurtain);
        await using var failingCoordinatorScope = failingCoordinator.ConfigureAwait(false);
        var aggregate = await Assert.ThrowsAsync<AggregateException>(() =>
            failingCoordinator.RunAsync(_ => throw new InvalidOperationException("Action boom"))).ConfigureAwait(false);

        Assert.That(aggregate!.InnerExceptions, Has.Count.EqualTo(2));
    }

    /// <summary>
    ///     验证并发调用按序串行化，且在活动转场回调内重入调用会立即抛出 <see cref="InvalidOperationException" />。
    /// </summary>
    [Test]
    public async Task RunAsync_Should_SerializeConcurrentCallsAndRejectReentrancy()
    {
        var firstEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var order = new List<string>();
        var coordinator = new SceneTransitionCoordinator();
        await using var coordinatorScope = coordinator.ConfigureAwait(false);

        var first = coordinator.RunAsync(async ct =>
        {
            order.Add("first_start");
            firstEntered.TrySetResult();
            var reentrantException = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                coordinator.RunAsync(_ => Task.CompletedTask, cancellationToken: ct)).ConfigureAwait(false);
            Assert.That(reentrantException, Is.Not.Null);
            await releaseFirst.Task.ConfigureAwait(false);
            order.Add("first_end");
        });

        await firstEntered.Task.ConfigureAwait(false);
        var second = coordinator.RunAsync(_ =>
        {
            order.Add("second");
            return Task.CompletedTask;
        });

        releaseFirst.TrySetResult();
        await Task.WhenAll(first, second).ConfigureAwait(false);

        Assert.That(order, Is.EqualTo((string[])["first_start", "first_end", "second"]));
    }

    /// <summary>
    ///     验证提供 <see cref="IGameDispatcher" /> 时，闭幕、核心动作与开幕全部通过宿主调度器执行，不会落到工作线程。
    /// </summary>
    [Test]
    public async Task RunAsync_WithDispatcher_Should_DispatchCurtainAndActionOnHost()
    {
        var events = new List<string>();
        var dispatcher = new RecordingDispatcher(events);
        var curtain = new AsyncWorkerCurtain(events);
        var coordinator = new SceneTransitionCoordinator(curtain, dispatcher: dispatcher);
        await using var coordinatorScope = coordinator.ConfigureAwait(false);

        await coordinator.RunAsync(async _ =>
        {
            await Task.Yield();
            events.Add("action");
        }).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(dispatcher.DispatchCount, Is.EqualTo(3));
            Assert.That(
                events,
                Is.EqualTo((string[])["dispatch", "close", "dispatch", "action", "dispatch", "open"]));
        });
    }

    /// <summary>
    ///     验证未注入调度器时，跨异步 <see cref="ISceneTransitionCurtain.CloseAsync" /> 等待后仍保留调用方的 <see cref="SynchronizationContext" />。
    /// </summary>
    [Test]
    public async Task RunAsync_WithoutDispatcher_Should_PreserveCallerSynchronizationContext()
    {
        var hostContext = new TrackingSynchronizationContext();
        var previousContext = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(hostContext);
        try
        {
            var observedContexts = new List<SynchronizationContext?>();
            var curtain = new ContextObservingCurtain(observedContexts);
            var coordinator = new SceneTransitionCoordinator(curtain);
            await using var coordinatorScope = coordinator.ConfigureAwait(false);

            await coordinator.RunAsync(_ =>
            {
                observedContexts.Add(SynchronizationContext.Current);
                return Task.CompletedTask;
            }).ConfigureAwait(false);

            Assert.That(observedContexts, Has.Count.EqualTo(3));
            Assert.That(observedContexts, Has.All.SameAs(hostContext));
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }
    }

    /// <summary>
    ///     验证 <see cref="SceneTransitionCoordinator.StopAsync" /> 立即关闭新转场准入、等待在途转场含揭幕完整收尾、
    ///     拒绝回调内重入调用，并向并发停止方返回同一共享任务。
    /// </summary>
    [Test]
    public async Task StopAsync_Should_DrainInFlightTransition_RejectNewCalls_AndShareStopTask()
    {
        var steps = new List<string>();
        var curtain = new RecordingCurtain(steps);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var coordinator = new SceneTransitionCoordinator(curtain);

        var activeTransition = coordinator.RunAsync(async ct =>
        {
            steps.Add("action_start");
            entered.TrySetResult();
            var reentrantStop = await Assert.ThrowsAsync<InvalidOperationException>(() => coordinator.StopAsync())
                .ConfigureAwait(false);
            Assert.That(reentrantStop, Is.Not.Null);
            await release.Task.ConfigureAwait(false);
            steps.Add("action_end");
            _ = ct;
        });

        await entered.Task.ConfigureAwait(false);
        var stopFirst = coordinator.StopAsync();
        var stopSecond = coordinator.StopAsync();

        var disposedException = await Assert.ThrowsAsync<ObjectDisposedException>(() =>
            coordinator.RunAsync(_ => Task.CompletedTask)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(stopSecond, Is.SameAs(stopFirst));
            Assert.That(stopFirst.IsCompleted, Is.False);
            Assert.That(disposedException, Is.Not.Null);
        });

        release.TrySetResult();
        await Task.WhenAll(activeTransition, stopFirst).ConfigureAwait(false);
        await coordinator.DisposeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(steps, Is.EqualTo((string[])["close", "action_start", "action_end", "open"]));
            Assert.That(coordinator.IsTransitioning, Is.False);
        });
    }

    /// <summary>
    ///     验证排队等待中的转场被取消时立即向调用方抛出取消异常，同时既不会与仍在执行的转场重叠，也不会阻塞后续排队转场。
    /// </summary>
    [Test]
    public async Task RunAsync_WhenQueuedWaiterCancels_Should_PreserveSerializationAndNotStallLaterTransition()
    {
        var firstEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var order = new List<string>();
        var coordinator = new SceneTransitionCoordinator();
        await using var coordinatorScope = coordinator.ConfigureAwait(false);

        var first = coordinator.RunAsync(async _ =>
        {
            order.Add("first_start");
            firstEntered.TrySetResult();
            await releaseFirst.Task.ConfigureAwait(false);
            order.Add("first_end");
        });

        await firstEntered.Task.ConfigureAwait(false);

        using var canceledWaiterCts = new CancellationTokenSource();
        var canceledWaiter = coordinator.RunAsync(_ =>
        {
            order.Add("canceled_should_not_run");
            return Task.CompletedTask;
        }, cancellationToken: canceledWaiterCts.Token);

        var third = coordinator.RunAsync(_ =>
        {
            order.Add("third");
            return Task.CompletedTask;
        }, cancellationToken: CancellationToken.None);

        await canceledWaiterCts.CancelAsync().ConfigureAwait(false);
        var canceledException = await Assert.ThrowsAsync<TaskCanceledException>(() => canceledWaiter)
            .ConfigureAwait(false);
        Assert.That(canceledException, Is.Not.Null);
        Assert.That(third.IsCompleted, Is.False);

        releaseFirst.TrySetResult();
        await Task.WhenAll(first, third).ConfigureAwait(false);

        Assert.That(order, Is.EqualTo((string[])["first_start", "first_end", "third"]));
    }

    /// <summary>
    ///     验证 <see cref="GameRuntimeModule" /> 在架构销毁期间先等待 <see cref="ISceneTransitionCoordinator.StopAsync" /> 收尾，
    ///     再停止 <see cref="IUiService" />，避免在途转场回调访问已拆卸的 UI 与宿主。
    /// </summary>
    [Test]
    public async Task GameRuntimeModule_DestroyAsync_Should_StopTransitionCoordinatorBeforeUiService()
    {
        var events = new List<string>();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var route = new UiRoute<string>("hud");
        var view = new ShutdownOrderView(events);
        var curtain = new RecordingCurtain(events);
        var architecture = new TransitionShutdownArchitecture(route, view, curtain);

        await architecture.InitializeAsync().ConfigureAwait(false);
        var ui = architecture.Services.GetRequiredService<IUiService>();
        var coordinator = architecture.Services.GetRequiredService<ISceneTransitionCoordinator>();
        await ui.PushAsync(route, "hud").ConfigureAwait(false);

        var activeTransition = coordinator.RunAsync(async _ =>
        {
            events.Add("transition_start");
            entered.TrySetResult();
            await release.Task.ConfigureAwait(false);
            events.Add("transition_end");
        });

        await entered.Task.ConfigureAwait(false);
        var destroyTask = architecture.DestroyAsync().AsTask();

        await Task.Delay(25).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(destroyTask.IsCompleted, Is.False);
            Assert.That(events, Does.Not.Contain("ui_close"));
        });

        release.TrySetResult();
        await Task.WhenAll(activeTransition, destroyTask).ConfigureAwait(false);

        Assert.That(
            events,
            Is.EqualTo((string[])["close", "transition_start", "transition_end", "open", "ui_close"]));
    }

    /// <summary>
    ///     验证 <see cref="SceneTransitionCoordinator.StopAsync" /> 向在途转场回调传递停机取消信号，
    ///     使可取消等待立即解除阻塞，同时仍保证已闭幕的帷幕执行 <see cref="ISceneTransitionCurtain.OpenAsync" /> 收尾。
    /// </summary>
    [Test]
    public async Task StopAsync_Should_CancelActiveTransitionTokenAndStillOpenCurtain()
    {
        var steps = new List<string>();
        var curtain = new RecordingCurtain(steps);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var coordinator = new SceneTransitionCoordinator(curtain);

        var activeTransition = coordinator.RunAsync(async ct =>
        {
            steps.Add("action_wait");
            entered.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, ct).ConfigureAwait(false);
        });

        await entered.Task.ConfigureAwait(false);
        var stopTask = coordinator.StopAsync();

        var canceled = await Assert.ThrowsAsync<TaskCanceledException>(() => activeTransition)
            .ConfigureAwait(false);
        await stopTask.ConfigureAwait(false);
        await coordinator.DisposeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(canceled, Is.Not.Null);
            Assert.That(steps, Is.EqualTo((string[])["close", "action_wait", "open"]));
            Assert.That(coordinator.IsTransitioning, Is.False);
        });
    }

    private sealed class ShutdownOrderView(List<string> events) : IUiView
    {
        private bool _disposed;

        public bool IsAlive => !_disposed;

        public Task OpenAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task CloseAsync(CancellationToken cancellationToken = default)
        {
            events.Add("ui_close");
            return Task.CompletedTask;
        }

        public void SetVisible(bool visible)
        {
        }

        public void SetActive(bool active)
        {
        }

        public ValueTask DisposeAsync()
        {
            _disposed = true;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class NoOpUiHost : IUiHost
    {
        public void Attach(IUiView view, int layer, long order)
        {
        }

        public void Detach(IUiView view)
        {
        }

        public object? CaptureFocus() => null;

        public void Focus(IUiView view)
        {
        }

        public void RestoreFocus(object? bookmark)
        {
        }
    }

    private sealed class TransitionShutdownArchitecture(
        UiRoute<string> route,
        IUiView view,
        ISceneTransitionCurtain curtain) : Architecture
    {
        protected override void ConfigureServices(IServiceCollection services)
        {
            var routes = new UiRegistry().Register(route, (_, _, _) => Task.FromResult(view));
            var dispatcher = new InlineGameDispatcher();
            services.AddModule(new GameRuntimeModule(dispatcher, collection =>
                collection
                    .AddSceneTransitionCoordinator(curtain, dispatcher: dispatcher)
                    .AddGameUi(routes, new NoOpUiHost(), dispatcher)));
        }
    }

    private sealed class RecordingCurtain(List<string> steps) : ISceneTransitionCurtain
    {
        public bool FailOpen
        {
            get;
            set;
        }

        public Task CloseAsync(CancellationToken cancellationToken = default)
        {
            steps.Add("close");
            return Task.CompletedTask;
        }

        public Task OpenAsync(CancellationToken cancellationToken = default)
        {
            steps.Add("open");
            if (FailOpen)
            {
                throw new InvalidOperationException("Open boom");
            }

            return Task.CompletedTask;
        }
    }

    private sealed class RecordingDispatcher(List<string> events) : IGameDispatcher
    {
        public int DispatchCount
        {
            get;
            private set;
        }

        public Task InvokeAsync(Func<Task> action, CancellationToken cancellationToken = default)
        {
            DispatchCount++;
            events.Add("dispatch");
            return action();
        }
    }

    private sealed class AsyncWorkerCurtain(List<string> events) : ISceneTransitionCurtain
    {
        public async Task CloseAsync(CancellationToken cancellationToken = default)
        {
            await Task.Run(static () => { }, cancellationToken).ConfigureAwait(false);
            events.Add("close");
        }

        public async Task OpenAsync(CancellationToken cancellationToken = default)
        {
            await Task.Run(static () => { }, cancellationToken).ConfigureAwait(false);
            events.Add("open");
        }
    }

    private sealed class ContextObservingCurtain(List<SynchronizationContext?> observedContexts) : ISceneTransitionCurtain
    {
        public async Task CloseAsync(CancellationToken cancellationToken = default)
        {
            observedContexts.Add(SynchronizationContext.Current);
            await Task.Run(static () => { }, cancellationToken).ConfigureAwait(false);
        }

        public Task OpenAsync(CancellationToken cancellationToken = default)
        {
            observedContexts.Add(SynchronizationContext.Current);
            return Task.CompletedTask;
        }
    }

    private sealed class TrackingSynchronizationContext : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state)
        {
            var previous = Current;
            SetSynchronizationContext(this);
            try
            {
                d(state);
            }
            finally
            {
                SetSynchronizationContext(previous);
            }
        }
    }
}
