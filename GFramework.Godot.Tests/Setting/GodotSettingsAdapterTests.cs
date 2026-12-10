// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;
using Godot;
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

    /// <summary>
    ///     验证在 headless 或嵌入式编辑器窗口环境下，应用图形设置不会改动原生窗口状态。
    /// </summary>
    /// <param name="isHeadless">是否模拟 headless 环境。</param>
    /// <param name="isEmbedded">是否模拟嵌入式窗口环境。</param>
    /// <returns>表示异步断言完成的任务。</returns>
    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task GodotGraphicsSettings_ApplyAsync_ShouldNoOpInHeadlessOrEmbeddedHost(
        bool isHeadless,
        bool isEmbedded)
    {
        var graphicsData = new GraphicsSettings
        {
            Fullscreen = true,
            ResolutionWidth = 1280,
            ResolutionHeight = 720,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<GraphicsSettings>()).Returns(graphicsData);
        var backend = new FakeDisplayBackend
        {
            Headless = isHeadless,
            Embedded = isEmbedded,
        };
        var adapter = new GodotGraphicsSettings(model.Object, backend);

        await adapter.ApplyAsync();

        Assert.That(backend.MutationCount, Is.EqualTo(0));
    }

    /// <summary>
    ///     验证进入全屏时记录窗口几何，退出全屏且目标分辨率未变更时恢复原窗口位置与尺寸（即使玩家手动拖拽缩放过窗口）。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_ApplyAsync_ShouldSaveAndRestoreWindowedGeometryAcrossFullscreenToggle()
    {
        var graphicsData = new GraphicsSettings
        {
            Fullscreen = true,
            ResolutionWidth = 1920,
            ResolutionHeight = 1080,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<GraphicsSettings>()).Returns(graphicsData);
        var backend = new FakeDisplayBackend
        {
            Mode = DisplayServer.WindowMode.Windowed,
            Size = new Vector2I(1280, 720),
            Position = new Vector2I(120, 80),
            PrimaryScreenSize = new Vector2I(1920, 1080),
        };
        var adapter = new GodotGraphicsSettings(model.Object, backend);

        await adapter.ApplyAsync();
        Assert.Multiple(() =>
        {
            Assert.That(backend.Mode, Is.EqualTo(DisplayServer.WindowMode.Fullscreen));
            Assert.That(backend.Borderless, Is.False);
        });

        graphicsData.Fullscreen = false;
        await adapter.ApplyAsync();

        Assert.Multiple(() =>
        {
            Assert.That(backend.Mode, Is.EqualTo(DisplayServer.WindowMode.Windowed));
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1280, 720)));
            Assert.That(backend.Position, Is.EqualTo(new Vector2I(120, 80)));
        });
    }

    /// <summary>
    ///     验证退出全屏时若显式修改了目标分辨率设置，则应用新的目标尺寸并在主屏居中定位。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_ApplyAsync_WhenLeavingFullscreenWithChangedResolution_CentersNewSize()
    {
        var graphicsData = new GraphicsSettings
        {
            Fullscreen = true,
            ResolutionWidth = 1920,
            ResolutionHeight = 1080,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<GraphicsSettings>()).Returns(graphicsData);
        var backend = new FakeDisplayBackend
        {
            Mode = DisplayServer.WindowMode.Windowed,
            Size = new Vector2I(1280, 720),
            Position = new Vector2I(120, 80),
            PrimaryScreenSize = new Vector2I(1920, 1080),
        };
        var adapter = new GodotGraphicsSettings(model.Object, backend);

        await adapter.ApplyAsync();

        graphicsData.Fullscreen = false;
        graphicsData.ResolutionWidth = 1600;
        graphicsData.ResolutionHeight = 900;
        await adapter.ApplyAsync();

        Assert.Multiple(() =>
        {
            Assert.That(backend.Mode, Is.EqualTo(DisplayServer.WindowMode.Windowed));
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1600, 900)));
            Assert.That(backend.Position, Is.EqualTo(new Vector2I(160, 90)));
        });
    }

    /// <summary>
    ///     验证窗口模式下显式修改分辨率时，应用新尺寸并在主屏居中定位。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_ApplyAsync_WhenResolutionChangedInWindowedMode_CentersNewSize()
    {
        var graphicsData = new GraphicsSettings
        {
            Fullscreen = false,
            ResolutionWidth = 1600,
            ResolutionHeight = 900,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<GraphicsSettings>()).Returns(graphicsData);
        var backend = new FakeDisplayBackend
        {
            Mode = DisplayServer.WindowMode.Windowed,
            Size = new Vector2I(1280, 720),
            Position = new Vector2I(50, 50),
            PrimaryScreenSize = new Vector2I(1920, 1080),
        };
        var adapter = new GodotGraphicsSettings(model.Object, backend);

        await adapter.ApplyAsync();

        Assert.Multiple(() =>
        {
            Assert.That(backend.Mode, Is.EqualTo(DisplayServer.WindowMode.Windowed));
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1600, 900)));
            Assert.That(backend.Position, Is.EqualTo(new Vector2I(160, 90)));
        });
    }

    /// <summary>
    ///     验证退出全屏恢复一次窗口几何后，已消费的快照立即失效，不会在外部绕过应用器切全屏后再次覆盖窗口位置。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_ApplyAsync_ShouldInvalidateSavedWindowGeometryAfterRestore()
    {
        var graphicsData = new GraphicsSettings
        {
            Fullscreen = true,
            ResolutionWidth = 1920,
            ResolutionHeight = 1080,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<GraphicsSettings>()).Returns(graphicsData);
        var backend = new FakeDisplayBackend
        {
            Mode = DisplayServer.WindowMode.Windowed,
            Size = new Vector2I(1280, 720),
            Position = new Vector2I(120, 80),
            PrimaryScreenSize = new Vector2I(1920, 1080),
        };
        var adapter = new GodotGraphicsSettings(model.Object, backend);

        await adapter.ApplyAsync();
        graphicsData.Fullscreen = false;
        await adapter.ApplyAsync();

        // 模拟玩家调整窗口后，宿主外部代码直接将窗口切回全屏（绕过本应用器）。
        backend.Size = new Vector2I(1000, 600);
        backend.Position = new Vector2I(300, 200);
        backend.Mode = DisplayServer.WindowMode.Fullscreen;

        await adapter.ApplyAsync();

        Assert.Multiple(() =>
        {
            Assert.That(backend.Mode, Is.EqualTo(DisplayServer.WindowMode.Windowed));
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1920, 1080)));
            Assert.That(backend.Position, Is.EqualTo(new Vector2I(0, 0)));
        });
    }

    /// <summary>
    ///     用于验证 <see cref="GodotGraphicsSettings" /> 的纯托管假显示后端。
    /// </summary>
    private sealed class FakeDisplayBackend : IGodotDisplayBackend
    {
        /// <summary>获取或设置是否模拟无头（headless）显示服务器。</summary>
        public bool Headless
        {
            get; set;
        }

        /// <summary>获取或设置是否模拟嵌入式编辑器或宿主窗口。</summary>
        public bool Embedded
        {
            get; set;
        }

        /// <summary>获取或设置当前无边框窗口标志。</summary>
        public bool Borderless
        {
            get; set;
        }

        /// <summary>获取或设置当前模拟窗口模式。</summary>
        public DisplayServer.WindowMode Mode { get; set; } = DisplayServer.WindowMode.Windowed;

        /// <summary>获取或设置当前模拟窗口像素尺寸。</summary>
        public Vector2I Size { get; set; } = new(1920, 1080);

        /// <summary>获取或设置当前模拟窗口屏幕坐标。</summary>
        public Vector2I Position
        {
            get; set;
        }

        /// <summary>获取或设置主显示器的模拟像素尺寸。</summary>
        public Vector2I PrimaryScreenSize { get; set; } = new(1920, 1080);

        /// <summary>获取窗口变更操作被调用的总次数。</summary>
        public int MutationCount
        {
            get; private set;
        }

        /// <inheritdoc />
        public bool IsHeadless() => Headless;

        /// <inheritdoc />
        public bool IsEmbeddedWindow() => Embedded;

        /// <inheritdoc />
        public DisplayServer.WindowMode GetWindowMode() => Mode;

        /// <inheritdoc />
        public Vector2I GetWindowSize() => Size;

        /// <inheritdoc />
        public Vector2I GetWindowPosition() => Position;

        /// <inheritdoc />
        public void SetWindowBorderless(bool borderless)
        {
            MutationCount++;
            Borderless = borderless;
        }

        /// <inheritdoc />
        public void SetWindowMode(DisplayServer.WindowMode mode)
        {
            MutationCount++;
            Mode = mode;
        }

        /// <inheritdoc />
        public void SetWindowSize(Vector2I size)
        {
            MutationCount++;
            Size = size;
        }

        /// <inheritdoc />
        public void SetWindowPosition(Vector2I position)
        {
            MutationCount++;
            Position = position;
        }

        /// <inheritdoc />
        public Vector2I GetPrimaryScreenSize() => PrimaryScreenSize;
    }
}
