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
///     事件去重、结构化 <see cref="LocalizedMessage" /> 递归翻译、单复数解析及缺失键回退行为。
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
        var events = new List<LocaleChangedEventArgs>();
        service.LocaleChanged += (_, args) => events.Add(args);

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
            Assert.That(service.AvailableLocales, Is.EquivalentTo((string[])["zh_CN", "en"]));
            Assert.That(backend.SetLocaleHistory, Is.EqualTo((string[])["zh_CN", "en"]));
            Assert.That(events, Has.Count.EqualTo(1));
            Assert.That(events[0].PreviousLocale, Is.EqualTo("zh_CN"));
            Assert.That(events[0].CurrentLocale, Is.EqualTo("en"));
        });
    }

    /// <summary>
    ///     验证复合格式化、嵌套 <see cref="LocalizedMessage" /> 递归翻译、单复数解析、格式错误保护与受控键前缀缺失回退。
    /// </summary>
    [Test]
    public void Get_Should_FormatLocalizedMessagesPluralsAndFallbackOnMissingOrInvalidEntries()
    {
        var backend = new FakeTranslationBackend("en")
        {
            Entries =
            {
                ["l10n.battle.banner"] = "Wave {0}: {1}",
                ["l10n.unit.vanguard"] = "Vanguard",
                ["l10n.unit.one"] = "{0} unit",
                ["l10n.unit.many"] = "{0} units",
                ["l10n.bad.format"] = "Invalid {0} and {1}",
                ["l10n.ui.common.unavailable_text"] = "[Missing]",
            },
        };
        var warnings = new List<string>();
        var service = new GodotLocalizationService(
            new GodotLocalizationOptions
            {
                DefaultLocale = "en",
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
        var singular = service.GetPlural("l10n.unit.one", "l10n.unit.many", 1, 1);
        var plural = service.GetPlural("l10n.unit.one", "l10n.unit.many", 5, 5);
        var foundExisting = service.TryGet("l10n.unit.vanguard", out var rawExisting);
        var foundMissing = service.TryGet("l10n.missing.key", out var rawMissing);

        Assert.Multiple(() =>
        {
            Assert.That(resolvedMessage, Is.EqualTo("Wave 3: Vanguard"));
            Assert.That(resolvedMissing, Is.EqualTo("[Missing]"));
            Assert.That(resolvedBadFormat, Is.EqualTo("[Missing]"));
            Assert.That(resolvedPlain, Is.EqualTo("unprefixed.literal"));
            Assert.That(singular, Is.EqualTo("1 unit"));
            Assert.That(plural, Is.EqualTo("5 units"));
            Assert.That(foundExisting, Is.True);
            Assert.That(rawExisting, Is.EqualTo("Vanguard"));
            Assert.That(foundMissing, Is.False);
            Assert.That(rawMissing, Is.Empty);
            Assert.That(service.Get(LocalizedMessage.Empty), Is.Empty);
            Assert.That(service.GetFormatter("plural"), Is.Not.Null);
            Assert.That(warnings, Is.EqualTo((string[])["l10n.missing.key", "l10n.bad.format"]));
        });
    }

    /// <summary>验证独立词条按区域文化和数量选择，并只使用普通翻译查询。</summary>
    [TestCase("en", 1L, "one")]
    [TestCase("en", -1L, "one")]
    [TestCase("en", 0L, "many")]
    [TestCase("en", 2L, "many")]
    [TestCase("en", long.MinValue, "many")]
    [TestCase("zh_CN", 1L, "many")]
    [TestCase("zh_CN", 2L, "many")]
    public void GetPluralFromKeys_Should_SelectAndFormatWithoutNativePlural(string locale, long count, string form)
    {
        var backend = new FakeTranslationBackend(locale)
        {
            Entries =
            {
                ["l10n.unit.one"] = "one {0}",
                ["l10n.unit.many"] = "many {0}",
            },
            NativePluralTemplate = "native {0}",
        };
        var service = new GodotLocalizationService(new GodotLocalizationOptions { DefaultLocale = locale }, backend);

        var result = service.GetPluralFromKeys("l10n.unit.one", "l10n.unit.many", count, "item");

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo($"{form} item"));
            Assert.That(backend.NativePluralCalls, Is.Zero);
        });
    }

    /// <summary>验证独立词条可以只提供一个键，并复用普通查询的缺失键回退。</summary>
    [Test]
    public void GetPluralFromKeys_Should_UseTheOnlyProvidedKeyAndStandardMissingKeyFallback()
    {
        var backend = new FakeTranslationBackend("en")
        {
            Entries =
            {
                ["l10n.unit.one"] = "{0} unit",
                ["l10n.fallback"] = "[Missing]",
            },
        };
        var service = new GodotLocalizationService(
            new GodotLocalizationOptions { AuthoredKeyPrefix = "l10n.", MissingKeyFallbackKey = "l10n.fallback" },
            backend);

        Assert.Multiple(() =>
        {
            Assert.That(service.GetPluralFromKeys("l10n.unit.one", "", 2, 2), Is.EqualTo("2 unit"));
            Assert.That(service.GetPluralFromKeys("", "l10n.unit.one", 1, 1), Is.EqualTo("1 unit"));
            Assert.That(service.GetPluralFromKeys("", "", 2), Is.Empty);
            Assert.That(service.GetPluralFromKeys("l10n.unit.one", "l10n.unit.many", 2, 2), Is.EqualTo("[Missing]"));
            Assert.That(backend.NativePluralCalls, Is.Zero);
        });
    }

    /// <summary>验证现有复数入口继续优先使用原生后端提供的模板。</summary>
    [Test]
    public void GetPlural_Should_PreferNativePluralTemplate()
    {
        var backend = new FakeTranslationBackend("en") { NativePluralTemplate = "native {0}" };
        var service = new GodotLocalizationService(backend: backend);

        Assert.Multiple(() =>
        {
            Assert.That(service.GetPlural("l10n.unit.one", "l10n.unit.many", 2, 2), Is.EqualTo("native 2"));
            Assert.That(backend.NativePluralCalls, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotLocalizationSettings" /> 通过统一 <see cref="ILocalizationService" /> 同步语言并触发变更事件。
    /// </summary>
    /// <returns>表示异步测试完成的任务。</returns>
    [Test]
    public async Task GodotLocalizationSettings_WithLocalizationService_Should_SyncServiceAtomically()
    {
        var localizationData = new LocalizationSettings { Language = "English" };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<LocalizationSettings>()).Returns(localizationData);

        var backend = new FakeTranslationBackend("zh_CN");
        var service = new GodotLocalizationService(
            new GodotLocalizationOptions { DefaultLocale = "zh_CN", LocalizationMap = new LocalizationMap() },
            backend);
        var changeCount = 0;
        service.LocaleChanged += (_, _) => changeCount++;

        var applicator = new GodotLocalizationSettings(model.Object, new LocalizationMap(), service);
        await applicator.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(applicator.LocalizationService, Is.SameAs(service));
            Assert.That(service.CurrentLocale, Is.EqualTo("en"));
            Assert.That(backend.GetLocale(), Is.EqualTo("en"));
            Assert.That(changeCount, Is.EqualTo(1));
        });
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

        var normalizedUnknown = service.NormalizeLocale("fr_FR");
        var applicator = new GodotLocalizationSettings(model.Object, new LocalizationMap(), service);
        await applicator.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(normalizedUnknown, Is.EqualTo("zh_CN"));
            Assert.That(service.CurrentLocale, Is.EqualTo("zh_CN"));
            Assert.That(backend.GetLocale(), Is.EqualTo("zh_CN"));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotLocalizationService" /> 构造同步后端语言、在复合模板中执行已注册格式化器并隔离事件订阅方异常。
    /// </summary>
    [Test]
    public void Service_Should_SyncCtorLocaleExecuteFormattersAndIsolateLocaleChangedErrors()
    {
        var backend = new FakeTranslationBackend("en")
        {
            Entries =
            {
                ["l10n.gold"] = "Gold: {0:compact}",
                ["l10n.flag"] = "Status: {0:if:ON|OFF}",
                ["l10n.standard"] = "Value: {0:N0}",
            },
        };
        var service = new GodotLocalizationService(
            new GodotLocalizationOptions { DefaultLocale = "zh_CN", LocalizationMap = new LocalizationMap() },
            backend);

        // 首次翻译查询前懒同步后端语言，确保构造期可在无原生引擎环境下安全装配且首次翻译语言一致。
        _ = service.Get("l10n.gold", 1500);
        Assert.That(backend.GetLocale(), Is.EqualTo("zh_CN"));

        var secondListenerInvoked = false;
        service.LocaleChanged += (_, _) => throw new InvalidOperationException("listener boom");
        service.LocaleChanged += (_, _) => secondListenerInvoked = true;

        Assert.DoesNotThrow(() => service.SetLocale("en"));
        Assert.Multiple(() =>
        {
            Assert.That(secondListenerInvoked, Is.True);
            Assert.That(service.Get("l10n.gold", 1500), Is.EqualTo("Gold: 1.5K"));
            Assert.That(service.Get("l10n.flag", true), Is.EqualTo("Status: ON"));
            Assert.That(service.Get("l10n.flag", false), Is.EqualTo("Status: OFF"));
            Assert.That(service.Get("l10n.standard", 12345), Is.EqualTo("Value: 12,345"));
        });
    }

    /// <summary>
    ///     验证首次后端语言同步抛出异常时不会错误标记已同步，后端恢复后下一次查询会重试并完成同步。
    /// </summary>
    [Test]
    public void Get_WhenInitialBackendSyncThrows_Should_RetrySynchronizationAfterRecovery()
    {
        var backend = new FakeTranslationBackend("en")
        {
            ThrowOnNextSetLocale = true,
            Entries =
            {
                ["l10n.greeting"] = "你好",
            },
        };
        var service = new GodotLocalizationService(
            new GodotLocalizationOptions { DefaultLocale = "zh_CN", LocalizationMap = new LocalizationMap() },
            backend);

        Assert.Throws<InvalidOperationException>(() => service.Get("l10n.greeting"));
        Assert.That(backend.GetLocale(), Is.EqualTo("en"));

        var text = service.Get("l10n.greeting");
        Assert.Multiple(() =>
        {
            Assert.That(text, Is.EqualTo("你好"));
            Assert.That(backend.GetLocale(), Is.EqualTo("zh_CN"));
            Assert.That(backend.SetLocaleHistory, Is.EqualTo((string[])["zh_CN"]));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotLocalizationService.TryGet" /> 在首次语言同步失败时遵守不抛异常契约并返回 <see langword="false" />，
    ///     同时保留未同步状态供后续重试。
    /// </summary>
    [Test]
    public void TryGet_WhenInitialBackendSyncThrows_Should_ReturnFalseAndRetryAfterRecovery()
    {
        var backend = new FakeTranslationBackend("en")
        {
            ThrowOnNextSetLocale = true,
            Entries =
            {
                ["l10n.greeting"] = "你好",
            },
        };
        var service = new GodotLocalizationService(
            new GodotLocalizationOptions { DefaultLocale = "zh_CN", LocalizationMap = new LocalizationMap() },
            backend);

        var firstFound = service.TryGet("l10n.greeting", out var firstText);
        var secondFound = service.TryGet("l10n.greeting", out var secondText);

        Assert.Multiple(() =>
        {
            Assert.That(firstFound, Is.False);
            Assert.That(firstText, Is.Empty);
            Assert.That(secondFound, Is.True);
            Assert.That(secondText, Is.EqualTo("你好"));
            Assert.That(backend.GetLocale(), Is.EqualTo("zh_CN"));
        });
    }

    private sealed class FakeTranslationBackend(string initialLocale) : IGodotTranslationBackend
    {
        private string _locale = initialLocale;

        public bool ThrowOnNextSetLocale
        {
            get;
            set;
        }

        public Dictionary<string, string> Entries { get; } = new(StringComparer.Ordinal);

        public List<string> SetLocaleHistory { get; } = [];

        public string GetLocale() => _locale;

        public void SetLocale(string locale)
        {
            if (ThrowOnNextSetLocale)
            {
                ThrowOnNextSetLocale = false;
                throw new InvalidOperationException("Transient translation backend failure.");
            }

            _locale = locale;
            SetLocaleHistory.Add(locale);
        }

        public string Translate(string key) => Entries.TryGetValue(key, out var value) ? value : key;

        /// <summary>模拟原生复数查询返回的模板。</summary>
        public string? NativePluralTemplate
        {
            get;
            init;
        }

        /// <summary>记录原生复数查询次数，以区分两种复数入口。</summary>
        public int NativePluralCalls
        {
            get;
            private set;
        }

        public string TranslatePlural(string singularKey, string pluralKey, int count)
        {
            NativePluralCalls++;
            return NativePluralTemplate ?? (count == 1 ? singularKey : pluralKey);
        }
    }
}
