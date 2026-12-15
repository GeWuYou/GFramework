// Copyright (c) 2025-2026 GeWuYou
// SPDX-License-Identifier: Apache-2.0

using GFramework.Game.Abstractions.Setting.Data;
using GFramework.Game.Storage;
using GFramework.Godot.Audio;
using GFramework.Godot.Camera;
using GFramework.Godot.Host;
using GFramework.Godot.Setting;
using GFramework.Godot.Testing;
using GFramework.Godot.Typography;
using Godot;
using Microsoft.Extensions.DependencyInjection;

namespace GFramework.Godot.Tests;

/// <summary>
///     验证 v3 Godot 层增强契约：图形适配器与缓存失效、音频三拍留白/同步分轨状态机、
///     验收上下文校验与 DI 注册、俯视相机纯数学辅助以及字体回退与字号协调器。
/// </summary>
[TestFixture]
[Category("Unit")]
public sealed class V3RuntimeEnhancementsTests
{
    /// <summary>验证 GodotGraphicsSettings.ForAdapter、InvalidateGeometryCache 与 ApplyNonGeometry。</summary>
    [Test]
    public void GodotGraphicsSettings_ForAdapter_Should_TrackGeometryApplyCountAndSupportNonGeometryApply()
    {
        var dto = new GraphicsSettings
        {
            WindowMode = WindowDisplayMode.Windowed,
            ResolutionWidth = 1280,
            ResolutionHeight = 720,
            VSync = true,
            MaxFps = 120,
        };
        var backend = new StubDisplayBackend();
        var appliedCount = 0;
        var applicator = GodotGraphicsSettings.ForAdapter(
            () => dto,
            backend,
            resetAction: () => dto.Reset(),
            options: new GodotGraphicsSettingsOptions
            {
                OnApplied = (_, _) => appliedCount++,
            });

        applicator.Apply();
        applicator.Apply();
        Assert.That(applicator.GeometryApplyCount, Is.EqualTo(1));

        dto.MaxFps = 60;
        dto.VSync = false;
        applicator.ApplyNonGeometry();
        Assert.Multiple(() =>
        {
            Assert.That(applicator.GeometryApplyCount, Is.EqualTo(1));
            Assert.That(backend.MaxFps, Is.EqualTo(60));
            Assert.That(backend.VsyncMode, Is.EqualTo(DisplayServer.VSyncMode.Disabled));
            Assert.That(appliedCount, Is.EqualTo(3));
        });

        applicator.InvalidateGeometryCache();
        applicator.Apply();
        Assert.That(applicator.GeometryApplyCount, Is.EqualTo(2));
    }

    /// <summary>验证 AudioDualVoiceCrossfader 三拍式 FadeOutGapFadeIn 过渡按淡出-留白-淡入顺序切换。</summary>
    [Test]
    public void AudioDualVoiceCrossfader_FadeOutGapFadeIn_Should_FadeOutHoldSilenceThenFadeIn()
    {
        var sink = new StubMusicSink();
        var fader = new AudioDualVoiceCrossfader(sink, silentDb: -72f, defaultCrossfadeSeconds: 1.0f, defaultStopFadeSeconds: 0.25f);

        fader.RequestTrack("battle", targetGainDb: 0f, fadeSeconds: 0f);
        Assert.That(sink.ActiveTracks[0], Is.EqualTo("battle"));

        fader.RequestTrack("victory", targetGainDb: 0f, fadeSeconds: 0.5f, BgmTransitionMode.FadeOutGapFadeIn, gapSeconds: 0.4f, fadeOutSeconds: 0.2f);
        Assert.Multiple(() =>
        {
            Assert.That(fader.PendingGapTrack, Is.EqualTo("victory"));
            Assert.That(fader.RequestedTrack, Is.EqualTo("victory"));
            Assert.That(fader.IsTransitioning, Is.True);
        });

        fader.Update(0.25f);
        Assert.Multiple(() =>
        {
            Assert.That(sink.ActiveTracks[0], Is.Null);
            Assert.That(sink.ActiveTracks[1], Is.Null);
            Assert.That(fader.PendingGapTrack, Is.EqualTo("victory"));
        });

        fader.Update(0.2f);
        Assert.That(sink.ActiveTracks[0], Is.Null);

        fader.Update(0.25f);
        Assert.Multiple(() =>
        {
            Assert.That(fader.PendingGapTrack, Is.Null);
            Assert.That(sink.ActiveTracks[0], Is.EqualTo("victory"));
        });
    }

    /// <summary>验证 AudioStemBlendState 的淡入淡出速率、立即落位与分贝映射。</summary>
    [Test]
    public void AudioStemBlendState_Should_RampStemsAndComputeDb()
    {
        var state = new AudioStemBlendState(stemCount: 2, silentDb: -80f, defaultActiveDb: -4f, riseSeconds: 1.0f, fallSeconds: 2.0f);
        state.SetStemActive(0, active: true, immediate: true);
        state.SetStemActive(1, active: true, immediate: false);

        Assert.That(state.GetStemBlend(0), Is.EqualTo(1f));
        Assert.That(state.GetStemVolumeDb(1), Is.EqualTo(-80f));

        Assert.That(state.Update(0.5f), Is.True);
        Assert.That(state.GetStemBlend(1), Is.EqualTo(0.5f).Within(0.001f));
        Assert.That(state.GetStemVolumeDb(1), Is.GreaterThan(-80f));

        state.SetStemActive(1, active: false);
        state.Update(1.0f);
        Assert.That(state.GetStemBlend(1), Is.EqualTo(0f).Within(0.001f));
    }

    /// <summary>验证 GodotAcceptance 实现 IAcceptanceContext、参数规格校验与 AddGodotAcceptance DI 注册。</summary>
    [Test]
    public void GodotAcceptance_Should_ValidateArgumentsAndRegisterInDi()
    {
        var valid = new GodotAcceptance(["--smoke", "--capture-dir", "/tmp/out", "--custom-flag"], "--custom-flag");
        var validResult = valid.ValidateArguments([new AcceptanceFlagSpec("--custom-flag")]);

        var invalid = new GodotAcceptance(["--capture-dir", "--unknown-flag", "stray"]);
        var invalidResult = invalid.ValidateArguments();

        var services = new ServiceCollection();
        services.AddGodotAcceptance(valid);
        using var provider = services.BuildServiceProvider();

        Assert.Multiple(() =>
        {
            Assert.That(valid.IsIsolated, Is.True);
            Assert.That(validResult.IsValid, Is.True);
            Assert.That(validResult.Errors, Is.Empty);
            Assert.That(invalidResult.IsValid, Is.False);
            Assert.That(invalidResult.Errors, Has.Count.EqualTo(3));
            Assert.That(provider.GetRequiredService<IAcceptanceContext>(), Is.SameAs(valid));
            Assert.That(provider.GetRequiredService<GodotAcceptance>(), Is.SameAs(valid));
        });
    }

    /// <summary>验证 AcceptanceFlagSpec.TriggersIsolation 在构造期即生效并驱动隔离存储选择。</summary>
    [Test]
    public void GodotAcceptance_WithFlagSpecs_Should_HonorTriggersIsolationBeforeStorageCreation()
    {
        var isolatedSpecs = (AcceptanceFlagSpec[])
        [
            new("--dev-check", RequiresValue: false, TriggersIsolation: true),
            new("--verbose", RequiresValue: false, TriggersIsolation: false),
        ];

        var isolated = new GodotAcceptance(["--dev-check"], isolatedSpecs);
        var nonIsolated = new GodotAcceptance(["--verbose"], isolatedSpecs);
        var services = new ServiceCollection();
        services.AddGodotAcceptance(["--dev-check"], isolatedSpecs);
        using var provider = services.BuildServiceProvider();

        Assert.Multiple(() =>
        {
            Assert.That(isolated.IsIsolated, Is.True);
            Assert.That(isolated.ValidateArguments().IsValid, Is.True);
            Assert.That(isolated.CreateStorage(), Is.InstanceOf<InMemoryStorage>());
            Assert.That(nonIsolated.IsIsolated, Is.False);
            Assert.That(nonIsolated.ValidateArguments().IsValid, Is.True);
            Assert.That(provider.GetRequiredService<IAcceptanceContext>().IsIsolated, Is.True);
        });
    }

    /// <summary>验证 GodotTopDownCamera2D 纯数学辅助方法（缩放下限、边界夹取、边缘滚动）。</summary>
    [Test]
    public void GodotTopDownCamera2D_MathHelpers_Should_ComputeExpectedBoundsAndVectors()
    {
        var minSmall = GodotTopDownCamera2D.ComputeMinZoomForExtent(2048f);
        var minLarge = GodotTopDownCamera2D.ComputeMinZoomForExtent(8192f);
        var clamped = GodotTopDownCamera2D.ClampPosition(new Vector2(2000f, -500f), new Rect2(0f, 0f, 1000f, 800f), paddingPx: 100f);
        var leftEdge = GodotTopDownCamera2D.ComputeEdgePanVector(new Vector2(5f, 360f), new Vector2(1280f, 720f), marginPx: 20f);
        var center = GodotTopDownCamera2D.ComputeEdgePanVector(new Vector2(640f, 360f), new Vector2(1280f, 720f), marginPx: 20f);

        Assert.Multiple(() =>
        {
            Assert.That(minSmall, Is.EqualTo(0.50f).Within(0.001f));
            Assert.That(minLarge, Is.EqualTo(0.25f).Within(0.001f));
            Assert.That(clamped, Is.EqualTo(new Vector2(1100f, -100f)));
            Assert.That(leftEdge.X, Is.LessThan(0f));
            Assert.That(leftEdge.Y, Is.EqualTo(0f));
            Assert.That(center, Is.EqualTo(Vector2.Zero));
        });
    }

    /// <summary>验证 GodotLocaleFontStack 语言回退顺序解析与 GodotTextScaleCoordinator 档位切换。</summary>
    [Test]
    public void TypographyHelpers_Should_ResolveLocaleOrderAndScalePresets()
    {
        var defaultOrder = (string[])["latin.ttf", "cjk.otf"];
        var overrides = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            ["zh"] = ["cjk.otf", "latin.ttf"],
        };

        var zhOrder = GodotLocaleFontStack.ResolveFallbackOrder("zh_CN", defaultOrder, overrides);
        var enOrder = GodotLocaleFontStack.ResolveFallbackOrder("en-US", defaultOrder, overrides);

        var coordinator = new GodotTextScaleCoordinator<TestFontRole, TestTextPreset>(
            TestTextPreset.Standard,
            TestFontRole.Body,
            static (role, preset) => (role == TestFontRole.Heading ? 22 : 16) + (preset == TestTextPreset.Large ? 4 : 0));
        var changedCount = 0;
        coordinator.TextSizeChanged += (_, _) => changedCount++;
        coordinator.SetPreset(TestTextPreset.Large, applyToSceneTree: false);

        Assert.Multiple(() =>
        {
            Assert.That(zhOrder[0], Is.EqualTo("cjk.otf"));
            Assert.That(enOrder[0], Is.EqualTo("latin.ttf"));
            Assert.That(coordinator.ResolveSize(TestFontRole.Heading), Is.EqualTo(26));
            Assert.That(changedCount, Is.EqualTo(1));
        });
    }

    private enum TestFontRole
    {
        Body,
        Heading,
    }

    private enum TestTextPreset
    {
        Standard,
        Large,
    }

    private sealed class StubMusicSink : IAudioMusicVoiceSink
    {
        public string?[] ActiveTracks { get; } = new string?[2];
        public float[] Volumes { get; } = [-72f, -72f];
        public void StartVoice(int slot, string trackId, float initialVolumeDb)
        {
            ActiveTracks[slot] = trackId;
            Volumes[slot] = initialVolumeDb;
        }

        public void SetVoiceVolumeDb(int slot, float volumeDb) => Volumes[slot] = volumeDb;

        public void StopVoice(int slot)
        {
            ActiveTracks[slot] = null;
            Volumes[slot] = -72f;
        }
    }

    private sealed class StubDisplayBackend : IGodotDisplayBackend
    {
        public DisplayServer.WindowMode Mode { get; set; } = DisplayServer.WindowMode.Windowed;
        public DisplayServer.VSyncMode VsyncMode { get; set; } = DisplayServer.VSyncMode.Enabled;
        public Vector2I Size { get; set; } = new(1280, 720);
        public Vector2I Position { get; set; } = new(100, 100);
        public int MaxFps
        {
            get; set;
        }
        public float ScaleFactor { get; set; } = 1f;
        public bool IsHeadless() => false;
        public bool IsEmbeddedWindow() => false;
        public int GetScreenCount() => 1;
        public int GetCurrentScreen() => 0;
        public int GetPrimaryScreen() => 0;
        public Rect2I GetScreenUsableRect(int screen) => new(0, 0, 1920, 1080);
        public DisplayServer.WindowMode GetWindowMode() => Mode;
        public void SetWindowMode(DisplayServer.WindowMode mode) => Mode = mode;
        public bool GetWindowBorderless() => false;
        public void SetWindowBorderless(bool borderless)
        {
        }
        public Vector2I GetWindowSize() => Size;
        public void SetWindowSize(Vector2I size) => Size = size;
        public Vector2I GetWindowPosition() => Position;
        public void SetWindowPosition(Vector2I position) => Position = position;
        public void SetVsyncMode(DisplayServer.VSyncMode mode) => VsyncMode = mode;
        public void SetMaxFps(int maxFps) => MaxFps = maxFps;
        public Vector2I GetScaleTargetSize() => Size;
        public float GetContentScaleFactor() => ScaleFactor;
        public void SetContentScaleFactor(float factor) => ScaleFactor = factor;
    }
}
