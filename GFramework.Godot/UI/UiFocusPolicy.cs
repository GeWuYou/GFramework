// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     控制 <see cref="GodotUiInputBridge" /> 在不同输入设备模式下的交互控件焦点策略。
/// </summary>
public enum UiFocusPolicy
{
    /// <summary>
    ///     始终允许键盘、鼠标与手柄遵循 Godot 默认焦点规则与导航焦点恢复（默认值，保持向后兼容）。
    /// </summary>
    Always = 0,

    /// <summary>
    ///     仅在手柄为当前活跃输入设备时启用交互控件焦点、焦点恢复与 <see cref="ScrollContainer" /> 自动滚动跟随；
    ///     切换回键鼠时自动释放非文本输入控件焦点并将托管交互控件切回 <see cref="Control.FocusModeEnum.None" />，
    ///     防止点击按钮残留焦点在后续按空格/回车键时误触发按钮激活。
    /// </summary>
    GamepadOnly = 1,
}
