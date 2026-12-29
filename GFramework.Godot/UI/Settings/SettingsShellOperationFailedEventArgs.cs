// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.UI.Settings;

/// <summary>
///     设置外壳异步应用、回滚或恢复默认操作失败时的事件参数。
/// </summary>
/// <param name="operationName">失败的操作名称（例如 <c>Apply</c>、<c>Revert</c>、<c>Reset</c>）。</param>
/// <param name="exception">触发失败的异常对象。</param>
public sealed class SettingsShellOperationFailedEventArgs(string operationName, Exception exception) : EventArgs
{
    /// <summary>获取失败的操作名称。</summary>
    public string OperationName { get; } = operationName;

    /// <summary>获取触发失败的异常实例。</summary>
    public Exception Exception { get; } = exception;
}
