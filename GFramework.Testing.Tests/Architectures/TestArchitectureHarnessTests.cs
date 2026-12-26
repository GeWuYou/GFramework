// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Architectures;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Architectures;
using GFramework.Testing.Architectures;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;

namespace GFramework.Testing.Tests.Architectures;

/// <summary>
///     Integration tests verifying <see cref="TestArchitectureHarness" /> lifecycle, registration, lookup, and disposal behavior.
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class TestArchitectureHarnessTests
{
    /// <summary>
    ///     Verifies synchronous creation initializes components in ascending order and destroys them in reverse order on disposal.
    /// </summary>
    [Test]
    public void CreateStarted_Should_InitializeServicesAndComponentsInOrderAndDestroyOnDispose()
    {
        var log = new List<string>();
        var first = new RecordingSyncComponent("first", log);
        var second = new RecordingSecondarySyncComponent("second", log);

        using (var harness = TestArchitectureHarness.CreateStarted(services =>
               {
                   services.AddComponent(first, order: 10);
                   services.AddComponent(second, order: 1);
               }))
        {
            Assert.Multiple(() =>
            {
                Assert.That(harness.IsInitialized, Is.True);
                Assert.That(harness.IsDisposed, Is.False);
                Assert.That(harness.GetRequiredService<RecordingSyncComponent>(), Is.SameAs(first));
                Assert.That(harness.GetRequiredService<RecordingSecondarySyncComponent>(), Is.SameAs(second));
                Assert.That(log, Is.EqualTo((string[])["init:second", "init:first"]));
            });
        }

        Assert.That(log, Is.EqualTo((string[])["init:second", "init:first", "destroy:first", "destroy:second"]));
    }

    /// <summary>
    ///     Verifies asynchronous creation runs async participants and supports idempotent async disposal.
    /// </summary>
    [Test]
    public async Task CreateStartedAsync_Should_RunAsyncParticipantsAndDisposeIdempotently()
    {
        var participant = new RecordingAsyncComponent();
        var harness = await TestArchitectureHarness
            .CreateStartedAsync(services => services.AddComponent(participant))
            .ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(harness.IsInitialized, Is.True);
            Assert.That(participant.InitializeCount, Is.EqualTo(1));
            Assert.That(harness.GetService<RecordingAsyncComponent>(), Is.SameAs(participant));
            Assert.That(harness.GetService<ISampleService>(), Is.Null);
        });

        await harness.DisposeAsync().ConfigureAwait(false);
        await harness.DisposeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(harness.IsDisposed, Is.True);
            Assert.That(participant.DestroyCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     Verifies fluent singleton, component, module, multi-service lookup, and event recorder helpers.
    /// </summary>
    [Test]
    public async Task FluentRegistrations_Should_SupportSingletonComponentModuleAndEventRecorder()
    {
        var harness = new TestArchitectureHarness()
            .AddSingleton<ISampleService, SampleService>()
            .AddSingleton(new TagService("alpha"))
            .AddModule(new SampleModule())
            .AddComponent<OwnedSyncComponent>();

        try
        {
            await harness.InitializeAsync().ConfigureAwait(false);

            var service = harness.GetRequiredService<ISampleService>();
            var tags = harness.GetServices<TagService>();
            var component = harness.GetRequiredService<OwnedSyncComponent>();

            using var recorder = harness.RecordEvents<SampleEvent>();
            harness.EventBus.Publish(new SampleEvent("hello"));

            Assert.Multiple(() =>
            {
                Assert.That(service, Is.TypeOf<SampleService>());
                Assert.That(tags, Has.Count.EqualTo(2));
                Assert.That(component.Initialized, Is.True);
                Assert.That(recorder.Single().Message, Is.EqualTo("hello"));
            });
        }
        finally
        {
            await harness.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    ///     Verifies wrapping an external <see cref="IArchitecture" /> manages its lifecycle and blocks post-wrap service additions.
    /// </summary>
    [Test]
    public async Task ExternalArchitecture_Should_BeManagedWithoutAllowingAdditionalRegistrations()
    {
        var external = new ExternalTestArchitecture();
        var harness = new TestArchitectureHarness(external);

        try
        {
            Assert.Throws<InvalidOperationException>(() => harness.AddSingleton(new TagService("blocked")));

            await harness.InitializeAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(harness.Architecture, Is.SameAs(external));
                Assert.That(harness.GetRequiredService<TagService>().Name, Is.EqualTo("external"));
            });
        }
        finally
        {
            await harness.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    ///     Verifies registering services after initialization or disposal throws the expected exceptions.
    /// </summary>
    [Test]
    public async Task RegistrationAfterInitializationOrDisposal_Should_Throw()
    {
        var harness = await TestArchitectureHarness.CreateStartedAsync().ConfigureAwait(false);

        Assert.Throws<InvalidOperationException>(() => harness.AddSingleton(new TagService("late")));

        await harness.DisposeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.Throws<ObjectDisposedException>(() => harness.AddSingleton(new TagService("disposed")));
            Assert.Throws<ObjectDisposedException>(() => harness.Initialize());
        });

        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await harness.InitializeAsync().ConfigureAwait(false))
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     Verifies startup failures clean up and propagate the original failure.
    /// </summary>
    [Test]
    public async Task CreateStartedAsync_WhenStartupFails_Should_PropagateException()
    {
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await TestArchitectureHarness
                .CreateStartedAsync(services => services.AddComponent<FailingAsyncComponent>())
                .ConfigureAwait(false);
        }).ConfigureAwait(false);

        Assert.That(ex?.Message, Does.Contain("startup-boom"));
    }

    /// <summary>
    ///     Verifies null arguments are rejected cleanly.
    /// </summary>
    [Test]
    public void NullArguments_Should_ThrowArgumentNullException()
    {
        using var harness = new TestArchitectureHarness();

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => _ = new TestArchitectureHarness((IArchitecture)null!));
            Assert.Throws<ArgumentNullException>(() => harness.ConfigureServices(null!));
            Assert.Throws<ArgumentNullException>(() => harness.AddSingleton<TagService>(null!));
            Assert.Throws<ArgumentNullException>(() => harness.AddComponent<RecordingSyncComponent>(null!));
            Assert.Throws<ArgumentNullException>(() => harness.AddModule(null!));
        });
    }

    /// <summary>
    ///     Sample contract used by harness registration tests.
    /// </summary>
    private interface ISampleService;

    /// <summary>
    ///     Sample service implementation used by harness registration tests.
    /// </summary>
    private sealed class SampleService : ISampleService;

    /// <summary>
    ///     Simple value holder for multi-registration assertions.
    /// </summary>
    /// <param name="name">The tag name.</param>
    private sealed class TagService(string name)
    {
        /// <summary>
        ///     Gets the tag name.
        /// </summary>
        public string Name { get; } = name;
    }

    /// <summary>
    ///     Sample event payload used to verify <see cref="TestArchitectureHarness.RecordEvents{TEvent}" />.
    /// </summary>
    /// <param name="Message">Event payload message.</param>
    private sealed record SampleEvent(string Message);

    /// <summary>
    ///     Sample architecture module adding a secondary <see cref="TagService" /> registration.
    /// </summary>
    private sealed class SampleModule : IArchitectureModule
    {
        /// <inheritdoc />
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton(new TagService("from-module"));
        }
    }

    /// <summary>
    ///     Synchronous lifecycle participant recording initialization and destruction events.
    /// </summary>
    /// <param name="name">Participant label.</param>
    /// <param name="log">Shared call log.</param>
    private sealed class RecordingSyncComponent(string name, List<string> log) : IInitializable, IDestroyable
    {
        /// <inheritdoc />
        public void Initialize() => log.Add($"init:{name}");

        /// <inheritdoc />
        public void Destroy() => log.Add($"destroy:{name}");
    }

    /// <summary>
    ///     Secondary synchronous lifecycle participant used to verify multi-component ordering.
    /// </summary>
    /// <param name="name">Participant label.</param>
    /// <param name="log">Shared call log.</param>
    private sealed class RecordingSecondarySyncComponent(string name, List<string> log) : IInitializable, IDestroyable
    {
        /// <inheritdoc />
        public void Initialize() => log.Add($"init:{name}");

        /// <inheritdoc />
        public void Destroy() => log.Add($"destroy:{name}");
    }

    /// <summary>
    ///     Container-owned synchronous component tracking initialization.
    /// </summary>
    private sealed class OwnedSyncComponent : IInitializable
    {
        /// <summary>
        ///     Gets a value indicating whether <see cref="Initialize" /> ran.
        /// </summary>
        public bool Initialized
        {
            get; private set;
        }

        /// <inheritdoc />
        public void Initialize() => Initialized = true;
    }

    /// <summary>
    ///     Asynchronous lifecycle participant counting initialization and destruction calls.
    /// </summary>
    private sealed class RecordingAsyncComponent : IAsyncInitializable, IAsyncDestroyable
    {
        /// <summary>
        ///     Gets the number of initialization invocations.
        /// </summary>
        public int InitializeCount
        {
            get; private set;
        }

        /// <summary>
        ///     Gets the number of destruction invocations.
        /// </summary>
        public int DestroyCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            InitializeCount++;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public ValueTask DestroyAsync()
        {
            DestroyCount++;
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>
    ///     Component that fails during async startup to verify harness cleanup behavior.
    /// </summary>
    private sealed class FailingAsyncComponent : IAsyncInitializable
    {
        /// <inheritdoc />
        public Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("startup-boom");
        }
    }

    /// <summary>
    ///     External architecture implementation used to test wrapping mode.
    /// </summary>
    private sealed class ExternalTestArchitecture : Architecture
    {
        /// <inheritdoc />
        protected override void ConfigureServices(IServiceCollection services)
        {
            services.AddSingleton(new TagService("external"));
        }
    }
}
