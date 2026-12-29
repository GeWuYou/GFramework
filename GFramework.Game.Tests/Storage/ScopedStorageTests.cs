// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using System.Threading;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Storage;

/// <summary>
///     验证精简后的全异步 <see cref="ScopedStorage" /> 键前缀拼接、嵌套作用域、一等快照读写与排他建档委托契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ScopedStorageTests
{
    private static readonly string[] ExpectedScopedDir = ["slot1/dir"];

    /// <summary>验证非空前缀与嵌套 Scope 的异步读写、删除与目录列举均按层级拼接路径。</summary>
    [Test]
    public async Task AsyncScopedOperations_ShouldPrefixKeysAndDelegateToInnerStorage()
    {
        var inner = new RecordingStorage();
        var scoped = new ScopedStorage(inner, "slot1");
        var child = scoped.Scope("nested");

        await scoped.WriteAsync("stats", 42).ConfigureAwait(false);
        await child.WriteAsync("flag", value: true).ConfigureAwait(false);
        await scoped.CreateDirectoryAsync("saves").ConfigureAwait(false);

        var statsExists = await scoped.ExistsAsync("stats").ConfigureAwait(false);
        var statsValue = await scoped.ReadAsync<int>("stats").ConfigureAwait(false);
        var childFlag = await child.ReadAsync<bool>("flag").ConfigureAwait(false);
        var savesDirExists = await scoped.DirectoryExistsAsync("saves").ConfigureAwait(false);
        var directories = await scoped.ListDirectoriesAsync("dir").ConfigureAwait(false);
        var files = await scoped.ListFilesAsync("dir").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(statsExists, Is.True);
            Assert.That(statsValue, Is.EqualTo(42));
            Assert.That(childFlag, Is.True);
            Assert.That(inner.Data.ContainsKey("slot1/stats"), Is.True);
            Assert.That(inner.Data.ContainsKey("slot1/nested/flag"), Is.True);
            Assert.That(savesDirExists, Is.True);
            Assert.That(directories, Is.EqualTo(ExpectedScopedDir));
            Assert.That(files, Is.EqualTo(ExpectedScopedDir));
        });

        await scoped.DeleteAsync("stats").ConfigureAwait(false);
        Assert.That(await scoped.ExistsAsync("stats").ConfigureAwait(false), Is.False);
    }

    /// <summary>验证空前缀时键名保持原样传递。</summary>
    [Test]
    public async Task EmptyPrefix_ShouldPassKeyThroughUnchanged()
    {
        var inner = new RecordingStorage();
        var scoped = new ScopedStorage(inner, string.Empty);

        await scoped.WriteAsync("rootKey", 7).ConfigureAwait(false);

        Assert.That(inner.Data.ContainsKey("rootKey"), Is.True);
        Assert.That(await scoped.ReadAsync<int>("rootKey").ConfigureAwait(false), Is.EqualTo(7));
    }

    /// <summary>验证 ScopedStorage 直接按前缀委托一等快照读写与原子排他建档，并无缝协作 VersionedDocumentStore。</summary>
    [Test]
    public async Task SnapshotAndExclusiveOperations_ShouldDelegateWithPrefixedKey()
    {
        var inner = new InMemoryStorage();
        var scoped = new ScopedStorage(inner, "slot1");
        var nested = scoped.Scope("nested");
        var first = new StorageSnapshot(Encoding.UTF8.GetBytes("{\"v\":1}"));
        var second = new StorageSnapshot(Encoding.UTF8.GetBytes("{\"v\":2}"));

        var createdFirst = await scoped.TryCreateSnapshotAsync("save", first, CancellationToken.None).ConfigureAwait(false);
        var createdDuplicate = await scoped.TryCreateSnapshotAsync("save", second, CancellationToken.None).ConfigureAwait(false);
        var createdNested = await nested.TryCreateSnapshotAsync("checkpoint", first, CancellationToken.None).ConfigureAwait(false);

        var storedMain = await scoped.ReadSnapshotAsync("save", CancellationToken.None).ConfigureAwait(false);
        var storedNested = await inner.ReadSnapshotAsync("slot1/nested/checkpoint", CancellationToken.None).ConfigureAwait(false);

        await scoped.WriteSnapshotAsync("save", second, CancellationToken.None).ConfigureAwait(false);
        var overwritten = await inner.ReadSnapshotAsync("slot1/save", CancellationToken.None).ConfigureAwait(false);

        using var docStore = new VersionedDocumentStore<string>(
            scoped,
            "doc",
            static value => value,
            static raw => DocumentParseResult.Valid(raw));
        var saved = await docStore.SaveGuardedAsync("hello", new DocumentLoadResult<string>(DocumentLoadStatus.Missing, default))
            .ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(createdFirst, Is.True);
            Assert.That(createdDuplicate, Is.False);
            Assert.That(createdNested, Is.True);
            Assert.That(storedMain.ReadText(), Is.EqualTo("{\"v\":1}"));
            Assert.That(storedNested.ReadText(), Is.EqualTo("{\"v\":1}"));
            Assert.That(overwritten.ReadText(), Is.EqualTo("{\"v\":2}"));
            Assert.That(saved.Status, Is.EqualTo(DocumentSaveStatus.Saved));
        });
    }

    private sealed class RecordingStorage : IStorage
    {
        public Dictionary<string, object?> Data { get; } = new(StringComparer.Ordinal);
        /// <summary>获取测试存储中已创建的目录集合。</summary>
        public HashSet<string> Directories { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, StorageSnapshot> Snapshots { get; } = new(StringComparer.Ordinal);

        /// <inheritdoc />
        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) =>
            Task.FromResult(Data.ContainsKey(key));

        /// <inheritdoc />
        public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default) =>
            Task.FromResult((T)Data[key]!);

        /// <inheritdoc />
        public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default)
        {
            Data[key] = value;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
        {
            Data.Remove(key);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default) =>
            Task.FromResult(Snapshots.TryGetValue(key, out var snapshot) ? snapshot : new StorageSnapshot([]));

        /// <inheritdoc />
        public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            Snapshots[key] = snapshot;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default) =>
            Task.FromResult(Snapshots.TryAdd(key, snapshot));

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>([path]);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>([path]);

        /// <inheritdoc />
        public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default) =>
            Task.FromResult(Directories.Contains(path));

        /// <inheritdoc />
        public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default)
        {
            Directories.Add(path);
            return Task.CompletedTask;
        }
    }
}
