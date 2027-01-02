// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     封装单个 Steam Workshop / UGC 条目的本地安装目录、磁盘占用与时间戳快照。
/// </summary>
/// <param name="PublishedFileId">64 位工坊条目唯一标识。</param>
/// <param name="IsInstalled">条目内容是否已完整安装到本地目录。</param>
/// <param name="InstallDirectory">条目内容根目录的本地绝对路径；未安装时为空字符串。</param>
/// <param name="SizeOnDiskBytes">条目在本地磁盘上占用的字节数。</param>
/// <param name="UpdatedAtUtc">条目最后安装或更新的 UTC 时间戳；未知时为 <see langword="null" />。</param>
/// <param name="State">条目当前的按位状态标志。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct SteamUgcItemInstallInfo(
    ulong PublishedFileId,
    bool IsInstalled,
    string InstallDirectory,
    ulong SizeOnDiskBytes,
    DateTimeOffset? UpdatedAtUtc,
    SteamUgcItemState State);
