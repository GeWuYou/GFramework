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

    /// <summary>
    ///     按 <c>Keycode -> PhysicalKeycode -> KeyLabel</c> 优先级解析有效键码，解决 IME 开启或非拉丁键盘布局下逻辑键码为 <see cref="Key.None" /> 导致快捷键失灵的问题。
    /// </summary>
    /// <param name="keycode">逻辑键码。</param>
    /// <param name="physicalKeycode">物理键码。</param>
    /// <param name="keyLabel">键盘布局标签键码。</param>
    /// <returns>解析得到的有效键码；全部未定义时返回 <see cref="Key.None" />。</returns>
    public static Key ResolveEffectiveKey(Key keycode, Key physicalKeycode, Key keyLabel = Key.None)
    {
        if (keycode is not (Key.None or Key.Unknown))
        {
            return keycode;
        }

        if (physicalKeycode is not (Key.None or Key.Unknown))
        {
            return physicalKeycode;
        }

        if (keyLabel is not (Key.None or Key.Unknown))
        {
            return keyLabel;
        }

        return Key.None;
    }

    /// <summary>
    ///     从原生 <see cref="InputEventKey" /> 解析有效键码（兼容 IME 与非拉丁键盘布局）。
    /// </summary>
    /// <param name="keyEvent">按键事件。</param>
    /// <returns>解析得到的有效键码。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="keyEvent" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Reads live Godot InputEventKey native properties.")]
    public static Key ResolveEffectiveKey(InputEventKey keyEvent)
    {
        ArgumentNullException.ThrowIfNull(keyEvent);
        return ResolveEffectiveKey(keyEvent.Keycode, keyEvent.PhysicalKeycode, keyEvent.KeyLabel);
    }

    /// <summary>
    ///     判断给定逻辑键码、物理键码或布局标签键码中是否存在与 <paramref name="expected" /> 匹配的键。
    /// </summary>
    /// <param name="keycode">逻辑键码。</param>
    /// <param name="physicalKeycode">物理键码。</param>
    /// <param name="expected">期望匹配的键码。</param>
    /// <param name="keyLabel">可选键盘布局标签键码。</param>
    /// <returns>任一有效键码匹配期望键时返回 <see langword="true" />。</returns>
    public static bool MatchesKey(Key keycode, Key physicalKeycode, Key expected, Key keyLabel = Key.None)
    {
        if (expected is Key.None or Key.Unknown)
        {
            return false;
        }

        return keycode == expected || physicalKeycode == expected || keyLabel == expected;
    }

    /// <summary>
    ///     判断原生 <see cref="InputEventKey" /> 是否匹配目标键码（同时兼容逻辑键码、物理键码与布局标签）。
    /// </summary>
    /// <param name="keyEvent">按键事件。</param>
    /// <param name="expected">期望匹配的键码。</param>
    /// <returns>匹配时返回 <see langword="true" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="keyEvent" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Reads live Godot InputEventKey native properties.")]
    public static bool MatchesKey(InputEventKey keyEvent, Key expected)
    {
        ArgumentNullException.ThrowIfNull(keyEvent);
        return MatchesKey(keyEvent.Keycode, keyEvent.PhysicalKeycode, expected, keyEvent.KeyLabel);
    }

    /// <summary>
    ///     尝试从主键区顶部数字行键码（<see cref="Key.Key0" />..<see cref="Key.Key9" />）或对应 ASCII 数字码点解析数字 <c>0..9</c>，
    ///     兼容 IME 激活导致逻辑键码退化而物理键码仍有效的情形。
    /// </summary>
    /// <param name="keycode">逻辑键码。</param>
    /// <param name="physicalKeycode">物理键码。</param>
    /// <param name="digit">解析成功时输出 <c>0..9</c>；否则输出 <c>-1</c>。</param>
    /// <param name="unicode">可选事件 Unicode 码点。</param>
    /// <param name="keyLabel">可选布局标签键码。</param>
    /// <returns>成功解析为顶部数字行按键时返回 <see langword="true" />。</returns>
    public static bool TryGetDigitRowNumber(
        Key keycode,
        Key physicalKeycode,
        out int digit,
        long unicode = 0,
        Key keyLabel = Key.None)
    {
        if (TryMapDigitKey(keycode, out digit) ||
            TryMapDigitKey(physicalKeycode, out digit) ||
            TryMapDigitKey(keyLabel, out digit))
        {
            return true;
        }

        if (unicode is >= '0' and <= '9')
        {
            digit = (int)(unicode - '0');
            return true;
        }

        digit = -1;
        return false;
    }

    /// <summary>
    ///     尝试从原生 <see cref="InputEventKey" /> 解析主键区顶部数字行数字（<c>0..9</c>）。
    /// </summary>
    /// <param name="keyEvent">按键事件。</param>
    /// <param name="digit">解析成功时输出 <c>0..9</c>；否则输出 <c>-1</c>。</param>
    /// <returns>属于顶部数字行按键时返回 <see langword="true" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="keyEvent" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Reads live Godot InputEventKey native properties.")]
    public static bool TryGetDigitRowNumber(InputEventKey keyEvent, out int digit)
    {
        ArgumentNullException.ThrowIfNull(keyEvent);
        return TryGetDigitRowNumber(keyEvent.Keycode, keyEvent.PhysicalKeycode, out digit, keyEvent.Unicode, keyEvent.KeyLabel);
    }

    private static bool TryMapDigitKey(Key key, out int digit)
    {
        if (key is >= Key.Key0 and <= Key.Key9)
        {
            digit = (int)(key - Key.Key0);
            return true;
        }

        digit = -1;
        return false;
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

    /// <summary>
    ///     判定当前显示服务器名称是否支持安全调用窗口级 IME 关闭接口（无头与空白后端返回 <see langword="false" />，纯托管可测）。
    /// </summary>
    /// <param name="displayServerName"><c>DisplayServer.GetName()</c> 返回值。</param>
    /// <returns>非无头真实窗口后端返回 <see langword="true" />。</returns>
    internal static bool ShouldDeactivateWindowIme(string? displayServerName) =>
        !string.IsNullOrWhiteSpace(displayServerName) &&
        !string.Equals(displayServerName.Trim(), "headless", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     在非无头环境下安全关闭主窗口的系统 IME 激活状态，防止关闭文本输入弹窗或重载存档后残余中文/日文/韩文输入法拦截局内快捷键。
    /// </summary>
    /// <returns>实际向原生显示服务器发出了关闭请求返回 <see langword="true" />；无头环境下跳过返回 <see langword="false" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Calls live Godot DisplayServer IME APIs.")]
    public static bool TryDeactivateWindowIme() =>
        TryDeactivateWindowIme((int)DisplayServer.MainWindowId);

    /// <summary>
    ///     在非无头环境下安全关闭指定原生窗口的系统 IME 激活状态，兼容多窗口与独立子窗口场景。
    /// </summary>
    /// <param name="windowId">目标原生窗口编号（例如 <c>node.GetWindow()?.GetWindowId() ?? (int)DisplayServer.MainWindowId</c>）。</param>
    /// <returns>实际向原生显示服务器发出了关闭请求返回 <see langword="true" />；无头环境下跳过返回 <see langword="false" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Calls live Godot DisplayServer IME APIs.")]
    public static bool TryDeactivateWindowIme(int windowId)
    {
        if (!ShouldDeactivateWindowIme(DisplayServer.GetName()))
        {
            return false;
        }

        DisplayServer.WindowSetImeActive(active: false, windowId);
        return true;
    }

    /// <summary>
    ///     在进入玩法场景、关闭文本弹窗或重载会话时执行统一输入与焦点卫生屏障：
    ///     释放残留 GUI 焦点、在非无头环境下主动关闭目标所属窗口的 IME，并可选释放卡住的持续按住动作（如镜头平移或按住显示覆层）。
    /// </summary>
    /// <param name="context">场景树中的参考节点（用于获取所属视口释放焦点与解析目标原生窗口）；为空或未入树时回落至主窗口并跳过焦点释放。</param>
    /// <param name="actionsToRelease">可选需要调用 <c>Input.ActionRelease</c> 清理的持续按住动作名称列表。</param>
    [ExcludeFromCodeCoverage(Justification = "Calls live Godot Viewport, DisplayServer, InputMap, and Input APIs.")]
    public static void SanitizeGameplayInputAndFocus(
        Node? context,
        IReadOnlyList<StringName>? actionsToRelease = null)
    {
        var windowId = (int)DisplayServer.MainWindowId;
        if (context is not null && GodotObject.IsInstanceValid(context) && context.IsInsideTree())
        {
            context.GetViewport()?.GuiReleaseFocus();
            windowId = context.GetWindow()?.GetWindowId() ?? (int)DisplayServer.MainWindowId;
        }

        _ = TryDeactivateWindowIme(windowId);

        if (actionsToRelease is null)
        {
            return;
        }

        for (var i = 0; i < actionsToRelease.Count; i++)
        {
            var action = actionsToRelease[i];
            if (action is not null && !action.IsEmpty && InputMap.HasAction(action))
            {
                global::Godot.Input.ActionRelease(action);
            }
        }
    }
}
