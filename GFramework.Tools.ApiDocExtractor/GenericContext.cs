// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Generic parameter name context supplied when decoding member and type signatures.
/// </summary>
/// <remarks>
///     Initializes a new instance of the <see cref="GenericContext" /> class.
/// </remarks>
/// <param name="typeParameters">Ordered generic parameter names belonging to the declaring type chain.</param>
/// <param name="methodParameters">Ordered generic parameter names belonging to the declaring method.</param>
internal sealed class GenericContext(IReadOnlyList<string> typeParameters, IReadOnlyList<string> methodParameters)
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
}
