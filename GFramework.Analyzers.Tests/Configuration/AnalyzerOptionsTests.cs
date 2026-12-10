// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Linq;
using GFramework.Analyzers.Architecture;
using GFramework.Analyzers.Diagnostics;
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
}
