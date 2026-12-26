// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using GFramework.Gameplay.Common;
using NUnit.Framework;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     Verifies <see cref="GameplayTag" />, <see cref="GameplayTagSet" />, <see cref="GameplayTagQuery" />,
///     and <see cref="GameplayTagQueryBuilder" /> parsing, hierarchy, reference counting, and query semantics.
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GameplayTagTests
{
    /// <summary>Verifies valid parsing from strings and spans as well as depth, parent, and empty defaults.</summary>
    [Test]
    public void GameplayTag_ParseAndHierarchyProperties_Should_ReturnCanonicalValues()
    {
        var empty = GameplayTag.Empty;
        var root = new GameplayTag("Status");
        var mid = GameplayTag.Parse("Status.Debuff");
        var leaf = GameplayTag.Parse("Status.Debuff.Burn_2-Fast".AsSpan());
        var parsedOk = GameplayTag.TryParse("Ability.Movement.Dash", out var dash);
        var spanParsedOk = GameplayTag.TryParse("Combat.Damage.Fire".AsSpan(), out var fire);

        Assert.Multiple(() =>
        {
            Assert.That(empty.IsEmpty, Is.True);
            Assert.That(empty.Value, Is.EqualTo(string.Empty));
            Assert.That(empty.Depth, Is.Zero);
            Assert.That(empty.Parent, Is.EqualTo(GameplayTag.Empty));
            Assert.That(root.IsEmpty, Is.False);
            Assert.That(root.Depth, Is.EqualTo(1));
            Assert.That(root.Parent, Is.EqualTo(GameplayTag.Empty));
            Assert.That(mid.Depth, Is.EqualTo(2));
            Assert.That(mid.Parent, Is.EqualTo(root));
            Assert.That(leaf.Depth, Is.EqualTo(3));
            Assert.That(leaf.Parent, Is.EqualTo(mid));
            Assert.That(leaf.ToString(), Is.EqualTo("Status.Debuff.Burn_2-Fast"));
            Assert.That(parsedOk, Is.True);
            Assert.That(dash.Value, Is.EqualTo("Ability.Movement.Dash"));
            Assert.That(spanParsedOk, Is.True);
            Assert.That(fire.Value, Is.EqualTo("Combat.Damage.Fire"));
        });
    }

    /// <summary>Verifies invalid tag formats are rejected by IsValid, TryParse, Parse, and the constructor.</summary>
    [TestCase("")]
    [TestCase(" ")]
    [TestCase(".Status")]
    [TestCase("Status.")]
    [TestCase("Status..Burn")]
    [TestCase("Status. Burn")]
    [TestCase("Status.Burn ")]
    [TestCase("Status/Burn")]
    [TestCase("Status.Burn!")]
    [TestCase("Status\tBurn")]
    public void GameplayTag_InvalidInputs_Should_BeRejected(string invalid)
    {
        var tryString = GameplayTag.TryParse(invalid, out var fromString);
        var trySpan = GameplayTag.TryParse(invalid.AsSpan(), out var fromSpan);

        Assert.Multiple(() =>
        {
            Assert.That(GameplayTag.IsValid(invalid.AsSpan()), Is.False);
            Assert.That(tryString, Is.False);
            Assert.That(fromString, Is.EqualTo(GameplayTag.Empty));
            Assert.That(trySpan, Is.False);
            Assert.That(fromSpan, Is.EqualTo(GameplayTag.Empty));
            Assert.Throws<ArgumentException>(() => _ = new GameplayTag(invalid));
            Assert.Throws<FormatException>(() => _ = GameplayTag.Parse(invalid));
            Assert.Throws<FormatException>(() => _ = GameplayTag.Parse(invalid.AsSpan()));
        });
    }

    /// <summary>Verifies null inputs are rejected by the constructor and Parse while TryParse returns false.</summary>
    [Test]
    public void GameplayTag_NullInput_Should_BeRejected()
    {
        var parsed = GameplayTag.TryParse((string?)null, out var tag);

        Assert.Multiple(() =>
        {
            Assert.That(parsed, Is.False);
            Assert.That(tag, Is.EqualTo(GameplayTag.Empty));
            Assert.Throws<ArgumentNullException>(() => _ = new GameplayTag(null!));
            Assert.Throws<ArgumentNullException>(() => _ = GameplayTag.Parse((string)null!));
        });
    }

    /// <summary>Verifies hierarchical matching, prefix boundary safety, parent/ancestor/descendant checks, and ordering.</summary>
    [Test]
    public void GameplayTag_MatchingAndComparison_Should_RespectSegmentBoundariesAndOrdinalOrder()
    {
        var status = new GameplayTag("Status");
        var debuff = new GameplayTag("Status.Debuff");
        var burn = new GameplayTag("Status.Debuff.Burn");
        var burning = new GameplayTag("Status.Debuff.Burning");
        var burnCopy = new GameplayTag("Status.Debuff.Burn");

        Assert.Multiple(() =>
        {
            Assert.That(burn.Matches(burnCopy), Is.True);
            Assert.That(burn.Matches(debuff), Is.True);
            Assert.That(burn.Matches(status), Is.True);
            Assert.That(status.Matches(burn), Is.False);
            Assert.That(burning.Matches(burn), Is.False);
            Assert.That(burn.MatchesExact(burnCopy), Is.True);
            Assert.That(burn.MatchesExact(debuff), Is.False);
            Assert.That(GameplayTag.Empty.Matches(GameplayTag.Empty), Is.False);
            Assert.That(GameplayTag.Empty.MatchesExact(GameplayTag.Empty), Is.False);
            Assert.That(burn.Matches(GameplayTag.Empty), Is.False);
            Assert.That(status.IsParentOf(debuff), Is.True);
            Assert.That(status.IsParentOf(burn), Is.False);
            Assert.That(status.IsAncestorOf(burn), Is.True);
            Assert.That(debuff.IsParentOf(burn), Is.True);
            Assert.That(burn.IsDescendantOf(status), Is.True);
            Assert.That(burn.IsDescendantOf(debuff), Is.True);
            Assert.That(burn.IsDescendantOf(burnCopy), Is.False);
            Assert.That(burn == burnCopy, Is.True);
            Assert.That(burn != debuff, Is.True);
            Assert.That(burn.GetHashCode(), Is.EqualTo(burnCopy.GetHashCode()));
            Assert.That(status < debuff, Is.True);
            Assert.That(burn <= burnCopy, Is.True);
            Assert.That(burning > burn, Is.True);
            Assert.That(burn >= debuff, Is.True);
        });
    }

    /// <summary>Verifies reference counting, hierarchical queries, removal, and snapshot capture on GameplayTagSet.</summary>
    [Test]
    public void GameplayTagSet_StackingAndHierarchicalLookups_Should_StayConsistent()
    {
        var status = new GameplayTag("Status");
        var debuff = new GameplayTag("Status.Debuff");
        var burn = new GameplayTag("Status.Debuff.Burn");
        var poison = new GameplayTag("Status.Debuff.Poison");

        var set = new GameplayTagSet();
        var afterFirstAdd = set.Add(burn);
        var afterMultiAdd = set.Add(burn, 2);
        set.Add(poison);

        Assert.Multiple(() =>
        {
            Assert.That(afterFirstAdd, Is.EqualTo(1));
            Assert.That(afterMultiAdd, Is.EqualTo(3));
            Assert.That(set.Count, Is.EqualTo(2));
            Assert.That(set.TotalCount, Is.EqualTo(4));
            Assert.That(set.GetCount(burn), Is.EqualTo(3));
            Assert.That(set.GetCount(debuff), Is.Zero);
            Assert.That(set.GetHierarchicalCount(debuff), Is.EqualTo(4));
            Assert.That(set.HasExactTag(burn), Is.True);
            Assert.That(set.HasExactTag(debuff), Is.False);
            Assert.That(set.HasTag(status), Is.True);
            Assert.That(set.HasTag(debuff), Is.True);
            Assert.That(set.HasTag(burn), Is.True);
        });

        var snapshot = set.CaptureSnapshot();
        var removedOne = set.Remove(burn);
        var removedAllBurn = set.RemoveAll(burn);
        var removedAbsent = set.Remove(burn);

        Assert.Multiple(() =>
        {
            Assert.That(removedOne, Is.True);
            Assert.That(removedAllBurn, Is.True);
            Assert.That(removedAbsent, Is.False);
            Assert.That(set.HasTag(burn), Is.False);
            Assert.That(set.HasTag(debuff), Is.True);
            Assert.That(set.Count, Is.EqualTo(1));
            Assert.That(set.TotalCount, Is.EqualTo(1));
            Assert.That(snapshot[burn], Is.EqualTo(3));
            Assert.That(set.ToTagArray(), Is.EqualTo((GameplayTag[])[poison]));
        });
    }

    /// <summary>Verifies Clear empties all counts and hierarchical matches on GameplayTagSet.</summary>
    [Test]
    public void GameplayTagSet_Clear_Should_RemoveAllTagsAndCounts()
    {
        var status = new GameplayTag("Status");
        var set = new GameplayTagSet([new GameplayTag("Status.Debuff.Burn"), new GameplayTag("Status.Debuff.Poison")]);

        set.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(set.IsEmpty, Is.True);
            Assert.That(set.Count, Is.Zero);
            Assert.That(set.TotalCount, Is.Zero);
            Assert.That(set.HasTag(status), Is.False);
        });
    }

    /// <summary>Verifies HasAny and HasAll across GameplayTagSet, ReadOnlySpan, array, and IEnumerable overloads.</summary>
    [Test]
    public void GameplayTagSet_HasAnyAndHasAll_Should_WorkAcrossOverloads()
    {
        var status = new GameplayTag("Status");
        var burn = new GameplayTag("Status.Debuff.Burn");
        var shield = new GameplayTag("Status.Buff.Shield");
        var stunned = new GameplayTag("State.Stunned");

        var active = new GameplayTagSet([burn, shield]);
        var requiredSet = new GameplayTagSet([status, new GameplayTag("Status.Buff")]);
        GameplayTag[] anyArray = [stunned, status];
        IEnumerable<GameplayTag> allEnumerable = new List<GameplayTag>([status, shield]);

        Assert.Multiple(() =>
        {
            Assert.That(active.HasAll(requiredSet), Is.True);
            Assert.That(active.HasAny(requiredSet), Is.True);
            Assert.That(active.HasAny(anyArray), Is.True);
            Assert.That(active.HasAll(anyArray), Is.False);
            Assert.That(active.HasAll(allEnumerable), Is.True);
            Assert.That(active.HasAny((ReadOnlySpan<GameplayTag>)[stunned]), Is.False);
            Assert.That(active.HasAll([]), Is.True);
            Assert.That(active.HasAny([]), Is.False);
            Assert.Throws<ArgumentException>(() => active.Add(GameplayTag.Empty));
            Assert.Throws<ArgumentOutOfRangeException>(() => active.Add(burn, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => active.Remove(burn, 0));
        });
    }

    /// <summary>Verifies GameplayTagQuery clauses, builder, and boolean combinators (And, Or, Not).</summary>
    [Test]
    public void GameplayTagQuery_ClausesAndCombinators_Should_EvaluateHierarchically()
    {
        var alive = new GameplayTag("State.Alive");
        var grounded = new GameplayTag("State.Grounded");
        var stunned = new GameplayTag("Status.Control.Stunned");
        var silenced = new GameplayTag("Status.Control.Silenced");
        var control = new GameplayTag("Status.Control");
        var haste = new GameplayTag("Status.Buff.Haste");
        var rage = new GameplayTag("Status.Buff.Rage");

        var canCast = GameplayTagQuery.CreateBuilder()
            .RequireAll(alive)
            .RequireAny([haste, rage])
            .BlockAny(control)
            .Build();

        var groundedOrBuffed = GameplayTagQuery.Require(grounded)
            .Or(GameplayTagQuery.RequireAny([haste, rage]))
            .And(GameplayTagQuery.Require(stunned).Not());

        var readySet = new GameplayTagSet([alive, haste]);
        var stunnedSet = new GameplayTagSet([alive, haste, stunned]);
        var silencedSet = new GameplayTagSet([alive, rage, silenced]);
        var groundedOnly = new GameplayTagSet([alive, grounded]);

        Assert.Multiple(() =>
        {
            Assert.That(GameplayTagQuery.Empty.Matches(new GameplayTagSet()), Is.True);
            Assert.That(canCast.Matches(readySet), Is.True);
            Assert.That(canCast.Evaluate(stunnedSet), Is.False);
            Assert.That(canCast.Matches(silencedSet), Is.False);
            Assert.That(canCast.Matches(groundedOnly), Is.False);
            Assert.That(groundedOrBuffed.Matches(groundedOnly), Is.True);
            Assert.That(groundedOrBuffed.Matches(readySet), Is.True);
            Assert.That(groundedOrBuffed.Matches(stunnedSet), Is.False);
            Assert.That(GameplayTagQuery.Any([]).Matches(readySet), Is.False);
            Assert.That(GameplayTagQuery.All([]).Matches(readySet), Is.True);
            Assert.Throws<ArgumentException>(() => GameplayTagQuery.Require(GameplayTag.Empty));
            Assert.Throws<ArgumentNullException>(() => canCast.Matches(null!));
        });
    }
}
