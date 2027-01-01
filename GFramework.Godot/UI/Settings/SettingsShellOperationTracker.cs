// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     纯托管设置操作会话追踪器：为按钮提交/回滚/重置及未保存关闭确认后的保存/回滚提供独立的会话取消令牌与等待句柄；
///     关闭视图前先取消在途操作令牌并等待其安全退出，保留实例重新打开时自动分配全新未取消令牌，杜绝退出死锁或控制项释放后继续回调。
/// </summary>
public sealed class SettingsShellOperationTracker : IDisposable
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
    /// <typeparam name="TResult">异步任务结果类型。</typeparam>
    /// <param name="work">待执行的异步设置工作委托。</param>
    /// <param name="externalToken">外部取消令牌。</param>
    /// <returns>受追踪的异步工作任务。</returns>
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
    /// <param name="cancellationToken">排空等待取消令牌。</param>
    /// <returns>表示排空完成的异步任务。</returns>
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
