// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using GFramework.Core.Abstractions.Diagnostics;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     承载 <see cref="RuntimePerformanceMonitor" /> 的线程作用域栈跟踪、独占耗时统计与指标写入逻辑。
/// </summary>
public sealed partial class RuntimePerformanceMonitor
{
    /// <inheritdoc />
    public PerformanceScopeToken BeginScope(string scopeName)
    {
        if (!IsDetailedScopeSamplingActive || string.IsNullOrEmpty(scopeName))
        {
            return default;
        }

        var startTimestamp = Stopwatch.GetTimestamp();
        PushScopeFrameOnCurrentThread(scopeName, startTimestamp);
        return new PerformanceScopeToken(this, scopeName, startTimestamp);
    }

    /// <summary>
    ///     为外部计时桥接（如 <see cref="RuntimePerformanceMonitorTimingSink" />）压入当前线程作用域帧，使其参与嵌套独占耗时统计。
    /// </summary>
    /// <param name="scopeName">作用域名称。</param>
    /// <param name="startTimestamp">起始高精度计时器刻度。</param>
    internal void EnterExternalScope(string scopeName, long startTimestamp)
    {
        if (!IsDetailedScopeSamplingActive || string.IsNullOrEmpty(scopeName))
        {
            return;
        }

        PushScopeFrameOnCurrentThread(scopeName, startTimestamp);
    }

    /// <summary>
    ///     结束由 <see cref="EnterExternalScope" /> 压入的外部作用域并提交包含/独占耗时；若栈中无匹配帧则按普通 <see cref="RecordScope" /> 记入。
    /// </summary>
    /// <param name="scopeName">作用域名称。</param>
    /// <param name="elapsedTicks">已流逝的高精度计时器刻度。</param>
    internal void ExitExternalScope(string scopeName, long elapsedTicks)
    {
        if (string.IsNullOrEmpty(scopeName))
        {
            return;
        }

        var safeElapsed = Math.Max(0L, elapsedTicks);
        var exclusive = PopScopeExclusiveTicks(scopeName, startTimestamp: 0L, matchTimestamp: false, safeElapsed);
        if (elapsedTicks > 0 && IsDetailedScopeSamplingActive)
        {
            RecordScopeCore(scopeName, elapsedTicks, exclusive);
        }
    }

    /// <inheritdoc />
    public void EndScope(string scopeName, long startTimestamp)
    {
        var elapsed = Stopwatch.GetTimestamp() - startTimestamp;
        var exclusive = PopScopeExclusiveTicks(scopeName, startTimestamp, matchTimestamp: true, elapsed);
        if (elapsed > 0)
        {
            RecordScopeCore(scopeName, elapsed, exclusive);
        }
    }

    private void PushScopeFrameOnCurrentThread(string scopeName, long startTimestamp)
    {
        var stack = _currentThreadScopeStack;
        if (stack is null)
        {
            stack = new ThreadScopeStack();
            _currentThreadScopeStack = stack;
        }

        if (!stack.RegisteredMonitor.TryGetTarget(out var registered) || !ReferenceEquals(registered, this))
        {
            RegisterThreadStack(stack);
        }

        bool needTrackThis;
        RuntimePerformanceMonitor? evictedMonitor = null;
        var needCheckEvicted = false;
        lock (stack.Sync)
        {
            var hadThisMonitorBefore = HasMonitorFrameLocked(stack, this);
            if (stack.Depth < stack.Frames.Length)
            {
                stack.Frames[stack.Depth++] = new ScopeStackFrame
                {
                    Monitor = this,
                    ScopeName = scopeName,
                    StartTimestamp = startTimestamp,
                    ChildTicks = 0L,
                };
            }
            else
            {
                // 栈满时淘汰最旧帧以腾出栈顶空间，防止重复遗弃内层作用域导致当前线程永久停留在溢出分支。
                evictedMonitor = stack.Frames[0].Monitor;
                Array.Copy(stack.Frames, 1, stack.Frames, 0, stack.Frames.Length - 1);
                stack.Frames[^1] = new ScopeStackFrame
                {
                    Monitor = this,
                    ScopeName = scopeName,
                    StartTimestamp = startTimestamp,
                    ChildTicks = 0L,
                };
                if (evictedMonitor is not null && !ReferenceEquals(evictedMonitor, this))
                {
                    needCheckEvicted = !HasMonitorFrameLocked(stack, evictedMonitor);
                }
            }

            needTrackThis = !hadThisMonitorBefore;
        }

        if (needTrackThis)
        {
            ReconcileActiveThreadStack(this, stack);
        }

        if (needCheckEvicted && evictedMonitor is not null)
        {
            ReconcileActiveThreadStack(evictedMonitor, stack);
        }
    }

    private void RegisterThreadStack(ThreadScopeStack stack)
    {
        lock (_sync)
        {
            var alreadyRegistered = false;
            for (var i = _registeredThreadStacks.Count - 1; i >= 0; i--)
            {
                if (!_registeredThreadStacks[i].TryGetTarget(out var existing))
                {
                    _registeredThreadStacks.RemoveAt(i);
                    continue;
                }

                if (ReferenceEquals(existing, stack))
                {
                    alreadyRegistered = true;
                }
            }

            if (!alreadyRegistered)
            {
                _registeredThreadStacks.Add(new WeakReference<ThreadScopeStack>(stack));
            }

            stack.RegisteredMonitor.SetTarget(this);
        }
    }

    private void PruneDeadThreadStacksLocked()
    {
        for (var i = _registeredThreadStacks.Count - 1; i >= 0; i--)
        {
            if (!_registeredThreadStacks[i].TryGetTarget(out _))
            {
                _registeredThreadStacks.RemoveAt(i);
            }
        }
    }

    private long PopScopeExclusiveTicks(string scopeName, long startTimestamp, bool matchTimestamp, long elapsed)
    {
        var currentStack = _currentThreadScopeStack;
        if (currentStack is not null &&
            TryPopFromStack(
                currentStack,
                scopeName,
                startTimestamp,
                matchTimestamp,
                holdingMonitorSync: false,
                elapsed,
                out var exclusive,
                out var maybeMonitorEmpty))
        {
            if (maybeMonitorEmpty)
            {
                ReconcileActiveThreadStack(this, currentStack);
            }

            return exclusive;
        }

        if (!matchTimestamp)
        {
            return elapsed;
        }

        // 跨线程释放（如跨越 await 在另一线程池线程 Dispose）时，按 _sync -> stack.Sync 固定锁顺序定位原帧并安全清理。
        lock (_sync)
        {
            for (var i = _registeredThreadStacks.Count - 1; i >= 0; i--)
            {
                if (!_registeredThreadStacks[i].TryGetTarget(out var candidate))
                {
                    _registeredThreadStacks.RemoveAt(i);
                    continue;
                }

                if (ReferenceEquals(candidate, currentStack))
                {
                    continue;
                }

                if (TryPopFromStack(
                    candidate,
                    scopeName,
                    startTimestamp,
                    matchTimestamp: true,
                    holdingMonitorSync: true,
                    elapsed,
                    out var remoteExclusive,
                    out _))
                {
                    return remoteExclusive;
                }
            }
        }

        return elapsed;
    }

    private bool TryPopFromStack(
        ThreadScopeStack stack,
        string scopeName,
        long startTimestamp,
        bool matchTimestamp,
        bool holdingMonitorSync,
        long elapsed,
        out long exclusive,
        out bool maybeMonitorEmpty)
    {
        lock (stack.Sync)
        {
            var matchIndex = FindMatchingFrameIndex(stack, scopeName, startTimestamp, matchTimestamp);
            if (matchIndex < 0)
            {
                exclusive = elapsed;
                maybeMonitorEmpty = false;
                return false;
            }

            var childTicks = stack.Frames[matchIndex].ChildTicks;

            // 仅移除匹配帧本身并前移其上方的内层活跃帧，避免乱序释放时误清空无关内层作用域。
            var remainingTail = stack.Depth - 1 - matchIndex;
            if (remainingTail > 0)
            {
                Array.Copy(stack.Frames, matchIndex + 1, stack.Frames, matchIndex, remainingTail);
            }

            stack.Depth--;
            stack.Frames[stack.Depth] = default;

            if (matchIndex > 0 && ReferenceEquals(stack.Frames[matchIndex - 1].Monitor, this) && elapsed > 0)
            {
                stack.Frames[matchIndex - 1].ChildTicks += elapsed;
            }

            var monitorEmpty = !HasMonitorFrameLocked(stack, this);
            exclusive = Math.Max(0L, elapsed - childTicks);
            if (holdingMonitorSync)
            {
                if (monitorEmpty)
                {
                    _activeThreadStacks.Remove(stack);
                }

                maybeMonitorEmpty = false;
            }
            else
            {
                maybeMonitorEmpty = monitorEmpty;
            }

            return true;
        }
    }

    private static bool HasMonitorFrameLocked(ThreadScopeStack stack, RuntimePerformanceMonitor monitor)
    {
        for (var i = 0; i < stack.Depth; i++)
        {
            if (ReferenceEquals(stack.Frames[i].Monitor, monitor))
            {
                return true;
            }
        }

        return false;
    }

    private static void ReconcileActiveThreadStack(RuntimePerformanceMonitor monitor, ThreadScopeStack stack)
    {
        lock (monitor._sync)
        {
            lock (stack.Sync)
            {
                if (HasMonitorFrameLocked(stack, monitor))
                {
                    monitor._activeThreadStacks.Add(stack);
                }
                else
                {
                    monitor._activeThreadStacks.Remove(stack);
                }
            }
        }
    }

    private int FindMatchingFrameIndex(
        ThreadScopeStack stack,
        string scopeName,
        long startTimestamp,
        bool matchTimestamp)
    {
        for (var i = stack.Depth - 1; i >= 0; i--)
        {
            ref readonly var frame = ref stack.Frames[i];
            if (!ReferenceEquals(frame.Monitor, this) ||
                !string.Equals(frame.ScopeName, scopeName, StringComparison.Ordinal))
            {
                continue;
            }

            if (!matchTimestamp || frame.StartTimestamp == startTimestamp)
            {
                return i;
            }
        }

        return -1;
    }

    /// <inheritdoc />
    public void RecordScope(string scopeName, long elapsedTimestampTicks)
    {
        RecordScopeCore(scopeName, elapsedTimestampTicks, elapsedTimestampTicks);
    }

    private void RecordScopeCore(string scopeName, long inclusiveTicks, long exclusiveTicks)
    {
        var options = _options;
        if (!options.Enabled || !options.DetailedScopesEnabled || inclusiveTicks <= 0 || string.IsNullOrEmpty(scopeName))
        {
            return;
        }

        lock (_sync)
        {
            if (!_scopeIndex.TryGetValue(scopeName, out var idx))
            {
                idx = RegisterScopeSlotLocked(scopeName);
            }

            _scopeSlots[idx].CurrentFrameTicks += inclusiveTicks;
            _scopeSlots[idx].CurrentFrameExclusiveTicks += Math.Max(0L, exclusiveTicks);
        }
    }

    /// <inheritdoc />
    public void SetGauge(string key, double value)
    {
        if (string.IsNullOrEmpty(key) || !double.IsFinite(value))
        {
            return;
        }

        lock (_sync)
        {
            if (!_gaugeIndex.TryGetValue(key, out var idx))
            {
                idx = RegisterGaugeSlotLocked(key);
            }

            _gaugeSlots[idx].Value = value;
        }
    }
}
