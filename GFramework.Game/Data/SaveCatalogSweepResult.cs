// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Data;

/// <summary>
///     表示多槽位存档目录执行孤立载荷清理（Orphan Payload Sweep）后的统计结果。
/// </summary>
/// <param name="ScannedCount">在目标目录中扫描到的文件总数。</param>
/// <param name="SweptKeys">已成功清理的孤立载荷存储键列表。</param>
/// <param name="FailedKeys">因 I/O 或权限异常未能清理的孤立载荷存储键列表。</param>
public sealed record SaveCatalogSweepResult(
    int ScannedCount,
    IReadOnlyList<string> SweptKeys,
    IReadOnlyList<string> FailedKeys)
{
    /// <summary>
    ///     获取本次成功清理的孤立载荷文件数量。
    /// </summary>
    public int SweptCount => SweptKeys.Count;
}
