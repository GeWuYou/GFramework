// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using GFramework.Core.Abstractions.Localization;

namespace GFramework.Core.Tests.Localization;

/// <summary>
///     验证 <see cref="LocalizedMessage" /> 与 <see cref="LocalizedMessageArg" /> 的不可变性、值相等性、拼接、嵌套格式化与 JSON 往返能力。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class LocalizedMessageTests
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>
    ///     验证空消息工厂、<see cref="LocalizedMessage.IsEmpty" /> 与隐式字符串转换语义。
    /// </summary>
    [Test]
    public void Empty_And_From_Should_NormalizeNullAndEmptyKeys()
    {
        LocalizedMessage fromImplicit = "ui.start";
        LocalizedMessage fromNullString = (string?)null;

        Assert.Multiple(() =>
        {
            Assert.That(LocalizedMessage.Empty.IsEmpty, Is.True);
            Assert.That(LocalizedMessage.From((string?)null), Is.EqualTo(LocalizedMessage.Empty));
            Assert.That(LocalizedMessage.From(string.Empty), Is.EqualTo(LocalizedMessage.Empty));
            Assert.That(LocalizedMessage.From((LocalizedMessage?)null), Is.EqualTo(LocalizedMessage.Empty));
            Assert.That(fromNullString.IsEmpty, Is.True);
            Assert.That(fromImplicit.Key, Is.EqualTo("ui.start"));
            Assert.That(fromImplicit.IsEmpty, Is.False);
            Assert.That(fromImplicit.Arguments, Is.Empty);
        });
    }

    /// <summary>
    ///     验证构造参数数组会执行防御性拷贝，外部后续修改不会污染消息实例。
    /// </summary>
    [Test]
    public void Constructor_Should_DefensivelyCopyArguments()
    {
        LocalizedMessageArg[] source = ["alpha", 10];
        var message = new LocalizedMessage("battle.banner", source);
        source[0] = "mutated";

        Assert.Multiple(() =>
        {
            Assert.That(message.Arguments, Has.Count.EqualTo(2));
            Assert.That(message.Arguments[0].Text, Is.EqualTo("alpha"));
            Assert.That(message.Arguments[1].Integer, Is.EqualTo(10L));
        });
    }

    /// <summary>
    ///     验证隐式参数转换覆盖常见基元类型与嵌套消息，且无重载解析歧义。
    /// </summary>
    [Test]
    public void Arguments_ImplicitConversions_And_ToFormatValue_Should_ResolveAllTypes()
    {
        var nested = LocalizedMessage.Of("unit.vanguard");
        var isActive = true;
        var message = LocalizedMessage.Of("battle.summary", "HQ", 42, 3.5f, 1.25d, isActive, nested);

        static string Translate(LocalizedMessage msg)
        {
            return string.Equals(msg.Key, "unit.vanguard", StringComparison.Ordinal) ? "Vanguard" : msg.Key;
        }

        var values = message.Arguments.Select(arg => arg.ToFormatValue(Translate)).ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(values[0], Is.EqualTo("HQ"));
            Assert.That(values[1], Is.EqualTo(42L));
            Assert.That(values[2], Is.EqualTo(3.5d));
            Assert.That(values[3], Is.EqualTo(1.25d));
            Assert.That(values[4], Is.True);
            Assert.That(values[5], Is.EqualTo("Vanguard"));
            Assert.Throws<ArgumentNullException>(() => message.Arguments[0].ToFormatValue(null!));
        });
    }

    /// <summary>
    ///     验证 <see cref="LocalizedMessage.Join" /> 在空序列、单项与多项场景下的左折叠行为。
    /// </summary>
    [Test]
    public void Join_Should_HandleEmptySingleAndMultipleParts()
    {
        var empty = LocalizedMessage.Join("common.sep", []);
        var single = LocalizedMessage.Join("common.sep", [LocalizedMessage.Of("a")]);
        var combined = LocalizedMessage.Join(
            "common.sep",
            [LocalizedMessage.Of("a"), LocalizedMessage.Of("b"), LocalizedMessage.Of("c")]);

        static string Render(LocalizedMessage msg)
        {
            return msg.Key switch
            {
                "common.sep" => string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}, {1}",
                    msg.Arguments[0].ToFormatValue(Render),
                    msg.Arguments[1].ToFormatValue(Render)),
                _ => msg.Key.ToUpperInvariant(),
            };
        }

        Assert.Multiple(() =>
        {
            Assert.That(empty, Is.EqualTo(LocalizedMessage.Empty));
            Assert.That(single, Is.EqualTo(LocalizedMessage.Of("a")));
            Assert.That(Render(combined), Is.EqualTo("A, B, C"));
            Assert.Throws<ArgumentNullException>(() => LocalizedMessage.Join("common.sep", null!));
        });
    }

    /// <summary>
    ///     验证结构化相等性、哈希码一致性以及通过 <c>System.Text.Json</c> 序列化与反序列化往返保真。
    /// </summary>
    [Test]
    public void Equality_And_SystemTextJsonRoundTrip_Should_PreserveNestedStructure()
    {
        var isReady = true;
        var original = LocalizedMessage.Of(
            "coop.event",
            LocalizedMessage.Of("role.host"),
            7,
            2.5,
            isReady,
            "sector-3");
        var duplicate = LocalizedMessage.Of(
            "coop.event",
            LocalizedMessage.Of("role.host"),
            7,
            2.5,
            isReady,
            "sector-3");

        var json = JsonSerializer.Serialize(original, _jsonOptions);
        var restored = JsonSerializer.Deserialize<LocalizedMessage>(json, _jsonOptions);

        Assert.Multiple(() =>
        {
            Assert.That(original, Is.EqualTo(duplicate));
            Assert.That(original.GetHashCode(), Is.EqualTo(duplicate.GetHashCode()));
            Assert.That(restored, Is.EqualTo(original));
            Assert.That(json, Does.Not.Contain("\"Boolean\":null"));
        });
    }

    /// <summary>
    ///     验证不同键、参数数量、参数值、数值类型（整数 vs 浮点）以及 <see langword="null" /> 均被判定为不相等。
    /// </summary>
    [Test]
    public void Equality_Should_DistinguishDifferentKeyCountValueKindAndNull()
    {
        var baseline = LocalizedMessage.Of("battle.reward", 1, "gold");
        var differentKey = LocalizedMessage.Of("battle.penalty", 1, "gold");
        var differentCount = LocalizedMessage.Of("battle.reward", 1);
        var differentValue = LocalizedMessage.Of("battle.reward", 2, "gold");
        var integerArg = LocalizedMessageArg.FromInteger(1);
        var numberArg = LocalizedMessageArg.FromNumber(1d);
        var withNumberArg = LocalizedMessage.Of("battle.reward", numberArg, "gold");

        object baselineObject = baseline;
        object? nullObject = null;

        Assert.Multiple(() =>
        {
            Assert.That(baseline, Is.Not.EqualTo(differentKey));
            Assert.That(baseline, Is.Not.EqualTo(differentCount));
            Assert.That(baseline, Is.Not.EqualTo(differentValue));
            Assert.That(integerArg, Is.Not.EqualTo(numberArg));
            Assert.That(baseline, Is.Not.EqualTo(withNumberArg));
            Assert.That(baseline.Equals((LocalizedMessage?)null), Is.False);
            Assert.That(baselineObject.Equals(nullObject), Is.False);
        });
    }
}
