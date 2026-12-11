// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Host;

/// <summary>
///     包含宿主生命周期边界捕获到的未处理异常信息的事件参数。
/// </summary>
/// <param name="exception">宿主边界观测到的异常。</param>
/// <exception cref="ArgumentNullException"><paramref name="exception" /> 为 <see langword="null" /> 时抛出。</exception>
public sealed class HostFailureEventArgs(Exception exception) : EventArgs
{
    /// <summary>
    ///     获取观测到的异常实例。
    /// </summary>
    public Exception Exception { get; } = exception ?? throw new ArgumentNullException(nameof(exception));
}
