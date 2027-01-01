// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Game.Abstractions.UI;
using GFramework.Game.Setting;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     可复用的标签页式 Godot 设置弹窗外壳容器：
///     实现 <see cref="IUiActionTarget" />、<see cref="IGodotUiInitialFocus" /> 与 <see cref="IGodotUiLifecycle" />，
///     通过 <see cref="IGameSettingsSection" /> 或跨分组共享草稿 <see cref="IGameSettingsSection{TDraft}" />
///     插件化承载音频、画面、键位、无障碍与语言分组，并在 <see cref="_Ready" /> 中延迟构建节点树、
///     在 <see cref="_ExitTree" /> 中完整反订阅信号与取消在途操作，杜绝构造函数建节点与 <c>async void</c> 信号处理。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Allocates live Godot Control nodes and wires Godot UI signals.")]
public partial class GodotSettingsShell : PanelContainer, IUiActionTarget, IGodotUiInitialFocus, IGodotUiLifecycle
{
    private readonly SettingsShellController _controller = new();
    private readonly SettingsShellCloseCoordinator _closeCoordinator = new();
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
    private Button? _closeButton;
    private readonly SettingsShellOperationTracker _operations = new();
    private Task _pendingCloseObservedTask = Task.CompletedTask;
    private int _invokingCloseRequested;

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
        ConfirmUnsavedChangesAsync = _options.ConfirmUnsavedChangesAsync;
        _rowFactory = new SettingsRowFactory(_options.RowFactoryOptions);
        _treeLifecycle = new SettingsShellTreeLifecycle(
            BuildVisualTree,
            WireSignalsAndEvents,
            UnwireSignalsAndEvents,
            SyncVisualState,
            () =>
            {
                _operations.Dispose();
                _controller.Dispose();
            });
    }

    /// <summary>当底部 Apply、Revert 或 Reset 操作因底层异常失败时触发（草稿保留可供重试）。</summary>
    public event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed;

    /// <summary>当设置外壳已完成未保存检查并请求宿主关闭当前设置界面时触发。</summary>
    public event EventHandler? CloseRequested;

    /// <summary>
    ///     获取或设置存在未保存修改并请求关闭时触发的可选三态确认委托；
    ///     默认初始化自 <see cref="GodotSettingsShellOptions.ConfirmUnsavedChangesAsync" />。
    /// </summary>
    public Func<Task<SettingsCloseDecision>>? ConfirmUnsavedChangesAsync
    {
        get;
        set;
    }

    /// <summary>获取内部纯逻辑设置外壳协调器。</summary>
    public SettingsShellController Controller => _controller;

    /// <summary>获取外壳用于构建行控件的共享工厂。</summary>
    public SettingsRowFactory RowFactory => _rowFactory;

    /// <summary>获取最近一次由按钮、取消回滚或关闭确认提交发起的受观察异步操作任务（供宿主安全退出前等待）。</summary>
    public Task PendingOperationTask => _operations.PendingOperationTask;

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
        else if (what == NotificationResized && _options.ClampToViewport && _treeLifecycle.IsTreeBuilt)
        {
            ClampToViewportIfEnabled();
        }

        base._Notification(what);
    }

    /// <inheritdoc />
    public Control? GetInitialFocusControl()
    {
        if (_controller.ActiveSection is { } active &&
            _sectionViews.TryGetValue(active.SectionId, out var activeView) &&
            GodotObject.IsInstanceValid(activeView))
        {
            var focusables = GodotFocusHelper.CollectFocusableControls(activeView);
            if (focusables.Count > 0)
            {
                return focusables[0];
            }
        }

        if (_tabBar is not null && GodotFocusHelper.CanReceiveFocus(_tabBar))
        {
            return _tabBar;
        }

        if (_applyButton is not null && GodotFocusHelper.CanReceiveFocus(_applyButton))
        {
            return _applyButton;
        }

        if (_revertButton is not null && GodotFocusHelper.CanReceiveFocus(_revertButton))
        {
            return _revertButton;
        }

        return _closeButton is not null && GodotFocusHelper.CanReceiveFocus(_closeButton) ? _closeButton : null;
    }

    /// <inheritdoc />
    public Task OpenAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _operations.BeginSession();
        ExecuteOpenRefreshCore(RefreshLocalizedTexts, RefreshAll);
        ClampToViewportIfEnabled();
        return Task.CompletedTask;
    }

    /// <summary>
    ///     按“先刷新本地化文案与动态选项表，再同步源数据并捕获基线”的顺序执行打开刷新（纯托管可测试辅助），
    ///     避免依赖本地化刷新的选项控件在同步阶段尚未填充选项而丢失已持久化选中项。
    /// </summary>
    /// <param name="refreshLocalizedTexts">刷新本地化文案与选项表的委托。</param>
    /// <param name="refreshAll">同步持久化设置源并建立干净基线的委托。</param>
    internal static void ExecuteOpenRefreshCore(Action refreshLocalizedTexts, Action refreshAll)
    {
        ArgumentNullException.ThrowIfNull(refreshLocalizedTexts);
        ArgumentNullException.ThrowIfNull(refreshAll);
        refreshLocalizedTexts();
        refreshAll();
    }

    /// <inheritdoc />
    public async Task CloseAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CancelPendingCloseAndResetObservedTask();
        if (Volatile.Read(ref _invokingCloseRequested) != 0)
        {
            _operations.CancelSession();
            return;
        }

        await _operations.CancelAndDrainAsync(cancellationToken).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken = default)
    {
        if (action != UiInputAction.Cancel)
        {
            return Task.FromResult(false);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return _closeCoordinator.HandleCancelActionAsync(
            _controller,
            _options.RevertUnsavedChangesOnCancel,
            ConfirmUnsavedChangesAsync,
            RaiseCloseRequested,
            ScheduleDetachedClose,
            TrackCloseSettingsWorkAsync);
    }

    /// <summary>
    ///     异步请求关闭设置外壳：按“活动分组/忙碌拦截 -> 去重共享的未保存确认回调或回滚策略 -> 触发 <see cref="CloseRequested" />”执行。
    ///     并发重复调用自动复用同一个在途确认任务，避免重叠弹窗或冲突提交。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>允许关闭并已触发 <see cref="CloseRequested" /> 时返回 <see langword="true" />；被取消或拦截保持打开返回 <see langword="false" />。</returns>
    public Task<bool> RequestCloseAsync(CancellationToken cancellationToken = default) =>
        _closeCoordinator.RequestCloseAsync(
            _controller,
            _options.RevertUnsavedChangesOnCancel,
            ConfirmUnsavedChangesAsync,
            RaiseCloseRequested,
            cancellationToken,
            TrackCloseSettingsWorkAsync);

    /// <summary>
    ///     执行取消/关闭决策状态机（纯托管可测试辅助）：
    ///     返回值遵循 <see cref="IUiActionTarget.HandleActionAsync" /> 语义——返回 <see langword="true" /> 表示动作已被外壳内部消费（应保持弹窗打开），
    ///     返回 <see langword="false" /> 表示可以安全关闭并触发 <paramref name="onCloseRequested" />。
    /// </summary>
    /// <param name="controller">内部设置外壳控制器。</param>
    /// <param name="revertUnsavedChangesOnCancel">无确认回调时，存在未保存变更是否先回滚草稿。</param>
    /// <param name="confirmUnsavedChangesAsync">可选三态未保存确认回调。</param>
    /// <param name="onCloseRequested">允许关闭时触发的通知回调。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <param name="skipCancelInputCheck">为 <see langword="true" /> 时跳过再次派发 <c>controller.HandleCancelInput()</c>（避免单次 Cancel 被重复消费）。</param>
    /// <param name="shouldCommitDecision">可选异步确认完成后的继续提交门控（视图已关闭/取消时返回 <see langword="false" /> 忽略过时决策）。</param>
    /// <param name="trackSettingsWork">可选用于追踪保存/回滚设置的包装器，确保宿主关闭前等待设置写入或回滚完成而不阻塞在确认弹窗上。</param>
    /// <returns>保持弹窗打开（已消费 Cancel）返回 <see langword="true" />；可关闭弹窗返回 <see langword="false" />。</returns>
    internal static async Task<bool> EvaluateCancelActionCoreAsync(
        SettingsShellController controller,
        bool revertUnsavedChangesOnCancel,
        Func<Task<SettingsCloseDecision>>? confirmUnsavedChangesAsync,
        Action? onCloseRequested,
        CancellationToken cancellationToken,
        bool skipCancelInputCheck = false,
        Func<bool>? shouldCommitDecision = null,
        Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>? trackSettingsWork = null)
    {
        ArgumentNullException.ThrowIfNull(controller);
        if (!skipCancelInputCheck && controller.HandleCancelInput())
        {
            return true;
        }

        if (!controller.HasUnsavedChanges)
        {
            if (shouldCommitDecision is null || shouldCommitDecision())
            {
                onCloseRequested?.Invoke();
            }

            return false;
        }

        if (confirmUnsavedChangesAsync is not null)
        {
            return await HandleConfirmCloseDecisionAsync(
                controller,
                confirmUnsavedChangesAsync,
                onCloseRequested,
                shouldCommitDecision,
                trackSettingsWork,
                cancellationToken).ConfigureAwait(true);
        }

        if (revertUnsavedChangesOnCancel)
        {
            _ = await ExecuteTrackedSettingsWorkAsync(
                trackSettingsWork,
                controller.TryRevertAllAsync,
                cancellationToken).ConfigureAwait(true);
            return true;
        }

        if (cancellationToken.IsCancellationRequested || (shouldCommitDecision is not null && !shouldCommitDecision()))
        {
            return true;
        }

        onCloseRequested?.Invoke();
        return false;
    }

    private static async Task<bool> HandleConfirmCloseDecisionAsync(
        SettingsShellController controller,
        Func<Task<SettingsCloseDecision>> confirmUnsavedChangesAsync,
        Action? onCloseRequested,
        Func<bool>? shouldCommitDecision,
        Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>? trackSettingsWork,
        CancellationToken cancellationToken)
    {
        var confirmTask = confirmUnsavedChangesAsync();
        SettingsCloseDecision decision;
        try
        {
            decision = await confirmTask.WaitAsync(cancellationToken).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            ObserveAbandonedTask(confirmTask);
            throw;
        }

        if (cancellationToken.IsCancellationRequested || (shouldCommitDecision is not null && !shouldCommitDecision()))
        {
            return true;
        }

        Func<CancellationToken, Task<bool>>? settingsWork = decision switch
        {
            SettingsCloseDecision.SaveAndClose => controller.TryApplyAllAsync,
            SettingsCloseDecision.DiscardAndClose => controller.TryRevertAllAsync,
            _ => null,
        };
        if (settingsWork is null)
        {
            return true;
        }

        if (!await ExecuteTrackedSettingsWorkAsync(trackSettingsWork, settingsWork, cancellationToken).ConfigureAwait(true))
        {
            return true;
        }

        if (cancellationToken.IsCancellationRequested || (shouldCommitDecision is not null && !shouldCommitDecision()))
        {
            return true;
        }

        onCloseRequested?.Invoke();
        return false;
    }

    private static Task<bool> ExecuteTrackedSettingsWorkAsync(
        Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>? trackSettingsWork,
        Func<CancellationToken, Task<bool>> work,
        CancellationToken cancellationToken) =>
        trackSettingsWork is not null
            ? trackSettingsWork(work, cancellationToken)
            : work(cancellationToken);

    private static void ObserveAbandonedTask(Task task)
    {
        if (task.IsCompleted)
        {
            if (task.IsFaulted)
            {
                _ = task.Exception;
            }

            return;
        }

        _ = task.ContinueWith(
            static completed => _ = completed.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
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
        }
        finally
        {
            Interlocked.Decrement(ref _invokingCloseRequested);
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

    /// <summary>
    ///     纯托管设置外壳关闭确认协调器：
    ///     1) 将 <see cref="IUiActionTarget.HandleActionAsync" /> 中的未保存确认调度至 UI 队列之外执行且不重复派发 <c>HandleCancelInput()</c>；
    ///     2) 去重并发的 <see cref="RequestCloseAsync" /> 调用，共享唯一在途确认任务直至决策完成；
    ///     3) 支持宿主在退出/关闭视图时立即取消并作废在途确认决策，杜绝关闭死锁或过时回调误提交。
    /// </summary>
    internal sealed class SettingsShellCloseCoordinator
    {
        private Task<bool>? _pendingCloseTask;
        private CancellationTokenSource? _pendingCloseCts;
        private long _generation;

        /// <summary>获取当前是否正有未保存关闭确认任务在途。</summary>
        public bool IsCloseConfirmationPending => _pendingCloseTask is { IsCompleted: false };

        /// <summary>
        ///     立即取消并作废当前在途关闭确认（用于视图退树或宿主主动调用 <see cref="IUiService.CloseAsync" /> 时），
        ///     确保视图退出不阻塞在确认弹窗上且后续过时决策被安全丢弃。
        /// </summary>
        public void CancelPendingClose()
        {
            Interlocked.Increment(ref _generation);
            var cts = Interlocked.Exchange(ref _pendingCloseCts, value: null);
            _pendingCloseTask = null;
            if (cts is not null)
            {
                try
                {
                    cts.Cancel();
                }
                finally
                {
                    cts.Dispose();
                }
            }
        }

        /// <summary>
        ///     处理来自 <see cref="IUiActionTarget.HandleActionAsync" /> 的取消动作：
        ///     干净状态或允许直接关闭时立即触发 <paramref name="onCloseRequested" /> 并返回 <see langword="false" />；
        ///     需要未保存确认或回滚时立即消费本次 Cancel（返回 <see langword="true" />），并将去重后的关闭流程通过
        ///     <paramref name="scheduleDetachedClose" /> 调度至 UI 动作队列外部执行，不再二次调用 <c>HandleCancelInput()</c>。
        /// </summary>
        public Task<bool> HandleCancelActionAsync(
            SettingsShellController controller,
            bool revertUnsavedChangesOnCancel,
            Func<Task<SettingsCloseDecision>>? confirmUnsavedChangesAsync,
            Action? onCloseRequested,
            Action<Func<CancellationToken, Task<bool>>> scheduleDetachedClose,
            Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>? trackSettingsWork = null)
        {
            ArgumentNullException.ThrowIfNull(controller);
            ArgumentNullException.ThrowIfNull(scheduleDetachedClose);

            if (IsCloseConfirmationPending || controller.HandleCancelInput())
            {
                return Task.FromResult(true);
            }

            if (!controller.HasUnsavedChanges)
            {
                onCloseRequested?.Invoke();
                return Task.FromResult(false);
            }

            if (confirmUnsavedChangesAsync is not null || revertUnsavedChangesOnCancel)
            {
                scheduleDetachedClose(ct => RequestCloseCoreAsync(
                    controller,
                    revertUnsavedChangesOnCancel,
                    confirmUnsavedChangesAsync,
                    onCloseRequested,
                    skipCancelInputCheck: true,
                    trackSettingsWork,
                    ct));
                return Task.FromResult(true);
            }

            onCloseRequested?.Invoke();
            return Task.FromResult(false);
        }

        /// <summary>发起或复用当前唯一的在途关闭请求任务。</summary>
        public Task<bool> RequestCloseAsync(
            SettingsShellController controller,
            bool revertUnsavedChangesOnCancel,
            Func<Task<SettingsCloseDecision>>? confirmUnsavedChangesAsync,
            Action? onCloseRequested,
            CancellationToken cancellationToken,
            Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>? trackSettingsWork = null) =>
            RequestCloseCoreAsync(
                controller,
                revertUnsavedChangesOnCancel,
                confirmUnsavedChangesAsync,
                onCloseRequested,
                skipCancelInputCheck: false,
                trackSettingsWork,
                cancellationToken);

        private Task<bool> RequestCloseCoreAsync(
            SettingsShellController controller,
            bool revertUnsavedChangesOnCancel,
            Func<Task<SettingsCloseDecision>>? confirmUnsavedChangesAsync,
            Action? onCloseRequested,
            bool skipCancelInputCheck,
            Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>? trackSettingsWork,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(controller);
            if (_pendingCloseTask is { IsCompleted: false } existing)
            {
                return existing;
            }

            var generation = Interlocked.Increment(ref _generation);
            var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var previousCts = Interlocked.Exchange(ref _pendingCloseCts, linkedCts);
            previousCts?.Dispose();

            var task = RunSingleCloseRequestAsync(
                controller,
                revertUnsavedChangesOnCancel,
                confirmUnsavedChangesAsync,
                onCloseRequested,
                skipCancelInputCheck,
                generation,
                linkedCts,
                trackSettingsWork);
            _pendingCloseTask = task;
            return task;
        }

        private async Task<bool> RunSingleCloseRequestAsync(
            SettingsShellController controller,
            bool revertUnsavedChangesOnCancel,
            Func<Task<SettingsCloseDecision>>? confirmUnsavedChangesAsync,
            Action? onCloseRequested,
            bool skipCancelInputCheck,
            long generation,
            CancellationTokenSource linkedCts,
            Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>? trackSettingsWork)
        {
            try
            {
                var consumed = await EvaluateCancelActionCoreAsync(
                    controller,
                    revertUnsavedChangesOnCancel,
                    confirmUnsavedChangesAsync,
                    onCloseRequested,
                    linkedCts.Token,
                    skipCancelInputCheck,
                    shouldCommitDecision: () => Volatile.Read(ref _generation) == generation,
                    trackSettingsWork: trackSettingsWork).ConfigureAwait(true);
                return !consumed && Volatile.Read(ref _generation) == generation;
            }
            catch (OperationCanceledException) when (Volatile.Read(ref _generation) != generation)
            {
                return false;
            }
            finally
            {
                if (Volatile.Read(ref _generation) == generation)
                {
                    _pendingCloseTask = null;
                }

                if (ReferenceEquals(Interlocked.CompareExchange(ref _pendingCloseCts, value: null, comparand: linkedCts), linkedCts))
                {
                    linkedCts.Dispose();
                }
            }
        }
    }

    /// <summary>
    ///     纯托管设置操作会话追踪器：为按钮提交/回滚/重置及未保存关闭确认后的保存/回滚提供独立的会话取消令牌与等待句柄；
    ///     关闭视图前先取消在途操作令牌并等待其安全退出，保留实例重新打开时自动分配全新未取消令牌，杜绝退出死锁或控制项释放后继续回调。
    /// </summary>
    internal sealed class SettingsShellOperationTracker : IDisposable
    {
        private CancellationTokenSource? _sessionCts;
        private Task _pendingOperationTask = Task.CompletedTask;
        private int _closingDepth;

        /// <summary>获取最近一次在途设置操作的排空等待任务（不会因内部取消或异常抛出破坏关闭流程）。</summary>
        public Task PendingOperationTask => _pendingOperationTask;

        /// <summary>获取当前是否有受追踪的设置操作尚未完成。</summary>
        public bool IsOperationPending => !_pendingOperationTask.IsCompleted;

        /// <summary>获取当前是否正处于关闭排空流程中。</summary>
        public bool IsClosing => Volatile.Read(ref _closingDepth) > 0;

        /// <summary>开始或恢复活跃操作会话；若先前会话令牌已被取消，则替换为全新的未取消令牌源。</summary>
        public void BeginSession()
        {
            if (_sessionCts is not null && !_sessionCts.IsCancellationRequested)
            {
                return;
            }

            var previous = Interlocked.Exchange(ref _sessionCts, new CancellationTokenSource());
            previous?.Dispose();
        }

        /// <summary>追踪一项异步设置工作（将当前会话令牌与外部令牌链接），并更新 <see cref="PendingOperationTask" />。</summary>
        public Task<TResult> TrackAsync<TResult>(
            Func<CancellationToken, Task<TResult>> work,
            CancellationToken externalToken = default)
        {
            ArgumentNullException.ThrowIfNull(work);
            if (!IsClosing)
            {
                BeginSession();
            }

            var sessionToken = _sessionCts?.Token ?? CancellationToken.None;
            var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(sessionToken, externalToken);
            var workTask = RunAndDisposeCtsAsync(work, linkedCts);
            _pendingOperationTask = ObserveDrainCompletionAsync(workTask);
            return workTask;
        }

        /// <summary>仅取消当前操作会话令牌而不等待完成。</summary>
        public void CancelSession()
        {
            var cts = _sessionCts;
            if (cts is not null && !cts.IsCancellationRequested)
            {
                cts.Cancel();
            }
        }

        /// <summary>先取消当前在途设置操作的会话令牌，再等待操作安全结束，防止释放控件前仍有异步回写。</summary>
        public async Task CancelAndDrainAsync(CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _closingDepth);
            try
            {
                CancelSession();
                var pending = _pendingOperationTask;
                if (!pending.IsCompleted)
                {
                    await pending.WaitAsync(cancellationToken).ConfigureAwait(true);
                }
            }
            finally
            {
                Interlocked.Decrement(ref _closingDepth);
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            var cts = Interlocked.Exchange(ref _sessionCts, value: null);
            if (cts is not null)
            {
                try
                {
                    if (!cts.IsCancellationRequested)
                    {
                        cts.Cancel();
                    }
                }
                finally
                {
                    cts.Dispose();
                }
            }
        }

        private static async Task<TResult> RunAndDisposeCtsAsync<TResult>(
            Func<CancellationToken, Task<TResult>> work,
            CancellationTokenSource linkedCts)
        {
            try
            {
                return await work(linkedCts.Token).ConfigureAwait(true);
            }
            finally
            {
                linkedCts.Dispose();
            }
        }

        private static async Task ObserveDrainCompletionAsync(Task workTask)
        {
            try
            {
                await workTask.ConfigureAwait(true);
            }
            catch (OperationCanceledException)
            {
                // 关闭触发的取消属于预期排空路径。
            }
            catch (Exception)
            {
                // 异常已由工作任务的直接调用方或控制器 OperationFailed 事件处理，排空句柄仅等待结束。
            }
        }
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
        if (!string.IsNullOrWhiteSpace(_options.PanelThemeTypeVariation))
        {
            ThemeTypeVariation = _options.PanelThemeTypeVariation;
        }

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
        if (!string.IsNullOrWhiteSpace(_options.TabBarThemeTypeVariation))
        {
            _tabBar.ThemeTypeVariation = _options.TabBarThemeTypeVariation;
        }

        (_scrollContainer, _contentHost) = BuildScrollRegion();
        var (footer, resetButton, revertButton, applyButton, closeButton) = BuildFooter();
        _resetButton = resetButton;
        _revertButton = revertButton;
        _applyButton = applyButton;
        _closeButton = closeButton;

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
        ClampToViewportIfEnabled();
    }

    private void WireSignalsAndEvents()
    {
        _operations.BeginSession();
        _tabBar?.TabSelected += OnTabSelected;
        _resetButton?.Pressed += OnResetPressed;
        _revertButton?.Pressed += OnRevertPressed;
        _applyButton?.Pressed += OnApplyPressed;
        _closeButton?.Pressed += OnClosePressed;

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

        if (_closeButton is not null && GodotObject.IsInstanceValid(_closeButton))
        {
            _closeButton.Pressed -= OnClosePressed;
        }

        _controller.SectionsChanged -= OnSectionsChanged;
        _controller.ActiveSectionChanged -= OnActiveSectionChanged;
        _controller.DirtyStateChanged -= OnDirtyOrBusyStateChanged;
        _controller.BusyStateChanged -= OnDirtyOrBusyStateChanged;
        _controller.OperationFailed -= OnControllerOperationFailed;
    }

    private (ScrollContainer Scroll, MarginContainer Host) BuildScrollRegion()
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
        var rightPad = Math.Max(0, _options.ScrollPaddingRight);
        if (rightPad > 0)
        {
            host.AddThemeConstantOverride("margin_right", rightPad);
        }

        scroll.AddChild(host);
        return (scroll, host);
    }

    private (HBoxContainer Footer, Button ResetButton, Button RevertButton, Button ApplyButton, Button? CloseButton) BuildFooter()
    {
        var footer = new HBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        footer.AddThemeConstantOverride("separation", _options.FooterSeparation);

        var resetButton = CreateFooterButton(ResolveResetButtonText(), _options.ResetSectionButtonThemeTypeVariation, disabled: true);
        var spacer = new Control
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        var revertButton = CreateFooterButton(ResolveRevertButtonText(), _options.RevertButtonThemeTypeVariation, disabled: false);
        var applyButton = CreateFooterButton(ResolveApplyButtonText(), _options.ApplyButtonThemeTypeVariation, disabled: true);
        Button? closeButton = null;

        footer.AddChild(resetButton);
        footer.AddChild(spacer);
        footer.AddChild(revertButton);
        footer.AddChild(applyButton);

        if (_options.ShowCloseButton)
        {
            closeButton = CreateFooterButton(ResolveCloseButtonText(), _options.CloseButtonThemeTypeVariation, disabled: false);
            footer.AddChild(closeButton);
        }

        return (footer, resetButton, revertButton, applyButton, closeButton);
    }

    private static Button CreateFooterButton(string text, string? themeVariation, bool disabled)
    {
        var button = new Button
        {
            Text = text,
            Disabled = disabled,
        };
        if (!string.IsNullOrWhiteSpace(themeVariation))
        {
            button.ThemeTypeVariation = themeVariation;
        }

        return button;
    }

    private void ClampToViewportIfEnabled()
    {
        if (!_options.ClampToViewport || !IsInsideTree())
        {
            return;
        }

        _ = GodotUiLayoutMeasure.ClampAndResetModal(
            this,
            _options.ViewportPreferredSize,
            _options.ViewportMargin,
            _options.CenterInViewport);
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

        if (_closeButton is not null && GodotObject.IsInstanceValid(_closeButton))
        {
            _closeButton.Text = ResolveCloseButtonText();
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

        if (_closeButton is not null && GodotObject.IsInstanceValid(_closeButton))
        {
            _closeButton.Disabled = busy;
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

    private void StartObservedCloseOperation(Func<CancellationToken, Task<bool>> closeOperation)
    {
        if (_controller.IsBusy || _closeCoordinator.IsCloseConfirmationPending || !_pendingCloseObservedTask.IsCompleted || _operations.IsClosing)
        {
            return;
        }

        var token = _treeLifecycle.LifetimeToken;
        _pendingCloseObservedTask = ObserveUiOperationAsync(closeOperation, token);
    }

    private void StartObservedOperation(Func<CancellationToken, Task<bool>> operation)
    {
        if (_controller.IsBusy || _closeCoordinator.IsCloseConfirmationPending || _operations.IsOperationPending || _operations.IsClosing)
        {
            return;
        }

        var token = _treeLifecycle.LifetimeToken;
        _ = _operations.TrackAsync(
            async ct =>
            {
                await ObserveUiOperationAsync(operation, ct).ConfigureAwait(true);
                return true;
            },
            token);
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

    private string ResolveCloseButtonText() =>
        _options.CloseButtonTextProvider?.Invoke() ?? _options.CloseButtonText;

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

    private void OnClosePressed() => StartObservedCloseOperation(RequestCloseAsync);
}
