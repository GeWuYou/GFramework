// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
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

        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, symbols),
            OperationKind.Invocation);

        startContext.RegisterOperationAction(
            ctx => AnalyzeMethodReference(ctx, symbols),
            OperationKind.MethodReference);

        startContext.RegisterOperationAction(
            ctx => AnalyzePropertyReference(ctx, symbols),
            OperationKind.PropertyReference);

        startContext.RegisterOperationAction(
            ctx => AnalyzeObjectCreation(ctx, symbols),
            OperationKind.ObjectCreation);

        startContext.RegisterOperationAction(
            ctx => AnalyzeTypeOf(ctx, symbols),
            OperationKind.TypeOf);

        startContext.RegisterOperationAction(
            AnalyzeDynamicOperation,
            OperationKind.DynamicInvocation,
            OperationKind.DynamicMemberReference,
            OperationKind.DynamicIndexerAccess,
            OperationKind.DynamicObjectCreation);

        startContext.RegisterOperationAction(
            ctx => AnalyzeVariableDeclarator(ctx, symbols),
            OperationKind.VariableDeclarator);

        startContext.RegisterSymbolAction(
            ctx => AnalyzeSymbol(ctx, symbols),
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

    private static void AnalyzeInvocation(OperationAnalysisContext context, ReflectionKnownSymbols symbols)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        if (!TryGetActivePolicy(invocation.Syntax.SyntaxTree, context.Options.AnalyzerConfigOptionsProvider, context.CancellationToken, out var policy))
        {
            return;
        }

        if (symbols.TryClassifyForbiddenMethod(invocation.TargetMethod, policy, out var apiDisplay, out var guidance))
        {
            ReportForbiddenReflection(context.ReportDiagnostic, invocation.Syntax.GetLocation(), apiDisplay, guidance);
        }
    }

    private static void AnalyzeMethodReference(OperationAnalysisContext context, ReflectionKnownSymbols symbols)
    {
        if (context.Operation is not IMethodReferenceOperation methodRef || methodRef.IsImplicit)
        {
            return;
        }

        if (!TryGetActivePolicy(methodRef.Syntax.SyntaxTree, context.Options.AnalyzerConfigOptionsProvider, context.CancellationToken, out var policy))
        {
            return;
        }

        if (symbols.TryClassifyForbiddenMethod(methodRef.Method, policy, out var apiDisplay, out var guidance))
        {
            ReportForbiddenReflection(context.ReportDiagnostic, methodRef.Syntax.GetLocation(), apiDisplay, guidance);
        }
    }

    private static void AnalyzePropertyReference(OperationAnalysisContext context, ReflectionKnownSymbols symbols)
    {
        if (context.Operation is not IPropertyReferenceOperation propertyRef || propertyRef.IsImplicit)
        {
            return;
        }

        if (!TryGetActivePolicy(propertyRef.Syntax.SyntaxTree, context.Options.AnalyzerConfigOptionsProvider, context.CancellationToken, out var policy))
        {
            return;
        }

        if (symbols.TryClassifyForbiddenProperty(propertyRef.Property, policy, out var apiDisplay, out var guidance))
        {
            ReportForbiddenReflection(context.ReportDiagnostic, propertyRef.Syntax.GetLocation(), apiDisplay, guidance);
        }
    }

    private static void AnalyzeObjectCreation(OperationAnalysisContext context, ReflectionKnownSymbols symbols)
    {
        if (context.Operation is not IObjectCreationOperation creation || creation.IsImplicit)
        {
            return;
        }

        if (!TryGetActivePolicy(creation.Syntax.SyntaxTree, context.Options.AnalyzerConfigOptionsProvider, context.CancellationToken, out var policy))
        {
            return;
        }

        if (symbols.TryClassifyForbiddenInstantiatedOrTypeOfType(creation.Type, policy, out var apiDisplay, out var guidance))
        {
            ReportForbiddenReflection(context.ReportDiagnostic, creation.Syntax.GetLocation(), apiDisplay, guidance);
        }
    }

    private static void AnalyzeTypeOf(OperationAnalysisContext context, ReflectionKnownSymbols symbols)
    {
        if (context.Operation is not ITypeOfOperation typeOfOp || typeOfOp.IsImplicit)
        {
            return;
        }

        if (IsInsideAttributeOperation(typeOfOp))
        {
            return;
        }

        if (!TryGetActivePolicy(typeOfOp.Syntax.SyntaxTree, context.Options.AnalyzerConfigOptionsProvider, context.CancellationToken, out var policy))
        {
            return;
        }

        if (symbols.TryClassifyForbiddenInstantiatedOrTypeOfType(typeOfOp.TypeOperand, policy, out var apiDisplay, out var guidance))
        {
            ReportForbiddenReflection(context.ReportDiagnostic, typeOfOp.Syntax.GetLocation(), apiDisplay, guidance);
        }
    }

    private static void AnalyzeDynamicOperation(OperationAnalysisContext context)
    {
        var operation = context.Operation;
        if (operation.IsImplicit)
        {
            return;
        }

        if (!TryGetActivePolicy(operation.Syntax.SyntaxTree, context.Options.AnalyzerConfigOptionsProvider, context.CancellationToken, out var policy)
            || !policy.ForbidDynamic)
        {
            return;
        }

        ReportForbiddenReflection(context.ReportDiagnostic, operation.Syntax.GetLocation(), "dynamic", DynamicAlternative);
    }

    private static void AnalyzeVariableDeclarator(OperationAnalysisContext context, ReflectionKnownSymbols symbols)
    {
        if (context.Operation is not IVariableDeclaratorOperation declarator || declarator.IsImplicit)
        {
            return;
        }

        if (!TryGetActivePolicy(declarator.Syntax.SyntaxTree, context.Options.AnalyzerConfigOptionsProvider, context.CancellationToken, out var policy))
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

    private static void AnalyzeSymbol(SymbolAnalysisContext context, ReflectionKnownSymbols symbols)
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

        var tree = symbol.Locations[0].SourceTree;
        if (tree is null
            || !TryGetActivePolicy(tree, context.Options.AnalyzerConfigOptionsProvider, context.CancellationToken, out var policy))
        {
            return;
        }

        AnalyzeAttributes(symbol, policy, symbols, context.ReportDiagnostic, context.CancellationToken);
        AnalyzeSymbolTypes(symbol, policy, symbols, context.ReportDiagnostic);
    }

    private static void AnalyzeAttributes(
        ISymbol symbol,
        ReflectionPolicy policy,
        ReflectionKnownSymbols symbols,
        Action<Diagnostic> reportDiagnostic,
        CancellationToken cancellationToken)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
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
        ReflectionPolicy policy,
        ReflectionKnownSymbols symbols,
        Action<Diagnostic> reportDiagnostic)
    {
        switch (symbol)
        {
            case IFieldSymbol declaredField:
                ReportIfForbiddenDeclaredType(declaredField.Type, declaredField.Locations[0], policy, symbols, reportDiagnostic);
                break;

            case IPropertySymbol declaredProperty:
                ReportIfForbiddenDeclaredType(declaredProperty.Type, declaredProperty.Locations[0], policy, symbols, reportDiagnostic);
                break;

            case IMethodSymbol declaredMethod:
                if (!declaredMethod.ReturnsVoid)
                {
                    ReportIfForbiddenDeclaredType(declaredMethod.ReturnType, declaredMethod.Locations[0], policy, symbols, reportDiagnostic);
                }

                foreach (var parameter in declaredMethod.Parameters)
                {
                    if (!parameter.Locations.IsDefaultOrEmpty)
                    {
                        ReportIfForbiddenDeclaredType(parameter.Type, parameter.Locations[0], policy, symbols, reportDiagnostic);
                    }
                }

                break;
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
        CancellationToken cancellationToken,
        out ReflectionPolicy policy)
    {
        var options = optionsProvider.GetOptions(tree);
        if (GeneratedCodeHelper.IsGeneratedCode(tree, options, cancellationToken))
        {
            policy = default;
            return false;
        }

        var forbidReflection = AnalyzerOptionsReader.ReadBoolean(
            options,
            AnalyzerOptionKeys.ForbidReflection,
            defaultValue: false,
            tree,
            reportDiagnostic: null);

        if (!forbidReflection)
        {
            policy = default;
            return false;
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

        policy = new ReflectionPolicy(
            ForbidReflection: true,
            AllowEmbeddedResources: allowEmbeddedResources,
            ForbidReflectionJson: forbidReflectionJson,
            ForbidDynamic: forbidDynamic);
        return true;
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
