// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Godot;

namespace GFramework.Godot.Vfx.Text;

/// <summary>
///     单条世界空间飘字的弹性过冲与描边样式覆写参数；任一属性为 <see langword="null" /> 时继承覆盖层全局默认设置。
/// </summary>
public readonly record struct FloatingTextStyleOverride
{
    /// <summary>获取或设置是否启用生成初期弹性过冲缩放曲线。</summary>
    public bool? EnablePopOvershoot
    {
        get;
        init;
    }

    /// <summary>获取或设置弹性过冲起始缩放倍率。</summary>
    public float? PopStartScale
    {
        get;
        init;
    }

    /// <summary>获取或设置弹性过冲峰值缩放倍率。</summary>
    public float? PopOvershootPeakScale
    {
        get;
        init;
    }

    /// <summary>获取或设置弹性过冲占总寿命的归一化时长比例。</summary>
    public float? PopDurationNormalized
    {
        get;
        init;
    }

    /// <summary>获取或设置是否使用 Godot 原生 <c>CanvasItem.DrawStringOutline</c> 绘制描边。</summary>
    public bool? UseStringOutline
    {
        get;
        init;
    }

    /// <summary>获取或设置原生描边像素尺寸（<c>0</c> 可显式关闭原生描边，正数表示像素宽度）。</summary>
    public int? OutlineSizePx
    {
        get;
        init;
    }

    /// <summary>获取或设置是否启用 4 向回退轮廓描边。</summary>
    public bool? DrawOutline
    {
        get;
        init;
    }

    /// <summary>获取或设置 4 向轮廓描边偏移厚度（像素）。</summary>
    public float? OutlineThicknessPx
    {
        get;
        init;
    }

    /// <summary>获取或设置文字轮廓描边颜色。</summary>
    public Color? OutlineColor
    {
        get;
        init;
    }
}
