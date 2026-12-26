// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Immutable;
using System.Composition;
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
///     Provides a Roslyn code fix for <c>GF_Life_003</c> that removes <c>.ConfigureAwait(false)</c> /
///     <c>.ConfigureAwait(ConfigureAwaitOptions.None)</c> or adds <c>ConfigureAwaitOptions.ContinueOnCapturedContext</c>
///     when other <c>ConfigureAwaitOptions</c> flags are present.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(SynchronizationContextCodeFixProvider))]
[Shared]
public sealed class SynchronizationContextCodeFixProvider : CodeFixProvider
{
    private const string Title = "Preserve SynchronizationContext";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds
    {
        get;
    } = [AnalyzerDiagnosticIds.ConfigureAwaitFalseInHostContext];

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

        var invocation = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true)
            .AncestorsAndSelf()
            .OfType<InvocationExpressionSyntax>()
            .FirstOrDefault();
        if (invocation is null
            || invocation.Expression is not MemberAccessExpressionSyntax
            || invocation.ArgumentList.Arguments.Count != 1)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Title,
                cancellationToken => PreserveSynchronizationContextAsync(context.Document, invocation, cancellationToken),
                equivalenceKey: nameof(SynchronizationContextCodeFixProvider)),
            diagnostic);
    }

    private static async Task<Document> PreserveSynchronizationContextAsync(
        Document document,
        InvocationExpressionSyntax invocation,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null || invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
        {
            return document;
        }

        var argument = invocation.ArgumentList.Arguments[0];
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        var constantValue = semanticModel?.GetConstantValue(argument.Expression, cancellationToken) ?? default;

        if (IsZeroContextArgument(argument.Expression, constantValue))
        {
            if (IsDirectlyAwaited(invocation))
            {
                var unwrapped = memberAccess.Expression.WithTriviaFrom(invocation);
                return document.WithSyntaxRoot(root.ReplaceNode(invocation, unwrapped));
            }

            var preservedArgument = IsConfigureAwaitOptionsArgument(constantValue)
                ? BuildContinueOnCapturedContextExpression(argument.Expression).WithTriviaFrom(argument.Expression)
                : SyntaxFactory.LiteralExpression(SyntaxKind.TrueLiteralExpression).WithTriviaFrom(argument.Expression);
            return document.WithSyntaxRoot(root.ReplaceNode(argument.Expression, preservedArgument));
        }

        var capturedFlag = BuildContinueOnCapturedContextExpression(argument.Expression);
        var combined = SyntaxFactory.BinaryExpression(
            SyntaxKind.BitwiseOrExpression,
            capturedFlag.WithTrailingTrivia(SyntaxFactory.Space),
            SyntaxFactory.Token(SyntaxKind.BarToken).WithTrailingTrivia(SyntaxFactory.Space),
            argument.Expression.WithoutTrivia())
            .WithTriviaFrom(argument.Expression);

        return document.WithSyntaxRoot(root.ReplaceNode(argument.Expression, combined));
    }

    private static bool IsDirectlyAwaited(InvocationExpressionSyntax invocation)
    {
        SyntaxNode? current = invocation;
        while (current.Parent is ParenthesizedExpressionSyntax parenthesized)
        {
            current = parenthesized;
        }

        return current.Parent is AwaitExpressionSyntax;
    }

    private static bool IsZeroContextArgument(ExpressionSyntax argumentExpression, Optional<object?> constantValue)
    {
        if (constantValue.HasValue)
        {
            if (constantValue.Value is false)
            {
                return true;
            }

            if (constantValue.Value is int bits)
            {
                return bits == 0;
            }
        }

        return argumentExpression.IsKind(SyntaxKind.FalseLiteralExpression);
    }

    private static bool IsConfigureAwaitOptionsArgument(Optional<object?> constantValue) =>
        constantValue.HasValue && constantValue.Value is int;

    private static ExpressionSyntax BuildContinueOnCapturedContextExpression(ExpressionSyntax existingArgument)
    {
        var usesShortName = existingArgument
            .DescendantNodesAndSelf()
            .OfType<MemberAccessExpressionSyntax>()
            .Any(static access =>
                access.Expression is IdentifierNameSyntax identifier
                && string.Equals(identifier.Identifier.ValueText, "ConfigureAwaitOptions", StringComparison.Ordinal));

        return SyntaxFactory.ParseExpression(
            usesShortName
                ? "ConfigureAwaitOptions.ContinueOnCapturedContext"
                : "global::System.Threading.Tasks.ConfigureAwaitOptions.ContinueOnCapturedContext");
    }
}
