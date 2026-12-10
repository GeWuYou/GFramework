// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Immutable;
using GFramework.Analyzers.Configuration;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Analyzers.Size;

/// <summary>
///     Enforces per-file line count ceilings (<c>GF_Size_001</c>) and rejects mechanical numbered split filenames
///     (<c>GF_Size_003</c>) using <c>.editorconfig</c> layer settings.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class FileSizeAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } =
        [
            AnalyzerDiagnostics.FileExceedsMaxLines,
            AnalyzerDiagnostics.MechanicalSplitFileName,
            AnalyzerDiagnostics.InvalidConfigurationOption,
        ];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(AnalyzeSyntaxTree);
    }

    /// <summary>
    ///     Determines whether a C# file name uses a mechanical numbered split suffix such as
    ///     <c>Foo.Part1.cs</c> or <c>Foo_part2.cs</c>.
    /// </summary>
    /// <param name="fileName">The file name without directory segments.</param>
    /// <returns><see langword="true" /> when the file name ends with a mechanical numbered split suffix.</returns>
    internal static bool IsMechanicalSplitFileName(string fileName)
    {
        if (!fileName.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var stemLength = fileName.Length - 3;
        var digitStart = stemLength;
        while (digitStart > 0 && IsAsciiDigit(fileName[digitStart - 1]))
        {
            digitStart--;
        }

        // At least one trailing digit and a preceding ".part" or "_part" prefix are required.
        if (digitStart == stemLength || digitStart < 6)
        {
            return false;
        }

        var prefixStart = digitStart - 5;
        var separator = fileName[prefixStart];
        if (separator != '.' && separator != '_')
        {
            return false;
        }

        return string.Compare(fileName, prefixStart + 1, "part", 0, 4, StringComparison.OrdinalIgnoreCase) == 0;
    }

    private static void AnalyzeSyntaxTree(SyntaxTreeAnalysisContext context)
    {
        var tree = context.Tree;
        var options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(tree);
        if (GeneratedCodeHelper.IsGeneratedCode(tree, options, context.CancellationToken))
        {
            return;
        }

        var fileName = GeneratedCodeHelper.GetFileName(tree.FilePath);
        var forbidNumberedSplits = AnalyzerOptionsReader.ReadBoolean(
            options,
            AnalyzerOptionKeys.ForbidNumberedSplitNames,
            defaultValue: true,
            tree,
            context.ReportDiagnostic);

        if (forbidNumberedSplits && IsMechanicalSplitFileName(fileName))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                AnalyzerDiagnostics.MechanicalSplitFileName,
                GetFileStartLocation(tree),
                fileName));
        }

        var maxLines = AnalyzerOptionsReader.ReadOptionalLimit(
            options,
            AnalyzerOptionKeys.MaxFileLines,
            tree,
            context.ReportDiagnostic);
        var mode = AnalyzerOptionsReader.ReadLineCountMode(options, tree, context.ReportDiagnostic);

        if (!maxLines.HasValue)
        {
            return;
        }

        if (!tree.TryGetText(out var text))
        {
            text = tree.GetText(context.CancellationToken);
        }

        var lineCount = SourceLineCounter.CountLines(text, mode);
        if (lineCount > maxLines.Value)
        {
            var displayName = string.IsNullOrEmpty(fileName) ? "<unknown>" : fileName;
            context.ReportDiagnostic(Diagnostic.Create(
                AnalyzerDiagnostics.FileExceedsMaxLines,
                GetFileStartLocation(tree),
                displayName,
                lineCount,
                SourceLineCounter.GetModeDisplayName(mode),
                maxLines.Value));
        }
    }

    private static Location GetFileStartLocation(SyntaxTree tree)
    {
        return Location.Create(tree, TextSpan.FromBounds(0, 0));
    }

    private static bool IsAsciiDigit(char ch)
    {
        return ch >= '0' && ch <= '9';
    }
}
