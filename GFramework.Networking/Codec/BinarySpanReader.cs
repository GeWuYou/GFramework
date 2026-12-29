// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Text;

namespace GFramework.Networking.Codec;

/// <summary>
///     零堆分配的 <see cref="ReadOnlySpan{T}" /> 网络二进制读取器：
///     与 <see cref="PooledBinaryWriter" /> 严格对称，对所有定长原语、LEB128 变长整数、ZigZag 有符号整数、
///     16 位定点数与长度前缀载荷执行完整边界与溢出校验，防止畸形网络报文引发越界读取或 DoS 分配。
/// </summary>
public ref struct BinarySpanReader
{
    private readonly ReadOnlySpan<byte> _buffer;
    private int _position;

    /// <summary>
    ///     使用指定只读字节切片初始化二进制读取器。
    /// </summary>
    /// <param name="buffer">原始网络报文切片。</param>
    public BinarySpanReader(ReadOnlySpan<byte> buffer)
    {
        _buffer = buffer;
        _position = 0;
    }

    /// <summary>获取当前已读取字节偏移。</summary>
    public readonly int Position => _position;

    /// <summary>获取底层切片总字节数。</summary>
    public readonly int Length => _buffer.Length;

    /// <summary>获取尚未读取的剩余字节数。</summary>
    public readonly int Remaining => _buffer.Length - _position;

    /// <summary>获取是否已读取至切片末尾。</summary>
    public readonly bool IsAtEnd => _position >= _buffer.Length;

    /// <summary>读取单个无符号字节。</summary>
    /// <returns>字节值。</returns>
    /// <exception cref="EndOfStreamException">剩余字节不足 1 字节时抛出。</exception>
    public byte ReadByte()
    {
        EnsureRemaining(1);
        return _buffer[_position++];
    }

    /// <summary>读取布尔值字节（仅接受 <c>0</c> 或 <c>1</c>）。</summary>
    /// <returns>解码后的布尔值。</returns>
    /// <exception cref="InvalidDataException">字节值既非 0 也非 1 时抛出。</exception>
    public bool ReadBool()
    {
        var raw = ReadByte();
        return raw switch
        {
            0 => false,
            1 => true,
            _ => throw new InvalidDataException($"Invalid boolean byte value: {raw}."),
        };
    }

    /// <summary>零拷贝切出指定长度的字节视图并推进游标。</summary>
    /// <param name="count">需要读取的非负字节数。</param>
    /// <returns>长度为 <paramref name="count" /> 的只读切片。</returns>
    public ReadOnlySpan<byte> ReadBytes(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        EnsureRemaining(count);
        var slice = _buffer.Slice(_position, count);
        _position += count;
        return slice;
    }

    /// <summary>跳过指定数量的字节并校验边界。</summary>
    /// <param name="count">要跳过的非负字节数。</param>
    public void Skip(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        EnsureRemaining(count);
        _position += count;
    }

    /// <summary>按小端序读取 16 位有符号整数。</summary>
    /// <returns>16 位有符号整数。</returns>
    public short ReadInt16()
    {
        EnsureRemaining(2);
        var value = BinaryPrimitives.ReadInt16LittleEndian(_buffer.Slice(_position, 2));
        _position += 2;
        return value;
    }

    /// <summary>按小端序读取 16 位无符号整数。</summary>
    /// <returns>16 位无符号整数。</returns>
    public ushort ReadUInt16()
    {
        EnsureRemaining(2);
        var value = BinaryPrimitives.ReadUInt16LittleEndian(_buffer.Slice(_position, 2));
        _position += 2;
        return value;
    }

    /// <summary>按小端序读取 32 位有符号整数。</summary>
    /// <returns>32 位有符号整数。</returns>
    public int ReadInt32()
    {
        EnsureRemaining(4);
        var value = BinaryPrimitives.ReadInt32LittleEndian(_buffer.Slice(_position, 4));
        _position += 4;
        return value;
    }

    /// <summary>按小端序读取 32 位无符号整数。</summary>
    /// <returns>32 位无符号整数。</returns>
    public uint ReadUInt32()
    {
        EnsureRemaining(4);
        var value = BinaryPrimitives.ReadUInt32LittleEndian(_buffer.Slice(_position, 4));
        _position += 4;
        return value;
    }

    /// <summary>按小端序读取 64 位有符号整数。</summary>
    /// <returns>64 位有符号整数。</returns>
    public long ReadInt64()
    {
        EnsureRemaining(8);
        var value = BinaryPrimitives.ReadInt64LittleEndian(_buffer.Slice(_position, 8));
        _position += 8;
        return value;
    }

    /// <summary>按小端序读取 64 位无符号整数。</summary>
    /// <returns>64 位无符号整数。</returns>
    public ulong ReadUInt64()
    {
        EnsureRemaining(8);
        var value = BinaryPrimitives.ReadUInt64LittleEndian(_buffer.Slice(_position, 8));
        _position += 8;
        return value;
    }

    /// <summary>按 IEEE-754 小端序读取单精度浮点数。</summary>
    /// <returns>单精度浮点数。</returns>
    public float ReadSingle()
    {
        EnsureRemaining(4);
        var value = BinaryPrimitives.ReadSingleLittleEndian(_buffer.Slice(_position, 4));
        _position += 4;
        return value;
    }

    /// <summary>按 IEEE-754 小端序读取双精度浮点数。</summary>
    /// <returns>双精度浮点数。</returns>
    public double ReadDouble()
    {
        EnsureRemaining(8);
        var value = BinaryPrimitives.ReadDoubleLittleEndian(_buffer.Slice(_position, 8));
        _position += 8;
        return value;
    }

    /// <summary>读取无符号 LEB128 变长编码的 32 位无符号整数（严格拒绝超过 5 字节或第 5 字节高位溢出的编码）。</summary>
    /// <returns>解码后的 32 位无符号整数。</returns>
    /// <exception cref="EndOfStreamException">变长序列在遇到终止字节前即耗尽缓冲区时抛出。</exception>
    /// <exception cref="InvalidDataException">编码溢出 32 位范围时抛出。</exception>
    public uint ReadVarUInt()
    {
        uint result = 0;
        for (var shift = 0; shift < 35; shift += 7)
        {
            var b = ReadByte();
            if (shift == 28 && b > 0x0F)
            {
                throw new InvalidDataException("Malformed 32-bit LEB128 varuint overflows uint.MaxValue.");
            }

            result |= (uint)(b & 0x7F) << shift;
            if ((b & 0x80) == 0)
            {
                return result;
            }
        }

        throw new InvalidDataException("Malformed 32-bit LEB128 varuint exceeds 5 bytes.");
    }

    /// <summary>读取无符号 LEB128 变长编码的 64 位无符号整数（严格拒绝超过 10 字节或第 10 字节高位溢出的编码）。</summary>
    /// <returns>解码后的 64 位无符号整数。</returns>
    /// <exception cref="EndOfStreamException">变长序列被截断时抛出。</exception>
    /// <exception cref="InvalidDataException">编码溢出 64 位范围时抛出。</exception>
    public ulong ReadVarUInt64()
    {
        ulong result = 0;
        for (var shift = 0; shift < 70; shift += 7)
        {
            var b = ReadByte();
            if (shift == 63 && b > 0x01)
            {
                throw new InvalidDataException("Malformed 64-bit LEB128 varuint overflows ulong.MaxValue.");
            }

            result |= (ulong)(b & 0x7F) << shift;
            if ((b & 0x80) == 0)
            {
                return result;
            }
        }

        throw new InvalidDataException("Malformed 64-bit LEB128 varuint exceeds 10 bytes.");
    }

    /// <summary>读取 ZigZag + LEB128 编码的 32 位有符号整数。</summary>
    /// <returns>解码后的 32 位有符号整数。</returns>
    public int ReadZigZag()
    {
        var raw = ReadVarUInt();
        return unchecked((int)((raw >> 1) ^ (uint)-(int)(raw & 1U)));
    }

    /// <summary>读取 ZigZag + LEB128 编码的 64 位有符号整数。</summary>
    /// <returns>解码后的 64 位有符号整数。</returns>
    public long ReadZigZag64()
    {
        var raw = ReadVarUInt64();
        return unchecked((long)((raw >> 1) ^ (ulong)-(long)(raw & 1UL)));
    }

    /// <summary>按比例因子 <paramref name="scale" /> 读取并反量化有符号 16 位定点数。</summary>
    /// <param name="scale">正有限量化比例因子（须与写入端一致）。</param>
    /// <returns>还原后的单精度浮点数。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="scale" /> 非正或非有限时抛出。</exception>
    public float ReadFixed16(float scale)
    {
        if (!float.IsFinite(scale) || scale <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), "Fixed16 scale must be positive and finite.");
        }

        var raw = ReadInt16();
        return (float)(raw / (double)scale);
    }

    /// <summary>按范围 <c>[min, max]</c> 读取并反量化无符号 16 位定点数。</summary>
    /// <param name="min">区间下界（有限）。</param>
    /// <param name="max">区间上界（有限且严格大于 <paramref name="min" />）。</param>
    /// <returns>还原后的单精度浮点数（严格落于 <c>[min, max]</c> 内）。</returns>
    /// <exception cref="ArgumentException">范围非法时抛出。</exception>
    public float ReadFixed16(float min, float max)
    {
        if (!float.IsFinite(min) || !float.IsFinite(max) || min >= max)
        {
            throw new ArgumentException("Fixed16 range requires finite bounds with min < max.", nameof(min));
        }

        var raw = ReadUInt16();
        var value = min + (((double)raw / ushort.MaxValue) * ((double)max - min));
        return Math.Clamp((float)value, min, max);
    }

    /// <summary>读取带 LEB128 长度前缀的字节切片，并强制校验最大允许长度与剩余缓冲区边界。</summary>
    /// <param name="maxLength">允许的最大载荷字节数（默认 1 MiB）。</param>
    /// <returns>零拷贝只读字节切片。</returns>
    public ReadOnlySpan<byte> ReadLengthPrefixedBytes(int maxLength = 1024 * 1024)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxLength);
        var length = ReadVarUInt();
        if (length > (uint)maxLength)
        {
            throw new InvalidDataException(string.Create(CultureInfo.InvariantCulture, $"Length-prefixed payload length {length} exceeds maximum allowed {maxLength}."));
        }

        return ReadBytes((int)length);
    }

    /// <summary>读取带 LEB128 字节长度前缀的 UTF-8 字符串。</summary>
    /// <param name="maxByteLength">允许的最大 UTF-8 字节数（默认 64 KiB）。</param>
    /// <returns>解码后的字符串。</returns>
    public string ReadString(int maxByteLength = 64 * 1024)
    {
        var bytes = ReadLengthPrefixedBytes(maxByteLength);
        return bytes.IsEmpty ? string.Empty : Encoding.UTF8.GetString(bytes);
    }

    private readonly void EnsureRemaining(int requiredBytes)
    {
        if (requiredBytes > Remaining)
        {
            throw new EndOfStreamException(
                string.Create(CultureInfo.InvariantCulture, $"Attempted to read {requiredBytes} byte(s) at position {_position}, but only {Remaining} byte(s) remain."));
        }
    }
}
