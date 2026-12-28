// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;

namespace GFramework.Testing.Fuzzing;

/// <summary>
///     表示一次模糊测试执行（<see cref="MonkeyFuzzRunner{TState, TAction}.Run" />）的完整结果快照。
/// </summary>
/// <typeparam name="TState">被测状态类型。</typeparam>
/// <typeparam name="TAction">驱动动作类型。</typeparam>
/// <param name="Seed">本次运行使用的 64 位种子。</param>
/// <param name="ExecutedSteps">实际执行的动作步数。</param>
/// <param name="FinalState">停止时的最终状态实例。</param>
/// <param name="ReproLog">包含完整轨迹、违例与异常的复现日志。</param>
public sealed record MonkeyFuzzResult<TState, TAction>(
    ulong Seed,
    int ExecutedSteps,
    TState FinalState,
    FuzzReproLog<TAction> ReproLog)
{
    /// <summary>获取本次运行是否完全通过所有不变量检查且未发生未处理异常。</summary>
    public bool Passed => ReproLog.Passed;

    /// <summary>获取捕获到的全部不变量违例集合。</summary>
    public IReadOnlyList<InvariantViolation> Violations => ReproLog.Violations;

    /// <summary>获取捕获到的未处理异常（如有）。</summary>
    public Exception? UnhandledException => ReproLog.UnhandledException;
}
