// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Godot;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GFramework.Analyzers.CodeFixes;

/// <summary>
///     Provides a Roslyn code fix for <c>GF_Godot_005</c> that replaces hardcoded localization key string literals
///     with the matching generated <c>LocalizationKeys</c> constant and adds a <see langword="using" /> directive for
///     the configured localization namespace when needed.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(GodotHardcodedLocalizationKeyCodeFixProvider))]
[Shared]
public sealed class GodotHardcodedLocalizationKeyCodeFixProvider : CodeFixProvider
{
    private const string DefaultLocalizationNamespace = "GFramework.Godot.Generated";
    private const string GeneratedTypeName = "LocalizationKeys";

    private static readonly char[] DotSeparator = ['.'];

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds
    {
        get;
    } = [AnalyzerDiagnosticIds.HardcodedLocalizationKey];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        var diagnostic = context.Diagnostics.FirstOrDefault();
        if (diagnostic is null
            || !TryGetDiagnosticTargets(diagnostic, out var localizationNamespace, out var memberAccess))
        {
            return;
        }

        var literal = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true)
            .AncestorsAndSelf()
            .OfType<LiteralExpressionSyntax>()
            .FirstOrDefault();
        if (literal is null || !literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                string.Concat("Replace with ", GeneratedTypeName, ".", memberAccess),
                cancellationToken => ReplaceLiteralAsync(
                    context.Document,
                    literal,
                    localizationNamespace,
                    memberAccess,
                    cancellationToken),
                equivalenceKey: nameof(GodotHardcodedLocalizationKeyCodeFixProvider)),
            diagnostic);
    }

    private static bool TryGetDiagnosticTargets(
        Diagnostic diagnostic,
        out string localizationNamespace,
        out string memberAccess)
    {
        if (!diagnostic.Properties.TryGetValue(
                GodotHardcodedLocalizationKeyAnalyzer.LocalizationMemberAccessPropertyKey,
                out var rawMemberAccess)
            || !IsValidQualifiedIdentifier(rawMemberAccess))
        {
            localizationNamespace = string.Empty;
            memberAccess = string.Empty;
            return false;
        }

        if (!diagnostic.Properties.TryGetValue(
                GodotHardcodedLocalizationKeyAnalyzer.LocalizationNamespacePropertyKey,
                out var rawNamespace)
            || string.IsNullOrWhiteSpace(rawNamespace))
        {
            rawNamespace = DefaultLocalizationNamespace;
        }

        if (!IsValidQualifiedIdentifier(rawNamespace))
        {
            localizationNamespace = string.Empty;
            memberAccess = string.Empty;
            return false;
        }

        localizationNamespace = rawNamespace!;
        memberAccess = rawMemberAccess!;
        return true;
    }

    private static bool IsValidQualifiedIdentifier(string? value)
    {
        if (value is null || string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var segments = value.Split(DotSeparator);
        if (segments.Length == 0)
        {
            return false;
        }

        foreach (var segment in segments)
        {
            if (!SyntaxFacts.IsValidIdentifier(segment))
            {
                return false;
            }
        }

        return true;
    }

    private static async Task<Document> ReplaceLiteralAsync(
        Document document,
        LiteralExpressionSyntax literal,
        string localizationNamespace,
        string memberAccess,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        var expectedMetadataName = string.Concat(localizationNamespace, ".", GeneratedTypeName);
        var resolution = GetNameResolutionKind(semanticModel, literal, expectedMetadataName);

        var needsUsing = resolution == NameResolutionKind.Unbound && root is CompilationUnitSyntax;
        var useGlobalQualification =
            resolution == NameResolutionKind.Shadowed || (resolution == NameResolutionKind.Unbound && !needsUsing);
        var expressionText = useGlobalQualification
            ? string.Concat("global::", expectedMetadataName, ".", memberAccess)
            : string.Concat(GeneratedTypeName, ".", memberAccess);

        var replacement = SyntaxFactory.ParseExpression(expressionText).WithTriviaFrom(literal);
        var updatedRoot = root.ReplaceNode(literal, replacement);

        if (needsUsing
            && updatedRoot is CompilationUnitSyntax compilationUnit
            && !HasUsingDirective(compilationUnit, localizationNamespace))
        {
            updatedRoot = AddUsingDirective(compilationUnit, localizationNamespace);
        }

        return document.WithSyntaxRoot(updatedRoot);
    }

    private static NameResolutionKind GetNameResolutionKind(
        SemanticModel? semanticModel,
        SyntaxNode targetNode,
        string expectedMetadataName)
    {
        if (semanticModel is null)
        {
            return NameResolutionKind.Shadowed;
        }

        var expectedType = semanticModel.Compilation.GetTypeByMetadataName(expectedMetadataName);
        if (expectedType is null)
        {
            return NameResolutionKind.Shadowed;
        }

        var symbols = semanticModel.LookupSymbols(targetNode.SpanStart, name: GeneratedTypeName);
        if (symbols.Length == 0)
        {
            return NameResolutionKind.Unbound;
        }

        if (symbols.Length == 1)
        {
            var resolved = symbols[0] is IAliasSymbol alias ? alias.Target : symbols[0];
            if (SymbolEqualityComparer.Default.Equals(resolved, expectedType))
            {
                return NameResolutionKind.Resolved;
            }
        }

        return NameResolutionKind.Shadowed;
    }

    private static bool HasUsingDirective(CompilationUnitSyntax compilationUnit, string targetNamespace)
    {
        foreach (var usingDirective in compilationUnit.Usings)
        {
            if (usingDirective.Alias is null
                && usingDirective.StaticKeyword.IsKind(SyntaxKind.None)
                && string.Equals(usingDirective.Name?.ToString(), targetNamespace, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static CompilationUnitSyntax AddUsingDirective(
        CompilationUnitSyntax compilationUnit,
        string targetNamespace)
    {
        var eol = DetectEndOfLine(compilationUnit);
        var newUsing = SyntaxFactory.UsingDirective(SyntaxFactory.ParseName(targetNamespace))
            .WithUsingKeyword(SyntaxFactory.Token(SyntaxKind.UsingKeyword).WithTrailingTrivia(SyntaxFactory.Space))
            .WithSemicolonToken(
                SyntaxFactory.Token(SyntaxKind.SemicolonToken).WithTrailingTrivia(SyntaxFactory.EndOfLine(eol)));

        if (compilationUnit.Usings.Count > 0)
        {
            var lastUsing = compilationUnit.Usings[compilationUnit.Usings.Count - 1];
            if (!HasTrailingEndOfLine(lastUsing))
            {
                var updatedLast = lastUsing.WithTrailingTrivia(
                    lastUsing.GetTrailingTrivia().Add(SyntaxFactory.EndOfLine(eol)));
                compilationUnit = compilationUnit.ReplaceNode(lastUsing, updatedLast);
            }

            return compilationUnit.AddUsings(newUsing);
        }

        if (compilationUnit.Members.Count > 0)
        {
            var firstMember = compilationUnit.Members[0];
            var leadingTrivia = firstMember.GetLeadingTrivia();
            var usingWithTrivia = newUsing
                .WithLeadingTrivia(leadingTrivia)
                .WithTrailingTrivia(SyntaxFactory.EndOfLine(eol), SyntaxFactory.EndOfLine(eol));
            return compilationUnit
                .ReplaceNode(firstMember, firstMember.WithoutLeadingTrivia())
                .AddUsings(usingWithTrivia);
        }

        return compilationUnit.AddUsings(newUsing);
    }

    private static string DetectEndOfLine(SyntaxNode root)
    {
        foreach (var trivia in root.DescendantTrivia())
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                return trivia.ToFullString();
            }
        }

        return "\n";
    }

    private static bool HasTrailingEndOfLine(SyntaxNode node)
    {
        foreach (var trivia in node.GetTrailingTrivia())
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                return true;
            }
        }

        return false;
    }

    private enum NameResolutionKind
    {
        Resolved,
        Unbound,
        Shadowed,
    }
}
