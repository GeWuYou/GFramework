// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Game.Abstractions.Data;

namespace GFramework.Testing.Settings;

/// <summary>
///     Fast, thread-safe in-memory implementation of <see cref="ISettingsDataRepository" /> for settings unit tests.
/// </summary>
/// <remarks>
///     Stores typed <see cref="IData" /> instances in memory without serialization overhead or reflection, keeping
///     settings tests deterministic and NativeAOT-compatible. Optional fault-injection hooks allow simulating load,
///     save, or delete failures cleanly.
/// </remarks>
public sealed class InMemorySettingsRepository : ISettingsDataRepository
{
#if NET9_0_OR_GREATER
    private readonly System.Threading.Lock _syncRoot = new();
#else
    private readonly object _syncRoot = new();
#endif
    private readonly Dictionary<string, IData> _entries = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Type> _registeredTypes = new(StringComparer.Ordinal);
    private Func<string, Exception?>? _faultOnLoad;
    private Func<string, Exception?>? _faultOnSave;
    private Func<string, Exception?>? _faultOnDelete;
    private bool _requireRegisteredTypesOnLoadAll;
    private int _loadCount;
    private int _saveCount;
    private int _deleteCount;

    /// <summary>
    ///     Gets the number of stored settings entries.
    /// </summary>
    public int Count
    {
        get
        {
            lock (_syncRoot)
            {
                return _entries.Count;
            }
        }
    }

    /// <summary>
    ///     Gets the total number of <see cref="LoadAsync{T}" /> and <see cref="LoadAllAsync" /> invocations.
    /// </summary>
    public int LoadCount => Volatile.Read(ref _loadCount);

    /// <summary>
    ///     Gets the total number of <see cref="SaveAsync{T}" /> and <see cref="SaveAllAsync" /> invocations.
    /// </summary>
    public int SaveCount => Volatile.Read(ref _saveCount);

    /// <summary>
    ///     Gets the total number of <see cref="DeleteAsync" /> invocations.
    /// </summary>
    public int DeleteCount => Volatile.Read(ref _deleteCount);

    /// <summary>
    ///     Gets or sets a value indicating whether <see cref="LoadAllAsync" /> returns only keys that were registered
    ///     via <see cref="RegisterDataType" />. Defaults to <see langword="false" /> so standalone tests can save and
    ///     load entries without extra registration boilerplate.
    /// </summary>
    public bool RequireRegisteredTypesOnLoadAll
    {
        get
        {
            lock (_syncRoot)
            {
                return _requireRegisteredTypesOnLoadAll;
            }
        }
        set
        {
            lock (_syncRoot)
            {
                _requireRegisteredTypesOnLoadAll = value;
            }
        }
    }

    /// <summary>
    ///     Gets an immutable snapshot of all key-to-type mappings registered via <see cref="RegisterDataType" />.
    /// </summary>
    public IReadOnlyDictionary<string, Type> RegisteredTypes
    {
        get
        {
            lock (_syncRoot)
            {
                return new Dictionary<string, Type>(_registeredTypes, StringComparer.Ordinal);
            }
        }
    }

    /// <summary>
    ///     Gets or sets an optional fault-injection callback evaluated on <see cref="LoadAsync{T}" /> and
    ///     <see cref="LoadAllAsync" /> (with an empty key for <see cref="LoadAllAsync" />).
    /// </summary>
    public Func<string, Exception?>? FaultOnLoad
    {
        get
        {
            lock (_syncRoot)
            {
                return _faultOnLoad;
            }
        }
        set
        {
            lock (_syncRoot)
            {
                _faultOnLoad = value;
            }
        }
    }

    /// <summary>
    ///     Gets or sets an optional fault-injection callback evaluated on <see cref="SaveAsync{T}" /> and
    ///     <see cref="SaveAllAsync" />.
    /// </summary>
    public Func<string, Exception?>? FaultOnSave
    {
        get
        {
            lock (_syncRoot)
            {
                return _faultOnSave;
            }
        }
        set
        {
            lock (_syncRoot)
            {
                _faultOnSave = value;
            }
        }
    }

    /// <summary>
    ///     Gets or sets an optional fault-injection callback evaluated on <see cref="DeleteAsync" />.
    /// </summary>
    public Func<string, Exception?>? FaultOnDelete
    {
        get
        {
            lock (_syncRoot)
            {
                return _faultOnDelete;
            }
        }
        set
        {
            lock (_syncRoot)
            {
                _faultOnDelete = value;
            }
        }
    }

    /// <summary>
    ///     Seeds an entry directly into memory without incrementing <see cref="SaveCount" /> or triggering
    ///     <see cref="FaultOnSave" />.
    /// </summary>
    /// <param name="location">Target settings location.</param>
    /// <param name="data">The settings data instance to store.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="location" /> or <paramref name="data" /> is <see langword="null" />.
    /// </exception>
    public void Seed(IDataLocation location, IData data)
    {
        var key = ValidateLocationKey(location);
        ArgumentNullException.ThrowIfNull(data);

        lock (_syncRoot)
        {
            _entries[key] = data;
        }
    }

    /// <summary>
    ///     Attempts to inspect a stored entry without incrementing <see cref="LoadCount" /> or creating a default instance.
    /// </summary>
    /// <typeparam name="T">Expected settings data type.</typeparam>
    /// <param name="location">Settings location to inspect.</param>
    /// <param name="data">Receives the stored instance when present and assignable to <typeparamref name="T" />.</param>
    /// <returns><see langword="true" /> when a matching entry exists; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="location" /> is <see langword="null" />.</exception>
    public bool TryGet<T>(IDataLocation location, [MaybeNullWhen(false)] out T data)
        where T : class, IData
    {
        var key = ValidateLocationKey(location);
        lock (_syncRoot)
        {
            if (_entries.TryGetValue(key, out var existing) && existing is T typed)
            {
                data = typed;
                return true;
            }
        }

        data = null;
        return false;
    }

    /// <summary>
    ///     Clears all stored settings entries without modifying registered types, counters, or fault hooks.
    /// </summary>
    public void Clear()
    {
        lock (_syncRoot)
        {
            _entries.Clear();
        }
    }

    /// <summary>
    ///     Clears all stored entries, registered types, counters, and fault hooks.
    /// </summary>
    public void Reset()
    {
        lock (_syncRoot)
        {
            _entries.Clear();
            _registeredTypes.Clear();
            _faultOnLoad = null;
            _faultOnSave = null;
            _faultOnDelete = null;
            _requireRegisteredTypesOnLoadAll = false;
        }

        Interlocked.Exchange(ref _loadCount, 0);
        Interlocked.Exchange(ref _saveCount, 0);
        Interlocked.Exchange(ref _deleteCount, 0);
    }

    /// <inheritdoc />
    public Task<T> LoadAsync<T>(IDataLocation location, CancellationToken cancellationToken = default)
        where T : class, IData, new()
    {
        cancellationToken.ThrowIfCancellationRequested();
        var key = ValidateLocationKey(location);
        Interlocked.Increment(ref _loadCount);

        ThrowIfFaulted(FaultOnLoad, key);

        lock (_syncRoot)
        {
            if (!_entries.TryGetValue(key, out var existing))
            {
                return Task.FromResult(new T());
            }

            if (existing is T typed)
            {
                return Task.FromResult(typed);
            }

            throw new InvalidCastException(
                $"Stored settings entry for key '{key}' is of type '{existing.GetType().FullName}' and cannot be loaded as '{typeof(T).FullName}'.");
        }
    }

    /// <inheritdoc />
    public Task SaveAsync<T>(IDataLocation location, T data, CancellationToken cancellationToken = default)
        where T : class, IData
    {
        cancellationToken.ThrowIfCancellationRequested();
        var key = ValidateLocationKey(location);
        ArgumentNullException.ThrowIfNull(data);
        Interlocked.Increment(ref _saveCount);

        ThrowIfFaulted(FaultOnSave, key);

        lock (_syncRoot)
        {
            _entries[key] = data;
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(IDataLocation location, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var key = ValidateLocationKey(location);

        lock (_syncRoot)
        {
            return Task.FromResult(_entries.ContainsKey(key));
        }
    }

    /// <inheritdoc />
    public Task DeleteAsync(IDataLocation location, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var key = ValidateLocationKey(location);
        Interlocked.Increment(ref _deleteCount);

        ThrowIfFaulted(FaultOnDelete, key);

        lock (_syncRoot)
        {
            _entries.Remove(key);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task SaveAllAsync(
        IEnumerable<(IDataLocation location, IData data)> dataList,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(dataList);

        var validated = new List<(string Key, IData Data)>();
        var saveFault = FaultOnSave;

        foreach (var (location, data) in dataList)
        {
            var key = ValidateLocationKey(location);
            if (data is null)
            {
                throw new ArgumentNullException(nameof(dataList), "Data entries in dataList cannot contain null.");
            }

            validated.Add((key, data));
        }

        Interlocked.Increment(ref _saveCount);

        for (var i = 0; i < validated.Count; i++)
        {
            ThrowIfFaulted(saveFault, validated[i].Key);
        }

        lock (_syncRoot)
        {
            for (var i = 0; i < validated.Count; i++)
            {
                _entries[validated[i].Key] = validated[i].Data;
            }
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<IDictionary<string, IData>> LoadAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Interlocked.Increment(ref _loadCount);

        ThrowIfFaulted(FaultOnLoad, string.Empty);

        var snapshot = new Dictionary<string, IData>(StringComparer.Ordinal);
        lock (_syncRoot)
        {
            foreach (var (key, value) in _entries)
            {
                if (_requireRegisteredTypesOnLoadAll && !_registeredTypes.ContainsKey(key))
                {
                    continue;
                }

                snapshot[key] = value;
            }
        }

        return Task.FromResult<IDictionary<string, IData>>(snapshot);
    }

    /// <inheritdoc />
    public void RegisterDataType(IDataLocation location, Type type)
    {
        var key = ValidateLocationKey(location);
        ArgumentNullException.ThrowIfNull(type);

        lock (_syncRoot)
        {
            _registeredTypes[key] = type;
        }
    }

    private static string ValidateLocationKey(IDataLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        ArgumentException.ThrowIfNullOrWhiteSpace(location.Key, nameof(location));
        return location.Key;
    }

    private static void ThrowIfFaulted(Func<string, Exception?>? faultHook, string key)
    {
        var fault = faultHook?.Invoke(key);
        if (fault is not null)
        {
            throw fault;
        }
    }
}
