// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs;

/// <summary>
///     定义由源码生成器或手写注册器提供的 notification invoker 元数据契约。
/// </summary>
/// <remarks>
///     该 seam 允许运行时在首次创建 notification dispatch binding 时，
///     直接复用编译期已知的通知类型调用委托，而不是通过反射闭合泛型方法。
///     若 provider 希望被默认 runtime 自动接线，还必须同时实现 <see cref="IEnumeratesCqrsNotificationInvokerDescriptors" />。
/// </remarks>
public interface ICqrsNotificationInvokerProvider
{
    /// <summary>
    ///     尝试为指定通知类型提供运行时调用元数据。
    /// </summary>
    /// <param name="notificationType">通知运行时类型。</param>
    /// <param name="descriptor">命中时返回的 notification invoker 元数据。</param>
    /// <returns>若当前 provider 可处理该通知类型则返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    bool TryGetDescriptor(
        Type notificationType,
        out CqrsNotificationInvokerDescriptor? descriptor);
}
