// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Rendering;

/// <summary>
///     纯托管节流 <see cref="SubViewport" /> 刷新控制器：以目标刷新率（如 15/30 Hz）与按需脏标控制子视口重绘频率，
///     在不可见或暂停时自动停止刷新，并支持闲置/暂停时切换子节点 <see cref="Node.ProcessMode" /> 与进程级活跃子视口计数。
/// </summary>
public sealed class ThrottledSubViewportController : IDisposable
{
    private static int _activeViewportCount;

    private double _targetIntervalSeconds;
    private double _elapsedSeconds;
    private int _warmupFramesRemaining;
    private bool _dirty;
    private bool _oneShotRequested;
    private bool _isPaused;
    private bool _isCountedActive;
    private Node.ProcessModeEnum? _lastAppliedChildProcessMode;

    /// <summary>以目标刷新率初始化节流子视口控制器。</summary>
    /// <param name="targetFps">目标每秒刷新帧率（默认 <c>20.0</c> Hz）。</param>
    public ThrottledSubViewportController(double targetFps = 20.0)
        : this(targetFps, warmupFrames: 0)
    {
    }

    /// <summary>以目标刷新率与初始连续预热帧数初始化节流子视口控制器。</summary>
    /// <param name="targetFps">目标每秒刷新帧率。</param>
    /// <param name="warmupFrames">启动后在进入节流前连续允许全速渲染的预热帧数（至少为 0）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="warmupFrames" /> 小于 0 时抛出。</exception>
    public ThrottledSubViewportController(double targetFps, int warmupFrames)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(warmupFrames);
        SetTargetFps(targetFps);
        _warmupFramesRemaining = warmupFrames;
        _dirty = true;
    }

    /// <summary>获取当前剩余待执行的连续预热帧数。</summary>
    public int WarmupFramesRemaining => _warmupFramesRemaining;

    /// <summary>获取是否存在尚未消费的单次穿透暂停刷新请求。</summary>
    public bool HasPendingOneShotRefresh => _oneShotRequested;

    /// <summary>获取当前进程中处于活跃（非暂停且未释放）状态的节流子视口总数。</summary>
    public static int ActiveViewportCount => Volatile.Read(ref _activeViewportCount);

    /// <summary>获取当前控制器是否已计入 <see cref="ActiveViewportCount" />。</summary>
    public bool IsCountedActive => _isCountedActive;

    /// <summary>获取或设置是否暂停子视口刷新（例如所在面板隐藏或窗口失焦时）；设为 <see langword="true" /> 时自动递减活跃子视口计数。</summary>
    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            _isPaused = value;
            if (value)
            {
                SetViewportActive(active: false);
            }
        }
    }

    /// <summary>获取或设置在子视口处于闲置非渲染帧或暂停状态时是否自动将子节点 <see cref="Node.ProcessMode" /> 切换为 <see cref="Node.ProcessModeEnum.Disabled" />（默认 <see langword="false" />）。</summary>
    public bool ToggleChildrenProcessModeWhenIdle
    {
        get;
        set;
    }

    /// <summary>获取或设置子视口处于活跃刷新帧时为子节点恢复的 <see cref="Node.ProcessModeEnum" />（默认 <see cref="Node.ProcessModeEnum.Inherit" />）。</summary>
    public Node.ProcessModeEnum ActiveChildProcessMode { get; set; } = Node.ProcessModeEnum.Inherit;

    /// <summary>获取最近一次应用到子视口子节点的 <see cref="Node.ProcessModeEnum" />；尚未切换时为 <see langword="null" />。</summary>
    public Node.ProcessModeEnum? LastAppliedChildProcessMode => _lastAppliedChildProcessMode;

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

    /// <summary>
    ///     请求一次单帧刷新快照（即使控制器处于 <see cref="IsPaused" /> 暂停态也会在下一帧触发一次渲染，随后立即恢复暂停静默）。
    /// </summary>
    public void RequestOneShotRefresh() => _oneShotRequested = true;

    /// <summary>
    ///     追加或重置连续全速预热帧数（适用于尺寸变更或场景切换后确保前若干帧连续渲染稳定布局）。
    /// </summary>
    /// <param name="frames">期望连续渲染的预热帧数（非负）。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="frames" /> 小于 0 时抛出。</exception>
    public void RequestWarmup(int frames)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(frames);
        _warmupFramesRemaining = Math.Max(_warmupFramesRemaining, frames);
    }

    /// <summary>
    ///     显式更新当前控制器的活跃子视口计数状态（幂等操作，供外部生命周期管理或无头单元测试调用）。
    /// </summary>
    /// <param name="active">是否处于活跃状态。</param>
    public void SetViewportActive(bool active)
    {
        var effective = active && !_isPaused;
        if (_isCountedActive == effective)
        {
            return;
        }

        _isCountedActive = effective;
        if (effective)
        {
            Interlocked.Increment(ref _activeViewportCount);
        }
        else
        {
            Interlocked.Decrement(ref _activeViewportCount);
        }
    }

    /// <summary>
    ///     根据当前帧是否渲染、是否暂停以及子节点处理模式开关计算目标 <see cref="Node.ProcessModeEnum" />（纯托管静态方法，便于单元测试）。
    /// </summary>
    /// <param name="shouldRender">本帧是否触发子视口渲染。</param>
    /// <param name="isPaused">控制器是否处于暂停态。</param>
    /// <param name="toggleChildrenWhenIdle">是否启用闲置/暂停禁用子节点处理模式。</param>
    /// <param name="activeMode">活跃帧下期望的子节点处理模式。</param>
    /// <returns>应当应用到子节点的处理模式。</returns>
    public static Node.ProcessModeEnum ResolveChildProcessMode(
        bool shouldRender,
        bool isPaused,
        bool toggleChildrenWhenIdle,
        Node.ProcessModeEnum activeMode = Node.ProcessModeEnum.Inherit)
    {
        if (!toggleChildrenWhenIdle)
        {
            return activeMode;
        }

        return isPaused || !shouldRender ? Node.ProcessModeEnum.Disabled : activeMode;
    }

    /// <summary>按帧时间推进节流计时器并返回本帧是否应刷新子视口。</summary>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>需要刷新时返回 <see langword="true" />。</returns>
    public bool Step(double deltaSeconds)
    {
        if (_oneShotRequested)
        {
            _oneShotRequested = false;
            _dirty = false;
            _elapsedSeconds = 0.0;
            return true;
        }

        if (_isPaused)
        {
            return false;
        }

        if (_warmupFramesRemaining > 0)
        {
            _warmupFramesRemaining--;
            _dirty = false;
            _elapsedSeconds = 0.0;
            return true;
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

    /// <summary>
    ///     根据本帧节流判定与当前 <see cref="RenderingServer.ViewportUpdateMode" /> 决策是否应写入新的子视口更新模式（纯托管可测试辅助）：
    ///     在非渲染帧且底层渲染服务器仍处于未消费的 <see cref="RenderingServer.ViewportUpdateMode.Once" /> 时返回
    ///     <see langword="null" /> 以保持原状，避免打断未完成的单帧渲染；对于 <c>Disabled</c> 以及
    ///     <c>Always</c>/<c>WhenVisible</c>/<c>WhenParentVisible</c> 等连续模式一律切回 <see cref="SubViewport.UpdateMode.Disabled" />。
    /// </summary>
    /// <param name="shouldRender">本帧节流步进是否要求触发渲染。</param>
    /// <param name="currentServerMode">从 <see cref="RenderingServer.ViewportGetUpdateMode" /> 读取的底层当前更新模式。</param>
    /// <returns>
    ///     需要写入的 <see cref="SubViewport.UpdateMode" />；若当前非渲染帧需保留未消费的 <c>Once</c> 更新则返回 <see langword="null" />。
    /// </returns>
    internal static SubViewport.UpdateMode? ResolveTargetUpdateMode(
        bool shouldRender,
        RenderingServer.ViewportUpdateMode currentServerMode)
    {
        if (shouldRender)
        {
            return SubViewport.UpdateMode.Once;
        }

        return currentServerMode == RenderingServer.ViewportUpdateMode.Once
            ? null
            : SubViewport.UpdateMode.Disabled;
    }

    /// <summary>
    ///     推进一步并同步更新指定 <see cref="SubViewport" /> 的 <see cref="SubViewport.RenderTargetUpdateMode" />、
    ///     活跃子视口计数与可选子节点 <see cref="Node.ProcessMode" />。
    ///     在非渲染帧切换 <see cref="SubViewport.UpdateMode.Disabled" /> 前会通过 <see cref="RenderingServer.ViewportGetUpdateMode" />
    ///     校验底层渲染已完成，避免中断尚未被 GPU 消费的 <see cref="SubViewport.UpdateMode.Once" /> 刷新。
    /// </summary>
    /// <param name="viewport">目标子视口。</param>
    /// <param name="deltaSeconds">帧时间增量（秒）。</param>
    /// <returns>本帧触发了刷新返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot SubViewport RenderTargetUpdateMode and child ProcessMode.")]
    public bool UpdateViewport(SubViewport viewport, double deltaSeconds)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        if (!GodotObject.IsInstanceValid(viewport))
        {
            SetViewportActive(active: false);
            return false;
        }

        SetViewportActive(!_isPaused);
        var shouldRender = Step(deltaSeconds);
        if (shouldRender)
        {
            viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        }
        else if (ResolveTargetUpdateMode(
                     shouldRender: false,
                     RenderingServer.ViewportGetUpdateMode(viewport.GetViewportRid())) is { } targetMode)
        {
            viewport.RenderTargetUpdateMode = targetMode;
        }

        if (ToggleChildrenProcessModeWhenIdle)
        {
            var desiredMode = ResolveChildProcessMode(shouldRender, _isPaused, toggleChildrenWhenIdle: true, ActiveChildProcessMode);
            // 逐个校验子节点当前模式，确保动态新增的子节点也能即时同步到目标处理模式。
            ApplyChildrenProcessMode(viewport, desiredMode);
            _lastAppliedChildProcessMode = desiredMode;
        }
        else if (_lastAppliedChildProcessMode == Node.ProcessModeEnum.Disabled)
        {
            // 若在闲置帧后关闭了子节点切换开关，需立即恢复子节点活跃处理模式并清空缓存状态。
            ApplyChildrenProcessMode(viewport, ActiveChildProcessMode);
            _lastAppliedChildProcessMode = null;
        }

        return shouldRender;
    }

    /// <summary>释放控制器占用的活跃子视口计数。</summary>
    public void Dispose()
    {
        SetViewportActive(active: false);
    }

    [ExcludeFromCodeCoverage(Justification = "Iterates live Godot SubViewport children.")]
    private static void ApplyChildrenProcessMode(SubViewport viewport, Node.ProcessModeEnum mode)
    {
        var count = viewport.GetChildCount();
        for (var i = 0; i < count; i++)
        {
            var child = viewport.GetChild(i);
            if (GodotObject.IsInstanceValid(child) && child.ProcessMode != mode)
            {
                child.ProcessMode = mode;
            }
        }
    }
}
