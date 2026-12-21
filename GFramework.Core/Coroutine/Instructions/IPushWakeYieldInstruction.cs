// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Coroutine;

namespace GFramework.Core.Coroutine.Instructions;

/// <summary>
///     支持推模式唤醒的内部等待指令契约，允许调度器在等待尚未完成时将协程移出活跃队列，
///     仅在事件源触发时经由无锁队列安全唤醒。
/// </summary>
internal interface IPushWakeYieldInstruction : IYieldInstruction
{
    /// <summary>
    ///     尝试注册一次性唤醒回调；若指令已完成或已释放则必须返回 <see langword="false" />。
    /// </summary>
    /// <param name="callback">事件触发时在锁外调用的静态回调。</param>
    /// <param name="state">传递给回调的不可变状态对象。</param>
    /// <returns>成功挂载唤醒回调时返回 <see langword="true" />；否则返回 <see langword="false" />。</returns>
    bool TryRegisterWake(Action<object?> callback, object? state);

    /// <summary>
    ///     解除已注册的唤醒回调引用，供调度器在取消、替换或终结时调用。
    /// </summary>
    void ClearWake();
}
