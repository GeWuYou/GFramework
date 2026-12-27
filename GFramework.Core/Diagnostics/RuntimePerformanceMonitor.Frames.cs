// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Core.Events;
using Microsoft.Extensions.Logging;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     承载 <see cref="RuntimePerformanceMonitor" /> 的帧提交、GC/分配采样、告警评估与事件派发逻辑。
/// </summary>
public sealed partial class RuntimePerformanceMonitor
{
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
}
