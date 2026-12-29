// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Godot.SourceGenerators.Behavior;
using GFramework.Godot.SourceGenerators.Registration;
using GFramework.Godot.SourceGenerators.Scene;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GFramework.Godot.SourceGenerators.Tests.Core;

/// <summary>
///     Independently verifies the compile-time source contract of all 8 post-initialization types emitted by
///     <c>GFramework.Godot.SourceGenerators</c> so accidental changes to visibility, attribute targets, constructors,
///     enum values, or property defaults cannot self-approve through <see cref="GeneratorTest{TGenerator}.AddPostInitSources" />.
/// </summary>
[TestFixture]
[Category("Generator")]
public sealed class GodotPostInitAttributeContractTests
{
    private static readonly string[] ExpectedGetNodeCtors = [string.Empty, "string path"];
    private static readonly string[] ExpectedSceneTreeCtors = [string.Empty, "string scenePath"];

    /// <summary>
    ///     Verifies <see cref="GetNodeGenerator" /> emits <c>GetNodeAttributes.g.cs</c> defining <c>NodeLookupMode</c>
    ///     and <c>GetNodeAttribute</c> with exact enum members, constructors, targets, and defaults.
    /// </summary>
    [Test]
    public void GetNodeGenerator_EmitsExpectedPostInitContract()
    {
        var (compilation, generated) = RunPostInit(new GetNodeGenerator());
        Assert.That(generated.Select(static s => s.HintName).Single(), Is.EqualTo("GetNodeAttributes.g.cs"));

        var enumSymbol = compilation.GetTypeByMetadataName("GFramework.Godot.SourceGenerators.Abstractions.NodeLookupMode");
        var attrSymbol = compilation.GetTypeByMetadataName("GFramework.Godot.SourceGenerators.Abstractions.GetNodeAttribute");
        Assert.That(enumSymbol, Is.Not.Null);
        Assert.That(attrSymbol, Is.Not.Null);

        var enumMembers = enumSymbol!.GetMembers().OfType<IFieldSymbol>()
            .ToDictionary(static f => f.Name, static f => f.ConstantValue, StringComparer.Ordinal);
        var defaults = ExtractPropertyDefaults(generated[0].SyntaxTree);

        Assert.Multiple(() =>
        {
            Assert.That(enumSymbol.DeclaredAccessibility, Is.EqualTo(Accessibility.Internal));
            Assert.That(enumSymbol.TypeKind, Is.EqualTo(TypeKind.Enum));
            Assert.That(enumMembers, Is.EqualTo(new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["Auto"] = 0,
                ["UniqueName"] = 1,
                ["RelativePath"] = 2,
                ["AbsolutePath"] = 3,
            }));

            AssertGodotAttributeCore(attrSymbol!, AttributeTargets.Field, allowMultiple: false);
            Assert.That(GetConstructorSignatures(attrSymbol!), Is.EquivalentTo(ExpectedGetNodeCtors));
            Assert.That(defaults["Required"], Is.EqualTo("true"));
            Assert.That(defaults["Lookup"], Is.EqualTo("NodeLookupMode.Auto"));
        });
    }

    /// <summary>
    ///     Verifies <see cref="BindNodeSignalGenerator" />, <see cref="GodotProjectMetadataGenerator" />,
    ///     <see cref="SceneTreeGenerator" />, and <see cref="AutoSceneGenerator" /> emit exact post-init contracts.
    /// </summary>
    [Test]
    public void SingleAttributeGodotGenerators_EmitExpectedPostInitContracts()
    {
        var (bindComp, bindGen) = RunPostInit(new BindNodeSignalGenerator());
        var (projComp, projGen) = RunPostInit(new GodotProjectMetadataGenerator());
        var (sceneComp, sceneGen) = RunPostInit(new SceneTreeGenerator());
        var (autoSceneComp, autoSceneGen) = RunPostInit(new AutoSceneGenerator());

        var bindAttr = bindComp.GetTypeByMetadataName("GFramework.Godot.SourceGenerators.Abstractions.BindNodeSignalAttribute")!;
        var autoLoadAttr = projComp.GetTypeByMetadataName("GFramework.Godot.SourceGenerators.Abstractions.AutoLoadAttribute")!;
        var sceneTreeAttr = sceneComp.GetTypeByMetadataName("GFramework.Godot.SourceGenerators.Abstractions.SceneTreeAttribute")!;
        var autoSceneAttr = autoSceneComp.GetTypeByMetadataName("GFramework.Godot.SourceGenerators.Abstractions.UI.AutoSceneAttribute")!;
        var sceneTreeDefaults = ExtractPropertyDefaults(sceneGen[0].SyntaxTree);

        Assert.Multiple(() =>
        {
            Assert.That(bindGen.Select(static s => s.HintName).Single(), Is.EqualTo("BindNodeSignalAttribute.g.cs"));
            AssertGodotAttributeCore(bindAttr, AttributeTargets.Method, allowMultiple: true);
            Assert.That(GetConstructorSignatures(bindAttr).Single(), Is.EqualTo("string nodeFieldName, string signalName"));

            Assert.That(projGen.Select(static s => s.HintName).Single(), Is.EqualTo("AutoLoadAttribute.g.cs"));
            AssertGodotAttributeCore(autoLoadAttr, AttributeTargets.Class, allowMultiple: false);
            Assert.That(GetConstructorSignatures(autoLoadAttr).Single(), Is.EqualTo("string name"));

            Assert.That(sceneGen.Select(static s => s.HintName).Single(), Is.EqualTo("SceneTreeAttribute.g.cs"));
            AssertGodotAttributeCore(sceneTreeAttr, AttributeTargets.Class, allowMultiple: false);
            Assert.That(GetConstructorSignatures(sceneTreeAttr), Is.EquivalentTo(ExpectedSceneTreeCtors));
            Assert.That(sceneTreeDefaults["UniqueNamesOnly"], Is.EqualTo("true"));

            Assert.That(autoSceneGen.Select(static s => s.HintName).Single(), Is.EqualTo("AutoSceneAttribute.g.cs"));
            AssertGodotAttributeCore(autoSceneAttr, AttributeTargets.Class, allowMultiple: false);
            Assert.That(GetConstructorSignatures(autoSceneAttr).Single(), Is.EqualTo("string key"));
        });
    }

    /// <summary>
    ///     Verifies <see cref="AutoRegisterExportedCollectionsGenerator" /> emits both
    ///     <c>AutoRegisterExportedCollectionsAttribute</c> and <c>RegisterExportedCollectionAttribute</c> with exact
    ///     targets, visibility, and constructor signatures.
    /// </summary>
    [Test]
    public void AutoRegisterExportedCollectionsGenerator_EmitsExpectedPostInitContract()
    {
        var (compilation, generated) = RunPostInit(new AutoRegisterExportedCollectionsGenerator());
        Assert.That(generated.Select(static s => s.HintName).Single(), Is.EqualTo("AutoRegisterExportedCollectionsAttributes.g.cs"));

        var hostAttr = compilation.GetTypeByMetadataName("GFramework.Godot.SourceGenerators.Abstractions.UI.AutoRegisterExportedCollectionsAttribute")!;
        var memberAttr = compilation.GetTypeByMetadataName("GFramework.Godot.SourceGenerators.Abstractions.UI.RegisterExportedCollectionAttribute")!;

        Assert.Multiple(() =>
        {
            AssertGodotAttributeCore(hostAttr, AttributeTargets.Class, allowMultiple: false);
            Assert.That(GetConstructorSignatures(hostAttr).Single(), Is.EqualTo(string.Empty));

            AssertGodotAttributeCore(memberAttr, AttributeTargets.Field | AttributeTargets.Property, allowMultiple: false);
            Assert.That(GetConstructorSignatures(memberAttr).Single(), Is.EqualTo("string registryMemberName, string registerMethodName"));
        });
    }

    private static void AssertGodotAttributeCore(INamedTypeSymbol symbol, AttributeTargets expectedTargets, bool allowMultiple)
    {
        var usage = symbol.GetAttributes().Single(static a =>
            string.Equals(a.AttributeClass?.ToDisplayString(), "System.AttributeUsageAttribute", StringComparison.Ordinal));
        var conditional = symbol.GetAttributes().Single(static a =>
            string.Equals(a.AttributeClass?.ToDisplayString(), "System.Diagnostics.ConditionalAttribute", StringComparison.Ordinal));
        var generatedCode = symbol.GetAttributes().Single(static a =>
            string.Equals(a.AttributeClass?.ToDisplayString(), "System.CodeDom.Compiler.GeneratedCodeAttribute", StringComparison.Ordinal));

        Assert.That(symbol.DeclaredAccessibility, Is.EqualTo(Accessibility.Internal));
        Assert.That(symbol.IsSealed, Is.True);
        Assert.That(symbol.BaseType?.ToDisplayString(), Is.EqualTo("System.Attribute"));
        Assert.That(usage.ConstructorArguments[0].Value, Is.EqualTo((int)expectedTargets));
        Assert.That(usage.NamedArguments.Single(static kvp => string.Equals(kvp.Key, "Inherited", StringComparison.Ordinal)).Value.Value, Is.EqualTo(expected: false));
        Assert.That(usage.NamedArguments.Single(static kvp => string.Equals(kvp.Key, "AllowMultiple", StringComparison.Ordinal)).Value.Value, Is.EqualTo(allowMultiple));
        Assert.That(conditional.ConstructorArguments[0].Value, Is.EqualTo("GFRAMEWORK_GODOT_GENERATOR_ATTRIBUTES"));
        Assert.That(generatedCode.ConstructorArguments[0].Value, Is.EqualTo("GFramework.Godot.SourceGenerators"));
        Assert.That(generatedCode.ConstructorArguments[1].Value, Is.EqualTo("5.0.0"));
    }

    private static string[] GetConstructorSignatures(INamedTypeSymbol symbol)
    {
        return
        [
            .. symbol.InstanceConstructors
                .Select(static ctor => string.Join(", ", ctor.Parameters.Select(static p => $"{p.Type.ToDisplayString()} {p.Name}"))),
        ];
    }

    private static (CSharpCompilation Compilation, GeneratedSourceResult[] Generated) RunPostInit(IIncrementalGenerator generator)
    {
        var baseCompilation = CSharpCompilation.Create(
            "GodotPostInitContractTest",
            [],
            LoadRuntimeReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator.AsSourceGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(baseCompilation, out var outputCompilation, out var diagnostics);

        Assert.That(diagnostics, Is.Empty);
        var errors = outputCompilation.GetDiagnostics().Where(static d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.That(errors, Is.Empty);

        var generated = driver.GetRunResult().Results.SelectMany(static r => r.GeneratedSources).ToArray();
        return ((CSharpCompilation)outputCompilation, generated);
    }

    private static MetadataReference[] LoadRuntimeReferences()
    {
        var tpa = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
        Assert.That(tpa, Is.Not.Null.And.Not.Empty);
        return
        [
            .. tpa!.Split(System.IO.Path.PathSeparator)
                .Where(static p => !string.IsNullOrWhiteSpace(p) && System.IO.File.Exists(p))
                .Select(static p => (MetadataReference)MetadataReference.CreateFromFile(p)),
        ];
    }

    private static Dictionary<string, string?> ExtractPropertyDefaults(SyntaxTree tree)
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
