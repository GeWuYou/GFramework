// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using GFramework.Core.Abstractions.Diagnostics;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     承载 <see cref="RuntimePerformanceMonitor" /> 的性能快照采集、窗口统计与诊断摘要格式化逻辑。
/// </summary>
public sealed partial class RuntimePerformanceMonitor
{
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
