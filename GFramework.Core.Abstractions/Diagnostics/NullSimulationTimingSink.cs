// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     无操作空实现，用于无需性能剖析的纯逻辑单测或默认关闭态。
/// </summary>
public sealed class NullSimulationTimingSink : ISimulationTimingSink
{
    /// <summary>获取全局无状态单例。</summary>
    public static NullSimulationTimingSink Instance { get; } = new();

    private NullSimulationTimingSink()
    {
    }

    /// <inheritdoc />
    public bool IsActive => false;

    /// <inheritdoc />
    public SimulationTimingScope BeginScope(string scopeName) => SimulationTimingScope.Empty;

    /// <inheritdoc />
    public void RecordElapsedTicks(string scopeName, long elapsedTimestampTicks)
    {
    }

    /// <inheritdoc />
    public void RecordDuration(string scopeName, double milliseconds)
    {
    }
}
