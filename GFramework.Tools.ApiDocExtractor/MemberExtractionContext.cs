// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using System.Reflection.Metadata;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Per-type extraction context passed across member category extractors.
/// </summary>
/// <param name="Reader">Metadata reader owning the assembly.</param>
/// <param name="TypeDef">Target type definition being extracted.</param>
/// <param name="TypeDocBody">Type XML documentation ID body without <c>T:</c>.</param>
/// <param name="SimpleTypeName">Unqualified type name used for constructor signatures.</param>
/// <param name="TypeKind">Normalized C# type kind.</param>
/// <param name="TypeParams">Ordered type-level generic parameter names.</param>
/// <param name="IncludeProtected">Whether <see langword="protected" /> and <c>protected internal</c> members are visible.</param>
/// <param name="TypeGenericContext">Type-scoped generic context for properties, events, and fields.</param>
/// <param name="Provider">Signature type provider instance.</param>
internal readonly record struct MemberExtractionContext(
    MetadataReader Reader,
    TypeDefinition TypeDef,
    string TypeDocBody,
    string SimpleTypeName,
    string TypeKind,
    IReadOnlyList<string> TypeParams,
    bool IncludeProtected,
    GenericContext TypeGenericContext,
    SignatureTypeProvider Provider);
