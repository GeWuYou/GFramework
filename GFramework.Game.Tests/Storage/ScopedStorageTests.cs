// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text;
using System.Threading;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Data;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Storage;

/// <summary>
///     验证 <see cref="ScopedStorage" /> 的键前缀拼接、嵌套作用域、同步/异步委托与快照备份契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class ScopedStorageTests
{
    private static readonly string[] ExpectedScopedDir = ["slot1/dir"];

    /// <summary>验证非空前缀与嵌套 Scope 的同步读写、回退与删除操作均按层级拼接键名。</summary>
    [Test]
    public void SyncScopedOperations_ShouldPrefixKeysAndDelegateToInnerStorage()
    {
        var inner = new RecordingBackupStorage();
        var scoped = new ScopedStorage(inner, "slot1");

        scoped.Write("profile", "alice");
        var child = scoped.Scope("nested");
        child.Write("flag", value: true);

        Assert.Multiple(() =>
        {
            Assert.That(scoped.Exists("profile"), Is.True);
            Assert.That(scoped.Read<string>("profile"), Is.EqualTo("alice"));
            Assert.That(scoped.Read("missing", "fallback"), Is.EqualTo("fallback"));
            Assert.That(child.Read<bool>("flag"), Is.True);
            Assert.That(inner.Data.ContainsKey("slot1/profile"), Is.True);
            Assert.That(inner.Data.ContainsKey("slot1/nested/flag"), Is.True);
        });

        scoped.Delete("profile");
        Assert.That(scoped.Exists("profile"), Is.False);
    }

    /// <summary>验证非空前缀的异步读写删查与目录列举操作均按层级拼接路径。</summary>
    [Test]
    public async Task AsyncScopedOperations_ShouldPrefixKeysAndDelegateToInnerStorage()
    {
        var inner = new RecordingBackupStorage();
        var scoped = new ScopedStorage(inner, "slot1");

        await scoped.WriteAsync("stats", 42).ConfigureAwait(false);
        await scoped.CreateDirectoryAsync("saves").ConfigureAwait(false);

        var statsExists = await scoped.ExistsAsync("stats").ConfigureAwait(false);
        var statsValue = await scoped.ReadAsync<int>("stats").ConfigureAwait(false);
        var savesDirExists = await scoped.DirectoryExistsAsync("saves").ConfigureAwait(false);
        var directories = await scoped.ListDirectoriesAsync("dir").ConfigureAwait(false);
        var files = await scoped.ListFilesAsync("dir").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(statsExists, Is.True);
            Assert.That(statsValue, Is.EqualTo(42));
            Assert.That(savesDirExists, Is.True);
            Assert.That(directories, Is.EqualTo(ExpectedScopedDir));
            Assert.That(files, Is.EqualTo(ExpectedScopedDir));
        });

        await scoped.DeleteAsync("stats").ConfigureAwait(false);
        Assert.That(await scoped.ExistsAsync("stats").ConfigureAwait(false), Is.False);
    }

    /// <summary>验证空前缀时键名保持原样传递。</summary>
    [Test]
    public void EmptyPrefix_ShouldPassKeyThroughUnchanged()
    {
        var inner = new RecordingBackupStorage();
        var scoped = new ScopedStorage(inner, string.Empty);

        scoped.Write("rootKey", 7);

        Assert.That(inner.Data.ContainsKey("rootKey"), Is.True);
        Assert.That(scoped.Read<int>("rootKey"), Is.EqualTo(7));
    }

    /// <summary>验证底层存储实现 IStorageBackup 时正确委托快照读写与反序列化。</summary>
    [Test]
    public async Task BackupOperations_WhenSupported_DelegateWithPrefixedKey()
    {
        var inner = new RecordingBackupStorage();
        var scoped = new ScopedStorage(inner, "backup");
        var snapshot = new StorageSnapshot(Encoding.UTF8.GetBytes("{\"value\":99}"));

        await scoped.WriteSnapshotAsync("state", snapshot, CancellationToken.None).ConfigureAwait(false);
        var loaded = await scoped.ReadSnapshotAsync("state", CancellationToken.None).ConfigureAwait(false);
        var deserialized = scoped.DeserializeSnapshot<string>(loaded);

        Assert.Multiple(() =>
        {
            Assert.That(inner.Snapshots.ContainsKey("backup/state"), Is.True);
            Assert.That(loaded.Fingerprint, Is.EqualTo(snapshot.Fingerprint));
            Assert.That(loaded.ReadText(), Is.EqualTo("{\"value\":99}"));
            Assert.That(deserialized, Is.EqualTo("{\"value\":99}"));
        });
    }

    /// <summary>验证底层存储未实现 IStorageBackup 时快照操作立即抛出 NotSupportedException。</summary>
    [Test]
    public async Task BackupOperations_WhenUnsupported_ThrowNotSupportedException()
    {
        var inner = new Mock<IStorage>();
        var scoped = new ScopedStorage(inner.Object, "plain");
        var snapshot = new StorageSnapshot(Encoding.UTF8.GetBytes("{}"));

        await Assert.ThrowsAsync<NotSupportedException>(() => scoped.ReadSnapshotAsync("k")).ConfigureAwait(false);
        Assert.Throws<NotSupportedException>(() => scoped.DeserializeSnapshot<string>(snapshot));
        await Assert.ThrowsAsync<NotSupportedException>(() => scoped.WriteSnapshotAsync("k", snapshot)).ConfigureAwait(false);
        await Assert.ThrowsAsync<NotSupportedException>(() => scoped.TryCreateSnapshotAsync("k", snapshot)).ConfigureAwait(false);
    }

    /// <summary>验证底层存储实现 IExclusiveSnapshotStorage 时正确按作用域前缀委托原子排他创建。</summary>
    [Test]
    public async Task ExclusiveSnapshotOperations_WhenSupported_DelegateWithPrefixedKey()
    {
        var inner = new InMemoryStorage();
        var scoped = new ScopedStorage(inner, "slot1");
        var nested = (ScopedStorage)scoped.Scope("nested");
        var first = new StorageSnapshot(Encoding.UTF8.GetBytes("{\"v\":1}"));
        var second = new StorageSnapshot(Encoding.UTF8.GetBytes("{\"v\":2}"));

        var createdFirst = await scoped.TryCreateSnapshotAsync("save", first, CancellationToken.None).ConfigureAwait(false);
        var createdDuplicate = await scoped.TryCreateSnapshotAsync("save", second, CancellationToken.None).ConfigureAwait(false);
        var createdNested = await nested.TryCreateSnapshotAsync("checkpoint", first, CancellationToken.None).ConfigureAwait(false);

        var storedMain = await inner.ReadSnapshotAsync("slot1/save", CancellationToken.None).ConfigureAwait(false);
        var storedNested = await inner.ReadSnapshotAsync("slot1/nested/checkpoint", CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(createdFirst, Is.True);
            Assert.That(createdDuplicate, Is.False);
            Assert.That(createdNested, Is.True);
            Assert.That(storedMain.ReadText(), Is.EqualTo("{\"v\":1}"));
            Assert.That(storedNested.ReadText(), Is.EqualTo("{\"v\":1}"));
        });
    }

    /// <summary>验证底层存储仅实现 IStorageBackup 而未实现 IExclusiveSnapshotStorage 时，TryCreateSnapshotAsync 抛出 NotSupportedException，但 VersionedDocumentStore 仍可平滑降级建档。</summary>
    [Test]
    public async Task VersionedDocumentStore_WithScopedStorage_ShouldForwardOrFallbackExclusiveCreate()
    {
        var backupOnly = new RecordingBackupStorage();
        var scopedBackupOnly = new ScopedStorage(backupOnly, "legacy");
        var snapshot = new StorageSnapshot(Encoding.UTF8.GetBytes("v1"));

        await Assert.ThrowsAsync<NotSupportedException>(
            () => scopedBackupOnly.TryCreateSnapshotAsync("doc", snapshot)).ConfigureAwait(false);

        using var store = new VersionedDocumentStore<string>(
            scopedBackupOnly,
            "doc",
            static value => value,
            static raw => DocumentParseResult.Valid(raw));
        var missing = new DocumentLoadResult<string>(DocumentLoadStatus.Missing, default);

        var saved = await store.SaveGuardedAsync("hello", missing).ConfigureAwait(false);
        var stored = await backupOnly.ReadSnapshotAsync("legacy/doc").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(saved.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(stored.ReadText(), Is.EqualTo("hello"));
        });
    }

    /// <summary>记录全部键与快照写入的内存测试存储实现。</summary>
    private sealed class RecordingBackupStorage : IStorage, IStorageBackup
    {
        /// <summary>获取内存键值表。</summary>
        public Dictionary<string, object?> Data
        {
            get;
        } = new(StringComparer.Ordinal);

        /// <summary>获取已创建的目录集合。</summary>
        public HashSet<string> Directories
        {
            get;
        } = new(StringComparer.Ordinal);

        /// <summary>获取已保存的快照字典。</summary>
        public Dictionary<string, StorageSnapshot> Snapshots
        {
            get;
        } = new(StringComparer.Ordinal);

        /// <inheritdoc />
        public bool Exists(string key) => Data.ContainsKey(key);

        /// <inheritdoc />
        public Task<bool> ExistsAsync(string key) => Task.FromResult(Data.ContainsKey(key));

        /// <inheritdoc />
        public T Read<T>(string key) => (T)Data[key]!;

        /// <inheritdoc />
        public T Read<T>(string key, T defaultValue) => Data.TryGetValue(key, out var value) ? (T)value! : defaultValue;

        /// <inheritdoc />
        public Task<T> ReadAsync<T>(string key) => Task.FromResult((T)Data[key]!);

        /// <inheritdoc />
        public void Write<T>(string key, T value) => Data[key] = value;

        /// <inheritdoc />
        public Task WriteAsync<T>(string key, T value)
        {
            Data[key] = value;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public void Delete(string key) => Data.Remove(key);

        /// <inheritdoc />
        public Task DeleteAsync(string key)
        {
            Data.Remove(key);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "") =>
            Task.FromResult<IReadOnlyList<string>>([path]);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListFilesAsync(string path = "") =>
            Task.FromResult<IReadOnlyList<string>>([path]);

        /// <inheritdoc />
        public Task<bool> DirectoryExistsAsync(string path) => Task.FromResult(Directories.Contains(path));

        /// <inheritdoc />
        public Task CreateDirectoryAsync(string path)
        {
            Directories.Add(path);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default) =>
            Task.FromResult(Snapshots.TryGetValue(key, out var snapshot)
                ? snapshot
                : new StorageSnapshot([]));

        /// <inheritdoc />
        public T DeserializeSnapshot<T>(StorageSnapshot snapshot) => (T)(object)snapshot.ReadText();

        /// <inheritdoc />
        public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            Snapshots[key] = snapshot;
            return Task.CompletedTask;
        }
    }
}
