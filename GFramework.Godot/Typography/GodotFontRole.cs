// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Typography;

/// <summary>
///     内置默认语义字号角色枚举，供未定义自定义角色枚举的宿主直接配合 <see cref="GodotTextScaleCoordinator" /> 使用。
/// </summary>
public enum GodotFontRole
{
    /// <summary>辅助说明或脚注小字。</summary>
    Caption = 0,

    /// <summary>标准正文与按钮文本。</summary>
    Body = 1,

    /// <summary>次级标题或分区标题。</summary>
    Subtitle = 2,

    /// <summary>主标题或弹窗标题。</summary>
    Title = 3,

    /// <summary>横幅与主视觉展示大字。</summary>
    Display = 4,

    /// <summary>HUD 数值与等宽计数显示。</summary>
    NumericHud = 5,

    /// <summary>确认弹窗与系统窗口标题栏（<c>Window.title_font</c> / <c>title_font_size</c>）。</summary>
    ConfirmDialogTitle = 6,
}
