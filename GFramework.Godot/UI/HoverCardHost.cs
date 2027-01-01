// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     基于 <see cref="GodotAnchoredPopover" /> 与 <see cref="HoverCardDelayController" /> 的延迟悬浮检查卡宿主：
///     支持多触发源共享单个检查卡实例、保留视图重复挂载/退树安全、鼠标与焦点分离追踪、
///     自动视口夹取与可选 <see cref="HudAvoidRectRegistry" /> HUD 避让。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Wires live Godot Control hover signals and anchored popover layout.")]
public sealed partial class HoverCardHost : GodotAnchoredPopover
{
    private readonly HoverCardDelayController _controller;
    private readonly Dictionary<string, TriggerBinding> _triggers = new(StringComparer.Ordinal);
    private UiSubscriptionScope _scope = new();
    private bool _hostSignalsWired;

    /// <summary>初始化延迟悬浮检查卡宿主。</summary>
    /// <param name="showDelaySeconds">悬停延迟显示时长（秒）。</param>
    /// <param name="hideGraceSeconds">移出宽限保留时长（秒）。</param>
    public HoverCardHost(
        float showDelaySeconds = GodotUiMotionTokens.HoverCardShowDelaySeconds,
        float hideGraceSeconds = GodotUiMotionTokens.HoverCardHideGraceSeconds)
    {
        _controller = new HoverCardDelayController(showDelaySeconds, hideGraceSeconds);
        DismissOnOutsideClick = false;
        DismissOnOutsideScroll = true;
    }

    /// <summary>无参构造（供 Godot 节点实例化路径兼容）。</summary>
    public HoverCardHost()
        : this(
            GodotUiMotionTokens.HoverCardShowDelaySeconds,
            GodotUiMotionTokens.HoverCardHideGraceSeconds)
    {
    }

    /// <summary>获取内部纯托管延迟显示状态机。</summary>
    public HoverCardDelayController DelayController => _controller;

    /// <summary>获取或设置可选的 HUD 避让矩形注册表；非空时在即时与延迟布局完成后自动避开已注册 HUD 区域。</summary>
    public HudAvoidRectRegistry? AvoidRegistry
    {
        get;
        set;
    }

    /// <inheritdoc />
    public override void _EnterTree()
    {
        base._EnterTree();
        EnsureHostSignalsWired();
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        EnsureHostSignalsWired();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!_controller.Step((float)delta))
        {
            return;
        }

        ApplyVisibilityFromController();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        UnwireHostSignals();
        _ = _controller.HideImmediately();
        _scope.Dispose();
        _scope = new UiSubscriptionScope();
        _triggers.Clear();
        base._ExitTree();
    }

    /// <summary>将指定触发控件绑定到本悬浮卡宿主（分别追踪鼠标悬停与键盘/手柄焦点，释放句柄可提前解绑）。</summary>
    /// <param name="trigger">触发锚点控件。</param>
    /// <param name="cardKey">卡片唯一键。</param>
    /// <param name="populateContent">显示前填充检查卡内容的委托。</param>
    /// <returns>用于提前取消该触发源绑定的 <see cref="IDisposable" /> 句柄。</returns>
    public IDisposable AttachTrigger(Control trigger, string cardKey, Action populateContent)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentException.ThrowIfNullOrWhiteSpace(cardKey);
        ArgumentNullException.ThrowIfNull(populateContent);

        var binding = new TriggerBinding(trigger, populateContent);
        _triggers[cardKey] = binding;
        var handle = new TriggerSubscription(this, trigger, cardKey, binding);
        _scope.Add(handle);
        return handle;
    }

    /// <summary>立即隐藏检查卡并复位延迟计时器。</summary>
    public void HideCardNow()
    {
        _ = _controller.HideImmediately();
        Dismiss();
    }

    /// <inheritdoc />
    protected override void OnAfterAnchoredLayout() => ApplyHudAvoidanceIfConfigured();

    private void EnsureHostSignalsWired()
    {
        if (_hostSignalsWired)
        {
            return;
        }

        _hostSignalsWired = true;
        MouseEntered += OnCardMouseEntered;
        MouseExited += OnCardMouseExited;
        Dismissed += OnPopoverDismissed;
    }

    private void UnwireHostSignals()
    {
        if (!_hostSignalsWired)
        {
            return;
        }

        _hostSignalsWired = false;
        MouseEntered -= OnCardMouseEntered;
        MouseExited -= OnCardMouseExited;
        Dismissed -= OnPopoverDismissed;
    }

    private void OnCardMouseEntered() => _controller.SetPointerInsideCard(inside: true);

    private void OnCardMouseExited() => _controller.SetPointerInsideCard(inside: false);

    private void OnPopoverDismissed(object? sender, EventArgs e) => _ = _controller.HideImmediately();

    private void ApplyVisibilityFromController()
    {
        if (!_controller.IsVisible || _controller.ActiveKey is not { } key)
        {
            Dismiss();
            return;
        }

        if (!_triggers.TryGetValue(key, out var binding) ||
            !GodotObject.IsInstanceValid(binding.Anchor) ||
            !binding.Anchor.IsInsideTree())
        {
            _ = _controller.HideImmediately();
            Dismiss();
            return;
        }

        binding.Populate();
        ShowAnchoredTo(binding.Anchor);
    }

    private void ApplyHudAvoidanceIfConfigured()
    {
        if (AvoidRegistry is null || !Visible || !IsInsideTree())
        {
            return;
        }

        var viewportRect = GodotUiLayoutMeasure.ResolveLogicalViewportRect(this);
        var safeMargin = float.IsFinite(ViewportMargin) ? MathF.Max(0f, ViewportMargin) : 8f;
        var effectiveViewport = viewportRect;
        if (ViewportInsets is { } insets)
        {
            var extraLeft = MathF.Max(0f, insets.Left - safeMargin);
            var extraTop = MathF.Max(0f, insets.Top - safeMargin);
            var extraRight = MathF.Max(0f, insets.Right - safeMargin);
            var extraBottom = MathF.Max(0f, insets.Bottom - safeMargin);
            effectiveViewport = new Rect2(
                viewportRect.Position + new Vector2(extraLeft, extraTop),
                new Vector2(
                    MathF.Max(0f, viewportRect.Size.X - extraLeft - extraRight),
                    MathF.Max(0f, viewportRect.Size.Y - extraTop - extraBottom)));
        }

        var current = new Rect2(Position, Size);
        var avoided = AvoidRegistry.ResolveAvoidedRect(current, effectiveViewport, safeMargin);
        Position = avoided.Position;
    }

    private sealed record TriggerBinding(Control Anchor, Action Populate);

    private sealed class TriggerSubscription : IDisposable
    {
        private readonly HoverCardHost _host;
        private readonly Control _trigger;
        private readonly string _cardKey;
        private readonly TriggerBinding _binding;
        private bool _hovered;
        private bool _focused;
        private bool _disposed;

        public TriggerSubscription(HoverCardHost host, Control trigger, string cardKey, TriggerBinding binding)
        {
            _host = host;
            _trigger = trigger;
            _cardKey = cardKey;
            _binding = binding;
            _trigger.MouseEntered += OnMouseEnter;
            _trigger.MouseExited += OnMouseExit;
            _trigger.FocusEntered += OnFocusEnter;
            _trigger.FocusExited += OnFocusExit;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_host._triggers.TryGetValue(_cardKey, out var current) && ReferenceEquals(current, _binding))
            {
                _ = _host._triggers.Remove(_cardKey);
                if (string.Equals(_host._controller.ActiveKey, _cardKey, StringComparison.Ordinal) ||
                    string.Equals(_host._controller.PendingKey, _cardKey, StringComparison.Ordinal))
                {
                    _host.HideCardNow();
                }
            }

            if (GodotObject.IsInstanceValid(_trigger))
            {
                _trigger.MouseEntered -= OnMouseEnter;
                _trigger.MouseExited -= OnMouseExit;
                _trigger.FocusEntered -= OnFocusEnter;
                _trigger.FocusExited -= OnFocusExit;
            }
        }

        private void NotifyEnter()
        {
            if (_host._controller.OnTriggerEnter(_cardKey))
            {
                _host.ApplyVisibilityFromController();
            }
        }

        private void OnMouseEnter()
        {
            _hovered = true;
            NotifyEnter();
        }

        private void OnMouseExit()
        {
            _hovered = false;
            if (!_focused)
            {
                _host._controller.OnTriggerLeave(_cardKey);
            }
        }

        private void OnFocusEnter()
        {
            _focused = true;
            NotifyEnter();
        }

        private void OnFocusExit()
        {
            _focused = false;
            if (!_hovered)
            {
                _host._controller.OnTriggerLeave(_cardKey);
            }
        }
    }
}
