// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Networking.Reliability;

/// <summary>
///     封装 <see cref="AutoReconnectPolicy.ScheduleNextAttempt" /> 产出的单次重试调度裁决。
/// </summary>
/// <param name="ShouldRetry">允许继续自动重连时为 <see langword="true" />；已停止、已耗尽或断连不可恢复时为 <see langword="false" />。</param>
/// <param name="AttemptNumber">本次调度对应的 1 起始重试编号；拒绝重试时为当前累计重试次数。</param>
/// <param name="Delay">本次需等待的退避延迟（已包含抖动与上限钳位）；拒绝重试时为 <see cref="TimeSpan.Zero" />。</param>
/// <param name="State">调度后的策略状态。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct AutoReconnectDecision(
    bool ShouldRetry,
    int AttemptNumber,
    TimeSpan Delay,
    AutoReconnectState State);
