// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading;
using GFramework.Godot.Vfx.Shaders;
using Godot;
using GodotArray = Godot.Collections.Array;
using NumericsVector2 = System.Numerics.Vector2;

namespace GFramework.Godot.Vfx.Portraits;

/// <summary>
///     薄 Godot 4.8 分层立绘渲染适配控件：将纯托管 <see cref="PortraitRigSpec" /> 与 <see cref="LayeredMeshDeformer" />
///     驱动至按深度排列的 <see cref="Polygon2D" /> 网格节点，并支持无障碍减少动态、静态底图模式与扫光着色器调制。
/// </summary>
/// <remarks>
///     <para>
///         <strong>线程与材质所有权：</strong>本控件及其内部复用的实例级加法混合材质（<see cref="CanvasItemMaterial" />）
///         仅允许在 Godot 主线程访问（跨线程调用将抛出 <see cref="InvalidOperationException" />）。
///         不再持有进程级静态原生材质，避免引擎关闭时触发 Godot 原生资源泄漏告警；
///         节点离开场景树或释放时自动解除并释放内部材质，重新入树时按需重建。
///     </para>
/// </remarks>
public partial class GodotLayeredPortrait2D : Control
{
    private readonly PortraitStageController _controller = new();
    private readonly List<LayerBinding> _layers = [];
    private CanvasItemMaterial? _additiveMaterial;
    private Node2D? _stage;
    private int _ownerThreadId = System.Environment.CurrentManagedThreadId;

    /// <summary>
    ///     获取或设置是否启用无障碍减少动态模式（启用时锁定在静态默认位姿并隐藏闭眼层）。
    /// </summary>
    public bool ReducedMotion
    {
        get => _controller.ReducedMotion;
        set => _controller.ReducedMotion = value;
    }

    /// <summary>
    ///     获取或设置是否强制展示静态原始底图位姿（启用时锁定在静态默认位姿并隐藏闭眼层）。
    /// </summary>
    public bool ShowStaticMaster
    {
        get => _controller.ShowStaticMaster;
        set => _controller.ShowStaticMaster = value;
    }

    /// <summary>
    ///     获取或设置是否暂停相位推进（暂停时保持当前相位画面不变）。
    /// </summary>
    public bool Paused
    {
        get => _controller.Paused;
        set => _controller.Paused = value;
    }

    /// <summary>
    ///     获取或设置当前归一化循环相位（自动环绕至 <c>[0, 1)</c>）。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">赋予非有限数值时抛出。</exception>
    public double Phase
    {
        get => _controller.Phase;
        set => _controller.Phase = value;
    }

    /// <summary>
    ///     获取当前已装配的分层立绘骨架规范；未装配时为 <see langword="null" />。
    /// </summary>
    public PortraitRigSpec? Rig => _controller.Rig;

    /// <summary>
    ///     依据立绘骨架规范与图层纹理映射表重新构建所有 <see cref="Polygon2D" /> 网格节点，并立即求值首帧位姿。
    ///     若任一图层纹理缺失或校验失败，则在销毁现有舞台前抛出异常，保证当前立绘不受破坏。
    /// </summary>
    /// <param name="spec">已定义的分层立绘骨架规范。</param>
    /// <param name="textures">按图层 <see cref="PortraitLayerSpec.Id" /> 或 <see cref="PortraitLayerSpec.TexturePath" /> 索引的纹理集合。</param>
    /// <exception cref="ArgumentNullException"><paramref name="spec" /> 或 <paramref name="textures" /> 为空时抛出。</exception>
    /// <exception cref="KeyNotFoundException">任一图层无法在 <paramref name="textures" /> 中解析到非空纹理时抛出。</exception>
    public void Configure(PortraitRigSpec spec, IReadOnlyDictionary<string, Texture2D> textures)
    {
        EnsureMainThread();
        var prepared = PortraitStageController.PrepareLayers(spec, textures);

        ClearStage();

        var stage = new Node2D { Name = "PortraitStage" };
        AddChild(stage);
        _stage = stage;
        _controller.CommitRig(spec);

        for (var i = 0; i < prepared.Length; i++)
        {
            var binding = CreateLayerBinding(spec, prepared[i]);
            stage.AddChild(binding.PolygonNode);
            _layers.Add(binding);
        }

        UpdateStageTransform();
        var useStaticPose = _controller.UseStaticPose;
        ApplyPose(useStaticPose);
        _controller.MarkPoseApplied(useStaticPose);
    }

    /// <summary>
    ///     按给定时间步长推进循环相位，并仅在位姿变化时刷新全部图层网格顶点、透明度调制与扫光着色器相位。
    /// </summary>
    /// <param name="deltaSeconds">帧间隔时间（秒）。</param>
    public void Advance(double deltaSeconds)
    {
        EnsureMainThread();
        if (_layers.Count == 0 || !_controller.TryAdvanceIfDirty(deltaSeconds, out var useStaticPose))
        {
            return;
        }

        ApplyPose(useStaticPose);
    }

    /// <inheritdoc />
    public override void _EnterTree()
    {
        Volatile.Write(ref _ownerThreadId, System.Environment.CurrentManagedThreadId);
        RebindAdditiveMaterialsIfNeeded();
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        Volatile.Write(ref _ownerThreadId, System.Environment.CurrentManagedThreadId);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        ReleaseAdditiveMaterial();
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
        else if (what == NotificationPredelete)
        {
            ReleaseAdditiveMaterial();
        }
    }

    /// <summary>
    ///     校验当前调用线程是否与控件所属主线程一致（纯托管可测试辅助）。
    /// </summary>
    /// <param name="ownerThreadId">控件所属托管主线程 ID。</param>
    /// <param name="currentThreadId">当前调用托管线程 ID。</param>
    /// <exception cref="InvalidOperationException">在非主线程访问立绘节点时抛出。</exception>
    internal static void ValidateMainThreadAccess(int ownerThreadId, int currentThreadId)
    {
        if (ownerThreadId != 0 && currentThreadId != ownerThreadId)
        {
            throw new InvalidOperationException(
                "GodotLayeredPortrait2D must only be accessed on the Godot main thread.");
        }
    }

    private void EnsureMainThread()
    {
        ValidateMainThreadAccess(Volatile.Read(ref _ownerThreadId), System.Environment.CurrentManagedThreadId);
    }

    private void ClearStage()
    {
        for (var i = 0; i < _layers.Count; i++)
        {
            var polygon = _layers[i].PolygonNode;
            if (GodotObject.IsInstanceValid(polygon))
            {
                polygon.Material = null;
                polygon.GetParent()?.RemoveChild(polygon);
                polygon.QueueFree();
            }
        }

        _layers.Clear();
        ReleaseAdditiveMaterial();

        if (_stage is not null && GodotObject.IsInstanceValid(_stage))
        {
            _stage.GetParent()?.RemoveChild(_stage);
            _stage.QueueFree();
        }

        _stage = null;
        _controller.Clear();
    }

    private LayerBinding CreateLayerBinding(
        PortraitRigSpec rig,
        PortraitStageController.PreparedLayer<Texture2D> prepared)
    {
        var layer = prepared.Spec;
        var restGrid = LayeredMeshDeformer.BuildRestGrid(layer.Bounds, rig.GridCols, rig.GridRows);
        var texSize = prepared.Texture.GetSize();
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
            Texture = prepared.Texture,
            UV = uvs,
            Polygons = polygons,
        };

        var glintMaterial = ConfigureLayerMaterial(polygonNode, layer, prepared.MaterialKind);
        return new LayerBinding(
            layer,
            prepared.DeformSpec,
            restGrid,
            polygonNode,
            prepared.MaterialKind,
            glintMaterial,
            new NumericsVector2[vertexCount],
            new Vector2[vertexCount]);
    }

    private ShaderMaterial? ConfigureLayerMaterial(
        Polygon2D polygonNode,
        PortraitLayerSpec layer,
        PortraitStageController.LayerMaterialKind materialKind)
    {
        if (materialKind is PortraitStageController.LayerMaterialKind.Glint or
            PortraitStageController.LayerMaterialKind.GlintAdditive &&
            layer.Glint is { } glint)
        {
            var glintMaterial = materialKind == PortraitStageController.LayerMaterialKind.GlintAdditive
                ? GodotVisualShaders.CreatePortraitGlintAdditiveMaterial()
                : GodotVisualShaders.CreatePortraitGlintMaterial();
            glintMaterial.SetShaderParameter(CachedNames.GlintStrength, glint.Strength);
            glintMaterial.SetShaderParameter(CachedNames.GlintPhase, 0f);
            glintMaterial.SetShaderParameter(CachedNames.GlintDarkBoost, glint.DarkBoost);
            glintMaterial.SetShaderParameter(CachedNames.GlintDir, new Vector2(glint.DirX, glint.DirY));
            glintMaterial.SetShaderParameter(CachedNames.GlintSweepStart, glint.SweepStart);
            glintMaterial.SetShaderParameter(CachedNames.GlintSweepSpan, glint.SweepSpan);
            polygonNode.Material = glintMaterial;
            return glintMaterial;
        }

        if (materialKind == PortraitStageController.LayerMaterialKind.Additive)
        {
            polygonNode.Material = GetOrCreateAdditiveMaterial();
        }

        return null;
    }

    private CanvasItemMaterial GetOrCreateAdditiveMaterial()
    {
        EnsureMainThread();
        if (_additiveMaterial is null || !GodotObject.IsInstanceValid(_additiveMaterial))
        {
            _additiveMaterial = new CanvasItemMaterial
            {
                BlendMode = CanvasItemMaterial.BlendModeEnum.Add,
            };
        }

        return _additiveMaterial;
    }

    private void RebindAdditiveMaterialsIfNeeded()
    {
        for (var i = 0; i < _layers.Count; i++)
        {
            var binding = _layers[i];
            if (binding.MaterialKind == PortraitStageController.LayerMaterialKind.Additive &&
                GodotObject.IsInstanceValid(binding.PolygonNode) &&
                binding.PolygonNode.Material is null)
            {
                binding.PolygonNode.Material = GetOrCreateAdditiveMaterial();
            }
        }
    }

    private void ReleaseAdditiveMaterial()
    {
        for (var i = 0; i < _layers.Count; i++)
        {
            var binding = _layers[i];
            if (binding.MaterialKind == PortraitStageController.LayerMaterialKind.Additive &&
                GodotObject.IsInstanceValid(binding.PolygonNode))
            {
                binding.PolygonNode.Material = null;
            }
        }

        var material = _additiveMaterial;
        _additiveMaterial = null;
        if (material is not null && GodotObject.IsInstanceValid(material))
        {
            material.Dispose();
        }
    }

    private void UpdateStageTransform()
    {
        if (Rig is null || _stage is null || !GodotObject.IsInstanceValid(_stage))
        {
            return;
        }

        var transform = PortraitStageController.ComputeStageFitTransform(
            Size.X,
            Size.Y,
            Rig.CanvasWidth,
            Rig.CanvasHeight);
        _stage.Scale = new Vector2(transform.Scale, transform.Scale);
        _stage.Position = new Vector2(transform.OffsetX, transform.OffsetY);
    }

    private void ApplyPose(bool useStaticPose)
    {
        if (Rig is null)
        {
            return;
        }

        var width = (float)Rig.CanvasWidth;
        var height = (float)Rig.CanvasHeight;
        var aspectRatio = width / height;

        for (var i = 0; i < _layers.Count; i++)
        {
            var binding = _layers[i];
            if (!GodotObject.IsInstanceValid(binding.PolygonNode))
            {
                continue;
            }

            UpdateLayerGeometry(binding, width, height, aspectRatio, useStaticPose);
            UpdateLayerModulate(binding, Rig.LoopDurationSeconds, useStaticPose);
            UpdateLayerGlint(binding, useStaticPose);
        }
    }

    private void UpdateLayerGeometry(
        LayerBinding binding,
        float width,
        float height,
        float aspectRatio,
        bool useStaticPose)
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
            LayeredMeshDeformer.EvaluateVertices(binding.DeformSpec, binding.RestGrid, Phase, normalized, aspectRatio);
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
                : LayeredMeshDeformer.EvaluateBlinkAlpha(blink, Phase, loopDurationSeconds);
        }
        else if (spec.Kind == PortraitLayerKind.Blink && useStaticPose)
        {
            alpha = 0f;
        }

        if (spec.Pulse is { } pulse)
        {
            alpha *= useStaticPose
                ? pulse.MaxOpacity
                : LayeredMeshDeformer.EvaluatePulseOpacity(pulse, Phase);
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
            binding.GlintMaterial.SetShaderParameter(CachedNames.GlintStrength, 0f);
            binding.GlintMaterial.SetShaderParameter(CachedNames.GlintPhase, 0f);
            return;
        }

        var glintPhase = (Phase * glint.PeriodMult) + glint.PhaseOffset;
        glintPhase -= Math.Floor(glintPhase);
        binding.GlintMaterial.SetShaderParameter(CachedNames.GlintStrength, glint.Strength);
        binding.GlintMaterial.SetShaderParameter(CachedNames.GlintPhase, (float)glintPhase);
    }

    private static class CachedNames
    {
        /// <summary>扫光强度着色器参数名。</summary>
        public static readonly StringName GlintStrength = new("glint_strength");

        /// <summary>扫光相位着色器参数名。</summary>
        public static readonly StringName GlintPhase = new("glint_phase");

        /// <summary>扫光暗部增益着色器参数名。</summary>
        public static readonly StringName GlintDarkBoost = new("glint_dark_boost");

        /// <summary>扫光方向着色器参数名。</summary>
        public static readonly StringName GlintDir = new("glint_dir");

        /// <summary>扫光起始偏移着色器参数名。</summary>
        public static readonly StringName GlintSweepStart = new("glint_sweep_start");

        /// <summary>扫光跨度着色器参数名。</summary>
        public static readonly StringName GlintSweepSpan = new("glint_sweep_span");
    }

    private sealed class LayerBinding(
        PortraitLayerSpec spec,
        PortraitLayerSpec deformSpec,
        PortraitRestGrid restGrid,
        Polygon2D polygonNode,
        PortraitStageController.LayerMaterialKind materialKind,
        ShaderMaterial? glintMaterial,
        NumericsVector2[] scratchNormalized,
        Vector2[] scratchCanvas)
    {
        /// <summary>获取图层原始配置规范。</summary>
        public PortraitLayerSpec Spec { get; } = spec;

        /// <summary>获取用于网格形变求值的图层规范。</summary>
        public PortraitLayerSpec DeformSpec { get; } = deformSpec;

        /// <summary>获取图层静止网格拓扑数据。</summary>
        public PortraitRestGrid RestGrid { get; } = restGrid;

        /// <summary>获取绑定到场景树的 <see cref="Polygon2D" /> 节点。</summary>
        public Polygon2D PolygonNode { get; } = polygonNode;

        /// <summary>获取图层所采用的材质类别。</summary>
        public PortraitStageController.LayerMaterialKind MaterialKind { get; } = materialKind;

        /// <summary>获取可选的扫光着色器材质。</summary>
        public ShaderMaterial? GlintMaterial { get; } = glintMaterial;

        /// <summary>获取复用的归一化形变顶点暂存缓冲区。</summary>
        public NumericsVector2[] ScratchNormalized { get; } = scratchNormalized;

        /// <summary>获取复用的画布像素顶点暂存缓冲区。</summary>
        public Vector2[] ScratchCanvas { get; } = scratchCanvas;
    }
}
