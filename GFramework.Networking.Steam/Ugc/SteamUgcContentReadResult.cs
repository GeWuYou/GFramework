// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     封装从已安装 Steam Workshop / UGC 条目内容目录读取单个文件的结构化结果。
/// </summary>
/// <param name="Success">读取成功时为 <see langword="true" />；路径非法、未安装、缺失或发生 I/O 错误时为 <see langword="false" />。</param>
/// <param name="PublishedFileId">目标 64 位工坊条目唯一标识。</param>
/// <param name="RelativePath">规范化或请求的条目内相对路径。</param>
/// <param name="Content">读取成功的原始字节内容；失败时为 <see langword="null" />。</param>
/// <param name="FailureKind">失败时的结构化分类；成功时为 <see cref="SteamUgcFailureKind.None" />。</param>
/// <param name="ErrorMessage">可选诊断错误信息；成功时为 <see langword="null" />。</param>
public sealed record SteamUgcContentReadResult(
    bool Success,
    ulong PublishedFileId,
    string RelativePath,
    byte[]? Content,
    SteamUgcFailureKind FailureKind = SteamUgcFailureKind.None,
    string? ErrorMessage = null);
