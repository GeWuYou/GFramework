// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Acceptance;

/// <summary>
///     描述单条两列表单行的纯托管宽度度量快照，供 <see cref="FormWidthAudit.EvaluateFormRows" /> 执行列宽对齐与溢出审计。
/// </summary>
/// <param name="RowPath">表单行完整节点路径。</param>
/// <param name="RowWidth">表单行总宽度（像素）。</param>
/// <param name="LabelWidth">左侧标签列实际宽度（像素）。</param>
/// <param name="EditorWidth">右侧输入控件列实际宽度（像素）。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct FormRowWidthMetrics(
    string RowPath,
    float RowWidth,
    float LabelWidth,
    float EditorWidth);
