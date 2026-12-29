// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;
using GFramework.Game.Serializer;
using GFramework.Game.Setting;
using GFramework.Game.Storage;

namespace GFramework.Game.Tests.Setting;

/// <summary>
///     验证 <see cref="SettingsModel{TRepository}" /> 的合并写盘（<see cref="SettingsModel{TRepository}.RequestSaveAsync" />）、
///     冲刷（<see cref="SettingsModel{TRepository}.FlushAsync" />）以及 <see cref="InputBindingsSettings" /> 完整持久化往返行为。
/// </summary>
[TestFixture]
[Category("Integration")]
public sealed class SettingsModelCoalescingTests
{
    /// <summary>
    ///     验证首轮写入阻塞期间的多次高频 <see cref="SettingsModel{TRepository}.RequestSaveAsync" /> 会合并为至多一次后续写入，且保留最新值。
    /// </summary>
    [Test]
    public async Task RequestSaveAsync_WhenBurstMutationsOccurDuringActiveWrite_Should_CoalesceToFinalWrite()
    {
        var repository = new GatedSettingsRepository();
        var model = new SettingsModel<GatedSettingsRepository>(new DefaultSettingsLocationProvider(), repository);
        var audio = model.GetData<AudioSettings>();
        audio.MasterVolume = 0.1f;

        var firstSaveTask = model.RequestSaveAsync();
        await repository.WaitForFirstWriteStartedAsync().ConfigureAwait(false);

        var burstTasks = new List<Task>();
        for (var i = 1; i <= 10; i++)
        {
            audio.MasterVolume = i / 10f;
            burstTasks.Add(model.RequestSaveAsync());
        }

        repository.ReleaseFirstWrite();
        await Task.WhenAll(burstTasks.Append(firstSaveTask)).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(repository.WriteCount, Is.EqualTo(2));
            Assert.That(repository.SavedMasterVolumes, Is.EqualTo((float[])[0.1f, 1.0f]));
        });
    }

    /// <summary>
    ///     验证 <see cref="SettingsModel{TRepository}.FlushAsync" /> 在干净状态下立即完成，并在上次写入失败后重试未落盘的修订。
    /// </summary>
    [Test]
    public async Task FlushAsync_WhenClean_IsNoOp_And_AfterFailure_RetriesPendingRevision()
    {
        var repository = new FlakySettingsRepository { FailNextWrite = true };
        var model = new SettingsModel<FlakySettingsRepository>(new DefaultSettingsLocationProvider(), repository);
        var system = new SettingsSystem(model);
        var audio = model.GetData<AudioSettings>();

        // Clean flush must not invoke repository writes.
        await system.FlushAsync().ConfigureAwait(false);
        Assert.That(repository.WriteCount, Is.Zero);

        audio.MasterVolume = 0.42f;
        var writeFailure = await Assert.ThrowsAsync<InvalidOperationException>(() => system.RequestSaveAsync())
            .ConfigureAwait(false);
        Assert.That(writeFailure, Is.Not.Null);
        Assert.That(repository.WriteCount, Is.EqualTo(1));

        // Subsequent flush retries the dirty revision and persists it cleanly.
        repository.FailNextWrite = false;
        await system.FlushAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(repository.WriteCount, Is.EqualTo(2));
            Assert.That(repository.LastSavedMasterVolume, Is.EqualTo(0.42f));
        });
    }

    /// <summary>
    ///     验证预取消的 <see cref="CancellationToken" /> 会立即拒绝 <see cref="SettingsModel{TRepository}.RequestSaveAsync" /> 与
    ///     <see cref="SettingsModel{TRepository}.FlushAsync" /> 且不发起写入；取消进行中等待仅取消调用方等待，不中止已受理的写盘。
    /// </summary>
    [Test]
    public async Task RequestSaveAsync_And_FlushAsync_Cancellation_Should_CancelOnlyWaiterWithoutAbortingAcceptedWrite()
    {
        var repository = new GatedSettingsRepository();
        var model = new SettingsModel<GatedSettingsRepository>(new DefaultSettingsLocationProvider(), repository);
        var audio = model.GetData<AudioSettings>();
        audio.MasterVolume = 0.75f;

        using var preCanceled = new CancellationTokenSource();
        await preCanceled.CancelAsync().ConfigureAwait(false);
        Assert.Throws<OperationCanceledException>(() => model.RequestSaveAsync(preCanceled.Token).GetAwaiter().GetResult());
        Assert.Throws<OperationCanceledException>(() => model.FlushAsync(preCanceled.Token).GetAwaiter().GetResult());
        Assert.That(repository.WriteCount, Is.Zero);

        using var waiterCts = new CancellationTokenSource();
        var waitTask = model.RequestSaveAsync(waiterCts.Token);
        await repository.WaitForFirstWriteStartedAsync().ConfigureAwait(false);

        using var flushCts = new CancellationTokenSource();
        var flushWaitTask = model.FlushAsync(flushCts.Token);

        await waiterCts.CancelAsync().ConfigureAwait(false);
        await flushCts.CancelAsync().ConfigureAwait(false);

        var requestCanceled = await Assert.ThrowsAsync<TaskCanceledException>(() => waitTask).ConfigureAwait(false);
        var flushCanceled = await Assert.ThrowsAsync<TaskCanceledException>(() => flushWaitTask).ConfigureAwait(false);

        // Release the gated write and verify the accepted write still completes and persists cleanly.
        repository.ReleaseFirstWrite();
        await model.FlushAsync(CancellationToken.None).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(requestCanceled, Is.Not.Null);
            Assert.That(flushCanceled, Is.Not.Null);
            Assert.That(repository.WriteCount, Is.EqualTo(1));
            Assert.That(repository.SavedMasterVolumes, Is.EqualTo((float[])[0.75f]));
        });
    }

    /// <summary>
    ///     验证 <see cref="InputBindingsSettings" /> 经由 <see cref="UnifiedSettingsDataRepository" />、
    ///     <see cref="InMemoryStorage" /> 与 <see cref="DefaultSettingsLocationProvider" /> 完整往返且克隆隔离。
    /// </summary>
    [Test]
    public async Task InputBindingsSettings_Should_RoundTripThroughUnifiedRepositoryAndCloneDetached()
    {
        var serializer = GameTestsJsonContext.CreateSerializer();
        var storage = new InMemoryStorage(serializer);
        var locationProvider = new DefaultSettingsLocationProvider();
        var repository = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            new DataRepositoryOptions { BasePath = string.Empty, AutoBackup = false, EnableEvents = false },
            "user://settings.json");

        var model = new SettingsModel<UnifiedSettingsDataRepository>(locationProvider, repository);
        var bindings = model.GetData<InputBindingsSettings>();
        bindings.Overrides["pause"] = new InputBindingDescriptor(
            InputDeviceKind.KeyboardMouse,
            InputBindingKind.Key,
            "key:80",
            "P");

        var clone = (InputBindingsSettings)bindings.Clone();
        bindings.Overrides["pause"] = new InputBindingDescriptor(
            InputDeviceKind.KeyboardMouse,
            InputBindingKind.Key,
            "key:32",
            "Space");
        Assert.That(clone.Overrides["pause"].Code, Is.EqualTo("key:80"));

        await model.RequestSaveAsync().ConfigureAwait(false);
        await model.FlushAsync().ConfigureAwait(false);

        var reloadedRepository = new UnifiedSettingsDataRepository(
            storage,
            serializer,
            new DataRepositoryOptions { BasePath = string.Empty, AutoBackup = false, EnableEvents = false },
            "user://settings.json");
        var reloadedModel = new SettingsModel<UnifiedSettingsDataRepository>(locationProvider, reloadedRepository);
        var reloadedBindings = reloadedModel.GetData<InputBindingsSettings>();
        await reloadedModel.InitializeAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(reloadedBindings.Overrides.ContainsKey("pause"), Is.True);
            Assert.That(reloadedBindings.Overrides["pause"].Code, Is.EqualTo("key:32"));
            Assert.That(reloadedBindings.Overrides["pause"].DisplayName, Is.EqualTo("Space"));
        });
    }

    /// <summary>
    ///     验证直接调用 <see cref="SettingsModel{TRepository}.SaveAllAsync" /> 与并发
    ///     <see cref="SettingsModel{TRepository}.RequestSaveAsync" /> 在“快照捕获 -> 仓储落盘”全区间严格串行，
    ///     不会出现并发重叠写入或旧快照覆盖新状态。
    /// </summary>
    [Test]
    public async Task SaveAllAsync_And_RequestSaveAsync_Should_SerializeCaptureAndPersistenceWithoutOverlap()
    {
        var repository = new GatedSettingsRepository();
        var model = new SettingsModel<GatedSettingsRepository>(new DefaultSettingsLocationProvider(), repository);
        var audio = model.GetData<AudioSettings>();
        audio.MasterVolume = 0.25f;

        var directSaveTask = model.SaveAllAsync();
        await repository.WaitForFirstWriteStartedAsync().ConfigureAwait(false);

        audio.MasterVolume = 0.9f;
        var coalescedSaveTask = model.RequestSaveAsync();

        // Give the coalesced loop a chance to contend on the execution gate while the direct save is still blocked.
        await Task.Delay(25).ConfigureAwait(false);
        Assert.That(repository.MaxConcurrentWrites, Is.EqualTo(1));
        Assert.That(repository.WriteCount, Is.EqualTo(1));

        repository.ReleaseFirstWrite();
        await Task.WhenAll(directSaveTask, coalescedSaveTask).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(repository.MaxConcurrentWrites, Is.EqualTo(1));
            Assert.That(repository.WriteCount, Is.EqualTo(2));
            Assert.That(repository.SavedMasterVolumes, Is.EqualTo((float[])[0.25f, 0.9f]));
        });
    }

    /// <summary>
    ///     验证在仓储保存回调内同步重入 <see cref="SettingsModel{TRepository}.SaveAllAsync" /> 会立即抛出
    ///     <see cref="InvalidOperationException" /> 而不会死锁保存门控，同时允许通过
    ///     <see cref="SettingsModel{TRepository}.RequestSaveAsync" /> 预约一次安全的后续合并写盘。
    /// </summary>
    [Test]
    public async Task SaveAllAsync_WhenReenteredFromRepositoryCallback_Should_RejectSyncReentrancyAndAllowCoalescedFollowUp()
    {
        var callbackCount = 0;
        Task? followUpTask = null;
        InvalidOperationException? reentrantError = null;
        SettingsModel<CallbackSettingsRepository>? model = null;
        var repository = new CallbackSettingsRepository(volume =>
        {
            callbackCount++;
            if (callbackCount != 1)
            {
                return;
            }

            reentrantError = Assert.Throws<InvalidOperationException>(() =>
                model!.SaveAllAsync().GetAwaiter().GetResult());

            model!.GetData<AudioSettings>().MasterVolume = 0.88f;
            followUpTask = model.RequestSaveAsync();
        });

        model = new SettingsModel<CallbackSettingsRepository>(new DefaultSettingsLocationProvider(), repository);
        model.GetData<AudioSettings>().MasterVolume = 0.33f;

        await model.SaveAllAsync().ConfigureAwait(false);
        Assert.That(followUpTask, Is.Not.Null);
        await followUpTask!.ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(reentrantError, Is.Not.Null);
            Assert.That(repository.SavedMasterVolumes, Is.EqualTo((float[])[0.33f, 0.88f]));
        });
    }

    private sealed class CallbackSettingsRepository(Action<float> onSaved) : ISettingsDataRepository
    {
        private readonly List<float> _savedMasterVolumes = [];

        /// <summary>获取测试仓储已记录的主音量快照序列。</summary>
        public List<float> SavedMasterVolumes => _savedMasterVolumes;

        /// <inheritdoc />
        public Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken = default)
            where T : class, IData, new() => Task.FromResult(new T());

        /// <inheritdoc />
        public Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken = default)
            where T : class, IData => Task.CompletedTask;

        /// <inheritdoc />
        public Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        /// <inheritdoc />
        public Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        /// <inheritdoc />
        public Task SaveAllAsync(
            IEnumerable<(IDataLocation location, IData data)> dataList,
            CancellationToken cancellationToken = default)
        {
            var audio = dataList.Select(static item => item.data).OfType<AudioSettings>().Single();
            _savedMasterVolumes.Add(audio.MasterVolume);
            onSaved(audio.MasterVolume);
            return Task.CompletedTask;
        }

        public Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IDictionary<string, IData>>(new Dictionary<string, IData>(StringComparer.Ordinal));

        /// <inheritdoc />
        public void RegisterDataType(IDataLocation location, Type type)
        {
        }
    }

    private sealed class GatedSettingsRepository : ISettingsDataRepository
    {
        private readonly TaskCompletionSource _firstWriteStarted =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _releaseFirstWrite =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly List<float> _savedMasterVolumes = [];
        private int _writeCount;
        private int _activeWrites;
        private int _maxConcurrentWrites;

        /// <summary>获取仓储累计写入次数。</summary>
        public int WriteCount => Volatile.Read(ref _writeCount);

        /// <summary>获取仓储观测到的最大并发写入数。</summary>
        public int MaxConcurrentWrites => Volatile.Read(ref _maxConcurrentWrites);

        /// <summary>获取测试仓储已记录的主音量快照序列。</summary>
        public IReadOnlyList<float> SavedMasterVolumes => _savedMasterVolumes;

        /// <summary>等待首次写入进入测试闸门。</summary>
        public Task WaitForFirstWriteStartedAsync() => _firstWriteStarted.Task;

        /// <summary>放行被闸门阻塞的首次写入。</summary>
        public void ReleaseFirstWrite() => _releaseFirstWrite.TrySetResult();

        /// <inheritdoc />
        public Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken = default)
            where T : class, IData, new() => Task.FromResult(new T());

        /// <inheritdoc />
        public Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken = default)
            where T : class, IData => Task.CompletedTask;

        /// <inheritdoc />
        public Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        /// <inheritdoc />
        public Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        /// <inheritdoc />
        public async Task SaveAllAsync(
            IEnumerable<(IDataLocation location, IData data)> dataList,
            CancellationToken cancellationToken = default)
        {
            var active = Interlocked.Increment(ref _activeWrites);
            UpdateMaxConcurrentWrites(active);
            try
            {
                var count = Interlocked.Increment(ref _writeCount);
                var audio = dataList.Select(static item => item.data).OfType<AudioSettings>().Single();
                lock (_savedMasterVolumes)
                {
                    _savedMasterVolumes.Add(audio.MasterVolume);
                }

                if (count == 1)
                {
                    _firstWriteStarted.TrySetResult();
                    await _releaseFirstWrite.Task.ConfigureAwait(false);
                }
            }
            finally
            {
                Interlocked.Decrement(ref _activeWrites);
            }
        }

        private void UpdateMaxConcurrentWrites(int observed)
        {
            while (true)
            {
                var current = Volatile.Read(ref _maxConcurrentWrites);
                if (observed <= current)
                {
                    return;
                }

                if (Interlocked.CompareExchange(ref _maxConcurrentWrites, observed, current) == current)
                {
                    return;
                }
            }
        }

        public Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IDictionary<string, IData>>(new Dictionary<string, IData>(StringComparer.Ordinal));

        /// <inheritdoc />
        public void RegisterDataType(IDataLocation location, Type type)
        {
        }
    }

    private sealed class FlakySettingsRepository : ISettingsDataRepository
    {
        public bool FailNextWrite
        {
            get;
            set;
        }

        public int WriteCount
        {
            get;
            private set;
        }

        public float LastSavedMasterVolume
        {
            get;
            private set;
        }

        /// <inheritdoc />
        public Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken = default)
            where T : class, IData, new() => Task.FromResult(new T());

        /// <inheritdoc />
        public Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken = default)
            where T : class, IData => Task.CompletedTask;

        /// <inheritdoc />
        public Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        /// <inheritdoc />
        public Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        /// <inheritdoc />
        public Task SaveAllAsync(
            IEnumerable<(IDataLocation location, IData data)> dataList,
            CancellationToken cancellationToken = default)
        {
            WriteCount++;
            if (FailNextWrite)
            {
                throw new InvalidOperationException("Simulated disk write failure.");
            }

            var audio = dataList.Select(static item => item.data).OfType<AudioSettings>().Single();
            LastSavedMasterVolume = audio.MasterVolume;
            return Task.CompletedTask;
        }

        public Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IDictionary<string, IData>>(new Dictionary<string, IData>(StringComparer.Ordinal));

        /// <inheritdoc />
        public void RegisterDataType(IDataLocation location, Type type)
        {
        }
    }
}
