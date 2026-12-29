// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Setting;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     可复用的标签页式 Godot 设置弹窗外壳容器：
///     通过 <see cref="IGameSettingsSection" /> 或跨分组共享草稿 <see cref="IGameSettingsSection{TDraft}" />
///     插件化承载音频、画面、键位、无障碍与语言分组，并在 <see cref="_Ready" /> 中延迟构建节点树、
///     在 <see cref="_ExitTree" /> 中完整反订阅信号与取消在途操作，杜绝构造函数建节点与 <c>async void</c> 信号处理。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes and wires Godot UI signals.")]
public partial class GodotSettingsShell : PanelContainer
{
    private readonly SettingsShellController _controller = new();
    private readonly SettingsRowFactory _rowFactory;
    private readonly GodotSettingsShellOptions _options;
    private readonly Dictionary<string, Control> _sectionViews = new(StringComparer.Ordinal);
    private readonly SettingsShellTreeLifecycle _treeLifecycle;

    private TabBar? _tabBar;
    private ScrollContainer? _scrollContainer;
    private MarginContainer? _contentHost;
    private Button? _resetButton;
    private Button? _revertButton;
    private Button? _applyButton;
    private Task _pendingOperationTask = Task.CompletedTask;

    /// <summary>
    ///     使用默认配置初始化设置外壳（遵循 Godot 生命周期规范，不在构造函数中实例化任何 Godot 节点）。
    /// </summary>
    public GodotSettingsShell()
        : this(options: null)
    {
    }

    /// <summary>
    ///     使用可选配置初始化标签页式 Godot 设置外壳（节点树延迟至 <see cref="_Ready" /> 构建）。
    /// </summary>
    /// <param name="options">可选的外壳文案、本地化提供器与布局配置。</param>
    public GodotSettingsShell(GodotSettingsShellOptions? options)
    {
        _options = options ?? new GodotSettingsShellOptions();
        _rowFactory = new SettingsRowFactory(_options.RowFactoryOptions);
        _treeLifecycle = new SettingsShellTreeLifecycle(
            BuildVisualTree,
            WireSignalsAndEvents,
            UnwireSignalsAndEvents,
            SyncVisualState,
            _controller.Dispose);
    }

    /// <summary>当底部 Apply、Revert 或 Reset 操作因底层异常失败时触发（草稿保留可供重试）。</summary>
    public event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed;

    /// <summary>获取内部纯逻辑设置外壳协调器。</summary>
    public SettingsShellController Controller => _controller;

    /// <summary>获取外壳用于构建行控件的共享工厂。</summary>
    public SettingsRowFactory RowFactory => _rowFactory;

    /// <summary>获取最近一次由按钮或取消输入发起的受观察异步操作任务（供宿主安全退出前等待）。</summary>
    public Task PendingOperationTask => _pendingOperationTask;

    /// <inheritdoc />
    public override void _EnterTree()
    {
        base._EnterTree();
        _treeLifecycle.OnEnterTree();
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        base._Ready();
        _treeLifecycle.OnReady();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        _treeLifecycle.OnExitTree();
        base._ExitTree();
    }

    /// <inheritdoc />
    public override void _Notification(int what)
    {
        if ((long)what == NotificationPredelete)
        {
            _treeLifecycle.OnPermanentDestroy();
        }

        base._Notification(what);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _treeLifecycle.OnPermanentDestroy();
        }

        base.Dispose(disposing);
    }

    /// <summary>为设置外壳绑定跨分组共享的 <see cref="SettingsDraftController{TDraft}" />。</summary>
    /// <typeparam name="TDraft">跨分组共享草稿快照类型。</typeparam>
    /// <param name="draft">跨分组共享草稿控制器。</param>
    /// <param name="loadSnapshot">读取当前已提交快照的委托。</param>
    /// <param name="createDefaults">创建默认快照的委托。</param>
    /// <param name="commitAsync">提交并持久化草稿的异步委托。</param>
    /// <param name="revertPreviewAsync">可选实时预览回滚委托。</param>
    public void ConfigureDraft<TDraft>(
        SettingsDraftController<TDraft> draft,
        Func<TDraft> loadSnapshot,
        Func<TDraft> createDefaults,
        Func<TDraft, CancellationToken, Task> commitAsync,
        Func<TDraft, CancellationToken, Task>? revertPreviewAsync = null) =>
        _controller.ConfigureDraft(draft, loadSnapshot, createDefaults, commitAsync, revertPreviewAsync);

    /// <summary>向设置外壳注册绑定到共享草稿的设置分组。</summary>
    /// <typeparam name="TDraft">跨分组共享草稿快照类型。</typeparam>
    /// <param name="section">要添加的草稿设置分组。</param>
    public void RegisterDraftSection<TDraft>(IGameSettingsSection<TDraft> section) =>
        _controller.RegisterDraftSection(section);

    /// <summary>向设置外壳注册独立设置分组并在节点树就绪后刷新页签。</summary>
    /// <param name="section">要添加的设置分组。</param>
    public void RegisterSection(IGameSettingsSection section) => _controller.RegisterSection(section);

    /// <summary>按分组标识移除设置分组并销毁其缓存视图。</summary>
    /// <param name="sectionId">目标分组标识。</param>
    /// <returns>成功移除返回 <see langword="true" />。</returns>
    public bool UnregisterSection(string sectionId)
    {
        if (!_controller.UnregisterSection(sectionId))
        {
            return false;
        }

        if (_sectionViews.Remove(sectionId, out var view) && GodotObject.IsInstanceValid(view))
        {
            view.QueueFree();
        }

        return true;
    }

    /// <summary>刷新全部已注册设置分组的数据与页签显示。</summary>
    public void RefreshAll() => _controller.RefreshAll();

    /// <summary>在语言切换后刷新所有设置分组控件文案、页签标题与底部操作栏按钮文案。</summary>
    public void RefreshLocalizedTexts()
    {
        _controller.RefreshLocalizedTexts();
        if (_treeLifecycle.IsTreeBuilt)
        {
            RefreshTabTitles();
            RefreshFooterTexts();
        }
    }

    /// <summary>
    ///     处理取消/返回输入（如 <c>ui_cancel</c> / Escape）：
    ///     依次委派给忙碌门控、当前激活分组与 <c>Controller.CancelRequested</c> 事件；
    ///     若仍未消费且存在未保存修改并启用 <see cref="GodotSettingsShellOptions.RevertUnsavedChangesOnCancel" />，
    ///     则以受观察方式回滚草稿并返回 <see langword="true" />；干净状态下返回 <see langword="false" /> 供宿主关闭弹窗。
    /// </summary>
    /// <returns>外壳消费了本次取消输入返回 <see langword="true" />；宿主可关闭弹窗返回 <see langword="false" />。</returns>
    public bool HandleCancelInput()
    {
        if (_controller.HandleCancelInput())
        {
            return true;
        }

        if (_options.RevertUnsavedChangesOnCancel && _controller.HasUnsavedChanges)
        {
            StartObservedOperation(_controller.TryRevertAllAsync);
            return true;
        }

        return false;
    }

    /// <summary>异步提交共享草稿与所有脏分组变更。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>实际提交的单元数量。</returns>
    public Task<int> ApplyAllAsync(CancellationToken cancellationToken = default) =>
        _controller.ApplyAllAsync(cancellationToken);

    /// <summary>异步回滚所有未保存草稿。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示回滚完成的异步任务。</returns>
    public Task RevertAllAsync(CancellationToken cancellationToken = default) =>
        _controller.RevertAllAsync(cancellationToken);

    private void BuildVisualTree()
    {
        var rootBox = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        rootBox.AddThemeConstantOverride("separation", _options.ShellSeparation);

        _tabBar = new TabBar
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };

        (_scrollContainer, _contentHost) = BuildScrollRegion();
        var (footer, resetButton, revertButton, applyButton) = BuildFooter();
        _resetButton = resetButton;
        _revertButton = revertButton;
        _applyButton = applyButton;

        rootBox.AddChild(_tabBar);
        rootBox.AddChild(_scrollContainer);
        rootBox.AddChild(footer);
        AddChild(rootBox);
    }

    private void SyncVisualState()
    {
        RebuildTabs();
        DisplaySection(_controller.ActiveSection);
        RefreshFooterTexts();
        UpdateControlStates();
    }

    private void WireSignalsAndEvents()
    {
        _tabBar?.TabSelected += OnTabSelected;
        _resetButton?.Pressed += OnResetPressed;
        _revertButton?.Pressed += OnRevertPressed;
        _applyButton?.Pressed += OnApplyPressed;

        _controller.SectionsChanged += OnSectionsChanged;
        _controller.ActiveSectionChanged += OnActiveSectionChanged;
        _controller.DirtyStateChanged += OnDirtyOrBusyStateChanged;
        _controller.BusyStateChanged += OnDirtyOrBusyStateChanged;
        _controller.OperationFailed += OnControllerOperationFailed;
    }

    private void UnwireSignalsAndEvents()
    {
        if (_tabBar is not null && GodotObject.IsInstanceValid(_tabBar))
        {
            _tabBar.TabSelected -= OnTabSelected;
        }

        if (_resetButton is not null && GodotObject.IsInstanceValid(_resetButton))
        {
            _resetButton.Pressed -= OnResetPressed;
        }

        if (_revertButton is not null && GodotObject.IsInstanceValid(_revertButton))
        {
            _revertButton.Pressed -= OnRevertPressed;
        }

        if (_applyButton is not null && GodotObject.IsInstanceValid(_applyButton))
        {
            _applyButton.Pressed -= OnApplyPressed;
        }

        _controller.SectionsChanged -= OnSectionsChanged;
        _controller.ActiveSectionChanged -= OnActiveSectionChanged;
        _controller.DirtyStateChanged -= OnDirtyOrBusyStateChanged;
        _controller.BusyStateChanged -= OnDirtyOrBusyStateChanged;
        _controller.OperationFailed -= OnControllerOperationFailed;
    }

    private static (ScrollContainer Scroll, MarginContainer Host) BuildScrollRegion()
    {
        var scroll = new ScrollContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
            ClipContents = true,
            FollowFocus = true,
        };
        var host = new MarginContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        scroll.AddChild(host);
        return (scroll, host);
    }

    private (HBoxContainer Footer, Button ResetButton, Button RevertButton, Button ApplyButton) BuildFooter()
    {
        var footer = new HBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        footer.AddThemeConstantOverride("separation", _options.FooterSeparation);

        var resetButton = new Button
        {
            Text = ResolveResetButtonText(),
            Disabled = true,
        };

        var spacer = new Control
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };

        var revertButton = new Button
        {
            Text = ResolveRevertButtonText(),
        };

        var applyButton = new Button
        {
            Text = ResolveApplyButtonText(),
            Disabled = true,
        };

        footer.AddChild(resetButton);
        footer.AddChild(spacer);
        footer.AddChild(revertButton);
        footer.AddChild(applyButton);
        return (footer, resetButton, revertButton, applyButton);
    }

    private void RebuildTabs()
    {
        if (_tabBar is null || !GodotObject.IsInstanceValid(_tabBar))
        {
            return;
        }

        _tabBar.ClearTabs();
        foreach (var section in _controller.Sections)
        {
            _tabBar.AddTab(section.Title);
        }

        if (_controller.ActiveIndex >= 0 && _controller.ActiveIndex < _tabBar.TabCount)
        {
            _tabBar.CurrentTab = _controller.ActiveIndex;
        }
    }

    private void RefreshTabTitles()
    {
        if (_tabBar is null || !GodotObject.IsInstanceValid(_tabBar))
        {
            return;
        }

        var sections = _controller.Sections;
        if (_tabBar.TabCount != sections.Count)
        {
            RebuildTabs();
            return;
        }

        for (var i = 0; i < sections.Count; i++)
        {
            _tabBar.SetTabTitle(i, sections[i].Title);
        }
    }

    private void RefreshFooterTexts()
    {
        if (_applyButton is not null && GodotObject.IsInstanceValid(_applyButton))
        {
            _applyButton.Text = ResolveApplyButtonText();
        }

        if (_revertButton is not null && GodotObject.IsInstanceValid(_revertButton))
        {
            _revertButton.Text = ResolveRevertButtonText();
        }

        if (_resetButton is not null && GodotObject.IsInstanceValid(_resetButton))
        {
            _resetButton.Text = ResolveResetButtonText();
        }
    }

    private void DisplaySection(IGameSettingsSection? activeSection)
    {
        if (_contentHost is null || !GodotObject.IsInstanceValid(_contentHost) ||
            _scrollContainer is null || !GodotObject.IsInstanceValid(_scrollContainer))
        {
            return;
        }

        foreach (var (_, view) in _sectionViews)
        {
            if (GodotObject.IsInstanceValid(view))
            {
                view.Visible = false;
            }
        }

        if (activeSection is null)
        {
            return;
        }

        if (!_sectionViews.TryGetValue(activeSection.SectionId, out var activeView) ||
            !GodotObject.IsInstanceValid(activeView))
        {
            activeView = activeSection.BuildContent(_rowFactory);
            activeView.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _sectionViews[activeSection.SectionId] = activeView;
            _contentHost.AddChild(activeView);
        }

        activeView.Visible = true;
        _scrollContainer.ScrollVertical = 0;
    }

    private void UpdateControlStates()
    {
        if (!_treeLifecycle.IsTreeBuilt)
        {
            return;
        }

        var busy = _controller.IsBusy;
        if (_applyButton is not null && GodotObject.IsInstanceValid(_applyButton))
        {
            _applyButton.Disabled = busy || !_controller.HasUnsavedChanges;
        }

        if (_revertButton is not null && GodotObject.IsInstanceValid(_revertButton))
        {
            _revertButton.Disabled = busy;
        }

        if (_resetButton is not null && GodotObject.IsInstanceValid(_resetButton))
        {
            _resetButton.Disabled = busy || _controller.ActiveSection is null;
        }

        if (_tabBar is not null && GodotObject.IsInstanceValid(_tabBar))
        {
            for (var i = 0; i < _tabBar.TabCount; i++)
            {
                _tabBar.SetTabDisabled(i, busy);
            }
        }

        if (_contentHost is not null && GodotObject.IsInstanceValid(_contentHost))
        {
            _contentHost.ProcessMode = busy ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
            _contentHost.MouseFilter = busy ? MouseFilterEnum.Stop : MouseFilterEnum.Pass;
        }
    }

    private void StartObservedOperation(Func<CancellationToken, Task<bool>> operation)
    {
        if (_controller.IsBusy)
        {
            return;
        }

        var token = _treeLifecycle.LifetimeToken;
        _pendingOperationTask = ObserveUiOperationAsync(operation, token);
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
            // 外壳已退出场景树或操作被取消。
        }
        catch (Exception ex)
        {
            OperationFailed?.Invoke(this, new SettingsShellOperationFailedEventArgs("Shell", ex));
        }
    }

    private string ResolveApplyButtonText() => _options.ApplyButtonTextProvider?.Invoke() ?? _options.ApplyButtonText;

    private string ResolveRevertButtonText() => _options.RevertButtonTextProvider?.Invoke() ?? _options.RevertButtonText;

    private string ResolveResetButtonText() =>
        _options.ResetSectionButtonTextProvider?.Invoke() ?? _options.ResetSectionButtonText;

    private void OnTabSelected(long tabIndex) => _controller.SelectSection((int)tabIndex);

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

    private void OnApplyPressed() => StartObservedOperation(_controller.TryApplyAllAsync);

    private void OnRevertPressed() => StartObservedOperation(_controller.TryRevertAllAsync);

    private void OnResetPressed() => StartObservedOperation(_controller.TryResetActiveSectionAsync);
}
