// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GFramework.Analyzers.CodeFixes;

/// <summary>
///     Provides a Roslyn code fix for <c>GF_Common_Class_001</c> that adds the <see langword="partial" /> modifier to
///     source-generator target type declarations.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(AddPartialModifierCodeFixProvider))]
[Shared]
public sealed class AddPartialModifierCodeFixProvider : CodeFixProvider
{
    /// <summary>
    ///     Diagnostic identifier emitted by <c>GFramework.SourceGenerators.Common</c> when a target type is not partial.
    /// </summary>
    public const string ClassMustBePartialDiagnosticId = "GF_Common_Class_001";

    private const string Title = "Add 'partial' modifier";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds
    {
        get;
    } = [ClassMustBePartialDiagnosticId];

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
        if (diagnostic is null)
        {
            return;
        }

        var token = root.FindToken(diagnostic.Location.SourceSpan.Start);
        var typeDeclaration = token.Parent?
            .AncestorsAndSelf()
            .OfType<TypeDeclarationSyntax>()
            .FirstOrDefault();
        if (typeDeclaration is null)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Title,
                cancellationToken => AddPartialModifiersAsync(context.Document, typeDeclaration, cancellationToken),
                equivalenceKey: nameof(AddPartialModifierCodeFixProvider)),
            diagnostic);
    }

    private static async Task<Solution> AddPartialModifiersAsync(
        Document document,
        TypeDeclarationSyntax primaryDeclaration,
        CancellationToken cancellationToken)
    {
        var solution = document.Project.Solution;
        var targetsByDocument = await CollectNonPartialDeclarationsAsync(
            document,
            solution,
            primaryDeclaration,
            cancellationToken).ConfigureAwait(false);
        if (targetsByDocument.Count == 0)
        {
            return solution;
        }

        var updatedSolution = solution;
        foreach (var entry in targetsByDocument)
        {
            var targetDocument = updatedSolution.GetDocument(entry.Key);
            if (targetDocument is null)
            {
                continue;
            }

            var root = await targetDocument.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            if (root is null)
            {
                continue;
            }

            var updatedRoot = root.ReplaceNodes(
                entry.Value,
                static (_, rewritten) => InsertPartialModifier(rewritten));
            updatedSolution = updatedSolution.WithDocumentSyntaxRoot(entry.Key, updatedRoot);
        }

        return updatedSolution;
    }

    private static async Task<Dictionary<DocumentId, HashSet<TypeDeclarationSyntax>>> CollectNonPartialDeclarationsAsync(
        Document document,
        Solution solution,
        TypeDeclarationSyntax primaryDeclaration,
        CancellationToken cancellationToken)
    {
        var targetsByDocument = new Dictionary<DocumentId, HashSet<TypeDeclarationSyntax>>();

        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        var symbol = semanticModel?.GetDeclaredSymbol(primaryDeclaration, cancellationToken);
        if (symbol is not null)
        {
            foreach (var syntaxRef in symbol.DeclaringSyntaxReferences)
            {
                var targetDocument = solution.GetDocument(syntaxRef.SyntaxTree);
                if (targetDocument is null)
                {
                    continue;
                }

                if (await syntaxRef.GetSyntaxAsync(cancellationToken).ConfigureAwait(false) is TypeDeclarationSyntax declaration
                    && !HasPartialModifier(declaration))
                {
                    AddTarget(targetsByDocument, targetDocument.Id, declaration);
                }
            }
        }

        if (!HasPartialModifier(primaryDeclaration))
        {
            AddTarget(targetsByDocument, document.Id, primaryDeclaration);
        }

        return targetsByDocument;
    }

    private static void AddTarget(
        Dictionary<DocumentId, HashSet<TypeDeclarationSyntax>> targetsByDocument,
        DocumentId documentId,
        TypeDeclarationSyntax declaration)
    {
        if (!targetsByDocument.TryGetValue(documentId, out var declarations))
        {
            declarations = [];
            targetsByDocument[documentId] = declarations;
        }

        declarations.Add(declaration);
    }

    private static bool HasPartialModifier(TypeDeclarationSyntax declaration)
    {
        foreach (var modifier in declaration.Modifiers)
        {
            if (modifier.IsKind(SyntaxKind.PartialKeyword))
            {
                return true;
            }
        }

        return false;
    }

    private static TypeDeclarationSyntax InsertPartialModifier(TypeDeclarationSyntax declaration)
    {
        if (HasPartialModifier(declaration))
        {
            return declaration;
        }

        if (declaration.Modifiers.Count == 0)
        {
            var leadingTrivia = declaration.Keyword.LeadingTrivia;
            var partialToken = SyntaxFactory.Token(SyntaxKind.PartialKeyword)
                .WithLeadingTrivia(leadingTrivia)
                .WithTrailingTrivia(SyntaxFactory.Space);
            var withoutKeywordLeadingTrivia = declaration.ReplaceToken(
                declaration.Keyword,
                declaration.Keyword.WithLeadingTrivia(SyntaxTriviaList.Empty));
            return (TypeDeclarationSyntax)withoutKeywordLeadingTrivia.WithModifiers(SyntaxFactory.TokenList(partialToken));
        }

        var modifiers = declaration.Modifiers;
        var lastModifier = modifiers[modifiers.Count - 1];
        if (!lastModifier.HasTrailingTrivia)
        {
            modifiers = modifiers.Replace(lastModifier, lastModifier.WithTrailingTrivia(SyntaxFactory.Space));
        }

        var partial = SyntaxFactory.Token(SyntaxKind.PartialKeyword)
            .WithTrailingTrivia(SyntaxFactory.Space);
        return (TypeDeclarationSyntax)declaration.WithModifiers(modifiers.Add(partial));
    }
}
