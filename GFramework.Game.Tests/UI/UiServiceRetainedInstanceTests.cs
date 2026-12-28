// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Pause;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Runtime;
using GFramework.Game.UI;

namespace GFramework.Game.Tests.UI;

/// <summary>
///     验证 <see cref="UiRouteOptions.RetainInstance" /> 在关闭/弹出/清空时保留隐藏实例并在重开时复用，
///     仅在服务停机时卸载销毁，且拒绝重复激活打开或与 <see cref="UiRouteOptions.AllowMultiple" /> 混用。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class UiServiceRetainedInstanceTests
{
    /// <summary>验证保留实例在 Back/Close/Clear 时不触发 Detach/Dispose，再次打开复用原视图实例，StopAsync 时彻底清理。</summary>
    [Test]
    public async Task RetainedModal_Should_HideOnPopReuseOnReopenAndDisposeOnStop()
    {
        var route = new UiRoute("settings", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            Modal = true,
            RetainInstance = true,
            PauseWhileVisible = true,
            PauseGroup = PauseGroup.Gameplay,
        });

        var createCount = 0;
        TrackingView? createdView = null;
        var host = new TrackingUiHost();
        var pause = new PauseStackManager();
        await using var pauseScope = pause.ConfigureAwait(false);
        var registry = new UiRegistry().Register(route, (_, _) =>
        {
            createCount++;
            createdView = new TrackingView();
            return Task.FromResult<IUiView>(createdView);
        });

        var service = new UiService(registry, host, new InlineGameDispatcher(), pause);
        var firstOpen = await service.ShowAsync(route).ConfigureAwait(false);
        Assert.That((firstOpen.Status, createCount, createdView!.Visible, createdView.Active, pause.IsPaused(PauseGroup.Gameplay)),
            Is.EqualTo((UiOperationStatus.Applied, 1, true, true, true)));

        var backResult = await service.BackAsync().ConfigureAwait(false);
        Assert.That((backResult.Status, createdView.Visible, createdView.Active, createdView.CloseCount, createdView.DisposeCount, host.DetachCount, pause.IsPaused(PauseGroup.Gameplay)),
            Is.EqualTo((UiOperationStatus.Applied, false, false, 1, 0, 0, false)));

        var secondOpen = await service.ShowAsync(route).ConfigureAwait(false);
        Assert.That((secondOpen.Status, createCount, createdView.OpenCount, createdView.Visible, createdView.Active, pause.IsPaused(PauseGroup.Gameplay)),
            Is.EqualTo((UiOperationStatus.Applied, 1, 2, true, true, true)));

        await service.ClearAsync().ConfigureAwait(false);
        Assert.That((createdView.DisposeCount, host.DetachCount, pause.IsPaused(PauseGroup.Gameplay)), Is.EqualTo((0, 0, false)));

        await service.StopAsync().ConfigureAwait(false);
        Assert.That((host.DetachCount, createdView.DisposeCount), Is.EqualTo((1, 1)));
    }

    /// <summary>验证 RetainInstance 与 AllowMultiple 互斥，且禁止对已打开的保留页面路由重复 Push。</summary>
    [Test]
    public async Task RetainedRoute_Should_RejectAllowMultipleAndDuplicateActivePagePush()
    {
        var invalidRoute = new UiRoute("bad", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            RetainInstance = true,
            AllowMultiple = true,
        });
        var pageRoute = new UiRoute("page", new UiRouteOptions
        {
            Kind = UiRouteKind.Page,
            RetainInstance = true,
        });

        var registry = new UiRegistry()
            .Register(invalidRoute, (_, _) => Task.FromResult<IUiView>(new TrackingView()))
            .Register(pageRoute, (_, _) => Task.FromResult<IUiView>(new TrackingView()));
        await using var service = new UiService(registry, new TrackingUiHost(), new InlineGameDispatcher());

        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ShowAsync(invalidRoute)).ConfigureAwait(false);
        await service.PushAsync(pageRoute).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => service.PushAsync(pageRoute)).ConfigureAwait(false);
    }

    /// <summary>验证 RegisterRetained 强制写入保留策略、重开时以最新参数与新句柄刷新回调，且停机时即便开放视图抛错仍清理隐藏保留视图。</summary>
    [Test]
    public async Task RegisterRetained_Should_RebindFreshContextAndDisposeHiddenViewsOnPartialShutdownFailure()
    {
        var defaultRoute = new UiRoute<string>("inspector", new UiRouteOptions { Kind = UiRouteKind.Window, AllowMultiple = true });
        var failingRoute = new UiRoute("broken", new UiRouteOptions { Kind = UiRouteKind.Window });
        var boundArgs = new List<string>();
        UiViewContext? latestContext = null;
        var retainedView = new TrackingView();
        var host = new TrackingUiHost();

        var registry = new UiRegistry()
            .RegisterRetained(
                defaultRoute,
                (arg, ctx, _) =>
                {
                    boundArgs.Add(arg);
                    latestContext = ctx;
                    return Task.FromResult<IUiView>(retainedView);
                },
                (_, arg, ctx, _) =>
                {
                    boundArgs.Add(arg);
                    latestContext = ctx;
                    return Task.CompletedTask;
                })
            .Register(failingRoute, (_, _) => Task.FromResult<IUiView>(new FailingCloseView()));

        var service = new UiService(registry, host, new InlineGameDispatcher());
        await service.ShowAsync(defaultRoute, "first").ConfigureAwait(false);
        await latestContext!.CloseAsync().ConfigureAwait(false);
        await service.ShowAsync(defaultRoute, "second").ConfigureAwait(false);
        var closeReopened = await latestContext.CloseAsync().ConfigureAwait(false);
        await service.ShowAsync(failingRoute).ConfigureAwait(false);

        _ = await Assert.ThrowsAsync<AggregateException>(() => service.StopAsync()).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(boundArgs, Is.EqualTo((string[])["first", "second"]));
            Assert.That(closeReopened.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(retainedView.DisposeCount, Is.EqualTo(1));
        });
    }

    private sealed class FailingCloseView : IUiView
    {
        public bool IsAlive => true;
        public Task OpenAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CloseAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("Close boom");
        public void SetVisible(bool visible)
        {
        }

        public void SetActive(bool active)
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class TrackingView : IUiView
    {
        private bool _disposed;

        public bool IsAlive => !_disposed;

        public bool Visible
        {
            get;
            private set;
        }

        public bool Active
        {
            get;
            private set;
        }

        public int OpenCount
        {
            get;
            private set;
        }

        public int CloseCount
        {
            get;
            private set;
        }

        public int DisposeCount
        {
            get;
            private set;
        }

        public Task OpenAsync(CancellationToken cancellationToken = default)
        {
            OpenCount++;
            return Task.CompletedTask;
        }

        public Task CloseAsync(CancellationToken cancellationToken = default)
        {
            CloseCount++;
            return Task.CompletedTask;
        }

        public void SetVisible(bool visible) => Visible = visible;

        public void SetActive(bool active) => Active = active;

        public ValueTask DisposeAsync()
        {
            DisposeCount++;
            _disposed = true;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class TrackingUiHost : IUiHost
    {
        public int AttachCount
        {
            get;
            private set;
        }

        public int DetachCount
        {
            get;
            private set;
        }

        public void Attach(IUiView view, int layer, long order) => AttachCount++;

        public void Detach(IUiView view) => DetachCount++;

        public object? CaptureFocus() => null;

        public void Focus(IUiView view)
        {
        }

        public void RestoreFocus(object? bookmark)
        {
        }
    }
}
