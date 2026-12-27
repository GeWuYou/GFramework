// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using System.Threading;
using Arch.Core;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Architectures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ArchSystem = Arch.System.ISystem<float>;

namespace GFramework.Ecs.Arch;

/// <summary>Configuration-only adapter joining the native runtime to one Architecture provider.</summary>
/// <param name="options">World creation, statistics and participant startup order; captured during configuration.</param>
/// <param name="enabled">Whether to register ECS for this composition.</param>
/// <param name="hostContext">Optional owning context for asynchronous host startup and stop.</param>
/// <param name="shutdownToken">
///     Optional default cancellation token observed by <see cref="ContextRuntimeLifetime" /> during host-context shutdown.
/// </param>
public sealed class ArchEcsModule(
    ArchOptions? options = null,
    bool enabled = true,
    SynchronizationContext? hostContext = null,
    CancellationToken shutdownToken = default) : IArchitectureModule
{
    /// <inheritdoc />
    public void ConfigureServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        if (!enabled)
        {
            return;
        }

        if (services.Any(descriptor => descriptor.ServiceType == typeof(World) ||
            descriptor.ServiceType == typeof(IArchRuntime)))
        {
            throw new InvalidOperationException("This composition already contains an Arch World or runtime.");
        }

        var captured = CaptureOptions(options);
        services.AddSingleton(_ => World.Create(
            chunkSizeInBytes: captured.ChunkSizeInBytes,
            minimumAmountOfEntitiesPerChunk: captured.MinimumEntitiesPerChunk,
            archetypeCapacity: captured.WorldCapacity,
            entityCapacity: captured.EntityCapacity));
        services.TryAddSingleton<ArchCommandBuffer>();
        services.AddSingleton<IArchRuntime>(provider => new ArchRuntime(
            provider.GetRequiredService<World>(),
            provider.GetServices<ArchSystem>(),
            captured,
            provider.GetRequiredService<ArchCommandBuffer>()));

        if (hostContext is null)
        {
            services.AddComponent(
                provider => new RuntimeLifetime(provider.GetRequiredService<IArchRuntime>()),
                captured.Priority);
        }
        else
        {
            services.AddComponent(
                provider => new ContextRuntimeLifetime(
                    () => provider.GetRequiredService<IArchRuntime>(),
                    hostContext,
                    shutdownToken),
                captured.Priority);
        }
    }

    /// <summary>Copies and validates caller options before adding any service descriptions.</summary>
    /// <param name="options">Caller-owned options, or defaults.</param>
    /// <returns>The validated composition-local snapshot.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Any of <see cref="ArchOptions.WorldCapacity" />, <see cref="ArchOptions.ChunkSizeInBytes" />,
    ///     <see cref="ArchOptions.MinimumEntitiesPerChunk" />, or <see cref="ArchOptions.EntityCapacity" /> is not positive.
    /// </exception>
    internal static ArchOptions CaptureOptions(ArchOptions? options)
    {
        var captured = new ArchOptions
        {
            WorldCapacity = options?.WorldCapacity ?? 1000,
            ChunkSizeInBytes = options?.ChunkSizeInBytes ?? 16384,
            MinimumEntitiesPerChunk = options?.MinimumEntitiesPerChunk ?? 100,
            EntityCapacity = options?.EntityCapacity ?? 64,
            EnableStatistics = options?.EnableStatistics ?? false,
            Priority = options?.Priority ?? 50,
        };
        if (captured.WorldCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "World capacity must be positive.");
        }

        if (captured.ChunkSizeInBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Chunk size in bytes must be positive.");
        }

        if (captured.MinimumEntitiesPerChunk <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Minimum entities per chunk must be positive.");
        }

        if (captured.EntityCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Entity capacity must be positive.");
        }

        return captured;
    }

    /// <summary>Owns business start/stop only; the provider owns systems and World final disposal.</summary>
    /// <param name="runtime">The same runtime injected into the host frame loop.</param>
    private sealed class RuntimeLifetime(IArchRuntime runtime) : ILifecycle
    {
        /// <inheritdoc />
        public void Initialize() => runtime.Initialize();

        /// <inheritdoc />
        public void Destroy() => runtime.Stop();
    }
}
