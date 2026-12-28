// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

namespace GFramework.Testing.Fuzzing;

/// <summary>
///     定义模糊测试状态不变量预言机契约：在每个状态转换前后校验核心游戏规则是否保持成立。
/// </summary>
/// <typeparam name="TState">被测模拟或领域状态类型。</typeparam>
public interface IInvariantOracle<in TState>
{
    /// <summary>获取用于报告与复现日志的预言机唯一名称。</summary>
    string Name
    {
        get;
    }

    /// <summary>检查当前状态是否满足不变量；满足返回 <see langword="null" />，违例返回结构化违例描述。</summary>
    /// <param name="state">当前被测状态。</param>
    /// <param name="stepIndex">当前步骤编号（0 表示初始态，大于 0 表示第 N 步动作执行后）。</param>
    /// <returns>违例信息，或 <see langword="null" />。</returns>
    InvariantViolation? Evaluate(TState state, int stepIndex);
}
