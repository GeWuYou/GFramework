// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Decoded type representation carrying both C# display formatting and XML documentation ID formatting.
/// </summary>
/// <param name="DisplayName">Readable C# type name (for example, <see langword="string" />, <c>int?</c>, or <c>List&lt;T&gt;</c>).</param>
/// <param name="DocIdName">Canonical C# XML documentation ID type reference (for example, <c>System.String</c>).</param>
/// <param name="RawTypePath">Namespace-stripped CLR type path retaining generic arity suffixes for nested instantiation.</param>
/// <param name="IsByRef">Indicates whether the decoded signature type is a managed by-reference (<c>&amp;</c>) type.</param>
/// <param name="IsExternalInit">Indicates whether a required <c>IsExternalInit</c> custom modifier was attached.</param>
internal readonly record struct DecodedTypeInfo(
    string DisplayName,
    string DocIdName,
    string RawTypePath,
    bool IsByRef = false,
    bool IsExternalInit = false);
