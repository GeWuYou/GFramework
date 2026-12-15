// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.IO;
using GFramework.Core.Abstractions.Localization;
using GFramework.Core.Localization;

namespace GFramework.Core.Tests.Localization;

[TestFixture]
[Category("Integration")]
public class LocalizationIntegrationTests
{
    [SetUp]
    public void Setup()
    {
        _testDataPath = Path.Combine(Path.GetTempPath(), $"gframework_localization_{Guid.NewGuid():N}");
        CreateTestLocalizationFiles(_testDataPath);

        var config = new LocalizationConfig
        {
            DefaultLanguage = "eng",
            FallbackLanguage = "eng",
            LocalizationPath = _testDataPath,
            EnableHotReload = false,
            ValidateOnLoad = false,
        };

        _manager = new LocalizationManager(config);
        _manager.Initialize();
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_testDataPath))
        {
            Directory.Delete(_testDataPath, recursive: true);
        }
    }

    private LocalizationManager? _manager;
    private string _testDataPath = null!;

    private static void CreateTestLocalizationFiles(string rootPath)
    {
        var engPath = Path.Combine(rootPath, "eng");
        var zhsPath = Path.Combine(rootPath, "zhs");
        Directory.CreateDirectory(engPath);
        Directory.CreateDirectory(zhsPath);

        File.WriteAllText(Path.Combine(engPath, "common.json"), """
                                                                {
                                                                  "game.title": "My Game",
                                                                  "ui.message.welcome": "Welcome, {playerName}!",
                                                                  "ui.banner": "Wave {0}: {1}",
                                                                  "unit.one": "{0} unit",
                                                                  "unit.many": "{0} units",
                                                                  "status.health": "Health: {current}/{max}",
                                                                  "status.gold": "Gold: {gold:compact}",
                                                                  "status.damage": "Damage: {damage:compact:maxDecimals=2}",
                                                                  "status.unknownCompact": "Gold: {gold:compact:maxDecimalss=2}",
                                                                  "status.invalidCompact": "Gold: {gold:compact:maxDecimals=abc}"
                                                                }
                                                                """);

        File.WriteAllText(Path.Combine(zhsPath, "common.json"), """
                                                                {
                                                                  "game.title": "我的游戏",
                                                                  "ui.message.welcome": "欢迎, {playerName}!",
                                                                  "ui.banner": "波次 {0}：{1}",
                                                                  "unit.one": "{0} 个单位",
                                                                  "unit.many": "{0} 个单位",
                                                                  "status.health": "生命值: {current}/{max}",
                                                                  "status.gold": "金币: {gold:compact}",
                                                                  "status.damage": "伤害: {damage:compact:maxDecimals=2}",
                                                                  "status.unknownCompact": "金币: {gold:compact:maxDecimalss=2}",
                                                                  "status.invalidCompact": "金币: {gold:compact:maxDecimals=abc}"
                                                                }
                                                                """);
    }

    [Test]
    public void GetText_ShouldReturnEnglishText()
    {
        // Act
        var title = _manager!.GetText("common", "game.title");

        // Assert
        Assert.That(title, Is.EqualTo("My Game"));
    }

    [Test]
    public void GetString_WithVariable_ShouldFormatCorrectly()
    {
        // Act
        var message = _manager!.GetString("common", "ui.message.welcome")
            .WithVariable("playerName", "Alice")
            .Format();

        // Assert
        Assert.That(message, Is.EqualTo("Welcome, Alice!"));
    }

    [Test]
    public void SetLocale_ShouldSwitchToChineseText()
    {
        // Act
        var changed = _manager!.SetLocale("zhs");
        var title = _manager.GetText("common", "game.title");

        // Assert
        Assert.That(changed, Is.True);
        Assert.That(title, Is.EqualTo("我的游戏"));
    }

    [Test]
    public void UnifiedService_ShouldResolveFlatKeysLocalizedMessagesAndPlurals()
    {
        var manager = _manager!;
        var message = LocalizedMessage.Of(
            "common.ui.banner",
            LocalizedMessageArg.FromInteger(4),
            LocalizedMessageArg.FromMessage(LocalizedMessage.From("common.game.title")));

        Assert.Multiple(() =>
        {
            Assert.That(manager, Is.InstanceOf<ILocalizationService>());
            Assert.That(manager.Get("common.game.title"), Is.EqualTo("My Game"));
            Assert.That(manager.Get(message), Is.EqualTo("Wave 4: My Game"));
            Assert.That(manager.GetPlural("common.unit.one", "common.unit.many", 1, 1), Is.EqualTo("1 unit"));
            Assert.That(manager.GetPlural("common.unit.one", "common.unit.many", 3, 3), Is.EqualTo("3 units"));
            Assert.That(manager.TryGet("common.game.title", out var text), Is.True);
            Assert.That(text, Is.EqualTo("My Game"));
            Assert.That(manager.TryGet("common.missing", out _), Is.False);
        });
    }

    [Test]
    public void GetString_WithMultipleVariables_ShouldFormatCorrectly()
    {
        // Act
        var health = _manager!.GetString("common", "status.health")
            .WithVariable("current", 80)
            .WithVariable("max", 100)
            .Format();

        // Assert
        Assert.That(health, Is.EqualTo("Health: 80/100"));
    }

    [Test]
    public void GetString_WithCompactFormatter_ShouldFormatCorrectly()
    {
        var gold = _manager!.GetString("common", "status.gold")
            .WithVariable("gold", 1_250)
            .Format();

        Assert.That(gold, Is.EqualTo("Gold: 1.3K"));
    }

    [Test]
    public void GetString_WithCompactFormatterArgs_ShouldApplyOptions()
    {
        var damage = _manager!.GetString("common", "status.damage")
            .WithVariable("damage", 1_234)
            .Format();

        Assert.That(damage, Is.EqualTo("Damage: 1.23K"));
    }

    [Test]
    public void GetString_WithUnknownCompactFormatterArgs_ShouldIgnoreUnknownOptions()
    {
        var gold = _manager!.GetString("common", "status.unknownCompact")
            .WithVariable("gold", 1_250)
            .Format();

        Assert.That(gold, Is.EqualTo("Gold: 1.3K"));
    }

    [Test]
    public void GetString_WithInvalidCompactFormatterArgs_ShouldFallbackToDefaultFormatting()
    {
        var gold = _manager!.GetString("common", "status.invalidCompact")
            .WithVariable("gold", 1_250)
            .Format();

        Assert.That(gold, Is.EqualTo("Gold: 1250"));
    }

    [Test]
    public void LocaleChange_ShouldTriggerEvent()
    {
        // Arrange
        LocaleChangedEventArgs? captured = null;
        _manager!.LocaleChanged += (_, args) => captured = args;

        // Act
        var changed = _manager.SetLocale("zhs");

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(changed, Is.True);
            Assert.That(captured, Is.Not.Null);
            Assert.That(captured!.PreviousLocale, Is.EqualTo("eng"));
            Assert.That(captured.CurrentLocale, Is.EqualTo("zhs"));
        });
    }

    [Test]
    public void AvailableLocales_ShouldContainBothLanguages()
    {
        // Act
        var languages = _manager!.AvailableLocales;

        // Assert
        Assert.That(languages, Contains.Item("eng"));
        Assert.That(languages, Contains.Item("zhs"));
    }

    [TestCase("../escape")]
    [TestCase("..\\escape")]
    [TestCase("a/b")]
    [TestCase("/etc")]
    public void SetLocale_WithPathTraversalCode_ShouldThrowArgumentException(string invalidCode)
    {
        Assert.Throws<ArgumentException>(() => _manager!.SetLocale(invalidCode));
    }

    [Test]
    public void SetLocale_WhenTargetLanguageLacksTableFile_ShouldFallbackToFallbackLanguageTable()
    {
        var engExtraPath = Path.Combine(_testDataPath, "eng", "extra.json");
        File.WriteAllText(engExtraPath, """
                                        {
                                          "menu.credits": "Credits"
                                        }
                                        """);

        var config = new LocalizationConfig
        {
            DefaultLanguage = "eng",
            FallbackLanguage = "eng",
            LocalizationPath = _testDataPath,
            EnableHotReload = false,
            ValidateOnLoad = false,
        };
        var manager = new LocalizationManager(config);
        manager.Initialize();

        manager.SetLocale("zhs");

        Assert.Multiple(() =>
        {
            Assert.That(manager.GetText("common", "game.title"), Is.EqualTo("我的游戏"));
            Assert.That(manager.GetText("extra", "menu.credits"), Is.EqualTo("Credits"));
        });
    }
}
