// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Immutable;
using BenchmarkDotNet.Attributes;
using GFramework.Game.SourceGenerators.Config;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace GFramework.SourceGenerators.Benchmarks.Generators;

/// <summary>
///     测量 <see cref="SchemaConfigGenerator" /> 在冷运行、热缓存与无关源码编辑下的 JSON Schema 解析与强类型表生成耗时。
/// </summary>
[BenchmarkCategory("Generator", "Startup")]
public class GameSourceGeneratorBenchmarks
{
    private const string RuntimeContractsSource = """
        using System;
        using System.Collections.Generic;

        namespace GFramework.Game.Abstractions.Config
        {
            public interface IConfigTable
            {
                Type KeyType { get; }
                Type ValueType { get; }
                int Count { get; }
                bool ContainsKey(object? key);
            }

            public interface IConfigTable<TKey, TValue> : IConfigTable
                where TKey : notnull
            {
                TValue Get(TKey key);
                bool TryGet(TKey key, out TValue? value);
                bool ContainsKey(TKey key);
                IReadOnlyCollection<TValue> All();
            }

            public interface IConfigRegistry
            {
                IConfigTable<TKey, TValue> GetTable<TKey, TValue>(string name)
                    where TKey : notnull;

                bool TryGetTable<TKey, TValue>(string name, out IConfigTable<TKey, TValue>? table)
                    where TKey : notnull;
            }
        }

        namespace GFramework.Game.Config
        {
            using System.Threading;
            using System.Threading.Tasks;

            public sealed class YamlConfigLoader
            {
                public YamlConfigLoader RegisterTable<TKey, TValue>(
                    string tableName,
                    string relativePath,
                    string schemaRelativePath,
                    Func<TValue, TKey> keySelector,
                    IEqualityComparer<TKey>? comparer = null)
                    where TKey : notnull
                {
                    return this;
                }
            }

            public static class YamlConfigTextSerializer
            {
                public static string Serialize<T>(T value) => string.Empty;
            }

            public static class YamlConfigTextValidator
            {
                public static void Validate(string tableName, string schemaPath, string yamlPath, string yamlText) { }

                public static Task ValidateAsync(
                    string tableName,
                    string schemaPath,
                    string yamlPath,
                    string yamlText,
                    CancellationToken cancellationToken = default) => Task.CompletedTask;
            }
        }
        """;

    private const string MonsterSchemaJson = """
        {
          "title": "Monster Config",
          "description": "Monster schema for generator benchmark.",
          "type": "object",
          "required": ["id", "name", "hp"],
          "properties": {
            "id": { "type": "integer" },
            "name": { "type": "string", "minLength": 1, "maxLength": 32 },
            "hp": { "type": "integer", "minimum": 1, "maximum": 9999 },
            "speed": { "type": "number", "minimum": 0 }
          }
        }
        """;

    private const string ItemSchemaJson = """
        {
          "title": "Item Config",
          "description": "Item schema for generator benchmark.",
          "type": "object",
          "required": ["id", "name", "price"],
          "properties": {
            "id": { "type": "integer" },
            "name": { "type": "string", "minLength": 1, "maxLength": 32 },
            "price": { "type": "integer", "minimum": 0 },
            "stackable": { "type": "boolean", "default": true }
          }
        }
        """;

    private const string QuestSchemaJson = """
        {
          "title": "Quest Config",
          "description": "Quest schema for generator benchmark.",
          "type": "object",
          "required": ["id", "title"],
          "properties": {
            "id": { "type": "integer" },
            "title": { "type": "string", "minLength": 1, "maxLength": 64 },
            "rewardGold": { "type": "integer", "minimum": 0 }
          }
        }
        """;

    private ISourceGenerator[] _generators = null!;
    private ImmutableArray<AdditionalText> _additionalTexts;
    private CSharpCompilation _baseCompilation = null!;
    private CSharpCompilation _editedCompilation = null!;
    private GeneratorDriver _warmDriver = null!;

    /// <summary>
    ///     准备 3 份 JSON Schema 附加文件与宿主编译，并预热增量驱动。
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _generators = [new SchemaConfigGenerator().AsSourceGenerator()];
        _additionalTexts =
        [
            GeneratorBenchmarkHelper.CreateAdditionalText("schemas/monster.schema.json", MonsterSchemaJson),
            GeneratorBenchmarkHelper.CreateAdditionalText("schemas/item.schema.json", ItemSchemaJson),
            GeneratorBenchmarkHelper.CreateAdditionalText("schemas/quest.schema.json", QuestSchemaJson),
        ];

        var contractsTree = CSharpSyntaxTree.ParseText(RuntimeContractsSource, path: "Contracts.cs");
        var helperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int Version => 1; } }", path: "Helper.cs");
        var editedHelperTree = CSharpSyntaxTree.ParseText("namespace TestApp { public sealed class Helper { public int Version => 2; } }", path: "Helper.cs");

        _baseCompilation = GeneratorBenchmarkHelper.CreateCompilation(
            "GameGeneratorBenchmarks",
            contractsTree,
            helperTree);
        _editedCompilation = _baseCompilation.ReplaceSyntaxTree(helperTree, editedHelperTree);

        _warmDriver = GeneratorBenchmarkHelper.RunAndVerifyWarmSetup(
            CSharpGeneratorDriver.Create(
                generators: _generators,
                additionalTexts: _additionalTexts,
                parseOptions: (CSharpParseOptions)contractsTree.Options),
            _baseCompilation,
            nameof(GameSourceGeneratorBenchmarks),
            "Monster");
    }

    /// <summary>
    ///     测量 Schema 配置生成器的冷运行耗时与分配。
    /// </summary>
    /// <returns>生成的语法树数量。</returns>
    [Benchmark]
    public int ColdRun()
    {
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: _generators,
            additionalTexts: _additionalTexts);
        driver = driver.RunGenerators(_baseCompilation);
        return driver.GetRunResult().GeneratedTrees.Length;
    }

    /// <summary>
    ///     测量输入无变化时复用增量缓存的耗时。
    /// </summary>
    /// <returns>生成的语法树数量。</returns>
    [Benchmark]
    public int WarmCachedRun()
    {
        var updated = _warmDriver.RunGenerators(_baseCompilation);
        return updated.GetRunResult().GeneratedTrees.Length;
    }

    /// <summary>
    ///     测量仅修改无关 C# 文件而 Schema 附加文件不变时的增量复用耗时。
    /// </summary>
    /// <returns>生成的语法树数量。</returns>
    [Benchmark]
    public int IncrementalUnrelatedEdit()
    {
        var updated = _warmDriver.RunGenerators(_editedCompilation);
        return updated.GetRunResult().GeneratedTrees.Length;
    }
}
