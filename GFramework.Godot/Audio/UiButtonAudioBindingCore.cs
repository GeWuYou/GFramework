// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Audio;

/// <summary>
///     纯托管 UI 按钮音频绑定生命周期核心：管理可卸载事件订阅、弱音频目标回调、按钮级音效键覆写解析与退出自动清理，
///     便于在无原生 Godot 场景树的单元测试中验证无闭包泄漏与完整退订契约。
/// </summary>
internal sealed class UiButtonAudioBindingCore : IDisposable
{
    private readonly Action<Action> _subscribeHover;
    private readonly Action<Action> _unsubscribeHover;
    private readonly Action<Action> _subscribeFocus;
    private readonly Action<Action> _unsubscribeFocus;
    private readonly Action<Action> _subscribePressed;
    private readonly Action<Action> _unsubscribePressed;
    private readonly Action<Action> _subscribeTreeExiting;
    private readonly Action<Action> _unsubscribeTreeExiting;
    private readonly Func<bool> _isDisabled;
    private readonly Func<bool> _hasExternalCustomClick;
    private readonly Func<bool> _isQueuedForDeletion;
    private readonly Action<string, ulong> _dispatchCue;
    private readonly Action _onDetached;
    private readonly GodotUiAudioOptions _options;
    private readonly GodotUiButtonCueOverrides? _overrides;
    private readonly Action _hoverHandler;
    private readonly Action _focusHandler;
    private readonly Action _pressedHandler;
    private readonly Action _treeExitingHandler;
    private bool _isAttached;

    /// <summary>初始化纯托管 UI 按钮音频绑定生命周期核心。</summary>
    /// <param name="hooks">按钮事件订阅与状态查询钩子集合。</param>
    /// <param name="dispatchCue">触发音效播放的委托。</param>
    /// <param name="options">UI 音效全局配置。</param>
    /// <param name="overrides">可选按钮级音效键覆写。</param>
    public UiButtonAudioBindingCore(
        UiButtonSignalHooks hooks,
        Action<string, ulong> dispatchCue,
        GodotUiAudioOptions options,
        GodotUiButtonCueOverrides? overrides = null)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        ArgumentNullException.ThrowIfNull(dispatchCue);
        ArgumentNullException.ThrowIfNull(options);

        _subscribeHover = hooks.SubscribeHover;
        _unsubscribeHover = hooks.UnsubscribeHover;
        _subscribeFocus = hooks.SubscribeFocus;
        _unsubscribeFocus = hooks.UnsubscribeFocus;
        _subscribePressed = hooks.SubscribePressed;
        _unsubscribePressed = hooks.UnsubscribePressed;
        _subscribeTreeExiting = hooks.SubscribeTreeExiting;
        _unsubscribeTreeExiting = hooks.UnsubscribeTreeExiting;
        _isDisabled = hooks.IsDisabled;
        _hasExternalCustomClick = hooks.HasExternalCustomClick;
        _isQueuedForDeletion = hooks.IsQueuedForDeletion;
        _onDetached = hooks.OnDetached;
        _dispatchCue = dispatchCue;
        _options = options;
        _overrides = overrides;

        _hoverHandler = OnHover;
        _focusHandler = OnFocus;
        _pressedHandler = OnPressed;
        _treeExitingHandler = OnTreeExiting;
    }

    /// <summary>获取当前是否已绑定信号。</summary>
    public bool IsAttached => _isAttached;

    /// <summary>幂等订阅按钮交互与退出事件。</summary>
    public void Attach()
    {
        if (_isAttached)
        {
            return;
        }

        _isAttached = true;
        _subscribeHover(_hoverHandler);
        _subscribeFocus(_focusHandler);
        _subscribePressed(_pressedHandler);
        _subscribeTreeExiting(_treeExitingHandler);
    }

    /// <summary>幂等解绑所有按钮事件并执行清理回调。</summary>
    public void Detach()
    {
        if (!_isAttached)
        {
            return;
        }

        _isAttached = false;
        _unsubscribeHover(_hoverHandler);
        _unsubscribeFocus(_focusHandler);
        _unsubscribePressed(_pressedHandler);
        _unsubscribeTreeExiting(_treeExitingHandler);
        _onDetached();
    }

    /// <inheritdoc />
    public void Dispose() => Detach();

    private void OnHover()
    {
        if (!_isAttached)
        {
            return;
        }

        if (GodotUiAudioBinder.TryResolveHoverCue(_options, _isDisabled(), _overrides?.HoverCueId, out var cueId, out var interval))
        {
            _dispatchCue(cueId, interval);
        }
    }

    private void OnFocus()
    {
        if (!_isAttached)
        {
            return;
        }

        if (GodotUiAudioBinder.TryResolveFocusCue(_options, _isDisabled(), _overrides?.FocusCueId, out var cueId, out var interval))
        {
            _dispatchCue(cueId, interval);
        }
    }

    private void OnPressed()
    {
        if (!_isAttached)
        {
            return;
        }

        var hasOverrideClick = !string.IsNullOrWhiteSpace(_overrides?.ClickCueId);
        if (!hasOverrideClick && _hasExternalCustomClick())
        {
            return;
        }

        if (GodotUiAudioBinder.TryResolveClickCue(_options, _overrides?.ClickCueId, out var cueId, out var interval))
        {
            _dispatchCue(cueId, interval);
        }
    }

    private void OnTreeExiting()
    {
        if (_options.AutoDetachOnTreeExiting || _isQueuedForDeletion())
        {
            Detach();
        }
    }
}
