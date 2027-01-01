// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     通用的交互控件反馈与可访问性提示装饰工具（悬停缩放、聚焦高光、禁用态视觉降权与指针形态）。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Wires live Godot Control signals and Tween properties.")]
public static class GodotUiAffordance
{
    private const string WiredMetaKey = "gf_ui_affordance_hover_wired";

    /// <summary>
    ///     为交互控件幂等绑定悬停/聚焦微缩放与手形光标反馈（在 <see cref="GodotUiMotion.GlobalReducedMotion" /> 开启时跳过缩放补间）。
    /// </summary>
    /// <param name="control">目标交互控件。</param>
    /// <param name="hoverScale">悬停缩放倍率（默认 <c>1.03f</c>）。</param>
    /// <param name="durationSeconds">缩放补间时长（秒，默认 <c>0.09f</c>）。</param>
    [Obsolete("Prefer Theme StyleBox hover/pressed chrome states or GodotUiMotionTokens; scale-on-hover causes layout jitter on dense HUDs.")]
    public static void AttachInteractiveHover(Control control, float hoverScale = 1.03f, float durationSeconds = 0.09f)
    {
        ArgumentNullException.ThrowIfNull(control);
        control.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        if (control.HasMeta(WiredMetaKey))
        {
            return;
        }

        control.SetMeta(WiredMetaKey, Variant.From(from: true));
        var safeScale = float.IsFinite(hoverScale) ? Math.Clamp(hoverScale, 1.0f, 1.25f) : 1.03f;
        var safeDuration = float.IsFinite(durationSeconds) ? Math.Clamp(durationSeconds, 0.02f, 0.4f) : 0.09f;

        control.MouseEntered += () => AnimateScale(control, new Vector2(safeScale, safeScale), safeDuration);
        control.MouseExited += () => AnimateScale(control, Vector2.One, safeDuration);
        control.FocusEntered += () => AnimateScale(control, new Vector2(safeScale, safeScale), safeDuration);
        control.FocusExited += () => AnimateScale(control, Vector2.One, safeDuration);
    }

    /// <summary>统一设置按钮禁用态、鼠标指针形态与半透明视觉权重。</summary>
    /// <param name="button">目标按钮。</param>
    /// <param name="disabled">是否禁用。</param>
    /// <param name="disabledAlpha">禁用态透明度（默认 <c>0.55f</c>）。</param>
    public static void ApplyDisabledState(BaseButton button, bool disabled, float disabledAlpha = 0.55f)
    {
        ArgumentNullException.ThrowIfNull(button);
        button.Disabled = disabled;
        button.MouseDefaultCursorShape = disabled
            ? Control.CursorShape.Forbidden
            : Control.CursorShape.PointingHand;
        var alpha = disabled ? Math.Clamp(disabledAlpha, 0.1f, 1.0f) : 1.0f;
        var color = button.Modulate;
        button.Modulate = new Color(color.R, color.G, color.B, alpha);
    }

    private static void AnimateScale(Control control, Vector2 targetScale, float duration)
    {
        if (!GodotObject.IsInstanceValid(control) || !control.IsInsideTree())
        {
            return;
        }

        if (control is BaseButton { Disabled: true } || GodotUiMotion.GlobalReducedMotion)
        {
            control.Scale = Vector2.One;
            return;
        }

        control.PivotOffset = control.Size * 0.5f;
        var tween = control.CreateTween();
        tween.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(control, "scale", targetScale, duration);
    }
}
