// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Threading;
using GFramework.Game.Abstractions.Config;
using GFramework.Game.Config;
using GFramework.Game.Yaml.Config;

namespace GFramework.Game.Tests.Config;

/// <summary>
///     验证 <see cref="YamlConfigLoader" /> 通过自定义 <see cref="IReadOnlyFileProvider" /> 直接读取虚拟只读文件系统
///     （含 JSON Schema 校验、诊断报告与热重载守卫），全程零磁盘拷贝。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class YamlConfigLoaderFileProviderTests
{
    /// <summary>
    ///     验证自定义内存 <see cref="IReadOnlyFileProvider" /> 可完整加载 YAML 表并执行 JSON Schema 校验，
    ///     且当 <see cref="IReadOnlyFileProvider.SupportsFileSystemWatching" /> 为 <see langword="false" /> 时拒绝热重载。
    /// </summary>
    [Test]
    public async Task LoadAsync_WithCustomInMemoryFileProvider_ShouldLoadAndValidateWithoutPhysicalDisk()
    {
        var provider = new InMemoryReadOnlyFileProvider(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["pak://schemas/item.schema.json"] = """
                    {
                      "type": "object",
                      "required": ["id", "name"],
                      "properties": {
                        "id": { "type": "integer" },
                        "name": { "type": "string" }
                      }
                    }
                    """,
                ["pak://items/potion.yaml"] = """
                    id: 1
                    name: HealingPotion
                    """,
                ["pak://items/elixir.yml"] = """
                    id: 2
                    name: ManaElixir
                    """,
                ["pak://items/readme.txt"] = "ignored",
            });

        var loader = new YamlConfigLoader("pak://", provider)
            .RegisterTable<int, ItemConfigStub>(
                "items",
                "items",
                "schemas/item.schema.json",
                static item => item.Id);

        var registry = new ConfigRegistry();
        await loader.LoadAsync(registry).ConfigureAwait(false);

        var table = registry.GetTable<int, ItemConfigStub>("items");
        Assert.Multiple(() =>
        {
            Assert.That(loader.FileProvider, Is.SameAs(provider));
            Assert.That(table.Count, Is.EqualTo(2));
            Assert.That(table.Get(1).Name, Is.EqualTo("HealingPotion"));
            Assert.That(table.Get(2).Name, Is.EqualTo("ManaElixir"));
            Assert.Throws<InvalidOperationException>(() => loader.EnableHotReload(registry));
        });
    }

    /// <summary>
    ///     验证虚拟文件提供器缺失目录或 schema 文件时返回与物理加载一致的结构化 <see cref="ConfigLoadException" />。
    /// </summary>
    [Test]
    public async Task LoadAsync_WithCustomFileProvider_ShouldReportMissingDirectoryAndSchemaDiagnostics()
    {
        var emptyProvider = new InMemoryReadOnlyFileProvider(new Dictionary<string, string>(StringComparer.Ordinal));
        var missingDirLoader = new YamlConfigLoader("pak://", emptyProvider)
            .RegisterTable<int, ItemConfigStub>("items", "items", static item => item.Id);

        var dirEx = await Assert.ThrowsAsync<ConfigLoadException>(async () =>
            await missingDirLoader.LoadAsync(new ConfigRegistry()).ConfigureAwait(false)).ConfigureAwait(false);
        Assert.That(dirEx!.Diagnostic.FailureKind, Is.EqualTo(ConfigLoadFailureKind.ConfigDirectoryNotFound));

        var missingSchemaProvider = new InMemoryReadOnlyFileProvider(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["pak://items/potion.yaml"] = "id: 1\nname: Potion",
            });
        var missingSchemaLoader = new YamlConfigLoader("pak://", missingSchemaProvider)
            .RegisterTable<int, ItemConfigStub>("items", "items", "schemas/missing.schema.json", static item => item.Id);

        var schemaEx = await Assert.ThrowsAsync<ConfigLoadException>(async () =>
            await missingSchemaLoader.LoadAsync(new ConfigRegistry()).ConfigureAwait(false)).ConfigureAwait(false);
        Assert.That(schemaEx!.Diagnostic.FailureKind, Is.EqualTo(ConfigLoadFailureKind.SchemaFileNotFound));
    }

    private sealed class ItemConfigStub
    {
        public int Id
        {
            get; init;
        }
        public string Name { get; init; } = string.Empty;
    }

    private sealed class InMemoryReadOnlyFileProvider(IReadOnlyDictionary<string, string> files) : IReadOnlyFileProvider
    {
        public bool SupportsFileSystemWatching => false;

        public string CombinePath(string rootPath, string relativePath)
        {
            var rel = relativePath.Replace('\\', '/').TrimStart('/');
            return rootPath.EndsWith("://", StringComparison.Ordinal)
                ? rootPath + rel
                : $"{rootPath.TrimEnd('/')}/{rel}";
        }

        public bool DirectoryExists(string directoryPath)
        {
            var prefix = directoryPath.TrimEnd('/') + "/";
            return files.Keys.Any(key => key.StartsWith(prefix, StringComparison.Ordinal));
        }

        public IEnumerable<string> EnumerateFiles(string directoryPath)
        {
            var prefix = directoryPath.TrimEnd('/') + "/";
            foreach (var key in files.Keys)
            {
                if (!key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    continue;
                }

                var remainder = key[prefix.Length..];
                if (!remainder.Contains('/', StringComparison.Ordinal))
                {
                    yield return key;
                }
            }
        }

        public bool FileExists(string filePath) => files.ContainsKey(filePath);

        public Task<string> ReadAllTextAsync(string filePath, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return files.TryGetValue(filePath, out var content)
                ? Task.FromResult(content)
                : Task.FromException<string>(new FileNotFoundException($"File not found: {filePath}", filePath));
        }
    }
}
