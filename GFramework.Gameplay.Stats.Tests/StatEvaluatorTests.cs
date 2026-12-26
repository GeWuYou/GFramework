// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GFramework.Gameplay.Stats.Tests;

/// <summary>Verifies the public ordering and arithmetic contract of the stat evaluator.</summary>
[TestFixture]
[Category("Unit")]
public sealed class StatEvaluatorTests
{
    /// <summary>An empty sequence is the identity.</summary>
    [Test]
    public void EmptySequenceReturnsBaseValue()
    {
        Assert.That(StatEvaluator.Evaluate(-4f, []), Is.EqualTo(-4f));
    }

    /// <summary>Arithmetic preserves the caller's ordering.</summary>
    [Test]
    public void AppliesOperationsInGivenOrder()
    {
        var result = StatEvaluator.Evaluate(10f,
        [
            new(StatOperationKind.Add, 2f),
            new(StatOperationKind.Multiply, 2f),
            new(StatOperationKind.Minimum, 18f),
            new(StatOperationKind.Maximum, 20f),
        ]);
        Assert.That(result, Is.EqualTo(20f));
        Assert.That(StatEvaluator.Evaluate(10f,
        [
            new(StatOperationKind.Multiply, 2f),
            new(StatOperationKind.Add, 2f),
        ]), Is.EqualTo(22f));
    }

    /// <summary>Minimum caps values above the operand and preserves lower values.</summary>
    [TestCase(24f, 18f, 18f)]
    [TestCase(12f, 18f, 12f)]
    public void MinimumAppliesAnUpperBound(float baseValue, float upperBound, float expected)
    {
        var result = StatEvaluator.Evaluate(baseValue, [new(StatOperationKind.Minimum, upperBound)]);

        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>Unsupported operators are rejected at the public boundary.</summary>
    [Test]
    public void RejectsUnknownOperation()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => StatEvaluator.Evaluate(1f, [new((StatOperationKind)100, 1f)]));
    }

    /// <summary>Numbers preserve the documented floating-point arithmetic.</summary>
    [Test]
    public void PreservesFloatingPointArithmetic()
    {
        Assert.That(StatEvaluator.Evaluate(float.MaxValue, [new(StatOperationKind.Multiply, 2f)]),
            Is.EqualTo(float.PositiveInfinity));
        Assert.That(StatEvaluator.Evaluate(1f, [new(StatOperationKind.Maximum, float.NaN)]), Is.NaN);
    }

    /// <summary>Static factories produce the exact same operations as direct construction.</summary>
    [Test]
    public void StaticFactoriesConstructExpectedOperations()
    {
        Assert.Multiple(() =>
        {
            Assert.That(StatOperation.Add(3f), Is.EqualTo(new StatOperation(StatOperationKind.Add, 3f)));
            Assert.That(StatOperation.Multiply(1.5f), Is.EqualTo(new StatOperation(StatOperationKind.Multiply, 1.5f)));
            Assert.That(StatOperation.Min(10f), Is.EqualTo(new StatOperation(StatOperationKind.Minimum, 10f)));
            Assert.That(StatOperation.Max(1f), Is.EqualTo(new StatOperation(StatOperationKind.Maximum, 1f)));
        });
    }

    /// <summary>EvaluateWithTrace records base value, per-step deltas, optional labels, and final value.</summary>
    [Test]
    public void EvaluateWithTraceRecordsStepsAndLabels()
    {
        ReadOnlySpan<StatOperation> operations =
        [
            StatOperation.Add(4f),
            StatOperation.Multiply(1.5f),
            StatOperation.Min(20f),
            StatOperation.Max(22f),
        ];
        ReadOnlySpan<string?> labels = ["barrel", "aura", "cap", "floor"];

        var trace = StatEvaluator.EvaluateWithTrace(10f, operations, labels);

        Assert.Multiple(() =>
        {
            Assert.That(trace.BaseValue, Is.EqualTo(10f));
            Assert.That(trace.FinalValue, Is.EqualTo(22f));
            Assert.That(trace.Steps, Has.Count.EqualTo(4));
            Assert.That(trace.Steps[0], Is.EqualTo(new StatTraceEntry(0, StatOperation.Add(4f), 10f, 14f, "barrel")));
            Assert.That(trace.Steps[0].Delta, Is.EqualTo(4f));
            Assert.That(trace.Steps[1], Is.EqualTo(new StatTraceEntry(1, StatOperation.Multiply(1.5f), 14f, 21f, "aura")));
            Assert.That(trace.Steps[1].Delta, Is.EqualTo(7f));
            Assert.That(trace.Steps[2], Is.EqualTo(new StatTraceEntry(2, StatOperation.Min(20f), 21f, 20f, "cap")));
            Assert.That(trace.Steps[2].Delta, Is.EqualTo(-1f));
            Assert.That(trace.Steps[3], Is.EqualTo(new StatTraceEntry(3, StatOperation.Max(22f), 20f, 22f, "floor")));
            Assert.That(trace.Steps[3].Delta, Is.EqualTo(2f));
        });
    }

    /// <summary>EvaluateWithTrace handles empty spans, omitted labels, and validates mismatched labels or invalid operations.</summary>
    [Test]
    public void EvaluateWithTraceValidatesEmptyAndInvalidInputs()
    {
        var empty = StatEvaluator.EvaluateWithTrace(5f, []);
        var unlabeled = StatEvaluator.EvaluateWithTrace(5f, [StatOperation.Add(2f)]);

        Assert.Multiple(() =>
        {
            Assert.That(empty.BaseValue, Is.EqualTo(5f));
            Assert.That(empty.FinalValue, Is.EqualTo(5f));
            Assert.That(empty.Steps, Is.Empty);
            Assert.That(unlabeled.FinalValue, Is.EqualTo(7f));
            Assert.That(unlabeled.Steps[0].Label, Is.Null);
            Assert.Throws<ArgumentException>(() =>
                StatEvaluator.EvaluateWithTrace(5f, [StatOperation.Add(1f), StatOperation.Multiply(2f)], ["only-one"]));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                StatEvaluator.EvaluateWithTrace(5f, [new((StatOperationKind)99, 1f)]));
        });
    }

    /// <summary>StatEvaluationTrace defensively copies caller-supplied step lists so later mutations cannot alter Steps.</summary>
    [Test]
    public void StatEvaluationTraceConstructorDefensivelyCopiesSteps()
    {
        var mutableSteps = new List<StatTraceEntry>
        {
            new(0, StatOperation.Add(5f), 10f, 15f, "bonus"),
        };

        var trace = new StatEvaluationTrace(10f, 15f, mutableSteps);
        mutableSteps.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(trace.Steps, Has.Count.EqualTo(1));
            Assert.That(trace.Steps[0].OutputValue, Is.EqualTo(15f));
        });
    }

    /// <summary>Consecutive PercentAdd operations stack additively against the pre-run value, and Override replaces the running value.</summary>
    [Test]
    public void PercentAddStacksAdditivelyAndOverrideReplacesValue()
    {
        ReadOnlySpan<StatOperation> operations =
        [
            StatOperation.Add(20f),
            StatOperation.PercentAdd(0.2f),
            StatOperation.PercentAdd(0.3f),
            StatOperation.Multiply(2f),
            StatOperation.Override(42f),
        ];
        ReadOnlySpan<StatOperationSource> sources =
        [
            new("flat", "gear.ring", "Equipment"),
            new("aura_a", "buff.a", "Aura"),
            new("aura_b", "buff.b", "Aura"),
            new("crit", "combat.crit", "Combat"),
            new("freeze_value", "debuff.lock", "Status"),
        ];

        var evaluated = StatEvaluator.Evaluate(80f, operations);
        var trace = StatEvaluator.EvaluateWithSourceTrace(80f, operations, sources);
        var defaultTrace = StatEvaluator.EvaluateWithTrace(80f, operations, default);

        Assert.Multiple(() =>
        {
            Assert.That(evaluated, Is.EqualTo(42f));
            Assert.That(trace.FinalValue, Is.EqualTo(42f));
            Assert.That(defaultTrace.FinalValue, Is.EqualTo(42f));
            Assert.That(trace.Steps[1].OutputValue, Is.EqualTo(120f));
            Assert.That(trace.Steps[2].OutputValue, Is.EqualTo(150f));
            Assert.That(trace.Steps[2].Delta, Is.EqualTo(30f));
            Assert.That(trace.Steps[3].OutputValue, Is.EqualTo(300f));
            Assert.That(trace.Steps[4].SourceId, Is.EqualTo("debuff.lock"));
            Assert.That(trace.Steps[4].Category, Is.EqualTo("Status"));
        });
    }
}
