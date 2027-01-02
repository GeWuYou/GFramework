---
title: "Godot 音频服务与程序化音效"
description: "用 GodotAudioService 管理分组声道池、多变体清单、程序化 SFX 与 2D 空间衰减，配合 GodotUiAudioBinder 自动绑定按钮悬停/焦点/点击音效并与 GodotAudioSettings 联动。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Gameplay.Common"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotAudioService", "GodotAudioServiceOptions", "AudioCueCatalog", "AudioAmbientChannelManager", "AudioCueFrameDeduplicator", "AudioPlaybackHistoryBuffer", "BgmSeekMode", "AudioSpatialCalculator", "Spatial2DPoolMode", "AudioTrackGainMode", "ProceduralAudio", "ProceduralPcmSynth", "GodotUiAudioBinder", "GodotUiAudioOptions", "GodotAudioSettings", "AudioBusMap", "GodotAudioBusEffectsController", "FeedbackDensityGovernor"]
difficulty: "intermediate"
---

# Godot 音频服务与程序化音效 {#overview}

在动作或策略游戏里，只要屏幕上同时炸开十发子弹，或者玩家快速划过一排技能按钮，裸写 `AudioStreamPlayer` 很快就会暴露三个经典问题：同一种打击音在同一帧叠加炸响（削波失真）、按钮悬停和手柄切焦点各写一套信号导致重复发声或漏配、测试环境和无头 CI 里因为没有声卡反复报错。

`GFramework.Godot.Audio` 把“策略决策”（声道配额、限流冷却、变体洗牌、优先级抢占、空间衰减）留在纯 C# 内核，把 Godot 侧收敛成一个薄的 `GodotAudioService` 节点，再配合 `GodotUiAudioBinder` 与 `GodotAudioSettings`，一次解决战斗高并发音效、UI 交互反馈、BGM 交叉淡入淡出和玩家音量设置。

## 何时使用与何时不要使用 {#when-to-use}

- **适合使用**：需要并发限流与多变体防重复的战斗/交互 SFX、全屏 UI 按钮统一配音（含键鼠悬停与手柄/键盘焦点切换）、需要等功率交叉淡入淡出（Crossfade）的 BGM/环境音、希望在无头冒烟测试中验证“音效确实被准入触发”的正式项目。
- **不要过度使用**：只有一个静态背景音的小原型，或者强依赖 Godot 3D 物理遮挡/混响区域（`AudioStreamPlayer3D` + `Area3D` 混响总线）的 3D 空间声景——后者应直接使用引擎原生 3D 节点，只把 UI 与全局 2D 提示音交给 `GodotAudioService`。

```mermaid
flowchart LR
    Caller["玩法层 (IAudioCuePlayer) / UI (GodotUiAudioBinder)"] --> Catalog["AudioCueCatalog (多变体无连重洗牌)"]
    Catalog --> Pool["AudioVoicePool (分组限流 + 优先级抢占 + 抖动)"]
    Pool --> Gate{"IsPlaybackSuppressed / IsMuted?"}
    Gate -- 否 --> Player["AudioStreamPlayer / AudioStreamPlayer2D 池"]
    Gate -- 是 --> Telemetry["Telemetry & CueAdmitted 事件 (无头可测)"]
    Player --> Bus["Godot AudioServer 总线 (Master / Music / SFX / UI / Ambient)"]
    Settings["GodotAudioSettings + AudioBusMap"] --> Bus
```

## 装配音频服务与声道组配置 {#service-setup}

`GodotAudioService` 默认创建三组隔离的声道槽：`Combat`（8 路 → `SFX`）、`Interface`（2 路 → `UI`）与 `Priority`（2 路 → `SFX`），外加 2 路用于等功率交叉淡入淡出的 BGM 播放器和 1 路环境底噪播放器。你可以直接通过 `GodotAudioServiceOptions` 调整配额、总线名，或开启内置的 2D 立体声空间池（`EnableSpatial2DPool`）：

```csharp
using GFramework.Godot.Audio;
using Godot;

public partial class GameAudioHost : GodotAudioService
{
    public GameAudioHost()
        : base(new GodotAudioServiceOptions
        {
            VoiceGroups =
            [
                new AudioVoiceGroupConfig(AudioVoiceGroups.Combat, 10, "SFX"),
                new AudioVoiceGroupConfig(AudioVoiceGroups.Interface, 3, "UI"),
                new AudioVoiceGroupConfig(AudioVoiceGroups.Priority, 2, "SFX"),
            ],
            MasterBusName = "Master",
            MusicBusName = "Music",
            AmbientBusName = "Ambient",
            EnableSpatial2DPool = true,
            Spatial2DPoolSize = 8,
            Spatial2DBusName = "SFX",
            Spatial2DMaxDistance = 1800f,
        })
    {
    }

    protected override void OnAudioReady()
    {
        LoadAudioManifestFromPath("res://assets/audio/audio_manifest.json");
        TryLoadBgm("battle_theme", enableLoop: true, "res://assets/audio/bgm/battle.ogg");
        TryLoadAmbient("wind_loop", enableLoop: true, "res://assets/audio/ambient/wind.ogg");
    }

    public void PlayHitAt(Vector2 worldPos, Vector2 cameraCenter)
    {
        PlayCueAt("WeaponFire", worldPos, cameraCenter);
    }
}
```

::: tip 把配置修改留在 `_Ready()` 之前
如果你通过场景实例化 `GodotAudioService` 而非调用带参构造函数，请在节点进入场景树前调用 `ConfigureOptions(options)`。节点进入 `_Ready()` 创建完声道池后再次调用 `ConfigureOptions` 会抛出 `InvalidOperationException`。
:::

### 清单驱动的多变体音效库 {#manifest-catalog}

与其在代码里硬编码几十个 `.wav` 路径，不如维护一份 `audio_manifest.json`（`schemaVersion: 1`），由 `LoadAudioManifestFromPath` 或 `LoadAudioManifest` 一次加载并注册到 `AudioCueCatalog`：

```json
{
  "schemaVersion": 1,
  "sampleRate": 24000,
  "cues": [
    {
      "cueId": "WeaponFire",
      "category": "impact",
      "loop": false,
      "variants": [
        "res://assets/audio/sfx/WeaponFire.wav",
        "res://assets/audio/sfx/WeaponFire_2.wav",
        "res://assets/audio/sfx/WeaponFire_3.wav"
      ],
      "voiceGroup": "Combat",
      "priority": 1,
      "minIntervalMsec": 55,
      "maxConcurrentSameCue": 3,
      "gainDb": -2.0,
      "pitchJitter": 0.05,
      "volumeJitterDb": 1.0,
      "bus": "SFX"
    }
  ]
}
```

- 播放时直接调用 `PlayCue("WeaponFire")`（或通过引擎无关接口 `IAudioCuePlayer.PlaySfx("WeaponFire", options)`），系统会自动执行无连续重复洗牌、音高/音量抖动与限流。
- 切场或跳过过场时，可调用 `FadeOutVoiceGroup(AudioVoiceGroups.Combat, fadeSeconds: 0.25f)` 平滑淡出仍在响的声道组（含匹配的 2D 空间声道），避免突然截断产生爆音。
- 切换 BGM 支持 `SetBgm("boss_theme", targetGainDb: -2f, fadeSeconds: 0.8f)` 默认等功率交叉淡入淡出，也支持 `BgmTransitionMode.FadeOutGapFadeIn` 三拍式“淡出 → 留白 → 淡入”过渡；同拍速战斗变奏或避免反复听前奏时，可通过 `SetBgm("combat_theme", BgmSeekMode.MatchActivePhase, fadeSeconds: 0.6f)` 指定相位对齐、`BgmSeekMode.TrackMidpoint` 中点切入或显式 `seekSeconds`。
- **同帧去重、多声道环境音与播放遥测**：通过 `AudioCueFrameDeduplicator` 合并同一帧内重复触发的同类音效，通过 `AudioAmbientChannelManager`（`AudioTrackGainMode`）独立混音多轨环境音，通过 `Spatial2DPoolMode` 控制 2D 空间声道策略，并借助 `AudioPlaybackHistoryBuffer`（`AudioPlaybackRecord` 支持可选 `Bus`、`Priority`、`Tag` 元数据，以及 `AudioVoiceDispatchedEventArgs`）在无头测试中断言播放历史。

## 程序化合成与资源回退 {#procedural-sfx}

在早期原型阶段或做 UI 提示音、金属敲击、能量扫频时，你不必等美术音频全量到位。`ProceduralPcmSynth`（纯 C# 可单测）与 `ProceduralAudio` 支持 PolyBLEP 振荡器、FM、带滤波噪声、模态敲击共振体与 Karplus-Strong 拨弦叠加，并能直接输出 `AudioStreamWav`：

```csharp
using GFramework.Godot.Audio;

public static class FallbackSfxFactory
{
    public static ProceduralSfxRecipe CreateMetalPingRecipe() => new()
    {
        DurationSeconds = 0.16f,
        PeakCeiling = 0.82f,
        Layers =
        [
            new ProceduralSfxLayer
            {
                Waveform = ProceduralWaveform.Modal,
                Gain = 0.7f,
                ModalPartials =
                [
                    new ModalPartial(1180f, 1.0f, 0.03f, 80f),
                    new ModalPartial(2420f, 0.45f, 0.018f),
                ],
            },
        ],
    };

    public static void RegisterWithFallback(GodotAudioService audio)
    {
        // 若磁盘资源缺失，在注册阶段一次性合成回退流（不会在首次战斗帧临时卡顿）
        audio.RegisterCueDefinition(new AudioCueDefinition
        {
            CueId = "ui.confirm",
            VoiceGroup = AudioVoiceGroups.Interface,
            VariantPaths = ["res://assets/audio/ui/confirm.wav"],
            FallbackRecipe = CreateMetalPingRecipe(),
        });
    }
}
```

也可以直接通过 `new ProceduralAudio(24000).SynthesizeRecipe(recipe, loop: false)`（或快捷方法 `CreateToneSequence`、`CreateSweep`、`CreateBurst`、`SynthesizeChord`、`EncodeWav(samples, loop)`）生成 PCM16 `AudioStreamWav`；当任意 `ProceduralSfxLayer.Pan` 非零时，`SynthesizeRecipe` 会自动按等功率声像律渲染立体声流，再用 `audio.RegisterSfx("ui.confirm", wav)` 注册。

## 自动绑定 UI 按钮与焦点音效 {#ui-audio}

手动给每个按钮连 `MouseEntered`、`FocusEntered`、`Pressed` 既繁琐又容易漏掉手柄导航。`GodotUiAudioBinder` 会幂等地遍历整棵 UI 子树，为所有 `BaseButton` 统一接上悬停、**键盘/手柄焦点进入（`FocusEntered`）**与点击音效，同时支持禁用按钮点击提示音：

```csharp
using GFramework.Godot.Audio;
using Godot;

public partial class PauseMenuView : Control
{
    private GodotAudioService _audio = null!;

    private static readonly GodotUiAudioOptions UiAudioOptions = new()
    {
        HoverCueId = "ui.hover",
        FocusCueId = "ui.focus",
        EnableFocusAudio = true,
        ClickCueId = "ui.click",
        DisabledClickCueId = "ui.disabled",
        VoiceGroup = AudioVoiceGroups.Interface,
        HoverMinIntervalMsec = 70,
        FocusMinIntervalMsec = 70,
        ClickMinIntervalMsec = 45,
        DisabledClickMinIntervalMsec = 120,
    };

    public void BindAudio(GodotAudioService audio, Button confirmButton)
    {
        _audio = audio;

        // 为关键确认按钮指定专属点击音（会自动打标，防止后续 AttachTree 重复播放默认点击音）
        GodotUiAudioBinder.AttachButton(confirmButton, audio, clickCueId: "ui.confirm", UiAudioOptions);

        // 幂等绑定整个面板其余 BaseButton 的悬停、焦点与默认点击音
        GodotUiAudioBinder.AttachTree(this, audio, UiAudioOptions);
    }

    public override void _Input(InputEvent @event)
    {
        // 可选：玩家点击禁用按钮时播放轻微提示音，明确告知“当前不可点”
        GodotUiAudioBinder.TryHandleDisabledButtonClick(@event, GetViewport(), _audio, UiAudioOptions);
    }
}
```

::: tip 独立处理按键声音的按钮
如果某个按钮已经在业务脚本里自行播放了专属音效，先调用 `GodotUiAudioBinder.MarkCustomClick(button, options)` 再执行 `AttachTree`，就能保留它的悬停和焦点音效，同时避免叠加两声点击音。关于焦点恢复与手柄输入桥接，详见 [UI 输入与组件](./ui-components.md#input-bridge)。
:::

## 与总线音量设置、低通闷音及拥挤度联动 {#settings-and-mixing}

### 联动 `GodotAudioSettings` 与 `AudioBusMap` {#bus-settings}

玩家的音量滑块与“窗口失焦自动静音”应交给 `GodotAudioSettings` 统一写到 Godot `AudioServer`，让 `GodotAudioService` 的总线名与 `AudioBusMap` 保持完全对齐（默认 `Master`、`Music`、`SFX`、`UI`、`Ambient`，静音底噪统一为 `SilentDb = -72f`）。只需在 `AudioBusMap` 中声明一次总线路由，即可通过 `GodotAudioServiceOptions.FromBusMap(busMap)`（或 `busMap.ToAudioServiceOptions()`）直接生成对应的音频服务选项：

```csharp
using GFramework.Game.Abstractions.Setting;
using GFramework.Godot.Audio;
using GFramework.Godot.Setting;
using GFramework.Godot.Setting.Data;

public static class AudioSettingsSetup
{
    public static (GodotAudioSettings Settings, GodotAudioServiceOptions ServiceOptions) CreateAudioSetup(ISettingsModel settingsModel)
    {
        var busMap = new AudioBusMap
        {
            Master = "Master",
            Bgm = "Music",
            Sfx = "SFX",
            Ui = "UI",
            Ambient = "Ambient",
            ManageAmbientBus = true,
            SilentDb = -72f,
        };

        // 窗口焦点变化时在宿主 _Notification 中调用 settings.SetWindowFocused(focused)
        return (new GodotAudioSettings(settingsModel, busMap), busMap.ToAudioServiceOptions());
    }
}
```

更多与设置模型持久化、按节重置相关的接入方式见 [应用 Godot 设置与本地化](./setting.md)。

### 失焦挂起、流保活看门狗、总线效果与自适应反馈密度 {#effects-and-density}

- **失焦挂起与活跃流保活（`GodotAudioService`）**：窗口失焦或后台挂起时调用 `audio.SetPlaybackSuspended(true)` 会统一暂停当前与新派发的全部播放器（`StreamPaused`）并保留音轨进度；音频设备切换导致循环 BGM/环境音意外停播时，可调用 `audio.EnsureActiveStreamsAlive()` 或在 `GodotAudioServiceOptions.StreamLivenessWatchdogIntervalSeconds` 配置自动巡检周期。派生子类还可直接读取受保护的 `AmbientPlayer` 与 `BgmPlayers`。
- **低通闷音、增益闪避与 6 段均衡器（`GodotAudioBusEffectsController`）**：除 `SetMuffled(true)` 驱动 `AudioEffectLowPassFilter` 外，还支持 `SetDucking` / `SetDucked` 驱动 `AudioEffectAmplify`（如语音播报时平滑压低音乐），以及 `SetEqBandGainDb` / `SetEq6GainsDb` / `ResetEq6` 驱动 `AudioEffectEQ6`。非 `immediate: true` 模式下需在宿主 `_Process` 中每帧调用 `busEffects.Update((float)delta)` 推进平滑过渡；全部效果器均按需惰性绑定并在回归平直态后自动旁路，零额外开销。
- **高密战斗自调节（`FeedbackDensityGovernor`）**：当屏幕里同时有大量受击事件时，结合 `GFramework.Gameplay.Common.Feedback.FeedbackDensityGovernor` 动态拉长冷却并压低非关键音效增益：

```csharp
using GFramework.Gameplay.Common.Feedback;
using GFramework.Godot.Audio;

public sealed class CombatAudioThrottle
{
    private readonly FeedbackDensityGovernor _governor = new();

    public void OnCombatFrame(
        GodotAudioService audio,
        double delta,
        int visibleEvents,
        int visibleEntities,
        bool fired)
    {
        _governor.RecordEvents(visibleEvents);
        _governor.Step(delta, visibleEntities);

        if (!fired)
        {
            return;
        }

        var interval = _governor.ComputeAudioIntervalMsec(baseIntervalMsec: 50, maxAddedMsec: 140);
        var gainOffset = _governor.ComputeGainAttenuationDb(maxAttenuationDb: 6f);
        audio.PlayCue("WeaponFire", gainDbOffset: gainOffset, minIntervalOverride: interval);
    }
}
```

### 缩放感知 2D 空间音效、Dummy 驱动探测与安全试听 {#zoom-and-preview}

- **缩放感知 2D 衰减（`AudioSpatialCalculator` 与 `PlayCueAt`）**：将实时 2D 相机缩放倍率传入 `AudioSpatialCalculator.Compute(srcX, srcY, listenerX, listenerY, cameraZoom, options)`（稳态零托管堆分配）或 `audio.PlayCueAt(cueId, worldPos, listenerPos, cameraZoom, spatialOptions, cueOptions)`，相机拉远时自动按 `1 / cameraZoom` 扩展有效听距与立体声声像半宽，避免屏幕内战况被过早剔除。
- **Dummy 虚拟驱动探测与设置滑块试听（`IsDummyAudioDriver` / `TryPlayPreview`）**：通过 `audio.IsDummyAudioDriver`（纯托管辅助 `GodotAudioService.IsDummyDriverName(driverName)`）识别 `--audio-driver Dummy` 无头环境；在设置页音量滑块拖动时调用 `audio.TryPlayPreview("ui.click", busOverride: "SFX", minIntervalMsec: 120)`，自动限流防爆音、在历史记录打上 `"preview"` 标签并在未初始化或 Dummy 驱动下静默降级不抛异常。

## 常见踩坑 {#pitfalls}

1. **Godot 默认总线布局里缺少 `Music` / `SFX` / `UI` 总线**：如果项目未在 Godot Audio 面板建立对应总线，`GodotAudioService` 会安全回退到 `Master`，而 `GodotAudioSettings` 会输出缺失总线警告。上线前务必让 `default_bus_layout.tres`、`GodotAudioServiceOptions` 与 `AudioBusMap` 的总线名完全一致。
2. **同时对同一棵树反复绑自定义点击信号却没打标**：先 `AttachTree` 后又给某按钮手动 `Pressed += ...` 会导致点击响两声。正确顺序是先用 `AttachButton(btn, audio, "custom.cue")` 或 `MarkCustomClick(btn)`，再调用 `AttachTree`。
3. **在 `PlayCueAt` 期待左右立体声声像，却忘了开启 `EnableSpatial2DPool`**：`EnableSpatial2DPool` 默认是 `false`（仅计算距离分贝衰减，并通过 `CueAdmitted` / `OnVoiceDispatched` 透传 `Pan`）。需要开箱即用的 2D 左右声像时，在 `GodotAudioServiceOptions` 中显式设置 `EnableSpatial2DPool = true`。
4. **把 `GodotAudioService.ProcessMode` 改成了 `Pausable`**：`GodotAudioService` 在 `_Ready()` 中默认将 `Inherit` 节点设为 `Always`，以确保游戏暂停时 UI 音效、BGM 淡变与声道组淡出依然流畅。若手动覆写为 `Pausable`，暂停菜单的音效和淡变会一起冻结。

## 下一步 {#next-steps}

<NextStepCards :columns="2" :items='[
  { "title": "应用 Godot 设置与本地化", "description": "将 AudioSettings、失焦自动静音与设置持久化完整接到 GodotAudioSettings。", "href": "/godot/setting", "badge": "设置联动" },
  { "title": "UI 输入与组件", "description": "搭配 GodotUiInputBridge 焦点恢复，让键鼠与手柄切换都有清脆的焦点音效。", "href": "/godot/ui-components", "badge": "UI 交互" },
  { "title": "Godot 视觉特效与打击感编排", "description": "用 ActTimelinePlayer 与 CombatFeelCoordinator 把音效节拍、顿帧与震屏统一编排。", "href": "/godot/vfx", "badge": "打击感" },
  { "title": "Godot 宿主装配", "description": "确认音频服务在宿主停机前的 Shutdown() 与主线程生命周期顺序。", "href": "/godot/architecture", "badge": "宿主" }
]' />
