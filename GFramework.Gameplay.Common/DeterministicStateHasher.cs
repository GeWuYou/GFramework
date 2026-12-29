// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers;
using System.Text;

namespace GFramework.Gameplay.Common;

/// <summary>
///     零稳态分配、跨平台一致的流式 FNV-1a 64 位确定性状态哈希器，
///     适用于局内状态校验、回放脱同步检测与确定性缓存键生成。
/// </summary>
/// <remarks>
///     支持直接通过 <see langword="default"/> 或无参构造初始化；对 <c>-0.0</c> 与 <c>NaN</c> 浮点值执行规范化，
///     并对字符切片采用“长度前缀 + UTF-8 字节”编码以消除拼接边界碰撞。
/// </remarks>
public struct DeterministicStateHasher
{
    /// <summary>标准 FNV-1a 64 位偏移基准值。</summary>
    public const ulong OffsetBasis = 14695981039346656037UL;

    private const ulong Prime = 1099511628211UL;
    private const uint CanonicalQuietNaN32 = 0x7FC00000u;
    private const ulong CanonicalQuietNaN64 = 0x7FF8000000000000UL;

    private ulong _hash;
    private bool _initialized;

    /// <summary>使用标准 FNV-1a 64 位偏移基准值初始化哈希器。</summary>
    public DeterministicStateHasher()
    {
        _hash = OffsetBasis;
        _initialized = true;
    }

    /// <summary>使用自定义初始状态种子初始化哈希器。</summary>
    /// <param name="initialSeed">初始 64 位状态值。</param>
    public DeterministicStateHasher(ulong initialSeed)
    {
        _hash = initialSeed;
        _initialized = true;
    }

    /// <summary>获取当前累计的 64 位 FNV-1a 哈希值。</summary>
    public readonly ulong Value => _initialized ? _hash : OffsetBasis;

    /// <summary>重置哈希器至标准 FNV-1a 64 位偏移基准值。</summary>
    public void Reset()
    {
        _hash = OffsetBasis;
        _initialized = true;
    }

    /// <summary>向流式哈希器混入单个字节。</summary>
    /// <param name="value">字节值。</param>
    public void Add(byte value)
    {
        EnsureInitialized();
        _hash ^= value;
        _hash = unchecked(_hash * Prime);
    }

    /// <summary>向流式哈希器混入布尔值（<c>1</c> 或 <c>0</c>）。</summary>
    /// <param name="value">布尔值。</param>
    public void Add(bool value) => Add((byte)(value ? 1 : 0));

    /// <summary>向流式哈希器按小端字节序混入 32 位有符号整数。</summary>
    /// <param name="value">32 位有符号整数。</param>
    public void Add(int value) => Add(unchecked((uint)value));

    /// <summary>向流式哈希器按小端字节序混入 32 位无符号整数。</summary>
    /// <param name="value">32 位无符号整数。</param>
    public void Add(uint value)
    {
        EnsureInitialized();
        MixUInt32(value);
    }

    /// <summary>向流式哈希器按小端字节序混入 64 位有符号整数。</summary>
    /// <param name="value">64 位有符号整数。</param>
    public void Add(long value) => Add(unchecked((ulong)value));

    /// <summary>向流式哈希器按小端字节序混入 64 位无符号整数。</summary>
    /// <param name="value">64 位无符号整数。</param>
    public void Add(ulong value)
    {
        EnsureInitialized();
        MixUInt64(value);
    }

    /// <summary>
    ///     向流式哈希器混入单精度浮点数（自动将 <c>-0.0f</c> 规范化为 <c>+0.0f</c>，将全部 <c>NaN</c> 规范化为统一静默 NaN）。
    /// </summary>
    /// <param name="value">单精度浮点数。</param>
    public void Add(float value)
    {
        uint bits;
        if (float.IsNaN(value))
        {
            bits = CanonicalQuietNaN32;
        }
        else if (value == 0f)
        {
            bits = 0u;
        }
        else
        {
            bits = BitConverter.SingleToUInt32Bits(value);
        }

        Add(bits);
    }

    /// <summary>
    ///     向流式哈希器混入双精度浮点数（自动将 <c>-0.0</c> 规范化为 <c>+0.0</c>，将全部 <c>NaN</c> 规范化为统一静默 NaN）。
    /// </summary>
    /// <param name="value">双精度浮点数。</param>
    public void Add(double value)
    {
        ulong bits;
        if (double.IsNaN(value))
        {
            bits = CanonicalQuietNaN64;
        }
        else if (value == 0.0)
        {
            bits = 0UL;
        }
        else
        {
            bits = BitConverter.DoubleToUInt64Bits(value);
        }

        Add(bits);
    }

    /// <summary>
    ///     向流式哈希器混入 UTF-8 编码后的字符跨度（含长度前缀以防止相邻字段拼接碰撞，短文本零堆分配）。
    /// </summary>
    /// <param name="value">字符跨度。</param>
    public void Add(ReadOnlySpan<char> value)
    {
        Add(value.Length);
        if (value.IsEmpty)
        {
            return;
        }

        var maxBytes = Encoding.UTF8.GetMaxByteCount(value.Length);
        byte[]? rented = null;
        Span<byte> buffer = maxBytes <= 256
            ? stackalloc byte[256]
            : (rented = ArrayPool<byte>.Shared.Rent(maxBytes));
        try
        {
            var written = Encoding.UTF8.GetBytes(value, buffer);
            AddBytes(buffer[..written]);
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<byte>.Shared.Return(rented);
            }
        }
    }

    /// <summary>
    ///     向流式哈希器混入可空字符串（<see langword="null" /> 与空字符串分别编码以避免碰撞）。
    /// </summary>
    /// <param name="value">字符串值。</param>
    public void Add(string? value)
    {
        if (value is null)
        {
            Add(-1);
            return;
        }

        Add(value.AsSpan());
    }

    /// <summary>向流式哈希器混入原始字节切片。</summary>
    /// <param name="bytes">字节切片。</param>
    public void AddBytes(ReadOnlySpan<byte> bytes)
    {
        EnsureInitialized();
        var hash = _hash;
        for (var i = 0; i < bytes.Length; i++)
        {
            hash ^= bytes[i];
            hash = unchecked(hash * Prime);
        }

        _hash = hash;
    }

    private void EnsureInitialized()
    {
        if (!_initialized)
        {
            _hash = OffsetBasis;
            _initialized = true;
        }
    }

    private void MixUInt32(uint value)
    {
        var hash = _hash;
        hash ^= value & 0xFFu;
        hash = unchecked(hash * Prime);
        hash ^= (value >> 8) & 0xFFu;
        hash = unchecked(hash * Prime);
        hash ^= (value >> 16) & 0xFFu;
        hash = unchecked(hash * Prime);
        hash ^= (value >> 24) & 0xFFu;
        hash = unchecked(hash * Prime);
        _hash = hash;
    }

    private void MixUInt64(ulong value)
    {
        var hash = _hash;
        for (var shift = 0; shift < 64; shift += 8)
        {
            hash ^= (value >> shift) & 0xFFUL;
            hash = unchecked(hash * Prime);
        }

        _hash = hash;
    }
}
