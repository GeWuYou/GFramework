// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using GFramework.Gameplay.Common;
using GFramework.Gameplay.Common.Commands;
using NUnit.Framework;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证 <see cref="EmbeddedRules" /> AOT 反序列化、<see cref="DeterministicRandom" /> 扩展采样、
///     <see cref="ShuffleBag{T}" /> 状态捕获与恢复、<see cref="FrameBudgetOptions.ForRefreshRate" />、
///     <see cref="BoundedExpressionEvaluator" /> 以及 <see cref="SlashCommandRegistry" /> 隐藏命令与参数补全。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed partial class GameplayCommonExtensionsTests
{
    private sealed record EmbeddedRuleDocument(
        [property: JsonPropertyName("steps")] string Steps);

    [JsonSerializable(typeof(EmbeddedRuleDocument))]
    private sealed partial class TestRulesJsonContext : JsonSerializerContext;

    /// <summary>验证源生成 JsonTypeInfo 重载可无反射读取内嵌 JSON 且不与传统 null options 重载产生歧义。</summary>
    [Test]
    public void EmbeddedRules_ReadJsonWithTypeInfo_Should_DeserializeAndValidate()
    {
        var validated = false;
        var doc = EmbeddedRules.ReadJsonWithTypeInfo(
            typeof(GameplayCommonExtensionsTests).Assembly,
            "Tests.Rules.json",
            TestRulesJsonContext.Default.EmbeddedRuleDocument,
            d => validated = string.Equals(d.Steps, "20", StringComparison.Ordinal));
        var legacyNullOptions = EmbeddedRules.ReadJson<EmbeddedRuleDocument>(
            typeof(GameplayCommonExtensionsTests).Assembly,
            "Tests.Rules.json",
            options: null,
            validate: static _ => { });

        Assert.Multiple(() =>
        {
            Assert.That(doc.Steps, Is.EqualTo("20"));
            Assert.That(validated, Is.True);
            Assert.That(legacyNullOptions.Steps, Is.EqualTo("20"));
        });
    }

    /// <summary>验证确定性随机扩展方法（范围浮点、概率、抽取、原地洗牌与加权抽样）在相同种子下完全可复现。</summary>
    [Test]
    public void DeterministicRandom_Extensions_Should_BeDeterministicAndWithinBounds()
    {
        var rngA = new DeterministicRandom(42UL);
        var rngB = new DeterministicRandom(42UL);

        var valuesA = new int[] { 1, 2, 3, 4, 5 };
        var valuesB = new int[] { 1, 2, 3, 4, 5 };
        rngA.Shuffle(valuesA.AsSpan());
        rngB.Shuffle(valuesB.AsSpan());

        var weightedHits = new int[3];
        ReadOnlySpan<int> weights = [0, 1, 9];
        for (var i = 0; i < 200; i++)
        {
            weightedHits[rngA.PickWeightedIndex(weights)]++;
        }

        var floatRange = rngA.NextRange(1.5f, 3.5f);
        var doubleRange = rngA.NextRange(-2.0, 2.0);
        var picked = rngA.Pick<int>(valuesA.AsSpan());

        Assert.Multiple(() =>
        {
            Assert.That(valuesA, Is.EqualTo(valuesB));
            Assert.That(weightedHits[0], Is.Zero);
            Assert.That(weightedHits[2], Is.GreaterThan(weightedHits[1]));
            Assert.That(floatRange, Is.GreaterThanOrEqualTo(1.5f).And.LessThan(3.5f));
            Assert.That(doubleRange, Is.GreaterThanOrEqualTo(-2.0).And.LessThan(2.0));
            Assert.That(valuesA, Does.Contain(picked));
            Assert.That(rngA.NextChance(0.0), Is.False);
            Assert.That(rngA.NextChance(1.0), Is.True);
        });
    }

    /// <summary>验证超大有限浮点区间不会因差值溢出而坍缩到上界附近。</summary>
    [Test]
    public void DeterministicRandom_NextRange_Should_HandleWideFiniteBoundsWithoutOverflow()
    {
        var rng = new DeterministicRandom(777UL);
        var sawNegativeFloat = false;
        var sawNegativeDouble = false;

        for (var i = 0; i < 64; i++)
        {
            var f = rng.NextRange(-3e38f, 3e38f);
            var d = rng.NextRange(-1.5e308, 1.5e308);
            Assert.That(float.IsFinite(f) && f >= -3e38f && f < 3e38f, Is.True);
            Assert.That(double.IsFinite(d) && d >= -1.5e308 && d < 1.5e308, Is.True);
            if (f < 0f)
            {
                sawNegativeFloat = true;
            }

            if (d < 0.0)
            {
                sawNegativeDouble = true;
            }
        }

        Assert.Multiple(() =>
        {
            Assert.That(sawNegativeFloat, Is.True);
            Assert.That(sawNegativeDouble, Is.True);
        });
    }

    /// <summary>验证加权抽样拒绝非法权重、正确跳过尾部零权重，并在非 2 的幂总权重下保持确定性与均衡分布。</summary>
    [Test]
    public void DeterministicRandom_PickWeightedIndex_Should_ValidateWeightsAndSampleWithoutEdgeBias()
    {
        var rngA = new DeterministicRandom(987654321UL);
        var rngB = new DeterministicRandom(987654321UL);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => rngA.PickWeightedIndex(ReadOnlySpan<int>.Empty));
            Assert.Throws<ArgumentException>(() => rngA.PickWeightedIndex((ReadOnlySpan<int>)[0, 0, 0]));
            Assert.Throws<ArgumentOutOfRangeException>(() => rngA.PickWeightedIndex((ReadOnlySpan<int>)[1, -1]));
            Assert.Throws<ArgumentException>(() => rngA.PickWeightedIndex(ReadOnlySpan<float>.Empty));
            Assert.Throws<ArgumentException>(() => rngA.PickWeightedIndex((ReadOnlySpan<float>)[0f, 0f]));
            Assert.Throws<ArgumentOutOfRangeException>(() => rngA.PickWeightedIndex((ReadOnlySpan<float>)[1f, float.NaN]));
            Assert.Throws<ArgumentOutOfRangeException>(() => rngA.PickWeightedIndex((ReadOnlySpan<float>)[1f, float.PositiveInfinity]));
            Assert.Throws<ArgumentOutOfRangeException>(() => rngA.PickWeightedIndex((ReadOnlySpan<float>)[1f, -0.5f]));
        });

        ReadOnlySpan<int> trailingZeroInts = [5, 0, 0];
        ReadOnlySpan<float> trailingZeroFloats = [2.5f, 0f, 0f];
        for (var i = 0; i < 64; i++)
        {
            Assert.That(rngA.PickWeightedIndex(trailingZeroInts), Is.Zero);
            Assert.That(rngA.PickWeightedIndex(trailingZeroFloats), Is.Zero);
        }

        // 重置两个同种子流验证非 2 的幂总权重的确定性无偏采样。
        rngA = new DeterministicRandom(2026UL);
        rngB = new DeterministicRandom(2026UL);
        ReadOnlySpan<int> equalThree = [1, 1, 1];
        var counts = new int[3];
        for (var i = 0; i < 3000; i++)
        {
            var idxA = rngA.PickWeightedIndex(equalThree);
            var idxB = rngB.PickWeightedIndex(equalThree);
            Assert.That(idxA, Is.EqualTo(idxB));
            counts[idxA]++;
        }

        Assert.Multiple(() =>
        {
            Assert.That(counts[0], Is.InRange(850, 1150));
            Assert.That(counts[1], Is.InRange(850, 1150));
            Assert.That(counts[2], Is.InRange(850, 1150));
        });
    }

    /// <summary>验证无放回抽取袋在捕获与恢复状态后输出完全一致的后续序列。</summary>
    [Test]
    public void ShuffleBag_CaptureAndRestoreState_Should_ReproduceExactSequence()
    {
        var items = new[] { "A", "B", "C", "D" };
        var bagA = new ShuffleBag<string>(items, seed: 12345UL);
        _ = bagA.Next();
        _ = bagA.Next();

        var snapshot = bagA.CaptureState();
        var bagB = new ShuffleBag<string>(items, seed: 99999UL);
        bagB.RestoreState(snapshot);

        var seqA = new List<string>(16);
        var seqB = new List<string>(16);
        for (var i = 0; i < 16; i++)
        {
            seqA.Add(bagA.Next());
            seqB.Add(bagB.Next());
        }

        Assert.That(seqB, Is.EqualTo(seqA));
    }

    /// <summary>验证按刷新率推导帧预算配置时，阈值与帧数按比例缩放。</summary>
    [Test]
    public void FrameBudgetOptions_ForRefreshRate_Should_ScaleThresholdsToTargetFps()
    {
        var opt120 = FrameBudgetOptions.ForRefreshRate(120.0);

        Assert.Multiple(() =>
        {
            Assert.That(opt120.DegradeThresholdMs, Is.EqualTo(10.0).Within(0.01));
            Assert.That(opt120.RecoverThresholdMs, Is.EqualTo(1000.0 / 120.0 * 0.85).Within(0.01));
            Assert.That(opt120.DegradeConsecutiveFrames, Is.EqualTo(40));
            Assert.That(opt120.RecoverConsecutiveFrames, Is.EqualTo(240));
        });
    }

    /// <summary>验证有界表达式求值器正确处理算术、变量、函数、三元逻辑与超限防护。</summary>
    [Test]
    public void BoundedExpressionEvaluator_Should_EvaluateMathLogicAndEnforceBounds()
    {
        var vars = new Dictionary<string, double>(StringComparer.Ordinal)
        {
            ["atk"] = 20.0,
            ["crit"] = 1.0,
            ["armor"] = 5.0,
        };

        var dmg = BoundedExpressionEvaluator.Evaluate("clamp((atk - armor) * (crit ? 1.5 : 1.0), 1, 100)", vars);
        var ok = BoundedExpressionEvaluator.TryEvaluate("min(10, max(3, abs(-7))) + floor(2.9)", out var fnVal, out var err);
        var tooDeep = BoundedExpressionEvaluator.TryEvaluate("((((1))))", out _, out var depthErr, maxDepth: 2);
        var divZero = BoundedExpressionEvaluator.TryEvaluate("10 / 0", out _, out var zeroErr);

        Assert.Multiple(() =>
        {
            Assert.That(dmg, Is.EqualTo(22.5).Within(1e-9));
            Assert.That(ok, Is.True);
            Assert.That(err, Is.Null);
            Assert.That(fnVal, Is.EqualTo(9.0).Within(1e-9));
            Assert.That(tooDeep, Is.False);
            Assert.That(depthErr, Does.Contain("depth"));
            Assert.That(divZero, Is.False);
            Assert.That(zeroErr, Does.Contain("zero"));
        });
    }

    /// <summary>验证三元运算与短路逻辑不会求值被跳过分支中的除零或未定义变量。</summary>
    [Test]
    public void BoundedExpressionEvaluator_Should_ShortCircuitTernaryAndBooleanOperators()
    {
        var vars = new Dictionary<string, double>(StringComparer.Ordinal)
        {
            ["armor"] = 0.0,
        };

        var guardedTernary = BoundedExpressionEvaluator.Evaluate("armor != 0 ? 10 / armor : 0", vars);
        var guardedAnd = BoundedExpressionEvaluator.Evaluate("armor != 0 && 10 / armor > 1", vars);
        var guardedOr = BoundedExpressionEvaluator.Evaluate("armor == 0 || missing_var > 1", vars);

        Assert.Multiple(() =>
        {
            Assert.That(guardedTernary, Is.EqualTo(0.0));
            Assert.That(guardedAnd, Is.EqualTo(0.0));
            Assert.That(guardedOr, Is.EqualTo(1.0));
        });
    }

    /// <summary>验证斜杠命令支持隐藏标志过滤与参数自动补全。</summary>
    [Test]
    public void SlashCommandRegistry_Should_HideMarkedCommandsAndCompleteArguments()
    {
        var registry = new SlashCommandRegistry()
            .Register(new SlashCommandDefinition(
                "spawn",
                "/spawn <unit>",
                "Spawn a unit",
                static args => SlashCommandResult.Ok(args[0]),
                minArguments: 1)
            {
                ArgumentCompleter = static (prev, current) =>
                    prev.Count == 0 ? ["archer", "artisan", "knight"] : [],
            })
            .Register(new SlashCommandDefinition(
                "secret",
                "/secret",
                "Hidden debug command",
                static _ => SlashCommandResult.Ok("unlocked"))
            {
                IsHidden = true,
            });

        var rootCompletions = registry.Complete("/");
        var argLineCompletions = registry.Complete("/spawn ar");
        var rawArgCompletions = registry.CompleteArguments("/spawn ar");
        var execHidden = registry.Execute("/secret");

        Assert.Multiple(() =>
        {
            Assert.That(rootCompletions, Is.EqualTo((string[])["/spawn"]));
            Assert.That(registry.GetVisibleDefinitions(), Has.Count.EqualTo(1));
            Assert.That(argLineCompletions, Is.EqualTo((string[])["/spawn archer", "/spawn artisan"]));
            Assert.That(rawArgCompletions, Is.EqualTo((string[])["archer", "artisan"]));
            Assert.That(execHidden.Succeeded, Is.True);
        });
    }

    /// <summary>验证包含引号、反斜杠与制表符的补全建议可安全转义并被 Execute 无损回读。</summary>
    [Test]
    public void SlashCommandRegistry_Complete_Should_EscapeQuotesTabsAndBackslashesForRoundTrip()
    {
        string? received = null;
        var registry = new SlashCommandRegistry()
            .Register(new SlashCommandDefinition(
                "say",
                "/say <text>",
                "Echo",
                args =>
                {
                    received = args[0];
                    return SlashCommandResult.Ok(args[0]);
                },
                minArguments: 1)
            {
                ArgumentCompleter = static (_, _) =>
                    ["O'Brien", "a\tb", "dir\\quote\"name"],
            });

        var completions = registry.Complete("/say ");
        Assert.That(completions, Has.Count.EqualTo(3));

        foreach (var line in completions)
        {
            var res = registry.Execute(line);
            Assert.That(res.Succeeded, Is.True, $"Failed to execute completed line: {line}");
            Assert.That(received, Is.AnyOf("O'Brien", "a\tb", "dir\\quote\"name"));
        }
    }
}
