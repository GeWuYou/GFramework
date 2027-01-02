// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Networking.Steam.Ugc;

/// <summary>
///     表示 Steam Workshop / UGC 条目的按位状态标志，镜像原生 <c>EItemState</c> 语义且不向调用方暴露原生类型。
/// </summary>
[Flags]
public enum SteamUgcItemState
{
    /// <summary>条目未订阅、未安装且无进行中的下载。</summary>
    None = 0,

    /// <summary>当前用户已订阅该工坊条目。</summary>
    Subscribed = 1 << 0,

    /// <summary>条目为旧版 Steam Cloud / Legacy Workshop 格式。</summary>
    LegacyItem = 1 << 1,

    /// <summary>条目内容已安装到本地磁盘。</summary>
    Installed = 1 << 2,

    /// <summary>已安装内容存在可用更新。</summary>
    NeedsUpdate = 1 << 3,

    /// <summary>条目内容当前正在下载。</summary>
    Downloading = 1 << 4,

    /// <summary>条目已排队等待下载。</summary>
    DownloadPending = 1 << 5,

    /// <summary>条目已在本地被用户禁用。</summary>
    DisabledLocally = 1 << 6,
}
