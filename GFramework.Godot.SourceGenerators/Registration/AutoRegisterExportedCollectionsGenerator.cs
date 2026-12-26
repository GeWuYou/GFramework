// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.SourceGenerators.Diagnostics;
using GFramework.SourceGenerators.Common.Constants;
using GFramework.SourceGenerators.Common.Diagnostics;
using GFramework.SourceGenerators.Common.Extensions;
using GFramework.SourceGenerators.Common.Incremental;

namespace GFramework.Godot.SourceGenerators.Registration;

/// <summary>
///     为导出集合生成批量注册样板方法。
/// </summary>
/// <remarks>
///     该生成器会扫描标记了 <c>AutoRegisterExportedCollectionsAttribute</c> 的 <see langword="partial"/> 类型，
///     为其中使用 <c>RegisterExportedCollectionAttribute</c> 声明的集合成员生成集中注册方法。
///     仅当集合可枚举、元素类型可推导、注册表成员存在且可找到兼容的实例注册方法时才会输出代码；
///     否则通过 <c>GF_AutoExport_001</c> 到 <c>GF_AutoExport_008</c> 以及公共 <c>ClassMustBePartial</c> 诊断显式阻止生成。
/// </remarks>
[Generator]
public sealed class AutoRegisterExportedCollectionsGenerator : IIncrementalGenerator
{
    private const string AutoRegisterExportedCollectionsAttributeMetadataName =
        $"{PathContests.GodotSourceGeneratorsAbstractionsPath}.UI.AutoRegisterExportedCollectionsAttribute";

    private const string RegisterExportedCollectionAttributeMetadataName =
        $"{PathContests.GodotSourceGeneratorsAbstractionsPath}.UI.RegisterExportedCollectionAttribute";

    private const string GeneratedMethodName = "__RegisterExportedCollections_Generated";

    /// <summary>
    ///     配置导出集合自动注册的增量生成管线。
    /// </summary>
    /// <param name="context">用于注册候选筛选、语义转换和最终源输出的增量生成上下文。</param>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context.SyntaxProvider.ForAttributeWithMetadataName(
                AutoRegisterExportedCollectionsAttributeMetadataName,
                static (node, _) => node is ClassDeclarationSyntax,
                static (syntaxContext, cancellationToken) => Transform(syntaxContext, cancellationToken))
            .Collect()
            .Select(static (entries, _) => DeduplicateModels(entries));

        context.RegisterSourceOutput(models, static (spc, items) => EmitSources(spc, items));

        var diagnostics = models.SelectMany(static (items, _) => CollectDiagnostics(items));
        context.RegisterSourceOutput(
            diagnostics.Combine(context.CompilationProvider),
            static (spc, pair) => spc.ReportDiagnostic(pair.Left.ToDiagnostic(pair.Right)));
    }

    private static AutoRegisterModel? Transform(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        if (context.TargetNode is not ClassDeclarationSyntax classDeclaration ||
            context.TargetSymbol is not INamedTypeSymbol typeSymbol)
        {
            return null;
        }

        var compilation = context.SemanticModel.Compilation;
        var registerCollectionAttribute =
            compilation.GetTypeByMetadataName(RegisterExportedCollectionAttributeMetadataName);
        var enumerableType = compilation.GetTypeByMetadataName("System.Collections.IEnumerable");

        if (registerCollectionAttribute is null || enumerableType is null)
            return null;

        var typeKey = typeSymbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var fallbackLocation = classDeclaration.Identifier.GetLocation();
        var diagnostics = ImmutableArray.CreateBuilder<DiagnosticInfo>();

        if (!CanGenerateForType(diagnostics, typeSymbol, fallbackLocation) ||
            typeSymbol.CollectGeneratedMethodConflicts(diagnostics, fallbackLocation, GeneratedMethodName))
        {
            return AutoRegisterModel.FromDiagnostics(
                typeKey,
                new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable()));
        }

        var registrations = CollectRegistrations(
            diagnostics,
            compilation,
            typeSymbol,
            registerCollectionAttribute,
            enumerableType,
            cancellationToken);

        var collectedDiagnostics = new EquatableArray<DiagnosticInfo>(diagnostics.ToImmutable());
        if (registrations.IsDefaultOrEmpty)
        {
            return collectedDiagnostics.IsDefaultOrEmpty
                ? null
                : AutoRegisterModel.FromDiagnostics(typeKey, collectedDiagnostics);
        }

        var ns = typeSymbol.ContainingNamespace.IsGlobalNamespace
            ? null
            : typeSymbol.ContainingNamespace.ToDisplayString();

        return new AutoRegisterModel(
            typeKey,
            typeSymbol.Name,
            typeSymbol.TypeParameters.Length,
            ns,
            GetTypeDeclarationKeyword(typeSymbol),
            GetTypeDeclarationName(typeSymbol),
            ExtractTypeConstraints(typeSymbol),
            registrations,
            collectedDiagnostics);
    }

    private static EquatableArray<AutoRegisterModel> DeduplicateModels(
        ImmutableArray<AutoRegisterModel?> entries)
    {
        if (entries.IsDefaultOrEmpty)
            return EquatableArray<AutoRegisterModel>.Empty;

        var seenKeys = new HashSet<string>(StringComparer.Ordinal);
        ImmutableArray<AutoRegisterModel>.Builder? builder = null;

        foreach (var entry in entries)
        {
            if (!entry.HasValue || !seenKeys.Add(entry.Value.TypeKey))
                continue;

            builder ??= ImmutableArray.CreateBuilder<AutoRegisterModel>(entries.Length);
            builder.Add(entry.Value);
        }

        return builder is null
            ? EquatableArray<AutoRegisterModel>.Empty
            : new EquatableArray<AutoRegisterModel>(builder.ToImmutable());
    }

    private static ImmutableArray<DiagnosticInfo> CollectDiagnostics(
        EquatableArray<AutoRegisterModel> items)
    {
        ImmutableArray<DiagnosticInfo>.Builder? builder = null;
        foreach (var model in items)
        {
            foreach (var diagnostic in model.Diagnostics)
            {
                builder ??= ImmutableArray.CreateBuilder<DiagnosticInfo>();
                builder.Add(diagnostic);
            }
        }

        return builder is null ? [] : builder.ToImmutable();
    }

    private static void EmitSources(
        SourceProductionContext context,
        EquatableArray<AutoRegisterModel> items)
    {
        foreach (var model in items)
        {
            if (model.Registrations.IsDefaultOrEmpty)
                continue;

            context.AddSource(GetHintName(model), GenerateSource(model));
        }
    }

    private static bool CanGenerateForType(
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        INamedTypeSymbol typeSymbol,
        Location fallbackLocation)
    {
        if (typeSymbol.ContainingType is not null)
        {
            diagnostics.Add(DiagnosticInfo.Create(
                AutoRegisterExportedCollectionsDiagnostics.NestedClassNotSupported,
                fallbackLocation,
                typeSymbol.Name));
            return false;
        }

        if (typeSymbol.AreAllDeclarationsPartial())
            return true;

        diagnostics.Add(DiagnosticInfo.Create(
            CommonDiagnostics.ClassMustBePartial,
            fallbackLocation,
            typeSymbol.Name));
        return false;
    }

    private static EquatableArray<RegistrationSpec> CollectRegistrations(
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        Compilation compilation,
        INamedTypeSymbol typeSymbol,
        INamedTypeSymbol registerCollectionAttribute,
        INamedTypeSymbol enumerableType,
        CancellationToken cancellationToken)
    {
        ImmutableArray<RegistrationSpec>.Builder? registrations = null;

        foreach (var member in typeSymbol.GetMembers())
        {
            if (member is not IFieldSymbol and not IPropertySymbol)
                continue;

            var attribute = member.GetAttributes()
                .FirstOrDefault(attr =>
                    SymbolEqualityComparer.Default.Equals(attr.AttributeClass, registerCollectionAttribute));

            if (attribute is null)
                continue;

            if (!TryCreateRegistration(
                    diagnostics,
                    compilation,
                    typeSymbol,
                    member,
                    attribute,
                    enumerableType,
                    cancellationToken,
                    out var registration))
            {
                continue;
            }

            registrations ??= ImmutableArray.CreateBuilder<RegistrationSpec>();
            registrations.Add(registration);
        }

        return registrations is null
            ? EquatableArray<RegistrationSpec>.Empty
            : new EquatableArray<RegistrationSpec>(registrations.ToImmutable());
    }

    private static bool TryCreateRegistration(
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        Compilation compilation,
        INamedTypeSymbol ownerType,
        ISymbol collectionMember,
        AttributeData attribute,
        INamedTypeSymbol enumerableType,
        CancellationToken cancellationToken,
        out RegistrationSpec registration)
    {
        registration = default;

        if (!TryResolveCollectionType(diagnostics, collectionMember, enumerableType, out var collectionType))
            return false;

        if (!TryResolveRegistryTarget(
                diagnostics,
                compilation,
                ownerType,
                collectionMember,
                attribute,
                cancellationToken,
                out var registryMemberName,
                out var registerMethodName,
                out var registryType))
        {
            return false;
        }

        if (!TryResolveElementType(diagnostics, collectionMember, collectionType, out var elementType))
            return false;

        if (!HasCompatibleRegisterMethod(compilation, ownerType, registryType, registerMethodName, elementType))
        {
            diagnostics.Add(DiagnosticInfo.Create(
                AutoRegisterExportedCollectionsDiagnostics.RegisterMethodNotFound,
                collectionMember.Locations.FirstOrDefault() ?? Location.None,
                registerMethodName,
                registryMemberName,
                collectionMember.Name));
            return false;
        }

        registration = new RegistrationSpec(collectionMember.Name, registryMemberName, registerMethodName);
        return true;
    }

    private static bool TryResolveCollectionType(
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        ISymbol collectionMember,
        INamedTypeSymbol enumerableType,
        out ITypeSymbol collectionType)
    {
        collectionType = null!;

        if (!IsInstanceReadableMember(collectionMember))
        {
            diagnostics.Add(DiagnosticInfo.Create(
                AutoRegisterExportedCollectionsDiagnostics.CollectionMemberMustBeInstanceReadable,
                collectionMember.Locations.FirstOrDefault() ?? Location.None,
                collectionMember.Name));
            return false;
        }

        var resolvedType = GetMemberType(collectionMember);
        if (resolvedType is null)
            return false;

        if (!resolvedType.IsAssignableTo(enumerableType))
        {
            diagnostics.Add(DiagnosticInfo.Create(
                AutoRegisterExportedCollectionsDiagnostics.CollectionTypeMustBeEnumerable,
                collectionMember.Locations.FirstOrDefault() ?? Location.None,
                collectionMember.Name));
            return false;
        }

        collectionType = resolvedType;
        return true;
    }

    private static bool TryResolveRegistryTarget(
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        Compilation compilation,
        INamedTypeSymbol ownerType,
        ISymbol collectionMember,
        AttributeData attribute,
        CancellationToken cancellationToken,
        out string registryMemberName,
        out string registerMethodName,
        out INamedTypeSymbol registryType)
    {
        registryMemberName = string.Empty;
        registerMethodName = string.Empty;
        registryType = null!;

        if (!TryGetRegistrationAttributeArguments(
                diagnostics,
                collectionMember,
                attribute,
                cancellationToken,
                out registryMemberName,
                out registerMethodName))
        {
            return false;
        }

        var registryMember = FindRegistryMember(ownerType, registryMemberName);
        if (registryMember is null)
        {
            diagnostics.Add(DiagnosticInfo.Create(
                AutoRegisterExportedCollectionsDiagnostics.RegistryMemberNotFound,
                collectionMember.Locations.FirstOrDefault() ?? Location.None,
                registryMemberName,
                collectionMember.Name,
                ownerType.Name));
            return false;
        }

        if (!IsInstanceReadableMember(registryMember) ||
            !compilation.IsSymbolAccessibleWithin(registryMember, ownerType))
        {
            diagnostics.Add(DiagnosticInfo.Create(
                AutoRegisterExportedCollectionsDiagnostics.RegistryMemberMustBeInstanceReadable,
                registryMember.Locations.FirstOrDefault() ?? Location.None,
                registryMemberName,
                collectionMember.Name));
            return false;
        }

        if (GetMemberType(registryMember) is not INamedTypeSymbol resolvedRegistryType)
            return false;

        registryType = resolvedRegistryType;
        return true;
    }

    private static bool TryResolveElementType(
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        ISymbol collectionMember,
        ITypeSymbol collectionType,
        out ITypeSymbol elementType)
    {
        elementType = null!;

        var resolvedElementType = TryGetElementType(collectionType);
        if (resolvedElementType is null)
        {
            // Non-generic IEnumerable exposes elements as object at compile time, which is not safe
            // for validating or generating a strongly typed registry call.
            diagnostics.Add(DiagnosticInfo.Create(
                AutoRegisterExportedCollectionsDiagnostics.CollectionElementTypeCouldNotBeInferred,
                collectionMember.Locations.FirstOrDefault() ?? Location.None,
                collectionMember.Name));
            return false;
        }

        elementType = resolvedElementType;
        return true;
    }

    private static bool HasCompatibleRegisterMethod(
        Compilation compilation,
        INamedTypeSymbol ownerType,
        INamedTypeSymbol registryType,
        string registerMethodName,
        ITypeSymbol elementType)
    {
        return EnumerateCandidateMethods(registryType, registerMethodName)
            .Any(method =>
                !method.IsStatic &&
                method.Parameters.Length == 1 &&
                compilation.IsSymbolAccessibleWithin(method, ownerType) &&
                CanAcceptElementType(compilation, elementType, method.Parameters[0].Type));
    }

    private static ITypeSymbol? GetMemberType(ISymbol member)
    {
        return member switch
        {
            IFieldSymbol field => field.Type,
            IPropertySymbol property => property.Type,
            _ => null,
        };
    }

    private static bool IsInstanceReadableMember(ISymbol member)
    {
        // Generated code always reads through `this.<member>`, so only instance fields and
        // readable non-indexer instance properties are valid targets.
        return member switch
        {
            IFieldSymbol field => !field.IsStatic,
            IPropertySymbol property =>
                !property.IsStatic &&
                property.Parameters.Length == 0 &&
                property.GetMethod is not null,
            _ => false,
        };
    }

    private static bool CanAcceptElementType(
        Compilation compilation,
        ITypeSymbol elementType,
        ITypeSymbol parameterType)
    {
        if (elementType.IsAssignableTo(parameterType as INamedTypeSymbol))
            return true;

        // Fall back to Roslyn's conversion rules so arrays and other non-named types are
        // validated the same way the generated invocation will be bound by the compiler.
        return compilation.ClassifyConversion(elementType, parameterType).IsImplicit;
    }

    private static ISymbol? FindRegistryMember(
        INamedTypeSymbol ownerType,
        string registryMemberName)
    {
        for (var currentType = ownerType; currentType is not null; currentType = currentType.BaseType)
        {
            // Search the owner hierarchy one level at a time so the generator follows the same
            // name-hiding order as `this.<member>` in generated code.
            foreach (var member in currentType.GetMembers(registryMemberName))
            {
                if (member is IFieldSymbol or IPropertySymbol)
                    return member;
            }
        }

        return null;
    }

    private static IEnumerable<IMethodSymbol> EnumerateCandidateMethods(
        INamedTypeSymbol registryType,
        string registerMethodName)
    {
        foreach (var member in registryType.GetMembers(registerMethodName))
        {
            if (member is IMethodSymbol method)
                yield return method;
        }

        for (var baseType = registryType.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            foreach (var member in baseType.GetMembers(registerMethodName))
            {
                if (member is IMethodSymbol method)
                    yield return method;
            }
        }

        if (registryType.TypeKind != TypeKind.Interface)
            yield break;

        foreach (var interfaceType in registryType.AllInterfaces)
        {
            foreach (var member in interfaceType.GetMembers(registerMethodName))
            {
                if (member is IMethodSymbol method)
                    yield return method;
            }
        }
    }

    private static bool TryGetRegistrationAttributeArguments(
        ImmutableArray<DiagnosticInfo>.Builder diagnostics,
        ISymbol collectionMember,
        AttributeData attribute,
        CancellationToken cancellationToken,
        out string registryMemberName,
        out string registerMethodName)
    {
        registryMemberName = string.Empty;
        registerMethodName = string.Empty;

        if (attribute.ConstructorArguments.Length != 2 ||
            attribute.ConstructorArguments[0].Value is not string registryName ||
            attribute.ConstructorArguments[1].Value is not string methodName)
        {
            diagnostics.Add(DiagnosticInfo.Create(
                AutoRegisterExportedCollectionsDiagnostics.InvalidAttributeArguments,
                attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation()
                ?? collectionMember.Locations.FirstOrDefault()
                ?? Location.None,
                collectionMember.Name));
            return false;
        }

        registryMemberName = registryName;
        registerMethodName = methodName;
        return true;
    }

    private static ITypeSymbol? TryGetElementType(ITypeSymbol typeSymbol)
    {
        if (typeSymbol is IArrayTypeSymbol arrayType)
            return arrayType.ElementType;

        if (typeSymbol is INamedTypeSymbol namedType &&
            namedType.IsGenericType &&
            namedType.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
        {
            return namedType.TypeArguments[0];
        }

        foreach (var interfaceType in typeSymbol.AllInterfaces)
        {
            if (interfaceType.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T)
                return interfaceType.TypeArguments[0];
        }

        return null;
    }

    private static string GenerateSource(AutoRegisterModel model)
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
        builder.AppendLine($"    private void {GeneratedMethodName}()");
        builder.AppendLine("    {");

        foreach (var registration in model.Registrations)
        {
            builder.Append("        if (this.");
            builder.Append(registration.CollectionMemberName);
            builder.Append(" is not null && this.");
            builder.Append(registration.RegistryMemberName);
            builder.AppendLine(" is not null)");
            builder.AppendLine("        {");
            builder.Append("            foreach (var __generatedItem in this.");
            builder.Append(registration.CollectionMemberName);
            builder.AppendLine(")");
            builder.AppendLine("            {");
            builder.Append("                this.");
            builder.Append(registration.RegistryMemberName);
            builder.Append('.');
            builder.Append(registration.RegisterMethodName);
            builder.AppendLine("(__generatedItem);");
            builder.AppendLine("            }");
            builder.AppendLine("        }");
        }

        builder.AppendLine("    }");
        builder.AppendLine("}");
        return builder.ToString();
    }

    private static string GetHintName(AutoRegisterModel model)
    {
        // Keep namespace dots and CLR generic arity (`N) intact so A.B_C vs A_B.C and Host<T> vs Host_1 never collide.
        var typeSegment = model.TypeArity > 0
            ? $"{model.TypeName}`{model.TypeArity.ToString(System.Globalization.CultureInfo.InvariantCulture)}"
            : model.TypeName;
        var prefix = model.NamespaceName is null
            ? typeSegment
            : $"{model.NamespaceName}.{typeSegment}";
        return $"{prefix}.AutoRegisterExportedCollections.g.cs";
    }

    private static string GetTypeDeclarationKeyword(INamedTypeSymbol typeSymbol)
    {
        return typeSymbol switch
        {
            { IsRecord: true, TypeKind: TypeKind.Struct } => "partial record struct",
            { IsRecord: true } => "partial record",
            { TypeKind: TypeKind.Struct } => "partial struct",
            { TypeKind: TypeKind.Class } => "partial class",
            { TypeKind: TypeKind.Interface } => "partial interface",
            _ => throw new NotSupportedException($"Unsupported type: {typeSymbol.TypeKind}"),
        };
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

    private readonly record struct RegistrationSpec(
        string CollectionMemberName,
        string RegistryMemberName,
        string RegisterMethodName);

    private readonly record struct AutoRegisterModel(
        string TypeKey,
        string TypeName,
        int TypeArity,
        string? NamespaceName,
        string DeclarationKeyword,
        string DeclarationName,
        EquatableArray<string> GenericConstraints,
        EquatableArray<RegistrationSpec> Registrations,
        EquatableArray<DiagnosticInfo> Diagnostics)
    {
        public static AutoRegisterModel FromDiagnostics(
            string typeKey,
            EquatableArray<DiagnosticInfo> diagnostics)
        {
            return new AutoRegisterModel(
                typeKey,
                string.Empty,
                TypeArity: 0,
                NamespaceName: null,
                string.Empty,
                string.Empty,
                EquatableArray<string>.Empty,
                EquatableArray<RegistrationSpec>.Empty,
                diagnostics);
        }
    }
}
