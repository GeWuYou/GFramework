// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Vfx.Text;

/// <summary>
///     基于 <see cref="Control" /> 的世界空间飘字 HUD 图层宿主：
///     适用于需要将飘字挂载到 UI <see cref="CanvasLayer" /> / <see cref="Control" /> 层级并自动避让 HUD 面板矩形的场景，
///     共享 <see cref="FloatingNumberAggregator" /> 与 <see cref="GodotWorldTextOverlay" /> 的投影、弹性弹出与描边算法。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Invokes live Godot Control and CanvasItem.DrawString rendering APIs.")]
public partial class GodotWorldTextControlLayer : Control
{
    private readonly FloatingNumberAggregator _aggregator;

    /// <summary>使用默认聚合器初始化 Control 飘字图层。</summary>
    public GodotWorldTextControlLayer()
        : this(new FloatingNumberAggregator())
    {
    }

    /// <summary>使用指定飘字聚合器初始化 Control 飘字图层。</summary>
    /// <param name="aggregator">飘字数值聚合器。</param>
    public GodotWorldTextControlLayer(FloatingNumberAggregator aggregator)
    {
        _aggregator = aggregator ?? throw new ArgumentNullException(nameof(aggregator));
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>获取底层飘字数值聚合器。</summary>
    public FloatingNumberAggregator Aggregator => _aggregator;

    /// <summary>获取或设置绘制飘字使用的字体；为空时回退至 <see cref="ThemeDB.FallbackFont" />。</summary>
    public Font? Font
    {
        get;
        set;
    }

    /// <summary>获取或设置基准字号（像素，默认 <c>18</c>）。</summary>
    public int BaseFontSize { get; set; } = 18;

    /// <summary>获取或设置是否绘制文字阴影（默认 <see langword="true" />）。</summary>
    public bool DrawShadow { get; set; } = true;

    /// <summary>获取或设置是否启用原生 <c>CanvasItem.DrawStringOutline</c> 描边（默认 <see langword="true" />）。</summary>
    public bool UseStringOutline { get; set; } = true;

    /// <summary>获取或设置原生描边像素宽度（默认 <c>2</c>）。</summary>
    public int OutlineSizePx { get; set; } = 2;

    /// <summary>获取或设置是否启用 4 向回退描边（仅在未启用原生描边时生效）。</summary>
    public bool DrawOutline
    {
        get;
        set;
    }

    /// <summary>获取或设置 4 向描边厚度（像素，默认 <c>1.5f</c>）。</summary>
    public float OutlineThicknessPx { get; set; } = 1.5f;

    /// <summary>获取或设置描边颜色。</summary>
    public Color OutlineColor { get; set; } = new(0f, 0f, 0f, 0.90f);

    /// <summary>获取或设置是否启用生成初期弹性过冲缩放曲线（默认 <see langword="true" />）。</summary>
    public bool EnablePopOvershoot { get; set; } = true;

    /// <summary>获取或设置弹性弹出起始缩放倍率（默认 <c>0.65f</c>）。</summary>
    public float PopStartScale { get; set; } = 0.65f;

    /// <summary>获取或设置弹性弹出峰值缩放倍率（默认 <c>1.35f</c>）。</summary>
    public float PopOvershootPeakScale { get; set; } = 1.35f;

    /// <summary>获取或设置弹性弹出占总寿命的归一化时长比例（默认 <c>0.22f</c>）。</summary>
    public float PopDurationNormalized { get; set; } = 0.22f;

    /// <summary>获取或设置是否在 <see cref="_Process" /> 中自动推进飘字寿命与位移（默认 <see langword="true" />）。</summary>
    public bool AutoUpdate { get; set; } = true;

    /// <summary>获取或设置是否允许显示飘字（默认 <see langword="true" />）。</summary>
    public bool ShowNumbers { get; set; } = true;

    /// <summary>获取或设置需要避让的屏幕空间 HUD 矩形集合。</summary>
    public IReadOnlyList<Rect2> HudAvoidRects { get; set; } = [];

    /// <summary>获取或设置避让 HUD 矩形时附加的安全边距（像素，默认 <c>6f</c>）。</summary>
    public float HudAvoidPaddingPx { get; set; } = 6f;

    /// <summary>获取或设置可选的视口夹取矩形；为空时默认使用当前控件的可见矩形。</summary>
    public Rect2? ViewportClampRect
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置可选的世界画布变换提供器（例如 <c>() =&gt; worldViewport.GetCanvasTransform()</c>）；
    ///     为空时自动从当前 <see cref="Node.GetViewport" /> 读取 <see cref="Viewport.GetCanvasTransform" />。
    /// </summary>
    public Func<Transform2D>? WorldCanvasTransformProvider
    {
        get;
        set;
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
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

    /// <summary>按外部时钟增量推进飘字聚合器并在必要时请求重绘。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    public void Step(double deltaSeconds)
    {
        Step(deltaSeconds, GodotUiMotion.GlobalReducedMotion);
    }

    /// <summary>按外部时钟增量与显式减少动态标志推进飘字聚合器并在必要时请求重绘。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <param name="reducedMotion">是否以减少动态模式推进。</param>
    public void Step(double deltaSeconds, bool reducedMotion)
    {
        var hadEntries = _aggregator.Count > 0;
        _aggregator.Update(deltaSeconds, reducedMotion);
        if (hadEntries || _aggregator.Count > 0)
        {
            QueueRedraw();
        }
    }

    /// <summary>单精度外部时钟推进便捷重载。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    public void Update(float deltaSeconds)
    {
        Step(deltaSeconds);
    }

    /// <summary>
    ///     计算用于抵消当前控件画布全局变换（<see cref="CanvasItem.GetGlobalTransformWithCanvas" />）的绘制矩阵（纯托管静态方法，便于单元测试），
    ///     使投影后的视口像素坐标直接在 1:1 视口坐标系下渲染，避免重复叠加父级 HUD 控件平移/缩放或世界画布相机变换。
    /// </summary>
    /// <param name="globalTransformWithCanvas">控件当前的画布全局变换矩阵。</param>
    /// <returns>
    ///     非奇异时返回 <paramref name="globalTransformWithCanvas" /> 的仿射逆矩阵；
    ///     若变换矩阵包含非有限分量或行列式接近零（奇异变换），则安全回退为 <see cref="Transform2D.Identity" />。
    /// </returns>
    public static Transform2D ComputeViewportSpaceDrawTransform(Transform2D globalTransformWithCanvas)
    {
        if (!float.IsFinite(globalTransformWithCanvas.X.X) ||
            !float.IsFinite(globalTransformWithCanvas.X.Y) ||
            !float.IsFinite(globalTransformWithCanvas.Y.X) ||
            !float.IsFinite(globalTransformWithCanvas.Y.Y) ||
            !float.IsFinite(globalTransformWithCanvas.Origin.X) ||
            !float.IsFinite(globalTransformWithCanvas.Origin.Y))
        {
            return Transform2D.Identity;
        }

        var determinant = (globalTransformWithCanvas.X.X * globalTransformWithCanvas.Y.Y) -
                          (globalTransformWithCanvas.X.Y * globalTransformWithCanvas.Y.X);
        if (!float.IsFinite(determinant) || MathF.Abs(determinant) <= 1e-6f)
        {
            return Transform2D.Identity;
        }

        return globalTransformWithCanvas.AffineInverse();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (!ShowNumbers || _aggregator.Count == 0)
        {
            return;
        }

        var font = Font ?? ThemeDB.FallbackFont;
        if (font is null)
        {
            return;
        }

        var canvasTransform = WorldCanvasTransformProvider is not null
            ? WorldCanvasTransformProvider()
            : GetViewport()?.GetCanvasTransform() ?? Transform2D.Identity;
        var clampBounds = ViewportClampRect ?? (GetViewport()?.GetVisibleRect() ?? new Rect2(Vector2.Zero, Size));
        var stringOutlineSize = GodotWorldTextOverlay.ResolveStringOutlineSize(
            UseStringOutline,
            OutlineSizePx,
            OutlineThicknessPx);

        Span<Vector2> outlineOffsets = stackalloc Vector2[4];
        if (stringOutlineSize <= 0 && DrawOutline)
        {
            GodotWorldTextOverlay.GetFourWayOutlineOffsets(OutlineThicknessPx, outlineOffsets);
        }

        // 抵消当前 Control 及其父级 HUD/世界画布的全局变换，使投影后的视口像素坐标以 1:1 比例准确绘制。
        DrawSetTransformMatrix(ComputeViewportSpaceDrawTransform(GetGlobalTransformWithCanvas()));
        try
        {
            var count = _aggregator.Count;
            for (var i = 0; i < count; i++)
            {
                DrawControlEntry(font, _aggregator.GetSnapshotAt(i), canvasTransform, clampBounds, stringOutlineSize, outlineOffsets);
            }
        }
        finally
        {
            DrawSetTransformMatrix(Transform2D.Identity);
        }
    }

    private void DrawControlEntry(
        Font font,
        in FloatingTextSnapshot entry,
        Transform2D canvasTransform,
        Rect2 clampBounds,
        int stringOutlineSize,
        ReadOnlySpan<Vector2> outlineOffsets)
    {
        if (string.IsNullOrEmpty(entry.DisplayText))
        {
            return;
        }

        var popMultiplier = GodotWorldTextOverlay.ResolveSnapshotPopScale(
            in entry,
            EnablePopOvershoot,
            PopStartScale,
            PopOvershootPeakScale,
            PopDurationNormalized,
            GodotUiMotion.GlobalReducedMotion);
        var fontSize = Math.Clamp(
            (int)MathF.Round(BaseFontSize * entry.Scale * popMultiplier, MidpointRounding.AwayFromZero),
            8,
            96);
        var screenCenter = GodotWorldTextOverlay.ProjectWorldToCrispScreen(entry.WorldPosition, canvasTransform);
        var measuredSize = font.GetStringSize(entry.DisplayText, HorizontalAlignment.Left, width: -1f, fontSize);
        var drawPos = GodotWorldTextOverlay.ComputeCenteredDrawOrigin(screenCenter, measuredSize.X);
        var hasValidClamp = clampBounds.Size.X > 0f && clampBounds.Size.Y > 0f;
        if (HudAvoidRects.Count > 0 || hasValidClamp)
        {
            drawPos = GodotWorldTextOverlay.NudgeBaselineOriginOutsideAvoidRects(
                drawPos,
                measuredSize,
                HudAvoidRects,
                hasValidClamp ? clampBounds : null,
                HudAvoidPaddingPx);
        }

        drawPos = new Vector2(
            MathF.Round(drawPos.X, MidpointRounding.AwayFromZero),
            MathF.Round(drawPos.Y, MidpointRounding.AwayFromZero));

        DrawControlEntryWithResolvedOutline(font, drawPos, in entry, fontSize, stringOutlineSize, outlineOffsets);
    }

    private void DrawControlEntryWithResolvedOutline(
        Font font,
        Vector2 drawPos,
        in FloatingTextSnapshot entry,
        int fontSize,
        int defaultStringOutlineSize,
        ReadOnlySpan<Vector2> defaultOutlineOffsets)
    {
        var (entryStringOutlineSize, entryDrawOutline, entryOutlineThickness, entryOutlineColor) =
            GodotWorldTextOverlay.ResolveSnapshotOutlineStyle(
                in entry,
                UseStringOutline,
                OutlineSizePx,
                DrawOutline,
                OutlineThicknessPx,
                OutlineColor);
        Span<Vector2> customOffsets = stackalloc Vector2[4];
        var useCustomOffsets = entryStringOutlineSize <= 0 &&
            entryDrawOutline &&
            (defaultStringOutlineSize > 0 || !DrawOutline || MathF.Abs(entryOutlineThickness - OutlineThicknessPx) > 0.001f);
        if (useCustomOffsets)
        {
            GodotWorldTextOverlay.GetFourWayOutlineOffsets(entryOutlineThickness, customOffsets);
        }

        GodotWorldTextOverlay.DrawStyledSnapshotText(
            this,
            font,
            drawPos,
            in entry,
            fontSize,
            DrawShadow,
            entryStringOutlineSize,
            entryDrawOutline,
            useCustomOffsets ? customOffsets : defaultOutlineOffsets,
            entryOutlineColor);
    }
}
