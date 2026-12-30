// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Vfx.Rendering;

/// <summary>
///     双层爆发视觉特效在指定存活时刻的纯托管缩放与不透明度采样结果。
/// </summary>
/// <param name="NormalizedAge">归一化存活进度（<c>[0, 1]</c>）。</param>
/// <param name="AlphaScale">底纹层当前缩放倍率。</param>
/// <param name="AdditiveScale">加法辉光层当前缩放倍率。</param>
/// <param name="AlphaOpacity">底纹层当前不透明度系数（<c>[0, 1]</c>）。</param>
/// <param name="AdditiveOpacity">加法辉光层当前不透明度系数（<c>[0, 1]</c>）。</param>
/// <param name="IsExpired">爆发寿命是否已结束。</param>
public readonly record struct DualLayerBurstSample(
    float NormalizedAge,
    float AlphaScale,
    float AdditiveScale,
    float AlphaOpacity,
    float AdditiveOpacity,
    bool IsExpired);
