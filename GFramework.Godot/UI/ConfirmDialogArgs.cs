// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     内置确认对话框的打开参数（标题、正文、按钮文案与危险操作语义）。
/// </summary>
/// <param name="Title">对话框标题。</param>
/// <param name="Message">对话框正文提示内容。</param>
/// <param name="ConfirmText">确认按钮显示文本（默认 <c>"OK"</c>）。</param>
/// <param name="CancelText">取消按钮显示文本（默认 <c>"Cancel"</c>）。</param>
/// <param name="IsDestructive">指示确认操作是否具有破坏性（如重置存档、放弃进度），开启后默认聚焦取消按钮并应用警示样式。</param>
/// <param name="SecondaryText">可选的第三按钮文案（如三态对话框中的“放弃更改”）；为空时渲染标准双按钮确认框。</param>
public sealed record ConfirmDialogArgs(
    string Title,
    string Message,
    string ConfirmText = "OK",
    string CancelText = "Cancel",
    bool IsDestructive = false,
    string? SecondaryText = null);
