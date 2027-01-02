// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace GFramework.Godot.Vfx.Rendering;

/// <summary>
///     线程安全的通用视觉资源注册与缓存表：统一管理贴图、图集、材质与着色器等表现资源的键值注册、路径别名解析、
///     可选有界 LRU 淘汰、缺失资源占位回退以及所有权安全的清理释放。
/// </summary>
/// <typeparam name="TAsset">受管的视觉资源引用类型（如 <c>Texture2D</c>、<c>Material</c>、<c>SpriteFrames</c> 或纯托管测试桩）。</typeparam>
public sealed class GodotVisualAssetRegistry<TAsset> : IDisposable
    where TAsset : class
{
    private readonly Lock _sync = new();
    private readonly Func<string, TAsset?>? _loader;
    private readonly Func<string, TAsset>? _fallbackFactory;
    private readonly Action<TAsset>? _disposer;
    private readonly Dictionary<string, Entry> _entries;
    private readonly Dictionary<string, string> _pathAliases;
    private readonly LinkedList<string> _lruOrder = new();
    private bool _disposed;

    /// <summary>
    ///     初始化视觉资源注册缓存表。
    /// </summary>
    /// <param name="loader">可选按需加载委托（接收资源键或已注册路径，缺失时返回 <see langword="null" />）。</param>
    /// <param name="fallbackFactory">可选缺失资源占位回退生成委托（仅当缓存未命中且加载器返回 <see langword="null" /> 时调用）。</param>
    /// <param name="disposer">可选受管资源释放委托（仅对标记为注册表拥有生命周期的条目触发）。</param>
    /// <param name="maxEntries">可选最大缓存容量（<c>0</c> 表示不限容量；正数启用 LRU 淘汰）。</param>
    /// <param name="comparer">可选键比较器（默认 <see cref="StringComparer.Ordinal" />）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxEntries" /> 为负数时抛出。</exception>
    public GodotVisualAssetRegistry(
        Func<string, TAsset?>? loader = null,
        Func<string, TAsset>? fallbackFactory = null,
        Action<TAsset>? disposer = null,
        int maxEntries = 0,
        IEqualityComparer<string>? comparer = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxEntries);
        _loader = loader;
        _fallbackFactory = fallbackFactory;
        _disposer = disposer;
        MaxEntries = maxEntries;
        var keyComparer = comparer ?? StringComparer.Ordinal;
        _entries = new Dictionary<string, Entry>(keyComparer);
        _pathAliases = new Dictionary<string, string>(keyComparer);
    }

    /// <summary>获取最大缓存容量上限（<c>0</c> 表示无界）。</summary>
    public int MaxEntries
    {
        get;
    }

    /// <summary>获取当前缓存条目数量。</summary>
    public int Count
    {
        get
        {
            lock (_sync)
            {
                return _entries.Count;
            }
        }
    }

    /// <summary>获取累计缓存命中次数。</summary>
    public long HitCount
    {
        get;
        private set;
    }

    /// <summary>获取累计缓存未命中次数。</summary>
    public long MissCount
    {
        get;
        private set;
    }

    /// <summary>获取累计触发缺失占位回退的次数。</summary>
    public long FallbackCount
    {
        get;
        private set;
    }

    /// <summary>获取累计因 LRU 容量上限被淘汰的条目数。</summary>
    public long EvictionCount
    {
        get;
        private set;
    }

    /// <summary>获取一个值，指示注册表是否已释放。</summary>
    public bool IsDisposed
    {
        get
        {
            lock (_sync)
            {
                return _disposed;
            }
        }
    }

    /// <summary>注册逻辑键到资源路径的别名映射，供按需加载器解析。</summary>
    /// <param name="key">逻辑视觉资源键。</param>
    /// <param name="resourcePath">底层资源路径。</param>
    /// <exception cref="ObjectDisposedException">注册表已释放时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="key" /> 或 <paramref name="resourcePath" /> 为空白时抛出。</exception>
    public void RegisterPath(string key, string resourcePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(resourcePath);
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _pathAliases[key] = resourcePath;
        }
    }

    /// <summary>
    ///     显式注册一个视觉资源实例至缓存表；若同键已有旧受管资源则安全释放旧实例。
    /// </summary>
    /// <param name="key">视觉资源标识键。</param>
    /// <param name="asset">视觉资源实例。</param>
    /// <param name="ownsLifetime">为 <see langword="true" /> 时由注册表在淘汰、失效或释放时调用释放委托。</param>
    /// <exception cref="ObjectDisposedException">注册表已释放时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空白时抛出。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="asset" /> 为 <see langword="null" /> 时抛出。</exception>
    public void Register(string key, TAsset asset, bool ownsLifetime = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(asset);
        List<TAsset>? toDispose = null;
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            StoreEntryLocked(key, asset, ownsLifetime, isFallback: false, ref toDispose);
        }

        DisposeAssets(toDispose);
    }

    /// <summary>判定指定键当前是否已存在于缓存中。</summary>
    /// <param name="key">视觉资源键。</param>
    /// <returns>命中缓存时返回 <see langword="true" />。</returns>
    public bool ContainsKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        lock (_sync)
        {
            return !_disposed && _entries.ContainsKey(key);
        }
    }

    /// <summary>尝试仅从既有缓存读取视觉资源（不触发按需加载或回退，命中时刷新 LRU 活跃顺序）。</summary>
    /// <param name="key">视觉资源键。</param>
    /// <param name="asset">命中时输出的视觉资源实例。</param>
    /// <returns>缓存命中时返回 <see langword="true" />。</returns>
    public bool TryGet(string key, [NotNullWhen(true)] out TAsset? asset)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            asset = null;
            return false;
        }

        lock (_sync)
        {
            if (_disposed || !_entries.TryGetValue(key, out var entry))
            {
                asset = null;
                return false;
            }

            TouchLocked(entry);
            HitCount++;
            asset = entry.Asset;
            return true;
        }
    }

    /// <summary>
    ///     获取视觉资源：依次查询内存缓存、通过已注册路径别名或原键调用按需加载器，若仍缺失则调用回退占位工厂。
    /// </summary>
    /// <param name="key">视觉资源键。</param>
    /// <param name="ownsLoadedLifetime">加载器或回退工厂新创建的实例是否由注册表托管生命周期。</param>
    /// <returns>解析到的视觉资源或回退实例；若加载器与回退工厂均未提供结果则返回 <see langword="null" />。</returns>
    /// <exception cref="ObjectDisposedException">注册表已释放时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空白时抛出。</exception>
    public TAsset? GetOrLoad(string key, bool ownsLoadedLifetime = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        string loadTarget;
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_entries.TryGetValue(key, out var cached))
            {
                TouchLocked(cached);
                HitCount++;
                return cached.Asset;
            }

            MissCount++;
            loadTarget = _pathAliases.TryGetValue(key, out var aliased) ? aliased : key;
        }

        var loaded = _loader?.Invoke(loadTarget);
        var isFallback = false;
        if (loaded is null && _fallbackFactory is not null)
        {
            loaded = _fallbackFactory(key);
            isFallback = loaded is not null;
        }

        if (loaded is null)
        {
            return null;
        }

        return CommitLoadedAsset(key, loaded, ownsLoadedLifetime, isFallback);
    }

    private TAsset CommitLoadedAsset(string key, TAsset loaded, bool ownsLoadedLifetime, bool isFallback)
    {
        List<TAsset>? toDispose = null;
        lock (_sync)
        {
            if (_disposed)
            {
                if (ownsLoadedLifetime)
                {
                    toDispose = [loaded];
                }
            }
            else if (_entries.TryGetValue(key, out var raced))
            {
                TouchLocked(raced);
                if (ownsLoadedLifetime && !ReferenceEquals(raced.Asset, loaded))
                {
                    toDispose = [loaded];
                }

                loaded = raced.Asset;
            }
            else
            {
                if (isFallback)
                {
                    FallbackCount++;
                }

                StoreEntryLocked(key, loaded, ownsLoadedLifetime, isFallback, ref toDispose);
            }
        }

        DisposeAssets(toDispose);
        return loaded;
    }

    /// <summary>使单个视觉资源键失效并移除其缓存条目（若注册表拥有该条目生命周期则触发释放）。</summary>
    /// <param name="key">视觉资源键。</param>
    /// <returns>移除成功返回 <see langword="true" />。</returns>
    public bool Invalidate(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        TAsset? owned = null;
        lock (_sync)
        {
            if (_disposed || !_entries.Remove(key, out var removed))
            {
                return false;
            }

            _lruOrder.Remove(removed.LruNode);
            if (removed.OwnsLifetime)
            {
                owned = removed.Asset;
            }
        }

        if (owned is not null)
        {
            DisposeAsset(owned);
        }

        return true;
    }

    /// <summary>移除全部处于回退占位状态的缓存条目（适用于热重载补齐缺失贴图后重新尝试加载真实资源）。</summary>
    /// <returns>被清除的回退条目数量。</returns>
    public int InvalidateFallbacks()
    {
        List<TAsset>? toDispose = null;
        var removedCount = 0;
        lock (_sync)
        {
            if (_disposed || _entries.Count == 0)
            {
                return 0;
            }

            List<string>? keys = null;
            foreach (var pair in _entries)
            {
                if (pair.Value.IsFallback)
                {
                    keys ??= [];
                    keys.Add(pair.Key);
                }
            }

            if (keys is null)
            {
                return 0;
            }

            foreach (var key in keys)
            {
                if (_entries.Remove(key, out var entry))
                {
                    _lruOrder.Remove(entry.LruNode);
                    removedCount++;
                    if (entry.OwnsLifetime)
                    {
                        toDispose ??= [];
                        toDispose.Add(entry.Asset);
                    }
                }
            }
        }

        DisposeAssets(toDispose);
        return removedCount;
    }

    /// <summary>清空全部缓存条目并释放受管资源（保留路径别名表以便后续按需重新加载）。</summary>
    public void Clear()
    {
        List<TAsset>? toDispose = null;
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            CollectOwnedEntriesLocked(ref toDispose);
            _entries.Clear();
            _lruOrder.Clear();
        }

        DisposeAssets(toDispose);
    }

    /// <summary>释放注册表并清理全部缓存条目、路径别名与受管资源（幂等）。</summary>
    public void Dispose()
    {
        List<TAsset>? toDispose = null;
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CollectOwnedEntriesLocked(ref toDispose);
            _entries.Clear();
            _pathAliases.Clear();
            _lruOrder.Clear();
        }

        DisposeAssets(toDispose);
    }

    private void StoreEntryLocked(
        string key,
        TAsset asset,
        bool ownsLifetime,
        bool isFallback,
        ref List<TAsset>? toDispose)
    {
        if (_entries.TryGetValue(key, out var existing))
        {
            _lruOrder.Remove(existing.LruNode);
            if (existing.OwnsLifetime && !ReferenceEquals(existing.Asset, asset))
            {
                toDispose ??= [];
                toDispose.Add(existing.Asset);
            }
        }

        var node = _lruOrder.AddFirst(key);
        _entries[key] = new Entry(asset, ownsLifetime, isFallback, node);

        while (MaxEntries > 0 && _entries.Count > MaxEntries && _lruOrder.Last is { } oldest)
        {
            var oldestKey = oldest.Value;
            _lruOrder.RemoveLast();
            if (_entries.Remove(oldestKey, out var evicted))
            {
                EvictionCount++;
                if (evicted.OwnsLifetime)
                {
                    toDispose ??= [];
                    toDispose.Add(evicted.Asset);
                }
            }
        }
    }

    private void TouchLocked(Entry entry)
    {
        if (entry.LruNode.List == _lruOrder && !ReferenceEquals(_lruOrder.First, entry.LruNode))
        {
            _lruOrder.Remove(entry.LruNode);
            _lruOrder.AddFirst(entry.LruNode);
        }
    }

    private void CollectOwnedEntriesLocked(ref List<TAsset>? toDispose)
    {
        foreach (var entry in _entries.Values)
        {
            if (entry.OwnsLifetime)
            {
                toDispose ??= [];
                toDispose.Add(entry.Asset);
            }
        }
    }

    private void DisposeAssets(List<TAsset>? assets)
    {
        if (assets is null)
        {
            return;
        }

        foreach (var asset in assets)
        {
            DisposeAsset(asset);
        }
    }

    private void DisposeAsset(TAsset asset)
    {
        if (_disposer is not null)
        {
            _disposer(asset);
        }
        else if (asset is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    private sealed class Entry(TAsset asset, bool ownsLifetime, bool isFallback, LinkedListNode<string> lruNode)
    {
        public TAsset Asset { get; } = asset;

        public bool OwnsLifetime { get; } = ownsLifetime;

        public bool IsFallback { get; } = isFallback;

        public LinkedListNode<string> LruNode { get; } = lruNode;
    }
}
