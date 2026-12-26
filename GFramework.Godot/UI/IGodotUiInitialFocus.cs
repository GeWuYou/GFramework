// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     可选的 Godot UI 初始焦点提供契约：允许弹窗或页面向 <see cref="GodotUiRoot" /> 声明首次聚焦或重新激活时应优先获得焦点的控件。
/// </summary>
public interface IGodotUiInitialFocus
{
    /// <summary>
    ///     获取该视图激活时应优先获得键盘/手柄焦点的控件；返回 <see langword="null" /> 或不可聚焦控件时回退至默认控件遍历顺序。
    /// </summary>
    /// <returns>首选初始焦点控件，或 <see langword="null" />。</returns>
    Control? GetInitialFocusControl();
}
