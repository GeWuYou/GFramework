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
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Architecture;

/// <summary>
///     Guards the GFramework composition-root boundary (<c>GF_Arch_002</c>) by forbidding access to
///     <c>IArchitecture.Services</c> and injection or resolution of DI container abstractions outside
///     composition roots.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CompositionRootAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableHashSet<string> ContainerResolutionMethodNames =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "GetService",
            "GetRequiredService",
            "GetKeyedService",
            "GetRequiredKeyedService",
            "GetServices",
            "GetKeyedServices",
            "CreateScope",
            "CreateAsyncScope");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } =
        [AnalyzerDiagnostics.ServiceLocatorOutsideCompositionRoot, AnalyzerDiagnostics.InvalidConfigurationOption];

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
        var treeCaches = new TreeAnalysisCaches();

        startContext.RegisterSyntaxTreeAction(ctx => ValidateSyntaxTreeOptions(ctx, treeCaches));

        var compilation = startContext.Compilation;
        var symbols = new KnownSymbols(compilation);
        if (symbols.ServiceProvider is null && symbols.IArchitecture is null)
        {
            return;
        }

        startContext.RegisterOperationAction(
            ctx => AnalyzePropertyReference(ctx, symbols, treeCaches),
            OperationKind.PropertyReference);

        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, symbols, treeCaches),
            OperationKind.Invocation);

        startContext.RegisterSymbolAction(
            ctx => AnalyzeMemberSymbol(ctx, symbols, treeCaches),
            SymbolKind.Field,
            SymbolKind.Property,
            SymbolKind.Method);
    }

    private static void ValidateSyntaxTreeOptions(
        SyntaxTreeAnalysisContext context,
        TreeAnalysisCaches treeCaches)
    {
        var tree = context.Tree;
        var optionsProvider = context.Options.AnalyzerConfigOptionsProvider;
        if (GeneratedCodeHelper.IsGeneratedCode(tree, optionsProvider, treeCaches.GeneratedTrees, context.CancellationToken))
        {
            return;
        }

        var options = optionsProvider.GetOptions(tree);
        _ = AnalyzerOptionsReader.ReadNullableBoolean(
            options,
            AnalyzerOptionKeys.CompositionRoot,
            tree,
            context.ReportDiagnostic);
        _ = AnalyzerOptionsReader.ReadNullableBoolean(
            options,
            AnalyzerOptionKeys.EnforceCompositionRoot,
            tree,
            context.ReportDiagnostic);
    }

    private static void AnalyzePropertyReference(
        OperationAnalysisContext context,
        KnownSymbols symbols,
        TreeAnalysisCaches treeCaches)
    {
        if (context.Operation is not IPropertyReferenceOperation propertyRef || propertyRef.IsImplicit)
        {
            return;
        }

        if (!SymbolAnalysisHelper.ImplementsInterfaceProperty(propertyRef.Property, symbols.IArchitecture, "Services"))
        {
            return;
        }

        var tree = propertyRef.Syntax.SyntaxTree;
        if (IsAllowed(
                context.ContainingSymbol,
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                symbols,
                treeCaches,
                context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.ServiceLocatorOutsideCompositionRoot,
            propertyRef.Syntax.GetLocation(),
            "accessing 'IArchitecture.Services'"));
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        KnownSymbols symbols,
        TreeAnalysisCaches treeCaches)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        var targetMethod = invocation.TargetMethod;
        if (!ContainerResolutionMethodNames.Contains(targetMethod.Name))
        {
            return;
        }

        if (!IsContainerReceiver(invocation, symbols))
        {
            return;
        }

        var tree = invocation.Syntax.SyntaxTree;
        if (IsAllowed(
                context.ContainingSymbol,
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                symbols,
                treeCaches,
                context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.ServiceLocatorOutsideCompositionRoot,
            invocation.Syntax.GetLocation(),
            string.Concat("resolving services via '", targetMethod.Name, "'")));
    }

    private static void AnalyzeMemberSymbol(
        SymbolAnalysisContext context,
        KnownSymbols symbols,
        TreeAnalysisCaches treeCaches)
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
        if (tree is null)
        {
            return;
        }

        if (IsAllowed(
                symbol,
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                symbols,
                treeCaches,
                context.CancellationToken))
        {
            return;
        }

        switch (symbol)
        {
            case IFieldSymbol declaredField when symbols.IsContainerType(declaredField.Type):
                ReportMemberContainerDependency(context.ReportDiagnostic, declaredField.Locations[0], declaredField.Type);
                break;

            case IPropertySymbol declaredProperty when symbols.IsContainerType(declaredProperty.Type):
                ReportMemberContainerDependency(context.ReportDiagnostic, declaredProperty.Locations[0], declaredProperty.Type);
                break;

            case IMethodSymbol declaredMethod:
                foreach (var parameter in declaredMethod.Parameters)
                {
                    if (symbols.IsContainerType(parameter.Type) && !parameter.Locations.IsDefaultOrEmpty)
                    {
                        ReportMemberContainerDependency(context.ReportDiagnostic, parameter.Locations[0], parameter.Type);
                    }
                }

                break;
        }
    }

    private static bool IsAllowed(
        ISymbol? enclosingSymbol,
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        KnownSymbols symbols,
        TreeAnalysisCaches treeCaches,
        CancellationToken cancellationToken)
    {
        var policy = GetFilePolicy(tree, optionsProvider, treeCaches, cancellationToken);
        if (policy.IsGenerated || policy.IsCompositionRootFile)
        {
            return true;
        }

        if (policy.EnforceOverride.HasValue)
        {
            if (!policy.EnforceOverride.Value)
            {
                return true;
            }
        }
        else if (symbols.IArchitecture is null)
        {
            return true;
        }

        if (enclosingSymbol is null)
        {
            return false;
        }

        var containingType = enclosingSymbol as INamedTypeSymbol ?? enclosingSymbol.ContainingType;
        if (symbols.IsCompositionRootType(containingType))
        {
            return true;
        }

        var enclosingMethod = enclosingSymbol as IMethodSymbol;
        if (enclosingMethod is not null && symbols.IsServiceCollectionExtensionMethod(enclosingMethod))
        {
            return true;
        }

        return false;
    }

    private static FilePolicy GetFilePolicy(
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        TreeAnalysisCaches treeCaches,
        CancellationToken cancellationToken)
    {
        if (treeCaches.FilePolicies.TryGetValue(tree, out var cached))
        {
            return cached;
        }

        if (GeneratedCodeHelper.IsGeneratedCode(tree, optionsProvider, treeCaches.GeneratedTrees, cancellationToken))
        {
            var generatedPolicy = new FilePolicy(IsGenerated: true, IsCompositionRootFile: false, EnforceOverride: null);
            treeCaches.FilePolicies.TryAdd(tree, generatedPolicy);
            return generatedPolicy;
        }

        var options = optionsProvider.GetOptions(tree);
        var isCompositionRootFile = AnalyzerOptionsReader.ReadBoolean(
            options,
            AnalyzerOptionKeys.CompositionRoot,
            defaultValue: false,
            tree,
            reportDiagnostic: null);

        var enforceOverride = AnalyzerOptionsReader.ReadNullableBoolean(
            options,
            AnalyzerOptionKeys.EnforceCompositionRoot,
            tree,
            reportDiagnostic: null);

        var resolved = new FilePolicy(IsGenerated: false, isCompositionRootFile, enforceOverride);
        treeCaches.FilePolicies.TryAdd(tree, resolved);
        return resolved;
    }

    private sealed class TreeAnalysisCaches
    {
        /// <summary>Gets the per-compilation generated-code syntax-tree cache.</summary>
        public ConcurrentDictionary<SyntaxTree, bool> GeneratedTrees { get; } = new();

        /// <summary>Gets the per-compilation composition-root file-policy cache.</summary>
        public ConcurrentDictionary<SyntaxTree, FilePolicy> FilePolicies { get; } = new();
    }

    private readonly record struct FilePolicy(
        bool IsGenerated,
        bool IsCompositionRootFile,
        bool? EnforceOverride);

    private static bool IsContainerReceiver(IInvocationOperation invocation, KnownSymbols symbols)
    {
        if (invocation.Instance is not null)
        {
            return symbols.IsContainerType(invocation.Instance.Type);
        }

        if (invocation.TargetMethod.IsExtensionMethod && invocation.Arguments.Length > 0)
        {
            return symbols.IsContainerType(invocation.Arguments[0].Value.Type);
        }

        return false;
    }

    private static void ReportMemberContainerDependency(
        Action<Diagnostic> reportDiagnostic,
        Location location,
        ITypeSymbol containerType)
    {
        reportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.ServiceLocatorOutsideCompositionRoot,
            location,
            string.Concat("depending on '", containerType.Name, "'")));
    }

    private sealed class KnownSymbols(Compilation compilation)
    {
        public INamedTypeSymbol? IArchitecture
        {
            get;
        } = compilation.GetTypeByMetadataName("GFramework.Core.Abstractions.Architectures.IArchitecture");

        public INamedTypeSymbol? ArchitectureBase
        {
            get;
        } = compilation.GetTypeByMetadataName("GFramework.Core.Architectures.Architecture");

        public INamedTypeSymbol? IArchitectureModule
        {
            get;
        } = compilation.GetTypeByMetadataName("GFramework.Core.Abstractions.Architectures.IArchitectureModule");

        public INamedTypeSymbol? IAsyncArchitectureHost
        {
            get;
        } = compilation.GetTypeByMetadataName("GFramework.Core.Abstractions.Architectures.IAsyncArchitectureHost");

        public INamedTypeSymbol? ServiceProvider
        {
            get;
        } = compilation.GetTypeByMetadataName("System.IServiceProvider");

        public INamedTypeSymbol? ServiceScopeFactory
        {
            get;
        } = compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.IServiceScopeFactory");

        public INamedTypeSymbol? KeyedServiceProvider
        {
            get;
        } = compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.IKeyedServiceProvider");

        public INamedTypeSymbol? ServiceCollection
        {
            get;
        } = compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.IServiceCollection");

        public bool IsContainerType(ITypeSymbol? type)
        {
            return SymbolAnalysisHelper.DerivesFromOrImplements(type, ServiceProvider)
                   || SymbolAnalysisHelper.DerivesFromOrImplements(type, ServiceScopeFactory)
                   || SymbolAnalysisHelper.DerivesFromOrImplements(type, KeyedServiceProvider);
        }

        public bool IsCompositionRootType(INamedTypeSymbol? type)
        {
            return SymbolAnalysisHelper.DerivesFromOrImplements(type, ArchitectureBase)
                   || SymbolAnalysisHelper.DerivesFromOrImplements(type, IArchitectureModule)
                   || SymbolAnalysisHelper.DerivesFromOrImplements(type, IAsyncArchitectureHost);
        }

        public bool IsServiceCollectionExtensionMethod(IMethodSymbol method)
        {
            return ServiceCollection is not null
                   && method.IsExtensionMethod
                   && method.Parameters.Length > 0
                   && SymbolAnalysisHelper.DerivesFromOrImplements(method.Parameters[0].Type, ServiceCollection);
        }
    }
}
