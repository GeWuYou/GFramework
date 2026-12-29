// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Data;

namespace GFramework.Game.Data;

/// <summary>
///     多槽位两阶段结算（先受保护提交主槽位，再按需清理指定临时或断点槽位）的结构化结果。
/// </summary>
/// <param name="PrimarySaveResult">第一阶段主槽位的受保护保存结果。</param>
/// <param name="CleanupResults">第二阶段各待清理槽位标识到删除结果的映射；未请求清理或第一阶段失败时为空映射。</param>
public sealed record GuardedSlotSettlementResult(
    DocumentSaveResult PrimarySaveResult,
    IReadOnlyDictionary<string, DocumentDeleteResult> CleanupResults)
{
    /// <summary>
    ///     获取第一阶段主槽位是否保存成功。
    /// </summary>
    public bool PrimarySaved => PrimarySaveResult.Status == DocumentSaveStatus.Saved;

    /// <summary>
    ///     获取主槽位保存与全部请求清理槽位是否均已完成。
    /// </summary>
    public bool FullySettled => PrimarySaved && CleanupResults.Values.All(static result => result.Succeeded);
}
