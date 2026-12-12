// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.CompilerServices;

namespace GFramework.Godot.UI;

/// <summary>单个按钮的交互反馈绑定。重复绑定复用同一实例，节点退出时复位。</summary>
public sealed class GodotButtonFeedback : IDisposable
{
    private static readonly ConditionalWeakTable<BaseButton, GodotButtonFeedback> Bindings = new();
    private readonly BaseButton _button;
    private readonly Func<bool>? _reducedMotion;
    private readonly Action<bool, bool, bool>? _render;
    private readonly float _hoverScale;
    private readonly float _pressedScale;
    private Vector2? _resting;
    private Tween? _tween;
    private bool _down;
    private bool _customActive;
    private bool _disposed;

    private GodotButtonFeedback(BaseButton button, float hoverScale, float pressedScale,
        Func<bool>? reducedMotion, Action<bool, bool, bool>? render)
    {
        _button = button;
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
        button.Draw += CheckDisabled;
        button.TreeExiting += Reset;
    }

    /// <summary>绑定悬停、聚焦与按压。提供 render 时仅报告三种状态，不改动控件布局。</summary>
    public static GodotButtonFeedback Attach(BaseButton button, float hoverScale = 1.025f, float pressedScale = 0.97f,
        Func<bool>? reducedMotion = null, Action<bool, bool, bool>? render = null)
    {
        ArgumentNullException.ThrowIfNull(button);
        return Bindings.GetValue(button, b => new GodotButtonFeedback(b, hoverScale, pressedScale, reducedMotion, render));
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

    private void CheckDisabled()
    {
        if (_button.Disabled && (_down || _resting.HasValue || _customActive))
        {
            Reset();
        }
    }

    private void Update()
    {
        if (!_button.IsInsideTree() || _button.Disabled || !_button.IsVisibleInTree())
        {
            Reset();
            return;
        }

        var hovered = _button.IsHovered();
        var focused = _button.HasFocus();
        if (_render is not null)
        {
            _customActive = hovered || focused || _down;
            _render(hovered, focused, _down);
            return;
        }

        if (_reducedMotion?.Invoke() == true)
        {
            Reset();
            return;
        }

        GodotUiMotion.CancelAndRestore(_button);
        _resting ??= _button.Scale;
        StopTween();
        _button.PivotOffset = _button.Size * 0.5f;
        var factor = _down ? _pressedScale : hovered || focused ? _hoverScale : 1f;
        var tween = _button.CreateTween().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        _tween = tween;
        tween.TweenProperty(_button, "scale", _resting.Value * factor, _down ? 0.06 : 0.11);
        tween.Finished += () =>
        {
            if (_tween == tween && factor == 1f)
            {
                _resting = null;
                _tween = null;
            }
        };
    }

    private void StopTween()
    {
        if (_tween is not null && GodotObject.IsInstanceValid(_tween))
        {
            _tween.Kill();
        }

        _tween = null;
    }

    /// <summary>立即取消按压反馈，可在切换减少动态选项时调用。</summary>
    public void Reset()
    {
        StopTween();
        _down = false;
        if (_resting.HasValue && GodotObject.IsInstanceValid(_button))
        {
            _button.Scale = _resting.Value;
        }

        _resting = null;
        _customActive = false;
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
        _button.Draw -= CheckDisabled;
        _button.TreeExiting -= Reset;
        Reset();
    }
}
