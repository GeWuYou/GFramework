// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;

namespace GFramework.Testing.Fuzzing;

/// <summary>
///     基于委托快速构建 <see cref="IInvariantOracle{TState}" /> 的轻量适配器，便于在测试中内联声明不变量。
/// </summary>
/// <typeparam name="TState">被测状态类型。</typeparam>
public sealed class DelegateInvariantOracle<TState> : IInvariantOracle<TState>
{
    private readonly Func<TState, int, string?> _evaluator;

    /// <summary>
    ///     使用预言机名称与返回错误消息（通过时返回 <see langword="null" />）的委托创建不变量预言机。
    /// </summary>
    /// <param name="name">预言机名称。</param>
    /// <param name="evaluator">接收状态与步骤号并返回违例消息或 <see langword="null" /> 的委托。</param>
    public DelegateInvariantOracle(string name, Func<TState, int, string?> evaluator)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        _evaluator = evaluator ?? throw new ArgumentNullException(nameof(evaluator));
        Name = name;
    }

    /// <summary>
    ///     使用布尔断言委托创建不变量预言机；当 <paramref name="predicate" /> 返回 <see langword="false" /> 时上报违例。
    /// </summary>
    /// <param name="name">预言机名称。</param>
    /// <param name="predicate">不变量断言（返回 <see langword="true" /> 表示通过）。</param>
    /// <param name="failureMessage">断言失败时的说明文本。</param>
    public DelegateInvariantOracle(
        string name,
        Func<TState, bool> predicate,
        string failureMessage)
        : this(
            name,
            WrapPredicate(
                predicate ?? throw new ArgumentNullException(nameof(predicate)),
                ValidateMessage(failureMessage)))
    {
    }

    /// <inheritdoc />
    public string Name
    {
        get;
    }

    /// <inheritdoc />
    public InvariantViolation? Evaluate(TState state, int stepIndex)
    {
        var message = _evaluator(state, stepIndex);
        return string.IsNullOrEmpty(message)
            ? null
            : new InvariantViolation(Name, stepIndex, message);
    }

    private static string ValidateMessage(string failureMessage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(failureMessage);
        return failureMessage;
    }

    private static Func<TState, int, string?> WrapPredicate(Func<TState, bool> predicate, string failureMessage)
    {
        return (state, _) => predicate(state) ? null : failureMessage;
    }
}
