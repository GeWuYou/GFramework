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

        return TryDecodeCompressed(body, out envelope, out error);
    }

    private byte[] FramePayload(byte[] rawBytes)
    {
        if (rawBytes.Length < CompressionThresholdBytes || CompressionLevel == CompressionLevel.NoCompression)
        {
            return CreateFramedBuffer(RawFrameHeader, rawBytes);
        }

        var maxCompressedLength = Math.Max(rawBytes.Length, BrotliEncoder.GetMaxCompressedLength(rawBytes.Length));
        var pool = ArrayPool<byte>.Shared;
        var rented = pool.Rent(maxCompressedLength);
        try
        {
            var quality = MapBrotliQuality(CompressionLevel);
            if (!BrotliEncoder.TryCompress(rawBytes, rented, out var bytesWritten, quality, window: 22) ||
                bytesWritten >= rawBytes.Length)
            {
                // 若压缩失败或压缩后反而未缩小（例如已压缩或高熵数据），自动退回原始透传帧避免无谓解压开销。
                return CreateFramedBuffer(RawFrameHeader, rawBytes);
            }

            var framed = new byte[bytesWritten + 1];
            framed[0] = BrotliFrameHeader;
            Buffer.BlockCopy(rented, 0, framed, 1, bytesWritten);
            return framed;
        }
        finally
        {
            pool.Return(rented);
        }
    }

    private static int MapBrotliQuality(CompressionLevel level) => level switch
    {
        CompressionLevel.Fastest => 1,
        CompressionLevel.SmallestSize => 11,
        CompressionLevel.NoCompression => 0,
        _ => 4,
    };

    private static byte[] CreateFramedBuffer(byte header, byte[] body)
    {
        var result = new byte[body.Length + 1];
        result[0] = header;
        Buffer.BlockCopy(body, 0, result, 1, body.Length);
        return result;
    }

    // 解码器同步消费有效切片。池化数组仅属于本次调用，不能跨报文或线程共享可写状态。
    private bool TryDecodeCompressed(
        ReadOnlySpan<byte> remaining,
        [NotNullWhen(true)] out TEnvelope? envelope,
        out string? error)
    {
        envelope = default;
        using var decoder = new BrotliDecoder();
        var pool = ArrayPool<byte>.Shared;
        var buffer = pool.Rent(Math.Min(DecompressChunkSize, MaxUncompressedBytes));
        var length = 0;
        Span<byte> overflow = stackalloc byte[1];
        try
        {
            while (true)
            {
                // 池可能返回更大的桶。达到上限后仍允许消费无输出的流尾，但不再扩容。
                var capacity = Math.Min(buffer.Length, MaxUncompressedBytes);
                var destination = length == MaxUncompressedBytes ? overflow : buffer.AsSpan(length, capacity - length);
                var status = decoder.Decompress(remaining, destination, out var consumed, out var written);
                if (written > MaxUncompressedBytes - length)
                {
                    error = "decompressed_payload_too_large";
                    return false;
                }

                length += written;
                remaining = remaining[consumed..];
                if (status == OperationStatus.Done && remaining.IsEmpty)
                {
                    if (length == 0)
                    {
                        error = "invalid_payload_size";
                        return false;
                    }

                    return _innerCodec.TryDecode(buffer.AsSpan(0, length), out envelope, out error);
                }

                if (status != OperationStatus.DestinationTooSmall || (consumed == 0 && written == 0))
                {
                    error = "corrupted_compressed_payload";
                    return false;
                }

                if (length == capacity && capacity < MaxUncompressedBytes)
                {
                    var next = pool.Rent(capacity + Math.Min(capacity, MaxUncompressedBytes - capacity));
                    buffer.AsSpan(0, length).CopyTo(next);
                    pool.Return(buffer, clearArray: true);
                    buffer = next;
                }
            }
        }
        finally
        {
            pool.Return(buffer, clearArray: true);
        }
    }
}
