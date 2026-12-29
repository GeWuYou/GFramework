// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;
using GFramework.Godot.Input;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     交互式 Godot 键位/手柄按钮改键行控件：
///     支持点击进入监听态、按 <c>Esc</c> 取消、自动过滤纯修饰键、内联冲突确认与键位互换以及单项恢复默认。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes and processes native InputEvent callbacks.")]
public partial class GodotRebindRow : VBoxContainer
{
    private readonly RebindRowController _controller;
    private readonly GodotRebindRowOptions _options;
    private readonly Button _bindingButton;
    private readonly HBoxContainer _conflictBar;
    private readonly Label _conflictLabel;

    /// <summary>
    ///     使用 <see cref="InputBindingDraft" /> 初始化交互式改键行控件。
    /// </summary>
    /// <param name="actionName">逻辑动作名称。</param>
    /// <param name="displayLabel">展示给玩家的动作标题。</param>
    /// <param name="draft">事务性输入绑定草稿。</param>
    /// <param name="options">可选文案与冲突提示配置。</param>
    public GodotRebindRow(
        string actionName,
        string displayLabel,
        InputBindingDraft draft,
        GodotRebindRowOptions? options = null)
        : this(displayLabel, new RebindRowController(actionName, draft, (options ?? new GodotRebindRowOptions()).PromptOnConflict), options)
    {
    }

    /// <summary>
    ///     使用 <see cref="IInputBindingStore" /> 初始化交互式改键行控件。
    /// </summary>
    /// <param name="actionName">逻辑动作名称。</param>
    /// <param name="displayLabel">展示给玩家的动作标题。</param>
    /// <param name="store">输入绑定存储。</param>
    /// <param name="options">可选文案与冲突提示配置。</param>
    public GodotRebindRow(
        string actionName,
        string displayLabel,
        IInputBindingStore store,
        GodotRebindRowOptions? options = null)
        : this(displayLabel, new RebindRowController(actionName, store, (options ?? new GodotRebindRowOptions()).PromptOnConflict), options)
    {
    }

    private GodotRebindRow(
        string displayLabel,
        RebindRowController controller,
        GodotRebindRowOptions? options)
    {
        ArgumentNullException.ThrowIfNull(displayLabel);
        _controller = controller;
        _options = options ?? new GodotRebindRowOptions();

        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        AddThemeConstantOverride("separation", 6);

        _bindingButton = BuildMainRow(displayLabel);
        (_conflictBar, _conflictLabel) = BuildConflictBar();

        _controller.StateChanged += (_, _) => RefreshDisplay();
        _controller.RebindCommitted += (_, args) => RebindCommitted?.Invoke(this, args);
        _controller.ConflictDetected += (_, args) => ConflictDetected?.Invoke(this, args);
        VisibilityChanged += OnVisibilityChanged;

        RefreshDisplay();
    }

    /// <summary>获取内部纯逻辑改键控制器。</summary>
    public RebindRowController Controller => _controller;

    /// <summary>获取目标动作名称。</summary>
    public string ActionName => _controller.ActionName;

    /// <summary>获取当前是否处于监听输入状态。</summary>
    public bool IsListening => _controller.IsListening;

    /// <summary>获取当前等待用户确认的键位冲突信息。</summary>
    public RebindConflictInfo? PendingConflict => _controller.PendingConflict;

    /// <summary>当键位变更成功提交时触发。</summary>
    public event EventHandler<RebindCommittedEventArgs>? RebindCommitted;

    /// <summary>当检测到需要确认的键位冲突时触发。</summary>
    public event EventHandler<RebindConflictEventArgs>? ConflictDetected;

    /// <summary>进入监听状态等待下一次输入。</summary>
    public void BeginListening() => _controller.BeginListening();

    /// <summary>取消当前监听状态。</summary>
    public void CancelListening() => _controller.Cancel();

    /// <summary>确认冲突并互换两个动作的键位。</summary>
    public void ConfirmConflictSwap() => _ = _controller.ConfirmConflictSwap();

    /// <summary>取消挂起的冲突提示。</summary>
    public void CancelConflict() => _controller.Cancel();

    /// <summary>将当前动作恢复为默认绑定。</summary>
    public void ResetToDefault() => _controller.ResetToDefault();

    /// <summary>刷新绑定按钮文案与冲突提示栏可见性。</summary>
    public void RefreshDisplay()
    {
        if (_controller.Status == RebindRowStatus.Listening)
        {
            _bindingButton.Text = _options.ListeningPromptText;
            _conflictBar.Visible = false;
            return;
        }

        var current = _controller.GetCurrentPrimaryBinding();
        _bindingButton.Text = current is null
            ? _options.UnboundText
            : FormatBindingLabel(current);

        if (_controller.Status == RebindRowStatus.AwaitingConflictConfirmation &&
            _controller.PendingConflict is { } conflict)
        {
            _conflictLabel.Text = _options.ConflictPromptFormatter?.Invoke(conflict)
                ?? $"'{FormatBindingLabel(conflict.ProposedBinding)}' is already bound to '{conflict.ConflictingAction}'. Swap bindings?";
            _conflictBar.Visible = true;
        }
        else
        {
            _conflictBar.Visible = false;
        }
    }

    /// <inheritdoc />
    public override void _Notification(int what)
    {
        base._Notification(what);
        if ((what == NotificationVisibilityChanged || what == NotificationExitTree) &&
            _controller.IsListening &&
            !IsVisibleInTree())
        {
            _controller.Cancel();
        }
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (!_controller.IsListening)
        {
            return;
        }

        if (!IsVisibleInTree())
        {
            _controller.Cancel();
            return;
        }

        if (@event is null || !IsCaptureCandidate(@event))
        {
            return;
        }

        if (@event is InputEventKey { Keycode: Key.Escape })
        {
            GetViewport()?.SetInputAsHandled();
            _controller.Cancel();
            return;
        }

        if (GodotInputBindingCodec.TryCreateBinding(@event, out var descriptor))
        {
            GetViewport()?.SetInputAsHandled();
            _ = _controller.HandleCapturedBinding(descriptor);
        }
    }

    private Button BuildMainRow(string displayLabel)
    {
        var mainRow = new HBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        mainRow.AddThemeConstantOverride("separation", 10);

        var actionLabel = new Label
        {
            Text = displayLabel,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var bindingButton = new Button
        {
            CustomMinimumSize = new Vector2(160f, 0f),
        };
        bindingButton.Pressed += OnBindingButtonPressed;

        var resetButton = new Button
        {
            Text = _options.ResetButtonText,
        };
        resetButton.Pressed += ResetToDefault;

        mainRow.AddChild(actionLabel);
        mainRow.AddChild(bindingButton);
        mainRow.AddChild(resetButton);
        AddChild(mainRow);
        return bindingButton;
    }

    private (HBoxContainer Bar, Label PromptLabel) BuildConflictBar()
    {
        var bar = new HBoxContainer
        {
            Visible = false,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        bar.AddThemeConstantOverride("separation", 8);

        var label = new Label
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };

        var confirmButton = new Button
        {
            Text = _options.SwapConfirmText,
        };
        confirmButton.Pressed += ConfirmConflictSwap;

        var cancelButton = new Button
        {
            Text = _options.CancelText,
        };
        cancelButton.Pressed += CancelConflict;

        bar.AddChild(label);
        bar.AddChild(confirmButton);
        bar.AddChild(cancelButton);
        AddChild(bar);
        return (bar, label);
    }

    private static bool IsCaptureCandidate(InputEvent @event) => @event switch
    {
        InputEventKey keyEvent => keyEvent.Pressed && !keyEvent.Echo && !GodotKeyFormatting.IsModifierKey(keyEvent.Keycode),
        InputEventMouseButton mouseEvent => mouseEvent.Pressed,
        InputEventJoypadButton joyButton => joyButton.Pressed,
        _ => false,
    };

    private void OnVisibilityChanged()
    {
        if (_controller.IsListening && !IsVisibleInTree())
        {
            _controller.Cancel();
        }
    }

    private void OnBindingButtonPressed()
    {
        if (_controller.IsListening)
        {
            _controller.Cancel();
        }
        else
        {
            _controller.BeginListening();
        }
    }

    private string FormatBindingLabel(InputBindingDescriptor descriptor)
    {
        if (_options.BindingDisplayFormatter is not null)
        {
            return _options.BindingDisplayFormatter(descriptor);
        }

        if (GodotInputBindingStore.TryGetLogicalKey(descriptor, out var key))
        {
            return GodotKeyFormatting.FormatKey(key, _options.UnboundText);
        }

        return string.IsNullOrWhiteSpace(descriptor.DisplayName)
            ? descriptor.Code
            : descriptor.DisplayName;
    }
}
