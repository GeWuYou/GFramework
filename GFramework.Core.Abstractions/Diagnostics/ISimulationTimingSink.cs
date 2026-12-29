// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     引擎无关的纯模拟层阶段计时接收器契约，允许纯 C# 领域逻辑在不依赖任何运行时或引擎包的前提下上报细分阶段耗时。
/// </summary>
public interface ISimulationTimingSink
{
    /// <summary>
    ///     获取当前是否启用了细分阶段计时采集；为 <see langword="false" /> 时热路径可跳过计时器读取。
    /// </summary>
    bool IsActive
    {
        get;
    }

    /// <summary>
    ///     开启一个零堆分配的 RAII 阶段计时作用域，释放时自动上报持续耗时。
    /// </summary>
    /// <param name="scopeName">阶段标识名。</param>
    /// <returns>可在 <see langword="using" /> 语句中自动结束计时的值类型作用域。</returns>
    SimulationTimingScope BeginScope(string scopeName);

    /// <summary>
    ///     直接记录指定阶段的高精度计时器刻度差。
    /// </summary>
    /// <param name="scopeName">阶段标识名。</param>
    /// <param name="elapsedTimestampTicks"><see cref="System.Diagnostics.Stopwatch" /> 刻度差。</param>
    void RecordElapsedTicks(string scopeName, long elapsedTimestampTicks);

    /// <summary>
    ///     直接记录指定阶段的毫秒耗时。
    /// </summary>
    /// <param name="scopeName">阶段标识名。</param>
    /// <param name="milliseconds">持续耗时（毫秒）。</param>
    void RecordDuration(string scopeName, double milliseconds);
}
