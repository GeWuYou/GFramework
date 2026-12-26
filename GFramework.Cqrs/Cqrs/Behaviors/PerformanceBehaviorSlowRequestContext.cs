// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Cqrs.Cqrs.Behaviors;

/// <summary>
///     描述一次触发 <see cref="PerformanceBehavior{TRequest, TResponse}" /> 慢请求告警的执行上下文快照。
/// </summary>
/// <remarks>
///     该值类型在回调 <see cref="PerformanceBehaviorOptions.OnSlowRequest" /> 时按值传递，
///     提供请求类型、实际耗时、生效阈值与可选异常信息，避免额外堆分配。
/// </remarks>
[StructLayout(LayoutKind.Auto)]
public readonly struct PerformanceBehaviorSlowRequestContext
{
    /// <summary>
    ///     初始化慢请求告警上下文快照。
    /// </summary>
    /// <param name="requestName">请求类型的简短名称。</param>
    /// <param name="requestType">请求消息类型。</param>
    /// <param name="responseType">响应类型。</param>
    /// <param name="elapsed">本次请求的实际耗时。</param>
    /// <param name="threshold">触发本次告警所依据的耗时阈值。</param>
    /// <param name="exception">
    ///     若请求在超时前因异常或取消结束，则为对应异常实例；成功完成时为 <see langword="null" />。
    /// </param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="requestName" />、<paramref name="requestType" /> 或 <paramref name="responseType" /> 为
    ///     <see langword="null" />。
    /// </exception>
    public PerformanceBehaviorSlowRequestContext(
        string requestName,
        Type requestType,
        Type responseType,
        TimeSpan elapsed,
        TimeSpan threshold,
        Exception? exception = null)
    {
        ArgumentNullException.ThrowIfNull(requestName);
        ArgumentNullException.ThrowIfNull(requestType);
        ArgumentNullException.ThrowIfNull(responseType);

        RequestName = requestName;
        RequestType = requestType;
        ResponseType = responseType;
        Elapsed = elapsed;
        Threshold = threshold;
        Exception = exception;
    }

    /// <summary>
    ///     获取请求类型的简短名称。
    /// </summary>
    public string RequestName
    {
        get;
    }

    /// <summary>
    ///     获取请求消息的类型。
    /// </summary>
    public Type RequestType
    {
        get;
    }

    /// <summary>
    ///     获取响应类型。
    /// </summary>
    public Type ResponseType
    {
        get;
    }

    /// <summary>
    ///     获取本次请求的实际耗时。
    /// </summary>
    public TimeSpan Elapsed
    {
        get;
    }

    /// <summary>
    ///     获取本次请求实际耗时的毫秒表示。
    /// </summary>
    public double ElapsedMilliseconds => Elapsed.TotalMilliseconds;

    /// <summary>
    ///     获取触发本次告警的耗时阈值。
    /// </summary>
    public TimeSpan Threshold
    {
        get;
    }

    /// <summary>
    ///     获取请求失败或取消时的异常实例；成功完成时为 <see langword="null" />。
    /// </summary>
    public Exception? Exception
    {
        get;
    }
}
