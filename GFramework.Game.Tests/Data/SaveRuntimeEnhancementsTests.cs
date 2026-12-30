// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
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
///     验证 <see cref="VersionedDocumentStore{T}" /> 的 UTF-8 字节管线、一等快照 <see cref="IStorage" /> 支持与
///     <see cref="SaveMigrationGraph" /> 集成，以及 <see cref="GuardedSaveWorkflow{TProfile, TCheckpoint}" />
///     的接口注入、防抖策略与 <see cref="SaveCatalogStore{TEntry, TPayload}.OffloadSerialization" /> 透传。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class SaveRuntimeEnhancementsTests
{
    private sealed record VersionedDoc(int Version, string Name, int Score);

    private sealed record CatalogEntry(string SlotId, string PayloadKey);

    private sealed record CatalogPayload(int Turn, string Label);

    private sealed class SnapshotOnlyStorage : IStorage
    {
        private readonly ConcurrentDictionary<string, StorageSnapshot> _snapshots = new(StringComparer.Ordinal);

        /// <inheritdoc />
        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) =>
            Task.FromResult(_snapshots.ContainsKey(key));

        /// <inheritdoc />
        public Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("Direct storage serializer is not used by explicit delegates.");

        /// <inheritdoc />
        public Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException("Direct storage serializer is not used by explicit delegates.");

        /// <inheritdoc />
        public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
        {
            _snapshots.TryRemove(key, out _);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "", CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>([]);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListFilesAsync(string path = "", CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<string>>([.. _snapshots.Keys]);

        /// <inheritdoc />
        public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        /// <inheritdoc />
        public Task CreateDirectoryAsync(string path, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        /// <inheritdoc />
        public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default)
        {
            if (_snapshots.TryGetValue(key, out var snapshot))
            {
                return Task.FromResult(snapshot);
            }

            throw new FileNotFoundException($"Missing key '{key}'.", key);
        }

        /// <inheritdoc />
        public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            _snapshots[key] = snapshot;
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default) =>
            Task.FromResult(_snapshots.TryAdd(key, snapshot));
    }

    private sealed class FakeGuardedSlot<T> : IGuardedDocumentSlot<T>
        where T : class
    {
        private DocumentLoadResult<T>? _observed;

        public int SaveCallCount
        {
            get;
            private set;
        }

        public bool Disposed
        {
            get;
            private set;
        }

        /// <inheritdoc />
        public DocumentLoadStatus Status => _observed?.Status ?? DocumentLoadStatus.ReadFailed;

        /// <inheritdoc />
        public T? Value => _observed?.Value;

        /// <inheritdoc />
        public DocumentLoadResult<T>? Observed => _observed;

        /// <inheritdoc />
        public Task<DocumentLoadResult<T>> LoadAsync(CancellationToken cancellationToken = default)
        {
            _observed ??= new DocumentLoadResult<T>(DocumentLoadStatus.Missing, default);
            return Task.FromResult(_observed);
        }

        /// <summary>获取按顺序预设的保存结果状态队列。</summary>
        public Queue<DocumentSaveStatus> PlannedStatuses { get; } = new();

        public TaskCompletionSource? PauseCurrentSave
        {
            get;
            set;
        }

        public bool ThrowOnNextSave
        {
            get;
            set;
        }

        /// <summary>获取或设置下一次保存调用返回的默认文档状态。</summary>
        public DocumentSaveStatus NextSaveStatus { get; set; } = DocumentSaveStatus.Saved;

        /// <inheritdoc />
        public async Task<DocumentSaveResult> SaveAsync(
            T data,
            bool confirmRecovery = false,
            CancellationToken cancellationToken = default)
        {
            if (PauseCurrentSave is { } gate)
            {
                PauseCurrentSave = null;
                await gate.Task.ConfigureAwait(false);
            }

            if (ThrowOnNextSave)
            {
                ThrowOnNextSave = false;
                throw new InvalidOperationException("Simulated serializer failure.");
            }

            SaveCallCount++;
            var status = PlannedStatuses.Count > 0 ? PlannedStatuses.Dequeue() : NextSaveStatus;
            if (status != DocumentSaveStatus.Saved)
            {
                return new DocumentSaveResult(status);
            }

            var fp = string.Create(CultureInfo.InvariantCulture, $"fp-{SaveCallCount}");
            _observed = new DocumentLoadResult<T>(DocumentLoadStatus.Valid, data, fp);
            return new DocumentSaveResult(DocumentSaveStatus.Saved, fp);
        }

        /// <inheritdoc />
        public Task<DocumentDeleteResult> DeleteObservedAsync(
            bool confirmRecovery = false,
            CancellationToken cancellationToken = default)
        {
            _observed = new DocumentLoadResult<T>(DocumentLoadStatus.Missing, default);
            return Task.FromResult(new DocumentDeleteResult(Succeeded: true));
        }

        /// <inheritdoc />
        public void Dispose() => Disposed = true;
    }

    /// <summary>验证 UTF-8 ReadOnlyMemory 构造器配合无序列化器的 IStorage 可完成零 UTF-16 往返、BOM 剔除与守卫写入。</summary>
    [Test]
    public async Task VersionedDocumentStore_Utf8AndBackupOnly_Should_RoundTripAndGuardAsync()
    {
        var backup = new SnapshotOnlyStorage();
        using var store = new VersionedDocumentStore<VersionedDoc>(
            backup,
            "profile.json",
            SerializeUtf8,
            ParseUtf8);

        var missing = await store.LoadAsync().ConfigureAwait(false);
        Assert.That(missing.Status, Is.EqualTo(DocumentLoadStatus.Missing));

        var saved = await store.SaveGuardedAsync(new VersionedDoc(3, "Alpha", 42), missing).ConfigureAwait(false);
        Assert.That(saved.Status, Is.EqualTo(DocumentSaveStatus.Saved));

        // 重复使用 Missing 快照尝试创建必须触发冲突。
        var duplicateCreate = await store.SaveGuardedAsync(new VersionedDoc(3, "Beta", 1), missing).ConfigureAwait(false);
        Assert.That(duplicateCreate.Status, Is.EqualTo(DocumentSaveStatus.Conflict));

        // 写入带 UTF-8 BOM 的原始快照验证可正常剔除 BOM 并解析。
        var payload = SerializeUtf8(new VersionedDoc(3, "BomDoc", 99)).ToArray();
        var withBom = new byte[3 + payload.Length];
        withBom[0] = 0xEF;
        withBom[1] = 0xBB;
        withBom[2] = 0xBF;
        Buffer.BlockCopy(payload, 0, withBom, 3, payload.Length);
        await backup.WriteSnapshotAsync("profile.json", new StorageSnapshot(withBom)).ConfigureAwait(false);

        var loaded = await store.LoadAsync().ConfigureAwait(false);
        var deleted = await store.DeleteGuardedAsync(loaded).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(loaded.IsValid, Is.True);
            Assert.That(loaded.Value, Is.EqualTo(new VersionedDoc(3, "BomDoc", 99)));
            Assert.That(deleted.Succeeded, Is.True);
        });
    }

    /// <summary>验证 SaveMigrationGraph 接入 VersionedDocumentStore 与 GuardedDocumentSlot 后可在 UTF-8 路径上执行多跳迁移并保留原盘指纹。</summary>
    [Test]
    public async Task VersionedDocumentStore_WithSaveMigrationGraph_Should_MigrateMultiHopUtf8RoundTripAsync()
    {
        var storage = new InMemoryStorage();
        var graph = CreateV1ToV3MigrationGraph();

        var v1Bytes = Encoding.UTF8.GetBytes("""{"version":1,"title":"LegacyRun"}""");
        var originalSnapshot = new StorageSnapshot(v1Bytes);
        await storage.WriteSnapshotAsync("run.json", originalSnapshot).ConfigureAwait(false);

        var slot = new GuardedDocumentSlot<VersionedDoc>(
            storage,
            "run.json",
            SerializeUtf8,
            ParseUtf8StrictV3,
            migrationGraph: graph);
        await using (slot.ConfigureAwait(false))
        {
            var loaded = await slot.LoadAsync().ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(loaded.IsValid, Is.True);
                Assert.That(loaded.Value, Is.EqualTo(new VersionedDoc(3, "LegacyRun", 500)));
                Assert.That(loaded.Fingerprint, Is.EqualTo(originalSnapshot.Fingerprint));
            });

            // 保留原始磁盘指纹，因此将迁移后文档守卫写回磁盘必须成功。
            var updatedDoc = loaded.Value! with
            {
                Score = 750,
            };
            var writeBack = await slot.SaveAsync(updatedDoc).ConfigureAwait(false);
            var reloaded = await slot.LoadAsync().ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(writeBack.Status, Is.EqualTo(DocumentSaveStatus.Saved));
                Assert.That(reloaded.IsValid, Is.True);
                Assert.That(reloaded.Value, Is.EqualTo(new VersionedDoc(3, "LegacyRun", 750)));
            });
        }
    }

    private static SaveMigrationGraph CreateV1ToV3MigrationGraph()
    {
        return new SaveMigrationGraph(
        [
            new SaveMigrationStep(
                1,
                2,
                "Rename title to name",
                static (block, _) =>
                {
                    var migrated = block.Clone();
                    migrated.Version = 2;
                    migrated.Data["name"] = migrated.Data["title"]?.GetValue<string>() ?? "Unknown";
                    migrated.Data.Remove("title");
                    return Task.FromResult(migrated);
                }),
            new SaveMigrationStep(
                2,
                3,
                "Add default score",
                static (block, _) =>
                {
                    var migrated = block.Clone();
                    migrated.Version = 3;
                    migrated.Data["score"] = 500;
                    return Task.FromResult(migrated);
                }),
        ]);
    }

    /// <summary>验证迁移图缺少可达路径时返回 IncompatibleVersion 并保留原指纹。</summary>
    [Test]
    public async Task VersionedDocumentStore_WithMissingMigrationPath_Should_ReturnIncompatibleVersionAsync()
    {
        var storage = new InMemoryStorage();
        var graph = new SaveMigrationGraph(
        [
            new SaveMigrationStep(
                2,
                3,
                "v2 to v3 only",
                static (block, _) =>
                {
                    var migrated = block.Clone();
                    migrated.Version = 3;
                    return Task.FromResult(migrated);
                }),
        ]);

        var v1Snapshot = new StorageSnapshot(Encoding.UTF8.GetBytes("""{"version":1,"name":"Old","score":1}"""));
        await storage.WriteSnapshotAsync("orphan.json", v1Snapshot).ConfigureAwait(false);

        using var store = VersionedDocumentStore.CreateUtf8<VersionedDoc>(
            storage,
            "orphan.json",
            SerializeUtf8,
            ParseUtf8StrictV3,
            migrationGraph: graph);

        var loaded = await store.LoadAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(loaded.Status, Is.EqualTo(DocumentLoadStatus.IncompatibleVersion));
            Assert.That(loaded.Fingerprint, Is.EqualTo(v1Snapshot.Fingerprint));
        });
    }

    /// <summary>验证 GuardedSaveWorkflow 接受 IGuardedDocumentSlot 接口并正确执行防抖、最大脏龄防饥饿、修订号短路、高优先级直通与门控谓词。</summary>
    [Test]
    public async Task GuardedSaveWorkflow_DebounceRevisionHighPriorityAndPredicate_Should_WorkAsync()
    {
        var profileSlot = new FakeGuardedSlot<VersionedDoc>();
        var checkpointSlot = new FakeGuardedSlot<VersionedDoc>();
        var canSave = true;
        var debounce = new AutoSaveDebounceOptions(IdleSeconds: 2.0, MinIntervalSeconds: 5.0, MaxDirtyAgeSeconds: 8.0);

        using var workflow = new GuardedSaveWorkflow<VersionedDoc, VersionedDoc>(
            profileSlot,
            checkpointSlot,
            debounce,
            canSavePredicate: () => canSave);
        _ = await workflow.LoadAllAsync().ConfigureAwait(false);

        // 1. 标记脏状态后，未满 IdleSeconds 不触发刷盘。
        workflow.MarkAutoSaveDirty(revision: 1);
        Assert.That(workflow.TryStepAutoSave(1.5, () => new VersionedDoc(3, "R1", 1), out _), Is.False);
        Assert.That(checkpointSlot.SaveCallCount, Is.EqualTo(0));

        // 2. 满 IdleSeconds (首次刷盘不受 MinInterval 阻塞) 立即刷盘。
        Assert.That(workflow.TryStepAutoSave(0.6, () => new VersionedDoc(3, "R1", 1), out var task1), Is.True);
        await task1.ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(checkpointSlot.SaveCallCount, Is.EqualTo(1));
            Assert.That(workflow.LastFlushedAutoSaveRevision, Is.EqualTo(1));
            Assert.That(workflow.IsAutoSaveDirty, Is.False);
        });

        // 3. 修订号短路：重复标记相同修订号 1 不会重新标脏或触发写入。
        workflow.MarkAutoSaveDirty(revision: 1);
        Assert.That(workflow.IsAutoSaveDirty, Is.False);
        Assert.That(workflow.TryFlushAutoSaveImmediate(() => new VersionedDoc(3, "R1", 1), out _, revision: 1), Is.False);

        // 4. 最小间隔约束与 MaxDirtyAge 防饥饿：持续每秒修改使 Idle 始终重置，但累计脏龄达 8 秒时强制刷盘。
        for (var step = 0; step < 7; step++)
        {
            workflow.MarkAutoSaveDirty(revision: 10 + step);
            Assert.That(workflow.TryStepAutoSave(1.0, () => new VersionedDoc(3, "Burst", step), out _), Is.False);
        }

        workflow.MarkAutoSaveDirty(revision: 18);
        Assert.That(workflow.TryStepAutoSave(1.0, () => new VersionedDoc(3, "StarvationFlush", 18), out var task2), Is.True);
        await task2.ConfigureAwait(false);
        Assert.That(checkpointSlot.SaveCallCount, Is.EqualTo(2));

        // 5. 高优先级立即刷盘绕过 IdleSeconds 与 MinIntervalSeconds，但仍尊重 CanSavePredicate。
        canSave = false;
        workflow.MarkAutoSaveDirty(revision: 25, highPriority: true);
        Assert.That(workflow.TryStepAutoSave(0.01, () => new VersionedDoc(3, "Blocked", 25), out _), Is.False);
        Assert.That(workflow.IsAutoSaveDirty, Is.True);

        canSave = true;
        Assert.That(workflow.TryStepAutoSave(0.01, () => new VersionedDoc(3, "HighPrio", 25), out var task3), Is.True);
        await task3.ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(checkpointSlot.SaveCallCount, Is.EqualTo(3));
            Assert.That(checkpointSlot.Value?.Name, Is.EqualTo("HighPrio"));
        });
    }

    /// <summary>验证失败的自动存档自动恢复脏态允许同修订重试，且快照回调期间的会话代际切换会拒绝旧会话快照。</summary>
    [Test]
    public async Task GuardedSaveWorkflow_FailedAutoSaveRetryAndStaleSnapshotRejection_Should_WorkAsync()
    {
        var profileSlot = new FakeGuardedSlot<VersionedDoc>();
        var checkpointSlot = new FakeGuardedSlot<VersionedDoc>
        {
            NextSaveStatus = DocumentSaveStatus.WriteFailed,
        };
        var debounce = new AutoSaveDebounceOptions(IdleSeconds: 0.5, MinIntervalSeconds: 0.0, MaxDirtyAgeSeconds: 5.0);

        using var workflow = new GuardedSaveWorkflow<VersionedDoc, VersionedDoc>(profileSlot, checkpointSlot, debounce);
        _ = await workflow.LoadAllAsync().ConfigureAwait(false);

        workflow.MarkAutoSaveDirty(revision: 7);
        Assert.That(workflow.TryStepAutoSave(0.6, () => new VersionedDoc(3, "FailOnce", 7), out var failTask), Is.True);
        await failTask.ConfigureAwait(false);

        // 写盘失败后不应记录 LastFlushedAutoSaveRevision，且脏标记已恢复，允许后续重试成功。
        Assert.Multiple(() =>
        {
            Assert.That(workflow.LastFlushedAutoSaveRevision, Is.Zero);
            Assert.That(workflow.IsAutoSaveDirty, Is.True);
        });

        checkpointSlot.NextSaveStatus = DocumentSaveStatus.Saved;
        Assert.That(workflow.TryStepAutoSave(0.6, () => new VersionedDoc(3, "RetryOk", 7), out var retryTask), Is.True);
        await retryTask.ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(workflow.LastFlushedAutoSaveRevision, Is.EqualTo(7));
            Assert.That(workflow.IsAutoSaveDirty, Is.False);
            Assert.That(checkpointSlot.Value?.Name, Is.EqualTo("RetryOk"));
        });

        // 在 snapshotFactory 执行期间切换会话代际时，旧会话快照必须被拒绝且不会写入新会话。
        var callsBeforeStale = checkpointSlot.SaveCallCount;
        workflow.MarkAutoSaveDirty(revision: 8, highPriority: true);
        var accepted = workflow.TryStepAutoSave(
            0.1,
            () =>
            {
                workflow.BeginSessionAsync().GetAwaiter().GetResult();
                return new VersionedDoc(3, "StaleSession", 8);
            },
            out _);

        Assert.Multiple(() =>
        {
            Assert.That(accepted, Is.False);
            Assert.That(checkpointSlot.SaveCallCount, Is.EqualTo(callsBeforeStale));
        });
    }

    /// <summary>验证旧修订写盘失败时若更新修订已排队并在随后落盘成功，不会将工作流重新标脏或回退已落盘修订号。</summary>
    [Test]
    public async Task GuardedSaveWorkflow_OlderFailureSupersededByNewerSave_Should_NotReDirtyWorkflowAsync()
    {
        var profileSlot = new FakeGuardedSlot<VersionedDoc>();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var checkpointSlot = new FakeGuardedSlot<VersionedDoc>
        {
            PauseCurrentSave = gate,
        };
        checkpointSlot.PlannedStatuses.Enqueue(DocumentSaveStatus.WriteFailed);
        checkpointSlot.PlannedStatuses.Enqueue(DocumentSaveStatus.Saved);

        using var workflow = new GuardedSaveWorkflow<VersionedDoc, VersionedDoc>(profileSlot, checkpointSlot);
        _ = await workflow.LoadAllAsync().ConfigureAwait(false);

        Assert.That(workflow.TryEnqueueAutoSave(new VersionedDoc(3, "Rev1", 1), revision: 1, out var batchTask, highPriority: true), Is.True);
        Assert.That(workflow.TryEnqueueAutoSave(new VersionedDoc(3, "Rev2", 2), revision: 2, out _, highPriority: true), Is.True);

        gate.TrySetResult();
        await batchTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(workflow.IsAutoSaveDirty, Is.False);
            Assert.That(workflow.LastFlushedAutoSaveRevision, Is.EqualTo(2));
            Assert.That(checkpointSlot.Value?.Name, Is.EqualTo("Rev2"));
        });
    }

    /// <summary>验证阻塞期间高并发入队的自动存档全部写盘失败时，最新排队的派发序号始终与全局序号一致并可靠恢复脏态允许重试。</summary>
    [Test]
    public async Task GuardedSaveWorkflow_ConcurrentFailedAutoSaves_Should_PreserveDirtyStateForRetryAsync()
    {
        for (var iteration = 0; iteration < 16; iteration++)
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var checkpointSlot = new FakeGuardedSlot<VersionedDoc>
            {
                PauseCurrentSave = gate,
                NextSaveStatus = DocumentSaveStatus.WriteFailed,
            };

            using var workflow = new GuardedSaveWorkflow<VersionedDoc, VersionedDoc>(new FakeGuardedSlot<VersionedDoc>(), checkpointSlot);
            _ = await workflow.LoadAllAsync().ConfigureAwait(false);
            Assert.That(workflow.TryEnqueueAutoSave(new VersionedDoc(3, "Blocked", 1), revision: 1, out var batchTask, highPriority: true), Is.True);

            using var startSignal = new ManualResetEventSlim(initialState: false);
            var racers = new Task[12];
            for (var i = 0; i < racers.Length; i++)
            {
                var rev = i + 2;
                racers[i] = Task.Run(() =>
                {
                    startSignal.Wait();
                    var name = string.Create(CultureInfo.InvariantCulture, $"Race-{rev}");
                    workflow.TryEnqueueAutoSave(new VersionedDoc(3, name, rev), revision: rev, out _, highPriority: true);
                });
            }

            startSignal.Set();
            await Task.WhenAll(racers).ConfigureAwait(false);
            gate.TrySetResult();
            await batchTask.ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(workflow.IsAutoSaveDirty, Is.True);
                Assert.That(workflow.LastFlushedAutoSaveRevision, Is.Zero);
            });

            checkpointSlot.NextSaveStatus = DocumentSaveStatus.Saved;
            Assert.That(workflow.TryFlushAutoSaveImmediate(() => new VersionedDoc(3, "Recovered", 99), out var retryTask), Is.True);
            await retryTask.ConfigureAwait(false);
            Assert.Multiple(() =>
            {
                Assert.That(workflow.IsAutoSaveDirty, Is.False);
                Assert.That(workflow.LastFlushedAutoSaveRevision, Is.InRange(2, 13));
            });
        }
    }

    /// <summary>验证 SaveCatalogStore.OffloadSerialization 将后台序列化配置透传至目录与槽位载荷写入。</summary>
    [Test]
    public async Task SaveCatalogStore_OffloadSerialization_Should_PassThroughToCatalogAndPayloadAsync()
    {
        var storage = new InMemoryStorage();
        var catalogSerializeThreads = new ConcurrentBag<int>();
        var payloadSerializeThreads = new ConcurrentBag<int>();

        using var store = new SaveCatalogStore<CatalogEntry, CatalogPayload>(
            storage,
            "catalog.json",
            entries =>
            {
                catalogSerializeThreads.Add(Environment.CurrentManagedThreadId);
                return JsonSerializer.Serialize(entries);
            },
            raw => DocumentParseResult.Valid(JsonSerializer.Deserialize<List<CatalogEntry>>(raw) ?? []),
            e => e.SlotId,
            e => e.PayloadKey,
            payload =>
            {
                payloadSerializeThreads.Add(Environment.CurrentManagedThreadId);
                return JsonSerializer.Serialize(payload);
            },
            raw => DocumentParseResult.Valid(JsonSerializer.Deserialize<CatalogPayload>(raw)!))
        {
            OffloadSerialization = true,
        };

        var saved = await store.SaveSlotAsync(new CatalogEntry("slot-1", "slots/slot-1.json"), new CatalogPayload(7, "Camp"))
            .ConfigureAwait(false);
        var loaded = await store.LoadSlotAsync("slot-1").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(store.OffloadSerialization, Is.True);
            Assert.That(saved, Is.True);
            Assert.That(loaded.Status, Is.EqualTo(SaveCatalogSlotStatus.Valid));
            Assert.That(loaded.Payload, Is.EqualTo(new CatalogPayload(7, "Camp")));
            Assert.That(catalogSerializeThreads, Is.Not.Empty);
            Assert.That(payloadSerializeThreads, Is.Not.Empty);
        });
    }

    /// <summary>验证 GuardedSaveWorkflow 直接通过 ProfileSlot 与 CheckpointSlot 暴露抽象接口槽。</summary>
    [Test]
    public void GuardedSaveWorkflow_SlotProperties_Should_ExposeInterfaceSlotsDirectly()
    {
        var storage = new InMemoryStorage();
        using var concreteProfile = new GuardedDocumentSlot<VersionedDoc>(storage, "p.json", SerializeUtf8, ParseUtf8);
        using var concreteCheckpoint = new GuardedDocumentSlot<VersionedDoc>(storage, "c.json", SerializeUtf8, ParseUtf8);
        using var concreteWorkflow = new GuardedSaveWorkflow<VersionedDoc, VersionedDoc>(
            concreteProfile,
            concreteCheckpoint,
            ownsSlots: false);

        IGuardedDocumentSlot<VersionedDoc> profileSlot = concreteWorkflow.ProfileSlot;
        IGuardedDocumentSlot<VersionedDoc> checkpointSlot = concreteWorkflow.CheckpointSlot;
        Assert.Multiple(() =>
        {
            Assert.That(profileSlot, Is.SameAs(concreteProfile));
            Assert.That(checkpointSlot, Is.SameAs(concreteCheckpoint));
        });

        var customProfile = new FakeGuardedSlot<VersionedDoc>();
        var customCheckpoint = new FakeGuardedSlot<VersionedDoc>();
        using var customWorkflow = new GuardedSaveWorkflow<VersionedDoc, VersionedDoc>(customProfile, customCheckpoint);
        Assert.Multiple(() =>
        {
            Assert.That(customWorkflow.ProfileSlot, Is.SameAs(customProfile));
            Assert.That(customWorkflow.CheckpointSlot, Is.SameAs(customCheckpoint));
        });
    }

    /// <summary>验证自动递增修订号不与显式修订碰撞、旧修订短路不清除新修订脏标记以及保存抛出异常后正确恢复脏态。</summary>
    [Test]
    public async Task GuardedSaveWorkflow_AutoRevisionFloorStaleFlushAndExceptionRecovery_Should_WorkAsync()
    {
        var checkpointSlot = new FakeGuardedSlot<VersionedDoc>();
        using var workflow = new GuardedSaveWorkflow<VersionedDoc, VersionedDoc>(new FakeGuardedSlot<VersionedDoc>(), checkpointSlot);
        _ = await workflow.LoadAllAsync().ConfigureAwait(false);

        // 显式修订 1 落盘后，无参 MarkAutoSaveDirty() 必须生成 > 1 的新修订，不与 1 碰撞。
        Assert.That(workflow.TryEnqueueAutoSave(new VersionedDoc(3, "Explicit1", 1), revision: 1, out var firstTask, highPriority: true), Is.True);
        await firstTask.ConfigureAwait(false);
        workflow.MarkAutoSaveDirty();
        Assert.That(workflow.IsAutoSaveDirty, Is.True);

        // 对旧修订 1 调用立即刷盘短路，不得清除更高修订的脏标记。
        Assert.That(workflow.TryFlushAutoSaveImmediate(() => new VersionedDoc(3, "Stale1", 1), out _, revision: 1), Is.False);
        Assert.That(workflow.IsAutoSaveDirty, Is.True);

        // 保存抛出异常时仍向调用方传播异常，同时恢复脏态并清除在途占位以便后续重试成功。
        checkpointSlot.ThrowOnNextSave = true;
        Assert.That(workflow.TryFlushAutoSaveImmediate(() => new VersionedDoc(3, "Throws", 2), out var throwTask), Is.True);
        _ = await Assert.ThrowsAsync<InvalidOperationException>(() => throwTask).ConfigureAwait(false);
        Assert.That(workflow.IsAutoSaveDirty, Is.True);

        Assert.That(workflow.TryFlushAutoSaveImmediate(() => new VersionedDoc(3, "Recovered", 2), out var retryTask), Is.True);
        await retryTask.ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(workflow.IsAutoSaveDirty, Is.False);
            Assert.That(workflow.LastFlushedAutoSaveRevision, Is.GreaterThan(1));
            Assert.That(checkpointSlot.Value?.Name, Is.EqualTo("Recovered"));
        });
    }

    /// <summary>验证慢速旧修订快照在更新修订已进入在途状态后返回时会被拒绝，不会覆盖新修订或令已落盘修订号回退。</summary>
    [Test]
    public async Task GuardedSaveWorkflow_SlowOlderSnapshotFactory_Should_NotOverwriteNewerInFlightRevisionAsync()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var checkpointSlot = new FakeGuardedSlot<VersionedDoc>
        {
            PauseCurrentSave = gate,
        };
        using var workflow = new GuardedSaveWorkflow<VersionedDoc, VersionedDoc>(new FakeGuardedSlot<VersionedDoc>(), checkpointSlot);
        _ = await workflow.LoadAllAsync().ConfigureAwait(false);

        workflow.MarkAutoSaveDirty(revision: 1, highPriority: true);
        Task newerTask = Task.CompletedTask;
        var olderAccepted = workflow.TryStepAutoSave(
            0.1,
            () =>
            {
                // 在旧修订 1 构造快照期间，新修订 2 已先入队并在途（尚未落盘完成）。
                Assert.That(
                    workflow.TryEnqueueAutoSave(new VersionedDoc(3, "Rev2", 2), revision: 2, out newerTask, highPriority: true),
                    Is.True);
                return new VersionedDoc(3, "StaleRev1", 1);
            },
            out _);

        gate.TrySetResult();
        await newerTask.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(olderAccepted, Is.False);
            Assert.That(workflow.LastFlushedAutoSaveRevision, Is.EqualTo(2));
            Assert.That(checkpointSlot.Value?.Name, Is.EqualTo("Rev2"));
            Assert.That(checkpointSlot.SaveCallCount, Is.EqualTo(1));
        });
    }

    /// <summary>验证有损迁移默认受阻于 IncompatibleVersion 需显式启用，且带注释与尾随逗号的旧版 JSON 可正常迁移。</summary>
    [Test]
    public async Task VersionedDocumentStore_LossyMigrationAndRelaxedJson_Should_RespectPolicyAsync()
    {
        var storage = new InMemoryStorage();
        var lossyGraph = new SaveMigrationGraph(
        [
            new SaveMigrationStep(
                1,
                3,
                "Drop legacy fields",
                static (block, _) =>
                {
                    var migrated = block.Clone();
                    migrated.Version = 3;
                    migrated.Data["score"] = 10;
                    return Task.FromResult(migrated);
                },
                isLossy: true),
        ]);

        var relaxedV1 = new StorageSnapshot(Encoding.UTF8.GetBytes("""{"version":1,"name":"Relaxed",/*c*/}"""));
        await storage.WriteSnapshotAsync("lossy.json", relaxedV1).ConfigureAwait(false);

        var guardedSlot = new GuardedDocumentSlot<VersionedDoc>(
            storage,
            "lossy.json",
            SerializeUtf8,
            ParseUtf8StrictV3,
            migrationGraph: lossyGraph);
        await using (guardedSlot.ConfigureAwait(false))
        {
            var blocked = await guardedSlot.LoadAsync().ConfigureAwait(false);
            guardedSlot.AllowLossyAutoMigration = true;
            var allowed = await guardedSlot.LoadAsync().ConfigureAwait(false);

            Assert.Multiple(() =>
            {
                Assert.That(blocked.Status, Is.EqualTo(DocumentLoadStatus.IncompatibleVersion));
                Assert.That(blocked.Fingerprint, Is.EqualTo(relaxedV1.Fingerprint));
                Assert.That(allowed.IsValid, Is.True);
                Assert.That(allowed.Value, Is.EqualTo(new VersionedDoc(3, "Relaxed", 10)));
            });
        }
    }

    private static ReadOnlyMemory<byte> SerializeUtf8(VersionedDoc doc)
    {
        var json = string.Create(CultureInfo.InvariantCulture, $$"""{"version":{{doc.Version}},"name":"{{doc.Name}}","score":{{doc.Score}}}""");
        return Encoding.UTF8.GetBytes(json);
    }

    private static DocumentParseResult<VersionedDoc> ParseUtf8(ReadOnlyMemory<byte> bytes)
    {
        using var doc = JsonDocument.Parse(bytes);
        var root = doc.RootElement;
        var version = root.GetProperty("version").GetInt32();
        var name = root.GetProperty("name").GetString() ?? string.Empty;
        var score = root.GetProperty("score").GetInt32();
        return DocumentParseResult.Valid(new VersionedDoc(version, name, score));
    }

    private static DocumentParseResult<VersionedDoc> ParseUtf8StrictV3(ReadOnlyMemory<byte> bytes)
    {
        var parsed = ParseUtf8(bytes);
        return parsed.Value is { Version: 3 }
            ? parsed
            : DocumentParseResult.IncompatibleVersion<VersionedDoc>("Requires schema v3.");
    }
}
