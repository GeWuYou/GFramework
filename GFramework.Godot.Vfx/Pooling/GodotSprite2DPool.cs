// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using Godot;

namespace GFramework.Godot.Vfx.Pooling;

/// <summary>
///     可复用 <see cref="Sprite2D" /> 对象池管理器：
///     在指定父节点下缓存并复用 <see cref="Sprite2D" /> 实例，提供容量上限控制、预热、批量归还、清空与释放时原生节点安全销毁，
///     避免高频 2D 特效或弹幕反复创建销毁节点导致的帧时间抖动。
/// </summary>
/// <remarks>
///     线程安全契约：本对象池仅允许在所属 Godot 场景树主线程调用；若外部手动销毁了池中节点，池会在借出时自动跳过无效实例。
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "Manages live Godot Sprite2D child nodes in SceneTree.")]
public sealed class GodotSprite2DPool : IDisposable
{
    private readonly Node _parent;
    private readonly Func<Sprite2D> _factory;
    private readonly bool _preserveMaterial;
    private readonly bool _preserveRegion;
    private readonly Action<Sprite2D>? _onAcquire;
    private readonly Action<Sprite2D>? _onReset;
    private readonly Sprite2DPoolTracker<Sprite2D> _tracker;

    /// <summary>初始化 <see cref="Sprite2D" /> 对象池。</summary>
    /// <param name="parent">用于挂载池化 <see cref="Sprite2D" /> 子节点的父节点。</param>
    /// <param name="maxCapacity">允许同时存在的最大池化实例容量（至少为 1，默认 <c>64</c>）。</param>
    /// <param name="factory">可选自定义 <see cref="Sprite2D" /> 创建工厂；为空时默认创建空白 <see cref="Sprite2D" />。</param>
    /// <exception cref="ArgumentNullException"><paramref name="parent" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxCapacity" /> 小于 1 时抛出。</exception>
    public GodotSprite2DPool(Node parent, int maxCapacity = 64, Func<Sprite2D>? factory = null)
        : this(
            parent,
            new GodotSprite2DPoolOptions
            {
                MaxCapacity = maxCapacity,
                Factory = factory,
            })
    {
    }

    /// <summary>使用完整选项初始化 <see cref="Sprite2D" /> 对象池（支持保留材质/图集区域及借出与归还生命周期回调）。</summary>
    /// <param name="parent">用于挂载池化 <see cref="Sprite2D" /> 子节点的父节点。</param>
    /// <param name="options">对象池行为与回调配置。</param>
    /// <exception cref="ArgumentNullException"><paramref name="parent" /> 或 <paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="GodotSprite2DPoolOptions.MaxCapacity" /> 小于 1 时抛出。</exception>
    public GodotSprite2DPool(Node parent, GodotSprite2DPoolOptions options)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.MaxCapacity, 1, nameof(options));

        _parent = parent;
        _factory = options.Factory ?? CreateDefaultSprite;
        _preserveMaterial = options.PreserveMaterial;
        _preserveRegion = options.PreserveRegion;
        _onAcquire = options.OnAcquire;
        _onReset = options.OnReset;
        _tracker = new Sprite2DPoolTracker<Sprite2D>(
            options.MaxCapacity,
            CreateAndAttachSprite,
            IsSpriteUsable,
            ResetSpriteForIdle,
            DisposeSpriteNode);
    }

    /// <summary>获取对象池允许的最大实例容量。</summary>
    public int MaxCapacity => _tracker.MaxCapacity;

    /// <summary>获取借出与归还空闲复位时是否保留节点上的 <see cref="CanvasItem.Material" />。</summary>
    public bool PreserveMaterial => _preserveMaterial;

    /// <summary>获取借出与归还空闲复位时是否保留节点上的 <see cref="Sprite2D.RegionEnabled" /> 配置。</summary>
    public bool PreserveRegion => _preserveRegion;

    /// <summary>获取当前已借出且处于活跃状态的 <see cref="Sprite2D" /> 数量。</summary>
    public int ActiveCount => _tracker.ActiveCount;

    /// <summary>获取当前在空闲池中等待复用的 <see cref="Sprite2D" /> 数量。</summary>
    public int IdleCount => _tracker.IdleCount;

    /// <summary>获取当前池中追踪的活跃与空闲实例总数。</summary>
    public int TotalCount => _tracker.TotalCount;

    /// <summary>获取该对象池是否已释放。</summary>
    public bool IsDisposed => _tracker.IsDisposed;

    /// <summary>
    ///     预先创建并缓存指定数量的隐藏 <see cref="Sprite2D" /> 实例（不超过 <see cref="MaxCapacity" />）。
    /// </summary>
    /// <param name="count">期望预热的实例数量。</param>
    /// <exception cref="ObjectDisposedException">对象池已释放时抛出。</exception>
    public void Prewarm(int count)
    {
        _tracker.Prewarm(count);
    }

    /// <summary>
    ///     从对象池借出一个干净复位后的 <see cref="Sprite2D" />；达到 <see cref="MaxCapacity" /> 上限时返回 <see langword="null" />。
    /// </summary>
    /// <param name="texture">可选初始纹理。</param>
    /// <param name="position">可选局部坐标。</param>
    /// <param name="visible">借出后是否立即显示（默认 <see langword="true" />）。</param>
    /// <returns>借出的 <see cref="Sprite2D" /> 实例；池已满或父节点失效时返回 <see langword="null" />。</returns>
    /// <exception cref="ObjectDisposedException">对象池已释放时抛出。</exception>
    public Sprite2D? Acquire(Texture2D? texture = null, Vector2? position = null, bool visible = true)
    {
        var sprite = _tracker.Acquire();
        if (sprite is null)
        {
            return null;
        }

        sprite.Position = position ?? Vector2.Zero;
        sprite.Rotation = 0f;
        sprite.Scale = Vector2.One;
        sprite.Modulate = Colors.White;
        sprite.SelfModulate = Colors.White;
        if (!_preserveRegion)
        {
            sprite.RegionEnabled = false;
        }

        if (!_preserveMaterial)
        {
            sprite.Material = null;
        }

        sprite.Texture = texture;
        sprite.Visible = visible;
        _onAcquire?.Invoke(sprite);
        return sprite;
    }

    /// <summary>
    ///     将活跃 <see cref="Sprite2D" /> 归还至空闲池（幂等；忽略非本池活跃实例或空引用）。
    /// </summary>
    /// <param name="sprite">待归还的精灵节点。</param>
    /// <returns>成功从活跃态归还返回 <see langword="true" />。</returns>
    public bool Release(Sprite2D? sprite)
    {
        return sprite is not null && _tracker.Release(sprite);
    }

    /// <summary>将全部当前活跃的 <see cref="Sprite2D" /> 批量隐藏并归还至空闲池。</summary>
    public void ReleaseAll()
    {
        _tracker.ReleaseAll();
    }

    /// <summary>销毁并移除全部活跃与空闲 <see cref="Sprite2D" /> 节点（不标记对象池为已释放，后续仍可继续借用）。</summary>
    public void Clear()
    {
        _tracker.Clear();
    }

    /// <summary>幂等释放对象池并清理全部托管的原生 <see cref="Sprite2D" /> 节点。</summary>
    public void Dispose()
    {
        _tracker.Dispose();
    }

    private static Sprite2D CreateDefaultSprite() => new();

    private Sprite2D? CreateAndAttachSprite()
    {
        if (!GodotObject.IsInstanceValid(_parent) || _parent.IsQueuedForDeletion())
        {
            return null;
        }

        var sprite = _factory() ?? throw new InvalidOperationException("Sprite2D pool factory returned null.");
        sprite.Visible = false;
        _parent.AddChild(sprite);
        if (!ReferenceEquals(sprite.GetParent(), _parent))
        {
            DisposeSpriteNode(sprite);
            return null;
        }

        return sprite;
    }

    private static bool IsSpriteUsable(Sprite2D sprite)
    {
        return GodotObject.IsInstanceValid(sprite) && !sprite.IsQueuedForDeletion();
    }

    private void ResetSpriteForIdle(Sprite2D sprite)
    {
        if (!GodotObject.IsInstanceValid(sprite))
        {
            return;
        }

        sprite.Visible = false;
        sprite.Texture = null;
        if (!_preserveMaterial)
        {
            sprite.Material = null;
        }

        sprite.Modulate = Colors.White;
        sprite.SelfModulate = Colors.White;
        sprite.Rotation = 0f;
        sprite.Scale = Vector2.One;
        if (!_preserveRegion)
        {
            sprite.RegionEnabled = false;
        }

        _onReset?.Invoke(sprite);
    }

    /// <summary>
    ///     根据对象池保留策略解析标准借出/复位阶段是否应清空材质与图集区域（纯托管可测试辅助）。
    /// </summary>
    /// <param name="options">对象池选项。</param>
    /// <returns>是否应清空材质以及是否应关闭图集区域。</returns>
    internal static (bool ShouldClearMaterial, bool ShouldClearRegion) ResolveResetActions(GodotSprite2DPoolOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return (!options.PreserveMaterial, !options.PreserveRegion);
    }

    private static void DisposeSpriteNode(Sprite2D sprite)
    {
        if (!GodotObject.IsInstanceValid(sprite))
        {
            return;
        }

        sprite.Visible = false;
        sprite.Texture = null;
        sprite.Material = null;
        if (sprite.IsInsideTree())
        {
            sprite.GetParent()?.RemoveChild(sprite);
            if (!sprite.IsQueuedForDeletion())
            {
                sprite.QueueFree();
            }
        }
        else
        {
            sprite.Free();
        }
    }
}

