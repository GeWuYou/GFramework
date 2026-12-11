// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;

namespace GFramework.Networking.Codec;

/// <summary>
///     表示将原始字节载荷安全解码为强类型协议信封的委托签名。
/// </summary>
/// <typeparam name="TEnvelope">协议顶层信封类型。</typeparam>
/// <param name="payload">待解码的原始字节切片。</param>
/// <param name="envelope">成功时输出解码结果。</param>
/// <param name="error">失败时输出错误码。</param>
/// <returns>解码成功返回 <see langword="true" />，否则返回 <see langword="false" />。</returns>
public delegate bool PacketDecodeDelegate<TEnvelope>(
    ReadOnlySpan<byte> payload,
    [NotNullWhen(true)] out TEnvelope? envelope,
    out string? error);
