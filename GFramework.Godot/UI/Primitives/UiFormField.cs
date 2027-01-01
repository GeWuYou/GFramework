// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     角色感知的表单行构造工具：在构造期阻止对下拉框、开关、数值微调等受控控件施加 <c>ExpandFill</c>，
///     根除宽屏下表单控件被拉宽到 500–900px 导致的热区膨胀与视觉失衡（<c>UIB019</c> / <c>UIB020</c>）。
/// </summary>
public static class UiFormField
{
    /// <summary>判断给定表单角色是否应禁止水平 <c>ExpandFill</c> 拉伸（纯托管规则函数）。</summary>
    /// <param name="role">表单编辑控件角色。</param>
    /// <returns>受控宽度角色返回 <see langword="true" />。</returns>
    public static bool ShouldRestrictHorizontalExpand(FormFieldRole role) => role == FormFieldRole.BoundedControl;

    /// <summary>创建标准两列表单行（左侧自适应标题标签，右侧按角色约束宽度的交互控件）。</summary>
    /// <param name="labelText">左侧标题文本。</param>
    /// <param name="editor">右侧交互控件。</param>
    /// <param name="role">右侧控件的宽度角色（默认 <see cref="FormFieldRole.BoundedControl" />）。</param>
    /// <param name="rowVariation">可选行容器主题变体。</param>
    /// <param name="labelVariation">可选左侧标签主题变体。</param>
    /// <param name="labelMinWidth">左侧标签最小宽度（像素，默认 <c>180f</c>）。</param>
    /// <param name="editorMaxOrMinWidth">受控角色时的推荐宽度（像素，默认 <c>220f</c>）。</param>
    /// <returns>行容器与左侧标签控件。</returns>
    [ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes.")]
    public static (HBoxContainer Row, Label Label) Create(
        string labelText,
        Control editor,
        FormFieldRole role = FormFieldRole.BoundedControl,
        StringName? rowVariation = null,
        StringName? labelVariation = null,
        float labelMinWidth = 180f,
        float editorMaxOrMinWidth = 220f)
    {
        ArgumentNullException.ThrowIfNull(labelText);
        ArgumentNullException.ThrowIfNull(editor);

        var row = new HBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        if (rowVariation is not null && !rowVariation.IsEmpty)
        {
            row.ThemeTypeVariation = rowVariation;
        }

        var label = new Label
        {
            Text = labelText,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
            CustomMinimumSize = new Vector2(MathF.Max(0f, labelMinWidth), 0f),
        };
        if (labelVariation is not null && !labelVariation.IsEmpty)
        {
            label.ThemeTypeVariation = labelVariation;
        }

        if (ShouldRestrictHorizontalExpand(role))
        {
            editor.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
            if (editor.CustomMinimumSize.X <= 0f && editorMaxOrMinWidth > 0f && editor is not BaseButton)
            {
                editor.CustomMinimumSize = new Vector2(editorMaxOrMinWidth, editor.CustomMinimumSize.Y);
            }
        }
        else
        {
            editor.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }

        row.AddChild(label);
        row.AddChild(editor);
        return (row, label);
    }
}
