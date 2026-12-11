// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI;

/// <summary>
///     配置 <see cref="GodotUiMotion" /> 的可复用 UI 动效参数与无障碍减少动态偏好。
/// </summary>
public sealed class GodotUiMotionOptions
{
    /// <summary>
    ///     指示是否启用“减少动态”模式；为 <see langword="true" /> 时跳过补间动画并立即落位至清晰终态。
    /// </summary>
    public bool ReducedMotion
    {
        get;
        init;
    }

    /// <summary>
    ///     补间持续时长（秒），默认 <c>0.20</c>。
    /// </summary>
    public double DurationSeconds { get; init; } = 0.20;

    /// <summary>
    ///     入场动画的垂直位移起始偏移量（像素），默认 <c>14f</c>。
    /// </summary>
    public float OffsetY { get; init; } = 14f;

    /// <summary>
    ///     入场或弹出动画的初始透明度（<c>0..1</c>），默认 <c>0f</c>。
    /// </summary>
    public float InitialAlpha
    {
        get;
        init;
    }

    /// <summary>
    ///     弹出或交错入场动画的初始缩放比例，默认 <c>0.94f</c>。
    /// </summary>
    public float InitialScale { get; init; } = 0.94f;

    /// <summary>
    ///     交错揭示动画相邻条目之间的步进延迟（秒），默认 <c>0.035</c>。
    /// </summary>
    public double StaggerStepSeconds { get; init; } = 0.035;

    /// <summary>
    ///     补间过渡曲线类型，默认 <see cref="Tween.TransitionType.Cubic" />。
    /// </summary>
    public Tween.TransitionType Transition { get; init; } = Tween.TransitionType.Cubic;

    /// <summary>
    ///     补间缓动方向，默认 <see cref="Tween.EaseType.Out" />。
    /// </summary>
    public Tween.EaseType Ease { get; init; } = Tween.EaseType.Out;
}
