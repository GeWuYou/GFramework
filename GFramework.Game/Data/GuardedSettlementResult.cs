// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     双阶段结算（先提交主档案，再按需清理局内断点）的结构化结果。
/// </summary>
/// <param name="ProfileSaveResult">第一阶段主档案的受保护保存结果。</param>
/// <param name="CheckpointDeleteResult">第二阶段局内断点的清理结果；未请求清理或第一阶段失败时为 <see langword="null" />。</param>
public sealed record GuardedSettlementResult(
    DocumentSaveResult ProfileSaveResult,
    DocumentDeleteResult? CheckpointDeleteResult = null)
{
    /// <summary>
    ///     获取主档案保存是否成功。
    /// </summary>
    public bool ProfileSaved => ProfileSaveResult.Status == DocumentSaveStatus.Saved;

    /// <summary>
    ///     获取全部请求阶段（含可选断点清理）是否均已完成。
    /// </summary>
    public bool FullySettled => ProfileSaved && (CheckpointDeleteResult is null || CheckpointDeleteResult.Succeeded);
}
