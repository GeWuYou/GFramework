// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;
using GFramework.Game.Storage;

namespace GFramework.Game.Data;

/// <summary>
///     为共享同一底层存储实例与规范化文档键的 <see cref="VersionedDocumentStore{T}" /> 提供进程内按键串行化闸门。
/// </summary>
/// <remarks>
///     使用 <see cref="ConditionalWeakTable{TKey, TValue}" /> 将键锁表绑定到规范底层存储实例生命周期，
///     并通过引用计数租约（<see cref="LockLease" />）在最后一个持有者释放后以 O(1) 复杂度确定性移除并销毁空闲信号量，
///     防止动态槽位键造成字典无界增长。同时自动解包 <see cref="ScopedStorage" />，确保作用域视图与底层存储共享同一把闸门。
/// </remarks>
internal static class VersionedDocumentStoreLocks
{
    private static readonly ConditionalWeakTable<object, ConcurrentDictionary<string, RefCountedGate>> _locksByStorage = [];

    /// <summary>
    ///     异步获取指定存储实例与规范化文档键对应的进程内串行化租约；释放租约后自动归还信号量并在空闲时回收表项。
    /// </summary>
    /// <param name="storage">底层存储实例（支持 <c>IStorage</c> 或嵌套 <see cref="ScopedStorage" />）。</param>
    /// <param name="key">文档存储键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>必须在操作完成后释放的串行化租约。</returns>
    internal static async ValueTask<LockLease> AcquireAsync(
        object storage,
        string key,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();

        var (canonicalStorage, canonicalKey) = ResolveCanonicalTarget(storage, key);
        var keyMap = _locksByStorage.GetValue(
            canonicalStorage,
            static _ => new ConcurrentDictionary<string, RefCountedGate>(StringComparer.Ordinal));

        var entry = AcquireGateReference(keyMap, canonicalKey);
        try
        {
            await entry.Semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            ReleaseGateReference(keyMap, canonicalKey, entry);
            throw;
        }

        return new LockLease(keyMap, canonicalKey, entry);
    }

    /// <summary>
    ///     解析存储实例与文档键对应的规范锁目标：解包任意层级的 <see cref="ScopedStorage" /> 并规范化路径分隔符。
    /// </summary>
    /// <param name="storage">待解析的存储实例。</param>
    /// <param name="key">待规范化的文档键。</param>
    /// <returns>规范化后的底层存储对象与键名。</returns>
    internal static (object CanonicalStorage, string CanonicalKey) ResolveCanonicalTarget(object storage, string key)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (storage is ScopedStorage scoped)
        {
            var (rootStorage, fullKey) = scoped.ResolveUnderlying(key);
            return (rootStorage, NormalizeLockKey(fullKey));
        }

        return (storage, NormalizeLockKey(key));
    }

    /// <summary>
    ///     获取指定存储当前在锁表中仍活跃的条目数量（仅用于内部测试与诊断）。
    /// </summary>
    /// <param name="storage">底层存储实例或 <see cref="ScopedStorage" />。</param>
    /// <returns>当前未回收的键锁数量。</returns>
    internal static int GetActiveGateCount(object storage)
    {
        ArgumentNullException.ThrowIfNull(storage);
        var canonicalStorage = storage is ScopedStorage scoped
            ? scoped.ResolveUnderlying(string.Empty).RootStorage
            : storage;
        return _locksByStorage.TryGetValue(canonicalStorage, out var keyMap) ? keyMap.Count : 0;
    }

    /// <summary>
    ///     规范化锁键：统一斜杠方向、保留 <c>user://</c> 与 <c>res://</c> 虚拟前缀语义、折叠冗余分隔符与 <c>.</c> 段。
    /// </summary>
    /// <param name="key">原始文档键。</param>
    /// <returns>规范化后的锁键。</returns>
    internal static string NormalizeLockKey(string key)
    {
        var normalized = key.Trim().Replace('\\', '/');
        var (schemePrefix, remainder) = ExtractVirtualScheme(normalized);
        var hasLeadingSlash = schemePrefix.Length == 0 && remainder.StartsWith('/');

        var segments = remainder.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var kept = new List<string>(segments.Length);
        for (var i = 0; i < segments.Length; i++)
        {
            if (string.Equals(segments[i], ".", StringComparison.Ordinal))
            {
                continue;
            }

            kept.Add(segments[i]);
        }

        var joined = schemePrefix + (hasLeadingSlash ? "/" : string.Empty) + string.Join('/', kept);
        return OperatingSystem.IsWindows() ? joined.ToUpperInvariant() : joined;
    }

    private static (string SchemePrefix, string Remainder) ExtractVirtualScheme(string normalized)
    {
        if (normalized.StartsWith("user://", StringComparison.OrdinalIgnoreCase))
        {
            return ("user://", normalized["user://".Length..]);
        }

        if (normalized.StartsWith("res://", StringComparison.OrdinalIgnoreCase))
        {
            return ("res://", normalized["res://".Length..]);
        }

        if (normalized.StartsWith("user:/", StringComparison.OrdinalIgnoreCase))
        {
            return ("user://", normalized["user:/".Length..]);
        }

        if (normalized.StartsWith("res:/", StringComparison.OrdinalIgnoreCase))
        {
            return ("res://", normalized["res:/".Length..]);
        }

        return (string.Empty, normalized);
    }

    private static RefCountedGate AcquireGateReference(
        ConcurrentDictionary<string, RefCountedGate> keyMap,
        string canonicalKey)
    {
        while (true)
        {
            var entry = keyMap.GetOrAdd(canonicalKey, static _ => new RefCountedGate());
            if (entry.TryAddRef())
            {
                return entry;
            }

            // 命中即将被驱逐的条目时移除精确映射并重试，避免复用已销毁信号量。
            keyMap.TryRemove(new KeyValuePair<string, RefCountedGate>(canonicalKey, entry));
        }
    }

    private static void ReleaseGateReference(
        ConcurrentDictionary<string, RefCountedGate> keyMap,
        string canonicalKey,
        RefCountedGate entry)
    {
        if (!entry.ReleaseRefAndTryEvict())
        {
            return;
        }

        keyMap.TryRemove(new KeyValuePair<string, RefCountedGate>(canonicalKey, entry));
        entry.Semaphore.Dispose();
    }

    /// <summary>
    ///     表示一次已获取的进程内按键串行化租约；释放时归还互斥信号量并在无其他等待者时回收键表项。
    /// </summary>
    internal sealed class LockLease : IDisposable
    {
        private readonly ConcurrentDictionary<string, RefCountedGate> _keyMap;
        private readonly string _canonicalKey;
        private readonly RefCountedGate _entry;
        private int _disposed;

        /// <summary>初始化按键串行化租约。</summary>
        /// <param name="keyMap">所属存储的键锁表。</param>
        /// <param name="canonicalKey">规范化键名。</param>
        /// <param name="entry">引用的锁条目。</param>
        internal LockLease(
            ConcurrentDictionary<string, RefCountedGate> keyMap,
            string canonicalKey,
            RefCountedGate entry)
        {
            _keyMap = keyMap;
            _canonicalKey = canonicalKey;
            _entry = entry;
        }

        /// <summary>获取本次租约底层持有的信号量实例（仅供内部测试验证同键共享性）。</summary>
        internal SemaphoreSlim Gate => _entry.Semaphore;

        /// <inheritdoc />
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            _entry.Semaphore.Release();
            ReleaseGateReference(_keyMap, _canonicalKey, _entry);
        }
    }

    /// <summary>
    ///     带位打包引用计数与驱逐标记的按键信号量条目，确保最后一个归还者原子驱逐并安全释放信号量。
    /// </summary>
    internal sealed class RefCountedGate
    {
        private const int EvictedBit = 1 << 30;
        private int _state;

        /// <summary>获取用于串行化同键操作的互斥信号量。</summary>
        public SemaphoreSlim Semaphore { get; } = new(1, 1);

        /// <summary>
        ///     在条目尚未被驱逐的前提下原子递增引用计数。
        /// </summary>
        /// <returns>成功递增返回 <see langword="true" />；若条目已被驱逐则返回 <see langword="false" />。</returns>
        public bool TryAddRef()
        {
            while (true)
            {
                var current = Volatile.Read(ref _state);
                if ((current & EvictedBit) != 0)
                {
                    return false;
                }

                if (Interlocked.CompareExchange(ref _state, current + 1, current) == current)
                {
                    return true;
                }
            }
        }

        /// <summary>
        ///     递减引用计数；若本次归还使引用数归零，则原子置位驱逐标志阻止后续复用。
        /// </summary>
        /// <returns>本调用方成功将条目驱逐并应负责移除与释放时返回 <see langword="true" />。</returns>
        public bool ReleaseRefAndTryEvict()
        {
            while (true)
            {
                var current = Volatile.Read(ref _state);
                if (current <= 0 || (current & EvictedBit) != 0)
                {
                    return false;
                }

                if (current == 1)
                {
                    if (Interlocked.CompareExchange(ref _state, EvictedBit, 1) == 1)
                    {
                        return true;
                    }
                }
                else
                {
                    if (Interlocked.CompareExchange(ref _state, current - 1, current) == current)
                    {
                        return false;
                    }
                }
            }
        }
    }
}
