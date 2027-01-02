// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using GFramework.Godot.Vfx.Shaders;
using Godot;

namespace GFramework.Godot.Vfx.Rendering;

/// <summary>
///     通用双 <see cref="SubViewport" /> 乒乓 Kawase 模糊缓冲管线（适配 <c>gl_compatibility</c> 渲染后端）：
///     提供纯托管降采样尺寸与双 Kawase 通道调度计算，以及确定性零 RID 泄漏的 Godot 视口装配与释放封装。
/// </summary>
public sealed class GodotPingPongBlurBuffer : IDisposable
{
    private const int DefaultMinDimension = 16;
    private const int DefaultMaxDimension = 2048;

    private SubViewport? _viewportA;
    private SubViewport? _viewportB;
    private TextureRect? _quadA;
    private TextureRect? _quadB;
    private ShaderMaterial? _materialA;
    private ShaderMaterial? _materialB;
    private SubViewport? _lastOutputViewport;
    private Vector2I _currentBufferSize;
    private bool _disposed;

    /// <summary>
    ///     初始化双 <see cref="SubViewport" /> 乒乓模糊缓冲配置。
    /// </summary>
    /// <param name="downsampleFactor">降采样倍率（自动夹取至 <c>[1, 16]</c>，默认 <c>2</c>）。</param>
    /// <param name="iterations">双 Kawase 模糊迭代组数（自动夹取至 <c>[1, 8]</c>，默认 <c>2</c>）。</param>
    /// <param name="baseBlurOffset">首层 Kawase 采样像素偏移（默认 <c>1.0f</c>）。</param>
    /// <param name="minDimension">离屏缓冲最小像素边长（默认 <c>16</c>）。</param>
    /// <param name="maxDimension">离屏缓冲最大像素边长（默认 <c>2048</c>）。</param>
    public GodotPingPongBlurBuffer(
        int downsampleFactor = 2,
        int iterations = 2,
        float baseBlurOffset = 1.0f,
        int minDimension = DefaultMinDimension,
        int maxDimension = DefaultMaxDimension)
    {
        DownsampleFactor = Math.Clamp(downsampleFactor, 1, 16);
        Iterations = Math.Clamp(iterations, 1, 8);
        BaseBlurOffset = float.IsFinite(baseBlurOffset) && baseBlurOffset > 0f ? baseBlurOffset : 1.0f;
        MinDimension = Math.Max(1, minDimension);
        MaxDimension = Math.Max(MinDimension, maxDimension);
    }

    /// <summary>获取降采样倍率。</summary>
    public int DownsampleFactor
    {
        get;
    }

    /// <summary>获取双 Kawase 迭代组数。</summary>
    public int Iterations
    {
        get;
    }

    /// <summary>获取基准 Kawase 采样像素偏移。</summary>
    public float BaseBlurOffset
    {
        get;
    }

    /// <summary>获取离屏缓冲最小像素边长。</summary>
    public int MinDimension
    {
        get;
    }

    /// <summary>获取离屏缓冲最大像素边长。</summary>
    public int MaxDimension
    {
        get;
    }

    /// <summary>获取当前生效的离屏缓冲尺寸；尚未装配或已释放时为 <see cref="Vector2I.Zero" />。</summary>
    public Vector2I CurrentBufferSize => _currentBufferSize;

    /// <summary>获取一个值，指示双缓冲视口是否已挂载且有效。</summary>
    public bool IsAttached =>
        !_disposed &&
        _viewportA is not null &&
        _viewportB is not null &&
        GodotObject.IsInstanceValid(_viewportA) &&
        GodotObject.IsInstanceValid(_viewportB);

    /// <summary>获取一个值，指示当前缓冲是否已释放。</summary>
    public bool IsDisposed => _disposed;

    /// <summary>获取最近一次渲染输出的 <see cref="ViewportTexture" />；尚未执行渲染或已释放时为 <see langword="null" />。</summary>
    [ExcludeFromCodeCoverage(Justification = "Reads live Godot SubViewport texture.")]
    public ViewportTexture? OutputTexture =>
        !_disposed && _lastOutputViewport is not null && GodotObject.IsInstanceValid(_lastOutputViewport)
            ? _lastOutputViewport.GetTexture()
            : null;

    /// <summary>
    ///     根据源视口像素尺寸与降采样倍率计算安全的离屏缓冲尺寸（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="sourceSize">源画面像素尺寸。</param>
    /// <param name="downsampleFactor">降采样倍率（自动夹取至 <c>[1, 16]</c>）。</param>
    /// <param name="minDimension">允许的最小像素边长（至少为 <c>1</c>）。</param>
    /// <param name="maxDimension">允许的最大像素边长。</param>
    /// <returns>夹取至安全范围的缓冲像素尺寸。</returns>
    public static Vector2I ComputeBufferSize(
        Vector2I sourceSize,
        int downsampleFactor = 2,
        int minDimension = DefaultMinDimension,
        int maxDimension = DefaultMaxDimension)
    {
        var safeMin = Math.Max(1, minDimension);
        var safeMax = Math.Max(safeMin, maxDimension);
        var factor = Math.Clamp(downsampleFactor, 1, 16);

        if (sourceSize.X <= 0 || sourceSize.Y <= 0)
        {
            return new Vector2I(safeMin, safeMin);
        }

        var width = Math.Clamp((sourceSize.X + factor - 1) / factor, safeMin, safeMax);
        var height = Math.Clamp((sourceSize.Y + factor - 1) / factor, safeMin, safeMax);
        return new Vector2I(width, height);
    }

    /// <summary>
    ///     判断缓冲是否需要执行重建/调尺寸操作（纯托管静态方法，避免每帧重复触发视口重建）。
    /// </summary>
    /// <param name="currentSize">当前缓冲尺寸。</param>
    /// <param name="desiredSize">目标缓冲尺寸。</param>
    /// <returns>目标尺寸有效且与当前尺寸不同时返回 <see langword="true" />。</returns>
    public static bool ShouldResizeBuffer(Vector2I currentSize, Vector2I desiredSize) =>
        desiredSize.X > 0 && desiredSize.Y > 0 && currentSize != desiredSize;

    /// <summary>
    ///     生成对称双 Kawase 降采样（<c>PassMode = 0</c>）与升采样（<c>PassMode = 1</c>）通道调度序列（纯托管静态方法）。
    /// </summary>
    /// <param name="iterations">降/升采样对数（<c>&lt;= 0</c> 返回空数组；上限夹取至 <c>8</c>）。</param>
    /// <param name="baseOffset">起始采样像素偏移。</param>
    /// <param name="stepIncrement">每级递增偏移量。</param>
    /// <returns>长度为 <c>iterations * 2</c> 的通道模式与偏移数组。</returns>
    public static (int PassMode, float BlurOffset)[] ComputeDualKawaseSchedule(
        int iterations,
        float baseOffset = 1.0f,
        float stepIncrement = 1.0f)
    {
        if (iterations <= 0)
        {
            return [];
        }

        var count = Math.Clamp(iterations, 1, 8);
        var safeBase = float.IsFinite(baseOffset) && baseOffset > 0f ? baseOffset : 1.0f;
        var safeStep = float.IsFinite(stepIncrement) && stepIncrement >= 0f ? stepIncrement : 1.0f;
        var schedule = new (int PassMode, float BlurOffset)[count * 2];

        for (var i = 0; i < count; i++)
        {
            var offset = safeBase + (i * safeStep);
            schedule[i] = (0, offset);
            schedule[(count * 2) - 1 - i] = (1, offset);
        }

        return schedule;
    }

    /// <summary>
    ///     在宿主父节点下挂载双 <see cref="SubViewport" /> 与配套双 Kawase 全屏矩形（幂等调用）。
    /// </summary>
    /// <param name="hostParent">承载离屏视口的宿主节点。</param>
    /// <param name="initialSourceSize">初始源画面像素尺寸。</param>
    /// <exception cref="ObjectDisposedException">对象已释放时抛出。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="hostParent" /> 为 <see langword="null" /> 时抛出。</exception>
    [ExcludeFromCodeCoverage(Justification = "Creates and mounts live Godot SubViewport and ShaderMaterial nodes.")]
    public void Attach(Node hostParent, Vector2I initialSourceSize)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(hostParent);

        if (IsAttached)
        {
            EnsureSize(initialSourceSize);
            return;
        }

        (_viewportA, _quadA, _materialA) = CreateBlurStage("PingPongBlurA");
        (_viewportB, _quadB, _materialB) = CreateBlurStage("PingPongBlurB");
        hostParent.AddChild(_viewportA);
        hostParent.AddChild(_viewportB);
        _lastOutputViewport = _viewportB;
        EnsureSize(initialSourceSize);
    }

    /// <summary>
    ///     按源画面尺寸惰性调整双离屏缓冲尺寸；尺寸未变化时零操作。
    /// </summary>
    /// <param name="sourceSize">当前源画面像素尺寸。</param>
    /// <returns>实际发生了尺寸调整时返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot SubViewport Size.")]
    public bool EnsureSize(Vector2I sourceSize)
    {
        if (!IsAttached)
        {
            return false;
        }

        var desired = ComputeBufferSize(sourceSize, DownsampleFactor, MinDimension, MaxDimension);
        if (!ShouldResizeBuffer(_currentBufferSize, desired))
        {
            return false;
        }

        _viewportA!.Size = desired;
        _viewportB!.Size = desired;
        _currentBufferSize = desired;
        return true;
    }

    /// <summary>
    ///     将源纹理送入双缓冲乒乓管线并触发一次降采样（A 槽）与升采样（B 槽）更新，返回最终模糊输出纹理。
    /// </summary>
    /// <param name="sourceTexture">待模糊的输入纹理。</param>
    /// <param name="sourceSizeOverride">可选源尺寸覆写；为空时读取 <paramref name="sourceTexture" /> 尺寸。</param>
    /// <returns>最终输出的 <see cref="ViewportTexture" />；未挂载或输入无效时返回 <see langword="null" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Drives live Godot SubViewport render passes.")]
    public ViewportTexture? Execute(Texture2D? sourceTexture, Vector2I? sourceSizeOverride = null)
    {
        if (!IsAttached || sourceTexture is null || !GodotObject.IsInstanceValid(sourceTexture))
        {
            return null;
        }

        var sourceSize = sourceSizeOverride ?? new Vector2I(
            Math.Max(1, sourceTexture.GetWidth()),
            Math.Max(1, sourceTexture.GetHeight()));
        EnsureSize(sourceSize);

        var schedule = ComputeDualKawaseSchedule(Iterations, BaseBlurOffset);
        var downsampleOffset = schedule.Length > 0 ? schedule[0].BlurOffset : BaseBlurOffset;
        var upsampleOffset = schedule.Length > 1 ? schedule[^1].BlurOffset : BaseBlurOffset;

        _materialA!.SetShaderParameter(GodotVisualShaders.Uniforms.PassMode, 0);
        _materialA.SetShaderParameter(GodotVisualShaders.Uniforms.BlurOffset, downsampleOffset);
        _quadA!.Texture = sourceTexture;
        _viewportA!.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;

        _materialB!.SetShaderParameter(GodotVisualShaders.Uniforms.PassMode, 1);
        _materialB.SetShaderParameter(GodotVisualShaders.Uniforms.BlurOffset, upsampleOffset);
        _quadB!.Texture = _viewportA.GetTexture();
        _viewportB!.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;

        _lastOutputViewport = _viewportB;
        return _viewportB.GetTexture();
    }

    /// <summary>释放全部受管 <see cref="SubViewport" />、矩形节点与材质引用（幂等，防止孤儿节点与 RID 泄漏）。</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        ReleaseQuadTexture(_quadA);
        ReleaseQuadTexture(_quadB);
        ReleaseViewport(_viewportA);
        ReleaseViewport(_viewportB);

        _quadA = null;
        _quadB = null;
        _materialA = null;
        _materialB = null;
        _viewportA = null;
        _viewportB = null;
        _lastOutputViewport = null;
        _currentBufferSize = Vector2I.Zero;
    }

    [ExcludeFromCodeCoverage(Justification = "Constructs live Godot SubViewport and TextureRect nodes.")]
    private static (SubViewport Viewport, TextureRect Quad, ShaderMaterial Material) CreateBlurStage(string name)
    {
        var viewport = new SubViewport
        {
            Name = name,
            Disable3D = true,
            TransparentBg = true,
            HandleInputLocally = false,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
            RenderTargetClearMode = SubViewport.ClearMode.Always,
        };
        var material = GodotVisualShaders.CreateDualKawaseBlurMaterial();
        var quad = new TextureRect
        {
            Name = "BlurQuad",
            Material = material,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        quad.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        viewport.AddChild(quad);
        return (viewport, quad, material);
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot TextureRect references during disposal.")]
    private static void ReleaseQuadTexture(TextureRect? quad)
    {
        if (quad is not null && GodotObject.IsInstanceValid(quad))
        {
            quad.Texture = null;
            quad.Material = null;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Frees live Godot SubViewport nodes during disposal.")]
    private static void ReleaseViewport(SubViewport? viewport)
    {
        if (viewport is null || !GodotObject.IsInstanceValid(viewport))
        {
            return;
        }

        viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        if (viewport.IsInsideTree())
        {
            viewport.GetParent()?.RemoveChild(viewport);
            viewport.QueueFree();
        }
        else
        {
            viewport.Free();
        }
    }
}
