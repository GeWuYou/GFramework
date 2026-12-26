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
///     Provides a Roslyn code fix for <c>GF_Godot_002</c> that replaces hardcoded Godot input action string
///     literals with the matching generated <c>InputActions</c> constant.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(GodotHardcodedInputActionCodeFixProvider))]
[Shared]
public sealed class GodotHardcodedInputActionCodeFixProvider : CodeFixProvider
{
    private const string GeneratedNamespace = "GFramework.Godot.Generated";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds
    {
        get;
    } = [AnalyzerDiagnosticIds.HardcodedInputAction];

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
            || !diagnostic.Properties.TryGetValue(
                GodotHardcodedInputActionAnalyzer.ActionFieldNamePropertyKey,
                out var fieldName)
            || string.IsNullOrWhiteSpace(fieldName)
            || !SyntaxFacts.IsValidIdentifier(fieldName!))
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

        var constantName = fieldName!;
        context.RegisterCodeFix(
            CodeAction.Create(
                string.Concat("Replace with InputActions.", constantName),
                cancellationToken => ReplaceLiteralAsync(context.Document, literal, constantName, cancellationToken),
                equivalenceKey: nameof(GodotHardcodedInputActionCodeFixProvider)),
            diagnostic);
    }

    private static async Task<Document> ReplaceLiteralAsync(
        Document document,
        LiteralExpressionSyntax literal,
        string fieldName,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var expressionText = IsGeneratedNamespaceInScope(root, literal)
            ? string.Concat("InputActions.", fieldName)
            : string.Concat("global::", GeneratedNamespace, ".InputActions.", fieldName);
        var replacement = SyntaxFactory.ParseExpression(expressionText).WithTriviaFrom(literal);

        return document.WithSyntaxRoot(root.ReplaceNode(literal, replacement));
    }

    private static bool IsGeneratedNamespaceInScope(SyntaxNode root, SyntaxNode targetNode)
    {
        if (root is CompilationUnitSyntax compilationUnit
            && HasNamespaceImport(compilationUnit.Usings))
        {
            return true;
        }

        foreach (var namespaceDecl in targetNode.Ancestors().OfType<BaseNamespaceDeclarationSyntax>())
        {
            if (string.Equals(namespaceDecl.Name.ToString(), GeneratedNamespace, StringComparison.Ordinal)
                || HasNamespaceImport(namespaceDecl.Usings))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasNamespaceImport(SyntaxList<UsingDirectiveSyntax> usings)
    {
        foreach (var directive in usings)
        {
            if (directive.Alias is null
                && !directive.StaticKeyword.IsKind(SyntaxKind.StaticKeyword)
                && directive.Name is not null
                && string.Equals(directive.Name.ToString(), GeneratedNamespace, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
