// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     封装单个 Steam Workshop / UGC 订阅、退订或下载操作的结构化结果。
/// </summary>
/// <param name="Success">操作成功完成时为 <see langword="true" />；否则为 <see langword="false" />。</param>
/// <param name="PublishedFileId">目标 64 位工坊条目唯一标识。</param>
/// <param name="FailureKind">失败时的结构化分类；成功时为 <see cref="SteamUgcFailureKind.None" />。</param>
/// <param name="ErrorMessage">可选诊断错误信息；成功时为 <see langword="null" />。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct SteamUgcOperationResult(
    bool Success,
    ulong PublishedFileId,
    SteamUgcFailureKind FailureKind = SteamUgcFailureKind.None,
    string? ErrorMessage = null)
{
    /// <summary>创建表示成功的工坊操作结果。</summary>
    /// <param name="publishedFileId">目标条目 ID。</param>
    /// <returns>成功结果值对象。</returns>
    public static SteamUgcOperationResult Succeeded(ulong publishedFileId) =>
        new(Success: true, publishedFileId, SteamUgcFailureKind.None, ErrorMessage: null);

    /// <summary>创建表示失败的工坊操作结果。</summary>
    /// <param name="publishedFileId">目标条目 ID。</param>
    /// <param name="failureKind">结构化失败分类。</param>
    /// <param name="errorMessage">可选诊断错误信息。</param>
    /// <returns>失败结果值对象。</returns>
    public static SteamUgcOperationResult Failed(
        ulong publishedFileId,
        SteamUgcFailureKind failureKind,
        string? errorMessage = null) =>
        new(Success: false, publishedFileId, failureKind, errorMessage);
}
