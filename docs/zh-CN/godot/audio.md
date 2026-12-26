---
title: "Godot 音频服务与程序化音效"
description: "在 Godot 4.8 .NET 中配置分组声道池、多变体清单银行、纯托管分层 DSP 合成、2D 空间衰减与自适应反馈密度。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Gameplay.Common"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotAudioService", "AudioCueCatalog", "ProceduralPcmSynth", "AudioSpatialCalculator", "IAudioCuePlayer", "FeedbackDensityGovernor", "AudioBusEffectState", "GodotAudioBusEffectsController", "AudioPlaybackTelemetry"]
difficulty: "intermediate"
---

# Godot 音频服务与程序化音效 {#overview}

`GFramework.Godot.Audio` 提供可直接挂载到 Godot 场景树的运行期音频服务，并把纯托管规则调度与薄 Godot 节点播放分离：

- **分组声道池（`AudioVoicePool`）**：按声道组（默认 `Combat` / `Interface` / `Priority`）隔离并发槽，支持单音效冷却、同音效并发上限、优先级抢占与确定性音高/分贝抖动。
- **多变体清单银行（`AudioCueCatalog`）**：加载 `audio_manifest.json` 声明每个语义标识的变体资源路径与默认播放策略，自动执行无连续重复洗牌轮选；如需在音频文件缺失时回退程序化合成，请在 C# 中为 `AudioCueDefinition.FallbackRecipe` 赋值并通过 `RegisterCueDefinition` 显式注册（程序化回退在注册阶段完成合成，而非首次播放时懒合成）。
- **纯托管分层 DSP（`ProceduralPcmSynth`）**：支持 PolyBLEP 振荡器、FM、带滤波噪声、模态敲击共振体与 Karplus-Strong 拨弦叠加，可在无 Godot 运行时的单元测试中直接验证，并通过 `ProceduralAudio.SynthesizeRecipe` 封装为 `AudioStreamWav`。
- **2D 空间衰减与引擎无关契约**：`AudioSpatialCalculator` 将声源与听者坐标换算为距离分贝偏移与声像，`GodotAudioService` 同时实现 `IAudioCuePlayer`，便于纯 C# 玩法层触发语义化音效。
- **总线效果、声道组淡出与运行期遥测**：`AudioBusEffectState` 与 `GodotAudioBusEffectsController` 提供低通滤波平滑闷音过渡（常规态自动旁路）；`GodotAudioService` 新增 `LoadAudioManifestFromPath`、`FadeOutVoiceGroup`、接受 `AudioCueOptions` 的 `PlayCueAt` 重载以及 `Telemetry`（`AudioPlaybackTelemetry` / `AudioPlaybackTelemetrySnapshot`），便于监控准入/拒绝数与各声道组峰值活跃声道。
- **UI 按钮音效自动绑定（`GodotUiAudioBinder`）**：幂等为 UI 子树下的 `BaseButton` 绑定鼠标悬停（`MouseEntered`）、键盘/手柄焦点进入（`FocusEntered`，通过 `GodotUiAudioOptions.FocusCueId`、`FocusMinIntervalMsec` 与 `EnableFocusAudio` 配置）、点击（`Pressed`）及禁用按钮点击提示音。

## 清单驱动的多变体注册

准备标准 `audio_manifest.json`（`schemaVersion: 1`）：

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

在 `GodotAudioService` 子类的 `OnAudioReady()` 中加载清单并按需播放：

```csharp
using GFramework.Godot.Audio;
using Godot;

public partial class GameAudioHost : GodotAudioService
{
    protected override void OnAudioReady()
    {
        if (FileAccess.FileExists("res://assets/audio/audio_manifest.json"))
        {
            var json = FileAccess.GetFileAsString("res://assets/audio/audio_manifest.json");
            LoadAudioManifest(json);
        }
    }

    public void PlaySpatialImpact(Vector2 worldPos, Vector2 cameraCenter)
    {
        PlayCueAt("WeaponFire", worldPos, cameraCenter);
    }
}
```

## 纯托管分层程序化合成

当某些音效需要纯代码合成或作为缺失资源回退时，可构造 `ProceduralSfxRecipe`：

```csharp
using GFramework.Godot.Audio;

var recipe = new ProceduralSfxRecipe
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

var audio = new ProceduralAudio(24000);
using var wav = audio.SynthesizeRecipe(recipe);
```

## 与自适应反馈密度联动

高并发战斗场景可结合 `GFramework.Gameplay.Common.Feedback.FeedbackDensityGovernor` 动态拉长非关键音效冷却并温和压低增益：

```csharp
using GFramework.Gameplay.Common.Feedback;

var governor = new FeedbackDensityGovernor();
governor.RecordEvents(visibleEventCount);
governor.Step(delta, visibleEntityCount);

var interval = governor.ComputeAudioIntervalMsec(baseIntervalMsec: 50, maxAddedMsec: 140);
var gainOffset = governor.ComputeGainAttenuationDb(maxAttenuationDb: 6f);
audioService.PlayCue("WeaponFire", gainDbOffset: gainOffset, minIntervalOverride: interval);
```

## 相关主题

- [应用 Godot 设置与本地化](./setting.md)：了解 `GodotAudioSettings`、`AudioBusMap` 与失焦自动静音。
- [Godot 宿主装配](./architecture.md)：了解主线程亲和性与服务关闭顺序。
