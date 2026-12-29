// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Config;
using GFramework.Game.Data;
using GFramework.Game.Storage;
using GFramework.Game.Yaml.Config;

namespace GFramework.Benchmarks.Game;

/// <summary>
///     测量 <see cref="YamlConfigLoader" /> 批量配置表加载与 UTF-8 <see cref="VersionedDocumentStore{T}" /> 文档存档读写往返性能。
/// </summary>
[BenchmarkCategory("Macro")]
public partial class ConfigAndSaveBenchmarks
{
    private string _configRoot = null!;
    private YamlConfigLoader _configLoader = null!;
    private InMemoryStorage _memoryStorage = null!;
    private VersionedDocumentStore<BenchmarkSaveData> _documentStore = null!;
    private BenchmarkSaveData _sampleSave = null!;

    /// <summary>
    ///     准备临时 YAML 配置目录与内存 UTF-8 版本化文档存储。
    /// </summary>
    [GlobalSetup]
    public void Setup()
    {
        _configRoot = Path.Combine(Path.GetTempPath(), "GFramework.Benchmarks.Config", Guid.NewGuid().ToString("N"));
        var monsterDir = Path.Combine(_configRoot, "monster");
        Directory.CreateDirectory(monsterDir);

        for (var i = 1; i <= 20; i++)
        {
            var yaml = string.Create(
                CultureInfo.InvariantCulture,
                $"id: {i}\nname: Monster_{i}\nhp: {i * 25}\nattack: {i * 3}\n");
            File.WriteAllText(
                Path.Combine(monsterDir, string.Create(CultureInfo.InvariantCulture, $"monster_{i}.yaml")),
                yaml,
                Encoding.UTF8);
        }

        _configLoader = new YamlConfigLoader(_configRoot)
            .RegisterTable<int, MonsterConfig>("monster", "monster", static config => config.Id);

        _memoryStorage = new InMemoryStorage();
        _documentStore = VersionedDocumentStore.CreateUtf8(
            _memoryStorage,
            "saves/slot_1/save.json",
            static data => JsonSerializer.SerializeToUtf8Bytes(data, BenchmarkSaveJsonContext.Default.BenchmarkSaveData),
            static utf8 =>
            {
                var parsed = JsonSerializer.Deserialize(utf8.Span, BenchmarkSaveJsonContext.Default.BenchmarkSaveData);
                return parsed is null
                    ? DocumentParseResult.Corrupt<BenchmarkSaveData>("Null payload.")
                    : DocumentParseResult.Valid(parsed);
            });

        _sampleSave = new BenchmarkSaveData
        {
            PlayerName = "Hero",
            Level = 42,
            Gold = 98_765,
            Health = 250.5f,
        };
    }

    /// <summary>
    ///     删除基准准备的临时 YAML 目录并释放文档协调器。
    /// </summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _documentStore.Dispose();
        if (Directory.Exists(_configRoot))
        {
            Directory.Delete(_configRoot, recursive: true);
        }
    }

    /// <summary>
    ///     测量 <see cref="YamlConfigLoader.LoadAsync" /> 从目录扫描并反序列化 20 份 YAML 配置表的耗时。
    /// </summary>
    /// <returns>成功加载的表记录数。</returns>
    [Benchmark]
    public async Task<int> YamlConfigLoader_LoadTableAsync()
    {
        var registry = new ConfigRegistry();
        await _configLoader.LoadAsync(registry).ConfigureAwait(false);
        return registry.GetTable<int, MonsterConfig>("monster").Count;
    }

    /// <summary>
    ///     测量 UTF-8 <see cref="VersionedDocumentStore{T}" /> 基于内存存储完成一次文档存档写入与读取的开销。
    /// </summary>
    /// <returns>读取还原后的金币数值。</returns>
    [Benchmark]
    public async Task<int> VersionedDocumentStore_SaveAndLoadRoundTripAsync()
    {
        _ = await _documentStore.SaveAsync(_sampleSave).ConfigureAwait(false);
        var loaded = await _documentStore.LoadAsync().ConfigureAwait(false);
        return loaded.Value!.Gold;
    }

    /// <summary>
    ///     YAML 配置加载基准使用的怪物配置 DTO。
    /// </summary>
    public sealed class MonsterConfig
    {
        /// <summary>获取或设置怪物主键。</summary>
        public int Id
        {
            get; set;
        }

        /// <summary>获取或设置怪物名称。</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>获取或设置生命值。</summary>
        public int Hp
        {
            get; set;
        }

        /// <summary>获取或设置攻击力。</summary>
        public int Attack
        {
            get; set;
        }
    }

    /// <summary>
    ///     文档存档基准使用的玩家存档 DTO。
    /// </summary>
    public sealed class BenchmarkSaveData : IData
    {
        /// <summary>获取或设置玩家名称。</summary>
        public string PlayerName { get; set; } = string.Empty;

        /// <summary>获取或设置玩家等级。</summary>
        public int Level
        {
            get; set;
        }

        /// <summary>获取或设置金币数量。</summary>
        public int Gold
        {
            get; set;
        }

        /// <summary>获取或设置当前生命值。</summary>
        public float Health
        {
            get; set;
        }
    }

    [JsonSerializable(typeof(BenchmarkSaveData))]
    private sealed partial class BenchmarkSaveJsonContext : JsonSerializerContext;
}
