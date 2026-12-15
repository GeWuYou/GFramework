// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using Moq;
using GFramework.Core.Abstractions.Localization;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;

namespace GFramework.Godot.Tests.Setting;

/// <summary>
///     覆盖 Godot 本地化设置应用器的语言同步行为，防止持久化语言仅影响 Godot 而未同步框架管理器。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotLocalizationSettingsTests
{
    /// <summary>
    ///     验证应用英文设置时，会同时同步 Godot locale 与框架语言管理器。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task ApplyAsync_ShouldSyncEnglishToGodotLocaleAndFrameworkLanguage()
    {
        var manager = new Mock<ITableLocalizationService>(MockBehavior.Strict);
        manager.Setup(it => it.NormalizeLocale(locale: null)).Returns("eng");
        manager.Setup(it => it.SetLocale("eng")).Returns(value: true);
        string? appliedLocale = null;

        var applicator = CreateApplicator("English", manager.Object, locale => appliedLocale = locale);

        await applicator.ApplyAsync();

        Assert.That(appliedLocale, Is.EqualTo("en"));
        manager.Verify(it => it.SetLocale("eng"), Times.Once);
    }

    /// <summary>
    ///     验证应用简体中文设置时，会同时同步 Godot locale 与框架语言管理器。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task ApplyAsync_ShouldSyncChineseToGodotLocaleAndFrameworkLanguage()
    {
        var manager = new Mock<ITableLocalizationService>(MockBehavior.Strict);
        manager.Setup(it => it.NormalizeLocale(locale: null)).Returns("eng");
        manager.Setup(it => it.SetLocale("zhs")).Returns(value: true);
        string? appliedLocale = null;

        var applicator = CreateApplicator("简体中文", manager.Object, locale => appliedLocale = locale);

        await applicator.ApplyAsync();

        Assert.That(appliedLocale, Is.EqualTo("zh_CN"));
        manager.Verify(it => it.SetLocale("zhs"), Times.Once);
    }

    /// <summary>
    ///     验证未知语言会回退到英文 locale，并同步默认框架语言代码。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task ApplyAsync_ShouldFallbackUnknownLanguageToEnglish()
    {
        var manager = new Mock<ITableLocalizationService>(MockBehavior.Strict);
        manager.Setup(it => it.NormalizeLocale(locale: null)).Returns("eng");
        manager.Setup(it => it.SetLocale("eng")).Returns(value: true);
        string? appliedLocale = null;

        var applicator = CreateApplicator("Esperanto", manager.Object, locale => appliedLocale = locale);

        await applicator.ApplyAsync();

        Assert.That(appliedLocale, Is.EqualTo("en"));
        manager.Verify(it => it.SetLocale("eng"), Times.Once);
    }

    /// <summary>
    ///     同时存在两个模型时，每个应用器只使用显式注入的管理器。
    /// </summary>
    /// <returns>表示两个独立语言应用完成的任务。</returns>
    [Test]
    public async Task ApplyAsync_ShouldUseOnlyItsInjectedManager()
    {
        var firstManager = new Mock<ITableLocalizationService>(MockBehavior.Strict);
        var secondManager = new Mock<ITableLocalizationService>(MockBehavior.Strict);
        firstManager.Setup(manager => manager.NormalizeLocale(locale: null)).Returns("eng");
        secondManager.Setup(manager => manager.NormalizeLocale(locale: null)).Returns("eng");
        firstManager.Setup(manager => manager.SetLocale("eng")).Returns(value: true);
        secondManager.Setup(manager => manager.SetLocale("zhs")).Returns(value: true);
        var firstModel = new Mock<ISettingsModel>(MockBehavior.Strict);
        var secondModel = new Mock<ISettingsModel>(MockBehavior.Strict);
        firstModel.Setup(model => model.GetData<LocalizationSettings>())
            .Returns(new LocalizationSettings { Language = "English" });
        secondModel.Setup(model => model.GetData<LocalizationSettings>())
            .Returns(new LocalizationSettings { Language = "简体中文" });

        var first = new GodotLocalizationSettings(firstModel.Object, new LocalizationMap(), firstManager.Object, _ => { });
        var second = new GodotLocalizationSettings(secondModel.Object, new LocalizationMap(), secondManager.Object, _ => { });
        await first.ApplyAsync();
        await second.ApplyAsync();

        firstManager.Verify(manager => manager.SetLocale("eng"), Times.Once);
        secondManager.Verify(manager => manager.SetLocale("zhs"), Times.Once);
    }

    /// <summary>
    ///     验证默认映射可识别标准 locale 码与大小写/空白变体，避免将 <c>zh_CN</c> 误回退为英文。
    /// </summary>
    /// <param name="storedLanguage">持久化设置中的语言字符串。</param>
    /// <param name="expectedGodotLocale">期望解析的 Godot locale。</param>
    /// <param name="expectedFrameworkLanguage">期望解析的框架语言码。</param>
    /// <returns>表示异步断言完成的任务。</returns>
    [TestCase("zh_CN", "zh_CN", "zhs")]
    [TestCase("zh-CN", "zh_CN", "zhs")]
    [TestCase("zh", "zh_CN", "zhs")]
    [TestCase(" zh_CN ", "zh_CN", "zhs")]
    [TestCase("zhs", "zh_CN", "zhs")]
    [TestCase("en", "en", "eng")]
    [TestCase("en_US", "en", "eng")]
    [TestCase("EN-US", "en", "eng")]
    [TestCase(" en ", "en", "eng")]
    [TestCase("english", "en", "eng")]
    public async Task ApplyAsync_ShouldRecognizeCanonicalLocaleCodes(
        string storedLanguage,
        string expectedGodotLocale,
        string expectedFrameworkLanguage)
    {
        var manager = new Mock<ITableLocalizationService>(MockBehavior.Strict);
        manager.Setup(it => it.NormalizeLocale(locale: null)).Returns("eng");
        manager.Setup(it => it.SetLocale(expectedFrameworkLanguage)).Returns(value: true);
        string? appliedLocale = null;

        var applicator = CreateApplicator(storedLanguage, manager.Object, locale => appliedLocale = locale);

        await applicator.ApplyAsync();

        Assert.That(appliedLocale, Is.EqualTo(expectedGodotLocale));
        manager.Verify(it => it.SetLocale(expectedFrameworkLanguage), Times.Once);
    }

    /// <summary>
    ///     验证自定义映射表未包含中文目标时，标准 locale 规范化不会越权返回未配置的语言。
    /// </summary>
    [Test]
    public void LocalizationMap_CustomMapWithoutChinese_ShouldFallbackToDefault()
    {
        var customMap = new LocalizationMap(
            new Dictionary<string, string>(StringComparer.Ordinal) { ["English"] = "en" },
            new Dictionary<string, string>(StringComparer.Ordinal) { ["English"] = "eng" });

        Assert.Multiple(() =>
        {
            Assert.That(customMap.ResolveGodotLocale("zh_CN"), Is.EqualTo("en"));
            Assert.That(customMap.ResolveFrameworkLanguage("zh_CN"), Is.EqualTo("eng"));
        });
    }

    /// <summary>
    ///     验证自定义映射采用非默认框架语言码（例如 <c>zh-CN</c>）时，标准 locale 别名在两侧通过同一键一致解析。
    /// </summary>
    [Test]
    public void LocalizationMap_CustomMapWithBcp47FrameworkCode_ShouldResolveBothSidesConsistently()
    {
        var customMap = new LocalizationMap(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["zh-CN"] = "zh_CN",
                ["en"] = "en",
            },
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["zh-CN"] = "zh-CN",
                ["en"] = "en",
            });

        Assert.Multiple(() =>
        {
            Assert.That(customMap.ResolveGodotLocale("zh_CN"), Is.EqualTo("zh_CN"));
            Assert.That(customMap.ResolveFrameworkLanguage("zh_CN"), Is.EqualTo("zh-CN"));
            Assert.That(customMap.ResolveGodotLocale("zh-Hans"), Is.EqualTo("zh_CN"));
            Assert.That(customMap.ResolveFrameworkLanguage("zh-Hans"), Is.EqualTo("zh-CN"));
        });
    }

    /// <summary>
    ///     验证两个映射表使用不同键（如 <c>Chinese</c> 与 <c>简体中文</c>）时，两侧仍各自保留标准 locale 解析。
    /// </summary>
    [Test]
    public void LocalizationMap_CustomMapsWithDisjointKeys_ShouldResolveEachDictionaryCanonically()
    {
        var customMap = new LocalizationMap(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Chinese"] = "zh_CN",
                ["English"] = "en",
            },
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["简体中文"] = "zhs",
                ["English"] = "eng",
            });

        Assert.Multiple(() =>
        {
            Assert.That(customMap.ResolveGodotLocale("zh_CN"), Is.EqualTo("zh_CN"));
            Assert.That(customMap.ResolveFrameworkLanguage("zh_CN"), Is.EqualTo("zhs"));
            Assert.That(customMap.ResolveGodotLocale("zh-Hans"), Is.EqualTo("zh_CN"));
            Assert.That(customMap.ResolveFrameworkLanguage("zh-Hans"), Is.EqualTo("zhs"));
        });
    }

    /// <summary>
    ///     验证自定义框架语言码为非标准标识但与 Godot 映射共享同一键时，标准 locale 别名可通过共享键解析到一致目标。
    /// </summary>
    [Test]
    public void LocalizationMap_CustomMapsWithOpaqueFrameworkCode_ShouldResolveViaSharedKey()
    {
        var customMap = new LocalizationMap(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["CN"] = "zh_CN",
                ["EN"] = "en",
            },
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["CN"] = "custom_cn",
                ["EN"] = "custom_en",
            });

        Assert.Multiple(() =>
        {
            Assert.That(customMap.ResolveGodotLocale("zh_CN"), Is.EqualTo("zh_CN"));
            Assert.That(customMap.ResolveFrameworkLanguage("zh_CN"), Is.EqualTo("custom_cn"));
            Assert.That(customMap.ResolveGodotLocale("zh-Hans"), Is.EqualTo("zh_CN"));
            Assert.That(customMap.ResolveFrameworkLanguage("zh-Hans"), Is.EqualTo("custom_cn"));
        });
    }

    /// <summary>
    ///     验证两张映射表以相反顺序包含多个共享英语键时，别名输入（如 <c>en-AU</c>）在两侧确定性选中同一个共享键。
    /// </summary>
    [Test]
    public void LocalizationMap_ReverseOrderedMultiEntryMaps_ShouldSelectSameSharedKeyOnBothSides()
    {
        var customMap = new LocalizationMap(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["en-US"] = "en_US",
                ["en-GB"] = "en_GB",
            },
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["en-GB"] = "custom_gb",
                ["en-US"] = "custom_us",
            });

        Assert.Multiple(() =>
        {
            Assert.That(customMap.ResolveGodotLocale("en-AU"), Is.EqualTo("en_GB"));
            Assert.That(customMap.ResolveFrameworkLanguage("en-AU"), Is.EqualTo("custom_gb"));
        });
    }

    /// <summary>
    ///     验证提供自定义回退语言时，未知与空语言输入在 Godot locale 与框架语言码两侧均回退至该自定义默认语言。
    /// </summary>
    [Test]
    public void LocalizationMap_WithCustomFallback_ShouldFallbackUnknownAndBlankToCustomDefault()
    {
        var map = new LocalizationMap();

        Assert.Multiple(() =>
        {
            Assert.That(map.ResolveGodotLocale("fr_FR", "zh_CN"), Is.EqualTo("zh_CN"));
            Assert.That(map.ResolveFrameworkLanguage("fr_FR", "zh_CN"), Is.EqualTo("zhs"));
            Assert.That(map.ResolveGodotLocale("  ", "简体中文"), Is.EqualTo("zh_CN"));
            Assert.That(map.ResolveFrameworkLanguage(storedLanguage: null, "简体中文"), Is.EqualTo("zhs"));
            Assert.That(map.ResolveGodotLocale("en_US", "zh_CN"), Is.EqualTo("en"));
            Assert.That(map.ResolveFrameworkLanguage("en_US", "zh_CN"), Is.EqualTo("eng"));
            Assert.That(map.ResolveGodotLocale("unknown_locale", "fr_FR"), Is.EqualTo("fr_FR"));
            Assert.That(map.ResolveFrameworkLanguage("unknown_locale", "fra"), Is.EqualTo("fra"));
        });
    }

    private static GodotLocalizationSettings CreateApplicator(
        string language,
        ITableLocalizationService manager,
        Action<string> applyGodotLocale)
    {
        var settingsModel = new Mock<ISettingsModel>(MockBehavior.Strict);
        settingsModel.Setup(it => it.GetData<LocalizationSettings>()).Returns(new LocalizationSettings
        {
            Language = language,
        });

        return new GodotLocalizationSettings(settingsModel.Object, new LocalizationMap(), manager,
            applyGodotLocale);
    }
}
