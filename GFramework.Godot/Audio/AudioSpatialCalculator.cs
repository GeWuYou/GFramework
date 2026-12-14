// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管 2D 空间声像与距离衰减计算器：将声源与听者坐标映射为分贝偏移与立体声声像，不依赖引擎节点。
/// </summary>
public static class AudioSpatialCalculator
{
    /// <summary>
    ///     根据声源坐标与听者坐标计算 2D 距离衰减与水平立体声声像。
    /// </summary>
    /// <param name="sourceX">声源世界 X 坐标。</param>
    /// <param name="sourceY">声源世界 Y 坐标。</param>
    /// <param name="listenerX">听者世界 X 坐标。</param>
    /// <param name="listenerY">听者世界 Y 坐标。</param>
    /// <param name="options">可选空间参数配置。</param>
    /// <returns>包含增益偏移、声像与剔除标记的计算结果。</returns>
    public static AudioSpatialResult Compute(
        float sourceX,
        float sourceY,
        float listenerX,
        float listenerY,
        AudioSpatialOptions? options = null)
    {
        var cfg = options ?? new AudioSpatialOptions();
        var dx = sourceX - listenerX;
        var dy = sourceY - listenerY;
        var dist = MathF.Sqrt((dx * dx) + (dy * dy));

        var refDist = float.IsFinite(cfg.ReferenceDistance) && cfg.ReferenceDistance > 0f
            ? cfg.ReferenceDistance
            : 0f;
        var maxDist = float.IsFinite(cfg.MaxDistance) && cfg.MaxDistance > refDist
            ? cfg.MaxDistance
            : refDist + 1f;
        var maxAtten = float.IsFinite(cfg.MaxAttenuationDb) && cfg.MaxAttenuationDb > 0f
            ? cfg.MaxAttenuationDb
            : 0f;
        var panHalf = float.IsFinite(cfg.PanHalfWidth) && cfg.PanHalfWidth > 0f
            ? cfg.PanHalfWidth
            : 1f;

        var pan = Math.Clamp(dx / panHalf, -1f, 1f);
        if (cfg.CullBeyondMaxDistance && dist > maxDist)
        {
            return new AudioSpatialResult(-maxAtten, pan, IsCulled: true);
        }

        if (dist <= refDist)
        {
            return new AudioSpatialResult(0f, pan, IsCulled: false);
        }

        var t = Math.Clamp((dist - refDist) / (maxDist - refDist), 0f, 1f);
        // 采用平滑平方根曲线避免近处突降，远处自然收敛至最大衰减。
        var attenuationDb = -maxAtten * MathF.Sqrt(t);
        return new AudioSpatialResult(attenuationDb, pan, IsCulled: false);
    }
}
