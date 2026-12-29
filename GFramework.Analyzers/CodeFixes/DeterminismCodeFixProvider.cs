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
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.CodeFixes;

/// <summary>
///     Provides Roslyn code fixes for <c>GF_Det_001</c> that replace non-deterministic wall-clock, timestamp, or
///     shared-RNG calls with in-scope deterministic providers (<c>System.TimeProvider</c> / <c>DeterministicRandom</c>),
///     inject a <c>System.TimeProvider</c> parameter on eligible methods, or insert an auditable pragma suppression at
///     intentional non-simulation boundaries.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DeterminismCodeFixProvider))]
[Shared]
public sealed class DeterminismCodeFixProvider : CodeFixProvider
{
    private const string UseTimeProviderKey = nameof(DeterminismCodeFixProvider) + ".UseTimeProvider";
    private const string InjectTimeProviderKey = nameof(DeterminismCodeFixProvider) + ".InjectTimeProvider";
    private const string UseDeterministicRandomKey = nameof(DeterminismCodeFixProvider) + ".UseDeterministicRandom";
    private const string SuppressBoundaryKey = nameof(DeterminismCodeFixProvider) + ".SuppressBoundary";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds
    {
        get;
    } = [AnalyzerDiagnosticIds.NonDeterministicApiUsage];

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

        var expression = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true)
            .AncestorsAndSelf()
            .OfType<ExpressionSyntax>()
            .FirstOrDefault(expr => expr.Span.Contains(diagnostic.Location.SourceSpan));
        if (expression is null)
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (semanticModel is not null)
        {
            RegisterTimeProviderFixes(context, diagnostic, expression, semanticModel);
            RegisterDeterministicRandomFix(context, diagnostic, expression, semanticModel);
        }

        var suppressionTarget = FindSuppressionTarget(expression);
        if (suppressionTarget is not null)
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    "Suppress GF_Det_001 for non-simulation boundary",
                    ct => SuppressWithPragmaAsync(context.Document, suppressionTarget, ct),
                    equivalenceKey: SuppressBoundaryKey),
                diagnostic);
        }
    }

    private static void RegisterTimeProviderFixes(
        CodeFixContext context,
        Diagnostic diagnostic,
        ExpressionSyntax expression,
        SemanticModel semanticModel)
    {
        var replacementKind = ClassifyTimeProviderReplacement(expression, semanticModel, context.CancellationToken);
        if (replacementKind == TimeProviderReplacementKind.None)
        {
            return;
        }

        var timeProviderSymbol = semanticModel.Compilation.GetTypeByMetadataName("System.TimeProvider");
        if (timeProviderSymbol is null)
        {
            return;
        }

        var existingProviderName = FindAccessibleSymbolNameOfType(
            expression,
            semanticModel,
            timeProviderSymbol,
            context.CancellationToken);
        if (existingProviderName is not null)
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    $"Use deterministic TimeProvider '{existingProviderName}'",
                    ct => ReplaceWithTimeProviderAsync(
                        context.Document,
                        expression,
                        existingProviderName,
                        replacementKind,
                        ct),
                    equivalenceKey: UseTimeProviderKey),
                diagnostic);
            return;
        }

        if (TryGetInjectableMethod(expression, semanticModel, context.CancellationToken, out var methodDeclaration))
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    "Inject 'TimeProvider' parameter",
                    ct => InjectTimeProviderParameterAsync(
                        context.Document,
                        methodDeclaration!,
                        expression,
                        replacementKind,
                        ct),
                    equivalenceKey: InjectTimeProviderKey),
                diagnostic);
        }
    }

    private static void RegisterDeterministicRandomFix(
        CodeFixContext context,
        Diagnostic diagnostic,
        ExpressionSyntax expression,
        SemanticModel semanticModel)
    {
        var deterministicRandomType = semanticModel.Compilation.GetTypeByMetadataName(
            "GFramework.Gameplay.Common.DeterministicRandom");
        if (deterministicRandomType is null)
        {
            return;
        }

        if (expression.Parent is not MemberAccessExpressionSyntax memberAccess
            || memberAccess.Expression != expression
            || memberAccess.Parent is not InvocationExpressionSyntax invocation)
        {
            return;
        }

        var mappedMethodName = MapRandomSharedCallToDeterministicRandom(
            invocation,
            semanticModel,
            context.CancellationToken);
        if (mappedMethodName is null)
        {
            return;
        }

        var rngName = FindAccessibleSymbolNameOfType(
            expression,
            semanticModel,
            deterministicRandomType,
            context.CancellationToken);
        if (rngName is null)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                $"Use DeterministicRandom '{rngName}.{mappedMethodName}'",
                ct => ReplaceRandomSharedInvocationAsync(context.Document, invocation, rngName, mappedMethodName, ct),
                equivalenceKey: UseDeterministicRandomKey),
            diagnostic);
    }

    private static string? MapRandomSharedCallToDeterministicRandom(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        if (semanticModel.GetOperation(invocation, cancellationToken) is not IInvocationOperation op)
        {
            return null;
        }

        var containing = op.TargetMethod.ContainingType;
        var randomType = semanticModel.Compilation.GetTypeByMetadataName("System.Random");
        if (randomType is null || !SymbolEqualityComparer.Default.Equals(containing, randomType))
        {
            return null;
        }

        return op.TargetMethod.Name switch
        {
            // System.Random.Next(0) and Random.Next(x, x) accept empty ranges and return 0/x, whereas
            // DeterministicRandom.NextInt throws ArgumentOutOfRangeException unless maxExclusive > 0
            // (1-arg) or minInclusive < maxExclusive (2-arg). Only rewrite when compile-time constants
            // prove the strict inequality so the fix cannot introduce new runtime exceptions.
            "Next" when HasProvablyNonEmptyNextBounds(op) => "NextInt",
            "NextSingle" when invocation.ArgumentList.Arguments.Count == 0 => "NextSingle",
            "NextDouble" when invocation.ArgumentList.Arguments.Count == 0 => "NextDouble",
            _ => null,
        };
    }

    private static bool HasProvablyNonEmptyNextBounds(IInvocationOperation invocation)
    {
        if (invocation.Arguments.Length == 1)
        {
            var maxArg = FindArgumentByParameterName(invocation, "maxValue");
            return maxArg?.Value.ConstantValue is { HasValue: true, Value: int maxValue } && maxValue > 0;
        }

        if (invocation.Arguments.Length == 2)
        {
            var minArg = FindArgumentByParameterName(invocation, "minValue");
            var maxArg = FindArgumentByParameterName(invocation, "maxValue");
            return minArg?.Value.ConstantValue is { HasValue: true, Value: int minValue }
                   && maxArg?.Value.ConstantValue is { HasValue: true, Value: int maxValue }
                   && minValue < maxValue;
        }

        return false;
    }

    private static IArgumentOperation? FindArgumentByParameterName(
        IInvocationOperation invocation,
        string parameterName)
    {
        foreach (var arg in invocation.Arguments)
        {
            if (string.Equals(arg.Parameter?.Name, parameterName, StringComparison.Ordinal))
            {
                return arg;
            }
        }

        return null;
    }

    private static TimeProviderReplacementKind ClassifyTimeProviderReplacement(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var operation = semanticModel.GetOperation(expression, cancellationToken);
        if (operation is IPropertyReferenceOperation propRef)
        {
            var owner = propRef.Property.ContainingType?.ToDisplayString();
            return (owner, propRef.Property.Name) switch
            {
                ("System.DateTime", "UtcNow") => TimeProviderReplacementKind.DateTimeUtcNow,
                ("System.DateTime", "Now") => TimeProviderReplacementKind.DateTimeNow,
                ("System.DateTime", "Today") => TimeProviderReplacementKind.DateTimeToday,
                ("System.DateTimeOffset", "UtcNow") => TimeProviderReplacementKind.DateTimeOffsetUtcNow,
                ("System.DateTimeOffset", "Now") => TimeProviderReplacementKind.DateTimeOffsetNow,
                ("System.TimeProvider", "System") => TimeProviderReplacementKind.TimeProviderInstance,
                _ => TimeProviderReplacementKind.None,
            };
        }

        if (operation is IInvocationOperation invocation)
        {
            var owner = invocation.TargetMethod.ContainingType?.ToDisplayString();
            return (owner, invocation.TargetMethod.Name) switch
            {
                ("System.Diagnostics.Stopwatch", "GetTimestamp") => TimeProviderReplacementKind.StopwatchGetTimestamp,
                ("System.Diagnostics.Stopwatch", "GetElapsedTime") => TimeProviderReplacementKind.StopwatchGetElapsedTime,
                _ => TimeProviderReplacementKind.None,
            };
        }

        return TimeProviderReplacementKind.None;
    }

    private static ExpressionSyntax BuildTimeProviderReplacementExpression(
        string providerName,
        TimeProviderReplacementKind kind,
        ExpressionSyntax originalExpression)
    {
        var replacementText = kind switch
        {
            TimeProviderReplacementKind.DateTimeUtcNow => $"{providerName}.GetUtcNow().UtcDateTime",
            TimeProviderReplacementKind.DateTimeNow => $"{providerName}.GetLocalNow().DateTime",
            TimeProviderReplacementKind.DateTimeToday => $"{providerName}.GetLocalNow().Date",
            TimeProviderReplacementKind.DateTimeOffsetUtcNow => $"{providerName}.GetUtcNow()",
            TimeProviderReplacementKind.DateTimeOffsetNow => $"{providerName}.GetLocalNow()",
            TimeProviderReplacementKind.TimeProviderInstance => providerName,
            TimeProviderReplacementKind.StopwatchGetTimestamp => $"{providerName}.GetTimestamp()",
            TimeProviderReplacementKind.StopwatchGetElapsedTime when originalExpression is InvocationExpressionSyntax inv =>
                $"{providerName}.GetElapsedTime{inv.ArgumentList.ToFullString()}",
            _ => providerName,
        };

        return SyntaxFactory.ParseExpression(replacementText).WithTriviaFrom(originalExpression);
    }

    private static async Task<Document> ReplaceWithTimeProviderAsync(
        Document document,
        ExpressionSyntax expression,
        string providerName,
        TimeProviderReplacementKind kind,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var replacement = BuildTimeProviderReplacementExpression(providerName, kind, expression);
        return document.WithSyntaxRoot(root.ReplaceNode(expression, replacement));
    }

    private static async Task<Document> InjectTimeProviderParameterAsync(
        Document document,
        MethodDeclarationSyntax methodDeclaration,
        ExpressionSyntax expression,
        TimeProviderReplacementKind kind,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        var paramName = ChooseUniqueParameterName(methodDeclaration, semanticModel);
        var typeSyntax = ResolveTimeProviderTypeSyntax(methodDeclaration, semanticModel);
        var newParameter = SyntaxFactory.Parameter(SyntaxFactory.Identifier(paramName))
            .WithType(typeSyntax.WithTrailingTrivia(SyntaxFactory.Space));

        var replacementExpression = BuildTimeProviderReplacementExpression(paramName, kind, expression);
        var updatedMethod = methodDeclaration
            .ReplaceNode(expression, replacementExpression)
            .AddParameterListParameters(newParameter);

        return document.WithSyntaxRoot(root.ReplaceNode(methodDeclaration, updatedMethod));
    }

    private static async Task<Document> ReplaceRandomSharedInvocationAsync(
        Document document,
        InvocationExpressionSyntax invocation,
        string rngName,
        string methodName,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        // System.Random.Next names its parameters 'minValue'/'maxValue', while DeterministicRandom.NextInt
        // uses 'minInclusive'/'maxExclusive'. Rewrite named-argument colons in place so callers using named
        // or reordered arguments continue compiling with identical evaluation order.
        var mappedArguments = MapRandomNextArgumentNames(invocation.ArgumentList, methodName);
        var targetMemberAccess = SyntaxFactory.MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression,
            SyntaxFactory.IdentifierName(rngName),
            SyntaxFactory.IdentifierName(methodName));
        var replacement = SyntaxFactory.InvocationExpression(targetMemberAccess, mappedArguments)
            .WithTriviaFrom(invocation);
        return document.WithSyntaxRoot(root.ReplaceNode(invocation, replacement));
    }

    private static ArgumentListSyntax MapRandomNextArgumentNames(
        ArgumentListSyntax argumentList,
        string mappedMethodName)
    {
        if (!string.Equals(mappedMethodName, "NextInt", StringComparison.Ordinal)
            || argumentList.Arguments.Count == 0)
        {
            return argumentList;
        }

        var updatedArguments = new List<ArgumentSyntax>(argumentList.Arguments.Count);
        var changed = false;
        foreach (var argument in argumentList.Arguments)
        {
            if (argument.NameColon is { Name.Identifier.ValueText: var paramName })
            {
                var mappedName = paramName switch
                {
                    "minValue" => "minInclusive",
                    "maxValue" => "maxExclusive",
                    _ => null,
                };
                if (mappedName is not null)
                {
                    var newIdentifier = SyntaxFactory.Identifier(mappedName)
                        .WithTriviaFrom(argument.NameColon.Name.Identifier);
                    var newNameColon = argument.NameColon.WithName(
                        argument.NameColon.Name.WithIdentifier(newIdentifier));
                    updatedArguments.Add(argument.WithNameColon(newNameColon));
                    changed = true;
                    continue;
                }
            }

            updatedArguments.Add(argument);
        }

        if (!changed)
        {
            return argumentList;
        }

        return argumentList.WithArguments(
            SyntaxFactory.SeparatedList(updatedArguments, argumentList.Arguments.GetSeparators()));
    }

    private static async Task<Document> SuppressWithPragmaAsync(
        Document document,
        SyntaxNode targetNode,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return document;
        }

        var firstToken = targetNode.GetFirstToken();
        var lastToken = targetNode.GetLastToken();
        var nextToken = lastToken.GetNextToken(includeZeroWidth: true);
        var eol = DetectEndOfLine(targetNode);
        var eolText = eol.ToFullString();

        var disableTrivia = SyntaxFactory.ParseLeadingTrivia(
            $"#pragma warning disable {AnalyzerDiagnosticIds.NonDeterministicApiUsage} // Non-deterministic API intentionally used outside deterministic simulation{eolText}");
        var restoreTrivia = SyntaxFactory.ParseLeadingTrivia(
            $"#pragma warning restore {AnalyzerDiagnosticIds.NonDeterministicApiUsage}{eolText}");

        var prevToken = firstToken.GetPreviousToken();
        var needsLeadingEol = prevToken != default && !EndsWithEndOfLine(prevToken.TrailingTrivia);
        var needsTrailingEol = !EndsWithEndOfLine(lastToken.TrailingTrivia);
        var tokens = CollectDistinctTokens(firstToken, lastToken, nextToken);

        var updatedRoot = root.ReplaceTokens(
            tokens,
            (original, rewritten) =>
            {
                var result = rewritten;
                if (original == firstToken)
                {
                    var prefix = needsLeadingEol ? SyntaxFactory.TriviaList(eol).AddRange(disableTrivia) : disableTrivia;
                    result = result.WithLeadingTrivia(prefix.AddRange(result.LeadingTrivia));
                }

                if (original == lastToken && needsTrailingEol)
                {
                    result = result.WithTrailingTrivia(result.TrailingTrivia.Add(eol));
                }

                if (original == nextToken)
                {
                    result = result.WithLeadingTrivia(restoreTrivia.AddRange(result.LeadingTrivia));
                }

                return result;
            });

        return document.WithSyntaxRoot(updatedRoot);
    }

    private static bool EndsWithEndOfLine(SyntaxTriviaList trivia)
    {
        return trivia.Count > 0 && trivia[trivia.Count - 1].IsKind(SyntaxKind.EndOfLineTrivia);
    }

    private static List<SyntaxToken> CollectDistinctTokens(
        SyntaxToken firstToken,
        SyntaxToken lastToken,
        SyntaxToken nextToken)
    {
        var tokens = new List<SyntaxToken>(3) { firstToken };
        if (lastToken != firstToken)
        {
            tokens.Add(lastToken);
        }

        if (nextToken != default && nextToken != firstToken && nextToken != lastToken)
        {
            tokens.Add(nextToken);
        }

        return tokens;
    }

    private static bool TryGetInjectableMethod(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        out MethodDeclarationSyntax? methodDeclaration)
    {
        methodDeclaration = expression.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault();
        if (methodDeclaration is null
            || methodDeclaration.ExplicitInterfaceSpecifier is not null
            || methodDeclaration.Modifiers.Any(SyntaxKind.OverrideKeyword))
        {
            methodDeclaration = null;
            return false;
        }

        if (methodDeclaration.ParameterList.Parameters.Any(static p =>
                p.Default is not null || p.Modifiers.Any(SyntaxKind.ParamsKeyword)))
        {
            methodDeclaration = null;
            return false;
        }

        if (semanticModel.GetDeclaredSymbol(methodDeclaration, cancellationToken) is IMethodSymbol methodSymbol
            && methodSymbol.ContainingType is { } containingType)
        {
            foreach (var iface in containingType.AllInterfaces)
            {
                foreach (var ifaceMember in iface.GetMembers(methodSymbol.Name))
                {
                    if (SymbolEqualityComparer.Default.Equals(
                            containingType.FindImplementationForInterfaceMember(ifaceMember),
                            methodSymbol))
                    {
                        methodDeclaration = null;
                        return false;
                    }
                }
            }
        }

        return true;
    }

    private static string? FindAccessibleSymbolNameOfType(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        INamedTypeSymbol targetType,
        CancellationToken cancellationToken)
    {
        // Exclude the enclosing property/field being evaluated or initialized (for example
        // 'public TimeProvider Clock => TimeProvider.System;' or 'private readonly TimeProvider _clock = TimeProvider.System;')
        // so the fix never rewrites a provider definition into self-recursion or an uninitialized self-reference.
        var excludedSymbols = CollectSelfReferencingSymbols(expression, semanticModel, cancellationToken);
        var isStaticContext = IsInStaticMemberContext(expression);
        string? memberCandidate = null;

        foreach (var symbol in semanticModel.LookupSymbols(expression.SpanStart))
        {
            if (excludedSymbols.Contains(symbol))
            {
                continue;
            }

            ITypeSymbol? symbolType = symbol switch
            {
                IParameterSymbol parameter => parameter.Type,
                ILocalSymbol local => local.Type,
                IFieldSymbol field when !isStaticContext || field.IsStatic => field.Type,
                IPropertySymbol prop when prop.GetMethod is not null && (!isStaticContext || prop.IsStatic) => prop.Type,
                _ => null,
            };

            if (symbolType is null || !IsAssignableTo(symbolType, targetType))
            {
                continue;
            }

            // Prefer narrowest-scope parameters/locals over containing type fields/properties.
            if (symbol is IParameterSymbol or ILocalSymbol)
            {
                return symbol.Name;
            }

            memberCandidate ??= symbol.Name;
        }

        return memberCandidate;
    }

    private static HashSet<ISymbol> CollectSelfReferencingSymbols(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        CancellationToken cancellationToken)
    {
        var excluded = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var enclosing = semanticModel.GetEnclosingSymbol(expression.SpanStart, cancellationToken);
        if (enclosing is not null)
        {
            excluded.Add(enclosing);
            if (enclosing is IMethodSymbol { AssociatedSymbol: { } associated })
            {
                excluded.Add(associated);
            }
        }

        foreach (var ancestor in expression.Ancestors())
        {
            if (ancestor is VariableDeclaratorSyntax declarator
                && semanticModel.GetDeclaredSymbol(declarator, cancellationToken) is { } declaredVar)
            {
                excluded.Add(declaredVar);
            }
            else if (ancestor is PropertyDeclarationSyntax property
                     && semanticModel.GetDeclaredSymbol(property, cancellationToken) is { } declaredProp)
            {
                excluded.Add(declaredProp);
            }
        }

        return excluded;
    }

    private static bool IsInStaticMemberContext(SyntaxNode node)
    {
        foreach (var ancestor in node.Ancestors())
        {
            if (ancestor is BaseMethodDeclarationSyntax method)
            {
                return method.Modifiers.Any(SyntaxKind.StaticKeyword);
            }

            if (ancestor is BasePropertyDeclarationSyntax prop)
            {
                return prop.Modifiers.Any(SyntaxKind.StaticKeyword);
            }

            if (ancestor is BaseFieldDeclarationSyntax field)
            {
                return field.Modifiers.Any(SyntaxKind.StaticKeyword);
            }
        }

        return false;
    }

    private static bool IsAssignableTo(ITypeSymbol type, INamedTypeSymbol targetType)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, targetType))
            {
                return true;
            }
        }

        return false;
    }

    private static TypeSyntax ResolveTimeProviderTypeSyntax(
        MethodDeclarationSyntax methodDeclaration,
        SemanticModel? semanticModel)
    {
        if (semanticModel is not null)
        {
            var resolved = semanticModel.LookupNamespacesAndTypes(methodDeclaration.SpanStart, name: "TimeProvider");
            if (resolved.OfType<INamedTypeSymbol>().Any(static t =>
                    string.Equals(t.ToDisplayString(), "System.TimeProvider", StringComparison.Ordinal)))
            {
                return SyntaxFactory.IdentifierName("TimeProvider");
            }
        }

        return SyntaxFactory.ParseTypeName("global::System.TimeProvider");
    }

    private static string ChooseUniqueParameterName(
        MethodDeclarationSyntax methodDeclaration,
        SemanticModel? semanticModel)
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var param in methodDeclaration.ParameterList.Parameters)
        {
            used.Add(param.Identifier.ValueText);
        }

        if (semanticModel is not null)
        {
            foreach (var symbol in semanticModel.LookupSymbols(methodDeclaration.SpanStart))
            {
                used.Add(symbol.Name);
            }
        }

        foreach (var node in methodDeclaration.DescendantNodes())
        {
            if (node is VariableDeclaratorSyntax v)
            {
                used.Add(v.Identifier.ValueText);
            }
        }

        if (!used.Contains("timeProvider"))
        {
            return "timeProvider";
        }

        var index = 2;
        while (used.Contains(string.Concat("timeProvider", index.ToString(CultureInfo.InvariantCulture))))
        {
            index++;
        }

        return string.Concat("timeProvider", index.ToString(CultureInfo.InvariantCulture));
    }

    private static SyntaxNode? FindSuppressionTarget(ExpressionSyntax expression)
    {
        var statement = expression.Ancestors().OfType<StatementSyntax>().FirstOrDefault();
        if (statement is not null && statement.Parent is BlockSyntax or SwitchSectionSyntax or GlobalStatementSyntax)
        {
            return statement;
        }

        return expression.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault();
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

    private enum TimeProviderReplacementKind
    {
        None = 0,
        DateTimeUtcNow,
        DateTimeNow,
        DateTimeToday,
        DateTimeOffsetUtcNow,
        DateTimeOffsetNow,
        TimeProviderInstance,
        StopwatchGetTimestamp,
        StopwatchGetElapsedTime,
    }
}
