// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     规范化 Godot UI 动效时长、缩放比例与缓动曲线常量，统一弹窗、抽屉、交错列表与微反馈节奏，
///     避免各页面散落魔法数字并在减少动态模式下与 <see cref="GodotUiMotion" /> 保持一致。
/// </summary>
public static class GodotUiMotionTokens
{
    /// <summary>按钮/交互控件悬停视觉过渡建议时长（秒）。</summary>
    public const double HoverDurationSeconds = 0.08d;

    /// <summary>按钮按下反馈建议时长（秒）。</summary>
    public const double PressDurationSeconds = 0.06d;

    /// <summary>页面入场淡入与轻位移建议时长（秒）。</summary>
    public const double EntranceDurationSeconds = 0.22d;

    /// <summary>模态弹窗居中弹出建议时长（秒）。</summary>
    public const double PopupDurationSeconds = 0.18d;

    /// <summary>折叠抽屉展开建议时长（秒）。</summary>
    public const double DrawerExpandDurationSeconds = 0.30d;

    /// <summary>折叠抽屉收起建议时长（秒）。</summary>
    public const double DrawerCollapseDurationSeconds = 0.22d;

    /// <summary>列表/卡片交错揭示相邻项步进延迟（秒）。</summary>
    public const double StaggerStepSeconds = 0.035d;

    /// <summary>数值变更脉冲高亮回落时长（秒）。</summary>
    public const double PulseHighlightDurationSeconds = 0.28d;

    /// <summary>悬浮检查卡默认悬停延迟触发时长（秒）。</summary>
    public const float HoverCardShowDelaySeconds = 0.22f;

    /// <summary>悬浮检查卡默认移出宽限保留时长（秒）。</summary>
    public const float HoverCardHideGraceSeconds = 0.12f;

    /// <summary>模态弹窗弹出起始缩放倍率。</summary>
    public const float PopupInitialScale = 0.94f;

    /// <summary>标准非弹性缓动过渡类型。</summary>
    public const Tween.TransitionType StandardTransition = Tween.TransitionType.Cubic;

    /// <summary>标准缓出曲线。</summary>
    public const Tween.EaseType StandardEase = Tween.EaseType.Out;

    /// <summary>弹窗轻过冲缓动过渡类型。</summary>
    public const Tween.TransitionType PopupTransition = Tween.TransitionType.Back;
}
