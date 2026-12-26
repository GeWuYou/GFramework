// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Serializer;
using GFramework.Core.Abstractions.Storage;
using GFramework.Game.Abstractions.Storage;
using GameInMemoryStorage = GFramework.Game.Storage.InMemoryStorage;

namespace GFramework.Testing.Storage;

/// <summary>
///     Deterministic, thread-safe in-memory test double implementing <see cref="IStorage" />,
///     <see cref="IStorageBackup" />, and <see cref="IExclusiveSnapshotStorage" /> with fault-injection hooks,
///     operation recording, and raw byte seeding for save/load failure tests.
/// </summary>
/// <param name="serializer">
///     Optional <see cref="ISerializer" /> used by typed <c>Read</c>, <c>Write</c>, and
///     <see cref="DeserializeSnapshot{T}" /> calls. May be <see langword="null" /> when only raw snapshot APIs are used.
/// </param>
/// <remarks>
///     Storage semantics (key normalization, <c>user://</c> scheme preservation, path-traversal rejection, and virtual
///     directories) delegate directly to <see cref="GameInMemoryStorage" /> so test behavior stays aligned with runtime
///     storage contracts.
/// </remarks>
public sealed class InMemoryStorage(ISerializer? serializer = null) : IStorage, IStorageBackup, IExclusiveSnapshotStorage
{
    private readonly GameInMemoryStorage _inner = new(serializer);
    private readonly List<FaultRule> _faultRules = [];
    private readonly List<StorageOperationRecord> _operations = [];
#if NET9_0_OR_GREATER
    private readonly System.Threading.Lock _syncRoot = new();
#else
    private readonly object _syncRoot = new();
#endif
    private Func<StorageFaultContext, Exception?>? _faultInjector;

    /// <summary>
    ///     Gets or sets an optional custom fault-injection callback evaluated before every storage operation.
    ///     Returning a non-<see langword="null" /> <see cref="Exception" /> aborts the operation by throwing it.
    /// </summary>
    public Func<StorageFaultContext, Exception?>? FaultInjector
    {
        get
        {
            lock (_syncRoot)
            {
                return _faultInjector;
            }
        }
        set
        {
            lock (_syncRoot)
            {
                _faultInjector = value;
            }
        }
    }

    /// <summary>
    ///     Gets the number of stored entries currently present in memory.
    /// </summary>
    public int Count => _inner.Count;

    /// <summary>
    ///     Gets an immutable point-in-time snapshot of all recorded storage operations.
    /// </summary>
    public IReadOnlyList<StorageOperationRecord> Operations
    {
        get
        {
            lock (_syncRoot)
            {
                return [.. _operations];
            }
        }
    }

    /// <summary>
    ///     Schedules a one-shot fault that throws <paramref name="exception" /> on the next matching operation.
    /// </summary>
    /// <param name="operation">The operation kind to fail.</param>
    /// <param name="exception">The exception instance to throw.</param>
    /// <param name="keyFilter">Optional exact key or path filter (ordinal); <see langword="null" /> matches any key.</param>
    /// <exception cref="ArgumentNullException"><paramref name="exception" /> is <see langword="null" />.</exception>
    public void FailNext(StorageOperation operation, Exception exception, string? keyFilter = null)
    {
        ArgumentNullException.ThrowIfNull(exception);
        lock (_syncRoot)
        {
            _faultRules.Add(new FaultRule(operation, keyFilter, _ => exception, OneShot: true));
        }
    }

    /// <summary>
    ///     Schedules a persistent fault rule that throws <paramref name="exception" /> on every matching operation
    ///     until <see cref="ClearFaults" /> or <see cref="Reset" /> is called.
    /// </summary>
    /// <param name="operation">The operation kind to fail.</param>
    /// <param name="exception">The exception instance to throw.</param>
    /// <param name="keyFilter">Optional exact key or path filter (ordinal); <see langword="null" /> matches any key.</param>
    /// <exception cref="ArgumentNullException"><paramref name="exception" /> is <see langword="null" />.</exception>
    public void FailAll(StorageOperation operation, Exception exception, string? keyFilter = null)
    {
        ArgumentNullException.ThrowIfNull(exception);
        FailAll(operation, _ => exception, keyFilter);
    }

    /// <summary>
    ///     Schedules a persistent fault rule that invokes <paramref name="exceptionFactory" /> on every matching operation
    ///     until <see cref="ClearFaults" /> or <see cref="Reset" /> is called.
    /// </summary>
    /// <param name="operation">The operation kind to fail.</param>
    /// <param name="exceptionFactory">Factory producing the exception to throw.</param>
    /// <param name="keyFilter">Optional exact key or path filter (ordinal); <see langword="null" /> matches any key.</param>
    /// <exception cref="ArgumentNullException"><paramref name="exceptionFactory" /> is <see langword="null" />.</exception>
    public void FailAll(
        StorageOperation operation,
        Func<StorageFaultContext, Exception> exceptionFactory,
        string? keyFilter = null)
    {
        ArgumentNullException.ThrowIfNull(exceptionFactory);
        lock (_syncRoot)
        {
            _faultRules.Add(new FaultRule(operation, keyFilter, exceptionFactory, OneShot: false));
        }
    }

    /// <summary>
    ///     Removes all queued fault rules and clears <see cref="FaultInjector" />.
    /// </summary>
    public void ClearFaults()
    {
        lock (_syncRoot)
        {
            _faultRules.Clear();
            _faultInjector = null;
        }
    }

    /// <summary>
    ///     Returns the number of recorded invocations of <paramref name="operation" />.
    /// </summary>
    /// <param name="operation">The operation kind to count.</param>
    /// <returns>The number of recorded invocations matching <paramref name="operation" />.</returns>
    public int GetOperationCount(StorageOperation operation)
    {
        lock (_syncRoot)
        {
            var count = 0;
            for (var i = 0; i < _operations.Count; i++)
            {
                if (_operations[i].Operation == operation)
                {
                    count++;
                }
            }

            return count;
        }
    }

    /// <summary>
    ///     Clears the recorded operation log without modifying stored data or active fault rules.
    /// </summary>
    public void ClearOperations()
    {
        lock (_syncRoot)
        {
            _operations.Clear();
        }
    }

    /// <summary>
    ///     Seeds raw bytes directly into memory without triggering fault injection or recording an operation.
    /// </summary>
    /// <param name="key">Target storage key.</param>
    /// <param name="bytes">Raw bytes to store.</param>
    /// <exception cref="ArgumentNullException"><paramref name="bytes" /> is <see langword="null" />.</exception>
    public void SeedRawBytes(string key, byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        _inner.WriteSnapshotAsync(key, new StorageSnapshot(bytes)).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     Seeds UTF-8 text directly into memory without triggering fault injection or recording an operation.
    /// </summary>
    /// <param name="key">Target storage key.</param>
    /// <param name="text">UTF-8 text to store.</param>
    /// <exception cref="ArgumentNullException"><paramref name="text" /> is <see langword="null" />.</exception>
    public void SeedText(string key, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        SeedRawBytes(key, Encoding.UTF8.GetBytes(text));
    }

    /// <summary>
    ///     Inspects raw stored bytes for <paramref name="key" /> without triggering fault injection or recording an operation.
    /// </summary>
    /// <param name="key">Storage key to inspect.</param>
    /// <returns>A copy of the stored bytes, or <see langword="null" /> when the key does not exist.</returns>
    public byte[]? TryGetRawBytes(string key)
    {
        if (!_inner.Exists(key))
        {
            return null;
        }

        return _inner.ReadSnapshotAsync(key).GetAwaiter().GetResult().ToArray();
    }

    /// <summary>
    ///     Inspects UTF-8 decoded text for <paramref name="key" /> without triggering fault injection or recording an operation.
    /// </summary>
    /// <param name="key">Storage key to inspect.</param>
    /// <returns>The decoded text, or <see langword="null" /> when the key does not exist.</returns>
    public string? TryGetText(string key)
    {
        if (!_inner.Exists(key))
        {
            return null;
        }

        return _inner.ReadSnapshotAsync(key).GetAwaiter().GetResult().ReadText();
    }

    /// <summary>
    ///     Clears all stored entries and virtual directories while preserving fault rules and operation logs.
    /// </summary>
    public void Clear()
    {
        _inner.Clear();
    }

    /// <summary>
    ///     Clears all stored entries, virtual directories, recorded operations, and fault rules.
    /// </summary>
    public void Reset()
    {
        _inner.Clear();
        ClearOperations();
        ClearFaults();
    }

    /// <inheritdoc />
    public bool Exists(string key)
    {
        GuardAndRecord(StorageOperation.Exists, key, isAsync: false);
        return _inner.Exists(key);
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(string key)
    {
        GuardAndRecord(StorageOperation.Exists, key, isAsync: true);
        return _inner.ExistsAsync(key);
    }

    /// <inheritdoc />
    public T Read<T>(string key)
    {
        GuardAndRecord(StorageOperation.Read, key, isAsync: false);
        return _inner.Read<T>(key);
    }

    /// <inheritdoc />
    public T Read<T>(string key, T defaultValue)
    {
        GuardAndRecord(StorageOperation.Read, key, isAsync: false);
        return _inner.Read(key, defaultValue);
    }

    /// <inheritdoc />
    public Task<T> ReadAsync<T>(string key)
    {
        GuardAndRecord(StorageOperation.Read, key, isAsync: true);
        return _inner.ReadAsync<T>(key);
    }

    /// <inheritdoc />
    public void Write<T>(string key, T value)
    {
        GuardAndRecord(StorageOperation.Write, key, isAsync: false);
        _inner.Write(key, value);
    }

    /// <inheritdoc />
    public Task WriteAsync<T>(string key, T value)
    {
        GuardAndRecord(StorageOperation.Write, key, isAsync: true);
        return _inner.WriteAsync(key, value);
    }

    /// <inheritdoc />
    public void Delete(string key)
    {
        GuardAndRecord(StorageOperation.Delete, key, isAsync: false);
        _inner.Delete(key);
    }

    /// <inheritdoc />
    public Task DeleteAsync(string key)
    {
        GuardAndRecord(StorageOperation.Delete, key, isAsync: true);
        return _inner.DeleteAsync(key);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ListDirectoriesAsync(string path = "")
    {
        GuardAndRecord(StorageOperation.ListDirectories, path ?? string.Empty, isAsync: true);
        return _inner.ListDirectoriesAsync(path ?? string.Empty);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> ListFilesAsync(string path = "")
    {
        GuardAndRecord(StorageOperation.ListFiles, path ?? string.Empty, isAsync: true);
        return _inner.ListFilesAsync(path ?? string.Empty);
    }

    /// <inheritdoc />
    public Task<bool> DirectoryExistsAsync(string path)
    {
        GuardAndRecord(StorageOperation.DirectoryExists, path ?? string.Empty, isAsync: true);
        return _inner.DirectoryExistsAsync(path ?? string.Empty);
    }

    /// <inheritdoc />
    public Task CreateDirectoryAsync(string path)
    {
        GuardAndRecord(StorageOperation.CreateDirectory, path ?? string.Empty, isAsync: true);
        return _inner.CreateDirectoryAsync(path ?? string.Empty);
    }

    /// <inheritdoc />
    public Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        GuardAndRecord(StorageOperation.ReadSnapshot, key, isAsync: true);
        return _inner.ReadSnapshotAsync(key, cancellationToken);
    }

    /// <inheritdoc />
    public T DeserializeSnapshot<T>(StorageSnapshot snapshot)
    {
        GuardAndRecord(StorageOperation.DeserializeSnapshot, string.Empty, isAsync: false);
        return _inner.DeserializeSnapshot<T>(snapshot);
    }

    /// <inheritdoc />
    public Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        GuardAndRecord(StorageOperation.WriteSnapshot, key, isAsync: true);
        return _inner.WriteSnapshotAsync(key, snapshot, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> TryCreateSnapshotAsync(
        string key,
        StorageSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        GuardAndRecord(StorageOperation.TryCreateSnapshot, key, isAsync: true);
        return _inner.TryCreateSnapshotAsync(key, snapshot, cancellationToken);
    }

    private void GuardAndRecord(StorageOperation operation, string key, bool isAsync)
    {
        var safeKey = key ?? string.Empty;
        var context = new StorageFaultContext(operation, safeKey, isAsync);
        Func<StorageFaultContext, Exception?>? customInjector;

        Exception? injectedFault;
        lock (_syncRoot)
        {
            injectedFault = MatchRuleLocked(context);
            customInjector = injectedFault is null ? _faultInjector : null;
        }

        if (injectedFault is null && customInjector is not null)
        {
            injectedFault = customInjector(context);
        }

        lock (_syncRoot)
        {
            _operations.Add(new StorageOperationRecord(operation, safeKey, isAsync, injectedFault is not null));
        }

        if (injectedFault is not null)
        {
            throw injectedFault;
        }
    }

    private Exception? MatchRuleLocked(StorageFaultContext context)
    {
        for (var i = 0; i < _faultRules.Count; i++)
        {
            var rule = _faultRules[i];
            if (!rule.Matches(context))
            {
                continue;
            }

            if (rule.OneShot)
            {
                _faultRules.RemoveAt(i);
            }

            return rule.ExceptionFactory(context);
        }

        return null;
    }

    /// <summary>
    ///     Represents one registered fault-injection rule.
    /// </summary>
    private sealed record FaultRule(
        StorageOperation Operation,
        string? KeyFilter,
        Func<StorageFaultContext, Exception> ExceptionFactory,
        bool OneShot)
    {
        /// <summary>
        ///     Returns <see langword="true" /> when this rule matches <paramref name="context" />.
        /// </summary>
        /// <param name="context">The current storage operation context.</param>
        /// <returns><see langword="true" /> if the operation and optional key filter match; otherwise <see langword="false" />.</returns>
        public bool Matches(StorageFaultContext context)
        {
            if (Operation != context.Operation)
            {
                return false;
            }

            return KeyFilter is null || string.Equals(KeyFilter, context.Key, StringComparison.Ordinal);
        }
    }
}
