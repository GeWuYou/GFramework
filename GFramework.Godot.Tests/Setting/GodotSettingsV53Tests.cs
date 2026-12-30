// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GFramework.Core.Abstractions.Localization;
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Input;
using GFramework.Godot.Input;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;
using GFramework.Godot.UI.Settings;
using Godot;
using Moq;
using NUnit.Framework;

namespace GFramework.Godot.Tests.Setting;

/// <summary>
///     验证 v5.3.0 Godot 设置增强：最大化窗口下非几何应用保活回归、多语言 locale 别名规范化、
///     <see cref="LocalizationSettingsOptions" /> 集成、以及 <see cref="GodotRebindRowOptions" /> /
///     <see cref="SettingsRowFactoryOptions" /> / <see cref="SettingsSliderRowSpec" /> 扩展与向后兼容性。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotSettingsV53Tests
{
    /// <summary>验证最大化窗口下仅切换 VSync 或 MaxFps 并调用 <see cref="GodotGraphicsSettings.ApplyAsync" /> 与 <see cref="GodotGraphicsSettings.ApplyNonGeometry" /> 均不会取消最大化状态。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_NonGeometryChanges_ShouldNeverUnmaximizeWindow()
    {
        var graphics = new GraphicsSettings
        {
            WindowMode = WindowDisplayMode.Windowed,
            ResolutionWidth = 1280,
            ResolutionHeight = 720,
            VSync = true,
            MaxFps = 60,
        };
        var backend = new MaximizedTrackingDisplayBackend
        {
            Mode = DisplayServer.WindowMode.Windowed,
            Size = new Vector2I(1280, 720),
        };
        var applicator = GodotGraphicsSettings.ForData(graphics, backend);

        // 首次应用初始化几何缓存。
        await applicator.ApplyAsync().ConfigureAwait(false);

        // 用户手动将窗口最大化。
        backend.Mode = DisplayServer.WindowMode.Maximized;
        backend.ModeSetCount = 0;

        // 仅切换 VSync 与 MaxFps 后重新 ApplyAsync，不得取消最大化。
        graphics.VSync = false;
        graphics.MaxFps = 144;
        await applicator.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backend.Mode, Is.EqualTo(DisplayServer.WindowMode.Maximized));
            Assert.That(backend.ModeSetCount, Is.Zero);
            Assert.That(backend.VsyncMode, Is.EqualTo(DisplayServer.VSyncMode.Disabled));
            Assert.That(backend.MaxFps, Is.EqualTo(144));
        });

        // ApplyNonGeometry 同样不得触碰窗口模式。
        graphics.VSync = true;
        applicator.ApplyNonGeometry();
        Assert.Multiple(() =>
        {
            Assert.That(backend.Mode, Is.EqualTo(DisplayServer.WindowMode.Maximized));
            Assert.That(backend.ModeSetCount, Is.Zero);
            Assert.That(backend.VsyncMode, Is.EqualTo(DisplayServer.VSyncMode.Enabled));
        });

        // 仅当显式修改目标分辨率时才切换到居中窗口模式。
        graphics.ResolutionWidth = 1600;
        graphics.ResolutionHeight = 900;
        await applicator.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.Mode, Is.EqualTo(DisplayServer.WindowMode.Windowed));
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1600, 900)));
        });
    }

    /// <summary>验证 <see cref="LocalizationMap.NormalizeLocaleAlias" /> 与全语种别名在双映射表之间确定性解析。</summary>
    [Test]
    public void LocalizationMap_ShouldNormalizeAndResolveFullInternationalAliases()
    {
        Assert.Multiple(() =>
        {
            Assert.That(LocalizationMap.NormalizeLocaleAlias("zh-Hans"), Is.EqualTo("zh_CN"));
            Assert.That(LocalizationMap.NormalizeLocaleAlias("简体中文"), Is.EqualTo("zh_CN"));
            Assert.That(LocalizationMap.NormalizeLocaleAlias("zh-Hant"), Is.EqualTo("zh_TW"));
            Assert.That(LocalizationMap.NormalizeLocaleAlias("繁體中文"), Is.EqualTo("zh_TW"));
            Assert.That(LocalizationMap.NormalizeLocaleAlias("ja_JP"), Is.EqualTo("ja"));
            Assert.That(LocalizationMap.NormalizeLocaleAlias("日本語"), Is.EqualTo("ja"));
            Assert.That(LocalizationMap.NormalizeLocaleAlias("koreana"), Is.EqualTo("ko"));
            Assert.That(LocalizationMap.NormalizeLocaleAlias("fr_FR"), Is.EqualTo("fr"));
            Assert.That(LocalizationMap.NormalizeLocaleAlias("de-DE"), Is.EqualTo("de"));
            Assert.That(LocalizationMap.NormalizeLocaleAlias("latam"), Is.EqualTo("es"));
            Assert.That(LocalizationMap.NormalizeLocaleAlias("brazilian"), Is.EqualTo("pt"));
            Assert.That(LocalizationMap.NormalizeLocaleAlias("ru_RU.UTF-8"), Is.EqualTo("ru"));
        });

        var multiLanguageMap = CreateMultiLanguageMap();

        Assert.Multiple(() =>
        {
            Assert.That(multiLanguageMap.ResolveGodotLocale("zh-Hant-TW"), Is.EqualTo("zh_TW"));
            Assert.That(multiLanguageMap.ResolveFrameworkLanguage("zh-Hant-TW"), Is.EqualTo("zht"));
            Assert.That(multiLanguageMap.ResolveGodotLocale("japanese"), Is.EqualTo("ja"));
            Assert.That(multiLanguageMap.ResolveFrameworkLanguage("japanese"), Is.EqualTo("jpn"));
            Assert.That(multiLanguageMap.ResolveGodotLocale("ko-KR"), Is.EqualTo("ko"));
            Assert.That(multiLanguageMap.ResolveFrameworkLanguage("ko-KR"), Is.EqualTo("kor"));
            Assert.That(multiLanguageMap.ResolveGodotLocale("fr_CA"), Is.EqualTo("fr"));
            Assert.That(multiLanguageMap.ResolveFrameworkLanguage("fr_CA"), Is.EqualTo("fra"));
            Assert.That(multiLanguageMap.ResolveGodotLocale("de-AT"), Is.EqualTo("de"));
            Assert.That(multiLanguageMap.ResolveFrameworkLanguage("de-AT"), Is.EqualTo("deu"));
            Assert.That(multiLanguageMap.ResolveGodotLocale("es-MX"), Is.EqualTo("es"));
            Assert.That(multiLanguageMap.ResolveFrameworkLanguage("es-MX"), Is.EqualTo("spa"));
            Assert.That(multiLanguageMap.ResolveGodotLocale("pt_BR"), Is.EqualTo("pt"));
            Assert.That(multiLanguageMap.ResolveFrameworkLanguage("pt_BR"), Is.EqualTo("por"));
            Assert.That(multiLanguageMap.ResolveGodotLocale("russian"), Is.EqualTo("ru"));
            Assert.That(multiLanguageMap.ResolveFrameworkLanguage("russian"), Is.EqualTo("rus"));
        });
    }

    private static LocalizationMap CreateMultiLanguageMap() => new(
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["简体中文"] = "zh_CN",
            ["繁體中文"] = "zh_TW",
            ["English"] = "en",
            ["日本語"] = "ja",
            ["한국어"] = "ko",
            ["Français"] = "fr",
            ["Deutsch"] = "de",
            ["Español"] = "es",
            ["Português"] = "pt",
            ["Русский"] = "ru",
        },
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["简体中文"] = "zhs",
            ["繁體中文"] = "zht",
            ["English"] = "eng",
            ["日本語"] = "jpn",
            ["한국어"] = "kor",
            ["Français"] = "fra",
            ["Deutsch"] = "deu",
            ["Español"] = "spa",
            ["Português"] = "por",
            ["Русский"] = "rus",
        });

    /// <summary>验证 <see cref="GodotLocalizationSettings" /> 3 参数可空构造保持无歧义，且 <see cref="GodotLocalizationSettings.CreateWithOptions" /> 按配置默认语言回退与重置。</summary>
    /// <returns>异步测试任务。</returns>
    [Test]
    public async Task GodotLocalizationSettings_WithOptions_ShouldUseConfiguredDefaultOnFallbackAndReset()
    {
        var data = new LocalizationSettings { Language = "unknown_lang" };
        var model = new Mock<ISettingsModel>(MockBehavior.Strict);
        model.Setup(static m => m.GetData<LocalizationSettings>()).Returns(data);

        // 回归守卫：既有 3 参数调用 new GodotLocalizationSettings(model, map, null) 必须保持编译无歧义。
        var legacyNullServiceApplicator = new GodotLocalizationSettings(model.Object, new LocalizationMap(), localizationService: null);
        Assert.That(legacyNullServiceApplicator.Options, Is.Null);

        var service = new Mock<ITableLocalizationService>(MockBehavior.Strict);
        service.Setup(static s => s.SetLocale("zhs")).Returns(value: true);

        string? appliedLocale = null;
        var options = new LocalizationSettingsOptions { DefaultLanguage = "zh_CN" };
        var applicator = GodotLocalizationSettings.CreateWithOptions(
            model.Object,
            new LocalizationMap(),
            options,
            service.Object,
            locale => appliedLocale = locale);

        await applicator.ApplyAsync().ConfigureAwait(false);
        applicator.Reset();

        Assert.Multiple(() =>
        {
            Assert.That(appliedLocale, Is.EqualTo("zh_CN"));
            Assert.That(data.Language, Is.EqualTo("zh_CN"));
        });
        service.Verify(static s => s.SetLocale("zhs"), Times.Once);
    }

    /// <summary>验证改键行控制器的 <see cref="RebindRowController.ResetCommitted" /> 事件、以及设置行选项与位置构造向后兼容性。</summary>
    [Test]
    public void SettingsUiOptions_And_RebindResetEvent_ShouldBeBackwardCompatible()
    {
        var keyW = GodotInputBindingStore.LogicalKey(Key.W);
        var keyF = GodotInputBindingStore.LogicalKey(Key.F);
        var baseline = new InputBindingSnapshot([new InputActionBinding("move_up", [keyW])]);
        var draft = new InputBindingDraft(baseline, baseline);
        var rowController = new RebindRowController("move_up", draft);

        RebindResetEventArgs? resetEvent = null;
        rowController.ResetCommitted += (_, args) => resetEvent = args;
        rowController.BeginListening();
        _ = rowController.HandleCapturedBinding(keyF);
        rowController.ResetToDefault();

        // 位置参数构造 SettingsSliderRowSpec 必须完全保持向后兼容，同时支持 Subtitle init 属性。
        var positionalSpec = new SettingsSliderRowSpec("Master", 0.0, 1.0, 0.05, 0.8, static _ => { });
        var hintSpec = new SettingsSliderRowSpec("Master", 0.0, 1.0, 0.05, 0.8, static _ => { })
        {
            Subtitle = "Controls overall output volume",
        };
        var rowOptions = new SettingsRowFactoryOptions();
        var rebindOptions = new GodotRebindRowOptions
        {
            ThemeTypeVariation = "RebindCard",
            BindingButtonThemeTypeVariation = "KeycapButton",
            ResetButtonThemeTypeVariation = "GhostButton",
            BindingButtonMinSize = new Vector2(180f, 36f),
            ResetButtonMinSize = new Vector2(88f, 36f),
            ActionLabelName = "ActionTitle",
            BindingButtonName = "KeyButton",
            ResetButtonName = "ResetButton",
        };

        Assert.Multiple(() =>
        {
            Assert.That(resetEvent, Is.Not.Null);
            Assert.That(resetEvent!.ActionName, Is.EqualTo("move_up"));
            Assert.That(resetEvent.RestoredBinding?.Code, Is.EqualTo(keyW.Code));
            Assert.That(positionalSpec.Subtitle, Is.Null);
            Assert.That(hintSpec.Subtitle, Is.EqualTo("Controls overall output volume"));
            Assert.That(rowOptions.SliderScrollable, Is.False);
            Assert.That(rebindOptions.ThemeTypeVariation, Is.EqualTo("RebindCard"));
            Assert.That(rebindOptions.BindingButtonMinSize, Is.EqualTo(new Vector2(180f, 36f)));
            Assert.That(rebindOptions.ActionLabelName, Is.EqualTo("ActionTitle"));
        });
    }

    private sealed class MaximizedTrackingDisplayBackend : IGodotDisplayBackend
    {
        /// <summary>获取或设置当前模拟窗口模式。</summary>
        public DisplayServer.WindowMode Mode { get; set; } = DisplayServer.WindowMode.Windowed;

        /// <summary>获取或设置当前模拟窗口像素尺寸。</summary>
        public Vector2I Size { get; set; } = new(1280, 720);

        /// <summary>获取或设置当前模拟窗口屏幕坐标。</summary>
        public Vector2I Position { get; set; } = new(100, 100);

        /// <summary>获取或设置模拟窗口无边框状态。</summary>
        public bool Borderless
        {
            get; set;
        }

        /// <summary>获取或设置模拟垂直同步模式。</summary>
        public DisplayServer.VSyncMode VsyncMode { get; set; } = DisplayServer.VSyncMode.Enabled;

        /// <summary>获取或设置模拟最大帧率。</summary>
        public int MaxFps
        {
            get; set;
        }

        /// <summary>获取或设置累计调用 <see cref="SetWindowMode" /> 的次数。</summary>
        public int ModeSetCount
        {
            get; set;
        }

        /// <inheritdoc />
        public bool IsHeadless() => false;

        /// <inheritdoc />
        public bool IsEmbeddedWindow() => false;

        /// <inheritdoc />
        public DisplayServer.WindowMode GetWindowMode() => Mode;

        /// <inheritdoc />
        public Vector2I GetWindowSize() => Size;

        /// <inheritdoc />
        public Vector2I GetWindowPosition() => Position;

        /// <inheritdoc />
        public int GetScreenCount() => 1;

        /// <inheritdoc />
        public int GetCurrentScreen() => 0;

        /// <inheritdoc />
        public int GetPrimaryScreen() => 0;

        /// <inheritdoc />
        public Rect2I GetScreenUsableRect(int screen) => new(0, 0, 1920, 1080);

        /// <inheritdoc />
        public bool GetWindowBorderless() => Borderless;

        /// <inheritdoc />
        public void SetWindowBorderless(bool borderless) => Borderless = borderless;

        /// <inheritdoc />
        public void SetWindowMode(DisplayServer.WindowMode mode)
        {
            Mode = mode;
            ModeSetCount++;
        }

        /// <inheritdoc />
        public void SetWindowSize(Vector2I size) => Size = size;

        /// <inheritdoc />
        public void SetWindowPosition(Vector2I position) => Position = position;

        /// <inheritdoc />
        public void SetVsyncMode(DisplayServer.VSyncMode mode) => VsyncMode = mode;

        /// <inheritdoc />
        public void SetMaxFps(int maxFps) => MaxFps = maxFps;

        /// <inheritdoc />
        public Vector2I GetScaleTargetSize() => Size;

        /// <inheritdoc />
        public float GetContentScaleFactor() => 1f;

        /// <inheritdoc />
        public void SetContentScaleFactor(float factor)
        {
        }
    }
}
