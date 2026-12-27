// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using System.Reflection.Metadata;
using System.Runtime.InteropServices;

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
/// <param name="TypeParamIsValueTypes">Ordered flags indicating which type-level generic parameters have a value-type constraint.</param>
/// <param name="TypeNullableContext">Resolved <c>NullableContextAttribute</c> byte for the declaring type chain.</param>
/// <param name="IncludeProtected">Whether <see langword="protected" /> and <c>protected internal</c> members are visible.</param>
/// <param name="TypeGenericContext">Type-scoped generic context for properties, events, and fields.</param>
/// <param name="Provider">Signature type provider instance.</param>
[StructLayout(LayoutKind.Auto)]
internal readonly record struct MemberExtractionContext(
    MetadataReader Reader,
    TypeDefinition TypeDef,
    string TypeDocBody,
    string SimpleTypeName,
    string TypeKind,
    IReadOnlyList<string> TypeParams,
    IReadOnlyList<bool> TypeParamIsValueTypes,
    byte TypeNullableContext,
    bool IncludeProtected,
    GenericContext TypeGenericContext,
    SignatureTypeProvider Provider);
