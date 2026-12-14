// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     性能看门狗告警事件参数。
/// </summary>
public sealed class PerformanceAlertEventArgs : EventArgs
{
    /// <summary>
    ///     使用指定性能告警载荷初始化事件参数。
    /// </summary>
    /// <param name="alert">触发的性能告警记录。</param>
    public PerformanceAlertEventArgs(PerformanceAlert alert)
    {
        Alert = alert;
    }

    /// <summary>
    ///     获取触发的性能告警记录。
    /// </summary>
    public PerformanceAlert Alert { get; }
}
