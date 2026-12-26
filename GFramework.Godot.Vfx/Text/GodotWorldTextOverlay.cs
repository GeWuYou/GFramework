// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Godot.UI;
using Godot;

namespace GFramework.Godot.Vfx.Text;

/// <summary>
///     轻量级世界空间飘字渲染覆盖节点（<see cref="Node2D" />）：
///     使用单个 <see cref="CanvasItem._Draw" /> 批量绘制 <see cref="FloatingNumberAggregator" /> 中的全部活跃飘字，
///     零子节点创建与销毁开销，并自动尊重 <see cref="GodotUiMotion.GlobalReducedMotion" />。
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
        _aggregator = aggregator ?? throw new System.ArgumentNullException(nameof(aggregator));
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

    /// <summary>获取或设置是否绘制文字阴影描边以提升战场对比度（默认 <see langword="true" />）。</summary>
    public bool DrawShadow { get; set; } = true;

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

        var entries = _aggregator.Entries;
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            if (string.IsNullOrEmpty(entry.DisplayText))
            {
                continue;
            }

            var fontSize = System.Math.Clamp((int)System.MathF.Round(BaseFontSize * entry.Scale, System.MidpointRounding.AwayFromZero), 8, 96);
            var centerPos = ToLocal(entry.WorldPosition);
            var measuredWidth = font.GetStringSize(entry.DisplayText, HorizontalAlignment.Left, width: -1f, fontSize).X;
            var drawPos = ComputeCenteredDrawOrigin(centerPos, measuredWidth);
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

            var fg = new Color(entry.Color.R, entry.Color.G, entry.Color.B, entry.Color.A * alpha);
            DrawString(font, drawPos, entry.DisplayText, HorizontalAlignment.Left, width: -1f, fontSize, fg);
        }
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
