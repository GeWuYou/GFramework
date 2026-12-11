// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Data;

/// <summary>
///     表示单文件版本化文档的加载状态。
/// </summary>
public enum DocumentLoadStatus
{
    /// <summary>
    ///     目标文件或父目录不存在，可直接创建新文档。
    /// </summary>
    Missing,

    /// <summary>
    ///     文件读取与反序列化成功，且版本有效。
    /// </summary>
    Valid,

    /// <summary>
    ///     文件已成功读取，但声明的模式版本与当前运行期不兼容，需保留原文件等待恢复或确认重建。
    /// </summary>
    IncompatibleVersion,

    /// <summary>
    ///     文件已成功读取，但内容为空、语法损坏或违反业务结构约束，需保留原文件等待恢复或确认重建。
    /// </summary>
    Corrupt,

    /// <summary>
    ///     由于底层 I/O 或权限错误未能读取文件字节。
    /// </summary>
    ReadFailed,
}
