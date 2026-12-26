// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     表示三态确认对话框（如“保存 / 放弃 / 取消”）的玩家选择结果。
/// </summary>
public enum ConfirmDialogChoice
{
    /// <summary>取消或通过 Escape 关闭对话框。</summary>
    Cancelled = 0,

    /// <summary>点击主确认按钮。</summary>
    Confirmed = 1,

    /// <summary>点击次级第三按钮（如“不保存直接退出”）。</summary>
    Secondary = 2,
}
