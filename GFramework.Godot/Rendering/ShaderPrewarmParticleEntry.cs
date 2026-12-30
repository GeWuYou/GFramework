// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Rendering;

/// <summary>
///     描述一条待预热的 <see cref="GpuParticles2D" /> 管线条目（粒子更新着色器材质、可选绘制材质与可选粒子纹理）。
/// </summary>
/// <param name="ProcessMaterial">用于 <see cref="GpuParticles2D.ProcessMaterial" /> 的粒子过程材质（如 <see cref="ParticleProcessMaterial" /> 或 <see cref="ShaderMaterial" />）。</param>
/// <param name="CanvasMaterial">可选的粒子绘制 <see cref="CanvasItem.Material" /> 着色器材质。</param>
/// <param name="Texture">可选的粒子纹理资源。</param>
public sealed record ShaderPrewarmParticleEntry(
    Material ProcessMaterial,
    Material? CanvasMaterial = null,
    Texture2D? Texture = null);
