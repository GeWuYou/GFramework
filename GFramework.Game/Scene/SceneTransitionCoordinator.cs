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
///     所有转场调用通过内部 <see cref="SemaphoreSlim" /> 严格串行化，防止并发切场交错；
///     同时通过 <see cref="AsyncLocal{T}" /> 检测同链路重入调用并立即抛出 <see cref="InvalidOperationException" />，避免自锁死锁。
///     所有等待均保留调用方同步上下文（<c>ConfigureAwait(true)</c>）；若显式注入 <see cref="IGameDispatcher" />，
///     则闭幕、核心切换动作与开幕均经由该宿主调度器派发到拥有线程，确保 Godot 节点与转场动画不会脱离引擎主线程。
///     一旦帷幕闭幕成功，无论切换动作是否抛出异常，协调器均保证调用 <see cref="ISceneTransitionCurtain.OpenAsync" />，避免画面永久黑屏锁死。
///     调用方保留外部 <see cref="ISceneTransitionCurtain" /> 的所有权；<see cref="Dispose" /> 仅释放内部信号量。
/// </remarks>
/// <param name="curtain">可选的表现层转场帷幕；为 <see langword="null" /> 时所有转场直接执行核心动作。</param>
/// <param name="defaultSkipAnimation">是否默认跳过转场动画（适用于无头测试或冒烟会话）。</param>
/// <param name="logger">可选日志记录器。</param>
/// <param name="dispatcher">可选的宿主调度器，用于确保帷幕与切换动作在拥有线程上执行。</param>
public sealed class SceneTransitionCoordinator(
    ISceneTransitionCurtain? curtain = null,
    bool defaultSkipAnimation = false,
    ILogger? logger = null,
    IGameDispatcher? dispatcher = null) : ISceneTransitionCoordinator, IDisposable
{
    private readonly ISceneTransitionCurtain? _curtain = curtain;
    private readonly bool _defaultSkipAnimation = defaultSkipAnimation;
    private readonly ILogger _logger = logger ?? NullLogger<SceneTransitionCoordinator>.Instance;
    private readonly IGameDispatcher? _dispatcher = dispatcher;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly AsyncLocal<bool> _inTransition = new();
    private volatile bool _isTransitioning;
    private bool _disposed;

    /// <inheritdoc />
    public bool IsTransitioning => _isTransitioning;

    /// <inheritdoc />
    public async Task RunAsync(
        Func<CancellationToken, Task> transitionAction,
        bool skipAnimation = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transitionAction);
        _ = await RunAsync<object?>(
            async ct =>
            {
                await transitionAction(ct).ConfigureAwait(true);
                return null;
            },
            skipAnimation,
            cancellationToken).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public async Task<TResult> RunAsync<TResult>(
        Func<CancellationToken, Task<TResult>> transitionAction,
        bool skipAnimation = false,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(transitionAction);
        cancellationToken.ThrowIfCancellationRequested();

        if (_inTransition.Value)
        {
            throw new InvalidOperationException("Reentrant scene transition calls are not allowed inside an active transition callback.");
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(true);
        _isTransitioning = true;
        _inTransition.Value = true;
        try
        {
            if (skipAnimation || _defaultSkipAnimation || _curtain is null)
            {
                return await InvokeOnHostAsync(() => transitionAction(cancellationToken), cancellationToken)
                    .ConfigureAwait(true);
            }

            return await RunWithCurtainAsync(transitionAction, cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            _inTransition.Value = false;
            _isTransitioning = false;
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _gate.Dispose();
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
