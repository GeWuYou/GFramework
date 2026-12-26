// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using GFramework.Godot.SourceGenerators.Analysis;
using GFramework.Godot.SourceGenerators.Diagnostics;
using GFramework.Godot.SourceGenerators.Scene;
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

    private const string SceneTreeAttributeMetadataName =
        $"{PathContests.GodotSourceGeneratorsAbstractionsPath}.SceneTreeAttribute";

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
            .Where(static item => item.HasValue)
            .Select(static (item, _) => item!.Value)
            .Collect()
            .Select(static (items, _) => new EquatableArray<FieldAnalysisModel>(items));

        var scenes = context.AdditionalTextsProvider
            .Where(static file => string.Equals(Path.GetExtension(file.Path), ".tscn", StringComparison.OrdinalIgnoreCase))
            .Select(static (file, ct) => TscnSceneParser.Parse(file, ct))
            .Collect()
            .Select(static (items, _) => new EquatableArray<TscnSceneModel>(items));

        var godotTypeMap = context.CompilationProvider
            .Select(static (compilation, _) => ExtractGodotTypeHierarchy(compilation));

        context.RegisterSourceOutput(models, static (spc, items) => EmitSources(spc, items));

        var diagnostics = models.SelectMany(static (items, _) => CollectDiagnostics(items));
        context.RegisterSourceOutput(
            diagnostics.Combine(context.CompilationProvider),
            static (spc, pair) => spc.ReportDiagnostic(pair.Left.ToDiagnostic(pair.Right)));

        var sceneDiagnostics = models
            .Combine(scenes)
            .Combine(godotTypeMap)
            .SelectMany(static (state, _) => CollectSceneValidationDiagnostics(
                state.Left.Left,
                state.Left.Right,
                state.Right));
        context.RegisterSourceOutput(
            sceneDiagnostics.Combine(context.CompilationProvider),
            static (spc, pair) => ReportSceneValidationDiagnostic(spc, pair.Left, pair.Right));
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

        var explicitScenePath = ResolveExplicitScenePath(compilation, typeSymbol);
        var sourceFilePath = typeSymbol.Locations
            .Select(static l => l.SourceTree?.FilePath)
            .FirstOrDefault(static p => !string.IsNullOrWhiteSpace(p));

        var metadataName = typeSymbol.GetStableHintName(string.Empty);
        return new TypeAnalysisInfo(
            typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            metadataName,
            typeSymbol.GetStableHintName("GetNode.g.cs"),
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
            readyMethodLocation,
            sourceFilePath is null ? string.Empty : TscnSceneParser.NormalizePath(sourceFilePath),
            explicitScenePath);
    }

    private static string? ResolveExplicitScenePath(Compilation compilation, INamedTypeSymbol typeSymbol)
    {
        var sceneTreeAttr = compilation.GetTypeByMetadataName(SceneTreeAttributeMetadataName);
        if (sceneTreeAttr is null)
            return null;

        var attr = typeSymbol.GetAttributes().FirstOrDefault(a =>
            SymbolEqualityComparer.Default.Equals(a.AttributeClass, sceneTreeAttr));
        return attr is { ConstructorArguments.Length: 1 } ? attr.ConstructorArguments[0].Value as string : null;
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
            typeInfo.HintName,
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

        var nonNullableFieldType = fieldSymbol.Type.WithNullableAnnotation(NullableAnnotation.None);
        var fieldTypeDisplayName = nonNullableFieldType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var fieldTypeSimpleName = nonNullableFieldType.Name;
        var fieldTypeBaseNames = ExtractBaseTypeSimpleNames(nonNullableFieldType as INamedTypeSymbol);

        binding = new NodeBindingModel(
            fieldSymbol.Name,
            fieldTypeDisplayName,
            fieldTypeSimpleName,
            fieldTypeBaseNames,
            path,
            ResolveRequired(fieldSymbol, attribute));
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

    private static bool ResolveRequired(IFieldSymbol fieldSymbol, AttributeData attribute)
    {
        foreach (var namedArg in attribute.NamedArguments)
        {
            if (string.Equals(namedArg.Key, "Required", StringComparison.Ordinal) &&
                namedArg.Value.Value is bool explicitRequired)
            {
                return explicitRequired;
            }
        }

        // 未显式指定 Required 时，可空字段（如 Button?）默认视为可选节点（GetNodeOrNull）。
        return fieldSymbol.NullableAnnotation != NullableAnnotation.Annotated;
    }

    private static EquatableArray<string> ExtractBaseTypeSimpleNames(INamedTypeSymbol? symbol)
    {
        var builder = ImmutableArray.CreateBuilder<string>();
        var current = symbol;
        while (current is not null)
        {
            builder.Add(current.Name);
            current = current.BaseType;
        }

        return new EquatableArray<string>(builder.ToImmutable());
    }

    private static EquatableArray<GodotTypeHierarchyEntry> ExtractGodotTypeHierarchy(Compilation compilation)
    {
        var godotNs = compilation.GlobalNamespace
            .GetNamespaceMembers()
            .FirstOrDefault(static ns => string.Equals(ns.Name, "Godot", StringComparison.Ordinal));
        var nodeType = compilation.GetTypeByMetadataName("Godot.Node");
        if (godotNs is null || nodeType is null)
            return EquatableArray<GodotTypeHierarchyEntry>.Empty;

        var entries = ImmutableArray.CreateBuilder<GodotTypeHierarchyEntry>();
        foreach (var type in godotNs.GetTypeMembers())
        {
            if (type.TypeKind == TypeKind.Class && type.IsAssignableTo(nodeType))
            {
                entries.Add(new GodotTypeHierarchyEntry(type.Name, ExtractBaseTypeSimpleNames(type)));
            }
        }

        entries.Sort(static (a, b) => StringComparer.Ordinal.Compare(a.TypeName, b.TypeName));
        return new EquatableArray<GodotTypeHierarchyEntry>(entries.ToImmutable());
    }

    private static ImmutableArray<SceneValidationDiagnostic> CollectSceneValidationDiagnostics(
        EquatableArray<FieldAnalysisModel> items,
        EquatableArray<TscnSceneModel> scenes,
        EquatableArray<GodotTypeHierarchyEntry> godotTypeHierarchy)
    {
        if (items.IsDefaultOrEmpty || scenes.IsDefaultOrEmpty)
            return [];

        var hierarchyLookup = new Dictionary<string, EquatableArray<string>>(StringComparer.Ordinal);
        foreach (var entry in godotTypeHierarchy)
            hierarchyLookup[entry.TypeName] = entry.BaseTypeNames;

        ImmutableArray<SceneValidationDiagnostic>.Builder? builder = null;
        foreach (var group in GroupByTypeKey(items))
        {
            ValidateTypeBindingsAgainstScene(group, scenes, hierarchyLookup, ref builder);
        }

        return builder is null ? [] : builder.ToImmutable();
    }

    private static void ReportSceneValidationDiagnostic(
        SourceProductionContext context,
        SceneValidationDiagnostic item,
        Compilation compilation)
    {
        Location? fieldLocation = null;
        var typeSymbol = compilation.GetTypeByMetadataName(item.TypeMetadataName);
        if (typeSymbol is not null)
        {
            foreach (var member in typeSymbol.GetMembers(item.FieldName))
            {
                if (member is IFieldSymbol field)
                {
                    fieldLocation = field.Locations.FirstOrDefault();
                    break;
                }
            }
        }

        context.ReportDiagnostic(
            DiagnosticInfo.Create(item.Descriptor, fieldLocation, [.. item.MessageArgs]).ToDiagnostic(compilation));
    }

    private static void ValidateTypeBindingsAgainstScene(
        IReadOnlyList<FieldAnalysisModel> group,
        EquatableArray<TscnSceneModel> scenes,
        Dictionary<string, EquatableArray<string>> hierarchyLookup,
        ref ImmutableArray<SceneValidationDiagnostic>.Builder? builder)
    {
        var typeInfo = group[0].Type;
        var matches = TscnSceneParser.FindMatchingScenes(
            scenes,
            typeInfo.ExplicitScenePath,
            typeInfo.TypeName,
            typeInfo.SourceFilePath);

        if (matches.Count != 1)
            return;

        var scene = matches[0];
        foreach (var item in group)
        {
            if (!item.Binding.HasValue)
                continue;

            ValidateSingleBindingAgainstScene(typeInfo.TypeMetadataName, item.Binding.Value, scene, hierarchyLookup, ref builder);
        }
    }

    private static void ValidateSingleBindingAgainstScene(
        string typeMetadataName,
        NodeBindingModel binding,
        TscnSceneModel scene,
        Dictionary<string, EquatableArray<string>> hierarchyLookup,
        ref ImmutableArray<SceneValidationDiagnostic>.Builder? builder)
    {
        if (binding.Path.StartsWith(GodotAbsolutePathPrefix, StringComparison.Ordinal) ||
            string.Equals(binding.Path, ".", StringComparison.Ordinal))
        {
            return;
        }

        var matchedNode = FindSceneNode(scene, binding.Path);
        if (!matchedNode.HasValue)
        {
            if (binding.Required && !TraversesInstancedSubScene(scene, binding.Path))
            {
                builder ??= ImmutableArray.CreateBuilder<SceneValidationDiagnostic>();
                builder.Add(new SceneValidationDiagnostic(
                    GetNodeDiagnostics.SceneNodeNotFound,
                    typeMetadataName,
                    binding.FieldName,
                    new EquatableArray<string>([binding.FieldName, binding.Path, scene.FileName])));
            }

            return;
        }

        ValidateBindingNodeType(typeMetadataName, binding, matchedNode.Value, scene.FileName, hierarchyLookup, ref builder);
    }

    private static bool TraversesInstancedSubScene(TscnSceneModel scene, string path)
    {
        if (path.StartsWith(GodotUniqueNamePrefix, StringComparison.Ordinal))
            return false;

        foreach (var node in scene.Nodes)
        {
            if (node.IsInstancedScene &&
                path.StartsWith(node.RelativePath + "/", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static TscnNodeModel? FindSceneNode(TscnSceneModel scene, string path)
    {
        if (path.StartsWith(GodotUniqueNamePrefix, StringComparison.Ordinal))
        {
            var uniqueName = path.Substring(GodotUniqueNamePrefix.Length);
            foreach (var node in scene.Nodes)
            {
                if (node.IsUniqueName && string.Equals(node.Name, uniqueName, StringComparison.Ordinal))
                    return node;
            }

            return null;
        }

        foreach (var node in scene.Nodes)
        {
            if (string.Equals(node.RelativePath, path, StringComparison.Ordinal))
                return node;
        }

        return null;
    }

    private static void ValidateBindingNodeType(
        string typeMetadataName,
        NodeBindingModel binding,
        TscnNodeModel sceneNode,
        string sceneFileName,
        Dictionary<string, EquatableArray<string>> hierarchyLookup,
        ref ImmutableArray<SceneValidationDiagnostic>.Builder? builder)
    {
        if (sceneNode.IsInstancedScene || string.IsNullOrEmpty(sceneNode.GodotType))
            return;

        if (!hierarchyLookup.TryGetValue(sceneNode.GodotType, out var sceneNodeAncestors))
            return;

        if (ContainsTypeName(sceneNodeAncestors, binding.FieldTypeSimpleName))
            return;

        // 当场景节点挂有自定义脚本且字段类型继承自该 Godot 内置类型时，运行时脚本可能就是该派生类。
        if (!string.IsNullOrEmpty(sceneNode.ScriptResourcePath) &&
            ContainsTypeName(binding.FieldTypeBaseNames, sceneNode.GodotType))
        {
            return;
        }

        builder ??= ImmutableArray.CreateBuilder<SceneValidationDiagnostic>();
        builder.Add(new SceneValidationDiagnostic(
            GetNodeDiagnostics.SceneNodeTypeMismatch,
            typeMetadataName,
            binding.FieldName,
            new EquatableArray<string>([binding.FieldName, binding.FieldTypeSimpleName, binding.Path, sceneFileName, sceneNode.GodotType])));
    }

    private static bool ContainsTypeName(EquatableArray<string> names, string target)
    {
        foreach (var name in names)
        {
            if (string.Equals(name, target, StringComparison.Ordinal))
                return true;
        }

        return false;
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
            var pathLiteral = SymbolDisplay.FormatLiteral(binding.Path, quote: true);
            sb.Append("        ").Append(binding.FieldName).Append(" = ").Append(accessor).Append('<').Append(binding.FieldTypeDisplayName).Append(">(").Append(pathLiteral).AppendLine(");");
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
        string TypeMetadataName,
        string HintName,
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
        LocationInfo? ReadyMethodLocation,
        string SourceFilePath,
        string? ExplicitScenePath);

    private readonly record struct SceneValidationDiagnostic(
        DiagnosticDescriptor Descriptor,
        string TypeMetadataName,
        string FieldName,
        EquatableArray<string> MessageArgs);

    private readonly record struct NodeBindingModel(
        string FieldName,
        string FieldTypeDisplayName,
        string FieldTypeSimpleName,
        EquatableArray<string> FieldTypeBaseNames,
        string Path,
        bool Required);

    private readonly record struct GodotTypeHierarchyEntry(
        string TypeName,
        EquatableArray<string> BaseTypeNames);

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
