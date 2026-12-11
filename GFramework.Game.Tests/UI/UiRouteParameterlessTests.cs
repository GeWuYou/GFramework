// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using GFramework.Game.Runtime;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Game.Tests.UI;

/// <summary>
///     验证无参 <see cref="UiRoute" />、<see cref="UiDialogRoute{TResult}" /> 及延迟配置重载
///     <see cref="GameServiceCollectionExtensions.AddGameUi(IServiceCollection, Action{UiRegistry, IServiceProvider}, IUiHost, IGameDispatcher)" /> 的行为。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class UiRouteParameterlessTests
{
    /// <summary>
    ///     验证无参页面路由与无参对话框路由无需哑元参数即可完成导航与结果提交。
    /// </summary>
    [Test]
    public async Task ParameterlessRoutes_Should_PushReplaceShowAndShowDialog()
    {
        var mainRoute = new UiRoute("main_menu");
        var optionsRoute = new UiRoute("options");
        var hudRoute = new UiRoute("hud", new UiRouteOptions { Kind = UiRouteKind.Window });
        var confirmRoute = new UiDialogRoute<bool>("confirm_exit");

        var dialogOpened = new TaskCompletionSource<UiDialogContext<bool>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var routes = new UiRegistry()
            .Register(mainRoute, (_, _) => Task.FromResult<IUiView>(new FakeView()))
            .Register(optionsRoute, (_, _) => Task.FromResult<IUiView>(new FakeView()))
            .Register(hudRoute, (_, _) => Task.FromResult<IUiView>(new FakeView()))
            .Register(confirmRoute, (ctx, _) =>
            {
                dialogOpened.TrySetResult(ctx);
                return Task.FromResult<IUiView>(new FakeView());
            });

        await using var service = new UiService(routes, new FakeHost(), new InlineGameDispatcher());

        var pushed = await service.PushAsync(mainRoute).ConfigureAwait(false);
        var replaced = await service.ReplaceAsync(optionsRoute).ConfigureAwait(false);
        var shown = await service.ShowAsync(hudRoute).ConfigureAwait(false);

        var dialogTask = service.ShowDialogAsync(confirmRoute);
        var dialogContext = await dialogOpened.Task.ConfigureAwait(false);
        await dialogContext.CompleteAsync(result: true).ConfigureAwait(false);
        var dialogResult = await dialogTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(pushed.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(replaced.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(shown.Status, Is.EqualTo(UiOperationStatus.Applied));
            Assert.That(dialogResult.Accepted, Is.True);
            Assert.That(dialogResult.Value, Is.True);
            Assert.That(service.Snapshot.Views.Select(static v => v.RouteKey), Is.EquivalentTo((string[])["options", "hud"]));
        });
    }

    /// <summary>
    ///     验证延迟配置版 <c>AddGameUi</c> 允许在视图工厂内惰性解析依赖 <see cref="IUiService" /> 的应用协调器而不发生循环依赖。
    /// </summary>
    [Test]
    public async Task AddGameUi_WithDeferredProviderCallback_Should_AvoidCircularDependency()
    {
        var menuRoute = new UiRoute("menu");
        GameCoordinator? resolvedCoordinator = null;

        var services = new ServiceCollection();
        services.AddSingleton<GameCoordinator>();
        services.AddGameUi(
            (routes, provider) =>
            {
                routes.Register(menuRoute, (_, _) =>
                {
                    resolvedCoordinator = provider.GetRequiredService<GameCoordinator>();
                    return Task.FromResult<IUiView>(new FakeView());
                });
            },
            new FakeHost(),
            new InlineGameDispatcher());

        await using var provider = services.BuildServiceProvider();
        var coordinator = provider.GetRequiredService<GameCoordinator>();
        await coordinator.OpenMenuAsync(menuRoute).ConfigureAwait(false);

        Assert.That(resolvedCoordinator, Is.SameAs(coordinator));
    }

    private sealed class GameCoordinator(IUiService ui)
    {
        public Task<UiOperationResult> OpenMenuAsync(UiRoute route) => ui.ReplaceAsync(route);
    }

    private sealed class FakeHost : IUiHost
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

    private sealed class FakeView : IUiView
    {
        public bool IsAlive { get; private set; } = true;

        public Task OpenAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task CloseAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void SetVisible(bool visible)
        {
        }

        public void SetActive(bool active)
        {
        }

        public ValueTask DisposeAsync()
        {
            IsAlive = false;
            return ValueTask.CompletedTask;
        }
    }
}
