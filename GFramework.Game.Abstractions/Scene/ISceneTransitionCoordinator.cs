// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Game.Abstractions.Scene;

/// <summary>
///     协调跨层切换操作（如同时清理或替换 UI、切换 BGM 与替换游戏场景），
///     在单一串行转场帷幕内原子执行，并支持在冒烟或无头模式下零延时直通。
/// </summary>
public interface ISceneTransitionCoordinator : IAsyncDisposable
{
    /// <summary>
    ///     获取一个值，指示当前是否有协调转场正在执行。
    /// </summary>
    bool IsTransitioning
    {
        get;
    }

    /// <summary>
    ///     当转场活动状态发生变化时触发（进入转场时为 <see langword="true" />，退出转场时为 <see langword="false" />），
    ///     即使本次调用跳过帷幕动画（<c>skipAnimation == true</c>）也会成对触发。
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "MA0046:Use EventHandler<T> to declare events",
        Justification = "Explicit boolean transition callback contract exposed for lightweight transition state observers.")]
    event Action<bool>? TransitioningChanged
    {
        add
        {
        }
        remove
        {
        }
    }

    /// <summary>
    ///     在可选的闭幕/开幕帷幕包裹下串行执行一次跨层切换动作。
    /// </summary>
    /// <param name="transitionAction">在闭幕后执行的核心切换逻辑。</param>
    /// <param name="skipAnimation">为 <see langword="true" /> 时跳过帷幕动画并直接执行核心动作。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>切换与开幕全部完成后的异步任务。</returns>
    Task RunAsync(
        Func<CancellationToken, Task> transitionAction,
        bool skipAnimation = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     在可选的闭幕/开幕帷幕包裹下串行执行一次带返回值的跨层切换动作。
    /// </summary>
    /// <typeparam name="TResult">切换动作的结果类型。</typeparam>
    /// <param name="transitionAction">在闭幕后执行并返回结果的核心切换逻辑。</param>
    /// <param name="skipAnimation">为 <see langword="true" /> 时跳过帷幕动画并直接执行核心动作。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>核心切换动作的返回值。</returns>
    Task<TResult> RunAsync<TResult>(
        Func<CancellationToken, Task<TResult>> transitionAction,
        bool skipAnimation = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     立即关闭新转场准入，向当前进行中的转场发送停机取消信号并等待其完整收尾（包含已闭幕帷幕的开幕恢复）。
    /// </summary>
    /// <remarks>
    ///     在 <see cref="StopAsync" /> 调用之后提交的新转场，以及在调用前已排队但尚未开始执行的转场，
    ///     均会抛出 <see cref="ObjectDisposedException" /> 而不会启动其核心切换逻辑；
    ///     仅当前已进入执行阶段的在途转场会收到取消通知并被等待至收尾完成。
    /// </remarks>
    /// <returns>所有停止调用共享的同一完成任务。</returns>
    Task StopAsync();
}
