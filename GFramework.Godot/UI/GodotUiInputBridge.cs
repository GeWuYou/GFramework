// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.UI;

namespace GFramework.Godot.UI;

/// <summary>
///     Connects native Godot input to UI navigation, focus recovery, controller-family detection,
///     dynamic glyph resolution, stick deadzone shaping, and decoupled buffering/coyote action hooks.
/// </summary>
/// <remarks>The host supplies its observed asynchronous action boundary; all action failures remain visible to that host.</remarks>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot native engine runtime.")]
public partial class GodotUiInputBridge : Node, IInputDeviceTracker
{
    private static readonly StringName[] DefaultFocusRecoveryActions =
    [
        new("ui_up"),
        new("ui_down"),
        new("ui_left"),
        new("ui_right"),
        new("ui_focus_next"),
        new("ui_focus_prev"),
        new("ui_accept"),
    ];

    private readonly ActionPressCoordinator _actionCoordinator = new();
    private string? _cachedCancelAction;
    private StringName? _cachedCancelActionName;
    private WeakReference<Control>? _lastFocusedControl;

    /// <summary>Gets the underlying pure controller owning device state, glyph resolution, and action hooks.</summary>
    public GodotUiInputBridgeController Controller { get; } = new();

    /// <summary>Gets or sets the service belonging to this scene tree.</summary>
    public IUiService Service { get; set; } = null!;

    /// <summary>Gets or sets the native action name used for Back.</summary>
    public string CancelAction { get; set; } = "ui_cancel";

    /// <summary>Gets or sets the host's action boundary, which must observe the supplied task.</summary>
    public Action<Func<Task>> RunAction { get; set; } = null!;

    /// <summary>Gets or sets the observed fallback when no UI owns Cancel, for example opening a gameplay pause menu.</summary>
    public Func<Task>? UnhandledCancelAsync
    {
        get;
        set;
    }

    /// <summary>Gets or sets whether navigation input automatically recovers focus when the viewport has no focused control.</summary>
    public bool EnableFocusRecovery { get; set; } = true;

    /// <summary>Gets or sets an optional fallback control resolver used when the previously focused control is unavailable.</summary>
    public Func<Control?>? FocusRecoveryFallback
    {
        get;
        set;
    }

    /// <summary>Gets or sets optional action names forwarded to <see cref="RecordBufferedInput" /> on non-echo press.</summary>
    public IReadOnlyCollection<string>? BufferedActions
    {
        get;
        set;
    }

    /// <summary>Gets the currently detected controller family.</summary>
    public GodotControllerFamily CurrentControllerFamily => Controller.CurrentControllerFamily;

    /// <inheritdoc />
    public InputDeviceContext CurrentDevice => Controller.CurrentDevice;

    /// <summary>Gets the dynamic glyph key resolver bound to this bridge.</summary>
    public GodotInputGlyphResolver GlyphResolver => Controller.GlyphResolver;

    /// <summary>Gets or sets the radial/axial stick inner deadzone threshold.</summary>
    public float StickInnerDeadzone
    {
        get => Controller.StickInnerDeadzone;
        set => Controller.StickInnerDeadzone = value;
    }

    /// <summary>Gets or sets the stick outer saturation threshold.</summary>
    public float StickOuterThreshold
    {
        get => Controller.StickOuterThreshold;
        set => Controller.StickOuterThreshold = value;
    }

    /// <summary>Gets or sets the stick response curve exponent.</summary>
    public float StickResponseExponent
    {
        get => Controller.StickResponseExponent;
        set => Controller.StickResponseExponent = value;
    }

    /// <summary>Gets or sets the decoupled callback invoked to record a buffered input action.</summary>
    public Action<string, double>? RecordBufferedInput
    {
        get => Controller.RecordBufferedInput;
        set => Controller.RecordBufferedInput = value;
    }

    /// <summary>Gets or sets the decoupled coyote/window gate evaluated before dispatching actions.</summary>
    public Func<string, bool>? ShouldAllowCoyoteAction
    {
        get => Controller.ShouldAllowCoyoteAction;
        set => Controller.ShouldAllowCoyoteAction = value;
    }

    /// <summary>Occurs when the active controller family transitions between input devices.</summary>
    public event EventHandler<GodotControllerFamilyChangedEventArgs>? ControllerFamilyChanged
    {
        add => Controller.ControllerFamilyChanged += value;
        remove => Controller.ControllerFamilyChanged -= value;
    }

    /// <summary>Keeps UI navigation available while gameplay is paused.</summary>
    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;

    /// <summary>Resolves the glyph key for <paramref name="actionName" /> using the currently active controller family.</summary>
    /// <param name="actionName">Input action name.</param>
    /// <returns>Resolved glyph key.</returns>
    public string ResolveGlyphKey(string actionName) => Controller.ResolveGlyphKey(actionName);

    /// <summary>Applies the configured deadzone and response curve to a single stick axis.</summary>
    /// <param name="rawValue">Raw axis reading.</param>
    /// <returns>Shaped axis value.</returns>
    public float ShapeAxis(float rawValue) => Controller.ShapeAxis(rawValue);

    /// <summary>Applies the configured radial deadzone and response curve to a 2D stick vector.</summary>
    /// <param name="rawInput">Raw 2D stick vector.</param>
    /// <returns>Shaped 2D stick vector.</returns>
    public Vector2 ShapeStick(Vector2 rawInput) => Controller.ShapeStick(rawInput);

    /// <summary>Attempts to restore GUI focus when the viewport currently has no active focus owner.</summary>
    /// <returns><see langword="true" /> if focus was recovered to a valid control; otherwise <see langword="false" />.</returns>
    public bool TryRecoverFocus()
    {
        var viewport = GetViewport();
        if (viewport is null)
        {
            return false;
        }

        var currentFocus = viewport.GuiGetFocusOwner();
        if (IsFocusableControl(currentFocus))
        {
            _lastFocusedControl = new WeakReference<Control>(currentFocus!);
            return false;
        }

        return GodotUiInputBridgeController.TryRecoverFocus(
            hasActiveFocus: false,
            TryGrabLastFocusedControl,
            TryGrabFallbackFocusControl);
    }

    /// <summary>Tracks active input device family, remembers focus ownership, and forwards buffered/recovery input.</summary>
    /// <param name="inputEvent">Native input event.</param>
    public override void _Input(InputEvent inputEvent)
    {
        TrackControllerFamily(inputEvent);
        CaptureCurrentFocusOwner();
        ForwardBufferedActions(inputEvent);

        if (EnableFocusRecovery && IsFocusRecoveryTrigger(inputEvent) && TryRecoverFocus())
        {
            GetViewport()?.SetInputAsHandled();
        }
    }

    /// <summary>Dispatches one non-repeated Cancel after native GUI controls have had their turn.</summary>
    /// <param name="inputEvent">Native input event.</param>
    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (Service is null || RunAction is null || string.IsNullOrWhiteSpace(CancelAction))
            return;

        if (!string.Equals(_cachedCancelAction, CancelAction, StringComparison.Ordinal))
        {
            _cachedCancelAction = CancelAction;
            _cachedCancelActionName = new StringName(CancelAction);
        }

        if (!inputEvent.IsActionPressed(_cachedCancelActionName!) || inputEvent.IsEcho() || Service.Snapshot.IsStopping)
            return;
        if (!_actionCoordinator.ShouldDispatchUnhandledAction(Controller, inputEvent, CancelAction, Time.GetTicksMsec() / 1000.0))
            return;

        GetViewport()?.SetInputAsHandled();
        RunAction(async () =>
        {
            if (!await Service.DispatchActionAsync(UiInputAction.Cancel).ConfigureAwait(true) && UnhandledCancelAsync is not null)
                await UnhandledCancelAsync().ConfigureAwait(true);
        });
    }

    private void TrackControllerFamily(InputEvent inputEvent)
    {
        switch (inputEvent)
        {
            case InputEventKey { Pressed: true }:
            case InputEventMouseButton { Pressed: true }:
            case InputEventMouseMotion mouseMotion when mouseMotion.Relative.LengthSquared() > 1f:
                Controller.NotifyKeyboardMouseInput();
                break;
            case InputEventJoypadButton { Pressed: true } joyButton:
                Controller.NotifyGamepadInput(
                    joyButton.Device,
                    global::Godot.Input.GetJoyName(joyButton.Device),
                    global::Godot.Input.GetJoyGuid(joyButton.Device));
                break;
            case InputEventJoypadMotion joyMotion when MathF.Abs(ShapeAxis(joyMotion.AxisValue)) > 0f:
                Controller.NotifyGamepadInput(
                    joyMotion.Device,
                    global::Godot.Input.GetJoyName(joyMotion.Device),
                    global::Godot.Input.GetJoyGuid(joyMotion.Device));
                break;
        }
    }

    private void ForwardBufferedActions(InputEvent inputEvent)
    {
        if (BufferedActions is null || BufferedActions.Count == 0 || inputEvent.IsEcho())
        {
            return;
        }

        _actionCoordinator.ForwardBufferedActions(
            Controller,
            inputEvent,
            BufferedActions,
            action => inputEvent.IsActionPressed(new StringName(action)),
            Time.GetTicksMsec() / 1000.0);
    }

    private void CaptureCurrentFocusOwner()
    {
        var currentFocus = GetViewport()?.GuiGetFocusOwner();
        if (IsFocusableControl(currentFocus))
        {
            _lastFocusedControl = new WeakReference<Control>(currentFocus!);
        }
    }

    private bool TryGrabLastFocusedControl()
    {
        if (_lastFocusedControl is not null &&
            _lastFocusedControl.TryGetTarget(out var control) &&
            IsFocusableControl(control))
        {
            control.GrabFocus();
            return true;
        }

        return false;
    }

    private bool TryGrabFallbackFocusControl()
    {
        var fallback = FocusRecoveryFallback?.Invoke();
        if (!IsFocusableControl(fallback))
        {
            return false;
        }

        fallback!.GrabFocus();
        _lastFocusedControl = new WeakReference<Control>(fallback);
        return true;
    }

    private static bool IsFocusRecoveryTrigger(InputEvent inputEvent)
    {
        if (inputEvent.IsEcho())
        {
            return false;
        }

        foreach (var action in DefaultFocusRecoveryActions)
        {
            if (inputEvent.IsActionPressed(action))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsFocusableControl(Control? control)
    {
        return control is not null
            && IsInstanceValid(control)
            && control.IsInsideTree()
            && control.IsVisibleInTree()
            && control.FocusMode != Control.FocusModeEnum.None;
    }

    /// <summary>
    ///     协调单次物理输入事件在 <c>_Input</c>（缓冲动作转发）与 <c>_UnhandledInput</c>（取消动作分发）之间的去重，
    ///     确保同一物理按下不会重复触发 <see cref="GodotUiInputBridgeController.NotifyActionPressed" />。
    /// </summary>
    internal sealed class ActionPressCoordinator
    {
        private readonly Dictionary<string, bool> _eventActionResults = new(StringComparer.Ordinal);
        private WeakReference<object>? _lastEvent;

        /// <summary>
        ///     在 <c>_Input</c> 阶段处理已配置的缓冲动作集合，对同一物理事件中的重复动作只通知一次并缓存准入结果。
        /// </summary>
        /// <param name="controller">底层输入桥接控制器。</param>
        /// <param name="eventToken">当前物理输入事件标识对象。</param>
        /// <param name="bufferedActions">配置的缓冲动作名称集合。</param>
        /// <param name="isActionPressed">判断指定动作在当前事件中是否被按下的委托。</param>
        /// <param name="timestampSeconds">事件单调时间戳（秒）。</param>
        public void ForwardBufferedActions(
            GodotUiInputBridgeController controller,
            object eventToken,
            IReadOnlyCollection<string>? bufferedActions,
            Func<string, bool> isActionPressed,
            double timestampSeconds)
        {
            ArgumentNullException.ThrowIfNull(controller);
            ArgumentNullException.ThrowIfNull(eventToken);
            ArgumentNullException.ThrowIfNull(isActionPressed);

            if (bufferedActions is null || bufferedActions.Count == 0)
            {
                return;
            }

            var isCurrentEvent = IsSameEvent(eventToken);
            foreach (var action in bufferedActions)
            {
                if (string.IsNullOrWhiteSpace(action))
                {
                    continue;
                }

                var normalized = action.Trim();
                if (isCurrentEvent && _eventActionResults.ContainsKey(normalized))
                {
                    continue;
                }

                if (!isActionPressed(action))
                {
                    continue;
                }

                if (!isCurrentEvent)
                {
                    _eventActionResults.Clear();
                    _lastEvent = new WeakReference<object>(eventToken);
                    isCurrentEvent = true;
                }

                _eventActionResults[normalized] = controller.NotifyActionPressed(normalized, timestampSeconds);
            }
        }

        /// <summary>
        ///     在 <c>_UnhandledInput</c> 阶段判定取消动作是否允许分发：若同一物理事件已在 <c>_Input</c> 阶段通知过该动作，
        ///     则复用已缓存的准入结果而不再重复调用 <see cref="GodotUiInputBridgeController.NotifyActionPressed" />。
        /// </summary>
        /// <param name="controller">底层输入桥接控制器。</param>
        /// <param name="eventToken">当前物理输入事件标识对象。</param>
        /// <param name="actionName">取消动作名称。</param>
        /// <param name="timestampSeconds">事件单调时间戳（秒）。</param>
        /// <returns>允许继续分发取消动作时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
        public bool ShouldDispatchUnhandledAction(
            GodotUiInputBridgeController controller,
            object eventToken,
            string actionName,
            double timestampSeconds)
        {
            ArgumentNullException.ThrowIfNull(controller);
            ArgumentNullException.ThrowIfNull(eventToken);
            ArgumentException.ThrowIfNullOrWhiteSpace(actionName);

            var normalized = actionName.Trim();
            if (IsSameEvent(eventToken) && _eventActionResults.TryGetValue(normalized, out var cachedAllowed))
            {
                return cachedAllowed;
            }

            if (!IsSameEvent(eventToken))
            {
                _eventActionResults.Clear();
                _lastEvent = new WeakReference<object>(eventToken);
            }

            var allowed = controller.NotifyActionPressed(normalized, timestampSeconds);
            _eventActionResults[normalized] = allowed;
            return allowed;
        }

        private bool IsSameEvent(object eventToken)
        {
            return _lastEvent is not null
                && _lastEvent.TryGetTarget(out var last)
                && ReferenceEquals(last, eventToken);
        }
    }
}
