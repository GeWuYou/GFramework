// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using GFramework.Analyzers.Configuration;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Determinism;

/// <summary>
///     Opt-in analyzer (<c>GF_Det_001</c>, disabled by default) flagging non-deterministic wall-clock, random,
///     cryptographic RNG, stopwatch, GUID, and Godot random/time APIs in simulation or lockstep layers.
///     Supports scoping via <c>gframework_determinism_include_namespaces</c>,
///     <c>gframework_determinism_exclude_namespaces</c>, and <c>gframework_determinism_exclude_paths</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DeterminismAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.NonDeterministicApiUsage, AnalyzerDiagnostics.InvalidConfigurationOption];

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
        var policyCache = new ConcurrentDictionary<string, DeterminismFilterPolicy>(StringComparer.Ordinal);
        var treePolicyCache = new ConcurrentDictionary<SyntaxTree, DeterminismFilterPolicy>();
        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();

        startContext.RegisterSyntaxTreeAction(
            ctx => ValidateSyntaxTreeOptions(ctx, treePolicyCache, policyCache, generatedTreeCache));

        var symbols = KnownDeterminismSymbols.Create(startContext.Compilation);
        if (!symbols.HasAny)
        {
            return;
        }

        startContext.RegisterOperationAction(
            ctx => AnalyzeObjectCreation(ctx, symbols, generatedTreeCache, treePolicyCache, policyCache),
            OperationKind.ObjectCreation);
        startContext.RegisterOperationAction(
            ctx => AnalyzePropertyReference(ctx, symbols, generatedTreeCache, treePolicyCache, policyCache),
            OperationKind.PropertyReference);
        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, symbols, generatedTreeCache, treePolicyCache, policyCache),
            OperationKind.Invocation);
        startContext.RegisterOperationAction(
            ctx => AnalyzeMethodReference(ctx, symbols, generatedTreeCache, treePolicyCache, policyCache),
            OperationKind.MethodReference);
    }

    private static void ValidateSyntaxTreeOptions(
        SyntaxTreeAnalysisContext context,
        ConcurrentDictionary<SyntaxTree, DeterminismFilterPolicy> treePolicyCache,
        ConcurrentDictionary<string, DeterminismFilterPolicy> policyCache,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        var tree = context.Tree;
        if (GeneratedCodeHelper.IsGeneratedCode(
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        var policy = GetFilterPolicy(
            tree,
            context.Options.AnalyzerConfigOptionsProvider,
            treePolicyCache,
            policyCache);
        if (policy.InvalidEntries.IsDefaultOrEmpty)
        {
            return;
        }

        foreach (var (optionKey, invalidValue) in policy.InvalidEntries)
        {
            AnalyzerOptionsReader.ReportInvalidOption(
                context.ReportDiagnostic,
                tree,
                optionKey,
                invalidValue,
                "a valid dot-separated namespace pattern such as '*.Core' or '*.Core.*'");
        }
    }

    private static DeterminismFilterPolicy GetFilterPolicy(
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, DeterminismFilterPolicy> treePolicyCache,
        ConcurrentDictionary<string, DeterminismFilterPolicy> policyCache)
    {
        if (treePolicyCache.TryGetValue(tree, out var cached))
        {
            return cached;
        }

        var options = optionsProvider.GetOptions(tree);
        options.TryGetValue(AnalyzerOptionKeys.DeterminismIncludeNamespaces, out var rawInclude);
        options.TryGetValue(AnalyzerOptionKeys.DeterminismExcludeNamespaces, out var rawExclude);
        options.TryGetValue(AnalyzerOptionKeys.DeterminismExcludePaths, out var rawExcludePaths);

        DeterminismFilterPolicy resolved;
        if (string.IsNullOrWhiteSpace(rawInclude)
            && string.IsNullOrWhiteSpace(rawExclude)
            && string.IsNullOrWhiteSpace(rawExcludePaths))
        {
            resolved = DeterminismFilterPolicy.Default;
        }
        else
        {
            var cacheKey = string.Concat(
                rawInclude ?? string.Empty,
                "\n",
                rawExclude ?? string.Empty,
                "\n",
                rawExcludePaths ?? string.Empty);
            resolved = policyCache.GetOrAdd(
                cacheKey,
                _ => DeterminismFilterPolicy.Parse(rawInclude, rawExclude, rawExcludePaths));
        }

        treePolicyCache.TryAdd(tree, resolved);
        return resolved;
    }

    private static void AnalyzeObjectCreation(
        OperationAnalysisContext context,
        KnownDeterminismSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentDictionary<SyntaxTree, DeterminismFilterPolicy> treePolicyCache,
        ConcurrentDictionary<string, DeterminismFilterPolicy> policyCache)
    {
        if (context.Operation is not IObjectCreationOperation creation || creation.IsImplicit)
        {
            return;
        }

        if (TryGetForbiddenCreatedTypeName(creation.Type, symbols, out var apiName))
        {
            ReportIfNotExempt(context, creation.Syntax, apiName, generatedTreeCache, treePolicyCache, policyCache);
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
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentDictionary<SyntaxTree, DeterminismFilterPolicy> treePolicyCache,
        ConcurrentDictionary<string, DeterminismFilterPolicy> policyCache)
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
            ReportIfNotExempt(
                context,
                propRef.Syntax,
                containing.Name + "." + prop.Name,
                generatedTreeCache,
                treePolicyCache,
                policyCache);
        }
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        KnownDeterminismSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentDictionary<SyntaxTree, DeterminismFilterPolicy> treePolicyCache,
        ConcurrentDictionary<string, DeterminismFilterPolicy> policyCache)
    {
        if (context.Operation is not IInvocationOperation invocation
            || invocation.IsImplicit
            || IsInsideNameOf(invocation))
        {
            return;
        }

        if (TryGetForbiddenMethodName(invocation.TargetMethod, symbols, out var apiName))
        {
            ReportIfNotExempt(context, invocation.Syntax, apiName, generatedTreeCache, treePolicyCache, policyCache);
        }
    }

    private static void AnalyzeMethodReference(
        OperationAnalysisContext context,
        KnownDeterminismSymbols symbols,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentDictionary<SyntaxTree, DeterminismFilterPolicy> treePolicyCache,
        ConcurrentDictionary<string, DeterminismFilterPolicy> policyCache)
    {
        if (context.Operation is not IMethodReferenceOperation methodRef
            || methodRef.IsImplicit
            || IsInsideNameOf(methodRef))
        {
            return;
        }

        if (TryGetForbiddenMethodName(methodRef.Method, symbols, out var apiName))
        {
            ReportIfNotExempt(context, methodRef.Syntax, apiName, generatedTreeCache, treePolicyCache, policyCache);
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

    private static void ReportIfNotExempt(
        OperationAnalysisContext context,
        SyntaxNode syntax,
        string apiName,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentDictionary<SyntaxTree, DeterminismFilterPolicy> treePolicyCache,
        ConcurrentDictionary<string, DeterminismFilterPolicy> policyCache)
    {
        var tree = syntax.SyntaxTree;
        var optionsProvider = context.Options.AnalyzerConfigOptionsProvider;
        if (GeneratedCodeHelper.IsGeneratedCode(
                tree,
                optionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        var policy = GetFilterPolicy(tree, optionsProvider, treePolicyCache, policyCache);
        if (!policy.ShouldAnalyze(tree.FilePath, context.ContainingSymbol))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.NonDeterministicApiUsage,
            syntax.GetLocation(),
            apiName));
    }

    /// <summary>
    ///     Compiled namespace and path filter policy parsed from <c>.editorconfig</c> for <c>GF_Det_001</c>.
    /// </summary>
    private sealed class DeterminismFilterPolicy
    {
        private static readonly char[] Separators = [',', ';'];

        /// <summary>Gets the default unrestricted policy that checks all namespaces and paths.</summary>
        public static DeterminismFilterPolicy Default
        {
            get;
        } = new([], [], PathPatternMatcher.Empty, []);

        private DeterminismFilterPolicy(
            ImmutableArray<NamespacePattern> includeNamespaces,
            ImmutableArray<NamespacePattern> excludeNamespaces,
            PathPatternMatcher excludePaths,
            ImmutableArray<(string OptionKey, string InvalidValue)> invalidEntries)
        {
            IncludeNamespaces = includeNamespaces;
            ExcludeNamespaces = excludeNamespaces;
            ExcludePaths = excludePaths;
            InvalidEntries = invalidEntries;
        }

        /// <summary>Gets the compiled included namespace patterns.</summary>
        public ImmutableArray<NamespacePattern> IncludeNamespaces
        {
            get;
        }

        /// <summary>Gets the compiled excluded namespace patterns.</summary>
        public ImmutableArray<NamespacePattern> ExcludeNamespaces
        {
            get;
        }

        /// <summary>Gets the compiled excluded file path matcher.</summary>
        public PathPatternMatcher ExcludePaths
        {
            get;
        }

        /// <summary>Gets invalid namespace pattern entries collected while parsing.</summary>
        public ImmutableArray<(string OptionKey, string InvalidValue)> InvalidEntries
        {
            get;
        }

        /// <summary>
        ///     Parses raw <c>.editorconfig</c> determinism filter options into an immutable policy.
        /// </summary>
        /// <param name="rawIncludeNamespaces">Raw <c>gframework_determinism_include_namespaces</c> value.</param>
        /// <param name="rawExcludeNamespaces">Raw <c>gframework_determinism_exclude_namespaces</c> value.</param>
        /// <param name="rawExcludePaths">Raw <c>gframework_determinism_exclude_paths</c> value.</param>
        /// <returns>The compiled <see cref="DeterminismFilterPolicy" />.</returns>
        public static DeterminismFilterPolicy Parse(
            string? rawIncludeNamespaces,
            string? rawExcludeNamespaces,
            string? rawExcludePaths)
        {
            var invalid = ImmutableArray.CreateBuilder<(string OptionKey, string InvalidValue)>();
            var includes = ParseNamespacePatterns(
                rawIncludeNamespaces,
                AnalyzerOptionKeys.DeterminismIncludeNamespaces,
                invalid);
            var excludes = ParseNamespacePatterns(
                rawExcludeNamespaces,
                AnalyzerOptionKeys.DeterminismExcludeNamespaces,
                invalid);
            var excludePaths = PathPatternMatcher.Parse(rawExcludePaths);

            if (includes.IsDefaultOrEmpty
                && excludes.IsDefaultOrEmpty
                && excludePaths.IsEmpty
                && invalid.Count == 0)
            {
                return Default;
            }

            return new DeterminismFilterPolicy(includes, excludes, excludePaths, invalid.ToImmutable());
        }

        /// <summary>
        ///     Determines whether an operation in <paramref name="filePath" /> and <paramref name="containingSymbol" />
        ///     is in scope for <c>GF_Det_001</c>.
        /// </summary>
        /// <param name="filePath">The syntax tree file path.</param>
        /// <param name="containingSymbol">The enclosing symbol containing the operation.</param>
        /// <returns><see langword="true" /> when the operation should be checked.</returns>
        public bool ShouldAnalyze(string? filePath, ISymbol? containingSymbol)
        {
            if (ExcludePaths.IsMatch(filePath))
            {
                return false;
            }

            var hasExcludes = !ExcludeNamespaces.IsDefaultOrEmpty;
            var hasIncludes = !IncludeNamespaces.IsDefaultOrEmpty;
            if (!hasExcludes && !hasIncludes)
            {
                return true;
            }

            var containingNamespace = SymbolAnalysisHelper.GetFullNamespace(containingSymbol?.ContainingNamespace);
            if (hasExcludes && MatchesAny(ExcludeNamespaces, containingNamespace))
            {
                return false;
            }

            if (hasIncludes)
            {
                return MatchesAny(IncludeNamespaces, containingNamespace);
            }

            return true;
        }

        private static bool MatchesAny(ImmutableArray<NamespacePattern> patterns, string namespaceName)
        {
            foreach (var pattern in patterns)
            {
                if (pattern.IsMatch(namespaceName))
                {
                    return true;
                }
            }

            return false;
        }

        private static ImmutableArray<NamespacePattern> ParseNamespacePatterns(
            string? rawList,
            string optionKey,
            ImmutableArray<(string OptionKey, string InvalidValue)>.Builder invalid)
        {
            if (string.IsNullOrWhiteSpace(rawList))
            {
                return [];
            }

            var tokens = rawList!.Split(Separators);
            var patterns = ImmutableArray.CreateBuilder<NamespacePattern>(tokens.Length);

            foreach (var token in tokens)
            {
                var trimmed = token.Trim();
                if (trimmed.Length == 0)
                {
                    continue;
                }

                if (NamespacePattern.TryParse(trimmed, out var pattern) && pattern is not null)
                {
                    patterns.Add(pattern);
                }
                else
                {
                    invalid.Add((optionKey, trimmed));
                }
            }

            return patterns.ToImmutable();
        }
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
