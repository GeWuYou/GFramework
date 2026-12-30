// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using GFramework.Godot.Coroutine;

namespace GFramework.Godot.Scene;

/// <summary>
///     通用全屏启动开屏覆盖层：在独立高优先级 <see cref="CanvasLayer" /> 上串行播放多张自定义幻灯片，
///     统一处理全屏底色防闪烁遮盖、输入隔离与任意键跳过、无障碍降级、冒烟直通及静帧截图预览。
/// </summary>
/// <remarks>
///     所有公开成员均须在 Godot 主线程调用。启动阶段可在挂载主菜单前先调用 <see cref="CoverWithBackground" />
///     避免底层界面闪露一帧，待宿主就绪后再调用 <see cref="PlayAsync" /> 顺序播放并在最终遮罩淡出前释放输入拦截。
/// </remarks>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and CanvasLayer runtime.")]
public partial class GodotSplashOverlay : CanvasLayer
{
    /// <summary>
    ///     覆盖层的默认渲染层级，位于常规 UI 与场景转场帷幕之上。
    /// </summary>
    public const int DefaultLayer = 120;

    private readonly SplashModalSuspendState _modalSuspend = new();
    private ColorRect? _backdrop;
    private Control? _stage;
    private Label? _skipHintLabel;
    private Control? _activeSlideControl;
    private GodotSplashSlide? _activeSlide;
    private SplashSequenceController? _controller;
    private CancellationTokenSource? _lifetime;
    private ulong _sessionVersion;
    private bool _isPlaying;
    private bool _blockInput;

    /// <summary>
    ///     获取一个值，指示当前是否正在播放开屏序列（包含最终底色淡出阶段）。
    /// </summary>
    public bool IsPlaying => _isPlaying;

    /// <summary>
    ///     获取一个值，指示开屏覆盖层当前是否因 <see cref="SuspendForModalAsync(Func{Task}, CancellationToken)" /> 而临时让出层级与输入拦截。
    /// </summary>
    public bool IsSuspendedForModal => _modalSuspend.IsSuspended;

    /// <inheritdoc />
    public override void _Ready()
    {
        if (Layer == 1)
        {
            Layer = DefaultLayer;
        }

        ProcessMode = ProcessModeEnum.Always;
        EnsureVisualTree();
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!_blockInput)
        {
            return;
        }

        // CoverWithBackground 在 PlayAsync 启动前即开启 _blockInput，此时 _controller 尚未创建；
        // 仍须吞掉键盘、手柄与鼠标事件，避免隐藏在底层的菜单在启动间隙被误触发。
        if (_controller is not null)
        {
            HandleActiveInput(@event);
        }

        GetViewport()?.SetInputAsHandled();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        HideImmediately();
    }

    /// <summary>
    ///     在执行启动前模态交互（例如存档冲突或损坏决策确认框）期间临时挂起开屏遮罩与输入拦截，
    ///     防止位于默认 <see cref="DefaultLayer" />（120）的开屏覆盖层遮挡并吞掉模态对话框输入造成死锁；
    ///     支持嵌套调用，并在模态任务完成或抛出异常后安全恢复先前的显隐与输入拦截状态。
    /// </summary>
    /// <param name="modalAction">需要以可交互状态执行的异步模态操作。</param>
    /// <param name="cancellationToken">可选取消令牌（进入挂起前检查）。</param>
    /// <returns>模态操作完成后的异步任务。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="modalAction" /> 为 <see langword="null" /> 时抛出。</exception>
    public async Task SuspendForModalAsync(Func<Task> modalAction, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(modalAction);
        cancellationToken.ThrowIfCancellationRequested();

        _ = await SuspendForModalAsync(
            async () =>
            {
                await modalAction().ConfigureAwait(true);
                return true;
            },
            cancellationToken).ConfigureAwait(true);
    }

    /// <summary>
    ///     在执行带返回值的启动前模态交互期间临时挂起开屏遮罩与输入拦截，完成后恢复先前的覆盖状态并返回模态结果。
    /// </summary>
    /// <typeparam name="TResult">模态交互返回值类型。</typeparam>
    /// <param name="modalAction">需要以可交互状态执行的异步模态操作。</param>
    /// <param name="cancellationToken">可选取消令牌（进入挂起前检查）。</param>
    /// <returns>模态交互返回值。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="modalAction" /> 为 <see langword="null" /> 时抛出。</exception>
    public async Task<TResult> SuspendForModalAsync<TResult>(
        Func<Task<TResult>> modalAction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(modalAction);
        cancellationToken.ThrowIfCancellationRequested();

        var enteredOuterSuspend = _modalSuspend.Enter(
            _sessionVersion,
            wasVisible: Visible,
            wasBlockingInput: _blockInput,
            wasBackdropVisible: _backdrop is not null && GodotObject.IsInstanceValid(_backdrop) && _backdrop.Visible,
            backdropMouseFilter: _backdrop is not null && GodotObject.IsInstanceValid(_backdrop)
                ? _backdrop.MouseFilter
                : Control.MouseFilterEnum.Ignore);

        if (enteredOuterSuspend)
        {
            _blockInput = false;
            Visible = false;
            if (_backdrop is not null && GodotObject.IsInstanceValid(_backdrop))
            {
                _backdrop.MouseFilter = Control.MouseFilterEnum.Ignore;
            }
        }

        try
        {
            return await modalAction().ConfigureAwait(true);
        }
        finally
        {
            var restore = _modalSuspend.Exit(_sessionVersion);
            if (restore.ShouldRestore && GodotObject.IsInstanceValid(this))
            {
                Visible = restore.Visible;
                _blockInput = restore.BlockInput;
                if (_backdrop is not null && GodotObject.IsInstanceValid(_backdrop))
                {
                    _backdrop.Visible = restore.BackdropVisible;
                    _backdrop.MouseFilter = restore.BackdropMouseFilter;
                }
            }
        }
    }

    /// <summary>
    ///     在主菜单或其他底层界面挂载前立即以纯色遮盖全屏并阻断输入，防止冷启动首帧闪烁。
    /// </summary>
    /// <param name="backgroundColor">全屏遮罩底色。</param>
    public void CoverWithBackground(Color backgroundColor)
    {
        EnsureVisualTree();
        _blockInput = true;
        _backdrop!.Color = backgroundColor;
        _backdrop.Modulate = Colors.White;
        _backdrop.Visible = true;
        _backdrop.MouseFilter = Control.MouseFilterEnum.Stop;
    }

    /// <summary>
    ///     按顺序异步播放指定的开屏幻灯片序列，并在结束后平滑淡出底层遮罩。
    /// </summary>
    /// <param name="slides">要播放的幻灯片序列。</param>
    /// <param name="options">可选播放配置。</param>
    /// <param name="onRevealStarting">所有幻灯片结束、底层遮罩即将淡出显露主界面时触发的可选回调（适合淡入主菜单音乐）。</param>
    /// <param name="cancellationToken">外部取消令牌。</param>
    /// <returns>完整序列与底色揭幕结束后的异步任务。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="slides" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">覆盖层尚未入树或已有播放正在进行时抛出。</exception>
    public async Task PlayAsync(
        IReadOnlyList<GodotSplashSlide> slides,
        SplashPlaybackOptions? options = null,
        Action? onRevealStarting = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(slides);
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsInsideTree())
        {
            throw new InvalidOperationException("The splash overlay must be inside the scene tree before playing.");
        }

        if (_isPlaying)
        {
            throw new InvalidOperationException("A splash sequence is already playing.");
        }

        var resolvedOptions = options ?? new SplashPlaybackOptions();
        if (ShouldBypassPlayback(slides, resolvedOptions))
        {
            HideImmediately();
            onRevealStarting?.Invoke();
            return;
        }

        EnsureVisualTree();
        var descriptors = BuildDescriptors(slides);
        var controller = new SplashSequenceController(descriptors, resolvedOptions);
        await ExecutePlaybackAsync(slides, controller, resolvedOptions, onRevealStarting, cancellationToken)
            .ConfigureAwait(true);
    }

    private async Task ExecutePlaybackAsync(
        IReadOnlyList<GodotSplashSlide> slides,
        SplashSequenceController controller,
        SplashPlaybackOptions resolvedOptions,
        Action? onRevealStarting,
        CancellationToken cancellationToken)
    {
        // 每次播放分配唯一单调递增会话版本号，确保被 ShowPreviewSlide 或新一轮 PlayAsync 顶替后，
        // 旧任务的 finally 清理不会误伤新会话的共享控件与可见状态。
        var sessionVersion = ++_sessionVersion;
        using var sessionLifetime = new CancellationTokenSource();
        _controller = controller;
        _lifetime = sessionLifetime;
        _isPlaying = true;
        _blockInput = true;

        var revealNotified = false;
        void NotifyRevealOnce()
        {
            if (revealNotified || _sessionVersion != sessionVersion)
            {
                return;
            }

            revealNotified = true;
            onRevealStarting?.Invoke();
        }

        try
        {
            PrepareVisualsForPlayback(resolvedOptions);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, sessionLifetime.Token);
            await RunSequenceLoopAsync(slides, controller, resolvedOptions, linked.Token).ConfigureAwait(true);

            if (_sessionVersion != sessionVersion)
            {
                return;
            }

            await RevealBackdropAsync(resolvedOptions, NotifyRevealOnce, linked.Token).ConfigureAwait(true);
        }
        finally
        {
            if (ReferenceEquals(_lifetime, sessionLifetime))
            {
                _lifetime = null;
            }

            if (_sessionVersion == sessionVersion)
            {
                HideImmediately();
                // 本次会话已完成自身视觉复位；若因外部取消提前结束且节点仍在场景树内，
                // 仍须补发一次揭幕回调，避免调用方依赖该回调启动的主界面音乐或状态缺失。
                if (!revealNotified && IsInsideTree())
                {
                    revealNotified = true;
                    onRevealStarting?.Invoke();
                }
            }
        }
    }

    private async Task RevealBackdropAsync(
        SplashPlaybackOptions resolvedOptions,
        Action notifyRevealOnce,
        CancellationToken cancellationToken)
    {
        DetachActiveSlide();
        HideSkipHint();
        _blockInput = false;
        _backdrop!.MouseFilter = Control.MouseFilterEnum.Ignore;
        notifyRevealOnce();

        var fadeOutSeconds = ResolveFinalFadeOutSeconds(resolvedOptions);
        if (fadeOutSeconds > 0d)
        {
            await FadeBackdropOutAsync(fadeOutSeconds, cancellationToken).ConfigureAwait(true);
        }
    }

    /// <summary>
    ///     同步挂载并展示指定索引幻灯片在停留期的静止画面，供无头或隔离虚拟显示截图验收使用。
    /// </summary>
    /// <param name="slides">幻灯片序列。</param>
    /// <param name="slideIndex">目标幻灯片的从零索引。</param>
    /// <param name="options">可选播放配置。</param>
    /// <param name="normalizedHoldProgress">停留阶段归一化进度（<c>0..1</c>）。</param>
    /// <exception cref="ArgumentNullException"><paramref name="slides" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="slideIndex" /> 超出范围时抛出。</exception>
    public void ShowPreviewSlide(
        IReadOnlyList<GodotSplashSlide> slides,
        int slideIndex,
        SplashPlaybackOptions? options = null,
        float normalizedHoldProgress = 0.5f)
    {
        ArgumentNullException.ThrowIfNull(slides);
        if ((uint)slideIndex >= (uint)slides.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(slideIndex));
        }

        HideImmediately();
        var resolvedOptions = options ?? new SplashPlaybackOptions();
        var descriptors = BuildDescriptors(slides);
        var controller = new SplashSequenceController(descriptors, resolvedOptions);
        var snapshot = controller.BuildPreviewSnapshot(slideIndex, normalizedHoldProgress);

        EnsureVisualTree();
        CoverWithBackground(resolvedOptions.BackgroundColor);
        // 静帧预览仅用于离线或截图观测，不拦截外部输入。
        _blockInput = false;
        MountSlide(slides[slideIndex], invokeEntered: false);
        ApplyProgressToActiveSlide(snapshot);

        if (!string.IsNullOrWhiteSpace(resolvedOptions.SkipHintText) && slides[slideIndex].AllowSkip)
        {
            _skipHintLabel!.Text = resolvedOptions.SkipHintText;
            _skipHintLabel.Visible = true;
            _skipHintLabel.Modulate = new Color(0.82f, 0.86f, 0.92f, 0.58f);
        }
    }

    /// <summary>
    ///     立即停止当前播放、释放临时幻灯片节点并隐藏遮罩与提示，恢复底层界面输入。
    /// </summary>
    public void HideImmediately()
    {
        // 先推进会话版本并取消在途令牌，使被中断的 PlayAsync 立即失去共享状态所有权。
        _sessionVersion++;
        _modalSuspend.InvalidateOnHide();
        _isPlaying = false;
        _blockInput = false;
        _controller = null;

        if (_lifetime is { } lifetime)
        {
            _lifetime = null;
            lifetime.Cancel();
        }

        // 即使自定义幻灯片的 OnExiting 回调抛出异常，也必须保证节点卸载、提示隐藏与底色遮罩复位全部完成。
        try
        {
            DetachActiveSlide();
        }
        finally
        {
            HideSkipHint();
            ResetBackdropVisuals();
        }
    }

    private void ResetBackdropVisuals()
    {
        if (_backdrop is not null && GodotObject.IsInstanceValid(_backdrop))
        {
            _backdrop.Visible = false;
            _backdrop.MouseFilter = Control.MouseFilterEnum.Ignore;
            _backdrop.Modulate = Colors.White;
        }
    }

    private static bool ShouldBypassPlayback(IReadOnlyList<GodotSplashSlide> slides, SplashPlaybackOptions options)
    {
        return slides.Count == 0 ||
               options.SkipImmediately ||
               (options.ReducedMotion && options.ReducedMotionMode == SplashReducedMotionMode.SkipImmediately);
    }

    private static SplashSlideDescriptor[] BuildDescriptors(IReadOnlyList<GodotSplashSlide> slides)
    {
        var descriptors = new SplashSlideDescriptor[slides.Count];
        for (var i = 0; i < slides.Count; i++)
        {
            var slide = slides[i] ?? throw new ArgumentException("Slides cannot contain null entries.", nameof(slides));
            descriptors[i] = slide.ToDescriptor();
        }

        return descriptors;
    }

    private static double ResolveFinalFadeOutSeconds(SplashPlaybackOptions options)
    {
        var raw = SplashSlideTiming.SanitizeDuration(options.FinalBackdropFadeOutSeconds);
        return options.ReducedMotion ? Math.Min(raw, 0.16) : raw;
    }

    private void PrepareVisualsForPlayback(SplashPlaybackOptions options)
    {
        CoverWithBackground(options.BackgroundColor);
        if (!string.IsNullOrWhiteSpace(options.SkipHintText))
        {
            _skipHintLabel!.Text = options.SkipHintText;
            _skipHintLabel.Visible = true;
            _skipHintLabel.Modulate = new Color(0.82f, 0.86f, 0.92f, 0f);
        }
        else
        {
            HideSkipHint();
        }
    }

    private async Task RunSequenceLoopAsync(
        IReadOnlyList<GodotSplashSlide> slides,
        SplashSequenceController controller,
        SplashPlaybackOptions options,
        CancellationToken cancellationToken)
    {
        var hasSkipHintText = !string.IsNullOrWhiteSpace(options.SkipHintText);
        var hintAlpha = 0f;

        void OnSlideEntered(object? sender, SplashSlideEnteredEventArgs args)
        {
            MountSlide(slides[args.SlideIndex], invokeEntered: true);
        }

        controller.SlideEntered += OnSlideEntered;
        try
        {
            var progress = controller.Start();
            ApplyProgressToActiveSlide(progress);

            var lastTicks = Stopwatch.GetTimestamp();
            while (!controller.IsCompleted)
            {
                await WaitForNextFrameAsync(cancellationToken).ConfigureAwait(true);
                var nowTicks = Stopwatch.GetTimestamp();
                if (_modalSuspend.IsSuspended)
                {
                    // 模态挂起期间冻结开屏时间线，防止后台消耗幻灯片展示时长。
                    lastTicks = nowTicks;
                    continue;
                }

                // 使用未受 Engine.TimeScale 影响的墙钟增量，确保 TimeScale == 0 时开屏序列仍按真实时间推进而不死锁。
                var delta = Math.Min(
                    GodotSceneTransitionCurtain.ComputeUnscaledDeltaSeconds(lastTicks, nowTicks, Stopwatch.Frequency),
                    0.25d);
                lastTicks = nowTicks;
                progress = controller.Advance(delta);
                ApplyProgressToActiveSlide(progress);

                if (hasSkipHintText)
                {
                    hintAlpha = UpdateSkipHintAlpha(hintAlpha, controller.ShouldShowSkipHint, delta);
                }
            }
        }
        finally
        {
            controller.SlideEntered -= OnSlideEntered;
        }
    }

    private void MountSlide(GodotSplashSlide slide, bool invokeEntered)
    {
        DetachActiveSlide();

        var control = slide.CreateContent()
                      ?? throw new InvalidOperationException("Splash slide CreateContent delegate returned null.");
        control.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        control.MouseFilter = Control.MouseFilterEnum.Ignore;
        control.Modulate = new Color(control.Modulate, 0f);

        _stage!.AddChild(control);
        _activeSlideControl = control;
        _activeSlide = slide;

        if (invokeEntered)
        {
            slide.OnEntered?.Invoke();
        }
    }

    private void ApplyProgressToActiveSlide(SplashSlideProgress progress)
    {
        if (_activeSlideControl is null || !GodotObject.IsInstanceValid(_activeSlideControl))
        {
            return;
        }

        _activeSlideControl.Modulate = new Color(
            _activeSlideControl.Modulate.R,
            _activeSlideControl.Modulate.G,
            _activeSlideControl.Modulate.B,
            progress.SlideOpacity);
        _activeSlide?.OnUpdate?.Invoke(_activeSlideControl, progress);
    }

    private void DetachActiveSlide()
    {
        var exiting = _activeSlide;
        var control = _activeSlideControl;
        _activeSlide = null;
        _activeSlideControl = null;

        // 先清空字段并在 finally 中执行节点移除与释放，避免 OnExiting 抛错导致旧控件滞留场景树。
        try
        {
            exiting?.OnExiting?.Invoke();
        }
        finally
        {
            if (control is not null && GodotObject.IsInstanceValid(control))
            {
                control.GetParent()?.RemoveChild(control);
                control.QueueFree();
            }
        }
    }

    private float UpdateSkipHintAlpha(float currentAlpha, bool shouldShow, double deltaSeconds)
    {
        if (_skipHintLabel is null || !GodotObject.IsInstanceValid(_skipHintLabel))
        {
            return 0f;
        }

        var target = shouldShow ? 0.56f : 0f;
        var step = (float)Math.Clamp(deltaSeconds * 2.4, 0d, 1d);
        var next = currentAlpha + ((target - currentAlpha) * step);
        _skipHintLabel.Modulate = new Color(0.82f, 0.86f, 0.92f, next);
        return next;
    }

    private void HideSkipHint()
    {
        if (_skipHintLabel is not null && GodotObject.IsInstanceValid(_skipHintLabel))
        {
            _skipHintLabel.Visible = false;
            _skipHintLabel.Modulate = new Color(0.82f, 0.86f, 0.92f, 0f);
        }
    }

    private void HandleActiveInput(InputEvent @event)
    {
        if (_controller is null)
        {
            return;
        }

        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape } ||
            (@event.IsActionPressed(CachedNames.UiCancel) && !@event.IsEcho()))
        {
            _controller.RequestSkip(SplashSkipMode.SkipAll);
            return;
        }

        if (@event is InputEventMouseButton { Pressed: true } or
            InputEventKey { Pressed: true, Echo: false } or
            InputEventJoypadButton { Pressed: true } or
            InputEventScreenTouch { Pressed: true })
        {
            _controller.RequestSkip(SplashSkipMode.SkipCurrentSlide);
        }
    }

    private async Task FadeBackdropOutAsync(double durationSeconds, CancellationToken cancellationToken)
    {
        var elapsed = 0d;
        var lastTicks = Stopwatch.GetTimestamp();
        while (elapsed < durationSeconds)
        {
            await WaitForNextFrameAsync(cancellationToken).ConfigureAwait(true);
            var nowTicks = Stopwatch.GetTimestamp();
            elapsed += Math.Min(
                GodotSceneTransitionCurtain.ComputeUnscaledDeltaSeconds(lastTicks, nowTicks, Stopwatch.Frequency),
                0.10d);
            lastTicks = nowTicks;
            var t = (float)Math.Clamp(elapsed / durationSeconds, 0d, 1d);
            var alpha = 1f - (t * t * (3f - (2f * t)));
            if (_backdrop is not null && GodotObject.IsInstanceValid(_backdrop))
            {
                _backdrop.Modulate = new Color(1f, 1f, 1f, alpha);
            }
        }
    }

    private ValueTask<Variant[]> WaitForNextFrameAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var tree = GetTree();
        var source = PooledSignalValueTaskSource.Rent();
        var error = source.Connect(tree, SceneTree.SignalName.ProcessFrame, arity: 0, cancellationToken, CancellationToken.None);
        if (error != Error.Ok)
        {
            return ValueTask.FromException<Variant[]>(
                new InvalidOperationException($"Failed to connect one-shot ProcessFrame listener: {error}."));
        }

        return new ValueTask<Variant[]>(source, source.Token);
    }

    private void EnsureVisualTree()
    {
        if (_backdrop is not null && GodotObject.IsInstanceValid(_backdrop))
        {
            return;
        }

        _backdrop = new ColorRect
        {
            Name = "SplashBackdrop",
            Color = new Color(0.031f, 0.039f, 0.059f, 1f),
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_backdrop);

        _stage = new Control
        {
            Name = "SplashStage",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _stage.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_stage);

        var hintMargin = new MarginContainer
        {
            Name = "SkipHintMargin",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        hintMargin.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        hintMargin.AddThemeConstantOverride(CachedNames.MarginRight, 28);
        hintMargin.AddThemeConstantOverride(CachedNames.MarginBottom, 22);
        AddChild(hintMargin);

        _skipHintLabel = new Label
        {
            Name = "SkipHintLabel",
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
            Modulate = new Color(0.82f, 0.86f, 0.92f, 0f),
        };
        _skipHintLabel.AddThemeFontSizeOverride(CachedNames.FontSize, 13);
        hintMargin.AddChild(_skipHintLabel);
    }

    private static class CachedNames
    {
        /// <summary>取消/跳过动作名。</summary>
        public static readonly StringName UiCancel = new("ui_cancel");

        /// <summary>右侧边距主题常量名。</summary>
        public static readonly StringName MarginRight = new("margin_right");

        /// <summary>底部边距主题常量名。</summary>
        public static readonly StringName MarginBottom = new("margin_bottom");

        /// <summary>字体大小主题覆写名。</summary>
        public static readonly StringName FontSize = new("font_size");
    }

    /// <summary>
    ///     纯托管的模态挂起状态机：支持嵌套挂起计数、首层状态快照以及在挂起期间调用 <see cref="HideImmediately" /> 后的安全失效判定。
    /// </summary>
    internal sealed class SplashModalSuspendState
    {
        private int _depth;
        private ulong _capturedSessionVersion;
        private bool _invalidated;
        private bool _savedVisible;
        private bool _savedBlockInput;
        private bool _savedBackdropVisible;
        private Control.MouseFilterEnum _savedBackdropMouseFilter;

        /// <summary>获取当前是否处于至少一层模态挂起状态。</summary>
        public bool IsSuspended => _depth > 0;

        /// <summary>获取当前嵌套挂起深度。</summary>
        public int Depth => _depth;

        /// <summary>进入一层模态挂起；仅当从 0 进入 1 时记录快照并返回 <see langword="true" />。</summary>
        /// <param name="sessionVersion">当前播放会话版本号。</param>
        /// <param name="wasVisible">挂起前覆盖层可见性。</param>
        /// <param name="wasBlockingInput">挂起前是否拦截输入。</param>
        /// <param name="wasBackdropVisible">挂起前底色遮罩可见性。</param>
        /// <param name="backdropMouseFilter">挂起前底色遮罩鼠标过滤模式。</param>
        /// <returns>若为最外层挂起需要实际隐藏覆盖层则返回 <see langword="true" />。</returns>
        public bool Enter(
            ulong sessionVersion,
            bool wasVisible,
            bool wasBlockingInput,
            bool wasBackdropVisible,
            Control.MouseFilterEnum backdropMouseFilter)
        {
            _depth++;
            if (_depth > 1)
            {
                return false;
            }

            _capturedSessionVersion = sessionVersion;
            _invalidated = false;
            _savedVisible = wasVisible;
            _savedBlockInput = wasBlockingInput;
            _savedBackdropVisible = wasBackdropVisible;
            _savedBackdropMouseFilter = backdropMouseFilter;
            return true;
        }

        /// <summary>在挂起期间显式隐藏覆盖层时标记快照失效，避免模态结束后误恢复旧遮罩。</summary>
        public void InvalidateOnHide()
        {
            if (_depth > 0)
            {
                _invalidated = true;
            }
        }

        /// <summary>退出一层模态挂起并在最外层退出时计算是否应恢复先前视觉状态。</summary>
        /// <param name="currentSessionVersion">退出时的当前会话版本号。</param>
        /// <returns>是否应恢复以及待恢复的状态字段。</returns>
        public ModalSuspendRestore Exit(ulong currentSessionVersion)
        {
            if (_depth <= 0)
            {
                return default;
            }

            _depth--;
            if (_depth > 0)
            {
                return default;
            }

            var shouldRestore = !_invalidated && _capturedSessionVersion == currentSessionVersion;
            return new ModalSuspendRestore(
                shouldRestore,
                _savedVisible,
                _savedBlockInput,
                _savedBackdropVisible,
                _savedBackdropMouseFilter);
        }
    }

    /// <summary>退出最外层模态挂起时的恢复指令快照。</summary>
    /// <param name="ShouldRestore">是否应恢复先前视觉与输入拦截状态。</param>
    /// <param name="Visible">待恢复的覆盖层可见性。</param>
    /// <param name="BlockInput">待恢复的输入拦截状态。</param>
    /// <param name="BackdropVisible">待恢复的底色遮罩可见性。</param>
    /// <param name="BackdropMouseFilter">待恢复的底色遮罩鼠标过滤模式。</param>
    internal readonly record struct ModalSuspendRestore(
        bool ShouldRestore,
        bool Visible,
        bool BlockInput,
        bool BackdropVisible,
        Control.MouseFilterEnum BackdropMouseFilter);
}
