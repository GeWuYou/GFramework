// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.UI;

namespace GFramework.Game.Tests.UI;

/// <summary>
///     验证 <see cref="UiRouteOptions.AllowFlexiblePresentation" />、<see cref="UiOpenOptions" /> 与 <see cref="IUiOptionsAwareView" /> 契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class UiFlexiblePresentationTests
{
    /// <summary>验证开启弹性呈现的同一路由可同时作为页面压入与模态窗口弹出，并向视图透传生效策略。</summary>
    [Test]
    public async Task FlexibleRoute_Should_OpenAsPageAndModalWindowWithOverrides()
    {
        var settingsRoute = new UiRoute("settings", new UiRouteOptions
        {
            Kind = UiRouteKind.Page,
            Layer = 10,
            Modal = false,
            AllowFlexiblePresentation = true,
        });

        var createdViews = new List<OptionsTrackingView>();
        var routes = new UiRegistry().Register(settingsRoute, (_, _) =>
        {
            var view = new OptionsTrackingView();
            createdViews.Add(view);
            return Task.FromResult<IUiView>(view);
        });

        await using var service = new UiService(routes, new StubUiHost(), new InlineDispatcher());

        var pageRes = await service.PushAsync(settingsRoute).ConfigureAwait(false);
        var modalRes = await service.ShowAsync(
            settingsRoute,
            new UiOpenOptions { Modal = true, Layer = 80, AllowBack = true }).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(pageRes.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(modalRes.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(createdViews, Has.Count.EqualTo(2));
            Assert.That(createdViews[0].AppliedOptions!.Kind, Is.EqualTo(UiRouteKind.Page));
            Assert.That(createdViews[0].AppliedOptions!.Modal, Is.False);
            Assert.That(createdViews[1].AppliedOptions!.Kind, Is.EqualTo(UiRouteKind.Window));
            Assert.That(createdViews[1].AppliedOptions!.Modal, Is.True);
            Assert.That(createdViews[1].AppliedOptions!.Layer, Is.EqualTo(80));
        });
    }

    private sealed class OptionsTrackingView : IUiView, IUiOptionsAwareView
    {
        public UiRouteOptions? AppliedOptions
        {
            get; private set;
        }
        public bool IsAlive => true;
        public void ApplyEffectiveOptions(UiRouteOptions options) => AppliedOptions = options;
        public Task OpenAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CloseAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void SetVisible(bool visible)
        {
        }
        public void SetActive(bool active)
        {
        }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class StubUiHost : IUiHost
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

    private sealed class InlineDispatcher : IGameDispatcher
    {
        public Task InvokeAsync(Func<Task> callback, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return callback();
        }
    }
}
