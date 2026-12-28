// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Extensions;

namespace GFramework.Game.SourceGenerators.Settings;

/// <summary>
///     为标注了 <c>[GenerateSettingsData]</c> 且实现 <c>ISettingsData</c> 的 <see langword="partial" /> 设置类
///     生成零反射、兼容 NativeAOT 的 <c>Clone()</c>、<c>CopyFrom(T)</c>、<c>Reset()</c>、<c>LoadFrom(ISettingsData)</c>
///     及版本成员。
/// </summary>
/// <remarks>
///     生成器通过 <c>RegisterPostInitializationOutput</c> 注入内部的
///     <c>GFramework.Game.SourceGenerators.Abstractions.GenerateSettingsDataAttribute</c> 与
///     <c>SettingsIgnoreAttribute</c>，使消费者项目无需引入额外程序集且在多项目解决方案中不会产生类型冲突。
/// </remarks>
[Generator]
public sealed partial class SettingsDataGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName =
        "GFramework.Game.SourceGenerators.Abstractions.GenerateSettingsDataAttribute";

    private const string IgnoreAttributeMetadataName =
        "GFramework.Game.SourceGenerators.Abstractions.SettingsIgnoreAttribute";

    private const string SettingsDataInterfaceName =
        "GFramework.Game.Abstractions.Setting.ISettingsData";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static ctx =>
            ctx.AddSource(
                "GenerateSettingsDataAttribute.g.cs",
                SourceText.From(EmbeddedAttributesSource, Encoding.UTF8)));

        var models = context.SyntaxProvider.ForAttributeWithMetadataName(
                AttributeMetadataName,
                predicate: static (node, _) => node is ClassDeclarationSyntax,
                transform: static (ctx, _) => Transform(ctx))
            .Where(static model => model.HasValue)
            .Select(static (model, _) => model!.Value);

        context.RegisterSourceOutput(models, static (spc, model) => EmitSource(spc, model));

        var diagnostics = models
            .SelectMany(static (model, _) => model.Diagnostic is { } diagnostic
                ? ImmutableArray.Create(diagnostic)
                : ImmutableArray<DiagnosticInfo>.Empty);

        context.RegisterSourceOutput(
            diagnostics.Combine(context.CompilationProvider),
            static (spc, pair) => spc.ReportDiagnostic(pair.Left.ToDiagnostic(pair.Right)));
    }

    private static SettingsDataModel? Transform(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetNode is not ClassDeclarationSyntax classSyntax ||
            context.TargetSymbol is not INamedTypeSymbol symbol ||
            context.Attributes.Length == 0)
        {
            return null;
        }

        if (symbol.IsStatic || symbol.IsAbstract || !classSyntax.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            return SettingsDataModel.FromDiagnostic(
                DiagnosticInfo.Create(
                    SettingsDataDiagnostics.TypeMustBePartialClass,
                    classSyntax.Identifier.GetLocation(),
                    symbol.Name));
        }

        if (!ImplementsISettingsData(symbol))
        {
            return SettingsDataModel.FromDiagnostic(
                DiagnosticInfo.Create(
                    SettingsDataDiagnostics.MustImplementISettingsData,
                    classSyntax.Identifier.GetLocation(),
                    symbol.Name));
        }

        if (!HasAccessibleParameterlessConstructor(symbol))
        {
            return SettingsDataModel.FromDiagnostic(
                DiagnosticInfo.Create(
                    SettingsDataDiagnostics.ParameterlessConstructorRequired,
                    classSyntax.Identifier.GetLocation(),
                    symbol.Name));
        }

        if (!TryBuildContainingTypes(symbol, classSyntax, out var containingTypes, out var containingDiagnostic))
        {
            return SettingsDataModel.FromDiagnostic(containingDiagnostic!.Value);
        }

        return BuildModel(symbol, context.Attributes[0], containingTypes);
    }

    private static SettingsDataModel BuildModel(
        INamedTypeSymbol symbol,
        AttributeData attribute,
        EquatableArray<ContainingTypeModel> containingTypes)
    {
        var options = ParseAttributeOptions(attribute);
        var existingMembers = AnalyzeExistingMembers(symbol);
        var properties = CollectSettingsProperties(symbol);

        return new SettingsDataModel(
            HintName: symbol.GetStableHintName("SettingsData.g.cs"),
            Namespace: symbol.GetNamespace() ?? string.Empty,
            TypeName: symbol.Name,
            TypeNameWithGenerics: BuildNameWithTypeParameters(symbol),
            AccessibilityKeyword: GetAccessibilityKeyword(symbol.DeclaredAccessibility),
            ContainingTypes: containingTypes,
            SchemaVersion: options.Version,
            GenerateVersion: options.GenerateVersion && !existingMembers.HasVersion,
            GenerateLastModified: options.GenerateLastModified && !existingMembers.HasLastModified,
            ImplementICloneable: options.ImplementICloneable && !ImplementsICloneable(symbol),
            HasWritableVersion: existingMembers.HasWritableVersion,
            HasWritableLastModified: existingMembers.HasWritableLastModified,
            HasManualLoadFrom: existingMembers.HasLoadFrom,
            HasManualReset: existingMembers.HasReset,
            HasManualClone: existingMembers.HasClone,
            HasManualCopyFrom: existingMembers.HasCopyFrom,
            Properties: properties,
            Diagnostic: null);
    }

    private static bool ImplementsISettingsData(INamedTypeSymbol symbol)
    {
        foreach (var iface in symbol.AllInterfaces)
        {
            if (string.Equals(iface.ToDisplayString(), SettingsDataInterfaceName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool ImplementsICloneable(INamedTypeSymbol symbol)
    {
        foreach (var iface in symbol.AllInterfaces)
        {
            if (iface.SpecialType == SpecialType.None &&
                string.Equals(iface.ToDisplayString(), "System.ICloneable", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasAccessibleParameterlessConstructor(INamedTypeSymbol symbol)
    {
        foreach (var ctor in symbol.InstanceConstructors)
        {
            if (ctor.Parameters.Length == 0 &&
                ctor.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal or Accessibility.Private)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryBuildContainingTypes(
        INamedTypeSymbol symbol,
        ClassDeclarationSyntax classSyntax,
        out EquatableArray<ContainingTypeModel> containingTypes,
        out DiagnosticInfo? diagnostic)
    {
        var stack = new List<ContainingTypeModel>();
        var currentSyntax = classSyntax.Parent;
        for (var parent = symbol.ContainingType; parent is not null; parent = parent.ContainingType)
        {
            if (currentSyntax is not TypeDeclarationSyntax parentTypeSyntax ||
                !parentTypeSyntax.Modifiers.Any(SyntaxKind.PartialKeyword))
            {
                containingTypes = default;
                diagnostic = DiagnosticInfo.Create(
                    SettingsDataDiagnostics.ContainingTypeMustBePartial,
                    classSyntax.Identifier.GetLocation(),
                    parent.Name,
                    symbol.Name);
                return false;
            }

            stack.Add(new ContainingTypeModel(
                GetAccessibilityKeyword(parent.DeclaredAccessibility),
                GetTypeKeyword(parent),
                BuildNameWithTypeParameters(parent)));
            currentSyntax = parentTypeSyntax.Parent;
        }

        stack.Reverse();
        containingTypes = new EquatableArray<ContainingTypeModel>(stack.ToImmutableArray());
        diagnostic = null;
        return true;
    }

    private static (int Version, bool GenerateVersion, bool GenerateLastModified, bool ImplementICloneable)
        ParseAttributeOptions(AttributeData attr)
    {
        var version = 1;
        var generateVersion = true;
        var generateLastModified = true;
        var implementICloneable = true;

        foreach (var arg in attr.NamedArguments)
        {
            switch (arg.Key)
            {
                case "Version" when arg.Value.Value is int v:
                    version = v;
                    break;
                case "GenerateVersion" when arg.Value.Value is bool gv:
                    generateVersion = gv;
                    break;
                case "GenerateLastModified" when arg.Value.Value is bool glm:
                    generateLastModified = glm;
                    break;
                case "ImplementICloneable" when arg.Value.Value is bool ic:
                    implementICloneable = ic;
                    break;
            }
        }

        return (version, generateVersion, generateLastModified, implementICloneable);
    }

    private static ExistingMemberFlags AnalyzeExistingMembers(INamedTypeSymbol symbol)
    {
        var hasVersion = false;
        var hasWritableVersion = false;
        var hasLastModified = false;
        var hasWritableLastModified = false;
        var hasLoadFrom = false;
        var hasReset = false;
        var hasClone = false;
        var hasCopyFrom = false;

        foreach (var member in symbol.GetMembers())
        {
            if (member is IPropertySymbol prop && !prop.IsStatic)
            {
                if (string.Equals(prop.Name, "Version", StringComparison.Ordinal))
                {
                    hasVersion = true;
                    hasWritableVersion = prop.SetMethod is not null && !prop.SetMethod.IsInitOnly;
                }
                else if (string.Equals(prop.Name, "LastModified", StringComparison.Ordinal))
                {
                    hasLastModified = true;
                    hasWritableLastModified = prop.SetMethod is not null && !prop.SetMethod.IsInitOnly;
                }
            }
            else if (member is IMethodSymbol method && !method.IsStatic && method.MethodKind == MethodKind.Ordinary)
            {
                if (string.Equals(method.Name, "Reset", StringComparison.Ordinal) && method.Parameters.Length == 0)
                {
                    hasReset = true;
                }
                else if (string.Equals(method.Name, "Clone", StringComparison.Ordinal) && method.Parameters.Length == 0)
                {
                    hasClone = true;
                }
                else if (string.Equals(method.Name, "CopyFrom", StringComparison.Ordinal) &&
                         method.Parameters.Length == 1 &&
                         SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, symbol))
                {
                    hasCopyFrom = true;
                }
                else if (string.Equals(method.Name, "LoadFrom", StringComparison.Ordinal) &&
                         method.Parameters.Length == 1 &&
                         string.Equals(method.Parameters[0].Type.ToDisplayString(), SettingsDataInterfaceName, StringComparison.Ordinal))
                {
                    hasLoadFrom = true;
                }
            }
        }

        return new ExistingMemberFlags(
            hasVersion,
            hasWritableVersion,
            hasLastModified,
            hasWritableLastModified,
            hasLoadFrom,
            hasReset,
            hasClone,
            hasCopyFrom);
    }

    private static EquatableArray<SettingsPropertyModel> CollectSettingsProperties(INamedTypeSymbol symbol)
    {
        var builder = ImmutableArray.CreateBuilder<SettingsPropertyModel>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        // 沿继承链收集公开/内部可读写实例属性（基类在前、派生类在后），跳过元数据属性与 [SettingsIgnore]。
        var hierarchy = new List<INamedTypeSymbol>();
        for (var current = symbol; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
        {
            hierarchy.Add(current);
        }

        hierarchy.Reverse();
        foreach (var type in hierarchy)
        {
            foreach (var member in type.GetMembers())
            {
                if (member is not IPropertySymbol prop ||
                    prop.IsStatic ||
                    prop.IsIndexer ||
                    prop.GetMethod is null ||
                    prop.SetMethod is null ||
                    prop.SetMethod.IsInitOnly ||
                    prop.Name is "Version" or "LastModified" ||
                    HasIgnoreAttribute(prop) ||
                    !seen.Add(prop.Name))
                {
                    continue;
                }

                // 若在基类声明且 setter 不可访问则跳过，避免生成 CS0272。
                if (!SymbolEqualityComparer.Default.Equals(type, symbol) &&
                    prop.SetMethod.DeclaredAccessibility == Accessibility.Private)
                {
                    continue;
                }

                var (copyKind, typeArgs) = ClassifyCopyKind(prop.Type);
                var initializer = ExtractInitializerExpression(prop);

                builder.Add(new SettingsPropertyModel(
                    Name: prop.Name,
                    FullyQualifiedTypeName: prop.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
                    CopyKind: copyKind,
                    CollectionTypeArguments: typeArgs,
                    InitializerExpression: initializer,
                    IsReferenceType: prop.Type.IsReferenceType));
            }
        }

        return new EquatableArray<SettingsPropertyModel>(builder.ToImmutable());
    }

    private static bool HasIgnoreAttribute(IPropertySymbol prop)
    {
        foreach (var attr in prop.GetAttributes())
        {
            if (string.Equals(attr.AttributeClass?.ToDisplayString(), IgnoreAttributeMetadataName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static (SettingsPropertyCopyKind Kind, string TypeArgs) ClassifyCopyKind(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol { Rank: 1 } arrayType)
        {
            return (
                SettingsPropertyCopyKind.SingleDimensionalArray,
                arrayType.ElementType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
        }

        if (type is INamedTypeSymbol named)
        {
            var original = named.OriginalDefinition.ToDisplayString();
            if (string.Equals(original, "System.Collections.Generic.List<T>", StringComparison.Ordinal) &&
                named.TypeArguments.Length == 1)
            {
                return (
                    SettingsPropertyCopyKind.List,
                    named.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
            }

            if (string.Equals(original, "System.Collections.Generic.HashSet<T>", StringComparison.Ordinal) &&
                named.TypeArguments.Length == 1)
            {
                return (
                    SettingsPropertyCopyKind.HashSet,
                    named.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
            }

            if (string.Equals(original, "System.Collections.Generic.Dictionary<TKey, TValue>", StringComparison.Ordinal) &&
                named.TypeArguments.Length == 2)
            {
                var keyType = named.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                var valType = named.TypeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                return (SettingsPropertyCopyKind.Dictionary, $"{keyType}, {valType}");
            }

            if (HasTypedCloneMethod(named))
            {
                return (SettingsPropertyCopyKind.TypedClone, string.Empty);
            }
        }

        return (SettingsPropertyCopyKind.Direct, string.Empty);
    }

    private static bool HasTypedCloneMethod(INamedTypeSymbol type)
    {
        if (type.IsValueType || type.SpecialType == SpecialType.System_String)
        {
            return false;
        }

        foreach (var member in type.GetMembers("Clone"))
        {
            if (member is IMethodSymbol { IsStatic: false, Parameters.Length: 0, DeclaredAccessibility: Accessibility.Public } method &&
                SymbolEqualityComparer.Default.Equals(method.ReturnType, type))
            {
                return true;
            }
        }

        // 若嵌套类型同样标注了 [GenerateSettingsData]，其强类型 Clone() 将在本次编译中生成。
        foreach (var attr in type.GetAttributes())
        {
            if (string.Equals(attr.AttributeClass?.ToDisplayString(), AttributeMetadataName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static string? ExtractInitializerExpression(IPropertySymbol prop)
    {
        foreach (var syntaxRef in prop.DeclaringSyntaxReferences)
        {
            if (syntaxRef.GetSyntax() is PropertyDeclarationSyntax { Initializer.Value: { } initializerExpr })
            {
                var text = initializerExpr.ToString().Trim();
                if (!string.IsNullOrEmpty(text))
                {
                    return text;
                }
            }
        }

        return null;
    }

    private static string BuildNameWithTypeParameters(INamedTypeSymbol symbol)
    {
        if (symbol.TypeParameters.Length == 0)
        {
            return symbol.Name;
        }

        return symbol.Name + "<" + string.Join(", ", symbol.TypeParameters.Select(static tp => tp.Name)) + ">";
    }

    private static string GetTypeKeyword(INamedTypeSymbol symbol)
    {
        if (symbol.IsRecord)
        {
            return symbol.TypeKind == TypeKind.Struct ? "record struct" : "record";
        }

        return symbol.TypeKind == TypeKind.Struct ? "struct" : "class";
    }

    private static string GetAccessibilityKeyword(Accessibility accessibility)
    {
        return accessibility switch
        {
            Accessibility.Public => "public",
            Accessibility.Internal => "internal",
            Accessibility.Protected => "protected",
            Accessibility.ProtectedOrInternal => "protected internal",
            Accessibility.ProtectedAndInternal => "private protected",
            Accessibility.Private => "private",
            _ => string.Empty,
        };
    }

    private readonly record struct ExistingMemberFlags(
        bool HasVersion,
        bool HasWritableVersion,
        bool HasLastModified,
        bool HasWritableLastModified,
        bool HasLoadFrom,
        bool HasReset,
        bool HasClone,
        bool HasCopyFrom);
}
