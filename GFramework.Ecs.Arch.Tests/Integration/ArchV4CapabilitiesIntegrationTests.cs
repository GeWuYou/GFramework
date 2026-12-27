// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Threading;
using Arch.Core;
using Arch.System;
using GFramework.Core.Architectures;
using GFramework.Ecs.Arch.Abstractions;
using GFramework.Ecs.Arch.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Ecs.Arch.Tests.Integration;

/// <summary>
///     Verifies DI and <see cref="Architecture" /> integration for <see cref="IArchWorldRegistry" />,
///     <see cref="ArchCommandBuffer" />, and cancellable host-context shutdown.
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class ArchV4CapabilitiesIntegrationTests
{
    /// <summary>
    ///     Verifies <see cref="ArchExtensions.AddArchWorldRegistry" /> borrows the DI-owned default <see cref="World" />,
    ///     exposes pre-configured named worlds, and disposes owned worlds cleanly on teardown without double-disposal.
    /// </summary>
    [Test]
    public async Task AddArchWorldRegistry_IntegratesWithArchitectureAndBorrowsDefaultWorld()
    {
        World? secondaryWorld = null;
        await using var architecture = new ConfigurableArchitecture(services =>
        {
            services.AddArch();
            services.AddArchWorldRegistry(registry => secondaryWorld = registry.GetOrCreateWorld("secondary"));
        });

        await architecture.InitializeAsync().ConfigureAwait(false);

        var defaultWorld = architecture.Services.GetRequiredService<World>();
        var registry = architecture.Services.GetRequiredService<IArchWorldRegistry>();

        Assert.Multiple(() =>
        {
            Assert.That(registry.DefaultWorld, Is.SameAs(defaultWorld));
            Assert.That(secondaryWorld, Is.Not.Null);
            Assert.That(registry.GetWorld("secondary"), Is.SameAs(secondaryWorld));
        });

        await architecture.DestroyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(World.Worlds, Does.Not.Contain(defaultWorld));
            Assert.That(World.Worlds, Does.Not.Contain(secondaryWorld));
        });
    }

    /// <summary>
    ///     Verifies <see cref="ArchEcsModule" /> registers a shared <see cref="ArchCommandBuffer" /> injected into DI systems
    ///     and automatically flushed at <see cref="EcsUpdatePhase" /> boundaries.
    /// </summary>
    [Test]
    public async Task AddArch_WiresSharedCommandBufferAcrossPhasedDiSystems()
    {
        var observedCount = 0;
        await using var architecture = new ConfigurableArchitecture(services =>
        {
            services.AddArch();
            services.AddSingleton<ISystem<float>, SpawnInInputSystem>();
            services.AddSingleton<ISystem<float>>(provider =>
                new CountInSimulationSystem(provider.GetRequiredService<World>(), count => observedCount = count));
        });

        await architecture.InitializeAsync().ConfigureAwait(false);

        var runtime = (ArchRuntime)architecture.Services.GetRequiredService<IArchRuntime>();
        var buffer = architecture.Services.GetRequiredService<ArchCommandBuffer>();
        Assert.That(runtime.CommandBuffer, Is.SameAs(buffer));

        runtime.Update(0.016f);
        Assert.Multiple(() =>
        {
            Assert.That(observedCount, Is.EqualTo(1));
            Assert.That(buffer.IsEmpty, Is.True);
        });
    }

    /// <summary>
    ///     Verifies <see cref="ArchExtensions.AddArch" /> propagates <c>shutdownToken</c> into
    ///     <see cref="ContextRuntimeLifetime" /> so <see cref="Architecture.DestroyAsync" /> does not hang if the host
    ///     dispatcher stops pumping.
    /// </summary>
    [Test]
    public async Task AddArch_ShutdownTokenCancelsStalledHostContextTeardown()
    {
        var context = new ManualContext();
        using var shutdownCts = new CancellationTokenSource();

        var architecture = new ConfigurableArchitecture(services =>
            services.AddArch(hostContext: context, shutdownToken: shutdownCts.Token));

        var initTask = architecture.InitializeAsync(CancellationToken.None);
        context.DrainAll();
        await initTask.ConfigureAwait(false);

        var destroyTask = architecture.DestroyAsync().AsTask();
        await shutdownCts.CancelAsync().ConfigureAwait(false);

        var error = (await Assert.ThrowsAsync<AggregateException>(async () => await destroyTask.ConfigureAwait(false))
            .ConfigureAwait(false))!;
        Assert.That(error.Flatten().InnerExceptions, Has.Some.InstanceOf<OperationCanceledException>());
    }

    /// <summary>Marker component spawned during DI command-buffer integration tests.</summary>
    [StructLayout(LayoutKind.Auto)]
    private struct SpawnedMarker;

    /// <summary>Configurable architecture for integration tests.</summary>
    /// <param name="configure">Service registration callback.</param>
    private sealed class ConfigurableArchitecture(Action<IServiceCollection> configure)
        : GFramework.Core.Architectures.Architecture
    {
        /// <inheritdoc />
        protected override void ConfigureServices(IServiceCollection services) => configure(services);
    }

    /// <summary>Input-phase DI system recording entity creation into the shared <see cref="ArchCommandBuffer" />.</summary>
    /// <param name="world">Canonical ECS world.</param>
    /// <param name="commandBuffer">Shared command buffer registered by <see cref="ArchEcsModule" />.</param>
    private sealed class SpawnInInputSystem(World world, ArchCommandBuffer commandBuffer)
        : PhasedArchSystemAdapter<float>(world, EcsUpdatePhase.Input)
    {
        /// <inheritdoc />
        protected override void OnUpdate(in float t) => commandBuffer.Create(new SpawnedMarker());
    }

    /// <summary>Simulation-phase DI system counting entities with <see cref="SpawnedMarker" />.</summary>
    /// <param name="world">Canonical ECS world.</param>
    /// <param name="onCount">Callback receiving the observed entity count.</param>
    private sealed class CountInSimulationSystem(World world, Action<int> onCount)
        : PhasedArchSystemAdapter<float>(world, EcsUpdatePhase.Simulation)
    {
        private readonly QueryDescription _query = new QueryDescription().WithAll<SpawnedMarker>();

        /// <inheritdoc />
        protected override void OnUpdate(in float t) => onCount(World.CountEntities(in _query));
    }

    /// <summary>Manual synchronization context for testing stalled teardown cancellation.</summary>
    private sealed class ManualContext : SynchronizationContext
    {
        private readonly ConcurrentQueue<(SendOrPostCallback Callback, object? State)> _queue = new();

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state) => _queue.Enqueue((d, state));

        /// <summary>Drains all queued callbacks synchronously on the current thread.</summary>
        public void DrainAll()
        {
            var previous = Current;
            SetSynchronizationContext(this);
            try
            {
                while (_queue.TryDequeue(out var item))
                {
                    item.Callback(item.State);
                }
            }
            finally
            {
                SetSynchronizationContext(previous);
            }
        }
    }
}
