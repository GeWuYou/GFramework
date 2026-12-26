// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using GFramework.Core.Abstractions.Logging;
using GFramework.Core.Events;

namespace GFramework.Core.Logging.Appenders;

/// <summary>
///     异步日志输出器，使用 <see cref="Channel" /> 将调用线程与慢速日志目标解耦。
/// </summary>
/// <remarks>
///     <para>
///         该输出器在后台线程中顺序消费日志条目，因此调用方不会因为文件 IO 或其他慢速输出目标而阻塞。
///     </para>
///     <para>
///         内部输出器抛出的异常不会重新抛回调用线程；如需观察后台处理失败，请在构造函数中提供
///         <c>processingErrorHandler</c> 回调。
///     </para>
/// </remarks>
public sealed class AsyncLogAppender : ILogAppender, IAsyncDisposable
{
    private readonly Channel<QueueItem> _channel;
    private readonly CancellationTokenSource _cts;
    private readonly ILogAppender _innerAppender;
    private readonly Action<Exception>? _processingErrorHandler;
    private readonly Task _processingTask;
    private int _disposed;
    private int _innerResourcesDisposed;
    private long _droppedCount;
    private int _pendingCount;

    /// <summary>
    ///     创建异步日志输出器
    /// </summary>
    /// <param name="innerAppender">内部日志输出器</param>
    /// <param name="bufferSize">缓冲区大小（默认 10000）</param>
    /// <param name="processingErrorHandler">
    ///     后台处理日志时的错误回调。
    ///     默认值为 <see langword="null" />，表示吞掉内部异常以避免污染宿主标准错误输出。
    /// </param>
    public AsyncLogAppender(
        ILogAppender innerAppender,
        int bufferSize = 10000,
        Action<Exception>? processingErrorHandler = null)
    {
        _innerAppender = innerAppender ?? throw new ArgumentNullException(nameof(innerAppender));
        _processingErrorHandler = processingErrorHandler;

        if (bufferSize <= 0)
            throw new ArgumentException("Buffer size must be greater than 0.", nameof(bufferSize));

        // 创建有界 Channel
        var options = new BoundedChannelOptions(bufferSize)
        {
            FullMode = BoundedChannelFullMode.Wait, // 缓冲区满时等待
            SingleReader = true,
            SingleWriter = false,
        };

        _channel = Channel.CreateBounded<QueueItem>(options);
        _cts = new CancellationTokenSource();

        // 启动后台处理任务
        _processingTask = Task.Run(() => ProcessLogsAsync(_cts.Token), _cts.Token);
    }

    /// <summary>
    ///     获取当前缓冲区中待处理的日志数量。
    /// </summary>
    public int PendingCount => Math.Max(0, Volatile.Read(ref _pendingCount));

    /// <summary>
    ///     获取因缓冲区已满或通道已关闭而被丢弃的日志条目总数。
    /// </summary>
    public long DroppedCount => Volatile.Read(ref _droppedCount);

    /// <summary>
    ///     获取是否已完成处理
    /// </summary>
    public bool IsCompleted => _channel.Reader.Completion.IsCompleted;

    /// <summary>
    ///     释放资源
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        // 标记 Channel 为完成状态，等待后台消费者排空队列
        _channel.Writer.TryComplete();

        bool completedGracefully;
        try
        {
            completedGracefully = _processingTask.Wait(5000, CancellationToken.None);
        }
        catch (AggregateException)
        {
            completedGracefully = true;
        }

        var completed = completedGracefully;
        if (!completed)
        {
            _cts.Cancel();

            try
            {
                completed = _processingTask.Wait(2000, CancellationToken.None);
            }
            catch (AggregateException)
            {
                // 关闭阶段的取消或后台异常不阻断资源回收。
                completed = true;
            }
        }

        // 仅在后台消费任务确认退出后再释放内部 Appender 与 CTS，防止超时后触发并发 Use-After-Dispose。
        if (completed)
        {
            DisposeInnerResources();
        }
        else
        {
            _ = _processingTask.ContinueWith(
                DisposeInnerResourcesDeferred,
                this,
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }
    }

    /// <summary>
    ///     异步释放资源：关闭日志通道并异步等待后台消费者排空与刷新队列，避免阻塞调用线程。
    ///     与 <see cref="Dispose" /> 共享幂等关闭门控；若内部输出器实现 <see cref="IAsyncDisposable" /> 将优先异步释放。
    /// </summary>
    /// <returns>表示异步排空与释放完成的任务。</returns>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _channel.Writer.TryComplete();

        var completed = await WaitForProcessingAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false);
        if (!completed)
        {
            await _cts.CancelAsync().ConfigureAwait(false);
            completed = await WaitForProcessingAsync(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
        }

        if (completed)
        {
            await DisposeInnerResourcesAsync().ConfigureAwait(false);
        }
        else
        {
            _ = _processingTask.ContinueWith(
                DisposeInnerResourcesDeferred,
                this,
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }
    }

    private async Task<bool> WaitForProcessingAsync(TimeSpan timeout)
    {
        try
        {
            // 等待后台处理任务真实退出时绝不传入已取消的 _cts.Token，避免二次等待提前抛出 OCE 而误判为可释放内部资源。
            await _processingTask.WaitAsync(timeout, CancellationToken.None).ConfigureAwait(false);
            return true;
        }
        catch (TimeoutException)
        {
            return _processingTask.IsCompleted;
        }
        catch (Exception)
        {
            // 关闭阶段后台异常/取消已在 ProcessLogsAsync 中处理，仅在任务确实结束时才允许立即释放内部资源。
            return _processingTask.IsCompleted;
        }
    }

    private static void DisposeInnerResourcesDeferred(Task _, object? state)
    {
        var appender = (AsyncLogAppender)state!;
        try
        {
            appender.DisposeInnerResources();
        }
        catch (Exception ex)
        {
            // 默认未配置处理器时回退到 stderr，保持与同步释放路径一致的故障可见性。
            if (appender._processingErrorHandler is null)
            {
                Console.Error.WriteLine($"Log appender disposal failed: {ex.Message}");
            }

            appender.ReportProcessingError(ex);
        }
    }

    private void DisposeInnerResources()
    {
        if (Interlocked.Exchange(ref _innerResourcesDisposed, 1) != 0)
        {
            return;
        }

        try
        {
            if (_innerAppender is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
        finally
        {
            _cts.Dispose();
        }
    }

    private async ValueTask DisposeInnerResourcesAsync()
    {
        if (Interlocked.Exchange(ref _innerResourcesDisposed, 1) != 0)
        {
            return;
        }

        try
        {
            if (_innerAppender is IAsyncDisposable asyncDisposable)
            {
                await asyncDisposable.DisposeAsync().ConfigureAwait(false);
            }
            else if (_innerAppender is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
        finally
        {
            _cts.Dispose();
        }
    }

    /// <summary>
    ///     追加日志条目（非阻塞）
    /// </summary>
    /// <param name="entry">日志条目</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA1513",
        Justification = "Preserve the established short ObjectName AsyncLogAppender; the ThrowIf instance overload reports the qualified runtime type.")]
    public void Append(LogEntry entry)
    {
        if (Volatile.Read(ref _disposed) != 0)
            throw new ObjectDisposedException(nameof(AsyncLogAppender));

        ArgumentNullException.ThrowIfNull(entry);

        // 先递增计数再入队，避免消费者先于调用线程递减导致负数；写入失败则回滚计数并累加丢弃数。
        Interlocked.Increment(ref _pendingCount);
        if (!_channel.Writer.TryWrite(new QueueItem(entry)))
        {
            Interlocked.Decrement(ref _pendingCount);
            Interlocked.Increment(ref _droppedCount);
        }
    }

    /// <summary>
    ///     刷新缓冲区（ILogAppender 接口实现）
    ///     注意：此方法会阻塞直到所有待处理日志写入完成，或超时（默认30秒）
    ///     超时结果可通过 OnFlushCompleted 事件观察
    /// </summary>
    void ILogAppender.Flush()
    {
        Flush();
    }

    /// <summary>
    ///     Flush 操作完成事件；观察者与诊断回调失败不会改变刷新结果。
    ///     事件数据通过 <see cref="AsyncLogFlushCompletedEventArgs" /> 提供。
    /// </summary>
    public event EventHandler<AsyncLogFlushCompletedEventArgs>? OnFlushCompleted;

    /// <summary>
    ///     刷新缓冲区，通过向通道投递顺序屏障等待此前所有日志写入并刷新内部输出器。
    /// </summary>
    /// <param name="timeout">超时时间（默认30秒）</param>
    /// <returns>是否成功刷新所有日志（true=成功，false=超时或已释放）</returns>
    /// <exception cref="ArgumentOutOfRangeException">当 <paramref name="timeout" /> 小于零时抛出。</exception>
    public bool Flush(TimeSpan? timeout = null)
    {
        if (Volatile.Read(ref _disposed) != 0)
            return false;

        var actualTimeout = timeout ?? TimeSpan.FromSeconds(30);
        if (actualTimeout < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout), actualTimeout, "Flush timeout cannot be negative.");
        }

        var flushCompletion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var barrier = new QueueItem(flushCompletion);
        var startTimestamp = Stopwatch.GetTimestamp();
        var success = false;

        if (TryEnqueueFlushBarrier(barrier, actualTimeout))
        {
            var elapsed = Stopwatch.GetElapsedTime(startTimestamp);
            var remaining = actualTimeout - elapsed;
            if (remaining < TimeSpan.Zero)
            {
                remaining = TimeSpan.Zero;
            }

            var remainingMs = (int)Math.Min(int.MaxValue, Math.Ceiling(remaining.TotalMilliseconds));
            if (flushCompletion.Task.Wait(remainingMs, CancellationToken.None))
            {
                success = flushCompletion.Task.Result;
            }
        }

        ObserverNotification.Notify(OnFlushCompleted, this, new AsyncLogFlushCompletedEventArgs(success),
            reportError: _processingErrorHandler);
        return success;
    }

    /// <summary>
    ///     尝试在限定超时时间内将刷新屏障写入通道。
    /// </summary>
    /// <param name="barrier">刷新屏障项。</param>
    /// <param name="timeout">最大等待时间。</param>
    /// <returns>成功入队返回 <see langword="true" />；超时、取消或通道关闭返回 <see langword="false" />。</returns>
    private bool TryEnqueueFlushBarrier(QueueItem barrier, TimeSpan timeout)
    {
        if (_channel.Writer.TryWrite(barrier))
        {
            return true;
        }

        if (timeout == TimeSpan.Zero || Volatile.Read(ref _disposed) != 0)
        {
            return false;
        }

        try
        {
            using var timeoutCts = new CancellationTokenSource(timeout);
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(timeoutCts.Token, _cts.Token);
            _channel.Writer.WriteAsync(barrier, linkedCts.Token).AsTask().GetAwaiter().GetResult();
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (ChannelClosedException)
        {
            return false;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    /// <summary>
    ///     后台处理日志的异步方法。
    ///     该循环必须始终保持存活，因此所有内部异常都通过回调上报并被吞掉。
    /// </summary>
    private async Task ProcessLogsAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var item in _channel.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                ProcessQueueItem(item);
            }
        }
        catch (OperationCanceledException)
        {
            // 正常取消，忽略
        }
        catch (Exception ex)
        {
            ReportProcessingError(ex);
        }
        finally
        {
            // 确保最后刷新
            try
            {
                _innerAppender.Flush();
            }
            catch (Exception ex)
            {
                ReportProcessingError(ex);
            }

            DrainRemainingItems();
        }
    }

    /// <summary>
    ///     顺序处理单条日志条目或执行刷新屏障。
    /// </summary>
    /// <param name="item">从通道读取到的队列元素。</param>
    private void ProcessQueueItem(QueueItem item)
    {
        if (item.Entry is { } entry)
        {
            try
            {
                _innerAppender.Append(entry);
            }
            catch (Exception ex)
            {
                // 后台消费失败只通过显式回调暴露，避免测试宿主将 stderr 误判为测试告警。
                ReportProcessingError(ex);
            }
            finally
            {
                Interlocked.Decrement(ref _pendingCount);
            }

            return;
        }

        if (item.FlushCompletion is { } flushCompletion)
        {
            var succeeded = false;
            try
            {
                _innerAppender.Flush();
                succeeded = true;
            }
            catch (Exception ex)
            {
                ReportProcessingError(ex);
            }
            finally
            {
                flushCompletion.TrySetResult(succeeded);
            }
        }
    }

    /// <summary>
    ///     排空尚未消费的队列元素，避免并发等待 Flush 的调用方悬空至超时。
    /// </summary>
    private void DrainRemainingItems()
    {
        while (_channel.Reader.TryRead(out var remaining))
        {
            if (remaining.Entry is not null)
            {
                Interlocked.Decrement(ref _pendingCount);
            }
            else
            {
                remaining.FlushCompletion?.TrySetResult(false);
            }
        }
    }

    /// <summary>
    ///     上报后台处理异常，同时隔离观察者自身抛出的错误，避免终止处理循环。
    ///     取消相关异常表示关闭流程中的预期控制流，不应被视为后台处理失败。
    /// </summary>
    /// <param name="exception">后台处理中捕获到的异常。</param>
    private void ReportProcessingError(Exception exception)
    {
        if (exception is OperationCanceledException)
        {
            return;
        }

        if (_processingErrorHandler is null)
        {
            return;
        }

        try
        {
            _processingErrorHandler(exception);
        }
        catch
        {
            // 错误观察者只用于诊断，绝不能反向影响日志处理线程的生命周期。
        }
    }

    /// <summary>
    ///     通道元素，表示一条待写入日志或一个顺序刷新屏障。
    /// </summary>
    private readonly struct QueueItem
    {
        /// <summary>
        ///     初始化表示普通日志条目的通道元素。
        /// </summary>
        /// <param name="entry">待写入内部输出器的日志条目。</param>
        public QueueItem(LogEntry entry)
        {
            Entry = entry;
        }

        /// <summary>
        ///     初始化表示顺序刷新屏障的通道元素。
        /// </summary>
        /// <param name="flushCompletion">刷新完成信号源，返回 <see langword="true" /> 表示内部刷新成功。</param>
        public QueueItem(TaskCompletionSource<bool> flushCompletion)
        {
            FlushCompletion = flushCompletion;
        }

        /// <summary>
        ///     获取待写入日志条目；当该项表示刷新屏障时为 <see langword="null" />。
        /// </summary>
        public LogEntry? Entry
        {
            get;
        }

        /// <summary>
        ///     获取刷新屏障完成信号源；当该项表示普通日志条目时为 <see langword="null" />。
        /// </summary>
        public TaskCompletionSource<bool>? FlushCompletion
        {
            get;
        }
    }
}
