// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Localization;
using GFramework.Core.Localization.Formatters;
using NUnit.Framework;

namespace GFramework.Core.Tests.Localization;

/// <summary>
///     验证 v4.0 本地化增强能力：自定义表数据源、BCP-47 回退链、CLDR 复数规则与并发安全原子快照重载。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class LocalizationV4CapabilitiesTests
{
    /// <summary>
    ///     验证 <see cref="Bcp47LocaleFallbackChain.Build" /> 正确展开脚本、区域、下划线与默认回退链。
    /// </summary>
    [Test]
    public void Bcp47LocaleFallbackChain_ShouldExpandScriptRegionAndDefaultFallback()
    {
        var zhChain = Bcp47LocaleFallbackChain.Build("zh-Hans-CN", "en");
        var enChain = Bcp47LocaleFallbackChain.Build("en-US", "en");
        var underscoreChain = Bcp47LocaleFallbackChain.Build("zh_Hans_CN", "en");
        var extChain = Bcp47LocaleFallbackChain.Build("en-US-u-ca-gregory", "en");

        Assert.Multiple(() =>
        {
            Assert.That(zhChain, Is.EqualTo(["zh-Hans-CN", "zh-Hans", "zh", "en"]));
            Assert.That(enChain, Is.EqualTo(["en-US", "en"]));
            Assert.That(underscoreChain, Is.EqualTo(["zh_Hans_CN", "zh-Hans-CN", "zh-Hans", "zh", "en"]));
            Assert.That(extChain, Does.Contain("en-US"));
            Assert.That(extChain, Does.Contain("en"));
            Assert.That(extChain, Does.Not.Contain("en-US-u"));
            Assert.Throws<ArgumentException>(() => Bcp47LocaleFallbackChain.Build("   ", "en"));
        });
    }

    /// <summary>
    ///     验证 <see cref="LocalizationManager" /> 结合 <see cref="InMemoryLocalizationTableSource" />
    ///     能够按 BCP-47 链（<c>zh-Hans-CN → zh-Hans → zh → en</c>）逐级解析键与整张缺失表。
    /// </summary>
    [Test]
    public void LocalizationManager_WithInMemorySource_ShouldResolveBcp47FallbackChain()
    {
        var source = new InMemoryLocalizationTableSource()
            .AddTable("en", "ui", new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["region"] = "EN Region",
                ["script"] = "EN Script",
                ["lang"] = "EN Lang",
                ["defaultOnly"] = "EN Default",
            })
            .AddTable("en", "extra", new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["credits"] = "Credits",
            })
            .SetEntry("zh", "ui", "lang", "中文通用")
            .SetEntry("zh-Hans", "ui", "script", "简体中文")
            .SetEntry("zh-Hans-CN", "ui", "region", "中国大陆简体");

        var config = new LocalizationConfig
        {
            DefaultLanguage = "en",
            FallbackLanguage = "en",
        };
        var manager = LocalizationManager.FromSource(source, config);
        manager.Initialize();

        Assert.That(manager.SetLocale("zh-Hans-CN"), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(manager.GetText("ui", "region"), Is.EqualTo("中国大陆简体"));
            Assert.That(manager.GetText("ui", "script"), Is.EqualTo("简体中文"));
            Assert.That(manager.GetText("ui", "lang"), Is.EqualTo("中文通用"));
            Assert.That(manager.GetText("ui", "defaultOnly"), Is.EqualTo("EN Default"));
            Assert.That(manager.GetText("extra", "credits"), Is.EqualTo("Credits"));
            Assert.That(manager.AvailableLocales, Does.Contain("zh-Hans-CN"));
        });
    }

    /// <summary>
    ///     验证默认语言为 <c>fr</c> 且回退语言为 <c>en-US</c> 时，未调用 <see cref="LocalizationManager.Reload" />
    ///     直接切换到 <c>en-US</c> 仍会完整链接 <c>en-US → en</c> 并解析仅存在于 <c>en</c> 的键。
    /// </summary>
    [Test]
    public void LocalizationManager_SetLocaleToCachedFallbackLanguage_ShouldResolveParentLocaleWithoutReload()
    {
        var source = new InMemoryLocalizationTableSource()
            .AddTable("en", "ui", new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["parentOnly"] = "English Parent",
                ["regionKey"] = "English Generic",
            })
            .AddTable("en-US", "ui", new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["regionKey"] = "English US",
            })
            .AddTable("fr", "ui", new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["greeting"] = "Bonjour",
            });

        var manager = LocalizationManager.FromSource(
            source,
            new LocalizationConfig
            {
                DefaultLanguage = "fr",
                FallbackLanguage = "en-US",
            });
        manager.Initialize();

        Assert.That(manager.GetText("ui", "greeting"), Is.EqualTo("Bonjour"));
        Assert.That(manager.GetText("ui", "regionKey"), Is.EqualTo("English US"));

        Assert.That(manager.SetLocale("en-US"), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(manager.GetText("ui", "regionKey"), Is.EqualTo("English US"));
            Assert.That(manager.GetText("ui", "parentOnly"), Is.EqualTo("English Parent"));
            Assert.That(manager.TryGet("ui.parentOnly", out var resolved), Is.True);
            Assert.That(resolved, Is.EqualTo("English Parent"));
        });
    }

    /// <summary>
    ///     验证 <see cref="JsonLocalizationTableSource" /> 可在不访问文件系统的情况下加载 JSON 本地化表。
    /// </summary>
    [Test]
    public void LocalizationManager_WithJsonTableSource_ShouldLoadTablesWithoutFilesystem()
    {
        var source = new JsonLocalizationTableSource()
            .AddTableJson("en", "hud", """{"hp":"HP: {0}","ready":"Ready"}""")
            .AddTableJson("fr-CA", "hud", """{"ready":"Prêt"}""");

        var manager = LocalizationManager.FromSource(
            source,
            new LocalizationConfig
            {
                DefaultLanguage = "en",
                FallbackLanguage = "en",
            });
        manager.Initialize();

        Assert.That(manager.Get("hud.hp", 100), Is.EqualTo("HP: 100"));

        manager.SetLocale("fr-CA");

        Assert.Multiple(() =>
        {
            Assert.That(manager.GetText("hud", "ready"), Is.EqualTo("Prêt"));
            Assert.That(manager.Get("hud.hp", 80), Is.EqualTo("HP: 80"));
        });
    }

    /// <summary>
    ///     验证 <see cref="CldrPluralRuleResolver" /> 对英语、中文、俄语与阿拉伯语的 CLDR 基数复数分类结果准确。
    /// </summary>
    [Test]
    public void CldrPluralRuleResolver_ShouldClassifyEnglishChineseRussianAndArabic()
    {
        var resolver = CldrPluralRuleResolver.Default;
        var en = CultureInfo.GetCultureInfo("en-US");
        var zh = CultureInfo.GetCultureInfo("zh-CN");
        var ru = CultureInfo.GetCultureInfo("ru-RU");
        var ar = CultureInfo.GetCultureInfo("ar-SA");

        Assert.Multiple(() =>
        {
            Assert.That(resolver.Resolve(en, 1L), Is.EqualTo(LocalizationPluralCategory.One));
            Assert.That(resolver.Resolve(en, 0L), Is.EqualTo(LocalizationPluralCategory.Other));
            Assert.That(resolver.Resolve(en, 1.5m), Is.EqualTo(LocalizationPluralCategory.Other));

            Assert.That(resolver.Resolve(zh, 1L), Is.EqualTo(LocalizationPluralCategory.Other));
            Assert.That(resolver.Resolve(zh, 5L), Is.EqualTo(LocalizationPluralCategory.Other));

            Assert.That(resolver.Resolve(ru, 1L), Is.EqualTo(LocalizationPluralCategory.One));
            Assert.That(resolver.Resolve(ru, 21L), Is.EqualTo(LocalizationPluralCategory.One));
            Assert.That(resolver.Resolve(ru, 2L), Is.EqualTo(LocalizationPluralCategory.Few));
            Assert.That(resolver.Resolve(ru, 24L), Is.EqualTo(LocalizationPluralCategory.Few));
            Assert.That(resolver.Resolve(ru, 5L), Is.EqualTo(LocalizationPluralCategory.Many));
            Assert.That(resolver.Resolve(ru, 11L), Is.EqualTo(LocalizationPluralCategory.Many));
            Assert.That(resolver.Resolve(ru, 14L), Is.EqualTo(LocalizationPluralCategory.Many));
            Assert.That(resolver.Resolve(ru, 1.5m), Is.EqualTo(LocalizationPluralCategory.Other));

            Assert.That(resolver.Resolve(ar, 0L), Is.EqualTo(LocalizationPluralCategory.Zero));
            Assert.That(resolver.Resolve(ar, 1L), Is.EqualTo(LocalizationPluralCategory.One));
            Assert.That(resolver.Resolve(ar, 2L), Is.EqualTo(LocalizationPluralCategory.Two));
            Assert.That(resolver.Resolve(ar, 5L), Is.EqualTo(LocalizationPluralCategory.Few));
            Assert.That(resolver.Resolve(ar, 42L), Is.EqualTo(LocalizationPluralCategory.Many));
            Assert.That(resolver.Resolve(ar, 100L), Is.EqualTo(LocalizationPluralCategory.Other));
        });
    }

    /// <summary>
    ///     验证 <see cref="CldrPluralRuleResolver" /> 对法语、波兰语、捷克语与威尔士语的 CLDR 基数复数分类结果准确。
    /// </summary>
    [Test]
    public void CldrPluralRuleResolver_ShouldClassifyFrenchPolishCzechAndWelsh()
    {
        var resolver = CldrPluralRuleResolver.Default;
        var fr = CultureInfo.GetCultureInfo("fr-FR");
        var pl = CultureInfo.GetCultureInfo("pl-PL");
        var cs = CultureInfo.GetCultureInfo("cs-CZ");
        var cy = CultureInfo.GetCultureInfo("cy-GB");

        Assert.Multiple(() =>
        {
            Assert.That(resolver.Resolve(fr, 0L), Is.EqualTo(LocalizationPluralCategory.One));
            Assert.That(resolver.Resolve(fr, 1L), Is.EqualTo(LocalizationPluralCategory.One));
            Assert.That(resolver.Resolve(fr, 2L), Is.EqualTo(LocalizationPluralCategory.Other));

            Assert.That(resolver.Resolve(pl, 1L), Is.EqualTo(LocalizationPluralCategory.One));
            Assert.That(resolver.Resolve(pl, 22L), Is.EqualTo(LocalizationPluralCategory.Few));
            Assert.That(resolver.Resolve(pl, 12L), Is.EqualTo(LocalizationPluralCategory.Many));

            Assert.That(resolver.Resolve(cs, 1L), Is.EqualTo(LocalizationPluralCategory.One));
            Assert.That(resolver.Resolve(cs, 3L), Is.EqualTo(LocalizationPluralCategory.Few));
            Assert.That(resolver.Resolve(cs, 1.5m), Is.EqualTo(LocalizationPluralCategory.Many));
            Assert.That(resolver.Resolve(cs, 5L), Is.EqualTo(LocalizationPluralCategory.Other));

            Assert.That(resolver.Resolve(cy, 0L), Is.EqualTo(LocalizationPluralCategory.Zero));
            Assert.That(resolver.Resolve(cy, 2L), Is.EqualTo(LocalizationPluralCategory.Two));
            Assert.That(resolver.Resolve(cy, 3L), Is.EqualTo(LocalizationPluralCategory.Few));
            Assert.That(resolver.Resolve(cy, 6L), Is.EqualTo(LocalizationPluralCategory.Many));
            Assert.That(resolver.Resolve(cy, 4L), Is.EqualTo(LocalizationPluralCategory.Other));
        });
    }

    /// <summary>
    ///     验证 <see cref="LocalizationManager.GetPlural(string, long, object?[])" />、显式分类字典重载
    ///     以及 <see cref="PluralFormatter" /> 的 CLDR 分类语法。
    /// </summary>
    [Test]
    public void LocalizationManager_CldrPluralLookupAndFormatter_ShouldSelectCategoryAndFallbackToOther()
    {
        var source = new InMemoryLocalizationTableSource()
            .AddTable("ru-RU", "bag", new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["apples.one"] = "{0} яблоко",
                ["apples.few"] = "{0} яблока",
                ["apples.many"] = "{0} яблок",
                ["apples.other"] = "{0} яблок (other)",
                ["summary"] = "{count} {count:plural:one=яблоко|few=яблока|many=яблок|other=яблок}",
            })
            .AddTable("en-US", "bag", new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["apples.one"] = "{0} apple",
                ["apples.other"] = "{0} apples",
            });

        var manager = LocalizationManager.FromSource(
            source,
            new LocalizationConfig
            {
                DefaultLanguage = "ru-RU",
                FallbackLanguage = "en-US",
            });
        manager.Initialize();

        var explicitMap = new Dictionary<LocalizationPluralCategory, string>
        {
            [LocalizationPluralCategory.One] = "bag.apples.one",
            [LocalizationPluralCategory.Few] = "bag.apples.few",
            [LocalizationPluralCategory.Other] = "bag.apples.other",
        };

        var formattedSummary = manager.GetString("bag", "summary")
            .WithVariable("count", 23)
            .Format();

        Assert.Multiple(() =>
        {
            Assert.That(manager.ResolvePluralCategory(21L), Is.EqualTo(LocalizationPluralCategory.One));
            Assert.That(manager.GetPlural("bag.apples", 1, 1), Is.EqualTo("1 яблоко"));
            Assert.That(manager.GetPlural("bag.apples", 3, 3), Is.EqualTo("3 яблока"));
            Assert.That(manager.GetPlural("bag.apples", 11, 11), Is.EqualTo("11 яблок"));
            Assert.That(manager.GetPlural(explicitMap, 5, 5), Is.EqualTo("5 яблок (other)"));
            Assert.That(formattedSummary, Is.EqualTo("23 яблока"));
        });
    }

    /// <summary>
    ///     验证 <see cref="LocalizationManager.Reload" /> 在高并发读取期间通过原子不可变快照替换发布更新，
    ///     读取方既不会抛出异常，也不会在同一表快照内观测到跨版本撕裂状态。
    /// </summary>
    [Test]
    public async Task LocalizationManager_Reload_ShouldSwapSnapshotAtomicallyUnderConcurrentReads()
    {
        var source = new InMemoryLocalizationTableSource();
        WriteConsistentVersion(source, version: 0);

        var manager = LocalizationManager.FromSource(
            source,
            new LocalizationConfig
            {
                DefaultLanguage = "en",
                FallbackLanguage = "en",
            });
        manager.Initialize();

        using var cts = new CancellationTokenSource();
        var errors = new List<Exception>();
        var readers = new Task[4];

        for (var i = 0; i < readers.Length; i++)
        {
            readers[i] = Task.Run(() =>
            {
                try
                {
                    while (!cts.IsCancellationRequested)
                    {
                        var table = manager.GetTable("ui");
                        var header = table.GetRawText("header");
                        var footer = table.GetRawText("footer");
                        if (!string.Equals(header, footer, StringComparison.Ordinal))
                        {
                            throw new InvalidOperationException(
                                $"Observed torn localization snapshot: header='{header}', footer='{footer}'.");
                        }
                    }
                }
                catch (Exception ex)
                {
                    lock (errors)
                    {
                        errors.Add(ex);
                    }
                }
            }, CancellationToken.None);
        }

        for (var version = 1; version <= 40; version++)
        {
            WriteConsistentVersion(source, version);
            manager.Reload();
        }

        await cts.CancelAsync().ConfigureAwait(false);
        await Task.WhenAll(readers).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(errors, Is.Empty);
            Assert.That(manager.GetText("ui", "header"), Is.EqualTo("v40"));
            Assert.That(manager.GetText("ui", "footer"), Is.EqualTo("v40"));
        });
    }

    private static void WriteConsistentVersion(InMemoryLocalizationTableSource source, int version)
    {
        var tag = string.Create(CultureInfo.InvariantCulture, $"v{version}");
        source.AddTable("en", "ui", new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["header"] = tag,
            ["footer"] = tag,
        });
    }
}
