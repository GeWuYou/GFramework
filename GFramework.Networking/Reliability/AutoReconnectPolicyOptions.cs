// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Reliability;

/// <summary>
///     配置 <see cref="AutoReconnectPolicy" /> 的指数退避、抖动比例、最大重试次数与稳定连接冷却重置时长。
/// </summary>
public sealed class AutoReconnectPolicyOptions
{
    /// <summary>
    ///     获取或初始化首次重连的基础退避延迟（必须大于 <see cref="TimeSpan.Zero" />，默认 1 秒）。
    /// </summary>
    public TimeSpan BaseDelay { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>
    ///     获取或初始化单次退避延迟上限（必须大于等于 <see cref="BaseDelay" />，默认 30 秒）。
    /// </summary>
    public TimeSpan MaxDelay { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     获取或初始化每次失败后的指数退避倍率（必须为有限值且大于等于 1.0，默认 2.0）。
    /// </summary>
    public double BackoffMultiplier { get; init; } = 2.0;

    /// <summary>
    ///     获取或初始化对称抖动比例（必须在 <c>[0.0, 1.0]</c> 范围内，默认 0.2，表示在 <c>±20%</c> 范围内抖动并钳位到 <c>[0, MaxDelay]</c>）。
    /// </summary>
    public double JitterRatio { get; init; } = 0.2;

    /// <summary>
    ///     获取或初始化连续失败允许的最大重连次数（必须大于等于 0，默认 5；设为 0 表示禁用自动重连）。
    /// </summary>
    public int MaxAttempts { get; init; } = 5;

    /// <summary>
    ///     获取或初始化重连成功后持续稳定在线多长时间即自动清零重试计数与退避阶梯（必须大于等于 <see cref="TimeSpan.Zero" />，默认 30 秒）。
    /// </summary>
    public TimeSpan StableConnectionResetDuration { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     校验自动重连策略配置项是否合法。
    /// </summary>
    /// <param name="options">待校验的配置实例。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">任一配置值超出合法范围时抛出。</exception>
    internal static void Validate(AutoReconnectPolicyOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.BaseDelay <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.BaseDelay,
                "BaseDelay must be positive.");
        }

        if (options.MaxDelay < options.BaseDelay)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.MaxDelay,
                "MaxDelay must be greater than or equal to BaseDelay.");
        }

        if (!double.IsFinite(options.BackoffMultiplier) || options.BackoffMultiplier < 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.BackoffMultiplier,
                "BackoffMultiplier must be finite and at least 1.0.");
        }

        if (!double.IsFinite(options.JitterRatio) || options.JitterRatio < 0.0 || options.JitterRatio > 1.0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.JitterRatio,
                "JitterRatio must be finite and within [0.0, 1.0].");
        }

        if (options.MaxAttempts < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.MaxAttempts,
                "MaxAttempts must be non-negative.");
        }

        if (options.StableConnectionResetDuration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.StableConnectionResetDuration,
                "StableConnectionResetDuration must be non-negative.");
        }
    }
}
