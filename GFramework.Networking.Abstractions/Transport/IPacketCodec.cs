// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;

namespace GFramework.Networking.Abstractions.Transport;

/// <summary>
///     定义协议信封与原始字节载荷之间的双向编解码契约。
/// </summary>
/// <typeparam name="TEnvelope">协议顶层信封类型。</typeparam>
public interface IPacketCodec<TEnvelope>
{
    /// <summary>
    ///     将协议信封编码为受上限约束的字节数组。
    /// </summary>
    /// <param name="envelope">待编码的协议信封。</param>
    /// <returns>编码后的字节数组。</returns>
    byte[] Encode(TEnvelope envelope);

    /// <summary>
    ///     尝试将协议信封编码为受上限约束的字节数组；超限或空载荷时返回 <see langword="false" /> 而非抛出异常。
    /// </summary>
    /// <param name="envelope">待编码的协议信封。</param>
    /// <param name="payload">成功时输出编码后的字节数组。</param>
    /// <param name="error">失败时输出机器可读的错误码。</param>
    /// <returns>编码成功返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    bool TryEncode(
        TEnvelope envelope,
        [NotNullWhen(true)] out byte[]? payload,
        out string? error)
    {
        if (envelope is null)
        {
            throw new ArgumentNullException(nameof(envelope));
        }

        try
        {
            var encoded = Encode(envelope);
            if (encoded is null || encoded.Length == 0)
            {
                payload = null;
                error = "empty_payload";
                return false;
            }

            payload = encoded;
            error = null;
            return true;
        }
        catch (InvalidOperationException)
        {
            payload = null;
            error = "payload_too_large";
            return false;
        }
    }

    /// <summary>
    ///     尝试将原始字节载荷解码并校验为协议信封。
    /// </summary>
    /// <param name="payload">收到的原始字节载荷。</param>
    /// <param name="envelope">成功时输出解码后的协议信封。</param>
    /// <param name="error">失败时输出机器可读的错误码。</param>
    /// <returns>解码与校验成功返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
    bool TryDecode(
        ReadOnlySpan<byte> payload,
        [NotNullWhen(true)] out TEnvelope? envelope,
        out string? error);
}
