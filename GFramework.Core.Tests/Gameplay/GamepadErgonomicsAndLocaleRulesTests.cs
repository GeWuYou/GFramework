// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Collections.Generic;
using GFramework.Gameplay.Common.Display;
using GFramework.Gameplay.Common.Input;
using GFramework.Gameplay.Common.Localization;
using NUnit.Framework;

namespace GFramework.Core.Tests.Gameplay;

/// <summary>
///     验证纯 C# 领域的 <see cref="GamepadStickMath" />、<see cref="DisplayErgonomicsRules" />、
///     <see cref="LocaleDetectionRules" />、<see cref="LocaleFontProfile" /> 与 <see cref="LocalizedDataText" /> 契约。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GamepadErgonomicsAndLocaleRulesTests
{
    /// <summary>验证控制器家族识别覆盖 Xbox、Steam Deck、PlayStation、Nintendo 与 SDL GUID 回退。</summary>
    [Test]
    public void GamepadStickMath_DetectControllerFamily_ShouldClassifyMajorFamiliesAndGuids()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GamepadStickMath.DetectControllerFamily("Xbox Series X Controller"), Is.EqualTo(ControllerGlyphFamily.Xbox));
            Assert.That(GamepadStickMath.DetectControllerFamily("Xbox Wireless Controller"), Is.EqualTo(ControllerGlyphFamily.Xbox));
            Assert.That(GamepadStickMath.DetectControllerFamily("Microsoft Xbox Wireless Controller"), Is.EqualTo(ControllerGlyphFamily.Xbox));
            Assert.That(GamepadStickMath.DetectControllerFamily("Steam Deck Virtual Gamepad"), Is.EqualTo(ControllerGlyphFamily.Xbox));
            Assert.That(GamepadStickMath.DetectControllerFamily("DualSense Wireless Controller"), Is.EqualTo(ControllerGlyphFamily.PlayStation));
            Assert.That(GamepadStickMath.DetectControllerFamily("PS4 Controller"), Is.EqualTo(ControllerGlyphFamily.PlayStation));
            Assert.That(GamepadStickMath.DetectControllerFamily("Wireless Controller"), Is.EqualTo(ControllerGlyphFamily.PlayStation));
            Assert.That(GamepadStickMath.DetectControllerFamily("Wireless Controller", "030000005e040000fd020000"), Is.EqualTo(ControllerGlyphFamily.Xbox));
            Assert.That(GamepadStickMath.DetectControllerFamily("Wireless Controller", "030000004c050000e60c0000"), Is.EqualTo(ControllerGlyphFamily.PlayStation));
            Assert.That(GamepadStickMath.DetectControllerFamily("Wireless Controller", "03000000341200005e04000000000000"), Is.EqualTo(ControllerGlyphFamily.PlayStation));
            Assert.That(GamepadStickMath.DetectControllerFamily(string.Empty, "03000000341200004c05000000000000"), Is.EqualTo(ControllerGlyphFamily.Xbox));
            Assert.That(GamepadStickMath.DetectControllerFamily("Nintendo Switch Pro Controller"), Is.EqualTo(ControllerGlyphFamily.Nintendo));
            Assert.That(GamepadStickMath.DetectControllerFamily("Nintendo Switch Wireless Controller"), Is.EqualTo(ControllerGlyphFamily.Nintendo));
            Assert.That(GamepadStickMath.DetectControllerFamily("Joy-Con (L/R)"), Is.EqualTo(ControllerGlyphFamily.Nintendo));
            Assert.That(GamepadStickMath.DetectControllerFamily(string.Empty, "030000004c050000e60c0000"), Is.EqualTo(ControllerGlyphFamily.PlayStation));
            Assert.That(GamepadStickMath.DetectControllerFamily(string.Empty, "030000007e05000009200000"), Is.EqualTo(ControllerGlyphFamily.Nintendo));
            Assert.That(GamepadStickMath.DetectControllerFamily(string.Empty, "03000000de28000005120000"), Is.EqualTo(ControllerGlyphFamily.Xbox));
            Assert.That(GamepadStickMath.DetectControllerFamily(joyName: null), Is.EqualTo(ControllerGlyphFamily.Xbox));
        });
    }

    /// <summary>验证摇杆径向死区、幂曲线整形、斜向单位圆钳制与非有限值保护。</summary>
    [Test]
    public void GamepadStickMath_ShapeAnalogVector_ShouldApplyRadialDeadzonePowerCurveAndClamp()
    {
        var insideDeadzone = GamepadStickMath.ShapeAnalogVector(0.14f, 0.14f, deadzone: 0.2f);
        var (X, Y) = GamepadStickMath.ShapeAnalogVector(0.6f, 0f, deadzone: 0.2f, responseExponent: 1.0f);
        var midCurved = GamepadStickMath.ShapeAnalogVector(0.6f, 0f, deadzone: 0.2f, responseExponent: 2.0f);
        var diagonalClamped = GamepadStickMath.ShapeAnalogVector(1f, 1f, deadzone: 0.2f, responseExponent: 1.6f);
        var nanInput = GamepadStickMath.ShapeAnalogVector(float.NaN, 0.5f);

        Assert.Multiple(() =>
        {
            Assert.That(insideDeadzone, Is.EqualTo((0f, 0f)));
            Assert.That(X, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(Y, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(midCurved.X, Is.EqualTo(0.25f).Within(1e-4f));
            var diagonalMag = System.MathF.Sqrt((diagonalClamped.X * diagonalClamped.X) + (diagonalClamped.Y * diagonalClamped.Y));
            Assert.That(diagonalMag, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(nanInput, Is.EqualTo((0f, 0f)));
        });
    }

    /// <summary>验证 45° 扇区八方向量化覆盖全部 8 个主/对角方向与死区归零。</summary>
    [Test]
    public void GamepadStickMath_QuantizeOctant_ShouldResolveAllEightSectorsAndDeadzone()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GamepadStickMath.QuantizeOctant(0.1f, 0.1f), Is.EqualTo((0, 0)));
            Assert.That(GamepadStickMath.QuantizeOctant(float.NaN, 1f), Is.EqualTo((0, 0)));
            Assert.That(GamepadStickMath.QuantizeOctant(1f, 0.1f), Is.EqualTo((1, 0)));
            Assert.That(GamepadStickMath.QuantizeOctant(0.7f, 0.7f), Is.EqualTo((1, 1)));
            Assert.That(GamepadStickMath.QuantizeOctant(0.1f, 1f), Is.EqualTo((0, 1)));
            Assert.That(GamepadStickMath.QuantizeOctant(-0.7f, 0.7f), Is.EqualTo((-1, 1)));
            Assert.That(GamepadStickMath.QuantizeOctant(-1f, 0.05f), Is.EqualTo((-1, 0)));
            Assert.That(GamepadStickMath.QuantizeOctant(-0.7f, -0.7f), Is.EqualTo((-1, -1)));
            Assert.That(GamepadStickMath.QuantizeOctant(0f, -1f), Is.EqualTo((0, -1)));
            Assert.That(GamepadStickMath.QuantizeOctant(0.7f, -0.7f), Is.EqualTo((1, -1)));
        });
    }

    /// <summary>验证模拟扳机 0.55 / 0.30 双阈值迟滞边沿状态机能稳定消除半程抖动。</summary>
    [Test]
    public void GamepadStickMath_EvaluateTriggerHysteresis_ShouldEnforcePressAndReleaseThresholds()
    {
        var belowPress = GamepadStickMath.EvaluateTriggerHysteresis(0.54f, wasPressed: false);
        var pressed = GamepadStickMath.EvaluateTriggerHysteresis(0.55f, wasPressed: false);
        var holdInBand = GamepadStickMath.EvaluateTriggerHysteresis(0.35f, wasPressed: true);
        var released = GamepadStickMath.EvaluateTriggerHysteresis(0.30f, wasPressed: true);
        var nanReleased = GamepadStickMath.EvaluateTriggerHysteresis(float.NaN, wasPressed: true);

        Assert.Multiple(() =>
        {
            Assert.That(belowPress, Is.EqualTo(new TriggerHysteresisResult(IsPressed: false, JustPressed: false, JustReleased: false)));
            Assert.That(pressed, Is.EqualTo(new TriggerHysteresisResult(IsPressed: true, JustPressed: true, JustReleased: false)));
            Assert.That(holdInBand, Is.EqualTo(new TriggerHysteresisResult(IsPressed: true, JustPressed: false, JustReleased: false)));
            Assert.That(released, Is.EqualTo(new TriggerHysteresisResult(IsPressed: false, JustPressed: false, JustReleased: true)));
            Assert.That(nanReleased, Is.EqualTo(new TriggerHysteresisResult(IsPressed: false, JustPressed: false, JustReleased: true)));
        });
    }

    /// <summary>验证显示器人机工学规则在 Steam Deck、掌机、4K 高分屏、紧凑高分笔记本与标准 1080p 桌面上的首次启动推荐。</summary>
    [Test]
    public void DisplayErgonomicsRules_ShouldRecommendTextSizeAndUiScaleAcrossFormFactors()
    {
        var steamDeck = DisplayErgonomicsRules.RecommendFirstBoot(1280, 800, dpi: 215);
        var envSteamDeck = DisplayErgonomicsRules.IsLikelySteamDeckDisplay(1920, 1080, 96, steamDeckEnvValue: "1");
        var desktop1080 = DisplayErgonomicsRules.RecommendFirstBoot(1920, 1080, dpi: 96);
        var desktop4k = DisplayErgonomicsRules.RecommendFirstBoot(3840, 2160, dpi: 168);
        var laptopHiDpi = DisplayErgonomicsRules.RecommendFirstBoot(2560, 1600, dpi: 210);
        var invalidDpi = DisplayErgonomicsRules.RecommendFirstBoot(1920, 1080, dpi: 0);

        Assert.Multiple(() =>
        {
            Assert.That(steamDeck.IsHandheldFormFactor, Is.True);
            Assert.That(steamDeck.TextSizePreset, Is.EqualTo(DisplayTextSizePreset.Large));
            Assert.That(steamDeck.TextScaleIndex, Is.EqualTo(1));
            Assert.That(steamDeck.RecommendedUiScale, Is.EqualTo(1.15f).Within(0.01f));
            Assert.That(steamDeck.DiagonalInches, Is.InRange(6.8f, 7.2f));
            Assert.That(envSteamDeck, Is.True);

            Assert.That(desktop1080.IsHandheldFormFactor, Is.False);
            Assert.That(desktop1080.TextSizePreset, Is.EqualTo(DisplayTextSizePreset.Standard));
            Assert.That(desktop1080.RecommendedUiScale, Is.EqualTo(1.0f).Within(0.01f));

            Assert.That(desktop4k.TextSizePreset, Is.EqualTo(DisplayTextSizePreset.Large));
            Assert.That(desktop4k.RecommendedUiScale, Is.GreaterThanOrEqualTo(1.25f));

            Assert.That(laptopHiDpi.TextSizePreset, Is.EqualTo(DisplayTextSizePreset.Large));
            Assert.That(laptopHiDpi.RecommendedUiScale, Is.GreaterThan(1.0f));

            Assert.That(invalidDpi.DiagonalInches, Is.EqualTo(0f));
            Assert.That(invalidDpi.TextSizePreset, Is.EqualTo(DisplayTextSizePreset.Standard));
        });
    }

    /// <summary>验证 Steam 语言优先 + OS 最长前缀语言检测、字体配置文件解析与多语言数据文本回退。</summary>
    [Test]
    public void LocaleDetectionRules_FontProfile_And_LocalizedDataText_ShouldResolveDeterministically()
    {
        string[] supported = ["en", "zh_CN", "zh_TW", "ja", "ko", "pt-BR", "pt", "fr", "ru"];

        Assert.Multiple(() =>
        {
            Assert.That(LocaleDetectionRules.DetectBestLocale("tchinese", "en_US", supported, "en"), Is.EqualTo("zh_TW"));
            Assert.That(LocaleDetectionRules.DetectBestLocale("schinese", "en_US", supported, "en"), Is.EqualTo("zh_CN"));
            Assert.That(LocaleDetectionRules.DetectBestLocale(steamLanguage: null, "pt_BR.UTF-8", supported, "en"), Is.EqualTo("pt-BR"));
            Assert.That(LocaleDetectionRules.DetectBestLocale(steamLanguage: null, "pt_PT", supported, "en"), Is.EqualTo("pt"));
            Assert.That(LocaleDetectionRules.DetectBestLocale(steamLanguage: null, "en_GB", supported, "zh_CN"), Is.EqualTo("en"));
            Assert.That(LocaleDetectionRules.DetectBestLocale("koreana", osLocale: null, supported, "en"), Is.EqualTo("ko"));
            Assert.That(LocaleDetectionRules.DetectBestLocale("swedish", "sv_SE", supported, "en"), Is.EqualTo("en"));

            Assert.That(LocaleFontProfile.ResolveForLocale("zh_CN").ScriptFamily, Is.EqualTo(LocaleScriptFamily.SimplifiedChinese));
            Assert.That(LocaleFontProfile.ResolveForLocale("zh-Hant-TW").ScriptFamily, Is.EqualTo(LocaleScriptFamily.TraditionalChinese));
            Assert.That(LocaleFontProfile.ResolveForLocale("japanese").ScriptFamily, Is.EqualTo(LocaleScriptFamily.Japanese));
            Assert.That(LocaleFontProfile.ResolveForLocale("ko_KR").ScriptFamily, Is.EqualTo(LocaleScriptFamily.Korean));
            Assert.That(LocaleFontProfile.ResolveForLocale("ru_RU").ScriptFamily, Is.EqualTo(LocaleScriptFamily.Cyrillic));
            Assert.That(LocaleFontProfile.ResolveForLocale("fr_FR").ScriptFamily, Is.EqualTo(LocaleScriptFamily.Latin));
        });

        var itemTitle = LocalizedDataText.FromDictionary(
            new Dictionary<string, string>(System.StringComparer.Ordinal)
            {
                ["zh_CN"] = "铁剑",
                ["zh_TW"] = "鐵劍",
                ["en"] = "Iron Sword",
                ["ja"] = "鉄の剣",
            },
            defaultText: "Sword");

        var defaultOnly = LocalizedDataText.FromText("Fallback Name");
        Assert.Multiple(() =>
        {
            Assert.That(itemTitle.Resolve("zh-Hans-CN"), Is.EqualTo("铁剑"));
            Assert.That(itemTitle.Resolve("tchinese"), Is.EqualTo("鐵劍"));
            Assert.That(itemTitle.Resolve("ja_JP"), Is.EqualTo("鉄の剣"));
            Assert.That(itemTitle.Resolve("de_DE", fallbackLocale: "en"), Is.EqualTo("Iron Sword"));
            Assert.That(itemTitle.Resolve("de_DE", fallbackLocale: "fr"), Is.EqualTo("Sword"));
            Assert.That(defaultOnly.Resolve("ja"), Is.EqualTo("Fallback Name"));
        });
    }

    /// <summary>验证空字符串或纯空白译文条目不会阻断二级回退语言匹配（应优先回退到 <c>"en"</c> 而非直接落到 <c>defaultText</c>）。</summary>
    [Test]
    public void LocalizedDataText_EmptyOrWhitespaceTranslation_ShouldFallbackToSecondaryLocaleBeforeDefaultText()
    {
        var text = LocalizedDataText.FromDictionary(
            new Dictionary<string, string>(System.StringComparer.Ordinal)
            {
                ["ja"] = "",
                ["fr"] = "   ",
                ["en"] = "Sword",
            },
            defaultText: "Fallback");

        Assert.Multiple(() =>
        {
            Assert.That(text.Resolve("ja", fallbackLocale: "en"), Is.EqualTo("Sword"));
            Assert.That(text.Resolve("fr_FR", fallbackLocale: "en"), Is.EqualTo("Sword"));
            Assert.That(text.Resolve("ja", fallbackLocale: "de"), Is.EqualTo("Fallback"));
            Assert.That(
                LocalizedDataText.FromDictionary(new Dictionary<string, string>(System.StringComparer.Ordinal) { ["ja"] = "  " }).IsEmpty,
                Is.True);
        });
    }
}
