// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Pause;
using GFramework.Game.Abstractions.Audio;

namespace GFramework.Godot.UI;

/// <summary>
///     配置 <see cref="GodotModalShell" /> 视觉槽位、尺寸钳位档位、遮罩点击与焦点的不可变规格。
/// </summary>
/// <param name="CardVariation">卡片面板的主题变体名称（例如 <c>ThemeVariations.PanelElevated</c>）。</param>
/// <param name="WidthTier">可选模态宽度档位（用于与 <see cref="GodotUiLayoutMeasure" /> 协同夹取宽度）。</param>
/// <param name="PreferredSize">卡片期望逻辑尺寸（传 <see cref="Vector2.Zero" /> 时自动按内容测量）。</param>
/// <param name="ViewportMargin">卡片距逻辑视口四边的安全留白（像素，默认 <c>24f</c>）。</param>
/// <param name="ShowBackdropScrim">是否自动构建全屏半透明遮罩层（通过 <c>IUiService</c> 路由遮罩托管时可设为 <see langword="false" />）。</param>
/// <param name="BackdropColor">遮罩背景颜色（为空时使用 <see cref="GodotThemeTokens.OverlayScrim" /> 默认值）。</param>
/// <param name="DismissOnBackdropClick">点击遮罩空白处是否触发关闭回调。</param>
/// <param name="DismissOnCancel">按下 <c>ui_cancel</c> / <c>Esc</c> 是否触发关闭回调。</param>
/// <param name="AnimateEntrance">打开时是否自动执行无障碍感知的 <see cref="GodotUiMotion.AnimatePopup(Control, bool, double, float, float)" /> 入场动效。</param>
/// <param name="CaptureAndRestoreFocus">打开/关闭时是否自动捕获并恢复先前焦点控件。</param>
/// <param name="ModalId">可选局内模态标识（配合 <see cref="UiModalStackCoordinator" /> 使用）。</param>
/// <param name="PauseGroup">可选局内模态暂停分组。</param>
/// <param name="AudioCuePlayer">可选按钮音频提示播放器（传入时自动绑定树内按钮音效）。</param>
public sealed record GodotModalShellSpec(
    StringName? CardVariation = null,
    ModalWidthTier WidthTier = ModalWidthTier.Standard,
    Vector2 PreferredSize = default,
    float ViewportMargin = 24f,
    bool ShowBackdropScrim = false,
    Color? BackdropColor = null,
    bool DismissOnBackdropClick = false,
    bool DismissOnCancel = true,
    bool AnimateEntrance = true,
    bool CaptureAndRestoreFocus = true,
    string? ModalId = null,
    PauseGroup? PauseGroup = null,
    IAudioCuePlayer? AudioCuePlayer = null);
