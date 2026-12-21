// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Cqrs;

/// <summary>
///     为 generated notification invoker provider 暴露可枚举描述符集合的辅助契约。
/// </summary>
public interface IEnumeratesCqrsNotificationInvokerDescriptors
{
    /// <summary>
    ///     返回当前 provider 可声明的全部 notification invoker 描述符条目。
    /// </summary>
    /// <returns>按 provider 定义顺序枚举的描述符条目集合。</returns>
    IReadOnlyList<CqrsNotificationInvokerDescriptorEntry> GetDescriptors();
}
