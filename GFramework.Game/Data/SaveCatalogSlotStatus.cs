// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Data;

/// <summary>
///     多槽位存档目录中单个槽位载荷的健康与加载状态。
/// </summary>
public enum SaveCatalogSlotStatus
{
    /// <summary>槽位载荷有效且解析成功。</summary>
    Valid = 0,

    /// <summary>槽位在目录中不存在或底层载荷文件缺失。</summary>
    Missing = 1,

    /// <summary>槽位载荷版本不兼容或已过期。</summary>
    IncompatibleVersion = 2,

    /// <summary>槽位载荷损坏或读取失败。</summary>
    Corrupt = 3,
}
