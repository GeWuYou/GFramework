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
    private readonly UiDialogContext<bool> _context;
    private readonly GodotConfirmDialogOptions _options;
    private PanelContainer? _panel;
    private Label? _messageLabel;
    private Button? _confirmButton;
    private Button? _cancelButton;
    private bool _completed;
    private bool _submitting;

    /// <summary>
    ///     使用打开参数、对话框完成上下文与可选样式选项初始化确认对话框。
    /// </summary>
    /// <param name="args">对话框文案与语义参数。</param>
    /// <param name="context">UI 服务提供的类型化结果提交上下文。</param>
    /// <param name="options">可选外观与尺寸配置。</param>
    public GodotConfirmDialog(
        ConfirmDialogArgs args,
        UiDialogContext<bool> context,
        GodotConfirmDialogOptions? options = null)
    {
        _args = args ?? throw new ArgumentNullException(nameof(args));
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _options = options ?? new GodotConfirmDialogOptions();
        Name = "GodotConfirmDialog";
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
        BuildVisualTree();
    }

    /// <inheritdoc />
    public Control? GetInitialFocusControl() => _args.IsDestructive ? _cancelButton : _confirmButton;

    /// <inheritdoc />
    public override void _Ready()
    {
        UpdateResponsiveWidth();
        GetInitialFocusControl()?.GrabFocus();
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
            await CompleteAsync(accepted: false, cancellationToken).ConfigureAwait(true);
            return true;
        }

        if (action == UiInputAction.Confirm && !_args.IsDestructive)
        {
            await CompleteAsync(accepted: true, cancellationToken).ConfigureAwait(true);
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
        panel.AddThemeStyleboxOverride("panel", _options.PanelStyle ?? CreateDefaultPanelStyle());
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

        cancelButton = CreateActionButton(_args.CancelText, "CancelButton", _options.CancelButtonThemeTypeVariation, accepted: false);
        var confirmVariation = _args.IsDestructive
            ? _options.DestructiveButtonThemeTypeVariation ?? _options.ConfirmButtonThemeTypeVariation
            : _options.ConfirmButtonThemeTypeVariation;
        confirmButton = CreateActionButton(_args.ConfirmText, "ConfirmButton", confirmVariation, accepted: true);

        row.AddChild(cancelButton);
        row.AddChild(confirmButton);
        return row;
    }

    private Button CreateActionButton(string text, string name, string? themeVariation, bool accepted)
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

        button.Pressed += () => _ = CompleteFromButtonAsync(accepted);
        return button;
    }

    private async Task CompleteFromButtonAsync(bool accepted)
    {
        try
        {
            await CompleteAsync(accepted, CancellationToken.None).ConfigureAwait(true);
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

    private async Task CompleteAsync(bool accepted, CancellationToken cancellationToken)
    {
        if (_completed || _submitting)
        {
            return;
        }

        _submitting = true;
        try
        {
            var result = accepted
                ? await _context.CompleteAsync(result: true, cancellationToken).ConfigureAwait(true)
                : await _context.CloseAsync(cancellationToken).ConfigureAwait(true);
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
