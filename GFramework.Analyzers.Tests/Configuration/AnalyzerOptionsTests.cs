// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using GFramework.Analyzers.Architecture;
using GFramework.Analyzers.Determinism;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Godot;
using GFramework.Analyzers.Lifecycle;
using GFramework.Analyzers.Reflection;
using GFramework.Analyzers.Size;
using GFramework.Analyzers.Tests.Helpers;

namespace GFramework.Analyzers.Tests.Configuration;

/// <summary>
///     Verifies that malformed <c>.editorconfig</c> option values emit <c>GF_Config_001</c> instead of failing
///     silently or throwing.
/// </summary>
[TestFixture]
public sealed class AnalyzerOptionsTests
{
    /// <summary>
    ///     Verifies invalid size option values trigger <c>GF_Config_001</c>.
    /// </summary>
    [Test]
    public async Task InvalidSizeOptions_ReportGFConfig001()
    {
        const string config = """
            root = true
            [src/**.cs]
            gframework_size.max_file_lines = -10
            gframework_size.count_mode = logical
            gframework_size.forbid_numbered_split_names = maybe
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<FileSizeAnalyzer>(
            [("src/Sample.cs", "namespace Demo; public class Sample { }\n")],
            config).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(3));
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.InvalidConfigurationOption, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies malformed namespace patterns in <c>gframework_arch.forbidden_namespaces</c> report
    ///     <c>GF_Config_001</c> once per syntax tree.
    /// </summary>
    [Test]
    public async Task InvalidNamespacePattern_ReportsGFConfig001OncePerTree()
    {
        const string config = """
            root = true
            [src/**.cs]
            gframework_arch.forbidden_namespaces = Godot..Broken, Valid.Namespace
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<LayerDependencyAnalyzer>(
            [("src/Sample.cs", "using System;\nnamespace Demo; public class Sample { public string Name => string.Empty; }\n")],
            config).ConfigureAwait(false);

        Assert.That(diagnostics.Select(d => d.Id), Is.EqualTo([AnalyzerDiagnosticIds.InvalidConfigurationOption]));
        Assert.That(diagnostics[0].GetMessage(), Does.Contain("Godot..Broken"));
    }

    /// <summary>
    ///     Verifies invalid <c>gframework_arch.require_synchronization_context</c> values report <c>GF_Config_001</c>
    ///     even when the file contains no <c>ConfigureAwait(false)</c> call.
    /// </summary>
    [Test]
    public async Task InvalidSyncContextOption_WithoutConfigureAwaitFalse_ReportsGFConfig001()
    {
        const string source = """
            using System.Threading.Tasks;

            namespace Demo;

            public sealed class PlainService
            {
                public async Task RunAsync()
                {
                    await Task.Delay(1);
                }
            }
            """;
        const string config = """
            root = true
            [src/**.cs]
            gframework_arch.require_synchronization_context = tru
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<SynchronizationContextAnalyzer>(
            [("src/PlainService.cs", source)],
            config).ConfigureAwait(false);

        Assert.That(diagnostics.Select(d => d.Id), Is.EqualTo([AnalyzerDiagnosticIds.InvalidConfigurationOption]));
        Assert.That(diagnostics[0].GetMessage(), Does.Contain("gframework_arch.require_synchronization_context"));
    }

    /// <summary>
    ///     Verifies invalid partial-type size options report <c>GF_Config_001</c> even in files without multi-file
    ///     <see langword="partial" /> types.
    /// </summary>
    [Test]
    public async Task InvalidPartialSizeOptions_WithoutPartialType_ReportGFConfig001()
    {
        const string config = """
            root = true
            [src/**.cs]
            gframework_size.max_partial_type_lines = bad
            gframework_size.max_partial_files = -1
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<PartialTypeSizeAnalyzer>(
            [("src/Plain.cs", "namespace Demo; public sealed class Plain { }\n")],
            config).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(2));
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.InvalidConfigurationOption, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies invalid composition-root options report <c>GF_Config_001</c> even in plain files without
    ///     framework references or DI member accesses.
    /// </summary>
    [Test]
    public async Task InvalidCompositionRootOptions_InPlainFile_ReportGFConfig001()
    {
        const string config = """
            root = true
            [src/**.cs]
            gframework_arch.composition_root = tru
            gframework_arch.enforce_composition_root = maybe
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<CompositionRootAnalyzer>(
            [("src/Plain.cs", "namespace Demo; public sealed class Plain { }\n")],
            config).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(2));
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.InvalidConfigurationOption, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies invalid namespace patterns report <c>GF_Config_001</c> even in an empty class file with no
    ///     <see langword="using" /> directives or member signatures.
    /// </summary>
    [Test]
    public async Task InvalidNamespacePattern_InEmptyClassWithoutUsings_ReportsGFConfig001()
    {
        const string config = """
            root = true
            [src/**.cs]
            gframework_arch.forbidden_namespaces = Godot..Broken
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<LayerDependencyAnalyzer>(
            [("src/Empty.cs", "namespace Demo; public sealed class Empty { }\n")],
            config).ConfigureAwait(false);

        Assert.That(diagnostics.Select(d => d.Id), Is.EqualTo([AnalyzerDiagnosticIds.InvalidConfigurationOption]));
        Assert.That(diagnostics[0].GetMessage(), Does.Contain("Godot..Broken"));
    }

    /// <summary>
    ///     Verifies invalid <c>gframework_reflection.*</c> options report <c>GF_Config_001</c> once per option per
    ///     syntax tree even in a plain file without reflection calls.
    /// </summary>
    [Test]
    public async Task InvalidReflectionOptions_InPlainFile_ReportGFConfig001()
    {
        const string config = """
            root = true
            [src/**.cs]
            gframework_reflection.forbid_reflection = yes
            gframework_reflection.allow_embedded_resources = maybe
            gframework_reflection.forbid_reflection_json = 1
            gframework_reflection.forbid_dynamic = nah
            """;

        var diagnostics = await AnalyzerTestRunner.AnalyzeAsync<ReflectionUsageAnalyzer>(
            [("src/Plain.cs", "namespace Demo; public sealed class Plain { }\n")],
            config).ConfigureAwait(false);

        Assert.That(diagnostics.Length, Is.EqualTo(4));
        Assert.That(diagnostics.All(d => string.Equals(d.Id, AnalyzerDiagnosticIds.InvalidConfigurationOption, StringComparison.Ordinal)), Is.True);
    }

    /// <summary>
    ///     Verifies invalid <c>gframework_determinism_include_namespaces</c>,
    ///     <c>gframework_determinism_exclude_namespaces</c>, and <c>gframework_hotpath_check_input_methods</c>
    ///     values report <c>GF_Config_001</c>.
    /// </summary>
    [Test]
    public async Task InvalidDeterminismAndHotPathOptions_ReportGFConfig001()
    {
        const string detConfig = """
            root = true
            [src/**.cs]
            gframework_determinism_include_namespaces = *.Core..Bad
            gframework_determinism_exclude_namespaces = Invalid$Ns
            """;

        const string hotPathConfig = """
            root = true
            [src/**.cs]
            gframework_hotpath_check_input_methods = maybe
            """;

        var detDiagnostics = await AnalyzerTestRunner.AnalyzeAsync<DeterminismAnalyzer>(
            [("src/Plain.cs", "namespace Demo; public sealed class Plain { }\n")],
            detConfig).ConfigureAwait(false);

        var hotPathDiagnostics = await AnalyzerTestRunner.AnalyzeAsync<GodotProcessAllocationAnalyzer>(
            [("src/Plain.cs", "namespace Demo; public sealed class Plain { }\n")],
            hotPathConfig).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(detDiagnostics, Has.Length.EqualTo(2));
            Assert.That(detDiagnostics.Select(static d => d.Id), Has.All.EqualTo(AnalyzerDiagnosticIds.InvalidConfigurationOption));
            Assert.That(hotPathDiagnostics, Has.Length.EqualTo(1));
            Assert.That(hotPathDiagnostics[0].Id, Is.EqualTo(AnalyzerDiagnosticIds.InvalidConfigurationOption));
            Assert.That(hotPathDiagnostics[0].GetMessage(), Does.Contain("gframework_hotpath_check_input_methods"));
        });
    }
}
