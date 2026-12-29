---
title: "GFramework.Godot API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Godot."
packages:
  - "GeWuYou.GFramework.Godot"
doc_type: "reference"
generated: true
---

# GFramework.Godot {#overview}

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Godot` |
| Assembly | `GFramework.Godot` |
| Target Frameworks | `net10.0` |
| Namespaces | 27 |
| Documented Types | 377 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-godot) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Godot.Architectures`](#ns-gframework-godot-architectures) | 8 |
| [`GFramework.Godot.Audio`](#ns-gframework-godot-audio) | 39 |
| [`GFramework.Godot.Camera`](#ns-gframework-godot-camera) | 6 |
| [`GFramework.Godot.Content`](#ns-gframework-godot-content) | 4 |
| [`GFramework.Godot.Coroutine`](#ns-gframework-godot-coroutine) | 9 |
| [`GFramework.Godot.Data`](#ns-gframework-godot-data) | 10 |
| [`GFramework.Godot.Diagnostics`](#ns-gframework-godot-diagnostics) | 11 |
| [`GFramework.Godot.Extensions`](#ns-gframework-godot-extensions) | 3 |
| [`GFramework.Godot.Extensions.Signal`](#ns-gframework-godot-extensions-signal) | 2 |
| [`GFramework.Godot.Host`](#ns-gframework-godot-host) | 11 |
| [`GFramework.Godot.Input`](#ns-gframework-godot-input) | 6 |
| [`GFramework.Godot.Localization`](#ns-gframework-godot-localization) | 5 |
| [`GFramework.Godot.Logging`](#ns-gframework-godot-logging) | 5 |
| [`GFramework.Godot.Pause`](#ns-gframework-godot-pause) | 1 |
| [`GFramework.Godot.Pool`](#ns-gframework-godot-pool) | 2 |
| [`GFramework.Godot.Rendering`](#ns-gframework-godot-rendering) | 10 |
| [`GFramework.Godot.Scene`](#ns-gframework-godot-scene) | 29 |
| [`GFramework.Godot.Setting`](#ns-gframework-godot-setting) | 8 |
| [`GFramework.Godot.Setting.Data`](#ns-gframework-godot-setting-data) | 3 |
| [`GFramework.Godot.Storage`](#ns-gframework-godot-storage) | 1 |
| [`GFramework.Godot.Testing`](#ns-gframework-godot-testing) | 26 |
| [`GFramework.Godot.Text`](#ns-gframework-godot-text) | 21 |
| [`GFramework.Godot.Text.Effects`](#ns-gframework-godot-text-effects) | 45 |
| [`GFramework.Godot.Typography`](#ns-gframework-godot-typography) | 5 |
| [`GFramework.Godot.UI`](#ns-gframework-godot-ui) | 78 |
| [`GFramework.Godot.UI.Settings`](#ns-gframework-godot-ui-settings) | 28 |
| [`GFramework.Godot.Versioning`](#ns-gframework-godot-versioning) | 1 |

## `GFramework.Godot.Architectures` {#ns-gframework-godot-architectures}

### `AbstractArchitecture` {#type-gframework-godot-architectures-abstractarchitecture}

`public abstract class AbstractArchitecture`

> Creates an isolated architecture whose node attachment and detachment use the Godot thread.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AbstractArchitecture(IArchitectureConfiguration? configuration)` | — |
| Property | `Node ArchitectureRoot { get; }` | — |
| Method | `ValueTask OnStartedAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnStoppedAsync()` | — |
| Method | `void ConfigureServices(IServiceCollection services)` | — |
| Method | `void InstallGodotModule<TModule>(IServiceCollection services, TModule module)` | — |
| Method | `void InstallModules(IServiceCollection services)` | — |

### `AbstractGodotModule` {#type-gframework-godot-architectures-abstractgodotmodule}

`public abstract class AbstractGodotModule`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AbstractGodotModule()` | — |
| Property | `Node Node { get; }` | — |
| Method | `void ConfigureServices(IServiceCollection services)` | — |
| Method | `void OnAttach(Architecture architecture)` | — |
| Method | `void OnDetach()` | — |

### `ArchitectureAnchor` {#type-gframework-godot-architectures-architectureanchor}

`public class ArchitectureAnchor`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ArchitectureAnchor()` | — |
| Method | `void _ExitTree()` | — |
| Method | `void Bind(Action onExit)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `ArchitectureAnchor.GodotInternal` {#type-gframework-godot-architectures-architectureanchor-godotinternal}

`protected static class ArchitectureAnchor.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `ArchitectureAnchor.MethodName` {#type-gframework-godot-architectures-architectureanchor-methodname}

`public class ArchitectureAnchor.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |

### `ArchitectureAnchor.PropertyName` {#type-gframework-godot-architectures-architectureanchor-propertyname}

`public class ArchitectureAnchor.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |

### `ArchitectureAnchor.SignalName` {#type-gframework-godot-architectures-architectureanchor-signalname}

`public class ArchitectureAnchor.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `IGodotModule` {#type-gframework-godot-architectures-igodotmodule}

`public interface IGodotModule`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `Node Node { get; }` | — |
| Method | `void OnAttach(Architecture architecture)` | — |
| Method | `void OnDetach()` | — |

## `GFramework.Godot.Audio` {#ns-gframework-godot-audio}

### `AudioAmbientFader` {#type-gframework-godot-audio-audioambientfader}

`public sealed class AudioAmbientFader`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioAmbientFader(IAudioAmbientVoiceSink sink, float silentDb, float fadeOutRate, float fadeInRate)` | — |
| Property | `float CurrentLevel { get; }` | — |
| Property | `string? ActiveTrack { get; }` | — |
| Property | `string? RequestedTrack { get; }` | — |
| Method | `void Reset()` | — |
| Method | `void SetTrack(string? trackId, float targetGainDb)` | — |
| Method | `void Update(float deltaSeconds)` | — |

### `AudioBusDuckingState` {#type-gframework-godot-audio-audiobusduckingstate}

`public sealed class AudioBusDuckingState`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioBusDuckingState(float smoothingRate)` | — |
| Property | `bool ShouldEnableEffect { get; }` | — |
| Property | `float CurrentGainDb { get; }` | — |
| Property | `float SmoothingRate { get; }` | — |
| Property | `float TargetGainDb { get; }` | — |
| Method | `bool Update(float deltaSeconds)` | — |
| Method | `void SetDucked(bool ducked, float duckGainDb)` | — |
| Method | `void SetTargetGainDb(float gainDb)` | — |
| Method | `void SnapToTarget()` | — |

### `AudioBusEffectState` {#type-gframework-godot-audio-audiobuseffectstate}

`public sealed class AudioBusEffectState`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioBusEffectState(float openCutoffHz, float muffledCutoffHz, float smoothingRate)` | — |
| Property | `bool ShouldEnableEffect { get; }` | — |
| Property | `float CurrentCutoffHz { get; }` | — |
| Property | `float MuffledCutoffHz { get; }` | — |
| Property | `float OpenCutoffHz { get; }` | — |
| Property | `float SmoothingRate { get; }` | — |
| Property | `float TargetCutoffHz { get; }` | — |
| Method | `bool Update(float deltaSeconds)` | — |
| Method | `void SetMuffled(bool muffled)` | — |
| Method | `void SetTargetCutoffHz(float cutoffHz)` | — |
| Method | `void SnapToTarget()` | — |

### `AudioBusEq6State` {#type-gframework-godot-audio-audiobuseq6state}

`public sealed class AudioBusEq6State`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioBusEq6State(float smoothingRate)` | — |
| Property | `bool ShouldEnableEffect { get; }` | — |
| Property | `float SmoothingRate { get; }` | — |
| Method | `bool Update(float deltaSeconds)` | — |
| Method | `float GetBandGainDb(int bandIndex)` | — |
| Method | `float GetTargetBandGainDb(int bandIndex)` | — |
| Method | `void ResetFlat()` | — |
| Method | `void SetBandGainDb(int bandIndex, float gainDb)` | — |
| Method | `void SetBandGainsDb(ReadOnlySpan<float> gainsDb)` | — |
| Method | `void SnapToTarget()` | — |
| Field | `const int BandCount` | — |

### `AudioCueAdmittedEventArgs` {#type-gframework-godot-audio-audiocueadmittedeventargs}

`public sealed class AudioCueAdmittedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioCueAdmittedEventArgs(string cueId, string voiceGroup, int channelIndex, float gainDb, float pitchScale, bool playbackSuppressed, float pan)` | — |
| Property | `bool PlaybackSuppressed { get; }` | — |
| Property | `float GainDb { get; }` | — |
| Property | `float Pan { get; }` | — |
| Property | `float PitchScale { get; }` | — |
| Property | `int ChannelIndex { get; }` | — |
| Property | `string CueId { get; }` | — |
| Property | `string VoiceGroup { get; }` | — |

### `AudioCueCatalog` {#type-gframework-godot-audio-audiocuecatalog}

`public sealed class AudioCueCatalog`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioCueCatalog(uint seed)` | — |
| Property | `IEnumerable<AudioCueDefinition> Definitions { get; }` | — |
| Property | `int Count { get; }` | — |
| Property | `int SampleRate { get; }` | — |
| Method | `AudioCueCatalog LoadFromJson(string json, uint seed)` | — |
| Method | `bool TryGetDefinition(string cueId, out AudioCueDefinition? definition)` | — |
| Method | `int SelectNextVariantIndex(string cueId, int variantCount)` | — |
| Method | `IReadOnlyList<AudioCueDefinition> MergeJson(string json)` | — |
| Method | `void Register(AudioCueDefinition definition)` | — |
| Method | `void ResetSelectionState()` | — |

### `AudioCueDefinition` {#type-gframework-godot-audio-audiocuedefinition}

`public sealed class AudioCueDefinition`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioCueDefinition()` | — |
| Property | `bool Loop { get; init; }` | — |
| Property | `float GainDb { get; init; }` | — |
| Property | `float PitchJitter { get; init; }` | — |
| Property | `float VolumeJitterDb { get; init; }` | — |
| Property | `int MaxConcurrentSameCue { get; init; }` | — |
| Property | `int Priority { get; init; }` | — |
| Property | `IReadOnlyList<string> VariantPaths { get; init; }` | — |
| Property | `ProceduralSfxRecipe? FallbackRecipe { get; init; }` | — |
| Property | `string Category { get; init; }` | — |
| Property | `string CueId { get; init; }` | — |
| Property | `string VoiceGroup { get; init; }` | — |
| Property | `string? BusOverride { get; init; }` | — |
| Property | `ulong MinIntervalMsec { get; init; }` | — |

### `AudioCuePlayRequest` {#type-gframework-godot-audio-audiocueplayrequest}

`public readonly struct AudioCuePlayRequest`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioCuePlayRequest(string CueId, string VoiceGroup, int Priority, ulong MinIntervalMsec, float GainDb, float PitchJitter, string? BusOverride)` | — |
| Property | `float GainDb { get; init; }` | — |
| Property | `float Pan { get; init; }` | — |
| Property | `float PitchJitter { get; init; }` | — |
| Property | `float VolumeJitterDb { get; init; }` | — |
| Property | `int MaxConcurrentSameCue { get; init; }` | — |
| Property | `int Priority { get; init; }` | — |
| Property | `string CueId { get; init; }` | — |
| Property | `string VoiceGroup { get; init; }` | — |
| Property | `string? BusOverride { get; init; }` | — |
| Property | `ulong MinIntervalMsec { get; init; }` | — |

### `AudioDualVoiceCrossfader` {#type-gframework-godot-audio-audiodualvoicecrossfader}

`public sealed class AudioDualVoiceCrossfader`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioDualVoiceCrossfader(IAudioMusicVoiceSink sink, float silentDb, float defaultCrossfadeSeconds, float defaultStopFadeSeconds)` | — |
| Property | `bool IsTransitioning { get; }` | — |
| Property | `string? ActiveTargetTrack { get; }` | — |
| Property | `string? PendingGapTrack { get; }` | — |
| Property | `string? RequestedTrack { get; }` | — |
| Method | `void RequestTrack(string? trackId, float targetGainDb, float? fadeSeconds)` | — |
| Method | `void RequestTrack(string? trackId, float targetGainDb, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds)` | — |
| Method | `void Reset()` | — |
| Method | `void Update(float deltaSeconds)` | — |

### `AudioMuteChangedEventArgs` {#type-gframework-godot-audio-audiomutechangedeventargs}

`public sealed class AudioMuteChangedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioMuteChangedEventArgs(bool isMuted)` | — |
| Property | `bool IsMuted { get; }` | — |

### `AudioPlaybackTelemetry` {#type-gframework-godot-audio-audioplaybacktelemetry}

`public sealed class AudioPlaybackTelemetry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioPlaybackTelemetry()` | — |
| Property | `int PeakConcurrentVoices { get; }` | — |
| Property | `long TotalAdmitted { get; }` | — |
| Property | `long TotalRejected { get; }` | — |
| Method | `AudioPlaybackTelemetrySnapshot CaptureSnapshot()` | — |
| Method | `void RecordAdmitted(string voiceGroup, int activeVoices)` | — |
| Method | `void RecordRejected()` | — |
| Method | `void Reset()` | — |

### `AudioPlaybackTelemetrySnapshot` {#type-gframework-godot-audio-audioplaybacktelemetrysnapshot}

`public sealed class AudioPlaybackTelemetrySnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioPlaybackTelemetrySnapshot(long TotalAdmitted, long TotalRejected, int PeakConcurrentVoices, IReadOnlyDictionary<string, long> AdmittedByGroup)` | — |
| Property | `int PeakConcurrentVoices { get; init; }` | — |
| Property | `IReadOnlyDictionary<string, long> AdmittedByGroup { get; init; }` | — |
| Property | `long TotalAdmitted { get; init; }` | — |
| Property | `long TotalRejected { get; init; }` | — |

### `AudioSpatialCalculator` {#type-gframework-godot-audio-audiospatialcalculator}

`public static class AudioSpatialCalculator`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `AudioSpatialResult Compute(float sourceX, float sourceY, float listenerX, float listenerY, AudioSpatialOptions? options)` | — |

### `AudioSpatialOptions` {#type-gframework-godot-audio-audiospatialoptions}

`public sealed class AudioSpatialOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioSpatialOptions()` | — |
| Property | `bool CullBeyondMaxDistance { get; init; }` | — |
| Property | `float MaxAttenuationDb { get; init; }` | — |
| Property | `float MaxDistance { get; init; }` | — |
| Property | `float PanHalfWidth { get; init; }` | — |
| Property | `float ReferenceDistance { get; init; }` | — |

### `AudioSpatialResult` {#type-gframework-godot-audio-audiospatialresult}

`public readonly struct AudioSpatialResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioSpatialResult(float GainDbOffset, float Pan, bool IsCulled)` | — |
| Property | `bool IsCulled { get; init; }` | — |
| Property | `float GainDbOffset { get; init; }` | — |
| Property | `float Pan { get; init; }` | — |

### `AudioStemBlendState` {#type-gframework-godot-audio-audiostemblendstate}

`public sealed class AudioStemBlendState`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioStemBlendState(int stemCount, float silentDb, float defaultActiveDb, float riseSeconds, float fallSeconds)` | — |
| Property | `int StemCount { get; }` | — |
| Method | `bool Update(float deltaSeconds)` | — |
| Method | `float GetStemBlend(int stemIndex)` | — |
| Method | `float GetStemVolumeDb(int stemIndex)` | — |
| Method | `void SetStemActive(int stemIndex, bool active, bool immediate)` | — |
| Method | `void SetStemActiveDb(int stemIndex, float activeDb)` | — |
| Method | `void SetStemTarget(int stemIndex, float target, bool immediate)` | — |

### `AudioVoiceGroupConfig` {#type-gframework-godot-audio-audiovoicegroupconfig}

`public sealed class AudioVoiceGroupConfig`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioVoiceGroupConfig(string name, int voiceCount, string preferredBusName)` | — |
| Property | `int VoiceCount { get; }` | — |
| Property | `string Name { get; }` | — |
| Property | `string PreferredBusName { get; }` | — |

### `AudioVoiceGroups` {#type-gframework-godot-audio-audiovoicegroups}

`public static class AudioVoiceGroups`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `const string Combat` | — |
| Field | `const string Interface` | — |
| Field | `const string Priority` | — |

### `AudioVoicePool` {#type-gframework-godot-audio-audiovoicepool}

`public sealed class AudioVoicePool`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioVoicePool(IEnumerable<AudioVoiceGroupConfig> groups, Func<ulong> getTicksMsec, Func<int, bool> isChannelPlaying, uint pitchRngSeed)` | — |
| Property | `int TotalChannels { get; }` | — |
| Method | `bool TryAcquireChannel(AudioCuePlayRequest request, out int channelIndex, out float pitchScale)` | — |
| Method | `bool TryAcquireChannel(AudioCuePlayRequest request, out int channelIndex, out float pitchScale, out float gainDbOffset)` | — |
| Method | `bool TryGetGroupChannelRange(string voiceGroup, out int startChannel, out int channelCount)` | — |
| Method | `string GetChannelDefaultBus(int channelIndex)` | — |
| Method | `void Reset()` | — |

### `BgmTransitionMode` {#type-gframework-godot-audio-bgmtransitionmode}

`public enum BgmTransitionMode`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Crossfade` | — |
| Field | `FadeOutGapFadeIn` | — |

### `GodotAudioBusEffectsController` {#type-gframework-godot-audio-godotaudiobuseffectscontroller}

`public sealed class GodotAudioBusEffectsController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAudioBusEffectsController(string busName, float openCutoffHz, float muffledCutoffHz, float smoothingRate)` | — |
| Property | `AudioBusDuckingState DuckingState { get; }` | — |
| Property | `AudioBusEffectState State { get; }` | — |
| Property | `AudioBusEq6State Eq6State { get; }` | — |
| Method | `void ResetEq6(bool immediate)` | — |
| Method | `void SetDucked(bool ducked, float duckGainDb, bool immediate)` | — |
| Method | `void SetDucking(float targetGainDb, bool immediate)` | — |
| Method | `void SetEq6GainsDb(ReadOnlySpan<float> gainsDb, bool immediate)` | — |
| Method | `void SetEqBandGainDb(int bandIndex, float gainDb, bool immediate)` | — |
| Method | `void SetMuffled(bool muffled, bool immediate)` | — |
| Method | `void Update(float deltaSeconds)` | — |

### `GodotAudioService` {#type-gframework-godot-audio-godotaudioservice}

`public class GodotAudioService`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAudioService()` | — |
| Constructor | `GodotAudioService(GodotAudioServiceOptions options)` | — |
| Property | `AudioCueCatalog Catalog { get; }` | — |
| Property | `AudioPlaybackTelemetry Telemetry { get; }` | — |
| Property | `AudioStreamPlayer? AmbientPlayer { get; }` | — |
| Property | `bool IsMuted { get; }` | — |
| Property | `bool IsPlaybackSuppressed { get; set; }` | — |
| Property | `bool IsPlaybackSuspended { get; }` | — |
| Property | `int AdmittedCueCount { get; }` | — |
| Property | `IReadOnlyList<AudioStreamPlayer> BgmPlayers { get; }` | — |
| Property | `string? RequestedAmbient { get; }` | — |
| Property | `string? RequestedBgm { get; }` | — |
| Method | `bool HasAmbient(string trackId)` | — |
| Method | `bool HasBgm(string trackId)` | — |
| Method | `bool HasSfx(string cueId)` | — |
| Method | `bool PlayCue(string cueId, AudioCueOptions? options)` | — |
| Method | `bool PlayCue(string cueId, float gainDbOffset, ulong? minIntervalOverride, string? busOverride)` | — |
| Method | `bool PlayCueAt(string cueId, Vector2 worldPosition, Vector2 listenerPosition, AudioSpatialOptions? spatialOptions, AudioCueOptions? cueOptions)` | — |
| Method | `bool PlayCueAt(string cueId, Vector2 worldPosition, Vector2 listenerPosition, AudioSpatialOptions? spatialOptions, float gainDbOffset)` | — |
| Method | `bool PlaySfx(AudioCuePlayRequest request)` | — |
| Method | `bool PlaySfx(string cueId, string voiceGroup, ulong minIntervalMsec, float gainDb, float pitchJitter, int priority, string? busOverride)` | — |
| Method | `bool RegisterCueDefinition(AudioCueDefinition definition, Func<string, AudioStream?>? streamLoader, int fallbackSampleRate)` | — |
| Method | `bool RegisterSfxWithFallback(string cueId, string? path, Func<AudioStream> fallback)` | — |
| Method | `bool RegisterSfxWithFallback(string cueId, string? path, Func<AudioStream> fallback, out AudioStream selected)` | — |
| Method | `bool TryLoadAmbient(string trackId, bool enableLoop, params string[] candidatePaths)` | — |
| Method | `bool TryLoadBgm(string trackId, bool enableLoop, params string[] candidatePaths)` | — |
| Method | `int FadeOutVoiceGroup(string voiceGroup, float fadeSeconds)` | — |
| Method | `int LoadAudioManifest(string json, Func<string, AudioStream?>? streamLoader)` | — |
| Method | `int LoadAudioManifestFromPath(string manifestPath, Func<string, AudioStream?>? streamLoader)` | — |
| Method | `string ResolveBus(string preferredBus)` | — |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void ConfigureOptions(GodotAudioServiceOptions options)` | — |
| Method | `void EnsureActiveStreamsAlive()` | — |
| Method | `void OnAudioProcess(double delta)` | — |
| Method | `void OnAudioReady()` | — |
| Method | `void OnVoiceDispatched(AudioStreamPlayer player, AudioCuePlayRequest request)` | — |
| Method | `void RegisterAmbient(string trackId, AudioStream stream)` | — |
| Method | `void RegisterBgm(string trackId, AudioStream stream)` | — |
| Method | `void RegisterSfx(string cueId, AudioStream stream)` | — |
| Method | `void RegisterSfxVariants(string cueId, IReadOnlyList<AudioStream> streams)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SetAmbient(string? trackId, float targetGainDb)` | — |
| Method | `void SetBgm(string? trackId, float targetGainDb, float? fadeSeconds)` | — |
| Method | `void SetBgm(string? trackId, float targetGainDb, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds)` | — |
| Method | `void SetMuted(bool muted)` | — |
| Method | `void SetPlaybackSuspended(bool suspended)` | — |
| Method | `void Shutdown()` | — |
| Method | `void ToggleMute()` | — |
| Event | `event EventHandler<AudioCueAdmittedEventArgs>? CueAdmitted` | — |
| Event | `event EventHandler<AudioMuteChangedEventArgs>? MuteChanged` | — |

### `GodotAudioService.GodotInternal` {#type-gframework-godot-audio-godotaudioservice-godotinternal}

`protected static class GodotAudioService.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotAudioService.MethodName` {#type-gframework-godot-audio-godotaudioservice-methodname}

`public class GodotAudioService.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName ApplyInitialSuspensionState` | Cached name for the 'ApplyInitialSuspensionState' method. |
| Field | `static readonly StringName CancelVoiceFadeForChannel` | Cached name for the 'CancelVoiceFadeForChannel' method. |
| Field | `static readonly StringName CountActiveSfxVoices` | Cached name for the 'CountActiveSfxVoices' method. |
| Field | `static readonly StringName DispatchSpatial2DVoice` | Cached name for the 'DispatchSpatial2DVoice' method. |
| Field | `static readonly StringName EnableLoopIfSupported` | Cached name for the 'EnableLoopIfSupported' method. |
| Field | `static readonly StringName EnsureActiveStreamsAlive` | Cached name for the 'EnsureActiveStreamsAlive' method. |
| Field | `static readonly StringName FadeOutSpatial2DVoiceGroup` | Cached name for the 'FadeOutSpatial2DVoiceGroup' method. |
| Field | `static readonly StringName FadeOutStandardVoiceGroup` | Cached name for the 'FadeOutStandardVoiceGroup' method. |
| Field | `static readonly StringName FadeOutVoiceGroup` | Cached name for the 'FadeOutVoiceGroup' method. |
| Field | `static readonly StringName GetOrCreateBusStringName` | Cached name for the 'GetOrCreateBusStringName' method. |
| Field | `static readonly StringName HasAmbient` | Cached name for the 'HasAmbient' method. |
| Field | `static readonly StringName HasBgm` | Cached name for the 'HasBgm' method. |
| Field | `static readonly StringName HasSfx` | Cached name for the 'HasSfx' method. |
| Field | `static readonly StringName InitializeAmbientChannel` | Cached name for the 'InitializeAmbientChannel' method. |
| Field | `static readonly StringName InitializePools` | Cached name for the 'InitializePools' method. |
| Field | `static readonly StringName InitializeSpatial2DPool` | Cached name for the 'InitializeSpatial2DPool' method. |
| Field | `static readonly StringName IsStreamLooping` | Cached name for the 'IsStreamLooping' method. |
| Field | `static readonly StringName OnAudioProcess` | Cached name for the 'OnAudioProcess' method. |
| Field | `static readonly StringName OnAudioReady` | Cached name for the 'OnAudioReady' method. |
| Field | `static readonly StringName PlaySfx` | Cached name for the 'PlaySfx' method. |
| Field | `static readonly StringName RegisterAmbient` | Cached name for the 'RegisterAmbient' method. |
| Field | `static readonly StringName RegisterBgm` | Cached name for the 'RegisterBgm' method. |
| Field | `static readonly StringName RegisterSfx` | Cached name for the 'RegisterSfx' method. |
| Field | `static readonly StringName ResolveBus` | Cached name for the 'ResolveBus' method. |
| Field | `static readonly StringName ResolveBusName` | Cached name for the 'ResolveBusName' method. |
| Field | `static readonly StringName ResumeSuspendedPlayers` | Cached name for the 'ResumeSuspendedPlayers' method. |
| Field | `static readonly StringName SetAmbient` | Cached name for the 'SetAmbient' method. |
| Field | `static readonly StringName SetMuted` | Cached name for the 'SetMuted' method. |
| Field | `static readonly StringName SetPlaybackSuspended` | Cached name for the 'SetPlaybackSuspended' method. |
| Field | `static readonly StringName ShouldReviveStream` | Cached name for the 'ShouldReviveStream' method. |
| Field | `static readonly StringName Shutdown` | Cached name for the 'Shutdown' method. |
| Field | `static readonly StringName SuspendActivePlayers` | Cached name for the 'SuspendActivePlayers' method. |
| Field | `static readonly StringName SuspendActiveSpatialPlayers` | Cached name for the 'SuspendActiveSpatialPlayers' method. |
| Field | `static readonly StringName ToggleMute` | Cached name for the 'ToggleMute' method. |
| Field | `static readonly StringName TryLoadAmbient` | Cached name for the 'TryLoadAmbient' method. |
| Field | `static readonly StringName TryLoadBgm` | Cached name for the 'TryLoadBgm' method. |
| Field | `static readonly StringName UpdateStreamLivenessWatchdog` | Cached name for the 'UpdateStreamLivenessWatchdog' method. |
| Field | `static readonly StringName UpdateVoiceFades` | Cached name for the 'UpdateVoiceFades' method. |

### `GodotAudioService.PropertyName` {#type-gframework-godot-audio-godotaudioservice-propertyname}

`public class GodotAudioService.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _ambientPlayer` | Cached name for the '_ambientPlayer' field. |
| Field | `static readonly StringName _initialized` | Cached name for the '_initialized' field. |
| Field | `static readonly StringName _livenessWatchdogElapsed` | Cached name for the '_livenessWatchdogElapsed' field. |
| Field | `static readonly StringName _musicPlayers` | Cached name for the '_musicPlayers' field. |
| Field | `static readonly StringName _sfxPool` | Cached name for the '_sfxPool' field. |
| Field | `static readonly StringName _spatial2DChannelGroups` | Cached name for the '_spatial2DChannelGroups' field. |
| Field | `static readonly StringName _spatial2DPool` | Cached name for the '_spatial2DPool' field. |
| Field | `static readonly StringName AdmittedCueCount` | Cached name for the 'AdmittedCueCount' property. |
| Field | `static readonly StringName AmbientPlayer` | Cached name for the 'AmbientPlayer' property. |
| Field | `static readonly StringName IsMuted` | Cached name for the 'IsMuted' property. |
| Field | `static readonly StringName IsPlaybackSuppressed` | Cached name for the 'IsPlaybackSuppressed' property. |
| Field | `static readonly StringName IsPlaybackSuspended` | Cached name for the 'IsPlaybackSuspended' property. |
| Field | `static readonly StringName RequestedAmbient` | Cached name for the 'RequestedAmbient' property. |
| Field | `static readonly StringName RequestedBgm` | Cached name for the 'RequestedBgm' property. |

### `GodotAudioService.SignalName` {#type-gframework-godot-audio-godotaudioservice-signalname}

`public class GodotAudioService.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotAudioServiceOptions` {#type-gframework-godot-audio-godotaudioserviceoptions}

`public sealed class GodotAudioServiceOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAudioServiceOptions()` | — |
| Property | `bool EnableAmbientChannel { get; set; }` | — |
| Property | `bool EnableSpatial2DPool { get; set; }` | — |
| Property | `float AmbientFadeInRate { get; set; }` | — |
| Property | `float AmbientFadeOutRate { get; set; }` | — |
| Property | `float DefaultCrossfadeSeconds { get; set; }` | — |
| Property | `float DefaultStopFadeSeconds { get; set; }` | — |
| Property | `float SilentDb { get; set; }` | — |
| Property | `float Spatial2DMaxDistance { get; set; }` | — |
| Property | `float Spatial2DPanningStrength { get; set; }` | — |
| Property | `float StreamLivenessWatchdogIntervalSeconds { get; set; }` | — |
| Property | `IList<AudioVoiceGroupConfig> VoiceGroups { get; set; }` | — |
| Property | `int Spatial2DPoolSize { get; set; }` | — |
| Property | `string AmbientBusName { get; set; }` | — |
| Property | `string MasterBusName { get; set; }` | — |
| Property | `string MusicBusName { get; set; }` | — |
| Property | `string Spatial2DBusName { get; set; }` | — |
| Property | `uint PitchRngSeed { get; set; }` | — |

### `GodotSynchronizedMusicController` {#type-gframework-godot-audio-godotsynchronizedmusiccontroller}

`public sealed class GodotSynchronizedMusicController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSynchronizedMusicController(AudioStreamSynchronized stream, float silentDb, float defaultActiveDb, float riseSeconds, float fallSeconds)` | — |
| Property | `AudioStemBlendState State { get; }` | — |
| Property | `AudioStreamSynchronized Stream { get; }` | — |
| Method | `bool Update(float deltaSeconds)` | — |
| Method | `void ApplyAllVolumes()` | — |
| Method | `void SetStemActive(int stemIndex, bool active, bool immediate)` | — |
| Method | `void SetStemActiveDb(int stemIndex, float activeDb)` | — |
| Method | `void SetStemTarget(int stemIndex, float target, bool immediate)` | — |

### `GodotUiAudioBinder` {#type-gframework-godot-audio-godotuiaudiobinder}

`public static class GodotUiAudioBinder`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryHandleDisabledButtonClick(InputEvent? inputEvent, Viewport? viewport, Action<string, ulong> playCue, GodotUiAudioOptions? options)` | — |
| Method | `bool TryHandleDisabledButtonClick(InputEvent? inputEvent, Viewport? viewport, GodotAudioService? audio, GodotUiAudioOptions? options)` | — |
| Method | `void AttachButton(BaseButton button, Action<string, ulong> playCue, string? clickCueId, GodotUiAudioOptions? options)` | — |
| Method | `void AttachButton(BaseButton button, GodotAudioService? audio, string? clickCueId, GodotUiAudioOptions? options)` | — |
| Method | `void AttachTree(Node root, Action<string, ulong> playCue, GodotUiAudioOptions? options)` | — |
| Method | `void AttachTree(Node root, GodotAudioService? audio, GodotUiAudioOptions? options)` | — |
| Method | `void MarkCustomClick(BaseButton button, GodotUiAudioOptions? options)` | — |

### `GodotUiAudioOptions` {#type-gframework-godot-audio-godotuiaudiooptions}

`public sealed class GodotUiAudioOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiAudioOptions()` | — |
| Property | `bool EnableFocusAudio { get; set; }` | — |
| Property | `string BoundMetaKey { get; set; }` | — |
| Property | `string ClickCueId { get; set; }` | — |
| Property | `string CustomClickMetaKey { get; set; }` | — |
| Property | `string DisabledClickCueId { get; set; }` | — |
| Property | `string FocusCueId { get; set; }` | — |
| Property | `string HoverCueId { get; set; }` | — |
| Property | `string VoiceGroup { get; set; }` | — |
| Property | `ulong ClickMinIntervalMsec { get; set; }` | — |
| Property | `ulong DisabledClickMinIntervalMsec { get; set; }` | — |
| Property | `ulong FocusMinIntervalMsec { get; set; }` | — |
| Property | `ulong HoverMinIntervalMsec { get; set; }` | — |

### `IAudioAmbientVoiceSink` {#type-gframework-godot-audio-iaudioambientvoicesink}

`public interface IAudioAmbientVoiceSink`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void SetAmbientVolumeDb(float volumeDb)` | — |
| Method | `void StartAmbient(string trackId, float initialVolumeDb)` | — |
| Method | `void StopAmbient()` | — |

### `IAudioMusicVoiceSink` {#type-gframework-godot-audio-iaudiomusicvoicesink}

`public interface IAudioMusicVoiceSink`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void SetVoiceVolumeDb(int slot, float volumeDb)` | — |
| Method | `void StartVoice(int slot, string trackId, float initialVolumeDb)` | — |
| Method | `void StopVoice(int slot)` | — |

### `ModalPartial` {#type-gframework-godot-audio-modalpartial}

`public readonly struct ModalPartial`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ModalPartial(float FrequencyHz, float Gain, float DecaySeconds, float PitchDropHz)` | — |
| Property | `float DecaySeconds { get; init; }` | — |
| Property | `float FrequencyHz { get; init; }` | — |
| Property | `float Gain { get; init; }` | — |
| Property | `float PitchDropHz { get; init; }` | — |

### `ProceduralAudio` {#type-gframework-godot-audio-proceduralaudio}

`public sealed class ProceduralAudio`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ProceduralAudio(int sampleRate)` | — |
| Property | `int SampleRate { get; }` | — |
| Method | `AudioStreamWav CreateBurst(float duration, float startFreq, float endFreq, float gain, float noiseMix)` | — |
| Method | `AudioStreamWav CreateSweep(float duration, float startFreq, float endFreq, float gain, float noiseMix, float squareMix)` | — |
| Method | `AudioStreamWav CreateToneSequence(float totalDuration, ValueTuple<float, float, float>[] notes, float squareMix)` | — |
| Method | `AudioStreamWav EncodeWav(float[] samples)` | — |
| Method | `AudioStreamWav EncodeWav(float[] samples, bool loop)` | — |
| Method | `AudioStreamWav PackWav(byte[] pcm)` | — |
| Method | `AudioStreamWav PackWav(byte[] pcm, bool stereo, bool loop)` | — |
| Method | `AudioStreamWav SynthesizeChord(double duration, double[] freqs, double gain)` | — |
| Method | `AudioStreamWav SynthesizeRecipe(ProceduralSfxRecipe recipe)` | — |
| Method | `AudioStreamWav SynthesizeRecipe(ProceduralSfxRecipe recipe, bool loop)` | — |
| Method | `AudioStreamWav SynthesizeRustle(double duration, double gain, double cutoff)` | — |
| Method | `AudioStreamWav SynthesizeTone(double duration, double fStart, double fEnd, double gain, double noiseMix)` | — |
| Method | `byte[] EncodePcm(float[] samples)` | — |
| Method | `float NextNoise(ref uint state)` | — |
| Method | `void WriteSample(byte[] bytes, int index, double value)` | — |

### `ProceduralFilterType` {#type-gframework-godot-audio-proceduralfiltertype}

`public enum ProceduralFilterType`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `BandPass` | — |
| Field | `HighPass` | — |
| Field | `LowPass` | — |
| Field | `None` | — |

### `ProceduralPcmSynth` {#type-gframework-godot-audio-proceduralpcmsynth}

`public sealed class ProceduralPcmSynth`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ProceduralPcmSynth(int sampleRate)` | — |
| Property | `int SampleRate { get; }` | — |
| Method | `bool RequiresStereo(ProceduralSfxRecipe recipe)` | — |
| Method | `byte[] RenderPcm16(ProceduralSfxRecipe recipe)` | — |
| Method | `byte[] RenderStereoPcm16(ProceduralSfxRecipe recipe)` | — |
| Method | `float[] RenderSamples(ProceduralSfxRecipe recipe)` | — |
| Method | `float[] RenderStereoSamples(ProceduralSfxRecipe recipe)` | — |

### `ProceduralSfxLayer` {#type-gframework-godot-audio-proceduralsfxlayer}

`public sealed class ProceduralSfxLayer`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ProceduralSfxLayer()` | — |
| Property | `float AttackSeconds { get; init; }` | — |
| Property | `float DecaySeconds { get; init; }` | — |
| Property | `float DelaySeconds { get; init; }` | — |
| Property | `float DurationSeconds { get; init; }` | — |
| Property | `float EndFrequencyHz { get; init; }` | — |
| Property | `float FilterFrequencyHz { get; init; }` | — |
| Property | `float FilterQ { get; init; }` | — |
| Property | `float Gain { get; init; }` | — |
| Property | `float ModulationIndex { get; init; }` | — |
| Property | `float ModulatorFrequencyHz { get; init; }` | — |
| Property | `float Pan { get; init; }` | — |
| Property | `float PluckDamping { get; init; }` | — |
| Property | `float ReleaseSeconds { get; init; }` | — |
| Property | `float StartFrequencyHz { get; init; }` | — |
| Property | `float SustainLevel { get; init; }` | — |
| Property | `IReadOnlyList<ModalPartial> ModalPartials { get; init; }` | — |
| Property | `ProceduralFilterType FilterType { get; init; }` | — |
| Property | `ProceduralWaveform Waveform { get; init; }` | — |

### `ProceduralSfxRecipe` {#type-gframework-godot-audio-proceduralsfxrecipe}

`public sealed class ProceduralSfxRecipe`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ProceduralSfxRecipe()` | — |
| Property | `float DurationSeconds { get; init; }` | — |
| Property | `float GlobalHighPassHz { get; init; }` | — |
| Property | `float PeakCeiling { get; init; }` | — |
| Property | `float TargetRms { get; init; }` | — |
| Property | `IReadOnlyList<ProceduralSfxLayer> Layers { get; init; }` | — |
| Property | `uint Seed { get; init; }` | — |

### `ProceduralWaveform` {#type-gframework-godot-audio-proceduralwaveform}

`public enum ProceduralWaveform`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Fm` | — |
| Field | `Modal` | — |
| Field | `Noise` | — |
| Field | `Pluck` | — |
| Field | `Saw` | — |
| Field | `Sine` | — |
| Field | `Square` | — |
| Field | `Triangle` | — |

## `GFramework.Godot.Camera` {#ns-gframework-godot-camera}

### `GodotTopDownCamera2D` {#type-gframework-godot-camera-godottopdowncamera2d}

`public class GodotTopDownCamera2D`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotTopDownCamera2D()` | — |
| Property | `bool EdgePanEnabled { get; set; }` | — |
| Property | `bool EdgePanSuppressed { get; set; }` | — |
| Property | `bool HasSmoothPanTween { get; }` | — |
| Property | `bool IsDragging { get; }` | — |
| Property | `bool IsInputBlocked { get; }` | — |
| Property | `bool IsMouseInWindow { get; }` | — |
| Property | `float CurrentMinZoom { get; }` | — |
| Property | `float EdgePanCooldownRemaining { get; }` | — |
| Property | `float EdgePanHoldTime { get; }` | — |
| Property | `float PanSpeedScale { get; }` | — |
| Property | `float ZoomSpeedScale { get; }` | — |
| Property | `GodotTopDownCameraOptions Options { get; set; }` | — |
| Property | `Rect2 WorldBounds { get; }` | — |
| Method | `float ComputeMinZoomForExtent(float maxWorldExtentPx, GodotTopDownCameraOptions? options)` | — |
| Method | `float ComputePostJumpCooldownRemaining(float currentCooldownSeconds, float deltaSeconds)` | — |
| Method | `Rect2 GetVisibleWorldRect()` | — |
| Method | `Vector2 ClampPosition(Vector2 position, Rect2 worldBounds, float paddingPx)` | — |
| Method | `Vector2 ComputeCursorAnchoredZoomPosition(Vector2 cameraPosition, Vector2 viewportSize, Vector2 cursorScreenPosition, float oldZoom, float newZoom)` | — |
| Method | `Vector2 ComputeEdgePanVector(Vector2 mousePosition, Vector2 viewportSize, float marginPx)` | — |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Input(InputEvent event)` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void _UnhandledInput(InputEvent event)` | Inherited documentation. |
| Method | `void ApplyShake(Vector2 offset, float rotationRadians)` | — |
| Method | `void ApplyShakeOffset(Vector2 offset)` | — |
| Method | `void CancelSmoothPan()` | — |
| Method | `void CenterAtWorld(Vector2 worldPos)` | — |
| Method | `void CenterAtWorld(Vector2 worldPos, float edgePanCooldownSeconds)` | — |
| Method | `void FrameMap(Rect2 worldBounds, Vector2 focusWorld, float? initialZoom)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SetCameraImmediate(Vector2 worldPos, float zoom)` | — |
| Method | `void SetInputBlocked(bool blocked)` | — |
| Method | `void SetSpeedScales(float panSpeedScale, float zoomSpeedScale)` | — |
| Method | `void SmoothMoveAndZoom(Vector2 worldPos, float targetZoom, float durationSeconds)` | — |
| Method | `void SmoothPanToWorld(Vector2 worldPos, float durationSeconds)` | — |
| Method | `void TriggerEdgePanCooldown(float cooldownSeconds)` | — |
| Method | `void UpdateWorldBounds(Rect2 worldBounds)` | — |

### `GodotTopDownCamera2D.GodotInternal` {#type-gframework-godot-camera-godottopdowncamera2d-godotinternal}

`protected static class GodotTopDownCamera2D.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotTopDownCamera2D.MethodName` {#type-gframework-godot-camera-godottopdowncamera2d-methodname}

`public class GodotTopDownCamera2D.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Input` | Cached name for the '_Input' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName _UnhandledInput` | Cached name for the '_UnhandledInput' method. |
| Field | `static readonly StringName AdjustZoom` | Cached name for the 'AdjustZoom' method. |
| Field | `static readonly StringName ApplyShake` | Cached name for the 'ApplyShake' method. |
| Field | `static readonly StringName ApplyShakeOffset` | Cached name for the 'ApplyShakeOffset' method. |
| Field | `static readonly StringName BindWindow` | Cached name for the 'BindWindow' method. |
| Field | `static readonly StringName CancelSmoothPan` | Cached name for the 'CancelSmoothPan' method. |
| Field | `static readonly StringName CenterAtWorld` | Cached name for the 'CenterAtWorld' method. |
| Field | `static readonly StringName ClampPosition` | Cached name for the 'ClampPosition' method. |
| Field | `static readonly StringName ClampToBounds` | Cached name for the 'ClampToBounds' method. |
| Field | `static readonly StringName ComputeCursorAnchoredZoomPosition` | Cached name for the 'ComputeCursorAnchoredZoomPosition' method. |
| Field | `static readonly StringName ComputeEdgePanVector` | Cached name for the 'ComputeEdgePanVector' method. |
| Field | `static readonly StringName ComputePostJumpCooldownRemaining` | Cached name for the 'ComputePostJumpCooldownRemaining' method. |
| Field | `static readonly StringName GetCachedActionName` | Cached name for the 'GetCachedActionName' method. |
| Field | `static readonly StringName GetVisibleWorldRect` | Cached name for the 'GetVisibleWorldRect' method. |
| Field | `static readonly StringName HandleMouseButton` | Cached name for the 'HandleMouseButton' method. |
| Field | `static readonly StringName HandleMouseMotion` | Cached name for the 'HandleMouseMotion' method. |
| Field | `static readonly StringName IsPanInputPressed` | Cached name for the 'IsPanInputPressed' method. |
| Field | `static readonly StringName OnWindowMouseEntered` | Cached name for the 'OnWindowMouseEntered' method. |
| Field | `static readonly StringName OnWindowMouseExited` | Cached name for the 'OnWindowMouseExited' method. |
| Field | `static readonly StringName ReadArrowPanDirection` | Cached name for the 'ReadArrowPanDirection' method. |
| Field | `static readonly StringName SetCameraImmediate` | Cached name for the 'SetCameraImmediate' method. |
| Field | `static readonly StringName SetInputBlocked` | Cached name for the 'SetInputBlocked' method. |
| Field | `static readonly StringName SetSpeedScales` | Cached name for the 'SetSpeedScales' method. |
| Field | `static readonly StringName ShouldIgnoreWheelInput` | Cached name for the 'ShouldIgnoreWheelInput' method. |
| Field | `static readonly StringName SmoothMoveAndZoom` | Cached name for the 'SmoothMoveAndZoom' method. |
| Field | `static readonly StringName SmoothPanToWorld` | Cached name for the 'SmoothPanToWorld' method. |
| Field | `static readonly StringName TriggerEdgePanCooldown` | Cached name for the 'TriggerEdgePanCooldown' method. |
| Field | `static readonly StringName UnbindWindow` | Cached name for the 'UnbindWindow' method. |
| Field | `static readonly StringName UpdateEdgePan` | Cached name for the 'UpdateEdgePan' method. |
| Field | `static readonly StringName UpdateWorldBounds` | Cached name for the 'UpdateWorldBounds' method. |

### `GodotTopDownCamera2D.PropertyName` {#type-gframework-godot-camera-godottopdowncamera2d-propertyname}

`public class GodotTopDownCamera2D.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _boundWindow` | Cached name for the '_boundWindow' field. |
| Field | `static readonly StringName _edgePanCooldownRemaining` | Cached name for the '_edgePanCooldownRemaining' field. |
| Field | `static readonly StringName _edgePanEnabled` | Cached name for the '_edgePanEnabled' field. |
| Field | `static readonly StringName _edgePanHoldTime` | Cached name for the '_edgePanHoldTime' field. |
| Field | `static readonly StringName _edgePanSuppressed` | Cached name for the '_edgePanSuppressed' field. |
| Field | `static readonly StringName _hasMouseMovedInViewport` | Cached name for the '_hasMouseMovedInViewport' field. |
| Field | `static readonly StringName _inputBlocked` | Cached name for the '_inputBlocked' field. |
| Field | `static readonly StringName _lastMouseScreen` | Cached name for the '_lastMouseScreen' field. |
| Field | `static readonly StringName _middleDragging` | Cached name for the '_middleDragging' field. |
| Field | `static readonly StringName _minZoom` | Cached name for the '_minZoom' field. |
| Field | `static readonly StringName _mouseInWindow` | Cached name for the '_mouseInWindow' field. |
| Field | `static readonly StringName _panSpeedScale` | Cached name for the '_panSpeedScale' field. |
| Field | `static readonly StringName _panTween` | Cached name for the '_panTween' field. |
| Field | `static readonly StringName _rightDownScreen` | Cached name for the '_rightDownScreen' field. |
| Field | `static readonly StringName _rightDragging` | Cached name for the '_rightDragging' field. |
| Field | `static readonly StringName _rightPending` | Cached name for the '_rightPending' field. |
| Field | `static readonly StringName _worldBounds` | Cached name for the '_worldBounds' field. |
| Field | `static readonly StringName _zoomSpeedScale` | Cached name for the '_zoomSpeedScale' field. |
| Field | `static readonly StringName CurrentMinZoom` | Cached name for the 'CurrentMinZoom' property. |
| Field | `static readonly StringName EdgePanCooldownRemaining` | Cached name for the 'EdgePanCooldownRemaining' property. |
| Field | `static readonly StringName EdgePanEnabled` | Cached name for the 'EdgePanEnabled' property. |
| Field | `static readonly StringName EdgePanHoldTime` | Cached name for the 'EdgePanHoldTime' property. |
| Field | `static readonly StringName EdgePanSuppressed` | Cached name for the 'EdgePanSuppressed' property. |
| Field | `static readonly StringName HasSmoothPanTween` | Cached name for the 'HasSmoothPanTween' property. |
| Field | `static readonly StringName IsDragging` | Cached name for the 'IsDragging' property. |
| Field | `static readonly StringName IsInputBlocked` | Cached name for the 'IsInputBlocked' property. |
| Field | `static readonly StringName IsMouseInWindow` | Cached name for the 'IsMouseInWindow' property. |
| Field | `static readonly StringName PanSpeedScale` | Cached name for the 'PanSpeedScale' property. |
| Field | `static readonly StringName WorldBounds` | Cached name for the 'WorldBounds' property. |
| Field | `static readonly StringName ZoomSpeedScale` | Cached name for the 'ZoomSpeedScale' property. |

### `GodotTopDownCamera2D.SignalName` {#type-gframework-godot-camera-godottopdowncamera2d-signalname}

`public class GodotTopDownCamera2D.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotTopDownCameraOptions` {#type-gframework-godot-camera-godottopdowncameraoptions}

`public sealed class GodotTopDownCameraOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotTopDownCameraOptions()` | — |
| Property | `bool IgnoreWheelOverGui { get; set; }` | — |
| Property | `bool ZoomTowardCursor { get; set; }` | — |
| Property | `float AbsoluteMinZoom { get; set; }` | — |
| Property | `float BoundsPaddingPx { get; set; }` | — |
| Property | `float DefaultFrameZoom { get; set; }` | — |
| Property | `float DefaultMinZoom { get; set; }` | — |
| Property | `float EdgePanMarginPx { get; set; }` | — |
| Property | `float EdgePanRampSeconds { get; set; }` | — |
| Property | `float EdgePanSpeed { get; set; }` | — |
| Property | `float KeyboardPanSpeed { get; set; }` | — |
| Property | `float MaxZoom { get; set; }` | — |
| Property | `float RightDragThresholdPx { get; set; }` | — |
| Property | `float ZoomScaleReferenceExtentPx { get; set; }` | — |
| Property | `float ZoomStep { get; set; }` | — |
| Property | `string? PanDownAction { get; set; }` | — |
| Property | `string? PanLeftAction { get; set; }` | — |
| Property | `string? PanRightAction { get; set; }` | — |
| Property | `string? PanUpAction { get; set; }` | — |

## `GFramework.Godot.Content` {#ns-gframework-godot-content}

### `GodotContentFileResolver` {#type-gframework-godot-content-godotcontentfileresolver}

`public sealed class GodotContentFileResolver`

Resolves loose content files inside one physical package directory. The host supplies the root; package data may supply only relative paths. Symbolic links are rejected so a package cannot redirect reads outside its installation after textual validation.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotContentFileResolver(string rootDirectory)` | Creates a resolver for an existing physical package directory. |
| Method | `string Resolve(string relativePath)` | Resolves a package-relative path without allowing absolute paths, traversal or links. Returns: The validated physical file path. |

### `GodotContentPackDescriptor` {#type-gframework-godot-content-godotcontentpackdescriptor}

`public sealed class GodotContentPackDescriptor`

Identifies an optional native resource pack selected by the host's content plan.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotContentPackDescriptor(string packId, string packageDirectory, string relativePackPath)` | Creates a native pack descriptor; its label is not evidence of trust. |
| Property | `string FilePath { get; }` | Gets the validated physical PCK path. |
| Property | `string PackId { get; }` | Gets the package identity used by the host trust policy. |
| Property | `string ResourceRoot { get; }` | Gets the namespace required for resources exported by this package. |

### `GodotContentPackMounter` {#type-gframework-godot-content-godotcontentpackmounter}

`public sealed class GodotContentPackMounter`

Mounts host-trusted PCKs once during startup, before any of their resources are loaded. Create and use this service on the Godot thread. It validates the complete selection before mounting, disables file replacement and fails closed after a native mount failure. Godot has no matching unmount API: a failed mount session requires process restart.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotContentPackMounter(Func<GodotContentPackDescriptor, string, bool>? trustPolicy)` | Creates a startup mounter; a missing trust policy rejects every native pack. |
| Property | `bool RequiresRestart { get; }` | Gets whether mounting failed after entering the irreversible native operation. |
| Method | `string GetResourcePath(string packId, string relativePath)` | Returns a path inside an already trusted and mounted package's namespace. Returns: A Godot virtual resource path. |
| Method | `void MountAll(IReadOnlyList<GodotContentPackDescriptor> packs)` | Verifies every selected PCK before mounting any, then mounts in effective content order. |

### `GodotLooseContentAssets` {#type-gframework-godot-content-godotloosecontentassets}

`public sealed class GodotLooseContentAssets`

Loads data-mod media through native image/audio decoders rather than ResourceLoader. This entry point never accepts scenes, resources, scripts or assemblies. Call it on the Godot thread and release returned resources after their final native consumer.

> Creates an asset reader restricted to one package directory.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLooseContentAssets(string rootDirectory)` | Loads data-mod media through native image/audio decoders rather than ResourceLoader. This entry point never accepts scenes, resources, scripts or assemblies. Call it on the Godot thread and release returned resources after their final native consumer. |
| Method | `AudioStream LoadAudio(string relativePath)` | Decodes an OGG or WAV stream without loading a native resource file. Returns: A caller-owned audio stream. |
| Method | `ImageTexture LoadTexture(string relativePath)` | Decodes a PNG as a texture without invoking script-bearing resource loaders. Returns: A caller-owned texture. |

## `GFramework.Godot.Coroutine` {#ns-gframework-godot-coroutine}

### `CoroutineNodeExtensions` {#type-gframework-godot-coroutine-coroutinenodeextensions}

`public static class CoroutineNodeExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CoroutineHandle RunCoroutine(IEnumerator<IYieldInstruction> coroutine, Segment segment, string? tag)` | — |
| Method | `CoroutineHandle RunCoroutine(Node owner, Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string? tag, CancellationToken cancellationToken)` | Runs a structured flow in the node's default Supervisor scope. Returns: The flow handle. |
| Method | `CoroutineHandle RunCoroutine(Node owner, IEnumerator<IYieldInstruction> coroutine, Segment segment, string? tag, CancellationToken cancellationToken)` | — |
| Method | `CoroutineScope CreateCoroutineScope(Node owner, CoroutineFailurePolicy policy)` | Creates an independent scope that cannot outlive its node. Returns: The new node-owned scope. |
| Method | `IEnumerator<IYieldInstruction> CancelWith(IEnumerator<IYieldInstruction> coroutine, Node node)` | — |
| Method | `IEnumerator<IYieldInstruction> CancelWith(IEnumerator<IYieldInstruction> coroutine, Node node1, Node node2)` | — |
| Method | `IEnumerator<IYieldInstruction> CancelWith(IEnumerator<IYieldInstruction> coroutine, params Node[] nodes)` | — |

### `GodotCoroutineAsyncExtensions` {#type-gframework-godot-coroutine-godotcoroutineasyncextensions}

`public static class GodotCoroutineAsyncExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `CancellationToken GetTreeExitCancellationToken(Node node)` | — |
| Method | `ValueTask<Variant[]> WaitForSignalAsync(Node node, StringName signal, CancellationToken cancellationToken)` | — |

### `GodotTimeSource` {#type-gframework-godot-coroutine-godottimesource}

`public sealed class GodotTimeSource`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotTimeSource(Func<double> timeProvider, bool useAbsoluteTime)` | — |
| Property | `double CurrentTime { get; }` | — |
| Property | `double DeltaTime { get; }` | — |
| Method | `GodotTimeSource CreateRealtime()` | — |
| Method | `void Reset()` | — |
| Method | `void Update()` | — |

### `Segment` {#type-gframework-godot-coroutine-segment}

`public enum Segment`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `DeferredProcess` | — |
| Field | `PhysicsProcess` | — |
| Field | `Process` | — |
| Field | `ProcessIgnorePause` | — |

### `Timing` {#type-gframework-godot-coroutine-timing}

`public class Timing`

Drives one engine-neutral scheduler from Godot's process, physics and deferred callbacks.

> Control APIs belong to the Godot main thread. A node's Supervisor scope owns its entire task tree; stage changes preserve ownership and pause policy. Deferred denotes idle dispatch, not render completion.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Timing()` | — |
| Property | `int DeferredCoroutines { get; }` | Gets tasks currently assigned to deferred dispatch. |
| Property | `int PhysicsCoroutines { get; }` | Gets tasks currently assigned to physics, regardless of pause policy. |
| Property | `int ProcessCoroutines { get; }` | Gets normal Update task count, including paused and waiting tasks. |
| Property | `int ProcessIgnorePauseCoroutines { get; }` | Gets Update task count for tasks that ignore scene pause. |
| Property | `Timing Instance { get; }` | Gets a default host initialized before deferred mounting, so its first caller can start work immediately. |
| Method | `bool IsNodeAlive(Node? node)` | Determines whether a native node can still own new tasks. Returns: True only for a live attached node not queued for deletion. |
| Method | `bool KillCoroutine(CoroutineHandle handle)` | Cancels a task tree without mounting another host. Returns: Whether an active task was found. |
| Method | `bool PauseCoroutine(CoroutineHandle handle)` | Pauses a task and its owned descendants without mounting another host. Returns: Whether an active task accepted the request. |
| Method | `bool ResumeCoroutine(CoroutineHandle handle)` | Resumes a task while preserving independent child pauses. Returns: Whether a paused task accepted the request. |
| Method | `bool TryGetCoroutineResult(CoroutineHandle handle, out CoroutineResult result)` | Reads a retained result without requiring knowledge of the task's current or original stage. Returns: Whether the host retains the terminal result. |
| Method | `bool TryGetCoroutineSnapshot(CoroutineHandle handle, out CoroutineSnapshot snapshot)` | Queries a running task after any number of stage changes. Returns: Whether the task remains active. |
| Method | `CancellationToken GetTreeExitCancellationToken(Node owner)` | — |
| Method | `CancellationToken GetTreeExitCancellationTokenOnInstance(Node owner)` | — |
| Method | `CoroutineHandle CallDelayed(double delay, Action? action, Node cancelWith, Segment segment)` | Schedules a delayed action whose task tree cannot outlive its node. Returns: The owned task handle or default. |
| Method | `CoroutineHandle CallDelayed(double delay, Action? action, Segment segment)` | Schedules an independent delayed action. Returns: The task handle or default. |
| Method | `CoroutineHandle RunCoroutine(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string? tag, CancellationToken cancellationToken)` | Runs a structured flow factory on the default host. Returns: The flow handle. |
| Method | `CoroutineHandle RunCoroutine(IEnumerator<IYieldInstruction> coroutine, Segment segment, string? tag, CancellationToken cancellationToken)` | Runs an independent iterator on the default host. Returns: The task handle, or default for rejected input. |
| Method | `CoroutineHandle RunCoroutineOnInstance(Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string? tag, CancellationToken cancellationToken)` | Runs a structured flow factory on this host. Returns: The task handle. |
| Method | `CoroutineHandle RunCoroutineOnInstance(IEnumerator<IYieldInstruction>? coroutine, Segment segment, string? tag, CancellationToken cancellationToken)` | Runs an independent iterator on this host, consuming any node-bound cancellation. Returns: The task handle or default. |
| Method | `CoroutineHandle RunGameCoroutine(IEnumerator<IYieldInstruction> coroutine, string? tag)` | Runs an independent game task that freezes during scene pause. Returns: The task handle. |
| Method | `CoroutineHandle RunOwnedCoroutine(Node owner, Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string? tag, CancellationToken cancellationToken)` | Runs a structured flow within a node's Supervisor scope. Returns: The flow handle. |
| Method | `CoroutineHandle RunOwnedCoroutine(Node owner, IEnumerator<IYieldInstruction> coroutine, Segment segment, string? tag, CancellationToken cancellationToken)` | Runs an iterator owned by a node's Supervisor scope, including descendants. Returns: The task handle. |
| Method | `CoroutineHandle RunOwnedCoroutineOnInstance(Node? owner, Func<CoroutineContext, IEnumerator<IYieldInstruction>> factory, Segment segment, string? tag, CancellationToken cancellationToken)` | Runs a structured flow in the owner's default Supervisor scope. Returns: The flow handle, or default for an unavailable owner. |
| Method | `CoroutineHandle RunOwnedCoroutineOnInstance(Node? owner, IEnumerator<IYieldInstruction>? coroutine, Segment segment, string? tag, CancellationToken cancellationToken)` | Runs an iterator in the owner's default Supervisor scope. Returns: The task handle, or default for an unavailable owner. |
| Method | `CoroutineHandle RunUiCoroutine(IEnumerator<IYieldInstruction> coroutine, string? tag)` | Runs an independent UI task that continues during scene pause. Returns: The task handle. |
| Method | `CoroutineScope CreateScope(Node owner, CoroutineFailurePolicy policy)` | Creates an independent node-owned scope with an explicit, immutable failure policy. Returns: A scope whose disposal or owner exit cancels all of its tasks and descendants. |
| Method | `CoroutineScope CreateScopeOnInstance(Node owner, CoroutineFailurePolicy policy)` | Creates an explicitly configured scope owned by a node on this host. Returns: The newly created independent scope. |
| Method | `double GetGroupTimeScale(string group)` | — |
| Method | `double GetGroupTimeScaleOnInstance(string group)` | — |
| Method | `int GetOwnedCoroutineCount(Node owner)` | Counts every active owned task, including descendants and explicitly configured scopes. Returns: The active owned task count across current hosts. |
| Method | `int KillAllCoroutines()` | Cancels every current host's tasks without creating a singleton as a side effect. Returns: The number of active tasks before cancellation. |
| Method | `int KillCoroutines(Node owner)` | Cancels all scopes owned by a node across active hosts without detaching lifetime ownership. Returns: The number of active owned tasks cancelled. |
| Method | `int KillCoroutines(string tag)` | Cancels tagged tasks on all registered hosts. Returns: The number of accepted matching root requests. |
| Method | `Task<CoroutineResult> WaitForResultAsync(CoroutineHandle handle)` | Observes a task's eventual result; acquire it before host exit to retain its outcome after teardown. Returns: The immutable result, or Unknown if the host or retained history is unavailable. |
| Method | `Timing? GetInstance(long schedulerId)` | Looks up a scheduler identity, which is never reused when a node re-enters the tree. Returns: The host or null after teardown. |
| Method | `ValueTask DelayAsync(double seconds, Segment segment, bool realtime, CancellationToken ct)` | — |
| Method | `ValueTask DelayOnInstanceAsync(double seconds, Segment segment, bool realtime, CancellationToken ct)` | — |
| Method | `ValueTask WaitFramesAsync(int frames, Segment segment, CancellationToken ct)` | — |
| Method | `ValueTask WaitFramesOnInstanceAsync(int frames, Segment segment, CancellationToken ct)` | — |
| Method | `ValueTask WaitNextFrameAsync(Segment segment, CancellationToken ct)` | — |
| Method | `ValueTask WaitNextFrameOnInstanceAsync(Segment segment, CancellationToken ct)` | — |
| Method | `void _EnterTree()` | Initializes each native entry, including re-entry after an earlier tree exit. |
| Method | `void _ExitTree()` | Cancels scopes and removes the scheduler identity on native tree exit. |
| Method | `void _PhysicsProcess(double delta)` | Applies the same pause policy to physics as to other stages. |
| Method | `void _Process(double delta)` | Advances Update while paused as well, allowing cancellation cleanup to run. |
| Method | `void _Ready()` | Idempotently initializes manually mounted hosts. |
| Method | `void Prewarm()` | Initializes the default host before its first business operation. |
| Method | `void ResetGroupTimeScale(string group)` | — |
| Method | `void ResetGroupTimeScaleOnInstance(string group)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SetGroupTimeScale(string group, double timeScale)` | — |
| Method | `void SetGroupTimeScaleOnInstance(string group, double timeScale)` | — |

### `Timing.GodotInternal` {#type-gframework-godot-coroutine-timing-godotinternal}

`protected static class Timing.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `Timing.MethodName` {#type-gframework-godot-coroutine-timing-methodname}

`public class Timing.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _PhysicsProcess` | Cached name for the '_PhysicsProcess' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName AdvancePhysicsFrameForTests` | Cached name for the 'AdvancePhysicsFrameForTests' method. |
| Field | `static readonly StringName AdvanceProcessFrameForTests` | Cached name for the 'AdvanceProcessFrameForTests' method. |
| Field | `static readonly StringName CancelOwnedScopes` | Cached name for the 'CancelOwnedScopes' method. |
| Field | `static readonly StringName DefaultDeltaProvider` | Cached name for the 'DefaultDeltaProvider' method. |
| Field | `static readonly StringName DisposeForTests` | Cached name for the 'DisposeForTests' method. |
| Field | `static readonly StringName DisposeOwnedScopes` | Cached name for the 'DisposeOwnedScopes' method. |
| Field | `static readonly StringName DisposeScheduler` | Cached name for the 'DisposeScheduler' method. |
| Field | `static readonly StringName EnumerateActiveInstances` | Cached name for the 'EnumerateActiveInstances' method. |
| Field | `static readonly StringName GetGroupTimeScale` | Cached name for the 'GetGroupTimeScale' method. |
| Field | `static readonly StringName GetGroupTimeScaleOnInstance` | Cached name for the 'GetGroupTimeScaleOnInstance' method. |
| Field | `static readonly StringName GetInstance` | Cached name for the 'GetInstance' method. |
| Field | `static readonly StringName GetOwnedCoroutineCount` | Cached name for the 'GetOwnedCoroutineCount' method. |
| Field | `static readonly StringName GetStage` | Cached name for the 'GetStage' method. |
| Field | `static readonly StringName HandleOwnerExited` | Cached name for the 'HandleOwnerExited' method. |
| Field | `static readonly StringName HandleOwnerExiting` | Cached name for the 'HandleOwnerExiting' method. |
| Field | `static readonly StringName InitializeScheduler` | Cached name for the 'InitializeScheduler' method. |
| Field | `static readonly StringName IsNodeAlive` | Cached name for the 'IsNodeAlive' method. |
| Field | `static readonly StringName KillAllCoroutines` | Cached name for the 'KillAllCoroutines' method. |
| Field | `static readonly StringName KillCoroutines` | Cached name for the 'KillCoroutines' method. |
| Field | `static readonly StringName MountDefaultHost` | Cached name for the 'MountDefaultHost' method. |
| Field | `static readonly StringName Prewarm` | Cached name for the 'Prewarm' method. |
| Field | `static readonly StringName ProcessDeferred` | Cached name for the 'ProcessDeferred' method. |
| Field | `static readonly StringName ResetGroupTimeScale` | Cached name for the 'ResetGroupTimeScale' method. |
| Field | `static readonly StringName ResetGroupTimeScaleOnInstance` | Cached name for the 'ResetGroupTimeScaleOnInstance' method. |
| Field | `static readonly StringName SetGroupTimeScale` | Cached name for the 'SetGroupTimeScale' method. |
| Field | `static readonly StringName SetGroupTimeScaleOnInstance` | Cached name for the 'SetGroupTimeScaleOnInstance' method. |

### `Timing.PropertyName` {#type-gframework-godot-coroutine-timing-propertyname}

`public class Timing.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _deferredPending` | Cached name for the '_deferredPending' field. |
| Field | `static readonly StringName _isStopping` | Cached name for the '_isStopping' field. |
| Field | `static readonly StringName _processDelta` | Cached name for the '_processDelta' field. |
| Field | `static readonly StringName DeferredCoroutines` | Cached name for the 'DeferredCoroutines' property. |
| Field | `static readonly StringName PhysicsCoroutines` | Cached name for the 'PhysicsCoroutines' property. |
| Field | `static readonly StringName ProcessCoroutines` | Cached name for the 'ProcessCoroutines' property. |
| Field | `static readonly StringName ProcessIgnorePauseCoroutines` | Cached name for the 'ProcessIgnorePauseCoroutines' property. |

### `Timing.SignalName` {#type-gframework-godot-coroutine-timing-signalname}

`public class Timing.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

## `GFramework.Godot.Data` {#ns-gframework-godot-data}

### `GodotAssetCache` {#type-gframework-godot-data-godotassetcache}

`public sealed class GodotAssetCache`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAssetCache(IGodotResourceLoaderBackend? backend, bool cacheMissing)` | — |
| Property | `int CachedResourceCount { get; }` | — |
| Property | `int CachedVariantCount { get; }` | — |
| Method | `bool Invalidate(string resourcePath)` | — |
| Method | `bool InvalidateMetadata<TKey, TValue>(TKey key)` | — |
| Method | `bool InvalidateVariant<TKey, TValue>(TKey key)` | — |
| Method | `bool TryGet<TResource>(string resourcePath, out TResource? resource)` | — |
| Method | `bool TryGetAudioStream(string resourcePath, out AudioStream? stream)` | — |
| Method | `bool TryGetFont(string resourcePath, out Font? font)` | — |
| Method | `bool TryGetOrAddVariant<TKey, TValue>(TKey key, Func<TKey, TValue?> factory, out TValue? value)` | — |
| Method | `bool TryGetShader(string resourcePath, out Shader? shader)` | — |
| Method | `bool TryGetTexture(string resourcePath, out Texture2D? texture)` | — |
| Method | `ShaderMaterial? TryCreateShaderMaterial(string resourcePath)` | — |
| Method | `TValue GetOrAddMetadata<TKey, TValue>(TKey key, Func<TKey, TValue> factory)` | — |
| Method | `void Clear()` | — |
| Method | `void Dispose()` | Inherited documentation. |

### `GodotResourceLoaderBackend` {#type-gframework-godot-data-godotresourceloaderbackend}

`public sealed class GodotResourceLoaderBackend`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `GodotResourceLoaderBackend Instance { get; }` | — |
| Method | `bool Exists(string resourcePath)` | Inherited documentation. |
| Method | `object? Load(string resourcePath, Type resourceType)` | Inherited documentation. |

### `GodotResourceRepository<TKey, TResource>` {#type-gframework-godot-data-godotresourcerepository-2}

`public class GodotResourceRepository<TKey, TResource>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotResourceRepository(ILogger<GodotResourceRepository<TKey, TResource>>? logger)` | — |
| Method | `bool Contains(TKey key)` | — |
| Method | `bool TryGet(TKey key, out TResource value)` | — |
| Method | `IReadOnlyCollection<TResource> GetAll()` | — |
| Method | `TResource Get(TKey key)` | — |
| Method | `void Add(TKey key, TResource value)` | — |
| Method | `void Clear()` | — |
| Method | `void LoadFromPath(IEnumerable<string> paths)` | — |
| Method | `void LoadFromPath(params string[] paths)` | — |
| Method | `void LoadFromPathRecursive(IEnumerable<string> paths)` | — |
| Method | `void LoadFromPathRecursive(params string[] paths)` | — |
| Method | `void Remove(TKey key)` | — |

### `GodotThreadedLoadProgress` {#type-gframework-godot-data-godotthreadedloadprogress}

`public readonly struct GodotThreadedLoadProgress`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotThreadedLoadProgress(string ResourcePath, float Progress, GodotThreadedLoadStatus Status)` | — |
| Property | `float Progress { get; init; }` | — |
| Property | `GodotThreadedLoadStatus Status { get; init; }` | — |
| Property | `string ResourcePath { get; init; }` | — |

### `GodotThreadedLoadStatus` {#type-gframework-godot-data-godotthreadedloadstatus}

`public enum GodotThreadedLoadStatus`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Failed` | — |
| Field | `InProgress` | — |
| Field | `InvalidResource` | — |
| Field | `Loaded` | — |

### `GodotThreadedResourceLoader` {#type-gframework-godot-data-godotthreadedresourceloader}

`public sealed class GodotThreadedResourceLoader`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotThreadedResourceLoader(IGodotThreadedResourceLoaderBackend? backend, Func<TimeSpan, CancellationToken, Task>? delayAsync, TimeSpan? pollInterval)` | — |
| Method | `Task<Node> LoadSceneAdditiveAsync(string scenePath, Node parent, IProgress<GodotThreadedLoadProgress>? progress, bool useSubThreads, ResourceLoader.CacheMode cacheMode, CancellationToken cancellationToken)` | — |
| Method | `Task<TNode> LoadAdditiveAsync<TScene, TNode>(string scenePath, Func<TScene, TNode> instantiate, Action<TNode> attach, IProgress<GodotThreadedLoadProgress>? progress, bool useSubThreads, ResourceLoader.CacheMode cacheMode, CancellationToken cancellationToken)` | — |
| Method | `Task<TResource> LoadAsync<TResource>(string resourcePath, IProgress<GodotThreadedLoadProgress>? progress, string typeHint, bool useSubThreads, ResourceLoader.CacheMode cacheMode, CancellationToken cancellationToken)` | — |
| Field | `static readonly TimeSpan DefaultPollInterval` | — |

### `GodotThreadedResourceLoaderBackend` {#type-gframework-godot-data-godotthreadedresourceloaderbackend}

`public sealed class GodotThreadedResourceLoaderBackend`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `GodotThreadedResourceLoaderBackend Instance { get; }` | — |
| Method | `Error RequestLoad(string resourcePath, string typeHint, bool useSubThreads, ResourceLoader.CacheMode cacheMode)` | Inherited documentation. |
| Method | `GodotThreadedLoadStatus GetStatus(string resourcePath, out float progress)` | Inherited documentation. |
| Method | `object? GetResource(string resourcePath)` | Inherited documentation. |

### `IGodotResourceLoaderBackend` {#type-gframework-godot-data-igodotresourceloaderbackend}

`public interface IGodotResourceLoaderBackend`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool Exists(string resourcePath)` | — |
| Method | `object? Load(string resourcePath, Type resourceType)` | — |

### `IGodotThreadedResourceLoaderBackend` {#type-gframework-godot-data-igodotthreadedresourceloaderbackend}

`public interface IGodotThreadedResourceLoaderBackend`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Error RequestLoad(string resourcePath, string typeHint, bool useSubThreads, ResourceLoader.CacheMode cacheMode)` | — |
| Method | `GodotThreadedLoadStatus GetStatus(string resourcePath, out float progress)` | — |
| Method | `object? GetResource(string resourcePath)` | — |

### `IResourceRepository<TKey, TResource>` {#type-gframework-godot-data-iresourcerepository-2}

`public interface IResourceRepository<TKey, TResource>`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void LoadFromPath(IEnumerable<string> paths)` | — |
| Method | `void LoadFromPath(params string[] paths)` | — |
| Method | `void LoadFromPathRecursive(IEnumerable<string> paths)` | — |
| Method | `void LoadFromPathRecursive(params string[] paths)` | — |

## `GFramework.Godot.Diagnostics` {#ns-gframework-godot-diagnostics}

### `DiagnosticLogFileSnapshot` {#type-gframework-godot-diagnostics-diagnosticlogfilesnapshot}

`public sealed class DiagnosticLogFileSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticLogFileSnapshot(string FileName, string Content, DateTime LastWriteTimeUtc)` | — |
| Property | `DateTime LastWriteTimeUtc { get; init; }` | — |
| Property | `string Content { get; init; }` | — |
| Property | `string FileName { get; init; }` | — |

### `GodotDiagnosticEnvironmentCollector` {#type-gframework-godot-diagnostics-godotdiagnosticenvironmentcollector}

`public static class GodotDiagnosticEnvironmentCollector`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GodotEnvironmentSummary CollectCurrent()` | — |
| Method | `IReadOnlyList<DiagnosticBundleEntry> BuildBundleEntries(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot, IReadOnlyList<string>? warningLines, IEnumerable<DiagnosticBundleEntry>? extraEntries)` | — |
| Method | `string FormatSummaryDocument(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot)` | — |
| Method | `string FormatWarningsDocument(IReadOnlyList<string>? warningLines)` | — |
| Method | `string SanitizeSingleLine(string? raw, string fallback)` | — |

### `GodotDiagnosticExportResult` {#type-gframework-godot-diagnostics-godotdiagnosticexportresult}

`public sealed class GodotDiagnosticExportResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDiagnosticExportResult(bool Succeeded, string FilePath, string FileNameOrError, long ByteLength, int ExportIndex)` | — |
| Property | `bool Succeeded { get; init; }` | — |
| Property | `int ExportIndex { get; init; }` | — |
| Property | `long ByteLength { get; init; }` | — |
| Property | `string FileNameOrError { get; init; }` | — |
| Property | `string FilePath { get; init; }` | — |

### `GodotDiagnosticsCoordinator` {#type-gframework-godot-diagnostics-godotdiagnosticscoordinator}

`public sealed class GodotDiagnosticsCoordinator`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDiagnosticsCoordinator(string rootDirectory, string appVersion, bool skipEngineLogCollection, int maxRetainedSessions, int maxExportedRecentSessions, int maxEventEntries, string? sessionId, DateTime? startedUtc)` | — |
| Property | `DiagnosticEventRingBuffer Events { get; }` | — |
| Property | `DiagnosticExportWatermark Watermark { get; }` | — |
| Property | `DiagnosticSessionMetadata? PreviousUncleanSession { get; }` | — |
| Property | `string PerfLogsDirectory { get; }` | — |
| Property | `string RootDirectory { get; }` | — |
| Property | `string SessionDirectory { get; }` | — |
| Property | `string SessionId { get; }` | — |
| Method | `bool TryWriteArtifact(string relativeFileName, string content)` | — |
| Method | `bool WriteCrashReport(Exception? exception, string? contextSummary)` | — |
| Method | `DiagnosticEventEntry? RecordEvent(string category, string severity, string message)` | — |
| Method | `GodotDiagnosticExportResult ExportBundle(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry> entries, int exportIndex, DateTime generatedUtc, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride)` | — |
| Method | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc)` | — |
| Method | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc)` | — |
| Method | `string? FormatPreviousUncleanSummaryLine()` | — |
| Method | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, CancellationToken cancellationToken)` | — |
| Method | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, CancellationToken cancellationToken)` | — |
| Method | `Task<ValueTuple<long, string>> AppendEngineAndRecentSessionEntriesAsync(ICollection<DiagnosticBundleEntry> entries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, long previousLogByteOffset, int maxCurrentLogTailBytes, int maxPreviousLogTailBytes, int maxDeltaLogSliceBytes, int flushTimeoutMs, CancellationToken cancellationToken)` | — |
| Method | `void AppendEngineAndRecentSessionEntries(ICollection<DiagnosticBundleEntry> entries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, long previousLogByteOffset, out long currentLogByteLength, out string logDeltaSlice, int maxCurrentLogTailBytes, int maxPreviousLogTailBytes, int maxDeltaLogSliceBytes)` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void ExportBundleAsync(string fileNamePrefix, Func<IReadOnlyList<DiagnosticBundleEntry>> captureEntries, Action<GodotDiagnosticExportResult> onCompleted, int exportIndex, DateTime generatedUtc, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride)` | — |
| Method | `void MarkCleanShutdown()` | — |

### `GodotEngineLogCollector` {#type-gframework-godot-diagnostics-godotenginelogcollector}

`public static class GodotEngineLogCollector`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string ReadSliceSince(string logsDirectory, long previousByteOffset, out long currentByteLength, int maxSliceBytes, bool sanitize)` | — |
| Method | `ValueTuple<DiagnosticLogFileSnapshot?, DiagnosticLogFileSnapshot?> CollectCurrent(int maxBytesPerFile, bool sanitize)` | — |
| Method | `ValueTuple<DiagnosticLogFileSnapshot?, DiagnosticLogFileSnapshot?> CollectFromDirectory(string logsDirectory, int maxBytesPerFile, bool sanitize)` | — |

### `GodotEnvironmentSummary` {#type-gframework-godot-diagnostics-godotenvironmentsummary}

`public sealed class GodotEnvironmentSummary`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotEnvironmentSummary(string ApplicationVersion, string BuildConfiguration, string GodotVersion, string PlatformName, int ProcessorCount, string RenderingMethod, string VideoAdapterName)` | — |
| Property | `int ProcessorCount { get; init; }` | — |
| Property | `string ApplicationVersion { get; init; }` | — |
| Property | `string BuildConfiguration { get; init; }` | — |
| Property | `string GodotVersion { get; init; }` | — |
| Property | `string PlatformName { get; init; }` | — |
| Property | `string RenderingMethod { get; init; }` | — |
| Property | `string VideoAdapterName { get; init; }` | — |

### `GodotPerformanceMonitorNode` {#type-gframework-godot-diagnostics-godotperformancemonitornode}

`public class GodotPerformanceMonitorNode`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotPerformanceMonitorNode()` | — |
| Property | `bool EmitGodotWarnings { get; set; }` | — |
| Property | `bool SuppressOnFocusLoss { get; set; }` | — |
| Property | `DateTime ProcessStartUtc { get; }` | — |
| Property | `double GaugeSampleIntervalSeconds { get; set; }` | — |
| Property | `Func<PerformanceAlert, RuntimePerformanceSnapshot, string>? AlertFormatter { get; set; }` | — |
| Property | `Func<string>? SessionLogHeaderProvider { get; set; }` | — |
| Property | `int MaxBufferedWarningLines { get; set; }` | — |
| Property | `int MaxRetainedLogFiles { get; set; }` | — |
| Property | `int StartupWarmupFrames { get; set; }` | — |
| Property | `IRuntimePerformanceMonitor Monitor { get; set; }` | — |
| Property | `string SessionId { get; set; }` | — |
| Property | `string? LogDirectoryPath { get; set; }` | — |
| Property | `string? SessionLogFilePath { get; }` | — |
| Method | `IReadOnlyList<string> GetBufferedWarningLines()` | — |
| Method | `RuntimePerformanceSnapshot CaptureSnapshotWithEngineGauges()` | — |
| Method | `Task<bool> FlushLogWriterAsync(int timeoutMs, CancellationToken cancellationToken)` | — |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Notification(int what)` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void ClearBufferedWarningLines()` | — |
| Method | `void ConfigureMonitor(Action<RuntimePerformanceOptions> configure)` | — |
| Method | `void FlushLogWriter(int timeoutMs)` | — |
| Method | `void Reset()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SampleEngineGauges()` | — |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SetMonitoringEnabled(bool enabled)` | — |

### `GodotPerformanceMonitorNode.GodotInternal` {#type-gframework-godot-diagnostics-godotperformancemonitornode-godotinternal}

`protected static class GodotPerformanceMonitorNode.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotPerformanceMonitorNode.MethodName` {#type-gframework-godot-diagnostics-godotperformancemonitornode-methodname}

`public class GodotPerformanceMonitorNode.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Notification` | Cached name for the '_Notification' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName AppendSessionLogLine` | Cached name for the 'AppendSessionLogLine' method. |
| Field | `static readonly StringName ApplyFocusSuppression` | Cached name for the 'ApplyFocusSuppression' method. |
| Field | `static readonly StringName ApplyStartupWarmupFramesIfConfigured` | Cached name for the 'ApplyStartupWarmupFramesIfConfigured' method. |
| Field | `static readonly StringName AttachAlertSubscription` | Cached name for the 'AttachAlertSubscription' method. |
| Field | `static readonly StringName ClearBufferedWarningLines` | Cached name for the 'ClearBufferedWarningLines' method. |
| Field | `static readonly StringName DetachAlertSubscription` | Cached name for the 'DetachAlertSubscription' method. |
| Field | `static readonly StringName EnqueueSessionLogLine` | Cached name for the 'EnqueueSessionLogLine' method. |
| Field | `static readonly StringName EnsureSessionHeaderCapturedOnCallerThread` | Cached name for the 'EnsureSessionHeaderCapturedOnCallerThread' method. |
| Field | `static readonly StringName FlushLogWriter` | Cached name for the 'FlushLogWriter' method. |
| Field | `static readonly StringName IsOnMainThread` | Cached name for the 'IsOnMainThread' method. |
| Field | `static readonly StringName PruneOldLogs` | Cached name for the 'PruneOldLogs' method. |
| Field | `static readonly StringName ReleaseFocusSuppression` | Cached name for the 'ReleaseFocusSuppression' method. |
| Field | `static readonly StringName Reset` | Cached name for the 'Reset' method. |
| Field | `static readonly StringName SampleEngineGauges` | Cached name for the 'SampleEngineGauges' method. |
| Field | `static readonly StringName SanitizeSessionId` | Cached name for the 'SanitizeSessionId' method. |
| Field | `static readonly StringName SetMonitoringEnabled` | Cached name for the 'SetMonitoringEnabled' method. |

### `GodotPerformanceMonitorNode.PropertyName` {#type-gframework-godot-diagnostics-godotperformancemonitornode-propertyname}

`public class GodotPerformanceMonitorNode.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _applicationFocused` | Cached name for the '_applicationFocused' field. |
| Field | `static readonly StringName _capturedSessionHeader` | Cached name for the '_capturedSessionHeader' field. |
| Field | `static readonly StringName _focusSuppressionActive` | Cached name for the '_focusSuppressionActive' field. |
| Field | `static readonly StringName _gaugeAccumulator` | Cached name for the '_gaugeAccumulator' field. |
| Field | `static readonly StringName _hasPendingStartupWarmup` | Cached name for the '_hasPendingStartupWarmup' field. |
| Field | `static readonly StringName _lastProcessTimestamp` | Cached name for the '_lastProcessTimestamp' field. |
| Field | `static readonly StringName _mainThreadId` | Cached name for the '_mainThreadId' field. |
| Field | `static readonly StringName _sessionHeaderCaptured` | Cached name for the '_sessionHeaderCaptured' field. |
| Field | `static readonly StringName _sessionId` | Cached name for the '_sessionId' field. |
| Field | `static readonly StringName _sessionLogFilePath` | Cached name for the '_sessionLogFilePath' field. |
| Field | `static readonly StringName _startupWarmupFrames` | Cached name for the '_startupWarmupFrames' field. |
| Field | `static readonly StringName _subscribed` | Cached name for the '_subscribed' field. |
| Field | `static readonly StringName _suppressOnFocusLoss` | Cached name for the '_suppressOnFocusLoss' field. |
| Field | `static readonly StringName EmitGodotWarnings` | Cached name for the 'EmitGodotWarnings' property. |
| Field | `static readonly StringName GaugeSampleIntervalSeconds` | Cached name for the 'GaugeSampleIntervalSeconds' property. |
| Field | `static readonly StringName LogDirectoryPath` | Cached name for the 'LogDirectoryPath' property. |
| Field | `static readonly StringName MaxBufferedWarningLines` | Cached name for the 'MaxBufferedWarningLines' property. |
| Field | `static readonly StringName MaxRetainedLogFiles` | Cached name for the 'MaxRetainedLogFiles' property. |
| Field | `static readonly StringName SessionId` | Cached name for the 'SessionId' property. |
| Field | `static readonly StringName SessionLogFilePath` | Cached name for the 'SessionLogFilePath' property. |
| Field | `static readonly StringName StartupWarmupFrames` | Cached name for the 'StartupWarmupFrames' property. |
| Field | `static readonly StringName SuppressOnFocusLoss` | Cached name for the 'SuppressOnFocusLoss' property. |

### `GodotPerformanceMonitorNode.SignalName` {#type-gframework-godot-diagnostics-godotperformancemonitornode-signalname}

`public class GodotPerformanceMonitorNode.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

## `GFramework.Godot.Extensions` {#ns-gframework-godot-extensions}

### `GodotPathExtensions` {#type-gframework-godot-extensions-godotpathextensions}

`public static class GodotPathExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool IsGodotPath(string path)` | — |
| Method | `bool IsResPath(string path)` | — |
| Method | `bool IsUserPath(string path)` | — |

### `NodeExtensions` {#type-gframework-godot-extensions-nodeextensions}

`public static class NodeExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool IsInvalidNode(Node? node)` | — |
| Method | `bool IsValidNode(Node? node)` | — |
| Method | `Node GetRootNodeX(Node node)` | — |
| Method | `T GetOrCreateNode<T>(Node node, string path)` | — |
| Method | `T OfType<T>(Node? node)` | — |
| Method | `T? FindChildX<T>(Node node, string name, bool recursive)` | — |
| Method | `T? GetParentX<T>(Node node)` | — |
| Method | `Task AddChildXAsync(Node parent, Node child)` | — |
| Method | `Task WaitUntilReadyAsync(Node node)` | — |
| Method | `void DisableInput(Node node)` | — |
| Method | `void EnableInput(Node node)` | — |
| Method | `void ForEachChild<T>(Node node, Action<T> action)` | — |
| Method | `void FreeX(Node? node)` | — |
| Method | `void LogNodePath(Node node)` | — |
| Method | `void Paused(Node node, bool paused)` | — |
| Method | `void PrintTreeX(Node node, string indent)` | — |
| Method | `void QueueFreeX(Node? node)` | — |
| Method | `void SafeCallDeferred(Node? node, string method)` | — |
| Method | `void SetInputAsHandled(Node node)` | — |
| Method | `void WaitUntilReady(Node node, Action callback)` | — |

### `SubscriptionExtensions` {#type-gframework-godot-extensions-subscriptionextensions}

`public static class SubscriptionExtensions`

Explicitly attach a subscription lifetime to a Godot node's current tree membership.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IDisposable DisposeWhenNodeExits(IDisposable subscription, Node node)` | Dispose a token on tree exit, or detach early through the returned token. Returns: A token that detaches both the node hook and the owned subscription once. |

## `GFramework.Godot.Extensions.Signal` {#ns-gframework-godot-extensions-signal}

### `SignalBuilder` {#type-gframework-godot-extensions-signal-signalbuilder}

`public sealed class SignalBuilder`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalBuilder(GodotObject target, StringName signal)` | — |
| Method | `GodotObject End()` | — |
| Method | `SignalBuilder To(Callable callable, GodotObject.ConnectFlags? flags)` | — |
| Method | `SignalBuilder ToAndCall(Callable callable, GodotObject.ConnectFlags? flags, params Variant[] args)` | — |
| Method | `SignalBuilder WithFlags(GodotObject.ConnectFlags flags)` | — |

### `SignalFluentExtensions` {#type-gframework-godot-extensions-signal-signalfluentextensions}

`public static class SignalFluentExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `SignalBuilder Signal(GodotObject object, StringName signal)` | — |

## `GFramework.Godot.Host` {#ns-gframework-godot-host}

### `GodotGameHost` {#type-gframework-godot-host-godotgamehost}

`public abstract class GodotGameHost`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotGameHost()` | — |
| Property | `bool IsApplicationFocused { get; }` | — |
| Property | `bool SyncDefaultThemeFallback { get; }` | — |
| Property | `double ReconcileFocusIntervalSeconds { get; set; }` | — |
| Property | `GodotHostLifecycle Lifecycle { get; }` | — |
| Property | `GodotUiRoot UiRoot { get; }` | — |
| Property | `IGameDispatcher Dispatcher { get; }` | — |
| Property | `IReadOnlyCollection<StringName> HeldActionsToReleaseOnFocusLoss { get; set; }` | — |
| Property | `Node SceneMountRoot { get; }` | — |
| Method | `bool RequestAction(Func<Task> action)` | — |
| Method | `GodotUiRoot CreateUiRoot()` | — |
| Method | `IGameDispatcher CreateDispatcher()` | — |
| Method | `Node CreateSceneMountRoot()` | — |
| Method | `Task DetachUiRootAsync(int settleFrames)` | — |
| Method | `Task NextFrameAsync()` | — |
| Method | `Task OnHostShutdownAsync()` | — |
| Method | `Task OnHostStartupAsync(IGameDispatcher dispatcher)` | — |
| Method | `Task RequestQuitAsync()` | — |
| Method | `Task<bool> ConfirmShutdownAsync()` | — |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Notification(int what)` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void AddScene(ISceneBehavior scene)` | Inherited documentation. |
| Method | `void ForceQuit()` | — |
| Method | `void OnApplicationFocusChanged(bool focused)` | — |
| Method | `void OnHostFailure(Exception exception)` | — |
| Method | `void OnHostProcess(double delta)` | — |
| Method | `void OnPostStartup()` | — |
| Method | `void ReleaseActions(IEnumerable<StringName> actions)` | — |
| Method | `void RemoveScene(ISceneBehavior scene)` | Inherited documentation. |
| Method | `void RequestQuit()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Event | `event EventHandler<HostApplicationFocusChangedEventArgs>? ApplicationFocusChanged` | — |

### `GodotGameHost.GodotInternal` {#type-gframework-godot-host-godotgamehost-godotinternal}

`protected static class GodotGameHost.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotGameHost.MethodName` {#type-gframework-godot-host-godotgamehost-methodname}

`public class GodotGameHost.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Notification` | Cached name for the '_Notification' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName CreateSceneMountRoot` | Cached name for the 'CreateSceneMountRoot' method. |
| Field | `static readonly StringName CreateUiRoot` | Cached name for the 'CreateUiRoot' method. |
| Field | `static readonly StringName DetachHostSubscriptions` | Cached name for the 'DetachHostSubscriptions' method. |
| Field | `static readonly StringName ForceQuit` | Cached name for the 'ForceQuit' method. |
| Field | `static readonly StringName HandleWindowFocusEntered` | Cached name for the 'HandleWindowFocusEntered' method. |
| Field | `static readonly StringName HandleWindowFocusExited` | Cached name for the 'HandleWindowFocusExited' method. |
| Field | `static readonly StringName IsHeadlessDisplayServer` | Cached name for the 'IsHeadlessDisplayServer' method. |
| Field | `static readonly StringName OnApplicationFocusChanged` | Cached name for the 'OnApplicationFocusChanged' method. |
| Field | `static readonly StringName OnHostProcess` | Cached name for the 'OnHostProcess' method. |
| Field | `static readonly StringName OnPostStartup` | Cached name for the 'OnPostStartup' method. |
| Field | `static readonly StringName QuitTree` | Cached name for the 'QuitTree' method. |
| Field | `static readonly StringName ReconcileFocusIfNeeded` | Cached name for the 'ReconcileFocusIfNeeded' method. |
| Field | `static readonly StringName RequestQuit` | Cached name for the 'RequestQuit' method. |
| Field | `static readonly StringName UpdateApplicationFocus` | Cached name for the 'UpdateApplicationFocus' method. |

### `GodotGameHost.PropertyName` {#type-gframework-godot-host-godotgamehost-propertyname}

`public class GodotGameHost.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _focusReconcileElapsed` | Cached name for the '_focusReconcileElapsed' field. |
| Field | `static readonly StringName _hostSubscriptionsAttached` | Cached name for the '_hostSubscriptionsAttached' field. |
| Field | `static readonly StringName _postStartupTriggered` | Cached name for the '_postStartupTriggered' field. |
| Field | `static readonly StringName _subscribedWindow` | Cached name for the '_subscribedWindow' field. |
| Field | `static readonly StringName IsApplicationFocused` | Cached name for the 'IsApplicationFocused' property. |
| Field | `static readonly StringName ReconcileFocusIntervalSeconds` | Cached name for the 'ReconcileFocusIntervalSeconds' property. |
| Field | `static readonly StringName SceneMountRoot` | Cached name for the 'SceneMountRoot' property. |
| Field | `static readonly StringName SyncDefaultThemeFallback` | Cached name for the 'SyncDefaultThemeFallback' property. |
| Field | `static readonly StringName UiRoot` | Cached name for the 'UiRoot' property. |

### `GodotGameHost.SignalName` {#type-gframework-godot-host-godotgamehost-signalname}

`public class GodotGameHost.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotHostLifecycle` {#type-gframework-godot-host-godothostlifecycle}

`public sealed class GodotHostLifecycle`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotHostLifecycle()` | — |
| Property | `bool HasFailed { get; }` | — |
| Property | `bool IsActionRunning { get; }` | — |
| Property | `bool IsClosing { get; }` | — |
| Property | `bool IsReady { get; }` | — |
| Property | `bool IsStarted { get; }` | — |
| Property | `bool IsStartupCompleted { get; }` | — |
| Property | `Exception? ConfirmationError { get; }` | — |
| Property | `Exception? LastError { get; }` | — |
| Property | `int ExitCode { get; }` | — |
| Property | `Task CurrentActionTask { get; }` | — |
| Property | `Task StartupTask { get; }` | — |
| Method | `bool TryRequestAction(Func<Task> action)` | — |
| Method | `Task ObserveAsync(Func<Task> action)` | — |
| Method | `Task RequestShutdownAsync(Func<Task<bool>>? confirmShutdownAsync, Func<Task> shutdownCoreAsync, Action<int>? completeQuit)` | — |
| Method | `Task StartAsync(Func<Task> startupAction)` | — |
| Method | `Task WaitForCurrentActionAsync()` | — |
| Method | `Task WaitForStartupAsync()` | — |
| Method | `void RequestForcedShutdown(Func<Task> shutdownCoreAsync, Action<int>? completeQuit)` | — |
| Method | `void RequestShutdownAfterCallback(Func<Task<bool>>? confirmShutdownAsync, Func<Task> shutdownCoreAsync, Action<int>? completeQuit)` | — |
| Method | `void SetExitCode(int exitCode)` | — |
| Event | `event EventHandler<HostFailureEventArgs>? FailureObserved` | — |
| Event | `event EventHandler<HostShutdownEventArgs>? ShutdownCompleted` | — |
| Event | `event EventHandler? ShutdownStarting` | — |

### `GodotRuntimeExtensions` {#type-gframework-godot-host-godotruntimeextensions}

`public static class GodotRuntimeExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IServiceCollection AddGodotAcceptance(IServiceCollection services, GodotAcceptance acceptance)` | — |
| Method | `IServiceCollection AddGodotAcceptance(IServiceCollection services, string[] arguments, IEnumerable<AcceptanceFlagSpec> flagSpecs)` | — |
| Method | `IServiceCollection AddGodotAcceptance(IServiceCollection services, string[] arguments, params string[] additionalFlags)` | — |
| Method | `IServiceCollection AddGodotGameRuntime(IServiceCollection services, IGameDispatcher dispatcher, UiRegistry routes, IUiHost uiRoot, ISceneFactory scenes, ISceneRoot sceneRoot, ISceneTransitionCurtain? curtain, bool skipAnimation)` | — |
| Method | `IServiceCollection AddGodotGameRuntime(IServiceCollection services, IGameDispatcher dispatcher, UiRegistry routes, IUiHost uiRoot, ISceneFactory scenes, ISceneRoot sceneRoot, ISceneTransitionCurtain? curtain, bool skipAnimation, bool wireInputBridge)` | — |

### `GodotThemeSync` {#type-gframework-godot-host-godotthemesync}

`public static class GodotThemeSync`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool ApplyDefaultThemeFallback(Theme theme)` | — |
| Method | `bool ApplyWindowTheme(Window window, Theme theme, bool syncDefaultThemeFallback)` | — |

### `HostApplicationFocusChangedEventArgs` {#type-gframework-godot-host-hostapplicationfocuschangedeventargs}

`public sealed class HostApplicationFocusChangedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HostApplicationFocusChangedEventArgs(bool isFocused)` | — |
| Property | `bool IsFocused { get; }` | — |

### `HostFailureEventArgs` {#type-gframework-godot-host-hostfailureeventargs}

`public sealed class HostFailureEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HostFailureEventArgs(Exception exception)` | — |
| Property | `Exception Exception { get; }` | — |

### `HostShutdownEventArgs` {#type-gframework-godot-host-hostshutdowneventargs}

`public sealed class HostShutdownEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HostShutdownEventArgs(int exitCode)` | — |
| Property | `int ExitCode { get; }` | — |

## `GFramework.Godot.Input` {#ns-gframework-godot-input}

### `GodotImeKeyHelper` {#type-gframework-godot-input-godotimekeyhelper}

`public static class GodotImeKeyHelper`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool IsPrintableUnicode(long unicode)` | — |
| Method | `bool IsTextInputOrImeActive(Viewport? viewport)` | — |
| Method | `bool MatchesKey(InputEventKey keyEvent, Key expected)` | — |
| Method | `bool MatchesKey(Key keycode, Key physicalKeycode, Key expected, Key keyLabel)` | — |
| Method | `bool ShouldIgnoreShortcut(Key key, bool isEcho, bool hasCtrlOrAltOrMeta, bool isTextInputFocused, bool isImeComposing)` | — |
| Method | `bool TryGetDigitRowNumber(InputEventKey keyEvent, out int digit)` | — |
| Method | `bool TryGetDigitRowNumber(Key keycode, Key physicalKeycode, out int digit, long unicode, Key keyLabel)` | — |
| Method | `Key ResolveEffectiveKey(InputEventKey keyEvent)` | — |
| Method | `Key ResolveEffectiveKey(Key keycode, Key physicalKeycode, Key keyLabel)` | — |

### `GodotInputActionLabelCache` {#type-gframework-godot-input-godotinputactionlabelcache}

`public sealed class GodotInputActionLabelCache`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputActionLabelCache(IInputBindingStore store, Func<InputBindingDescriptor, string>? formatter)` | — |
| Constructor | `GodotInputActionLabelCache(IInputBindingStore store, ILocalizationService? localization, Func<InputBindingDescriptor, string>? formatter, Func<Key, ILocalizationService?, string>? localizedKeyFormatter)` | — |
| Property | `int CachedCount { get; }` | — |
| Property | `long CacheVersion { get; }` | — |
| Method | `IReadOnlyList<string> GetAllLabels(string actionName)` | — |
| Method | `string GetPrimaryLabel(string actionName, string unboundFallback)` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void Invalidate()` | — |
| Event | `event EventHandler? Invalidated` | — |

### `GodotInputBindingStore` {#type-gframework-godot-input-godotinputbindingstore}

`public sealed class GodotInputBindingStore`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputBindingStore()` | — |
| Constructor | `GodotInputBindingStore(InputRebindOptions? options)` | — |
| Property | `InputDeviceContext CurrentDevice { get; }` | Inherited documentation. |
| Method | `bool TryGetLogicalKey(InputBindingDescriptor? binding, out Key key)` | — |
| Method | `InputActionBinding GetBindings(string actionName)` | Inherited documentation. |
| Method | `InputBindingDescriptor LogicalKey(Key key)` | — |
| Method | `InputBindingDraft CreateDraft()` | — |
| Method | `InputBindingSnapshot ExportSnapshot()` | Inherited documentation. |
| Method | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | Inherited documentation. |
| Method | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | Inherited documentation. |
| Method | `void ApplyDraft(InputBindingDraft draft)` | — |
| Method | `void ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)` | Inherited documentation. |
| Method | `void ImportSnapshot(InputBindingSnapshot snapshot)` | Inherited documentation. |
| Method | `void MergeSnapshot(InputBindingSnapshot snapshot)` | Inherited documentation. |
| Method | `void ResetAction(string actionName)` | Inherited documentation. |
| Method | `void ResetAll()` | Inherited documentation. |
| Method | `void SetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | Inherited documentation. |
| Method | `void UpdateDeviceFromInput(InputEvent inputEvent)` | — |
| Event | `event EventHandler? BindingsChanged` | Inherited documentation. |

### `GodotInputRebindOptions` {#type-gframework-godot-input-godotinputrebindoptions}

`public sealed class GodotInputRebindOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputRebindOptions()` | — |

### `GodotKeyFormatting` {#type-gframework-godot-input-godotkeyformatting}

`public static class GodotKeyFormatting`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool IsModifierKey(Key key)` | — |
| Method | `bool IsStandardSystemKey(Key key)` | — |
| Method | `string FormatKey(Key key, string unboundText)` | — |
| Method | `string FormatKeyCombo(Key key, KeyModifierMask modifiers, string unboundText)` | — |
| Method | `string FormatMouseButton(MouseButton button, string unboundText)` | — |

### `InputBindingStoreExportExtensions` {#type-gframework-godot-input-inputbindingstoreexportextensions}

`public static class InputBindingStoreExportExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string ExportSanitizedJson(IInputBindingStore store, bool indented, IReadOnlySet<string>? allowedActions)` | — |
| Method | `string ExportSanitizedJson(InputBindingSnapshot snapshot, bool indented, IReadOnlySet<string>? allowedActions)` | — |

## `GFramework.Godot.Localization` {#ns-gframework-godot-localization}

### `GodotLocalizationOptions` {#type-gframework-godot-localization-godotlocalizationoptions}

`public sealed class GodotLocalizationOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLocalizationOptions()` | — |
| Property | `Action<string>? OnMissingOrInvalidKey { get; init; }` | — |
| Property | `Func<string, CultureInfo>? ResolveCulture { get; init; }` | — |
| Property | `IReadOnlyList<string>? AvailableLocales { get; init; }` | — |
| Property | `LocalizationMap? LocalizationMap { get; init; }` | — |
| Property | `string DefaultLocale { get; init; }` | — |
| Property | `string? AuthoredKeyPrefix { get; init; }` | — |
| Property | `string? MissingKeyFallbackKey { get; init; }` | — |

### `GodotLocalizationService` {#type-gframework-godot-localization-godotlocalizationservice}

`public sealed class GodotLocalizationService`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLocalizationService(GodotLocalizationOptions? options, IGodotTranslationBackend? backend, ILogger<GodotLocalizationService>? logger)` | — |
| Property | `CultureInfo CurrentCulture { get; }` | Inherited documentation. |
| Property | `IReadOnlyList<string> AvailableLocales { get; }` | Inherited documentation. |
| Property | `string CurrentLocale { get; }` | Inherited documentation. |
| Method | `bool SetLocale(string? locale)` | Inherited documentation. |
| Method | `bool TryGet(string key, out string text)` | Inherited documentation. |
| Method | `ILocalizationFormatter? GetFormatter(string name)` | Inherited documentation. |
| Method | `string Get(LocalizedMessage? message)` | Inherited documentation. |
| Method | `string Get(string? key, params object?[] arguments)` | Inherited documentation. |
| Method | `string GetPlural(string singularKey, string pluralKey, long count, params object?[] arguments)` | Inherited documentation. |
| Method | `string GetPluralFromKeys(string singularKey, string pluralKey, long count, params object?[] arguments)` | — |
| Method | `string NormalizeLocale(string? locale)` | Inherited documentation. |
| Method | `void RegisterFormatter(string name, ILocalizationFormatter formatter)` | Inherited documentation. |
| Event | `event EventHandler<LocaleChangedEventArgs>? LocaleChanged` | Inherited documentation. |

### `GodotLocalizedControlBinder` {#type-gframework-godot-localization-godotlocalizedcontrolbinder}

`public sealed class GodotLocalizedControlBinder`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLocalizedControlBinder(ILocalizationService localization)` | — |
| Property | `int BindingCount { get; }` | — |
| Method | `bool Unbind(object target)` | — |
| Method | `int RefreshAll()` | — |
| Method | `void BindButton(Button button, Func<LocalizedMessage> messageProvider)` | — |
| Method | `void BindButton(Button button, string key, Func<object?[]>? argumentsProvider)` | — |
| Method | `void BindControl(Control control, string key, Func<object?[]>? argumentsProvider)` | — |
| Method | `void BindCustom(object target, string key, Action<string> applyText, Func<object?[]>? argumentsProvider, Func<bool>? isAlive)` | — |
| Method | `void BindLabel(Label label, Func<LocalizedMessage> messageProvider)` | — |
| Method | `void BindLabel(Label label, string key, Func<object?[]>? argumentsProvider)` | — |
| Method | `void BindMessage(object target, Func<LocalizedMessage> messageProvider, Action<string> applyText, Func<bool>? isAlive)` | — |
| Method | `void BindRichTextLabel(RichTextLabel label, Func<LocalizedMessage> messageProvider)` | — |
| Method | `void BindRichTextLabel(RichTextLabel label, string key, Func<object?[]>? argumentsProvider)` | — |
| Method | `void Clear()` | — |
| Method | `void Dispose()` | Inherited documentation. |

### `GodotTranslationServerBackend` {#type-gframework-godot-localization-godottranslationserverbackend}

`public sealed class GodotTranslationServerBackend`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `GodotTranslationServerBackend Instance { get; }` | — |
| Method | `string GetLocale()` | Inherited documentation. |
| Method | `string Translate(string key)` | Inherited documentation. |
| Method | `string TranslatePlural(string singularKey, string pluralKey, int count)` | Inherited documentation. |
| Method | `void SetLocale(string locale)` | Inherited documentation. |

### `IGodotTranslationBackend` {#type-gframework-godot-localization-igodottranslationbackend}

`public interface IGodotTranslationBackend`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string GetLocale()` | — |
| Method | `string Translate(string key)` | — |
| Method | `string TranslatePlural(string singularKey, string pluralKey, int count)` | — |
| Method | `void SetLocale(string locale)` | — |

## `GFramework.Godot.Logging` {#ns-gframework-godot-logging}

### `GodotLog` {#type-gframework-godot-logging-godotlog}

`public static class GodotLog`

Static Godot logging composition entry with auto-discovered configuration and deferred provider materialization.

> `GodotLog` owns the `GodotLogProvider` and the configuration source (appsettings.json discovery plus hot reload). DI hosts attach the provider to their own standard logger factory, for example `LoggerFactory.Create(builder => builder.AddProvider(GodotLog.Provider))`, and pass that factory to the architecture; non-DI hosts can call `GodotLog.CreateLogger(string)` directly.
> There is deliberately no process-level default-provider override: two architecture instances must not pollute each other's logs, so every host composes its own factory. The provider resolves settings lazily, which keeps `GodotLog.Configure(Action<GodotLoggerOptions>)` usable until the first log call even when loggers were created earlier.

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `ILoggerProvider Provider { get; }` | Gets the Godot `ILoggerProvider` that renders standard log calls to Godot's output APIs. |
| Property | `string? ConfigurationPath { get; }` | Gets the discovered configuration file path, if any, without materializing the global configuration source. |
| Method | `ILogger CreateLogger(string category)` | Creates a standard logger for the specified category without materializing the configuration source. Returns: A standard logger rendering through the Godot provider. |
| Method | `ILogger CreateLogger<T>()` | Creates a standard logger for the specified type without materializing the configuration source. Returns: A standard logger rendering through the Godot provider. |
| Method | `void Configure(Action<GodotLoggerOptions> configure)` | Applies imperative option overrides until logging settings are first read, including after logger creation. |
| Method | `void Shutdown()` | Stops the file watcher owned by the materialized configuration source and disposes the provider, if materialized. |

### `GodotLogAppender` {#type-gframework-godot-logging-godotlogappender}

`public sealed class GodotLogAppender`

Writes Core `LogEntry` instances to the Godot output APIs.

> This appender is the Godot-specific edge of the Core appender pipeline. It keeps formatting, color selection, and Godot debugger routing in the host package while remaining composable with Core `ILogAppender` features such as filters and async appenders. The appender does not own unmanaged resources; `GodotLogAppender.Flush()` and `GodotLogAppender.Dispose()` are therefore no-op lifecycle hooks that satisfy the shared appender contract.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLogAppender()` | Initializes a Godot appender with default Godot logger options. |
| Constructor | `GodotLogAppender(GodotLoggerOptions options)` | Initializes a Godot appender with fixed Godot logger options. |
| Method | `void Append(LogEntry entry)` | Appends one Core log entry to Godot's console and debugger output. |
| Method | `void Dispose()` | Releases appender resources. |
| Method | `void Flush()` | Completes pending writes. |

### `GodotLoggerMode` {#type-gframework-godot-logging-godotloggermode}

`public enum GodotLoggerMode`

Selects the Godot logger output behavior.

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Debug` | Uses rich BBCode console output and mirrors warnings/errors to the Godot debugger panel. |
| Field | `Release` | Uses plain console output without rich text or debugger panel mirroring. |

### `GodotLoggerOptions` {#type-gframework-godot-logging-godotloggeroptions}

`public sealed class GodotLoggerOptions`

Godot logger formatting and routing options.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLoggerOptions()` | — |
| Property | `Dictionary<LogLevel, string> Colors { get; set; }` | Gets or sets Godot named colors by log level. |
| Property | `GodotLoggerMode Mode { get; set; }` | Gets or sets the output mode. |
| Property | `LogLevel DebugMinLevel { get; set; }` | Gets or sets the minimum level used by `GodotLoggerMode.Debug`. |
| Property | `LogLevel ReleaseMinLevel { get; set; }` | Gets or sets the minimum level used by `GodotLoggerMode.Release`. |
| Property | `string DebugOutputTemplate { get; set; }` | Gets or sets the BBCode-capable template used by `GodotLoggerMode.Debug`. |
| Property | `string ReleaseOutputTemplate { get; set; }` | Gets or sets the plain text template used by `GodotLoggerMode.Release`. |
| Method | `GodotLoggerOptions ForMinimumLevel(LogLevel minLevel)` | Creates options that preserve the fixed-format Godot logger defaults for a fixed minimum level. Returns: Options equivalent to the previous fixed-format logger behavior. |
| Method | `string GetColor(LogLevel level)` | Returns the configured color for the specified level. Returns: The Godot named color. |

### `GodotLogProvider` {#type-gframework-godot-logging-godotlogprovider}

`public sealed class GodotLogProvider`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLogProvider()` | Initializes a provider with the default settings snapshot. |
| Constructor | `GodotLogProvider(GodotLoggerOptions options)` | Initializes a provider with fixed Godot logger options. |
| Property | `LogLevel MinLevel { get; set; }` | Gets or sets the provider-level minimum level floor. |
| Method | `ILogger CreateLogger(string categoryName)` | Inherited documentation. |
| Method | `void Dispose()` | Releases the provider and stops creating new loggers. |

## `GFramework.Godot.Pause` {#ns-gframework-godot-pause}

### `GodotPauseHandler` {#type-gframework-godot-pause-godotpausehandler}

`public class GodotPauseHandler`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotPauseHandler(SceneTree tree)` | — |
| Constructor | `GodotPauseHandler(SceneTree tree, ILogger<GodotPauseHandler>? logger)` | — |
| Property | `int Priority { get; }` | — |
| Method | `bool UnbindGroup(PauseGroup group, Node node)` | — |
| Method | `IDisposable BindGroup(PauseGroup group, Node node, Node.ProcessModeEnum pausedMode, Node.ProcessModeEnum? resumedMode, bool currentlyPaused)` | — |
| Method | `void OnPauseStateChanged(PauseGroup group, bool isPaused)` | — |
| Method | `void UnbindAll()` | — |

## `GFramework.Godot.Pool` {#ns-gframework-godot-pool}

### `AbstractNodePoolSystem<TKey, TNode>` {#type-gframework-godot-pool-abstractnodepoolsystem-2}

`public abstract class AbstractNodePoolSystem<TKey, TNode>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AbstractNodePoolSystem()` | — |
| Method | `PackedScene LoadScene(TKey key)` | — |
| Method | `TNode Create(TKey key)` | — |

### `IPoolableNode` {#type-gframework-godot-pool-ipoolablenode}

`public interface IPoolableNode`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Node AsNode()` | — |

## `GFramework.Godot.Rendering` {#ns-gframework-godot-rendering}

### `GodotMsaaProbe` {#type-gframework-godot-rendering-godotmsaaprobe}

`public static class GodotMsaaProbe`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ValueTuple<Viewport.Msaa, Viewport.Msaa> ApplySafeMsaa(Viewport viewport, Viewport.Msaa requested2D, Viewport.Msaa requested3D)` | — |
| Method | `Viewport.Msaa ResolveSafeMsaa(Viewport.Msaa requested, string? renderingMethod, bool isHeadless)` | — |

### `GodotShaderPrewarmer` {#type-gframework-godot-rendering-godotshaderprewarmer}

`public class GodotShaderPrewarmer`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotShaderPrewarmer()` | — |
| Property | `bool IsRunning { get; }` | — |
| Property | `int CompletedCount { get; }` | — |
| Property | `int TotalCount { get; }` | — |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void StartPrewarm(IEnumerable<Material> materials, int framesPerMaterial)` | — |
| Event | `event EventHandler<ShaderPrewarmProgressEventArgs>? ProgressChanged` | — |
| Event | `event EventHandler? PrewarmCompleted` | — |

### `GodotShaderPrewarmer.GodotInternal` {#type-gframework-godot-rendering-godotshaderprewarmer-godotinternal}

`protected static class GodotShaderPrewarmer.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotShaderPrewarmer.MethodName` {#type-gframework-godot-rendering-godotshaderprewarmer-methodname}

`public class GodotShaderPrewarmer.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName AdvancePrewarmStepDeferred` | Cached name for the 'AdvancePrewarmStepDeferred' method. |
| Field | `static readonly StringName AttachQuadDeferred` | Cached name for the 'AttachQuadDeferred' method. |
| Field | `static readonly StringName EnsurePostDrawSubscribed` | Cached name for the 'EnsurePostDrawSubscribed' method. |
| Field | `static readonly StringName EnsureQuadAndApplyCurrentMaterial` | Cached name for the 'EnsureQuadAndApplyCurrentMaterial' method. |
| Field | `static readonly StringName OnFramePostDraw` | Cached name for the 'OnFramePostDraw' method. |
| Field | `static readonly StringName StopPrewarmSubscription` | Cached name for the 'StopPrewarmSubscription' method. |

### `GodotShaderPrewarmer.PropertyName` {#type-gframework-godot-rendering-godotshaderprewarmer-propertyname}

`public class GodotShaderPrewarmer.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _currentIndex` | Cached name for the '_currentIndex' field. |
| Field | `static readonly StringName _framesOnCurrent` | Cached name for the '_framesOnCurrent' field. |
| Field | `static readonly StringName _framesPerMaterial` | Cached name for the '_framesPerMaterial' field. |
| Field | `static readonly StringName _quad` | Cached name for the '_quad' field. |
| Field | `static readonly StringName _quadAttachScheduled` | Cached name for the '_quadAttachScheduled' field. |
| Field | `static readonly StringName _running` | Cached name for the '_running' field. |
| Field | `static readonly StringName _stepScheduled` | Cached name for the '_stepScheduled' field. |
| Field | `static readonly StringName _subscribedPostDraw` | Cached name for the '_subscribedPostDraw' field. |
| Field | `static readonly StringName CompletedCount` | Cached name for the 'CompletedCount' property. |
| Field | `static readonly StringName IsRunning` | Cached name for the 'IsRunning' property. |
| Field | `static readonly StringName TotalCount` | Cached name for the 'TotalCount' property. |

### `GodotShaderPrewarmer.SignalName` {#type-gframework-godot-rendering-godotshaderprewarmer-signalname}

`public class GodotShaderPrewarmer.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotSubViewportResolution` {#type-gframework-godot-rendering-godotsubviewportresolution}

`public static class GodotSubViewportResolution`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void Sync(Control host, SubViewport? viewport, int minPixels, int maxPixels)` | — |

### `ShaderPrewarmProgressEventArgs` {#type-gframework-godot-rendering-shaderprewarmprogresseventargs}

`public sealed class ShaderPrewarmProgressEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ShaderPrewarmProgressEventArgs(int completed, int total)` | — |
| Property | `int Completed { get; }` | — |
| Property | `int Total { get; }` | — |

### `SubViewportBakeGate` {#type-gframework-godot-rendering-subviewportbakegate}

`public sealed class SubViewportBakeGate`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SubViewportBakeGate(int requiredFrames)` | — |
| Property | `bool IsReady { get; }` | — |
| Property | `bool ShouldRenderThisFrame { get; }` | — |
| Property | `int RemainingFrames { get; }` | — |
| Method | `bool OnFrameRendered()` | — |
| Method | `void ApplyTo(SubViewport viewport)` | — |
| Method | `void RequestBake(int? framesOverride)` | — |
| Method | `void Reset()` | — |

### `ThrottledSubViewportController` {#type-gframework-godot-rendering-throttledsubviewportcontroller}

`public sealed class ThrottledSubViewportController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ThrottledSubViewportController(double targetFps)` | — |
| Property | `bool IsCountedActive { get; }` | — |
| Property | `bool IsPaused { get; set; }` | — |
| Property | `bool ToggleChildrenProcessModeWhenIdle { get; set; }` | — |
| Property | `double TargetIntervalSeconds { get; }` | — |
| Property | `int ActiveViewportCount { get; }` | — |
| Property | `Node.ProcessModeEnum ActiveChildProcessMode { get; set; }` | — |
| Property | `Node.ProcessModeEnum? LastAppliedChildProcessMode { get; }` | — |
| Method | `bool Step(double deltaSeconds)` | — |
| Method | `bool UpdateViewport(SubViewport viewport, double deltaSeconds)` | — |
| Method | `Node.ProcessModeEnum ResolveChildProcessMode(bool shouldRender, bool isPaused, bool toggleChildrenWhenIdle, Node.ProcessModeEnum activeMode)` | — |
| Method | `void Dispose()` | — |
| Method | `void MarkDirty()` | — |
| Method | `void SetTargetFps(double targetFps)` | — |
| Method | `void SetViewportActive(bool active)` | — |

## `GFramework.Godot.Scene` {#ns-gframework-godot-scene}

### `ControlSceneBehavior` {#type-gframework-godot-scene-controlscenebehavior}

`public sealed class ControlSceneBehavior`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ControlSceneBehavior(Control owner, string key)` | — |

### `GenericSceneBehavior` {#type-gframework-godot-scene-genericscenebehavior}

`public sealed class GenericSceneBehavior`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GenericSceneBehavior(Node owner, string key)` | — |

### `GodotSceneFactory` {#type-gframework-godot-scene-godotscenefactory}

`public sealed class GodotSceneFactory`

Creates native scenes from an explicitly injected registry, reclaiming failed instances.

> Creates a factory usable with standard DI or direct composition.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSceneFactory(IGodotSceneRegistry registry, ILogger<GodotSceneFactory>? logger)` | Creates native scenes from an explicitly injected registry, reclaiming failed instances. |
| Constructor | `GodotSceneFactory(ILogger<GodotSceneFactory>? logger)` | — |
| Method | `ISceneBehavior Create(string sceneKey)` | Inherited documentation. |
| Method | `ISceneBehavior Create<TNode>(PackedScene scene, string sceneKey, Action<TNode> bind)` | Creates a typed native scene and binds its dependencies before the scene is mounted. Returns: The scene behavior that takes ownership of the configured root. |

### `GodotSceneRegistry` {#type-gframework-godot-scene-godotsceneregistry}

`public class GodotSceneRegistry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSceneRegistry()` | — |
| Method | `bool Unregister(string key)` | — |
| Method | `GodotSceneRegistry RegisterGodotScene<TNode>(string sceneKey, PackedScene scene, Action<TNode>? bind)` | — |
| Method | `IRegistry<string, PackedScene> Registry(string key, PackedScene value)` | Inherited documentation. |

### `GodotSceneTransitionCurtain` {#type-gframework-godot-scene-godotscenetransitioncurtain}

`public abstract class GodotSceneTransitionCurtain`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSceneTransitionCurtain()` | — |
| Property | `bool IsTransitionActive { get; }` | — |
| Property | `bool ReducedMotion { get; }` | — |
| Property | `Control Curtain { get; }` | — |
| Property | `Control? TipLayer { get; }` | — |
| Property | `double CloseSeconds { get; }` | — |
| Property | `double HoldSeconds { get; }` | — |
| Property | `double OpenSeconds { get; }` | — |
| Property | `string? ShaderProgressParameter { get; }` | — |
| Method | `bool PrepareTransition()` | — |
| Method | `Task CloseAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task OpenAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Input(InputEvent event)` | Inherited documentation. |
| Method | `void _ShortcutInput(InputEvent event)` | Inherited documentation. |
| Method | `void _UnhandledInput(InputEvent event)` | Inherited documentation. |
| Method | `void _UnhandledKeyInput(InputEvent event)` | Inherited documentation. |
| Method | `void HideImmediately()` | — |
| Method | `void OnTransitionBegin()` | — |
| Method | `void OnTransitionEnd()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SetProgress(float progress)` | — |
| Method | `void ShowPreview(bool showTip)` | — |

### `GodotSceneTransitionCurtain.GodotInternal` {#type-gframework-godot-scene-godotscenetransitioncurtain-godotinternal}

`protected static class GodotSceneTransitionCurtain.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotSceneTransitionCurtain.MethodName` {#type-gframework-godot-scene-godotscenetransitioncurtain-methodname}

`public class GodotSceneTransitionCurtain.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Input` | Cached name for the '_Input' method. |
| Field | `static readonly StringName _ShortcutInput` | Cached name for the '_ShortcutInput' method. |
| Field | `static readonly StringName _UnhandledInput` | Cached name for the '_UnhandledInput' method. |
| Field | `static readonly StringName _UnhandledKeyInput` | Cached name for the '_UnhandledKeyInput' method. |
| Field | `static readonly StringName HideImmediately` | Cached name for the 'HideImmediately' method. |
| Field | `static readonly StringName OnTransitionBegin` | Cached name for the 'OnTransitionBegin' method. |
| Field | `static readonly StringName OnTransitionEnd` | Cached name for the 'OnTransitionEnd' method. |
| Field | `static readonly StringName PrepareTransition` | Cached name for the 'PrepareTransition' method. |
| Field | `static readonly StringName ResolveShaderProgressParameterName` | Cached name for the 'ResolveShaderProgressParameterName' method. |
| Field | `static readonly StringName SetAlpha` | Cached name for the 'SetAlpha' method. |
| Field | `static readonly StringName SetProgress` | Cached name for the 'SetProgress' method. |
| Field | `static readonly StringName ShowPreview` | Cached name for the 'ShowPreview' method. |

### `GodotSceneTransitionCurtain.PropertyName` {#type-gframework-godot-scene-godotscenetransitioncurtain-propertyname}

`public class GodotSceneTransitionCurtain.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _active` | Cached name for the '_active' field. |
| Field | `static readonly StringName _cachedShaderProgressParameter` | Cached name for the '_cachedShaderProgressParameter' field. |
| Field | `static readonly StringName _cachedShaderProgressParameterName` | Cached name for the '_cachedShaderProgressParameterName' field. |
| Field | `static readonly StringName _showTip` | Cached name for the '_showTip' field. |
| Field | `static readonly StringName _skip` | Cached name for the '_skip' field. |
| Field | `static readonly StringName CloseSeconds` | Cached name for the 'CloseSeconds' property. |
| Field | `static readonly StringName Curtain` | Cached name for the 'Curtain' property. |
| Field | `static readonly StringName HoldSeconds` | Cached name for the 'HoldSeconds' property. |
| Field | `static readonly StringName IsTransitionActive` | Cached name for the 'IsTransitionActive' property. |
| Field | `static readonly StringName OpenSeconds` | Cached name for the 'OpenSeconds' property. |
| Field | `static readonly StringName ReducedMotion` | Cached name for the 'ReducedMotion' property. |
| Field | `static readonly StringName ShaderProgressParameter` | Cached name for the 'ShaderProgressParameter' property. |
| Field | `static readonly StringName TipLayer` | Cached name for the 'TipLayer' property. |

### `GodotSceneTransitionCurtain.SignalName` {#type-gframework-godot-scene-godotscenetransitioncurtain-signalname}

`public class GodotSceneTransitionCurtain.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotSplashOverlay` {#type-gframework-godot-scene-godotsplashoverlay}

`public class GodotSplashOverlay`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSplashOverlay()` | — |
| Property | `bool IsPlaying { get; }` | — |
| Method | `Task PlayAsync(IReadOnlyList<GodotSplashSlide> slides, SplashPlaybackOptions? options, Action? onRevealStarting, CancellationToken cancellationToken)` | — |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Input(InputEvent event)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void CoverWithBackground(Color backgroundColor)` | — |
| Method | `void HideImmediately()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void ShowPreviewSlide(IReadOnlyList<GodotSplashSlide> slides, int slideIndex, SplashPlaybackOptions? options, float normalizedHoldProgress)` | — |
| Field | `const int DefaultLayer` | — |

### `GodotSplashOverlay.GodotInternal` {#type-gframework-godot-scene-godotsplashoverlay-godotinternal}

`protected static class GodotSplashOverlay.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotSplashOverlay.MethodName` {#type-gframework-godot-scene-godotsplashoverlay-methodname}

`public class GodotSplashOverlay.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Input` | Cached name for the '_Input' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName CoverWithBackground` | Cached name for the 'CoverWithBackground' method. |
| Field | `static readonly StringName DetachActiveSlide` | Cached name for the 'DetachActiveSlide' method. |
| Field | `static readonly StringName EnsureVisualTree` | Cached name for the 'EnsureVisualTree' method. |
| Field | `static readonly StringName HandleActiveInput` | Cached name for the 'HandleActiveInput' method. |
| Field | `static readonly StringName HideImmediately` | Cached name for the 'HideImmediately' method. |
| Field | `static readonly StringName HideSkipHint` | Cached name for the 'HideSkipHint' method. |
| Field | `static readonly StringName ResetBackdropVisuals` | Cached name for the 'ResetBackdropVisuals' method. |
| Field | `static readonly StringName UpdateSkipHintAlpha` | Cached name for the 'UpdateSkipHintAlpha' method. |

### `GodotSplashOverlay.PropertyName` {#type-gframework-godot-scene-godotsplashoverlay-propertyname}

`public class GodotSplashOverlay.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _activeSlideControl` | Cached name for the '_activeSlideControl' field. |
| Field | `static readonly StringName _backdrop` | Cached name for the '_backdrop' field. |
| Field | `static readonly StringName _blockInput` | Cached name for the '_blockInput' field. |
| Field | `static readonly StringName _isPlaying` | Cached name for the '_isPlaying' field. |
| Field | `static readonly StringName _sessionVersion` | Cached name for the '_sessionVersion' field. |
| Field | `static readonly StringName _skipHintLabel` | Cached name for the '_skipHintLabel' field. |
| Field | `static readonly StringName _stage` | Cached name for the '_stage' field. |
| Field | `static readonly StringName IsPlaying` | Cached name for the 'IsPlaying' property. |

### `GodotSplashOverlay.SignalName` {#type-gframework-godot-scene-godotsplashoverlay-signalname}

`public class GodotSplashOverlay.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotSplashSlide` {#type-gframework-godot-scene-godotsplashslide}

`public sealed class GodotSplashSlide`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSplashSlide()` | — |
| Property | `Action<Control, SplashSlideProgress>? OnUpdate { get; init; }` | — |
| Property | `Action? OnEntered { get; init; }` | — |
| Property | `Action? OnExiting { get; init; }` | — |
| Property | `bool AllowSkip { get; init; }` | — |
| Property | `Func<Control> CreateContent { get; init; }` | — |
| Property | `SplashSlideTiming Timing { get; init; }` | — |

### `IGodotSceneRegistry` {#type-gframework-godot-scene-igodotsceneregistry}

`public interface IGodotSceneRegistry`

### `Node2DSceneBehavior` {#type-gframework-godot-scene-node2dscenebehavior}

`public sealed class Node2DSceneBehavior`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Node2DSceneBehavior(Node2D owner, string key)` | — |

### `Node3DSceneBehavior` {#type-gframework-godot-scene-node3dscenebehavior}

`public sealed class Node3DSceneBehavior`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `Node3DSceneBehavior(Node3D owner, string key)` | — |

### `SceneBehaviorBase<T>` {#type-gframework-godot-scene-scenebehaviorbase-1}

`public abstract class SceneBehaviorBase<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneBehaviorBase(T owner, string key)` | — |
| Property | `bool IsActive { get; }` | — |
| Property | `bool IsAlive { get; }` | — |
| Property | `bool IsLoaded { get; }` | — |
| Property | `bool IsTransitioning { get; }` | — |
| Property | `object Original { get; }` | — |
| Property | `string Key { get; }` | — |
| Method | `ValueTask OnEnterAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnExitAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnLoadAsync(ISceneEnterParam? param, CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnPauseAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnResumeAsync(CancellationToken cancellationToken)` | — |
| Method | `ValueTask OnUnloadAsync(CancellationToken cancellationToken)` | — |
| Field | `readonly T Owner` | — |

### `SceneBehaviorFactory` {#type-gframework-godot-scene-scenebehaviorfactory}

`public static class SceneBehaviorFactory`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ISceneBehavior Create<T>(T owner, string key)` | — |

### `SplashPlaybackOptions` {#type-gframework-godot-scene-splashplaybackoptions}

`public sealed class SplashPlaybackOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SplashPlaybackOptions()` | — |
| Property | `bool ReducedMotion { get; init; }` | — |
| Property | `bool SkipImmediately { get; init; }` | — |
| Property | `Color BackgroundColor { get; init; }` | — |
| Property | `double FinalBackdropFadeOutSeconds { get; init; }` | — |
| Property | `double MaxFrameDeltaSeconds { get; init; }` | — |
| Property | `double ShowSkipHintAfterSeconds { get; init; }` | — |
| Property | `double SkipCooldownSeconds { get; init; }` | — |
| Property | `SplashReducedMotionMode ReducedMotionMode { get; init; }` | — |
| Property | `string? SkipHintText { get; init; }` | — |

### `SplashReducedMotionMode` {#type-gframework-godot-scene-splashreducedmotionmode}

`public enum SplashReducedMotionMode`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `ShortenAndFadeOnly` | — |
| Field | `SkipImmediately` | — |

### `SplashSequenceController` {#type-gframework-godot-scene-splashsequencecontroller}

`public sealed class SplashSequenceController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SplashSequenceController(IReadOnlyList<SplashSlideDescriptor> slides, SplashPlaybackOptions? options)` | — |
| Property | `bool IsCompleted { get; }` | — |
| Property | `bool IsStarted { get; }` | — |
| Property | `bool ShouldShowSkipHint { get; }` | — |
| Property | `double ElapsedSeconds { get; }` | — |
| Property | `int CurrentSlideIndex { get; }` | — |
| Property | `SplashSlideProgress CurrentProgress { get; }` | — |
| Method | `bool RequestSkip(SplashSkipMode mode)` | — |
| Method | `SplashSlideProgress Advance(double deltaSeconds)` | — |
| Method | `SplashSlideProgress BuildPreviewSnapshot(int slideIndex, float normalizedHoldProgress)` | — |
| Method | `SplashSlideProgress Start()` | — |
| Event | `event EventHandler<SplashSlideEnteredEventArgs>? SlideEntered` | — |
| Event | `event EventHandler? SequenceCompleted` | — |

### `SplashSkipMode` {#type-gframework-godot-scene-splashskipmode}

`public enum SplashSkipMode`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `SkipAll` | — |
| Field | `SkipCurrentSlide` | — |

### `SplashSlideDescriptor` {#type-gframework-godot-scene-splashslidedescriptor}

`public sealed class SplashSlideDescriptor`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SplashSlideDescriptor()` | — |
| Property | `bool AllowSkip { get; init; }` | — |
| Property | `SplashSlideTiming Timing { get; init; }` | — |

### `SplashSlideEnteredEventArgs` {#type-gframework-godot-scene-splashslideenteredeventargs}

`public sealed class SplashSlideEnteredEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SplashSlideEnteredEventArgs(int slideIndex)` | — |
| Property | `int SlideIndex { get; }` | — |

### `SplashSlidePhase` {#type-gframework-godot-scene-splashslidephase}

`public enum SplashSlidePhase`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Completed` | — |
| Field | `FadeIn` | — |
| Field | `FadeOut` | — |
| Field | `Gap` | — |
| Field | `Hold` | — |
| Field | `Idle` | — |

### `SplashSlideProgress` {#type-gframework-godot-scene-splashslideprogress}

`public readonly struct SplashSlideProgress`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SplashSlideProgress(int SlideIndex, int SlideCount, SplashSlidePhase Phase, float PhaseProgress, float SlideOpacity, float SlideNormalizedTime, bool ReducedMotion)` | — |
| Property | `bool ReducedMotion { get; init; }` | — |
| Property | `float PhaseProgress { get; init; }` | — |
| Property | `float SlideNormalizedTime { get; init; }` | — |
| Property | `float SlideOpacity { get; init; }` | — |
| Property | `int SlideCount { get; init; }` | — |
| Property | `int SlideIndex { get; init; }` | — |
| Property | `SplashSlidePhase Phase { get; init; }` | — |

### `SplashSlideTiming` {#type-gframework-godot-scene-splashslidetiming}

`public sealed class SplashSlideTiming`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SplashSlideTiming()` | — |
| Property | `double FadeInSeconds { get; init; }` | — |
| Property | `double FadeOutSeconds { get; init; }` | — |
| Property | `double GapAfterSeconds { get; init; }` | — |
| Property | `double HoldSeconds { get; init; }` | — |
| Property | `double SkipFadeOutSeconds { get; init; }` | — |
| Property | `SplashSlideTiming Default { get; }` | — |
| Property | `SplashSlideTiming Quick { get; }` | — |

## `GFramework.Godot.Setting` {#ns-gframework-godot-setting}

### `GodotAccessibilitySettings` {#type-gframework-godot-setting-godotaccessibilitysettings}

`public sealed class GodotAccessibilitySettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAccessibilitySettings(ISettingsModel model, Action<AccessibilitySettings>? onApplied)` | — |
| Property | `AccessibilitySettings Data { get; }` | — |
| Property | `Type DataType { get; }` | Inherited documentation. |
| Method | `GodotAccessibilitySettings ForData(AccessibilitySettings data, Action<AccessibilitySettings>? onApplied)` | — |
| Method | `Task ApplyAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task ResetAndApplyAsync(CancellationToken cancellationToken)` | — |
| Method | `void Reset()` | Inherited documentation. |

### `GodotAudioSettings` {#type-gframework-godot-setting-godotaudiosettings}

`public class GodotAudioSettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAudioSettings(ISettingsModel model, AudioBusMap audioBusMap)` | — |
| Constructor | `GodotAudioSettings(ISettingsModel model, AudioBusMap audioBusMap, ILogger<GodotAudioSettings>? logger)` | — |
| Property | `ISettingsData Data { get; }` | — |
| Property | `Type DataType { get; }` | — |
| Method | `Task ApplyAsync(CancellationToken cancellationToken)` | — |
| Method | `void Apply(AudioSettings data, AudioBusMap map)` | — |
| Method | `void Apply(AudioSettings data, AudioBusMap map, bool isWindowFocused)` | — |
| Method | `void Reset()` | — |
| Method | `void SetWindowFocused(bool focused)` | — |

### `GodotGraphicsSettings` {#type-gframework-godot-setting-godotgraphicssettings}

`public class GodotGraphicsSettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotGraphicsSettings(ISettingsModel model)` | — |
| Constructor | `GodotGraphicsSettings(ISettingsModel model, GodotGraphicsSettingsOptions? options)` | — |
| Property | `int GeometryApplyCount { get; }` | — |
| Property | `ISettingsData Data { get; }` | — |
| Property | `Type DataType { get; }` | — |
| Method | `DisplayServer.WindowMode ResolveTargetWindowMode(WindowDisplayMode mode)` | — |
| Method | `GodotGraphicsSettings ForAdapter(Func<GraphicsSettings> dataProvider, Action? resetAction, GodotGraphicsSettingsOptions? options)` | — |
| Method | `GodotGraphicsSettings ForData(GraphicsSettings data, GodotGraphicsSettingsOptions? options)` | — |
| Method | `int ResolveSafeScreenIndex(int currentScreen, int primaryScreen, int screenCount)` | — |
| Method | `Task ApplyAsync(CancellationToken cancellationToken)` | — |
| Method | `void Apply()` | — |
| Method | `void ApplyNonGeometry()` | — |
| Method | `void InvalidateGeometryCache()` | — |
| Method | `void Reset()` | — |

### `GodotGraphicsSettingsOptions` {#type-gframework-godot-setting-godotgraphicssettingsoptions}

`public sealed class GodotGraphicsSettingsOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotGraphicsSettingsOptions()` | — |
| Property | `Action<Vector2I, GraphicsSettings>? OnApplied { get; init; }` | — |
| Property | `bool ApplyScaleInEmbeddedWindow { get; init; }` | — |
| Property | `bool ApplyScaleWhenSkippingGeometry { get; init; }` | — |
| Property | `bool ClampWindowSizeToUsableRect { get; init; }` | — |
| Property | `bool SkipWindowGeometry { get; init; }` | — |
| Property | `Func<Vector2I, GraphicsSettings, float?>? ResolveContentScaleFactor { get; init; }` | — |
| Property | `Window? TargetWindow { get; init; }` | — |

### `GodotInputBindingsSettings` {#type-gframework-godot-setting-godotinputbindingssettings}

`public sealed class GodotInputBindingsSettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputBindingsSettings(ISettingsModel model, IInputBindingStore bindingStore)` | — |
| Property | `IInputBindingStore BindingStore { get; }` | — |
| Property | `ISettingsData Data { get; }` | Inherited documentation. |
| Property | `Type DataType { get; }` | Inherited documentation. |
| Method | `Task ApplyAsync(CancellationToken cancellationToken)` | — |
| Method | `void Reset()` | — |
| Method | `void SyncFromStore()` | — |

### `GodotLocalizationSettings` {#type-gframework-godot-setting-godotlocalizationsettings}

`public sealed class GodotLocalizationSettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLocalizationSettings(ISettingsModel model, LocalizationMap localizationMap, ILocalizationService? localizationService, Action<string>? applyGodotLocale)` | — |
| Property | `ILocalizationService? LocalizationService { get; }` | — |
| Property | `ISettingsData Data { get; }` | Inherited documentation. |
| Property | `Type DataType { get; }` | Inherited documentation. |
| Method | `Task ApplyAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void Reset()` | Inherited documentation. |

### `GodotSettings` {#type-gframework-godot-setting-godotsettings}

`public static class GodotSettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `SettingsModel<UnifiedSettingsDataRepository> CreateModel(IStorage storage, IRuntimeTypeSerializer serializer, string path, IGameDispatcher dispatcher, IDataLocationProvider? locations, AudioBusMap? audio, ValueTuple<LocalizationMap, ILocalizationService>? localization, IInputBindingStore? input, GodotGraphicsSettingsOptions? graphics)` | — |

### `GodotSettingsRuntime` {#type-gframework-godot-setting-godotsettingsruntime}

`public sealed class GodotSettingsRuntime`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSettingsRuntime(Func<CancellationToken, Task> initialize, Func<Task> save, IDisposable? ownedResource)` | — |
| Property | `bool IsAcceptingChanges { get; }` | — |
| Method | `Task FlushAsync()` | — |
| Method | `Task InitializeAsync(CancellationToken cancellationToken)` | — |
| Method | `Task RequestSaveAsync()` | — |
| Method | `Task StopAsync()` | — |
| Method | `ValueTask DisposeAsync()` | — |
| Method | `void DiscardPending()` | — |

## `GFramework.Godot.Setting.Data` {#ns-gframework-godot-setting-data}

### `AudioBusMap` {#type-gframework-godot-setting-data-audiobusmap}

`public class AudioBusMap`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioBusMap()` | — |
| Property | `bool ManageAmbientBus { get; init; }` | — |
| Property | `bool MuteBusWhenSilent { get; set; }` | — |
| Property | `float AmbientBaseDb { get; set; }` | — |
| Property | `float BgmBaseDb { get; set; }` | — |
| Property | `float MasterBaseDb { get; set; }` | — |
| Property | `float SfxBaseDb { get; set; }` | — |
| Property | `float SilenceLinearThreshold { get; set; }` | — |
| Property | `float SilentDb { get; set; }` | — |
| Property | `float UiBaseDb { get; set; }` | — |
| Property | `IList<AudioBusTarget> BgmTargets { get; set; }` | — |
| Property | `IList<AudioBusTarget> SfxTargets { get; set; }` | — |
| Property | `string Ambient { get; set; }` | — |
| Property | `string Bgm { get; set; }` | — |
| Property | `string Master { get; set; }` | — |
| Property | `string Sfx { get; set; }` | — |
| Property | `string Ui { get; set; }` | — |
| Method | `IReadOnlyList<AudioBusTarget> GetEffectiveBgmTargets()` | — |
| Method | `IReadOnlyList<AudioBusTarget> GetEffectiveSfxTargets()` | — |
| Method | `void Reset()` | — |

### `AudioBusTarget` {#type-gframework-godot-setting-data-audiobustarget}

`public readonly struct AudioBusTarget`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioBusTarget(string Name, float BaseDb)` | — |
| Property | `float BaseDb { get; init; }` | — |
| Property | `string Name { get; init; }` | — |

### `LocalizationMap` {#type-gframework-godot-setting-data-localizationmap}

`public class LocalizationMap`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `LocalizationMap()` | — |
| Constructor | `LocalizationMap(IReadOnlyDictionary<string, string> languageMap, IReadOnlyDictionary<string, string> frameworkLanguageMap)` | — |
| Property | `IReadOnlyDictionary<string, string> FrameworkLanguageMap { get; }` | — |
| Property | `IReadOnlyDictionary<string, string> LanguageMap { get; }` | — |
| Method | `string ResolveFrameworkLanguage(string? storedLanguage)` | — |
| Method | `string ResolveFrameworkLanguage(string? storedLanguage, string? fallbackLanguage)` | — |
| Method | `string ResolveGodotLocale(string? storedLanguage)` | — |
| Method | `string ResolveGodotLocale(string? storedLanguage, string? fallbackLocale)` | — |

## `GFramework.Godot.Storage` {#ns-gframework-godot-storage}

### `GodotFileStorage` {#type-gframework-godot-storage-godotfilestorage}

`public sealed class GodotFileStorage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotFileStorage(ISerializer? serializer, IAsyncKeyLockManager? lockManager)` | — |
| Method | `bool Exists(string key)` | — |
| Method | `T DeserializeSnapshot<T>(StorageSnapshot snapshot)` | Inherited documentation. |
| Method | `T Read<T>(string key)` | — |
| Method | `T Read<T>(string key, T defaultValue)` | — |
| Method | `Task CreateDirectoryAsync(string path)` | — |
| Method | `Task DeleteAsync(string key)` | — |
| Method | `Task WriteAsync<T>(string key, T value)` | — |
| Method | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> DirectoryExistsAsync(string path)` | — |
| Method | `Task<bool> ExistsAsync(string key)` | — |
| Method | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path)` | — |
| Method | `Task<IReadOnlyList<string>> ListFilesAsync(string path)` | — |
| Method | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<T> ReadAsync<T>(string key)` | — |
| Method | `void Delete(string key)` | — |
| Method | `void Dispose()` | — |
| Method | `void Write<T>(string key, T value)` | — |

## `GFramework.Godot.Testing` {#ns-gframework-godot-testing}

### `AcceptanceFlagSpec` {#type-gframework-godot-testing-acceptanceflagspec}

`public sealed class AcceptanceFlagSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AcceptanceFlagSpec(string Flag, bool RequiresValue, bool TriggersIsolation)` | — |
| Property | `bool RequiresValue { get; init; }` | — |
| Property | `bool TriggersIsolation { get; init; }` | — |
| Property | `string Flag { get; init; }` | — |

### `AcceptanceValidationResult` {#type-gframework-godot-testing-acceptancevalidationresult}

`public sealed class AcceptanceValidationResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AcceptanceValidationResult(bool IsValid, IReadOnlyList<string> Errors)` | — |
| Property | `bool IsValid { get; init; }` | — |
| Property | `IReadOnlyList<string> Errors { get; init; }` | — |

### `GodotAcceptance` {#type-gframework-godot-testing-godotacceptance}

`public sealed class GodotAcceptance`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAcceptance(string[] arguments, IEnumerable<AcceptanceFlagSpec> flagSpecs)` | — |
| Constructor | `GodotAcceptance(string[] arguments, params string[] additionalFlags)` | — |
| Property | `bool IsIsolated { get; }` | — |
| Property | `IReadOnlyList<string> Arguments { get; }` | Inherited documentation. |
| Method | `AcceptanceValidationResult ValidateArguments(IEnumerable<AcceptanceFlagSpec>? specs)` | Inherited documentation. |
| Method | `bool Has(string flag)` | — |
| Method | `IStorage CreateStorage()` | — |
| Method | `IStorage CreateStorage(ISerializer? serializer)` | — |
| Method | `string? Value(string flag)` | — |
| Method | `Task CaptureAsync(Viewport viewport, string path, CancellationToken cancellationToken)` | — |
| Method | `Task WaitFramesAsync(Node node, int count, CancellationToken cancellationToken)` | — |
| Method | `Task<int> RunAsync(GodotHostLifecycle lifecycle, Func<CancellationToken, Task> test, TimeSpan timeout)` | — |
| Method | `void ConfigureAudio(GodotAudioService audio)` | — |

### `GodotDebugConsoleLabels` {#type-gframework-godot-testing-godotdebugconsolelabels}

`public sealed class GodotDebugConsoleLabels`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDebugConsoleLabels()` | — |
| Property | `string ClearButton { get; init; }` | — |
| Property | `string CloseButton { get; init; }` | — |
| Property | `string CopiedMessage { get; init; }` | — |
| Property | `string CopyButton { get; init; }` | — |
| Property | `string ExportButton { get; init; }` | — |
| Property | `string InputPlaceholder { get; init; }` | — |
| Property | `string Title { get; init; }` | — |
| Property | `string WelcomeMessage { get; init; }` | — |

### `GodotDebugConsoleOptions` {#type-gframework-godot-testing-godotdebugconsoleoptions}

`public sealed class GodotDebugConsoleOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDebugConsoleOptions()` | — |
| Property | `Control? QuickDockSlot { get; set; }` | — |
| Property | `Func<SlashCommandDefinition, bool>? CommandVisibilityFilter { get; set; }` | — |
| Property | `Func<string, IReadOnlyList<GodotDebugConsoleSuggestion>>? CompletionProvider { get; set; }` | — |
| Property | `Func<string, string?>? ExportLogHandler { get; set; }` | — |
| Property | `Func<string, Task<SlashCommandResult>>? AsyncCommandExecutor { get; set; }` | — |
| Property | `GodotDebugConsoleLabels Labels { get; set; }` | — |
| Property | `int Layer { get; set; }` | — |
| Property | `int MaxHistoryEntries { get; set; }` | — |
| Property | `int MaxLogLines { get; set; }` | — |
| Property | `SlashCommandRegistry? Registry { get; set; }` | — |
| Property | `string? ToggleActionName { get; set; }` | — |
| Property | `StyleBox? PanelStyle { get; set; }` | — |

### `GodotDebugConsoleOverlay` {#type-gframework-godot-testing-godotdebugconsoleoverlay}

`public class GodotDebugConsoleOverlay`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDebugConsoleOverlay()` | — |
| Property | `bool IsOpen { get; }` | — |
| Property | `IReadOnlyList<string> CommandHistory { get; }` | — |
| Property | `IReadOnlyList<string> LogLines { get; }` | — |
| Method | `string GetPlainTextLog()` | — |
| Method | `Task<SlashCommandResult> SubmitCommandAsync(string rawInput)` | — |
| Method | `void _Input(InputEvent event)` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void _UnhandledInput(InputEvent event)` | Inherited documentation. |
| Method | `void AppendLine(string message, string hexColor)` | — |
| Method | `void ApplyLabels(GodotDebugConsoleLabels labels)` | — |
| Method | `void ClearOutput()` | — |
| Method | `void Close()` | — |
| Method | `void Configure(GodotDebugConsoleOptions options)` | — |
| Method | `void Open()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void Toggle()` | — |
| Event | `event EventHandler? OpenStateChanged` | — |

### `GodotDebugConsoleOverlay.GodotInternal` {#type-gframework-godot-testing-godotdebugconsoleoverlay-godotinternal}

`protected static class GodotDebugConsoleOverlay.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotDebugConsoleOverlay.MethodName` {#type-gframework-godot-testing-godotdebugconsoleoverlay-methodname}

`public class GodotDebugConsoleOverlay.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Input` | Cached name for the '_Input' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName _UnhandledInput` | Cached name for the '_UnhandledInput' method. |
| Field | `static readonly StringName AcceptSelectedSuggestion` | Cached name for the 'AcceptSelectedSuggestion' method. |
| Field | `static readonly StringName AppendLine` | Cached name for the 'AppendLine' method. |
| Field | `static readonly StringName ApplyIncrementalOutputUpdate` | Cached name for the 'ApplyIncrementalOutputUpdate' method. |
| Field | `static readonly StringName ApplyPanelStyle` | Cached name for the 'ApplyPanelStyle' method. |
| Field | `static readonly StringName ApplyQuickDockSlot` | Cached name for the 'ApplyQuickDockSlot' method. |
| Field | `static readonly StringName BuildHeaderRow` | Cached name for the 'BuildHeaderRow' method. |
| Field | `static readonly StringName BuildInputEdit` | Cached name for the 'BuildInputEdit' method. |
| Field | `static readonly StringName BuildOutputView` | Cached name for the 'BuildOutputView' method. |
| Field | `static readonly StringName BuildSuggestionList` | Cached name for the 'BuildSuggestionList' method. |
| Field | `static readonly StringName BuildVisualTree` | Cached name for the 'BuildVisualTree' method. |
| Field | `static readonly StringName ClearOutput` | Cached name for the 'ClearOutput' method. |
| Field | `static readonly StringName Close` | Cached name for the 'Close' method. |
| Field | `static readonly StringName CreateDefaultPanelStyle` | Cached name for the 'CreateDefaultPanelStyle' method. |
| Field | `static readonly StringName FlushBufferedLinesToOutputView` | Cached name for the 'FlushBufferedLinesToOutputView' method. |
| Field | `static readonly StringName FocusInputLine` | Cached name for the 'FocusInputLine' method. |
| Field | `static readonly StringName GetPlainTextLog` | Cached name for the 'GetPlainTextLog' method. |
| Field | `static readonly StringName HandleOpenKeyInput` | Cached name for the 'HandleOpenKeyInput' method. |
| Field | `static readonly StringName HasActiveOutputSelection` | Cached name for the 'HasActiveOutputSelection' method. |
| Field | `static readonly StringName HideSuggestions` | Cached name for the 'HideSuggestions' method. |
| Field | `static readonly StringName IsDefaultToggleKey` | Cached name for the 'IsDefaultToggleKey' method. |
| Field | `static readonly StringName IsPointInsideConsolePanel` | Cached name for the 'IsPointInsideConsolePanel' method. |
| Field | `static readonly StringName IsToggleTriggered` | Cached name for the 'IsToggleTriggered' method. |
| Field | `static readonly StringName MoveSuggestionSelection` | Cached name for the 'MoveSuggestionSelection' method. |
| Field | `static readonly StringName NavigateHistory` | Cached name for the 'NavigateHistory' method. |
| Field | `static readonly StringName OnCopyPressed` | Cached name for the 'OnCopyPressed' method. |
| Field | `static readonly StringName OnExportPressed` | Cached name for the 'OnExportPressed' method. |
| Field | `static readonly StringName OnInputSubmitted` | Cached name for the 'OnInputSubmitted' method. |
| Field | `static readonly StringName OnSuggestionActivated` | Cached name for the 'OnSuggestionActivated' method. |
| Field | `static readonly StringName Open` | Cached name for the 'Open' method. |
| Field | `static readonly StringName RecordHistory` | Cached name for the 'RecordHistory' method. |
| Field | `static readonly StringName RefreshSuggestions` | Cached name for the 'RefreshSuggestions' method. |
| Field | `static readonly StringName ResolveToggleActionName` | Cached name for the 'ResolveToggleActionName' method. |
| Field | `static readonly StringName SetButtonText` | Cached name for the 'SetButtonText' method. |
| Field | `static readonly StringName ShouldConsumeMouseInInput` | Cached name for the 'ShouldConsumeMouseInInput' method. |
| Field | `static readonly StringName Toggle` | Cached name for the 'Toggle' method. |

### `GodotDebugConsoleOverlay.PropertyName` {#type-gframework-godot-testing-godotdebugconsoleoverlay-propertyname}

`public class GodotDebugConsoleOverlay.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _cachedToggleAction` | Cached name for the '_cachedToggleAction' field. |
| Field | `static readonly StringName _cachedToggleActionName` | Cached name for the '_cachedToggleActionName' field. |
| Field | `static readonly StringName _clearButton` | Cached name for the '_clearButton' field. |
| Field | `static readonly StringName _closeButton` | Cached name for the '_closeButton' field. |
| Field | `static readonly StringName _copyButton` | Cached name for the '_copyButton' field. |
| Field | `static readonly StringName _exportButton` | Cached name for the '_exportButton' field. |
| Field | `static readonly StringName _historyCursor` | Cached name for the '_historyCursor' field. |
| Field | `static readonly StringName _historyDraft` | Cached name for the '_historyDraft' field. |
| Field | `static readonly StringName _inputEdit` | Cached name for the '_inputEdit' field. |
| Field | `static readonly StringName _mountedQuickDock` | Cached name for the '_mountedQuickDock' field. |
| Field | `static readonly StringName _outputView` | Cached name for the '_outputView' field. |
| Field | `static readonly StringName _outputViewDirty` | Cached name for the '_outputViewDirty' field. |
| Field | `static readonly StringName _panel` | Cached name for the '_panel' field. |
| Field | `static readonly StringName _previousFocusOwner` | Cached name for the '_previousFocusOwner' field. |
| Field | `static readonly StringName _quickDockHost` | Cached name for the '_quickDockHost' field. |
| Field | `static readonly StringName _suggestionList` | Cached name for the '_suggestionList' field. |
| Field | `static readonly StringName _titleLabel` | Cached name for the '_titleLabel' field. |
| Field | `static readonly StringName IsOpen` | Cached name for the 'IsOpen' property. |

### `GodotDebugConsoleOverlay.SignalName` {#type-gframework-godot-testing-godotdebugconsoleoverlay-signalname}

`public class GodotDebugConsoleOverlay.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotDebugConsoleSuggestion` {#type-gframework-godot-testing-godotdebugconsolesuggestion}

`public sealed class GodotDebugConsoleSuggestion`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDebugConsoleSuggestion(string InsertText, string? DisplayText, string? Description, bool AppendSpaceOnAccept)` | — |
| Property | `bool AppendSpaceOnAccept { get; init; }` | — |
| Property | `string InsertText { get; init; }` | — |
| Property | `string? Description { get; init; }` | — |
| Property | `string? DisplayText { get; init; }` | — |

### `GodotDevCommandResult` {#type-gframework-godot-testing-godotdevcommandresult}

`public sealed class GodotDevCommandResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevCommandResult(bool Succeeded, string? Message, string? ArtifactPath)` | — |
| Property | `bool Succeeded { get; init; }` | — |
| Property | `string? ArtifactPath { get; init; }` | — |
| Property | `string? Message { get; init; }` | — |
| Method | `GodotDevCommandResult Fail(string message)` | — |
| Method | `GodotDevCommandResult Ok(string? message, string? artifactPath)` | — |

### `GodotDevScriptCommand` {#type-gframework-godot-testing-godotdevscriptcommand}

`public sealed class GodotDevScriptCommand`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevScriptCommand(int Index, string RawLine, string Verb, IReadOnlyList<string> Arguments)` | — |
| Property | `int Index { get; init; }` | — |
| Property | `IReadOnlyList<string> Arguments { get; init; }` | — |
| Property | `string RawLine { get; init; }` | — |
| Property | `string Verb { get; init; }` | — |

### `GodotDevScriptOptions` {#type-gframework-godot-testing-godotdevscriptoptions}

`public sealed class GodotDevScriptOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevScriptOptions()` | — |
| Property | `bool StopOnError { get; set; }` | — |
| Property | `Func<CancellationToken, Task<string>>? DumpStateJsonAsync { get; set; }` | — |
| Property | `Func<Node>? ResolveAuditRoot { get; set; }` | — |
| Property | `Func<string, IReadOnlyList<string>, CancellationToken, Task<GodotDevCommandResult>>? ExecuteCommandAsync { get; set; }` | — |
| Property | `Func<UiReadabilityOptions>? ResolveUiReadabilityOptions { get; set; }` | — |
| Property | `string? ReportOutputPath { get; set; }` | — |
| Property | `TimeSpan StepTimeout { get; set; }` | — |

### `GodotDevScriptParser` {#type-gframework-godot-testing-godotdevscriptparser}

`public static class GodotDevScriptParser`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool TryParseWaitDuration(string? token, out int frames, out int milliseconds)` | — |
| Method | `IReadOnlyList<GodotDevScriptCommand> Parse(string? script)` | — |

### `GodotDevScriptReport` {#type-gframework-godot-testing-godotdevscriptreport}

`public sealed class GodotDevScriptReport`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevScriptReport(int SchemaVersion, bool Ok, string GeneratedAtUtc, double TotalDurationMs, int PassedSteps, int FailedSteps, IReadOnlyList<GodotDevScriptStepResult> Steps)` | — |
| Property | `bool Ok { get; init; }` | — |
| Property | `double TotalDurationMs { get; init; }` | — |
| Property | `int FailedSteps { get; init; }` | — |
| Property | `int PassedSteps { get; init; }` | — |
| Property | `int SchemaVersion { get; init; }` | — |
| Property | `IReadOnlyList<GodotDevScriptStepResult> Steps { get; init; }` | — |
| Property | `string GeneratedAtUtc { get; init; }` | — |
| Method | `string ToJson()` | — |

### `GodotDevScriptRunner` {#type-gframework-godot-testing-godotdevscriptrunner}

`public static class GodotDevScriptRunner`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task<GodotDevScriptReport> RunAsync(Node host, Viewport viewport, string script, GodotDevScriptOptions? options, CancellationToken cancellationToken)` | — |

### `GodotDevScriptStepResult` {#type-gframework-godot-testing-godotdevscriptstepresult}

`public sealed class GodotDevScriptStepResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDevScriptStepResult(int Index, string Command, bool Succeeded, double DurationMs, string? Message, string? ArtifactPath)` | — |
| Property | `bool Succeeded { get; init; }` | — |
| Property | `double DurationMs { get; init; }` | — |
| Property | `int Index { get; init; }` | — |
| Property | `string Command { get; init; }` | — |
| Property | `string? ArtifactPath { get; init; }` | — |
| Property | `string? Message { get; init; }` | — |

### `GodotUiReadabilityProbe` {#type-gframework-godot-testing-godotuireadabilityprobe}

`public static class GodotUiReadabilityProbe`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string WriteManifest(string outputDirectory, Vector2I resolution, IReadOnlyList<UiAuditScreenEntry> screens)` | — |
| Method | `UiAuditScreenEntry InspectScreen(Node auditRoot, Viewport viewport, string screenId, string? imagePath, UiReadabilityOptions? options, string? title, Image? capturedImage, IReadOnlyDictionary<string, string>? metadata)` | — |

### `IAcceptanceContext` {#type-gframework-godot-testing-iacceptancecontext}

`public interface IAcceptanceContext`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsIsolated { get; }` | — |
| Property | `IReadOnlyList<string> Arguments { get; }` | — |
| Method | `AcceptanceValidationResult ValidateArguments(IEnumerable<AcceptanceFlagSpec>? specs)` | — |
| Method | `bool Has(string flag)` | — |
| Method | `string? Value(string flag)` | — |

### `UiAuditManifest` {#type-gframework-godot-testing-uiauditmanifest}

`public sealed class UiAuditManifest`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiAuditManifest(int SchemaVersion, string Resolution, int ViewportWidth, int ViewportHeight, string GeneratedAtUtc, bool OverallPass, int TotalErrors, int TotalWarnings, IReadOnlyList<UiAuditScreenEntry> Screens)` | — |
| Property | `bool OverallPass { get; init; }` | — |
| Property | `int SchemaVersion { get; init; }` | — |
| Property | `int TotalErrors { get; init; }` | — |
| Property | `int TotalWarnings { get; init; }` | — |
| Property | `int ViewportHeight { get; init; }` | — |
| Property | `int ViewportWidth { get; init; }` | — |
| Property | `IReadOnlyList<UiAuditScreenEntry> Screens { get; init; }` | — |
| Property | `string GeneratedAtUtc { get; init; }` | — |
| Property | `string Resolution { get; init; }` | — |

### `UiAuditScreenEntry` {#type-gframework-godot-testing-uiauditscreenentry}

`public sealed class UiAuditScreenEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiAuditScreenEntry(string ScreenId, string FileName, string Title, int Width, int Height, long FileSizeBytes, bool IsNonBlank, double LumaStdDev, double NonBlackRatio, int DistinctSampledColors, double HudCoveragePercent, int VisibleControls, int VisibleLabels, int VisibleButtons, int OverlapCount, int ViewportClipCount, int LabelTruncationCount, int UnlocalizedKeyCount, int SmallButtonCount, UiContrastSummary Contrast, IReadOnlyList<UiReadabilityIssue> Issues, IReadOnlyDictionary<string, string>? Metadata)` | — |
| Property | `bool IsNonBlank { get; init; }` | — |
| Property | `double HudCoveragePercent { get; init; }` | — |
| Property | `double LumaStdDev { get; init; }` | — |
| Property | `double NonBlackRatio { get; init; }` | — |
| Property | `int DistinctSampledColors { get; init; }` | — |
| Property | `int Height { get; init; }` | — |
| Property | `int LabelTruncationCount { get; init; }` | — |
| Property | `int OverlapCount { get; init; }` | — |
| Property | `int SmallButtonCount { get; init; }` | — |
| Property | `int UnlocalizedKeyCount { get; init; }` | — |
| Property | `int ViewportClipCount { get; init; }` | — |
| Property | `int VisibleButtons { get; init; }` | — |
| Property | `int VisibleControls { get; init; }` | — |
| Property | `int VisibleLabels { get; init; }` | — |
| Property | `int Width { get; init; }` | — |
| Property | `IReadOnlyDictionary<string, string>? Metadata { get; init; }` | — |
| Property | `IReadOnlyList<UiReadabilityIssue> Issues { get; init; }` | — |
| Property | `long FileSizeBytes { get; init; }` | — |
| Property | `string FileName { get; init; }` | — |
| Property | `string ScreenId { get; init; }` | — |
| Property | `string Title { get; init; }` | — |
| Property | `UiContrastSummary Contrast { get; init; }` | — |

### `UiContrastSummary` {#type-gframework-godot-testing-uicontrastsummary}

`public sealed class UiContrastSummary`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiContrastSummary(int EvaluatedLabels, double MinContrastRatio, double MeanContrastRatio, int LowContrastCount, int CriticalContrastCount)` | — |
| Property | `double MeanContrastRatio { get; init; }` | — |
| Property | `double MinContrastRatio { get; init; }` | — |
| Property | `int CriticalContrastCount { get; init; }` | — |
| Property | `int EvaluatedLabels { get; init; }` | — |
| Property | `int LowContrastCount { get; init; }` | — |

### `UiReadabilityAnalyzer` {#type-gframework-godot-testing-uireadabilityanalyzer}

`public static class UiReadabilityAnalyzer`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool IsFontSizeTooSmall(int effectiveFontSizePx, int? minFontSizePx)` | — |
| Method | `bool IsHudCoverageExceeded(double coveragePercent, double? maxCoveragePercent)` | — |
| Method | `bool IsLineLengthExceeded(string? text, int? maxLineLengthChars)` | — |
| Method | `bool IsOutsideViewport(Rect2 controlRect, Rect2 viewportRect, float tolerancePx)` | — |
| Method | `double ComputeContrastRatio(double luminanceA, double luminanceB)` | — |
| Method | `double ComputeHudCoveragePercent(IReadOnlyList<Rect2> hudRects, Rect2 viewportRect)` | — |
| Method | `double ComputeRelativeLuminance(Color color)` | — |
| Method | `float ComputeOverlapRatio(Rect2 first, Rect2 second)` | — |
| Method | `string? FindForbiddenTextToken(string? text, IReadOnlyList<Regex> rawKeyRegexes, IReadOnlyList<string> forbiddenSubstrings)` | — |
| Method | `ValueTuple<bool, double, double, int> AnalyzePixelBlankness(ReadOnlySpan<Color> sampledPixels, double minLumaStdDev, double minNonBlackRatio)` | — |

### `UiReadabilityIssue` {#type-gframework-godot-testing-uireadabilityissue}

`public sealed class UiReadabilityIssue`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiReadabilityIssue(string Severity, string Category, string NodePath, string Message)` | — |
| Property | `string Category { get; init; }` | — |
| Property | `string Message { get; init; }` | — |
| Property | `string NodePath { get; init; }` | — |
| Property | `string Severity { get; init; }` | — |

### `UiReadabilityOptions` {#type-gframework-godot-testing-uireadabilityoptions}

`public sealed class UiReadabilityOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiReadabilityOptions()` | — |
| Property | `bool DisallowEmptyInteractiveLabels { get; set; }` | — |
| Property | `bool RequireFocusVisibleOnInteractive { get; set; }` | — |
| Property | `bool SkipScrollClippedControls { get; set; }` | — |
| Property | `double CriticalWcagContrast { get; set; }` | — |
| Property | `double MinBlankLumaStdDev { get; set; }` | — |
| Property | `double MinNonBlackRatio { get; set; }` | — |
| Property | `double MinWcagContrast { get; set; }` | — |
| Property | `double? MaxHudCoveragePercent { get; set; }` | — |
| Property | `float MinButtonHeight { get; set; }` | — |
| Property | `float MinButtonWidth { get; set; }` | — |
| Property | `float OverlapThreshold { get; set; }` | — |
| Property | `float TruncationTolerancePx { get; set; }` | — |
| Property | `float ViewportClipTolerancePx { get; set; }` | — |
| Property | `Func<Control, bool>? OverlapCandidateFilter { get; set; }` | — |
| Property | `Func<Control, Control, bool>? OverlapExemption { get; set; }` | — |
| Property | `int? MaxTextLineLengthChars { get; set; }` | — |
| Property | `int? MinFontSizePx { get; set; }` | — |
| Property | `IReadOnlyCollection<string> HudRegionNames { get; set; }` | — |
| Property | `IReadOnlyCollection<string> IgnoredControlNames { get; set; }` | — |
| Property | `IReadOnlyCollection<string> IgnoredSubtreeNames { get; set; }` | — |
| Property | `IReadOnlyCollection<string> ModalScopeNames { get; set; }` | — |
| Property | `IReadOnlyList<string> ForbiddenSubstrings { get; set; }` | — |
| Property | `IReadOnlyList<string> RawKeyRegexPatterns { get; set; }` | — |

## `GFramework.Godot.Text` {#ns-gframework-godot-text}

### `DefaultRichTextEffectRegistry` {#type-gframework-godot-text-defaultrichtexteffectregistry}

`public sealed class DefaultRichTextEffectRegistry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DefaultRichTextEffectRegistry()` | — |
| Method | `IReadOnlyList<RichTextEffect> CreateEffects(RichTextProfile profile, bool animatedEffectsEnabled)` | — |
| Method | `RichTextEffect? CreateEffect(string key, bool animatedEffectsEnabled)` | — |

### `GfRichTextLabel` {#type-gframework-godot-text-gfrichtextlabel}

`public class GfRichTextLabel`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GfRichTextLabel()` | — |
| Property | `bool AnimatedEffectsEnabled { get; set; }` | — |
| Property | `bool EnableFrameworkEffects { get; set; }` | — |
| Property | `RichTextProfile? Profile { get; set; }` | — |
| Method | `void _Ready()` | — |
| Method | `void RefreshFrameworkEffects()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `GfRichTextLabel.GodotInternal` {#type-gframework-godot-text-gfrichtextlabel-godotinternal}

`protected static class GfRichTextLabel.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GfRichTextLabel.MethodName` {#type-gframework-godot-text-gfrichtextlabel-methodname}

`public class GfRichTextLabel.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName RefreshFrameworkEffects` | Cached name for the 'RefreshFrameworkEffects' method. |

### `GfRichTextLabel.PropertyName` {#type-gframework-godot-text-gfrichtextlabel-propertyname}

`public class GfRichTextLabel.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName AnimatedEffectsEnabled` | Cached name for the 'AnimatedEffectsEnabled' property. |
| Field | `static readonly StringName EnableFrameworkEffects` | Cached name for the 'EnableFrameworkEffects' property. |
| Field | `static readonly StringName Profile` | Cached name for the 'Profile' property. |

### `GfRichTextLabel.SignalName` {#type-gframework-godot-text-gfrichtextlabel-signalname}

`public class GfRichTextLabel.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotTypewriterReveal` {#type-gframework-godot-text-godottypewriterreveal}

`public sealed class GodotTypewriterReveal`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotTypewriterReveal()` | — |
| Property | `TypewriterRevealState State { get; }` | — |
| Method | `void Bind(Label label)` | — |
| Method | `void Bind(RichTextLabel label)` | — |
| Method | `void Play(string text, bool? instantOverride)` | — |
| Method | `void Skip()` | — |
| Method | `void Update(double deltaSeconds)` | — |
| Event | `event EventHandler<TypewriterCharactersRevealedEventArgs>? CharactersRevealed` | — |
| Event | `event EventHandler? Completed` | — |

### `IRichTextEffectRegistry` {#type-gframework-godot-text-irichtexteffectregistry}

`public interface IRichTextEffectRegistry`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `IReadOnlyList<RichTextEffect> CreateEffects(RichTextProfile profile, bool animatedEffectsEnabled)` | — |
| Method | `RichTextEffect? CreateEffect(string key, bool animatedEffectsEnabled)` | — |

### `RichTextEffectEntry` {#type-gframework-godot-text-richtexteffectentry}

`public class RichTextEffectEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextEffectEntry()` | — |
| Property | `bool Enabled { get; set; }` | — |
| Property | `string Key { get; set; }` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `RichTextEffectEntry.GodotInternal` {#type-gframework-godot-text-richtexteffectentry-godotinternal}

`protected static class RichTextEffectEntry.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextEffectEntry.MethodName` {#type-gframework-godot-text-richtexteffectentry-methodname}

`public class RichTextEffectEntry.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |

### `RichTextEffectEntry.PropertyName` {#type-gframework-godot-text-richtexteffectentry-propertyname}

`public class RichTextEffectEntry.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName Enabled` | Cached name for the 'Enabled' property. |
| Field | `static readonly StringName Key` | Cached name for the 'Key' property. |

### `RichTextEffectEntry.SignalName` {#type-gframework-godot-text-richtexteffectentry-signalname}

`public class RichTextEffectEntry.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `RichTextMarkup` {#type-gframework-godot-text-richtextmarkup}

`public static class RichTextMarkup`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string Blue(string text)` | — |
| Method | `string Color(string text, string tag)` | — |
| Method | `string Effect(string text, string tag, IReadOnlyDictionary<string, object?>? env)` | — |
| Method | `string EscapeBbcode(string? text)` | — |
| Method | `string Gold(string text)` | — |
| Method | `string Green(string text)` | — |
| Method | `string Red(string text)` | — |

### `RichTextProfile` {#type-gframework-godot-text-richtextprofile}

`public class RichTextProfile`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextProfile()` | — |
| Property | `RichTextEffectEntry[] Effects { get; set; }` | — |
| Method | `RichTextProfile CreateBuiltInDefault()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `RichTextProfile.GodotInternal` {#type-gframework-godot-text-richtextprofile-godotinternal}

`protected static class RichTextProfile.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextProfile.MethodName` {#type-gframework-godot-text-richtextprofile-methodname}

`public class RichTextProfile.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName CreateBuiltInDefault` | Cached name for the 'CreateBuiltInDefault' method. |

### `RichTextProfile.PropertyName` {#type-gframework-godot-text-richtextprofile-propertyname}

`public class RichTextProfile.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName Effects` | Cached name for the 'Effects' property. |

### `RichTextProfile.SignalName` {#type-gframework-godot-text-richtextprofile-signalname}

`public class RichTextProfile.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `TypewriterCharactersRevealedEventArgs` {#type-gframework-godot-text-typewritercharactersrevealedeventargs}

`public sealed class TypewriterCharactersRevealedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TypewriterCharactersRevealedEventArgs(int revealedCount)` | — |
| Property | `int RevealedCount { get; }` | — |

### `TypewriterRevealState` {#type-gframework-godot-text-typewriterrevealstate}

`public sealed class TypewriterRevealState`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TypewriterRevealState()` | — |
| Property | `bool IsCompleted { get; }` | — |
| Property | `double CharactersPerSecond { get; set; }` | — |
| Property | `double ClausePauseSeconds { get; set; }` | — |
| Property | `double SentencePauseSeconds { get; set; }` | — |
| Property | `float Progress { get; }` | — |
| Property | `int TotalCharacters { get; }` | — |
| Property | `int VisibleCharacters { get; }` | — |
| Method | `bool Skip()` | — |
| Method | `int Advance(double deltaSeconds)` | — |
| Method | `void Start(string? plainText, bool instant)` | — |

## `GFramework.Godot.Text.Effects` {#ns-gframework-godot-text-effects}

### `RichTextBlueEffect` {#type-gframework-godot-text-effects-richtextblueeffect}

`public class RichTextBlueEffect`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextBlueEffect()` | — |
| Property | `string TagName { get; }` | — |
| Method | `bool _ProcessCustomFX(CharFXTransform charFx)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `RichTextBlueEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextblueeffect-godotinternal}

`protected static class RichTextBlueEffect.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextBlueEffect.MethodName` {#type-gframework-godot-text-effects-richtextblueeffect-methodname}

`public class RichTextBlueEffect.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextBlueEffect.PropertyName` {#type-gframework-godot-text-effects-richtextblueeffect-propertyname}

`public class RichTextBlueEffect.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName TagName` | Cached name for the 'TagName' property. |

### `RichTextBlueEffect.SignalName` {#type-gframework-godot-text-effects-richtextblueeffect-signalname}

`public class RichTextBlueEffect.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `RichTextEffectBase` {#type-gframework-godot-text-effects-richtexteffectbase}

`public abstract class RichTextEffectBase`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextEffectBase()` | — |
| Property | `string bbcode { get; }` | — |
| Property | `string TagName { get; }` | — |
| Method | `bool GetBool(CharFXTransform transform, string key, bool defaultValue)` | — |
| Method | `Color GetColor(CharFXTransform transform, string key, Color defaultValue)` | — |
| Method | `float GetFloat(CharFXTransform transform, string key, float defaultValue)` | — |
| Method | `void ApplyVisibility(CharFXTransform transform, bool defaultValue)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `RichTextEffectBase.GodotInternal` {#type-gframework-godot-text-effects-richtexteffectbase-godotinternal}

`protected static class RichTextEffectBase.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextEffectBase.MethodName` {#type-gframework-godot-text-effects-richtexteffectbase-methodname}

`public class RichTextEffectBase.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName ApplyVisibility` | Cached name for the 'ApplyVisibility' method. |
| Field | `static readonly StringName GetBool` | Cached name for the 'GetBool' method. |
| Field | `static readonly StringName GetColor` | Cached name for the 'GetColor' method. |
| Field | `static readonly StringName GetFloat` | Cached name for the 'GetFloat' method. |

### `RichTextEffectBase.PropertyName` {#type-gframework-godot-text-effects-richtexteffectbase-propertyname}

`public class RichTextEffectBase.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName bbcode` | Cached name for the 'bbcode' property. |
| Field | `static readonly StringName TagName` | Cached name for the 'TagName' property. |

### `RichTextEffectBase.SignalName` {#type-gframework-godot-text-effects-richtexteffectbase-signalname}

`public class RichTextEffectBase.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `RichTextFadeInEffect` {#type-gframework-godot-text-effects-richtextfadeineffect}

`public class RichTextFadeInEffect`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextFadeInEffect(bool animatedEffectsEnabled)` | — |
| Property | `string TagName { get; }` | — |
| Method | `bool _ProcessCustomFX(CharFXTransform charFx)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `RichTextFadeInEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextfadeineffect-godotinternal}

`protected static class RichTextFadeInEffect.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextFadeInEffect.MethodName` {#type-gframework-godot-text-effects-richtextfadeineffect-methodname}

`public class RichTextFadeInEffect.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextFadeInEffect.PropertyName` {#type-gframework-godot-text-effects-richtextfadeineffect-propertyname}

`public class RichTextFadeInEffect.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _animatedEffectsEnabled` | Cached name for the '_animatedEffectsEnabled' field. |
| Field | `static readonly StringName TagName` | Cached name for the 'TagName' property. |

### `RichTextFadeInEffect.SignalName` {#type-gframework-godot-text-effects-richtextfadeineffect-signalname}

`public class RichTextFadeInEffect.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `RichTextFlyInEffect` {#type-gframework-godot-text-effects-richtextflyineffect}

`public class RichTextFlyInEffect`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextFlyInEffect(bool animatedEffectsEnabled)` | — |
| Property | `string TagName { get; }` | — |
| Method | `bool _ProcessCustomFX(CharFXTransform charFx)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `RichTextFlyInEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextflyineffect-godotinternal}

`protected static class RichTextFlyInEffect.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextFlyInEffect.MethodName` {#type-gframework-godot-text-effects-richtextflyineffect-methodname}

`public class RichTextFlyInEffect.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |
| Field | `static readonly StringName EaseOutQuad` | Cached name for the 'EaseOutQuad' method. |

### `RichTextFlyInEffect.PropertyName` {#type-gframework-godot-text-effects-richtextflyineffect-propertyname}

`public class RichTextFlyInEffect.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _animatedEffectsEnabled` | Cached name for the '_animatedEffectsEnabled' field. |
| Field | `static readonly StringName TagName` | Cached name for the 'TagName' property. |

### `RichTextFlyInEffect.SignalName` {#type-gframework-godot-text-effects-richtextflyineffect-signalname}

`public class RichTextFlyInEffect.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `RichTextGoldEffect` {#type-gframework-godot-text-effects-richtextgoldeffect}

`public class RichTextGoldEffect`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextGoldEffect()` | — |
| Property | `string TagName { get; }` | — |
| Method | `bool _ProcessCustomFX(CharFXTransform charFx)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `RichTextGoldEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextgoldeffect-godotinternal}

`protected static class RichTextGoldEffect.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextGoldEffect.MethodName` {#type-gframework-godot-text-effects-richtextgoldeffect-methodname}

`public class RichTextGoldEffect.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextGoldEffect.PropertyName` {#type-gframework-godot-text-effects-richtextgoldeffect-propertyname}

`public class RichTextGoldEffect.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName TagName` | Cached name for the 'TagName' property. |

### `RichTextGoldEffect.SignalName` {#type-gframework-godot-text-effects-richtextgoldeffect-signalname}

`public class RichTextGoldEffect.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `RichTextGreenEffect` {#type-gframework-godot-text-effects-richtextgreeneffect}

`public class RichTextGreenEffect`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextGreenEffect()` | — |
| Property | `string TagName { get; }` | — |
| Method | `bool _ProcessCustomFX(CharFXTransform charFx)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `RichTextGreenEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextgreeneffect-godotinternal}

`protected static class RichTextGreenEffect.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextGreenEffect.MethodName` {#type-gframework-godot-text-effects-richtextgreeneffect-methodname}

`public class RichTextGreenEffect.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextGreenEffect.PropertyName` {#type-gframework-godot-text-effects-richtextgreeneffect-propertyname}

`public class RichTextGreenEffect.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName TagName` | Cached name for the 'TagName' property. |

### `RichTextGreenEffect.SignalName` {#type-gframework-godot-text-effects-richtextgreeneffect-signalname}

`public class RichTextGreenEffect.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `RichTextJitterEffect` {#type-gframework-godot-text-effects-richtextjittereffect}

`public class RichTextJitterEffect`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextJitterEffect(bool animatedEffectsEnabled)` | — |
| Property | `string TagName { get; }` | — |
| Method | `bool _ProcessCustomFX(CharFXTransform charFx)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `RichTextJitterEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextjittereffect-godotinternal}

`protected static class RichTextJitterEffect.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextJitterEffect.MethodName` {#type-gframework-godot-text-effects-richtextjittereffect-methodname}

`public class RichTextJitterEffect.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextJitterEffect.PropertyName` {#type-gframework-godot-text-effects-richtextjittereffect-propertyname}

`public class RichTextJitterEffect.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _animatedEffectsEnabled` | Cached name for the '_animatedEffectsEnabled' field. |
| Field | `static readonly StringName _noise` | Cached name for the '_noise' field. |
| Field | `static readonly StringName TagName` | Cached name for the 'TagName' property. |

### `RichTextJitterEffect.SignalName` {#type-gframework-godot-text-effects-richtextjittereffect-signalname}

`public class RichTextJitterEffect.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `RichTextRedEffect` {#type-gframework-godot-text-effects-richtextredeffect}

`public class RichTextRedEffect`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextRedEffect()` | — |
| Property | `string TagName { get; }` | — |
| Method | `bool _ProcessCustomFX(CharFXTransform charFx)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `RichTextRedEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextredeffect-godotinternal}

`protected static class RichTextRedEffect.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextRedEffect.MethodName` {#type-gframework-godot-text-effects-richtextredeffect-methodname}

`public class RichTextRedEffect.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextRedEffect.PropertyName` {#type-gframework-godot-text-effects-richtextredeffect-propertyname}

`public class RichTextRedEffect.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName TagName` | Cached name for the 'TagName' property. |

### `RichTextRedEffect.SignalName` {#type-gframework-godot-text-effects-richtextredeffect-signalname}

`public class RichTextRedEffect.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `RichTextSineEffect` {#type-gframework-godot-text-effects-richtextsineeffect}

`public class RichTextSineEffect`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RichTextSineEffect(bool animatedEffectsEnabled)` | — |
| Property | `string TagName { get; }` | — |
| Method | `bool _ProcessCustomFX(CharFXTransform charFx)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `RichTextSineEffect.GodotInternal` {#type-gframework-godot-text-effects-richtextsineeffect-godotinternal}

`protected static class RichTextSineEffect.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `RichTextSineEffect.MethodName` {#type-gframework-godot-text-effects-richtextsineeffect-methodname}

`public class RichTextSineEffect.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ProcessCustomFX` | Cached name for the '_ProcessCustomFX' method. |

### `RichTextSineEffect.PropertyName` {#type-gframework-godot-text-effects-richtextsineeffect-propertyname}

`public class RichTextSineEffect.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _animatedEffectsEnabled` | Cached name for the '_animatedEffectsEnabled' field. |
| Field | `static readonly StringName TagName` | Cached name for the 'TagName' property. |

### `RichTextSineEffect.SignalName` {#type-gframework-godot-text-effects-richtextsineeffect-signalname}

`public class RichTextSineEffect.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

## `GFramework.Godot.Typography` {#ns-gframework-godot-typography}

### `GodotFontRole` {#type-gframework-godot-typography-godotfontrole}

`public enum GodotFontRole`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Body` | — |
| Field | `Caption` | — |
| Field | `Display` | — |
| Field | `NumericHud` | — |
| Field | `Subtitle` | — |
| Field | `Title` | — |

### `GodotLocaleFontStack` {#type-gframework-godot-typography-godotlocalefontstack}

`public sealed class GodotLocaleFontStack`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLocaleFontStack()` | — |
| Property | `float CurrentTextScale { get; }` | — |
| Property | `string CurrentLocale { get; }` | — |
| Method | `int ComputeScaledFontSize(int baseSize, float scale, int minSize, int maxSize)` | — |
| Method | `IReadOnlyList<string> ResolveFallbackOrder(string? locale, IReadOnlyList<string> defaultOrder, IReadOnlyDictionary<string, IReadOnlyList<string>>? localeOverrides)` | — |
| Method | `string ResolveLocaleFamily(string? locale)` | — |
| Method | `void ApplyTextScale(float textScale)` | — |
| Method | `void Bind(ILocalizationService localization)` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void RegisterFontScaleTarget(Control control, int baseFontSize)` | — |
| Method | `void RegisterVariation(FontVariation variation, IReadOnlyList<string> defaultOrder, IReadOnlyDictionary<string, IReadOnlyList<string>>? localeOverrides, Func<string, Font?>? fontLoader)` | — |
| Method | `void SyncLocale(string locale)` | — |
| Method | `void Unbind()` | — |

### `GodotTextScaleCoordinator` {#type-gframework-godot-typography-godottextscalecoordinator}

`public static class GodotTextScaleCoordinator`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GodotTextScaleCoordinator<GodotFontRole, GodotTextScalePreset> CreateDefault(GodotTextScalePreset initialPreset, Func<GodotFontRole, Font?>? roleFontResolver, Func<Font?>? defaultFontResolver, IReadOnlyList<StringName>? regularFontThemeTypes, IReadOnlyList<ValueTuple<StringName, GodotFontRole>>? scaledThemeTypes)` | — |
| Method | `GodotTextScalePreset NormalizeDefaultPreset(GodotTextScalePreset preset)` | — |
| Method | `int ResolveCanvasSize(int baseSize, float scale, int minSize, int maxSize)` | — |
| Method | `int ResolveCanvasSize(int baseSize, int minSize, int maxSize)` | — |
| Method | `int ResolveDefaultSize(GodotFontRole role, GodotTextScalePreset preset)` | — |

### `GodotTextScaleCoordinator<TRole, TPreset>` {#type-gframework-godot-typography-godottextscalecoordinator-2}

`public sealed class GodotTextScaleCoordinator<TRole, TPreset>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotTextScaleCoordinator(TPreset initialPreset, TRole defaultBodyRole, Func<TRole, TPreset, int> sizeResolver, Func<TPreset, TPreset>? presetNormalizer, Func<TRole, Font?>? roleFontResolver, Func<Font?>? defaultFontResolver, IReadOnlyList<StringName>? regularFontThemeTypes, IReadOnlyList<ValueTuple<StringName, TRole>>? scaledThemeTypes)` | — |
| Property | `TPreset CurrentPreset { get; }` | — |
| Method | `int ResolveCanvasSize(int baseSize, int minSize, int maxSize)` | — |
| Method | `int ResolveSize(TRole role)` | — |
| Method | `int ResolveSize(TRole role, TPreset preset)` | — |
| Method | `void Apply(Control control, TRole role)` | — |
| Method | `void RefreshSceneTree()` | — |
| Method | `void SetPreset(TPreset preset, bool applyToSceneTree)` | — |
| Event | `event EventHandler? TextSizeChanged` | — |

### `GodotTextScalePreset` {#type-gframework-godot-typography-godottextscalepreset}

`public enum GodotTextScalePreset`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Compact` | — |
| Field | `ExtraLarge` | — |
| Field | `Large` | — |
| Field | `Standard` | — |

## `GFramework.Godot.UI` {#ns-gframework-godot-ui}

### `ConfirmDialogArgs` {#type-gframework-godot-ui-confirmdialogargs}

`public sealed class ConfirmDialogArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ConfirmDialogArgs(string Title, string Message, string ConfirmText, string CancelText, bool IsDestructive, string? SecondaryText)` | — |
| Property | `bool IsDestructive { get; init; }` | — |
| Property | `string CancelText { get; init; }` | — |
| Property | `string ConfirmText { get; init; }` | — |
| Property | `string Message { get; init; }` | — |
| Property | `string Title { get; init; }` | — |
| Property | `string? SecondaryText { get; init; }` | — |

### `ConfirmDialogChoice` {#type-gframework-godot-ui-confirmdialogchoice}

`public enum ConfirmDialogChoice`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Cancelled` | — |
| Field | `Confirmed` | — |
| Field | `Secondary` | — |

### `ControlAnchorLayout` {#type-gframework-godot-ui-controlanchorlayout}

`public readonly struct ControlAnchorLayout`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ControlAnchorLayout(float AnchorLeft, float AnchorTop, float AnchorRight, float AnchorBottom, float OffsetLeft, float OffsetTop, float OffsetRight, float OffsetBottom)` | — |
| Property | `float AnchorBottom { get; init; }` | — |
| Property | `float AnchorLeft { get; init; }` | — |
| Property | `float AnchorRight { get; init; }` | — |
| Property | `float AnchorTop { get; init; }` | — |
| Property | `float OffsetBottom { get; init; }` | — |
| Property | `float OffsetLeft { get; init; }` | — |
| Property | `float OffsetRight { get; init; }` | — |
| Property | `float OffsetTop { get; init; }` | — |

### `GodotAnchoredPopover` {#type-gframework-godot-ui-godotanchoredpopover}

`public class GodotAnchoredPopover`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAnchoredPopover()` | — |
| Property | `bool DismissOnOutsideClick { get; set; }` | — |
| Property | `float AnchorGap { get; set; }` | — |
| Property | `float ViewportMargin { get; set; }` | — |
| Method | `void _Input(InputEvent event)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void Dismiss()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void ShowAnchoredTo(Control anchor)` | — |
| Method | `void ShowAtAnchorRect(Rect2 anchorRect)` | — |
| Event | `event EventHandler? Dismissed` | — |

### `GodotAnchoredPopover.GodotInternal` {#type-gframework-godot-ui-godotanchoredpopover-godotinternal}

`protected static class GodotAnchoredPopover.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotAnchoredPopover.MethodName` {#type-gframework-godot-ui-godotanchoredpopover-methodname}

`public class GodotAnchoredPopover.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Input` | Cached name for the '_Input' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName Dismiss` | Cached name for the 'Dismiss' method. |
| Field | `static readonly StringName ShowAnchoredTo` | Cached name for the 'ShowAnchoredTo' method. |
| Field | `static readonly StringName ShowAtAnchorRect` | Cached name for the 'ShowAtAnchorRect' method. |

### `GodotAnchoredPopover.PropertyName` {#type-gframework-godot-ui-godotanchoredpopover-propertyname}

`public class GodotAnchoredPopover.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName AnchorGap` | Cached name for the 'AnchorGap' property. |
| Field | `static readonly StringName DismissOnOutsideClick` | Cached name for the 'DismissOnOutsideClick' property. |
| Field | `static readonly StringName ViewportMargin` | Cached name for the 'ViewportMargin' property. |

### `GodotAnchoredPopover.SignalName` {#type-gframework-godot-ui-godotanchoredpopover-signalname}

`public class GodotAnchoredPopover.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotButtonFeedback` {#type-gframework-godot-ui-godotbuttonfeedback}

`public sealed class GodotButtonFeedback`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GodotButtonFeedback Attach(BaseButton button, float hoverScale, float pressedScale, Func<bool>? reducedMotion, Action<bool, bool, bool>? render)` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void Reset()` | — |

### `GodotConfirmDialog` {#type-gframework-godot-ui-godotconfirmdialog}

`public class GodotConfirmDialog`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotConfirmDialog(ConfirmDialogArgs args, UiDialogContext<bool> context, GodotConfirmDialogOptions? options)` | — |
| Constructor | `GodotConfirmDialog(ConfirmDialogArgs args, UiDialogContext<ConfirmDialogChoice> context, GodotConfirmDialogOptions? options)` | — |
| Method | `bool IsConfirmDebounced(ulong openedAtMsec, ulong nowMsec, int debounceMs)` | — |
| Method | `Control? GetInitialFocusControl()` | Inherited documentation. |
| Method | `Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<ConfirmDialogChoice> ShowStandaloneAsync(Node parent, ConfirmDialogArgs args, GodotConfirmDialogOptions? options, CancellationToken cancellationToken)` | — |
| Method | `void _Input(InputEvent event)` | Inherited documentation. |
| Method | `void _Notification(int what)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `GodotConfirmDialog.GodotInternal` {#type-gframework-godot-ui-godotconfirmdialog-godotinternal}

`protected static class GodotConfirmDialog.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotConfirmDialog.MethodName` {#type-gframework-godot-ui-godotconfirmdialog-methodname}

`public class GodotConfirmDialog.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Input` | Cached name for the '_Input' method. |
| Field | `static readonly StringName _Notification` | Cached name for the '_Notification' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName BuildVisualTree` | Cached name for the 'BuildVisualTree' method. |
| Field | `static readonly StringName CreateActionButton` | Cached name for the 'CreateActionButton' method. |
| Field | `static readonly StringName CreateDefaultPanelStyle` | Cached name for the 'CreateDefaultPanelStyle' method. |
| Field | `static readonly StringName CreateMessageLabel` | Cached name for the 'CreateMessageLabel' method. |
| Field | `static readonly StringName CreateTitleLabel` | Cached name for the 'CreateTitleLabel' method. |
| Field | `static readonly StringName GetInitialFocusControl` | Cached name for the 'GetInitialFocusControl' method. |
| Field | `static readonly StringName IsConfirmDebounced` | Cached name for the 'IsConfirmDebounced' method. |
| Field | `static readonly StringName PlayOptionalCue` | Cached name for the 'PlayOptionalCue' method. |
| Field | `static readonly StringName UpdateResponsiveWidth` | Cached name for the 'UpdateResponsiveWidth' method. |

### `GodotConfirmDialog.PropertyName` {#type-gframework-godot-ui-godotconfirmdialog-propertyname}

`public class GodotConfirmDialog.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _cancelButton` | Cached name for the '_cancelButton' field. |
| Field | `static readonly StringName _completed` | Cached name for the '_completed' field. |
| Field | `static readonly StringName _confirmButton` | Cached name for the '_confirmButton' field. |
| Field | `static readonly StringName _messageLabel` | Cached name for the '_messageLabel' field. |
| Field | `static readonly StringName _openedAtTicksMsec` | Cached name for the '_openedAtTicksMsec' field. |
| Field | `static readonly StringName _panel` | Cached name for the '_panel' field. |
| Field | `static readonly StringName _secondaryButton` | Cached name for the '_secondaryButton' field. |
| Field | `static readonly StringName _submitting` | Cached name for the '_submitting' field. |

### `GodotConfirmDialog.SignalName` {#type-gframework-godot-ui-godotconfirmdialog-signalname}

`public class GodotConfirmDialog.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotConfirmDialogControls` {#type-gframework-godot-ui-godotconfirmdialogcontrols}

`public sealed class GodotConfirmDialogControls`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotConfirmDialogControls(PanelContainer Panel, Label TitleLabel, Label MessageLabel, Button PrimaryButton, Button? SecondaryButton, Button CancelButton)` | — |
| Property | `Button CancelButton { get; init; }` | — |
| Property | `Button PrimaryButton { get; init; }` | — |
| Property | `Button? SecondaryButton { get; init; }` | — |
| Property | `Label MessageLabel { get; init; }` | — |
| Property | `Label TitleLabel { get; init; }` | — |
| Property | `PanelContainer Panel { get; init; }` | — |

### `GodotConfirmDialogOptions` {#type-gframework-godot-ui-godotconfirmdialogoptions}

`public sealed class GodotConfirmDialogOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotConfirmDialogOptions()` | — |
| Property | `Action<GodotConfirmDialogControls>? CustomizeDialogControls { get; init; }` | — |
| Property | `Action<PanelContainer, Label, Label, Button, Button>? CustomizeControls { get; set; }` | — |
| Property | `bool AnimatePopup { get; init; }` | — |
| Property | `float MaxWidth { get; set; }` | — |
| Property | `float MinWidth { get; set; }` | — |
| Property | `IAudioCuePlayer? AudioCuePlayer { get; init; }` | — |
| Property | `int ConfirmDebounceMs { get; init; }` | — |
| Property | `string MessageThemeTypeVariation { get; set; }` | — |
| Property | `string TitleThemeTypeVariation { get; set; }` | — |
| Property | `string? CancelButtonThemeTypeVariation { get; set; }` | — |
| Property | `string? CancelCueId { get; init; }` | — |
| Property | `string? ConfirmButtonThemeTypeVariation { get; set; }` | — |
| Property | `string? ConfirmCueId { get; init; }` | — |
| Property | `string? DestructiveButtonThemeTypeVariation { get; set; }` | — |
| Property | `string? OpenCueId { get; init; }` | — |
| Property | `string? PanelThemeTypeVariation { get; init; }` | — |
| Property | `string? SecondaryButtonThemeTypeVariation { get; set; }` | — |
| Property | `StyleBox? PanelStyle { get; set; }` | — |

### `GodotControlAnchors` {#type-gframework-godot-ui-godotcontrolanchors}

`public static class GodotControlAnchors`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ControlAnchorLayout ComputeBottomLeft(Vector2 size, float marginX, float marginY)` | — |
| Method | `ControlAnchorLayout ComputeBottomRight(Vector2 size, float marginX, float marginY)` | — |
| Method | `ControlAnchorLayout ComputeTopLeft(Vector2 size, float marginX, float marginY)` | — |
| Method | `ControlAnchorLayout ComputeTopRight(Vector2 size, float marginX, float marginY)` | — |
| Method | `void PinBottomLeft(Control control, Vector2 size, float marginX, float marginY)` | — |
| Method | `void PinBottomRight(Control control, Vector2 size, float marginX, float marginY)` | — |
| Method | `void PinTopLeft(Control control, Vector2 size, float marginX, float marginY)` | — |
| Method | `void PinTopRight(Control control, Vector2 size, float marginX, float marginY)` | — |

### `GodotControllerFamily` {#type-gframework-godot-ui-godotcontrollerfamily}

`public enum GodotControllerFamily`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `GenericGamepad` | — |
| Field | `KeyboardMouse` | — |
| Field | `Nintendo` | — |
| Field | `PlayStation` | — |
| Field | `SteamDeck` | — |
| Field | `Xbox` | — |

### `GodotControllerFamilyChangedEventArgs` {#type-gframework-godot-ui-godotcontrollerfamilychangedeventargs}

`public sealed class GodotControllerFamilyChangedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotControllerFamilyChangedEventArgs(GodotControllerFamily previousFamily, GodotControllerFamily currentFamily, int? deviceIndex, string? deviceName)` | — |
| Property | `GodotControllerFamily CurrentFamily { get; }` | — |
| Property | `GodotControllerFamily PreviousFamily { get; }` | — |
| Property | `int? DeviceIndex { get; }` | — |
| Property | `string DeviceName { get; }` | — |

### `GodotControllerFamilyDetector` {#type-gframework-godot-ui-godotcontrollerfamilydetector}

`public static class GodotControllerFamilyDetector`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GodotControllerFamily DetectFromJoyName(string? joyName, string? joyGuid)` | — |

### `GodotFocusHelper` {#type-gframework-godot-ui-godotfocushelper}

`public static class GodotFocusHelper`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool CanReceiveFocus(Control? control)` | — |
| Method | `bool FocusFirstControl(Node root)` | — |
| Method | `bool HandleFocusTrapInput(Node modalRoot, InputEvent inputEvent)` | — |
| Method | `bool RestoreFocusOrFallback(Control? previousOwner, Node? fallbackRoot, Node? sceneMountRoot, Node? viewportContext)` | — |
| Method | `bool TryCycleFocusInSubtree(Node modalRoot, bool backwards)` | — |
| Method | `Control? CaptureFocusOwner(Node? contextNode)` | — |
| Method | `int ComputeNextFocusIndex(int currentIndex, int count, bool backwards)` | — |
| Method | `IReadOnlyList<Control> CollectFocusableControls(Node root, bool includeClickOnly)` | — |
| Method | `TControl? SelectRestorableFocusTarget<TControl>(TControl? previousOwner, IEnumerable<TControl>? fallbackControls, IEnumerable<TControl>? sceneHudControls, Func<TControl, bool> canFocus)` | — |

### `GodotFpsOverlay` {#type-gframework-godot-ui-godotfpsoverlay}

`public class GodotFpsOverlay`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotFpsOverlay()` | — |
| Property | `bool IsOverlayVisible { get; set; }` | — |
| Property | `Color FontColor { get; set; }` | — |
| Property | `Control.LayoutPreset CornerPreset { get; set; }` | — |
| Property | `double UpdateIntervalSeconds { get; set; }` | — |
| Property | `Func<double, RuntimePerformanceSnapshot?, bool, string>? CustomFormatter { get; set; }` | — |
| Property | `Func<string?>? ExtraLinesProvider { get; set; }` | — |
| Property | `int FontSize { get; set; }` | — |
| Property | `StyleBox? PanelStyle { get; set; }` | — |
| Property | `Vector2 Margin { get; set; }` | — |
| Method | `string FormatDiagnosticFps(double framesPerSecond, RuntimePerformanceSnapshot? snapshot, bool showDetails)` | — |
| Method | `string FormatFps(double framesPerSecond)` | — |
| Method | `string FormatOverlayText(double framesPerSecond, RuntimePerformanceSnapshot? snapshot, bool showDetails, Func<double, RuntimePerformanceSnapshot?, bool, string>? customFormatter, string? extraLines)` | — |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void AttachPerformanceMonitor(IRuntimePerformanceMonitor? monitor, bool showDetailedMetrics)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `GodotFpsOverlay.GodotInternal` {#type-gframework-godot-ui-godotfpsoverlay-godotinternal}

`protected static class GodotFpsOverlay.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotFpsOverlay.MethodName` {#type-gframework-godot-ui-godotfpsoverlay-methodname}

`public class GodotFpsOverlay.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName ApplyLabelTheme` | Cached name for the 'ApplyLabelTheme' method. |
| Field | `static readonly StringName ApplyPanelLayout` | Cached name for the 'ApplyPanelLayout' method. |
| Field | `static readonly StringName ApplyPanelTheme` | Cached name for the 'ApplyPanelTheme' method. |
| Field | `static readonly StringName CreateDefaultPanelStyle` | Cached name for the 'CreateDefaultPanelStyle' method. |
| Field | `static readonly StringName EnsureLabel` | Cached name for the 'EnsureLabel' method. |
| Field | `static readonly StringName FormatFps` | Cached name for the 'FormatFps' method. |
| Field | `static readonly StringName IsBottomAligned` | Cached name for the 'IsBottomAligned' method. |
| Field | `static readonly StringName IsRightAligned` | Cached name for the 'IsRightAligned' method. |
| Field | `static readonly StringName RefreshDisplay` | Cached name for the 'RefreshDisplay' method. |
| Field | `static readonly StringName SetLabelTextAndResize` | Cached name for the 'SetLabelTextAndResize' method. |

### `GodotFpsOverlay.PropertyName` {#type-gframework-godot-ui-godotfpsoverlay-propertyname}

`public class GodotFpsOverlay.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _cornerPreset` | Cached name for the '_cornerPreset' field. |
| Field | `static readonly StringName _elapsed` | Cached name for the '_elapsed' field. |
| Field | `static readonly StringName _fontColor` | Cached name for the '_fontColor' field. |
| Field | `static readonly StringName _fontSize` | Cached name for the '_fontSize' field. |
| Field | `static readonly StringName _label` | Cached name for the '_label' field. |
| Field | `static readonly StringName _lastDisplayedFps` | Cached name for the '_lastDisplayedFps' field. |
| Field | `static readonly StringName _lastDisplayedText` | Cached name for the '_lastDisplayedText' field. |
| Field | `static readonly StringName _margin` | Cached name for the '_margin' field. |
| Field | `static readonly StringName _overlayVisible` | Cached name for the '_overlayVisible' field. |
| Field | `static readonly StringName _panel` | Cached name for the '_panel' field. |
| Field | `static readonly StringName _panelStyle` | Cached name for the '_panelStyle' field. |
| Field | `static readonly StringName _showDetailedMetrics` | Cached name for the '_showDetailedMetrics' field. |
| Field | `static readonly StringName CornerPreset` | Cached name for the 'CornerPreset' property. |
| Field | `static readonly StringName FontColor` | Cached name for the 'FontColor' property. |
| Field | `static readonly StringName FontSize` | Cached name for the 'FontSize' property. |
| Field | `static readonly StringName IsOverlayVisible` | Cached name for the 'IsOverlayVisible' property. |
| Field | `static readonly StringName Margin` | Cached name for the 'Margin' property. |
| Field | `static readonly StringName PanelStyle` | Cached name for the 'PanelStyle' property. |
| Field | `static readonly StringName UpdateIntervalSeconds` | Cached name for the 'UpdateIntervalSeconds' property. |

### `GodotFpsOverlay.SignalName` {#type-gframework-godot-ui-godotfpsoverlay-signalname}

`public class GodotFpsOverlay.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotInputGlyphResolver` {#type-gframework-godot-ui-godotinputglyphresolver}

`public sealed class GodotInputGlyphResolver`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputGlyphResolver()` | — |
| Method | `GodotInputGlyphResolver RegisterDefaultGlyph(string actionName, string glyphKey)` | — |
| Method | `GodotInputGlyphResolver RegisterGlyph(string actionName, GodotControllerFamily family, string glyphKey)` | — |
| Method | `string GetFamilyPrefix(GodotControllerFamily family)` | — |
| Method | `string ResolveGlyphKey(string actionName, GodotControllerFamily family)` | — |

### `GodotSafeAreaCalculator` {#type-gframework-godot-ui-godotsafeareacalculator}

`public static class GodotSafeAreaCalculator`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `SafeAreaInsets CalculateInsets(Rect2I safeArea, Vector2I displaySize, SafeAreaInsets extraPadding, bool applyLeft, bool applyTop, bool applyRight, bool applyBottom)` | — |
| Method | `SafeAreaInsets CalculateScaledInsets(Rect2I safeArea, Vector2I displaySize, Vector2 viewportSize, SafeAreaInsets extraPadding, bool applyLeft, bool applyTop, bool applyRight, bool applyBottom)` | — |

### `GodotSafeAreaContainer` {#type-gframework-godot-ui-godotsafeareacontainer}

`public class GodotSafeAreaContainer`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSafeAreaContainer()` | — |
| Property | `bool ApplyBottom { get; set; }` | — |
| Property | `bool ApplyLeft { get; set; }` | — |
| Property | `bool ApplyRight { get; set; }` | — |
| Property | `bool ApplyTop { get; set; }` | — |
| Property | `bool ScaleToViewport { get; set; }` | — |
| Property | `SafeAreaInsets CurrentInsets { get; }` | — |
| Property | `SafeAreaInsets ExtraPadding { get; set; }` | — |
| Method | `void _EnterTree()` | — |
| Method | `void _ExitTree()` | — |
| Method | `void _Ready()` | — |
| Method | `void RefreshSafeArea()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `GodotSafeAreaContainer.GodotInternal` {#type-gframework-godot-ui-godotsafeareacontainer-godotinternal}

`protected static class GodotSafeAreaContainer.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotSafeAreaContainer.MethodName` {#type-gframework-godot-ui-godotsafeareacontainer-methodname}

`public class GodotSafeAreaContainer.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName DisconnectViewport` | Cached name for the 'DisconnectViewport' method. |
| Field | `static readonly StringName EnsureViewportConnected` | Cached name for the 'EnsureViewportConnected' method. |
| Field | `static readonly StringName RefreshSafeArea` | Cached name for the 'RefreshSafeArea' method. |

### `GodotSafeAreaContainer.PropertyName` {#type-gframework-godot-ui-godotsafeareacontainer-propertyname}

`public class GodotSafeAreaContainer.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _applyBottom` | Cached name for the '_applyBottom' field. |
| Field | `static readonly StringName _applyLeft` | Cached name for the '_applyLeft' field. |
| Field | `static readonly StringName _applyRight` | Cached name for the '_applyRight' field. |
| Field | `static readonly StringName _applyTop` | Cached name for the '_applyTop' field. |
| Field | `static readonly StringName _scaleToViewport` | Cached name for the '_scaleToViewport' field. |
| Field | `static readonly StringName _subscribedViewport` | Cached name for the '_subscribedViewport' field. |
| Field | `static readonly StringName ApplyBottom` | Cached name for the 'ApplyBottom' property. |
| Field | `static readonly StringName ApplyLeft` | Cached name for the 'ApplyLeft' property. |
| Field | `static readonly StringName ApplyRight` | Cached name for the 'ApplyRight' property. |
| Field | `static readonly StringName ApplyTop` | Cached name for the 'ApplyTop' property. |
| Field | `static readonly StringName ScaleToViewport` | Cached name for the 'ScaleToViewport' property. |

### `GodotSafeAreaContainer.SignalName` {#type-gframework-godot-ui-godotsafeareacontainer-signalname}

`public class GodotSafeAreaContainer.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotStickDeadzoneShaper` {#type-gframework-godot-ui-godotstickdeadzoneshaper}

`public static class GodotStickDeadzoneShaper`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `float ShapeAxis(float rawValue, float innerDeadzone, float outerThreshold, float responseExponent)` | — |
| Method | `Vector2 ShapeStick(Vector2 rawInput, float innerDeadzone, float outerThreshold, float responseExponent)` | — |
| Field | `const float DefaultInnerDeadzone` | — |
| Field | `const float DefaultOuterThreshold` | — |
| Field | `const float DefaultResponseExponent` | — |

### `GodotStyleBoxCache` {#type-gframework-godot-ui-godotstyleboxcache}

`public sealed class GodotStyleBoxCache`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotStyleBoxCache(int capacity)` | — |
| Property | `int Capacity { get; }` | — |
| Property | `int Count { get; }` | — |
| Property | `long Hits { get; }` | — |
| Property | `long Misses { get; }` | — |
| Method | `StyleBoxFlat GetOrCreate(in GodotStyleBoxSpec spec)` | — |
| Method | `void Clear()` | — |
| Field | `const int DefaultCapacity` | — |

### `GodotStyleBoxFactory` {#type-gframework-godot-ui-godotstyleboxfactory}

`public static class GodotStyleBoxFactory`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `float ApplyPaddingFloor(float padding, int borderWidth, float minClearance)` | — |
| Method | `StyleBoxFlat CreateButtonDisabled(GodotThemeTokens tokens)` | — |
| Method | `StyleBoxFlat CreateButtonHover(GodotThemeTokens tokens, bool accent)` | — |
| Method | `StyleBoxFlat CreateButtonNormal(GodotThemeTokens tokens, bool accent)` | — |
| Method | `StyleBoxFlat CreateButtonPressed(GodotThemeTokens tokens, bool accent)` | — |
| Method | `StyleBoxFlat CreateCard(GodotThemeTokens tokens)` | — |
| Method | `StyleBoxFlat CreateFlat(Color background, Color border, int borderWidth, int cornerRadius, float padX, float padY)` | — |
| Method | `StyleBoxFlat CreateFlat(in GodotStyleBoxSpec spec)` | — |
| Method | `StyleBoxFlat CreateFocusRing(GodotThemeTokens tokens)` | — |
| Method | `StyleBoxFlat CreateInputField(GodotThemeTokens tokens)` | — |
| Method | `StyleBoxFlat CreatePanel(GodotThemeTokens tokens)` | — |
| Method | `Theme BuildTheme(GodotThemeTokens tokens, Font? defaultFont)` | — |

### `GodotStyleBoxSpec` {#type-gframework-godot-ui-godotstyleboxspec}

`public readonly struct GodotStyleBoxSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotStyleBoxSpec()` | — |
| Property | `bool EnforcePaddingFloor { get; init; }` | — |
| Property | `Color Background { get; init; }` | — |
| Property | `Color Border { get; init; }` | — |
| Property | `Color ShadowColor { get; init; }` | — |
| Property | `float PadBottom { get; init; }` | — |
| Property | `float PadLeft { get; init; }` | — |
| Property | `float PadRight { get; init; }` | — |
| Property | `float PadTop { get; init; }` | — |
| Property | `int BorderBottom { get; init; }` | — |
| Property | `int BorderLeft { get; init; }` | — |
| Property | `int BorderRight { get; init; }` | — |
| Property | `int BorderTop { get; init; }` | — |
| Property | `int CornerRadius { get; init; }` | — |
| Property | `int ShadowSize { get; init; }` | — |
| Property | `Vector2 ShadowOffset { get; init; }` | — |
| Method | `GodotStyleBoxSpec Normalize()` | — |
| Method | `GodotStyleBoxSpec Uniform(Color background, Color border, int borderWidth, int cornerRadius, float padX, float padY, bool enforcePaddingFloor)` | — |

### `GodotSurfaceMotion` {#type-gframework-godot-ui-godotsurfacemotion}

`public sealed class GodotSurfaceMotion`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSurfaceMotion(Control owner)` | — |
| Method | `void Cancel()` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void StartSweep(ShaderMaterial material, double seconds, bool reducedMotion, string parameter)` | — |
| Method | `void TweenHover(float from, float to, double seconds, Action<float> apply, bool reducedMotion)` | — |

### `GodotThemeTokenReader` {#type-gframework-godot-ui-godotthemetokenreader}

`public sealed class GodotThemeTokenReader`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotThemeTokenReader(Theme theme, string defaultThemeType)` | — |
| Property | `int DefaultFontSize { get; }` | — |
| Method | `bool TryGetColor(string name, out Color value, string? themeType)` | — |
| Method | `bool TryGetConstant(string name, out int value, string? themeType)` | — |
| Method | `bool TryGetFontSize(string name, out int value, string? themeType)` | — |
| Method | `Color GetColor(string name, Color fallback, string? themeType)` | — |
| Method | `Font? GetFont(string name, string? themeType)` | — |
| Method | `int GetConstant(string name, int fallback, string? themeType)` | — |
| Method | `int GetFontSize(string name, int fallback, string? themeType)` | — |
| Method | `StyleBox? GetStylebox(string name, string? themeType)` | — |

### `GodotThemeTokens` {#type-gframework-godot-ui-godotthemetokens}

`public sealed class GodotThemeTokens`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotThemeTokens()` | — |
| Property | `Color Accent { get; init; }` | — |
| Property | `Color AccentHover { get; init; }` | — |
| Property | `Color AccentPressed { get; init; }` | — |
| Property | `Color Border { get; init; }` | — |
| Property | `Color BorderFocused { get; init; }` | — |
| Property | `Color Danger { get; init; }` | — |
| Property | `Color OverlayScrim { get; init; }` | — |
| Property | `Color Success { get; init; }` | — |
| Property | `Color Surface { get; init; }` | — |
| Property | `Color SurfaceElevated { get; init; }` | — |
| Property | `Color SurfaceSunken { get; init; }` | — |
| Property | `Color TextDisabled { get; init; }` | — |
| Property | `Color TextMuted { get; init; }` | — |
| Property | `Color TextPrimary { get; init; }` | — |
| Property | `Color Warning { get; init; }` | — |
| Property | `int BorderWidth { get; init; }` | — |
| Property | `int FocusBorderWidth { get; init; }` | — |
| Property | `int FontSizeBody { get; init; }` | — |
| Property | `int FontSizeCaption { get; init; }` | — |
| Property | `int FontSizeSubtitle { get; init; }` | — |
| Property | `int FontSizeTitle { get; init; }` | — |
| Property | `int PaddingLg { get; init; }` | — |
| Property | `int PaddingMd { get; init; }` | — |
| Property | `int PaddingSm { get; init; }` | — |
| Property | `int RadiusLg { get; init; }` | — |
| Property | `int RadiusMd { get; init; }` | — |
| Property | `int RadiusSm { get; init; }` | — |
| Method | `GodotThemeTokens CreateDefaultDark()` | — |
| Method | `GodotThemeTokens CreateHighContrast()` | — |
| Method | `GodotThemeTokens FromReader(GodotThemeTokenReader reader, GodotThemeTokens? fallback)` | — |
| Method | `GodotThemeTokens FromTheme(Theme theme, string tokenThemeType, GodotThemeTokens? fallback)` | — |
| Method | `GodotThemeTokens WithTextScale(float textScale)` | — |

### `GodotToastStack` {#type-gframework-godot-ui-godottoaststack}

`public class GodotToastStack`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotToastStack()` | — |
| Constructor | `GodotToastStack(int maxVisible, double defaultDurationSeconds)` | — |
| Property | `Control? HostControl { get; set; }` | — |
| Property | `Func<ToastMessage, GodotThemeTokens, Control>? CardFactory { get; set; }` | — |
| Property | `SafeAreaInsets CorridorInsets { get; set; }` | — |
| Property | `ToastQueueController Controller { get; }` | — |
| Method | `bool Dismiss(long id)` | — |
| Method | `bool PauseExpiration(long id, bool paused)` | — |
| Method | `ToastMessage? Show(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey)` | — |
| Method | `ToastMessage? Show(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey, ToastPriority priority)` | — |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void ClearAll()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SetTokens(GodotThemeTokens tokens)` | — |

### `GodotToastStack.GodotInternal` {#type-gframework-godot-ui-godottoaststack-godotinternal}

`protected static class GodotToastStack.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotToastStack.MethodName` {#type-gframework-godot-ui-godottoaststack-methodname}

`public class GodotToastStack.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName ApplyCorridorInsets` | Cached name for the 'ApplyCorridorInsets' method. |
| Field | `static readonly StringName AttachMarginContainerToHost` | Cached name for the 'AttachMarginContainerToHost' method. |
| Field | `static readonly StringName ClearAll` | Cached name for the 'ClearAll' method. |
| Field | `static readonly StringName Dismiss` | Cached name for the 'Dismiss' method. |
| Field | `static readonly StringName PauseExpiration` | Cached name for the 'PauseExpiration' method. |
| Field | `static readonly StringName RebuildCards` | Cached name for the 'RebuildCards' method. |

### `GodotToastStack.PropertyName` {#type-gframework-godot-ui-godottoaststack-propertyname}

`public class GodotToastStack.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _hostControl` | Cached name for the '_hostControl' field. |
| Field | `static readonly StringName _marginContainer` | Cached name for the '_marginContainer' field. |
| Field | `static readonly StringName _stackContainer` | Cached name for the '_stackContainer' field. |
| Field | `static readonly StringName _subscribed` | Cached name for the '_subscribed' field. |
| Field | `static readonly StringName HostControl` | Cached name for the 'HostControl' property. |

### `GodotToastStack.SignalName` {#type-gframework-godot-ui-godottoaststack-signalname}

`public class GodotToastStack.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotTooltipOverlay` {#type-gframework-godot-ui-godottooltipoverlay}

`public class GodotTooltipOverlay`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotTooltipOverlay()` | — |
| Property | `double HoverDelaySeconds { get; set; }` | — |
| Property | `double SwitchDelaySeconds { get; set; }` | — |
| Property | `float AnchorGap { get; set; }` | — |
| Property | `float MaxWidth { get; set; }` | — |
| Property | `float ViewportMargin { get; set; }` | — |
| Property | `string? BodyThemeTypeVariation { get; set; }` | — |
| Property | `string? PanelThemeTypeVariation { get; set; }` | — |
| Property | `string? TitleThemeTypeVariation { get; set; }` | — |
| Property | `TooltipHoverStateMachine StateMachine { get; }` | — |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void HideTooltip(object? targetKey)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void ShowAtRect(object targetKey, string body, Rect2 anchorRect, string? title)` | — |
| Method | `void ShowForControl(Control anchor, string body, string? title)` | — |

### `GodotTooltipOverlay.GodotInternal` {#type-gframework-godot-ui-godottooltipoverlay-godotinternal}

`protected static class GodotTooltipOverlay.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotTooltipOverlay.MethodName` {#type-gframework-godot-ui-godottooltipoverlay-methodname}

`public class GodotTooltipOverlay.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName ShowForControl` | Cached name for the 'ShowForControl' method. |
| Field | `static readonly StringName SyncVisualState` | Cached name for the 'SyncVisualState' method. |

### `GodotTooltipOverlay.PropertyName` {#type-gframework-godot-ui-godottooltipoverlay-propertyname}

`public class GodotTooltipOverlay.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _bodyLabel` | Cached name for the '_bodyLabel' field. |
| Field | `static readonly StringName _panel` | Cached name for the '_panel' field. |
| Field | `static readonly StringName _titleLabel` | Cached name for the '_titleLabel' field. |
| Field | `static readonly StringName AnchorGap` | Cached name for the 'AnchorGap' property. |
| Field | `static readonly StringName BodyThemeTypeVariation` | Cached name for the 'BodyThemeTypeVariation' property. |
| Field | `static readonly StringName HoverDelaySeconds` | Cached name for the 'HoverDelaySeconds' property. |
| Field | `static readonly StringName MaxWidth` | Cached name for the 'MaxWidth' property. |
| Field | `static readonly StringName PanelThemeTypeVariation` | Cached name for the 'PanelThemeTypeVariation' property. |
| Field | `static readonly StringName SwitchDelaySeconds` | Cached name for the 'SwitchDelaySeconds' property. |
| Field | `static readonly StringName TitleThemeTypeVariation` | Cached name for the 'TitleThemeTypeVariation' property. |
| Field | `static readonly StringName ViewportMargin` | Cached name for the 'ViewportMargin' property. |

### `GodotTooltipOverlay.SignalName` {#type-gframework-godot-ui-godottooltipoverlay-signalname}

`public class GodotTooltipOverlay.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotUiAffordance` {#type-gframework-godot-ui-godotuiaffordance}

`public static class GodotUiAffordance`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void ApplyDisabledState(BaseButton button, bool disabled, float disabledAlpha)` | — |
| Method | `void AttachInteractiveHover(Control control, float hoverScale, float durationSeconds)` | — |

### `GodotUiInputBridge` {#type-gframework-godot-ui-godotuiinputbridge}

`public class GodotUiInputBridge`

Connects native Godot input to UI navigation, focus recovery, controller-family detection, dynamic glyph resolution, stick deadzone shaping, and decoupled buffering/coyote action hooks.

> The host supplies its observed asynchronous action boundary; all action failures remain visible to that host.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiInputBridge()` | — |
| Property | `Action<Func<Task>> RunAction { get; set; }` | Gets or sets the host's action boundary, which must observe the supplied task. |
| Property | `Action<string, double>? RecordBufferedInput { get; set; }` | Gets or sets the decoupled callback invoked to record a buffered input action. |
| Property | `bool DispatchInInputPhase { get; set; }` | Gets or sets whether Confirm/Cancel UI dispatch runs at `GodotUiInputBridge._Input(InputEvent)` priority ahead of world handlers when an active UI view captures that action. |
| Property | `bool EnableFocusRecovery { get; set; }` | Gets or sets whether navigation input automatically recovers focus when the viewport has no focused control. |
| Property | `bool GateWorldInput { get; set; }` | Gets or sets whether unhandled world pointer and gameplay action events are gated while any visible UI view declares `UiRouteOptions.Modal`, `UiRouteOptions.BlocksWorldPointerInput`, or `UiRouteOptions.BlocksWorldActionInput` (default `true`). |
| Property | `bool IsWorldActionInputBlocked { get; }` | Gets whether visible UI views currently block world gameplay action input. |
| Property | `bool IsWorldPointerInputBlocked { get; }` | Gets whether visible UI views currently block world pointer input. |
| Property | `float StickInnerDeadzone { get; set; }` | Gets or sets the radial/axial stick inner deadzone threshold. |
| Property | `float StickOuterThreshold { get; set; }` | Gets or sets the stick outer saturation threshold. |
| Property | `float StickResponseExponent { get; set; }` | Gets or sets the stick response curve exponent. |
| Property | `Func<Control?>? FocusRecoveryFallback { get; set; }` | Gets or sets an optional fallback control resolver used when the previously focused control is unavailable. |
| Property | `Func<string, bool>? ShouldAllowCoyoteAction { get; set; }` | Gets or sets the decoupled coyote/window gate evaluated before dispatching actions. |
| Property | `Func<Task>? UnhandledCancelAsync { get; set; }` | Gets or sets the observed fallback when no UI owns Cancel, for example opening a gameplay pause menu. |
| Property | `GodotControllerFamily CurrentControllerFamily { get; }` | Gets the currently detected controller family. |
| Property | `GodotInputGlyphResolver GlyphResolver { get; }` | Gets the dynamic glyph key resolver bound to this bridge. |
| Property | `GodotUiInputBridgeController Controller { get; }` | Gets the underlying pure controller owning device state, glyph resolution, and action hooks. |
| Property | `InputDeviceContext CurrentDevice { get; }` | Inherited documentation. |
| Property | `IReadOnlyCollection<string>? BufferedActions { get; set; }` | Gets or sets optional action names forwarded to `GodotUiInputBridge.RecordBufferedInput` on non-echo press. |
| Property | `IUiService Service { get; set; }` | Gets or sets the service belonging to this scene tree. |
| Property | `string CancelAction { get; set; }` | Gets or sets the native action name used for Back/Cancel. |
| Property | `string ConfirmAction { get; set; }` | Gets or sets the native action name used for semantic UI Confirm dispatch (default `"ui_accept"`). |
| Method | `bool HasCapturingView(UiSnapshot? snapshot, UiInputAction action)` | — |
| Method | `bool ShouldBlockWorldActionInput(UiSnapshot? snapshot)` | — |
| Method | `bool ShouldBlockWorldPointerInput(UiSnapshot? snapshot)` | — |
| Method | `bool TryRecoverFocus()` | Attempts to restore GUI focus when the viewport currently has no active focus owner. Returns: `true` if focus was recovered to a valid control; otherwise `false`. |
| Method | `float ShapeAxis(float rawValue)` | Applies the configured deadzone and response curve to a single stick axis. Returns: Shaped axis value. |
| Method | `string ResolveGlyphKey(string actionName)` | Resolves the glyph key for `actionName` using the currently active controller family. Returns: Resolved glyph key. |
| Method | `Vector2 ShapeStick(Vector2 rawInput)` | Applies the configured radial deadzone and response curve to a 2D stick vector. Returns: Shaped 2D stick vector. |
| Method | `void _Input(InputEvent inputEvent)` | Tracks active input device family, remembers focus ownership, and forwards buffered/recovery/priority UI input. |
| Method | `void _Ready()` | Keeps UI navigation available while gameplay is paused. |
| Method | `void _UnhandledInput(InputEvent inputEvent)` | Dispatches non-repeated Cancel/Confirm after native GUI controls have had their turn, and gates blocked world input. |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Event | `event EventHandler<GodotControllerFamilyChangedEventArgs>? ControllerFamilyChanged` | Occurs when the active controller family transitions between input devices. |

### `GodotUiInputBridge.GodotInternal` {#type-gframework-godot-ui-godotuiinputbridge-godotinternal}

`protected static class GodotUiInputBridge.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotUiInputBridge.MethodName` {#type-gframework-godot-ui-godotuiinputbridge-methodname}

`public class GodotUiInputBridge.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Input` | Cached name for the '_Input' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName _UnhandledInput` | Cached name for the '_UnhandledInput' method. |
| Field | `static readonly StringName CaptureCurrentFocusOwner` | Cached name for the 'CaptureCurrentFocusOwner' method. |
| Field | `static readonly StringName ForwardBufferedActions` | Cached name for the 'ForwardBufferedActions' method. |
| Field | `static readonly StringName IsFocusableControl` | Cached name for the 'IsFocusableControl' method. |
| Field | `static readonly StringName IsFocusRecoveryTrigger` | Cached name for the 'IsFocusRecoveryTrigger' method. |
| Field | `static readonly StringName ResolveGlyphKey` | Cached name for the 'ResolveGlyphKey' method. |
| Field | `static readonly StringName ShapeAxis` | Cached name for the 'ShapeAxis' method. |
| Field | `static readonly StringName ShapeStick` | Cached name for the 'ShapeStick' method. |
| Field | `static readonly StringName ShouldDeferConfirmToFocusedControl` | Cached name for the 'ShouldDeferConfirmToFocusedControl' method. |
| Field | `static readonly StringName ShouldSwallowWorldEvent` | Cached name for the 'ShouldSwallowWorldEvent' method. |
| Field | `static readonly StringName TrackControllerFamily` | Cached name for the 'TrackControllerFamily' method. |
| Field | `static readonly StringName TryDispatchSemanticUiAction` | Cached name for the 'TryDispatchSemanticUiAction' method. |
| Field | `static readonly StringName TryGrabFallbackFocusControl` | Cached name for the 'TryGrabFallbackFocusControl' method. |
| Field | `static readonly StringName TryGrabLastFocusedControl` | Cached name for the 'TryGrabLastFocusedControl' method. |
| Field | `static readonly StringName TryRecoverFocus` | Cached name for the 'TryRecoverFocus' method. |

### `GodotUiInputBridge.PropertyName` {#type-gframework-godot-ui-godotuiinputbridge-propertyname}

`public class GodotUiInputBridge.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _cachedCancelAction` | Cached name for the '_cachedCancelAction' field. |
| Field | `static readonly StringName _cachedCancelActionName` | Cached name for the '_cachedCancelActionName' field. |
| Field | `static readonly StringName _cachedConfirmAction` | Cached name for the '_cachedConfirmAction' field. |
| Field | `static readonly StringName _cachedConfirmActionName` | Cached name for the '_cachedConfirmActionName' field. |
| Field | `static readonly StringName CancelAction` | Cached name for the 'CancelAction' property. |
| Field | `static readonly StringName ConfirmAction` | Cached name for the 'ConfirmAction' property. |
| Field | `static readonly StringName CurrentControllerFamily` | Cached name for the 'CurrentControllerFamily' property. |
| Field | `static readonly StringName DispatchInInputPhase` | Cached name for the 'DispatchInInputPhase' property. |
| Field | `static readonly StringName EnableFocusRecovery` | Cached name for the 'EnableFocusRecovery' property. |
| Field | `static readonly StringName GateWorldInput` | Cached name for the 'GateWorldInput' property. |
| Field | `static readonly StringName IsWorldActionInputBlocked` | Cached name for the 'IsWorldActionInputBlocked' property. |
| Field | `static readonly StringName IsWorldPointerInputBlocked` | Cached name for the 'IsWorldPointerInputBlocked' property. |
| Field | `static readonly StringName StickInnerDeadzone` | Cached name for the 'StickInnerDeadzone' property. |
| Field | `static readonly StringName StickOuterThreshold` | Cached name for the 'StickOuterThreshold' property. |
| Field | `static readonly StringName StickResponseExponent` | Cached name for the 'StickResponseExponent' property. |

### `GodotUiInputBridge.SignalName` {#type-gframework-godot-ui-godotuiinputbridge-signalname}

`public class GodotUiInputBridge.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotUiInputBridgeController` {#type-gframework-godot-ui-godotuiinputbridgecontroller}

`public sealed class GodotUiInputBridgeController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiInputBridgeController(GodotInputGlyphResolver? glyphResolver)` | — |
| Property | `Action<string, double>? RecordBufferedInput { get; set; }` | — |
| Property | `Action<string, GodotControllerFamily>? OnActionDispatched { get; set; }` | — |
| Property | `float StickInnerDeadzone { get; set; }` | — |
| Property | `float StickOuterThreshold { get; set; }` | — |
| Property | `float StickResponseExponent { get; set; }` | — |
| Property | `Func<string, bool>? ShouldAllowCoyoteAction { get; set; }` | — |
| Property | `GodotControllerFamily CurrentControllerFamily { get; }` | — |
| Property | `GodotInputGlyphResolver GlyphResolver { get; }` | — |
| Property | `InputDeviceContext CurrentDevice { get; }` | Inherited documentation. |
| Method | `bool NotifyActionPressed(string actionName, double timestampSeconds)` | — |
| Method | `bool NotifyGamepadInput(int deviceIndex, string? joyName, string? joyGuid)` | — |
| Method | `bool NotifyKeyboardMouseInput()` | — |
| Method | `bool TryRecoverFocus(bool hasActiveFocus, Func<bool> tryFocusPreferred, Func<bool>? tryFocusFallback)` | — |
| Method | `float ShapeAxis(float rawValue)` | — |
| Method | `string ResolveGlyphKey(string actionName)` | — |
| Method | `Vector2 ShapeStick(Vector2 rawInput)` | — |
| Event | `event EventHandler<GodotControllerFamilyChangedEventArgs>? ControllerFamilyChanged` | — |

### `GodotUiLayoutMeasure` {#type-gframework-godot-ui-godotuilayoutmeasure}

`public static class GodotUiLayoutMeasure`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `float ComputePreservedHeight(float currentHeight, float customMinHeight, float combinedMinHeight)` | — |
| Method | `float ComputeWrappedWidth(float targetWidth, float customMinWidth, float scaleX)` | — |
| Method | `float MeasurePanelHeightForWidth(PanelContainer panel, float panelWidth, float minHeight)` | — |
| Method | `float MeasureRichTextHeightForWidth(RichTextLabel label, float width, float minHeight)` | — |
| Method | `Rect2 ClampAndResetModal(Control modal, float margin, bool center)` | — |
| Method | `Rect2 ClampAndResetModal(Control modal, Vector2 preferredSize, float margin, bool center)` | — |
| Method | `Rect2 ComputeCenteredModalRect(Vector2 viewportSize, Vector2 preferredSize, float margin)` | — |
| Method | `Rect2 ComputeClampedModalRect(Vector2 viewportSize, Vector2 preferredSize, Vector2 currentPosition, float margin, bool center)` | — |
| Method | `Rect2 ComputeClampedPopoverRect(Rect2 anchorRect, Vector2 contentSize, Rect2 viewportRect, float margin, float gap)` | — |
| Method | `Vector2 ComputeLogicalViewportSize(Vector2 visibleRectSize, Vector2I windowSize, float contentScaleFactor)` | — |
| Method | `Vector2 ResolveLogicalViewportSize(Control control)` | — |
| Method | `void SyncWrappedLabelWidth(Label label, float targetWidth)` | — |
| Method | `void SyncWrappedLabelWidths(Control root, float availableWidth)` | — |

### `GodotUiMotion` {#type-gframework-godot-ui-godotuimotion}

`public static class GodotUiMotion`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool GlobalReducedMotion { get; set; }` | — |
| Method | `Color ComputeRestingModulate(Color currentModulate)` | — |
| Method | `double ComputeStaggerDelay(int index, double stepSeconds, bool reducedMotion)` | — |
| Method | `double ResolveEffectiveDuration(double durationSeconds, bool reducedMotion)` | — |
| Method | `float ClampAlpha(float alpha)` | — |
| Method | `float NormalizeScale(float scale)` | — |
| Method | `IReadOnlyList<Tween> StaggerReveal(IEnumerable<Control> items, bool reducedMotion, double stepSeconds, double durationSeconds, float initialScale, float initialAlpha, Action<Control>? onItemRevealed)` | — |
| Method | `IReadOnlyList<Tween> StaggerReveal(IEnumerable<Control> items, GodotUiMotionOptions options, Action<Control>? onItemRevealed)` | — |
| Method | `Tween? AnimateCollapsible(Node owner, Control clipHost, Control content, bool expand, ref Tween? activeTween, bool reducedMotion, float slideOffsetY, Control? settleBounceTarget, Action? onCompleted)` | — |
| Method | `Tween? AnimateEntrance(Control control, bool reducedMotion, float offsetY, double durationSeconds, float initialAlpha)` | — |
| Method | `Tween? AnimateEntrance(Control control, GodotUiMotionOptions options)` | — |
| Method | `Tween? AnimatePopup(Control panel, bool reducedMotion, double durationSeconds, float initialScale, float initialAlpha)` | — |
| Method | `Tween? AnimatePopup(Control panel, GodotUiMotionOptions options)` | — |
| Method | `Tween? PulseHighlight(Control control, Color flashColor, Color baseColor, bool reducedMotion, double durationSeconds)` | — |
| Method | `void CancelAndRestore(Control control)` | — |

### `GodotUiMotionOptions` {#type-gframework-godot-ui-godotuimotionoptions}

`public sealed class GodotUiMotionOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiMotionOptions()` | — |
| Property | `bool ReducedMotion { get; init; }` | — |
| Property | `double DurationSeconds { get; init; }` | — |
| Property | `double StaggerStepSeconds { get; init; }` | — |
| Property | `float InitialAlpha { get; init; }` | — |
| Property | `float InitialScale { get; init; }` | — |
| Property | `float OffsetY { get; init; }` | — |
| Property | `Tween.EaseType Ease { get; init; }` | — |
| Property | `Tween.TransitionType Transition { get; init; }` | — |

### `GodotUiRegistrationExtensions` {#type-gframework-godot-ui-godotuiregistrationextensions}

`public static class GodotUiRegistrationExtensions`

Registers ordinary Control factories and PackedScene resources without generated page-provider code.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `UiRoute RegisterGodotRetained(UiRegistry registry, string routeKey, Control instance, UiRouteOptions? options)` | — |
| Method | `void RegisterGodot(UiRegistry registry, UiRoute route, Func<UiViewContext, Control> create)` | Registers a parameterless native view factory without placeholder route arguments. |
| Method | `void RegisterGodot(UiRegistry registry, UiRoute route, IServiceProvider services, Func<IServiceProvider, UiViewContext, Control> create)` | Registers a DI-backed parameterless native view factory. |
| Method | `void RegisterGodot<TArgs>(UiRegistry registry, UiRoute<TArgs> route, Func<TArgs, UiViewContext, Control> create)` | Registers a native view factory with strongly typed route arguments and instance actions. |
| Method | `void RegisterGodot<TArgs>(UiRegistry registry, UiRoute<TArgs> route, IServiceProvider services, Func<IServiceProvider, TArgs, UiViewContext, Control> create)` | Registers a DI-backed native view factory with strongly typed route arguments. |
| Method | `void RegisterGodotConfirmDialog(UiRegistry registry, UiDialogRoute<ConfirmDialogArgs, bool> route, GodotConfirmDialogOptions? options)` | — |
| Method | `void RegisterGodotConfirmDialog(UiRegistry registry, UiDialogRoute<ConfirmDialogArgs, ConfirmDialogChoice> route, GodotConfirmDialogOptions? options)` | — |
| Method | `void RegisterGodotDialog<TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, Func<TArgs, UiDialogContext<TResult>, Control> create)` | Registers a typed native dialog. |
| Method | `void RegisterGodotDialog<TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, IServiceProvider services, Func<IServiceProvider, TArgs, UiDialogContext<TResult>, Control> create)` | Registers a DI-backed typed native dialog factory. |
| Method | `void RegisterGodotDialog<TResult>(UiRegistry registry, UiDialogRoute<TResult> route, Func<UiDialogContext<TResult>, Control> create)` | Registers a parameterless typed native dialog. |
| Method | `void RegisterGodotDialogScene<TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, PackedScene scene, Action<Control, TArgs, UiDialogContext<TResult>>? bind)` | Registers a dialog scene with a `Control` root and optional binding. |
| Method | `void RegisterGodotDialogScene<TControl, TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, PackedScene scene, Action<TControl, TArgs, UiDialogContext<TResult>> bind)` | Registers a dialog scene with a typed `Control` root and required binding. |
| Method | `void RegisterGodotDialogScene<TControl, TArgs, TResult>(UiRegistry registry, UiDialogRoute<TArgs, TResult> route, PackedScene scene, IServiceProvider services, Action<TControl, IServiceProvider, TArgs, UiDialogContext<TResult>> bind)` | Registers a DI-backed dialog scene with a typed `Control` root. |
| Method | `void RegisterGodotDialogScene<TControl, TResult>(UiRegistry registry, UiDialogRoute<TResult> route, PackedScene scene, Action<TControl, UiDialogContext<TResult>> bind)` | Registers a parameterless dialog scene with a typed `Control` root and required binding. |
| Method | `void RegisterGodotDialogScene<TResult>(UiRegistry registry, UiDialogRoute<TResult> route, PackedScene scene, Action<Control, UiDialogContext<TResult>>? bind)` | Registers a parameterless dialog scene with a `Control` root and optional binding. |
| Method | `void RegisterGodotRetained(UiRegistry registry, UiRoute route, Control instance, Action<UiViewContext>? onBind)` | — |
| Method | `void RegisterGodotRetained<TArgs>(UiRegistry registry, UiRoute<TArgs> route, Control instance, Action<TArgs, UiViewContext>? onBind)` | — |
| Method | `void RegisterGodotScene(UiRegistry registry, UiRoute route, PackedScene scene, Action<Control, UiViewContext>? bind)` | Registers a parameterless scene with a `Control` root and optional binding. |
| Method | `void RegisterGodotScene<TArgs>(UiRegistry registry, UiRoute<TArgs> route, PackedScene scene, Action<Control, TArgs, UiViewContext>? bind)` | Registers a scene with a `Control` root and optional binding. |
| Method | `void RegisterGodotScene<TControl, TArgs>(UiRegistry registry, UiRoute<TArgs> route, PackedScene scene, Action<TControl, TArgs, UiViewContext> bind)` | Registers a scene with a typed `Control` root and required binding. |
| Method | `void RegisterGodotScene<TControl, TArgs>(UiRegistry registry, UiRoute<TArgs> route, PackedScene scene, IServiceProvider services, Action<TControl, IServiceProvider, TArgs, UiViewContext> bind)` | Registers a DI-backed scene with a typed `Control` root and binding callback. |
| Method | `void RegisterGodotScene<TControl>(UiRegistry registry, UiRoute route, PackedScene scene, Action<TControl, UiViewContext> bind)` | Registers a parameterless scene with a typed `Control` root and required binding. |
| Method | `void RegisterGodotScene<TControl>(UiRegistry registry, UiRoute route, PackedScene scene, IServiceProvider services, Action<TControl, IServiceProvider, UiViewContext> bind)` | Registers a DI-backed parameterless scene with a typed `Control` root. |

### `GodotUiRoot` {#type-gframework-godot-ui-godotuiroot}

`public class GodotUiRoot`

Default native UI host. Visual layers, modal shields and focus are mounted beneath this node.

> Attach it before constructing UiService. Stop the service before freeing this root.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiRoot()` | — |
| Property | `bool EnableModalFocusTrap { get; set; }` | — |
| Property | `GodotUiRootOptions Options { get; set; }` | — |
| Property | `IUiService? UiService { get; set; }` | — |
| Property | `Node? SceneMountRoot { get; set; }` | — |
| Method | `bool ClearRouteScrim(string routeKey)` | — |
| Method | `object? CaptureFocus()` | Inherited documentation. |
| Method | `ValueTuple<bool, Color, bool> ResolveScrimPolicy(UiRouteOptions routeOptions, GodotUiRootOptions? rootOptions, GodotUiRouteScrimOptions? routeScrim)` | — |
| Method | `void _Input(InputEvent event)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void Attach(IUiView view, int layer, long order)` | Inherited documentation. |
| Method | `void ConfigureRouteScrim(string routeKey, Color? scrimColor, bool? dismissOnClick, bool? enabled)` | — |
| Method | `void ConfigureRouteScrim(string routeKey, GodotUiRouteScrimOptions scrimOptions)` | — |
| Method | `void Detach(IUiView view)` | Inherited documentation. |
| Method | `void Focus(IUiView view)` | Inherited documentation. |
| Method | `void RestoreFocus(object? bookmark)` | Inherited documentation. |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `GodotUiRoot.GodotInternal` {#type-gframework-godot-ui-godotuiroot-godotinternal}

`protected static class GodotUiRoot.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotUiRoot.MethodName` {#type-gframework-godot-ui-godotuiroot-methodname}

`public class GodotUiRoot.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Input` | Cached name for the '_Input' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName ClearRouteScrim` | Cached name for the 'ClearRouteScrim' method. |
| Field | `static readonly StringName FindTopVisibleControl` | Cached name for the 'FindTopVisibleControl' method. |
| Field | `static readonly StringName FindTopVisibleModalControl` | Cached name for the 'FindTopVisibleModalControl' method. |
| Field | `static readonly StringName GetOrCreateLayer` | Cached name for the 'GetOrCreateLayer' method. |

### `GodotUiRoot.PropertyName` {#type-gframework-godot-ui-godotuiroot-propertyname}

`public class GodotUiRoot.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName EnableModalFocusTrap` | Cached name for the 'EnableModalFocusTrap' property. |
| Field | `static readonly StringName SceneMountRoot` | Cached name for the 'SceneMountRoot' property. |

### `GodotUiRoot.SignalName` {#type-gframework-godot-ui-godotuiroot-signalname}

`public class GodotUiRoot.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotUiRootOptions` {#type-gframework-godot-ui-godotuirootoptions}

`public sealed class GodotUiRootOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiRootOptions()` | — |
| Property | `Action<IUiView>? OnModalShieldClicked { get; set; }` | — |
| Property | `bool ClickShieldToDismissModal { get; set; }` | — |
| Property | `Color ModalShieldColor { get; set; }` | — |
| Property | `IDictionary<string, GodotUiRouteScrimOptions> RouteScrims { get; }` | — |

### `GodotUiRouteScrimOptions` {#type-gframework-godot-ui-godotuiroutescrimoptions}

`public sealed class GodotUiRouteScrimOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiRouteScrimOptions(Color? ScrimColor, bool? DismissOnClick, bool? Enabled)` | — |
| Property | `bool? DismissOnClick { get; init; }` | — |
| Property | `bool? Enabled { get; init; }` | — |
| Property | `Color? ScrimColor { get; init; }` | — |

### `GodotUiView` {#type-gframework-godot-ui-godotuiview}

`public sealed class GodotUiView`

Owns a Godot Control instance and preserves its authored input settings across activation changes.

> The UI service disposes this lease on the Godot thread. Scene scripts never need a page-provider interface.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiView(Control control, UiRouteOptions options)` | Creates an owned lease around a detached scene. |
| Constructor | `GodotUiView(Control control, UiRouteOptions options, bool ownsControl, string? routeKey)` | Creates a native view wrapper with explicit ownership and route key metadata. |
| Property | `bool IsAlive { get; }` | Inherited documentation. |
| Property | `bool RetainInstance { get; }` | Gets whether this view retains its Control instance instead of freeing it on close. |
| Property | `Control Control { get; }` | Gets the owned native view for mounting and native focus handling. |
| Property | `string? RouteKey { get; }` | Gets the optional route key associated with this native view. |
| Property | `UiRouteOptions Options { get; }` | Gets the route policy shared with the service. |
| Method | `Task CloseAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task OpenAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `ValueTask DisposeAsync()` | Inherited documentation. |
| Method | `void ApplyEffectiveOptions(UiRouteOptions options)` | Inherited documentation. |
| Method | `void SetActive(bool active)` | Inherited documentation. |
| Method | `void SetVisible(bool visible)` | Inherited documentation. |

### `IGodotUiActivation` {#type-gframework-godot-ui-igodotuiactivation}

`public interface IGodotUiActivation`

Optional interaction notifications, independent of opening, visibility, and gameplay pause.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void OnActivated()` | Called when this view becomes eligible for interaction. |
| Method | `void OnDeactivated()` | Called when a modal or navigation removes interaction eligibility. |

### `IGodotUiInitialFocus` {#type-gframework-godot-ui-igodotuiinitialfocus}

`public interface IGodotUiInitialFocus`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Control? GetInitialFocusControl()` | — |

### `IGodotUiLifecycle` {#type-gframework-godot-ui-igodotuilifecycle}

`public interface IGodotUiLifecycle`

Optional business lifecycle implemented by an ordinary Control scene.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task CloseAsync(CancellationToken cancellationToken)` | Unsubscribes business events before the host detaches the scene. Returns: Cleanup completion. |
| Method | `Task OpenAsync(CancellationToken cancellationToken)` | Prepares a mounted, hidden scene. Subscribe to business events here. Returns: Preparation completion. |

### `SafeAreaInsets` {#type-gframework-godot-ui-safeareainsets}

`public readonly struct SafeAreaInsets`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SafeAreaInsets(int Left, int Top, int Right, int Bottom)` | — |
| Property | `int Bottom { get; init; }` | — |
| Property | `int Left { get; init; }` | — |
| Property | `int Right { get; init; }` | — |
| Property | `int Top { get; init; }` | — |
| Property | `SafeAreaInsets Zero { get; }` | — |
| Method | `SafeAreaInsets Add(SafeAreaInsets other)` | — |
| Method | `SafeAreaInsets Uniform(int all)` | — |

### `ToastMessage` {#type-gframework-godot-ui-toastmessage}

`public sealed class ToastMessage`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ToastMessage(long Id, string Text, ToastSeverity Severity, double DurationSeconds, double RemainingSeconds, string? DeduplicationKey, int RepeatCount)` | — |
| Property | `bool IsExpirationPaused { get; init; }` | — |
| Property | `double DurationSeconds { get; init; }` | — |
| Property | `double RemainingSeconds { get; init; }` | — |
| Property | `int RepeatCount { get; init; }` | — |
| Property | `long Id { get; init; }` | — |
| Property | `string Text { get; init; }` | — |
| Property | `string? DeduplicationKey { get; init; }` | — |
| Property | `ToastPriority Priority { get; init; }` | — |
| Property | `ToastSeverity Severity { get; init; }` | — |

### `ToastPriority` {#type-gframework-godot-ui-toastpriority}

`public enum ToastPriority`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Critical` | — |
| Field | `High` | — |
| Field | `Low` | — |
| Field | `Normal` | — |

### `ToastQueueController` {#type-gframework-godot-ui-toastqueuecontroller}

`public sealed class ToastQueueController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ToastQueueController(int maxVisible, double defaultDurationSeconds)` | — |
| Property | `IReadOnlyList<ToastMessage> ActiveMessages { get; }` | — |
| Method | `bool Dismiss(long id)` | — |
| Method | `bool PauseExpiration(long id, bool paused)` | — |
| Method | `bool Update(double deltaSeconds)` | — |
| Method | `ToastMessage? Enqueue(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey)` | — |
| Method | `ToastMessage? Enqueue(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey, ToastPriority priority)` | — |
| Method | `void Clear()` | — |
| Event | `event EventHandler? Changed` | — |

### `ToastSeverity` {#type-gframework-godot-ui-toastseverity}

`public enum ToastSeverity`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Error` | — |
| Field | `Info` | — |
| Field | `Success` | — |
| Field | `Warning` | — |

### `TooltipHoverStateMachine` {#type-gframework-godot-ui-tooltiphoverstatemachine}

`public sealed class TooltipHoverStateMachine`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TooltipHoverStateMachine(double hoverDelaySeconds, double switchDelaySeconds, double switchGraceSeconds)` | — |
| Property | `bool IsVisible { get; }` | — |
| Property | `double HoverDelaySeconds { get; set; }` | — |
| Property | `double SwitchDelaySeconds { get; set; }` | — |
| Property | `double SwitchGraceSeconds { get; set; }` | — |
| Property | `object? ActiveTarget { get; }` | — |
| Property | `Rect2 ActiveAnchor { get; }` | — |
| Property | `string ActiveBody { get; }` | — |
| Property | `string ActiveTitle { get; }` | — |
| Method | `bool RequestHide(object? targetKey)` | — |
| Method | `bool RequestShow(object targetKey, string body, Rect2 anchorRect, string? title)` | — |
| Method | `bool Update(double deltaSeconds)` | — |
| Method | `Rect2 ComputeSnappedRect(Rect2 anchorRect, Vector2 contentSize, Rect2 viewportRect, float margin, float gap)` | — |

## `GFramework.Godot.UI.Settings` {#ns-gframework-godot-ui-settings}

### `ActiveSettingsSectionChangedEventArgs` {#type-gframework-godot-ui-settings-activesettingssectionchangedeventargs}

`public sealed class ActiveSettingsSectionChangedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ActiveSettingsSectionChangedEventArgs(IGameSettingsSection? activeSection)` | — |
| Property | `IGameSettingsSection? ActiveSection { get; }` | — |

### `GodotRebindRow` {#type-gframework-godot-ui-settings-godotrebindrow}

`public class GodotRebindRow`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotRebindRow(string actionName, string displayLabel, IInputBindingStore store, GodotRebindRowOptions? options)` | — |
| Constructor | `GodotRebindRow(string actionName, string displayLabel, InputBindingDraft draft, GodotRebindRowOptions? options)` | — |
| Property | `bool IsListening { get; }` | — |
| Property | `RebindConflictInfo? PendingConflict { get; }` | — |
| Property | `RebindRowController Controller { get; }` | — |
| Property | `string ActionName { get; }` | — |
| Method | `void _Input(InputEvent event)` | Inherited documentation. |
| Method | `void _Notification(int what)` | Inherited documentation. |
| Method | `void BeginListening()` | — |
| Method | `void CancelConflict()` | — |
| Method | `void CancelListening()` | — |
| Method | `void ConfirmConflictSwap()` | — |
| Method | `void RefreshDisplay()` | — |
| Method | `void ResetToDefault()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Event | `event EventHandler<RebindCommittedEventArgs>? RebindCommitted` | — |
| Event | `event EventHandler<RebindConflictEventArgs>? ConflictDetected` | — |

### `GodotRebindRow.GodotInternal` {#type-gframework-godot-ui-settings-godotrebindrow-godotinternal}

`protected static class GodotRebindRow.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotRebindRow.MethodName` {#type-gframework-godot-ui-settings-godotrebindrow-methodname}

`public class GodotRebindRow.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Input` | Cached name for the '_Input' method. |
| Field | `static readonly StringName _Notification` | Cached name for the '_Notification' method. |
| Field | `static readonly StringName BeginListening` | Cached name for the 'BeginListening' method. |
| Field | `static readonly StringName BuildMainRow` | Cached name for the 'BuildMainRow' method. |
| Field | `static readonly StringName CancelConflict` | Cached name for the 'CancelConflict' method. |
| Field | `static readonly StringName CancelListening` | Cached name for the 'CancelListening' method. |
| Field | `static readonly StringName ConfirmConflictSwap` | Cached name for the 'ConfirmConflictSwap' method. |
| Field | `static readonly StringName IsCaptureCandidate` | Cached name for the 'IsCaptureCandidate' method. |
| Field | `static readonly StringName OnBindingButtonPressed` | Cached name for the 'OnBindingButtonPressed' method. |
| Field | `static readonly StringName OnVisibilityChanged` | Cached name for the 'OnVisibilityChanged' method. |
| Field | `static readonly StringName RefreshDisplay` | Cached name for the 'RefreshDisplay' method. |
| Field | `static readonly StringName ResetToDefault` | Cached name for the 'ResetToDefault' method. |

### `GodotRebindRow.PropertyName` {#type-gframework-godot-ui-settings-godotrebindrow-propertyname}

`public class GodotRebindRow.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _bindingButton` | Cached name for the '_bindingButton' field. |
| Field | `static readonly StringName _conflictBar` | Cached name for the '_conflictBar' field. |
| Field | `static readonly StringName _conflictLabel` | Cached name for the '_conflictLabel' field. |
| Field | `static readonly StringName ActionName` | Cached name for the 'ActionName' property. |
| Field | `static readonly StringName IsListening` | Cached name for the 'IsListening' property. |

### `GodotRebindRow.SignalName` {#type-gframework-godot-ui-settings-godotrebindrow-signalname}

`public class GodotRebindRow.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotRebindRowOptions` {#type-gframework-godot-ui-settings-godotrebindrowoptions}

`public sealed class GodotRebindRowOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotRebindRowOptions()` | — |
| Property | `bool PromptOnConflict { get; init; }` | — |
| Property | `Func<InputBindingDescriptor, string>? BindingDisplayFormatter { get; init; }` | — |
| Property | `Func<RebindConflictInfo, string>? ConflictPromptFormatter { get; init; }` | — |
| Property | `string CancelText { get; init; }` | — |
| Property | `string ListeningPromptText { get; init; }` | — |
| Property | `string ResetButtonText { get; init; }` | — |
| Property | `string SwapConfirmText { get; init; }` | — |
| Property | `string UnboundText { get; init; }` | — |

### `GodotSettingsShell` {#type-gframework-godot-ui-settings-godotsettingsshell}

`public class GodotSettingsShell`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSettingsShell(GodotSettingsShellOptions? options)` | — |
| Property | `SettingsRowFactory RowFactory { get; }` | — |
| Property | `SettingsShellController Controller { get; }` | — |
| Method | `bool UnregisterSection(string sectionId)` | — |
| Method | `Task RevertAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<int> ApplyAllAsync(CancellationToken cancellationToken)` | — |
| Method | `void RefreshAll()` | — |
| Method | `void RegisterSection(IGameSettingsSection section)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Event | `event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed` | — |

### `GodotSettingsShell.GodotInternal` {#type-gframework-godot-ui-settings-godotsettingsshell-godotinternal}

`protected static class GodotSettingsShell.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotSettingsShell.MethodName` {#type-gframework-godot-ui-settings-godotsettingsshell-methodname}

`public class GodotSettingsShell.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName OnApplyPressed` | Cached name for the 'OnApplyPressed' method. |
| Field | `static readonly StringName OnResetPressed` | Cached name for the 'OnResetPressed' method. |
| Field | `static readonly StringName OnRevertPressed` | Cached name for the 'OnRevertPressed' method. |
| Field | `static readonly StringName RebuildTabs` | Cached name for the 'RebuildTabs' method. |
| Field | `static readonly StringName RefreshAll` | Cached name for the 'RefreshAll' method. |
| Field | `static readonly StringName UnregisterSection` | Cached name for the 'UnregisterSection' method. |
| Field | `static readonly StringName UpdateControlStates` | Cached name for the 'UpdateControlStates' method. |

### `GodotSettingsShell.PropertyName` {#type-gframework-godot-ui-settings-godotsettingsshell-propertyname}

`public class GodotSettingsShell.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _applyButton` | Cached name for the '_applyButton' field. |
| Field | `static readonly StringName _contentHost` | Cached name for the '_contentHost' field. |
| Field | `static readonly StringName _resetButton` | Cached name for the '_resetButton' field. |
| Field | `static readonly StringName _revertButton` | Cached name for the '_revertButton' field. |
| Field | `static readonly StringName _scrollContainer` | Cached name for the '_scrollContainer' field. |
| Field | `static readonly StringName _tabBar` | Cached name for the '_tabBar' field. |

### `GodotSettingsShell.SignalName` {#type-gframework-godot-ui-settings-godotsettingsshell-signalname}

`public class GodotSettingsShell.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotSettingsShellOptions` {#type-gframework-godot-ui-settings-godotsettingsshelloptions}

`public sealed class GodotSettingsShellOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSettingsShellOptions()` | — |
| Property | `int FooterSeparation { get; init; }` | — |
| Property | `int ShellSeparation { get; init; }` | — |
| Property | `SettingsRowFactoryOptions? RowFactoryOptions { get; init; }` | — |
| Property | `string ApplyButtonText { get; init; }` | — |
| Property | `string ResetSectionButtonText { get; init; }` | — |
| Property | `string RevertButtonText { get; init; }` | — |

### `IGameSettingsSection` {#type-gframework-godot-ui-settings-igamesettingssection}

`public interface IGameSettingsSection`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsDirty { get; }` | — |
| Property | `int Order { get; }` | — |
| Property | `string SectionId { get; }` | — |
| Property | `string Title { get; }` | — |
| Method | `Control BuildContent(SettingsRowFactory rows)` | — |
| Method | `Task ApplyAsync(CancellationToken cancellationToken)` | — |
| Method | `Task ResetToDefaultsAsync(CancellationToken cancellationToken)` | — |
| Method | `Task RevertAsync(CancellationToken cancellationToken)` | — |
| Method | `void RefreshFromSource()` | — |
| Event | `event EventHandler? DirtyStateChanged` | — |

### `RebindAttemptOutcome` {#type-gframework-godot-ui-settings-rebindattemptoutcome}

`public sealed class RebindAttemptOutcome`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RebindAttemptOutcome(bool Handled, bool Applied, RebindConflictInfo? Conflict, bool Rejected)` | — |
| Property | `bool Applied { get; init; }` | — |
| Property | `bool Handled { get; init; }` | — |
| Property | `bool Rejected { get; init; }` | — |
| Property | `RebindConflictInfo? Conflict { get; init; }` | — |

### `RebindCommittedEventArgs` {#type-gframework-godot-ui-settings-rebindcommittedeventargs}

`public sealed class RebindCommittedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RebindCommittedEventArgs(InputRebindResult result)` | — |
| Property | `InputRebindResult Result { get; }` | — |

### `RebindConflictEventArgs` {#type-gframework-godot-ui-settings-rebindconflicteventargs}

`public sealed class RebindConflictEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RebindConflictEventArgs(RebindConflictInfo conflict)` | — |
| Property | `RebindConflictInfo Conflict { get; }` | — |

### `RebindConflictInfo` {#type-gframework-godot-ui-settings-rebindconflictinfo}

`public sealed class RebindConflictInfo`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RebindConflictInfo(string TargetAction, string ConflictingAction, InputBindingDescriptor ProposedBinding)` | — |
| Property | `InputBindingDescriptor ProposedBinding { get; init; }` | — |
| Property | `string ConflictingAction { get; init; }` | — |
| Property | `string TargetAction { get; init; }` | — |

### `RebindRowController` {#type-gframework-godot-ui-settings-rebindrowcontroller}

`public sealed class RebindRowController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RebindRowController(string actionName, IInputBindingStore store, bool promptOnConflict)` | — |
| Constructor | `RebindRowController(string actionName, InputBindingDraft draft, bool promptOnConflict)` | — |
| Property | `bool IsListening { get; }` | — |
| Property | `bool WasLastAttemptRejected { get; }` | — |
| Property | `RebindConflictInfo? PendingConflict { get; }` | — |
| Property | `RebindRowStatus Status { get; }` | — |
| Property | `string ActionName { get; }` | — |
| Method | `InputBindingDescriptor? GetCurrentPrimaryBinding()` | — |
| Method | `InputRebindResult? ConfirmConflictSwap()` | — |
| Method | `RebindAttemptOutcome HandleCapturedBinding(InputBindingDescriptor candidate)` | — |
| Method | `void BeginListening()` | — |
| Method | `void Cancel()` | — |
| Method | `void ResetToDefault()` | — |
| Event | `event EventHandler<RebindCommittedEventArgs>? RebindCommitted` | — |
| Event | `event EventHandler<RebindConflictEventArgs>? ConflictDetected` | — |
| Event | `event EventHandler? StateChanged` | — |

### `RebindRowStatus` {#type-gframework-godot-ui-settings-rebindrowstatus}

`public enum RebindRowStatus`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AwaitingConflictConfirmation` | — |
| Field | `Idle` | — |
| Field | `Listening` | — |

### `SettingsBusyStateChangedEventArgs` {#type-gframework-godot-ui-settings-settingsbusystatechangedeventargs}

`public sealed class SettingsBusyStateChangedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsBusyStateChangedEventArgs(bool isBusy)` | — |
| Property | `bool IsBusy { get; }` | — |

### `SettingsDirtyStateChangedEventArgs` {#type-gframework-godot-ui-settings-settingsdirtystatechangedeventargs}

`public sealed class SettingsDirtyStateChangedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsDirtyStateChangedEventArgs(bool hasUnsavedChanges)` | — |
| Property | `bool HasUnsavedChanges { get; }` | — |

### `SettingsRowFactory` {#type-gframework-godot-ui-settings-settingsrowfactory}

`public sealed class SettingsRowFactory`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsRowFactory(SettingsRowFactoryOptions? options)` | — |
| Property | `SettingsRowFactoryOptions Options { get; }` | — |
| Method | `double ClampSliderValue(double value, double min, double max)` | — |
| Method | `HBoxContainer CreateCustomRow(string label, Control editorControl, string? tooltip)` | — |
| Method | `Label CreateSectionHeader(string title)` | — |
| Method | `string FormatDecimal(double value, int decimals)` | — |
| Method | `string FormatPercentage(double ratio)` | — |
| Method | `ValueTuple<HBoxContainer, Button> CreateActionRow(string label, string buttonText, Action onPressed, string? tooltip)` | — |
| Method | `ValueTuple<HBoxContainer, CheckButton> CreateToggleRow(string label, bool initialValue, Action<bool> onChanged, string? tooltip)` | — |
| Method | `ValueTuple<HBoxContainer, HSlider, Label> CreateSliderRow(SettingsSliderRowSpec spec)` | — |
| Method | `ValueTuple<HBoxContainer, OptionButton> CreateOptionRow(string label, IReadOnlyList<string> items, int selectedIndex, Action<int> onSelected, string? tooltip)` | — |

### `SettingsRowFactoryOptions` {#type-gframework-godot-ui-settings-settingsrowfactoryoptions}

`public sealed class SettingsRowFactoryOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsRowFactoryOptions()` | — |
| Property | `float ControlMinWidth { get; init; }` | — |
| Property | `float LabelMinWidth { get; init; }` | — |
| Property | `float RowMinHeight { get; init; }` | — |
| Property | `float SliderValueMinWidth { get; init; }` | — |
| Property | `int RowSeparation { get; init; }` | — |
| Property | `string? RowLabelVariation { get; init; }` | — |
| Property | `string? SectionHeaderVariation { get; init; }` | — |

### `SettingsSectionOrders` {#type-gframework-godot-ui-settings-settingssectionorders}

`public static class SettingsSectionOrders`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `const int Accessibility` | — |
| Field | `const int Advanced` | — |
| Field | `const int Audio` | — |
| Field | `const int Controls` | — |
| Field | `const int CustomBase` | — |
| Field | `const int Gameplay` | — |
| Field | `const int General` | — |
| Field | `const int Graphics` | — |
| Field | `const int Input` | — |
| Field | `const int Localization` | — |
| Field | `const int Network` | — |
| Field | `const int Video` | — |

### `SettingsShellController` {#type-gframework-godot-ui-settings-settingsshellcontroller}

`public sealed class SettingsShellController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsShellController()` | — |
| Property | `bool HasUnsavedChanges { get; }` | — |
| Property | `bool IsBusy { get; }` | — |
| Property | `IGameSettingsSection? ActiveSection { get; }` | — |
| Property | `int ActiveIndex { get; }` | — |
| Property | `IReadOnlyList<IGameSettingsSection> Sections { get; }` | — |
| Method | `bool SelectSection(int index)` | — |
| Method | `bool SelectSectionById(string sectionId)` | — |
| Method | `bool UnregisterSection(string sectionId)` | — |
| Method | `Task ResetAllSectionsAsync(CancellationToken cancellationToken)` | — |
| Method | `Task RevertAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<bool> ResetActiveSectionAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<bool> TryApplyAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<bool> TryResetActiveSectionAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<bool> TryRevertAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<int> ApplyAllAsync(CancellationToken cancellationToken)` | — |
| Method | `void RefreshAll()` | — |
| Method | `void RegisterSection(IGameSettingsSection section)` | — |
| Event | `event EventHandler<ActiveSettingsSectionChangedEventArgs>? ActiveSectionChanged` | — |
| Event | `event EventHandler<SettingsBusyStateChangedEventArgs>? BusyStateChanged` | — |
| Event | `event EventHandler<SettingsDirtyStateChangedEventArgs>? DirtyStateChanged` | — |
| Event | `event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed` | — |
| Event | `event EventHandler? ChangesApplied` | — |
| Event | `event EventHandler? ChangesReverted` | — |
| Event | `event EventHandler? SectionsChanged` | — |

### `SettingsShellOperationFailedEventArgs` {#type-gframework-godot-ui-settings-settingsshelloperationfailedeventargs}

`public sealed class SettingsShellOperationFailedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsShellOperationFailedEventArgs(string operationName, Exception exception)` | — |
| Property | `Exception Exception { get; }` | — |
| Property | `string OperationName { get; }` | — |

### `SettingsSliderRowSpec` {#type-gframework-godot-ui-settings-settingssliderrowspec}

`public sealed class SettingsSliderRowSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsSliderRowSpec(string Label, double Min, double Max, double Step, double InitialValue, Action<double> OnChanged, Func<double, string>? ValueFormatter, string? Tooltip)` | — |
| Property | `Action<double> OnChanged { get; init; }` | — |
| Property | `double InitialValue { get; init; }` | — |
| Property | `double Max { get; init; }` | — |
| Property | `double Min { get; init; }` | — |
| Property | `double Step { get; init; }` | — |
| Property | `Func<double, string>? ValueFormatter { get; init; }` | — |
| Property | `string Label { get; init; }` | — |
| Property | `string? Tooltip { get; init; }` | — |

## `GFramework.Godot.Versioning` {#ns-gframework-godot-versioning}

### `GameVersionFormatter` {#type-gframework-godot-versioning-gameversionformatter}

`public static class GameVersionFormatter`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string FormatDisplay(string? version, string? gitCommitShort, string? prefix)` | — |
| Method | `string FormatFull(string? version, string? gitCommitShort, string? informationalVersion)` | — |
| Method | `string FormatShort(string? version, string? prefix)` | — |
| Method | `string NormalizeCommitShort(string? commit, int maxLength)` | — |
| Method | `string StripBuildMetadata(string? version)` | — |
