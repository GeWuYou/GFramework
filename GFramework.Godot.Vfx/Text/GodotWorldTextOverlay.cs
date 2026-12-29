// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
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

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        var hadEntries = _aggregator.Entries.Count > 0;
        _aggregator.Update(delta, GodotUiMotion.GlobalReducedMotion);
        if (hadEntries || _aggregator.Entries.Count > 0)
        {
            QueueRedraw();
        }
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (!ShowNumbers || _aggregator.Entries.Count == 0)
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

        Span<Vector2> outlineOffsets = stackalloc Vector2[4];
        if (DrawOutline)
        {
            GetFourWayOutlineOffsets(OutlineThicknessPx, outlineOffsets);
        }

        var entries = _aggregator.Entries;
        for (var i = 0; i < entries.Count; i++)
        {
            DrawEntry(font, entries[i], useScreenProjection, canvasTransform, outlineOffsets);
        }

        if (useScreenProjection)
        {
            DrawSetTransformMatrix(Transform2D.Identity);
        }
    }

    private void DrawEntry(
        Font font,
        FloatingTextEntry entry,
        bool useScreenProjection,
        Transform2D canvasTransform,
        ReadOnlySpan<Vector2> outlineOffsets)
    {
        if (string.IsNullOrEmpty(entry.DisplayText))
        {
            return;
        }

        var fontSize = Math.Clamp((int)MathF.Round(BaseFontSize * entry.Scale, MidpointRounding.AwayFromZero), 8, 96);
        var centerPos = useScreenProjection
            ? ProjectWorldToCrispScreen(entry.WorldPosition, canvasTransform)
            : ToLocal(entry.WorldPosition);
        var measuredWidth = font.GetStringSize(entry.DisplayText, HorizontalAlignment.Left, width: -1f, fontSize).X;
        var drawPos = ComputeCenteredDrawOrigin(centerPos, measuredWidth);
        if (useScreenProjection)
        {
            drawPos = new Vector2(
                MathF.Round(drawPos.X, MidpointRounding.AwayFromZero),
                MathF.Round(drawPos.Y, MidpointRounding.AwayFromZero));
        }

        var alpha = entry.Alpha;
        if (DrawShadow)
        {
            DrawString(
                font,
                drawPos + new Vector2(1.5f, 1.5f),
                entry.DisplayText,
                HorizontalAlignment.Left,
                width: -1f,
                fontSize,
                new Color(0f, 0f, 0f, 0.78f * alpha));
        }

        if (DrawOutline)
        {
            var outlineCol = new Color(OutlineColor.R, OutlineColor.G, OutlineColor.B, OutlineColor.A * alpha);
            for (var o = 0; o < outlineOffsets.Length; o++)
            {
                DrawString(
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
        DrawString(font, drawPos, entry.DisplayText, HorizontalAlignment.Left, width: -1f, fontSize, fg);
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
