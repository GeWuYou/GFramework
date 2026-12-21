// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs;

/// <summary>
///     描述单个 notification 类型与其 generated invoker 元数据之间的映射条目。
/// </summary>
public sealed record CqrsNotificationInvokerDescriptorEntry
{
    /// <summary>
    ///     初始化 notification invoker 描述符映射条目。
    /// </summary>
    /// <param name="notificationType">通知运行时类型。</param>
    /// <param name="descriptor">对应的 generated notification invoker 描述符。</param>
    /// <exception cref="ArgumentNullException">
    ///     当 <paramref name="notificationType" /> 或 <paramref name="descriptor" /> 为 <see langword="null" /> 时抛出。
    /// </exception>
    public CqrsNotificationInvokerDescriptorEntry(
        Type notificationType,
        CqrsNotificationInvokerDescriptor descriptor)
    {
        NotificationType = notificationType ?? throw new ArgumentNullException(nameof(notificationType));
        Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
    }

    /// <summary>
    ///     获取通知运行时类型。
    /// </summary>
    public Type NotificationType
    {
        get;
    }

    /// <summary>
    ///     获取对应的 generated notification invoker 描述符。
    /// </summary>
    public CqrsNotificationInvokerDescriptor Descriptor
    {
        get;
    }
}
