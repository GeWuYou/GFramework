// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Setting;
using GFramework.Game.Storage;
using NUnit.Framework;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="VersionedDocumentStore{T}.OffloadSerialization" />、<see cref="GuardedSaveWorkflow{TProfile, TCheckpoint}" />
///     代际自动存档与双阶段结算、<see cref="SaveCatalogStore{TEntry, TPayload}" />、<see cref="UnifiedSettingsDataRepository" />
///     损坏只读锁存、<see cref="AccessibilitySettings" /> 及 <see cref="SettingsDraftController{TDraft}" />。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SaveCatalogAndWorkflowExtensionsTests
{
    private sealed record TestProfile(int Gold);

    private sealed record TestCheckpoint(int Floor);

    private sealed record TestCatalogEntry(string SlotId, string PayloadKey, string Label);

    private sealed record TestDraft(float Volume, bool ReducedMotion);

    /// <summary>验证开启后台序列化卸载后单文件文档读写往返保持一致。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task VersionedDocumentStore_OffloadSerialization_Should_RoundTrip()
    {
        var storage = new InMemoryStorage();
        using var store = new VersionedDocumentStore<TestProfile>(
            storage,
            "profile.json",
            static p => p.Gold.ToString(System.Globalization.CultureInfo.InvariantCulture),
            static raw => int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var gold)
                ? DocumentParseResult.Valid(new TestProfile(gold))
                : DocumentParseResult.Corrupt<TestProfile>("invalid"))
        {
            OffloadSerialization = true,
        };

        var saved = await store.SaveAsync(new TestProfile(321)).ConfigureAwait(false);
        var loaded = await store.LoadAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(saved.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(loaded.Status, Is.EqualTo(DocumentLoadStatus.Valid));
            Assert.That(loaded.Value, Is.EqualTo(new TestProfile(321)));
        });
    }

    /// <summary>验证双阶段结算先持久化主档案再清理断点，并支持新局代际作废旧自动存档。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GuardedSaveWorkflow_GenerationalAutoSaveAndTwoPhaseSettlement_Should_Work()
    {
        var storage = new InMemoryStorage();
        var profileSlot = new GuardedDocumentSlot<TestProfile>(
            storage, "profile.json",
            static p => p.Gold.ToString(System.Globalization.CultureInfo.InvariantCulture),
            static raw => DocumentParseResult.Valid(new TestProfile(int.Parse(raw, System.Globalization.CultureInfo.InvariantCulture))));
        var checkpointSlot = new GuardedDocumentSlot<TestCheckpoint>(
            storage, "checkpoint.json",
            static c => c.Floor.ToString(System.Globalization.CultureInfo.InvariantCulture),
            static raw => DocumentParseResult.Valid(new TestCheckpoint(int.Parse(raw, System.Globalization.CultureInfo.InvariantCulture))));

        using var workflow = new GuardedSaveWorkflow<TestProfile, TestCheckpoint>(profileSlot, checkpointSlot);
        _ = await workflow.LoadAllAsync().ConfigureAwait(false);

        var gen1 = await workflow.BeginSessionAsync().ConfigureAwait(false);
        DocumentSaveResult? lastAutoSave = null;
        await workflow.EnqueueAutoSave(new TestCheckpoint(4), r => lastAutoSave = r).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(gen1, Is.EqualTo(1));
            Assert.That(lastAutoSave?.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(workflow.HasValidCheckpoint, Is.True);
        });

        var settlement = await workflow.SettleAsync(new TestProfile(500), clearCheckpoint: true).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(settlement.FullySettled, Is.True);
            Assert.That(workflow.Profile, Is.EqualTo(new TestProfile(500)));
            Assert.That(workflow.HasValidCheckpoint, Is.False);
            Assert.That(workflow.HasPendingCheckpointCleanup, Is.False);
            Assert.That(workflow.CheckpointGeneration, Is.GreaterThan(gen1));
        });
    }

    /// <summary>验证连续入队同代自动存档不会丢失最新快照，且开启新会话后旧代自动存档不会覆盖新局断点。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GuardedSaveWorkflow_CoalescedAutoSaves_Should_PersistLatestAndDropStaleGeneration()
    {
        var storage = new InMemoryStorage();
        var profileSlot = new GuardedDocumentSlot<TestProfile>(
            storage, "profile.json",
            static p => p.Gold.ToString(CultureInfo.InvariantCulture),
            static raw => DocumentParseResult.Valid(new TestProfile(int.Parse(raw, CultureInfo.InvariantCulture))));
        var checkpointSlot = new GuardedDocumentSlot<TestCheckpoint>(
            storage, "checkpoint.json",
            static c => c.Floor.ToString(CultureInfo.InvariantCulture),
            static raw => DocumentParseResult.Valid(new TestCheckpoint(int.Parse(raw, CultureInfo.InvariantCulture))));

        using var workflow = new GuardedSaveWorkflow<TestProfile, TestCheckpoint>(profileSlot, checkpointSlot);
        _ = await workflow.LoadAllAsync().ConfigureAwait(false);
        _ = await workflow.BeginSessionAsync().ConfigureAwait(false);

        var t1 = workflow.EnqueueAutoSave(new TestCheckpoint(1));
        var t2 = workflow.EnqueueAutoSave(new TestCheckpoint(2));
        var t3 = workflow.EnqueueAutoSave(new TestCheckpoint(3));
        await Task.WhenAll(t1, t2, t3).ConfigureAwait(false);

        Assert.That(workflow.Checkpoint, Is.EqualTo(new TestCheckpoint(3)));

        var staleGen = workflow.CheckpointGeneration;
        var newGen = await workflow.BeginSessionAsync().ConfigureAwait(false);
        await workflow.EnqueueAutoSave(new TestCheckpoint(10)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(newGen, Is.GreaterThan(staleGen));
            Assert.That(workflow.Checkpoint, Is.EqualTo(new TestCheckpoint(10)));
        });
    }

    /// <summary>验证多槽位存档目录存储器的保存、加载、损坏槽位隔离巡检与安全删除。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SaveCatalogStore_Should_SaveInspectIsolateCorruptAndDeleteSlots()
    {
        var storage = new InMemoryStorage();
        using var store = new SaveCatalogStore<TestCatalogEntry, TestCheckpoint>(
            storage,
            "catalog.json",
            entries => string.Join('\n', entries.Select(static e => $"{e.SlotId}|{e.PayloadKey}|{e.Label}")),
            raw =>
            {
                var list = new List<TestCatalogEntry>();
                foreach (var line in raw.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = line.Split('|');
                    list.Add(new TestCatalogEntry(parts[0], parts[1], parts[2]));
                }

                return DocumentParseResult.Valid(list);
            },
            static e => e.SlotId,
            static e => e.PayloadKey,
            static p => p.Floor.ToString(System.Globalization.CultureInfo.InvariantCulture),
            static raw => int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var floor)
                ? DocumentParseResult.Valid(new TestCheckpoint(floor))
                : DocumentParseResult.Corrupt<TestCheckpoint>("bad floor"));

        _ = await store.LoadCatalogAsync().ConfigureAwait(false);
        Assert.That(await store.SaveSlotAsync(new TestCatalogEntry("s1", "slot_1.json", "Slot 1"), new TestCheckpoint(7)).ConfigureAwait(false), Is.True);
        Assert.That(await store.SaveSlotAsync(new TestCatalogEntry("s2", "slot_2.json", "Slot 2"), new TestCheckpoint(9)).ConfigureAwait(false), Is.True);

        // 模拟 slot_2 载荷文件损坏，巡检应隔离 s2 而不影响健康槽位 s1。
        await storage.WriteSnapshotAsync("slot_2.json", new StorageSnapshot("corrupt"u8.ToArray())).ConfigureAwait(false);
        var health = await store.InspectAllSlotsAsync().ConfigureAwait(false);
        var s1 = await store.LoadSlotAsync("s1").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(health["s1"], Is.EqualTo(SaveCatalogSlotStatus.Valid));
            Assert.That(health["s2"], Is.EqualTo(SaveCatalogSlotStatus.Corrupt));
            Assert.That(s1.Status, Is.EqualTo(SaveCatalogSlotStatus.Valid));
            Assert.That(s1.Payload, Is.EqualTo(new TestCheckpoint(7)));
        });

        Assert.That(await store.DeleteSlotAsync("s2").ConfigureAwait(false), Is.True);
        Assert.That(store.FindEntry("s2"), Is.Null);
        Assert.That(await storage.ExistsAsync("slot_2.json").ConfigureAwait(false), Is.False);
    }

    /// <summary>验证多槽位存档目录存储器的 UTF-8 字节重载可在零 UTF-16 中转下保存、加载、巡检并删除槽位。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SaveCatalogStore_Utf8Overload_Should_SaveLoadInspectAndDelete()
    {
        var storage = new InMemoryStorage();
        using var store = new SaveCatalogStore<TestCatalogEntry, TestCheckpoint>(
            storage,
            "catalog_utf8.json",
            entries => Encoding.UTF8.GetBytes(string.Join('\n', entries.Select(static e => $"{e.SlotId}|{e.PayloadKey}|{e.Label}"))),
            bytes =>
            {
                var raw = Encoding.UTF8.GetString(bytes.Span);
                var list = new List<TestCatalogEntry>();
                foreach (var line in raw.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = line.Split('|');
                    list.Add(new TestCatalogEntry(parts[0], parts[1], parts[2]));
                }

                return DocumentParseResult.Valid(list);
            },
            static e => e.SlotId,
            static e => e.PayloadKey,
            static p => Encoding.UTF8.GetBytes(p.Floor.ToString(CultureInfo.InvariantCulture)),
            static bytes => int.TryParse(Encoding.UTF8.GetString(bytes.Span), NumberStyles.Integer, CultureInfo.InvariantCulture, out var floor)
                ? DocumentParseResult.Valid(new TestCheckpoint(floor))
                : DocumentParseResult.Corrupt<TestCheckpoint>("bad floor"));

        _ = await store.LoadCatalogAsync().ConfigureAwait(false);
        Assert.That(await store.SaveSlotAsync(new TestCatalogEntry("u1", "utf8_1.json", "UTF8 1"), new TestCheckpoint(11)).ConfigureAwait(false), Is.True);
        var loaded = await store.LoadSlotAsync("u1").ConfigureAwait(false);
        var health = await store.InspectAllSlotsAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(loaded.Status, Is.EqualTo(SaveCatalogSlotStatus.Valid));
            Assert.That(loaded.Payload, Is.EqualTo(new TestCheckpoint(11)));
            Assert.That(health["u1"], Is.EqualTo(SaveCatalogSlotStatus.Valid));
        });

        Assert.That(await store.DeleteSlotAsync("u1").ConfigureAwait(false), Is.True);
        Assert.That(await storage.ExistsAsync("utf8_1.json").ConfigureAwait(false), Is.False);
    }

    /// <summary>验证开启损坏只读锁存后，损坏设置文件不会被默认写入覆写，清除锁存后恢复写入。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task UnifiedSettingsDataRepository_CorruptReadOnlyLatch_Should_ProtectCorruptFileUntilCleared()
    {
        var serializer = GameTestsJsonContext.CreateSerializer();
        var storage = new InMemoryStorage(serializer);
        const string corruptPayload = "{not valid json";
        await storage.WriteSnapshotAsync("settings.json", new StorageSnapshot(Encoding.UTF8.GetBytes(corruptPayload)))
            .ConfigureAwait(false);

        using var repo = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            new DataRepositoryOptions { LatchReadOnlyOnCorruptLoad = true, EnableEvents = false },
            "settings.json");

        var location = new DataLocation("accessibility");
        var loaded = await repo.LoadAsync<AccessibilitySettings>(location).ConfigureAwait(false);
        loaded.ReducedMotion = true;
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => repo.SaveAsync(location, loaded))
            .ConfigureAwait(false);

        var stillCorrupt = (await storage.ReadSnapshotAsync("settings.json").ConfigureAwait(false)).ReadText();
        Assert.Multiple(() =>
        {
            Assert.That(repo.IsReadOnlyLatched, Is.True);
            Assert.That(repo.LastLoadFailure, Is.Not.Null);
            Assert.That(stillCorrupt, Is.EqualTo(corruptPayload));
        });

        await repo.ClearReadOnlyLatchAsync(reloadFromStorage: false).ConfigureAwait(false);
        await repo.SaveAsync(location, loaded).ConfigureAwait(false);
        var persisted = (await storage.ReadSnapshotAsync("settings.json").ConfigureAwait(false)).ReadText();
        Assert.Multiple(() =>
        {
            Assert.That(repo.IsReadOnlyLatched, Is.False);
            Assert.That(persisted, Does.Contain("accessibility"));
        });
    }

    /// <summary>验证新目录实例未显式 LoadCatalogAsync 即保存时保留已有槽位，且拒绝跨槽位共享同一载荷键。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SaveCatalogStore_Should_AutoLoadExistingCatalogAndRejectSharedPayloadKey()
    {
        var storage = new InMemoryStorage();
        SaveCatalogStore<TestCatalogEntry, TestCheckpoint> CreateStore() => new(
            storage,
            "catalog.json",
            entries => string.Join('\n', entries.Select(static e => $"{e.SlotId}|{e.PayloadKey}|{e.Label}")),
            raw =>
            {
                var list = new List<TestCatalogEntry>();
                foreach (var line in raw.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    var parts = line.Split('|');
                    list.Add(new TestCatalogEntry(parts[0], parts[1], parts[2]));
                }

                return DocumentParseResult.Valid(list);
            },
            static e => e.SlotId,
            static e => e.PayloadKey,
            static p => p.Floor.ToString(CultureInfo.InvariantCulture),
            static raw => int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var floor)
                ? DocumentParseResult.Valid(new TestCheckpoint(floor))
                : DocumentParseResult.Corrupt<TestCheckpoint>("bad floor"));

        using (var first = CreateStore())
        {
            Assert.That(await first.SaveSlotAsync(new TestCatalogEntry("s1", "slot_1.json", "Slot 1"), new TestCheckpoint(1)).ConfigureAwait(false), Is.True);
        }

        using var second = CreateStore();
        Assert.That(await second.SaveSlotAsync(new TestCatalogEntry("s2", "slot_2.json", "Slot 2"), new TestCheckpoint(2)).ConfigureAwait(false), Is.True);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            second.SaveSlotAsync(new TestCatalogEntry("s3", "slot_1.json", "Alias"), new TestCheckpoint(3)))
            .ConfigureAwait(false);
        Assert.That(await second.SaveSlotAsync(new TestCatalogEntry("s4", "saves//slot_alias.json", "Alias"), new TestCheckpoint(4)).ConfigureAwait(false), Is.True);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            second.SaveSlotAsync(new TestCatalogEntry("s5", "saves/slot_alias.json", "Duplicate Alias"), new TestCheckpoint(6)))
            .ConfigureAwait(false);
        Assert.That(await second.SaveSlotAsync(new TestCatalogEntry("s4", "saves/slot_alias.json", "Alias Normalized"), new TestCheckpoint(5)).ConfigureAwait(false), Is.True);

        var loadedS1 = await second.LoadSlotAsync("s1").ConfigureAwait(false);
        var loadedS2 = await second.LoadSlotAsync("s2").ConfigureAwait(false);
        var loadedS4 = await second.LoadSlotAsync("s4").ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(loadedS1.Status, Is.EqualTo(SaveCatalogSlotStatus.Valid));
            Assert.That(loadedS1.Payload, Is.EqualTo(new TestCheckpoint(1)));
            Assert.That(loadedS2.Status, Is.EqualTo(SaveCatalogSlotStatus.Valid));
            Assert.That(loadedS2.Payload, Is.EqualTo(new TestCheckpoint(2)));
            Assert.That(loadedS4.Status, Is.EqualTo(SaveCatalogSlotStatus.Valid));
            Assert.That(loadedS4.Payload, Is.EqualTo(new TestCheckpoint(5)));
        });
    }

    /// <summary>验证自动存档回调抛异常不会永久阻塞后续会话启动，且重试待清理断点拒绝删除新会话断点。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GuardedSaveWorkflow_FailedAutoSaveAndStaleCleanupRetry_Should_StaySafe()
    {
        var storage = new InMemoryStorage();
        var profileSlot = new GuardedDocumentSlot<TestProfile>(
            storage, "profile.json",
            static p => p.Gold.ToString(CultureInfo.InvariantCulture),
            static raw => DocumentParseResult.Valid(new TestProfile(int.Parse(raw, CultureInfo.InvariantCulture))));
        var checkpointSlot = new GuardedDocumentSlot<TestCheckpoint>(
            storage, "checkpoint.json",
            static c => c.Floor.ToString(CultureInfo.InvariantCulture),
            static raw => DocumentParseResult.Valid(new TestCheckpoint(int.Parse(raw, CultureInfo.InvariantCulture))));

        using var workflow = new GuardedSaveWorkflow<TestProfile, TestCheckpoint>(profileSlot, checkpointSlot);
        _ = await workflow.LoadAllAsync().ConfigureAwait(false);
        _ = await workflow.BeginSessionAsync().ConfigureAwait(false);

        _ = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            workflow.EnqueueAutoSave(new TestCheckpoint(1), static _ => throw new InvalidOperationException("boom")))
            .ConfigureAwait(false);

        var nextGen = await workflow.BeginSessionAsync().ConfigureAwait(false);
        await workflow.EnqueueAutoSave(new TestCheckpoint(2)).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(nextGen, Is.GreaterThan(1));
            Assert.That(workflow.Checkpoint, Is.EqualTo(new TestCheckpoint(2)));
        });
    }

    /// <summary>验证无障碍设置数值钳制、重置与事务型设置草稿控制器的预览、取消回滚与提交。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task AccessibilitySettingsAndDraftController_Should_ClampPreviewRevertAndCommit()
    {
        var settings = new AccessibilitySettings
        {
            ReducedMotion = true,
            ScreenShakeScale = 3.5f,
            UiScale = 0.2f,
            TextScaleIndex = -4,
        };

        Assert.Multiple(() =>
        {
            Assert.That(settings.ScreenShakeScale, Is.EqualTo(1.0f));
            Assert.That(settings.UiScale, Is.EqualTo(0.75f));
            Assert.That(settings.TextScaleIndex, Is.Zero);
        });

        var appliedVolume = 0.8f;
        var committed = new List<TestDraft>();
        var controller = new SettingsDraftController<TestDraft>();
        controller.BeginEdit(new TestDraft(0.8f, ReducedMotion: false));

        await controller.PreviewAsync(
            static d => d with { Volume = 0.3f },
            (d, _) =>
            {
                appliedVolume = d.Volume;
                return Task.CompletedTask;
            }).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(controller.IsDirty, Is.True);
            Assert.That(appliedVolume, Is.EqualTo(0.3f));
        });

        await controller.CancelAsync((orig, _) =>
        {
            appliedVolume = orig.Volume;
            return Task.CompletedTask;
        }).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(controller.IsDirty, Is.False);
            Assert.That(appliedVolume, Is.EqualTo(0.8f));
        });

        controller.Update(static d => d with { ReducedMotion = true });
        var didCommit = await controller.CommitAsync((d, _) =>
        {
            committed.Add(d);
            return Task.CompletedTask;
        }).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(didCommit, Is.True);
            Assert.That(controller.IsDirty, Is.False);
            Assert.That(committed, Is.EqualTo((TestDraft[])[new TestDraft(0.8f, ReducedMotion: true)]));
        });
    }

    /// <summary>验证草稿控制器的预览、提交与取消回滚在异步续延后仍于调用方同步上下文触发 <see cref="SettingsDraftController{TDraft}.StateChanged" />。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SettingsDraftController_CommitAndCancel_ShouldRaiseStateChangedOnCallerSynchronizationContext()
    {
        var controller = new SettingsDraftController<TestDraft>();
        var customContext = new InlineTrackingSynchronizationContext();
        var observedContexts = new List<SynchronizationContext?>();
        controller.StateChanged += (_, _) => observedContexts.Add(SynchronizationContext.Current);

        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(customContext);
        try
        {
            controller.BeginEdit(new TestDraft(0.8f, ReducedMotion: false));
            await controller.PreviewAsync(
                static d => d with { Volume = 0.2f },
                static (_, ct) => Task.Run(() => Task.Delay(5, ct), ct));

            await controller.CancelAsync(
                static (_, ct) => Task.Run(() => Task.Delay(5, ct), ct));

            controller.Update(static d => d with { ReducedMotion = true });
            var committed = await controller.CommitAsync(
                static (_, ct) => Task.Run(() => Task.Delay(5, ct), ct));

            Assert.Multiple(() =>
            {
                Assert.That(committed, Is.True);
                Assert.That(observedContexts, Has.Count.GreaterThanOrEqualTo(4));
                Assert.That(observedContexts.TrueForAll(ctx => ReferenceEquals(ctx, customContext)), Is.True);
            });
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    /// <summary>验证在 <see cref="SettingsDraftController{TDraft}.CommitAsync" /> 异步持久化期间发生的新编辑不会被旧快照覆写且保持脏态。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task SettingsDraftController_EditDuringInFlightCommit_ShouldPreserveNewerEditsAndStayDirty()
    {
        var controller = new SettingsDraftController<TestDraft>();
        controller.BeginEdit(new TestDraft(0.8f, ReducedMotion: false));
        controller.Update(static d => d with { Volume = 0.3f });

        var commitStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseCommit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        TestDraft? persisted = null;

        var commitTask = controller.CommitAsync(async (snapshot, _) =>
        {
            persisted = snapshot;
            commitStarted.TrySetResult();
            await releaseCommit.Task.ConfigureAwait(false);
        });

        await commitStarted.Task.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        // 在异步落盘进行期间修改草稿，提交完成后不得丢弃该编辑。
        controller.Update(static d => d with { Volume = 0.9f, ReducedMotion = true });
        releaseCommit.TrySetResult();

        var didCommit = await commitTask.ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(didCommit, Is.True);
            Assert.That(persisted, Is.EqualTo(new TestDraft(0.3f, ReducedMotion: false)));
            Assert.That(controller.Original, Is.EqualTo(new TestDraft(0.3f, ReducedMotion: false)));
            Assert.That(controller.Current, Is.EqualTo(new TestDraft(0.9f, ReducedMotion: true)));
            Assert.That(controller.IsDirty, Is.True);
        });
    }

    /// <summary>验证结算断点清理失败后，新会话写入相同内容指纹的断点时重试旧清理会返回冲突且不会误删新进度。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GuardedSaveWorkflow_RetryPendingCheckpointCleanup_Should_RejectIdenticalFingerprintFromNewSession()
    {
        var storage = new FaultInjectingStorage(new InMemoryStorage());
        var profileSlot = new GuardedDocumentSlot<TestProfile>(
            storage, "profile.json",
            static p => p.Gold.ToString(CultureInfo.InvariantCulture),
            static raw => DocumentParseResult.Valid(new TestProfile(int.Parse(raw, CultureInfo.InvariantCulture))));
        var checkpointSlot = new GuardedDocumentSlot<TestCheckpoint>(
            storage, "checkpoint.json",
            static c => c.Floor.ToString(CultureInfo.InvariantCulture),
            static raw => DocumentParseResult.Valid(new TestCheckpoint(int.Parse(raw, CultureInfo.InvariantCulture))));

        using var workflow = new GuardedSaveWorkflow<TestProfile, TestCheckpoint>(profileSlot, checkpointSlot);
        _ = await workflow.LoadAllAsync().ConfigureAwait(false);
        _ = await workflow.BeginSessionAsync().ConfigureAwait(false);
        _ = await workflow.SaveCheckpointAsync(new TestCheckpoint(4)).ConfigureAwait(false);

        storage.FailDeleteKey = "checkpoint.json";
        var settlement = await workflow.SettleAsync(new TestProfile(500), clearCheckpoint: true).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(settlement.ProfileSaved, Is.True);
            Assert.That(settlement.CheckpointDeleteResult?.Succeeded, Is.False);
            Assert.That(workflow.HasPendingCheckpointCleanup, Is.True);
        });

        storage.FailDeleteKey = null;
        _ = await workflow.BeginSessionAsync().ConfigureAwait(false);
        var savedNew = await workflow.SaveCheckpointAsync(new TestCheckpoint(4)).ConfigureAwait(false);
        var retry = await workflow.RetryPendingCheckpointCleanupAsync().ConfigureAwait(false);

        var checkpointStillExists = await storage.ExistsAsync("checkpoint.json").ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(savedNew.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(retry.Succeeded, Is.False);
            Assert.That(retry.Conflict, Is.True);
            Assert.That(checkpointStillExists, Is.True);
        });
    }

    /// <summary>验证解除只读锁存后首次重置写盘失败时，再次重试不会用空内存快照覆写保留的历史备份。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task UnifiedSettingsDataRepository_FailedResetRetry_Should_PreserveRetainedBackup()
    {
        var serializer = GameTestsJsonContext.CreateSerializer();
        var storage = new FaultInjectingStorage(new InMemoryStorage(serializer));
        const string retainedBackup = "{retained-corrupt-backup}";
        await storage.WriteSnapshotAsync(
            "settings.json.backup",
            new StorageSnapshot(Encoding.UTF8.GetBytes(retainedBackup))).ConfigureAwait(false);
        await storage.WriteSnapshotAsync(
            "settings.json",
            new StorageSnapshot(Encoding.UTF8.GetBytes("{not valid json"))).ConfigureAwait(false);

        using var repo = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            new DataRepositoryOptions { LatchReadOnlyOnCorruptLoad = true, AutoBackup = true, EnableEvents = false },
            "settings.json");

        var location = new DataLocation("accessibility");
        var loaded = await repo.LoadAsync<AccessibilitySettings>(location).ConfigureAwait(false);
        Assert.That(repo.IsReadOnlyLatched, Is.True);

        await repo.ClearReadOnlyLatchAsync(reloadFromStorage: false).ConfigureAwait(false);
        loaded.ReducedMotion = true;

        storage.FailWriteKey = "settings.json";
        _ = await Assert.ThrowsAsync<IOException>(() => repo.SaveAsync(location, loaded)).ConfigureAwait(false);

        storage.FailWriteKey = null;
        await repo.SaveAsync(location, loaded).ConfigureAwait(false);

        var backupAfterRetry = (await storage.ReadSnapshotAsync("settings.json.backup").ConfigureAwait(false)).ReadText();
        var primaryAfterRetry = (await storage.ReadSnapshotAsync("settings.json").ConfigureAwait(false)).ReadText();
        Assert.Multiple(() =>
        {
            Assert.That(backupAfterRetry, Is.EqualTo(retainedBackup));
            Assert.That(primaryAfterRetry, Does.Contain("accessibility"));
        });
    }

    private sealed class FaultInjectingStorage(InMemoryStorage inner) : IStorage
    {
        public string? FailDeleteKey
        {
            get;
            set;
        }

        public string? FailWriteKey
        {
            get;
            set;
        }

        /// <inheritdoc />
        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) =>
            inner.ExistsAsync(key, cancellationToken);

        /// <inheritdoc />
        public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default) =>
            inner.ReadAsync<T>(key, cancellationToken);

        /// <inheritdoc />
        public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default)
        {
            if (string.Equals(key, FailWriteKey, StringComparison.Ordinal))
            {
                return Task.FromException(new IOException("Injected write failure."));
            }

            return inner.WriteAsync(key, value, cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
        {
            if (string.Equals(key, FailDeleteKey, StringComparison.Ordinal))
            {
                return Task.FromException(new IOException("Injected delete failure."));
            }

            return inner.DeleteAsync(key, cancellationToken);
        }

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
        public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            if (string.Equals(key, FailWriteKey, StringComparison.Ordinal))
            {
                return Task.FromException(new IOException("Injected snapshot write failure."));
            }

            return inner.WriteSnapshotAsync(key, snapshot, cancellationToken);
        }

        /// <inheritdoc />
        public Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            if (string.Equals(key, FailWriteKey, StringComparison.Ordinal))
            {
                return Task.FromException<bool>(new IOException("Injected snapshot create failure."));
            }

            return inner.TryCreateSnapshotAsync(key, snapshot, cancellationToken);
        }
    }

    private sealed class InlineTrackingSynchronizationContext : SynchronizationContext
    {
        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object? state)
        {
            var previous = Current;
            SetSynchronizationContext(this);
            try
            {
                d(state);
            }
            finally
            {
                SetSynchronizationContext(previous);
            }
        }
    }
}
