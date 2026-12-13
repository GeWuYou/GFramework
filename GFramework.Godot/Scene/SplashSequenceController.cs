// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Scene;

/// <summary>
///     驱动多张启动开屏幻灯片状态迁移的纯托管状态机，负责阶段推进、跳过防抖、快速淡出与无障碍降级。
/// </summary>
/// <remarks>
///     该控制器不依赖任何 Godot 原生场景树节点，可在纯托管单元测试中确定性验证所有边界条件；
///     宿主覆盖层（如 <see cref="GodotSplashOverlay" />）只需在每帧传入帧间隔并订阅生命周期事件即可完成渲染编排。
/// </remarks>
public sealed class SplashSequenceController
{
    private readonly SplashSlideDescriptor[] _slides;
    private readonly SplashSlideTiming[] _effectiveTimings;
    private readonly SplashPlaybackOptions _options;
    private readonly double _skipCooldownSeconds;
    private readonly double _showSkipHintAfterSeconds;
    private readonly double _maxFrameDeltaSeconds;

    private SplashSlidePhase _phase = SplashSlidePhase.Idle;
    private int _currentSlideIndex = -1;
    private double _phaseElapsed;
    private double _activePhaseDuration;
    private double _slideVisibleElapsed;
    private float _fadeOutStartOpacity = 1f;
    private bool _isSkippingCurrentFadeOut;
    private bool _skipAllRequested;

    /// <summary>
    ///     使用指定幻灯片描述列表与可选播放配置初始化启动开屏序列控制器。
    /// </summary>
    /// <param name="slides">按顺序播放的幻灯片描述集合。</param>
    /// <param name="options">可选的全局播放配置；为 <see langword="null" /> 时使用默认配置。</param>
    /// <exception cref="ArgumentNullException"><paramref name="slides" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentException"><paramref name="slides" /> 包含 <see langword="null" /> 元素时抛出。</exception>
    public SplashSequenceController(
        IReadOnlyList<SplashSlideDescriptor> slides,
        SplashPlaybackOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(slides);

        _options = options ?? new SplashPlaybackOptions();
        _skipCooldownSeconds = SplashSlideTiming.SanitizeDuration(_options.SkipCooldownSeconds);
        _showSkipHintAfterSeconds = SplashSlideTiming.SanitizeDuration(_options.ShowSkipHintAfterSeconds);
        _maxFrameDeltaSeconds = SplashSlideTiming.SanitizeDuration(_options.MaxFrameDeltaSeconds);

        _slides = new SplashSlideDescriptor[slides.Count];
        _effectiveTimings = new SplashSlideTiming[slides.Count];
        for (var i = 0; i < slides.Count; i++)
        {
            var slide = slides[i] ?? throw new ArgumentException("Slide descriptors cannot contain null entries.", nameof(slides));
            _slides[i] = slide;
            _effectiveTimings[i] = (slide.Timing ?? SplashSlideTiming.Default).ResolveEffective(_options.ReducedMotion);
        }

        CurrentProgress = BuildIdleProgress();
    }

    /// <summary>
    ///     每当序列进入一张新的幻灯片时触发，事件参数包含该幻灯片的从零索引。
    /// </summary>
    public event EventHandler<SplashSlideEnteredEventArgs>? SlideEntered;

    /// <summary>
    ///     当整个启动开屏序列自然播放结束或被跳过完成时触发（至多触发一次）。
    /// </summary>
    public event EventHandler? SequenceCompleted;

    /// <summary>
    ///     获取一个值，指示序列是否已调用 <see cref="Start" />。
    /// </summary>
    public bool IsStarted
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取一个值，指示整个序列是否已完成。
    /// </summary>
    public bool IsCompleted => _phase == SplashSlidePhase.Completed;

    /// <summary>
    ///     获取当前幻灯片的从零索引；未开始或已完成时为 <c>-1</c>。
    /// </summary>
    public int CurrentSlideIndex => _currentSlideIndex;

    /// <summary>
    ///     获取序列自启动以来累计推进的有效秒数。
    /// </summary>
    public double ElapsedSeconds
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取当前帧计算出的只读播放进度快照。
    /// </summary>
    public SplashSlideProgress CurrentProgress
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取一个值，指示当前是否已满足显示角落跳过提示的条件。
    /// </summary>
    public bool ShouldShowSkipHint =>
        IsStarted &&
        !IsCompleted &&
        _currentSlideIndex >= 0 &&
        _slides[_currentSlideIndex].AllowSkip &&
        ElapsedSeconds >= _showSkipHintAfterSeconds;

    /// <summary>
    ///     启动开屏序列。当幻灯片列表为空或配置为立即跳过时直接完成而不进入任何幻灯片。
    /// </summary>
    /// <returns>启动后的初始进度快照。</returns>
    public SplashSlideProgress Start()
    {
        if (IsStarted)
        {
            return CurrentProgress;
        }

        IsStarted = true;
        if (ShouldCompleteImmediately())
        {
            CompleteSequence();
            return CurrentProgress;
        }

        EnterSlide(0);
        return CurrentProgress;
    }

    /// <summary>
    ///     按帧时间增量推进状态机并更新 <see cref="CurrentProgress" />。
    /// </summary>
    /// <param name="deltaSeconds">本帧经过的秒数；非有限或非正值将被安全忽略。</param>
    /// <returns>推进后的进度快照。</returns>
    public SplashSlideProgress Advance(double deltaSeconds)
    {
        if (!IsStarted || IsCompleted || !double.IsFinite(deltaSeconds) || deltaSeconds <= 0d)
        {
            return CurrentProgress;
        }

        // 钳制单帧最大增量，防止冷启动首帧加载卡顿将首张幻灯片的淡入阶段一次性跳过。
        var remaining = _maxFrameDeltaSeconds > 0d
            ? Math.Min(deltaSeconds, _maxFrameDeltaSeconds)
            : deltaSeconds;
        ElapsedSeconds += remaining;

        // 当单帧增量跨越当前阶段边界时，将剩余时间结转到下一阶段；仅在可见阶段累计 _slideVisibleElapsed，
        // 避免 Gap 间隔拉偏幻灯片自身的归一化动画进度。
        while (remaining > 0d && !IsCompleted)
        {
            var timeLeftInPhase = _activePhaseDuration - _phaseElapsed;
            if (remaining < timeLeftInPhase)
            {
                _phaseElapsed += remaining;
                if (_phase is SplashSlidePhase.FadeIn or SplashSlidePhase.Hold or SplashSlidePhase.FadeOut)
                {
                    _slideVisibleElapsed += remaining;
                }

                remaining = 0d;
                break;
            }

            remaining -= Math.Max(0d, timeLeftInPhase);
            if (_phase is SplashSlidePhase.FadeIn or SplashSlidePhase.Hold or SplashSlidePhase.FadeOut)
            {
                _slideVisibleElapsed += Math.Max(0d, timeLeftInPhase);
            }

            TransitionToNextPhase();
        }

        CurrentProgress = ComputeCurrentProgress();
        return CurrentProgress;
    }

    /// <summary>
    ///     请求跳过当前幻灯片或整个剩余序列。
    /// </summary>
    /// <param name="mode">跳过粒度。</param>
    /// <returns>请求被接纳时返回 <see langword="true" />；处于冷却期、已完成或当前幻灯片禁止跳过时返回 <see langword="false" />。</returns>
    public bool RequestSkip(SplashSkipMode mode)
    {
        if (!IsStarted || IsCompleted || _currentSlideIndex < 0)
        {
            return false;
        }

        if (ElapsedSeconds < _skipCooldownSeconds || !_slides[_currentSlideIndex].AllowSkip)
        {
            return false;
        }

        if (mode == SplashSkipMode.SkipAll)
        {
            _skipAllRequested = true;
        }

        if (_phase is SplashSlidePhase.FadeIn or SplashSlidePhase.Hold)
        {
            BeginAcceleratedFadeOut();
            return true;
        }

        if (_phase == SplashSlidePhase.FadeOut)
        {
            if (mode == SplashSkipMode.SkipAll || _isSkippingCurrentFadeOut)
            {
                FinishCurrentSlideImmediately();
                return true;
            }

            BeginAcceleratedFadeOut();
            return true;
        }

        if (_phase == SplashSlidePhase.Gap)
        {
            FinishCurrentSlideImmediately();
            return true;
        }

        return false;
    }

    /// <summary>
    ///     构造指定幻灯片在停留阶段的静态预览快照，供自动化截图与视觉验收使用。
    /// </summary>
    /// <param name="slideIndex">目标幻灯片的从零索引。</param>
    /// <param name="normalizedHoldProgress">停留阶段内的归一化进度（<c>0..1</c>）。</param>
    /// <returns>满不透明度的停留期快照。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="slideIndex" /> 超出范围时抛出。</exception>
    public SplashSlideProgress BuildPreviewSnapshot(int slideIndex, float normalizedHoldProgress = 0.5f)
    {
        if ((uint)slideIndex >= (uint)_slides.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(slideIndex));
        }

        var holdProgress = float.IsFinite(normalizedHoldProgress)
            ? Math.Clamp(normalizedHoldProgress, 0f, 1f)
            : 0.5f;

        var timing = _effectiveTimings[slideIndex];
        var visibleTotal = timing.VisibleDurationSeconds;
        var previewTime = timing.FadeInSeconds + (timing.HoldSeconds * holdProgress);
        var normalizedSlideTime = visibleTotal > 0d
            ? (float)Math.Clamp(previewTime / visibleTotal, 0d, 1d)
            : 0.5f;

        return new SplashSlideProgress(
            slideIndex,
            _slides.Length,
            SplashSlidePhase.Hold,
            holdProgress,
            1f,
            normalizedSlideTime,
            _options.ReducedMotion);
    }

    private bool ShouldCompleteImmediately()
    {
        return _slides.Length == 0 ||
               _options.SkipImmediately ||
               (_options.ReducedMotion && _options.ReducedMotionMode == SplashReducedMotionMode.SkipImmediately);
    }

    private void EnterSlide(int slideIndex)
    {
        while (slideIndex < _slides.Length)
        {
            _currentSlideIndex = slideIndex;
            _slideVisibleElapsed = 0d;
            _fadeOutStartOpacity = 1f;
            _isSkippingCurrentFadeOut = false;

            if (!TryEnterFirstActivePhase(slideIndex))
            {
                slideIndex++;
                continue;
            }

            // 必须先完成新幻灯片阶段与进度快照的发布再触发 SlideEntered，确保回调内读取 CurrentProgress
            // 或重入调用 RequestSkip 时状态一致，且外层立即返回不会覆盖回调产生的状态迁移。
            CurrentProgress = ComputeCurrentProgress();
            SlideEntered?.Invoke(this, new SplashSlideEnteredEventArgs(slideIndex));
            return;
        }

        CompleteSequence();
    }

    private bool TryEnterFirstActivePhase(int slideIndex)
    {
        var timing = _effectiveTimings[slideIndex];
        if (timing.FadeInSeconds > 0d)
        {
            SetPhase(SplashSlidePhase.FadeIn, timing.FadeInSeconds);
            return true;
        }

        if (timing.HoldSeconds > 0d)
        {
            SetPhase(SplashSlidePhase.Hold, timing.HoldSeconds);
            return true;
        }

        if (timing.FadeOutSeconds > 0d)
        {
            SetPhase(SplashSlidePhase.FadeOut, timing.FadeOutSeconds);
            return true;
        }

        if (HasTrailingGap(slideIndex, timing))
        {
            SetPhase(SplashSlidePhase.Gap, timing.GapAfterSeconds);
            return true;
        }

        return false;
    }

    private void TransitionToNextPhase()
    {
        var timing = _effectiveTimings[_currentSlideIndex];
        switch (_phase)
        {
            case SplashSlidePhase.FadeIn:
                if (timing.HoldSeconds > 0d)
                {
                    SetPhase(SplashSlidePhase.Hold, timing.HoldSeconds);
                    return;
                }

                if (timing.FadeOutSeconds > 0d)
                {
                    SetPhase(SplashSlidePhase.FadeOut, timing.FadeOutSeconds);
                    return;
                }

                AdvanceAfterFadeOut(timing);
                return;

            case SplashSlidePhase.Hold:
                if (timing.FadeOutSeconds > 0d)
                {
                    SetPhase(SplashSlidePhase.FadeOut, timing.FadeOutSeconds);
                    return;
                }

                AdvanceAfterFadeOut(timing);
                return;

            case SplashSlidePhase.FadeOut:
                AdvanceAfterFadeOut(timing);
                return;

            case SplashSlidePhase.Gap:
                EnterNextOrComplete();
                return;

            default:
                CompleteSequence();
                return;
        }
    }

    private void AdvanceAfterFadeOut(SplashSlideTiming timing)
    {
        if (!_skipAllRequested && !_isSkippingCurrentFadeOut && HasTrailingGap(_currentSlideIndex, timing))
        {
            SetPhase(SplashSlidePhase.Gap, timing.GapAfterSeconds);
            return;
        }

        EnterNextOrComplete();
    }

    private void BeginAcceleratedFadeOut()
    {
        var timing = _effectiveTimings[_currentSlideIndex];
        // 以当前真实不透明度作为快速淡出起点，避免在淡入中途跳过时透明度骤跳至 1 再回落造成闪屏。
        var currentOpacity = ComputeCurrentProgress().SlideOpacity;
        if (timing.SkipFadeOutSeconds <= 0d || currentOpacity <= 0.001f)
        {
            FinishCurrentSlideImmediately();
            return;
        }

        _fadeOutStartOpacity = currentOpacity;
        _isSkippingCurrentFadeOut = true;
        SetPhase(SplashSlidePhase.FadeOut, timing.SkipFadeOutSeconds);
        CurrentProgress = ComputeCurrentProgress();
    }

    private void FinishCurrentSlideImmediately()
    {
        EnterNextOrComplete();
        CurrentProgress = ComputeCurrentProgress();
    }

    private void EnterNextOrComplete()
    {
        if (_skipAllRequested || _currentSlideIndex + 1 >= _slides.Length)
        {
            CompleteSequence();
            return;
        }

        EnterSlide(_currentSlideIndex + 1);
    }

    private bool HasTrailingGap(int slideIndex, SplashSlideTiming timing)
    {
        return slideIndex < _slides.Length - 1 && timing.GapAfterSeconds > 0d;
    }

    private void SetPhase(SplashSlidePhase phase, double durationSeconds)
    {
        _phase = phase;
        _phaseElapsed = 0d;
        _activePhaseDuration = durationSeconds;
    }

    private void CompleteSequence()
    {
        if (_phase == SplashSlidePhase.Completed)
        {
            return;
        }

        _phase = SplashSlidePhase.Completed;
        _currentSlideIndex = -1;
        _phaseElapsed = 0d;
        _activePhaseDuration = 0d;
        CurrentProgress = new SplashSlideProgress(
            -1,
            _slides.Length,
            SplashSlidePhase.Completed,
            1f,
            0f,
            1f,
            _options.ReducedMotion);
        SequenceCompleted?.Invoke(this, EventArgs.Empty);
    }

    private SplashSlideProgress BuildIdleProgress()
    {
        return new SplashSlideProgress(
            -1,
            _slides.Length,
            SplashSlidePhase.Idle,
            0f,
            0f,
            0f,
            _options.ReducedMotion);
    }

    private SplashSlideProgress ComputeCurrentProgress()
    {
        if (_phase is SplashSlidePhase.Idle or SplashSlidePhase.Completed || _currentSlideIndex < 0)
        {
            return _phase == SplashSlidePhase.Completed
                ? new SplashSlideProgress(-1, _slides.Length, SplashSlidePhase.Completed, 1f, 0f, 1f, _options.ReducedMotion)
                : BuildIdleProgress();
        }

        var phaseProgress = _activePhaseDuration > 0d
            ? (float)Math.Clamp(_phaseElapsed / _activePhaseDuration, 0d, 1d)
            : 1f;
        var opacity = ComputeOpacity(_phase, phaseProgress, _fadeOutStartOpacity);
        var visibleDuration = _effectiveTimings[_currentSlideIndex].VisibleDurationSeconds;
        var slideNormalized = visibleDuration > 0d
            ? (float)Math.Clamp(_slideVisibleElapsed / visibleDuration, 0d, 1d)
            : 1f;

        return new SplashSlideProgress(
            _currentSlideIndex,
            _slides.Length,
            _phase,
            phaseProgress,
            opacity,
            slideNormalized,
            _options.ReducedMotion);
    }

    private static float ComputeOpacity(SplashSlidePhase phase, float phaseProgress, float fadeOutStartOpacity)
    {
        return phase switch
        {
            SplashSlidePhase.FadeIn => SmoothStep(phaseProgress),
            SplashSlidePhase.Hold => 1f,
            SplashSlidePhase.FadeOut => fadeOutStartOpacity * (1f - SmoothStep(phaseProgress)),
            _ => 0f,
        };
    }

    private static float SmoothStep(float value)
    {
        var clamped = Math.Clamp(value, 0f, 1f);
        return clamped * clamped * (3f - (2f * clamped));
    }
}
