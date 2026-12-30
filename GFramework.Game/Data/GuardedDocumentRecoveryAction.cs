// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Data;

/// <summary>
///     定义守卫文档加载遇到损坏、不兼容版本或读取失败时的恢复处置动作。
/// </summary>
public enum GuardedDocumentRecoveryAction
{
    /// <summary>保留原文件与当前观察结果，不覆盖也不删除磁盘内容。</summary>
    Preserve = 0,

    /// <summary>重新执行一次加载尝试（适用于瞬态文件锁或外部恢复后的重试）。</summary>
    Retry = 1,

    /// <summary>在确认恢复后，使用调用方提供的新默认值或重建对象覆写损坏/不兼容文档。</summary>
    OverwriteWithReplacement = 2,

    /// <summary>在确认恢复后删除损坏或不兼容主文档（配合 <c>PreserveCorruptSnapshot</c> 保留侧车）。</summary>
    DeleteCorrupt = 3,
}
