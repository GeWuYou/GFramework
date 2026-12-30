// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     强类型封装 <see cref="GodotRebindRow" /> 内部的子控件句柄，供自定义样式委托或宿主主题系统直接访问，
///     彻底避免通过脆弱的 <c>GetChild(0).GetChild(0..2)</c> 下标索引定位控件。
/// </summary>
/// <param name="Row">外层改键行根容器。</param>
/// <param name="MainRow">包含动作标签、绑定按钮与重置按钮的主行水平容器。</param>
/// <param name="ActionLabel">动作名称展示标签。</param>
/// <param name="BindingButton">当前绑定按键与监听触发按钮。</param>
/// <param name="ResetButton">单项恢复默认按钮。</param>
/// <param name="ConflictBar">内联冲突确认条容器。</param>
/// <param name="ConflictLabel">冲突提示文案标签。</param>
/// <param name="ConfirmButton">确认冲突互换按钮。</param>
/// <param name="CancelButton">取消冲突确认按钮。</param>
[ExcludeFromCodeCoverage(Justification = "Holds references to live Godot Control nodes.")]
public sealed record GodotRebindRowElements(
    GodotRebindRow Row,
    HBoxContainer MainRow,
    Label ActionLabel,
    Button BindingButton,
    Button ResetButton,
    HBoxContainer ConflictBar,
    Label ConflictLabel,
    Button ConfirmButton,
    Button CancelButton);
