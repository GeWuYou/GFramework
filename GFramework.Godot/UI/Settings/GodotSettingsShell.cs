// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     可复用的标签页式 Godot 设置弹窗外壳容器：
///     通过 <see cref="IGameSettingsSection" /> 插件化承载音频、画面、键位、无障碍等分组，
///     并提供统一滚动内容区与底部 <c>Apply / Cancel / Reset Section</c> 事务操作栏。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes and wires Godot UI signals.")]
public partial class GodotSettingsShell : PanelContainer
{
    private readonly SettingsShellController _controller = new();
    private readonly SettingsRowFactory _rowFactory;
    private readonly GodotSettingsShellOptions _options;
    private readonly TabBar _tabBar;
    private readonly ScrollContainer _scrollContainer;
    private readonly MarginContainer _contentHost;
    private readonly Button _resetButton;
    private readonly Button _revertButton;
    private readonly Button _applyButton;
    private readonly Dictionary<string, Control> _sectionViews = new(StringComparer.Ordinal);

    /// <summary>
    ///     使用可选配置初始化标签页式 Godot 设置外壳。
    /// </summary>
    /// <param name="options">可选的外壳文案与布局配置。</param>
    public GodotSettingsShell(GodotSettingsShellOptions? options = null)
    {
        _options = options ?? new GodotSettingsShellOptions();
        _rowFactory = new SettingsRowFactory(_options.RowFactoryOptions);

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
        _tabBar.TabSelected += tabIndex => _controller.SelectSection((int)tabIndex);

        (_scrollContainer, _contentHost) = BuildScrollRegion();
        var (footer, resetButton, revertButton, applyButton) = BuildFooter();
        _resetButton = resetButton;
        _revertButton = revertButton;
        _applyButton = applyButton;

        rootBox.AddChild(_tabBar);
        rootBox.AddChild(_scrollContainer);
        rootBox.AddChild(footer);
        AddChild(rootBox);

        _controller.SectionsChanged += (_, _) =>
        {
            RebuildTabs();
            UpdateControlStates();
        };
        _controller.ActiveSectionChanged += (_, args) =>
        {
            DisplaySection(args.ActiveSection);
            UpdateControlStates();
        };
        _controller.DirtyStateChanged += (_, _) => UpdateControlStates();
        _controller.BusyStateChanged += (_, _) => UpdateControlStates();
        _controller.OperationFailed += (_, args) => OperationFailed?.Invoke(this, args);
    }

    /// <summary>当底部 Apply、Revert 或 Reset 操作因底层异常失败时触发（草稿保留可供重试）。</summary>
    public event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed;

    /// <summary>获取内部纯逻辑设置外壳协调器。</summary>
    public SettingsShellController Controller => _controller;

    /// <summary>获取外壳用于构建行控件的共享工厂。</summary>
    public SettingsRowFactory RowFactory => _rowFactory;

    /// <summary>向设置外壳注册新的设置分组并立即刷新页签。</summary>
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

    /// <summary>异步提交所有脏分组变更。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>实际提交的分组数量。</returns>
    public Task<int> ApplyAllAsync(CancellationToken cancellationToken = default) =>
        _controller.ApplyAllAsync(cancellationToken);

    /// <summary>异步回滚所有未保存草稿。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>表示回滚完成的异步任务。</returns>
    public Task RevertAllAsync(CancellationToken cancellationToken = default) =>
        _controller.RevertAllAsync(cancellationToken);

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
            Text = _options.ResetSectionButtonText,
            Disabled = true,
        };
        resetButton.Pressed += OnResetPressed;

        var spacer = new Control
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };

        var revertButton = new Button
        {
            Text = _options.RevertButtonText,
        };
        revertButton.Pressed += OnRevertPressed;

        var applyButton = new Button
        {
            Text = _options.ApplyButtonText,
            Disabled = true,
        };
        applyButton.Pressed += OnApplyPressed;

        footer.AddChild(resetButton);
        footer.AddChild(spacer);
        footer.AddChild(revertButton);
        footer.AddChild(applyButton);
        return (footer, resetButton, revertButton, applyButton);
    }

    private void RebuildTabs()
    {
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

    private void DisplaySection(IGameSettingsSection? activeSection)
    {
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
        var busy = _controller.IsBusy;
        _applyButton.Disabled = busy || !_controller.HasUnsavedChanges;
        _revertButton.Disabled = busy;
        _resetButton.Disabled = busy || _controller.ActiveSection is null;

        for (var i = 0; i < _tabBar.TabCount; i++)
        {
            _tabBar.SetTabDisabled(i, busy);
        }
    }

    private async void OnApplyPressed()
    {
        await _controller.TryApplyAllAsync().ConfigureAwait(true);
    }

    private async void OnRevertPressed()
    {
        await _controller.TryRevertAllAsync().ConfigureAwait(true);
    }

    private async void OnResetPressed()
    {
        await _controller.TryResetActiveSectionAsync().ConfigureAwait(true);
    }
}
