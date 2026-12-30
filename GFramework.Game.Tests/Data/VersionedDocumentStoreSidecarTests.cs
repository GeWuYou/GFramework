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
using NUnit.Framework;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="VersionedDocumentStore{T}" /> 与 <see cref="GuardedDocumentSlot{T}" /> 的
///     可选 <c>.corrupt</c> 拒绝字节保留与 <c>.bak</c> 覆盖前备份机制、默认关闭兼容性及侧车故障隔离语义。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class VersionedDocumentStoreSidecarTests
{
    private const string DocumentKey = "user://profile.json";

    private sealed record ProfileDoc(int Version, string Name);

    /// <summary>验证默认未开启侧车选项时，损坏加载与常规覆写均不产生任何侧车文件。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SidecarsDisabledByDefault_Should_NotCreateCorruptOrBackupFiles()
    {
        var storage = new InMemoryStorage();
        using var store = CreateStore(storage);

        _ = await store.SaveAsync(new ProfileDoc(2, "First")).ConfigureAwait(false);
        _ = await store.SaveAsync(new ProfileDoc(2, "Second")).ConfigureAwait(false);
        await storage.WriteSnapshotAsync(DocumentKey, new StorageSnapshot("{broken"u8.ToArray())).ConfigureAwait(false);
        var loaded = await store.LoadAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(loaded.Status, Is.EqualTo(DocumentLoadStatus.Corrupt));
            Assert.That(storage.TryGetSnapshot(store.BackupSidecarKey, out _), Is.False);
            Assert.That(storage.TryGetSnapshot(store.CorruptSidecarKey, out _), Is.False);
        });
    }

    /// <summary>验证开启 <c>PreserveCorruptSnapshot</c> 与 <c>PreserveBackupSnapshot</c> 后，损坏与覆写均保留完整原始字节且恢复覆盖不破坏有效备份。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SidecarsEnabled_Should_PreserveCorruptAndBackupAndProtectBackupDuringRecovery()
    {
        var storage = new InMemoryStorage();
        var slot = new GuardedDocumentSlot<ProfileDoc>(
            storage,
            DocumentKey,
            Serialize,
            Parse)
        {
            PreserveBackupSnapshot = true,
            PreserveCorruptSnapshot = true,
        };
        await using (slot.ConfigureAwait(false))
        {
            _ = await slot.LoadAsync().ConfigureAwait(false);
            var savedFirst = await slot.SaveAsync(new ProfileDoc(2, "Alpha")).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(savedFirst.Succeeded, Is.True);
                Assert.That(storage.TryGetSnapshot(slot.BackupSidecarKey, out _), Is.False);
            });

            // 第二次常规保存应把 Alpha 保留至 .bak。
            var savedSecond = await slot.SaveAsync(new ProfileDoc(2, "Beta")).ConfigureAwait(false);
            Assert.That(savedSecond.Succeeded, Is.True);
            var backupAfterSecond = await slot.LoadBackupAsync().ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(backupAfterSecond.IsValid, Is.True);
                Assert.That(backupAfterSecond.Value, Is.EqualTo(new ProfileDoc(2, "Alpha")));
            });

            // 模拟主文档损坏：加载时保留原始损坏字节至 .corrupt，并可通过 LoadBackupAsync 读回最近有效 .bak。
            const string corruptText = "{truncated-json";
            await storage.WriteSnapshotAsync(DocumentKey, new StorageSnapshot(Encoding.UTF8.GetBytes(corruptText)))
                .ConfigureAwait(false);
            var corruptLoad = await slot.LoadAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(corruptLoad.Status, Is.EqualTo(DocumentLoadStatus.Corrupt));
                Assert.That(storage.TryGetSnapshot(slot.CorruptSidecarKey, out var corruptSnap), Is.True);
                Assert.That(corruptSnap!.ReadText(), Is.EqualTo(corruptText));
            });

            // 确认恢复覆写时不得用损坏主档冲掉既有的有效 .bak。
            var recovered = await slot.SaveAsync(new ProfileDoc(2, "Recovered"), confirmRecovery: true).ConfigureAwait(false);
            var backupAfterRecovery = await slot.LoadBackupAsync().ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(recovered.Succeeded, Is.True);
                Assert.That(backupAfterRecovery.IsValid, Is.True);
                Assert.That(backupAfterRecovery.Value, Is.EqualTo(new ProfileDoc(2, "Alpha")));
            });
        }
    }

    /// <summary>验证侧车写入遇到 I/O 异常时仅记录警告，绝不阻断损坏降级加载或主文档保存。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SidecarWriteFailure_Should_NotBreakLoadFallbackOrPrimarySave()
    {
        var storage = new FailingSidecarStorage(new InMemoryStorage());
        using var store = CreateStore(storage);
        store.PreserveCorruptSnapshot = true;
        store.PreserveBackupSnapshot = true;

        var firstSave = await store.SaveAsync(new ProfileDoc(2, "V1")).ConfigureAwait(false);
        var secondSave = await store.SaveAsync(new ProfileDoc(2, "V2")).ConfigureAwait(false);

        await storage.WriteSnapshotAsync(DocumentKey, new StorageSnapshot("not-json"u8.ToArray())).ConfigureAwait(false);
        var corruptLoad = await store.LoadAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(firstSave.Succeeded, Is.True);
            Assert.That(secondSave.Succeeded, Is.True);
            Assert.That(corruptLoad.Status, Is.EqualTo(DocumentLoadStatus.Corrupt));
            Assert.That(storage.RejectedSidecarWrites, Is.GreaterThanOrEqualTo(2));
        });
    }

    /// <summary>验证自定义侧车后缀生效并拒绝空白或包含路径穿越字符的非法后缀。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SidecarSuffixValidation_Should_SupportCustomSuffixAndRejectInvalidValues()
    {
        var storage = new InMemoryStorage();
        using var store = CreateStore(storage);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => store.CorruptSidecarSuffix = " ");
            Assert.Throws<ArgumentException>(() => store.CorruptSidecarSuffix = "../bad");
            Assert.Throws<ArgumentException>(() => store.BackupSidecarSuffix = "dir/bak");
            Assert.Throws<ArgumentException>(() => store.BackupSidecarSuffix = "dir\\bak");
        });

        store.CorruptSidecarSuffix = ".rejected";
        store.BackupSidecarSuffix = ".prev";
        store.PreserveCorruptSnapshot = true;

        await storage.WriteSnapshotAsync(DocumentKey, new StorageSnapshot(Encoding.UTF8.GetBytes("""{"Version":1,"Name":"Old"}""")))
            .ConfigureAwait(false);
        var incompatible = await store.LoadAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(store.CorruptSidecarKey, Is.EqualTo($"{DocumentKey}.rejected"));
            Assert.That(store.BackupSidecarKey, Is.EqualTo($"{DocumentKey}.prev"));
            Assert.That(incompatible.Status, Is.EqualTo(DocumentLoadStatus.IncompatibleVersion));
            Assert.That(storage.TryGetSnapshot($"{DocumentKey}.rejected", out _), Is.True);
        });
    }

    private static VersionedDocumentStore<ProfileDoc> CreateStore(IStorage storage) =>
        new(storage, DocumentKey, Serialize, Parse);

    private static string Serialize(ProfileDoc doc) =>
        string.Create(CultureInfo.InvariantCulture, $"{{\"Version\":{doc.Version},\"Name\":\"{doc.Name}\"}}");

    private static DocumentParseResult<ProfileDoc> Parse(string raw)
    {
        using var doc = JsonDocument.Parse(raw);
        var version = doc.RootElement.GetProperty("Version").GetInt32();
        var name = doc.RootElement.GetProperty("Name").GetString() ?? string.Empty;
        return version == 2
            ? DocumentParseResult.Valid(new ProfileDoc(version, name))
            : DocumentParseResult.IncompatibleVersion<ProfileDoc>("Old schema");
    }

    /// <summary>拦截侧车键写入并注入 <see cref="IOException" /> 的测试存储包装器。</summary>
    private sealed class FailingSidecarStorage(InMemoryStorage inner) : IStorage
    {
        /// <summary>获取被拦截的侧车写入次数。</summary>
        public int RejectedSidecarWrites
        {
            get;
            private set;
        }

        /// <inheritdoc />
        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) =>
            inner.ExistsAsync(key, cancellationToken);

        /// <inheritdoc />
        public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default) =>
            inner.ReadAsync<T>(key, cancellationToken);

        /// <inheritdoc />
        public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default) =>
            inner.WriteAsync(key, value, cancellationToken);

        /// <inheritdoc />
        public Task DeleteAsync(string key, CancellationToken cancellationToken = default) =>
            inner.DeleteAsync(key, cancellationToken);

        /// <inheritdoc />
        public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default) =>
            inner.ReadSnapshotAsync(key, cancellationToken);

        /// <inheritdoc />
        public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            if (key.EndsWith(".corrupt", StringComparison.Ordinal) || key.EndsWith(".bak", StringComparison.Ordinal))
            {
                RejectedSidecarWrites++;
                return Task.FromException(new IOException("Simulated sidecar write failure."));
            }

            return inner.WriteSnapshotAsync(key, snapshot, cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default) =>
            inner.TryCreateSnapshotAsync(key, snapshot, cancellationToken);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default) =>
            inner.ListDirectoriesAsync(path, cancellationToken);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default) =>
            inner.ListFilesAsync(path, cancellationToken);

        /// <inheritdoc />
        public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default) =>
            inner.DirectoryExistsAsync(path, cancellationToken);

        /// <inheritdoc />
        public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default) =>
            inner.CreateDirectoryAsync(path, cancellationToken);
    }
}
