// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Input;

/// <summary>
///     Godot 键盘按键键帽标签格式化与常用保留/修饰键分类辅助工具。
/// </summary>
public static class GodotKeyFormatting
{
    /// <summary>
    ///     判断指定键码是否为纯修饰键或锁定键（通常不允许单独作为动作主键）。
    /// </summary>
    /// <param name="key">Godot 逻辑键码。</param>
    /// <returns>是修饰键或锁定键时返回 <see langword="true" />。</returns>
    public static bool IsModifierKey(Key key) => key is
        Key.Shift or Key.Ctrl or Key.Alt or Key.Meta or
        Key.Capslock or Key.Numlock or Key.Scrolllock;

    /// <summary>
    ///     判断指定键码是否为常见的系统保留键（如未定义、Escape、Meta、锁键、Print/Pause/Menu）。
    /// </summary>
    /// <param name="key">Godot 逻辑键码。</param>
    /// <returns>属于标准系统保留键时返回 <see langword="true" />。</returns>
    public static bool IsStandardSystemKey(Key key) => key is
        Key.None or Key.Unknown or Key.Escape or Key.Meta or
        Key.Capslock or Key.Numlock or Key.Scrolllock or
        Key.Print or Key.Pause or Key.Sysreq or Key.Menu;

    /// <summary>
    ///     将 Godot 逻辑键码格式化为清晰紧凑的键帽展示文本。
    /// </summary>
    /// <param name="key">Godot 逻辑键码。</param>
    /// <param name="unboundText">键码为 <see cref="Key.None" /> 时返回的占位文本，默认空字符串。</param>
    /// <returns>适合展示在设置列表或局内快捷键提示中的键帽标签。</returns>
    public static string FormatKey(Key key, string unboundText = "")
    {
        return FormatKey(key, unboundText, static k => OS.GetKeycodeString(k));
    }

    /// <summary>
    ///     使用可替换的键名解析委托格式化逻辑键码（供无原生宿主环境的单元测试复用）。
    /// </summary>
    /// <param name="key">Godot 逻辑键码。</param>
    /// <param name="unboundText">未绑定占位文本。</param>
    /// <param name="nativeNameResolver">原生键名解析委托。</param>
    /// <returns>格式化后的键帽标签。</returns>
    internal static string FormatKey(Key key, string unboundText, Func<Key, string> nativeNameResolver)
    {
        if (key == Key.None)
        {
            return unboundText;
        }

        var special = key switch
        {
            Key.Escape => "Esc",
            Key.Space => "Space",
            Key.Tab => "Tab",
            Key.Enter or Key.KpEnter => "Enter",
            Key.Backspace => "Backspace",
            Key.Up => "↑",
            Key.Down => "↓",
            Key.Left => "←",
            Key.Right => "→",
            Key.Shift => "Shift",
            Key.Ctrl => "Ctrl",
            Key.Alt => "Alt",
            Key.Bracketleft => "[",
            Key.Bracketright => "]",
            Key.Minus => "-",
            Key.Equal => "=",
            Key.Comma => ",",
            Key.Period => ".",
            Key.Slash => "/",
            Key.Backslash => "\\",
            Key.Quoteleft => "`",
            _ => null,
        };

        if (special is not null)
        {
            return special;
        }

        if (key is >= Key.A and <= Key.Z)
        {
            return ((char)key).ToString();
        }

        if (key is >= Key.Key0 and <= Key.Key9)
        {
            return ((char)key).ToString();
        }

        if (key is >= Key.F1 and <= Key.F12)
        {
            return key.ToString();
        }

        var resolved = nativeNameResolver(key);
        return !string.IsNullOrEmpty(resolved) ? resolved : key.ToString();
    }
}
