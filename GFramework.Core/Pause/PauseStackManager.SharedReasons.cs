// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;
using GFramework.Core.Abstractions.Pause;
using Microsoft.Extensions.Logging;

namespace GFramework.Core.Pause;

/// <summary>
///     为 <see cref="PauseStackManager" /> 提供 O(1) 暂停原因索引查询（<see cref="HasReason" />、<see cref="HasReasonInAnyGroup" />）
///     以及引用计数共享暂停原因（<see cref="PushShared" />、<see cref="PopShared" />、<see cref="AcquireSharedScope" />）实现。
/// </summary>
public partial class PauseStackManager
{
    private readonly Dictionary<PauseGroup, Dictionary<string, int>> _reasonCountsByGroup = [];
    private readonly Dictionary<string, int> _reasonCountsGlobal = new(StringComparer.Ordinal);
    private readonly Dictionary<SharedReasonKey, SharedReasonState> _sharedReasons = [];

    /// <summary>
    ///     以 O(1) 时间复杂度查询指定暂停组中是否存在给定暂停原因的活跃请求。
    /// </summary>
    /// <param name="reason">要查询的暂停原因。</param>
    /// <param name="group">暂停组，默认为 <see cref="PauseGroup.Global" />。</param>
    /// <returns>存在匹配的活跃暂停原因返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    public bool HasReason(string reason, PauseGroup group = PauseGroup.Global)
    {
        lock (_lock)
        {
            ThrowIfDisposed();
            if (string.IsNullOrEmpty(reason))
            {
                return false;
            }

            return _reasonCountsByGroup.TryGetValue(group, out var groupCounts)
                   && groupCounts.TryGetValue(reason, out var count)
                   && count > 0;
        }
    }

    /// <summary>
    ///     以 O(1) 时间复杂度查询任意暂停组中是否存在给定暂停原因的活跃请求。
    /// </summary>
    /// <param name="reason">要查询的暂停原因。</param>
    /// <returns>任意暂停组存在匹配原因返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    public bool HasReasonInAnyGroup(string reason)
    {
        lock (_lock)
        {
            ThrowIfDisposed();
            if (string.IsNullOrEmpty(reason))
            {
                return false;
            }

            return _reasonCountsGlobal.TryGetValue(reason, out var count) && count > 0;
        }
    }

    /// <summary>
    ///     以引用计数方式推入指定暂停组的共享暂停原因；同一 <c>(group, reason)</c> 多次推入仅递增引用计数，
    ///     不重复向栈中叠加重复条目，直到对应次数的 <see cref="PopShared" /> 将计数归零后才移除并恢复。
    /// </summary>
    /// <param name="reason">共享暂停原因标识（不能为空或空白）。</param>
    /// <param name="group">暂停组，默认为 <see cref="PauseGroup.Global" />。</param>
    /// <returns>递增后的最新引用计数。</returns>
    /// <exception cref="ArgumentException"><paramref name="reason" /> 为空或空白时抛出。</exception>
    public int PushShared(string reason, PauseGroup group = PauseGroup.Global) =>
        PushSharedCore(reason, group, out _);

    /// <summary>
    ///     推入指定暂停组的共享暂停原因并返回当前共享条目对应的底层 <see cref="PauseToken" />，供 <see cref="SharedPauseScope" /> 校验令牌代次。
    /// </summary>
    /// <param name="reason">共享暂停原因标识。</param>
    /// <param name="group">暂停组。</param>
    /// <returns>本次共享条目所属的底层 <see cref="PauseToken" />。</returns>
    internal PauseToken PushSharedWithToken(string reason, PauseGroup group)
    {
        _ = PushSharedCore(reason, group, out var token);
        return token;
    }

    private int PushSharedCore(string reason, PauseGroup group, out PauseToken token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        int refCount;
        bool shouldNotify;
        lock (_lock)
        {
            ThrowIfDisposed();

            var sharedKey = new SharedReasonKey(group, reason);
            if (_sharedReasons.TryGetValue(sharedKey, out var existing) && _tokenMap.ContainsKey(existing.Token.Id))
            {
                refCount = existing.RefCount + 1;
                _sharedReasons[sharedKey] = existing with
                {
                    RefCount = refCount,
                };
                token = existing.Token;
                LogSharedIncrement(reason, group, refCount);
                return refCount;
            }

            shouldNotify = PushNewSharedEntryLocked(sharedKey, reason, group, out token);
            refCount = 1;
        }

        if (shouldNotify)
        {
            NotifyHandlers(group);
        }

        return refCount;
    }

    private bool PushNewSharedEntryLocked(SharedReasonKey sharedKey, string reason, PauseGroup group, out PauseToken token)
    {
        var wasPaused = IsPausedInternal(group);
        var entry = new PauseEntry
        {
            TokenId = Guid.NewGuid(),
            Reason = reason,
            Group = group,
            Timestamp = DateTime.UtcNow,
        };

        if (!_pauseStacks.TryGetValue(group, out var stack))
        {
            stack = [];
            _pauseStacks[group] = stack;
        }

        stack.Add(entry);
        _tokenMap[entry.TokenId] = entry;
        IncrementReasonIndexLocked(group, reason);
        token = new PauseToken(entry.TokenId);
        _sharedReasons[sharedKey] = new SharedReasonState(token, RefCount: 1);

        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug(
                "Shared pause pushed: {Reason} (Group: {Group}, RefCount: 1, Depth: {Depth})",
                reason,
                group,
                stack.Count);
        }

        return !wasPaused;
    }

    private void LogSharedIncrement(string reason, PauseGroup group, int refCount)
    {
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug(
                "Shared pause incremented: {Reason} (Group: {Group}, RefCount: {RefCount})",
                reason,
                group,
                refCount);
        }
    }

    /// <summary>
    ///     递减指定暂停组中共享暂停原因的引用计数；仅当引用计数归零时移除暂停条目并在该组无其他暂停时触发恢复通知。
    /// </summary>
    /// <param name="reason">共享暂停原因标识。</param>
    /// <param name="group">暂停组，默认为 <see cref="PauseGroup.Global" />。</param>
    /// <returns>成功递减活跃引用返回 <see langword="true" />；未找到对应活跃共享原因返回 <see langword="false" />。</returns>
    public bool PopShared(string reason, PauseGroup group = PauseGroup.Global)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return false;
        }

        var result = TryPopSharedEntry(reason, group, throwIfDisposed: true);
        if (result.ShouldNotify)
        {
            NotifyHandlers(result.NotifyGroup);
        }

        return result.Found;
    }

    /// <summary>
    ///     以 O(1) 时间复杂度获取指定暂停组中给定共享暂停原因当前的活跃引用计数。
    /// </summary>
    /// <param name="reason">共享暂停原因标识。</param>
    /// <param name="group">暂停组，默认为 <see cref="PauseGroup.Global" />。</param>
    /// <returns>当前引用计数；不存在或已归零时返回 <c>0</c>。</returns>
    public int GetSharedReasonCount(string reason, PauseGroup group = PauseGroup.Global)
    {
        lock (_lock)
        {
            ThrowIfDisposed();
            if (string.IsNullOrWhiteSpace(reason))
            {
                return 0;
            }

            var sharedKey = new SharedReasonKey(group, reason);
            return _sharedReasons.TryGetValue(sharedKey, out var state) && _tokenMap.ContainsKey(state.Token.Id)
                ? state.RefCount
                : 0;
        }
    }

    /// <summary>
    ///     创建基于引用计数共享原因的暂停作用域（支持 <see langword="using" /> 语法）。
    /// </summary>
    /// <param name="reason">共享暂停原因标识（不能为空或空白）。</param>
    /// <param name="group">暂停组，默认为 <see cref="PauseGroup.Global" />。</param>
    /// <returns>可幂等释放的作用域对象。</returns>
    /// <exception cref="ArgumentException"><paramref name="reason" /> 为空或空白时抛出。</exception>
    public IDisposable AcquireSharedScope(string reason, PauseGroup group = PauseGroup.Global)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ThrowIfDisposed();
        return new SharedPauseScope(this, reason, group);
    }

    /// <summary>
    ///     在管理器尚未销毁时安全递减指定共享暂停原因的引用计数；若管理器已销毁则静默返回 <see langword="false" />。
    /// </summary>
    /// <param name="reason">共享暂停原因标识。</param>
    /// <param name="group">暂停组。</param>
    /// <returns>成功递减返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    internal bool TryPopSharedIfNotDisposed(string reason, PauseGroup group)
    {
        if (string.IsNullOrWhiteSpace(reason) || _disposed)
        {
            return false;
        }

        var result = TryPopSharedEntry(reason, group, throwIfDisposed: false, expectedToken: null);
        if (result.ShouldNotify)
        {
            NotifyHandlers(result.NotifyGroup);
        }

        return result.Found;
    }

    /// <summary>
    ///     仅当指定共享原因的当前活跃条目与 <paramref name="expectedToken" /> 匹配且管理器尚未销毁时递减引用计数，
    ///     防止在 <see cref="ClearGroup" /> 之后释放陈旧 <see cref="SharedPauseScope" /> 误伤新建立的同名暂停。
    /// </summary>
    /// <param name="reason">共享暂停原因标识。</param>
    /// <param name="group">暂停组。</param>
    /// <param name="expectedToken">作用域获取时绑定的共享条目令牌。</param>
    /// <returns>成功递减匹配条目的引用计数返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    internal bool TryPopSharedForTokenIfNotDisposed(string reason, PauseGroup group, PauseToken expectedToken)
    {
        if (string.IsNullOrWhiteSpace(reason) || _disposed)
        {
            return false;
        }

        var result = TryPopSharedEntry(reason, group, throwIfDisposed: false, expectedToken);
        if (result.ShouldNotify)
        {
            NotifyHandlers(result.NotifyGroup);
        }

        return result.Found;
    }

    private PopResult TryPopSharedEntry(string reason, PauseGroup group, bool throwIfDisposed, PauseToken? expectedToken = null)
    {
        lock (_lock)
        {
            if (throwIfDisposed)
            {
                ThrowIfDisposed();
            }
            else if (_disposed)
            {
                return PopResult.NotFound;
            }

            var sharedKey = new SharedReasonKey(group, reason);
            if (!_sharedReasons.TryGetValue(sharedKey, out var state))
            {
                return PopResult.NotFound;
            }

            if (expectedToken is { } token && state.Token != token)
            {
                return PopResult.NotFound;
            }

            if (!_tokenMap.ContainsKey(state.Token.Id))
            {
                _sharedReasons.Remove(sharedKey);
                return PopResult.NotFound;
            }

            if (state.RefCount > 1)
            {
                var remaining = state.RefCount - 1;
                _sharedReasons[sharedKey] = state with
                {
                    RefCount = remaining,
                };
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug(
                        "Shared pause decremented: {Reason} (Group: {Group}, RemainingRefCount: {RefCount})",
                        reason,
                        group,
                        remaining);
                }

                return new PopResult(Found: true, ShouldNotify: false, group);
            }

            _sharedReasons.Remove(sharedKey);
            return RemoveEntryLocked(state.Token);
        }
    }

    private void IncrementReasonIndexLocked(PauseGroup group, string reason)
    {
        if (string.IsNullOrEmpty(reason))
        {
            return;
        }

        if (!_reasonCountsByGroup.TryGetValue(group, out var groupCounts))
        {
            groupCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            _reasonCountsByGroup[group] = groupCounts;
        }

        groupCounts[reason] = groupCounts.TryGetValue(reason, out var groupCount) ? groupCount + 1 : 1;
        _reasonCountsGlobal[reason] = _reasonCountsGlobal.TryGetValue(reason, out var globalCount) ? globalCount + 1 : 1;
    }

    private void DecrementReasonIndexLocked(PauseGroup group, string reason)
    {
        if (string.IsNullOrEmpty(reason))
        {
            return;
        }

        if (_reasonCountsByGroup.TryGetValue(group, out var groupCounts) &&
            groupCounts.TryGetValue(reason, out var groupCount))
        {
            if (groupCount <= 1)
            {
                groupCounts.Remove(reason);
                if (groupCounts.Count == 0)
                {
                    _reasonCountsByGroup.Remove(group);
                }
            }
            else
            {
                groupCounts[reason] = groupCount - 1;
            }
        }

        if (_reasonCountsGlobal.TryGetValue(reason, out var globalCount))
        {
            if (globalCount <= 1)
            {
                _reasonCountsGlobal.Remove(reason);
            }
            else
            {
                _reasonCountsGlobal[reason] = globalCount - 1;
            }
        }
    }

    private void ClearReasonIndexForGroupLocked(PauseGroup group)
    {
        if (!_reasonCountsByGroup.Remove(group, out var groupCounts))
        {
            return;
        }

        foreach (var kvp in groupCounts)
        {
            if (!_reasonCountsGlobal.TryGetValue(kvp.Key, out var globalCount))
            {
                continue;
            }

            var remaining = globalCount - kvp.Value;
            if (remaining <= 0)
            {
                _reasonCountsGlobal.Remove(kvp.Key);
            }
            else
            {
                _reasonCountsGlobal[kvp.Key] = remaining;
            }
        }
    }

    private void RemoveSharedReasonsForGroupLocked(PauseGroup group)
    {
        if (_sharedReasons.Count == 0)
        {
            return;
        }

        List<SharedReasonKey>? toRemove = null;
        foreach (var kvp in _sharedReasons)
        {
            if (kvp.Key.Group == group)
            {
                toRemove ??= [];
                toRemove.Add(kvp.Key);
            }
        }

        if (toRemove is null)
        {
            return;
        }

        for (var i = 0; i < toRemove.Count; i++)
        {
            _sharedReasons.Remove(toRemove[i]);
        }
    }

    private void RemoveSharedReasonByTokenIdLocked(Guid tokenId)
    {
        if (_sharedReasons.Count == 0)
        {
            return;
        }

        SharedReasonKey? matchedKey = null;
        foreach (var kvp in _sharedReasons)
        {
            if (kvp.Value.Token.Id == tokenId)
            {
                matchedKey = kvp.Key;
                break;
            }
        }

        if (matchedKey is { } key)
        {
            _sharedReasons.Remove(key);
        }
    }

    private void ClearSharedAndReasonIndicesLocked()
    {
        _sharedReasons.Clear();
        _reasonCountsByGroup.Clear();
        _reasonCountsGlobal.Clear();
    }

    /// <summary>按暂停组与序比较原因名唯一标识一个共享暂停条目。</summary>
    private readonly struct SharedReasonKey(PauseGroup group, string reason) : IEquatable<SharedReasonKey>
    {
        /// <summary>获取所属暂停组。</summary>
        public PauseGroup Group { get; } = group;

        /// <summary>获取共享暂停原因名。</summary>
        public string Reason { get; } = reason;

        /// <inheritdoc />
        public bool Equals(SharedReasonKey other) =>
            Group == other.Group && string.Equals(Reason, other.Reason, StringComparison.Ordinal);

        /// <inheritdoc />
        public override bool Equals(object? obj) => obj is SharedReasonKey other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => HashCode.Combine(Group, StringComparer.Ordinal.GetHashCode(Reason));
    }

    /// <summary>保存共享暂停原因对应的底层令牌与活跃引用计数。</summary>
    [StructLayout(LayoutKind.Auto)]
    private readonly record struct SharedReasonState(PauseToken Token, int RefCount);
}
