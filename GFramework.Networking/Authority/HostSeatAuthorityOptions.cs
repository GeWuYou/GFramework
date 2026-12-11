// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Authority;

/// <summary>
///     配置 <see cref="HostSeatAuthority" /> 的席位上限与断线重连令牌签发参数。
/// </summary>
public sealed class HostSeatAuthorityOptions
{
    /// <summary>
    ///     获取默认断线重连令牌随机字节长度（16 字节，对应 32 位十六进制字符串）。
    /// </summary>
    public const int DefaultReconnectTokenByteLength = 16;

    /// <summary>
    ///     获取允许配置的最小令牌随机字节长度。
    /// </summary>
    public const int MinReconnectTokenByteLength = 6;

    /// <summary>
    ///     获取允许配置的最大令牌随机字节长度。
    /// </summary>
    public const int MaxReconnectTokenByteLength = 64;

    /// <summary>
    ///     获取或初始化房间初始最大席位数（含主机，默认 2）。
    /// </summary>
    public int MaxSeats { get; init; } = 2;

    /// <summary>
    ///     获取或初始化权威实例支持的最大席位上限（默认 4）。
    /// </summary>
    public int MaxSupportedSeats { get; init; } = 4;

    /// <summary>
    ///     获取或初始化默认密码学随机重连令牌的字节长度（6..64，默认 16）。
    /// </summary>
    public int ReconnectTokenByteLength { get; init; } = DefaultReconnectTokenByteLength;

    /// <summary>
    ///     获取或初始化可选的自定义重连令牌工厂，入参为 1 起始远程席位编号。
    /// </summary>
    public Func<int, string>? ReconnectTokenFactory
    {
        get;
        init;
    }

    /// <summary>
    ///     校验配置项边界是否合法。
    /// </summary>
    /// <param name="options">待校验的配置实例。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">任一数值配置超出合法范围时抛出。</exception>
    internal static void Validate(HostSeatAuthorityOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.MaxSupportedSeats < 2)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.MaxSupportedSeats,
                "MaxSupportedSeats must be at least 2.");
        }

        if (options.MaxSeats < 2 || options.MaxSeats > options.MaxSupportedSeats)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.MaxSeats,
                "MaxSeats must be between 2 and MaxSupportedSeats.");
        }

        if (options.ReconnectTokenByteLength is < MinReconnectTokenByteLength or > MaxReconnectTokenByteLength)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.ReconnectTokenByteLength,
                "ReconnectTokenByteLength must be between 6 and 64 bytes.");
        }
    }
}
