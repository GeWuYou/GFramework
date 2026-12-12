// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using System.Text.Json;
using GFramework.Game.Abstractions.Setting.Data;

namespace GFramework.Game.Tests.Setting;

/// <summary>
///     验证 <see cref="GraphicsSettings" /> 与 <see cref="WindowDisplayMode" /> 的状态同步、默认值、复制与 JSON 兼容行为。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GraphicsSettingsTests
{
    /// <summary>
    ///     验证 <see cref="GraphicsSettings.WindowMode" /> 与 <see cref="GraphicsSettings.Fullscreen" /> 的双向同步及非法值回退。
    /// </summary>
    [Test]
    public void WindowModeAndFullscreen_ShouldStaySynchronizedAndNormalizeInvalidEnumValues()
    {
        var settings = new GraphicsSettings();

        Assert.Multiple(() =>
        {
            Assert.That(settings.WindowMode, Is.EqualTo(WindowDisplayMode.Windowed));
            Assert.That(settings.Fullscreen, Is.False);
            Assert.That(settings.VSync, Is.Null);
            Assert.That(settings.MaxFps, Is.Null);
        });

        settings.Fullscreen = true;
        Assert.Multiple(() =>
        {
            Assert.That(settings.WindowMode, Is.EqualTo(WindowDisplayMode.BorderlessFullscreen));
            Assert.That(settings.Fullscreen, Is.True);
        });

        settings.WindowMode = WindowDisplayMode.ExclusiveFullscreen;
        settings.Fullscreen = true;
        Assert.Multiple(() =>
        {
            Assert.That(settings.WindowMode, Is.EqualTo(WindowDisplayMode.ExclusiveFullscreen));
            Assert.That(settings.Fullscreen, Is.True);
        });

        settings.Fullscreen = false;
        Assert.Multiple(() =>
        {
            Assert.That(settings.WindowMode, Is.EqualTo(WindowDisplayMode.Windowed));
            Assert.That(settings.Fullscreen, Is.False);
        });

        settings.WindowMode = (WindowDisplayMode)999;
        Assert.That(settings.WindowMode, Is.EqualTo(WindowDisplayMode.Windowed));
    }

    /// <summary>
    ///     验证历史仅含 <c>Fullscreen</c> 的 JSON 与同时包含 <c>WindowMode</c> 和 <c>Fullscreen</c> 的任意属性顺序 JSON 都能正确反序列化。
    /// </summary>
    /// <param name="json">待反序列化的 JSON 文本。</param>
    /// <param name="expectedMode">期望的窗口模式。</param>
    /// <param name="expectedFullscreen">期望的全屏布尔状态。</param>
    [TestCase("""{"Fullscreen":true,"ResolutionWidth":1600,"ResolutionHeight":900}""", WindowDisplayMode.BorderlessFullscreen, true)]
    [TestCase("""{"WindowMode":2,"Fullscreen":true,"ResolutionWidth":1920,"ResolutionHeight":1080}""", WindowDisplayMode.ExclusiveFullscreen, true)]
    [TestCase("""{"Fullscreen":true,"WindowMode":2,"ResolutionWidth":1920,"ResolutionHeight":1080}""", WindowDisplayMode.ExclusiveFullscreen, true)]
    [TestCase("""{"WindowMode":0,"Fullscreen":false,"ResolutionWidth":1280,"ResolutionHeight":720}""", WindowDisplayMode.Windowed, false)]
    public void JsonDeserialization_ShouldPreserveWindowModeRegardlessOfPropertyOrder(
        string json,
        WindowDisplayMode expectedMode,
        bool expectedFullscreen)
    {
        var deserialized = JsonSerializer.Deserialize<GraphicsSettings>(json);

        Assert.That(deserialized, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(deserialized!.WindowMode, Is.EqualTo(expectedMode));
            Assert.That(deserialized.Fullscreen, Is.EqualTo(expectedFullscreen));
        });
    }

    /// <summary>
    ///     验证 <see cref="GraphicsSettings.LoadFrom" /> 与 <see cref="GraphicsSettings.Reset" /> 同步复制和重置全部图形属性。
    /// </summary>
    [Test]
    public void LoadFromAndReset_ShouldCopyAndRestoreAllProperties()
    {
        var source = new GraphicsSettings
        {
            WindowMode = WindowDisplayMode.ExclusiveFullscreen,
            ResolutionWidth = 2560,
            ResolutionHeight = 1440,
            VSync = false,
            MaxFps = 144,
        };
        var target = new GraphicsSettings();

        target.LoadFrom(source);
        Assert.Multiple(() =>
        {
            Assert.That(target.WindowMode, Is.EqualTo(WindowDisplayMode.ExclusiveFullscreen));
            Assert.That(target.Fullscreen, Is.True);
            Assert.That(target.ResolutionWidth, Is.EqualTo(2560));
            Assert.That(target.ResolutionHeight, Is.EqualTo(1440));
            Assert.That(target.VSync, Is.False);
            Assert.That(target.MaxFps, Is.EqualTo(144));
        });

        target.Reset();
        Assert.Multiple(() =>
        {
            Assert.That(target.WindowMode, Is.EqualTo(WindowDisplayMode.Windowed));
            Assert.That(target.Fullscreen, Is.False);
            Assert.That(target.ResolutionWidth, Is.EqualTo(1920));
            Assert.That(target.ResolutionHeight, Is.EqualTo(1080));
            Assert.That(target.VSync, Is.Null);
            Assert.That(target.MaxFps, Is.Null);
        });
    }
}
