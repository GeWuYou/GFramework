// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Cqrs.Abstractions.Cqrs;

/// <summary>
///     定义 CQRS 请求执行的轻量级观测回调契约。
/// </summary>
/// <remarks>
///     <para>实现可通过 DI 注册为一个或多个观察者，由运行时观测管道行为在请求开始、成功完成及失败/取消时调用。</para>
///     <para>观察者实现应保持轻量、非阻塞与线程安全；回调内部抛出的异常会被观测管道隔离，避免中断主业务请求。</para>
/// </remarks>
public interface ICqrsObserver
{
    /// <summary>
    ///     在请求进入下游管道或处理器前调用。
    /// </summary>
    /// <param name="context">当前请求执行的元数据上下文。</param>
    void OnRequestStarted(CqrsExecutionContext context);

    /// <summary>
    ///     在请求成功完成时调用。
    /// </summary>
    /// <param name="context">当前请求执行的元数据上下文。</param>
    /// <param name="elapsed">本次请求从进入观测行为到完成所经历的耗时。</param>
    void OnRequestCompleted(CqrsExecutionContext context, TimeSpan elapsed);

    /// <summary>
    ///     在请求抛出异常或被取消时调用。
    /// </summary>
    /// <param name="context">当前请求执行的元数据上下文。</param>
    /// <param name="elapsed">本次请求从进入观测行为到失败或取消所经历的耗时。</param>
    /// <param name="exception">导致请求失败或取消的异常实例。</param>
    void OnRequestFailed(CqrsExecutionContext context, TimeSpan elapsed, Exception exception);
}
