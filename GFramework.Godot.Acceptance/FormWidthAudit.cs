// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     表单行宽度预算审计探针：检测设置页或配置表单中的标签被压扁、下拉框/控件失控横向撑宽或行内容溢出父容器的问题。
/// </summary>
public static class FormWidthAudit
{
    /// <summary>纯托管校验单条两列表单行的标签宽度、右侧控件宽度占比与行宽溢出情况。</summary>
    /// <param name="rowPath">表单行完整路径。</param>
    /// <param name="rowWidth">表单行实际宽度（像素）。</param>
    /// <param name="labelWidth">左侧标签实际宽度（像素）。</param>
    /// <param name="editorWidth">右侧编辑控件实际宽度（像素）。</param>
    /// <param name="minLabelWidthPx">左侧标签最低可读宽度（像素，默认 <c>80f</c>）。</param>
    /// <param name="maxEditorWidthRatio">右侧控件占整行宽度的最大建议比例（默认 <c>0.72f</c>）。</param>
    /// <param name="minEditorWidthPx">右侧交互控件最低可操作宽度（像素，默认 <c>44f</c>）。</param>
    /// <returns>发现的所有表单行宽度预算问题列表。</returns>
    public static IReadOnlyList<UiReadabilityIssue> EvaluateRow(
        string rowPath,
        float rowWidth,
        float labelWidth,
        float editorWidth,
        float minLabelWidthPx = 80f,
        float maxEditorWidthRatio = 0.72f,
        float minEditorWidthPx = 44f)
    {
        var safePath = string.IsNullOrWhiteSpace(rowPath) ? "<unknown>" : rowPath;
        var issues = new List<UiReadabilityIssue>();

        if (!float.IsFinite(rowWidth) || rowWidth <= 1f)
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "form_row_collapsed",
                safePath,
                string.Create(CultureInfo.InvariantCulture, $"Form row '{safePath}' collapsed to width {rowWidth:F1}px.")));
            return issues;
        }

        if (labelWidth < minLabelWidthPx)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "form_label_too_narrow",
                safePath,
                string.Create(CultureInfo.InvariantCulture, $"Form row '{safePath}' label width {labelWidth:F1}px is below minimum {minLabelWidthPx:F1}px.")));
        }

        if (editorWidth < minEditorWidthPx)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "form_editor_too_narrow",
                safePath,
                string.Create(CultureInfo.InvariantCulture, $"Form row '{safePath}' editor width {editorWidth:F1}px is below minimum {minEditorWidthPx:F1}px.")));
        }

        var ratio = editorWidth / rowWidth;
        if (ratio > maxEditorWidthRatio)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "form_editor_width_runaway",
                safePath,
                string.Create(CultureInfo.InvariantCulture, $"Form row '{safePath}' editor consumes {ratio * 100f:F1}% of row width (max {maxEditorWidthRatio * 100f:F0}%).")));
        }

        if (labelWidth + editorWidth > rowWidth + 2f)
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "form_row_horizontal_overflow",
                safePath,
                string.Create(CultureInfo.InvariantCulture, $"Form row '{safePath}' children ({labelWidth:F1} + {editorWidth:F1}px) overflow row width ({rowWidth:F1}px).")));
        }

        return issues;
    }

    /// <summary>扫描场景子树内全部两列表单 <see cref="HBoxContainer" /> 行，校验标签与控件宽度预算。</summary>
    /// <param name="formRoot">表单根容器节点。</param>
    /// <param name="minLabelWidthPx">左侧标签最低可读宽度（像素，默认 <c>80f</c>）。</param>
    /// <param name="maxEditorWidthRatio">右侧控件最大宽度占比（默认 <c>0.72f</c>）。</param>
    /// <param name="minEditorWidthPx">右侧控件最低宽度（像素，默认 <c>44f</c>）。</param>
    /// <returns>发现的所有表单宽度问题列表。</returns>
    [ExcludeFromCodeCoverage(Justification = "Walks live Godot HBoxContainer form rows.")]
    public static IReadOnlyList<UiReadabilityIssue> Inspect(
        Node formRoot,
        float minLabelWidthPx = 80f,
        float maxEditorWidthRatio = 0.72f,
        float minEditorWidthPx = 44f)
    {
        ArgumentNullException.ThrowIfNull(formRoot);
        var issues = new List<UiReadabilityIssue>();
        InspectRecursive(formRoot, minLabelWidthPx, maxEditorWidthRatio, minEditorWidthPx, issues);
        return issues;
    }

    [ExcludeFromCodeCoverage(Justification = "Walks live Godot HBoxContainer form rows.")]
    private static void InspectRecursive(
        Node node,
        float minLabelWidthPx,
        float maxEditorWidthRatio,
        float minEditorWidthPx,
        List<UiReadabilityIssue> issues)
    {
        if (node is Control control && !control.IsVisibleInTree())
        {
            return;
        }

        if (node is HBoxContainer row && TryMatchFormRowSlots(row, out var labelSlot, out var editorSlot))
        {
            issues.AddRange(EvaluateRow(
                GodotUiReadabilityProbe.GetControlNodePath(row),
                row.Size.X,
                labelSlot.Size.X,
                editorSlot.Size.X,
                minLabelWidthPx,
                maxEditorWidthRatio,
                minEditorWidthPx));
            return;
        }

        foreach (var child in node.GetChildren())
        {
            InspectRecursive(child, minLabelWidthPx, maxEditorWidthRatio, minEditorWidthPx, issues);
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot HBoxContainer children to recognize standard form rows.")]
    private static bool TryMatchFormRowSlots(
        HBoxContainer row,
        out Control labelSlot,
        out Control editorSlot)
    {
        labelSlot = null!;
        editorSlot = null!;
        Control? foundLabel = null;
        Control? foundEditor = null;

        foreach (var child in row.GetChildren())
        {
            if (child is not Control childControl || !childControl.IsVisibleInTree())
            {
                continue;
            }

            if (foundLabel is null && IsLabelSlot(childControl))
            {
                foundLabel = childControl;
                continue;
            }

            if (foundLabel is not null && foundEditor is null && IsEditorSlot(childControl))
            {
                foundEditor = childControl;
            }
        }

        if (foundLabel is null || foundEditor is null)
        {
            return false;
        }

        labelSlot = foundLabel;
        editorSlot = foundEditor;
        return true;
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Control types.")]
    private static bool IsLabelSlot(Control control)
    {
        if (control is Label)
        {
            return true;
        }

        if (control is not VBoxContainer labelBox)
        {
            return false;
        }

        foreach (var child in labelBox.GetChildren())
        {
            if (child is Label { Visible: true })
            {
                return true;
            }
        }

        return false;
    }

    [ExcludeFromCodeCoverage(Justification = "Inspects live Godot Control types.")]
    private static bool IsEditorSlot(Control control)
    {
        if (control is OptionButton or BaseButton or LineEdit or global::Godot.Range)
        {
            return true;
        }

        if (control is not HBoxContainer editorBox)
        {
            return false;
        }

        foreach (var child in editorBox.GetChildren())
        {
            if (child is global::Godot.Range { Visible: true })
            {
                return true;
            }
        }

        return false;
    }
}
