// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Static lookup tables mapping CLR primitive type names and operator metadata names to C# syntax.
/// </summary>
internal static class MetadataNameTables
{
    private static readonly Dictionary<string, string> BuiltinAliases = new(StringComparer.Ordinal)
    {
        ["System.Void"] = "void",
        ["System.Boolean"] = "bool",
        ["System.Byte"] = "byte",
        ["System.SByte"] = "sbyte",
        ["System.Char"] = "char",
        ["System.Decimal"] = "decimal",
        ["System.Double"] = "double",
        ["System.Single"] = "float",
        ["System.Int16"] = "short",
        ["System.UInt16"] = "ushort",
        ["System.Int32"] = "int",
        ["System.UInt32"] = "uint",
        ["System.Int64"] = "long",
        ["System.UInt64"] = "ulong",
        ["System.Object"] = "object",
        ["System.String"] = "string",
        ["System.IntPtr"] = "nint",
        ["System.UIntPtr"] = "nuint",
    };

    private static readonly Dictionary<string, string> OperatorLabels = new(StringComparer.Ordinal)
    {
        ["op_Equality"] = "operator ==",
        ["op_Inequality"] = "operator !=",
        ["op_Addition"] = "operator +",
        ["op_Subtraction"] = "operator -",
        ["op_Multiply"] = "operator *",
        ["op_Division"] = "operator /",
        ["op_Modulus"] = "operator %",
        ["op_LessThan"] = "operator <",
        ["op_GreaterThan"] = "operator >",
        ["op_LessThanOrEqual"] = "operator <=",
        ["op_GreaterThanOrEqual"] = "operator >=",
        ["op_UnaryNegation"] = "operator -",
        ["op_UnaryPlus"] = "operator +",
        ["op_LogicalNot"] = "operator !",
        ["op_BitwiseAnd"] = "operator &",
        ["op_BitwiseOr"] = "operator |",
        ["op_ExclusiveOr"] = "operator ^",
        ["op_OnesComplement"] = "operator ~",
        ["op_LeftShift"] = "operator <<",
        ["op_RightShift"] = "operator >>",
        ["op_UnsignedRightShift"] = "operator >>>",
        ["op_Increment"] = "operator ++",
        ["op_Decrement"] = "operator --",
        ["op_True"] = "operator true",
        ["op_False"] = "operator false",
        ["op_CheckedAddition"] = "operator checked +",
        ["op_CheckedSubtraction"] = "operator checked -",
        ["op_CheckedMultiply"] = "operator checked *",
        ["op_CheckedDivision"] = "operator checked /",
        ["op_CheckedUnaryNegation"] = "operator checked -",
        ["op_CheckedIncrement"] = "operator checked ++",
        ["op_CheckedDecrement"] = "operator checked --",
    };

    /// <summary>
    ///     Attempts to resolve a CLR full type name to its C# keyword alias.
    /// </summary>
    /// <param name="fullTypeName">Fully qualified CLR type name.</param>
    /// <param name="alias">Resolved C# keyword alias when found.</param>
    /// <returns><see langword="true" /> when an alias exists; otherwise <see langword="false" />.</returns>
    public static bool TryGetBuiltinAlias(string fullTypeName, [NotNullWhen(true)] out string? alias)
    {
        return BuiltinAliases.TryGetValue(fullTypeName, out alias);
    }

    /// <summary>
    ///     Attempts to resolve a CLR operator metadata name (such as <c>op_Equality</c>) to C# syntax.
    /// </summary>
    /// <param name="metadataName">CLR operator method name.</param>
    /// <param name="label">Readable C# operator syntax when mapped.</param>
    /// <returns><see langword="true" /> when mapped; otherwise <see langword="false" />.</returns>
    public static bool TryGetOperatorLabel(string metadataName, [NotNullWhen(true)] out string? label)
    {
        return OperatorLabels.TryGetValue(metadataName, out label);
    }

    /// <summary>
    ///     Formats C# operator method syntax for conversion and overloaded operators.
    /// </summary>
    /// <param name="methodName">Raw CLR operator method name.</param>
    /// <param name="returnDisplay">Formatted return type display name.</param>
    /// <param name="formattedParams">Formatted comma-separated parameter list.</param>
    /// <returns>Readable C# operator signature.</returns>
    public static string FormatOperatorSignature(string methodName, string returnDisplay, string formattedParams)
    {
        if (string.Equals(methodName, "op_Implicit", StringComparison.Ordinal))
        {
            return $"implicit operator {returnDisplay}({formattedParams})";
        }

        if (string.Equals(methodName, "op_Explicit", StringComparison.Ordinal))
        {
            return $"explicit operator {returnDisplay}({formattedParams})";
        }

        if (string.Equals(methodName, "op_CheckedExplicit", StringComparison.Ordinal))
        {
            return $"explicit operator checked {returnDisplay}({formattedParams})";
        }

        var label = TryGetOperatorLabel(methodName, out var mapped)
            ? mapped
            : methodName;
        return $"{returnDisplay} {label}({formattedParams})";
    }

    /// <summary>
    ///     Returns whether a metadata method name represents an implicit or explicit conversion operator.
    /// </summary>
    /// <param name="methodName">Raw CLR method name.</param>
    /// <returns><see langword="true" /> for conversion operators; otherwise <see langword="false" />.</returns>
    public static bool IsConversionOperator(string methodName)
    {
        return string.Equals(methodName, "op_Implicit", StringComparison.Ordinal)
            || string.Equals(methodName, "op_Explicit", StringComparison.Ordinal)
            || string.Equals(methodName, "op_CheckedExplicit", StringComparison.Ordinal);
    }

    /// <summary>
    ///     Formats a dotted type path by binding each segment's <c>`N</c> arity slice to pre-formatted generic arguments.
    /// </summary>
    /// <param name="dottedPath">Raw CLR path with <c>`N</c> arity markers on generic segments.</param>
    /// <param name="formattedArguments">Ordered pre-formatted generic type argument strings.</param>
    /// <param name="isDocId"><see langword="true" /> to emit XML doc ID braces; <see langword="false" /> for C# angle brackets.</param>
    /// <returns>Instantiated type path string.</returns>
    public static string FormatInstantiatedPath(
        string dottedPath,
        IReadOnlyList<string> formattedArguments,
        bool isDocId)
    {
        var segments = dottedPath.Split('.');
        var formattedSegments = new List<string>(segments.Length);
        var argIndex = 0;

        foreach (var segment in segments)
        {
            if (MetadataAttributeHelper.TrySplitGenericArity(segment, out var baseName, out var arity)
                && argIndex + arity <= formattedArguments.Count)
            {
                formattedSegments.Add(FormatSegmentWithArguments(baseName, formattedArguments, argIndex, arity, isDocId));
                argIndex += arity;
            }
            else
            {
                formattedSegments.Add(isDocId ? segment : MetadataAttributeHelper.StripGenericArity(segment));
            }
        }

        if (argIndex < formattedArguments.Count && formattedSegments.Count > 0)
        {
            var lastIndex = formattedSegments.Count - 1;
            var remaining = formattedArguments.Count - argIndex;
            formattedSegments[lastIndex] = FormatSegmentWithArguments(
                formattedSegments[lastIndex],
                formattedArguments,
                argIndex,
                remaining,
                isDocId);
        }

        return string.Join('.', formattedSegments);
    }

    /// <summary>
    ///     Builds the canonical Roslyn XML documentation suffix for a multi-dimensional array rank.
    /// </summary>
    /// <param name="rank">Array rank (1 or greater).</param>
    /// <returns>Suffix such as <c>[0:,0:]</c>.</returns>
    public static string BuildMultiDimensionalDocIdSuffix(int rank)
    {
        var builder = new StringBuilder();
        builder.Append('[');
        for (var i = 0; i < rank; i++)
        {
            if (i > 0)
            {
                builder.Append(',');
            }

            builder.Append("0:");
        }

        builder.Append(']');
        return builder.ToString();
    }

    /// <summary>
    ///     Appends a formatted slice of generic type arguments onto a single type name segment.
    /// </summary>
    private static string FormatSegmentWithArguments(
        string baseName,
        IReadOnlyList<string> formattedArguments,
        int startIndex,
        int count,
        bool isDocId)
    {
        var slice = new List<string>(count);
        for (var i = 0; i < count; i++)
        {
            slice.Add(formattedArguments[startIndex + i]);
        }

        return isDocId
            ? $"{baseName}{{{string.Join(',', slice)}}}"
            : $"{baseName}<{string.Join(", ", slice)}>";
    }
}
