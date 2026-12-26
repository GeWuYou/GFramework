// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using System.IO;
using System.Text;
using GFramework.Game.SourceGenerators.Config;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace GFramework.SourceGenerators.Tests.Config;

/// <summary>
///     验证 <see cref="SchemaConfigGenerator" /> 使用值相等诊断与属性集合后，在无关 C# 编辑下稳定命中 Roslyn 增量输出缓存。
/// </summary>
[TestFixture]
[Category("Generator")]
public sealed class SchemaConfigGeneratorIncrementalCachingTests
{
    /// <summary>
    ///     验证修改无关 C# 源码树时，<see cref="SchemaConfigGenerator" /> 的全部输出步骤均命中增量缓存。
    /// </summary>
    [Test]
    public void SchemaConfigGenerator_Should_Cache_Output_On_Unrelated_CSharp_Edit()
    {
        const string schemaJson = """
            {
              "type": "object",
              "required": ["id", "name"],
              "properties": {
                "id": { "type": "integer" },
                "name": { "type": "string" }
              }
            }
            """;

        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int V => 2; } }", path: "Helper.cs");
        var baseCompilation = CreateCompilation("SchemaConfigCachingTest", helperTree);
        var schemaText = new InMemoryAdditionalText("schemas/item.schema.json", schemaJson);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new SchemaConfigGenerator().AsSourceGenerator()],
            additionalTexts: [schemaText],
            driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(baseCompilation);
        Assert.That(driver.GetRunResult().GeneratedTrees, Has.Length.EqualTo(4));

        var secondRun = driver.RunGenerators(baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree));
        var runResult = secondRun.GetRunResult();
        var outputReasons = runResult.Results[0].TrackedOutputSteps
            .SelectMany(static pair => pair.Value)
            .SelectMany(static step => step.Outputs)
            .Select(static output => output.Reason)
            .ToArray();

        Assert.That(outputReasons, Is.Not.Empty);
        Assert.That(outputReasons, Has.All.EqualTo(IncrementalStepRunReason.Cached));
    }

    /// <summary>
    ///     验证对有效 JSON Schema 进行仅空白字符等价重排时，<see cref="SchemaConfigGenerator" /> 的全部输出步骤仍命中增量缓存。
    /// </summary>
    [Test]
    public void SchemaConfigGenerator_Should_Cache_Output_On_Equivalent_Whitespace_Schema_Edit()
    {
        const string initialSchemaJson = """
            {
              "type": "object",
              "required": ["id", "name"],
              "properties": {
                "id": { "type": "integer" },
                "name": { "type": "string" }
              }
            }
            """;
        const string reformattedSchemaJson =
            """{"type":"object","required":["id","name"],"properties":{"id":{"type":"integer"},"name":{"type":"string"}}}""";

        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { } }", path: "Helper.cs");
        var compilation = CreateCompilation("SchemaConfigWhitespaceCachingTest", helperTree);
        var initialText = new InMemoryAdditionalText("schemas/item.schema.json", initialSchemaJson);
        var reformattedText = new InMemoryAdditionalText("schemas/item.schema.json", reformattedSchemaJson);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new SchemaConfigGenerator().AsSourceGenerator()],
            additionalTexts: [initialText],
            driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(compilation);
        Assert.That(driver.GetRunResult().GeneratedTrees, Has.Length.EqualTo(4));

        var secondRun = driver
            .ReplaceAdditionalText(initialText, reformattedText)
            .RunGenerators(compilation);
        var runResult = secondRun.GetRunResult();
        var outputReasons = runResult.Results[0].TrackedOutputSteps
            .SelectMany(static pair => pair.Value)
            .SelectMany(static step => step.Outputs)
            .Select(static output => output.Reason)
            .ToArray();

        Assert.That(outputReasons, Is.Not.Empty);
        Assert.That(outputReasons, Has.All.EqualTo(IncrementalStepRunReason.Cached));
    }

    /// <summary>
    ///     验证对触发诊断的无效 JSON Schema 进行仅空白字符等价重排时，<see cref="SchemaConfigGenerator" /> 的输出步骤也命中增量缓存。
    /// </summary>
    [Test]
    public void SchemaConfigGenerator_Should_Cache_Diagnostic_Output_On_Equivalent_Whitespace_Invalid_Schema_Edit()
    {
        const string initialInvalidSchemaJson = """
            {
              "type": "array"
            }
            """;
        const string reformattedInvalidSchemaJson = """{"type":"array"}""";

        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { } }", path: "Helper.cs");
        var compilation = CreateCompilation("SchemaConfigInvalidWhitespaceCachingTest", helperTree);
        var initialText = new InMemoryAdditionalText("schemas/invalid.schema.json", initialInvalidSchemaJson);
        var reformattedText = new InMemoryAdditionalText("schemas/invalid.schema.json", reformattedInvalidSchemaJson);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new SchemaConfigGenerator().AsSourceGenerator()],
            additionalTexts: [initialText],
            driverOptions: new GeneratorDriverOptions(default, trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(compilation);
        Assert.That(driver.GetRunResult().Diagnostics, Is.Not.Empty);

        var secondRun = driver
            .ReplaceAdditionalText(initialText, reformattedText)
            .RunGenerators(compilation);
        var runResult = secondRun.GetRunResult();
        var outputReasons = runResult.Results[0].TrackedOutputSteps
            .SelectMany(static pair => pair.Value)
            .SelectMany(static step => step.Outputs)
            .Select(static output => output.Reason)
            .ToArray();

        Assert.That(runResult.Diagnostics, Is.Not.Empty);
        Assert.That(outputReasons, Is.Not.Empty);
        Assert.That(outputReasons, Has.All.EqualTo(IncrementalStepRunReason.Cached));
    }

    private static CSharpCompilation CreateCompilation(string assemblyName, params SyntaxTree[] syntaxTrees)
    {
        var trustedAssemblies = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))?
                                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                                ?? [];
        var references = trustedAssemblies
            .Select(static path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToImmutableArray();

        return CSharpCompilation.Create(
            assemblyName,
            syntaxTrees,
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }

    private sealed class InMemoryAdditionalText(string path, string content) : AdditionalText
    {
        private readonly SourceText _text = SourceText.From(content, Encoding.UTF8);

        public override string Path { get; } = path;

        public override SourceText GetText(CancellationToken cancellationToken = default) => _text;
    }
}
