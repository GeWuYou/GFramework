// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Linq;
using GFramework.Godot.Vfx.Shaders;
using Godot;
using GodotArray = Godot.Collections.Array;
using NumericsVector2 = System.Numerics.Vector2;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     薄 Godot 4.8 分层立绘渲染适配控件：将纯托管 <see cref="PortraitRigSpec" /> 与 <see cref="LayeredMeshDeformer" />
///     驱动至按深度排列的 <see cref="Polygon2D" /> 网格节点，并支持无障碍减少动态、静态底图模式与扫光着色器调制。
/// </summary>
public partial class GodotLayeredPortrait2D : Control
{
    private readonly List<LayerBinding> _layers = [];
    private Node2D? _stage;
    private double _phase;

    /// <summary>
    ///     获取或设置是否启用无障碍减少动态模式（启用时锁定在静态默认位姿并隐藏闭眼层）。
    /// </summary>
    public bool ReducedMotion
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置是否强制展示静态原始底图位姿（启用时锁定在静态默认位姿并隐藏闭眼层）。
    /// </summary>
    public bool ShowStaticMaster
    {
        get; set;
    }

    /// <summary>
    ///     获取或设置是否暂停相位推进（暂停时保持当前相位画面不变）。
    /// </summary>
    public bool Paused
    {
        get; set;
    }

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
        }
    }

    /// <summary>
    ///     获取当前已装配的分层立绘骨架规范；未装配时为 <see langword="null" />。
    /// </summary>
    public PortraitRigSpec? Rig
    {
        get; private set;
    }

    /// <summary>
    ///     依据立绘骨架规范与图层纹理映射表重新构建所有 <see cref="Polygon2D" /> 网格节点，并立即求值首帧位姿。
    /// </summary>
    /// <param name="spec">已定义的分层立绘骨架规范。</param>
    /// <param name="textures">按图层 <see cref="PortraitLayerSpec.Id" /> 或 <see cref="PortraitLayerSpec.TexturePath" /> 索引的纹理集合。</param>
    /// <exception cref="ArgumentNullException"><paramref name="spec" /> 或 <paramref name="textures" /> 为空时抛出。</exception>
    /// <exception cref="KeyNotFoundException">任一图层无法在 <paramref name="textures" /> 中解析到非空纹理时抛出。</exception>
    public void Configure(PortraitRigSpec spec, IReadOnlyDictionary<string, Texture2D> textures)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(textures);
        spec.Validate(nameof(spec));

        ClearStage();

        var stage = new Node2D { Name = "PortraitStage" };
        AddChild(stage);
        _stage = stage;
        Rig = spec;
        _phase = 0.0d;

        var orderedLayers = spec.Layers.OrderBy(static layer => layer.ZDepth).ToArray();
        for (var i = 0; i < orderedLayers.Length; i++)
        {
            var layer = orderedLayers[i];
            var texture = ResolveLayerTexture(layer, textures);
            var binding = CreateLayerBinding(spec, layer, texture);
            stage.AddChild(binding.PolygonNode);
            _layers.Add(binding);
        }

        UpdateStageTransform();
        ApplyPose(useStaticPose: ReducedMotion || ShowStaticMaster);
    }

    /// <summary>
    ///     按给定时间步长推进循环相位，并刷新全部图层网格顶点、透明度调制与扫光着色器相位。
    /// </summary>
    /// <param name="deltaSeconds">帧间隔时间（秒）。</param>
    public void Advance(double deltaSeconds)
    {
        if (Rig is null || _layers.Count == 0)
        {
            return;
        }

        if (ReducedMotion || ShowStaticMaster)
        {
            _phase = 0.0d;
            ApplyPose(useStaticPose: true);
            return;
        }

        if (!Paused && double.IsFinite(deltaSeconds) && deltaSeconds != 0.0d)
        {
            Phase = _phase + (deltaSeconds / Rig.LoopDurationSeconds);
        }

        ApplyPose(useStaticPose: false);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (Rig is not null)
        {
            Advance(delta);
        }
    }

    /// <inheritdoc />
    public override void _Notification(int what)
    {
        base._Notification(what);
        if (what == NotificationResized)
        {
            UpdateStageTransform();
        }
    }

    private void ClearStage()
    {
        for (var i = 0; i < _layers.Count; i++)
        {
            var polygon = _layers[i].PolygonNode;
            if (GodotObject.IsInstanceValid(polygon))
            {
                polygon.GetParent()?.RemoveChild(polygon);
                polygon.QueueFree();
            }
        }

        _layers.Clear();

        if (_stage is not null && GodotObject.IsInstanceValid(_stage))
        {
            _stage.GetParent()?.RemoveChild(_stage);
            _stage.QueueFree();
        }

        _stage = null;
        Rig = null;
    }

    private static Texture2D ResolveLayerTexture(PortraitLayerSpec layer, IReadOnlyDictionary<string, Texture2D> textures)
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

    private static LayerBinding CreateLayerBinding(PortraitRigSpec rig, PortraitLayerSpec layer, Texture2D texture)
    {
        var restGrid = LayeredMeshDeformer.BuildRestGrid(layer.Bounds, rig.GridCols, rig.GridRows);
        var texSize = texture.GetSize();
        var vertexCount = restGrid.RestPositions.Length;
        var uvs = new Vector2[vertexCount];
        for (var i = 0; i < vertexCount; i++)
        {
            uvs[i] = new Vector2(restGrid.Uvs[i].X * texSize.X, restGrid.Uvs[i].Y * texSize.Y);
        }

        var polygons = new GodotArray();
        var indices = restGrid.Indices;
        for (var i = 0; i < indices.Length; i += 3)
        {
            polygons.Add(new[] { indices[i], indices[i + 1], indices[i + 2] });
        }

        var polygonNode = new Polygon2D
        {
            Name = layer.Id,
            Texture = texture,
            UV = uvs,
            Polygons = polygons,
        };

        var glintMaterial = ConfigureLayerMaterial(polygonNode, layer);
        return new LayerBinding(
            layer,
            restGrid,
            polygonNode,
            glintMaterial,
            new NumericsVector2[vertexCount],
            new Vector2[vertexCount]);
    }

    private static ShaderMaterial? ConfigureLayerMaterial(Polygon2D polygonNode, PortraitLayerSpec layer)
    {
        if (layer.Glint is { } glint)
        {
            var glintMaterial = GodotVisualShaders.CreatePortraitGlintMaterial();
            glintMaterial.SetShaderParameter("glint_strength", glint.Strength);
            glintMaterial.SetShaderParameter("glint_phase", 0f);
            glintMaterial.SetShaderParameter("glint_dark_boost", glint.DarkBoost);
            glintMaterial.SetShaderParameter("glint_dir", new Vector2(glint.DirX, glint.DirY));
            glintMaterial.SetShaderParameter("glint_sweep_start", glint.SweepStart);
            glintMaterial.SetShaderParameter("glint_sweep_span", glint.SweepSpan);
            polygonNode.Material = glintMaterial;
            return glintMaterial;
        }

        if (layer.Kind == PortraitLayerKind.Glow)
        {
            polygonNode.Material = new CanvasItemMaterial
            {
                BlendMode = CanvasItemMaterial.BlendModeEnum.Add,
            };
        }

        return null;
    }

    private void UpdateStageTransform()
    {
        if (Rig is null || _stage is null || !GodotObject.IsInstanceValid(_stage))
        {
            return;
        }

        var targetSize = Size;
        if (targetSize.X <= 0f || targetSize.Y <= 0f)
        {
            _stage.Position = Vector2.Zero;
            _stage.Scale = Vector2.One;
            return;
        }

        var scale = MathF.Min(targetSize.X / Rig.CanvasWidth, targetSize.Y / Rig.CanvasHeight);
        var fittedWidth = Rig.CanvasWidth * scale;
        var fittedHeight = Rig.CanvasHeight * scale;
        _stage.Scale = new Vector2(scale, scale);
        _stage.Position = new Vector2((targetSize.X - fittedWidth) * 0.5f, (targetSize.Y - fittedHeight) * 0.5f);
    }

    private void ApplyPose(bool useStaticPose)
    {
        if (Rig is null)
        {
            return;
        }

        var width = (float)Rig.CanvasWidth;
        var height = (float)Rig.CanvasHeight;

        for (var i = 0; i < _layers.Count; i++)
        {
            var binding = _layers[i];
            if (!GodotObject.IsInstanceValid(binding.PolygonNode))
            {
                continue;
            }

            UpdateLayerGeometry(binding, width, height, useStaticPose);
            UpdateLayerModulate(binding, Rig.LoopDurationSeconds, useStaticPose);
            UpdateLayerGlint(binding, useStaticPose);
        }
    }

    private void UpdateLayerGeometry(LayerBinding binding, float width, float height, bool useStaticPose)
    {
        var canvasVertices = binding.ScratchCanvas;
        if (useStaticPose)
        {
            var rest = binding.RestGrid.RestPositions;
            for (var i = 0; i < rest.Length; i++)
            {
                canvasVertices[i] = new Vector2(rest[i].X * width, rest[i].Y * height);
            }
        }
        else
        {
            var normalized = binding.ScratchNormalized;
            LayeredMeshDeformer.EvaluateVertices(binding.Spec, binding.RestGrid, _phase, normalized);
            for (var i = 0; i < normalized.Length; i++)
            {
                canvasVertices[i] = new Vector2(normalized[i].X * width, normalized[i].Y * height);
            }
        }

        binding.PolygonNode.Polygon = canvasVertices;
    }

    private void UpdateLayerModulate(LayerBinding binding, double loopDurationSeconds, bool useStaticPose)
    {
        var spec = binding.Spec;
        var alpha = spec.Opacity;

        if (spec.Blink is { } blink)
        {
            alpha *= useStaticPose
                ? 0f
                : LayeredMeshDeformer.EvaluateBlinkAlpha(blink, _phase, loopDurationSeconds);
        }
        else if (spec.Kind == PortraitLayerKind.Blink && useStaticPose)
        {
            alpha = 0f;
        }

        if (spec.Pulse is { } pulse)
        {
            alpha *= useStaticPose
                ? pulse.MaxOpacity
                : LayeredMeshDeformer.EvaluatePulseOpacity(pulse, _phase);
        }

        var modulate = binding.PolygonNode.Modulate;
        modulate.A = Math.Clamp(alpha, 0f, 1f);
        binding.PolygonNode.Modulate = modulate;
    }

    private void UpdateLayerGlint(LayerBinding binding, bool useStaticPose)
    {
        if (binding.GlintMaterial is null || binding.Spec.Glint is not { } glint)
        {
            return;
        }

        if (useStaticPose)
        {
            binding.GlintMaterial.SetShaderParameter("glint_strength", 0f);
            binding.GlintMaterial.SetShaderParameter("glint_phase", 0f);
            return;
        }

        var glintPhase = (_phase * glint.PeriodMult) + glint.PhaseOffset;
        glintPhase -= Math.Floor(glintPhase);
        binding.GlintMaterial.SetShaderParameter("glint_strength", glint.Strength);
        binding.GlintMaterial.SetShaderParameter("glint_phase", (float)glintPhase);
    }

    private sealed class LayerBinding(
        PortraitLayerSpec spec,
        PortraitRestGrid restGrid,
        Polygon2D polygonNode,
        ShaderMaterial? glintMaterial,
        NumericsVector2[] scratchNormalized,
        Vector2[] scratchCanvas)
    {
        public PortraitLayerSpec Spec { get; } = spec;

        public PortraitRestGrid RestGrid { get; } = restGrid;

        public Polygon2D PolygonNode { get; } = polygonNode;

        public ShaderMaterial? GlintMaterial { get; } = glintMaterial;

        public NumericsVector2[] ScratchNormalized { get; } = scratchNormalized;

        public Vector2[] ScratchCanvas { get; } = scratchCanvas;
    }
}
