// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;
using Moq;

namespace GFramework.Godot.Tests.Setting;

/// <summary>
///     验证 <see cref="GodotAudioSettings" />、<see cref="GodotGraphicsSettings" /> 与 <see cref="AudioBusMap" /> 的托管配置逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotSettingsAdapterTests
{
    /// <summary>
    ///     验证音频设置适配器正确暴露数据、类型，并能重置底层音频设置。
    /// </summary>
    [Test]
    public void GodotAudioSettings_ShouldExposeDataAndResetModelData()
    {
        var audioData = new AudioSettings
        {
            MasterVolume = 0.25f,
            BgmVolume = 0.35f,
            SfxVolume = 0.45f,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<AudioSettings>()).Returns(audioData);

        var busMap = new AudioBusMap
        {
            Master = "CustomMaster",
            Bgm = "CustomBgm",
            Sfx = "CustomSfx",
        };
        var adapter = new GodotAudioSettings(model.Object, busMap);

        Assert.Multiple(() =>
        {
            Assert.That(adapter.Data, Is.SameAs(audioData));
            Assert.That(adapter.DataType, Is.EqualTo(typeof(AudioSettings)));
        });

        adapter.Reset();
        busMap.Reset();

        Assert.Multiple(() =>
        {
            Assert.That(audioData.MasterVolume, Is.EqualTo(1.0f));
            Assert.That(audioData.BgmVolume, Is.EqualTo(0.8f));
            Assert.That(audioData.SfxVolume, Is.EqualTo(0.8f));
            Assert.That(busMap.Master, Is.EqualTo("Master"));
            Assert.That(busMap.Bgm, Is.EqualTo("BGM"));
            Assert.That(busMap.Sfx, Is.EqualTo("SFX"));
        });
    }

    /// <summary>
    ///     验证图形设置适配器正确暴露数据、类型，并能重置底层图形设置。
    /// </summary>
    [Test]
    public void GodotGraphicsSettings_ShouldExposeDataAndResetModelData()
    {
        var graphicsData = new GraphicsSettings
        {
            Fullscreen = true,
            ResolutionWidth = 1280,
            ResolutionHeight = 720,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<GraphicsSettings>()).Returns(graphicsData);

        var adapter = new GodotGraphicsSettings(model.Object);

        Assert.Multiple(() =>
        {
            Assert.That(adapter.Data, Is.SameAs(graphicsData));
            Assert.That(adapter.DataType, Is.EqualTo(typeof(GraphicsSettings)));
        });

        adapter.Reset();

        Assert.Multiple(() =>
        {
            Assert.That(graphicsData.Fullscreen, Is.False);
            Assert.That(graphicsData.ResolutionWidth, Is.EqualTo(1920));
            Assert.That(graphicsData.ResolutionHeight, Is.EqualTo(1080));
        });
    }
}
