// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Immutable;
using GFramework.Analyzers.Diagnostics;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace GFramework.Analyzers.Godot;

/// <summary>
///     Opt-in analyzer (<c>GF_Godot_009</c>, disabled by default) flagging raw string literals passed to
///     <c>Godot.ShaderMaterial.SetShaderParameter</c> and <c>GetShaderParameter</c>. When generated
///     <c>GFramework.Godot.Generated.ShaderParams</c> constants exist in the compilation, recommends the matching
///     cached <c>StringName</c> constant and reports a clear typo hint when a literal closely resembles a known
///     shader uniform.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class GodotShaderParameterLiteralAnalyzer : DiagnosticAnalyzer
{
    private const string ShaderParamsMetadataName = "GFramework.Godot.Generated.ShaderParams";
    private const string ResourcePathFieldName = "ResourcePath";
    private const string NameSuffix = "Name";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics
    {
        get;
    } = [AnalyzerDiagnostics.HardcodedShaderParameter];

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
        var shaderMaterialSymbol = startContext.Compilation.GetTypeByMetadataName("Godot.ShaderMaterial");
        if (shaderMaterialSymbol is null)
        {
            return;
        }

        var shaderParamsSymbol = startContext.Compilation.GetTypeByMetadataName(ShaderParamsMetadataName);
        var index = ShaderParamsIndex.Create(shaderParamsSymbol);
        var generatedTreeCache = new ConcurrentDictionary<SyntaxTree, bool>();

        startContext.RegisterOperationAction(
            ctx => AnalyzeInvocation(ctx, shaderMaterialSymbol, index, generatedTreeCache),
            OperationKind.Invocation);
    }

    private static void AnalyzeInvocation(
        OperationAnalysisContext context,
        INamedTypeSymbol shaderMaterialSymbol,
        ShaderParamsIndex index,
        ConcurrentDictionary<SyntaxTree, bool> generatedTreeCache)
    {
        if (context.Operation is not IInvocationOperation invocation || invocation.IsImplicit)
        {
            return;
        }

        var method = invocation.TargetMethod;
        if (!IsShaderParameterMethod(method, shaderMaterialSymbol))
        {
            return;
        }

        var paramArg = FindParameterArgument(invocation);
        if (paramArg is null || !TryExtractStringLiteral(paramArg.Value, out var literal, out var location))
        {
            return;
        }

        var tree = location.SourceTree;
        if (tree is null
            || GeneratedCodeHelper.IsGeneratedCode(
                tree,
                context.Options.AnalyzerConfigOptionsProvider,
                generatedTreeCache,
                context.CancellationToken))
        {
            return;
        }

        var guidance = BuildGuidance(literal, index);
        context.ReportDiagnostic(Diagnostic.Create(
            AnalyzerDiagnostics.HardcodedShaderParameter,
            location,
            literal,
            "ShaderMaterial." + method.Name,
            guidance));
    }

    private static bool IsShaderParameterMethod(IMethodSymbol method, INamedTypeSymbol shaderMaterialSymbol)
    {
        if (!string.Equals(method.Name, "SetShaderParameter", StringComparison.Ordinal)
            && !string.Equals(method.Name, "GetShaderParameter", StringComparison.Ordinal))
        {
            return false;
        }

        return SymbolAnalysisHelper.DerivesFromOrImplements(
            method.OriginalDefinition.ContainingType,
            shaderMaterialSymbol);
    }

    private static IArgumentOperation? FindParameterArgument(IInvocationOperation invocation)
    {
        foreach (var argument in invocation.Arguments)
        {
            if (argument.Parameter?.Ordinal == 0)
            {
                return argument;
            }
        }

        return null;
    }

    private static bool TryExtractStringLiteral(IOperation operation, out string literal, out Location location)
    {
        var current = operation;
        while (current is IConversionOperation conversion)
        {
            current = conversion.Operand;
        }

        if (current is IObjectCreationOperation { Arguments.Length: 1 } creation
            && string.Equals(creation.Type?.Name, "StringName", StringComparison.Ordinal))
        {
            current = creation.Arguments[0].Value;
            while (current is IConversionOperation innerConversion)
            {
                current = innerConversion.Operand;
            }
        }

        if (current is ILiteralOperation { ConstantValue: { HasValue: true, Value: string value } })
        {
            literal = value;
            location = current.Syntax.GetLocation();
            return true;
        }

        literal = string.Empty;
        location = Location.None;
        return false;
    }

    private static string BuildGuidance(string literal, ShaderParamsIndex index)
    {
        if (index.ByRawUniform.TryGetValue(literal, out var exactMatches) && exactMatches.Length > 0)
        {
            return exactMatches.Length == 1
                ? string.Concat("use generated cached StringName constant '", exactMatches[0], "'")
                : string.Concat(
                    "use generated cached StringName constant '",
                    exactMatches[0],
                    "' (or '",
                    exactMatches[1],
                    "')");
        }

        if (index.AllEntries.Length > 0 && TryFindClosestUniform(literal, index.AllEntries, out var suggestion))
        {
            return string.Concat(
                "possible misspelled uniform (did you mean '",
                suggestion.MemberPath,
                "' for \"",
                suggestion.RawUniform,
                "\"?); use generated ShaderParams or a cached static readonly StringName");
        }

        return "cache a static readonly StringName field or use generated ShaderParams constants";
    }

    private static bool TryFindClosestUniform(
        string literal,
        ImmutableArray<UniformEntry> entries,
        out UniformEntry bestMatch)
    {
        bestMatch = default;
        if (literal.Length < 3)
        {
            return false;
        }

        var normalizedLiteral = NormalizeIdentifier(literal);
        var maxAllowedDistance = literal.Length >= 4 ? 2 : 1;
        var bestDistance = int.MaxValue;
        var found = false;

        foreach (var entry in entries)
        {
            if (normalizedLiteral.Length > 0
                && string.Equals(normalizedLiteral, entry.NormalizedUniform, StringComparison.Ordinal))
            {
                bestMatch = entry;
                return true;
            }

            var maxLen = Math.Max(literal.Length, entry.RawUniform.Length);
            if (Math.Abs(literal.Length - entry.RawUniform.Length) > maxAllowedDistance)
            {
                continue;
            }

            var distance = ComputeLevenshteinDistance(literal, entry.RawUniform, maxAllowedDistance);
            if (distance <= maxAllowedDistance && distance * 2 <= maxLen && distance < bestDistance)
            {
                bestDistance = distance;
                bestMatch = entry;
                found = true;
            }
        }

        return found;
    }

    private static string NormalizeIdentifier(string value)
    {
        var buffer = new char[value.Length];
        var written = 0;
        for (var i = 0; i < value.Length; i++)
        {
            var ch = value[i];
            if (char.IsLetterOrDigit(ch))
            {
                buffer[written++] = char.ToLowerInvariant(ch);
            }
        }

        return new string(buffer, 0, written);
    }

    private static int ComputeLevenshteinDistance(string source, string target, int limit)
    {
        var m = source.Length;
        var n = target.Length;
        var previous = new int[n + 1];
        var current = new int[n + 1];

        for (var j = 0; j <= n; j++)
        {
            previous[j] = j;
        }

        for (var i = 1; i <= m; i++)
        {
            current[0] = i;
            var rowMin = current[0];
            var sourceChar = char.ToLowerInvariant(source[i - 1]);

            for (var j = 1; j <= n; j++)
            {
                var cost = sourceChar == char.ToLowerInvariant(target[j - 1]) ? 0 : 1;
                var deletion = previous[j] + 1;
                var insertion = current[j - 1] + 1;
                var substitution = previous[j - 1] + cost;
                var cell = Math.Min(Math.Min(deletion, insertion), substitution);
                current[j] = cell;
                if (cell < rowMin)
                {
                    rowMin = cell;
                }
            }

            if (rowMin > limit)
            {
                return limit + 1;
            }

            (previous, current) = (current, previous);
        }

        return previous[n];
    }

    private readonly struct UniformEntry(string rawUniform, string normalizedUniform, string memberPath)
    {
        public string RawUniform { get; } = rawUniform;

        public string NormalizedUniform { get; } = normalizedUniform;

        public string MemberPath { get; } = memberPath;
    }

    private sealed class ShaderParamsIndex
    {
        public static ShaderParamsIndex Empty
        {
            get;
        } = new(
            ImmutableDictionary<string, ImmutableArray<string>>.Empty,
            []);

        private ShaderParamsIndex(
            ImmutableDictionary<string, ImmutableArray<string>> byRawUniform,
            ImmutableArray<UniformEntry> allEntries)
        {
            ByRawUniform = byRawUniform;
            AllEntries = allEntries;
        }

        public ImmutableDictionary<string, ImmutableArray<string>> ByRawUniform
        {
            get;
        }

        public ImmutableArray<UniformEntry> AllEntries
        {
            get;
        }

        public static ShaderParamsIndex Create(INamedTypeSymbol? shaderParamsSymbol)
        {
            if (shaderParamsSymbol is null)
            {
                return Empty;
            }

            var grouped = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            CollectFromNestedTypes(shaderParamsSymbol, "ShaderParams", grouped);
            if (grouped.Count == 0)
            {
                return Empty;
            }

            var mapBuilder = ImmutableDictionary.CreateBuilder<string, ImmutableArray<string>>(StringComparer.Ordinal);
            var entryBuilder = ImmutableArray.CreateBuilder<UniformEntry>(grouped.Count);

            var sortedKeys = new List<string>(grouped.Keys);
            sortedKeys.Sort(StringComparer.Ordinal);

            foreach (var rawUniform in sortedKeys)
            {
                var paths = grouped[rawUniform];
                paths.Sort(StringComparer.Ordinal);
                var immutablePaths = paths.ToImmutableArray();
                mapBuilder.Add(rawUniform, immutablePaths);
                entryBuilder.Add(new UniformEntry(rawUniform, NormalizeIdentifier(rawUniform), immutablePaths[0]));
            }

            return new ShaderParamsIndex(mapBuilder.ToImmutable(), entryBuilder.ToImmutable());
        }

        private static void CollectFromNestedTypes(
            INamedTypeSymbol containerType,
            string prefix,
            Dictionary<string, List<string>> grouped)
        {
            foreach (var nested in containerType.GetTypeMembers())
            {
                if (nested.DeclaredAccessibility == Accessibility.Private)
                {
                    continue;
                }

                var nestedPrefix = string.Concat(prefix, ".", nested.Name);
                CollectShaderClassUniforms(nested, nestedPrefix, grouped);
                CollectFromNestedTypes(nested, nestedPrefix, grouped);
            }
        }

        private static void CollectShaderClassUniforms(
            INamedTypeSymbol shaderType,
            string typePrefix,
            Dictionary<string, List<string>> grouped)
        {
            var accessibleFields = new HashSet<string>(StringComparer.Ordinal);
            foreach (var member in shaderType.GetMembers())
            {
                if (member is IFieldSymbol field && field.DeclaredAccessibility != Accessibility.Private)
                {
                    accessibleFields.Add(field.Name);
                }
            }

            var localUniforms = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var member in shaderType.GetMembers())
            {
                if (member is not IFieldSymbol { IsConst: true, ConstantValue: string rawUniform } field
                    || field.DeclaredAccessibility == Accessibility.Private
                    || string.IsNullOrEmpty(rawUniform)
                    || string.Equals(field.Name, ResourcePathFieldName, StringComparison.Ordinal))
                {
                    continue;
                }

                var memberName = ResolveMemberName(field.Name, accessibleFields);
                if (!localUniforms.TryGetValue(rawUniform, out var existing)
                    || (existing.EndsWith(NameSuffix, StringComparison.Ordinal)
                        && !memberName.EndsWith(NameSuffix, StringComparison.Ordinal)))
                {
                    localUniforms[rawUniform] = memberName;
                }
            }

            foreach (var entry in localUniforms)
            {
                var fullPath = string.Concat(typePrefix, ".", entry.Value);
                if (!grouped.TryGetValue(entry.Key, out var list))
                {
                    list = [];
                    grouped.Add(entry.Key, list);
                }

                if (!list.Contains(fullPath))
                {
                    list.Add(fullPath);
                }
            }
        }

        private static string ResolveMemberName(string constFieldName, HashSet<string> accessibleFields)
        {
            if (constFieldName.EndsWith(NameSuffix, StringComparison.Ordinal)
                && constFieldName.Length > NameSuffix.Length)
            {
                var baseName = constFieldName.Substring(0, constFieldName.Length - NameSuffix.Length);
                if (accessibleFields.Contains(baseName))
                {
                    return baseName;
                }
            }

            return constFieldName;
        }
    }
}
