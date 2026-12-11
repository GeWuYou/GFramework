// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Events;
using GFramework.Core.Logging;
using GFramework.Game.Abstractions.Data;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Internal;
using GFramework.Game.Runtime;
using GFramework.Game.Setting.Events;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;

namespace GFramework.Game.Setting;

/// <summary>
///     设置模型：
///     - 管理 Settings Data 的生命周期（Load / Save / Reset / Migration）
///     - 编排 Settings Applicator 的 Apply 行为
/// </summary>
public class SettingsModel<TRepository>(IDataLocationProvider locationProvider, TRepository repository, ILogger? logger = null,
    Action<object>? publishEvent = null, IGameDispatcher? dispatcher = null)
    : ISettingsModel
    where TRepository : class, ISettingsDataRepository
{
    // 标准日志记录器；未注入时使用空输出，不读取进程级状态。
    private readonly ILogger _logger = logger ?? NullLogger<SettingsModel<TRepository>>.Instance;
    private readonly IGameDispatcher _dispatcher = dispatcher ?? new InlineGameDispatcher();

    private readonly ConcurrentDictionary<Type, IResetApplyAbleSettings> _applicators = new();

    // =========================
    // Fields
    // =========================

    private readonly ConcurrentDictionary<Type, ISettingsData> _data = new();
    private readonly ConcurrentDictionary<Type, Func<ISettingsData, ISettingsData>> _cloners = new();
    private readonly ConcurrentDictionary<Type, Dictionary<int, ISettingsMigration>> _migrationCache = new();
#if NET9_0_OR_GREATER
    // net9.0 及以上目标使用专用 Lock，以满足分析器对专用同步原语的建议。
    private readonly System.Threading.Lock _migrationMapLock = new();
    private readonly System.Threading.Lock _saveCoalesceLock = new();
#else
    // net8.0 目标仍回退到 object 锁，以保持多目标编译兼容性。
    private readonly object _migrationMapLock = new();
    private readonly object _saveCoalesceLock = new();
#endif
    private readonly ConcurrentDictionary<(Type type, int from), ISettingsMigration> _migrations = new();
    private readonly SemaphoreSlim _saveExecutionGate = new(1, 1);
    private readonly AsyncLocal<bool> _inSaveExecution = new();
    private long _requestedSaveRevision;
    private long _completedSaveRevision;
    private TaskCompletionSource? _activeSaveCycle;
    private volatile bool _initialized;

    private readonly IDataLocationProvider _locationProvider = locationProvider ?? throw new ArgumentNullException(nameof(locationProvider));

    private readonly ISettingsDataRepository _repository = repository ?? throw new ArgumentNullException(nameof(repository));

    private ISettingsDataRepository DataRepository => _repository;

    private IDataLocationProvider LocationProvider => _locationProvider;

    /// <summary>
    /// 获取一个布尔值，指示当前对象是否已初始化。
    /// </summary>
    /// <returns>如果对象已初始化则返回 true，否则返回 false。</returns>
    public bool IsInitialized => _initialized;

    // =========================
    // Data access
    // =========================

    /// <summary>
    ///     获取指定类型的设置数据实例（唯一实例）
    /// </summary>
    /// <typeparam name="T">实现ISettingsData接口且具有无参构造函数的类型</typeparam>
    /// <returns>指定类型的设置数据实例</returns>
    public T GetData<T>() where T : class, ISettingsData, new()
    {
        // 使用_data字典获取或添加指定类型的实例，确保唯一性
        var data = (T)_data.GetOrAdd(typeof(T), _ => new T());
        // 记录快照克隆委托（优先 ICloneable，否则无反射 new T() + LoadFrom），供后台保存时在宿主线程安全捕获脱离快照。
        _cloners[typeof(T)] = SettingsSnapshotCloner.Create<T>();
        TryRegisterDataType(typeof(T));
        return data;
    }

    /// <summary>
    ///     获取所有设置数据实例的集合
    /// </summary>
    /// <returns>包含所有ISettingsData实例的可枚举集合</returns>
    public IEnumerable<ISettingsData> AllData()
    {
        // 返回_data字典中所有值的集合
        return _data.Values;
    }

    // =========================
    // Applicator
    // =========================

    /// <summary>
    ///     注册设置应用器，并为其持有的设置数据类型准备脱离快照克隆委托。
    /// </summary>
    /// <remarks>
    ///     在 <see cref="SaveAllAsync" /> 捕获快照时，优先使用 <see cref="ICloneable.Clone" />；
    ///     否则要求设置数据类型具备公开无参构造函数（或为值类型）并通过
    ///     <see cref="GFramework.Core.Abstractions.Data.ILoadableFrom{TSource}.LoadFrom" /> 复制状态。
    ///     若类型两者均不具备，注册与应用仍可成功，但调用 <see cref="SaveAllAsync" /> 将抛出 <see cref="NotSupportedException" />。
    /// </remarks>
    /// <typeparam name="T">实现 <see cref="IResetApplyAbleSettings" /> 的设置应用器类型。</typeparam>
    /// <param name="applicator">要注册的设置应用器实例。</param>
    /// <returns>返回当前 <see cref="ISettingsModel" /> 实例，支持链式调用。</returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="applicator" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="applicator" /> 暴露的 <see cref="IResetApplyAbleSettings.Data" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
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

    /// <summary>
    ///     获取所有设置应用器的集合。
    /// </summary>
    /// <returns>
    ///     返回一个包含所有设置应用器的可枚举集合。
    /// </returns>
    public IEnumerable<IResetApplyAbleSettings> AllApplicators()
    {
        return _applicators.Values;
    }

    // =========================
    // Migration
    // =========================

    /// <summary>
    ///     注册一个设置迁移对象，并将其与指定的设置类型和版本关联。
    /// </summary>
    /// <param name="migration">
    ///     要注册的设置迁移对象，需实现 ISettingsMigration 接口。
    /// </param>
    /// <returns>
    ///     返回当前 ISettingsModel 实例，支持链式调用。
    /// </returns>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="migration" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     迁移声明的目标版本不大于源版本时抛出。
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     同一设置类型与源版本已经注册过迁移器时抛出。
    /// </exception>
    /// <remarks>
    ///     迁移注册表与按类型缓存的版本映射需要保持一致；因此注册与 cache miss 时的缓存重建
    ///     统一通过 <see cref="_migrationMapLock" /> 串行化，避免并发加载把旧快照重新写回缓存。
    /// </remarks>
    public ISettingsModel RegisterMigration(ISettingsMigration migration)
    {
        ArgumentNullException.ThrowIfNull(migration);

        VersionedMigrationRunner.ValidateForwardOnlyRegistration(
            migration.SettingsType.Name,
            "Settings migration",
            migration.FromVersion,
            migration.ToVersion,
            nameof(migration));

        lock (_migrationMapLock)
        {
            if (!_migrations.TryAdd((migration.SettingsType, migration.FromVersion), migration))
            {
                throw new InvalidOperationException(
                    string.Create(CultureInfo.InvariantCulture, $"Duplicate settings migration registration for {migration.SettingsType.Name} from version {migration.FromVersion}."));
            }

            _migrationCache.TryRemove(migration.SettingsType, out _);
        }

        return this;
    }

    // =========================
    // Lifecycle
    // =========================

    /// <summary>
    ///     初始化设置模型：
    ///     - 加载所有已存在的 Settings Data
    ///     - 执行必要的迁移
    /// </summary>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _initialized = false;
        IDictionary<string, IData> allData;
        try
        {
            allData = await DataRepository.LoadAllAsync(cancellationToken).ConfigureAwait(false);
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

        var pending = new List<(ISettingsData Target, ISettingsData Source)>();
        var errors = new List<Exception>();
        foreach (var data in _data.Values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var location = LocationProvider.GetLocation(data.GetType());
                if (!allData.TryGetValue(location.Key, out var raw))
                    continue;
                if (raw is not ISettingsData loaded || loaded.GetType() != data.GetType())
                    throw new InvalidOperationException($"Settings section '{location.Key}' has an incompatible type.");
                // Stage all migration results before touching existing business instances.
                pending.Add((data, MigrateIfNeeded(loaded, data)));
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
            throw new AggregateException("Settings initialization failed; current data was retained.", errors);

        cancellationToken.ThrowIfCancellationRequested();
        foreach (var (target, source) in pending)
            target.LoadFrom(source);
        _initialized = true;
        ObserverNotification.Notify(publishEvent, (object)new SettingsInitializedEvent(), _logger);
    }

    /// <summary>
    ///     将所有 Settings Data 持久化。
    /// </summary>
    /// <remarks>
    ///     所有显式 <see cref="SaveAllAsync" /> 与合并保存循环共享同一执行门控 <see cref="_saveExecutionGate" />，
    ///     确保“宿主线程捕获快照 -> 异步仓储持久化”完整区间严格串行，避免并发写盘以旧快照覆盖新状态。
    ///     同链路仓储回调内禁止同步重入 <see cref="SaveAllAsync" />（将立即抛出 <see cref="InvalidOperationException" /> 防止门控自锁；
    ///     如需追加写盘请调用 <see cref="RequestSaveAsync" />）；<see cref="SettingsSavedAllEvent" /> 在释放门控后触发。
    ///     快照优先通过 <see cref="ICloneable.Clone" /> 生成，否则通过公开无参构造函数（或值类型默认值实例化）与
    ///     <see cref="GFramework.Core.Abstractions.Data.ILoadableFrom{TSource}.LoadFrom" /> 生成。
    /// </remarks>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    /// <exception cref="NotSupportedException">
    ///     某个已注册的非值类型设置数据既未实现 <see cref="ICloneable" /> 也无公开无参构造函数时抛出。
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     在活动保存回调链路中同步重入 <see cref="SaveAllAsync" />，或某个实现 <see cref="ICloneable" /> 的设置数据类型返回了
    ///     <see langword="null" />、实时实例本身或不兼容类型时抛出。
    /// </exception>
    public async Task SaveAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_inSaveExecution.Value)
        {
            throw new InvalidOperationException(
                "Reentrant SaveAllAsync calls are not allowed from inside an active settings save callback; use RequestSaveAsync instead.");
        }

        await _saveExecutionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        _inSaveExecution.Value = true;
        try
        {
            (IDataLocation location, IData data)[] items = [];
            await _dispatcher.InvokeAsync(() =>
            {
                items = CaptureSaveItems();
                return Task.CompletedTask;
            }, cancellationToken).ConfigureAwait(false);

            await DataRepository.SaveAllAsync(items, cancellationToken).ConfigureAwait(false);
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
        cancellationToken.ThrowIfCancellationRequested();

        Task cycleTask;
        lock (_saveCoalesceLock)
        {
            _requestedSaveRevision++;
            cycleTask = EnsureCoalescedSaveCycleLocked();
        }

        return cancellationToken.CanBeCanceled ? cycleTask.WaitAsync(cancellationToken) : cycleTask;
    }

    /// <inheritdoc />
    public Task FlushAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Task? cycleTask;
        lock (_saveCoalesceLock)
        {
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

        if (cycleTask is null)
        {
            return Task.CompletedTask;
        }

        return cancellationToken.CanBeCanceled ? cycleTask.WaitAsync(cancellationToken) : cycleTask;
    }

    /// <summary>
    ///     在已持有 <see cref="_saveCoalesceLock" /> 的前提下确保存在唯一的活动合并保存循环。
    /// </summary>
    /// <remarks>
    ///     必须在锁内完成空判断、赋值与启动，保证任何时刻至多只有一个后台写盘循环在运行，
    ///     防止并发调用方在旧循环刚退出与新循环创建之间产生双重写盘或漏写修订的竞态。
    /// </remarks>
    /// <returns>当前活动保存周期的共享完成任务。</returns>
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

    /// <summary>
    ///     串行消费合并保存修订队列，直至所有新提交的修改均成功持久化，或在写入失败时保留脏修订供后续重试。
    /// </summary>
    /// <remarks>
    ///     核心不变量：
    ///     1. 每轮写入前在锁内快照目标修订号 <c>targetRevision</c>；只有当 <see cref="SaveAllAsync" /> 成功返回后，
    ///        才在锁内推进 <see cref="_completedSaveRevision" />，确保写入中发生的后续修改不会被误记为已落盘。
    ///     2. 仅当锁内观察到 <c>_requestedSaveRevision == _completedSaveRevision</c> 时才清空 <see cref="_activeSaveCycle" /> 并退出，
    ///        因此等待中的调用方拿到的任务必然覆盖其提交的修订。
    ///     3. 若某轮写入抛出异常，锁内清空 <see cref="_activeSaveCycle" /> 但刻意不推进 <see cref="_completedSaveRevision" />，
    ///        使失败状态通过 <paramref name="completion" /> 暴露给当前等待者，同时保留未落盘修订以便后续 <see cref="FlushAsync" /> 或 <see cref="RequestSaveAsync" /> 重试。
    /// </remarks>
    /// <param name="completion">本轮合并保存周期共享的完成源。</param>
    private async Task RunCoalescedSaveLoopAsync(TaskCompletionSource completion)
    {
        // 在独立的异步执行上下文中清除重入标记，允许仓储回调内通过 RequestSaveAsync 安全预约后续落盘。
        _inSaveExecution.Value = false;
        try
        {
            while (true)
            {
                long targetRevision;
                lock (_saveCoalesceLock)
                {
                    if (_requestedSaveRevision == _completedSaveRevision)
                    {
                        _activeSaveCycle = null;
                        break;
                    }

                    targetRevision = _requestedSaveRevision;
                }

                // 已受理的写盘循环使用 CancellationToken.None 跑完，避免单个等待者取消导致落盘中断。
                await SaveAllAsync(CancellationToken.None).ConfigureAwait(false);

                lock (_saveCoalesceLock)
                {
                    _completedSaveRevision = targetRevision;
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
            // 仅释放当前周期引用而不推进 _completedSaveRevision，保留脏状态以支持后续 FlushAsync 重试。
            lock (_saveCoalesceLock)
            {
                _activeSaveCycle = null;
            }

            completion.TrySetException(exception);
        }
    }

    /// <summary>
    ///     在宿主线程上为当前全部设置项生成脱离实时对象的快照元组数组。
    /// </summary>
    /// <returns>包含位置与独立快照副本的数据项数组。</returns>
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
            items[i] = (LocationProvider.GetLocation(type), detached);
        }

        return items;
    }

    /// <summary>
    ///     应用所有设置
    /// </summary>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    public async Task ApplyAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var errors = new List<Exception>();
        foreach (var applicator in _applicators.Values)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await _dispatcher.InvokeAsync(() => applicator.ApplyAsync(cancellationToken), cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to apply settings: {SettingsType}", applicator.GetType().Name);
                errors.Add(exception);
            }
        }
        if (errors.Count != 0)
            throw new AggregateException("One or more settings applicators failed.", errors);
        ObserverNotification.Notify(publishEvent, (object)new SettingsAppliedAllEvent(), _logger);
    }

    /// <summary>
    ///     重置指定类型的可重置对象
    /// </summary>
    /// <typeparam name="T">要重置的对象类型，必须是class类型，实现IResettable接口，并具有无参构造函数</typeparam>
    public void Reset<T>() where T : class, ISettingsData, new()
    {
        var data = GetData<T>();
        data.Reset();
        ObserverNotification.Notify(publishEvent, (object)new SettingsResetEvent<T>(data), _logger);
    }

    /// <summary>
    ///     重置所有设置
    /// </summary>
    public void ResetAll()
    {
        foreach (var data in _data.Values)
            data.Reset();

        foreach (var applicator in _applicators)
            applicator.Value.Reset();
        ObserverNotification.Notify(publishEvent, (object)new SettingsResetAllEvent(_data.Values), _logger);
    }

    /// <summary>
    ///     获取指定类型的设置应用器
    /// </summary>
    /// <typeparam name="T">要获取的设置应用器类型，必须继承自IResetApplyAbleSettings</typeparam>
    /// <returns>设置应用器实例，如果不存在则返回null</returns>
    public T? GetApplicator<T>() where T : class, IResetApplyAbleSettings
    {
        return _applicators.TryGetValue(typeof(T), out var app)
            ? (T)app
            : null;
    }
    private void TryRegisterDataType(Type type)
    {
        var location = _locationProvider.GetLocation(type);
        _repository.RegisterDataType(location, type);
    }

    /// <summary>
    ///     将已加载的设置数据迁移到当前运行时实例声明的目标版本。
    /// </summary>
    /// <param name="data">从仓库读取的设置数据。</param>
    /// <param name="latestData">当前内存中的设置实例，其 <c>Version</c> 值代表目标版本。</param>
    /// <returns>迁移后的设置数据；如果无需迁移则返回原对象。</returns>
    /// <remarks>
    ///     该方法按设置类型缓存迁移表，并始终以 <paramref name="latestData" /> 的版本作为目标运行时版本，
    ///     避免把旧文件中的版本号误当成当前版本。具体的缺链、版本一致性与前进性校验都委托给
    ///     <see cref="VersionedMigrationRunner" /> 统一处理。缓存重建与迁移注册共用
    ///     <see cref="_migrationMapLock" />，确保运行中的初始化不会把过期迁移快照写回缓存。
    /// </remarks>
    private ISettingsData MigrateIfNeeded(ISettingsData data, ISettingsData latestData)
    {
        var type = data.GetType();
        Dictionary<int, ISettingsMigration> versionMap;
        lock (_migrationMapLock)
        {
            if (!_migrationCache.TryGetValue(type, out var cachedVersionMap))
            {
                // cache miss 与 RegisterMigration 共用同一把锁，避免注册新迁移后又被旧快照覆盖回缓存。
                versionMap = _migrations
                    .Where(kv => kv.Key.type == type)
                    .ToDictionary(kv => kv.Key.from, kv => kv.Value);

                _migrationCache[type] = versionMap;
            }
            else
            {
                versionMap = cachedVersionMap;
            }
        }

        return VersionedMigrationRunner.MigrateToTargetVersion(
            data,
            latestData.Version,
            static settings => settings.Version,
            fromVersion => versionMap.TryGetValue(fromVersion, out var migration) ? migration : null,
            static migration => migration.ToVersion,
            static (migration, current) => ApplySettingsMigration(migration, current),
            $"{type.Name} settings",
            "settings migration");
    }

    /// <summary>
    ///     执行单步设置迁移，并验证迁移结果仍然属于已注册的设置类型。
    /// </summary>
    /// <param name="migration">要执行的迁移器。</param>
    /// <param name="currentData">当前版本的数据。</param>
    /// <returns>迁移后的设置数据。</returns>
    /// <exception cref="InvalidOperationException">
    ///     迁移结果不实现 <see cref="ISettingsData" />，或返回了与声明设置类型不兼容的数据时抛出。
    /// </exception>
    private static ISettingsData ApplySettingsMigration(ISettingsMigration migration, ISettingsData currentData)
    {
        var fromVersion = currentData.Version;
        var migrated = migration.Migrate(currentData);
        if (migrated is not ISettingsData migratedData)
        {
            throw new InvalidOperationException(
                string.Create(CultureInfo.InvariantCulture, $"Settings migration for {migration.SettingsType.Name} from version {fromVersion} must return {nameof(ISettingsData)}."));
        }

        if (!migration.SettingsType.IsInstanceOfType(migratedData))
        {
            throw new InvalidOperationException(
                string.Create(CultureInfo.InvariantCulture, $"Settings migration for {migration.SettingsType.Name} from version {fromVersion} returned incompatible data type {migratedData.GetType().Name}."));
        }

        return migratedData;
    }
}
