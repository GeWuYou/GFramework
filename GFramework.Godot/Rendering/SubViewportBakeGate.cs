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
    private readonly int _maxStallRetries;
    private readonly Func<RenderingServer.ViewportUpdateMode>? _updateModeProbe;
    private SubViewportBakeState _state = SubViewportBakeState.Idle;
    private int _remainingFrames;
    private int _stallFramesElapsed;
    private int _stallRetriesUsed;
    private int _expectedCanvasDraws = 1;
    private int _completedCanvasDraws;
    private bool _requiresCanvasDrawCompletion;
    private ulong? _drawSubmittedFrame;
    private long _bakeSerial;
    private long _readySerial;
    private long _watchdogFallbackCount;
    private long _rearmRetryCount;

    /// <summary>初始化子视口烘焙门控。</summary>
    /// <param name="requiredFrames">每次烘焙请求需要持续渲染的帧数（至少为 1，默认 <c>2</c> 帧以兼容 Godot 首帧布局与绘制）。</param>
    public SubViewportBakeGate(int requiredFrames = 2)
        : this(requiredFrames, DefaultStallWatchdogFrames, maxStallRetries: 0, isHeadless: false, updateModeProbe: null)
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
        : this(requiredFrames, stallWatchdogFrames, maxStallRetries: 0, isHeadless, updateModeProbe)
    {
    }

    /// <summary>使用看门狗阈值、有限重武装重试次数、无头回退与可注入探针初始化烘焙门控。</summary>
    /// <param name="requiredFrames">每次烘焙请求所需的最少渲染帧数（至少为 1）。</param>
    /// <param name="stallWatchdogFrames">已提交绘制后等待 GPU 屏障的最大帧数上限（至少为 1，默认 <c>4</c>）。</param>
    /// <param name="maxStallRetries">触发看门狗超时后允许重新武装 <c>Once</c> 更新的最大重试次数（默认 <c>0</c> 表示直接走看门狗兜底）。</param>
    /// <param name="isHeadless">当前是否运行于无头渲染器（为 <see langword="true" /> 时跳过 GPU 更新模式等待直接完成屏障）。</param>
    /// <param name="updateModeProbe">可选可注入 <see cref="RenderingServer.ViewportUpdateMode" /> 探针。</param>
    /// <exception cref="ArgumentOutOfRangeException">帧数阈值小于 1 或重武装重试次数小于 0 时抛出。</exception>
    public SubViewportBakeGate(
        int requiredFrames,
        int stallWatchdogFrames,
        int maxStallRetries,
        bool isHeadless = false,
        Func<RenderingServer.ViewportUpdateMode>? updateModeProbe = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(requiredFrames, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(stallWatchdogFrames, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(maxStallRetries);
        _requiredFrames = requiredFrames;
        _stallWatchdogFrames = stallWatchdogFrames;
        _maxStallRetries = maxStallRetries;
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

    /// <summary>获取配置的最大看门狗重武装重试次数。</summary>
    public int MaxStallRetries => _maxStallRetries;

    /// <summary>获取当前已提交烘焙状态连续等待 GPU 完成的帧数。</summary>
    public int StallFramesElapsed => _stallFramesElapsed;

    /// <summary>获取当前烘焙轮次已消耗的重武装重试次数。</summary>
    public int StallRetriesUsed => _stallRetriesUsed;

    /// <summary>获取当前烘焙轮次预期参与绘制的画布总数。</summary>
    public int ExpectedCanvasDraws => _expectedCanvasDraws;

    /// <summary>获取当前烘焙轮次已完成提交的画布绘制次数。</summary>
    public int CompletedCanvasDraws => _completedCanvasDraws;

    /// <summary>获取最近一次提交绘制时记录的进程帧号；未指定帧号时为 <see langword="null" />。</summary>
    public ulong? DrawSubmittedFrame => _drawSubmittedFrame;

    /// <summary>获取本次烘焙是否已渲染足够帧并通过 GPU 屏障进入就绪态。</summary>
    public bool IsReady => _state == SubViewportBakeState.Ready;

    /// <summary>
    ///     获取当前最新烘焙序列号是否已有就绪纹理可安全读取（仅在 <see cref="State" /> 为
    ///     <see cref="SubViewportBakeState.Ready" /> 且 <see cref="ReadySerial" /> 严格等于当前 <see cref="BakeSerial" /> 时为 <see langword="true" />）。
    /// </summary>
    public bool HasReadyTexture => _state == SubViewportBakeState.Ready && _readySerial > 0L && _readySerial == _bakeSerial;

    /// <summary>获取最近一次 <see cref="RequestBake" /> 或 <see cref="BeginBake" /> 分配的单调递增烘焙序列号。</summary>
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

    /// <summary>获取累计因卡死看门狗触发重武装重试的次数。</summary>
    public long RearmRetryCount => _rearmRetryCount;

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
            if (_requiresCanvasDrawCompletion)
            {
                _ = NotifyCanvasDrawn();
            }
            else
            {
                _state = SubViewportBakeState.DrawSubmitted;
                _stallFramesElapsed = 0;
            }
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
    public long RequestBakeWithSerial(int? framesOverride = null) =>
        BeginBake(expectedCanvasDraws: 1, framesOverride: framesOverride, requireCanvasNotification: false);

    /// <summary>
    ///     启动一轮支持多画布绘制计数屏障的子视口烘焙，并返回新分配的单调递增序列号（<see cref="BakeSerial" />）。
    /// </summary>
    /// <param name="expectedCanvasDraws">本轮烘焙预期等待完成 <c>_Draw()</c> 通知的画布数量（至少为 1，默认 <c>1</c>）。</param>
    /// <param name="framesOverride">可选覆写本次烘焙所需渲染帧数。</param>
    /// <param name="requireCanvasNotification">
    ///     是否在单画布（<paramref name="expectedCanvasDraws" /> 为 1）时也严格等待 <see cref="NotifyCanvasDrawn" />
    ///     或 <see cref="MarkDrawSubmitted()" /> 后才允许轮询完成；多画布（大于 1）时始终严格等待全部画布绘制完成。
    /// </param>
    /// <returns>为本次烘焙分配的新单调递增序列号。</returns>
    /// <exception cref="ArgumentOutOfRangeException">画布数量或帧数小于 1 时抛出。</exception>
    public long BeginBake(
        int expectedCanvasDraws = 1,
        int? framesOverride = null,
        bool requireCanvasNotification = false)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(expectedCanvasDraws, 1);
        var frames = framesOverride ?? _requiredFrames;
        ArgumentOutOfRangeException.ThrowIfLessThan(frames, 1, nameof(framesOverride));
        _bakeSerial++;
        _remainingFrames = frames;
        _stallFramesElapsed = 0;
        _stallRetriesUsed = 0;
        _expectedCanvasDraws = expectedCanvasDraws;
        _completedCanvasDraws = 0;
        _requiresCanvasDrawCompletion = expectedCanvasDraws > 1 || requireCanvasNotification;
        _drawSubmittedFrame = null;
        WasCompletedByWatchdog = false;
        _state = SubViewportBakeState.PendingDraw;
        return _bakeSerial;
    }

    /// <summary>
    ///     通知门控一个画布已完成本轮 <c>_Draw()</c> 提交；当计数达到 <see cref="ExpectedCanvasDraws" /> 时自动推进至
    ///     <see cref="SubViewportBakeState.DrawSubmitted" />。
    /// </summary>
    /// <param name="currentFrame">可选提交绘制时的进程帧号；提供后将激活跨帧就绪守卫，避免同帧误判完成。</param>
    /// <returns>本次通知刚好满足全部画布计数并将状态推进至 <see cref="SubViewportBakeState.DrawSubmitted" /> 时返回 <see langword="true" />。</returns>
    public bool NotifyCanvasDrawn(ulong? currentFrame = null)
    {
        if (_state != SubViewportBakeState.PendingDraw)
        {
            return false;
        }

        if (_completedCanvasDraws < _expectedCanvasDraws)
        {
            _completedCanvasDraws++;
        }

        if (_completedCanvasDraws < _expectedCanvasDraws)
        {
            return false;
        }

        _state = SubViewportBakeState.DrawSubmitted;
        _stallFramesElapsed = 0;
        _drawSubmittedFrame = currentFrame;
        return true;
    }

    /// <summary>
    ///     显式通知门控 <c>_Draw()</c> 已提交绘制，将状态由 <see cref="SubViewportBakeState.PendingDraw" /> 推进至
    ///     <see cref="SubViewportBakeState.DrawSubmitted" />。
    /// </summary>
    /// <returns>发生有效状态转移时返回 <see langword="true" />。</returns>
    public bool MarkDrawSubmitted() => MarkDrawSubmittedCore(submittedFrame: null);

    /// <summary>
    ///     显式通知门控 <c>_Draw()</c> 已在指定进程帧号提交绘制，激活跨帧就绪守卫并推进至
    ///     <see cref="SubViewportBakeState.DrawSubmitted" />。
    /// </summary>
    /// <param name="submittedFrame">提交绘制时对应的进程帧号（如 <c>Engine.GetProcessFrames()</c>）。</param>
    /// <returns>发生有效状态转移时返回 <see langword="true" />。</returns>
    public bool MarkDrawSubmitted(ulong submittedFrame) => MarkDrawSubmittedCore(submittedFrame);

    private bool MarkDrawSubmittedCore(ulong? submittedFrame)
    {
        if (_state != SubViewportBakeState.PendingDraw)
        {
            return false;
        }

        _completedCanvasDraws = Math.Max(_completedCanvasDraws, _expectedCanvasDraws);
        _state = SubViewportBakeState.DrawSubmitted;
        _stallFramesElapsed = 0;
        _drawSubmittedFrame = submittedFrame;
        return true;
    }

    /// <summary>
    ///     在每次渲染帧推进后调用：推进 4 态 GPU 屏障（<c>PendingDraw -&gt; DrawSubmitted -&gt; Ready</c>）、
    ///     评估可选 <see cref="RenderingServer.ViewportUpdateMode" /> 就绪探针、无头回退与看门狗。
    /// </summary>
    /// <returns>若本帧刚完成烘焙转入 <see cref="SubViewportBakeState.Ready" /> 返回 <see langword="true" />。</returns>
    public bool OnFrameRendered() => PollReadiness(probeOverride: null, currentFrame: null, onRearm: null);

    /// <summary>
    ///     使用可选探针覆写推进一帧并检测离屏烘焙是否完成 GPU 同步屏障（纯托管可测试核心）。
    /// </summary>
    /// <param name="probeOverride">本次轮询临时使用的 <see cref="RenderingServer.ViewportUpdateMode" /> 探针；为空时使用构造注入的探针。</param>
    /// <returns>若本次轮询刚好将门控推进至 <see cref="SubViewportBakeState.Ready" /> 返回 <see langword="true" />。</returns>
    public bool PollReadiness(Func<RenderingServer.ViewportUpdateMode>? probeOverride) =>
        PollReadiness(probeOverride, currentFrame: null, onRearm: null);

    /// <summary>
    ///     使用可选探针、跨帧守卫帧号与看门狗重武装回调推进一帧并检测离屏烘焙是否完成 GPU 同步屏障（纯托管可测试核心）。
    /// </summary>
    /// <param name="probeOverride">本次轮询临时使用的 <see cref="RenderingServer.ViewportUpdateMode" /> 探针；为空时使用构造注入的探针。</param>
    /// <param name="currentFrame">可选当前进程帧号；若不大于 <see cref="DrawSubmittedFrame" /> 则保持等待不推进完成。</param>
    /// <param name="onRearm">触发有限重武装重试时执行的回调（用于重新下发 <c>Once</c> 更新模式）。</param>
    /// <returns>若本次轮询刚好将门控推进至 <see cref="SubViewportBakeState.Ready" /> 返回 <see langword="true" />。</returns>
    public bool PollReadiness(
        Func<RenderingServer.ViewportUpdateMode>? probeOverride,
        ulong? currentFrame,
        Action? onRearm = null)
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

        if (IsBlockedByCanvasOrSameFrameBarrier(currentFrame))
        {
            return false;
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

        return EvaluateUpdateModeProbe(probeOverride ?? _updateModeProbe, currentFrame, onRearm);
    }

    private bool IsBlockedByCanvasOrSameFrameBarrier(ulong? currentFrame)
    {
        if (_state == SubViewportBakeState.PendingDraw &&
            _requiresCanvasDrawCompletion &&
            _completedCanvasDraws < _expectedCanvasDraws)
        {
            return true;
        }

        return _state == SubViewportBakeState.DrawSubmitted &&
               _drawSubmittedFrame.HasValue &&
               currentFrame.HasValue &&
               currentFrame.Value <= _drawSubmittedFrame.Value;
    }

    private bool EvaluateUpdateModeProbe(
        Func<RenderingServer.ViewportUpdateMode>? probe,
        ulong? currentFrame,
        Action? onRearm)
    {
        if (probe is null || probe() == RenderingServer.ViewportUpdateMode.Disabled)
        {
            return CompleteBarrier(byWatchdog: false);
        }

        _stallFramesElapsed++;
        if (_stallFramesElapsed < _stallWatchdogFrames)
        {
            return false;
        }

        if (_stallRetriesUsed < _maxStallRetries)
        {
            // 已提交绘制的画布命令会由渲染服务器缓存，重武装仅重新触发 Once 渲染，
            // 必须保留已达标的画布计数并停留在 DrawSubmitted，避免严格通知模式下永久卡死在 PendingDraw。
            _stallRetriesUsed++;
            _rearmRetryCount++;
            _stallFramesElapsed = 0;
            _remainingFrames = Math.Max(1, _requiredFrames);
            _drawSubmittedFrame = currentFrame;
            _state = SubViewportBakeState.DrawSubmitted;
            onRearm?.Invoke();
            return false;
        }

        return CompleteBarrier(byWatchdog: true);
    }

    /// <summary>
    ///     使用实时 <see cref="RenderingServer.ViewportGetUpdateMode" /> 探针、跨帧守卫、有限重武装与自动无头检测
    ///     轮询目标 <see cref="SubViewport" /> 的烘焙就绪状态。
    /// </summary>
    /// <param name="viewport">目标子视口。</param>
    /// <returns>若本次轮询刚好进入 <see cref="SubViewportBakeState.Ready" /> 返回 <see langword="true" />。</returns>
    [ExcludeFromCodeCoverage(Justification = "Queries live Godot DisplayServer, Engine, and RenderingServer.")]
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

        var rid = viewport.GetViewportRid();
        return PollReadiness(
            () => RenderingServer.ViewportGetUpdateMode(rid),
            currentFrame: Engine.GetProcessFrames(),
            onRearm: () => RearmViewport(viewport, rid));
    }

    /// <summary>重置门控回 <see cref="SubViewportBakeState.Idle" /> 状态并清除就绪序列号（保留单调递增的 <see cref="BakeSerial" />）。</summary>
    public void Reset()
    {
        _state = SubViewportBakeState.Idle;
        _remainingFrames = 0;
        _stallFramesElapsed = 0;
        _stallRetriesUsed = 0;
        _completedCanvasDraws = 0;
        _requiresCanvasDrawCompletion = false;
        _drawSubmittedFrame = null;
        _readySerial = 0L;
        WasCompletedByWatchdog = false;
    }

    /// <summary>将门控状态直接同步到指定 <see cref="SubViewport" /> 的更新模式（在 <c>_Draw()</c> 重入期内自动跳过以防止递归重绘）。</summary>
    /// <param name="viewport">目标子视口。</param>
    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot SubViewport and RenderingServer update mode.")]
    public void ApplyTo(SubViewport viewport)
    {
        ArgumentNullException.ThrowIfNull(viewport);
        if (IsInsideDraw || !GodotObject.IsInstanceValid(viewport))
        {
            return;
        }

        if (ShouldRenderThisFrame)
        {
            RearmViewport(viewport, viewport.GetViewportRid());
        }
        else
        {
            viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        }
    }

    [ExcludeFromCodeCoverage(Justification = "Mutates live Godot SubViewport and RenderingServer update mode.")]
    private static void RearmViewport(SubViewport viewport, Rid rid)
    {
        if (IsInsideDraw || !GodotObject.IsInstanceValid(viewport))
        {
            return;
        }

        viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        RenderingServer.ViewportSetUpdateMode(rid, RenderingServer.ViewportUpdateMode.Once);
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
