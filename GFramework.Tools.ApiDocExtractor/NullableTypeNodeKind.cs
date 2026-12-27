// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Identifies the structural category of a <see cref="NullableTypeNode" /> during pre-order nullable annotation traversal.
/// </summary>
internal enum NullableTypeNodeKind
{
    /// <summary>
    ///     Built-in ECMA-335 primitive type (value primitives consume zero flags; <see langword="string" /> and
    ///     <see langword="object" /> consume one flag).
    /// </summary>
    Primitive = 0,

    /// <summary>
    ///     Non-generic named type definition or reference (value types consume zero flags; reference types consume one flag).
    /// </summary>
    NamedType = 1,

    /// <summary>
    ///     Nullable value type wrapper (<c>System.Nullable&lt;T&gt;</c>), consuming zero wrapper flags and appending <c>?</c>.
    /// </summary>
    NullableValueType = 2,

    /// <summary>
    ///     Constructed generic type instantiation, consuming one outer flag followed by each type argument in pre-order.
    /// </summary>
    GenericInstantiation = 3,

    /// <summary>
    ///     Single-dimensional or multi-dimensional array, consuming one array flag followed by its element type.
    /// </summary>
    Array = 4,

    /// <summary>
    ///     Type-level or method-level generic parameter reference, consuming one flag and annotating only when not value-type constrained.
    /// </summary>
    GenericParameter = 5,

    /// <summary>
    ///     Unmanaged pointer type, consuming zero flags.
    /// </summary>
    Pointer = 6,

    /// <summary>
    ///     Function pointer type (<c>delegate*&lt;...&gt;</c>), formatting its return and parameter types.
    /// </summary>
    FunctionPointer = 7,
}
