// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using GFramework.Core.Abstractions.Diagnostics;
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
public sealed partial class RuntimePerformanceMonitor : IRuntimePerformanceMonitor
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
}
