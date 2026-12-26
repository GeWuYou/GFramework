// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics;
using GFramework.Core.Abstractions.Diagnostics;
using GFramework.Gameplay.Common.Diagnostics;

namespace GFramework.Core.Diagnostics;

/// <summary>
///     将纯模拟层的 <see cref="ISimulationTimingSink" /> 零分配桥接到 <see cref="IRuntimePerformanceMonitor" />，
///     使纯 C# 领域逻辑的细分阶段耗时直接进入运行时性能快照与看门狗告警。
/// </summary>
/// <param name="monitor">底层运行时性能监控器。</param>
/// <exception cref="ArgumentNullException"><paramref name="monitor" /> 为空时抛出。</exception>
public sealed class RuntimePerformanceMonitorTimingSink(IRuntimePerformanceMonitor monitor) : ISimulationTimingSink
{
    private static readonly double MsToTicks = Stopwatch.Frequency / 1000.0;
    private readonly IRuntimePerformanceMonitor _monitor = monitor ?? throw new ArgumentNullException(nameof(monitor));

    /// <inheritdoc />
    public bool IsActive => _monitor.IsDetailedScopeSamplingActive;

    /// <inheritdoc />
    public SimulationTimingScope BeginScope(string scopeName)
    {
        if (!_monitor.IsDetailedScopeSamplingActive || string.IsNullOrEmpty(scopeName))
        {
            return SimulationTimingScope.Empty;
        }

        var startTimestamp = Stopwatch.GetTimestamp();
        if (_monitor is RuntimePerformanceMonitor runtimeMonitor)
        {
            runtimeMonitor.EnterExternalScope(scopeName, startTimestamp);
        }

        return new SimulationTimingScope(this, scopeName, startTimestamp);
    }

    /// <inheritdoc />
    public void RecordElapsedTicks(string scopeName, long elapsedTimestampTicks)
    {
        if (string.IsNullOrEmpty(scopeName))
        {
            return;
        }

        if (_monitor is RuntimePerformanceMonitor runtimeMonitor)
        {
            runtimeMonitor.ExitExternalScope(scopeName, elapsedTimestampTicks);
            return;
        }

        if (!_monitor.IsDetailedScopeSamplingActive || elapsedTimestampTicks < 0)
        {
            return;
        }

        _monitor.RecordScope(scopeName, elapsedTimestampTicks);
    }

    /// <inheritdoc />
    public void RecordDuration(string scopeName, double milliseconds)
    {
        if (!_monitor.IsDetailedScopeSamplingActive || string.IsNullOrEmpty(scopeName) ||
            !double.IsFinite(milliseconds) || milliseconds < 0.0)
        {
            return;
        }

        var ticks = (long)Math.Round(milliseconds * MsToTicks, MidpointRounding.AwayFromZero);
        _monitor.RecordScope(scopeName, Math.Max(0L, ticks));
    }
}
