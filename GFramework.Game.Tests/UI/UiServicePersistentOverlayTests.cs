// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;

namespace GFramework.Game.Tests.UI;

/// <summary>
///     验证 <see cref="UiRouteOptions.PersistentOverlay" /> 与 <see cref="IUiService.ClearAsync(bool, CancellationToken)" /> 的常驻玩法覆盖层契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class UiServicePersistentOverlayTests
{
    /// <summary>验证标记为常驻玩法覆盖层的窗口在页面替换与默认 <c>ClearAsync()</c> 后保持存活，仅在显式清理或停止时关闭。</summary>
    [Test]
    public async Task PersistentOverlay_Should_SurvivePageTransitionsAndDefaultClearUntilExplicitlyCleared()
    {
        var pageA = new UiRoute("page.a", new UiRouteOptions { Kind = UiRouteKind.Page, Layer = 1 });
        var pageB = new UiRoute("page.b", new UiRouteOptions { Kind = UiRouteKind.Page, Layer = 1 });
        var hudOverlay = new UiRoute("overlay.hud", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            Layer = 20,
            PersistentOverlay = true,
            AllowBack = false,
        });
        var normalWindow = new UiRoute("window.normal", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            Layer = 30,
        });

        var routes = new UiRegistry()
            .Register(pageA, (_, _) => Task.FromResult<IUiView>(new StubView()))
            .Register(pageB, (_, _) => Task.FromResult<IUiView>(new StubView()))
            .Register(hudOverlay, (_, _) => Task.FromResult<IUiView>(new StubView()))
            .Register(normalWindow, (_, _) => Task.FromResult<IUiView>(new StubView()));

        await using var service = new UiService(routes, new StubUiHost(), new InlineDispatcher());

        _ = await service.PushAsync(pageA).ConfigureAwait(false);
        var overlayRes = await service.ShowAsync(hudOverlay).ConfigureAwait(false);
        _ = await service.ShowAsync(normalWindow).ConfigureAwait(false);
        _ = await service.ReplaceAsync(pageB).ConfigureAwait(false);

        Assert.That(
            service.Snapshot.Views.Any(v => v.Handle == overlayRes.Handle && v.Visible),
            Is.True);

        // 默认 ClearAsync() 清除页面与普通窗口，但保留常驻玩法覆盖层。
        var defaultClear = await service.ClearAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(defaultClear.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(service.Snapshot.Views, Has.Count.EqualTo(1));
            Assert.That(service.Snapshot.Views[0].RouteKey, Is.EqualTo("overlay.hud"));
            Assert.That(service.Snapshot.Views[0].Options.PersistentOverlay, Is.True);
        });

        // 仅剩常驻覆盖层时再次默认 ClearAsync() 返回 NoOp。
        var secondDefaultClear = await service.ClearAsync().ConfigureAwait(false);
        Assert.That(secondDefaultClear.Status, Is.EqualTo(UiOperationStatus.NoOp));

        // 显式 ClearAsync(includePersistentOverlays: true) 关闭常驻覆盖层。
        var explicitClear = await service.ClearAsync(includePersistentOverlays: true).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(explicitClear.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(service.Snapshot.Views, Is.Empty);
        });
    }

    /// <summary>验证通过 <see cref="UiOpenOptions.PersistentOverlay" /> 在单次打开时动态覆盖常驻策略。</summary>
    [Test]
    public async Task UiOpenOptions_PersistentOverlayOverride_Should_ApplyPerOpen()
    {
        var windowRoute = new UiRoute("window.dynamic", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            Layer = 25,
            PersistentOverlay = false,
        });

        var routes = new UiRegistry()
            .Register(windowRoute, (_, _) => Task.FromResult<IUiView>(new StubView()));

        await using var service = new UiService(routes, new StubUiHost(), new InlineDispatcher());

        var opened = await service.ShowAsync(
            windowRoute,
            new UiOpenOptions { PersistentOverlay = true }).ConfigureAwait(false);
        _ = await service.ClearAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(opened.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(service.Snapshot.Views, Has.Count.EqualTo(1));
            Assert.That(service.Snapshot.Views[0].Options.PersistentOverlay, Is.True);
        });
    }

    /// <summary>验证 <see cref="UiRouteOptions.PersistentOverlay" /> 仅允许配置在非页面（Window）路由上，页面路由配置或以 Page 打开时抛出 <see cref="ArgumentException" />。</summary>
    [Test]
    public async Task PersistentOverlay_OnPageRoute_Should_BeRejectedAtRegistrationAndFlexiblePageOpen()
    {
        var invalidPageRoute = new UiRoute("page.invalid_persistent", new UiRouteOptions
        {
            Kind = UiRouteKind.Page,
            PersistentOverlay = true,
        });

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() =>
                _ = new UiRegistry().Register(invalidPageRoute, (_, _) => Task.FromResult<IUiView>(new StubView())));
            Assert.Throws<ArgumentException>(() =>
                _ = new UiRegistry().RegisterRetained(invalidPageRoute, (_, _) => Task.FromResult<IUiView>(new StubView())));
        });

        var flexibleWindow = new UiRoute("window.flexible_persistent", new UiRouteOptions
        {
            Kind = UiRouteKind.Window,
            AllowFlexiblePresentation = true,
            PersistentOverlay = true,
        });
        var registry = new UiRegistry().Register(flexibleWindow, (_, _) => Task.FromResult<IUiView>(new StubView()));
        await using var service = new UiService(registry, new StubUiHost(), new InlineDispatcher());

        _ = Assert.ThrowsAsync<ArgumentException>(() => service.PushAsync(flexibleWindow));
        var openedAsWindow = await service.ShowAsync(flexibleWindow).ConfigureAwait(false);
        Assert.That(openedAsWindow.Status, Is.EqualTo(UiOperationStatus.Applied));
    }

    private sealed class StubView : IUiView
    {
        /// <inheritdoc />
        public bool IsAlive => true;

        /// <inheritdoc />
        public Task OpenAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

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
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class StubUiHost : IUiHost
    {
        /// <inheritdoc />
        public void Attach(IUiView view, int layer, long order)
        {
        }

        /// <inheritdoc />
        public void Detach(IUiView view)
        {
        }

        /// <inheritdoc />
        public object? CaptureFocus() => null;

        /// <inheritdoc />
        public void Focus(IUiView view)
        {
        }

        /// <inheritdoc />
        public void RestoreFocus(object? bookmark)
        {
        }
    }

    private sealed class InlineDispatcher : IGameDispatcher
    {
        /// <inheritdoc />
        public Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return callback();
        }
    }
}
