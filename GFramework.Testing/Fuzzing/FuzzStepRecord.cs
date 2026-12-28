// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Testing.Fuzzing;

/// <summary>
///     记录模糊测试中单步执行的动作及其可读描述，用于构造可回放的失败复现日志。
/// </summary>
/// <typeparam name="TAction">动作载荷类型。</typeparam>
/// <param name="StepIndex">从 1 开始的步骤编号。</param>
/// <param name="Action">本次执行的动作实例。</param>
/// <param name="Description">经格式化后的动作文本描述。</param>
public sealed record FuzzStepRecord<TAction>(
    int StepIndex,
    TAction Action,
    string Description);
