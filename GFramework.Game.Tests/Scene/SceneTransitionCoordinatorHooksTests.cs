// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Pause;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Scene;
using GFramework.Game.Runtime;
using GFramework.Game.Scene;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Game.Tests.Scene;

/// <summary>
///     验证 <see cref="SceneTransitionCoordinator" /> 的 <see cref="ISceneTransitionCoordinator.TransitioningChanged" />
///     事件（含 <c>skipAnimation == true</c> 路径）及可选 <see cref="IPauseStackManager" /> 暂停组与宿主调度器联动。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SceneTransitionCoordinatorHooksTests
{
    /// <summary>验证即便 skipAnimation 为 true 且未配置帷幕，TransitioningChanged 仍成对广播 true 与 false，且暂停 Push/Pop 均在宿主调度器执行。</summary>
    [Test]
    public async Task RunAsync_WhenSkipAnimationTrue_Should_RaiseTransitioningChangedAndDispatchPauseOnHost()
    {
        var pause = new PauseStackManager();
        await using var pauseScope = pause.ConfigureAwait(false);
        var hostEvents = new List<string>();
        var dispatcher = new TrackingDispatcher(hostEvents);
        pause.OnPauseStateChanged += (_, e) => hostEvents.Add(e.IsPaused ? "pause" : "resume");

        var coordinator = new SceneTransitionCoordinator(
            curtain: null,
            defaultSkipAnimation: false,
            logger: null,
            dispatcher: dispatcher,
            pauseManager: pause,
            pauseGroup: PauseGroup.Gameplay);
        await using var coordinatorScope = coordinator.ConfigureAwait(false);

        var transitions = new List<bool>();
        coordinator.TransitioningChanged += state => transitions.Add(state);
        var pausedDuringAction = false;

        await coordinator.RunAsync(_ =>
        {
            pausedDuringAction = pause.IsPaused(PauseGroup.Gameplay);
            hostEvents.Add("action");
            return Task.CompletedTask;
        }, skipAnimation: true).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(pausedDuringAction, Is.True);
            Assert.That(pause.IsPaused(PauseGroup.Gameplay), Is.False);
            Assert.That(pause.IsPaused(PauseGroup.Global), Is.False);
            Assert.That(transitions, Is.EqualTo((bool[])[true, false]));
            Assert.That(hostEvents, Is.EqualTo((string[])["dispatch", "pause", "dispatch", "action", "dispatch", "resume"]));
        });
    }

    /// <summary>验证通过 DI 装配 AddSceneTransitionCoordinator 并启用 pauseDuringTransition 时，动作与订阅者抛错仍释放暂停并广播 false。</summary>
    [Test]
    [Category("Integration")]
    public async Task AddSceneTransitionCoordinator_WhenActionAndSubscriberThrow_Should_StillReleasePauseAndNotifyFalse()
    {
        var pause = new PauseStackManager();
        await using var pauseScope = pause.ConfigureAwait(false);
        var services = new ServiceCollection();
        services.AddSingleton<IPauseStackManager>(pause);
        services.AddSceneTransitionCoordinator(
            curtain: null,
            defaultSkipAnimation: true,
            dispatcher: new InlineGameDispatcher(),
            pauseDuringTransition: true,
            pauseGroup: PauseGroup.Global);

        var provider = services.BuildServiceProvider();
        await using var providerScope = provider.ConfigureAwait(false);
        var coordinator = provider.GetRequiredService<ISceneTransitionCoordinator>();

        var observed = new List<bool>();
        coordinator.TransitioningChanged += _ => throw new InvalidOperationException("Subscriber boom");
        coordinator.TransitioningChanged += state => observed.Add(state);

        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            coordinator.RunAsync(_ => throw new InvalidOperationException("Action boom"))).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(coordinator.IsTransitioning, Is.False);
            Assert.That(pause.IsPaused(PauseGroup.Global), Is.False);
            Assert.That(observed, Is.EqualTo((bool[])[true, false]));
        });
    }

    private sealed class TrackingDispatcher(List<string> events) : IGameDispatcher
    {
        public Task InvokeAsync(Func<Task> action, CancellationToken cancellationToken = default)
        {
            events.Add("dispatch");
            return action();
        }
    }
}
