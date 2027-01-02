// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
using GFramework.Core.Architectures;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Scene;
using GFramework.Game.Runtime;
using GFramework.Godot.UI;

namespace GFramework.Godot.Host;

/// <summary>
///     Godot 原生应用根宿主基类：统一封装常驻处理模式、窗口主题与默认字体回退、关闭拦截、
///     <see cref="ISceneRoot" /> 场景挂载、<see cref="GodotUiRoot" /> 借用与回收以及 <see cref="GodotHostLifecycle" /> 生命周期观测。
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Requires live Godot SceneTree and Window runtime.")]
public abstract partial class GodotGameHost : Control, ISceneRoot, IGodotHostActionBoundary
{
    private bool _postStartupTriggered;
    private bool _hostSubscriptionsAttached;
    private Window? _subscribedWindow;
    private double _focusReconcileElapsed;
    private bool? _isHeadlessCached;

    /// <summary>
    ///     获取宿主窗口当前是否处于应用聚焦状态（默认 <see langword="true" />；在 <see cref="_Ready" /> 中初始化为窗口实际焦点状态）。
    /// </summary>
    public bool IsApplicationFocused { get; private set; } = true;

    /// <summary>
    ///     获取或设置定期校正窗口焦点状态的轮询间隔（秒，默认 <c>0</c> 表示禁用）。
    ///     当运行在无头显示服务器（<c>DisplayServer.GetName() == "headless"</c>）下时自动禁用以避免无意义轮询。
    /// </summary>
    public double ReconcileFocusIntervalSeconds
    {
        get;
        set;
    }

    /// <summary>
    ///     获取或设置在窗口失去应用焦点时需要自动释放按住状态的输入动作集合，避免 Alt+Tab 切出导致方向键/技能键卡住。
    /// </summary>
    public IReadOnlyCollection<StringName> HeldActionsToReleaseOnFocusLoss { get; set; } = [];

    /// <summary>
    ///     当应用窗口获得或失去系统焦点时触发。
    /// </summary>
    public event EventHandler<HostApplicationFocusChangedEventArgs>? ApplicationFocusChanged;

    /// <summary>
    ///     获取宿主生命周期协调器。
    /// </summary>
    public GodotHostLifecycle Lifecycle { get; } = new();

    /// <summary>
    ///     获取由宿主创建并借出给 UI 服务的原生 UI 挂载根节点。
    /// </summary>
    protected GodotUiRoot UiRoot { get; private set; } = null!;

    /// <summary>
    ///     获取当前挂载在 <see cref="UiRoot" /> 下的 <see cref="GodotUiInputBridge" /> 实例；未挂载或已卸载时返回 <see langword="null" />。
    /// </summary>
    public GodotUiInputBridge? UiInputBridge => GodotObject.IsInstanceValid(UiRoot) ? UiRoot.InputBridge : null;

    /// <summary>
    ///     获取用于挂载游戏玩法场景的暂停感知容器节点（默认 <see cref="Node.ProcessModeEnum.Pausable" />），
    ///     使采用默认 <see cref="Node.ProcessModeEnum.Inherit" /> 的玩法场景在全局暂停时自动暂停，而不受宿主常驻模式影响。
    /// </summary>
    protected Node SceneMountRoot { get; private set; } = null!;

    /// <summary>获取当前有效的玩法场景挂载根节点，供运行时桥接组件按需绑定 <see cref="GFramework.Core.Abstractions.Pause.PauseGroup.Gameplay" />。</summary>
    internal Node? TryGetSceneMountRoot() =>
        SceneMountRoot is not null && GodotObject.IsInstanceValid(SceneMountRoot) && !SceneMountRoot.IsQueuedForDeletion()
            ? SceneMountRoot
            : null;

    /// <summary>
    ///     获取绑定到 Godot 主线程的框架调度器。
    /// </summary>
    protected IGameDispatcher Dispatcher { get; private set; } = null!;

    /// <summary>
    ///     指示在 <see cref="_Ready" /> 应用窗口主题时是否同步写入 Godot 默认主题回退字体，默认 <see langword="true" />。
    /// </summary>
    protected virtual bool SyncDefaultThemeFallback => true;

    /// <summary>
    ///     指示在 <see cref="OnHostStartupAsync" /> 期间启动的 <see cref="Architecture" /> 是否默认启用
    ///     <see cref="Architecture.PreserveSynchronizationContext" />（默认 <see langword="true" />），
    ///     使异步初始化与销毁延续始终保持在 Godot 主线程。
    /// </summary>
    protected virtual bool PreserveArchitectureSynchronizationContext => true;

    /// <inheritdoc />
    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        if (Theme is not null)
        {
            GodotThemeSync.ApplyWindowTheme(GetWindow(), Theme, SyncDefaultThemeFallback);
        }

        GetTree().AutoAcceptQuit = false;
        if (GetWindow() is { } window)
        {
            _subscribedWindow = window;
            IsApplicationFocused = window.HasFocus();
            window.CloseRequested += RequestQuit;
            window.FocusEntered += HandleWindowFocusEntered;
            window.FocusExited += HandleWindowFocusExited;
        }
        else
        {
            IsApplicationFocused = true;
        }

        Lifecycle.FailureObserved += HandleLifecycleFailure;
        _hostSubscriptionsAttached = true;

        SceneMountRoot = CreateSceneMountRoot();
        if (!SceneMountRoot.IsInsideTree() && SceneMountRoot.GetParent() is null)
        {
            AddChild(SceneMountRoot);
        }

        UiRoot = CreateUiRoot();
        UiRoot.SceneMountRoot ??= SceneMountRoot;
        if (!UiRoot.IsInsideTree() && UiRoot.GetParent() is null)
        {
            AddChild(UiRoot);
        }

        Dispatcher = CreateDispatcher();
        _ = Lifecycle.StartAsync(() => RunWithArchitectureContextAsync(
            PreserveArchitectureSynchronizationContext,
            () => OnHostStartupAsync(Dispatcher)));
    }

    /// <summary>
    ///     在可选的架构同步上下文亲和作用域内执行宿主启动回调（纯托管可测试辅助）。
    /// </summary>
    /// <param name="preserveSynchronizationContext">是否默认启用 <see cref="Architecture.PreserveSynchronizationContext" />。</param>
    /// <param name="startupAction">宿主启动委托。</param>
    /// <returns>表示启动完成的任务。</returns>
    internal static async Task RunWithArchitectureContextAsync(
        bool preserveSynchronizationContext,
        Func<Task> startupAction)
    {
        ArgumentNullException.ThrowIfNull(startupAction);
        using var scope = preserveSynchronizationContext
            ? Architecture.BeginPreserveSynchronizationContextScope(preserve: true)
            : null;
        await startupAction().ConfigureAwait(true);
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!_postStartupTriggered && Lifecycle.IsReady)
        {
            _postStartupTriggered = true;
            OnPostStartup();
        }

        ReconcileFocusIfNeeded(delta);
        OnHostProcess(delta);
    }

    /// <inheritdoc />
    public override void _Notification(int what)
    {
        base._Notification(what);
        if (what == NotificationApplicationFocusIn || what == NotificationWMWindowFocusIn)
        {
            UpdateApplicationFocus(focused: true);
        }
        else if (what == NotificationApplicationFocusOut || what == NotificationWMWindowFocusOut)
        {
            UpdateApplicationFocus(focused: false);
        }
    }

    /// <summary>
    ///     向 Godot <see cref="global::Godot.Input" /> 主动释放指定动作集合的按住状态，常用于失焦、打开模态菜单或暂停切换时防卡键。
    /// </summary>
    /// <param name="actions">需要释放的动作名称序列。</param>
    /// <exception cref="ArgumentNullException"><paramref name="actions" /> 为 <see langword="null" /> 时抛出。</exception>
    public virtual void ReleaseActions(IEnumerable<StringName> actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        ReleaseActionsCore(
            actions,
            static action => action is not null && !action.IsEmpty,
            static action => global::Godot.Input.ActionRelease(action));
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        ReleaseOwnedResources();
        DetachHostSubscriptions();
    }

    /// <inheritdoc />
    public virtual void AddScene(ISceneBehavior scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var container = GodotObject.IsInstanceValid(SceneMountRoot) ? SceneMountRoot : this;
        container.AddChild((Node)scene.Original);
    }

    /// <inheritdoc />
    public virtual void RemoveScene(ISceneBehavior scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var node = (Node)scene.Original;
        if (!GodotObject.IsInstanceValid(node))
        {
            return;
        }

        var parent = node.GetParent();
        if (parent == SceneMountRoot || parent == this)
        {
            parent.RemoveChild(node);
        }
    }

    /// <summary>
    ///     请求以同步入口发起优雅退出（可直接绑定至窗口 <c>CloseRequested</c> 信号或退出按钮）。
    /// </summary>
    public void RequestQuit()
    {
        Lifecycle.RequestShutdownAfterCallback(ConfirmAndReportAsync, PerformShutdownAsync, QuitTree);
    }

    /// <summary>仅在无法继续运行时跳过确认，仍等待启动、动作与清理。</summary>
    public void ForceQuit()
    {
        Lifecycle.RequestForcedShutdown(PerformShutdownAsync, QuitTree);
    }

    private async Task<bool> ConfirmAndReportAsync()
    {
        try
        {
            return await ConfirmShutdownAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            throw;
        }
    }

    /// <summary>
    ///     请求执行一次共享的优雅退出流程，并在清理完成后以最终退出码关闭场景树。
    /// </summary>
    /// <returns>表示本次退出流程完成的共享任务。</returns>
    public Task RequestQuitAsync()
    {
        return Lifecycle.RequestShutdownAsync(ConfirmShutdownAsync, PerformShutdownAsync, QuitTree);
    }

    /// <summary>
    ///     在宿主受控动作边界内发起互斥异步操作（例如页面切换、存档或场景迁移）。
    /// </summary>
    /// <param name="action">要执行的异步动作委托。</param>
    /// <returns>满足准入条件并已调度时返回 <see langword="true" />。</returns>
    protected bool RequestAction(Func<Task> action) => Lifecycle.TryRequestAction(action);

    /// <inheritdoc />
    bool IGodotHostActionBoundary.TryRequestHostAction(Func<Task> action) => RequestAction(action);

    /// <inheritdoc />
    void IGodotHostActionBoundary.ObserveUiAction(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _ = ObserveUiActionAsync(action);
    }

    private async Task ObserveUiActionAsync(Func<Task> action)
    {
        try
        {
            await action().ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // 对话框或停机取消属于预期控制流，不触发宿主致命故障退出。
        }
        catch (Exception ex)
        {
            await Lifecycle.ObserveAsync(() => Task.FromException(ex)).ConfigureAwait(true);
        }
    }

    /// <summary>
    ///     创建宿主用于承载玩法场景的暂停感知容器节点（默认 <see cref="Node.ProcessModeEnum.Pausable" />）。
    /// </summary>
    /// <returns>场景容器节点。</returns>
    protected virtual Node CreateSceneMountRoot() => new() { Name = "SceneRoot", ProcessMode = ProcessModeEnum.Pausable };

    /// <summary>
    ///     创建宿主借出给 UI 服务的 <see cref="GodotUiRoot" /> 实例；若子类返回尚未入树的节点，宿主会在启动服务前自动挂载。
    /// </summary>
    /// <returns>新的或已挂载的 <see cref="GodotUiRoot" /> 实例。</returns>
    protected virtual GodotUiRoot CreateUiRoot() => new() { Name = "UiRoot" };

    /// <summary>
    ///     创建绑定到当前 Godot 主线程 <see cref="SynchronizationContext" /> 的调度器。
    /// </summary>
    /// <returns>主线程框架调度器。</returns>
    /// <exception cref="InvalidOperationException">当前线程不存在 Godot 同步上下文时抛出。</exception>
    protected virtual IGameDispatcher CreateDispatcher()
    {
        var context = SynchronizationContext.Current
                      ?? throw new InvalidOperationException("Godot main-thread SynchronizationContext is unavailable.");
        return new SynchronizationContextGameDispatcher(context);
    }

    /// <summary>
    ///     由子类实现：在宿主启动阶段初始化游戏服务、设置与架构实例。
    /// </summary>
    /// <param name="dispatcher">绑定到 Godot 主线程的调度器。</param>
    /// <returns>表示启动完成的任务。</returns>
    protected abstract Task OnHostStartupAsync(IGameDispatcher dispatcher);

    /// <summary>
    ///     在启动任务完成后于下一帧 <see cref="_Process" /> 触发一次，可用于启动受控冒烟或延后动作。
    /// </summary>
    protected virtual void OnPostStartup()
    {
    }

    /// <summary>
    ///     宿主每帧处理钩子，在 <see cref="OnPostStartup" /> 检查之后调用。
    /// </summary>
    /// <param name="delta">当前帧时间间隔（秒）。</param>
    protected virtual void OnHostProcess(double delta)
    {
    }

    /// <summary>
    ///     当应用窗口获得或失去系统焦点时调用（例如联动音频失焦静音、性能告警抑制或自动暂停）。
    /// </summary>
    /// <param name="focused">应用窗口当前是否处于聚焦状态。</param>
    protected virtual void OnApplicationFocusChanged(bool focused)
    {
    }

    /// <summary>
    ///     关闭前确认钩子；返回 <see langword="false" /> 可取消本次关闭并恢复运行状态。
    /// </summary>
    /// <returns>允许继续关闭时返回 <see langword="true" />。</returns>
    protected virtual Task<bool> ConfirmShutdownAsync() => Task.FromResult(true);

    /// <summary>
    ///     优雅关闭核心钩子：由子类销毁架构并释放音频、设置、缓存等宿主服务。
    /// </summary>
    /// <returns>表示宿主服务销毁完成的任务。</returns>
    protected virtual Task OnHostShutdownAsync() => Task.CompletedTask;

    /// <summary>
    ///     宿主边界首次观测到未处理异常时的处理钩子；默认记录错误并延后触发优雅退出。
    /// </summary>
    /// <param name="exception">观测到的异常。</param>
    protected virtual void OnHostFailure(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        GD.PushError(exception.ToString());
        Callable.From(ForceQuit).CallDeferred();
    }

    /// <summary>
    ///     等待场景树推进一个逻辑帧；若节点已离树则立即返回。
    /// </summary>
    /// <returns>表示下一帧到达的任务。</returns>
    protected async Task NextFrameAsync()
    {
        if (!IsInsideTree() || GetTree() is not { } tree)
        {
            return;
        }

        await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    /// <summary>
    ///     在框架服务与架构停止后安全回收借出的 <see cref="UiRoot" /> 节点，并等待若干帧让原生队列释放落地。
    /// </summary>
    /// <param name="settleFrames">释放后等待的场景树帧数，默认 2 帧。</param>
    /// <returns>表示回收完成的异步任务。</returns>
    protected async Task DetachUiRootAsync(int settleFrames = 2)
    {
        if (GodotObject.IsInstanceValid(UiRoot))
        {
            UiRoot.SceneMountRoot = null;
            UiRoot.UiService = null;
            UiRoot.InputBridge = null;
            if (UiRoot.IsInsideTree())
            {
                UiRoot.QueueFree();
            }
            else
            {
                UiRoot.Free();
            }
        }

        for (var i = 0; i < settleFrames; i++)
        {
            await NextFrameAsync().ConfigureAwait(true);
        }
    }

    private Task PerformShutdownAsync()
    {
        return RunShutdownCoreAsync(
            Lifecycle,
            OnHostShutdownAsync,
            () => GodotObject.IsInstanceValid(UiRoot) ? DetachUiRootAsync() : Task.CompletedTask,
            ReleaseOwnedResources,
            DetachHostSubscriptions);
    }

    /// <summary>
    ///     纯托管可测试的停机核心：在释放自有资源（如诊断运行时）与退订宿主事件之前，
    ///     先将停机钩子或 UI 回收抛出的异常交给 <see cref="GodotHostLifecycle.ObserveAsync" />，
    ///     确保故障观测者可先记录崩溃且避免误标正常退出。
    /// </summary>
    internal static async Task RunShutdownCoreAsync(
        GodotHostLifecycle lifecycle,
        Func<Task> onHostShutdownAsync,
        Func<Task> detachUiRootAsync,
        Action releaseOwnedResources,
        Action detachHostSubscriptions)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        ArgumentNullException.ThrowIfNull(onHostShutdownAsync);
        ArgumentNullException.ThrowIfNull(detachUiRootAsync);
        ArgumentNullException.ThrowIfNull(releaseOwnedResources);
        ArgumentNullException.ThrowIfNull(detachHostSubscriptions);

        try
        {
            await onHostShutdownAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            await lifecycle.ObserveAsync(() => Task.FromException(ex)).ConfigureAwait(true);
        }
        finally
        {
            try
            {
                await detachUiRootAsync().ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                await lifecycle.ObserveAsync(() => Task.FromException(ex)).ConfigureAwait(true);
            }
            finally
            {
                releaseOwnedResources();
                detachHostSubscriptions();
            }
        }
    }

    private void DetachHostSubscriptions()
    {
        if (!_hostSubscriptionsAttached)
        {
            return;
        }

        _hostSubscriptionsAttached = false;
        Lifecycle.FailureObserved -= HandleLifecycleFailure;
        var window = _subscribedWindow;
        _subscribedWindow = null;
        if (window is not null && GodotObject.IsInstanceValid(window))
        {
            window.CloseRequested -= RequestQuit;
            window.FocusEntered -= HandleWindowFocusEntered;
            window.FocusExited -= HandleWindowFocusExited;
        }
    }

    private void HandleWindowFocusEntered() => UpdateApplicationFocus(focused: true);

    private void HandleWindowFocusExited() => UpdateApplicationFocus(focused: false);

    private void ReconcileFocusIfNeeded(double delta)
    {
        var isHeadless = _isHeadlessCached ??= IsHeadlessDisplayServer(DisplayServer.GetName());
        if (!ShouldTickFocusReconcile(ReconcileFocusIntervalSeconds, isHeadless, delta, ref _focusReconcileElapsed))
        {
            return;
        }

        var window = _subscribedWindow ?? GetWindow();
        if (window is not null && GodotObject.IsInstanceValid(window))
        {
            UpdateApplicationFocus(window.HasFocus());
        }
    }

    /// <summary>判定当前显示服务器名称是否为无头模式。</summary>
    /// <param name="displayServerName"><c>DisplayServer.GetName()</c> 返回值。</param>
    /// <returns>无头显示服务器返回 <see langword="true" />。</returns>
    internal static bool IsHeadlessDisplayServer(string? displayServerName) =>
        string.Equals(displayServerName, "headless", StringComparison.OrdinalIgnoreCase);

    /// <summary>推进焦点校正计时器并判断是否到达校正周期（纯托管可测试辅助）。</summary>
    /// <param name="intervalSeconds">配置的校正间隔（秒）。</param>
    /// <param name="isHeadless">当前是否运行于无头显示服务器。</param>
    /// <param name="delta">帧时间增量（秒）。</param>
    /// <param name="elapsed">累计经过时间（秒）。</param>
    /// <returns>达到校正周期应执行窗口焦点检查时返回 <see langword="true" />。</returns>
    internal static bool ShouldTickFocusReconcile(
        double intervalSeconds,
        bool isHeadless,
        double delta,
        ref double elapsed)
    {
        if (isHeadless || !double.IsFinite(intervalSeconds) || intervalSeconds <= 0d)
        {
            elapsed = 0d;
            return false;
        }

        if (!double.IsFinite(delta) || delta <= 0d)
        {
            return false;
        }

        elapsed += delta;
        if (elapsed < intervalSeconds)
        {
            return false;
        }

        elapsed = 0d;
        return true;
    }

    /// <summary>遍历动作集合并跳过无效项，对每个有效动作调用释放委托（纯托管可测试辅助）。</summary>
    /// <typeparam name="TAction">动作标识类型。</typeparam>
    /// <param name="actions">动作标识序列。</param>
    /// <param name="isValid">判定动作是否有效的谓词。</param>
    /// <param name="releaseAction">释放回调。</param>
    internal static void ReleaseActionsCore<TAction>(
        IEnumerable<TAction> actions,
        Func<TAction, bool> isValid,
        Action<TAction> releaseAction)
    {
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(isValid);
        ArgumentNullException.ThrowIfNull(releaseAction);
        foreach (var action in actions)
        {
            if (!isValid(action))
            {
                continue;
            }

            releaseAction(action);
        }
    }

    private void UpdateApplicationFocus(bool focused)
    {
        if (IsApplicationFocused == focused)
        {
            return;
        }

        IsApplicationFocused = focused;
        if (!focused && HeldActionsToReleaseOnFocusLoss is { Count: > 0 } heldActions)
        {
            ReleaseActions(heldActions);
        }

        OnApplicationFocusChanged(focused);
        ApplicationFocusChanged?.Invoke(this, new HostApplicationFocusChangedEventArgs(focused));
    }

    private void HandleLifecycleFailure(object? sender, HostFailureEventArgs e)
    {
        try
        {
            OnHostFailure(e.Exception);
        }
        catch (Exception)
        {
            Callable.From(ForceQuit).CallDeferred();
        }
    }

    private void QuitTree(int exitCode)
    {
        if (IsInsideTree() && GetTree() is { } tree)
        {
            tree.Quit(exitCode);
            return;
        }

        if (Engine.GetMainLoop() is SceneTree mainTree)
        {
            mainTree.Quit(exitCode);
        }
    }
}
