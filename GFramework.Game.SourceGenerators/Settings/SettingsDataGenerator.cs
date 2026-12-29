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
            .SelectMany(static (model, _) => model.Diagnostics.AsImmutableArray());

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
            return SettingsDataModel.FromDiagnostics(
                DiagnosticInfo.Create(
                    SettingsDataDiagnostics.TypeMustBePartialClass,
                    classSyntax.Identifier.GetLocation(),
                    symbol.Name));
        }

        if (!ImplementsISettingsData(symbol))
        {
            return SettingsDataModel.FromDiagnostics(
                DiagnosticInfo.Create(
                    SettingsDataDiagnostics.MustImplementISettingsData,
                    classSyntax.Identifier.GetLocation(),
                    symbol.Name));
        }

        if (!HasAccessibleParameterlessConstructor(symbol))
        {
            return SettingsDataModel.FromDiagnostics(
                DiagnosticInfo.Create(
                    SettingsDataDiagnostics.ParameterlessConstructorRequired,
                    classSyntax.Identifier.GetLocation(),
                    symbol.Name));
        }

        if (!TryBuildContainingTypes(symbol, classSyntax, out var containingTypes, out var containingDiagnostic))
        {
            return SettingsDataModel.FromDiagnostics(containingDiagnostic!.Value);
        }

        return BuildModel(symbol, classSyntax, context.Attributes[0], context.SemanticModel.Compilation, containingTypes);
    }

    private static SettingsDataModel BuildModel(
        INamedTypeSymbol symbol,
        ClassDeclarationSyntax classSyntax,
        AttributeData attribute,
        Compilation compilation,
        EquatableArray<ContainingTypeModel> containingTypes)
    {
        var options = ParseAttributeOptions(attribute);
        var existingMembers = AnalyzeExistingMembers(symbol);
        if ((!existingMembers.HasClone || !existingMembers.HasReset) &&
            TryFindUnsatisfiedRequiredMember(symbol, out var requiredMemberName))
        {
            return SettingsDataModel.FromDiagnostics(
                DiagnosticInfo.Create(
                    SettingsDataDiagnostics.RequiredMembersNotSupported,
                    classSyntax.Identifier.GetLocation(),
                    symbol.Name,
                    requiredMemberName));
        }

        var validateCopyPlans = !existingMembers.HasCopyFrom || !existingMembers.HasReset;
        var (properties, propertyDiagnostics) = CollectSettingsProperties(
            symbol,
            classSyntax.Identifier.GetLocation(),
            compilation,
            validateCopyPlans);

        if (propertyDiagnostics.Length > 0)
        {
            return SettingsDataModel.FromDiagnostics([.. propertyDiagnostics]);
        }

        return new SettingsDataModel(
            HintName: SanitizeHintName(symbol.GetStableHintName("SettingsData.g.cs")),
            EscapedNamespace: EscapeNamespace(symbol.GetNamespace()),
            EscapedTypeNameWithGenerics: BuildNameWithTypeParameters(symbol),
            AccessibilityKeyword: GetAccessibilityKeyword(symbol.DeclaredAccessibility),
            ContainingTypes: containingTypes,
            SchemaVersion: options.Version,
            GenerateVersion: options.GenerateVersion && !existingMembers.HasVersion,
            GenerateLastModified: options.GenerateLastModified && !existingMembers.HasLastModified,
            ImplementICloneable: options.ImplementICloneable,
            EmitExplicitICloneableMethod: options.ImplementICloneable && !HasManualICloneableImplementation(symbol),
            HasWritableVersion: existingMembers.HasWritableVersion,
            HasWritableLastModified: existingMembers.HasWritableLastModified,
            HasManualLoadFrom: existingMembers.HasLoadFrom,
            HasManualReset: existingMembers.HasReset,
            HasManualClone: existingMembers.HasClone,
            HasManualCopyFrom: existingMembers.HasCopyFrom,
            Properties: properties,
            Diagnostics: default);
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

    private static bool HasManualICloneableImplementation(INamedTypeSymbol symbol)
    {
        foreach (var member in symbol.GetMembers())
        {
            if (member is not IMethodSymbol { IsStatic: false, Parameters.Length: 0 } method)
            {
                continue;
            }

            if (method.MethodKind == MethodKind.ExplicitInterfaceImplementation &&
                method.ExplicitInterfaceImplementations.Any(static impl =>
                    string.Equals(impl.ContainingType.ToDisplayString(), "System.ICloneable", StringComparison.Ordinal) &&
                    string.Equals(impl.Name, "Clone", StringComparison.Ordinal)))
            {
                return true;
            }

            if (method.MethodKind == MethodKind.Ordinary &&
                method.DeclaredAccessibility == Accessibility.Public &&
                string.Equals(method.Name, "Clone", StringComparison.Ordinal) &&
                method.ReturnType.SpecialType == SpecialType.System_Object)
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryFindUnsatisfiedRequiredMember(INamedTypeSymbol symbol, out string memberName)
    {
        var ctor = GetAccessibleParameterlessConstructor(symbol);
        if (ctor is not null && HasSetsRequiredMembersAttribute(ctor))
        {
            memberName = string.Empty;
            return false;
        }

        for (var current = symbol; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
        {
            foreach (var member in current.GetMembers())
            {
                if (member is IPropertySymbol { IsStatic: false, IsRequired: true } reqProp)
                {
                    memberName = reqProp.Name;
                    return true;
                }

                if (member is IFieldSymbol { IsStatic: false, IsRequired: true } reqField)
                {
                    memberName = reqField.Name;
                    return true;
                }
            }
        }

        memberName = string.Empty;
        return false;
    }

    private static bool HasSetsRequiredMembersAttribute(IMethodSymbol ctor)
    {
        foreach (var attr in ctor.GetAttributes())
        {
            if (string.Equals(
                    attr.AttributeClass?.ToDisplayString(),
                    "System.Diagnostics.CodeAnalysis.SetsRequiredMembersAttribute",
                    StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static IMethodSymbol? GetAccessibleParameterlessConstructor(INamedTypeSymbol symbol)
    {
        foreach (var ctor in symbol.InstanceConstructors)
        {
            if (ctor.Parameters.Length == 0 &&
                ctor.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal or Accessibility.Private)
            {
                return ctor;
            }
        }

        return null;
    }

    private static bool HasAccessibleParameterlessConstructor(INamedTypeSymbol symbol) =>
        GetAccessibleParameterlessConstructor(symbol) is not null;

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
        containingTypes = new EquatableArray<ContainingTypeModel>([.. stack]);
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

    private static (EquatableArray<SettingsPropertyModel> Properties, ImmutableArray<DiagnosticInfo> Diagnostics)
        CollectSettingsProperties(
            INamedTypeSymbol symbol,
            Location fallbackLocation,
            Compilation compilation,
            bool validateCopyPlans)
    {
        var collected = new List<SettingsPropertyModel>();
        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        // 从派生类向基类遍历，确保派生类 new/override 成员优先匹配，再反转保持基类优先的稳定输出顺序。
        for (var current = symbol; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
        {
            foreach (var member in current.GetMembers())
            {
                if (!TrySelectCandidateProperty(member, symbol, compilation, seen, out var prop))
                {
                    continue;
                }

                var activeTypes = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
                if (!TryBuildCopyPlan(prop!.Type, symbol, compilation, activeTypes, out var plan, out var unsupportedType))
                {
                    if (validateCopyPlans)
                    {
                        var location = prop.Locations.FirstOrDefault(static loc => loc.IsInSource) ?? fallbackLocation;
                        diagnostics.Add(DiagnosticInfo.Create(
                            SettingsDataDiagnostics.UnsupportedPropertyType,
                            location,
                            prop.Name,
                            symbol.Name,
                            unsupportedType!.ToDisplayString()));
                    }

                    continue;
                }

                collected.Add(new SettingsPropertyModel(
                    EscapedName: EscapeIdentifier(prop.Name),
                    CopyPlan: plan!));
            }
        }

        collected.Reverse();
        return (new EquatableArray<SettingsPropertyModel>([.. collected]), diagnostics.ToImmutable());
    }

    private static bool TrySelectCandidateProperty(
        ISymbol member,
        INamedTypeSymbol symbol,
        Compilation compilation,
        HashSet<string> seen,
        out IPropertySymbol? property)
    {
        property = null;
        if (member is not IPropertySymbol prop || prop.IsStatic || prop.IsIndexer || !seen.Add(prop.Name))
        {
            return false;
        }

        if (prop.Name is "Version" or "LastModified" ||
            HasIgnoreAttribute(prop) ||
            prop.GetMethod is null ||
            prop.SetMethod is null ||
            prop.SetMethod.IsInitOnly)
        {
            return false;
        }

        // 同时验证属性及其 getter/setter 在目标类型上下文内的可访问性（覆盖跨程序集 internal 与基类 private 访问器）。
        if (!compilation.IsSymbolAccessibleWithin(prop, symbol) ||
            !compilation.IsSymbolAccessibleWithin(prop.GetMethod, symbol) ||
            !compilation.IsSymbolAccessibleWithin(prop.SetMethod, symbol))
        {
            return false;
        }

        property = prop;
        return true;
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

    private static bool TryBuildCopyPlan(
        ITypeSymbol type,
        INamedTypeSymbol targetSymbol,
        Compilation compilation,
        HashSet<ITypeSymbol> activeTypes,
        out CopyValuePlan? plan,
        out ITypeSymbol? unsupportedType)
    {
        var nonNullableType = type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        var fullTypeName = nonNullableType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        if (IsDirectCopySafeType(nonNullableType, new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default)))
        {
            plan = CreateSimplePlan(SettingsPropertyCopyKind.Direct, fullTypeName);
            unsupportedType = null;
            return true;
        }

        if (!activeTypes.Add(nonNullableType))
        {
            plan = null;
            unsupportedType = nonNullableType;
            return false;
        }

        try
        {
            if (nonNullableType is IArrayTypeSymbol { Rank: 1 } arrayType)
            {
                return TryBuildArrayCopyPlan(arrayType, fullTypeName, targetSymbol, compilation, activeTypes, out plan, out unsupportedType);
            }

            if (nonNullableType is INamedTypeSymbol named)
            {
                return TryBuildNamedCopyPlan(named, fullTypeName, targetSymbol, compilation, activeTypes, out plan, out unsupportedType);
            }

            plan = null;
            unsupportedType = nonNullableType;
            return false;
        }
        finally
        {
            activeTypes.Remove(nonNullableType);
        }
    }

    private static bool TryBuildArrayCopyPlan(
        IArrayTypeSymbol arrayType,
        string fullTypeName,
        INamedTypeSymbol targetSymbol,
        Compilation compilation,
        HashSet<ITypeSymbol> activeTypes,
        out CopyValuePlan? plan,
        out ITypeSymbol? unsupportedType)
    {
        if (!TryBuildCopyPlan(arrayType.ElementType, targetSymbol, compilation, activeTypes, out var elementPlan, out unsupportedType))
        {
            plan = null;
            return false;
        }

        SplitJaggedArrayCreationType(arrayType.ElementType, out var baseType, out var rankSuffix);
        plan = new CopyValuePlan(
            SettingsPropertyCopyKind.SingleDimensionalArray,
            fullTypeName,
            arrayType.ElementType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            string.Empty,
            baseType,
            rankSuffix,
            ElementPlan: elementPlan,
            KeyPlan: null);
        return true;
    }

    private static bool TryBuildNamedCopyPlan(
        INamedTypeSymbol named,
        string fullTypeName,
        INamedTypeSymbol targetSymbol,
        Compilation compilation,
        HashSet<ITypeSymbol> activeTypes,
        out CopyValuePlan? plan,
        out ITypeSymbol? unsupportedType)
    {
        var original = named.OriginalDefinition.ToDisplayString();
        if (original is "System.Collections.Generic.List<T>" or "System.Collections.Generic.HashSet<T>" &&
            named.TypeArguments.Length == 1)
        {
            var kind = string.Equals(original, "System.Collections.Generic.List<T>", StringComparison.Ordinal)
                ? SettingsPropertyCopyKind.List
                : SettingsPropertyCopyKind.HashSet;
            return TryBuildSingleArgCollectionPlan(kind, named.TypeArguments[0], fullTypeName, targetSymbol, compilation, activeTypes, out plan, out unsupportedType);
        }

        if (string.Equals(original, "System.Collections.Generic.Dictionary<TKey, TValue>", StringComparison.Ordinal) &&
            named.TypeArguments.Length == 2)
        {
            return TryBuildDictionaryCopyPlan(named, fullTypeName, targetSymbol, compilation, activeTypes, out plan, out unsupportedType);
        }

        if (named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
            named.TypeArguments.Length == 1 &&
            named.TypeArguments[0] is INamedTypeSymbol nullableInner &&
            HasTypedCloneMethod(nullableInner, targetSymbol, compilation))
        {
            plan = CreateSimplePlan(
                SettingsPropertyCopyKind.TypedClone,
                fullTypeName,
                isValueType: true,
                isNullableValueType: true);
            unsupportedType = null;
            return true;
        }

        if (HasTypedCloneMethod(named, targetSymbol, compilation))
        {
            plan = CreateSimplePlan(
                SettingsPropertyCopyKind.TypedClone,
                fullTypeName,
                isValueType: named.IsValueType,
                isNullableValueType: false);
            unsupportedType = null;
            return true;
        }

        plan = null;
        unsupportedType = named;
        return false;
    }

    private static bool TryBuildSingleArgCollectionPlan(
        SettingsPropertyCopyKind kind,
        ITypeSymbol elementType,
        string fullTypeName,
        INamedTypeSymbol targetSymbol,
        Compilation compilation,
        HashSet<ITypeSymbol> activeTypes,
        out CopyValuePlan? plan,
        out ITypeSymbol? unsupportedType)
    {
        if (!TryBuildCopyPlan(elementType, targetSymbol, compilation, activeTypes, out var elemPlan, out unsupportedType))
        {
            plan = null;
            return false;
        }

        plan = new CopyValuePlan(
            kind,
            fullTypeName,
            elementType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            string.Empty,
            string.Empty,
            string.Empty,
            ElementPlan: elemPlan,
            KeyPlan: null);
        return true;
    }

    private static bool TryBuildDictionaryCopyPlan(
        INamedTypeSymbol named,
        string fullTypeName,
        INamedTypeSymbol targetSymbol,
        Compilation compilation,
        HashSet<ITypeSymbol> activeTypes,
        out CopyValuePlan? plan,
        out ITypeSymbol? unsupportedType)
    {
        if (!TryBuildCopyPlan(named.TypeArguments[0], targetSymbol, compilation, activeTypes, out var keyPlan, out unsupportedType) ||
            !TryBuildCopyPlan(named.TypeArguments[1], targetSymbol, compilation, activeTypes, out var valPlan, out unsupportedType))
        {
            plan = null;
            return false;
        }

        plan = new CopyValuePlan(
            SettingsPropertyCopyKind.Dictionary,
            fullTypeName,
            named.TypeArguments[0].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            named.TypeArguments[1].ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            string.Empty,
            string.Empty,
            ElementPlan: valPlan,
            KeyPlan: keyPlan);
        return true;
    }

    private static CopyValuePlan CreateSimplePlan(
        SettingsPropertyCopyKind kind,
        string fullTypeName,
        bool isValueType = false,
        bool isNullableValueType = false)
    {
        return new CopyValuePlan(
            kind,
            fullTypeName,
            string.Empty,
            string.Empty,
            string.Empty,
            string.Empty,
            ElementPlan: null,
            KeyPlan: null,
            IsValueType: isValueType,
            IsNullableValueType: isNullableValueType);
    }

    private static bool IsDirectCopySafeType(ITypeSymbol type, HashSet<ITypeSymbol> visitedStructs)
    {
        var nonNullable = type.WithNullableAnnotation(NullableAnnotation.NotAnnotated);
        if (nonNullable.SpecialType is SpecialType.System_String
            or SpecialType.System_Boolean
            or SpecialType.System_Char
            or SpecialType.System_SByte
            or SpecialType.System_Byte
            or SpecialType.System_Int16
            or SpecialType.System_UInt16
            or SpecialType.System_Int32
            or SpecialType.System_UInt32
            or SpecialType.System_Int64
            or SpecialType.System_UInt64
            or SpecialType.System_Decimal
            or SpecialType.System_Single
            or SpecialType.System_Double
            or SpecialType.System_IntPtr
            or SpecialType.System_UIntPtr
            or SpecialType.System_DateTime)
        {
            return true;
        }

        if (nonNullable.TypeKind == TypeKind.Enum)
        {
            return true;
        }

        if (nonNullable is ITypeParameterSymbol tp)
        {
            return tp.HasUnmanagedTypeConstraint;
        }

        if (nonNullable is not INamedTypeSymbol named)
        {
            return false;
        }

        if (named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T && named.TypeArguments.Length == 1)
        {
            return IsDirectCopySafeType(named.TypeArguments[0], visitedStructs);
        }

        if (IsKnownImmutableType(named))
        {
            return true;
        }

        // 对自定义 struct 递归检查全部实例字段，防止含 List/数组/可变引用的 struct 被浅拷贝共享。
        return named.IsValueType && IsStructDirectCopySafe(named, visitedStructs);
    }

    private static bool IsKnownImmutableType(INamedTypeSymbol named)
    {
        var display = named.OriginalDefinition.ToDisplayString();
        return display is "System.Uri"
            or "System.Version"
            or "System.Type"
            or "System.DateTimeOffset"
            or "System.TimeSpan"
            or "System.Guid"
            or "System.DateOnly"
            or "System.TimeOnly"
            or "System.Half"
            or "System.Int128"
            or "System.UInt128"
            or "System.Numerics.Vector2"
            or "System.Numerics.Vector3"
            or "System.Numerics.Vector4"
            or "System.Numerics.Quaternion"
            or "System.Numerics.Matrix3x2"
            or "System.Numerics.Matrix4x4";
    }

    private static bool IsStructDirectCopySafe(INamedTypeSymbol structType, HashSet<ITypeSymbol> visitedStructs)
    {
        if (!visitedStructs.Add(structType))
        {
            return true;
        }

        try
        {
            foreach (var member in structType.GetMembers())
            {
                if (member is IFieldSymbol { IsStatic: false } field &&
                    !IsDirectCopySafeType(field.Type, visitedStructs))
                {
                    return false;
                }
            }

            return true;
        }
        finally
        {
            visitedStructs.Remove(structType);
        }
    }

    private static bool HasTypedCloneMethod(
        INamedTypeSymbol type,
        INamedTypeSymbol targetSymbol,
        Compilation compilation)
    {
        if (type.SpecialType == SpecialType.System_String)
        {
            return false;
        }

        foreach (var member in type.GetMembers("Clone"))
        {
            if (member is IMethodSymbol { IsStatic: false, Parameters.Length: 0 } method &&
                compilation.IsSymbolAccessibleWithin(method, targetSymbol) &&
                SymbolEqualityComparer.Default.Equals(method.ReturnType.WithNullableAnnotation(NullableAnnotation.NotAnnotated), type))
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

    private static void SplitJaggedArrayCreationType(
        ITypeSymbol elementType,
        out string baseType,
        out string rankSuffix)
    {
        var suffixBuilder = new StringBuilder();
        var current = elementType;
        while (current is IArrayTypeSymbol nestedArray)
        {
            suffixBuilder.Append('[');
            for (var i = 1; i < nestedArray.Rank; i++)
            {
                suffixBuilder.Append(',');
            }

            suffixBuilder.Append(']');
            current = nestedArray.ElementType;
        }

        baseType = current.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        rankSuffix = suffixBuilder.ToString();
    }

    private static string SanitizeHintName(string hintName)
    {
        return hintName.Replace("@", string.Empty);
    }

    private static string EscapeIdentifier(string identifier)
    {
        if (string.IsNullOrEmpty(identifier))
        {
            return identifier;
        }

        var unescaped = identifier[0] == '@' ? identifier.Substring(1) : identifier;
        return SyntaxFacts.GetKeywordKind(unescaped) != SyntaxKind.None
            ? "@" + unescaped
            : unescaped;
    }

    private static string EscapeNamespace(string? ns)
    {
        if (string.IsNullOrEmpty(ns))
        {
            return string.Empty;
        }

        var segments = ns!.Split('.');
        for (var i = 0; i < segments.Length; i++)
        {
            segments[i] = EscapeIdentifier(segments[i]);
        }

        return string.Join(".", segments);
    }

    private static string BuildNameWithTypeParameters(INamedTypeSymbol symbol)
    {
        var escapedName = EscapeIdentifier(symbol.Name);
        if (symbol.TypeParameters.Length == 0)
        {
            return escapedName;
        }

        return escapedName + "<" + string.Join(", ", symbol.TypeParameters.Select(static tp => EscapeIdentifier(tp.Name))) + ">";
    }

    private static string GetTypeKeyword(INamedTypeSymbol symbol)
    {
        if (symbol.TypeKind == TypeKind.Interface)
        {
            return "interface";
        }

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
