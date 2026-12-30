// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.Rendering;

/// <summary>
///     纯托管离屏 <see cref="SubViewport" /> 烘焙 4 态 GPU 屏障门控状态机（<c>Idle -&gt; PendingDraw -&gt; DrawSubmitted -&gt; Ready</c>）：
///     提供线程静态 <c>_Draw()</c> 重入保护（<see cref="DrawScope" />）、可注入的
///     <see cref="RenderingServer.ViewportGetUpdateMode" /> 就绪探针、无头渲染回退、4 帧卡死看门狗以及按序列号隔离的
///     <see cref="HasReadyTexture" /> 屏障，避免读取未渲染完成或上一轮过期的离屏纹理。
/// </summary>
public sealed class SubViewportBakeGate
{
    /// <summary>默认卡死看门狗最大等待帧数（<c>4</c> 帧）。</summary>
    public const int DefaultStallWatchdogFrames = 4;

    [ThreadStatic]
    private static int _activeDrawDepth;

    private readonly int _requiredFrames;
    private readonly int _stallWatchdogFrames;
    private readonly Func<RenderingServer.ViewportUpdateMode>? _updateModeProbe;
    private SubViewportBakeState _state = SubViewportBakeState.Idle;
    private int _remainingFrames;
    private int _stallFramesElapsed;
    private long _bakeSerial;
    private long _readySerial;
    private long _watchdogFallbackCount;

    /// <summary>初始化子视口烘焙门控。</summary>
    /// <param name="requiredFrames">每次烘焙请求需要持续渲染的帧数（至少为 1，默认 <c>2</c> 帧以兼容 Godot 首帧布局与绘制）。</param>
    public SubViewportBakeGate(int requiredFrames = 2)
        : this(requiredFrames, DefaultStallWatchdogFrames, isHeadless: false, updateModeProbe: null)
    {
    }

    /// <summary>使用完整的看门狗阈值、无头回退与可注入 <see cref="RenderingServer.ViewportUpdateMode" /> 探针初始化烘焙门控。</summary>
    /// <param name="requiredFrames">每次烘焙请求所需的最少渲染帧数（至少为 1）。</param>
    /// <param name="stallWatchdogFrames">已提交绘制后等待 GPU 屏障的最大帧数上限（至少为 1，默认 <c>4</c>）。</param>
    /// <param name="isHeadless">当前是否运行于无头渲染器（为 <see langword="true" /> 时跳过 GPU 更新模式等待直接完成屏障）。</param>
    /// <param name="updateModeProbe">
    ///     可选可注入探针（返回目标 <see cref="SubViewport" /> 当前的 <see cref="RenderingServer.ViewportUpdateMode" />），
    ///     便于在纯托管单元测试中验证 GPU 完成信号与 4 帧看门狗超时恢复。
    /// </param>
    public SubViewportBakeGate(
        int requiredFrames,
        int stallWatchdogFrames,
        bool isHeadless = false,
        Func<RenderingServer.ViewportUpdateMode>? updateModeProbe = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(requiredFrames, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(stallWatchdogFrames, 1);
        _requiredFrames = requiredFrames;
        _stallWatchdogFrames = stallWatchdogFrames;
        IsHeadless = isHeadless;
        _updateModeProbe = updateModeProbe;
    }

    /// <summary>获取当前线程是否正处于 <see cref="DrawScope" /> 保护的 <c>_Draw()</c> 重入临界区内。</summary>
    public static bool IsInsideDraw => _activeDrawDepth > 0;

    /// <summary>获取当前 4 态 GPU 屏障状态。</summary>
    public SubViewportBakeState State => _state;

    /// <summary>获取或设置是否启用无头渲染回退模式。</summary>
    public bool IsHeadless
    {
        get;
        set;
    }

    /// <summary>获取配置的卡死看门狗等待帧数上限。</summary>
    public int StallWatchdogFrames => _stallWatchdogFrames;

    /// <summary>获取当前已提交烘焙状态连续等待 GPU 完成的帧数。</summary>
    public int StallFramesElapsed => _stallFramesElapsed;

    /// <summary>获取本次烘焙是否已渲染足够帧并通过 GPU 屏障进入就绪态。</summary>
    public bool IsReady => _state == SubViewportBakeState.Ready;

    /// <summary>
    ///     获取当前最新烘焙序列号是否已有就绪纹理可安全读取（仅在 <see cref="State" /> 为
    ///     <see cref="SubViewportBakeState.Ready" /> 且 <see cref="ReadySerial" /> 严格等于当前 <see cref="BakeSerial" /> 时为 <see langword="true" />）。
    /// </summary>
    public bool HasReadyTexture => _state == SubViewportBakeState.Ready && _readySerial > 0L && _readySerial == _bakeSerial;

    /// <summary>获取最近一次 <see cref="RequestBake" /> 分配的单调递增烘焙序列号。</summary>
    public long BakeSerial => _bakeSerial;

    /// <summary>获取最近一次完成就绪的烘焙序列号；尚未就绪或已重置时为 <c>0</c>。</summary>
    public long ReadySerial => _readySerial;

    /// <summary>获取最近一次就绪是否由看门狗超时兜底完成。</summary>
    public bool WasCompletedByWatchdog
    {
        get;
        private set;
    }

    /// <summary>获取累计触发看门狗超时兜底恢复的次数。</summary>
    public long WatchdogFallbackCount => _watchdogFallbackCount;

    /// <summary>获取当前帧是否仍需要触发子视口渲染。</summary>
    public bool ShouldRenderThisFrame =>
        _state == SubViewportBakeState.PendingDraw || (_state == SubViewportBakeState.DrawSubmitted && _remainingFrames > 0);

    /// <summary>获取当前剩余待烘焙帧数。</summary>
    public int RemainingFrames => _remainingFrames;

    /// <summary>
    ///     进入当前线程的 <c>_Draw()</c> 重入保护作用域；若当前线程已在绘制中，返回的 <see cref="DrawScope.Entered" /> 为 <see langword="false" />。
    /// </summary>
    /// <returns>退出时自动解除保护的零分配作用域令牌。</returns>
    public static DrawScope EnterDrawScope()
    {
        if (_activeDrawDepth > 0)
        {
            return new DrawScope(entered: false);
        }

        _activeDrawDepth = 1;
        return new DrawScope(entered: true);
    }

    /// <summary>
    ///     尝试为当前烘焙门控进入 <c>_Draw()</c> 重入保护作用域；若已发生重入则返回 <see langword="false" />。
    /// </summary>
    /// <param name="scope">成功进入时输出作用域令牌，退出时自动释放线程静态守卫。</param>
    /// <returns>未发生重入并成功进入返回 <see langword="true" />。</returns>
    public bool TryBeginDraw(out DrawScope scope)
    {
        if (_activeDrawDepth > 0)
        {
            scope = default;
            return false;
        }

        _activeDrawDepth = 1;
        scope = new DrawScope(entered: true);
        if (_state == SubViewportBakeState.PendingDraw)
        {
            _state = SubViewportBakeState.DrawSubmitted;
            _stallFramesElapsed = 0;
        }

        return true;
    }

    /// <summary>请求重新烘焙子视口：递增序列号使旧纹理失效、清除就绪态并进入 <see cref="SubViewportBakeState.PendingDraw" />。</summary>
    /// <param name="framesOverride">可选覆写本次烘焙所需帧数。</param>
    public void RequestBake(int? framesOverride = null)
    {
        _ = RequestBakeWithSerial(framesOverride);
    }

    /// <summary>
    ///     请求重新烘焙子视口并返回为本次请求分配的单调递增序列号（<see cref="BakeSerial" />）。
    /// </summary>
    /// <param name="framesOverride">可选覆写本次烘焙所需帧数。</param>
    /// <returns>为本次烘焙分配的新单调递增序列号。</returns>
    public long RequestBakeWithSerial(int? framesOverride = null)
    {
        var frames = framesOverride ?? _requiredFrames;
        ArgumentOutOfRangeException.ThrowIfLessThan(frames, 1, nameof(framesOverride));
        _bakeSerial++;
        _remainingFrames = frames;
        _stallFramesElapsed = 0;
        WasCompletedByWatchdog = false;
        _state = SubViewportBakeState.PendingDraw;
        return _bakeSerial;
    }

    /// <summary>
    ///     显式通知门控 <c>_Draw()</c> 已提交绘制，将状态由 <see cref="SubViewportBakeState.PendingDraw" /> 推进至
    ///     <see cref="SubViewportBakeState.DrawSubmitted" />。
    /// </summary>
    /// <returns>发生有效状态转移时返回 <see langword="true" />。</returns>
    public bool MarkDrawSubmitted()
    {
        if (_state != SubViewportBakeState.PendingDraw)
        {
            return false;
        }

        _state = SubViewportBakeState.DrawSubmitted;
        _stallFramesElapsed = 0;
        return true;
    }

    /// <summary>
    ///     在每次渲染帧推进后调用：推进 4 态 GPU 屏障（<c>PendingDraw -&gt; DrawSubmitted -&gt; Ready</c>）、
    ///     评估可选 <see cref="RenderingServer.ViewportUpdateMode" /> 就绪探针、无头回退与 4 帧卡死看门狗。
    /// </summary>
    /// <returns>若本帧刚完成烘焙转入 <see cref="SubViewportBakeState.Ready" /> 返回 <see langword="true" />。</returns>
    public bool OnFrameRendered() => PollReadiness(probeOverride: null);

    /// <summary>
    ///     使用可选探针覆写推进一帧并检测离屏烘焙是否完成 GPU 同步屏障（纯托管可测试核心）。
    /// </summary>
    /// <param name="probeOverride">本次轮询临时使用的 <see cref="RenderingServer.ViewportUpdateMode" /> 探针；为空时使用构造注入的探针。</param>
    /// <returns>若本次轮询刚好将门控推进至 <see cref="SubViewportBakeState.Ready" /> 返回 <see langword="true" />。</returns>
    public bool PollReadiness(Func<RenderingServer.ViewportUpdateMode>? probeOverride)
    {
        if (_state is SubViewportBakeState.Idle or SubViewportBakeState.Ready)
        {
            return false;
        }

        if (IsHeadless)
        {
            if (_remainingFrames > 0)
            {
                _remainingFrames--;
            }

            return CompleteBarrier(byWatchdog: false);
        }

        if (_remainingFrames > 0)
        {
            _remainingFrames--;
        }

        if (_state == SubViewportBakeState.PendingDraw)
        {
            _state = SubViewportBakeState.DrawSubmitted;
            if (_remainingFrames > 0)
            {
                return false;
            }
        }
        else if (_remainingFrames > 0)
        {
            return false;
        }

        var probe = probeOverride ?? _updateModeProbe;
        if (probe is null)
        {
            return CompleteBarrier(byWatchdog: false);
        }

        var mode = probe();
        if (mode == RenderingServer.ViewportUpdateMode.Disabled)
        {
            return CompleteBarrier(byWatchdog: false);
        }

        _stallFramesElapsed++;
        if (_stallFramesElapsed >= _stallWatchdogFrames)
        {
            return CompleteBarrier(byWatchdog: true);
        }

        return false;
    }

    /// <summary>
    ///     使用实时 <see cref="RenderingServer.ViewportGetUpdateMode" /> 探针与自动无头检测轮询目标 <see cref="SubViewport" /> 的烘焙就绪状态。
    /// </summary>
    /// <param name="viewport">目标子视口。</param>
    /// <returns>若本次轮询刚好进入 <see cref="SubViewportBakeState.Ready" /> 返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Queries live Godot DisplayServer and RenderingServer.ViewportGetUpdateMode.")]
    public bool PollViewportReadiness(SubViewport viewport)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        if (!GodotObject.IsInstanceValid(viewport))
        {
            return false;
        }

        if (!IsHeadless && string.Equals(DisplayServer.GetName(), "headless", StringComparison.OrdinalIgnoreCase))
        {
            IsHeadless = true;
        }

        return PollReadiness(() => RenderingServer.ViewportGetUpdateMode(viewport.GetViewportRid()));
    }

    /// <summary>重置门控回 <see cref="SubViewportBakeState.Idle" /> 状态并清除就绪序列号（保留单调递增的 <see cref="BakeSerial" />）。</summary>
    public void Reset()
    {
        _state = SubViewportBakeState.Idle;
        _remainingFrames = 0;
        _stallFramesElapsed = 0;
        _readySerial = 0L;
        WasCompletedByWatchdog = false;
    }

    /// <summary>将门控状态直接同步到指定 <see cref="SubViewport" /> 的更新模式（在 <c>_Draw()</c> 重入期内自动跳过以防止递归重绘）。</summary>
    /// <param name="viewport">目标子视口。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot SubViewport RenderTargetUpdateMode.")]
    public void ApplyTo(SubViewport viewport)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        if (IsInsideDraw || !GodotObject.IsInstanceValid(viewport))
        {
            return;
        }

        viewport.RenderTargetUpdateMode = ShouldRenderThisFrame
            ? SubViewport.UpdateMode.Once
            : SubViewport.UpdateMode.Disabled;
    }

    private bool CompleteBarrier(bool byWatchdog)
    {
        _remainingFrames = 0;
        _stallFramesElapsed = 0;
        _state = SubViewportBakeState.Ready;
        _readySerial = _bakeSerial;
        WasCompletedByWatchdog = byWatchdog;
        if (byWatchdog)
        {
            _watchdogFallbackCount++;
        }

        return true;
    }

    /// <summary>
    ///     基于线程静态计数器的零分配 <c>_Draw()</c> 重入保护作用域令牌。
    /// </summary>
    public readonly struct DrawScope : IDisposable
    {
        private readonly bool _entered;

        internal DrawScope(bool entered)
        {
            _entered = entered;
        }

        /// <summary>获取本次作用域是否成功进入临界区（为 <see langword="false" /> 表示检测到重入）。</summary>
        public bool Entered => _entered;

        /// <summary>释放当前线程的 <c>_Draw()</c> 重入守卫。</summary>
        public void Dispose()
        {
            if (_entered && _activeDrawDepth > 0)
            {
                _activeDrawDepth--;
            }
        }
    }
}
