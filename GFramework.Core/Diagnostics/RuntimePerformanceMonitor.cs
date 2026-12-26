// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Globalization;
using System.Text;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Events;
using Microsoft.Extensions.Logging;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     零稳态分配运行时性能监控器与看门狗实现：
///     使用固定环形缓冲、预索引阶段槽位与冷却限流，在不触发告警的稳态帧循环中不产生托管堆分配。
/// </summary>
/// <remarks>
///     线程安全契约：所有公开方法均可跨线程安全调用（内部通过互斥锁保护共享状态）；
///     <see cref="RecordFrame(double)" /> 假定由主帧循环按帧顺序调用；
///     <see cref="AlertRaised" /> 与可选 <see cref="ILogger" /> 日志输出均在释放内部锁后于触发 <see cref="RecordFrame(double)" /> 的调用线程上同步派发，避免订阅方回调造成死锁。
/// </remarks>
public sealed class RuntimePerformanceMonitor : IRuntimePerformanceMonitor
{
    private const int InitialSlotCapacity = 32;
    private const int MaxScopeStackDepth = 32;
    private static readonly double TicksToMs = 1000.0 / Stopwatch.Frequency;

    [ThreadStatic]
    private static ThreadScopeStack? _currentThreadScopeStack;

    private sealed class ThreadScopeStack
    {
#if NET9_0_OR_GREATER
        public readonly Lock Sync = new();
#else
        public readonly object Sync = new();
#endif
        public readonly ScopeStackFrame[] Frames = new ScopeStackFrame[MaxScopeStackDepth];
        public int Depth;
        public readonly WeakReference<RuntimePerformanceMonitor> RegisteredMonitor = new(null!);
    }

    private struct ScopeStackFrame
    {
        public RuntimePerformanceMonitor Monitor;
        public string ScopeName;
        public long StartTimestamp;
        public long ChildTicks;
    }

    private struct ScopeSlot
    {
        public string Name;
        public long CurrentFrameTicks;
        public long CurrentFrameExclusiveTicks;
        public double LastMs;
        public double TotalMs;
        public double MaxMs;
        public double ExclusiveLastMs;
        public double ExclusiveTotalMs;
        public double ExclusiveMaxMs;
        public long SampleCount;
    }

    private struct GaugeSlot
    {
        public string Key;
        public double Value;
    }

#if NET9_0_OR_GREATER
    private readonly Lock _sync = new();
#else
    private readonly object _sync = new();
#endif
    private readonly ILogger? _logger;
    private double[] _frameMsRing;
    private double[] _sortedScratch;
    private readonly HashSet<string> _suppressions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _scopeIndex = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _gaugeIndex = new(StringComparer.Ordinal);
    private readonly Queue<PerformanceAlert> _alertHistory;
    private readonly List<WeakReference<ThreadScopeStack>> _registeredThreadStacks = [];
    // 仅在线程栈存在归属当前监控器的未释放活动帧时短暂强引用该栈，防止工作线程退出后在跨线程 Dispose 前被 GC 回收；
    // 当该栈不再持有当前监控器帧时立即移出集合，保留已退出空闲线程栈可被 GC 回收的能力。
    // 锁顺序不变量：同时需要 monitor._sync 与 stack.Sync 时，始终严格先锁 monitor._sync 再锁 stack.Sync，且不同时持有两个监控器的 _sync。
    private readonly HashSet<ThreadScopeStack> _activeThreadStacks = [];

    private ScopeSlot[] _scopeSlots = new ScopeSlot[InitialSlotCapacity];
    private int _scopeCount;
    private GaugeSlot[] _gaugeSlots = new GaugeSlot[InitialSlotCapacity];
    private int _gaugeCount;

    private volatile RuntimePerformanceOptions _options;
    private int _suppressionCount;
    private int _ringHead;
    private int _ringCount;
    private double _ringSumMs;
    private double _lastFrameMs;
    private long _totalFrames;
    private long _totalAlerts;
    private double _elapsedSeconds;
    private double _sustainedBadSeconds;
    private double _lastSpikeAlertAt = double.NegativeInfinity;
    private double _lastSustainedAlertAt = double.NegativeInfinity;
    private double _lastScopeAlertAt = double.NegativeInfinity;
    private double _lastGcAlertAt = double.NegativeInfinity;
    private int _graceFramesRemaining;
    private int _startupWarmupFramesConsumed;

    private int _lastGc0;
    private int _lastGc1;
    private int _lastGc2;
    private long _lastAllocatedBytes;
    private bool _gcBaselineInitialized;
    private bool _allocBaselineInitialized;
    private int _gc0Delta;
    private int _gc1Delta;
    private int _gc2Delta;
    private long _allocatedBytesLastFrame;
    private long _totalGc0;
    private long _totalGc1;
    private long _totalGc2;
    private long _peakAllocatedBytesPerFrame;
    private long _totalAllocatedBytes;
    private long _frameSpikeAlertCount;
    private long _severeFrameSpikeAlertCount;
    private long _sustainedDegradationAlertCount;
    private long _scopeBudgetAlertCount;
    private long _gcSpikeAlertCount;

    /// <summary>
    ///     使用指定配置与可选标准日志器初始化运行时性能监控器。
    /// </summary>
    /// <param name="options">可选初始配置；为空时使用低消耗默认配置。</param>
    /// <param name="logger">可选标准日志器；当 <see cref="RuntimePerformanceOptions.AutoLogWarnings" /> 开启时自动记录警告。</param>
    public RuntimePerformanceMonitor(RuntimePerformanceOptions? options = null, ILogger? logger = null)
    {
        _options = NormalizeCopy(options ?? new RuntimePerformanceOptions());
        _logger = logger;
        _frameMsRing = new double[_options.RollingWindowFrames];
        _sortedScratch = new double[_options.RollingWindowFrames];
        _alertHistory = new Queue<PerformanceAlert>(_options.MaxAlertHistory);
    }

    /// <inheritdoc />
    public event EventHandler<PerformanceAlertEventArgs>? AlertRaised;

    /// <inheritdoc />
    public bool IsEnabled => _options.Enabled;

    /// <inheritdoc />
    public RuntimePerformanceOptions Options
    {
        get
        {
            lock (_sync)
            {
                return NormalizeCopy(_options);
            }
        }
    }

    /// <inheritdoc />
    public bool IsSuppressed => Volatile.Read(ref _suppressionCount) > 0;

    /// <inheritdoc />
    public bool IsDetailedScopeSamplingActive
    {
        get
        {
            var options = _options;
            return options.Enabled && options.DetailedScopesEnabled && Volatile.Read(ref _suppressionCount) == 0;
        }
    }

    /// <inheritdoc />
    public void Configure(Action<RuntimePerformanceOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        lock (_sync)
        {
            var copy = NormalizeCopy(_options);
            configure(copy);
            var next = NormalizeCopy(copy);
            if (next.RollingWindowFrames != _frameMsRing.Length)
            {
                ResizeFrameRingLocked(next.RollingWindowFrames);
            }

            while (_alertHistory.Count > next.MaxAlertHistory)
            {
                _alertHistory.Dequeue();
            }

            var wasEnabled = _options.Enabled;
            _options = next;

            if ((!_options.GcTrackingEnabled && !_options.AlwaysTrackGcDeltas) || wasEnabled != _options.Enabled)
            {
                _gcBaselineInitialized = false;
            }

            if (!_options.GcTrackingEnabled || wasEnabled != _options.Enabled)
            {
                _allocBaselineInitialized = false;
            }

            if (!_options.Enabled || wasEnabled != _options.Enabled)
            {
                ClearCurrentFrameScopesLocked();
                _sustainedBadSeconds = 0.0;
            }
        }
    }

    private void ResizeFrameRingLocked(int newCapacity)
    {
        var newRing = new double[newCapacity];
        var keep = Math.Min(_ringCount, newCapacity);
        var start = (_ringHead - keep + _frameMsRing.Length) % _frameMsRing.Length;
        var sum = 0.0;
        for (var i = 0; i < keep; i++)
        {
            var sample = _frameMsRing[(start + i) % _frameMsRing.Length];
            newRing[i] = sample;
            sum += sample;
        }

        _frameMsRing = newRing;
        _sortedScratch = new double[newCapacity];
        _ringCount = keep;
        _ringHead = keep % newCapacity;
        _ringSumMs = sum;
    }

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

    /// <summary>
    ///     创建独立的配置副本，并将窗口容量、历史上限与告警阈值限制在支持的范围内。
    /// </summary>
    /// <param name="source">要复制的配置；不会修改原对象。</param>
    /// <returns>经过边界钳制且不与原对象共享状态的配置副本。</returns>
    internal static RuntimePerformanceOptions NormalizeCopy(RuntimePerformanceOptions source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new RuntimePerformanceOptions
        {
            Enabled = source.Enabled,
            DetailedScopesEnabled = source.DetailedScopesEnabled,
            GcTrackingEnabled = source.GcTrackingEnabled,
            AlwaysTrackGcDeltas = source.AlwaysTrackGcDeltas,
            AutoLogWarnings = source.AutoLogWarnings,
            RollingWindowFrames = Math.Clamp(source.RollingWindowFrames, 16, 1200),
            SpikeFrameMs = NormalizePositive(source.SpikeFrameMs, 33.3, 4.0),
            SevereSpikeFrameMs = NormalizePositive(source.SevereSpikeFrameMs, 50.0, 8.0),
            SustainedAvgFrameMs = NormalizePositive(source.SustainedAvgFrameMs, 22.0, 4.0),
            SustainedDurationSeconds = NormalizePositive(source.SustainedDurationSeconds, 3.0, 0.5),
            SpikeAlertCooldownSeconds = NormalizePositive(source.SpikeAlertCooldownSeconds, 3.0, 0.2),
            SustainedAlertCooldownSeconds = NormalizePositive(source.SustainedAlertCooldownSeconds, 8.0, 0.5),
            ScopeBudgetMs = NormalizePositive(source.ScopeBudgetMs, 12.0, 1.0),
            GcAllocAlertBytesPerFrame = NormalizePositive(source.GcAllocAlertBytesPerFrame, 512 * 1024, 16 * 1024),
            MaxAlertHistory = Math.Clamp(source.MaxAlertHistory, 16, 1000),
            StartupWarmupFrames = Math.Clamp(source.StartupWarmupFrames, 0, 600),
        };
    }

    private static double NormalizePositive(double value, double fallback, double minimum) =>
        double.IsFinite(value) ? Math.Max(minimum, value) : fallback;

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

    /// <inheritdoc />
    public void Suppress(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return;
        }

        lock (_sync)
        {
            _suppressions.Add(reason);
            Volatile.Write(ref _suppressionCount, _suppressions.Count);
            _sustainedBadSeconds = 0.0;
        }
    }

    /// <inheritdoc />
    public void Resume(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return;
        }

        lock (_sync)
        {
            if (_suppressions.Remove(reason))
            {
                Volatile.Write(ref _suppressionCount, _suppressions.Count);
                if (_suppressions.Count == 0)
                {
                    _graceFramesRemaining = 2;
                    _sustainedBadSeconds = 0.0;
                    _gcBaselineInitialized = false;
                }
            }
        }
    }

    /// <inheritdoc />
    public void RecordFrame(double frameDeltaSeconds)
    {
        var initialOptions = _options;
        if (!initialOptions.Enabled || !double.IsFinite(frameDeltaSeconds) || frameDeltaSeconds < 0.0)
        {
            return;
        }

        PerformanceAlert? firstAlert = null;
        List<PerformanceAlert>? extraAlerts = null;
        bool shouldAutoLog;
        lock (_sync)
        {
            var options = _options;
            if (!options.Enabled)
            {
                return;
            }

            var inStartupWarmup = _totalFrames == 0 && _startupWarmupFramesConsumed < options.StartupWarmupFrames;
            if (_suppressions.Count > 0 || inStartupWarmup || _graceFramesRemaining > 0)
            {
                if (_suppressions.Count == 0)
                {
                    if (inStartupWarmup)
                    {
                        _startupWarmupFramesConsumed++;
                    }
                    else if (_graceFramesRemaining > 0)
                    {
                        _graceFramesRemaining--;
                    }
                }

                ClearCurrentFrameScopesLocked();
                return;
            }

            var frameMs = frameDeltaSeconds * 1000.0;
            _elapsedSeconds += frameDeltaSeconds;
            _totalFrames++;
            _lastFrameMs = frameMs;
            PushFrameToRingLocked(frameMs);
            var (topScopeName, topScopeMs) = CommitCurrentFrameScopesLocked();
            UpdateGcMetricsLocked();
            EvaluateAlertsLocked(frameDeltaSeconds, frameMs, topScopeName, topScopeMs, ref firstAlert, ref extraAlerts);
            shouldAutoLog = options.AutoLogWarnings;
        }

        if (firstAlert is { } alert)
        {
            DispatchAlert(alert, shouldAutoLog);
            if (extraAlerts is not null)
            {
                for (var i = 0; i < extraAlerts.Count; i++)
                {
                    DispatchAlert(extraAlerts[i], shouldAutoLog);
                }
            }
        }
    }

    private void DispatchAlert(PerformanceAlert alert, bool shouldAutoLog)
    {
        if (shouldAutoLog)
        {
            try
            {
                _logger?.LogWarning("{PerformanceAlert}", alert.Message);
            }
            catch
            {
                // 隔离自动警告日志写入异常，确保已进入冷却的当前告警及后续复合告警仍能通知所有订阅方。
            }
        }

        ObserverNotification.Notify(AlertRaised, this, new PerformanceAlertEventArgs(alert), _logger);
    }

    /// <inheritdoc />
    public void Reset()
    {
        lock (_sync)
        {
            ResetCountersLocked();
            ResetScopesLocked();
        }
    }

    private void ResetCountersLocked()
    {
        Array.Clear(_frameMsRing);
        _ringHead = 0;
        _ringCount = 0;
        _ringSumMs = 0.0;
        _lastFrameMs = 0.0;
        _totalFrames = 0;
        _totalAlerts = 0;
        _elapsedSeconds = 0.0;
        _sustainedBadSeconds = 0.0;
        _lastSpikeAlertAt = double.NegativeInfinity;
        _lastSustainedAlertAt = double.NegativeInfinity;
        _lastScopeAlertAt = double.NegativeInfinity;
        _lastGcAlertAt = double.NegativeInfinity;
        _startupWarmupFramesConsumed = 0;
        _gcBaselineInitialized = false;
        _allocBaselineInitialized = false;
        _gc0Delta = 0;
        _gc1Delta = 0;
        _gc2Delta = 0;
        _allocatedBytesLastFrame = 0;
        _totalGc0 = 0;
        _totalGc1 = 0;
        _totalGc2 = 0;
        _peakAllocatedBytesPerFrame = 0;
        _totalAllocatedBytes = 0;
        _frameSpikeAlertCount = 0;
        _severeFrameSpikeAlertCount = 0;
        _sustainedDegradationAlertCount = 0;
        _scopeBudgetAlertCount = 0;
        _gcSpikeAlertCount = 0;
        _alertHistory.Clear();
    }

    private void ResetScopesLocked()
    {
        for (var i = 0; i < _scopeCount; i++)
        {
            _scopeSlots[i].CurrentFrameTicks = 0;
            _scopeSlots[i].CurrentFrameExclusiveTicks = 0;
            _scopeSlots[i].LastMs = 0.0;
            _scopeSlots[i].TotalMs = 0.0;
            _scopeSlots[i].MaxMs = 0.0;
            _scopeSlots[i].ExclusiveLastMs = 0.0;
            _scopeSlots[i].ExclusiveTotalMs = 0.0;
            _scopeSlots[i].ExclusiveMaxMs = 0.0;
            _scopeSlots[i].SampleCount = 0;
        }
    }

    /// <inheritdoc />
    public RuntimePerformanceSnapshot CaptureSnapshot()
    {
        lock (_sync)
        {
            PruneDeadThreadStacksLocked();
            var (avgMs, p95Ms, maxMs) = ComputeWindowStatsLocked();
            var fps = avgMs > 0.001 ? 1000.0 / avgMs : 0.0;
            var scopes = BuildScopeStatsLocked();
            var gauges = new Dictionary<string, double>(_gaugeCount + 11, StringComparer.Ordinal);
            for (var i = 0; i < _gaugeCount; i++)
            {
                gauges[_gaugeSlots[i].Key] = _gaugeSlots[i].Value;
            }

            PopulateBuiltInDiagnosticGaugesLocked(gauges);

            return new RuntimePerformanceSnapshot(
                DateTime.UtcNow,
                _ringCount,
                _totalFrames,
                _lastFrameMs,
                avgMs,
                p95Ms,
                maxMs,
                fps,
                _gc0Delta,
                _gc1Delta,
                _gc2Delta,
                _allocatedBytesLastFrame,
                _totalAlerts,
                scopes,
                gauges,
                [.. _alertHistory]);
        }
    }

    /// <summary>
    ///     将性能快照格式化为可读的多行文本摘要。
    /// </summary>
    /// <param name="snapshot">运行时性能快照。</param>
    /// <returns>格式化后的多行诊断文本。</returns>
    public static string FormatSummary(RuntimePerformanceSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var sb = new StringBuilder(512);
        sb.AppendLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Performance Summary | frames={snapshot.TotalFrames} (window={snapshot.SampledFrames}) avg={snapshot.AverageFrameMs:0.00}ms p95={snapshot.P95FrameMs:0.00}ms max={snapshot.MaxFrameMs:0.00}ms fps={snapshot.EstimatedFps:0.0} alerts={snapshot.TotalAlertCount}"));

        AppendGcSummary(sb, snapshot);
        AppendAlertBreakdown(sb, snapshot);

        if (snapshot.Scopes.Count > 0)
        {
            sb.AppendLine("Top Scopes:");
            var limit = Math.Min(10, snapshot.Scopes.Count);
            for (var i = 0; i < limit; i++)
            {
                var sc = snapshot.Scopes[i];
                sb.AppendLine(string.Create(
                    CultureInfo.InvariantCulture,
                    $"  - {sc.Name,-24} last={sc.LastMs,6:0.00}ms avg={sc.AverageMs,6:0.00}ms max={sc.MaxMs,6:0.00}ms n={sc.SampleCount}"));
            }
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>
    ///     将单条告警记录与当前快照指标格式化为单行结构化日志。
    /// </summary>
    /// <param name="alert">触发的告警记录。</param>
    /// <param name="snapshot">告警时刻的性能快照。</param>
    /// <returns>单行结构化告警日志文本。</returns>
    public static string FormatAlertLine(PerformanceAlert alert, RuntimePerformanceSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        snapshot.Gauges.TryGetValue("render.draw_calls", out var drawCalls);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{alert.TimestampUtc:HH:mm:ss.fff}Z {alert.Message} dc={drawCalls:0} gc={snapshot.GcGen0Delta}/{snapshot.GcGen1Delta}/{snapshot.GcGen2Delta} alloc={snapshot.AllocatedBytesLastFrame / 1024.0:0.0}KB");
    }

    private int RegisterScopeSlotLocked(string scopeName)
    {
        if (_scopeCount >= _scopeSlots.Length)
        {
            Array.Resize(ref _scopeSlots, _scopeSlots.Length * 2);
        }

        var idx = _scopeCount++;
        _scopeSlots[idx].Name = scopeName;
        _scopeIndex[scopeName] = idx;
        return idx;
    }

    private int RegisterGaugeSlotLocked(string key)
    {
        if (_gaugeCount >= _gaugeSlots.Length)
        {
            Array.Resize(ref _gaugeSlots, _gaugeSlots.Length * 2);
        }

        var idx = _gaugeCount++;
        _gaugeSlots[idx].Key = key;
        _gaugeIndex[key] = idx;
        return idx;
    }

    private void PushFrameToRingLocked(double frameMs)
    {
        if (_ringCount == _frameMsRing.Length)
        {
            _ringSumMs -= _frameMsRing[_ringHead];
        }
        else
        {
            _ringCount++;
        }

        _frameMsRing[_ringHead] = frameMs;
        _ringSumMs += frameMs;
        _ringHead++;
        if (_ringHead >= _frameMsRing.Length)
        {
            _ringHead = 0;
        }
    }

    private void ClearCurrentFrameScopesLocked()
    {
        for (var i = 0; i < _scopeCount; i++)
        {
            _scopeSlots[i].CurrentFrameTicks = 0;
            _scopeSlots[i].CurrentFrameExclusiveTicks = 0;
        }
    }

    private (string TopName, double TopMs) CommitCurrentFrameScopesLocked()
    {
        var topName = string.Empty;
        var topMs = 0.0;
        for (var i = 0; i < _scopeCount; i++)
        {
            var ticks = _scopeSlots[i].CurrentFrameTicks;
            var exclusiveTicks = _scopeSlots[i].CurrentFrameExclusiveTicks;
            _scopeSlots[i].CurrentFrameTicks = 0;
            _scopeSlots[i].CurrentFrameExclusiveTicks = 0;
            if (ticks <= 0)
            {
                _scopeSlots[i].LastMs = 0.0;
                _scopeSlots[i].ExclusiveLastMs = 0.0;
                continue;
            }

            var ms = ticks * TicksToMs;
            var exclusiveMs = exclusiveTicks * TicksToMs;
            _scopeSlots[i].LastMs = ms;
            _scopeSlots[i].TotalMs += ms;
            if (ms > _scopeSlots[i].MaxMs)
            {
                _scopeSlots[i].MaxMs = ms;
            }

            _scopeSlots[i].ExclusiveLastMs = exclusiveMs;
            _scopeSlots[i].ExclusiveTotalMs += exclusiveMs;
            if (exclusiveMs > _scopeSlots[i].ExclusiveMaxMs)
            {
                _scopeSlots[i].ExclusiveMaxMs = exclusiveMs;
            }

            _scopeSlots[i].SampleCount++;
            if (ms > topMs)
            {
                topMs = ms;
                topName = _scopeSlots[i].Name;
            }
        }

        return (topName, topMs);
    }

    private void UpdateGcMetricsLocked()
    {
        var trackAlloc = _options.GcTrackingEnabled;
        if (!trackAlloc && !_options.AlwaysTrackGcDeltas)
        {
            return;
        }

        var g0 = GC.CollectionCount(0);
        var g1 = GC.CollectionCount(1);
        var g2 = GC.CollectionCount(2);
        if (!_gcBaselineInitialized)
        {
            _lastGc0 = g0;
            _lastGc1 = g1;
            _lastGc2 = g2;
            _gc0Delta = 0;
            _gc1Delta = 0;
            _gc2Delta = 0;
            _gcBaselineInitialized = true;
            UpdateAllocationMetricsLocked(trackAlloc, forceResetBaseline: true);
            return;
        }

        _gc0Delta = Math.Max(0, g0 - _lastGc0);
        _gc1Delta = Math.Max(0, g1 - _lastGc1);
        _gc2Delta = Math.Max(0, g2 - _lastGc2);
        _totalGc0 += _gc0Delta;
        _totalGc1 += _gc1Delta;
        _totalGc2 += _gc2Delta;
        _lastGc0 = g0;
        _lastGc1 = g1;
        _lastGc2 = g2;
        UpdateAllocationMetricsLocked(trackAlloc, forceResetBaseline: false);
    }

    private void UpdateAllocationMetricsLocked(bool trackAlloc, bool forceResetBaseline)
    {
        if (!trackAlloc)
        {
            _allocBaselineInitialized = false;
            _allocatedBytesLastFrame = 0;
            return;
        }

        var alloc = GC.GetTotalAllocatedBytes(precise: false);
        if (forceResetBaseline || !_allocBaselineInitialized)
        {
            _lastAllocatedBytes = alloc;
            _allocBaselineInitialized = true;
            _allocatedBytesLastFrame = 0;
            return;
        }

        _allocatedBytesLastFrame = Math.Max(0L, alloc - _lastAllocatedBytes);
        _totalAllocatedBytes += _allocatedBytesLastFrame;
        if (_allocatedBytesLastFrame > _peakAllocatedBytesPerFrame)
        {
            _peakAllocatedBytesPerFrame = _allocatedBytesLastFrame;
        }

        _lastAllocatedBytes = alloc;
    }

    private void EvaluateAlertsLocked(
        double frameDeltaSeconds,
        double frameMs,
        string topScopeName,
        double topScopeMs,
        ref PerformanceAlert? firstAlert,
        ref List<PerformanceAlert>? extraAlerts)
    {
        var options = _options;
        var avgMs = _ringCount > 0 ? _ringSumMs / _ringCount : frameMs;
        if (_ringCount >= 15 && avgMs >= options.SustainedAvgFrameMs)
        {
            _sustainedBadSeconds += frameDeltaSeconds;
        }
        else
        {
            _sustainedBadSeconds = 0.0;
        }

        // 严重帧尖刺与普通帧尖刺共享同一帧耗维度，二者互斥；其余独立维度（持续退化、阶段超预算、GC 尖刺）各自独立评估，
        // 避免同帧并发发生时高优先级帧尖刺吞掉 GC 或阶段归因告警计数。
        if (frameMs >= options.SevereSpikeFrameMs && _elapsedSeconds - _lastSpikeAlertAt >= options.SpikeAlertCooldownSeconds)
        {
            _lastSpikeAlertAt = _elapsedSeconds;
            AppendAlert(RecordAlertLocked(PerformanceAlertKind.SevereFrameSpike, frameMs, avgMs, topScopeName, topScopeMs), ref firstAlert, ref extraAlerts);
        }
        else if (frameMs >= options.SpikeFrameMs && _elapsedSeconds - _lastSpikeAlertAt >= options.SpikeAlertCooldownSeconds)
        {
            _lastSpikeAlertAt = _elapsedSeconds;
            AppendAlert(RecordAlertLocked(PerformanceAlertKind.FrameSpike, frameMs, avgMs, topScopeName, topScopeMs), ref firstAlert, ref extraAlerts);
        }

        if (_sustainedBadSeconds >= options.SustainedDurationSeconds &&
            _elapsedSeconds - _lastSustainedAlertAt >= options.SustainedAlertCooldownSeconds)
        {
            _lastSustainedAlertAt = _elapsedSeconds;
            _sustainedBadSeconds = 0.0;
            AppendAlert(RecordAlertLocked(PerformanceAlertKind.SustainedDegradation, frameMs, avgMs, topScopeName, topScopeMs), ref firstAlert, ref extraAlerts);
        }

        if (options.DetailedScopesEnabled &&
            topScopeMs >= options.ScopeBudgetMs &&
            _elapsedSeconds - _lastScopeAlertAt >= options.SpikeAlertCooldownSeconds)
        {
            _lastScopeAlertAt = _elapsedSeconds;
            AppendAlert(RecordAlertLocked(PerformanceAlertKind.ScopeBudgetExceeded, frameMs, avgMs, topScopeName, topScopeMs), ref firstAlert, ref extraAlerts);
        }

        if (options.GcTrackingEnabled &&
            (_gc2Delta > 0 || _allocatedBytesLastFrame >= options.GcAllocAlertBytesPerFrame) &&
            _elapsedSeconds - _lastGcAlertAt >= options.SpikeAlertCooldownSeconds)
        {
            _lastGcAlertAt = _elapsedSeconds;
            AppendAlert(RecordAlertLocked(PerformanceAlertKind.GcSpike, frameMs, avgMs, topScopeName, topScopeMs), ref firstAlert, ref extraAlerts);
        }
    }

    private static void AppendAlert(
        PerformanceAlert alert,
        ref PerformanceAlert? firstAlert,
        ref List<PerformanceAlert>? extraAlerts)
    {
        if (firstAlert is null)
        {
            firstAlert = alert;
            return;
        }

        (extraAlerts ??= new List<PerformanceAlert>(3)).Add(alert);
    }

    private PerformanceAlert RecordAlertLocked(
        PerformanceAlertKind kind,
        double frameMs,
        double avgMs,
        string topScopeName,
        double topScopeMs)
    {
        var (_, p95Ms, _) = ComputeWindowStatsLocked();
        var fps = avgMs > 0.001 ? 1000.0 / avgMs : 0.0;
        var safeScopeName = string.IsNullOrEmpty(topScopeName)
            ? string.Empty
            : topScopeName.Replace('\r', ' ').Replace('\n', ' ');
        var scopePart = string.IsNullOrEmpty(safeScopeName)
            ? "top=none"
            : string.Create(CultureInfo.InvariantCulture, $"top={safeScopeName}:{topScopeMs:0.00}ms");
        var gcPart = kind == PerformanceAlertKind.GcSpike
            ? string.Create(
                CultureInfo.InvariantCulture,
                $" gc={_gc0Delta}/{_gc1Delta}/{_gc2Delta} alloc={_allocatedBytesLastFrame / 1024.0:0.0}KB")
            : string.Empty;
        var msg = string.Create(
            CultureInfo.InvariantCulture,
            $"[PerfWatchdog] {kind} frame={frameMs:0.0}ms avg={avgMs:0.0}ms p95={p95Ms:0.0}ms fps={fps:0.0} {scopePart}{gcPart}");

        var alert = new PerformanceAlert(
            DateTime.UtcNow, kind, frameMs, avgMs, p95Ms, fps, topScopeName, topScopeMs, msg);
        _totalAlerts++;
        IncrementAlertKindCountLocked(kind);
        if (_alertHistory.Count >= _options.MaxAlertHistory)
        {
            _alertHistory.Dequeue();
        }

        _alertHistory.Enqueue(alert);
        return alert;
    }

    private (double AvgMs, double P95Ms, double MaxMs) ComputeWindowStatsLocked()
    {
        if (_ringCount == 0)
        {
            return (0.0, 0.0, 0.0);
        }

        Array.Copy(_frameMsRing, 0, _sortedScratch, 0, _ringCount);
        Array.Sort(_sortedScratch, 0, _ringCount);
        var avg = _ringSumMs / _ringCount;
        var p95Idx = Math.Clamp((int)Math.Ceiling(_ringCount * 0.95) - 1, 0, _ringCount - 1);
        return (avg, _sortedScratch[p95Idx], _sortedScratch[_ringCount - 1]);
    }

    private PerformanceScopeStats[] BuildScopeStatsLocked()
    {
        var list = new List<PerformanceScopeStats>(_scopeCount);
        for (var i = 0; i < _scopeCount; i++)
        {
            var slot = _scopeSlots[i];
            if (slot.SampleCount <= 0)
            {
                continue;
            }

            list.Add(new PerformanceScopeStats(
                slot.Name,
                slot.LastMs,
                slot.TotalMs / slot.SampleCount,
                slot.MaxMs,
                slot.SampleCount)
            {
                ExclusiveLastMs = slot.ExclusiveLastMs,
                ExclusiveAverageMs = slot.ExclusiveTotalMs / slot.SampleCount,
                ExclusiveMaxMs = slot.ExclusiveMaxMs,
            });
        }

        list.Sort(static (a, b) => b.AverageMs.CompareTo(a.AverageMs));
        return [.. list];
    }

    private void PopulateBuiltInDiagnosticGaugesLocked(Dictionary<string, double> gauges)
    {
        gauges["gc.total_gen0"] = _totalGc0;
        gauges["gc.total_gen1"] = _totalGc1;
        gauges["gc.total_gen2"] = _totalGc2;
        gauges["gc.peak_alloc_bytes"] = _peakAllocatedBytesPerFrame;
        gauges["gc.total_alloc_bytes"] = _totalAllocatedBytes;
        gauges["gc.alloc_bytes_last_frame"] = _allocatedBytesLastFrame;
        gauges["alerts.frame_spike"] = _frameSpikeAlertCount;
        gauges["alerts.severe_frame_spike"] = _severeFrameSpikeAlertCount;
        gauges["alerts.sustained_degradation"] = _sustainedDegradationAlertCount;
        gauges["alerts.scope_budget_exceeded"] = _scopeBudgetAlertCount;
        gauges["alerts.gc_spike"] = _gcSpikeAlertCount;
    }

    private void IncrementAlertKindCountLocked(PerformanceAlertKind kind)
    {
        switch (kind)
        {
            case PerformanceAlertKind.FrameSpike:
                _frameSpikeAlertCount++;
                break;
            case PerformanceAlertKind.SevereFrameSpike:
                _severeFrameSpikeAlertCount++;
                break;
            case PerformanceAlertKind.SustainedDegradation:
                _sustainedDegradationAlertCount++;
                break;
            case PerformanceAlertKind.ScopeBudgetExceeded:
                _scopeBudgetAlertCount++;
                break;
            case PerformanceAlertKind.GcSpike:
                _gcSpikeAlertCount++;
                break;
        }
    }

    private static void AppendGcSummary(StringBuilder sb, RuntimePerformanceSnapshot snapshot)
    {
        snapshot.Gauges.TryGetValue("gc.total_gen0", out var totalG0);
        snapshot.Gauges.TryGetValue("gc.total_gen1", out var totalG1);
        snapshot.Gauges.TryGetValue("gc.total_gen2", out var totalG2);
        snapshot.Gauges.TryGetValue("gc.peak_alloc_bytes", out var peakAlloc);
        snapshot.Gauges.TryGetValue("gc.total_alloc_bytes", out var totalAlloc);
        var hasLast = snapshot.GcGen0Delta > 0 || snapshot.GcGen1Delta > 0 || snapshot.GcGen2Delta > 0 || snapshot.AllocatedBytesLastFrame > 0;
        var hasTotals = totalG0 > 0 || totalG1 > 0 || totalG2 > 0 || peakAlloc > 0 || totalAlloc > 0;
        if (!hasLast && !hasTotals)
        {
            return;
        }

        sb.AppendLine(string.Create(
            CultureInfo.InvariantCulture,
            $"GC                  | delta={snapshot.GcGen0Delta}/{snapshot.GcGen1Delta}/{snapshot.GcGen2Delta} total={totalG0:0}/{totalG1:0}/{totalG2:0} alloc_last={snapshot.AllocatedBytesLastFrame / 1024.0:0.0}KB alloc_peak={peakAlloc / 1024.0:0.0}KB alloc_total={totalAlloc / 1024.0:0.0}KB"));
    }

    private static void AppendAlertBreakdown(StringBuilder sb, RuntimePerformanceSnapshot snapshot)
    {
        if (snapshot.TotalAlertCount <= 0)
        {
            return;
        }

        snapshot.Gauges.TryGetValue("alerts.frame_spike", out var spike);
        snapshot.Gauges.TryGetValue("alerts.severe_frame_spike", out var severe);
        snapshot.Gauges.TryGetValue("alerts.sustained_degradation", out var sustained);
        snapshot.Gauges.TryGetValue("alerts.scope_budget_exceeded", out var scope);
        snapshot.Gauges.TryGetValue("alerts.gc_spike", out var gc);
        if (spike <= 0 && severe <= 0 && sustained <= 0 && scope <= 0 && gc <= 0)
        {
            return;
        }

        sb.AppendLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Alerts              | spike={spike:0} severe={severe:0} sustained={sustained:0} scope={scope:0} gc={gc:0}"));
    }
}
