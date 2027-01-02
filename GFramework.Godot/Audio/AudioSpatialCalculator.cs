// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管 2D 空间声像与距离衰减计算器：将声源与听者坐标映射为分贝偏移与立体声声像，不依赖引擎节点。
/// </summary>
public static class AudioSpatialCalculator
{
    /// <summary>缩放感知空间衰减允许的最小相机缩放倍率夹取下限。</summary>
    public const float MinCameraZoom = 0.1f;

    /// <summary>缩放感知空间衰减允许的最大相机缩放倍率夹取上限。</summary>
    public const float MaxCameraZoom = 8.0f;

    private static readonly AudioSpatialOptions DefaultOptions = new();

    /// <summary>
    ///     根据声源坐标与听者坐标计算 2D 距离衰减与水平立体声声像（稳态零托管堆分配）。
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
        AudioSpatialOptions? options = null) =>
        ComputeCore(sourceX, sourceY, listenerX, listenerY, invZoom: 1f, options ?? DefaultOptions);

    /// <summary>
    ///     结合当前 2D 相机缩放倍率计算缩放感知的 2D 距离衰减与水平立体声声像（稳态零托管堆分配）：
    ///     相机拉远（<paramref name="cameraZoom" /> 小于 <c>1</c>）时按 <c>1 / cameraZoom</c> 扩展有效听距与声像半宽，
    ///     避免视野变宽后屏幕内单位被过早剔除或硬拉至极左/极右声道；相机拉近时按比例收紧空间衰减与声像跨度。
    /// </summary>
    /// <param name="sourceX">声源世界 X 坐标。</param>
    /// <param name="sourceY">声源世界 Y 坐标。</param>
    /// <param name="listenerX">听者世界 X 坐标。</param>
    /// <param name="listenerY">听者世界 Y 坐标。</param>
    /// <param name="cameraZoom">当前相机缩放倍率（正有限值夹取至 <c>[0.1, 8.0]</c>，无效值回退至 <c>1.0f</c>）。</param>
    /// <param name="options">可选空间参数配置。</param>
    /// <returns>包含增益偏移、声像与剔除标记的计算结果。</returns>
    public static AudioSpatialResult Compute(
        float sourceX,
        float sourceY,
        float listenerX,
        float listenerY,
        float cameraZoom,
        AudioSpatialOptions? options = null)
    {
        var safeZoom = SanitizeCameraZoom(cameraZoom);
        return ComputeCore(sourceX, sourceY, listenerX, listenerY, 1f / safeZoom, options ?? DefaultOptions);
    }

    /// <summary>
    ///     规范化相机缩放倍率至安全正有限区间（无效或非正值回退至 <c>1f</c>）。
    /// </summary>
    /// <param name="cameraZoom">原始相机缩放倍率。</param>
    /// <returns>夹取至 <c>[MinCameraZoom, MaxCameraZoom]</c> 的缩放倍率。</returns>
    public static float SanitizeCameraZoom(float cameraZoom)
    {
        if (!float.IsFinite(cameraZoom) || cameraZoom <= 0f)
        {
            return 1f;
        }

        return Math.Clamp(cameraZoom, MinCameraZoom, MaxCameraZoom);
    }

    private static AudioSpatialResult ComputeCore(
        float sourceX,
        float sourceY,
        float listenerX,
        float listenerY,
        float invZoom,
        AudioSpatialOptions cfg)
    {
        var dx = sourceX - listenerX;
        var dy = sourceY - listenerY;
        var dist = MathF.Sqrt((dx * dx) + (dy * dy));

        var baseRefDist = float.IsFinite(cfg.ReferenceDistance) && cfg.ReferenceDistance > 0f
            ? cfg.ReferenceDistance
            : 0f;
        var baseMaxDist = float.IsFinite(cfg.MaxDistance) && cfg.MaxDistance > baseRefDist
            ? cfg.MaxDistance
            : baseRefDist + 1f;
        var maxAtten = float.IsFinite(cfg.MaxAttenuationDb) && cfg.MaxAttenuationDb > 0f
            ? cfg.MaxAttenuationDb
            : 0f;
        var basePanHalf = float.IsFinite(cfg.PanHalfWidth) && cfg.PanHalfWidth > 0f
            ? cfg.PanHalfWidth
            : 1f;

        var refDist = baseRefDist * invZoom;
        var maxDist = baseMaxDist * invZoom;
        var panHalf = basePanHalf * invZoom;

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
