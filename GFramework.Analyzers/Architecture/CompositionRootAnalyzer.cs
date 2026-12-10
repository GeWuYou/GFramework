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
        var compilation = startContext.Compilation;
        var symbols = new KnownSymbols(compilation);
        if (symbols.ServiceProvider is null && symbols.IArchitecture is null)
        {
            return;
        }

        var reportedConfigTrees = new ConcurrentDictionary<SyntaxTree, byte>();

        startContext.RegisterOperationAction(
            ctx => AnalyzePropertyReference(ctx, symbols, reportedConfigTrees),
            OperationKind.PropertyReference);

        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, symbols, reportedConfigTrees),
            OperationKind.Invocation);

        startContext.RegisterSymbolAction(
            ctx => AnalyzeMemberSymbol(ctx, symbols, reportedConfigTrees),
            SymbolKind.Field,
            SymbolKind.Property,
            SymbolKind.Method);
    }

    private static void AnalyzePropertyReference(
        OperationAnalysisContext context,
        KnownSymbols symbols,
        ConcurrentDictionary<SyntaxTree, byte> reportedConfigTrees)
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
                context.ReportDiagnostic,
                reportedConfigTrees,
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
        ConcurrentDictionary<SyntaxTree, byte> reportedConfigTrees)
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
                context.ReportDiagnostic,
                reportedConfigTrees,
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
        ConcurrentDictionary<SyntaxTree, byte> reportedConfigTrees)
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
                context.ReportDiagnostic,
                reportedConfigTrees,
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
        Action<Diagnostic> reportDiagnostic,
        ConcurrentDictionary<SyntaxTree, byte> reportedConfigTrees,
        CancellationToken cancellationToken)
    {
        var options = optionsProvider.GetOptions(tree);
        if (GeneratedCodeHelper.IsGeneratedCode(tree, options, cancellationToken))
        {
            return true;
        }

        Action<Diagnostic>? configReporter = reportedConfigTrees.TryAdd(tree, 0) ? reportDiagnostic : null;
        var isCompositionRootFile = AnalyzerOptionsReader.ReadBoolean(
            options,
            AnalyzerOptionKeys.CompositionRoot,
            defaultValue: false,
            tree,
            configReporter);

        var enforceOverride = AnalyzerOptionsReader.ReadNullableBoolean(
            options,
            AnalyzerOptionKeys.EnforceCompositionRoot,
            tree,
            configReporter);

        if (isCompositionRootFile)
        {
            return true;
        }

        if (enforceOverride.HasValue)
        {
            if (!enforceOverride.Value)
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
