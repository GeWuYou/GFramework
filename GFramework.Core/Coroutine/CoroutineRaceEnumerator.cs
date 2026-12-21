// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Runtime.ExceptionServices;
using GFramework.Core.Abstractions.Coroutine;
using GFramework.Core.Coroutine.Instructions;

namespace GFramework.Core.Coroutine;

/// <summary>
///     拥有并发竞速子协程输入直至转移给调度器（含首次推进前释放），并在首个子协程完成后取消全部其余败者。
/// </summary>
internal sealed class CoroutineRaceEnumerator : IEnumerator<IYieldInstruction>, ICoroutineCompletionStatusSource
{
    private CoroutineContext? _context;
    private readonly IEnumerator<IYieldInstruction>?[] _pending;
    private readonly List<CoroutineHandle> _handles = [];
    private readonly List<Task<CoroutineResult>> _retainedResults = [];
    private WaitForAnyCoroutine? _waitAny;
    private IYieldInstruction? _current;
    private int _winnerIndex = -1;
    private bool _started;
    private bool _completed;
    private bool _disposed;
    private CoroutineCompletionStatus _terminalStatus;

    /// <summary>
    ///     在接管所有权前校验竞速列表非空且不包含 <see langword="null" /> 项。
    /// </summary>
    /// <param name="context">父流程上下文。</param>
    /// <param name="coroutines">要竞速的子协程枚举器集合。</param>
    internal CoroutineRaceEnumerator(CoroutineContext context, IReadOnlyList<IEnumerator<IYieldInstruction>> coroutines)
    {
        _context = context;
        if (coroutines.Count == 0)
        {
            throw new ArgumentException("At least one child coroutine is required.", nameof(coroutines));
        }

        for (var i = 0; i < coroutines.Count; i++)
        {
            if (coroutines[i] == null)
            {
                throw new ArgumentException("Child coroutine entries must not be null.", nameof(coroutines));
            }
        }

        _pending = [.. coroutines.Cast<IEnumerator<IYieldInstruction>?>()];
    }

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
                var syncWinner = StartChildren();
                if (syncWinner >= 0)
                {
                    FinishWinner(syncWinner);
                    return false;
                }

                _waitAny = new WaitForAnyCoroutine(_context!.Scheduler, _handles);
                _current = _waitAny;
                return true;
            }

            var winnerIndex = ResolveWinnerIndex();
            FinishWinner(winnerIndex);
            return false;
        }
        catch (Exception exception)
        {
            ExceptionDispatchInfo.Capture(DisposeAll(exception)!).Throw();
            return false;
        }
    }

    /// <inheritdoc />
    public void Reset() => throw new NotSupportedException("Owned race operations cannot be reset.");

    /// <summary>
    ///     释放未启动的输入枚举器，并在提前终止或失败时取消尚未完成的子协程。
    /// </summary>
    public void Dispose()
    {
        var exception = DisposeAll();
        if (exception != null)
        {
            ExceptionDispatchInfo.Capture(exception).Throw();
        }
    }

    private int StartChildren()
    {
        var context = _context!;
        for (var index = 0; index < _pending.Length; index++)
        {
            var handle = context.RunChildObserved(_pending[index]!, out var result);
            _pending[index] = null;
            _handles.Add(handle);
            _retainedResults.Add(result);
            if (result.IsCompleted)
            {
                // 若子协程在预热阶段已同步终结，则立即判定胜出，未启动枚举器交由 DisposeAll 释放。
                return index;
            }
        }

        return -1;
    }

    private int ResolveWinnerIndex()
    {
        if (_waitAny is { CompletedIndex: >= 0 })
        {
            return _waitAny.CompletedIndex;
        }

        for (var i = 0; i < _retainedResults.Count; i++)
        {
            if (_retainedResults[i].IsCompleted)
            {
                return i;
            }
        }

        throw new InvalidOperationException("Race resumed before any child coroutine completed.");
    }

    private void FinishWinner(int winnerIndex)
    {
        _winnerIndex = winnerIndex;
        var winnerResult = _retainedResults[winnerIndex].GetAwaiter().GetResult();
        switch (winnerResult.Status)
        {
            case CoroutineCompletionStatus.Completed:
                _completed = true;
                _terminalStatus = CoroutineCompletionStatus.Completed;
                var cleanupError = DisposeAll();
                if (cleanupError != null)
                {
                    ExceptionDispatchInfo.Capture(cleanupError).Throw();
                }

                break;

            case CoroutineCompletionStatus.Faulted:
                _terminalStatus = CoroutineCompletionStatus.Faulted;
                var fault = winnerResult.Exception
                    ?? new InvalidOperationException("A raced coroutine failed without retaining an exception.");
                ExceptionDispatchInfo.Capture(DisposeAll(fault)!).Throw();
                break;

            case CoroutineCompletionStatus.Cancelled:
                _terminalStatus = CoroutineCompletionStatus.Cancelled;
                ExceptionDispatchInfo.Capture(
                    DisposeAll(new OperationCanceledException("The winning coroutine was cancelled."))!).Throw();
                break;

            default:
                _terminalStatus = winnerResult.Status;
                DisposeAll();
                break;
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
        for (var index = 0; index < _pending.Length; index++)
        {
            var pending = _pending[index];
            _pending[index] = null;
            try
            {
                pending?.Dispose();
            }
            catch (Exception exception)
            {
                _terminalStatus = CoroutineCompletionStatus.Faulted;
                (failures ??= []).Add(exception);
            }
        }

        CancelRemainingChildren(ref failures);
        _retainedResults.Clear();
        _handles.Clear();
        _context = null;
        return failures switch
        {
            null => null,
            { Count: 1 } => failures[0],
            _ => new AggregateException(failures),
        };
    }

    private void CancelRemainingChildren(ref List<Exception>? failures)
    {
        var context = _context!;
        for (var index = 0; index < _handles.Count; index++)
        {
            if (_completed && index == _winnerIndex)
            {
                continue;
            }

            var handle = _handles[index];
            if (!context.Scheduler.IsCoroutineAlive(handle))
            {
                continue;
            }

            // 仅收集本次取消败者所新产生的清理异常，避免重复传播已由胜者路径上报的故障。
            context.Scheduler.Kill(handle);
            if (context.Scheduler.TryGetResult(handle, out var result) && result.Exception != null)
            {
                _terminalStatus = CoroutineCompletionStatus.Faulted;
                (failures ??= []).Add(result.Exception);
            }
        }
    }
}
