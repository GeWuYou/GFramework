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
using Microsoft.CodeAnalysis.Text;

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
    private const string CaptureAwaitedStatementTitle = "Await and capture resource lease with 'using var'";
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

        // Case A: Diagnostic targets an inline '.Resource' access on an uncaptured lease producer.
        // Never fall through to statement capture if inline extraction is declined—otherwise an enclosing
        // non-lease call (such as 'if (flag) Show(resources.Acquire<T>(...).Resource);') would be wrapped
        // in 'using var lease = Show(...);'.
        if (FindInlineResourceAccess(root, diagnostic.Location.SourceSpan) is { } memberAccess)
        {
            if (CanExtractInlineResourceAccess(memberAccess, out var containingStatement, out var containingBlock))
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
            }

            return;
        }

        // Case B: Diagnostic targets a standalone expression statement discarding Acquire/AcquireAsync/Retain.
        if (FindDirectLeaseStatement(root, diagnostic.Location.SourceSpan) is not { } statement)
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        var captureMode = ClassifyStatementCaptureMode(statement, semanticModel, context.CancellationToken);
        if (captureMode == StatementCaptureMode.Decline)
        {
            return;
        }

        var title = captureMode == StatementCaptureMode.WrapWithAwait
            ? CaptureAwaitedStatementTitle
            : CaptureStatementTitle;
        context.RegisterCodeFix(
            CodeAction.Create(
                title,
                cancellationToken => CaptureLeaseStatementAsync(
                    context.Document,
                    statement,
                    captureMode == StatementCaptureMode.WrapWithAwait,
                    cancellationToken),
                equivalenceKey: CaptureStatementKey),
            diagnostic);
    }

    private static MemberAccessExpressionSyntax? FindInlineResourceAccess(SyntaxNode root, TextSpan diagnosticSpan)
    {
        var node = root.FindNode(diagnosticSpan, getInnermostNodeForTie: true);
        return node.AncestorsAndSelf()
            .OfType<MemberAccessExpressionSyntax>()
            .FirstOrDefault(m =>
                m.Span == diagnosticSpan
                && string.Equals(m.Name.Identifier.ValueText, "Resource", StringComparison.Ordinal));
    }

    private static ExpressionStatementSyntax? FindDirectLeaseStatement(SyntaxNode root, TextSpan diagnosticSpan)
    {
        var node = root.FindNode(diagnosticSpan, getInnermostNodeForTie: true);
        return node.AncestorsAndSelf()
            .OfType<ExpressionStatementSyntax>()
            .FirstOrDefault(s => s.Span == diagnosticSpan);
    }

    private static bool CanExtractInlineResourceAccess(
        MemberAccessExpressionSyntax memberAccess,
        out StatementSyntax? containingStatement,
        out BlockSyntax? containingBlock)
    {
        containingStatement = memberAccess.Ancestors().OfType<StatementSyntax>().FirstOrDefault();

        // Extracting a 'using var lease' ahead of 'return'/'yield'/'throw' would dispose the lease at block exit
        // immediately after handing its underlying resource to the caller; extracting out of a loop header/condition
        // (while/do/for/foreach) would alter evaluation frequency from per-iteration to once before the loop.
        if (containingStatement is null
            or ReturnStatementSyntax
            or YieldStatementSyntax
            or ThrowStatementSyntax
            or WhileStatementSyntax
            or DoStatementSyntax
            or ForStatementSyntax
            or CommonForEachStatementSyntax
            or SwitchStatementSyntax)
        {
            containingBlock = null;
            return false;
        }

        // Only hoist into an existing enclosing block so we never rewrite control-flow statement structure,
        // and refuse whenever any intermediate expression between '.Resource' and the statement is conditionally
        // evaluated, short-circuited, deferred, or belongs to a nested function/lambda scope.
        containingBlock = containingStatement.Parent as BlockSyntax;
        if (containingBlock is null || HasConditionalOrDeferredAncestor(memberAccess, containingStatement))
        {
            containingBlock = null;
            return false;
        }

        return true;
    }

    private static bool HasConditionalOrDeferredAncestor(
        SyntaxNode expression,
        StatementSyntax stopStatement)
    {
        var current = expression;
        for (var parent = expression.Parent; parent is not null && parent != stopStatement; current = parent, parent = parent.Parent)
        {
            if (IsConditionalOrDeferredBoundary(current, parent))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsConditionalOrDeferredBoundary(SyntaxNode child, SyntaxNode parent)
    {
        return parent switch
        {
            // Ternary branches execute conditionally; only the condition itself runs unconditionally.
            ConditionalExpressionSyntax conditional => child == conditional.WhenTrue || child == conditional.WhenFalse,
            // Short-circuiting and null-coalescing operators skip evaluating their right-hand operand.
            BinaryExpressionSyntax binary when binary.Kind() is SyntaxKind.LogicalAndExpression
                or SyntaxKind.LogicalOrExpression
                or SyntaxKind.CoalesceExpression => child == binary.Right,
            AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.CoalesceAssignmentExpression) =>
                child == assignment.Right,
            ConditionalAccessExpressionSyntax conditionalAccess => child == conditionalAccess.WhenNotNull,
            // Switch expression arms, lambdas, anonymous methods, local functions, and LINQ clauses
            // execute conditionally or are deferred outside the enclosing statement's immediate lifetime.
            SwitchExpressionArmSyntax => true,
            AnonymousFunctionExpressionSyntax => true,
            LocalFunctionStatementSyntax => true,
            QueryClauseSyntax => true,
            QueryContinuationSyntax => true,
            _ => false,
        };
    }

    private static StatementCaptureMode ClassifyStatementCaptureMode(
        ExpressionStatementSyntax statement,
        SemanticModel? semanticModel,
        CancellationToken cancellationToken)
    {
        if (semanticModel is null)
        {
            return StatementCaptureMode.Decline;
        }

        var initializerExpression = UnwrapDiscardAssignment(statement.Expression);
        var type = semanticModel.GetTypeInfo(initializerExpression, cancellationToken).Type;
        if (type is null)
        {
            return StatementCaptureMode.Decline;
        }

        // An unawaited AcquireAsync(...) returns Task<IResourceHandle<T>> or ValueTask<IResourceHandle<T>>.
        // Wrapping an unawaited Task in 'using var' would dispose the Task instead of the resource lease,
        // so only offer the fix when the awaited result is disposable and 'await' is legal at this site
        // (inside an async function and outside lock/unsafe/fixed blocks).
        if (IsAwaitableTaskType(type))
        {
            return IsAwaitableDisposableTaskType(type) && CanAwaitAt(statement)
                ? StatementCaptureMode.WrapWithAwait
                : StatementCaptureMode.Decline;
        }

        // Verify the captured expression actually produces a disposable handle (e.g. IResourceHandle<T>)
        // so we never emit 'using var' around a non-disposable or void expression.
        return ImplementsIDisposable(type)
            ? StatementCaptureMode.Direct
            : StatementCaptureMode.Decline;
    }

    private static bool IsAwaitableTaskType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol named)
        {
            return false;
        }

        var metadataName = named.OriginalDefinition.ToDisplayString();
        return string.Equals(metadataName, "System.Threading.Tasks.Task", StringComparison.Ordinal)
               || string.Equals(metadataName, "System.Threading.Tasks.Task<TResult>", StringComparison.Ordinal)
               || string.Equals(metadataName, "System.Threading.Tasks.ValueTask", StringComparison.Ordinal)
               || string.Equals(metadataName, "System.Threading.Tasks.ValueTask<TResult>", StringComparison.Ordinal);
    }

    private static bool IsAwaitableDisposableTaskType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol { TypeArguments.Length: 1 } named)
        {
            return false;
        }

        var metadataName = named.OriginalDefinition.ToDisplayString();
        var isGenericTask = string.Equals(metadataName, "System.Threading.Tasks.Task<TResult>", StringComparison.Ordinal)
                            || string.Equals(metadataName, "System.Threading.Tasks.ValueTask<TResult>", StringComparison.Ordinal);
        return isGenericTask && ImplementsIDisposable(named.TypeArguments[0]);
    }

    private static bool ImplementsIDisposable(ITypeSymbol type)
    {
        if (string.Equals(type.ToDisplayString(), "System.IDisposable", StringComparison.Ordinal))
        {
            return true;
        }

        foreach (var iface in type.AllInterfaces)
        {
            if (string.Equals(iface.ToDisplayString(), "System.IDisposable", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool CanAwaitAt(SyntaxNode node)
    {
        return TryFindEnclosingAsyncFunction(node, out var enclosingAsyncFunction)
               && !HasEnclosingUnsafeContext(enclosingAsyncFunction);
    }

    private static bool TryFindEnclosingAsyncFunction(SyntaxNode node, out SyntaxNode enclosingAsyncFunction)
    {
        foreach (var ancestor in node.Ancestors())
        {
            switch (ancestor)
            {
                // C# forbids 'await' inside lock statements (CS1996) and unsafe/fixed contexts (CS4034).
                case LockStatementSyntax or UnsafeStatementSyntax or FixedStatementSyntax:
                    enclosingAsyncFunction = null!;
                    return false;
                case AnonymousFunctionExpressionSyntax anonymousFunction:
                    enclosingAsyncFunction = anonymousFunction;
                    return anonymousFunction.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword);
                case LocalFunctionStatementSyntax localFunction:
                    enclosingAsyncFunction = localFunction;
                    return localFunction.Modifiers.Any(SyntaxKind.AsyncKeyword)
                           && !localFunction.Modifiers.Any(SyntaxKind.UnsafeKeyword);
                case MethodDeclarationSyntax method:
                    enclosingAsyncFunction = method;
                    return method.Modifiers.Any(SyntaxKind.AsyncKeyword)
                           && !method.Modifiers.Any(SyntaxKind.UnsafeKeyword);
                case AccessorDeclarationSyntax or BaseMethodDeclarationSyntax:
                    enclosingAsyncFunction = null!;
                    return false;
            }
        }

        enclosingAsyncFunction = null!;
        return false;
    }

    private static bool HasEnclosingUnsafeContext(SyntaxNode enclosingAsyncFunction)
    {
        // An async lambda or local function nested inside an outer unsafe block/member/type still runs in an unsafe
        // context where 'await' is illegal, so reject when any outer ancestor introduces 'unsafe'.
        foreach (var ancestor in enclosingAsyncFunction.Ancestors())
        {
            if (ancestor is UnsafeStatementSyntax
                || (ancestor is LocalFunctionStatementSyntax localFunction
                    && localFunction.Modifiers.Any(SyntaxKind.UnsafeKeyword))
                || (ancestor is MemberDeclarationSyntax member
                    && member.Modifiers.Any(SyntaxKind.UnsafeKeyword)))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<Document> CaptureLeaseStatementAsync(
        Document document,
        ExpressionStatementSyntax statement,
        bool wrapWithAwait,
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
        if (wrapWithAwait)
        {
            initializerExpression = SyntaxFactory.AwaitExpression(
                SyntaxFactory.Token(SyntaxKind.AwaitKeyword).WithTrailingTrivia(SyntaxFactory.Space),
                initializerExpression);
        }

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

    private enum StatementCaptureMode
    {
        Decline = 0,
        Direct,
        WrapWithAwait,
    }
}
