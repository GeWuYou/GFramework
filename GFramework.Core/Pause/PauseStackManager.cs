// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Abstractions.Lifecycle;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Abstractions.Pause;
using GFramework.Core.Events;
using GFramework.Core.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;

namespace GFramework.Core.Pause;

/// <summary>
/// 暂停栈管理器实现，用于管理游戏中的暂停状态。
/// 支持多组暂停、嵌套暂停、以及暂停状态的通知机制。
/// </summary>
/// <remarks>创建暂停栈管理器；未注入日志时使用空输出。</remarks>
public partial class PauseStackManager(ILogger? logger = null) : IPauseStackManager, IAsyncDestroyable
{
    private readonly List<IPauseHandler> _handlers = [];
    private IPauseHandler[] _handlersSnapshot = [];
    // 使用无需 Dispose 的专用锁，消除并发读与 DestroyAsync 之间的 ReaderWriterLockSlim 释放竞态。
    private readonly System.Threading.Lock _lock = new();
    private readonly ILogger _logger = logger ?? NullLogger<PauseStackManager>.Instance;
    private readonly Dictionary<PauseGroup, List<PauseEntry>> _pauseStacks = [];
    private readonly Dictionary<PauseGroup, bool> _notifiedPausedStates = [];
    // 以下通知队列状态均在 _lock 保护下读写，由单一派发者（single-dispatcher drain）在锁外按序调用处理器，
    // 彻底避免持锁调用用户回调导致跨组死锁，同时阻止同线程重入或并发 Push/Pop 导致乱序通知。
    private readonly Queue<PauseGroup> _pendingNotifyGroups = new();
    private readonly HashSet<PauseGroup> _queuedNotifyGroups = [];
    private DestroySnapshot? _pendingDestroySnapshot;
    private bool _isDrainingNotifications;
    private readonly Dictionary<Guid, PauseEntry> _tokenMap = [];
    private readonly Dictionary<string, PauseToken> _keyedTokens = new(StringComparer.Ordinal);
    private volatile bool _disposed;

    /// <summary>
    /// 异步销毁方法，在组件销毁时调用。
    /// </summary>
    /// <returns>表示异步操作完成的任务。</returns>
    [SuppressMessage("Usage", "CA1816:Dispose methods should call SuppressFinalize",
        Justification = "DestroyAsync owns cleanup and suppresses finalization only after success; this alias preserves its ValueTask.")]
    public ValueTask DisposeAsync() => DestroyAsync();

    /// <summary>Stops this manager and releases its synchronization resources once.</summary>
    /// <returns>The completed shutdown operation.</returns>
    [SuppressMessage("Usage", "CA1816",
        Justification = "DestroyAsync is the canonical full cleanup used by DisposeAsync; finalization is suppressed only after successful cleanup without wrapping its ValueTask.")]
    public ValueTask DestroyAsync()
    {
        if (_disposed)
        {
            return ValueTask.CompletedTask;
        }

        var destroySnapshot = TryBeginDestroy();
        if (destroySnapshot == null)
        {
            return ValueTask.CompletedTask;
        }

        NotifyDestroyedGroups(destroySnapshot.Value);
        GC.SuppressFinalize(this);

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// 暂停状态变化事件；订阅者异常仅记录诊断，不影响令牌归还或阻断其他订阅者。
    /// </summary>
    public event EventHandler<PauseStateChangedEventArgs>? OnPauseStateChanged;

    /// <summary>
    /// 推入一个新的暂停请求到指定的暂停组中。
    /// </summary>
    /// <param name="reason">暂停的原因描述。</param>
    /// <param name="group">暂停组，默认为全局暂停组。</param>
    /// <returns>表示此次暂停请求的令牌。</returns>
    public PauseToken Push(string reason, PauseGroup group = PauseGroup.Global)
    {
        PauseToken token;
        bool shouldNotify;

        lock (_lock)
        {
            ThrowIfDisposed();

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

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Pause pushed: {Reason} (Group: {Group}, Depth: {Depth})", reason, group, stack.Count);
            }

            token = new PauseToken(entry.TokenId);

            // 状态变化检测：从未暂停 → 暂停
            shouldNotify = !wasPaused;
        }

        // 在锁外串行通知处理器，避免死锁并确保并发切换收敛到最终真实状态
        if (shouldNotify)
        {
            NotifyHandlers(group);
        }

        return token;
    }

    /// <summary>
    /// 弹出指定的暂停请求。
    /// </summary>
    /// <param name="token">要弹出的暂停令牌。</param>
    /// <returns>如果成功弹出则返回true，否则返回false。</returns>
    public bool Pop(PauseToken token)
    {
        if (!token.IsValid)
        {
            return false;
        }

        var result = TryPopEntry(token, throwIfDisposed: true);
        if (result.ShouldNotify)
        {
            NotifyHandlers(result.NotifyGroup);
        }

        return result.Found;
    }

    /// <summary>
    /// 以幂等键方式获取指定暂停组的暂停请求；若同一键已处于活跃状态，则不重复叠加暂停深度并返回 <see langword="false" />。
    /// </summary>
    /// <param name="key">唯一的暂停键标识（不能为空或空白）。</param>
    /// <param name="group">暂停组，默认为 <see cref="PauseGroup.Global" />。</param>
    /// <returns>新建暂停条目返回 <see langword="true" />；若该键已处于活跃状态返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentException"><paramref name="key" /> 为空或空白时抛出。</exception>
    public bool Acquire(string key, PauseGroup group = PauseGroup.Global)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        bool shouldNotify;
        lock (_lock)
        {
            ThrowIfDisposed();

            if (_keyedTokens.TryGetValue(key, out var existingToken) && _tokenMap.ContainsKey(existingToken.Id))
            {
                return false;
            }

            var wasPaused = IsPausedInternal(group);
            var entry = new PauseEntry
            {
                TokenId = Guid.NewGuid(),
                Reason = key,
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
            _keyedTokens[key] = new PauseToken(entry.TokenId);
            IncrementReasonIndexLocked(group, key);

            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Keyed pause acquired: {Key} (Group: {Group}, Depth: {Depth})", key, group, stack.Count);
            }

            shouldNotify = !wasPaused;
        }

        if (shouldNotify)
        {
            NotifyHandlers(group);
        }

        return true;
    }

    /// <summary>
    /// 按键释放通过 <see cref="Acquire" /> 获取的暂停请求；重复释放或未知键安全返回 <see langword="false" />。
    /// </summary>
    /// <param name="key">要释放的暂停键标识。</param>
    /// <returns>成功释放返回 <see langword="true" />；未找到对应活跃键返回 <see langword="false" />。</returns>
    public bool Release(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        PopResult result;
        lock (_lock)
        {
            ThrowIfDisposed();

            if (!_keyedTokens.Remove(key, out var token))
            {
                return false;
            }

            result = RemoveEntryLocked(token);
        }

        if (result.ShouldNotify)
        {
            NotifyHandlers(result.NotifyGroup);
        }

        return result.Found;
    }

    /// <summary>
    /// 在管理器尚未销毁时安全弹出指定令牌；若管理器已销毁则静默返回 <see langword="false" />。
    /// 供 <see cref="PauseScope" /> 在释放路径中调用，避免销毁后退出 <see langword="using"/> 块时抛出 <see cref="ObjectDisposedException" />。
    /// </summary>
    /// <param name="token">要弹出的暂停令牌。</param>
    /// <returns>成功弹出返回 <see langword="true" />；令牌无效、不存在或管理器已销毁时返回 <see langword="false" />。</returns>
    internal bool TryPopIfNotDisposed(PauseToken token)
    {
        if (!token.IsValid || _disposed)
        {
            return false;
        }

        var result = TryPopEntry(token, throwIfDisposed: false);
        if (result.ShouldNotify)
        {
            NotifyHandlers(result.NotifyGroup);
        }

        return result.Found;
    }

    /// <summary>
    /// 查询指定暂停组当前是否处于暂停状态。
    /// </summary>
    /// <param name="group">要查询的暂停组，默认为全局暂停组。</param>
    /// <returns>如果该组处于暂停状态则返回true，否则返回false。</returns>
    public bool IsPaused(PauseGroup group = PauseGroup.Global)
    {
        lock (_lock)
        {
            ThrowIfDisposed();
            return IsPausedInternal(group);
        }
    }

    /// <summary>
    /// 获取指定暂停组的暂停深度（即嵌套暂停的层数）。
    /// </summary>
    /// <param name="group">要查询的暂停组，默认为全局暂停组。</param>
    /// <returns>暂停深度，0表示未暂停。</returns>
    public int GetPauseDepth(PauseGroup group = PauseGroup.Global)
    {
        lock (_lock)
        {
            ThrowIfDisposed();
            return _pauseStacks.TryGetValue(group, out var stack) ? stack.Count : 0;
        }
    }

    /// <summary>
    /// 获取指定暂停组的所有暂停原因。
    /// </summary>
    /// <param name="group">要查询的暂停组，默认为全局暂停组。</param>
    /// <returns>包含所有暂停原因的只读列表。</returns>
    public IReadOnlyList<string> GetPauseReasons(PauseGroup group = PauseGroup.Global)
    {
        lock (_lock)
        {
            ThrowIfDisposed();

            if (!_pauseStacks.TryGetValue(group, out var stack) || stack.Count == 0)
                return [];

            // 保持与栈遍历一致的 LIFO 顺序（最新推入的原因在前）。
            var reasons = new string[stack.Count];
            for (var i = 0; i < stack.Count; i++)
            {
                reasons[i] = stack[stack.Count - 1 - i].Reason;
            }

            return reasons;
        }
    }

    /// <summary>
    /// 创建一个暂停作用域，支持 using 语法自动管理暂停生命周期。
    /// </summary>
    /// <param name="reason">暂停的原因描述。</param>
    /// <param name="group">暂停组，默认为全局暂停组。</param>
    /// <returns>表示暂停作用域的 IDisposable 对象。</returns>
    public IDisposable PauseScope(string reason, PauseGroup group = PauseGroup.Global)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(PauseStackManager),
                "Cannot use PauseStackManager after it has been destroyed");

        return new PauseScope(this, reason, group);
    }

    /// <summary>
    /// 清空指定暂停组的所有暂停请求。
    /// </summary>
    /// <param name="group">要清空的暂停组。</param>
    public void ClearGroup(PauseGroup group)
    {
        bool shouldNotify;

        lock (_lock)
        {
            ThrowIfDisposed();

            if (!_pauseStacks.TryGetValue(group, out var stack))
                return;

            var wasPaused = stack.Count > 0;

            // 移除所有令牌及关联的按键暂停索引
            foreach (var entry in stack)
            {
                _tokenMap.Remove(entry.TokenId);
            }

            RemoveKeyedTokensForGroupLocked(group);
            RemoveSharedReasonsForGroupLocked(group);
            ClearReasonIndexForGroupLocked(group);
            stack.Clear();

            _logger.LogWarning("Cleared all pauses for group: {Group}", group);

            // 状态变化检测
            shouldNotify = wasPaused;
        }

        // 在锁外通知处理器，避免死锁
        if (shouldNotify)
        {
            NotifyHandlers(group);
        }
    }

    /// <summary>
    /// 清空所有暂停组的所有暂停请求。
    /// </summary>
    public void ClearAll()
    {
        List<PauseGroup> pausedGroups;

        lock (_lock)
        {
            ThrowIfDisposed();

            pausedGroups = [.. _pauseStacks
                .Where(kvp => kvp.Value.Count > 0)
                .Select(kvp => kvp.Key)];

            _pauseStacks.Clear();
            _tokenMap.Clear();
            _keyedTokens.Clear();
            ClearSharedAndReasonIndicesLocked();

            _logger.LogWarning("Cleared all pauses for all groups");
        }

        // 在锁外通知所有之前暂停的组，避免死锁
        foreach (var group in pausedGroups)
        {
            NotifyHandlers(group);
        }
    }

    /// <summary>
    /// 注册一个暂停处理器，用于监听暂停状态的变化。
    /// 处理器优先级在注册时采集并排序；若后续变更优先级，需先注销再重新注册。
    /// </summary>
    /// <param name="handler">要注册的暂停处理器。</param>
    public void RegisterHandler(IPauseHandler handler)
    {
        lock (_lock)
        {
            ThrowIfDisposed();

            if (!_handlers.Contains(handler))
            {
                _handlers.Add(handler);
                _handlersSnapshot = BuildSortedHandlerSnapshotLocked();
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Registered pause handler: {HandlerType}", handler.GetType().Name);
                }
            }
        }
    }

    /// <summary>
    /// 注销一个已注册的暂停处理器。
    /// </summary>
    /// <param name="handler">要注销的暂停处理器。</param>
    public void UnregisterHandler(IPauseHandler handler)
    {
        lock (_lock)
        {
            ThrowIfDisposed();

            if (_handlers.Remove(handler))
            {
                _handlersSnapshot = BuildSortedHandlerSnapshotLocked();
                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Unregistered pause handler: {HandlerType}", handler.GetType().Name);
                }
            }
        }
    }

    /// <summary>
    /// 检查是否已销毁，如果已销毁则抛出异常
    /// </summary>
    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(PauseStackManager),
                "Cannot use PauseStackManager after it has been destroyed");
        }
    }

    /// <summary>
    /// 采集销毁所需的快照并清空内部状态。
    /// </summary>
    /// <returns>
    /// 成功进入销毁阶段时返回销毁快照；如果其他线程已先完成销毁，则返回 <see langword="null" />。
    /// </returns>
    /// <remarks>
    /// 该方法只负责锁内状态迁移，把外部回调与事件派发留到锁外执行，
    /// 以避免在生命周期结束阶段持锁调用用户代码。
    /// </remarks>
    private DestroySnapshot? TryBeginDestroy()
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return null;
            }

            _disposed = true;

            var pausedGroups = CollectGroupsNeedingDestroyResumeLocked();
            var handlersSnapshot = _handlersSnapshot;

            _pauseStacks.Clear();
            _notifiedPausedStates.Clear();
            _tokenMap.Clear();
            _keyedTokens.Clear();
            ClearSharedAndReasonIndicesLocked();
            _handlers.Clear();
            _handlersSnapshot = [];

            _logger.LogDebug("PauseStackManager destroyed");

            return new DestroySnapshot(pausedGroups, handlersSnapshot);
        }
    }

    /// <summary>
    /// 在销毁后向所有先前处于暂停状态的分组补发恢复通知。
    /// 若当前已有其他通知正在锁外派发，则将销毁快照挂入同一单派发者队列，由活动派发者顺序补发，避免持锁回调或乱序。
    /// </summary>
    /// <param name="destroySnapshot">销毁阶段采集的分组与处理器快照。</param>
    private void NotifyDestroyedGroups(DestroySnapshot destroySnapshot)
    {
        lock (_lock)
        {
            _pendingDestroySnapshot = destroySnapshot;
            if (_isDrainingNotifications)
            {
                return;
            }

            _isDrainingNotifications = true;
        }

        DrainNotificationQueue();
    }

    /// <summary>
    /// 在锁内执行令牌移除，并返回锁外通知所需的信息。
    /// </summary>
    /// <param name="token">要移除的暂停令牌。</param>
    /// <param name="throwIfDisposed">为 <see langword="true" /> 时在已销毁状态下抛出 <see cref="ObjectDisposedException" />；否则静默返回未找到。</param>
    /// <returns>包含本次弹出结果和后续通知决策的快照。</returns>
    /// <remarks>
    /// Pop 支持移除非栈顶令牌，只在最后一个暂停请求被移除时触发恢复通知。
    /// </remarks>
    private PopResult TryPopEntry(PauseToken token, bool throwIfDisposed)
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

            return RemoveEntryLocked(token);
        }
    }

    private PopResult RemoveEntryLocked(PauseToken token)
    {
        if (!_tokenMap.TryGetValue(token.Id, out var entry))
        {
            _logger.LogWarning("Attempted to pop invalid/expired token: {TokenId}", token.Id);
            return PopResult.NotFound;
        }

        var stack = _pauseStacks[entry.Group];
        var wasPaused = stack.Count > 0;
        var found = RemoveEntryFromStack(stack, token.Id);
        if (!found)
        {
            return PopResult.NotFound;
        }

        _tokenMap.Remove(token.Id);
        RemoveKeyedTokenByIdLocked(token.Id);
        RemoveSharedReasonByTokenIdLocked(token.Id);
        DecrementReasonIndexLocked(entry.Group, entry.Reason);
        if (_logger.IsEnabled(LogLevel.Debug))
        {
            _logger.LogDebug("Pause popped: {Reason} (Group: {Group}, Remaining: {Remaining})", entry.Reason, entry.Group, stack.Count);
        }

        return new PopResult(Found: true, wasPaused && stack.Count == 0, entry.Group);
    }

    private void RemoveKeyedTokensForGroupLocked(PauseGroup group)
    {
        if (_keyedTokens.Count == 0)
        {
            return;
        }

        List<string>? toRemove = null;
        foreach (var kvp in _keyedTokens)
        {
            if (!_tokenMap.ContainsKey(kvp.Value.Id))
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
            _keyedTokens.Remove(toRemove[i]);
        }

        _ = group;
    }

    private void RemoveKeyedTokenByIdLocked(Guid tokenId)
    {
        if (_keyedTokens.Count == 0)
        {
            return;
        }

        string? matchedKey = null;
        foreach (var kvp in _keyedTokens)
        {
            if (kvp.Value.Id == tokenId)
            {
                matchedKey = kvp.Key;
                break;
            }
        }

        if (matchedKey is not null)
        {
            _keyedTokens.Remove(matchedKey);
        }
    }

    /// <summary>
    /// 从指定暂停栈中原地移除目标令牌，并保持其他暂停请求的原始顺序。
    /// </summary>
    /// <param name="stack">要修改的暂停列表（尾部为栈顶）。</param>
    /// <param name="tokenId">目标令牌标识。</param>
    /// <returns>如果找到了目标令牌则返回 <see langword="true" />。</returns>
    private static bool RemoveEntryFromStack(List<PauseEntry> stack, Guid tokenId)
    {
        for (var i = stack.Count - 1; i >= 0; i--)
        {
            if (stack[i].TokenId == tokenId)
            {
                stack.RemoveAt(i);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 收集销毁时仍处于暂停状态或最近一次已对外广播为暂停状态的分组列表。
    /// </summary>
    /// <returns>需要在销毁时补发恢复通知的分组数组。</returns>
    private PauseGroup[] CollectGroupsNeedingDestroyResumeLocked()
    {
        var groups = new HashSet<PauseGroup>();
        foreach (var kvp in _pauseStacks)
        {
            if (kvp.Value.Count > 0)
            {
                groups.Add(kvp.Key);
            }
        }

        foreach (var kvp in _notifiedPausedStates)
        {
            if (kvp.Value)
            {
                groups.Add(kvp.Key);
            }
        }

        return [.. groups];
    }

    /// <summary>
    /// 按优先级重建不可变处理器快照，在注册/注销时预先排序以消除状态切换热路径分配。
    /// </summary>
    /// <returns>已按优先级排序的处理器快照。</returns>
    private IPauseHandler[] BuildSortedHandlerSnapshotLocked()
    {
        if (_handlers.Count == 0)
        {
            return [];
        }

        var snapshot = _handlers.ToArray();
        Array.Sort(snapshot, static (left, right) => left.Priority.CompareTo(right.Priority));
        return snapshot;
    }

    /// <summary>
    /// 统一使用给定的处理器快照派发暂停状态变化通知。
    /// </summary>
    /// <param name="group">发生状态变化的暂停组。</param>
    /// <param name="isPaused">新的暂停状态。</param>
    /// <param name="handlersSnapshot">要通知的处理器快照。</param>
    /// <param name="isDestroying">是否处于销毁补发路径。</param>
    private void NotifyHandlersSnapshot(
        PauseGroup group,
        bool isPaused,
        IReadOnlyList<IPauseHandler> handlersSnapshot,
        bool isDestroying)
    {
        foreach (var handler in handlersSnapshot)
        {
            try
            {
                handler.OnPauseStateChanged(group, isPaused);
            }
            catch (Exception ex)
            {
                if (isDestroying)
                {
                    _logger.LogError(ex, "Handler {HandlerType} failed during destruction", handler.GetType().Name);
                }
                else
                {
                    _logger.LogError(ex, "Handler {HandlerType} failed", handler.GetType().Name);
                }
            }
        }
    }

    /// <summary>
    /// 在销毁路径中独立保护事件通知，避免订阅方异常中断其他分组的恢复信号。
    /// </summary>
    /// <param name="group">需要补发恢复事件的暂停组。</param>
    private void RaiseDestroyStateChanged(PauseGroup group)
    {
        try
        {
            RaisePauseStateChanged(group, isPaused: false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Event subscriber failed during destruction for group {Group}", group);
        }
    }

    /// <summary>
    /// 内部查询暂停状态的方法，不加锁。
    /// </summary>
    /// <param name="group">要查询的暂停组。</param>
    /// <returns>如果该组处于暂停状态则返回true，否则返回false。</returns>
    private bool IsPausedInternal(PauseGroup group)
    {
        return _pauseStacks.TryGetValue(group, out var stack) && stack.Count > 0;
    }

    /// <summary>
    /// 以无锁回调的单派发者队列串行通知所有已注册的处理器和事件订阅者暂停状态的变化，
    /// 直到已通知状态与分组当前真实暂停状态一致。
    /// </summary>
    /// <param name="group">发生状态变化的暂停组。</param>
    private void NotifyHandlers(PauseGroup group)
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            if (_queuedNotifyGroups.Add(group))
            {
                _pendingNotifyGroups.Enqueue(group);
            }

            if (_isDrainingNotifications)
            {
                return;
            }

            _isDrainingNotifications = true;
        }

        DrainNotificationQueue();
    }

    private void DrainNotificationQueue()
    {
        try
        {
            while (TryDequeueNextNotification(
                       out var group,
                       out var targetIsPaused,
                       out var handlersSnapshot,
                       out var destroySnapshot))
            {
                if (destroySnapshot is { } pendingDestroy)
                {
                    DispatchDestroyNotifications(pendingDestroy);
                    continue;
                }

                if (_logger.IsEnabled(LogLevel.Debug))
                {
                    _logger.LogDebug("Notifying handlers: Group={Group}, IsPaused={IsPaused}", group, targetIsPaused);
                }

                // 完全在锁外通知处理器与事件订阅者，避免回调内跨线程操作其他分组时发生死锁。
                NotifyHandlersSnapshot(group, targetIsPaused, handlersSnapshot, isDestroying: false);
                RaisePauseStateChanged(group, targetIsPaused);
            }
        }
        catch
        {
            lock (_lock)
            {
                _isDrainingNotifications = false;
            }

            throw;
        }
    }

    private bool TryDequeueNextNotification(
        out PauseGroup group,
        out bool targetIsPaused,
        out IPauseHandler[] handlersSnapshot,
        out DestroySnapshot? destroySnapshot)
    {
        lock (_lock)
        {
            while (_pendingNotifyGroups.Count > 0)
            {
                var candidate = _pendingNotifyGroups.Dequeue();
                _queuedNotifyGroups.Remove(candidate);
                if (_disposed)
                {
                    continue;
                }

                var actualPaused = IsPausedInternal(candidate);
                var lastNotified = _notifiedPausedStates.TryGetValue(candidate, out var notified) && notified;
                if (actualPaused == lastNotified)
                {
                    continue;
                }

                _notifiedPausedStates[candidate] = actualPaused;
                group = candidate;
                targetIsPaused = actualPaused;
                handlersSnapshot = _handlersSnapshot;
                destroySnapshot = null;
                return true;
            }

            if (_pendingDestroySnapshot is { } pendingDestroy)
            {
                _pendingDestroySnapshot = null;
                group = default;
                targetIsPaused = false;
                handlersSnapshot = [];
                destroySnapshot = pendingDestroy;
                return true;
            }

            _isDrainingNotifications = false;
            group = default;
            targetIsPaused = false;
            handlersSnapshot = [];
            destroySnapshot = null;
            return false;
        }
    }

    private void DispatchDestroyNotifications(DestroySnapshot destroySnapshot)
    {
        foreach (var group in destroySnapshot.PausedGroups)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Notifying handlers of destruction: Group={Group}, IsPaused=false", group);
            }

            NotifyHandlersSnapshot(group, isPaused: false, destroySnapshot.HandlersSnapshot, isDestroying: true);
            RaiseDestroyStateChanged(group);
        }
    }

    /// <summary>
    ///     以标准事件模式发布暂停状态变化事件。
    ///     所有状态变更路径都通过该方法创建统一的事件参数，避免不同调用点出现不一致的载荷。
    /// </summary>
    /// <param name="group">发生状态变化的暂停组。</param>
    /// <param name="isPaused">暂停组变化后的新状态。</param>
    private void RaisePauseStateChanged(PauseGroup group, bool isPaused)
    {
        ObserverNotification.Notify(OnPauseStateChanged, this, new PauseStateChangedEventArgs(group, isPaused), _logger);
    }


    /// <summary>
    /// 锁内采集的销毁快照，供锁外补发恢复通知使用。
    /// </summary>
    /// <param name="PausedGroups">销毁前仍处于暂停状态的分组。</param>
    /// <param name="HandlersSnapshot">按优先级排序后的处理器快照。</param>
    private readonly record struct DestroySnapshot(PauseGroup[] PausedGroups, IPauseHandler[] HandlersSnapshot);

    /// <summary>
    /// Pop 操作的锁内结果快照。
    /// </summary>
    /// <param name="Found">是否成功移除了目标令牌。</param>
    /// <param name="ShouldNotify">是否需要在锁外发出恢复通知。</param>
    /// <param name="NotifyGroup">需要通知的暂停组。</param>
    private readonly record struct PopResult(bool Found, bool ShouldNotify, PauseGroup NotifyGroup)
    {
        /// <summary>
        /// 表示未找到目标令牌时的默认结果。
        /// </summary>
        public static PopResult NotFound { get; } = new(Found: false, ShouldNotify: false, PauseGroup.Global);
    }
}
