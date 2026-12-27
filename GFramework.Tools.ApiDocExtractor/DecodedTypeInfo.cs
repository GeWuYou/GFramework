// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Decoded type representation carrying both C# display formatting and XML documentation ID formatting.
/// </summary>
/// <param name="DisplayName">Readable C# type name (for example, <see langword="string" />, <c>int?</c>, or <c>List&lt;T&gt;</c>).</param>
/// <param name="DocIdName">Canonical C# XML documentation ID type reference (for example, <c>System.String</c>).</param>
/// <param name="RawTypePath">Namespace-stripped CLR type path retaining generic arity suffixes for nested instantiation.</param>
/// <param name="NullableNode">Recursive type tree used to apply ECMA-335 nullable reference annotations without mutating <paramref name="DocIdName" />.</param>
/// <param name="IsByRef">Indicates whether the decoded signature type is a managed by-reference (<c>&amp;</c>) type.</param>
/// <param name="IsExternalInit">Indicates whether a required <c>IsExternalInit</c> custom modifier was attached.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct DecodedTypeInfo(
    string DisplayName,
    string DocIdName,
    string RawTypePath,
    NullableTypeNode? NullableNode = null,
    bool IsByRef = false,
    bool IsExternalInit = false);
