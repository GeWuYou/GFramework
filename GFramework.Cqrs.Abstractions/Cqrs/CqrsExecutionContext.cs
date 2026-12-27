// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Runtime.InteropServices;

namespace GFramework.Cqrs.Abstractions.Cqrs;

/// <summary>
///     描述一次 CQRS 请求执行在观测生命周期中的轻量级元数据快照。
/// </summary>
/// <remarks>
///     该值类型避免在观测回调热路径上产生额外堆分配，并可在 <c>netstandard2.1</c> 抽象层与运行时实现之间安全传递。
/// </remarks>
/// <remarks>
///     初始化一次 CQRS 请求执行的观测上下文。
/// </remarks>
/// <param name="requestName">请求类型的简短名称。</param>
/// <param name="requestType">请求消息的运行时或静态类型。</param>
/// <param name="responseType">请求响应的类型。</param>
/// <exception cref="ArgumentNullException">
///     <paramref name="requestName" />、<paramref name="requestType" /> 或 <paramref name="responseType" /> 为
///     <see langword="null" />。
/// </exception>
[StructLayout(LayoutKind.Auto)]
public readonly struct CqrsExecutionContext(string requestName, Type requestType, Type responseType)
{

    /// <summary>
    ///     获取请求类型的简短名称。
    /// </summary>
    public string RequestName
    {
        get;
    } = requestName ?? throw new ArgumentNullException(nameof(requestName));

    /// <summary>
    ///     获取请求消息的类型。
    /// </summary>
    public Type RequestType
    {
        get;
    } = requestType ?? throw new ArgumentNullException(nameof(requestType));

    /// <summary>
    ///     获取请求响应的类型。
    /// </summary>
    public Type ResponseType
    {
        get;
    } = responseType ?? throw new ArgumentNullException(nameof(responseType));
}
