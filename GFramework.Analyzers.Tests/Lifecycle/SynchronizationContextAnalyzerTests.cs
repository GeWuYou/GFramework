// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Lifecycle;
using GFramework.Analyzers.Tests.Helpers;

namespace GFramework.Analyzers.Tests.Lifecycle;

/// <summary>
///     Verifies synchronization-context preservation checks (<c>GF_Life_003</c>).
/// </summary>
[TestFixture]
public sealed class SynchronizationContextAnalyzerTests
{
    /// <summary>
    ///     Verifies that <c>ConfigureAwait(false)</c> inside <c>Godot.Node</c>, <c>IAsyncArchitectureHost</c>,
    ///     and files configured with <c>gframework_arch.require_synchronization_context = true</c> reports
    ///     <c>GF_Life_003</c>.
    /// </summary>
    [Test]
    public async Task ConfigureAwaitFalseInHostBoundTypes_ReportsGFLife003()
    {
        const string nodeSource = """
            using System.Threading;
            using System.Threading.Tasks;
            using GFramework.Core.Abstractions.Architectures;
            using Godot;

            namespace Sample.Client;

            public sealed class HudNode : Node
            {
                public async Task RefreshAsync()
                {
                    await Task.Delay(1).ConfigureAwait(false);
                }
            }

            public sealed class HostBridge : IAsyncArchitectureHost
            {
                public async ValueTask StartHostAsync(CancellationToken cancellationToken)
                {
                    await Task.Delay(1, cancellationToken).ConfigureAwait(false);
                }
            }
            """;
        const string configuredSource = """
            using System.Threading.Tasks;

            namespace Sample.Client;

            public sealed class UiCoordinator
            {
                public async Task ShowAsync()
                {
                    await Task.Delay(1).ConfigureAwait(false);
                }
            }
            """;
        const string config = """
            root = true
            [game/ui/**.cs]
            gframework_arch.require_synchronization_context = true
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<SynchronizationContextAnalyzer>(
            [
                ("stubs/Godot.g.cs", GFrameworkTestStubs.GodotStubs),
                ("stubs/Framework.g.cs", GFrameworkTestStubs.ArchitectureAndDiStubs),
                ("game/HudNode.cs", nodeSource),
                ("game/ui/UiCoordinator.cs", configuredSource),
            ],
            config).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(3));
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.ConfigureAwaitFalseInHostContext, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies that <c>ConfigureAwait(true)</c>, plain non-Godot services, and files explicitly opted out
    ///     with <c>require_synchronization_context = false</c> pass cleanly.
    /// </summary>
    [Test]
    public async Task ConfigureAwaitTrueAndPlainCoreServices_ProduceZeroDiagnostics()
    {
        const string validSources = """
            using System.Threading.Tasks;
            using Godot;

            namespace Sample.Client;

            public sealed class SafeNode : Node
            {
                public async Task RefreshAsync()
                {
                    await Task.Delay(1).ConfigureAwait(true);
                }
            }

            public sealed class PureDomainService
            {
                public async Task ComputeAsync()
                {
                    await Task.Delay(1).ConfigureAwait(false);
                }
            }
            """;
        const string optOutNode = """
            using System.Threading.Tasks;
            using Godot;

            namespace Sample.Client;

            public sealed class BackgroundNode : Node
            {
                public async Task RunOffThreadAsync()
                {
                    await Task.Delay(1).ConfigureAwait(false);
                }
            }
            """;
        const string config = """
            root = true
            [game/BackgroundNode.cs]
            gframework_arch.require_synchronization_context = false
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<SynchronizationContextAnalyzer>(
            [
                ("stubs/Godot.g.cs", GFrameworkTestStubs.GodotStubs),
                ("game/Safe.cs", validSources),
                ("game/BackgroundNode.cs", optOutNode),
            ],
            config).ConfigureAwait(false);

        Assert.That(diagnostics, Is.Empty);
    }

    /// <summary>
    ///     Verifies that <c>ConfigureAwait(false)</c> inside <c>SceneBehaviorBase&lt;T&gt;</c> subclasses,
    ///     <c>IGodotUiLifecycle</c> implementations, and sealed <c>GodotUiView</c> reports <c>GF_Life_003</c>,
    ///     while explicit file opt-out suppresses it.
    /// </summary>
    [Test]
    public async Task ConfigureAwaitFalseInSceneBehaviorAndGodotUiWrappers_ReportsGFLife003UnlessOptedOut()
    {
        const string hostWrappersSource = """
            using System.Threading;
            using System.Threading.Tasks;
            using GFramework.Godot.Scene;
            using GFramework.Godot.UI;
            using Godot;

            namespace Sample.Client;

            public sealed class MenuSceneBehavior : SceneBehaviorBase<Node>
            {
                public async Task LoadAsync()
                {
                    await Task.Delay(1).ConfigureAwait(false);
                }
            }

            public sealed class CustomUiLifecycle : IGodotUiLifecycle
            {
                public async Task OpenAsync(CancellationToken cancellationToken = default)
                {
                    await Task.Delay(1, cancellationToken).ConfigureAwait(false);
                }

                public Task CloseAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            }
            """;
        const string optOutSource = """
            using System.Threading.Tasks;
            using GFramework.Godot.Scene;
            using Godot;

            namespace Sample.Client;

            public sealed class BackgroundSceneBehavior : SceneBehaviorBase<Node>
            {
                public async Task RunAsync()
                {
                    await Task.Delay(1).ConfigureAwait(false);
                }
            }
            """;
        const string config = """
            root = true
            [game/BackgroundSceneBehavior.cs]
            gframework_arch.require_synchronization_context = false
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<SynchronizationContextAnalyzer>(
            [
                ("stubs/Godot.g.cs", GFrameworkTestStubs.GodotStubs),
                ("game/HostWrappers.cs", hostWrappersSource),
                ("game/BackgroundSceneBehavior.cs", optOutSource),
            ],
            config).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(2));
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.ConfigureAwaitFalseInHostContext, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies direct analysis on the sealed <c>GodotUiView</c> class itself without invalid inheritance.
    /// </summary>
    [Test]
    public async Task ConfigureAwaitFalseInSealedGodotUiView_ReportsGFLife003()
    {
        const string sealedGodotUiViewSource = """
            using System.Threading.Tasks;

            namespace GFramework.Godot.UI;

            public sealed class GodotUiView
            {
                public async Task OpenAsync()
                {
                    await Task.Delay(1).ConfigureAwait(false);
                }
            }
            """;

        var sealedViewDiagnostics = await AnalyzerTestRunner.AnalyzeAsync<SynchronizationContextAnalyzer>(
            [
                ("GFramework.Godot/UI/GodotUiView.cs", sealedGodotUiViewSource),
            ]).ConfigureAwait(false);

        Assert.That(sealedViewDiagnostics.Length, Is.EqualTo(1));
        Assert.That(sealedViewDiagnostics[0].Id, Is.EqualTo(AnalyzerDiagnosticIds.ConfigureAwaitFalseInHostContext));
    }

    /// <summary>
    ///     Verifies that <c>ConfigureAwait(ConfigureAwaitOptions)</c> without <c>ContinueOnCapturedContext</c>
    ///     reports <c>GF_Life_003</c>, while preserving <c>ContinueOnCapturedContext</c> or offloading inside
    ///     <c>Task.Run</c> passes cleanly.
    /// </summary>
    [Test]
    public async Task ConfigureAwaitOptionsAndTaskRunLambda_ShouldFollowHostContextRules()
    {
        const string source = """
            using System.Threading.Tasks;
            using Godot;

            namespace Sample.Client;

            public sealed class OptionsNode : Node
            {
                public async Task BadNoneAsync()
                {
                    await Task.Delay(1).ConfigureAwait(ConfigureAwaitOptions.None);
                }

                public async Task BadSuppressThrowingAsync()
                {
                    await Task.Delay(1).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                }

                public async Task SafeCapturedAsync()
                {
                    await Task.Delay(1).ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext);
                    await Task.Delay(1).ConfigureAwait(
                        ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);
                }

                public async Task SafeBackgroundTaskRunAsync()
                {
                    await Task.Run(async () =>
                    {
                        await Task.Delay(1).ConfigureAwait(false);
                        await Task.Delay(1).ConfigureAwait(ConfigureAwaitOptions.None);
                    });
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<SynchronizationContextAnalyzer>(
            [
                ("stubs/Godot.g.cs", GFrameworkTestStubs.GodotStubs),
                ("game/OptionsNode.cs", source),
            ]).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(2));
        Assert.That(
            diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.ConfigureAwaitFalseInHostContext, StringComparison.Ordinal)),
            Is.True);
    }

    /// <summary>
    ///     Verifies that <c>TaskFactory.StartNew</c> is only exempted when an explicit
    ///     <c>TaskScheduler.Default</c> argument is supplied, while implicit-scheduler and
    ///     <c>TaskScheduler.FromCurrentSynchronizationContext()</c> dispatches still report <c>GF_Life_003</c>.
    /// </summary>
    [Test]
    public async Task TaskFactoryStartNew_ShouldOnlyExemptExplicitDefaultScheduler()
    {
        const string source = """
            using System.Threading;
            using System.Threading.Tasks;
            using Godot;

            namespace Sample.Client;

            public sealed class SchedulerNode : Node
            {
                public async Task UnsafeSyncContextSchedulerAsync()
                {
                    await Task.Factory.StartNew(
                        async () => await Task.Delay(1).ConfigureAwait(false),
                        CancellationToken.None,
                        TaskCreationOptions.None,
                        TaskScheduler.FromCurrentSynchronizationContext()).Unwrap();
                }

                public async Task UnsafeImplicitSchedulerAsync()
                {
                    await Task.Factory.StartNew(
                        async () => await Task.Delay(1).ConfigureAwait(false)).Unwrap();
                }

                public async Task SafeExplicitDefaultSchedulerAsync()
                {
                    await Task.Factory.StartNew(
                        async () => await Task.Delay(1).ConfigureAwait(false),
                        CancellationToken.None,
                        TaskCreationOptions.None,
                        TaskScheduler.Default).Unwrap();
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<SynchronizationContextAnalyzer>(
            [
                ("stubs/Godot.g.cs", GFrameworkTestStubs.GodotStubs),
                ("game/SchedulerNode.cs", source),
            ]).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(2));
        Assert.That(
            diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.ConfigureAwaitFalseInHostContext, StringComparison.Ordinal)),
            Is.True);
    }
}
