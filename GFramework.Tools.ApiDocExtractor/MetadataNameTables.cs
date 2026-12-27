// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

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
}
