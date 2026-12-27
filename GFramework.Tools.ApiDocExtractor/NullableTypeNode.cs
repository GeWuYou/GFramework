// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Immutable recursive display-tree node capturing the type structure required to apply ECMA-335
///     nullable reference annotations in pre-order without mutating XML documentation IDs.
/// </summary>
internal sealed class NullableTypeNode
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="NullableTypeNode" /> class.
    /// </summary>
    private NullableTypeNode(
        NullableTypeNodeKind kind,
        string displayName,
        string rawTypePath,
        string arraySuffix,
        bool isValueType,
        NullableTypeNode? element,
        ImmutableArray<NullableTypeNode> typeArguments)
    {
        Kind = kind;
        DisplayName = displayName;
        RawTypePath = rawTypePath;
        ArraySuffix = arraySuffix;
        IsValueType = isValueType;
        Element = element;
        TypeArguments = typeArguments;
    }

    /// <summary>
    ///     Gets the structural node kind.
    /// </summary>
    public NullableTypeNodeKind Kind
    {
        get;
    }

    /// <summary>
    ///     Gets the base C# display name for primitive, named, generic parameter, and pointer nodes.
    /// </summary>
    public string DisplayName
    {
        get;
    }

    /// <summary>
    ///     Gets the namespace-stripped CLR path retaining generic arity suffixes for nested instantiation formatting.
    /// </summary>
    public string RawTypePath
    {
        get;
    }

    /// <summary>
    ///     Gets the C# array rank suffix (such as <c>[]</c>, <c>[*]</c>, or <c>[,]</c>) for array nodes.
    /// </summary>
    public string ArraySuffix
    {
        get;
    }

    /// <summary>
    ///     Gets a value indicating whether the node represents a value type or a value-type-constrained generic parameter.
    /// </summary>
    public bool IsValueType
    {
        get;
    }

    /// <summary>
    ///     Gets the wrapped element node for nullable value types and arrays, or the return type node for function pointers.
    /// </summary>
    public NullableTypeNode? Element
    {
        get;
    }

    /// <summary>
    ///     Gets the ordered generic type argument nodes or function pointer parameter nodes.
    /// </summary>
    public ImmutableArray<NullableTypeNode> TypeArguments
    {
        get;
    }

    /// <summary>
    ///     Creates a node for an ECMA-335 primitive type.
    /// </summary>
    /// <param name="displayName">C# keyword alias for the primitive type.</param>
    /// <param name="isReferenceType"><see langword="true" /> for <see langword="string" /> and <see langword="object" />; otherwise <see langword="false" />.</param>
    /// <returns>A new primitive <see cref="NullableTypeNode" />.</returns>
    public static NullableTypeNode CreatePrimitive(string displayName, bool isReferenceType)
    {
        return new NullableTypeNode(
            NullableTypeNodeKind.Primitive,
            displayName,
            string.Empty,
            string.Empty,
            !isReferenceType,
            element: null,
            []);
    }

    /// <summary>
    ///     Creates a node for a named type definition or reference.
    /// </summary>
    /// <param name="displayName">C# display name without generic arguments.</param>
    /// <param name="rawTypePath">Namespace-stripped CLR type path retaining generic arity suffixes.</param>
    /// <param name="isValueType"><see langword="true" /> when the signature element kind is <c>ValueType</c>.</param>
    /// <returns>A new named-type <see cref="NullableTypeNode" />.</returns>
    public static NullableTypeNode CreateNamedType(string displayName, string rawTypePath, bool isValueType)
    {
        return new NullableTypeNode(
            NullableTypeNodeKind.NamedType,
            displayName,
            rawTypePath,
            string.Empty,
            isValueType,
            element: null,
            []);
    }

    /// <summary>
    ///     Creates a node for a <c>System.Nullable&lt;T&gt;</c> value type wrapper.
    /// </summary>
    /// <param name="element">Underlying value type node.</param>
    /// <returns>A new nullable value type <see cref="NullableTypeNode" />.</returns>
    public static NullableTypeNode CreateNullableValueType(NullableTypeNode element)
    {
        return new NullableTypeNode(
            NullableTypeNodeKind.NullableValueType,
            string.Empty,
            string.Empty,
            string.Empty,
            isValueType: true,
            element,
            []);
    }

    /// <summary>
    ///     Creates a node for a constructed generic type instantiation.
    /// </summary>
    /// <param name="rawTypePath">Namespace-stripped CLR generic definition path with arity suffixes.</param>
    /// <param name="isValueType"><see langword="true" /> when the open generic definition is a value type.</param>
    /// <param name="typeArguments">Ordered generic type argument nodes.</param>
    /// <returns>A new generic instantiation <see cref="NullableTypeNode" />.</returns>
    public static NullableTypeNode CreateGenericInstantiation(
        string rawTypePath,
        bool isValueType,
        ImmutableArray<NullableTypeNode> typeArguments)
    {
        return new NullableTypeNode(
            NullableTypeNodeKind.GenericInstantiation,
            string.Empty,
            rawTypePath,
            string.Empty,
            isValueType,
            element: null,
            typeArguments);
    }

    /// <summary>
    ///     Creates a node for a single-dimensional or multi-dimensional array type.
    /// </summary>
    /// <param name="element">Array element type node.</param>
    /// <param name="suffix">C# array rank suffix (such as <c>[]</c>, <c>[*]</c>, or <c>[,]</c>).</param>
    /// <returns>A new array <see cref="NullableTypeNode" />.</returns>
    public static NullableTypeNode CreateArray(NullableTypeNode element, string suffix)
    {
        return new NullableTypeNode(
            NullableTypeNodeKind.Array,
            string.Empty,
            string.Empty,
            suffix,
            isValueType: false,
            element,
            []);
    }

    /// <summary>
    ///     Creates a node for a type-level or method-level generic parameter reference.
    /// </summary>
    /// <param name="displayName">Generic parameter identifier.</param>
    /// <param name="isValueTypeConstraint"><see langword="true" /> when constrained with <c>NotNullableValueTypeConstraint</c>.</param>
    /// <returns>A new generic parameter <see cref="NullableTypeNode" />.</returns>
    public static NullableTypeNode CreateGenericParameter(string displayName, bool isValueTypeConstraint)
    {
        return new NullableTypeNode(
            NullableTypeNodeKind.GenericParameter,
            displayName,
            string.Empty,
            string.Empty,
            isValueTypeConstraint,
            element: null,
            []);
    }

    /// <summary>
    ///     Creates a node for an unmanaged pointer type.
    /// </summary>
    /// <param name="displayName">Formatted pointer type name.</param>
    /// <returns>A new pointer <see cref="NullableTypeNode" />.</returns>
    public static NullableTypeNode CreatePointer(string displayName)
    {
        return new NullableTypeNode(
            NullableTypeNodeKind.Pointer,
            displayName,
            string.Empty,
            string.Empty,
            isValueType: true,
            element: null,
            []);
    }

    /// <summary>
    ///     Creates a node for a function pointer type.
    /// </summary>
    /// <param name="returnType">Function pointer return type node.</param>
    /// <param name="parameterTypes">Ordered function pointer parameter type nodes.</param>
    /// <returns>A new function pointer <see cref="NullableTypeNode" />.</returns>
    public static NullableTypeNode CreateFunctionPointer(
        NullableTypeNode returnType,
        ImmutableArray<NullableTypeNode> parameterTypes)
    {
        return new NullableTypeNode(
            NullableTypeNodeKind.FunctionPointer,
            string.Empty,
            string.Empty,
            string.Empty,
            isValueType: true,
            returnType,
            parameterTypes);
    }
}
