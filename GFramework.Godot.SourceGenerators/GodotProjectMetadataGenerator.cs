// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using GFramework.Godot.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Extensions;
using GFramework.SourceGenerators.Common.Incremental;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.Godot.SourceGenerators;

/// <summary>
///     读取 <c>project.godot</c> 项目元数据，并生成 AutoLoad 与 Input Action 的强类型访问入口。
/// </summary>
/// <remarks>
///     该生成器把 Godot 项目层面的事实模型暴露为稳定的编译期 API：
///     <list type="bullet">
///         <item>
///             <description>从 <c>[autoload]</c> 段生成统一访问入口，并在可唯一解析到 C# 节点类型时生成强类型属性。</description>
///         </item>
///         <item>
///             <description>从 <c>[input]</c> 段生成输入动作常量，避免手写魔法字符串。</description>
///         </item>
///     </list>
///     对于类型映射冲突或标识符冲突，该生成器会优先给出诊断并退化为可工作的稳定输出，而不是静默生成不确定代码。
/// </remarks>
[Generator]
public sealed class GodotProjectMetadataGenerator : IIncrementalGenerator
{
    private const string ProjectFileName = "project.godot";
    private const string GeneratedNamespace = $"{PathContests.GodotNamespace}.Generated";

    private const string AutoLoadAttributeMetadataName =
        $"{PathContests.GodotSourceGeneratorsAbstractionsPath}.AutoLoadAttribute";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var hasGodotNode = context.CompilationProvider
            .Select(static (compilation, _) => compilation.GetTypeByMetadataName("Godot.Node") is not null);

        var projectFiles = context.AdditionalTextsProvider
            .Where(static file =>
                string.Equals(Path.GetFileName(file.Path), ProjectFileName, StringComparison.OrdinalIgnoreCase))
            .Select(static (file, cancellationToken) => ParseProjectFile(file, cancellationToken))
            .Collect()
            .Select(static (items, _) => new EquatableArray<ProjectMetadataParseResult>(items));

        var typeCandidates = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax
                {
                    BaseList.Types.Count: > 0,
                } or ClassDeclarationSyntax
                {
                    AttributeLists.Count: > 0,
                },
                static (syntaxContext, cancellationToken) => TransformTypeCandidate(syntaxContext, cancellationToken))
            .Collect()
            .Select(static (items, _) => ToEquatableTypeModels(items));

        var generationInput = hasGodotNode.Combine(projectFiles).Combine(typeCandidates);
        context.RegisterSourceOutput(generationInput, static (productionContext, input) =>
            Execute(productionContext, input.Left.Left, input.Left.Right, input.Right));

        var invalidAutoLoadDiagnostics = generationInput.SelectMany(static (input, _) =>
            CollectInvalidAutoLoadDiagnostics(input.Left.Left, input.Left.Right, input.Right));
        context.RegisterSourceOutput(
            invalidAutoLoadDiagnostics.Combine(context.CompilationProvider),
            static (productionContext, pair) =>
                productionContext.ReportDiagnostic(pair.Left.ToDiagnostic(pair.Right)));
    }

    private static ImmutableArray<DiagnosticInfo> CollectInvalidAutoLoadDiagnostics(
        bool hasGodotNode,
        EquatableArray<ProjectMetadataParseResult> projectFileResults,
        EquatableArray<GodotAutoLoadTypeModel> typeCandidates)
    {
        if (!hasGodotNode || projectFileResults.IsDefaultOrEmpty || typeCandidates.IsDefaultOrEmpty)
            return [];

        ImmutableArray<DiagnosticInfo>.Builder? builder = null;
        foreach (var candidate in typeCandidates)
        {
            if (!candidate.HasAutoLoadAttribute || candidate.DerivesFromNode)
                continue;

            builder ??= ImmutableArray.CreateBuilder<DiagnosticInfo>();
            builder.Add(DiagnosticInfo.Create(
                GodotProjectDiagnostics.AutoLoadTypeMustDeriveFromNode,
                candidate.IdentifierLocation,
                candidate.MinimalDisplayName));
        }

        return builder is null ? [] : builder.ToImmutable();
    }

    private static EquatableArray<GodotAutoLoadTypeModel> ToEquatableTypeModels(
        ImmutableArray<GodotAutoLoadTypeModel?> items)
    {
        if (items.IsDefaultOrEmpty)
            return EquatableArray<GodotAutoLoadTypeModel>.Empty;

        ImmutableArray<GodotAutoLoadTypeModel>.Builder? builder = null;
        foreach (var item in items)
        {
            if (!item.HasValue)
                continue;

            builder ??= ImmutableArray.CreateBuilder<GodotAutoLoadTypeModel>();
            builder.Add(item.Value);
        }

        return builder is null
            ? EquatableArray<GodotAutoLoadTypeModel>.Empty
            : new EquatableArray<GodotAutoLoadTypeModel>(builder.ToImmutable());
    }

    private static GodotAutoLoadTypeModel? TransformTypeCandidate(
        GeneratorSyntaxContext context,
        CancellationToken cancellationToken)
    {
        if (context.Node is not ClassDeclarationSyntax classDeclaration)
            return null;

        if (context.SemanticModel.GetDeclaredSymbol(classDeclaration, cancellationToken) is not INamedTypeSymbol typeSymbol)
            return null;

        var compilation = context.SemanticModel.Compilation;
        var godotNodeSymbol = compilation.GetTypeByMetadataName("Godot.Node");
        if (godotNodeSymbol is null)
            return null;

        var derivesFromNode = typeSymbol.IsAssignableTo(godotNodeSymbol);
        var autoLoadAttributeSymbol = compilation.GetTypeByMetadataName(AutoLoadAttributeMetadataName);
        var autoLoadAttribute = autoLoadAttributeSymbol is null
            ? null
            : typeSymbol.GetAttributes().FirstOrDefault(attribute =>
                SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, autoLoadAttributeSymbol));

        if (!derivesFromNode && autoLoadAttribute is null)
            return null;

        var hasAutoLoadAttribute = autoLoadAttribute is not null;
        string? explicitAutoLoadName = null;
        if (autoLoadAttribute is not null && TryGetAutoLoadName(autoLoadAttribute, out var resolvedName))
        {
            explicitAutoLoadName = resolvedName;
        }

        // 仅在需要报告非 Godot.Node 诊断时记录标识符位置，避免有效节点类文件行号变动触发缓存失效。
        var identifierLocation = !derivesFromNode && hasAutoLoadAttribute
            ? LocationInfo.From(classDeclaration.Identifier.GetLocation())
            : null;

        return new GodotAutoLoadTypeModel(
            typeSymbol.Name,
            typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            typeSymbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat),
            typeSymbol.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
            derivesFromNode,
            hasAutoLoadAttribute,
            explicitAutoLoadName,
            identifierLocation);
    }

    private static void Execute(
        SourceProductionContext context,
        bool hasGodotNode,
        EquatableArray<ProjectMetadataParseResult> projectFileResults,
        EquatableArray<GodotAutoLoadTypeModel> typeCandidates)
    {
        if (projectFileResults.IsDefaultOrEmpty)
            return;

        var projectResult = projectFileResults
            .OrderBy(static result => result.FilePath, StringComparer.OrdinalIgnoreCase)
            .First();

        foreach (var diagnostic in projectResult.Diagnostics)
        {
            context.ReportDiagnostic(diagnostic.ToDiagnostic());
        }

        if (!hasGodotNode)
            return;

        var typedMappings = BuildTypedMappings(context, projectResult, typeCandidates);

        if (projectResult.AutoLoads.Length > 0)
        {
            var autoLoadMembers = CreateAutoLoadMembers(context, projectResult, typedMappings);
            context.AddSource(
                "GFramework_Godot_Generated_AutoLoads.g.cs",
                SourceText.From(GenerateAutoLoadSource(autoLoadMembers), Encoding.UTF8));
        }

        if (projectResult.InputActions.Length > 0)
        {
            var inputActionMembers = CreateInputActionMembers(context, projectResult);
            context.AddSource(
                "GFramework_Godot_Generated_InputActions.g.cs",
                SourceText.From(GenerateInputActionsSource(inputActionMembers), Encoding.UTF8));
        }
    }

    private static Dictionary<string, GodotAutoLoadTypeModel> BuildTypedMappings(
        SourceProductionContext context,
        ProjectMetadataParseResult projectResult,
        EquatableArray<GodotAutoLoadTypeModel> typeCandidates)
    {
        var projectAutoLoadNames = new HashSet<string>(
            projectResult.AutoLoads.Select(static entry => entry.Name),
            StringComparer.Ordinal);

        var explicitMappings = new Dictionary<string, List<GodotAutoLoadTypeModel>>(StringComparer.Ordinal);
        var implicitCandidates = new Dictionary<string, List<GodotAutoLoadTypeModel>>(StringComparer.Ordinal);
        CollectMappingCandidates(
            typeCandidates,
            projectAutoLoadNames,
            explicitMappings,
            implicitCandidates);

        return ResolveTypedMappings(context, projectAutoLoadNames, explicitMappings, implicitCandidates);
    }

    private static void CollectMappingCandidates(
        EquatableArray<GodotAutoLoadTypeModel> typeCandidates,
        ISet<string> projectAutoLoadNames,
        IDictionary<string, List<GodotAutoLoadTypeModel>> explicitMappings,
        IDictionary<string, List<GodotAutoLoadTypeModel>> implicitCandidates)
    {
        foreach (var candidate in typeCandidates)
        {
            if (candidate.DerivesFromNode)
            {
                if (!implicitCandidates.TryGetValue(candidate.TypeName, out var implicitList))
                {
                    implicitList = [];
                    implicitCandidates.Add(candidate.TypeName, implicitList);
                }

                implicitList.Add(candidate);
            }

            if (!candidate.HasAutoLoadAttribute || !candidate.DerivesFromNode)
                continue;

            if (candidate.ExplicitAutoLoadName is null ||
                !projectAutoLoadNames.Contains(candidate.ExplicitAutoLoadName))
            {
                continue;
            }

            if (!explicitMappings.TryGetValue(candidate.ExplicitAutoLoadName, out var explicitList))
            {
                explicitList = [];
                explicitMappings.Add(candidate.ExplicitAutoLoadName, explicitList);
            }

            explicitList.Add(candidate);
        }
    }

    private static Dictionary<string, GodotAutoLoadTypeModel> ResolveTypedMappings(
        SourceProductionContext context,
        IEnumerable<string> projectAutoLoadNames,
        IReadOnlyDictionary<string, List<GodotAutoLoadTypeModel>> explicitMappings,
        IReadOnlyDictionary<string, List<GodotAutoLoadTypeModel>> implicitCandidates)
    {
        var resolvedMappings = new Dictionary<string, GodotAutoLoadTypeModel>(StringComparer.Ordinal);

        foreach (var projectAutoLoadName in projectAutoLoadNames.OrderBy(static name => name, StringComparer.Ordinal))
        {
            // 显式 [AutoLoad] 映射优先于按类型名推断，因为它代表了用户给出的稳定契约。
            if (explicitMappings.TryGetValue(projectAutoLoadName, out var explicitList))
            {
                var distinctExplicitTypes = DistinctTypeModels(explicitList);

                if (distinctExplicitTypes.Length == 1)
                {
                    resolvedMappings.Add(projectAutoLoadName, distinctExplicitTypes[0]);
                }
                else if (distinctExplicitTypes.Length > 1)
                {
                    ReportDuplicateAutoLoadMapping(context, projectAutoLoadName, distinctExplicitTypes);
                }

                continue;
            }

            if (!implicitCandidates.TryGetValue(projectAutoLoadName, out var implicitList))
                continue;

            var distinctImplicitTypes = DistinctTypeModels(implicitList);

            if (distinctImplicitTypes.Length == 1)
            {
                resolvedMappings.Add(projectAutoLoadName, distinctImplicitTypes[0]);
            }
            else if (distinctImplicitTypes.Length > 1)
            {
                // 隐式推断只在唯一命中时才安全；出现同名候选时改为诊断并退化成 Godot.Node。
                ReportDuplicateAutoLoadMapping(context, projectAutoLoadName, distinctImplicitTypes);
            }
        }

        return resolvedMappings;
    }

    private static bool TryGetAutoLoadName(AttributeData attribute, out string autoLoadName)
    {
        autoLoadName = string.Empty;

        if (attribute.ConstructorArguments.Length != 1 ||
            attribute.ConstructorArguments[0].Value is not string rawName ||
            string.IsNullOrWhiteSpace(rawName))
        {
            return false;
        }

        autoLoadName = rawName;
        return true;
    }

    private static void ReportDuplicateAutoLoadMapping(
        SourceProductionContext context,
        string autoLoadName,
        IEnumerable<GodotAutoLoadTypeModel> duplicateTypes)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            GodotProjectDiagnostics.DuplicateAutoLoadMapping,
            Location.None,
            autoLoadName,
            string.Join(
                ", ",
                duplicateTypes.Select(static type => type.ErrorDisplayName))));
    }

    private static IReadOnlyList<GeneratedAutoLoadMember> CreateAutoLoadMembers(
        SourceProductionContext context,
        ProjectMetadataParseResult projectResult,
        IReadOnlyDictionary<string, GodotAutoLoadTypeModel> typedMappings)
    {
        var identifierCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        var members = new List<GeneratedAutoLoadMember>(projectResult.AutoLoads.Length);

        foreach (var entry in projectResult.AutoLoads)
        {
            var baseIdentifier = SanitizeIdentifier(entry.Name, "AutoLoad");
            var identifier = ResolveUniqueIdentifier(
                context,
                identifierCounts,
                entry.Name,
                baseIdentifier,
                GodotProjectDiagnostics.AutoLoadIdentifierCollision);

            var typeName = typedMappings.TryGetValue(entry.Name, out var typeModel)
                ? typeModel.FullyQualifiedName
                : "global::Godot.Node";

            members.Add(new GeneratedAutoLoadMember(entry.Name, identifier, typeName, entry.ResourcePath));
        }

        return members;
    }

    private static IReadOnlyList<GeneratedInputActionMember> CreateInputActionMembers(
        SourceProductionContext context,
        ProjectMetadataParseResult projectResult)
    {
        var identifierCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        var members = new List<GeneratedInputActionMember>(projectResult.InputActions.Length);

        foreach (var actionName in projectResult.InputActions)
        {
            var baseIdentifier = SanitizeIdentifier(actionName, "Action");
            var identifier = ResolveUniqueIdentifier(
                context,
                identifierCounts,
                actionName,
                baseIdentifier,
                GodotProjectDiagnostics.InputActionIdentifierCollision);

            members.Add(new GeneratedInputActionMember(actionName, identifier));
        }

        return members;
    }

    private static string ResolveUniqueIdentifier(
        SourceProductionContext context,
        IDictionary<string, int> identifierCounts,
        string originalName,
        string baseIdentifier,
        DiagnosticDescriptor collisionDiagnostic)
    {
        if (!identifierCounts.TryGetValue(baseIdentifier, out var count))
        {
            identifierCounts.Add(baseIdentifier, 1);
            return baseIdentifier;
        }

        count++;
        identifierCounts[baseIdentifier] = count;

        context.ReportDiagnostic(Diagnostic.Create(
            collisionDiagnostic,
            Location.None,
            originalName,
            baseIdentifier));

        return $"{baseIdentifier}_{count.ToString(CultureInfo.InvariantCulture)}";
    }

    private static GodotAutoLoadTypeModel[] DistinctTypeModels(IEnumerable<GodotAutoLoadTypeModel> types)
    {
        var results = new List<GodotAutoLoadTypeModel>();

        foreach (var type in types)
        {
            if (results.Exists(existing =>
                    string.Equals(existing.FullyQualifiedName, type.FullyQualifiedName, StringComparison.Ordinal)))
            {
                continue;
            }

            results.Add(type);
        }

        return [.. results];
    }

    private static string SanitizeIdentifier(
        string rawName,
        string fallbackPrefix)
    {
        var tokens = new List<string>();
        var tokenBuilder = new StringBuilder();

        foreach (var character in rawName)
        {
            if (char.IsLetterOrDigit(character))
            {
                tokenBuilder.Append(character);
                continue;
            }

            FlushToken(tokens, tokenBuilder);
        }

        FlushToken(tokens, tokenBuilder);

        var identifier = tokens.Count == 0
            ? fallbackPrefix
            : string.Concat(tokens);

        if (string.IsNullOrWhiteSpace(identifier))
            identifier = fallbackPrefix;

        if (!SyntaxFacts.IsIdentifierStartCharacter(identifier[0]))
            identifier = fallbackPrefix + identifier;

        return SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None
            ? identifier + "Value"
            : identifier;
    }

    private static void FlushToken(
        ICollection<string> tokens,
        StringBuilder tokenBuilder)
    {
        if (tokenBuilder.Length == 0)
            return;

        var token = tokenBuilder.ToString();
        tokenBuilder.Clear();

        if (token.Length == 1)
        {
            tokens.Add(token.ToUpperInvariant());
            return;
        }

        tokens.Add(char.ToUpperInvariant(token[0]) + token.Substring(1));
    }

    private static string GenerateAutoLoadSource(IReadOnlyList<GeneratedAutoLoadMember> members)
    {
        var builder = new StringBuilder();
        builder.AppendLine("// <auto-generated />");
        builder.AppendLine("#nullable enable");
        builder.AppendLine();
        builder.AppendLine($"namespace {GeneratedNamespace};");
        builder.AppendLine();
        builder.AppendLine("/// <summary>");
        builder.AppendLine("///     提供 project.godot 中 AutoLoad 单例的强类型访问入口。");
        builder.AppendLine("/// </summary>");
        builder.AppendLine("public static partial class AutoLoads");
        builder.AppendLine("{");

        foreach (var member in members)
        {
            AppendAutoLoadMemberSource(builder, member);
        }

        AppendGetRequiredNodeSource(builder);
        AppendTryGetNodeSource(builder);
        builder.AppendLine("}");

        return builder.ToString();
    }

    private static void AppendAutoLoadMemberSource(
        StringBuilder builder,
        GeneratedAutoLoadMember member)
    {
        builder.AppendLine("    /// <summary>");
        builder.Append("    ///     获取 AutoLoad <c>").Append(member.AutoLoadName).AppendLine("</c>。");
        builder.AppendLine("    /// </summary>");
        builder.Append("    public static ").Append(member.TypeName).Append(' ').Append(member.Identifier).Append(" => GetRequiredNode<").Append(member.TypeName).Append(">(").Append(SymbolDisplay.FormatLiteral(member.AutoLoadName, quote: true)).AppendLine(");");
        builder.AppendLine();
        builder.AppendLine("    /// <summary>");
        builder.Append("    ///     尝试获取 AutoLoad <c>").Append(member.AutoLoadName).AppendLine("</c>。");
        builder.AppendLine("    /// </summary>");
        builder.Append("    public static bool TryGet").Append(member.Identifier).Append("(out ").Append(member.TypeName).AppendLine("? value)");
        builder.AppendLine("    {");
        builder.Append("        return TryGetNode(").Append(SymbolDisplay.FormatLiteral(member.AutoLoadName, quote: true)).AppendLine(", out value);");
        builder.AppendLine("    }");
        builder.AppendLine();
    }

    private static void AppendGetRequiredNodeSource(StringBuilder builder)
    {
        builder.AppendLine("    /// <summary>");
        builder.AppendLine("    ///     获取一个必填的 AutoLoad 节点；缺失时抛出异常。");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    /// <typeparam name=\"TNode\">节点类型。</typeparam>");
        builder.AppendLine("    /// <param name=\"autoLoadName\">AutoLoad 名称。</param>");
        builder.AppendLine("    /// <returns>已解析的 AutoLoad 节点。</returns>");
        builder.AppendLine("    private static TNode GetRequiredNode<TNode>(string autoLoadName)");
        builder.AppendLine("        where TNode : global::Godot.Node");
        builder.AppendLine("    {");
        builder.AppendLine("        if (TryGetNode(autoLoadName, out TNode? value))");
        builder.AppendLine("        {");
        builder.AppendLine("            return value!;");
        builder.AppendLine("        }");
        builder.AppendLine();
        builder.AppendLine(
            "        throw new global::System.InvalidOperationException($\"AutoLoad '{autoLoadName}' is not available on the active SceneTree root.\");");
        builder.AppendLine("    }");
        builder.AppendLine();
    }

    private static void AppendTryGetNodeSource(StringBuilder builder)
    {
        builder.AppendLine("    /// <summary>");
        builder.AppendLine("    ///     尝试从当前 SceneTree 根节点解析 AutoLoad。");
        builder.AppendLine("    /// </summary>");
        builder.AppendLine("    /// <typeparam name=\"TNode\">节点类型。</typeparam>");
        builder.AppendLine("    /// <param name=\"autoLoadName\">AutoLoad 名称。</param>");
        builder.AppendLine("    /// <param name=\"value\">解析到的节点实例。</param>");
        builder.AppendLine("    /// <returns>若当前进程存在 SceneTree 且根节点中能解析到该 AutoLoad，则返回 <c>true</c>。</returns>");
        builder.AppendLine("    private static bool TryGetNode<TNode>(string autoLoadName, out TNode? value)");
        builder.AppendLine("        where TNode : global::Godot.Node");
        builder.AppendLine("    {");
        builder.AppendLine("        value = default;");
        builder.AppendLine();
        builder.AppendLine("        if (global::Godot.Engine.GetMainLoop() is not global::Godot.SceneTree sceneTree)");
        builder.AppendLine("        {");
        builder.AppendLine("            return false;");
        builder.AppendLine("        }");
        builder.AppendLine();
        builder.AppendLine("        var root = sceneTree.Root;");
        builder.AppendLine("        if (root is null)");
        builder.AppendLine("        {");
        builder.AppendLine("            return false;");
        builder.AppendLine("        }");
        builder.AppendLine();
        builder.AppendLine("        value = root.GetNodeOrNull<TNode>($\"/root/{autoLoadName}\");");
        builder.AppendLine("        return value is not null;");
        builder.AppendLine("    }");
    }

    private static string GenerateInputActionsSource(IReadOnlyList<GeneratedInputActionMember> members)
    {
        var builder = new StringBuilder();
        builder.AppendLine("// <auto-generated />");
        builder.AppendLine("#nullable enable");
        builder.AppendLine();
        builder.AppendLine($"namespace {GeneratedNamespace};");
        builder.AppendLine();
        builder.AppendLine("/// <summary>");
        builder.AppendLine("///     提供 project.godot 中 Input Action 名称的强类型常量。");
        builder.AppendLine("/// </summary>");
        builder.AppendLine("public static partial class InputActions");
        builder.AppendLine("{");

        foreach (var member in members)
        {
            builder.AppendLine("    /// <summary>");
            builder.Append("    ///     Input Action <c>").Append(member.ActionName).AppendLine("</c> 的稳定名称。");
            builder.AppendLine("    /// </summary>");
            builder.Append("    public const string ").Append(member.Identifier).Append(" = ").Append(SymbolDisplay.FormatLiteral(member.ActionName, quote: true)).Append(';').AppendLine();
            builder.AppendLine();
        }

        builder.AppendLine("}");
        return builder.ToString();
    }

    private static ProjectMetadataParseResult ParseProjectFile(
        AdditionalText file,
        CancellationToken cancellationToken)
    {
        var text = file.GetText(cancellationToken);
        if (text is null)
        {
            return new ProjectMetadataParseResult(
                file.Path,
                EquatableArray<ProjectAutoLoadEntry>.Empty,
                EquatableArray<string>.Empty,
                EquatableArray<DiagnosticInfo>.Empty);
        }

        var currentSection = string.Empty;
        var autoLoads = ImmutableArray.CreateBuilder<ProjectAutoLoadEntry>();
        var inputActions = ImmutableArray.CreateBuilder<string>();
        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();
        var seenAutoLoads = new HashSet<string>(StringComparer.Ordinal);
        var seenInputActions = new HashSet<string>(StringComparer.Ordinal);

        foreach (var line in text.Lines)
        {
            var content = line.ToString().Trim();
            if (string.IsNullOrWhiteSpace(content) || content.StartsWith(";", StringComparison.Ordinal))
                continue;

            if (TryUpdateSection(content, ref currentSection))
                continue;

            if (!TryParseAssignment(content, out var key, out var value))
                continue;

            if (TryCollectAutoLoadEntry(file.Path, currentSection, key, value, seenAutoLoads, autoLoads, diagnostics))
                continue;

            TryCollectInputAction(currentSection, key, seenInputActions, inputActions, diagnostics, file.Path);
        }

        return new ProjectMetadataParseResult(
            file.Path,
            new EquatableArray<ProjectAutoLoadEntry>(autoLoads.ToImmutable()),
            new EquatableArray<string>(inputActions.ToImmutable()),
            new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
    }

    private static bool TryUpdateSection(string content, ref string currentSection)
    {
        if (!content.StartsWith("[", StringComparison.Ordinal) ||
            !content.EndsWith("]", StringComparison.Ordinal))
        {
            return false;
        }

        currentSection = content.Substring(1, content.Length - 2).Trim();
        return true;
    }

    private static bool TryCollectAutoLoadEntry(
        string filePath,
        string currentSection,
        string key,
        string value,
        ISet<string> seenAutoLoads,
        ImmutableArray<ProjectAutoLoadEntry>.Builder autoLoads,
        ImmutableArray<DiagnosticInfo>.Builder diagnostics)
    {
        if (!string.Equals(currentSection, "autoload", StringComparison.OrdinalIgnoreCase))
            return false;

        if (!seenAutoLoads.Add(key))
        {
            diagnostics.Add(DiagnosticInfo.Create(
                GodotProjectDiagnostics.DuplicateAutoLoadEntry,
                CreateFileLocationInfo(filePath),
                key));
            return true;
        }

        autoLoads.Add(new ProjectAutoLoadEntry(
            key,
            NormalizeProjectPath(value)));
        return true;
    }

    private static void TryCollectInputAction(
        string currentSection,
        string key,
        ISet<string> seenInputActions,
        ImmutableArray<string>.Builder inputActions,
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        string filePath)
    {
        if (!string.Equals(currentSection, "input", StringComparison.OrdinalIgnoreCase))
            return;

        if (!seenInputActions.Add(key))
        {
            diagnostics.Add(DiagnosticInfo.Create(
                GodotProjectDiagnostics.DuplicateInputActionEntry,
                CreateFileLocationInfo(filePath),
                key));
            return;
        }

        inputActions.Add(key);
    }

    private static string NormalizeProjectPath(string rawValue)
    {
        var trimmed = rawValue.Trim();

        if (trimmed.Length >= 2 &&
            trimmed[0] == '"' &&
            trimmed[trimmed.Length - 1] == '"')
        {
            trimmed = trimmed.Substring(1, trimmed.Length - 2);
        }

        return trimmed.TrimStart('*');
    }

    private static bool TryParseAssignment(
        string line,
        out string key,
        out string value)
    {
        key = string.Empty;
        value = string.Empty;

        var separatorIndex = line.IndexOf('=');
        if (separatorIndex <= 0)
            return false;

        key = line.Substring(0, separatorIndex).Trim();
        if (string.IsNullOrWhiteSpace(key))
            return false;

        value = line.Substring(separatorIndex + 1).Trim();
        return true;
    }

    private static LocationInfo CreateFileLocationInfo(string filePath)
    {
        return new LocationInfo(
            filePath,
            TextSpan.FromBounds(0, 0),
            new LinePositionSpan(new LinePosition(0, 0), new LinePosition(0, 0)));
    }

    private readonly record struct GodotAutoLoadTypeModel(
        string TypeName,
        string FullyQualifiedName,
        string ErrorDisplayName,
        string MinimalDisplayName,
        bool DerivesFromNode,
        bool HasAutoLoadAttribute,
        string? ExplicitAutoLoadName,
        LocationInfo? IdentifierLocation);

    private readonly record struct ProjectAutoLoadEntry(
        string Name,
        string ResourcePath);

    private readonly record struct ProjectMetadataParseResult(
        string FilePath,
        EquatableArray<ProjectAutoLoadEntry> AutoLoads,
        EquatableArray<string> InputActions,
        EquatableArray<DiagnosticInfo> Diagnostics);

    /// <summary>
    ///     初始化一个生成后的 AutoLoad 成员描述。
    /// </summary>
    /// <param name="autoLoadName">原始 AutoLoad 名称。</param>
    /// <param name="identifier">生成后的标识符。</param>
    /// <param name="typeName">类型名。</param>
    /// <param name="resourcePath">资源路径。</param>
    private sealed class GeneratedAutoLoadMember(
        string autoLoadName,
        string identifier,
        string typeName,
        string resourcePath)
    {
        /// <summary>
        ///     获取原始 AutoLoad 名称。
        /// </summary>
        public string AutoLoadName { get; } = autoLoadName;

        /// <summary>
        ///     获取生成后的标识符。
        /// </summary>
        public string Identifier { get; } = identifier;

        /// <summary>
        ///     获取类型名。
        /// </summary>
        public string TypeName { get; } = typeName;

        /// <summary>
        ///     获取资源路径。
        /// </summary>
        public string ResourcePath { get; } = resourcePath;
    }

    /// <summary>
    ///     初始化一个生成后的 Input Action 成员描述。
    /// </summary>
    /// <param name="actionName">原始动作名。</param>
    /// <param name="identifier">生成后的标识符。</param>
    private sealed class GeneratedInputActionMember(
        string actionName,
        string identifier)
    {
        /// <summary>
        ///     获取原始动作名。
        /// </summary>
        public string ActionName { get; } = actionName;

        /// <summary>
        ///     获取生成后的标识符。
        /// </summary>
        public string Identifier { get; } = identifier;
    }
}
