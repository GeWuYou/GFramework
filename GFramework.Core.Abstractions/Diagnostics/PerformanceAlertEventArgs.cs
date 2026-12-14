// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Core.Abstractions.Diagnostics;

/// <summary>
///     性能看门狗告警事件参数。
/// </summary>
/// <param name="alert">触发的性能告警记录。</param>
public sealed class PerformanceAlertEventArgs(PerformanceAlert alert) : EventArgs
{
    /// <summary>
    ///     获取触发的性能告警记录。
    /// </summary>
    public PerformanceAlert Alert { get; } = alert;
}
