// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using GFramework.Analyzers.Architecture;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Tests.Helpers;

namespace GFramework.Analyzers.Tests.Architecture;

/// <summary>
///     Verifies composition-root discipline enforcement (<c>GF_Arch_002</c>).
/// </summary>
[TestFixture]
public sealed class CompositionRootAnalyzerTests
{
    /// <summary>
    ///     Verifies that business classes accessing <c>IArchitecture.Services</c> or injecting
    ///     <c>IServiceProvider</c> / <c>IServiceScopeFactory</c> are flagged with <c>GF_Arch_002</c>.
    /// </summary>
    [Test]
    public async Task BusinessTypeUsingContainerOrArchitectureServices_ReportsGFArch002()
    {
        const string source = """
            using System;
            using GFramework.Core.Abstractions.Architectures;
            using Microsoft.Extensions.DependencyInjection;

            namespace Sample.Gameplay;

            public sealed class BadService
            {
                private readonly IServiceProvider _provider;

                public BadService(IServiceProvider provider, IServiceScopeFactory scopes)
                {
                    _provider = provider;
                    _ = scopes.CreateScope();
                }

                public string Resolve(IArchitecture architecture)
                {
                    return architecture.Services.GetRequiredService<string>();
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<CompositionRootAnalyzer>(
            [
                ("stubs/Framework.g.cs", GFrameworkTestStubs.ArchitectureAndDiStubs),
                ("src/BadService.cs", source),
            ]).ConfigureAwait(false);

        Assert.That(diagnostics, Is.Not.Empty);
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.ServiceLocatorOutsideCompositionRoot, StringComparison.Ordinal)), Is.True);
        Assert.That(diagnostics.Any(d => d.GetMessage().Contains("IArchitecture.Services", StringComparison.Ordinal)), Is.True);
        Assert.That(diagnostics.Any(d => d.GetMessage().Contains("IServiceProvider", StringComparison.Ordinal)), Is.True);
        Assert.That(diagnostics.Any(d => d.GetMessage().Contains("IServiceScopeFactory", StringComparison.Ordinal)), Is.True);
    }

    private const string LegitimateCompositionSources = """
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        using GFramework.Core.Abstractions.Architectures;
        using GFramework.Core.Architectures;
        using Microsoft.Extensions.DependencyInjection;

        namespace Sample.App;

        public sealed class GameArchitecture : Architecture, IAsyncArchitectureHost
        {
            public ValueTask StartHostAsync(CancellationToken cancellationToken)
            {
                _ = Services.GetRequiredService<string>();
                return ValueTask.CompletedTask;
            }
        }

        public sealed class FeatureModule : IArchitectureModule
        {
            public void ConfigureServices(IServiceCollection services)
            {
                _ = services;
            }
        }

        public static class FeatureServiceCollectionExtensions
        {
            public static IServiceCollection AddFeature(this IServiceCollection services)
            {
                return services;
            }
        }

        public sealed class GameRoot
        {
            private readonly IArchitecture _architecture;

            public GameRoot(IArchitecture architecture)
            {
                _architecture = architecture;
            }

            public async Task BootAsync()
            {
                await _architecture.InitializeAsync().ConfigureAwait(false);
                await _architecture.WaitUntilReadyAsync().ConfigureAwait(false);
                await _architecture.DisposeAsync().ConfigureAwait(false);
            }
        }
        """;

    /// <summary>
    ///     Verifies that <c>Architecture</c> subclasses, <c>IArchitectureModule</c>, <c>IAsyncArchitectureHost</c>,
    ///     <c>IServiceCollection</c> extension methods, host lifecycle holders (<c>GameRoot</c>), and files marked
    ///     <c>gframework_arch.composition_root = true</c> produce zero false positives.
    /// </summary>
    [Test]
    public async Task LegitimateCompositionRootsAndLifecycleHost_ProduceZeroDiagnostics()
    {
        const string testFixture = """
            using System;
            using Microsoft.Extensions.DependencyInjection;

            namespace Sample.Tests;

            public sealed class WiringTests
            {
                public void Resolve(IServiceProvider provider)
                {
                    _ = provider.GetRequiredService<string>();
                }
            }
            """;
        const string config = """
            root = true
            [tests/**.cs]
            gframework_arch.composition_root = true
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<CompositionRootAnalyzer>(
            [
                ("stubs/Framework.g.cs", GFrameworkTestStubs.ArchitectureAndDiStubs),
                ("game/app/Composition.cs", LegitimateCompositionSources),
                ("tests/WiringTests.cs", testFixture),
            ],
            config).ConfigureAwait(false);

        Assert.That(diagnostics, Is.Empty);
    }
}
