// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     暴露 <see cref="GodotConfirmDialog" /> 构建完成后的核心控件引用集合（含可选次级按钮），供外部自定义样式与辅助功能装饰。
/// </summary>
/// <param name="Panel">对话框根面板容器。</param>
/// <param name="TitleLabel">标题标签。</param>
/// <param name="MessageLabel">正文提示标签。</param>
/// <param name="PrimaryButton">主确认按钮。</param>
/// <param name="SecondaryButton">可选三态次级按钮；双态对话框下为 <see langword="null" />。</param>
/// <param name="CancelButton">取消按钮。</param>
public sealed record GodotConfirmDialogControls(
    PanelContainer Panel,
    Label TitleLabel,
    Label MessageLabel,
    Button PrimaryButton,
    Button? SecondaryButton,
    Button CancelButton);
