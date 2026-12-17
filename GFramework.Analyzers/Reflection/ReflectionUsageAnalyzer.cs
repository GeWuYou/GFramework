// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Threading;
using GFramework.Analyzers.Configuration;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Reflection;

/// <summary>
///     Enforces a compile-time reflection gate (<c>GF_Reflect_001</c>) on files configured with
///     <c>gframework_reflection.forbid_reflection = true</c> in <c>.editorconfig</c>, blocking runtime reflection,
///     dynamic instantiation, expression compilation, C# <see langword="dynamic" />, and reflection-based
///     <c>System.Text.Json</c> serialization while allowing safe runtime type identity checks and optional embedded
///     resource loading.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ReflectionUsageAnalyzer : DiagnosticAnalyzer
{
    private const string DynamicAlternative =
        "prefer static typing, interfaces, or generics instead of dynamic dispatch";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } =
        [AnalyzerDiagnostics.ForbiddenReflectionUsage, AnalyzerDiagnostics.InvalidConfigurationOption];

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
        startContext.RegisterSyntaxTreeAction(ValidateSyntaxTreeOptions);

        var symbols = new ReflectionKnownSymbols(startContext.Compilation);

        // Scoped to a single Roslyn compilation so cached policies never outlive this analysis pass.
        // Concurrent analysis callbacks share this dictionary safely; simultaneous misses on the same
        // SyntaxTree may redundantly compute an identical pure ReflectionPolicy before TryAdd wins,
        // with no side effects and bounded memory proportional to the compilation's syntax-tree count.
        var policyCache = new ConcurrentDictionary<SyntaxTree, ReflectionPolicy>();

        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, symbols, policyCache),
            OperationKind.Invocation);

        startContext.RegisterOperationAction(
            ctx => AnalyzeMethodReference(ctx, symbols, policyCache),
            OperationKind.MethodReference);

        startContext.RegisterOperationAction(
            ctx => AnalyzePropertyReference(ctx, symbols, policyCache),
            OperationKind.PropertyReference);

        startContext.RegisterOperationAction(
            ctx => AnalyzeObjectCreation(ctx, symbols, policyCache),
            OperationKind.ObjectCreation);

        startContext.RegisterOperationAction(
            ctx => AnalyzeTypeOf(ctx, symbols, policyCache),
            OperationKind.TypeOf);

        startContext.RegisterOperationAction(
            ctx => AnalyzeDynamicOperation(ctx, policyCache),
            OperationKind.DynamicInvocation,
            OperationKind.DynamicMemberReference,
            OperationKind.DynamicIndexerAccess,
            OperationKind.DynamicObjectCreation);

        startContext.RegisterOperationAction(
            ctx => AnalyzeDynamicOperatorOrConversion(ctx, policyCache),
            OperationKind.Conversion,
            OperationKind.Binary,
            OperationKind.Unary,
            OperationKind.CompoundAssignment);

        startContext.RegisterOperationAction(
            ctx => AnalyzeVariableDeclarator(ctx, symbols, policyCache),
            OperationKind.VariableDeclarator);

        startContext.RegisterSymbolAction(
            ctx => AnalyzeSymbol(ctx, symbols, policyCache),
            SymbolKind.NamedType,
            SymbolKind.Field,
            SymbolKind.Property,
            SymbolKind.Method);
    }

    private static void ValidateSyntaxTreeOptions(SyntaxTreeAnalysisContext context)
    {
        var tree = context.Tree;
        var options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(tree);
        if (GeneratedCodeHelper.IsGeneratedCode(tree, options, context.CancellationToken))
        {
            return;
        }

        _ = AnalyzerOptionsReader.ReadNullableBoolean(
            options,
            AnalyzerOptionKeys.ForbidReflection,
            tree,
            context.ReportDiagnostic);
        _ = AnalyzerOptionsReader.ReadNullableBoolean(
            options,
            AnalyzerOptionKeys.AllowEmbeddedResources,
            tree,
            context.ReportDiagnostic);
        _ = AnalyzerOptionsReader.ReadNullableBoolean(
            options,
            AnalyzerOptionKeys.ForbidReflectionJson,
            tree,
            context.ReportDiagnostic);
        _ = AnalyzerOptionsReader.ReadNullableBoolean(
            options,
            AnalyzerOptionKeys.ForbidDynamic,
            tree,
            context.ReportDiagnostic);
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        ReflectionKnownSymbols symbols,
        ConcurrentDictionary<SyntaxTree, ReflectionPolicy> policyCache)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        if (!TryGetActivePolicy(
                invocation.Syntax.SyntaxTree,
                context.Options.AnalyzerConfigOptionsProvider,
                policyCache,
                context.CancellationToken,
                out var policy))
        {
            return;
        }

        if (symbols.TryClassifyForbiddenMethod(invocation.TargetMethod, policy, out var apiDisplay, out var guidance))
        {
            ReportForbiddenReflection(context.ReportDiagnostic, invocation.Syntax.GetLocation(), apiDisplay, guidance);
        }
    }

    private static void AnalyzeMethodReference(
        OperationAnalysisContext context,
        ReflectionKnownSymbols symbols,
        ConcurrentDictionary<SyntaxTree, ReflectionPolicy> policyCache)
    {
        if (context.Operation is not IMethodReferenceOperation methodRef || methodRef.IsImplicit)
        {
            return;
        }

        if (!TryGetActivePolicy(
                methodRef.Syntax.SyntaxTree,
                context.Options.AnalyzerConfigOptionsProvider,
                policyCache,
                context.CancellationToken,
                out var policy))
        {
            return;
        }

        if (symbols.TryClassifyForbiddenMethod(methodRef.Method, policy, out var apiDisplay, out var guidance))
        {
            ReportForbiddenReflection(context.ReportDiagnostic, methodRef.Syntax.GetLocation(), apiDisplay, guidance);
        }
    }

    private static void AnalyzePropertyReference(
        OperationAnalysisContext context,
        ReflectionKnownSymbols symbols,
        ConcurrentDictionary<SyntaxTree, ReflectionPolicy> policyCache)
    {
        if (context.Operation is not IPropertyReferenceOperation propertyRef || propertyRef.IsImplicit)
        {
            return;
        }

        if (!TryGetActivePolicy(
                propertyRef.Syntax.SyntaxTree,
                context.Options.AnalyzerConfigOptionsProvider,
                policyCache,
                context.CancellationToken,
                out var policy))
        {
            return;
        }

        if (symbols.TryClassifyForbiddenProperty(propertyRef.Property, policy, out var apiDisplay, out var guidance))
        {
            ReportForbiddenReflection(context.ReportDiagnostic, propertyRef.Syntax.GetLocation(), apiDisplay, guidance);
        }
    }

    private static void AnalyzeObjectCreation(
        OperationAnalysisContext context,
        ReflectionKnownSymbols symbols,
        ConcurrentDictionary<SyntaxTree, ReflectionPolicy> policyCache)
    {
        if (context.Operation is not IObjectCreationOperation creation || creation.IsImplicit)
        {
            return;
        }

        if (!TryGetActivePolicy(
                creation.Syntax.SyntaxTree,
                context.Options.AnalyzerConfigOptionsProvider,
                policyCache,
                context.CancellationToken,
                out var policy))
        {
            return;
        }

        if (symbols.TryClassifyForbiddenInstantiatedOrTypeOfType(creation.Type, policy, out var apiDisplay, out var guidance))
        {
            ReportForbiddenReflection(context.ReportDiagnostic, creation.Syntax.GetLocation(), apiDisplay, guidance);
        }
    }

    private static void AnalyzeTypeOf(
        OperationAnalysisContext context,
        ReflectionKnownSymbols symbols,
        ConcurrentDictionary<SyntaxTree, ReflectionPolicy> policyCache)
    {
        if (context.Operation is not ITypeOfOperation typeOfOp || typeOfOp.IsImplicit)
        {
            return;
        }

        if (IsInsideAttributeOperation(typeOfOp))
        {
            return;
        }

        if (!TryGetActivePolicy(
                typeOfOp.Syntax.SyntaxTree,
                context.Options.AnalyzerConfigOptionsProvider,
                policyCache,
                context.CancellationToken,
                out var policy))
        {
            return;
        }

        if (symbols.TryClassifyForbiddenInstantiatedOrTypeOfType(typeOfOp.TypeOperand, policy, out var apiDisplay, out var guidance))
        {
            ReportForbiddenReflection(context.ReportDiagnostic, typeOfOp.Syntax.GetLocation(), apiDisplay, guidance);
        }
    }

    private static void AnalyzeDynamicOperation(
        OperationAnalysisContext context,
        ConcurrentDictionary<SyntaxTree, ReflectionPolicy> policyCache)
    {
        var operation = context.Operation;
        if (operation.IsImplicit)
        {
            return;
        }

        if (!TryGetActivePolicy(
                operation.Syntax.SyntaxTree,
                context.Options.AnalyzerConfigOptionsProvider,
                policyCache,
                context.CancellationToken,
                out var policy)
            || !policy.ForbidDynamic)
        {
            return;
        }

        ReportForbiddenReflection(context.ReportDiagnostic, operation.Syntax.GetLocation(), "dynamic", DynamicAlternative);
    }

    private static void AnalyzeDynamicOperatorOrConversion(
        OperationAnalysisContext context,
        ConcurrentDictionary<SyntaxTree, ReflectionPolicy> policyCache)
    {
        var operation = context.Operation;
        if (operation.IsImplicit || !UsesDynamicDispatch(operation))
        {
            return;
        }

        if (!TryGetActivePolicy(
                operation.Syntax.SyntaxTree,
                context.Options.AnalyzerConfigOptionsProvider,
                policyCache,
                context.CancellationToken,
                out var policy)
            || !policy.ForbidDynamic)
        {
            return;
        }

        ReportForbiddenReflection(context.ReportDiagnostic, operation.Syntax.GetLocation(), "dynamic", DynamicAlternative);
    }

    private static bool UsesDynamicDispatch(IOperation operation)
    {
        return operation switch
        {
            IConversionOperation conversion => conversion.Type?.TypeKind == TypeKind.Dynamic
                                               || conversion.Operand.Type?.TypeKind == TypeKind.Dynamic,
            IBinaryOperation binary => binary.Type?.TypeKind == TypeKind.Dynamic
                                       || binary.LeftOperand.Type?.TypeKind == TypeKind.Dynamic
                                       || binary.RightOperand.Type?.TypeKind == TypeKind.Dynamic,
            IUnaryOperation unary => unary.Type?.TypeKind == TypeKind.Dynamic
                                     || unary.Operand.Type?.TypeKind == TypeKind.Dynamic,
            ICompoundAssignmentOperation compound => compound.Type?.TypeKind == TypeKind.Dynamic
                                                     || compound.Target.Type?.TypeKind == TypeKind.Dynamic
                                                     || compound.Value.Type?.TypeKind == TypeKind.Dynamic,
            _ => false,
        };
    }

    private static void AnalyzeVariableDeclarator(
        OperationAnalysisContext context,
        ReflectionKnownSymbols symbols,
        ConcurrentDictionary<SyntaxTree, ReflectionPolicy> policyCache)
    {
        if (context.Operation is not IVariableDeclaratorOperation declarator || declarator.IsImplicit)
        {
            return;
        }

        if (!TryGetActivePolicy(
                declarator.Syntax.SyntaxTree,
                context.Options.AnalyzerConfigOptionsProvider,
                policyCache,
                context.CancellationToken,
                out var policy))
        {
            return;
        }

        var localType = declarator.Symbol.Type;
        var isExplicitType = declarator.Syntax.Parent is VariableDeclarationSyntax declaration && !declaration.Type.IsVar;
        if (!isExplicitType && localType.TypeKind != TypeKind.Dynamic)
        {
            return;
        }

        if (symbols.TryClassifyForbiddenDeclaredType(localType, policy, out var apiDisplay, out var guidance))
        {
            ReportForbiddenReflection(context.ReportDiagnostic, declarator.Syntax.GetLocation(), apiDisplay, guidance);
        }
    }

    private static void AnalyzeSymbol(
        SymbolAnalysisContext context,
        ReflectionKnownSymbols symbols,
        ConcurrentDictionary<SyntaxTree, ReflectionPolicy> policyCache)
    {
        var symbol = context.Symbol;
        if (symbol.IsImplicitlyDeclared || symbol.Locations.IsDefaultOrEmpty)
        {
            return;
        }

        if (symbol is IFieldSymbol field && field.AssociatedSymbol is not null)
        {
            return;
        }

        if (symbol is IMethodSymbol method && method.AssociatedSymbol is not null)
        {
            return;
        }

        AnalyzeAttributes(
            symbol,
            context.Options.AnalyzerConfigOptionsProvider,
            policyCache,
            symbols,
            context.ReportDiagnostic,
            context.CancellationToken);

        AnalyzeSymbolTypes(
            symbol,
            context.Options.AnalyzerConfigOptionsProvider,
            policyCache,
            symbols,
            context.ReportDiagnostic,
            context.CancellationToken);
    }

    private static void AnalyzeAttributes(
        ISymbol symbol,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, ReflectionPolicy> policyCache,
        ReflectionKnownSymbols symbols,
        Action<Diagnostic> reportDiagnostic,
        CancellationToken cancellationToken)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            var attributeTree = attribute.ApplicationSyntaxReference?.SyntaxTree ?? symbol.Locations[0].SourceTree;
            if (attributeTree is null
                || !TryGetActivePolicy(attributeTree, optionsProvider, policyCache, cancellationToken, out var policy))
            {
                continue;
            }

            InspectAttributeArguments(attribute, policy, symbols, reportDiagnostic, cancellationToken, symbol.Locations[0]);
        }
    }

    private static void InspectAttributeArguments(
        AttributeData attribute,
        ReflectionPolicy policy,
        ReflectionKnownSymbols symbols,
        Action<Diagnostic> reportDiagnostic,
        CancellationToken cancellationToken,
        Location fallbackLocation)
    {
        Location? cachedLocation = null;

        Location GetLocation()
        {
            cachedLocation ??= attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation()
                               ?? fallbackLocation;
            return cachedLocation;
        }

        foreach (var argument in attribute.ConstructorArguments)
        {
            InspectTypedConstant(argument, policy, symbols, reportDiagnostic, GetLocation);
        }

        foreach (var namedArgument in attribute.NamedArguments)
        {
            InspectTypedConstant(namedArgument.Value, policy, symbols, reportDiagnostic, GetLocation);
        }
    }

    private static void InspectTypedConstant(
        TypedConstant constant,
        ReflectionPolicy policy,
        ReflectionKnownSymbols symbols,
        Action<Diagnostic> reportDiagnostic,
        Func<Location> locationFactory)
    {
        if (constant.Kind == TypedConstantKind.Type
            && constant.Value is ITypeSymbol typeOperand
            && symbols.TryClassifyForbiddenInstantiatedOrTypeOfType(typeOperand, policy, out var apiDisplay, out var guidance))
        {
            ReportForbiddenReflection(reportDiagnostic, locationFactory(), apiDisplay, guidance);
            return;
        }

        if (constant.Kind == TypedConstantKind.Array && !constant.Values.IsDefaultOrEmpty)
        {
            foreach (var item in constant.Values)
            {
                InspectTypedConstant(item, policy, symbols, reportDiagnostic, locationFactory);
            }
        }
    }

    private static void AnalyzeSymbolTypes(
        ISymbol symbol,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, ReflectionPolicy> policyCache,
        ReflectionKnownSymbols symbols,
        Action<Diagnostic> reportDiagnostic,
        CancellationToken cancellationToken)
    {
        var primaryLocation = symbol.Locations[0];
        var primaryTree = primaryLocation.SourceTree;

        switch (symbol)
        {
            case IFieldSymbol declaredField when primaryTree is not null
                                                 && TryGetActivePolicy(primaryTree, optionsProvider, policyCache, cancellationToken, out var fieldPolicy):
                ReportIfForbiddenDeclaredType(declaredField.Type, primaryLocation, fieldPolicy, symbols, reportDiagnostic);
                break;

            case IPropertySymbol declaredProperty when primaryTree is not null
                                                       && TryGetActivePolicy(primaryTree, optionsProvider, policyCache, cancellationToken, out var propPolicy):
                ReportIfForbiddenDeclaredType(declaredProperty.Type, primaryLocation, propPolicy, symbols, reportDiagnostic);
                break;

            case IMethodSymbol declaredMethod:
                AnalyzeMethodSignatureTypes(declaredMethod, optionsProvider, policyCache, symbols, reportDiagnostic, cancellationToken);
                break;
        }
    }

    private static void AnalyzeMethodSignatureTypes(
        IMethodSymbol declaredMethod,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, ReflectionPolicy> policyCache,
        ReflectionKnownSymbols symbols,
        Action<Diagnostic> reportDiagnostic,
        CancellationToken cancellationToken)
    {
        var methodLocation = declaredMethod.Locations[0];
        if (!declaredMethod.ReturnsVoid
            && methodLocation.SourceTree is not null
            && TryGetActivePolicy(methodLocation.SourceTree, optionsProvider, policyCache, cancellationToken, out var returnPolicy))
        {
            ReportIfForbiddenDeclaredType(declaredMethod.ReturnType, methodLocation, returnPolicy, symbols, reportDiagnostic);
        }

        foreach (var parameter in declaredMethod.Parameters)
        {
            if (parameter.Locations.IsDefaultOrEmpty)
            {
                continue;
            }

            var paramLocation = parameter.Locations[0];
            if (paramLocation.SourceTree is not null
                && TryGetActivePolicy(paramLocation.SourceTree, optionsProvider, policyCache, cancellationToken, out var paramPolicy))
            {
                ReportIfForbiddenDeclaredType(parameter.Type, paramLocation, paramPolicy, symbols, reportDiagnostic);
            }
        }
    }

    private static void ReportIfForbiddenDeclaredType(
        ITypeSymbol type,
        Location location,
        ReflectionPolicy policy,
        ReflectionKnownSymbols symbols,
        Action<Diagnostic> reportDiagnostic)
    {
        if (symbols.TryClassifyForbiddenDeclaredType(type, policy, out var apiDisplay, out var guidance))
        {
            ReportForbiddenReflection(reportDiagnostic, location, apiDisplay, guidance);
        }
    }

    private static bool TryGetActivePolicy(
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, ReflectionPolicy> policyCache,
        CancellationToken cancellationToken,
        out ReflectionPolicy policy)
    {
        if (policyCache.TryGetValue(tree, out policy))
        {
            return policy.ForbidReflection;
        }

        policy = ComputePolicy(tree, optionsProvider, cancellationToken);
        policyCache.TryAdd(tree, policy);
        return policy.ForbidReflection;
    }

    private static ReflectionPolicy ComputePolicy(
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        CancellationToken cancellationToken)
    {
        var options = optionsProvider.GetOptions(tree);
        var forbidReflection = AnalyzerOptionsReader.ReadBoolean(
            options,
            AnalyzerOptionKeys.ForbidReflection,
            defaultValue: false,
            tree,
            reportDiagnostic: null);

        if (!forbidReflection || GeneratedCodeHelper.IsGeneratedCode(tree, options, cancellationToken))
        {
            return default;
        }

        var allowEmbeddedResources = AnalyzerOptionsReader.ReadBoolean(
            options,
            AnalyzerOptionKeys.AllowEmbeddedResources,
            defaultValue: true,
            tree,
            reportDiagnostic: null);

        var forbidReflectionJson = AnalyzerOptionsReader.ReadBoolean(
            options,
            AnalyzerOptionKeys.ForbidReflectionJson,
            defaultValue: true,
            tree,
            reportDiagnostic: null);

        var forbidDynamic = AnalyzerOptionsReader.ReadBoolean(
            options,
            AnalyzerOptionKeys.ForbidDynamic,
            defaultValue: true,
            tree,
            reportDiagnostic: null);

        return new ReflectionPolicy(
            ForbidReflection: true,
            AllowEmbeddedResources: allowEmbeddedResources,
            ForbidReflectionJson: forbidReflectionJson,
            ForbidDynamic: forbidDynamic);
    }

    private static bool IsInsideAttributeOperation(IOperation operation)
    {
        for (var current = operation.Parent; current is not null; current = current.Parent)
        {
            if (current.Kind == OperationKind.Attribute)
            {
                return true;
            }
        }

        return false;
    }

    private static void ReportForbiddenReflection(
        Action<Diagnostic> reportDiagnostic,
        Location location,
        string apiDisplay,
        string guidance)
    {
        reportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.ForbiddenReflectionUsage,
            location,
            apiDisplay,
            guidance));
    }
}
