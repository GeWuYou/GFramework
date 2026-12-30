// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading.Channels;
using GFramework.Game.Abstractions.Data;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace GFramework.Game.Data;

/// <summary>
///     单通道、最新快照优先（latest-wins）的后台文档合并写入器。
/// </summary>
/// <typeparam name="T">待持久化的文档快照类型。</typeparam>
/// <remarks>
///     当业务侧高频提交文档状态（例如连续属性变化或高频自动存档）时，本类将尚未开始落盘的中间快照自动合并为最新一份，
///     仅由单一后台工作者串行执行写入，确保不丢失最终状态且避免并发写盘抖动。
///     <para>
///         生命周期与线程安全：所有公共成员均线程安全；调用 <see cref="FlushPendingWritesAsync" /> 可等待截至调用时刻所有已入队快照完成写入；
///         <see cref="DisposeAsync" /> 会优雅排空最后一份待写快照后再结束后台任务；同步 <see cref="Dispose" /> 会取消后台写入并不阻塞调用线程。
///     </para>
/// </remarks>
public sealed class CoalescingDocumentWriter<T> : IAsyncDisposable, IDisposable
{
    private readonly Func<T, CancellationToken, Task> _writeAsync;
    private readonly Action<Exception>? _onWriteError;
    private readonly ILogger _logger;
    private readonly System.Threading.Lock _sync = new();
    private readonly Channel<byte> _signalChannel;
    private readonly CancellationTokenSource _workerCts = new();
    private readonly List<FlushWaiter> _flushWaiters = [];

    private Task? _workerTask;
    private T _pendingDocument = default!;
    private bool _hasPending;
    private long _enqueuedSequence;
    private long _pendingSequence;
    private long _completedSequence;
    private Exception? _lastError;
    private Exception? _unobservedError;
    private int _ctsUseCount = 1;
    private bool _disposed;

    /// <summary>
    ///     使用异步写入委托初始化合并写入器。
    /// </summary>
    /// <param name="writeAsync">执行单次文档持久化的异步委托。</param>
    /// <param name="onWriteError">可选的后台写入异常回调（在锁外触发，其内部异常不会中断后台工作循环）。</param>
    /// <param name="logger">可选日志记录器，用于记录写入或回调异常警告。</param>
    /// <exception cref="ArgumentNullException"><paramref name="writeAsync" /> 为 <see langword="null" /> 时抛出。</exception>
    public CoalescingDocumentWriter(
        Func<T, CancellationToken, Task> writeAsync,
        Action<Exception>? onWriteError = null,
        ILogger? logger = null)
    {
        _writeAsync = writeAsync ?? throw new ArgumentNullException(nameof(writeAsync));
        _onWriteError = onWriteError;
        _logger = logger ?? NullLogger<CoalescingDocumentWriter<T>>.Instance;
        _signalChannel = Channel.CreateBounded<byte>(new BoundedChannelOptions(1)
        {
            FullMode = BoundedChannelFullMode.DropWrite,
            SingleReader = true,
            SingleWriter = false,
        });
    }

    /// <summary>
    ///     获取累计已入队的文档写入请求总数（包含被合并跳过的中间快照）。
    /// </summary>
    public long EnqueuedCount
    {
        get
        {
            lock (_sync)
            {
                return _enqueuedSequence;
            }
        }
    }

    /// <summary>
    ///     获取已完成持久化或已被后续快照覆盖完成的最大序号。
    /// </summary>
    public long CompletedCount
    {
        get
        {
            lock (_sync)
            {
                return _completedSequence;
            }
        }
    }

    /// <summary>
    ///     获取当前是否存在尚未完成落盘的入队写入。
    /// </summary>
    public bool HasPendingWrites
    {
        get
        {
            lock (_sync)
            {
                return _enqueuedSequence > _completedSequence;
            }
        }
    }

    /// <summary>
    ///     获取最近一次后台写入失败时捕获的异常；若后续写入成功则返回 <see langword="null" />。
    /// </summary>
    public Exception? LastError
    {
        get
        {
            lock (_sync)
            {
                return _lastError;
            }
        }
    }

    /// <summary>
    ///     非阻塞入队一份文档快照；若存在尚未开始写入的较旧快照则以最新快照直接覆盖合并。
    /// </summary>
    /// <param name="document">待写入的不可变或独立文档快照。</param>
    /// <exception cref="ArgumentNullException"><paramref name="document" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ObjectDisposedException">写入器已释放时抛出。</exception>
    public void Enqueue(T document)
    {
        if (document is null)
        {
            throw new ArgumentNullException(nameof(document));
        }

        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            _enqueuedSequence++;
            _pendingDocument = document;
            _pendingSequence = _enqueuedSequence;
            _hasPending = true;
            // 显式传入 CancellationToken.None（禁止传入 _workerCts.Token），避免同步 Dispose 在工作者尚未启动前直接取消任务而跳过 finally 结算等待者。
            _workerTask ??= Task.Run(RunWorkerAsync, CancellationToken.None);
            _signalChannel.Writer.TryWrite(0);
        }
    }

    /// <summary>
    ///     <see cref="Enqueue(T)" /> 的显式别名：非阻塞入队文档快照并合并未落盘的较旧版本。
    /// </summary>
    /// <param name="document">待写入的文档快照。</param>
    /// <exception cref="ArgumentNullException"><paramref name="document" /> 为 <see langword="null" /> 时抛出。</exception>
    /// <exception cref="ObjectDisposedException">写入器已释放时抛出。</exception>
    public void EnqueueWrite(T document) => Enqueue(document);

    /// <summary>
    ///     异步等待截至调用时刻已入队的所有写入全部完成；若对应写入失败则向调用方传播失败异常。
    /// </summary>
    /// <param name="cancellationToken">仅取消当前等待者的取消令牌，不会中断后台写入任务本身。</param>
    /// <returns>在目标序号完成写入后完成的异步任务。</returns>
    /// <exception cref="ObjectDisposedException">写入器已释放时抛出。</exception>
    public Task FlushPendingWritesAsync(CancellationToken cancellationToken = default)
    {
        FlushWaiter? waiter;
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            cancellationToken.ThrowIfCancellationRequested();

            if (_completedSequence >= _enqueuedSequence)
            {
                if (_unobservedError is not null)
                {
                    var error = _unobservedError;
                    _unobservedError = null;
                    return Task.FromException(error);
                }

                return Task.CompletedTask;
            }

            waiter = new FlushWaiter(_enqueuedSequence);
            _flushWaiters.Add(waiter);
        }

        return WaitForFlushAsync(waiter, cancellationToken);
    }

    /// <summary>
    ///     优雅关闭写入器：拒绝新入队请求，等待后台工作者排空最后一份待写快照并释放内部资源。
    /// </summary>
    /// <returns>在后台工作者完全退出后完成的异步释放任务。</returns>
    public async ValueTask DisposeAsync()
    {
        Task? workerToAwait;
        bool alreadyDisposed;
        lock (_sync)
        {
            alreadyDisposed = _disposed;
            if (!_disposed)
            {
                _disposed = true;
                _signalChannel.Writer.TryComplete();
            }

            workerToAwait = _workerTask;
        }

        if (workerToAwait is not null)
        {
            await workerToAwait.ConfigureAwait(false);
        }
        else if (!alreadyDisposed)
        {
            ReleaseCancellationSourceOnce();
        }

        Exception? unobservedError = null;
        lock (_sync)
        {
            if (_onWriteError is null && _unobservedError is not null)
            {
                unobservedError = _unobservedError;
                _unobservedError = null;
            }
        }

        if (unobservedError is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(unobservedError).Throw();
        }
    }

    /// <summary>
    ///     同步释放写入器：立即关闭写入通道并请求取消正在执行的后台写入，避免在具备同步上下文的线程上阻塞死锁。
    /// </summary>
    public void Dispose()
    {
        bool hadWorker;
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            hadWorker = _workerTask is not null;
            _signalChannel.Writer.TryComplete();
        }

        if (!hadWorker)
        {
            ReleaseCancellationSourceOnce();
            return;
        }

        if (TryAddCancellationSourceUser())
        {
            try
            {
                _workerCts.Cancel();
            }
            finally
            {
                ReleaseCancellationSourceOnce();
            }
        }
    }

    private async Task WaitForFlushAsync(FlushWaiter waiter, CancellationToken cancellationToken)
    {
        if (!cancellationToken.CanBeCanceled)
        {
            await waiter.Completion.Task.ConfigureAwait(false);
            return;
        }

        var registration = cancellationToken.Register(
            static state =>
            {
                var (owner, targetWaiter, token) = ((CoalescingDocumentWriter<T>, FlushWaiter, CancellationToken))state!;
                owner.CancelWaiter(targetWaiter, token);
            },
            (this, waiter, cancellationToken));

        await using (registration.ConfigureAwait(false))
        {
            await waiter.Completion.Task.ConfigureAwait(false);
        }
    }

    private void CancelWaiter(FlushWaiter waiter, CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            _flushWaiters.Remove(waiter);
        }

        waiter.Completion.TrySetCanceled(cancellationToken);
    }

    private async Task RunWorkerAsync()
    {
        try
        {
            var reader = _signalChannel.Reader;
            while (await reader.WaitToReadAsync(_workerCts.Token).ConfigureAwait(false))
            {
                while (reader.TryRead(out _))
                {
                }

                await DrainPendingAsync().ConfigureAwait(false);
            }

            if (!_workerCts.IsCancellationRequested)
            {
                await DrainPendingAsync().ConfigureAwait(false);
            }
        }
        finally
        {
            CompleteRemainingWaitersOnShutdown();
            ReleaseCancellationSourceOnce();
        }
    }

    private async Task DrainPendingAsync()
    {
        while (true)
        {
            T document;
            long sequence;
            lock (_sync)
            {
                if (!_hasPending || _workerCts.IsCancellationRequested)
                {
                    return;
                }

                document = _pendingDocument;
                sequence = _pendingSequence;
                _hasPending = false;
                _pendingDocument = default!;
            }

            Exception? writeError = null;
            try
            {
                await _writeAsync(document, _workerCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (_workerCts.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                writeError = ex;
            }

            if (writeError is not null)
            {
                NotifyWriteError(writeError);
            }

            CompleteSequence(sequence, writeError);
        }
    }

    private void NotifyWriteError(Exception error)
    {
        _logger.LogWarning(error, "Background coalescing document write failed.");
        if (_onWriteError is null)
        {
            return;
        }

        try
        {
            _onWriteError(error);
        }
        catch (Exception callbackEx)
        {
            _logger.LogWarning(callbackEx, "CoalescingDocumentWriter error callback threw an exception.");
        }
    }

    private void CompleteSequence(long sequence, Exception? error)
    {
        List<FlushWaiter>? readyWaiters = null;
        lock (_sync)
        {
            if (sequence > _completedSequence)
            {
                _completedSequence = sequence;
            }

            if (error is null)
            {
                _lastError = null;
                _unobservedError = null;
            }
            else
            {
                _lastError = error;
                _unobservedError = error;
            }

            for (var i = _flushWaiters.Count - 1; i >= 0; i--)
            {
                var waiter = _flushWaiters[i];
                if (waiter.TargetSequence <= _completedSequence)
                {
                    readyWaiters ??= [];
                    readyWaiters.Add(waiter);
                    _flushWaiters.RemoveAt(i);
                }
            }

            if (error is not null && readyWaiters is { Count: > 0 })
            {
                _unobservedError = null;
            }
        }

        if (readyWaiters is null)
        {
            return;
        }

        for (var i = 0; i < readyWaiters.Count; i++)
        {
            if (error is not null)
            {
                readyWaiters[i].Completion.TrySetException(error);
            }
            else
            {
                readyWaiters[i].Completion.TrySetResult();
            }
        }
    }

    private void CompleteRemainingWaitersOnShutdown()
    {
        List<FlushWaiter>? remaining = null;
        Exception? shutdownError;
        lock (_sync)
        {
            _hasPending = false;
            _pendingDocument = default!;
            shutdownError = _unobservedError;
            if (_flushWaiters.Count > 0)
            {
                remaining = [.. _flushWaiters];
                _flushWaiters.Clear();
            }
        }

        if (remaining is null)
        {
            return;
        }

        var error = shutdownError ?? new ObjectDisposedException(nameof(CoalescingDocumentWriter<>));
        for (var i = 0; i < remaining.Count; i++)
        {
            remaining[i].Completion.TrySetException(error);
        }
    }

    private bool TryAddCancellationSourceUser()
    {
        while (true)
        {
            var current = Volatile.Read(ref _ctsUseCount);
            if (current <= 0)
            {
                return false;
            }

            if (Interlocked.CompareExchange(ref _ctsUseCount, current + 1, current) == current)
            {
                return true;
            }
        }
    }

    private void ReleaseCancellationSourceOnce()
    {
        if (Interlocked.Decrement(ref _ctsUseCount) == 0)
        {
            _workerCts.Dispose();
        }
    }

    /// <summary>表示一次挂起的刷盘等待请求。</summary>
    private sealed class FlushWaiter(long targetSequence)
    {
        /// <summary>获取该等待者需要等待落盘的目标序号。</summary>
        public long TargetSequence { get; } = targetSequence;

        /// <summary>获取异步完成信号源。</summary>
        public TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}

/// <summary>
///     提供面向 <see cref="VersionedDocumentStore{T}" /> 与 <see cref="IGuardedDocumentSlot{T}" /> 的
///     <see cref="CoalescingDocumentWriter{T}" /> 静态工厂方法。
/// </summary>
public static class CoalescingDocumentWriter
{
    /// <summary>
    ///     基于 <see cref="VersionedDocumentStore{T}" /> 创建合并写入器；当底层保存未成功时自动抛出异常以便刷盘调用方感知。
    /// </summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="store">底层版本化文档存储器。</param>
    /// <param name="onSaved">可选的每次保存结果回调。</param>
    /// <param name="onWriteError">可选的写入异常回调。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <returns>新的 <see cref="CoalescingDocumentWriter{T}" /> 实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="store" /> 为 <see langword="null" /> 时抛出。</exception>
    public static CoalescingDocumentWriter<T> ForStore<T>(
        VersionedDocumentStore<T> store,
        Action<DocumentSaveResult>? onSaved = null,
        Action<Exception>? onWriteError = null,
        ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        return new CoalescingDocumentWriter<T>(
            async (document, ct) =>
            {
                var result = await store.SaveAsync(document, expectedFingerprint: null, ct).ConfigureAwait(false);
                onSaved?.Invoke(result);
                if (!result.Succeeded)
                {
                    throw result.Error ?? new IOException(
$"Document save did not succeed (status: {result.Status}).");
                }
            },
            onWriteError,
            logger);
    }

    /// <summary>
    ///     基于 <see cref="IGuardedDocumentSlot{T}" /> 创建合并写入器；当守卫保存未成功时自动抛出异常以便刷盘调用方感知。
    /// </summary>
    /// <typeparam name="T">文档业务模型类型。</typeparam>
    /// <param name="slot">底层有状态守卫槽。</param>
    /// <param name="confirmRecovery">是否允许覆盖待恢复文档。</param>
    /// <param name="onSaved">可选的每次保存结果回调。</param>
    /// <param name="onWriteError">可选的写入异常回调。</param>
    /// <param name="logger">可选日志记录器。</param>
    /// <returns>新的 <see cref="CoalescingDocumentWriter{T}" /> 实例。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="slot" /> 为 <see langword="null" /> 时抛出。</exception>
    public static CoalescingDocumentWriter<T> ForSlot<T>(
        IGuardedDocumentSlot<T> slot,
        bool confirmRecovery = false,
        Action<DocumentSaveResult>? onSaved = null,
        Action<Exception>? onWriteError = null,
        ILogger? logger = null)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(slot);
        return new CoalescingDocumentWriter<T>(
            async (document, ct) =>
            {
                var result = await slot.SaveAsync(document, confirmRecovery, ct).ConfigureAwait(false);
                onSaved?.Invoke(result);
                if (!result.Succeeded)
                {
                    throw result.Error ?? new IOException(
$"Guarded slot save did not succeed (status: {result.Status}).");
                }
            },
            onWriteError,
            logger);
    }
}
