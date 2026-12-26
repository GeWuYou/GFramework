// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.CodeAnalysis;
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
public abstract partial class GodotGameHost : Control, ISceneRoot
{
    private bool _postStartupTriggered;
    private bool _hostSubscriptionsAttached;
    private Window? _subscribedWindow;

    /// <summary>
    ///     获取宿主窗口当前是否处于应用聚焦状态（默认 <see langword="true" />）。
    /// </summary>
    public bool IsApplicationFocused { get; private set; } = true;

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
    ///     获取用于挂载游戏玩法场景的暂停感知容器节点（默认 <see cref="Node.ProcessModeEnum.Pausable" />），
    ///     使采用默认 <see cref="Node.ProcessModeEnum.Inherit" /> 的玩法场景在全局暂停时自动暂停，而不受宿主常驻模式影响。
    /// </summary>
    protected Node SceneMountRoot { get; private set; } = null!;

    /// <summary>
    ///     获取绑定到 Godot 主线程的框架调度器。
    /// </summary>
    protected IGameDispatcher Dispatcher { get; private set; } = null!;

    /// <summary>
    ///     指示在 <see cref="_Ready" /> 应用窗口主题时是否同步写入 Godot 默认主题回退字体，默认 <see langword="true" />。
    /// </summary>
    protected virtual bool SyncDefaultThemeFallback => true;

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
            window.CloseRequested += RequestQuit;
        }

        Lifecycle.FailureObserved += HandleLifecycleFailure;
        _hostSubscriptionsAttached = true;

        SceneMountRoot = CreateSceneMountRoot();
        if (!SceneMountRoot.IsInsideTree() && SceneMountRoot.GetParent() is null)
        {
            AddChild(SceneMountRoot);
        }

        UiRoot = CreateUiRoot();
        if (!UiRoot.IsInsideTree() && UiRoot.GetParent() is null)
        {
            AddChild(UiRoot);
        }

        Dispatcher = CreateDispatcher();
        _ = Lifecycle.StartAsync(() => OnHostStartupAsync(Dispatcher));
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (!_postStartupTriggered && Lifecycle.IsReady)
        {
            _postStartupTriggered = true;
            OnPostStartup();
        }

        OnHostProcess(delta);
    }

    /// <inheritdoc />
    public override void _Notification(int what)
    {
        base._Notification(what);
        if (what == NotificationApplicationFocusIn)
        {
            UpdateApplicationFocus(focused: true);
        }
        else if (what == NotificationApplicationFocusOut)
        {
            UpdateApplicationFocus(focused: false);
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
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

    private async Task PerformShutdownAsync()
    {
        try
        {
            await OnHostShutdownAsync().ConfigureAwait(true);
        }
        finally
        {
            if (GodotObject.IsInstanceValid(UiRoot))
            {
                await DetachUiRootAsync().ConfigureAwait(true);
            }

            DetachHostSubscriptions();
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
        }
    }

    private void UpdateApplicationFocus(bool focused)
    {
        if (IsApplicationFocused == focused)
        {
            return;
        }

        IsApplicationFocused = focused;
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
