// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Reliability;

/// <summary>
///     配置 <see cref="PeerBackpressureController" /> 的消息数与待发字节迟滞水位及分级降级阈值。
/// </summary>
public sealed class PeerBackpressureOptions
{
    /// <summary>
    ///     获取或初始化退出背压回到 <see cref="BackpressureAction.Normal" /> 的在途消息数低水位（非负，默认 32）。
    /// </summary>
    public int LowWatermarkMessages { get; init; } = 32;

    /// <summary>
    ///     获取或初始化触发 <see cref="BackpressureAction.Throttle" /> 的在途消息数高水位（必须大于 <see cref="LowWatermarkMessages" />，默认 128）。
    /// </summary>
    public int HighWatermarkMessages { get; init; } = 128;

    /// <summary>
    ///     获取或初始化触发 <see cref="BackpressureAction.DropNonCritical" /> 的在途消息数阈值（必须大于等于 <see cref="HighWatermarkMessages" />，默认 256）。
    /// </summary>
    public int DropNonCriticalMessages { get; init; } = 256;

    /// <summary>
    ///     获取或初始化触发 <see cref="BackpressureAction.DisconnectProtection" /> 的在途消息数上限（必须大于等于 <see cref="DropNonCriticalMessages" />，默认 512）。
    /// </summary>
    public int DisconnectMessages { get; init; } = 512;

    /// <summary>
    ///     获取或初始化退出背压回到 <see cref="BackpressureAction.Normal" /> 的待发字节低水位（非负，默认 64 KiB）。
    /// </summary>
    public long LowWatermarkBytes { get; init; } = 64 * 1024;

    /// <summary>
    ///     获取或初始化触发 <see cref="BackpressureAction.Throttle" /> 的待发字节高水位（必须大于 <see cref="LowWatermarkBytes" />，默认 256 KiB）。
    /// </summary>
    public long HighWatermarkBytes { get; init; } = 256 * 1024;

    /// <summary>
    ///     获取或初始化触发 <see cref="BackpressureAction.DropNonCritical" /> 的待发字节阈值（必须大于等于 <see cref="HighWatermarkBytes" />，默认 512 KiB）。
    /// </summary>
    public long DropNonCriticalBytes { get; init; } = 512 * 1024;

    /// <summary>
    ///     获取或初始化触发 <see cref="BackpressureAction.DisconnectProtection" /> 的待发字节上限（必须大于等于 <see cref="DropNonCriticalBytes" />，默认 1 MiB）。
    /// </summary>
    public long DisconnectBytes { get; init; } = 1024 * 1024;

    /// <summary>
    ///     校验背压迟滞阈值配置是否单调且合法。
    /// </summary>
    /// <param name="options">待校验的配置实例。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">任一阈值超出合法范围或破坏单调约束时抛出。</exception>
    internal static void Validate(PeerBackpressureOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ValidateMessageWatermarks(options);
        ValidateByteWatermarks(options);
    }

    private static void ValidateMessageWatermarks(PeerBackpressureOptions options)
    {
        if (options.LowWatermarkMessages < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.LowWatermarkMessages,
                "LowWatermarkMessages must be non-negative.");
        }

        if (options.HighWatermarkMessages <= options.LowWatermarkMessages)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.HighWatermarkMessages,
                "HighWatermarkMessages must be greater than LowWatermarkMessages.");
        }

        if (options.DropNonCriticalMessages < options.HighWatermarkMessages)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.DropNonCriticalMessages,
                "DropNonCriticalMessages must be greater than or equal to HighWatermarkMessages.");
        }

        if (options.DisconnectMessages < options.DropNonCriticalMessages)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.DisconnectMessages,
                "DisconnectMessages must be greater than or equal to DropNonCriticalMessages.");
        }
    }

    private static void ValidateByteWatermarks(PeerBackpressureOptions options)
    {
        if (options.LowWatermarkBytes < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.LowWatermarkBytes,
                "LowWatermarkBytes must be non-negative.");
        }

        if (options.HighWatermarkBytes <= options.LowWatermarkBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.HighWatermarkBytes,
                "HighWatermarkBytes must be greater than LowWatermarkBytes.");
        }

        if (options.DropNonCriticalBytes < options.HighWatermarkBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.DropNonCriticalBytes,
                "DropNonCriticalBytes must be greater than or equal to HighWatermarkBytes.");
        }

        if (options.DisconnectBytes < options.DropNonCriticalBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.DisconnectBytes,
                "DisconnectBytes must be greater than or equal to DropNonCriticalBytes.");
        }
    }
}
