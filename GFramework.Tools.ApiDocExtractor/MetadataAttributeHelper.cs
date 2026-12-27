// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Reflection.Metadata;

namespace GFramework.Tools.ApiDocExtractor;

/// <summary>
///     Shared metadata inspection helpers for custom attributes, generic parameter names, and CLR type paths.
/// </summary>
internal static class MetadataAttributeHelper
{
    /// <summary>
    ///     Checks whether a metadata entity carries <c>System.Runtime.CompilerServices.CompilerGeneratedAttribute</c>.
    /// </summary>
    /// <param name="reader">Metadata reader owning the attribute handles.</param>
    /// <param name="attributes">Custom attribute handle collection on the target entity.</param>
    /// <returns><see langword="true" /> when the compiler-generated attribute is present.</returns>
    public static bool HasCompilerGeneratedAttribute(
        MetadataReader reader,
        CustomAttributeHandleCollection attributes)
    {
        return HasAttribute(reader, attributes, "System.Runtime.CompilerServices", "CompilerGeneratedAttribute");
    }

    /// <summary>
    ///     Checks whether a metadata entity carries a custom attribute with the specified namespace and type name.
    /// </summary>
    /// <param name="reader">Metadata reader owning the attribute handles.</param>
    /// <param name="attributes">Custom attribute handle collection on the target entity.</param>
    /// <param name="expectedNamespace">Expected attribute namespace.</param>
    /// <param name="expectedName">Expected attribute type name.</param>
    /// <returns><see langword="true" /> when a matching attribute is present.</returns>
    public static bool HasAttribute(
        MetadataReader reader,
        CustomAttributeHandleCollection attributes,
        string expectedNamespace,
        string expectedName)
    {
        return TryGetAttribute(reader, attributes, expectedNamespace, expectedName, out _);
    }

    /// <summary>
    ///     Attempts to locate the first custom attribute matching the specified namespace and type name.
    /// </summary>
    /// <param name="reader">Metadata reader owning the attribute handles.</param>
    /// <param name="attributes">Custom attribute handle collection on the target entity.</param>
    /// <param name="expectedNamespace">Expected attribute namespace.</param>
    /// <param name="expectedName">Expected attribute type name.</param>
    /// <param name="attribute">Matched <see cref="CustomAttribute" /> when found.</param>
    /// <returns><see langword="true" /> when a matching attribute is found; otherwise <see langword="false" />.</returns>
    public static bool TryGetAttribute(
        MetadataReader reader,
        CustomAttributeHandleCollection attributes,
        string expectedNamespace,
        string expectedName,
        out CustomAttribute attribute)
    {
        foreach (var attributeHandle in attributes)
        {
            var candidate = reader.GetCustomAttribute(attributeHandle);
            if (IsAttributeType(reader, candidate.Constructor, expectedNamespace, expectedName))
            {
                attribute = candidate;
                return true;
            }
        }

        attribute = default;
        return false;
    }

    /// <summary>
    ///     Reads generic parameter names ordered by their CLR generic parameter index.
    /// </summary>
    /// <param name="reader">Metadata reader owning the generic parameter handles.</param>
    /// <param name="handles">Generic parameter handle collection.</param>
    /// <returns>Ordered list of generic parameter names.</returns>
    public static IReadOnlyList<string> GetGenericParameterNames(
        MetadataReader reader,
        GenericParameterHandleCollection handles)
    {
        return GetGenericParameters(reader, handles).Names;
    }

    /// <summary>
    ///     Reads generic parameter names and value-type constraint flags ordered by their CLR generic parameter index.
    /// </summary>
    /// <param name="reader">Metadata reader owning the generic parameter handles.</param>
    /// <param name="handles">Generic parameter handle collection.</param>
    /// <returns>Ordered lists of generic parameter names and <c>NotNullableValueTypeConstraint</c> flags.</returns>
    public static (IReadOnlyList<string> Names, IReadOnlyList<bool> IsValueTypeConstraints) GetGenericParameters(
        MetadataReader reader,
        GenericParameterHandleCollection handles)
    {
        if (handles.Count == 0)
        {
            return ([], []);
        }

        var entries = new List<(int Index, string Name, bool IsValueType)>(handles.Count);
        foreach (var handle in handles)
        {
            var gp = reader.GetGenericParameter(handle);
            var isValueType = gp.Attributes.HasFlag(GenericParameterAttributes.NotNullableValueTypeConstraint);
            entries.Add((gp.Index, reader.GetString(gp.Name), isValueType));
        }

        entries.Sort(static (left, right) => left.Index.CompareTo(right.Index));

        var names = new List<string>(entries.Count);
        var isValueTypes = new List<bool>(entries.Count);
        foreach (var entry in entries)
        {
            names.Add(entry.Name);
            isValueTypes.Add(entry.IsValueType);
        }

        return (names, isValueTypes);
    }

    /// <summary>
    ///     Removes a trailing CLR generic arity suffix (such as <c>`1</c>) from a metadata type name segment.
    /// </summary>
    /// <param name="metadataName">Raw CLR metadata type name segment.</param>
    /// <returns>Type name without its trailing generic arity suffix.</returns>
    public static string StripGenericArity(string metadataName)
    {
        return TrySplitGenericArity(metadataName, out var baseName, out _) ? baseName : metadataName;
    }

    /// <summary>
    ///     Splits a CLR metadata type name segment into its base name and parsed generic arity when present.
    /// </summary>
    /// <param name="segment">Raw CLR metadata segment.</param>
    /// <param name="baseName">Segment prefix before the trailing backtick.</param>
    /// <param name="arity">Parsed positive generic arity count.</param>
    /// <returns><see langword="true" /> when a valid <c>`N</c> arity suffix was found.</returns>
    public static bool TrySplitGenericArity(string segment, out string baseName, out int arity)
    {
        var tickIndex = segment.LastIndexOf('`');
        if (tickIndex > 0 && tickIndex < segment.Length - 1)
        {
            var aritySpan = segment.AsSpan(tickIndex + 1);
            if (int.TryParse(aritySpan, NumberStyles.Integer, CultureInfo.InvariantCulture, out arity) && arity > 0)
            {
                baseName = segment[..tickIndex];
                return true;
            }
        }

        baseName = segment;
        arity = 0;
        return false;
    }

    /// <summary>
    ///     Collects the enclosing type definition chain from outermost type to innermost target type.
    /// </summary>
    /// <param name="reader">Metadata reader owning the type definition handles.</param>
    /// <param name="handle">Target type definition handle.</param>
    /// <returns>Ordered chain ending with <paramref name="handle" />.</returns>
    public static IReadOnlyList<TypeDefinitionHandle> GetTypeDefinitionChain(
        MetadataReader reader,
        TypeDefinitionHandle handle)
    {
        var chain = new List<TypeDefinitionHandle>();
        var current = handle;

        while (!current.IsNil)
        {
            chain.Add(current);
            var typeDef = reader.GetTypeDefinition(current);
            current = typeDef.IsNested ? typeDef.GetDeclaringType() : default;
        }

        chain.Reverse();
        return chain;
    }

    /// <summary>
    ///     Resolves namespace, XML doc body, raw type path, and stripped display path for a <see cref="TypeDefinitionHandle" />.
    /// </summary>
    /// <param name="reader">Metadata reader owning the handle.</param>
    /// <param name="handle">Type definition handle to resolve.</param>
    /// <returns>Resolved naming components.</returns>
    public static (string Namespace, string DocIdBody, string RawTypePath, string StrippedTypePath) GetTypeDefinitionNames(
        MetadataReader reader,
        TypeDefinitionHandle handle)
    {
        var chain = GetTypeDefinitionChain(reader, handle);
        var outermost = reader.GetTypeDefinition(chain[0]);
        var ns = reader.GetString(outermost.Namespace);

        var rawSegments = new List<string>(chain.Count);
        var strippedSegments = new List<string>(chain.Count);
        foreach (var item in chain)
        {
            var rawName = reader.GetString(reader.GetTypeDefinition(item).Name);
            rawSegments.Add(rawName);
            strippedSegments.Add(StripGenericArity(rawName));
        }

        var rawTypePath = string.Join('.', rawSegments);
        var strippedTypePath = string.Join('.', strippedSegments);
        var docIdBody = string.IsNullOrEmpty(ns) ? rawTypePath : $"{ns}.{rawTypePath}";
        return (ns, docIdBody, rawTypePath, strippedTypePath);
    }

    /// <summary>
    ///     Resolves namespace, XML doc body, raw type path, and stripped display path for a <see cref="TypeReferenceHandle" />.
    /// </summary>
    /// <param name="reader">Metadata reader owning the handle.</param>
    /// <param name="handle">Type reference handle to resolve.</param>
    /// <returns>Resolved naming components.</returns>
    public static (string Namespace, string DocIdBody, string RawTypePath, string StrippedTypePath) GetTypeReferenceNames(
        MetadataReader reader,
        TypeReferenceHandle handle)
    {
        var chain = new List<TypeReference>();
        var current = handle;

        while (!current.IsNil)
        {
            var typeRef = reader.GetTypeReference(current);
            chain.Add(typeRef);
            current = typeRef.ResolutionScope.Kind == HandleKind.TypeReference
                ? (TypeReferenceHandle)typeRef.ResolutionScope
                : default;
        }

        chain.Reverse();
        var ns = reader.GetString(chain[0].Namespace);

        var rawSegments = new List<string>(chain.Count);
        var strippedSegments = new List<string>(chain.Count);
        foreach (var typeRef in chain)
        {
            var rawName = reader.GetString(typeRef.Name);
            rawSegments.Add(rawName);
            strippedSegments.Add(StripGenericArity(rawName));
        }

        var rawTypePath = string.Join('.', rawSegments);
        var strippedTypePath = string.Join('.', strippedSegments);
        var docIdBody = string.IsNullOrEmpty(ns) ? rawTypePath : $"{ns}.{rawTypePath}";
        return (ns, docIdBody, rawTypePath, strippedTypePath);
    }

    /// <summary>
    ///     Resolves the fully qualified CLR metadata name for a <see cref="TypeDefinitionHandle" /> or
    ///     <see cref="TypeReferenceHandle" />, returning an empty string for other handles.
    /// </summary>
    /// <param name="reader">Metadata reader owning the entity handle.</param>
    /// <param name="handle">Type entity handle to inspect.</param>
    /// <returns>Fully qualified CLR metadata name or empty string.</returns>
    public static string GetEntityTypeFullName(MetadataReader reader, EntityHandle handle)
    {
        if (handle.IsNil)
        {
            return string.Empty;
        }

        return handle.Kind switch
        {
            HandleKind.TypeDefinition => GetTypeDefinitionNames(reader, (TypeDefinitionHandle)handle).DocIdBody,
            HandleKind.TypeReference => GetTypeReferenceNames(reader, (TypeReferenceHandle)handle).DocIdBody,
            _ => string.Empty,
        };
    }

    /// <summary>
    ///     Determines whether a custom attribute constructor belongs to the expected attribute type.
    /// </summary>
    /// <param name="reader">Metadata reader owning the constructor handle.</param>
    /// <param name="constructorHandle">Custom attribute constructor handle.</param>
    /// <param name="expectedNamespace">Expected attribute namespace.</param>
    /// <param name="expectedName">Expected attribute type name.</param>
    /// <returns><see langword="true" /> when the constructor's declaring type matches.</returns>
    private static bool IsAttributeType(
        MetadataReader reader,
        EntityHandle constructorHandle,
        string expectedNamespace,
        string expectedName)
    {
        EntityHandle typeHandle = constructorHandle.Kind switch
        {
            HandleKind.MemberReference => reader.GetMemberReference((MemberReferenceHandle)constructorHandle).Parent,
            HandleKind.MethodDefinition => reader.GetMethodDefinition((MethodDefinitionHandle)constructorHandle).GetDeclaringType(),
            _ => default,
        };

        if (typeHandle.Kind == HandleKind.TypeReference)
        {
            var typeRef = reader.GetTypeReference((TypeReferenceHandle)typeHandle);
            return reader.StringComparer.Equals(typeRef.Namespace, expectedNamespace)
                && reader.StringComparer.Equals(typeRef.Name, expectedName);
        }

        if (typeHandle.Kind == HandleKind.TypeDefinition)
        {
            var typeDef = reader.GetTypeDefinition((TypeDefinitionHandle)typeHandle);
            return reader.StringComparer.Equals(typeDef.Namespace, expectedNamespace)
                && reader.StringComparer.Equals(typeDef.Name, expectedName);
        }

        return false;
    }
}
