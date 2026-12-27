// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Reflection.Metadata;
using System.Text;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Decodes ECMA-335 signature blobs into dual C# display names and canonical XML documentation IDs
///     without loading referenced assemblies into the runtime.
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
            PrimitiveTypeCode.Void => new DecodedTypeInfo("void", "System.Void", "Void"),
            PrimitiveTypeCode.Boolean => new DecodedTypeInfo("bool", "System.Boolean", "Boolean"),
            PrimitiveTypeCode.Char => new DecodedTypeInfo("char", "System.Char", "Char"),
            PrimitiveTypeCode.SByte => new DecodedTypeInfo("sbyte", "System.SByte", "SByte"),
            PrimitiveTypeCode.Byte => new DecodedTypeInfo("byte", "System.Byte", "Byte"),
            PrimitiveTypeCode.Int16 => new DecodedTypeInfo("short", "System.Int16", "Int16"),
            PrimitiveTypeCode.UInt16 => new DecodedTypeInfo("ushort", "System.UInt16", "UInt16"),
            PrimitiveTypeCode.Int32 => new DecodedTypeInfo("int", "System.Int32", "Int32"),
            PrimitiveTypeCode.UInt32 => new DecodedTypeInfo("uint", "System.UInt32", "UInt32"),
            PrimitiveTypeCode.Int64 => new DecodedTypeInfo("long", "System.Int64", "Int64"),
            PrimitiveTypeCode.UInt64 => new DecodedTypeInfo("ulong", "System.UInt64", "UInt64"),
            PrimitiveTypeCode.Single => new DecodedTypeInfo("float", "System.Single", "Single"),
            PrimitiveTypeCode.Double => new DecodedTypeInfo("double", "System.Double", "Double"),
            PrimitiveTypeCode.String => new DecodedTypeInfo("string", "System.String", "String"),
            PrimitiveTypeCode.IntPtr => new DecodedTypeInfo("nint", "System.IntPtr", "IntPtr"),
            PrimitiveTypeCode.UIntPtr => new DecodedTypeInfo("nuint", "System.UIntPtr", "UIntPtr"),
            PrimitiveTypeCode.Object => new DecodedTypeInfo("object", "System.Object", "Object"),
            PrimitiveTypeCode.TypedReference => new DecodedTypeInfo("TypedReference", "System.TypedReference", "TypedReference"),
            _ => new DecodedTypeInfo(typeCode.ToString(), typeCode.ToString(), typeCode.ToString()),
        };
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
    {
        var (_, docIdBody, rawTypePath, strippedTypePath) = MetadataAttributeHelper.GetTypeDefinitionNames(reader, handle);
        var displayName = MetadataNameTables.TryGetBuiltinAlias(docIdBody, out var alias)
            ? alias
            : strippedTypePath;
        return new DecodedTypeInfo(displayName, docIdBody, rawTypePath);
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var (_, docIdBody, rawTypePath, strippedTypePath) = MetadataAttributeHelper.GetTypeReferenceNames(reader, handle);
        var displayName = MetadataNameTables.TryGetBuiltinAlias(docIdBody, out var alias)
            ? alias
            : strippedTypePath;
        return new DecodedTypeInfo(displayName, docIdBody, rawTypePath);
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetSZArrayType(DecodedTypeInfo elementType)
    {
        return new DecodedTypeInfo(
            $"{elementType.DisplayName}[]",
            $"{elementType.DocIdName}[]",
            $"{elementType.RawTypePath}[]");
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetArrayType(DecodedTypeInfo elementType, ArrayShape shape)
    {
        var rank = Math.Max(1, shape.Rank);
        var displaySuffix = rank == 1
            ? "[*]"
            : $"[{new string(',', rank - 1)}]";
        var docIdSuffix = BuildMultiDimensionalDocIdSuffix(rank);
        return new DecodedTypeInfo(
            $"{elementType.DisplayName}{displaySuffix}",
            $"{elementType.DocIdName}{docIdSuffix}",
            $"{elementType.RawTypePath}{displaySuffix}");
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetByReferenceType(DecodedTypeInfo elementType)
    {
        return new DecodedTypeInfo(
            elementType.DisplayName,
            $"{elementType.DocIdName}@",
            elementType.RawTypePath,
            IsByRef: true,
            IsExternalInit: elementType.IsExternalInit);
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetPointerType(DecodedTypeInfo elementType)
    {
        return new DecodedTypeInfo(
            $"{elementType.DisplayName}*",
            $"{elementType.DocIdName}*",
            $"{elementType.RawTypePath}*");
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
                genericType.RawTypePath);
        }

        var displayName = FormatInstantiatedPath(genericType.RawTypePath, typeArguments, isDocId: false);
        var docIdName = FormatInstantiatedPath(genericType.DocIdName, typeArguments, isDocId: true);
        return new DecodedTypeInfo(displayName, docIdName, displayName);
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetGenericTypeParameter(GenericContext genericContext, int index)
    {
        var displayName = ResolveGenericParameterName(genericContext.TypeParameters, index, "T");
        var docIdName = string.Create(CultureInfo.InvariantCulture, $"`{index}");
        return new DecodedTypeInfo(displayName, docIdName, displayName);
    }

    /// <inheritdoc />
    public DecodedTypeInfo GetGenericMethodParameter(GenericContext genericContext, int index)
    {
        var displayName = ResolveGenericParameterName(genericContext.MethodParameters, index, "TMethod");
        var docIdName = string.Create(CultureInfo.InvariantCulture, $"``{index}");
        return new DecodedTypeInfo(displayName, docIdName, displayName);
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

        foreach (var parameterType in signature.ParameterTypes)
        {
            displayArgs.Add(parameterType.DisplayName);
            docArgs.Add(parameterType.DocIdName);
        }

        displayArgs.Add(signature.ReturnType.DisplayName);
        docArgs.Add(signature.ReturnType.DocIdName);

        var displayName = $"delegate*<{string.Join(", ", displayArgs)}>";
        var docIdName = $"delegate*{{{string.Join(',', docArgs)}}}";
        return new DecodedTypeInfo(displayName, docIdName, displayName);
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
            _ => new DecodedTypeInfo("object", "System.Object", "Object"),
        };
    }

    /// <summary>
    ///     Formats a dotted type path by binding each segment's <c>`N</c> arity slice to the corresponding generic arguments.
    /// </summary>
    /// <param name="dottedPath">Raw CLR path with <c>`N</c> arity markers on generic segments.</param>
    /// <param name="typeArguments">Ordered generic type arguments for the entire nested chain.</param>
    /// <param name="isDocId"><see langword="true" /> to emit XML doc ID braces; <see langword="false" /> for C# angle brackets.</param>
    /// <returns>Instantiated type path string.</returns>
    private static string FormatInstantiatedPath(
        string dottedPath,
        ImmutableArray<DecodedTypeInfo> typeArguments,
        bool isDocId)
    {
        var segments = dottedPath.Split('.');
        var formattedSegments = new List<string>(segments.Length);
        var argIndex = 0;

        foreach (var segment in segments)
        {
            if (MetadataAttributeHelper.TrySplitGenericArity(segment, out var baseName, out var arity)
                && argIndex + arity <= typeArguments.Length)
            {
                formattedSegments.Add(FormatSegmentWithArguments(baseName, typeArguments, argIndex, arity, isDocId));
                argIndex += arity;
            }
            else
            {
                formattedSegments.Add(isDocId ? segment : MetadataAttributeHelper.StripGenericArity(segment));
            }
        }

        if (argIndex < typeArguments.Length && formattedSegments.Count > 0)
        {
            var lastIndex = formattedSegments.Count - 1;
            var remaining = typeArguments.Length - argIndex;
            formattedSegments[lastIndex] = FormatSegmentWithArguments(
                formattedSegments[lastIndex],
                typeArguments,
                argIndex,
                remaining,
                isDocId);
        }

        return string.Join('.', formattedSegments);
    }

    /// <summary>
    ///     Appends a formatted slice of generic type arguments onto a single type name segment.
    /// </summary>
    /// <param name="baseName">Unqualified segment name without its <c>`N</c> suffix.</param>
    /// <param name="typeArguments">Complete generic type argument array.</param>
    /// <param name="startIndex">Start index into <paramref name="typeArguments" />.</param>
    /// <param name="count">Number of type arguments belonging to this segment.</param>
    /// <param name="isDocId"><see langword="true" /> for XML doc ID formatting; <see langword="false" /> for C# syntax.</param>
    /// <returns>Formatted generic segment.</returns>
    private static string FormatSegmentWithArguments(
        string baseName,
        ImmutableArray<DecodedTypeInfo> typeArguments,
        int startIndex,
        int count,
        bool isDocId)
    {
        var formattedArgs = new List<string>(count);
        for (var i = 0; i < count; i++)
        {
            var arg = typeArguments[startIndex + i];
            formattedArgs.Add(isDocId ? arg.DocIdName : arg.DisplayName);
        }

        return isDocId
            ? $"{baseName}{{{string.Join(',', formattedArgs)}}}"
            : $"{baseName}<{string.Join(", ", formattedArgs)}>";
    }

    /// <summary>
    ///     Builds the canonical Roslyn XML documentation suffix for a multi-dimensional array rank.
    /// </summary>
    /// <param name="rank">Array rank (1 or greater).</param>
    /// <returns>Suffix such as <c>[0:,0:]</c>.</returns>
    private static string BuildMultiDimensionalDocIdSuffix(int rank)
    {
        var builder = new StringBuilder();
        builder.Append('[');
        for (var i = 0; i < rank; i++)
        {
            if (i > 0)
            {
                builder.Append(',');
            }

            builder.Append("0:");
        }

        builder.Append(']');
        return builder.ToString();
    }

    /// <summary>
    ///     Resolves a positional generic parameter name with a deterministic fallback when metadata omits a name.
    /// </summary>
    /// <param name="names">Available generic parameter names in index order.</param>
    /// <param name="index">Zero-based generic parameter index.</param>
    /// <param name="fallbackPrefix">Fallback prefix (for example <c>T</c> or <c>TMethod</c>).</param>
    /// <returns>Resolved display name.</returns>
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
}
