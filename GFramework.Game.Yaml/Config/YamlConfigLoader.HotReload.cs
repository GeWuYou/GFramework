// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Globalization;
using System.Threading;
using GFramework.Core.Abstractions.Events;
using GFramework.Game.Abstractions.Config;
using YamlDotNet.Serialization.NamingConventions;
using YamlDotNet.Serialization;

namespace GFramework.Game.Config;

/// <summary>
///     承载 YAML 配置热重载文件监听与增量刷新会话实现。
/// </summary>
public sealed partial class YamlConfigLoader
{
    /// <summary>
    ///     等待指定热重载会话当前所有在途后台重载任务结束，供测试确定性观察终态。
    /// </summary>
    /// <param name="session">热重载会话实例。</param>
    /// <param name="cancellationToken">等待超时或取消令牌。</param>
    /// <returns>所有在途后台任务退出时完成的任务。</returns>
    internal static Task WaitForHotReloadIdleAsync(IDisposable session, CancellationToken cancellationToken = default)
    {
        return session is HotReloadSession hotReloadSession
            ? hotReloadSession.WaitForIdleAsync(cancellationToken)
            : Task.CompletedTask;
    }
    /// <summary>
    ///     封装开发期热重载所需的文件监听与按表重载逻辑。
    ///     该会话只影响通过当前加载器注册的表，不尝试接管注册表中的其他来源数据。
    /// </summary>
    private sealed class HotReloadSession : IDisposable
    {
        private readonly TimeSpan _debounceDelay;

        private readonly Dictionary<string, IReadOnlyCollection<string>> _dependenciesByTable =
            new(StringComparer.Ordinal);

        private readonly IDeserializer _deserializer;
#if NET9_0_OR_GREATER
        // net9.0 及以上目标使用专用 Lock，以满足分析器对专用同步原语的建议。
        private readonly Lock _gate = new();
#else
        // net8.0 目标仍回退到 object 锁，以保持多目标编译兼容性。
        private readonly object _gate = new();
#endif
        private readonly Action<string>? _onTableReloaded;
        private readonly Action<string, Exception>? _onTableReloadFailed;
        private readonly Dictionary<string, IYamlTableRegistration> _registrations = new(StringComparer.Ordinal);
        private readonly IConfigRegistry _registry;
        // 使用会话级串行门保护跨表依赖图读写与整批重验提交，避免多表并发重载破坏 _dependenciesByTable 与注册表一致性。
        private readonly SemaphoreSlim _reloadGate = new(1, 1);
        private readonly CancellationTokenSource _sessionCts = new();
        private readonly Dictionary<string, CancellationTokenSource> _reloadTokens = new(StringComparer.Ordinal);
        private readonly string _rootPath;
        private readonly List<FileSystemWatcher> _watchers = [];
        private int _activeReloadTasks;
        private bool _disposed;
        private TaskCompletionSource? _drainCompletion;
        private bool _reloadGateDisposed;

        /// <summary>
        ///     初始化一个热重载会话并立即开始监听文件变更。
        /// </summary>
        /// <param name="rootPath">配置根目录。</param>
        /// <param name="deserializer">YAML 反序列化器。</param>
        /// <param name="registry">要更新的配置注册表。</param>
        /// <param name="registrations">已注册的配置表定义。</param>
        /// <param name="initialDependencies">最近一次成功加载后记录下来的跨表依赖图。</param>
        /// <param name="onTableReloaded">单表重载成功回调。</param>
        /// <param name="onTableReloadFailed">单表重载失败回调。</param>
        /// <param name="debounceDelay">监听事件防抖延迟。</param>
        public HotReloadSession(
            string rootPath,
            IDeserializer deserializer,
            IConfigRegistry registry,
            IEnumerable<IYamlTableRegistration> registrations,
            IReadOnlyDictionary<string, IReadOnlyCollection<string>> initialDependencies,
            Action<string>? onTableReloaded,
            Action<string, Exception>? onTableReloadFailed,
            TimeSpan debounceDelay)
        {
            ArgumentNullException.ThrowIfNull(rootPath);
            ArgumentNullException.ThrowIfNull(deserializer);
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(registrations);
            ArgumentNullException.ThrowIfNull(initialDependencies);

            _rootPath = rootPath;
            _deserializer = deserializer;
            _registry = registry;
            _onTableReloaded = onTableReloaded;
            _onTableReloadFailed = onTableReloadFailed;
            _debounceDelay = debounceDelay;

            foreach (var registration in registrations)
            {
                _registrations.Add(registration.Name, registration);
                _dependenciesByTable[registration.Name] =
                    initialDependencies.TryGetValue(registration.Name, out var dependencies)
                        ? dependencies
                        : [];
                CreateWatchersForRegistration(registration);
            }
        }

        /// <summary>
        ///     释放热重载会话持有的文件监听器与等待资源。
        /// </summary>
        public void Dispose()
        {
            List<FileSystemWatcher> watchersToDispose;
            List<CancellationTokenSource> reloadTokensToCancel;

            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                // 占住一个合成活动引用，确保取消会话令牌期间后台任务不会并发释放 _sessionCts 或 _reloadGate。
                _activeReloadTasks++;
                watchersToDispose = [.. _watchers];
                _watchers.Clear();
                reloadTokensToCancel = [.. _reloadTokens.Values];
                _reloadTokens.Clear();
            }

            try
            {
                CancelReloadTokens(reloadTokensToCancel);
                foreach (var watcher in watchersToDispose)
                {
                    watcher.Dispose();
                }
            }
            finally
            {
                ReleaseActiveTaskAndMaybeDisposeSession();
            }
        }

        private void CancelReloadTokens(List<CancellationTokenSource> reloadTokensToCancel)
        {
            // 先触发会话级取消，确保所有已从字典替换但尚未取消的旧任务也会在关闭时立即取消。
            _sessionCts.Cancel();

            // 仅取消在途令牌，释放所有权归属各自后台任务的 finally，避免并发 Cancel/Dispose 引发 ObjectDisposedException。
            foreach (var reloadToken in reloadTokensToCancel)
            {
                try
                {
                    reloadToken.Cancel();
                }
                catch (ObjectDisposedException)
                {
                    // 后台任务可能已在锁外完成并释放该令牌。
                }
            }
        }

        private void ReleaseActiveTaskAndMaybeDisposeSession()
        {
            var shouldDisposeSessionResources = false;
            TaskCompletionSource? drainCompletion = null;
            lock (_gate)
            {
                _activeReloadTasks--;
                if (_activeReloadTasks == 0)
                {
                    drainCompletion = _drainCompletion;
                    _drainCompletion = null;
                }

                if (_disposed && _activeReloadTasks == 0 && !_reloadGateDisposed)
                {
                    _reloadGateDisposed = true;
                    shouldDisposeSessionResources = true;
                }
            }

            if (shouldDisposeSessionResources)
            {
                _reloadGate.Dispose();
                _sessionCts.Dispose();
            }

            drainCompletion?.TrySetResult();
        }

        /// <summary>
        ///     等待当前所有已排队的后台热重载任务结束并进入空闲态，供测试确定性观察终态。
        /// </summary>
        /// <param name="cancellationToken">等待超时或取消令牌。</param>
        /// <returns>全部后台任务退出后完成的任务。</returns>
        internal Task WaitForIdleAsync(CancellationToken cancellationToken = default)
        {
            Task waitTask;
            lock (_gate)
            {
                if (_activeReloadTasks == 0)
                {
                    return Task.CompletedTask;
                }

                _drainCompletion ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                waitTask = _drainCompletion.Task;
            }

            return waitTask.WaitAsync(cancellationToken);
        }


        private void CreateWatchersForRegistration(IYamlTableRegistration registration)
        {
            var configDirectoryPath = Path.Combine(_rootPath, registration.RelativePath);
            AddWatcher(configDirectoryPath, "*.yaml", registration.Name);
            AddWatcher(configDirectoryPath, "*.yml", registration.Name);

            if (string.IsNullOrEmpty(registration.SchemaRelativePath))
            {
                return;
            }

            var schemaFullPath = Path.Combine(_rootPath, registration.SchemaRelativePath);
            var schemaDirectoryPath = Path.GetDirectoryName(schemaFullPath);
            if (string.IsNullOrWhiteSpace(schemaDirectoryPath))
            {
                schemaDirectoryPath = _rootPath;
            }

            AddWatcher(schemaDirectoryPath, Path.GetFileName(schemaFullPath), registration.Name);
        }

        private void AddWatcher(string directoryPath, string filter, string tableName)
        {
            if (!Directory.Exists(directoryPath))
            {
                return;
            }

            var watcher = new FileSystemWatcher(directoryPath, filter)
            {
                IncludeSubdirectories = false,
                NotifyFilter = NotifyFilters.FileName |
                               NotifyFilters.LastWrite |
                               NotifyFilters.Size |
                               NotifyFilters.CreationTime |
                               NotifyFilters.DirectoryName,
            };

            watcher.Changed += (_, _) => ScheduleReload(tableName);
            watcher.Created += (_, _) => ScheduleReload(tableName);
            watcher.Deleted += (_, _) => ScheduleReload(tableName);
            watcher.Renamed += (_, _) => ScheduleReload(tableName);
            watcher.Error += (_, eventArgs) =>
            {
                var exception = eventArgs.GetException() ?? new InvalidOperationException(
                    $"Hot reload watcher for table '{tableName}' encountered an unknown error.");
                InvokeReloadFailed(tableName, exception);
            };

            watcher.EnableRaisingEvents = true;

            lock (_gate)
            {
                if (_disposed)
                {
                    watcher.Dispose();
                    return;
                }

                _watchers.Add(watcher);
            }
        }

        private void ScheduleReload(string tableName)
        {
            CancellationTokenSource reloadTokenSource;
            CancellationTokenSource? previousTokenSource = null;

            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                _reloadTokens.TryGetValue(tableName, out previousTokenSource);
                reloadTokenSource = CancellationTokenSource.CreateLinkedTokenSource(_sessionCts.Token);
                _reloadTokens[tableName] = reloadTokenSource;
                _activeReloadTasks++;
            }

            if (previousTokenSource is not null)
            {
                try
                {
                    // 仅触发取消；旧任务的 finally 独占 Dispose，消除并发释放竞态。
                    previousTokenSource.Cancel();
                }
                catch (ObjectDisposedException)
                {
                    // 旧任务可能已在锁外完成并释放令牌。
                }
            }

            // The body observes reload cancellation; its finally must still run if cancellation wins before scheduling.
            _ = Task.Run(() => RunDebouncedReloadAsync(tableName, reloadTokenSource), CancellationToken.None);
        }

        private async Task RunDebouncedReloadAsync(string tableName, CancellationTokenSource reloadTokenSource)
        {
            try
            {
                await Task.Delay(_debounceDelay, reloadTokenSource.Token).ConfigureAwait(false);
                await ReloadTableAsync(tableName, reloadTokenSource.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (reloadTokenSource.IsCancellationRequested)
            {
                // 新事件会替换旧任务；取消属于正常防抖行为。
            }
            catch (Exception exception)
            {
                InvokeReloadFailed(tableName, exception);
            }
            finally
            {
                CompleteReloadTask(tableName, reloadTokenSource);
            }
        }

        private void CompleteReloadTask(string tableName, CancellationTokenSource reloadTokenSource)
        {
            lock (_gate)
            {
                if (_reloadTokens.TryGetValue(tableName, out var currentTokenSource) &&
                    ReferenceEquals(currentTokenSource, reloadTokenSource))
                {
                    _reloadTokens.Remove(tableName);
                }
            }

            reloadTokenSource.Dispose();
            ReleaseActiveTaskAndMaybeDisposeSession();
        }

        private async Task ReloadTableAsync(string tableName, CancellationToken cancellationToken)
        {
            if (!_registrations.ContainsKey(tableName))
            {
                return;
            }

            var gateAcquired = false;
            try
            {
                await _reloadGate.WaitAsync(cancellationToken).ConfigureAwait(false);
                gateAcquired = true;
                cancellationToken.ThrowIfCancellationRequested();

                var affectedTableNames = GetAffectedTableNames(tableName);
                var loadedTables = new List<YamlTableLoadResult>(affectedTableNames.Count);

                // 目标表变更可能让依赖它的表立即失效，因此热重载需要按受影响闭包整体重验并整体提交。
                foreach (var affectedTableName in affectedTableNames)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    loadedTables.Add(
                        await _registrations[affectedTableName].LoadAsync(_rootPath, _deserializer, cancellationToken)
                            .ConfigureAwait(false));
                }

                CrossTableReferenceValidator.Validate(_registry, loadedTables);

                foreach (var loadedTable in loadedTables)
                {
                    loadedTable.Register(_registry);
                    _dependenciesByTable[loadedTable.Name] = loadedTable.ReferencedTableNames;
                }

                InvokeReloaded(tableName);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // 防抖替换或会话关闭导致的取消不应视为错误。
            }
            catch (Exception exception)
            {
                InvokeReloadFailed(tableName, exception);
            }
            finally
            {
                if (gateAcquired)
                {
                    try
                    {
                        _reloadGate.Release();
                    }
                    catch (Exception exception)
                    {
                        InvokeReloadFailed(tableName, exception);
                    }
                }
            }
        }

        private IReadOnlyCollection<string> GetAffectedTableNames(string changedTableName)
        {
            var affectedTableNames = new HashSet<string>(StringComparer.Ordinal)
            {
                changedTableName,
            };
            var pendingTableNames = new Queue<string>();
            pendingTableNames.Enqueue(changedTableName);

            while (pendingTableNames.Count > 0)
            {
                var currentTableName = pendingTableNames.Dequeue();

                foreach (var dependency in _dependenciesByTable)
                {
                    if (!ContainsDependency(dependency.Value, currentTableName))
                    {
                        continue;
                    }

                    if (affectedTableNames.Add(dependency.Key))
                    {
                        pendingTableNames.Enqueue(dependency.Key);
                    }
                }
            }

            return [.. affectedTableNames.Order(StringComparer.Ordinal)];
        }

        private static bool ContainsDependency(
            IReadOnlyCollection<string> dependencies,
            string tableName)
        {
            return dependencies.Any(
                dependency => string.Equals(dependency, tableName, StringComparison.Ordinal));
        }

        private void InvokeReloaded(string tableName)
        {
            if (_onTableReloaded == null)
            {
                return;
            }

            try
            {
                _onTableReloaded(tableName);
            }
            catch
            {
                // 诊断回调不应反向破坏热重载流程。
            }
        }

        private void InvokeReloadFailed(string tableName, Exception exception)
        {
            if (_onTableReloadFailed == null)
            {
                return;
            }

            try
            {
                _onTableReloadFailed(tableName, exception);
            }
            catch
            {
                // 诊断回调不应反向破坏热重载流程。
            }
        }
    }
}
