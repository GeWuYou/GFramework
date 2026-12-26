// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Events;
using GFramework.Core.Abstractions.Properties;
using GFramework.Core.Architectures;
using GFramework.Testing.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Testing.Architectures;

/// <summary>
///     Manages creation, service registration, startup, lookup, and deterministic teardown of a test
///     <see cref="IArchitecture" /> instance without requiring a specific test runner.
/// </summary>
/// <remarks>
///     When no explicit <see cref="IArchitectureConfiguration" /> is supplied, the harness configures
///     <see cref="NullLoggerFactory.Instance" /> so tests do not spin up console logging noise.
///     Both <see cref="DisposeAsync" /> and <see cref="Dispose" /> are idempotent and delegate to
///     <c>DestroyAsync</c> on the underlying architecture.
/// </remarks>
public sealed class TestArchitectureHarness : IAsyncDisposable, IDisposable
{
    private readonly List<Action<IServiceCollection>>? _configureActions;
    private readonly IArchitecture _architecture;
    private int _initialized;
    private int _disposed;

    /// <summary>
    ///     Creates a harness that owns a fresh test <see cref="GFramework.Core.Architectures.Architecture" />.
    /// </summary>
    /// <param name="configureServices">Optional initial service registration callback.</param>
    /// <param name="configuration">
    ///     Optional architecture logging configuration; when <see langword="null" />, a silent
    ///     <see cref="NullLoggerFactory.Instance" /> configuration is used.
    /// </param>
    public TestArchitectureHarness(
        Action<IServiceCollection>? configureServices = null,
        IArchitectureConfiguration? configuration = null)
    {
        _configureActions = [];
        if (configureServices is not null)
        {
            _configureActions.Add(configureServices);
        }

        _architecture = new HarnessArchitecture(_configureActions, configuration ?? CreateSilentConfiguration());
    }

    /// <summary>
    ///     Creates a harness that manages the lifecycle of an externally constructed <see cref="IArchitecture" />.
    /// </summary>
    /// <param name="architecture">The architecture instance whose startup and disposal the harness will coordinate.</param>
    /// <exception cref="ArgumentNullException"><paramref name="architecture" /> is <see langword="null" />.</exception>
    public TestArchitectureHarness(IArchitecture architecture)
    {
        ArgumentNullException.ThrowIfNull(architecture);
        _architecture = architecture;
    }

    /// <summary>
    ///     Gets the underlying <see cref="IArchitecture" /> managed by this harness.
    /// </summary>
    public IArchitecture Architecture => _architecture;

    /// <summary>
    ///     Gets the root <see cref="IServiceProvider" /> exposed by <see cref="Architecture" />.
    /// </summary>
    public IServiceProvider Services => _architecture.Services;

    /// <summary>
    ///     Gets the default <see cref="IEventBus" /> registered in the architecture container.
    /// </summary>
    public IEventBus EventBus => GetRequiredService<IEventBus>();

    /// <summary>
    ///     Gets a value indicating whether initialization has been started through this harness.
    /// </summary>
    public bool IsInitialized => Volatile.Read(ref _initialized) != 0;

    /// <summary>
    ///     Gets a value indicating whether this harness has been disposed.
    /// </summary>
    public bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>
    ///     Creates and synchronously initializes a test architecture harness.
    /// </summary>
    /// <param name="configureServices">Optional service registration callback.</param>
    /// <param name="configuration">Optional architecture configuration.</param>
    /// <returns>An initialized <see cref="TestArchitectureHarness" /> ready for service resolution.</returns>
    public static TestArchitectureHarness CreateStarted(
        Action<IServiceCollection>? configureServices = null,
        IArchitectureConfiguration? configuration = null)
    {
        var harness = new TestArchitectureHarness(configureServices, configuration);
        try
        {
            harness.Initialize();
            return harness;
        }
        catch
        {
            harness.Dispose();
            throw;
        }
    }

    /// <summary>
    ///     Creates and asynchronously initializes a test architecture harness.
    /// </summary>
    /// <param name="configureServices">Optional service registration callback.</param>
    /// <param name="configuration">Optional architecture configuration.</param>
    /// <param name="cancellationToken">Cancels initialization and triggers cleanup.</param>
    /// <returns>An initialized <see cref="TestArchitectureHarness" /> ready for service resolution.</returns>
    public static async Task<TestArchitectureHarness> CreateStartedAsync(
        Action<IServiceCollection>? configureServices = null,
        IArchitectureConfiguration? configuration = null,
        CancellationToken cancellationToken = default)
    {
        var harness = new TestArchitectureHarness(configureServices, configuration);
        try
        {
            await harness.InitializeAsync(cancellationToken).ConfigureAwait(false);
            return harness;
        }
        catch
        {
            await harness.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>
    ///     Appends a service registration callback executed when the owned test architecture builds its container.
    /// </summary>
    /// <param name="configure">The service configuration action.</param>
    /// <returns>This harness for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configure" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">
    ///     The harness wraps an external architecture or has already been initialized.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The harness has already been disposed.</exception>
    public TestArchitectureHarness ConfigureServices(Action<IServiceCollection> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        EnsureConfigurable();
        _configureActions!.Add(configure);
        return this;
    }

    /// <summary>
    ///     Registers a caller-owned singleton instance before startup.
    /// </summary>
    /// <typeparam name="TService">The service contract type.</typeparam>
    /// <param name="instance">The singleton instance to register.</param>
    /// <returns>This harness for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="instance" /> is <see langword="null" />.</exception>
    public TestArchitectureHarness AddSingleton<TService>(TService instance)
        where TService : class
    {
        ArgumentNullException.ThrowIfNull(instance);
        return ConfigureServices(services => services.AddSingleton(instance));
    }

    /// <summary>
    ///     Registers a container-owned singleton implementation before startup.
    /// </summary>
    /// <typeparam name="TService">The service contract type.</typeparam>
    /// <typeparam name="TImplementation">The concrete implementation type.</typeparam>
    /// <returns>This harness for fluent chaining.</returns>
    public TestArchitectureHarness AddSingleton<TService, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>()
        where TService : class
        where TImplementation : class, TService
    {
        return ConfigureServices(static services => services.AddSingleton<TService, TImplementation>());
    }

    /// <summary>
    ///     Registers a container-owned lifecycle component under its concrete type before startup.
    /// </summary>
    /// <typeparam name="TComponent">The concrete lifecycle participant type.</typeparam>
    /// <param name="order">Ascending startup order; ties preserve registration order.</param>
    /// <returns>This harness for fluent chaining.</returns>
    public TestArchitectureHarness AddComponent<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TComponent>(int order = 0)
        where TComponent : class
    {
        return ConfigureServices(services => services.AddComponent<TComponent>(order));
    }

    /// <summary>
    ///     Registers a container-owned lifecycle component under its service contract before startup.
    /// </summary>
    /// <typeparam name="TService">The canonical service contract type.</typeparam>
    /// <typeparam name="TImplementation">The concrete lifecycle participant implementation.</typeparam>
    /// <param name="order">Ascending startup order; ties preserve registration order.</param>
    /// <returns>This harness for fluent chaining.</returns>
    public TestArchitectureHarness AddComponent<TService, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TImplementation>(int order = 0)
        where TService : class
        where TImplementation : class, TService
    {
        return ConfigureServices(services => services.AddComponent<TService, TImplementation>(order));
    }

    /// <summary>
    ///     Registers a caller-owned lifecycle component instance before startup.
    /// </summary>
    /// <typeparam name="TService">The canonical service contract type.</typeparam>
    /// <param name="instance">The lifecycle participant instance.</param>
    /// <param name="order">Ascending startup order; ties preserve registration order.</param>
    /// <returns>This harness for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="instance" /> is <see langword="null" />.</exception>
    public TestArchitectureHarness AddComponent<TService>(TService instance, int order = 0)
        where TService : class
    {
        ArgumentNullException.ThrowIfNull(instance);
        return ConfigureServices(services => services.AddComponent(instance, order));
    }

    /// <summary>
    ///     Registers an <see cref="IArchitectureModule" /> before startup.
    /// </summary>
    /// <param name="module">The architecture module to add.</param>
    /// <returns>This harness for fluent chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="module" /> is <see langword="null" />.</exception>
    public TestArchitectureHarness AddModule(IArchitectureModule module)
    {
        ArgumentNullException.ThrowIfNull(module);
        return ConfigureServices(services => services.AddModule(module));
    }

    /// <summary>
    ///     Synchronously initializes the managed architecture.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The harness has already been disposed.</exception>
    public void Initialize()
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        Interlocked.Exchange(ref _initialized, 1);
        _architecture.Initialize();
    }

    /// <summary>
    ///     Asynchronously initializes the managed architecture.
    /// </summary>
    /// <param name="cancellationToken">Cancels initialization and triggers cleanup.</param>
    /// <returns>A task representing initialization completion.</returns>
    /// <exception cref="ObjectDisposedException">The harness has already been disposed.</exception>
    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        Interlocked.Exchange(ref _initialized, 1);
        return _architecture.InitializeAsync(cancellationToken);
    }

    /// <summary>
    ///     Resolves a required service from <see cref="Services" />.
    /// </summary>
    /// <typeparam name="TService">The requested service type.</typeparam>
    /// <returns>The resolved service instance.</returns>
    public TService GetRequiredService<TService>()
        where TService : notnull
    {
        return _architecture.Services.GetRequiredService<TService>();
    }

    /// <summary>
    ///     Resolves an optional service from <see cref="Services" />.
    /// </summary>
    /// <typeparam name="TService">The requested service type.</typeparam>
    /// <returns>The resolved service instance, or <see langword="null" /> when not registered.</returns>
    public TService? GetService<TService>()
    {
        return _architecture.Services.GetService<TService>();
    }

    /// <summary>
    ///     Resolves all registered instances of <typeparamref name="TService" /> in registration order.
    /// </summary>
    /// <typeparam name="TService">The requested service type.</typeparam>
    /// <returns>A read-only snapshot of all matching services.</returns>
    public IReadOnlyList<TService> GetServices<TService>()
    {
        return [.. _architecture.Services.GetServices<TService>()];
    }

    /// <summary>
    ///     Creates an <see cref="EventRecorder{TEvent}" /> subscribed to the architecture's <see cref="EventBus" />.
    /// </summary>
    /// <typeparam name="TEvent">The event payload type to record.</typeparam>
    /// <param name="priority">Subscription priority on the bus.</param>
    /// <returns>A disposable recorder capturing events published on <see cref="EventBus" />.</returns>
    public EventRecorder<TEvent> RecordEvents<TEvent>(int priority = 0)
    {
        return new EventRecorder<TEvent>(EventBus, priority);
    }

    /// <summary>
    ///     Destroys the underlying architecture idempotently and marks the harness as disposed.
    /// </summary>
    /// <returns>A <see cref="ValueTask" /> representing shutdown completion.</returns>
    public ValueTask DestroyAsync()
    {
        Interlocked.Exchange(ref _disposed, 1);
        return _architecture.DestroyAsync();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return DestroyAsync();
    }

    /// <summary>
    ///     Synchronously destroys the managed architecture and releases its DI container.
    /// </summary>
    public void Dispose()
    {
        var destroyTask = DestroyAsync();
        if (!destroyTask.IsCompletedSuccessfully)
        {
            destroyTask.AsTask().GetAwaiter().GetResult();
        }
    }

    private void EnsureConfigurable()
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        if (_configureActions is null)
        {
            throw new InvalidOperationException(
                "Services cannot be added to a harness that wraps an external IArchitecture instance.");
        }

        if (IsInitialized)
        {
            throw new InvalidOperationException(
                "Services cannot be added after the test architecture has been initialized.");
        }
    }

    private static ArchitectureConfiguration CreateSilentConfiguration()
    {
        return new ArchitectureConfiguration
        {
            LoggerProperties = new LoggerProperties
            {
                LoggerFactory = NullLoggerFactory.Instance,
            },
        };
    }

    /// <summary>
    ///     Concrete test architecture owned by <see cref="TestArchitectureHarness" />.
    /// </summary>
    private sealed class HarnessArchitecture(
        IReadOnlyList<Action<IServiceCollection>> configureActions,
        IArchitectureConfiguration configuration)
        : Architecture(configuration)
    {
        /// <inheritdoc />
        protected override void ConfigureServices(IServiceCollection services)
        {
            for (var i = 0; i < configureActions.Count; i++)
            {
                configureActions[i](services);
            }
        }
    }
}
