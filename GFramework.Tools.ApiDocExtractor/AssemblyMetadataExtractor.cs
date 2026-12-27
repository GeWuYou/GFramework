// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Extracts public and protected API metadata directly from compiled PE assemblies using
///     <see cref="PEReader" /> and <see cref="MetadataReader" /> without loading assemblies into the CLR.
/// </summary>
public static class AssemblyMetadataExtractor
{
    /// <summary>
    ///     Extracts visible type and member metadata from a single compiled assembly file.
    /// </summary>
    /// <param name="dllPath">Path to the compiled <c>.dll</c> assembly.</param>
    /// <returns>Extracted assembly metadata containing deterministically sorted types and members.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="dllPath" /> is null or whitespace.</exception>
    /// <exception cref="FileNotFoundException">Thrown when the assembly file does not exist.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the file does not contain CLR metadata.</exception>
    public static AssemblyApiMetadata Extract(string dllPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dllPath);

        var fullPath = Path.GetFullPath(dllPath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"Assembly file not found: {fullPath}", fullPath);
        }

        using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var peReader = new PEReader(stream);
        if (!peReader.HasMetadata)
        {
            throw new InvalidOperationException($"PE file does not contain CLR metadata: {fullPath}");
        }

        var reader = peReader.GetMetadataReader();
        var assemblyName = reader.IsAssembly
            ? reader.GetString(reader.GetAssemblyDefinition().Name)
            : Path.GetFileNameWithoutExtension(fullPath);

        var provider = new SignatureTypeProvider();
        var moduleNullableContext = NullableMetadataReader.ReadModuleNullableContext(reader);
        var types = new List<TypeApiMetadata>();

        foreach (var typeHandle in reader.TypeDefinitions)
        {
            if (IsTypeVisible(reader, typeHandle))
            {
                types.Add(ExtractType(reader, typeHandle, provider, moduleNullableContext));
            }
        }

        types.Sort(MemberVisibilityFilter.CompareTypes);
        return new AssemblyApiMetadata(assemblyName, fullPath, types);
    }

    /// <summary>
    ///     Extracts metadata for one or more assemblies and bundles them into a report preserving input order.
    /// </summary>
    /// <param name="dllPaths">Ordered list of assembly file paths to inspect.</param>
    /// <returns>Aggregated API metadata report.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dllPaths" /> is null.</exception>
    public static ApiMetadataReport ExtractReport(IReadOnlyList<string> dllPaths)
    {
        ArgumentNullException.ThrowIfNull(dllPaths);

        var assemblies = new List<AssemblyApiMetadata>(dllPaths.Count);
        foreach (var dllPath in dllPaths)
        {
            assemblies.Add(Extract(dllPath));
        }

        return new ApiMetadataReport(assemblies);
    }

    /// <summary>
    ///     Determines whether a type definition is externally visible (public, or nested public/protected on an unsealed visible owner).
    /// </summary>
    private static bool IsTypeVisible(MetadataReader reader, TypeDefinitionHandle typeHandle)
    {
        var typeDef = reader.GetTypeDefinition(typeHandle);
        var rawName = reader.GetString(typeDef.Name);
        if (string.Equals(rawName, "<Module>", StringComparison.Ordinal)
            || rawName.Contains('<', StringComparison.Ordinal)
            || MetadataAttributeHelper.HasCompilerGeneratedAttribute(reader, typeDef.GetCustomAttributes()))
        {
            return false;
        }

        var visibility = typeDef.Attributes & TypeAttributes.VisibilityMask;
        if (!typeDef.IsNested)
        {
            return visibility == TypeAttributes.Public;
        }

        if (visibility is not (TypeAttributes.NestedPublic or TypeAttributes.NestedFamily or TypeAttributes.NestedFamORAssem))
        {
            return false;
        }

        var declaringHandle = typeDef.GetDeclaringType();
        if (declaringHandle.IsNil)
        {
            return false;
        }

        var declaringDef = reader.GetTypeDefinition(declaringHandle);
        if (visibility is TypeAttributes.NestedFamily or TypeAttributes.NestedFamORAssem
            && declaringDef.Attributes.HasFlag(TypeAttributes.Sealed))
        {
            return false;
        }

        return IsTypeVisible(reader, declaringHandle);
    }

    /// <summary>
    ///     Extracts full type metadata including declaration header, generic parameters, and visible members.
    /// </summary>
    private static TypeApiMetadata ExtractType(
        MetadataReader reader,
        TypeDefinitionHandle typeHandle,
        SignatureTypeProvider provider,
        byte moduleNullableContext)
    {
        var typeDef = reader.GetTypeDefinition(typeHandle);
        var chain = MetadataAttributeHelper.GetTypeDefinitionChain(reader, typeHandle);
        var (ns, docIdBody, _, _) = MetadataAttributeHelper.GetTypeDefinitionNames(reader, typeHandle);
        var (typeParams, typeParamIsValueTypes) = MetadataAttributeHelper.GetGenericParameters(
            reader,
            typeDef.GetGenericParameters());
        var typeNullableContext = NullableMetadataReader.ReadTypeNullableContext(reader, chain, moduleNullableContext);
        var displayName = BuildDisplayName(reader, chain, typeParams);
        var kind = ClassifyTypeKind(reader, typeDef, docIdBody);
        var accessibility = ResolveTypeAccessibility(typeDef.Attributes);
        var declaration = string.Equals(kind, "delegate", StringComparison.Ordinal)
            ? BuildDelegateDeclaration(
                reader,
                typeDef,
                accessibility,
                displayName,
                typeParams,
                typeParamIsValueTypes,
                typeNullableContext,
                provider)
            : $"{accessibility} {kind} {displayName}";
        var simpleTypeName = MetadataAttributeHelper.StripGenericArity(reader.GetString(typeDef.Name));
        var members = MemberMetadataExtractor.ExtractMembers(
            reader,
            typeDef,
            docIdBody,
            simpleTypeName,
            kind,
            typeParams,
            typeParamIsValueTypes,
            typeNullableContext,
            provider);

        return new TypeApiMetadata(
            $"T:{docIdBody}",
            ns,
            displayName,
            typeParams,
            kind,
            declaration,
            members);
    }

    /// <summary>
    ///     Builds a complete C# <see langword="delegate" /> declaration by decoding the delegate's <c>Invoke</c> method signature.
    /// </summary>
    private static string BuildDelegateDeclaration(
        MetadataReader reader,
        TypeDefinition typeDef,
        string accessibility,
        string displayName,
        IReadOnlyList<string> typeParams,
        IReadOnlyList<bool> typeParamIsValueTypes,
        byte typeNullableContext,
        SignatureTypeProvider provider)
    {
        foreach (var methodHandle in typeDef.GetMethods())
        {
            var methodDef = reader.GetMethodDefinition(methodHandle);
            if (!reader.StringComparer.Equals(methodDef.Name, "Invoke"))
            {
                continue;
            }

            var genericContext = new GenericContext(typeParams, [], typeParamIsValueTypes, []);
            var invokeNullableContext = NullableMetadataReader.ReadMethodNullableContext(
                reader,
                methodDef,
                typeNullableContext);
            var signature = methodDef.DecodeSignature(provider, genericContext);
            var parameterMap = MemberSignatureFormatter.BuildParameterMap(reader, methodDef);
            var returnDisplay = MemberSignatureFormatter.FormatMethodReturnType(
                reader,
                signature.ReturnType,
                parameterMap,
                invokeNullableContext);
            var formattedParams = MemberSignatureFormatter.FormatParameterList(
                reader,
                signature.ParameterTypes,
                parameterMap,
                invokeNullableContext);
            return $"{accessibility} delegate {returnDisplay} {displayName}({formattedParams})";
        }

        return $"{accessibility} delegate {displayName}";
    }

    /// <summary>
    ///     Builds the nested display name (such as <c>Outer&lt;T1&gt;.Inner&lt;T2&gt;</c>) by slicing the
    ///     CLR generic parameter list across each enclosing type in the chain.
    /// </summary>
    private static string BuildDisplayName(
        MetadataReader reader,
        IReadOnlyList<TypeDefinitionHandle> chain,
        IReadOnlyList<string> allTypeParams)
    {
        var segments = new List<string>(chain.Count);
        var previousGenericCount = 0;

        foreach (var handle in chain)
        {
            var currentDef = reader.GetTypeDefinition(handle);
            var currentGenericCount = currentDef.GetGenericParameters().Count;
            var ownCount = Math.Max(0, currentGenericCount - previousGenericCount);
            var baseName = MetadataAttributeHelper.StripGenericArity(reader.GetString(currentDef.Name));

            if (ownCount > 0 && previousGenericCount + ownCount <= allTypeParams.Count)
            {
                var ownParams = new List<string>(ownCount);
                for (var i = 0; i < ownCount; i++)
                {
                    ownParams.Add(allTypeParams[previousGenericCount + i]);
                }

                segments.Add($"{baseName}<{string.Join(", ", ownParams)}>");
            }
            else
            {
                segments.Add(baseName);
            }

            previousGenericCount = currentGenericCount;
        }

        return string.Join('.', segments);
    }

    /// <summary>
    ///     Classifies a CLR type definition into its canonical C# type kind string.
    /// </summary>
    private static string ClassifyTypeKind(MetadataReader reader, TypeDefinition typeDef, string docIdBody)
    {
        var attrs = typeDef.Attributes;
        if (attrs.HasFlag(TypeAttributes.Interface))
        {
            return "interface";
        }

        var baseFullName = MetadataAttributeHelper.GetEntityTypeFullName(reader, typeDef.BaseType);
        if (string.Equals(baseFullName, "System.Enum", StringComparison.Ordinal))
        {
            return "enum";
        }

        if (string.Equals(baseFullName, "System.MulticastDelegate", StringComparison.Ordinal)
            || string.Equals(baseFullName, "System.Delegate", StringComparison.Ordinal))
        {
            return "delegate";
        }

        if (string.Equals(baseFullName, "System.ValueType", StringComparison.Ordinal)
            && !string.Equals(docIdBody, "System.Enum", StringComparison.Ordinal))
        {
            return ClassifyStructKind(reader, typeDef);
        }

        var isAbstract = attrs.HasFlag(TypeAttributes.Abstract);
        var isSealed = attrs.HasFlag(TypeAttributes.Sealed);
        return (isAbstract, isSealed) switch
        {
            (true, true) => "static class",
            (true, false) => "abstract class",
            (false, true) => "sealed class",
            (false, false) => "class",
        };
    }

    /// <summary>
    ///     Distinguishes <c>readonly ref struct</c>, <c>ref struct</c>, <c>readonly struct</c>, and <see langword="struct"/>.
    /// </summary>
    private static string ClassifyStructKind(MetadataReader reader, TypeDefinition typeDef)
    {
        var customAttrs = typeDef.GetCustomAttributes();
        var isByRefLike = MetadataAttributeHelper.HasAttribute(
            reader,
            customAttrs,
            "System.Runtime.CompilerServices",
            "IsByRefLikeAttribute");
        var isReadOnly = MetadataAttributeHelper.HasAttribute(
            reader,
            customAttrs,
            "System.Runtime.CompilerServices",
            "IsReadOnlyAttribute");

        return (isReadOnly, isByRefLike) switch
        {
            (true, true) => "readonly ref struct",
            (false, true) => "ref struct",
            (true, false) => "readonly struct",
            (false, false) => "struct",
        };
    }

    /// <summary>
    ///     Resolves the C# accessibility prefix (<see langword="public" /> or <see langword="protected" />) for a visible type.
    /// </summary>
    private static string ResolveTypeAccessibility(TypeAttributes attributes)
    {
        var visibility = attributes & TypeAttributes.VisibilityMask;
        return visibility is TypeAttributes.NestedFamily or TypeAttributes.NestedFamORAssem
            ? "protected"
            : "public";
    }
}
