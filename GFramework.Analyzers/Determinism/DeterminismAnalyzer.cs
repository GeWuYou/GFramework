// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Immutable;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Determinism;

/// <summary>
///     Opt-in analyzer (<c>GF_Det_001</c>, disabled by default) flagging non-deterministic wall-clock, random,
///     and GUID APIs in simulation or lockstep layers.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DeterminismAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.NonDeterministicApiUsage];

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
        var symbols = KnownDeterminismSymbols.Create(startContext.Compilation);
        if (!symbols.HasAny)
        {
            return;
        }

        startContext.RegisterOperationAction(ctx => AnalyzeObjectCreation(ctx, symbols), OperationKind.ObjectCreation);
        startContext.RegisterOperationAction(ctx => AnalyzePropertyReference(ctx, symbols), OperationKind.PropertyReference);
        startContext.RegisterOperationAction(ctx => AnalyzeInvocation(ctx, symbols), OperationKind.Invocation);
        startContext.RegisterOperationAction(ctx => AnalyzeMethodReference(ctx, symbols), OperationKind.MethodReference);
    }

    private static void AnalyzeObjectCreation(OperationAnalysisContext context, KnownDeterminismSymbols symbols)
    {
        if (context.Operation is not IObjectCreationOperation creation || creation.IsImplicit)
        {
            return;
        }

        if (symbols.Random is not null && SymbolEqualityComparer.Default.Equals(creation.Type, symbols.Random))
        {
            ReportIfNotGenerated(context, creation.Syntax, "System.Random");
        }
    }

    private static void AnalyzePropertyReference(OperationAnalysisContext context, KnownDeterminismSymbols symbols)
    {
        if (context.Operation is not IPropertyReferenceOperation propRef
            || propRef.IsImplicit
            || IsInsideNameOf(propRef))
        {
            return;
        }

        var prop = propRef.Property;
        var containing = prop.ContainingType;
        if (IsForbiddenProperty(containing, prop.Name, symbols))
        {
            ReportIfNotGenerated(context, propRef.Syntax, containing.Name + "." + prop.Name);
        }
    }

    private static void AnalyzeInvocation(OperationAnalysisContext context, KnownDeterminismSymbols symbols)
    {
        if (context.Operation is not IInvocationOperation invocation
            || invocation.IsImplicit
            || IsInsideNameOf(invocation))
        {
            return;
        }

        if (TryGetForbiddenMethodName(invocation.TargetMethod, symbols, out var apiName))
        {
            ReportIfNotGenerated(context, invocation.Syntax, apiName);
        }
    }

    private static void AnalyzeMethodReference(OperationAnalysisContext context, KnownDeterminismSymbols symbols)
    {
        if (context.Operation is not IMethodReferenceOperation methodRef
            || methodRef.IsImplicit
            || IsInsideNameOf(methodRef))
        {
            return;
        }

        if (TryGetForbiddenMethodName(methodRef.Method, symbols, out var apiName))
        {
            ReportIfNotGenerated(context, methodRef.Syntax, apiName);
        }
    }

    private static bool TryGetForbiddenMethodName(
        IMethodSymbol method,
        KnownDeterminismSymbols symbols,
        out string apiName)
    {
        var containing = method.ContainingType;
        if (symbols.Guid is not null
            && SymbolEqualityComparer.Default.Equals(containing, symbols.Guid)
            && string.Equals(method.Name, "NewGuid", StringComparison.Ordinal))
        {
            apiName = "Guid.NewGuid";
            return true;
        }

        if (symbols.Stopwatch is not null
            && SymbolEqualityComparer.Default.Equals(containing, symbols.Stopwatch)
            && string.Equals(method.Name, "GetTimestamp", StringComparison.Ordinal))
        {
            apiName = "Stopwatch.GetTimestamp";
            return true;
        }

        apiName = string.Empty;
        return false;
    }

    private static bool IsInsideNameOf(IOperation operation)
    {
        for (var current = operation.Parent; current is not null; current = current.Parent)
        {
            if (current is INameOfOperation)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsForbiddenProperty(INamedTypeSymbol containing, string name, KnownDeterminismSymbols symbols)
    {
        if (symbols.Random is not null
            && SymbolEqualityComparer.Default.Equals(containing, symbols.Random)
            && string.Equals(name, "Shared", StringComparison.Ordinal))
        {
            return true;
        }

        if (symbols.DateTime is not null
            && SymbolEqualityComparer.Default.Equals(containing, symbols.DateTime)
            && (string.Equals(name, "Now", StringComparison.Ordinal)
                || string.Equals(name, "UtcNow", StringComparison.Ordinal)
                || string.Equals(name, "Today", StringComparison.Ordinal)))
        {
            return true;
        }

        if (symbols.DateTimeOffset is not null
            && SymbolEqualityComparer.Default.Equals(containing, symbols.DateTimeOffset)
            && (string.Equals(name, "Now", StringComparison.Ordinal)
                || string.Equals(name, "UtcNow", StringComparison.Ordinal)))
        {
            return true;
        }

        return symbols.Environment is not null
            && SymbolEqualityComparer.Default.Equals(containing, symbols.Environment)
            && (string.Equals(name, "TickCount", StringComparison.Ordinal)
                || string.Equals(name, "TickCount64", StringComparison.Ordinal));
    }

    private static void ReportIfNotGenerated(OperationAnalysisContext context, SyntaxNode syntax, string apiName)
    {
        var tree = syntax.SyntaxTree;
        var options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(tree);
        if (GeneratedCodeHelper.IsGeneratedCode(tree, options, context.CancellationToken))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.NonDeterministicApiUsage,
            syntax.GetLocation(),
            apiName));
    }

    private sealed class KnownDeterminismSymbols
    {
        private KnownDeterminismSymbols(
            INamedTypeSymbol? random,
            INamedTypeSymbol? dateTime,
            INamedTypeSymbol? dateTimeOffset,
            INamedTypeSymbol? guid,
            INamedTypeSymbol? environment,
            INamedTypeSymbol? stopwatch)
        {
            Random = random;
            DateTime = dateTime;
            DateTimeOffset = dateTimeOffset;
            Guid = guid;
            Environment = environment;
            Stopwatch = stopwatch;
        }

        public INamedTypeSymbol? Random
        {
            get;
        }

        public INamedTypeSymbol? DateTime
        {
            get;
        }

        public INamedTypeSymbol? DateTimeOffset
        {
            get;
        }

        public INamedTypeSymbol? Guid
        {
            get;
        }

        public INamedTypeSymbol? Environment
        {
            get;
        }

        public INamedTypeSymbol? Stopwatch
        {
            get;
        }

        public bool HasAny =>
            Random is not null
            || DateTime is not null
            || DateTimeOffset is not null
            || Guid is not null
            || Environment is not null
            || Stopwatch is not null;

        public static KnownDeterminismSymbols Create(Compilation compilation) => new(
            compilation.GetTypeByMetadataName("System.Random"),
            compilation.GetTypeByMetadataName("System.DateTime"),
            compilation.GetTypeByMetadataName("System.DateTimeOffset"),
            compilation.GetTypeByMetadataName("System.Guid"),
            compilation.GetTypeByMetadataName("System.Environment"),
            compilation.GetTypeByMetadataName("System.Diagnostics.Stopwatch"));
    }
}
