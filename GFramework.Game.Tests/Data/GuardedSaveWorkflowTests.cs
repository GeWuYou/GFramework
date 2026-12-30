// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Threading;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Data;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="GuardedSaveWorkflow{TProfile,TCheckpoint}" /> 与通用多槽位
///     <see cref="GuardedSaveWorkflow" /> 对主档案、断点及自定义命名槽位的加载、
///     指纹守卫写入、恢复确认与安全清理行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GuardedSaveWorkflowTests
{
    /// <summary>验证双槽联合加载、保存、清理以及损坏文件恢复确认守卫。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task Workflow_Should_CoordinateProfileAndCheckpointLifecycle()
    {
        var storage = new InMemoryStorage();
        using var workflow = new GuardedSaveWorkflow<ProfileDto, CheckpointDto>(
            new GuardedDocumentSlot<ProfileDto>(
                storage,
                "profile.json",
                static p => JsonSerializer.Serialize(p),
                ParseDto<ProfileDto>),
            new GuardedDocumentSlot<CheckpointDto>(
                storage,
                "checkpoint.json",
                static c => JsonSerializer.Serialize(c),
                ParseDto<CheckpointDto>));

        var initial = await workflow.LoadAllAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(initial.Profile.Status, Is.EqualTo(DocumentLoadStatus.Missing));
            Assert.That(initial.Checkpoint.Status, Is.EqualTo(DocumentLoadStatus.Missing));
            Assert.That(workflow.HasValidCheckpoint, Is.False);
            Assert.That(workflow.AnyRequiresRecovery, Is.False);
        });

        var saveProfile = await workflow.SaveProfileAsync(new ProfileDto { Rank = 4 }).ConfigureAwait(false);
        var saveCheckpoint = await workflow.SaveCheckpointAsync(new CheckpointDto { Wave = 9 }).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(saveProfile.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(saveCheckpoint.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(workflow.Profile?.Rank, Is.EqualTo(4));
            Assert.That(workflow.Checkpoint?.Wave, Is.EqualTo(9));
            Assert.That(workflow.HasValidCheckpoint, Is.True);
        });

        var cleared = await workflow.ClearCheckpointAsync().ConfigureAwait(false);
        var clearedAgain = await workflow.ClearCheckpointAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(cleared.Succeeded, Is.True);
            Assert.That(clearedAgain.Succeeded, Is.True);
            Assert.That(workflow.HasValidCheckpoint, Is.False);
        });
    }

    /// <summary>验证非泛型多槽位 <see cref="GuardedSaveWorkflow" /> 支持注册 3 个以上异构槽位、统一加载、多槽清理结算与恢复巡检。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task MultiSlotWorkflow_Should_CoordinateHeterogeneousSlotsAndSettlementCleanup()
    {
        var inner = new InMemoryStorage();
        var gatedStorage = new GatedCheckpointWriteStorage(inner, "temp_run.json") { FailDelete = true };
        var workflow = CreateThreeSlotWorkflow(gatedStorage);
        await using (workflow.ConfigureAwait(false))
        {
            Assert.That(workflow.SlotIds, Is.EqualTo((string[])["profile", "checkpoint", "tempRun"]));
            var initialStatuses = await workflow.LoadAllAsync().ConfigureAwait(false);
            Assert.That(initialStatuses.Values.All(static s => s == DocumentLoadStatus.Missing), Is.True);

            _ = await workflow.SaveSlotAsync("checkpoint", new CheckpointDto { Wave = 6 }).ConfigureAwait(false);
            _ = await workflow.SaveSlotAsync("tempRun", new MetaDto { Seed = "seed-99" }).ConfigureAwait(false);
            var settlement = await workflow.SettleAsync("profile", new ProfileDto { Rank = 12 }, ["checkpoint", "tempRun"])
                .ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(settlement.PrimarySaved, Is.True);
                Assert.That(settlement.FullySettled, Is.False);
                Assert.That(settlement.CleanupResults["checkpoint"].Succeeded, Is.True);
                Assert.That(settlement.CleanupResults["tempRun"].Succeeded, Is.False);
                Assert.That(workflow.PendingCleanupSlotIds, Is.EqualTo((string[])["tempRun"]));
                Assert.That(workflow.GetValue<ProfileDto>("profile")?.Rank, Is.EqualTo(12));
            });

            gatedStorage.FailDelete = false;
            var retryResults = await workflow.RetryPendingCleanupsAsync().ConfigureAwait(false);
            var checkpointExists = await inner.ExistsAsync("checkpoint.json").ConfigureAwait(false);
            var tempRunExists = await inner.ExistsAsync("temp_run.json").ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(retryResults["tempRun"].Succeeded, Is.True);
                Assert.That(workflow.HasPendingCleanups, Is.False);
                Assert.That(checkpointExists, Is.False);
                Assert.That(tempRunExists, Is.False);
            });

            await inner.WriteSnapshotAsync("temp_run.json", new StorageSnapshot(Encoding.UTF8.GetBytes("{corrupt"))).ConfigureAwait(false);
            var afterCorrupt = await workflow.LoadAllAsync().ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(afterCorrupt["tempRun"], Is.EqualTo(DocumentLoadStatus.Corrupt));
                Assert.That(workflow.AnyRequiresRecovery, Is.True);
                Assert.That(workflow.SlotsRequiringRecovery, Is.EqualTo((string[])["tempRun"]));
            });
        }
    }

    /// <summary>验证多槽位结算在主槽写盘期间有并发更新写入待清理槽位时，拒绝误删新进度并报告冲突。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task MultiSlotWorkflow_SettleAsync_ShouldNotDeleteCleanupSlotUpdatedDuringPrimarySave()
    {
        var inner = new InMemoryStorage();
        var gatedStorage = new GatedCheckpointWriteStorage(inner, "profile.json");
        var workflow = CreateThreeSlotWorkflow(gatedStorage);
        await using (workflow.ConfigureAwait(false))
        {
            _ = await workflow.LoadAllAsync().ConfigureAwait(false);
            _ = await workflow.SaveSlotAsync("checkpoint", new CheckpointDto { Wave = 3 }).ConfigureAwait(false);

            gatedStorage.BlockNextWrite();
            var settleTask = workflow.SettleAsync("profile", new ProfileDto { Rank = 15 }, ["checkpoint"]);
            await gatedStorage.WriteEntered.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

            // 主槽写入落盘前有更新的断点进度到达，结算清理不得将其删除。
            var newerCheckpoint = await workflow.SaveSlotAsync("checkpoint", new CheckpointDto { Wave = 99 })
                .ConfigureAwait(false);
            gatedStorage.ReleaseWrite();

            var settlement = await settleTask.ConfigureAwait(false);
            var checkpointExists = await inner.ExistsAsync("checkpoint.json").ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(newerCheckpoint.Status, Is.EqualTo(DocumentSaveStatus.Saved));
                Assert.That(settlement.PrimarySaved, Is.True);
                Assert.That(settlement.FullySettled, Is.False);
                Assert.That(settlement.CleanupResults["checkpoint"].Succeeded, Is.False);
                Assert.That(settlement.CleanupResults["checkpoint"].Conflict, Is.True);
                Assert.That(workflow.HasPendingCleanups, Is.False);
                Assert.That(checkpointExists, Is.True);
                Assert.That(workflow.GetValue<CheckpointDto>("checkpoint")?.Wave, Is.EqualTo(99));
            });
        }
    }

    /// <summary>验证在槽位存在在途写入时调用 <see cref="GuardedSaveWorkflow.UnregisterSlot" /> 或 <see cref="GuardedSaveWorkflow.Dispose" /> 会延迟释放门闸，不抛出 <see cref="ObjectDisposedException" />。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task MultiSlotWorkflow_UnregisterOrDisposeDuringInFlightSave_ShouldDeferGateDisposal()
    {
        var inner1 = new InMemoryStorage();
        var gated1 = new GatedCheckpointWriteStorage(inner1, "checkpoint.json");
        var workflow1 = CreateThreeSlotWorkflow(gated1);
        DocumentSaveResult result1;
        await using (workflow1.ConfigureAwait(false))
        {
            _ = await workflow1.LoadAllAsync().ConfigureAwait(false);

            gated1.BlockNextWrite();
            var save1 = workflow1.SaveSlotAsync("checkpoint", new CheckpointDto { Wave = 7 });
            await gated1.WriteEntered.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
            Assert.That(workflow1.UnregisterSlot("checkpoint", disposeIfOwned: false), Is.True);
            gated1.ReleaseWrite();
            result1 = await save1.ConfigureAwait(false);
        }

        var inner2 = new InMemoryStorage();
        var gated2 = new GatedCheckpointWriteStorage(inner2, "checkpoint.json");
        var workflow2 = CreateThreeSlotWorkflow(gated2);
        _ = await workflow2.LoadAllAsync().ConfigureAwait(false);

        gated2.BlockNextWrite();
        var save2 = workflow2.SaveSlotAsync("checkpoint", new CheckpointDto { Wave = 8 });
        await gated2.WriteEntered.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        DisposeSynchronously(workflow2);
        gated2.ReleaseWrite();
        var result2 = await save2.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(result1.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(result2.Status, Is.EqualTo(DocumentSaveStatus.Saved));
        });
    }

    private static void DisposeSynchronously(GuardedSaveWorkflow workflow) => workflow.Dispose();

    /// <summary>验证多槽位结算在主槽提交成功后、清理阶段开始前被取消时仍保留待清理记录供后续安全重试。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task MultiSlotWorkflow_SettleAsync_WhenCanceledAfterPrimaryCommit_ShouldRetainPendingCleanups()
    {
        var inner = new InMemoryStorage();
        var gatedStorage = new GatedCheckpointWriteStorage(inner, "profile.json")
        {
            IgnoreCancellationOnGatedWrite = true,
        };
        var workflow = CreateThreeSlotWorkflow(gatedStorage);
        await using (workflow.ConfigureAwait(false))
        {
            _ = await workflow.LoadAllAsync().ConfigureAwait(false);
            _ = await workflow.SaveSlotAsync("checkpoint", new CheckpointDto { Wave = 11 }).ConfigureAwait(false);

            using var cts = new CancellationTokenSource();
            gatedStorage.BlockNextWrite();
            var settleTask = workflow.SettleAsync(
                "profile",
                new ProfileDto { Rank = 21 },
                ["checkpoint"],
                cancellationToken: cts.Token);
            await gatedStorage.WriteEntered.WaitAsync(TimeSpan.FromSeconds(5), cts.Token).ConfigureAwait(false);

            await cts.CancelAsync().ConfigureAwait(false);
            gatedStorage.ReleaseWrite();

            _ = await Assert.CatchAsync<OperationCanceledException>(() => settleTask).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(workflow.HasPendingCleanups, Is.True);
                Assert.That(workflow.PendingCleanupSlotIds, Is.EqualTo((string[])["checkpoint"]));
            });

            var retry = await workflow.RetryPendingCleanupsAsync(cancellationToken: CancellationToken.None).ConfigureAwait(false);
            var checkpointExists = await inner.ExistsAsync("checkpoint.json", CancellationToken.None).ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(retry["checkpoint"].Succeeded, Is.True);
                Assert.That(workflow.HasPendingCleanups, Is.False);
                Assert.That(checkpointExists, Is.False);
            });
        }
    }

    /// <summary>验证多槽位结算传入重复的待清理槽位标识时自动去重，不因二次清理触发假冲突。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task MultiSlotWorkflow_SettleAsync_WithDuplicateClearSlotIds_ShouldDeduplicateWithoutFalseConflict()
    {
        var inner = new InMemoryStorage();
        var workflow = CreateThreeSlotWorkflow(inner);
        await using (workflow.ConfigureAwait(false))
        {
            _ = await workflow.LoadAllAsync().ConfigureAwait(false);
            _ = await workflow.SaveSlotAsync("checkpoint", new CheckpointDto { Wave = 4 }).ConfigureAwait(false);

            var settlement = await workflow.SettleAsync(
                "profile",
                new ProfileDto { Rank = 22 },
                ["checkpoint", "checkpoint"]).ConfigureAwait(false);

            var checkpointExists = await inner.ExistsAsync("checkpoint.json").ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(settlement.PrimarySaved, Is.True);
                Assert.That(settlement.FullySettled, Is.True);
                Assert.That(settlement.CleanupResults, Has.Count.EqualTo(1));
                Assert.That(settlement.CleanupResults["checkpoint"].Succeeded, Is.True);
                Assert.That(settlement.CleanupResults["checkpoint"].Conflict, Is.False);
                Assert.That(checkpointExists, Is.False);
            });
        }
    }

    /// <summary>验证重叠结算乱序完成时，较旧结算不会覆写或抹除较新结算登记的待重试清理记录。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task MultiSlotWorkflow_OverlappingSettlementsOutOfOrder_ShouldPreserveNewerPendingCleanup()
    {
        var inner = new InMemoryStorage();
        var gatedStorage = new GatedCheckpointWriteStorage(inner, "profile.json");
        var workflow = CreateThreeSlotWorkflow(gatedStorage);
        await using (workflow.ConfigureAwait(false))
        {
            _ = await workflow.LoadAllAsync().ConfigureAwait(false);
            _ = await workflow.SaveSlotAsync("checkpoint", new CheckpointDto { Wave = 1 }).ConfigureAwait(false);

            // 结算 A 捕获较旧断点版本（v1）并在主槽 profile.json 写盘处挂起。
            gatedStorage.BlockNextWrite();
            var settlementATask = workflow.SettleAsync("profile", new ProfileDto { Rank = 10 }, ["checkpoint"]);
            await gatedStorage.WriteEntered.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

            // 期间写入较新断点（v2），结算 B 提交另一主槽 tempRun 且清理 checkpoint 失败，留下 v2 待清理记录。
            _ = await workflow.SaveSlotAsync("checkpoint", new CheckpointDto { Wave = 2 }).ConfigureAwait(false);
            gatedStorage.FailDelete = true;
            gatedStorage.FailDeleteKey = "checkpoint.json";
            var settlementB = await workflow.SettleAsync("tempRun", new MetaDto { Seed = "run-2" }, ["checkpoint"])
                .ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(settlementB.PrimarySaved, Is.True);
                Assert.That(settlementB.CleanupResults["checkpoint"].Succeeded, Is.False);
                Assert.That(workflow.HasPendingCleanups, Is.True);
            });

            // 放行结算 A 乱序完成：其旧记录（v1）不得覆盖或清除结算 B 留下的 v2 待清理记录。
            gatedStorage.ReleaseWrite();
            var settlementA = await settlementATask.ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(settlementA.PrimarySaved, Is.True);
                Assert.That(settlementA.CleanupResults["checkpoint"].Conflict, Is.True);
                Assert.That(workflow.HasPendingCleanups, Is.True);
                Assert.That(workflow.PendingCleanupSlotIds, Is.EqualTo((string[])["checkpoint"]));
            });

            gatedStorage.FailDelete = false;
            var retry = await workflow.RetryPendingCleanupsAsync().ConfigureAwait(false);
            var checkpointExists = await inner.ExistsAsync("checkpoint.json").ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(retry["checkpoint"].Succeeded, Is.True);
                Assert.That(workflow.HasPendingCleanups, Is.False);
                Assert.That(checkpointExists, Is.False);
            });
        }
    }

    /// <summary>验证同名槽位注销并重新注册后，旧高版本结算在注销后完成不会回填过期记录或阻断新注册低版本槽位的待清理重试。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task MultiSlotWorkflow_ReRegisteredSlot_ShouldRecordAndRetryPendingCleanupDespiteOlderHighVersionSettlement()
    {
        var inner = new InMemoryStorage();
        var gatedStorage = new GatedCheckpointWriteStorage(inner, "profile.json");
        var workflow = CreateThreeSlotWorkflow(gatedStorage);
        await using (workflow.ConfigureAwait(false))
        {
            _ = await workflow.LoadAllAsync().ConfigureAwait(false);

            for (var wave = 1; wave <= 3; wave++)
            {
                _ = await workflow.SaveSlotAsync("checkpoint", new CheckpointDto { Wave = wave }).ConfigureAwait(false);
            }

            gatedStorage.BlockNextWrite();
            var oldSettlementTask = workflow.SettleAsync("profile", new ProfileDto { Rank = 30 }, ["checkpoint"]);
            await gatedStorage.WriteEntered.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

            Assert.That(workflow.UnregisterSlot("checkpoint", disposeIfOwned: true), Is.True);
            workflow.RegisterSlot(
                "checkpoint",
                new GuardedDocumentSlot<CheckpointDto>(
                    gatedStorage,
                    "checkpoint_v2.json",
                    static c => JsonSerializer.Serialize(c),
                    ParseDto<CheckpointDto>));
            _ = await workflow.LoadSlotAsync<CheckpointDto>("checkpoint").ConfigureAwait(false);
            _ = await workflow.SaveSlotAsync("checkpoint", new CheckpointDto { Wave = 100 }).ConfigureAwait(false);

            gatedStorage.ReleaseWrite();
            var oldSettlement = await oldSettlementTask.ConfigureAwait(false);
            Assert.That(oldSettlement.PrimarySaved && oldSettlement.CleanupResults["checkpoint"].Conflict && !workflow.HasPendingCleanups, Is.True);

            gatedStorage.FailDelete = true;
            gatedStorage.FailDeleteKey = "checkpoint_v2.json";
            var newSettlement = await workflow.SettleAsync("tempRun", new MetaDto { Seed = "replacement" }, ["checkpoint"])
                .ConfigureAwait(false);
            Assert.That(newSettlement.PrimarySaved && !newSettlement.CleanupResults["checkpoint"].Succeeded && workflow.HasPendingCleanups, Is.True);

            gatedStorage.FailDelete = false;
            var retry = await workflow.RetryPendingCleanupsAsync().ConfigureAwait(false);
            var replacementExists = await inner.ExistsAsync("checkpoint_v2.json").ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(retry["checkpoint"].Succeeded, Is.True);
                Assert.That(workflow.HasPendingCleanups, Is.False);
                Assert.That(replacementExists, Is.False);
            });
        }
    }

    private static GuardedSaveWorkflow CreateThreeSlotWorkflow(IStorage storage) =>
        new GuardedSaveWorkflow()
            .RegisterSlot("profile", new GuardedDocumentSlot<ProfileDto>(storage, "profile.json", static p => JsonSerializer.Serialize(p), ParseDto<ProfileDto>))
            .RegisterSlot("checkpoint", new GuardedDocumentSlot<CheckpointDto>(storage, "checkpoint.json", static c => JsonSerializer.Serialize(c), ParseDto<CheckpointDto>))
            .RegisterSlot("tempRun", new GuardedDocumentSlot<MetaDto>(storage, "temp_run.json", static m => JsonSerializer.Serialize(m), ParseDto<MetaDto>));

    /// <summary>验证双槽工作流 <see cref="GuardedSaveWorkflow{TProfile,TCheckpoint}" /> 可扩展注册附加命名槽位。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task GenericWorkflow_Should_SupportAuxiliaryRegisteredSlots()
    {
        var storage = new InMemoryStorage();
        using var workflow = CreateWorkflow(storage);
        workflow.RegisterSlot(
            "meta",
            new GuardedDocumentSlot<MetaDto>(
                storage,
                "meta.json",
                static m => JsonSerializer.Serialize(m),
                ParseDto<MetaDto>));

        _ = await workflow.LoadAllAsync().ConfigureAwait(false);
        var metaSlot = workflow.GetSlot<MetaDto>("meta");
        var saved = await workflow.SaveSlotAsync("meta", new MetaDto { Seed = "aux-42" }).ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(saved.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(metaSlot.Value?.Seed, Is.EqualTo("aux-42"));
            Assert.That(workflow.AuxiliarySlotIds, Is.EqualTo((string[])["meta"]));
        });

        var deleted = await workflow.DeleteSlotAsync("meta").ConfigureAwait(false);
        var metaExists = await storage.ExistsAsync("meta.json").ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(deleted.Succeeded, Is.True);
            Assert.That(metaExists, Is.False);
        });
    }

    /// <summary>验证并发自动存档与显式断点保存严格串行化，不产生冲突或状态交错。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task SaveCheckpointAsync_ConcurrentWithAutoSave_ShouldSerializeWithoutConflict()
    {
        var inner = new InMemoryStorage();
        var gatedStorage = new GatedCheckpointWriteStorage(inner, "checkpoint.json");
        using var workflow = CreateWorkflow(gatedStorage);
        _ = await workflow.LoadAllAsync().ConfigureAwait(false);
        _ = await workflow.BeginSessionAsync().ConfigureAwait(false);

        gatedStorage.BlockNextWrite();
        DocumentSaveResult? autoSaveResult = null;
        var autoSaveTask = workflow.EnqueueAutoSave(
            new CheckpointDto { Wave = 1 },
            result => autoSaveResult = result);

        await gatedStorage.WriteEntered.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        var manualSaveTask = workflow.SaveCheckpointAsync(new CheckpointDto { Wave = 2 });
        Assert.That(manualSaveTask.IsCompleted, Is.False);

        gatedStorage.ReleaseWrite();

        var manualResult = await manualSaveTask.ConfigureAwait(false);
        await autoSaveTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(autoSaveResult?.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(manualResult.Status, Is.EqualTo(DocumentSaveStatus.Saved));
            Assert.That(workflow.Checkpoint?.Wave, Is.EqualTo(2));
        });
    }

    /// <summary>验证自动存档回调在内部锁外执行且抛异常时既不吞掉异常，也不跳过后续排队快照与会话切换。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task EnqueueAutoSave_WhenCallbackThrows_ShouldDrainQueuedItemAndRunOutsideLocks()
    {
        var inner = new InMemoryStorage();
        var gatedStorage = new GatedCheckpointWriteStorage(inner, "checkpoint.json");
        using var workflow = CreateWorkflow(gatedStorage);
        _ = await workflow.LoadAllAsync().ConfigureAwait(false);
        _ = await workflow.BeginSessionAsync().ConfigureAwait(false);

        gatedStorage.BlockNextWrite();
        var callbackObserved = new ConcurrentQueue<DocumentSaveStatus>();
        var firstTask = workflow.EnqueueAutoSave(
            new CheckpointDto { Wave = 10 },
            result =>
            {
                callbackObserved.Enqueue(result.Status);
                _ = workflow.HasPendingCheckpointCleanup;
                _ = workflow.PendingAutoSaveTask;
                throw new InvalidOperationException("callback-boom");
            });

        await gatedStorage.WriteEntered.WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);

        var secondTask = workflow.EnqueueAutoSave(
            new CheckpointDto { Wave = 20 },
            result => callbackObserved.Enqueue(result.Status));

        Assert.That(secondTask, Is.SameAs(firstTask));
        gatedStorage.ReleaseWrite();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => firstTask).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(exception?.Message, Is.EqualTo("callback-boom"));
            Assert.That(callbackObserved.ToArray(), Is.EqualTo((DocumentSaveStatus[])[DocumentSaveStatus.Saved, DocumentSaveStatus.Saved]));
            Assert.That(workflow.Checkpoint?.Wave, Is.EqualTo(20));
        });

        var nextGen = await workflow.BeginSessionAsync().ConfigureAwait(false);
        Assert.That(nextGen, Is.GreaterThan(1));
    }

    /// <summary>验证结算清理失败后，并发读取待清理状态与并发重试只执行有效清理并保持状态一致。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task RetryPendingCheckpointCleanupAsync_WhenCalledConcurrently_ShouldSucceedSafely()
    {
        var inner = new InMemoryStorage();
        var gatedStorage = new GatedCheckpointWriteStorage(inner, "checkpoint.json")
        {
            FailDelete = true,
        };
        using var workflow = CreateWorkflow(gatedStorage);
        _ = await workflow.LoadAllAsync().ConfigureAwait(false);
        _ = await workflow.BeginSessionAsync().ConfigureAwait(false);
        _ = await workflow.SaveCheckpointAsync(new CheckpointDto { Wave = 5 }).ConfigureAwait(false);

        var settlement = await workflow.SettleAsync(new ProfileDto { Rank = 9 }, clearCheckpoint: true)
            .ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(settlement.ProfileSaved, Is.True);
            Assert.That(settlement.CheckpointDeleteResult?.Succeeded, Is.False);
            Assert.That(workflow.HasPendingCheckpointCleanup, Is.True);
        });

        gatedStorage.FailDelete = false;
        var results = await Task.WhenAll(
            workflow.RetryPendingCheckpointCleanupAsync(),
            workflow.RetryPendingCheckpointCleanupAsync()).ConfigureAwait(false);

        var checkpointExists = await inner.ExistsAsync("checkpoint.json").ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(results.All(static r => r.Succeeded), Is.True);
            Assert.That(workflow.HasPendingCheckpointCleanup, Is.False);
            Assert.That(checkpointExists, Is.False);
        });
    }

    private static GuardedSaveWorkflow<ProfileDto, CheckpointDto> CreateWorkflow(IStorage storage)
    {
        return new GuardedSaveWorkflow<ProfileDto, CheckpointDto>(
            new GuardedDocumentSlot<ProfileDto>(
                storage,
                "profile.json",
                static p => JsonSerializer.Serialize(p),
                ParseDto<ProfileDto>),
            new GuardedDocumentSlot<CheckpointDto>(
                storage,
                "checkpoint.json",
                static c => JsonSerializer.Serialize(c),
                ParseDto<CheckpointDto>));
    }

    private static DocumentParseResult<T> ParseDto<T>(string raw) where T : class
    {
        var parsed = JsonSerializer.Deserialize<T>(raw);
        return parsed is null
            ? new DocumentParseResult<T>(DocumentLoadStatus.Corrupt, default, "Null payload")
            : new DocumentParseResult<T>(DocumentLoadStatus.Valid, parsed);
    }

    private sealed class ProfileDto
    {
        /// <summary>获取或设置主档案等级。</summary>
        public int Rank
        {
            get; set;
        }
    }

    private sealed class CheckpointDto
    {
        /// <summary>获取或设置局内波次编号。</summary>
        public int Wave
        {
            get; set;
        }
    }

    private sealed class MetaDto
    {
        /// <summary>获取或设置附加元数据种子。</summary>
        public string Seed { get; set; } = string.Empty;
    }

    private sealed class GatedCheckpointWriteStorage(InMemoryStorage inner, string gatedKey) : IStorage
    {
        private TaskCompletionSource _writeEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private TaskCompletionSource _releaseWrite = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _blockNext;

        /// <summary>获取目标键写入进入闸门时的完成任务。</summary>
        public Task WriteEntered => _writeEntered.Task;

        /// <summary>获取或设置是否注入删除失败异常。</summary>
        public bool FailDelete
        {
            get; set;
        }

        /// <summary>获取或设置可选的删除失败目标键；为空时默认针对构造注入的 <c>gatedKey</c>。</summary>
        public string? FailDeleteKey
        {
            get; set;
        }

        /// <summary>获取或设置在阻塞的目标键写入上是否忽略取消令牌（模拟已提交磁盘的操作）。</summary>
        public bool IgnoreCancellationOnGatedWrite
        {
            get; set;
        }

        /// <summary>启用对下一次目标键快照写入的阻塞。</summary>
        public void BlockNextWrite()
        {
            _writeEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _releaseWrite = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Interlocked.Exchange(ref _blockNext, 1);
        }

        /// <summary>释放当前被阻塞的快照写入。</summary>
        public void ReleaseWrite()
        {
            _releaseWrite.TrySetResult();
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
        public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
        {
            var targetDeleteKey = FailDeleteKey ?? gatedKey;
            if (FailDelete && string.Equals(key, targetDeleteKey, StringComparison.Ordinal))
            {
                return Task.FromException(new System.IO.IOException("Injected delete failure."));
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
        public async Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            await WaitIfGatedAsync(key, cancellationToken).ConfigureAwait(false);
            var writeToken = IgnoreCancellationOnGatedWrite && string.Equals(key, gatedKey, StringComparison.Ordinal)
                ? CancellationToken.None
                : cancellationToken;
            await inner.WriteSnapshotAsync(key, snapshot, writeToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            await WaitIfGatedAsync(key, cancellationToken).ConfigureAwait(false);
            var writeToken = IgnoreCancellationOnGatedWrite && string.Equals(key, gatedKey, StringComparison.Ordinal)
                ? CancellationToken.None
                : cancellationToken;
            return await inner.TryCreateSnapshotAsync(key, snapshot, writeToken).ConfigureAwait(false);
        }

        private async Task WaitIfGatedAsync(string key, CancellationToken cancellationToken)
        {
            if (string.Equals(key, gatedKey, StringComparison.Ordinal) &&
                Interlocked.Exchange(ref _blockNext, 0) == 1)
            {
                _writeEntered.TrySetResult();
                var waitToken = IgnoreCancellationOnGatedWrite ? CancellationToken.None : cancellationToken;
                await _releaseWrite.Task.WaitAsync(waitToken).ConfigureAwait(false);
            }
        }
    }
}
