// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Data;
using GFramework.Game.Serializer;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="DataRepository" /> 在支持与不支持 <see cref="IStorageBackup" /> 的底层存储上执行备份时的无损快照与回退行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class DataRepositoryBackupTests
{
    /// <summary>
    ///     验证底层存储支持 <see cref="IStorageBackup" /> 时，覆盖已有数据会无损保留原始字节中的未知字段与排版。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task SaveAsync_WithBackupStorage_ShouldPreserveRawUnknownFieldsLosslesslyInBackup()
    {
        var storage = new InMemoryStorage(new JsonSerializer());
        const string originalRaw = "{\n  \"Value\": 1,\n  \"LegacyExtra\": \"preserve-me\",\n  \"Nested\": { \"flag\": true }\n}";
        await storage.WriteSnapshotAsync(
            "profile/options",
            new StorageSnapshot(Encoding.UTF8.GetBytes(originalRaw))).ConfigureAwait(false);

        var repository = new DataRepository(
            storage,
            new DataRepositoryOptions { AutoBackup = true, EnableEvents = false });
        var location = new TestDataLocation("options", namespaceValue: "profile");

        await repository.SaveAsync(location, new TestSimpleData { Value = 42 }).ConfigureAwait(false);

        var current = await repository.LoadAsync<TestSimpleData>(location).ConfigureAwait(false);
        var backupSnapshot = await storage.ReadSnapshotAsync("profile/options.backup").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(current.Value, Is.EqualTo(42));
            Assert.That(backupSnapshot.ReadText(), Is.EqualTo(originalRaw));
        });
    }

    /// <summary>
    ///     验证底层存储支持 <see cref="IStorageBackup" /> 时，原键存在损坏的不可反序列化内容仍可无损备份并完成新值覆盖写入。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task SaveAsync_WithBackupStorage_ShouldPreserveCorruptPayloadLosslesslyInBackup()
    {
        var storage = new InMemoryStorage(new JsonSerializer());
        const string corruptRaw = "{not-valid-json-payload";
        await storage.WriteSnapshotAsync(
            "profile/options",
            new StorageSnapshot(Encoding.UTF8.GetBytes(corruptRaw))).ConfigureAwait(false);

        var repository = new DataRepository(
            storage,
            new DataRepositoryOptions { AutoBackup = true, EnableEvents = false });
        var location = new TestDataLocation("options", namespaceValue: "profile");

        await repository.SaveAsync(location, new TestSimpleData { Value = 99 }).ConfigureAwait(false);

        var current = await repository.LoadAsync<TestSimpleData>(location).ConfigureAwait(false);
        var backupSnapshot = await storage.ReadSnapshotAsync("profile/options.backup").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(current.Value, Is.EqualTo(99));
            Assert.That(backupSnapshot.ReadText(), Is.EqualTo(corruptRaw));
        });
    }

    /// <summary>
    ///     验证底层存储未实现 <see cref="IStorageBackup" />（含经 <see cref="ScopedStorage.Create" /> 包装的场景）时，
    ///     不暴露 <see cref="IStorageBackup" /> 且自动回退到按当前类型的读写备份。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task SaveAsync_WithPlainAndScopedPlainStorage_ShouldFallbackToTypedBackup()
    {
        var plainStorage = new PlainDictionaryStorage();
        var scopedStorage = ScopedStorage.Create(plainStorage, "ns");
        Assert.That(scopedStorage, Is.Not.InstanceOf<IStorageBackup>());

        var repository = new DataRepository(
            scopedStorage,
            new DataRepositoryOptions { AutoBackup = true, EnableEvents = false });
        var location = new TestDataLocation("options");

        await repository.SaveAsync(location, new TestSimpleData { Value = 7 }).ConfigureAwait(false);
        await repository.SaveAsync(location, new TestSimpleData { Value = 8 }).ConfigureAwait(false);

        var current = await repository.LoadAsync<TestSimpleData>(location).ConfigureAwait(false);
        var backup = await scopedStorage.ReadAsync<TestSimpleData>("options.backup").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(current.Value, Is.EqualTo(8));
            Assert.That(backup.Value, Is.EqualTo(7));
        });
    }

    /// <summary>
    ///     验证支持 <see cref="IStorageBackup" /> 的底层存储经 <see cref="ScopedStorage.Create" /> 包装后，
    ///     <see cref="DataRepository" /> 仍执行无损原始字节快照备份。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task SaveAsync_WithScopedBackupStorage_ShouldPreserveRawPayloadLosslessly()
    {
        var inner = new InMemoryStorage(new JsonSerializer());
        const string originalRaw = "{\"Value\":3,\"UnknownField\":\"keep\"}";
        await inner.WriteSnapshotAsync(
            "ns/options",
            new StorageSnapshot(Encoding.UTF8.GetBytes(originalRaw))).ConfigureAwait(false);

        var scoped = ScopedStorage.Create(inner, "ns");
        Assert.That(scoped, Is.InstanceOf<BackupScopedStorage>());

        var repository = new DataRepository(
            scoped,
            new DataRepositoryOptions { AutoBackup = true, EnableEvents = false });
        var location = new TestDataLocation("options");

        await repository.SaveAsync(location, new TestSimpleData { Value = 15 }).ConfigureAwait(false);
        var backupSnapshot = await inner.ReadSnapshotAsync("ns/options.backup").ConfigureAwait(false);

        Assert.That(backupSnapshot.ReadText(), Is.EqualTo(originalRaw));
    }

    private sealed class PlainDictionaryStorage : IStorage
    {
        private readonly Dictionary<string, object?> _values = new(StringComparer.Ordinal);

        /// <inheritdoc />
        public bool Exists(string key) => _values.ContainsKey(key);

        /// <inheritdoc />
        public Task<bool> ExistsAsync(string key) => Task.FromResult(_values.ContainsKey(key));

        /// <inheritdoc />
        public T Read<T>(string key) => (T)_values[key]!;

        /// <inheritdoc />
        public T Read<T>(string key, T defaultValue) => _values.TryGetValue(key, out var value) ? (T)value! : defaultValue;

        /// <inheritdoc />
        public Task<T> ReadAsync<T>(string key) => Task.FromResult((T)_values[key]!);

        /// <inheritdoc />
        public void Write<T>(string key, T value) => _values[key] = value;

        /// <inheritdoc />
        public Task WriteAsync<T>(string key, T value)
        {
            _values[key] = value;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public void Delete(string key) => _values.Remove(key);

        /// <inheritdoc />
        public Task DeleteAsync(string key)
        {
            _values.Remove(key);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "") =>
            Task.FromResult<IReadOnlyList<string>>([]);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListFilesAsync(string path = "") =>
            Task.FromResult<IReadOnlyList<string>>([]);

        /// <inheritdoc />
        public Task<bool> DirectoryExistsAsync(string path) => Task.FromResult(false);

        /// <inheritdoc />
        public Task CreateDirectoryAsync(string path) => Task.CompletedTask;
    }
}
