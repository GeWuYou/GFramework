// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Host;

/// <summary>
///     包含宿主优雅关闭完成时的最终退出码信息的事件参数。
/// </summary>
/// <param name="exitCode">最终退出码。</param>
public sealed class HostShutdownEventArgs(int exitCode) : EventArgs
{
    /// <summary>
    ///     获取宿主优雅关闭完成时的最终退出码。
    /// </summary>
    public int ExitCode { get; } = exitCode;
}
