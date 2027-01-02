// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;
using GFramework.Godot.Input;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     交互式 Godot 键位/手柄按钮/手柄扳机轴改键行控件：
///     支持点击进入监听态、按 <c>Esc</c> / <c>ui_cancel</c> / 手柄 B 取消、忽略滚轮与外部或重置/取消按钮点击、
///     自动过滤纯修饰键、接收超阈值手柄轴输入（如 LT/RT 扳机）、内联冲突确认与键位互换以及单项恢复默认。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes and processes native InputEvent callbacks.")]
public partial class GodotRebindRow : VBoxContainer
{
    /// <summary>监听态捕获手柄轴（如 LT/RT 扳机或摇杆）的默认绝对值阈值。</summary>
    public const float DefaultJoypadAxisCaptureThreshold = 0.5f;

    private static readonly StringName UiCancelAction = new("ui_cancel");

    private readonly RebindRowController _controller;
    private readonly GodotRebindRowElements _elements;
    private readonly Button _bindingButton;
    private readonly Button _resetButton;
    private readonly HBoxContainer _conflictBar;
    private readonly Label _conflictLabel;
    private readonly Button _confirmButton;
    private readonly Button _cancelButton;
    private GodotRebindRowOptions _options;
    private string? _capturedNormalBindingVariation;
    private bool _isListeningVariationApplied;
    private float _joypadAxisCaptureThreshold = DefaultJoypadAxisCaptureThreshold;

    /// <summary>
    ///     监听态下对鼠标按键输入的处理决策（纯托管可测试辅助枚举）。
    /// </summary>
    internal enum MouseListeningDecision
    {
        /// <summary>忽略并不拦截输入（如滚轮滚动或点击重置/取消按钮）。</summary>
        IgnorePassThrough,

        /// <summary>取消监听态并不拦截输入（点击行控件外部区域）。</summary>
        CancelPassThrough,

        /// <summary>捕获该鼠标按键作为新绑定并消费输入。</summary>
        CaptureBinding,
    }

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
        if (ShouldApplyInlineSeparation(_options.ThemeTypeVariation, HasNonEmptyStringName(_options.ThemeTypeVariationName)))
        {
            AddThemeConstantOverride("separation", 6);
        }
        else
        {
            ApplyVariationAndName(this, _options.ThemeTypeVariation, _options.ThemeTypeVariationName, nodeName: null);
        }

        var (mainRow, actionLabel, bindingButton, resetButton) = BuildMainRow(displayLabel);
        _bindingButton = bindingButton;
        _resetButton = resetButton;
        (_conflictBar, _conflictLabel, _confirmButton, _cancelButton) = BuildConflictBar();
        _elements = new GodotRebindRowElements(
            this,
            mainRow,
            actionLabel,
            _bindingButton,
            _resetButton,
            _conflictBar,
            _conflictLabel,
            _confirmButton,
            _cancelButton);

        _options.StyleRow?.Invoke(_elements);

        _controller.StateChanged += (_, _) => RefreshDisplay();
        _controller.RebindCommitted += (_, args) => RebindCommitted?.Invoke(this, args);
        _controller.ConflictDetected += (_, args) => ConflictDetected?.Invoke(this, args);
        _controller.ResetCommitted += (_, args) => ResetCommitted?.Invoke(this, args);
        VisibilityChanged += OnVisibilityChanged;

        RefreshDisplay();
    }

    /// <summary>获取强类型内部控件句柄集合，供外部安全定制主题与布局样式。</summary>
    public GodotRebindRowElements Elements => _elements;

    /// <summary>获取内部纯逻辑改键控制器。</summary>
    public RebindRowController Controller => _controller;

    /// <summary>获取目标动作名称。</summary>
    public string ActionName => _controller.ActionName;

    /// <summary>获取当前是否处于监听输入状态。</summary>
    public bool IsListening => _controller.IsListening;

    /// <summary>获取当前等待用户确认的键位冲突信息。</summary>
    public RebindConflictInfo? PendingConflict => _controller.PendingConflict;

    /// <summary>
    ///     获取或设置监听态捕获 <see cref="InputEventJoypadMotion" />（如 LT/RT 扳机轴）所需的最小绝对值阈值（范围 <c>(0, 1]</c>，默认 <c>0.5</c>）。
    /// </summary>
    public float JoypadAxisCaptureThreshold
    {
        get => _joypadAxisCaptureThreshold;
        set
        {
            if (!float.IsFinite(value) || value <= 0f || value > 1f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    value,
                    "Joypad axis capture threshold must be within (0, 1].");
            }

            _joypadAxisCaptureThreshold = value;
        }
    }

    /// <summary>当键位变更成功提交时触发。</summary>
    public event EventHandler<RebindCommittedEventArgs>? RebindCommitted;

    /// <summary>当检测到需要确认的键位冲突时触发。</summary>
    public event EventHandler<RebindConflictEventArgs>? ConflictDetected;

    /// <summary>当单项恢复默认按钮或 <see cref="ResetToDefault" /> 执行完成后触发。</summary>
    public event EventHandler<RebindResetEventArgs>? ResetCommitted;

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

    /// <summary>原地刷新动作标题、重置按钮、冲突确认/取消按钮与监听提示的本地化文案，避免语言切换时销毁重建控件。</summary>
    /// <param name="displayLabel">最新动作展示标题。</param>
    /// <param name="resetButtonText">可选最新重置按钮文案；为 <see langword="null" /> 时保留原值。</param>
    /// <param name="swapConfirmText">可选最新冲突互换确认按钮文案；为 <see langword="null" /> 时保留原值。</param>
    /// <param name="cancelText">可选最新冲突取消按钮文案；为 <see langword="null" /> 时保留原值。</param>
    /// <param name="listeningText">可选最新监听态提示文案；为 <see langword="null" /> 时保留原值。</param>
    public void UpdateLocalizedTexts(
        string displayLabel,
        string? resetButtonText = null,
        string? swapConfirmText = null,
        string? cancelText = null,
        string? listeningText = null)
    {
        ArgumentNullException.ThrowIfNull(displayLabel);
        _options = ApplyLocalizedTexts(_options, resetButtonText, swapConfirmText, cancelText, listeningText);

        if (GodotObject.IsInstanceValid(_elements.ActionLabel))
        {
            _elements.ActionLabel.Text = displayLabel;
        }

        if (GodotObject.IsInstanceValid(_resetButton))
        {
            _resetButton.Text = _options.ResetButtonText;
        }

        if (GodotObject.IsInstanceValid(_confirmButton))
        {
            _confirmButton.Text = _options.SwapConfirmText;
        }

        if (GodotObject.IsInstanceValid(_cancelButton))
        {
            _cancelButton.Text = _options.CancelText;
        }

        RefreshDisplay();
    }

    /// <summary>刷新绑定按钮文案、监听态主题变体与冲突提示栏可见性。</summary>
    public void RefreshDisplay()
    {
        if (!GodotObject.IsInstanceValid(this) || !GodotObject.IsInstanceValid(_bindingButton))
        {
            return;
        }

        var isListening = _controller.Status == RebindRowStatus.Listening;
        ApplyListeningButtonVariation(isListening);

        if (isListening)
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

        if (@event is null)
        {
            return;
        }

        if (IsCancelEvent(@event))
        {
            GetViewport()?.SetInputAsHandled();
            _controller.Cancel();
            return;
        }

        if (@event is InputEventMouseButton mouseEvent)
        {
            if (!mouseEvent.Pressed)
            {
                return;
            }

            var viewportPoint = mouseEvent.Position;
            var decision = ClassifyMouseInput(
                mouseEvent.ButtonIndex,
                isInsideRow: IsPointOnControl(this, viewportPoint),
                isOnControlActionButton: IsPointOnControl(_resetButton, viewportPoint) ||
                                         IsPointOnControl(_cancelButton, viewportPoint) ||
                                         IsPointOnControl(_confirmButton, viewportPoint));
            if (decision == MouseListeningDecision.IgnorePassThrough)
            {
                return;
            }

            if (decision == MouseListeningDecision.CancelPassThrough)
            {
                _controller.Cancel();
                return;
            }
        }
        else if (!IsNonMouseCaptureCandidate(@event, _joypadAxisCaptureThreshold))
        {
            return;
        }

        if (GodotInputBindingCodec.TryCreateBinding(@event, out var descriptor))
        {
            GetViewport()?.SetInputAsHandled();
            _ = _controller.HandleCapturedBinding(descriptor);
        }
    }

    /// <summary>判定鼠标按键事件是否为滚轮滚动事件（纯托管可测试辅助）。</summary>
    /// <param name="button">鼠标按键枚举。</param>
    /// <returns>滚轮方向按钮返回 <see langword="true" />。</returns>
    internal static bool IsMouseWheelButton(MouseButton button) =>
        button is MouseButton.WheelUp or MouseButton.WheelDown or MouseButton.WheelLeft or MouseButton.WheelRight;

    /// <summary>
    ///     根据鼠标按键类型与点击命中区域判定监听态是否应捕获绑定、透传忽略或取消监听（纯托管可测试辅助）。
    /// </summary>
    /// <param name="button">鼠标按键枚举。</param>
    /// <param name="isInsideRow">点击位置是否落在当前改键行控件矩形内。</param>
    /// <param name="isOnControlActionButton">点击位置是否命中重置或取消/确认辅助按钮。</param>
    /// <returns>监听态鼠标输入处理决策。</returns>
    internal static MouseListeningDecision ClassifyMouseInput(
        MouseButton button,
        bool isInsideRow,
        bool isOnControlActionButton)
    {
        if (IsMouseWheelButton(button) || isOnControlActionButton)
        {
            return MouseListeningDecision.IgnorePassThrough;
        }

        return isInsideRow
            ? MouseListeningDecision.CaptureBinding
            : MouseListeningDecision.CancelPassThrough;
    }

    /// <summary>判定手柄轴输入幅值是否达到改键捕获阈值（纯托管可测试辅助）。</summary>
    /// <param name="axisValue">手柄轴原始数值。</param>
    /// <param name="threshold">最小绝对值阈值。</param>
    /// <returns>有限且绝对值不小于阈值时返回 <see langword="true" />。</returns>
    internal static bool IsJoypadAxisAboveThreshold(
        float axisValue,
        float threshold = DefaultJoypadAxisCaptureThreshold) =>
        float.IsFinite(axisValue) &&
        float.IsFinite(threshold) &&
        threshold > 0f &&
        MathF.Abs(axisValue) >= threshold;

    /// <summary>判定键盘逻辑键、手柄按钮或 <c>ui_cancel</c> 动作是否应取消监听态（纯托管可测试辅助）。</summary>
    /// <param name="key">可选逻辑键（非键盘事件时传 <see cref="Key.None" />）。</param>
    /// <param name="joyButton">可选手柄按钮（非手柄按钮事件时传 <see cref="JoyButton.Invalid" />）。</param>
    /// <param name="isUiCancelActionPressed">原生事件是否触发了 <c>ui_cancel</c> 动作。</param>
    /// <returns>属于取消输入返回 <see langword="true" />。</returns>
    internal static bool IsCancelTrigger(Key key, JoyButton joyButton, bool isUiCancelActionPressed) =>
        isUiCancelActionPressed || key == Key.Escape || joyButton == JoyButton.B;

    /// <summary>
    ///     基于 <see cref="GodotImeKeyHelper.ResolveEffectiveKey(Key, Key, Key)" /> 判定键盘事件是否应取消监听态（纯托管可测试辅助），
    ///     确保 IME 激活导致 <c>Keycode == Key.None</c> 时物理 <see cref="Key.Escape" /> 仍能正常取消监听。
    /// </summary>
    /// <param name="keycode">逻辑键码。</param>
    /// <param name="physicalKeycode">物理键码。</param>
    /// <param name="keyLabel">布局标签键码。</param>
    /// <param name="isPressed">按键是否按下。</param>
    /// <param name="isEcho">是否为长按重复事件。</param>
    /// <param name="isUiCancelActionPressed">原生事件是否触发了 <c>ui_cancel</c> 动作。</param>
    /// <returns>属于取消事件返回 <see langword="true" />。</returns>
    internal static bool IsCancelKeyEvent(
        Key keycode,
        Key physicalKeycode,
        Key keyLabel,
        bool isPressed,
        bool isEcho,
        bool isUiCancelActionPressed)
    {
        if (isEcho)
        {
            return false;
        }

        var effectiveKey = isPressed
            ? GodotImeKeyHelper.ResolveEffectiveKey(keycode, physicalKeycode, keyLabel)
            : Key.None;
        return IsCancelTrigger(effectiveKey, JoyButton.Invalid, isUiCancelActionPressed);
    }

    /// <summary>
    ///     基于 <see cref="GodotImeKeyHelper.ResolveEffectiveKey(Key, Key, Key)" /> 判定键盘事件是否可作为候选重绑按键（纯托管可测试辅助），
    ///     确保 IME 激活导致 <c>Keycode == Key.None</c> 时物理单修饰键（Shift/Ctrl/Alt/Meta）仍被准确拒绝，而有效物理键允许捕获。
    /// </summary>
    /// <param name="keycode">逻辑键码。</param>
    /// <param name="physicalKeycode">物理键码。</param>
    /// <param name="keyLabel">布局标签键码。</param>
    /// <param name="isPressed">按键是否按下。</param>
    /// <param name="isEcho">是否为长按重复事件。</param>
    /// <returns>允许进入绑定编码与捕获流程返回 <see langword="true" />。</returns>
    internal static bool IsKeyboardCaptureCandidate(
        Key keycode,
        Key physicalKeycode,
        Key keyLabel,
        bool isPressed,
        bool isEcho)
    {
        if (!isPressed || isEcho)
        {
            return false;
        }

        var effectiveKey = GodotImeKeyHelper.ResolveEffectiveKey(keycode, physicalKeycode, keyLabel);
        return effectiveKey != Key.None && !GodotKeyFormatting.IsModifierKey(effectiveKey);
    }

    /// <summary>合并非空本地化文案覆写到配置快照（纯托管可测试辅助）。</summary>
    /// <param name="current">当前配置快照。</param>
    /// <param name="resetButtonText">可选重置按钮新文案。</param>
    /// <param name="swapConfirmText">可选冲突确认按钮新文案。</param>
    /// <param name="cancelText">可选冲突取消按钮新文案。</param>
    /// <param name="listeningText">可选监听提示新文案。</param>
    /// <returns>合并后的配置快照。</returns>
    internal static GodotRebindRowOptions ApplyLocalizedTexts(
        GodotRebindRowOptions current,
        string? resetButtonText,
        string? swapConfirmText,
        string? cancelText,
        string? listeningText)
    {
        ArgumentNullException.ThrowIfNull(current);
        return current with
        {
            ResetButtonText = resetButtonText ?? current.ResetButtonText,
            SwapConfirmText = swapConfirmText ?? current.SwapConfirmText,
            CancelText = cancelText ?? current.CancelText,
            ListeningPromptText = listeningText ?? current.ListeningPromptText,
        };
    }

    /// <summary>判定容器未配置主题变体时是否应回退写入默认内联 <c>separation</c> 常量覆写（纯托管可测试辅助）。</summary>
    /// <param name="containerVariation">容器主题变体名称。</param>
    /// <returns>未配置变体需要写入默认内联间距时返回 <see langword="true" />。</returns>
    internal static bool ShouldApplyInlineSeparation(string? containerVariation) =>
        ShouldApplyInlineSeparation(containerVariation, hasContainerVariationName: false);

    /// <summary>判定容器未配置字符串或强类型 <see cref="StringName" /> 主题变体时是否应回退写入默认内联 <c>separation</c> 常量覆写（纯托管可测试辅助）。</summary>
    /// <param name="containerVariation">容器字符串主题变体名称。</param>
    /// <param name="hasContainerVariationName">是否配置了非空 <see cref="StringName" /> 主题变体。</param>
    /// <returns>均未配置变体、需要写入默认内联间距时返回 <see langword="true" />。</returns>
    internal static bool ShouldApplyInlineSeparation(string? containerVariation, bool hasContainerVariationName) =>
        !hasContainerVariationName && string.IsNullOrWhiteSpace(containerVariation);

    /// <summary>解析当前监听状态对应的绑定按钮主题变体名称（纯托管可测试辅助）。</summary>
    /// <param name="isListening">是否处于监听输入状态。</param>
    /// <param name="normalVariation">常规态按钮主题变体。</param>
    /// <param name="listeningVariation">监听态按钮主题变体。</param>
    /// <returns>当前应应用的主题变体名称（可为空）。</returns>
    internal static string? ResolveBindingButtonVariation(
        bool isListening,
        string? normalVariation,
        string? listeningVariation)
    {
        if (string.IsNullOrWhiteSpace(listeningVariation))
        {
            return normalVariation;
        }

        return isListening ? listeningVariation : normalVariation;
    }

    /// <summary>
    ///     计算监听态切换前后绑定按钮主题变体的迁移决策（纯托管可测试辅助）：
    ///     首次进入监听态前捕获按钮当前实际常规变体（保留通过 <c>StyleRow</c> 或外部设置的自定义变体），
    ///     退出监听态时精准还原捕获值，非监听态常规刷新绝不误清空外部变体。
    /// </summary>
    /// <param name="isListening">当前是否处于监听态。</param>
    /// <param name="wasListeningApplied">上一轮是否已应用监听态变体。</param>
    /// <param name="currentButtonVariation">按钮当前的实际主题变体名称。</param>
    /// <param name="capturedNormalVariation">进入监听态前已捕获的常规变体名称。</param>
    /// <param name="configuredNormalVariation">配置选项中声明的常规变体名称。</param>
    /// <param name="listeningVariation">配置选项中声明的监听态变体名称。</param>
    /// <returns>新的应用态标记、捕获的常规变体及需写入按钮的目标变体（为 <see langword="null" /> 表示保持原样不写入）。</returns>
    internal static (bool IsListeningApplied, string? CapturedNormalVariation, string? TargetVariation)
        ComputeListeningVariationTransition(
            bool isListening,
            bool wasListeningApplied,
            string? currentButtonVariation,
            string? capturedNormalVariation,
            string? configuredNormalVariation,
            string? listeningVariation)
    {
        if (string.IsNullOrWhiteSpace(listeningVariation))
        {
            return (false, null, null);
        }

        if (isListening)
        {
            var captured = wasListeningApplied
                ? capturedNormalVariation
                : !string.IsNullOrWhiteSpace(currentButtonVariation)
                    ? currentButtonVariation
                    : configuredNormalVariation;
            return (true, captured, listeningVariation);
        }

        if (!wasListeningApplied)
        {
            return (false, null, null);
        }

        var restored = !string.IsNullOrWhiteSpace(capturedNormalVariation)
            ? capturedNormalVariation
            : configuredNormalVariation;
        return (false, null, restored ?? string.Empty);
    }

    private static bool IsCancelEvent(InputEvent @event)
    {
        if (@event.IsEcho())
        {
            return false;
        }

        var isUiCancel = @event.IsActionPressed(UiCancelAction);
        if (@event is InputEventKey keyEvent)
        {
            return IsCancelKeyEvent(
                keyEvent.Keycode,
                keyEvent.PhysicalKeycode,
                keyEvent.KeyLabel,
                keyEvent.Pressed,
                keyEvent.Echo,
                isUiCancel);
        }

        var joyButton = @event is InputEventJoypadButton { Pressed: true } joyEvent ? joyEvent.ButtonIndex : JoyButton.Invalid;
        return IsCancelTrigger(Key.None, joyButton, isUiCancel);
    }

    /// <summary>
    ///     将视口坐标点经由控件的 <c>GetGlobalTransformWithCanvas()</c> 逆变换转换到控件局部坐标系，
    ///     并判定其是否落在 <c>[0, controlSize)</c> 矩形内（正确支持缩放、偏移或旋转的 <see cref="CanvasLayer" /> 与控件变换）。
    /// </summary>
    /// <param name="globalTransformWithCanvas">控件从局部坐标系到视口画布坐标系的仿射变换。</param>
    /// <param name="controlSize">控件局部尺寸。</param>
    /// <param name="viewportPoint">来自 <see cref="InputEventMouse.Position" /> 的视口坐标点。</param>
    /// <returns>命中控件局部区域时返回 <see langword="true" />；尺寸非正或变换奇异时返回 <see langword="false" />。</returns>
    internal static bool IsViewportPointInsideControl(
        Transform2D globalTransformWithCanvas,
        Vector2 controlSize,
        Vector2 viewportPoint)
    {
        if (!float.IsFinite(controlSize.X) || !float.IsFinite(controlSize.Y) ||
            controlSize.X <= 0f || controlSize.Y <= 0f ||
            !float.IsFinite(viewportPoint.X) || !float.IsFinite(viewportPoint.Y))
        {
            return false;
        }

        var determinant = (globalTransformWithCanvas.X.X * globalTransformWithCanvas.Y.Y) -
                          (globalTransformWithCanvas.X.Y * globalTransformWithCanvas.Y.X);
        if (!float.IsFinite(determinant) || MathF.Abs(determinant) < 1e-6f)
        {
            return false;
        }

        var localPoint = globalTransformWithCanvas.AffineInverse() * viewportPoint;
        if (!float.IsFinite(localPoint.X) || !float.IsFinite(localPoint.Y))
        {
            return false;
        }

        return new Rect2(Vector2.Zero, controlSize).HasPoint(localPoint);
    }

    private static bool IsPointOnControl(Control? control, Vector2 viewportPoint) =>
        control is not null &&
        GodotObject.IsInstanceValid(control) &&
        control.IsVisibleInTree() &&
        IsViewportPointInsideControl(control.GetGlobalTransformWithCanvas(), control.Size, viewportPoint);

    private static bool IsNonMouseCaptureCandidate(InputEvent @event, float axisThreshold) => @event switch
    {
        InputEventKey keyEvent => IsKeyboardCaptureCandidate(
            keyEvent.Keycode,
            keyEvent.PhysicalKeycode,
            keyEvent.KeyLabel,
            keyEvent.Pressed,
            keyEvent.Echo),
        InputEventJoypadButton joyButton => joyButton.Pressed,
        InputEventJoypadMotion joyMotion => IsJoypadAxisAboveThreshold(joyMotion.AxisValue, axisThreshold),
        _ => false,
    };

    private (HBoxContainer MainRow, Label ActionLabel, Button BindingButton, Button ResetButton) BuildMainRow(string displayLabel)
    {
        var mainRow = new HBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        if (ShouldApplyInlineSeparation(_options.MainRowThemeTypeVariation, HasNonEmptyStringName(_options.MainRowThemeTypeVariationName)))
        {
            mainRow.AddThemeConstantOverride("separation", 10);
        }
        else
        {
            ApplyVariationAndName(mainRow, _options.MainRowThemeTypeVariation, _options.MainRowThemeTypeVariationName, nodeName: null);
        }

        var actionLabel = new Label
        {
            Text = displayLabel,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
        };
        ApplyVariationAndName(
            actionLabel,
            _options.ActionLabelThemeTypeVariation,
            _options.ActionLabelThemeTypeVariationName,
            _options.ActionLabelName);

        var bindingButton = new Button
        {
            CustomMinimumSize = _options.BindingButtonMinSize ?? new Vector2(160f, 0f),
        };
        ApplyVariationAndName(
            bindingButton,
            _options.BindingButtonThemeTypeVariation,
            _options.BindingButtonThemeTypeVariationName,
            _options.BindingButtonName);
        bindingButton.Pressed += OnBindingButtonPressed;

        var resetButton = new Button
        {
            Text = _options.ResetButtonText,
        };
        if (_options.ResetButtonMinSize is { } resetMinSize)
        {
            resetButton.CustomMinimumSize = resetMinSize;
        }

        ApplyVariationAndName(
            resetButton,
            _options.ResetButtonThemeTypeVariation,
            _options.ResetButtonThemeTypeVariationName,
            _options.ResetButtonName);
        resetButton.Pressed += ResetToDefault;

        mainRow.AddChild(actionLabel);
        mainRow.AddChild(bindingButton);
        mainRow.AddChild(resetButton);
        AddChild(mainRow);
        return (mainRow, actionLabel, bindingButton, resetButton);
    }

    private (HBoxContainer Bar, Label PromptLabel, Button ConfirmButton, Button CancelButton) BuildConflictBar()
    {
        var bar = new HBoxContainer
        {
            Visible = false,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        if (ShouldApplyInlineSeparation(_options.ConflictBarThemeTypeVariation, HasNonEmptyStringName(_options.ConflictBarThemeTypeVariationName)))
        {
            bar.AddThemeConstantOverride("separation", 8);
        }
        else
        {
            ApplyVariationAndName(bar, _options.ConflictBarThemeTypeVariation, _options.ConflictBarThemeTypeVariationName, nodeName: null);
        }

        var label = new Label
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        ApplyVariationAndName(label, _options.ConflictLabelThemeTypeVariation, _options.ConflictLabelThemeTypeVariationName, nodeName: null);

        var confirmButton = new Button
        {
            Text = _options.SwapConfirmText,
        };
        ApplyVariationAndName(confirmButton, _options.ConfirmButtonThemeTypeVariation, _options.ConfirmButtonThemeTypeVariationName, nodeName: null);
        confirmButton.Pressed += ConfirmConflictSwap;

        var cancelButton = new Button
        {
            Text = _options.CancelText,
        };
        ApplyVariationAndName(cancelButton, _options.CancelButtonThemeTypeVariation, _options.CancelButtonThemeTypeVariationName, nodeName: null);
        cancelButton.Pressed += CancelConflict;

        bar.AddChild(label);
        bar.AddChild(confirmButton);
        bar.AddChild(cancelButton);
        AddChild(bar);
        return (bar, label, confirmButton, cancelButton);
    }

    private void ApplyListeningButtonVariation(bool isListening)
    {
        var current = _bindingButton.ThemeTypeVariation;
        var currentName = current is not null && !current.IsEmpty ? current.ToString() : null;
        var configuredNormal = ResolveVariationText(
            _options.BindingButtonThemeTypeVariation,
            _options.BindingButtonThemeTypeVariationName);
        var configuredListening = ResolveVariationText(
            _options.ListeningThemeTypeVariation,
            _options.ListeningThemeTypeVariationName);
        var (nextApplied, nextCaptured, targetVariation) = ComputeListeningVariationTransition(
            isListening,
            _isListeningVariationApplied,
            currentName,
            _capturedNormalBindingVariation,
            configuredNormal,
            configuredListening);

        _isListeningVariationApplied = nextApplied;
        _capturedNormalBindingVariation = nextCaptured;
        if (targetVariation is null)
        {
            return;
        }

        _bindingButton.ThemeTypeVariation = targetVariation.Length == 0
            ? new StringName()
            : targetVariation;
    }

    private static bool HasNonEmptyStringName(StringName? variationName) =>
        variationName is not null && !variationName.IsEmpty;

    private static string? ResolveVariationText(string? textVariation, StringName? nameVariation) =>
        HasNonEmptyStringName(nameVariation) ? nameVariation!.ToString() : textVariation;

    private static void ApplyVariationAndName(Control control, string? variation, StringName? variationName, string? nodeName)
    {
        if (HasNonEmptyStringName(variationName))
        {
            control.ThemeTypeVariation = variationName!;
        }
        else if (!string.IsNullOrWhiteSpace(variation))
        {
            control.ThemeTypeVariation = variation;
        }

        if (!string.IsNullOrWhiteSpace(nodeName))
        {
            control.Name = nodeName;
        }
    }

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
