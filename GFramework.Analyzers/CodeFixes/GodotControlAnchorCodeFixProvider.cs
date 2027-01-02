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
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.CodeFixes;

/// <summary>
///     Provides a Roslyn code fix for <c>GF_Godot_001</c> that replaces bare <c>Control.SetAnchorsPreset</c>
///     or <c>SetAnchorsAndOffsetsPreset(..., Control.LayoutPresetMode.KeepSize)</c> invocations with safe
///     <c>SetAnchorsAndOffsetsPreset</c> (<c>Minsize</c>) calls.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(GodotControlAnchorCodeFixProvider))]
[Shared]
public sealed class GodotControlAnchorCodeFixProvider : CodeFixProvider
{
    private const string Title = "Use SetAnchorsAndOffsetsPreset";
    private const string ReplacementMethodName = "SetAnchorsAndOffsetsPreset";
    private const string LegacyMethodName = "SetAnchorsPreset";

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
        var methodName = invocation.Expression switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
            MemberBindingExpressionSyntax memberBinding => memberBinding.Name.Identifier.ValueText,
            IdentifierNameSyntax identifierName => identifierName.Identifier.ValueText,
            _ => null,
        };

        return string.Equals(methodName, LegacyMethodName, StringComparison.Ordinal)
               || string.Equals(methodName, ReplacementMethodName, StringComparison.Ordinal);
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

        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        var updatedArgumentList = RewriteArgumentList(invocation, semanticModel, cancellationToken);
        var updatedInvocation = invocation
            .WithExpression(updatedExpression)
            .WithArgumentList(updatedArgumentList);

        return document.WithSyntaxRoot(root.ReplaceNode(invocation, updatedInvocation));
    }

    private static ArgumentListSyntax RewriteArgumentList(
        InvocationExpressionSyntax invocation,
        SemanticModel? semanticModel,
        CancellationToken cancellationToken)
    {
        if (invocation.ArgumentList.Arguments.Count < 2)
        {
            return invocation.ArgumentList;
        }

        var operation = semanticModel?.GetOperation(invocation, cancellationToken) as IInvocationOperation;
        var presetArgument = FindPresetArgument(invocation, operation);
        if (presetArgument is null)
        {
            return invocation.ArgumentList;
        }

        var normalizedPresetArgument = presetArgument
            .WithNameColon(null)
            .WithLeadingTrivia(SyntaxTriviaList.Empty)
            .WithTrailingTrivia(SyntaxTriviaList.Empty);
        var openParen = invocation.ArgumentList.OpenParenToken.WithTrailingTrivia(SyntaxTriviaList.Empty);
        var closeParen = invocation.ArgumentList.CloseParenToken.WithLeadingTrivia(SyntaxTriviaList.Empty);

        var marginArgument = FindMarginArgument(invocation, operation);
        if (marginArgument is not null)
        {
            var modePrefix = ResolveLayoutPresetModePrefix(semanticModel, invocation);
            var minsizeArgument = SyntaxFactory.Argument(SyntaxFactory.ParseExpression(modePrefix + ".Minsize"));
            var normalizedMarginArgument = marginArgument
                .WithLeadingTrivia(SyntaxTriviaList.Empty)
                .WithTrailingTrivia(SyntaxTriviaList.Empty);
            return invocation.ArgumentList
                .WithOpenParenToken(openParen)
                .WithCloseParenToken(closeParen)
                .WithArguments(
                    SyntaxFactory.SeparatedList<ArgumentSyntax>(
                    [
                        normalizedPresetArgument,
                        SyntaxFactory.Token(SyntaxKind.CommaToken).WithTrailingTrivia(SyntaxFactory.Space),
                        minsizeArgument,
                        SyntaxFactory.Token(SyntaxKind.CommaToken).WithTrailingTrivia(SyntaxFactory.Space),
                        normalizedMarginArgument,
                    ]));
        }

        // Omitting resizeMode defaults to Control.LayoutPresetMode.Minsize, avoiding both legacy keepOffsets
        // and LayoutPresetMode.KeepSize anchor clipping (GF_Godot_001).
        return invocation.ArgumentList
            .WithOpenParenToken(openParen)
            .WithCloseParenToken(closeParen)
            .WithArguments(SyntaxFactory.SingletonSeparatedList(normalizedPresetArgument));
    }

    private static string ResolveLayoutPresetModePrefix(SemanticModel? semanticModel, SyntaxNode targetNode)
    {
        if (semanticModel is null)
        {
            return "Control.LayoutPresetMode";
        }

        var controlType = semanticModel.Compilation.GetTypeByMetadataName("Godot.Control");
        if (controlType is null)
        {
            return "global::Godot.Control.LayoutPresetMode";
        }

        var symbols = semanticModel.LookupSymbols(targetNode.SpanStart, name: "Control");
        if (symbols.Length == 1)
        {
            var resolved = symbols[0] is IAliasSymbol alias ? alias.Target : symbols[0];
            if (SymbolEqualityComparer.Default.Equals(resolved, controlType))
            {
                return "Control.LayoutPresetMode";
            }
        }

        return "global::Godot.Control.LayoutPresetMode";
    }

    private static ArgumentSyntax? FindMarginArgument(
        InvocationExpressionSyntax invocation,
        IInvocationOperation? operation)
    {
        if (operation is not null)
        {
            var namedMargin = operation.Arguments.FirstOrDefault(static arg =>
                !arg.IsImplicit
                && arg.Parameter is not null
                && string.Equals(arg.Parameter.Name, "margin", StringComparison.Ordinal));
            if (namedMargin?.Syntax is ArgumentSyntax namedSyntax)
            {
                return namedSyntax;
            }

            var ordinalTwo = operation.Arguments.FirstOrDefault(static arg =>
                !arg.IsImplicit
                && arg.Parameter is { Ordinal: 2 });
            if (ordinalTwo?.Syntax is ArgumentSyntax ordinalSyntax)
            {
                return ordinalSyntax;
            }
        }

        var syntaxArgs = invocation.ArgumentList.Arguments;
        var explicitNamed = syntaxArgs.FirstOrDefault(static arg =>
            arg.NameColon is not null
            && string.Equals(arg.NameColon.Name.Identifier.ValueText, "margin", StringComparison.Ordinal));
        if (explicitNamed is not null)
        {
            return explicitNamed;
        }

        return syntaxArgs.Count >= 3 ? syntaxArgs[2] : null;
    }

    private static ArgumentSyntax? FindPresetArgument(
        InvocationExpressionSyntax invocation,
        IInvocationOperation? operation)
    {
        if (operation is not null)
        {
            var namedPreset = operation.Arguments.FirstOrDefault(static arg =>
                !arg.IsImplicit
                && arg.Parameter is not null
                && string.Equals(arg.Parameter.Name, "preset", StringComparison.Ordinal));
            if (namedPreset?.Syntax is ArgumentSyntax namedSyntax)
            {
                return namedSyntax;
            }

            var ordinalZero = operation.Arguments.FirstOrDefault(static arg =>
                !arg.IsImplicit
                && arg.Parameter is { Ordinal: 0 });
            if (ordinalZero?.Syntax is ArgumentSyntax ordinalSyntax)
            {
                return ordinalSyntax;
            }
        }

        var syntaxArgs = invocation.ArgumentList.Arguments;
        var explicitNamed = syntaxArgs.FirstOrDefault(static arg =>
            arg.NameColon is not null
            && string.Equals(arg.NameColon.Name.Identifier.ValueText, "preset", StringComparison.Ordinal));
        if (explicitNamed is not null)
        {
            return explicitNamed;
        }

        return syntaxArgs.FirstOrDefault(static arg =>
            arg.NameColon is null
            || (!string.Equals(arg.NameColon.Name.Identifier.ValueText, "keepOffsets", StringComparison.Ordinal)
                && !string.Equals(arg.NameColon.Name.Identifier.ValueText, "resizeMode", StringComparison.Ordinal)
                && !string.Equals(arg.NameColon.Name.Identifier.ValueText, "margin", StringComparison.Ordinal)));
    }
}
