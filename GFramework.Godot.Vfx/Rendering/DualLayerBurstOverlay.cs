// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using GFramework.Godot.UI;
using GFramework.Godot.Vfx.Pooling;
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

    /// <summary>获取当前处于活跃播放状态的爆发特效数量。</summary>
    public int ActiveBurstCount => _activeBursts.Count;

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
        if (_alphaPool is null || _additivePool is null)
        {
            return false;
        }

        Sprite2D? alphaSprite = null;
        Sprite2D? additiveSprite = null;
        if (spec.AlphaTexture is not null)
        {
            alphaSprite = _alphaPool.Acquire(spec.AlphaTexture, spec.Position, visible: true);
            if (alphaSprite is null)
            {
                return false;
            }
        }

        if (spec.AdditiveTexture is not null)
        {
            additiveSprite = _additivePool.Acquire(spec.AdditiveTexture, spec.Position, visible: true);
            if (additiveSprite is null)
            {
                if (alphaSprite is not null)
                {
                    _alphaPool.Release(alphaSprite);
                }

                return false;
            }

            additiveSprite.Material = _additiveMaterial;
        }

        var burst = new ActiveBurst(spec, alphaSprite, additiveSprite);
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
        if (_activeBursts.Count == 0 || !double.IsFinite(delta) || delta <= 0.0)
        {
            return;
        }

        var reducedMotion = GodotUiMotion.GlobalReducedMotion;
        for (var i = _activeBursts.Count - 1; i >= 0; i--)
        {
            var burst = _activeBursts[i];
            burst.AgeSeconds += delta;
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

    private void ReleaseBurst(ActiveBurst burst)
    {
        if (burst.AlphaSprite is not null)
        {
            _alphaPool?.Release(burst.AlphaSprite);
        }

        if (burst.AdditiveSprite is not null)
        {
            _additivePool?.Release(burst.AdditiveSprite);
        }
    }

    private static void ApplySample(ActiveBurst burst, DualLayerBurstSample sample)
    {
        var spec = burst.Spec;
        if (burst.AlphaSprite is not null && GodotObject.IsInstanceValid(burst.AlphaSprite))
        {
            burst.AlphaSprite.Position = spec.Position;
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
            burst.AdditiveSprite.Position = spec.Position;
            burst.AdditiveSprite.Rotation = spec.RotationRadians;
            burst.AdditiveSprite.Scale = new Vector2(sample.AdditiveScale, sample.AdditiveScale);
            burst.AdditiveSprite.Modulate = new Color(
                spec.AdditiveColor.R,
                spec.AdditiveColor.G,
                spec.AdditiveColor.B,
                spec.AdditiveColor.A * sample.AdditiveOpacity);
        }
    }

    private sealed class ActiveBurst(DualLayerBurstSpec spec, Sprite2D? alphaSprite, Sprite2D? additiveSprite)
    {
        public DualLayerBurstSpec Spec { get; } = spec;

        public Sprite2D? AlphaSprite { get; } = alphaSprite;

        public Sprite2D? AdditiveSprite { get; } = additiveSprite;

        public double AgeSeconds
        {
            get;
            set;
        }
    }
}
