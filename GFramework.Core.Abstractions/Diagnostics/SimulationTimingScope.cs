// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics;

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     零托管堆分配的模拟阶段计时作用域；在 <see cref="Dispose" /> 时自动向所属
///     <see cref="ISimulationTimingSink" /> 提交自构造以来经过的高精度计时器刻度。
/// </summary>
/// <param name="sink">计时接收器；为空时构成无操作作用域。</param>
/// <param name="scopeName">阶段标识名。</param>
/// <param name="startTimestamp"><see cref="Stopwatch.GetTimestamp" /> 返回的起始刻度。</param>
public readonly struct SimulationTimingScope(ISimulationTimingSink? sink, string? scopeName, long startTimestamp) : IDisposable
{
    private readonly ISimulationTimingSink? _sink = sink;
    private readonly string? _scopeName = scopeName;
    private readonly long _startTimestamp = startTimestamp;

    /// <summary>
    ///     获取无操作空作用域。
    /// </summary>
    public static SimulationTimingScope Empty => default;

    /// <inheritdoc />
    public void Dispose()
    {
        if (_sink is null || string.IsNullOrEmpty(_scopeName))
        {
            return;
        }

        var elapsed = Stopwatch.GetTimestamp() - _startTimestamp;
        if (elapsed >= 0)
        {
            _sink.RecordElapsedTicks(_scopeName, elapsed);
        }
    }
}
