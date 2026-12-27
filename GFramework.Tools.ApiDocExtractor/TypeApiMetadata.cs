// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Extracted metadata for a single visible CLR type and its visible members.
/// </summary>
/// <param name="DocId">Canonical C# XML documentation ID for the type (for example, <c>T:Namespace.Type</c>).</param>
/// <param name="Namespace">Declaring namespace of the outermost enclosing type, or empty string for the global namespace.</param>
/// <param name="DisplayName">C# display name including enclosing type qualifiers and generic parameter names.</param>
/// <param name="TypeParams">Ordered CLR generic type parameter names declared or inherited by the type.</param>
/// <param name="Kind">Normalized C# type kind (for example, <c>sealed class</c>, <c>readonly struct</c>, or <see langword="interface" />).</param>
/// <param name="Declaration">C# type declaration header including accessibility, kind, and display name.</param>
/// <param name="Members">Deterministically ordered list of visible constructors, properties, methods, events, and fields.</param>
public sealed record TypeApiMetadata(
    string DocId,
    string Namespace,
    string DisplayName,
    IReadOnlyList<string> TypeParams,
    string Kind,
    string Declaration,
    IReadOnlyList<MemberApiMetadata> Members);
