// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Determinism;

/// <summary>
///     Opt-in analyzer (<c>GF_Det_001</c>, disabled by default) flagging non-deterministic wall-clock, random,
///     cryptographic RNG, stopwatch, GUID, and Godot random/time APIs in simulation or lockstep layers.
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

        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();

        startContext.RegisterOperationAction(
            ctx => AnalyzeObjectCreation(ctx, symbols, generatedTreeCache),
            OperationKind.ObjectCreation);
        startContext.RegisterOperationAction(
            ctx => AnalyzePropertyReference(ctx, symbols, generatedTreeCache),
            OperationKind.PropertyReference);
        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, symbols, generatedTreeCache),
            OperationKind.Invocation);
        startContext.RegisterOperationAction(
            ctx => AnalyzeMethodReference(ctx, symbols, generatedTreeCache),
            OperationKind.MethodReference);
    }

    private static void AnalyzeObjectCreation(
        OperationAnalysisContext context,
        KnownDeterminismSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not IObjectCreationOperation creation || creation.IsImplicit)
        {
            return;
        }

        if (TryGetForbiddenCreatedTypeName(creation.Type, symbols, out var apiName))
        {
            ReportIfNotGenerated(context, creation.Syntax, apiName, generatedTreeCache);
        }
    }

    private static bool TryGetForbiddenCreatedTypeName(
        ITypeSymbol? createdType,
        KnownDeterminismSymbols symbols,
        out string apiName)
    {
        if (createdType is null)
        {
            apiName = string.Empty;
            return false;
        }

        if (symbols.Random is not null && SymbolEqualityComparer.Default.Equals(createdType, symbols.Random))
        {
            apiName = "System.Random";
            return true;
        }

        if (symbols.Stopwatch is not null && SymbolEqualityComparer.Default.Equals(createdType, symbols.Stopwatch))
        {
            apiName = "System.Diagnostics.Stopwatch";
            return true;
        }

        if (symbols.CryptoRandomNumberGenerator is not null
            && SymbolAnalysisHelper.DerivesFromOrImplements(createdType, symbols.CryptoRandomNumberGenerator))
        {
            apiName = "System.Security.Cryptography.RandomNumberGenerator";
            return true;
        }

        if (symbols.GodotRandomNumberGenerator is not null
            && SymbolAnalysisHelper.DerivesFromOrImplements(createdType, symbols.GodotRandomNumberGenerator))
        {
            apiName = "Godot.RandomNumberGenerator";
            return true;
        }

        apiName = string.Empty;
        return false;
    }

    private static void AnalyzePropertyReference(
        OperationAnalysisContext context,
        KnownDeterminismSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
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
            ReportIfNotGenerated(context, propRef.Syntax, containing.Name + "." + prop.Name, generatedTreeCache);
        }
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        KnownDeterminismSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not IInvocationOperation invocation
            || invocation.IsImplicit
            || IsInsideNameOf(invocation))
        {
            return;
        }

        if (TryGetForbiddenMethodName(invocation.TargetMethod, symbols, out var apiName))
        {
            ReportIfNotGenerated(context, invocation.Syntax, apiName, generatedTreeCache);
        }
    }

    private static void AnalyzeMethodReference(
        OperationAnalysisContext context,
        KnownDeterminismSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not IMethodReferenceOperation methodRef
            || methodRef.IsImplicit
            || IsInsideNameOf(methodRef))
        {
            return;
        }

        if (TryGetForbiddenMethodName(methodRef.Method, symbols, out var apiName))
        {
            ReportIfNotGenerated(context, methodRef.Syntax, apiName, generatedTreeCache);
        }
    }

    private static bool TryGetForbiddenMethodName(
        IMethodSymbol method,
        KnownDeterminismSymbols symbols,
        out string apiName)
    {
        var containing = method.ContainingType;
        if (containing is null)
        {
            apiName = string.Empty;
            return false;
        }

        if (TryGetForbiddenBclMethodName(containing, method.Name, symbols, out apiName))
        {
            return true;
        }

        return TryGetForbiddenGodotMethodName(containing, method.Name, symbols, out apiName);
    }

    private static bool TryGetForbiddenBclMethodName(
        INamedTypeSymbol containing,
        string methodName,
        KnownDeterminismSymbols symbols,
        out string apiName)
    {
        if (symbols.Guid is not null
            && SymbolEqualityComparer.Default.Equals(containing, symbols.Guid)
            && (string.Equals(methodName, "NewGuid", StringComparison.Ordinal)
                || string.Equals(methodName, "CreateVersion7", StringComparison.Ordinal)))
        {
            apiName = "Guid." + methodName;
            return true;
        }

        if (symbols.Stopwatch is not null
            && SymbolEqualityComparer.Default.Equals(containing, symbols.Stopwatch)
            && (string.Equals(methodName, "GetTimestamp", StringComparison.Ordinal)
                || string.Equals(methodName, "StartNew", StringComparison.Ordinal)
                || string.Equals(methodName, "GetElapsedTime", StringComparison.Ordinal)))
        {
            apiName = "Stopwatch." + methodName;
            return true;
        }

        if (symbols.CryptoRandomNumberGenerator is not null
            && SymbolAnalysisHelper.DerivesFromOrImplements(containing, symbols.CryptoRandomNumberGenerator)
            && !IsIgnoredObjectOrDisposeMethod(methodName))
        {
            apiName = "RandomNumberGenerator." + methodName;
            return true;
        }

        apiName = string.Empty;
        return false;
    }

    private static bool TryGetForbiddenGodotMethodName(
        INamedTypeSymbol containing,
        string methodName,
        KnownDeterminismSymbols symbols,
        out string apiName)
    {
        if (symbols.GodotGd is not null
            && SymbolEqualityComparer.Default.Equals(containing, symbols.GodotGd)
            && methodName.StartsWith("Rand", StringComparison.Ordinal))
        {
            apiName = "GD." + methodName;
            return true;
        }

        if (symbols.GodotRandomNumberGenerator is not null
            && SymbolAnalysisHelper.DerivesFromOrImplements(containing, symbols.GodotRandomNumberGenerator)
            && methodName.StartsWith("Rand", StringComparison.Ordinal))
        {
            apiName = "Godot.RandomNumberGenerator." + methodName;
            return true;
        }

        if (symbols.GodotTime is not null
            && SymbolEqualityComparer.Default.Equals(containing, symbols.GodotTime)
            && (methodName.StartsWith("GetTicks", StringComparison.Ordinal)
                || methodName.EndsWith("FromSystem", StringComparison.Ordinal)))
        {
            apiName = "Godot.Time." + methodName;
            return true;
        }

        apiName = string.Empty;
        return false;
    }

    private static bool IsIgnoredObjectOrDisposeMethod(string methodName) =>
        methodName is "Dispose" or "Equals" or "GetHashCode" or "GetType" or "ToString";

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

        if (symbols.TimeProvider is not null
            && SymbolEqualityComparer.Default.Equals(containing, symbols.TimeProvider)
            && string.Equals(name, "System", StringComparison.Ordinal))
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

    private static void ReportIfNotGenerated(
        OperationAnalysisContext context,
        SyntaxNode syntax,
        string apiName,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        var tree = syntax.SyntaxTree;
        if (GeneratedCodeHelper.IsGeneratedCode(
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                generatedTreeCache,
                context.CancellationToken))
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
        private KnownDeterminismSymbols(Compilation compilation)
        {
            Random = compilation.GetTypeByMetadataName("System.Random");
            DateTime = compilation.GetTypeByMetadataName("System.DateTime");
            DateTimeOffset = compilation.GetTypeByMetadataName("System.DateTimeOffset");
            Guid = compilation.GetTypeByMetadataName("System.Guid");
            Environment = compilation.GetTypeByMetadataName("System.Environment");
            Stopwatch = compilation.GetTypeByMetadataName("System.Diagnostics.Stopwatch");
            TimeProvider = compilation.GetTypeByMetadataName("System.TimeProvider");
            CryptoRandomNumberGenerator = compilation.GetTypeByMetadataName("System.Security.Cryptography.RandomNumberGenerator");
            GodotGd = compilation.GetTypeByMetadataName("Godot.GD");
            GodotRandomNumberGenerator = compilation.GetTypeByMetadataName("Godot.RandomNumberGenerator");
            GodotTime = compilation.GetTypeByMetadataName("Godot.Time");
        }

        /// <summary>Gets <c>System.Random</c>.</summary>
        public INamedTypeSymbol? Random
        {
            get;
        }

        /// <summary>Gets <c>System.DateTime</c>.</summary>
        public INamedTypeSymbol? DateTime
        {
            get;
        }

        /// <summary>Gets <c>System.DateTimeOffset</c>.</summary>
        public INamedTypeSymbol? DateTimeOffset
        {
            get;
        }

        /// <summary>Gets <c>System.Guid</c>.</summary>
        public INamedTypeSymbol? Guid
        {
            get;
        }

        /// <summary>Gets <c>System.Environment</c>.</summary>
        public INamedTypeSymbol? Environment
        {
            get;
        }

        /// <summary>Gets <c>System.Diagnostics.Stopwatch</c>.</summary>
        public INamedTypeSymbol? Stopwatch
        {
            get;
        }

        /// <summary>Gets <c>System.TimeProvider</c>.</summary>
        public INamedTypeSymbol? TimeProvider
        {
            get;
        }

        /// <summary>Gets <c>System.Security.Cryptography.RandomNumberGenerator</c>.</summary>
        public INamedTypeSymbol? CryptoRandomNumberGenerator
        {
            get;
        }

        /// <summary>Gets <c>Godot.GD</c>.</summary>
        public INamedTypeSymbol? GodotGd
        {
            get;
        }

        /// <summary>Gets <c>Godot.RandomNumberGenerator</c>.</summary>
        public INamedTypeSymbol? GodotRandomNumberGenerator
        {
            get;
        }

        /// <summary>Gets <c>Godot.Time</c>.</summary>
        public INamedTypeSymbol? GodotTime
        {
            get;
        }

        /// <summary>Gets a value indicating whether any tracked symbol was resolved.</summary>
        public bool HasAny =>
            Random is not null
            || DateTime is not null
            || DateTimeOffset is not null
            || Guid is not null
            || Environment is not null
            || Stopwatch is not null
            || TimeProvider is not null
            || CryptoRandomNumberGenerator is not null
            || GodotGd is not null
            || GodotRandomNumberGenerator is not null
            || GodotTime is not null;

        /// <summary>Resolves all tracked determinism symbols for a compilation.</summary>
        /// <param name="compilation">The compilation to inspect.</param>
        /// <returns>The resolved symbol container.</returns>
        public static KnownDeterminismSymbols Create(Compilation compilation) => new(compilation);
    }
}
