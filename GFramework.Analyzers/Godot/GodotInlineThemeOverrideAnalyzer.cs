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

namespace GFramework.Analyzers.Godot;

/// <summary>
///     Opt-in analyzer (<c>GF_Godot_003</c>, disabled by default) flagging inline <c>Godot.Control.AddTheme*Override</c>
///     and <c>Godot.Window.AddTheme*Override</c> calls so teams can enforce centralized theme tokens and
///     <c>theme_type_variation</c> usage. Centralized theme facade types and paths can be exempted via
///     <c>gframework_theme_facade_types</c> and <c>gframework_theme_facade_paths</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotInlineThemeOverrideAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableHashSet<string> OverrideMethods = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "AddThemeColorOverride",
        "AddThemeConstantOverride",
        "AddThemeFontOverride",
        "AddThemeFontSizeOverride",
        "AddThemeIconOverride",
        "AddThemeStyleboxOverride");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.InlineThemeOverride];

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
        var controlSymbol = startContext.Compilation.GetTypeByMetadataName("Godot.Control");
        var windowSymbol = startContext.Compilation.GetTypeByMetadataName("Godot.Window");
        if (controlSymbol is null && windowSymbol is null)
        {
            return;
        }

        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();
        var policyCache = new ConcurrentDictionary<string, ThemeFacadePolicy>(StringComparer.Ordinal);
        var treePolicyCache = new ConcurrentDictionary<SyntaxTree, ThemeFacadePolicy>();
        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, controlSymbol, windowSymbol, generatedTreeCache, treePolicyCache, policyCache),
            OperationKind.Invocation);
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        INamedTypeSymbol? controlSymbol,
        INamedTypeSymbol? windowSymbol,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache,
        ConcurrentDictionary<SyntaxTree, ThemeFacadePolicy> treePolicyCache,
        ConcurrentDictionary<string, ThemeFacadePolicy> policyCache)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        var method = invocation.TargetMethod;
        if (!OverrideMethods.Contains(method.Name))
        {
            return;
        }

        var containingType = method.OriginalDefinition.ContainingType;
        var matchesOwner = (controlSymbol is not null && SymbolEqualityComparer.Default.Equals(containingType, controlSymbol))
                           || (windowSymbol is not null && SymbolEqualityComparer.Default.Equals(containingType, windowSymbol));
        if (!matchesOwner)
        {
            return;
        }

        var tree = invocation.Syntax.SyntaxTree;
        var optionsProvider = context.Options.AnalyzerConfigOptionsProvider;
        if (GeneratedCodeHelper.IsGeneratedCode(
                tree,
                optionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        var policy = GetThemeFacadePolicy(tree, optionsProvider, treePolicyCache, policyCache);
        var enclosingType = context.ContainingSymbol as INamedTypeSymbol
                            ?? context.ContainingSymbol?.ContainingType;
        if (policy.IsExempt(tree.FilePath, enclosingType))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.InlineThemeOverride,
            invocation.Syntax.GetLocation(),
            method.Name));
    }

    private static ThemeFacadePolicy GetThemeFacadePolicy(
        SyntaxTree tree,
        AnalyzerConfigOptionsProvider optionsProvider,
        ConcurrentDictionary<SyntaxTree, ThemeFacadePolicy> treePolicyCache,
        ConcurrentDictionary<string, ThemeFacadePolicy> policyCache)
    {
        if (treePolicyCache.TryGetValue(tree, out var cached))
        {
            return cached;
        }

        var options = optionsProvider.GetOptions(tree);
        options.TryGetValue(AnalyzerOptionKeys.ThemeFacadeTypes, out var rawTypes);
        options.TryGetValue(AnalyzerOptionKeys.ThemeFacadePaths, out var rawPaths);

        ThemeFacadePolicy resolved;
        if (string.IsNullOrWhiteSpace(rawTypes) && string.IsNullOrWhiteSpace(rawPaths))
        {
            resolved = ThemeFacadePolicy.Empty;
        }
        else
        {
            var cacheKey = string.Concat(rawTypes ?? string.Empty, "\n", rawPaths ?? string.Empty);
            resolved = policyCache.GetOrAdd(cacheKey, _ => ThemeFacadePolicy.Parse(rawTypes, rawPaths));
        }

        treePolicyCache.TryAdd(tree, resolved);
        return resolved;
    }

    /// <summary>
    ///     Compiled theme facade type and file-path allowlist parsed from <c>.editorconfig</c> for <c>GF_Godot_003</c>.
    /// </summary>
    private sealed class ThemeFacadePolicy
    {
        /// <summary>Gets an empty policy that exempts no types or files.</summary>
        public static ThemeFacadePolicy Empty
        {
            get;
        } = new(TypeNamePatternMatcher.Empty, PathPatternMatcher.Empty);

        private ThemeFacadePolicy(TypeNamePatternMatcher facadeTypes, PathPatternMatcher facadePaths)
        {
            FacadeTypes = facadeTypes;
            FacadePaths = facadePaths;
        }

        /// <summary>Gets the compiled facade type-name matcher.</summary>
        public TypeNamePatternMatcher FacadeTypes
        {
            get;
        }

        /// <summary>Gets the compiled facade file-path matcher.</summary>
        public PathPatternMatcher FacadePaths
        {
            get;
        }

        /// <summary>
        ///     Parses raw <c>gframework_theme_facade_types</c> and <c>gframework_theme_facade_paths</c> options.
        /// </summary>
        /// <param name="rawTypes">Raw type allowlist option value.</param>
        /// <param name="rawPaths">Raw path allowlist option value.</param>
        /// <returns>The compiled <see cref="ThemeFacadePolicy" />.</returns>
        public static ThemeFacadePolicy Parse(string? rawTypes, string? rawPaths)
        {
            var types = TypeNamePatternMatcher.Parse(rawTypes);
            var paths = PathPatternMatcher.Parse(rawPaths);
            return types.IsEmpty && paths.IsEmpty ? Empty : new ThemeFacadePolicy(types, paths);
        }

        /// <summary>
        ///     Determines whether a call inside <paramref name="filePath" /> and <paramref name="enclosingType" />
        ///     is exempted from <c>GF_Godot_003</c>.
        /// </summary>
        /// <param name="filePath">The syntax tree file path.</param>
        /// <param name="enclosingType">The enclosing type symbol containing the call.</param>
        /// <returns><see langword="true" /> when the call is exempted.</returns>
        public bool IsExempt(string? filePath, INamedTypeSymbol? enclosingType)
        {
            return FacadePaths.IsMatch(filePath) || FacadeTypes.IsMatch(enclosingType);
        }
    }
}
