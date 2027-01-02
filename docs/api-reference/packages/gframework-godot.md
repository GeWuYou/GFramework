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
| Namespaces | 25 |
| Documented Types | 474 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-godot) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Godot.Audio`](#ns-gframework-godot-audio) | 51 |
| [`GFramework.Godot.Camera`](#ns-gframework-godot-camera) | 8 |
| [`GFramework.Godot.Content`](#ns-gframework-godot-content) | 4 |
| [`GFramework.Godot.Coroutine`](#ns-gframework-godot-coroutine) | 9 |
| [`GFramework.Godot.Data`](#ns-gframework-godot-data) | 10 |
| [`GFramework.Godot.Diagnostics`](#ns-gframework-godot-diagnostics) | 23 |
| [`GFramework.Godot.Extensions`](#ns-gframework-godot-extensions) | 3 |
| [`GFramework.Godot.Extensions.Signal`](#ns-gframework-godot-extensions-signal) | 2 |
| [`GFramework.Godot.Host`](#ns-gframework-godot-host) | 13 |
| [`GFramework.Godot.Input`](#ns-gframework-godot-input) | 15 |
| [`GFramework.Godot.Localization`](#ns-gframework-godot-localization) | 5 |
| [`GFramework.Godot.Logging`](#ns-gframework-godot-logging) | 5 |
| [`GFramework.Godot.Pause`](#ns-gframework-godot-pause) | 1 |
| [`GFramework.Godot.Pool`](#ns-gframework-godot-pool) | 2 |
| [`GFramework.Godot.Rendering`](#ns-gframework-godot-rendering) | 15 |
| [`GFramework.Godot.Scene`](#ns-gframework-godot-scene) | 41 |
| [`GFramework.Godot.Setting`](#ns-gframework-godot-setting) | 8 |
| [`GFramework.Godot.Setting.Data`](#ns-gframework-godot-setting-data) | 3 |
| [`GFramework.Godot.Storage`](#ns-gframework-godot-storage) | 3 |
| [`GFramework.Godot.Text`](#ns-gframework-godot-text) | 21 |
| [`GFramework.Godot.Text.Effects`](#ns-gframework-godot-text-effects) | 45 |
| [`GFramework.Godot.Typography`](#ns-gframework-godot-typography) | 10 |
| [`GFramework.Godot.UI`](#ns-gframework-godot-ui) | 134 |
| [`GFramework.Godot.UI.Settings`](#ns-gframework-godot-ui-settings) | 42 |
| [`GFramework.Godot.Versioning`](#ns-gframework-godot-versioning) | 1 |

## `GFramework.Godot.Audio` {#ns-gframework-godot-audio}

### `AudioAmbientChannelManager` {#type-gframework-godot-audio-audioambientchannelmanager}

`public sealed class AudioAmbientChannelManager`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioAmbientChannelManager(Func<string, IAudioAmbientVoiceSink> sinkFactory, float silentDb, float fadeOutRate, float fadeInRate)` | — |
| Property | `int ChannelCount { get; }` | — |
| Property | `IReadOnlyList<string> ChannelNames { get; }` | — |
| Method | `bool StopChannel(string channel, bool immediate)` | — |
| Method | `bool TryGetFader(string channel, out AudioAmbientFader? fader)` | — |
| Method | `string? GetRequestedTrack(string channel)` | — |
| Method | `void ResetAll()` | — |
| Method | `void SetChannelTrack(string channel, string? trackId, float targetGainDb)` | — |
| Method | `void StopAll(bool immediate)` | — |
| Method | `void Update(float deltaSeconds)` | — |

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
| Property | `int ActiveDuckSourceCount { get; }` | — |
| Method | `bool ClearDuckSource(string key)` | — |
| Method | `bool HasDuckSource(string key)` | — |
| Method | `bool TryGetDuckSourceGainDb(string key, out float gainDb)` | — |
| Method | `bool Update(float deltaSeconds)` | — |
| Method | `void ClearAllDuckSources()` | — |
| Method | `void SetDucked(bool ducked, float duckGainDb)` | — |
| Method | `void SetDuckSource(string key, float duckDb)` | — |
| Method | `void SetTargetGainDb(float gainDb)` | — |
| Method | `void SnapToTarget()` | — |
| Method | `void TriggerTimedDuck(string key, float duckDb, float holdSeconds)` | — |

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
| Property | `IEnumerable<AudioTrackDefinition> AmbientDefinitions { get; }` | — |
| Property | `IEnumerable<AudioTrackDefinition> BgmDefinitions { get; }` | — |
| Property | `int AmbientCount { get; }` | — |
| Property | `int BgmCount { get; }` | — |
| Property | `int Count { get; }` | — |
| Property | `int SampleRate { get; }` | — |
| Property | `IReadOnlyDictionary<string, string> PrefixVoiceGroupRules { get; }` | — |
| Method | `AudioCueCatalog LoadFromJson(string json, uint seed)` | — |
| Method | `AudioManifestMergeResult MergeManifestJson(string json)` | — |
| Method | `bool RemovePrefixVoiceGroupRule(string prefix)` | — |
| Method | `bool TryGetAmbientDefinition(string trackId, out AudioTrackDefinition? definition)` | — |
| Method | `bool TryGetBgmDefinition(string trackId, out AudioTrackDefinition? definition)` | — |
| Method | `bool TryGetDefinition(string cueId, out AudioCueDefinition? definition)` | — |
| Method | `bool TryResolvePrefixVoiceGroup(string cueId, out string? voiceGroup)` | — |
| Method | `int SelectNextVariantIndex(string cueId, int variantCount)` | — |
| Method | `IReadOnlyList<AudioCueDefinition> MergeJson(string json)` | — |
| Method | `string ResolveVoiceGroup(string cueId, string fallbackVoiceGroup)` | — |
| Method | `void ClearPrefixVoiceGroupRules()` | — |
| Method | `void Register(AudioCueDefinition definition)` | — |
| Method | `void RegisterAmbientDefinition(AudioTrackDefinition definition)` | — |
| Method | `void RegisterBgmDefinition(AudioTrackDefinition definition)` | — |
| Method | `void RegisterPrefixVoiceGroupRule(string prefix, string voiceGroup)` | — |
| Method | `void ResetSelectionState()` | — |

### `AudioCueDefinition` {#type-gframework-godot-audio-audiocuedefinition}

`public sealed class AudioCueDefinition`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioCueDefinition()` | — |
| Property | `bool Loop { get; init; }` | — |
| Property | `float GainDb { get; init; }` | — |
| Property | `float PitchJitter { get; init; }` | — |
| Property | `float PitchScaleBias { get; init; }` | — |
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

### `AudioCueFrameDeduplicator` {#type-gframework-godot-audio-audiocueframededuplicator}

`public sealed class AudioCueFrameDeduplicator`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioCueFrameDeduplicator()` | — |
| Property | `bool IsFrameActive { get; }` | — |
| Property | `int PendingCount { get; }` | — |
| Property | `long DeduplicatedCount { get; }` | — |
| Method | `bool CanAdmitInWindow(string cueId, int priority, ulong nowMsec, ulong windowMsec)` | — |
| Method | `bool EnqueueSpatial(AudioCuePlayRequest request, Vector2 worldPosition, Vector2 listenerPosition, AudioSpatialResult spatialResult, float gainDbOffset, AudioCueOptions? cueOptions, AudioSpatialOptions? spatialOptions)` | — |
| Method | `bool EnqueueStandard(AudioCuePlayRequest request)` | — |
| Method | `bool TryAdmitInWindow(string cueId, int priority, ulong nowMsec, ulong windowMsec)` | — |
| Method | `int EndFrame(Action<AudioCuePlayRequest> dispatchStandard, Action<AudioCueFrameDeduplicator.PendingFrameCue>? dispatchSpatial)` | — |
| Method | `void BeginFrame()` | — |
| Method | `void CommitWindowAdmission(string cueId, int priority, ulong nowMsec)` | — |
| Method | `void Reset()` | — |

### `AudioCueFrameDeduplicator.PendingFrameCue` {#type-gframework-godot-audio-audiocueframededuplicator-pendingframecue}

`public readonly struct AudioCueFrameDeduplicator.PendingFrameCue`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PendingFrameCue(AudioCuePlayRequest Request, bool IsSpatial, Vector2 WorldPosition, Vector2 ListenerPosition, AudioSpatialResult SpatialResult, float GainDbOffset, AudioCueOptions? CueOptions, AudioSpatialOptions? SpatialOptions, long ArrivalOrder)` | — |
| Property | `AudioCueOptions? CueOptions { get; init; }` | — |
| Property | `AudioCuePlayRequest Request { get; init; }` | — |
| Property | `AudioSpatialOptions? SpatialOptions { get; init; }` | — |
| Property | `AudioSpatialResult SpatialResult { get; init; }` | — |
| Property | `bool IsSpatial { get; init; }` | — |
| Property | `float GainDbOffset { get; init; }` | — |
| Property | `long ArrivalOrder { get; init; }` | — |
| Property | `Vector2 ListenerPosition { get; init; }` | — |
| Property | `Vector2 WorldPosition { get; init; }` | — |

### `AudioCuePlayRequest` {#type-gframework-godot-audio-audiocueplayrequest}

`public readonly struct AudioCuePlayRequest`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioCuePlayRequest(string CueId, string VoiceGroup, int Priority, ulong MinIntervalMsec, float GainDb, float PitchJitter, string? BusOverride)` | — |
| Property | `float GainDb { get; init; }` | — |
| Property | `float Pan { get; init; }` | — |
| Property | `float PitchJitter { get; init; }` | — |
| Property | `float PitchScaleBias { get; init; }` | — |
| Property | `float VolumeJitterDb { get; init; }` | — |
| Property | `int MaxConcurrentSameCue { get; init; }` | — |
| Property | `int Priority { get; init; }` | — |
| Property | `string CueId { get; init; }` | — |
| Property | `string VoiceGroup { get; init; }` | — |
| Property | `string? BusOverride { get; init; }` | — |
| Property | `string? Tag { get; init; }` | — |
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
| Method | `float ComputeMidpointSeekSeconds(float targetLengthSeconds)` | — |
| Method | `float ComputePhaseAlignedSeekSeconds(float sourcePositionSeconds, float targetLengthSeconds, float crossfadeDurationSeconds, bool offsetByHalfCrossfade)` | — |
| Method | `float NormalizeSeekSeconds(float seekSeconds, float targetLengthSeconds)` | — |
| Method | `void RequestTrack(string? trackId, BgmSeekMode seekMode, float targetGainDb, float? fadeSeconds, float? seekSeconds)` | — |
| Method | `void RequestTrack(string? trackId, float targetGainDb, float? fadeSeconds)` | — |
| Method | `void RequestTrack(string? trackId, float targetGainDb, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds)` | — |
| Method | `void RequestTrack(string? trackId, float targetGainDb, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds, float? seekSeconds, BgmSeekMode seekMode)` | — |
| Method | `void Reset()` | — |
| Method | `void Update(float deltaSeconds)` | — |

### `AudioManifestMergeResult` {#type-gframework-godot-audio-audiomanifestmergeresult}

`public sealed class AudioManifestMergeResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioManifestMergeResult(IReadOnlyList<AudioCueDefinition> Cues, IReadOnlyList<AudioTrackDefinition> BgmTracks, IReadOnlyList<AudioTrackDefinition> AmbientTracks)` | — |
| Property | `IReadOnlyList<AudioCueDefinition> Cues { get; init; }` | — |
| Property | `IReadOnlyList<AudioTrackDefinition> AmbientTracks { get; init; }` | — |
| Property | `IReadOnlyList<AudioTrackDefinition> BgmTracks { get; init; }` | — |

### `AudioMuteChangedEventArgs` {#type-gframework-godot-audio-audiomutechangedeventargs}

`public sealed class AudioMuteChangedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioMuteChangedEventArgs(bool isMuted)` | — |
| Property | `bool IsMuted { get; }` | — |

### `AudioPlaybackHistoryBuffer` {#type-gframework-godot-audio-audioplaybackhistorybuffer}

`public sealed class AudioPlaybackHistoryBuffer`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioPlaybackHistoryBuffer(int capacity)` | — |
| Property | `bool IsEnabled { get; }` | — |
| Property | `int Capacity { get; }` | — |
| Property | `int Count { get; }` | — |
| Property | `long LatestSequence { get; }` | — |
| Method | `AudioPlaybackRecord[] GetSince(long sinceSequence)` | — |
| Method | `AudioPlaybackRecord[] Snapshot()` | — |
| Method | `long Record(ulong timestampMsec, string cueId, string voiceGroup, int channelIndex, float effectiveGainDb, float pitchScale, float pan, bool isSpatial2D, bool playbackSuppressed, bool admitted, string? outcomeReason)` | — |
| Method | `long Record(ulong timestampMsec, string cueId, string voiceGroup, int channelIndex, float effectiveGainDb, float pitchScale, float pan, bool isSpatial2D, bool playbackSuppressed, bool admitted, string? outcomeReason, string? bus, int priority, string? tag)` | — |
| Method | `void Clear(bool resetSequence)` | — |
| Method | `void Resize(int capacity)` | — |

### `AudioPlaybackRecord` {#type-gframework-godot-audio-audioplaybackrecord}

`public readonly struct AudioPlaybackRecord`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioPlaybackRecord(long Sequence, ulong TimestampMsec, string CueId, string VoiceGroup, int ChannelIndex, float EffectiveGainDb, float PitchScale, float Pan, bool IsSpatial2D, bool PlaybackSuppressed, bool Admitted, string? OutcomeReason)` | — |
| Property | `bool Admitted { get; init; }` | — |
| Property | `bool IsSpatial2D { get; init; }` | — |
| Property | `bool PlaybackSuppressed { get; init; }` | — |
| Property | `float EffectiveGainDb { get; init; }` | — |
| Property | `float Pan { get; init; }` | — |
| Property | `float PitchScale { get; init; }` | — |
| Property | `int ChannelIndex { get; init; }` | — |
| Property | `int Priority { get; init; }` | — |
| Property | `long Sequence { get; init; }` | — |
| Property | `string CueId { get; init; }` | — |
| Property | `string VoiceGroup { get; init; }` | — |
| Property | `string? Bus { get; init; }` | — |
| Property | `string? OutcomeReason { get; init; }` | — |
| Property | `string? Tag { get; init; }` | — |
| Property | `ulong TimestampMsec { get; init; }` | — |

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
| Method | `AudioSpatialResult Compute(float sourceX, float sourceY, float listenerX, float listenerY, float cameraZoom, AudioSpatialOptions? options)` | — |
| Method | `float SanitizeCameraZoom(float cameraZoom)` | — |
| Field | `const float MaxCameraZoom` | — |
| Field | `const float MinCameraZoom` | — |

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

### `AudioTrackDefinition` {#type-gframework-godot-audio-audiotrackdefinition}

`public sealed class AudioTrackDefinition`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioTrackDefinition()` | — |
| Property | `bool Loop { get; init; }` | — |
| Property | `float GainDb { get; init; }` | — |
| Property | `IReadOnlyList<string> Paths { get; init; }` | — |
| Property | `string TrackId { get; init; }` | — |
| Property | `string? BusOverride { get; init; }` | — |

### `AudioTrackGainMode` {#type-gframework-godot-audio-audiotrackgainmode}

`public enum AudioTrackGainMode`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AbsoluteOverride` | — |
| Field | `RelativeToDefinition` | — |

### `AudioVoiceDispatchedEventArgs` {#type-gframework-godot-audio-audiovoicedispatchedeventargs}

`public sealed class AudioVoiceDispatchedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioVoiceDispatchedEventArgs(AudioCuePlayRequest request, int channelIndex, AudioStreamPlayer standardPlayer, string resolvedBusName, float effectiveGainDb, float pitchScale)` | — |
| Constructor | `AudioVoiceDispatchedEventArgs(AudioCuePlayRequest request, int channelIndex, AudioStreamPlayer2D spatialPlayer, string resolvedBusName, float effectiveGainDb, float pitchScale, Vector2 worldPosition)` | — |
| Property | `AudioCuePlayRequest Request { get; }` | — |
| Property | `AudioStreamPlayer2D? SpatialPlayer { get; }` | — |
| Property | `AudioStreamPlayer? StandardPlayer { get; }` | — |
| Property | `bool IsSpatial2D { get; }` | — |
| Property | `float EffectiveGainDb { get; }` | — |
| Property | `float PitchScale { get; }` | — |
| Property | `int ChannelIndex { get; }` | — |
| Property | `Node? PlayerNode { get; }` | — |
| Property | `string ResolvedBusName { get; }` | — |
| Property | `Vector2? WorldPosition { get; }` | — |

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

### `BgmSeekMode` {#type-gframework-godot-audio-bgmseekmode}

`public enum BgmSeekMode`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `FromStart` | — |
| Field | `MatchActivePhase` | — |
| Field | `TrackMidpoint` | — |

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
| Property | `bool IsDisposed { get; }` | — |
| Property | `string BusName { get; }` | — |
| Method | `bool ClearDuckSource(string key, bool immediate)` | — |
| Method | `bool TryRemoveDuckSource(string key, bool immediate)` | — |
| Method | `int FindEffectIndex<TEffect>(string? effectName)` | — |
| Method | `void ClearAllDuckSources(bool immediate)` | — |
| Method | `void Dispose()` | — |
| Method | `void ResetEq6(bool immediate)` | — |
| Method | `void SetDucked(bool ducked, float duckGainDb, bool immediate)` | — |
| Method | `void SetDucking(float targetGainDb, bool immediate)` | — |
| Method | `void SetDuckSource(string key, float duckDb, bool immediate)` | — |
| Method | `void SetEq6GainsDb(ReadOnlySpan<float> gainsDb, bool immediate)` | — |
| Method | `void SetEqBandGainDb(int bandIndex, float gainDb, bool immediate)` | — |
| Method | `void SetMuffled(bool muffled, bool immediate)` | — |
| Method | `void TriggerTimedDuck(string key, float duckDb, float holdSeconds, bool immediate)` | — |
| Method | `void Update(float deltaSeconds)` | — |

### `GodotAudioService` {#type-gframework-godot-audio-godotaudioservice}

`public class GodotAudioService`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAudioService()` | — |
| Constructor | `GodotAudioService(GodotAudioServiceOptions options)` | — |
| Property | `AudioCueCatalog Catalog { get; }` | — |
| Property | `AudioCueFrameDeduplicator FrameDeduplicator { get; }` | — |
| Property | `AudioPlaybackHistoryBuffer PlaybackHistory { get; }` | — |
| Property | `AudioPlaybackTelemetry Telemetry { get; }` | — |
| Property | `AudioStreamPlayer? AmbientPlayer { get; }` | — |
| Property | `bool IsDummyAudioDriver { get; }` | — |
| Property | `bool IsMuted { get; }` | — |
| Property | `bool IsPlaybackSuppressed { get; set; }` | — |
| Property | `bool IsPlaybackSuspended { get; }` | — |
| Property | `int AdmittedCueCount { get; }` | — |
| Property | `IReadOnlyList<AudioStreamPlayer> BgmPlayers { get; }` | — |
| Property | `IReadOnlyList<string> NamedAmbientChannels { get; }` | — |
| Property | `string? RequestedAmbient { get; }` | — |
| Property | `string? RequestedBgm { get; }` | — |
| Method | `AudioPlaybackRecord[] GetRecentPlaybackRecords()` | — |
| Method | `bool HasAmbient(string trackId)` | — |
| Method | `bool HasBgm(string trackId)` | — |
| Method | `bool HasSfx(string cueId)` | — |
| Method | `bool IsDummyDriverName(string? driverName)` | — |
| Method | `bool PlayCue(string cueId, AudioCueOptions? options)` | — |
| Method | `bool PlayCue(string cueId, AudioCueOptions? options, float pitchScaleBias)` | — |
| Method | `bool PlayCue(string cueId, float gainDbOffset, ulong? minIntervalOverride, string? busOverride)` | — |
| Method | `bool PlayCueAt(string cueId, Vector2 worldPosition, Vector2 listenerPosition, AudioSpatialOptions? spatialOptions, AudioCueOptions? cueOptions)` | — |
| Method | `bool PlayCueAt(string cueId, Vector2 worldPosition, Vector2 listenerPosition, AudioSpatialOptions? spatialOptions, float gainDbOffset)` | — |
| Method | `bool PlayCueAt(string cueId, Vector2 worldPosition, Vector2 listenerPosition, float cameraZoom, AudioSpatialOptions? spatialOptions, AudioCueOptions? cueOptions)` | — |
| Method | `bool PlaySfx(AudioCuePlayRequest request)` | — |
| Method | `bool PlaySfx(string cueId, string voiceGroup, ulong minIntervalMsec, float gainDb, float pitchJitter, int priority, string? busOverride)` | — |
| Method | `bool RegisterAmbientDefinition(AudioTrackDefinition definition, Func<string, AudioStream?>? streamLoader)` | — |
| Method | `bool RegisterBgmDefinition(AudioTrackDefinition definition, Func<string, AudioStream?>? streamLoader)` | — |
| Method | `bool RegisterCueDefinition(AudioCueDefinition definition, Func<string, AudioStream?>? streamLoader, int fallbackSampleRate)` | — |
| Method | `bool RegisterSfxWithFallback(string cueId, string? path, Func<AudioStream> fallback)` | — |
| Method | `bool RegisterSfxWithFallback(string cueId, string? path, Func<AudioStream> fallback, out AudioStream selected)` | — |
| Method | `bool TryLoadAmbient(string trackId, bool enableLoop, params string[] candidatePaths)` | — |
| Method | `bool TryLoadBgm(string trackId, bool enableLoop, params string[] candidatePaths)` | — |
| Method | `bool TryPlayPreview(string cueId, string? busOverride, float gainDb, ulong minIntervalMsec, string? voiceGroup, bool allowWhenDummyDriver)` | — |
| Method | `bool UnregisterBusEffectsController(GodotAudioBusEffectsController? controller)` | — |
| Method | `int EndFrame()` | — |
| Method | `int FadeOutVoiceGroup(string voiceGroup, float fadeSeconds)` | — |
| Method | `int LoadAudioManifest(string json, Func<string, AudioStream?>? streamLoader)` | — |
| Method | `int LoadAudioManifestFromPath(string manifestPath, Func<string, AudioStream?>? streamLoader)` | — |
| Method | `string ResolveBus(string preferredBus)` | — |
| Method | `string? GetRequestedAmbient(string channel)` | — |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void BeginFrame()` | — |
| Method | `void ConfigureOptions(GodotAudioServiceOptions options)` | — |
| Method | `void EnsureActiveStreamsAlive()` | — |
| Method | `void OnAudioProcess(double delta)` | — |
| Method | `void OnAudioReady()` | — |
| Method | `void OnSpatial2DVoiceDispatched(AudioStreamPlayer2D player, AudioCuePlayRequest request, Vector2 worldPosition)` | — |
| Method | `void OnVoiceDispatched(AudioStreamPlayer player, AudioCuePlayRequest request)` | — |
| Method | `void OnVoiceDispatched(AudioVoiceDispatchedEventArgs args)` | — |
| Method | `void RegisterAmbient(string trackId, AudioStream stream)` | — |
| Method | `void RegisterBgm(string trackId, AudioStream stream)` | — |
| Method | `void RegisterBusEffectsController(GodotAudioBusEffectsController controller)` | — |
| Method | `void RegisterSfx(string cueId, AudioStream stream)` | — |
| Method | `void RegisterSfxVariants(string cueId, IReadOnlyList<AudioStream> streams)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SetAmbient(string channel, string? trackId, float targetGainDb, AudioTrackGainMode gainMode)` | — |
| Method | `void SetAmbient(string? trackId, float targetGainDb)` | — |
| Method | `void SetAmbient(string? trackId, float targetGainDb, AudioTrackGainMode gainMode)` | — |
| Method | `void SetBgm(string? trackId, BgmSeekMode seekMode, float targetGainDb, float? fadeSeconds, float? seekSeconds, AudioTrackGainMode gainMode)` | — |
| Method | `void SetBgm(string? trackId, float targetGainDb, AudioTrackGainMode gainMode, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds)` | — |
| Method | `void SetBgm(string? trackId, float targetGainDb, AudioTrackGainMode gainMode, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds, float? seekSeconds, BgmSeekMode seekMode)` | — |
| Method | `void SetBgm(string? trackId, float targetGainDb, float? fadeSeconds)` | — |
| Method | `void SetBgm(string? trackId, float targetGainDb, float? fadeSeconds, BgmTransitionMode mode, float gapSeconds, float? fadeOutSeconds)` | — |
| Method | `void SetMuted(bool muted)` | — |
| Method | `void SetPlaybackSuspended(bool suspended)` | — |
| Method | `void Shutdown()` | — |
| Method | `void StopAllAmbientChannels(bool immediate)` | — |
| Method | `void StopAmbient(bool immediate)` | — |
| Method | `void StopAmbient(string channel, bool immediate)` | — |
| Method | `void ToggleMute()` | — |
| Event | `event EventHandler<AudioCueAdmittedEventArgs>? CueAdmitted` | — |
| Event | `event EventHandler<AudioMuteChangedEventArgs>? MuteChanged` | — |
| Event | `event EventHandler<AudioVoiceDispatchedEventArgs>? VoiceDispatched` | — |
| Field | `const string DummyDriverName` | — |
| Field | `const ulong DefaultPreviewMinIntervalMsec` | — |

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
| Field | `static readonly StringName ApplyFadeChannelVolume` | Cached name for the 'ApplyFadeChannelVolume' method. |
| Field | `static readonly StringName ApplyInitialSuspensionState` | Cached name for the 'ApplyInitialSuspensionState' method. |
| Field | `static readonly StringName BeginFrame` | Cached name for the 'BeginFrame' method. |
| Field | `static readonly StringName BuildPreviewThrottleKey` | Cached name for the 'BuildPreviewThrottleKey' method. |
| Field | `static readonly StringName CancelVoiceFadeForChannel` | Cached name for the 'CancelVoiceFadeForChannel' method. |
| Field | `static readonly StringName ComputePanOffsetX` | Cached name for the 'ComputePanOffsetX' method. |
| Field | `static readonly StringName ComputeUnscaledDeltaSeconds` | Cached name for the 'ComputeUnscaledDeltaSeconds' method. |
| Field | `static readonly StringName CountActiveSfxVoices` | Cached name for the 'CountActiveSfxVoices' method. |
| Field | `static readonly StringName EnableLoopIfSupported` | Cached name for the 'EnableLoopIfSupported' method. |
| Field | `static readonly StringName EndFrame` | Cached name for the 'EndFrame' method. |
| Field | `static readonly StringName EnsureActiveStreamsAlive` | Cached name for the 'EnsureActiveStreamsAlive' method. |
| Field | `static readonly StringName EnsureSpatial2DPlayerForChannel` | Cached name for the 'EnsureSpatial2DPlayerForChannel' method. |
| Field | `static readonly StringName EnsureSpatial2DPoolSlots` | Cached name for the 'EnsureSpatial2DPoolSlots' method. |
| Field | `static readonly StringName FadeOutSpatial2DVoiceGroup` | Cached name for the 'FadeOutSpatial2DVoiceGroup' method. |
| Field | `static readonly StringName FadeOutStandardVoiceGroup` | Cached name for the 'FadeOutStandardVoiceGroup' method. |
| Field | `static readonly StringName FadeOutVoiceGroup` | Cached name for the 'FadeOutVoiceGroup' method. |
| Field | `static readonly StringName GetOrCreateBusStringName` | Cached name for the 'GetOrCreateBusStringName' method. |
| Field | `static readonly StringName GetRequestedAmbient` | Cached name for the 'GetRequestedAmbient' method. |
| Field | `static readonly StringName HasAmbient` | Cached name for the 'HasAmbient' method. |
| Field | `static readonly StringName HasBgm` | Cached name for the 'HasBgm' method. |
| Field | `static readonly StringName HasSfx` | Cached name for the 'HasSfx' method. |
| Field | `static readonly StringName InitializeAmbientChannel` | Cached name for the 'InitializeAmbientChannel' method. |
| Field | `static readonly StringName InitializeMasterMuteState` | Cached name for the 'InitializeMasterMuteState' method. |
| Field | `static readonly StringName InitializePools` | Cached name for the 'InitializePools' method. |
| Field | `static readonly StringName InitializeSpatial2DPool` | Cached name for the 'InitializeSpatial2DPool' method. |
| Field | `static readonly StringName IsDummyDriverName` | Cached name for the 'IsDummyDriverName' method. |
| Field | `static readonly StringName IsFadeChannelPlaying` | Cached name for the 'IsFadeChannelPlaying' method. |
| Field | `static readonly StringName IsSpatialChannelInGroup` | Cached name for the 'IsSpatialChannelInGroup' method. |
| Field | `static readonly StringName IsStreamLooping` | Cached name for the 'IsStreamLooping' method. |
| Field | `static readonly StringName IsUnifiedChannelPlaying` | Cached name for the 'IsUnifiedChannelPlaying' method. |
| Field | `static readonly StringName OnAudioProcess` | Cached name for the 'OnAudioProcess' method. |
| Field | `static readonly StringName OnAudioReady` | Cached name for the 'OnAudioReady' method. |
| Field | `static readonly StringName PlaySfx` | Cached name for the 'PlaySfx' method. |
| Field | `static readonly StringName ReadEffectiveMuteState` | Cached name for the 'ReadEffectiveMuteState' method. |
| Field | `static readonly StringName RecordAdmittedPlay` | Cached name for the 'RecordAdmittedPlay' method. |
| Field | `static readonly StringName RecordPlaybackHistory` | Cached name for the 'RecordPlaybackHistory' method. |
| Field | `static readonly StringName RecordRejectedPlay` | Cached name for the 'RecordRejectedPlay' method. |
| Field | `static readonly StringName RegisterAmbient` | Cached name for the 'RegisterAmbient' method. |
| Field | `static readonly StringName RegisterBgm` | Cached name for the 'RegisterBgm' method. |
| Field | `static readonly StringName RegisterSfx` | Cached name for the 'RegisterSfx' method. |
| Field | `static readonly StringName ResolveBus` | Cached name for the 'ResolveBus' method. |
| Field | `static readonly StringName ResolveBusName` | Cached name for the 'ResolveBusName' method. |
| Field | `static readonly StringName ResolveCurrentListenerPosition2D` | Cached name for the 'ResolveCurrentListenerPosition2D' method. |
| Field | `static readonly StringName ResolveCurrentPanSpanPixels` | Cached name for the 'ResolveCurrentPanSpanPixels' method. |
| Field | `static readonly StringName ResumeSuspendedPlayers` | Cached name for the 'ResumeSuspendedPlayers' method. |
| Field | `static readonly StringName ReviveNamedAmbientChannels` | Cached name for the 'ReviveNamedAmbientChannels' method. |
| Field | `static readonly StringName SetAmbient` | Cached name for the 'SetAmbient' method. |
| Field | `static readonly StringName SetMuted` | Cached name for the 'SetMuted' method. |
| Field | `static readonly StringName SetPlaybackSuspended` | Cached name for the 'SetPlaybackSuspended' method. |
| Field | `static readonly StringName ShouldAllocateSpatial2DEagerly` | Cached name for the 'ShouldAllocateSpatial2DEagerly' method. |
| Field | `static readonly StringName ShouldLazyCreateSpatial2DPlayer` | Cached name for the 'ShouldLazyCreateSpatial2DPlayer' method. |
| Field | `static readonly StringName ShouldReviveStream` | Cached name for the 'ShouldReviveStream' method. |
| Field | `static readonly StringName ShouldUseSpatialPanning` | Cached name for the 'ShouldUseSpatialPanning' method. |
| Field | `static readonly StringName Shutdown` | Cached name for the 'Shutdown' method. |
| Field | `static readonly StringName StartAmbientOnPlayer` | Cached name for the 'StartAmbientOnPlayer' method. |
| Field | `static readonly StringName StartMusicVoiceInternal` | Cached name for the 'StartMusicVoiceInternal' method. |
| Field | `static readonly StringName StopAllAmbientChannels` | Cached name for the 'StopAllAmbientChannels' method. |
| Field | `static readonly StringName StopAmbient` | Cached name for the 'StopAmbient' method. |
| Field | `static readonly StringName StopAmbientPlayer` | Cached name for the 'StopAmbientPlayer' method. |
| Field | `static readonly StringName StopAmbientPlayerImmediate` | Cached name for the 'StopAmbientPlayerImmediate' method. |
| Field | `static readonly StringName StopAndClearNamedAmbientPlayers` | Cached name for the 'StopAndClearNamedAmbientPlayers' method. |
| Field | `static readonly StringName StopAndClearPlayers` | Cached name for the 'StopAndClearPlayers' method. |
| Field | `static readonly StringName StopAndClearSpatialPlayers` | Cached name for the 'StopAndClearSpatialPlayers' method. |
| Field | `static readonly StringName StopCompanionSpatialPlayer` | Cached name for the 'StopCompanionSpatialPlayer' method. |
| Field | `static readonly StringName StopCompanionStandardPlayer` | Cached name for the 'StopCompanionStandardPlayer' method. |
| Field | `static readonly StringName StopFadeChannel` | Cached name for the 'StopFadeChannel' method. |
| Field | `static readonly StringName SuspendActivePlayers` | Cached name for the 'SuspendActivePlayers' method. |
| Field | `static readonly StringName SuspendActiveSpatialPlayers` | Cached name for the 'SuspendActiveSpatialPlayers' method. |
| Field | `static readonly StringName SyncMuteStateFromAudioServer` | Cached name for the 'SyncMuteStateFromAudioServer' method. |
| Field | `static readonly StringName ToggleMute` | Cached name for the 'ToggleMute' method. |
| Field | `static readonly StringName TryLoadAmbient` | Cached name for the 'TryLoadAmbient' method. |
| Field | `static readonly StringName TryLoadBgm` | Cached name for the 'TryLoadBgm' method. |
| Field | `static readonly StringName TryPlayPreview` | Cached name for the 'TryPlayPreview' method. |
| Field | `static readonly StringName TryReadAudioDriverName` | Cached name for the 'TryReadAudioDriverName' method. |
| Field | `static readonly StringName UpdateStreamLivenessWatchdog` | Cached name for the 'UpdateStreamLivenessWatchdog' method. |
| Field | `static readonly StringName UpdateVoiceFades` | Cached name for the 'UpdateVoiceFades' method. |

### `GodotAudioService.PropertyName` {#type-gframework-godot-audio-godotaudioservice-propertyname}

`public class GodotAudioService.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _ambientPlayer` | Cached name for the '_ambientPlayer' field. |
| Field | `static readonly StringName _hasExplicitMuteRequest` | Cached name for the '_hasExplicitMuteRequest' field. |
| Field | `static readonly StringName _initialized` | Cached name for the '_initialized' field. |
| Field | `static readonly StringName _isMuted` | Cached name for the '_isMuted' field. |
| Field | `static readonly StringName _lastNotifiedMuted` | Cached name for the '_lastNotifiedMuted' field. |
| Field | `static readonly StringName _lastProcessTimestamp` | Cached name for the '_lastProcessTimestamp' field. |
| Field | `static readonly StringName _livenessWatchdogElapsed` | Cached name for the '_livenessWatchdogElapsed' field. |
| Field | `static readonly StringName _musicPlayers` | Cached name for the '_musicPlayers' field. |
| Field | `static readonly StringName _sfxPool` | Cached name for the '_sfxPool' field. |
| Field | `static readonly StringName _spatial2DChannelGroups` | Cached name for the '_spatial2DChannelGroups' field. |
| Field | `static readonly StringName _spatial2DPool` | Cached name for the '_spatial2DPool' field. |
| Field | `static readonly StringName _warnedDisabledSpatialPan` | Cached name for the '_warnedDisabledSpatialPan' field. |
| Field | `static readonly StringName AdmittedCueCount` | Cached name for the 'AdmittedCueCount' property. |
| Field | `static readonly StringName AmbientPlayer` | Cached name for the 'AmbientPlayer' property. |
| Field | `static readonly StringName IsDummyAudioDriver` | Cached name for the 'IsDummyAudioDriver' property. |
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
| Constructor | `GodotAudioServiceOptions(AudioBusMap busMap)` | — |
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
| Property | `int PlaybackHistoryCapacity { get; set; }` | — |
| Property | `int Spatial2DPoolSize { get; set; }` | — |
| Property | `Spatial2DPoolMode Spatial2DPoolMode { get; set; }` | — |
| Property | `string AmbientBusName { get; set; }` | — |
| Property | `string MasterBusName { get; set; }` | — |
| Property | `string MusicBusName { get; set; }` | — |
| Property | `string Spatial2DBusName { get; set; }` | — |
| Property | `uint PitchRngSeed { get; set; }` | — |
| Property | `ulong PerFrameCueDedupWindowMsec { get; set; }` | — |
| Method | `GodotAudioServiceOptions ApplyBusMap(AudioBusMap busMap)` | — |
| Method | `GodotAudioServiceOptions FromBusMap(AudioBusMap busMap)` | — |
| Method | `void Reset()` | — |
| Field | `const float DefaultAmbientFadeInRate` | — |
| Field | `const float DefaultAmbientFadeOutRate` | — |
| Field | `const float DefaultCrossfadeDurationSeconds` | — |
| Field | `const float DefaultSpatial2DMaxDistance` | — |
| Field | `const float DefaultSpatial2DPanningStrength` | — |
| Field | `const float DefaultStopFadeDurationSeconds` | — |
| Field | `const int DefaultSpatial2DPoolSize` | — |
| Field | `const uint DefaultPitchRngSeed` | — |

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
| Method | `bool DetachButton(BaseButton button, GodotUiAudioOptions? options)` | — |
| Method | `bool TryHandleDisabledButtonClick(InputEvent? inputEvent, Viewport? viewport, Action<string, ulong> playCue, GodotUiAudioOptions? options)` | — |
| Method | `bool TryHandleDisabledButtonClick(InputEvent? inputEvent, Viewport? viewport, GodotAudioService? audio, GodotUiAudioOptions? options)` | — |
| Method | `IDisposable AttachButtonScoped(BaseButton button, Action<string, ulong> playCue, GodotUiButtonCueOverrides? overrides, GodotUiAudioOptions? options)` | — |
| Method | `IDisposable AttachButtonScoped(BaseButton button, GodotAudioService? audio, GodotUiButtonCueOverrides? overrides, GodotUiAudioOptions? options)` | — |
| Method | `IDisposable AttachTreeScoped(Node root, Action<string, ulong> playCue, GodotUiAudioOptions? options)` | — |
| Method | `IDisposable AttachTreeScoped(Node root, GodotAudioService? audio, GodotUiAudioOptions? options)` | — |
| Method | `int DetachTree(Node root, GodotUiAudioOptions? options)` | — |
| Method | `void AttachButton(BaseButton button, Action<string, ulong> playCue, string? clickCueId, GodotUiAudioOptions? options)` | — |
| Method | `void AttachButton(BaseButton button, GodotAudioService? audio, string? clickCueId, GodotUiAudioOptions? options)` | — |
| Method | `void AttachTree(Node root, Action<string, ulong> playCue, GodotUiAudioOptions? options)` | — |
| Method | `void AttachTree(Node root, GodotAudioService? audio, GodotUiAudioOptions? options)` | — |
| Method | `void MarkCustomClick(BaseButton button, GodotUiAudioOptions? options)` | — |
| Method | `void SetButtonCues(BaseButton button, GodotUiButtonCueOverrides overrides, GodotUiAudioOptions? options)` | — |

### `GodotUiAudioOptions` {#type-gframework-godot-audio-godotuiaudiooptions}

`public sealed class GodotUiAudioOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiAudioOptions()` | — |
| Property | `bool AutoDetachOnTreeExiting { get; set; }` | — |
| Property | `bool EnableFocusAudio { get; set; }` | — |
| Property | `string BoundMetaKey { get; set; }` | — |
| Property | `string ClickCueId { get; set; }` | — |
| Property | `string ClickCueMetaKey { get; set; }` | — |
| Property | `string CustomClickMetaKey { get; set; }` | — |
| Property | `string DisabledClickCueId { get; set; }` | — |
| Property | `string DisabledClickCueMetaKey { get; set; }` | — |
| Property | `string FocusCueId { get; set; }` | — |
| Property | `string FocusCueMetaKey { get; set; }` | — |
| Property | `string HoverCueId { get; set; }` | — |
| Property | `string HoverCueMetaKey { get; set; }` | — |
| Property | `string VoiceGroup { get; set; }` | — |
| Property | `ulong ClickMinIntervalMsec { get; set; }` | — |
| Property | `ulong DisabledClickMinIntervalMsec { get; set; }` | — |
| Property | `ulong FocusMinIntervalMsec { get; set; }` | — |
| Property | `ulong HoverMinIntervalMsec { get; set; }` | — |

### `GodotUiButtonCueOverrides` {#type-gframework-godot-audio-godotuibuttoncueoverrides}

`public sealed class GodotUiButtonCueOverrides`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiButtonCueOverrides()` | — |
| Property | `string? ClickCueId { get; init; }` | — |
| Property | `string? DisabledClickCueId { get; init; }` | — |
| Property | `string? FocusCueId { get; init; }` | — |
| Property | `string? HoverCueId { get; init; }` | — |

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
| Method | `float GetTrackLengthSeconds(string trackId)` | — |
| Method | `float GetVoicePlaybackPosition(int slot)` | — |
| Method | `void SetVoiceVolumeDb(int slot, float volumeDb)` | — |
| Method | `void StartVoice(int slot, string trackId, float initialVolumeDb)` | — |
| Method | `void StartVoice(int slot, string trackId, float initialVolumeDb, float seekSeconds)` | — |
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

### `Spatial2DPoolMode` {#type-gframework-godot-audio-spatial2dpoolmode}

`public enum Spatial2DPoolMode`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Disabled` | — |
| Field | `Eager` | — |
| Field | `LazyOnDemand` | — |

## `GFramework.Godot.Camera` {#ns-gframework-godot-camera}

### `CameraInputModifiers` {#type-gframework-godot-camera-camerainputmodifiers}

`public enum CameraInputModifiers`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Alt` | — |
| Field | `Ctrl` | — |
| Field | `Meta` | — |
| Field | `None` | — |
| Field | `Shift` | — |

### `GodotTopDownCamera2D` {#type-gframework-godot-camera-godottopdowncamera2d}

`public class GodotTopDownCamera2D`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotTopDownCamera2D()` | — |
| Property | `bool EdgePanEnabled { get; set; }` | — |
| Property | `bool EdgePanSuppressed { get; set; }` | — |
| Property | `bool HasHeadlessCoordinateOverride { get; }` | — |
| Property | `bool HasSmoothPanTween { get; }` | — |
| Property | `bool IsDragging { get; }` | — |
| Property | `bool IsFollowingTarget { get; }` | — |
| Property | `bool IsInputBlocked { get; }` | — |
| Property | `bool IsMouseInWindow { get; }` | — |
| Property | `float CurrentMinZoom { get; }` | — |
| Property | `float EdgePanCooldownRemaining { get; }` | — |
| Property | `float EdgePanHoldTime { get; }` | — |
| Property | `float PanSpeedScale { get; }` | — |
| Property | `float TargetZoom { get; }` | — |
| Property | `float ZoomSpeedScale { get; }` | — |
| Property | `GodotTopDownCameraOptions Options { get; set; }` | — |
| Property | `Node2D? FollowTargetNode { get; }` | — |
| Property | `Rect2 WorldBounds { get; }` | — |
| Property | `Vector2? FollowTargetWorldPosition { get; }` | — |
| Property | `Vector2? InjectedMousePosition { get; }` | — |
| Property | `Vector2? InjectedViewportSize { get; }` | — |
| Method | `bool IsModifierSuppressed(CameraInputModifiers activeModifiers, CameraInputModifiers globalSuppressModifiers, CameraInputModifiers actionSuppressModifiers)` | — |
| Method | `bool ShouldSuppressEdgePan(bool isInputBlocked, bool edgePanEnabled, bool edgePanSuppressed, bool isHoveringBlockingGui, bool suppressOverGui, bool externalGateSuppressed)` | — |
| Method | `bool ShouldSuppressKeyboardPan(bool isInputBlocked, bool isTextInputFocused, bool suppressWhenTextFocused, bool externalGateSuppressed)` | — |
| Method | `bool ShouldSuppressSmoothZoom(bool isInputBlocked, bool externalGateSuppressed)` | — |
| Method | `bool TryResolveEffectiveMousePosition(bool hasLiveViewport, Vector2 liveMousePosition, Vector2? injectedMousePosition, out Vector2 resolvedMousePosition)` | — |
| Method | `CameraInputModifiers CombineModifiers(bool ctrlPressed, bool altPressed, bool shiftPressed, bool metaPressed)` | — |
| Method | `float ClampDeltaSeconds(double deltaSeconds, float maxDeltaSeconds)` | — |
| Method | `float ComputeMinZoomForExtent(float maxWorldExtentPx, GodotTopDownCameraOptions? options)` | — |
| Method | `float ComputePostJumpCooldownRemaining(float currentCooldownSeconds, float deltaSeconds)` | — |
| Method | `float StepExponentialZoom(float currentZoom, float targetZoom, float speed, float deltaSeconds, float snapThreshold)` | — |
| Method | `Rect2 GetVisibleWorldRect()` | — |
| Method | `TopDownCameraProbeSnapshot CaptureProbeSnapshot()` | — |
| Method | `ValueTuple<bool, bool, bool> ResolveStickyDragState(bool middleDragging, bool rightPending, bool rightDragging, bool isMiddlePressed, bool isRightPressed, bool hasWindowFocus)` | — |
| Method | `ValueTuple<float, float, bool> ResolveSmoothZoomFrame(float currentZoom, float targetZoom, bool useCursorAnchor, bool isInputBlocked, bool externalGateSuppressed, float minZoom, float maxZoom, float smoothZoomSpeed, float deltaSeconds, bool hasActiveSmoothPanTween)` | — |
| Method | `ValueTuple<Vector2, float, float, bool> StepDeterministicFrameWithFollowAndHud(Vector2 position, float zoom, float targetZoom, Rect2 worldBounds, GodotTopDownCameraOptions? options, double deltaSeconds, Vector2 keyboardDirection, Vector2? followTargetWorld, Vector2? injectedViewportSize, Vector2? injectedMousePosition, bool isInputBlocked, bool edgePanEnabled)` | — |
| Method | `ValueTuple<Vector2, float, float, float> StepDeterministicFrame(Vector2 position, float zoom, float targetZoom, Rect2 worldBounds, GodotTopDownCameraOptions? options, double deltaSeconds, Vector2 keyboardDirection, CameraInputModifiers activeModifiers, bool isInputBlocked, bool isTextInputFocused, float panSpeedScale, float edgePanCooldownRemaining)` | — |
| Method | `Vector2 ClampPosition(Vector2 position, Rect2 worldBounds, float paddingPx)` | — |
| Method | `Vector2 ClampPositionWithHudMargins(Vector2 position, Rect2 worldBounds, float paddingPx, float zoom, float marginLeftPx, float marginTopPx, float marginRightPx, float marginBottomPx)` | — |
| Method | `Vector2 ComputeCursorAnchoredZoomPosition(Vector2 cameraPosition, Vector2 viewportSize, Vector2 cursorScreenPosition, float oldZoom, float newZoom)` | — |
| Method | `Vector2 ComputeEdgePanVector(Vector2 mousePosition, Vector2 viewportSize, float marginPx)` | — |
| Method | `Vector2 ComputeHudCompensatedCameraPosition(Vector2 focusWorld, float zoom, float marginLeftPx, float marginTopPx, float marginRightPx, float marginBottomPx)` | — |
| Method | `Vector2 ResolveEffectiveViewportSize(Vector2 liveViewportSize, Vector2? injectedViewportSize)` | — |
| Method | `Vector2 StepFollowPosition(Vector2 currentPosition, Vector2 targetPosition, float smoothSpeed, float deadzonePx, float deltaSeconds)` | — |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Input(InputEvent event)` | Inherited documentation. |
| Method | `void _Notification(int what)` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void _UnhandledInput(InputEvent event)` | Inherited documentation. |
| Method | `void ApplyShake(Vector2 offset, float rotationRadians)` | — |
| Method | `void ApplyShakeOffset(Vector2 offset)` | — |
| Method | `void CancelDrag()` | — |
| Method | `void CancelSmoothPan()` | — |
| Method | `void CenterAtWorld(Vector2 worldPos)` | — |
| Method | `void CenterAtWorld(Vector2 worldPos, float edgePanCooldownSeconds)` | — |
| Method | `void CenterAtWorldWithHudCompensation(Vector2 focusWorld, float edgePanCooldownSeconds)` | — |
| Method | `void ClearFollowTarget()` | — |
| Method | `void ClearHeadlessCoordinateOverride()` | — |
| Method | `void FrameMap(Rect2 worldBounds, Vector2 focusWorld, float? initialZoom)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SetCameraImmediate(Vector2 worldPos, float zoom)` | — |
| Method | `void SetFollowTarget(Node2D? target, Vector2 offset)` | — |
| Method | `void SetFollowWorldPosition(Vector2? worldPosition, Vector2 offset)` | — |
| Method | `void SetHeadlessCoordinateOverride(Vector2? viewportSize, Vector2? mousePosition)` | — |
| Method | `void SetHudMargins(float leftPx, float topPx, float rightPx, float bottomPx)` | — |
| Method | `void SetInputBlocked(bool blocked)` | — |
| Method | `void SetProbeWindowState(bool mouseInWindow, bool hasMouseMovedInViewport)` | — |
| Method | `void SetSpeedScales(float panSpeedScale, float zoomSpeedScale)` | — |
| Method | `void SmoothMoveAndZoom(Vector2 worldPos, float targetZoom, float durationSeconds)` | — |
| Method | `void SmoothPanToWorld(Vector2 worldPos, float durationSeconds)` | — |
| Method | `void SmoothPanToWorldWithHudCompensation(Vector2 focusWorld, float durationSeconds)` | — |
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
| Field | `static readonly StringName _Notification` | Cached name for the '_Notification' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName _UnhandledInput` | Cached name for the '_UnhandledInput' method. |
| Field | `static readonly StringName AdjustZoom` | Cached name for the 'AdjustZoom' method. |
| Field | `static readonly StringName ApplyShake` | Cached name for the 'ApplyShake' method. |
| Field | `static readonly StringName ApplyShakeOffset` | Cached name for the 'ApplyShakeOffset' method. |
| Field | `static readonly StringName BindWindow` | Cached name for the 'BindWindow' method. |
| Field | `static readonly StringName CancelDrag` | Cached name for the 'CancelDrag' method. |
| Field | `static readonly StringName CancelSmoothPan` | Cached name for the 'CancelSmoothPan' method. |
| Field | `static readonly StringName CenterAtWorld` | Cached name for the 'CenterAtWorld' method. |
| Field | `static readonly StringName CenterAtWorldWithHudCompensation` | Cached name for the 'CenterAtWorldWithHudCompensation' method. |
| Field | `static readonly StringName ClampDeltaSeconds` | Cached name for the 'ClampDeltaSeconds' method. |
| Field | `static readonly StringName ClampPosition` | Cached name for the 'ClampPosition' method. |
| Field | `static readonly StringName ClampPositionWithHudMargins` | Cached name for the 'ClampPositionWithHudMargins' method. |
| Field | `static readonly StringName ClampToBounds` | Cached name for the 'ClampToBounds' method. |
| Field | `static readonly StringName ClearDragState` | Cached name for the 'ClearDragState' method. |
| Field | `static readonly StringName ClearFollowTarget` | Cached name for the 'ClearFollowTarget' method. |
| Field | `static readonly StringName ClearHeadlessCoordinateOverride` | Cached name for the 'ClearHeadlessCoordinateOverride' method. |
| Field | `static readonly StringName CombineModifiers` | Cached name for the 'CombineModifiers' method. |
| Field | `static readonly StringName ComputeCursorAnchoredZoomPosition` | Cached name for the 'ComputeCursorAnchoredZoomPosition' method. |
| Field | `static readonly StringName ComputeEdgePanVector` | Cached name for the 'ComputeEdgePanVector' method. |
| Field | `static readonly StringName ComputeHudCompensatedCameraPosition` | Cached name for the 'ComputeHudCompensatedCameraPosition' method. |
| Field | `static readonly StringName ComputePostJumpCooldownRemaining` | Cached name for the 'ComputePostJumpCooldownRemaining' method. |
| Field | `static readonly StringName GetCachedActionName` | Cached name for the 'GetCachedActionName' method. |
| Field | `static readonly StringName GetEffectiveViewportSize` | Cached name for the 'GetEffectiveViewportSize' method. |
| Field | `static readonly StringName GetVisibleWorldRect` | Cached name for the 'GetVisibleWorldRect' method. |
| Field | `static readonly StringName HandleManualPanFollowCancellation` | Cached name for the 'HandleManualPanFollowCancellation' method. |
| Field | `static readonly StringName HandleMouseButton` | Cached name for the 'HandleMouseButton' method. |
| Field | `static readonly StringName HandleMouseMotion` | Cached name for the 'HandleMouseMotion' method. |
| Field | `static readonly StringName IsActiveDragSuppressingEdgePan` | Cached name for the 'IsActiveDragSuppressingEdgePan' method. |
| Field | `static readonly StringName IsExternallySuppressed` | Cached name for the 'IsExternallySuppressed' method. |
| Field | `static readonly StringName IsHoveringBlockingGui` | Cached name for the 'IsHoveringBlockingGui' method. |
| Field | `static readonly StringName IsLiveWindowFocusedWithCursorInside` | Cached name for the 'IsLiveWindowFocusedWithCursorInside' method. |
| Field | `static readonly StringName IsModifierSuppressed` | Cached name for the 'IsModifierSuppressed' method. |
| Field | `static readonly StringName IsPanInputPressed` | Cached name for the 'IsPanInputPressed' method. |
| Field | `static readonly StringName IsScreenPointInsideWindowRect` | Cached name for the 'IsScreenPointInsideWindowRect' method. |
| Field | `static readonly StringName OnSmoothPanTweenFinished` | Cached name for the 'OnSmoothPanTweenFinished' method. |
| Field | `static readonly StringName OnWindowFocusExited` | Cached name for the 'OnWindowFocusExited' method. |
| Field | `static readonly StringName OnWindowMouseEntered` | Cached name for the 'OnWindowMouseEntered' method. |
| Field | `static readonly StringName OnWindowMouseExited` | Cached name for the 'OnWindowMouseExited' method. |
| Field | `static readonly StringName ReadArrowPanDirection` | Cached name for the 'ReadArrowPanDirection' method. |
| Field | `static readonly StringName ReadCurrentKeyboardModifiers` | Cached name for the 'ReadCurrentKeyboardModifiers' method. |
| Field | `static readonly StringName ReadEventModifiers` | Cached name for the 'ReadEventModifiers' method. |
| Field | `static readonly StringName ReconcileStickyDragState` | Cached name for the 'ReconcileStickyDragState' method. |
| Field | `static readonly StringName ReleaseStalePanActionIfNeeded` | Cached name for the 'ReleaseStalePanActionIfNeeded' method. |
| Field | `static readonly StringName ReleaseStalePanActions` | Cached name for the 'ReleaseStalePanActions' method. |
| Field | `static readonly StringName ResolvePanActionPressed` | Cached name for the 'ResolvePanActionPressed' method. |
| Field | `static readonly StringName SanitizeMarginPx` | Cached name for the 'SanitizeMarginPx' method. |
| Field | `static readonly StringName SetCameraImmediate` | Cached name for the 'SetCameraImmediate' method. |
| Field | `static readonly StringName SetFollowTarget` | Cached name for the 'SetFollowTarget' method. |
| Field | `static readonly StringName SetHudMargins` | Cached name for the 'SetHudMargins' method. |
| Field | `static readonly StringName SetInputBlocked` | Cached name for the 'SetInputBlocked' method. |
| Field | `static readonly StringName SetProbeWindowState` | Cached name for the 'SetProbeWindowState' method. |
| Field | `static readonly StringName SetSpeedScales` | Cached name for the 'SetSpeedScales' method. |
| Field | `static readonly StringName ShouldConsumeRightDragRelease` | Cached name for the 'ShouldConsumeRightDragRelease' method. |
| Field | `static readonly StringName ShouldHandleActiveDragMotionInInput` | Cached name for the 'ShouldHandleActiveDragMotionInInput' method. |
| Field | `static readonly StringName ShouldIgnoreWheelInput` | Cached name for the 'ShouldIgnoreWheelInput' method. |
| Field | `static readonly StringName ShouldSuppressEdgePan` | Cached name for the 'ShouldSuppressEdgePan' method. |
| Field | `static readonly StringName ShouldSuppressKeyboardPan` | Cached name for the 'ShouldSuppressKeyboardPan' method. |
| Field | `static readonly StringName ShouldSuppressSmoothZoom` | Cached name for the 'ShouldSuppressSmoothZoom' method. |
| Field | `static readonly StringName SmoothMoveAndZoom` | Cached name for the 'SmoothMoveAndZoom' method. |
| Field | `static readonly StringName SmoothPanToWorld` | Cached name for the 'SmoothPanToWorld' method. |
| Field | `static readonly StringName SmoothPanToWorldWithHudCompensation` | Cached name for the 'SmoothPanToWorldWithHudCompensation' method. |
| Field | `static readonly StringName StepExponentialZoom` | Cached name for the 'StepExponentialZoom' method. |
| Field | `static readonly StringName StepFollowPosition` | Cached name for the 'StepFollowPosition' method. |
| Field | `static readonly StringName SyncTargetZoom` | Cached name for the 'SyncTargetZoom' method. |
| Field | `static readonly StringName TrackKeyboardPanActionOrigin` | Cached name for the 'TrackKeyboardPanActionOrigin' method. |
| Field | `static readonly StringName TrackKeyboardPanActionOriginFor` | Cached name for the 'TrackKeyboardPanActionOriginFor' method. |
| Field | `static readonly StringName TriggerEdgePanCooldown` | Cached name for the 'TriggerEdgePanCooldown' method. |
| Field | `static readonly StringName UnbindWindow` | Cached name for the 'UnbindWindow' method. |
| Field | `static readonly StringName UpdateEdgePan` | Cached name for the 'UpdateEdgePan' method. |
| Field | `static readonly StringName UpdateSmoothZoom` | Cached name for the 'UpdateSmoothZoom' method. |
| Field | `static readonly StringName UpdateTargetFollow` | Cached name for the 'UpdateTargetFollow' method. |
| Field | `static readonly StringName UpdateWorldBounds` | Cached name for the 'UpdateWorldBounds' method. |

### `GodotTopDownCamera2D.PropertyName` {#type-gframework-godot-camera-godottopdowncamera2d-propertyname}

`public class GodotTopDownCamera2D.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _boundWindow` | Cached name for the '_boundWindow' field. |
| Field | `static readonly StringName _consumedRightDragReleaseEvent` | Cached name for the '_consumedRightDragReleaseEvent' field. |
| Field | `static readonly StringName _edgePanCooldownRemaining` | Cached name for the '_edgePanCooldownRemaining' field. |
| Field | `static readonly StringName _edgePanEnabled` | Cached name for the '_edgePanEnabled' field. |
| Field | `static readonly StringName _edgePanHoldTime` | Cached name for the '_edgePanHoldTime' field. |
| Field | `static readonly StringName _edgePanSuppressed` | Cached name for the '_edgePanSuppressed' field. |
| Field | `static readonly StringName _followOffset` | Cached name for the '_followOffset' field. |
| Field | `static readonly StringName _followTargetNode` | Cached name for the '_followTargetNode' field. |
| Field | `static readonly StringName _hasMouseMovedInViewport` | Cached name for the '_hasMouseMovedInViewport' field. |
| Field | `static readonly StringName _hasTargetZoom` | Cached name for the '_hasTargetZoom' field. |
| Field | `static readonly StringName _inputBlocked` | Cached name for the '_inputBlocked' field. |
| Field | `static readonly StringName _keyboardTriggeredPanMask` | Cached name for the '_keyboardTriggeredPanMask' field. |
| Field | `static readonly StringName _lastMouseScreen` | Cached name for the '_lastMouseScreen' field. |
| Field | `static readonly StringName _middleDragging` | Cached name for the '_middleDragging' field. |
| Field | `static readonly StringName _minZoom` | Cached name for the '_minZoom' field. |
| Field | `static readonly StringName _mouseInWindow` | Cached name for the '_mouseInWindow' field. |
| Field | `static readonly StringName _panSpeedScale` | Cached name for the '_panSpeedScale' field. |
| Field | `static readonly StringName _panTween` | Cached name for the '_panTween' field. |
| Field | `static readonly StringName _rightDownScreen` | Cached name for the '_rightDownScreen' field. |
| Field | `static readonly StringName _rightDragging` | Cached name for the '_rightDragging' field. |
| Field | `static readonly StringName _rightPending` | Cached name for the '_rightPending' field. |
| Field | `static readonly StringName _targetZoom` | Cached name for the '_targetZoom' field. |
| Field | `static readonly StringName _useCursorAnchorForSmoothZoom` | Cached name for the '_useCursorAnchorForSmoothZoom' field. |
| Field | `static readonly StringName _worldBounds` | Cached name for the '_worldBounds' field. |
| Field | `static readonly StringName _zoomAnchorScreenPosition` | Cached name for the '_zoomAnchorScreenPosition' field. |
| Field | `static readonly StringName _zoomSpeedScale` | Cached name for the '_zoomSpeedScale' field. |
| Field | `static readonly StringName CurrentMinZoom` | Cached name for the 'CurrentMinZoom' property. |
| Field | `static readonly StringName EdgePanCooldownRemaining` | Cached name for the 'EdgePanCooldownRemaining' property. |
| Field | `static readonly StringName EdgePanEnabled` | Cached name for the 'EdgePanEnabled' property. |
| Field | `static readonly StringName EdgePanHoldTime` | Cached name for the 'EdgePanHoldTime' property. |
| Field | `static readonly StringName EdgePanSuppressed` | Cached name for the 'EdgePanSuppressed' property. |
| Field | `static readonly StringName FollowTargetNode` | Cached name for the 'FollowTargetNode' property. |
| Field | `static readonly StringName HasHeadlessCoordinateOverride` | Cached name for the 'HasHeadlessCoordinateOverride' property. |
| Field | `static readonly StringName HasSmoothPanTween` | Cached name for the 'HasSmoothPanTween' property. |
| Field | `static readonly StringName IsDragging` | Cached name for the 'IsDragging' property. |
| Field | `static readonly StringName IsFollowingTarget` | Cached name for the 'IsFollowingTarget' property. |
| Field | `static readonly StringName IsInputBlocked` | Cached name for the 'IsInputBlocked' property. |
| Field | `static readonly StringName IsMouseInWindow` | Cached name for the 'IsMouseInWindow' property. |
| Field | `static readonly StringName PanSpeedScale` | Cached name for the 'PanSpeedScale' property. |
| Field | `static readonly StringName TargetZoom` | Cached name for the 'TargetZoom' property. |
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
| Property | `bool CancelFollowOnManualPan { get; set; }` | — |
| Property | `bool IgnoreWheelOverGui { get; set; }` | — |
| Property | `bool SmoothZoomEnabled { get; set; }` | — |
| Property | `bool SuppressEdgePanOverGui { get; set; }` | — |
| Property | `bool SuppressPanWhenTextInputFocused { get; set; }` | — |
| Property | `bool ZoomTowardCursor { get; set; }` | — |
| Property | `CameraInputModifiers SuppressDragModifiers { get; set; }` | — |
| Property | `CameraInputModifiers SuppressInputModifiers { get; set; }` | — |
| Property | `CameraInputModifiers SuppressKeyboardPanModifiers { get; set; }` | — |
| Property | `CameraInputModifiers SuppressZoomModifiers { get; set; }` | — |
| Property | `float AbsoluteMinZoom { get; set; }` | — |
| Property | `float BoundsPaddingPx { get; set; }` | — |
| Property | `float DefaultFrameZoom { get; set; }` | — |
| Property | `float DefaultMinZoom { get; set; }` | — |
| Property | `float EdgePanMarginPx { get; set; }` | — |
| Property | `float EdgePanRampSeconds { get; set; }` | — |
| Property | `float EdgePanSpeed { get; set; }` | — |
| Property | `float FollowDeadzonePx { get; set; }` | — |
| Property | `float FollowSmoothSpeed { get; set; }` | — |
| Property | `float HudMarginBottomPx { get; set; }` | — |
| Property | `float HudMarginLeftPx { get; set; }` | — |
| Property | `float HudMarginRightPx { get; set; }` | — |
| Property | `float HudMarginTopPx { get; set; }` | — |
| Property | `float KeyboardPanSpeed { get; set; }` | — |
| Property | `float MaxDeltaSeconds { get; set; }` | — |
| Property | `float MaxZoom { get; set; }` | — |
| Property | `float RightDragThresholdPx { get; set; }` | — |
| Property | `float SmoothZoomSpeed { get; set; }` | — |
| Property | `float ZoomScaleReferenceExtentPx { get; set; }` | — |
| Property | `float ZoomStep { get; set; }` | — |
| Property | `Func<bool>? PanSuppressPredicate { get; set; }` | — |
| Property | `string? PanDownAction { get; set; }` | — |
| Property | `string? PanLeftAction { get; set; }` | — |
| Property | `string? PanRightAction { get; set; }` | — |
| Property | `string? PanUpAction { get; set; }` | — |

### `TopDownCameraProbeSnapshot` {#type-gframework-godot-camera-topdowncameraprobesnapshot}

`public readonly struct TopDownCameraProbeSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TopDownCameraProbeSnapshot(Vector2 Position, float Zoom, float TargetZoom, float CurrentMinZoom, Rect2 WorldBounds, bool IsInputBlocked, bool IsDragging, bool EdgePanEnabled, bool EdgePanSuppressed, float EdgePanHoldTime, float EdgePanCooldownRemaining, bool IsMouseInWindow, bool HasSmoothPanTween, float PanSpeedScale, float ZoomSpeedScale)` | — |
| Property | `bool EdgePanEnabled { get; init; }` | — |
| Property | `bool EdgePanSuppressed { get; init; }` | — |
| Property | `bool HasSmoothPanTween { get; init; }` | — |
| Property | `bool IsDragging { get; init; }` | — |
| Property | `bool IsInputBlocked { get; init; }` | — |
| Property | `bool IsMouseInWindow { get; init; }` | — |
| Property | `float CurrentMinZoom { get; init; }` | — |
| Property | `float EdgePanCooldownRemaining { get; init; }` | — |
| Property | `float EdgePanHoldTime { get; init; }` | — |
| Property | `float PanSpeedScale { get; init; }` | — |
| Property | `float TargetZoom { get; init; }` | — |
| Property | `float Zoom { get; init; }` | — |
| Property | `float ZoomSpeedScale { get; init; }` | — |
| Property | `Rect2 WorldBounds { get; init; }` | — |
| Property | `Vector2 Position { get; init; }` | — |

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
| Property | `Action<string, Type>? OnMissingAsset { get; set; }` | — |
| Property | `Func<string, Type, object?>? MissingAssetPlaceholderFactory { get; set; }` | — |
| Property | `int CachedResourceCount { get; }` | — |
| Property | `int CachedVariantCount { get; }` | — |
| Property | `long MissingAssetCount { get; }` | — |
| Method | `bool Invalidate(string resourcePath)` | — |
| Method | `bool InvalidateMetadata<TKey, TValue>(TKey key)` | — |
| Method | `bool InvalidateVariant<TKey, TValue>(TKey key)` | — |
| Method | `bool TryComputeAtlasCellRect(int index, int columns, int cellWidth, int cellHeight, out Rect2 region, int? textureWidth, int? textureHeight)` | — |
| Method | `bool TryGet<TResource>(string resourcePath, out TResource? resource)` | — |
| Method | `bool TryGetAtlasCell(string resPath, int index, int columns, int cellWidth, int cellHeight, out AtlasTexture? texture)` | — |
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

### `DiagnosticSummaryOptions` {#type-gframework-godot-diagnostics-diagnosticsummaryoptions}

`public sealed class DiagnosticSummaryOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DiagnosticSummaryOptions()` | — |
| Property | `GodotEngineGaugePeaksSnapshot? EnginePeaks { get; set; }` | — |
| Property | `int? ExportIndex { get; set; }` | — |
| Property | `IReadOnlyDictionary<string, string>? ExtraMetadata { get; set; }` | — |
| Property | `IReadOnlyDictionary<string, string>? WatermarkCounters { get; set; }` | — |
| Property | `IReadOnlyList<string>? ExtraSections { get; set; }` | — |
| Property | `long? LatestHitchSequence { get; set; }` | — |
| Property | `long? TotalHitchCount { get; set; }` | — |
| Property | `string? PreviousUncleanSummaryLine { get; set; }` | — |
| Property | `string? SessionId { get; set; }` | — |

### `EngineGaugePeakTracker` {#type-gframework-godot-diagnostics-enginegaugepeaktracker}

`public sealed class EngineGaugePeakTracker`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `EngineGaugePeakTracker()` | — |
| Method | `GodotEngineGaugePeaksSnapshot CaptureSnapshot()` | — |
| Method | `void PublishToMonitor(IRuntimePerformanceMonitor monitor)` | — |
| Method | `void RecordManagedMemoryOnly(double managedMemoryBytes, double workingSetBytes)` | — |
| Method | `void RecordSample(double processMs, double physicsMs, double drawCalls, double primitives, double videoMemBytes, double objects, double nodes, double resources, double orphanNodes, double managedMemoryBytes, double workingSetBytes)` | — |
| Method | `void Reset()` | — |

### `GodotDiagnosticEnvironmentCollector` {#type-gframework-godot-diagnostics-godotdiagnosticenvironmentcollector}

`public static class GodotDiagnosticEnvironmentCollector`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `GodotEnvironmentSummary CollectCurrent()` | — |
| Method | `GodotEnvironmentSummary CollectCurrent(string? appVersionOverride)` | — |
| Method | `IReadOnlyList<DiagnosticBundleEntry> BuildBundleEntries(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot, IReadOnlyList<string>? warningLines, IEnumerable<DiagnosticBundleEntry>? extraEntries)` | — |
| Method | `string BuildStandardSummaryDocument(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot, DiagnosticSummaryOptions? options)` | — |
| Method | `string FormatSummaryDocument(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot)` | — |
| Method | `string FormatWarningsDocument(IReadOnlyList<string>? warningLines)` | — |
| Method | `string ResolveApplicationVersion(string? appVersionOverride, string? projectSettingVersion)` | — |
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
| Property | `string ExportBundlesDirectory { get; }` | — |
| Property | `string PerfLogsDirectory { get; }` | — |
| Property | `string RootDirectory { get; }` | — |
| Property | `string SessionDirectory { get; }` | — |
| Property | `string SessionId { get; }` | — |
| Method | `bool OpenExportFolder(string? outputDirectoryOverride)` | — |
| Method | `bool RemoveWatermarkCounter(string key)` | — |
| Method | `bool TryWriteArtifact(string relativeFileName, string content)` | — |
| Method | `bool WriteCrashReport(Exception? exception, string? contextSummary)` | — |
| Method | `DiagnosticBundleEntry CreateStandardSummaryEntry(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot, DiagnosticSummaryOptions? options, GodotPerformanceMonitorNode? monitorNode)` | — |
| Method | `DiagnosticEventEntry? RecordEvent(string category, string severity, string message)` | — |
| Method | `GodotDiagnosticExportResult ExportBundle(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry> entries, int exportIndex, DateTime generatedUtc, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride)` | — |
| Method | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc)` | — |
| Method | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc, Func<long>? hitchSequenceProvider)` | — |
| Method | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, Func<long> hitchSequenceProvider, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc)` | — |
| Method | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc)` | — |
| Method | `GodotDiagnosticExportResult ExportBundleWithWatermark(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, DateTime? generatedUtc, Func<long>? hitchSequenceProvider)` | — |
| Method | `IDisposable AttachGlobalCrashHandlers(Action<Exception, string>? onUnhandledException, bool markUnobservedTaskObserved)` | — |
| Method | `IDisposable RegisterWatermarkCounter(string key, Func<string?> valueProvider)` | — |
| Method | `IReadOnlyDictionary<string, string> CaptureWatermarkCountersSnapshot()` | — |
| Method | `string BuildStandardSummaryText(GodotEnvironmentSummary environment, RuntimePerformanceSnapshot snapshot, DiagnosticSummaryOptions? options, GodotPerformanceMonitorNode? monitorNode)` | — |
| Method | `string FormatWatermarkCounters(string separator, string keyValueSeparator)` | — |
| Method | `string? FormatPreviousUncleanSummaryLine()` | — |
| Method | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, CancellationToken cancellationToken)` | — |
| Method | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, Func<DiagnosticExportWatermarkSnapshot, IEnumerable<DiagnosticBundleEntry>> entryFactory, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, Func<long>? hitchSequenceProvider, CancellationToken cancellationToken)` | — |
| Method | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, Func<long> hitchSequenceProvider, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, CancellationToken cancellationToken)` | — |
| Method | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, CancellationToken cancellationToken)` | — |
| Method | `Task<GodotDiagnosticExportResult> ExportBundleWithWatermarkAsync(string fileNamePrefix, IEnumerable<DiagnosticBundleEntry>? extraEntries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride, Func<long>? hitchSequenceProvider, CancellationToken cancellationToken)` | — |
| Method | `Task<ValueTuple<long, string>> AppendEngineAndRecentSessionEntriesAsync(ICollection<DiagnosticBundleEntry> entries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, long previousLogByteOffset, int maxCurrentLogTailBytes, int maxPreviousLogTailBytes, int maxDeltaLogSliceBytes, int flushTimeoutMs, CancellationToken cancellationToken)` | — |
| Method | `void AppendEngineAndRecentSessionEntries(ICollection<DiagnosticBundleEntry> entries, GodotPerformanceMonitorNode? monitorNode, string? logsDirectoryOverride, long previousLogByteOffset, out long currentLogByteLength, out string logDeltaSlice, int maxCurrentLogTailBytes, int maxPreviousLogTailBytes, int maxDeltaLogSliceBytes)` | — |
| Method | `void ClearWatermarkCounters()` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void ExportBundleAsync(string fileNamePrefix, Func<IReadOnlyList<DiagnosticBundleEntry>> captureEntries, Action<GodotDiagnosticExportResult> onCompleted, int exportIndex, DateTime generatedUtc, DiagnosticBundleBudgetOptions? budgetOptions, string? outputDirectoryOverride)` | — |
| Method | `void MarkCleanShutdown()` | — |
| Method | `void SetWatermarkCounter(string key, long value)` | — |
| Method | `void SetWatermarkCounter(string key, string value)` | — |

### `GodotDiagnosticsRuntime` {#type-gframework-godot-diagnostics-godotdiagnosticsruntime}

`public sealed class GodotDiagnosticsRuntime`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDiagnosticsRuntime(GodotDiagnosticsRuntimeOptions options, GodotDiagnosticsCoordinator? coordinator, ILoggerFactory? loggerFactory)` | — |
| Property | `bool HasObservedFailure { get; }` | — |
| Property | `bool IsDisposed { get; }` | — |
| Property | `Exception? LastObservedFailure { get; }` | — |
| Property | `GodotDiagnosticsCoordinator? Coordinator { get; }` | — |
| Property | `GodotFailureOverlay? FailureOverlay { get; }` | — |
| Property | `ILoggerFactory LoggerFactory { get; }` | — |
| Method | `GodotFailureOverlay AttachFailureOverlay(Node hostParent, GodotFailureOverlay? overlay)` | — |
| Method | `IDisposable AttachHostLifecycle(GodotHostLifecycle lifecycle)` | — |
| Method | `ILogger CreateLogger(string categoryName)` | — |
| Method | `ILogger<T> CreateLogger<T>()` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void MarkCleanShutdown()` | — |
| Method | `void ReportFailure(Exception exception, string? contextSummary)` | — |

### `GodotDiagnosticsRuntimeOptions` {#type-gframework-godot-diagnostics-godotdiagnosticsruntimeoptions}

`public sealed class GodotDiagnosticsRuntimeOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDiagnosticsRuntimeOptions()` | — |
| Property | `Action<Exception, string>? OnFailureObserved { get; set; }` | — |
| Property | `Action<GodotLoggerOptions>? ConfigureLogging { get; set; }` | — |
| Property | `Action? QuitHandler { get; set; }` | — |
| Property | `bool AttachGlobalCrashHandlers { get; set; }` | — |
| Property | `bool AttachGodotLogProvider { get; set; }` | — |
| Property | `bool IgnoreAlreadyConfiguredLogging { get; set; }` | — |
| Property | `bool MarkCleanShutdownOnDispose { get; set; }` | — |
| Property | `bool MarkUnobservedTaskObserved { get; set; }` | — |
| Property | `bool SkipEngineLogCollection { get; set; }` | — |
| Property | `GodotFailureOverlayLabels? OverlayLabels { get; set; }` | — |
| Property | `GodotThemeTokens? OverlayThemeTokens { get; set; }` | — |
| Property | `int MaxEventEntries { get; set; }` | — |
| Property | `int MaxExportedRecentSessions { get; set; }` | — |
| Property | `int MaxRetainedSessions { get; set; }` | — |
| Property | `IReadOnlyList<ILoggerProvider> AdditionalLoggerProviders { get; set; }` | — |
| Property | `LogLevel MinimumLogLevel { get; set; }` | — |
| Property | `string AppVersion { get; set; }` | — |
| Property | `string FailureLoggerCategory { get; set; }` | — |
| Property | `string OverlayThemeTokenType { get; set; }` | — |
| Property | `string? RootDirectory { get; set; }` | — |
| Property | `string? SessionId { get; set; }` | — |
| Property | `StringName? OverlayPanelThemeTypeVariation { get; set; }` | — |

### `GodotEngineGaugePeaksSnapshot` {#type-gframework-godot-diagnostics-godotenginegaugepeakssnapshot}

`public readonly struct GodotEngineGaugePeaksSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotEngineGaugePeaksSnapshot(long SampleCount, double PeakProcessMs, double PeakPhysicsMs, double PeakDrawCalls, double PeakPrimitives, double PeakVideoMemBytes, double PeakObjects, double PeakNodes, double PeakResources, double PeakOrphanNodes, double PeakManagedMemoryBytes, double PeakWorkingSetBytes)` | — |
| Property | `double PeakDrawCalls { get; init; }` | — |
| Property | `double PeakManagedMemoryBytes { get; init; }` | — |
| Property | `double PeakNodes { get; init; }` | — |
| Property | `double PeakObjects { get; init; }` | — |
| Property | `double PeakOrphanNodes { get; init; }` | — |
| Property | `double PeakPhysicsMs { get; init; }` | — |
| Property | `double PeakPrimitives { get; init; }` | — |
| Property | `double PeakProcessMs { get; init; }` | — |
| Property | `double PeakResources { get; init; }` | — |
| Property | `double PeakVideoMemBytes { get; init; }` | — |
| Property | `double PeakWorkingSetBytes { get; init; }` | — |
| Property | `long SampleCount { get; init; }` | — |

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

### `GodotFailureOverlay` {#type-gframework-godot-diagnostics-godotfailureoverlay}

`public class GodotFailureOverlay`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotFailureOverlay()` | — |
| Property | `Action<string>? CopyHandler { get; set; }` | — |
| Property | `Action? QuitHandler { get; set; }` | — |
| Property | `bool IsShowing { get; }` | — |
| Property | `Func<bool>? OpenFolderHandler { get; set; }` | — |
| Property | `Func<GodotDiagnosticExportResult>? ExportHandler { get; set; }` | — |
| Property | `GodotDiagnosticsCoordinator? Coordinator { get; set; }` | — |
| Property | `GodotFailureOverlayLabels Labels { get; set; }` | — |
| Property | `GodotThemeTokens? ThemeTokens { get; set; }` | — |
| Property | `string CurrentReportText { get; }` | — |
| Property | `string ThemeTokenType { get; set; }` | — |
| Property | `StringName? PanelThemeTypeVariation { get; set; }` | — |
| Method | `GodotThemeTokens ResolveEffectiveThemeTokens(GodotThemeTokens? explicitTokens, GodotThemeTokenReader? themeReader)` | — |
| Method | `string FormatFailureReport(string? summary, string? details, Exception? exception, string? sessionId)` | — |
| Method | `string FormatSummaryHeadline(string? summary, Exception? exception)` | — |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void HideOverlay()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void ShowFailure(Exception exception, string? contextSummary)` | — |
| Method | `void ShowFailure(string summary, string? details, Exception? exception)` | — |

### `GodotFailureOverlay.GodotInternal` {#type-gframework-godot-diagnostics-godotfailureoverlay-godotinternal}

`protected static class GodotFailureOverlay.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotFailureOverlay.MethodName` {#type-gframework-godot-diagnostics-godotfailureoverlay-methodname}

`public class GodotFailureOverlay.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName ApplyLabels` | Cached name for the 'ApplyLabels' method. |
| Field | `static readonly StringName ApplyThemeTokens` | Cached name for the 'ApplyThemeTokens' method. |
| Field | `static readonly StringName BindSignals` | Cached name for the 'BindSignals' method. |
| Field | `static readonly StringName BuildActionRow` | Cached name for the 'BuildActionRow' method. |
| Field | `static readonly StringName BuildContentColumn` | Cached name for the 'BuildContentColumn' method. |
| Field | `static readonly StringName BuildVisualTree` | Cached name for the 'BuildVisualTree' method. |
| Field | `static readonly StringName CreateActionButton` | Cached name for the 'CreateActionButton' method. |
| Field | `static readonly StringName HideOverlay` | Cached name for the 'HideOverlay' method. |
| Field | `static readonly StringName OnCopyPressed` | Cached name for the 'OnCopyPressed' method. |
| Field | `static readonly StringName OnExportPressed` | Cached name for the 'OnExportPressed' method. |
| Field | `static readonly StringName OnOpenFolderPressed` | Cached name for the 'OnOpenFolderPressed' method. |
| Field | `static readonly StringName OnQuitPressed` | Cached name for the 'OnQuitPressed' method. |
| Field | `static readonly StringName RefreshRenderedContent` | Cached name for the 'RefreshRenderedContent' method. |
| Field | `static readonly StringName ResolveActiveTheme` | Cached name for the 'ResolveActiveTheme' method. |
| Field | `static readonly StringName SetButtonText` | Cached name for the 'SetButtonText' method. |
| Field | `static readonly StringName SetStatusText` | Cached name for the 'SetStatusText' method. |
| Field | `static readonly StringName UnbindSignals` | Cached name for the 'UnbindSignals' method. |
| Field | `static readonly StringName UpdateActionButtonsVisibility` | Cached name for the 'UpdateActionButtonsVisibility' method. |

### `GodotFailureOverlay.PropertyName` {#type-gframework-godot-diagnostics-godotfailureoverlay-propertyname}

`public class GodotFailureOverlay.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _backdrop` | Cached name for the '_backdrop' field. |
| Field | `static readonly StringName _copyButton` | Cached name for the '_copyButton' field. |
| Field | `static readonly StringName _currentReportText` | Cached name for the '_currentReportText' field. |
| Field | `static readonly StringName _currentSummary` | Cached name for the '_currentSummary' field. |
| Field | `static readonly StringName _detailsEdit` | Cached name for the '_detailsEdit' field. |
| Field | `static readonly StringName _exportButton` | Cached name for the '_exportButton' field. |
| Field | `static readonly StringName _openFolderButton` | Cached name for the '_openFolderButton' field. |
| Field | `static readonly StringName _panel` | Cached name for the '_panel' field. |
| Field | `static readonly StringName _panelThemeTypeVariation` | Cached name for the '_panelThemeTypeVariation' field. |
| Field | `static readonly StringName _quitButton` | Cached name for the '_quitButton' field. |
| Field | `static readonly StringName _signalsBound` | Cached name for the '_signalsBound' field. |
| Field | `static readonly StringName _statusLabel` | Cached name for the '_statusLabel' field. |
| Field | `static readonly StringName _subtitleLabel` | Cached name for the '_subtitleLabel' field. |
| Field | `static readonly StringName _summaryLabel` | Cached name for the '_summaryLabel' field. |
| Field | `static readonly StringName _themeTokenType` | Cached name for the '_themeTokenType' field. |
| Field | `static readonly StringName _titleLabel` | Cached name for the '_titleLabel' field. |
| Field | `static readonly StringName CurrentReportText` | Cached name for the 'CurrentReportText' property. |
| Field | `static readonly StringName IsShowing` | Cached name for the 'IsShowing' property. |
| Field | `static readonly StringName PanelThemeTypeVariation` | Cached name for the 'PanelThemeTypeVariation' property. |
| Field | `static readonly StringName ThemeTokenType` | Cached name for the 'ThemeTokenType' property. |

### `GodotFailureOverlay.SignalName` {#type-gframework-godot-diagnostics-godotfailureoverlay-signalname}

`public class GodotFailureOverlay.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotFailureOverlayLabels` {#type-gframework-godot-diagnostics-godotfailureoverlaylabels}

`public sealed class GodotFailureOverlayLabels`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotFailureOverlayLabels()` | — |
| Property | `string CopiedStatus { get; init; }` | — |
| Property | `string CopyButton { get; init; }` | — |
| Property | `string ExportButton { get; init; }` | — |
| Property | `string ExportedStatusPrefix { get; init; }` | — |
| Property | `string ExportFailedStatusPrefix { get; init; }` | — |
| Property | `string FolderOpenedStatus { get; init; }` | — |
| Property | `string FolderOpenFailedStatus { get; init; }` | — |
| Property | `string OpenFolderButton { get; init; }` | — |
| Property | `string QuitButton { get; init; }` | — |
| Property | `string Subtitle { get; init; }` | — |
| Property | `string Title { get; init; }` | — |

### `GodotHitchRecord` {#type-gframework-godot-diagnostics-godothitchrecord}

`public readonly struct GodotHitchRecord`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotHitchRecord(long Sequence, DateTime TimestampUtc, double FrameMs, double EmaBaselineMs, double EffectiveThresholdMs, bool IsSevere, int GcGen0Delta, int GcGen1Delta, int GcGen2Delta)` | — |
| Property | `bool IsSevere { get; init; }` | — |
| Property | `DateTime TimestampUtc { get; init; }` | — |
| Property | `double EffectiveThresholdMs { get; init; }` | — |
| Property | `double EmaBaselineMs { get; init; }` | — |
| Property | `double FrameMs { get; init; }` | — |
| Property | `int GcGen0Delta { get; init; }` | — |
| Property | `int GcGen1Delta { get; init; }` | — |
| Property | `int GcGen2Delta { get; init; }` | — |
| Property | `long Sequence { get; init; }` | — |

### `GodotPerformanceMonitorNode` {#type-gframework-godot-diagnostics-godotperformancemonitornode}

`public class GodotPerformanceMonitorNode`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotPerformanceMonitorNode()` | — |
| Property | `bool EmitGodotWarnings { get; set; }` | — |
| Property | `bool SuppressOnFocusLoss { get; set; }` | — |
| Property | `bool SuppressOnPause { get; set; }` | — |
| Property | `DateTime ProcessStartUtc { get; }` | — |
| Property | `double GaugeSampleIntervalSeconds { get; set; }` | — |
| Property | `EmaHitchDetector HitchDetector { get; }` | — |
| Property | `EngineGaugePeakTracker EnginePeaks { get; }` | — |
| Property | `Func<PerformanceAlert, RuntimePerformanceSnapshot, string>? AlertFormatter { get; set; }` | — |
| Property | `Func<string>? SessionLogHeaderProvider { get; set; }` | — |
| Property | `HitchRingBuffer<GodotHitchRecord> Hitches { get; }` | — |
| Property | `int LastGcGen0Delta { get; }` | — |
| Property | `int LastGcGen1Delta { get; }` | — |
| Property | `int LastGcGen2Delta { get; }` | — |
| Property | `int MaxBufferedWarningLines { get; set; }` | — |
| Property | `int MaxRetainedLogFiles { get; set; }` | — |
| Property | `int PostResumeHitchSuppressionFrames { get; set; }` | — |
| Property | `int StartupWarmupFrames { get; set; }` | — |
| Property | `IRuntimePerformanceMonitor Monitor { get; set; }` | — |
| Property | `long LatestHitchSequence { get; }` | — |
| Property | `long TotalGcGen0 { get; }` | — |
| Property | `long TotalGcGen1 { get; }` | — |
| Property | `long TotalGcGen2 { get; }` | — |
| Property | `string SessionId { get; set; }` | — |
| Property | `string? LogDirectoryPath { get; set; }` | — |
| Property | `string? SessionLogFilePath { get; }` | — |
| Method | `GodotEngineGaugePeaksSnapshot CaptureEnginePeaksSnapshot()` | — |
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
| Method | `void NotifyPauseStateChanged(bool isPaused)` | — |
| Method | `void Reset()` | — |
| Method | `void ResetEnginePeaks()` | — |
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
| Field | `static readonly StringName ApplyPauseSuppression` | Cached name for the 'ApplyPauseSuppression' method. |
| Field | `static readonly StringName ApplyStartupWarmupFramesIfConfigured` | Cached name for the 'ApplyStartupWarmupFramesIfConfigured' method. |
| Field | `static readonly StringName AttachAlertSubscription` | Cached name for the 'AttachAlertSubscription' method. |
| Field | `static readonly StringName ClearBufferedWarningLines` | Cached name for the 'ClearBufferedWarningLines' method. |
| Field | `static readonly StringName DetachAlertSubscription` | Cached name for the 'DetachAlertSubscription' method. |
| Field | `static readonly StringName EnqueueSessionLogLine` | Cached name for the 'EnqueueSessionLogLine' method. |
| Field | `static readonly StringName EnsureSessionHeaderCapturedOnCallerThread` | Cached name for the 'EnsureSessionHeaderCapturedOnCallerThread' method. |
| Field | `static readonly StringName EvaluateFrameHitch` | Cached name for the 'EvaluateFrameHitch' method. |
| Field | `static readonly StringName FlushLogWriter` | Cached name for the 'FlushLogWriter' method. |
| Field | `static readonly StringName IsOnMainThread` | Cached name for the 'IsOnMainThread' method. |
| Field | `static readonly StringName NotifyPauseStateChanged` | Cached name for the 'NotifyPauseStateChanged' method. |
| Field | `static readonly StringName PruneOldLogs` | Cached name for the 'PruneOldLogs' method. |
| Field | `static readonly StringName ReleaseFocusSuppression` | Cached name for the 'ReleaseFocusSuppression' method. |
| Field | `static readonly StringName ReleasePauseSuppression` | Cached name for the 'ReleasePauseSuppression' method. |
| Field | `static readonly StringName Reset` | Cached name for the 'Reset' method. |
| Field | `static readonly StringName ResetEnginePeaks` | Cached name for the 'ResetEnginePeaks' method. |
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
| Field | `static readonly StringName _gcDeltaBaselineInitialized` | Cached name for the '_gcDeltaBaselineInitialized' field. |
| Field | `static readonly StringName _hasPendingStartupWarmup` | Cached name for the '_hasPendingStartupWarmup' field. |
| Field | `static readonly StringName _lastGc0Count` | Cached name for the '_lastGc0Count' field. |
| Field | `static readonly StringName _lastGc1Count` | Cached name for the '_lastGc1Count' field. |
| Field | `static readonly StringName _lastGc2Count` | Cached name for the '_lastGc2Count' field. |
| Field | `static readonly StringName _lastGcGen0Delta` | Cached name for the '_lastGcGen0Delta' field. |
| Field | `static readonly StringName _lastGcGen1Delta` | Cached name for the '_lastGcGen1Delta' field. |
| Field | `static readonly StringName _lastGcGen2Delta` | Cached name for the '_lastGcGen2Delta' field. |
| Field | `static readonly StringName _lastProcessTimestamp` | Cached name for the '_lastProcessTimestamp' field. |
| Field | `static readonly StringName _mainThreadId` | Cached name for the '_mainThreadId' field. |
| Field | `static readonly StringName _pauseSuppressionActive` | Cached name for the '_pauseSuppressionActive' field. |
| Field | `static readonly StringName _postResumeHitchSuppressionFrames` | Cached name for the '_postResumeHitchSuppressionFrames' field. |
| Field | `static readonly StringName _sceneTreePaused` | Cached name for the '_sceneTreePaused' field. |
| Field | `static readonly StringName _sessionHeaderCaptured` | Cached name for the '_sessionHeaderCaptured' field. |
| Field | `static readonly StringName _sessionId` | Cached name for the '_sessionId' field. |
| Field | `static readonly StringName _sessionLogFilePath` | Cached name for the '_sessionLogFilePath' field. |
| Field | `static readonly StringName _startupWarmupFrames` | Cached name for the '_startupWarmupFrames' field. |
| Field | `static readonly StringName _subscribed` | Cached name for the '_subscribed' field. |
| Field | `static readonly StringName _suppressOnFocusLoss` | Cached name for the '_suppressOnFocusLoss' field. |
| Field | `static readonly StringName _suppressOnPause` | Cached name for the '_suppressOnPause' field. |
| Field | `static readonly StringName _totalGcGen0` | Cached name for the '_totalGcGen0' field. |
| Field | `static readonly StringName _totalGcGen1` | Cached name for the '_totalGcGen1' field. |
| Field | `static readonly StringName _totalGcGen2` | Cached name for the '_totalGcGen2' field. |
| Field | `static readonly StringName EmitGodotWarnings` | Cached name for the 'EmitGodotWarnings' property. |
| Field | `static readonly StringName GaugeSampleIntervalSeconds` | Cached name for the 'GaugeSampleIntervalSeconds' property. |
| Field | `static readonly StringName LastGcGen0Delta` | Cached name for the 'LastGcGen0Delta' property. |
| Field | `static readonly StringName LastGcGen1Delta` | Cached name for the 'LastGcGen1Delta' property. |
| Field | `static readonly StringName LastGcGen2Delta` | Cached name for the 'LastGcGen2Delta' property. |
| Field | `static readonly StringName LatestHitchSequence` | Cached name for the 'LatestHitchSequence' property. |
| Field | `static readonly StringName LogDirectoryPath` | Cached name for the 'LogDirectoryPath' property. |
| Field | `static readonly StringName MaxBufferedWarningLines` | Cached name for the 'MaxBufferedWarningLines' property. |
| Field | `static readonly StringName MaxRetainedLogFiles` | Cached name for the 'MaxRetainedLogFiles' property. |
| Field | `static readonly StringName PostResumeHitchSuppressionFrames` | Cached name for the 'PostResumeHitchSuppressionFrames' property. |
| Field | `static readonly StringName SessionId` | Cached name for the 'SessionId' property. |
| Field | `static readonly StringName SessionLogFilePath` | Cached name for the 'SessionLogFilePath' property. |
| Field | `static readonly StringName StartupWarmupFrames` | Cached name for the 'StartupWarmupFrames' property. |
| Field | `static readonly StringName SuppressOnFocusLoss` | Cached name for the 'SuppressOnFocusLoss' property. |
| Field | `static readonly StringName SuppressOnPause` | Cached name for the 'SuppressOnPause' property. |
| Field | `static readonly StringName TotalGcGen0` | Cached name for the 'TotalGcGen0' property. |
| Field | `static readonly StringName TotalGcGen1` | Cached name for the 'TotalGcGen1' property. |
| Field | `static readonly StringName TotalGcGen2` | Cached name for the 'TotalGcGen2' property. |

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
| Method | `T GetOrCreateNode<T>(Node node, string path)` | — |
| Method | `T OfType<T>(Node? node)` | — |
| Method | `Task WaitUntilReadyAsync(Node node, CancellationToken cancellationToken)` | — |
| Method | `void DisableInput(Node node)` | — |
| Method | `void EnableInput(Node node)` | — |
| Method | `void ForEachChild<T>(Node node, Action<T> action)` | — |
| Method | `void SafeCallDeferred(Node? node, string method)` | — |
| Method | `void SetInputAsHandled(Node node)` | — |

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
| Method | `IDisposable ToDisposable(Callable callable, GodotObject.ConnectFlags? flags)` | — |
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
| Property | `bool PreserveArchitectureSynchronizationContext { get; }` | — |
| Property | `bool SyncDefaultThemeFallback { get; }` | — |
| Property | `double ReconcileFocusIntervalSeconds { get; set; }` | — |
| Property | `GodotHostLifecycle Lifecycle { get; }` | — |
| Property | `GodotUiInputBridge? UiInputBridge { get; }` | — |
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
| Method | `TDisposable RegisterOwnedDisposable<TDisposable>(TDisposable disposable)` | — |
| Method | `TNode RegisterOwnedNode<TNode>(TNode node)` | — |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Notification(int what)` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void AddScene(ISceneBehavior scene)` | Inherited documentation. |
| Method | `void ForceQuit()` | — |
| Method | `void ObserveNonFatalUiAction(Action action, string? context, Action<Exception>? onError)` | — |
| Method | `void ObserveNonFatalUiAction(Func<Task> action, string? context, Action<Exception>? onError)` | — |
| Method | `void OnApplicationFocusChanged(bool focused)` | — |
| Method | `void OnHostFailure(Exception exception)` | — |
| Method | `void OnHostProcess(double delta)` | — |
| Method | `void OnNonFatalUiActionFailed(Exception exception, string? context)` | — |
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
| Field | `static readonly StringName ReleaseOwnedNodeSafely` | Cached name for the 'ReleaseOwnedNodeSafely' method. |
| Field | `static readonly StringName ReleaseOwnedResources` | Cached name for the 'ReleaseOwnedResources' method. |
| Field | `static readonly StringName RequestQuit` | Cached name for the 'RequestQuit' method. |
| Field | `static readonly StringName TryGetSceneMountRoot` | Cached name for the 'TryGetSceneMountRoot' method. |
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
| Field | `static readonly StringName PreserveArchitectureSynchronizationContext` | Cached name for the 'PreserveArchitectureSynchronizationContext' property. |
| Field | `static readonly StringName ReconcileFocusIntervalSeconds` | Cached name for the 'ReconcileFocusIntervalSeconds' property. |
| Field | `static readonly StringName SceneMountRoot` | Cached name for the 'SceneMountRoot' property. |
| Field | `static readonly StringName SyncDefaultThemeFallback` | Cached name for the 'SyncDefaultThemeFallback' property. |
| Field | `static readonly StringName UiInputBridge` | Cached name for the 'UiInputBridge' property. |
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
| Method | `IServiceCollection AddGodotGameRuntime(IServiceCollection services, IGameDispatcher dispatcher, Action<UiRegistry, IServiceProvider> configureRoutes, IUiHost uiRoot, Func<IServiceProvider, ISceneFactory> sceneFactoryProvider, ISceneRoot sceneRoot, ISceneTransitionCurtain? curtain, bool skipAnimation, GodotRuntimeOptions? options)` | — |
| Method | `IServiceCollection AddGodotGameRuntime(IServiceCollection services, IGameDispatcher dispatcher, Action<UiRegistry, IServiceProvider> configureRoutes, IUiHost uiRoot, ISceneFactory scenes, ISceneRoot sceneRoot, ISceneTransitionCurtain? curtain, bool skipAnimation, GodotRuntimeOptions? options)` | — |
| Method | `IServiceCollection AddGodotGameRuntime(IServiceCollection services, IGameDispatcher dispatcher, UiRegistry routes, IUiHost uiRoot, ISceneFactory scenes, ISceneRoot sceneRoot, ISceneTransitionCurtain? curtain, bool skipAnimation, GodotRuntimeOptions? options)` | — |

### `GodotRuntimeOptions` {#type-gframework-godot-host-godotruntimeoptions}

`public sealed class GodotRuntimeOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotRuntimeOptions()` | — |
| Property | `bool BindSceneMountRootToGameplayPause { get; set; }` | — |
| Property | `bool PauseDuringTransition { get; set; }` | — |
| Property | `bool WireUiInputBridge { get; set; }` | — |
| Property | `GodotUiInputBridgeOptions UiInputBridge { get; set; }` | — |
| Property | `PauseGroup TransitionPauseGroup { get; set; }` | — |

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

### `IGodotUiInputBridgeAccessor` {#type-gframework-godot-host-igodotuiinputbridgeaccessor}

`public interface IGodotUiInputBridgeAccessor`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsAttached { get; }` | — |
| Property | `GodotUiInputBridge? Current { get; }` | — |

## `GFramework.Godot.Input` {#ns-gframework-godot-input}

### `ControllerGlyphFamilyChangedEventArgs` {#type-gframework-godot-input-controllerglyphfamilychangedeventargs}

`public sealed class ControllerGlyphFamilyChangedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ControllerGlyphFamilyChangedEventArgs(ControllerGlyphFamily previousFamily, ControllerGlyphFamily currentFamily, int? deviceIndex, string? deviceName)` | — |
| Property | `ControllerGlyphFamily CurrentFamily { get; }` | — |
| Property | `ControllerGlyphFamily PreviousFamily { get; }` | — |
| Property | `int? DeviceIndex { get; }` | — |
| Property | `string DeviceName { get; }` | — |

### `GodotGamepadGlyphFormatting` {#type-gframework-godot-input-godotgamepadglyphformatting}

`public static class GodotGamepadGlyphFormatting`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ControllerGlyphFamily ToGlyphFamily(GodotControllerFamily controllerFamily)` | — |
| Method | `string FormatBinding(InputBindingDescriptor? binding, ControllerGlyphFamily family, bool compact, string unboundText)` | — |
| Method | `string FormatJoyAxis(JoyAxis axis, float direction, ControllerGlyphFamily family)` | — |
| Method | `string FormatJoyButton(JoyButton button, ControllerGlyphFamily family, bool compact, string unboundText)` | — |

### `GodotGamepadInputHelper` {#type-gframework-godot-input-godotgamepadinputhelper}

`public sealed class GodotGamepadInputHelper`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotGamepadInputHelper(int maxPads, float stickDeadzone, float stickExponent, float triggerPressThreshold, float triggerReleaseThreshold)` | — |
| Property | `bool IsLeftTriggerPressed { get; }` | — |
| Property | `bool IsRightTriggerPressed { get; }` | — |
| Property | `int MaxPads { get; }` | — |
| Method | `bool IsJoyButtonHeld(JoyButton button)` | — |
| Method | `bool IsJoyButtonHeld(JoyButton button, out int activeDevice)` | — |
| Method | `float ReadStrongestPositiveAxis(JoyAxis axis)` | — |
| Method | `TriggerHysteresisResult PollLeftTrigger()` | — |
| Method | `TriggerHysteresisResult PollRightTrigger()` | — |
| Method | `Vector2 ReadStrongestStick(JoyAxis xAxis, JoyAxis yAxis)` | — |
| Method | `Vector2 ReadStrongestStick(out int activeDevice, JoyAxis xAxis, JoyAxis yAxis)` | — |
| Method | `Vector2I ReadStrongestStickOctant(JoyAxis xAxis, JoyAxis yAxis)` | — |
| Method | `void ResetTriggerStates()` | — |
| Field | `const int DefaultMaxPads` | — |
| Field | `const int MaxSupportedPads` | — |

### `GodotImeKeyHelper` {#type-gframework-godot-input-godotimekeyhelper}

`public static class GodotImeKeyHelper`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool IsPrintableUnicode(long unicode)` | — |
| Method | `bool IsTextInputOrImeActive(Viewport? viewport)` | — |
| Method | `bool MatchesKey(InputEventKey keyEvent, Key expected)` | — |
| Method | `bool MatchesKey(Key keycode, Key physicalKeycode, Key expected, Key keyLabel)` | — |
| Method | `bool ShouldIgnoreShortcut(Key key, bool isEcho, bool hasCtrlOrAltOrMeta, bool isTextInputFocused, bool isImeComposing)` | — |
| Method | `bool TryDeactivateWindowIme()` | — |
| Method | `bool TryDeactivateWindowIme(int windowId)` | — |
| Method | `bool TryGetDigitRowNumber(InputEventKey keyEvent, out int digit)` | — |
| Method | `bool TryGetDigitRowNumber(Key keycode, Key physicalKeycode, out int digit, long unicode, Key keyLabel)` | — |
| Method | `Key ResolveEffectiveKey(InputEventKey keyEvent)` | — |
| Method | `Key ResolveEffectiveKey(Key keycode, Key physicalKeycode, Key keyLabel)` | — |
| Method | `void SanitizeGameplayInputAndFocus(Node? context, IReadOnlyList<StringName>? actionsToRelease)` | — |

### `GodotInputActionLabelCache` {#type-gframework-godot-input-godotinputactionlabelcache}

`public sealed class GodotInputActionLabelCache`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputActionLabelCache(IInputBindingStore store, Func<InputBindingDescriptor, string>? formatter)` | — |
| Constructor | `GodotInputActionLabelCache(IInputBindingStore store, ILocalizationService? localization, Func<InputBindingDescriptor, string>? formatter, Func<Key, ILocalizationService?, string>? localizedKeyFormatter)` | — |
| Property | `int CachedCount { get; }` | — |
| Property | `long CacheVersion { get; }` | — |
| Method | `IReadOnlyList<string> GetAllLabels(string actionName)` | — |
| Method | `string GetPrimaryLabel(string actionName, InputDeviceKind preferredDevice, ControllerGlyphFamily family, bool compact, string unboundFallback)` | — |
| Method | `string GetPrimaryLabel(string actionName, string unboundFallback)` | — |
| Method | `string SubstituteActionTokens(string? template, Func<string, string> labelResolver)` | — |
| Method | `string SubstituteActionTokens(string? template, InputDeviceKind preferredDevice, ControllerGlyphFamily family, bool compact, string unboundFallback)` | — |
| Method | `string SubstituteActionTokens(string? template, string unboundFallback)` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void Invalidate()` | — |
| Event | `event EventHandler? Invalidated` | — |

### `GodotInputBindingStore` {#type-gframework-godot-input-godotinputbindingstore}

`public sealed class GodotInputBindingStore`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputBindingStore()` | — |
| Constructor | `GodotInputBindingStore(InputRebindOptions? options)` | — |
| Property | `ControllerGlyphFamily ActiveControllerFamily { get; }` | — |
| Property | `GodotInputDeviceHysteresisTracker DeviceHysteresisTracker { get; }` | — |
| Property | `InputDeviceContext CurrentDevice { get; }` | Inherited documentation. |
| Property | `InputRebindOptions? RebindOptions { get; }` | — |
| Method | `bool TryGetKey(InputBindingDescriptor? binding, out Key key)` | — |
| Method | `bool TryGetLogicalKey(InputBindingDescriptor? binding, out Key key)` | — |
| Method | `bool TryGetMouseButton(InputBindingDescriptor? binding, out MouseButton button)` | — |
| Method | `bool TryGetPhysicalKey(InputBindingDescriptor? binding, out Key key)` | — |
| Method | `bool TryGetPhysicalKey(InputBindingDescriptor? binding, out Key key, out KeyLocation location)` | — |
| Method | `bool UpdateDeviceFromInputWithHysteresis(InputEvent inputEvent)` | — |
| Method | `IDisposable AttachJoyConnectionChanged()` | — |
| Method | `InputActionBinding GetBindings(string actionName)` | Inherited documentation. |
| Method | `InputBindingDescriptor LogicalKey(Key key)` | — |
| Method | `InputBindingDescriptor MouseButton(MouseButton button)` | — |
| Method | `InputBindingDescriptor PhysicalKey(Key key, KeyLocation location)` | — |
| Method | `InputBindingDraft CreateDraft()` | — |
| Method | `InputBindingSnapshot ExportSnapshot()` | Inherited documentation. |
| Method | `InputEventKey? CreatePhysicalFallbackEvent(InputBindingDescriptor binding)` | — |
| Method | `InputRebindResult RebindWithConflictSwap(string actionName, InputBindingDescriptor binding, int slotIndex, bool swapIfTaken)` | — |
| Method | `InputRebindResult TrySetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | Inherited documentation. |
| Method | `int EnsurePhysicalKeyFallbacks()` | — |
| Method | `IReadOnlyDictionary<string, InputBindingDescriptor> ExportOverrides()` | Inherited documentation. |
| Method | `IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> ExportAllSlotOverrides()` | — |
| Method | `void ApplyAllSlotOverrides(IReadOnlyDictionary<string, IReadOnlyList<InputBindingDescriptor>> slotOverrides)` | — |
| Method | `void ApplyDraft(InputBindingDraft draft)` | — |
| Method | `void ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)` | Inherited documentation. |
| Method | `void ImportSnapshot(InputBindingSnapshot snapshot)` | Inherited documentation. |
| Method | `void MergeSnapshot(InputBindingSnapshot snapshot)` | Inherited documentation. |
| Method | `void NotifyJoyConnectionChanged(long device, bool connected, string? joyName, string? joyGuid)` | — |
| Method | `void ResetAction(string actionName)` | Inherited documentation. |
| Method | `void ResetAll()` | Inherited documentation. |
| Method | `void SetPrimaryBinding(string actionName, InputBindingDescriptor binding, bool swapIfTaken)` | Inherited documentation. |
| Method | `void UpdateDeviceFromInput(InputEvent inputEvent)` | — |
| Event | `event EventHandler<ControllerGlyphFamilyChangedEventArgs>? ControllerFamilyChanged` | — |
| Event | `event EventHandler<InputDeviceChangedEventArgs>? DeviceChanged` | — |
| Event | `event EventHandler? BindingsChanged` | Inherited documentation. |

### `GodotInputDeviceHysteresisTracker` {#type-gframework-godot-input-godotinputdevicehysteresistracker}

`public sealed class GodotInputDeviceHysteresisTracker`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputDeviceHysteresisTracker(GodotInputDeviceSwitchOptions? options)` | — |
| Property | `ControllerGlyphFamily ActiveControllerFamily { get; }` | — |
| Property | `GodotInputDeviceSwitchOptions Options { get; }` | — |
| Property | `InputDeviceContext CurrentDevice { get; }` | Inherited documentation. |
| Method | `bool ProcessGamepadAxisMotion(int device, float axisValue, string? joyName, string? joyGuid)` | — |
| Method | `bool ProcessGamepadButtonInput(int device, string? joyName, string? joyGuid)` | — |
| Method | `bool ProcessInputEvent(InputEvent inputEvent)` | — |
| Method | `bool ProcessKeyboardOrMouseButtonInput()` | — |
| Method | `bool ProcessMouseMotion(float relativeX, float relativeY)` | — |
| Method | `bool TryGetConnectedControllerFamily(int device, out ControllerGlyphFamily family)` | — |
| Method | `IDisposable AttachJoyConnectionChanged()` | — |
| Method | `void HandleJoyConnectionChanged(long device, bool connected, string? joyName, string? joyGuid)` | — |
| Event | `event EventHandler<ControllerGlyphFamilyChangedEventArgs>? ControllerFamilyChanged` | — |
| Event | `event EventHandler<InputDeviceChangedEventArgs>? DeviceChanged` | — |

### `GodotInputDeviceSwitchOptions` {#type-gframework-godot-input-godotinputdeviceswitchoptions}

`public sealed class GodotInputDeviceSwitchOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputDeviceSwitchOptions()` | — |
| Property | `float GamepadAxisThreshold { get; init; }` | — |
| Property | `float MouseMotionDistanceSquared { get; init; }` | — |
| Field | `const float DefaultGamepadAxisThreshold` | — |
| Field | `const float DefaultMouseMotionDistanceSquared` | — |

### `GodotInputPromptFormatter` {#type-gframework-godot-input-godotinputpromptformatter}

`public sealed class GodotInputPromptFormatter`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputPromptFormatter(GodotInputBindingStore bindingStore, InputPromptTokenExpander? expander, bool compact, string unboundText)` | — |
| Constructor | `GodotInputPromptFormatter(IInputBindingStore bindingStore, IInputDeviceTracker? deviceTracker, InputPromptTokenExpander? expander, bool compact, string unboundText)` | — |
| Constructor | `GodotInputPromptFormatter(IInputDeviceTracker? deviceTracker, InputPromptTokenExpander? expander, bool compact, string unboundText)` | — |
| Property | `bool Compact { get; }` | — |
| Property | `InputPromptTokenExpander Expander { get; }` | — |
| Property | `string UnboundText { get; }` | — |
| Method | `string ExpandPrompt(string? template, InputDeviceContext? deviceContext, ControllerGlyphFamily? family)` | — |
| Method | `string ExpandPrompt(string? template, InputDeviceKind? deviceKind, ControllerGlyphFamily? family)` | — |
| Method | `string FormatAction(string actionName, InputDeviceKind? deviceKind, ControllerGlyphFamily? family)` | — |
| Method | `string FormatBinding(InputBindingDescriptor? binding, ControllerGlyphFamily family, bool compact, string unboundText)` | — |
| Method | `string FormatInputEvent(InputEvent? inputEvent, ControllerGlyphFamily family, bool compact, string unboundText)` | — |

### `GodotInputRebindOptions` {#type-gframework-godot-input-godotinputrebindoptions}

`public sealed class GodotInputRebindOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputRebindOptions()` | — |
| Property | `bool AppendPhysicalKeyFallbackForLogicalKeys { get; init; }` | — |

### `GodotKeyFormatting` {#type-gframework-godot-input-godotkeyformatting}

`public static class GodotKeyFormatting`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool IsModifierKey(Key key)` | — |
| Method | `bool IsStandardSystemKey(Key key)` | — |
| Method | `string FormatKey(Key key, string unboundText)` | — |
| Method | `string FormatKeyCombo(Key key, KeyModifierMask modifiers, string unboundText)` | — |
| Method | `string FormatKeyComboCompact(Key key, KeyModifierMask modifiers, string unboundText)` | — |
| Method | `string FormatKeyCompact(Key key, string unboundText)` | — |
| Method | `string FormatMouseButton(MouseButton button, string unboundText)` | — |
| Method | `string FormatMouseButtonCompact(MouseButton button, string unboundText)` | — |

### `InputBindingStoreExportExtensions` {#type-gframework-godot-input-inputbindingstoreexportextensions}

`public static class InputBindingStoreExportExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `string ExportSanitizedJson(IInputBindingStore store, bool indented, IReadOnlySet<string>? allowedActions)` | — |
| Method | `string ExportSanitizedJson(InputBindingSnapshot snapshot, bool indented, IReadOnlySet<string>? allowedActions)` | — |

### `InputDeviceChangedEventArgs` {#type-gframework-godot-input-inputdevicechangedeventargs}

`public sealed class InputDeviceChangedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputDeviceChangedEventArgs(InputDeviceContext device)` | — |
| Property | `InputDeviceContext Device { get; }` | — |

### `ScopedInputBindingsApplicator` {#type-gframework-godot-input-scopedinputbindingsapplicator}

`public sealed class ScopedInputBindingsApplicator`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ScopedInputBindingsApplicator(IInputBindingStore store, ScopedInputBindingsApplicatorOptions? options)` | — |
| Property | `IInputBindingStore Store { get; }` | — |
| Method | `bool IsActionInScope(string? actionName)` | — |
| Method | `int ApplyOverrides(IReadOnlyDictionary<string, InputBindingDescriptor> overrides)` | — |
| Method | `int MergeSnapshot(InputBindingSnapshot snapshot)` | — |
| Method | `int ResetScopedActions()` | — |

### `ScopedInputBindingsApplicatorOptions` {#type-gframework-godot-input-scopedinputbindingsapplicatoroptions}

`public sealed class ScopedInputBindingsApplicatorOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ScopedInputBindingsApplicatorOptions()` | — |
| Property | `IReadOnlyCollection<string> ProtectedActionPrefixes { get; init; }` | — |
| Property | `IReadOnlyCollection<string>? AllowedActions { get; init; }` | — |
| Property | `IReadOnlyCollection<string>? ProtectedActions { get; init; }` | — |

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
| Property | `int ActiveBindingCount { get; }` | — |
| Property | `int BindingCount { get; }` | — |
| Method | `bool Unbind(object target)` | — |
| Method | `int RefreshAll()` | — |
| Method | `void BindButton(Button button, Func<LocalizedMessage> messageProvider)` | — |
| Method | `void BindButton(Button button, Func<string> textProvider)` | — |
| Method | `void BindButton(Button button, string key, Func<object?[]>? argumentsProvider)` | — |
| Method | `void BindControl(Control control, Func<LocalizedMessage> messageProvider)` | — |
| Method | `void BindControl(Control control, Func<string> textProvider)` | — |
| Method | `void BindControl(Control control, string key, Func<object?[]>? argumentsProvider)` | — |
| Method | `void BindCustom(object target, Func<string> textProvider, Action<string> applyText, Func<bool>? isAlive)` | — |
| Method | `void BindCustom(object target, string key, Action<string> applyText, Func<object?[]>? argumentsProvider, Func<bool>? isAlive)` | — |
| Method | `void BindLabel(Label label, Func<LocalizedMessage> messageProvider)` | — |
| Method | `void BindLabel(Label label, Func<string> textProvider)` | — |
| Method | `void BindLabel(Label label, string key, Func<object?[]>? argumentsProvider)` | — |
| Method | `void BindMessage(object target, Func<LocalizedMessage> messageProvider, Action<string> applyText, Func<bool>? isAlive)` | — |
| Method | `void BindRichTextLabel(RichTextLabel label, Func<LocalizedMessage> messageProvider)` | — |
| Method | `void BindRichTextLabel(RichTextLabel label, Func<string> textProvider)` | — |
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
| Method | `Viewport.Msaa ResolveSafeMsaa2D(Viewport.Msaa requested, string? renderingMethod, bool isHeadless)` | — |
| Method | `Viewport.Msaa ResolveSafeMsaa3D(Viewport.Msaa requested, string? renderingMethod, bool isHeadless)` | — |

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
| Method | `void StartInstanced2DPrewarm(IEnumerable<GodotShaderPrewarmer.PrewarmInstanced2DEntry> entries, int framesPerMaterial)` | — |
| Method | `void StartInstanced2DPrewarm(IEnumerable<Material> materials, int framesPerMaterial)` | — |
| Method | `void StartMesh3DPrewarm(IEnumerable<GodotShaderPrewarmer.PrewarmMesh3DEntry> entries, int framesPerMaterial)` | — |
| Method | `void StartMesh3DPrewarm(IEnumerable<Material> materials, int framesPerMaterial)` | — |
| Method | `void StartParticlePrewarm(IEnumerable<Material> processMaterials, int framesPerMaterial)` | — |
| Method | `void StartParticlePrewarm(IEnumerable<ShaderPrewarmParticleEntry> particleEntries, int framesPerMaterial)` | — |
| Method | `void StartPrewarm(IEnumerable<Material> materials, int framesPerMaterial)` | — |
| Method | `void StartPrewarm(IEnumerable<Material>? materials, IEnumerable<ShaderPrewarmParticleEntry>? particleEntries, IEnumerable<GodotShaderPrewarmer.PrewarmInstanced2DEntry>? instanced2DEntries, IEnumerable<GodotShaderPrewarmer.PrewarmMesh3DEntry>? mesh3DEntries, int framesPerMaterial)` | — |
| Method | `void StartPrewarm(IEnumerable<Material>? materials, IEnumerable<ShaderPrewarmParticleEntry>? particleEntries, int framesPerMaterial)` | — |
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
| Field | `static readonly StringName ApplyCurrentWorkItem` | Cached name for the 'ApplyCurrentWorkItem' method. |
| Field | `static readonly StringName AttachInstanced2DDeferred` | Cached name for the 'AttachInstanced2DDeferred' method. |
| Field | `static readonly StringName AttachMesh3DDeferred` | Cached name for the 'AttachMesh3DDeferred' method. |
| Field | `static readonly StringName AttachParticlesDeferred` | Cached name for the 'AttachParticlesDeferred' method. |
| Field | `static readonly StringName AttachQuadDeferred` | Cached name for the 'AttachQuadDeferred' method. |
| Field | `static readonly StringName CompleteEmptyPrewarm` | Cached name for the 'CompleteEmptyPrewarm' method. |
| Field | `static readonly StringName ComputeTotalPrewarmCount` | Cached name for the 'ComputeTotalPrewarmCount' method. |
| Field | `static readonly StringName CreateSingleInstanceMultiMesh2D` | Cached name for the 'CreateSingleInstanceMultiMesh2D' method. |
| Field | `static readonly StringName DisposeTemporaryInstanced2D` | Cached name for the 'DisposeTemporaryInstanced2D' method. |
| Field | `static readonly StringName DisposeTemporaryMesh3D` | Cached name for the 'DisposeTemporaryMesh3D' method. |
| Field | `static readonly StringName DisposeTemporaryNodes` | Cached name for the 'DisposeTemporaryNodes' method. |
| Field | `static readonly StringName DisposeTemporaryParticles` | Cached name for the 'DisposeTemporaryParticles' method. |
| Field | `static readonly StringName DisposeTemporaryQuad` | Cached name for the 'DisposeTemporaryQuad' method. |
| Field | `static readonly StringName EnsureDefaultInstanced2DMesh` | Cached name for the 'EnsureDefaultInstanced2DMesh' method. |
| Field | `static readonly StringName EnsureDefaultMesh3D` | Cached name for the 'EnsureDefaultMesh3D' method. |
| Field | `static readonly StringName EnsurePostDrawSubscribed` | Cached name for the 'EnsurePostDrawSubscribed' method. |
| Field | `static readonly StringName EnsureQuadAndApplyMaterial` | Cached name for the 'EnsureQuadAndApplyMaterial' method. |
| Field | `static readonly StringName EvaluateDeferredAttach` | Cached name for the 'EvaluateDeferredAttach' method. |
| Field | `static readonly StringName HandleFramePostDrawOnMainThread` | Cached name for the 'HandleFramePostDrawOnMainThread' method. |
| Field | `static readonly StringName HideInstanced2D` | Cached name for the 'HideInstanced2D' method. |
| Field | `static readonly StringName HideMesh3D` | Cached name for the 'HideMesh3D' method. |
| Field | `static readonly StringName HideParticles` | Cached name for the 'HideParticles' method. |
| Field | `static readonly StringName HideQuad` | Cached name for the 'HideQuad' method. |
| Field | `static readonly StringName HideTemporaryNodes` | Cached name for the 'HideTemporaryNodes' method. |
| Field | `static readonly StringName IsActivePrewarmHostReady` | Cached name for the 'IsActivePrewarmHostReady' method. |
| Field | `static readonly StringName OnFramePostDraw` | Cached name for the 'OnFramePostDraw' method. |
| Field | `static readonly StringName ReleaseTemporaryNode` | Cached name for the 'ReleaseTemporaryNode' method. |
| Field | `static readonly StringName ResetScheduledAttachGenerations` | Cached name for the 'ResetScheduledAttachGenerations' method. |
| Field | `static readonly StringName ResolveItemKindForIndex` | Cached name for the 'ResolveItemKindForIndex' method. |
| Field | `static readonly StringName ShouldProcessDeferredStep` | Cached name for the 'ShouldProcessDeferredStep' method. |
| Field | `static readonly StringName ShouldScheduleQuadAttach` | Cached name for the 'ShouldScheduleQuadAttach' method. |
| Field | `static readonly StringName StopPrewarmSubscription` | Cached name for the 'StopPrewarmSubscription' method. |

### `GodotShaderPrewarmer.PrewarmInstanced2DEntry` {#type-gframework-godot-rendering-godotshaderprewarmer-prewarminstanced2dentry}

`public sealed class GodotShaderPrewarmer.PrewarmInstanced2DEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PrewarmInstanced2DEntry(Material Material, Texture2D? Texture, Mesh? Mesh)` | — |
| Property | `Material Material { get; init; }` | — |
| Property | `Mesh? Mesh { get; init; }` | — |
| Property | `Texture2D? Texture { get; init; }` | — |

### `GodotShaderPrewarmer.PrewarmMesh3DEntry` {#type-gframework-godot-rendering-godotshaderprewarmer-prewarmmesh3dentry}

`public sealed class GodotShaderPrewarmer.PrewarmMesh3DEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PrewarmMesh3DEntry(Material Material, Mesh? Mesh)` | — |
| Property | `Material Material { get; init; }` | — |
| Property | `Mesh? Mesh { get; init; }` | — |

### `GodotShaderPrewarmer.PropertyName` {#type-gframework-godot-rendering-godotshaderprewarmer-propertyname}

`public class GodotShaderPrewarmer.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _currentIndex` | Cached name for the '_currentIndex' field. |
| Field | `static readonly StringName _defaultInstanced2DMesh` | Cached name for the '_defaultInstanced2DMesh' field. |
| Field | `static readonly StringName _defaultMesh3D` | Cached name for the '_defaultMesh3D' field. |
| Field | `static readonly StringName _framesOnCurrent` | Cached name for the '_framesOnCurrent' field. |
| Field | `static readonly StringName _framesPerMaterial` | Cached name for the '_framesPerMaterial' field. |
| Field | `static readonly StringName _generation` | Cached name for the '_generation' field. |
| Field | `static readonly StringName _instanced2D` | Cached name for the '_instanced2D' field. |
| Field | `static readonly StringName _mesh3DCamera` | Cached name for the '_mesh3DCamera' field. |
| Field | `static readonly StringName _mesh3DInstance` | Cached name for the '_mesh3DInstance' field. |
| Field | `static readonly StringName _mesh3DViewport` | Cached name for the '_mesh3DViewport' field. |
| Field | `static readonly StringName _particles` | Cached name for the '_particles' field. |
| Field | `static readonly StringName _postDrawQueued` | Cached name for the '_postDrawQueued' field. |
| Field | `static readonly StringName _quad` | Cached name for the '_quad' field. |
| Field | `static readonly StringName _running` | Cached name for the '_running' field. |
| Field | `static readonly StringName _scheduledAttachGeneration` | Cached name for the '_scheduledAttachGeneration' field. |
| Field | `static readonly StringName _scheduledInstanced2DAttachGeneration` | Cached name for the '_scheduledInstanced2DAttachGeneration' field. |
| Field | `static readonly StringName _scheduledMesh3DAttachGeneration` | Cached name for the '_scheduledMesh3DAttachGeneration' field. |
| Field | `static readonly StringName _scheduledParticleAttachGeneration` | Cached name for the '_scheduledParticleAttachGeneration' field. |
| Field | `static readonly StringName _subscribedPostDraw` | Cached name for the '_subscribedPostDraw' field. |
| Field | `static readonly StringName _totalCount` | Cached name for the '_totalCount' field. |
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
| Method | `void Sync(Control host, SubViewport? viewport, int minPixels, int maxPixels, Viewport.Msaa? requestedMsaa2D, Viewport.Msaa? requestedMsaa3D)` | — |

### `ShaderPrewarmParticleEntry` {#type-gframework-godot-rendering-shaderprewarmparticleentry}

`public sealed class ShaderPrewarmParticleEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ShaderPrewarmParticleEntry(Material ProcessMaterial, Material? CanvasMaterial, Texture2D? Texture)` | — |
| Property | `Material ProcessMaterial { get; init; }` | — |
| Property | `Material? CanvasMaterial { get; init; }` | — |
| Property | `Texture2D? Texture { get; init; }` | — |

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
| Constructor | `SubViewportBakeGate(int requiredFrames, int stallWatchdogFrames, bool isHeadless, Func<RenderingServer.ViewportUpdateMode>? updateModeProbe)` | — |
| Constructor | `SubViewportBakeGate(int requiredFrames, int stallWatchdogFrames, int maxStallRetries, bool isHeadless, Func<RenderingServer.ViewportUpdateMode>? updateModeProbe)` | — |
| Property | `bool HasReadyTexture { get; }` | — |
| Property | `bool IsHeadless { get; set; }` | — |
| Property | `bool IsInsideDraw { get; }` | — |
| Property | `bool IsReady { get; }` | — |
| Property | `bool ShouldRenderThisFrame { get; }` | — |
| Property | `bool WasCompletedByWatchdog { get; }` | — |
| Property | `int CompletedCanvasDraws { get; }` | — |
| Property | `int ExpectedCanvasDraws { get; }` | — |
| Property | `int MaxStallRetries { get; }` | — |
| Property | `int RemainingFrames { get; }` | — |
| Property | `int StallFramesElapsed { get; }` | — |
| Property | `int StallRetriesUsed { get; }` | — |
| Property | `int StallWatchdogFrames { get; }` | — |
| Property | `long BakeSerial { get; }` | — |
| Property | `long ReadySerial { get; }` | — |
| Property | `long RearmRetryCount { get; }` | — |
| Property | `long WatchdogFallbackCount { get; }` | — |
| Property | `SubViewportBakeState State { get; }` | — |
| Property | `ulong? DrawSubmittedFrame { get; }` | — |
| Method | `bool MarkDrawSubmitted()` | — |
| Method | `bool MarkDrawSubmitted(ulong submittedFrame)` | — |
| Method | `bool NotifyCanvasDrawn(ulong? currentFrame)` | — |
| Method | `bool OnFrameRendered()` | — |
| Method | `bool PollReadiness(Func<RenderingServer.ViewportUpdateMode>? probeOverride)` | — |
| Method | `bool PollReadiness(Func<RenderingServer.ViewportUpdateMode>? probeOverride, ulong? currentFrame, Action? onRearm)` | — |
| Method | `bool PollViewportReadiness(SubViewport viewport)` | — |
| Method | `bool TryBeginDraw(out SubViewportBakeGate.DrawScope scope)` | — |
| Method | `long BeginBake(int expectedCanvasDraws, int? framesOverride, bool requireCanvasNotification)` | — |
| Method | `long RequestBakeWithSerial(int? framesOverride)` | — |
| Method | `SubViewportBakeGate.DrawScope EnterDrawScope()` | — |
| Method | `void ApplyTo(SubViewport viewport)` | — |
| Method | `void RequestBake(int? framesOverride)` | — |
| Method | `void Reset()` | — |
| Field | `const int DefaultStallWatchdogFrames` | — |

### `SubViewportBakeGate.DrawScope` {#type-gframework-godot-rendering-subviewportbakegate-drawscope}

`public readonly struct SubViewportBakeGate.DrawScope`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool Entered { get; }` | — |
| Method | `void Dispose()` | — |

### `SubViewportBakeState` {#type-gframework-godot-rendering-subviewportbakestate}

`public enum SubViewportBakeState`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `DrawSubmitted` | — |
| Field | `Idle` | — |
| Field | `PendingDraw` | — |
| Field | `Ready` | — |

### `ThrottledSubViewportController` {#type-gframework-godot-rendering-throttledsubviewportcontroller}

`public sealed class ThrottledSubViewportController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ThrottledSubViewportController(double targetFps)` | — |
| Constructor | `ThrottledSubViewportController(double targetFps, int warmupFrames)` | — |
| Property | `bool HasPendingOneShotRefresh { get; }` | — |
| Property | `bool IsCountedActive { get; }` | — |
| Property | `bool IsPaused { get; set; }` | — |
| Property | `bool ToggleChildrenProcessModeWhenIdle { get; set; }` | — |
| Property | `double TargetIntervalSeconds { get; }` | — |
| Property | `int ActiveViewportCount { get; }` | — |
| Property | `int WarmupFramesRemaining { get; }` | — |
| Property | `Node.ProcessModeEnum ActiveChildProcessMode { get; set; }` | — |
| Property | `Node.ProcessModeEnum? LastAppliedChildProcessMode { get; }` | — |
| Method | `bool Step(double deltaSeconds)` | — |
| Method | `bool UpdateViewport(SubViewport viewport, double deltaSeconds)` | — |
| Method | `Node.ProcessModeEnum ResolveChildProcessMode(bool shouldRender, bool isPaused, bool toggleChildrenWhenIdle, Node.ProcessModeEnum activeMode)` | — |
| Method | `void Dispose()` | — |
| Method | `void MarkDirty()` | — |
| Method | `void RequestOneShotRefresh()` | — |
| Method | `void RequestWarmup(int frames)` | — |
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

### `GodotFadeTransitionCurtain` {#type-gframework-godot-scene-godotfadetransitioncurtain}

`public class GodotFadeTransitionCurtain`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotFadeTransitionCurtain()` | — |
| Constructor | `GodotFadeTransitionCurtain(Color fadeColor, double closeDurationSeconds, double openDurationSeconds, int overlayLayer, bool useReducedMotion)` | — |
| Property | `bool ReducedMotion { get; }` | Inherited documentation. |
| Property | `bool UseReducedMotion { get; set; }` | — |
| Property | `Color FadeColor { get; set; }` | — |
| Property | `ColorRect? BackdropRect { get; }` | — |
| Property | `Control Curtain { get; }` | Inherited documentation. |
| Property | `double CloseDurationSeconds { get; set; }` | — |
| Property | `double CloseSeconds { get; }` | Inherited documentation. |
| Property | `double OpenDurationSeconds { get; set; }` | — |
| Property | `double OpenSeconds { get; }` | Inherited documentation. |
| Property | `int OverlayLayer { get; set; }` | — |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SetProgress(float progress)` | Inherited documentation. |
| Field | `const double DefaultCloseDurationSeconds` | — |
| Field | `const double DefaultOpenDurationSeconds` | — |
| Field | `const int DefaultOverlayLayer` | — |

### `GodotFadeTransitionCurtain.GodotInternal` {#type-gframework-godot-scene-godotfadetransitioncurtain-godotinternal}

`protected static class GodotFadeTransitionCurtain.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotFadeTransitionCurtain.MethodName` {#type-gframework-godot-scene-godotfadetransitioncurtain-methodname}

`public class GodotFadeTransitionCurtain.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName ComputeBackdropModulate` | Cached name for the 'ComputeBackdropModulate' method. |
| Field | `static readonly StringName ComputeEffectiveAlpha` | Cached name for the 'ComputeEffectiveAlpha' method. |
| Field | `static readonly StringName EnsureBackdrop` | Cached name for the 'EnsureBackdrop' method. |
| Field | `static readonly StringName NormalizeDurationSeconds` | Cached name for the 'NormalizeDurationSeconds' method. |
| Field | `static readonly StringName NormalizeOverlayLayer` | Cached name for the 'NormalizeOverlayLayer' method. |
| Field | `static readonly StringName SetProgress` | Cached name for the 'SetProgress' method. |
| Field | `static readonly StringName SyncBackdropColor` | Cached name for the 'SyncBackdropColor' method. |

### `GodotFadeTransitionCurtain.PropertyName` {#type-gframework-godot-scene-godotfadetransitioncurtain-propertyname}

`public class GodotFadeTransitionCurtain.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _backdrop` | Cached name for the '_backdrop' field. |
| Field | `static readonly StringName _closeDurationSeconds` | Cached name for the '_closeDurationSeconds' field. |
| Field | `static readonly StringName _currentProgress` | Cached name for the '_currentProgress' field. |
| Field | `static readonly StringName _fadeColor` | Cached name for the '_fadeColor' field. |
| Field | `static readonly StringName _openDurationSeconds` | Cached name for the '_openDurationSeconds' field. |
| Field | `static readonly StringName _overlayLayer` | Cached name for the '_overlayLayer' field. |
| Field | `static readonly StringName BackdropRect` | Cached name for the 'BackdropRect' property. |
| Field | `static readonly StringName CloseDurationSeconds` | Cached name for the 'CloseDurationSeconds' property. |
| Field | `static readonly StringName CloseSeconds` | Cached name for the 'CloseSeconds' property. |
| Field | `static readonly StringName Curtain` | Cached name for the 'Curtain' property. |
| Field | `static readonly StringName FadeColor` | Cached name for the 'FadeColor' property. |
| Field | `static readonly StringName OpenDurationSeconds` | Cached name for the 'OpenDurationSeconds' property. |
| Field | `static readonly StringName OpenSeconds` | Cached name for the 'OpenSeconds' property. |
| Field | `static readonly StringName OverlayLayer` | Cached name for the 'OverlayLayer' property. |
| Field | `static readonly StringName ReducedMotion` | Cached name for the 'ReducedMotion' property. |
| Field | `static readonly StringName UseReducedMotion` | Cached name for the 'UseReducedMotion' property. |

### `GodotFadeTransitionCurtain.SignalName` {#type-gframework-godot-scene-godotfadetransitioncurtain-signalname}

`public class GodotFadeTransitionCurtain.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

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

### `GodotSceneLoadingProgress` {#type-gframework-godot-scene-godotsceneloadingprogress}

`public sealed class GodotSceneLoadingProgress`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSceneLoadingProgress(string SceneKey, string ResourcePath, float Progress, string? Message, bool IsCompleted, GodotThreadedLoadStatus Status)` | — |
| Property | `bool IsCompleted { get; init; }` | — |
| Property | `float Progress { get; init; }` | — |
| Property | `GodotThreadedLoadStatus Status { get; init; }` | — |
| Property | `string ResourcePath { get; init; }` | — |
| Property | `string SceneKey { get; init; }` | — |
| Property | `string? Message { get; init; }` | — |

### `GodotSceneRegistry` {#type-gframework-godot-scene-godotsceneregistry}

`public class GodotSceneRegistry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSceneRegistry()` | — |
| Method | `bool Unregister(string key)` | — |
| Method | `GodotSceneRegistry RegisterGodotScene<TNode>(string sceneKey, PackedScene scene, Action<TNode>? bind)` | — |
| Method | `IRegistry<string, PackedScene> Registry(string key, PackedScene value)` | Inherited documentation. |
| Method | `Task<GodotSceneRegistry> RegisterGodotSceneAsync(string sceneKey, string resourcePath, GodotThreadedResourceLoader? loader, IProgress<ISceneLoadingProgress>? progress, bool useSubThreads, ResourceLoader.CacheMode cacheMode, CancellationToken cancellationToken)` | — |
| Method | `Task<GodotSceneRegistry> RegisterGodotSceneAsync<TNode>(string sceneKey, string resourcePath, GodotThreadedResourceLoader? loader, Action<TNode>? bind, IProgress<ISceneLoadingProgress>? progress, bool useSubThreads, ResourceLoader.CacheMode cacheMode, CancellationToken cancellationToken)` | — |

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
| Field | `static readonly StringName ComputeUnscaledDeltaSeconds` | Cached name for the 'ComputeUnscaledDeltaSeconds' method. |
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
| Property | `bool IsSuspendedForModal { get; }` | — |
| Method | `Task PlayAsync(IReadOnlyList<GodotSplashSlide> slides, SplashPlaybackOptions? options, Action? onRevealStarting, CancellationToken cancellationToken)` | — |
| Method | `Task SuspendForModalAsync(Func<Task> modalAction, CancellationToken cancellationToken)` | — |
| Method | `Task<TResult> SuspendForModalAsync<TResult>(Func<Task<TResult>> modalAction, CancellationToken cancellationToken)` | — |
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
| Field | `static readonly StringName IsSuspendedForModal` | Cached name for the 'IsSuspendedForModal' property. |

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

### `TechStackSplashCanvas` {#type-gframework-godot-scene-techstacksplashcanvas}

`public class TechStackSplashCanvas`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TechStackSplashCanvas()` | — |
| Constructor | `TechStackSplashCanvas(Texture2D? engineIcon, Texture2D? frameworkIcon, string poweredByText, string engineText, string frameworkText, TechStackSplashOptions? options)` | — |
| Property | `string EngineText { get; }` | — |
| Property | `string FrameworkText { get; }` | — |
| Property | `string PoweredByText { get; }` | — |
| Property | `TechStackSplashOptions Options { get; }` | — |
| Method | `float ComputeEntranceOffsetY(SplashSlideProgress progress, float scale)` | — |
| Method | `float ComputeLayoutScale(Vector2 canvasSize)` | — |
| Method | `GodotSplashSlide CreateSlide(SplashSlideTiming? timing, bool allowSkip, Texture2D? engineIcon, Texture2D? frameworkIcon, string poweredByText, string engineText, string frameworkText, TechStackSplashOptions? options)` | — |
| Method | `void _Draw()` | Inherited documentation. |
| Method | `void ApplyProgress(SplashSlideProgress progress)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Field | `const string DefaultEngineText` | — |
| Field | `const string DefaultFrameworkText` | — |
| Field | `const string DefaultPoweredByText` | — |

### `TechStackSplashCanvas.GodotInternal` {#type-gframework-godot-scene-techstacksplashcanvas-godotinternal}

`protected static class TechStackSplashCanvas.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `TechStackSplashCanvas.MethodName` {#type-gframework-godot-scene-techstacksplashcanvas-methodname}

`public class TechStackSplashCanvas.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Draw` | Cached name for the '_Draw' method. |
| Field | `static readonly StringName ComputeLayoutScale` | Cached name for the 'ComputeLayoutScale' method. |
| Field | `static readonly StringName DrawBrandPair` | Cached name for the 'DrawBrandPair' method. |
| Field | `static readonly StringName DrawLockupRow` | Cached name for the 'DrawLockupRow' method. |
| Field | `static readonly StringName DrawMicroLabel` | Cached name for the 'DrawMicroLabel' method. |
| Field | `static readonly StringName DrawSeparator` | Cached name for the 'DrawSeparator' method. |
| Field | `static readonly StringName DrawTrackedString` | Cached name for the 'DrawTrackedString' method. |
| Field | `static readonly StringName MeasureTrackedWidth` | Cached name for the 'MeasureTrackedWidth' method. |

### `TechStackSplashCanvas.PropertyName` {#type-gframework-godot-scene-techstacksplashcanvas-propertyname}

`public class TechStackSplashCanvas.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _engineIcon` | Cached name for the '_engineIcon' field. |
| Field | `static readonly StringName _engineText` | Cached name for the '_engineText' field. |
| Field | `static readonly StringName _frameworkIcon` | Cached name for the '_frameworkIcon' field. |
| Field | `static readonly StringName _frameworkText` | Cached name for the '_frameworkText' field. |
| Field | `static readonly StringName _poweredByText` | Cached name for the '_poweredByText' field. |
| Field | `static readonly StringName EngineText` | Cached name for the 'EngineText' property. |
| Field | `static readonly StringName FrameworkText` | Cached name for the 'FrameworkText' property. |
| Field | `static readonly StringName PoweredByText` | Cached name for the 'PoweredByText' property. |

### `TechStackSplashCanvas.SignalName` {#type-gframework-godot-scene-techstacksplashcanvas-signalname}

`public class TechStackSplashCanvas.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `TechStackSplashOptions` {#type-gframework-godot-scene-techstacksplashoptions}

`public sealed class TechStackSplashOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TechStackSplashOptions()` | — |
| Property | `Color DividerColor { get; init; }` | — |
| Property | `Color IconModulate { get; init; }` | — |
| Property | `Color PrimaryTextColor { get; init; }` | — |
| Property | `Color SubtitleTextColor { get; init; }` | — |
| Property | `Font? FontOverride { get; init; }` | — |
| Property | `string? SeparatorText { get; init; }` | — |
| Method | `TechStackSplashOptions FromThemeTokens(GodotThemeTokens tokens)` | — |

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
| Constructor | `GodotInputBindingsSettings(ISettingsModel model, IInputBindingStore bindingStore, ScopedInputBindingsApplicatorOptions? scopeOptions)` | — |
| Property | `IInputBindingStore BindingStore { get; }` | — |
| Property | `ISettingsData Data { get; }` | Inherited documentation. |
| Property | `ScopedInputBindingsApplicator? ScopedApplicator { get; }` | — |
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
| Property | `LocalizationSettingsOptions? Options { get; }` | — |
| Property | `Type DataType { get; }` | Inherited documentation. |
| Method | `GodotLocalizationSettings CreateWithOptions(ISettingsModel model, LocalizationMap localizationMap, LocalizationSettingsOptions? options, ILocalizationService? localizationService, Action<string>? applyGodotLocale)` | — |
| Method | `Task ApplyAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void Reset()` | Inherited documentation. |

### `GodotSettings` {#type-gframework-godot-setting-godotsettings}

`public static class GodotSettings`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `SettingsModel<UnifiedSettingsDataRepository> CreateModel(IStorage storage, IRuntimeTypeSerializer serializer, string path, IGameDispatcher dispatcher, IDataLocationProvider? locations, AudioBusMap? audio, ValueTuple<LocalizationMap, ILocalizationService>? localization, IInputBindingStore? input, GodotGraphicsSettingsOptions? graphics)` | — |
| Method | `SettingsModel<UnifiedSettingsDataRepository> CreateModelWithOptions(IStorage storage, IRuntimeTypeSerializer serializer, string path, IGameDispatcher dispatcher, GodotSettingsOptions? options)` | — |

### `GodotSettingsOptions` {#type-gframework-godot-setting-godotsettingsoptions}

`public sealed class GodotSettingsOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSettingsOptions()` | — |
| Property | `Action<AccessibilitySettings>? AccessibilityCallback { get; init; }` | — |
| Property | `Action<object>? PublishEvent { get; init; }` | — |
| Property | `Action<SettingsModel<UnifiedSettingsDataRepository>>? ConfigureModel { get; init; }` | — |
| Property | `Action<string>? ApplyGodotLocale { get; init; }` | — |
| Property | `AudioBusMap? Audio { get; init; }` | — |
| Property | `bool AutoBackup { get; init; }` | — |
| Property | `bool EnableEvents { get; init; }` | — |
| Property | `bool LatchReadOnlyOnCorruptLoad { get; init; }` | — |
| Property | `bool ProtectExistingFileOnLoadFailure { get; init; }` | — |
| Property | `bool RegisterAccessibility { get; init; }` | — |
| Property | `GodotGraphicsSettingsOptions? Graphics { get; init; }` | — |
| Property | `IDataLocationProvider? Locations { get; init; }` | — |
| Property | `IInputBindingStore? Input { get; init; }` | — |
| Property | `ILocalizationService? LocalizationService { get; init; }` | — |
| Property | `ILogger? Logger { get; init; }` | — |
| Property | `InputBindingSnapshot? DefaultBindingsSnapshot { get; init; }` | — |
| Property | `InputRebindOptions? InputRebindOptions { get; init; }` | — |
| Property | `int TargetVersion { get; init; }` | — |
| Property | `LocalizationMap? LocalizationMap { get; init; }` | — |
| Property | `LocalizationSettingsOptions? LocalizationOptions { get; init; }` | — |
| Property | `SaveMigrationGraph? MigrationGraph { get; init; }` | — |
| Property | `ScopedInputBindingsApplicatorOptions? ScopedInputOptions { get; init; }` | — |
| Property | `TimeSpan? DebounceInterval { get; init; }` | — |

## `GFramework.Godot.Setting.Data` {#ns-gframework-godot-setting-data}

### `AudioBusMap` {#type-gframework-godot-setting-data-audiobusmap}

`public class AudioBusMap`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `AudioBusMap()` | — |
| Property | `bool ManageAmbientBus { get; set; }` | — |
| Property | `bool MuteBusWhenSilent { get; set; }` | — |
| Property | `float AmbientBaseDb { get; set; }` | — |
| Property | `float BgmBaseDb { get; set; }` | — |
| Property | `float MasterBaseDb { get; set; }` | — |
| Property | `float SfxBaseDb { get; set; }` | — |
| Property | `float SilenceLinearThreshold { get; set; }` | — |
| Property | `float SilentDb { get; set; }` | — |
| Property | `float UiBaseDb { get; set; }` | — |
| Property | `IList<AudioBusTarget> AmbientTargets { get; set; }` | — |
| Property | `IList<AudioBusTarget> BgmTargets { get; set; }` | — |
| Property | `IList<AudioBusTarget> SfxTargets { get; set; }` | — |
| Property | `IList<AudioBusTarget> UiTargets { get; set; }` | — |
| Property | `string Ambient { get; set; }` | — |
| Property | `string Bgm { get; set; }` | — |
| Property | `string Master { get; set; }` | — |
| Property | `string Sfx { get; set; }` | — |
| Property | `string Ui { get; set; }` | — |
| Method | `AudioBusTarget GetEffectiveMasterTarget()` | — |
| Method | `GodotAudioServiceOptions ToAudioServiceOptions()` | — |
| Method | `IReadOnlyList<AudioBusTarget> GetEffectiveAmbientTargets()` | — |
| Method | `IReadOnlyList<AudioBusTarget> GetEffectiveBgmTargets()` | — |
| Method | `IReadOnlyList<AudioBusTarget> GetEffectiveSfxTargets()` | — |
| Method | `IReadOnlyList<AudioBusTarget> GetEffectiveUiTargets()` | — |
| Method | `string GetPrimaryAmbientBusName()` | — |
| Method | `string GetPrimaryBgmBusName()` | — |
| Method | `string GetPrimaryMasterBusName()` | — |
| Method | `string GetPrimarySfxBusName()` | — |
| Method | `string GetPrimaryUiBusName()` | — |
| Method | `void Reset()` | — |
| Field | `const float DefaultSilenceLinearThreshold` | — |
| Field | `const float DefaultSilentDb` | — |
| Field | `const string DefaultAmbientBus` | — |
| Field | `const string DefaultBgmBus` | — |
| Field | `const string DefaultMasterBus` | — |
| Field | `const string DefaultSfxBus` | — |
| Field | `const string DefaultUiBus` | — |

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
| Method | `string NormalizeLocaleAlias(string? locale)` | — |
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
| Property | `GodotRelativeKeyRoot RelativeKeyRoot { get; }` | — |
| Method | `GodotFileStorage Create(GodotFileStorageOptions options, ISerializer? serializer, IAsyncKeyLockManager? lockManager)` | — |
| Method | `GodotFileStorage ForUserData(ISerializer? serializer, IAsyncKeyLockManager? lockManager)` | — |
| Method | `Task CreateDirectoryAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task DeleteAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task WriteAsync<T>(string key, T value, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task WriteSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> ExistsAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> TryCreateSnapshotAsync(string key, StorageSnapshot snapshot, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListDirectoriesAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<IReadOnlyList<string>> ListFilesAsync(string path, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<StorageSnapshot> ReadSnapshotAsync(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<T> ReadAsync<T>(string key, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `void Dispose()` | — |

### `GodotFileStorageOptions` {#type-gframework-godot-storage-godotfilestorageoptions}

`public sealed class GodotFileStorageOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotFileStorageOptions()` | — |
| Property | `bool WarnOnProcessWorkingDirectoryWrite { get; init; }` | — |
| Property | `GodotRelativeKeyRoot RelativeKeyRoot { get; init; }` | — |

### `GodotRelativeKeyRoot` {#type-gframework-godot-storage-godotrelativekeyroot}

`public enum GodotRelativeKeyRoot`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `ProcessWorkingDirectory` | — |
| Field | `Reject` | — |
| Field | `UserData` | — |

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

### `GodotCjkFontAtlasManager` {#type-gframework-godot-typography-godotcjkfontatlasmanager}

`public sealed class GodotCjkFontAtlasManager`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotCjkFontAtlasManager(int defaultGlyphsPerSlice, Action<string, int>? prewarmSink)` | — |
| Property | `bool IsIdle { get; }` | — |
| Property | `int DefaultGlyphsPerSlice { get; set; }` | — |
| Property | `int PendingGlyphCount { get; }` | — |
| Property | `int PrewarmedGlyphCount { get; }` | — |
| Method | `bool IsCjkRune(Rune rune)` | — |
| Method | `double ApplyQuantizedOversampling(Rid fontRid, double rawOversampling, TextServer? textServer)` | — |
| Method | `double QuantizeOversampling(double rawOversampling)` | — |
| Method | `float ApplyQuantizedOversampling(Font font, float rawOversampling, TextServer? textServer)` | — |
| Method | `float NormalizeWeight(float weight)` | — |
| Method | `float QuantizeOversampling(float rawOversampling)` | — |
| Method | `FontFile CloneIsolatedFontFile(FontFile source, float? oversampling, bool? generateMipmaps)` | — |
| Method | `FontVariation CreateOpenTypeVariation(Font baseFont, float? weight, bool tabularNumerals, IReadOnlyList<Font>? fallbacks)` | — |
| Method | `int EncodeOpenTypeTag(string tag)` | — |
| Method | `int EnqueueGlyphs(string? text, int fontSize, Font? font, bool includeAscii, bool cjkOnly)` | — |
| Method | `int EnqueuePoContent(string? poContent, int fontSize, Font? font, bool includeAscii, bool cjkOnly)` | — |
| Method | `int EnqueuePoFile(string path, int fontSize, Font? font, bool includeAscii, bool cjkOnly)` | — |
| Method | `int StepPrewarm(int? maxGlyphs)` | — |
| Method | `int StepPrewarmOnIdle(float lastFrameDeltaSeconds, float maxFrameBudgetSeconds, int? maxGlyphs)` | — |
| Method | `string ExtractPoGlyphs(string? poContent, bool includeAscii, bool cjkOnly)` | — |
| Method | `string ExtractUniqueGlyphs(string? text, bool includeAscii, bool cjkOnly)` | — |
| Method | `ValueTuple<FontFile, FontFile> CreateIsolatedUiAndWorldFonts(FontFile source, float uiOversampling, float worldOversampling, bool worldGenerateMipmaps)` | — |
| Method | `void ApplyTabularNumerals(FontVariation variation, bool enabled)` | — |
| Method | `void ApplyWeight(FontVariation variation, float weight)` | — |
| Method | `void ClearPending()` | — |
| Method | `void Reset()` | — |
| Field | `const float DefaultFontWeight` | — |
| Field | `const float MaxFontWeight` | — |
| Field | `const float MinFontWeight` | — |
| Field | `const int TabularNumeralsFeatureTag` | — |
| Field | `const int WeightAxisTag` | — |

### `GodotFontRole` {#type-gframework-godot-typography-godotfontrole}

`public enum GodotFontRole`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Body` | — |
| Field | `Caption` | — |
| Field | `ConfirmDialogTitle` | — |
| Field | `Display` | — |
| Field | `NumericHud` | — |
| Field | `Subtitle` | — |
| Field | `Title` | — |

### `GodotLabelSettingsAction` {#type-gframework-godot-typography-godotlabelsettingsaction}

`public enum GodotLabelSettingsAction`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `CloneAndMutate` | — |
| Field | `MutateOwned` | — |
| Field | `UseThemeOverrides` | — |

### `GodotLocaleFontStack` {#type-gframework-godot-typography-godotlocalefontstack}

`public sealed class GodotLocaleFontStack`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLocaleFontStack()` | — |
| Property | `float CurrentTextScale { get; }` | — |
| Property | `int TrackedScaleTargetCount { get; }` | — |
| Property | `string CurrentLocale { get; }` | — |
| Method | `bool UnregisterFontScaleTarget(Control control)` | — |
| Method | `Font? ResolvePrimaryFont(IReadOnlyList<string> defaultOrder, IReadOnlyDictionary<string, IReadOnlyList<string>>? localeOverrides, Func<string, Font?>? fontLoader)` | — |
| Method | `int ComputeScaledFontSize(int baseSize, float scale, int minSize, int maxSize)` | — |
| Method | `int ResolveScaledFontSize(int baseSize, int minSize, int maxSize)` | — |
| Method | `IReadOnlyList<string> ResolveFallbackOrder(string? locale, IReadOnlyList<string> defaultOrder, IReadOnlyDictionary<string, IReadOnlyList<string>>? localeOverrides)` | — |
| Method | `string ResolveLocaleFamily(string? locale)` | — |
| Method | `void ApplyTextScale(float textScale)` | — |
| Method | `void Bind(ILocalizationService localization)` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void RegisterFontScaleTarget(Control control, int baseFontSize)` | — |
| Method | `void RegisterVariation(FontVariation variation, IReadOnlyList<string> defaultOrder, IReadOnlyDictionary<string, IReadOnlyList<string>>? localeOverrides, Func<string, Font?>? fontLoader)` | — |
| Method | `void SetTextScale(float textScale, bool applyToControls)` | — |
| Method | `void SyncLocale(string locale)` | — |
| Method | `void Unbind()` | — |
| Event | `event EventHandler<GodotLocaleSyncedEventArgs>? LocaleSynced` | — |
| Event | `event EventHandler<GodotTextScaleChangedEventArgs>? TextScaleChanged` | — |

### `GodotLocaleSyncedEventArgs` {#type-gframework-godot-typography-godotlocalesyncedeventargs}

`public sealed class GodotLocaleSyncedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLocaleSyncedEventArgs(string locale)` | — |
| Property | `string Locale { get; }` | — |

### `GodotTextScaleChangedEventArgs` {#type-gframework-godot-typography-godottextscalechangedeventargs}

`public sealed class GodotTextScaleChangedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotTextScaleChangedEventArgs(float textScale)` | — |
| Property | `float TextScale { get; }` | — |

### `GodotTextScaleCoordinator` {#type-gframework-godot-typography-godottextscalecoordinator}

`public static class GodotTextScaleCoordinator`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `float GlobalScaleFactor { get; }` | — |
| Property | `int TrackedBaseSizeControlCount { get; }` | — |
| Property | `IReadOnlyList<string> DefaultWindowTitleTypes { get; }` | — |
| Method | `bool TryGetBaseSize(Control control, out int baseFontSize)` | — |
| Method | `bool UnregisterBaseSize(Control control)` | — |
| Method | `GodotLabelSettingsAction DecideLabelSettingsAction(bool hasLabelSettings, bool isAlreadyOwned)` | — |
| Method | `GodotTextScaleCoordinator<GodotFontRole, GodotTextScalePreset> CreateDefault(GodotTextScalePreset initialPreset, Func<GodotFontRole, Font?>? roleFontResolver, Func<Font?>? defaultFontResolver, IReadOnlyList<StringName>? regularFontThemeTypes, IReadOnlyList<ValueTuple<StringName, GodotFontRole>>? scaledThemeTypes)` | — |
| Method | `GodotTextScalePreset NormalizeDefaultPreset(GodotTextScalePreset preset)` | — |
| Method | `int ResolveCanvasSize(int baseSize, float scale, int minSize, int maxSize)` | — |
| Method | `int ResolveCanvasSize(int baseSize, int minSize, int maxSize)` | — |
| Method | `int ResolveDefaultSize(GodotFontRole role, GodotTextScalePreset preset)` | — |
| Method | `void ApplyBaseSize(Control control, int baseFontSize, int minSize, int maxSize)` | — |
| Method | `void ClearGlobalBaseSizeTracking()` | — |
| Method | `void SetGlobalScaleFactor(float scaleFactor, bool applyToControls)` | — |
| Event | `event EventHandler? GlobalScaleFactorChanged` | — |

### `GodotTextScaleCoordinator<TRole, TPreset>` {#type-gframework-godot-typography-godottextscalecoordinator-2}

`public sealed class GodotTextScaleCoordinator<TRole, TPreset>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotTextScaleCoordinator(TPreset initialPreset, TRole defaultBodyRole, Func<TRole, TPreset, int> sizeResolver, Func<TPreset, TPreset>? presetNormalizer, Func<TRole, Font?>? roleFontResolver, Func<Font?>? defaultFontResolver, IReadOnlyList<StringName>? regularFontThemeTypes, IReadOnlyList<ValueTuple<StringName, TRole>>? scaledThemeTypes)` | — |
| Property | `float CurrentScaleFactor { get; }` | — |
| Property | `GodotLocaleFontStack? BoundFontStack { get; }` | — |
| Property | `int TrackedControlCount { get; }` | — |
| Property | `int TrackedWindowCount { get; }` | — |
| Property | `IReadOnlyList<string> WindowTitleThemeTypes { get; }` | — |
| Property | `IReadOnlyList<ValueTuple<string, string, TRole>> RegisteredThemeFontRoles { get; }` | — |
| Property | `IReadOnlyList<ValueTuple<string, string, TRole>> RegisteredThemeFontSizeProperties { get; }` | — |
| Property | `TPreset CurrentPreset { get; }` | — |
| Property | `TRole? WindowTitleRole { get; }` | — |
| Method | `bool TryGetBaseSize(Control control, out int baseFontSize)` | — |
| Method | `bool Unregister(Control control)` | — |
| Method | `bool Unregister(Window window)` | — |
| Method | `float ResolveScaleFactor(TPreset preset)` | — |
| Method | `IDisposable RegisterThemeSyncHook(Action<Theme, TPreset> hook)` | — |
| Method | `int ResolveCanvasSize(int baseSize, int minSize, int maxSize)` | — |
| Method | `int ResolveSize(int baseFontSize, int minSize, int maxSize)` | — |
| Method | `int ResolveSize(int baseFontSize, TPreset preset, int minSize, int maxSize)` | — |
| Method | `int ResolveSize(TRole role)` | — |
| Method | `int ResolveSize(TRole role, TPreset preset)` | — |
| Method | `int ResolveWindowTitleSize(TPreset? preset)` | — |
| Method | `void Apply(Control control, int baseFontSize, TRole? fontRole, int minSize, int maxSize)` | — |
| Method | `void Apply(Control control, TRole role)` | — |
| Method | `void Apply(Control control, TRole sizeRole, TRole fontRole)` | — |
| Method | `void Apply(Window window, int baseFontSize, TRole? fontRole, int minSize, int maxSize)` | — |
| Method | `void Apply(Window window, TRole role)` | — |
| Method | `void ApplyBaseSize(Control control, int baseFontSize, int minSize, int maxSize)` | — |
| Method | `void ApplyBaseSize(Control control, int baseFontSize, TRole fontRole, int minSize, int maxSize)` | — |
| Method | `void ApplyWithFontProvider(Control control, int baseFontSize, Func<Font?>? fontProvider, int minSize, int maxSize)` | — |
| Method | `void ApplyWithFontProvider(Control control, TRole sizeRole, Func<Font?>? fontProvider)` | — |
| Method | `void BindFontStack(GodotLocaleFontStack fontStack, bool applyToSceneTree)` | — |
| Method | `void ConfigureWindowTitleSync(TRole windowTitleRole, IReadOnlyList<string>? windowTitleThemeTypes)` | — |
| Method | `void ConfigureWindowTitleSync(TRole windowTitleRole, IReadOnlyList<StringName> windowTitleThemeTypes)` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void RefreshSceneTree()` | — |
| Method | `void RegisterThemeFontRole(string themeType, TRole fontRole, string fontProperty)` | — |
| Method | `void RegisterThemeFontSizeProperty(string themeType, string fontSizeProperty, TRole role)` | — |
| Method | `void SetPreset(TPreset preset, bool applyToSceneTree)` | — |
| Method | `void UnbindFontStack()` | — |
| Event | `event EventHandler<GodotLocaleSyncedEventArgs>? FontStackSynced` | — |
| Event | `event EventHandler? TextSizeChanged` | — |

### `GodotTextScaleCoordinator<TSizeTier, TFontRole, TPreset>` {#type-gframework-godot-typography-godottextscalecoordinator-3}

`public sealed class GodotTextScaleCoordinator<TSizeTier, TFontRole, TPreset>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotTextScaleCoordinator(TPreset initialPreset, TSizeTier defaultBodyTier, Func<TSizeTier, TPreset, int> sizeResolver, Func<TFontRole, Font?>? fontRoleResolver, Func<TPreset, TPreset>? presetNormalizer, Func<Font?>? defaultFontResolver, IReadOnlyList<StringName>? regularFontThemeTypes, IReadOnlyList<ValueTuple<StringName, TSizeTier>>? scaledThemeTypes)` | — |
| Property | `float CurrentScaleFactor { get; }` | — |
| Property | `GodotTextScaleCoordinator<TSizeTier, TPreset> Inner { get; }` | — |
| Property | `int TrackedControlCount { get; }` | — |
| Property | `TPreset CurrentPreset { get; }` | — |
| Method | `bool TryGetBaseSize(Control control, out int baseFontSize)` | — |
| Method | `bool Unregister(Control control)` | — |
| Method | `Font? ResolveFont(TFontRole fontRole)` | — |
| Method | `IDisposable RegisterThemeFontRole(string themeType, TFontRole fontRole, string fontProperty)` | — |
| Method | `int ResolveSize(TSizeTier sizeTier)` | — |
| Method | `int ResolveSize(TSizeTier sizeTier, TPreset preset)` | — |
| Method | `void Apply(Control control, int baseFontSize, TFontRole fontRole, int minSize, int maxSize)` | — |
| Method | `void Apply(Control control, TSizeTier sizeTier, TFontRole fontRole)` | — |
| Method | `void ApplyBaseSize(Control control, int baseFontSize, int minSize, int maxSize)` | — |
| Method | `void ApplyBaseSize(Control control, int baseFontSize, TFontRole fontRole, int minSize, int maxSize)` | — |
| Method | `void BindFontStack(GodotLocaleFontStack fontStack, bool applyToSceneTree)` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void RegisterThemeFontSizeProperty(string themeType, string fontSizeProperty, TSizeTier sizeTier)` | — |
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

### `CollapsibleSectionDrawer` {#type-gframework-godot-ui-collapsiblesectiondrawer}

`public sealed class CollapsibleSectionDrawer`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CollapsibleSectionDrawer()` | — |
| Property | `bool IsExpanded { get; }` | — |
| Property | `Button HeaderButton { get; }` | — |
| Property | `GodotCollapsibleContainer ContentHost { get; }` | — |
| Property | `VBoxContainer Body { get; }` | — |
| Method | `CollapsibleSectionDrawer Create(string title, bool initiallyExpanded, StringName? headerVariation, StringName? bodyVariation, StringName? drawerVariation)` | — |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void BindLocalization(ILocalizationService localization)` | — |
| Method | `void RefreshLayout()` | — |
| Method | `void SetExpanded(bool expanded, bool animate)` | — |
| Method | `void SetTitle(string title)` | — |
| Method | `void Toggle()` | — |
| Event | `event EventHandler? ExpandedChanged` | — |

### `CollapsibleSectionDrawer.MethodName` {#type-gframework-godot-ui-collapsiblesectiondrawer-methodname}

`public class CollapsibleSectionDrawer.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName BuildNodes` | Cached name for the 'BuildNodes' method. |
| Field | `static readonly StringName Create` | Cached name for the 'Create' method. |
| Field | `static readonly StringName RefreshLayout` | Cached name for the 'RefreshLayout' method. |
| Field | `static readonly StringName SetExpanded` | Cached name for the 'SetExpanded' method. |
| Field | `static readonly StringName SetTitle` | Cached name for the 'SetTitle' method. |
| Field | `static readonly StringName Toggle` | Cached name for the 'Toggle' method. |
| Field | `static readonly StringName UpdateHeaderText` | Cached name for the 'UpdateHeaderText' method. |

### `CollapsibleSectionDrawer.PropertyName` {#type-gframework-godot-ui-collapsiblesectiondrawer-propertyname}

`public class CollapsibleSectionDrawer.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _body` | Cached name for the '_body' field. |
| Field | `static readonly StringName _contentHost` | Cached name for the '_contentHost' field. |
| Field | `static readonly StringName _expanded` | Cached name for the '_expanded' field. |
| Field | `static readonly StringName _headerButton` | Cached name for the '_headerButton' field. |
| Field | `static readonly StringName _title` | Cached name for the '_title' field. |
| Field | `static readonly StringName Body` | Cached name for the 'Body' property. |
| Field | `static readonly StringName ContentHost` | Cached name for the 'ContentHost' property. |
| Field | `static readonly StringName HeaderButton` | Cached name for the 'HeaderButton' property. |
| Field | `static readonly StringName IsExpanded` | Cached name for the 'IsExpanded' property. |

### `CollapsibleSectionDrawer.SignalName` {#type-gframework-godot-ui-collapsiblesectiondrawer-signalname}

`public class CollapsibleSectionDrawer.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `ConfirmDialogArgs` {#type-gframework-godot-ui-confirmdialogargs}

`public sealed class ConfirmDialogArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ConfirmDialogArgs(string Title, string Message, string ConfirmText, string CancelText, bool IsDestructive, string? SecondaryText)` | — |
| Property | `bool HideCancelButton { get; init; }` | — |
| Property | `bool IsDestructive { get; init; }` | — |
| Property | `string CancelText { get; init; }` | — |
| Property | `string ConfirmText { get; init; }` | — |
| Property | `string Message { get; init; }` | — |
| Property | `string Title { get; init; }` | — |
| Property | `string? SecondaryText { get; init; }` | — |
| Method | `ConfirmDialogArgs Notice(string title, string message, string confirmText)` | — |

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

### `FontRoleFactory` {#type-gframework-godot-ui-fontrolefactory}

`public static class FontRoleFactory`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `FontVariation CreateBodyRole(FontFile baseFont, float weight, IReadOnlyList<Font>? fallbacks)` | — |
| Method | `FontVariation CreateDisplayRole(FontFile baseFont, float weight, IReadOnlyList<Font>? fallbacks)` | — |
| Method | `FontVariation CreateRole(FontFile baseFont, float weight, bool tabularNumerals, IReadOnlyList<Font>? fallbacks)` | — |
| Method | `FontVariation CreateTabularRole(FontFile baseFont, float weight, IReadOnlyList<Font>? fallbacks)` | — |

### `FormFieldRole` {#type-gframework-godot-ui-formfieldrole}

`public enum FormFieldRole`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `BoundedControl` | — |
| Field | `FluidControl` | — |

### `GodotAnchoredPopover` {#type-gframework-godot-ui-godotanchoredpopover}

`public class GodotAnchoredPopover`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotAnchoredPopover()` | — |
| Property | `bool DismissOnCancel { get; set; }` | — |
| Property | `bool DismissOnOutsideClick { get; set; }` | — |
| Property | `bool DismissOnOutsideScroll { get; set; }` | — |
| Property | `float AnchorGap { get; set; }` | — |
| Property | `float ViewportMargin { get; set; }` | — |
| Property | `HudAvoidRectRegistry? AvoidRegistry { get; set; }` | — |
| Property | `PopoverPlacement Placement { get; set; }` | — |
| Property | `SafeAreaInsets? ViewportInsets { get; set; }` | — |
| Method | `bool IsScrollWheelButton(MouseButton button)` | — |
| Method | `bool ShouldDismissOnCancelInput(bool dismissOnCancel, bool isCancelInput)` | — |
| Method | `bool ShouldDismissOnOutsideMouseButton(MouseButton button, bool dismissOnOutsideClick, bool dismissOnOutsideScroll)` | — |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Input(InputEvent event)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void Dismiss()` | — |
| Method | `void OnAfterAnchoredLayout()` | — |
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
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Input` | Cached name for the '_Input' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName ApplyAnchoredLayout` | Cached name for the 'ApplyAnchoredLayout' method. |
| Field | `static readonly StringName Dismiss` | Cached name for the 'Dismiss' method. |
| Field | `static readonly StringName IsScrollWheelButton` | Cached name for the 'IsScrollWheelButton' method. |
| Field | `static readonly StringName OnAfterAnchoredLayout` | Cached name for the 'OnAfterAnchoredLayout' method. |
| Field | `static readonly StringName ReclampAfterLayoutPass` | Cached name for the 'ReclampAfterLayoutPass' method. |
| Field | `static readonly StringName ShouldApplyDeferredReclamp` | Cached name for the 'ShouldApplyDeferredReclamp' method. |
| Field | `static readonly StringName ShouldDismissOnCancelInput` | Cached name for the 'ShouldDismissOnCancelInput' method. |
| Field | `static readonly StringName ShouldDismissOnOutsideMouseButton` | Cached name for the 'ShouldDismissOnOutsideMouseButton' method. |
| Field | `static readonly StringName ShowAnchoredTo` | Cached name for the 'ShowAnchoredTo' method. |
| Field | `static readonly StringName ShowAtAnchorRect` | Cached name for the 'ShowAtAnchorRect' method. |

### `GodotAnchoredPopover.PropertyName` {#type-gframework-godot-ui-godotanchoredpopover-propertyname}

`public class GodotAnchoredPopover.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _showGeneration` | Cached name for the '_showGeneration' field. |
| Field | `static readonly StringName AnchorGap` | Cached name for the 'AnchorGap' property. |
| Field | `static readonly StringName DismissOnCancel` | Cached name for the 'DismissOnCancel' property. |
| Field | `static readonly StringName DismissOnOutsideClick` | Cached name for the 'DismissOnOutsideClick' property. |
| Field | `static readonly StringName DismissOnOutsideScroll` | Cached name for the 'DismissOnOutsideScroll' property. |
| Field | `static readonly StringName Placement` | Cached name for the 'Placement' property. |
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
| Method | `Color ComputeLuminanceModulate(Color baseModulate, bool hovered, bool focused, bool pressed, float hoverBrightness, float pressedBrightness)` | — |
| Method | `GodotButtonFeedback Attach(BaseButton button, float hoverScale, float pressedScale, Func<bool>? reducedMotion, Action<bool, bool, bool>? render)` | — |
| Method | `GodotButtonFeedback AttachLuminance(BaseButton button, float hoverBrightness, float pressedBrightness, Func<bool>? reducedMotion)` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void Reset()` | — |

### `GodotCollapsibleContainer` {#type-gframework-godot-ui-godotcollapsiblecontainer}

`public class GodotCollapsibleContainer`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotCollapsibleContainer()` | — |
| Property | `Action<float>? BeforeMeasureContent { get; set; }` | — |
| Property | `bool IsAnimating { get; }` | — |
| Property | `bool IsExpanded { get; }` | — |
| Property | `Control? Content { get; }` | — |
| Method | `Vector2 _GetMinimumSize()` | Inherited documentation. |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Notification(int what)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void BindLocalization(ILocalizationService localization)` | — |
| Method | `void InvalidateContentLayout()` | — |
| Method | `void MountContent(Control content, bool initiallyExpanded)` | — |
| Method | `void NotifyContentChanged()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SetExpanded(bool expanded, bool animate, float slideOffsetY, Action? onCompleted)` | — |
| Event | `event EventHandler? AnimatedHeightChanged` | — |
| Event | `event EventHandler? ExpandedHeightChanged` | — |

### `GodotCollapsibleContainer.GodotInternal` {#type-gframework-godot-ui-godotcollapsiblecontainer-godotinternal}

`protected static class GodotCollapsibleContainer.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotCollapsibleContainer.MethodName` {#type-gframework-godot-ui-godotcollapsiblecontainer-methodname}

`public class GodotCollapsibleContainer.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _GetMinimumSize` | Cached name for the '_GetMinimumSize' method. |
| Field | `static readonly StringName _Notification` | Cached name for the '_Notification' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName ApplySteadyState` | Cached name for the 'ApplySteadyState' method. |
| Field | `static readonly StringName BindContentSignal` | Cached name for the 'BindContentSignal' method. |
| Field | `static readonly StringName DeferredRefreshLayout` | Cached name for the 'DeferredRefreshLayout' method. |
| Field | `static readonly StringName InvalidateContentLayout` | Cached name for the 'InvalidateContentLayout' method. |
| Field | `static readonly StringName KillActiveTween` | Cached name for the 'KillActiveTween' method. |
| Field | `static readonly StringName MeasureContentHeight` | Cached name for the 'MeasureContentHeight' method. |
| Field | `static readonly StringName MountContent` | Cached name for the 'MountContent' method. |
| Field | `static readonly StringName NotifyContentChanged` | Cached name for the 'NotifyContentChanged' method. |
| Field | `static readonly StringName OnContentMinSizeChanged` | Cached name for the 'OnContentMinSizeChanged' method. |
| Field | `static readonly StringName ResolveChildFitRect` | Cached name for the 'ResolveChildFitRect' method. |
| Field | `static readonly StringName ResolveCurrentWidth` | Cached name for the 'ResolveCurrentWidth' method. |
| Field | `static readonly StringName ResolveExpandOrCollapseStartHeight` | Cached name for the 'ResolveExpandOrCollapseStartHeight' method. |
| Field | `static readonly StringName ResolveMinimumHeight` | Cached name for the 'ResolveMinimumHeight' method. |
| Field | `static readonly StringName ShouldAnimateTransition` | Cached name for the 'ShouldAnimateTransition' method. |
| Field | `static readonly StringName SortContentChild` | Cached name for the 'SortContentChild' method. |
| Field | `static readonly StringName UnbindContentSignal` | Cached name for the 'UnbindContentSignal' method. |

### `GodotCollapsibleContainer.PropertyName` {#type-gframework-godot-ui-godotcollapsiblecontainer-propertyname}

`public class GodotCollapsibleContainer.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _animatedHeight` | Cached name for the '_animatedHeight' field. |
| Field | `static readonly StringName _animatedOffsetY` | Cached name for the '_animatedOffsetY' field. |
| Field | `static readonly StringName _animGeneration` | Cached name for the '_animGeneration' field. |
| Field | `static readonly StringName _content` | Cached name for the '_content' field. |
| Field | `static readonly StringName _contentDirty` | Cached name for the '_contentDirty' field. |
| Field | `static readonly StringName _contentSignalBound` | Cached name for the '_contentSignalBound' field. |
| Field | `static readonly StringName _expanded` | Cached name for the '_expanded' field. |
| Field | `static readonly StringName _hasRestingModulate` | Cached name for the '_hasRestingModulate' field. |
| Field | `static readonly StringName _isSorting` | Cached name for the '_isSorting' field. |
| Field | `static readonly StringName _lastMeasuredHeight` | Cached name for the '_lastMeasuredHeight' field. |
| Field | `static readonly StringName _lastSortedWidth` | Cached name for the '_lastSortedWidth' field. |
| Field | `static readonly StringName _restingModulate` | Cached name for the '_restingModulate' field. |
| Field | `static readonly StringName _textScaleBound` | Cached name for the '_textScaleBound' field. |
| Field | `static readonly StringName _tween` | Cached name for the '_tween' field. |
| Field | `static readonly StringName Content` | Cached name for the 'Content' property. |
| Field | `static readonly StringName IsAnimating` | Cached name for the 'IsAnimating' property. |
| Field | `static readonly StringName IsExpanded` | Cached name for the 'IsExpanded' property. |

### `GodotCollapsibleContainer.SignalName` {#type-gframework-godot-ui-godotcollapsiblecontainer-signalname}

`public class GodotCollapsibleContainer.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotConfirmDialog` {#type-gframework-godot-ui-godotconfirmdialog}

`public class GodotConfirmDialog`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotConfirmDialog(ConfirmDialogArgs args, UiDialogContext<bool> context, GodotConfirmDialogOptions? options)` | — |
| Constructor | `GodotConfirmDialog(ConfirmDialogArgs args, UiDialogContext<ConfirmDialogChoice> context, GodotConfirmDialogOptions? options)` | — |
| Property | `GodotConfirmDialogOptions? DefaultOptions { get; set; }` | — |
| Method | `bool IsConfirmDebounced(ulong openedAtMsec, ulong nowMsec, int debounceMs)` | — |
| Method | `Control? GetInitialFocusControl()` | Inherited documentation. |
| Method | `Task ShowNoticeAsync(Node parent, ConfirmDialogArgs args, GodotConfirmDialogOptions? options, CancellationToken cancellationToken)` | — |
| Method | `Task ShowNoticeAsync(Node parent, string title, string message, string confirmText, GodotConfirmDialogOptions? options, CancellationToken cancellationToken)` | — |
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
| Field | `static readonly StringName ApplyThemeVariation` | Cached name for the 'ApplyThemeVariation' method. |
| Field | `static readonly StringName BuildVisualTree` | Cached name for the 'BuildVisualTree' method. |
| Field | `static readonly StringName CreateActionButton` | Cached name for the 'CreateActionButton' method. |
| Field | `static readonly StringName CreateDefaultPanelStyle` | Cached name for the 'CreateDefaultPanelStyle' method. |
| Field | `static readonly StringName CreateMessageLabel` | Cached name for the 'CreateMessageLabel' method. |
| Field | `static readonly StringName CreateTitleLabel` | Cached name for the 'CreateTitleLabel' method. |
| Field | `static readonly StringName GetInitialFocusControl` | Cached name for the 'GetInitialFocusControl' method. |
| Field | `static readonly StringName HandleStandaloneScrimClick` | Cached name for the 'HandleStandaloneScrimClick' method. |
| Field | `static readonly StringName HasNonEmptyStringName` | Cached name for the 'HasNonEmptyStringName' method. |
| Field | `static readonly StringName IsConfirmDebounced` | Cached name for the 'IsConfirmDebounced' method. |
| Field | `static readonly StringName IsStandaloneCancelInput` | Cached name for the 'IsStandaloneCancelInput' method. |
| Field | `static readonly StringName PlayOptionalCue` | Cached name for the 'PlayOptionalCue' method. |
| Field | `static readonly StringName ResolveFocusedButton` | Cached name for the 'ResolveFocusedButton' method. |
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
| Property | `bool DismissOnScrimClick { get; set; }` | — |
| Property | `Color StandaloneScrimColor { get; set; }` | — |
| Property | `float MaxWidth { get; set; }` | — |
| Property | `float MinWidth { get; set; }` | — |
| Property | `IAudioCuePlayer? AudioCuePlayer { get; init; }` | — |
| Property | `int ConfirmDebounceMs { get; init; }` | — |
| Property | `int StandaloneLayer { get; set; }` | — |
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
| Property | `StringName? CancelButtonThemeTypeVariationName { get; set; }` | — |
| Property | `StringName? ConfirmButtonThemeTypeVariationName { get; set; }` | — |
| Property | `StringName? DestructiveButtonThemeTypeVariationName { get; set; }` | — |
| Property | `StringName? MessageThemeTypeVariationName { get; set; }` | — |
| Property | `StringName? PanelThemeTypeVariationName { get; set; }` | — |
| Property | `StringName? SecondaryButtonThemeTypeVariationName { get; set; }` | — |
| Property | `StringName? TitleThemeTypeVariationName { get; set; }` | — |
| Property | `StyleBox? PanelStyle { get; set; }` | — |
| Method | `GodotConfirmDialogOptions Clone()` | — |
| Method | `GodotConfirmDialogOptions FromThemeTokens(GodotThemeTokens tokens, IAudioCuePlayer? audioCuePlayer, string? openCueId, string? confirmCueId, string? cancelCueId)` | — |
| Method | `GodotConfirmDialogOptions WithThemeVariations(StringName? panel, StringName? title, StringName? message, StringName? confirmButton, StringName? destructiveButton, StringName? cancelButton, StringName? secondaryButton)` | — |

### `GodotControlAnchors` {#type-gframework-godot-ui-godotcontrolanchors}

`public static class GodotControlAnchors`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ControlAnchorLayout ComputeBottomLeft(Vector2 size, float marginX, float marginY)` | — |
| Method | `ControlAnchorLayout ComputeBottomRight(Vector2 size, float marginX, float marginY)` | — |
| Method | `ControlAnchorLayout ComputeTopLeft(Vector2 size, float marginX, float marginY)` | — |
| Method | `ControlAnchorLayout ComputeTopRight(Vector2 size, float marginX, float marginY)` | — |
| Method | `Vector2 SanitizeSize(Vector2 size)` | — |
| Method | `void PinBottomLeft(Control control, Vector2 size, float marginX, float marginY)` | — |
| Method | `void PinBottomLeftFixed(Control control, Vector2 size, float marginX, float marginY)` | — |
| Method | `void PinBottomRight(Control control, Vector2 size, float marginX, float marginY)` | — |
| Method | `void PinBottomRightFixed(Control control, Vector2 size, float marginX, float marginY)` | — |
| Method | `void PinTopLeft(Control control, Vector2 size, float marginX, float marginY)` | — |
| Method | `void PinTopLeftFixed(Control control, Vector2 size, float marginX, float marginY)` | — |
| Method | `void PinTopRight(Control control, Vector2 size, float marginX, float marginY)` | — |
| Method | `void PinTopRightFixed(Control control, Vector2 size, float marginX, float marginY)` | — |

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

### `GodotDockedInspectorCard` {#type-gframework-godot-ui-godotdockedinspectorcard}

`public class GodotDockedInspectorCard`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotDockedInspectorCard()` | — |
| Property | `bool ClampSizeToViewport { get; set; }` | — |
| Property | `DockedCardAnchor DockAnchor { get; set; }` | — |
| Property | `DockedCardLayoutResult LastLayoutResult { get; }` | — |
| Property | `float MaxWidth { get; set; }` | — |
| Property | `float ObstacleGap { get; set; }` | — |
| Property | `float ViewportMargin { get; set; }` | — |
| Property | `HudAvoidRectRegistry? AvoidRegistry { get; set; }` | — |
| Property | `Rect2? TargetAnchorRect { get; set; }` | — |
| Property | `SafeAreaInsets? ViewportInsets { get; set; }` | — |
| Method | `DockedCardLayoutResult ComputeDockedLayout(Vector2 cardSize, Rect2 viewportRect, DockedCardAnchor anchor, SafeAreaInsets? viewportInsets, float viewportMargin, float obstacleGap, HudAvoidRectRegistry? avoidRegistry, Rect2? targetRect, bool clampSizeToViewport)` | — |
| Method | `Rect2 ToRect2(UiLayoutRect rect)` | — |
| Method | `UiLayoutRect ToLayoutRect(Rect2 rect)` | — |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void Dispose(bool disposing)` | Inherited documentation. |
| Method | `void HideCard()` | — |
| Method | `void RefreshLayout()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void ShowDocked(Rect2? targetRect)` | — |

### `GodotDockedInspectorCard.GodotInternal` {#type-gframework-godot-ui-godotdockedinspectorcard-godotinternal}

`protected static class GodotDockedInspectorCard.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotDockedInspectorCard.MethodName` {#type-gframework-godot-ui-godotdockedinspectorcard-methodname}

`public class GodotDockedInspectorCard.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName Dispose` | Cached name for the 'Dispose' method. |
| Field | `static readonly StringName HideCard` | Cached name for the 'HideCard' method. |
| Field | `static readonly StringName OnViewportResized` | Cached name for the 'OnViewportResized' method. |
| Field | `static readonly StringName RefreshLayout` | Cached name for the 'RefreshLayout' method. |
| Field | `static readonly StringName RefreshLayoutIfCurrent` | Cached name for the 'RefreshLayoutIfCurrent' method. |

### `GodotDockedInspectorCard.PropertyName` {#type-gframework-godot-ui-godotdockedinspectorcard-propertyname}

`public class GodotDockedInspectorCard.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _layoutGeneration` | Cached name for the '_layoutGeneration' field. |
| Field | `static readonly StringName ClampSizeToViewport` | Cached name for the 'ClampSizeToViewport' property. |
| Field | `static readonly StringName DockAnchor` | Cached name for the 'DockAnchor' property. |
| Field | `static readonly StringName MaxWidth` | Cached name for the 'MaxWidth' property. |
| Field | `static readonly StringName ObstacleGap` | Cached name for the 'ObstacleGap' property. |
| Field | `static readonly StringName ViewportMargin` | Cached name for the 'ViewportMargin' property. |

### `GodotDockedInspectorCard.SignalName` {#type-gframework-godot-ui-godotdockedinspectorcard-signalname}

`public class GodotDockedInspectorCard.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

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
| Method | `IDisposable AttachFocusScrollTracking(ScrollContainer scrollContainer, IEnumerable<Control>? controls)` | — |
| Method | `int ComputeNextFocusIndex(int currentIndex, int count, bool backwards)` | — |
| Method | `IReadOnlyList<Control> CollectFocusableControls(Node root, bool includeClickOnly)` | — |
| Method | `TControl? SelectRestorableFocusTarget<TControl>(TControl? previousOwner, IEnumerable<TControl>? fallbackControls, IEnumerable<TControl>? sceneHudControls, Func<TControl, bool> canFocus)` | — |
| Method | `void EnableHorizontalFocusChain(IReadOnlyList<Control> controls, bool wrap)` | — |
| Method | `void EnableVerticalFocusChain(IReadOnlyList<Control> controls, bool wrap)` | — |
| Method | `void WireFocusColumn(IReadOnlyList<Control> controls, bool wrap)` | — |
| Method | `void WireFocusRow(IReadOnlyList<Control> controls, bool wrap)` | — |
| Method | `void WireHorizontalTabsAndFooter(IReadOnlyList<Control> tabs, IReadOnlyList<Control> footerButtons, IReadOnlyList<Control>? bodyControls, bool wrapHorizontal)` | — |
| Method | `void WireTabPageBridge(IReadOnlyList<Control> tabs, IReadOnlyList<Control>? pageControls, IReadOnlyList<Control> footerButtons, bool wrapHorizontal)` | — |
| Method | `void WireVerticalActionsAndFooter(IReadOnlyList<Control> actions, IReadOnlyList<Control> footerButtons, bool wrapVertical, bool wrapFooterHorizontal)` | — |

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
| Method | `GodotInputGlyphResolver RegisterGlyph(string actionName, ControllerGlyphFamily family, string glyphKey)` | — |
| Method | `GodotInputGlyphResolver RegisterGlyph(string actionName, GodotControllerFamily family, string glyphKey)` | — |
| Method | `string GetFamilyPrefix(GodotControllerFamily family)` | — |
| Method | `string ResolveGlyphKey(string actionName, ControllerGlyphFamily family)` | — |
| Method | `string ResolveGlyphKey(string actionName, GodotControllerFamily family)` | — |

### `GodotModalShell` {#type-gframework-godot-ui-godotmodalshell}

`public sealed class GodotModalShell`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `CenterContainer Center { get; }` | — |
| Property | `ColorRect? Backdrop { get; }` | — |
| Property | `PanelContainer Card { get; }` | — |
| Property | `UiSubscriptionScope Scope { get; }` | — |
| Method | `bool HandleCancel()` | — |
| Method | `GodotModalShell Build(Control host, GodotModalShellSpec? spec, UiModalStackCoordinator? stackCoordinator, Action? onDismissRequested, Func<bool>? beforeCancel)` | — |
| Method | `void ClampToViewport()` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Method | `void OnClose()` | — |
| Method | `void OnOpen(Control? initialFocus)` | — |

### `GodotModalShellSpec` {#type-gframework-godot-ui-godotmodalshellspec}

`public sealed class GodotModalShellSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotModalShellSpec(StringName? CardVariation, ModalWidthTier WidthTier, Vector2 PreferredSize, float ViewportMargin, bool ShowBackdropScrim, Color? BackdropColor, bool DismissOnBackdropClick, bool DismissOnCancel, bool AnimateEntrance, bool CaptureAndRestoreFocus, string? ModalId, PauseGroup? PauseGroup, IAudioCuePlayer? AudioCuePlayer)` | — |
| Property | `bool AnimateEntrance { get; init; }` | — |
| Property | `bool CaptureAndRestoreFocus { get; init; }` | — |
| Property | `bool DismissOnBackdropClick { get; init; }` | — |
| Property | `bool DismissOnCancel { get; init; }` | — |
| Property | `bool ShowBackdropScrim { get; init; }` | — |
| Property | `Color? BackdropColor { get; init; }` | — |
| Property | `float ViewportMargin { get; init; }` | — |
| Property | `IAudioCuePlayer? AudioCuePlayer { get; init; }` | — |
| Property | `ModalWidthTier WidthTier { get; init; }` | — |
| Property | `PauseGroup? PauseGroup { get; init; }` | — |
| Property | `string? ModalId { get; init; }` | — |
| Property | `StringName? BackdropVariation { get; init; }` | — |
| Property | `StringName? CardVariation { get; init; }` | — |
| Property | `Vector2 PreferredSize { get; init; }` | — |
| Method | `GodotModalShellSpec WithUiRootManagedHost()` | — |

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
| Method | `StyleBoxEmpty GetOrCreate(in GodotStyleBoxEmptySpec spec)` | — |
| Method | `StyleBoxFlat GetOrCreate(in GodotStyleBoxSpec spec)` | — |
| Method | `StyleBoxTexture GetOrCreate(in GodotStyleBoxTextureSpec spec)` | — |
| Method | `void Clear()` | — |
| Field | `const int DefaultCapacity` | — |

### `GodotStyleBoxEmptySpec` {#type-gframework-godot-ui-godotstyleboxemptyspec}

`public readonly struct GodotStyleBoxEmptySpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `float PadBottom { get; init; }` | — |
| Property | `float PadLeft { get; init; }` | — |
| Property | `float PadRight { get; init; }` | — |
| Property | `float PadTop { get; init; }` | — |
| Method | `GodotStyleBoxEmptySpec Normalize()` | — |
| Method | `GodotStyleBoxEmptySpec Uniform(float padX, float padY)` | — |

### `GodotStyleBoxFactory` {#type-gframework-godot-ui-godotstyleboxfactory}

`public static class GodotStyleBoxFactory`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `float ApplyPaddingFloor(float padding, int borderWidth, float minClearance)` | — |
| Method | `StyleBoxEmpty CreateEmpty(float padX, float padY)` | — |
| Method | `StyleBoxEmpty CreateEmpty(in GodotStyleBoxEmptySpec spec)` | — |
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
| Method | `StyleBoxTexture CreateTexture(in GodotStyleBoxTextureSpec spec)` | — |
| Method | `Theme BuildTheme(GodotThemeTokens tokens, Font? defaultFont)` | — |

### `GodotStyleBoxSpec` {#type-gframework-godot-ui-godotstyleboxspec}

`public readonly struct GodotStyleBoxSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotStyleBoxSpec()` | — |
| Property | `bool DrawCenter { get; init; }` | — |
| Property | `bool EnforcePaddingFloor { get; init; }` | — |
| Property | `Color Background { get; init; }` | — |
| Property | `Color Border { get; init; }` | — |
| Property | `Color ShadowColor { get; init; }` | — |
| Property | `float ExpandMarginBottom { get; init; }` | — |
| Property | `float ExpandMarginLeft { get; init; }` | — |
| Property | `float ExpandMarginRight { get; init; }` | — |
| Property | `float ExpandMarginTop { get; init; }` | — |
| Property | `float PadBottom { get; init; }` | — |
| Property | `float PadLeft { get; init; }` | — |
| Property | `float PadRight { get; init; }` | — |
| Property | `float PadTop { get; init; }` | — |
| Property | `int BorderBottom { get; init; }` | — |
| Property | `int BorderLeft { get; init; }` | — |
| Property | `int BorderRight { get; init; }` | — |
| Property | `int BorderTop { get; init; }` | — |
| Property | `int CornerDetail { get; init; }` | — |
| Property | `int CornerRadius { get; init; }` | — |
| Property | `int ShadowSize { get; init; }` | — |
| Property | `Vector2 ShadowOffset { get; init; }` | — |
| Method | `GodotStyleBoxSpec Normalize()` | — |
| Method | `GodotStyleBoxSpec Uniform(Color background, Color border, int borderWidth, int cornerRadius, float padX, float padY, bool enforcePaddingFloor)` | — |

### `GodotStyleBoxTextureSpec` {#type-gframework-godot-ui-godotstyleboxtexturespec}

`public readonly struct GodotStyleBoxTextureSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotStyleBoxTextureSpec()` | — |
| Property | `bool DrawCenter { get; init; }` | — |
| Property | `Color ModulateColor { get; init; }` | — |
| Property | `float ExpandMarginBottom { get; init; }` | — |
| Property | `float ExpandMarginLeft { get; init; }` | — |
| Property | `float ExpandMarginRight { get; init; }` | — |
| Property | `float ExpandMarginTop { get; init; }` | — |
| Property | `float PadBottom { get; init; }` | — |
| Property | `float PadLeft { get; init; }` | — |
| Property | `float PadRight { get; init; }` | — |
| Property | `float PadTop { get; init; }` | — |
| Property | `float TextureMarginBottom { get; init; }` | — |
| Property | `float TextureMarginLeft { get; init; }` | — |
| Property | `float TextureMarginRight { get; init; }` | — |
| Property | `float TextureMarginTop { get; init; }` | — |
| Property | `Rect2 RegionRect { get; init; }` | — |
| Property | `StyleBoxTexture.AxisStretchMode AxisStretchHorizontal { get; init; }` | — |
| Property | `StyleBoxTexture.AxisStretchMode AxisStretchVertical { get; init; }` | — |
| Property | `Texture2D? Texture { get; init; }` | — |
| Method | `GodotStyleBoxTextureSpec Normalize()` | — |
| Method | `GodotStyleBoxTextureSpec UniformNineSlice(Texture2D? texture, float patchMargin, float padX, float padY, Rect2 regionRect, StyleBoxTexture.AxisStretchMode axisStretchHorizontal, StyleBoxTexture.AxisStretchMode axisStretchVertical)` | — |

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
| Property | `Action<Control, float>? ExitCardAnimator { get; set; }` | — |
| Property | `Action<Control, ToastMessage>? CardUpdater { get; set; }` | — |
| Property | `Control? HostControl { get; set; }` | — |
| Property | `double ExitHoldDurationSeconds { get; set; }` | — |
| Property | `float MaxCorridorHeightPx { get; set; }` | — |
| Property | `Func<ToastMessage, GodotThemeTokens, Control>? CardFactory { get; set; }` | — |
| Property | `Func<ToastSeverity, StringName?>? CardThemeVariationResolver { get; set; }` | — |
| Property | `int MaxQueuedItems { get; set; }` | — |
| Property | `int MaxVisible { get; set; }` | — |
| Property | `SafeAreaInsets CorridorInsets { get; set; }` | — |
| Property | `ToastAlignment Alignment { get; set; }` | — |
| Property | `ToastQueueController Controller { get; }` | — |
| Method | `bool Dismiss(long id)` | — |
| Method | `bool DismissByDedupeKey(string deduplicationKey)` | — |
| Method | `bool PauseExpiration(long id, bool paused)` | — |
| Method | `ToastMessage? Show(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey)` | — |
| Method | `ToastMessage? Show(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey, ToastPriority priority)` | — |
| Method | `ValueTuple<Control.LayoutPreset, Control.GrowDirection, Control.GrowDirection, BoxContainer.AlignmentMode> ResolveAlignmentLayout(ToastAlignment alignment)` | — |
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
| Field | `static readonly StringName ApplyAlignmentLayout` | Cached name for the 'ApplyAlignmentLayout' method. |
| Field | `static readonly StringName ApplyCorridorInsets` | Cached name for the 'ApplyCorridorInsets' method. |
| Field | `static readonly StringName AttachMarginContainerToHost` | Cached name for the 'AttachMarginContainerToHost' method. |
| Field | `static readonly StringName ClearAll` | Cached name for the 'ClearAll' method. |
| Field | `static readonly StringName Dismiss` | Cached name for the 'Dismiss' method. |
| Field | `static readonly StringName DismissByDedupeKey` | Cached name for the 'DismissByDedupeKey' method. |
| Field | `static readonly StringName GetOrCreateDefaultSeverityStyle` | Cached name for the 'GetOrCreateDefaultSeverityStyle' method. |
| Field | `static readonly StringName PauseExpiration` | Cached name for the 'PauseExpiration' method. |
| Field | `static readonly StringName RebuildCards` | Cached name for the 'RebuildCards' method. |
| Field | `static readonly StringName ResolveSeverityStyleIndex` | Cached name for the 'ResolveSeverityStyleIndex' method. |
| Field | `static readonly StringName SyncCards` | Cached name for the 'SyncCards' method. |
| Field | `static readonly StringName SyncCardsSinglePass` | Cached name for the 'SyncCardsSinglePass' method. |
| Field | `static readonly StringName UpdateExitingCardVisuals` | Cached name for the 'UpdateExitingCardVisuals' method. |

### `GodotToastStack.PropertyName` {#type-gframework-godot-ui-godottoaststack-propertyname}

`public class GodotToastStack.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _alignment` | Cached name for the '_alignment' field. |
| Field | `static readonly StringName _defaultSeverityStyles` | Cached name for the '_defaultSeverityStyles' field. |
| Field | `static readonly StringName _hostControl` | Cached name for the '_hostControl' field. |
| Field | `static readonly StringName _marginContainer` | Cached name for the '_marginContainer' field. |
| Field | `static readonly StringName _resyncPending` | Cached name for the '_resyncPending' field. |
| Field | `static readonly StringName _stackContainer` | Cached name for the '_stackContainer' field. |
| Field | `static readonly StringName _subscribed` | Cached name for the '_subscribed' field. |
| Field | `static readonly StringName _syncingCards` | Cached name for the '_syncingCards' field. |
| Field | `static readonly StringName Alignment` | Cached name for the 'Alignment' property. |
| Field | `static readonly StringName ExitHoldDurationSeconds` | Cached name for the 'ExitHoldDurationSeconds' property. |
| Field | `static readonly StringName HostControl` | Cached name for the 'HostControl' property. |
| Field | `static readonly StringName MaxCorridorHeightPx` | Cached name for the 'MaxCorridorHeightPx' property. |
| Field | `static readonly StringName MaxQueuedItems` | Cached name for the 'MaxQueuedItems' property. |
| Field | `static readonly StringName MaxVisible` | Cached name for the 'MaxVisible' property. |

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
| Property | `bool AutoWatchHoveredControl { get; set; }` | — |
| Property | `bool DismissOnInput { get; set; }` | — |
| Property | `bool DismissWhileDragging { get; set; }` | — |
| Property | `bool FollowCursor { get; set; }` | — |
| Property | `bool InheritThemeFromAnchor { get; set; }` | — |
| Property | `bool IsTooltipVisible { get; }` | — |
| Property | `bool UseRichTextBody { get; set; }` | — |
| Property | `bool WatchGlobalTooltipText { get; set; }` | — |
| Property | `double HoverDelaySeconds { get; set; }` | — |
| Property | `double SwitchDelaySeconds { get; set; }` | — |
| Property | `float AnchorGap { get; set; }` | — |
| Property | `float MaxWidth { get; set; }` | — |
| Property | `float MinWidth { get; set; }` | — |
| Property | `float ViewportMargin { get; set; }` | — |
| Property | `HudAvoidRectRegistry? AvoidRegistry { get; set; }` | — |
| Property | `PanelContainer? Panel { get; }` | — |
| Property | `string? BodyThemeTypeVariation { get; set; }` | — |
| Property | `string? PanelThemeTypeVariation { get; set; }` | — |
| Property | `string? TitleThemeTypeVariation { get; set; }` | — |
| Property | `Theme? OverlayTheme { get; set; }` | — |
| Property | `TooltipHoverStateMachine StateMachine { get; }` | — |
| Property | `Vector2 CursorOffset { get; set; }` | — |
| Method | `bool DetachAutoHover(Control control)` | — |
| Method | `IDisposable AttachAutoHover(Control control, Func<string> bodyProvider, Func<string?>? titleProvider, bool useRichText)` | — |
| Method | `IDisposable AttachAutoHover(Control control, string body, string? title, bool useRichText)` | — |
| Method | `Rect2 ComputeCursorAnchorRect(Vector2 cursorPosition, Vector2 cursorOffset)` | — |
| Method | `TNode? FindMatchingAutoHoverTarget<TNode>(TNode? hovered, Func<TNode, TNode?> getParent, Func<TNode, bool> isRegistered)` | — |
| Method | `ValueTuple<float, float> ComputeTooltipWidthBounds(float minWidth, float maxWidth)` | — |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Input(InputEvent event)` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void HideTooltip(object? targetKey)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void ShowAtRect(object targetKey, string body, Rect2 anchorRect, string? title)` | — |
| Method | `void ShowAtRect(object targetKey, string body, Rect2 anchorRect, string? title, bool useRichText)` | — |
| Method | `void ShowForControl(Control anchor, string body, string? title)` | — |
| Method | `void ShowForControl(Control anchor, string body, string? title, bool useRichText)` | — |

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
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Input` | Cached name for the '_Input' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName ApplyThemeToPanel` | Cached name for the 'ApplyThemeToPanel' method. |
| Field | `static readonly StringName AttachNativeTooltipPopupSuppression` | Cached name for the 'AttachNativeTooltipPopupSuppression' method. |
| Field | `static readonly StringName ComputeCursorAnchorRect` | Cached name for the 'ComputeCursorAnchorRect' method. |
| Field | `static readonly StringName CreateTooltipLabel` | Cached name for the 'CreateTooltipLabel' method. |
| Field | `static readonly StringName CreateTooltipPanel` | Cached name for the 'CreateTooltipPanel' method. |
| Field | `static readonly StringName CreateTooltipRichBodyLabel` | Cached name for the 'CreateTooltipRichBodyLabel' method. |
| Field | `static readonly StringName DetachAllAutoHover` | Cached name for the 'DetachAllAutoHover' method. |
| Field | `static readonly StringName DetachAutoHover` | Cached name for the 'DetachAutoHover' method. |
| Field | `static readonly StringName DetachNativeTooltipPopupSuppression` | Cached name for the 'DetachNativeTooltipPopupSuppression' method. |
| Field | `static readonly StringName DispatchAutoHoverTooltip` | Cached name for the 'DispatchAutoHoverTooltip' method. |
| Field | `static readonly StringName HideActiveAutoHoverTooltip` | Cached name for the 'HideActiveAutoHoverTooltip' method. |
| Field | `static readonly StringName IsInternalChild` | Cached name for the 'IsInternalChild' method. |
| Field | `static readonly StringName IsNativeTooltipPanelAndVisible` | Cached name for the 'IsNativeTooltipPanelAndVisible' method. |
| Field | `static readonly StringName OnTooltipHostChildEnteredTree` | Cached name for the 'OnTooltipHostChildEnteredTree' method. |
| Field | `static readonly StringName ResolveEffectiveTheme` | Cached name for the 'ResolveEffectiveTheme' method. |
| Field | `static readonly StringName ShouldDismissTooltipOnInput` | Cached name for the 'ShouldDismissTooltipOnInput' method. |
| Field | `static readonly StringName ShouldSuppressHoverForDragOrMouseHold` | Cached name for the 'ShouldSuppressHoverForDragOrMouseHold' method. |
| Field | `static readonly StringName ShowForControl` | Cached name for the 'ShowForControl' method. |
| Field | `static readonly StringName SyncVisualState` | Cached name for the 'SyncVisualState' method. |
| Field | `static readonly StringName UpdateAutoHoverWatch` | Cached name for the 'UpdateAutoHoverWatch' method. |

### `GodotTooltipOverlay.PropertyName` {#type-gframework-godot-ui-godottooltipoverlay-propertyname}

`public class GodotTooltipOverlay.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _activeAutoHoverTarget` | Cached name for the '_activeAutoHoverTarget' field. |
| Field | `static readonly StringName _bodyLabel` | Cached name for the '_bodyLabel' field. |
| Field | `static readonly StringName _overlayTheme` | Cached name for the '_overlayTheme' field. |
| Field | `static readonly StringName _panel` | Cached name for the '_panel' field. |
| Field | `static readonly StringName _richBodyLabel` | Cached name for the '_richBodyLabel' field. |
| Field | `static readonly StringName _titleLabel` | Cached name for the '_titleLabel' field. |
| Field | `static readonly StringName _watchGlobalTooltipText` | Cached name for the '_watchGlobalTooltipText' field. |
| Field | `static readonly StringName AnchorGap` | Cached name for the 'AnchorGap' property. |
| Field | `static readonly StringName AutoWatchHoveredControl` | Cached name for the 'AutoWatchHoveredControl' property. |
| Field | `static readonly StringName BodyThemeTypeVariation` | Cached name for the 'BodyThemeTypeVariation' property. |
| Field | `static readonly StringName CursorOffset` | Cached name for the 'CursorOffset' property. |
| Field | `static readonly StringName DismissOnInput` | Cached name for the 'DismissOnInput' property. |
| Field | `static readonly StringName DismissWhileDragging` | Cached name for the 'DismissWhileDragging' property. |
| Field | `static readonly StringName FollowCursor` | Cached name for the 'FollowCursor' property. |
| Field | `static readonly StringName HoverDelaySeconds` | Cached name for the 'HoverDelaySeconds' property. |
| Field | `static readonly StringName InheritThemeFromAnchor` | Cached name for the 'InheritThemeFromAnchor' property. |
| Field | `static readonly StringName IsTooltipVisible` | Cached name for the 'IsTooltipVisible' property. |
| Field | `static readonly StringName MaxWidth` | Cached name for the 'MaxWidth' property. |
| Field | `static readonly StringName MinWidth` | Cached name for the 'MinWidth' property. |
| Field | `static readonly StringName OverlayTheme` | Cached name for the 'OverlayTheme' property. |
| Field | `static readonly StringName Panel` | Cached name for the 'Panel' property. |
| Field | `static readonly StringName PanelThemeTypeVariation` | Cached name for the 'PanelThemeTypeVariation' property. |
| Field | `static readonly StringName SwitchDelaySeconds` | Cached name for the 'SwitchDelaySeconds' property. |
| Field | `static readonly StringName TitleThemeTypeVariation` | Cached name for the 'TitleThemeTypeVariation' property. |
| Field | `static readonly StringName UseRichTextBody` | Cached name for the 'UseRichTextBody' property. |
| Field | `static readonly StringName ViewportMargin` | Cached name for the 'ViewportMargin' property. |
| Field | `static readonly StringName WatchGlobalTooltipText` | Cached name for the 'WatchGlobalTooltipText' property. |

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

Connects native Godot input to UI navigation, focus recovery, unified hysteresis device tracking, focus policy coordination (`UiFocusPolicy`), dynamic glyph resolution, stick deadzone shaping, and decoupled buffering/coyote action hooks.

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
| Property | `ControllerGlyphFamily ActiveControllerFamily { get; }` | Gets the active gamepad glyph layout family reported by `GodotUiInputBridge.DeviceTracker`. |
| Property | `float StickInnerDeadzone { get; set; }` | Gets or sets the radial/axial stick inner deadzone threshold. |
| Property | `float StickOuterThreshold { get; set; }` | Gets or sets the stick outer saturation threshold. |
| Property | `float StickResponseExponent { get; set; }` | Gets or sets the stick response curve exponent. |
| Property | `Func<Control?>? FocusRecoveryFallback { get; set; }` | Gets or sets an optional fallback control resolver used when the previously focused control is unavailable. |
| Property | `Func<Control?>? FocusRootResolver { get; set; }` | Gets or sets an optional resolver returning the currently active top-level focus root control when `GodotUiInputBridge.FocusPolicy` is `UiFocusPolicy.GamepadOnly`. |
| Property | `Func<string, bool>? ShouldAllowCoyoteAction { get; set; }` | Gets or sets the decoupled coyote/window gate evaluated before dispatching actions. |
| Property | `Func<Task>? UnhandledCancelAsync { get; set; }` | Gets or sets the observed fallback when no UI owns Cancel, for example opening a gameplay pause menu. |
| Property | `GodotControllerFamily CurrentControllerFamily { get; }` | Gets the currently detected controller family. |
| Property | `GodotInputDeviceHysteresisTracker DeviceTracker { get; }` | Gets the unified hysteresis input device and hot-plug controller tracker backing this bridge. |
| Property | `GodotInputGlyphResolver GlyphResolver { get; }` | Gets the dynamic glyph key resolver bound to this bridge. |
| Property | `GodotUiInputBridgeController Controller { get; }` | Gets the underlying pure controller owning unified device tracking, glyph resolution, and action hooks. |
| Property | `InputDeviceContext CurrentDevice { get; }` | Inherited documentation. |
| Property | `IReadOnlyCollection<string>? BufferedActions { get; set; }` | Gets or sets optional action names forwarded to `GodotUiInputBridge.RecordBufferedInput` on non-echo press. |
| Property | `IReadOnlyList<string>? NavigationActions { get; set; }` | Gets or sets the native navigation action names that trigger automatic focus recovery when no control owns focus. When `null`, defaults to `ui_up`, `ui_down`, `ui_left`, `ui_right`, `ui_focus_next`, `ui_focus_prev`, and `ui_accept`. |
| Property | `IUiService Service { get; set; }` | Gets or sets the service belonging to this scene tree. |
| Property | `string CancelAction { get; set; }` | Gets or sets the native action name used for Back/Cancel. |
| Property | `string ConfirmAction { get; set; }` | Gets or sets the native action name used for semantic UI Confirm dispatch (default `"ui_accept"`). |
| Property | `UiFocusPolicy FocusPolicy { get; set; }` | Gets or sets the interactive control focus policy (default `UiFocusPolicy.Always`). When set to `UiFocusPolicy.GamepadOnly`, interactive controls are switched to `FocusModeEnum.All` with automatic `ScrollContainer` focus tracking on Gamepad, and restored to `FocusModeEnum.None` with non-text focus released on Keyboard/Mouse. |
| Method | `bool HasCapturingView(UiSnapshot? snapshot, UiInputAction action)` | — |
| Method | `bool ShouldBlockWorldActionInput(UiSnapshot? snapshot)` | — |
| Method | `bool ShouldBlockWorldPointerInput(UiSnapshot? snapshot)` | — |
| Method | `bool TryRecoverFocus()` | Attempts to restore GUI focus when the viewport currently has no active focus owner. Returns: `true` if focus was recovered to a valid control; otherwise `false`. |
| Method | `float ShapeAxis(float rawValue)` | Applies the configured deadzone and response curve to a single stick axis. Returns: Shaped axis value. |
| Method | `string ResolveGlyphKey(string actionName)` | Resolves the glyph key for `actionName` using the currently active controller family. Returns: Resolved glyph key. |
| Method | `Vector2 ShapeStick(Vector2 rawInput)` | Applies the configured radial deadzone and response curve to a 2D stick vector. Returns: Shaped 2D stick vector. |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void _ExitTree()` | Clears cached weak focus references and notifies runtime ownership tracking when leaving the scene tree. |
| Method | `void _Input(InputEvent inputEvent)` | Tracks active input device family, remembers focus ownership, and forwards buffered/recovery/priority UI input. |
| Method | `void _Ready()` | Keeps UI navigation available while gameplay is paused. |
| Method | `void _UnhandledInput(InputEvent inputEvent)` | Dispatches non-repeated Cancel/Confirm after native GUI controls have had their turn, and gates blocked world input. |
| Method | `void ApplyOptions(GodotUiInputBridgeOptions options)` | — |
| Method | `void RequestFocusPolicySync()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SyncFocusPolicyState()` | — |
| Event | `event EventHandler<ControllerGlyphFamilyChangedEventArgs>? ActiveControllerFamilyChanged` | Occurs when the unified `GodotUiInputBridge.DeviceTracker` detects a gamepad glyph family change. |
| Event | `event EventHandler<GodotControllerFamilyChangedEventArgs>? ControllerFamilyChanged` | Occurs when the active controller family transitions between input devices. |
| Event | `event EventHandler<InputDeviceChangedEventArgs>? DeviceChanged` | Occurs when the unified `GodotUiInputBridge.DeviceTracker` detects an active input device change. |
| Field | `const string GamepadFocusableMetaKey` | — |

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
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Input` | Cached name for the '_Input' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName _UnhandledInput` | Cached name for the '_UnhandledInput' method. |
| Field | `static readonly StringName AttachDeviceAndFocusPolicyHooks` | Cached name for the 'AttachDeviceAndFocusPolicyHooks' method. |
| Field | `static readonly StringName AttachFocusPolicyHooks` | Cached name for the 'AttachFocusPolicyHooks' method. |
| Field | `static readonly StringName AttachPendingRestoreHook` | Cached name for the 'AttachPendingRestoreHook' method. |
| Field | `static readonly StringName CaptureCurrentFocusOwner` | Cached name for the 'CaptureCurrentFocusOwner' method. |
| Field | `static readonly StringName DetachDeviceAndFocusPolicyHooks` | Cached name for the 'DetachDeviceAndFocusPolicyHooks' method. |
| Field | `static readonly StringName DetachFocusPolicyHooks` | Cached name for the 'DetachFocusPolicyHooks' method. |
| Field | `static readonly StringName DetachPendingRestoreHook` | Cached name for the 'DetachPendingRestoreHook' method. |
| Field | `static readonly StringName DisposePolicyScrollHandles` | Cached name for the 'DisposePolicyScrollHandles' method. |
| Field | `static readonly StringName FlushPendingFocusPolicySync` | Cached name for the 'FlushPendingFocusPolicySync' method. |
| Field | `static readonly StringName FlushPendingFocusRestores` | Cached name for the 'FlushPendingFocusRestores' method. |
| Field | `static readonly StringName ForwardBufferedActions` | Cached name for the 'ForwardBufferedActions' method. |
| Field | `static readonly StringName GetEffectiveNavigationActions` | Cached name for the 'GetEffectiveNavigationActions' method. |
| Field | `static readonly StringName HandleGamepadOnlyInput` | Cached name for the 'HandleGamepadOnlyInput' method. |
| Field | `static readonly StringName IsFocusableControl` | Cached name for the 'IsFocusableControl' method. |
| Field | `static readonly StringName IsFocusRecoveryTrigger` | Cached name for the 'IsFocusRecoveryTrigger' method. |
| Field | `static readonly StringName IsGamepadOnlyInteractiveControl` | Cached name for the 'IsGamepadOnlyInteractiveControl' method. |
| Field | `static readonly StringName IsTextInputControl` | Cached name for the 'IsTextInputControl' method. |
| Field | `static readonly StringName NotifyExitedTree` | Cached name for the 'NotifyExitedTree' method. |
| Field | `static readonly StringName OnFocusPolicyChanged` | Cached name for the 'OnFocusPolicyChanged' method. |
| Field | `static readonly StringName OnFocusPolicyTreeNodeChanged` | Cached name for the 'OnFocusPolicyTreeNodeChanged' method. |
| Field | `static readonly StringName OnFocusPolicyViewportFocusChanged` | Cached name for the 'OnFocusPolicyViewportFocusChanged' method. |
| Field | `static readonly StringName ReleaseNonTextFocus` | Cached name for the 'ReleaseNonTextFocus' method. |
| Field | `static readonly StringName RequestFocusPolicySync` | Cached name for the 'RequestFocusPolicySync' method. |
| Field | `static readonly StringName ResolveActiveFocusRoot` | Cached name for the 'ResolveActiveFocusRoot' method. |
| Field | `static readonly StringName ResolveGlyphKey` | Cached name for the 'ResolveGlyphKey' method. |
| Field | `static readonly StringName ShapeAxis` | Cached name for the 'ShapeAxis' method. |
| Field | `static readonly StringName ShapeStick` | Cached name for the 'ShapeStick' method. |
| Field | `static readonly StringName ShouldDeferConfirmToFocusedControl` | Cached name for the 'ShouldDeferConfirmToFocusedControl' method. |
| Field | `static readonly StringName ShouldSwallowWorldEvent` | Cached name for the 'ShouldSwallowWorldEvent' method. |
| Field | `static readonly StringName SyncFocusPolicyState` | Cached name for the 'SyncFocusPolicyState' method. |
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
| Field | `static readonly StringName _cachedNavigationActions` | Cached name for the '_cachedNavigationActions' field. |
| Field | `static readonly StringName _pendingRestoreQueued` | Cached name for the '_pendingRestoreQueued' field. |
| Field | `static readonly StringName _policyDeviceHooked` | Cached name for the '_policyDeviceHooked' field. |
| Field | `static readonly StringName _policyHookedTree` | Cached name for the '_policyHookedTree' field. |
| Field | `static readonly StringName _policyHookedViewport` | Cached name for the '_policyHookedViewport' field. |
| Field | `static readonly StringName _policySyncQueued` | Cached name for the '_policySyncQueued' field. |
| Field | `static readonly StringName ActiveControllerFamily` | Cached name for the 'ActiveControllerFamily' property. |
| Field | `static readonly StringName CancelAction` | Cached name for the 'CancelAction' property. |
| Field | `static readonly StringName ConfirmAction` | Cached name for the 'ConfirmAction' property. |
| Field | `static readonly StringName CurrentControllerFamily` | Cached name for the 'CurrentControllerFamily' property. |
| Field | `static readonly StringName DispatchInInputPhase` | Cached name for the 'DispatchInInputPhase' property. |
| Field | `static readonly StringName EnableFocusRecovery` | Cached name for the 'EnableFocusRecovery' property. |
| Field | `static readonly StringName FocusPolicy` | Cached name for the 'FocusPolicy' property. |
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
| Constructor | `GodotUiInputBridgeController(GodotInputGlyphResolver? glyphResolver, GodotInputDeviceHysteresisTracker? deviceTracker)` | — |
| Property | `Action<string, double>? RecordBufferedInput { get; set; }` | — |
| Property | `Action<string, GodotControllerFamily>? OnActionDispatched { get; set; }` | — |
| Property | `ControllerGlyphFamily ActiveControllerFamily { get; }` | — |
| Property | `float StickInnerDeadzone { get; set; }` | — |
| Property | `float StickOuterThreshold { get; set; }` | — |
| Property | `float StickResponseExponent { get; set; }` | — |
| Property | `Func<string, bool>? ShouldAllowCoyoteAction { get; set; }` | — |
| Property | `GodotControllerFamily CurrentControllerFamily { get; }` | — |
| Property | `GodotInputDeviceHysteresisTracker DeviceTracker { get; }` | — |
| Property | `GodotInputGlyphResolver GlyphResolver { get; }` | — |
| Property | `InputDeviceContext CurrentDevice { get; }` | Inherited documentation. |
| Property | `UiFocusPolicy FocusPolicy { get; set; }` | — |
| Method | `bool NotifyActionPressed(string actionName, double timestampSeconds)` | — |
| Method | `bool NotifyGamepadInput(int deviceIndex, string? joyName, string? joyGuid)` | — |
| Method | `bool NotifyKeyboardMouseInput()` | — |
| Method | `bool ProcessGamepadAxisMotion(int deviceIndex, float axisValue, string? joyName, string? joyGuid)` | — |
| Method | `bool ProcessInputEvent(InputEvent inputEvent)` | — |
| Method | `bool ProcessMouseMotion(float relativeX, float relativeY)` | — |
| Method | `bool ShouldEnableInteractiveFocus(UiFocusPolicy policy, InputDeviceKind deviceKind)` | — |
| Method | `bool ShouldRecoverFocusOnNavigation(UiFocusPolicy policy, InputDeviceKind deviceKind, bool enableFocusRecovery)` | — |
| Method | `bool TryRecoverFocus(bool hasActiveFocus, Func<bool> tryFocusPreferred, Func<bool>? tryFocusFallback)` | — |
| Method | `float ShapeAxis(float rawValue)` | — |
| Method | `string ResolveGlyphKey(string actionName)` | — |
| Method | `Vector2 ShapeStick(Vector2 rawInput)` | — |
| Method | `void HandleJoyConnectionChanged(long device, bool connected, string? joyName, string? joyGuid)` | — |
| Event | `event EventHandler<ControllerGlyphFamilyChangedEventArgs>? ActiveControllerFamilyChanged` | — |
| Event | `event EventHandler<GodotControllerFamilyChangedEventArgs>? ControllerFamilyChanged` | — |
| Event | `event EventHandler<InputDeviceChangedEventArgs>? DeviceChanged` | — |

### `GodotUiInputBridgeOptions` {#type-gframework-godot-ui-godotuiinputbridgeoptions}

`public sealed class GodotUiInputBridgeOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiInputBridgeOptions()` | — |
| Property | `Action<Func<Task>>? RunAction { get; set; }` | — |
| Property | `Action<GodotUiInputBridge>? Configure { get; set; }` | — |
| Property | `Action<string, double>? RecordBufferedInput { get; set; }` | — |
| Property | `bool DispatchInInputPhase { get; set; }` | — |
| Property | `bool EnableFocusRecovery { get; set; }` | — |
| Property | `bool GateWorldInput { get; set; }` | — |
| Property | `float? StickInnerDeadzone { get; set; }` | — |
| Property | `float? StickOuterThreshold { get; set; }` | — |
| Property | `float? StickResponseExponent { get; set; }` | — |
| Property | `Func<Control?>? FocusRecoveryFallback { get; set; }` | — |
| Property | `Func<Control?>? FocusRootResolver { get; set; }` | — |
| Property | `Func<string, bool>? ShouldAllowCoyoteAction { get; set; }` | — |
| Property | `Func<Task>? UnhandledCancelAsync { get; set; }` | — |
| Property | `GodotInputDeviceSwitchOptions? DeviceSwitchOptions { get; set; }` | — |
| Property | `IReadOnlyCollection<string>? BufferedActions { get; set; }` | — |
| Property | `IReadOnlyList<string>? NavigationActions { get; set; }` | — |
| Property | `string CancelAction { get; set; }` | — |
| Property | `string ConfirmAction { get; set; }` | — |
| Property | `UiFocusPolicy FocusPolicy { get; set; }` | — |

### `GodotUiLayoutMeasure` {#type-gframework-godot-ui-godotuilayoutmeasure}

`public static class GodotUiLayoutMeasure`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `float ComputeConvergedRichTextHeight(float pass1ContentHeight, float pass2ContentHeight, float minHeight)` | — |
| Method | `float ComputeEffectiveViewportHeightPx(float logicalViewportHeightPx, int windowHeightPx, bool isSubViewport, bool isHeadless, float referenceHeightPx)` | — |
| Method | `float ComputeEffectiveViewportHeightPx(Vector2 logicalViewportSizePx, Vector2I windowSizePx, Window.ContentScaleAspectEnum contentScaleAspect, bool isSubViewport, bool isHeadless, float referenceHeightPx)` | — |
| Method | `float ComputePreservedHeight(float currentHeight, float customMinHeight, float combinedMinHeight)` | — |
| Method | `float ComputeWrappedWidth(float targetWidth, float customMinWidth, float scaleX)` | — |
| Method | `float MeasurePanelHeightForWidth(PanelContainer panel, float panelWidth, float minHeight)` | — |
| Method | `float MeasureRichTextHeightForWidth(RichTextLabel label, float width, float minHeight)` | — |
| Method | `float ResolveEffectiveViewportHeightPx(Viewport? viewport, float referenceHeightPx)` | — |
| Method | `float ResolveModalTierWidth(ModalWidthTier tier, float viewportWidth, float margin)` | — |
| Method | `Rect2 ClampAndResetModal(Control modal, float margin, bool center)` | — |
| Method | `Rect2 ClampAndResetModal(Control modal, ModalWidthTier widthTier, float preferredHeight, float margin, bool center)` | — |
| Method | `Rect2 ClampAndResetModal(Control modal, Vector2 preferredSize, float margin, bool center)` | — |
| Method | `Rect2 ComputeCenteredModalRect(Vector2 viewportSize, Vector2 preferredSize, float margin)` | — |
| Method | `Rect2 ComputeCenteredModalRect(Vector2 viewportSize, Vector2 preferredSize, SafeAreaInsets viewportInsets)` | — |
| Method | `Rect2 ComputeClampedModalRect(Vector2 viewportSize, Vector2 preferredSize, Vector2 currentPosition, float margin, bool center)` | — |
| Method | `Rect2 ComputeClampedPopoverRect(Rect2 anchorRect, Vector2 contentSize, Rect2 viewportRect, float margin, float gap)` | — |
| Method | `Rect2 ComputeClampedPopoverRect(Rect2 anchorRect, Vector2 contentSize, Rect2 viewportRect, PopoverPlacement placement, float margin, float gap)` | — |
| Method | `Rect2 ComputeClampedPopoverRect(Rect2 anchorRect, Vector2 contentSize, Rect2 viewportRect, PopoverPlacement placement, SafeAreaInsets viewportInsets, float gap)` | — |
| Method | `Rect2 ResolveLogicalViewportRect(Control control)` | — |
| Method | `ValueTuple<float, float> GetModalWidthBounds(ModalWidthTier tier)` | — |
| Method | `Vector2 ComputeLogicalViewportSize(Vector2 visibleRectSize, Vector2I viewportPixelSize, float contentScaleFactor, bool isSubViewport)` | — |
| Method | `Vector2 ComputeLogicalViewportSize(Vector2 visibleRectSize, Vector2I windowSize, float contentScaleFactor)` | — |
| Method | `Vector2 ResolveLogicalViewportSize(Control control)` | — |
| Method | `void SyncWrappedLabelWidth(Label label, float targetWidth)` | — |
| Method | `void SyncWrappedLabelWidths(Control root, float availableWidth)` | — |
| Method | `void SyncWrappedLabelWidths(Control root, float availableWidth, bool includeHiddenRoot)` | — |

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
| Method | `Tween CreateUiTween(Node owner)` | — |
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

### `GodotUiMotionTokens` {#type-gframework-godot-ui-godotuimotiontokens}

`public static class GodotUiMotionTokens`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `const double DrawerCollapseDurationSeconds` | — |
| Field | `const double DrawerExpandDurationSeconds` | — |
| Field | `const double EntranceDurationSeconds` | — |
| Field | `const double HoverDurationSeconds` | — |
| Field | `const double PopupDurationSeconds` | — |
| Field | `const double PressDurationSeconds` | — |
| Field | `const double PulseHighlightDurationSeconds` | — |
| Field | `const double StaggerStepSeconds` | — |
| Field | `const float HoverCardHideGraceSeconds` | — |
| Field | `const float HoverCardShowDelaySeconds` | — |
| Field | `const float PopupInitialScale` | — |
| Field | `const Tween.EaseType StandardEase` | — |
| Field | `const Tween.TransitionType PopupTransition` | — |
| Field | `const Tween.TransitionType StandardTransition` | — |

### `GodotUiRegistrationExtensions` {#type-gframework-godot-ui-godotuiregistrationextensions}

`public static class GodotUiRegistrationExtensions`

Registers ordinary Control factories and PackedScene resources without generated page-provider code.

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Task<IAsyncDisposable> MountExternalControlAsync(IUiService service, Control control, UiRouteOptions? options, bool ownsControl, string? routeKey, CancellationToken cancellationToken)` | — |
| Method | `UiRoute RegisterGodotRetained(UiRegistry registry, string routeKey, Control instance, UiRouteOptions? options, bool ownsControl)` | — |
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
| Method | `void RegisterGodotRetained(UiRegistry registry, UiRoute route, Control instance, Action<UiViewContext>? onBind, bool ownsControl)` | — |
| Method | `void RegisterGodotRetained(UiRegistry registry, UiRoute route, Func<UiViewContext, Control> create, Action<Control, UiViewContext>? onRebind, bool ownsControl)` | — |
| Method | `void RegisterGodotRetained<TArgs>(UiRegistry registry, UiRoute<TArgs> route, Control instance, Action<TArgs, UiViewContext>? onBind, bool ownsControl)` | — |
| Method | `void RegisterGodotRetained<TArgs>(UiRegistry registry, UiRoute<TArgs> route, Func<TArgs, UiViewContext, Control> create, Action<Control, TArgs, UiViewContext>? onRebind, bool ownsControl)` | — |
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
| Property | `GodotUiInputBridge? InputBridge { get; set; }` | — |
| Property | `GodotUiRootOptions Options { get; set; }` | — |
| Property | `IReadOnlyList<Control> PersistentOverlays { get; }` | — |
| Property | `IUiService? UiService { get; set; }` | — |
| Property | `Node? SceneMountRoot { get; set; }` | — |
| Method | `bool ClearRouteScrim(string routeKey)` | — |
| Method | `bool DetachPersistentOverlay(Control overlay, bool queueFree)` | — |
| Method | `CanvasLayer GetOrCreatePersistentOverlayLayer()` | — |
| Method | `object? CaptureFocus()` | Inherited documentation. |
| Method | `ValueTuple<bool, Color, bool> ResolveScrimPolicy(UiRouteOptions routeOptions, GodotUiRootOptions? rootOptions, GodotUiRouteScrimOptions? routeScrim)` | — |
| Method | `void _Input(InputEvent event)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void Attach(IUiView view, int layer, long order)` | Inherited documentation. |
| Method | `void AttachPersistentOverlay(Control overlay)` | — |
| Method | `void ClearPersistentOverlays(bool queueFree)` | — |
| Method | `void ConfigureRouteScrim(string routeKey, Color? scrimColor, bool? dismissOnClick, bool? enabled)` | — |
| Method | `void ConfigureRouteScrim(string routeKey, GodotUiRouteScrimOptions scrimOptions)` | — |
| Method | `void Detach(IUiView view)` | Inherited documentation. |
| Method | `void Focus(IUiView view)` | Inherited documentation. |
| Method | `void RestoreFocus(object? bookmark)` | Inherited documentation. |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Field | `const int DefaultPersistentOverlayLayer` | — |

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
| Field | `static readonly StringName AttachPersistentOverlay` | Cached name for the 'AttachPersistentOverlay' method. |
| Field | `static readonly StringName CleanupPersistentOverlay` | Cached name for the 'CleanupPersistentOverlay' method. |
| Field | `static readonly StringName ClearOwnedInputBridge` | Cached name for the 'ClearOwnedInputBridge' method. |
| Field | `static readonly StringName ClearPersistentOverlays` | Cached name for the 'ClearPersistentOverlays' method. |
| Field | `static readonly StringName ClearRouteScrim` | Cached name for the 'ClearRouteScrim' method. |
| Field | `static readonly StringName DetachPersistentOverlay` | Cached name for the 'DetachPersistentOverlay' method. |
| Field | `static readonly StringName FindTopVisibleControl` | Cached name for the 'FindTopVisibleControl' method. |
| Field | `static readonly StringName FindTopVisibleModalControl` | Cached name for the 'FindTopVisibleModalControl' method. |
| Field | `static readonly StringName GetOrCreateLayer` | Cached name for the 'GetOrCreateLayer' method. |
| Field | `static readonly StringName GetOrCreatePersistentOverlayLayer` | Cached name for the 'GetOrCreatePersistentOverlayLayer' method. |
| Field | `static readonly StringName PruneDeadPersistentOverlays` | Cached name for the 'PruneDeadPersistentOverlays' method. |
| Field | `static readonly StringName ResolvePersistentOverlayCleanup` | Cached name for the 'ResolvePersistentOverlayCleanup' method. |
| Field | `static readonly StringName TryDeferInactiveFocusModeRestore` | Cached name for the 'TryDeferInactiveFocusModeRestore' method. |
| Field | `static readonly StringName TryResolveActiveFocusRoot` | Cached name for the 'TryResolveActiveFocusRoot' method. |

### `GodotUiRoot.PropertyName` {#type-gframework-godot-ui-godotuiroot-propertyname}

`public class GodotUiRoot.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _inputBridge` | Cached name for the '_inputBridge' field. |
| Field | `static readonly StringName _persistentOverlayLayer` | Cached name for the '_persistentOverlayLayer' field. |
| Field | `static readonly StringName EnableModalFocusTrap` | Cached name for the 'EnableModalFocusTrap' property. |
| Field | `static readonly StringName InputBridge` | Cached name for the 'InputBridge' property. |
| Field | `static readonly StringName RawInputBridge` | Cached name for the 'RawInputBridge' property. |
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
| Property | `int PersistentOverlayLayer { get; set; }` | — |

### `GodotUiRouteScrimOptions` {#type-gframework-godot-ui-godotuiroutescrimoptions}

`public sealed class GodotUiRouteScrimOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiRouteScrimOptions(Color? ScrimColor, bool? DismissOnClick, bool? Enabled)` | — |
| Property | `bool? DismissOnClick { get; init; }` | — |
| Property | `bool? Enabled { get; init; }` | — |
| Property | `Color? ScrimColor { get; init; }` | — |

### `GodotUiThemeExtensions` {#type-gframework-godot-ui-godotuithemeextensions}

`public static class GodotUiThemeExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool ApplyScrollPadding(ScrollContainer scrollContainer, int paddingRight, int paddingLeft, int paddingTop, int paddingBottom)` | — |
| Method | `bool TryParseHexColor(string? hex, out Color color)` | — |
| Method | `GridContainer ApplySeparation(GridContainer container, int horizontal, int vertical)` | — |
| Method | `GridContainer ApplySeparation(GridContainer container, int separation)` | — |
| Method | `MarginContainer ApplyMargins(MarginContainer container, int all)` | — |
| Method | `MarginContainer ApplyMargins(MarginContainer container, int horizontal, int vertical)` | — |
| Method | `MarginContainer ApplyMargins(MarginContainer container, int left, int top, int right, int bottom)` | — |
| Method | `MarginContainer ApplyMargins(MarginContainer container, SafeAreaInsets insets)` | — |
| Method | `MarginContainer ApplyScrollPadding(MarginContainer contentHost, int paddingRight, int paddingLeft, int paddingTop, int paddingBottom)` | — |
| Method | `string ToHex(Color color, bool includeAlpha)` | — |
| Method | `TContainer ApplySeparation<TContainer>(TContainer container, int separation)` | — |
| Method | `TControl ApplyTextOutline<TControl>(TControl control, int outlineSize, Color outlineColor)` | — |
| Method | `TControl ApplyTextShadow<TControl>(TControl control, Color shadowColor, int offsetX, int offsetY, int outlineSize)` | — |

### `GodotUiView` {#type-gframework-godot-ui-godotuiview}

`public sealed class GodotUiView`

Owns a Godot Control instance and preserves its authored input settings across activation changes.

> The UI service disposes this lease on the Godot thread. Scene scripts never need a page-provider interface.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotUiView(Control control, UiRouteOptions options)` | Creates an owned lease around a detached scene. |
| Constructor | `GodotUiView(Control control, UiRouteOptions options, bool ownsControl, string? routeKey)` | Creates a native view wrapper with explicit ownership and route key metadata. |
| Property | `bool IsActive { get; }` | Gets whether this view is currently interactive and not covered by a higher modal view. |
| Property | `bool IsAlive { get; }` | Inherited documentation. |
| Property | `bool OwnsControl { get; }` | Gets whether this view owns the underlying `GodotUiView.Control` and frees it via `Node.QueueFree()` when disposed (including during `UiService.StopAsync()` for retained views). |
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

### `HoverCardDelayController` {#type-gframework-godot-ui-hovercarddelaycontroller}

`public sealed class HoverCardDelayController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HoverCardDelayController(float showDelaySeconds, float hideGraceSeconds)` | — |
| Property | `bool IsVisible { get; }` | — |
| Property | `float HideGraceSeconds { get; }` | — |
| Property | `float ShowDelaySeconds { get; }` | — |
| Property | `string? ActiveKey { get; }` | — |
| Property | `string? PendingKey { get; }` | — |
| Method | `bool HideImmediately()` | — |
| Method | `bool OnTriggerEnter(string key)` | — |
| Method | `bool Step(float deltaSeconds)` | — |
| Method | `void OnTriggerLeave(string key)` | — |
| Method | `void SetPointerInsideCard(bool inside)` | — |

### `HoverCardHost` {#type-gframework-godot-ui-hovercardhost}

`public sealed class HoverCardHost`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HoverCardHost()` | — |
| Constructor | `HoverCardHost(float showDelaySeconds, float hideGraceSeconds)` | — |
| Property | `HoverCardDelayController DelayController { get; }` | — |
| Method | `IDisposable AttachTrigger(Control trigger, string cardKey, Action populateContent)` | — |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void HideCardNow()` | — |

### `HoverCardHost.MethodName` {#type-gframework-godot-ui-hovercardhost-methodname}

`public class HoverCardHost.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName ApplyVisibilityFromController` | Cached name for the 'ApplyVisibilityFromController' method. |
| Field | `static readonly StringName EnsureHostSignalsWired` | Cached name for the 'EnsureHostSignalsWired' method. |
| Field | `static readonly StringName HideCardNow` | Cached name for the 'HideCardNow' method. |
| Field | `static readonly StringName OnCardMouseEntered` | Cached name for the 'OnCardMouseEntered' method. |
| Field | `static readonly StringName OnCardMouseExited` | Cached name for the 'OnCardMouseExited' method. |
| Field | `static readonly StringName UnwireHostSignals` | Cached name for the 'UnwireHostSignals' method. |

### `HoverCardHost.PropertyName` {#type-gframework-godot-ui-hovercardhost-propertyname}

`public class HoverCardHost.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _hostSignalsWired` | Cached name for the '_hostSignalsWired' field. |

### `HoverCardHost.SignalName` {#type-gframework-godot-ui-hovercardhost-signalname}

`public class HoverCardHost.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `HudAvoidRectRegistry` {#type-gframework-godot-ui-hudavoidrectregistry}

`public sealed class HudAvoidRectRegistry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HudAvoidRectRegistry()` | — |
| Property | `int Count { get; }` | — |
| Method | `bool Unregister(string regionId)` | — |
| Method | `IReadOnlyList<Rect2> CollectActiveRects()` | — |
| Method | `Rect2 ResolveAvoidedRect(Rect2 candidate, Rect2 viewportRect, float margin)` | — |
| Method | `void Clear()` | — |
| Method | `void Register(string regionId, Func<Rect2?> rectProvider)` | — |
| Method | `void SetRect(string regionId, Rect2 rect)` | — |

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

### `InlineConfirmButtonController` {#type-gframework-godot-ui-inlineconfirmbuttoncontroller}

`public sealed class InlineConfirmButtonController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InlineConfirmButtonController(float confirmWindowSeconds)` | — |
| Property | `bool IsArmed { get; }` | — |
| Property | `float ConfirmWindowSeconds { get; }` | — |
| Property | `float RemainingSeconds { get; }` | — |
| Method | `bool ConfirmOrArm()` | — |
| Method | `bool Step(float deltaSeconds)` | — |
| Method | `void Arm()` | — |
| Method | `void Reset()` | — |
| Event | `event EventHandler? StateChanged` | — |

### `ModalWidthTier` {#type-gframework-godot-ui-modalwidthtier}

`public enum ModalWidthTier`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Compact` | — |
| Field | `ExtraWide` | — |
| Field | `Standard` | — |
| Field | `Wide` | — |

### `NineSliceButtonChrome` {#type-gframework-godot-ui-nineslicebuttonchrome}

`public static class NineSliceButtonChrome`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `NineSliceValidationResult Validate(Vector2 textureSize, NineSliceMargins textureMargins, NineSliceMargins contentMargins, bool isRecessedSurface, bool focusDrawCenter)` | — |
| Method | `StyleBoxFlat CreateHollowFocusBox(Color borderColor, NineSliceMargins contentMargins, int borderWidth, int cornerRadius)` | — |
| Method | `StyleBoxTexture CreateStateStyleBox(Texture2D texture, NineSliceMargins textureMargins, NineSliceMargins contentMargins)` | — |
| Method | `void EnforceMinimumSize(Control control, NineSliceMargins textureMargins)` | — |

### `NineSliceMargins` {#type-gframework-godot-ui-nineslicemargins}

`public readonly struct NineSliceMargins`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NineSliceMargins(float Left, float Top, float Right, float Bottom)` | — |
| Property | `bool IsValid { get; }` | — |
| Property | `float Bottom { get; init; }` | — |
| Property | `float HorizontalSum { get; }` | — |
| Property | `float Left { get; init; }` | — |
| Property | `float Right { get; init; }` | — |
| Property | `float Top { get; init; }` | — |
| Property | `float VerticalSum { get; }` | — |
| Method | `NineSliceMargins Symmetric(float horizontal, float vertical)` | — |
| Method | `NineSliceMargins Uniform(float all)` | — |

### `NineSliceValidationResult` {#type-gframework-godot-ui-nineslicevalidationresult}

`public readonly struct NineSliceValidationResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `NineSliceValidationResult(bool IsValid, Vector2 MinControlSize, string? FailureReason)` | — |
| Property | `bool IsValid { get; init; }` | — |
| Property | `string? FailureReason { get; init; }` | — |
| Property | `Vector2 MinControlSize { get; init; }` | — |

### `PopoverPlacement` {#type-gframework-godot-ui-popoverplacement}

`public enum PopoverPlacement`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AboveOrBelow` | — |
| Field | `BelowOrAbove` | — |
| Field | `LeftOrRight` | — |
| Field | `RightOrLeft` | — |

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

### `SafeOptionButton` {#type-gframework-godot-ui-safeoptionbutton}

`public static class SafeOptionButton`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `int ComputeMaxPopupHeight(float viewportHeight, float viewportRatio, float maxHeightPx)` | — |
| Method | `void Configure(OptionButton option, float width, float maxPopupViewportRatio, float maxPopupHeight, bool fitToLongestItem, bool expandFill, bool syncSelectedTooltip)` | — |
| Method | `void SyncSelectedItemTooltip(OptionButton option)` | — |

### `SegmentedChoiceBar` {#type-gframework-godot-ui-segmentedchoicebar}

`public sealed class SegmentedChoiceBar`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SegmentedChoiceBar()` | — |
| Constructor | `SegmentedChoiceBar(StringName? barVariation, StringName? itemVariation, Vector2? minButtonSize, BoxContainer.AlignmentMode alignment)` | — |
| Constructor | `SegmentedChoiceBar(StringName? barVariation, StringName? itemVariation, Vector2? minButtonSize, BoxContainer.AlignmentMode alignment, bool expandItems)` | — |
| Property | `bool ExpandItems { get; set; }` | — |
| Property | `int ActiveIndex { get; }` | — |
| Property | `int ChoiceCount { get; }` | — |
| Property | `IReadOnlyList<Button> Buttons { get; }` | — |
| Property | `StringName? ItemVariation { get; set; }` | — |
| Property | `Vector2 MinButtonSize { get; set; }` | — |
| Method | `bool SelectById(string choiceId)` | — |
| Method | `Button AddChoice(string choiceId, string title, string? nodeName)` | — |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void ClearChoices()` | — |
| Method | `void SetAllDisabled(bool disabled)` | — |
| Method | `void SetChoiceDirty(string choiceId, bool isDirty)` | — |
| Method | `void SetChoiceDisabled(int index, bool disabled)` | — |
| Method | `void SetChoiceTitle(int index, string title)` | — |
| Method | `void SetChoiceTooltip(int index, string? tooltip)` | — |
| Method | `void SetSelectedIndex(int index)` | — |
| Event | `event EventHandler? ChoiceSelected` | — |

### `SegmentedChoiceBar.MethodName` {#type-gframework-godot-ui-segmentedchoicebar-methodname}

`public class SegmentedChoiceBar.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName AddChoice` | Cached name for the 'AddChoice' method. |
| Field | `static readonly StringName ClearChoices` | Cached name for the 'ClearChoices' method. |
| Field | `static readonly StringName FlushFocusChain` | Cached name for the 'FlushFocusChain' method. |
| Field | `static readonly StringName OnButtonPressed` | Cached name for the 'OnButtonPressed' method. |
| Field | `static readonly StringName ResolveItemHorizontalSizeFlags` | Cached name for the 'ResolveItemHorizontalSizeFlags' method. |
| Field | `static readonly StringName ScheduleFocusChainRefresh` | Cached name for the 'ScheduleFocusChainRefresh' method. |
| Field | `static readonly StringName SelectById` | Cached name for the 'SelectById' method. |
| Field | `static readonly StringName SetAllDisabled` | Cached name for the 'SetAllDisabled' method. |
| Field | `static readonly StringName SetChoiceDirty` | Cached name for the 'SetChoiceDirty' method. |
| Field | `static readonly StringName SetChoiceDisabled` | Cached name for the 'SetChoiceDisabled' method. |
| Field | `static readonly StringName SetChoiceTitle` | Cached name for the 'SetChoiceTitle' method. |
| Field | `static readonly StringName SetChoiceTooltip` | Cached name for the 'SetChoiceTooltip' method. |
| Field | `static readonly StringName SetSelectedIndex` | Cached name for the 'SetSelectedIndex' method. |
| Field | `static readonly StringName ShouldEmitChoiceSelected` | Cached name for the 'ShouldEmitChoiceSelected' method. |

### `SegmentedChoiceBar.PropertyName` {#type-gframework-godot-ui-segmentedchoicebar-propertyname}

`public class SegmentedChoiceBar.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _activeIndex` | Cached name for the '_activeIndex' field. |
| Field | `static readonly StringName _expandItems` | Cached name for the '_expandItems' field. |
| Field | `static readonly StringName _focusChainDirty` | Cached name for the '_focusChainDirty' field. |
| Field | `static readonly StringName _focusChainFlushQueued` | Cached name for the '_focusChainFlushQueued' field. |
| Field | `static readonly StringName ActiveIndex` | Cached name for the 'ActiveIndex' property. |
| Field | `static readonly StringName ChoiceCount` | Cached name for the 'ChoiceCount' property. |
| Field | `static readonly StringName ExpandItems` | Cached name for the 'ExpandItems' property. |
| Field | `static readonly StringName ItemVariation` | Cached name for the 'ItemVariation' property. |
| Field | `static readonly StringName MinButtonSize` | Cached name for the 'MinButtonSize' property. |

### `SegmentedChoiceBar.SignalName` {#type-gframework-godot-ui-segmentedchoicebar-signalname}

`public class SegmentedChoiceBar.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `ToastAlignment` {#type-gframework-godot-ui-toastalignment}

`public enum ToastAlignment`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `BottomCenter` | — |
| Field | `BottomLeft` | — |
| Field | `BottomRight` | — |
| Field | `TopCenter` | — |
| Field | `TopLeft` | — |
| Field | `TopRight` | — |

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
| Property | `double ExitHoldDurationSeconds { get; set; }` | — |
| Property | `float DefaultEstimatedItemHeightPx { get; set; }` | — |
| Property | `float ItemSpacingPx { get; set; }` | — |
| Property | `float MaxCorridorHeightPx { get; set; }` | — |
| Property | `int ActiveCount { get; }` | — |
| Property | `int ExitingCount { get; }` | — |
| Property | `int MaxQueuedItems { get; set; }` | — |
| Property | `int MaxVisible { get; set; }` | — |
| Property | `int OccupiedSlotCount { get; }` | — |
| Property | `int QueuedCount { get; }` | — |
| Property | `IReadOnlyList<ToastMessage> ActiveMessages { get; }` | — |
| Property | `IReadOnlyList<ToastMessage> ExitingMessages { get; }` | — |
| Property | `IReadOnlyList<ToastMessage> QueuedMessages { get; }` | — |
| Method | `bool CompleteExitHold(long id)` | — |
| Method | `bool Dismiss(long id)` | — |
| Method | `bool DismissByDedupeKey(string deduplicationKey)` | — |
| Method | `bool PauseExpiration(long id, bool paused)` | — |
| Method | `bool Update(double deltaSeconds)` | — |
| Method | `float ComputeOccupiedCorridorHeightPx()` | — |
| Method | `ToastMessage? Enqueue(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey)` | — |
| Method | `ToastMessage? Enqueue(string text, ToastSeverity severity, double? durationSeconds, string? deduplicationKey, ToastPriority priority)` | — |
| Method | `void Clear()` | — |
| Method | `void ReportItemHeight(long id, float heightPx)` | — |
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
| Property | `bool ActiveIsRichText { get; }` | — |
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
| Method | `bool RequestShow(object targetKey, string body, Rect2 anchorRect, string? title, bool isRichText)` | — |
| Method | `bool Update(double deltaSeconds)` | — |
| Method | `Rect2 ComputeSnappedRect(Rect2 anchorRect, Vector2 contentSize, Rect2 viewportRect, float margin, float gap)` | — |

### `Ui` {#type-gframework-godot-ui-ui}

`public static class Ui`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `Button Button(StringName? variation, string? text, Action? onPressed, Vector2? minSize, bool toggleMode)` | — |
| Method | `CenterContainer Center(bool fullRect)` | — |
| Method | `Control Spacer(bool expandX, bool expandY)` | — |
| Method | `HBoxContainer HBox(StringName? variation, bool expandFill, BoxContainer.AlignmentMode alignment)` | — |
| Method | `Label Label(StringName? variation, HorizontalAlignment alignment, string? text)` | — |
| Method | `Label TabularLabel(StringName? variation, HorizontalAlignment alignment, string? sampleTextForMinWidth, FontFile? fontFile)` | — |
| Method | `Label WrappedLabel(StringName? variation, string? text)` | — |
| Method | `MarginContainer Margin(StringName? variation, bool expandFill)` | — |
| Method | `OptionButton Dropdown(float width, Action<int>? onSelected, StringName? variation)` | — |
| Method | `PanelContainer Panel(StringName? variation, bool expandFill)` | — |
| Method | `RichTextLabel WrappedRichText(StringName? variation, string? bbcode)` | — |
| Method | `UiSafeScroll SafeScroll(StringName? marginVariation, out VBoxContainer body, StringName? contentVariation, bool expandFill)` | — |
| Method | `ValueTuple<HBoxContainer, Label> FormRow(Node parent, string labelOrKey, Control editor, UiSubscriptionScope? scope, ILocalizationService? localization, FormFieldRole role, StringName? rowVariation, StringName? labelVariation)` | — |
| Method | `VBoxContainer VBox(StringName? variation, bool expandFill)` | — |
| Method | `void LockWidthToSample(Label label, string sampleText, float extraPaddingPx)` | — |

### `UiControlExtensions` {#type-gframework-godot-ui-uicontrolextensions}

`public static class UiControlExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `TControl AddTo<TControl>(TControl control, Node parent)` | — |
| Method | `TControl WithMinSize<TControl>(TControl control, float width, float height)` | — |
| Method | `TControl WithMinSize<TControl>(TControl control, Vector2 minSize)` | — |
| Method | `TControl WithMouseFilter<TControl>(TControl control, Control.MouseFilterEnum filter)` | — |
| Method | `TControl WithName<TControl>(TControl control, string name)` | — |
| Method | `TControl WithTooltip<TControl>(TControl control, string? tooltip)` | — |
| Method | `TControl WithVariation<TControl>(TControl control, StringName? variation)` | — |

### `UiDirtyGroup` {#type-gframework-godot-ui-uidirtygroup}

`public sealed class UiDirtyGroup`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiDirtyGroup()` | — |
| Property | `int Generation { get; }` | — |
| Method | `UiDirtySlot<T> CreateSlot<T>(IEqualityComparer<T>? comparer)` | — |
| Method | `void InvalidateAll()` | — |

### `UiDirtySlot<T>` {#type-gframework-godot-ui-uidirtyslot-1}

`public struct UiDirtySlot<T>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiDirtySlot(UiDirtyGroup? group, IEqualityComparer<T>? comparer)` | — |
| Property | `bool HasValue { get; }` | — |
| Property | `T Value { get; }` | — |
| Method | `bool Update(T next)` | — |
| Method | `void Invalidate()` | — |

### `UiFocusPolicy` {#type-gframework-godot-ui-uifocuspolicy}

`public enum UiFocusPolicy`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Always` | — |
| Field | `GamepadOnly` | — |

### `UiFormField` {#type-gframework-godot-ui-uiformfield}

`public static class UiFormField`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool ShouldRestrictHorizontalExpand(FormFieldRole role)` | — |
| Method | `ValueTuple<HBoxContainer, Label> Create(string labelText, Control editor, FormFieldRole role, StringName? rowVariation, StringName? labelVariation, float labelMinWidth, float editorMaxOrMinWidth)` | — |

### `UiModalEntry` {#type-gframework-godot-ui-uimodalentry}

`public sealed class UiModalEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiModalEntry(string ModalId, Action OnDismiss, bool DismissOnCancel, Func<bool>? BeforeCancel, PauseGroup? PauseGroup)` | — |
| Property | `Action OnDismiss { get; init; }` | — |
| Property | `bool DismissOnCancel { get; init; }` | — |
| Property | `Func<bool>? BeforeCancel { get; init; }` | — |
| Property | `Func<Control?>? FocusRootResolver { get; init; }` | — |
| Property | `int ConfirmDebounceMs { get; init; }` | — |
| Property | `int Priority { get; init; }` | — |
| Property | `PauseGroup? PauseGroup { get; init; }` | — |
| Property | `string ModalId { get; init; }` | — |
| Property | `string? ExclusivityGroup { get; init; }` | — |

### `UiModalStackCoordinator` {#type-gframework-godot-ui-uimodalstackcoordinator}

`public sealed class UiModalStackCoordinator`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiModalStackCoordinator(IPauseStackManager? pauseManager, bool allowStacking)` | — |
| Constructor | `UiModalStackCoordinator(IPauseStackManager? pauseManager, bool allowStacking, Func<long>? clockMilliseconds)` | — |
| Property | `bool HasActiveModal { get; }` | — |
| Property | `Func<Control?>? FallbackFocusRootResolver { get; set; }` | — |
| Property | `int Count { get; }` | — |
| Property | `string? TopModalId { get; }` | — |
| Property | `UiModalEntry? TopEntry { get; }` | — |
| Method | `bool HandleCancel()` | — |
| Method | `bool IsInputDebounced(string? modalId)` | — |
| Method | `bool IsOpen(string modalId)` | — |
| Method | `bool Push(UiModalEntry entry)` | — |
| Method | `bool PushExclusive(UiModalEntry entry, string? exclusivityGroup)` | — |
| Method | `bool Remove(string modalId)` | — |
| Method | `bool Remove(UiModalEntry entry)` | — |
| Method | `Control? ResolveActiveFocusRoot()` | — |
| Method | `void CloseAll()` | — |
| Method | `void Dispose()` | Inherited documentation. |
| Event | `event EventHandler? StackChanged` | — |

### `UiPooledList<TKey, TItem, TRow>` {#type-gframework-godot-ui-uipooledlist-3}

`public sealed class UiPooledList<TKey, TItem, TRow>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiPooledList(Container container, Func<TItem, TKey> keySelector, Func<TRow> createRow, Action<TRow, TItem, int> bindRow, Action<TRow>? resetRow, IEqualityComparer<TKey>? keyComparer, int maxPoolSize)` | — |
| Property | `int ActiveCount { get; }` | — |
| Property | `int MaxPoolSize { get; set; }` | — |
| Property | `int PooledCount { get; }` | — |
| Property | `IReadOnlyList<TKey> ActiveKeys { get; }` | — |
| Method | `bool TryGetActiveRow(TKey key, out TRow? row)` | — |
| Method | `UiListDiffPlan<TKey> Sync(IReadOnlyList<TItem> items)` | — |
| Method | `void Clear()` | — |
| Method | `void ClearPool()` | — |
| Method | `void Dispose()` | Inherited documentation. |

### `UiReactiveBindingExtensions` {#type-gframework-godot-ui-uireactivebindingextensions}

`public static class UiReactiveBindingExtensions`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `UiSubscriptionScope Bind<T>(UiSubscriptionScope scope, IReadonlyBindableProperty<T> property, Action<T> onValue)` | — |
| Method | `UiSubscriptionScope BindLocalizedText(UiSubscriptionScope scope, ILocalizationService localization, Button button, string key)` | — |
| Method | `UiSubscriptionScope BindLocalizedText(UiSubscriptionScope scope, ILocalizationService localization, Button button, string key, Func<object?[]> argumentsProvider)` | — |
| Method | `UiSubscriptionScope BindLocalizedText(UiSubscriptionScope scope, ILocalizationService localization, Label label, string key)` | — |
| Method | `UiSubscriptionScope BindLocalizedText(UiSubscriptionScope scope, ILocalizationService localization, Label label, string key, Func<object?[]> argumentsProvider)` | — |
| Method | `UiSubscriptionScope BindLocalizedText(UiSubscriptionScope scope, ILocalizationService localization, RichTextLabel richTextLabel, string key)` | — |
| Method | `UiSubscriptionScope BindLocalizedText(UiSubscriptionScope scope, ILocalizationService localization, RichTextLabel richTextLabel, string key, Func<object?[]> argumentsProvider)` | — |
| Method | `UiSubscriptionScope BindLocalizedTooltip(UiSubscriptionScope scope, ILocalizationService localization, Control control, string key)` | — |
| Method | `UiSubscriptionScope BindLocalizedTooltip(UiSubscriptionScope scope, ILocalizationService localization, Control control, string key, Func<object?[]> argumentsProvider)` | — |
| Method | `UiSubscriptionScope BindSelected<TState, TSlice>(UiSubscriptionScope scope, IReadonlyStore<TState> store, Func<TState, TSlice> selector, Action<TSlice> onChanged, IEqualityComparer<TSlice>? comparer)` | — |
| Method | `UiSubscriptionScope BindText<T>(UiSubscriptionScope scope, IReadonlyBindableProperty<T> property, Label label, Func<T, string>? formatter)` | — |
| Method | `UiSubscriptionScope BindTwoWay(UiSubscriptionScope scope, IBindableProperty<bool> property, BaseButton toggle)` | — |
| Method | `UiSubscriptionScope BindTwoWay(UiSubscriptionScope scope, IBindableProperty<double> property, Range range)` | — |
| Method | `UiSubscriptionScope BindTwoWay(UiSubscriptionScope scope, IBindableProperty<float> property, Range range)` | — |
| Method | `UiSubscriptionScope BindVisible(UiSubscriptionScope scope, IReadonlyBindableProperty<bool> property, CanvasItem item, bool invert)` | — |

### `UiSafeScroll` {#type-gframework-godot-ui-uisafescroll}

`public sealed class UiSafeScroll`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiSafeScroll()` | — |
| Property | `MarginContainer PaddingContainer { get; }` | — |
| Property | `VBoxContainer Content { get; }` | — |
| Method | `float ComputeInnerContentWidth(float scrollWidth, float scrollBarWidth, int marginLeft, int marginRight)` | — |
| Method | `UiSafeScroll Create(StringName? marginVariation, StringName? contentVariation, bool expandFill, int safeRightPadding)` | — |
| Method | `void SyncWrappedContentWidth()` | — |

### `UiSafeScroll.MethodName` {#type-gframework-godot-ui-uisafescroll-methodname}

`public class UiSafeScroll.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName ComputeInnerContentWidth` | Cached name for the 'ComputeInnerContentWidth' method. |
| Field | `static readonly StringName Create` | Cached name for the 'Create' method. |
| Field | `static readonly StringName SyncWrappedContentWidth` | Cached name for the 'SyncWrappedContentWidth' method. |

### `UiSafeScroll.PropertyName` {#type-gframework-godot-ui-uisafescroll-propertyname}

`public class UiSafeScroll.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName Content` | Cached name for the 'Content' property. |
| Field | `static readonly StringName PaddingContainer` | Cached name for the 'PaddingContainer' property. |

### `UiSafeScroll.SignalName` {#type-gframework-godot-ui-uisafescroll-signalname}

`public class UiSafeScroll.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `UiSubscriptionScope` {#type-gframework-godot-ui-uisubscriptionscope}

`public sealed class UiSubscriptionScope`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `UiSubscriptionScope()` | — |
| Property | `bool IsActive { get; }` | — |
| Property | `int HandleCount { get; }` | — |
| Property | `int RebindableCount { get; }` | — |
| Method | `UiSubscriptionScope Add(IDisposable handle)` | — |
| Method | `UiSubscriptionScope AddAction(Action unsubscribe)` | — |
| Method | `UiSubscriptionScope AddRebindable(Func<IDisposable> subscribeFactory)` | — |
| Method | `UiSubscriptionScope AddRebindableAction(Action subscribe, Action unsubscribe)` | — |
| Method | `UiSubscriptionScope Attach(Node node)` | — |
| Method | `UiSubscriptionScope BindToTreeLifecycle(Node node)` | — |
| Method | `UiSubscriptionScope OnViewportResized(Control control, Action onResized)` | — |
| Method | `void DetachActive()` | — |
| Method | `void Dispose()` | — |
| Method | `void Rebind()` | — |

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
| Property | `float JoypadAxisCaptureThreshold { get; set; }` | — |
| Property | `GodotRebindRowElements Elements { get; }` | — |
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
| Method | `void UpdateLocalizedTexts(string displayLabel, string? resetButtonText, string? swapConfirmText, string? cancelText, string? listeningText)` | — |
| Event | `event EventHandler<RebindCommittedEventArgs>? RebindCommitted` | — |
| Event | `event EventHandler<RebindConflictEventArgs>? ConflictDetected` | — |
| Event | `event EventHandler<RebindResetEventArgs>? ResetCommitted` | — |
| Field | `const float DefaultJoypadAxisCaptureThreshold` | — |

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
| Field | `static readonly StringName ApplyListeningButtonVariation` | Cached name for the 'ApplyListeningButtonVariation' method. |
| Field | `static readonly StringName ApplyVariationAndName` | Cached name for the 'ApplyVariationAndName' method. |
| Field | `static readonly StringName BeginListening` | Cached name for the 'BeginListening' method. |
| Field | `static readonly StringName CancelConflict` | Cached name for the 'CancelConflict' method. |
| Field | `static readonly StringName CancelListening` | Cached name for the 'CancelListening' method. |
| Field | `static readonly StringName ClassifyMouseInput` | Cached name for the 'ClassifyMouseInput' method. |
| Field | `static readonly StringName ConfirmConflictSwap` | Cached name for the 'ConfirmConflictSwap' method. |
| Field | `static readonly StringName HasNonEmptyStringName` | Cached name for the 'HasNonEmptyStringName' method. |
| Field | `static readonly StringName IsCancelEvent` | Cached name for the 'IsCancelEvent' method. |
| Field | `static readonly StringName IsCancelKeyEvent` | Cached name for the 'IsCancelKeyEvent' method. |
| Field | `static readonly StringName IsCancelTrigger` | Cached name for the 'IsCancelTrigger' method. |
| Field | `static readonly StringName IsJoypadAxisAboveThreshold` | Cached name for the 'IsJoypadAxisAboveThreshold' method. |
| Field | `static readonly StringName IsKeyboardCaptureCandidate` | Cached name for the 'IsKeyboardCaptureCandidate' method. |
| Field | `static readonly StringName IsMouseWheelButton` | Cached name for the 'IsMouseWheelButton' method. |
| Field | `static readonly StringName IsNonMouseCaptureCandidate` | Cached name for the 'IsNonMouseCaptureCandidate' method. |
| Field | `static readonly StringName IsPointOnControl` | Cached name for the 'IsPointOnControl' method. |
| Field | `static readonly StringName IsViewportPointInsideControl` | Cached name for the 'IsViewportPointInsideControl' method. |
| Field | `static readonly StringName OnBindingButtonPressed` | Cached name for the 'OnBindingButtonPressed' method. |
| Field | `static readonly StringName OnVisibilityChanged` | Cached name for the 'OnVisibilityChanged' method. |
| Field | `static readonly StringName RefreshDisplay` | Cached name for the 'RefreshDisplay' method. |
| Field | `static readonly StringName ResetToDefault` | Cached name for the 'ResetToDefault' method. |
| Field | `static readonly StringName ResolveBindingButtonVariation` | Cached name for the 'ResolveBindingButtonVariation' method. |
| Field | `static readonly StringName ResolveVariationText` | Cached name for the 'ResolveVariationText' method. |
| Field | `static readonly StringName ShouldApplyInlineSeparation` | Cached name for the 'ShouldApplyInlineSeparation' method. |
| Field | `static readonly StringName UpdateLocalizedTexts` | Cached name for the 'UpdateLocalizedTexts' method. |

### `GodotRebindRow.PropertyName` {#type-gframework-godot-ui-settings-godotrebindrow-propertyname}

`public class GodotRebindRow.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _bindingButton` | Cached name for the '_bindingButton' field. |
| Field | `static readonly StringName _cancelButton` | Cached name for the '_cancelButton' field. |
| Field | `static readonly StringName _capturedNormalBindingVariation` | Cached name for the '_capturedNormalBindingVariation' field. |
| Field | `static readonly StringName _confirmButton` | Cached name for the '_confirmButton' field. |
| Field | `static readonly StringName _conflictBar` | Cached name for the '_conflictBar' field. |
| Field | `static readonly StringName _conflictLabel` | Cached name for the '_conflictLabel' field. |
| Field | `static readonly StringName _isListeningVariationApplied` | Cached name for the '_isListeningVariationApplied' field. |
| Field | `static readonly StringName _joypadAxisCaptureThreshold` | Cached name for the '_joypadAxisCaptureThreshold' field. |
| Field | `static readonly StringName _resetButton` | Cached name for the '_resetButton' field. |
| Field | `static readonly StringName ActionName` | Cached name for the 'ActionName' property. |
| Field | `static readonly StringName IsListening` | Cached name for the 'IsListening' property. |
| Field | `static readonly StringName JoypadAxisCaptureThreshold` | Cached name for the 'JoypadAxisCaptureThreshold' property. |

### `GodotRebindRow.SignalName` {#type-gframework-godot-ui-settings-godotrebindrow-signalname}

`public class GodotRebindRow.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotRebindRowElements` {#type-gframework-godot-ui-settings-godotrebindrowelements}

`public sealed class GodotRebindRowElements`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotRebindRowElements(GodotRebindRow Row, HBoxContainer MainRow, Label ActionLabel, Button BindingButton, Button ResetButton, HBoxContainer ConflictBar, Label ConflictLabel, Button ConfirmButton, Button CancelButton)` | — |
| Property | `Button BindingButton { get; init; }` | — |
| Property | `Button CancelButton { get; init; }` | — |
| Property | `Button ConfirmButton { get; init; }` | — |
| Property | `Button ResetButton { get; init; }` | — |
| Property | `GodotRebindRow Row { get; init; }` | — |
| Property | `HBoxContainer ConflictBar { get; init; }` | — |
| Property | `HBoxContainer MainRow { get; init; }` | — |
| Property | `Label ActionLabel { get; init; }` | — |
| Property | `Label ConflictLabel { get; init; }` | — |

### `GodotRebindRowGroup` {#type-gframework-godot-ui-settings-godotrebindrowgroup}

`public sealed class GodotRebindRowGroup`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotRebindRowGroup()` | — |
| Property | `bool IsAnyListening { get; }` | — |
| Property | `int Count { get; }` | — |
| Method | `bool Add(GodotRebindRow row)` | — |
| Method | `bool Add(RebindRowController controller)` | — |
| Method | `bool CancelAllListening()` | — |
| Method | `bool Remove(GodotRebindRow row)` | — |
| Method | `bool Remove(RebindRowController controller)` | — |
| Method | `void Clear()` | — |
| Method | `void Dispose()` | Inherited documentation. |

### `GodotRebindRowOptions` {#type-gframework-godot-ui-settings-godotrebindrowoptions}

`public sealed class GodotRebindRowOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotRebindRowOptions()` | — |
| Property | `Action<GodotRebindRowElements>? StyleRow { get; init; }` | — |
| Property | `bool PromptOnConflict { get; init; }` | — |
| Property | `Func<InputBindingDescriptor, string>? BindingDisplayFormatter { get; init; }` | — |
| Property | `Func<RebindConflictInfo, string>? ConflictPromptFormatter { get; init; }` | — |
| Property | `string CancelText { get; init; }` | — |
| Property | `string ListeningPromptText { get; init; }` | — |
| Property | `string ResetButtonText { get; init; }` | — |
| Property | `string SwapConfirmText { get; init; }` | — |
| Property | `string UnboundText { get; init; }` | — |
| Property | `string? ActionLabelName { get; init; }` | — |
| Property | `string? ActionLabelThemeTypeVariation { get; init; }` | — |
| Property | `string? BindingButtonName { get; init; }` | — |
| Property | `string? BindingButtonThemeTypeVariation { get; init; }` | — |
| Property | `string? CancelButtonThemeTypeVariation { get; init; }` | — |
| Property | `string? ConfirmButtonThemeTypeVariation { get; init; }` | — |
| Property | `string? ConflictBarThemeTypeVariation { get; init; }` | — |
| Property | `string? ConflictLabelThemeTypeVariation { get; init; }` | — |
| Property | `string? ListeningThemeTypeVariation { get; init; }` | — |
| Property | `string? MainRowThemeTypeVariation { get; init; }` | — |
| Property | `string? ResetButtonName { get; init; }` | — |
| Property | `string? ResetButtonThemeTypeVariation { get; init; }` | — |
| Property | `string? ThemeTypeVariation { get; init; }` | — |
| Property | `StringName? ActionLabelThemeTypeVariationName { get; init; }` | — |
| Property | `StringName? BindingButtonThemeTypeVariationName { get; init; }` | — |
| Property | `StringName? CancelButtonThemeTypeVariationName { get; init; }` | — |
| Property | `StringName? ConfirmButtonThemeTypeVariationName { get; init; }` | — |
| Property | `StringName? ConflictBarThemeTypeVariationName { get; init; }` | — |
| Property | `StringName? ConflictLabelThemeTypeVariationName { get; init; }` | — |
| Property | `StringName? ListeningThemeTypeVariationName { get; init; }` | — |
| Property | `StringName? MainRowThemeTypeVariationName { get; init; }` | — |
| Property | `StringName? ResetButtonThemeTypeVariationName { get; init; }` | — |
| Property | `StringName? ThemeTypeVariationName { get; init; }` | — |
| Property | `Vector2? BindingButtonMinSize { get; init; }` | — |
| Property | `Vector2? ResetButtonMinSize { get; init; }` | — |
| Method | `GodotRebindRowOptions WithThemeVariations(StringName? root, StringName? actionLabel, StringName? bindingButton, StringName? listening, StringName? mainRow, StringName? conflictBar, StringName? resetButton, StringName? conflictLabel, StringName? confirmButton, StringName? cancelButton)` | — |

### `GodotSettingsModal` {#type-gframework-godot-ui-settings-godotsettingsmodal}

`public sealed class GodotSettingsModal`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSettingsModal()` | — |
| Constructor | `GodotSettingsModal(GodotSettingsModalSpec? spec, GodotSettingsModalTexts? texts)` | — |
| Property | `bool HasUnsavedChanges { get; }` | — |
| Property | `bool IsOpen { get; }` | — |
| Property | `Button? ApplyButton { get; }` | — |
| Property | `Button? CloseButton { get; }` | — |
| Property | `Button? HeaderCloseButton { get; }` | — |
| Property | `Button? ResetAllButton { get; }` | — |
| Property | `Func<CancellationToken, Task<UiOperationResult>>? CloseRouteAsync { get; set; }` | — |
| Property | `Func<CancellationToken, Task>? ResetAllOverrideAsync { get; set; }` | — |
| Property | `Func<Task<SettingsCloseDecision>>? ConfirmUnsavedChangesAsync { get; set; }` | — |
| Property | `GodotModalShell? Shell { get; }` | — |
| Property | `int ActiveTabIndex { get; }` | — |
| Property | `int TabCount { get; }` | — |
| Property | `Label? StatusBannerLabel { get; }` | — |
| Property | `PanelContainer? Card { get; }` | — |
| Property | `PanelContainer? StatusBannerPanel { get; }` | — |
| Property | `SegmentedChoiceBar? TabBar { get; }` | — |
| Property | `SettingsRowFactory RowFactory { get; }` | — |
| Property | `SettingsShellController Controller { get; }` | — |
| Property | `string? StatusMessage { get; }` | — |
| Property | `Task PendingOperationTask { get; }` | — |
| Method | `bool UnregisterSection(string sectionId)` | — |
| Method | `Control? GetInitialFocusControl()` | Inherited documentation. |
| Method | `Task CloseAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task OpenAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> RequestCloseAsync(CancellationToken cancellationToken)` | — |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Notification(int what)` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void _UnhandledInput(InputEvent event)` | Inherited documentation. |
| Method | `void ClearStatusMessage()` | — |
| Method | `void ConfigureDraft<TDraft>(SettingsDraftController<TDraft> draft, Func<TDraft> loadSnapshot, Func<TDraft> createDefaults, Func<TDraft, CancellationToken, Task> commitAsync, Func<TDraft, CancellationToken, Task>? revertPreviewAsync)` | — |
| Method | `void RefreshAll()` | — |
| Method | `void RefreshLocalizedTexts()` | — |
| Method | `void RegisterDraftSection<TDraft>(IGameSettingsSection<TDraft> section)` | — |
| Method | `void RegisterSection(IGameSettingsSection section)` | — |
| Method | `void SelectTab(int index)` | — |
| Method | `void SetNextCloseRevertDraft(bool revertDraft)` | — |
| Method | `void SetStatusMessage(string? message)` | — |
| Method | `void SetTexts(GodotSettingsModalTexts texts)` | — |
| Event | `event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed` | — |
| Event | `event EventHandler? Closed` | — |
| Event | `event EventHandler? CloseRequested` | — |
| Event | `event EventHandler? Opened` | — |

### `GodotSettingsModal.MethodName` {#type-gframework-godot-ui-settings-godotsettingsmodal-methodname}

`public class GodotSettingsModal.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Notification` | Cached name for the '_Notification' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName _UnhandledInput` | Cached name for the '_UnhandledInput' method. |
| Field | `static readonly StringName AttachAudioIfConfigured` | Cached name for the 'AttachAudioIfConfigured' method. |
| Field | `static readonly StringName BuildFooter` | Cached name for the 'BuildFooter' method. |
| Field | `static readonly StringName BuildHeader` | Cached name for the 'BuildHeader' method. |
| Field | `static readonly StringName BuildStatusBanner` | Cached name for the 'BuildStatusBanner' method. |
| Field | `static readonly StringName BuildVisualTree` | Cached name for the 'BuildVisualTree' method. |
| Field | `static readonly StringName CancelPendingCloseAndResetObservedTask` | Cached name for the 'CancelPendingCloseAndResetObservedTask' method. |
| Field | `static readonly StringName CancelUnsavedDialog` | Cached name for the 'CancelUnsavedDialog' method. |
| Field | `static readonly StringName CanStartCloseOperation` | Cached name for the 'CanStartCloseOperation' method. |
| Field | `static readonly StringName ClampLayoutToViewport` | Cached name for the 'ClampLayoutToViewport' method. |
| Field | `static readonly StringName ClearStatusMessage` | Cached name for the 'ClearStatusMessage' method. |
| Field | `static readonly StringName ComputeNextShoulderTabIndex` | Cached name for the 'ComputeNextShoulderTabIndex' method. |
| Field | `static readonly StringName Dispose` | Cached name for the 'Dispose' method. |
| Field | `static readonly StringName EnsureSectionPagesBuiltIfEager` | Cached name for the 'EnsureSectionPagesBuiltIfEager' method. |
| Field | `static readonly StringName GetInitialFocusControl` | Cached name for the 'GetInitialFocusControl' method. |
| Field | `static readonly StringName HandleStackCancel` | Cached name for the 'HandleStackCancel' method. |
| Field | `static readonly StringName IsTopModalOrUnstacked` | Cached name for the 'IsTopModalOrUnstacked' method. |
| Field | `static readonly StringName OnApplyPressed` | Cached name for the 'OnApplyPressed' method. |
| Field | `static readonly StringName OnClosePressed` | Cached name for the 'OnClosePressed' method. |
| Field | `static readonly StringName OnResetAllPressed` | Cached name for the 'OnResetAllPressed' method. |
| Field | `static readonly StringName OnRevertPressed` | Cached name for the 'OnRevertPressed' method. |
| Field | `static readonly StringName PermanentCleanup` | Cached name for the 'PermanentCleanup' method. |
| Field | `static readonly StringName PlayCue` | Cached name for the 'PlayCue' method. |
| Field | `static readonly StringName RaiseCloseRequested` | Cached name for the 'RaiseCloseRequested' method. |
| Field | `static readonly StringName RebuildTabs` | Cached name for the 'RebuildTabs' method. |
| Field | `static readonly StringName RefreshAll` | Cached name for the 'RefreshAll' method. |
| Field | `static readonly StringName RefreshChromeTexts` | Cached name for the 'RefreshChromeTexts' method. |
| Field | `static readonly StringName RefreshLocalizedTexts` | Cached name for the 'RefreshLocalizedTexts' method. |
| Field | `static readonly StringName RefreshResetButtonPresentation` | Cached name for the 'RefreshResetButtonPresentation' method. |
| Field | `static readonly StringName RefreshStatusBanner` | Cached name for the 'RefreshStatusBanner' method. |
| Field | `static readonly StringName ResolveShoulderInputDirection` | Cached name for the 'ResolveShoulderInputDirection' method. |
| Field | `static readonly StringName ResolveShoulderTabDirection` | Cached name for the 'ResolveShoulderTabDirection' method. |
| Field | `static readonly StringName SelectTab` | Cached name for the 'SelectTab' method. |
| Field | `static readonly StringName SetNextCloseRevertDraft` | Cached name for the 'SetNextCloseRevertDraft' method. |
| Field | `static readonly StringName SetStatusMessage` | Cached name for the 'SetStatusMessage' method. |
| Field | `static readonly StringName ShouldAllowShoulderTabSwitch` | Cached name for the 'ShouldAllowShoulderTabSwitch' method. |
| Field | `static readonly StringName SyncVisualState` | Cached name for the 'SyncVisualState' method. |
| Field | `static readonly StringName UnregisterSection` | Cached name for the 'UnregisterSection' method. |
| Field | `static readonly StringName UnwireSignalsAndEvents` | Cached name for the 'UnwireSignalsAndEvents' method. |
| Field | `static readonly StringName UpdateControlStates` | Cached name for the 'UpdateControlStates' method. |
| Field | `static readonly StringName WireSignalsAndEvents` | Cached name for the 'WireSignalsAndEvents' method. |
| Field | `static readonly StringName WireTabAndFooterFocus` | Cached name for the 'WireTabAndFooterFocus' method. |

### `GodotSettingsModal.PropertyName` {#type-gframework-godot-ui-settings-godotsettingsmodal-propertyname}

`public class GodotSettingsModal.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _applyButton` | Cached name for the '_applyButton' field. |
| Field | `static readonly StringName _bodyPanel` | Cached name for the '_bodyPanel' field. |
| Field | `static readonly StringName _closeButton` | Cached name for the '_closeButton' field. |
| Field | `static readonly StringName _headerCloseButton` | Cached name for the '_headerCloseButton' field. |
| Field | `static readonly StringName _inSyncCancelDispatch` | Cached name for the '_inSyncCancelDispatch' field. |
| Field | `static readonly StringName _invokingCloseRequested` | Cached name for the '_invokingCloseRequested' field. |
| Field | `static readonly StringName _nextTabActionName` | Cached name for the '_nextTabActionName' field. |
| Field | `static readonly StringName _previousTabActionName` | Cached name for the '_previousTabActionName' field. |
| Field | `static readonly StringName _resetAllButton` | Cached name for the '_resetAllButton' field. |
| Field | `static readonly StringName _revertButton` | Cached name for the '_revertButton' field. |
| Field | `static readonly StringName _revertDraftOnClose` | Cached name for the '_revertDraftOnClose' field. |
| Field | `static readonly StringName _statusBannerLabel` | Cached name for the '_statusBannerLabel' field. |
| Field | `static readonly StringName _statusBannerPanel` | Cached name for the '_statusBannerPanel' field. |
| Field | `static readonly StringName _statusMessage` | Cached name for the '_statusMessage' field. |
| Field | `static readonly StringName _tabBar` | Cached name for the '_tabBar' field. |
| Field | `static readonly StringName _titleLabel` | Cached name for the '_titleLabel' field. |
| Field | `static readonly StringName ActiveTabIndex` | Cached name for the 'ActiveTabIndex' property. |
| Field | `static readonly StringName ApplyButton` | Cached name for the 'ApplyButton' property. |
| Field | `static readonly StringName Card` | Cached name for the 'Card' property. |
| Field | `static readonly StringName CloseButton` | Cached name for the 'CloseButton' property. |
| Field | `static readonly StringName HasUnsavedChanges` | Cached name for the 'HasUnsavedChanges' property. |
| Field | `static readonly StringName HeaderCloseButton` | Cached name for the 'HeaderCloseButton' property. |
| Field | `static readonly StringName IsOpen` | Cached name for the 'IsOpen' property. |
| Field | `static readonly StringName ResetAllButton` | Cached name for the 'ResetAllButton' property. |
| Field | `static readonly StringName StatusBannerLabel` | Cached name for the 'StatusBannerLabel' property. |
| Field | `static readonly StringName StatusBannerPanel` | Cached name for the 'StatusBannerPanel' property. |
| Field | `static readonly StringName StatusMessage` | Cached name for the 'StatusMessage' property. |
| Field | `static readonly StringName TabBar` | Cached name for the 'TabBar' property. |
| Field | `static readonly StringName TabCount` | Cached name for the 'TabCount' property. |

### `GodotSettingsModal.SignalName` {#type-gframework-godot-ui-settings-godotsettingsmodal-signalname}

`public class GodotSettingsModal.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotSettingsModalSpec` {#type-gframework-godot-ui-settings-godotsettingsmodalspec}

`public sealed class GodotSettingsModalSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSettingsModalSpec(Vector2? IdealCardSize, Vector2? MinCardSize, float ViewportMargin, float BodyReservedHeight, float MinBodyHeight, StringName? PanelVariation, StringName? BodyPanelVariation, StringName? RootBoxVariation, StringName? TabBarVariation, StringName? TabButtonVariation, StringName? PageMarginVariation, StringName? FooterVariation, StringName? TitleVariation, StringName? PrimaryButtonVariation, StringName? SecondaryButtonVariation, StringName? DangerButtonVariation, bool ShowResetAllButton, bool ShowRevertButton, float ResetConfirmWindowSeconds, bool RevertUnsavedChangesOnCancel, bool ShowBackdropScrim, bool AnimateEntrance, bool CaptureAndRestoreFocus, string? ModalId, PauseGroup? PauseGroup, SettingsRowFactoryOptions? RowFactoryOptions, IAudioCuePlayer? AudioCuePlayer, string? ClickCueId, string? BackCueId, Func<GodotConfirmDialogOptions>? ConfirmDialogOptionsFactory, bool EagerBuildSectionPages, Action<VBoxContainer>? HeaderSlotBuilder, Action<HBoxContainer>? FooterExtraSlotBuilder, UiModalStackCoordinator? StackCoordinator)` | — |
| Property | `Action<HBoxContainer>? FooterExtraSlotBuilder { get; init; }` | — |
| Property | `Action<VBoxContainer>? HeaderSlotBuilder { get; init; }` | — |
| Property | `bool AnimateEntrance { get; init; }` | — |
| Property | `bool CaptureAndRestoreFocus { get; init; }` | — |
| Property | `bool EagerBuildSectionPages { get; init; }` | — |
| Property | `bool EnableShoulderTabSwitch { get; init; }` | — |
| Property | `bool RevertUnsavedChangesOnCancel { get; init; }` | — |
| Property | `bool ShowBackdropScrim { get; init; }` | — |
| Property | `bool ShowHeaderCloseButton { get; init; }` | — |
| Property | `bool ShowResetAllButton { get; init; }` | — |
| Property | `bool ShowRevertButton { get; init; }` | — |
| Property | `bool ShowStatusBanner { get; init; }` | — |
| Property | `float BodyReservedHeight { get; init; }` | — |
| Property | `float MinBodyHeight { get; init; }` | — |
| Property | `float ResetConfirmWindowSeconds { get; init; }` | — |
| Property | `float ViewportMargin { get; init; }` | — |
| Property | `Func<GodotConfirmDialogOptions>? ConfirmDialogOptionsFactory { get; init; }` | — |
| Property | `IAudioCuePlayer? AudioCuePlayer { get; init; }` | — |
| Property | `PauseGroup? PauseGroup { get; init; }` | — |
| Property | `SettingsRowFactoryOptions? RowFactoryOptions { get; init; }` | — |
| Property | `string? BackCueId { get; init; }` | — |
| Property | `string? ClickCueId { get; init; }` | — |
| Property | `string? ModalId { get; init; }` | — |
| Property | `string? NextTabAction { get; init; }` | — |
| Property | `string? PreviousTabAction { get; init; }` | — |
| Property | `StringName? BodyPanelVariation { get; init; }` | — |
| Property | `StringName? DangerButtonVariation { get; init; }` | — |
| Property | `StringName? FooterVariation { get; init; }` | — |
| Property | `StringName? HeaderCloseButtonVariation { get; init; }` | — |
| Property | `StringName? PageMarginVariation { get; init; }` | — |
| Property | `StringName? PanelVariation { get; init; }` | — |
| Property | `StringName? PrimaryButtonVariation { get; init; }` | — |
| Property | `StringName? RootBoxVariation { get; init; }` | — |
| Property | `StringName? SecondaryButtonVariation { get; init; }` | — |
| Property | `StringName? StatusBannerVariation { get; init; }` | — |
| Property | `StringName? TabBarVariation { get; init; }` | — |
| Property | `StringName? TabButtonVariation { get; init; }` | — |
| Property | `StringName? TitleVariation { get; init; }` | — |
| Property | `UiModalStackCoordinator? StackCoordinator { get; init; }` | — |
| Property | `Vector2? IdealCardSize { get; init; }` | — |
| Property | `Vector2? MinCardSize { get; init; }` | — |

### `GodotSettingsModalTexts` {#type-gframework-godot-ui-settings-godotsettingsmodaltexts}

`public sealed class GodotSettingsModalTexts`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSettingsModalTexts(Func<string>? Title, Func<string>? ResetAll, Func<string>? ResetAllConfirm, Func<string>? Revert, Func<string>? Apply, Func<string>? Close, Func<ConfirmDialogArgs>? UnsavedConfirmArgs)` | — |
| Property | `Func<ConfirmDialogArgs>? UnsavedConfirmArgs { get; init; }` | — |
| Property | `Func<string>? Apply { get; init; }` | — |
| Property | `Func<string>? Close { get; init; }` | — |
| Property | `Func<string>? DefaultStatusMessage { get; init; }` | — |
| Property | `Func<string>? HeaderClose { get; init; }` | — |
| Property | `Func<string>? ResetAll { get; init; }` | — |
| Property | `Func<string>? ResetAllConfirm { get; init; }` | — |
| Property | `Func<string>? Revert { get; init; }` | — |
| Property | `Func<string>? Title { get; init; }` | — |

### `GodotSettingsShell` {#type-gframework-godot-ui-settings-godotsettingsshell}

`public class GodotSettingsShell`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSettingsShell()` | — |
| Constructor | `GodotSettingsShell(GodotSettingsShellOptions? options)` | — |
| Property | `Func<Task<SettingsCloseDecision>>? ConfirmUnsavedChangesAsync { get; set; }` | — |
| Property | `SettingsRowFactory RowFactory { get; }` | — |
| Property | `SettingsShellController Controller { get; }` | — |
| Property | `Task PendingOperationTask { get; }` | — |
| Method | `bool HandleCancelInput()` | — |
| Method | `bool UnregisterSection(string sectionId)` | — |
| Method | `Control? GetInitialFocusControl()` | Inherited documentation. |
| Method | `Task CloseAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task OpenAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task RevertAllAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<bool> HandleActionAsync(UiInputAction action, CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task<bool> RequestCloseAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<int> ApplyAllAsync(CancellationToken cancellationToken)` | — |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Notification(int what)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void ConfigureDraft<TDraft>(SettingsDraftController<TDraft> draft, Func<TDraft> loadSnapshot, Func<TDraft> createDefaults, Func<TDraft, CancellationToken, Task> commitAsync, Func<TDraft, CancellationToken, Task>? revertPreviewAsync)` | — |
| Method | `void Dispose(bool disposing)` | Inherited documentation. |
| Method | `void RefreshAll()` | — |
| Method | `void RefreshLocalizedTexts()` | — |
| Method | `void RegisterDraftSection<TDraft>(IGameSettingsSection<TDraft> section)` | — |
| Method | `void RegisterSection(IGameSettingsSection section)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Event | `event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed` | — |
| Event | `event EventHandler? CloseRequested` | — |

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
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Notification` | Cached name for the '_Notification' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName BuildVisualTree` | Cached name for the 'BuildVisualTree' method. |
| Field | `static readonly StringName CancelPendingCloseAndResetObservedTask` | Cached name for the 'CancelPendingCloseAndResetObservedTask' method. |
| Field | `static readonly StringName ClampToViewportIfEnabled` | Cached name for the 'ClampToViewportIfEnabled' method. |
| Field | `static readonly StringName CreateFooterButton` | Cached name for the 'CreateFooterButton' method. |
| Field | `static readonly StringName Dispose` | Cached name for the 'Dispose' method. |
| Field | `static readonly StringName GetInitialFocusControl` | Cached name for the 'GetInitialFocusControl' method. |
| Field | `static readonly StringName HandleCancelInput` | Cached name for the 'HandleCancelInput' method. |
| Field | `static readonly StringName OnApplyPressed` | Cached name for the 'OnApplyPressed' method. |
| Field | `static readonly StringName OnClosePressed` | Cached name for the 'OnClosePressed' method. |
| Field | `static readonly StringName OnResetPressed` | Cached name for the 'OnResetPressed' method. |
| Field | `static readonly StringName OnRevertPressed` | Cached name for the 'OnRevertPressed' method. |
| Field | `static readonly StringName OnTabSelected` | Cached name for the 'OnTabSelected' method. |
| Field | `static readonly StringName RaiseCloseRequested` | Cached name for the 'RaiseCloseRequested' method. |
| Field | `static readonly StringName RebuildTabs` | Cached name for the 'RebuildTabs' method. |
| Field | `static readonly StringName RefreshAll` | Cached name for the 'RefreshAll' method. |
| Field | `static readonly StringName RefreshFooterTexts` | Cached name for the 'RefreshFooterTexts' method. |
| Field | `static readonly StringName RefreshLocalizedTexts` | Cached name for the 'RefreshLocalizedTexts' method. |
| Field | `static readonly StringName RefreshTabTitles` | Cached name for the 'RefreshTabTitles' method. |
| Field | `static readonly StringName ResolveApplyButtonText` | Cached name for the 'ResolveApplyButtonText' method. |
| Field | `static readonly StringName ResolveCloseButtonText` | Cached name for the 'ResolveCloseButtonText' method. |
| Field | `static readonly StringName ResolveResetButtonText` | Cached name for the 'ResolveResetButtonText' method. |
| Field | `static readonly StringName ResolveRevertButtonText` | Cached name for the 'ResolveRevertButtonText' method. |
| Field | `static readonly StringName SyncVisualState` | Cached name for the 'SyncVisualState' method. |
| Field | `static readonly StringName UnregisterSection` | Cached name for the 'UnregisterSection' method. |
| Field | `static readonly StringName UnwireSignalsAndEvents` | Cached name for the 'UnwireSignalsAndEvents' method. |
| Field | `static readonly StringName UpdateControlStates` | Cached name for the 'UpdateControlStates' method. |
| Field | `static readonly StringName WireSignalsAndEvents` | Cached name for the 'WireSignalsAndEvents' method. |

### `GodotSettingsShell.PropertyName` {#type-gframework-godot-ui-settings-godotsettingsshell-propertyname}

`public class GodotSettingsShell.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _applyButton` | Cached name for the '_applyButton' field. |
| Field | `static readonly StringName _closeButton` | Cached name for the '_closeButton' field. |
| Field | `static readonly StringName _contentHost` | Cached name for the '_contentHost' field. |
| Field | `static readonly StringName _invokingCloseRequested` | Cached name for the '_invokingCloseRequested' field. |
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
| Property | `bool CenterInViewport { get; init; }` | — |
| Property | `bool ClampToViewport { get; init; }` | — |
| Property | `bool RevertUnsavedChangesOnCancel { get; init; }` | — |
| Property | `bool ShowCloseButton { get; init; }` | — |
| Property | `float ViewportMargin { get; init; }` | — |
| Property | `Func<string>? ApplyButtonTextProvider { get; init; }` | — |
| Property | `Func<string>? CloseButtonTextProvider { get; init; }` | — |
| Property | `Func<string>? ResetSectionButtonTextProvider { get; init; }` | — |
| Property | `Func<string>? RevertButtonTextProvider { get; init; }` | — |
| Property | `Func<Task<SettingsCloseDecision>>? ConfirmUnsavedChangesAsync { get; init; }` | — |
| Property | `int FooterSeparation { get; init; }` | — |
| Property | `int ScrollPaddingRight { get; init; }` | — |
| Property | `int ShellSeparation { get; init; }` | — |
| Property | `SettingsRowFactoryOptions? RowFactoryOptions { get; init; }` | — |
| Property | `string ApplyButtonText { get; init; }` | — |
| Property | `string CloseButtonText { get; init; }` | — |
| Property | `string ResetSectionButtonText { get; init; }` | — |
| Property | `string RevertButtonText { get; init; }` | — |
| Property | `string? ApplyButtonThemeTypeVariation { get; init; }` | — |
| Property | `string? CloseButtonThemeTypeVariation { get; init; }` | — |
| Property | `string? PanelThemeTypeVariation { get; init; }` | — |
| Property | `string? ResetSectionButtonThemeTypeVariation { get; init; }` | — |
| Property | `string? RevertButtonThemeTypeVariation { get; init; }` | — |
| Property | `string? TabBarThemeTypeVariation { get; init; }` | — |
| Property | `Vector2 ViewportPreferredSize { get; init; }` | — |

### `IGameSettingsSection` {#type-gframework-godot-ui-settings-igamesettingssection}

`public interface IGameSettingsSection`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool IsDirty { get; }` | — |
| Property | `int Order { get; }` | — |
| Property | `string SectionId { get; }` | — |
| Property | `string Title { get; }` | — |
| Method | `bool HandleCancelInput()` | — |
| Method | `Control BuildContent(SettingsRowFactory rows)` | — |
| Method | `Task ApplyAsync(CancellationToken cancellationToken)` | — |
| Method | `Task ResetToDefaultsAsync(CancellationToken cancellationToken)` | — |
| Method | `Task RevertAsync(CancellationToken cancellationToken)` | — |
| Method | `void RefreshFromSource()` | — |
| Method | `void RefreshLocalizedTexts()` | — |
| Event | `event EventHandler? DirtyStateChanged` | — |

### `IGameSettingsSection<TDraft>` {#type-gframework-godot-ui-settings-igamesettingssection-1}

`public interface IGameSettingsSection<TDraft>`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `int Order { get; }` | — |
| Property | `string SectionId { get; }` | — |
| Property | `string Title { get; }` | — |
| Method | `bool HandleCancelInput()` | — |
| Method | `Control BuildContent(SettingsRowFactory rows, SettingsDraftController<TDraft> draft)` | — |
| Method | `TDraft ResetSectionToDefaults(TDraft currentDraft, TDraft defaultDraft)` | — |
| Method | `void RefreshLocalizedTexts()` | — |
| Method | `void ResetTransientState()` | — |
| Method | `void SyncFromDraft(TDraft draft)` | — |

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

### `RebindResetEventArgs` {#type-gframework-godot-ui-settings-rebindreseteventargs}

`public sealed class RebindResetEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RebindResetEventArgs(string actionName, InputBindingDescriptor? restoredBinding)` | — |
| Property | `InputBindingDescriptor? RestoredBinding { get; }` | — |
| Property | `string ActionName { get; }` | — |

### `RebindRowController` {#type-gframework-godot-ui-settings-rebindrowcontroller}

`public sealed class RebindRowController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RebindRowController(string actionName, IInputBindingStore store, bool promptOnConflict)` | — |
| Constructor | `RebindRowController(string actionName, InputBindingDraft draft, bool promptOnConflict)` | — |
| Property | `bool IsListening { get; }` | — |
| Property | `bool WasLastAttemptRejected { get; }` | — |
| Property | `InputBindingDescriptor? LastRejectedBinding { get; }` | — |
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
| Event | `event EventHandler<RebindResetEventArgs>? ResetCommitted` | — |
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

### `SettingsCancelRequestedEventArgs` {#type-gframework-godot-ui-settings-settingscancelrequestedeventargs}

`public sealed class SettingsCancelRequestedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsCancelRequestedEventArgs(bool hasUnsavedChanges)` | — |
| Property | `bool Handled { get; set; }` | — |
| Property | `bool HasUnsavedChanges { get; }` | — |

### `SettingsCloseDecision` {#type-gframework-godot-ui-settings-settingsclosedecision}

`public enum SettingsCloseDecision`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Cancel` | — |
| Field | `DiscardAndClose` | — |
| Field | `SaveAndClose` | — |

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
| Method | `Control WrapRow(Control row)` | — |
| Method | `double ClampSliderValue(double value, double min, double max)` | — |
| Method | `Label CreateSectionHeader(string title)` | — |
| Method | `string FormatDecimal(double value, int decimals)` | — |
| Method | `string FormatPercentage(double ratio)` | — |
| Method | `ValueTuple<Control, HBoxContainer, Label, Label?, Button> CreateActionRowWithHint(string label, string buttonText, Action onPressed, string? subtitle, string? tooltip)` | — |
| Method | `ValueTuple<Control, HBoxContainer, Label, Label?, CheckButton> CreateToggleRowWithHint(string label, bool initialValue, Action<bool> onChanged, string? subtitle, string? tooltip)` | — |
| Method | `ValueTuple<Control, HBoxContainer, Label, Label?, HSlider, Label> CreateSliderRowWithHint(SettingsSliderRowSpec spec)` | — |
| Method | `ValueTuple<Control, HBoxContainer, Label, Label?, OptionButton> CreateOptionRowWithHint(string label, IReadOnlyList<string> items, int selectedIndex, Action<int> onSelected, string? subtitle, string? tooltip)` | — |
| Method | `ValueTuple<Control, HBoxContainer, Label, Label?> CreateLabeledRow(string label, Control editorControl, string? subtitle, string? tooltip)` | — |
| Method | `ValueTuple<HBoxContainer, Label, Button> CreateActionRow(string label, string buttonText, Action onPressed, string? tooltip)` | — |
| Method | `ValueTuple<HBoxContainer, Label, CheckButton> CreateToggleRow(string label, bool initialValue, Action<bool> onChanged, string? tooltip)` | — |
| Method | `ValueTuple<HBoxContainer, Label, HSlider, Label> CreateSliderRow(SettingsSliderRowSpec spec)` | — |
| Method | `ValueTuple<HBoxContainer, Label, OptionButton> CreateOptionRow(string label, IReadOnlyList<string> items, int selectedIndex, Action<int> onSelected, string? tooltip)` | — |
| Method | `ValueTuple<HBoxContainer, Label> CreateCustomRow(string label, Control editorControl, string? tooltip)` | — |

### `SettingsRowFactoryOptions` {#type-gframework-godot-ui-settings-settingsrowfactoryoptions}

`public sealed class SettingsRowFactoryOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsRowFactoryOptions()` | — |
| Property | `bool OptionExpandFill { get; init; }` | — |
| Property | `bool OptionFitToLongestItem { get; init; }` | — |
| Property | `bool SliderScrollable { get; init; }` | — |
| Property | `float ControlMinWidth { get; init; }` | — |
| Property | `float LabelMinWidth { get; init; }` | — |
| Property | `float OptionMaxPopupHeight { get; init; }` | — |
| Property | `float OptionMaxPopupViewportRatio { get; init; }` | — |
| Property | `float RowMinHeight { get; init; }` | — |
| Property | `float SliderValueMinWidth { get; init; }` | — |
| Property | `Func<Control, Control>? RowWrapper { get; init; }` | — |
| Property | `int RowSeparation { get; init; }` | — |
| Property | `string? EditorContainerVariation { get; init; }` | — |
| Property | `string? LabelColumnVariation { get; init; }` | — |
| Property | `string? RowContainerVariation { get; init; }` | — |
| Property | `string? RowLabelVariation { get; init; }` | — |
| Property | `string? SectionHeaderVariation { get; init; }` | — |
| Property | `string? SubtitleLabelVariation { get; init; }` | — |
| Property | `StringName? EditorContainerVariationName { get; init; }` | — |
| Property | `StringName? LabelColumnVariationName { get; init; }` | — |
| Property | `StringName? RowContainerVariationName { get; init; }` | — |
| Property | `StringName? RowLabelVariationName { get; init; }` | — |
| Property | `StringName? SectionHeaderVariationName { get; init; }` | — |
| Property | `StringName? SubtitleLabelVariationName { get; init; }` | — |
| Method | `SettingsRowFactoryOptions WithThemeVariations(StringName? sectionHeader, StringName? rowLabel, StringName? subtitleLabel, StringName? labelColumn, StringName? rowContainer, StringName? editorContainer)` | — |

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

### `SettingsShellCloseCoordinator` {#type-gframework-godot-ui-settings-settingsshellclosecoordinator}

`public sealed class SettingsShellCloseCoordinator`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsShellCloseCoordinator()` | — |
| Property | `bool IsCloseConfirmationPending { get; }` | — |
| Method | `Task<bool> EvaluateCancelActionCoreAsync(SettingsShellController controller, bool revertUnsavedChangesOnCancel, Func<Task<SettingsCloseDecision>>? confirmUnsavedChangesAsync, Action? onCloseRequested, CancellationToken cancellationToken, bool skipCancelInputCheck, Func<bool>? shouldCommitDecision, Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>? trackSettingsWork)` | — |
| Method | `Task<bool> HandleCancelActionAsync(SettingsShellController controller, bool revertUnsavedChangesOnCancel, Func<Task<SettingsCloseDecision>>? confirmUnsavedChangesAsync, Action? onCloseRequested, Action<Func<CancellationToken, Task<bool>>> scheduleDetachedClose, Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>? trackSettingsWork)` | — |
| Method | `Task<bool> RequestCloseAsync(SettingsShellController controller, bool revertUnsavedChangesOnCancel, Func<Task<SettingsCloseDecision>>? confirmUnsavedChangesAsync, Action? onCloseRequested, CancellationToken cancellationToken, Func<Func<CancellationToken, Task<bool>>, CancellationToken, Task<bool>>? trackSettingsWork)` | — |
| Method | `void CancelPendingClose()` | — |

### `SettingsShellController` {#type-gframework-godot-ui-settings-settingsshellcontroller}

`public sealed class SettingsShellController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsShellController()` | — |
| Property | `bool HasSharedDraft { get; }` | — |
| Property | `bool HasUnsavedChanges { get; }` | — |
| Property | `bool IsBusy { get; }` | — |
| Property | `IGameSettingsSection? ActiveSection { get; }` | — |
| Property | `int ActiveIndex { get; }` | — |
| Property | `IReadOnlyList<IGameSettingsSection> Sections { get; }` | — |
| Method | `bool HandleCancelInput()` | — |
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
| Method | `void ConfigureDraft<TDraft>(SettingsDraftController<TDraft> draft, Func<TDraft> loadSnapshot, Func<TDraft> createDefaults, Func<TDraft, CancellationToken, Task> commitAsync, Func<TDraft, CancellationToken, Task>? revertPreviewAsync)` | — |
| Method | `void Dispose()` | — |
| Method | `void RefreshAll()` | — |
| Method | `void RefreshLocalizedTexts()` | — |
| Method | `void RegisterDraftSection<TDraft>(IGameSettingsSection<TDraft> section)` | — |
| Method | `void RegisterSection(IGameSettingsSection section)` | — |
| Event | `event EventHandler<ActiveSettingsSectionChangedEventArgs>? ActiveSectionChanged` | — |
| Event | `event EventHandler<SettingsBusyStateChangedEventArgs>? BusyStateChanged` | — |
| Event | `event EventHandler<SettingsCancelRequestedEventArgs>? CancelRequested` | — |
| Event | `event EventHandler<SettingsDirtyStateChangedEventArgs>? DirtyStateChanged` | — |
| Event | `event EventHandler<SettingsShellOperationFailedEventArgs>? OperationFailed` | — |
| Event | `event EventHandler? ChangesApplied` | — |
| Event | `event EventHandler? ChangesReverted` | — |
| Event | `event EventHandler? LocalizedTextsRefreshed` | — |
| Event | `event EventHandler? SectionsChanged` | — |

### `SettingsShellOperationFailedEventArgs` {#type-gframework-godot-ui-settings-settingsshelloperationfailedeventargs}

`public sealed class SettingsShellOperationFailedEventArgs`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsShellOperationFailedEventArgs(string operationName, Exception exception)` | — |
| Property | `Exception Exception { get; }` | — |
| Property | `string OperationName { get; }` | — |

### `SettingsShellOperationTracker` {#type-gframework-godot-ui-settings-settingsshelloperationtracker}

`public sealed class SettingsShellOperationTracker`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SettingsShellOperationTracker()` | — |
| Property | `bool IsClosing { get; }` | — |
| Property | `bool IsOperationPending { get; }` | — |
| Property | `Task PendingOperationTask { get; }` | — |
| Method | `Task CancelAndDrainAsync(CancellationToken cancellationToken)` | — |
| Method | `Task<TResult> TrackAsync<TResult>(Func<CancellationToken, Task<TResult>> work, CancellationToken externalToken)` | — |
| Method | `void BeginSession()` | — |
| Method | `void CancelSession()` | — |
| Method | `void Dispose()` | Inherited documentation. |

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
| Property | `string? Subtitle { get; init; }` | — |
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
