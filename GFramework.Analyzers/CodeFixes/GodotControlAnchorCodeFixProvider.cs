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

        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

        // SetAnchorsPreset(LayoutPreset, bool keepOffsets) maps keepOffsets: true to
        // SetAnchorsAndOffsetsPreset(LayoutPreset, Control.LayoutPresetMode.KeepSize) so UI layouts do not collapse
        // to Minsize when applying the code fix.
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

        var resizeModeArgument = TryBuildResizeModeArgument(
            invocation,
            operation,
            semanticModel);
        if (resizeModeArgument is not null)
        {
            return invocation.ArgumentList.WithArguments(
                SyntaxFactory.SeparatedList<ArgumentSyntax>(
                [
                    normalizedPresetArgument,
                    SyntaxFactory.Token(SyntaxKind.CommaToken)
                        .WithTrailingTrivia(SyntaxFactory.Space),
                    resizeModeArgument,
                ]));
        }

        return invocation.ArgumentList.WithArguments(
            SyntaxFactory.SingletonSeparatedList(normalizedPresetArgument));
    }

    private static ArgumentSyntax? TryBuildResizeModeArgument(
        InvocationExpressionSyntax invocation,
        IInvocationOperation? operation,
        SemanticModel? semanticModel)
    {
        if (!SupportsLayoutPresetModeParameter(semanticModel))
        {
            return null;
        }

        var keepOffsetsArg = FindKeepOffsetsArgument(invocation, operation);
        if (keepOffsetsArg is null)
        {
            return null;
        }

        var constantValue = TryReadKeepOffsetsConstant(keepOffsetsArg, operation);
        if (constantValue == false)
        {
            return null;
        }

        var modePrefix = ResolveLayoutPresetModePrefix(semanticModel, invocation);
        if (constantValue == true)
        {
            return SyntaxFactory.Argument(SyntaxFactory.ParseExpression(modePrefix + ".KeepSize"));
        }

        var exprText = FormatConditionExpression(keepOffsetsArg.Expression);
        var conditional = $"{exprText} ? {modePrefix}.KeepSize : {modePrefix}.Minsize";
        return SyntaxFactory.Argument(SyntaxFactory.ParseExpression(conditional));
    }

    private static bool SupportsLayoutPresetModeParameter(SemanticModel? semanticModel)
    {
        if (semanticModel is null)
        {
            return true;
        }

        var controlSymbol = semanticModel.Compilation.GetTypeByMetadataName("Godot.Control");
        var layoutPresetModeSymbol = semanticModel.Compilation.GetTypeByMetadataName("Godot.Control+LayoutPresetMode");
        if (controlSymbol is null || layoutPresetModeSymbol is null)
        {
            return false;
        }

        foreach (var member in controlSymbol.GetMembers(ReplacementMethodName))
        {
            if (member is IMethodSymbol { Parameters.Length: >= 2 } method
                && SymbolEqualityComparer.Default.Equals(method.Parameters[1].Type, layoutPresetModeSymbol))
            {
                return true;
            }
        }

        return false;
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

    private static string FormatConditionExpression(ExpressionSyntax expression)
    {
        var text = expression.WithoutTrivia().ToFullString().Trim();
        return expression is IdentifierNameSyntax
            or MemberAccessExpressionSyntax
            or InvocationExpressionSyntax
            or ParenthesizedExpressionSyntax
            or PrefixUnaryExpressionSyntax
            ? text
            : $"({text})";
    }

    private static bool? TryReadKeepOffsetsConstant(ArgumentSyntax keepOffsetsArg, IInvocationOperation? operation)
    {
        if (operation is not null)
        {
            var semanticArg = operation.Arguments.FirstOrDefault(arg =>
                !arg.IsImplicit && ReferenceEquals(arg.Syntax, keepOffsetsArg));
            if (semanticArg?.Value.ConstantValue is { HasValue: true, Value: bool boolVal })
            {
                return boolVal;
            }
        }

        if (keepOffsetsArg.Expression.IsKind(SyntaxKind.TrueLiteralExpression))
        {
            return true;
        }

        if (keepOffsetsArg.Expression.IsKind(SyntaxKind.FalseLiteralExpression))
        {
            return false;
        }

        return null;
    }

    private static ArgumentSyntax? FindKeepOffsetsArgument(
        InvocationExpressionSyntax invocation,
        IInvocationOperation? operation)
    {
        if (operation is not null)
        {
            var namedKeepOffsets = operation.Arguments.FirstOrDefault(static arg =>
                !arg.IsImplicit
                && arg.Parameter is not null
                && string.Equals(arg.Parameter.Name, "keepOffsets", StringComparison.Ordinal));
            if (namedKeepOffsets?.Syntax is ArgumentSyntax namedSyntax)
            {
                return namedSyntax;
            }

            var ordinalOne = operation.Arguments.FirstOrDefault(static arg =>
                !arg.IsImplicit
                && arg.Parameter is { Ordinal: 1 });
            if (ordinalOne?.Syntax is ArgumentSyntax ordinalSyntax)
            {
                return ordinalSyntax;
            }
        }

        var syntaxArgs = invocation.ArgumentList.Arguments;
        var explicitNamed = syntaxArgs.FirstOrDefault(static arg =>
            arg.NameColon is not null
            && string.Equals(arg.NameColon.Name.Identifier.ValueText, "keepOffsets", StringComparison.Ordinal));
        if (explicitNamed is not null)
        {
            return explicitNamed;
        }

        return syntaxArgs.Count >= 2 ? syntaxArgs[1] : null;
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
            || !string.Equals(arg.NameColon.Name.Identifier.ValueText, "keepOffsets", StringComparison.Ordinal));
    }
}
