// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Runtime.ExceptionServices;
using GFramework.Game.Abstractions.Runtime;
using GFramework.Game.Abstractions.Scene;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Game.Scene;

/// <summary>
///     <see cref="ISceneTransitionCoordinator" /> 的默认实现，串行化跨 UI 与场景路由的原子切换过程。
/// </summary>
/// <remarks>
///     所有转场调用通过内部锁保护的异步任务链严格串行化，防止并发切场交错；
///     同时通过 <see cref="AsyncLocal{T}" /> 检测同链路重入调用并立即抛出 <see cref="InvalidOperationException" />，避免自锁死锁。
///     所有等待均保留调用方同步上下文（<c>ConfigureAwait(true)</c>）；若显式注入 <see cref="IGameDispatcher" />，
///     则闭幕、核心切换动作与开幕均经由该宿主调度器派发到拥有线程，确保 Godot 节点与转场动画不会脱离引擎主线程。
///     一旦帷幕闭幕成功，无论切换动作是否抛出异常，协调器均保证调用 <see cref="ISceneTransitionCurtain.OpenAsync" />，避免画面永久黑屏锁死。
///     <see cref="StopAsync" /> 与 <see cref="DisposeAsync" /> 立即关闭新转场准入并等待在途转场收尾，
///     且调用方保留外部 <see cref="ISceneTransitionCurtain" /> 的所有权。
/// </remarks>
/// <param name="curtain">可选的表现层转场帷幕；为 <see langword="null" /> 时所有转场直接执行核心动作。</param>
/// <param name="defaultSkipAnimation">是否默认跳过转场动画（适用于无头测试或冒烟会话）。</param>
/// <param name="logger">可选日志记录器。</param>
/// <param name="dispatcher">可选的宿主调度器，用于确保帷幕与切换动作在拥有线程上执行。</param>
public sealed class SceneTransitionCoordinator(
    ISceneTransitionCurtain? curtain = null,
    bool defaultSkipAnimation = false,
    ILogger? logger = null,
    IGameDispatcher? dispatcher = null) : ISceneTransitionCoordinator
{
    private readonly ISceneTransitionCurtain? _curtain = curtain;
    private readonly bool _defaultSkipAnimation = defaultSkipAnimation;
    private readonly ILogger _logger = logger ?? NullLogger<SceneTransitionCoordinator>.Instance;
    private readonly IGameDispatcher? _dispatcher = dispatcher;
    private readonly AsyncLocal<bool> _inTransition = new();
    private readonly CancellationTokenSource _stopCts = new();
#if NET9_0_OR_GREATER
    private readonly System.Threading.Lock _queueLock = new();
#else
    private readonly object _queueLock = new();
#endif
    private Task _tail = Task.CompletedTask;
    private Task? _stopTask;
    private volatile bool _stopping;
    private volatile bool _isTransitioning;

    /// <inheritdoc />
    public bool IsTransitioning => _isTransitioning;

    /// <inheritdoc />
    public Task RunAsync(
        Func<CancellationToken, Task> transitionAction,
        bool skipAnimation = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transitionAction);
        return RunAsync<object?>(
            async ct =>
            {
                await transitionAction(ct).ConfigureAwait(true);
                return null;
            },
            skipAnimation,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<TResult> RunAsync<TResult>(
        Func<CancellationToken, Task<TResult>> transitionAction,
        bool skipAnimation = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transitionAction);
        if (_inTransition.Value)
        {
            throw new InvalidOperationException("Reentrant scene transition calls are not allowed inside an active transition callback.");
        }

        Task predecessor;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_queueLock)
        {
            ObjectDisposedException.ThrowIf(_stopping, this);
            cancellationToken.ThrowIfCancellationRequested();
            predecessor = _tail;
            _tail = gate.Task;
        }

        return RunQueuedAsync(predecessor, gate, transitionAction, skipAnimation, cancellationToken);
    }

    /// <inheritdoc />
    public Task StopAsync()
    {
        if (_inTransition.Value)
        {
            throw new InvalidOperationException("StopAsync cannot be called from inside an active scene transition callback.");
        }

        lock (_queueLock)
        {
            _stopping = true;
            _stopTask ??= CompleteStopAfterDrainAsync(_tail);
            return _stopTask;
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => new(StopAsync());

    private async Task CompleteStopAfterDrainAsync(Task pending)
    {
        // 脱离 _queueLock 后再发出停机取消信号，避免同步取消回调重入锁。
        await Task.Yield();
        try
        {
            await _stopCts.CancelAsync().ConfigureAwait(false);
        }
        finally
        {
            try
            {
                await pending.ConfigureAwait(false);
            }
            finally
            {
                _stopCts.Dispose();
            }
        }
    }

    private async Task<TResult> RunQueuedAsync<TResult>(
        Task predecessor,
        TaskCompletionSource gate,
        Func<CancellationToken, Task<TResult>> transitionAction,
        bool skipAnimation,
        CancellationToken cancellationToken)
    {
        var waitedForPredecessor = false;
        try
        {
            if (!predecessor.IsCompleted)
            {
                if (cancellationToken.CanBeCanceled)
                {
                    await predecessor.WaitAsync(cancellationToken).ConfigureAwait(true);
                }
                else
                {
                    await predecessor.ConfigureAwait(true);
                }
            }

            waitedForPredecessor = true;
            ObjectDisposedException.ThrowIf(_stopping, this);
            cancellationToken.ThrowIfCancellationRequested();

            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _stopCts.Token);
            var executionToken = linkedCts.Token;

            _isTransitioning = true;
            _inTransition.Value = true;
            try
            {
                if (skipAnimation || _defaultSkipAnimation || _curtain is null)
                {
                    return await InvokeOnHostAsync(() => transitionAction(executionToken), executionToken)
                        .ConfigureAwait(true);
                }

                return await RunWithCurtainAsync(transitionAction, executionToken).ConfigureAwait(true);
            }
            finally
            {
                _inTransition.Value = false;
                _isTransitioning = false;
            }
        }
        finally
        {
            if (waitedForPredecessor)
            {
                gate.TrySetResult();
            }
            else
            {
                // 等待期间被取消时，将前驱完成信号转发到当前栅栏，保证后续排队转场仍严格串行且不会卡死。
                _ = predecessor.ContinueWith(
                    static (_, state) => ((TaskCompletionSource)state!).TrySetResult(),
                    gate,
                    CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
            }
        }
    }

    private async Task<TResult> RunWithCurtainAsync<TResult>(
        Func<CancellationToken, Task<TResult>> transitionAction,
        CancellationToken cancellationToken)
    {
        await InvokeOnHostAsync(() => _curtain!.CloseAsync(cancellationToken), cancellationToken)
            .ConfigureAwait(true);

        ExceptionDispatchInfo? actionError = null;
        TResult result = default!;
        try
        {
            result = await InvokeOnHostAsync(() => transitionAction(cancellationToken), cancellationToken)
                .ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            actionError = ExceptionDispatchInfo.Capture(ex);
        }

        try
        {
            await InvokeOnHostAsync(() => _curtain!.OpenAsync(CancellationToken.None), CancellationToken.None)
                .ConfigureAwait(true);
        }
        catch (Exception openError)
        {
            _logger.LogError(openError, "Failed to open scene transition curtain.");
            if (actionError is not null)
            {
                throw new AggregateException(
                    "Scene transition action failed and opening the transition curtain also failed.",
                    actionError.SourceException,
                    openError);
            }

            throw;
        }

        actionError?.Throw();
        return result;
    }

    private Task InvokeOnHostAsync(Func<Task> action, CancellationToken cancellationToken)
    {
        return _dispatcher is null
            ? action()
            : _dispatcher.InvokeAsync(action, cancellationToken);
    }

    private async Task<TResult> InvokeOnHostAsync<TResult>(
        Func<Task<TResult>> action,
        CancellationToken cancellationToken)
    {
        if (_dispatcher is null)
        {
            return await action().ConfigureAwait(true);
        }

        TResult result = default!;
        await _dispatcher.InvokeAsync(async () =>
        {
            result = await action().ConfigureAwait(true);
        }, cancellationToken).ConfigureAwait(true);
        return result;
    }
}
