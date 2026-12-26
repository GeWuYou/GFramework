// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Analyzers.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GFramework.Analyzers.CodeFixes;

/// <summary>
///     Provides Roslyn code fixes for <c>GF_Life_002</c> to either explicitly discard a returned lifecycle handle
///     with <c>_ =</c> or capture it in a local variable for later disposal or unregistration.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DiscardedLifecycleHandleCodeFixProvider))]
[Shared]
public sealed class DiscardedLifecycleHandleCodeFixProvider : CodeFixProvider
{
    private const string DiscardTitle = "Discard handle explicitly ('_ =')";
    private const string CaptureTitle = "Capture handle in local variable";
    private const string DiscardEquivalenceKey = nameof(DiscardedLifecycleHandleCodeFixProvider) + ".Discard";
    private const string CaptureEquivalenceKey = nameof(DiscardedLifecycleHandleCodeFixProvider) + ".Capture";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds
    {
        get;
    } = [AnalyzerDiagnosticIds.DiscardedLifecycleHandle];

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

        var statement = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true)
            .AncestorsAndSelf()
            .OfType<ExpressionStatementSyntax>()
            .FirstOrDefault();
        if (statement is null)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                DiscardTitle,
                cancellationToken => DiscardExplicitlyAsync(context.Document, statement, cancellationToken),
                equivalenceKey: DiscardEquivalenceKey),
            diagnostic);

        context.RegisterCodeFix(
            CodeAction.Create(
                CaptureTitle,
                cancellationToken => CaptureInLocalAsync(context.Document, statement, cancellationToken),
                equivalenceKey: CaptureEquivalenceKey),
            diagnostic);
    }

    private static async Task<Document> DiscardExplicitlyAsync(
        Document document,
        ExpressionStatementSyntax statement,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var leadingTrivia = statement.GetLeadingTrivia();
        var assignment = SyntaxFactory.AssignmentExpression(
            SyntaxKind.SimpleAssignmentExpression,
            SyntaxFactory.IdentifierName("_").WithTrailingTrivia(SyntaxFactory.Space),
            SyntaxFactory.Token(SyntaxKind.EqualsToken).WithTrailingTrivia(SyntaxFactory.Space),
            statement.Expression.WithoutLeadingTrivia());

        var updatedStatement = statement
            .WithExpression(assignment)
            .WithLeadingTrivia(leadingTrivia);

        return document.WithSyntaxRoot(root.ReplaceNode(statement, updatedStatement));
    }

    private static async Task<Document> CaptureInLocalAsync(
        Document document,
        ExpressionStatementSyntax statement,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var localName = ChooseUniqueLocalName(statement);
        var leadingTrivia = statement.GetLeadingTrivia();
        var trailingTrivia = statement.SemicolonToken.TrailingTrivia;

        var declarator = SyntaxFactory.VariableDeclarator(SyntaxFactory.Identifier(localName))
            .WithInitializer(
                SyntaxFactory.EqualsValueClause(
                    SyntaxFactory.Token(SyntaxKind.EqualsToken)
                        .WithLeadingTrivia(SyntaxFactory.Space)
                        .WithTrailingTrivia(SyntaxFactory.Space),
                    statement.Expression.WithoutLeadingTrivia()));

        var declaration = SyntaxFactory.VariableDeclaration(
                SyntaxFactory.IdentifierName("var").WithTrailingTrivia(SyntaxFactory.Space))
            .WithVariables(SyntaxFactory.SingletonSeparatedList(declarator));

        var localStatement = SyntaxFactory.LocalDeclarationStatement(declaration)
            .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken).WithTrailingTrivia(trailingTrivia))
            .WithLeadingTrivia(leadingTrivia);

        return document.WithSyntaxRoot(root.ReplaceNode(statement, localStatement));
    }

    private static string ChooseUniqueLocalName(ExpressionStatementSyntax statement)
    {
        var scope = statement.Ancestors().OfType<BlockSyntax>().FirstOrDefault()
                    ?? (SyntaxNode?)statement.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault()
                    ?? statement.Parent;

        var existingNames = new HashSet<string>(StringComparer.Ordinal);
        if (scope is not null)
        {
            foreach (var declarator in scope.DescendantNodes().OfType<VariableDeclaratorSyntax>())
            {
                existingNames.Add(declarator.Identifier.ValueText);
            }

            foreach (var parameter in scope.AncestorsAndSelf().OfType<BaseMethodDeclarationSyntax>()
                         .SelectMany(static m => m.ParameterList.Parameters))
            {
                existingNames.Add(parameter.Identifier.ValueText);
            }
        }

        if (!existingNames.Contains("handle"))
        {
            return "handle";
        }

        var index = 2;
        while (existingNames.Contains(string.Concat("handle", index.ToString(CultureInfo.InvariantCulture))))
        {
            index++;
        }

        return string.Concat("handle", index.ToString(CultureInfo.InvariantCulture));
    }
}
