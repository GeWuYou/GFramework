// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Localization;
using GFramework.Core.Localization.Formatters;

namespace GFramework.Core.Tests.Localization;

/// <summary>
///     验证本地化格式化器与 <see cref="LocalizationString" /> 的正常格式化、选项解析与回退契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class LocalizationFormattersTests
{
    /// <summary>验证 PluralFormatter 对单复数、负一、非法模板与非数值输入的行为。</summary>
    [Test]
    public void PluralFormatter_ShouldHandleSingularPluralAndInvalidInputs()
    {
        var formatter = new PluralFormatter();

        Assert.Multiple(() =>
        {
            Assert.That(formatter.Name, Is.EqualTo("plural"));
            Assert.That(formatter.TryFormat("item|items", 1, CultureInfo.InvariantCulture, out var one), Is.True);
            Assert.That(one, Is.EqualTo("item"));
            Assert.That(formatter.TryFormat("item|items", -1, CultureInfo.InvariantCulture, out var negOne), Is.True);
            Assert.That(negOne, Is.EqualTo("item"));
            Assert.That(formatter.TryFormat("item|items", 0, CultureInfo.InvariantCulture, out var zero), Is.True);
            Assert.That(zero, Is.EqualTo("items"));
            Assert.That(formatter.TryFormat("item|items", 5, CultureInfo.InvariantCulture, out var five), Is.True);
            Assert.That(five, Is.EqualTo("items"));
            Assert.That(formatter.TryFormat("missing_separator", 1, CultureInfo.InvariantCulture, out _), Is.False);
            Assert.That(formatter.TryFormat("a|b|c", 1, CultureInfo.InvariantCulture, out _), Is.False);
            Assert.That(formatter.TryFormat("item|items", new object(), CultureInfo.InvariantCulture, out _), Is.False);
            Assert.That(formatter.TryFormat("item|items", "not-a-number", CultureInfo.InvariantCulture, out _), Is.False);
        });
    }

    /// <summary>验证 ConditionalFormatter 对布尔、可转换值与非法模板的行为。</summary>
    [Test]
    public void ConditionalFormatter_ShouldHandleBooleanConvertibleAndInvalidInputs()
    {
        var formatter = new ConditionalFormatter();

        Assert.Multiple(() =>
        {
            Assert.That(formatter.Name, Is.EqualTo("if"));
            Assert.That(formatter.TryFormat("On|Off", value: true, CultureInfo.InvariantCulture, out var onText), Is.True);
            Assert.That(onText, Is.EqualTo("On"));
            Assert.That(formatter.TryFormat("On|Off", value: false, CultureInfo.InvariantCulture, out var offText), Is.True);
            Assert.That(offText, Is.EqualTo("Off"));
            Assert.That(formatter.TryFormat("Yes|No", 1, CultureInfo.InvariantCulture, out var intTrue), Is.True);
            Assert.That(intTrue, Is.EqualTo("Yes"));
            Assert.That(formatter.TryFormat("NoPipe", value: true, CultureInfo.InvariantCulture, out _), Is.False);
            Assert.That(formatter.TryFormat("Yes|No", new object(), CultureInfo.InvariantCulture, out _), Is.False);
        });
    }

    /// <summary>验证 CompactNumberLocalizationFormatter 的选项解析、未知键忽略与非法参数拒绝行为。</summary>
    [Test]
    public void CompactNumberLocalizationFormatter_ShouldParseOptionsAndRejectMalformedFormats()
    {
        var formatter = new CompactNumberLocalizationFormatter();

        Assert.Multiple(() =>
        {
            Assert.That(formatter.Name, Is.EqualTo("compact"));
            Assert.That(formatter.TryFormat(string.Empty, 1_500, CultureInfo.InvariantCulture, out var simple), Is.True);
            Assert.That(simple, Is.EqualTo("1.5K"));
            Assert.That(
                formatter.TryFormat(
                    "maxDecimals=2;minDecimals=1,trimZeros=false,grouping=true,unknown=ignored",
                    1_200,
                    CultureInfo.InvariantCulture,
                    out var configured),
                Is.True);
            Assert.That(configured, Is.EqualTo("1.20K"));
            Assert.That(formatter.TryFormat("bad_segment", 1_000, CultureInfo.InvariantCulture, out _), Is.False);
            Assert.That(formatter.TryFormat("=value", 1_000, CultureInfo.InvariantCulture, out _), Is.False);
            Assert.That(formatter.TryFormat("maxDecimals=", 1_000, CultureInfo.InvariantCulture, out _), Is.False);
            Assert.That(formatter.TryFormat("maxDecimals=abc", 1_000, CultureInfo.InvariantCulture, out _), Is.False);
            Assert.That(formatter.TryFormat("trimZeros=notbool", 1_000, CultureInfo.InvariantCulture, out _), Is.False);
            Assert.That(formatter.TryFormat("minDecimals=3,maxDecimals=1", 1_000, CultureInfo.InvariantCulture, out _), Is.False);
            Assert.That(formatter.TryFormat(string.Empty, null!, CultureInfo.InvariantCulture, out _), Is.False);
        });
    }

    /// <summary>验证 LocalizationString 的空参数校验、批量变量、缺失键与格式化器回退语义。</summary>
    [Test]
    public void LocalizationString_ShouldValidateArgumentsAndFallbackGracefully()
    {
        var manager = new StubLocalizationManager(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["ui.welcome"] = "Hi {name}, {count} {count:plural:item|items}, {flag:unknown:x}, {bad:plural:broken}, {missing}",
                ["ui.empty"] = string.Empty,
            },
            new Dictionary<string, ILocalizationFormatter>(StringComparer.Ordinal)
            {
                ["plural"] = new PluralFormatter(),
            });

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() => _ = new LocalizationString(null!, "ui", "welcome"));
            Assert.Throws<ArgumentNullException>(() => _ = new LocalizationString(manager, null!, "welcome"));
            Assert.Throws<ArgumentNullException>(() => _ = new LocalizationString(manager, "ui", null!));
        });

        var localized = new LocalizationString(manager, "ui", "welcome");
        Assert.Throws<ArgumentNullException>(() => localized.WithVariable(null!, 1));
        Assert.Throws<ArgumentNullException>(() => localized.WithVariables(null!));

        var formatted = localized
            .WithVariables(("name", new PlainLabel("Alex")), ("count", 1), ("flag", true), ("bad", 7))
            .Format();

        var missing = new LocalizationString(manager, "ui", "absent");
        var empty = new LocalizationString(manager, "ui", "empty");

        Assert.Multiple(() =>
        {
            Assert.That(localized.Exists(), Is.True);
            Assert.That(formatted, Is.EqualTo("Hi Alex, 1 item, True, 7, {missing}"));
            Assert.That(missing.Exists(), Is.False);
            Assert.That(missing.GetRaw(), Is.EqualTo("[ui.absent]"));
            Assert.That(missing.Format(), Is.EqualTo("[ui.absent]"));
            Assert.That(empty.Format(), Is.Empty);
        });
    }

    /// <summary>非 IFormattable 的测试文本包装类型。</summary>
    private sealed class PlainLabel(string text)
    {
        /// <inheritdoc />
        public override string ToString() => text;
    }

    /// <summary>仅提供内存字典查询的本地化服务测试桩。</summary>
    private sealed class StubLocalizationManager(
        IReadOnlyDictionary<string, string> entries,
        IReadOnlyDictionary<string, ILocalizationFormatter> formatters) : ITableLocalizationService
    {
        /// <inheritdoc />
        public string CurrentLocale => "en-US";

        /// <inheritdoc />
        public CultureInfo CurrentCulture => CultureInfo.InvariantCulture;

        /// <inheritdoc />
        public IReadOnlyList<string> AvailableLocales => ["en-US"];

        /// <inheritdoc />
        public event EventHandler<LocaleChangedEventArgs>? LocaleChanged
        {
            add
            {
            }
            remove
            {
            }
        }

        /// <inheritdoc />
        public string NormalizeLocale(string? locale) => string.IsNullOrWhiteSpace(locale) ? CurrentLocale : locale.Trim();

        /// <inheritdoc />
        public bool SetLocale(string? locale) => false;

        /// <inheritdoc />
        public string Get(string? key, params object?[] arguments) =>
            string.IsNullOrEmpty(key) ? string.Empty : (TryGet(key, out var text) ? text : key);

        /// <inheritdoc />
        public string Get(LocalizedMessage? message) => message is null || message.IsEmpty ? string.Empty : Get(message.Key);

        /// <inheritdoc />
        public string GetPlural(string singularKey, string pluralKey, long count, params object?[] arguments) =>
            Get(count is 1L or -1L ? singularKey : pluralKey, arguments);

        /// <inheritdoc />
        public bool TryGet(string key, out string text) => entries.TryGetValue(key, out text!);

        /// <inheritdoc />
        public ILocalizationTable GetTable(string tableName) => throw new NotSupportedException();

        /// <inheritdoc />
        public string GetText(string table, string key) => TryGetText(table, key, out var text) ? text : $"[{table}.{key}]";

        /// <inheritdoc />
        public bool TryGetText(string table, string key, out string text) =>
            entries.TryGetValue($"{table}.{key}", out text!);

        /// <inheritdoc />
        public ILocalizationString GetString(string table, string key) => new LocalizationString(this, table, key);

        /// <inheritdoc />
        public void RegisterFormatter(string name, ILocalizationFormatter formatter)
        {
        }

        /// <inheritdoc />
        public ILocalizationFormatter? GetFormatter(string name) =>
            formatters.TryGetValue(name, out var formatter) ? formatter : null;
    }
}
