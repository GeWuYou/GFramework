// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.ExceptionServices;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine.Instructions;

namespace GFramework.Core.Coroutine;

/// <summary>A live flow's explicit child-ownership boundary; do not retain it beyond the parent task's lifetime.</summary>
public sealed class CoroutineContext
{
    /// <summary>Binds a context before invoking the task factory.</summary>
    internal CoroutineContext(CoroutineScheduler scheduler, CoroutineHandle handle, CoroutineScope scope)
    {
        Scheduler = scheduler;
        Handle = handle;
        Scope = scope;
    }

    /// <summary>The driver which executes this flow.</summary>
    public CoroutineScheduler Scheduler
    {
        get;
    }
    /// <summary>The parent flow's identity.</summary>
    public CoroutineHandle Handle
    {
        get;
    }
    /// <summary>The lifetime container shared with descendants.</summary>
    public CoroutineScope Scope
    {
        get;
    }
    /// <summary>A lazily created token cancelled when the flow terminates unsuccessfully.</summary>
    public CancellationToken CancellationToken => Scheduler.GetContextCancellationToken(Handle);

    /// <summary>Adds an external lifetime to this flow. Callbacks only enqueue cancellation; disposal remains on the driver thread.</summary>
    /// <param name="cancellationToken">Additional lifetime token; registrations are released with the flow.</param>
    public void CancelWhen(CancellationToken cancellationToken) => Scheduler.RegisterContextCancellation(Handle, cancellationToken);

    /// <summary>Starts an owned child, inheriting phase and pause behavior unless explicitly changed.</summary>
    /// <param name="coroutine">Child iterator transferred to the scheduler.</param>
    /// <param name="tag">Optional child diagnostic label.</param>
    /// <param name="priority">Child priority.</param>
    /// <param name="group">Optional batch label.</param>
    /// <param name="cancellationToken">Additional external cancellation.</param>
    /// <param name="stage">Initial phase, defaulting to the parent's current phase.</param>
    /// <param name="ignorePause">Pause behavior, defaulting to the parent.</param>
    /// <param name="childFailurePolicy">Policy for the child's own descendants.</param>
    /// <returns>The owned child's identity.</returns>
    [SuppressMessage("Design", "CA1068:CancellationToken parameters must come last",
        Justification = "Preserve the published positional parameter order; reordering would break source and binary consumers.")]
    public CoroutineHandle RunChild(IEnumerator<IYieldInstruction>? coroutine, string? tag = null,
        CoroutinePriority priority = CoroutinePriority.Normal, string? group = null,
        CancellationToken cancellationToken = default, CoroutineExecutionStage? stage = null,
        bool? ignorePause = null, CoroutineFailurePolicy childFailurePolicy = CoroutineFailurePolicy.FailFast)
    {
        return Scheduler.StartChild(Handle, coroutine, factory: null, tag, priority, group, stage,
            ignorePause, childFailurePolicy, cancellationToken: cancellationToken);
    }

    /// <summary>Starts an owned child factory with access to its own context.</summary>
    /// <param name="factory">Factory executed on the driver thread.</param>
    /// <param name="tag">Optional diagnostic label.</param>
    /// <param name="priority">Child priority.</param>
    /// <param name="group">Optional batch label.</param>
    /// <param name="cancellationToken">Additional external cancellation.</param>
    /// <param name="stage">Initial phase, defaulting to the parent's current phase.</param>
    /// <param name="ignorePause">Pause behavior, defaulting to the parent.</param>
    /// <param name="childFailurePolicy">Policy for the child's descendants.</param>
    /// <returns>The owned child's identity.</returns>
    [SuppressMessage("Design", "CA1068:CancellationToken parameters must come last",
        Justification = "Preserve the published positional parameter order; reordering would break source and binary consumers.")]
    public CoroutineHandle RunChild(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, string? tag = null,
        CoroutinePriority priority = CoroutinePriority.Normal, string? group = null,
        CancellationToken cancellationToken = default, CoroutineExecutionStage? stage = null,
        bool? ignorePause = null, CoroutineFailurePolicy childFailurePolicy = CoroutineFailurePolicy.FailFast)
    {
        ArgumentNullException.ThrowIfNull(factory);
        return Scheduler.StartChild(Handle, coroutine: null, factory, tag, priority, group, stage,
            ignorePause, childFailurePolicy, cancellationToken: cancellationToken);
    }

    /// <summary>Starts an explicitly observed child, installing its result source before start-time callbacks can evict diagnostic history.</summary>
    /// <param name="coroutine">The child iterator whose ownership is transferred to the flow.</param>
    /// <param name="result">The retained outcome, independent of bounded diagnostic history.</param>
    /// <returns>The child identity, using the same default options as an ordinary child start.</returns>
    internal CoroutineHandle RunChildObserved(IEnumerator<IYieldInstruction> coroutine, out Task<CoroutineResult> result)
        => RunChildObserved(coroutine, raceGroup: null, out result);

    /// <summary>
    ///     启动显式观察结果的受管子协程，并可选绑定竞速组以在终结瞬间取消兄弟句柄。
    /// </summary>
    /// <param name="coroutine">所有权转移给父流程的子协程枚举器。</param>
    /// <param name="raceGroup">可选竞速组观察者。</param>
    /// <param name="result">不受有界诊断历史淘汰影响的终态结果任务。</param>
    /// <returns>子协程句柄。</returns>
    internal CoroutineHandle RunChildObserved(
        IEnumerator<IYieldInstruction> coroutine,
        CoroutineRaceGroup? raceGroup,
        out Task<CoroutineResult> result)
    {
        var source = new TaskCompletionSource<CoroutineResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        result = source.Task;
        return Scheduler.StartChild(Handle, coroutine, factory: null, tag: null, CoroutinePriority.Normal, group: null,
            stage: null, ignorePause: null, CoroutineFailurePolicy.FailFast, source, cancellationToken: CancellationToken,
            raceGroup: raceGroup);
    }

    /// <summary>Runs children concurrently, joining all results and propagating any failure after cleanup.</summary>
    /// <param name="coroutines">Iterators transferred to the parent flow.</param>
    /// <returns>An iterator to yield or compose inside this flow.</returns>
    public IEnumerator<IYieldInstruction> WhenAll(IEnumerable<IEnumerator<IYieldInstruction>> coroutines)
    {
        ArgumentNullException.ThrowIfNull(coroutines);
        return new CoroutineChildrenEnumerator(this, [.. coroutines]);
    }

    /// <summary>
    ///     并发竞速多个子协程；首个完成后立即取消其余败者，并传播胜者故障/取消及败者清理异常。
    /// </summary>
    /// <param name="coroutines">所有权转移给父流程的非空子协程枚举器集合。</param>
    /// <returns>可在父流程中让出或组合的竞速枚举器。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="coroutines" /> 为 <see langword="null" />。</exception>
    /// <exception cref="ArgumentException"><paramref name="coroutines" /> 为空或包含 <see langword="null" /> 项。</exception>
    public IEnumerator<IYieldInstruction> WhenAny(IEnumerable<IEnumerator<IYieldInstruction>> coroutines)
    {
        ArgumentNullException.ThrowIfNull(coroutines);
        return new CoroutineRaceEnumerator(this, [.. coroutines]);
    }

    /// <summary>
    ///     并发竞速多个子协程；首个完成后立即取消其余败者，并传播胜者故障/取消及败者清理异常。
    /// </summary>
    /// <param name="coroutines">所有权转移给父流程的非空子协程枚举器数组。</param>
    /// <returns>可在父流程中让出或组合的竞速枚举器。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="coroutines" /> 为 <see langword="null" />。</exception>
    /// <exception cref="ArgumentException"><paramref name="coroutines" /> 为空或包含 <see langword="null" /> 项。</exception>
    public IEnumerator<IYieldInstruction> WhenAny(params IEnumerator<IYieldInstruction>[] coroutines)
    {
        ArgumentNullException.ThrowIfNull(coroutines);
        return new CoroutineRaceEnumerator(this, coroutines);
    }

    /// <summary>
    ///     在指定超时窗口内运行子协程；若目标在启动阶段同步完成则优先判定成功，超时后取消目标并抛出 <see cref="TimeoutException" />。
    /// </summary>
    /// <param name="coroutine">要限制时长的子协程枚举器。</param>
    /// <param name="timeoutSeconds">有限且非负的超时秒数。</param>
    /// <param name="realtime">为 <see langword="true" /> 时使用真实时间计时，否则使用缩放时间计时。</param>
    /// <returns>受超时边界约束的枚举器。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="coroutine" /> 为 <see langword="null" />。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeoutSeconds" /> 为负数、无穷大或 <see cref="double.NaN" />。</exception>
    public IEnumerator<IYieldInstruction> WithTimeout(
        IEnumerator<IYieldInstruction> coroutine,
        double timeoutSeconds,
        bool realtime = false)
    {
        ArgumentNullException.ThrowIfNull(coroutine);
        ValidateTimeout(timeoutSeconds);
        return new CoroutineTimeoutEnumerator(
            this,
            coroutine,
            timeoutSeconds,
            realtime,
            throwOnTimeout: true,
            onTimeout: null);
    }

    /// <summary>
    ///     在指定超时窗口内尝试运行子协程；超时后取消目标并调用可选回调，不会使父流程因超时而故障。
    /// </summary>
    /// <param name="coroutine">要限制时长的子协程枚举器。</param>
    /// <param name="timeoutSeconds">有限且非负的超时秒数。</param>
    /// <param name="onTimeout">超时取消目标后执行的可选回调。</param>
    /// <param name="realtime">为 <see langword="true" /> 时使用真实时间计时，否则使用缩放时间计时。</param>
    /// <returns>受超时边界约束的枚举器。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="coroutine" /> 为 <see langword="null" />。</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="timeoutSeconds" /> 为负数、无穷大或 <see cref="double.NaN" />。</exception>
    public IEnumerator<IYieldInstruction> TryWithTimeout(
        IEnumerator<IYieldInstruction> coroutine,
        double timeoutSeconds,
        Action? onTimeout = null,
        bool realtime = false)
    {
        ArgumentNullException.ThrowIfNull(coroutine);
        ValidateTimeout(timeoutSeconds);
        return new CoroutineTimeoutEnumerator(
            this,
            coroutine,
            timeoutSeconds,
            realtime,
            throwOnTimeout: false,
            onTimeout);
    }

    private static void ValidateTimeout(double timeoutSeconds)
    {
        if (!double.IsFinite(timeoutSeconds) || timeoutSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(timeoutSeconds),
                "Timeout duration must be finite and nonnegative.");
        }
    }

    /// <summary>
    ///     将单个目标子协程与定时子协程组合为结构化超时边界，并保证未推进即释放时仍回收目标枚举器。
    /// </summary>
    private sealed class CoroutineTimeoutEnumerator(
        CoroutineContext context,
        IEnumerator<IYieldInstruction> target,
        double timeoutSeconds,
        bool realtime,
        bool throwOnTimeout,
        Action? onTimeout)
        : IEnumerator<IYieldInstruction>, ICoroutineCompletionStatusSource
    {
        private CoroutineContext? _context = context;
        private IEnumerator<IYieldInstruction>? _target = target;
        private CoroutineRaceGroup? _raceGroup;
        private CoroutineHandle _targetHandle;
        private Task<CoroutineResult>? _targetResult;
        private CoroutineHandle _timerHandle;
        private Task<CoroutineResult>? _timerResult;
        private WaitForAnyCoroutine? _waitAny;
        private IYieldInstruction? _current;
        private bool _started;
        private bool _completed;
        private bool _disposed;
        private CoroutineCompletionStatus _terminalStatus;

        /// <inheritdoc />
        public IYieldInstruction Current => _current!;

        /// <inheritdoc />
        object IEnumerator.Current => Current;

        /// <inheritdoc />
        CoroutineCompletionStatus ICoroutineCompletionStatusSource.CompletionStatus => _terminalStatus;

        /// <inheritdoc />
        public bool MoveNext()
        {
            if (_disposed)
            {
                return false;
            }

            try
            {
                if (!_started)
                {
                    _started = true;
                    return StartRace();
                }

                return FinishRace();
            }
            catch (Exception exception)
            {
                ExceptionDispatchInfo.Capture(DisposeAll(exception)!).Throw();
                return false;
            }
        }

        /// <inheritdoc />
        public void Reset() => throw new NotSupportedException("Owned timeout operations cannot be reset.");

        /// <inheritdoc />
        public void Dispose()
        {
            var exception = DisposeAll();
            if (exception != null)
            {
                ExceptionDispatchInfo.Capture(exception).Throw();
            }
        }

        private bool StartRace()
        {
            var owner = _context!;
            _raceGroup = new CoroutineRaceGroup(owner.Scheduler);
            _targetHandle = owner.RunChildObserved(_target!, _raceGroup, out _targetResult);
            _target = null;
            if (_raceGroup.IsSettled || _targetResult.IsCompleted)
            {
                // 若目标在启动阶段已同步终结，则优先按目标结果收尾，不再启动超时协程。
                HandleTargetCompleted();
                return false;
            }

            var timer = timeoutSeconds == 0
                ? ImmediateTimeout()
                : realtime
                    ? WaitRealtime(timeoutSeconds)
                    : WaitScaled(timeoutSeconds);
            _timerHandle = owner.RunChildObserved(timer, _raceGroup, out _timerResult);
            _waitAny = new WaitForAnyCoroutine(owner.Scheduler, [_targetHandle, _timerHandle]);
            _current = _waitAny;
            return true;
        }

        private bool FinishRace()
        {
            bool targetWon;
            if (_raceGroup is { IsSettled: true })
            {
                // 以竞速组记录的首个真实终结索引为准，避免 timeout == 0 预热取消目标后误判索引 0 胜出。
                targetWon = _raceGroup.WinnerIndex == 0;
            }
            else
            {
                targetWon = _waitAny is { CompletedIndex: 0 } || _targetResult is { IsCompleted: true };
            }

            if (targetWon)
            {
                HandleTargetCompleted();
                return false;
            }

            HandleTimeout();
            return false;
        }

        private void HandleTargetCompleted()
        {
            var result = _raceGroup is { IsSettled: true, WinnerIndex: 0 }
                ? _raceGroup.WinnerResult
                : _targetResult!.GetAwaiter().GetResult();
            switch (result.Status)
            {
                case CoroutineCompletionStatus.Completed:
                    _completed = true;
                    _terminalStatus = CoroutineCompletionStatus.Completed;
                    var cleanupError = DisposeAll();
                    if (cleanupError != null)
                    {
                        _terminalStatus = CoroutineCompletionStatus.Faulted;
                        ExceptionDispatchInfo.Capture(cleanupError).Throw();
                    }

                    break;

                case CoroutineCompletionStatus.Faulted:
                    _terminalStatus = CoroutineCompletionStatus.Faulted;
                    var fault = result.Exception
                        ?? new InvalidOperationException("A timed coroutine failed without retaining an exception.");
                    ExceptionDispatchInfo.Capture(DisposeAll(fault)!).Throw();
                    break;

                case CoroutineCompletionStatus.Cancelled:
                    _terminalStatus = CoroutineCompletionStatus.Cancelled;
                    ExceptionDispatchInfo.Capture(
                        DisposeAll(new OperationCanceledException("The timed coroutine was cancelled."))!).Throw();
                    break;

                default:
                    _terminalStatus = result.Status;
                    var defaultCleanupError = DisposeAll();
                    if (defaultCleanupError != null)
                    {
                        _terminalStatus = CoroutineCompletionStatus.Faulted;
                        ExceptionDispatchInfo.Capture(defaultCleanupError).Throw();
                    }

                    break;
            }
        }

        private void HandleTimeout()
        {
            var timeoutException = throwOnTimeout
                ? new TimeoutException(
                    string.Create(CultureInfo.InvariantCulture, $"Coroutine timed out after {timeoutSeconds} seconds."))
                : null;
            _terminalStatus = timeoutException != null
                ? CoroutineCompletionStatus.Faulted
                : CoroutineCompletionStatus.Completed;

            var error = DisposeAll(timeoutException);
            if (!throwOnTimeout && onTimeout != null)
            {
                try
                {
                    onTimeout();
                }
                catch (Exception callbackException)
                {
                    _terminalStatus = CoroutineCompletionStatus.Faulted;
                    error = error == null
                        ? callbackException
                        : new AggregateException(error, callbackException);
                }
            }

            if (error != null)
            {
                ExceptionDispatchInfo.Capture(error).Throw();
            }
        }

        private Exception? DisposeAll(Exception? primaryException = null)
        {
            if (_disposed)
            {
                return primaryException;
            }

            _disposed = true;
            _current = null;
            _waitAny = null;
            List<Exception>? failures = primaryException == null ? null : [primaryException];
            var pending = _target;
            _target = null;
            try
            {
                pending?.Dispose();
            }
            catch (Exception exception)
            {
                _terminalStatus = CoroutineCompletionStatus.Faulted;
                (failures ??= []).Add(exception);
            }

            var scheduler = _context!.Scheduler;
            var targetKilledByRace = _raceGroup?.WasKilledByRace(0) == true;
            var timerKilledByRace = _raceGroup?.WasKilledByRace(1) == true;
            if (!_completed)
            {
                KillAndCollect(scheduler, _targetHandle, _targetResult, targetKilledByRace, ref failures);
            }

            KillAndCollect(scheduler, _timerHandle, _timerResult, timerKilledByRace, ref failures);
            _targetHandle = default;
            _timerHandle = default;
            _targetResult = null;
            _timerResult = null;
            _raceGroup = null;
            _context = null;
            return failures switch
            {
                null => null,
                { Count: 1 } => failures[0],
                _ => new AggregateException(failures),
            };
        }

        private void KillAndCollect(
            CoroutineScheduler scheduler,
            CoroutineHandle handle,
            Task<CoroutineResult>? retainedResult,
            bool killedByRace,
            ref List<Exception>? failures)
        {
            if (!handle.IsValid)
            {
                return;
            }

            if (scheduler.IsCoroutineAlive(handle))
            {
                scheduler.Kill(handle);
                CollectRetainedFailure(retainedResult, ref failures);
            }
            else if (killedByRace)
            {
                CollectRetainedFailure(retainedResult, ref failures);
            }
        }

        private void CollectRetainedFailure(Task<CoroutineResult>? retainedResult, ref List<Exception>? failures)
        {
            if (retainedResult is { IsCompleted: true }
                && retainedResult.GetAwaiter().GetResult().Exception is { } cleanupException)
            {
                _terminalStatus = CoroutineCompletionStatus.Faulted;
                (failures ??= []).Add(cleanupException);
            }
        }

        private static IEnumerator<IYieldInstruction> ImmediateTimeout()
        {
            // timeoutSeconds == 0 时在预热队列紧跟目标之后同步完成：目标同步完成则成功，目标挂起则立即超时。
            yield break;
        }

        private static IEnumerator<IYieldInstruction> WaitScaled(double seconds)
        {
            yield return new Delay(seconds);
        }

        private static IEnumerator<IYieldInstruction> WaitRealtime(double seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
        }
    }
}
