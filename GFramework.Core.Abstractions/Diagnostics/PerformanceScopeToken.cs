// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     基于值类型的零稳态分配阶段计时句柄，配合 <see langword="using" /> 块在结束时通知监控器。
/// </summary>
/// <param name="monitor">目标性能监控器。</param>
/// <param name="scopeName">阶段名称。</param>
/// <param name="startTimestamp">作用域开始时的高精度计时器刻度。</param>
public readonly struct PerformanceScopeToken(
    IRuntimePerformanceMonitor? monitor,
    string? scopeName,
    long startTimestamp) : IDisposable
{
    /// <summary>
    ///     结束作用域并将起始刻度回传至监控器。
    /// </summary>
    public void Dispose()
    {
        if (monitor is not null && scopeName is not null)
        {
            monitor.EndScope(scopeName, startTimestamp);
        }
    }
}
