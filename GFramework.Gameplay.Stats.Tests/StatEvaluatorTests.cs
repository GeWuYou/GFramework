// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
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
}
