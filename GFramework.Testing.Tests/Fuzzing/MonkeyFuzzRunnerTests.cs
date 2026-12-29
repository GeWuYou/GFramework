// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using GFramework.Testing.Fuzzing;
using NUnit.Framework;

namespace GFramework.Testing.Tests.Fuzzing;

/// <summary>
///     验证 <see cref="MonkeyFuzzRunner{TState, TAction}" />、<see cref="IInvariantOracle{TState}" /> 与
///     <see cref="FuzzReproLog{TAction}" /> 的确定性复现、违例拦截与异常处理契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class MonkeyFuzzRunnerTests
{
    /// <summary>验证相同种子多次执行产生完全一致的动作轨迹与最终状态。</summary>
    [Test]
    public void Run_WithSameSeed_Should_ProduceIdenticalSequenceAndState()
    {
        var oracle = new DelegateInvariantOracle<CounterState>(
            "NonNegative",
            static state => state.Value >= 0,
            "Counter became negative.");

        var runner = new MonkeyFuzzRunner<CounterState, int>(
            stateFactory: static _ => new CounterState(),
            actionSelector: static (_, rng) => rng.NextInt(1, 5),
            applyAction: static (state, delta) => state.Value += delta,
            oracles: [oracle]);

        var first = runner.Run(new MonkeyFuzzOptions { Seed = 42UL, MaxSteps = 50 });
        var second = runner.Run(new MonkeyFuzzOptions { Seed = 42UL, MaxSteps = 50 });

        Assert.Multiple(() =>
        {
            Assert.That(first.Passed, Is.True);
            Assert.That(second.Passed, Is.True);
            Assert.That(first.ExecutedSteps, Is.EqualTo(50));
            Assert.That(first.FinalState.Value, Is.EqualTo(second.FinalState.Value));
            Assert.That(
                first.ReproLog.Steps.Select(static s => s.Action),
                Is.EqualTo(second.ReproLog.Steps.Select(static s => s.Action)));
        });
    }

    /// <summary>验证不变量违例触发早停并生成包含完整步骤与违例的 JSON/文本复现日志。</summary>
    [Test]
    public void Run_WhenInvariantViolated_Should_StopAndEmitReproLog()
    {
        var oracle = new DelegateInvariantOracle<CounterState>(
            "CapAtTen",
            static state => state.Value <= 10,
            "Counter exceeded maximum of 10.");

        var runner = new MonkeyFuzzRunner<CounterState, int>(
            stateFactory: static _ => new CounterState(),
            actionSelector: static (_, _) => 4,
            applyAction: static (state, delta) => state.Value += delta,
            oracles: [oracle],
            actionFormatter: static delta => string.Create(CultureInfo.InvariantCulture, $"+{delta}"));

        var result = runner.Run(new MonkeyFuzzOptions { Seed = 99UL, MaxSteps = 20, StopOnFirstViolation = true });

        Assert.Multiple(() =>
        {
            Assert.That(result.Passed, Is.False);
            Assert.That(result.ExecutedSteps, Is.EqualTo(3));
            Assert.That(result.Violations, Has.Count.EqualTo(1));
            Assert.That(result.Violations[0].OracleName, Is.EqualTo("CapAtTen"));
            Assert.That(result.Violations[0].StepIndex, Is.EqualTo(3));
            Assert.That(result.ReproLog.ToSummaryString(), Does.Contain("seed=99"));
        });

        using var doc = JsonDocument.Parse(result.ReproLog.ToJson());
        Assert.That(doc.RootElement.GetProperty("passed").GetBoolean(), Is.False);
        Assert.That(doc.RootElement.GetProperty("violations").GetArrayLength(), Is.EqualTo(1));
        Assert.That(doc.RootElement.GetProperty("steps").GetArrayLength(), Is.EqualTo(3));
    }

    /// <summary>验证动作执行抛出异常时会被捕获记录到复现日志中。</summary>
    [Test]
    public void Run_WhenActionThrows_Should_CaptureExceptionInReproLog()
    {
        var runner = new MonkeyFuzzRunner<CounterState, string>(
            stateFactory: static _ => new CounterState(),
            actionSelector: static (_, _) => "explode",
            applyAction: static (_, _) => throw new InvalidOperationException("Simulated crash"));

        var result = runner.Run(new MonkeyFuzzOptions { Seed = 7UL, MaxSteps = 10 });

        Assert.Multiple(() =>
        {
            Assert.That(result.Passed, Is.False);
            Assert.That(result.UnhandledException, Is.TypeOf<InvalidOperationException>());
            Assert.That(result.ExecutedSteps, Is.EqualTo(1));
        });
    }

    private sealed class CounterState
    {
        public int Value
        {
            get; set;
        }
    }
}
