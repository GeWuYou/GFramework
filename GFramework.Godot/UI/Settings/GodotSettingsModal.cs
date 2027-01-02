// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Setting;
using GFramework.Godot.Audio;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     可组合、槽位驱动、100% 主题优先的 Godot 设置弹窗：
///     组合 <see cref="GodotModalShell" />、<see cref="SegmentedChoiceBar" />、<see cref="UiSafeScroll" />、
///     <see cref="InlineConfirmButtonController" />、<see cref="SettingsShellController" />、
///     <see cref="SettingsShellCloseCoordinator" /> 与 <see cref="SettingsShellOperationTracker" />，
///     支持多页签共享草稿、零高度抖动视口钳位、4 秒恢复默认二次确认与三态未保存确认守卫，无需手写数百行弹窗壳样板。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control hierarchy and wires Godot UI signals.")]
public sealed partial class GodotSettingsModal : Control, IUiActionTarget, IGodotUiInitialFocus, IGodotUiLifecycle
{
    private readonly SettingsShellController _controller = new();
    private readonly SettingsShellCloseCoordinator _closeCoordinator = new();
    private readonly SettingsShellOperationTracker _operations = new();
    private readonly Dictionary<string, UiSafeScroll> _sectionPages = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Action> _transientResetters = new(StringComparer.Ordinal);
    private readonly SettingsRowFactory _rowFactory;
    private readonly GodotSettingsModalSpec _spec;
    private readonly InlineConfirmButtonController _resetConfirm;
    private readonly SettingsShellTreeLifecycle _treeLifecycle;

    private GodotSettingsModalTexts _texts;
    private GodotModalShell? _shell;
    private Label? _titleLabel;
    private Button? _headerCloseButton;
    private PanelContainer? _statusBannerPanel;
    private Label? _statusBannerLabel;
    private string? _statusMessage;
    private StringName? _previousTabActionName;
    private StringName? _nextTabActionName;
    private SegmentedChoiceBar? _tabBar;
    private PanelContainer? _bodyPanel;
    private Button? _resetAllButton;
    private Button? _revertButton;
    private Button? _closeButton;
    private Button? _applyButton;
    private Task _pendingCloseObservedTask = Task.CompletedTask;
    private CancellationTokenSource? _unsavedDialogCts;
    private int _invokingCloseRequested;
    private bool _inSyncCancelDispatch;
    private bool _revertDraftOnClose = true;

    /// <summary>使用默认规格初始化可组合设置弹窗。</summary>
    public GodotSettingsModal()
        : this(spec: null, texts: null)
    {
    }

    /// <summary>使用指定主题规格与动态文案解析器初始化可组合设置弹窗。</summary>
    /// <param name="spec">主题变体、尺寸档位、音效与插槽配置。</param>
    /// <param name="texts">动态本地化文案解析器。</param>
    public GodotSettingsModal(GodotSettingsModalSpec? spec, GodotSettingsModalTexts? texts = null)
    {
        _spec = spec ?? new GodotSettingsModalSpec();
        _texts = texts ?? new GodotSettingsModalTexts();
        _rowFactory = new SettingsRowFactory(_spec.RowFactoryOptions);
        _resetConfirm = new InlineConfirmButtonController(_spec.ResetConfirmWindowSeconds);
        _treeLifecycle = new SettingsShellTreeLifecycle(
            BuildVisualTree,
            WireSignalsAndEvents,
            UnwireSignalsAndEvents,
            SyncVisualState,
            PermanentCleanup);
    }

    /// <summary>当弹窗打开流程完成时触发。</summary>
    public event EventHandler? Opened;

    /// <summary>当弹窗关闭流程完成时触发。</summary>
    public event EventHandler? Closed;

    /// <summary>当完成未保存检查并请求宿主关闭当前设置弹窗时触发。</summary>
    public event EventHandler? CloseRequested;

    /// <summary>当提交、回滚或恢复默认发生可恢复异常时触发。</summary>
    public event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed;

    /// <summary>获取或设置自定义未保存关闭确认回调（未设置且 <see cref="GodotSettingsModalTexts.UnsavedConfirmArgs" /> 非空时自动弹出 <see cref="GodotConfirmDialog" />）。</summary>
    public Func<Task<SettingsCloseDecision>>? ConfirmUnsavedChangesAsync
    {
        get;
        set;
    }

    /// <summary>获取或设置自定义全量恢复默认异步回调；为空时默认调用 <see cref="SettingsShellController.ResetAllSectionsAsync" />。</summary>
    public Func<CancellationToken, Task>? ResetAllOverrideAsync
    {
        get;
        set;
    }

    /// <summary>获取或设置可选的路由关闭委托（用于直接绑定 <c>UiViewContext.CloseAsync</c>）。</summary>
    public Func<CancellationToken, Task<UiOperationResult>>? CloseRouteAsync
    {
        get;
        set;
    }

    /// <summary>获取内部设置外壳事务控制器。</summary>
    public SettingsShellController Controller => _controller;

    /// <summary>获取共享设置行工厂。</summary>
    public SettingsRowFactory RowFactory => _rowFactory;

    /// <summary>获取底层模态壳（在 <see cref="_Ready" /> 后可用）。</summary>
    public GodotModalShell? Shell => _shell;

    /// <summary>获取居中弹窗卡片面板（在 <see cref="_Ready" /> 后可用）。</summary>
    public PanelContainer? Card => _shell?.Card;

    /// <summary>获取顶部分段切换栏（在 <see cref="_Ready" /> 后可用）。</summary>
    public SegmentedChoiceBar? TabBar => _tabBar;

    /// <summary>获取保存/应用按钮（在 <see cref="_Ready" /> 后可用）。</summary>
    public Button? ApplyButton => _applyButton;

    /// <summary>获取关闭按钮（在 <see cref="_Ready" /> 后可用）。</summary>
    public Button? CloseButton => _closeButton;

    /// <summary>获取顶部标题栏快捷关闭按钮（在启用 <see cref="GodotSettingsModalSpec.ShowHeaderCloseButton" /> 且 <see cref="_Ready" /> 后可用）。</summary>
    public Button? HeaderCloseButton => _headerCloseButton;

    /// <summary>获取状态提示横幅面板（在启用 <see cref="GodotSettingsModalSpec.ShowStatusBanner" /> 且 <see cref="_Ready" /> 后可用）。</summary>
    public PanelContainer? StatusBannerPanel => _statusBannerPanel;

    /// <summary>获取状态提示横幅文案标签（在启用 <see cref="GodotSettingsModalSpec.ShowStatusBanner" /> 且 <see cref="_Ready" /> 后可用）。</summary>
    public Label? StatusBannerLabel => _statusBannerLabel;

    /// <summary>获取当前显式设置的状态提示横幅文案；为空时表示未设置或回退至默认状态文案。</summary>
    public string? StatusMessage => _statusMessage;

    /// <summary>获取恢复默认按钮（在 <see cref="_Ready" /> 后且启用时可用）。</summary>
    public Button? ResetAllButton => _resetAllButton;

    /// <summary>获取当前弹窗是否可见。</summary>
    public bool IsOpen => Visible;

    /// <summary>获取是否存在未保存草稿变更。</summary>
    public bool HasUnsavedChanges => _controller.HasUnsavedChanges;

    /// <summary>获取已注册分类页签数量。</summary>
    public int TabCount => _controller.Sections.Count;

    /// <summary>获取当前选中页签索引。</summary>
    public int ActiveTabIndex => _controller.ActiveIndex;

    /// <summary>获取当前在途异步设置操作的排空等待任务。</summary>
    public Task PendingOperationTask => _operations.PendingOperationTask;

    /// <summary>更新动态文案解析器并在节点树已构建时立即刷新可见文案。</summary>
    /// <param name="texts">最新文案解析器。</param>
    public void SetTexts(GodotSettingsModalTexts texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        _texts = texts;
        RefreshLocalizedTexts();
    }

    /// <summary>控制下一次 <see cref="CloseAsync" /> 是否自动回滚未保存草稿。</summary>
    /// <param name="revertDraft">为 <see langword="true" /> 时回滚未保存草稿。</param>
    public void SetNextCloseRevertDraft(bool revertDraft) => _revertDraftOnClose = revertDraft;

    /// <summary>更新状态提示横幅文案；传入空或空白字符串时自动隐藏横幅（或回退至默认状态文案）。</summary>
    /// <param name="message">要展示的状态提示文本，传入 <see langword="null" /> 或空白以清除。</param>
    public void SetStatusMessage(string? message)
    {
        _statusMessage = string.IsNullOrWhiteSpace(message) ? null : message;
        RefreshStatusBanner();
    }

    /// <summary>清空显式设置的状态提示横幅文案。</summary>
    public void ClearStatusMessage() => SetStatusMessage(message: null);

    /// <summary>为设置弹窗绑定跨分组共享的 <see cref="SettingsDraftController{TDraft}" />。</summary>
    /// <typeparam name="TDraft">草稿快照类型。</typeparam>
    /// <param name="draft">共享草稿控制器。</param>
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

    /// <summary>注册绑定到共享草稿的设置分组。</summary>
    /// <typeparam name="TDraft">草稿快照类型。</typeparam>
    /// <param name="section">强类型草稿设置分组。</param>
    public void RegisterDraftSection<TDraft>(IGameSettingsSection<TDraft> section)
    {
        _controller.RegisterDraftSection(section);
        _transientResetters[section.SectionId] = section.ResetTransientState;
    }

    /// <summary>注册独立设置分组。</summary>
    /// <param name="section">设置分组。</param>
    public void RegisterSection(IGameSettingsSection section) => _controller.RegisterSection(section);

    /// <summary>按分组标识移除设置分组并释放其缓存页面。</summary>
    /// <param name="sectionId">目标分组标识。</param>
    /// <returns>成功移除返回 <see langword="true" />。</returns>
    public bool UnregisterSection(string sectionId)
    {
        if (!_controller.UnregisterSection(sectionId))
        {
            return false;
        }

        _transientResetters.Remove(sectionId);
        if (_sectionPages.Remove(sectionId, out var page) && GodotObject.IsInstanceValid(page))
        {
            page.QueueFree();
        }

        return true;
    }

    /// <summary>切换到指定索引的分类页签；离开旧分组时先触发取消输入并清理其瞬态交互状态。</summary>
    /// <param name="index">目标页签索引。</param>
    public void SelectTab(int index)
    {
        _resetConfirm.Reset();
        var previousSection = _controller.ActiveSection;
        if (!_controller.IsBusy &&
            index >= 0 &&
            index < _controller.Sections.Count &&
            index != _controller.ActiveIndex)
        {
            _ = previousSection?.HandleCancelInput();
            InvokeSectionTransientReset(_transientResetters, previousSection?.SectionId);
        }

        _ = _controller.SelectSection(index);
    }

    /// <summary>刷新全部分组数据源与界面状态。</summary>
    public void RefreshAll() => _controller.RefreshAll();

    /// <summary>刷新弹窗标题、页签、分组内容与页脚按钮的本地化文案。</summary>
    public void RefreshLocalizedTexts()
    {
        if (!_treeLifecycle.IsTreeBuilt)
        {
            return;
        }

        _controller.RefreshLocalizedTexts();
        RefreshChromeTexts();
    }

    /// <summary>请求关闭设置弹窗（含未保存确认与去重保护，允许关闭时清理全部分组瞬态状态）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>允许关闭并已触发关闭回调时返回 <see langword="true" />。</returns>
    public Task<bool> RequestCloseAsync(CancellationToken cancellationToken = default) =>
        _closeCoordinator.RequestCloseAsync(
            _controller,
            _spec.RevertUnsavedChangesOnCancel,
            ResolveConfirmDelegate(),
            () =>
            {
                InvokeAllSectionTransientResets(_transientResetters);
                RaiseCloseRequested();
            },
            cancellationToken,
            TrackCloseSettingsWorkAsync);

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
    public override void _Process(double delta) => _ = _resetConfirm.Step((float)delta);

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!_spec.EnableShoulderTabSwitch || @event is null)
        {
            return;
        }

        var direction = ResolveShoulderInputDirection(@event);
        if (direction == 0)
        {
            return;
        }

        var hasOpenPopup = HasActiveOptionPopupOrRebindListening(out var isRebindListening);
        var isRegisteredInStack = _spec.StackCoordinator is not null && !string.IsNullOrWhiteSpace(_spec.ModalId);
        var isTopModalInStack = IsTopModalOrUnstacked(
            isRegisteredInStack,
            _spec.StackCoordinator?.TopModalId,
            _spec.ModalId);
        if (!ShouldAllowShoulderTabSwitch(
                _spec.EnableShoulderTabSwitch,
                IsVisibleInTree(),
                _controller.IsBusy,
                hasUnsavedDialogOpen: _unsavedDialogCts is not null || _closeCoordinator.IsCloseConfirmationPending,
                hasOpenPopup,
                isRebindListening,
                _controller.Sections.Count,
                direction,
                isTopModalInStack))
        {
            return;
        }

        var nextIndex = ComputeNextShoulderTabIndex(_controller.ActiveIndex, _controller.Sections.Count, direction);
        if (nextIndex >= 0 && nextIndex != _controller.ActiveIndex)
        {
            SelectTab(nextIndex);
            GetViewport()?.SetInputAsHandled();
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        CancelUnsavedDialog();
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
    public Control? GetInitialFocusControl()
    {
        if (_tabBar is { ChoiceCount: > 0 })
        {
            var idx = Math.Clamp(_controller.ActiveIndex, 0, _tabBar.ChoiceCount - 1);
            var tabButton = _tabBar.Buttons[idx];
            if (GodotFocusHelper.CanReceiveFocus(tabButton))
            {
                return tabButton;
            }
        }

        return _closeButton is not null && GodotFocusHelper.CanReceiveFocus(_closeButton) ? _closeButton : null;
    }

    /// <inheritdoc />
    public Task OpenAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _operations.BeginSession();
        _revertDraftOnClose = true;
        _resetConfirm.Reset();
        EnsureSectionPagesBuiltIfEager();
        RefreshAll();
        if (_controller.Sections.Count > 0)
        {
            _ = _controller.SelectSection(0);
            DisplaySection(_controller.ActiveSection);
        }

        RefreshLocalizedTexts();
        UpdateControlStates();
        _shell?.OnOpen();
        ClampLayoutToViewport();
        Opened?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task CloseAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _ = _controller.ActiveSection?.HandleCancelInput();
        InvokeAllSectionTransientResets(_transientResetters);
        _resetConfirm.Reset();
        CancelUnsavedDialog();
        CancelPendingCloseAndResetObservedTask();
        _shell?.OnClose();

        var shouldRevert = _revertDraftOnClose;
        _revertDraftOnClose = true;

        if (Volatile.Read(ref _invokingCloseRequested) != 0)
        {
            _operations.CancelSession();
        }
        else
        {
            await _operations.CancelAndDrainAsync(cancellationToken).ConfigureAwait(true);
            if (shouldRevert && _controller.HasUnsavedChanges)
            {
                _ = await _controller.TryRevertAllAsync(cancellationToken).ConfigureAwait(true);
            }
        }

        Closed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken = default)
    {
        if (action != UiInputAction.Cancel)
        {
            return Task.FromResult(false);
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (_unsavedDialogCts is not null)
        {
            CancelUnsavedDialog();
            InvokeAllSectionTransientResets(_transientResetters);
            return Task.FromResult(true);
        }

        _inSyncCancelDispatch = true;
        try
        {
            return _closeCoordinator.HandleCancelActionAsync(
                _controller,
                _spec.RevertUnsavedChangesOnCancel,
                ResolveConfirmDelegate(),
                () =>
                {
                    InvokeAllSectionTransientResets(_transientResetters);
                    PlayCue(_spec.BackCueId);
                    RaiseCloseRequested();
                },
                ScheduleDetachedClose,
                TrackCloseSettingsWorkAsync);
        }
        finally
        {
            _inSyncCancelDispatch = false;
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _transientResetters.Clear();
            _treeLifecycle.OnPermanentDestroy();
        }

        base.Dispose(disposing);
    }

    /// <summary>触发指定分组标识对应的瞬态状态清理回调（纯托管可测试辅助）。</summary>
    /// <param name="resetters">按分组标识索引的瞬态清理回调字典。</param>
    /// <param name="sectionId">离开的分组标识。</param>
    internal static void InvokeSectionTransientReset(
        IReadOnlyDictionary<string, Action> resetters,
        string? sectionId)
    {
        ArgumentNullException.ThrowIfNull(resetters);
        if (!string.IsNullOrWhiteSpace(sectionId) && resetters.TryGetValue(sectionId, out var reset))
        {
            reset();
        }
    }

    /// <summary>触发全部已注册分组的瞬态状态清理回调（纯托管可测试辅助）。</summary>
    /// <param name="resetters">按分组标识索引的瞬态清理回调字典。</param>
    internal static void InvokeAllSectionTransientResets(IReadOnlyDictionary<string, Action> resetters)
    {
        ArgumentNullException.ThrowIfNull(resetters);
        foreach (var reset in resetters.Values)
        {
            reset();
        }
    }

    /// <summary>
    ///     判定当前状态下是否允许响应肩键/翻页动作切换设置页签（纯托管可测试辅助）：
    ///     当被上层共享模态栈弹窗遮挡、未保存确认进行中、存在打开中的 <see cref="OptionButton" /> / <see cref="PopupMenu" /> 弹出菜单
    ///     或正在监听改键输入时强制阻止切换，避免误切页签。
    /// </summary>
    /// <param name="enableShoulderTabSwitch">规格是否启用了肩键切换。</param>
    /// <param name="isVisibleInTree">设置弹窗当前是否可见在树。</param>
    /// <param name="isBusy">控制器当前是否处于异步提交/回滚忙碌态。</param>
    /// <param name="hasUnsavedDialogOpen">当前是否弹出着未保存更改确认弹窗（含自定义异步确认回调）。</param>
    /// <param name="hasOpenOptionPopup">当前活动页签内是否存在展开中的下拉框弹出菜单。</param>
    /// <param name="isRebindListening">当前是否存在处于按键监听态的 <see cref="GodotRebindRow" />。</param>
    /// <param name="tabCount">当前注册的分类页签总数。</param>
    /// <param name="direction">切换方向（负数表示上一页签，正数表示下一页签，0 表示无切换输入）。</param>
    /// <param name="isTopModalInStack">若已注册到共享 <see cref="UiModalStackCoordinator" />，本弹窗是否位于栈顶（默认 <see langword="true" />）。</param>
    /// <returns>允许执行页签切换时返回 <see langword="true" />。</returns>
    internal static bool ShouldAllowShoulderTabSwitch(
        bool enableShoulderTabSwitch,
        bool isVisibleInTree,
        bool isBusy,
        bool hasUnsavedDialogOpen,
        bool hasOpenOptionPopup,
        bool isRebindListening,
        int tabCount,
        int direction,
        bool isTopModalInStack = true) =>
        enableShoulderTabSwitch &&
        isVisibleInTree &&
        isTopModalInStack &&
        !isBusy &&
        !hasUnsavedDialogOpen &&
        !hasOpenOptionPopup &&
        !isRebindListening &&
        tabCount > 1 &&
        direction != 0;

    /// <summary>判定当前设置弹窗未接入共享模态栈或正处于栈顶（纯托管可测试辅助）。</summary>
    /// <param name="isRegisteredInStack">是否配置了共享模态栈与非空 <c>ModalId</c>。</param>
    /// <param name="topModalId">共享模态栈当前栈顶标识。</param>
    /// <param name="modalId">本设置弹窗的模态标识。</param>
    /// <returns>未入栈或当前位于栈顶时返回 <see langword="true" />。</returns>
    internal static bool IsTopModalOrUnstacked(
        bool isRegisteredInStack,
        string? topModalId,
        string? modalId) =>
        !isRegisteredInStack || string.Equals(topModalId, modalId, StringComparison.Ordinal);

    /// <summary>根据当前页签索引、总数与切换方向计算循环回绕后的目标页签索引（纯托管可测试辅助）。</summary>
    /// <param name="currentIndex">当前页签索引。</param>
    /// <param name="tabCount">页签总数。</param>
    /// <param name="direction">切换方向（正数向右，负数向左）。</param>
    /// <returns>目标页签索引；无页签或方向为 0 时返回 <c>-1</c>。</returns>
    internal static int ComputeNextShoulderTabIndex(int currentIndex, int tabCount, int direction)
    {
        if (tabCount <= 0 || direction == 0)
        {
            return -1;
        }

        var normalized = Math.Clamp(currentIndex, 0, tabCount - 1);
        var step = direction > 0 ? 1 : -1;
        return (normalized + step + tabCount) % tabCount;
    }

    /// <summary>根据手柄肩键或自定义翻页动作触发标记解析切换方向（纯托管可测试辅助）。</summary>
    /// <param name="isPreviousTriggered">是否触发上一页签输入。</param>
    /// <param name="isNextTriggered">是否触发下一页签输入。</param>
    /// <returns><c>-1</c> 表示上一页签，<c>+1</c> 表示下一页签，<c>0</c> 表示无切换或冲突。</returns>
    internal static int ResolveShoulderTabDirection(bool isPreviousTriggered, bool isNextTriggered) =>
        (isPreviousTriggered, isNextTriggered) switch
        {
            (true, false) => -1,
            (false, true) => 1,
            _ => 0,
        };
}
