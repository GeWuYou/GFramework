// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Codec;

/// <summary>
///     基于 <see cref="JsonTypeInfo{T}" /> 的零反射、AOT 友好 UTF-8 JSON 协议报文编解码器。
/// </summary>
/// <typeparam name="TEnvelope">协议顶层信封类型。</typeparam>
/// <remarks>
///     该编解码器不调用基于反射的 <c>JsonSerializer</c> 重载，要求调用方显式传入由
///     <c>JsonSerializerContext</c> 生成的 <see cref="JsonTypeInfo{T}" />，并在编码与解码边界统一施加最大载荷限制与可选结构校验。
/// </remarks>
public sealed class JsonPacketCodec<TEnvelope> : IPacketCodec<TEnvelope>
{
    private readonly JsonTypeInfo<TEnvelope> _typeInfo;
    private readonly Func<TEnvelope, string?>? _validator;

    /// <summary>
    ///     使用源生成的 JSON 类型元数据与可选结构校验器初始化编解码器。
    /// </summary>
    /// <param name="typeInfo">协议信封对应的 <see cref="JsonTypeInfo{T}" />。</param>
    /// <param name="maxPayloadBytes">单条报文允许的最大 UTF-8 字节数（必须大于 0）。</param>
    /// <param name="validator">可选的业务结构校验器；返回非空错误码时拒绝该信封。</param>
    /// <exception cref="ArgumentNullException"><paramref name="typeInfo" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxPayloadBytes" /> 小于等于 0 时抛出。</exception>
    public JsonPacketCodec(
        JsonTypeInfo<TEnvelope> typeInfo,
        int maxPayloadBytes = NetworkingConstants.DefaultMaxPayloadBytes,
        Func<TEnvelope, string?>? validator = null)
    {
        ArgumentNullException.ThrowIfNull(typeInfo);
        if (maxPayloadBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxPayloadBytes),
                maxPayloadBytes,
                "MaxPayloadBytes must be positive.");
        }

        _typeInfo = typeInfo;
        MaxPayloadBytes = maxPayloadBytes;
        _validator = validator;
    }

    /// <summary>
    ///     获取单条报文允许的最大 UTF-8 字节数。
    /// </summary>
    public int MaxPayloadBytes
    {
        get;
    }

    /// <inheritdoc />
    public byte[] Encode(TEnvelope envelope)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(envelope, _typeInfo);
        if (bytes.Length > MaxPayloadBytes)
        {
            throw new InvalidOperationException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Encoded packet size {bytes.Length} exceeds limit of {MaxPayloadBytes} bytes."));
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
        var bytes = JsonSerializer.SerializeToUtf8Bytes(envelope, _typeInfo);
        if (bytes.Length == 0)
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
        envelope = default;
        if (payload.IsEmpty || payload.Length > MaxPayloadBytes)
        {
            error = "invalid_payload_size";
            return false;
        }

        try
        {
            var decoded = JsonSerializer.Deserialize(payload, _typeInfo);
            if (decoded is null)
            {
                error = "invalid_envelope";
                return false;
            }

            if (_validator?.Invoke(decoded) is { Length: > 0 } validationError)
            {
                error = validationError;
                return false;
            }

            envelope = decoded;
            error = null;
            return true;
        }
        catch (JsonException)
        {
            error = "malformed_json";
            return false;
        }
    }
}
