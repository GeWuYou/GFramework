// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting;
using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;
using Godot;
using Microsoft.Extensions.Logging;
using Moq;

namespace GFramework.Godot.Tests.Setting;

/// <summary>
///     验证 <see cref="GodotAudioSettings" />、<see cref="GodotGraphicsSettings" /> 与 <see cref="AudioBusMap" /> 的托管配置逻辑。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class GodotSettingsAdapterTests
{
    /// <summary>自定义音乐总线分别应用偏移并取代旧单总线。</summary>
    /// <returns>完成音量读取与断言的任务。</returns>
    [Test]
    public async Task AppliesOnlyExplicitMusicTargets()
    {
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<AudioSettings>()).Returns(new AudioSettings { BgmVolume = 0.5f });
        var backend = new FakeAudioBackend(["Master", "BGM", "Music", "Ambient", "SFX"]);
        var map = new AudioBusMap { BgmTargets = [new("Music", -2f), new("Ambient", -6f)] };
        await new GodotAudioSettings(model.Object, map, backend).ApplyAsync().ConfigureAwait(false);
        Assert.That(backend.GetVolumeDb("Music"), Is.EqualTo(-8.0206).Within(0.001));
        Assert.That(backend.GetVolumeDb("Ambient"), Is.EqualTo(-12.0206).Within(0.001));
        Assert.That(backend.WasWritten("BGM"), Is.False);
    }

    /// <summary>
    ///     验证音频设置适配器正确暴露数据、类型，并能重置底层音频设置与 <see cref="AudioBusMap" /> 全部配置项。
    /// </summary>
    [Test]
    public void GodotAudioSettings_ShouldExposeDataAndResetModelData()
    {
        var audioData = new AudioSettings { MasterVolume = 0.25f, BgmVolume = 0.35f, SfxVolume = 0.45f };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<AudioSettings>()).Returns(audioData);

        var busMap = CreateMutatedBusMap();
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
            Assert.That((audioData.MasterVolume, audioData.BgmVolume, audioData.SfxVolume), Is.EqualTo((1.0f, 0.8f, 0.8f)));
            Assert.That((busMap.Master, busMap.MasterBaseDb, busMap.Bgm, busMap.BgmBaseDb), Is.EqualTo(("Master", 0f, "Music", 0f)));
            Assert.That((busMap.Sfx, busMap.SfxBaseDb, busMap.Ui, busMap.UiBaseDb), Is.EqualTo(("SFX", 0f, "UI", 0f)));
            Assert.That((busMap.Ambient, busMap.AmbientBaseDb, busMap.ManageAmbientBus, busMap.MuteBusWhenSilent), Is.EqualTo(("Ambient", 0f, true, false)));
            Assert.That((busMap.BgmTargets.Count, busMap.SfxTargets.Count, busMap.UiTargets.Count, busMap.AmbientTargets.Count), Is.EqualTo((0, 0, 0, 0)));
            Assert.That((busMap.SilentDb, busMap.SilenceLinearThreshold), Is.EqualTo((-72f, 0.0001f)));
        });
    }

    private static AudioBusMap CreateMutatedBusMap() => new()
    {
        Master = "CustomMaster",
        MasterBaseDb = -1f,
        Bgm = "CustomBgm",
        BgmBaseDb = -7f,
        Sfx = "CustomSfx",
        SfxBaseDb = -3f,
        Ui = "CustomUi",
        UiBaseDb = -2f,
        Ambient = "CustomAmbient",
        AmbientBaseDb = -5f,
        ManageAmbientBus = false,
        MuteBusWhenSilent = true,
        BgmTargets = [new AudioBusTarget("MusicA", -2f)],
        SfxTargets = [new AudioBusTarget("UI", -3f), new AudioBusTarget("Weapons", -5f)],
        UiTargets = [new AudioBusTarget("MenuUi", -1f)],
        AmbientTargets = [new AudioBusTarget("Weather", -4f)],
        SilentDb = -60f,
        SilenceLinearThreshold = 0.001f,
    };

    /// <summary>
    ///     验证 <see cref="AudioBusMap" /> 声明式 <see cref="AudioBusMap.UiTargets" /> 与 <see cref="AudioBusMap.AmbientTargets" />
    ///     路由、<see cref="AudioBusMap.ManageAmbientBus" /> 运行期可变切换以及对 <c>Master</c> 总线的防劫持保护。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotAudioSettings_Should_ApplyDeclarativeUiAndAmbientTargetsAndRespectMutableManageAmbientBus()
    {
        var audioData = new AudioSettings
        {
            MasterVolume = 1.0f,
            BgmVolume = 1.0f,
            SfxVolume = 1.0f,
            UiVolume = 0.5f,
            AmbientVolume = 0.5f,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<AudioSettings>()).Returns(audioData);

        var busMap = new AudioBusMap
        {
            UiTargets = [new AudioBusTarget("HudUi", -2f), new AudioBusTarget("DialogUi", -4f)],
            AmbientTargets = [new AudioBusTarget("Weather", -6f), new AudioBusTarget("Master", -30f)],
            ManageAmbientBus = false,
        };
        var backend = new FakeAudioBackend(["Master", "Music", "SFX", "HudUi", "DialogUi", "Weather"]);
        var adapter = new GodotAudioSettings(model.Object, busMap, backend);

        await adapter.ApplyAsync().ConfigureAwait(false);
        var halfDb = 20f * MathF.Log10(0.5f);
        Assert.Multiple(() =>
        {
            Assert.That(backend.GetVolumeDb("HudUi"), Is.EqualTo(-2f + halfDb).Within(0.01f));
            Assert.That(backend.GetVolumeDb("DialogUi"), Is.EqualTo(-4f + halfDb).Within(0.01f));
            Assert.That(backend.WasWritten("Weather"), Is.False);
            Assert.That(backend.GetVolumeDb("Master"), Is.EqualTo(0f).Within(0.01f));
        });

        // 运行期开启 ManageAmbientBus 后，Weather 被更新而 Master 仍受防劫持保护。
        busMap.ManageAmbientBus = true;
        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.GetVolumeDb("Weather"), Is.EqualTo(-6f + halfDb).Within(0.01f));
            Assert.That(backend.GetVolumeDb("Master"), Is.EqualTo(0f).Within(0.01f));
        });
    }

    /// <summary>验证 <see cref="AudioBusMap.UiTargets" /> 包含主总线时被防劫持跳过，既不覆写 Master 音量也不撤销 Master 静音。</summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotAudioSettings_UiTargets_Should_NeverHijackMasterVolumeOrMute()
    {
        var audioData = new AudioSettings
        {
            MasterVolume = 1.0f,
            MasterMuted = true,
            UiVolume = 0.5f,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<AudioSettings>()).Returns(audioData);

        var busMap = new AudioBusMap
        {
            UiTargets = [new AudioBusTarget("HudUi", -2f), new AudioBusTarget("Master", -30f)],
        };
        var backend = new FakeAudioBackend(["Master", "Music", "SFX", "HudUi"]);
        var adapter = new GodotAudioSettings(model.Object, busMap, backend);

        await adapter.ApplyAsync().ConfigureAwait(false);
        var halfDb = 20f * MathF.Log10(0.5f);
        Assert.Multiple(() =>
        {
            Assert.That(backend.GetVolumeDb("HudUi"), Is.EqualTo(-2f + halfDb).Within(0.01f));
            Assert.That(backend.GetVolumeDb("Master"), Is.EqualTo(0f).Within(0.01f));
            Assert.That(backend.GetMuted("Master"), Is.True);
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotAudioSettings" /> 支持多音效总线目标、基准分贝偏移、静音下限钳制，并对缺失总线输出警告日志。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotAudioSettings_ApplyAsync_ShouldApplyMultiBusTargetsBaseDbSilentDbAndLogMissingBus()
    {
        var audioData = new AudioSettings
        {
            MasterVolume = 1.0f,
            BgmVolume = 0.5f,
            SfxVolume = 1.0f,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<AudioSettings>()).Returns(audioData);

        var busMap = new AudioBusMap
        {
            Master = "Master",
            MasterBaseDb = 0f,
            Bgm = "Music",
            BgmBaseDb = -7f,
            SfxTargets =
            [
                new AudioBusTarget("UI", -3f),
                new AudioBusTarget("Weapons", -5f),
                new AudioBusTarget("MissingBus", -6f),
            ],
            SilentDb = -72f,
            SilenceLinearThreshold = 0.001f,
        };

        var backend = new FakeAudioBackend(["Master", "Music", "UI", "Weapons"]);
        var logger = new RecordingLogger();
        var adapter = new GodotAudioSettings(model.Object, busMap, backend, logger);

        await adapter.ApplyAsync().ConfigureAwait(false);

        var expectedMusicDb = -7f + (20f * MathF.Log10(0.5f));
        Assert.Multiple(() =>
        {
            Assert.That(backend.GetVolumeDb("Master"), Is.EqualTo(0f).Within(0.001f));
            Assert.That(backend.GetVolumeDb("Music"), Is.EqualTo(expectedMusicDb).Within(0.001f));
            Assert.That(backend.GetVolumeDb("UI"), Is.EqualTo(-3f).Within(0.001f));
            Assert.That(backend.GetVolumeDb("Weapons"), Is.EqualTo(-5f).Within(0.001f));
            Assert.That(logger.Warnings, Has.Count.EqualTo(1));
            Assert.That(logger.Warnings[0], Does.Contain("MissingBus"));
        });

        audioData.SfxVolume = 0.0005f;
        audioData.BgmVolume = float.NaN;
        await adapter.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backend.GetVolumeDb("UI"), Is.EqualTo(-72f).Within(0.001f));
            Assert.That(backend.GetVolumeDb("Weapons"), Is.EqualTo(-72f).Within(0.001f));
            Assert.That(backend.GetVolumeDb("Music"), Is.EqualTo(-72f).Within(0.001f));
        });
    }

    /// <summary>
    ///     验证未注入 <see cref="ILogger" /> 时，<see cref="GodotAudioSettings" /> 仍通过回退告警通道报告缺失总线。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotAudioSettings_WithoutLogger_ShouldInvokeFallbackWarningForMissingBus()
    {
        var audioData = new AudioSettings { MasterVolume = 1f, BgmVolume = 1f, SfxVolume = 1f };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<AudioSettings>()).Returns(audioData);

        var busMap = new AudioBusMap
        {
            Master = "Master",
            Bgm = "Music",
            SfxTargets = [new AudioBusTarget("MissingBus", -6f)],
        };
        var backend = new FakeAudioBackend(["Master", "Music"]);
        var fallbackWarnings = new List<string>();
        var adapter = new GodotAudioSettings(
            model.Object,
            busMap,
            backend,
            logger: null,
            fallbackWarning: fallbackWarnings.Add);

        await adapter.ApplyAsync().ConfigureAwait(false);

        Assert.That(fallbackWarnings, Has.Count.EqualTo(1));
        Assert.That(fallbackWarnings[0], Does.Contain("MissingBus"));
    }

    /// <summary>
    ///     验证 <see cref="GodotAudioSettings" /> 支持独立 UI/Ambient 总线、零音量自动静音以及主动静音/失焦静音的统一主总线合成。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotAudioSettings_Should_ApplyExtendedBusesSilentMuteAndFocusCompositeMute()
    {
        var audioData = new AudioSettings
        {
            MasterVolume = 0.8f,
            BgmVolume = 0.5f,
            SfxVolume = 0.6f,
            UiVolume = 0.5f,
            AmbientVolume = 0.0f,
            MasterMuted = false,
            MuteWhenUnfocused = true,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<AudioSettings>()).Returns(audioData);

        var busMap = new AudioBusMap
        {
            Master = "Master",
            Bgm = "Music",
            Sfx = "SFX",
            Ui = "UI",
            UiBaseDb = -3f,
            Ambient = "Ambient",
            AmbientBaseDb = -6f,
            SilentDb = -72f,
            SilenceLinearThreshold = 0.001f,
            MuteBusWhenSilent = true,
        };
        var backend = new FakeAudioBackend(["Master", "Music", "SFX", "UI", "Ambient"]);
        var adapter = new GodotAudioSettings(model.Object, busMap, backend);

        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.GetVolumeDb("UI"), Is.EqualTo(-3f + (20f * MathF.Log10(0.5f))).Within(0.01f));
            Assert.That(backend.GetMuted("UI"), Is.False);
            Assert.That(backend.GetVolumeDb("Ambient"), Is.EqualTo(-72f).Within(0.001f));
            Assert.That(backend.GetMuted("Ambient"), Is.True);
            Assert.That(backend.GetMuted("Master"), Is.False);
        });

        // 窗口失焦时立即静音 Master；恢复焦点时取消静音。
        adapter.SetWindowFocused(focused: false);
        Assert.That(backend.GetMuted("Master"), Is.True);

        adapter.SetWindowFocused(focused: true);
        Assert.That(backend.GetMuted("Master"), Is.False);

        // 主动静音时即使窗口持有焦点也保持静音。
        audioData.MasterMuted = true;
        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.That(backend.GetMuted("Master"), Is.True);
    }

    /// <summary>
    ///     验证本适配器仅清除自身因静音阈值设置的非主总线静音，不破坏游戏外部独立设置的静音开关。
    /// </summary>
    [Test]
    public async Task GodotAudioSettings_Should_PreserveExternalBusMuteAndRestoreOwnedSilenceMute()
    {
        var audioData = new AudioSettings
        {
            AmbientVolume = 0f,
            SfxVolume = 0.8f,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(m => m.GetData<AudioSettings>()).Returns(audioData);
        var busMap = new AudioBusMap
        {
            Master = "Master",
            Bgm = "Music",
            Sfx = "SFX",
            Ambient = "Ambient",
            SilenceLinearThreshold = 0.001f,
            MuteBusWhenSilent = true,
        };
        var backend = new FakeAudioBackend(["Master", "Music", "SFX", "Ambient"]);
        backend.SetBusMute(backend.GetBusIndex("Master"), mute: true);
        backend.SetBusMute(backend.GetBusIndex("SFX"), mute: true);

        var adapter = new GodotAudioSettings(model.Object, busMap, backend);
        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.GetMuted("Master"), Is.True);
            Assert.That(backend.GetMuted("Ambient"), Is.True);
            Assert.That(backend.GetMuted("SFX"), Is.True);
        });

        // 即使外部静音的 SFX 滑条一度拖到 0 再恢复，也不能抢占并清除外部静音所有权。
        audioData.SfxVolume = 0f;
        await adapter.ApplyAsync().ConfigureAwait(false);
        busMap.MuteBusWhenSilent = false;
        audioData.SfxVolume = 0.8f;
        audioData.AmbientVolume = 0.6f;
        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.GetMuted("Master"), Is.True);
            Assert.That(backend.GetMuted("Ambient"), Is.False);
            Assert.That(backend.GetMuted("SFX"), Is.True);
        });
    }

    /// <summary>
    ///     验证 <see cref="AudioSettings" /> 扩展属性在 <see cref="AudioSettings.LoadFrom" /> 与 <see cref="AudioSettings.Reset" /> 中完整保留。
    /// </summary>
    [Test]
    public void AudioSettings_ExtendedFields_Should_CopyAndResetCleanly()
    {
        var source = new AudioSettings
        {
            UiVolume = 0.5f,
            AmbientVolume = 0.2f,
            MasterMuted = true,
            MuteWhenUnfocused = true,
        };
        var copy = new AudioSettings();
        copy.LoadFrom(source);

        Assert.Multiple(() =>
        {
            Assert.That(copy.UiVolume, Is.EqualTo(0.5f));
            Assert.That(copy.AmbientVolume, Is.EqualTo(0.2f));
            Assert.That(copy.MasterMuted, Is.True);
            Assert.That(copy.MuteWhenUnfocused, Is.True);
        });

        copy.Reset();
        Assert.Multiple(() =>
        {
            Assert.That(copy.UiVolume, Is.EqualTo(1.0f));
            Assert.That(copy.AmbientVolume, Is.EqualTo(1.0f));
            Assert.That(copy.MasterMuted, Is.False);
            Assert.That(copy.MuteWhenUnfocused, Is.False);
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
    ///     验证 <see cref="GodotGraphicsSettingsOptions" /> 提供的 UI 内容缩放钩子、应用后通知回调以及嵌入式窗口可选缩放行为。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_WithScaleOptions_ShouldApplyScaleAndNotifyInDesktopAndEmbeddedWindow()
    {
        var graphicsData = new GraphicsSettings
        {
            Fullscreen = false,
            ResolutionWidth = 2560,
            ResolutionHeight = 1440,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<GraphicsSettings>()).Returns(graphicsData);
        var backend = new FakeDisplayBackend
        {
            Mode = DisplayServer.WindowMode.Windowed,
            Size = new Vector2I(1280, 720),
            PrimaryScreenSize = new Vector2I(1920, 1080),
        };
        Vector2I? observedSize = null;
        var options = new GodotGraphicsSettingsOptions
        {
            ResolveContentScaleFactor = static (size, _) => size.Y >= 1440 ? 1.25f : 1.0f,
            ApplyScaleInEmbeddedWindow = true,
            OnApplied = (size, _) => observedSize = size,
        };
        var adapter = new GodotGraphicsSettings(model.Object, backend, options);

        await adapter.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(2560, 1440)));
            Assert.That(backend.Position, Is.EqualTo(new Vector2I(0, 0)));
            Assert.That(backend.ContentScaleFactor, Is.EqualTo(1.25f).Within(0.001f));
            Assert.That(observedSize, Is.EqualTo(new Vector2I(2560, 1440)));
        });

        // 嵌入式窗口开启 ApplyScaleInEmbeddedWindow 时，跳过窗口几何变更但仍应用 UI 缩放与回调。
        backend.Embedded = true;
        backend.Size = new Vector2I(1280, 720);
        var mutationsBeforeEmbedded = backend.MutationCount;
        await adapter.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backend.MutationCount, Is.EqualTo(mutationsBeforeEmbedded));
            Assert.That(backend.ContentScaleFactor, Is.EqualTo(1.0f).Within(0.001f));
            Assert.That(observedSize, Is.EqualTo(new Vector2I(1280, 720)));
        });
    }

    /// <summary>
    ///     验证重复应用相同全屏模式不会产生多余窗口变更，且窗口模式下非法非正分辨率不会覆盖现有窗口尺寸。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_ShouldSkipRedundantFullscreenAndGuardInvalidResolution()
    {
        var graphicsData = new GraphicsSettings
        {
            WindowMode = WindowDisplayMode.BorderlessFullscreen,
            ResolutionWidth = 1920,
            ResolutionHeight = 1080,
        };
        var model = new Mock<ISettingsModel>();
        model.Setup(static m => m.GetData<GraphicsSettings>()).Returns(graphicsData);
        var backend = new FakeDisplayBackend
        {
            Mode = DisplayServer.WindowMode.Fullscreen,
            Size = new Vector2I(1280, 720),
            PrimaryScreenSize = new Vector2I(1920, 1080),
        };
        var adapter = new GodotGraphicsSettings(model.Object, backend);

        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.That(backend.MutationCount, Is.Zero);

        graphicsData.WindowMode = WindowDisplayMode.ExclusiveFullscreen;
        backend.Mode = DisplayServer.WindowMode.ExclusiveFullscreen;
        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.That(backend.MutationCount, Is.Zero);

        backend.Mode = DisplayServer.WindowMode.Windowed;
        graphicsData.Fullscreen = false;
        graphicsData.ResolutionWidth = 0;
        graphicsData.ResolutionHeight = -100;
        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1280, 720)));
            Assert.That(backend.BorderlessMutationCount, Is.Zero);
        });
    }

    /// <summary>
    ///     验证安全屏幕索引解析与窗口模式映射的边界条件。
    /// </summary>
    [Test]
    public void GodotGraphicsSettings_StaticHelpers_ShouldHandleScreenAndModeBoundaries()
    {
        Assert.Multiple(() =>
        {
            Assert.That(GodotGraphicsSettings.ResolveSafeScreenIndex(0, 0, 0), Is.EqualTo(-1));
            Assert.That(GodotGraphicsSettings.ResolveSafeScreenIndex(-1, 0, 0), Is.EqualTo(-1));
            Assert.That(GodotGraphicsSettings.ResolveSafeScreenIndex(0, 0, 2), Is.EqualTo(0));
            Assert.That(GodotGraphicsSettings.ResolveSafeScreenIndex(1, 0, 2), Is.EqualTo(1));
            Assert.That(GodotGraphicsSettings.ResolveSafeScreenIndex(-1, 1, 2), Is.EqualTo(1));
            Assert.That(GodotGraphicsSettings.ResolveSafeScreenIndex(5, 1, 2), Is.EqualTo(1));
            Assert.That(GodotGraphicsSettings.ResolveSafeScreenIndex(-1, -1, 2), Is.EqualTo(0));
            Assert.That(GodotGraphicsSettings.ResolveSafeScreenIndex(4, 3, 2), Is.EqualTo(0));
            Assert.That(
                GodotGraphicsSettings.ResolveTargetWindowMode(WindowDisplayMode.Windowed),
                Is.EqualTo(DisplayServer.WindowMode.Windowed));
            Assert.That(
                GodotGraphicsSettings.ResolveTargetWindowMode(WindowDisplayMode.BorderlessFullscreen),
                Is.EqualTo(DisplayServer.WindowMode.Fullscreen));
            Assert.That(
                GodotGraphicsSettings.ResolveTargetWindowMode(WindowDisplayMode.ExclusiveFullscreen),
                Is.EqualTo(DisplayServer.WindowMode.ExclusiveFullscreen));
        });
    }

    /// <summary>
    ///     验证无可用屏幕（<c>screenCount == 0</c>）时跳过全部原生窗口与屏幕查询操作，且仍应用帧率上限、垂直同步与缩放回调。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_WhenScreenCountIsZero_ShouldSkipWindowMutationsAndScreenQueries()
    {
        var graphicsData = new GraphicsSettings
        {
            WindowMode = WindowDisplayMode.BorderlessFullscreen,
            ResolutionWidth = 1600,
            ResolutionHeight = 900,
            VSync = false,
            MaxFps = 120,
        };
        var backend = new FakeDisplayBackend
        {
            ScreenCount = 0,
            Mode = DisplayServer.WindowMode.Windowed,
            Size = new Vector2I(1280, 720),
        };
        Vector2I? notifiedSize = null;
        var options = new GodotGraphicsSettingsOptions
        {
            ResolveContentScaleFactor = static (_, _) => 1.1f,
            OnApplied = (size, _) => notifiedSize = size,
        };
        var adapter = GodotGraphicsSettings.ForData(graphicsData, backend, options);

        await adapter.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backend.MutationCount, Is.Zero);
            Assert.That(backend.ScreenQueryCount, Is.Zero);
            Assert.That(backend.MaxFps, Is.EqualTo(120));
            Assert.That(backend.VsyncMode, Is.EqualTo(DisplayServer.VSyncMode.Disabled));
            Assert.That(backend.ContentScaleFactor, Is.EqualTo(1.1f).Within(0.001f));
            Assert.That(notifiedSize, Is.EqualTo(new Vector2I(1280, 720)));
        });
    }

    /// <summary>
    ///     验证三态全屏切换绝不触发无边框标志变更，支持独占全屏与无边框全屏互切，且保留原始窗口化几何快照。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_ShouldSwitchBetweenFullscreenModesWithoutBorderlessFlagAndPreserveWindowedSnapshot()
    {
        var graphicsData = new GraphicsSettings
        {
            WindowMode = WindowDisplayMode.BorderlessFullscreen,
            ResolutionWidth = 1920,
            ResolutionHeight = 1080,
        };
        var backend = new FakeDisplayBackend
        {
            Mode = DisplayServer.WindowMode.Windowed,
            Size = new Vector2I(1280, 720),
            Position = new Vector2I(140, 90),
            PrimaryScreenSize = new Vector2I(1920, 1080),
        };
        var adapter = GodotGraphicsSettings.ForData(graphicsData, backend);

        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.Mode, Is.EqualTo(DisplayServer.WindowMode.Fullscreen));
            Assert.That(backend.BorderlessMutationCount, Is.Zero);
        });

        graphicsData.WindowMode = WindowDisplayMode.ExclusiveFullscreen;
        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.Mode, Is.EqualTo(DisplayServer.WindowMode.ExclusiveFullscreen));
            Assert.That(backend.BorderlessMutationCount, Is.Zero);
        });

        graphicsData.WindowMode = WindowDisplayMode.BorderlessFullscreen;
        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.Mode, Is.EqualTo(DisplayServer.WindowMode.Fullscreen));
            Assert.That(backend.BorderlessMutationCount, Is.Zero);
        });

        graphicsData.WindowMode = WindowDisplayMode.Windowed;
        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.Mode, Is.EqualTo(DisplayServer.WindowMode.Windowed));
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1280, 720)));
            Assert.That(backend.Position, Is.EqualTo(new Vector2I(140, 90)));
            Assert.That(backend.BorderlessMutationCount, Is.Zero);
        });
    }

    /// <summary>
    ///     验证窗口化模式下重复应用相同配置具有幂等性，且仅当无边框标志为开启状态时才执行一次清除。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_WindowedApply_ShouldBeIdempotentAndClearBorderlessOnlyWhenSet()
    {
        var graphicsData = new GraphicsSettings
        {
            WindowMode = WindowDisplayMode.Windowed,
            ResolutionWidth = 1600,
            ResolutionHeight = 900,
        };
        var backend = new FakeDisplayBackend
        {
            Mode = DisplayServer.WindowMode.Windowed,
            Borderless = true,
            Size = new Vector2I(1280, 720),
            PrimaryScreenSize = new Vector2I(1920, 1080),
        };
        var adapter = GodotGraphicsSettings.ForData(graphicsData, backend);

        await adapter.ApplyAsync().ConfigureAwait(false);
        var mutationsAfterFirstApply = backend.MutationCount;

        Assert.Multiple(() =>
        {
            Assert.That(backend.Borderless, Is.False);
            Assert.That(backend.BorderlessMutationCount, Is.EqualTo(1));
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1600, 900)));
            Assert.That(backend.Position, Is.EqualTo(new Vector2I(160, 90)));
        });

        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.MutationCount, Is.EqualTo(mutationsAfterFirstApply));
            Assert.That(backend.BorderlessMutationCount, Is.EqualTo(1));
        });
    }

    /// <summary>
    ///     验证启用 <see cref="GodotGraphicsSettingsOptions.ClampWindowSizeToUsableRect" /> 时按目标屏幕可用区域夹取并偏移居中，
    ///     且在可用区尺寸无效时安全回退为仅设置目标尺寸。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_WithClampWindowSizeToUsableRect_ShouldClampAndCenterWithinUsableRect()
    {
        var graphicsData = new GraphicsSettings
        {
            WindowMode = WindowDisplayMode.Windowed,
            ResolutionWidth = 2560,
            ResolutionHeight = 1440,
        };
        var backend = new FakeDisplayBackend
        {
            ScreenCount = 2,
            CurrentScreen = 5,
            PrimaryScreen = 1,
            ScreenUsableRects = new Dictionary<int, Rect2I>
            {
                [0] = new Rect2I(0, 0, 1920, 1040),
                [1] = new Rect2I(1920, 40, 1600, 900),
            },
        };
        var options = new GodotGraphicsSettingsOptions
        {
            ClampWindowSizeToUsableRect = true,
        };
        var adapter = GodotGraphicsSettings.ForData(graphicsData, backend, options);

        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.LastQueriedScreen, Is.EqualTo(1));
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1600, 900)));
            Assert.That(backend.Position, Is.EqualTo(new Vector2I(1920, 40)));
        });

        // 切换到较小目标分辨率以验证非零原点可用区内的居中计算。
        graphicsData.ResolutionWidth = 1280;
        graphicsData.ResolutionHeight = 720;
        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1280, 720)));
            Assert.That(backend.Position, Is.EqualTo(new Vector2I(2080, 130)));
        });
    }

    /// <summary>
    ///     验证屏幕可用区尺寸非正时安全回退为仅设置目标尺寸，并在可用区恢复有效后允许相同设置重试夹取与居中。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_WhenUsableRectWasEmpty_ShouldRetryFittingOnNextApply()
    {
        var graphicsData = new GraphicsSettings
        {
            WindowMode = WindowDisplayMode.Windowed,
            ResolutionWidth = 1440,
            ResolutionHeight = 810,
        };
        var backend = new FakeDisplayBackend
        {
            ScreenCount = 1,
            CurrentScreen = 0,
            PrimaryScreen = 0,
            Position = new Vector2I(50, 60),
            ScreenUsableRects = new Dictionary<int, Rect2I>
            {
                [0] = new Rect2I(0, 0, 0, 0),
            },
        };
        var options = new GodotGraphicsSettingsOptions
        {
            ClampWindowSizeToUsableRect = true,
        };
        var adapter = GodotGraphicsSettings.ForData(graphicsData, backend, options);

        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1440, 810)));
            Assert.That(backend.Position, Is.EqualTo(new Vector2I(50, 60)));
        });

        // 可用区恢复有效后，即使设置未变，再次 ApplyAsync 也会重新执行夹取与居中。
        backend.ScreenUsableRects[0] = new Rect2I(1920, 40, 1280, 720);
        await adapter.ApplyAsync().ConfigureAwait(false);
        Assert.Multiple(() =>
        {
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1280, 720)));
            Assert.That(backend.Position, Is.EqualTo(new Vector2I(1920, 40)));
        });
    }

    /// <summary>
    ///     验证开启 <see cref="GodotGraphicsSettingsOptions.ClampWindowSizeToUsableRect" /> 时，
    ///     退出全屏恢复先前窗口化几何也会按当前屏幕可用区夹取尺寸与坐标，避免全屏期间切换显示器导致窗口越界。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_WhenRestoringWindowedGeometryWithClampEnabled_ShouldFitCurrentUsableRect()
    {
        var graphicsData = new GraphicsSettings
        {
            WindowMode = WindowDisplayMode.BorderlessFullscreen,
            ResolutionWidth = 1920,
            ResolutionHeight = 1080,
        };
        var backend = new FakeDisplayBackend
        {
            Mode = DisplayServer.WindowMode.Windowed,
            Size = new Vector2I(1920, 1080),
            Position = new Vector2I(2400, 300),
            PrimaryScreenSize = new Vector2I(2560, 1440),
        };
        var options = new GodotGraphicsSettingsOptions
        {
            ClampWindowSizeToUsableRect = true,
        };
        var adapter = GodotGraphicsSettings.ForData(graphicsData, backend, options);

        await adapter.ApplyAsync().ConfigureAwait(false);

        // 模拟全屏期间显示器分辨率缩小或副屏断开。
        backend.ScreenUsableRects = new Dictionary<int, Rect2I>
        {
            [0] = new Rect2I(0, 40, 1280, 720),
        };
        graphicsData.WindowMode = WindowDisplayMode.Windowed;
        await adapter.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backend.Mode, Is.EqualTo(DisplayServer.WindowMode.Windowed));
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1280, 720)));
            Assert.That(backend.Position, Is.EqualTo(new Vector2I(0, 40)));
        });
    }

    /// <summary>
    ///     验证开启 <see cref="GodotGraphicsSettingsOptions.ClampWindowSizeToUsableRect" /> 时，
    ///     若退出全屏时可用区暂时为空，下次重试仍以玩家原保存尺寸与位置为适配目标，而非退回配置分辨率居中。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_WhenRestoreRetryAfterEmptyUsableRect_ShouldKeepSavedWindowLayout()
    {
        var graphicsData = new GraphicsSettings
        {
            WindowMode = WindowDisplayMode.BorderlessFullscreen,
            ResolutionWidth = 1920,
            ResolutionHeight = 1080,
        };
        var backend = new FakeDisplayBackend
        {
            Mode = DisplayServer.WindowMode.Windowed,
            Size = new Vector2I(1280, 720),
            Position = new Vector2I(240, 140),
            PrimaryScreenSize = new Vector2I(1920, 1080),
        };
        var options = new GodotGraphicsSettingsOptions
        {
            ClampWindowSizeToUsableRect = true,
        };
        var adapter = GodotGraphicsSettings.ForData(graphicsData, backend, options);

        await adapter.ApplyAsync().ConfigureAwait(false);

        // 退出全屏时可用区暂时为空，先恢复保存几何但保持待适配状态。
        backend.ScreenUsableRects = new Dictionary<int, Rect2I>
        {
            [0] = new Rect2I(0, 0, 0, 0),
        };
        graphicsData.WindowMode = WindowDisplayMode.Windowed;
        await adapter.ApplyAsync().ConfigureAwait(false);

        // 可用区恢复有效后，重试仍保留原保存尺寸与位置并在新可用区内夹取，而非切为 1920x1080 居中。
        backend.ScreenUsableRects[0] = new Rect2I(0, 40, 1440, 900);
        await adapter.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backend.Size, Is.EqualTo(new Vector2I(1280, 720)));
            Assert.That(backend.Position, Is.EqualTo(new Vector2I(160, 140)));
        });
    }

    /// <summary>
    ///     验证 UI 缩放计算与 <see cref="GodotGraphicsSettingsOptions.OnApplied" /> 使用目标缩放窗口尺寸而非主窗口尺寸。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_ApplyUiScaleAndNotify_ShouldUseScaleTargetSize()
    {
        var graphicsData = new GraphicsSettings
        {
            WindowMode = WindowDisplayMode.Windowed,
            ResolutionWidth = 1920,
            ResolutionHeight = 1080,
        };
        var backend = new FakeDisplayBackend
        {
            Mode = DisplayServer.WindowMode.Windowed,
            Size = new Vector2I(1920, 1080),
            ScaleTargetSize = new Vector2I(1280, 720),
        };
        Vector2I? observedSize = null;
        var options = new GodotGraphicsSettingsOptions
        {
            ResolveContentScaleFactor = static (size, _) => size.Y <= 720 ? 0.85f : 1.25f,
            OnApplied = (size, _) => observedSize = size,
        };
        var adapter = GodotGraphicsSettings.ForData(graphicsData, backend, options);

        await adapter.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(observedSize, Is.EqualTo(new Vector2I(1280, 720)));
            Assert.That(backend.ContentScaleFactor, Is.EqualTo(0.85f).Within(0.001f));
        });
    }

    /// <summary>
    ///     验证启用 <see cref="GodotGraphicsSettingsOptions.SkipWindowGeometry" /> 时跳过全部窗口几何与垂直同步修改，
    ///     但仍安全应用非负 <see cref="GraphicsSettings.MaxFps" />。
    /// </summary>
    /// <returns>表示异步断言完成的任务。</returns>
    [Test]
    public async Task GodotGraphicsSettings_WithSkipWindowGeometry_ShouldSkipNativeWindowAndVsyncButApplyMaxFps()
    {
        var graphicsData = new GraphicsSettings
        {
            WindowMode = WindowDisplayMode.ExclusiveFullscreen,
            ResolutionWidth = 1600,
            ResolutionHeight = 900,
            VSync = true,
            MaxFps = -30,
        };
        var backend = new FakeDisplayBackend
        {
            Mode = DisplayServer.WindowMode.Windowed,
            Size = new Vector2I(1280, 720),
        };
        var options = new GodotGraphicsSettingsOptions
        {
            SkipWindowGeometry = true,
            ApplyScaleInEmbeddedWindow = true,
            ResolveContentScaleFactor = static (_, _) => 1.5f,
        };
        var adapter = GodotGraphicsSettings.ForData(graphicsData, backend, options);

        await adapter.ApplyAsync().ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(backend.MutationCount, Is.Zero);
            Assert.That(backend.VsyncMode, Is.Null);
            Assert.That(backend.MaxFps, Is.EqualTo(0));
            Assert.That(backend.ContentScaleFactor, Is.EqualTo(1f).Within(0.001f));
        });
    }

    /// <summary>
    ///     验证 <see cref="GodotAudioSettings" /> 与 <see cref="GodotGraphicsSettings" /> 保留了既有二进制构造函数签名，
    ///     确保已编译的下游模块升级后不会触发 <see cref="MissingMethodException" />。
    /// </summary>
    [Test]
    public void SettingsAdapters_ShouldPreserveLegacyBinaryConstructorSignatures()
    {
        var legacyAudioCtor = typeof(GodotAudioSettings).GetConstructor([typeof(ISettingsModel), typeof(AudioBusMap)]);
        var loggerAudioCtor = typeof(GodotAudioSettings).GetConstructor(
            [typeof(ISettingsModel), typeof(AudioBusMap), typeof(ILogger<GodotAudioSettings>)]);
        var legacyGraphicsCtor = typeof(GodotGraphicsSettings).GetConstructor([typeof(ISettingsModel)]);
        var optionsGraphicsCtor = typeof(GodotGraphicsSettings).GetConstructor(
            [typeof(ISettingsModel), typeof(GodotGraphicsSettingsOptions)]);

        Assert.Multiple(() =>
        {
            Assert.That(legacyAudioCtor, Is.Not.Null);
            Assert.That(loggerAudioCtor, Is.Not.Null);
            Assert.That(legacyGraphicsCtor, Is.Not.Null);
            Assert.That(optionsGraphicsCtor, Is.Not.Null);
        });
    }

    /// <summary>
    ///     用于验证 <see cref="GodotAudioSettings" /> 的纯托管假音频后端。
    /// </summary>
    /// <param name="busNames">预先存在的总线名称集合。</param>
    private sealed class FakeAudioBackend(IEnumerable<string> busNames) : IGodotAudioBackend
    {
        private readonly List<string> _busNames = [.. busNames];
        private readonly Dictionary<int, float> _volumes = [];

        /// <summary>
        ///     获取指定总线最近一次写入的分贝音量。
        /// </summary>
        /// <param name="busName">总线名称。</param>
        /// <returns>对应的分贝值。</returns>
        public float GetVolumeDb(string busName) => _volumes[GetBusIndex(busName)];

        /// <summary>检查后端是否写入指定总线。</summary>
        /// <param name="busName">总线名。</param>
        /// <returns>已收到音量写入时为真。</returns>
        public bool WasWritten(string busName) => _volumes.ContainsKey(GetBusIndex(busName));

        /// <summary>获取指定总线最近一次设置的静音状态。</summary>
        /// <param name="busName">总线名称。</param>
        /// <returns>是否处于静音状态。</returns>
        public bool GetMuted(string busName) => _mutes.TryGetValue(GetBusIndex(busName), out var muted) && muted;

        private readonly Dictionary<int, bool> _mutes = [];

        /// <inheritdoc />
        public int GetBusIndex(string busName) =>
            _busNames.FindIndex(name => string.Equals(name, busName, StringComparison.Ordinal));

        /// <inheritdoc />
        public void SetBusVolumeDb(int busIndex, float volumeDb) => _volumes[busIndex] = volumeDb;

        /// <inheritdoc />
        public bool IsBusMute(int busIndex) => _mutes.TryGetValue(busIndex, out var muted) && muted;

        /// <inheritdoc />
        public void SetBusMute(int busIndex, bool mute) => _mutes[busIndex] = mute;
    }

    /// <summary>
    ///     捕获警告级别日志的轻量测试记录器。
    /// </summary>
    private sealed class RecordingLogger : ILogger
    {
        /// <summary>获取已记录的警告消息列表。</summary>
        public List<string> Warnings { get; } = [];

        /// <inheritdoc />
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        /// <inheritdoc />
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning)
            {
                Warnings.Add(formatter(state, exception));
            }
        }
    }

    /// <summary>
    ///     用于验证 <see cref="GodotGraphicsSettings" /> 的纯托管假显示后端。
    /// </summary>
    private sealed class FakeDisplayBackend : IGodotDisplayBackend
    {
        /// <summary>获取或设置主视口的模拟内容缩放因子。</summary>
        public float ContentScaleFactor { get; set; } = 1f;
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

        /// <summary>获取或设置可选的目标缩放窗口尺寸；为空时回退至 <see cref="Size" />。</summary>
        public Vector2I? ScaleTargetSize
        {
            get;
            set;
        }

        /// <summary>获取或设置当前模拟窗口像素尺寸。</summary>
        public Vector2I Size { get; set; } = new(1920, 1080);

        /// <summary>获取或设置当前模拟窗口屏幕坐标。</summary>
        public Vector2I Position
        {
            get; set;
        }

        /// <summary>获取或设置主显示器的模拟像素尺寸。</summary>
        public Vector2I PrimaryScreenSize { get; set; } = new(1920, 1080);

        /// <summary>获取或设置模拟的可用屏幕数量。</summary>
        public int ScreenCount { get; set; } = 1;

        /// <summary>获取或设置当前窗口所在屏幕下标。</summary>
        public int CurrentScreen
        {
            get; set;
        }

        /// <summary>获取或设置主屏幕下标。</summary>
        public int PrimaryScreen
        {
            get; set;
        }

        /// <summary>可选按屏幕下标配置的可用区矩形映射。</summary>
        public Dictionary<int, Rect2I>? ScreenUsableRects
        {
            get; set;
        }

        /// <summary>获取最近一次查询可用区时使用的屏幕下标。</summary>
        public int? LastQueriedScreen
        {
            get; private set;
        }

        /// <summary>获取可用区屏幕查询次数。</summary>
        public int ScreenQueryCount
        {
            get; private set;
        }

        /// <summary>获取无边框标志被修改的总次数。</summary>
        public int BorderlessMutationCount
        {
            get; private set;
        }

        /// <summary>获取最近一次写入的垂直同步模式。</summary>
        public DisplayServer.VSyncMode? VsyncMode
        {
            get; private set;
        }

        /// <summary>获取最近一次写入的最大帧率上限。</summary>
        public int? MaxFps
        {
            get; private set;
        }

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
        public int GetScreenCount() => ScreenCount;

        /// <inheritdoc />
        public int GetCurrentScreen() => CurrentScreen;

        /// <inheritdoc />
        public int GetPrimaryScreen() => PrimaryScreen;

        /// <inheritdoc />
        public Rect2I GetScreenUsableRect(int screen)
        {
            ScreenQueryCount++;
            LastQueriedScreen = screen;
            if (ScreenUsableRects is not null && ScreenUsableRects.TryGetValue(screen, out var rect))
            {
                return rect;
            }

            return new Rect2I(Vector2I.Zero, PrimaryScreenSize);
        }

        /// <inheritdoc />
        public DisplayServer.WindowMode GetWindowMode() => Mode;

        /// <inheritdoc />
        public Vector2I GetWindowSize() => Size;

        /// <inheritdoc />
        public Vector2I GetWindowPosition() => Position;

        /// <inheritdoc />
        public bool GetWindowBorderless() => Borderless;

        /// <inheritdoc />
        public void SetWindowBorderless(bool borderless)
        {
            MutationCount++;
            BorderlessMutationCount++;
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
        public void SetVsyncMode(DisplayServer.VSyncMode mode)
        {
            VsyncMode = mode;
        }

        /// <inheritdoc />
        public void SetMaxFps(int maxFps)
        {
            MaxFps = maxFps;
        }

        /// <inheritdoc />
        public Vector2I GetScaleTargetSize() => ScaleTargetSize ?? Size;

        /// <inheritdoc />
        public float GetContentScaleFactor() => ContentScaleFactor;

        /// <inheritdoc />
        public void SetContentScaleFactor(float factor)
        {
            ContentScaleFactor = factor;
        }
    }
}
