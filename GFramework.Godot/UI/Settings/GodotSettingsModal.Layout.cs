// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.UI;
using GFramework.Godot.Audio;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     <see cref="GodotSettingsModal" /> 的槽位视觉骨架构建、视口自适应钳位、页签切换、按钮操作与本地化刷新实现。
/// </summary>
public sealed partial class GodotSettingsModal
{
    private static readonly Vector2 DefaultIdealCardSize = new(740f, 596f);
    private static readonly Vector2 DefaultMinCardSize = new(520f, 420f);

    private void BuildVisualTree()
    {
        var idealSize = _spec.IdealCardSize ?? DefaultIdealCardSize;
        _shell = GodotModalShell.Build(
            this,
            new GodotModalShellSpec(
                CardVariation: _spec.PanelVariation,
                PreferredSize: idealSize,
                ViewportMargin: _spec.ViewportMargin,
                ShowBackdropScrim: _spec.ShowBackdropScrim,
                DismissOnBackdropClick: false,
                DismissOnCancel: false,
                AnimateEntrance: _spec.AnimateEntrance,
                CaptureAndRestoreFocus: _spec.CaptureAndRestoreFocus,
                ModalId: _spec.ModalId,
                PauseGroup: _spec.PauseGroup,
                AudioCuePlayer: _spec.AudioCuePlayer),
            stackCoordinator: _spec.StackCoordinator,
            onDismissRequested: OnClosePressed,
            beforeCancel: HandleStackCancel);

        var root = Ui.VBox(_spec.RootBoxVariation, expandFill: true).AddTo(_shell.Card);
        BuildHeader(root);
        _spec.HeaderSlotBuilder?.Invoke(root);

        _tabBar = new SegmentedChoiceBar(
            barVariation: _spec.TabBarVariation,
            itemVariation: _spec.TabButtonVariation)
            .WithName("SettingsTabBarRow")
            .AddTo(root);

        BuildStatusBanner(root);

        _bodyPanel = Ui.Panel(_spec.BodyPanelVariation, expandFill: true)
            .WithName("SettingsTabBodyPanel")
            .AddTo(root);

        BuildFooter(root);
        _shell.Scope.OnViewportResized(this, ClampLayoutToViewport);
        AttachAudioIfConfigured();
    }

    private void BuildHeader(VBoxContainer root)
    {
        if (!_spec.ShowHeaderCloseButton)
        {
            _titleLabel = Ui.Label(_spec.TitleVariation, HorizontalAlignment.Center)
                .WithName("SettingsTitle")
                .AddTo(root);
            return;
        }

        var headerRow = new HBoxContainer
        {
            Name = "SettingsHeaderRow",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        var balanceSpacer = new Control
        {
            Name = "SettingsHeaderSpacer",
            CustomMinimumSize = new Vector2(36f, 0f),
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _titleLabel = Ui.Label(_spec.TitleVariation, HorizontalAlignment.Center)
            .WithName("SettingsTitle");
        _titleLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;

        _headerCloseButton = Ui.Button(
            _spec.HeaderCloseButtonVariation ?? _spec.SecondaryButtonVariation,
            minSize: new Vector2(36f, 36f))
            .WithName("SettingsHeaderCloseButton");
        _headerCloseButton.Text = _texts.HeaderClose?.Invoke() ?? "×";

        headerRow.AddChild(balanceSpacer);
        headerRow.AddChild(_titleLabel);
        headerRow.AddChild(_headerCloseButton);
        root.AddChild(headerRow);
    }

    private void BuildStatusBanner(VBoxContainer root)
    {
        if (!_spec.ShowStatusBanner)
        {
            return;
        }

        _statusBannerPanel = Ui.Panel(_spec.StatusBannerVariation ?? _spec.BodyPanelVariation)
            .WithName("SettingsStatusBanner")
            .AddTo(root);
        _statusBannerPanel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _statusBannerPanel.Visible = false;

        _statusBannerLabel = Ui.Label(variation: null, HorizontalAlignment.Left)
            .WithName("SettingsStatusBannerLabel")
            .AddTo(_statusBannerPanel);
        _statusBannerLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _statusBannerLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
    }

    private void BuildFooter(VBoxContainer root)
    {
        var footer = Ui.HBox(_spec.FooterVariation).WithName("SettingsFooter").AddTo(root);
        footer.SizeFlagsHorizontal = SizeFlags.ExpandFill;

        if (_spec.ShowResetAllButton)
        {
            _resetAllButton = Ui.Button(
                _spec.SecondaryButtonVariation,
                minSize: new Vector2(138f, 38f))
                .WithName("SettingsResetAllButton")
                .AddTo(footer);
        }

        _spec.FooterExtraSlotBuilder?.Invoke(footer);
        _ = Ui.Spacer(expandX: true).AddTo(footer);

        if (_spec.ShowRevertButton)
        {
            _revertButton = Ui.Button(
                _spec.SecondaryButtonVariation,
                minSize: new Vector2(120f, 38f))
                .WithName("SettingsRevertButton")
                .AddTo(footer);
        }

        _closeButton = Ui.Button(
            _spec.SecondaryButtonVariation,
            minSize: new Vector2(120f, 38f))
            .WithName("SettingsCloseButton")
            .AddTo(footer);

        _applyButton = Ui.Button(
            _spec.PrimaryButtonVariation,
            minSize: new Vector2(128f, 38f))
            .WithName("SettingsSaveButton")
            .AddTo(footer);
    }

    private void AttachAudioIfConfigured()
    {
        if (_spec.AudioCuePlayer is null)
        {
            return;
        }

        if (_closeButton is not null)
        {
            GodotUiAudioBinder.MarkCustomClick(_closeButton);
        }

        if (_headerCloseButton is not null)
        {
            GodotUiAudioBinder.MarkCustomClick(_headerCloseButton);
        }

        GodotUiAudioBinder.AttachTree(this, (cueId, _) => _spec.AudioCuePlayer.PlaySfx(cueId));
    }

    private void SyncVisualState()
    {
        RebuildTabs();
        EnsureSectionPagesBuiltIfEager();
        DisplaySection(_controller.ActiveSection);
        RefreshChromeTexts();
        UpdateControlStates();
        ClampLayoutToViewport();
    }

    private void WireSignalsAndEvents()
    {
        _operations.BeginSession();
        _tabBar?.ChoiceSelected += OnTabChoiceSelected;
        _resetAllButton?.Pressed += OnResetAllPressed;
        _revertButton?.Pressed += OnRevertPressed;
        _closeButton?.Pressed += OnClosePressed;
        _headerCloseButton?.Pressed += OnClosePressed;
        _applyButton?.Pressed += OnApplyPressed;

        _resetConfirm.StateChanged += OnResetConfirmStateChanged;
        _controller.SectionsChanged += OnSectionsChanged;
        _controller.ActiveSectionChanged += OnActiveSectionChanged;
        _controller.DirtyStateChanged += OnDirtyOrBusyStateChanged;
        _controller.BusyStateChanged += OnDirtyOrBusyStateChanged;
        _controller.OperationFailed += OnControllerOperationFailed;
    }

    private void UnwireSignalsAndEvents()
    {
        CancelPendingCloseAndResetObservedTask();
        _operations.CancelSession();
        if (_tabBar is not null && GodotObject.IsInstanceValid(_tabBar))
        {
            _tabBar.ChoiceSelected -= OnTabChoiceSelected;
        }

        UnwireButton(_resetAllButton, OnResetAllPressed);
        UnwireButton(_revertButton, OnRevertPressed);
        UnwireButton(_closeButton, OnClosePressed);
        UnwireButton(_headerCloseButton, OnClosePressed);
        UnwireButton(_applyButton, OnApplyPressed);

        _resetConfirm.StateChanged -= OnResetConfirmStateChanged;
        _controller.SectionsChanged -= OnSectionsChanged;
        _controller.ActiveSectionChanged -= OnActiveSectionChanged;
        _controller.DirtyStateChanged -= OnDirtyOrBusyStateChanged;
        _controller.BusyStateChanged -= OnDirtyOrBusyStateChanged;
        _controller.OperationFailed -= OnControllerOperationFailed;
    }

    private void PermanentCleanup()
    {
        CancelUnsavedDialog();
        _shell?.Dispose();
        _operations.Dispose();
        _controller.Dispose();
    }

    private void RebuildTabs()
    {
        if (_tabBar is null || !GodotObject.IsInstanceValid(_tabBar))
        {
            return;
        }

        _tabBar.ClearChoices();
        var sections = _controller.Sections;
        for (var i = 0; i < sections.Count; i++)
        {
            var section = sections[i];
            _ = _tabBar.AddChoice(section.SectionId, section.Title, $"SettingsTab_{section.SectionId}");
        }

        if (_controller.ActiveIndex >= 0 && _controller.ActiveIndex < _tabBar.ChoiceCount)
        {
            _tabBar.SetSelectedIndex(_controller.ActiveIndex);
        }

        WireTabAndFooterFocus();
    }

    private void EnsureSectionPagesBuiltIfEager()
    {
        if (!_spec.EagerBuildSectionPages || _bodyPanel is null || !GodotObject.IsInstanceValid(_bodyPanel))
        {
            return;
        }

        var sections = _controller.Sections;
        for (var i = 0; i < sections.Count; i++)
        {
            _ = EnsureSectionPage(sections[i]);
        }
    }

    private UiSafeScroll EnsureSectionPage(IGameSettingsSection section)
    {
        if (_sectionPages.TryGetValue(section.SectionId, out var existing) &&
            GodotObject.IsInstanceValid(existing))
        {
            return existing;
        }

        var page = UiSafeScroll.Create(_spec.PageMarginVariation, contentVariation: null, expandFill: true);
        page.Name = $"SettingsPage_{section.SectionId}";
        page.Visible = false;
        var content = section.BuildContent(_rowFactory);
        content.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        page.Content.AddChild(content);
        _sectionPages[section.SectionId] = page;
        _bodyPanel!.AddChild(page);
        if (_spec.AudioCuePlayer is { } audioPlayer)
        {
            GodotUiAudioBinder.AttachTree(page, (cueId, _) => audioPlayer.PlaySfx(cueId));
        }

        return page;
    }

    private void DisplaySection(IGameSettingsSection? activeSection)
    {
        if (_bodyPanel is null || !GodotObject.IsInstanceValid(_bodyPanel))
        {
            return;
        }

        foreach (var (_, page) in _sectionPages)
        {
            if (GodotObject.IsInstanceValid(page))
            {
                page.Visible = false;
            }
        }

        if (activeSection is null)
        {
            return;
        }

        var activePage = EnsureSectionPage(activeSection);
        activePage.Visible = true;
        activePage.ScrollVertical = 0;
        if (_tabBar is not null && GodotObject.IsInstanceValid(_tabBar))
        {
            _tabBar.SetSelectedIndex(_controller.ActiveIndex);
        }

        WireTabAndFooterFocus();
    }

    private void ClampLayoutToViewport()
    {
        if (!_treeLifecycle.IsTreeBuilt || !IsInsideTree() || Card is null || !GodotObject.IsInstanceValid(Card))
        {
            return;
        }

        var viewportSize = Size.X > 0f && Size.Y > 0f ? Size : GetViewportRect().Size;
        if (viewportSize.X <= 0f || viewportSize.Y <= 0f)
        {
            return;
        }

        var ideal = _spec.IdealCardSize ?? DefaultIdealCardSize;
        var min = _spec.MinCardSize ?? DefaultMinCardSize;
        var margin = MathF.Max(0f, _spec.ViewportMargin);
        var targetW = MathF.Min(ideal.X, MathF.Max(min.X, viewportSize.X - margin));
        var targetH = MathF.Min(ideal.Y, MathF.Max(min.Y, viewportSize.Y - margin));

        Card.CustomMinimumSize = new Vector2(targetW, targetH);
        if (_bodyPanel is not null && GodotObject.IsInstanceValid(_bodyPanel))
        {
            var bodyH = MathF.Max(_spec.MinBodyHeight, targetH - _spec.BodyReservedHeight);
            _bodyPanel.CustomMinimumSize = new Vector2(0f, bodyH);
        }
    }

    private void RefreshChromeTexts()
    {
        if (_titleLabel is not null && GodotObject.IsInstanceValid(_titleLabel))
        {
            _titleLabel.Text = _texts.Title?.Invoke() ?? "Settings";
        }

        if (_tabBar is not null && GodotObject.IsInstanceValid(_tabBar))
        {
            var sections = _controller.Sections;
            for (var i = 0; i < sections.Count && i < _tabBar.ChoiceCount; i++)
            {
                _tabBar.SetChoiceTitle(i, sections[i].Title);
            }
        }

        RefreshResetButtonPresentation();
        if (_revertButton is not null && GodotObject.IsInstanceValid(_revertButton))
        {
            _revertButton.Text = _texts.Revert?.Invoke() ?? "Revert";
        }

        if (_closeButton is not null && GodotObject.IsInstanceValid(_closeButton))
        {
            _closeButton.Text = _texts.Close?.Invoke() ?? "Close";
        }

        if (_headerCloseButton is not null && GodotObject.IsInstanceValid(_headerCloseButton))
        {
            _headerCloseButton.Text = _texts.HeaderClose?.Invoke() ?? "×";
            _headerCloseButton.TooltipText = _texts.Close?.Invoke() ?? "Close";
        }

        if (_applyButton is not null && GodotObject.IsInstanceValid(_applyButton))
        {
            _applyButton.Text = _texts.Apply?.Invoke() ?? "Save";
        }

        RefreshStatusBanner();
    }

    private void RefreshStatusBanner()
    {
        if (_statusBannerPanel is null || !GodotObject.IsInstanceValid(_statusBannerPanel) ||
            _statusBannerLabel is null || !GodotObject.IsInstanceValid(_statusBannerLabel))
        {
            return;
        }

        var effective = !string.IsNullOrWhiteSpace(_statusMessage)
            ? _statusMessage
            : _texts.DefaultStatusMessage?.Invoke();
        var hasMessage = !string.IsNullOrWhiteSpace(effective);
        _statusBannerLabel.Text = hasMessage ? effective! : string.Empty;
        _statusBannerPanel.Visible = hasMessage;
    }

    private void RefreshResetButtonPresentation()
    {
        if (_resetAllButton is null || !GodotObject.IsInstanceValid(_resetAllButton))
        {
            return;
        }

        var armed = _resetConfirm.IsArmed;
        _resetAllButton.Text = armed
            ? _texts.ResetAllConfirm?.Invoke() ?? "Click again to confirm"
            : _texts.ResetAll?.Invoke() ?? "Reset Defaults";
        var variation = armed ? _spec.DangerButtonVariation : _spec.SecondaryButtonVariation;
        _resetAllButton.ThemeTypeVariation = variation is not null && !variation.IsEmpty
            ? variation
            : new StringName();
    }

    private void UpdateControlStates()
    {
        if (!_treeLifecycle.IsTreeBuilt)
        {
            return;
        }

        var busy = _controller.IsBusy;
        var dirty = _controller.HasUnsavedChanges;

        if (_applyButton is not null && GodotObject.IsInstanceValid(_applyButton))
        {
            _applyButton.Disabled = busy || !dirty;
            var applyVar = dirty ? _spec.PrimaryButtonVariation : _spec.SecondaryButtonVariation;
            _applyButton.ThemeTypeVariation = applyVar is not null && !applyVar.IsEmpty
                ? applyVar
                : new StringName();
        }

        if (_revertButton is not null && GodotObject.IsInstanceValid(_revertButton))
        {
            _revertButton.Disabled = busy || !dirty;
        }

        if (_resetAllButton is not null && GodotObject.IsInstanceValid(_resetAllButton))
        {
            _resetAllButton.Disabled = busy;
        }

        if (_closeButton is not null && GodotObject.IsInstanceValid(_closeButton))
        {
            _closeButton.Disabled = busy;
        }

        if (_headerCloseButton is not null && GodotObject.IsInstanceValid(_headerCloseButton))
        {
            _headerCloseButton.Disabled = busy;
        }

        _tabBar?.SetAllDisabled(busy);
        if (_bodyPanel is not null && GodotObject.IsInstanceValid(_bodyPanel))
        {
            _bodyPanel.ProcessMode = busy ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
            _bodyPanel.MouseFilter = busy ? MouseFilterEnum.Stop : MouseFilterEnum.Pass;
        }
    }

    private void WireTabAndFooterFocus()
    {
        if (_tabBar is null || _tabBar.ChoiceCount == 0)
        {
            return;
        }

        IReadOnlyList<Control>? activePageControls = null;
        if (_controller.ActiveSection is { } active &&
            _sectionPages.TryGetValue(active.SectionId, out var activePage) &&
            GodotObject.IsInstanceValid(activePage))
        {
            activePageControls = GodotFocusHelper.CollectFocusableControls(activePage.Content);
        }

        var footerButtons = new List<Control>(4);
        AddIfValid(footerButtons, _resetAllButton);
        AddIfValid(footerButtons, _revertButton);
        AddIfValid(footerButtons, _closeButton);
        AddIfValid(footerButtons, _applyButton);
        GodotFocusHelper.WireTabPageBridge(_tabBar.Buttons, activePageControls, footerButtons);
    }

    private Func<Task<SettingsCloseDecision>>? ResolveConfirmDelegate()
    {
        if (ConfirmUnsavedChangesAsync is not null)
        {
            return ConfirmUnsavedChangesAsync;
        }

        if (_texts.UnsavedConfirmArgs is null)
        {
            return null;
        }

        return ShowBuiltInUnsavedConfirmAsync;
    }

    private async Task<SettingsCloseDecision> ShowBuiltInUnsavedConfirmAsync()
    {
        if (_unsavedDialogCts is not null || _texts.UnsavedConfirmArgs is null)
        {
            return SettingsCloseDecision.Cancel;
        }

        using var cts = new CancellationTokenSource();
        _unsavedDialogCts = cts;
        try
        {
            var args = _texts.UnsavedConfirmArgs();
            var options = _spec.ConfirmDialogOptionsFactory?.Invoke() ?? new GodotConfirmDialogOptions
            {
                PanelThemeTypeVariationName = _spec.PanelVariation,
                ConfirmButtonThemeTypeVariationName = _spec.PrimaryButtonVariation,
                SecondaryButtonThemeTypeVariationName = _spec.DangerButtonVariation,
                CancelButtonThemeTypeVariationName = _spec.SecondaryButtonVariation,
                AudioCuePlayer = _spec.AudioCuePlayer,
                OpenCueId = _spec.ClickCueId,
                ConfirmCueId = _spec.ClickCueId,
                CancelCueId = _spec.BackCueId,
            };
            var choice = await GodotConfirmDialog.ShowStandaloneAsync(this, args, options, cts.Token).ConfigureAwait(true);
            return choice switch
            {
                ConfirmDialogChoice.Confirmed => SettingsCloseDecision.SaveAndClose,
                ConfirmDialogChoice.Secondary => SettingsCloseDecision.DiscardAndClose,
                _ => SettingsCloseDecision.Cancel,
            };
        }
        catch (OperationCanceledException)
        {
            return SettingsCloseDecision.Cancel;
        }
        finally
        {
            if (ReferenceEquals(_unsavedDialogCts, cts))
            {
                _unsavedDialogCts = null;
            }
        }
    }

    private void CancelUnsavedDialog()
    {
        var cts = Interlocked.Exchange(ref _unsavedDialogCts, value: null);
        if (cts is null)
        {
            return;
        }

        try
        {
            cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // 已释放时忽略。
        }
    }

    private Task<bool> TrackCloseSettingsWorkAsync(
        Func<CancellationToken, Task<bool>> settingsWork,
        CancellationToken cancellationToken) =>
        _operations.TrackAsync(settingsWork, cancellationToken);

    private void CancelPendingCloseAndResetObservedTask()
    {
        _closeCoordinator.CancelPendingClose();
        _pendingCloseObservedTask = Task.CompletedTask;
    }

    private void RaiseCloseRequested()
    {
        Interlocked.Increment(ref _invokingCloseRequested);
        try
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
            if (!_inSyncCancelDispatch && CloseRouteAsync is not null)
            {
                _revertDraftOnClose = false;
                _ = ObserveRouteCloseAsync(CloseRouteAsync(CancellationToken.None));
            }
        }
        finally
        {
            Interlocked.Decrement(ref _invokingCloseRequested);
        }
    }

    private async Task ObserveRouteCloseAsync(Task<UiOperationResult> closeRouteTask)
    {
        try
        {
            _ = await closeRouteTask.ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // 路由关闭取消属于预期控制流。
        }
        catch (Exception ex)
        {
            OperationFailed?.Invoke(this, new SettingsShellOperationFailedEventArgs("CloseRoute", ex));
        }
    }

    private void ScheduleDetachedClose(Func<CancellationToken, Task<bool>> closeAction)
    {
        if (IsInsideTree())
        {
            Callable.From(() => StartObservedCloseOperation(closeAction)).CallDeferred();
            return;
        }

        StartObservedCloseOperation(closeAction);
    }

    private bool CanStartCloseOperation() =>
        !_controller.IsBusy &&
        !_closeCoordinator.IsCloseConfirmationPending &&
        _pendingCloseObservedTask.IsCompleted &&
        !_operations.IsClosing;

    private void StartObservedCloseOperation(Func<CancellationToken, Task<bool>> closeOperation)
    {
        if (!CanStartCloseOperation())
        {
            return;
        }

        _pendingCloseObservedTask = ObserveUiOperationAsync(closeOperation, _treeLifecycle.LifetimeToken);
    }

    private void StartObservedOperation(Func<CancellationToken, Task<bool>> operation)
    {
        if (_controller.IsBusy || _closeCoordinator.IsCloseConfirmationPending || _operations.IsOperationPending || _operations.IsClosing)
        {
            return;
        }

        _ = _operations.TrackAsync(
            async ct =>
            {
                await ObserveUiOperationAsync(operation, ct).ConfigureAwait(true);
                return true;
            },
            _treeLifecycle.LifetimeToken);
    }

    private async Task ObserveUiOperationAsync(
        Func<CancellationToken, Task<bool>> operation,
        CancellationToken cancellationToken)
    {
        try
        {
            _ = await operation(cancellationToken).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // 视图退树或操作被取消。
        }
        catch (Exception ex)
        {
            OperationFailed?.Invoke(this, new SettingsShellOperationFailedEventArgs("SettingsModal", ex));
        }
    }

    private async Task<bool> ExecuteResetAllAsync(CancellationToken cancellationToken)
    {
        if (ResetAllOverrideAsync is not null)
        {
            await ResetAllOverrideAsync(cancellationToken).ConfigureAwait(true);
            RefreshAll();
            RefreshLocalizedTexts();
            UpdateControlStates();
            return true;
        }

        await _controller.ResetAllSectionsAsync(cancellationToken).ConfigureAwait(true);
        RefreshLocalizedTexts();
        UpdateControlStates();
        return true;
    }

    private void PlayCue(string? cueId)
    {
        if (!string.IsNullOrWhiteSpace(cueId))
        {
            _spec.AudioCuePlayer?.PlaySfx(cueId);
        }
    }

    private void OnTabChoiceSelected(object? sender, EventArgs e)
    {
        if (_tabBar is not null)
        {
            SelectTab(_tabBar.ActiveIndex);
        }
    }

    private void OnResetConfirmStateChanged(object? sender, EventArgs e) => RefreshResetButtonPresentation();

    private void OnSectionsChanged(object? sender, EventArgs e)
    {
        RebuildTabs();
        UpdateControlStates();
    }

    private void OnActiveSectionChanged(object? sender, ActiveSettingsSectionChangedEventArgs args)
    {
        DisplaySection(args.ActiveSection);
        UpdateControlStates();
    }

    private void OnDirtyOrBusyStateChanged(object? sender, EventArgs e) => UpdateControlStates();

    private void OnControllerOperationFailed(object? sender, SettingsShellOperationFailedEventArgs args) =>
        OperationFailed?.Invoke(this, args);

    private void OnApplyPressed()
    {
        _resetConfirm.Reset();
        StartObservedOperation(async ct =>
        {
            var applied = await _controller.TryApplyAllAsync(ct).ConfigureAwait(true);
            if (applied)
            {
                RefreshAll();
                RefreshLocalizedTexts();
                UpdateControlStates();
            }

            return applied;
        });
    }

    private void OnRevertPressed()
    {
        _resetConfirm.Reset();
        StartObservedOperation(_controller.TryRevertAllAsync);
    }

    private void OnResetAllPressed()
    {
        if (!_resetConfirm.ConfirmOrArm())
        {
            PlayCue(_spec.ClickCueId);
            return;
        }

        StartObservedOperation(ExecuteResetAllAsync);
    }

    private bool HandleStackCancel()
    {
        if (_unsavedDialogCts is not null)
        {
            CancelUnsavedDialog();
            return true;
        }

        OnClosePressed();
        return true;
    }

    private void OnClosePressed()
    {
        if (!CanStartCloseOperation())
        {
            return;
        }

        _resetConfirm.Reset();
        if (!_controller.HasUnsavedChanges)
        {
            PlayCue(_spec.BackCueId);
        }

        StartObservedCloseOperation(RequestCloseAsync);
    }

    private static void UnwireButton(Button? button, Action handler)
    {
        if (button is not null && GodotObject.IsInstanceValid(button))
        {
            button.Pressed -= handler;
        }
    }

    private int ResolveShoulderInputDirection(InputEvent @event)
    {
        if (@event.IsEcho())
        {
            return 0;
        }

        var prevAction = ResolveOptionalActionName(_spec.PreviousTabAction, ref _previousTabActionName);
        var nextAction = ResolveOptionalActionName(_spec.NextTabAction, ref _nextTabActionName);

        var isPrev = (prevAction is not null && @event.IsActionPressed(prevAction)) ||
                     @event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.LeftShoulder };
        var isNext = (nextAction is not null && @event.IsActionPressed(nextAction)) ||
                     @event is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.RightShoulder };
        return ResolveShoulderTabDirection(isPrev, isNext);
    }

    private static StringName? ResolveOptionalActionName(string? actionName, ref StringName? cache)
    {
        if (string.IsNullOrWhiteSpace(actionName))
        {
            return null;
        }

        return cache ??= new StringName(actionName);
    }

    private bool HasActiveOptionPopupOrRebindListening(out bool isRebindListening)
    {
        isRebindListening = false;
        if (_bodyPanel is null || !GodotObject.IsInstanceValid(_bodyPanel))
        {
            return false;
        }

        var stack = new Stack<Node>();
        stack.Push(_bodyPanel);
        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (!GodotObject.IsInstanceValid(current))
            {
                continue;
            }

            if (current is OptionButton option && option.IsVisibleInTree())
            {
                var popup = option.GetPopup();
                if (popup is not null && GodotObject.IsInstanceValid(popup) && popup.Visible)
                {
                    return true;
                }
            }
            else if (current is PopupMenu { Visible: true })
            {
                return true;
            }
            else if (current is GodotRebindRow { IsListening: true })
            {
                isRebindListening = true;
            }

            var childCount = current.GetChildCount();
            for (var i = 0; i < childCount; i++)
            {
                stack.Push(current.GetChild(i));
            }
        }

        return false;
    }

    private static void AddIfValid(List<Control> list, Control? control)
    {
        if (control is not null && GodotObject.IsInstanceValid(control))
        {
            list.Add(control);
        }
    }
}
