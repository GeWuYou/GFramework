// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.UI;
using GFramework.Gameplay.Common.Input;
using GFramework.Godot.Input;

namespace GFramework.Godot.UI;

#pragma warning disable CS0618 // Maintains v5.x GodotControllerFamily compatibility bridge members.
/// <summary>
///     Connects native Godot input to UI navigation, focus recovery, unified hysteresis device tracking,
///     focus policy coordination (<see cref="UiFocusPolicy" />), dynamic glyph resolution, stick deadzone shaping,
///     and decoupled buffering/coyote action hooks.
/// </summary>
/// <remarks>The host supplies its observed asynchronous action boundary; all action failures remain visible to that host.</remarks>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot native engine runtime.")]
public partial class GodotUiInputBridge : Node, IInputDeviceTracker
{
    private static readonly string[] DefaultNavigationActionNames =
    [
        "ui_up",
        "ui_down",
        "ui_left",
        "ui_right",
        "ui_focus_next",
        "ui_focus_prev",
        "ui_accept",
    ];

    // 延迟构造原生 StringName 数组，避免纯托管静态辅助测试触发 Godot 原生互操作。
    private static StringName[]? _defaultFocusRecoveryActions;

    private readonly ActionPressCoordinator _actionCoordinator = new();
    private readonly GodotUiInputBridgeController _controller = new();
    private IDisposable? _joyConnectionSubscription;
    private string? _cachedCancelAction;
    private StringName? _cachedCancelActionName;
    private string? _cachedConfirmAction;
    private StringName? _cachedConfirmActionName;
    private IReadOnlyList<string>? _navigationActions;
    private StringName[]? _cachedNavigationActions;
    private WeakReference<Control>? _lastFocusedControl;
    private Action<Func<Task>> _runAction = null!;
    private Action<UiInputAction, Func<bool, Task>>? _runSemanticAction;
    private Action<GodotUiInputBridge>? _exitedTreeCallback;

    /// <summary>
    ///     获取或设置节点离开场景树时触发的一次性内部清理回调（由运行时自动装配挂接，
    ///     用于在外部代码提前移除或释放桥接节点时同步清空已发布的宿主与 DI 引用）。
    /// </summary>
    internal Action<GodotUiInputBridge>? ExitedTreeCallback
    {
        get => Volatile.Read(ref _exitedTreeCallback);
        set => Volatile.Write(ref _exitedTreeCallback, value);
    }

    /// <summary>Gets the underlying pure controller owning unified device tracking, glyph resolution, and action hooks.</summary>
    public GodotUiInputBridgeController Controller => _controller;

    /// <summary>Gets the unified hysteresis input device and hot-plug controller tracker backing this bridge.</summary>
    public GodotInputDeviceHysteresisTracker DeviceTracker => _controller.DeviceTracker;

    /// <summary>Gets the active gamepad glyph layout family reported by <see cref="DeviceTracker" />.</summary>
    public ControllerGlyphFamily ActiveControllerFamily => _controller.ActiveControllerFamily;

    /// <summary>Gets or sets the service belonging to this scene tree.</summary>
    public IUiService Service { get; set; } = null!;

    /// <summary>Gets or sets the native action name used for Back/Cancel.</summary>
    public string CancelAction { get; set; } = "ui_cancel";

    /// <summary>Gets or sets the native action name used for semantic UI Confirm dispatch (default <c>"ui_accept"</c>).</summary>
    public string ConfirmAction { get; set; } = "ui_accept";

    /// <summary>
    ///     Gets or sets the native navigation action names that trigger automatic focus recovery when no control owns focus.
    ///     When <see langword="null" />, defaults to <c>ui_up</c>, <c>ui_down</c>, <c>ui_left</c>, <c>ui_right</c>,
    ///     <c>ui_focus_next</c>, <c>ui_focus_prev</c>, and <c>ui_accept</c>.
    /// </summary>
    public IReadOnlyList<string>? NavigationActions
    {
        get => _navigationActions;
        set
        {
            _navigationActions = value;
            _cachedNavigationActions = null;
        }
    }

    /// <summary>
    ///     Gets or sets whether Confirm/Cancel UI dispatch runs at <see cref="_Input" /> priority ahead of world handlers
    ///     when an active UI view captures that action.
    /// </summary>
    public bool DispatchInInputPhase
    {
        get;
        set;
    }

    /// <summary>
    ///     Gets or sets whether unhandled world pointer and gameplay action events are gated while any visible UI view
    ///     declares <see cref="UiRouteOptions.Modal" />, <see cref="UiRouteOptions.BlocksWorldPointerInput" />, or
    ///     <see cref="UiRouteOptions.BlocksWorldActionInput" /> (default <see langword="true" />).
    /// </summary>
    public bool GateWorldInput { get; set; } = true;

    /// <summary>Gets whether visible UI views currently block world pointer input.</summary>
    public bool IsWorldPointerInputBlocked => ShouldBlockWorldPointerInput(Service?.Snapshot);

    /// <summary>Gets whether visible UI views currently block world gameplay action input.</summary>
    public bool IsWorldActionInputBlocked => ShouldBlockWorldActionInput(Service?.Snapshot);

    /// <summary>Gets or sets the host's action boundary, which must observe the supplied task.</summary>
    public Action<Func<Task>> RunAction
    {
        get => _runAction;
        set
        {
            _runAction = value;
            // 若调用方显式覆写公开 RunAction（例如在 Configure 回调中），清除默认装配的语义动作执行器以确保覆写生效。
            _runSemanticAction = null;
        }
    }

    /// <summary>
    ///     获取或设置带语义动作类别与未处理回退开关的内部执行边界（由 <see cref="Host.GodotRuntimeExtensions" /> 装配）；
    ///     为空时回退到公开的 <see cref="RunAction" />。
    /// </summary>
    internal Action<UiInputAction, Func<bool, Task>>? RunSemanticAction
    {
        get => _runSemanticAction;
        set => _runSemanticAction = value;
    }

    /// <summary>Gets or sets the observed fallback when no UI owns Cancel, for example opening a gameplay pause menu.</summary>
    public Func<Task>? UnhandledCancelAsync
    {
        get;
        set;
    }

    /// <summary>Gets or sets whether navigation input automatically recovers focus when the viewport has no focused control.</summary>
    public bool EnableFocusRecovery { get; set; } = true;

    /// <summary>
    ///     Gets or sets the interactive control focus policy (default <see cref="UiFocusPolicy.Always" />).
    ///     When set to <see cref="UiFocusPolicy.GamepadOnly" />, interactive controls are switched to
    ///     <see cref="Control.FocusModeEnum.All" /> with automatic <see cref="ScrollContainer" /> focus tracking on Gamepad,
    ///     and restored to <see cref="Control.FocusModeEnum.None" /> with non-text focus released on Keyboard/Mouse.
    /// </summary>
    public UiFocusPolicy FocusPolicy
    {
        get => _controller.FocusPolicy;
        set
        {
            if (_controller.FocusPolicy == value)
            {
                return;
            }

            _controller.FocusPolicy = value;
            OnFocusPolicyChanged(value);
        }
    }

    /// <summary>
    ///     Gets or sets an optional resolver returning the currently active top-level focus root control when
    ///     <see cref="FocusPolicy" /> is <see cref="UiFocusPolicy.GamepadOnly" />.
    /// </summary>
    public Func<Control?>? FocusRootResolver
    {
        get;
        set;
    }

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
    [Obsolete("Use ActiveControllerFamily / CurrentDevice instead; scheduled for removal in v6.0.0.", DiagnosticId = "GF_GODOT_0618")]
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

    /// <summary>Occurs when the unified <see cref="DeviceTracker" /> detects an active input device change.</summary>
    public event EventHandler<InputDeviceChangedEventArgs>? DeviceChanged
    {
        add => _controller.DeviceChanged += value;
        remove => _controller.DeviceChanged -= value;
    }

    /// <summary>Occurs when the unified <see cref="DeviceTracker" /> detects a gamepad glyph family change.</summary>
    public event EventHandler<ControllerGlyphFamilyChangedEventArgs>? ActiveControllerFamilyChanged
    {
        add => _controller.ActiveControllerFamilyChanged += value;
        remove => _controller.ActiveControllerFamilyChanged -= value;
    }

    /// <summary>Occurs when the active controller family transitions between input devices.</summary>
    [Obsolete("Use ActiveControllerFamilyChanged / DeviceChanged instead; scheduled for removal in v6.0.0.", DiagnosticId = "GF_GODOT_0618")]
    public event EventHandler<GodotControllerFamilyChangedEventArgs>? ControllerFamilyChanged
    {
        add => _controller.ControllerFamilyChanged += value;
        remove => _controller.ControllerFamilyChanged -= value;
    }

    /// <inheritdoc />
    public override void _EnterTree()
    {
        base._EnterTree();
        AttachDeviceAndFocusPolicyHooks();
    }

    /// <summary>Keeps UI navigation available while gameplay is paused.</summary>
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        if (FocusPolicy == UiFocusPolicy.GamepadOnly)
        {
            SyncFocusPolicyState();
        }
    }

    /// <summary>Clears cached weak focus references and notifies runtime ownership tracking when leaving the scene tree.</summary>
    public override void _ExitTree()
    {
        DetachDeviceAndFocusPolicyHooks();
        NotifyExitedTree();
    }

    /// <summary>
    ///     执行离树清理并触发一次性离树通知回调（纯托管可测试辅助）。
    /// </summary>
    internal void NotifyExitedTree()
    {
        _lastFocusedControl = null;
        var callback = Interlocked.Exchange(ref _exitedTreeCallback, value: null);
        callback?.Invoke(this);
    }

    /// <summary>
    ///     将声明式 <see cref="GodotUiInputBridgeOptions" /> 应用到当前输入桥接实例。
    /// </summary>
    /// <param name="options">要应用的配置选项。</param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> 为 <see langword="null" /> 时抛出。</exception>
    public void ApplyOptions(GodotUiInputBridgeOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.DeviceSwitchOptions is { } switchOptions)
        {
            ReplaceDeviceTrackerOptions(switchOptions);
        }

        CancelAction = options.CancelAction;
        ConfirmAction = options.ConfirmAction;
        NavigationActions = options.NavigationActions is null ? null : [.. options.NavigationActions];
        DispatchInInputPhase = options.DispatchInInputPhase;
        GateWorldInput = options.GateWorldInput;
        EnableFocusRecovery = options.EnableFocusRecovery;
        FocusRootResolver = options.FocusRootResolver;
        FocusPolicy = options.FocusPolicy;
        FocusRecoveryFallback = options.FocusRecoveryFallback;
        UnhandledCancelAsync = options.UnhandledCancelAsync;
        BufferedActions = options.BufferedActions is null ? null : [.. options.BufferedActions];
        RecordBufferedInput = options.RecordBufferedInput;
        ShouldAllowCoyoteAction = options.ShouldAllowCoyoteAction;
        if (options.RunAction is { } runAction)
        {
            RunAction = runAction;
        }

        if (options.StickInnerDeadzone is { } innerDeadzone)
        {
            StickInnerDeadzone = innerDeadzone;
        }

        if (options.StickOuterThreshold is { } outerThreshold)
        {
            StickOuterThreshold = outerThreshold;
        }

        if (options.StickResponseExponent is { } responseExponent)
        {
            StickResponseExponent = responseExponent;
        }
    }

    /// <summary>
    ///     规范化导航焦点恢复动作名称列表（纯托管可测试辅助）：为 <see langword="null" /> 时返回内置默认集合，
    ///     非空时剔除空白项并按原始顺序去重。
    /// </summary>
    /// <param name="configuredActions">调用方配置的导航动作名称集合。</param>
    /// <returns>生效的导航动作名称只读列表。</returns>
    internal static IReadOnlyList<string> ResolveNavigationActionNames(IReadOnlyList<string>? configuredActions)
    {
        if (configuredActions is null)
        {
            return DefaultNavigationActionNames;
        }

        if (configuredActions.Count == 0)
        {
            return [];
        }

        var resolved = new List<string>(configuredActions.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < configuredActions.Count; i++)
        {
            var raw = configuredActions[i];
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            var trimmed = raw.Trim();
            if (seen.Add(trimmed))
            {
                resolved.Add(trimmed);
            }
        }

        return resolved;
    }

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

    /// <summary>
    ///     判定当前 UI 快照中是否存在阻断世界指针输入的可见视图（纯托管可测试辅助）。
    /// </summary>
    /// <param name="snapshot">UI 服务快照。</param>
    /// <returns>需要阻断世界指针输入时返回 <see langword="true" />。</returns>
    public static bool ShouldBlockWorldPointerInput(UiSnapshot? snapshot)
    {
        if (snapshot is null || snapshot.Views.Count == 0)
        {
            return false;
        }

        for (var i = 0; i < snapshot.Views.Count; i++)
        {
            var view = snapshot.Views[i];
            if (view.Visible && (view.Options.Modal || view.Options.BlocksWorldPointerInput))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     判定当前 UI 快照中是否存在阻断世界玩法动作输入的可见视图（纯托管可测试辅助）。
    /// </summary>
    /// <param name="snapshot">UI 服务快照。</param>
    /// <returns>需要阻断世界动作输入时返回 <see langword="true" />。</returns>
    public static bool ShouldBlockWorldActionInput(UiSnapshot? snapshot)
    {
        if (snapshot is null || snapshot.Views.Count == 0)
        {
            return false;
        }

        for (var i = 0; i < snapshot.Views.Count; i++)
        {
            var view = snapshot.Views[i];
            if (view.Visible && (view.Options.Modal || view.Options.BlocksWorldActionInput))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     判定当前 UI 快照中是否存在可接收指定语义动作的活动可见视图（纯托管可测试辅助）。
    /// </summary>
    /// <param name="snapshot">UI 服务快照。</param>
    /// <param name="action">语义 UI 动作。</param>
    /// <returns>存在捕获该动作的活动视图返回 <see langword="true" />。</returns>
    public static bool HasCapturingView(UiSnapshot? snapshot, UiInputAction action)
    {
        if (snapshot is null || snapshot.IsStopping || snapshot.Views.Count == 0)
        {
            return false;
        }

        var requiredMask = action switch
        {
            UiInputAction.Cancel => UiInputActionMask.Cancel,
            UiInputAction.Confirm => UiInputActionMask.Confirm,
            _ => UiInputActionMask.None,
        };
        if (requiredMask == UiInputActionMask.None)
        {
            return false;
        }

        for (var i = 0; i < snapshot.Views.Count; i++)
        {
            var view = snapshot.Views[i];
            if (view.Visible && view.Active && view.Options.CapturedActions.HasFlag(requiredMask))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Tracks active input device family, remembers focus ownership, and forwards buffered/recovery/priority UI input.</summary>
    /// <param name="inputEvent">Native input event.</param>
    public override void _Input(InputEvent inputEvent)
    {
        TrackControllerFamily(inputEvent);
        CaptureCurrentFocusOwner();
        ForwardBufferedActions(inputEvent);

        if (DispatchInInputPhase && TryDispatchSemanticUiAction(inputEvent, requireCapturingView: true))
        {
            return;
        }

        if (FocusPolicy == UiFocusPolicy.GamepadOnly)
        {
            HandleGamepadOnlyInput(inputEvent);
        }

        if (GodotUiInputBridgeController.ShouldRecoverFocusOnNavigation(FocusPolicy, CurrentDevice.DeviceKind, EnableFocusRecovery) &&
            IsFocusRecoveryTrigger(inputEvent) &&
            TryRecoverFocus())
        {
            GetViewport()?.SetInputAsHandled();
        }
    }

    /// <summary>Dispatches non-repeated Cancel/Confirm after native GUI controls have had their turn, and gates blocked world input.</summary>
    /// <param name="inputEvent">Native input event.</param>
    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (TryDispatchSemanticUiAction(inputEvent, requireCapturingView: false))
        {
            return;
        }

        if (GateWorldInput && ShouldSwallowWorldEvent(inputEvent))
        {
            GetViewport()?.SetInputAsHandled();
        }
    }

    /// <summary>
    ///     执行语义 UI 动作并在存在内部宿主边界时传递动作类别与未处理回退权限（纯托管可测试辅助）。
    /// </summary>
    /// <param name="semanticAction">触发的语义 UI 动作。</param>
    /// <param name="operation">接收 <c>allowUnhandledFallback</c> 标志的异步执行委托。</param>
    internal void ExecuteSemanticAction(UiInputAction semanticAction, Func<bool, Task> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        if (_runSemanticAction is { } semanticRunner)
        {
            semanticRunner(semanticAction, operation);
            return;
        }

        RunAction(() => operation(arg: true));
    }

    private bool TryDispatchSemanticUiAction(InputEvent inputEvent, bool requireCapturingView)
    {
        if (Service is null || (RunAction is null && _runSemanticAction is null) || inputEvent.IsEcho() || Service.Snapshot.IsStopping)
        {
            return false;
        }

        var snapshot = Service.Snapshot;
        if (TryMatchAction(inputEvent, CancelAction, ref _cachedCancelAction, ref _cachedCancelActionName))
        {
            if (requireCapturingView && !HasCapturingView(snapshot, UiInputAction.Cancel))
            {
                return false;
            }

            if (!_actionCoordinator.ShouldDispatchUnhandledAction(Controller, inputEvent, CancelAction, Time.GetTicksMsec() / 1000.0))
            {
                return false;
            }

            GetViewport()?.SetInputAsHandled();
            ExecuteSemanticAction(UiInputAction.Cancel, async allowUnhandledFallback =>
            {
                if (!await Service.DispatchActionAsync(UiInputAction.Cancel).ConfigureAwait(true) &&
                    allowUnhandledFallback &&
                    UnhandledCancelAsync is not null)
                {
                    await UnhandledCancelAsync().ConfigureAwait(true);
                }
            });
            return true;
        }

        if (TryMatchAction(inputEvent, ConfirmAction, ref _cachedConfirmAction, ref _cachedConfirmActionName) &&
            HasCapturingView(snapshot, UiInputAction.Confirm))
        {
            var focusOwner = GetViewport()?.GuiGetFocusOwner();
            if (ShouldDeferConfirmToFocusedControl(focusOwner, isPriorityInputPhase: requireCapturingView))
            {
                return false;
            }

            if (!_actionCoordinator.ShouldDispatchUnhandledAction(Controller, inputEvent, ConfirmAction, Time.GetTicksMsec() / 1000.0))
            {
                return false;
            }

            GetViewport()?.SetInputAsHandled();
            ExecuteSemanticAction(UiInputAction.Confirm, async _ =>
                _ = await Service.DispatchActionAsync(UiInputAction.Confirm).ConfigureAwait(true));
            return true;
        }

        return false;
    }

    private static bool ShouldDeferConfirmToFocusedControl(Control? focusOwner, bool isPriorityInputPhase)
    {
        if (focusOwner is null || !IsInstanceValid(focusOwner))
        {
            return false;
        }

        if (focusOwner is LineEdit or TextEdit or CodeEdit)
        {
            return true;
        }

        // 在 _Input 优先阶段，允许已聚焦的原生按钮或可接受确认键的交互控件先执行原生激活；
        // 若未被原生控件消费，将在 _UnhandledInput 阶段回退到语义 Confirm 分发。
        return isPriorityInputPhase &&
               focusOwner is BaseButton { Disabled: false } or SpinBox or Slider or Tree or ItemList;
    }

    private static bool TryMatchAction(
        InputEvent inputEvent,
        string? actionName,
        ref string? cachedName,
        ref StringName? cachedStringName)
    {
        if (string.IsNullOrWhiteSpace(actionName))
        {
            return false;
        }

        if (!string.Equals(cachedName, actionName, StringComparison.Ordinal))
        {
            cachedName = actionName;
            cachedStringName = new StringName(actionName);
        }

        return inputEvent.IsActionPressed(cachedStringName!);
    }

    private bool ShouldSwallowWorldEvent(InputEvent inputEvent)
    {
        var snapshot = Service?.Snapshot;
        if (ShouldBlockWorldPointerInput(snapshot) &&
            inputEvent is InputEventMouseButton or InputEventMouseMotion or InputEventScreenTouch or InputEventScreenDrag)
        {
            return true;
        }

        if (ShouldBlockWorldActionInput(snapshot) &&
            inputEvent is InputEventKey or InputEventJoypadButton or InputEventJoypadMotion)
        {
            return true;
        }

        return false;
    }

    private void TrackControllerFamily(InputEvent inputEvent)
    {
        _ = _controller.ProcessInputEvent(inputEvent);
    }

    private void ReplaceDeviceTrackerOptions(GodotInputDeviceSwitchOptions switchOptions)
    {
        var tracker = new GodotInputDeviceHysteresisTracker(new GodotInputDeviceSwitchOptions
        {
            GamepadAxisThreshold = switchOptions.GamepadAxisThreshold,
            MouseMotionDistanceSquared = switchOptions.MouseMotionDistanceSquared,
        });
        _controller.ReplaceDeviceTracker(tracker);
        if (_joyConnectionSubscription is not null)
        {
            _joyConnectionSubscription.Dispose();
            _joyConnectionSubscription = DeviceTracker.AttachJoyConnectionChanged();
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

    private bool IsFocusRecoveryTrigger(InputEvent inputEvent)
    {
        if (inputEvent.IsEcho())
        {
            return false;
        }

        var actions = GetEffectiveNavigationActions();
        for (var i = 0; i < actions.Length; i++)
        {
            if (inputEvent.IsActionPressed(actions[i]))
            {
                return true;
            }
        }

        return false;
    }

    private StringName[] GetEffectiveNavigationActions()
    {
        if (_navigationActions is null)
        {
            return _defaultFocusRecoveryActions ??= BuildStringNames(DefaultNavigationActionNames);
        }

        if (_cachedNavigationActions is not null)
        {
            return _cachedNavigationActions;
        }

        var names = ResolveNavigationActionNames(_navigationActions);
        _cachedNavigationActions = names.Count == 0 ? [] : BuildStringNames(names);
        return _cachedNavigationActions;
    }

    private static StringName[] BuildStringNames(IReadOnlyList<string> names)
    {
        var compiled = new StringName[names.Count];
        for (var i = 0; i < names.Count; i++)
        {
            compiled[i] = new StringName(names[i]);
        }

        return compiled;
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
#pragma warning restore CS0618
