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
        _options = options ?? new GodotConfirmDialogOptions();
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
        var (overlayLayer, dialog) = CreateStandaloneOverlay(args, options, completion);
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

    private static (CanvasLayer OverlayLayer, GodotConfirmDialog Dialog) CreateStandaloneOverlay(
        ConfirmDialogArgs args,
        GodotConfirmDialogOptions? options,
        TaskCompletionSource<ConfirmDialogChoice> completion)
    {
        var overlayLayer = new CanvasLayer
        {
            Name = "StandaloneConfirmDialogLayer",
            Layer = 100,
            ProcessMode = ProcessModeEnum.Always,
        };
        var scrim = new ColorRect
        {
            Name = "StandaloneConfirmDialogScrim",
            Color = new Color(0f, 0f, 0f, 0.55f),
            MouseFilter = MouseFilterEnum.Stop,
        };
        scrim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        overlayLayer.AddChild(scrim);

        var dialog = new GodotConfirmDialog(args, boolContext: null, choiceContext: null, completion, options)
        {
            ProcessMode = ProcessModeEnum.Always,
        };
        overlayLayer.AddChild(dialog);
        return (overlayLayer, dialog);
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
    public Control? GetInitialFocusControl() => _args.IsDestructive ? _cancelButton : _confirmButton;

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

        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            GetViewport()?.SetInputAsHandled();
            _ = CompleteFromButtonAsync(ConfirmDialogChoice.Cancelled);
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
        if (action == UiInputAction.Cancel)
        {
            await CompleteChoiceAsync(ConfirmDialogChoice.Cancelled, cancellationToken).ConfigureAwait(true);
            return true;
        }

        if (action == UiInputAction.Confirm && !_args.IsDestructive)
        {
            await CompleteChoiceAsync(ConfirmDialogChoice.Confirmed, cancellationToken).ConfigureAwait(true);
            return true;
        }

        return false;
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
        if (!string.IsNullOrWhiteSpace(_options.PanelThemeTypeVariation))
        {
            panel.ThemeTypeVariation = _options.PanelThemeTypeVariation;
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

        var viewportWidth = GetViewportRect().Size.X;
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
        if (!string.IsNullOrWhiteSpace(_options.TitleThemeTypeVariation))
        {
            label.ThemeTypeVariation = _options.TitleThemeTypeVariation;
        }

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
        if (!string.IsNullOrWhiteSpace(_options.MessageThemeTypeVariation))
        {
            label.ThemeTypeVariation = _options.MessageThemeTypeVariation;
        }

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

        cancelButton = CreateActionButton(_args.CancelText, "CancelButton", _options.CancelButtonThemeTypeVariation, ConfirmDialogChoice.Cancelled);
        if (!string.IsNullOrWhiteSpace(_args.SecondaryText))
        {
            _secondaryButton = CreateActionButton(
                _args.SecondaryText,
                "SecondaryButton",
                _options.SecondaryButtonThemeTypeVariation,
                ConfirmDialogChoice.Secondary);
        }

        var confirmVariation = _args.IsDestructive
            ? _options.DestructiveButtonThemeTypeVariation ?? _options.ConfirmButtonThemeTypeVariation
            : _options.ConfirmButtonThemeTypeVariation;
        confirmButton = CreateActionButton(_args.ConfirmText, "ConfirmButton", confirmVariation, ConfirmDialogChoice.Confirmed);

        row.AddChild(cancelButton);
        if (_secondaryButton is not null)
        {
            row.AddChild(_secondaryButton);
        }

        row.AddChild(confirmButton);
        return row;
    }

    private Button CreateActionButton(string text, string name, string? themeVariation, ConfirmDialogChoice choice)
    {
        var button = new Button
        {
            Name = name,
            Text = text,
            CustomMinimumSize = new Vector2(96f, 36f),
        };
        if (!string.IsNullOrWhiteSpace(themeVariation))
        {
            button.ThemeTypeVariation = themeVariation;
        }

        button.Pressed += () => _ = CompleteFromButtonAsync(choice);
        return button;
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
