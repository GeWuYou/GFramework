---
title: "Godot Audio Service & Procedural SFX"
description: "Configure grouped voice pools, multi-variant manifest catalogs, pure-managed layered DSP synthesis, 2D spatial attenuation, and adaptive feedback density in Godot 4.8 .NET."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Gameplay.Common"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotAudioService", "AudioCueCatalog", "ProceduralPcmSynth", "AudioSpatialCalculator", "IAudioCuePlayer", "FeedbackDensityGovernor", "AudioBusEffectState", "GodotAudioBusEffectsController", "AudioPlaybackTelemetry"]
difficulty: "intermediate"
---

# Godot Audio Service & Procedural SFX {#overview}

`GFramework.Godot.Audio` provides a scene-tree-ready audio service that separates deterministic pure-managed scheduling from thin Godot `AudioStreamPlayer` playback:

- **Grouped voice pooling (`AudioVoicePool`)**: Isolates voice groups (`Combat`, `Interface`, `Priority` by default) with per-cue cooldowns, per-cue concurrency caps, priority preemption, and deterministic pitch/gain jitter.
- **Manifest-driven multi-variant catalog (`AudioCueCatalog`)**: Parses `audio_manifest.json` for variant paths and default playback policies, and selects variants without consecutive repeats. When procedural fallback is needed for missing files, assign `AudioCueDefinition.FallbackRecipe` in C# and register it via `RegisterCueDefinition` (fallback synthesis runs during registration, not on first play).
- **Pure-managed layered DSP (`ProceduralPcmSynth`)**: Synthesizes PolyBLEP oscillators, FM, filtered noise, modal struck resonators, and Karplus-Strong plucks with zero Godot dependency so waveforms can be unit-tested directly and wrapped via `ProceduralAudio.SynthesizeRecipe`.
- **2D spatial attenuation & engine-agnostic contract**: `AudioSpatialCalculator` computes distance gain attenuation and stereo pan, while `GodotAudioService` implements `IAudioCuePlayer` so pure C# gameplay code can trigger semantic cue IDs without referencing Godot types.
- **Bus effects, voice-group fadeout & telemetry**: `AudioBusEffectState` and `GodotAudioBusEffectsController` drive smooth low-pass muffling transitions (automatically bypassed when open); `GodotAudioService` adds `LoadAudioManifestFromPath`, `FadeOutVoiceGroup`, an `AudioCueOptions`-based `PlayCueAt` overload, and `Telemetry` (`AudioPlaybackTelemetry` / `AudioPlaybackTelemetrySnapshot`) for admission/rejection counts and per-group peak active voices.
- **UI button audio binding (`GodotUiAudioBinder`)**: Idempotently wires hover (`MouseEntered`), keyboard/gamepad focus (`FocusEntered`, controlled via `GodotUiAudioOptions.FocusCueId`, `FocusMinIntervalMsec`, and `EnableFocusAudio`), click (`Pressed`), and disabled-click feedback across UI subtrees.

## Manifest-Driven Multi-Variant Registration

Define cues in `audio_manifest.json` (`schemaVersion: 1`):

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

Load the manifest inside `GodotAudioService.OnAudioReady()` and play cues spatially:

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

## Pure-Managed Layered Synthesis

Construct a `ProceduralSfxRecipe` for deterministic code-driven sounds or missing-file fallbacks:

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

## Adaptive Feedback Density

Combine `GFramework.Gameplay.Common.Feedback.FeedbackDensityGovernor` with `GodotAudioService` to extend cooldowns and gently attenuate gain during intense combat spikes:

```csharp
using GFramework.Gameplay.Common.Feedback;

var governor = new FeedbackDensityGovernor();
governor.RecordEvents(visibleEventCount);
governor.Step(delta, visibleEntityCount);

var interval = governor.ComputeAudioIntervalMsec(baseIntervalMsec: 50, maxAddedMsec: 140);
var gainOffset = governor.ComputeGainAttenuationDb(maxAttenuationDb: 6f);
audioService.PlayCue("WeaponFire", gainDbOffset: gainOffset, minIntervalOverride: interval);
```

## Related Topics

- [Apply Godot Settings & Localization](./setting.md): `GodotAudioSettings`, `AudioBusMap`, and mute-when-unfocused behavior.
- [Compose a Godot Host](./architecture.md): Main-thread affinity and service shutdown ordering.
