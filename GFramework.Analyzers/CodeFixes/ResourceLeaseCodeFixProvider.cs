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
using Microsoft.CodeAnalysis.Formatting;

namespace GFramework.Analyzers.CodeFixes;

/// <summary>
///     Provides Roslyn code fixes for <c>GF_Life_001</c> that capture uncaptured or inline-dereferenced
///     <c>IResourceHandle&lt;T&gt;</c> leases in a <see langword="using" /> local declaration so reference counts
///     are deterministically released.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ResourceLeaseCodeFixProvider))]
[Shared]
public sealed class ResourceLeaseCodeFixProvider : CodeFixProvider
{
    private const string CaptureStatementTitle = "Capture resource lease with 'using var'";
    private const string ExtractInlineResourceTitle = "Extract resource lease into 'using var'";
    private const string CaptureStatementKey = nameof(ResourceLeaseCodeFixProvider) + ".CaptureStatement";
    private const string ExtractInlineResourceKey = nameof(ResourceLeaseCodeFixProvider) + ".ExtractInlineResource";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds
    {
        get;
    } = [AnalyzerDiagnosticIds.UncapturedResourceLease];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var diagnostic = context.Diagnostics.FirstOrDefault();
        if (root is null || diagnostic is null)
        {
            return;
        }

        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);

        if (node.AncestorsAndSelf().OfType<MemberAccessExpressionSyntax>()
                .FirstOrDefault(static m => string.Equals(m.Name.Identifier.ValueText, "Resource", StringComparison.Ordinal))
            is { } memberAccess
            && CanExtractInlineResourceAccess(memberAccess, out var containingStatement, out var containingBlock))
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    ExtractInlineResourceTitle,
                    cancellationToken => ExtractInlineResourceAsync(
                        context.Document,
                        containingBlock!,
                        containingStatement!,
                        memberAccess,
                        cancellationToken),
                    equivalenceKey: ExtractInlineResourceKey),
                diagnostic);
            return;
        }

        if (node.AncestorsAndSelf().OfType<ExpressionStatementSyntax>().FirstOrDefault() is { } statement)
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    CaptureStatementTitle,
                    cancellationToken => CaptureLeaseStatementAsync(context.Document, statement, cancellationToken),
                    equivalenceKey: CaptureStatementKey),
                diagnostic);
        }
    }

    private static bool CanExtractInlineResourceAccess(
        MemberAccessExpressionSyntax memberAccess,
        out StatementSyntax? containingStatement,
        out BlockSyntax? containingBlock)
    {
        containingStatement = memberAccess.Ancestors().OfType<StatementSyntax>().FirstOrDefault();
        if (containingStatement is null
            or ReturnStatementSyntax
            or YieldStatementSyntax
            or ThrowStatementSyntax)
        {
            containingBlock = null;
            return false;
        }

        containingBlock = containingStatement.Parent as BlockSyntax;
        return containingBlock is not null;
    }

    private static async Task<Document> CaptureLeaseStatementAsync(
        Document document,
        ExpressionStatementSyntax statement,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        var leaseName = ChooseUniqueLocalName(statement, semanticModel);
        var initializerExpression = UnwrapDiscardAssignment(statement.Expression).WithoutLeadingTrivia();
        var leadingTrivia = statement.GetLeadingTrivia();
        var trailingTrivia = statement.SemicolonToken.TrailingTrivia;

        var usingStatement = CreateUsingVarStatement(leaseName, initializerExpression);
        var replacement = FormatCaptureStatement(statement, usingStatement, leadingTrivia, trailingTrivia);

        return document.WithSyntaxRoot(root.ReplaceNode(statement, replacement));
    }

    private static async Task<Document> ExtractInlineResourceAsync(
        Document document,
        BlockSyntax containingBlock,
        StatementSyntax containingStatement,
        MemberAccessExpressionSyntax memberAccess,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        var leaseName = ChooseUniqueLocalName(containingStatement, semanticModel);
        var producerExpression = UnwrapParentheses(memberAccess.Expression).WithoutLeadingTrivia().WithoutTrailingTrivia();

        var indentation = ExtractIndentationTrivia(containingStatement.GetLeadingTrivia());
        var endOfLine = DetectEndOfLine(containingStatement);
        var usingStatement = CreateUsingVarStatement(leaseName, producerExpression)
            .WithLeadingTrivia(containingStatement.GetLeadingTrivia())
            .WithTrailingTrivia(SyntaxFactory.TriviaList(endOfLine));

        var rewrittenMemberAccess = memberAccess.WithExpression(
            SyntaxFactory.IdentifierName(leaseName).WithTriviaFrom(memberAccess.Expression));
        var updatedStatement = containingStatement
            .ReplaceNode(memberAccess, rewrittenMemberAccess)
            .WithLeadingTrivia(indentation);

        var statements = containingBlock.Statements;
        var index = statements.IndexOf(containingStatement);
        if (index < 0)
        {
            return document;
        }

        var updatedStatements = statements
            .Replace(containingStatement, updatedStatement)
            .Insert(index, usingStatement);
        var updatedBlock = containingBlock.WithStatements(updatedStatements);

        return document.WithSyntaxRoot(root.ReplaceNode(containingBlock, updatedBlock));
    }

    private static LocalDeclarationStatementSyntax CreateUsingVarStatement(
        string localName,
        ExpressionSyntax initializerExpression)
    {
        var declarator = SyntaxFactory.VariableDeclarator(SyntaxFactory.Identifier(localName))
            .WithInitializer(
                SyntaxFactory.EqualsValueClause(
                    SyntaxFactory.Token(SyntaxKind.EqualsToken)
                        .WithLeadingTrivia(SyntaxFactory.Space)
                        .WithTrailingTrivia(SyntaxFactory.Space),
                    initializerExpression));

        var declaration = SyntaxFactory.VariableDeclaration(
                SyntaxFactory.IdentifierName("var").WithTrailingTrivia(SyntaxFactory.Space))
            .WithVariables(SyntaxFactory.SingletonSeparatedList(declarator));

        return SyntaxFactory.LocalDeclarationStatement(declaration)
            .WithUsingKeyword(SyntaxFactory.Token(SyntaxKind.UsingKeyword).WithTrailingTrivia(SyntaxFactory.Space))
            .WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken));
    }

    private static ExpressionSyntax UnwrapDiscardAssignment(ExpressionSyntax expression)
    {
        if (expression is AssignmentExpressionSyntax
            {
                RawKind: (int)SyntaxKind.SimpleAssignmentExpression,
                Left: IdentifierNameSyntax { Identifier.ValueText: "_" },
            } assignment)
        {
            return assignment.Right;
        }

        return expression;
    }

    private static ExpressionSyntax UnwrapParentheses(ExpressionSyntax expression)
    {
        var current = expression;
        while (current is ParenthesizedExpressionSyntax parenthesized)
        {
            current = parenthesized.Expression;
        }

        return current;
    }

    private static StatementSyntax FormatCaptureStatement(
        ExpressionStatementSyntax originalStatement,
        LocalDeclarationStatementSyntax usingStatement,
        SyntaxTriviaList leadingTrivia,
        SyntaxTriviaList trailingTrivia)
    {
        if (originalStatement.Parent is BlockSyntax or SwitchSectionSyntax or GlobalStatementSyntax)
        {
            return usingStatement
                .WithSemicolonToken(usingStatement.SemicolonToken.WithTrailingTrivia(trailingTrivia))
                .WithLeadingTrivia(leadingTrivia);
        }

        return SyntaxFactory.Block(SyntaxFactory.SingletonList<StatementSyntax>(usingStatement))
            .WithLeadingTrivia(leadingTrivia)
            .WithTrailingTrivia(trailingTrivia)
            .WithAdditionalAnnotations(Formatter.Annotation);
    }

    private static SyntaxTriviaList ExtractIndentationTrivia(SyntaxTriviaList leadingTrivia)
    {
        var indentation = new List<SyntaxTrivia>();
        for (var i = leadingTrivia.Count - 1; i >= 0; i--)
        {
            var trivia = leadingTrivia[i];
            if (trivia.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                indentation.Add(trivia);
            }
            else
            {
                break;
            }
        }

        indentation.Reverse();
        return SyntaxFactory.TriviaList(indentation);
    }

    private static SyntaxTrivia DetectEndOfLine(SyntaxNode node)
    {
        foreach (var trivia in node.GetTrailingTrivia())
        {
            if (trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                return trivia;
            }
        }

        return SyntaxFactory.LineFeed;
    }

    private static string ChooseUniqueLocalName(StatementSyntax statement, SemanticModel? semanticModel)
    {
        var existingNames = new HashSet<string>(StringComparer.Ordinal);
        if (semanticModel is not null)
        {
            foreach (var symbol in semanticModel.LookupSymbols(statement.SpanStart))
            {
                if (symbol.Name is { Length: > 0 } symbolName)
                {
                    existingNames.Add(symbolName);
                }
            }
        }

        var scopeRoot = FindDeclarationScopeRoot(statement);
        if (scopeRoot is not null)
        {
            CollectDeclaredNames(scopeRoot, existingNames);
        }

        if (!existingNames.Contains("lease"))
        {
            return "lease";
        }

        var index = 2;
        while (existingNames.Contains(string.Concat("lease", index.ToString(CultureInfo.InvariantCulture))))
        {
            index++;
        }

        return string.Concat("lease", index.ToString(CultureInfo.InvariantCulture));
    }

    private static SyntaxNode? FindDeclarationScopeRoot(StatementSyntax statement)
    {
        var member = statement.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault();
        if (member is GlobalStatementSyntax globalStatement)
        {
            return globalStatement.Parent;
        }

        return member
            ?? (SyntaxNode?)statement.Ancestors().OfType<BlockSyntax>().LastOrDefault()
            ?? statement.Parent;
    }

    private static void CollectDeclaredNames(SyntaxNode scopeRoot, HashSet<string> existingNames)
    {
        foreach (var node in scopeRoot.DescendantNodesAndSelf())
        {
            var name = node switch
            {
                VariableDeclaratorSyntax declarator => declarator.Identifier.ValueText,
                ParameterSyntax parameter => parameter.Identifier.ValueText,
                SingleVariableDesignationSyntax designation => designation.Identifier.ValueText,
                ForEachStatementSyntax forEach => forEach.Identifier.ValueText,
                CatchDeclarationSyntax catchDecl => catchDecl.Identifier.ValueText,
                LocalFunctionStatementSyntax localFunction => localFunction.Identifier.ValueText,
                _ => null,
            };

            if (name is { Length: > 0 })
            {
                existingNames.Add(name);
            }
        }
    }
}
