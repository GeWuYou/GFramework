// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Host;

/// <summary>
///     协调 Godot 根宿主的单次启动、互斥异步动作观测与共享优雅关闭流程。
/// </summary>
/// <remarks>
///     该协调器不直接依赖任何 Godot 原生节点，可在纯托管单元测试中验证所有状态迁移；
///     在 Godot 主线程使用时通过 <c>ConfigureAwait(true)</c> 保持回调继续运行于宿主同步上下文。
/// </remarks>
public sealed class GodotHostLifecycle
{
    private readonly AsyncLocal<Task?> _callback = new();
    private Task? _shutdownTask;
    private TaskCompletionSource? _force;

    /// <summary>启动成功且未进入关闭阶段。</summary>
    public bool IsReady => IsStartupCompleted && !HasFailed && !IsClosing;

    /// <summary>最近一次普通关闭确认失败。再次请求时清除，不转入致命错误流程。</summary>
    public Exception? ConfirmationError
    {
        get; private set;
    }

    private bool _failureNotified;

    /// <summary>
    ///     获取一个值，指示宿主启动流程是否已发起。
    /// </summary>
    public bool IsStarted
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取一个值，指示宿主启动任务是否已发起且执行完成。
    /// </summary>
    public bool IsStartupCompleted => IsStarted && StartupTask.IsCompleted;

    /// <summary>
    ///     获取一个值，指示宿主是否正在执行优雅关闭流程。
    /// </summary>
    public bool IsClosing
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取一个值，指示当前是否仍有受控异步动作在执行。
    /// </summary>
    public bool IsActionRunning => !CurrentActionTask.IsCompleted;

    /// <summary>
    ///     获取宿主退出码；发生未处理异常时自动置为非零（默认 <c>1</c>）。
    /// </summary>
    public int ExitCode
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取一个值，指示生命周期边界是否已观测到至少一次未处理异常。
    /// </summary>
    public bool HasFailed => LastError is not null;

    /// <summary>
    ///     获取最近一次在宿主边界捕获到的异常。
    /// </summary>
    public Exception? LastError
    {
        get;
        private set;
    }

    /// <summary>
    ///     获取当前启动任务；尚未启动时为已完成任务。
    /// </summary>
    public Task StartupTask { get; private set; } = Task.CompletedTask;

    /// <summary>
    ///     获取当前正在执行的受控动作任务；空闲时为已完成任务。
    /// </summary>
    public Task CurrentActionTask { get; private set; } = Task.CompletedTask;

    /// <summary>
    ///     当宿主边界首次捕获未处理异常时触发（仅触发一次，便于展示错误覆盖层或触发降级退出）。
    /// </summary>
    public event EventHandler<HostFailureEventArgs>? FailureObserved;

    /// <summary>
    ///     当关闭确认通过且即将执行正式销毁回调时触发。
    /// </summary>
    public event EventHandler? ShutdownStarting;

    /// <summary>
    ///     当优雅关闭流程完成并准备退出宿主进程时触发，事件参数包含最终退出码。
    /// </summary>
    public event EventHandler<HostShutdownEventArgs>? ShutdownCompleted;

    /// <summary>
    ///     发起宿主单次异步启动流程并在安全边界内观测其异常。
    /// </summary>
    /// <param name="startupAction">执行宿主服务与架构初始化的异步委托。</param>
    /// <returns>受观测的启动任务。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="startupAction" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="InvalidOperationException">宿主启动流程已发起时抛出。</exception>
    public Task StartAsync(Func<Task> startupAction)
    {
        ArgumentNullException.ThrowIfNull(startupAction);
        if (IsStarted || IsClosing)
        {
            throw new InvalidOperationException("Host startup has already been initiated.");
        }

        // 先发布未完成任务再执行委托，防止启动回调在首个 await 前同步重入 TryRequestAction。
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        IsStarted = true;
        StartupTask = completion.Task;
        _ = ObserveIntoAsync(startupAction, completion);
        return completion.Task;
    }

    /// <summary>
    ///     尝试在宿主动作边界上调度一个互斥异步操作。
    /// </summary>
    /// <param name="action">要执行的异步动作委托。</param>
    /// <returns>满足准入条件并已调度时返回 <see langword="true" />；若正在关闭、已失败、尚未完成启动或已有动作运行中则返回 <see langword="false" />。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action" /> 为 <see langword="null" /> 时抛出。</exception>
    public bool TryRequestAction(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (IsClosing || ExitCode != 0 || !IsStartupCompleted || !CurrentActionTask.IsCompleted)
        {
            return false;
        }

        // 先发布未完成任务再调用委托，防止动作在同步阶段嵌套调度第二个受控动作。
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        CurrentActionTask = completion.Task;
        _ = ObserveIntoAsync(action, completion);
        return true;
    }

    /// <summary>
    ///     等待宿主启动任务完成。
    /// </summary>
    /// <returns>表示启动完成的任务。</returns>
    public Task WaitForStartupAsync() => StartupTask;

    /// <summary>
    ///     等待当前受控异步动作完成。
    /// </summary>
    /// <returns>表示当前动作完成的任务。</returns>
    public Task WaitForCurrentActionAsync() => CurrentActionTask;

    /// <summary>
    ///     显式设置宿主退出码（例如受控冒烟或命令行校验失败时）。
    /// </summary>
    /// <param name="exitCode">进程退出码。</param>
    public void SetExitCode(int exitCode)
    {
        ExitCode = exitCode;
    }

    /// <summary>
    ///     在宿主错误观测边界内执行异步委托，捕获异常、标记非零退出码并在首次失败时通知订阅方。
    /// </summary>
    /// <param name="action">要观测执行的异步委托。</param>
    /// <returns>始终正常完成的观测任务。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="action" /> 为 <see langword="null" /> 时抛出。</exception>
    public async Task ObserveAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        try
        {
            await action().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            RecordFailure(ex);
        }
    }

    /// <summary>
    ///     请求执行共享的优雅关闭流程；重复调用复用同一个关闭任务，且支持通过确认回调取消关闭。
    /// </summary>
    /// <param name="confirmShutdownAsync">可选的关闭前确认回调；返回 <see langword="false" /> 时取消本次关闭并恢复宿主可交互状态。</param>
    /// <param name="shutdownCoreAsync">执行架构销毁与宿主服务释放的核心异步回调。</param>
    /// <param name="completeQuit">全部清理完成后执行的最终退出回调（接收最终 <see cref="ExitCode" />）。</param>
    /// <returns>共享关闭任务。确认或最终退出回调失败时，等待者收到原异常；确认失败可重试。</returns>
    /// <exception cref="InvalidOperationException">当前受控回调试图等待自己的退出。</exception>
    /// <exception cref="ArgumentNullException"><paramref name="shutdownCoreAsync" /> 为 <see langword="null" /> 时抛出。</exception>
    public Task RequestShutdownAsync(
        Func<Task<bool>>? confirmShutdownAsync,
        Func<Task> shutdownCoreAsync,
        Action<int>? completeQuit = null)
    {
        if (_callback.Value is { IsCompleted: false })
        {
            throw new InvalidOperationException("Shutdown would await its caller. Use RequestShutdownAfterCallback instead.");
        }

        return BeginShutdown(confirmShutdownAsync, shutdownCoreAsync, completeQuit);
    }

    /// <summary>在启动或受控动作内请求退出，不等待当前回调自身。</summary>
    /// <param name="confirmShutdownAsync">可选确认，返回 false 保留运行状态。</param>
    /// <param name="shutdownCoreAsync">等待现有动作后执行的清理。</param>
    /// <param name="completeQuit">清理后接收退出码的回调。</param>
    /// <exception cref="ArgumentNullException">清理回调为空。</exception>
    public void RequestShutdownAfterCallback(
        Func<Task<bool>>? confirmShutdownAsync, Func<Task> shutdownCoreAsync, Action<int>? completeQuit = null)
    {
        _ = ObserveShutdownAsync(BeginShutdown(confirmShutdownAsync, shutdownCoreAsync, completeQuit));
    }

    /// <summary>提升当前退出请求或发起不等待确认的关闭。始终等待启动和已接纳的动作。</summary>
    /// <param name="shutdownCoreAsync">首个请求提供的清理操作只执行一次。</param>
    /// <param name="completeQuit">清理后接收退出码的宿主回调。</param>
    /// <exception cref="ArgumentNullException">清理委托为空。</exception>
    public void RequestForcedShutdown(Func<Task> shutdownCoreAsync, Action<int>? completeQuit = null)
    {
        ArgumentNullException.ThrowIfNull(shutdownCoreAsync);
        if (_shutdownTask is not null)
        {
            _force?.TrySetResult();
            return;
        }

        RequestShutdownAfterCallback(confirmShutdownAsync: null, shutdownCoreAsync, completeQuit);
    }

    private static async Task ObserveShutdownAsync(Task shutdown)
    {
        // 异常已记录在生命周期或确认错误中，非等待入口仍须观测任务。
        await shutdown.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private Task BeginShutdown(Func<Task<bool>>? confirmShutdownAsync, Func<Task> shutdownCoreAsync, Action<int>? completeQuit)
    {
        ArgumentNullException.ThrowIfNull(shutdownCoreAsync);
        if (_shutdownTask is not null)
        {
            return _shutdownTask;
        }

        ConfirmationError = null;
        IsClosing = true;
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _force = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _shutdownTask = completion.Task;
        _ = RunShutdownAsync(confirmShutdownAsync, shutdownCoreAsync, completeQuit, completion);
        return completion.Task;
    }

    private async Task ObserveIntoAsync(Func<Task> action, TaskCompletionSource completion)
    {
        _callback.Value = completion.Task;
        try
        {
            await ObserveAsync(action).ConfigureAwait(true);
        }
        finally
        {
            completion.TrySetResult();
        }
    }

    private async Task RunShutdownAsync(
        Func<Task<bool>>? confirmShutdownAsync,
        Func<Task> shutdownCoreAsync,
        Action<int>? completeQuit,
        TaskCompletionSource completion)
    {
        try
        {
            await StartupTask.ConfigureAwait(true);
            await CurrentActionTask.ConfigureAwait(true);

            _callback.Value = completion.Task;
            var force = _force!.Task;
            if (confirmShutdownAsync is not null && !force.IsCompleted)
            {
                try
                {
                    var approval = confirmShutdownAsync();
                    await Task.WhenAny(approval, force).ConfigureAwait(true);
                    if (force.IsCompleted)
                    {
                        // 用户对话框可能要等宿主离树才完成，不能阻塞清理或遗漏迟到异常。
                        _ = ObserveShutdownAsync(approval);
                    }
                    else if (!await approval.ConfigureAwait(true))
                    {
                        CancelShutdown();
                        completion.TrySetResult();
                        return;
                    }
                }
                catch (Exception ex)
                {
                    // 确认失败不触发宿主默认的致命错误退出，允许用户保留现场后重试。
                    if (!force.IsCompleted)
                    {
                        ConfirmationError = ex;
                        CancelShutdown();
                        completion.TrySetException(ex);
                        return;
                    }
                }
            }

            RaiseShutdownStarting();
            await ObserveAsync(shutdownCoreAsync).ConfigureAwait(true);
            RaiseShutdownCompleted();
            completeQuit?.Invoke(ExitCode);
            completion.TrySetResult();
        }
        catch (Exception ex)
        {
            RecordFailure(ex);
            completion.TrySetException(ex);
        }
    }

    private void CancelShutdown()
    {
        IsClosing = false;
        _shutdownTask = null;
        _force = null;
    }

    private void RaiseShutdownStarting()
    {
        var handlers = ShutdownStarting;
        if (handlers is null)
        {
            return;
        }

        foreach (var subscriber in handlers.GetInvocationList())
        {
            try
            {
                ((EventHandler)subscriber)(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                RecordFailure(ex);
            }
        }
    }

    private void RaiseShutdownCompleted()
    {
        var handlers = ShutdownCompleted;
        if (handlers is null)
        {
            return;
        }

        foreach (var subscriber in handlers.GetInvocationList())
        {
            try
            {
                ((EventHandler<HostShutdownEventArgs>)subscriber)(this, new HostShutdownEventArgs(ExitCode));
            }
            catch (Exception ex)
            {
                RecordFailure(ex);
            }
        }
    }

    private void RecordFailure(Exception exception)
    {
        if (ExitCode == 0)
        {
            ExitCode = 1;
        }

        LastError = exception;
        if (_failureNotified)
        {
            return;
        }

        _failureNotified = true;
        var handlers = FailureObserved;
        if (handlers is null)
        {
            return;
        }

        foreach (var handler in handlers.GetInvocationList())
        {
            try
            {
                ((EventHandler<HostFailureEventArgs>)handler)(this, new HostFailureEventArgs(exception));
            }
            catch (Exception)
            {
                // 保留原始故障，继续通知其余观察者。
            }
        }
    }
}
