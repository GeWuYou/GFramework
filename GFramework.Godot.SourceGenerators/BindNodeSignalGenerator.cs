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
///     为带有 <c>[BindNodeSignal]</c> 的方法生成 Godot 节点事件绑定与解绑逻辑。
/// </summary>
[Generator]
public sealed class BindNodeSignalGenerator : IIncrementalGenerator
{
    private const string BindNodeSignalAttributeMetadataName =
        $"{PathContests.GodotSourceGeneratorsAbstractionsPath}.BindNodeSignalAttribute";

    private const string BindMethodName = "__BindNodeSignals_Generated";
    private const string UnbindMethodName = "__UnbindNodeSignals_Generated";

    // 按当前 Compilation 弱引用缓存同类型元数据与生命周期扫描结果，避免同一类包含多个 [BindNodeSignal] 方法时重复遍历 _Ready/_ExitTree 调用图。
    private static readonly ConditionalWeakTable<Compilation, ConcurrentDictionary<ISymbol, TypeAnalysisInfo>>
        TypeInfoCache = new();

    /// <summary>
    ///     初始化增量生成器。
    /// </summary>
    /// <param name="context">生成器初始化上下文。</param>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context.SyntaxProvider.ForAttributeWithMetadataName(
                BindNodeSignalAttributeMetadataName,
                static (node, _) => node is MethodDeclarationSyntax,
                static (ctx, cancellationToken) => Transform(ctx, cancellationToken))
            .Collect()
            .Select(static (items, _) => ToEquatableModels(items));

        context.RegisterSourceOutput(models, static (spc, items) => EmitSources(spc, items));

        var diagnostics = models.SelectMany(static (items, _) => CollectDiagnostics(items));
        context.RegisterSourceOutput(
            diagnostics.Combine(context.CompilationProvider),
            static (spc, pair) => spc.ReportDiagnostic(pair.Left.ToDiagnostic(pair.Right)));
    }

    private static EquatableArray<MethodAnalysisModel> ToEquatableModels(
        ImmutableArray<MethodAnalysisModel?> items)
    {
        if (items.IsDefaultOrEmpty)
            return EquatableArray<MethodAnalysisModel>.Empty;

        ImmutableArray<MethodAnalysisModel>.Builder? builder = null;
        foreach (var item in items)
        {
            if (!item.HasValue)
                continue;

            builder ??= ImmutableArray.CreateBuilder<MethodAnalysisModel>(items.Length);
            builder.Add(item.Value);
        }

        return builder is null
            ? EquatableArray<MethodAnalysisModel>.Empty
            : new EquatableArray<MethodAnalysisModel>(builder.ToImmutable());
    }

    private static MethodAnalysisModel? Transform(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        if (context.TargetNode is not MethodDeclarationSyntax methodDeclaration ||
            context.TargetSymbol is not IMethodSymbol methodSymbol)
        {
            return null;
        }

        var compilation = context.SemanticModel.Compilation;
        var godotNodeSymbol = compilation.GetTypeByMetadataName("Godot.Node");
        var typeSymbol = methodSymbol.ContainingType;

        if (godotNodeSymbol is null || typeSymbol is null || context.Attributes.IsDefaultOrEmpty)
            return null;

        var typeInfo = GetOrExtractTypeInfo(compilation, typeSymbol, cancellationToken);
        var needsFallbackLocation = typeInfo.IsNested ||
                                    !typeInfo.IsPartial ||
                                    !typeInfo.MethodConflicts.IsDefaultOrEmpty ||
                                    typeInfo.MissingReadyHook ||
                                    typeInfo.MissingExitTreeHook;
        var methodLocation = needsFallbackLocation
            ? LocationInfo.From(methodDeclaration.Identifier.GetLocation())
            : null;
        var bindings = ImmutableArray.CreateBuilder<SignalBindingModel>(context.Attributes.Length);
        ImmutableArray<DiagnosticInfo>.Builder? diagnostics = null;

        foreach (var attribute in context.Attributes)
        {
            if (TryCreateBinding(
                    ref diagnostics,
                    compilation,
                    methodDeclaration,
                    methodSymbol,
                    attribute,
                    godotNodeSymbol,
                    cancellationToken,
                    out var binding))
            {
                bindings.Add(binding);
            }
        }

        return new MethodAnalysisModel(
            typeInfo,
            methodLocation,
            bindings.Count == 0
                ? EquatableArray<SignalBindingModel>.Empty
                : new EquatableArray<SignalBindingModel>(bindings.ToImmutable()),
            diagnostics is null
                ? EquatableArray<DiagnosticInfo>.Empty
                : new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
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

        var conflicts = CollectConflictingMethods(typeSymbol);
        var (missingReadyHook, readyMethodLocation) = AnalyzeLifecycleHook(
            compilation,
            typeSymbol,
            "_Ready",
            BindMethodName,
            cancellationToken);
        var (missingExitTreeHook, exitTreeMethodLocation) = AnalyzeLifecycleHook(
            compilation,
            typeSymbol,
            "_ExitTree",
            UnbindMethodName,
            cancellationToken);

        return new TypeAnalysisInfo(
            typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            typeSymbol.Name,
            typeSymbol.GetNamespace(),
            genericParameters,
            genericConstraints,
            typeSymbol.ContainingType is not null,
            typeSymbol.AreAllDeclarationsPartial(),
            HasGodotObjectIsInstanceValid(compilation),
            conflicts,
            missingReadyHook,
            readyMethodLocation,
            missingExitTreeHook,
            exitTreeMethodLocation);
    }

    private static bool HasGodotObjectIsInstanceValid(Compilation compilation)
    {
        var godotObjectSymbol = compilation.GetTypeByMetadataName("Godot.GodotObject");
        if (godotObjectSymbol is null)
            return false;

        foreach (var member in godotObjectSymbol.GetMembers("IsInstanceValid"))
        {
            if (member is IMethodSymbol { IsStatic: true, Parameters.Length: 1 })
                return true;
        }

        return false;
    }

    private static (bool MissingHook, LocationInfo? LifecycleMethodLocation) AnalyzeLifecycleHook(
        Compilation compilation,
        INamedTypeSymbol typeSymbol,
        string lifecycleMethodName,
        string generatedMethodName,
        CancellationToken cancellationToken)
    {
        var lifecycleMethod = FindLifecycleMethod(typeSymbol, lifecycleMethodName);
        if (lifecycleMethod is null)
            return (false, null);

        var missingHook = !LifecycleHookCalls.Contains(
            compilation,
            lifecycleMethod,
            generatedMethodName,
            cancellationToken);
        var location = missingHook
            ? LocationInfo.From(lifecycleMethod.Locations.FirstOrDefault())
            : null;
        return (missingHook, location);
    }

    private static EquatableArray<MethodConflictInfo> CollectConflictingMethods(INamedTypeSymbol typeSymbol)
    {
        ImmutableArray<MethodConflictInfo>.Builder? builder = null;
        CheckConflictingMethod(typeSymbol, BindMethodName, ref builder);
        CheckConflictingMethod(typeSymbol, UnbindMethodName, ref builder);

        return builder is null
            ? EquatableArray<MethodConflictInfo>.Empty
            : new EquatableArray<MethodConflictInfo>(builder.ToImmutable());
    }

    private static void CheckConflictingMethod(
        INamedTypeSymbol typeSymbol,
        string generatedMethodName,
        ref ImmutableArray<MethodConflictInfo>.Builder? builder)
    {
        foreach (var member in typeSymbol.GetMembers(generatedMethodName))
        {
            if (member is IMethodSymbol { IsImplicitlyDeclared: false, Parameters.Length: 0, TypeParameters.Length: 0 } method)
            {
                builder ??= ImmutableArray.CreateBuilder<MethodConflictInfo>();
                builder.Add(new MethodConflictInfo(
                    generatedMethodName,
                    LocationInfo.From(method.Locations.FirstOrDefault())));
                return;
            }
        }
    }

    private static void EmitSources(
        SourceProductionContext context,
        EquatableArray<MethodAnalysisModel> items)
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
        IReadOnlyList<MethodAnalysisModel> group)
    {
        var typeInfo = group[0].Type;
        if (typeInfo.IsNested || !typeInfo.IsPartial || !typeInfo.MethodConflicts.IsDefaultOrEmpty)
            return;

        var bindings = new List<SignalBindingModel>(group.Count);
        foreach (var item in group)
        {
            foreach (var binding in item.Bindings)
                bindings.Add(binding);
        }

        if (bindings.Count == 0)
            return;

        context.AddSource(GetHintNameFromTypeKey(typeInfo.TypeKey), GenerateSource(typeInfo, bindings));
    }

    private static ImmutableArray<DiagnosticInfo> CollectDiagnostics(
        EquatableArray<MethodAnalysisModel> items)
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
        IReadOnlyList<MethodAnalysisModel> group,
        ref ImmutableArray<DiagnosticInfo>.Builder? builder)
    {
        var first = group[0];
        var typeInfo = first.Type;
        var fallbackLocation = first.MethodLocation;

        if (TryCollectTypeGuardDiagnostic(typeInfo, fallbackLocation, ref builder))
            return;

        var hasBinding = false;
        foreach (var item in group)
        {
            foreach (var diagnostic in item.MethodDiagnostics)
            {
                builder ??= ImmutableArray.CreateBuilder<DiagnosticInfo>();
                builder.Add(diagnostic);
            }

            if (!item.Bindings.IsDefaultOrEmpty)
                hasBinding = true;
        }

        if (!hasBinding)
            return;

        CollectMissingLifecycleHookDiagnostics(typeInfo, fallbackLocation, ref builder);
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
                BindNodeSignalDiagnostics.NestedClassNotSupported,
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

        if (!typeInfo.MethodConflicts.IsDefaultOrEmpty)
        {
            builder ??= ImmutableArray.CreateBuilder<DiagnosticInfo>();
            foreach (var conflict in typeInfo.MethodConflicts)
            {
                builder.Add(DiagnosticInfo.Create(
                    CommonDiagnostics.GeneratedMethodNameConflict,
                    conflict.ConflictLocation ?? fallbackLocation,
                    typeInfo.TypeName,
                    conflict.MethodName));
            }

            return true;
        }

        return false;
    }

    private static void CollectMissingLifecycleHookDiagnostics(
        TypeAnalysisInfo typeInfo,
        LocationInfo? fallbackLocation,
        ref ImmutableArray<DiagnosticInfo>.Builder? builder)
    {
        if (typeInfo.MissingReadyHook)
        {
            builder ??= ImmutableArray.CreateBuilder<DiagnosticInfo>();
            builder.Add(DiagnosticInfo.Create(
                BindNodeSignalDiagnostics.ManualReadyHookRequired,
                typeInfo.ReadyMethodLocation ?? fallbackLocation,
                typeInfo.TypeName));
        }

        if (typeInfo.MissingExitTreeHook)
        {
            builder ??= ImmutableArray.CreateBuilder<DiagnosticInfo>();
            builder.Add(DiagnosticInfo.Create(
                BindNodeSignalDiagnostics.ManualExitTreeHookRequired,
                typeInfo.ExitTreeMethodLocation ?? fallbackLocation,
                typeInfo.TypeName));
        }
    }

    private static bool TryCreateBinding(
        ref ImmutableArray<DiagnosticInfo>.Builder? diagnostics,
        Compilation compilation,
        MethodDeclarationSyntax methodDeclaration,
        IMethodSymbol methodSymbol,
        AttributeData attribute,
        INamedTypeSymbol godotNodeSymbol,
        CancellationToken cancellationToken,
        out SignalBindingModel binding)
    {
        binding = default;

        if (methodSymbol.IsStatic)
        {
            AddMethodDiagnostic(ref diagnostics, BindNodeSignalDiagnostics.StaticMethodNotSupported, methodDeclaration, attribute, cancellationToken, methodSymbol.Name);
            return false;
        }

        if (!TryResolveBindingTargetNames(ref diagnostics, methodDeclaration, methodSymbol, attribute, cancellationToken, out var nodeFieldName, out var signalName))
            return false;

        if (!TryFindCompatibleField(ref diagnostics, compilation, methodDeclaration, methodSymbol, attribute, godotNodeSymbol, nodeFieldName, cancellationToken, out var fieldSymbol))
            return false;

        if (!TryFindCompatibleEvent(ref diagnostics, methodDeclaration, attribute, fieldSymbol, signalName, cancellationToken, out var eventSymbol))
            return false;

        if (!IsMethodCompatibleWithEvent(methodSymbol, eventSymbol))
        {
            AddMethodDiagnostic(ref diagnostics, BindNodeSignalDiagnostics.MethodSignatureNotCompatible, methodDeclaration, attribute, cancellationToken, methodSymbol.Name, eventSymbol.Name, fieldSymbol.Name);
            return false;
        }

        binding = new SignalBindingModel(fieldSymbol.Name, eventSymbol.Name, methodSymbol.Name);
        return true;
    }

    private static bool TryResolveBindingTargetNames(
        ref ImmutableArray<DiagnosticInfo>.Builder? diagnostics,
        MethodDeclarationSyntax methodDeclaration,
        IMethodSymbol methodSymbol,
        AttributeData attribute,
        CancellationToken cancellationToken,
        out string nodeFieldName,
        out string signalName)
    {
        nodeFieldName = string.Empty;
        signalName = string.Empty;

        if (!TryResolveCtorString(attribute, 0, out nodeFieldName))
        {
            AddMethodDiagnostic(ref diagnostics, BindNodeSignalDiagnostics.InvalidConstructorArgument, methodDeclaration, attribute, cancellationToken, methodSymbol.Name, "nodeFieldName");
            return false;
        }

        if (!TryResolveCtorString(attribute, 1, out signalName))
        {
            AddMethodDiagnostic(ref diagnostics, BindNodeSignalDiagnostics.InvalidConstructorArgument, methodDeclaration, attribute, cancellationToken, methodSymbol.Name, "signalName");
            return false;
        }

        return true;
    }

    private static bool TryFindCompatibleField(
        ref ImmutableArray<DiagnosticInfo>.Builder? diagnostics,
        Compilation compilation,
        MethodDeclarationSyntax methodDeclaration,
        IMethodSymbol methodSymbol,
        AttributeData attribute,
        INamedTypeSymbol godotNodeSymbol,
        string nodeFieldName,
        CancellationToken cancellationToken,
        out IFieldSymbol fieldSymbol)
    {
        fieldSymbol = null!;

        var resolvedField = FindField(compilation, methodSymbol.ContainingType, nodeFieldName);
        if (resolvedField is null)
        {
            AddMethodDiagnostic(ref diagnostics, BindNodeSignalDiagnostics.NodeFieldNotFound, methodDeclaration, attribute, cancellationToken, methodSymbol.Name, nodeFieldName, methodSymbol.ContainingType.Name);
            return false;
        }

        if (resolvedField.IsStatic)
        {
            AddMethodDiagnostic(ref diagnostics, BindNodeSignalDiagnostics.NodeFieldMustBeInstanceField, methodDeclaration, attribute, cancellationToken, methodSymbol.Name, resolvedField.Name);
            return false;
        }

        if (!resolvedField.Type.IsAssignableTo(godotNodeSymbol))
        {
            AddMethodDiagnostic(ref diagnostics, BindNodeSignalDiagnostics.FieldTypeMustDeriveFromNode, methodDeclaration, attribute, cancellationToken, resolvedField.Name);
            return false;
        }

        fieldSymbol = resolvedField;
        return true;
    }

    private static bool TryFindCompatibleEvent(
        ref ImmutableArray<DiagnosticInfo>.Builder? diagnostics,
        MethodDeclarationSyntax methodDeclaration,
        AttributeData attribute,
        IFieldSymbol fieldSymbol,
        string signalName,
        CancellationToken cancellationToken,
        out IEventSymbol eventSymbol)
    {
        eventSymbol = null!;

        var resolvedEvent = FindEvent(fieldSymbol.Type, signalName);
        if (resolvedEvent is null)
        {
            AddMethodDiagnostic(ref diagnostics, BindNodeSignalDiagnostics.SignalNotFound, methodDeclaration, attribute, cancellationToken, fieldSymbol.Name, signalName);
            return false;
        }

        eventSymbol = resolvedEvent;
        return true;
    }

    private static void AddMethodDiagnostic(
        ref ImmutableArray<DiagnosticInfo>.Builder? diagnostics,
        DiagnosticDescriptor descriptor,
        MethodDeclarationSyntax methodDeclaration,
        AttributeData attribute,
        CancellationToken cancellationToken,
        params string[] messageArgs)
    {
        var location = attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ??
                       methodDeclaration.Identifier.GetLocation();

        diagnostics ??= ImmutableArray.CreateBuilder<DiagnosticInfo>();
        diagnostics.Add(DiagnosticInfo.Create(descriptor, location, messageArgs));
    }

    private static bool TryResolveCtorString(
        AttributeData attribute,
        int index,
        out string value)
    {
        value = string.Empty;

        if (attribute.ConstructorArguments.Length <= index)
            return false;

        var ctorArgument = attribute.ConstructorArguments[index];
        if (ctorArgument.Kind != TypedConstantKind.Primitive || ctorArgument.Value is not string ctorString)
            return false;

        if (string.IsNullOrWhiteSpace(ctorString))
            return false;

        value = ctorString;
        return true;
    }

    private static IFieldSymbol? FindField(
        Compilation compilation,
        INamedTypeSymbol typeSymbol,
        string nodeFieldName)
    {
        for (var current = typeSymbol; current is not null; current = current.BaseType)
        {
            var hasAccessibleNonFieldMember = false;
            foreach (var member in current.GetMembers(nodeFieldName))
            {
                if (!compilation.IsSymbolAccessibleWithin(member, typeSymbol))
                    continue;

                if (member is IFieldSymbol field)
                    return field;

                // An accessible non-field member (e.g., a hiding property or method) shadows any inherited
                // field of the same name, so generated unqualified references would bind to the hiding member.
                hasAccessibleNonFieldMember = true;
            }

            if (hasAccessibleNonFieldMember)
                return null;
        }

        return null;
    }

    private static IEventSymbol? FindEvent(
        ITypeSymbol typeSymbol,
        string signalName)
    {
        for (var current = typeSymbol as INamedTypeSymbol; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers(signalName))
            {
                if (member is IEventSymbol evt)
                    return evt;
            }
        }

        return null;
    }

    private static bool IsMethodCompatibleWithEvent(
        IMethodSymbol methodSymbol,
        IEventSymbol eventSymbol)
    {
        if (!methodSymbol.ReturnsVoid)
            return false;

        if (methodSymbol.TypeParameters.Length > 0)
            return false;

        if (eventSymbol.Type is not INamedTypeSymbol delegateType)
            return false;

        var invokeMethod = delegateType.DelegateInvokeMethod;
        if (invokeMethod is null || !invokeMethod.ReturnsVoid)
            return false;

        if (methodSymbol.Parameters.Length != invokeMethod.Parameters.Length)
            return false;

        // 这里采用“精确签名匹配”而不是宽松推断，确保生成代码的订阅行为可预测且诊断明确。
        for (var index = 0; index < methodSymbol.Parameters.Length; index++)
        {
            var methodParameter = methodSymbol.Parameters[index];
            var delegateParameter = invokeMethod.Parameters[index];

            if (methodParameter.RefKind != delegateParameter.RefKind)
                return false;

            var methodParameterType = methodParameter.Type.WithNullableAnnotation(NullableAnnotation.None);
            var delegateParameterType = delegateParameter.Type.WithNullableAnnotation(NullableAnnotation.None);

            if (!SymbolEqualityComparer.Default.Equals(methodParameterType, delegateParameterType))
                return false;
        }

        return true;
    }

    private static IMethodSymbol? FindLifecycleMethod(
        INamedTypeSymbol typeSymbol,
        string methodName)
    {
        foreach (var member in typeSymbol.GetMembers(methodName))
        {
            if (member is IMethodSymbol { IsStatic: false, Parameters.Length: 0, MethodKind: MethodKind.Ordinary } method)
                return method;
        }

        return null;
    }

    private static string GenerateSource(
        TypeAnalysisInfo typeInfo,
        IReadOnlyList<SignalBindingModel> bindings)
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
            .AppendLine($"    private void {BindMethodName}()")
            .AppendLine("    {");

        foreach (var binding in bindings)
            AppendGuardedSubscription(sb, binding, "+=", typeInfo.HasGodotObjectIsInstanceValid);

        sb.AppendLine("    }")
            .AppendLine()
            .AppendLine($"    private void {UnbindMethodName}()")
            .AppendLine("    {");

        foreach (var binding in bindings)
            AppendGuardedSubscription(sb, binding, "-=", typeInfo.HasGodotObjectIsInstanceValid);

        sb.AppendLine("    }")
            .AppendLine("}");

        return sb.ToString();
    }

    private static void AppendGuardedSubscription(
        StringBuilder sb,
        SignalBindingModel binding,
        string op,
        bool hasGodotObjectIsInstanceValid)
    {
        if (hasGodotObjectIsInstanceValid)
        {
            sb.Append("        if (").Append(binding.FieldName)
                .Append(" is not null && global::Godot.GodotObject.IsInstanceValid(")
                .Append(binding.FieldName).AppendLine("))");
        }
        else
        {
            sb.Append("        if (").Append(binding.FieldName).AppendLine(" is not null)");
        }

        sb.AppendLine("        {")
            .Append("            ").Append(binding.FieldName).Append('.').Append(binding.EventName)
            .Append(' ').Append(op).Append(' ').Append(binding.MethodName).Append(';').AppendLine()
            .AppendLine("        }");
    }

    private static string GetHintNameFromTypeKey(string typeKey)
    {
        return typeKey
            .Replace("global::", string.Empty)
            .Replace('<', '_')
            .Replace('>', '_')
            .Replace(',', '_')
            .Replace(" ", string.Empty)
            .Replace('.', '_') + ".BindNodeSignal.g.cs";
    }

    private static List<List<MethodAnalysisModel>> GroupByTypeKey(EquatableArray<MethodAnalysisModel> items)
    {
        var groupMap = new Dictionary<string, List<MethodAnalysisModel>>(StringComparer.Ordinal);
        var orderedGroups = new List<List<MethodAnalysisModel>>();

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

    private readonly record struct MethodConflictInfo(
        string MethodName,
        LocationInfo? ConflictLocation);

    private readonly record struct TypeAnalysisInfo(
        string TypeKey,
        string TypeName,
        string? NamespaceName,
        string GenericParameters,
        EquatableArray<string> GenericConstraints,
        bool IsNested,
        bool IsPartial,
        bool HasGodotObjectIsInstanceValid,
        EquatableArray<MethodConflictInfo> MethodConflicts,
        bool MissingReadyHook,
        LocationInfo? ReadyMethodLocation,
        bool MissingExitTreeHook,
        LocationInfo? ExitTreeMethodLocation);

    private readonly record struct SignalBindingModel(
        string FieldName,
        string EventName,
        string MethodName);

    private readonly record struct MethodAnalysisModel(
        TypeAnalysisInfo Type,
        LocationInfo? MethodLocation,
        EquatableArray<SignalBindingModel> Bindings,
        EquatableArray<DiagnosticInfo> MethodDiagnostics);
}
