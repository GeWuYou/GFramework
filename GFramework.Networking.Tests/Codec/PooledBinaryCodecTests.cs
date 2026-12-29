// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.IO;
using GFramework.Networking.Codec;
using NUnit.Framework;

namespace GFramework.Networking.Tests.Codec;

/// <summary>
///     验证 <see cref="PooledBinaryWriter" /> 与 <see cref="BinarySpanReader" /> 的变长整数、ZigZag、
///     16 位定点数、扩容与越界/畸形报文防护契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class PooledBinaryCodecTests
{
    /// <summary>验证定长原语、字符串与池化缓冲区自动扩容往返一致。</summary>
    [Test]
    public void WriterAndReader_Should_RoundTripFixedPrimitivesStringsAndGrowBuffer()
    {
        using var writer = new PooledBinaryWriter(initialCapacity: 8);
        writer.WriteByte(0xAB);
        writer.WriteBool(value: true);
        writer.WriteBool(value: false);
        writer.WriteInt16(-12345);
        writer.WriteUInt16(54321);
        writer.WriteInt32(-1_234_567_890);
        writer.WriteUInt32(3_456_789_012U);
        writer.WriteInt64(long.MinValue);
        writer.WriteUInt64(ulong.MaxValue);
        writer.WriteSingle(3.25f);
        writer.WriteDouble(-12345.6789d);
        writer.WriteLengthPrefixedBytes([1, 2, 3, 4]);
        writer.WriteString("Hello 网络帧!");

        var reader = new BinarySpanReader(writer.WrittenSpan);
        Assert.That(reader.ReadByte(), Is.EqualTo(0xAB));
        Assert.That(reader.ReadBool(), Is.True);
        Assert.That(reader.ReadBool(), Is.False);
        Assert.That(reader.ReadInt16(), Is.EqualTo(-12345));
        Assert.That(reader.ReadUInt16(), Is.EqualTo(54321));
        Assert.That(reader.ReadInt32(), Is.EqualTo(-1_234_567_890));
        Assert.That(reader.ReadUInt32(), Is.EqualTo(3_456_789_012U));
        Assert.That(reader.ReadInt64(), Is.EqualTo(long.MinValue));
        Assert.That(reader.ReadUInt64(), Is.EqualTo(ulong.MaxValue));
        Assert.That(reader.ReadSingle(), Is.EqualTo(3.25f));
        Assert.That(reader.ReadDouble(), Is.EqualTo(-12345.6789d));
        Assert.That(reader.ReadLengthPrefixedBytes().ToArray(), Is.EqualTo(new byte[] { 1, 2, 3, 4 }));
        Assert.That(reader.ReadString(), Is.EqualTo("Hello 网络帧!"));
        Assert.That(reader.IsAtEnd, Is.True);
    }

    /// <summary>验证 LEB128 变长无符号整数、ZigZag 有符号整数及 Fixed16 量化往返一致。</summary>
    [Test]
    public void WriterAndReader_Should_RoundTripVarUIntZigZagAndFixed16()
    {
        uint[] varUInts = [0U, 1U, 127U, 128U, 16383U, 16384U, uint.MaxValue];
        ulong[] varUInt64s = [0UL, 127UL, 128UL, ulong.MaxValue];
        int[] zigZags = [0, -1, 1, -2, 2, -64, 64, int.MinValue, int.MaxValue];
        long[] zigZag64s = [0L, -1L, 1L, long.MinValue, long.MaxValue];

        using var writer = new PooledBinaryWriter(initialCapacity: 8);
        foreach (var v in varUInts)
        {
            writer.WriteVarUInt(v);
        }

        foreach (var v in varUInt64s)
        {
            writer.WriteVarUInt64(v);
        }

        foreach (var v in zigZags)
        {
            writer.WriteZigZag(v);
        }

        foreach (var v in zigZag64s)
        {
            writer.WriteZigZag64(v);
        }

        writer.WriteFixed16(-12.5f, scale: 256f);
        writer.WriteFixed16(0.75f, min: -1f, max: 1f);

        var reader = new BinarySpanReader(writer.WrittenSpan);
        foreach (var expected in varUInts)
        {
            Assert.That(reader.ReadVarUInt(), Is.EqualTo(expected));
        }

        foreach (var expected in varUInt64s)
        {
            Assert.That(reader.ReadVarUInt64(), Is.EqualTo(expected));
        }

        foreach (var expected in zigZags)
        {
            Assert.That(reader.ReadZigZag(), Is.EqualTo(expected));
        }

        foreach (var expected in zigZag64s)
        {
            Assert.That(reader.ReadZigZag64(), Is.EqualTo(expected));
        }

        Assert.That(reader.ReadFixed16(scale: 256f), Is.EqualTo(-12.5f).Within(1f / 256f));
        Assert.That(reader.ReadFixed16(min: -1f, max: 1f), Is.EqualTo(0.75f).Within(0.0002f));
        Assert.That(reader.IsAtEnd, Is.True);
    }

    /// <summary>验证 Fixed16 越界值、超容写入、截断读取及溢出 LEB128 均抛出预期异常。</summary>
    [Test]
    public void BoundsAndMalformedInputs_Should_BeRejectedStrictly()
    {
        using var writer = new PooledBinaryWriter(initialCapacity: 8, maxCapacity: 16);
        Assert.Throws<ArgumentOutOfRangeException>(() => writer.WriteFixed16(200f, scale: 256f));
        Assert.Throws<ArgumentOutOfRangeException>(() => writer.WriteFixed16(1.5f, min: 0f, max: 1f));
        Assert.Throws<ArgumentOutOfRangeException>(() => writer.WriteFixed16(float.NaN, min: 0f, max: 1f));
        Assert.Throws<ArgumentException>(() => writer.WriteFixed16(0.5f, min: 1f, max: 1f));
        Assert.Throws<InvalidOperationException>(() => writer.WriteBytes(new byte[20]));

        Assert.Throws<EndOfStreamException>(() =>
        {
            var truncated = new BinarySpanReader([0x80, 0x80]);
            _ = truncated.ReadVarUInt();
        });

        Assert.Throws<InvalidDataException>(() =>
        {
            var overflow = new BinarySpanReader([0x80, 0x80, 0x80, 0x80, 0x10]);
            _ = overflow.ReadVarUInt();
        });

        Assert.Throws<InvalidDataException>(() =>
        {
            var invalidBool = new BinarySpanReader([0x02]);
            _ = invalidBool.ReadBool();
        });

        Assert.Throws<InvalidDataException>(() =>
        {
            using var w = new PooledBinaryWriter();
            w.WriteVarUInt(500U);
            var reader = new BinarySpanReader(w.WrittenSpan);
            _ = reader.ReadLengthPrefixedBytes(maxLength: 100);
        });
    }

    /// <summary>验证 WriteVarUInt 与 WriteVarUInt64 按实际编码字节长度预留容量，不因最坏情况预留而提前触发超容。</summary>
    [Test]
    public void WriteVarUInt_Should_ReserveExactEncodedLengthNearCapacityLimit()
    {
        using var tightWriter = new PooledBinaryWriter(initialCapacity: 1, maxCapacity: 1);
        tightWriter.WriteVarUInt(0U);
        Assert.That(tightWriter.WrittenCount, Is.EqualTo(1));

        tightWriter.Reset();
        tightWriter.WriteVarUInt(127U);
        Assert.That(tightWriter.WrittenCount, Is.EqualTo(1));

        tightWriter.Reset();
        Assert.Throws<InvalidOperationException>(() => tightWriter.WriteVarUInt(128U));

        tightWriter.Reset();
        tightWriter.WriteVarUInt64(127UL);
        Assert.That(tightWriter.WrittenCount, Is.EqualTo(1));

        tightWriter.Reset();
        Assert.Throws<InvalidOperationException>(() => tightWriter.WriteVarUInt64(128UL));

        using var twoByteWriter = new PooledBinaryWriter(initialCapacity: 2, maxCapacity: 2);
        twoByteWriter.WriteVarUInt(16383U);
        Assert.That(twoByteWriter.WrittenCount, Is.EqualTo(2));
        var reader = new BinarySpanReader(twoByteWriter.WrittenSpan);
        Assert.That(reader.ReadVarUInt(), Is.EqualTo(16383U));
    }
}
