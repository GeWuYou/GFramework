// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Scene;
using GFramework.Game.Runtime;
using GFramework.Game.Scene;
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
        using var coordinator = new SceneTransitionCoordinator(curtain);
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
        using var perCallCoordinator = new SceneTransitionCoordinator(curtain);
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
        using var coordinator = new SceneTransitionCoordinator(curtain);

        var actionException = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            coordinator.RunAsync(_ => throw new InvalidOperationException("Action boom"))).ConfigureAwait(false);
        Assert.That(actionException, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(steps, Is.EqualTo((string[])["close", "open"]));
            Assert.That(coordinator.IsTransitioning, Is.False);
        });

        var failingCurtain = new RecordingCurtain(steps) { FailOpen = true };
        using var failingCoordinator = new SceneTransitionCoordinator(failingCurtain);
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
        using var coordinator = new SceneTransitionCoordinator();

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
        using var coordinator = new SceneTransitionCoordinator(curtain, dispatcher: dispatcher);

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
            using var coordinator = new SceneTransitionCoordinator(curtain);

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
