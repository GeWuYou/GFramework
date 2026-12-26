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
public sealed partial class GodotProjectMetadataGenerator : IIncrementalGenerator
{
    private const string ProjectFileName = "project.godot";
    private const string GeneratedNamespace = $"{PathContests.GodotNamespace}.Generated";

    private const string AutoLoadAttributeMetadataName =
        $"{PathContests.GodotSourceGeneratorsAbstractionsPath}.AutoLoadAttribute";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var godotCapabilities = context.CompilationProvider
            .Select(static (compilation, _) => DetectGodotCapabilities(compilation));
        var hasGodotNode = godotCapabilities.Select(static (caps, _) => caps.HasGodotNode);

        var projectFiles = context.AdditionalTextsProvider
            .Where(static file =>
                string.Equals(Path.GetFileName(file.Path), ProjectFileName, StringComparison.OrdinalIgnoreCase))
            .Select(static (file, cancellationToken) => ParseProjectFile(file, cancellationToken))
            .Collect()
            .Select(static (items, _) => new EquatableArray<ProjectMetadataParseResult>(items));

        var audioBusFiles = context.AdditionalTextsProvider
            .Where(static file => string.Equals(Path.GetExtension(file.Path), ".tres", StringComparison.OrdinalIgnoreCase))
            .Select(static (file, cancellationToken) => ParseAudioBusLayoutFile(file, cancellationToken))
            .Where(static result => result.HasValue)
            .Select(static (result, _) => result!.Value)
            .Collect()
            .Select(static (items, _) => new EquatableArray<AudioBusLayoutParseResult>(items));

        var typeCandidates = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is ClassDeclarationSyntax
                {
                    BaseList.Types.Count: > 0,
                } or ClassDeclarationSyntax
                {
                    AttributeLists.Count: > 0,
                },
                static (syntaxContext, cancellationToken) => TransformTypeCandidate(syntaxContext, cancellationToken))
            .Where(static item => item.HasValue)
            .Select(static (item, _) => item!.Value)
            .Collect()
            .Select(static (items, _) => new EquatableArray<GodotAutoLoadTypeModel>(items));

        // 拆分独立输出管线：InputActions、LayerNames 与 AudioBuses 不依赖 C# 节点类型候选项，
        // 避免任意业务 C# 文件变更导致无关元数据源码反复重生成。
        context.RegisterSourceOutput(
            hasGodotNode.Combine(projectFiles),
            static (productionContext, input) => EmitStaticProjectMetadata(productionContext, input.Left, input.Right));

        context.RegisterSourceOutput(
            godotCapabilities.Combine(projectFiles).Combine(typeCandidates),
            static (productionContext, input) => EmitAutoLoadsMetadata(
                productionContext,
                input.Left.Left,
                input.Left.Right,
                input.Right));

        context.RegisterSourceOutput(
            hasGodotNode.Combine(audioBusFiles),
            static (productionContext, input) => EmitAudioBusesMetadata(productionContext, input.Left, input.Right));

        var invalidAutoLoadDiagnostics = hasGodotNode.Combine(projectFiles).Combine(typeCandidates)
            .SelectMany(static (input, _) =>
                CollectInvalidAutoLoadDiagnostics(input.Left.Left, input.Left.Right, input.Right));
        context.RegisterSourceOutput(
            invalidAutoLoadDiagnostics.Combine(context.CompilationProvider),
            static (productionContext, pair) =>
                productionContext.ReportDiagnostic(pair.Left.ToDiagnostic(pair.Right)));
    }

    private static GodotCapabilities DetectGodotCapabilities(Compilation compilation)
    {
        var godotNodeSymbol = compilation.GetTypeByMetadataName("Godot.Node");
        if (godotNodeSymbol is null)
            return default;

        var nodePathSymbol = compilation.GetTypeByMetadataName("Godot.NodePath");
        var supportsNodePathLookup = false;
        if (nodePathSymbol is not null)
        {
            foreach (var member in godotNodeSymbol.GetMembers("GetNodeOrNull"))
            {
                if (member is IMethodSymbol { IsGenericMethod: true, Parameters.Length: 1 } method &&
                    SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, nodePathSymbol))
                {
                    supportsNodePathLookup = true;
                    break;
                }
            }
        }

        return new GodotCapabilities(HasGodotNode: true, HasNodePath: supportsNodePathLookup);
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
            typeSymbol.IsPubliclyAccessible(),
            explicitAutoLoadName,
            identifierLocation);
    }

    private static void EmitStaticProjectMetadata(
        SourceProductionContext context,
        bool hasGodotNode,
        EquatableArray<ProjectMetadataParseResult> projectFileResults)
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

        if (projectResult.InputActions.Length > 0)
        {
            var inputActionMembers = CreateInputActionMembers(context, projectResult);
            context.AddSource(
                "GFramework_Godot_Generated_InputActions.g.cs",
                SourceText.From(GenerateInputActionsSource(inputActionMembers), Encoding.UTF8));
        }

        if (projectResult.LayerNames.Length > 0)
        {
            var layerGroups = CreateLayerNameGroups(context, projectResult);
            context.AddSource(
                "GFramework_Godot_Generated_LayerNames.g.cs",
                SourceText.From(GenerateLayerNamesSource(layerGroups), Encoding.UTF8));
        }
    }

    private static void EmitAutoLoadsMetadata(
        SourceProductionContext context,
        GodotCapabilities capabilities,
        EquatableArray<ProjectMetadataParseResult> projectFileResults,
        EquatableArray<GodotAutoLoadTypeModel> typeCandidates)
    {
        if (!capabilities.HasGodotNode || projectFileResults.IsDefaultOrEmpty)
            return;

        var projectResult = projectFileResults
            .OrderBy(static result => result.FilePath, StringComparer.OrdinalIgnoreCase)
            .First();
        if (projectResult.AutoLoads.Length == 0)
            return;

        var typedMappings = BuildTypedMappings(context, projectResult, typeCandidates);
        var autoLoadMembers = CreateAutoLoadMembers(context, projectResult, typedMappings);
        context.AddSource(
            "GFramework_Godot_Generated_AutoLoads.g.cs",
            SourceText.From(GenerateAutoLoadSource(autoLoadMembers, capabilities.HasNodePath), Encoding.UTF8));
    }

    private static void EmitAudioBusesMetadata(
        SourceProductionContext context,
        bool hasGodotNode,
        EquatableArray<AudioBusLayoutParseResult> audioBusLayoutResults)
    {
        if (!hasGodotNode || audioBusLayoutResults.IsDefaultOrEmpty)
            return;

        var busLayout = audioBusLayoutResults
            .OrderBy(static result => result.FilePath, StringComparer.OrdinalIgnoreCase)
            .First();
        if (busLayout.BusNames.IsDefaultOrEmpty)
            return;

        var busMembers = CreateAudioBusMembers(context, busLayout);
        context.AddSource(
            "GFramework_Godot_Generated_AudioBuses.g.cs",
            SourceText.From(GenerateAudioBusesSource(busMembers), Encoding.UTF8));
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

        return ResolveTypedMappings(context, projectResult.FilePath, projectAutoLoadNames, explicitMappings, implicitCandidates);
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
        string projectFilePath,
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
                    ReportDuplicateAutoLoadMapping(context, projectFilePath, projectAutoLoadName, distinctExplicitTypes);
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
                ReportDuplicateAutoLoadMapping(context, projectFilePath, projectAutoLoadName, distinctImplicitTypes);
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
        string projectFilePath,
        string autoLoadName,
        IEnumerable<GodotAutoLoadTypeModel> duplicateTypes)
    {
        context.ReportDiagnostic(Diagnostic.Create(
            GodotProjectDiagnostics.DuplicateAutoLoadMapping,
            CreateFileLocationInfo(projectFilePath).ToLocation(),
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
        var reserved = new HashSet<string>(StringComparer.Ordinal)
        {
            "AutoLoads",
            "GetRequiredNode",
            "TryGetNode",
            "Equals",
            "GetHashCode",
            "GetType",
            "ToString",
            "ReferenceEquals",
        };
        var members = new List<GeneratedAutoLoadMember>(projectResult.AutoLoads.Length);

        foreach (var entry in projectResult.AutoLoads)
        {
            var baseIdentifier = SanitizeIdentifier(entry.Name, "AutoLoad");
            if (IsReservedAutoLoadBaseName(baseIdentifier))
            {
                baseIdentifier += "AutoLoad";
            }

            var identifier = ResolveUniqueAutoLoadIdentifier(
                context,
                reserved,
                projectResult.FilePath,
                entry.Name,
                baseIdentifier);

            var hasTypedMapping = typedMappings.TryGetValue(entry.Name, out var typeModel);
            var typeName = hasTypedMapping
                ? typeModel.FullyQualifiedName
                : "global::Godot.Node";
            var isTypePublic = !hasTypedMapping || typeModel.IsPubliclyAccessible;

            members.Add(new GeneratedAutoLoadMember(entry.Name, identifier, typeName, entry.ResourcePath, isTypePublic));
        }

        return members;
    }

    private static bool IsReservedAutoLoadBaseName(string identifier) =>
        identifier is "AutoLoads" or "GetRequiredNode" or "TryGetNode" or "Node"
            or "Equals" or "GetHashCode" or "GetType" or "ToString" or "ReferenceEquals";

    private static string ResolveUniqueAutoLoadIdentifier(
        SourceProductionContext context,
        HashSet<string> reserved,
        string projectFilePath,
        string originalName,
        string baseIdentifier)
    {
        if (TryReserveAutoLoadPair(reserved, baseIdentifier))
            return baseIdentifier;

        var suffix = 2;
        string candidate;
        do
        {
            candidate = $"{baseIdentifier}_{suffix.ToString(CultureInfo.InvariantCulture)}";
            suffix++;
        }
        while (!TryReserveAutoLoadPair(reserved, candidate));

        context.ReportDiagnostic(Diagnostic.Create(
            GodotProjectDiagnostics.AutoLoadIdentifierCollision,
            CreateFileLocationInfo(projectFilePath).ToLocation(),
            originalName,
            baseIdentifier));

        return candidate;
    }

    private static bool TryReserveAutoLoadPair(HashSet<string> reserved, string candidate)
    {
        var tryGetName = "TryGet" + candidate;
        if (reserved.Contains(candidate) || reserved.Contains(tryGetName))
            return false;

        reserved.Add(candidate);
        reserved.Add(tryGetName);
        return true;
    }

    private static IReadOnlyList<GeneratedInputActionMember> CreateInputActionMembers(
        SourceProductionContext context,
        ProjectMetadataParseResult projectResult)
    {
        var reserved = new HashSet<string>(StringComparer.Ordinal)
        {
            "InputActions",
            "Equals",
            "GetHashCode",
            "GetType",
            "ToString",
            "ReferenceEquals",
        };
        var members = new List<GeneratedInputActionMember>(projectResult.InputActions.Length);

        foreach (var actionName in projectResult.InputActions)
        {
            var baseIdentifier = SanitizeIdentifier(actionName, "Action");
            if (IsReservedInputActionBaseName(baseIdentifier))
            {
                baseIdentifier += "Action";
            }

            var identifier = ResolveUniqueReservedIdentifier(
                context,
                reserved,
                projectResult.FilePath,
                actionName,
                baseIdentifier,
                GodotProjectDiagnostics.InputActionIdentifierCollision);

            members.Add(new GeneratedInputActionMember(actionName, identifier));
        }

        return members;
    }

    private static bool IsReservedInputActionBaseName(string identifier) =>
        identifier is "InputActions"
            or "Equals" or "GetHashCode" or "GetType" or "ToString" or "ReferenceEquals";

    private static IReadOnlyList<GeneratedLayerCategoryGroup> CreateLayerNameGroups(
        SourceProductionContext context,
        ProjectMetadataParseResult projectResult)
    {
        var grouped = new SortedDictionary<string, List<ProjectLayerNameEntry>>(StringComparer.Ordinal);
        foreach (var entry in projectResult.LayerNames)
        {
            if (!grouped.TryGetValue(entry.CategoryIdentifier, out var list))
            {
                list = [];
                grouped.Add(entry.CategoryIdentifier, list);
            }

            list.Add(entry);
        }

        var result = new List<GeneratedLayerCategoryGroup>(grouped.Count);
        foreach (var pair in grouped)
        {
            var reserved = new HashSet<string>(StringComparer.Ordinal)
            {
                pair.Key,
                "Equals",
                "GetHashCode",
                "GetType",
                "ToString",
                "ReferenceEquals",
            };
            var members = new List<GeneratedLayerNameMember>(pair.Value.Count);
            foreach (var item in pair.Value.OrderBy(static x => x.LayerIndex))
            {
                var baseId = SanitizeIdentifier(item.LayerName, "Layer");
                var identifier = ResolveUniqueLayerIdentifier(context, reserved, projectResult.FilePath, item.LayerName, baseId);
                members.Add(new GeneratedLayerNameMember(item.LayerName, identifier, item.LayerIndex));
            }

            result.Add(new GeneratedLayerCategoryGroup(pair.Key, members));
        }

        return result;
    }

    private static string ResolveUniqueLayerIdentifier(
        SourceProductionContext context,
        HashSet<string> reserved,
        string projectFilePath,
        string originalName,
        string baseIdentifier)
    {
        if (TryReserveLayerTriplet(reserved, baseIdentifier))
            return baseIdentifier;

        var suffix = 2;
        string candidate;
        do
        {
            candidate = $"{baseIdentifier}_{suffix.ToString(CultureInfo.InvariantCulture)}";
            suffix++;
        }
        while (!TryReserveLayerTriplet(reserved, candidate));

        context.ReportDiagnostic(Diagnostic.Create(
            GodotProjectDiagnostics.LayerNameIdentifierCollision,
            CreateFileLocationInfo(projectFilePath).ToLocation(),
            originalName,
            baseIdentifier));

        return candidate;
    }

    private static bool TryReserveLayerTriplet(HashSet<string> reserved, string candidate)
    {
        var layerConst = candidate + "Layer";
        var maskConst = candidate + "Mask";
        if (reserved.Contains(candidate) || reserved.Contains(layerConst) || reserved.Contains(maskConst))
            return false;

        reserved.Add(candidate);
        reserved.Add(layerConst);
        reserved.Add(maskConst);
        return true;
    }

    private static IReadOnlyList<GeneratedAudioBusMember> CreateAudioBusMembers(
        SourceProductionContext context,
        AudioBusLayoutParseResult busLayout)
    {
        var reserved = new HashSet<string>(StringComparer.Ordinal)
        {
            "AudioBuses",
            "All",
            "Equals",
            "GetHashCode",
            "GetType",
            "ToString",
            "ReferenceEquals",
        };
        var members = new List<GeneratedAudioBusMember>(busLayout.BusNames.Length);
        foreach (var busName in busLayout.BusNames)
        {
            var baseId = SanitizeIdentifier(busName, "Bus");
            if (baseId is "All" or "AudioBuses")
                baseId += "Bus";
            var identifier = ResolveUniqueReservedIdentifier(
                context,
                reserved,
                busLayout.FilePath,
                busName,
                baseId,
                GodotProjectDiagnostics.AudioBusIdentifierCollision);
            members.Add(new GeneratedAudioBusMember(busName, identifier));
        }

        return members;
    }

    private static string ResolveUniqueReservedIdentifier(
        SourceProductionContext context,
        HashSet<string> reserved,
        string filePath,
        string originalName,
        string baseIdentifier,
        DiagnosticDescriptor collisionDiagnostic)
    {
        if (reserved.Add(baseIdentifier))
            return baseIdentifier;

        var suffix = 2;
        string candidate;
        do
        {
            candidate = $"{baseIdentifier}_{suffix.ToString(CultureInfo.InvariantCulture)}";
            suffix++;
        }
        while (!reserved.Add(candidate));

        context.ReportDiagnostic(Diagnostic.Create(
            collisionDiagnostic,
            CreateFileLocationInfo(filePath).ToLocation(),
            originalName,
            baseIdentifier));

        return candidate;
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
            if (char.IsLetterOrDigit(character) && SyntaxFacts.IsIdentifierPartCharacter(character))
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

        if (SyntaxFacts.GetKeywordKind(identifier) != SyntaxKind.None ||
            SyntaxFacts.GetContextualKeywordKind(identifier) != SyntaxKind.None ||
            !SyntaxFacts.IsValidIdentifier(identifier))
        {
            identifier += "Value";
        }

        return SyntaxFacts.IsValidIdentifier(identifier) ? identifier : fallbackPrefix;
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

    private static LocationInfo CreateFileLocationInfo(string filePath)
    {
        return new LocationInfo(
            filePath,
            TextSpan.FromBounds(0, 0),
            new LinePositionSpan(new LinePosition(0, 0), new LinePosition(0, 0)));
    }

    private readonly record struct GodotCapabilities(
        bool HasGodotNode,
        bool HasNodePath);

    private readonly record struct GodotAutoLoadTypeModel(
        string TypeName,
        string FullyQualifiedName,
        string ErrorDisplayName,
        string MinimalDisplayName,
        bool DerivesFromNode,
        bool HasAutoLoadAttribute,
        bool IsPubliclyAccessible,
        string? ExplicitAutoLoadName,
        LocationInfo? IdentifierLocation);

    private readonly record struct ProjectAutoLoadEntry(
        string Name,
        string ResourcePath);

    private readonly record struct ProjectLayerNameEntry(
        string CategoryIdentifier,
        int LayerIndex,
        string LayerName);

    private readonly record struct AudioBusLayoutParseResult(
        string FilePath,
        EquatableArray<string> BusNames);

    private readonly record struct ProjectMetadataParseResult(
        string FilePath,
        EquatableArray<ProjectAutoLoadEntry> AutoLoads,
        EquatableArray<string> InputActions,
        EquatableArray<ProjectLayerNameEntry> LayerNames,
        EquatableArray<DiagnosticInfo> Diagnostics);

    /// <summary>
    ///     初始化一个生成后的 AutoLoad 成员描述。
    /// </summary>
    /// <param name="autoLoadName">原始 AutoLoad 名称。</param>
    /// <param name="identifier">生成后的标识符。</param>
    /// <param name="typeName">类型名。</param>
    /// <param name="resourcePath">资源路径。</param>
    /// <param name="isTypePubliclyAccessible">目标节点类型是否公开可访问。</param>
    private sealed class GeneratedAutoLoadMember(
        string autoLoadName,
        string identifier,
        string typeName,
        string resourcePath,
        bool isTypePubliclyAccessible)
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

        /// <summary>
        ///     获取目标节点类型是否公开可访问。
        /// </summary>
        public bool IsTypePubliclyAccessible { get; } = isTypePubliclyAccessible;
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

    /// <summary>
    ///     描述同一 <c>[layer_names]</c> 分类下待生成的图层常量组。
    /// </summary>
    /// <param name="categoryIdentifier">分类 C# 标识符（如 <c>Physics2D</c>）。</param>
    /// <param name="members">该分类下的全部图层成员。</param>
    private sealed class GeneratedLayerCategoryGroup(
        string categoryIdentifier,
        List<GeneratedLayerNameMember> members)
    {
        /// <summary>获取分类 C# 标识符。</summary>
        public string CategoryIdentifier { get; } = categoryIdentifier;

        /// <summary>获取分类下的只读图层成员列表。</summary>
        public IReadOnlyList<GeneratedLayerNameMember> Members { get; } = members;
    }

    /// <summary>
    ///     描述单个生成后的图层常量条目。
    /// </summary>
    /// <param name="layerName">原始图层显示名称。</param>
    /// <param name="identifier">去重后的 C# 标识符。</param>
    /// <param name="layerIndex">1-based 图层编号。</param>
    private sealed class GeneratedLayerNameMember(
        string layerName,
        string identifier,
        int layerIndex)
    {
        /// <summary>获取原始图层名称。</summary>
        public string LayerName { get; } = layerName;

        /// <summary>获取去重后的 C# 标识符。</summary>
        public string Identifier { get; } = identifier;

        /// <summary>获取 1-based 图层编号。</summary>
        public int LayerIndex { get; } = layerIndex;
    }

    /// <summary>
    ///     描述单个生成后的音频总线常量条目。
    /// </summary>
    /// <param name="busName">原始音频总线名称。</param>
    /// <param name="identifier">去重后的 C# 标识符。</param>
    private sealed class GeneratedAudioBusMember(
        string busName,
        string identifier)
    {
        /// <summary>获取原始音频总线名称。</summary>
        public string BusName { get; } = busName;

        /// <summary>获取去重后的 C# 标识符。</summary>
        public string Identifier { get; } = identifier;
    }
}
