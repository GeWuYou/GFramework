// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Globalization;
using System.Text;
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
public sealed class RuntimePerformanceMonitor : IRuntimePerformanceMonitor
{
    private const int InitialSlotCapacity = 32;
    private static readonly double TicksToMs = 1000.0 / Stopwatch.Frequency;

    private struct ScopeSlot
    {
        public string Name;
        public long CurrentFrameTicks;
        public double LastMs;
        public double TotalMs;
        public double MaxMs;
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

    private ScopeSlot[] _scopeSlots = new ScopeSlot[InitialSlotCapacity];
    private int _scopeCount;
    private GaugeSlot[] _gaugeSlots = new GaugeSlot[InitialSlotCapacity];
    private int _gaugeCount;

    private RuntimePerformanceOptions _options;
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

    private int _lastGc0;
    private int _lastGc1;
    private int _lastGc2;
    private long _lastAllocatedBytes;
    private bool _gcBaselineInitialized;
    private int _gc0Delta;
    private int _gc1Delta;
    private int _gc2Delta;
    private long _allocatedBytesLastFrame;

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
    public bool IsSuppressed
    {
        get
        {
            lock (_sync)
            {
                return _suppressions.Count > 0;
            }
        }
    }

    /// <inheritdoc />
    public bool IsDetailedScopeSamplingActive => _options.Enabled && _options.DetailedScopesEnabled && _suppressions.Count == 0;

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
            if (!_options.GcTrackingEnabled || wasEnabled != _options.Enabled)
            {
                _gcBaselineInitialized = false;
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

        return new PerformanceScopeToken(this, scopeName, Stopwatch.GetTimestamp());
    }

    /// <inheritdoc />
    public void EndScope(string scopeName, long startTimestamp)
    {
        var elapsed = Stopwatch.GetTimestamp() - startTimestamp;
        if (elapsed > 0)
        {
            RecordScope(scopeName, elapsed);
        }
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
        };
    }

    private static double NormalizePositive(double value, double fallback, double minimum) =>
        double.IsFinite(value) ? Math.Max(minimum, value) : fallback;

    /// <inheritdoc />
    public void RecordScope(string scopeName, long elapsedTimestampTicks)
    {
        if (!_options.Enabled || !_options.DetailedScopesEnabled || elapsedTimestampTicks <= 0 || string.IsNullOrEmpty(scopeName))
        {
            return;
        }

        lock (_sync)
        {
            if (!_scopeIndex.TryGetValue(scopeName, out var idx))
            {
                idx = RegisterScopeSlotLocked(scopeName);
            }

            _scopeSlots[idx].CurrentFrameTicks += elapsedTimestampTicks;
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
            if (_suppressions.Remove(reason) && _suppressions.Count == 0)
            {
                _graceFramesRemaining = 2;
                _sustainedBadSeconds = 0.0;
                _gcBaselineInitialized = false;
            }
        }
    }

    /// <inheritdoc />
    public void RecordFrame(double frameDeltaSeconds)
    {
        if (!_options.Enabled || !double.IsFinite(frameDeltaSeconds) || frameDeltaSeconds < 0.0)
        {
            return;
        }

        PerformanceAlert? pendingAlert;
        bool shouldAutoLog;
        lock (_sync)
        {
            if (_suppressions.Count > 0 || _graceFramesRemaining > 0)
            {
                if (_suppressions.Count == 0)
                {
                    _graceFramesRemaining--;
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
            pendingAlert = EvaluateAlertsLocked(frameDeltaSeconds, frameMs, topScopeName, topScopeMs);
            shouldAutoLog = _options.AutoLogWarnings;
        }

        if (pendingAlert is { } alert)
        {
            if (shouldAutoLog)
            {
                _logger?.LogWarning("{PerformanceAlert}", alert.Message);
            }

            AlertRaised?.Invoke(this, new PerformanceAlertEventArgs(alert));
        }
    }

    /// <inheritdoc />
    public void Reset()
    {
        lock (_sync)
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
            _gcBaselineInitialized = false;
            _gc0Delta = 0;
            _gc1Delta = 0;
            _gc2Delta = 0;
            _allocatedBytesLastFrame = 0;
            _alertHistory.Clear();
            for (var i = 0; i < _scopeCount; i++)
            {
                _scopeSlots[i].CurrentFrameTicks = 0;
                _scopeSlots[i].LastMs = 0.0;
                _scopeSlots[i].TotalMs = 0.0;
                _scopeSlots[i].MaxMs = 0.0;
                _scopeSlots[i].SampleCount = 0;
            }
        }
    }

    /// <inheritdoc />
    public RuntimePerformanceSnapshot CaptureSnapshot()
    {
        lock (_sync)
        {
            var (avgMs, p95Ms, maxMs) = ComputeWindowStatsLocked();
            var fps = avgMs > 0.001 ? 1000.0 / avgMs : 0.0;
            var scopes = BuildScopeStatsLocked();
            var gauges = new Dictionary<string, double>(_gaugeCount, StringComparer.Ordinal);
            for (var i = 0; i < _gaugeCount; i++)
            {
                gauges[_gaugeSlots[i].Key] = _gaugeSlots[i].Value;
            }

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

        if (snapshot.GcGen0Delta > 0 || snapshot.GcGen1Delta > 0 || snapshot.GcGen2Delta > 0 || snapshot.AllocatedBytesLastFrame > 0)
        {
            sb.AppendLine(string.Create(
                CultureInfo.InvariantCulture,
                $"GC                  | delta={snapshot.GcGen0Delta}/{snapshot.GcGen1Delta}/{snapshot.GcGen2Delta} alloc_last={snapshot.AllocatedBytesLastFrame / 1024.0:0.0}KB"));
        }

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
            $"{alert.TimestampUtc:HH:mm:ss.fff}Z {alert.Message} dc={drawCalls:0} gc={snapshot.GcGen0Delta}/{snapshot.GcGen1Delta}/{snapshot.GcGen2Delta}");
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
        }
    }

    private (string TopName, double TopMs) CommitCurrentFrameScopesLocked()
    {
        var topName = string.Empty;
        var topMs = 0.0;
        for (var i = 0; i < _scopeCount; i++)
        {
            var ticks = _scopeSlots[i].CurrentFrameTicks;
            _scopeSlots[i].CurrentFrameTicks = 0;
            if (ticks <= 0)
            {
                _scopeSlots[i].LastMs = 0.0;
                continue;
            }

            var ms = ticks * TicksToMs;
            _scopeSlots[i].LastMs = ms;
            _scopeSlots[i].TotalMs += ms;
            if (ms > _scopeSlots[i].MaxMs)
            {
                _scopeSlots[i].MaxMs = ms;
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
        if (!_options.GcTrackingEnabled)
        {
            return;
        }

        var g0 = GC.CollectionCount(0);
        var g1 = GC.CollectionCount(1);
        var g2 = GC.CollectionCount(2);
        var alloc = GC.GetTotalAllocatedBytes(precise: false);
        if (!_gcBaselineInitialized)
        {
            _lastGc0 = g0;
            _lastGc1 = g1;
            _lastGc2 = g2;
            _lastAllocatedBytes = alloc;
            _gc0Delta = 0;
            _gc1Delta = 0;
            _gc2Delta = 0;
            _allocatedBytesLastFrame = 0;
            _gcBaselineInitialized = true;
            return;
        }

        _gc0Delta = Math.Max(0, g0 - _lastGc0);
        _gc1Delta = Math.Max(0, g1 - _lastGc1);
        _gc2Delta = Math.Max(0, g2 - _lastGc2);
        _allocatedBytesLastFrame = Math.Max(0L, alloc - _lastAllocatedBytes);
        _lastGc0 = g0;
        _lastGc1 = g1;
        _lastGc2 = g2;
        _lastAllocatedBytes = alloc;
    }

    private PerformanceAlert? EvaluateAlertsLocked(
        double frameDeltaSeconds,
        double frameMs,
        string topScopeName,
        double topScopeMs)
    {
        var avgMs = _ringCount > 0 ? _ringSumMs / _ringCount : frameMs;
        if (_ringCount >= 15 && avgMs >= _options.SustainedAvgFrameMs)
        {
            _sustainedBadSeconds += frameDeltaSeconds;
        }
        else
        {
            _sustainedBadSeconds = 0.0;
        }

        if (frameMs >= _options.SevereSpikeFrameMs && _elapsedSeconds - _lastSpikeAlertAt >= _options.SpikeAlertCooldownSeconds)
        {
            _lastSpikeAlertAt = _elapsedSeconds;
            return RecordAlertLocked(PerformanceAlertKind.SevereFrameSpike, frameMs, avgMs, topScopeName, topScopeMs);
        }

        if (frameMs >= _options.SpikeFrameMs && _elapsedSeconds - _lastSpikeAlertAt >= _options.SpikeAlertCooldownSeconds)
        {
            _lastSpikeAlertAt = _elapsedSeconds;
            return RecordAlertLocked(PerformanceAlertKind.FrameSpike, frameMs, avgMs, topScopeName, topScopeMs);
        }

        if (_sustainedBadSeconds >= _options.SustainedDurationSeconds &&
            _elapsedSeconds - _lastSustainedAlertAt >= _options.SustainedAlertCooldownSeconds)
        {
            _lastSustainedAlertAt = _elapsedSeconds;
            _sustainedBadSeconds = 0.0;
            return RecordAlertLocked(PerformanceAlertKind.SustainedDegradation, frameMs, avgMs, topScopeName, topScopeMs);
        }

        if (_options.DetailedScopesEnabled &&
            topScopeMs >= _options.ScopeBudgetMs &&
            _elapsedSeconds - _lastScopeAlertAt >= _options.SpikeAlertCooldownSeconds)
        {
            _lastScopeAlertAt = _elapsedSeconds;
            return RecordAlertLocked(PerformanceAlertKind.ScopeBudgetExceeded, frameMs, avgMs, topScopeName, topScopeMs);
        }

        if (_options.GcTrackingEnabled &&
            (_gc2Delta > 0 || _allocatedBytesLastFrame >= _options.GcAllocAlertBytesPerFrame) &&
            _elapsedSeconds - _lastGcAlertAt >= _options.SpikeAlertCooldownSeconds)
        {
            _lastGcAlertAt = _elapsedSeconds;
            return RecordAlertLocked(PerformanceAlertKind.GcSpike, frameMs, avgMs, topScopeName, topScopeMs);
        }

        return null;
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
        var msg = string.Create(
            CultureInfo.InvariantCulture,
            $"[PerfWatchdog] {kind} frame={frameMs:0.0}ms avg={avgMs:0.0}ms p95={p95Ms:0.0}ms fps={fps:0.0} {scopePart}");

        var alert = new PerformanceAlert(
            DateTime.UtcNow, kind, frameMs, avgMs, p95Ms, fps, topScopeName, topScopeMs, msg);
        _totalAlerts++;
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
                slot.SampleCount));
        }

        list.Sort(static (a, b) => b.AverageMs.CompareTo(a.AverageMs));
        return [.. list];
    }
}
