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
///     验证 <see cref="ScopedStorage" />、<see cref="BackupScopedStorage" /> 与
///     <see cref="ExclusiveBackupScopedStorage" /> 的键前缀拼接、嵌套作用域与严格里氏替换能力契约。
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

    /// <summary>验证基础 ScopedStorage 与 ScopedStorage.Create 严格按底层能力返回精确类型，绝不伪造可选接口。</summary>
    [Test]
    public void Create_AndConstructors_ShouldStrictlyRespectInnerCapabilities()
    {
        var plain = new Mock<IStorage>().Object;
        var backupOnly = new RecordingBackupStorage();
        var full = new InMemoryStorage();

        var plainScoped = ScopedStorage.Create(plain, "plain");
        var backupScoped = ScopedStorage.Create(backupOnly, "backup");
        var fullScoped = ScopedStorage.Create(full, "full");
        var directPlain = new ScopedStorage(full, "direct");

        Assert.Multiple(() =>
        {
            Assert.That(plainScoped, Is.Not.InstanceOf<IStorageBackup>());
            Assert.That(plainScoped, Is.Not.InstanceOf<IExclusiveSnapshotStorage>());
            Assert.That(directPlain, Is.Not.InstanceOf<IStorageBackup>());
            Assert.That(directPlain, Is.Not.InstanceOf<IExclusiveSnapshotStorage>());

            Assert.That(backupScoped, Is.InstanceOf<BackupScopedStorage>());
            Assert.That(backupScoped, Is.InstanceOf<IStorageBackup>());
            Assert.That(backupScoped, Is.Not.InstanceOf<IExclusiveSnapshotStorage>());
            Assert.That(backupScoped.Scope("child"), Is.InstanceOf<BackupScopedStorage>());
            Assert.That(backupScoped.Scope("child"), Is.Not.InstanceOf<IExclusiveSnapshotStorage>());

            Assert.That(fullScoped, Is.InstanceOf<ExclusiveBackupScopedStorage>());
            Assert.That(fullScoped, Is.InstanceOf<IStorageBackup>());
            Assert.That(fullScoped, Is.InstanceOf<IExclusiveSnapshotStorage>());
            Assert.That(fullScoped.Scope("child"), Is.InstanceOf<ExclusiveBackupScopedStorage>());

            Assert.Throws<ArgumentException>(() => _ = new BackupScopedStorage(plain, "plain"));
            Assert.Throws<ArgumentException>(() => _ = new ExclusiveBackupScopedStorage(backupOnly, "backup"));
        });
    }

    /// <summary>验证底层存储实现 IStorageBackup 时 BackupScopedStorage 正确委托快照读写与反序列化。</summary>
    [Test]
    public async Task BackupOperations_WhenSupported_DelegateWithPrefixedKey()
    {
        var inner = new RecordingBackupStorage();
        var scoped = (BackupScopedStorage)ScopedStorage.Create(inner, "backup");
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

    /// <summary>验证底层存储同时实现 IExclusiveSnapshotStorage 时正确按作用域前缀委托原子排他创建。</summary>
    [Test]
    public async Task ExclusiveSnapshotOperations_WhenSupported_DelegateWithPrefixedKey()
    {
        var inner = new InMemoryStorage();
        var scoped = (ExclusiveBackupScopedStorage)ScopedStorage.Create(inner, "slot1");
        var nested = (ExclusiveBackupScopedStorage)scoped.Scope("nested");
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

    /// <summary>验证仅实现 IStorageBackup 的底层存储经 ScopedStorage.Create 包装后不暴露 IExclusiveSnapshotStorage，且 VersionedDocumentStore 平滑建档。</summary>
    [Test]
    public async Task VersionedDocumentStore_WithBackupOnlyScopedStorage_ShouldFallbackWithoutNotSupportedException()
    {
        var backupOnly = new RecordingBackupStorage();
        var scopedBackupOnly = ScopedStorage.Create(backupOnly, "legacy");

        Assert.Multiple(() =>
        {
            Assert.That(scopedBackupOnly, Is.InstanceOf<IStorageBackup>());
            Assert.That(scopedBackupOnly, Is.Not.InstanceOf<IExclusiveSnapshotStorage>());
        });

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
