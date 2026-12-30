// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 v5.4.0 持久化增强：<see cref="GuardedDocumentSlot{T}" /> 与非泛型 <see cref="GuardedSaveWorkflow" /> 的
///     内置最新优先合并写入、防抖策略、写前门控、交互式恢复决策回调，以及
///     <see cref="SaveCatalogStore{TEntry, TPayload}.SaveSlotWithResultAsync" /> 结构化结果返回。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class PersistenceCoalescingAndCatalogResultTests
{
    /// <summary>
    ///     验证 <see cref="GuardedDocumentSlot{T}" /> 内置的防抖步进、写前谓词门控、最新优先合并落盘与异步释放。
    /// </summary>
    [Test]
    public async Task GuardedDocumentSlot_CoalescingDebounceAndPredicate_ShouldCoalesceAndRespectGuard()
    {
        var storage = new InMemoryStorage();
        var allowWrite = false;
        var slot = new GuardedDocumentSlot<TestDoc>(
            storage,
            "user://slot_coalesce.json",
            SerializeDoc,
            ParseDoc)
        {
            CanWritePredicate = _ => allowWrite,
            CoalesceDebounceOptions = new AutoSaveDebounceOptions(IdleSeconds: 1.0, MinIntervalSeconds: 2.0, MaxDirtyAgeSeconds: 10.0),
        };
        await using (slot.ConfigureAwait(false))
        {
            _ = await slot.LoadAsync().ConfigureAwait(false);

            // 写前谓词拒绝直接保存与合并入队。
            var blocked = await slot.SaveAsync(new TestDoc("v1")).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(blocked.Status, Is.EqualTo(DocumentSaveStatus.WriteFailed));
                Assert.That(slot.TryEnqueueCoalescedSave(new TestDoc("v1")), Is.False);
            });

            allowWrite = true;
            slot.MarkDirty(revision: 1);
            Assert.That(slot.TryStepCoalescedSave(0.4, static () => new TestDoc("v1")), Is.False);
            Assert.That(slot.TryStepCoalescedSave(0.7, static () => new TestDoc("v1")), Is.True);
            await slot.FlushCoalescedWritesAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(slot.LastFlushedRevision, Is.EqualTo(1));
                Assert.That(slot.IsCoalescedDirty, Is.False);
                Assert.That(slot.Value?.Name, Is.EqualTo("v1"));
            });

            // 最新优先合并多次快速入队并确保最终快照落盘。
            slot.EnqueueCoalescedSave(new TestDoc("v2"));
            slot.EnqueueCoalescedSave(new TestDoc("v3"));
            slot.EnqueueCoalescedSave(new TestDoc("v4"));
            await slot.FlushCoalescedWritesAsync().ConfigureAwait(false);

            Assert.That(slot.Value?.Name, Is.EqualTo("v4"));
        }
    }

    /// <summary>
    ///     验证 <see cref="GuardedDocumentSlot{T}.LoadWithRecoveryAsync" /> 支持保留、重试、覆写替代文档与删除损坏档四种处置策略。
    /// </summary>
    [Test]
    public async Task GuardedDocumentSlot_LoadWithRecoveryAsync_ShouldSupportAllRecoveryActions()
    {
        var storage = new InMemoryStorage();
        await storage.WriteSnapshotAsync("user://recover.json", new StorageSnapshot("{bad_json"u8.ToArray())).ConfigureAwait(false);

        var slot = new GuardedDocumentSlot<TestDoc>(storage, "user://recover.json", SerializeDoc, ParseDoc)
        {
            PreserveCorruptSnapshot = true,
        };
        await using (slot.ConfigureAwait(false))
        {
            // 1. Preserve：保留损坏文档不动。
            var preserved = await slot.LoadWithRecoveryAsync(
                static (_, _) => Task.FromResult(GuardedDocumentRecoveryDecision<TestDoc>.Preserve())).ConfigureAwait(false);
            Assert.That(preserved.Status, Is.EqualTo(DocumentLoadStatus.Corrupt));

            // 2. Retry：首次遇到损坏后外部修复文件，第二次加载成功。
            var retries = 0;
            var retried = await slot.LoadWithRecoveryAsync(async (_, ct) =>
            {
                retries++;
                await storage.WriteSnapshotAsync("user://recover.json", new StorageSnapshot(Encoding.UTF8.GetBytes(SerializeDoc(new TestDoc("fixed")))), ct)
                    .ConfigureAwait(false);
                return GuardedDocumentRecoveryDecision<TestDoc>.Retry();
            }).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(retries, Is.EqualTo(1));
                Assert.That(retried.Status, Is.EqualTo(DocumentLoadStatus.Valid));
                Assert.That(retried.Value?.Name, Is.EqualTo("fixed"));
            });

            // 3. OverwriteWithReplacement：再次写入损坏内容后选择用默认值覆写。
            await storage.WriteSnapshotAsync("user://recover.json", new StorageSnapshot("{bad_again"u8.ToArray())).ConfigureAwait(false);
            var overwritten = await slot.LoadWithRecoveryAsync(
                static (_, _) => Task.FromResult(GuardedDocumentRecoveryDecision<TestDoc>.Overwrite(new TestDoc("rebuilt"))))
                .ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(overwritten.Status, Is.EqualTo(DocumentLoadStatus.Valid));
                Assert.That(overwritten.Value?.Name, Is.EqualTo("rebuilt"));
            });

            // 4. DeleteCorrupt：损坏档删除后回到 Missing 状态且 .corrupt 侧车已保留。
            await storage.WriteSnapshotAsync("user://recover.json", new StorageSnapshot("{bad_delete"u8.ToArray())).ConfigureAwait(false);
            var deleted = await slot.LoadWithRecoveryAsync(
                static (_, _) => Task.FromResult(GuardedDocumentRecoveryDecision<TestDoc>.DeleteCorrupt()))
                .ConfigureAwait(false);
            var primaryExists = await storage.ExistsAsync("user://recover.json").ConfigureAwait(false);
            var corruptExists = await storage.ExistsAsync("user://recover.json.corrupt").ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(deleted.Status, Is.EqualTo(DocumentLoadStatus.Missing));
                Assert.That(primaryExists, Is.False);
                Assert.That(corruptExists, Is.True);
            });
        }
    }

    /// <summary>
    ///     验证非泛型多槽位 <see cref="GuardedSaveWorkflow" /> 的按槽位防抖合并写入、写前谓词门控与批量恢复回调。
    /// </summary>
    [Test]
    public async Task GuardedSaveWorkflow_MultiSlotCoalescingAndRecovery_ShouldWorkEndToEnd()
    {
        var storage = new InMemoryStorage();
        await storage.WriteSnapshotAsync("user://meta.json", new StorageSnapshot("{corrupt_meta"u8.ToArray())).ConfigureAwait(false);

        var allowCheckpoint = true;
        var workflow = new GuardedSaveWorkflow
        {
            CanSaveSlotPredicate = slotId => !string.Equals(slotId, "checkpoint", StringComparison.Ordinal) || allowCheckpoint,
        };
        await using (workflow.ConfigureAwait(false))
        {
            workflow
                .RegisterSlot("meta", new GuardedDocumentSlot<TestDoc>(storage, "user://meta.json", SerializeDoc, ParseDoc)
                {
                    PreserveCorruptSnapshot = true,
                })
                .RegisterSlot("checkpoint", new GuardedDocumentSlot<TestDoc>(storage, "user://checkpoint.json", SerializeDoc, ParseDoc))
                .ConfigureSlotDebounce("checkpoint", new AutoSaveDebounceOptions(IdleSeconds: 0.5, MinIntervalSeconds: 0.0, MaxDirtyAgeSeconds: 5.0));

            var statuses = await workflow.LoadAllWithRecoveryAsync(
                static (slotId, _, _) => Task.FromResult(
                    string.Equals(slotId, "meta", StringComparison.Ordinal)
                        ? GuardedDocumentRecoveryAction.DeleteCorrupt
                        : GuardedDocumentRecoveryAction.Preserve)).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(statuses["meta"], Is.EqualTo(DocumentLoadStatus.Missing));
                Assert.That(statuses["checkpoint"], Is.EqualTo(DocumentLoadStatus.Missing));
            });

            allowCheckpoint = false;
            workflow.MarkSlotDirty("checkpoint", revision: 1);
            Assert.That(workflow.TryStepCoalescedSave("checkpoint", 0.6, static () => new TestDoc("cp-1")), Is.False);
            Assert.That(workflow.IsSlotDirty("checkpoint"), Is.True);

            allowCheckpoint = true;
            Assert.That(workflow.TryStepCoalescedSave("checkpoint", 0.1, static () => new TestDoc("cp-1")), Is.True);
            await workflow.FlushAllCoalescedWritesAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(workflow.IsSlotDirty("checkpoint"), Is.False);
                Assert.That(workflow.GetValue<TestDoc>("checkpoint")?.Name, Is.EqualTo("cp-1"));
            });
        }
    }

    /// <summary>
    ///     验证 <see cref="SaveCatalogStore{TEntry, TPayload}.SaveSlotWithResultAsync" /> 返回精确的结构化
    ///     <see cref="DocumentSaveResult" />（Saved / Conflict / WriteFailed），同时保持 <see cref="SaveCatalogStore{TEntry, TPayload}.SaveSlotAsync" /> 返回 <see cref="bool" />。
    /// </summary>
    [Test]
    public async Task SaveCatalogStore_SaveSlotWithResultAsync_ShouldReturnStructuredStatuses()
    {
        var storage = new ToggleWriteFailStorage(new InMemoryStorage());
        using var store = CreateCatalogStore(storage, "user://catalog.json");

        var ok = await store.SaveSlotWithResultAsync(
            new TestCatalogEntry("slot_1", "user://slots/slot_1.json"),
            new TestDoc("alpha")).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(ok.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(ok.Succeeded, Is.True);
            Assert.That(ok.Fingerprint, Is.Not.Null.And.Not.Empty);
        });

        var boolCompat = await store.SaveSlotAsync(
            new TestCatalogEntry("slot_2", "user://slots/slot_2.json"),
            new TestDoc("beta")).ConfigureAwait(false);
        Assert.That(boolCompat, Is.True);

        // 模拟写入 I/O 失败：返回 WriteFailed 并携带异常详情。
        storage.FailWrites = true;
        var writeFailed = await store.SaveSlotWithResultAsync(
            new TestCatalogEntry("slot_3", "user://slots/slot_3.json"),
            new TestDoc("gamma")).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(writeFailed.Status, Is.EqualTo(DocumentSaveStatus.WriteFailed));
            Assert.That(writeFailed.Succeeded, Is.False);
            Assert.That(writeFailed.Error, Is.InstanceOf<IOException>());
        });

        // 模拟目录文件损坏且未 confirmRecovery：返回 Conflict 并携带指纹。
        storage.FailWrites = false;
        await storage.WriteSnapshotAsync("user://corrupt_catalog.json", new StorageSnapshot("{bad"u8.ToArray())).ConfigureAwait(false);
        using var corruptStore = CreateCatalogStore(storage, "user://corrupt_catalog.json");

        var conflict = await corruptStore.SaveSlotWithResultAsync(
            new TestCatalogEntry("slot_1", "user://slots/corrupt_1.json"),
            new TestDoc("delta"),
            confirmRecovery: false).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(conflict.Status, Is.EqualTo(DocumentSaveStatus.Conflict));
            Assert.That(conflict.Fingerprint, Is.Not.Null.And.Not.Empty);
        });
    }

    private static SaveCatalogStore<TestCatalogEntry, TestDoc> CreateCatalogStore(IStorage storage, string catalogKey) =>
        new(
            storage,
            catalogKey: catalogKey,
            serializeCatalog: SerializeCatalog,
            parseCatalog: ParseCatalog,
            serializePayload: SerializeDoc,
            parsePayload: ParseDoc,
            getSlotId: static e => e.SlotId,
            getPayloadKey: static e => e.PayloadKey);

    private sealed record TestDoc(string Name);

    private sealed record TestCatalogEntry(string SlotId, string PayloadKey);

    private static string SerializeDoc(TestDoc doc) =>
        $"{{\"name\":\"{doc.Name}\"}}";

    private static DocumentParseResult<TestDoc> ParseDoc(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("name", out var prop) && prop.GetString() is { } name)
            {
                return DocumentParseResult.Valid(new TestDoc(name));
            }
        }
        catch (JsonException ex)
        {
            return DocumentParseResult.Corrupt<TestDoc>(ex.Message, ex);
        }

        return DocumentParseResult.Corrupt<TestDoc>("Missing name property.");
    }

    private static string SerializeCatalog(IReadOnlyList<TestCatalogEntry> entries)
    {
        var sb = new StringBuilder();
        sb.Append('[');
        for (var i = 0; i < entries.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(',');
            }

            sb.Append("{\"slotId\":\"").Append(entries[i].SlotId)
                .Append("\",\"payloadKey\":\"").Append(entries[i].PayloadKey).Append("\"}");
        }

        sb.Append(']');
        return sb.ToString();
    }

    private static DocumentParseResult<List<TestCatalogEntry>> ParseCatalog(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
            {
                return DocumentParseResult.Corrupt<List<TestCatalogEntry>>("Catalog root must be an array.");
            }

            var list = new List<TestCatalogEntry>();
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                var slotId = item.GetProperty("slotId").GetString()!;
                var payloadKey = item.GetProperty("payloadKey").GetString()!;
                list.Add(new TestCatalogEntry(slotId, payloadKey));
            }

            return DocumentParseResult.Valid(list);
        }
        catch (JsonException ex)
        {
            return DocumentParseResult.Corrupt<List<TestCatalogEntry>>(ex.Message, ex);
        }
    }

    private sealed class ToggleWriteFailStorage(IStorage inner) : IStorage
    {
        public bool FailWrites
        {
            get; set;
        }

        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) => inner.ExistsAsync(key, cancellationToken);
        public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default) => inner.ReadAsync<T>(key, cancellationToken);
        public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default) =>
            FailWrites ? Task.FromException(new IOException("Simulated write I/O failure.")) : inner.WriteAsync(key, value, cancellationToken);
        public Task DeleteAsync(string key, CancellationToken cancellationToken = default) => inner.DeleteAsync(key, cancellationToken);
        public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default) => inner.ReadSnapshotAsync(key, cancellationToken);
        public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default) =>
            FailWrites ? Task.FromException(new IOException("Simulated write I/O failure.")) : inner.WriteSnapshotAsync(key, snapshot, cancellationToken);
        public Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default) =>
            FailWrites ? Task.FromException<bool>(new IOException("Simulated create I/O failure.")) : inner.TryCreateSnapshotAsync(key, snapshot, cancellationToken);
        public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default) => inner.ListDirectoriesAsync(path, cancellationToken);
        public Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default) => inner.ListFilesAsync(path, cancellationToken);
        public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default) => inner.DirectoryExistsAsync(path, cancellationToken);
        public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default) => inner.CreateDirectoryAsync(path, cancellationToken);
    }
}
