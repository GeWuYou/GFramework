// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Text;
using GFramework.Godot.SourceGenerators.Analysis;
using GFramework.Godot.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Diagnostics;
using GFramework.SourceGenerators.Common.Extensions;
using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Godot.SourceGenerators;

/// <summary>
///     为带有 <c>[GetNode]</c> 的字段生成 Godot 节点获取逻辑。
/// </summary>
[Generator]
public sealed class GetNodeGenerator : IIncrementalGenerator
{
    private const string GodotAbsolutePathPrefix = "/";
    private const string GodotUniqueNamePrefix = "%";

    private const string GetNodeAttributeMetadataName =
        $"{PathContests.GodotSourceGeneratorsAbstractionsPath}.GetNodeAttribute";

    private const string GetNodeLookupModeMetadataName =
        $"{PathContests.GodotSourceGeneratorsAbstractionsPath}.NodeLookupMode";

    private const string InjectionMethodName = "__InjectGetNodes_Generated";
    private const string ReadyHookMethodName = "OnGetNodeReadyGenerated";

    // 按当前 Compilation 弱引用缓存同类型元数据与生命周期扫描结果，避免同一类包含多个 [GetNode] 字段时重复遍历 _Ready 调用图。
    private static readonly ConditionalWeakTable<Compilation, ConcurrentDictionary<ISymbol, TypeAnalysisInfo>>
        TypeInfoCache = new();

    /// <summary>
    ///     配置 <c>GetNode</c> 的纯值相等增量生成管线。
    /// </summary>
    /// <param name="context">增量生成器初始化上下文。</param>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context.SyntaxProvider.ForAttributeWithMetadataName(
                GetNodeAttributeMetadataName,
                static (node, _) => node is VariableDeclaratorSyntax
                {
                    Parent: VariableDeclarationSyntax
                    {
                        Parent: FieldDeclarationSyntax,
                    },
                },
                static (ctx, cancellationToken) => Transform(ctx, cancellationToken))
            .Collect()
            .Select(static (items, _) => ToEquatableModels(items));

        context.RegisterSourceOutput(models, static (spc, items) => EmitSources(spc, items));

        var diagnostics = models.SelectMany(static (items, _) => CollectDiagnostics(items));
        context.RegisterSourceOutput(
            diagnostics.Combine(context.CompilationProvider),
            static (spc, pair) => spc.ReportDiagnostic(pair.Left.ToDiagnostic(pair.Right)));
    }

    private static EquatableArray<FieldAnalysisModel> ToEquatableModels(
        ImmutableArray<FieldAnalysisModel?> items)
    {
        if (items.IsDefaultOrEmpty)
            return EquatableArray<FieldAnalysisModel>.Empty;

        ImmutableArray<FieldAnalysisModel>.Builder? builder = null;
        foreach (var item in items)
        {
            if (!item.HasValue)
                continue;

            builder ??= ImmutableArray.CreateBuilder<FieldAnalysisModel>(items.Length);
            builder.Add(item.Value);
        }

        return builder is null
            ? EquatableArray<FieldAnalysisModel>.Empty
            : new EquatableArray<FieldAnalysisModel>(builder.ToImmutable());
    }

    private static FieldAnalysisModel? Transform(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        if (context.TargetNode is not VariableDeclaratorSyntax variable ||
            context.TargetSymbol is not IFieldSymbol fieldSymbol)
        {
            return null;
        }

        var compilation = context.SemanticModel.Compilation;
        var godotNodeSymbol = compilation.GetTypeByMetadataName("Godot.Node");
        var typeSymbol = fieldSymbol.ContainingType;
        var attribute = context.Attributes.Length > 0 ? context.Attributes[0] : null;

        if (godotNodeSymbol is null || typeSymbol is null || attribute is null)
            return null;

        var typeInfo = GetOrExtractTypeInfo(compilation, typeSymbol, cancellationToken);
        var needsFallbackLocation = typeInfo.IsNested ||
                                    !typeInfo.IsPartial ||
                                    typeInfo.HasInjectionMethodConflict ||
                                    typeInfo.MissingReadyHook;
        var fieldLocation = needsFallbackLocation
            ? LocationInfo.From(variable.Identifier.GetLocation())
            : null;
        var hasBinding = TryCreateBinding(
            fieldSymbol,
            variable,
            fieldLocation,
            attribute,
            godotNodeSymbol,
            out var binding,
            out var fieldDiagnostic);

        return new FieldAnalysisModel(
            typeInfo,
            fieldLocation,
            hasBinding ? binding : null,
            fieldDiagnostic);
    }

    private static TypeAnalysisInfo GetOrExtractTypeInfo(
        Compilation compilation,
        INamedTypeSymbol typeSymbol,
        CancellationToken cancellationToken)
    {
        var perCompilationCache = TypeInfoCache.GetValue(
            compilation,
            static _ => new ConcurrentDictionary<ISymbol, TypeAnalysisInfo>(SymbolEqualityComparer.Default));

        if (perCompilationCache.TryGetValue(typeSymbol, out var cached))
            return cached;

        var extracted = ExtractTypeInfo(compilation, typeSymbol, cancellationToken);
        return perCompilationCache.GetOrAdd(typeSymbol, extracted);
    }

    private static TypeAnalysisInfo ExtractTypeInfo(
        Compilation compilation,
        INamedTypeSymbol typeSymbol,
        CancellationToken cancellationToken)
    {
        var genericParameters = string.Empty;
        var genericConstraints = EquatableArray<string>.Empty;
        if (typeSymbol.TypeParameters.Length > 0)
        {
            var generics = typeSymbol.ResolveGenerics();
            genericParameters = generics.Parameters;
            genericConstraints = new EquatableArray<string>([.. generics.Constraints]);
        }

        var hasConflict = TryFindConflictingMethod(typeSymbol, InjectionMethodName, out var conflictLocation);
        var readyMethod = FindReadyMethod(typeSymbol);
        var hasReadyMethod = readyMethod is not null;
        var missingReadyHook = readyMethod is not null &&
                               !LifecycleHookCalls.Contains(
                                   compilation,
                                   readyMethod,
                                   InjectionMethodName,
                                   cancellationToken);
        var readyMethodLocation = missingReadyHook
            ? LocationInfo.From(readyMethod!.Locations.FirstOrDefault())
            : null;

        return new TypeAnalysisInfo(
            typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            typeSymbol.Name,
            typeSymbol.GetNamespace(),
            genericParameters,
            genericConstraints,
            typeSymbol.ContainingType is not null,
            typeSymbol.AreAllDeclarationsPartial(),
            hasConflict,
            conflictLocation,
            hasReadyMethod,
            missingReadyHook,
            readyMethodLocation);
    }

    private static void EmitSources(
        SourceProductionContext context,
        EquatableArray<FieldAnalysisModel> items)
    {
        if (items.IsDefaultOrEmpty)
            return;

        foreach (var group in GroupByTypeKey(items))
        {
            EmitTypeSource(context, group);
        }
    }

    private static void EmitTypeSource(
        SourceProductionContext context,
        IReadOnlyList<FieldAnalysisModel> group)
    {
        var typeInfo = group[0].Type;
        if (typeInfo.IsNested || !typeInfo.IsPartial || typeInfo.HasInjectionMethodConflict)
            return;

        var bindings = new List<NodeBindingModel>(group.Count);
        foreach (var item in group)
        {
            if (item.Binding.HasValue)
                bindings.Add(item.Binding.Value);
        }

        if (bindings.Count == 0)
            return;

        context.AddSource(
            GetHintNameFromTypeKey(typeInfo.TypeKey),
            GenerateSource(typeInfo, bindings, !typeInfo.HasReadyMethod));
    }

    private static ImmutableArray<DiagnosticInfo> CollectDiagnostics(
        EquatableArray<FieldAnalysisModel> items)
    {
        if (items.IsDefaultOrEmpty)
            return [];

        ImmutableArray<DiagnosticInfo>.Builder? builder = null;
        foreach (var group in GroupByTypeKey(items))
        {
            CollectTypeGroupDiagnostics(group, ref builder);
        }

        return builder is null ? [] : builder.ToImmutable();
    }

    private static void CollectTypeGroupDiagnostics(
        IReadOnlyList<FieldAnalysisModel> group,
        ref ImmutableArray<DiagnosticInfo>.Builder? builder)
    {
        var first = group[0];
        var typeInfo = first.Type;
        var fallbackLocation = first.FieldLocation;

        if (TryCollectTypeGuardDiagnostic(typeInfo, fallbackLocation, ref builder))
            return;

        var hasBinding = false;
        foreach (var item in group)
        {
            if (item.FieldDiagnostic.HasValue)
            {
                builder ??= ImmutableArray.CreateBuilder<DiagnosticInfo>();
                builder.Add(item.FieldDiagnostic.Value);
            }

            if (item.Binding.HasValue)
                hasBinding = true;
        }

        if (!hasBinding || !typeInfo.MissingReadyHook)
            return;

        builder ??= ImmutableArray.CreateBuilder<DiagnosticInfo>();
        builder.Add(DiagnosticInfo.Create(
            GetNodeDiagnostics.ManualReadyHookRequired,
            typeInfo.ReadyMethodLocation ?? fallbackLocation,
            typeInfo.TypeName));
    }

    private static bool TryCollectTypeGuardDiagnostic(
        TypeAnalysisInfo typeInfo,
        LocationInfo? fallbackLocation,
        ref ImmutableArray<DiagnosticInfo>.Builder? builder)
    {
        if (typeInfo.IsNested)
        {
            builder ??= ImmutableArray.CreateBuilder<DiagnosticInfo>();
            builder.Add(DiagnosticInfo.Create(
                GetNodeDiagnostics.NestedClassNotSupported,
                fallbackLocation,
                typeInfo.TypeName));
            return true;
        }

        if (!typeInfo.IsPartial)
        {
            builder ??= ImmutableArray.CreateBuilder<DiagnosticInfo>();
            builder.Add(DiagnosticInfo.Create(
                CommonDiagnostics.ClassMustBePartial,
                fallbackLocation,
                typeInfo.TypeName));
            return true;
        }

        if (typeInfo.HasInjectionMethodConflict)
        {
            builder ??= ImmutableArray.CreateBuilder<DiagnosticInfo>();
            builder.Add(DiagnosticInfo.Create(
                CommonDiagnostics.GeneratedMethodNameConflict,
                typeInfo.InjectionMethodConflictLocation ?? fallbackLocation,
                typeInfo.TypeName,
                InjectionMethodName));
            return true;
        }

        return false;
    }

    private static bool TryFindConflictingMethod(
        INamedTypeSymbol typeSymbol,
        string generatedMethodName,
        out LocationInfo? conflictLocation)
    {
        foreach (var member in typeSymbol.GetMembers(generatedMethodName))
        {
            if (member is IMethodSymbol { IsImplicitlyDeclared: false, Parameters.Length: 0, TypeParameters.Length: 0 } method)
            {
                conflictLocation = LocationInfo.From(method.Locations.FirstOrDefault());
                return true;
            }
        }

        conflictLocation = null;
        return false;
    }

    private static bool TryCreateBinding(
        IFieldSymbol fieldSymbol,
        VariableDeclaratorSyntax variable,
        LocationInfo? existingLocation,
        AttributeData attribute,
        INamedTypeSymbol godotNodeSymbol,
        out NodeBindingModel binding,
        out DiagnosticInfo? diagnostic)
    {
        binding = default;
        diagnostic = null;

        if (fieldSymbol.IsStatic)
        {
            diagnostic = DiagnosticInfo.Create(
                GetNodeDiagnostics.StaticFieldNotSupported,
                existingLocation ?? LocationInfo.From(variable.Identifier.GetLocation()),
                fieldSymbol.Name);
            return false;
        }

        if (fieldSymbol.IsReadOnly)
        {
            diagnostic = DiagnosticInfo.Create(
                GetNodeDiagnostics.ReadOnlyFieldNotSupported,
                existingLocation ?? LocationInfo.From(variable.Identifier.GetLocation()),
                fieldSymbol.Name);
            return false;
        }

        if (!IsGodotNodeType(fieldSymbol.Type, godotNodeSymbol))
        {
            diagnostic = DiagnosticInfo.Create(
                GetNodeDiagnostics.FieldTypeMustDeriveFromNode,
                existingLocation ?? LocationInfo.From(variable.Identifier.GetLocation()),
                fieldSymbol.Name);
            return false;
        }

        if (!TryResolvePath(fieldSymbol, attribute, out var path))
        {
            diagnostic = DiagnosticInfo.Create(
                GetNodeDiagnostics.CannotInferNodePath,
                existingLocation ?? LocationInfo.From(variable.Identifier.GetLocation()),
                fieldSymbol.Name);
            return false;
        }

        var fieldTypeDisplayName = fieldSymbol.Type
            .WithNullableAnnotation(NullableAnnotation.None)
            .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        binding = new NodeBindingModel(
            fieldSymbol.Name,
            fieldTypeDisplayName,
            path,
            ResolveRequired(attribute));
        return true;
    }

    private static bool IsGodotNodeType(ITypeSymbol typeSymbol, INamedTypeSymbol godotNodeSymbol)
    {
        var current = typeSymbol as INamedTypeSymbol;
        while (current is not null)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, godotNodeSymbol) ||
                SymbolEqualityComparer.Default.Equals(current, godotNodeSymbol))
                return true;

            current = current.BaseType;
        }

        return false;
    }

    private static IMethodSymbol? FindReadyMethod(INamedTypeSymbol typeSymbol)
    {
        foreach (var member in typeSymbol.GetMembers("_Ready"))
        {
            if (member is IMethodSymbol { IsStatic: false, Parameters.Length: 0, MethodKind: MethodKind.Ordinary } method)
                return method;
        }

        return null;
    }

    private static bool ResolveRequired(AttributeData attribute)
    {
        return attribute.GetNamedArgument("Required", defaultValue: true);
    }

    private static bool TryResolvePath(
        IFieldSymbol fieldSymbol,
        AttributeData attribute,
        out string path)
    {
        var explicitPath = ResolveExplicitPath(attribute);
        if (!string.IsNullOrWhiteSpace(explicitPath))
            return ReturnResolvedPath(explicitPath!, out path);

        var inferredName = InferNodeName(fieldSymbol.Name);
        if (string.IsNullOrWhiteSpace(inferredName))
        {
            path = string.Empty;
            return false;
        }

        var resolvedName = inferredName!;
        return TryResolveInferredPath(attribute, resolvedName, out path);
    }

    private static bool ReturnResolvedPath(string resolvedPath, out string path)
    {
        path = resolvedPath;
        return true;
    }

    private static bool TryResolveInferredPath(
        AttributeData attribute,
        string inferredName,
        out string path)
    {
        path = BuildPathPrefix(ResolveLookup(attribute)) + inferredName;
        return true;
    }

    private static string BuildPathPrefix(NodeLookupModeValue lookupMode)
    {
        return lookupMode switch
        {
            NodeLookupModeValue.RelativePath => string.Empty,
            NodeLookupModeValue.AbsolutePath => GodotAbsolutePathPrefix,
            _ => GodotUniqueNamePrefix,
        };
    }

    private static string? ResolveExplicitPath(AttributeData attribute)
    {
        var namedPath = attribute.GetNamedArgument<string>("Path");
        if (!string.IsNullOrWhiteSpace(namedPath))
            return namedPath;

        if (attribute.ConstructorArguments.Length == 0)
            return null;

        return attribute.ConstructorArguments[0].Value as string;
    }

    private static NodeLookupModeValue ResolveLookup(AttributeData attribute)
    {
        foreach (var namedArgument in attribute.NamedArguments)
        {
            if (!string.Equals(namedArgument.Key, "Lookup", StringComparison.Ordinal))
                continue;

            if (!string.Equals(
                    namedArgument.Value.Type?.ToDisplayString(),
                    GetNodeLookupModeMetadataName,
                    StringComparison.Ordinal))
                continue;

            if (namedArgument.Value.Value is int value)
                return (NodeLookupModeValue)value;
        }

        return NodeLookupModeValue.Auto;
    }

    private static string? InferNodeName(string fieldName)
    {
        var workingName = fieldName.TrimStart('_');
        if (workingName.StartsWith("m_", StringComparison.OrdinalIgnoreCase))
            workingName = workingName.Substring(2);

        workingName = workingName.TrimStart('_');
        if (string.IsNullOrWhiteSpace(workingName))
            return null;

        if (workingName.IndexOfAny(['_', '-', ' ']) >= 0)
        {
            var parts = workingName
                .Split(['_', '-', ' '], StringSplitOptions.RemoveEmptyEntries);

            return parts.Length == 0
                ? null
                : string.Concat(parts.Select(ToPascalToken));
        }

        return ToPascalToken(workingName);
    }

    private static string ToPascalToken(string token)
    {
        if (string.IsNullOrEmpty(token))
            return token;

        if (token.Length == 1)
            return token.ToUpperInvariant();

        return char.ToUpperInvariant(token[0]) + token.Substring(1);
    }

    private static string GenerateSource(
        TypeAnalysisInfo typeInfo,
        IReadOnlyList<NodeBindingModel> bindings,
        bool generateReadyOverride)
    {
        var sb = new StringBuilder()
            .AppendLine("// <auto-generated />")
            .AppendLine("#nullable enable");

        if (typeInfo.NamespaceName is not null)
        {
            sb.AppendLine()
                .Append("namespace ").Append(typeInfo.NamespaceName).Append(';').AppendLine();
        }

        sb.AppendLine()
            .Append("partial class ").Append(typeInfo.TypeName).Append(typeInfo.GenericParameters).AppendLine();

        foreach (var constraint in typeInfo.GenericConstraints)
            sb.Append("    ").Append(constraint).AppendLine();

        sb.AppendLine("{")
            .AppendLine($"    private void {InjectionMethodName}()")
            .AppendLine("    {");

        foreach (var binding in bindings)
        {
            var accessor = binding.Required ? "GetNode" : "GetNodeOrNull";
            var pathLiteral = EscapeStringLiteral(binding.Path);
            sb.Append("        ").Append(binding.FieldName).Append(" = ").Append(accessor).Append('<').Append(binding.FieldTypeDisplayName).Append(">(\"").Append(pathLiteral).AppendLine("\");");
        }

        sb.AppendLine("    }");

        if (generateReadyOverride)
        {
            sb.AppendLine()
                .AppendLine($"    partial void {ReadyHookMethodName}();")
                .AppendLine()
                .AppendLine("    public override void _Ready()")
                .AppendLine("    {")
                .AppendLine($"        {InjectionMethodName}();")
                .AppendLine($"        {ReadyHookMethodName}();")
                .AppendLine("    }");
        }

        sb.AppendLine("}");

        return sb.ToString();
    }

    private static string GetHintNameFromTypeKey(string typeKey)
    {
        return typeKey
            .Replace("global::", string.Empty)
            .Replace('<', '_')
            .Replace('>', '_')
            .Replace(',', '_')
            .Replace(" ", string.Empty)
            .Replace('.', '_') + ".GetNode.g.cs";
    }

    private static string EscapeStringLiteral(string value)
    {
        return value
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"");
    }

    private static List<List<FieldAnalysisModel>> GroupByTypeKey(EquatableArray<FieldAnalysisModel> items)
    {
        var groupMap = new Dictionary<string, List<FieldAnalysisModel>>(StringComparer.Ordinal);
        var orderedGroups = new List<List<FieldAnalysisModel>>();

        foreach (var item in items)
        {
            if (!groupMap.TryGetValue(item.Type.TypeKey, out var group))
            {
                group = [];
                groupMap.Add(item.Type.TypeKey, group);
                orderedGroups.Add(group);
            }

            group.Add(item);
        }

        return orderedGroups;
    }

    private readonly record struct TypeAnalysisInfo(
        string TypeKey,
        string TypeName,
        string? NamespaceName,
        string GenericParameters,
        EquatableArray<string> GenericConstraints,
        bool IsNested,
        bool IsPartial,
        bool HasInjectionMethodConflict,
        LocationInfo? InjectionMethodConflictLocation,
        bool HasReadyMethod,
        bool MissingReadyHook,
        LocationInfo? ReadyMethodLocation);

    private readonly record struct NodeBindingModel(
        string FieldName,
        string FieldTypeDisplayName,
        string Path,
        bool Required);

    private readonly record struct FieldAnalysisModel(
        TypeAnalysisInfo Type,
        LocationInfo? FieldLocation,
        NodeBindingModel? Binding,
        DiagnosticInfo? FieldDiagnostic);

    private enum NodeLookupModeValue
    {
        Auto = 0,
        UniqueName = 1,
        RelativePath = 2,
        AbsolutePath = 3,
    }
}
