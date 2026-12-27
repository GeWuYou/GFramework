// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using Arch.Core;
using GFramework.Core.Architectures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace GFramework.Ecs.Arch.Extensions;

/// <summary>Standard composition-root extensions for optional Arch ECS adoption.</summary>
public static class ArchExtensions
{
    /// <summary>Describes one ECS World and its runtime participant.</summary>
    /// <param name="services">The composition root to configure.</param>
    /// <param name="configure">The explicit world and startup options.</param>
    /// <param name="hostContext">
    ///     Explicit owning context for asynchronous native-host lifecycle; <see langword="null" /> retains synchronous
    ///     adoption.
    /// </param>
    /// <param name="shutdownToken">
    ///     Optional cancellation token observed by <see cref="ContextRuntimeLifetime" /> during host-context shutdown.
    /// </param>
    /// <returns>The original service collection.</returns>
    public static IServiceCollection AddArch(
        this IServiceCollection services,
        Action<ArchOptions>? configure = null,
        SynchronizationContext? hostContext = null,
        CancellationToken shutdownToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        var options = new ArchOptions();
        configure?.Invoke(options);
        return services.AddModule(new ArchEcsModule(options, hostContext: hostContext, shutdownToken: shutdownToken));
    }

    /// <summary>
    ///     Registers an <see cref="IArchWorldRegistry" /> backed by the composition root's canonical <see cref="World" />.
    /// </summary>
    /// <param name="services">The composition root to configure.</param>
    /// <param name="configure">Optional callback invoked when the registry singleton is created to pre-register worlds.</param>
    /// <returns>The original service collection.</returns>
    /// <remarks>
    ///     The registered <see cref="IArchWorldRegistry" /> borrows the DI-owned default <see cref="World" /> without
    ///     disposing it during registry teardown, while disposing any owned named worlds created via
    ///     <see cref="IArchWorldRegistry.GetOrCreateWorld" /> or registered with ownership transferred.
    /// </remarks>
    public static IServiceCollection AddArchWorldRegistry(
        this IServiceCollection services,
        Action<IArchWorldRegistry>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<IArchWorldRegistry>(provider =>
        {
            var registry = new ArchWorldRegistry(provider.GetRequiredService<World>(), ownsDefaultWorld: false);
            try
            {
                configure?.Invoke(registry);
                return registry;
            }
            catch
            {
                registry.Dispose();
                throw;
            }
        });
        return services;
    }
}
