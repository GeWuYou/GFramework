// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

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
    ///     将键码与修饰键掩码组合格式化为快捷键展示文本（如 <c>"Ctrl+Shift+S"</c>）。
    /// </summary>
    /// <param name="key">主逻辑键码。</param>
    /// <param name="modifiers">修饰键掩码。</param>
    /// <param name="unboundText">未绑定占位文本。</param>
    /// <returns>格式化后的组合键标签。</returns>
    public static string FormatKeyCombo(Key key, KeyModifierMask modifiers, string unboundText = "")
    {
        return FormatKeyCombo(key, modifiers, unboundText, static k => OS.GetKeycodeString(k));
    }

    /// <summary>使用可替换原生键名解析器格式化组合键标签（便于无原生宿主单元测试）。</summary>
    /// <param name="key">主逻辑键码。</param>
    /// <param name="modifiers">修饰键掩码。</param>
    /// <param name="unboundText">未绑定占位文本。</param>
    /// <param name="nativeNameResolver">原生键名解析委托。</param>
    /// <returns>格式化后的组合键标签。</returns>
    internal static string FormatKeyCombo(
        Key key,
        KeyModifierMask modifiers,
        string unboundText,
        Func<Key, string> nativeNameResolver)
    {
        var baseLabel = FormatKey(key, unboundText, nativeNameResolver);
        if (key == Key.None || modifiers == (KeyModifierMask)0)
        {
            return baseLabel;
        }

        var parts = new List<string>(5);
        if (modifiers.HasFlag(KeyModifierMask.MaskCtrl))
        {
            parts.Add("Ctrl");
        }

        if (modifiers.HasFlag(KeyModifierMask.MaskAlt))
        {
            parts.Add("Alt");
        }

        if (modifiers.HasFlag(KeyModifierMask.MaskShift))
        {
            parts.Add("Shift");
        }

        if (modifiers.HasFlag(KeyModifierMask.MaskMeta))
        {
            parts.Add("Meta");
        }

        parts.Add(baseLabel);
        return string.Join('+', parts);
    }

    /// <summary>将 Godot 鼠标按键枚举格式化为紧凑提示标签（如 <c>LMB</c>、<c>RMB</c>、<c>MMB</c>）。</summary>
    /// <param name="button">Godot 鼠标按键枚举。</param>
    /// <param name="unboundText">未知或无按键时的占位文本。</param>
    /// <returns>鼠标按键标签。</returns>
    public static string FormatMouseButton(MouseButton button, string unboundText = "") => button switch
    {
        MouseButton.None => unboundText,
        MouseButton.Left => "LMB",
        MouseButton.Right => "RMB",
        MouseButton.Middle => "MMB",
        MouseButton.WheelUp => "Wheel Up",
        MouseButton.WheelDown => "Wheel Down",
        MouseButton.WheelLeft => "Wheel Left",
        MouseButton.WheelRight => "Wheel Right",
        MouseButton.Xbutton1 => "MB4",
        MouseButton.Xbutton2 => "MB5",
        _ => button.ToString(),
    };

    /// <summary>将 Godot 鼠标按键枚举格式化为超紧凑键帽标签（如 <c>LMB</c>、<c>MW↑</c>、<c>MB4</c>），适合窄徽章或 HUD 提示条。</summary>
    /// <param name="button">Godot 鼠标按键枚举。</param>
    /// <param name="unboundText">未知或无按键时的占位文本。</param>
    /// <returns>紧凑鼠标按键标签。</returns>
    public static string FormatMouseButtonCompact(MouseButton button, string unboundText = "") => button switch
    {
        MouseButton.None => unboundText,
        MouseButton.Left => "LMB",
        MouseButton.Right => "RMB",
        MouseButton.Middle => "MMB",
        MouseButton.WheelUp => "MW↑",
        MouseButton.WheelDown => "MW↓",
        MouseButton.WheelLeft => "MW←",
        MouseButton.WheelRight => "MW→",
        MouseButton.Xbutton1 => "MB4",
        MouseButton.Xbutton2 => "MB5",
        _ => button.ToString(),
    };

    /// <summary>将 Godot 逻辑键码格式化为超紧凑键帽标签（如 <c>SPC</c>、<c>ESC</c>、<c>BKSP</c>、<c>ENT</c>），适合固定宽度的图标键帽。</summary>
    /// <param name="key">Godot 逻辑键码。</param>
    /// <param name="unboundText">无按键时的占位文本。</param>
    /// <returns>紧凑键帽标签。</returns>
    public static string FormatKeyCompact(Key key, string unboundText = "") =>
        FormatKeyCompact(key, unboundText, static k => OS.GetKeycodeString(k));

    /// <summary>使用可替换键名解析器将逻辑键码格式化为超紧凑键帽标签（便于无原生宿主单元测试）。</summary>
    /// <param name="key">Godot 逻辑键码。</param>
    /// <param name="unboundText">未绑定占位文本。</param>
    /// <param name="nativeNameResolver">原生键名解析委托。</param>
    /// <returns>紧凑键帽标签。</returns>
    internal static string FormatKeyCompact(Key key, string unboundText, Func<Key, string> nativeNameResolver)
    {
        if (key == Key.None)
        {
            return unboundText;
        }

        return key switch
        {
            Key.Escape => "ESC",
            Key.Space => "SPC",
            Key.Tab => "TAB",
            Key.Enter or Key.KpEnter => "ENT",
            Key.Backspace => "BKSP",
            Key.Delete => "DEL",
            Key.Insert => "INS",
            Key.Home => "HOME",
            Key.End => "END",
            Key.Pageup => "PGUP",
            Key.Pagedown => "PGDN",
            Key.Shift => "SHF",
            Key.Ctrl => "CTRL",
            Key.Alt => "ALT",
            Key.Meta => "META",
            >= Key.Kp0 and <= Key.Kp9 => string.Create(CultureInfo.InvariantCulture, $"N{(int)(key - Key.Kp0)}"),
            _ => FormatKey(key, unboundText, nativeNameResolver),
        };
    }

    /// <summary>将主逻辑键码与修饰键组合格式化为紧凑快捷键标签（如 <c>"C+S+K"</c> 或 <c>"CTRL+SPC"</c>）。</summary>
    /// <param name="key">主逻辑键码。</param>
    /// <param name="modifiers">修饰键掩码。</param>
    /// <param name="unboundText">未绑定占位文本。</param>
    /// <returns>紧凑组合键标签。</returns>
    public static string FormatKeyComboCompact(Key key, KeyModifierMask modifiers, string unboundText = "") =>
        FormatKeyComboCompact(key, modifiers, unboundText, static k => OS.GetKeycodeString(k));

    /// <summary>使用可替换键名解析器格式化紧凑组合键标签（便于无原生宿主单元测试）。</summary>
    /// <param name="key">主逻辑键码。</param>
    /// <param name="modifiers">修饰键掩码。</param>
    /// <param name="unboundText">未绑定占位文本。</param>
    /// <param name="nativeNameResolver">原生键名解析委托。</param>
    /// <returns>紧凑组合键标签。</returns>
    internal static string FormatKeyComboCompact(
        Key key,
        KeyModifierMask modifiers,
        string unboundText,
        Func<Key, string> nativeNameResolver)
    {
        var baseLabel = FormatKeyCompact(key, unboundText, nativeNameResolver);
        if (key == Key.None || modifiers == (KeyModifierMask)0)
        {
            return baseLabel;
        }

        var parts = new List<string>(5);
        if (modifiers.HasFlag(KeyModifierMask.MaskCtrl))
        {
            parts.Add("CTRL");
        }

        if (modifiers.HasFlag(KeyModifierMask.MaskAlt))
        {
            parts.Add("ALT");
        }

        if (modifiers.HasFlag(KeyModifierMask.MaskShift))
        {
            parts.Add("SHF");
        }

        if (modifiers.HasFlag(KeyModifierMask.MaskMeta))
        {
            parts.Add("META");
        }

        parts.Add(baseLabel);
        return string.Join('+', parts);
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

        var special = TryFormatSpecialKey(key);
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

        if (key is >= Key.F1 and <= Key.F24)
        {
            return key.ToString();
        }

        var resolved = nativeNameResolver(key);
        return !string.IsNullOrEmpty(resolved) ? resolved : key.ToString();
    }

    private static string? TryFormatSpecialKey(Key key) => key switch
    {
        Key.Escape => "Esc",
        Key.Space => "Space",
        Key.Tab => "Tab",
        Key.Enter or Key.KpEnter => "Enter",
        Key.Backspace => "Backspace",
        Key.Delete => "Del",
        Key.Insert => "Ins",
        Key.Home => "Home",
        Key.End => "End",
        Key.Pageup => "PgUp",
        Key.Pagedown => "PgDn",
        Key.Up => "↑",
        Key.Down => "↓",
        Key.Left => "←",
        Key.Right => "→",
        Key.Shift => "Shift",
        Key.Ctrl => "Ctrl",
        Key.Alt => "Alt",
        Key.Bracketleft => "[",
        Key.Bracketright => "]",
        Key.Semicolon => ";",
        Key.Apostrophe => "'",
        Key.Minus => "-",
        Key.Equal => "=",
        Key.Comma => ",",
        Key.Period => ".",
        Key.Slash => "/",
        Key.Backslash => "\\",
        Key.Quoteleft => "`",
        >= Key.Kp0 and <= Key.Kp9 => string.Create(CultureInfo.InvariantCulture, $"Num {(int)(key - Key.Kp0)}"),
        _ => null,
    };
}
