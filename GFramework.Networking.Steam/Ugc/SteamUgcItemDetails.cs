// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     封装单个 Steam Workshop / UGC 条目的不可变元数据与本地状态详情。
/// </summary>
/// <param name="PublishedFileId">64 位工坊条目唯一标识。</param>
/// <param name="Title">条目标题。</param>
/// <param name="Description">条目描述正文。</param>
/// <param name="OwnerSteamId">条目作者的 64 位 SteamID。</param>
/// <param name="Tags">条目关联的标签只读列表。</param>
/// <param name="CreatedAtUtc">条目创建 UTC 时间；未知时为 <see langword="null" />。</param>
/// <param name="UpdatedAtUtc">条目最后更新 UTC 时间；未知时为 <see langword="null" />。</param>
/// <param name="TotalFileSizeBytes">条目内容总字节大小。</param>
/// <param name="State">条目当前的按位状态标志。</param>
/// <param name="InstallDirectory">条目本地安装目录绝对路径；未安装时为 <see langword="null" />。</param>
public sealed record SteamUgcItemDetails(
    ulong PublishedFileId,
    string Title,
    string Description,
    ulong OwnerSteamId,
    IReadOnlyList<string> Tags,
    DateTimeOffset? CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    ulong TotalFileSizeBytes,
    SteamUgcItemState State,
    string? InstallDirectory = null);
