// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Input;

/// <summary>
///     IME 输入法组合态与快捷键安全过滤辅助工具：防止中文/日文/韩文等输入法选词或焦点处于文本输入控件时误触发局内单键快捷键。
/// </summary>
public static class GodotImeKeyHelper
{
    /// <summary>
    ///     判断当前按键事件是否应被全局快捷键处理器忽略（如处于 IME 组合态、按键重复或焦点位于文本输入控件且未按功能修饰键）。
    /// </summary>
    /// <param name="key">逻辑键码。</param>
    /// <param name="isEcho">是否为长按重复事件。</param>
    /// <param name="hasCtrlOrAltOrMeta">是否按下 Ctrl/Alt/Meta 功能修饰键。</param>
    /// <param name="isTextInputFocused">当前 GUI 焦点是否位于 <see cref="LineEdit" />、<see cref="TextEdit" /> 或 <see cref="CodeEdit" />。</param>
    /// <param name="isImeComposing">当前是否处于输入法组合态（例如 <c>DisplayServer.ImeGetText()</c> 非空）。</param>
    /// <returns>应忽略快捷键触发时返回 <see langword="true" />。</returns>
    public static bool ShouldIgnoreShortcut(
        Key key,
        bool isEcho,
        bool hasCtrlOrAltOrMeta,
        bool isTextInputFocused,
        bool isImeComposing)
    {
        if (isEcho || key is Key.None or Key.Unknown)
        {
            return true;
        }

        if (isImeComposing)
        {
            return true;
        }

        if (!isTextInputFocused)
        {
            return false;
        }

        // 焦点位于文本编辑框时，允许 Escape 与 F1-F24 等功能键按需穿透，但屏蔽普通字符键与无修饰热键。
        if (key is Key.Escape or (>= Key.F1 and <= Key.F24))
        {
            return false;
        }

        return !hasCtrlOrAltOrMeta;
    }

    /// <summary>判断给定 Unicode 码点是否为可见可打印字符（排除控制字符）。</summary>
    /// <param name="unicode">Unicode 码点。</param>
    /// <returns>属于可打印字符返回 <see langword="true" />。</returns>
    public static bool IsPrintableUnicode(long unicode) =>
        unicode >= 0x20 && unicode != 0x7F && unicode <= 0x10FFFF && !char.IsControl((char)(unicode <= 0xFFFF ? unicode : 'A'));

    /// <summary>检查当前视口焦点是否位于文本编辑控件或系统 IME 正在组合输入。</summary>
    /// <param name="viewport">当前视口。</param>
    /// <returns>若文本控件持有焦点或 IME 正在组合输入则返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Queries live Godot Viewport and DisplayServer IME APIs.")]
    public static bool IsTextInputOrImeActive(Viewport? viewport)
    {
        if (viewport is not null && viewport.GuiGetFocusOwner() is LineEdit or TextEdit or CodeEdit)
        {
            return true;
        }

        return !string.IsNullOrEmpty(DisplayServer.ImeGetText());
    }
}
