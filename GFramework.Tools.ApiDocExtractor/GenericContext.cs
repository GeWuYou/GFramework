// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Generic parameter name and value-type constraint context supplied when decoding member and type signatures.
/// </summary>
/// <remarks>
///     Initializes a new instance of the <see cref="GenericContext" /> class.
/// </remarks>
/// <param name="typeParameters">Ordered generic parameter names belonging to the declaring type chain.</param>
/// <param name="methodParameters">Ordered generic parameter names belonging to the declaring method.</param>
/// <param name="typeParameterIsValueType">Ordered flags indicating which type generic parameters have a value-type constraint.</param>
/// <param name="methodParameterIsValueType">Ordered flags indicating which method generic parameters have a value-type constraint.</param>
internal sealed class GenericContext(
    IReadOnlyList<string> typeParameters,
    IReadOnlyList<string> methodParameters,
    IReadOnlyList<bool>? typeParameterIsValueType = null,
    IReadOnlyList<bool>? methodParameterIsValueType = null)
{
    /// <summary>
    ///     Gets an empty generic context with no type or method generic parameters.
    /// </summary>
    public static GenericContext Empty { get; } = new([], []);

    /// <summary>
    ///     Gets the ordered generic parameter names for the declaring type.
    /// </summary>
    public IReadOnlyList<string> TypeParameters
    {
        get;
    } = typeParameters;

    /// <summary>
    ///     Gets the ordered generic parameter names for the declaring method.
    /// </summary>
    public IReadOnlyList<string> MethodParameters
    {
        get;
    } = methodParameters;

    /// <summary>
    ///     Gets ordered flags indicating whether each declaring-type generic parameter carries <c>NotNullableValueTypeConstraint</c>.
    /// </summary>
    public IReadOnlyList<bool> TypeParameterIsValueType
    {
        get;
    } = typeParameterIsValueType ?? [];

    /// <summary>
    ///     Gets ordered flags indicating whether each declaring-method generic parameter carries <c>NotNullableValueTypeConstraint</c>.
    /// </summary>
    public IReadOnlyList<bool> MethodParameterIsValueType
    {
        get;
    } = methodParameterIsValueType ?? [];
}
