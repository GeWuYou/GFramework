// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;

namespace GFramework.Godot.Vfx.Rendering;

/// <summary>
///     双层（普通 Alpha 底纹层 + Additive 加法辉光层）瞬态爆发视觉特效的生成规格。
/// </summary>
/// <param name="Position">爆发中心的局部或世界坐标。</param>
/// <param name="AlphaTexture">普通混合底纹层纹理（可为空表示仅播放辉光层）。</param>
/// <param name="AdditiveTexture">加法混合辉光层纹理（可为空表示仅播放底纹层）。</param>
/// <param name="AlphaColor">底纹层初始调制颜色。</param>
/// <param name="AdditiveColor">加法辉光层初始调制颜色。</param>
/// <param name="StartScale">起始缩放倍率（默认 <c>0.5f</c>）。</param>
/// <param name="EndScale">结束缩放倍率（默认 <c>1.6f</c>）。</param>
/// <param name="DurationSeconds">爆发总持续时长（秒，默认 <c>0.35f</c>）。</param>
/// <param name="RotationRadians">初始旋转弧度（默认 <c>0f</c>）。</param>
/// <param name="AdditiveScaleMultiplier">加法辉光层相对底纹层的额外缩放系数（默认 <c>1.15f</c>）。</param>
public sealed record DualLayerBurstSpec(
    Vector2 Position,
    Texture2D? AlphaTexture,
    Texture2D? AdditiveTexture,
    Color AlphaColor,
    Color AdditiveColor,
    float StartScale = 0.5f,
    float EndScale = 1.6f,
    float DurationSeconds = 0.35f,
    float RotationRadians = 0f,
    float AdditiveScaleMultiplier = 1.15f)
{
    /// <summary>
    ///     获取或设置是否强制使用 <c>GodotVisualShaders.CreateDualLayerGlowMaterial()</c> 着色器爆发模式；
    ///     为 <see langword="null" /> 时继承覆盖层的 <see cref="DualLayerBurstOverlay.UseDualLayerGlowShader" /> 默认配置。
    /// </summary>
    public bool? UseGlowShader
    {
        get;
        init;
    }

    /// <summary>获取或设置着色器爆发模式下的基础辉光强度倍率（默认 <c>1.2f</c>）。</summary>
    public float GlowIntensity { get; init; } = 1.2f;

    /// <summary>获取或设置着色器爆发模式下的中心白炽核心半径（默认 <c>0.22f</c>）。</summary>
    public float GlowCoreRadius { get; init; } = 0.22f;

    /// <summary>获取或设置着色器爆发模式下的外圈柔化衰减指数（默认 <c>1.8f</c>）。</summary>
    public float GlowSoftness { get; init; } = 1.8f;

    /// <summary>获取或设置着色器爆发模式下的可选中心核心颜色；为空时使用偏白加亮的 <see cref="AdditiveColor" />。</summary>
    public Color? GlowCoreColor
    {
        get;
        init;
    }
}
