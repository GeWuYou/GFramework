// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Input;

namespace GFramework.Godot.Input;

/// <summary>
///     Godot 输入绑定存储的重绑作用域、保留键、动作互斥策略与 CJK IME 物理键兜底配置（继承 <see cref="InputRebindOptions" />）。
/// </summary>
public sealed class GodotInputRebindOptions : InputRebindOptions
{
    /// <summary>
    ///     获取或设置是否在向 Godot <c>InputMap</c> 写入逻辑键盘绑定时自动附加独立的纯物理键兜底事件
    ///     （<c>Keycode = Key.None, PhysicalKeycode = key</c>，保留原修饰符），并在读取快照时自动折叠该伴生事件以保持单槽位契约。
    /// </summary>
    /// <remarks>
    ///     Godot 4 的 <c>InputEventKey.is_match()</c> 在动作事件定义了非空 <c>keycode</c> 时不会回退匹配 <c>physical_keycode</c>，
    ///     导致激活 CJK 输入法后产生 <c>Keycode == Key.None</c> 的按键事件无法触发逻辑键动作。
    ///     开启本选项（默认 <see langword="false" /> 以保持向后兼容）后，所有逻辑快捷键均可天然免疫输入法导致的失灵，
    ///     且导出覆盖、单键模式与键帽缓存均保持零重复。
    /// </remarks>
    public bool AppendPhysicalKeyFallbackForLogicalKeys
    {
        get;
        init;
    }
}
