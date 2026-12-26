// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using GFramework.Analyzers.Configuration;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Analyzers.Architecture;

/// <summary>
///     Enforces configurable architectural layer namespace boundaries (<c>GF_Arch_001</c>) declared via
///     <c>gframework_arch.forbidden_namespaces</c> and <c>gframework_arch.allowed_namespaces</c> in <c>.editorconfig</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LayerDependencyAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableArray<OperationKind> CheckedOperations = ImmutableArray.Create(
        OperationKind.Invocation,
        OperationKind.ObjectCreation,
        OperationKind.FieldReference,
        OperationKind.PropertyReference,
        OperationKind.EventReference,
        OperationKind.MethodReference,
        OperationKind.TypeOf,
        OperationKind.SizeOf,
        OperationKind.DefaultValue,
        OperationKind.Conversion,
        OperationKind.VariableDeclarator,
        OperationKind.IsType,
        OperationKind.TypePattern,
        OperationKind.DeclarationPattern,
        OperationKind.RecursivePattern,
        OperationKind.ArrayCreation,
        OperationKind.DelegateCreation,
        OperationKind.CatchClause,
        OperationKind.NameOf,
        OperationKind.LocalFunction,
        OperationKind.AnonymousFunction,
        OperationKind.Attribute);

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } =
        [AnalyzerDiagnostics.ForbiddenNamespaceDependency, AnalyzerDiagnostics.InvalidConfigurationOption];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(OnCompilationStart);
    }

    private static void OnCompilationStart(CompilationStartAnalysisContext startContext)
    {
        // Scoped to a single compilation (released when compilation analysis ends). Per-SyntaxTree .editorconfig
        // options are immutable within a compilation, and concurrent first-read parsing races are benign/idempotent.
        var ruleCache = new ConcurrentDictionary<string, NamespaceRuleSet>(StringComparer.Ordinal);
        var treeRuleCache = new ConcurrentDictionary<SyntaxTree, NamespaceRuleSet>();
        var reportedViolations = new ConcurrentDictionary<(SyntaxTree Tree, TextSpan Span, string Namespace), byte>();

        startContext.RegisterSyntaxTreeAction(
            ctx => ValidateSyntaxTreeOptions(ctx, treeRuleCache, ruleCache));

        startContext.RegisterSyntaxNodeAction(
            ctx => AnalyzeUsingDirective(ctx, treeRuleCache, ruleCache, reportedViolations),
            SyntaxKind.UsingDirective);

        startContext.RegisterSymbolAction(
            ctx => AnalyzeSymbol(ctx, treeRuleCache, ruleCache, reportedViolations),
            SymbolKind.NamedType,
            SymbolKind.Field,
            SymbolKind.Property,
            SymbolKind.Method,
            SymbolKind.Event);

        startContext.RegisterOperationAction(
            ctx => AnalyzeOperation(ctx, treeRuleCache, ruleCache, reportedViolations),
            CheckedOperations);
    }

    private static void ValidateSyntaxTreeOptions(
        SyntaxTreeAnalysisContext context,
        ConcurrentDictionary<SyntaxTree, NamespaceRuleSet> treeRuleCache,
        ConcurrentDictionary<string, NamespaceRuleSet> ruleCache)
    {
        var tree = context.Tree;
        var ruleSet = GetRuleSet(
            tree,
            context.Options.AnalyzerConfigOptionsProvider,
            treeRuleCache,
            ruleCache,
            context.CancellationToken);

        if (ruleSet.InvalidEntries.IsDefaultOrEmpty)
        {
            return;
        }

        foreach (var (OptionKey, InvalidValue) in ruleSet.InvalidEntries)
        {
            AnalyzerOptionsReader.ReportInvalidOption(
                context.ReportDiagnostic,
                tree,
                OptionKey,
                InvalidValue,
                "a valid dot-separated namespace pattern such as 'Godot.*' or '*.Net.*'");
        }
    }

    private static NamespaceRuleSet GetRuleSet(
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, NamespaceRuleSet> treeRuleCache,
        ConcurrentDictionary<string, NamespaceRuleSet> ruleCache,
        CancellationToken cancellationToken)
    {
        if (treeRuleCache.TryGetValue(tree, out var cachedRuleSet))
        {
            return cachedRuleSet;
        }

        var options = optionsProvider.GetOptions(tree);
        NamespaceRuleSet resolved;
        if (GeneratedCodeHelper.IsGeneratedCode(tree, options, cancellationToken))
        {
            resolved = NamespaceRuleSet.Empty;
        }
        else
        {
            options.TryGetValue(AnalyzerOptionKeys.ForbiddenNamespaces, out var rawForbidden);
            options.TryGetValue(AnalyzerOptionKeys.AllowedNamespaces, out var rawAllowed);
            if (string.IsNullOrWhiteSpace(rawForbidden) && string.IsNullOrWhiteSpace(rawAllowed))
            {
                resolved = NamespaceRuleSet.Empty;
            }
            else
            {
                var cacheKey = string.Concat(rawForbidden ?? string.Empty, "\n", rawAllowed ?? string.Empty);
                resolved = ruleCache.GetOrAdd(cacheKey, _ => NamespaceRuleSet.Parse(rawForbidden, rawAllowed));
            }
        }

        treeRuleCache.TryAdd(tree, resolved);
        return resolved;
    }

    private static void AnalyzeUsingDirective(
        SyntaxNodeAnalysisContext context,
        ConcurrentDictionary<SyntaxTree, NamespaceRuleSet> treeRuleCache,
        ConcurrentDictionary<string, NamespaceRuleSet> ruleCache,
        ConcurrentDictionary<(SyntaxTree Tree, TextSpan Span, string Namespace), byte> reportedViolations)
    {
        if (context.Node is not UsingDirectiveSyntax usingDirective || usingDirective.Name is null)
        {
            return;
        }

        var tree = usingDirective.SyntaxTree;
        var ruleSet = GetRuleSet(
            tree,
            context.Options.AnalyzerConfigOptionsProvider,
            treeRuleCache,
            ruleCache,
            context.CancellationToken);

        if (!ruleSet.HasForbiddenPatterns)
        {
            return;
        }

        var targetSymbol = context.SemanticModel.GetSymbolInfo(usingDirective.Name, context.CancellationToken).Symbol;
        var namespaces = new HashSet<string>(StringComparer.Ordinal);
        if (targetSymbol is INamespaceSymbol namespaceSymbol)
        {
            var fullName = SymbolAnalysisHelper.GetFullNamespace(namespaceSymbol);
            if (fullName.Length > 0)
            {
                namespaces.Add(fullName);
            }
        }
        else if (targetSymbol is ITypeSymbol typeSymbol)
        {
            SymbolAnalysisHelper.CollectTypeNamespaces(typeSymbol, namespaces);
        }

        ReportForbiddenNamespaces(
            namespaces,
            ruleSet,
            usingDirective.Name.GetLocation(),
            context.ReportDiagnostic,
            reportedViolations);
    }

    private static void AnalyzeSymbol(
        SymbolAnalysisContext context,
        ConcurrentDictionary<SyntaxTree, NamespaceRuleSet> treeRuleCache,
        ConcurrentDictionary<string, NamespaceRuleSet> ruleCache,
        ConcurrentDictionary<(SyntaxTree Tree, TextSpan Span, string Namespace), byte> reportedViolations)
    {
        var symbol = context.Symbol;
        if (symbol.IsImplicitlyDeclared || symbol.Locations.IsDefaultOrEmpty)
        {
            return;
        }

        if (symbol is IMethodSymbol method && method.AssociatedSymbol is not null)
        {
            return;
        }

        var namespaces = new HashSet<string>(StringComparer.Ordinal);
        CollectSymbolSignatureNamespaces(symbol, namespaces);
        if (namespaces.Count == 0)
        {
            return;
        }

        foreach (var location in symbol.Locations)
        {
            var tree = location.SourceTree;
            if (tree is null)
            {
                continue;
            }

            var ruleSet = GetRuleSet(
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                treeRuleCache,
                ruleCache,
                context.CancellationToken);

            if (!ruleSet.HasForbiddenPatterns)
            {
                continue;
            }

            ReportForbiddenNamespaces(namespaces, ruleSet, location, context.ReportDiagnostic, reportedViolations);
        }
    }

    private static void AnalyzeOperation(
        OperationAnalysisContext context,
        ConcurrentDictionary<SyntaxTree, NamespaceRuleSet> treeRuleCache,
        ConcurrentDictionary<string, NamespaceRuleSet> ruleCache,
        ConcurrentDictionary<(SyntaxTree Tree, TextSpan Span, string Namespace), byte> reportedViolations)
    {
        var operation = context.Operation;
        if (operation.IsImplicit)
        {
            return;
        }

        var syntax = operation.Syntax;
        var tree = syntax.SyntaxTree;
        var ruleSet = GetRuleSet(
            tree,
            context.Options.AnalyzerConfigOptionsProvider,
            treeRuleCache,
            ruleCache,
            context.CancellationToken);

        if (!ruleSet.HasForbiddenPatterns)
        {
            return;
        }

        var namespaces = new HashSet<string>(StringComparer.Ordinal);
        CollectOperationNamespaces(operation, namespaces);
        if (namespaces.Count == 0)
        {
            return;
        }

        ReportForbiddenNamespaces(
            namespaces,
            ruleSet,
            syntax.GetLocation(),
            context.ReportDiagnostic,
            reportedViolations);
    }

    private static void CollectSymbolSignatureNamespaces(ISymbol symbol, HashSet<string> namespaces)
    {
        switch (symbol)
        {
            case INamedTypeSymbol namedType:
                CollectNamedTypeNamespaces(namedType, namespaces);
                break;

            case IFieldSymbol field:
                SymbolAnalysisHelper.CollectTypeNamespaces(field.Type, namespaces);
                break;

            case IPropertySymbol property:
                SymbolAnalysisHelper.CollectTypeNamespaces(property.Type, namespaces);
                foreach (var parameter in property.Parameters)
                {
                    SymbolAnalysisHelper.CollectTypeNamespaces(parameter.Type, namespaces);
                }

                break;

            case IEventSymbol eventSymbol:
                SymbolAnalysisHelper.CollectTypeNamespaces(eventSymbol.Type, namespaces);
                break;

            case IMethodSymbol method:
                CollectMethodSignatureNamespaces(method, namespaces);
                break;
        }
    }

    private static void CollectNamedTypeNamespaces(INamedTypeSymbol namedType, HashSet<string> namespaces)
    {
        SymbolAnalysisHelper.CollectTypeNamespaces(namedType.BaseType, namespaces);
        foreach (var iface in namedType.Interfaces)
        {
            SymbolAnalysisHelper.CollectTypeNamespaces(iface, namespaces);
        }

        CollectTypeParameterConstraintNamespaces(namedType.TypeParameters, namespaces);
        if (namedType.DelegateInvokeMethod is { } delegateInvoke)
        {
            CollectMethodSignatureNamespaces(delegateInvoke, namespaces);
        }
    }

    private static void CollectMethodSignatureNamespaces(IMethodSymbol method, HashSet<string> namespaces)
    {
        SymbolAnalysisHelper.CollectTypeNamespaces(method.ReturnType, namespaces);
        foreach (var parameter in method.Parameters)
        {
            SymbolAnalysisHelper.CollectTypeNamespaces(parameter.Type, namespaces);
        }

        CollectTypeParameterConstraintNamespaces(method.TypeParameters, namespaces);
    }

    private static void CollectTypeParameterConstraintNamespaces(
        ImmutableArray<ITypeParameterSymbol> typeParameters,
        HashSet<string> namespaces)
    {
        foreach (var typeParameter in typeParameters)
        {
            foreach (var constraint in typeParameter.ConstraintTypes)
            {
                SymbolAnalysisHelper.CollectTypeNamespaces(constraint, namespaces);
            }
        }
    }

    private static void CollectOperationNamespaces(IOperation operation, HashSet<string> namespaces)
    {
        if (CollectExpressionOperationNamespaces(operation, namespaces))
        {
            return;
        }

        CollectPatternAndDeclarationOperationNamespaces(operation, namespaces);
    }

    private static bool CollectExpressionOperationNamespaces(IOperation operation, HashSet<string> namespaces)
    {
        switch (operation)
        {
            case IInvocationOperation invocation:
                SymbolAnalysisHelper.CollectTypeNamespaces(invocation.TargetMethod.ContainingType, namespaces);
                foreach (var typeArg in invocation.TargetMethod.TypeArguments)
                {
                    SymbolAnalysisHelper.CollectTypeNamespaces(typeArg, namespaces);
                }

                SymbolAnalysisHelper.CollectTypeNamespaces(invocation.Type, namespaces);
                return true;

            case IObjectCreationOperation creation:
                SymbolAnalysisHelper.CollectTypeNamespaces(creation.Type, namespaces);
                return true;

            case IMemberReferenceOperation memberReference:
                SymbolAnalysisHelper.CollectTypeNamespaces(memberReference.Member.ContainingType, namespaces);
                SymbolAnalysisHelper.CollectTypeNamespaces(memberReference.Type, namespaces);
                return true;

            case ITypeOfOperation typeOfOperation:
                SymbolAnalysisHelper.CollectTypeNamespaces(typeOfOperation.TypeOperand, namespaces);
                return true;

            case ISizeOfOperation sizeOfOperation:
                SymbolAnalysisHelper.CollectTypeNamespaces(sizeOfOperation.TypeOperand, namespaces);
                return true;

            case IDefaultValueOperation defaultValue:
                SymbolAnalysisHelper.CollectTypeNamespaces(defaultValue.Type, namespaces);
                return true;

            case IConversionOperation conversion:
                SymbolAnalysisHelper.CollectTypeNamespaces(conversion.Type, namespaces);
                return true;

            case IArrayCreationOperation arrayCreation:
                SymbolAnalysisHelper.CollectTypeNamespaces(arrayCreation.Type, namespaces);
                return true;

            case IDelegateCreationOperation delegateCreation:
                SymbolAnalysisHelper.CollectTypeNamespaces(delegateCreation.Type, namespaces);
                return true;

            case INameOfOperation nameOfOperation:
                SymbolAnalysisHelper.CollectTypeNamespaces(nameOfOperation.Argument.Type, namespaces);
                return true;

            default:
                return false;
        }
    }

    private static void CollectPatternAndDeclarationOperationNamespaces(IOperation operation, HashSet<string> namespaces)
    {
        switch (operation)
        {
            case IVariableDeclaratorOperation declarator:
                SymbolAnalysisHelper.CollectTypeNamespaces(declarator.Symbol.Type, namespaces);
                break;

            case IIsTypeOperation isType:
                SymbolAnalysisHelper.CollectTypeNamespaces(isType.TypeOperand, namespaces);
                break;

            case ITypePatternOperation typePattern:
                SymbolAnalysisHelper.CollectTypeNamespaces(typePattern.MatchedType, namespaces);
                break;

            case IDeclarationPatternOperation declarationPattern:
                SymbolAnalysisHelper.CollectTypeNamespaces(declarationPattern.MatchedType, namespaces);
                if (declarationPattern.DeclaredSymbol is ILocalSymbol declaredLocal)
                {
                    SymbolAnalysisHelper.CollectTypeNamespaces(declaredLocal.Type, namespaces);
                }

                break;

            case IRecursivePatternOperation recursivePattern:
                SymbolAnalysisHelper.CollectTypeNamespaces(recursivePattern.MatchedType, namespaces);
                break;

            case ICatchClauseOperation catchClause:
                if (catchClause.ExceptionDeclarationOrExpression is not null
                    || catchClause.Syntax is CatchClauseSyntax { Declaration: not null })
                {
                    SymbolAnalysisHelper.CollectTypeNamespaces(catchClause.ExceptionType, namespaces);
                }

                break;

            case ILocalFunctionOperation localFunction:
                CollectMethodSignatureNamespaces(localFunction.Symbol, namespaces);
                break;

            case IAnonymousFunctionOperation anonymousFunction:
                CollectMethodSignatureNamespaces(anonymousFunction.Symbol, namespaces);
                break;

            case IAttributeOperation attribute:
                SymbolAnalysisHelper.CollectTypeNamespaces(attribute.Operation?.Type, namespaces);
                break;
        }
    }

    private static void ReportForbiddenNamespaces(
        HashSet<string> namespaces,
        NamespaceRuleSet ruleSet,
        Location location,
        Action<Diagnostic> reportDiagnostic,
        ConcurrentDictionary<(SyntaxTree Tree, TextSpan Span, string Namespace), byte> reportedViolations)
    {
        var tree = location.SourceTree;
        if (tree is null)
        {
            return;
        }

        foreach (var ns in namespaces)
        {
            if (ruleSet.TryGetForbiddenPattern(ns, out var matchedPattern)
                && reportedViolations.TryAdd((tree, location.SourceSpan, ns), 0))
            {
                reportDiagnostic(Diagnostic.Create(
                    AnalyzerDiagnostics.ForbiddenNamespaceDependency,
                    location,
                    ns,
                    matchedPattern));
            }
        }
    }
}
