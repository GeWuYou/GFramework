// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace GFramework.Analyzers.Size;

/// <summary>Checks opt-in type inventories against the current assembly, including removed types.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PartialFileBaselineAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [AnalyzerDiagnostics.PartialFileBaseline];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationAction(Analyze);
    }

    /// <summary>Resolve paths relative to the manifest without depending on the compiler's working directory.</summary>
    private static void Analyze(CompilationAnalysisContext context)
    {
        foreach (var file in context.Options.AdditionalFiles)
        {
            var path = file.Path.Replace('\\', '/');
            if (!string.Equals(GeneratedCodeHelper.GetFileName(path), "GFramework.Partials.txt", StringComparison.Ordinal))
                continue;

            var root = path.Substring(0, path.LastIndexOf('/') + 1);
            var text = file.GetText(context.CancellationToken);
            var entries = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            if (text != null)
            {
                foreach (var line in text.Lines)
                {
                    context.CancellationToken.ThrowIfCancellationRequested();
                    var value = line.ToString().Trim();
                    if (value.Length == 0 || value[0] == '#')
                        continue;

                    var parts = value.Replace('\\', '/').Split('|');
                    if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) ||
                        parts[1].Contains(":") || parts[1].Split('/').Any(p =>
                            string.IsNullOrWhiteSpace(p) || p is "." or ".."))
                    {
                        Report(context, $"invalid entry in {path} at line {(line.LineNumber + 1).ToString(CultureInfo.InvariantCulture)}");
                        continue;
                    }

                    if (!entries.TryGetValue(parts[0], out var paths))
                        entries.Add(parts[0], paths = new HashSet<string>(StringComparer.Ordinal));

                    if (!paths.Add(root + parts[1]))
                        Report(context, $"duplicate entry in {path} at line {(line.LineNumber + 1).ToString(CultureInfo.InvariantCulture)}");
                }
            }

            if (entries.Count == 0)
                Report(context, $"empty or unreadable inventory {path}");

            var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();
            foreach (var entry in entries)
                Compare(context, entry.Key, entry.Value, generatedTreeCache);
        }
    }

    /// <summary>Both additions and removals require review so deleted files never leave spare capacity.</summary>
    private static void Compare(
        CompilationAnalysisContext context,
        string name,
        HashSet<string> expected,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        var type = context.Compilation.Assembly.GetTypeByMetadataName(name);
        var actual = new HashSet<string>(StringComparer.Ordinal);
        if (type != null)
        {
            foreach (var reference in type.DeclaringSyntaxReferences)
            {
                var tree = reference.SyntaxTree;
                if (!GeneratedCodeHelper.IsGeneratedCode(
                        tree,
                        context.Options.AnalyzerConfigOptionsProvider,
                        generatedTreeCache,
                        context.CancellationToken))
                {
                    actual.Add(tree.FilePath.Replace('\\', '/'));
                }
            }
        }

        foreach (var path in actual.Except(expected, StringComparer.Ordinal).OrderBy(p => p, StringComparer.Ordinal))
            Report(context, $"{name} has an unlisted declaration in {path}");

        foreach (var path in expected.Except(actual, StringComparer.Ordinal).OrderBy(p => p, StringComparer.Ordinal))
            Report(context, $"{name} no longer has a declaration in {path}");
    }

    /// <summary>Inventory failures may have no corresponding source location.</summary>
    private static void Report(CompilationAnalysisContext context, string message) =>
        context.ReportDiagnostic(Diagnostic.Create(AnalyzerDiagnostics.PartialFileBaseline, Location.None, message));
}
