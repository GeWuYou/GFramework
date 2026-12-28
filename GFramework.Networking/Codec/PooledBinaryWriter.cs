// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers;
using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace GFramework.Networking.Codec;

/// <summary>
///     基于 <see cref="ArrayPool{T}" /> 的零 GC 压力网络二进制写入器：
///     支持定长小端序原语、无符号 LEB128 变长整数（<see cref="WriteVarUInt" />）、
///     ZigZag 有符号变长整数（<see cref="WriteZigZag" />）、带严格越界校验的 16 位定点数（<see cref="WriteFixed16(float, float, float)" />）
///     以及长度前缀字节/UTF-8 字符串。
/// </summary>
/// <remarks>
///     调用方必须通过 <see langword="using" /> 或显式调用 <see cref="Dispose" /> 归还池化缓冲区；
///     此类型非线程安全，应在单条序列化管线上独占使用。
/// </remarks>
public sealed class PooledBinaryWriter : IDisposable
{
    /// <summary>默认初始池化缓冲区字节容量。</summary>
    public const int DefaultInitialCapacity = 256;

    /// <summary>默认单报文最大允许写入字节上限（4 MiB），防止异常载荷导致内存耗尽。</summary>
    public const int DefaultMaxCapacity = 4 * 1024 * 1024;

    private readonly ArrayPool<byte> _pool;
    private readonly int _maxCapacity;
    private byte[]? _buffer;
    private int _written;

    /// <summary>
    ///     使用指定初始容量、上限与数组池创建池化二进制写入器。
    /// </summary>
    /// <param name="initialCapacity">初始租用缓冲区大小（字节，必须大于 0）。</param>
    /// <param name="maxCapacity">允许自动扩容的最大字节上限（必须大于等于 <paramref name="initialCapacity" />）。</param>
    /// <param name="pool">可选字节数组池；为空时使用 <see cref="ArrayPool{T}.Shared" />。</param>
    public PooledBinaryWriter(
        int initialCapacity = DefaultInitialCapacity,
        int maxCapacity = DefaultMaxCapacity,
        ArrayPool<byte>? pool = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(initialCapacity);
        if (maxCapacity < initialCapacity)
        {
            throw new ArgumentOutOfRangeException(nameof(maxCapacity), "maxCapacity must be >= initialCapacity.");
        }

        _pool = pool ?? ArrayPool<byte>.Shared;
        _maxCapacity = maxCapacity;
        _buffer = _pool.Rent(initialCapacity);
    }

    /// <summary>获取当前已写入的总字节数。</summary>
    public int WrittenCount
    {
        get
        {
            ThrowIfDisposed();
            return _written;
        }
    }

    /// <summary>获取指向当前已写入字节区间的只读切片。</summary>
    public ReadOnlySpan<byte> WrittenSpan
    {
        get
        {
            ThrowIfDisposed();
            return _buffer.AsSpan(0, _written);
        }
    }

    /// <summary>获取指向当前已写入字节区间的只读内存视图。</summary>
    public ReadOnlyMemory<byte> WrittenMemory
    {
        get
        {
            ThrowIfDisposed();
            return _buffer.AsMemory(0, _written);
        }
    }

    /// <summary>将写入游标归零以复用当前池化缓冲区。</summary>
    public void Reset()
    {
        ThrowIfDisposed();
        _written = 0;
    }

    /// <summary>将当前已写入内容复制为一个独立字节数组。</summary>
    /// <returns>长度为 <see cref="WrittenCount" /> 的新数组。</returns>
    public byte[] ToArray()
    {
        return WrittenSpan.ToArray();
    }

    /// <summary>写入单个无符号字节。</summary>
    /// <param name="value">字节值。</param>
    public void WriteByte(byte value)
    {
        EnsureCapacity(1);
        _buffer![_written++] = value;
    }

    /// <summary>将布尔值编码为单字节（<c>1</c> 或 <c>0</c>）写入。</summary>
    /// <param name="value">布尔值。</param>
    public void WriteBool(bool value) => WriteByte(value ? (byte)1 : (byte)0);

    /// <summary>直接写入一段原始字节切片。</summary>
    /// <param name="bytes">待写入字节。</param>
    public void WriteBytes(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)
        {
            return;
        }

        EnsureCapacity(bytes.Length);
        bytes.CopyTo(_buffer.AsSpan(_written));
        _written += bytes.Length;
    }

    /// <summary>按小端序写入 16 位有符号整数。</summary>
    /// <param name="value">整数值。</param>
    public void WriteInt16(short value)
    {
        EnsureCapacity(2);
        BinaryPrimitives.WriteInt16LittleEndian(_buffer.AsSpan(_written), value);
        _written += 2;
    }

    /// <summary>按小端序写入 16 位无符号整数。</summary>
    /// <param name="value">无符号整数值。</param>
    public void WriteUInt16(ushort value)
    {
        EnsureCapacity(2);
        BinaryPrimitives.WriteUInt16LittleEndian(_buffer.AsSpan(_written), value);
        _written += 2;
    }

    /// <summary>按小端序写入 32 位有符号整数。</summary>
    /// <param name="value">整数值。</param>
    public void WriteInt32(int value)
    {
        EnsureCapacity(4);
        BinaryPrimitives.WriteInt32LittleEndian(_buffer.AsSpan(_written), value);
        _written += 4;
    }

    /// <summary>按小端序写入 32 位无符号整数。</summary>
    /// <param name="value">无符号整数值。</param>
    public void WriteUInt32(uint value)
    {
        EnsureCapacity(4);
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.AsSpan(_written), value);
        _written += 4;
    }

    /// <summary>按小端序写入 64 位有符号整数。</summary>
    /// <param name="value">整数值。</param>
    public void WriteInt64(long value)
    {
        EnsureCapacity(8);
        BinaryPrimitives.WriteInt64LittleEndian(_buffer.AsSpan(_written), value);
        _written += 8;
    }

    /// <summary>按小端序写入 64 位无符号整数。</summary>
    /// <param name="value">无符号整数值。</param>
    public void WriteUInt64(ulong value)
    {
        EnsureCapacity(8);
        BinaryPrimitives.WriteUInt64LittleEndian(_buffer.AsSpan(_written), value);
        _written += 8;
    }

    /// <summary>按 IEEE-754 小端序写入单精度浮点数。</summary>
    /// <param name="value">浮点值。</param>
    public void WriteSingle(float value)
    {
        EnsureCapacity(4);
        BinaryPrimitives.WriteSingleLittleEndian(_buffer.AsSpan(_written), value);
        _written += 4;
    }

    /// <summary>按 IEEE-754 小端序写入双精度浮点数。</summary>
    /// <param name="value">浮点值。</param>
    public void WriteDouble(double value)
    {
        EnsureCapacity(8);
        BinaryPrimitives.WriteDoubleLittleEndian(_buffer.AsSpan(_written), value);
        _written += 8;
    }

    /// <summary>按无符号 LEB128 变长编码写入 32 位无符号整数（占 1..5 字节）。</summary>
    /// <param name="value">32 位无符号整数。</param>
    public void WriteVarUInt(uint value)
    {
        EnsureCapacity(GetVarUIntByteCount(value));
        var buffer = _buffer!;
        while (value >= 0x80U)
        {
            buffer[_written++] = (byte)((value & 0x7FU) | 0x80U);
            value >>= 7;
        }

        buffer[_written++] = (byte)value;
    }

    /// <summary>按无符号 LEB128 变长编码写入 64 位无符号整数（占 1..10 字节）。</summary>
    /// <param name="value">64 位无符号整数。</param>
    public void WriteVarUInt64(ulong value)
    {
        EnsureCapacity(GetVarUInt64ByteCount(value));
        var buffer = _buffer!;
        while (value >= 0x80UL)
        {
            buffer[_written++] = (byte)((value & 0x7FUL) | 0x80UL);
            value >>= 7;
        }

        buffer[_written++] = (byte)value;
    }

    private static int GetVarUIntByteCount(uint value)
    {
        var count = 1;
        while (value >= 0x80U)
        {
            value >>= 7;
            count++;
        }

        return count;
    }

    private static int GetVarUInt64ByteCount(ulong value)
    {
        var count = 1;
        while (value >= 0x80UL)
        {
            value >>= 7;
            count++;
        }

        return count;
    }

    /// <summary>对 32 位有符号整数执行 ZigZag 映射后以 LEB128 变长编码写入，使小绝对值负数仅占 1 字节。</summary>
    /// <param name="value">32 位有符号整数。</param>
    public void WriteZigZag(int value)
    {
        var encoded = unchecked((uint)((value << 1) ^ (value >> 31)));
        WriteVarUInt(encoded);
    }

    /// <summary>对 64 位有符号整数执行 ZigZag 映射后以 LEB128 变长编码写入。</summary>
    /// <param name="value">64 位有符号整数。</param>
    public void WriteZigZag64(long value)
    {
        var encoded = unchecked((ulong)((value << 1) ^ (value >> 63)));
        WriteVarUInt64(encoded);
    }

    /// <summary>
    ///     将有限浮点数按比例因子 <paramref name="scale" /> 量化为有符号 16 位定点数（<see cref="short" />）并执行严格上下界检查。
    /// </summary>
    /// <param name="value">待量化有限浮点数。</param>
    /// <param name="scale">正有限量化比例因子（例如 <c>256f</c> 表示 1/256 精度）。</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="scale" /> 非正或非有限，或 <paramref name="value" /> 非有限，或缩放结果超出 <c>[short.MinValue, short.MaxValue]</c> 时抛出。
    /// </exception>
    public void WriteFixed16(float value, float scale)
    {
        if (!float.IsFinite(scale) || scale <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(scale), "Fixed16 scale must be positive and finite.");
        }

        if (!float.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Fixed16 value must be finite.");
        }

        var scaled = Math.Round((double)value * scale, MidpointRounding.AwayFromZero);
        if (scaled < short.MinValue || scaled > short.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                string.Create(CultureInfo.InvariantCulture, $"Value {value} with scale {scale} overflows signed 16-bit fixed-point range."));
        }

        WriteInt16((short)scaled);
    }

    /// <summary>
    ///     将处于闭区间 <c>[min, max]</c> 内的有限浮点数线性量化为无符号 16 位定点数（<c>0..65535</c>），
    ///     并在范围非法或值越界时抛出异常。
    /// </summary>
    /// <param name="value">处于 <c>[min, max]</c> 内的有限浮点数。</param>
    /// <param name="min">区间下界（有限）。</param>
    /// <param name="max">区间上界（有限且严格大于 <paramref name="min" />）。</param>
    /// <exception cref="ArgumentException"><paramref name="min" /> 或 <paramref name="max" /> 非有限，或 <c>min &gt;= max</c> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value" /> 非有限或超出 <c>[min, max]</c> 时抛出。</exception>
    public void WriteFixed16(float value, float min, float max)
    {
        if (!float.IsFinite(min) || !float.IsFinite(max) || min >= max)
        {
            throw new ArgumentException("Fixed16 range requires finite bounds with min < max.", nameof(min));
        }

        if (!float.IsFinite(value) || value < min || value > max)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                string.Create(CultureInfo.InvariantCulture, $"Value {value} is outside Fixed16 bounds [{min}, {max}]."));
        }

        var normalized = ((double)value - min) / ((double)max - min);
        var quantized = (ushort)Math.Clamp(
            Math.Round(normalized * ushort.MaxValue, MidpointRounding.AwayFromZero),
            0d,
            ushort.MaxValue);
        WriteUInt16(quantized);
    }

    /// <summary>写入以 LEB128 长度前缀开头的字节块。</summary>
    /// <param name="bytes">字节切片。</param>
    public void WriteLengthPrefixedBytes(ReadOnlySpan<byte> bytes)
    {
        WriteVarUInt((uint)bytes.Length);
        WriteBytes(bytes);
    }

    /// <summary>将字符串按 LEB128 字节长度前缀 + UTF-8 字节序列写入。</summary>
    /// <param name="value">字符串（不可为 <see langword="null" />）。</param>
    public void WriteString(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length == 0)
        {
            WriteVarUInt(0U);
            return;
        }

        var byteCount = Encoding.UTF8.GetByteCount(value);
        WriteVarUInt((uint)byteCount);
        EnsureCapacity(byteCount);
        var written = Encoding.UTF8.GetBytes(value, _buffer.AsSpan(_written, byteCount));
        _written += written;
    }

    /// <summary>归还底层池化数组并标记写入器已释放。</summary>
    public void Dispose()
    {
        var buffer = _buffer;
        if (buffer is null)
        {
            return;
        }

        _buffer = null;
        _written = 0;
        _pool.Return(buffer);
    }

    private void EnsureCapacity(int additionalBytes)
    {
        ThrowIfDisposed();
        ArgumentOutOfRangeException.ThrowIfNegative(additionalBytes);

        var requiredLong = (long)_written + additionalBytes;
        if (requiredLong > _maxCapacity)
        {
            throw new InvalidOperationException(
                string.Create(CultureInfo.InvariantCulture, $"PooledBinaryWriter payload size {requiredLong} exceeds configured maxCapacity {_maxCapacity}."));
        }

        var required = (int)requiredLong;
        var current = _buffer!;
        if (required <= current.Length)
        {
            return;
        }

        var nextCapacity = current.Length;
        while (nextCapacity < required)
        {
            var doubled = nextCapacity * 2L;
            nextCapacity = doubled >= _maxCapacity ? _maxCapacity : (int)doubled;
        }

        var grown = _pool.Rent(nextCapacity);
        current.AsSpan(0, _written).CopyTo(grown);
        _pool.Return(current);
        _buffer = grown;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_buffer is null, this);
    }
}
