// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace GFramework.Testing.Fuzzing;

/// <summary>
///     通用的确定性播种猴子模糊测试驱动器：
///     按确定性随机流反复挑选并施加动作，每步校验全部 <see cref="IInvariantOracle{TState}" /> 不变量，
///     并在发现违例或异常时生成可回放的 <see cref="FuzzReproLog{TAction}" />。
/// </summary>
/// <typeparam name="TState">被测领域或模拟状态类型。</typeparam>
/// <typeparam name="TAction">单步可施加的动作类型。</typeparam>
public sealed class MonkeyFuzzRunner<TState, TAction>
{
    private readonly Func<ulong, TState> _stateFactory;
    private readonly Func<TState, FuzzRandom, (bool HasAction, TAction Action)> _actionSelector;
    private readonly Action<TState, TAction> _applyAction;
    private readonly IReadOnlyList<IInvariantOracle<TState>> _oracles;
    private readonly Func<TAction, string> _actionFormatter;

    /// <summary>
    ///     使用状态工厂、动作选择器、状态步进器与不变量预言机集合初始化模糊测试运行器。
    /// </summary>
    /// <param name="stateFactory">根据 64 位种子构造初始被测状态的工厂。</param>
    /// <param name="actionSelector">根据当前状态与确定性随机数流选择下一步动作的委托；返回 <c>HasAction = false</c> 时提前正常结束。</param>
    /// <param name="applyAction">将选中动作应用到当前状态的委托。</param>
    /// <param name="oracles">可选的不变量预言机集合。</param>
    /// <param name="actionFormatter">可选动作文本格式化器，用于生成可读复现日志。</param>
    public MonkeyFuzzRunner(
        Func<ulong, TState> stateFactory,
        Func<TState, FuzzRandom, (bool HasAction, TAction Action)> actionSelector,
        Action<TState, TAction> applyAction,
        IEnumerable<IInvariantOracle<TState>>? oracles = null,
        Func<TAction, string>? actionFormatter = null)
    {
        _stateFactory = stateFactory ?? throw new ArgumentNullException(nameof(stateFactory));
        _actionSelector = actionSelector ?? throw new ArgumentNullException(nameof(actionSelector));
        _applyAction = applyAction ?? throw new ArgumentNullException(nameof(applyAction));
        _oracles = oracles is null ? [] : [.. oracles];
        _actionFormatter = actionFormatter ?? (static action => action?.ToString() ?? "<null>");
    }

    /// <summary>
    ///     使用总能产出有效动作的简化动作选择器初始化模糊测试运行器。
    /// </summary>
    /// <param name="stateFactory">根据 64 位种子构造初始状态的工厂。</param>
    /// <param name="actionSelector">根据当前状态与确定性随机数流返回下一步动作的委托。</param>
    /// <param name="applyAction">将动作应用到状态的委托。</param>
    /// <param name="oracles">可选的不变量预言机集合。</param>
    /// <param name="actionFormatter">可选动作文本格式化器。</param>
    public MonkeyFuzzRunner(
        Func<ulong, TState> stateFactory,
        Func<TState, FuzzRandom, TAction> actionSelector,
        Action<TState, TAction> applyAction,
        IEnumerable<IInvariantOracle<TState>>? oracles = null,
        Func<TAction, string>? actionFormatter = null)
        : this(
            stateFactory,
            WrapAlwaysAvailableSelector(actionSelector ?? throw new ArgumentNullException(nameof(actionSelector))),
            applyAction,
            oracles,
            actionFormatter)
    {
    }

    /// <summary>以给定配置执行单次确定性模糊测试并返回完整结果与复现日志。</summary>
    /// <param name="options">可选执行参数；为空时使用默认配置。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>包含最终状态、违例与复现日志的执行结果。</returns>
    public MonkeyFuzzResult<TState, TAction> Run(
        MonkeyFuzzOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var resolved = options ?? new MonkeyFuzzOptions();
        var startedAt = DateTimeOffset.UtcNow;
        var stopwatch = Stopwatch.StartNew();

        var rng = new FuzzRandom(resolved.Seed);
        var state = _stateFactory(resolved.Seed);
        var steps = new List<FuzzStepRecord<TAction>>(Math.Min(resolved.MaxSteps, 256));
        var violations = new List<InvariantViolation>();
        Exception? unhandled = null;

        var shouldContinue = !resolved.CheckInvariantsBeforeFirstStep ||
                             EvaluateOracles(state, stepIndex: 0, violations, resolved.StopOnFirstViolation);

        if (shouldContinue)
        {
            unhandled = ExecuteSteps(state, rng, resolved, steps, violations, cancellationToken);
        }

        stopwatch.Stop();
        var log = new FuzzReproLog<TAction>(
            resolved.Seed,
            steps,
            violations,
            unhandled,
            startedAt,
            stopwatch.Elapsed);

        return new MonkeyFuzzResult<TState, TAction>(resolved.Seed, steps.Count, state, log);
    }

    /// <summary>对一组种子依次执行模糊测试并按相同顺序返回结果列表。</summary>
    /// <param name="seeds">待执行的 64 位种子序列。</param>
    /// <param name="baseOptions">基础配置（其中 <see cref="MonkeyFuzzOptions.Seed" /> 会被逐项替换）。</param>
    /// <param name="cancellationToken">可选取消令牌。</param>
    /// <returns>与种子序列一一对应的结果列表。</returns>
    public IReadOnlyList<MonkeyFuzzResult<TState, TAction>> RunSeeds(
        IEnumerable<ulong> seeds,
        MonkeyFuzzOptions? baseOptions = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(seeds);
        var template = baseOptions ?? new MonkeyFuzzOptions();
        var results = new List<MonkeyFuzzResult<TState, TAction>>();
        foreach (var seed in seeds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            results.Add(Run(template with { Seed = seed }, cancellationToken));
        }

        return results;
    }

    private Exception? ExecuteSteps(
        TState state,
        FuzzRandom rng,
        MonkeyFuzzOptions options,
        List<FuzzStepRecord<TAction>> steps,
        List<InvariantViolation> violations,
        CancellationToken cancellationToken)
    {
        for (var step = 1; step <= options.MaxSteps; step++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (hasAction, action) = _actionSelector(state, rng);
            if (!hasAction)
            {
                break;
            }

            steps.Add(new FuzzStepRecord<TAction>(step, action, _actionFormatter(action)));
            try
            {
                _applyAction(state, action);
            }
            catch (Exception ex) when (options.CatchActionExceptions && ex is not OperationCanceledException)
            {
                return ex;
            }

            if (!EvaluateOracles(state, step, violations, options.StopOnFirstViolation))
            {
                break;
            }
        }

        return null;
    }

    private bool EvaluateOracles(
        TState state,
        int stepIndex,
        List<InvariantViolation> violations,
        bool stopOnFirstViolation)
    {
        foreach (var oracle in _oracles)
        {
            var violation = oracle.Evaluate(state, stepIndex);
            if (violation is null)
            {
                continue;
            }

            violations.Add(violation);
            if (stopOnFirstViolation)
            {
                return false;
            }
        }

        return true;
    }

    private static Func<TState, FuzzRandom, (bool HasAction, TAction Action)> WrapAlwaysAvailableSelector(
        Func<TState, FuzzRandom, TAction> selector)
    {
        return (state, rng) => (true, selector(state, rng));
    }
}
