// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Pause;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Scene;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Scene;
using GFramework.Game.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace GFramework.Game.Runtime;

/// <summary>Composes game services through standard DI without requiring framework component roles.</summary>
public static class GameServiceCollectionExtensions
{
    /// <summary>Registers one provider-owned pause manager, respecting an explicitly registered implementation.</summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddGamePause(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<IPauseStackManager>(provider =>
            new PauseStackManager(provider.GetService<ILogger<PauseStackManager>>()));
        return services;
    }

    /// <summary>Registers one UI service; its native host and dispatcher remain owned by the caller.</summary>
    /// <param name="services">Service collection.</param>
    /// <param name="routes">Typed route definitions and factories.</param>
    /// <param name="host">Native mounting and focus host, kept alive until service disposal.</param>
    /// <param name="dispatcher">Host operation dispatcher.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddGameUi(this IServiceCollection services, UiRegistry routes, IUiHost host, IGameDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(routes);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(dispatcher);
        if (services.Any(descriptor => descriptor.ServiceType == typeof(IUiService)))
            throw new InvalidOperationException("A UI service is already registered in this collection.");
        services.AddSingleton<IUiService>(provider => new UiService(routes, host, dispatcher,
            provider.GetService<IPauseStackManager>(), provider.GetService<ILogger<UiService>>(), provider.GetServices<IUiGuard>()));
        return services;
    }

    /// <summary>
    ///     Registers one UI service with a deferred route configuration callback that receives the built <see cref="IServiceProvider" />.
    /// </summary>
    /// <remarks>
    ///     Services that themselves depend on <see cref="IUiService" /> (such as a top-level application coordinator)
    ///     should be resolved lazily inside each route's view factory rather than eagerly inside <paramref name="configureRoutes" />,
    ///     preventing circular dependency resolution during <see cref="IUiService" /> construction.
    /// </remarks>
    /// <param name="services">Service collection.</param>
    /// <param name="configureRoutes">Callback populating the <see cref="UiRegistry" /> using the container provider.</param>
    /// <param name="host">Native mounting and focus host, kept alive until service disposal.</param>
    /// <param name="dispatcher">Host operation dispatcher.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddGameUi(
        this IServiceCollection services,
        Action<UiRegistry, IServiceProvider> configureRoutes,
        IUiHost host,
        IGameDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configureRoutes);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(dispatcher);
        if (services.Any(descriptor => descriptor.ServiceType == typeof(IUiService)))
            throw new InvalidOperationException("A UI service is already registered in this collection.");
        services.AddSingleton<IUiService>(provider =>
        {
            var routes = new UiRegistry();
            configureRoutes(routes, provider);
            return new UiService(routes, host, dispatcher,
                provider.GetService<IPauseStackManager>(), provider.GetService<ILogger<UiService>>(), provider.GetServices<IUiGuard>());
        });
        return services;
    }

    /// <summary>Registers one scene navigator whose host and factory remain caller-owned.</summary>
    /// <param name="services">Service collection.</param>
    /// <param name="factory">Native scene factory.</param>
    /// <param name="root">Native scene root.</param>
    /// <param name="dispatcher">Host operation dispatcher.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddGameScenes(this IServiceCollection services, ISceneFactory factory, ISceneRoot root, IGameDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(dispatcher);
        if (services.Any(descriptor => descriptor.ServiceType == typeof(ISceneRouter)))
            throw new InvalidOperationException("A scene navigator is already registered in this collection.");
        services.AddSingleton<ISceneRouter>(provider =>
            new SceneRouter(factory, root, dispatcher, provider.GetService<ILogger<SceneRouter>>()));
        return services;
    }

    /// <summary>
    ///     Registers one cross-layer scene transition coordinator, respecting an explicitly registered implementation.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="curtain">Optional presentation curtain (e.g., fade or shader wipe) owned by the caller.</param>
    /// <param name="defaultSkipAnimation">
    ///     When <see langword="true" />, transitions bypass curtain animations by default (for headless or smoke runs).
    /// </param>
    /// <param name="dispatcher">
    ///     Optional host dispatcher ensuring curtain and transition callbacks execute on the owning thread.
    ///     When omitted, the coordinator resolves an optional <see cref="IGameDispatcher" /> from DI or preserves caller context.
    /// </param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddSceneTransitionCoordinator(
        this IServiceCollection services,
        ISceneTransitionCurtain? curtain,
        bool defaultSkipAnimation,
        IGameDispatcher? dispatcher)
    {
        return services.AddSceneTransitionCoordinator(
            curtain,
            defaultSkipAnimation,
            dispatcher,
            pauseDuringTransition: false,
            pauseGroup: PauseGroup.Global);
    }

    /// <summary>
    ///     Registers one cross-layer scene transition coordinator with optional pause-stack integration during transitions,
    ///     respecting an explicitly registered implementation.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="curtain">Optional presentation curtain (e.g., fade or shader wipe) owned by the caller.</param>
    /// <param name="defaultSkipAnimation">
    ///     When <see langword="true" />, transitions bypass curtain animations by default (for headless or smoke runs).
    /// </param>
    /// <param name="dispatcher">
    ///     Optional host dispatcher ensuring curtain and transition callbacks execute on the owning thread.
    ///     When omitted, the coordinator resolves an optional <see cref="IGameDispatcher" /> from DI or preserves caller context.
    /// </param>
    /// <param name="pauseDuringTransition">
    ///     When <see langword="true" />, resolves an optional <see cref="IPauseStackManager" /> from DI and pauses
    ///     <paramref name="pauseGroup" /> across the full transition window.
    /// </param>
    /// <param name="pauseGroup">Target pause group used when <paramref name="pauseDuringTransition" /> is enabled.</param>
    /// <returns>The same collection.</returns>
    public static IServiceCollection AddSceneTransitionCoordinator(
        this IServiceCollection services,
        ISceneTransitionCurtain? curtain = null,
        bool defaultSkipAnimation = false,
        IGameDispatcher? dispatcher = null,
        bool pauseDuringTransition = false,
        PauseGroup pauseGroup = PauseGroup.Global)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<ISceneTransitionCoordinator>(provider =>
            new SceneTransitionCoordinator(
                curtain,
                defaultSkipAnimation,
                provider.GetService<ILogger<SceneTransitionCoordinator>>(),
                dispatcher ?? provider.GetService<IGameDispatcher>(),
                pauseDuringTransition ? provider.GetService<IPauseStackManager>() : null,
                pauseGroup));
        return services;
    }
}
