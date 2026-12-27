// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using System.Reflection.Metadata;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Reads <c>NullableContextAttribute</c> and <c>NullableAttribute</c> metadata blobs and formats decoded C#
///     types with exact nullable reference annotations (<c>?</c>) in pre-order.
/// </summary>
internal static class NullableMetadataReader
{
    private const string CompilerServicesNamespace = "System.Runtime.CompilerServices";
    private const string NullableAttributeName = "NullableAttribute";
    private const string NullableContextAttributeName = "NullableContextAttribute";
    private const ushort CustomAttributeProlog = 0x0001;
    private const byte NullableFlagAnnotated = 2;

    /// <summary>
    ///     Reads the module-level <c>NullableContextAttribute</c> byte, returning <c>0</c> when absent.
    /// </summary>
    /// <param name="reader">Metadata reader owning the module definition.</param>
    /// <returns>Module nullable context byte (<c>0</c>, <c>1</c>, or <c>2</c>).</returns>
    public static byte ReadModuleNullableContext(MetadataReader reader)
    {
        var moduleAttributes = reader.GetModuleDefinition().GetCustomAttributes();
        return TryReadNullableContextAttribute(reader, moduleAttributes, out var flag) ? flag : (byte)0;
    }

    /// <summary>
    ///     Resolves the effective <c>NullableContextAttribute</c> byte for a type by searching its enclosing
    ///     type chain from innermost to outermost and falling back to the module context.
    /// </summary>
    /// <param name="reader">Metadata reader owning the type definitions.</param>
    /// <param name="typeChain">Enclosing type chain ordered from outermost to innermost.</param>
    /// <param name="moduleContext">Fallback module-level nullable context byte.</param>
    /// <returns>Effective type-scoped nullable context byte.</returns>
    public static byte ReadTypeNullableContext(
        MetadataReader reader,
        IReadOnlyList<TypeDefinitionHandle> typeChain,
        byte moduleContext)
    {
        for (var i = typeChain.Count - 1; i >= 0; i--)
        {
            var typeDef = reader.GetTypeDefinition(typeChain[i]);
            if (TryReadNullableContextAttribute(reader, typeDef.GetCustomAttributes(), out var flag))
            {
                return flag;
            }
        }

        return moduleContext;
    }

    /// <summary>
    ///     Resolves the effective <c>NullableContextAttribute</c> byte for a method, falling back to its declaring type context.
    /// </summary>
    /// <param name="reader">Metadata reader owning the method definition.</param>
    /// <param name="methodDef">Method definition to inspect.</param>
    /// <param name="enclosingTypeContext">Fallback enclosing type nullable context byte.</param>
    /// <returns>Effective method-scoped nullable context byte.</returns>
    public static byte ReadMethodNullableContext(
        MetadataReader reader,
        MethodDefinition methodDef,
        byte enclosingTypeContext)
    {
        return TryReadNullableContextAttribute(reader, methodDef.GetCustomAttributes(), out var flag)
            ? flag
            : enclosingTypeContext;
    }

    /// <summary>
    ///     Creates a <see cref="NullableAnnotationState" /> from an entity's custom attributes and enclosing nullable context.
    /// </summary>
    /// <param name="reader">Metadata reader owning the custom attributes.</param>
    /// <param name="attributes">Entity custom attribute collection.</param>
    /// <param name="contextFlag">Resolved enclosing <c>NullableContextAttribute</c> byte.</param>
    /// <returns>Initialized pre-order annotation consumption state.</returns>
    public static NullableAnnotationState CreateState(
        MetadataReader reader,
        CustomAttributeHandleCollection attributes,
        byte contextFlag)
    {
        return TryReadNullableAttribute(reader, attributes, out var uniformFlag, out var positionalFlags)
            ? new NullableAnnotationState(contextFlag, uniformFlag, positionalFlags)
            : CreateContextOnlyState(contextFlag);
    }

    /// <summary>
    ///     Creates a <see cref="NullableAnnotationState" /> backed solely by an enclosing <c>NullableContextAttribute</c> byte.
    /// </summary>
    /// <param name="contextFlag">Resolved enclosing <c>NullableContextAttribute</c> byte.</param>
    /// <returns>Context-only annotation consumption state.</returns>
    public static NullableAnnotationState CreateContextOnlyState(byte contextFlag)
    {
        return new NullableAnnotationState(contextFlag, uniformFlag: null, positionalFlags: null);
    }

    /// <summary>
    ///     Formats a decoded signature type into its C# display name with nullable reference annotations applied in pre-order.
    /// </summary>
    /// <param name="typeInfo">Decoded type information carrying its <see cref="NullableTypeNode" /> tree.</param>
    /// <param name="state">Pre-order nullable flag cursor.</param>
    /// <returns>C# display type name with preserved <c>?</c> annotations.</returns>
    public static string FormatNullableDisplay(DecodedTypeInfo typeInfo, NullableAnnotationState state)
    {
        return typeInfo.NullableNode is null
            ? typeInfo.DisplayName
            : FormatNode(typeInfo.NullableNode, state);
    }

    /// <summary>
    ///     Attempts to decode a <c>NullableContextAttribute(byte)</c> blob from a custom attribute collection.
    /// </summary>
    private static bool TryReadNullableContextAttribute(
        MetadataReader reader,
        CustomAttributeHandleCollection attributes,
        out byte flag)
    {
        flag = 0;
        if (!MetadataAttributeHelper.TryGetAttribute(
                reader,
                attributes,
                CompilerServicesNamespace,
                NullableContextAttributeName,
                out var attribute))
        {
            return false;
        }

        var blob = reader.GetBlobReader(attribute.Value);
        if (blob.Length < 3 || blob.ReadUInt16() != CustomAttributeProlog || blob.RemainingBytes < 1)
        {
            return false;
        }

        flag = blob.ReadByte();
        return true;
    }

    /// <summary>
    ///     Attempts to decode a <c>NullableAttribute(byte)</c> or <c>NullableAttribute(byte[])</c> blob.
    /// </summary>
    private static bool TryReadNullableAttribute(
        MetadataReader reader,
        CustomAttributeHandleCollection attributes,
        out byte? uniformFlag,
        out byte[]? positionalFlags)
    {
        uniformFlag = null;
        positionalFlags = null;

        if (!MetadataAttributeHelper.TryGetAttribute(
                reader,
                attributes,
                CompilerServicesNamespace,
                NullableAttributeName,
                out var attribute))
        {
            return false;
        }

        var blob = reader.GetBlobReader(attribute.Value);
        if (blob.Length < 5 || blob.ReadUInt16() != CustomAttributeProlog)
        {
            return false;
        }

        if (blob.RemainingBytes == 3)
        {
            uniformFlag = blob.ReadByte();
            return true;
        }

        if (blob.RemainingBytes >= 6)
        {
            var count = blob.ReadInt32();
            if (count < 0 || count > blob.RemainingBytes)
            {
                return false;
            }

            var flags = new byte[count];
            for (var i = 0; i < count; i++)
            {
                flags[i] = blob.ReadByte();
            }

            positionalFlags = flags;
            return true;
        }

        return false;
    }

    /// <summary>
    ///     Recursively formats a <see cref="NullableTypeNode" /> while consuming flags in ECMA-335 pre-order.
    /// </summary>
    private static string FormatNode(NullableTypeNode node, NullableAnnotationState state)
    {
        return node.Kind switch
        {
            NullableTypeNodeKind.Primitive => FormatSimpleNode(node, state),
            NullableTypeNodeKind.NamedType => FormatSimpleNode(node, state),
            NullableTypeNodeKind.NullableValueType => $"{FormatNode(node.Element!, state)}?",
            NullableTypeNodeKind.GenericInstantiation => FormatGenericInstantiation(node, state),
            NullableTypeNodeKind.Array => FormatArrayNode(node, state),
            NullableTypeNodeKind.GenericParameter => FormatGenericParameter(node, state),
            NullableTypeNodeKind.Pointer => node.DisplayName,
            NullableTypeNodeKind.FunctionPointer => FormatFunctionPointer(node, state),
            _ => node.DisplayName,
        };
    }

    /// <summary>
    ///     Formats a primitive or non-generic named type node.
    /// </summary>
    private static string FormatSimpleNode(NullableTypeNode node, NullableAnnotationState state)
    {
        if (node.IsValueType)
        {
            return node.DisplayName;
        }

        return state.ConsumeNext() == NullableFlagAnnotated
            ? $"{node.DisplayName}?"
            : node.DisplayName;
    }

    /// <summary>
    ///     Formats a generic instantiation node by consuming its outer flag and formatting all arguments in pre-order.
    /// </summary>
    private static string FormatGenericInstantiation(NullableTypeNode node, NullableAnnotationState state)
    {
        // Roslyn emits a leading byte for every constructed generic type (0 for generic value types).
        var outerFlag = state.ConsumeNext();
        var formattedArgs = new List<string>(node.TypeArguments.Length);
        foreach (var argument in node.TypeArguments)
        {
            formattedArgs.Add(FormatNode(argument, state));
        }

        var formattedPath = SignatureTypeProvider.FormatInstantiatedDisplayPath(node.RawTypePath, formattedArgs);
        return !node.IsValueType && outerFlag == NullableFlagAnnotated
            ? $"{formattedPath}?"
            : formattedPath;
    }

    /// <summary>
    ///     Formats a single-dimensional or multi-dimensional array node.
    /// </summary>
    private static string FormatArrayNode(NullableTypeNode node, NullableAnnotationState state)
    {
        var arrayFlag = state.ConsumeNext();
        var elementDisplay = FormatNode(node.Element!, state);
        var formatted = $"{elementDisplay}{node.ArraySuffix}";
        return arrayFlag == NullableFlagAnnotated ? $"{formatted}?" : formatted;
    }

    /// <summary>
    ///     Formats a generic type or method parameter node.
    /// </summary>
    private static string FormatGenericParameter(NullableTypeNode node, NullableAnnotationState state)
    {
        // Roslyn emits an explicit flag byte for all type parameters, including value-type-constrained ones.
        var flag = state.ConsumeNext();
        return !node.IsValueType && flag == NullableFlagAnnotated
            ? $"{node.DisplayName}?"
            : node.DisplayName;
    }

    /// <summary>
    ///     Formats a function pointer node with its parameter and return types.
    /// </summary>
    private static string FormatFunctionPointer(NullableTypeNode node, NullableAnnotationState state)
    {
        var returnDisplay = FormatNode(node.Element!, state);
        var parts = new List<string>(node.TypeArguments.Length + 1);
        foreach (var parameter in node.TypeArguments)
        {
            parts.Add(FormatNode(parameter, state));
        }

        parts.Add(returnDisplay);
        return $"delegate*<{string.Join(", ", parts)}>";
    }
}
