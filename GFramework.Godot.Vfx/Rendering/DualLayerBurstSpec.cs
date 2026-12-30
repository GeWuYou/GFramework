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
    float AdditiveScaleMultiplier = 1.15f);
