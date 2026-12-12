// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Scene;

namespace GFramework.Godot.Scene;

/// <summary>标准转场遮罩。子类提供遮罩控件、进度渲染和可选提示内容。</summary>
/// <remarks>在 Godot 主线程串行调用。子类在入树后初始化控件，成功闭幕后须揭幕；离树时调用基类清理。</remarks>
public abstract partial class GodotSceneTransitionCurtain : CanvasLayer, ISceneTransitionCurtain
{
    private bool _active;
    private bool _skip;
    private bool _showTip;
    private CancellationTokenSource? _lifetime;

    /// <summary>拦截输入的全屏控件。</summary>
    protected abstract Control Curtain
    {
        get;
    }

    /// <summary>可选的提示卡片。</summary>
    protected virtual Control? TipLayer => null;

    /// <summary>准备下一次遮罩，返回是否展示提示。</summary>
    /// <returns>本次是否启用提示层。</returns>
    protected virtual bool PrepareTransition() => false;

    /// <summary>更新遮罩进度，0 表示透明，1 表示完全遮挡。</summary>
    /// <param name="progress">零到一之间的遮罩进度。</param>
    protected virtual void SetProgress(float progress) => Curtain.Modulate = new Color(Curtain.Modulate, progress);

    /// <summary>闭幕时间。</summary>
    protected virtual double CloseSeconds => 0.22;

    /// <summary>开幕时间。</summary>
    protected virtual double OpenSeconds => 0.24;

    /// <summary>提示可跳过停留时间。</summary>
    protected virtual double HoldSeconds => 1.4;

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

        GetViewport().SetInputAsHandled();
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
            _showTip = PrepareTransition() && TipLayer is not null;
            if (TipLayer is { } tip)
            {
                tip.Visible = _showTip;
                SetAlpha(0);
            }

            Curtain.Visible = true;
            Curtain.MouseFilter = Control.MouseFilterEnum.Stop;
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
            if (_showTip)
            {
                var elapsed = 0d;
                using var hold = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _lifetime!.Token);
                var tree = GetTree();
                while (elapsed < HoldSeconds && !_skip && _active)
                {
                    var frame = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    void Next() => frame.TrySetResult();
                    tree.ProcessFrame += Next;
                    try
                    {
                        await frame.Task.WaitAsync(hold.Token).ConfigureAwait(true);
                    }
                    finally
                    {
                        if (GodotObject.IsInstanceValid(tree))
                        {
                            tree.ProcessFrame -= Next;
                        }
                    }

                    hold.Token.ThrowIfCancellationRequested();
                    elapsed += GetProcessDeltaTime();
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

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(token, _lifetime.Token);
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        setter(from);
        var tween = CreateTween().SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Cubic);
        try
        {
            tween.Finished += () => done.TrySetResult();
            tween.TweenMethod(Callable.From(setter), from, to, seconds);
            await done.Task.WaitAsync(linked.Token).ConfigureAwait(true);
        }
        finally
        {
            if (GodotObject.IsInstanceValid(tween))
            {
                tween.Kill();
            }
        }
    }

    /// <summary>停止动画并解除输入拦截。</summary>
    public void HideImmediately()
    {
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
    }

    /// <inheritdoc />
    public override void _ExitTree() => HideImmediately();
}
