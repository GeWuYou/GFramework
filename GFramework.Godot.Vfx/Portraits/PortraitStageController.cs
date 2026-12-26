// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     纯托管分层立绘播放与舞台适配控制器：封装 <see cref="GodotLayeredPortrait2D" /> 的原子化配置预校验、
///     循环相位步进、无障碍静态位姿判定、等比居中缩放变换与图层材质混合模式选择，便于无 Godot 运行时直接单测。
/// </summary>
internal sealed class PortraitStageController
{
    private double _phase;
    private bool _reducedMotion;
    private bool _showStaticMaster;
    private bool _hasAppliedPose;
    private bool _lastAppliedStatic;
    private double _lastAppliedPhase = double.NaN;
    private int _lastAppliedSpecSignature;

    /// <summary>
    ///     获取或设置是否启用无障碍减少动态模式（启用时锁定在静态默认位姿并隐藏闭眼层）。
    /// </summary>
    public bool ReducedMotion
    {
        get => _reducedMotion;
        set
        {
            if (_reducedMotion != value)
            {
                _reducedMotion = value;
                _hasAppliedPose = false;
            }
        }
    }

    /// <summary>
    ///     获取或设置是否强制展示静态原始底图位姿（启用时锁定在静态默认位姿并隐藏闭眼层）。
    /// </summary>
    public bool ShowStaticMaster
    {
        get => _showStaticMaster;
        set
        {
            if (_showStaticMaster != value)
            {
                _showStaticMaster = value;
                _hasAppliedPose = false;
            }
        }
    }

    /// <summary>
    ///     获取或设置是否暂停相位推进（暂停时保持当前相位画面不变）。
    /// </summary>
    public bool Paused
    {
        get; set;
    }

    /// <summary>
    ///     获取当前是否处于静态位姿锁定状态。
    /// </summary>
    public bool UseStaticPose => ReducedMotion || ShowStaticMaster;

    /// <summary>
    ///     获取或设置当前归一化循环相位（自动环绕至 <c>[0, 1)</c>）。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">赋予非有限数值时抛出。</exception>
    public double Phase
    {
        get => _phase;
        set
        {
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Phase must be a finite number.");
            }

            var wrapped = value - Math.Floor(value);
            _phase = wrapped >= 1.0d ? 0.0d : wrapped;
            _hasAppliedPose = false;
        }
    }

    /// <summary>
    ///     获取当前已提交的立绘骨架规范；未装配时为 <see langword="null" />。
    /// </summary>
    public PortraitRigSpec? Rig
    {
        get; private set;
    }

    /// <summary>
    ///     预校验骨架规范并按深度顺序解析全部图层纹理、有效形变规范与材质混合模式；
    ///     任意纹理缺失时在变更控制器状态前抛出异常，保证旧立绘不受破坏。
    /// </summary>
    /// <typeparam name="TTexture">纹理引用类型。</typeparam>
    /// <param name="spec">目标立绘骨架规范。</param>
    /// <param name="textures">按图层标识或路径索引的纹理字典。</param>
    /// <returns>按 <see cref="PortraitLayerSpec.ZDepth" /> 升序排列的已解析图层计划数组。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="spec" /> 或 <paramref name="textures" /> 为空时抛出。</exception>
    /// <exception cref="KeyNotFoundException">任一图层未找到对应非空纹理时抛出。</exception>
    public static PreparedLayer<TTexture>[] PrepareLayers<TTexture>(
        PortraitRigSpec spec,
        IReadOnlyDictionary<string, TTexture> textures)
        where TTexture : class
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(textures);
        spec.Validate(nameof(spec));

        var ordered = spec.Layers.OrderBy(static layer => layer.ZDepth).ToArray();
        var prepared = new PreparedLayer<TTexture>[ordered.Length];
        for (var i = 0; i < ordered.Length; i++)
        {
            var layer = ordered[i];
            var texture = ResolveLayerTexture(layer, textures);
            var deformSpec = LayeredMeshDeformer.ResolveEffectiveDeformLayer(spec, layer);
            var materialKind = ResolveLayerMaterialKind(layer);
            prepared[i] = new PreparedLayer<TTexture>(layer, deformSpec, texture, materialKind);
        }

        return prepared;
    }

    /// <summary>
    ///     提交已通过预校验的新骨架规范并重置循环相位至 <c>0</c>。
    /// </summary>
    /// <param name="spec">已校验的立绘骨架规范。</param>
    public void CommitRig(PortraitRigSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        Rig = spec;
        _phase = 0.0d;
        _hasAppliedPose = false;
    }

    /// <summary>
    ///     清空当前已提交的立绘骨架引用。
    /// </summary>
    public void Clear()
    {
        Rig = null;
        _hasAppliedPose = false;
    }

    /// <summary>
    ///     记录当前骨架的最近一次已渲染位姿状态，供 <see cref="TryAdvanceIfDirty" /> 跳过静止/暂停帧的冗余网格上传。
    /// </summary>
    /// <param name="useStaticPose">最近一次应用时是否使用静态默认位姿。</param>
    public void MarkPoseApplied(bool useStaticPose)
    {
        _hasAppliedPose = true;
        _lastAppliedStatic = useStaticPose;
        _lastAppliedPhase = _phase;
        _lastAppliedSpecSignature = ComputeSpecSignature(Rig);
    }

    /// <summary>
    ///     推进循环相位并仅在位姿或可变图层渲染规范相对上次渲染状态发生变化时返回 <see langword="true" />，
    ///     避免静止模式或暂停状态下每帧重复计算形变与跨互操作写入 <c>Polygon2D.Polygon</c>。
    /// </summary>
    /// <param name="deltaSeconds">帧间隔时间（秒）。</param>
    /// <param name="useStaticPose">输出当前帧是否应渲染静态默认位姿。</param>
    /// <returns>需要重新提交顶点/透明度/扫光参数时返回 <see langword="true" />；位姿与规范未变时返回 <see langword="false" />。</returns>
    public bool TryAdvanceIfDirty(double deltaSeconds, out bool useStaticPose)
    {
        if (!TryAdvance(deltaSeconds, out useStaticPose))
        {
            return false;
        }

        var currentSignature = ComputeSpecSignature(Rig);
        if (_hasAppliedPose &&
            _lastAppliedStatic == useStaticPose &&
            _lastAppliedSpecSignature == currentSignature &&
            (useStaticPose || Math.Abs(_phase - _lastAppliedPhase) <= 1e-12d))
        {
            return false;
        }

        MarkPoseApplied(useStaticPose);
        return true;
    }

    private static int ComputeSpecSignature(PortraitRigSpec? rig)
    {
        if (rig is null)
        {
            return 0;
        }

        var hash = new HashCode();
        hash.Add(rig.CanvasWidth);
        hash.Add(rig.CanvasHeight);
        hash.Add(rig.LoopDurationSeconds);
        var layers = rig.Layers;
        hash.Add(layers.Count);
        for (var i = 0; i < layers.Count; i++)
        {
            var layer = layers[i];
            hash.Add(layer.Kind);
            hash.Add(layer.Opacity);
            hash.Add(layer.Blink);
            hash.Add(layer.Pulse);
            hash.Add(layer.Glint);
        }

        return hash.ToHashCode();
    }

    /// <summary>
    ///     根据时间步长推进循环相位，并返回当前帧是否应锁定静态位姿。
    /// </summary>
    /// <param name="deltaSeconds">帧间隔时间（秒）。</param>
    /// <param name="useStaticPose">输出当前帧是否应渲染静态默认位姿。</param>
    /// <returns>若存在有效骨架规范且可应用姿态则返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    public bool TryAdvance(double deltaSeconds, out bool useStaticPose)
    {
        if (Rig is null)
        {
            useStaticPose = true;
            return false;
        }

        if (UseStaticPose)
        {
            _phase = 0.0d;
            useStaticPose = true;
            return true;
        }

        if (!Paused && double.IsFinite(deltaSeconds) && deltaSeconds != 0.0d)
        {
            Phase = _phase + (deltaSeconds / Rig.LoopDurationSeconds);
        }

        useStaticPose = false;
        return true;
    }

    /// <summary>
    ///     计算在目标控件尺寸下等比居中容纳立绘逻辑画布的缩放与偏移变换。
    /// </summary>
    /// <param name="targetWidth">控件当前宽度。</param>
    /// <param name="targetHeight">控件当前高度。</param>
    /// <param name="canvasWidth">立绘逻辑画布宽度。</param>
    /// <param name="canvasHeight">立绘逻辑画布高度。</param>
    /// <returns>包含统一缩放比与居中偏移坐标的 <see cref="StageTransform" />。</returns>
    public static StageTransform ComputeStageFitTransform(
        float targetWidth,
        float targetHeight,
        int canvasWidth,
        int canvasHeight)
    {
        if (!float.IsFinite(targetWidth) || !float.IsFinite(targetHeight) ||
            targetWidth <= 0f || targetHeight <= 0f ||
            canvasWidth <= 0 || canvasHeight <= 0)
        {
            return new StageTransform(1f, 0f, 0f);
        }

        var scale = MathF.Min(targetWidth / canvasWidth, targetHeight / canvasHeight);
        var fittedWidth = canvasWidth * scale;
        var fittedHeight = canvasHeight * scale;
        return new StageTransform(
            scale,
            (targetWidth - fittedWidth) * 0.5f,
            (targetHeight - fittedHeight) * 0.5f);
    }

    /// <summary>
    ///     依据图层类型与扫光配置决定应绑定的着色器与混合模式，确保 <c>Glow</c> 层叠加扫光时保留加法混合。
    /// </summary>
    /// <param name="layer">目标图层规范。</param>
    /// <returns>对应的 <see cref="LayerMaterialKind" />。</returns>
    public static LayerMaterialKind ResolveLayerMaterialKind(PortraitLayerSpec layer)
    {
        ArgumentNullException.ThrowIfNull(layer);

        if (layer.Glint is not null)
        {
            return layer.Kind == PortraitLayerKind.Glow
                ? LayerMaterialKind.GlintAdditive
                : LayerMaterialKind.Glint;
        }

        return layer.Kind == PortraitLayerKind.Glow
            ? LayerMaterialKind.Additive
            : LayerMaterialKind.Default;
    }

    private static TTexture ResolveLayerTexture<TTexture>(
        PortraitLayerSpec layer,
        IReadOnlyDictionary<string, TTexture> textures)
        where TTexture : class
    {
        if (textures.TryGetValue(layer.Id, out var byId) && byId is not null)
        {
            return byId;
        }

        if (layer.TexturePath is not null &&
            textures.TryGetValue(layer.TexturePath, out var byPath) &&
            byPath is not null)
        {
            return byPath;
        }

        throw new KeyNotFoundException(
            $"Missing Texture2D for portrait layer '{layer.Id}' (texturePath: '{layer.TexturePath ?? "<none>"}').");
    }

    /// <summary>
    ///     图层渲染材质与混合模式分类。
    /// </summary>
    internal enum LayerMaterialKind
    {
        /// <summary>
        ///     使用默认普通 Alpha 混合（无额外自定义材质）。
        /// </summary>
        Default = 0,

        /// <summary>
        ///     纯加法混合自发光材质（<c>CanvasItemMaterial.BlendModeEnum.Add</c>），适用于未配置扫光的 <c>Glow</c> 图层。
        /// </summary>
        Additive = 1,

        /// <summary>
        ///     普通 Alpha 混合下的立绘斜向高光扫光着色器材质，适用于非 <c>Glow</c> 图层的扫光效果。
        /// </summary>
        Glint = 2,

        /// <summary>
        ///     保留 <c>blend_add, unshaded</c> 加法混合的立绘斜向扫光着色器材质，适用于同时启用扫光的 <c>Glow</c> 图层。
        /// </summary>
        GlintAdditive = 3,
    }

    /// <summary>
    ///     控件尺寸变化时立绘舞台的等比居中变换参数。
    /// </summary>
    [StructLayout(LayoutKind.Auto)]
    internal readonly record struct StageTransform(float Scale, float OffsetX, float OffsetY);

    /// <summary>
    ///     预解析完成的单个图层装配计划。
    /// </summary>
    [StructLayout(LayoutKind.Auto)]
    internal readonly record struct PreparedLayer<TTexture>(
        PortraitLayerSpec Spec,
        PortraitLayerSpec DeformSpec,
        TTexture Texture,
        LayerMaterialKind MaterialKind)
        where TTexture : class;
}
