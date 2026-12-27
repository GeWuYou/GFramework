// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Tracks pre-order consumption of ECMA-335 nullable reference annotation bytes for a single type signature.
/// </summary>
/// <remarks>
///     Initializes a new instance of the <see cref="NullableAnnotationState" /> class.
/// </remarks>
/// <param name="contextFlag">Resolved fallback flag from enclosing <c>NullableContextAttribute</c> metadata.</param>
/// <param name="uniformFlag">Single uniform flag when <c>NullableAttribute(byte)</c> was present; otherwise <see langword="null" />.</param>
/// <param name="positionalFlags">Positional flag array when <c>NullableAttribute(byte[])</c> was present; otherwise <see langword="null" />.</param>
internal sealed class NullableAnnotationState(byte contextFlag, byte? uniformFlag, byte[]? positionalFlags)
{
    private readonly byte _contextFlag = contextFlag;
    private readonly byte? _uniformFlag = uniformFlag;
    private readonly byte[]? _positionalFlags = positionalFlags;
    private int _index;

    /// <summary>
    ///     Consumes and returns the next nullable annotation flag byte (<c>0</c> = oblivious, <c>1</c> = non-null, <c>2</c> = nullable).
    /// </summary>
    /// <returns>Next applicable nullable annotation flag.</returns>
    public byte ConsumeNext()
    {
        if (_uniformFlag.HasValue)
        {
            return _uniformFlag.Value;
        }

        if (_positionalFlags is not null && _index < _positionalFlags.Length)
        {
            return _positionalFlags[_index++];
        }

        return _contextFlag;
    }
}
