// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace GFramework.Core.Abstractions.Storage;

/// <summary>
///     持有序列化文件的不可变字节副本及其 SHA-256 指纹，包括当前业务 DTO 未知的原始字段与编码前缀。
/// </summary>
/// <remarks>
///     用于无损备份、乐观锁指纹比对与跨版本文档恢复，避免经由当前 DTO 重序列化导致历史字段丢失。
/// </remarks>
public sealed class StorageSnapshot
{
    private readonly byte[] _bytes;

    /// <summary>
    ///     复制原始字节数组以建立独立所有权，防止调用方后续修改影响已批准的快照内容与指纹。
    /// </summary>
    /// <param name="bytes">完整的原始文件字节数组。</param>
    /// <exception cref="ArgumentNullException"><paramref name="bytes" /> 为 <see langword="null" /> 时抛出。</exception>
    public StorageSnapshot(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        _bytes = (byte[])bytes.Clone();
        Fingerprint = Convert.ToHexString(SHA256.HashData(_bytes));
    }

    /// <summary>
    ///     复制只读字节跨度以建立不可变快照副本及其 SHA-256 指纹。
    /// </summary>
    /// <param name="bytes">完整的原始文件字节内容。</param>
    public StorageSnapshot(ReadOnlySpan<byte> bytes)
    {
        _bytes = bytes.ToArray();
        Fingerprint = Convert.ToHexString(SHA256.HashData(_bytes));
    }

    /// <summary>获取原始文件字节的大写十六进制 SHA-256 指纹。</summary>
    public string Fingerprint
    {
        get;
    }

    /// <summary>获取快照包含的原始字节长度。</summary>
    public int Length => _bytes.Length;

    /// <summary>返回原始字节的只读跨度视图（零拷贝且保持不可变性）。</summary>
    /// <returns>指向内部不可变字节缓冲区的只读跨度。</returns>
    public ReadOnlySpan<byte> AsSpan() => _bytes;

    /// <summary>返回一份独立的原始字节数组副本，可用于原子原始文件写入。</summary>
    /// <returns>具有独立所有权的原始字节副本。</returns>
    public byte[] ToArray() => (byte[])_bytes.Clone();

    /// <summary>按与常规文件存储一致的 BOM 检测规则将快照字节解码为文本，不修改原始备份字节。</summary>
    /// <returns>解码后的序列化文本。</returns>
    public string ReadText()
    {
        using var stream = new MemoryStream(_bytes, writable: false);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }
}
