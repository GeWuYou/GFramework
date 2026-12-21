// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Coroutine;

namespace GFramework.Core.Coroutine.Instructions;

/// <summary>
///     提供可跨协程安全复用的无状态等待指令实例，避免热路径重复堆分配。
/// </summary>
public static class CoroutineYield
{
    /// <summary>
    ///     获取无状态的下一帧等待指令单例。
    /// </summary>
    /// <remarks>
    ///     调度器在首次挂载等待（<c>initial: true</c>）时不会调用 <see cref="IYieldInstruction.Update" /> 或读取 <see cref="IYieldInstruction.IsDone" />，
    ///     因此该实例始终在下一帧唤醒，可安全在多个协程间共享而不产生额外堆分配。
    ///     需要可变单帧实例的场景仍可继续使用 <see cref="WaitForNextFrame" /> 或 <see cref="WaitOneFrame" />。
    /// </remarks>
    public static IYieldInstruction NextFrame { get; } = new StatelessNextFrameInstruction();

    /// <summary>
    ///     获取切换到 <see cref="CoroutineExecutionStage.Update" /> 阶段的无状态等待指令单例。
    /// </summary>
    public static IYieldInstruction SwitchToUpdate { get; } = new SwitchTo(CoroutineExecutionStage.Update);

    /// <summary>
    ///     获取切换到 <see cref="CoroutineExecutionStage.FixedUpdate" /> 阶段的无状态等待指令单例。
    /// </summary>
    public static IYieldInstruction SwitchToFixedUpdate { get; } = new SwitchTo(CoroutineExecutionStage.FixedUpdate);

    /// <summary>
    ///     获取切换到 <see cref="CoroutineExecutionStage.Deferred" /> 阶段的无状态等待指令单例。
    /// </summary>
    public static IYieldInstruction SwitchToDeferred { get; } = new SwitchTo(CoroutineExecutionStage.Deferred);

    /// <summary>
    ///     根据目标执行阶段返回可复用的 <see cref="SwitchTo" /> 单例实例。
    /// </summary>
    /// <param name="stage">目标宿主执行阶段。</param>
    /// <returns>对应的无状态阶段切换指令。</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="stage" /> 不是有效的宿主执行阶段。</exception>
    public static IYieldInstruction SwitchTo(CoroutineExecutionStage stage) => stage switch
    {
        CoroutineExecutionStage.Update => SwitchToUpdate,
        CoroutineExecutionStage.FixedUpdate => SwitchToFixedUpdate,
        CoroutineExecutionStage.Deferred => SwitchToDeferred,
        _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, "Unsupported coroutine execution stage."),
    };

    /// <summary>
    ///     始终报告已就绪的无状态单帧指令实现。
    /// </summary>
    private sealed class StatelessNextFrameInstruction : IYieldInstruction
    {
        /// <inheritdoc />
        public bool IsDone => true;

        /// <inheritdoc />
        public void Update(double deltaTime)
        {
            // 无状态单例无需累计时间。
        }
    }
}
