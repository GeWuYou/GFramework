// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Testing.Fuzzing;

/// <summary>
///     描述模糊测试期间某个不变量预言机（<see cref="IInvariantOracle{TState}" />）捕获到的一条违例记录。
/// </summary>
/// <param name="OracleName">触发违例的预言机名称。</param>
/// <param name="StepIndex">检测到违例时的步骤编号（0 表示初始状态检查，1..N 表示对应动作执行之后）。</param>
/// <param name="Message">人类可读的违例原因说明。</param>
/// <param name="Detail">可选的补充状态摘要或诊断上下文。</param>
public sealed record InvariantViolation(
    string OracleName,
    int StepIndex,
    string Message,
    string? Detail = null);
