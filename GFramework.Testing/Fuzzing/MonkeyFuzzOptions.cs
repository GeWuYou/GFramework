// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Testing.Fuzzing;

/// <summary>
///     配置 <see cref="MonkeyFuzzRunner{TState, TAction}" /> 的单次模糊测试执行参数。
/// </summary>
public sealed record MonkeyFuzzOptions
{
    private int _maxSteps = 500;

    /// <summary>获取或设置 64 位确定性随机种子（默认 1）。</summary>
    public ulong Seed { get; init; } = 1UL;

    /// <summary>获取或设置最大执行步数（默认 500，必须大于等于 0）。</summary>
    /// <exception cref="ArgumentOutOfRangeException">值小于 0 时抛出。</exception>
    public int MaxSteps
    {
        get => _maxSteps;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _maxSteps = value;
        }
    }

    /// <summary>获取或设置首次检测到不变量违例时是否立即终止本轮执行（默认 <see langword="true" />）。</summary>
    public bool StopOnFirstViolation { get; init; } = true;

    /// <summary>获取或设置在执行第一步动作前是否先验证初始状态不变量（默认 <see langword="true" />）。</summary>
    public bool CheckInvariantsBeforeFirstStep { get; init; } = true;

    /// <summary>获取或设置是否捕获应用动作时抛出的异常并写入复现日志（默认 <see langword="true" />）。</summary>
    public bool CatchActionExceptions { get; init; } = true;
}
