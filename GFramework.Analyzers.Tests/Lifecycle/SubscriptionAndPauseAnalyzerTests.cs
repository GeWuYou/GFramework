// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Lifecycle;
using GFramework.Analyzers.Tests.Helpers;

namespace GFramework.Analyzers.Tests.Lifecycle;

/// <summary>
///     Verifies event subscription and pause handle capture checks (<c>GF_Life_002</c>).
/// </summary>
[TestFixture]
public sealed class SubscriptionAndPauseAnalyzerTests
{
    /// <summary>
    ///     Verifies that bare statement invocations of <c>Subscribe</c>, <c>SubscribeWithContext</c>,
    ///     <c>PauseScope</c>, and <c>Push</c> report <c>GF_Life_002</c>.
    /// </summary>
    [Test]
    public async Task BareStatementCalls_ReportGFLife002()
    {
        const string source = """
            using GFramework.Core.Abstractions.Events;
            using GFramework.Core.Abstractions.Pause;

            namespace Sample.Client;

            public sealed class MenuHooks
            {
                public void WireBad(IEventBus bus, IPauseStackManager pause)
                {
                    bus.Subscribe<int>(_ => { });
                    bus.SubscribeWithContext<int>(_ => { });
                    pause.PauseScope("menu");
                    pause.Push("modal");
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<SubscriptionAndPauseAnalyzer>(
            [
                ("stubs/Lifecycle.g.cs", GFrameworkTestStubs.LifecycleStubs),
                ("game/MenuHooks.cs", source),
            ]).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(4));
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.DiscardedLifecycleHandle, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies that null-conditional bare calls (<c>bus?.Subscribe(...)</c>, <c>pause?.Push(...)</c>) report
    ///     <c>GF_Life_002</c>.
    /// </summary>
    [Test]
    public async Task NullConditionalBareStatementCalls_ReportGFLife002()
    {
        const string source = """
            using GFramework.Core.Abstractions.Events;
            using GFramework.Core.Abstractions.Pause;

            namespace Sample.Client;

            public sealed class MenuHooks
            {
                public void WireBadOptional(IEventBus? bus, IPauseStackManager? pause)
                {
                    bus?.Subscribe<int>(_ => { });
                    bus?.SubscribeWithContext<int>(_ => { });
                    pause?.PauseScope("menu");
                    pause?.Push("modal");
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<SubscriptionAndPauseAnalyzer>(
            [
                ("stubs/Lifecycle.g.cs", GFrameworkTestStubs.LifecycleStubs),
                ("game/MenuHooks.cs", source),
            ]).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(4));
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.DiscardedLifecycleHandle, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies that captured handles and explicit discard assignments (<c>_ = ...</c>) pass cleanly.
    /// </summary>
    [Test]
    public async Task CapturedHandlesAndExplicitDiscards_ProduceZeroDiagnostics()
    {
        const string source = """
            using System;
            using GFramework.Core.Abstractions.Events;
            using GFramework.Core.Abstractions.Pause;

            namespace Sample.Client;

            public sealed class MenuHooks
            {
                private IDisposable? _subscription;

                public void WireGood(IEventBus bus, IEventBus? optionalBus, IPauseStackManager pause, IPauseStackManager? optionalPause)
                {
                    _subscription = bus.Subscribe<int>(_ => { });
                    _ = bus.SubscribeWithContext<int>(_ => { });
                    _ = optionalBus?.Subscribe<int>(_ => { });
                    _ = optionalPause?.Push("ok");
                    using var scope = pause.PauseScope("menu");
                    var token = pause.Push("modal");
                    _ = token;
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<SubscriptionAndPauseAnalyzer>(
            [
                ("stubs/Lifecycle.g.cs", GFrameworkTestStubs.LifecycleStubs),
                ("game/MenuHooks.cs", source),
            ]).ConfigureAwait(false);

        Assert.That(diagnostics, Is.Empty);
    }

    /// <summary>
    ///     Verifies that discarded <c>IEvent.Register</c> and <c>IReadonlyBindableProperty&lt;T&gt;.Register*</c>
    ///     calls report <c>GF_Life_002</c>, while <c>UnRegister</c> and captured/explicitly discarded calls pass.
    /// </summary>
    [Test]
    public async Task EventAndBindablePropertyRegisterCalls_ReportGFLife002WhenDiscarded()
    {
        const string source = """
            using System;
            using GFramework.Core.Abstractions.Events;
            using GFramework.Core.Abstractions.Property;

            namespace Sample.Client;

            public sealed class PropertyHooks
            {
                public void Wire(IEvent signal, IReadonlyBindableProperty<int> score, IBindableProperty<int> hp)
                {
                    Action<int> onHpChanged = _ => { };
                    signal.Register(() => { });
                    score.Register(_ => { });
                    score.RegisterWithInitValue(_ => { });
                    hp?.RegisterWithInitValue(_ => { });

                    // Allowed calls:
                    hp?.UnRegister(onHpChanged);
                    _ = signal.Register(() => { });
                    using var sub = score.RegisterWithInitValue(_ => { });
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<SubscriptionAndPauseAnalyzer>(
            [
                ("stubs/Lifecycle.g.cs", GFrameworkTestStubs.LifecycleStubs),
                ("game/PropertyHooks.cs", source),
            ]).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(4));
        Assert.That(
            diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.DiscardedLifecycleHandle, StringComparison.Ordinal)),
            Is.True);
    }
}
