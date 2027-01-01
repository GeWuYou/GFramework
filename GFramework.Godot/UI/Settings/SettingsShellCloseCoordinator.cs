// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.UI;

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     纯托管设置关闭确认协调器：
///     1) 将 <see cref="IUiActionTarget.HandleActionAsync" /> 中的未保存确认调度至 UI 队列之外执行且不重复派发 <c>HandleCancelInput()</c>；
///     2) 去重并发的 <see cref="RequestCloseAsync" /> 调用，共享唯一在途确认任务直至决策完成；
///     3) 支持宿主在退出/关闭视图时立即取消并作废在途确认决策，杜绝关闭死锁或过时回调误提交。
/// </summary>
public sealed class SettingsShellCloseCoordinator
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
    /// <param name="controller">设置外壳控制器。</param>
    /// <param name="revertUnsavedChangesOnCancel">无确认回调时，存在未保存变更是否先回滚草稿。</param>
    /// <param name="confirmUnsavedChangesAsync">可选三态未保存确认回调。</param>
    /// <param name="onCloseRequested">允许关闭时触发的通知回调。</param>
    /// <param name="scheduleDetachedClose">将确认/回滚关闭动作调度至 UI 队列外的委托。</param>
    /// <param name="trackSettingsWork">可选用于追踪保存/回滚设置的包装器。</param>
    /// <returns>已消费本次取消动作返回 <see langword="true" />；可直接关闭返回 <see langword="false" />。</returns>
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
    /// <param name="controller">设置外壳控制器。</param>
    /// <param name="revertUnsavedChangesOnCancel">无确认回调时，存在未保存变更是否先回滚草稿。</param>
    /// <param name="confirmUnsavedChangesAsync">可选三态未保存确认回调。</param>
    /// <param name="onCloseRequested">允许关闭时触发的通知回调。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <param name="trackSettingsWork">可选用于追踪保存/回滚设置的包装器。</param>
    /// <returns>允许关闭并已触发关闭回调时返回 <see langword="true" />；保持打开返回 <see langword="false" />。</returns>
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

    /// <summary>
    ///     执行取消/关闭决策状态机（纯托管可测试辅助）：
    ///     返回值遵循 <see cref="IUiActionTarget.HandleActionAsync" /> 语义——返回 <see langword="true" /> 表示动作已被内部消费（保持打开），
    ///     返回 <see langword="false" /> 表示可以安全关闭并触发 <paramref name="onCloseRequested" />。
    /// </summary>
    /// <param name="controller">内部设置外壳控制器。</param>
    /// <param name="revertUnsavedChangesOnCancel">无确认回调时，存在未保存变更是否先回滚草稿。</param>
    /// <param name="confirmUnsavedChangesAsync">可选三态未保存确认回调。</param>
    /// <param name="onCloseRequested">允许关闭时触发的通知回调。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <param name="skipCancelInputCheck">为 <see langword="true" /> 时跳过再次派发 <c>controller.HandleCancelInput()</c>。</param>
    /// <param name="shouldCommitDecision">可选异步确认完成后的继续提交门控。</param>
    /// <param name="trackSettingsWork">可选用于追踪保存/回滚设置的包装器。</param>
    /// <returns>保持打开返回 <see langword="true" />；可关闭返回 <see langword="false" />。</returns>
    public static async Task<bool> EvaluateCancelActionCoreAsync(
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

            if (ReferenceEquals(
                    Interlocked.CompareExchange(ref _pendingCloseCts, value: null, comparand: linkedCts),
                    linkedCts))
            {
                linkedCts.Dispose();
            }
        }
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
}
