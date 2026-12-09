// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using GFramework.Core.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Diagnostics;
using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Core.SourceGenerators.Bases;

/// <summary>
///     Priority 特性生成器，为标记了 [Priority] 的类自动生成 IPrioritized 接口实现。
/// </summary>
[Generator]
public sealed class PriorityGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName =
        $"{PathContests.SourceGeneratorsAbstractionsPath}.Bases.PriorityAttribute";

    private const string PrioritizedInterfaceMetadataName =
        $"{PathContests.CoreAbstractionsNamespace}.Bases.IPrioritized";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context.SyntaxProvider.ForAttributeWithMetadataName(
            AttributeMetadataName,
            predicate: static (node, _) => node is ClassDeclarationSyntax,
            transform: static (ctx, _) => Transform(ctx));

        context.RegisterSourceOutput(models, static (spc, model) => EmitSource(spc, model));

        var diagnostics = models
            .SelectMany(static (model, _) => model is { Diagnostic: { } diagnostic }
                ? [diagnostic]
                : (ImmutableArray<DiagnosticInfo>)[]);
        context.RegisterSourceOutput(
            diagnostics.Combine(context.CompilationProvider),
            static (spc, pair) => spc.ReportDiagnostic(pair.Left.ToDiagnostic(pair.Right)));
    }

    private static PriorityModel? Transform(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetNode is not ClassDeclarationSyntax syntax ||
            context.TargetSymbol is not INamedTypeSymbol symbol ||
            context.Attributes.Length == 0)
        {
            return null;
        }

        var attr = context.Attributes[0];
        if (!HasPartialModifier(syntax.Modifiers))
            return CreateDiagnosticModel(CommonDiagnostics.ClassMustBePartial, syntax.Identifier.GetLocation(), symbol.Name);

        if (symbol.TypeKind != TypeKind.Class)
            return CreateDiagnosticModel(PriorityDiagnostic.OnlyApplyToClass, syntax.Identifier.GetLocation(), symbol.ToDisplayString());

        if (symbol.ContainingType is not null)
            return CreateDiagnosticModel(PriorityDiagnostic.NestedClassNotSupported, syntax.Identifier.GetLocation(), symbol.Name);

        var iPrioritized = context.SemanticModel.Compilation.GetTypeByMetadataName(PrioritizedInterfaceMetadataName);
        if (iPrioritized is not null && symbol.AllInterfaces.Contains(iPrioritized, SymbolEqualityComparer.Default))
            return CreateDiagnosticModel(PriorityDiagnostic.AlreadyImplemented, syntax.Identifier.GetLocation(), symbol.Name);

        if (attr.ConstructorArguments.Length == 0 ||
            attr.ConstructorArguments[0].Value is not int priorityValue)
        {
            return CreateDiagnosticModel(PriorityDiagnostic.InvalidValue, syntax.Identifier.GetLocation());
        }

        var ns = symbol.ContainingNamespace.IsGlobalNamespace
            ? null
            : symbol.ContainingNamespace.ToDisplayString();

        var typeParameterNames = ExtractTypeParameterNames(symbol);
        return new PriorityModel(symbol.Name, ns, typeParameterNames, priorityValue, Diagnostic: null);
    }

    private static bool HasPartialModifier(SyntaxTokenList modifiers)
    {
        foreach (var modifier in modifiers)
        {
            if (modifier.IsKind(SyntaxKind.PartialKeyword))
                return true;
        }

        return false;
    }

    private static EquatableArray<string> ExtractTypeParameterNames(INamedTypeSymbol symbol)
    {
        if (symbol.TypeParameters.Length == 0)
            return EquatableArray<string>.Empty;

        var builder = ImmutableArray.CreateBuilder<string>(symbol.TypeParameters.Length);
        foreach (var typeParameter in symbol.TypeParameters)
            builder.Add(typeParameter.Name);

        return new EquatableArray<string>(builder.MoveToImmutable());
    }

    private static PriorityModel CreateDiagnosticModel(
        DiagnosticDescriptor descriptor,
        Location location,
        params string[] args)
    {
        return new PriorityModel(
            string.Empty,
            NamespaceName: null,
            EquatableArray<string>.Empty,
            0,
            DiagnosticInfo.Create(descriptor, location, args));
    }

    private static void EmitSource(SourceProductionContext context, PriorityModel? nullableModel)
    {
        if (!nullableModel.HasValue)
            return;

        var model = nullableModel.Value;
        if (model.Diagnostic.HasValue)
            return;

        context.AddSource(GetHintName(model), Generate(model));
    }

    private static string Generate(PriorityModel model)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("#nullable enable");
        sb.AppendLine();

        if (model.NamespaceName is not null)
        {
            sb.Append("namespace ").Append(model.NamespaceName).Append(';').AppendLine();
            sb.AppendLine();
        }

        sb.AppendLine("/// <summary>");
        sb.AppendLine("/// 为当前分部类型补充自动生成的优先级契约实现。");
        sb.AppendLine("/// </summary>");
        sb.Append("partial class ").Append(model.TypeName);
        if (model.TypeParameterNames.Length > 0)
        {
            sb.Append('<');
            for (var i = 0; i < model.TypeParameterNames.Length; i++)
            {
                if (i > 0)
                    sb.Append(", ");
                sb.Append(model.TypeParameterNames[i]);
            }

            sb.Append('>');
        }

        sb.AppendLine(" : global::GFramework.Core.Abstractions.Bases.IPrioritized");
        sb.AppendLine("{");
        sb.AppendLine("    /// <summary>");
        sb.Append("    /// 获取优先级值: ").Append(model.PriorityValue).AppendLine();
        sb.AppendLine("    /// </summary>");
        sb.Append("    public int Priority => ").Append(model.PriorityValue).Append(';').AppendLine();
        sb.AppendLine("}");

        return sb.ToString().TrimEnd();
    }

    private static string GetHintName(PriorityModel model)
    {
        var sb = new StringBuilder();
        if (model.NamespaceName is not null)
        {
            sb.Append(model.NamespaceName.Replace('.', '_'));
            sb.Append('_');
        }

        sb.Append(model.TypeName);
        if (model.TypeParameterNames.Length > 0)
        {
            sb.Append('_');
            for (var i = 0; i < model.TypeParameterNames.Length; i++)
            {
                if (i > 0)
                    sb.Append('_');
                sb.Append(model.TypeParameterNames[i]);
            }

            sb.Append('_');
        }

        sb.Append(".Priority.g.cs");
        return sb.ToString();
    }

    private readonly record struct PriorityModel(
        string TypeName,
        string? NamespaceName,
        EquatableArray<string> TypeParameterNames,
        int PriorityValue,
        DiagnosticInfo? Diagnostic);
}
