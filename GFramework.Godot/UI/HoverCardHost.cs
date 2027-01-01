// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI;

/// <summary>
///     基于 <see cref="GodotAnchoredPopover" /> 与 <see cref="HoverCardDelayController" /> 的延迟悬浮检查卡宿主：
///     支持多触发源共享单个检查卡实例、自动视口夹取、可选 <see cref="HudAvoidRectRegistry" /> HUD 避让
///     与退树自动解绑，消除每个卡片按钮重复维护 Tooltip 计时器与定位逻辑的样板。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Wires live Godot Control hover signals and anchored popover layout.")]
public sealed partial class HoverCardHost : GodotAnchoredPopover
{
    private readonly HoverCardDelayController _controller;
    private readonly Dictionary<string, TriggerBinding> _triggers = new(StringComparer.Ordinal);
    private readonly UiSubscriptionScope _scope = new();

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

    /// <summary>获取或设置可选的 HUD 避让矩形注册表；非空时显示检查卡后自动避开已注册 HUD 区域。</summary>
    public HudAvoidRectRegistry? AvoidRegistry
    {
        get;
        set;
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        MouseEntered += OnCardMouseEntered;
        MouseExited += OnCardMouseExited;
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
        MouseEntered -= OnCardMouseEntered;
        MouseExited -= OnCardMouseExited;
        _ = _controller.HideImmediately();
        _scope.Dispose();
        _triggers.Clear();
        base._ExitTree();
    }

    /// <summary>将指定触发控件绑定到本悬浮卡宿主（支持鼠标悬停与键盘/手柄聚焦触发，释放句柄可提前解绑）。</summary>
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
        void OnEnter()
        {
            if (_controller.OnTriggerEnter(cardKey))
            {
                ApplyVisibilityFromController();
            }
        }

        void OnLeave() => _controller.OnTriggerLeave(cardKey);

        trigger.MouseEntered += OnEnter;
        trigger.MouseExited += OnLeave;
        trigger.FocusEntered += OnEnter;
        trigger.FocusExited += OnLeave;

        var handle = new ActionDisposable(() =>
        {
            if (_triggers.TryGetValue(cardKey, out var current) && ReferenceEquals(current, binding))
            {
                _ = _triggers.Remove(cardKey);
            }

            if (GodotObject.IsInstanceValid(trigger))
            {
                trigger.MouseEntered -= OnEnter;
                trigger.MouseExited -= OnLeave;
                trigger.FocusEntered -= OnEnter;
                trigger.FocusExited -= OnLeave;
            }
        });
        _scope.Add(handle);
        return handle;
    }

    /// <summary>立即隐藏检查卡并复位延迟计时器。</summary>
    public void HideCardNow()
    {
        _ = _controller.HideImmediately();
        Dismiss();
    }

    private void OnCardMouseEntered() => _controller.SetPointerInsideCard(inside: true);

    private void OnCardMouseExited() => _controller.SetPointerInsideCard(inside: false);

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
        ApplyHudAvoidanceIfConfigured();
    }

    private void ApplyHudAvoidanceIfConfigured()
    {
        if (AvoidRegistry is null || !Visible || !IsInsideTree())
        {
            return;
        }

        var viewportRect = GodotUiLayoutMeasure.ResolveLogicalViewportRect(this);
        var current = new Rect2(Position, Size);
        var avoided = AvoidRegistry.ResolveAvoidedRect(current, viewportRect, ViewportMargin);
        Position = avoided.Position;
    }

    private sealed record TriggerBinding(Control Anchor, Action Populate);
}
