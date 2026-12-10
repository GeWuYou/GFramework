// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Data;

namespace GFramework.Game.Tests.Data;

/// <summary>
///     验证 <see cref="DefaultSettingsLocationProvider" /> 的命名约定派生、显式覆盖与缓存一致性。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class DefaultSettingsLocationProviderTests
{
    /// <summary>
    ///     验证内置设置类型与自定义类型遵循去后缀 + snake_case 约定。
    /// </summary>
    [Test]
    public void GetLocation_Should_DeriveConventionalKeys()
    {
        var provider = new DefaultSettingsLocationProvider();

        Assert.Multiple(() =>
        {
            Assert.That(provider.GetLocation(typeof(AudioSettings)).Key, Is.EqualTo("audio"));
            Assert.That(provider.GetLocation(typeof(GraphicsSettings)).Key, Is.EqualTo("graphics"));
            Assert.That(provider.GetLocation(typeof(LocalizationSettings)).Key, Is.EqualTo("localization"));
            Assert.That(provider.GetLocation(typeof(InputBindingsSettings)).Key, Is.EqualTo("input_bindings"));
            Assert.That(provider.GetLocation(typeof(GameplayAccessibilitySettings)).Key, Is.EqualTo("gameplay_accessibility"));
            Assert.That(provider.GetLocation(typeof(Settings)).Key, Is.EqualTo("settings"));
            Assert.That(provider.GetLocation(typeof(CustomProfileData)).Key, Is.EqualTo("custom_profile_data"));
        });
    }

    /// <summary>
    ///     验证构造覆盖字典、链式 <see cref="DefaultSettingsLocationProvider.Register{T}(string)" /> 与存储元数据生效并复用缓存。
    /// </summary>
    [Test]
    public void Overrides_And_Register_Should_UpdateCachedLocation()
    {
        var provider = new DefaultSettingsLocationProvider(
            new Dictionary<Type, string> { [typeof(AudioSettings)] = "sound_mix" },
            StorageKinds.Memory,
            "player");

        var first = provider.GetLocation(typeof(AudioSettings));
        var second = provider.GetLocation(typeof(AudioSettings));

        provider.Register<AudioSettings>("audio_v2");
        var updated = provider.GetLocation(typeof(AudioSettings));

        Assert.Multiple(() =>
        {
            Assert.That(first.Key, Is.EqualTo("sound_mix"));
            Assert.That(first.Kinds, Is.EqualTo(StorageKinds.Memory));
            Assert.That(first.Namespace, Is.EqualTo("player"));
            Assert.That(second, Is.SameAs(first));
            Assert.That(updated.Key, Is.EqualTo("audio_v2"));
            Assert.Throws<ArgumentNullException>(() => provider.GetLocation(null!));
            Assert.Throws<ArgumentException>(() => provider.Register<AudioSettings>("   "));
        });
    }

    private static class GameplayAccessibilitySettings;

    private static class Settings;

    private static class CustomProfileData;
}
