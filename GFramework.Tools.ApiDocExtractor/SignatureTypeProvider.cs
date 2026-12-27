// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Reflection.Metadata;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Decodes ECMA-335 signature blobs into dual C# display names, recursive nullable type trees,
///     and canonical XML documentation IDs without loading referenced assemblies into the runtime.
/// </summary>
internal sealed class SignatureTypeProvider : ISignatureTypeProvider<DecodedTypeInfo, GenericContext>
{
    private const string IsExternalInitDocId = "System.Runtime.CompilerServices.IsExternalInit";
    private const string NullableGenericDocId = "System.Nullable`1";

    /// <inheritdoc />
    public DecodedTypeInfo GetPrimitiveType(PrimitiveTypeCode typeCode)
    {
        return typeCode switch
        {
            PrimitiveTypeCode.Void => CreatePrimitive("void", "System.Void", "Void"),
            PrimitiveTypeCode.Boolean => CreatePrimitive("bool", "System.Boolean", "Boolean"),
            PrimitiveTypeCode.Char => CreatePrimitive("char", "System.Char", "Char"),
            PrimitiveTypeCode.SByte => CreatePrimitive("sbyte", "System.SByte", "SByte"),
            PrimitiveTypeCode.Byte => CreatePrimitive("byte", "System.Byte", "Byte"),
            PrimitiveTypeCode.Int16 => CreatePrimitive("short", "System.Int16", "Int16"),
            PrimitiveTypeCode.UInt16 => CreatePrimitive("ushort", "System.UInt16", "UInt16"),
            PrimitiveTypeCode.Int32 => CreatePrimitive("int", "System.Int32", "Int32"),
            PrimitiveTypeCode.UInt32 => CreatePrimitive("uint", "System.UInt32", "UInt32"),
            PrimitiveTypeCode.Int64 => CreatePrimitive("long", "System.Int64", "Int64"),
            PrimitiveTypeCode.UInt64 => CreatePrimitive("ulong", "System.UInt64", "UInt64"),
            PrimitiveTypeCode.Single => CreatePrimitive("float", "System.Single", "Single"),
            PrimitiveTypeCode.Double => CreatePrimitive("double", "System.Double", "Double"),
            PrimitiveTypeCode.String => CreatePrimitive("string", "System.String", "String", isReferenceType: true),
            PrimitiveTypeCode.IntPtr => CreatePrimitive("nint", "System.IntPtr", "IntPtr"),
            PrimitiveTypeCode.UIntPtr => CreatePrimitive("nuint", "System.UIntPtr", "UIntPtr"),
            PrimitiveTypeCode.Object => CreatePrimitive("object", "System.Object", "Object", isReferenceType: true),
            PrimitiveTypeCode.TypedReference => CreatePrimitive("TypedReference", "System.TypedReference", "TypedReference"),
            _ => CreatePrimitive(typeCode.ToString(), typeCode.ToString(), typeCode.ToString()),
        };
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
    {
        var (_, docIdBody, rawTypePath, strippedTypePath) = MetadataAttributeHelper.GetTypeDefinitionNames(reader, handle);
        var displayName = MetadataNameTables.TryGetBuiltinAlias(docIdBody, out var alias)
            ? alias
            : strippedTypePath;
        var isValueType = rawTypeKind == (byte)SignatureTypeKind.ValueType;
        var node = NullableTypeNode.CreateNamedType(displayName, rawTypePath, isValueType);
        return new DecodedTypeInfo(displayName, docIdBody, rawTypePath, node);
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var (_, docIdBody, rawTypePath, strippedTypePath) = MetadataAttributeHelper.GetTypeReferenceNames(reader, handle);
        var displayName = MetadataNameTables.TryGetBuiltinAlias(docIdBody, out var alias)
            ? alias
            : strippedTypePath;
        var isValueType = rawTypeKind == (byte)SignatureTypeKind.ValueType;
        var node = NullableTypeNode.CreateNamedType(displayName, rawTypePath, isValueType);
        return new DecodedTypeInfo(displayName, docIdBody, rawTypePath, node);
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetSZArrayType(DecodedTypeInfo elementType)
    {
        var node = NullableTypeNode.CreateArray(GetOrFallbackNode(elementType), "[]");
        return new DecodedTypeInfo(
            $"{elementType.DisplayName}[]",
            $"{elementType.DocIdName}[]",
            $"{elementType.RawTypePath}[]",
            node);
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetArrayType(DecodedTypeInfo elementType, ArrayShape shape)
    {
        var rank = Math.Max(1, shape.Rank);
        var displaySuffix = rank == 1
            ? "[*]"
            : $"[{new string(',', rank - 1)}]";
        var docIdSuffix = MetadataNameTables.BuildMultiDimensionalDocIdSuffix(rank);
        var node = NullableTypeNode.CreateArray(GetOrFallbackNode(elementType), displaySuffix);
        return new DecodedTypeInfo(
            $"{elementType.DisplayName}{displaySuffix}",
            $"{elementType.DocIdName}{docIdSuffix}",
            $"{elementType.RawTypePath}{displaySuffix}",
            node);
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetByReferenceType(DecodedTypeInfo elementType)
    {
        return new DecodedTypeInfo(
            elementType.DisplayName,
            $"{elementType.DocIdName}@",
            elementType.RawTypePath,
            elementType.NullableNode,
            IsByRef: true,
            IsExternalInit: elementType.IsExternalInit);
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetPointerType(DecodedTypeInfo elementType)
    {
        var displayName = $"{elementType.DisplayName}*";
        return new DecodedTypeInfo(
            displayName,
            $"{elementType.DocIdName}*",
            $"{elementType.RawTypePath}*",
            NullableTypeNode.CreatePointer(displayName));
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetPinnedType(DecodedTypeInfo elementType)
    {
        return elementType;
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetModifiedType(DecodedTypeInfo modifier, DecodedTypeInfo unmodifiedType, bool isRequired)
    {
        if (isRequired && string.Equals(modifier.DocIdName, IsExternalInitDocId, StringComparison.Ordinal))
        {
            return unmodifiedType with
            {
                IsExternalInit = true,
            };
        }

        return unmodifiedType;
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetGenericInstantiation(
        DecodedTypeInfo genericType,
        ImmutableArray<DecodedTypeInfo> typeArguments)
    {
        if (string.Equals(genericType.DocIdName, NullableGenericDocId, StringComparison.Ordinal)
            && typeArguments.Length == 1)
        {
            var inner = typeArguments[0];
            return new DecodedTypeInfo(
                $"{inner.DisplayName}?",
                $"System.Nullable{{{inner.DocIdName}}}",
                genericType.RawTypePath,
                NullableTypeNode.CreateNullableValueType(GetOrFallbackNode(inner)));
        }

        var displayArgs = new List<string>(typeArguments.Length);
        var docArgs = new List<string>(typeArguments.Length);
        var argNodes = ImmutableArray.CreateBuilder<NullableTypeNode>(typeArguments.Length);
        foreach (var argument in typeArguments)
        {
            displayArgs.Add(argument.DisplayName);
            docArgs.Add(argument.DocIdName);
            argNodes.Add(GetOrFallbackNode(argument));
        }

        var displayName = MetadataNameTables.FormatInstantiatedPath(genericType.RawTypePath, displayArgs, isDocId: false);
        var docIdName = MetadataNameTables.FormatInstantiatedPath(genericType.DocIdName, docArgs, isDocId: true);
        var isValueType = genericType.NullableNode?.IsValueType ?? false;
        var node = NullableTypeNode.CreateGenericInstantiation(genericType.RawTypePath, isValueType, argNodes.MoveToImmutable());
        return new DecodedTypeInfo(displayName, docIdName, displayName, node);
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetGenericTypeParameter(GenericContext genericContext, int index)
    {
        var displayName = ResolveGenericParameterName(genericContext.TypeParameters, index, "T");
        var isValueType = ResolveGenericParameterIsValueType(genericContext.TypeParameterIsValueType, index);
        var docIdName = string.Create(CultureInfo.InvariantCulture, $"`{index}");
        return new DecodedTypeInfo(
            displayName,
            docIdName,
            displayName,
            NullableTypeNode.CreateGenericParameter(displayName, isValueType));
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetGenericMethodParameter(GenericContext genericContext, int index)
    {
        var displayName = ResolveGenericParameterName(genericContext.MethodParameters, index, "TMethod");
        var isValueType = ResolveGenericParameterIsValueType(genericContext.MethodParameterIsValueType, index);
        var docIdName = string.Create(CultureInfo.InvariantCulture, $"``{index}");
        return new DecodedTypeInfo(
            displayName,
            docIdName,
            displayName,
            NullableTypeNode.CreateGenericParameter(displayName, isValueType));
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetTypeFromSpecification(
        MetadataReader reader,
        GenericContext genericContext,
        TypeSpecificationHandle handle,
        byte rawTypeKind)
    {
        return reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetFunctionPointerType(MethodSignature<DecodedTypeInfo> signature)
    {
        var displayArgs = new List<string>(signature.ParameterTypes.Length + 1);
        var docArgs = new List<string>(signature.ParameterTypes.Length + 1);
        var paramNodes = ImmutableArray.CreateBuilder<NullableTypeNode>(signature.ParameterTypes.Length);

        foreach (var parameterType in signature.ParameterTypes)
        {
            displayArgs.Add(parameterType.DisplayName);
            docArgs.Add(parameterType.DocIdName);
            paramNodes.Add(GetOrFallbackNode(parameterType));
        }

        displayArgs.Add(signature.ReturnType.DisplayName);
        docArgs.Add(signature.ReturnType.DocIdName);

        var displayName = $"delegate*<{string.Join(", ", displayArgs)}>";
        var docIdName = $"delegate*{{{string.Join(',', docArgs)}}}";
        var node = NullableTypeNode.CreateFunctionPointer(
            GetOrFallbackNode(signature.ReturnType),
            paramNodes.MoveToImmutable());
        return new DecodedTypeInfo(displayName, docIdName, displayName, node);
    }

    /// <summary>
    ///     Resolves an entity handle (<see cref="TypeDefinitionHandle" />, <see cref="TypeReferenceHandle" />,
    ///     or <see cref="TypeSpecificationHandle" />) into a decoded type representation.
    /// </summary>
    /// <param name="reader">Metadata reader owning the handle.</param>
    /// <param name="handle">Target type handle.</param>
    /// <param name="genericContext">Active generic parameter context.</param>
    /// <returns>Decoded type information for the handle.</returns>
    public DecodedTypeInfo DecodeEntityHandle(
        MetadataReader reader,
        EntityHandle handle,
        GenericContext genericContext)
    {
        return handle.Kind switch
        {
            HandleKind.TypeDefinition => GetTypeFromDefinition(reader, (TypeDefinitionHandle)handle, 0),
            HandleKind.TypeReference => GetTypeFromReference(reader, (TypeReferenceHandle)handle, 0),
            HandleKind.TypeSpecification => GetTypeFromSpecification(reader, genericContext, (TypeSpecificationHandle)handle, 0),
            _ => CreatePrimitive("object", "System.Object", "Object", isReferenceType: true),
        };
    }

    /// <summary>
    ///     Formats a dotted generic C# display path by binding each segment's <c>`N</c> arity slice to pre-formatted argument strings.
    /// </summary>
    /// <param name="dottedPath">Raw CLR path with <c>`N</c> arity markers on generic segments.</param>
    /// <param name="formattedArguments">Ordered pre-formatted generic type argument display strings.</param>
    /// <returns>Instantiated C# display path string.</returns>
    public static string FormatInstantiatedDisplayPath(string dottedPath, IReadOnlyList<string> formattedArguments)
    {
        return MetadataNameTables.FormatInstantiatedPath(dottedPath, formattedArguments, isDocId: false);
    }

    /// <summary>
    ///     Creates a primitive <see cref="DecodedTypeInfo" /> paired with its <see cref="NullableTypeNode" />.
    /// </summary>
    private static DecodedTypeInfo CreatePrimitive(
        string displayName,
        string docIdName,
        string rawTypePath,
        bool isReferenceType = false)
    {
        return new DecodedTypeInfo(
            displayName,
            docIdName,
            rawTypePath,
            NullableTypeNode.CreatePrimitive(displayName, isReferenceType));
    }

    /// <summary>
    ///     Returns an existing <see cref="NullableTypeNode" /> or synthesizes a named-type fallback node.
    /// </summary>
    private static NullableTypeNode GetOrFallbackNode(DecodedTypeInfo typeInfo)
    {
        return typeInfo.NullableNode
            ?? NullableTypeNode.CreateNamedType(typeInfo.DisplayName, typeInfo.RawTypePath, isValueType: false);
    }

    /// <summary>
    ///     Resolves a positional generic parameter name with a deterministic fallback when metadata omits a name.
    /// </summary>
    private static string ResolveGenericParameterName(IReadOnlyList<string> names, int index, string fallbackPrefix)
    {
        if (index >= 0 && index < names.Count && !string.IsNullOrEmpty(names[index]))
        {
            return names[index];
        }

        return index == 0
            ? fallbackPrefix
            : string.Create(CultureInfo.InvariantCulture, $"{fallbackPrefix}{index + 1}");
    }

    /// <summary>
    ///     Resolves whether a positional generic parameter carries a non-nullable value-type constraint.
    /// </summary>
    private static bool ResolveGenericParameterIsValueType(IReadOnlyList<bool> flags, int index)
    {
        return index >= 0 && index < flags.Count && flags[index];
    }
}
