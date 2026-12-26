// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Concurrent;
using System.Threading;

namespace GFramework.Networking.Steam.Lobby;

/// <summary>
///     维护 Steamworks 原生调用的主线程亲和性调度器：在已绑定的 Steam 主线程上直接执行清理逻辑，
///     在后台线程池线程恢复时将原生清理动作入队，等待主线程 <see cref="SteamworksPlatform.RunCallbacks" /> 或
///     <see cref="SteamworksPlatform.Shutdown" /> 泵取执行。
/// </summary>
internal sealed class SteamMainThreadDispatcher
{
    private readonly ConcurrentQueue<Action> _pendingActions = new();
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
    ///     清空队列并解除主线程绑定，通常在 <see cref="SteamworksPlatform.Shutdown" /> 结束阶段调用。
    /// </summary>
    internal void Reset()
    {
        Volatile.Write(ref _ownerThreadId, 0);
        while (_pendingActions.TryDequeue(out _))
        {
        }
    }
}
