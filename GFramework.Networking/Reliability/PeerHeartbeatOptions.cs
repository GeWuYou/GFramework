// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Reliability;

/// <summary>
///     配置 <see cref="PeerHeartbeatMonitor" /> 的发送周期、疑似失联阈值、超时阈值与 RTT 平滑参数。
/// </summary>
public sealed class PeerHeartbeatOptions
{
    /// <summary>
    ///     获取或初始化心跳发送间隔（必须大于 <see cref="TimeSpan.Zero" />，默认 2 秒）。
    /// </summary>
    public TimeSpan Interval { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>
    ///     获取或初始化进入 <see cref="PeerHeartbeatStatus.Suspect" /> 状态的静默时长阈值（必须大于 <see cref="TimeSpan.Zero" />，默认 5 秒）。
    /// </summary>
    public TimeSpan SuspectThreshold { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>
    ///     获取或初始化进入 <see cref="PeerHeartbeatStatus.TimedOut" /> 状态的静默时长阈值（必须大于等于 <see cref="SuspectThreshold" />，默认 10 秒）。
    /// </summary>
    public TimeSpan TimeoutThreshold { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>
    ///     获取或初始化指数加权移动平均（EWMA）RTT 平滑因子（必须在 <c>(0, 1]</c> 内，默认 0.25）。
    /// </summary>
    public double RttSmoothingFactor { get; init; } = 0.25;

    /// <summary>
    ///     获取或初始化最多保留的未确认在途心跳序号记录数（必须大于等于 1，默认 64）。
    /// </summary>
    public int MaxTrackedPendingPings { get; init; } = 64;

    /// <summary>
    ///     校验心跳配置项是否合法。
    /// </summary>
    /// <param name="options">待校验的配置实例。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">任一配置值超出合法范围时抛出。</exception>
    internal static void Validate(PeerHeartbeatOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.Interval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.Interval,
                "Interval must be positive.");
        }

        if (options.SuspectThreshold <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.SuspectThreshold,
                "SuspectThreshold must be positive.");
        }

        if (options.TimeoutThreshold < options.SuspectThreshold)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.TimeoutThreshold,
                "TimeoutThreshold must be greater than or equal to SuspectThreshold.");
        }

        if (!double.IsFinite(options.RttSmoothingFactor) ||
            options.RttSmoothingFactor <= 0.0 ||
            options.RttSmoothingFactor > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.RttSmoothingFactor,
                "RttSmoothingFactor must be finite and within (0, 1].");
        }

        if (options.MaxTrackedPendingPings < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.MaxTrackedPendingPings,
                "MaxTrackedPendingPings must be at least 1.");
        }
    }
}
