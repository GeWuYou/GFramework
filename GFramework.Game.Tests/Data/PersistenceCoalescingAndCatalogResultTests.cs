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
                static (_, _) => Task.FromResult(GuardedDocumentRecoveryDecision.Preserve<TestDoc>())).ConfigureAwait(false);
            Assert.That(preserved.Status, Is.EqualTo(DocumentLoadStatus.Corrupt));

            // 2. Retry：首次遇到损坏后外部修复文件，第二次加载成功。
            var retries = 0;
            var retried = await slot.LoadWithRecoveryAsync(async (_, ct) =>
            {
                retries++;
                await storage.WriteSnapshotAsync("user://recover.json", new StorageSnapshot(Encoding.UTF8.GetBytes(SerializeDoc(new TestDoc("fixed")))), ct)
                    .ConfigureAwait(false);
                return GuardedDocumentRecoveryDecision.Retry<TestDoc>();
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
                static (_, _) => Task.FromResult(GuardedDocumentRecoveryDecision.Overwrite(new TestDoc("rebuilt"))))
                .ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(overwritten.Status, Is.EqualTo(DocumentLoadStatus.Valid));
                Assert.That(overwritten.Value?.Name, Is.EqualTo("rebuilt"));
            });

            // 4. DeleteCorrupt：损坏档删除后回到 Missing 状态且 .corrupt 侧车已保留。
            await storage.WriteSnapshotAsync("user://recover.json", new StorageSnapshot("{bad_delete"u8.ToArray())).ConfigureAwait(false);
            var deleted = await slot.LoadWithRecoveryAsync(
                static (_, _) => Task.FromResult(GuardedDocumentRecoveryDecision.DeleteCorrupt<TestDoc>()))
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

    /// <summary>
    ///     验证单槽与多槽在 <c>TryStepCoalescedSave</c> 捕获快照期间发生并发 <c>MarkDirty</c> 时，
    ///     先预留旧修订号再采样快照，不会把更新的脏修订误标为已落盘。
    /// </summary>
    [Test]
    public async Task TryStepCoalescedSave_WhenMarkedDirtyDuringSnapshotCapture_ShouldKeepNewerRevisionDirty()
    {
        var storage = new InMemoryStorage();
        var slot = new GuardedDocumentSlot<TestDoc>(storage, "user://rev_order.json", SerializeDoc, ParseDoc);
        await using (slot.ConfigureAwait(false))
        {
            _ = await slot.LoadAsync().ConfigureAwait(false);
            slot.MarkDirty(revision: 1);

            var stepped1 = slot.TryStepCoalescedSave(0.0, () =>
            {
                slot.MarkDirty(revision: 2);
                return new TestDoc("rev-1");
            });
            await slot.FlushCoalescedWritesAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(stepped1, Is.True);
                Assert.That(slot.LastFlushedRevision, Is.EqualTo(1));
                Assert.That(slot.IsCoalescedDirty, Is.True);
                Assert.That(slot.Value?.Name, Is.EqualTo("rev-1"));
            });

            Assert.That(slot.TryStepCoalescedSave(0.0, static () => new TestDoc("rev-2")), Is.True);
            await slot.FlushCoalescedWritesAsync().ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(slot.LastFlushedRevision, Is.EqualTo(2));
                Assert.That(slot.IsCoalescedDirty, Is.False);
                Assert.That(slot.Value?.Name, Is.EqualTo("rev-2"));
            });
        }

        var workflow = new GuardedSaveWorkflow();
        await using (workflow.ConfigureAwait(false))
        {
            workflow.RegisterSlot("cp", new GuardedDocumentSlot<TestDoc>(storage, "user://wf_rev.json", SerializeDoc, ParseDoc));
            _ = await workflow.LoadAllAsync().ConfigureAwait(false);
            workflow.MarkSlotDirty("cp", revision: 1);

            Assert.That(workflow.TryStepCoalescedSave("cp", 0.0, () =>
            {
                workflow.MarkSlotDirty("cp", revision: 2);
                return new TestDoc("wf-1");
            }), Is.True);
            await workflow.FlushAllCoalescedWritesAsync().ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(workflow.IsSlotDirty("cp"), Is.True);
                Assert.That(workflow.GetValue<TestDoc>("cp")?.Name, Is.EqualTo("wf-1"));
            });
        }
    }

    /// <summary>
    ///     验证单槽恢复回调等待玩家确认期间发生并发健康写入时，陈旧的 <c>DeleteCorrupt</c> 与 <c>Overwrite</c>
    ///     决策均会被拒绝而绝不误删或覆写较新健康进度。
    /// </summary>
    [Test]
    public async Task LoadWithRecovery_WhenConcurrentHealthySaveOccurs_ShouldRejectStaleDeleteAndOverwrite()
    {
        var storage = new InMemoryStorage();
        await storage.WriteSnapshotAsync("user://race_slot.json", new StorageSnapshot("{corrupt"u8.ToArray())).ConfigureAwait(false);

        var slot = new GuardedDocumentSlot<TestDoc>(storage, "user://race_slot.json", SerializeDoc, ParseDoc);
        await using (slot.ConfigureAwait(false))
        {
            var deleteRace = await slot.LoadWithRecoveryAsync(async (_, ct) =>
            {
                await storage.WriteSnapshotAsync("user://race_slot.json", new StorageSnapshot(Encoding.UTF8.GetBytes(SerializeDoc(new TestDoc("healthy")))), ct).ConfigureAwait(false);
                _ = await slot.LoadAsync(ct).ConfigureAwait(false);
                return GuardedDocumentRecoveryDecision.DeleteCorrupt<TestDoc>();
            }).ConfigureAwait(false);

            var stillExists = await storage.ExistsAsync("user://race_slot.json").ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(deleteRace.Status, Is.EqualTo(DocumentLoadStatus.Valid));
                Assert.That(deleteRace.Value?.Name, Is.EqualTo("healthy"));
                Assert.That(stillExists, Is.True);
            });

            await storage.WriteSnapshotAsync("user://race_slot.json", new StorageSnapshot("{corrupt_again"u8.ToArray())).ConfigureAwait(false);
            var overwriteRace = await slot.LoadWithRecoveryAsync(async (_, ct) =>
            {
                await storage.WriteSnapshotAsync("user://race_slot.json", new StorageSnapshot(Encoding.UTF8.GetBytes(SerializeDoc(new TestDoc("fresh")))), ct).ConfigureAwait(false);
                _ = await slot.LoadAsync(ct).ConfigureAwait(false);
                return GuardedDocumentRecoveryDecision.Overwrite(new TestDoc("stale-replacement"));
            }).ConfigureAwait(false);

            Assert.That(overwriteRace.Value?.Name, Is.EqualTo("fresh"));
        }
    }

    /// <summary>
    ///     验证多槽恢复回调等待期间若同名槽位被注销并替换为健康新槽，陈旧的 <c>DeleteCorrupt</c> 不会误删新注册槽位。
    /// </summary>
    [Test]
    public async Task LoadAllWithRecovery_WhenSlotReplacedDuringDecision_ShouldNotDeleteNewSlot()
    {
        var storage = new InMemoryStorage();
        await storage.WriteSnapshotAsync("user://race_old.json", new StorageSnapshot("{corrupt"u8.ToArray())).ConfigureAwait(false);
        await storage.WriteSnapshotAsync("user://race_new.json", new StorageSnapshot(Encoding.UTF8.GetBytes(SerializeDoc(new TestDoc("new-slot"))))).ConfigureAwait(false);

        var workflow = new GuardedSaveWorkflow();
        await using (workflow.ConfigureAwait(false))
        {
            workflow.RegisterSlot("meta", new GuardedDocumentSlot<TestDoc>(storage, "user://race_old.json", SerializeDoc, ParseDoc));
            _ = await workflow.LoadAllWithRecoveryAsync(async (slotId, _, ct) =>
            {
                Assert.That(workflow.UnregisterSlot(slotId, disposeIfOwned: true), Is.True);
                workflow.RegisterSlot(slotId, new GuardedDocumentSlot<TestDoc>(storage, "user://race_new.json", SerializeDoc, ParseDoc));
                var reloaded = await workflow.LoadSlotAsync<TestDoc>(slotId, ct).ConfigureAwait(false);
                Assert.That(reloaded.IsValid, Is.True);
                return GuardedDocumentRecoveryAction.DeleteCorrupt;
            }).ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(workflow.GetValue<TestDoc>("meta")?.Name, Is.EqualTo("new-slot"));
                Assert.That(workflow.GetSlotStatus("meta"), Is.EqualTo(DocumentLoadStatus.Valid));
            });
        }
    }

    /// <summary>
    ///     验证省略可选回调时，后台合并保存遇到磁盘 I/O 失败或冲突会将失败传播给
    ///     <c>FlushCoalescedWritesAsync</c> 与 <c>DisposeAsync</c>，不再静默回报成功。
    /// </summary>
    [Test]
    public async Task CoalescedSaveFailure_WithoutCallbacks_ShouldPropagateFromFlushAndDisposeAsync()
    {
        var failingStorage = new ToggleWriteFailStorage(new InMemoryStorage()) { FailWrites = true };
        var slot = new GuardedDocumentSlot<TestDoc>(failingStorage, "user://fail_flush.json", SerializeDoc, ParseDoc);
        await using (slot.ConfigureAwait(false))
        {
            _ = await slot.LoadAsync().ConfigureAwait(false);
            slot.MarkDirty(revision: 1);
            Assert.That(slot.TryStepCoalescedSave(0.0, static () => new TestDoc("boom")), Is.True);
            await Assert.ThrowsAsync<IOException>(() => slot.FlushCoalescedWritesAsync()).ConfigureAwait(false);
            Assert.That(slot.IsCoalescedDirty, Is.True);
        }

        // 未调用 Flush 直接 DisposeAsync 时同样必须暴露未观察到的写入失败。
        var disposeSlot = new GuardedDocumentSlot<TestDoc>(failingStorage, "user://fail_dispose.json", SerializeDoc, ParseDoc);
        _ = await disposeSlot.LoadAsync().ConfigureAwait(false);
        disposeSlot.EnqueueCoalescedSave(new TestDoc("boom-dispose"));
        await Assert.ThrowsAsync<IOException>(async () => await disposeSlot.DisposeAsync().ConfigureAwait(false))
            .ConfigureAwait(false);

        // 多槽位工作流在写入冲突且未传回调时，同样由 Flush / DisposeAsync 传播失败。
        var conflictStorage = new InMemoryStorage();
        await conflictStorage.WriteSnapshotAsync("user://conflict_wf.json", new StorageSnapshot("{corrupt"u8.ToArray())).ConfigureAwait(false);
        var wf = new GuardedSaveWorkflow();
        wf.RegisterSlot("s", new GuardedDocumentSlot<TestDoc>(conflictStorage, "user://conflict_wf.json", SerializeDoc, ParseDoc));
        _ = await wf.LoadAllAsync().ConfigureAwait(false);
        wf.EnqueueCoalescedSave("s", new TestDoc("no-confirm"), confirmRecovery: false);
        await Assert.ThrowsAsync<IOException>(async () => await wf.DisposeAsync().ConfigureAwait(false))
            .ConfigureAwait(false);
    }

    /// <summary>
    ///     验证 <see cref="GuardedSaveWorkflow.DisposeAsync" /> 在开始排空后立即拒绝新的合并写入入队，
    ///     同时完整排空此前已接受的在途写入。
    /// </summary>
    [Test]
    public async Task GuardedSaveWorkflow_DisposeAsync_ShouldRejectNewEnqueuesWhileDrainingInFlightWrites()
    {
        var gated = new BlockingWriteStorage(new InMemoryStorage());
        var workflow = new GuardedSaveWorkflow();
        workflow.RegisterSlot("s", new GuardedDocumentSlot<TestDoc>(gated, "user://drain.json", SerializeDoc, ParseDoc));
        _ = await workflow.LoadAllAsync().ConfigureAwait(false);

        gated.BlockNextWrite();
        workflow.EnqueueCoalescedSave("s", new TestDoc("in-flight"));
        await gated.WriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        var disposeTask = workflow.DisposeAsync().AsTask();
        Assert.Throws<ObjectDisposedException>(() => workflow.TryEnqueueCoalescedSave("s", new TestDoc("late")));

        gated.ReleaseWrite();
        await disposeTask.ConfigureAwait(false);

        var persisted = await gated.ReadSnapshotAsync("user://drain.json").ConfigureAwait(false);
        Assert.That(persisted.ReadText(), Does.Contain("in-flight"));
    }

    /// <summary>
    ///     验证无修订的 <c>EnqueueCoalescedSave</c> 替换待写槽中尚未执行的受跟踪修订项时，
    ///     会接管其修订结算责任：若替代写入失败，槽位自动恢复脏态且清除在途阻塞，允许重新步进重试。
    /// </summary>
    [Test]
    public async Task EnqueueCoalescedSave_ReplacingPendingTrackedRevision_ShouldRestoreDirtyStateOnFailure()
    {
        var gated = new BlockingWriteStorage(new InMemoryStorage());
        var slot = new GuardedDocumentSlot<TestDoc>(gated, "user://adopt_slot.json", SerializeDoc, ParseDoc);
        await using (slot.ConfigureAwait(false))
        {
            _ = await slot.LoadAsync().ConfigureAwait(false);
            gated.BlockNextWrite();
            slot.EnqueueCoalescedSave(new TestDoc("blocking"));
            await gated.WriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

            slot.MarkDirty(revision: 1);
            Assert.That(slot.TryStepCoalescedSave(0.0, static () => new TestDoc("tracked-1")), Is.True);
            gated.FailAfterRelease = true;
            slot.EnqueueCoalescedSave(new TestDoc("untracked-override"));
            gated.ReleaseWrite();

            await Assert.ThrowsAsync<IOException>(() => slot.FlushCoalescedWritesAsync()).ConfigureAwait(false);
            Assert.That(slot.IsCoalescedDirty, Is.True);

            gated.FailAfterRelease = false;
            slot.MarkDirty(revision: 1);
            Assert.That(slot.TryStepCoalescedSave(0.0, static () => new TestDoc("retry-1")), Is.True);
            await slot.FlushCoalescedWritesAsync().ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(slot.IsCoalescedDirty, Is.False);
                Assert.That(slot.LastFlushedRevision, Is.EqualTo(1));
                Assert.That(slot.Value?.Name, Is.EqualTo("retry-1"));
            });
        }
    }

    /// <summary>
    ///     验证多槽位工作流中无修订入队替换待写受跟踪修订并失败时，同样恢复脏态允许后续重新步进落盘。
    /// </summary>
    [Test]
    public async Task GuardedSaveWorkflow_EnqueueReplacingPendingTrackedRevision_ShouldRestoreDirtyStateOnFailure()
    {
        var gated = new BlockingWriteStorage(new InMemoryStorage());
        var workflow = new GuardedSaveWorkflow();
        await using (workflow.ConfigureAwait(false))
        {
            workflow.RegisterSlot("s", new GuardedDocumentSlot<TestDoc>(gated, "user://adopt_wf.json", SerializeDoc, ParseDoc));
            _ = await workflow.LoadAllAsync().ConfigureAwait(false);
            gated.BlockNextWrite();
            workflow.EnqueueCoalescedSave("s", new TestDoc("blocking"));
            await gated.WriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

            workflow.MarkSlotDirty("s", revision: 1);
            Assert.That(workflow.TryStepCoalescedSave("s", 0.0, static () => new TestDoc("tracked-1")), Is.True);
            gated.FailAfterRelease = true;
            workflow.EnqueueCoalescedSave("s", new TestDoc("untracked-override"));
            gated.ReleaseWrite();

            await Assert.ThrowsAsync<IOException>(() => workflow.FlushSlotCoalescedWritesAsync("s")).ConfigureAwait(false);
            Assert.That(workflow.IsSlotDirty("s"), Is.True);

            gated.FailAfterRelease = false;
            workflow.MarkSlotDirty("s", revision: 1);
            Assert.That(workflow.TryStepCoalescedSave("s", 0.0, static () => new TestDoc("retry-1")), Is.True);
            await workflow.FlushSlotCoalescedWritesAsync("s").ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(workflow.IsSlotDirty("s"), Is.False);
                Assert.That(workflow.GetValue<TestDoc>("s")?.Name, Is.EqualTo("retry-1"));
            });
        }
    }

    /// <summary>
    ///     验证单槽与多槽中若修订 1 捕获慢于修订 2（修订 2 先入队落盘），迟到的修订 1 快照会被直接淘汰，
    ///     绝不倒序入队覆盖已落盘的修订 2 数据。
    /// </summary>
    [Test]
    public async Task TryStepCoalescedSave_WhenOlderCaptureFinishesAfterNewerRevision_ShouldDropStaleSnapshot()
    {
        var storage = new InMemoryStorage();
        var slot = new GuardedDocumentSlot<TestDoc>(storage, "user://stale_order_slot.json", SerializeDoc, ParseDoc);
        await using (slot.ConfigureAwait(false))
        {
            _ = await slot.LoadAsync().ConfigureAwait(false);
            slot.MarkDirty(revision: 1);

            var steppedOld = slot.TryStepCoalescedSave(0.0, () =>
            {
                slot.MarkDirty(revision: 2);
                Assert.That(slot.TryStepCoalescedSave(0.0, static () => new TestDoc("rev-2")), Is.True);
                return new TestDoc("stale-rev-1");
            });
            await slot.FlushCoalescedWritesAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(steppedOld, Is.False);
                Assert.That(slot.LastFlushedRevision, Is.EqualTo(2));
                Assert.That(slot.Value?.Name, Is.EqualTo("rev-2"));
            });
        }

        var workflow = new GuardedSaveWorkflow();
        await using (workflow.ConfigureAwait(false))
        {
            workflow.RegisterSlot("s", new GuardedDocumentSlot<TestDoc>(storage, "user://stale_order_wf.json", SerializeDoc, ParseDoc));
            _ = await workflow.LoadAllAsync().ConfigureAwait(false);
            workflow.MarkSlotDirty("s", revision: 1);

            var wfSteppedOld = workflow.TryStepCoalescedSave("s", 0.0, () =>
            {
                workflow.MarkSlotDirty("s", revision: 2);
                Assert.That(workflow.TryStepCoalescedSave("s", 0.0, static () => new TestDoc("wf-rev-2")), Is.True);
                return new TestDoc("wf-stale-rev-1");
            });
            await workflow.FlushSlotCoalescedWritesAsync("s").ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(wfSteppedOld, Is.False);
                Assert.That(workflow.GetValue<TestDoc>("s")?.Name, Is.EqualTo("wf-rev-2"));
            });
        }
    }

    /// <summary>
    ///     验证在旧基线修订 100 写入尚未完成时调用 <see cref="GuardedDocumentSlot{T}.ResetDebounceState" />
    ///     并标记新基线修订 1 后，旧写入完成不会把 <see cref="GuardedDocumentSlot{T}.LastFlushedRevision" />
    ///     回写为 100 或清除新基线脏标记，确保修订 1 被正常保存。
    /// </summary>
    [Test]
    public async Task ResetDebounceState_WhilePriorRevisionWriteIsInFlight_ShouldNotDropNewBaselineRevision()
    {
        var gated = new BlockingWriteStorage(new InMemoryStorage());
        var slot = new GuardedDocumentSlot<TestDoc>(gated, "user://reset_gen.json", SerializeDoc, ParseDoc);
        await using (slot.ConfigureAwait(false))
        {
            _ = await slot.LoadAsync().ConfigureAwait(false);
            gated.BlockNextWrite();
            slot.MarkDirty(revision: 100);
            Assert.That(slot.TryStepCoalescedSave(0.0, static () => new TestDoc("old-rev-100")), Is.True);
            await gated.WriteEntered.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

            slot.ResetDebounceState();
            slot.MarkDirty(revision: 1);

            gated.ReleaseWrite();
            await slot.FlushCoalescedWritesAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(slot.LastFlushedRevision, Is.Zero);
                Assert.That(slot.IsCoalescedDirty, Is.True);
            });

            Assert.That(slot.TryStepCoalescedSave(0.0, static () => new TestDoc("new-rev-1")), Is.True);
            await slot.FlushCoalescedWritesAsync().ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(slot.LastFlushedRevision, Is.EqualTo(1));
                Assert.That(slot.IsCoalescedDirty, Is.False);
                Assert.That(slot.Value?.Name, Is.EqualTo("new-rev-1"));
            });
        }
    }

    private sealed class BlockingWriteStorage(IStorage inner) : IStorage
    {
        private readonly TaskCompletionSource _releaseGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _armed;
        public bool FailAfterRelease
        {
            get; set;
        }
        public TaskCompletionSource WriteEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void BlockNextWrite() => Volatile.Write(ref _armed, 1);
        public void ReleaseWrite() => _releaseGate.TrySetResult();

        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) => inner.ExistsAsync(key, cancellationToken);
        public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default) => inner.ReadAsync<T>(key, cancellationToken);
        public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default) => inner.WriteAsync(key, value, cancellationToken);
        public Task DeleteAsync(string key, CancellationToken cancellationToken = default) => inner.DeleteAsync(key, cancellationToken);
        public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default) => inner.ReadSnapshotAsync(key, cancellationToken);
        public async Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            if (await AwaitGateIfArmedAsync(cancellationToken).ConfigureAwait(false))
            {
                await inner.WriteSnapshotAsync(key, snapshot, cancellationToken).ConfigureAwait(false);
                return;
            }

            if (FailAfterRelease)
            {
                throw new IOException("Simulated write failure after gate release.");
            }

            await inner.WriteSnapshotAsync(key, snapshot, cancellationToken).ConfigureAwait(false);
        }

        public async Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            if (await AwaitGateIfArmedAsync(cancellationToken).ConfigureAwait(false))
            {
                return await inner.TryCreateSnapshotAsync(key, snapshot, cancellationToken).ConfigureAwait(false);
            }

            if (FailAfterRelease)
            {
                throw new IOException("Simulated create failure after gate release.");
            }

            return await inner.TryCreateSnapshotAsync(key, snapshot, cancellationToken).ConfigureAwait(false);
        }

        private async Task<bool> AwaitGateIfArmedAsync(CancellationToken cancellationToken)
        {
            if (Interlocked.Exchange(ref _armed, 0) == 1)
            {
                WriteEntered.TrySetResult();
                await _releaseGate.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
                return true;
            }

            return false;
        }
        public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default) => inner.ListDirectoriesAsync(path, cancellationToken);
        public Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default) => inner.ListFilesAsync(path, cancellationToken);
        public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default) => inner.DirectoryExistsAsync(path, cancellationToken);
        public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default) => inner.CreateDirectoryAsync(path, cancellationToken);
    }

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
