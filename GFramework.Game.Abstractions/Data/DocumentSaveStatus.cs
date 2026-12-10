// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Data;

/// <summary>
///     表示单文件版本化文档保存操作的结果状态。
/// </summary>
public enum DocumentSaveStatus
{
    /// <summary>
    ///     文档已原子写入成功。
    /// </summary>
    Saved,

    /// <summary>
    ///     乐观锁指纹校验失败：目标文件在确认期间被外部修改或删除，未执行覆盖。
    /// </summary>
    Conflict,

    /// <summary>
    ///     底层存储发生 I/O 或权限错误导致写入失败。
    /// </summary>
    WriteFailed,
}
