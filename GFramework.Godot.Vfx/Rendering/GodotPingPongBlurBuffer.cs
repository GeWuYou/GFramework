// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using GFramework.Godot.Vfx.Shaders;
using Godot;

namespace GFramework.Godot.Vfx.Rendering;

/// <summary>
///     通用多级 <see cref="SubViewport" /> 双 Kawase 模糊缓冲管线（适配 <c>gl_compatibility</c> 渲染后端）：
///     按 <see cref="Iterations" /> 真实装配并逐级执行全部降采样与升采样通道（共 <c>Iterations * 2</c> 级离屏视口），
///     提供纯托管尺寸/通道计划计算与确定性零 RID 泄漏的释放封装。
/// </summary>
public sealed class GodotPingPongBlurBuffer : IDisposable
{
    private const int DefaultMinDimension = 16;
    private const int DefaultMaxDimension = 2048;

    private BlurStage[] _stages = [];
    private (int PassMode, float BlurOffset, Vector2I StageSize)[] _cachedPassPlan = [];
    private SubViewport? _lastOutputViewport;
    private Vector2I _currentSourceSize;
    private Vector2I _currentBufferSize;
    private bool _hasCachedPassPlan;
    private bool _disposed;

    /// <summary>
    ///     初始化多级 <see cref="SubViewport" /> 双 Kawase 模糊缓冲配置。
    /// </summary>
    /// <param name="downsampleFactor">首级降采样倍率（自动夹取至 <c>[1, 16]</c>，默认 <c>2</c>）。</param>
    /// <param name="iterations">双 Kawase 模糊迭代组数（自动夹取至 <c>[1, 8]</c>，每组包含 1 级降采样与 1 级升采样，默认 <c>2</c>）。</param>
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

    /// <summary>获取首级降采样倍率。</summary>
    public int DownsampleFactor
    {
        get;
    }

    /// <summary>获取双 Kawase 迭代组数。</summary>
    public int Iterations
    {
        get;
    }

    /// <summary>获取配置的完整通道总数（<c>Iterations * 2</c>）。</summary>
    public int PassCount => Iterations * 2;

    /// <summary>获取最近一次 <see cref="Execute" /> 实际调度的通道数量。</summary>
    public int LastExecutedPassCount
    {
        get;
        private set;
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

    /// <summary>获取当前生效的基准输出离屏缓冲尺寸；尚未装配或已释放时为 <see cref="Vector2I.Zero" />。</summary>
    public Vector2I CurrentBufferSize => _currentBufferSize;

    /// <summary>获取一个值，指示全部多级模糊视口是否已挂载且有效。</summary>
    public bool IsAttached
    {
        get
        {
            if (_disposed || _stages.Length == 0)
            {
                return false;
            }

            for (var i = 0; i < _stages.Length; i++)
            {
                if (!GodotObject.IsInstanceValid(_stages[i].Viewport))
                {
                    return false;
                }
            }

            return true;
        }
    }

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
    ///     计算完整多级双 Kawase 模糊计划（每级通道模式、像素偏移及逐级减半/回升的离屏视口尺寸，纯托管静态方法）。
    /// </summary>
    /// <param name="sourceSize">源画面像素尺寸。</param>
    /// <param name="downsampleFactor">首级降采样倍率。</param>
    /// <param name="iterations">双 Kawase 迭代组数。</param>
    /// <param name="baseOffset">首层采样像素偏移。</param>
    /// <param name="stepIncrement">每级递增偏移量。</param>
    /// <param name="minDimension">离屏缓冲最小像素边长。</param>
    /// <param name="maxDimension">离屏缓冲最大像素边长。</param>
    /// <returns>按执行顺序排列的各级通道参数与视口尺寸数组。</returns>
    public static (int PassMode, float BlurOffset, Vector2I StageSize)[] ComputeDualKawasePassPlan(
        Vector2I sourceSize,
        int downsampleFactor = 2,
        int iterations = 2,
        float baseOffset = 1.0f,
        float stepIncrement = 1.0f,
        int minDimension = DefaultMinDimension,
        int maxDimension = DefaultMaxDimension)
    {
        var schedule = ComputeDualKawaseSchedule(iterations, baseOffset, stepIncrement);
        if (schedule.Length == 0)
        {
            return [];
        }

        var pairCount = schedule.Length / 2;
        var downSizes = new Vector2I[pairCount];
        downSizes[0] = ComputeBufferSize(sourceSize, downsampleFactor, minDimension, maxDimension);
        for (var i = 1; i < pairCount; i++)
        {
            downSizes[i] = ComputeBufferSize(downSizes[i - 1], downsampleFactor: 2, minDimension, maxDimension);
        }

        var plan = new (int PassMode, float BlurOffset, Vector2I StageSize)[schedule.Length];
        for (var i = 0; i < pairCount; i++)
        {
            var (passMode, blurOffset) = schedule[i];
            plan[i] = (passMode, blurOffset, downSizes[i]);
        }

        for (var j = 0; j < pairCount; j++)
        {
            var idx = pairCount + j;
            var (passMode, blurOffset) = schedule[idx];
            var upSize = j < pairCount - 1 ? downSizes[pairCount - 2 - j] : downSizes[0];
            plan[idx] = (passMode, blurOffset, upSize);
        }

        return plan;
    }

    /// <summary>
    ///     获取或按源尺寸惰性刷新缓存的多级通道计划（纯托管内部辅助：源尺寸不变时零分配复用同一数组引用）。
    /// </summary>
    /// <param name="sourceSize">当前源画面像素尺寸。</param>
    /// <param name="rebuilt">本次调用是否因首次计算或源尺寸变化重建了通道计划。</param>
    /// <returns>缓存的多级双 Kawase 通道计划数组。</returns>
    internal (int PassMode, float BlurOffset, Vector2I StageSize)[] GetOrUpdateCachedPassPlan(
        Vector2I sourceSize,
        out bool rebuilt)
    {
        if (_hasCachedPassPlan && _currentSourceSize == sourceSize && _cachedPassPlan.Length == PassCount)
        {
            rebuilt = false;
            return _cachedPassPlan;
        }

        _cachedPassPlan = ComputeDualKawasePassPlan(
            sourceSize,
            DownsampleFactor,
            Iterations,
            BaseBlurOffset,
            stepIncrement: 1.0f,
            MinDimension,
            MaxDimension);
        _currentSourceSize = sourceSize;
        _currentBufferSize = _cachedPassPlan.Length > 0 ? _cachedPassPlan[0].StageSize : Vector2I.Zero;
        _hasCachedPassPlan = true;
        rebuilt = true;
        return _cachedPassPlan;
    }

    /// <summary>
    ///     按序遍历完整多级通道计划并驱动单级执行回调（纯托管内部辅助，确保运行时与单元测试共享同一多级调度循环）。
    /// </summary>
    /// <param name="plan">完整多级通道计划。</param>
    /// <param name="executePass">单级执行回调：<c>(passIndex, inputStageIndex, passMode, blurOffset, stageSize)</c>；<c>inputStageIndex == -1</c> 表示读取源纹理。</param>
    /// <returns>实际执行的通道数量。</returns>
    internal static int ExecuteScheduledPasses(
        (int PassMode, float BlurOffset, Vector2I StageSize)[] plan,
        Action<int, int, int, float, Vector2I> executePass)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(executePass);

        for (var i = 0; i < plan.Length; i++)
        {
            var (passMode, blurOffset, stageSize) = plan[i];
            executePass(i, i - 1, passMode, blurOffset, stageSize);
        }

        return plan.Length;
    }

    /// <summary>
    ///     按序遍历完整多级通道计划并透传泛型状态至无捕获静态回调（避免热路径闭包分配）。
    /// </summary>
    /// <typeparam name="TState">透传给单级执行回调的状态类型。</typeparam>
    /// <param name="plan">完整多级通道计划。</param>
    /// <param name="state">透传状态值。</param>
    /// <param name="executePass">无捕获单级执行回调。</param>
    /// <returns>实际执行的通道数量。</returns>
    internal static int ExecuteScheduledPasses<TState>(
        (int PassMode, float BlurOffset, Vector2I StageSize)[] plan,
        TState state,
        Action<TState, int, int, int, float, Vector2I> executePass)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(executePass);

        for (var i = 0; i < plan.Length; i++)
        {
            var (passMode, blurOffset, stageSize) = plan[i];
            executePass(state, i, i - 1, passMode, blurOffset, stageSize);
        }

        return plan.Length;
    }

    /// <summary>
    ///     在宿主父节点下按 <see cref="PassCount" /> 挂载完整多级 <see cref="SubViewport" /> 与配套双 Kawase 全屏矩形（幂等调用）。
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

        var stages = new BlurStage[PassCount];
        for (var i = 0; i < stages.Length; i++)
        {
            var stageName = string.Concat("PingPongBlurStage_", i.ToString(CultureInfo.InvariantCulture));
            stages[i] = CreateBlurStage(stageName);
            hostParent.AddChild(stages[i].Viewport);
        }

        _stages = stages;
        _lastOutputViewport = _stages[^1].Viewport;
        EnsureSize(initialSourceSize);
    }

    /// <summary>
    ///     按源画面尺寸惰性调整全部多级离屏缓冲尺寸；源尺寸未变化时零分配直接复用缓存计划。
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

        var plan = GetOrUpdateCachedPassPlan(sourceSize, out var rebuilt);
        if (!rebuilt || plan.Length != _stages.Length)
        {
            return false;
        }

        for (var i = 0; i < _stages.Length; i++)
        {
            _stages[i].Viewport.Size = plan[i].StageSize;
        }

        return true;
    }

    /// <summary>
    ///     将源纹理送入完整多级双 Kawase 通道管线（共 <see cref="PassCount" /> 个降/升采样通道）并触发单帧链式渲染，返回最终模糊输出纹理。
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

        var plan = GetOrUpdateCachedPassPlan(sourceSize, out _);
        LastExecutedPassCount = ExecuteScheduledPasses(
            plan,
            (_stages, sourceTexture),
            static (state, passIndex, inputStageIndex, passMode, blurOffset, _) =>
            {
                var (stages, srcTexture) = state;
                var stage = stages[passIndex];
                stage.Material.SetShaderParameter(GodotVisualShaders.Uniforms.PassMode, passMode);
                stage.Material.SetShaderParameter(GodotVisualShaders.Uniforms.BlurOffset, blurOffset);
                stage.Quad.Texture = inputStageIndex < 0
                    ? srcTexture
                    : stages[inputStageIndex].Viewport.GetTexture();
                stage.Viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            });

        _lastOutputViewport = _stages[^1].Viewport;
        return _lastOutputViewport.GetTexture();
    }

    /// <summary>释放全部受管 <see cref="SubViewport" />、矩形节点与材质引用（幂等，防止孤儿节点与 RID 泄漏）。</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        for (var i = 0; i < _stages.Length; i++)
        {
            ReleaseQuadTexture(_stages[i].Quad);
            ReleaseViewport(_stages[i].Viewport);
        }

        _stages = [];
        _cachedPassPlan = [];
        _hasCachedPassPlan = false;
        _lastOutputViewport = null;
        _currentSourceSize = Vector2I.Zero;
        _currentBufferSize = Vector2I.Zero;
        LastExecutedPassCount = 0;
    }

    [ExcludeFromCodeCoverage(Justification = "Constructs live Godot SubViewport and TextureRect nodes.")]
    private static BlurStage CreateBlurStage(string name)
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
        return new BlurStage(viewport, quad, material);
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

    [StructLayout(LayoutKind.Auto)]
    private readonly record struct BlurStage(SubViewport Viewport, TextureRect Quad, ShaderMaterial Material);
}
