// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using GFramework.Networking.Codec;
using NUnit.Framework;

namespace GFramework.Networking.Tests.Codec;

/// <summary>
///     验证 <see cref="CompressedPacketCodec{TEnvelope}" /> 的小包直通、Brotli 压缩、边界上限与解压炸弹防护契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class CompressedPacketCodecTests
{
    /// <summary>
    ///     大报文预热后，解压层不应在 JSON 解码分配之外再生成整份载荷副本。
    /// </summary>
    [Test]
    public void LargeFramesAvoidPayloadSizedAllocationsBeyondInnerDecoding()
    {
        const int limit = 256 * 1024;
        const int iterations = 32;
        var inner = new JsonPacketCodec<TestPacketEnvelope>(TestPacketJsonContext.Default.TestPacketEnvelope, limit);
        var codec = new CompressedPacketCodec<TestPacketEnvelope>(inner, 4096, limit);
        var message = new TestPacketEnvelope(new string('a', 128 * 1024), 123);
        var plain = inner.Encode(message);
        var compressed = codec.Encode(message);
        Assert.That(compressed[0], Is.EqualTo(1));
        Assert.That(codec.TryDecode(compressed, out var decoded, out _), Is.True);
        Assert.That(decoded, Is.EqualTo(message));

        var start = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
            if (!inner.TryDecode(plain, out _, out var error))
                Assert.Fail(error ?? "Decode failed");
        var direct = GC.GetAllocatedBytesForCurrentThread() - start;
        start = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
            if (!codec.TryDecode(compressed, out _, out var error))
                Assert.Fail(error ?? "Decode failed");
        var framed = GC.GetAllocatedBytesForCurrentThread() - start;

        TestContext.Progress.WriteLine(string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"Bytes per decode: direct={direct / iterations}, framed={framed / iterations}"));
        Assert.That((framed - direct) / iterations, Is.LessThan(plain.Length));
    }

    /// <summary>
    ///     池化数组长度不代表允许解压的字节数，恰好达到上限时仍应解码成功。
    /// </summary>
    [TestCase(8192)]
    [TestCase(8193)]
    [TestCase(65536)]
    public void DecodeHonorsExactOutputLimit(int limit)
    {
        var inner = new JsonPacketCodec<TestPacketEnvelope>(TestPacketJsonContext.Default.TestPacketEnvelope, limit + 1);
        var codec = new CompressedPacketCodec<TestPacketEnvelope>(inner, 1024, limit);
        var encoder = new CompressedPacketCodec<TestPacketEnvelope>(inner, 1024, limit + 1);
        var overhead = inner.Encode(new TestPacketEnvelope("", 1)).Length;
        var exact = new TestPacketEnvelope(new string('x', limit - overhead), 1);
        var excess = new TestPacketEnvelope(exact.Kind + "x", 1);

        Assert.That(codec.TryDecode(encoder.Encode(excess), out _, out var error), Is.False);
        Assert.That(error, Is.EqualTo("decompressed_payload_too_large"));
        Assert.That(codec.TryDecode(encoder.Encode(exact), out var result, out _), Is.True);
        Assert.That(result, Is.EqualTo(exact));
    }

    [Test]
    public void SmallPayloadsBelowThresholdPassThroughWithoutCompressionAndRoundTrip()
    {
        var inner = new JsonPacketCodec<TestPacketEnvelope>(
            TestPacketJsonContext.Default.TestPacketEnvelope,
            maxPayloadBytes: 64 * 1024);
        var codec = new CompressedPacketCodec<TestPacketEnvelope>(
            inner,
            maxWirePayloadBytes: 4096,
            maxUncompressedBytes: 64 * 1024,
            compressionThresholdBytes: 512);

        var envelope = new TestPacketEnvelope("ping", 42);
        Assert.That(codec.TryEncode(envelope, out var wire, out var encodeError), Is.True);
        Assert.That(encodeError, Is.Null);
        Assert.That(wire, Is.Not.Null);
        Assert.That(wire![0], Is.EqualTo(0x00));

        Assert.That(codec.TryDecode(wire, out var decoded, out var decodeError), Is.True);
        Assert.That(decodeError, Is.Null);
        Assert.That(decoded, Is.EqualTo(envelope));
    }

    [Test]
    public void LargeRepetitivePayloadsCompressSignificantlyAndRoundTripCleanly()
    {
        var inner = new JsonPacketCodec<TestPacketEnvelope>(
            TestPacketJsonContext.Default.TestPacketEnvelope,
            maxPayloadBytes: 512 * 1024);
        var codec = new CompressedPacketCodec<TestPacketEnvelope>(
            inner,
            maxWirePayloadBytes: 16 * 1024,
            maxUncompressedBytes: 512 * 1024,
            compressionThresholdBytes: 256);

        var largeText = string.Concat(System.Linq.Enumerable.Repeat("{\"id\":1,\"hp\":100,\"state\":0},", 1024));
        var envelope = new TestPacketEnvelope(largeText, 99);
        var rawBytes = inner.Encode(envelope);

        Assert.That(rawBytes.Length, Is.GreaterThan(20_000));
        Assert.That(codec.TryEncode(envelope, out var wire, out var encodeError), Is.True);
        Assert.That(encodeError, Is.Null);
        Assert.That(wire![0], Is.EqualTo(0x01));
        Assert.That(wire.Length, Is.LessThan(rawBytes.Length / 5));

        Assert.That(codec.TryDecode(wire, out var decoded, out var decodeError), Is.True);
        Assert.That(decodeError, Is.Null);
        Assert.That(decoded, Is.EqualTo(envelope));
    }

    [Test]
    public void TryEncodeRejectsOversizedWireAndUncompressedPayloadsWithoutThrowing()
    {
        var inner = new JsonPacketCodec<TestPacketEnvelope>(
            TestPacketJsonContext.Default.TestPacketEnvelope,
            maxPayloadBytes: 64 * 1024);
        var codec = new CompressedPacketCodec<TestPacketEnvelope>(
            inner,
            maxWirePayloadBytes: 32,
            maxUncompressedBytes: 256,
            compressionThresholdBytes: 64);

        var exceedsUncompressed = new TestPacketEnvelope(new string('x', 300), 1);
        Assert.That(codec.TryEncode(exceedsUncompressed, out var payloadA, out var errorA), Is.False);
        Assert.That(payloadA, Is.Null);
        Assert.That(errorA, Is.EqualTo("uncompressed_payload_too_large"));
        Assert.That(() => codec.Encode(exceedsUncompressed), Throws.InvalidOperationException);

        var incompressible = new TestPacketEnvelope(Convert.ToBase64String(CreatePseudoRandomBytes(120)), 2);
        Assert.That(codec.TryEncode(incompressible, out var payloadB, out var errorB), Is.False);
        Assert.That(payloadB, Is.Null);
        Assert.That(errorB, Is.EqualTo("payload_too_large"));
    }

    [Test]
    public void TryDecodeRejectsDecompressionBombsCorruptedDataAndUnknownHeaders()
    {
        var inner = new JsonPacketCodec<TestPacketEnvelope>(
            TestPacketJsonContext.Default.TestPacketEnvelope,
            maxPayloadBytes: 256 * 1024);
        var decoder = new CompressedPacketCodec<TestPacketEnvelope>(
            inner,
            maxWirePayloadBytes: 4096,
            maxUncompressedBytes: 4096,
            compressionThresholdBytes: 64);

        var bombRaw = Encoding.UTF8.GetBytes("{\"kind\":\"" + new string('A', 32 * 1024) + "\",\"sequence\":1}");
        using var bombStream = new MemoryStream();
        bombStream.WriteByte(0x01);
        using (var brotli = new BrotliStream(bombStream, CompressionLevel.Optimal, leaveOpen: true))
        {
            brotli.Write(bombRaw, 0, bombRaw.Length);
        }

        var bombWire = bombStream.ToArray();
        Assert.That(bombWire.Length, Is.LessThan(256));
        Assert.That(decoder.TryDecode(bombWire, out _, out var bombError), Is.False);
        Assert.That(bombError, Is.EqualTo("decompressed_payload_too_large"));

        Assert.That(decoder.TryDecode([0x01, 0xFF, 0x00, 0xAA, 0xBB], out _, out var corruptError), Is.False);
        Assert.That(corruptError, Is.EqualTo("corrupted_compressed_payload"));

        var validEnvelope = new TestPacketEnvelope(string.Concat(System.Linq.Enumerable.Repeat("segment-", 128)), 7);
        Assert.That(decoder.TryEncode(validEnvelope, out var validWire, out _), Is.True);
        Assert.That(validWire![0], Is.EqualTo(0x01));
        var truncatedWire = validWire[..^3];
        Assert.That(decoder.TryDecode(truncatedWire, out _, out var truncatedError), Is.False);
        Assert.That(truncatedError, Is.EqualTo("corrupted_compressed_payload"));

        var trailingGarbageWire = new byte[validWire.Length + 2];
        Buffer.BlockCopy(validWire, 0, trailingGarbageWire, 0, validWire.Length);
        trailingGarbageWire[^1] = 0x55;
        Assert.That(decoder.TryDecode(trailingGarbageWire, out _, out var trailingError), Is.False);
        Assert.That(trailingError, Is.EqualTo("corrupted_compressed_payload"));

        Assert.That(decoder.TryDecode([0x09, 0x7B, 0x7D], out _, out var headerError), Is.False);
        Assert.That(headerError, Is.EqualTo("invalid_compression_header"));

        Assert.That(decoder.TryDecode([0x00], out _, out var shortError), Is.False);
        Assert.That(shortError, Is.EqualTo("invalid_payload_size"));
    }

    private static byte[] CreatePseudoRandomBytes(int length)
    {
        var result = new byte[length];
        var state = 0x12345678u;
        for (var i = 0; i < length; i++)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            result[i] = (byte)(state & 0xFF);
        }

        return result;
    }
}
