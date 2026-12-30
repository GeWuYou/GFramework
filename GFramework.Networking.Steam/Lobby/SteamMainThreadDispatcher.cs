// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     维护 Steamworks 原生调用的主线程亲和性调度器：在已绑定的 Steam 主线程上直接执行逻辑，
///     在后台线程池线程恢复或跨线程访问时将原生动作入队，等待主线程 <see cref="SteamworksPlatform.RunCallbacks" /> 或
///     <see cref="SteamworksPlatform.Shutdown" /> 泵取执行。
/// </summary>
internal sealed class SteamMainThreadDispatcher
{
    private const int WorkStatePending = 0;
    private const int WorkStateRunning = 1;
    private const int WorkStateAbandoned = 2;

    private readonly ConcurrentQueue<Action> _pendingActions = new();
    private readonly Lock _lifetimeSync = new();
    private CancellationTokenSource _lifetimeCts = new();
    private int _ownerThreadId;

    /// <summary>
    ///     获取当前调用线程是否为已绑定的 Steam 主线程（尚未绑定线程时视为当前线程可直接执行）。
    /// </summary>
    internal bool IsOnOwnerThread
    {
        get
        {
            var ownerThreadId = Volatile.Read(ref _ownerThreadId);
            return ownerThreadId == 0 || Environment.CurrentManagedThreadId == ownerThreadId;
        }
    }

    /// <summary>
    ///     获取当前等待主线程排空的待执行原生动作数量。
    /// </summary>
    internal int PendingActionCount => _pendingActions.Count;

    /// <summary>
    ///     将当前托管线程绑定为 Steamworks 原生 API 所属主线程。
    /// </summary>
    internal void BindCurrentThread()
    {
        Volatile.Write(ref _ownerThreadId, Environment.CurrentManagedThreadId);
    }

    /// <summary>
    ///     若当前位于 Steam 主线程则立即同步执行 <paramref name="action" />，否则入队等待主线程排空。
    /// </summary>
    /// <param name="action">需要保证主线程亲和性的原生清理或状态同步委托。</param>
    /// <exception cref="ArgumentNullException"><paramref name="action" /> 为 <see langword="null" /> 时抛出。</exception>
    internal void InvokeOrEnqueue(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (IsOnOwnerThread)
        {
            action();
            return;
        }

        _pendingActions.Enqueue(action);
    }

    /// <summary>
    ///     同步保证 <paramref name="func" /> 在 Steam 主线程执行并返回结果：
    ///     当前已在主线程时直接内联执行；在后台线程调用时入队并等待主线程排空。
    ///     若等待超时或被取消，原子抢占工作项状态以跳过陈旧执行；若主线程已开始执行该项，则等待其完成并返回结果，
    ///     防止已报告失败的云写盘在后续帧悄然执行并覆盖更新写入。
    /// </summary>
    /// <typeparam name="T">返回值类型。</typeparam>
    /// <param name="func">必须在主线程执行的原生操作委托。</param>
    /// <param name="timeout">后台线程等待主线程排空的最大超时时长。</param>
    /// <returns>主线程执行结果。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="func" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="OperationCanceledException">调度器在等待期间被 <see cref="Reset" /> 取消且工作项尚未开始执行时抛出。</exception>
    /// <exception cref="TimeoutException">主线程未在 <paramref name="timeout" /> 内开始执行该项时抛出。</exception>
    internal T Invoke<T>(Func<T> func, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(func);
        if (IsOnOwnerThread)
        {
            return func();
        }

        var lifetimeToken = CaptureLifetimeToken();
        lifetimeToken.ThrowIfCancellationRequested();

        var workState = WorkStatePending;
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pendingActions.Enqueue(() =>
        {
            if (Interlocked.CompareExchange(ref workState, WorkStateRunning, WorkStatePending) != WorkStatePending)
            {
                completion.TrySetCanceled(lifetimeToken);
                return;
            }

            try
            {
                completion.TrySetResult(func());
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        });

        var effectiveTimeout = timeout > TimeSpan.Zero ? timeout : TimeSpan.FromSeconds(15);
        try
        {
            return completion.Task.WaitAsync(effectiveTimeout, lifetimeToken).GetAwaiter().GetResult();
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
        {
            // 原子标记 Pending -> Abandoned，确保后续 Drain 跳过已超时工作项；
            // 若主线程已进入 Running，则等待该次在途调用完成，避免调用方误判失败而底层仍生效。
            if (Interlocked.CompareExchange(ref workState, WorkStateAbandoned, WorkStatePending) == WorkStatePending)
            {
                throw;
            }

            return completion.Task.GetAwaiter().GetResult();
        }
    }

    /// <summary>
    ///     异步保证 <paramref name="func" /> 在 Steam 主线程执行并返回结果：
    ///     当前已在主线程时直接同步完成；在后台线程调用时入队并异步等待主线程排空，取消时原子放弃尚未开始的排队工作项。
    /// </summary>
    /// <typeparam name="T">返回值类型。</typeparam>
    /// <param name="func">必须在主线程执行的原生操作委托。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>在主线程执行完毕后完成的任务。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="func" /> 为 <see langword="null" /> 时抛出。</exception>
    internal async Task<T> InvokeAsync<T>(Func<T> func, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(func);
        cancellationToken.ThrowIfCancellationRequested();

        if (IsOnOwnerThread)
        {
            return func();
        }

        var lifetimeToken = CaptureLifetimeToken();
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, lifetimeToken);
        var linkedToken = linkedCts.Token;
        linkedToken.ThrowIfCancellationRequested();

        var workState = WorkStatePending;
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pendingActions.Enqueue(() =>
        {
            if (linkedToken.IsCancellationRequested ||
                Interlocked.CompareExchange(ref workState, WorkStateRunning, WorkStatePending) != WorkStatePending)
            {
                completion.TrySetCanceled(linkedToken);
                return;
            }

            try
            {
                completion.TrySetResult(func());
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        });

        try
        {
            return await completion.Task.WaitAsync(linkedToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            if (Interlocked.CompareExchange(ref workState, WorkStateAbandoned, WorkStatePending) == WorkStatePending)
            {
                throw;
            }

            return await completion.Task.ConfigureAwait(false);
        }
    }

    /// <summary>
    ///     在主线程按先进先出顺序排空并执行全部已入队的延迟动作。
    /// </summary>
    /// <param name="onError">单个延迟动作抛出异常时的可选错误日志回调；不中断后续队列排空。</param>
    internal void Drain(Action<Exception>? onError = null)
    {
        while (_pendingActions.TryDequeue(out var action))
        {
            try
            {
                action();
            }
            catch (Exception ex) when (onError is not null)
            {
                onError(ex);
            }
        }
    }

    /// <summary>
    ///     清空队列、取消所有挂起的跨线程等待并解除主线程绑定，通常在 <see cref="SteamworksPlatform.Shutdown" /> 结束阶段调用。
    /// </summary>
    internal void Reset()
    {
        CancellationTokenSource previousCts;
        lock (_lifetimeSync)
        {
            previousCts = _lifetimeCts;
            _lifetimeCts = new CancellationTokenSource();
        }

        try
        {
            previousCts.Cancel();
        }
        finally
        {
            previousCts.Dispose();
        }

        Volatile.Write(ref _ownerThreadId, 0);
        while (_pendingActions.TryDequeue(out _))
        {
        }
    }

    private CancellationToken CaptureLifetimeToken()
    {
        lock (_lifetimeSync)
        {
            return _lifetimeCts.Token;
        }
    }
}
