// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Diagnostics;
using GFramework.SourceGenerators.Common.Extensions;
using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Godot.SourceGenerators.Behavior;

/// <summary>
///     为标记了 <c>[AutoScene]</c> 的 Godot 节点生成场景行为样板。
/// </summary>
/// <remarks>
///     该生成器会为兼容的非嵌套 <see langword="partial"/> Godot 节点类型生成 <c>SceneKeyStr</c> 与 <c>GetScene</c>，
///     以便通过 <c>SceneBehaviorFactory</c> 延迟创建并缓存场景行为实例。
///     生成管线仅处理显式标记了 <c>AutoSceneAttribute</c> 的类，并在类型不满足基类、<see langword="partial"/>、
///     成员冲突或属性参数约束时通过诊断停止生成，而不是静默回退到不完整输出。
/// </remarks>
[Generator]
public sealed class AutoSceneGenerator : IIncrementalGenerator
{
    private const string AutoSceneAttributeMetadataName =
        $"{PathContests.GodotSourceGeneratorsAbstractionsPath}.UI.AutoSceneAttribute";

    private static readonly string[] GeneratedMemberNames =
    [
        "SceneKeyStr",
        "__autoSceneBehavior_Generated",
    ];

    /// <summary>
    ///     配置 <c>AutoScene</c> 的增量生成管线。
    /// </summary>
    /// <param name="context">用于注册语法筛选、语义转换和源输出阶段的增量生成上下文。</param>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context.SyntaxProvider.ForAttributeWithMetadataName(
            AutoSceneAttributeMetadataName,
            static (node, _) => node is ClassDeclarationSyntax,
            static (syntaxContext, cancellationToken) => Transform(syntaxContext, cancellationToken));

        context.RegisterSourceOutput(models, static (spc, model) => EmitSource(spc, model));

        var diagnostics = models
            .SelectMany(static (model, _) => model.HasValue
                ? model.Value.Diagnostics.AsImmutableArray()
                : []);
        context.RegisterSourceOutput(
            diagnostics.Combine(context.CompilationProvider),
            static (spc, pair) => spc.ReportDiagnostic(pair.Left.ToDiagnostic(pair.Right)));
    }

    private static AutoSceneModel? Transform(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        if (context.TargetNode is not ClassDeclarationSyntax classDeclaration ||
            context.TargetSymbol is not INamedTypeSymbol typeSymbol)
        {
            return null;
        }

        var godotNodeType = context.SemanticModel.Compilation.GetTypeByMetadataName("Godot.Node");
        if (godotNodeType is null || context.Attributes.Length == 0)
            return null;

        var attribute = context.Attributes[0];
        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();

        if (!CanGenerateForType(diagnostics, typeSymbol, classDeclaration, godotNodeType) ||
            typeSymbol.CollectGeneratedMethodConflicts(diagnostics, classDeclaration.Identifier.GetLocation(), "GetScene") ||
            CollectGeneratedMemberConflicts(diagnostics, typeSymbol, classDeclaration.Identifier.GetLocation(), GeneratedMemberNames) ||
            !TryGetSceneKey(diagnostics, typeSymbol, attribute, cancellationToken, out var key))
        {
            return AutoSceneModel.FromDiagnostics(new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
        }

        var ns = typeSymbol.ContainingNamespace.IsGlobalNamespace
            ? null
            : typeSymbol.ContainingNamespace.ToDisplayString();

        return new AutoSceneModel(
            typeSymbol.Name,
            typeSymbol.TypeParameters.Length,
            ns,
            GetTypeDeclarationKeyword(typeSymbol),
            GetTypeDeclarationName(typeSymbol),
            ExtractTypeConstraints(typeSymbol),
            key,
            EquatableArray<DiagnosticInfo>.Empty);
    }

    private static void EmitSource(SourceProductionContext context, AutoSceneModel? nullableModel)
    {
        if (!nullableModel.HasValue)
            return;

        var model = nullableModel.Value;
        if (model.SceneKey is null)
            return;

        context.AddSource(GetHintName(model), GenerateSource(model));
    }

    private static bool CanGenerateForType(
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        INamedTypeSymbol typeSymbol,
        ClassDeclarationSyntax classDeclaration,
        INamedTypeSymbol requiredBaseType)
    {
        if (typeSymbol.ContainingType is not null)
        {
            diagnostics.Add(DiagnosticInfo.Create(
                AutoBehaviorDiagnostics.NestedClassNotSupported,
                classDeclaration.Identifier.GetLocation(),
                "AutoScene",
                typeSymbol.Name));
            return false;
        }

        if (!typeSymbol.AreAllDeclarationsPartial())
        {
            diagnostics.Add(DiagnosticInfo.Create(
                CommonDiagnostics.ClassMustBePartial,
                classDeclaration.Identifier.GetLocation(),
                typeSymbol.Name));
            return false;
        }

        if (typeSymbol.IsAssignableTo(requiredBaseType))
            return true;

        diagnostics.Add(DiagnosticInfo.Create(
            AutoBehaviorDiagnostics.MissingBaseType,
            classDeclaration.Identifier.GetLocation(),
            typeSymbol.Name,
            requiredBaseType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat),
            "AutoScene"));
        return false;
    }

    private static bool TryGetSceneKey(
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        INamedTypeSymbol typeSymbol,
        AttributeData attribute,
        CancellationToken cancellationToken,
        out string key)
    {
        key = string.Empty;

        if (attribute.ConstructorArguments.Length == 1 &&
            attribute.ConstructorArguments[0].Value is string sceneKey)
        {
            key = sceneKey;
            return true;
        }

        diagnostics.Add(DiagnosticInfo.Create(
            AutoBehaviorDiagnostics.InvalidAttributeArguments,
            attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation() ??
            typeSymbol.Locations.FirstOrDefault() ??
            Location.None,
            "AutoSceneAttribute",
            typeSymbol.Name,
            "a single string scene key argument"));
        return false;
    }

    private static string GenerateSource(AutoSceneModel model)
    {
        var builder = new StringBuilder();
        builder.AppendLine("// <auto-generated />");
        builder.AppendLine("#nullable enable");
        builder.AppendLine();

        if (model.NamespaceName is not null)
        {
            builder.Append("namespace ").Append(model.NamespaceName).Append(';').AppendLine();
            builder.AppendLine();
        }

        builder.Append(model.DeclarationKeyword).Append(' ').Append(model.DeclarationName).AppendLine();
        foreach (var constraintLine in model.GenericConstraints)
            builder.AppendLine(constraintLine);

        builder.AppendLine("{");
        builder.AppendLine(
            "    private global::GFramework.Game.Abstractions.Scene.ISceneBehavior? __autoSceneBehavior_Generated;");
        builder.AppendLine();
        builder.Append("    public static string SceneKeyStr => ");
        builder.Append(SymbolDisplay.FormatLiteral(model.SceneKey!, quote: true));
        builder.AppendLine(";");
        builder.AppendLine();
        builder.AppendLine("    public global::GFramework.Game.Abstractions.Scene.ISceneBehavior GetScene()");
        builder.AppendLine("    {");
        builder.AppendLine(
            "        return __autoSceneBehavior_Generated ??= global::GFramework.Godot.Scene.SceneBehaviorFactory.Create(this, SceneKeyStr);");
        builder.AppendLine("    }");
        builder.AppendLine("}");
        return builder.ToString();
    }

    private static string GetHintName(AutoSceneModel model)
    {
        // Keep namespace dots and CLR generic arity (`N) intact so A.B_C vs A_B.C and SceneHost<T> vs SceneHost_1 never collide.
        var typeSegment = model.TypeArity > 0
            ? $"{model.TypeName}`{model.TypeArity.ToString(System.Globalization.CultureInfo.InvariantCulture)}"
            : model.TypeName;
        var prefix = model.NamespaceName is null
            ? typeSegment
            : $"{model.NamespaceName}.{typeSegment}";
        return $"{prefix}.AutoScene.g.cs";
    }

    private static string GetTypeDeclarationKeyword(INamedTypeSymbol typeSymbol)
    {
        return typeSymbol.IsRecord
            ? typeSymbol.TypeKind == TypeKind.Struct ? "partial record struct" : "partial record"
            : typeSymbol.TypeKind == TypeKind.Struct
                ? "partial struct"
                : "partial class";
    }

    private static string GetTypeDeclarationName(INamedTypeSymbol typeSymbol)
    {
        if (typeSymbol.TypeParameters.Length == 0)
            return typeSymbol.Name;

        return
            $"{typeSymbol.Name}<{string.Join(", ", typeSymbol.TypeParameters.Select(static parameter => parameter.Name))}>";
    }

    private static EquatableArray<string> ExtractTypeConstraints(INamedTypeSymbol typeSymbol)
    {
        if (typeSymbol.TypeParameters.Length == 0)
            return EquatableArray<string>.Empty;

        ImmutableArray<string>.Builder? lines = null;
        foreach (var typeParameter in typeSymbol.TypeParameters)
        {
            var constraints = new List<string>();

            if (typeParameter.HasReferenceTypeConstraint)
            {
                constraints.Add(
                    typeParameter.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.Annotated
                        ? "class?"
                        : "class");
            }

            if (typeParameter.HasNotNullConstraint)
                constraints.Add("notnull");

            // unmanaged implies the value-type constraint and must replace struct in generated constraints.
            if (typeParameter.HasUnmanagedTypeConstraint)
                constraints.Add("unmanaged");
            else if (typeParameter.HasValueTypeConstraint)
                constraints.Add("struct");

            foreach (var constraint in typeParameter.ConstraintTypes)
                constraints.Add(constraint.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));

            if (typeParameter.HasConstructorConstraint)
                constraints.Add("new()");

            if (constraints.Count == 0)
                continue;

            lines ??= ImmutableArray.CreateBuilder<string>();
            lines.Add($"    where {typeParameter.Name} : {string.Join(", ", constraints)}");
        }

        return lines is null
            ? EquatableArray<string>.Empty
            : new EquatableArray<string>(lines.ToImmutable());
    }

    private static bool CollectGeneratedMemberConflicts(
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        INamedTypeSymbol typeSymbol,
        Location fallbackLocation,
        string[] memberNames)
    {
        var hasConflict = false;

        foreach (var memberName in memberNames)
        {
            ISymbol? conflict = null;
            foreach (var member in typeSymbol.GetMembers(memberName))
            {
                if (!member.IsImplicitlyDeclared && member is IPropertySymbol or IFieldSymbol)
                {
                    conflict = member;
                    break;
                }
            }

            if (conflict is null)
                continue;

            diagnostics.Add(DiagnosticInfo.Create(
                CommonDiagnostics.GeneratedMethodNameConflict,
                conflict.Locations.FirstOrDefault() ?? fallbackLocation,
                typeSymbol.Name,
                memberName));
            hasConflict = true;
        }

        return hasConflict;
    }

    private readonly record struct AutoSceneModel(
        string TypeName,
        int TypeArity,
        string? NamespaceName,
        string DeclarationKeyword,
        string DeclarationName,
        EquatableArray<string> GenericConstraints,
        string? SceneKey,
        EquatableArray<DiagnosticInfo> Diagnostics)
    {
        public static AutoSceneModel FromDiagnostics(EquatableArray<DiagnosticInfo> diagnostics)
        {
            return new AutoSceneModel(
                string.Empty,
                TypeArity: 0,
                NamespaceName: null,
                string.Empty,
                string.Empty,
                EquatableArray<string>.Empty,
                SceneKey: null,
                diagnostics);
        }
    }
}
