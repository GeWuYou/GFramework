// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using GFramework.Core.Abstractions.Localization;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;
using GFramework.Godot.Input;
using GFramework.Godot.Acceptance;
using GFramework.Godot.Typography;
using Godot;

namespace GFramework.Godot.Tests.Input;

/// <summary>
///     验证 IME 有效键解析/数字行提取、本地化感知动作标签缓存、内置默认字号协调器与画布字号解析、
///     以及调试控制台 IME 切换热键判定。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotInputAndTypographyEnhancementsTests
{
    /// <summary>验证 GodotImeKeyHelper 的 ResolveEffectiveKey、MatchesKey 与 TryGetDigitRowNumber。</summary>
    [Test]
    public void GodotImeKeyHelper_Should_ResolveEffectiveKeyMatchAndExtractDigitRow()
    {
        var fallbackPhysical = GodotImeKeyHelper.ResolveEffectiveKey(Key.None, Key.E, Key.None);
        var fallbackLabel = GodotImeKeyHelper.ResolveEffectiveKey(Key.None, Key.None, Key.F);
        var matchesPhysical = GodotImeKeyHelper.MatchesKey(Key.None, Key.Quoteleft, Key.Quoteleft);
        var digitFromPhysical = GodotImeKeyHelper.TryGetDigitRowNumber(Key.None, Key.Key5, out var d5);
        var digitFromUnicode = GodotImeKeyHelper.TryGetDigitRowNumber(Key.None, Key.None, out var d9, unicode: '9');
        var nonDigit = GodotImeKeyHelper.TryGetDigitRowNumber(Key.A, Key.A, out var dNone);

        Assert.Multiple(() =>
        {
            Assert.That(fallbackPhysical, Is.EqualTo(Key.E));
            Assert.That(fallbackLabel, Is.EqualTo(Key.F));
            Assert.That(matchesPhysical, Is.True);
            Assert.That(digitFromPhysical, Is.True);
            Assert.That(d5, Is.EqualTo(5));
            Assert.That(digitFromUnicode, Is.True);
            Assert.That(d9, Is.EqualTo(9));
            Assert.That(nonDigit, Is.False);
            Assert.That(dNone, Is.EqualTo(-1));
        });
    }

    /// <summary>验证 GodotInputActionLabelCache 监听 LocaleChanged、递增 CacheVersion、支持 GetAllLabels 与本地化键帽钩子。</summary>
    [Test]
    public void GodotInputActionLabelCache_Should_InvalidateOnLocaleChangeAndFormatAllLabels()
    {
        var store = new InputBindingStore(new InputBindingSnapshot(
        [
            new InputActionBinding(
                "jump",
                [
                    GodotInputBindingStore.LogicalKey(Key.Space),
                    GodotInputBindingStore.LogicalKey(Key.W),
                ]),
        ]));
        var localization = new StubLocalizationService();
        using var cache = new GodotInputActionLabelCache(
            store,
            localization,
            localizedKeyFormatter: static (key, loc) =>
                key == Key.Space && string.Equals(loc?.CurrentLocale, "zh_CN", StringComparison.Ordinal) ? "空格" : key.ToString());

        var initialVersion = cache.CacheVersion;
        var enPrimary = cache.GetPrimaryLabel("jump");
        var enAll = cache.GetAllLabels("jump");

        localization.SetLocale("zh_CN");
        var zhVersion = cache.CacheVersion;
        var zhPrimary = cache.GetPrimaryLabel("jump");
        var zhAll = cache.GetAllLabels("jump");

        Assert.Multiple(() =>
        {
            Assert.That(initialVersion, Is.EqualTo(0));
            Assert.That(enPrimary, Is.EqualTo("Space"));
            Assert.That(enAll, Is.EqualTo((string[])["Space", "W"]));
            Assert.That(zhVersion, Is.EqualTo(1));
            Assert.That(zhPrimary, Is.EqualTo("空格"));
            Assert.That(zhAll, Is.EqualTo((string[])["空格", "W"]));
        });
    }

    /// <summary>验证内置默认字号枚举工厂与 ResolveCanvasSize 缩放钳制行为。</summary>
    [Test]
    public void GodotTextScaleCoordinator_DefaultFactoryAndCanvasSize_Should_ScaleAndClamp()
    {
        var coordinator = GodotTextScaleCoordinator.CreateDefault(GodotTextScalePreset.Standard);
        var stdBody = coordinator.ResolveSize(GodotFontRole.Body);
        var stdCanvas = coordinator.ResolveCanvasSize(20, 12, 28);

        coordinator.SetPreset(GodotTextScalePreset.ExtraLarge, applyToSceneTree: false);
        var xlBody = coordinator.ResolveSize(GodotFontRole.Body);
        var xlCanvas = coordinator.ResolveCanvasSize(20, 12, 24);
        var staticClamped = GodotTextScaleCoordinator.ResolveCanvasSize(40, 10, 22);

        Assert.Multiple(() =>
        {
            Assert.That(stdBody, Is.EqualTo(16));
            Assert.That(stdCanvas, Is.EqualTo(20));
            Assert.That(xlBody, Is.GreaterThan(stdBody));
            Assert.That(xlCanvas, Is.EqualTo(24));
            Assert.That(staticClamped, Is.EqualTo(22));
        });
    }

    /// <summary>验证调试控制台默认切换热键兼容反引号、波浪号、F10 及中文 IME 键码，并在关闭态保护外部文本输入框。</summary>
    [Test]
    public void GodotDebugConsoleOverlay_IsDefaultToggleKey_Should_HandleImeKeysAndTextFocus()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotDebugConsoleOverlay.IsDefaultToggleKey(Key.F10, Key.None, Key.None, 0, isConsoleOpen: false, isTextInputFocused: true), Is.True);
            Assert.That(GodotDebugConsoleOverlay.IsDefaultToggleKey(Key.None, Key.Quoteleft, Key.None, 0, isConsoleOpen: false, isTextInputFocused: false), Is.True);
            Assert.That(GodotDebugConsoleOverlay.IsDefaultToggleKey(Key.Asciitilde, Key.None, Key.None, '~', isConsoleOpen: false, isTextInputFocused: false), Is.True);
            Assert.That(GodotDebugConsoleOverlay.IsDefaultToggleKey(Key.None, Key.None, Key.None, '\u00B7', isConsoleOpen: false, isTextInputFocused: false), Is.True);
            Assert.That(GodotDebugConsoleOverlay.IsDefaultToggleKey(Key.Quoteleft, Key.Quoteleft, Key.None, '`', isConsoleOpen: false, isTextInputFocused: true), Is.False);
            Assert.That(GodotDebugConsoleOverlay.IsDefaultToggleKey(Key.Quoteleft, Key.Quoteleft, Key.None, '`', isConsoleOpen: true, isTextInputFocused: true), Is.True);
            Assert.That(GodotDebugConsoleOverlay.IsDefaultToggleKey(Key.A, Key.A, Key.None, 'a', isConsoleOpen: false, isTextInputFocused: false), Is.False);
        });
    }

    private sealed class StubLocalizationService : ILocalizationService
    {
        public string CurrentLocale { get; private set; } = "en";
        public CultureInfo CurrentCulture => CultureInfo.InvariantCulture;
        public IReadOnlyList<string> AvailableLocales { get; } = ["en", "zh_CN"];
        public event EventHandler<LocaleChangedEventArgs>? LocaleChanged;

        public string NormalizeLocale(string? locale) => string.IsNullOrWhiteSpace(locale) ? "en" : locale;

        public bool SetLocale(string? locale)
        {
            var next = NormalizeLocale(locale);
            if (string.Equals(CurrentLocale, next, StringComparison.Ordinal))
            {
                return false;
            }

            var prev = CurrentLocale;
            CurrentLocale = next;
            LocaleChanged?.Invoke(this, new LocaleChangedEventArgs(prev, next, CurrentCulture));
            return true;
        }

        public string Get(string? key, params object?[] arguments) => key ?? string.Empty;
        public string Get(LocalizedMessage? message) => message?.Key ?? string.Empty;
        public string GetPlural(string singularKey, string pluralKey, long count, params object?[] arguments) => count == 1 ? singularKey : pluralKey;
        public bool TryGet(string key, out string text)
        {
            text = key;
            return true;
        }

        public void RegisterFormatter(string name, ILocalizationFormatter formatter)
        {
        }

        public ILocalizationFormatter? GetFormatter(string name) => null;
    }
}
