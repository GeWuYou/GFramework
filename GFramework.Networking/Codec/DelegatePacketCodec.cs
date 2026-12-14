// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Codec;

/// <summary>
///     基于自定义编码与解码委托实现的轻量级协议编解码器，统一执行非空与最大载荷字节上限校验。
/// </summary>
/// <typeparam name="TEnvelope">协议顶层信封类型。</typeparam>
public sealed class DelegatePacketCodec<TEnvelope> : IPacketCodec<TEnvelope>
{
    private readonly Func<TEnvelope, byte[]> _encoder;
    private readonly PacketDecodeDelegate<TEnvelope> _decoder;

    /// <summary>
    ///     使用自定义编码与解码委托初始化编解码器。
    /// </summary>
    /// <param name="encoder">将信封编码为字节数组的委托。</param>
    /// <param name="decoder">将字节切片解码并校验为信封的委托。</param>
    /// <param name="maxPayloadBytes">单条报文允许的最大字节数（必须大于 0）。</param>
    /// <exception cref="ArgumentNullException">委托参数为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxPayloadBytes" /> 小于等于 0 时抛出。</exception>
    public DelegatePacketCodec(
        Func<TEnvelope, byte[]> encoder,
        PacketDecodeDelegate<TEnvelope> decoder,
        int maxPayloadBytes = NetworkingConstants.DefaultMaxPayloadBytes)
    {
        ArgumentNullException.ThrowIfNull(encoder);
        ArgumentNullException.ThrowIfNull(decoder);
        if (maxPayloadBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxPayloadBytes),
                maxPayloadBytes,
                "MaxPayloadBytes must be positive.");
        }

        _encoder = encoder;
        _decoder = decoder;
        MaxPayloadBytes = maxPayloadBytes;
    }

    /// <summary>
    ///     获取单条协议报文允许的最大字节数。
    /// </summary>
    public int MaxPayloadBytes
    {
        get;
    }

    /// <inheritdoc />
    public byte[] Encode(TEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        var bytes = _encoder(envelope)
                    ?? throw new InvalidOperationException("Packet encoder delegate returned null.");
        if (bytes.Length == 0 || bytes.Length > MaxPayloadBytes)
        {
            throw new InvalidOperationException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Encoded packet size {bytes.Length} must be between 1 and {MaxPayloadBytes} bytes."));
        }

        return bytes;
    }

    /// <inheritdoc />
    public bool TryEncode(
        TEnvelope envelope,
        [NotNullWhen(true)] out byte[]? payload,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        var bytes = _encoder(envelope);
        if (bytes is null || bytes.Length == 0)
        {
            payload = null;
            error = "empty_payload";
            return false;
        }

        if (bytes.Length > MaxPayloadBytes)
        {
            payload = null;
            error = "payload_too_large";
            return false;
        }

        payload = bytes;
        error = null;
        return true;
    }

    /// <inheritdoc />
    public bool TryDecode(
        ReadOnlySpan<byte> payload,
        [NotNullWhen(true)] out TEnvelope? envelope,
        out string? error)
    {
        if (payload.IsEmpty || payload.Length > MaxPayloadBytes)
        {
            envelope = default;
            error = "invalid_payload_size";
            return false;
        }

        return _decoder(payload, out envelope, out error);
    }
}
