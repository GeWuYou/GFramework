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
    /// <param name="typeParamIsValueTypes">Ordered value-type constraint flags matching <paramref name="typeParams" />.</param>
    /// <param name="typeNullableContext">Resolved <c>NullableContextAttribute</c> byte for the declaring type chain.</param>
    /// <param name="provider">Signature type provider instance.</param>
    /// <returns>Deterministically sorted list of visible member metadata entries.</returns>
    public static IReadOnlyList<MemberApiMetadata> ExtractMembers(
        MetadataReader reader,
        TypeDefinition typeDef,
        string typeDocBody,
        string simpleTypeName,
        string typeKind,
        IReadOnlyList<string> typeParams,
        IReadOnlyList<bool> typeParamIsValueTypes,
        byte typeNullableContext,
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
            typeParamIsValueTypes,
            typeNullableContext,
            includeProtected,
            new GenericContext(typeParams, [], typeParamIsValueTypes, []),
            provider);
        var members = new List<MemberApiMetadata>();

        ExtractMethodsAndConstructors(context, members);
        ExtractProperties(context, members);
        ExtractEvents(context, members);
        ExtractFields(context, members);

        members.Sort(MemberVisibilityFilter.CompareMembers);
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
            if (!MemberVisibilityFilter.IsMethodCandidate(ctx.Reader, methodDef, ctx.IncludeProtected, out var methodName))
            {
                continue;
            }

            var (methodTypeParams, methodParamIsValueTypes) = MetadataAttributeHelper.GetGenericParameters(
                ctx.Reader,
                methodDef.GetGenericParameters());
            var genericContext = new GenericContext(
                ctx.TypeParams,
                methodTypeParams,
                ctx.TypeParamIsValueTypes,
                methodParamIsValueTypes);
            var methodNullableContext = NullableMetadataReader.ReadMethodNullableContext(
                ctx.Reader,
                methodDef,
                ctx.TypeNullableContext);
            var signature = methodDef.DecodeSignature(ctx.Provider, genericContext);
            var parameterMap = MemberSignatureFormatter.BuildParameterMap(ctx.Reader, methodDef);

            var formattedParams = MemberSignatureFormatter.FormatParameterList(
                ctx.Reader,
                signature.ParameterTypes,
                parameterMap,
                methodNullableContext);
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
                formattedParams,
                methodNullableContext);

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
            var propAttrs = propDef.GetCustomAttributes();
            if (MetadataAttributeHelper.HasCompilerGeneratedAttribute(ctx.Reader, propAttrs))
            {
                continue;
            }

            var accessors = propDef.GetAccessors();
            var hasVisibleGetter = MemberVisibilityFilter.IsAccessorVisible(
                ctx.Reader,
                accessors.Getter,
                ctx.IncludeProtected,
                out var getterDef);
            var hasVisibleSetter = MemberVisibilityFilter.IsAccessorVisible(
                ctx.Reader,
                accessors.Setter,
                ctx.IncludeProtected,
                out var setterDef);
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
            var propNullableState = NullableMetadataReader.CreateState(
                ctx.Reader,
                propAttrs,
                ctx.TypeNullableContext);
            MethodDefinition? nullableGetter = hasVisibleGetter ? getterDef : null;
            var propTypeDisplay = MemberSignatureFormatter.FormatPropertyReturnType(
                ctx.Reader,
                propSignature.ReturnType,
                propNullableState,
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
            var eventAttrs = eventDef.GetCustomAttributes();
            if (MetadataAttributeHelper.HasCompilerGeneratedAttribute(ctx.Reader, eventAttrs))
            {
                continue;
            }

            var accessors = eventDef.GetAccessors();
            var isVisible = MemberVisibilityFilter.IsAccessorVisible(ctx.Reader, accessors.Adder, ctx.IncludeProtected, out _)
                || MemberVisibilityFilter.IsAccessorVisible(ctx.Reader, accessors.Remover, ctx.IncludeProtected, out _);
            if (!isVisible)
            {
                continue;
            }

            var eventName = ctx.Reader.GetString(eventDef.Name);
            var eventType = ctx.Provider.DecodeEntityHandle(ctx.Reader, eventDef.Type, ctx.TypeGenericContext);
            var eventNullableState = NullableMetadataReader.CreateState(
                ctx.Reader,
                eventAttrs,
                ctx.TypeNullableContext);
            var eventTypeDisplay = NullableMetadataReader.FormatNullableDisplay(eventType, eventNullableState);
            members.Add(new MemberApiMetadata(
                $"E:{ctx.TypeDocBody}.{eventName}",
                "event",
                $"event {eventTypeDisplay} {eventName}"));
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
            var fieldAttrs = fieldDef.GetCustomAttributes();
            if (!MemberVisibilityFilter.IsFieldVisible(fieldDef.Attributes, ctx.IncludeProtected)
                || fieldDef.Attributes.HasFlag(FieldAttributes.SpecialName)
                || fieldDef.Attributes.HasFlag(FieldAttributes.RTSpecialName)
                || MetadataAttributeHelper.HasCompilerGeneratedAttribute(ctx.Reader, fieldAttrs))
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
            var fieldNullableState = NullableMetadataReader.CreateState(
                ctx.Reader,
                fieldAttrs,
                ctx.TypeNullableContext);
            var fieldTypeDisplay = NullableMetadataReader.FormatNullableDisplay(fieldType, fieldNullableState);
            var prefix = MemberSignatureFormatter.FormatFieldModifiers(fieldDef.Attributes);
            members.Add(new MemberApiMetadata(docId, "field", $"{prefix}{fieldTypeDisplay} {fieldName}"));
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

        var accessorNullableContext = NullableMetadataReader.ReadMethodNullableContext(
            ctx.Reader,
            parameterSourceAccessor,
            ctx.TypeNullableContext);
        var parameterMap = MemberSignatureFormatter.BuildParameterMap(ctx.Reader, parameterSourceAccessor);
        var formattedParams = MemberSignatureFormatter.FormatParameterList(
            ctx.Reader,
            indexerParamTypes,
            parameterMap,
            accessorNullableContext);
        var paramsSuffix = MemberSignatureFormatter.FormatDocIdParameterSuffix(indexerParamTypes);
        return new MemberApiMetadata(
            $"P:{ctx.TypeDocBody}.{propName}{paramsSuffix}",
            "property",
            $"{propTypeDisplay} this[{formattedParams}] {accessorBlock}");
    }
}
