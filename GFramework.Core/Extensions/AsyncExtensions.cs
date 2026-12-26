// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;

namespace GFramework.Core.Extensions;

/// <summary>
///     异步扩展方法
/// </summary>
public static class AsyncExtensions
{
    /// <summary>
    ///     为任务添加超时限制
    /// </summary>
    /// <typeparam name="T">任务结果类型</typeparam>
    /// <param name="taskFactory">接收取消令牌并返回任务的工厂方法，令牌将在超时或外部取消时触发</param>
    /// <param name="timeout">超时时间</param>
    /// <param name="cancellationToken">外部取消令牌</param>
    /// <returns>任务结果</returns>
    /// <exception cref="ArgumentNullException">当 taskFactory 为 null 时抛出</exception>
    /// <exception cref="TimeoutException">当任务超时时抛出</exception>
    /// <exception cref="OperationCanceledException">当操作被取消时抛出</exception>
    /// <example>
    /// <code>
    /// var result = await WithTimeoutAsync(
    ///     ct => SomeAsyncOperation(ct),
    ///     TimeSpan.FromSeconds(5));
    /// </code>
    /// </example>
    public static async Task<T> WithTimeoutAsync<T>(
        Func<CancellationToken, Task<T>> taskFactory,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(taskFactory);

        // linkedCts 同时响应：超时 + 外部取消
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        linkedCts.CancelAfter(timeout);

        Task<T> task;
        try
        {
            // 将联合令牌传入实际任务，超时时协作式任务会收到取消信号
            task = taskFactory(linkedCts.Token);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested
                                                  && linkedCts.IsCancellationRequested)
        {
            throw CreateTimeoutException(timeout, ex);
        }

        if (task is null)
        {
            throw new ArgumentNullException(nameof(taskFactory), "Task factory returned null.");
        }

        try
        {
            // 使用 WaitAsync 兜底：即使目标任务忽略取消令牌，也能在超时或外部取消时按时返回。
            return await task.WaitAsync(timeout, cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException ex)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await linkedCts.CancelAsync().ConfigureAwait(false);
            ObserveFaultedTask(task);
            throw CreateTimeoutException(timeout, ex);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested
                                                  && linkedCts.IsCancellationRequested)
        {
            // linkedCts 触发但外部未取消 → 超时
            throw CreateTimeoutException(timeout, ex);
        }
    }

    /// <summary>
    ///     为任务添加超时限制（无返回值版本）
    /// </summary>
    /// <param name="taskFactory">接收取消令牌并返回任务的工厂方法</param>
    /// <param name="timeout">超时时间</param>
    /// <param name="cancellationToken">外部取消令牌</param>
    /// <exception cref="ArgumentNullException">当 taskFactory 为 null 时抛出</exception>
    /// <exception cref="TimeoutException">当任务超时时抛出</exception>
    /// <exception cref="OperationCanceledException">当操作被取消时抛出</exception>
    public static async Task WithTimeoutAsync(
        Func<CancellationToken, Task> taskFactory,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(taskFactory);

        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        linkedCts.CancelAfter(timeout);

        Task task;
        try
        {
            task = taskFactory(linkedCts.Token);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested
                                                  && linkedCts.IsCancellationRequested)
        {
            throw CreateTimeoutException(timeout, ex);
        }

        if (task is null)
        {
            throw new ArgumentNullException(nameof(taskFactory), "Task factory returned null.");
        }

        try
        {
            await task.WaitAsync(timeout, cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException ex)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await linkedCts.CancelAsync().ConfigureAwait(false);
            ObserveFaultedTask(task);
            throw CreateTimeoutException(timeout, ex);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested
                                                  && linkedCts.IsCancellationRequested)
        {
            throw CreateTimeoutException(timeout, ex);
        }
    }

    /// <summary>
    ///     为任务添加失败回退机制。
    ///     取消异常（<see cref="OperationCanceledException" />）会直接向上传播，不会交由回退函数吞掉。
    /// </summary>
    /// <typeparam name="T">任务结果类型</typeparam>
    /// <param name="task">要执行的任务</param>
    /// <param name="fallback">失败时的回退函数</param>
    /// <returns>任务结果或回退值</returns>
    /// <exception cref="ArgumentNullException">当 task 或 fallback 为 null 时抛出</exception>
    /// <exception cref="OperationCanceledException">当任务被取消时直接重新抛出</exception>
    /// <example>
    /// <code>
    /// var result = await RiskyOperation()
    ///     .WithFallbackAsync(ex => DefaultValue);
    /// </code>
    /// </example>
    public static async Task<T> WithFallbackAsync<T>(this Task<T> task, Func<Exception, T> fallback)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(fallback);

        try
        {
            return await task.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return fallback(ex);
        }
    }

    /// <summary>
    ///     为任务添加带取消感知的失败回退机制。
    ///     当任务本身被取消或 <paramref name="cancellationToken" /> 已请求取消时，不会执行回退函数，而是传播取消异常。
    /// </summary>
    /// <typeparam name="T">任务结果类型</typeparam>
    /// <param name="task">要执行的任务</param>
    /// <param name="fallback">失败时的回退函数</param>
    /// <param name="cancellationToken">外部取消令牌</param>
    /// <returns>任务结果或回退值</returns>
    /// <exception cref="ArgumentNullException">当 task 或 fallback 为 null 时抛出</exception>
    /// <exception cref="OperationCanceledException">当任务或外部取消令牌触发取消时抛出</exception>
    public static async Task<T> WithFallbackAsync<T>(
        this Task<T> task,
        Func<Exception, T> fallback,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(task);
        ArgumentNullException.ThrowIfNull(fallback);

        try
        {
            return await task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            return fallback(ex);
        }
    }

    /// <summary>
    ///     构造带有超时秒数说明的 <see cref="TimeoutException" />。
    /// </summary>
    /// <param name="timeout">超时时间</param>
    /// <param name="innerException">触发超时判定的底层异常</param>
    /// <returns>包含本地化无关秒数文本的超时异常</returns>
    private static TimeoutException CreateTimeoutException(TimeSpan timeout, Exception innerException)
    {
        return new TimeoutException(
            string.Create(CultureInfo.InvariantCulture, $"操作在 {timeout.TotalSeconds} 秒后超时"),
            innerException);
    }

    /// <summary>
    ///     在超时放弃非协作任务后观察其后续可能产生的异常，避免触发未观察任务异常事件。
    /// </summary>
    /// <param name="task">已放弃等待的后台任务</param>
    private static void ObserveFaultedTask(Task task)
    {
        if (task.IsCompleted)
        {
            _ = task.Exception;
            return;
        }

        _ = task.ContinueWith(
            static completedTask => _ = completedTask.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }
}
