// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Storage;
using GFramework.Game.Data;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="GuardedSaveWorkflow{TProfile,TCheckpoint}" /> 对主档案与局内断点双槽的加载、
///     指纹守卫写入、恢复确认与安全清理行为，以及 <see cref="SaveRepository{TSaveData}" /> 支持纯 POCO DTO。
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

    /// <summary>验证 <see cref="SaveRepository{TSaveData}" /> 不再强制要求 DTO 实现 <see cref="IData" />。</summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task SaveRepository_Should_PersistPlainPocoWithoutIDataConstraint()
    {
        var storage = new InMemoryStorage();
        var repository = new SaveRepository<PlainPocoSave>(
            storage,
            new SaveConfiguration { SaveRoot = "saves", SaveFileName = "save" },
            new SaveRepositoryOptions<PlainPocoSave>
            {
                GameId = "poco-demo",
                CurrentVersion = 1,
            });

        await repository.SaveAsync(0, new PlainPocoSave { Score = 42, Label = "v3" }).ConfigureAwait(false);
        var loaded = await repository.LoadAsync(0).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(loaded.Score, Is.EqualTo(42));
            Assert.That(loaded.Label, Is.EqualTo("v3"));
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

        Assert.Multiple(() =>
        {
            Assert.That(results.All(static r => r.Succeeded), Is.True);
            Assert.That(workflow.HasPendingCheckpointCleanup, Is.False);
            Assert.That(inner.Exists("checkpoint.json"), Is.False);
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

    private sealed class PlainPocoSave
    {
        /// <summary>获取或设置存档分数。</summary>
        public int Score
        {
            get; set;
        }

        /// <summary>获取或设置存档标签。</summary>
        public string Label { get; set; } = string.Empty;
    }

    private sealed class GatedCheckpointWriteStorage(InMemoryStorage inner, string gatedKey)
        : IStorage, IStorageBackup, IExclusiveSnapshotStorage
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
        public bool Exists(string key) => inner.Exists(key);

        /// <inheritdoc />
        public Task<bool> ExistsAsync(string key) => inner.ExistsAsync(key);

        /// <inheritdoc />
        public T Read<T>(string key) => inner.Read<T>(key);

        /// <inheritdoc />
        public T Read<T>(string key, T defaultValue) => inner.Read(key, defaultValue);

        /// <inheritdoc />
        public Task<T> ReadAsync<T>(string key) => inner.ReadAsync<T>(key);

        /// <inheritdoc />
        public void Write<T>(string key, T value) => inner.Write(key, value);

        /// <inheritdoc />
        public Task WriteAsync<T>(string key, T value) => inner.WriteAsync(key, value);

        /// <inheritdoc />
        public void Delete(string key) => inner.Delete(key);

        /// <inheritdoc />
        public Task DeleteAsync(string key)
        {
            if (FailDelete && string.Equals(key, gatedKey, StringComparison.Ordinal))
            {
                return Task.FromException(new System.IO.IOException("Injected delete failure."));
            }

            return inner.DeleteAsync(key);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "") => inner.ListDirectoriesAsync(path);

        /// <inheritdoc />
        public Task<IReadOnlyList<string>> ListFilesAsync(string path = "") => inner.ListFilesAsync(path);

        /// <inheritdoc />
        public Task<bool> DirectoryExistsAsync(string path) => inner.DirectoryExistsAsync(path);

        /// <inheritdoc />
        public Task CreateDirectoryAsync(string path) => inner.CreateDirectoryAsync(path);

        /// <inheritdoc />
        public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default) =>
            inner.ReadSnapshotAsync(key, cancellationToken);

        /// <inheritdoc />
        public T DeserializeSnapshot<T>(StorageSnapshot snapshot) => inner.DeserializeSnapshot<T>(snapshot);

        /// <inheritdoc />
        public async Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            await WaitIfGatedAsync(key, cancellationToken).ConfigureAwait(false);
            await inner.WriteSnapshotAsync(key, snapshot, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
        {
            await WaitIfGatedAsync(key, cancellationToken).ConfigureAwait(false);
            return await inner.TryCreateSnapshotAsync(key, snapshot, cancellationToken).ConfigureAwait(false);
        }

        private async Task WaitIfGatedAsync(string key, CancellationToken cancellationToken)
        {
            if (string.Equals(key, gatedKey, StringComparison.Ordinal) &&
                Interlocked.Exchange(ref _blockNext, 0) == 1)
            {
                _writeEntered.TrySetResult();
                await _releaseWrite.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
