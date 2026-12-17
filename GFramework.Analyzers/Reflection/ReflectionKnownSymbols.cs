// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using GFramework.Analyzers.Helpers;
using Microsoft.CodeAnalysis;

namespace GFramework.Analyzers.Reflection;

/// <summary>
///     Caches well-known reflection, dynamic instantiation, expression-compilation, and JSON serialization symbols
///     for <see cref="ReflectionUsageAnalyzer" /> and classifies forbidden APIs without per-operation metadata lookups.
/// </summary>
internal sealed class ReflectionKnownSymbols(Compilation compilation)
{
    private const string ReflectionEmitNamespace = "System.Reflection.Emit";
    private const string ReflectionEmitPrefix = "System.Reflection.Emit.";

    private const string StandardAlternative =
        "prefer compile-time source generation, generic contracts, or explicit typed alternatives";

    private const string JsonAlternative =
        "pass a source-generated JsonTypeInfo<T>/JsonSerializerContext or use generic JsonStringEnumConverter<TEnum>";

    private const string EmitAlternative =
        "avoid runtime IL emission and prefer compile-time source generation or static delegates";

    private const string EmbeddedResourceAlternative =
        "embedded resource access via Assembly is disabled by gframework_reflection.allow_embedded_resources = false";

    private static readonly ImmutableHashSet<string> AssemblyEmbeddedResourceMethods =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "GetManifestResourceStream",
            "GetManifestResourceNames",
            "GetManifestResourceInfo");

    private static readonly ImmutableHashSet<string> ForbiddenAssemblyMethods =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "GetTypes",
            "GetExportedTypes",
            "GetForwardedTypes",
            "GetType",
            "CreateInstance",
            "Load",
            "LoadFrom",
            "LoadFile",
            "UnsafeLoadFrom",
            "LoadWithPartialName",
            "ReflectionOnlyLoad",
            "ReflectionOnlyLoadFrom",
            "GetCustomAttribute",
            "GetCustomAttributes",
            "GetCustomAttributesData",
            "IsDefined",
            "GetExecutingAssembly",
            "GetCallingAssembly",
            "GetEntryAssembly",
            "GetAssembly",
            "GetModules",
            "GetLoadedModules",
            "GetModule",
            "GetReferencedAssemblies",
            "GetSatelliteAssembly");

    private static readonly ImmutableHashSet<string> ForbiddenAssemblyProperties =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "DefinedTypes",
            "ExportedTypes",
            "CustomAttributes",
            "Modules",
            "LoadedModules");

    private static readonly ImmutableHashSet<string> ForbiddenTypeMethods =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "GetMethod",
            "GetMethods",
            "GetProperty",
            "GetProperties",
            "GetField",
            "GetFields",
            "GetMember",
            "GetMembers",
            "GetMemberWithSameMetadataDefinitionAs",
            "GetConstructor",
            "GetConstructors",
            "GetEvent",
            "GetEvents",
            "GetNestedType",
            "GetNestedTypes",
            "GetInterface",
            "GetInterfaces",
            "GetInterfaceMap",
            "GetDefaultMembers",
            "FindMembers",
            "FindInterfaces",
            "InvokeMember",
            "MakeGenericType",
            "MakeArrayType",
            "MakeByRefType",
            "MakePointerType",
            "GetCustomAttributes",
            "GetCustomAttributesData",
            "IsDefined",
            "GetTypeFromProgID",
            "GetTypeFromCLSID");

    private static readonly ImmutableHashSet<string> ForbiddenTypeProperties =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "DeclaredMethods",
            "DeclaredProperties",
            "DeclaredFields",
            "DeclaredMembers",
            "DeclaredConstructors",
            "DeclaredEvents",
            "DeclaredNestedTypes",
            "CustomAttributes",
            "TypeInitializer");

    private static readonly ImmutableHashSet<string> ForbiddenAttributeMethods =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "GetCustomAttribute",
            "GetCustomAttributes",
            "IsDefined");

    private static readonly ImmutableHashSet<string> ForbiddenActivatorMethods =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "CreateInstance",
            "CreateInstanceFrom",
            "CreateComInstanceFrom");

    private static readonly ImmutableHashSet<string> ForbiddenUninitializedMethods =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "GetUninitializedObject",
            "GetSafeUninitializedObject",
            "GetSerializableMembers",
            "GetObjectData",
            "PopulateObjectMembers");

    private static readonly ImmutableHashSet<string> ForbiddenDelegateMethods =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "DynamicInvoke",
            "CreateDelegate");

    private static readonly ImmutableHashSet<string> ForbiddenExpressionMethods =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "Compile",
            "CompileToMethod");

    private static readonly ImmutableHashSet<string> JsonSerializerReflectionMethods =
        ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "Serialize",
            "SerializeAsync",
            "SerializeToUtf8Bytes",
            "SerializeToDocument",
            "SerializeToElement",
            "SerializeToNode",
            "Deserialize",
            "DeserializeAsync",
            "DeserializeAsyncEnumerable");

    /// <summary>
    ///     Gets the <c>System.Type</c> symbol.
    /// </summary>
    public INamedTypeSymbol? SystemType
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Type");

    /// <summary>
    ///     Gets the <c>System.Attribute</c> symbol.
    /// </summary>
    public INamedTypeSymbol? SystemAttribute
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Attribute");

    /// <summary>
    ///     Gets the <c>System.Activator</c> symbol.
    /// </summary>
    public INamedTypeSymbol? SystemActivator
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Activator");

    /// <summary>
    ///     Gets the <c>System.Delegate</c> symbol.
    /// </summary>
    public INamedTypeSymbol? SystemDelegate
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Delegate");

    /// <summary>
    ///     Gets the <c>System.Reflection.Assembly</c> symbol.
    /// </summary>
    public INamedTypeSymbol? ReflectionAssembly
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Reflection.Assembly");

    /// <summary>
    ///     Gets the <c>System.Reflection.Module</c> symbol.
    /// </summary>
    public INamedTypeSymbol? ReflectionModule
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Reflection.Module");

    /// <summary>
    ///     Gets the <c>System.Reflection.MemberInfo</c> symbol.
    /// </summary>
    public INamedTypeSymbol? ReflectionMemberInfo
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Reflection.MemberInfo");

    /// <summary>
    ///     Gets the <c>System.Reflection.ParameterInfo</c> symbol.
    /// </summary>
    public INamedTypeSymbol? ReflectionParameterInfo
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Reflection.ParameterInfo");

    /// <summary>
    ///     Gets the <c>System.Reflection.CustomAttributeData</c> symbol.
    /// </summary>
    public INamedTypeSymbol? ReflectionCustomAttributeData
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Reflection.CustomAttributeData");

    /// <summary>
    ///     Gets the <c>System.Reflection.BindingFlags</c> symbol.
    /// </summary>
    public INamedTypeSymbol? ReflectionBindingFlags
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Reflection.BindingFlags");

    /// <summary>
    ///     Gets the <c>System.Reflection.CustomAttributeExtensions</c> symbol.
    /// </summary>
    public INamedTypeSymbol? ReflectionCustomAttributeExtensions
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Reflection.CustomAttributeExtensions");

    /// <summary>
    ///     Gets the <c>System.Reflection.RuntimeReflectionExtensions</c> symbol.
    /// </summary>
    public INamedTypeSymbol? ReflectionRuntimeExtensions
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Reflection.RuntimeReflectionExtensions");

    /// <summary>
    ///     Gets the <c>System.Reflection.IntrospectionExtensions</c> symbol.
    /// </summary>
    public INamedTypeSymbol? ReflectionIntrospectionExtensions
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Reflection.IntrospectionExtensions");

    /// <summary>
    ///     Gets the <c>System.Reflection.TypeInfo</c> symbol.
    /// </summary>
    public INamedTypeSymbol? ReflectionTypeInfo
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Reflection.TypeInfo");

    /// <summary>
    ///     Gets the <c>System.Runtime.CompilerServices.RuntimeHelpers</c> symbol.
    /// </summary>
    public INamedTypeSymbol? RuntimeHelpers
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.RuntimeHelpers");

    /// <summary>
    ///     Gets the <c>System.Runtime.Serialization.FormatterServices</c> symbol.
    /// </summary>
    public INamedTypeSymbol? FormatterServices
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Runtime.Serialization.FormatterServices");

    /// <summary>
    ///     Gets the <c>System.Linq.Expressions.LambdaExpression</c> symbol.
    /// </summary>
    public INamedTypeSymbol? LambdaExpression
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Linq.Expressions.LambdaExpression");

    /// <summary>
    ///     Gets the <c>System.Text.Json.JsonSerializer</c> symbol.
    /// </summary>
    public INamedTypeSymbol? JsonSerializer
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Text.Json.JsonSerializer");

    /// <summary>
    ///     Gets the non-generic <c>System.Text.Json.Serialization.Metadata.JsonTypeInfo</c> symbol.
    /// </summary>
    public INamedTypeSymbol? JsonTypeInfo
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Text.Json.Serialization.Metadata.JsonTypeInfo");

    /// <summary>
    ///     Gets the generic <c>System.Text.Json.Serialization.Metadata.JsonTypeInfo&lt;T&gt;</c> symbol.
    /// </summary>
    public INamedTypeSymbol? JsonTypeInfoGeneric
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Text.Json.Serialization.Metadata.JsonTypeInfo`1");

    /// <summary>
    ///     Gets the <c>System.Text.Json.Serialization.JsonSerializerContext</c> symbol.
    /// </summary>
    public INamedTypeSymbol? JsonSerializerContext
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Text.Json.Serialization.JsonSerializerContext");

    /// <summary>
    ///     Gets the non-generic <c>System.Text.Json.Serialization.JsonStringEnumConverter</c> symbol.
    /// </summary>
    public INamedTypeSymbol? JsonStringEnumConverterNonGeneric
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Text.Json.Serialization.JsonStringEnumConverter");

    /// <summary>
    ///     Gets the <c>System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver</c> symbol.
    /// </summary>
    public INamedTypeSymbol? DefaultJsonTypeInfoResolver
    {
        get;
    } = compilation.GetTypeByMetadataName("System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver");

    /// <summary>
    ///     Classifies a method invocation or method-group reference against reflection gate rules.
    /// </summary>
    /// <param name="method">The referenced method symbol.</param>
    /// <param name="policy">Active file-level reflection gate options.</param>
    /// <param name="apiDisplay">Receives a readable API label when forbidden.</param>
    /// <param name="guidance">Receives remediation guidance when forbidden.</param>
    /// <returns><see langword="true" /> when the method is forbidden under <paramref name="policy" />.</returns>
    public bool TryClassifyForbiddenMethod(
        IMethodSymbol method,
        ReflectionPolicy policy,
        out string apiDisplay,
        out string guidance)
    {
        var containingType = method.ContainingType;
        if (containingType is null)
        {
            apiDisplay = string.Empty;
            guidance = string.Empty;
            return false;
        }

        if (IsInReflectionEmitNamespace(containingType))
        {
            apiDisplay = FormatMember(containingType, method.Name);
            guidance = EmitAlternative;
            return true;
        }

        if (TryClassifyAssemblyMethod(containingType, method.Name, policy, out apiDisplay, out guidance))
        {
            return true;
        }

        if (TryClassifyTypeOrReflectionMethod(containingType, method, out apiDisplay, out guidance))
        {
            return true;
        }

        if (TryClassifyDynamicRuntimeMethod(containingType, method.Name, out apiDisplay, out guidance))
        {
            return true;
        }

        if (policy.ForbidReflectionJson
            && TryClassifyReflectionJsonMethod(containingType, method, out apiDisplay, out guidance))
        {
            return true;
        }

        apiDisplay = string.Empty;
        guidance = string.Empty;
        return false;
    }

    /// <summary>
    ///     Classifies a property access against reflection gate rules.
    /// </summary>
    /// <param name="property">The referenced property symbol.</param>
    /// <param name="policy">Active file-level reflection gate options.</param>
    /// <param name="apiDisplay">Receives a readable API label when forbidden.</param>
    /// <param name="guidance">Receives remediation guidance when forbidden.</param>
    /// <returns><see langword="true" /> when the property access is forbidden under <paramref name="policy" />.</returns>
    public bool TryClassifyForbiddenProperty(
        IPropertySymbol property,
        ReflectionPolicy policy,
        out string apiDisplay,
        out string guidance)
    {
        var containingType = property.ContainingType;
        if (containingType is null)
        {
            apiDisplay = string.Empty;
            guidance = string.Empty;
            return false;
        }

        if (IsInReflectionEmitNamespace(containingType))
        {
            apiDisplay = FormatMember(containingType, property.Name);
            guidance = EmitAlternative;
            return true;
        }

        if (!policy.AllowEmbeddedResources
            && string.Equals(property.Name, "Assembly", StringComparison.Ordinal)
            && IsSystemTypeOrTypeInfo(containingType))
        {
            apiDisplay = FormatMember(containingType, property.Name);
            guidance = EmbeddedResourceAlternative;
            return true;
        }

        if (SymbolAnalysisHelper.DerivesFromOrImplements(containingType, ReflectionAssembly)
            && ForbiddenAssemblyProperties.Contains(property.Name))
        {
            apiDisplay = FormatMember(containingType, property.Name);
            guidance = StandardAlternative;
            return true;
        }

        if (IsSystemTypeOrTypeInfo(containingType) && ForbiddenTypeProperties.Contains(property.Name))
        {
            apiDisplay = FormatMember(containingType, property.Name);
            guidance = StandardAlternative;
            return true;
        }

        apiDisplay = string.Empty;
        guidance = string.Empty;
        return false;
    }

    /// <summary>
    ///     Classifies an object creation or <c>typeof(...)</c> target type against reflection gate rules.
    /// </summary>
    /// <param name="type">The instantiated or referenced type symbol.</param>
    /// <param name="policy">Active file-level reflection gate options.</param>
    /// <param name="apiDisplay">Receives a readable type label when forbidden.</param>
    /// <param name="guidance">Receives remediation guidance when forbidden.</param>
    /// <returns><see langword="true" /> when the type is forbidden under <paramref name="policy" />.</returns>
    public bool TryClassifyForbiddenInstantiatedOrTypeOfType(
        ITypeSymbol? type,
        ReflectionPolicy policy,
        out string apiDisplay,
        out string guidance)
    {
        if (type is null)
        {
            apiDisplay = string.Empty;
            guidance = string.Empty;
            return false;
        }

        if (IsInReflectionEmitNamespace(type))
        {
            apiDisplay = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            guidance = EmitAlternative;
            return true;
        }

        if (policy.ForbidReflectionJson && IsForbiddenReflectionJsonType(type))
        {
            apiDisplay = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            guidance = JsonAlternative;
            return true;
        }

        apiDisplay = string.Empty;
        guidance = string.Empty;
        return false;
    }

    /// <summary>
    ///     Recursively inspects a declared type graph (unwrapping generics, arrays, pointers, and tuples)
    ///     for forbidden reflection metadata types, <see langword="dynamic" />, or reflection JSON types.
    /// </summary>
    /// <param name="type">The root declared type symbol.</param>
    /// <param name="policy">Active file-level reflection gate options.</param>
    /// <param name="apiDisplay">Receives a readable type label when forbidden.</param>
    /// <param name="guidance">Receives remediation guidance when forbidden.</param>
    /// <returns><see langword="true" /> when any component of <paramref name="type" /> is forbidden.</returns>
    public bool TryClassifyForbiddenDeclaredType(
        ITypeSymbol? type,
        ReflectionPolicy policy,
        out string apiDisplay,
        out string guidance)
    {
        if (type is null)
        {
            apiDisplay = string.Empty;
            guidance = string.Empty;
            return false;
        }

        var visited = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        return TryClassifyForbiddenDeclaredTypeCore(type, policy, visited, out apiDisplay, out guidance);
    }

    private bool TryClassifyAssemblyMethod(
        INamedTypeSymbol containingType,
        string methodName,
        ReflectionPolicy policy,
        out string apiDisplay,
        out string guidance)
    {
        if (!SymbolAnalysisHelper.DerivesFromOrImplements(containingType, ReflectionAssembly))
        {
            apiDisplay = string.Empty;
            guidance = string.Empty;
            return false;
        }

        if (AssemblyEmbeddedResourceMethods.Contains(methodName))
        {
            if (policy.AllowEmbeddedResources)
            {
                apiDisplay = string.Empty;
                guidance = string.Empty;
                return false;
            }

            apiDisplay = FormatMember(containingType, methodName);
            guidance = EmbeddedResourceAlternative;
            return true;
        }

        if (ForbiddenAssemblyMethods.Contains(methodName))
        {
            apiDisplay = FormatMember(containingType, methodName);
            guidance = StandardAlternative;
            return true;
        }

        apiDisplay = string.Empty;
        guidance = string.Empty;
        return false;
    }

    private bool TryClassifyTypeOrReflectionMethod(
        INamedTypeSymbol containingType,
        IMethodSymbol method,
        out string apiDisplay,
        out string guidance)
    {
        if (IsSystemTypeOrTypeInfo(containingType))
        {
            var isStaticTypeLookup = method.IsStatic
                                     && string.Equals(method.Name, "GetType", StringComparison.Ordinal);
            if (isStaticTypeLookup || ForbiddenTypeMethods.Contains(method.Name))
            {
                apiDisplay = FormatMember(containingType, method.Name);
                guidance = StandardAlternative;
                return true;
            }

            if (SymbolEqualityComparer.Default.Equals(containingType.OriginalDefinition, ReflectionTypeInfo))
            {
                apiDisplay = FormatMember(containingType, method.Name);
                guidance = StandardAlternative;
                return true;
            }

            apiDisplay = string.Empty;
            guidance = string.Empty;
            return false;
        }

        if (SymbolEqualityComparer.Default.Equals(containingType.OriginalDefinition, SystemAttribute)
            && ForbiddenAttributeMethods.Contains(method.Name))
        {
            apiDisplay = FormatMember(containingType, method.Name);
            guidance = StandardAlternative;
            return true;
        }

        if (IsReflectionHelperOrMetadataType(containingType))
        {
            apiDisplay = FormatMember(containingType, method.Name);
            guidance = StandardAlternative;
            return true;
        }

        apiDisplay = string.Empty;
        guidance = string.Empty;
        return false;
    }

    private bool TryClassifyDynamicRuntimeMethod(
        INamedTypeSymbol containingType,
        string methodName,
        out string apiDisplay,
        out string guidance)
    {
        if (SymbolEqualityComparer.Default.Equals(containingType.OriginalDefinition, SystemActivator)
            && ForbiddenActivatorMethods.Contains(methodName))
        {
            apiDisplay = FormatMember(containingType, methodName);
            guidance = StandardAlternative;
            return true;
        }

        if ((SymbolEqualityComparer.Default.Equals(containingType.OriginalDefinition, RuntimeHelpers)
             || SymbolEqualityComparer.Default.Equals(containingType.OriginalDefinition, FormatterServices))
            && ForbiddenUninitializedMethods.Contains(methodName))
        {
            apiDisplay = FormatMember(containingType, methodName);
            guidance = StandardAlternative;
            return true;
        }

        if (SymbolAnalysisHelper.DerivesFromOrImplements(containingType, SystemDelegate)
            && ForbiddenDelegateMethods.Contains(methodName))
        {
            apiDisplay = FormatMember(containingType, methodName);
            guidance = StandardAlternative;
            return true;
        }

        if (SymbolAnalysisHelper.DerivesFromOrImplements(containingType, LambdaExpression)
            && ForbiddenExpressionMethods.Contains(methodName))
        {
            apiDisplay = FormatMember(containingType, methodName);
            guidance = EmitAlternative;
            return true;
        }

        apiDisplay = string.Empty;
        guidance = string.Empty;
        return false;
    }

    private bool TryClassifyReflectionJsonMethod(
        INamedTypeSymbol containingType,
        IMethodSymbol method,
        out string apiDisplay,
        out string guidance)
    {
        if (!SymbolEqualityComparer.Default.Equals(containingType.OriginalDefinition, JsonSerializer)
            || !JsonSerializerReflectionMethods.Contains(method.Name))
        {
            apiDisplay = string.Empty;
            guidance = string.Empty;
            return false;
        }

        foreach (var parameter in method.Parameters)
        {
            if (IsSourceGeneratedJsonParameterType(parameter.Type))
            {
                apiDisplay = string.Empty;
                guidance = string.Empty;
                return false;
            }
        }

        apiDisplay = FormatMember(containingType, method.Name);
        guidance = JsonAlternative;
        return true;
    }

    private bool TryClassifyForbiddenDeclaredTypeCore(
        ITypeSymbol type,
        ReflectionPolicy policy,
        HashSet<ITypeSymbol> visited,
        out string apiDisplay,
        out string guidance)
    {
        if (!visited.Add(type))
        {
            apiDisplay = string.Empty;
            guidance = string.Empty;
            return false;
        }

        if (policy.ForbidDynamic && type.TypeKind == TypeKind.Dynamic)
        {
            apiDisplay = "dynamic";
            guidance = StandardAlternative;
            return true;
        }

        if (TryClassifySingleDeclaredType(type, policy, out apiDisplay, out guidance))
        {
            return true;
        }

        if (type is INamedTypeSymbol namedType)
        {
            foreach (var typeArg in namedType.TypeArguments)
            {
                if (TryClassifyForbiddenDeclaredTypeCore(typeArg, policy, visited, out apiDisplay, out guidance))
                {
                    return true;
                }
            }
        }
        else if (type is IArrayTypeSymbol arrayType)
        {
            return TryClassifyForbiddenDeclaredTypeCore(arrayType.ElementType, policy, visited, out apiDisplay, out guidance);
        }
        else if (type is IPointerTypeSymbol pointerType)
        {
            return TryClassifyForbiddenDeclaredTypeCore(pointerType.PointedAtType, policy, visited, out apiDisplay, out guidance);
        }

        apiDisplay = string.Empty;
        guidance = string.Empty;
        return false;
    }

    private bool TryClassifySingleDeclaredType(
        ITypeSymbol type,
        ReflectionPolicy policy,
        out string apiDisplay,
        out string guidance)
    {
        if (IsInReflectionEmitNamespace(type))
        {
            apiDisplay = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            guidance = EmitAlternative;
            return true;
        }

        if (!policy.AllowEmbeddedResources
            && SymbolAnalysisHelper.DerivesFromOrImplements(type, ReflectionAssembly))
        {
            apiDisplay = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            guidance = EmbeddedResourceAlternative;
            return true;
        }

        if (IsForbiddenReflectionMetadataType(type))
        {
            apiDisplay = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            guidance = StandardAlternative;
            return true;
        }

        if (policy.ForbidReflectionJson && IsForbiddenReflectionJsonType(type))
        {
            apiDisplay = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            guidance = JsonAlternative;
            return true;
        }

        apiDisplay = string.Empty;
        guidance = string.Empty;
        return false;
    }

    private bool IsSystemTypeOrTypeInfo(ITypeSymbol type)
    {
        return SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, SystemType)
               || SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, ReflectionTypeInfo);
    }

    private bool IsReflectionHelperOrMetadataType(ITypeSymbol type)
    {
        return IsForbiddenReflectionMetadataType(type)
               || SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, ReflectionCustomAttributeExtensions)
               || SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, ReflectionRuntimeExtensions)
               || SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, ReflectionIntrospectionExtensions);
    }

    private bool IsForbiddenReflectionMetadataType(ITypeSymbol type)
    {
        if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, SystemType))
        {
            return false;
        }

        return SymbolAnalysisHelper.DerivesFromOrImplements(type, ReflectionMemberInfo)
               || SymbolAnalysisHelper.DerivesFromOrImplements(type, ReflectionParameterInfo)
               || SymbolAnalysisHelper.DerivesFromOrImplements(type, ReflectionCustomAttributeData)
               || SymbolAnalysisHelper.DerivesFromOrImplements(type, ReflectionModule)
               || SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, ReflectionBindingFlags);
    }

    private bool IsForbiddenReflectionJsonType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol namedType)
        {
            return false;
        }

        if (JsonStringEnumConverterNonGeneric is not null
            && namedType.Arity == 0
            && SymbolEqualityComparer.Default.Equals(namedType, JsonStringEnumConverterNonGeneric))
        {
            return true;
        }

        return DefaultJsonTypeInfoResolver is not null
               && SymbolAnalysisHelper.DerivesFromOrImplements(namedType, DefaultJsonTypeInfoResolver);
    }

    private bool IsSourceGeneratedJsonParameterType(ITypeSymbol type)
    {
        return SymbolAnalysisHelper.DerivesFromOrImplements(type, JsonTypeInfo)
               || SymbolAnalysisHelper.DerivesFromOrImplements(type, JsonTypeInfoGeneric)
               || SymbolAnalysisHelper.DerivesFromOrImplements(type, JsonSerializerContext);
    }

    private static bool IsInReflectionEmitNamespace(ITypeSymbol type)
    {
        var ns = SymbolAnalysisHelper.GetFullNamespace(type.ContainingNamespace);
        return string.Equals(ns, ReflectionEmitNamespace, StringComparison.Ordinal)
               || ns.StartsWith(ReflectionEmitPrefix, StringComparison.Ordinal);
    }

    private static string FormatMember(INamedTypeSymbol containingType, string memberName)
    {
        return string.Concat(containingType.Name, ".", memberName);
    }
}
