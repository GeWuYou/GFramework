// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using GFramework.Godot.UI;
using GFramework.Godot.Vfx.Pooling;
using GFramework.Godot.Vfx.Shaders;
using Godot;

namespace GFramework.Godot.Vfx.Rendering;

/// <summary>
///     双层（普通 Alpha 底纹 + Additive 加法辉光）池化爆发特效覆盖节点（<see cref="Node2D" />）：
///     使用两套受容量约束的 <see cref="GodotSprite2DPool" /> 零分配复用精灵节点，并在 <see cref="_ExitTree" /> 中
///     完整回收对象池与共享加法混合材质，防止原生节点与着色器材质泄漏。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree, Sprite2D nodes, and CanvasItemMaterial.")]
public partial class DualLayerBurstOverlay : Node2D
{
    private readonly List<ActiveBurst> _activeBursts = [];
    private readonly Stack<ShaderMaterial> _idleGlowMaterials = [];
    private Node2D? _alphaLayer;
    private Node2D? _additiveLayer;
    private CanvasItemMaterial? _additiveMaterial;
    private GodotSprite2DPool? _alphaPool;
    private GodotSprite2DPool? _additivePool;
    private int _maxConcurrentBursts = 32;

    /// <summary>获取或设置允许同时活跃的双层爆发实例上限（至少为 1，默认 <c>32</c>）。</summary>
    public int MaxConcurrentBursts
    {
        get => _maxConcurrentBursts;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            _maxConcurrentBursts = value;
        }
    }

    /// <summary>
    ///     获取或设置爆发位置所使用的坐标系（默认 <see cref="VfxCoordinateSpace.Local" />；
    ///     设为 <see cref="VfxCoordinateSpace.Global" /> 时通过 <see cref="Node2D.GlobalPosition" /> 定位）。
    /// </summary>
    public VfxCoordinateSpace CoordinateSpace { get; set; } = VfxCoordinateSpace.Local;

    /// <summary>
    ///     获取或设置是否在 <see cref="_Process" /> 中自动推进爆发动画（默认 <see langword="true" />）；
    ///     设为 <see langword="false" /> 时可由外部确定性或顿帧时钟显式调用 <see cref="Step(double)" /> 驱动。
    /// </summary>
    public bool AutoUpdate { get; set; } = true;

    /// <summary>
    ///     获取或设置加法层默认是否使用 <see cref="GodotVisualShaders.CreateDualLayerGlowMaterial" /> 着色器爆发模式（默认 <see langword="false" /> 使用常规加法混合材质）。
    /// </summary>
    public bool UseDualLayerGlowShader
    {
        get;
        set;
    }

    /// <summary>获取当前处于活跃播放状态的爆发特效数量。</summary>
    public int ActiveBurstCount => _activeBursts.Count;

    /// <summary>
    ///     解析单次爆发请求是否启用双层加法自发光着色器模式（纯托管可测试辅助）。
    /// </summary>
    /// <param name="spec">爆发规格。</param>
    /// <param name="overlayDefaultUseGlowShader">覆盖层默认着色器开关。</param>
    /// <returns>启用着色器爆发模式返回 <see langword="true" />。</returns>
    public static bool ResolveUseGlowShader(DualLayerBurstSpec spec, bool overlayDefaultUseGlowShader)
    {
        ArgumentNullException.ThrowIfNull(spec);
        return spec.UseGlowShader ?? overlayDefaultUseGlowShader;
    }

    /// <summary>
    ///     计算着色器爆发模式下当前帧应当写入 <c>intensity</c> uniform 的安全衰减亮度值（纯托管可测试辅助）。
    /// </summary>
    /// <param name="baseIntensity">规格配置的基础辉光强度。</param>
    /// <param name="additiveOpacity">当前采样时刻的加法层不透明度。</param>
    /// <returns>有限非负的实时辉光强度。</returns>
    public static float EvaluateGlowShaderIntensity(float baseIntensity, float additiveOpacity)
    {
        var safeBase = float.IsFinite(baseIntensity) && baseIntensity > 0f ? baseIntensity : 1.2f;
        var safeOpacity = float.IsFinite(additiveOpacity) ? Math.Clamp(additiveOpacity, 0f, 1f) : 0f;
        return safeBase * safeOpacity;
    }

    /// <summary>
    ///     计算指定存活时刻下双层爆发特效的缩放与不透明度曲线采样（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="ageSeconds">当前已存活时长（秒）。</param>
    /// <param name="durationSeconds">总存活时长（秒）。</param>
    /// <param name="startScale">起始缩放倍率。</param>
    /// <param name="endScale">结束缩放倍率。</param>
    /// <param name="additiveScaleMultiplier">加法层相对底纹层的额外缩放系数（默认 <c>1.15f</c>）。</param>
    /// <param name="reducedMotion">开启减少动态时收敛扩张幅度并衰减强闪光。</param>
    /// <returns>当前时刻采样结果。</returns>
    public static DualLayerBurstSample EvaluateBurstSample(
        double ageSeconds,
        double durationSeconds,
        float startScale,
        float endScale,
        float additiveScaleMultiplier = 1.15f,
        bool reducedMotion = false)
    {
        var safeDuration = double.IsFinite(durationSeconds) && durationSeconds > 0.001 ? durationSeconds : 0.35;
        var safeAge = double.IsFinite(ageSeconds) && ageSeconds > 0.0 ? ageSeconds : 0.0;
        var t = Math.Clamp((float)(safeAge / safeDuration), 0f, 1f);
        var isExpired = safeAge >= safeDuration;

        var safeStart = float.IsFinite(startScale) && startScale > 0f ? startScale : 0.5f;
        var safeEnd = float.IsFinite(endScale) && endScale > 0f ? endScale : 1.6f;
        var safeAddMult = float.IsFinite(additiveScaleMultiplier) && additiveScaleMultiplier > 0f
            ? additiveScaleMultiplier
            : 1.15f;

        var effectiveEnd = reducedMotion ? safeStart + ((safeEnd - safeStart) * 0.35f) : safeEnd;
        var eased = 1f - ((1f - t) * (1f - t));
        var alphaScale = safeStart + ((effectiveEnd - safeStart) * eased);
        var additiveScale = alphaScale * safeAddMult;

        var alphaOpacity = Math.Clamp(1f - t, 0f, 1f);
        var additiveDecay = (1f - t) * (1f - t);
        var additiveOpacity = reducedMotion ? Math.Clamp(additiveDecay * 0.5f, 0f, 1f) : Math.Clamp(additiveDecay, 0f, 1f);

        return new DualLayerBurstSample(
            t,
            alphaScale,
            additiveScale,
            alphaOpacity,
            additiveOpacity,
            isExpired);
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        EnsureLayersAndPools();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        Clear();
        while (_idleGlowMaterials.Count > 0)
        {
            var mat = _idleGlowMaterials.Pop();
            if (GodotObject.IsInstanceValid(mat))
            {
                mat.Dispose();
            }
        }

        _alphaPool?.Dispose();
        _alphaPool = null;
        _additivePool?.Dispose();
        _additivePool = null;
        _additiveMaterial?.Dispose();
        _additiveMaterial = null;
    }

    /// <summary>
    ///     按给定规格在双层对象池中生成一个爆发特效；若已达到并发上限或两层纹理均为空则返回 <see langword="false" />。
    /// </summary>
    /// <param name="spec">爆发规格。</param>
    /// <returns>成功生成返回 <see langword="true" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="spec" /> 为 <see langword="null" /> 时抛出。</exception>
    public bool SpawnBurst(DualLayerBurstSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        if (spec.AlphaTexture is null && spec.AdditiveTexture is null)
        {
            return false;
        }

        if (_activeBursts.Count >= _maxConcurrentBursts)
        {
            return false;
        }

        EnsureLayersAndPools();
        if (!TryAcquireBurstSprites(spec, out var alphaSprite, out var additiveSprite, out var glowMaterial))
        {
            return false;
        }

        var burst = new ActiveBurst(spec, alphaSprite, additiveSprite, glowMaterial);
        ApplySample(burst, EvaluateBurstSample(
            0.0,
            spec.DurationSeconds,
            spec.StartScale,
            spec.EndScale,
            spec.AdditiveScaleMultiplier,
            GodotUiMotion.GlobalReducedMotion));
        _activeBursts.Add(burst);
        return true;
    }

    private bool TryAcquireBurstSprites(
        DualLayerBurstSpec spec,
        out Sprite2D? alphaSprite,
        out Sprite2D? additiveSprite,
        out ShaderMaterial? glowMaterial)
    {
        alphaSprite = null;
        additiveSprite = null;
        glowMaterial = null;
        if (_alphaPool is null || _additivePool is null)
        {
            return false;
        }

        if (spec.AlphaTexture is not null)
        {
            alphaSprite = _alphaPool.Acquire(spec.AlphaTexture, visible: true);
            if (alphaSprite is null)
            {
                return false;
            }
        }

        if (spec.AdditiveTexture is not null)
        {
            additiveSprite = _additivePool.Acquire(spec.AdditiveTexture, visible: true);
            if (additiveSprite is null)
            {
                if (alphaSprite is not null)
                {
                    _alphaPool.Release(alphaSprite);
                    alphaSprite = null;
                }

                return false;
            }

            if (ResolveUseGlowShader(spec, UseDualLayerGlowShader))
            {
                glowMaterial = AcquireGlowMaterial(spec);
                additiveSprite.Material = glowMaterial;
            }
            else
            {
                additiveSprite.Material = _additiveMaterial;
            }
        }

        return true;
    }

    /// <summary>立即停用并归还全部活跃爆发实例至对象池。</summary>
    public void Clear()
    {
        for (var i = _activeBursts.Count - 1; i >= 0; i--)
        {
            ReleaseBurst(_activeBursts[i]);
        }

        _activeBursts.Clear();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!AutoUpdate)
        {
            return;
        }

        Step(delta, GodotUiMotion.GlobalReducedMotion);
    }

    /// <summary>使用外部已缩放的帧增量推进所有活跃爆发动画并回收过期实例。</summary>
    /// <param name="scaledDelta">帧时间增量（秒）。</param>
    public void Step(double scaledDelta)
    {
        Step(scaledDelta, GodotUiMotion.GlobalReducedMotion);
    }

    /// <summary>使用外部已缩放的帧增量与显式减少动态标志推进所有活跃爆发动画并回收过期实例。</summary>
    /// <param name="scaledDelta">帧时间增量（秒）。</param>
    /// <param name="reducedMotion">是否以减少动态模式评估动画曲线。</param>
    public void Step(double scaledDelta, bool reducedMotion)
    {
        if (_activeBursts.Count == 0 || !double.IsFinite(scaledDelta) || scaledDelta <= 0.0)
        {
            return;
        }

        for (var i = _activeBursts.Count - 1; i >= 0; i--)
        {
            var burst = _activeBursts[i];
            burst.AgeSeconds += scaledDelta;
            var sample = EvaluateBurstSample(
                burst.AgeSeconds,
                burst.Spec.DurationSeconds,
                burst.Spec.StartScale,
                burst.Spec.EndScale,
                burst.Spec.AdditiveScaleMultiplier,
                reducedMotion);
            if (sample.IsExpired)
            {
                ReleaseBurst(burst);
                _activeBursts.RemoveAt(i);
            }
            else
            {
                ApplySample(burst, sample);
            }
        }
    }

    private void EnsureLayersAndPools()
    {
        if (_alphaLayer is null || !GodotObject.IsInstanceValid(_alphaLayer))
        {
            _alphaLayer = new Node2D { Name = "AlphaBurstLayer" };
            AddChild(_alphaLayer);
        }

        if (_additiveLayer is null || !GodotObject.IsInstanceValid(_additiveLayer))
        {
            _additiveLayer = new Node2D { Name = "AdditiveBurstLayer" };
            AddChild(_additiveLayer);
        }

        if (_additiveMaterial is null || !GodotObject.IsInstanceValid(_additiveMaterial))
        {
            _additiveMaterial = new CanvasItemMaterial
            {
                BlendMode = CanvasItemMaterial.BlendModeEnum.Add,
            };
        }

        if (_alphaPool is null || _alphaPool.IsDisposed)
        {
            _alphaPool = new GodotSprite2DPool(_alphaLayer, _maxConcurrentBursts);
        }

        if (_additivePool is null || _additivePool.IsDisposed)
        {
            _additivePool = new GodotSprite2DPool(_additiveLayer, _maxConcurrentBursts);
        }
    }

    private ShaderMaterial AcquireGlowMaterial(DualLayerBurstSpec spec)
    {
        ShaderMaterial? material = null;
        while (_idleGlowMaterials.Count > 0)
        {
            var candidate = _idleGlowMaterials.Pop();
            if (GodotObject.IsInstanceValid(candidate))
            {
                material = candidate;
                break;
            }
        }

        material ??= GodotVisualShaders.CreateDualLayerGlowMaterial();
        var coreColor = spec.GlowCoreColor ?? new Color(
            Math.Clamp(spec.AdditiveColor.R + 0.35f, 0f, 1f),
            Math.Clamp(spec.AdditiveColor.G + 0.35f, 0f, 1f),
            Math.Clamp(spec.AdditiveColor.B + 0.35f, 0f, 1f),
            spec.AdditiveColor.A);
        var coreRadius = float.IsFinite(spec.GlowCoreRadius) ? Math.Clamp(spec.GlowCoreRadius, 0.05f, 0.6f) : 0.22f;
        var softness = float.IsFinite(spec.GlowSoftness) ? Math.Clamp(spec.GlowSoftness, 0.2f, 4.0f) : 1.8f;

        material.SetShaderParameter(GodotVisualShaders.Uniforms.CoreColor, coreColor);
        material.SetShaderParameter(GodotVisualShaders.Uniforms.HaloColor, spec.AdditiveColor);
        material.SetShaderParameter(GodotVisualShaders.Uniforms.CoreRadius, coreRadius);
        material.SetShaderParameter(GodotVisualShaders.Uniforms.Softness, softness);
        material.SetShaderParameter(GodotVisualShaders.Uniforms.Intensity, EvaluateGlowShaderIntensity(spec.GlowIntensity, 1f));
        return material;
    }

    private void ReleaseBurst(ActiveBurst burst)
    {
        if (burst.AlphaSprite is not null)
        {
            _alphaPool?.Release(burst.AlphaSprite);
        }

        if (burst.AdditiveSprite is not null)
        {
            if (GodotObject.IsInstanceValid(burst.AdditiveSprite))
            {
                burst.AdditiveSprite.Material = null;
            }

            _additivePool?.Release(burst.AdditiveSprite);
        }

        if (burst.GlowMaterial is not null && GodotObject.IsInstanceValid(burst.GlowMaterial))
        {
            _idleGlowMaterials.Push(burst.GlowMaterial);
        }
    }

    private void ApplySample(ActiveBurst burst, DualLayerBurstSample sample)
    {
        var spec = burst.Spec;
        var useGlobal = CoordinateSpace == VfxCoordinateSpace.Global;
        if (burst.AlphaSprite is not null && GodotObject.IsInstanceValid(burst.AlphaSprite))
        {
            ApplySpritePosition(burst.AlphaSprite, spec.Position, useGlobal);
            burst.AlphaSprite.Rotation = spec.RotationRadians;
            burst.AlphaSprite.Scale = new Vector2(sample.AlphaScale, sample.AlphaScale);
            burst.AlphaSprite.Modulate = new Color(
                spec.AlphaColor.R,
                spec.AlphaColor.G,
                spec.AlphaColor.B,
                spec.AlphaColor.A * sample.AlphaOpacity);
        }

        if (burst.AdditiveSprite is not null && GodotObject.IsInstanceValid(burst.AdditiveSprite))
        {
            ApplySpritePosition(burst.AdditiveSprite, spec.Position, useGlobal);
            burst.AdditiveSprite.Rotation = spec.RotationRadians;
            burst.AdditiveSprite.Scale = new Vector2(sample.AdditiveScale, sample.AdditiveScale);
            if (burst.GlowMaterial is not null && GodotObject.IsInstanceValid(burst.GlowMaterial))
            {
                burst.AdditiveSprite.Modulate = Colors.White;
                burst.GlowMaterial.SetShaderParameter(
                    GodotVisualShaders.Uniforms.Intensity,
                    EvaluateGlowShaderIntensity(spec.GlowIntensity, sample.AdditiveOpacity));
            }
            else
            {
                burst.AdditiveSprite.Modulate = new Color(
                    spec.AdditiveColor.R,
                    spec.AdditiveColor.G,
                    spec.AdditiveColor.B,
                    spec.AdditiveColor.A * sample.AdditiveOpacity);
            }
        }
    }

    private static void ApplySpritePosition(Sprite2D sprite, Vector2 position, bool useGlobal)
    {
        if (useGlobal)
        {
            sprite.GlobalPosition = position;
        }
        else
        {
            sprite.Position = position;
        }
    }

    private sealed class ActiveBurst(
        DualLayerBurstSpec spec,
        Sprite2D? alphaSprite,
        Sprite2D? additiveSprite,
        ShaderMaterial? glowMaterial)
    {
        public DualLayerBurstSpec Spec { get; } = spec;

        public Sprite2D? AlphaSprite { get; } = alphaSprite;

        public Sprite2D? AdditiveSprite { get; } = additiveSprite;

        public ShaderMaterial? GlowMaterial { get; } = glowMaterial;

        public double AgeSeconds
        {
            get;
            set;
        }
    }
}
