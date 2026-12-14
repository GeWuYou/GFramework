// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     基于值类型的零稳态分配阶段计时令牌，配合 <see langword="using" /> 块自动记录阶段耗时。
/// </summary>
public readonly struct PerformanceScopeToken : IDisposable
{
    private readonly IRuntimePerformanceMonitor? _monitor;
    private readonly string? _scopeName;
    private readonly long _startTimestamp;

    /// <summary>
    ///     初始化计时令牌；当监控器为空或未启用详细阶段追踪时不执行时间戳采样。
    /// </summary>
    /// <param name="monitor">目标性能监控器。</param>
    /// <param name="scopeName">阶段名称。</param>
    public PerformanceScopeToken(IRuntimePerformanceMonitor? monitor, string scopeName)
    {
        if (monitor is { IsDetailedScopeSamplingActive: true } && !string.IsNullOrEmpty(scopeName))
        {
            _monitor = monitor;
            _scopeName = scopeName;
            _startTimestamp = Stopwatch.GetTimestamp();
        }
        else
        {
            _monitor = null;
            _scopeName = null;
            _startTimestamp = 0;
        }
    }

    /// <summary>
    ///     结束计时并将阶段耗时提交到性能监控器。
    /// </summary>
    public void Dispose()
    {
        if (_monitor is not null && _scopeName is not null)
        {
            var elapsed = Stopwatch.GetTimestamp() - _startTimestamp;
            if (elapsed > 0)
            {
                _monitor.RecordScope(_scopeName, elapsed);
            }
        }
    }
}
