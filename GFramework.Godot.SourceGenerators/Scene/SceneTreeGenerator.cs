// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using GFramework.Godot.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Diagnostics;
using GFramework.SourceGenerators.Common.Extensions;
using GFramework.SourceGenerators.Common.Incremental;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators.Scene;

/// <summary>
///     为标记了 <c>[SceneTree]</c> 的 <see langword="partial" /> Godot 节点生成强类型懒缓存 <c>Nodes</c> 场景访问器。
/// </summary>
[Generator]
public sealed class SceneTreeGenerator : IIncrementalGenerator
{
    private const string SceneTreeAttributeMetadataName =
        $"{PathContests.GodotSourceGeneratorsAbstractionsPath}.SceneTreeAttribute";

    private const string NodesPropertyName = "Nodes";
    private const string NodesContainerTypeName = "SceneTreeNodes";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var targets = context.SyntaxProvider.ForAttributeWithMetadataName(
                SceneTreeAttributeMetadataName,
                static (node, _) => node is ClassDeclarationSyntax,
                static (ctx, _) => TransformTarget(ctx))
            .Where(static item => item.HasValue)
            .Select(static (item, _) => item!.Value);

        var scenes = context.AdditionalTextsProvider
            .Where(static file => string.Equals(Path.GetExtension(file.Path), ".tscn", StringComparison.OrdinalIgnoreCase))
            .Select(static (file, ct) => TscnSceneParser.Parse(file, ct))
            .Collect()
            .Select(static (items, _) => new EquatableArray<TscnSceneModel>(items));

        var nodeScripts = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax { BaseList.Types.Count: > 0 },
                static (ctx, ct) => TransformNodeScriptCandidate(ctx, ct))
            .Where(static item => item.HasValue)
            .Select(static (item, _) => item!.Value)
            .Collect()
            .Select(static (items, _) => new EquatableArray<NodeScriptCandidate>(items));

        var knownGodotTypes = context.CompilationProvider
            .Select(static (compilation, _) => CollectKnownGodotNodeTypes(compilation));

        var combined = targets
            .Combine(scenes)
            .Combine(nodeScripts)
            .Combine(knownGodotTypes);

        context.RegisterSourceOutput(combined, static (spc, state) =>
            Execute(spc, state.Left.Left.Left, state.Left.Left.Right, state.Left.Right, state.Right));
    }

    private static SceneTreeTargetModel? TransformTarget(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetNode is not ClassDeclarationSyntax classDecl ||
            context.TargetSymbol is not INamedTypeSymbol typeSymbol ||
            context.Attributes.Length == 0)
        {
            return null;
        }

        var compilation = context.SemanticModel.Compilation;
        var godotNodeSymbol = compilation.GetTypeByMetadataName("Godot.Node");
        if (godotNodeSymbol is null)
            return null;

        var attr = context.Attributes[0];
        var explicitScenePath = attr.ConstructorArguments.Length == 1
            ? attr.ConstructorArguments[0].Value as string
            : null;
        var uniqueNamesOnly = attr.GetNamedArgument("UniqueNamesOnly", defaultValue: true);

        var hasNodesConflict = typeSymbol.GetMembers(NodesPropertyName).Any(static m => !m.IsImplicitlyDeclared);
        var hasContainerConflict = typeSymbol.GetMembers(NodesContainerTypeName).Any(static m => !m.IsImplicitlyDeclared);
        var isNested = typeSymbol.ContainingType is not null;
        var isPartial = typeSymbol.AreAllDeclarationsPartial();
        var derivesFromNode = typeSymbol.IsAssignableTo(godotNodeSymbol);

        var genericParameters = string.Empty;
        var genericConstraints = EquatableArray<string>.Empty;
        if (typeSymbol.TypeParameters.Length > 0)
        {
            var generics = typeSymbol.ResolveGenerics();
            genericParameters = generics.Parameters;
            genericConstraints = new EquatableArray<string>([.. generics.Constraints]);
        }

        // 仅在错误路径采集源码位置，避免有效文件行号变动触发增量缓存失效。
        var needsLocation = isNested || !isPartial || !derivesFromNode || hasNodesConflict || hasContainerConflict;
        var errorLocation = needsLocation ? LocationInfo.From(classDecl.Identifier.GetLocation()) : null;

        return new SceneTreeTargetModel(
            typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            typeSymbol.Name,
            typeSymbol.GetNamespace(),
            genericParameters,
            genericConstraints,
            TscnSceneParser.NormalizePath(classDecl.SyntaxTree.FilePath),
            explicitScenePath,
            uniqueNamesOnly,
            typeSymbol.IsSealed,
            IsPubliclyAccessible(typeSymbol),
            isNested,
            isPartial,
            derivesFromNode,
            hasNodesConflict,
            hasContainerConflict,
            errorLocation);
    }

    private static bool IsPubliclyAccessible(INamedTypeSymbol symbol)
    {
        for (var current = symbol; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public)
                return false;
        }

        return true;
    }

    private static NodeScriptCandidate? TransformNodeScriptCandidate(
        GeneratorSyntaxContext context,
        CancellationToken cancellationToken)
    {
        if (context.Node is not ClassDeclarationSyntax classDecl)
            return null;

        if (context.SemanticModel.GetDeclaredSymbol(classDecl, cancellationToken) is not INamedTypeSymbol symbol)
            return null;

        var godotNodeSymbol = context.SemanticModel.Compilation.GetTypeByMetadataName("Godot.Node");
        if (godotNodeSymbol is null || !symbol.IsAssignableTo(godotNodeSymbol))
            return null;

        return new NodeScriptCandidate(
            symbol.Name,
            symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            TscnSceneParser.NormalizePath(classDecl.SyntaxTree.FilePath),
            IsPubliclyAccessible(symbol));
    }

    private static EquatableArray<string> CollectKnownGodotNodeTypes(Compilation compilation)
    {
        var godotNs = compilation.GlobalNamespace
            .GetNamespaceMembers()
            .FirstOrDefault(static ns => string.Equals(ns.Name, "Godot", StringComparison.Ordinal));
        var nodeType = compilation.GetTypeByMetadataName("Godot.Node");
        if (godotNs is null || nodeType is null)
            return EquatableArray<string>.Empty;

        var names = ImmutableArray.CreateBuilder<string>();
        foreach (var type in godotNs.GetTypeMembers())
        {
            if (type.TypeKind == TypeKind.Class && type.IsAssignableTo(nodeType))
                names.Add(type.Name);
        }

        names.Sort(StringComparer.Ordinal);
        return new EquatableArray<string>(names.ToImmutable());
    }

    private static void Execute(
        SourceProductionContext context,
        SceneTreeTargetModel target,
        EquatableArray<TscnSceneModel> scenes,
        EquatableArray<NodeScriptCandidate> nodeScripts,
        EquatableArray<string> knownGodotTypes)
    {
        if (!ValidateTargetGuards(context, target))
            return;

        var matches = TscnSceneParser.FindMatchingScenes(
            scenes,
            target.ExplicitScenePath,
            target.TypeName,
            target.SourceFilePath);

        if (matches.Count == 0)
        {
            var hint = string.IsNullOrWhiteSpace(target.ExplicitScenePath)
                ? string.Empty
                : $" for '{target.ExplicitScenePath}'";
            context.ReportDiagnostic(Diagnostic.Create(
                SceneTreeDiagnostics.SceneFileNotFound,
                Location.None,
                target.TypeName,
                hint));
            return;
        }

        if (matches.Count > 1)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                SceneTreeDiagnostics.AmbiguousSceneFile,
                Location.None,
                target.TypeName,
                string.Join(", ", matches.Select(static m => m.FilePath))));
            return;
        }

        var selectedScene = matches[0];
        var godotTypeSet = new HashSet<string>(knownGodotTypes, StringComparer.Ordinal);
        var properties = BuildNodeProperties(context, selectedScene, target.UniqueNamesOnly, nodeScripts, godotTypeSet);
        var source = EmitSource(target, selectedScene, properties);
        context.AddSource(GetHintName(target.TypeKey), SourceText.From(source, Encoding.UTF8));
    }

    private static bool ValidateTargetGuards(SourceProductionContext context, SceneTreeTargetModel target)
    {
        if (target.IsNested)
        {
            context.ReportDiagnostic(DiagnosticInfo.Create(
                SceneTreeDiagnostics.NestedClassNotSupported,
                target.ErrorLocation,
                target.TypeName).ToDiagnostic());
            return false;
        }

        if (!target.IsPartial)
        {
            context.ReportDiagnostic(DiagnosticInfo.Create(
                CommonDiagnostics.ClassMustBePartial,
                target.ErrorLocation,
                target.TypeName).ToDiagnostic());
            return false;
        }

        if (!target.DerivesFromNode)
        {
            context.ReportDiagnostic(DiagnosticInfo.Create(
                SceneTreeDiagnostics.TypeMustDeriveFromNode,
                target.ErrorLocation,
                target.TypeName).ToDiagnostic());
            return false;
        }

        if (target.HasNodesConflict)
        {
            context.ReportDiagnostic(DiagnosticInfo.Create(
                CommonDiagnostics.GeneratedMethodNameConflict,
                target.ErrorLocation,
                target.TypeName,
                NodesPropertyName).ToDiagnostic());
            return false;
        }

        if (target.HasContainerConflict)
        {
            context.ReportDiagnostic(DiagnosticInfo.Create(
                CommonDiagnostics.GeneratedMethodNameConflict,
                target.ErrorLocation,
                target.TypeName,
                NodesContainerTypeName).ToDiagnostic());
            return false;
        }

        return true;
    }

    private static List<GeneratedSceneNodeProperty> BuildNodeProperties(
        SourceProductionContext context,
        TscnSceneModel scene,
        bool uniqueNamesOnly,
        EquatableArray<NodeScriptCandidate> nodeScripts,
        HashSet<string> godotTypes)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var results = new List<GeneratedSceneNodeProperty>();

        foreach (var node in scene.Nodes)
        {
            var isDirectChild = node.RelativePath.IndexOf('/') < 0;
            if (!node.IsUniqueName && (uniqueNamesOnly || !isDirectChild))
                continue;

            var baseId = SanitizeIdentifier(node.Name);
            var identifier = ResolveUniqueIdentifier(context, counts, node.Name, baseId);
            var fieldName = "_node_" + identifier;
            var lookupPath = node.IsUniqueName ? "%" + node.Name : node.RelativePath;
            var (typeName, isTypePublic) = ResolveNodeType(node, nodeScripts, godotTypes);
            results.Add(new GeneratedSceneNodeProperty(identifier, fieldName, lookupPath, typeName, isTypePublic));
        }

        return results;
    }

    private static (string TypeName, bool IsPubliclyAccessible) ResolveNodeType(
        TscnNodeModel node,
        EquatableArray<NodeScriptCandidate> nodeScripts,
        HashSet<string> godotTypes)
    {
        if (!string.IsNullOrWhiteSpace(node.ScriptResourcePath) &&
            node.ScriptResourcePath!.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
        {
            var suffix = TscnSceneParser.NormalizeResourceSuffix(node.ScriptResourcePath);
            var matched = ResolveScriptType(suffix, nodeScripts);
            if (matched.HasValue)
                return (matched.Value.FullyQualifiedName, matched.Value.IsPubliclyAccessible);
        }

        if (!string.IsNullOrEmpty(node.GodotType) && godotTypes.Contains(node.GodotType))
            return ("global::Godot." + node.GodotType, true);

        return ("global::Godot.Node", true);
    }

    private static NodeScriptCandidate? ResolveScriptType(
        string scriptSuffix,
        EquatableArray<NodeScriptCandidate> nodeScripts)
    {
        var pathMatches = new List<NodeScriptCandidate>();
        var nameMatches = new List<NodeScriptCandidate>();
        var expectedTypeName = Path.GetFileNameWithoutExtension(scriptSuffix);

        foreach (var candidate in nodeScripts)
        {
            if (string.Equals(candidate.SourceFilePath, scriptSuffix, StringComparison.OrdinalIgnoreCase) ||
                candidate.SourceFilePath.EndsWith("/" + scriptSuffix, StringComparison.OrdinalIgnoreCase))
            {
                if (!pathMatches.Exists(m => string.Equals(m.FullyQualifiedName, candidate.FullyQualifiedName, StringComparison.Ordinal)))
                    pathMatches.Add(candidate);
            }
            else if (string.Equals(candidate.TypeName, expectedTypeName, StringComparison.OrdinalIgnoreCase))
            {
                if (!nameMatches.Exists(m => string.Equals(m.FullyQualifiedName, candidate.FullyQualifiedName, StringComparison.Ordinal)))
                    nameMatches.Add(candidate);
            }
        }

        if (pathMatches.Count == 1)
            return pathMatches[0];

        if (pathMatches.Count > 1)
        {
            var namedInFile = pathMatches
                .Where(m => string.Equals(m.TypeName, expectedTypeName, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (namedInFile.Count == 1)
                return namedInFile[0];
        }

        return nameMatches.Count == 1 ? nameMatches[0] : null;
    }

    private static string EmitSource(
        SceneTreeTargetModel target,
        TscnSceneModel scene,
        List<GeneratedSceneNodeProperty> properties)
    {
        var accessibility = target.IsSealed ? "private" : "protected";
        var escapedFileName = EscapeXmlComment(scene.FileName);
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated />");
        sb.AppendLine("#nullable enable");

        if (target.NamespaceName is not null)
        {
            sb.AppendLine().Append("namespace ").Append(target.NamespaceName).AppendLine(";");
        }

        sb.AppendLine().Append("partial class ").Append(target.TypeName).Append(target.GenericParameters).AppendLine();
        foreach (var constraint in target.GenericConstraints)
            sb.Append("    ").AppendLine(constraint);

        sb.AppendLine("{");
        sb.Append("    private ").Append(NodesContainerTypeName).AppendLine("? __sceneTreeNodes_Generated;");
        sb.AppendLine();
        sb.AppendLine("    /// <summary>");
        sb.Append("    ///     获取与场景 <c>").Append(escapedFileName).AppendLine("</c> 绑定的强类型节点访问器。");
        sb.AppendLine("    /// </summary>");
        sb.Append("    ").Append(accessibility).Append(' ').Append(NodesContainerTypeName).Append(' ').Append(NodesPropertyName)
            .Append(" => __sceneTreeNodes_Generated ??= new ").Append(NodesContainerTypeName).AppendLine("(this);");
        sb.AppendLine();
        AppendNodesContainer(sb, target, escapedFileName, accessibility, properties);
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static void AppendNodesContainer(
        StringBuilder sb,
        SceneTreeTargetModel target,
        string escapedFileName,
        string containerAccessibility,
        List<GeneratedSceneNodeProperty> properties)
    {
        sb.AppendLine("    /// <summary>");
        sb.Append("    ///     场景 <c>").Append(escapedFileName).AppendLine("</c> 的强类型懒缓存节点集合。");
        sb.AppendLine("    /// </summary>");
        sb.Append("    ").Append(containerAccessibility).Append(" sealed class ").AppendLine(NodesContainerTypeName);
        sb.AppendLine("    {");
        sb.AppendLine("        private readonly global::Godot.Node __sceneTreeOwner;");
        foreach (var prop in properties)
        {
            sb.Append("        private ").Append(prop.TypeName).Append("? ").Append(prop.FieldName).AppendLine(";");
        }

        sb.AppendLine();
        sb.AppendLine("        /// <summary>");
        sb.AppendLine("        ///     初始化与指定场景根节点绑定的懒缓存节点容器；节点引用随宿主生命周期有效并在释放后自动失效。");
        sb.AppendLine("        /// </summary>");
        sb.AppendLine("        /// <param name=\"owner\">作为节点查找起点的宿主场景节点。</param>");
        sb.Append("        internal ").Append(NodesContainerTypeName).AppendLine("(global::Godot.Node owner) => __sceneTreeOwner = owner;");

        foreach (var prop in properties)
        {
            var pathLiteral = SymbolDisplay.FormatLiteral(prop.LookupPath, quote: true);
            var propAccessibility = target.IsPubliclyAccessible && !target.IsSealed && !prop.IsTypePubliclyAccessible
                ? "internal"
                : "public";
            sb.AppendLine();
            sb.AppendLine("        /// <summary>");
            sb.Append("        ///     获取场景节点 <c>").Append(EscapeXmlComment(prop.LookupPath)).AppendLine("</c>。");
            sb.AppendLine("        /// </summary>");
            sb.Append("        ").Append(propAccessibility).Append(' ').Append(prop.TypeName).Append(' ').Append(prop.Identifier).Append(" => ")
                .Append(prop.FieldName).Append(" is not null && global::Godot.GodotObject.IsInstanceValid(").Append(prop.FieldName).Append(") ? ")
                .Append(prop.FieldName).Append(" : (").Append(prop.FieldName).Append(" = __sceneTreeOwner.GetNode<").Append(prop.TypeName).Append(">(").Append(pathLiteral).AppendLine("));");
        }

        sb.AppendLine();
        sb.AppendLine("        /// <summary>");
        sb.AppendLine("        ///     清空已缓存的场景节点引用。");
        sb.AppendLine("        /// </summary>");
        sb.AppendLine("        public void ClearCache()");
        sb.AppendLine("        {");
        foreach (var prop in properties)
            sb.Append("            ").Append(prop.FieldName).AppendLine(" = null;");
        sb.AppendLine("        }");
        sb.AppendLine("    }");
    }

    private static string ResolveUniqueIdentifier(
        SourceProductionContext context,
        Dictionary<string, int> counts,
        string originalName,
        string baseIdentifier)
    {
        if (!counts.TryGetValue(baseIdentifier, out var count))
        {
            counts.Add(baseIdentifier, 1);
            return baseIdentifier;
        }

        count++;
        counts[baseIdentifier] = count;
        context.ReportDiagnostic(Diagnostic.Create(
            SceneTreeDiagnostics.NodeIdentifierCollision,
            Location.None,
            originalName,
            baseIdentifier));

        return $"{baseIdentifier}_{count.ToString(CultureInfo.InvariantCulture)}";
    }

    private static string SanitizeIdentifier(string rawName)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();
        foreach (var ch in rawName)
        {
            if (char.IsLetterOrDigit(ch))
            {
                current.Append(ch);
                continue;
            }

            FlushToken(tokens, current);
        }

        FlushToken(tokens, current);
        var id = tokens.Count == 0 ? "Node" : string.Concat(tokens);
        if (!SyntaxFacts.IsIdentifierStartCharacter(id[0]))
            id = "Node" + id;

        if (SyntaxFacts.GetKeywordKind(id) != SyntaxKind.None ||
            id is NodesContainerTypeName or "ClearCache" or "Equals" or "GetHashCode" or "GetType" or "ToString")
        {
            id += "Node";
        }

        return id;
    }

    private static string EscapeXmlComment(string value) =>
        value
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\r", "\\r")
            .Replace("\n", "\\n")
            .Replace("\u0085", "\\u0085")
            .Replace("\u2028", "\\u2028")
            .Replace("\u2029", "\\u2029");

    private static void FlushToken(List<string> tokens, StringBuilder buffer)
    {
        if (buffer.Length == 0)
            return;

        var token = buffer.ToString();
        buffer.Clear();
        tokens.Add(token.Length == 1
            ? token.ToUpperInvariant()
            : char.ToUpperInvariant(token[0]) + token.Substring(1));
    }

    private static string GetHintName(string typeKey)
    {
        var sanitized = typeKey
            .Replace("global::", string.Empty)
            .Replace('<', '_')
            .Replace('>', '_')
            .Replace(',', '_')
            .Replace(" ", string.Empty)
            .Replace('.', '_');
        var hash = ComputeFnv1a32(typeKey).ToString("x8", CultureInfo.InvariantCulture);
        return $"{sanitized}_{hash}.SceneTree.g.cs";
    }

    private static uint ComputeFnv1a32(string text)
    {
        const uint offsetBasis = 2166136261u;
        const uint prime = 16777619u;
        var hash = offsetBasis;
        foreach (var ch in text)
        {
            hash ^= ch;
            hash *= prime;
        }

        return hash;
    }

    private readonly record struct SceneTreeTargetModel(
        string TypeKey,
        string TypeName,
        string? NamespaceName,
        string GenericParameters,
        EquatableArray<string> GenericConstraints,
        string SourceFilePath,
        string? ExplicitScenePath,
        bool UniqueNamesOnly,
        bool IsSealed,
        bool IsPubliclyAccessible,
        bool IsNested,
        bool IsPartial,
        bool DerivesFromNode,
        bool HasNodesConflict,
        bool HasContainerConflict,
        LocationInfo? ErrorLocation);

    private readonly record struct NodeScriptCandidate(
        string TypeName,
        string FullyQualifiedName,
        string SourceFilePath,
        bool IsPubliclyAccessible);

    /// <summary>
    ///     描述待生成的单个强类型场景节点属性及其缓存字段元数据。
    /// </summary>
    /// <param name="identifier">生成的属性标识符。</param>
    /// <param name="fieldName">生成的私有缓存字段名。</param>
    /// <param name="lookupPath">传给 <c>GetNode</c> 的查找路径。</param>
    /// <param name="typeName">完全限定的节点类型名。</param>
    /// <param name="isTypePubliclyAccessible">节点类型是否公开可访问。</param>
    private sealed class GeneratedSceneNodeProperty(
        string identifier,
        string fieldName,
        string lookupPath,
        string typeName,
        bool isTypePubliclyAccessible)
    {
        /// <summary>获取生成的属性标识符。</summary>
        public string Identifier { get; } = identifier;

        /// <summary>获取生成的缓存字段名。</summary>
        public string FieldName { get; } = fieldName;

        /// <summary>获取传给 <c>GetNode</c> 的节点路径。</summary>
        public string LookupPath { get; } = lookupPath;

        /// <summary>获取完全限定的节点类型名。</summary>
        public string TypeName { get; } = typeName;

        /// <summary>获取目标节点类型是否公开可访问。</summary>
        public bool IsTypePubliclyAccessible { get; } = isTypePubliclyAccessible;
    }
}
