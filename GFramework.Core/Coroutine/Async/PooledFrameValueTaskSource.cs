// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading.Tasks.Sources;
using GFramework.Core.Abstractions.Coroutine;

namespace GFramework.Core.Coroutine.Async;

/// <summary>
///     面向单驱动线程协程调度器的可池化 <see cref="IValueTaskSource" /> 等待器，
///     支持帧数、缩放/真实时间延迟与谓词等待，在稳态循环下避免 <see cref="TaskCompletionSource" /> 与状态机分配。
/// </summary>
/// <remarks>
///     <see cref="ManualResetValueTaskSourceCore{TResult}.Version" /> 作为 <see cref="ValueTask" /> 令牌守卫，
///     <see cref="Generation" /> 防止已回收实例被旧取消回调或定时器堆墓碑条目误操作。
///     所有完成回调均在驱动线程内联执行（<see cref="ManualResetValueTaskSourceCore{TResult}.RunContinuationsAsynchronously" /> 为 <see langword="false" />）。
/// </remarks>
internal sealed class PooledFrameValueTaskSource : IValueTaskSource
{
    /// <summary>描述当前等待器所驱动的异步等待模式。</summary>
    internal enum WaitKind
    {
        /// <summary>等待指定数量的阶段推进帧。</summary>
        Frames = 0,

        /// <summary>等待缩放或真实单调时钟到达目标唤醒时刻。</summary>
        Delay = 1,

        /// <summary>每帧评估谓词直到返回 <see langword="true" />。</summary>
        Predicate = 2,
    }

    private ManualResetValueTaskSourceCore<bool> _core;
    private CoroutineScheduler? _owner;
    private int _returnedToPool;

    /// <summary>获取或设置侵入式等待队列的前驱指针。</summary>
    internal PooledFrameValueTaskSource? Prev;

    /// <summary>获取或设置侵入式等待队列的后继指针。</summary>
    internal PooledFrameValueTaskSource? Next;

    /// <summary>指示该等待器当前是否挂接在帧或谓词侵入式队列中。</summary>
    internal bool InQueue;

    /// <summary>指示该等待器当前是否在异步定时器堆中占有一条有效计数。</summary>
    internal bool TimerQueued;

    /// <summary>指示该等待器是否属于调度器当前推进的宿主阶段。</summary>
    internal CoroutineExecutionStage Stage;

    /// <summary>指示宿主暂停时是否仍推进该等待器。</summary>
    internal bool IgnorePause;

    /// <summary>指示延迟等待是否使用真实时间时钟。</summary>
    internal bool Realtime;

    /// <summary>获取或设置当前等待类型。</summary>
    internal WaitKind Kind;

    /// <summary>剩余等待帧数（用于 <see cref="WaitKind.Frames" />）。</summary>
    internal int RemainingFrames;

    /// <summary>目标唤醒时间戳（用于 <see cref="WaitKind.Delay" />）。</summary>
    internal double WakeTime;

    /// <summary>当前等待器的代际编号，用于隔离过期取消与堆墓碑。</summary>
    internal int Generation;

    /// <summary>在驱动线程推进中创建该等待器时的 tick 编号，防止同帧被提前消费。</summary>
    internal ulong EnrolledTickId;

    /// <summary>用于 <see cref="WaitKind.Predicate" /> 的轮询条件。</summary>
    internal Func<bool>? Predicate;

    /// <summary>外部取消令牌。</summary>
    internal CancellationToken CancellationToken;

    /// <summary>外部取消令牌注册句柄。</summary>
    internal CancellationTokenRegistration CancellationRegistration;

    /// <summary>指示该等待器是否已经向 <see cref="_core" /> 交付了终态。</summary>
    internal bool Completed;

    /// <summary>指示该等待器是否已脱离所有调度器队列与定时器堆。</summary>
    internal bool Detached;

    /// <summary>
    ///     获取与当前代际关联的 <see cref="ValueTask" /> 令牌。
    /// </summary>
    internal short Token => _core.Version;

    /// <summary>
    ///     将池化等待器初始化为新的等待请求。
    /// </summary>
    /// <param name="owner">拥有该等待器的调度器。</param>
    /// <param name="stage">目标宿主阶段。</param>
    /// <param name="ignorePause">是否在暂停时继续推进。</param>
    /// <param name="realtime">延迟模式是否使用真实时钟。</param>
    /// <param name="kind">等待模式。</param>
    /// <param name="remainingFrames">剩余等待帧数。</param>
    /// <param name="wakeTime">延迟唤醒时刻。</param>
    /// <param name="predicate">谓词回调。</param>
    /// <param name="cancellationToken">关联取消令牌。</param>
    internal void Initialize(
        CoroutineScheduler owner,
        CoroutineExecutionStage stage,
        bool ignorePause,
        bool realtime,
        WaitKind kind,
        int remainingFrames,
        double wakeTime,
        Func<bool>? predicate,
        CancellationToken cancellationToken)
    {
        _core.RunContinuationsAsynchronously = false;
        _owner = owner;
        Stage = stage;
        IgnorePause = ignorePause;
        Realtime = realtime;
        Kind = kind;
        RemainingFrames = remainingFrames;
        WakeTime = wakeTime;
        Predicate = predicate;
        CancellationToken = cancellationToken;
        Completed = false;
        Detached = false;
        _returnedToPool = 0;
        EnrolledTickId = 0;
        Generation = unchecked(Generation + 1);
        if (Generation == 0)
        {
            Generation = 1;
        }
    }

    /// <summary>
    ///     释放取消注册并清空所有引用字段，准备在 <see cref="GetResult" /> 后回池复用。
    /// </summary>
    internal void ReleaseRegistration()
    {
        var registration = CancellationRegistration;
        CancellationRegistration = default;
        registration.Dispose();
    }

    /// <summary>
    ///     在驱动线程上以成功状态完成该等待器。
    /// </summary>
    internal void TrySetCompleted()
    {
        if (Completed)
        {
            return;
        }

        Completed = true;
        ReleaseRegistration();
        _core.SetResult(result: true);
    }

    /// <summary>
    ///     在驱动线程上以取消状态完成该等待器。
    /// </summary>
    /// <param name="cancellationToken">导致取消的令牌。</param>
    internal void TrySetCanceled(CancellationToken cancellationToken)
    {
        if (Completed)
        {
            return;
        }

        Completed = true;
        ReleaseRegistration();
        _core.SetException(cancellationToken.CanBeCanceled
            ? new OperationCanceledException(cancellationToken)
            : new OperationCanceledException("The coroutine frame wait was cancelled."));
    }

    /// <summary>
    ///     在驱动线程上以异常状态完成该等待器。
    /// </summary>
    /// <param name="exception">要传播的异常。</param>
    internal void TrySetException(Exception exception)
    {
        if (Completed)
        {
            return;
        }

        Completed = true;
        ReleaseRegistration();
        _core.SetException(exception);
    }

    /// <inheritdoc />
    public void GetResult(short token)
    {
        // Only reset and recycle after a valid terminal consumption.
        // Calling GetResult with a stale/mismatched token or while Pending must fail without touching live/pooled state.
        if (token != _core.Version || _core.GetStatus(token) == ValueTaskSourceStatus.Pending)
        {
            _ = _core.GetResult(token);
            return;
        }

        var owner = _owner;
        try
        {
            _ = _core.GetResult(token);
        }
        finally
        {
            if (Interlocked.Exchange(ref _returnedToPool, 1) == 0)
            {
                ResetForPool();
                owner?.ReturnAsyncWaiter(this);
            }
        }
    }

    /// <inheritdoc />
    public ValueTaskSourceStatus GetStatus(short token) => _core.GetStatus(token);

    /// <inheritdoc />
    public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags)
        => _core.OnCompleted(continuation, state, token, flags);

    /// <summary>
    ///     重置内核并清空全部引用字段，确保回池后不持有外部对象或委托。
    /// </summary>
    private void ResetForPool()
    {
        ReleaseRegistration();
        _core.Reset();
        _owner = null;
        Prev = null;
        Next = null;
        InQueue = false;
        TimerQueued = false;
        Predicate = null;
        CancellationToken = default;
        RemainingFrames = 0;
        WakeTime = 0;
        IgnorePause = false;
        Realtime = false;
        Completed = false;
        Detached = true;
        EnrolledTickId = 0;
    }
}
