// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GFramework.Tools.ApiDocExtractor.Tests;

/// <summary>
///     Unit tests verifying pure PE metadata extraction, visibility filtering, signature formatting,
///     and XML documentation ID generation.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class AssemblyMetadataExtractorTests
{
    private const string FixtureNamespace = "GFramework.Tools.ApiDocExtractor.Tests";
    private const string FixtureDocPrefix = $"{FixtureNamespace}.VisibilityAndModifierFixture";

    private AssemblyApiMetadata _extracted = null!;

    /// <summary>
    ///     Extracts metadata once from this test assembly before running assertions.
    /// </summary>
    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _extracted = AssemblyMetadataExtractor.Extract(typeof(VisibilityAndModifierFixture).Assembly.Location);
    }

    /// <summary>
    ///     Verifies visible top-level and nested types are included while internal, private, and nested-in-internal types are excluded.
    /// </summary>
    [Test]
    public void Extract_Should_FilterTypeVisibilityAccurately()
    {
        var docIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var type in _extracted.Types)
        {
            docIds.Add(type.DocId);
        }

        Assert.Multiple(() =>
        {
            Assert.That(_extracted.AssemblyName, Is.EqualTo("GFramework.Tools.ApiDocExtractor.Tests"));
            Assert.That(docIds, Does.Contain($"T:{FixtureDocPrefix}"));
            Assert.That(docIds, Does.Contain($"T:{FixtureDocPrefix}.PublicNestedClass"));
            Assert.That(docIds, Does.Contain($"T:{FixtureDocPrefix}.ProtectedNestedClass"));
            Assert.That(docIds, Does.Contain($"T:{FixtureNamespace}.SealedFixture"));
            Assert.That(docIds, Does.Contain($"T:{FixtureNamespace}.ReadOnlyPoint"));
            Assert.That(docIds, Does.Contain($"T:{FixtureNamespace}.ISampleService"));
            Assert.That(docIds, Does.Contain($"T:{FixtureNamespace}.SampleMode"));
            Assert.That(docIds, Does.Contain($"T:{FixtureNamespace}.SampleCallback"));

            Assert.That(docIds, Does.Not.Contain($"T:{typeof(HiddenInternalFixture).FullName}"));
            Assert.That(docIds, Does.Not.Contain($"T:{FixtureNamespace}.HiddenInternalFixture.PublicNestedInsideInternal"));
            Assert.That(docIds, Does.Not.Contain($"T:{FixtureDocPrefix}.HiddenNestedClass"));
            Assert.That(docIds, Does.Not.Contain($"T:{FixtureDocPrefix}.PrivateNestedClass"));
        });
    }

    /// <summary>
    ///     Verifies type kinds, declarations, and enum member signatures are classified accurately.
    /// </summary>
    [Test]
    public void Extract_Should_ClassifyTypeKindsAndDeclarations()
    {
        var baseType = FindType($"T:{FixtureDocPrefix}");
        var nestedPublic = FindType($"T:{FixtureDocPrefix}.PublicNestedClass");
        var nestedProtected = FindType($"T:{FixtureDocPrefix}.ProtectedNestedClass");
        var sealedType = FindType($"T:{FixtureNamespace}.SealedFixture");
        var structType = FindType($"T:{FixtureNamespace}.ReadOnlyPoint");
        var ifaceType = FindType($"T:{FixtureNamespace}.ISampleService");
        var enumType = FindType($"T:{FixtureNamespace}.SampleMode");
        var delegateType = FindType($"T:{FixtureNamespace}.SampleCallback");

        Assert.Multiple(() =>
        {
            Assert.That(baseType.Kind, Is.EqualTo("class"));
            Assert.That(baseType.Declaration, Is.EqualTo("public class VisibilityAndModifierFixture"));
            Assert.That(nestedPublic.Declaration, Is.EqualTo("public sealed class VisibilityAndModifierFixture.PublicNestedClass"));
            Assert.That(nestedProtected.Declaration, Is.EqualTo("protected class VisibilityAndModifierFixture.ProtectedNestedClass"));
            Assert.That(sealedType.Kind, Is.EqualTo("sealed class"));
            Assert.That(sealedType.Declaration, Is.EqualTo("public sealed class SealedFixture"));
            Assert.That(structType.Kind, Is.EqualTo("readonly struct"));
            Assert.That(structType.Declaration, Is.EqualTo("public readonly struct ReadOnlyPoint"));
            Assert.That(ifaceType.Kind, Is.EqualTo("interface"));
            Assert.That(ifaceType.Declaration, Is.EqualTo("public interface ISampleService"));
            Assert.That(enumType.Kind, Is.EqualTo("enum"));
            Assert.That(enumType.Declaration, Is.EqualTo("public enum SampleMode"));
            Assert.That(delegateType.Kind, Is.EqualTo("delegate"));
            Assert.That(delegateType.Declaration, Is.EqualTo("public delegate void SampleCallback(int value)"));
        });

        AssertEnumMembers(enumType);
    }

    /// <summary>
    ///     Verifies exact <see langword="out" />, <see langword="in" />, <see langword="ref" />, <c>ref readonly</c>, <see langword="params" />, generic,
    ///     and nullable parameter signatures alongside canonical XML documentation IDs.
    /// </summary>
    [Test]
    public void Extract_Should_PreserveExactParameterModifiersAndXmlDocIds()
    {
        var fixture = FindType($"T:{FixtureDocPrefix}");
        var members = IndexMembersByDocId(fixture);

        Assert.Multiple(() =>
        {
            AssertMember(
                members,
                $"M:{FixtureDocPrefix}.TryGet(System.String,System.String@)",
                "method",
                "bool TryGet(string key, out string text)");
            AssertMember(
                members,
                $"M:{FixtureDocPrefix}.AcceptIn(System.Int32@)",
                "method",
                "int AcceptIn(in int count)");
            AssertMember(
                members,
                $"M:{FixtureDocPrefix}.Increment(System.Int32@)",
                "method",
                "void Increment(ref int counter)");
            AssertMember(
                members,
                $"M:{FixtureDocPrefix}.ReadOnlyRef(System.Int32@)",
                "method",
                "int ReadOnlyRef(ref readonly int value)");
            AssertMember(
                members,
                $"M:{FixtureDocPrefix}.CountItems(System.String[])",
                "method",
                "int CountItems(params string[] items)");
            AssertMember(
                members,
                $"M:{FixtureDocPrefix}.Echo``1(``0)",
                "method",
                "T Echo<T>(T value)");
            AssertMember(
                members,
                $"M:{FixtureDocPrefix}.LookupOptional(System.Collections.Generic.IReadOnlyList{{System.String}})",
                "method",
                "int? LookupOptional(IReadOnlyList<string> keys)");
        });
    }

    /// <summary>
    ///     Verifies constructors, init-only properties, private-setter properties, indexers, events, fields, and operators.
    /// </summary>
    [Test]
    public void Extract_Should_FormatPropertiesIndexersEventsFieldsAndOperators()
    {
        var fixture = FindType($"T:{FixtureDocPrefix}");
        var members = IndexMembersByDocId(fixture);
        var point = FindType($"T:{FixtureNamespace}.ReadOnlyPoint");
        var pointMembers = IndexMembersByDocId(point);

        Assert.Multiple(() =>
        {
            AssertMember(members, $"M:{FixtureDocPrefix}.#ctor(System.String)", "constructor", "VisibilityAndModifierFixture(string id)");
            AssertMember(members, $"M:{FixtureDocPrefix}.#ctor", "constructor", "VisibilityAndModifierFixture()");
            AssertMember(members, $"P:{FixtureDocPrefix}.Id", "property", "string Id { get; init; }");
            AssertMember(members, $"P:{FixtureDocPrefix}.Label", "property", "string Label { get; }");
            AssertMember(members, $"P:{FixtureDocPrefix}.ProtectedNote", "property", "string ProtectedNote { get; }");
            AssertMember(members, $"P:{FixtureDocPrefix}.Item(System.Int32)", "property", "int this[int index] { get; }");
            AssertMember(members, $"E:{FixtureDocPrefix}.Changed", "event", "event EventHandler? Changed");
            AssertMember(members, $"E:{FixtureDocPrefix}.ProtectedChanged", "event", "event EventHandler? ProtectedChanged");
            AssertMember(members, $"F:{FixtureDocPrefix}.DefaultValue", "field", "const int DefaultValue");
            AssertMember(members, $"F:{FixtureDocPrefix}.DefaultTag", "field", "static readonly string DefaultTag");
            AssertMember(members, $"F:{FixtureDocPrefix}.ProtectedSeed", "field", "static readonly int ProtectedSeed");

            AssertMember(
                pointMembers,
                $"M:{FixtureNamespace}.ReadOnlyPoint.op_Addition({FixtureNamespace}.ReadOnlyPoint,{FixtureNamespace}.ReadOnlyPoint)",
                "method",
                "ReadOnlyPoint operator +(ReadOnlyPoint left, ReadOnlyPoint right)");
            AssertMember(
                pointMembers,
                $"M:{FixtureNamespace}.ReadOnlyPoint.op_Explicit({FixtureNamespace}.ReadOnlyPoint)~System.Int32",
                "method",
                "explicit operator int(ReadOnlyPoint point)");
        });
    }

    /// <summary>
    ///     Verifies internal, private, and private-protected members are excluded, and protected members on sealed types are excluded.
    /// </summary>
    [Test]
    public void Extract_Should_ExcludeHiddenMembersAndProtectedMembersOnSealedTypes()
    {
        var fixtureMembers = IndexMembersByDocId(FindType($"T:{FixtureDocPrefix}"));
        var sealedMembers = IndexMembersByDocId(FindType($"T:{FixtureNamespace}.SealedFixture"));

        Assert.Multiple(() =>
        {
            Assert.That(fixtureMembers.ContainsKey($"M:{FixtureDocPrefix}.ProtectedAction"), Is.True);
            Assert.That(fixtureMembers.ContainsKey($"M:{FixtureDocPrefix}.ProtectedInternalAction"), Is.True);
            Assert.That(fixtureMembers.ContainsKey($"M:{FixtureDocPrefix}.InternalOnlyAction"), Is.False);
            Assert.That(fixtureMembers.ContainsKey($"M:{FixtureDocPrefix}.PrivateHelper"), Is.False);
            Assert.That(fixtureMembers.ContainsKey($"M:{FixtureDocPrefix}.PrivateProtectedHelper"), Is.False);
            Assert.That(fixtureMembers.ContainsKey($"P:{FixtureDocPrefix}.InternalNote"), Is.False);
            Assert.That(fixtureMembers.ContainsKey($"E:{FixtureDocPrefix}.InternalChanged"), Is.False);
            Assert.That(fixtureMembers.ContainsKey($"F:{FixtureDocPrefix}.InternalCounter"), Is.False);
            Assert.That(fixtureMembers.ContainsKey($"F:{FixtureDocPrefix}.PrivateProtectedState"), Is.False);
            Assert.That(fixtureMembers.ContainsKey($"F:{FixtureDocPrefix}._privateState"), Is.False);

            Assert.That(sealedMembers.ContainsKey($"M:{FixtureNamespace}.SealedFixture.#ctor(System.String)"), Is.True);
            Assert.That(sealedMembers.ContainsKey($"M:{FixtureNamespace}.SealedFixture.Summary"), Is.True);
            Assert.That(sealedMembers.ContainsKey($"M:{FixtureNamespace}.SealedFixture.ProtectedAction"), Is.False);
            Assert.That(sealedMembers.ContainsKey($"P:{FixtureNamespace}.SealedFixture.ProtectedNote"), Is.False);
            Assert.That(sealedMembers.ContainsKey($"M:{FixtureNamespace}.SealedFixture.InternalAction"), Is.False);
        });
    }

    /// <summary>
    ///     Verifies nested generic types slice outer and inner generic parameters cleanly in display names and member doc IDs.
    /// </summary>
    [Test]
    public void Extract_Should_SliceNestedGenericTypeParameters()
    {
        var nestedDocId = $"T:{FixtureNamespace}.GenericContainerFixture`1.NestedEntry`1";
        var nestedType = FindType(nestedDocId);
        var members = IndexMembersByDocId(nestedType);

        Assert.Multiple(() =>
        {
            Assert.That(nestedType.DisplayName, Is.EqualTo("GenericContainerFixture<TOuter>.NestedEntry<TInner>"));
            Assert.That(nestedType.Declaration, Is.EqualTo("public sealed class GenericContainerFixture<TOuter>.NestedEntry<TInner>"));
            Assert.That(nestedType.TypeParams, Is.EqualTo((string[])["TOuter", "TInner"]));
            AssertMember(
                members,
                $"M:{FixtureNamespace}.GenericContainerFixture`1.NestedEntry`1.Bind(`0,`1)",
                "method",
                "void Bind(TOuter outer, TInner inner)");
        });
    }

    /// <summary>
    ///     Verifies nullable reference annotations (<c>?</c>) are preserved on methods, properties, fields, events,
    ///     and generic <see langword="delegate" /> declarations while XML documentation IDs remain free of <c>?</c>.
    /// </summary>
    [Test]
    public void Extract_Should_PreserveNullableReferenceAnnotationsAndDelegateDeclarations()
    {
        var fixture = FindType($"T:{FixtureDocPrefix}");
        var members = IndexMembersByDocId(fixture);
        var asyncMapper = FindType($"T:{FixtureNamespace}.AsyncMapper`2");

        var getNullableDocId = $"M:{FixtureDocPrefix}.GetNullableName";
        var fetchAsyncDocId =
            $"M:{FixtureDocPrefix}.FetchNullableAsync(System.String,System.Collections.Generic.List{{System.String}})";
        var optionalTitleDocId = $"P:{FixtureDocPrefix}.OptionalTitle";
        var optionalFieldDocId = $"F:{FixtureDocPrefix}.OptionalField";
        var nullableChangedDocId = $"E:{FixtureDocPrefix}.NullableChanged";

        Assert.Multiple(() =>
        {
            AssertMember(members, getNullableDocId, "method", "string? GetNullableName()");
            AssertMember(
                members,
                fetchAsyncDocId,
                "method",
                "ValueTask<string?> FetchNullableAsync(string? key, List<string?>? items)");
            AssertMember(members, optionalTitleDocId, "property", "string? OptionalTitle { get; set; }");
            AssertMember(members, optionalFieldDocId, "field", "string? OptionalField");
            AssertMember(members, nullableChangedDocId, "event", "event EventHandler<EventArgs?>? NullableChanged");

            Assert.That(asyncMapper.Kind, Is.EqualTo("delegate"));
            Assert.That(
                asyncMapper.Declaration,
                Is.EqualTo("public delegate ValueTask<TResult?> AsyncMapper<TInput, TResult>(TInput? input, out string? error)"));
            Assert.That(asyncMapper.Members, Is.Empty);

            Assert.That(asyncMapper.DocId, Does.Not.Contain("?"));
            Assert.That(getNullableDocId, Does.Not.Contain("?"));
            Assert.That(fetchAsyncDocId, Does.Not.Contain("?"));
            Assert.That(optionalTitleDocId, Does.Not.Contain("?"));
            Assert.That(optionalFieldDocId, Does.Not.Contain("?"));
            Assert.That(nullableChangedDocId, Does.Not.Contain("?"));
        });
    }

    /// <summary>
    ///     Asserts that enum metadata contains only named enum values without <c>value__</c> or <see langword="const" />.
    /// </summary>
    private static void AssertEnumMembers(TypeApiMetadata enumType)
    {
        var signatures = new List<string>(enumType.Members.Count);
        foreach (var member in enumType.Members)
        {
            signatures.Add(member.Signature);
        }

        Assert.Multiple(() =>
        {
            Assert.That(signatures, Is.EqualTo((string[])["Default", "Fast", "Strict"]));
            Assert.That(signatures, Does.Not.Contain("value__"));
        });
    }

    /// <summary>
    ///     Looks up a required type in the extracted test assembly by its canonical XML documentation ID.
    /// </summary>
    private TypeApiMetadata FindType(string docId)
    {
        foreach (var type in _extracted.Types)
        {
            if (string.Equals(type.DocId, docId, StringComparison.Ordinal))
            {
                return type;
            }
        }

        throw new AssertionException($"Expected type '{docId}' was not found in extracted metadata.");
    }

    /// <summary>
    ///     Indexes a type's extracted members by XML documentation ID.
    /// </summary>
    private static Dictionary<string, MemberApiMetadata> IndexMembersByDocId(TypeApiMetadata type)
    {
        var map = new Dictionary<string, MemberApiMetadata>(StringComparer.Ordinal);
        foreach (var member in type.Members)
        {
            map[member.DocId] = member;
        }

        return map;
    }

    /// <summary>
    ///     Asserts that a member with the expected XML doc ID, kind, and signature exists.
    /// </summary>
    private static void AssertMember(
        Dictionary<string, MemberApiMetadata> members,
        string expectedDocId,
        string expectedKind,
        string expectedSignature)
    {
        Assert.That(members.TryGetValue(expectedDocId, out var member), Is.True, $"Missing member '{expectedDocId}'.");
        Assert.That(member!.Kind, Is.EqualTo(expectedKind));
        Assert.That(member.Signature, Is.EqualTo(expectedSignature));
    }
}
