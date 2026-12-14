// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Compression;
using GFramework.Networking.Abstractions.Transport;

namespace GFramework.Networking.Codec;

/// <summary>
///     为任意 <see cref="IPacketCodec{TEnvelope}" /> 增加透明 Brotli 压缩分帧与解压炸弹防护的通用编解码装饰器。
/// </summary>
/// <typeparam name="TEnvelope">协议顶层信封类型。</typeparam>
/// <remarks>
///     <para>
///         线格式由 1 字节帧标志头与载荷主体构成：<c>0x00</c> 表示未经压缩的原始内层载荷（低于压缩阈值或压缩后未缩小时自动直通）；
///         <c>0x01</c> 表示使用 Brotli 压缩的内层载荷。
///     </para>
///     <para>
///         当用于压缩大型权威状态快照时，建议将内层编解码器（例如 <see cref="JsonPacketCodec{TEnvelope}" />）的上限配置为
///         与 <see cref="MaxUncompressedBytes" /> 一致，并由本装饰器的 <see cref="MaxWirePayloadBytes" /> 约束实际网络传输字节数。
///     </para>
/// </remarks>
public sealed class CompressedPacketCodec<TEnvelope> : IPacketCodec<TEnvelope>
{
    private const byte RawFrameHeader = 0x00;
    private const byte BrotliFrameHeader = 0x01;
    private const int DefaultMaxUncompressedBytes = 4 * 1024 * 1024;
    private const int DefaultCompressionThresholdBytes = 512;
    private const int DecompressChunkSize = 8192;

    private readonly IPacketCodec<TEnvelope> _innerCodec;

    /// <summary>
    ///     使用内层编解码器与压缩边界配置初始化压缩编解码装饰器。
    /// </summary>
    /// <param name="innerCodec">被包装的内层协议编解码器。</param>
    /// <param name="maxWirePayloadBytes">单条压缩后线上传输报文允许的最大字节数（必须大于 0）。</param>
    /// <param name="maxUncompressedBytes">单条报文允许的最大未压缩字节数，同时用于防御解压炸弹（必须大于等于 <paramref name="maxWirePayloadBytes" />）。</param>
    /// <param name="compressionThresholdBytes">触发压缩的最小未压缩字节阈值（必须大于等于 0，默认 512 字节）。</param>
    /// <param name="compressionLevel">Brotli 压缩级别（默认 <see cref="CompressionLevel.Fastest" />，兼顾实时联机低延迟与高压缩比）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="innerCodec" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException">任一字节上限或阈值参数非法时抛出。</exception>
    public CompressedPacketCodec(
        IPacketCodec<TEnvelope> innerCodec,
        int maxWirePayloadBytes = NetworkingConstants.DefaultMaxPayloadBytes,
        int maxUncompressedBytes = DefaultMaxUncompressedBytes,
        int compressionThresholdBytes = DefaultCompressionThresholdBytes,
        CompressionLevel compressionLevel = CompressionLevel.Fastest)
    {
        ArgumentNullException.ThrowIfNull(innerCodec);
        if (maxWirePayloadBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxWirePayloadBytes),
                maxWirePayloadBytes,
                "MaxWirePayloadBytes must be positive.");
        }

        if (maxUncompressedBytes < maxWirePayloadBytes)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxUncompressedBytes),
                maxUncompressedBytes,
                "MaxUncompressedBytes must be greater than or equal to MaxWirePayloadBytes.");
        }

        if (compressionThresholdBytes < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(compressionThresholdBytes),
                compressionThresholdBytes,
                "CompressionThresholdBytes must be non-negative.");
        }

        _innerCodec = innerCodec;
        MaxWirePayloadBytes = maxWirePayloadBytes;
        MaxUncompressedBytes = maxUncompressedBytes;
        CompressionThresholdBytes = compressionThresholdBytes;
        CompressionLevel = compressionLevel;
    }

    /// <summary>
    ///     获取单条线上传输报文允许的最大字节数（含 1 字节帧头）。
    /// </summary>
    public int MaxWirePayloadBytes
    {
        get;
    }

    /// <summary>
    ///     获取单条报文允许的最大未压缩字节数。
    /// </summary>
    public int MaxUncompressedBytes
    {
        get;
    }

    /// <summary>
    ///     获取启用压缩所需的最小原始载荷字节数。
    /// </summary>
    public int CompressionThresholdBytes
    {
        get;
    }

    /// <summary>
    ///     获取当前使用的 Brotli 压缩级别。
    /// </summary>
    public CompressionLevel CompressionLevel
    {
        get;
    }

    /// <inheritdoc />
    public byte[] Encode(TEnvelope envelope)
    {
        if (!TryEncode(envelope, out var payload, out var error))
        {
            throw new InvalidOperationException(
                $"Failed to encode compressed packet: {error ?? "encode_failed"}.");
        }

        return payload;
    }

    /// <inheritdoc />
    public bool TryEncode(
        TEnvelope envelope,
        [NotNullWhen(true)] out byte[]? payload,
        out string? error)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        if (!_innerCodec.TryEncode(envelope, out var rawBytes, out var innerError))
        {
            payload = null;
            error = innerError ?? "encode_failed";
            return false;
        }

        if (rawBytes.Length > MaxUncompressedBytes)
        {
            payload = null;
            error = "uncompressed_payload_too_large";
            return false;
        }

        var framed = FramePayload(rawBytes);
        if (framed.Length > MaxWirePayloadBytes)
        {
            payload = null;
            error = "payload_too_large";
            return false;
        }

        payload = framed;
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
        if (payload.Length < 2 || payload.Length > MaxWirePayloadBytes)
        {
            error = "invalid_payload_size";
            return false;
        }

        var header = payload[0];
        var body = payload[1..];
        if (header == RawFrameHeader)
        {
            if (body.Length > MaxUncompressedBytes)
            {
                error = "decompressed_payload_too_large";
                return false;
            }

            return _innerCodec.TryDecode(body, out envelope, out error);
        }

        if (header != BrotliFrameHeader)
        {
            error = "invalid_compression_header";
            return false;
        }

        if (!TryDecompressBounded(body, out var decompressed, out var decompressError))
        {
            error = decompressError;
            return false;
        }

        return _innerCodec.TryDecode(decompressed, out envelope, out error);
    }

    private byte[] FramePayload(byte[] rawBytes)
    {
        if (rawBytes.Length < CompressionThresholdBytes)
        {
            return CreateFramedBuffer(RawFrameHeader, rawBytes);
        }

        using var compressedStream = new MemoryStream(Math.Min(rawBytes.Length, 4096));
        compressedStream.WriteByte(BrotliFrameHeader);
        using (var brotli = new BrotliStream(compressedStream, CompressionLevel, leaveOpen: true))
        {
            brotli.Write(rawBytes, 0, rawBytes.Length);
        }

        // 若压缩后反而未缩小（例如已压缩或高熵数据），自动退回原始透传帧避免无谓解压开销。
        if (compressedStream.Length >= rawBytes.Length + 1L)
        {
            return CreateFramedBuffer(RawFrameHeader, rawBytes);
        }

        return compressedStream.ToArray();
    }

    private static byte[] CreateFramedBuffer(byte header, byte[] body)
    {
        var result = new byte[body.Length + 1];
        result[0] = header;
        Buffer.BlockCopy(body, 0, result, 1, body.Length);
        return result;
    }

    private bool TryDecompressBounded(
        ReadOnlySpan<byte> compressedBody,
        [NotNullWhen(true)] out byte[]? decompressed,
        out string? error)
    {
        decompressed = null;
        var rentedChunk = ArrayPool<byte>.Shared.Rent(DecompressChunkSize);
        try
        {
            using var output = new MemoryStream(Math.Min(compressedBody.Length * 4, MaxUncompressedBytes));
            if (!TryDecompressStream(compressedBody, rentedChunk, output, out var totalRead, out error))
            {
                return false;
            }

            if (totalRead == 0)
            {
                error = "invalid_payload_size";
                return false;
            }

            decompressed = output.ToArray();
            error = null;
            return true;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(rentedChunk);
        }
    }

    private bool TryDecompressStream(
        ReadOnlySpan<byte> remaining,
        byte[] rentedChunk,
        MemoryStream output,
        out int totalRead,
        out string? error)
    {
        using var decoder = new BrotliDecoder();
        totalRead = 0;
        while (true)
        {
            var status = decoder.Decompress(remaining, rentedChunk, out var bytesConsumed, out var bytesWritten);
            if (bytesWritten > 0)
            {
                // 在写入输出流前即校验累计字节数，避免恶意压缩炸弹触发大内存分配。
                totalRead += bytesWritten;
                if (totalRead > MaxUncompressedBytes)
                {
                    error = "decompressed_payload_too_large";
                    return false;
                }

                output.Write(rentedChunk, 0, bytesWritten);
            }

            remaining = remaining[bytesConsumed..];
            if (status == OperationStatus.Done)
            {
                error = remaining.IsEmpty ? null : "corrupted_compressed_payload";
                return remaining.IsEmpty;
            }

            if (status == OperationStatus.DestinationTooSmall && (bytesConsumed > 0 || bytesWritten > 0))
            {
                continue;
            }

            // OperationStatus.NeedMoreData（截断帧）、无进展或 OperationStatus.InvalidData 均视为损坏载荷。
            error = "corrupted_compressed_payload";
            return false;
        }
    }
}
