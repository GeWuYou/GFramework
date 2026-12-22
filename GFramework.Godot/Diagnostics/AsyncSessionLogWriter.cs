// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Threading;
using System.Threading.Channels;

namespace GFramework.Godot.Diagnostics;

/// <summary>
///     异步会话日志后台写入器：
///     通过有界 <see cref="BoundedChannelFullMode.DropOldest" /> 队列承载高突发告警写入，
///     并以独立于数据通道的单调序号屏障支持无丢弃 <see cref="Flush" />，同时按写入器代次隔离刷盘等待列表，
///     确保重启后的新写入器不会被旧写入器退出时的收尾逻辑提前唤醒。
/// </summary>
internal sealed class AsyncSessionLogWriter
{
    private readonly record struct LogWorkItem(string Directory, string Line, long Sequence);

    private sealed class WriterState(Channel<LogWorkItem> channel, CancellationTokenSource cts)
    {
        public Channel<LogWorkItem> Channel
        {
            get;
        } = channel;

        public CancellationTokenSource Cts
        {
            get;
        } = cts;

        public Task WriterTask
        {
            get; set;
        } = Task.CompletedTask;

        public long EnqueuedSequence
        {
            get; set;
        }

        public long ProcessedSequence
        {
            get; set;
        }

        public List<(long TargetSequence, TaskCompletionSource Signal)> FlushWaiters
        {
            get;
        } = [];
    }

    private readonly Lock _sync = new();
    private readonly Action<string, string> _writeAction;
    private readonly int _capacity;
    private WriterState? _activeWriter;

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
    ///     将一条待落盘的会话日志写入后台队列，必要时按需启动新一轮单消费者后台写线程。
    /// </summary>
    /// <param name="directory">目标日志目录。</param>
    /// <param name="line">待写入日志行。</param>
    public void Enqueue(string directory, string line)
    {
        lock (_sync)
        {
            if (_activeWriter is null)
            {
                var channel = Channel.CreateBounded<LogWorkItem>(
                    new BoundedChannelOptions(_capacity)
                    {
                        SingleReader = true,
                        SingleWriter = false,
                        FullMode = BoundedChannelFullMode.DropOldest,
                    });
                var cts = new CancellationTokenSource();
                var state = new WriterState(channel, cts);
                state.WriterTask = Task.Run(() => DrainAsync(state), CancellationToken.None);
                _activeWriter = state;
            }

            var nextSequence = _activeWriter.EnqueuedSequence + 1;
            if (_activeWriter.Channel.Writer.TryWrite(new LogWorkItem(directory, line, nextSequence)))
            {
                _activeWriter.EnqueuedSequence = nextSequence;
            }
        }
    }

    /// <summary>
    ///     在指定超时时间内等待当前活动写入器已入队的全部日志完成落盘，同时保持后台写入通道持续开启且不向数据通道注入可淘汰项。
    /// </summary>
    /// <param name="timeoutMs">最多等待毫秒数。</param>
    /// <returns>在超时前完成刷盘或队列本就空闲时返回 <see langword="true" />；超时返回 <see langword="false" />。</returns>
    public bool Flush(int timeoutMs = 1000)
    {
        WriterState? state;
        Task writerTask;
        TaskCompletionSource signal;

        lock (_sync)
        {
            state = _activeWriter;
            if (state is null || state.WriterTask.IsCompleted)
            {
                return true;
            }

            var targetSequence = state.EnqueuedSequence;
            if (state.ProcessedSequence >= targetSequence)
            {
                return true;
            }

            writerTask = state.WriterTask;
            signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            state.FlushWaiters.Add((targetSequence, signal));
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
                    for (var i = state.FlushWaiters.Count - 1; i >= 0; i--)
                    {
                        if (ReferenceEquals(state.FlushWaiters[i].Signal, signal))
                        {
                            state.FlushWaiters.RemoveAt(i);
                            break;
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    ///     关闭当前活动写入器通道并在限定时间内等待其排空剩余日志后停止；旧写入器若超时仍在收尾，其生命周期与后续新启动的写入器完全隔离。
    /// </summary>
    /// <param name="timeoutMs">退出阶段最多等待刷盘的毫秒数。</param>
    public void FlushAndStop(int timeoutMs = 500)
    {
        WriterState? state;
        lock (_sync)
        {
            state = _activeWriter;
            _activeWriter = null;
        }

        if (state is null)
        {
            return;
        }

        state.Channel.Writer.TryComplete();
        try
        {
            if (!state.WriterTask.Wait(Math.Max(0, timeoutMs), state.Cts.Token))
            {
                state.Cts.Cancel();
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
        catch (ObjectDisposedException)
        {
            // 后台线程已先一步完成退出并释放取消令牌源。
        }
    }

    private async Task DrainAsync(WriterState state)
    {
        var reader = state.Channel.Reader;
        var cancellationToken = state.Cts.Token;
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
                        CompleteWaitersUpTo(state, entry.Sequence);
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
            CompleteAllWaiters(state);
            state.Cts.Dispose();
        }
    }

    private void CompleteWaitersUpTo(WriterState state, long sequence)
    {
        List<TaskCompletionSource>? completed = null;
        lock (_sync)
        {
            if (sequence > state.ProcessedSequence)
            {
                state.ProcessedSequence = sequence;
            }

            for (var i = state.FlushWaiters.Count - 1; i >= 0; i--)
            {
                if (state.FlushWaiters[i].TargetSequence <= state.ProcessedSequence)
                {
                    completed ??= [];
                    completed.Add(state.FlushWaiters[i].Signal);
                    state.FlushWaiters.RemoveAt(i);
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

    private void CompleteAllWaiters(WriterState state)
    {
        List<TaskCompletionSource>? remaining = null;
        lock (_sync)
        {
            if (state.FlushWaiters.Count > 0)
            {
                remaining = new List<TaskCompletionSource>(state.FlushWaiters.Count);
                for (var i = 0; i < state.FlushWaiters.Count; i++)
                {
                    remaining.Add(state.FlushWaiters[i].Signal);
                }

                state.FlushWaiters.Clear();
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
