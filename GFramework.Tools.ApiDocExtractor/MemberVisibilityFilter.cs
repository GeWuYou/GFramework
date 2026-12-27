// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Reflection;
using System.Reflection.Metadata;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Evaluates external member visibility filters and provides deterministic member ordering.
/// </summary>
internal static class MemberVisibilityFilter
{
    /// <summary>
    ///     Checks whether a method definition passes visibility and special-name filters.
    /// </summary>
    /// <param name="reader">Metadata reader owning the method definition.</param>
    /// <param name="methodDef">Method definition to inspect.</param>
    /// <param name="includeProtected">Whether <see langword="protected" /> members are externally visible.</param>
    /// <param name="methodName">Decoded method name when accepted.</param>
    /// <returns><see langword="true" /> when the method should be extracted.</returns>
    public static bool IsMethodCandidate(
        MetadataReader reader,
        MethodDefinition methodDef,
        bool includeProtected,
        out string methodName)
    {
        methodName = string.Empty;
        if (!IsMethodVisible(methodDef.Attributes, includeProtected)
            || MetadataAttributeHelper.HasCompilerGeneratedAttribute(reader, methodDef.GetCustomAttributes()))
        {
            return false;
        }

        methodName = reader.GetString(methodDef.Name);
        if (string.Equals(methodName, ".cctor", StringComparison.Ordinal)
            || string.Equals(methodName, "Finalize", StringComparison.Ordinal)
            || methodName.Contains('<', StringComparison.Ordinal))
        {
            return false;
        }

        var isSpecialName = methodDef.Attributes.HasFlag(MethodAttributes.SpecialName);
        return !isSpecialName
            || string.Equals(methodName, ".ctor", StringComparison.Ordinal)
            || methodName.StartsWith("op_", StringComparison.Ordinal);
    }

    /// <summary>
    ///     Evaluates whether a method's accessibility is exposed on the declaring type.
    /// </summary>
    /// <param name="attributes">Method metadata flags.</param>
    /// <param name="includeProtected">Whether <see langword="protected" /> members are externally visible.</param>
    /// <returns><see langword="true" /> when the method is visible.</returns>
    public static bool IsMethodVisible(MethodAttributes attributes, bool includeProtected)
    {
        var access = attributes & MethodAttributes.MemberAccessMask;
        return access == MethodAttributes.Public
            || (includeProtected && access is MethodAttributes.Family or MethodAttributes.FamORAssem);
    }

    /// <summary>
    ///     Evaluates whether a property or event accessor handle exists and is visible.
    /// </summary>
    /// <param name="reader">Metadata reader owning the accessor handle.</param>
    /// <param name="accessorHandle">Accessor method handle.</param>
    /// <param name="includeProtected">Whether <see langword="protected" /> members are externally visible.</param>
    /// <param name="accessorDef">Resolved accessor definition when visible.</param>
    /// <returns><see langword="true" /> when the accessor exists and is externally visible.</returns>
    public static bool IsAccessorVisible(
        MetadataReader reader,
        MethodDefinitionHandle accessorHandle,
        bool includeProtected,
        out MethodDefinition accessorDef)
    {
        if (accessorHandle.IsNil)
        {
            accessorDef = default;
            return false;
        }

        accessorDef = reader.GetMethodDefinition(accessorHandle);
        return IsMethodVisible(accessorDef.Attributes, includeProtected);
    }

    /// <summary>
    ///     Evaluates whether a field's accessibility is exposed on the declaring type.
    /// </summary>
    /// <param name="attributes">Field metadata flags.</param>
    /// <param name="includeProtected">Whether <see langword="protected" /> members are externally visible.</param>
    /// <returns><see langword="true" /> when the field is visible.</returns>
    public static bool IsFieldVisible(FieldAttributes attributes, bool includeProtected)
    {
        var access = attributes & FieldAttributes.FieldAccessMask;
        return access == FieldAttributes.Public
            || (includeProtected && access is FieldAttributes.Family or FieldAttributes.FamORAssem);
    }

    /// <summary>
    ///     Deterministically orders extracted types by namespace, display name, and XML documentation ID.
    /// </summary>
    /// <param name="left">Left type to compare.</param>
    /// <param name="right">Right type to compare.</param>
    /// <returns>Standard comparison sign.</returns>
    public static int CompareTypes(TypeApiMetadata left, TypeApiMetadata right)
    {
        var nsIgnoreCase = StringComparer.OrdinalIgnoreCase.Compare(left.Namespace, right.Namespace);
        if (nsIgnoreCase != 0)
        {
            return nsIgnoreCase;
        }

        var nsOrdinal = StringComparer.Ordinal.Compare(left.Namespace, right.Namespace);
        if (nsOrdinal != 0)
        {
            return nsOrdinal;
        }

        var nameIgnoreCase = StringComparer.OrdinalIgnoreCase.Compare(left.DisplayName, right.DisplayName);
        if (nameIgnoreCase != 0)
        {
            return nameIgnoreCase;
        }

        var nameOrdinal = StringComparer.Ordinal.Compare(left.DisplayName, right.DisplayName);
        return nameOrdinal != 0 ? nameOrdinal : StringComparer.Ordinal.Compare(left.DocId, right.DocId);
    }

    /// <summary>
    ///     Deterministically orders members by kind, signature, and XML documentation ID.
    /// </summary>
    /// <param name="left">Left member to compare.</param>
    /// <param name="right">Right member to compare.</param>
    /// <returns>Standard comparison sign.</returns>
    public static int CompareMembers(MemberApiMetadata left, MemberApiMetadata right)
    {
        var kindComparison = GetKindOrder(left.Kind).CompareTo(GetKindOrder(right.Kind));
        if (kindComparison != 0)
        {
            return kindComparison;
        }

        var sigIgnoreCase = StringComparer.OrdinalIgnoreCase.Compare(left.Signature, right.Signature);
        if (sigIgnoreCase != 0)
        {
            return sigIgnoreCase;
        }

        var sigOrdinal = StringComparer.Ordinal.Compare(left.Signature, right.Signature);
        return sigOrdinal != 0 ? sigOrdinal : StringComparer.Ordinal.Compare(left.DocId, right.DocId);
    }

    /// <summary>
    ///     Maps member kinds to canonical API documentation display order.
    /// </summary>
    private static int GetKindOrder(string kind)
    {
        return kind switch
        {
            "constructor" => 0,
            "property" => 1,
            "method" => 2,
            "event" => 3,
            "field" => 4,
            _ => 5,
        };
    }
}
