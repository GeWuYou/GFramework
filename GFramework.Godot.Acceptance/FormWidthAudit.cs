// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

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
        return EvaluateRow(
            rowPath,
            rowWidth,
            labelWidth,
            editorWidth,
            new FormWidthAuditOptions
            {
                MinLabelWidthPx = minLabelWidthPx,
                MaxEditorWidthRatio = maxEditorWidthRatio,
                MinEditorWidthPx = minEditorWidthPx,
                CheckColumnAlignment = false,
            });
    }

    /// <summary>使用结构化 <see cref="FormWidthAuditOptions" /> 纯托管校验单条两列表单行的宽度预算与溢出情况。</summary>
    /// <param name="rowPath">表单行完整路径。</param>
    /// <param name="rowWidth">表单行实际宽度（像素）。</param>
    /// <param name="labelWidth">左侧标签实际宽度（像素）。</param>
    /// <param name="editorWidth">右侧编辑控件实际宽度（像素）。</param>
    /// <param name="options">可选表单宽度审计配置；为空时使用 <see cref="FormWidthAuditOptions.CreateDefault" />。</param>
    /// <returns>发现的所有表单行宽度预算问题列表。</returns>
    public static IReadOnlyList<UiReadabilityIssue> EvaluateRow(
        string rowPath,
        float rowWidth,
        float labelWidth,
        float editorWidth,
        FormWidthAuditOptions? options)
    {
        var opt = options ?? FormWidthAuditOptions.CreateDefault();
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

        if (labelWidth < opt.MinLabelWidthPx)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "form_label_too_narrow",
                safePath,
                string.Create(CultureInfo.InvariantCulture, $"Form row '{safePath}' label width {labelWidth:F1}px is below minimum {opt.MinLabelWidthPx:F1}px.")));
        }

        if (editorWidth < opt.MinEditorWidthPx)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "form_editor_too_narrow",
                safePath,
                string.Create(CultureInfo.InvariantCulture, $"Form row '{safePath}' editor width {editorWidth:F1}px is below minimum {opt.MinEditorWidthPx:F1}px.")));
        }

        var ratio = editorWidth / rowWidth;
        if (ratio > opt.MaxEditorWidthRatio)
        {
            issues.Add(new UiReadabilityIssue(
                "warning",
                "form_editor_width_runaway",
                safePath,
                string.Create(CultureInfo.InvariantCulture, $"Form row '{safePath}' editor consumes {ratio * 100f:F1}% of row width (max {opt.MaxEditorWidthRatio * 100f:F0}%).")));
        }

        var overflowTol = float.IsFinite(opt.HorizontalOverflowTolerancePx) && opt.HorizontalOverflowTolerancePx >= 0f
            ? opt.HorizontalOverflowTolerancePx
            : 2f;
        if (labelWidth + editorWidth > rowWidth + overflowTol)
        {
            issues.Add(new UiReadabilityIssue(
                "error",
                "form_row_horizontal_overflow",
                safePath,
                string.Create(CultureInfo.InvariantCulture, $"Form row '{safePath}' children ({labelWidth:F1} + {editorWidth:F1}px) overflow row width ({rowWidth:F1}px).")));
        }

        return issues;
    }

    /// <summary>
    ///     对同一表单内多条两列行的宽度预算与左侧标签列对齐一致性执行纯托管综合审计。
    /// </summary>
    /// <param name="rows">表单行度量集合。</param>
    /// <param name="options">可选表单宽度审计配置。</param>
    /// <returns>发现的所有单行宽度问题与跨行标签列对齐漂移问题。</returns>
    public static IReadOnlyList<UiReadabilityIssue> EvaluateFormRows(
        IReadOnlyList<FormRowWidthMetrics> rows,
        FormWidthAuditOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var opt = options ?? FormWidthAuditOptions.CreateDefault();
        var issues = new List<UiReadabilityIssue>();

        var minLabel = float.PositiveInfinity;
        var maxLabel = float.NegativeInfinity;
        var validLabelRows = 0;
        var widestRowPath = "<form>";

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            issues.AddRange(EvaluateRow(row.RowPath, row.RowWidth, row.LabelWidth, row.EditorWidth, opt));
            if (float.IsFinite(row.RowWidth) && row.RowWidth > 1f && float.IsFinite(row.LabelWidth) && row.LabelWidth > 0f)
            {
                validLabelRows++;
                if (row.LabelWidth < minLabel)
                {
                    minLabel = row.LabelWidth;
                }

                if (row.LabelWidth > maxLabel)
                {
                    maxLabel = row.LabelWidth;
                    widestRowPath = string.IsNullOrWhiteSpace(row.RowPath) ? "<form>" : row.RowPath;
                }
            }
        }

        if (opt.CheckColumnAlignment && validLabelRows >= 2)
        {
            var maxDrift = float.IsFinite(opt.MaxLabelColumnDriftPx) && opt.MaxLabelColumnDriftPx >= 0f
                ? opt.MaxLabelColumnDriftPx
                : 16f;
            var drift = maxLabel - minLabel;
            if (drift > maxDrift)
            {
                issues.Add(new UiReadabilityIssue(
                    "warning",
                    "form_label_column_drift",
                    widestRowPath,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"Form label column width varies by {drift:F1}px across {validLabelRows} rows (min {minLabel:F1}px, max {maxLabel:F1}px; max drift {maxDrift:F1}px).")));
            }
        }

        return issues;
    }

    /// <summary>将表单宽度审计问题列表格式化为便于 CI 与日志阅读的结构化诊断报告。</summary>
    /// <param name="issues">审计返回的问题集合。</param>
    /// <returns>人类可读的诊断报告文本。</returns>
    public static string FormatDiagnostics(IReadOnlyList<UiReadabilityIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(issues);
        if (issues.Count == 0)
        {
            return "FormWidthAudit: PASS (0 issues)";
        }

        var sb = new StringBuilder(issues.Count * 80);
        sb.Append(CultureInfo.InvariantCulture, $"FormWidthAudit: {issues.Count} issue(s)");
        for (var i = 0; i < issues.Count; i++)
        {
            var issue = issues[i];
            sb.AppendLine();
            sb.Append(CultureInfo.InvariantCulture, $"- [{issue.Severity}] ({issue.Category}) {issue.NodePath}: {issue.Message}");
        }

        return sb.ToString();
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
        return Inspect(
            formRoot,
            new FormWidthAuditOptions
            {
                MinLabelWidthPx = minLabelWidthPx,
                MaxEditorWidthRatio = maxEditorWidthRatio,
                MinEditorWidthPx = minEditorWidthPx,
                CheckColumnAlignment = false,
            });
    }

    /// <summary>使用结构化 <see cref="FormWidthAuditOptions" /> 扫描场景子树内全部两列表单行，校验宽度预算与列宽对齐一致性。</summary>
    /// <param name="formRoot">表单根容器节点。</param>
    /// <param name="options">可选表单宽度审计配置；为空时使用 <see cref="FormWidthAuditOptions.CreateDefault" />。</param>
    /// <returns>发现的所有表单宽度与对齐问题列表。</returns>
    [ExcludeFromCodeCoverage(Justification = "Walks live Godot HBoxContainer form rows.")]
    public static IReadOnlyList<UiReadabilityIssue> Inspect(Node formRoot, FormWidthAuditOptions? options)
    {
        ArgumentNullException.ThrowIfNull(formRoot);
        var collected = new List<FormRowWidthMetrics>();
        CollectRowsRecursive(formRoot, collected);
        return EvaluateFormRows(collected, options);
    }

    [ExcludeFromCodeCoverage(Justification = "Walks live Godot HBoxContainer form rows.")]
    private static void CollectRowsRecursive(Node node, List<FormRowWidthMetrics> rows)
    {
        if (node is Control control && !control.IsVisibleInTree())
        {
            return;
        }

        if (node is HBoxContainer row && TryMatchFormRowSlots(row, out var labelSlot, out var editorSlot))
        {
            rows.Add(new FormRowWidthMetrics(
                GodotUiReadabilityProbe.GetControlNodePath(row),
                row.Size.X,
                labelSlot.Size.X,
                editorSlot.Size.X));
            return;
        }

        foreach (var child in node.GetChildren())
        {
            CollectRowsRecursive(child, rows);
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
