// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Extracted metadata for a single visible type member.
/// </summary>
/// <param name="DocId">Canonical C# XML documentation ID for the member.</param>
/// <param name="Kind">Member kind: <c>constructor</c>, <c>property</c>, <c>method</c>, <see langword="event" />, or <c>field</c>.</param>
/// <param name="Signature">Human-readable C# member signature with exact return type and parameter modifiers.</param>
public sealed record MemberApiMetadata(
    string DocId,
    string Kind,
    string Signature);
