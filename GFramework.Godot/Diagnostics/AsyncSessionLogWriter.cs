// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using System.Threading.Channels;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     异步会话日志后台写入器：
///     通过有界 <see cref="BoundedChannelFullMode.DropOldest" /> 队列承载高突发告警写入，
///     并以独立于数据通道的单调序号屏障支持无丢弃 <see cref="Flush" />，确保刷盘调用不会淘汰已入队日志或被后续日志淘汰。
/// </summary>
internal sealed class AsyncSessionLogWriter
{
    private readonly record struct LogWorkItem(string Directory, string Line, long Sequence);

    private readonly Lock _sync = new();
    private readonly Action<string, string> _writeAction;
    private readonly int _capacity;
    private readonly List<(long TargetSequence, TaskCompletionSource Signal)> _flushWaiters = [];

    private Channel<LogWorkItem>? _channel;
    private CancellationTokenSource? _cts;
    private Task? _writerTask;
    private long _enqueuedSequence;
    private long _processedSequence;

    /// <summary>
    ///     初始化异步会话日志后台写入器。
    /// </summary>
    /// <param name="writeAction">单条日志落盘回调（由后台工作线程顺序串行调用）。</param>
    /// <param name="capacity">有界告警队列容量。</param>
    public AsyncSessionLogWriter(Action<string, string> writeAction, int capacity = 512)
    {
        ArgumentNullException.ThrowIfNull(writeAction);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _writeAction = writeAction;
        _capacity = capacity;
    }

    /// <summary>
    ///     将一条待落盘的会话日志写入后台队列，必要时按需启动单消费者后台写线程。
    /// </summary>
    /// <param name="directory">目标日志目录。</param>
    /// <param name="line">待写入日志行。</param>
    public void Enqueue(string directory, string line)
    {
        lock (_sync)
        {
            if (_channel is null)
            {
                _channel = Channel.CreateBounded<LogWorkItem>(
                    new BoundedChannelOptions(_capacity)
                    {
                        SingleReader = true,
                        SingleWriter = false,
                        FullMode = BoundedChannelFullMode.DropOldest,
                    });
                _cts = new CancellationTokenSource();
                var reader = _channel.Reader;
                var token = _cts.Token;
                _writerTask = Task.Run(() => DrainAsync(reader, token), CancellationToken.None);
            }

            var nextSequence = _enqueuedSequence + 1;
            if (_channel.Writer.TryWrite(new LogWorkItem(directory, line, nextSequence)))
            {
                _enqueuedSequence = nextSequence;
            }
        }
    }

    /// <summary>
    ///     在指定超时时间内等待当前已入队的全部日志完成落盘，同时保持后台写入通道持续开启且不向数据通道注入可淘汰项。
    /// </summary>
    /// <param name="timeoutMs">最多等待毫秒数。</param>
    /// <returns>在超时前完成刷盘或队列本就空闲时返回 <see langword="true" />；超时返回 <see langword="false" />。</returns>
    public bool Flush(int timeoutMs = 1000)
    {
        Task? writerTask;
        long targetSequence;

        TaskCompletionSource? signal;
        lock (_sync)
        {
            writerTask = _writerTask;
            if (_channel is null || writerTask is null || writerTask.IsCompleted)
            {
                return true;
            }

            targetSequence = _enqueuedSequence;
            if (_processedSequence >= targetSequence)
            {
                return true;
            }

            signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _flushWaiters.Add((targetSequence, signal));
        }

        var boundedTimeout = Math.Max(0, timeoutMs);
        try
        {
            WaitQuietly(Task.WhenAny(signal.Task, writerTask), boundedTimeout);
            return signal.Task.IsCompleted || writerTask.IsCompleted;
        }
        finally
        {
            if (!signal.Task.IsCompleted)
            {
                lock (_sync)
                {
                    for (var i = _flushWaiters.Count - 1; i >= 0; i--)
                    {
                        if (ReferenceEquals(_flushWaiters[i].Signal, signal))
                        {
                            _flushWaiters.RemoveAt(i);
                            break;
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    ///     关闭通道并在限定时间内等待后台写入器排空剩余日志后停止。
    /// </summary>
    /// <param name="timeoutMs">退出阶段最多等待刷盘的毫秒数。</param>
    public void FlushAndStop(int timeoutMs = 500)
    {
        Channel<LogWorkItem>? channel;
        CancellationTokenSource? cts;
        Task? writerTask;
        lock (_sync)
        {
            channel = _channel;
            cts = _cts;
            writerTask = _writerTask;
            _channel = null;
            _cts = null;
            _writerTask = null;
        }

        channel?.Writer.TryComplete();
        if (writerTask is not null)
        {
            try
            {
                if (!writerTask.Wait(Math.Max(0, timeoutMs), cts?.Token ?? CancellationToken.None))
                {
                    cts?.Cancel();
                }
            }
            catch (AggregateException)
            {
                // 忽略退出刷盘阶段的非致命异常。
            }
            catch (OperationCanceledException)
            {
                // 忽略退出刷盘阶段的取消异常。
            }
        }

        cts?.Dispose();
    }

    private async Task DrainAsync(
        ChannelReader<LogWorkItem> reader,
        CancellationToken cancellationToken)
    {
        try
        {
            while (await reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
            {
                while (reader.TryRead(out var entry))
                {
                    try
                    {
                        _writeAction(entry.Directory, entry.Line);
                    }
                    finally
                    {
                        CompleteWaitersUpTo(entry.Sequence);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 节点退出时按预期中止后台写日志循环。
        }
        finally
        {
            CompleteAllWaiters();
        }
    }

    private void CompleteWaitersUpTo(long sequence)
    {
        List<TaskCompletionSource>? completed = null;
        lock (_sync)
        {
            if (sequence > _processedSequence)
            {
                _processedSequence = sequence;
            }

            for (var i = _flushWaiters.Count - 1; i >= 0; i--)
            {
                if (_flushWaiters[i].TargetSequence <= _processedSequence)
                {
                    completed ??= [];
                    completed.Add(_flushWaiters[i].Signal);
                    _flushWaiters.RemoveAt(i);
                }
            }
        }

        if (completed is null)
        {
            return;
        }

        for (var i = 0; i < completed.Count; i++)
        {
            completed[i].TrySetResult();
        }
    }

    private void CompleteAllWaiters()
    {
        List<TaskCompletionSource>? remaining = null;
        lock (_sync)
        {
            if (_flushWaiters.Count > 0)
            {
                remaining = new List<TaskCompletionSource>(_flushWaiters.Count);
                for (var i = 0; i < _flushWaiters.Count; i++)
                {
                    remaining.Add(_flushWaiters[i].Signal);
                }

                _flushWaiters.Clear();
            }
        }

        if (remaining is null)
        {
            return;
        }

        for (var i = 0; i < remaining.Count; i++)
        {
            remaining[i].TrySetResult();
        }
    }

    private static void WaitQuietly(Task task, int timeoutMs)
    {
        try
        {
            _ = task.Wait(timeoutMs);
        }
        catch (AggregateException)
        {
            // 刷盘等待期间忽略非致命后台异常。
        }
        catch (OperationCanceledException)
        {
            // 刷盘等待期间忽略取消异常。
        }
    }
}
