// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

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
///     Provides a Roslyn code fix for <c>GF_Godot_001</c> that replaces bare <c>Control.SetAnchorsPreset</c>
///     invocations with <c>SetAnchorsAndOffsetsPreset</c>.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(GodotControlAnchorCodeFixProvider))]
[Shared]
public sealed class GodotControlAnchorCodeFixProvider : CodeFixProvider
{
    private const string Title = "Use SetAnchorsAndOffsetsPreset";
    private const string ReplacementMethodName = "SetAnchorsAndOffsetsPreset";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds
    {
        get;
    } = [AnalyzerDiagnosticIds.BareSetAnchorsPreset];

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
        if (invocation is null || !CanRewriteInvocation(invocation))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Title,
                cancellationToken => ReplaceInvocationAsync(context.Document, invocation, cancellationToken),
                equivalenceKey: nameof(GodotControlAnchorCodeFixProvider)),
            diagnostic);
    }

    private static bool CanRewriteInvocation(InvocationExpressionSyntax invocation)
    {
        return invocation.Expression is MemberAccessExpressionSyntax
            or MemberBindingExpressionSyntax
            or IdentifierNameSyntax;
    }

    private static async Task<Document> ReplaceInvocationAsync(
        Document document,
        InvocationExpressionSyntax invocation,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var updatedExpression = invocation.Expression switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.WithName(
                SyntaxFactory.IdentifierName(ReplacementMethodName).WithTriviaFrom(memberAccess.Name)),
            MemberBindingExpressionSyntax memberBinding => memberBinding.WithName(
                SyntaxFactory.IdentifierName(ReplacementMethodName).WithTriviaFrom(memberBinding.Name)),
            IdentifierNameSyntax identifierName => SyntaxFactory.IdentifierName(ReplacementMethodName)
                .WithTriviaFrom(identifierName),
            _ => invocation.Expression,
        };

        var updatedInvocation = invocation.WithExpression(updatedExpression);

        // SetAnchorsPreset(LayoutPreset, bool keepOffsets) has an incompatible 2nd parameter compared to
        // SetAnchorsAndOffsetsPreset(LayoutPreset, LayoutPresetMode, int); drop the legacy bool argument.
        if (updatedInvocation.ArgumentList.Arguments.Count == 2)
        {
            var presetArg = updatedInvocation.ArgumentList.Arguments[0].WithoutTrailingTrivia();
            updatedInvocation = updatedInvocation.WithArgumentList(
                updatedInvocation.ArgumentList.WithArguments(SyntaxFactory.SingletonSeparatedList(presetArg)));
        }

        return document.WithSyntaxRoot(root.ReplaceNode(invocation, updatedInvocation));
    }
}
