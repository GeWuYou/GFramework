// Copyright (c) 2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Core.Abstractions.Localization;
using GFramework.Godot.Localization;

namespace GFramework.Godot.Tests.Localization;

/// <summary>
///     验证 <see cref="GodotLocalizedControlBinder" /> 的初始应用、语言切换自动刷新、重复绑定覆盖、失效目标清理与释放退订行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotLocalizedControlBinderTests
{
    /// <summary>验证绑定键与结构化消息在初次绑定及语言切换时自动刷新，并在目标失效或解绑后自动移除。</summary>
    [Test]
    public void Binder_ShouldApplyImmediatelyRefreshOnLocaleChangeAndPruneDeadTargets()
    {
        var backend = new InMemoryTranslationBackend();
        backend.SetTranslation("en", "ui.play", "Play");
        backend.SetTranslation("zh_CN", "ui.play", "开始游戏");
        backend.SetTranslation("en", "ui.wave", "Wave {0}");
        backend.SetTranslation("zh_CN", "ui.wave", "第 {0} 波");

        var localization = new GodotLocalizationService(
            new GodotLocalizationOptions { DefaultLocale = "en" },
            backend);
        using var binder = new GodotLocalizedControlBinder(localization);

        var playTarget = new FakeTextControl();
        var waveTarget = new FakeTextControl();
        var currentWave = 3;

        binder.BindCustom(playTarget, "ui.play", text => playTarget.Text = text, isAlive: () => playTarget.IsAlive);
        binder.BindMessage(
            waveTarget,
            () => LocalizedMessage.Of("ui.wave", currentWave),
            text => waveTarget.Text = text,
            isAlive: () => waveTarget.IsAlive);

        Assert.Multiple(() =>
        {
            Assert.That(playTarget.Text, Is.EqualTo("Play"));
            Assert.That(waveTarget.Text, Is.EqualTo("Wave 3"));
            Assert.That(binder.BindingCount, Is.EqualTo(2));
        });

        currentWave = 7;
        localization.SetLocale("zh_CN");

        Assert.Multiple(() =>
        {
            Assert.That(playTarget.Text, Is.EqualTo("开始游戏"));
            Assert.That(waveTarget.Text, Is.EqualTo("第 7 波"));
        });

        // 目标失效后在下次刷新时被自动摘除。
        playTarget.IsAlive = false;
        var refreshed = binder.RefreshAll();
        Assert.Multiple(() =>
        {
            Assert.That(refreshed, Is.EqualTo(1));
            Assert.That(binder.BindingCount, Is.EqualTo(1));
        });
    }

    /// <summary>验证重复绑定同一目标会替换旧绑定且释放绑定器后不再响应后续语言切换。</summary>
    [Test]
    public void Binder_ShouldReplaceDuplicateTargetAndUnsubscribeOnDispose()
    {
        var backend = new InMemoryTranslationBackend();
        backend.SetTranslation("en", "k1", "One");
        backend.SetTranslation("en", "k2", "Two");
        backend.SetTranslation("zh_CN", "k2", "二");

        var localization = new GodotLocalizationService(
            new GodotLocalizationOptions { DefaultLocale = "en" },
            backend);
        var binder = new GodotLocalizedControlBinder(localization);
        var target = new FakeTextControl();

        binder.BindCustom(target, "k1", text => target.Text = text);
        binder.BindCustom(target, "k2", text => target.Text = text);

        Assert.Multiple(() =>
        {
            Assert.That(binder.BindingCount, Is.EqualTo(1));
            Assert.That(target.Text, Is.EqualTo("Two"));
        });

        binder.Dispose();
        localization.SetLocale("zh_CN");

        Assert.Multiple(() =>
        {
            Assert.That(binder.BindingCount, Is.EqualTo(0));
            Assert.That(target.Text, Is.EqualTo("Two"));
            Assert.Throws<ObjectDisposedException>(() => binder.BindCustom(target, "k1", _ => { }));
        });
    }

    /// <summary>纯托管文本控件替身。</summary>
    private sealed class FakeTextControl
    {
        /// <summary>获取或设置当前显示的文本。</summary>
        public string Text { get; set; } = string.Empty;

        /// <summary>获取或设置控件是否仍处于有效存活状态。</summary>
        public bool IsAlive { get; set; } = true;
    }

    /// <summary>用于测试本地化服务的内存翻译后端。</summary>
    private sealed class InMemoryTranslationBackend : IGodotTranslationBackend
    {
        private readonly Dictionary<(string Locale, string Key), string> _entries = [];
        private string _locale = "en";

        /// <summary>写入指定语言与键的翻译文本。</summary>
        /// <param name="locale">语言代码。</param>
        /// <param name="key">翻译键。</param>
        /// <param name="value">翻译文本。</param>
        public void SetTranslation(string locale, string key, string value) => _entries[(locale, key)] = value;

        /// <inheritdoc />
        public string GetLocale() => _locale;

        /// <inheritdoc />
        public void SetLocale(string locale) => _locale = locale;

        /// <inheritdoc />
        public string Translate(string key) =>
            _entries.TryGetValue((_locale, key), out var value) ? value : key;

        /// <inheritdoc />
        public string TranslatePlural(string singularKey, string pluralKey, int count) =>
            Translate(count == 1 ? singularKey : pluralKey);
    }
}
