// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Reflection.Metadata;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Formats C# member signatures, parameter modifiers, nullable annotations, return types, and XML documentation IDs.
/// </summary>
internal static class MemberSignatureFormatter
{
    /// <summary>
    ///     Indexes a method's metadata parameter rows by their ECMA-335 sequence number (0 for return, 1..N for arguments).
    /// </summary>
    /// <param name="reader">Metadata reader owning the parameter handles.</param>
    /// <param name="methodDef">Method definition whose parameters are indexed.</param>
    /// <returns>Dictionary mapping sequence number to <see cref="Parameter" /> metadata.</returns>
    public static Dictionary<int, Parameter> BuildParameterMap(MetadataReader reader, MethodDefinition methodDef)
    {
        var map = new Dictionary<int, Parameter>();
        foreach (var paramHandle in methodDef.GetParameters())
        {
            var parameter = reader.GetParameter(paramHandle);
            map[parameter.SequenceNumber] = parameter;
        }

        return map;
    }

    /// <summary>
    ///     Formats a complete comma-separated parameter list with exact C# modifiers, nullable annotations, and parameter names.
    /// </summary>
    /// <param name="reader">Metadata reader owning parameter names and custom attributes.</param>
    /// <param name="parameterTypes">Decoded signature parameter types.</param>
    /// <param name="parameterMap">Parameter metadata keyed by 1-based sequence number.</param>
    /// <param name="methodNullableContext">Resolved <c>NullableContextAttribute</c> byte for the declaring method.</param>
    /// <returns>Comma-separated parameter list string.</returns>
    public static string FormatParameterList(
        MetadataReader reader,
        ImmutableArray<DecodedTypeInfo> parameterTypes,
        Dictionary<int, Parameter> parameterMap,
        byte methodNullableContext)
    {
        if (parameterTypes.Length == 0)
        {
            return string.Empty;
        }

        var parts = new List<string>(parameterTypes.Length);
        for (var i = 0; i < parameterTypes.Length; i++)
        {
            Parameter? parameter = parameterMap.TryGetValue(i + 1, out var found) ? found : null;
            parts.Add(FormatSingleParameter(reader, parameterTypes[i], parameter, methodNullableContext));
        }

        return string.Join(", ", parts);
    }

    /// <summary>
    ///     Constructs the canonical XML documentation ID for a constructor or method.
    /// </summary>
    /// <param name="typeDocBody">Declaring type XML doc ID body without the <c>T:</c> prefix.</param>
    /// <param name="methodName">Raw CLR method name.</param>
    /// <param name="methodArity">Generic method parameter count.</param>
    /// <param name="signature">Decoded method signature.</param>
    /// <returns>Canonical <c>M:</c> XML documentation ID.</returns>
    public static string BuildMethodDocId(
        string typeDocBody,
        string methodName,
        int methodArity,
        MethodSignature<DecodedTypeInfo> signature)
    {
        var docName = string.Equals(methodName, ".ctor", StringComparison.Ordinal) ? "#ctor" : methodName;
        var aritySuffix = methodArity > 0
            ? string.Create(CultureInfo.InvariantCulture, $"``{methodArity}")
            : string.Empty;
        var paramsSuffix = FormatDocIdParameterSuffix(signature.ParameterTypes);
        var returnSuffix = MetadataNameTables.IsConversionOperator(methodName)
            ? $"~{signature.ReturnType.DocIdName}"
            : string.Empty;
        return $"M:{typeDocBody}.{docName}{aritySuffix}{paramsSuffix}{returnSuffix}";
    }

    /// <summary>
    ///     Builds the readable C# signature for a constructor, operator, or standard method.
    /// </summary>
    /// <param name="reader">Metadata reader owning return parameter attributes.</param>
    /// <param name="simpleTypeName">Simple declaring type name used for constructors.</param>
    /// <param name="methodName">Raw CLR method name.</param>
    /// <param name="methodTypeParams">Generic method parameter names in order.</param>
    /// <param name="signature">Decoded method signature.</param>
    /// <param name="parameterMap">Indexed parameter rows for return and argument lookup.</param>
    /// <param name="formattedParams">Pre-formatted parameter list text.</param>
    /// <param name="methodNullableContext">Resolved <c>NullableContextAttribute</c> byte for the declaring method.</param>
    /// <returns>Readable C# member signature.</returns>
    public static string BuildMethodSignature(
        MetadataReader reader,
        string simpleTypeName,
        string methodName,
        IReadOnlyList<string> methodTypeParams,
        MethodSignature<DecodedTypeInfo> signature,
        Dictionary<int, Parameter> parameterMap,
        string formattedParams,
        byte methodNullableContext)
    {
        if (string.Equals(methodName, ".ctor", StringComparison.Ordinal))
        {
            return $"{simpleTypeName}({formattedParams})";
        }

        var returnDisplay = FormatMethodReturnType(reader, signature.ReturnType, parameterMap, methodNullableContext);
        if (methodName.StartsWith("op_", StringComparison.Ordinal))
        {
            return MetadataNameTables.FormatOperatorSignature(methodName, returnDisplay, formattedParams);
        }

        var genericSuffix = methodTypeParams.Count > 0
            ? $"<{string.Join(", ", methodTypeParams)}>"
            : string.Empty;
        return $"{returnDisplay} {methodName}{genericSuffix}({formattedParams})";
    }

    /// <summary>
    ///     Formats a method or delegate <c>Invoke</c> return type, preserving nullable annotations as well as
    ///     <see langword="ref" /> and <c>ref readonly</c> returns.
    /// </summary>
    /// <param name="reader">Metadata reader owning return parameter attributes.</param>
    /// <param name="returnType">Decoded signature return type.</param>
    /// <param name="parameterMap">Indexed parameter rows containing sequence 0 return metadata when present.</param>
    /// <param name="methodNullableContext">Resolved <c>NullableContextAttribute</c> byte for the declaring method.</param>
    /// <returns>Formatted return type string.</returns>
    public static string FormatMethodReturnType(
        MetadataReader reader,
        DecodedTypeInfo returnType,
        Dictionary<int, Parameter> parameterMap,
        byte methodNullableContext)
    {
        var hasReturnParam = parameterMap.TryGetValue(0, out var returnParam);
        var nullableState = hasReturnParam
            ? NullableMetadataReader.CreateState(reader, returnParam.GetCustomAttributes(), methodNullableContext)
            : NullableMetadataReader.CreateContextOnlyState(methodNullableContext);
        var formattedType = NullableMetadataReader.FormatNullableDisplay(returnType, nullableState);

        if (!returnType.IsByRef)
        {
            return formattedType;
        }

        var isReadOnly = hasReturnParam
            && MetadataAttributeHelper.HasAttribute(
                reader,
                returnParam.GetCustomAttributes(),
                "System.Runtime.CompilerServices",
                "IsReadOnlyAttribute");
        return isReadOnly ? $"ref readonly {formattedType}" : $"ref {formattedType}";
    }

    /// <summary>
    ///     Formats a property's return type, preserving nullable annotations, <see langword="ref" />, and <c>ref readonly</c> returns.
    /// </summary>
    /// <param name="reader">Metadata reader owning getter return attributes.</param>
    /// <param name="returnType">Decoded property type.</param>
    /// <param name="propertyNullableState">Pre-order nullable annotation state read from the property definition.</param>
    /// <param name="getterDef">Visible getter definition when available.</param>
    /// <returns>Formatted property type string.</returns>
    public static string FormatPropertyReturnType(
        MetadataReader reader,
        DecodedTypeInfo returnType,
        NullableAnnotationState propertyNullableState,
        MethodDefinition? getterDef)
    {
        var formattedType = NullableMetadataReader.FormatNullableDisplay(returnType, propertyNullableState);
        if (!returnType.IsByRef)
        {
            return formattedType;
        }

        if (getterDef.HasValue)
        {
            var paramMap = BuildParameterMap(reader, getterDef.Value);
            var isReadOnly = paramMap.TryGetValue(0, out var returnParam)
                && MetadataAttributeHelper.HasAttribute(
                    reader,
                    returnParam.GetCustomAttributes(),
                    "System.Runtime.CompilerServices",
                    "IsReadOnlyAttribute");
            return isReadOnly ? $"ref readonly {formattedType}" : $"ref {formattedType}";
        }

        return $"ref {formattedType}";
    }

    /// <summary>
    ///     Formats the property accessor block reflecting visible getter, setter, or init-only setter combinations.
    /// </summary>
    /// <param name="hasGetter">Whether a visible getter exists.</param>
    /// <param name="hasSetter">Whether a visible setter exists.</param>
    /// <param name="isInitOnly">Whether the setter is marked with <c>IsExternalInit</c>.</param>
    /// <returns>Accessor block such as <c>{ get; }</c> or <c>{ get; init; }</c>.</returns>
    public static string FormatPropertyAccessors(bool hasGetter, bool hasSetter, bool isInitOnly)
    {
        if (hasGetter && hasSetter)
        {
            return isInitOnly ? "{ get; init; }" : "{ get; set; }";
        }

        if (hasGetter)
        {
            return "{ get; }";
        }

        return isInitOnly ? "{ init; }" : "{ set; }";
    }

    /// <summary>
    ///     Formats field modifiers (<see langword="const" />, <c>static readonly</c>, <see langword="static" />, or <see langword="readonly" />).
    /// </summary>
    /// <param name="attributes">Field metadata flags.</param>
    /// <returns>Trailing-space modifier prefix or empty string.</returns>
    public static string FormatFieldModifiers(FieldAttributes attributes)
    {
        if (attributes.HasFlag(FieldAttributes.Literal))
        {
            return "const ";
        }

        var isStatic = attributes.HasFlag(FieldAttributes.Static);
        var isReadOnly = attributes.HasFlag(FieldAttributes.InitOnly);
        return (isStatic, isReadOnly) switch
        {
            (true, true) => "static readonly ",
            (true, false) => "static ",
            (false, true) => "readonly ",
            (false, false) => string.Empty,
        };
    }

    /// <summary>
    ///     Formats the XML documentation ID parameter list suffix, returning empty string for zero parameters.
    /// </summary>
    /// <param name="parameterTypes">Decoded signature parameter types.</param>
    /// <returns>Parenthesized comma-separated doc ID parameter list or empty string.</returns>
    public static string FormatDocIdParameterSuffix(ImmutableArray<DecodedTypeInfo> parameterTypes)
    {
        if (parameterTypes.Length == 0)
        {
            return string.Empty;
        }

        var docIds = new List<string>(parameterTypes.Length);
        foreach (var paramType in parameterTypes)
        {
            docIds.Add(paramType.DocIdName);
        }

        return $"({string.Join(',', docIds)})";
    }

    /// <summary>
    ///     Formats one parameter using its decoded signature type, nullable annotations, and metadata parameter row.
    /// </summary>
    private static string FormatSingleParameter(
        MetadataReader reader,
        DecodedTypeInfo paramType,
        Parameter? parameter,
        byte methodNullableContext)
    {
        var modifier = ResolveParameterModifier(reader, paramType, parameter);
        var nullableState = parameter.HasValue
            ? NullableMetadataReader.CreateState(reader, parameter.Value.GetCustomAttributes(), methodNullableContext)
            : NullableMetadataReader.CreateContextOnlyState(methodNullableContext);
        var typeDisplay = NullableMetadataReader.FormatNullableDisplay(paramType, nullableState);
        var paramName = parameter.HasValue ? reader.GetString(parameter.Value.Name) : string.Empty;
        return string.IsNullOrEmpty(paramName)
            ? $"{modifier}{typeDisplay}"
            : $"{modifier}{typeDisplay} {paramName}";
    }

    /// <summary>
    ///     Resolves exact C# parameter modifier prefixes (<see langword="out" />, <c>ref readonly</c>, <see langword="in" />, <see langword="ref" />, <see langword="params" />).
    /// </summary>
    private static string ResolveParameterModifier(
        MetadataReader reader,
        DecodedTypeInfo paramType,
        Parameter? parameter)
    {
        if (paramType.IsByRef)
        {
            return ResolveByRefModifier(reader, parameter);
        }

        if (parameter.HasValue)
        {
            var attrs = parameter.Value.GetCustomAttributes();
            if (MetadataAttributeHelper.HasAttribute(reader, attrs, "System", "ParamArrayAttribute")
                || MetadataAttributeHelper.HasAttribute(reader, attrs, "System.Runtime.CompilerServices", "ParamCollectionAttribute"))
            {
                return "params ";
            }
        }

        return string.Empty;
    }

    /// <summary>
    ///     Distinguishes <see langword="out" />, <c>ref readonly</c>, <see langword="in" />, and <see langword="ref" /> on by-reference parameters.
    /// </summary>
    private static string ResolveByRefModifier(MetadataReader reader, Parameter? parameter)
    {
        if (!parameter.HasValue)
        {
            return "ref ";
        }

        var p = parameter.Value;
        if (p.Attributes.HasFlag(ParameterAttributes.Out) && !p.Attributes.HasFlag(ParameterAttributes.In))
        {
            return "out ";
        }

        var attrs = p.GetCustomAttributes();
        if (MetadataAttributeHelper.HasAttribute(reader, attrs, "System.Runtime.CompilerServices", "RequiresLocationAttribute"))
        {
            return "ref readonly ";
        }

        if (MetadataAttributeHelper.HasAttribute(reader, attrs, "System.Runtime.CompilerServices", "IsReadOnlyAttribute"))
        {
            return "in ";
        }

        return "ref ";
    }
}
