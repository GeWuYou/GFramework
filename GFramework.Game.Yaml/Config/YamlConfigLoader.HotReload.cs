// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Globalization;
using System.Threading;
using GFramework.Core.Abstractions.Events;
using GFramework.Game.Abstractions.Config;
using YamlDotNet.Serialization.NamingConventions;
using YamlDotNet.Serialization;

namespace GFramework.Game.Yaml.Config;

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
    ///     获取指定热重载会话当前持有的 <see cref="FileSystemWatcher" /> 实例数量，供测试验证按根目录复用的监听策略。
    /// </summary>
    /// <param name="session">热重载会话实例。</param>
    /// <returns>活跃的文件系统监听器数量；非热重载会话返回 0。</returns>
    internal static int GetHotReloadWatcherCount(IDisposable session)
    {
        return session is HotReloadSession hotReloadSession
            ? hotReloadSession.WatcherCount
            : 0;
    }

    /// <summary>
    ///     封装开发期热重载所需的文件监听与按表重载逻辑。
    ///     该会话只影响通过当前加载器注册的表，不尝试接管注册表中的其他来源数据。
    /// </summary>
    private sealed class HotReloadSession : IDisposable
    {
        private static readonly StringComparer PathComparer =
            OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

        private static readonly StringComparison PathComparison =
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        private readonly TimeSpan _debounceDelay;

        private readonly Dictionary<string, IReadOnlyCollection<string>> _dependenciesByTable =
            new(StringComparer.Ordinal);

        private readonly IDeserializer _deserializer;
        private readonly IReadOnlyFileProvider _fileProvider;
        private readonly Lock _gate = new();
        private readonly string _normalizedRootPath;
        private readonly Action<string>? _onTableReloaded;
        private readonly Action<string, Exception>? _onTableReloadFailed;
        private readonly Dictionary<string, IYamlTableRegistration> _registrations = new(StringComparer.Ordinal);
        private readonly IConfigRegistry _registry;
        // 使用会话级串行门保护跨表依赖图读写与整批重验提交，避免多表并发重载破坏 _dependenciesByTable 与注册表一致性。
        private readonly SemaphoreSlim _reloadGate = new(1, 1);
        private readonly CancellationTokenSource _sessionCts = new();
        private readonly Dictionary<string, CancellationTokenSource> _reloadTokens = new(StringComparer.Ordinal);
        private readonly string _rootPath;
        private readonly Dictionary<string, List<string>> _tablesByConfigDirectory = new(PathComparer);
        private readonly Dictionary<string, List<string>> _tablesBySchemaFile = new(PathComparer);
        private readonly List<FileSystemWatcher> _watchers = [];
        private int _activeReloadTasks;
        private bool _disposed;
        private TaskCompletionSource? _drainCompletion;
        private bool _reloadGateDisposed;

        /// <summary>
        ///     初始化一个热重载会话并立即开始监听文件变更。
        /// </summary>
        /// <param name="rootPath">配置根目录。</param>
        /// <param name="fileProvider">只读文件提供器。</param>
        /// <param name="deserializer">YAML 反序列化器。</param>
        /// <param name="registry">要更新的配置注册表。</param>
        /// <param name="registrations">已注册的配置表定义。</param>
        /// <param name="initialDependencies">最近一次成功加载后记录下来的跨表依赖图。</param>
        /// <param name="onTableReloaded">单表重载成功回调。</param>
        /// <param name="onTableReloadFailed">单表重载失败回调。</param>
        /// <param name="debounceDelay">监听事件防抖延迟。</param>
        public HotReloadSession(
            string rootPath,
            IReadOnlyFileProvider fileProvider,
            IDeserializer deserializer,
            IConfigRegistry registry,
            IEnumerable<IYamlTableRegistration> registrations,
            IReadOnlyDictionary<string, IReadOnlyCollection<string>> initialDependencies,
            Action<string>? onTableReloaded,
            Action<string, Exception>? onTableReloadFailed,
            TimeSpan debounceDelay)
        {
            ArgumentNullException.ThrowIfNull(rootPath);
            ArgumentNullException.ThrowIfNull(fileProvider);
            ArgumentNullException.ThrowIfNull(deserializer);
            ArgumentNullException.ThrowIfNull(registry);
            ArgumentNullException.ThrowIfNull(registrations);
            ArgumentNullException.ThrowIfNull(initialDependencies);

            _rootPath = rootPath;
            _fileProvider = fileProvider;
            _normalizedRootPath = NormalizePath(rootPath);
            _deserializer = deserializer;
            _registry = registry;
            _onTableReloaded = onTableReloaded;
            _onTableReloadFailed = onTableReloadFailed;
            _debounceDelay = debounceDelay;

            var rootWatchedTables = new HashSet<string>(StringComparer.Ordinal);
            var externalWatchDirectories = new Dictionary<string, HashSet<string>>(PathComparer);

            foreach (var registration in registrations)
            {
                _registrations.Add(registration.Name, registration);
                _dependenciesByTable[registration.Name] =
                    initialDependencies.TryGetValue(registration.Name, out var dependencies)
                        ? dependencies
                        : [];
                IndexWatchTargets(registration, rootWatchedTables, externalWatchDirectories);
            }

            CreateConsolidatedWatchers(rootWatchedTables, externalWatchDirectories);
        }

        /// <summary>
        ///     获取当前活跃的文件系统监听器数量。
        /// </summary>
        internal int WatcherCount
        {
            get
            {
                lock (_gate)
                {
                    return _watchers.Count;
                }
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


        private void IndexWatchTargets(
            IYamlTableRegistration registration,
            HashSet<string> rootWatchedTables,
            Dictionary<string, HashSet<string>> externalWatchDirectories)
        {
            var configDirectoryPath = NormalizePath(Path.Combine(_rootPath, registration.RelativePath));
            AddPathMapping(_tablesByConfigDirectory, configDirectoryPath, registration.Name);
            RegisterWatchDirectory(configDirectoryPath, registration.Name, rootWatchedTables, externalWatchDirectories);

            if (string.IsNullOrEmpty(registration.SchemaRelativePath))
            {
                return;
            }

            var schemaFullPath = NormalizePath(Path.Combine(_rootPath, registration.SchemaRelativePath));
            AddPathMapping(_tablesBySchemaFile, schemaFullPath, registration.Name);
            var schemaDirectoryPath = Path.GetDirectoryName(schemaFullPath);
            var normalizedSchemaDirectory = string.IsNullOrWhiteSpace(schemaDirectoryPath)
                ? _normalizedRootPath
                : NormalizePath(schemaDirectoryPath);
            RegisterWatchDirectory(
                normalizedSchemaDirectory,
                registration.Name,
                rootWatchedTables,
                externalWatchDirectories);
        }

        private void RegisterWatchDirectory(
            string directoryPath,
            string tableName,
            HashSet<string> rootWatchedTables,
            Dictionary<string, HashSet<string>> externalWatchDirectories)
        {
            if (IsPathUnderRoot(directoryPath, _normalizedRootPath))
            {
                rootWatchedTables.Add(tableName);
                return;
            }

            if (!externalWatchDirectories.TryGetValue(directoryPath, out var tables))
            {
                tables = new HashSet<string>(StringComparer.Ordinal);
                externalWatchDirectories.Add(directoryPath, tables);
            }

            tables.Add(tableName);
        }

        private void CreateConsolidatedWatchers(
            HashSet<string> rootWatchedTables,
            Dictionary<string, HashSet<string>> externalWatchDirectories)
        {
            // 按根目录合并单个递归监听器，避免多配置表场景在 Linux 上耗尽 fs.inotify.max_user_instances。
            if (rootWatchedTables.Count > 0)
            {
                AddWatcher(
                    _normalizedRootPath,
                    includeSubdirectories: true,
                    [.. rootWatchedTables.Order(StringComparer.Ordinal)]);
            }

            foreach (var (directoryPath, tables) in externalWatchDirectories)
            {
                AddWatcher(
                    directoryPath,
                    includeSubdirectories: false,
                    [.. tables.Order(StringComparer.Ordinal)]);
            }
        }

        private void AddWatcher(
            string directoryPath,
            bool includeSubdirectories,
            IReadOnlyList<string> watchedTables)
        {
            if (!Directory.Exists(directoryPath))
            {
                return;
            }

            var watcher = new FileSystemWatcher(directoryPath)
            {
                IncludeSubdirectories = includeSubdirectories,
                NotifyFilter = NotifyFilters.FileName |
                               NotifyFilters.LastWrite |
                               NotifyFilters.Size |
                               NotifyFilters.CreationTime |
                               NotifyFilters.DirectoryName,
            };

            watcher.Changed += (_, eventArgs) => HandleFileSystemEvent(eventArgs.FullPath);
            watcher.Created += (_, eventArgs) => HandleFileSystemEvent(eventArgs.FullPath);
            watcher.Deleted += (_, eventArgs) => HandleFileSystemEvent(eventArgs.FullPath);
            watcher.Renamed += (_, eventArgs) => HandleRenamedEvent(eventArgs.OldFullPath, eventArgs.FullPath);
            watcher.Error += (_, eventArgs) =>
            {
                var exception = eventArgs.GetException() ?? new InvalidOperationException(
                    $"Hot reload watcher for directory '{directoryPath}' encountered an unknown error.");
                foreach (var tableName in watchedTables)
                {
                    InvokeReloadFailed(tableName, exception);
                }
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

        private void HandleFileSystemEvent(string? fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath))
            {
                return;
            }

            var matchedTables = new HashSet<string>(StringComparer.Ordinal);
            CollectMatchingTables(fullPath, matchedTables);
            foreach (var tableName in matchedTables)
            {
                ScheduleReload(tableName);
            }
        }

        private void HandleRenamedEvent(string? oldFullPath, string? fullPath)
        {
            var matchedTables = new HashSet<string>(StringComparer.Ordinal);
            if (!string.IsNullOrWhiteSpace(oldFullPath))
            {
                CollectMatchingTables(oldFullPath, matchedTables);
            }

            if (!string.IsNullOrWhiteSpace(fullPath))
            {
                CollectMatchingTables(fullPath, matchedTables);
            }

            foreach (var tableName in matchedTables)
            {
                ScheduleReload(tableName);
            }
        }

        private void CollectMatchingTables(string fullPath, HashSet<string> matchedTables)
        {
            var normalizedFilePath = NormalizePath(fullPath);
            if (_tablesBySchemaFile.TryGetValue(normalizedFilePath, out var schemaTables))
            {
                foreach (var tableName in schemaTables)
                {
                    matchedTables.Add(tableName);
                }
            }

            if (!IsYamlFile(normalizedFilePath))
            {
                return;
            }

            var parentDirectory = Path.GetDirectoryName(normalizedFilePath);
            if (string.IsNullOrWhiteSpace(parentDirectory))
            {
                return;
            }

            if (_tablesByConfigDirectory.TryGetValue(NormalizePath(parentDirectory), out var configTables))
            {
                foreach (var tableName in configTables)
                {
                    matchedTables.Add(tableName);
                }
            }
        }

        private static void AddPathMapping(
            Dictionary<string, List<string>> map,
            string key,
            string tableName)
        {
            if (!map.TryGetValue(key, out var tables))
            {
                tables = [];
                map.Add(key, tables);
            }

            tables.Add(tableName);
        }

        private static bool IsYamlFile(string path)
        {
            return path.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase) ||
                   path.EndsWith(".yml", StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizePath(string path)
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }

        private static bool IsPathUnderRoot(string candidatePath, string normalizedRootPath)
        {
            if (string.Equals(candidatePath, normalizedRootPath, PathComparison))
            {
                return true;
            }

            var rootWithSeparator = normalizedRootPath.EndsWith(Path.DirectorySeparatorChar)
                ? normalizedRootPath
                : normalizedRootPath + Path.DirectorySeparatorChar;
            return candidatePath.StartsWith(rootWithSeparator, PathComparison);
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
            List<string>? reloadedTableNames = null;
            Exception? reloadFailure = null;
            try
            {
                await _reloadGate.WaitAsync(cancellationToken).ConfigureAwait(false);
                gateAcquired = true;
                cancellationToken.ThrowIfCancellationRequested();

                reloadedTableNames = await ReloadAffectedTablesLockedAsync(tableName, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // 防抖替换或会话关闭导致的取消不应视为错误。
            }
            catch (Exception exception)
            {
                reloadFailure = exception;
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
                        reloadFailure ??= exception;
                    }
                }
            }

            // 在释放 _reloadGate 后再通知调用方，避免回调重入死锁，并通知全部受影响的依赖表。
            if (reloadedTableNames is not null)
            {
                foreach (var reloadedTableName in reloadedTableNames)
                {
                    InvokeReloaded(reloadedTableName);
                }
            }
            else if (reloadFailure is not null)
            {
                InvokeReloadFailed(tableName, reloadFailure);
            }
        }

        private async Task<List<string>> ReloadAffectedTablesLockedAsync(
            string tableName,
            CancellationToken cancellationToken)
        {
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

            var notifiedTables = new List<string>(loadedTables.Count) { tableName };
            foreach (var loadedTable in loadedTables)
            {
                if (!string.Equals(loadedTable.Name, tableName, StringComparison.Ordinal))
                {
                    notifiedTables.Add(loadedTable.Name);
                }
            }

            return notifiedTables;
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
