// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Gameplay.Common.Commands;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     配置 <see cref="GodotDebugConsoleOverlay" /> 的命令执行器、补全提供器、样式与容量限制。
/// </summary>
public sealed class GodotDebugConsoleOptions
{
    /// <summary>获取或设置 <see cref="CanvasLayer.Layer" /> 层级（默认 <c>110</c>）。</summary>
    public int Layer { get; set; } = 110;

    /// <summary>获取或设置保留的最大纯文本日志行数（默认 <c>256</c>）。</summary>
    public int MaxLogLines { get; set; } = 256;

    /// <summary>获取或设置保留的最大历史命令条数（默认 <c>64</c>）。</summary>
    public int MaxHistoryEntries { get; set; } = 64;

    /// <summary>获取或设置可选的内置同步斜杠命令注册表。</summary>
    public SlashCommandRegistry? Registry
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的异步命令执行回调；设置后优先于 <see cref="Registry" /> 执行。</summary>
    public Func<string, Task<SlashCommandResult>>? AsyncCommandExecutor
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的自定义补全建议提供器；为空时自动从 <see cref="Registry" /> 生成前缀补全。</summary>
    public Func<string, IReadOnlyList<GodotDebugConsoleSuggestion>>? CompletionProvider
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的日志导出回调，接收纯文本日志并返回导出路径。</summary>
    public Func<string, string?>? ExportLogHandler
    {
        get;
        set;
    }

    /// <summary>获取或设置呼出/关闭控制台的 Godot 动作名称（为空时默认响应 <see cref="Key.Quoteleft" />、<see cref="Key.Asciitilde" /> 与 <see cref="Key.F10" />）。</summary>
    public string? ToggleActionName
    {
        get;
        set;
    }

    /// <summary>获取或设置是否启用手柄默认组合键呼出/关闭控制台（默认 <see langword="true" />）。</summary>
    public bool EnableGamepadToggle { get; set; } = true;

    /// <summary>获取或设置手柄呼出控制台的主按键（默认左摇杆按下 <see cref="JoyButton.LeftStick" />）。</summary>
    public JoyButton GamepadTogglePrimaryButton { get; set; } = JoyButton.LeftStick;

    /// <summary>
    ///     获取或设置手柄呼出控制台的辅助组合键（默认右摇杆按下 <see cref="JoyButton.RightStick" />）；
    ///     设为 <see cref="JoyButton.Invalid" /> 时仅需单按 <see cref="GamepadTogglePrimaryButton" /> 即可切换。
    /// </summary>
    public JoyButton GamepadToggleSecondaryButton { get; set; } = JoyButton.RightStick;

    /// <summary>获取或设置是否启用内置 <c>/help</c> 与 <c>/clear</c> 命令（默认 <see langword="true" />）。</summary>
    public bool EnableBuiltInCommands { get; set; } = true;

    /// <summary>获取或设置控制台打开时是否拦截底层世界输入事件（默认 <see langword="true" />）。</summary>
    public bool BlockWorldInputWhenOpen { get; set; } = true;

    /// <summary>获取或设置可选的自定义面板背景样式；为空时使用内置深色调试面板样式。</summary>
    public StyleBox? PanelStyle
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的快捷操作停靠插槽控件，挂载于控制台标题栏与日志输出区之间。</summary>
    public Control? QuickDockSlot
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的命令可见性过滤器，用于在控制台自动补全时按上下文动态过滤 <see cref="Registry" /> 中的命令。
    /// </summary>
    public Func<SlashCommandDefinition, bool>? CommandVisibilityFilter
    {
        get;
        set;
    }

    /// <summary>获取或设置初始界面文案配置。</summary>
    public GodotDebugConsoleLabels Labels { get; set; } = new();
}
