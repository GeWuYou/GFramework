// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.UI;

namespace GFramework.Godot.UI;

/// <summary>
///     基于纯 <see cref="Control" /> 的可主题化确认对话框，避免原生 <see cref="ConfirmationDialog" /> 弹出子窗口破坏全屏样式与聚焦。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot Control and SceneTree runtime.")]
public partial class GodotConfirmDialog : CenterContainer, IUiActionTarget, IGodotUiInitialFocus
{
    // 延迟构造原生 StringName，避免纯托管静态辅助测试在无引擎宿主下触发 Godot 原生互操作。
    private static StringName? _uiCancelAction;
    private static StringName UiCancelAction => _uiCancelAction ??= new("ui_cancel");

    /// <summary>
    ///     获取或设置可复用的全局默认对话框样式与选项预设；
    ///     当构造函数、<see cref="ShowStandaloneAsync" /> 或 <see cref="ShowNoticeAsync(Node, string, string, string, GodotConfirmDialogOptions?, CancellationToken)" />
    ///     未显式传入 <c>options</c> 时自动采用该预设。
    /// </summary>
    public static GodotConfirmDialogOptions? DefaultOptions
    {
        get;
        set;
    }

    /// <summary>标识当前持有焦点的对话框按钮槽位（纯托管可测试辅助枚举）。</summary>
    internal enum FocusedDialogButton
    {
        /// <summary>无按钮聚焦或焦点不在本对话框按钮上。</summary>
        None,

        /// <summary>焦点位于主确认按钮。</summary>
        Confirm,

        /// <summary>焦点位于次级操作按钮。</summary>
        Secondary,

        /// <summary>焦点位于取消按钮。</summary>
        Cancel,
    }
    private readonly ConfirmDialogArgs _args;
    private readonly UiDialogContext<bool>? _boolContext;
    private readonly UiDialogContext<ConfirmDialogChoice>? _choiceContext;
    private readonly TaskCompletionSource<ConfirmDialogChoice>? _standaloneCompletion;
    private readonly GodotConfirmDialogOptions _options;
    private PanelContainer? _panel;
    private Label? _messageLabel;
    private Button? _confirmButton;
    private Button? _secondaryButton;
    private Button? _cancelButton;
    private ulong _openedAtTicksMsec;
    private bool _completed;
    private bool _submitting;

    /// <summary>
    ///     使用打开参数、布尔结果上下文与可选样式选项初始化双态确认对话框。
    /// </summary>
    /// <param name="args">对话框文案与语义参数。</param>
    /// <param name="context">UI 服务提供的布尔结果提交上下文。</param>
    /// <param name="options">可选外观与尺寸配置。</param>
    public GodotConfirmDialog(
        ConfirmDialogArgs args,
        UiDialogContext<bool> context,
        GodotConfirmDialogOptions? options = null)
        : this(args, boolContext: context ?? throw new ArgumentNullException(nameof(context)), choiceContext: null, standaloneCompletion: null, options)
    {
    }

    /// <summary>
    ///     使用打开参数、三态选择上下文与可选样式选项初始化三态确认对话框（支持确认 / 次级操作 / 取消）。
    /// </summary>
    /// <param name="args">对话框文案与语义参数。</param>
    /// <param name="context">UI 服务提供的三态选择结果提交上下文。</param>
    /// <param name="options">可选外观与尺寸配置。</param>
    public GodotConfirmDialog(
        ConfirmDialogArgs args,
        UiDialogContext<ConfirmDialogChoice> context,
        GodotConfirmDialogOptions? options = null)
        : this(args, boolContext: null, choiceContext: context ?? throw new ArgumentNullException(nameof(context)), standaloneCompletion: null, options)
    {
    }

    private GodotConfirmDialog(
        ConfirmDialogArgs args,
        UiDialogContext<bool>? boolContext,
        UiDialogContext<ConfirmDialogChoice>? choiceContext,
        TaskCompletionSource<ConfirmDialogChoice>? standaloneCompletion,
        GodotConfirmDialogOptions? options)
    {
        _args = args ?? throw new ArgumentNullException(nameof(args));
        _boolContext = boolContext;
        _choiceContext = choiceContext;
        _standaloneCompletion = standaloneCompletion;
        _options = options ?? DefaultOptions ?? new GodotConfirmDialogOptions();
        Name = "GodotConfirmDialog";
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        BuildVisualTree();
    }

    /// <summary>
    ///     无需通过 <see cref="IUiService" /> 路由注册，直接在指定父节点下弹出带半透明遮罩与焦点陷阱的独立确认对话框，
    ///     等待玩家选择（确认 / 次级 / 取消）并自动清理节点与恢复先前焦点。
    /// </summary>
    /// <param name="parent">挂载独立对话框覆盖层的父节点。</param>
    /// <param name="args">对话框文案与语义参数。</param>
    /// <param name="options">可选外观、防抖、动效与音效选项。</param>
    /// <param name="cancellationToken">可选取消令牌；取消时关闭对话框并返回 <see cref="ConfirmDialogChoice.Cancelled" />。</param>
    /// <returns>玩家选择的 <see cref="ConfirmDialogChoice" />。</returns>
    public static async Task<ConfirmDialogChoice> ShowStandaloneAsync(
        Node parent,
        ConfirmDialogArgs args,
        GodotConfirmDialogOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(args);

        if (cancellationToken.IsCancellationRequested)
        {
            return ConfirmDialogChoice.Cancelled;
        }

        var previousFocus = GodotFocusHelper.CaptureFocusOwner(parent);
        var completion = new TaskCompletionSource<ConfirmDialogChoice>(TaskCreationOptions.RunContinuationsAsynchronously);
        var (overlayLayer, dialog) = CreateStandaloneOverlay(args, options ?? DefaultOptions, completion);
        void OnTreeExiting() => completion.TrySetResult(ConfirmDialogChoice.Cancelled);
        overlayLayer.TreeExiting += OnTreeExiting;
        dialog.TreeExiting += OnTreeExiting;
        parent.AddChild(overlayLayer);

        var cancelReg = cancellationToken.Register(() =>
            completion.TrySetResult(ConfirmDialogChoice.Cancelled));
        await using (cancelReg.ConfigureAwait(true))
        {
            try
            {
                return await completion.Task.ConfigureAwait(true);
            }
            finally
            {
                CleanupStandaloneOverlay(overlayLayer, dialog, OnTreeExiting);
                _ = GodotFocusHelper.RestoreFocusOrFallback(previousFocus, viewportContext: parent);
            }
        }
    }

    /// <summary>
    ///     解析独立确认弹窗覆盖层的渲染层级、背景遮罩色与点击遮罩关闭策略（纯托管可测试辅助）。
    /// </summary>
    /// <param name="options">可选弹窗配置；为空时返回框架默认值。</param>
    /// <returns>生效的层级、遮罩颜色与点击遮罩关闭开关。</returns>
    internal static (int Layer, Color ScrimColor, bool DismissOnScrimClick) ResolveStandaloneOverlaySettings(
        GodotConfirmDialogOptions? options)
    {
        var resolved = options ?? new GodotConfirmDialogOptions();
        return (resolved.StandaloneLayer, resolved.StandaloneScrimColor, resolved.DismissOnScrimClick);
    }

    /// <summary>
    ///     判定点击独立模态遮罩时是否应提交关闭选择及对应结果（纯托管可测试辅助）。
    /// </summary>
    /// <param name="dismissOnScrimClick">是否开启了点击遮罩关闭。</param>
    /// <param name="hideCancelButton">当前是否为单按钮通知模式。</param>
    /// <returns>应触发的选择；不允许遮罩关闭时返回 <see langword="null" />。</returns>
    internal static ConfirmDialogChoice? ResolveScrimClickChoice(bool dismissOnScrimClick, bool hideCancelButton)
    {
        if (!dismissOnScrimClick)
        {
            return null;
        }

        return hideCancelButton ? ConfirmDialogChoice.Confirmed : ConfirmDialogChoice.Cancelled;
    }

    private static (CanvasLayer OverlayLayer, GodotConfirmDialog Dialog) CreateStandaloneOverlay(
        ConfirmDialogArgs args,
        GodotConfirmDialogOptions? options,
        TaskCompletionSource<ConfirmDialogChoice> completion)
    {
        var (layer, scrimColor, dismissOnScrimClick) = ResolveStandaloneOverlaySettings(options);
        var overlayLayer = new CanvasLayer
        {
            Name = "StandaloneConfirmDialogLayer",
            Layer = layer,
            ProcessMode = ProcessModeEnum.Always,
        };
        var scrim = new ColorRect
        {
            Name = "StandaloneConfirmDialogScrim",
            Color = scrimColor,
            MouseFilter = MouseFilterEnum.Stop,
        };
        scrim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        overlayLayer.AddChild(scrim);

        var dialog = new GodotConfirmDialog(args, boolContext: null, choiceContext: null, completion, options)
        {
            ProcessMode = ProcessModeEnum.Always,
        };
        if (dismissOnScrimClick)
        {
            scrim.GuiInput += @event =>
            {
                if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                {
                    dialog.HandleStandaloneScrimClick();
                }
            };
        }

        overlayLayer.AddChild(dialog);
        return (overlayLayer, dialog);
    }

    private void HandleStandaloneScrimClick()
    {
        if (_completed || _submitting)
        {
            return;
        }

        if (ResolveScrimClickChoice(_options.DismissOnScrimClick, _args.HideCancelButton) is { } choice)
        {
            _ = CompleteFromButtonAsync(choice);
        }
    }

    private static void CleanupStandaloneOverlay(
        CanvasLayer overlayLayer,
        GodotConfirmDialog dialog,
        Action onTreeExiting)
    {
        if (GodotObject.IsInstanceValid(dialog))
        {
            dialog.TreeExiting -= onTreeExiting;
        }

        if (GodotObject.IsInstanceValid(overlayLayer))
        {
            overlayLayer.TreeExiting -= onTreeExiting;
            overlayLayer.GetParent()?.RemoveChild(overlayLayer);
            if (!overlayLayer.IsQueuedForDeletion())
            {
                overlayLayer.QueueFree();
            }
        }
    }

    /// <summary>
    ///     弹出仅含单个确认按钮的独立通知/警示对话框（Notice / Alert 模式），等待玩家确认、按取消键或取消令牌触发后自动清理并恢复焦点。
    /// </summary>
    /// <param name="parent">挂载独立对话框覆盖层的父节点。</param>
    /// <param name="title">对话框标题。</param>
    /// <param name="message">对话框正文内容。</param>
    /// <param name="confirmText">单确认按钮文案（默认 <c>"OK"</c>）。</param>
    /// <param name="options">可选外观、防抖、动效与音效选项；为空时回退至 <see cref="DefaultOptions" />。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>通知对话框关闭时完成的异步任务。</returns>
    public static async Task ShowNoticeAsync(
        Node parent,
        string title,
        string message,
        string confirmText = "OK",
        GodotConfirmDialogOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parent);
        var args = ConfirmDialogArgs.Notice(title, message, confirmText);
        _ = await ShowStandaloneAsync(parent, args, options ?? DefaultOptions, cancellationToken).ConfigureAwait(true);
    }

    /// <summary>
    ///     使用指定参数弹出单按钮通知/警示对话框（强制启用 <see cref="ConfirmDialogArgs.HideCancelButton" />）。
    /// </summary>
    /// <param name="parent">挂载独立对话框覆盖层的父节点。</param>
    /// <param name="args">对话框文案参数。</param>
    /// <param name="options">可选外观、防抖、动效与音效选项；为空时回退至 <see cref="DefaultOptions" />。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>通知对话框关闭时完成的异步任务。</returns>
    public static async Task ShowNoticeAsync(
        Node parent,
        ConfirmDialogArgs args,
        GodotConfirmDialogOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(args);
        var noticeArgs = args with
        {
            HideCancelButton = true,
            IsDestructive = false,
            SecondaryText = null,
        };
        _ = await ShowStandaloneAsync(parent, noticeArgs, options ?? DefaultOptions, cancellationToken).ConfigureAwait(true);
    }

    /// <summary>
    ///     根据语义输入动作、破坏性标记、单按钮通知模式与当前聚焦按钮，解析应提交的选择结果（纯托管可测试辅助）。
    ///     当收到 <see cref="UiInputAction.Confirm" /> 且焦点落在取消或次级按钮上时，严格尊重当前聚焦按钮而非盲目确认。
    /// </summary>
    /// <param name="action">触发的 UI 语义动作。</param>
    /// <param name="isDestructive">是否为破坏性确认框。</param>
    /// <param name="hideCancelButton">是否为单按钮通知模式。</param>
    /// <param name="focusedButton">当前持有焦点的按钮槽位。</param>
    /// <returns>应提交的选择；无需处理时返回 <see langword="null" />。</returns>
    internal static ConfirmDialogChoice? ResolveActionChoice(
        UiInputAction action,
        bool isDestructive,
        bool hideCancelButton,
        FocusedDialogButton focusedButton)
    {
        if (action == UiInputAction.Cancel)
        {
            return hideCancelButton ? ConfirmDialogChoice.Confirmed : ConfirmDialogChoice.Cancelled;
        }

        if (action != UiInputAction.Confirm)
        {
            return null;
        }

        return focusedButton switch
        {
            FocusedDialogButton.Cancel => hideCancelButton ? ConfirmDialogChoice.Confirmed : ConfirmDialogChoice.Cancelled,
            FocusedDialogButton.Secondary => ConfirmDialogChoice.Secondary,
            FocusedDialogButton.Confirm => ConfirmDialogChoice.Confirmed,
            _ => isDestructive ? null : ConfirmDialogChoice.Confirmed,
        };
    }

    /// <summary>
    ///     判定独立模态输入框收到的按键/手柄按钮/动作标志是否代表取消输入（纯托管可测试辅助）。
    /// </summary>
    /// <param name="isEscapePressed">是否按下非回声 Escape 键。</param>
    /// <param name="isUiCancelActionPressed">是否触发非回声 <c>ui_cancel</c> 动作。</param>
    /// <param name="isGamepadCancelPressed">是否按下手柄 B（取消）键。</param>
    /// <returns>属于取消输入时返回 <see langword="true" />。</returns>
    internal static bool IsStandaloneCancelInput(
        bool isEscapePressed,
        bool isUiCancelActionPressed,
        bool isGamepadCancelPressed) =>
        isEscapePressed || isUiCancelActionPressed || isGamepadCancelPressed;

    /// <summary>
    ///     判定当前时间戳是否仍处于打开后的确认防抖保护期内（纯托管可测试辅助）。
    /// </summary>
    /// <param name="openedAtMsec">对话框打开时的单调毫秒时间戳。</param>
    /// <param name="nowMsec">当前单调毫秒时间戳。</param>
    /// <param name="debounceMs">配置的防抖毫秒数（小于等于 0 时不防抖）。</param>
    /// <returns>仍处于防抖期内应忽略确认点击时返回 <see langword="true" />。</returns>
    public static bool IsConfirmDebounced(ulong openedAtMsec, ulong nowMsec, int debounceMs)
    {
        if (debounceMs <= 0)
        {
            return false;
        }

        if (nowMsec < openedAtMsec)
        {
            return false;
        }

        return (nowMsec - openedAtMsec) < (ulong)debounceMs;
    }

    /// <inheritdoc />
    public Control? GetInitialFocusControl() =>
        _args.IsDestructive && !_args.HideCancelButton ? _cancelButton : _confirmButton;

    /// <inheritdoc />
    public override void _Ready()
    {
        _openedAtTicksMsec = Time.GetTicksMsec();
        UpdateResponsiveWidth();
        if (_options.AnimatePopup && _panel is not null && GodotObject.IsInstanceValid(_panel))
        {
            _ = GodotUiMotion.AnimatePopup(_panel);
        }

        PlayOptionalCue(_options.OpenCueId);
        GetInitialFocusControl()?.GrabFocus();
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (_standaloneCompletion is null || _completed)
        {
            return;
        }

        if (GodotFocusHelper.HandleFocusTrapInput(this, @event))
        {
            return;
        }

        var isEscapePressed = @event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape };
        var isGamepadCancelPressed = @event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.B };
        var isUiCancelPressed = @event.IsActionPressed(UiCancelAction) && !@event.IsEcho();
        if (IsStandaloneCancelInput(isEscapePressed, isUiCancelPressed, isGamepadCancelPressed))
        {
            GetViewport()?.SetInputAsHandled();
            var cancelChoice = _args.HideCancelButton
                ? ConfirmDialogChoice.Confirmed
                : ConfirmDialogChoice.Cancelled;
            _ = CompleteFromButtonAsync(cancelChoice);
        }
    }

    /// <inheritdoc />
    public override void _Notification(int what)
    {
        base._Notification(what);
        if (what == NotificationResized)
        {
            UpdateResponsiveWidth();
        }
    }

    /// <inheritdoc />
    public async Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken = default)
    {
        var focused = ResolveFocusedButton();
        var resolved = ResolveActionChoice(action, _args.IsDestructive, _args.HideCancelButton, focused);
        if (resolved is null)
        {
            return false;
        }

        await CompleteChoiceAsync(resolved.Value, cancellationToken).ConfigureAwait(true);
        return true;
    }

    private FocusedDialogButton ResolveFocusedButton()
    {
        var owner = IsInsideTree() ? GetViewport()?.GuiGetFocusOwner() : null;
        if (owner is null || !GodotObject.IsInstanceValid(owner))
        {
            return FocusedDialogButton.None;
        }

        if (ReferenceEquals(owner, _cancelButton))
        {
            return FocusedDialogButton.Cancel;
        }

        if (ReferenceEquals(owner, _secondaryButton))
        {
            return FocusedDialogButton.Secondary;
        }

        if (ReferenceEquals(owner, _confirmButton))
        {
            return FocusedDialogButton.Confirm;
        }

        return FocusedDialogButton.None;
    }

    private void BuildVisualTree()
    {
        var (minWidth, wrapWidth) = ComputeDialogWidths(availableViewportWidth: 0f);
        var panel = new PanelContainer
        {
            Name = "ConfirmDialogPanel",
            CustomMinimumSize = new Vector2(minWidth, 0f),
            MouseFilter = MouseFilterEnum.Stop,
        };
        if (ApplyThemeVariation(panel, _options.PanelThemeTypeVariation, _options.PanelThemeTypeVariationName))
        {
            if (_options.PanelStyle is not null)
            {
                panel.AddThemeStyleboxOverride("panel", _options.PanelStyle);
            }
        }
        else
        {
            panel.AddThemeStyleboxOverride("panel", _options.PanelStyle ?? CreateDefaultPanelStyle());
        }

        _panel = panel;
        AddChild(panel);

        var root = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        root.AddThemeConstantOverride("separation", 14);
        panel.AddChild(root);

        var titleLabel = CreateTitleLabel();
        var messageLabel = CreateMessageLabel(wrapWidth);
        _messageLabel = messageLabel;
        var buttonsRow = BuildButtonsRow(out _cancelButton, out _confirmButton);

        root.AddChild(titleLabel);
        root.AddChild(messageLabel);
        root.AddChild(buttonsRow);
        _options.CustomizeControls?.Invoke(panel, titleLabel, messageLabel, _confirmButton, _cancelButton);
        _options.CustomizeDialogControls?.Invoke(
            new GodotConfirmDialogControls(panel, titleLabel, messageLabel, _confirmButton, _secondaryButton, _cancelButton));
    }

    private void UpdateResponsiveWidth()
    {
        if (!IsInsideTree() || _panel is null || !GodotObject.IsInstanceValid(_panel))
        {
            return;
        }

        var logicalWidth = GodotUiLayoutMeasure.ResolveLogicalViewportSize(this).X;
        var viewportWidth = logicalWidth > 1f ? logicalWidth : GetViewportRect().Size.X;
        var (minWidth, wrapWidth) = ComputeDialogWidths(viewportWidth);
        _panel.CustomMinimumSize = new Vector2(minWidth, _panel.CustomMinimumSize.Y);
        if (_messageLabel is not null && GodotObject.IsInstanceValid(_messageLabel))
        {
            _messageLabel.CustomMinimumSize = new Vector2(wrapWidth, _messageLabel.CustomMinimumSize.Y);
        }
    }

    private (float MinWidth, float WrapWidth) ComputeDialogWidths(float availableViewportWidth)
    {
        var configuredMin = MathF.Max(260f, _options.MinWidth);
        var configuredMax = MathF.Max(configuredMin, _options.MaxWidth);
        if (availableViewportWidth > 80f)
        {
            var maxAllowed = MathF.Max(220f, availableViewportWidth - 40f);
            configuredMax = MathF.Min(configuredMax, maxAllowed);
            configuredMin = MathF.Min(configuredMin, configuredMax);
        }

        var wrapWidth = MathF.Max(180f, configuredMax - 40f);
        return (configuredMin, wrapWidth);
    }

    private Label CreateTitleLabel()
    {
        var label = new Label
        {
            Name = "TitleLabel",
            Text = _args.Title,
            HorizontalAlignment = HorizontalAlignment.Left,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _ = ApplyThemeVariation(label, _options.TitleThemeTypeVariation, _options.TitleThemeTypeVariationName);

        return label;
    }

    private Label CreateMessageLabel(float wrapWidth)
    {
        var label = new Label
        {
            Name = "MessageLabel",
            Text = _args.Message,
            HorizontalAlignment = HorizontalAlignment.Left,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(MathF.Max(220f, wrapWidth), 0f),
        };
        _ = ApplyThemeVariation(label, _options.MessageThemeTypeVariation, _options.MessageThemeTypeVariationName);

        return label;
    }

    private HBoxContainer BuildButtonsRow(out Button cancelButton, out Button confirmButton)
    {
        var row = new HBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.End,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        row.AddThemeConstantOverride("separation", 10);

        cancelButton = CreateActionButton(
            _args.CancelText,
            "CancelButton",
            _options.CancelButtonThemeTypeVariation,
            _options.CancelButtonThemeTypeVariationName,
            ConfirmDialogChoice.Cancelled);
        if (_args.HideCancelButton)
        {
            cancelButton.Visible = false;
            cancelButton.Disabled = true;
            cancelButton.FocusMode = FocusModeEnum.None;
        }

        if (!_args.HideCancelButton && !string.IsNullOrWhiteSpace(_args.SecondaryText))
        {
            _secondaryButton = CreateActionButton(
                _args.SecondaryText,
                "SecondaryButton",
                _options.SecondaryButtonThemeTypeVariation,
                _options.SecondaryButtonThemeTypeVariationName,
                ConfirmDialogChoice.Secondary);
        }

        var (confirmVariation, confirmVariationName) = ResolveConfirmButtonVariation(
            _args.IsDestructive,
            _options.ConfirmButtonThemeTypeVariation,
            _options.ConfirmButtonThemeTypeVariationName,
            HasNonEmptyStringName(_options.ConfirmButtonThemeTypeVariationName),
            _options.DestructiveButtonThemeTypeVariation,
            _options.DestructiveButtonThemeTypeVariationName,
            HasNonEmptyStringName(_options.DestructiveButtonThemeTypeVariationName));
        confirmButton = CreateActionButton(
            _args.ConfirmText,
            "ConfirmButton",
            confirmVariation,
            confirmVariationName,
            ConfirmDialogChoice.Confirmed);

        row.AddChild(cancelButton);
        if (_secondaryButton is not null)
        {
            row.AddChild(_secondaryButton);
        }

        row.AddChild(confirmButton);
        return row;
    }

    /// <summary>
    ///     解析主确认按钮的主题变体优先级（纯托管可测试辅助）：
    ///     当处于破坏性模式时，优先完整解析危险按钮变体（<c>DestructiveButtonThemeTypeVariationName</c> -> <c>DestructiveButtonThemeTypeVariation</c>），
    ///     仅当两者均为空时才回退至普通确认按钮变体，避免普通确认按钮的 <see cref="StringName" /> 变体掩盖字符串危险样式。
    /// </summary>
    /// <param name="isDestructive">是否为破坏性确认对话框。</param>
    /// <param name="confirmText">普通确认按钮字符串主题变体。</param>
    /// <param name="confirmName">普通确认按钮 <see cref="StringName" /> 主题变体。</param>
    /// <param name="hasConfirmName">普通确认按钮 <see cref="StringName" /> 主题变体是否非空。</param>
    /// <param name="destructiveText">危险确认按钮字符串主题变体。</param>
    /// <param name="destructiveName">危险确认按钮 <see cref="StringName" /> 主题变体。</param>
    /// <param name="hasDestructiveName">危险确认按钮 <see cref="StringName" /> 主题变体是否非空。</param>
    /// <returns>解析后的最终字符串变体与 <see cref="StringName" /> 变体对。</returns>
    internal static (string? TextVariation, StringName? NameVariation) ResolveConfirmButtonVariation(
        bool isDestructive,
        string? confirmText,
        StringName? confirmName,
        bool hasConfirmName,
        string? destructiveText,
        StringName? destructiveName,
        bool hasDestructiveName)
    {
        if (isDestructive)
        {
            if (hasDestructiveName)
            {
                return (null, destructiveName);
            }

            if (!string.IsNullOrWhiteSpace(destructiveText))
            {
                return (destructiveText, null);
            }
        }

        if (hasConfirmName)
        {
            return (null, confirmName);
        }

        return (!string.IsNullOrWhiteSpace(confirmText) ? confirmText : null, null);
    }

    private Button CreateActionButton(
        string text,
        string name,
        string? themeVariation,
        StringName? themeVariationName,
        ConfirmDialogChoice choice)
    {
        var button = new Button
        {
            Name = name,
            Text = text,
            CustomMinimumSize = new Vector2(96f, 36f),
        };
        _ = ApplyThemeVariation(button, themeVariation, themeVariationName);

        button.Pressed += () => _ = CompleteFromButtonAsync(choice);
        return button;
    }

    private static bool HasNonEmptyStringName(StringName? nameVariation) =>
        nameVariation is not null && !nameVariation.IsEmpty;

    private static bool ApplyThemeVariation(Control control, string? textVariation, StringName? nameVariation)
    {
        if (HasNonEmptyStringName(nameVariation))
        {
            control.ThemeTypeVariation = nameVariation!;
            return true;
        }

        if (!string.IsNullOrWhiteSpace(textVariation))
        {
            control.ThemeTypeVariation = textVariation;
            return true;
        }

        return false;
    }

    private async Task CompleteFromButtonAsync(ConfirmDialogChoice choice)
    {
        try
        {
            await CompleteChoiceAsync(choice, CancellationToken.None).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // 对话框关闭取消属于预期控制流。
        }
        catch (Exception ex)
        {
            GD.PushError($"[GodotConfirmDialog] Dialog completion failed: {ex}");
        }
    }

    private async Task CompleteChoiceAsync(ConfirmDialogChoice choice, CancellationToken cancellationToken)
    {
        if (_completed || _submitting)
        {
            return;
        }

        if (choice != ConfirmDialogChoice.Cancelled &&
            _openedAtTicksMsec > 0 &&
            IsConfirmDebounced(_openedAtTicksMsec, Time.GetTicksMsec(), _options.ConfirmDebounceMs))
        {
            return;
        }

        _submitting = true;
        try
        {
            PlayOptionalCue(choice == ConfirmDialogChoice.Cancelled ? _options.CancelCueId : _options.ConfirmCueId);
            if (_standaloneCompletion is not null)
            {
                _completed = true;
                _standaloneCompletion.TrySetResult(choice);
                return;
            }

            UiOperationResult result;
            if (_choiceContext is not null)
            {
                result = choice == ConfirmDialogChoice.Cancelled
                    ? await _choiceContext.CloseAsync(cancellationToken).ConfigureAwait(true)
                    : await _choiceContext.CompleteAsync(choice, cancellationToken).ConfigureAwait(true);
            }
            else
            {
                result = choice == ConfirmDialogChoice.Confirmed
                    ? await _boolContext!.CompleteAsync(result: true, cancellationToken).ConfigureAwait(true)
                    : await _boolContext!.CloseAsync(cancellationToken).ConfigureAwait(true);
            }

            if (result.Status == UiOperationStatus.Applied)
            {
                _completed = true;
            }
        }
        finally
        {
            _submitting = false;
        }
    }

    private void PlayOptionalCue(string? cueId)
    {
        if (_options.AudioCuePlayer is { } audio && !string.IsNullOrWhiteSpace(cueId) && audio.HasSfx(cueId))
        {
            _ = audio.PlaySfx(cueId);
        }
    }

    private static StyleBoxFlat CreateDefaultPanelStyle()
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.08f, 0.10f, 0.14f, 0.96f),
            BorderColor = new Color(0.45f, 0.50f, 0.60f, 0.85f),
            ContentMarginLeft = 20f,
            ContentMarginRight = 20f,
            ContentMarginTop = 18f,
            ContentMarginBottom = 18f,
        };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(6);
        return style;
    }
}
