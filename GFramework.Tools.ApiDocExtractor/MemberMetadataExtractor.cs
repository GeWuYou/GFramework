// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Extracts visible constructors, properties, methods, events, and fields from a CLR type definition.
/// </summary>
internal static class MemberMetadataExtractor
{
    /// <summary>
    ///     Extracts all visible members of a type in deterministic API documentation order.
    /// </summary>
    /// <param name="reader">Metadata reader owning the type definition.</param>
    /// <param name="typeDef">Target type definition.</param>
    /// <param name="typeDocBody">Type XML documentation ID body without the <c>T:</c> prefix.</param>
    /// <param name="simpleTypeName">Unqualified type name without generic arity, used for constructor signatures.</param>
    /// <param name="typeKind">Normalized C# type kind (for example <see langword="class" />, <c>sealed class</c>, or <see langword="enum" />).</param>
    /// <param name="typeParams">Ordered generic type parameter names for the declaring type chain.</param>
    /// <param name="provider">Signature type provider instance.</param>
    /// <returns>Deterministically sorted list of visible member metadata entries.</returns>
    public static IReadOnlyList<MemberApiMetadata> ExtractMembers(
        MetadataReader reader,
        TypeDefinition typeDef,
        string typeDocBody,
        string simpleTypeName,
        string typeKind,
        IReadOnlyList<string> typeParams,
        SignatureTypeProvider provider)
    {
        // Delegate types only declare CLR runtime plumbing (.ctor, Invoke, BeginInvoke, EndInvoke).
        if (string.Equals(typeKind, "delegate", StringComparison.Ordinal))
        {
            return [];
        }

        var includeProtected = string.Equals(typeKind, "class", StringComparison.Ordinal)
            || string.Equals(typeKind, "abstract class", StringComparison.Ordinal);
        var context = new MemberExtractionContext(
            reader,
            typeDef,
            typeDocBody,
            simpleTypeName,
            typeKind,
            typeParams,
            includeProtected,
            new GenericContext(typeParams, []),
            provider);
        var members = new List<MemberApiMetadata>();

        ExtractMethodsAndConstructors(context, members);
        ExtractProperties(context, members);
        ExtractEvents(context, members);
        ExtractFields(context, members);

        members.Sort(CompareMembers);
        return members;
    }

    /// <summary>
    ///     Extracts visible constructors and methods declared directly on the target type.
    /// </summary>
    private static void ExtractMethodsAndConstructors(MemberExtractionContext ctx, List<MemberApiMetadata> members)
    {
        foreach (var methodHandle in ctx.TypeDef.GetMethods())
        {
            var methodDef = ctx.Reader.GetMethodDefinition(methodHandle);
            if (!IsMethodCandidate(ctx.Reader, methodDef, ctx.IncludeProtected, out var methodName))
            {
                continue;
            }

            var methodTypeParams = MetadataAttributeHelper.GetGenericParameterNames(
                ctx.Reader,
                methodDef.GetGenericParameters());
            var genericContext = new GenericContext(ctx.TypeParams, methodTypeParams);
            var signature = methodDef.DecodeSignature(ctx.Provider, genericContext);
            var parameterMap = MemberSignatureFormatter.BuildParameterMap(ctx.Reader, methodDef);

            var formattedParams = MemberSignatureFormatter.FormatParameterList(
                ctx.Reader,
                signature.ParameterTypes,
                parameterMap);
            var docId = MemberSignatureFormatter.BuildMethodDocId(
                ctx.TypeDocBody,
                methodName,
                methodTypeParams.Count,
                signature);
            var kind = string.Equals(methodName, ".ctor", StringComparison.Ordinal) ? "constructor" : "method";
            var displaySignature = MemberSignatureFormatter.BuildMethodSignature(
                ctx.Reader,
                ctx.SimpleTypeName,
                methodName,
                methodTypeParams,
                signature,
                parameterMap,
                formattedParams);

            members.Add(new MemberApiMetadata(docId, kind, displaySignature));
        }
    }

    /// <summary>
    ///     Extracts visible properties and indexers declared directly on the target type.
    /// </summary>
    private static void ExtractProperties(MemberExtractionContext ctx, List<MemberApiMetadata> members)
    {
        foreach (var propHandle in ctx.TypeDef.GetProperties())
        {
            var propDef = ctx.Reader.GetPropertyDefinition(propHandle);
            if (MetadataAttributeHelper.HasCompilerGeneratedAttribute(ctx.Reader, propDef.GetCustomAttributes()))
            {
                continue;
            }

            var accessors = propDef.GetAccessors();
            var hasVisibleGetter = IsAccessorVisible(ctx.Reader, accessors.Getter, ctx.IncludeProtected, out var getterDef);
            var hasVisibleSetter = IsAccessorVisible(ctx.Reader, accessors.Setter, ctx.IncludeProtected, out var setterDef);
            if (!hasVisibleGetter && !hasVisibleSetter)
            {
                continue;
            }

            var isInitOnly = hasVisibleSetter
                && setterDef.DecodeSignature(ctx.Provider, ctx.TypeGenericContext).ReturnType.IsExternalInit;
            var propSignature = propDef.DecodeSignature(ctx.Provider, ctx.TypeGenericContext);
            var propName = ctx.Reader.GetString(propDef.Name);
            var accessorBlock = MemberSignatureFormatter.FormatPropertyAccessors(
                hasVisibleGetter,
                hasVisibleSetter,
                isInitOnly);
            MethodDefinition? nullableGetter = hasVisibleGetter ? getterDef : null;
            var propTypeDisplay = MemberSignatureFormatter.FormatPropertyReturnType(
                ctx.Reader,
                propSignature.ReturnType,
                nullableGetter);

            members.Add(BuildPropertyMember(
                ctx,
                propName,
                propTypeDisplay,
                accessorBlock,
                propSignature.ParameterTypes,
                hasVisibleGetter ? getterDef : setterDef));
        }
    }

    /// <summary>
    ///     Extracts visible events declared directly on the target type.
    /// </summary>
    private static void ExtractEvents(MemberExtractionContext ctx, List<MemberApiMetadata> members)
    {
        foreach (var eventHandle in ctx.TypeDef.GetEvents())
        {
            var eventDef = ctx.Reader.GetEventDefinition(eventHandle);
            if (MetadataAttributeHelper.HasCompilerGeneratedAttribute(ctx.Reader, eventDef.GetCustomAttributes()))
            {
                continue;
            }

            var accessors = eventDef.GetAccessors();
            var isVisible = IsAccessorVisible(ctx.Reader, accessors.Adder, ctx.IncludeProtected, out _)
                || IsAccessorVisible(ctx.Reader, accessors.Remover, ctx.IncludeProtected, out _);
            if (!isVisible)
            {
                continue;
            }

            var eventName = ctx.Reader.GetString(eventDef.Name);
            var eventType = ctx.Provider.DecodeEntityHandle(ctx.Reader, eventDef.Type, ctx.TypeGenericContext);
            members.Add(new MemberApiMetadata(
                $"E:{ctx.TypeDocBody}.{eventName}",
                "event",
                $"event {eventType.DisplayName} {eventName}"));
        }
    }

    /// <summary>
    ///     Extracts visible fields and enum members declared directly on the target type.
    /// </summary>
    private static void ExtractFields(MemberExtractionContext ctx, List<MemberApiMetadata> members)
    {
        var isEnum = string.Equals(ctx.TypeKind, "enum", StringComparison.Ordinal);
        foreach (var fieldHandle in ctx.TypeDef.GetFields())
        {
            var fieldDef = ctx.Reader.GetFieldDefinition(fieldHandle);
            if (!IsFieldVisible(fieldDef.Attributes, ctx.IncludeProtected)
                || fieldDef.Attributes.HasFlag(FieldAttributes.SpecialName)
                || fieldDef.Attributes.HasFlag(FieldAttributes.RTSpecialName)
                || MetadataAttributeHelper.HasCompilerGeneratedAttribute(ctx.Reader, fieldDef.GetCustomAttributes()))
            {
                continue;
            }

            var fieldName = ctx.Reader.GetString(fieldDef.Name);
            var docId = $"F:{ctx.TypeDocBody}.{fieldName}";
            if (isEnum)
            {
                members.Add(new MemberApiMetadata(docId, "field", fieldName));
                continue;
            }

            var fieldType = fieldDef.DecodeSignature(ctx.Provider, ctx.TypeGenericContext);
            var prefix = MemberSignatureFormatter.FormatFieldModifiers(fieldDef.Attributes);
            members.Add(new MemberApiMetadata(docId, "field", $"{prefix}{fieldType.DisplayName} {fieldName}"));
        }
    }

    /// <summary>
    ///     Builds a <see cref="MemberApiMetadata" /> entry for a standard property or indexer.
    /// </summary>
    private static MemberApiMetadata BuildPropertyMember(
        MemberExtractionContext ctx,
        string propName,
        string propTypeDisplay,
        string accessorBlock,
        ImmutableArray<DecodedTypeInfo> indexerParamTypes,
        MethodDefinition parameterSourceAccessor)
    {
        if (indexerParamTypes.Length == 0)
        {
            return new MemberApiMetadata(
                $"P:{ctx.TypeDocBody}.{propName}",
                "property",
                $"{propTypeDisplay} {propName} {accessorBlock}");
        }

        var parameterMap = MemberSignatureFormatter.BuildParameterMap(ctx.Reader, parameterSourceAccessor);
        var formattedParams = MemberSignatureFormatter.FormatParameterList(ctx.Reader, indexerParamTypes, parameterMap);
        var paramsSuffix = MemberSignatureFormatter.FormatDocIdParameterSuffix(indexerParamTypes);
        return new MemberApiMetadata(
            $"P:{ctx.TypeDocBody}.{propName}{paramsSuffix}",
            "property",
            $"{propTypeDisplay} this[{formattedParams}] {accessorBlock}");
    }

    /// <summary>
    ///     Checks whether a method definition passes visibility and special-name filters.
    /// </summary>
    private static bool IsMethodCandidate(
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
    private static bool IsMethodVisible(MethodAttributes attributes, bool includeProtected)
    {
        var access = attributes & MethodAttributes.MemberAccessMask;
        return access == MethodAttributes.Public
            || (includeProtected && access is MethodAttributes.Family or MethodAttributes.FamORAssem);
    }

    /// <summary>
    ///     Evaluates whether a property or event accessor handle exists and is visible.
    /// </summary>
    private static bool IsAccessorVisible(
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
    private static bool IsFieldVisible(FieldAttributes attributes, bool includeProtected)
    {
        var access = attributes & FieldAttributes.FieldAccessMask;
        return access == FieldAttributes.Public
            || (includeProtected && access is FieldAttributes.Family or FieldAttributes.FamORAssem);
    }

    /// <summary>
    ///     Deterministically orders members by kind, signature, and XML documentation ID.
    /// </summary>
    private static int CompareMembers(MemberApiMetadata left, MemberApiMetadata right)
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
