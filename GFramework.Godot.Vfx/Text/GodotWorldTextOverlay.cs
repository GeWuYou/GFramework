// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Vfx.Text;

/// <summary>
///     轻量级世界空间飘字渲染覆盖节点（<see cref="Node2D" />）：
///     使用单个 <see cref="CanvasItem._Draw" /> 批量绘制 <see cref="FloatingNumberAggregator" /> 中的全部活跃飘字，
///     支持屏幕空间像素对齐清晰投影与 4 向描边绘制，零子节点创建与销毁开销，
///     并自动尊重 <see cref="GodotUiMotion.GlobalReducedMotion" />。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Invokes live Godot CanvasItem.DrawString rendering APIs.")]
public partial class GodotWorldTextOverlay : Node2D
{
    private readonly FloatingNumberAggregator _aggregator;

    /// <summary>使用默认聚合器配置初始化世界空间飘字覆盖节点。</summary>
    public GodotWorldTextOverlay()
        : this(new FloatingNumberAggregator())
    {
    }

    /// <summary>使用指定飘字聚合器初始化覆盖节点。</summary>
    /// <param name="aggregator">飘字数值聚合器。</param>
    public GodotWorldTextOverlay(FloatingNumberAggregator aggregator)
    {
        _aggregator = aggregator ?? throw new ArgumentNullException(nameof(aggregator));
        ZIndex = 100;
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

    /// <summary>获取或设置是否绘制文字阴影以提升战场对比度（默认 <see langword="true" />）。</summary>
    public bool DrawShadow { get; set; } = true;

    /// <summary>获取或设置是否绘制 4 向（上下左右）轮廓描边以在复杂背景上保持清晰可读（默认 <see langword="false" />）。</summary>
    public bool DrawOutline
    {
        get;
        set;
    }

    /// <summary>获取或设置 4 向轮廓描边偏移厚度（像素，默认 <c>1.5f</c>）。</summary>
    public float OutlineThicknessPx { get; set; } = 1.5f;

    /// <summary>获取或设置 4 向轮廓描边颜色（默认高对比深黑）。</summary>
    public Color OutlineColor { get; set; } = new(0f, 0f, 0f, 0.90f);

    /// <summary>
    ///     获取或设置是否将世界坐标投影至整数对齐的 1:1 屏幕像素空间绘制（默认 <see langword="false" />），
    ///     启用后可避免相机缩放导致的字体模糊与亚像素抖动。
    /// </summary>
    public bool UseScreenSpaceProjection
    {
        get;
        set;
    }

    /// <summary>获取或设置是否允许显示飘字（可绑定至 <c>AccessibilitySettings.ShowDamageNumbers</c>，默认 <see langword="true" />）。</summary>
    public bool ShowNumbers { get; set; } = true;

    /// <summary>
    ///     获取或设置是否在 <see cref="_Process" /> 中自动推进飘字寿命与位移（默认 <see langword="true" />）；
    ///     设为 <see langword="false" /> 时可由外部确定性时钟显式调用 <see cref="Step(double)" /> 或 <see cref="Update(float)" /> 驱动。
    /// </summary>
    public bool AutoUpdate { get; set; } = true;

    /// <summary>
    ///     获取或设置是否使用 Godot 原生 <c>CanvasItem.DrawStringOutline</c> 绘制文字描边（默认 <see langword="false" />）；
    ///     当 <see cref="OutlineSizePx" /> 为正数时也会自动启用原生描边。
    /// </summary>
    public bool UseStringOutline
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置原生 <c>CanvasItem.DrawStringOutline</c> 描边像素尺寸（默认 <c>0</c> 表示未显式指定；
    ///     大于 <c>0</c> 时优先于 4 向手动描边启用单次原生描边绘制）。
    /// </summary>
    public int OutlineSizePx
    {
        get;
        set;
    }

    /// <summary>获取或设置是否在飘字生成初期启用弹性过冲缩放曲线（默认 <see langword="false" /> 以保持既有字号行为）。</summary>
    public bool EnablePopOvershoot
    {
        get;
        set;
    }

    /// <summary>获取或设置弹性过冲弹出动画的起始缩放倍率（默认 <c>0.65f</c>）。</summary>
    public float PopStartScale { get; set; } = 0.65f;

    /// <summary>获取或设置弹性过冲弹出动画的峰值缩放倍率（默认 <c>1.35f</c>）。</summary>
    public float PopOvershootPeakScale { get; set; } = 1.35f;

    /// <summary>获取或设置弹性过冲弹出阶段占总寿命的归一化时长比例（默认 <c>0.22f</c>）。</summary>
    public float PopDurationNormalized { get; set; } = 0.22f;

    /// <summary>
    ///     获取或设置屏幕空间 HUD 避让矩形列表（例如血条、小地图或技能栏区域）；
    ///     启用 <see cref="UseScreenSpaceProjection" /> 且列表非空时自动将重叠飘字推离 HUD 区域。
    /// </summary>
    public IReadOnlyList<Rect2> HudAvoidRects { get; set; } = [];

    /// <summary>获取或设置飘字避让 HUD 矩形时额外保留的外边距像素（默认 <c>6f</c>）。</summary>
    public float HudAvoidPaddingPx { get; set; } = 6f;

    /// <summary>获取或设置可选的屏幕空间夹取边界矩形；避让 HUD 后确保飘字仍留在视口可见范围内。</summary>
    public Rect2? ViewportClampRect
    {
        get;
        set;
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

    /// <summary>按外部时钟增量推进飘字聚合器并在存在活跃/刚过期条目时请求重绘。</summary>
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

    /// <summary>单精度外部时钟推进便捷重载（转发至 <see cref="Step(double)" />）。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    public void Update(float deltaSeconds)
    {
        Step(deltaSeconds);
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

        var useScreenProjection = UseScreenSpaceProjection;
        var canvasTransform = Transform2D.Identity;
        if (useScreenProjection)
        {
            canvasTransform = GetCanvasTransform();
            // 抵消当前节点与相机画布变换，使后续 DrawString 在 1:1 屏幕像素坐标系下渲染。
            DrawSetTransformMatrix(GlobalTransform.AffineInverse() * canvasTransform.AffineInverse());
        }

        var stringOutlineSize = ResolveStringOutlineSize(UseStringOutline, OutlineSizePx, OutlineThicknessPx);
        Span<Vector2> outlineOffsets = stackalloc Vector2[4];
        if (stringOutlineSize <= 0 && DrawOutline)
        {
            GetFourWayOutlineOffsets(OutlineThicknessPx, outlineOffsets);
        }

        var count = _aggregator.Count;
        for (var i = 0; i < count; i++)
        {
            DrawEntry(font, _aggregator.GetSnapshotAt(i), useScreenProjection, canvasTransform, stringOutlineSize, outlineOffsets);
        }

        if (useScreenProjection)
        {
            DrawSetTransformMatrix(Transform2D.Identity);
        }
    }

    private void DrawEntry(
        Font font,
        in FloatingTextSnapshot entry,
        bool useScreenProjection,
        Transform2D canvasTransform,
        int stringOutlineSize,
        ReadOnlySpan<Vector2> outlineOffsets)
    {
        if (string.IsNullOrEmpty(entry.DisplayText))
        {
            return;
        }

        var popMultiplier = ResolveSnapshotPopScale(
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
        var centerPos = useScreenProjection
            ? ProjectWorldToCrispScreen(entry.WorldPosition, canvasTransform)
            : ToLocal(entry.WorldPosition);
        var measuredSize = font.GetStringSize(entry.DisplayText, HorizontalAlignment.Left, width: -1f, fontSize);
        var drawPos = ComputeCenteredDrawOrigin(centerPos, measuredSize.X);
        if (useScreenProjection)
        {
            if (HudAvoidRects.Count > 0 || ViewportClampRect.HasValue)
            {
                drawPos = NudgeBaselineOriginOutsideAvoidRects(
                    drawPos,
                    measuredSize,
                    HudAvoidRects,
                    ViewportClampRect,
                    HudAvoidPaddingPx);
            }

            drawPos = new Vector2(
                MathF.Round(drawPos.X, MidpointRounding.AwayFromZero),
                MathF.Round(drawPos.Y, MidpointRounding.AwayFromZero));
        }

        DrawEntryWithResolvedOutline(font, drawPos, in entry, fontSize, stringOutlineSize, outlineOffsets);
    }

    private void DrawEntryWithResolvedOutline(
        Font font,
        Vector2 drawPos,
        in FloatingTextSnapshot entry,
        int fontSize,
        int defaultStringOutlineSize,
        ReadOnlySpan<Vector2> defaultOutlineOffsets)
    {
        var (entryStringOutlineSize, entryDrawOutline, entryOutlineThickness, entryOutlineColor) = ResolveSnapshotOutlineStyle(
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
            GetFourWayOutlineOffsets(entryOutlineThickness, customOffsets);
        }

        DrawStyledSnapshotText(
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

    /// <summary>基于零分配 <see cref="FloatingTextSnapshot" /> 解析本帧弹出缩放系数。</summary>
    internal static float ResolveSnapshotPopScale(
        in FloatingTextSnapshot entry,
        bool defaultEnablePopOvershoot,
        float defaultStartScale = 0.65f,
        float defaultPeakScale = 1.35f,
        float defaultPopDurationNormalized = 0.22f,
        bool reducedMotion = false)
    {
        var style = entry.StyleOverride;
        var enabled = style.EnablePopOvershoot ?? defaultEnablePopOvershoot;
        if (!enabled)
        {
            return 1f;
        }

        return EvaluateOvershootPopScale(
            entry.NormalizedAge,
            style.PopStartScale ?? defaultStartScale,
            style.PopOvershootPeakScale ?? defaultPeakScale,
            style.PopDurationNormalized ?? defaultPopDurationNormalized,
            reducedMotion);
    }

    /// <summary>基于零分配 <see cref="FloatingTextSnapshot" /> 解析本帧描边配置。</summary>
    internal static (int StringOutlineSize, bool DrawFourWayOutline, float OutlineThicknessPx, Color OutlineColor) ResolveSnapshotOutlineStyle(
        in FloatingTextSnapshot entry,
        bool defaultUseStringOutline,
        int defaultOutlineSizePx,
        bool defaultDrawOutline,
        float defaultOutlineThicknessPx,
        Color defaultOutlineColor)
    {
        var style = entry.StyleOverride;
        var useStringOutline = style.UseStringOutline ?? defaultUseStringOutline;
        var outlineSizePx = style.OutlineSizePx ?? defaultOutlineSizePx;
        var drawOutline = style.DrawOutline ?? defaultDrawOutline;
        var thicknessPx = style.OutlineThicknessPx ?? defaultOutlineThicknessPx;
        var outlineColor = style.OutlineColor ?? defaultOutlineColor;
        var resolvedStringOutline = style.OutlineSizePx.HasValue && style.OutlineSizePx.Value <= 0 && style.UseStringOutline != true
            ? 0
            : ResolveStringOutlineSize(useStringOutline, outlineSizePx, thicknessPx);
        return (resolvedStringOutline, drawOutline, thicknessPx, outlineColor);
    }

    /// <summary>基于零分配 <see cref="FloatingTextSnapshot" /> 绘制单条带描边与阴影的飘字。</summary>
    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot CanvasItem.DrawString and DrawStringOutline rendering APIs.")]
    internal static void DrawStyledSnapshotText(
        CanvasItem target,
        Font font,
        Vector2 drawPos,
        in FloatingTextSnapshot entry,
        int fontSize,
        bool drawShadow,
        int stringOutlineSize,
        bool drawFourWayOutline,
        ReadOnlySpan<Vector2> outlineOffsets,
        Color outlineColor)
    {
        var alpha = entry.Alpha;
        if (drawShadow)
        {
            target.DrawString(
                font,
                drawPos + new Vector2(1.5f, 1.5f),
                entry.DisplayText,
                HorizontalAlignment.Left,
                width: -1f,
                fontSize,
                new Color(0f, 0f, 0f, 0.78f * alpha));
        }

        if (stringOutlineSize > 0)
        {
            var outlineCol = new Color(outlineColor.R, outlineColor.G, outlineColor.B, outlineColor.A * alpha);
            target.DrawStringOutline(
                font,
                drawPos,
                entry.DisplayText,
                HorizontalAlignment.Left,
                width: -1f,
                fontSize,
                stringOutlineSize,
                outlineCol);
        }
        else if (drawFourWayOutline)
        {
            var outlineCol = new Color(outlineColor.R, outlineColor.G, outlineColor.B, outlineColor.A * alpha);
            for (var o = 0; o < outlineOffsets.Length; o++)
            {
                target.DrawString(
                    font,
                    drawPos + outlineOffsets[o],
                    entry.DisplayText,
                    HorizontalAlignment.Left,
                    width: -1f,
                    fontSize,
                    outlineCol);
            }
        }

        var fg = new Color(entry.Color.R, entry.Color.G, entry.Color.B, entry.Color.A * alpha);
        target.DrawString(font, drawPos, entry.DisplayText, HorizontalAlignment.Left, width: -1f, fontSize, fg);
    }

    /// <summary>
    ///     结合单条飘字的可选弹性过冲覆写与覆盖层默认参数，计算本帧生效的缩放倍率（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="entry">飘字条目。</param>
    /// <param name="defaultEnablePopOvershoot">覆盖层默认是否启用弹性过冲。</param>
    /// <param name="defaultStartScale">覆盖层默认起始缩放倍率。</param>
    /// <param name="defaultPeakScale">覆盖层默认峰值缩放倍率。</param>
    /// <param name="defaultPopDurationNormalized">覆盖层默认弹出归一化时长。</param>
    /// <param name="reducedMotion">是否处于无障碍减少动态模式。</param>
    /// <returns>生效的弹出缩放系数。</returns>
    public static float ResolveEntryPopScale(
        FloatingTextEntry entry,
        bool defaultEnablePopOvershoot,
        float defaultStartScale = 0.65f,
        float defaultPeakScale = 1.35f,
        float defaultPopDurationNormalized = 0.22f,
        bool reducedMotion = false)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var enabled = entry.EnablePopOvershoot ?? defaultEnablePopOvershoot;
        if (!enabled)
        {
            return 1f;
        }

        return EvaluateOvershootPopScale(
            entry.NormalizedAge,
            entry.PopStartScale ?? defaultStartScale,
            entry.PopOvershootPeakScale ?? defaultPeakScale,
            entry.PopDurationNormalized ?? defaultPopDurationNormalized,
            reducedMotion);
    }

    /// <summary>
    ///     结合单条飘字的可选描边覆写与覆盖层默认参数，解析本条目最终生效的原生描边与 4 向描边配置（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="entry">飘字条目。</param>
    /// <param name="defaultUseStringOutline">覆盖层默认是否启用原生描边。</param>
    /// <param name="defaultOutlineSizePx">覆盖层默认原生描边像素尺寸。</param>
    /// <param name="defaultDrawOutline">覆盖层默认是否启用 4 向描边。</param>
    /// <param name="defaultOutlineThicknessPx">覆盖层默认 4 向描边厚度。</param>
    /// <param name="defaultOutlineColor">覆盖层默认描边颜色。</param>
    /// <returns>解析后的原生描边像素宽、4 向描边开关、4 向厚度与描边颜色。</returns>
    public static (int StringOutlineSize, bool DrawFourWayOutline, float OutlineThicknessPx, Color OutlineColor) ResolveEntryOutlineStyle(
        FloatingTextEntry entry,
        bool defaultUseStringOutline,
        int defaultOutlineSizePx,
        bool defaultDrawOutline,
        float defaultOutlineThicknessPx,
        Color defaultOutlineColor)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var useStringOutline = entry.UseStringOutline ?? defaultUseStringOutline;
        var outlineSizePx = entry.OutlineSizePx ?? defaultOutlineSizePx;
        var drawOutline = entry.DrawOutline ?? defaultDrawOutline;
        var thicknessPx = entry.OutlineThicknessPx ?? defaultOutlineThicknessPx;
        var outlineColor = entry.OutlineColor ?? defaultOutlineColor;
        var resolvedStringOutline = entry.OutlineSizePx.HasValue && entry.OutlineSizePx.Value <= 0 && entry.UseStringOutline != true
            ? 0
            : ResolveStringOutlineSize(useStringOutline, outlineSizePx, thicknessPx);
        return (resolvedStringOutline, drawOutline, thicknessPx, outlineColor);
    }

    /// <summary>
    ///     在指定 <see cref="CanvasItem" /> 上绘制带阴影、原生描边或 4 向描边的单条飘字（供 <see cref="GodotWorldTextControlLayer" /> 复用）。
    /// </summary>
    /// <param name="target">目标画布绘制节点。</param>
    /// <param name="font">字体资源。</param>
    /// <param name="drawPos">基线左端绘制坐标。</param>
    /// <param name="entry">飘字条目。</param>
    /// <param name="fontSize">最终像素字号。</param>
    /// <param name="drawShadow">是否绘制阴影。</param>
    /// <param name="stringOutlineSize">原生 <c>CanvasItem.DrawStringOutline</c> 尺寸（大于 0 时启用）。</param>
    /// <param name="drawFourWayOutline">是否启用 4 向回退描边。</param>
    /// <param name="outlineOffsets">4 向描边偏移切片。</param>
    /// <param name="outlineColor">描边颜色。</param>
    [ExcludeFromCodeCoverage(Justification = "Invokes live Godot CanvasItem.DrawString and DrawStringOutline rendering APIs.")]
    internal static void DrawStyledEntryText(
        CanvasItem target,
        Font font,
        Vector2 drawPos,
        FloatingTextEntry entry,
        int fontSize,
        bool drawShadow,
        int stringOutlineSize,
        bool drawFourWayOutline,
        ReadOnlySpan<Vector2> outlineOffsets,
        Color outlineColor)
    {
        var alpha = entry.Alpha;
        if (drawShadow)
        {
            target.DrawString(
                font,
                drawPos + new Vector2(1.5f, 1.5f),
                entry.DisplayText,
                HorizontalAlignment.Left,
                width: -1f,
                fontSize,
                new Color(0f, 0f, 0f, 0.78f * alpha));
        }

        if (stringOutlineSize > 0)
        {
            var outlineCol = new Color(outlineColor.R, outlineColor.G, outlineColor.B, outlineColor.A * alpha);
            target.DrawStringOutline(
                font,
                drawPos,
                entry.DisplayText,
                HorizontalAlignment.Left,
                width: -1f,
                fontSize,
                stringOutlineSize,
                outlineCol);
        }
        else if (drawFourWayOutline)
        {
            var outlineCol = new Color(outlineColor.R, outlineColor.G, outlineColor.B, outlineColor.A * alpha);
            for (var o = 0; o < outlineOffsets.Length; o++)
            {
                target.DrawString(
                    font,
                    drawPos + outlineOffsets[o],
                    entry.DisplayText,
                    HorizontalAlignment.Left,
                    width: -1f,
                    fontSize,
                    outlineCol);
            }
        }

        var fg = new Color(entry.Color.R, entry.Color.G, entry.Color.B, entry.Color.A * alpha);
        target.DrawString(font, drawPos, entry.DisplayText, HorizontalAlignment.Left, width: -1f, fontSize, fg);
    }

    /// <summary>
    ///     解析最终生效的原生 <c>CanvasItem.DrawStringOutline</c> 描边像素大小（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="useStringOutline">是否显式开启原生描边。</param>
    /// <param name="outlineSizePx">显式配置的原生描边像素大小。</param>
    /// <param name="fallbackThicknessPx">当开启 <paramref name="useStringOutline" /> 且未指定 <paramref name="outlineSizePx" /> 时的回退厚度。</param>
    /// <returns>大于 <c>0</c> 表示启用原生描边的整数像素宽度；<c>0</c> 表示未启用原生描边。</returns>
    public static int ResolveStringOutlineSize(bool useStringOutline, int outlineSizePx, float fallbackThicknessPx)
    {
        if (outlineSizePx > 0)
        {
            return Math.Clamp(outlineSizePx, 1, 32);
        }

        if (!useStringOutline)
        {
            return 0;
        }

        var fallback = float.IsFinite(fallbackThicknessPx) && fallbackThicknessPx > 0f
            ? (int)MathF.Round(fallbackThicknessPx, MidpointRounding.AwayFromZero)
            : 2;
        return Math.Clamp(fallback, 1, 32);
    }

    /// <summary>
    ///     计算飘字生成初期的弹性过冲弹出缩放倍率（纯托管静态方法，便于单元测试）：
    ///     前 45% 弹出时长由 <paramref name="startScale" /> 缓出跃升至 <paramref name="peakScale" />，
    ///     后 55% 平滑回落并稳定至 <c>1.0f</c>；开启 <paramref name="reducedMotion" /> 时恒定返回 <c>1.0f</c>。
    /// </summary>
    /// <param name="normalizedAge">归一化存活进度（<c>[0, 1]</c>）。</param>
    /// <param name="startScale">起始缩放倍率（默认 <c>0.65f</c>）。</param>
    /// <param name="peakScale">过冲峰值缩放倍率（默认 <c>1.35f</c>）。</param>
    /// <param name="popDurationNormalized">弹出动画占总寿命的归一化时长（默认 <c>0.22f</c>）。</param>
    /// <param name="reducedMotion">是否启用无障碍减少动态。</param>
    /// <returns>当前帧应乘算的缩放系数。</returns>
    public static float EvaluateOvershootPopScale(
        float normalizedAge,
        float startScale = 0.65f,
        float peakScale = 1.35f,
        float popDurationNormalized = 0.22f,
        bool reducedMotion = false)
    {
        if (reducedMotion ||
            !float.IsFinite(normalizedAge) ||
            !float.IsFinite(popDurationNormalized) ||
            popDurationNormalized <= 0f)
        {
            return 1f;
        }

        var clampedAge = Math.Clamp(normalizedAge, 0f, 1f);
        var duration = Math.Clamp(popDurationNormalized, 0.01f, 1f);
        if (clampedAge >= duration)
        {
            return 1f;
        }

        var safeStart = float.IsFinite(startScale) && startScale > 0.05f ? startScale : 0.65f;
        var safePeak = float.IsFinite(peakScale) && peakScale >= 1f ? peakScale : 1.35f;
        var phase = clampedAge / duration;
        const float riseSplit = 0.45f;

        if (phase <= riseSplit)
        {
            var u = phase / riseSplit;
            var eased = 1f - ((1f - u) * (1f - u));
            return safeStart + ((safePeak - safeStart) * eased);
        }

        var settle = (phase - riseSplit) / (1f - riseSplit);
        var settleEased = 1f - ((1f - settle) * (1f - settle));
        return safePeak + ((1f - safePeak) * settleEased);
    }

    /// <summary>
    ///     将屏幕空间文本包围盒沿最小位移方向推离所有重叠的 HUD 避让矩形，并可选夹取至视口边界内（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="textRect">待放置的文本外接矩形（左上角 + 宽高）。</param>
    /// <param name="avoidRects">需要避让的 HUD 矩形集合。</param>
    /// <param name="clampBounds">可选外层视口可见矩形边界。</param>
    /// <param name="paddingPx">离开避让矩形时额外保留的安全边距（像素，默认 <c>6f</c>）。</param>
    /// <returns>调整后的文本外接矩形。</returns>
    public static Rect2 NudgeOutsideAvoidRects(
        Rect2 textRect,
        IReadOnlyList<Rect2>? avoidRects,
        Rect2? clampBounds = null,
        float paddingPx = 6f)
    {
        var pad = float.IsFinite(paddingPx) && paddingPx >= 0f ? paddingPx : 6f;
        var current = textRect;

        if (avoidRects is { Count: > 0 })
        {
            for (var i = 0; i < avoidRects.Count; i++)
            {
                var obstacle = avoidRects[i];
                if (obstacle.Size.X <= 0f || obstacle.Size.Y <= 0f)
                {
                    continue;
                }

                var expanded = obstacle.Grow(pad);
                if (!current.Intersects(expanded))
                {
                    continue;
                }

                current = PushRectOutByMinimumDelta(current, expanded, clampBounds);
            }
        }

        return clampBounds is { } bounds ? ClampRectInsideBounds(current, bounds) : current;
    }

    /// <summary>
    ///     将基于基线左端坐标的文本通过 <see cref="NudgeOutsideAvoidRects" /> 推离 HUD 避让矩形并返回调整后的基线左端坐标（纯托管静态方法）。
    /// </summary>
    /// <param name="baselineOrigin">文本基线左端坐标。</param>
    /// <param name="measuredSize">字体测量得到的文本宽高。</param>
    /// <param name="avoidRects">HUD 避让矩形集合。</param>
    /// <param name="clampBounds">可选视口夹取边界。</param>
    /// <param name="paddingPx">避让外边距（像素）。</param>
    /// <returns>调整后的基线左端坐标。</returns>
    public static Vector2 NudgeBaselineOriginOutsideAvoidRects(
        Vector2 baselineOrigin,
        Vector2 measuredSize,
        IReadOnlyList<Rect2>? avoidRects,
        Rect2? clampBounds = null,
        float paddingPx = 6f)
    {
        var width = float.IsFinite(measuredSize.X) && measuredSize.X > 0f ? measuredSize.X : 1f;
        var height = float.IsFinite(measuredSize.Y) && measuredSize.Y > 0f ? measuredSize.Y : 16f;
        var box = new Rect2(baselineOrigin.X, baselineOrigin.Y - height, width, height);
        var nudged = NudgeOutsideAvoidRects(box, avoidRects, clampBounds, paddingPx);
        return new Vector2(nudged.Position.X, nudged.Position.Y + height);
    }

    private static Rect2 PushRectOutByMinimumDelta(Rect2 rect, Rect2 obstacle, Rect2? clampBounds)
    {
        var pushUp = new Vector2(0f, obstacle.Position.Y - rect.End.Y);
        var pushDown = new Vector2(0f, obstacle.End.Y - rect.Position.Y);
        var pushLeft = new Vector2(obstacle.Position.X - rect.End.X, 0f);
        var pushRight = new Vector2(obstacle.End.X - rect.Position.X, 0f);

        Span<Vector2> candidates = [pushUp, pushDown, pushLeft, pushRight];
        var best = rect;
        var bestScore = float.PositiveInfinity;

        for (var i = 0; i < candidates.Length; i++)
        {
            var moved = new Rect2(rect.Position + candidates[i], rect.Size);
            var clamped = clampBounds is { } bounds ? ClampRectInsideBounds(moved, bounds) : moved;
            var stillOverlaps = clamped.Intersects(obstacle);
            var distance = (clamped.Position - rect.Position).Length();
            var score = stillOverlaps ? distance + 100000f : distance;
            if (score < bestScore)
            {
                bestScore = score;
                best = clamped;
            }
        }

        return best;
    }

    private static Rect2 ClampRectInsideBounds(Rect2 rect, Rect2 bounds)
    {
        if (bounds.Size.X <= 0f || bounds.Size.Y <= 0f)
        {
            return rect;
        }

        var maxX = MathF.Max(bounds.Position.X, bounds.End.X - rect.Size.X);
        var maxY = MathF.Max(bounds.Position.Y, bounds.End.Y - rect.Size.Y);
        var x = Math.Clamp(rect.Position.X, bounds.Position.X, maxX);
        var y = Math.Clamp(rect.Position.Y, bounds.Position.Y, maxY);
        return new Rect2(x, y, rect.Size.X, rect.Size.Y);
    }

    /// <summary>
    ///     使用指定画布变换将世界坐标投影为整数对齐的屏幕像素坐标（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="worldPosition">世界坐标。</param>
    /// <param name="canvasTransform">当前视口画布变换矩阵。</param>
    /// <returns>四舍五入至整像素的屏幕坐标。</returns>
    public static Vector2 ProjectWorldToCrispScreen(Vector2 worldPosition, Transform2D canvasTransform)
    {
        var projected = canvasTransform * worldPosition;
        return new Vector2(
            MathF.Round(projected.X, MidpointRounding.AwayFromZero),
            MathF.Round(projected.Y, MidpointRounding.AwayFromZero));
    }

    /// <summary>
    ///     生成 4 向（左、右、上、下）描边绘制偏移向量并写入 <paramref name="destination" />（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="thicknessPx">描边厚度（像素；非正或非有限值夹取为 <c>1f</c>）。</param>
    /// <param name="destination">长度至少为 4 的输出偏移切片。</param>
    /// <exception cref="ArgumentException"><paramref name="destination" /> 长度小于 4 时抛出。</exception>
    public static void GetFourWayOutlineOffsets(float thicknessPx, Span<Vector2> destination)
    {
        if (destination.Length < 4)
        {
            throw new ArgumentException("Destination span must have length at least 4.", nameof(destination));
        }

        var t = float.IsFinite(thicknessPx) && thicknessPx > 0f ? thicknessPx : 1f;
        destination[0] = new Vector2(-t, 0f);
        destination[1] = new Vector2(t, 0f);
        destination[2] = new Vector2(0f, -t);
        destination[3] = new Vector2(0f, t);
    }

    /// <summary>
    ///     依据测量得到的文本宽度计算使文本水平居中于 <paramref name="centerPosition" /> 的基线左端绘制坐标。
    /// </summary>
    /// <param name="centerPosition">期望文本水平对齐的中心点坐标。</param>
    /// <param name="measuredWidth">由字体测量得到的渲染宽度（像素）。</param>
    /// <returns>供 <c>CanvasItem.DrawString</c> 使用的水平居中起始坐标。</returns>
    internal static Vector2 ComputeCenteredDrawOrigin(Vector2 centerPosition, float measuredWidth)
    {
        if (!float.IsFinite(measuredWidth) || measuredWidth <= 0f)
        {
            return centerPosition;
        }

        return new Vector2(centerPosition.X - (measuredWidth * 0.5f), centerPosition.Y);
    }
}
