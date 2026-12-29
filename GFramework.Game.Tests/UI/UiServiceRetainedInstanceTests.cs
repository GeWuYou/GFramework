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
        var registry = new UiRegistry().RegisterRetained(route, (_, _) =>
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

    /// <summary>验证 Register 拒绝直接注册 RetainInstance 路由或保留对话框路由，RegisterRetained 拒绝 AllowMultiple 且禁止重复 Push 活跃保留页面。</summary>
    [Test]
    public async Task RetainedRoute_Should_ValidateRegistrationAndRejectDuplicateActivePagePush()
    {
        var retainedPage = new UiRoute("retained_page", new UiRouteOptions
        {
            Kind = UiRouteKind.Page,
            RetainInstance = true,
        });
        var retainedArgsRoute = new UiRoute<string>("retained_args", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            RetainInstance = true,
        });
        var retainedDialog = new UiDialogRoute<string, bool>("retained_dialog", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            RetainInstance = true,
        });
        var multipleRetainedRoute = new UiRoute("bad_multiple", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            RetainInstance = true,
            AllowMultiple = true,
        });

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => new UiRegistry().Register(retainedPage, (_, _) => Task.FromResult<IUiView>(new TrackingView())));
            Assert.Throws<ArgumentException>(() => new UiRegistry().Register(retainedArgsRoute, (_, _, _) => Task.FromResult<IUiView>(new TrackingView())));
            Assert.Throws<ArgumentException>(() => new UiRegistry().Register(retainedDialog, (_, _, _) => Task.FromResult<IUiView>(new TrackingView())));
            Assert.Throws<ArgumentException>(() => new UiRegistry().RegisterRetained(multipleRetainedRoute, (_, _) => Task.FromResult<IUiView>(new TrackingView())));
        });

        var registry = new UiRegistry()
            .RegisterRetained(retainedPage, (_, _) => Task.FromResult<IUiView>(new TrackingView()));
        await using var service = new UiService(registry, new TrackingUiHost(), new InlineGameDispatcher());

        await service.PushAsync(retainedPage).ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => service.PushAsync(retainedPage)).ConfigureAwait(false);
    }

    /// <summary>验证首次创建时捕获的 context.CloseAsync 在视图关闭并重开后仍能关闭当前活跃实例，不会指向已移除的陈旧句柄。</summary>
    [Test]
    public async Task RegisterRetained_CapturedInitialCloseContext_Should_CloseReopenedInstanceWithoutRebind()
    {
        var route = new UiRoute("captured_close", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            Modal = true,
        });

        UiViewContext? initialContext = null;
        var retainedView = new TrackingView();
        var registry = new UiRegistry().RegisterRetained(route, (ctx, _) =>
        {
            initialContext = ctx;
            return Task.FromResult<IUiView>(retainedView);
        });

        await using var service = new UiService(registry, new TrackingUiHost(), new InlineGameDispatcher());
        var firstOpen = await service.ShowAsync(route).ConfigureAwait(false);
        var firstClose = await initialContext!.CloseAsync().ConfigureAwait(false);
        var closedNoOp = await initialContext.CloseAsync().ConfigureAwait(false);

        var secondOpen = await service.ShowAsync(route).ConfigureAwait(false);
        var secondClose = await initialContext.CloseAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(firstOpen.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(firstClose.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(closedNoOp.Status, Is.EqualTo(UiOperationStatus.NoOp));
            Assert.That(secondOpen.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(secondOpen.Handle, Is.Not.EqualTo(firstOpen.Handle));
            Assert.That(secondClose.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(secondClose.Handle, Is.EqualTo(secondOpen.Handle));
            Assert.That(retainedView.Visible, Is.False);
            Assert.That(retainedView.DisposeCount, Is.EqualTo(0));
        });
    }

    /// <summary>验证 RegisterRetained 强制写入保留策略、重开时以最新参数与新句柄刷新回调，且停机时即便开放视图抛错仍清理隐藏保留视图。</summary>
    [Test]
    public async Task RegisterRetained_Should_RebindFreshContextAndDisposeHiddenViewsOnPartialShutdownFailure()
    {
        var defaultRoute = new UiRoute<string>("inspector", new UiRouteOptions { Kind = UiRouteKind.Window });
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

    /// <summary>验证配置了 onDisposeUnused 的托管保留路由在从未打开时于 StopAsync 自动释放，已打开过的路由不会重复触发未使用释放。</summary>
    [Test]
    public async Task RegisterRetained_WithDisposeUnused_Should_DisposeNeverOpenedAndSkipAlreadyOpenedOnStop()
    {
        var neverOpenedOwnedRoute = new UiRoute("never_opened_owned", new UiRouteOptions { Kind = UiRouteKind.Window });
        var openedOwnedRoute = new UiRoute("opened_owned", new UiRouteOptions { Kind = UiRouteKind.Window });
        var callerOwnedRoute = new UiRoute("caller_owned", new UiRouteOptions { Kind = UiRouteKind.Window });
        var failedCreateOwnedRoute = new UiRoute("failed_create_owned", new UiRouteOptions { Kind = UiRouteKind.Window });

        var neverOpenedDisposed = 0;
        var openedUnusedDisposed = 0;
        var failedCreateUnusedDisposed = 0;
        var openedView = new TrackingView();
        var callerOwnedView = new TrackingView();
        var host = new TrackingUiHost();

        var registry = new UiRegistry()
            .RegisterRetained(
                neverOpenedOwnedRoute,
                (_, _) => Task.FromResult<IUiView>(new TrackingView()),
                onDisposeUnused: _ =>
                {
                    neverOpenedDisposed++;
                    return ValueTask.CompletedTask;
                })
            .RegisterRetained(
                openedOwnedRoute,
                (_, _) => Task.FromResult<IUiView>(openedView),
                onDisposeUnused: _ =>
                {
                    openedUnusedDisposed++;
                    return ValueTask.CompletedTask;
                })
            .RegisterRetained(
                callerOwnedRoute,
                (_, _) => Task.FromResult<IUiView>(callerOwnedView))
            .RegisterRetained(
                failedCreateOwnedRoute,
                (_, _) => throw new InvalidOperationException("create failed"),
                onDisposeUnused: _ =>
                {
                    failedCreateUnusedDisposed++;
                    return ValueTask.CompletedTask;
                });

        var service = new UiService(registry, host, new InlineGameDispatcher());
        await service.ShowAsync(openedOwnedRoute).ConfigureAwait(false);
        await service.BackAsync().ConfigureAwait(false);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ShowAsync(failedCreateOwnedRoute)).ConfigureAwait(false);

        await service.StopAsync().ConfigureAwait(false);
        await service.StopAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(neverOpenedDisposed, Is.EqualTo(1));
            Assert.That(openedUnusedDisposed, Is.Zero);
            Assert.That(openedView.DisposeCount, Is.EqualTo(1));
            Assert.That(callerOwnedView.DisposeCount, Is.Zero);
            Assert.That(failedCreateUnusedDisposed, Is.EqualTo(1));
        });
    }

    /// <summary>验证使用 onDisposeOnStop 托管的预创建保留路由在首次 OpenAsync 取消回滚后仍保持存活可重试，并在 StopAsync 时精确释放一次（含从未打开路由）。</summary>
    [Test]
    public async Task RegisterRetained_WithDisposeOnStop_Should_KeepPreCreatedControlRetryableOnCancelAndDisposeOnceOnStop()
    {
        var retryableRoute = new UiRoute("retryable_precreated", new UiRouteOptions { Kind = UiRouteKind.Window });
        var neverOpenedRoute = new UiRoute("never_opened_precreated", new UiRouteOptions { Kind = UiRouteKind.Window });

        var openAttempts = 0;
        var wrapperDisposeCount = 0;
        var ownedControlFreedCount = 0;
        var neverOpenedFreedCount = 0;
        var host = new TrackingUiHost();

        var registry = new UiRegistry()
            .RegisterRetained(
                retryableRoute,
                (_, _) => Task.FromResult<IUiView>(new CancelableFirstOpenView(
                    onOpenAttempt: () => ++openAttempts,
                    onWrapperDispose: () => wrapperDisposeCount++)),
                onDisposeOnStop: _ =>
                {
                    ownedControlFreedCount++;
                    return ValueTask.CompletedTask;
                })
            .RegisterRetained(
                neverOpenedRoute,
                (_, _) => Task.FromResult<IUiView>(new TrackingView()),
                onDisposeOnStop: _ =>
                {
                    neverOpenedFreedCount++;
                    return ValueTask.CompletedTask;
                });

        var service = new UiService(registry, host, new InlineGameDispatcher());
        _ = await Assert.ThrowsAsync<OperationCanceledException>(
            () => service.ShowAsync(retryableRoute)).ConfigureAwait(false);
        Assert.That((openAttempts, wrapperDisposeCount, ownedControlFreedCount), Is.EqualTo((1, 1, 0)));

        var retryOpen = await service.ShowAsync(retryableRoute).ConfigureAwait(false);
        await service.BackAsync().ConfigureAwait(false);
        Assert.That((retryOpen.Status, openAttempts, ownedControlFreedCount), Is.EqualTo((UiOperationStatus.Applied, 2, 0)));

        await service.StopAsync().ConfigureAwait(false);
        await service.StopAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(wrapperDisposeCount, Is.EqualTo(2));
            Assert.That(ownedControlFreedCount, Is.EqualTo(1));
            Assert.That(neverOpenedFreedCount, Is.EqualTo(1));
        });
    }

    private sealed class CancelableFirstOpenView(Func<int> onOpenAttempt, Action onWrapperDispose) : IUiView
    {
        private bool _disposed;

        /// <inheritdoc />
        public bool IsAlive => !_disposed;

        /// <inheritdoc />
        public Task OpenAsync(CancellationToken cancellationToken = default)
        {
            if (onOpenAttempt() == 1)
            {
                throw new OperationCanceledException("Simulated first-open cancellation.", cancellationToken);
            }

            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task CloseAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        /// <inheritdoc />
        public void SetVisible(bool visible)
        {
        }

        /// <inheritdoc />
        public void SetActive(bool active)
        {
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            _disposed = true;
            onWrapperDispose();
            return ValueTask.CompletedTask;
        }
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
