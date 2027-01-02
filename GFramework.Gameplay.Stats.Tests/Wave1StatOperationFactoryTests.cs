// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using NUnit.Framework;

namespace GFramework.Gameplay.Stats.Tests;

/// <summary>
///     Verifies the semantic lower-bound (<see cref="StatOperation.Floor" />) and upper-bound
///     (<see cref="StatOperation.Ceiling" />) operation factories across stateless and container evaluation.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class Wave1StatOperationFactoryTests
{
    /// <summary>Floor maps to StatOperationKind.Maximum and guarantees a minimum lower bound.</summary>
    [TestCase(-5f, 10f, 10f)]
    [TestCase(10f, 10f, 10f)]
    [TestCase(25f, 10f, 25f)]
    public void Floor_ShouldEnforceLowerBound(float baseValue, float floorValue, float expected)
    {
        var op = StatOperation.Floor(floorValue);
        var evaluated = StatEvaluator.Evaluate(baseValue, [op]);

        Assert.Multiple(() =>
        {
            Assert.That(op, Is.EqualTo(new StatOperation(StatOperationKind.Maximum, floorValue)));
            Assert.That(op, Is.EqualTo(StatOperation.Max(floorValue)));
            Assert.That(evaluated, Is.EqualTo(expected));
        });
    }

    /// <summary>Ceiling maps to StatOperationKind.Minimum and guarantees a maximum upper bound.</summary>
    [TestCase(150f, 100f, 100f)]
    [TestCase(100f, 100f, 100f)]
    [TestCase(42f, 100f, 42f)]
    public void Ceiling_ShouldEnforceUpperBound(float baseValue, float ceilingValue, float expected)
    {
        var op = StatOperation.Ceiling(ceilingValue);
        var evaluated = StatEvaluator.Evaluate(baseValue, [op]);

        Assert.Multiple(() =>
        {
            Assert.That(op, Is.EqualTo(new StatOperation(StatOperationKind.Minimum, ceilingValue)));
            Assert.That(op, Is.EqualTo(StatOperation.Min(ceilingValue)));
            Assert.That(evaluated, Is.EqualTo(expected));
        });
    }

    /// <summary>Floor and Ceiling compose naturally in StatEvaluator to clamp into [floor, ceiling].</summary>
    [TestCase(5f, -20f, 1f, 10f, 100f, 10f)]
    [TestCase(50f, 10f, 1f, 10f, 100f, 60f)]
    [TestCase(80f, 10f, 2f, 10f, 100f, 100f)]
    public void FloorAndCeiling_ShouldClampEvaluatedRange(
        float baseValue,
        float flatBonus,
        float multiplier,
        float floorValue,
        float ceilingValue,
        float expected)
    {
        ReadOnlySpan<StatOperation> operations =
        [
            StatOperation.Add(flatBonus),
            StatOperation.Multiply(multiplier),
            StatOperation.Floor(floorValue),
            StatOperation.Ceiling(ceilingValue),
        ];

        var actual = StatEvaluator.Evaluate(baseValue, operations);

        Assert.That(actual, Is.EqualTo(expected));
    }

    /// <summary>StatContainer default bucket order applies Floor (400) before Ceiling (500) and records trace provenance.</summary>
    [Test]
    public void StatContainer_FloorAndCeiling_ShouldUseDefaultClampBucketsAndTrace()
    {
        var container = new StatContainer();
        container.SetBaseValue("CritChance", 0.05f);
        container.AddModifier(
            "CritChance",
            StatOperation.Ceiling(0.75f),
            new StatOperationSource("Hard Cap", SourceId: "rule.cap", Category: "Cap"));
        container.AddModifier(
            "CritChance",
            StatOperation.Floor(0.10f),
            new StatOperationSource("Base Floor", SourceId: "rule.floor", Category: "Floor"));

        var floored = container.GetValue("CritChance", out var floorTrace);
        container.AddModifier(
            "CritChance",
            StatOperation.Add(0.90f),
            new StatOperationSource("Frenzy", SourceId: "buff.frenzy", Category: "Buff"));
        var capped = container.GetValue("CritChance", out var capTrace);

        Assert.Multiple(() =>
        {
            Assert.That(floored, Is.EqualTo(0.10f).Within(1e-6f));
            Assert.That(floorTrace.Steps[0].Operation, Is.EqualTo(StatOperation.Floor(0.10f)));
            Assert.That(floorTrace.Steps[1].Operation, Is.EqualTo(StatOperation.Ceiling(0.75f)));
            Assert.That(capped, Is.EqualTo(0.75f).Within(1e-6f));
            Assert.That(capTrace.Steps, Has.Count.EqualTo(3));
            Assert.That(capTrace.Steps[2].SourceId, Is.EqualTo("rule.cap"));
        });
    }
}
