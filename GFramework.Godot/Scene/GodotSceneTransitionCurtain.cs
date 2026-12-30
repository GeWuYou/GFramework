// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using GFramework.Game.Abstractions.Scene;
using GFramework.Godot.Coroutine;

namespace GFramework.Godot.Scene;

/// <summary>标准转场遮罩。子类提供遮罩控件、进度渲染和可选提示内容。</summary>
/// <remarks>在 Godot 主线程串行调用。子类在入树后初始化控件，成功闭幕后须揭幕；离树时调用基类清理。</remarks>
public abstract partial class GodotSceneTransitionCurtain : CanvasLayer, ISceneTransitionCurtain
{
    private bool _active;
    private bool _skip;
    private bool _showTip;
    private CancellationTokenSource? _lifetime;
    private string? _cachedShaderProgressParameterName;
    private StringName? _cachedShaderProgressParameter;

    /// <summary>初始化标准转场遮罩，默认启用 <see cref="Node.ProcessModeEnum.Always" /> 以保证场景树暂停期间仍可安全过渡。</summary>
    protected GodotSceneTransitionCurtain()
    {
        ProcessMode = ProcessModeEnum.Always;
    }

    /// <summary>拦截输入的全屏控件。</summary>
    protected abstract Control Curtain
    {
        get;
    }

    /// <summary>可选的提示卡片。</summary>
    protected virtual Control? TipLayer => null;

    /// <summary>可选的着色器进度参数名；非空且 <see cref="Curtain" /> 挂载 <see cref="ShaderMaterial" /> 时由默认 <see cref="SetProgress" /> 自动写入。</summary>
    protected virtual string? ShaderProgressParameter => null;

    /// <summary>准备下一次遮罩，返回是否展示提示。</summary>
    /// <returns>本次是否启用提示层。</returns>
    protected virtual bool PrepareTransition() => false;

    /// <summary>更新遮罩进度，0 表示透明，1 表示完全遮挡。</summary>
    /// <param name="progress">零到一之间的遮罩进度。</param>
    protected virtual void SetProgress(float progress)
    {
        if (ResolveShaderProgressParameterName() is { } parameterName && Curtain.Material is ShaderMaterial material)
        {
            material.SetShaderParameter(parameterName, progress);
            return;
        }

        Curtain.Modulate = new Color(Curtain.Modulate, progress);
    }

    private StringName? ResolveShaderProgressParameterName()
    {
        var parameter = ShaderProgressParameter;
        if (string.IsNullOrWhiteSpace(parameter))
        {
            return null;
        }

        if (!string.Equals(_cachedShaderProgressParameterName, parameter, StringComparison.Ordinal))
        {
            _cachedShaderProgressParameterName = parameter;
            _cachedShaderProgressParameter = new StringName(parameter);
        }

        return _cachedShaderProgressParameter;
    }

    /// <summary>闭幕时间。</summary>
    protected virtual double CloseSeconds => 0.22;

    /// <summary>开幕时间。</summary>
    protected virtual double OpenSeconds => 0.24;

    /// <summary>提示可跳过停留时间。</summary>
    protected virtual double HoldSeconds => 1.4;

    /// <summary>是否启用无障碍减少动态模式；启用时直接跳至起止进度而跳过补间动画与提示停留。</summary>
    protected virtual bool ReducedMotion => false;

    /// <summary>获取转场遮罩当前是否处于活动锁输入窗口中。</summary>
    public bool IsTransitionActive => _active;

    /// <summary>
    ///     转场开始进入遮罩拦截窗口时触发；默认主动释放当前视口 GUI 焦点，防止转场期间按钮或输入框被键盘误触发。
    /// </summary>
    protected virtual void OnTransitionBegin()
    {
        if (IsInsideTree())
        {
            GetViewport()?.GuiReleaseFocus();
        }
    }

    /// <summary>
    ///     转场退出遮罩拦截窗口（正常揭幕完成、异常中止或节点离树）时成对触发，供子类恢复自定义表现状态。
    /// </summary>
    protected virtual void OnTransitionEnd()
    {
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!_active)
        {
            return;
        }

        if (@event is InputEventMouseButton { Pressed: true } or InputEventKey { Pressed: true, Echo: false }
            or InputEventJoypadButton { Pressed: true } or InputEventScreenTouch { Pressed: true })
        {
            _skip = true;
        }

        GetViewport()?.SetInputAsHandled();
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (_active)
        {
            GetViewport()?.SetInputAsHandled();
        }
    }

    /// <inheritdoc />
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (_active)
        {
            GetViewport()?.SetInputAsHandled();
        }
    }

    /// <inheritdoc />
    public override void _ShortcutInput(InputEvent @event)
    {
        if (_active)
        {
            GetViewport()?.SetInputAsHandled();
        }
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">遮罩尚未入树或已经闭幕，不能保证切换期间的输入隔离。</exception>
    public async Task CloseAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsInsideTree())
        {
            throw new InvalidOperationException("The curtain must be in the scene tree before closing.");
        }

        if (_active)
        {
            throw new InvalidOperationException("The curtain is already closed.");
        }

        _lifetime = new CancellationTokenSource();
        _active = true;
        _skip = false;
        try
        {
            Curtain.Visible = true;
            Curtain.MouseFilter = Control.MouseFilterEnum.Stop;
            OnTransitionBegin();
            _showTip = PrepareTransition() && TipLayer is not null;
            if (TipLayer is { } tip)
            {
                tip.Visible = _showTip;
                SetAlpha(0);
            }

            await AnimateAsync(SetProgress, 0, 1, CloseSeconds, cancellationToken).ConfigureAwait(true);
            if (_showTip)
            {
                await AnimateAsync(SetAlpha, 0, 1, 0.14, cancellationToken).ConfigureAwait(true);
            }
        }
        catch
        {
            HideImmediately();
            throw;
        }
    }

    /// <inheritdoc />
    public async Task OpenAsync(CancellationToken cancellationToken = default)
    {
        if (!_active)
        {
            return;
        }

        try
        {
            if (_showTip && !ReducedMotion)
            {
                var elapsed = 0d;
                using var hold = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime!.Token);
                var tree = GetTree();
                var lastTicks = Stopwatch.GetTimestamp();
                while (elapsed < HoldSeconds && !_skip && _active)
                {
                    await WaitForProcessFrameAsync(tree, hold.Token).ConfigureAwait(true);
                    hold.Token.ThrowIfCancellationRequested();
                    var nowTicks = Stopwatch.GetTimestamp();
                    // 使用未受 Engine.TimeScale 影响的墙钟帧增量，避免 TimeScale == 0 时转场停留死锁。
                    elapsed += ComputeUnscaledDeltaSeconds(lastTicks, nowTicks, Stopwatch.Frequency);
                    lastTicks = nowTicks;
                }

                await AnimateAsync(SetAlpha, 1, 0, 0.14, cancellationToken).ConfigureAwait(true);
            }

            await AnimateAsync(SetProgress, 1, 0, OpenSeconds, cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            HideImmediately();
        }
    }

    private static ValueTask<Variant[]> WaitForProcessFrameAsync(SceneTree tree, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var source = PooledSignalValueTaskSource.Rent();
        var error = source.Connect(tree, SceneTree.SignalName.ProcessFrame, arity: 0, cancellationToken, CancellationToken.None);
        if (error != Error.Ok)
        {
            return ValueTask.FromException<Variant[]>(
                new InvalidOperationException($"Failed to connect one-shot ProcessFrame listener: {error}."));
        }

        return new ValueTask<Variant[]>(source, source.Token);
    }

    private void SetAlpha(float alpha)
    {
        if (TipLayer is { } tip)
        {
            tip.Modulate = new Color(tip.Modulate, alpha);
        }
    }

    private async Task AnimateAsync(Action<float> setter, float from, float to, double seconds, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (_lifetime is null)
        {
            throw new OperationCanceledException();
        }

        if (ReducedMotion || !double.IsFinite(seconds) || seconds <= 0d)
        {
            setter(to);
            return;
        }

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, _lifetime.Token);
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        setter(from);
        var tween = CreateTween()
            .SetPauseMode(Tween.TweenPauseMode.Process)
            .SetIgnoreTimeScale(ignore: true)
            .SetEase(Tween.EaseType.InOut)
            .SetTrans(Tween.TransitionType.Cubic);
        var finishedCallable = Callable.From(() => done.TrySetResult());
        try
        {
            tween.Connect(Tween.SignalName.Finished, finishedCallable, (uint)GodotObject.ConnectFlags.OneShot);
            tween.TweenMethod(Callable.From(setter), from, to, seconds);
            await done.Task.WaitAsync(linked.Token).ConfigureAwait(true);
        }
        finally
        {
            if (GodotObject.IsInstanceValid(tween))
            {
                if (tween.IsConnected(Tween.SignalName.Finished, finishedCallable))
                {
                    tween.Disconnect(Tween.SignalName.Finished, finishedCallable);
                }

                tween.Kill();
            }
        }
    }

    /// <summary>在静止满幕状态下展示转场与可选提示层（供自动化截图或视觉检查使用，不启动过渡动画）。</summary>
    /// <param name="showTip">是否同时展示提示层。</param>
    public void ShowPreview(bool showTip = true)
    {
        if (!IsInsideTree() || !GodotObject.IsInstanceValid(Curtain))
        {
            return;
        }

        Curtain.Visible = true;
        SetProgress(1f);
        if (GodotObject.IsInstanceValid(TipLayer))
        {
            TipLayer!.Visible = showTip;
            SetAlpha(showTip ? 1f : 0f);
        }
    }

    /// <summary>停止动画、解除输入拦截，并在先前处于活动转场窗口时触发 <see cref="OnTransitionEnd" />。</summary>
    public virtual void HideImmediately()
    {
        var wasActive = _active;
        _active = false;
        _lifetime?.Cancel();
        _lifetime?.Dispose();
        _lifetime = null;
        if (GodotObject.IsInstanceValid(Curtain))
        {
            Curtain.Visible = false;
            Curtain.MouseFilter = Control.MouseFilterEnum.Ignore;
            SetProgress(0);
        }

        if (GodotObject.IsInstanceValid(TipLayer))
        {
            TipLayer!.Visible = false;
            SetAlpha(0);
        }

        if (wasActive)
        {
            OnTransitionEnd();
        }
    }

    /// <summary>
    ///     根据高精度计时器前后刻度计算未受 <c>Engine.TimeScale</c> 影响的帧时间增量（秒，纯托管可测试辅助）。
    /// </summary>
    /// <param name="previousTicks">上一帧刻度。</param>
    /// <param name="currentTicks">当前帧刻度。</param>
    /// <param name="frequency">计时器频率（每秒刻度数）。</param>
    /// <returns>非负有限秒数。</returns>
    internal static double ComputeUnscaledDeltaSeconds(long previousTicks, long currentTicks, long frequency)
    {
        if (frequency <= 0 || currentTicks <= previousTicks)
        {
            return 0d;
        }

        return (double)(currentTicks - previousTicks) / frequency;
    }

    /// <inheritdoc />
    public override void _ExitTree() => HideImmediately();
}
