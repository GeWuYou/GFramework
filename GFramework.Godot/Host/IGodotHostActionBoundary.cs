// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Godot.Host;

/// <summary>
///     表示能够以宿主受控边界执行与观测异步动作的内部宿主契约（由 <see cref="GodotGameHost" /> 实现，并可在无引擎单元测试中替身验证）。
/// </summary>
internal interface IGodotHostActionBoundary
{
    /// <summary>
    ///     尝试在宿主受控互斥动作边界内调度异步动作。
    /// </summary>
    /// <param name="action">要执行的异步动作委托。</param>
    /// <returns>满足准入条件并已调度时返回 <see langword="true" />。</returns>
    bool TryRequestHostAction(Func<Task> action);

    /// <summary>
    ///     在宿主互斥动作槽位已被占用或正处于关闭确认期间，仍以宿主异常观测边界派发交互式 UI 动作（例如关闭当前确认框），
    ///     避免交互对话框因互斥槽位拒绝输入而死锁。
    /// </summary>
    /// <param name="action">要执行的异步 UI 动作委托。</param>
    void ObserveUiAction(Func<Task> action);
}
