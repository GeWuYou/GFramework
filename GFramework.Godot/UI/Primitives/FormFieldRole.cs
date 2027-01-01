// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     标识表单行内右侧编辑控件的语义宽度角色，用于构造期约束是否允许横向 <c>ExpandFill</c> 拉伸。
/// </summary>
public enum FormFieldRole
{
    /// <summary>受控固定宽度控件（如下拉框、数值微调、开关、色块选择器），禁止无限横向拉伸。</summary>
    BoundedControl,

    /// <summary>弹性文本或滑条控件（如输入框、滑条行），允许在行内横向展开填充。</summary>
    FluidControl,
}
