---
title: "Godot Audio Service & Procedural SFX"
description: "Manage grouped voice pools, multi-variant manifests, procedural SFX, and 2D spatial attenuation with GodotAudioService, bind UI hover/focus/click audio via GodotUiAudioBinder, and sync volumes through GodotAudioSettings."
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game.Abstractions", "GeWuYou.GFramework.Gameplay.Common"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotAudioService", "GodotAudioServiceOptions", "AudioCueCatalog", "AudioAmbientChannelManager", "AudioCueFrameDeduplicator", "AudioPlaybackHistoryBuffer", "BgmSeekMode", "AudioSpatialCalculator", "Spatial2DPoolMode", "AudioTrackGainMode", "ProceduralAudio", "ProceduralPcmSynth", "GodotUiAudioBinder", "GodotUiAudioOptions", "GodotAudioSettings", "AudioBusMap", "GodotAudioBusEffectsController", "FeedbackDensityGovernor"]
difficulty: "intermediate"
---

# Godot Audio Service & Procedural SFX {#overview}

The moment ten projectiles detonate on the same frame—or a player sweeps across a row of skill buttons—raw `AudioStreamPlayer` calls hit three classic game-audio walls: identical impacts stack into harsh clipping, mouse hover and gamepad focus drift out of sync or fire duplicate clicks, and headless CI runs complain because there is no audio device.

`GFramework.Godot.Audio` keeps policy decisions (voice quotas, cooldown throttling, non-repeating variant shuffling, priority stealing, and spatial attenuation) in pure C# while keeping Godot playback inside a thin `GodotAudioService` node. Paired with `GodotUiAudioBinder` and `GodotAudioSettings`, it handles dense combat audio, UI feedback, equal-power BGM crossfades, and player volume sliders cleanly.

## When to use—and when not to {#when-to-use}

- **Use it when**: you need throttled, non-repeating combat or interaction SFX, consistent UI audio across mouse hover and keyboard/gamepad focus, equal-power BGM/ambient crossfades, or headless smoke tests that verify cues were admitted.
- **Skip it when**: you only play one static track in a tiny jam prototype, or you rely heavily on native 3D acoustic occlusion and reverb areas (`AudioStreamPlayer3D` + `Area3D` reverb buses)—use Godot's native 3D audio nodes for 3D world acoustics and keep `GodotAudioService` for UI and global 2D cues.

```mermaid
flowchart LR
    Caller["Gameplay (IAudioCuePlayer) / UI (GodotUiAudioBinder)"] --> Catalog["AudioCueCatalog (Non-Repeating Variant Shuffle)"]
    Catalog --> Pool["AudioVoicePool (Group Throttling + Priority + Jitter)"]
    Pool --> Gate{"IsPlaybackSuppressed / IsMuted?"}
    Gate -- No --> Player["AudioStreamPlayer / AudioStreamPlayer2D Pool"]
    Gate -- Yes --> Telemetry["Telemetry & CueAdmitted Events (Headless-Testable)"]
    Player --> Bus["Godot AudioServer Buses (Master / Music / SFX / UI / Ambient)"]
    Settings["GodotAudioSettings + AudioBusMap"] --> Bus
```

## Configure the audio service & voice groups {#service-setup}

By default, `GodotAudioService` allocates three isolated voice groups—`Combat` (8 voices → `SFX`), `Interface` (2 voices → `UI`), and `Priority` (2 voices → `SFX`)—plus two BGM voices for equal-power crossfading and an ambient bed player. Customize quotas, bus names, or enable the built-in `AudioStreamPlayer2D` stereo panning pool (`EnableSpatial2DPool`) via `GodotAudioServiceOptions`:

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

::: tip Configure options before `_Ready()`
If you instantiate `GodotAudioService` from a scene rather than passing options to the constructor, call `ConfigureOptions(options)` before the node enters the tree. Calling it after `_Ready()` has built the pools throws `InvalidOperationException`.
:::

### Manifest-driven multi-variant catalog {#manifest-catalog}

Instead of hardcoding dozens of `.wav` paths in C#, declare them in `audio_manifest.json` (`schemaVersion: 1`) and load them via `LoadAudioManifestFromPath` or `LoadAudioManifest` into `AudioCueCatalog`:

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

- Trigger cues with `PlayCue("WeaponFire")` (or via the engine-agnostic `IAudioCuePlayer.PlaySfx("WeaponFire", options)`) to get non-repeating variant selection, pitch/volume jitter, and rate limiting automatically.
- On scene transitions or cutscene skips, call `FadeOutVoiceGroup(AudioVoiceGroups.Combat, fadeSeconds: 0.25f)` to smoothly fade out active voices (including matching 2D spatial voices) without hard pops.
- `SetBgm("boss_theme", targetGainDb: -2f, fadeSeconds: 0.8f)` performs an equal-power crossfade by default, or pass `BgmTransitionMode.FadeOutGapFadeIn` for a fade-out → silence gap → fade-in transition. For seamless tempo-matched layers or non-intro re-entries, pass `BgmSeekMode.MatchActivePhase`, `BgmSeekMode.TrackMidpoint`, or an explicit `seekSeconds` via `SetBgm("combat_theme", BgmSeekMode.MatchActivePhase, fadeSeconds: 0.6f)`.
- **Per-frame deduplication, multi-channel ambience & playback telemetry**: Pair `AudioCueFrameDeduplicator` to coalesce simultaneous same-frame triggers, `AudioAmbientChannelManager` (`AudioTrackGainMode`) to layer independent ambient stems, `Spatial2DPoolMode` for 2D pool dispatch policy, and `AudioPlaybackHistoryBuffer` (`AudioPlaybackRecord` with optional `Bus`, `Priority`, and `Tag` metadata, plus `AudioVoiceDispatchedEventArgs`) for deterministic headless telemetry assertions.

## Procedural synthesis & missing-asset fallback {#procedural-sfx}

You do not have to wait for final mastered `.wav` files to get crisp UI clicks, metallic pings, or sweeps. `ProceduralPcmSynth` (pure C#, unit-testable) and `ProceduralAudio` layer PolyBLEP oscillators, FM, filtered noise, modal resonators, and Karplus-Strong plucks directly into an `AudioStreamWav`:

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
        // Synthesizes the fallback once at registration time—never lazily mid-combat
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

You can also synthesize PCM16 `AudioStreamWav` streams directly via `new ProceduralAudio(24000).SynthesizeRecipe(recipe, loop: false)` (or `CreateToneSequence`, `CreateSweep`, `CreateBurst`, `SynthesizeChord`, `EncodeWav(samples, loop)`); when any `ProceduralSfxLayer.Pan` is non-zero, `SynthesizeRecipe` renders constant-power stereo automatically before you register it with `audio.RegisterSfx(...)`.

## Automatic UI button & focus audio (`GodotUiAudioBinder`) {#ui-audio}

Wiring `MouseEntered`, `FocusEntered`, and `Pressed` on every button by hand is tedious and easy to break for gamepad players. `GodotUiAudioBinder` idempotently walks any UI subtree and attaches hover, **keyboard/gamepad focus (`FocusEntered`)**, and click cues to every `BaseButton`, plus optional disabled-button click feedback:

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

        // Assign a dedicated click cue to a key button (auto-marks custom click so AttachTree won't double-fire)
        GodotUiAudioBinder.AttachButton(confirmButton, audio, clickCueId: "ui.confirm", UiAudioOptions);

        // Idempotently bind hover, focus, and default click cues across the rest of the subtree
        GodotUiAudioBinder.AttachTree(this, audio, UiAudioOptions);
    }

    public override void _Input(InputEvent @event)
    {
        // Optional: play subtle feedback when the player clicks a disabled button
        GodotUiAudioBinder.TryHandleDisabledButtonClick(@event, GetViewport(), _audio, UiAudioOptions);
    }
}
```

::: tip Buttons that play their own click sound
If a button script already triggers a custom sound on click, call `GodotUiAudioBinder.MarkCustomClick(button, options)` before `AttachTree`. The button keeps automatic hover and focus audio without playing a second default click. For focus recovery and controller input wiring, see [UI Input & Components](./ui-components.md#input-bridge).
:::

## Bus volume settings, low-pass muffling & feedback density {#settings-and-mixing}

### Syncing volumes with `GodotAudioSettings` & `AudioBusMap` {#bus-settings}

Route player volume sliders and mute-when-unfocused preferences through `GodotAudioSettings` so `AudioServer` stays aligned with `GodotAudioServiceOptions` (`Master`, `Music`, `SFX`, `UI`, `Ambient`, and unified `SilentDb = -72f`). Declare your bus routes once in `AudioBusMap` and derive `GodotAudioServiceOptions` directly via `GodotAudioServiceOptions.FromBusMap(busMap)` (or `busMap.ToAudioServiceOptions()`):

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

        // Forward window focus notifications to settings.SetWindowFocused(focused)
        return (new GodotAudioSettings(settingsModel, busMap), busMap.ToAudioServiceOptions());
    }
}
```

See [Apply Godot Settings & Localization](./setting.md) for settings persistence and per-section reset integration.

### Focus suspension, stream watchdog, bus effects & adaptive combat density {#effects-and-density}

- **Suspension & stream liveness (`GodotAudioService`)**: Call `audio.SetPlaybackSuspended(true)` on focus loss to toggle `StreamPaused` across active and newly dispatched voices without losing track positions; call `audio.EnsureActiveStreamsAlive()` (or set `GodotAudioServiceOptions.StreamLivenessWatchdogIntervalSeconds`) to revive looping BGM/ambient players after audio device hiccups. Subclasses can also access protected `AmbientPlayer` and `BgmPlayers`.
- **Low-pass muffling, gain ducking & 6-band EQ (`GodotAudioBusEffectsController`)**: Alongside `SetMuffled(true)` (`AudioEffectLowPassFilter`), use `SetDucking` / `SetDucked` (`AudioEffectAmplify`) for smooth voiceover ducking and `SetEqBandGainDb` / `SetEq6GainsDb` / `ResetEq6` (`AudioEffectEQ6`). Call `busEffects.Update((float)delta)` each frame in `_Process` to advance smooth transitions (unless `immediate: true` is passed); each effect binds lazily and bypasses automatically when back at unity/flat.
- **High-density combat throttling (`FeedbackDensityGovernor`)**: Pair `GodotAudioService` with `GFramework.Gameplay.Common.Feedback.FeedbackDensityGovernor` to stretch cooldowns and gently attenuate gain during crowded fights:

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

### Zoom-aware 2D spatial audio, Dummy driver detection & preview playback {#zoom-and-preview}

- **Zoom-aware 2D attenuation (`AudioSpatialCalculator` & `PlayCueAt`)**: Pass the live 2D camera zoom to `AudioSpatialCalculator.Compute(srcX, srcY, listenerX, listenerY, cameraZoom, options)` (zero heap allocations in steady state) or `audio.PlayCueAt(cueId, worldPos, listenerPos, cameraZoom, spatialOptions, cueOptions)` so zooming out widens effective hearing range and stereo pan width by `1 / cameraZoom` instead of culling on-screen action.
- **Dummy audio driver guard & settings slider preview (`IsDummyAudioDriver` / `TryPlayPreview`)**: Query `audio.IsDummyAudioDriver` (pure-managed helper `GodotAudioService.IsDummyDriverName(driverName)`) to detect `--audio-driver Dummy`, and call `audio.TryPlayPreview("ui.click", busOverride: "SFX", minIntervalMsec: 120)` when players drag volume sliders—automatically rate-limiting bursts, tagging history records with `"preview"`, and degrading safely without throwing when uninitialized or running on a Dummy driver.

## Common pitfalls {#pitfalls}

1. **Missing `Music`, `SFX`, or `UI` buses in Godot's bus layout**: If a bus does not exist in `default_bus_layout.tres`, `GodotAudioService` falls back to `Master` and `GodotAudioSettings` logs a missing-bus warning. Keep bus names identical across `default_bus_layout.tres`, `GodotAudioServiceOptions`, and `AudioBusMap`.
2. **Double-firing click sounds after `AttachTree`**: Attaching a manual `Pressed` audio handler after `AttachTree` plays both the default and custom cues. Call `AttachButton(btn, audio, "custom.cue")` or `MarkCustomClick(btn)` *before* `AttachTree`.
3. **Expecting stereo 2D panning from `PlayCueAt` without `EnableSpatial2DPool = true`**: By default `EnableSpatial2DPool` is `false` (distance dB attenuation is applied and `Pan` is forwarded through `CueAdmitted` / `OnVoiceDispatched`). Enable `EnableSpatial2DPool = true` in `GodotAudioServiceOptions` for built-in `AudioStreamPlayer2D` stereo panning.
4. **Switching `GodotAudioService.ProcessMode` to `Pausable`**: `_Ready()` automatically promotes `Inherit` to `Always` so UI cues, BGM crossfades, and voice-group fades keep working while gameplay is paused. Overriding it back to `Pausable` freezes pause-menu audio transitions.

## Where to go next {#next-steps}

<NextStepCards :columns="2" :items='[
  { "title": "Apply Godot Settings & Localization", "description": "Connect AudioSettings, mute-when-unfocused, and persistent volume sliders via GodotAudioSettings.", "href": "/godot/setting", "badge": "Settings" },
  { "title": "UI Input & Components", "description": "Pair GodotUiAudioBinder with GodotUiInputBridge focus recovery for crisp controller navigation.", "href": "/godot/ui-components", "badge": "UI Input" },
  { "title": "Godot VFX, Choreography & Shaders", "description": "Coordinate audio beats with hitstop and camera trauma in ActTimelinePlayer.", "href": "/godot/vfx", "badge": "Game Feel" },
  { "title": "Compose a Godot Host", "description": "Verify main-thread ownership and Shutdown() ordering during host teardown.", "href": "/godot/architecture", "badge": "Host" }
]' />
