// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Gameplay.Common;

/// <summary>
///     带输出上限防 DoS 守卫的紧凑游程编解码器（Run-Length Encoding），适用于地形栅格、状态位图等高重复离散序列的线协议与存档压缩。
/// </summary>
public static class RunLengthCodec
{
    /// <summary>
    ///     将字节序列编码为 <c>[count(1..255), value]</c> 游程对序列。
    /// </summary>
    /// <param name="source">待编码的原始字节切片。</param>
    /// <returns>游程编码后的字节数组。</returns>
    public static byte[] EncodeBytes(ReadOnlySpan<byte> source)
    {
        if (source.IsEmpty)
        {
            return [];
        }

        var output = new List<byte>(Math.Min(source.Length * 2, 1024));
        var index = 0;
        while (index < source.Length)
        {
            var value = source[index];
            var runLength = 1;
            while (index + runLength < source.Length &&
                   source[index + runLength] == value &&
                   runLength < byte.MaxValue)
            {
                runLength++;
            }

            output.Add((byte)runLength);
            output.Add(value);
            index += runLength;
        }

        return [.. output];
    }

    /// <summary>
    ///     尝试将 <c>[count(1..255), value]</c> 游程编码字节流解码至新数组，严格校验奇偶长度、零计数与最大输出上限。
    /// </summary>
    /// <param name="encoded">游程编码输入字节切片。</param>
    /// <param name="maxOutputLength">允许解码的最大输出字节数（防恶意膨胀攻击）。</param>
    /// <param name="decoded">解码成功时输出还原后的字节数组。</param>
    /// <param name="error">解码失败时输出简洁错误码。</param>
    /// <returns>解码成功返回 <see langword="true" />。</returns>
    public static bool TryDecodeBytes(
        ReadOnlySpan<byte> encoded,
        int maxOutputLength,
        out byte[] decoded,
        out string? error)
    {
        decoded = [];
        if (maxOutputLength < 0)
        {
            error = "invalid_max_length";
            return false;
        }

        if ((encoded.Length & 1) != 0)
        {
            error = "truncated_rle_pair";
            return false;
        }

        long totalLength = 0;
        for (var i = 0; i < encoded.Length; i += 2)
        {
            var count = encoded[i];
            if (count == 0)
            {
                error = "zero_rle_count";
                return false;
            }

            totalLength += count;
            if (totalLength > maxOutputLength)
            {
                error = "rle_output_exceeds_limit";
                return false;
            }
        }

        var result = new byte[totalLength];
        var offset = 0;
        for (var i = 0; i < encoded.Length; i += 2)
        {
            var count = encoded[i];
            var value = encoded[i + 1];
            result.AsSpan(offset, count).Fill(value);
            offset += count;
        }

        decoded = result;
        error = null;
        return true;
    }

    /// <summary>
    ///     将通用值序列编码为 <c>(Count, Value)</c> 游程对列表。
    /// </summary>
    /// <typeparam name="T">序列元素类型。</typeparam>
    /// <param name="source">待编码的源序列切片。</param>
    /// <param name="comparer">可选相等比较器；为空时使用默认比较器。</param>
    /// <returns>游程对列表。</returns>
    public static IReadOnlyList<(int Count, T Value)> EncodeRuns<T>(
        ReadOnlySpan<T> source,
        IEqualityComparer<T>? comparer = null)
    {
        var result = new List<(int Count, T Value)>();
        if (source.IsEmpty)
        {
            return result;
        }

        var eq = comparer ?? EqualityComparer<T>.Default;
        var current = source[0];
        var count = 1;
        for (var i = 1; i < source.Length; i++)
        {
            if (eq.Equals(source[i], current))
            {
                count++;
                continue;
            }

            result.Add((count, current));
            current = source[i];
            count = 1;
        }

        result.Add((count, current));
        return result;
    }

    /// <summary>
    ///     尝试将 <c>(Count, Value)</c> 游程对列表解码至新数组并校验上限。
    /// </summary>
    /// <typeparam name="T">序列元素类型。</typeparam>
    /// <param name="runs">游程对集合。</param>
    /// <param name="maxOutputLength">最大允许输出元素数量。</param>
    /// <param name="decoded">解码成功时输出数组。</param>
    /// <returns>解码成功返回 <see langword="true" />。</returns>
    public static bool TryDecodeRuns<T>(
        IReadOnlyList<(int Count, T Value)> runs,
        int maxOutputLength,
        out T[] decoded)
    {
        ArgumentNullException.ThrowIfNull(runs);
        decoded = [];
        if (maxOutputLength < 0)
        {
            return false;
        }

        long total = 0;
        for (var i = 0; i < runs.Count; i++)
        {
            var count = runs[i].Count;
            if (count <= 0)
            {
                return false;
            }

            total += count;
            if (total > maxOutputLength)
            {
                return false;
            }
        }

        var result = new T[total];
        var offset = 0;
        for (var i = 0; i < runs.Count; i++)
        {
            var (count, value) = runs[i];
            result.AsSpan(offset, count).Fill(value);
            offset += count;
        }

        decoded = result;
        return true;
    }
}
