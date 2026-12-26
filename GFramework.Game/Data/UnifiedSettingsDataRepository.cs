// Copyright (c) 2026 GeWuYou
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// 
//     http://www.apache.org/licenses/LICENSE-2.0
// 
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System.Collections.Concurrent;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;
using GFramework.Core.Events;
using GFramework.Game.Abstractions.Data.Events;
using GFramework.Game.Abstractions.Data;
using Microsoft.Extensions.Logging;

namespace GFramework.Game.Data;

/// <summary>
///     使用单一文件存储所有设置数据的仓库实现。
/// </summary>
/// <remarks>
///     该仓库通过内存缓存聚合所有设置 section，并在公开的保存或删除操作发生时整文件回写。
///     虽然底层不是“一项一个文件”，但它仍遵循 <see cref="DataRepositoryOptions" /> 定义的统一契约：
///     启用自动备份时，覆盖写入前会为整个统一文件创建单份备份；批量保存只发出批量事件，不重复发出单项保存事件。
/// </remarks>
/// <param name="storage">The host-owned backing store.</param>
/// <param name="serializer">Explicit runtime type serialization for registered sections.</param>
/// <param name="options">Backup and notification policy.</param>
/// <param name="fileName">The unified settings file name.</param>
/// <param name="publishEvent">Observation callback; failures never change completed persistence.</param>
/// <param name="observerLogger">Notification diagnostics; defaults to Trace.</param>
public class UnifiedSettingsDataRepository(
    IStorage storage,
    IRuntimeTypeSerializer serializer,
    DataRepositoryOptions? options = null,
    string fileName = "settings.json",
    Action<object>? publishEvent = null, ILogger? observerLogger = null)
    : ISettingsDataRepository, IDisposable
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private readonly DataRepositoryOptions _options = options ?? new DataRepositoryOptions();
    private readonly ConcurrentDictionary<string, Type> _typeRegistry = new(StringComparer.Ordinal);
    private volatile UnifiedSettingsFile? _file;
    private volatile bool _loaded;
    private volatile bool _readOnlyLatched;
    private volatile bool _skipNextEmptyBackup;
    private Exception? _lastLoadFailure;
    private int _disposed;
    private readonly IRuntimeTypeSerializer _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
    private readonly IStorage _storage = storage ?? throw new ArgumentNullException(nameof(storage));

    /// <summary>
    ///     获取当前仓库是否因损坏加载而处于只读保护锁存状态。
    /// </summary>
    /// <remarks>
    ///     处于锁存状态期间，<see cref="SaveAsync{T}" />、<see cref="SaveAllAsync" /> 与 <see cref="DeleteAsync" />
    ///     均会抛出 <see cref="InvalidOperationException" />，且不会修改内存缓存或覆写底层存储文件，
    ///     直至调用方显式调用 <see cref="ClearReadOnlyLatch" />。
    ///     属性读取为线程安全的易失读。
    /// </remarks>
    public bool IsReadOnlyLatched => _readOnlyLatched;

    /// <summary>
    ///     获取触发只读保护锁存时的最近一次加载异常；未触发或已通过 <see cref="ClearReadOnlyLatch" /> 清除时为 <see langword="null" />。
    /// </summary>
    /// <remarks>
    ///     属性读取为线程安全的易失读，并在仓库内部互斥锁保护下与 <see cref="IsReadOnlyLatched" /> 同步更新。
    /// </remarks>
    public Exception? LastLoadFailure => Volatile.Read(ref _lastLoadFailure);

    /// <summary>
    ///     在仓库内部互斥锁保护下显式解除只读保护锁存，允许后续保存与删除重新落盘。
    /// </summary>
    /// <param name="reloadFromStorage">
    ///     为 <see langword="true" />（默认）时清空内存缓存使下次读写从存储重新加载（适用于用户已手工修复磁盘文件）；
    ///     为 <see langword="false" /> 时保留当前内存快照并允许用新设置覆写磁盘（适用于玩家确认重置设置，同时避免空快照覆盖已有备份）。
    /// </param>
    /// <remarks>
    ///     该方法会同步获取仓库内部互斥信号量以串行化锁存状态与内存缓存的重置，确保不会与并发加载、保存或删除操作产生竞态。
    /// </remarks>
    /// <exception cref="ObjectDisposedException">当前仓库实例已释放时抛出。</exception>
    public void ClearReadOnlyLatch(bool reloadFromStorage = true)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        _lock.Wait();
        try
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
            _readOnlyLatched = false;
            Volatile.Write(ref _lastLoadFailure, null);
            if (reloadFromStorage)
            {
                _loaded = false;
                _file = null;
                _skipNextEmptyBackup = false;
            }
            else
            {
                _skipNextEmptyBackup = true;
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    ///     释放仓库持有的异步互斥信号量。
    /// </summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    ///     释放受托管资源。
    /// </summary>
    /// <param name="disposing">为 <see langword="true" /> 时释放同步原语。</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing && Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            _lock.Dispose();
        }
    }

    private IStorage Storage => _storage;

    private IRuntimeTypeSerializer Serializer => _serializer;

    private string UnifiedKey => GetUnifiedKey();

    // =========================
    // IDataRepository
    // =========================

    /// <summary>
    ///     异步加载指定位置的数据
    /// </summary>
    /// <typeparam name="T">数据类型，必须继承自IData接口</typeparam>
    /// <param name="location">数据位置信息</param>
    /// <returns>加载的数据对象</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    public async Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken = default)
        where T : class, IData, new()
    {
        cancellationToken.ThrowIfCancellationRequested();
        var currentFile = await EnsureLoadedAsync(cancellationToken).ConfigureAwait(false);
        var key = location.Key;
        T result;
        if (currentFile.Sections.TryGetValue(key, out var raw))
        {
            try
            {
                result = Serializer.Deserialize<T>(raw);
            }
            catch (Exception ex) when (_options.LatchReadOnlyOnCorruptLoad && ex is not OperationCanceledException)
            {
                await LatchReadOnlyAsync(ex).ConfigureAwait(false);
                result = new T();
            }
        }
        else
        {
            result = new T();
        }

        if (_options.EnableEvents)
            ObserverNotification.Notify(publishEvent, (object)new DataLoadedEvent<T>(result), observerLogger);
        return result;
    }

    /// <summary>
    ///     异步保存数据到指定位置
    /// </summary>
    /// <typeparam name="T">数据类型，必须继承自IData接口</typeparam>
    /// <param name="location">数据位置信息</param>
    /// <param name="data">要保存的数据对象</param>
    /// <returns>异步操作任务</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    public async Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken = default)
        where T : class, IData
    {
        cancellationToken.ThrowIfCancellationRequested();
        await MutateAndPersistAsync(file => file.Sections[location.Key] = Serializer.Serialize(data), cancellationToken)
            .ConfigureAwait(false);

        if (_options.EnableEvents)
        {
            ObserverNotification.Notify(publishEvent, (object)new DataSavedEvent<T>(data), observerLogger);
        }
    }

    /// <summary>
    ///     检查指定位置的数据是否存在
    /// </summary>
    /// <param name="location">数据位置信息</param>
    /// <returns>如果数据存在则返回true，否则返回false</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    public async Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var currentFile = await EnsureLoadedAsync(cancellationToken).ConfigureAwait(false);
        return currentFile.Sections.ContainsKey(location.Key);
    }

    /// <summary>
    ///     删除指定位置的数据
    /// </summary>
    /// <param name="location">数据位置信息</param>
    /// <returns>异步操作任务</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    public async Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var removed = false;

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentFile = await EnsureLoadedLockedAsync(cancellationToken).ConfigureAwait(false);
            var nextFile = CloneFile(currentFile);
            removed = nextFile.Sections.Remove(location.Key);
            if (!removed)
            {
                return;
            }

            await WriteUnifiedFileCoreAsync(currentFile, nextFile).ConfigureAwait(false);
            _file = nextFile;
        }
        finally
        {
            _lock.Release();
        }

        if (removed && _options.EnableEvents)
        {
            ObserverNotification.Notify(publishEvent, (object)new DataDeletedEvent(location), observerLogger);
        }
    }

    /// <summary>
    ///     批量保存多个数据项到存储
    /// </summary>
    /// <param name="dataList">包含数据位置和数据对象的枚举集合</param>
    /// <returns>异步操作任务</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    public async Task SaveAllAsync(
        IEnumerable<(IDataLocation location, IData data)> dataList, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var valueTuples = dataList.ToList();

        await MutateAndPersistAsync(file =>
            {
                foreach (var (location, data) in valueTuples)
                {
                    file.Sections[location.Key] = Serializer.Serialize(data);
                }
            }, cancellationToken)
            .ConfigureAwait(false);

        if (_options.EnableEvents)
            ObserverNotification.Notify(publishEvent, (object)new DataBatchSavedEvent(valueTuples), observerLogger);
    }

    /// <summary>
    ///     加载所有存储的数据项
    /// </summary>
    /// <returns>包含所有数据项的字典，键为数据位置键，值为数据对象</returns>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    public async Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var currentFile = await EnsureLoadedAsync(cancellationToken).ConfigureAwait(false);

        var result = new Dictionary<string, IData>(StringComparer.Ordinal);

        foreach (var (key, raw) in currentFile.Sections)
        {
            if (!_typeRegistry.TryGetValue(key, out var type))
                continue;

            try
            {
                var data = (IData)Serializer.Deserialize(raw, type);
                result[key] = data;
            }
            catch (Exception ex) when (_options.LatchReadOnlyOnCorruptLoad && ex is not OperationCanceledException)
            {
                await LatchReadOnlyAsync(ex).ConfigureAwait(false);
            }
        }

        return result;
    }

    /// <summary>
    ///     注册数据类型到类型注册表中
    /// </summary>
    /// <param name="location">数据位置信息，用于获取键值</param>
    /// <param name="type">数据类型</param>
    public void RegisterDataType(IDataLocation location, Type type)
    {
        _typeRegistry[location.Key] = type;
    }


    // =========================
    // Internals
    // =========================

    /// <summary>
    ///     确保数据已从存储中加载到缓存，并返回当前已提交快照的本地引用。
    /// </summary>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    /// <returns>当前统一设置文件快照。</returns>
    private async Task<UnifiedSettingsFile> EnsureLoadedAsync(CancellationToken cancellationToken)
    {
        var existing = _file;
        if (_loaded && existing is not null)
        {
            return existing;
        }

        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await EnsureLoadedLockedAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    ///     在调用方已持有 <see cref="_lock" /> 的前提下确保统一文件已加载。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>当前统一设置文件快照。</returns>
    private async Task<UnifiedSettingsFile> EnsureLoadedLockedAsync(CancellationToken cancellationToken)
    {
        if (_loaded && _file is not null)
        {
            return _file;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var key = UnifiedKey;
        UnifiedSettingsFile? resolved = null;

        if (await Storage.ExistsAsync(key).ConfigureAwait(false))
        {
            try
            {
                resolved = await ReadPrimaryOrBackupAsync(key).ConfigureAwait(false);
            }
            catch (Exception ex) when (_options.LatchReadOnlyOnCorruptLoad && ex is not OperationCanceledException)
            {
                Volatile.Write(ref _lastLoadFailure, ex);
                _readOnlyLatched = true;
                resolved = new UnifiedSettingsFile { Version = 1 };
            }
        }
        else if (_options.AutoBackup)
        {
            resolved = await TryReadValidBackupAsync(key, latchOnCorrupt: _options.LatchReadOnlyOnCorruptLoad)
                .ConfigureAwait(false);
        }

        var loadedFile = resolved ?? new UnifiedSettingsFile { Version = 1 };
        _file = loadedFile;
        _loaded = true;
        return loadedFile;
    }

    private async Task LatchReadOnlyAsync(Exception failure)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        await _lock.WaitAsync(CancellationToken.None).ConfigureAwait(false);
        try
        {
            Volatile.Write(ref _lastLoadFailure, failure);
            _readOnlyLatched = true;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<UnifiedSettingsFile?> ReadPrimaryOrBackupAsync(string primaryKey)
    {
        try
        {
            var loaded = await Storage.ReadAsync<UnifiedSettingsFile>(primaryKey).ConfigureAwait(false);
            if (loaded is null)
            {
                return _options.AutoBackup ? await TryReadValidBackupAsync(primaryKey).ConfigureAwait(false) : null;
            }

            if (loaded.Sections is null)
            {
                throw new InvalidDataException($"Unified settings file '{primaryKey}' contains a null Sections map.");
            }

            return CloneFile(loaded);
        }
        catch when (_options.AutoBackup)
        {
            var backup = await TryReadValidBackupAsync(primaryKey).ConfigureAwait(false);
            if (backup is not null)
            {
                return backup;
            }

            throw;
        }
    }

    private async Task<UnifiedSettingsFile?> TryReadValidBackupAsync(string primaryKey, bool latchOnCorrupt = false)
    {
        var backupKey = $"{primaryKey}.backup";
        if (!await Storage.ExistsAsync(backupKey).ConfigureAwait(false))
        {
            return null;
        }

        try
        {
            var backup = await Storage.ReadAsync<UnifiedSettingsFile>(backupKey).ConfigureAwait(false);
            if (backup?.Sections is null)
            {
                if (latchOnCorrupt)
                {
                    Volatile.Write(
                        ref _lastLoadFailure,
                        new InvalidDataException($"Unified settings backup file '{backupKey}' contains a null Sections map."));
                    _readOnlyLatched = true;
                }

                return null;
            }

            return CloneFile(backup);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (latchOnCorrupt)
            {
                Volatile.Write(ref _lastLoadFailure, ex);
                _readOnlyLatched = true;
            }

            return null;
        }
    }


    /// <summary>
    ///     将缓存中的所有数据保存到统一文件
    /// </summary>
    /// <param name="cancellationToken">Cancels admission and cancellable waits; accepted writes and cleanup are awaited to completion.</param>
    /// <param name="mutation">Builds the next uncommitted settings snapshot while holding the commit gate.</param>
    private async Task MutateAndPersistAsync(Action<UnifiedSettingsFile> mutation, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentFile = await EnsureLoadedLockedAsync(cancellationToken).ConfigureAwait(false);
            var nextFile = CloneFile(currentFile);

            // 先在副本上计算“下一份已提交状态”，只有底层持久化成功后才交换缓存，
            // 这样即使备份或写入失败，也不会把未提交修改留在内存快照里。
            mutation(nextFile);
            await WriteUnifiedFileCoreAsync(currentFile, nextFile).ConfigureAwait(false);
            _file = nextFile;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    ///     将当前缓存快照写回底层存储，并在需要时创建整个文件的备份。
    /// </summary>
    /// <remarks>
    ///     该方法要求调用方已经持有 <see cref="_lock" />，以保证“读取当前快照 -> 写入备份 -> 提交新快照”的原子提交顺序。
    ///     只有在该方法成功返回后，调用方才应交换内存中的 <see cref="_file" /> 引用。
    /// </remarks>
    /// <param name="currentFile">当前已提交的统一文件快照。</param>
    /// <param name="nextFile">即将提交的新统一文件快照。</param>
    private async Task WriteUnifiedFileCoreAsync(UnifiedSettingsFile currentFile, UnifiedSettingsFile nextFile)
    {
        if (_readOnlyLatched)
        {
            throw new InvalidOperationException(
                "Unified settings repository is read-only latched after a corrupt load. Call ClearReadOnlyLatch() before persisting changes.");
        }

        var skipEmptyBackup = _skipNextEmptyBackup && currentFile.Sections.Count == 0;
        if (_options.AutoBackup && !skipEmptyBackup && await Storage.ExistsAsync(UnifiedKey).ConfigureAwait(false))
        {
            var backupKey = $"{UnifiedKey}.backup";
            await Storage.WriteAsync(backupKey, currentFile).ConfigureAwait(false);
        }

        await Storage.WriteAsync(UnifiedKey, nextFile).ConfigureAwait(false);
        _skipNextEmptyBackup = false;
    }

    /// <summary>
    ///     复制当前统一文件快照，确保未提交修改不会污染内存中的已提交状态。
    /// </summary>
    /// <param name="source">要复制的统一文件快照。</param>
    /// <returns>包含独立 section 映射副本的新快照。</returns>
    private static UnifiedSettingsFile CloneFile(UnifiedSettingsFile source)
    {
        ArgumentNullException.ThrowIfNull(source);

        // 反序列化后的运行时类型可能只是 IDictionary 实现；若底层仍是 Dictionary，则保留其 comparer。
        // 若 comparer 已因接口抽象而不可恢复，则显式回退到 Ordinal，避免让默认 comparer 语义继续隐式存在。
        var sections = source.Sections is Dictionary<string, string> dictionary
            ? new Dictionary<string, string>(dictionary, dictionary.Comparer)
            : new Dictionary<string, string>(source.Sections, StringComparer.Ordinal);

        return new UnifiedSettingsFile
        {
            Version = source.Version,
            Sections = sections,
        };
    }

    /// <summary>
    ///     获取统一文件的存储键名。
    /// </summary>
    /// <returns>完整的存储键名。</returns>
    protected virtual string GetUnifiedKey()
    {
        return string.IsNullOrEmpty(_options.BasePath) ? fileName : $"{_options.BasePath}/{fileName}";
    }
}
