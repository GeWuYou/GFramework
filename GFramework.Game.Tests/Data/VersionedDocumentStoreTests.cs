// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="VersionedDocumentStore{T}" /> 的完整加载状态矩阵、指纹乐观锁覆写与 I/O 故障语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class VersionedDocumentStoreTests
{
    /// <summary>缺失后被并发创建、未确认损坏文件以及已失效确认均不能覆盖。</summary>
    [Test]
    public async Task GuardedSave_RechecksOriginal()
    {
        var storage = new InMemoryStorage();
        using var a = CreateStore(storage);
        using var b = CreateStore(storage);
        var missing = await a.LoadAsync().ConfigureAwait(false);
        var doc = new ProfileDoc(2, "A");
        await b.SaveGuardedAsync(doc, missing).ConfigureAwait(false);
        var conflict = await a.SaveGuardedAsync(doc, missing).ConfigureAwait(false);
        Assert.That(conflict.Status, Is.EqualTo(DocumentSaveStatus.Conflict));
        await storage.WriteSnapshotAsync(DocumentKey, new StorageSnapshot([123])).ConfigureAwait(false);
        var corrupt = await a.LoadAsync().ConfigureAwait(false);
        Assert.Throws<InvalidOperationException>(() => { _ = a.SaveGuardedAsync(doc, corrupt); });
        await b.SaveAsync(doc).ConfigureAwait(false);
        var stale = await a.SaveGuardedAsync(doc, corrupt, confirmRecovery: true).ConfigureAwait(false);
        Assert.That(stale.Status, Is.EqualTo(DocumentSaveStatus.Conflict));
    }

    /// <summary>文档存储扩展登记唯一的 <see cref="IStorage" /> 借用单例并拒绝重复注册。</summary>
    [Test]
    public void DocumentStorage_BindsOneBorrowedInstance()
    {
        var storage = new InMemoryStorage();
        var services = new ServiceCollection();
        IStorage borrowed = storage;
        Assert.Throws<ArgumentNullException>(() => services.AddDocumentStorage(null!));
        Assert.That(services, Is.Empty);
        services.AddDocumentStorage(borrowed);
        using var provider = services.BuildServiceProvider();
        Assert.That(provider.GetRequiredService<IStorage>(), Is.SameAs(storage));
        Assert.Throws<InvalidOperationException>(() => services.AddDocumentStorage(storage));
    }

    private const string DocumentKey = "user://profile.json";

    /// <summary>
    ///     验证文件缺失、正常保存、有效读取、旧版不兼容、空内容损坏及 JSON 异常损坏的完整状态矩阵。
    /// </summary>
    [Test]
    public async Task LoadAsync_Should_DistinguishMissingValidIncompatibleAndCorrupt()
    {
        var storage = new InMemoryStorage();
        using var store = CreateStore(storage);

        var missing = await store.LoadAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(missing.Status, Is.EqualTo(DocumentLoadStatus.Missing));
            Assert.That(missing.CanWriteWithoutConfirmation, Is.True);
            Assert.That(missing.RequiresRecoveryConfirmation, Is.False);
            Assert.That(missing.Fingerprint, Is.Null);
        });

        var saveResult = await store.SaveAsync(new ProfileDoc(2, "Commander")).ConfigureAwait(false);
        var valid = await store.LoadAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(saveResult.Succeeded, Is.True);
            Assert.That(valid.IsValid, Is.True);
            Assert.That(valid.Value, Is.EqualTo(new ProfileDoc(2, "Commander")));
            Assert.That(valid.Fingerprint, Is.EqualTo(saveResult.Fingerprint));
        });

        await storage.WriteSnapshotAsync(
            DocumentKey,
            new StorageSnapshot(Encoding.UTF8.GetBytes("""{"Version":1,"Name":"Legacy"}"""))).ConfigureAwait(false);
        var outdated = await store.LoadAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(outdated.Status, Is.EqualTo(DocumentLoadStatus.IncompatibleVersion));
            Assert.That(outdated.RequiresRecoveryConfirmation, Is.True);
            Assert.That(outdated.CanWriteWithoutConfirmation, Is.False);
            Assert.That(outdated.Fingerprint, Is.Not.Null.And.Not.Empty);
        });

        await storage.WriteSnapshotAsync(
            DocumentKey,
            new StorageSnapshot(Encoding.UTF8.GetBytes("   "))).ConfigureAwait(false);
        var emptyCorrupt = await store.LoadAsync().ConfigureAwait(false);
        Assert.That(emptyCorrupt.Status, Is.EqualTo(DocumentLoadStatus.Corrupt));

        await storage.WriteSnapshotAsync(
            DocumentKey,
            new StorageSnapshot(Encoding.UTF8.GetBytes("{not-json"))).ConfigureAwait(false);
        var malformedCorrupt = await store.LoadAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(malformedCorrupt.Status, Is.EqualTo(DocumentLoadStatus.Corrupt));
            Assert.That(malformedCorrupt.Error, Is.InstanceOf<JsonException>());
            Assert.That(malformedCorrupt.Fingerprint, Is.Not.Null);
        });
    }

    /// <summary>
    ///     验证提供 <c>expectedFingerprint</c> 时的乐观锁校验：指纹一致允许覆盖，文件被修改或删除时返回冲突且不覆写。
    /// </summary>
    [Test]
    public async Task SaveAsync_WithExpectedFingerprint_Should_PreventLostUpdates()
    {
        var storage = new InMemoryStorage();
        using var store = CreateStore(storage);

        await storage.WriteSnapshotAsync(
            DocumentKey,
            new StorageSnapshot(Encoding.UTF8.GetBytes("""{"Version":1,"Name":"Old"}"""))).ConfigureAwait(false);
        var firstLoad = await store.LoadAsync().ConfigureAwait(false);

        // Simulate an external change while the user's confirmation dialog is open.
        await storage.WriteSnapshotAsync(
            DocumentKey,
            new StorageSnapshot(Encoding.UTF8.GetBytes("""{"Version":1,"Name":"ExternalEdit"}"""))).ConfigureAwait(false);

        var conflict = await store.SaveAsync(
            new ProfileDoc(2, "Rebuilt"),
            expectedFingerprint: firstLoad.Fingerprint).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(conflict.Status, Is.EqualTo(DocumentSaveStatus.Conflict));
            Assert.That(conflict.Succeeded, Is.False);
            Assert.That(conflict.Fingerprint, Is.Not.EqualTo(firstLoad.Fingerprint));
        });

        // Saving with the fresh fingerprint succeeds.
        var freshLoad = await store.LoadAsync().ConfigureAwait(false);
        var confirmed = await store.SaveAsync(
            new ProfileDoc(2, "Rebuilt"),
            expectedFingerprint: freshLoad.Fingerprint).ConfigureAwait(false);
        Assert.That(confirmed.Succeeded, Is.True);

        // Deleting then saving with an old expected fingerprint reports Conflict rather than recreating.
        var deleted = await store.DeleteAsync().ConfigureAwait(false);
        var missingConflict = await store.SaveAsync(
            new ProfileDoc(2, "Ghost"),
            expectedFingerprint: confirmed.Fingerprint).ConfigureAwait(false);
        var keyExists = await storage.ExistsAsync(DocumentKey).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(deleted.Succeeded, Is.True);
            Assert.That(missingConflict.Status, Is.EqualTo(DocumentSaveStatus.Conflict));
            Assert.That(keyExists, Is.False);
        });
    }

    /// <summary>
    ///     验证指向同一底层 <see cref="IStorage" /> 与键的两个独立 <see cref="VersionedDocumentStore{T}" /> 实例
    ///     并发使用相同预期指纹保存时，严格只允许一个成功，另一个返回 <see cref="DocumentSaveStatus.Conflict" />。
    /// </summary>
    [Test]
    public async Task SaveAsync_WhenTwoStoreInstancesRaceWithSameFingerprint_Should_AllowOnlyOneSave()
    {
        var storage = new InMemoryStorage();
        using var firstStore = CreateStore(storage);
        using var secondStore = CreateStore(storage);

        var initial = await firstStore.SaveAsync(new ProfileDoc(2, "Initial")).ConfigureAwait(false);
        var saveTasks = new[]
        {
            Task.Run(() => firstStore.SaveAsync(new ProfileDoc(2, "WriterA"), expectedFingerprint: initial.Fingerprint)),
            Task.Run(() => secondStore.SaveAsync(new ProfileDoc(2, "WriterB"), expectedFingerprint: initial.Fingerprint)),
        };

        var results = await Task.WhenAll(saveTasks).ConfigureAwait(false);
        var finalLoad = await firstStore.LoadAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(results.Count(static r => r.Status == DocumentSaveStatus.Saved), Is.EqualTo(1));
            Assert.That(results.Count(static r => r.Status == DocumentSaveStatus.Conflict), Is.EqualTo(1));
            Assert.That(finalLoad.IsValid, Is.True);
        });
    }

    /// <summary>
    ///     验证底层 I/O 异常映射为 <see cref="DocumentLoadStatus.ReadFailed" />、<see cref="DocumentSaveStatus.WriteFailed" /> 与删除失败结果。
    /// </summary>
    [Test]
    public async Task IoErrors_Should_BeHandledExplicitly()
    {
        var failingStorage = new FaultingBackupStorage();
        using var store = CreateStore(failingStorage);

        var loadResult = await store.LoadAsync().ConfigureAwait(false);
        var saveResult = await store.SaveAsync(new ProfileDoc(2, "Fail")).ConfigureAwait(false);
        var deleteResult = await store.DeleteAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(loadResult.Status, Is.EqualTo(DocumentLoadStatus.ReadFailed));
            Assert.That(loadResult.Error, Is.InstanceOf<IOException>());
            Assert.That(saveResult.Status, Is.EqualTo(DocumentSaveStatus.WriteFailed));
            Assert.That(saveResult.Error, Is.InstanceOf<UnauthorizedAccessException>());
            Assert.That(deleteResult.Succeeded, Is.False);
            Assert.That(deleteResult.Error, Is.InstanceOf<IOException>());
        });
    }

    /// <summary>
    ///     验证 <see cref="VersionedDocumentStore{T}.DeleteGuardedAsync" /> 在指纹匹配时安全删除、
    ///     外部修改或已删除时返回冲突，并验证物理 <see cref="FileStorage" /> 首次排他建档语义。
    /// </summary>
    [Test]
    public async Task DeleteGuardedAsync_And_ExclusiveFileCreation_Should_PreventLostDeletesAndRaces()
    {
        var storage = new InMemoryStorage();
        using var store = CreateStore(storage);

        var missing = await store.LoadAsync().ConfigureAwait(false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.DeleteGuardedAsync(missing)).ConfigureAwait(false);

        await store.SaveAsync(new ProfileDoc(2, "Origin")).ConfigureAwait(false);
        var loaded = await store.LoadAsync().ConfigureAwait(false);

        // 外部覆盖后，旧指纹守卫删除必须冲突并保留新文档。
        await store.SaveAsync(new ProfileDoc(2, "Newer")).ConfigureAwait(false);
        var conflictDelete = await store.DeleteGuardedAsync(loaded).ConfigureAwait(false);
        var afterConflict = await store.LoadAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(conflictDelete.Succeeded, Is.False);
            Assert.That(conflictDelete.Conflict, Is.True);
            Assert.That(afterConflict.Value, Is.EqualTo(new ProfileDoc(2, "Newer")));
        });

        // 指纹匹配时删除成功，再次使用同一旧结果删除返回冲突。
        var okDelete = await store.DeleteGuardedAsync(afterConflict).ConfigureAwait(false);
        var staleDelete = await store.DeleteGuardedAsync(afterConflict).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(okDelete.Succeeded, Is.True);
            Assert.That(okDelete.Conflict, Is.False);
            Assert.That(staleDelete.Succeeded, Is.False);
            Assert.That(staleDelete.Conflict, Is.True);
        });

        // 物理文件存储排他建档：首次成功，二次返回 false 且不覆盖。
        var tempDir = Path.Combine(Path.GetTempPath(), $"gf-exclusive-{Guid.NewGuid():N}");
        try
        {
            using var fileStorage = new FileStorage(tempDir, GameTestsJsonContext.CreateSerializer(), ".json");
            var firstSnap = new StorageSnapshot(Encoding.UTF8.GetBytes("""{"Version":2,"Name":"First"}"""));
            var secondSnap = new StorageSnapshot(Encoding.UTF8.GetBytes("""{"Version":2,"Name":"Second"}"""));
            var createdFirst = await fileStorage.TryCreateSnapshotAsync("slot", firstSnap).ConfigureAwait(false);
            var createdSecond = await fileStorage.TryCreateSnapshotAsync("slot", secondSnap).ConfigureAwait(false);
            var readBack = await fileStorage.ReadSnapshotAsync("slot").ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(createdFirst, Is.True);
                Assert.That(createdSecond, Is.False);
                Assert.That(readBack.ReadText(), Does.Contain("First"));
            });
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    /// <summary>
    ///     验证 <see cref="GuardedDocumentSlot{T}" /> 的观察指纹追踪、安全保存、冲突保护与守卫清理完整周期。
    /// </summary>
    [Test]
    public async Task GuardedDocumentSlot_Should_TrackObservedFingerprintAcrossLoadSaveAndDelete()
    {
        var storage = new InMemoryStorage();
        var slot = new GuardedDocumentSlot<ProfileDoc>(
            storage,
            DocumentKey,
            static doc => JsonSerializer.Serialize(doc),
            static raw => JsonSerializer.Deserialize<ProfileDoc>(raw) is { Version: 2 } doc
                ? DocumentParseResult.Valid(doc)
                : DocumentParseResult.IncompatibleVersion<ProfileDoc>());
        await using (slot.ConfigureAwait(false))
        {
            // 未加载前不允许保存。
            var unloadedSave = await slot.SaveAsync(new ProfileDoc(2, "Early")).ConfigureAwait(false);
            Assert.That(unloadedSave.Status, Is.EqualTo(DocumentSaveStatus.WriteFailed));

            var missing = await slot.LoadAsync().ConfigureAwait(false);
            Assert.That(missing.Status, Is.EqualTo(DocumentLoadStatus.Missing));

            var saved = await slot.SaveAsync(new ProfileDoc(2, "Alpha")).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(saved.Succeeded, Is.True);
                Assert.That(slot.Status, Is.EqualTo(DocumentLoadStatus.Valid));
                Assert.That(slot.Value, Is.EqualTo(new ProfileDoc(2, "Alpha")));
            });

            // 外部改写后删除与保存均被拒绝。
            await storage.WriteSnapshotAsync(
                DocumentKey,
                new StorageSnapshot(Encoding.UTF8.GetBytes("""{"Version":2,"Name":"External"}"""))).ConfigureAwait(false);
            var conflictDelete = await slot.DeleteObservedAsync().ConfigureAwait(false);
            var conflictSave = await slot.SaveAsync(new ProfileDoc(2, "Stale")).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(conflictDelete.Succeeded, Is.False);
                Assert.That(conflictDelete.Conflict, Is.True);
                Assert.That(conflictSave.Status, Is.EqualTo(DocumentSaveStatus.Conflict));
            });

            // 重新加载后允许守卫删除，状态复位为 Missing。
            await slot.LoadAsync().ConfigureAwait(false);
            var deleted = await slot.DeleteObservedAsync().ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(deleted.Succeeded, Is.True);
                Assert.That(slot.Status, Is.EqualTo(DocumentLoadStatus.Missing));
                Assert.That(slot.Value, Is.Null);
            });
        }
    }

    /// <summary>
    ///     验证守卫槽在遇到损坏文档时，未确认恢复拒绝删除，确认恢复后按指纹安全删除。
    /// </summary>
    [Test]
    public async Task GuardedDocumentSlot_DeleteObservedAsync_RespectsConfirmRecoveryForCorruptDocument()
    {
        var storage = new InMemoryStorage();
        await storage.WriteSnapshotAsync(
            DocumentKey,
            new StorageSnapshot(System.Text.Encoding.UTF8.GetBytes("{corrupt")),
            CancellationToken.None);

        var slot = new GuardedDocumentSlot<ProfileDoc>(
            storage,
            DocumentKey,
            static doc => JsonSerializer.Serialize(doc),
            static raw =>
            {
                var doc = JsonSerializer.Deserialize<ProfileDoc>(raw);
                return doc is { Version: 2 }
                    ? DocumentParseResult.Valid(doc)
                    : DocumentParseResult.Corrupt<ProfileDoc>("Corrupt payload.");
            });
        await using (slot.ConfigureAwait(false))
        {
            var loaded = await slot.LoadAsync().ConfigureAwait(false);
            Assert.That(loaded.Status, Is.EqualTo(DocumentLoadStatus.Corrupt));

            var rejected = await slot.DeleteObservedAsync().ConfigureAwait(false);
            Assert.That(rejected.Succeeded, Is.False);
            Assert.That(rejected.Conflict, Is.True);
            Assert.That(await storage.ExistsAsync(DocumentKey).ConfigureAwait(false), Is.True);

            var confirmed = await slot.DeleteObservedAsync(confirmRecovery: true).ConfigureAwait(false);
            Assert.That(confirmed.Succeeded, Is.True);
            Assert.That(slot.Status, Is.EqualTo(DocumentLoadStatus.Missing));
            Assert.That(await storage.ExistsAsync(DocumentKey).ConfigureAwait(false), Is.False);
        }
    }

    private static VersionedDocumentStore<ProfileDoc> CreateStore(IStorage storage)
    {
        return new VersionedDocumentStore<ProfileDoc>(
            storage,
            DocumentKey,
            static doc => JsonSerializer.Serialize(doc),
            static raw =>
            {
                var doc = JsonSerializer.Deserialize<ProfileDoc>(raw);
                if (doc is null)
                {
                    return DocumentParseResult.Corrupt<ProfileDoc>("Null payload.");
                }

                return doc.Version == 2
                    ? DocumentParseResult.Valid(doc)
                    : DocumentParseResult.IncompatibleVersion<ProfileDoc>(
                        string.Create(CultureInfo.InvariantCulture, $"Unsupported version {doc.Version}."));
            });
    }

    private sealed record ProfileDoc(int Version, string Name);

    private sealed class FaultingBackupStorage : IStorage
    {
        /// <inheritdoc />
        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) => Task.FromResult(false);

        /// <inheritdoc />
        public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default) =>
            Task.FromException<T>(new IOException("Read failure."));

        /// <inheritdoc />
        public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default) =>
            Task.FromException(new UnauthorizedAccessException("Write failure."));

        /// <inheritdoc />
        public Task DeleteAsync(string key, CancellationToken cancellationToken = default) =>
            Task.FromException(new IOException("Delete failure."));

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>([]);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>([]);

        /// <inheritdoc />
        public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        /// <inheritdoc />
        public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        /// <inheritdoc />
        public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default) =>
            Task.FromException<StorageSnapshot>(new IOException("Snapshot read failure."));

        /// <inheritdoc />
        public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default) =>
            Task.FromException(new UnauthorizedAccessException("Snapshot write failure."));

        /// <inheritdoc />
        public Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default) =>
            Task.FromException<bool>(new UnauthorizedAccessException("Snapshot create failure."));
    }
}
