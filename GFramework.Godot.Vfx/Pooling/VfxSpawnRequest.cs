// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Pooling;

/// <summary>
///     触发一次对象池视觉特效的参数载荷，支持位置、旋转、缩放、强度与可选优先级/时长覆盖。
/// </summary>
/// <param name="EffectId">目标特效标识键。</param>
/// <param name="PositionX">世界或局部 X 坐标。</param>
/// <param name="PositionY">世界或局部 Y 坐标。</param>
/// <param name="RotationRadians">初始旋转弧度。</param>
/// <param name="Scale">初始缩放倍率（默认 <c>1f</c>）。</param>
/// <param name="Intensity">请求强度倍率（默认 <c>1f</c>）。</param>
/// <param name="PriorityOverride">可选优先级覆盖；为空时沿用策略默认值。</param>
/// <param name="DurationOverrideSeconds">可选存活时长覆盖（秒）；为空或非正数时沿用策略默认值。</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct VfxSpawnRequest(
    string EffectId,
    float PositionX = 0f,
    float PositionY = 0f,
    float RotationRadians = 0f,
    float Scale = 1f,
    float Intensity = 1f,
    int? PriorityOverride = null,
    float? DurationOverrideSeconds = null);
