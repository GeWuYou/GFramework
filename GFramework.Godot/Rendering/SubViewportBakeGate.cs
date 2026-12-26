// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Rendering;

/// <summary>
///     纯托管离屏 <see cref="SubViewport" /> 烘焙帧门控状态机：
///     在触发一次烘焙请求后连续允许指定预热帧渲染，随后自动转入就绪/休眠状态，避免静态子视口每帧重复重绘。
/// </summary>
public sealed class SubViewportBakeGate
{
    private readonly int _requiredFrames;
    private int _remainingFrames;

    /// <summary>初始化子视口烘焙门控。</summary>
    /// <param name="requiredFrames">每次烘焙请求需要持续渲染的帧数（至少为 1，默认 <c>2</c> 帧以兼容 Godot 首帧布局与绘制）。</param>
    public SubViewportBakeGate(int requiredFrames = 2)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(requiredFrames, 1);
        _requiredFrames = requiredFrames;
    }

    /// <summary>获取本次烘焙是否已渲染足够帧并进入就绪态。</summary>
    public bool IsReady
    {
        get; private set;
    }

    /// <summary>获取当前帧是否仍需要触发子视口渲染。</summary>
    public bool ShouldRenderThisFrame => _remainingFrames > 0;

    /// <summary>获取当前剩余待烘焙帧数。</summary>
    public int RemainingFrames => _remainingFrames;

    /// <summary>请求重新烘焙子视口（清除就绪状态并重置剩余帧数）。</summary>
    /// <param name="framesOverride">可选覆写本次烘焙所需帧数。</param>
    public void RequestBake(int? framesOverride = null)
    {
        var frames = framesOverride ?? _requiredFrames;
        ArgumentOutOfRangeException.ThrowIfLessThan(frames, 1, nameof(framesOverride));
        IsReady = false;
        _remainingFrames = frames;
    }

    /// <summary>在每次渲染帧推进后调用，递减剩余帧数并在归零时标记就绪。</summary>
    /// <returns>若本帧刚完成烘焙转入就绪态返回 <see langword="true" />。</returns>
    public bool OnFrameRendered()
    {
        if (_remainingFrames <= 0)
        {
            return false;
        }

        _remainingFrames--;
        if (_remainingFrames == 0)
        {
            IsReady = true;
            return true;
        }

        return false;
    }

    /// <summary>重置门控回未烘焙状态。</summary>
    public void Reset()
    {
        IsReady = false;
        _remainingFrames = 0;
    }

    /// <summary>将门控状态直接同步到指定 <see cref="SubViewport" /> 的更新模式。</summary>
    /// <param name="viewport">目标子视口。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot SubViewport RenderTargetUpdateMode.")]
    public void ApplyTo(SubViewport viewport)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        if (!GodotObject.IsInstanceValid(viewport))
        {
            return;
        }

        viewport.RenderTargetUpdateMode = ShouldRenderThisFrame
            ? SubViewport.UpdateMode.Once
            : SubViewport.UpdateMode.Disabled;
    }
}
