// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Buffers;
using System.Text;

namespace GFramework.Gameplay.Common;

/// <summary>
///     跨进程、跨平台的确定性种子派生与哈希混合工具（基于 FNV-1a 与 Murmur3/SplitMix64 终结混合）。
/// </summary>
/// <remarks>
///     与 <see cref="string.GetHashCode()" /> 不同，本工具输出在进程重启与不同架构间始终稳定，
///     适合地图生成、关卡变体、局内子系统种子隔离与回放复现。
/// </remarks>
public static class DeterministicSeed
{
    private const uint FnvOffsetBasis32 = 2166136261u;
    private const uint FnvPrime32 = 16777619u;
    private const ulong FnvOffsetBasis64 = 14695981039346656037UL;
    private const ulong FnvPrime64 = 1099511628211UL;

    /// <summary>
    ///     对任意 32 位整数执行 Murmur3 雪崩终结混合，改善相邻种子间的比特分布均匀性。
    /// </summary>
    /// <param name="value">输入 32 位无符号值。</param>
    /// <returns>混合后的 32 位无符号值。</returns>
    public static uint Mix32(uint value)
    {
        value ^= value >> 16;
        value *= 0x85EBCA6Bu;
        value ^= value >> 13;
        value *= 0xC2B2AE35u;
        value ^= value >> 16;
        return value;
    }

    /// <summary>
    ///     对任意 64 位整数执行 SplitMix64 雪崩终结混合。
    /// </summary>
    /// <param name="value">输入 64 位无符号值。</param>
    /// <returns>混合后的 64 位无符号值。</returns>
    public static ulong Mix64(ulong value)
    {
        value ^= value >> 30;
        value *= 0xBF58476D1CE4E5B9UL;
        value ^= value >> 27;
        value *= 0x94D049BB133111EBUL;
        value ^= value >> 31;
        return value;
    }

    /// <summary>
    ///     将 UTF-8 字符串确定性哈希为 32 位有符号种子。
    /// </summary>
    /// <param name="text">输入文本；为 <see langword="null" /> 时按空字符串处理。</param>
    /// <returns>跨进程稳定的 32 位种子。</returns>
    public static int FromString(string? text)
    {
        return FromString(text is null ? [] : text.AsSpan());
    }

    /// <summary>
    ///     将字符跨度按 UTF-8 编码确定性哈希为 32 位有符号种子（短文本零堆分配）。
    /// </summary>
    /// <param name="text">输入字符跨度。</param>
    /// <returns>跨进程稳定的 32 位种子。</returns>
    public static int FromString(ReadOnlySpan<char> text)
    {
        return unchecked((int)Mix32(HashUtf832(text)));
    }

    /// <summary>
    ///     将 UTF-8 字符串确定性哈希为 64 位无符号种子。
    /// </summary>
    /// <param name="text">输入文本；为 <see langword="null" /> 时按空字符串处理。</param>
    /// <returns>跨进程稳定的 64 位种子。</returns>
    public static ulong FromString64(string? text)
    {
        return FromString64(text is null ? [] : text.AsSpan());
    }

    /// <summary>
    ///     将字符跨度按 UTF-8 编码确定性哈希为 64 位无符号种子（短文本零堆分配）。
    /// </summary>
    /// <param name="text">输入字符跨度。</param>
    /// <returns>跨进程稳定的 64 位种子。</returns>
    public static ulong FromString64(ReadOnlySpan<char> text)
    {
        return Mix64(HashUtf864(text));
    }

    /// <summary>
    ///     将基础种子与一个或多个整数域参数确定性组合为新的 32 位派生种子。
    /// </summary>
    /// <param name="baseSeed">基础种子。</param>
    /// <param name="parts">有序派生参数（如层数、区域下标、子系统盐值）。</param>
    /// <returns>派生后的 32 位有符号种子。</returns>
    public static int Combine(int baseSeed, params int[] parts)
    {
        return Combine(baseSeed, parts is null ? ReadOnlySpan<int>.Empty : parts.AsSpan());
    }

    /// <summary>
    ///     将基础种子与只读整数跨度确定性组合为新的 32 位派生种子（零堆分配）。
    /// </summary>
    /// <param name="baseSeed">基础种子。</param>
    /// <param name="parts">有序派生参数跨度。</param>
    /// <returns>派生后的 32 位有符号种子。</returns>
    public static int Combine(int baseSeed, ReadOnlySpan<int> parts)
    {
        var hash = Mix32(unchecked((uint)baseSeed) ^ FnvOffsetBasis32);
        for (var i = 0; i < parts.Length; i++)
        {
            hash = Mix32(hash ^ (unchecked((uint)parts[i]) + 0x9E3779B9u + (hash << 6) + (hash >> 2)));
        }

        return unchecked((int)hash);
    }

    /// <summary>
    ///     将基础种子与字符串标签及可选整数参数确定性组合为新的 32 位派生种子。
    /// </summary>
    /// <param name="baseSeed">基础种子。</param>
    /// <param name="salt">语义盐值标签（例如子系统名称）。</param>
    /// <param name="parts">附加整数参数。</param>
    /// <returns>派生后的 32 位有符号种子。</returns>
    public static int Combine(int baseSeed, string? salt, params int[] parts)
    {
        return Combine(
            baseSeed,
            salt is null ? [] : salt.AsSpan(),
            parts is null ? [] : parts.AsSpan());
    }

    /// <summary>
    ///     将基础种子与字符跨度标签及只读整数跨度确定性组合为新的 32 位派生种子（短盐值零堆分配）。
    /// </summary>
    /// <param name="baseSeed">基础种子。</param>
    /// <param name="salt">语义盐值标签。</param>
    /// <param name="parts">附加整数参数跨度。</param>
    /// <returns>派生后的 32 位有符号种子。</returns>
    public static int Combine(int baseSeed, ReadOnlySpan<char> salt, ReadOnlySpan<int> parts)
    {
        var hash = Mix32(unchecked((uint)baseSeed) ^ HashUtf832(salt));
        for (var i = 0; i < parts.Length; i++)
        {
            hash = Mix32(hash ^ (unchecked((uint)parts[i]) + 0x9E3779B9u + (hash << 6) + (hash >> 2)));
        }

        return unchecked((int)hash);
    }

    /// <summary>
    ///     将 64 位基础种子与有序 64 位参数组合为新的 64 位派生种子。
    /// </summary>
    /// <param name="baseSeed">基础 64 位种子。</param>
    /// <param name="parts">有序派生参数。</param>
    /// <returns>派生后的 64 位种子。</returns>
    public static ulong Combine64(ulong baseSeed, params ulong[] parts)
    {
        return Combine64(baseSeed, parts is null ? ReadOnlySpan<ulong>.Empty : parts.AsSpan());
    }

    /// <summary>
    ///     将 64 位基础种子与只读 64 位跨度参数组合为新的 64 位派生种子（零堆分配）。
    /// </summary>
    /// <param name="baseSeed">基础 64 位种子。</param>
    /// <param name="parts">有序派生参数跨度。</param>
    /// <returns>派生后的 64 位种子。</returns>
    public static ulong Combine64(ulong baseSeed, ReadOnlySpan<ulong> parts)
    {
        var hash = Mix64(baseSeed ^ FnvOffsetBasis64);
        for (var i = 0; i < parts.Length; i++)
        {
            hash = Mix64(hash ^ (parts[i] + 0x9E3779B97F4A7C15UL + (hash << 6) + (hash >> 2)));
        }

        return hash;
    }

    private static uint HashUtf832(ReadOnlySpan<char> text)
    {
        var hash = FnvOffsetBasis32;
        if (text.IsEmpty)
        {
            return hash;
        }

        var maxBytes = Encoding.UTF8.GetMaxByteCount(text.Length);
        byte[]? rented = null;
        Span<byte> buffer = maxBytes <= 256
            ? stackalloc byte[256]
            : (rented = ArrayPool<byte>.Shared.Rent(maxBytes));
        try
        {
            var written = Encoding.UTF8.GetBytes(text, buffer);
            for (var i = 0; i < written; i++)
            {
                hash ^= buffer[i];
                hash *= FnvPrime32;
            }

            return hash;
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<byte>.Shared.Return(rented);
            }
        }
    }

    private static ulong HashUtf864(ReadOnlySpan<char> text)
    {
        var hash = FnvOffsetBasis64;
        if (text.IsEmpty)
        {
            return hash;
        }

        var maxBytes = Encoding.UTF8.GetMaxByteCount(text.Length);
        byte[]? rented = null;
        Span<byte> buffer = maxBytes <= 256
            ? stackalloc byte[256]
            : (rented = ArrayPool<byte>.Shared.Rent(maxBytes));
        try
        {
            var written = Encoding.UTF8.GetBytes(text, buffer);
            for (var i = 0; i < written; i++)
            {
                hash ^= buffer[i];
                hash *= FnvPrime64;
            }

            return hash;
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<byte>.Shared.Return(rented);
            }
        }
    }
}
