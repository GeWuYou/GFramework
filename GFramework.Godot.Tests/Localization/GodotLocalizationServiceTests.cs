// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Localization;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Godot.Localization;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;
using Moq;

namespace GFramework.Godot.Tests.Localization;

/// <summary>
///     验证 <see cref="GodotLocalizationService" /> 与 <see cref="GodotLocalizationSettings" /> 的语言同步、
///     事件去重、结构化 <see cref="LocalizedMessage" /> 递归翻译及缺失键回退行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotLocalizationServiceTests
{
    /// <summary>
    ///     验证语言规范化、后端同步去重、<see cref="GodotLocalizationService.LocaleChanged" /> 触发时机与区域文化更新。
    /// </summary>
    [Test]
    public void SetLocale_Should_NormalizeSyncBackendAndRaiseEventOnlyWhenChanged()
    {
        var backend = new FakeTranslationBackend("en");
        var service = new GodotLocalizationService(
            new GodotLocalizationOptions
            {
                DefaultLocale = "zh_CN",
                LocalizationMap = new LocalizationMap(),
            },
            backend);
        var events = new List<GodotLocaleChangedEventArgs>();
        service.LocaleChanged += (_, args) => events.Add(args);

        // 首次对齐默认语言时同步后端但不重复触发变更事件。
        var initialChanged = service.SetLocale("zh-CN");
        var switchedToEnglish = service.SetLocale("English");
        var repeatedEnglish = service.SetLocale("en_US");

        Assert.Multiple(() =>
        {
            Assert.That(initialChanged, Is.False);
            Assert.That(switchedToEnglish, Is.True);
            Assert.That(repeatedEnglish, Is.False);
            Assert.That(service.CurrentLocale, Is.EqualTo("en"));
            Assert.That(service.CurrentCulture.Name, Is.EqualTo("en-US"));
            Assert.That(backend.SetLocaleHistory, Is.EqualTo((string[])["zh_CN", "en"]));
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0].PreviousLocale, Is.EqualTo("zh_CN"));
            Assert.That(events[0].CurrentLocale, Is.EqualTo("en"));
        });
    }

    /// <summary>
    ///     验证复合格式化、嵌套 <see cref="LocalizedMessage" /> 递归翻译、格式错误保护与受控键前缀缺失回退。
    /// </summary>
    [Test]
    public void Get_Should_FormatLocalizedMessagesAndFallbackOnMissingOrInvalidEntries()
    {
        var backend = new FakeTranslationBackend("zh_CN")
        {
            Entries =
            {
                ["l10n.battle.banner"] = "波次 {0}：{1}",
                ["l10n.unit.vanguard"] = "先锋步兵",
                ["l10n.bad.format"] = "无效占位 {0} 与 {1}",
                ["l10n.ui.common.unavailable_text"] = "[文案缺失]",
            },
        };
        var warnings = new List<string>();
        var service = new GodotLocalizationService(
            new GodotLocalizationOptions
            {
                DefaultLocale = "zh_CN",
                AuthoredKeyPrefix = "l10n.",
                MissingKeyFallbackKey = "l10n.ui.common.unavailable_text",
                OnMissingOrInvalidKey = warnings.Add,
            },
            backend);

        var message = LocalizedMessage.Of(
            "l10n.battle.banner",
            LocalizedMessageArg.FromInteger(3),
            LocalizedMessageArg.FromMessage(LocalizedMessage.From("l10n.unit.vanguard")));

        var resolvedMessage = service.Get(message);
        var resolvedMissing = service.Get("l10n.missing.key");
        var resolvedBadFormat = service.Get("l10n.bad.format", 1);
        var resolvedPlain = service.Get("unprefixed.literal");

        Assert.Multiple(() =>
        {
            Assert.That(resolvedMessage, Is.EqualTo("波次 3：先锋步兵"));
            Assert.That(resolvedMissing, Is.EqualTo("[文案缺失]"));
            Assert.That(resolvedBadFormat, Is.EqualTo("[文案缺失]"));
            Assert.That(resolvedPlain, Is.EqualTo("unprefixed.literal"));
            Assert.That(service.Get(LocalizedMessage.Empty), Is.Empty);
            Assert.That(warnings, Is.EqualTo((string[])["l10n.missing.key", "l10n.bad.format"]));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotLocalizationSettings" /> 接线到 <see cref="GodotLocalizationService" /> 时同步更新服务与框架管理器，
    ///     同时保留既有四参数二进制构造函数签名。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task GodotLocalizationSettings_WithLocalizationService_Should_SyncServiceAndPreserveLegacyCtor()
    {
        var localizationData = new LocalizationSettings { Language = "English" };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<LocalizationSettings>()).Returns(localizationData);

        var manager = new Mock<ILocalizationManager>();
        var backend = new FakeTranslationBackend("zh_CN");
        var service = new GodotLocalizationService(
            new GodotLocalizationOptions { DefaultLocale = "zh_CN", LocalizationMap = new LocalizationMap() },
            backend);
        var changeCount = 0;
        service.LocaleChanged += (_, _) => changeCount++;

        var applicator = new GodotLocalizationSettings(model.Object, new LocalizationMap(), service, manager.Object);
        await applicator.ApplyAsync().ConfigureAwait(false);

        var legacyCtor = typeof(GodotLocalizationSettings).GetConstructor(
            [typeof(ISettingsModel), typeof(LocalizationMap), typeof(ILocalizationManager), typeof(Action<string>)]);

        Assert.Multiple(() =>
        {
            Assert.That(applicator.LocalizationService, Is.SameAs(service));
            Assert.That(service.CurrentLocale, Is.EqualTo("en"));
            Assert.That(backend.GetLocale(), Is.EqualTo("en"));
            Assert.That(changeCount, Is.EqualTo(1));
            Assert.That(legacyCtor, Is.Not.Null);
        });
        manager.Verify(static m => m.SetLanguage("eng"), Times.Once);
    }

    /// <summary>
    ///     验证配置自定义默认语言后，未知语言输入在服务与设置应用器中均回退到自定义默认语言而非硬编码英文。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task UnknownLocale_Should_FallbackToConfiguredDefaultLocale()
    {
        var backend = new FakeTranslationBackend("en");
        var service = new GodotLocalizationService(
            new GodotLocalizationOptions
            {
                DefaultLocale = "zh_CN",
                LocalizationMap = new LocalizationMap(),
            },
            backend);
        var localizationData = new LocalizationSettings { Language = "xx_INVALID" };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<LocalizationSettings>()).Returns(localizationData);
        var manager = new Mock<ILocalizationManager>();

        var normalizedUnknown = service.NormalizeLocale("fr_FR");
        var applicator = new GodotLocalizationSettings(model.Object, new LocalizationMap(), service, manager.Object);
        await applicator.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(normalizedUnknown, Is.EqualTo("zh_CN"));
            Assert.That(service.CurrentLocale, Is.EqualTo("zh_CN"));
            Assert.That(backend.GetLocale(), Is.EqualTo("zh_CN"));
        });
        manager.Verify(static m => m.SetLanguage("zhs"), Times.Once);
    }

    private sealed class FakeTranslationBackend(string initialLocale) : IGodotTranslationBackend
    {
        private string _locale = initialLocale;

        public Dictionary<string, string> Entries { get; } = new(StringComparer.Ordinal);

        public List<string> SetLocaleHistory { get; } = [];

        public string GetLocale() => _locale;

        public void SetLocale(string locale)
        {
            _locale = locale;
            SetLocaleHistory.Add(locale);
        }

        public string Translate(string key) => Entries.TryGetValue(key, out var value) ? value : key;
    }
}
