// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using DodgeTheCreeps.Advanced;
using DodgeTheCreeps.Advanced.Progress;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Content;
using GFramework.Game.Content;
using GFramework.Game.Data;
using GFramework.Game.Storage;
using GFramework.Game.Yaml.Content;
using NUnit.Framework;

namespace DodgeTheCreeps.Advanced.Tests;

/// <summary>
///     验证 <see cref="DodgeSaveStore" /> 的内容包指纹/兼容版本检测（P1 #5）
///     与恢复提交期间的槽位互斥闸门及备份后指纹复检（P1 #6）。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class DodgeSaveStoreTests
{
    private static readonly ContentHostCompatibility Host = new()
    {
        GameId = "dodge-the-creeps",
        GameVersion = "1.0.0",
        ContentApiVersion = "1.0.0",
        BasePackId = "base",
    };

    private static readonly JsonSerializerOptions ManifestJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    /// <summary>验证同版本内容包指纹变更会触发不兼容恢复确认，而声明的 <c>SaveCompatibleVersions</c> 升级可无确认通过。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task PrepareLoadAsync_ShouldDetectSameVersionFingerprintChange_AndRespectSaveCompatibleVersions()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "gf-dodge-save-" + Guid.NewGuid().ToString("N"));
        try
        {
            var activeCatalog = await BuildCatalogAsync(tempRoot, "1.0.0", "yard-v1", saveCompatibleMin: null)
                .ConfigureAwait(false);
            var storage = new InMemoryStorage();
            var store = CreateStore(storage, () => activeCatalog);

            await store.SaveDocumentAsync(1, new DodgeProgress { Score = 50, RandomState = 7 }, DodgeSaveStore.CreateModState())
                .ConfigureAwait(false);

            // 同版本 1.0.0 但包内容指纹发生变化：必须识别为 IncompatiblePack 并要求恢复确认。
            activeCatalog = await BuildCatalogAsync(tempRoot, "1.0.0", "yard-v1-modified", saveCompatibleMin: null)
                .ConfigureAwait(false);
            var modifiedPrepared = await store.PrepareLoadAsync(1).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(modifiedPrepared.RequiresConfirmation, Is.True);
                Assert.That(
                    modifiedPrepared.Issues.Any(static i => i.Kind == DodgeSaveStore.ContentSaveIssueKind.IncompatiblePack),
                    Is.True);
            });

            // 升级至 1.1.0 并声明 SaveCompatibleVersions [1.0.0, 2.0.0)：不得误报不兼容或要求恢复确认。
            activeCatalog = await BuildCatalogAsync(tempRoot, "1.1.0", "yard-v1-1", saveCompatibleMin: "1.0.0")
                .ConfigureAwait(false);
            var compatiblePrepared = await store.PrepareLoadAsync(1).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(compatiblePrepared.RequiresConfirmation, Is.False);
                Assert.That(
                    compatiblePrepared.Issues.Any(static i => i.Kind == DodgeSaveStore.ContentSaveIssueKind.IncompatiblePack),
                    Is.False);
            });
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    /// <summary>验证恢复提交在备份写盘期间既与同槽并发保存串行互斥，也能在外部绕过门闸篡改槽位时拒绝覆盖新存档。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task CommitPreparedAsync_ShouldSerializeConcurrentSavesAndRejectMidBackupExternalMutation()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "gf-dodge-race-" + Guid.NewGuid().ToString("N"));
        try
        {
            var activeCatalog = await BuildCatalogAsync(tempRoot, "1.0.0", "yard-a", saveCompatibleMin: null)
                .ConfigureAwait(false);
            var inner = new InMemoryStorage();
            var gated = new BackupGatedStorage(inner);
            var store = CreateStore(gated, () => activeCatalog);

            await store.SaveDocumentAsync(1, new DodgeProgress { Score = 10, RandomState = 1 }, DodgeSaveStore.CreateModState())
                .ConfigureAwait(false);

            activeCatalog = await BuildCatalogAsync(tempRoot, "1.0.0", "yard-b", saveCompatibleMin: null)
                .ConfigureAwait(false);
            var prepared = await store.PrepareLoadAsync(1).ConfigureAwait(false);

            // 1. 通过同一 store 发起的并发保存必须被槽位闸门阻塞至 CommitPreparedAsync 完成后再执行。
            gated.BlockNextBackupWrite();
            var commitTask = store.CommitPreparedAsync(1, prepared);
            await gated.BackupWriteEntered.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

            var concurrentSave = store.SaveDocumentAsync(1, new DodgeProgress { Score = 999, RandomState = 9 }, DodgeSaveStore.CreateModState());
            await Task.Delay(20).ConfigureAwait(false);
            Assert.That(concurrentSave.IsCompleted, Is.False);

            // 2. 若在备份写入期间底层存储被外部写者改动，恢复提交必须在备份后复检失败并保留较新快照。
            var newerSnapshot = DodgeAdvancedJsonContext.CreateCodec().Encode(new SaveDocument
            {
                GameId = Host.GameId,
                Content = activeCatalog.Snapshot,
                Game = new SaveDataBlock
                {
                    Version = DodgeProgress.CurrentVersion,
                    Data = JsonSaveDocumentCodec.SerializeData(
                        new DodgeProgress { Score = 777, RandomState = 7 },
                        DodgeAdvancedJsonContext.Default.DodgeProgress),
                },
            });
            await inner.WriteSnapshotAsync("saves/slot_1/save.json", newerSnapshot).ConfigureAwait(false);
            gated.ReleaseBackupWrite();

            _ = await Assert.ThrowsAsync<InvalidOperationException>(() => commitTask).ConfigureAwait(false);
            await concurrentSave.ConfigureAwait(false);

            var finalProgress = await store.LoadAsync(1).ConfigureAwait(false);
            Assert.That(finalProgress.Score, Is.EqualTo(999));
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    private static DodgeSaveStore CreateStore(IStorage storage, Func<ContentCatalog> catalogProvider) =>
        new(
            storage,
            "saves",
            new DodgeSaveStore.SaveOptions
            {
                GameId = Host.GameId,
                CurrentVersion = DodgeProgress.CurrentVersion,
                Migrations = new SaveMigrationGraph([]),
                Validate = DodgeProgress.ValidateSnapshot,
                CurrentCatalog = catalogProvider,
                EnumerateReferences = static _ => [],
                RecoverAsync = static (doc, _, _) => Task.FromResult(doc),
            });

    private static async Task<ContentCatalog> BuildCatalogAsync(
        string rootDir,
        string version,
        string label,
        string? saveCompatibleMin)
    {
        var packDir = Path.Combine(rootDir, "base");
        if (Directory.Exists(packDir))
        {
            Directory.Delete(packDir, recursive: true);
        }

        Directory.CreateDirectory(packDir);
        var manifest = new ContentPackManifest
        {
            Id = "base",
            Name = "Base Pack",
            Version = version,
            GameId = Host.GameId,
            ContentFiles = ["arenas.yaml"],
            SaveCompatibleVersions = saveCompatibleMin is null
                ? null
                : new ContentVersionRange
                {
                    MinimumInclusive = saveCompatibleMin,
                    MaximumExclusive = "2.0.0",
                },
        };
        await File.WriteAllTextAsync(
            Path.Combine(packDir, "content-pack.json"),
            JsonSerializer.Serialize(manifest, ManifestJsonOptions)).ConfigureAwait(false);
        await File.WriteAllTextAsync(
            Path.Combine(packDir, "arenas.yaml"),
            $"- op: add\n  table: arenas\n  id: base:yard\n  value:\n    id: base:yard\n    label: {label}\n")
            .ConfigureAwait(false);

        var discovered = await new ContentPackDiscovery().DiscoverAsync([rootDir]).ConfigureAwait(false);
        var plan = ContentPackResolver.Resolve(discovered, new ContentPackProfile(), Host);
        return await new ContentCatalogLoader()
            .RegisterTable<ArenaRow>("arenas", schemaPath: null, static r => r.Id)
            .LoadAsync(plan)
            .ConfigureAwait(false);
    }

    private sealed class ArenaRow
    {
        /// <summary>获取或设置竞技场标识。</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>获取或设置用于区分指纹的标签文本。</summary>
        public string Label { get; set; } = string.Empty;
    }

    private sealed class BackupGatedStorage(InMemoryStorage inner) : IStorage
    {
        private TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private TaskCompletionSource _release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _blockNext;

        /// <summary>获取备份写入进入闸门时的通知任务。</summary>
        public Task BackupWriteEntered => _entered.Task;

        /// <summary>阻塞下一次恢复备份写入。</summary>
        public void BlockNextBackupWrite()
        {
            _entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Interlocked.Exchange(ref _blockNext, 1);
        }

        /// <summary>放行当前阻塞的恢复备份写入。</summary>
        public void ReleaseBackupWrite() => _release.TrySetResult();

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

        /// <inheritdoc />
        public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default) =>
            inner.ReadSnapshotAsync(key, cancellationToken);

        /// <inheritdoc />
        public async Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            if (key.Contains("/backups/recovery-", StringComparison.Ordinal) &&
                Interlocked.Exchange(ref _blockNext, 0) == 1)
            {
                _entered.TrySetResult();
                await _release.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            }

            await inner.WriteSnapshotAsync(key, snapshot, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default) =>
            inner.TryCreateSnapshotAsync(key, snapshot, cancellationToken);
    }
}
