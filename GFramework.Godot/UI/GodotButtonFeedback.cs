// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;

namespace GFramework.Godot.UI;

/// <summary>单个按钮的交互反馈绑定。重复绑定复用同一实例，节点退出时复位。</summary>
public sealed class GodotButtonFeedback : IDisposable
{
    private static readonly ConditionalWeakTable<BaseButton, GodotButtonFeedback> Bindings = [];
    private readonly BaseButton _button;
    private readonly Func<bool>? _reducedMotion;
    private readonly Action<bool, bool, bool>? _render;
    private readonly float _hoverScale;
    private readonly float _pressedScale;
    private Vector2? _resting;
    private WeakReference<Tween>? _tweenRef;
    private Callable? _tweenFinishedCallable;
    private long _tweenGeneration;
    private Vector2 _pivot;
    private Vector2 _appliedPivotCompensation;
    private bool _disabled;
    private bool _down;
    private bool _disposed;

    private GodotButtonFeedback(BaseButton button, float hoverScale, float pressedScale,
        Func<bool>? reducedMotion, Action<bool, bool, bool>? render)
    {
        _button = button;
        _disabled = button.Disabled;
        _hoverScale = hoverScale;
        _pressedScale = pressedScale;
        _reducedMotion = reducedMotion;
        _render = render;
        button.ButtonDown += Press;
        button.ButtonUp += Release;
        button.MouseEntered += Update;
        button.MouseExited += Update;
        button.FocusEntered += Update;
        button.FocusExited += Update;
        button.VisibilityChanged += Update;
        button.Resized += OnResized;
        button.Draw += CheckDisabled;
        button.TreeExiting += Reset;
    }

    /// <summary>绑定悬停、聚焦与按压。提供 render 时仅报告三种状态，不改动控件布局。</summary>
    /// <param name="button">目标原生按钮。</param>
    /// <param name="hoverScale">悬停或聚焦相对缩放。</param>
    /// <param name="pressedScale">按下时的相对缩放。</param>
    /// <param name="reducedMotion">读取当前减少动效设置。</param>
    /// <param name="render">自定义悬停、聚焦和按压渲染，接管缩放行为。</param>
    /// <returns>已有或新建的绑定，调用 Dispose 解除绑定。</returns>
    /// <exception cref="ArgumentNullException">目标按钮为空引用。</exception>
    /// <remarks>只在原生线程绑定。重复调用沿用第一次配置，修改配置前先释放原绑定。退出场景树会复位状态，永久移除时调用 Dispose。</remarks>
    public static GodotButtonFeedback Attach(BaseButton button, float hoverScale = 1.025f, float pressedScale = 0.97f,
        Func<bool>? reducedMotion = null, Action<bool, bool, bool>? render = null)
    {
        ArgumentNullException.ThrowIfNull(button);
        return Bindings.GetValue(button, b => new GodotButtonFeedback(b, hoverScale, pressedScale, reducedMotion, render));
    }

    /// <summary>
    ///     绑定零缩放锐利亮度调制反馈预设（通过调整 <see cref="CanvasItem.SelfModulate" /> 实现悬停提亮与按压压暗），
    ///     完全不改动控件 <c>Scale</c> 与 <c>PivotOffset</c>，彻底避免像素或位图字体的次像素模糊与边缘抖动。
    /// </summary>
    /// <param name="button">目标原生按钮。</param>
    /// <param name="hoverBrightness">悬停或聚焦时的 RGB 亮度倍率（默认 <c>1.12f</c>）。</param>
    /// <param name="pressedBrightness">按压时的 RGB 亮度倍率（默认 <c>0.88f</c>）。</param>
    /// <param name="reducedMotion">读取当前减少动效设置的可选委托。</param>
    /// <returns>已有或新建的反馈绑定实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="button" /> 为 <see langword="null" /> 时抛出。</exception>
    public static GodotButtonFeedback AttachLuminance(
        BaseButton button,
        float hoverBrightness = 1.12f,
        float pressedBrightness = 0.88f,
        Func<bool>? reducedMotion = null)
    {
        ArgumentNullException.ThrowIfNull(button);
        var restingModulate = button.SelfModulate;
        return Attach(
            button,
            hoverScale: 1f,
            pressedScale: 1f,
            reducedMotion: reducedMotion,
            render: (hovered, focused, pressed) =>
            {
                if (!GodotObject.IsInstanceValid(button))
                {
                    return;
                }

                button.SelfModulate = ComputeLuminanceModulate(
                    restingModulate,
                    hovered,
                    focused,
                    pressed,
                    hoverBrightness,
                    pressedBrightness);
            });
    }

    /// <summary>
    ///     根据基准调制色与按钮交互态计算零缩放亮度调制目标色（纯托管数学函数），保留原 Alpha 通道不变。
    /// </summary>
    /// <param name="baseModulate">按钮静息态 <c>SelfModulate</c> 基准色。</param>
    /// <param name="hovered">指针是否悬停在按钮上。</param>
    /// <param name="focused">按钮是否持有输入焦点。</param>
    /// <param name="pressed">按钮是否处于按压态。</param>
    /// <param name="hoverBrightness">悬停/聚焦 RGB 亮度倍率（默认 <c>1.12f</c>）。</param>
    /// <param name="pressedBrightness">按压 RGB 亮度倍率（默认 <c>0.88f</c>）。</param>
    /// <returns>调制后的目标颜色。</returns>
    public static Color ComputeLuminanceModulate(
        Color baseModulate,
        bool hovered,
        bool focused,
        bool pressed,
        float hoverBrightness = 1.12f,
        float pressedBrightness = 0.88f)
    {
        var safeHover = float.IsFinite(hoverBrightness) && hoverBrightness >= 0f ? hoverBrightness : 1.12f;
        var safePressed = float.IsFinite(pressedBrightness) && pressedBrightness >= 0f ? pressedBrightness : 0.88f;
        var multiplier = pressed ? safePressed : (hovered || focused ? safeHover : 1f);
        return new Color(
            baseModulate.R * multiplier,
            baseModulate.G * multiplier,
            baseModulate.B * multiplier,
            baseModulate.A);
    }

    private void Press()
    {
        _down = true;
        Update();
    }

    private void Release()
    {
        _down = false;
        Update();
    }

    private void OnResized()
    {
        if (_disposed || !_resting.HasValue || !GodotObject.IsInstanceValid(_button))
        {
            return;
        }

        // 悬停或按压期间按钮尺寸变化时保持缩放枢轴居中，避免锚点漂移。
        SetPivot(_button.Size * 0.5f);
    }

    private void CheckDisabled()
    {
        if (_disabled == _button.Disabled)
        {
            return;
        }

        _disabled = _button.Disabled;
        if (_disabled)
        {
            Reset();
        }
        else
        {
            Callable.From(Update).CallDeferred();
        }
    }

    private void Update()
    {
        if (_disposed || !GodotObject.IsInstanceValid(_button))
        {
            return;
        }

        if (!_button.IsInsideTree() || _button.Disabled || !_button.IsVisibleInTree())
        {
            Reset();
            return;
        }

        var hovered = _button.IsHovered();
        var focused = _button.HasFocus();
        if (_render is not null)
        {
            _render(hovered, focused, _down);
            return;
        }

        if (_reducedMotion?.Invoke() == true)
        {
            Reset();
            return;
        }

        if (!_down && !hovered && !focused && !_resting.HasValue)
        {
            return;
        }

        GodotUiMotion.CancelAndRestore(_button);
        if (!_resting.HasValue)
        {
            _resting = _button.Scale;
            _pivot = _button.PivotOffset;
            _appliedPivotCompensation = Vector2.Zero;
            SetPivot(_button.Size * 0.5f);
        }

        StopTween();
        var factor = _down ? _pressedScale : hovered || focused ? _hoverScale : 1f;
        StartScaleTween(factor);
    }

    private void StartScaleTween(float factor)
    {
        var tween = GodotUiMotion.CreateUiTween(_button).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        var generation = ++_tweenGeneration;
        var selfRef = new WeakReference<GodotButtonFeedback>(this);
        var finishedCallable = Callable.From(() => OnScaleTweenFinished(selfRef, generation, factor));
        _tweenRef = new WeakReference<Tween>(tween);
        _tweenFinishedCallable = finishedCallable;
        tween.TweenProperty(_button, "scale", _resting!.Value * factor, _down ? 0.06 : 0.11);
        tween.Connect(Tween.SignalName.Finished, finishedCallable, (uint)GodotObject.ConnectFlags.OneShot);
    }

    private static void OnScaleTweenFinished(WeakReference<GodotButtonFeedback> selfRef, long generation, float factor)
    {
        if (!selfRef.TryGetTarget(out var self) || self._disposed || self._tweenGeneration != generation)
        {
            return;
        }

        self._tweenRef = null;
        self._tweenFinishedCallable = null;
        if (factor == 1f && GodotObject.IsInstanceValid(self._button))
        {
            self.RestorePivot();
            self._resting = null;
        }
    }

    private void SetPivot(Vector2 pivot)
    {
        // 修改旋转中心时补偿局部变换产生的平移，并累计补偿量以便反馈结束时精确撤销而不覆盖外部布局更新。
        var before = _button.GetTransform().Origin;
        _button.PivotOffset = pivot;
        var compensation = before - _button.GetTransform().Origin;
        _button.Position += compensation;
        _appliedPivotCompensation += compensation;
    }

    private void RestorePivot()
    {
        _button.PivotOffset = _pivot;
        _button.Position -= _appliedPivotCompensation;
        _appliedPivotCompensation = Vector2.Zero;
    }

    private void StopTween()
    {
        _tweenGeneration++;
        if (_tweenRef is not null &&
            _tweenRef.TryGetTarget(out var tween) &&
            GodotObject.IsInstanceValid(tween))
        {
            if (_tweenFinishedCallable is { } callable &&
                tween.IsConnected(Tween.SignalName.Finished, callable))
            {
                tween.Disconnect(Tween.SignalName.Finished, callable);
            }

            tween.Kill();
        }

        _tweenRef = null;
        _tweenFinishedCallable = null;
    }

    /// <summary>立即取消按压反馈，可在切换减少动态选项时调用。</summary>
    public void Reset()
    {
        StopTween();
        _down = false;
        if (_resting.HasValue && GodotObject.IsInstanceValid(_button))
        {
            _button.Scale = _resting.Value;
            RestorePivot();
        }
        else
        {
            _appliedPivotCompensation = Vector2.Zero;
        }

        _resting = null;
        _render?.Invoke(false, false, false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Bindings.Remove(_button);
        if (!GodotObject.IsInstanceValid(_button))
        {
            return;
        }

        _button.ButtonDown -= Press;
        _button.ButtonUp -= Release;
        _button.MouseEntered -= Update;
        _button.MouseExited -= Update;
        _button.FocusEntered -= Update;
        _button.FocusExited -= Update;
        _button.VisibilityChanged -= Update;
        _button.Resized -= OnResized;
        _button.Draw -= CheckDisabled;
        _button.TreeExiting -= Reset;
        Reset();
    }
}
