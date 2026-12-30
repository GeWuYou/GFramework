// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Concurrent;
using GFramework.Core.Events;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Runtime;
using GFramework.Game.Setting.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Game.Setting;

/// <summary>
///     设置模型：
///     - 管理 Settings Data 的生命周期（加载、合并写盘、冲刷、停止、放弃挂起变更与异步释放）
///     - 注册并维护 Settings Applicator（由 <see cref="SettingsSystem" /> 统一编排应用）
/// </summary>
/// <typeparam name="TRepository">底层设置数据仓库类型。</typeparam>
/// <param name="locationProvider">设置位置解析器。</param>
/// <param name="repository">设置数据持久化仓库。</param>
/// <param name="logger">可选日志记录器。</param>
/// <param name="publishEvent">可选的观察事件回调。</param>
/// <param name="dispatcher">宿主主线程调度器，用于在保存前安全捕获设置快照。</param>
/// <param name="ownedResource">可选的独占资源；在 <see cref="DisposeAsync" /> 成功停止并落盘后自动释放。</param>
public partial class SettingsModel<TRepository>(
    IDataLocationProvider locationProvider,
    TRepository repository,
    ILogger? logger = null,
    Action<object>? publishEvent = null,
    IGameDispatcher? dispatcher = null,
    IDisposable? ownedResource = null)
    : ISettingsModel
    where TRepository : class, ISettingsDataRepository
{
    private readonly ILogger _logger = logger ?? NullLogger<SettingsModel<TRepository>>.Instance;
    private readonly IGameDispatcher _dispatcher = dispatcher ?? new InlineGameDispatcher();
    private readonly IDataLocationProvider _locationProvider = locationProvider ?? throw new ArgumentNullException(nameof(locationProvider));
    private readonly ISettingsDataRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    private readonly IDisposable? _ownedResource = ownedResource;

    private readonly ConcurrentDictionary<Type, IResetApplyAbleSettings> _applicators = new();
    private readonly ConcurrentDictionary<Type, ISettingsData> _data = new();
    private readonly ConcurrentDictionary<Type, Func<ISettingsData, ISettingsData>> _cloners = new();
    private readonly System.Threading.Lock _lifecycleLock = new();
    private readonly SemaphoreSlim _saveExecutionGate = new(1, 1);
    private readonly SemaphoreSlim _writeProtectionGate = new(1, 1);
    private readonly AsyncLocal<bool> _inSaveExecution = new();

    private const int DefaultDebounceIntervalMilliseconds = 250;
    private const double MaxDebounceIntervalMilliseconds = int.MaxValue;
    private Task? _initializingTask;
    private TaskCompletionSource? _activeSaveCycle;
    private TaskCompletionSource? _activeDebounceCycle;
    private CancellationTokenSource? _debounceTimerCts;
    private long _debounceGeneration;
    private TimeSpan _debounceInterval = TimeSpan.FromMilliseconds(DefaultDebounceIntervalMilliseconds);
    private TaskCompletionSource? _directSavesDrained;
    private int _activeDirectSaves;
    private long _requestedSaveRevision;
    private long _completedSaveRevision;
    private long _discardGeneration;
    private volatile bool _initialized;
    private volatile bool _stopping;
    private volatile bool _disposed;

    /// <summary>
    ///     获取或设置 <see cref="RequestSaveDebouncedAsync(CancellationToken)" /> 使用的默认防抖等待时间间隔（默认 <c>250ms</c>）。
    ///     设为 <see cref="TimeSpan.Zero" /> 时退化为立即合并写盘，上限为 <c>int.MaxValue</c> 毫秒。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">传入负时间间隔或超过 <c>int.MaxValue</c> 毫秒上限时抛出。</exception>
    public TimeSpan DebounceInterval
    {
        get
        {
            lock (_lifecycleLock)
            {
                return _debounceInterval;
            }
        }
        set
        {
            ValidateDebounceDelay(value, nameof(value));

            lock (_lifecycleLock)
            {
                _debounceInterval = value;
            }
        }
    }

    /// <inheritdoc />
    public bool IsInitialized => _initialized;

    /// <inheritdoc />
    public bool IsAcceptingChanges => !_stopping && !_disposed;

    // =========================
    // Data access
    // =========================

    /// <inheritdoc />
    public T GetData<T>() where T : class, ISettingsData, new()
    {
        var data = (T)_data.GetOrAdd(typeof(T), static _ => new T());
        // 记录零反射快照克隆委托（优先 ICloneable，否则 new T() + LoadFrom）。
        _cloners[typeof(T)] = SettingsSnapshotCloner.Create<T>();
        TryRegisterDataType(typeof(T));
        return data;
    }

    /// <inheritdoc />
    public IEnumerable<ISettingsData> AllData() => _data.Values;

    // =========================
    // Applicator
    // =========================

    /// <inheritdoc />
    public ISettingsModel RegisterApplicator<T>(T applicator)
        where T : class, IResetApplyAbleSettings
    {
        ArgumentNullException.ThrowIfNull(applicator);
        var data = applicator.Data
                   ?? throw new ArgumentException("Settings applicator data cannot be null.", nameof(applicator));
        _applicators[typeof(T)] = applicator;
        _data[applicator.DataType] = data;
        var dataType = data.GetType();
        _cloners.TryAdd(dataType, SettingsSnapshotCloner.Create(dataType));
        TryRegisterDataType(applicator.DataType);
        return this;
    }

    /// <inheritdoc />
    public T? GetApplicator<T>() where T : class, IResetApplyAbleSettings
    {
        return _applicators.TryGetValue(typeof(T), out var app)
            ? (T)app
            : null;
    }

    /// <inheritdoc />
    public IEnumerable<IResetApplyAbleSettings> AllApplicators() => _applicators.Values;

    // =========================
    // Lifecycle
    // =========================

    /// <inheritdoc />
    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();

        Task initTask;
        TaskCompletionSource? startedCompletion = null;
        lock (_lifecycleLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_stopping)
            {
                throw new InvalidOperationException("Settings are stopping.");
            }

            if (_initializingTask is not null)
            {
                initTask = _initializingTask;
            }
            else
            {
                startedCompletion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                initTask = startedCompletion.Task;
                _initializingTask = initTask;
            }
        }

        if (startedCompletion is not null)
        {
            // 已受理的共享初始化使用 CancellationToken.None 驱动，使单个调用方取消仅退出自身 WaitAsync 而不中止其他并发等待者。
            _ = RunInitializeAsync(startedCompletion);
        }

        return cancellationToken.CanBeCanceled ? initTask.WaitAsync(cancellationToken) : initTask;
    }

    private async Task RunInitializeAsync(TaskCompletionSource completion)
    {
        try
        {
            _initialized = false;
            List<(ISettingsData Target, ISettingsData Source)> pending;
            try
            {
                var allData = await LoadAllSettingsDataAsync(CancellationToken.None).ConfigureAwait(false);
                pending = StageLoadedSections(allData, CancellationToken.None);
                await SyncRepositoryWriteProtectionLatchAsync().ConfigureAwait(false);
            }
            catch (Exception exception) when (ProtectExistingFileOnLoadFailure && exception is not OperationCanceledException)
            {
                var rootFailure = exception is AggregateException { InnerExceptions.Count: 1 } aggregate
                    ? aggregate.InnerExceptions[0]
                    : exception;
                await LatchWriteProtectionAsync(rootFailure).ConfigureAwait(false);
                _logger.LogWarning(
                    rootFailure,
                    "Settings initialization latched write protection; retaining default in-memory settings to protect existing file.");
                pending = [];
            }

            // 将设置数据回写与初始化完成事件通知封送至宿主主线程调度器，避免后台线程池直接修改主线程观测的设置对象。
            await _dispatcher.InvokeAsync(() =>
            {
                foreach (var (target, source) in pending)
                {
                    target.LoadFrom(source);
                }

                _initialized = true;
                ObserverNotification.Notify(publishEvent, (object)new SettingsInitializedEvent(), _logger);
                return Task.CompletedTask;
            }, CancellationToken.None).ConfigureAwait(false);

            ClearInitializingTask(completion.Task);
            completion.TrySetResult();
        }
        catch (OperationCanceledException exception)
        {
            ClearInitializingTask(completion.Task);
            completion.TrySetCanceled(exception.CancellationToken);
        }
        catch (Exception exception)
        {
            ClearInitializingTask(completion.Task);
            completion.TrySetException(exception);
        }
    }

    private void ClearInitializingTask(Task completedTask)
    {
        lock (_lifecycleLock)
        {
            if (ReferenceEquals(_initializingTask, completedTask))
            {
                _initializingTask = null;
            }
        }
    }

    private async Task<IDictionary<string, IData>> LoadAllSettingsDataAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _repository.LoadAllAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to load unified settings file.");
            throw new AggregateException("Settings initialization failed; current data was retained.", exception);
        }
    }

    private List<(ISettingsData Target, ISettingsData Source)> StageLoadedSections(
        IDictionary<string, IData> allData,
        CancellationToken cancellationToken)
    {
        var pending = new List<(ISettingsData Target, ISettingsData Source)>();
        var errors = new List<Exception>();
        foreach (var data in _data.Values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var location = _locationProvider.GetLocation(data.GetType());
                if (!allData.TryGetValue(location.Key, out var raw))
                {
                    continue;
                }

                if (raw is not ISettingsData loaded || loaded.GetType() != data.GetType())
                {
                    throw new InvalidOperationException($"Settings section '{location.Key}' has an incompatible type.");
                }

                pending.Add((data, loaded));
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to initialize settings data: {SettingsType}", data.GetType().Name);
                errors.Add(exception);
            }
        }

        if (errors.Count != 0)
        {
            throw new AggregateException("Settings initialization failed; current data was retained.", errors);
        }

        return pending;
    }

    /// <inheritdoc />
    public async Task SaveAllAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();
        if (_inSaveExecution.Value)
        {
            throw new InvalidOperationException(
                "Reentrant SaveAllAsync calls are not allowed from inside an active settings save callback; use RequestSaveAsync instead.");
        }

        EnterDirectSave();
        try
        {
            await ExecuteSaveAllCoreAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            ExitDirectSave();
        }
    }

    private void EnterDirectSave()
    {
        lock (_lifecycleLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_stopping)
            {
                throw new InvalidOperationException("Settings are stopping.");
            }

            if (_activeDirectSaves == 0)
            {
                _directSavesDrained = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            }

            _activeDirectSaves++;
        }
    }

    private void ExitDirectSave()
    {
        TaskCompletionSource? drained = null;
        lock (_lifecycleLock)
        {
            _activeDirectSaves--;
            if (_activeDirectSaves == 0)
            {
                drained = _directSavesDrained;
                _directSavesDrained = null;
            }
        }

        drained?.TrySetResult();
    }

    private async Task ExecuteSaveAllCoreAsync(CancellationToken cancellationToken)
    {
        if (IsWriteProtected)
        {
            _hasSessionOnlyChanges = true;
            return;
        }

        await _saveExecutionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        _inSaveExecution.Value = true;
        try
        {
            if (IsWriteProtected)
            {
                _hasSessionOnlyChanges = true;
                return;
            }

            (IDataLocation location, IData data)[] items = [];
            await _dispatcher.InvokeAsync(() =>
            {
                items = CaptureSaveItems();
                return Task.CompletedTask;
            }, cancellationToken).ConfigureAwait(false);

            await _writeProtectionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (IsWriteProtected)
                {
                    _hasSessionOnlyChanges = true;
                    return;
                }

                await _repository.SaveAllAsync(items, cancellationToken).ConfigureAwait(false);
                _hasSessionOnlyChanges = false;
            }
            finally
            {
                _writeProtectionGate.Release();
            }
        }
        finally
        {
            _inSaveExecution.Value = false;
            _saveExecutionGate.Release();
        }

        ObserverNotification.Notify(publishEvent, (object)new SettingsSavedAllEvent(), _logger);
    }

    /// <inheritdoc />
    public Task RequestSaveAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();

        Task cycleTask;
        CancellationTokenSource? pendingDebounceCts = null;
        TaskCompletionSource? pendingDebounceCompletion = null;
        lock (_lifecycleLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_stopping)
            {
                throw new InvalidOperationException("Settings are stopping.");
            }

            if (IsWriteProtected)
            {
                _hasSessionOnlyChanges = true;
                return Task.CompletedTask;
            }

            if (_activeDebounceCycle is not null)
            {
                _debounceGeneration++;
                pendingDebounceCts = _debounceTimerCts;
                _debounceTimerCts = null;
                pendingDebounceCompletion = _activeDebounceCycle;
                _activeDebounceCycle = null;
            }

            _requestedSaveRevision++;
            cycleTask = EnsureCoalescedSaveCycleLocked();
        }

        CancelAndDisposeTimerCts(pendingDebounceCts);
        if (pendingDebounceCompletion is not null)
        {
            BridgeDebounceCompletion(pendingDebounceCompletion, cycleTask);
        }

        return cancellationToken.CanBeCanceled ? cycleTask.WaitAsync(cancellationToken) : cycleTask;
    }

    /// <summary>
    ///     以当前配置的 <see cref="DebounceInterval" /> 预约一次防抖合并写盘；在静默窗口内再次调用会重置计时器，
    ///     避免滑条连续拖动触发高频磁盘写入；调用 <see cref="FlushAsync" /> 或 <see cref="StopAsync" /> 会立即触发落盘而不丢失变更。
    /// </summary>
    /// <param name="cancellationToken">仅取消当前调用方的等待；已受理的防抖落盘任务仍会继续完成以保障数据一致性。</param>
    /// <returns>在本次防抖窗口到期并完成对应落盘（或被显式 <see cref="FlushAsync" /> 提前落盘）后完成的任务。</returns>
    public Task RequestSaveDebouncedAsync(CancellationToken cancellationToken = default)
    {
        return RequestSaveDebouncedAsync(DebounceInterval, cancellationToken);
    }

    /// <summary>
    ///     使用指定静默时间窗口预约一次防抖合并写盘；窗口内到达的新请求将重置计时器并合并为单次快照写入。
    /// </summary>
    /// <param name="delay">防抖等待时长；必须大于等于 <see cref="TimeSpan.Zero" />，为 <see cref="TimeSpan.Zero" /> 时立即退化为 <see cref="RequestSaveAsync" />。</param>
    /// <param name="cancellationToken">仅取消当前调用方的等待；已受理的防抖落盘仍会继续完成。</param>
    /// <returns>在覆盖本次请求的落盘完成后完成的任务。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="delay" /> 小于 <see cref="TimeSpan.Zero" /> 时抛出。</exception>
    public Task RequestSaveDebouncedAsync(TimeSpan delay, CancellationToken cancellationToken = default)
    {
        ValidateDebounceDelay(delay, nameof(delay));

        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();

        if (delay == TimeSpan.Zero)
        {
            return RequestSaveAsync(cancellationToken);
        }

        Task debounceTask;
        CancellationTokenSource? previousTimerCts;
        CancellationTokenSource nextTimerCts;
        long generation;
        lock (_lifecycleLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_stopping)
            {
                throw new InvalidOperationException("Settings are stopping.");
            }

            if (IsWriteProtected)
            {
                _hasSessionOnlyChanges = true;
                return Task.CompletedTask;
            }

            _debounceGeneration++;
            generation = _debounceGeneration;
            previousTimerCts = _debounceTimerCts;
            nextTimerCts = new CancellationTokenSource();
            _debounceTimerCts = nextTimerCts;
            _activeDebounceCycle ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            debounceTask = _activeDebounceCycle.Task;
        }

        CancelAndDisposeTimerCts(previousTimerCts);
        _ = RunDebouncedSaveTimerAsync(delay, generation, nextTimerCts);
        return cancellationToken.CanBeCanceled ? debounceTask.WaitAsync(cancellationToken) : debounceTask;
    }

    /// <inheritdoc />
    public Task FlushAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        cancellationToken.ThrowIfCancellationRequested();

        Task? cycleTask;
        CancellationTokenSource? pendingDebounceCts = null;
        TaskCompletionSource? pendingDebounceCompletion = null;
        lock (_lifecycleLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_activeDebounceCycle is not null)
            {
                // 显式 Flush/Stop 时立即抢占挂起的防抖计时器并升级为合并写盘，确保绝不丢失最后一次滑条变更。
                _debounceGeneration++;
                pendingDebounceCts = _debounceTimerCts;
                _debounceTimerCts = null;
                pendingDebounceCompletion = _activeDebounceCycle;
                _activeDebounceCycle = null;
                _requestedSaveRevision++;
            }

            if (_activeSaveCycle is not null)
            {
                cycleTask = _activeSaveCycle.Task;
            }
            else if (_requestedSaveRevision != _completedSaveRevision)
            {
                cycleTask = EnsureCoalescedSaveCycleLocked();
            }
            else
            {
                cycleTask = null;
            }
        }

        CancelAndDisposeTimerCts(pendingDebounceCts);
        if (pendingDebounceCompletion is not null)
        {
            BridgeDebounceCompletion(pendingDebounceCompletion, cycleTask ?? Task.CompletedTask);
        }

        if (cycleTask is null)
        {
            return Task.CompletedTask;
        }

        return cancellationToken.CanBeCanceled ? cycleTask.WaitAsync(cancellationToken) : cycleTask;
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        Task? initTask;
        Task? directDrainTask;
        lock (_lifecycleLock)
        {
            _stopping = true;
            initTask = _initializingTask;
            directDrainTask = _directSavesDrained?.Task;
        }

        if (initTask is not null)
        {
            await (cancellationToken.CanBeCanceled ? initTask.WaitAsync(cancellationToken) : initTask)
                .ConfigureAwait(false);
        }

        if (directDrainTask is not null)
        {
            await (cancellationToken.CanBeCanceled ? directDrainTask.WaitAsync(cancellationToken) : directDrainTask)
                .ConfigureAwait(false);
        }

        await FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void DiscardPending()
    {
        CancellationTokenSource? pendingDebounceCts;
        TaskCompletionSource? pendingDebounceCompletion;
        lock (_lifecycleLock)
        {
            _discardGeneration++;
            _debounceGeneration++;
            _completedSaveRevision = _requestedSaveRevision;
            pendingDebounceCts = _debounceTimerCts;
            _debounceTimerCts = null;
            pendingDebounceCompletion = _activeDebounceCycle;
            _activeDebounceCycle = null;
        }

        CancelAndDisposeTimerCts(pendingDebounceCts);
        pendingDebounceCompletion?.TrySetResult();
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        await StopAsync(CancellationToken.None).ConfigureAwait(false);
        bool shouldDisposeResources;
        lock (_lifecycleLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            shouldDisposeResources = true;
        }

        if (shouldDisposeResources)
        {
            CancelAndDisposeTimerCts(_debounceTimerCts);
            _debounceTimerCts = null;
            _ownedResource?.Dispose();
            _saveExecutionGate.Dispose();
            _writeProtectionGate.Dispose();
        }

        GC.SuppressFinalize(this);
    }

    /// <inheritdoc />
    public void Reset<T>() where T : class, ISettingsData, new()
    {
        var data = GetData<T>();
        data.Reset();
        ObserverNotification.Notify(publishEvent, (object)new SettingsResetEvent<T>(data), _logger);
    }

    /// <inheritdoc />
    public void ResetAll()
    {
        foreach (var data in _data.Values)
        {
            data.Reset();
        }

        foreach (var applicator in _applicators.Values)
        {
            applicator.Reset();
        }

        ObserverNotification.Notify(publishEvent, (object)new SettingsResetAllEvent(_data.Values), _logger);
    }

    private async Task RunDebouncedSaveTimerAsync(
        TimeSpan delay,
        long generation,
        CancellationTokenSource timerCts)
    {
        try
        {
            await Task.Delay(delay, timerCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (ObjectDisposedException)
        {
            return;
        }
        catch (Exception exception)
        {
            TaskCompletionSource? failedCompletion = null;
            CancellationTokenSource? failedCts = null;
            lock (_lifecycleLock)
            {
                if (_debounceGeneration == generation)
                {
                    failedCts = _debounceTimerCts;
                    _debounceTimerCts = null;
                    failedCompletion = _activeDebounceCycle;
                    _activeDebounceCycle = null;
                }
            }

            CancelAndDisposeTimerCts(failedCts);
            failedCompletion?.TrySetException(exception);
            return;
        }

        Task? saveTask;

        TaskCompletionSource? debounceCompletion;

        CancellationTokenSource? ctsToDispose;
        lock (_lifecycleLock)
        {
            if (_disposed || _debounceGeneration != generation)
            {
                return;
            }

            ctsToDispose = _debounceTimerCts;
            _debounceTimerCts = null;
            debounceCompletion = _activeDebounceCycle;
            _activeDebounceCycle = null;
            _requestedSaveRevision++;
            saveTask = EnsureCoalescedSaveCycleLocked();
        }

        CancelAndDisposeTimerCts(ctsToDispose);
        if (debounceCompletion is not null && saveTask is not null)
        {
            BridgeDebounceCompletion(debounceCompletion, saveTask);
        }
    }

    private static void BridgeDebounceCompletion(TaskCompletionSource completion, Task saveTask)
    {
        _ = saveTask.ContinueWith(
            static (completed, state) =>
            {
                var tcs = (TaskCompletionSource)state!;
                if (completed.IsFaulted && completed.Exception is not null)
                {
                    tcs.TrySetException(completed.Exception.InnerExceptions);
                }
                else if (completed.IsCanceled)
                {
                    tcs.TrySetCanceled();
                }
                else
                {
                    tcs.TrySetResult();
                }
            },
            completion,
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private static void ValidateDebounceDelay(TimeSpan delay, string paramName)
    {
        if (delay < TimeSpan.Zero || delay.TotalMilliseconds > MaxDebounceIntervalMilliseconds)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                delay,
                "Debounce delay must be between TimeSpan.Zero and TimeSpan.FromMilliseconds(int.MaxValue).");
        }
    }

    private static void CancelAndDisposeTimerCts(CancellationTokenSource? cts)
    {
        if (cts is null)
        {
            return;
        }

        try
        {
            cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // 已释放时忽略即可。
        }

        cts.Dispose();
    }

    private Task EnsureCoalescedSaveCycleLocked()
    {
        if (_activeSaveCycle is not null)
        {
            return _activeSaveCycle.Task;
        }

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _activeSaveCycle = completion;
        _ = RunCoalescedSaveLoopAsync(completion);
        return completion.Task;
    }

    private async Task RunCoalescedSaveLoopAsync(TaskCompletionSource completion)
    {
        // 在独立异步执行上下文中清除重入标记，允许仓储回调内通过 RequestSaveAsync 预约后续合并落盘。
        _inSaveExecution.Value = false;
        long attemptDiscardGeneration = 0;
        long targetRevision = 0;
        try
        {
            while (true)
            {
                lock (_lifecycleLock)
                {
                    if (_requestedSaveRevision == _completedSaveRevision)
                    {
                        _activeSaveCycle = null;
                        break;
                    }

                    targetRevision = _requestedSaveRevision;
                    attemptDiscardGeneration = _discardGeneration;
                }

                // 已受理的写盘循环使用 CancellationToken.None 完成，避免单个等待者取消中断写盘。
                await ExecuteSaveAllCoreAsync(CancellationToken.None).ConfigureAwait(false);

                lock (_lifecycleLock)
                {
                    if (_completedSaveRevision < targetRevision)
                    {
                        _completedSaveRevision = targetRevision;
                    }

                    if (_requestedSaveRevision == _completedSaveRevision)
                    {
                        _activeSaveCycle = null;
                        break;
                    }
                }
            }

            completion.TrySetResult();
        }
        catch (Exception exception)
        {
            lock (_lifecycleLock)
            {
                // 若写盘途中用户显式调用 DiscardPending()，则不再为已放弃的修订重新标脏；
                // 但 DiscardPending() 之后新产生的 RequestSaveAsync 修订仍保持 _requestedSaveRevision > _completedSaveRevision。
                if (_discardGeneration != attemptDiscardGeneration && _completedSaveRevision < targetRevision)
                {
                    _completedSaveRevision = targetRevision;
                }

                _activeSaveCycle = null;
            }

            completion.TrySetException(exception);
        }
    }

    private (IDataLocation location, IData data)[] CaptureSaveItems()
    {
        var values = _data.Values.ToArray();
        var items = new (IDataLocation location, IData data)[values.Length];
        for (var i = 0; i < values.Length; i++)
        {
            var current = values[i];
            var type = current.GetType();
            var cloner = _cloners.GetOrAdd(type, SettingsSnapshotCloner.Create);
            var detached = cloner(current);
            items[i] = (_locationProvider.GetLocation(type), detached);
        }

        return items;
    }

    private void TryRegisterDataType(Type type)
    {
        var location = _locationProvider.GetLocation(type);
        _repository.RegisterDataType(location, type);
    }
}
