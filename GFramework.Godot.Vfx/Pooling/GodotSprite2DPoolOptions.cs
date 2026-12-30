// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using Godot;

namespace GFramework.Godot.Vfx.Pooling;

/// <summary>
///     配置 <see cref="GodotSprite2DPool" /> 的容量、精灵工厂、材质/图集区域保留策略与借出/归还生命周期钩子。
/// </summary>
public sealed class GodotSprite2DPoolOptions
{
    private int _maxCapacity = 64;

    /// <summary>获取或设置对象池允许同时存在的最大实例容量（至少为 1，默认 <c>64</c>）。</summary>
    public int MaxCapacity
    {
        get => _maxCapacity;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            _maxCapacity = value;
        }
    }

    /// <summary>获取或设置可选自定义 <see cref="Sprite2D" /> 创建工厂；为空时默认创建空白 <see cref="Sprite2D" />。</summary>
    public Func<Sprite2D>? Factory
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置在借出与归还空闲复位时是否保留节点上的 <see cref="CanvasItem.Material" />（默认 <see langword="false" />，
    ///     设为 <see langword="true" /> 时可避免工厂预设的共享材质或每精灵 <see cref="ShaderMaterial" /> 被自动清空）。
    /// </summary>
    public bool PreserveMaterial
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置在借出与归还空闲复位时是否保留节点上的 <see cref="Sprite2D.RegionEnabled" /> 与 <see cref="Sprite2D.RegionRect" />
    ///     （默认 <see langword="false" />，设为 <see langword="true" /> 时便于复用图集区域配置）。
    /// </summary>
    public bool PreserveRegion
    {
        get;
        set;
    }

    /// <summary>获取或设置可选借出后回调（在基础复位、纹理与可见性设置完成后执行）。</summary>
    public Action<Sprite2D>? OnAcquire
    {
        get;
        set;
    }

    /// <summary>获取或设置可选归还空闲池复位回调（在标准隐藏与属性复位完成后执行）。</summary>
    public Action<Sprite2D>? OnReset
    {
        get;
        set;
    }
}
