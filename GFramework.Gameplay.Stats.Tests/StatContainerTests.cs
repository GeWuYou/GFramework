// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace GFramework.Gameplay.Stats.Tests;

/// <summary>
///     Verifies <see cref="StatContainer" />, <see cref="StatModifierHandle" />, <see cref="StatModifierEntry" />,
///     and <see cref="StatContainerSnapshot" /> bucketed ordering, dirty caching, source cleanup, and traces.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class StatContainerTests
{
    /// <summary>Verifies base value CRUD, removal, and missing-key behavior.</summary>
    [Test]
    public void BaseValueOperations_Should_ManageStatsAndValidateKeys()
    {
        var container = new StatContainer();
        container.SetBaseValue("Attack", 25f);
        container.SetBaseValue("Defense", 10f);

        var foundAttack = container.TryGetBaseValue("Attack", out var attackBase);
        var foundMissing = container.TryGetBaseValue("Speed", out var missingBase);
        var removedDefense = container.RemoveStat("Defense");
        var removedAgain = container.RemoveStat("Defense");

        Assert.Multiple(() =>
        {
            Assert.That(foundAttack, Is.True);
            Assert.That(attackBase, Is.EqualTo(25f));
            Assert.That(foundMissing, Is.False);
            Assert.That(missingBase, Is.Zero);
            Assert.That(container.GetBaseValue("Attack"), Is.EqualTo(25f));
            Assert.That(removedDefense, Is.True);
            Assert.That(removedAgain, Is.False);
            Assert.That(container.StatCount, Is.EqualTo(1));
            Assert.That(container.ContainsStat("Attack"), Is.True);
            Assert.That(container.ContainsStat("Defense"), Is.False);
            Assert.Throws<KeyNotFoundException>(() => _ = container.GetBaseValue("Defense"));
            Assert.Throws<KeyNotFoundException>(() => _ = container.GetValue("Defense"));
            Assert.Throws<ArgumentException>(() => container.SetBaseValue(" ", 1f));
        });
    }

    /// <summary>Verifies default bucketed ordering groups Add, PercentAdd, Multiply, clamps, and Override deterministically.</summary>
    [Test]
    public void AddModifier_DefaultBuckets_Should_EvaluateInCanonicalPhaseOrderRegardlessOfInsertionOrder()
    {
        var container = new StatContainer();
        container.SetBaseValue("Attack", 100f);

        // Intentionally insert in scrambled runtime order:
        container.AddModifier("Attack", StatOperation.Multiply(2f), new StatOperationSource("Crit", "buff.crit", "Combat"));
        container.AddModifier("Attack", StatOperation.PercentAdd(0.2f), new StatOperationSource("AuraA", "aura.a", "Aura"));
        container.AddModifier("Attack", StatOperation.Add(20f), new StatOperationSource("Sword", "gear.sword", "Equipment"));
        container.AddModifier("Attack", StatOperation.PercentAdd(0.3f), new StatOperationSource("AuraB", "aura.b", "Aura"));
        container.AddModifier("Attack", StatOperation.Min(350f), new StatOperationSource("Cap", "rule.cap", "Rule"));

        // Expected: (100 + 20) = 120 -> PercentAdd(+0.2, +0.3 = +50%) => 180 -> Multiply(2) => 360 -> Min(350) => 350.
        var evaluated = container.GetValue("Attack", out var trace);

        Assert.Multiple(() =>
        {
            Assert.That(evaluated, Is.EqualTo(350f));
            Assert.That(trace.BaseValue, Is.EqualTo(100f));
            Assert.That(trace.FinalValue, Is.EqualTo(350f));
            Assert.That(trace.Steps, Has.Count.EqualTo(5));
            Assert.That(trace.Steps[0].Operation, Is.EqualTo(StatOperation.Add(20f)));
            Assert.That(trace.Steps[0].SourceId, Is.EqualTo("gear.sword"));
            Assert.That(trace.Steps[1].Operation, Is.EqualTo(StatOperation.PercentAdd(0.2f)));
            Assert.That(trace.Steps[2].Operation, Is.EqualTo(StatOperation.PercentAdd(0.3f)));
            Assert.That(trace.Steps[2].OutputValue, Is.EqualTo(180f));
            Assert.That(trace.Steps[3].OutputValue, Is.EqualTo(360f));
            Assert.That(trace.Steps[4].OutputValue, Is.EqualTo(350f));
        });
    }

    /// <summary>Verifies explicit bucket order overrides default phase ordering and preserves insertion order within a bucket.</summary>
    [Test]
    public void AddModifier_ExplicitOrder_Should_OverrideDefaultBucketsAndPreserveInsertionTieBreaker()
    {
        var container = new StatContainer();
        container.SetBaseValue("Power", 10f);

        var postMultFlat = container.AddModifier("Power", StatOperation.Add(5f), order: 350);
        var mult = container.AddModifier("Power", StatOperation.Multiply(2f), order: 300);
        var preOverride = container.AddModifier("Power", StatOperation.Override(40f), order: 50);

        // Order: 50 (Override 40) -> 300 (Multiply 2 => 80) -> 350 (Add 5 => 85).
        var value = container.GetValue("Power");
        var modifiers = container.GetModifiers("Power");

        Assert.Multiple(() =>
        {
            Assert.That(value, Is.EqualTo(85f));
            Assert.That(modifiers, Has.Count.EqualTo(3));
            Assert.That(modifiers[0].Handle, Is.EqualTo(preOverride));
            Assert.That(modifiers[1].Handle, Is.EqualTo(mult));
            Assert.That(modifiers[2].Handle, Is.EqualTo(postMultFlat));
        });
    }

    /// <summary>Verifies per-stat dirty flags isolate invalidation and avoid unnecessary recalculation on unchanged base values.</summary>
    [Test]
    public void DirtyCaching_Should_TrackPerStatInvalidationIndependently()
    {
        var container = new StatContainer();
        container.SetBaseValue("Attack", 10f);
        container.SetBaseValue("Armor", 20f);

        Assert.Multiple(() =>
        {
            Assert.That(container.IsDirty("Attack"), Is.True);
            Assert.That(container.IsDirty("Armor"), Is.True);
        });

        Assert.That(container.GetValue("Attack"), Is.EqualTo(10f));
        Assert.That(container.GetValue("Armor"), Is.EqualTo(20f));
        Assert.Multiple(() =>
        {
            Assert.That(container.IsDirty("Attack"), Is.False);
            Assert.That(container.IsDirty("Armor"), Is.False);
        });

        // Re-setting the exact same base value keeps the stat clean.
        container.SetBaseValue("Attack", 10f);
        Assert.That(container.IsDirty("Attack"), Is.False);

        // Mutating Attack must not dirty Armor.
        var handle = container.AddModifier("Attack", StatOperation.Add(5f));
        Assert.Multiple(() =>
        {
            Assert.That(container.IsDirty("Attack"), Is.True);
            Assert.That(container.IsDirty("Armor"), Is.False);
            Assert.That(container.GetValue("Attack"), Is.EqualTo(15f));
            Assert.That(container.IsDirty("Attack"), Is.False);
        });

        Assert.That(container.RemoveModifier(handle), Is.True);
        Assert.Multiple(() =>
        {
            Assert.That(container.IsDirty("Attack"), Is.True);
            Assert.That(container.IsDirty("Armor"), Is.False);
            Assert.That(container.GetValue("Attack"), Is.EqualTo(10f));
        });
    }

    /// <summary>Verifies handle removal, source bulk removal across multiple stats, and modifier clearing.</summary>
    [Test]
    public void RemoveModifierAndClearSource_Should_RemoveOnlyTargetedEntries()
    {
        var container = new StatContainer();
        container.SetBaseValue("Attack", 10f);
        container.SetBaseValue("Speed", 5f);

        var ringSource = new StatOperationSource("Swift Ring", "gear.ring", "Equipment");
        var buffSource = new StatOperationSource("Haste", "buff.haste", "Buff");

        var ringAtk = container.AddModifier("Attack", StatOperation.Add(4f), ringSource);
        _ = container.AddModifier("Speed", StatOperation.Add(2f), ringSource);
        var buffSpd = container.AddModifier("Speed", StatOperation.Multiply(2f), buffSource);

        Assert.Multiple(() =>
        {
            Assert.That(container.ModifierCount, Is.EqualTo(3));
            Assert.That(container.GetValue("Attack"), Is.EqualTo(14f));
            Assert.That(container.GetValue("Speed"), Is.EqualTo(14f));
        });

        var clearedRing = container.ClearSource("gear.ring");
        var clearedAgain = container.ClearSource("gear.ring");
        var removeAlreadyCleared = container.RemoveModifier(ringAtk);
        var removeInvalid = container.RemoveModifier(StatModifierHandle.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(clearedRing, Is.EqualTo(2));
            Assert.That(clearedAgain, Is.Zero);
            Assert.That(removeAlreadyCleared, Is.False);
            Assert.That(removeInvalid, Is.False);
            Assert.That(container.ModifierCount, Is.EqualTo(1));
            Assert.That(container.GetValue("Attack"), Is.EqualTo(10f));
            Assert.That(container.GetValue("Speed"), Is.EqualTo(10f));
            Assert.That(container.RemoveModifier(buffSpd), Is.True);
            Assert.That(container.GetValue("Speed"), Is.EqualTo(5f));
        });
    }

    /// <summary>Verifies ClearModifiers preserves base values and CaptureSnapshot produces an isolated immutable snapshot.</summary>
    [Test]
    public void CaptureSnapshotAndClearModifiers_Should_PreserveBaseValuesAndIsolateSnapshot()
    {
        var container = new StatContainer();
        container.SetBaseValue("Health", 100f);
        container.AddModifier("Health", StatOperation.Add(50f), new StatOperationSource("Armor", "gear.chest"));
        container.AddModifier("Mana", StatOperation.Add(30f), new StatOperationSource("Amulet", "gear.amulet"));

        var snapshot = container.CaptureSnapshot();
        var clearedCount = container.ClearModifiers();
        container.SetBaseValue("Health", 200f);

        Assert.Multiple(() =>
        {
            Assert.That(clearedCount, Is.EqualTo(2));
            Assert.That(container.ModifierCount, Is.Zero);
            Assert.That(container.GetValue("Health"), Is.EqualTo(200f));
            Assert.That(container.GetValue("Mana"), Is.Zero);
            Assert.That(snapshot.Count, Is.EqualTo(2));
            Assert.That(snapshot.GetValue("Health"), Is.EqualTo(150f));
            Assert.That(snapshot.GetBaseValue("Health"), Is.EqualTo(100f));
            Assert.That(snapshot.GetValue("Mana"), Is.EqualTo(30f));
            Assert.That(snapshot.GetBaseValue("Mana"), Is.Zero);
            Assert.That(snapshot.TryGetValue("Missing", out _), Is.False);
            Assert.Throws<KeyNotFoundException>(() => _ = snapshot.GetValue("Missing"));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                container.AddModifier("Health", new StatOperation((StatOperationKind)999, 1f)));
        });
    }
}
