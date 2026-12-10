// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Threading;
using GFramework.Analyzers.Configuration;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace GFramework.Analyzers.Size;

/// <summary>
///     Tracks true Roslyn symbol-level aggregate line and file counts across multi-file <see langword="partial" /> types
///     (<c>GF_Size_002</c>) using <c>.editorconfig</c> limits.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PartialTypeSizeAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } =
        [AnalyzerDiagnostics.PartialTypeExceedsLimit, AnalyzerDiagnostics.InvalidConfigurationOption];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(ValidateSyntaxTreeOptions);
        context.RegisterSymbolAction(AnalyzeNamedType, SymbolKind.NamedType);
    }

    private static void ValidateSyntaxTreeOptions(SyntaxTreeAnalysisContext context)
    {
        var tree = context.Tree;
        var options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(tree);
        if (GeneratedCodeHelper.IsGeneratedCode(tree, options, context.CancellationToken))
        {
            return;
        }

        // gframework_size.count_mode validation is owned by FileSizeAnalyzer to avoid duplicate GF_Config_001 reports.
        _ = AnalyzerOptionsReader.ReadOptionalLimit(
            options,
            AnalyzerOptionKeys.MaxPartialTypeLines,
            tree,
            context.ReportDiagnostic);
        _ = AnalyzerOptionsReader.ReadOptionalLimit(
            options,
            AnalyzerOptionKeys.MaxPartialFiles,
            tree,
            context.ReportDiagnostic);
    }

    private static void AnalyzeNamedType(SymbolAnalysisContext context)
    {
        if (context.Symbol is not INamedTypeSymbol namedType
            || namedType.DeclaringSyntaxReferences.Length < 2)
        {
            return;
        }

        var declarations = CollectNonGeneratedDeclarations(
            namedType.DeclaringSyntaxReferences,
            context.Options.AnalyzerConfigOptionsProvider,
            context.CancellationToken);
        var distinctTrees = CountDistinctTrees(declarations);
        if (declarations.Count < 2 || distinctTrees < 2)
        {
            return;
        }

        SortDeterministically(declarations, namedType.Name);
        var primaryTree = declarations[0].SyntaxTree;
        var primaryOptions = context.Options.AnalyzerConfigOptionsProvider.GetOptions(primaryTree);
        var maxLines = AnalyzerOptionsReader.ReadOptionalLimit(
            primaryOptions, AnalyzerOptionKeys.MaxPartialTypeLines, primaryTree, reportDiagnostic: null);
        var maxFiles = AnalyzerOptionsReader.ReadOptionalLimit(
            primaryOptions, AnalyzerOptionKeys.MaxPartialFiles, primaryTree, reportDiagnostic: null);
        var mode = AnalyzerOptionsReader.ReadLineCountMode(primaryOptions, primaryTree, reportDiagnostic: null);

        if (!maxLines.HasValue && !maxFiles.HasValue)
        {
            return;
        }

        var totalLines = CountTotalLines(declarations, mode, context.CancellationToken);
        var exceedsLines = maxLines.HasValue && totalLines > maxLines.Value;
        var exceedsFiles = maxFiles.HasValue && distinctTrees > maxFiles.Value;
        if (exceedsLines || exceedsFiles)
        {
            ReportExceedingLimit(
                context.ReportDiagnostic,
                namedType,
                declarations,
                distinctTrees,
                totalLines,
                mode,
                BuildLimitSummary(maxLines, maxFiles, exceedsLines, exceedsFiles));
        }
    }

    private static int CountTotalLines(
        List<TypeDeclarationSyntax> declarations,
        LineCountMode mode,
        CancellationToken cancellationToken)
    {
        var totalLines = 0;
        foreach (var declaration in declarations)
        {
            totalLines += SourceLineCounter.CountSpanLines(declaration, mode, cancellationToken);
        }

        return totalLines;
    }

    private static void ReportExceedingLimit(
        Action<Diagnostic> reportDiagnostic,
        INamedTypeSymbol namedType,
        List<TypeDeclarationSyntax> declarations,
        int distinctTrees,
        int totalLines,
        LineCountMode mode,
        string limitSummary)
    {
        reportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.PartialTypeExceedsLimit,
            GetTypeIdentifierLocation(declarations[0]),
            BuildAdditionalLocations(declarations),
            namedType.Name,
            distinctTrees,
            totalLines,
            SourceLineCounter.GetModeDisplayName(mode),
            limitSummary));
    }

    private static List<TypeDeclarationSyntax> CollectNonGeneratedDeclarations(
        ImmutableArray<SyntaxReference> references,
        AnalyzerConfigOptionsProvider optionsProvider,
        CancellationToken cancellationToken)
    {
        var result = new List<TypeDeclarationSyntax>(references.Length);
        foreach (var reference in references)
        {
            var tree = reference.SyntaxTree;
            var options = optionsProvider.GetOptions(tree);
            if (GeneratedCodeHelper.IsGeneratedCode(tree, options, cancellationToken))
            {
                continue;
            }

            if (reference.GetSyntax(cancellationToken) is TypeDeclarationSyntax typeDeclaration)
            {
                result.Add(typeDeclaration);
            }
        }

        return result;
    }

    private static int CountDistinctTrees(List<TypeDeclarationSyntax> declarations)
    {
        var trees = new HashSet<SyntaxTree>();
        foreach (var declaration in declarations)
        {
            trees.Add(declaration.SyntaxTree);
        }

        return trees.Count;
    }

    private static void SortDeterministically(List<TypeDeclarationSyntax> declarations, string typeName)
    {
        var preferredFileName = typeName + ".cs";
        declarations.Sort((left, right) =>
        {
            var leftPreferred = string.Equals(
                GeneratedCodeHelper.GetFileName(left.SyntaxTree.FilePath),
                preferredFileName,
                StringComparison.OrdinalIgnoreCase);
            var rightPreferred = string.Equals(
                GeneratedCodeHelper.GetFileName(right.SyntaxTree.FilePath),
                preferredFileName,
                StringComparison.OrdinalIgnoreCase);

            if (leftPreferred != rightPreferred)
            {
                return leftPreferred ? -1 : 1;
            }

            var leftPath = (left.SyntaxTree.FilePath ?? string.Empty).Replace('\\', '/');
            var rightPath = (right.SyntaxTree.FilePath ?? string.Empty).Replace('\\', '/');
            var pathOrder = string.Compare(leftPath, rightPath, StringComparison.Ordinal);
            return pathOrder != 0 ? pathOrder : left.SpanStart.CompareTo(right.SpanStart);
        });
    }

    private static Location GetTypeIdentifierLocation(TypeDeclarationSyntax declaration)
    {
        return declaration.Identifier.GetLocation();
    }

    private static ImmutableArray<Location> BuildAdditionalLocations(List<TypeDeclarationSyntax> declarations)
    {
        var builder = ImmutableArray.CreateBuilder<Location>(declarations.Count - 1);
        for (var i = 1; i < declarations.Count; i++)
        {
            builder.Add(GetTypeIdentifierLocation(declarations[i]));
        }

        return builder.MoveToImmutable();
    }

    private static string BuildLimitSummary(int? maxLines, int? maxFiles, bool exceedsLines, bool exceedsFiles)
    {
        if (exceedsLines && exceedsFiles)
        {
            return string.Concat(
                "max ",
                maxLines!.Value.ToString(CultureInfo.InvariantCulture),
                " lines, max ",
                maxFiles!.Value.ToString(CultureInfo.InvariantCulture),
                " files");
        }

        if (exceedsLines)
        {
            return string.Concat("max ", maxLines!.Value.ToString(CultureInfo.InvariantCulture), " lines");
        }

        return string.Concat("max ", maxFiles!.Value.ToString(CultureInfo.InvariantCulture), " files");
    }
}
