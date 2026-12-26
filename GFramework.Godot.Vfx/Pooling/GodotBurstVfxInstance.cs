// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Vfx.Pooling;

/// <summary>
///     通用的爆发粒子视觉特效实例节点：自动发现子节点中的 <see cref="GpuParticles2D" /> 与 <see cref="CpuParticles2D" />，
///     在池化激活时按 <c>effectiveIntensity</c> 调节粒子发射比例并执行一次性重放，在归还时安全停止发射。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and GpuParticles2D/CpuParticles2D nodes.")]
public partial class GodotBurstVfxInstance : GodotVfxInstance
{
    private readonly List<GpuParticles2D> _gpuEmitters = [];
    private readonly List<(CpuParticles2D Emitter, int BaseAmount)> _cpuEmitters = [];
    private bool _emittersCached;

    /// <summary>获取或设置当无障碍减少动态或拥挤度降低时的最小粒子发射比例（默认 <c>0.25f</c>）。</summary>
    public float MinAmountRatio { get; set; } = 0.25f;

    /// <inheritdoc />
    public override void _Ready()
    {
        CacheEmitters();
    }

    /// <inheritdoc />
    public override void OnVfxActivate(VfxSpawnRequest request, float effectiveIntensity, float effectiveDurationSeconds)
    {
        if (!_emittersCached)
        {
            CacheEmitters();
        }

        GlobalPosition = new Vector2(request.PositionX, request.PositionY);
        Rotation = request.RotationRadians;
        var safeScale = float.IsFinite(request.Scale) && request.Scale > 0f ? request.Scale : 1f;
        Scale = new Vector2(safeScale, safeScale);
        Visible = true;

        var ratio = Math.Clamp(effectiveIntensity, Math.Clamp(MinAmountRatio, 0.05f, 1f), 1f);
        for (var i = 0; i < _gpuEmitters.Count; i++)
        {
            var emitter = _gpuEmitters[i];
            if (!GodotObject.IsInstanceValid(emitter))
            {
                continue;
            }

            emitter.OneShot = true;
            emitter.AmountRatio = ratio;
            emitter.Restart();
            emitter.Emitting = true;
        }

        for (var i = 0; i < _cpuEmitters.Count; i++)
        {
            var (emitter, baseAmount) = _cpuEmitters[i];
            if (!GodotObject.IsInstanceValid(emitter))
            {
                continue;
            }

            emitter.OneShot = true;
            emitter.Amount = Math.Max(1, (int)MathF.Round(baseAmount * ratio, MidpointRounding.ToEven));
            emitter.Restart();
            emitter.Emitting = true;
        }
    }

    /// <inheritdoc />
    public override void OnVfxDeactivate()
    {
        for (var i = 0; i < _gpuEmitters.Count; i++)
        {
            if (GodotObject.IsInstanceValid(_gpuEmitters[i]))
            {
                _gpuEmitters[i].Emitting = false;
            }
        }

        for (var i = 0; i < _cpuEmitters.Count; i++)
        {
            var emitter = _cpuEmitters[i].Emitter;
            if (GodotObject.IsInstanceValid(emitter))
            {
                emitter.Emitting = false;
            }
        }

        base.OnVfxDeactivate();
    }

    private void CacheEmitters()
    {
        _gpuEmitters.Clear();
        _cpuEmitters.Clear();
        CollectRecursive(this);
        _emittersCached = true;
    }

    private void CollectRecursive(Node root)
    {
        var count = root.GetChildCount();
        for (var i = 0; i < count; i++)
        {
            var child = root.GetChild(i);
            if (child is GpuParticles2D gpu)
            {
                _gpuEmitters.Add(gpu);
            }
            else if (child is CpuParticles2D cpu)
            {
                _cpuEmitters.Add((cpu, Math.Max(1, cpu.Amount)));
            }

            CollectRecursive(child);
        }
    }
}
