// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Rendering;

/// <summary>
///     纯托管节流 <see cref="SubViewport" /> 刷新控制器：以目标刷新率（如 15/30 Hz）与按需脏标控制子视口重绘频率，
///     在不可见或暂停时自动停止刷新以节省离屏渲染开销。
/// </summary>
public sealed class ThrottledSubViewportController
{
    private double _targetIntervalSeconds;
    private double _elapsedSeconds;
    private bool _dirty;

    /// <summary>以目标刷新率初始化节流子视口控制器。</summary>
    /// <param name="targetFps">目标每秒刷新帧率（默认 <c>20.0</c> Hz）。</param>
    public ThrottledSubViewportController(double targetFps = 20.0)
    {
        SetTargetFps(targetFps);
        _dirty = true;
    }

    /// <summary>获取或设置是否暂停子视口刷新（例如所在面板隐藏或窗口失焦时）。</summary>
    public bool IsPaused
    {
        get;
        set;
    }

    /// <summary>获取当前目标刷新间隔（秒）。</summary>
    public double TargetIntervalSeconds => _targetIntervalSeconds;

    /// <summary>更新目标刷新帧率（Hz）。</summary>
    /// <param name="targetFps">目标刷新帧率（必须为有限正数）。</param>
    public void SetTargetFps(double targetFps)
    {
        if (!double.IsFinite(targetFps) || targetFps <= 0.0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetFps), targetFps, "Target FPS must be a finite positive number.");
        }

        _targetIntervalSeconds = 1.0 / targetFps;
    }

    /// <summary>标记内容已变化，强制在下次非暂停帧立即触发一次刷新。</summary>
    public void MarkDirty() => _dirty = true;

    /// <summary>按帧时间推进节流计时器并返回本帧是否应刷新子视口。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>需要刷新时返回 <see langword="true" />。</returns>
    public bool Step(double deltaSeconds)
    {
        if (IsPaused)
        {
            return false;
        }

        if (_dirty)
        {
            _dirty = false;
            _elapsedSeconds = 0.0;
            return true;
        }

        if (!double.IsFinite(deltaSeconds) || deltaSeconds <= 0.0)
        {
            return false;
        }

        _elapsedSeconds += deltaSeconds;
        if (_elapsedSeconds >= _targetIntervalSeconds)
        {
            _elapsedSeconds %= _targetIntervalSeconds;
            return true;
        }

        return false;
    }

    /// <summary>推进一步并同步更新指定 <see cref="SubViewport" /> 的 <see cref="SubViewport.RenderTargetUpdateMode" />。</summary>
    /// <param name="viewport">目标子视口。</param>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>本帧触发了刷新返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot SubViewport RenderTargetUpdateMode.")]
    public bool UpdateViewport(SubViewport viewport, double deltaSeconds)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        if (!GodotObject.IsInstanceValid(viewport))
        {
            return false;
        }

        var shouldRender = Step(deltaSeconds);
        viewport.RenderTargetUpdateMode = shouldRender
            ? SubViewport.UpdateMode.Once
            : SubViewport.UpdateMode.Disabled;
        return shouldRender;
    }
}
