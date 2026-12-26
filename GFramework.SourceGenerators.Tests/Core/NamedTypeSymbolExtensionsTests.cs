// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.SourceGenerators.Common.Extensions;

namespace GFramework.SourceGenerators.Tests.Core;

/// <summary>
///     Verifies <see cref="INamedTypeSymbolExtensions" /> handling of records, record structs,
///     fully-qualified generic constraints, partial modifier checks, and collision-free HintNames.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class NamedTypeSymbolExtensionsTests
{
    /// <summary>
    ///     Verifies <see cref="INamedTypeSymbolExtensions.ResolveTypeKind" /> and
    ///     <see cref="INamedTypeSymbolExtensions.ResolvePartialDeclarationKeyword" /> distinguish
    ///     <see langword="class" />, <see langword="struct" />, <see langword="record" />, <c>record class</c>, <c>record struct</c>, and <see langword="interface" />.
    /// </summary>
    [Test]
    public void ResolveTypeKind_ShouldDistinguishRecordsStructsClassesAndInterfaces()
    {
        const string source = """
            namespace Demo
            {
                public partial class PlainClass { }
                public partial struct PlainStruct { }
                public partial record PlainRecord;
                public partial record class ExplicitRecordClass;
                public partial record struct PlainRecordStruct;
                public partial interface PlainInterface { }
            }
            """;

        var compilation = CreateCompilation(source);

        Assert.Multiple(() =>
        {
            Assert.That(GetType(compilation, "Demo.PlainClass").ResolvePartialDeclarationKeyword(), Is.EqualTo("partial class"));
            Assert.That(GetType(compilation, "Demo.PlainStruct").ResolvePartialDeclarationKeyword(), Is.EqualTo("partial struct"));
            Assert.That(GetType(compilation, "Demo.PlainRecord").ResolvePartialDeclarationKeyword(), Is.EqualTo("partial record"));
            Assert.That(GetType(compilation, "Demo.ExplicitRecordClass").ResolvePartialDeclarationKeyword(), Is.EqualTo("partial record"));
            Assert.That(GetType(compilation, "Demo.PlainRecordStruct").ResolvePartialDeclarationKeyword(), Is.EqualTo("partial record struct"));
            Assert.That(GetType(compilation, "Demo.PlainInterface").ResolvePartialDeclarationKeyword(), Is.EqualTo("partial interface"));
        });
    }

    /// <summary>
    ///     Verifies generic constraints are emitted with <c>global::</c> qualification and preserve
    ///     <c>class?</c>, <c>notnull</c>, <c>unmanaged</c>, <see langword="struct" />, and <c>new()</c>.
    /// </summary>
    [Test]
    public void ResolveGenericConstraints_ShouldEmitFullyQualifiedConstraints()
    {
        const string source = """
            #nullable enable
            namespace Demo.Contracts
            {
                public interface IMarker { }
            }

            namespace Demo.Models
            {
                using Demo.Contracts;

                public partial class GenericHost<TClass, TNotNull, TUnmanaged, TStruct>
                    where TClass : class?, IMarker, new()
                    where TNotNull : notnull
                    where TUnmanaged : unmanaged
                    where TStruct : struct
                {
                }
            }
            """;

        var compilation = CreateCompilation(source);
        var host = GetType(compilation, "Demo.Models.GenericHost`4");
        var constraints = host.ResolveGenericConstraints().AsImmutableArray();

        Assert.Multiple(() =>
        {
            Assert.That(host.GetTypeDeclarationName(), Is.EqualTo("GenericHost<TClass, TNotNull, TUnmanaged, TStruct>"));
            Assert.That(constraints, Is.EqualTo(
                (string[])[
                    "where TClass : class?, global::Demo.Contracts.IMarker, new()",
                    "where TNotNull : notnull",
                    "where TUnmanaged : unmanaged",
                    "where TStruct : struct",
                ]));
        });
    }

    /// <summary>
    ///     Verifies <see cref="INamedTypeSymbolExtensions.AreAllDeclarationsPartial" /> checks
    ///     <see langword="record" />, <c>record struct</c>, and <see langword="struct" /> declarations in addition to classes.
    /// </summary>
    [Test]
    public void AreAllDeclarationsPartial_ShouldInspectRecordsAndStructs()
    {
        const string source = """
            namespace Demo
            {
                public partial record PartialRecord;
                public record NonPartialRecord;
                public partial record struct PartialRecordStruct;
                public record struct NonPartialRecordStruct;
                public partial struct PartialStruct { }
                public struct NonPartialStruct { }
            }
            """;

        var compilation = CreateCompilation(source);

        Assert.Multiple(() =>
        {
            Assert.That(GetType(compilation, "Demo.PartialRecord").AreAllDeclarationsPartial(), Is.True);
            Assert.That(GetType(compilation, "Demo.NonPartialRecord").AreAllDeclarationsPartial(), Is.False);
            Assert.That(GetType(compilation, "Demo.PartialRecordStruct").AreAllDeclarationsPartial(), Is.True);
            Assert.That(GetType(compilation, "Demo.NonPartialRecordStruct").AreAllDeclarationsPartial(), Is.False);
            Assert.That(GetType(compilation, "Demo.PartialStruct").AreAllDeclarationsPartial(), Is.True);
            Assert.That(GetType(compilation, "Demo.NonPartialStruct").AreAllDeclarationsPartial(), Is.False);
        });
    }

    /// <summary>
    ///     Verifies <see cref="INamedTypeSymbolExtensions.GetStableHintName" /> distinguishes namespace/underscore
    ///     boundaries, nested containers, and generic arities without collisions.
    /// </summary>
    [Test]
    public void GetStableHintName_ShouldAvoidCollisionsAcrossNamespacesContainersAndArities()
    {
        const string underscoreNamespace = "A_B";
        var source = $$"""
            namespace A
            {
                public class B_C { }
            }

            namespace {{underscoreNamespace}}
            {
                public class C { }
            }

            namespace Demo
            {
                public class Outer
                {
                    public class Inner { }
                }

                public class Outer_Inner { }

                public class Box<T>
                {
                    public class Item<U> { }
                }

                public class Box_1 { }
            }
            """;

        var compilation = CreateCompilation(source);
        var hintNames = new[]
        {
            GetType(compilation, "A.B_C").GetStableHintName("Test.g.cs"),
            GetType(compilation, "A_B.C").GetStableHintName("Test.g.cs"),
            GetType(compilation, "Demo.Outer+Inner").GetStableHintName("Test.g.cs"),
            GetType(compilation, "Demo.Outer_Inner").GetStableHintName("Test.g.cs"),
            GetType(compilation, "Demo.Box`1+Item`1").GetStableHintName("Test.g.cs"),
            GetType(compilation, "Demo.Box_1").GetStableHintName("Test.g.cs"),
        };

        Assert.Multiple(() =>
        {
            Assert.That(hintNames.Distinct(StringComparer.Ordinal).Count(), Is.EqualTo(hintNames.Length));
            Assert.That(hintNames[0], Is.EqualTo("A.B_C.Test.g.cs"));
            Assert.That(hintNames[1], Is.EqualTo("A_B.C.Test.g.cs"));
            Assert.That(hintNames[2], Is.EqualTo("Demo.Outer.Inner.Test.g.cs"));
            Assert.That(hintNames[4], Is.EqualTo("Demo.Box`1.Item`1.Test.g.cs"));
        });
    }

    private static CSharpCompilation CreateCompilation(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source);
        return CSharpCompilation.Create(
            "NamedTypeSymbolExtensionsTestAssembly",
            [tree],
            MetadataReferenceTestBuilder.GetRuntimeMetadataReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private static INamedTypeSymbol GetType(Compilation compilation, string metadataName)
    {
        return compilation.GetTypeByMetadataName(metadataName)
               ?? throw new InvalidOperationException($"Expected type '{metadataName}' in test compilation.");
    }
}
