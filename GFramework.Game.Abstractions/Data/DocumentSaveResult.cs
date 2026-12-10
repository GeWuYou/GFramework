// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Data;

/// <summary>
///     表示单文件版本化文档保存的结果。
/// </summary>
/// <param name="Status">保存结果状态。</param>
/// <param name="Fingerprint">
///     保存成功时为新写入字节的 SHA-256 指纹；发生 <see cref="DocumentSaveStatus.Conflict" /> 且目标仍存在时为当前磁盘指纹。
/// </param>
/// <param name="Error">写入失败时的底层异常。</param>
public sealed record DocumentSaveResult(
    DocumentSaveStatus Status,
    string? Fingerprint = null,
    Exception? Error = null)
{
    /// <summary>
    ///     获取一个值，指示保存是否成功完成。
    /// </summary>
    public bool Succeeded => Status == DocumentSaveStatus.Saved;
}
