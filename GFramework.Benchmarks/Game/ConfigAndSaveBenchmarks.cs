// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Config;
using GFramework.Game.Yaml.Config;
using GFramework.Game.Data;
using RuntimeJsonSerializer = GFramework.Game.Serializer.JsonSerializer;

namespace GFramework.Benchmarks.Game;

/// <summary>
///     测量 <see cref="YamlConfigLoader" /> 批量配置表加载与 <see cref="SaveRepository{TSaveData}" /> 文档存档读写往返性能。
/// </summary>
[BenchmarkCategory("Macro")]
public class ConfigAndSaveBenchmarks
{
    private string _configRoot = null!;
    private YamlConfigLoader _configLoader = null!;
    private InMemoryBackupStorage _memoryStorage = null!;
    private SaveRepository<BenchmarkSaveData> _saveRepository = null!;
    private BenchmarkSaveData _sampleSave = null!;

    /// <summary>
    ///     准备临时 YAML 配置目录与内存文档存档仓储。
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

        _memoryStorage = new InMemoryBackupStorage(new RuntimeJsonSerializer());
        _saveRepository = new SaveRepository<BenchmarkSaveData>(
            _memoryStorage,
            new SaveConfiguration { SaveRoot = "saves", SaveFileName = "save" },
            new SaveRepositoryOptions<BenchmarkSaveData>
            {
                GameId = "benchmark-game",
                CurrentVersion = 1,
                Codec = new JsonSaveDocumentCodec(),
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
    ///     删除基准准备的临时 YAML 目录。
    /// </summary>
    [GlobalCleanup]
    public void Cleanup()
    {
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
    ///     测量 <see cref="SaveRepository{TSaveData}" /> 基于内存备份存储完成一次文档存档写入与读取的开销。
    /// </summary>
    /// <returns>读取还原后的金币数值。</returns>
    [Benchmark]
    public async Task<int> SaveRepository_SaveAndLoadRoundTripAsync()
    {
        await _saveRepository.SaveAsync(1, _sampleSave).ConfigureAwait(false);
        var loaded = await _saveRepository.LoadAsync(1).ConfigureAwait(false);
        return loaded.Gold;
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

    /// <summary>
    ///     仅用于隔离磁盘抖动的内存存储与无损快照实现。
    /// </summary>
    /// <param name="serializer">用于对象与 JSON 文本互转的序列化器。</param>
    private sealed class InMemoryBackupStorage(RuntimeJsonSerializer serializer) : IStorage, IStorageBackup
    {
        private readonly Dictionary<string, byte[]> _entries = new(StringComparer.Ordinal);

        /// <inheritdoc />
        public bool Exists(string key) => _entries.ContainsKey(key);

        /// <inheritdoc />
        public Task<bool> ExistsAsync(string key) => Task.FromResult(_entries.ContainsKey(key));

        /// <inheritdoc />
        public T Read<T>(string key) => ReadCore<T>(key);

        /// <inheritdoc />
        public T Read<T>(string key, T defaultValue)
        {
            return _entries.TryGetValue(key, out var bytes)
                ? serializer.Deserialize<T>(Encoding.UTF8.GetString(bytes))
                : defaultValue;
        }

        /// <inheritdoc />
        public Task<T> ReadAsync<T>(string key) => Task.FromResult(ReadCore<T>(key));

        /// <inheritdoc />
        public void Write<T>(string key, T value) => WriteCore(key, value);

        /// <inheritdoc />
        public Task WriteAsync<T>(string key, T value)
        {
            WriteCore(key, value);
            return Task.CompletedTask;
        }

        private T ReadCore<T>(string key)
        {
            if (!_entries.TryGetValue(key, out var bytes))
            {
                throw new FileNotFoundException($"Key '{key}' was not found.", key);
            }

            return serializer.Deserialize<T>(Encoding.UTF8.GetString(bytes));
        }

        private void WriteCore<T>(string key, T value)
        {
            _entries[key] = Encoding.UTF8.GetBytes(serializer.Serialize(value));
        }

        /// <inheritdoc />
        public void Delete(string key) => _entries.Remove(key);

        /// <inheritdoc />
        public Task DeleteAsync(string key)
        {
            _entries.Remove(key);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "") =>
            Task.FromResult<IReadOnlyList<string>>([]);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListFilesAsync(string path = "") =>
            Task.FromResult<IReadOnlyList<string>>([.. _entries.Keys]);

        /// <inheritdoc />
        public Task<bool> DirectoryExistsAsync(string path) => Task.FromResult(true);

        /// <inheritdoc />
        public Task CreateDirectoryAsync(string path) => Task.CompletedTask;

        /// <inheritdoc />
        public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!_entries.TryGetValue(key, out var bytes))
            {
                throw new FileNotFoundException($"Key '{key}' was not found.", key);
            }

            return Task.FromResult(new StorageSnapshot(bytes));
        }

        /// <inheritdoc />
        public T DeserializeSnapshot<T>(StorageSnapshot snapshot)
        {
            ArgumentNullException.ThrowIfNull(snapshot);
            return serializer.Deserialize<T>(Encoding.UTF8.GetString(snapshot.ToArray()));
        }

        /// <inheritdoc />
        public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ArgumentNullException.ThrowIfNull(snapshot);
            _entries[key] = snapshot.ToArray();
            return Task.CompletedTask;
        }
    }
}
