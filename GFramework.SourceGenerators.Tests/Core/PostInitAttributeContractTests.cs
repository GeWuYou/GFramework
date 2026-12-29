// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.SourceGenerators.Bases;
using GFramework.Core.SourceGenerators.Enums;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GFramework.SourceGenerators.Tests.Core;

/// <summary>
///     Independently verifies the compile-time source contract of every post-initialization attribute emitted by
///     <c>GFramework.Core.SourceGenerators</c> so regressions in visibility, targets, constructors, or property
///     defaults cannot self-approve through <see cref="GeneratorTest{TGenerator}.AddPostInitSources" />.
/// </summary>
[TestFixture]
[Category("Generator")]
public sealed class PostInitAttributeContractTests
{
    private static readonly string[] ExpectedEnumOptionProperties =
    [
        "GenerateIsMethods",
        "GenerateIsInMethod",
        "GenerateFastHelpers",
        "GenerateToStringFast",
        "GenerateTryParseFast",
        "GenerateIsDefinedFast",
        "GenerateDefinedValues",
    ];

    /// <summary>
    ///     Verifies <see cref="PriorityGenerator" /> emits <c>PriorityAttribute.g.cs</c> with the exact expected
    ///     namespace, <see langword="internal" /> <see langword="sealed" /> modifier, <see cref="AttributeUsageAttribute" />,
    ///     <see cref="System.Diagnostics.ConditionalAttribute" />, <see cref="System.CodeDom.Compiler.GeneratedCodeAttribute" />,
    ///     constructor, and <c>Value</c> property.
    /// </summary>
    [Test]
    public void PriorityGenerator_EmitsExpectedPostInitAttributeContract()
    {
        var (compilation, generated) = RunPostInit(new PriorityGenerator());

        Assert.That(generated.Select(static s => s.HintName).Single(), Is.EqualTo("PriorityAttribute.g.cs"));

        var symbol = compilation.GetTypeByMetadataName("GFramework.Core.SourceGenerators.Abstractions.Bases.PriorityAttribute");
        Assert.That(symbol, Is.Not.Null);

        var usage = GetRequiredAttribute(symbol!, "System.AttributeUsageAttribute");
        var conditional = GetRequiredAttribute(symbol!, "System.Diagnostics.ConditionalAttribute");
        var generatedCode = GetRequiredAttribute(symbol!, "System.CodeDom.Compiler.GeneratedCodeAttribute");

        Assert.Multiple(() =>
        {
            Assert.That(symbol!.DeclaredAccessibility, Is.EqualTo(Accessibility.Internal));
            Assert.That(symbol.IsSealed, Is.True);
            Assert.That(symbol.BaseType?.ToDisplayString(), Is.EqualTo("System.Attribute"));
            Assert.That(usage.ConstructorArguments[0].Value, Is.EqualTo((int)(AttributeTargets.Class | AttributeTargets.Struct)));
            Assert.That(GetNamedArg(usage, "Inherited"), Is.EqualTo(expected: false));
            Assert.That(GetNamedArg(usage, "AllowMultiple"), Is.EqualTo(expected: false));
            Assert.That(conditional.ConstructorArguments[0].Value, Is.EqualTo("GFRAMEWORK_CORE_GENERATOR_ATTRIBUTES"));
            Assert.That(generatedCode.ConstructorArguments[0].Value, Is.EqualTo("GFramework.Core.SourceGenerators"));
            Assert.That(generatedCode.ConstructorArguments[1].Value, Is.EqualTo("5.0.0"));

            var ctorSignature = symbol.InstanceConstructors
                .Select(static c => string.Join(',', c.Parameters.Select(static p => $"{p.Type.ToDisplayString()} {p.Name}")))
                .Single();
            Assert.That(ctorSignature, Is.EqualTo("int value"));

            var valueProp = symbol.GetMembers("Value").OfType<IPropertySymbol>().Single();
            Assert.That(valueProp.Type.SpecialType, Is.EqualTo(SpecialType.System_Int32));
            Assert.That(valueProp.SetMethod, Is.Null);
        });
    }

    /// <summary>
    ///     Verifies <see cref="EnumExtensionsGenerator" /> emits <c>GenerateEnumExtensionsAttribute.g.cs</c> with
    ///     the exact expected namespace, <see langword="internal" /> <see langword="sealed" /> modifier,
    ///     <see cref="AttributeTargets.Enum" /> target, all 7 boolean options, and exact property initializer defaults.
    /// </summary>
    [Test]
    public void EnumExtensionsGenerator_EmitsExpectedPostInitAttributeContract()
    {
        var (compilation, generated) = RunPostInit(new EnumExtensionsGenerator());

        Assert.That(generated.Select(static s => s.HintName).Single(), Is.EqualTo("GenerateEnumExtensionsAttribute.g.cs"));

        var symbol = compilation.GetTypeByMetadataName("GFramework.Core.SourceGenerators.Abstractions.Enums.GenerateEnumExtensionsAttribute");
        Assert.That(symbol, Is.Not.Null);

        var usage = GetRequiredAttribute(symbol!, "System.AttributeUsageAttribute");
        var conditional = GetRequiredAttribute(symbol!, "System.Diagnostics.ConditionalAttribute");
        var generatedCode = GetRequiredAttribute(symbol!, "System.CodeDom.Compiler.GeneratedCodeAttribute");
        var propertyDefaults = ExtractPropertyDefaultText(generated[0].SyntaxTree);

        Assert.Multiple(() =>
        {
            Assert.That(symbol!.DeclaredAccessibility, Is.EqualTo(Accessibility.Internal));
            Assert.That(symbol.IsSealed, Is.True);
            Assert.That(symbol.BaseType?.ToDisplayString(), Is.EqualTo("System.Attribute"));
            Assert.That(usage.ConstructorArguments[0].Value, Is.EqualTo((int)AttributeTargets.Enum));
            Assert.That(conditional.ConstructorArguments[0].Value, Is.EqualTo("GFRAMEWORK_CORE_GENERATOR_ATTRIBUTES"));
            Assert.That(generatedCode.ConstructorArguments[0].Value, Is.EqualTo("GFramework.Core.SourceGenerators"));
            Assert.That(symbol.InstanceConstructors.Select(static c => c.Parameters.Length).Single(), Is.EqualTo(0));

            var actualProps = symbol.GetMembers().OfType<IPropertySymbol>().Select(static p => p.Name).ToArray();
            Assert.That(actualProps, Is.EquivalentTo(ExpectedEnumOptionProperties));
            Assert.That(propertyDefaults["GenerateIsMethods"], Is.EqualTo("true"));
            Assert.That(propertyDefaults["GenerateIsInMethod"], Is.EqualTo("true"));
            Assert.That(propertyDefaults.GetValueOrDefault("GenerateFastHelpers"), Is.Null);
            Assert.That(propertyDefaults.GetValueOrDefault("GenerateToStringFast"), Is.Null);
            Assert.That(propertyDefaults.GetValueOrDefault("GenerateTryParseFast"), Is.Null);
            Assert.That(propertyDefaults.GetValueOrDefault("GenerateIsDefinedFast"), Is.Null);
            Assert.That(propertyDefaults.GetValueOrDefault("GenerateDefinedValues"), Is.Null);
        });
    }

    private static (CSharpCompilation Compilation, GeneratedSourceResult[] Generated) RunPostInit(IIncrementalGenerator generator)
    {
        var baseCompilation = CSharpCompilation.Create(
            "CorePostInitContractTest",
            [],
            MetadataReferenceTestBuilder.GetRuntimeMetadataReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator.AsSourceGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(baseCompilation, out var outputCompilation, out var diagnostics);

        Assert.That(diagnostics, Is.Empty);
        var errors = outputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.That(errors, Is.Empty);

        var generated = driver.GetRunResult().Results.SelectMany(static r => r.GeneratedSources).ToArray();
        return ((CSharpCompilation)outputCompilation, generated);
    }

    private static AttributeData GetRequiredAttribute(INamedTypeSymbol symbol, string metadataName)
    {
        var attr = symbol.GetAttributes().SingleOrDefault(a =>
            string.Equals(a.AttributeClass?.ToDisplayString(), metadataName, StringComparison.Ordinal));
        Assert.That(attr, Is.Not.Null, $"Expected attribute '{metadataName}' on '{symbol.ToDisplayString()}'.");
        return attr!;
    }

    private static object? GetNamedArg(AttributeData attribute, string name)
    {
        return attribute.NamedArguments.Single(kvp => string.Equals(kvp.Key, name, StringComparison.Ordinal)).Value.Value;
    }

    private static Dictionary<string, string?> ExtractPropertyDefaultText(SyntaxTree tree)
    {
        return tree.GetRoot()
            .DescendantNodes()
            .OfType<PropertyDeclarationSyntax>()
            .ToDictionary(
                static p => p.Identifier.ValueText,
                static p => p.Initializer?.Value.ToString(),
                StringComparer.Ordinal);
    }
}
