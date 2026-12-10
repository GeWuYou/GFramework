// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Lifecycle;
using GFramework.Analyzers.Tests.Helpers;

namespace GFramework.Analyzers.Tests.Lifecycle;

/// <summary>
///     Verifies resource lease capture enforcement (<c>GF_Life_001</c>).
/// </summary>
[TestFixture]
public sealed class ResourceLeaseAnalyzerTests
{
    /// <summary>
    ///     Verifies that discarded <c>Acquire</c>, <c>await AcquireAsync</c>, <c>ConfigureAwait</c>-wrapped
    ///     <c>AcquireAsync</c>, <c>Retain</c>, and inline <c>.Resource</c> dereferences report <c>GF_Life_001</c>.
    /// </summary>
    [Test]
    public async Task UncapturedOrInlineDereferencedResourceLeases_ReportGFLife001()
    {
        const string source = """
            using System.Threading.Tasks;
            using GFramework.Core.Abstractions.Resource;

            namespace Sample.Client;

            public sealed class AssetConsumer
            {
                public async Task LoadBadAsync(IResourceManager resources, IResourceHandle<string> existing)
                {
                    resources.Acquire<string>("a");
                    await resources.AcquireAsync<string>("b");
                    await resources.AcquireAsync<string>("c").ConfigureAwait(true);
                    existing.Retain();
                    var leakedSync = resources.Acquire<string>("d").Resource;
                    var leakedAsync = (await resources.AcquireAsync<string>("e")).Resource;
                    _ = leakedSync + leakedAsync;
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<ResourceLeaseAnalyzer>(
            [
                ("stubs/Lifecycle.g.cs", GFrameworkTestStubs.LifecycleStubs),
                ("game/AssetConsumer.cs", source),
            ]).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(6));
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.UncapturedResourceLease, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies that explicit discards (<c>_ = ...</c>) and null-conditional calls (<c>?.</c>) on resource lease
    ///     acquisitions and inline <c>?.Resource</c> dereferences report <c>GF_Life_001</c>.
    /// </summary>
    [Test]
    public async Task ExplicitDiscardsAndNullConditionalLeases_ReportGFLife001()
    {
        const string source = """
            using System.Threading.Tasks;
            using GFramework.Core.Abstractions.Resource;

            namespace Sample.Client;

            public sealed class AssetConsumer
            {
                public async Task LoadBadOptionalAndDiscardAsync(
                    IResourceManager resources,
                    IResourceManager? optionalResources,
                    IResourceHandle<string> existing,
                    IResourceHandle<string>? optionalExisting)
                {
                    _ = resources.Acquire<string>("a");
                    _ = await resources.AcquireAsync<string>("b");
                    _ = await resources.AcquireAsync<string>("c").ConfigureAwait(true);
                    _ = existing.Retain();
                    optionalResources?.Acquire<string>("d");
                    _ = optionalResources?.Acquire<string>("e");
                    optionalExisting?.Retain();
                    var leakedOpt = optionalResources?.Acquire<string>("f")?.Resource;
                    var leakedCond = resources.Acquire<string>("g")?.Resource;
                    _ = leakedOpt + leakedCond;
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<ResourceLeaseAnalyzer>(
            [
                ("stubs/Lifecycle.g.cs", GFrameworkTestStubs.LifecycleStubs),
                ("game/AssetConsumer.cs", source),
            ]).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(9));
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.UncapturedResourceLease, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies that captured, returned, and <see langword="using"/>-scoped resource handles produce zero diagnostics.
    /// </summary>
    [Test]
    public async Task CapturedResourceLeases_ProduceZeroDiagnostics()
    {
        const string source = """
            using System.Threading.Tasks;
            using GFramework.Core.Abstractions.Resource;

            namespace Sample.Client;

            public sealed class AssetConsumer
            {
                private IResourceHandle<string>? _retained;

                public async Task<IResourceHandle<string>> LoadGoodAsync(
                    IResourceManager resources,
                    IResourceManager? optionalResources)
                {
                    using var syncHandle = resources.Acquire<string>("a");
                    var value = syncHandle.Resource;
                    using var optionalHandle = optionalResources?.Acquire<string>("opt");
                    var optionalValue = optionalHandle?.Resource;
                    using var asyncHandle = await resources.AcquireAsync<string>("b").ConfigureAwait(true);
                    _retained = asyncHandle.Retain();
                    _ = value + optionalValue;
                    return resources.Acquire<string>("c");
                }
            }
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<ResourceLeaseAnalyzer>(
            [
                ("stubs/Lifecycle.g.cs", GFrameworkTestStubs.LifecycleStubs),
                ("game/AssetConsumer.cs", source),
            ]).ConfigureAwait(false);

        Assert.That(diagnostics, Is.Empty);
    }
}
