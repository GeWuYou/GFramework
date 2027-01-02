---
title: "GFramework.Godot.Vfx API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Godot.Vfx."
packages:
  - "GeWuYou.GFramework.Godot.Vfx"
doc_type: "reference"
generated: true
---

# GFramework.Godot.Vfx {#overview}

Opt-in Godot 4.8 VFX, sprite-sheet manifest, act choreography, hitstop/camera-trauma, gl_compatibility shader, and pooled effect budget adapters for GFramework.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Godot.Vfx` |
| Assembly | `GFramework.Godot.Vfx` |
| Target Frameworks | `net10.0` |
| Namespaces | 8 |
| Documented Types | 94 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-godot-vfx) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Godot.Vfx.Choreography`](#ns-gframework-godot-vfx-choreography) | 13 |
| [`GFramework.Godot.Vfx.Pooling`](#ns-gframework-godot-vfx-pooling) | 22 |
| [`GFramework.Godot.Vfx.Portraits`](#ns-gframework-godot-vfx-portraits) | 23 |
| [`GFramework.Godot.Vfx.Preview`](#ns-gframework-godot-vfx-preview) | 1 |
| [`GFramework.Godot.Vfx.Rendering`](#ns-gframework-godot-vfx-rendering) | 13 |
| [`GFramework.Godot.Vfx.Shaders`](#ns-gframework-godot-vfx-shaders) | 3 |
| [`GFramework.Godot.Vfx.Sprites`](#ns-gframework-godot-vfx-sprites) | 5 |
| [`GFramework.Godot.Vfx.Text`](#ns-gframework-godot-vfx-text) | 14 |

## `GFramework.Godot.Vfx.Choreography` {#ns-gframework-godot-vfx-choreography}

### `ActChoreography` {#type-gframework-godot-vfx-choreography-actchoreography}

`public sealed class ActChoreography`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ActChoreography()` | — |
| Property | `double DurationSeconds { get; set; }` | — |
| Property | `double RecoverySeconds { get; set; }` | — |
| Property | `double WindupSeconds { get; set; }` | — |
| Property | `IReadOnlyList<ActHitBeat> Beats { get; set; }` | — |
| Property | `string ActId { get; set; }` | — |
| Method | `ActTimingSummary GetTimingSummary()` | — |
| Method | `void Validate(string paramName)` | — |

### `ActHitBeat` {#type-gframework-godot-vfx-choreography-acthitbeat}

`public readonly struct ActHitBeat`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ActHitBeat(double TimeSeconds, string? VfxCueId, string? AudioCueId, double HitstopSeconds, float Trauma, string? EventTag)` | — |
| Property | `double HitstopSeconds { get; init; }` | — |
| Property | `double TimeSeconds { get; init; }` | — |
| Property | `float Trauma { get; init; }` | — |
| Property | `string? AudioCueId { get; init; }` | — |
| Property | `string? EventTag { get; init; }` | — |
| Property | `string? VfxCueId { get; init; }` | — |

### `ActTargetDummyState` {#type-gframework-godot-vfx-choreography-acttargetdummystate}

`public sealed class ActTargetDummyState`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ActTargetDummyState(float springStiffness, float springDamping, float knockbackDecayPerSecond, float maxSwayRadians, float maxKnockbackOffset, float reducedMotionScale)` | — |
| Property | `bool IsResting { get; }` | — |
| Property | `float FlashAmount { get; }` | — |
| Property | `float KnockbackOffset { get; }` | — |
| Property | `float SwayRadians { get; }` | — |
| Method | `void ApplyHit(float impulse, float flashSeconds, bool reducedMotion)` | — |
| Method | `void Reset()` | — |
| Method | `void Step(double deltaSeconds)` | — |

### `ActTimelinePlayer` {#type-gframework-godot-vfx-choreography-acttimelineplayer}

`public sealed class ActTimelinePlayer`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ActTimelinePlayer()` | — |
| Property | `ActChoreography? Current { get; }` | — |
| Property | `bool IsPlaying { get; }` | — |
| Property | `double ElapsedSeconds { get; }` | — |
| Property | `float NormalizedProgress { get; }` | — |
| Method | `int Advance(double deltaSeconds, Action<ActHitBeat>? onBeat)` | — |
| Method | `void Start(ActChoreography choreography)` | — |
| Method | `void Stop()` | — |

### `ActTimingSummary` {#type-gframework-godot-vfx-choreography-acttimingsummary}

`public readonly struct ActTimingSummary`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ActTimingSummary()` | — |
| Property | `double DurationSeconds { get; init; }` | — |
| Property | `double RecoverySeconds { get; init; }` | — |
| Property | `double TotalHitstopSeconds { get; init; }` | — |
| Property | `double WindupSeconds { get; init; }` | — |
| Property | `double? FirstHitSeconds { get; init; }` | — |
| Property | `int HitCount { get; init; }` | — |
| Property | `int TotalBeatCount { get; init; }` | — |
| Property | `string ActId { get; init; }` | — |

### `CameraShakeSample` {#type-gframework-godot-vfx-choreography-camerashakesample}

`public readonly struct CameraShakeSample`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CameraShakeSample(float OffsetX, float OffsetY, float RotationRadians, float Trauma)` | — |
| Property | `float OffsetX { get; init; }` | — |
| Property | `float OffsetY { get; init; }` | — |
| Property | `float RotationRadians { get; init; }` | — |
| Property | `float Trauma { get; init; }` | — |

### `CameraTraumaController` {#type-gframework-godot-vfx-choreography-cameratraumacontroller}

`public sealed class CameraTraumaController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CameraTraumaController(CameraTraumaOptions? options)` | — |
| Property | `float Trauma { get; }` | — |
| Method | `CameraShakeSample Step(double deltaSeconds)` | — |
| Method | `void AddTrauma(float amount, bool reducedMotion, float densityScale)` | — |
| Method | `void Reset()` | — |

### `CameraTraumaOptions` {#type-gframework-godot-vfx-choreography-cameratraumaoptions}

`public sealed class CameraTraumaOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CameraTraumaOptions()` | — |
| Property | `float DecayPerSecond { get; set; }` | — |
| Property | `float FrequencyHz { get; set; }` | — |
| Property | `float MaxOffsetX { get; set; }` | — |
| Property | `float MaxOffsetY { get; set; }` | — |
| Property | `float MaxRotationRadians { get; set; }` | — |
| Property | `float ReducedMotionScale { get; set; }` | — |
| Method | `void Validate(string paramName)` | — |

### `CombatFeelCoordinator` {#type-gframework-godot-vfx-choreography-combatfeelcoordinator}

`public sealed class CombatFeelCoordinator`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CombatFeelCoordinator(HitstopController? hitstop, CameraTraumaController? trauma, FeedbackDensityGovernor? density)` | — |
| Property | `bool HitstopEnabled { get; set; }` | — |
| Property | `bool IsHitstopActive { get; }` | — |
| Property | `bool ReducedMotion { get; set; }` | — |
| Property | `CombatFeelFrameResult LastFrameResult { get; }` | — |
| Property | `float Density { get; }` | — |
| Property | `float KickOffsetX { get; }` | — |
| Property | `float KickOffsetY { get; }` | — |
| Property | `float ScreenShakeScale { get; set; }` | — |
| Property | `float Trauma { get; }` | — |
| Property | `Func<float, float>? DensityAttenuationCurve { get; set; }` | — |
| Method | `CombatFeelFrameResult Step(double unscaledDeltaSeconds, int activeEntityCount)` | — |
| Method | `CombatFeelFrameResult Step(double unscaledDeltaSeconds, int activeEntityCount, float? externalDensity)` | — |
| Method | `float EvaluateDensityScale(float density)` | — |
| Method | `void RequestDirectionalKick(float directionX, float directionY, float impulsePixelsPerSecond, float stiffnessOmega, float maxOffsetPx)` | — |
| Method | `void RequestImmediateKick(float directionX, float directionY, float displacementPixels, float stiffnessOmega, float maxOffsetPx, bool suppressWhenReducedMotion)` | — |
| Method | `void Reset()` | — |
| Method | `void TriggerImpact(float traumaAmount, double hitstopSeconds, float hitstopTimeScale, int eventWeight)` | — |
| Method | `void TriggerImpact(float traumaAmount, double hitstopSeconds, float hitstopTimeScale, int eventWeight, float? maxTraumaCap)` | — |

### `CombatFeelFrameResult` {#type-gframework-godot-vfx-choreography-combatfeelframeresult}

`public readonly struct CombatFeelFrameResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CombatFeelFrameResult(float EffectiveTimeScale, double ScaledSimulationDelta, bool IsHitstopActive, CameraShakeSample CameraShake, float Density)` | — |
| Property | `bool IsHitstopActive { get; init; }` | — |
| Property | `CameraShakeSample CameraShake { get; init; }` | — |
| Property | `double ScaledSimulationDelta { get; init; }` | — |
| Property | `float Density { get; init; }` | — |
| Property | `float EffectiveTimeScale { get; init; }` | — |

### `DirectionalKickSpring` {#type-gframework-godot-vfx-choreography-directionalkickspring}

`public sealed class DirectionalKickSpring`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DirectionalKickSpring()` | — |
| Property | `bool IsActive { get; }` | — |
| Property | `float OffsetX { get; }` | — |
| Property | `float OffsetY { get; }` | — |
| Method | `ValueTuple<float, float> Step(double deltaSeconds)` | — |
| Method | `void AddDisplacement(float directionX, float directionY, float displacementPixels, float stiffnessOmega, float maxOffsetPx)` | — |
| Method | `void AddImpulse(float directionX, float directionY, float impulsePixelsPerSecond, float stiffnessOmega, float maxOffsetPx)` | — |
| Method | `void Reset()` | — |

### `HitstopController` {#type-gframework-godot-vfx-choreography-hitstopcontroller}

`public sealed class HitstopController`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HitstopController(double maxDurationSeconds)` | — |
| Property | `bool IsActive { get; }` | — |
| Property | `double RemainingSeconds { get; }` | — |
| Method | `HitstopStepResult Step(double unscaledDeltaSeconds)` | — |
| Method | `void Request(double durationSeconds, float timeScale, bool reducedMotion)` | — |
| Method | `void Reset()` | — |

### `HitstopStepResult` {#type-gframework-godot-vfx-choreography-hitstopstepresult}

`public readonly struct HitstopStepResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HitstopStepResult(float EffectiveTimeScale, double ScaledDeltaSeconds, bool IsHitstopActive)` | — |
| Property | `bool IsHitstopActive { get; init; }` | — |
| Property | `double ScaledDeltaSeconds { get; init; }` | — |
| Property | `float EffectiveTimeScale { get; init; }` | — |

## `GFramework.Godot.Vfx.Pooling` {#ns-gframework-godot-vfx-pooling}

### `GodotBurstVfxInstance` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance}

`public class GodotBurstVfxInstance`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotBurstVfxInstance()` | — |
| Property | `float MinAmountRatio { get; set; }` | — |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void OnVfxActivate(VfxSpawnRequest request, float effectiveIntensity, float effectiveDurationSeconds)` | Inherited documentation. |
| Method | `void OnVfxDeactivate()` | Inherited documentation. |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `GodotBurstVfxInstance.GodotInternal` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance-godotinternal}

`protected static class GodotBurstVfxInstance.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotBurstVfxInstance.MethodName` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance-methodname}

`public class GodotBurstVfxInstance.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName CacheEmitters` | Cached name for the 'CacheEmitters' method. |
| Field | `static readonly StringName CollectRecursive` | Cached name for the 'CollectRecursive' method. |
| Field | `static readonly StringName OnVfxDeactivate` | Cached name for the 'OnVfxDeactivate' method. |

### `GodotBurstVfxInstance.PropertyName` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance-propertyname}

`public class GodotBurstVfxInstance.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _emittersCached` | Cached name for the '_emittersCached' field. |
| Field | `static readonly StringName MinAmountRatio` | Cached name for the 'MinAmountRatio' property. |

### `GodotBurstVfxInstance.SignalName` {#type-gframework-godot-vfx-pooling-godotburstvfxinstance-signalname}

`public class GodotBurstVfxInstance.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotSprite2DPool` {#type-gframework-godot-vfx-pooling-godotsprite2dpool}

`public sealed class GodotSprite2DPool`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSprite2DPool(Node parent, GodotSprite2DPoolOptions options)` | — |
| Constructor | `GodotSprite2DPool(Node parent, int maxCapacity, Func<Sprite2D>? factory)` | — |
| Property | `bool IsDisposed { get; }` | — |
| Property | `bool PreserveMaterial { get; }` | — |
| Property | `bool PreserveRegion { get; }` | — |
| Property | `int ActiveCount { get; }` | — |
| Property | `int IdleCount { get; }` | — |
| Property | `int MaxCapacity { get; }` | — |
| Property | `int TotalCount { get; }` | — |
| Method | `bool Release(Sprite2D? sprite)` | — |
| Method | `Sprite2D? Acquire(Texture2D? texture, Vector2? position, bool visible)` | — |
| Method | `void Clear()` | — |
| Method | `void Dispose()` | — |
| Method | `void Prewarm(int count)` | — |
| Method | `void ReleaseAll()` | — |

### `GodotSprite2DPoolOptions` {#type-gframework-godot-vfx-pooling-godotsprite2dpooloptions}

`public sealed class GodotSprite2DPoolOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSprite2DPoolOptions()` | — |
| Property | `Action<Sprite2D>? OnAcquire { get; set; }` | — |
| Property | `Action<Sprite2D>? OnReset { get; set; }` | — |
| Property | `bool PreserveMaterial { get; set; }` | — |
| Property | `bool PreserveRegion { get; set; }` | — |
| Property | `Func<Sprite2D>? Factory { get; set; }` | — |
| Property | `int MaxCapacity { get; set; }` | — |

### `GodotVfxInstance` {#type-gframework-godot-vfx-pooling-godotvfxinstance}

`public abstract class GodotVfxInstance`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotVfxInstance()` | — |
| Method | `void OnVfxActivate(VfxSpawnRequest request, float effectiveIntensity, float effectiveDurationSeconds)` | — |
| Method | `void OnVfxDeactivate()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `GodotVfxInstance.GodotInternal` {#type-gframework-godot-vfx-pooling-godotvfxinstance-godotinternal}

`protected static class GodotVfxInstance.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotVfxInstance.MethodName` {#type-gframework-godot-vfx-pooling-godotvfxinstance-methodname}

`public class GodotVfxInstance.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName OnVfxDeactivate` | Cached name for the 'OnVfxDeactivate' method. |

### `GodotVfxInstance.PropertyName` {#type-gframework-godot-vfx-pooling-godotvfxinstance-propertyname}

`public class GodotVfxInstance.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |

### `GodotVfxInstance.SignalName` {#type-gframework-godot-vfx-pooling-godotvfxinstance-signalname}

`public class GodotVfxInstance.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotVfxService` {#type-gframework-godot-vfx-pooling-godotvfxservice}

`public class GodotVfxService`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotVfxService()` | — |
| Constructor | `GodotVfxService(int maxActiveSlots)` | — |
| Property | `bool AutoUpdate { get; set; }` | — |
| Property | `bool ReducedMotion { get; set; }` | — |
| Property | `double ElapsedSimulationSeconds { get; }` | — |
| Property | `float Density { get; set; }` | — |
| Property | `int ActiveCount { get; }` | — |
| Property | `int Capacity { get; }` | — |
| Property | `VfxCoordinateSpace CoordinateSpace { get; set; }` | — |
| Method | `bool TrySpawn(VfxSpawnRequest request)` | — |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void ClearAll()` | — |
| Method | `void RegisterEffect(VfxEffectPolicy policy, Func<GodotVfxInstance> factory)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void Step(double scaledDelta)` | — |

### `GodotVfxService.GodotInternal` {#type-gframework-godot-vfx-pooling-godotvfxservice-godotinternal}

`protected static class GodotVfxService.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotVfxService.MethodName` {#type-gframework-godot-vfx-pooling-godotvfxservice-methodname}

`public class GodotVfxService.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName AdvanceSimulationMsec` | Cached name for the 'AdvanceSimulationMsec' method. |
| Field | `static readonly StringName ClearAll` | Cached name for the 'ClearAll' method. |
| Field | `static readonly StringName CurrentClockMsec` | Cached name for the 'CurrentClockMsec' method. |
| Field | `static readonly StringName DiscardInstance` | Cached name for the 'DiscardInstance' method. |
| Field | `static readonly StringName EnsureNotMutating` | Cached name for the 'EnsureNotMutating' method. |
| Field | `static readonly StringName RecycleExpiredCore` | Cached name for the 'RecycleExpiredCore' method. |
| Field | `static readonly StringName ShouldUseGlobalPosition` | Cached name for the 'ShouldUseGlobalPosition' method. |
| Field | `static readonly StringName Step` | Cached name for the 'Step' method. |

### `GodotVfxService.PropertyName` {#type-gframework-godot-vfx-pooling-godotvfxservice-propertyname}

`public class GodotVfxService.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _elapsedSimMsec` | Cached name for the '_elapsedSimMsec' field. |
| Field | `static readonly StringName _expiredScratch` | Cached name for the '_expiredScratch' field. |
| Field | `static readonly StringName _isMutating` | Cached name for the '_isMutating' field. |
| Field | `static readonly StringName ActiveCount` | Cached name for the 'ActiveCount' property. |
| Field | `static readonly StringName AutoUpdate` | Cached name for the 'AutoUpdate' property. |
| Field | `static readonly StringName Capacity` | Cached name for the 'Capacity' property. |
| Field | `static readonly StringName CoordinateSpace` | Cached name for the 'CoordinateSpace' property. |
| Field | `static readonly StringName Density` | Cached name for the 'Density' property. |
| Field | `static readonly StringName ElapsedSimulationSeconds` | Cached name for the 'ElapsedSimulationSeconds' property. |
| Field | `static readonly StringName ReducedMotion` | Cached name for the 'ReducedMotion' property. |

### `GodotVfxService.SignalName` {#type-gframework-godot-vfx-pooling-godotvfxservice-signalname}

`public class GodotVfxService.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `VfxBudgetDecision` {#type-gframework-godot-vfx-pooling-vfxbudgetdecision}

`public readonly struct VfxBudgetDecision`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `VfxBudgetDecision(bool Admitted, int SlotIndex, bool Preempted, float EffectiveDurationSeconds, float EffectiveIntensity)` | — |
| Property | `bool Admitted { get; init; }` | — |
| Property | `bool Preempted { get; init; }` | — |
| Property | `float EffectiveDurationSeconds { get; init; }` | — |
| Property | `float EffectiveIntensity { get; init; }` | — |
| Property | `int SlotIndex { get; init; }` | — |
| Property | `VfxBudgetDecision Rejected { get; }` | — |

### `VfxBudgetPool` {#type-gframework-godot-vfx-pooling-vfxbudgetpool}

`public sealed class VfxBudgetPool`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `VfxBudgetPool(int maxActiveSlots)` | — |
| Property | `int ActiveCount { get; }` | — |
| Property | `int Capacity { get; }` | — |
| Method | `int ExpireAt(ulong nowMsec, Span<int> expiredIndices)` | — |
| Method | `int[] ExpireAt(ulong nowMsec)` | — |
| Method | `VfxBudgetDecision TryAcquire(in VfxSpawnRequest request, ulong nowMsec, float density, bool reducedMotion)` | — |
| Method | `void RegisterPolicy(VfxEffectPolicy policy)` | — |
| Method | `void ReleaseSlot(int slotIndex)` | — |
| Method | `void Reset()` | — |

### `VfxCoordinateSpace` {#type-gframework-godot-vfx-pooling-vfxcoordinatespace}

`public enum VfxCoordinateSpace`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Global` | — |
| Field | `Local` | — |

### `VfxEffectPolicy` {#type-gframework-godot-vfx-pooling-vfxeffectpolicy}

`public sealed class VfxEffectPolicy`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `VfxEffectPolicy()` | — |
| Property | `bool RespectReducedMotion { get; set; }` | — |
| Property | `float DefaultDurationSeconds { get; set; }` | — |
| Property | `int MaxConcurrent { get; set; }` | — |
| Property | `int Priority { get; set; }` | — |
| Property | `string EffectId { get; set; }` | — |
| Property | `ulong MaxDensityAddedIntervalMsec { get; set; }` | — |
| Property | `ulong MinIntervalMsec { get; set; }` | — |
| Method | `void Validate(string paramName)` | — |

### `VfxSpawnRequest` {#type-gframework-godot-vfx-pooling-vfxspawnrequest}

`public readonly struct VfxSpawnRequest`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `VfxSpawnRequest(string EffectId, float PositionX, float PositionY, float RotationRadians, float Scale, float Intensity, int? PriorityOverride, float? DurationOverrideSeconds)` | — |
| Property | `float Intensity { get; init; }` | — |
| Property | `float PositionX { get; init; }` | — |
| Property | `float PositionY { get; init; }` | — |
| Property | `float RotationRadians { get; init; }` | — |
| Property | `float Scale { get; init; }` | — |
| Property | `float? DurationOverrideSeconds { get; init; }` | — |
| Property | `int? PriorityOverride { get; init; }` | — |
| Property | `string EffectId { get; init; }` | — |

## `GFramework.Godot.Vfx.Portraits` {#ns-gframework-godot-vfx-portraits}

### `GodotLayeredPortrait2D` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d}

`public class GodotLayeredPortrait2D`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotLayeredPortrait2D()` | — |
| Property | `bool Paused { get; set; }` | — |
| Property | `bool ReducedMotion { get; set; }` | — |
| Property | `bool ShowStaticMaster { get; set; }` | — |
| Property | `double Phase { get; set; }` | — |
| Property | `PortraitRigSpec? Rig { get; }` | — |
| Method | `void _EnterTree()` | Inherited documentation. |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Notification(int what)` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void Advance(double deltaSeconds)` | — |
| Method | `void Configure(PortraitRigSpec spec, IReadOnlyDictionary<string, Texture2D> textures)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |

### `GodotLayeredPortrait2D.GodotInternal` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d-godotinternal}

`protected static class GodotLayeredPortrait2D.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotLayeredPortrait2D.MethodName` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d-methodname}

`public class GodotLayeredPortrait2D.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _EnterTree` | Cached name for the '_EnterTree' method. |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Notification` | Cached name for the '_Notification' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName Advance` | Cached name for the 'Advance' method. |
| Field | `static readonly StringName ApplyPose` | Cached name for the 'ApplyPose' method. |
| Field | `static readonly StringName ClearStage` | Cached name for the 'ClearStage' method. |
| Field | `static readonly StringName EnsureMainThread` | Cached name for the 'EnsureMainThread' method. |
| Field | `static readonly StringName GetOrCreateAdditiveMaterial` | Cached name for the 'GetOrCreateAdditiveMaterial' method. |
| Field | `static readonly StringName RebindAdditiveMaterialsIfNeeded` | Cached name for the 'RebindAdditiveMaterialsIfNeeded' method. |
| Field | `static readonly StringName ReleaseAdditiveMaterial` | Cached name for the 'ReleaseAdditiveMaterial' method. |
| Field | `static readonly StringName UpdateStageTransform` | Cached name for the 'UpdateStageTransform' method. |
| Field | `static readonly StringName ValidateMainThreadAccess` | Cached name for the 'ValidateMainThreadAccess' method. |

### `GodotLayeredPortrait2D.PropertyName` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d-propertyname}

`public class GodotLayeredPortrait2D.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _additiveMaterial` | Cached name for the '_additiveMaterial' field. |
| Field | `static readonly StringName _ownerThreadId` | Cached name for the '_ownerThreadId' field. |
| Field | `static readonly StringName _stage` | Cached name for the '_stage' field. |
| Field | `static readonly StringName Paused` | Cached name for the 'Paused' property. |
| Field | `static readonly StringName Phase` | Cached name for the 'Phase' property. |
| Field | `static readonly StringName ReducedMotion` | Cached name for the 'ReducedMotion' property. |
| Field | `static readonly StringName ShowStaticMaster` | Cached name for the 'ShowStaticMaster' property. |

### `GodotLayeredPortrait2D.SignalName` {#type-gframework-godot-vfx-portraits-godotlayeredportrait2d-signalname}

`public class GodotLayeredPortrait2D.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `LayeredMeshDeformer` {#type-gframework-godot-vfx-portraits-layeredmeshdeformer}

`public static class LayeredMeshDeformer`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `float EvaluateBlinkAlpha(PortraitBlinkSpec blink, double phase, double loopDurationSeconds)` | — |
| Method | `float EvaluatePointDisplacementPx(PortraitLayerSpec layer, float nx, float ny, double phase, int canvasWidth, int canvasHeight)` | — |
| Method | `float EvaluatePulseOpacity(PortraitPulseSpec pulse, double phase)` | — |
| Method | `PortraitLayerSpec ResolveEffectiveDeformLayer(PortraitRigSpec rig, PortraitLayerSpec layer)` | — |
| Method | `PortraitMeshAuditResult AuditMeshIntegrity(PortraitLayerSpec layer, int phases, int cols, int rows, float aspectRatio)` | — |
| Method | `PortraitRestGrid BuildRestGrid(PortraitBounds bounds, int cols, int rows)` | — |
| Method | `Vector2 EvaluatePoint(PortraitLayerSpec layer, float nx, float ny, double phase, float aspectRatio)` | — |
| Method | `void EvaluateVertices(PortraitLayerSpec layer, PortraitRestGrid restGrid, double phase, Span<Vector2> destination, float aspectRatio)` | — |

### `PortraitBlinkSpec` {#type-gframework-godot-vfx-portraits-portraitblinkspec}

`public sealed class PortraitBlinkSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitBlinkSpec()` | — |
| Property | `float BlinkDurationSec { get; set; }` | — |
| Property | `float BlinkPhase { get; set; }` | — |
| Property | `IReadOnlyList<PortraitEyeEllipse> EyeEllipses { get; set; }` | — |
| Property | `string? HeadLayerId { get; set; }` | — |
| Method | `void Validate(string paramName)` | — |

### `PortraitBounds` {#type-gframework-godot-vfx-portraits-portraitbounds}

`public readonly struct PortraitBounds`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitBounds()` | — |
| Constructor | `PortraitBounds(float X0, float Y0, float X1, float Y1)` | — |
| Property | `float X0 { get; init; }` | — |
| Property | `float X1 { get; init; }` | — |
| Property | `float Y0 { get; init; }` | — |
| Property | `float Y1 { get; init; }` | — |
| Property | `PortraitBounds Full { get; }` | — |
| Method | `void Validate(string paramName)` | — |

### `PortraitChestBounceSpec` {#type-gframework-godot-vfx-portraits-portraitchestbouncespec}

`public sealed class PortraitChestBounceSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitChestBounceSpec()` | — |
| Property | `float BreathLift { get; set; }` | — |
| Property | `float BreathSwell { get; set; }` | — |
| Property | `float Cx { get; set; }` | — |
| Property | `float Cy { get; set; }` | — |
| Property | `float JiggleAmp { get; set; }` | — |
| Property | `float Rx { get; set; }` | — |
| Property | `float Ry { get; set; }` | — |
| Property | `int PeriodMult { get; set; }` | — |
| Method | `void Validate(string paramName)` | — |

### `PortraitDeformMode` {#type-gframework-godot-vfx-portraits-portraitdeformmode}

`public enum PortraitDeformMode`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Linear` | — |
| Field | `Rigid` | — |
| Field | `SplineFlow` | — |
| Field | `StrandFlow` | — |

### `PortraitEyeEllipse` {#type-gframework-godot-vfx-portraits-portraiteyeellipse}

`public readonly struct PortraitEyeEllipse`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitEyeEllipse(float Cx, float Cy, float Rx, float Ry)` | — |
| Property | `float Cx { get; init; }` | — |
| Property | `float Cy { get; init; }` | — |
| Property | `float Rx { get; init; }` | — |
| Property | `float Ry { get; init; }` | — |
| Method | `void Validate(string paramName)` | — |

### `PortraitGlintSpec` {#type-gframework-godot-vfx-portraits-portraitglintspec}

`public sealed class PortraitGlintSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitGlintSpec()` | — |
| Property | `float DarkBoost { get; set; }` | — |
| Property | `float DirX { get; set; }` | — |
| Property | `float DirY { get; set; }` | — |
| Property | `float PhaseOffset { get; set; }` | — |
| Property | `float Strength { get; set; }` | — |
| Property | `float SweepSpan { get; set; }` | — |
| Property | `float SweepStart { get; set; }` | — |
| Property | `int PeriodMult { get; set; }` | — |
| Method | `void Validate(string paramName)` | — |

### `PortraitLayerKind` {#type-gframework-godot-vfx-portraits-portraitlayerkind}

`public enum PortraitLayerKind`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `Background` | — |
| Field | `Blink` | — |
| Field | `Glow` | — |
| Field | `Part` | — |

### `PortraitLayerSpec` {#type-gframework-godot-vfx-portraits-portraitlayerspec}

`public sealed class PortraitLayerSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitLayerSpec()` | — |
| Property | `float Opacity { get; set; }` | — |
| Property | `float ZDepth { get; set; }` | — |
| Property | `PortraitBlinkSpec? Blink { get; set; }` | — |
| Property | `PortraitBounds Bounds { get; set; }` | — |
| Property | `PortraitChestBounceSpec? ChestBounce { get; set; }` | — |
| Property | `PortraitGlintSpec? Glint { get; set; }` | — |
| Property | `PortraitLayerKind Kind { get; set; }` | — |
| Property | `PortraitMotionSpec? Motion { get; set; }` | — |
| Property | `PortraitParentPivotSpec? ParentPivot { get; set; }` | — |
| Property | `PortraitPinSpec? Pin { get; set; }` | — |
| Property | `PortraitPulseSpec? Pulse { get; set; }` | — |
| Property | `PortraitSwaySpec? Sway { get; set; }` | — |
| Property | `string Id { get; set; }` | — |
| Property | `string? Role { get; set; }` | — |
| Property | `string? TexturePath { get; set; }` | — |
| Method | `void Validate(string paramName)` | — |

### `PortraitMeshAuditResult` {#type-gframework-godot-vfx-portraits-portraitmeshauditresult}

`public readonly struct PortraitMeshAuditResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitMeshAuditResult(int FlippedTriangles, float MinEdgeStretch, float MaxEdgeStretch, bool IsValid)` | — |
| Property | `bool IsValid { get; init; }` | — |
| Property | `float MaxEdgeStretch { get; init; }` | — |
| Property | `float MinEdgeStretch { get; init; }` | — |
| Property | `int FlippedTriangles { get; init; }` | — |

### `PortraitMotionSpec` {#type-gframework-godot-vfx-portraits-portraitmotionspec}

`public sealed class PortraitMotionSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitMotionSpec()` | — |
| Property | `bool FloatEnabled { get; set; }` | — |
| Property | `float PendulumDeg { get; set; }` | — |
| Property | `float PhaseOffset { get; set; }` | — |
| Property | `int PeriodMult { get; set; }` | — |
| Method | `void Validate(string paramName)` | — |

### `PortraitParentPivotSpec` {#type-gframework-godot-vfx-portraits-portraitparentpivotspec}

`public readonly struct PortraitParentPivotSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitParentPivotSpec(float X, float Y, float PendulumDeg, int PeriodMult, float PhaseOffset)` | — |
| Property | `float PendulumDeg { get; init; }` | — |
| Property | `float PhaseOffset { get; init; }` | — |
| Property | `float X { get; init; }` | — |
| Property | `float Y { get; init; }` | — |
| Property | `int PeriodMult { get; init; }` | — |
| Method | `void Validate(string paramName)` | — |

### `PortraitPinSpec` {#type-gframework-godot-vfx-portraits-portraitpinspec}

`public readonly struct PortraitPinSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitPinSpec(float X0, float Y0, float X1, float Y1, float FixedRadius, float InfluenceRadius)` | — |
| Property | `float FixedRadius { get; init; }` | — |
| Property | `float InfluenceRadius { get; init; }` | — |
| Property | `float X0 { get; init; }` | — |
| Property | `float X1 { get; init; }` | — |
| Property | `float Y0 { get; init; }` | — |
| Property | `float Y1 { get; init; }` | — |
| Method | `void Validate(string paramName)` | — |

### `PortraitPulseSpec` {#type-gframework-godot-vfx-portraits-portraitpulsespec}

`public sealed class PortraitPulseSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitPulseSpec()` | — |
| Property | `float MaxOpacity { get; set; }` | — |
| Property | `float MinOpacity { get; set; }` | — |
| Property | `float PhaseOffset { get; set; }` | — |
| Property | `int PeriodMult { get; set; }` | — |
| Method | `void Validate(string paramName)` | — |

### `PortraitRestGrid` {#type-gframework-godot-vfx-portraits-portraitrestgrid}

`public sealed class PortraitRestGrid`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitRestGrid(Vector2[] restPositions, Vector2[] uvs, int[] indices, int cols, int rows)` | — |
| Property | `int Cols { get; }` | — |
| Property | `int Rows { get; }` | — |
| Property | `int[] Indices { get; }` | — |
| Property | `Vector2[] RestPositions { get; }` | — |
| Property | `Vector2[] Uvs { get; }` | — |

### `PortraitRigParser` {#type-gframework-godot-vfx-portraits-portraitrigparser}

`public static class PortraitRigParser`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `PortraitRigSpec Parse(string json)` | — |

### `PortraitRigSpec` {#type-gframework-godot-vfx-portraits-portraitrigspec}

`public sealed class PortraitRigSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitRigSpec()` | — |
| Property | `double LoopDurationSeconds { get; set; }` | — |
| Property | `int CanvasHeight { get; set; }` | — |
| Property | `int CanvasWidth { get; set; }` | — |
| Property | `int GridCols { get; set; }` | — |
| Property | `int GridRows { get; set; }` | — |
| Property | `int SchemaVersion { get; set; }` | — |
| Property | `IReadOnlyList<PortraitLayerSpec> Layers { get; set; }` | — |
| Method | `void Validate(string paramName)` | — |
| Field | `const int MaxGridSubdivisions` | — |
| Field | `const int MinGridSubdivisions` | — |
| Field | `const int SupportedSchemaVersion` | — |

### `PortraitSwaySpec` {#type-gframework-godot-vfx-portraits-portraitswayspec}

`public sealed class PortraitSwaySpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PortraitSwaySpec()` | — |
| Property | `float Amplitude { get; set; }` | — |
| Property | `float DirectionDeg { get; set; }` | — |
| Property | `float Irregularity { get; set; }` | — |
| Property | `float PhaseOffset { get; set; }` | — |
| Property | `float StrandSpread { get; set; }` | — |
| Property | `float WaveFreq { get; set; }` | — |
| Property | `int PeriodMult { get; set; }` | — |
| Property | `PortraitDeformMode Mode { get; set; }` | — |
| Method | `void Validate(string paramName)` | — |

## `GFramework.Godot.Vfx.Preview` {#ns-gframework-godot-vfx-preview}

### `VisualWorkbenchSnapshots` {#type-gframework-godot-vfx-preview-visualworkbenchsnapshots}

`public sealed class VisualWorkbenchSnapshots`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `VisualWorkbenchSnapshots()` | — |
| Property | `bool HasSlotA { get; }` | — |
| Property | `bool HasSlotB { get; }` | — |
| Property | `string ActiveSlot { get; }` | — |
| Method | `bool ApplySlotA()` | — |
| Method | `bool ApplySlotB()` | — |
| Method | `bool TryGetValue(string key, out double value)` | — |
| Method | `double GetValue(string key)` | — |
| Method | `IReadOnlyList<string> ExportDiffLines()` | — |
| Method | `string ToggleAB()` | — |
| Method | `void RegisterDefault(string key, double value)` | — |
| Method | `void ResetToDefaults()` | — |
| Method | `void SaveSlotA()` | — |
| Method | `void SaveSlotB()` | — |
| Method | `void SetValue(string key, double value)` | — |
| Field | `const string CustomSlotLabel` | — |
| Field | `const string DefaultSlotLabel` | — |
| Field | `const string SlotALabel` | — |
| Field | `const string SlotBLabel` | — |

## `GFramework.Godot.Vfx.Rendering` {#ns-gframework-godot-vfx-rendering}

### `DualLayerBurstOverlay` {#type-gframework-godot-vfx-rendering-duallayerburstoverlay}

`public class DualLayerBurstOverlay`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DualLayerBurstOverlay()` | — |
| Property | `bool AutoUpdate { get; set; }` | — |
| Property | `bool UseDualLayerGlowShader { get; set; }` | — |
| Property | `int ActiveBurstCount { get; }` | — |
| Property | `int MaxConcurrentBursts { get; set; }` | — |
| Property | `VfxCoordinateSpace CoordinateSpace { get; set; }` | — |
| Method | `bool ResolveUseGlowShader(DualLayerBurstSpec spec, bool overlayDefaultUseGlowShader)` | — |
| Method | `bool SpawnBurst(DualLayerBurstSpec spec)` | — |
| Method | `DualLayerBurstSample EvaluateBurstSample(double ageSeconds, double durationSeconds, float startScale, float endScale, float additiveScaleMultiplier, bool reducedMotion)` | — |
| Method | `float EvaluateGlowShaderIntensity(float baseIntensity, float additiveOpacity)` | — |
| Method | `void _ExitTree()` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void Clear()` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void Step(double scaledDelta)` | — |
| Method | `void Step(double scaledDelta, bool reducedMotion)` | — |

### `DualLayerBurstOverlay.GodotInternal` {#type-gframework-godot-vfx-rendering-duallayerburstoverlay-godotinternal}

`protected static class DualLayerBurstOverlay.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `DualLayerBurstOverlay.MethodName` {#type-gframework-godot-vfx-rendering-duallayerburstoverlay-methodname}

`public class DualLayerBurstOverlay.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _ExitTree` | Cached name for the '_ExitTree' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName ApplySpritePosition` | Cached name for the 'ApplySpritePosition' method. |
| Field | `static readonly StringName Clear` | Cached name for the 'Clear' method. |
| Field | `static readonly StringName EnsureLayersAndPools` | Cached name for the 'EnsureLayersAndPools' method. |
| Field | `static readonly StringName EvaluateGlowShaderIntensity` | Cached name for the 'EvaluateGlowShaderIntensity' method. |
| Field | `static readonly StringName Step` | Cached name for the 'Step' method. |

### `DualLayerBurstOverlay.PropertyName` {#type-gframework-godot-vfx-rendering-duallayerburstoverlay-propertyname}

`public class DualLayerBurstOverlay.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName _additiveLayer` | Cached name for the '_additiveLayer' field. |
| Field | `static readonly StringName _additiveMaterial` | Cached name for the '_additiveMaterial' field. |
| Field | `static readonly StringName _alphaLayer` | Cached name for the '_alphaLayer' field. |
| Field | `static readonly StringName _maxConcurrentBursts` | Cached name for the '_maxConcurrentBursts' field. |
| Field | `static readonly StringName ActiveBurstCount` | Cached name for the 'ActiveBurstCount' property. |
| Field | `static readonly StringName AutoUpdate` | Cached name for the 'AutoUpdate' property. |
| Field | `static readonly StringName CoordinateSpace` | Cached name for the 'CoordinateSpace' property. |
| Field | `static readonly StringName MaxConcurrentBursts` | Cached name for the 'MaxConcurrentBursts' property. |
| Field | `static readonly StringName UseDualLayerGlowShader` | Cached name for the 'UseDualLayerGlowShader' property. |

### `DualLayerBurstOverlay.SignalName` {#type-gframework-godot-vfx-rendering-duallayerburstoverlay-signalname}

`public class DualLayerBurstOverlay.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `DualLayerBurstSample` {#type-gframework-godot-vfx-rendering-duallayerburstsample}

`public readonly struct DualLayerBurstSample`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DualLayerBurstSample(float NormalizedAge, float AlphaScale, float AdditiveScale, float AlphaOpacity, float AdditiveOpacity, bool IsExpired)` | — |
| Property | `bool IsExpired { get; init; }` | — |
| Property | `float AdditiveOpacity { get; init; }` | — |
| Property | `float AdditiveScale { get; init; }` | — |
| Property | `float AlphaOpacity { get; init; }` | — |
| Property | `float AlphaScale { get; init; }` | — |
| Property | `float NormalizedAge { get; init; }` | — |

### `DualLayerBurstSpec` {#type-gframework-godot-vfx-rendering-duallayerburstspec}

`public sealed class DualLayerBurstSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DualLayerBurstSpec(Vector2 Position, Texture2D? AlphaTexture, Texture2D? AdditiveTexture, Color AlphaColor, Color AdditiveColor, float StartScale, float EndScale, float DurationSeconds, float RotationRadians, float AdditiveScaleMultiplier)` | — |
| Property | `bool? UseGlowShader { get; init; }` | — |
| Property | `Color AdditiveColor { get; init; }` | — |
| Property | `Color AlphaColor { get; init; }` | — |
| Property | `Color? GlowCoreColor { get; init; }` | — |
| Property | `float AdditiveScaleMultiplier { get; init; }` | — |
| Property | `float DurationSeconds { get; init; }` | — |
| Property | `float EndScale { get; init; }` | — |
| Property | `float GlowCoreRadius { get; init; }` | — |
| Property | `float GlowIntensity { get; init; }` | — |
| Property | `float GlowSoftness { get; init; }` | — |
| Property | `float RotationRadians { get; init; }` | — |
| Property | `float StartScale { get; init; }` | — |
| Property | `Texture2D? AdditiveTexture { get; init; }` | — |
| Property | `Texture2D? AlphaTexture { get; init; }` | — |
| Property | `Vector2 Position { get; init; }` | — |

### `GodotMultiMesh2DBuffer` {#type-gframework-godot-vfx-rendering-godotmultimesh2dbuffer}

`public sealed class GodotMultiMesh2DBuffer`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotMultiMesh2DBuffer(MultiMesh multiMesh, int initialCapacity, bool useColors, bool useCustomData)` | — |
| Property | `Aabb? CustomAabb { get; set; }` | — |
| Property | `int Capacity { get; }` | — |
| Property | `int Count { get; }` | — |
| Property | `int FloatsPerInstance { get; }` | — |
| Property | `int ShrinkFloorCapacity { get; set; }` | — |
| Property | `int ShrinkHysteresisFrames { get; set; }` | — |
| Property | `ReadOnlySpan<float> StagingBuffer { get; }` | — |
| Method | `Aabb ComputeBounds2D(ReadOnlySpan<float> buffer, int count, int stride, float padding)` | — |
| Method | `int ComputeFloatsPerInstance(bool useColors, bool useCustomData)` | — |
| Method | `int ComputeNextCapacity(int currentCapacity, int requiredCount)` | — |
| Method | `int ComputeNextShrinkCapacity(int currentCapacity, int requiredCount, int shrinkFloor)` | — |
| Method | `void BeginFrame()` | — |
| Method | `void Flush()` | — |
| Method | `void PackInstance2D(Span<float> destination, int instanceIndex, Transform2D transform, bool useColors, Color color, bool useCustomData, Color customData)` | — |
| Method | `void Push(Transform2D transform, Color? color, Color? customData)` | — |
| Method | `void TrimExcess()` | — |

### `GodotPingPongBlurBuffer` {#type-gframework-godot-vfx-rendering-godotpingpongblurbuffer}

`public sealed class GodotPingPongBlurBuffer`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotPingPongBlurBuffer(int downsampleFactor, int iterations, float baseBlurOffset, int minDimension, int maxDimension)` | — |
| Property | `bool IsAttached { get; }` | — |
| Property | `bool IsDisposed { get; }` | — |
| Property | `float BaseBlurOffset { get; }` | — |
| Property | `int DownsampleFactor { get; }` | — |
| Property | `int Iterations { get; }` | — |
| Property | `int LastExecutedPassCount { get; }` | — |
| Property | `int MaxDimension { get; }` | — |
| Property | `int MinDimension { get; }` | — |
| Property | `int PassCount { get; }` | — |
| Property | `Vector2I CurrentBufferSize { get; }` | — |
| Property | `ViewportTexture? OutputTexture { get; }` | — |
| Method | `bool EnsureSize(Vector2I sourceSize)` | — |
| Method | `bool ShouldResizeBuffer(Vector2I currentSize, Vector2I desiredSize)` | — |
| Method | `ValueTuple<int, float, Vector2I>[] ComputeDualKawasePassPlan(Vector2I sourceSize, int downsampleFactor, int iterations, float baseOffset, float stepIncrement, int minDimension, int maxDimension)` | — |
| Method | `ValueTuple<int, float>[] ComputeDualKawaseSchedule(int iterations, float baseOffset, float stepIncrement)` | — |
| Method | `Vector2I ComputeBufferSize(Vector2I sourceSize, int downsampleFactor, int minDimension, int maxDimension)` | — |
| Method | `ViewportTexture? Execute(Texture2D? sourceTexture, Vector2I? sourceSizeOverride)` | — |
| Method | `void Attach(Node hostParent, Vector2I initialSourceSize)` | — |
| Method | `void Dispose()` | — |

### `GodotVisualAssetRegistry<TAsset>` {#type-gframework-godot-vfx-rendering-godotvisualassetregistry-1}

`public sealed class GodotVisualAssetRegistry<TAsset>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotVisualAssetRegistry(Func<string, TAsset?>? loader, Func<string, TAsset>? fallbackFactory, Action<TAsset>? disposer, int maxEntries, IEqualityComparer<string>? comparer)` | — |
| Property | `bool IsDisposed { get; }` | — |
| Property | `int Count { get; }` | — |
| Property | `int MaxEntries { get; }` | — |
| Property | `long EvictionCount { get; }` | — |
| Property | `long FallbackCount { get; }` | — |
| Property | `long HitCount { get; }` | — |
| Property | `long MissCount { get; }` | — |
| Method | `bool ContainsKey(string key)` | — |
| Method | `bool Invalidate(string key)` | — |
| Method | `bool TryGet(string key, out TAsset? asset)` | — |
| Method | `int InvalidateFallbacks()` | — |
| Method | `TAsset? GetOrLoad(string key, bool ownsLoadedLifetime)` | — |
| Method | `void Clear()` | — |
| Method | `void Dispose()` | — |
| Method | `void Register(string key, TAsset asset, bool ownsLifetime)` | — |
| Method | `void RegisterPath(string key, string resourcePath)` | — |

### `HollowRingMeshData` {#type-gframework-godot-vfx-rendering-hollowringmeshdata}

`public sealed class HollowRingMeshData`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HollowRingMeshData(Vector2[] Vertices, Vector2[] Uvs, int[] Indices, float InnerRadius, float OuterRadius, int Segments)` | — |
| Property | `float InnerRadius { get; init; }` | — |
| Property | `float OuterRadius { get; init; }` | — |
| Property | `int Segments { get; init; }` | — |
| Property | `int[] Indices { get; init; }` | — |
| Property | `Vector2[] Uvs { get; init; }` | — |
| Property | `Vector2[] Vertices { get; init; }` | — |

### `ProceduralVfxMeshBuilder` {#type-gframework-godot-vfx-rendering-proceduralvfxmeshbuilder}

`public static class ProceduralVfxMeshBuilder`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ArrayMesh CreateHollowRingMesh(float innerRadius, float outerRadius, int segments)` | — |
| Method | `HollowRingMeshData BuildHollowRingGeometry(float innerRadius, float outerRadius, int segments)` | — |

### `ProceduralVfxTextureFactory` {#type-gframework-godot-vfx-rendering-proceduralvfxtexturefactory}

`public static class ProceduralVfxTextureFactory`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `byte[] BuildManhattanDiamondRgba8(int size, Color? tint, float edgeSharpness)` | — |
| Method | `byte[] BuildSoftRadialRgba8(int size, Color? tint, float falloffExponent, float coreRadius)` | — |
| Method | `ImageTexture CreateManhattanDiamondTexture(int size, Color? tint, float edgeSharpness)` | — |
| Method | `ImageTexture CreateSoftRadialTexture(int size, Color? tint, float falloffExponent, float coreRadius)` | — |

## `GFramework.Godot.Vfx.Shaders` {#ns-gframework-godot-vfx-shaders}

### `GodotVisualShaders` {#type-gframework-godot-vfx-shaders-godotvisualshaders}

`public static class GodotVisualShaders`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `ShaderMaterial CreateAtlas2DInstancedMaterial()` | — |
| Method | `ShaderMaterial CreateDualBufferPaletteFxMaterial()` | — |
| Method | `ShaderMaterial CreateDualKawaseBlurMaterial()` | — |
| Method | `ShaderMaterial CreateDualLayerGlowMaterial()` | — |
| Method | `ShaderMaterial CreateEntityTintRimFlashMaterial()` | — |
| Method | `ShaderMaterial CreateHitFlashDissolveMaterial()` | — |
| Method | `ShaderMaterial CreateInstancedAtlasRimFlashMaterial()` | — |
| Method | `ShaderMaterial CreatePaletteMaskMaterial()` | — |
| Method | `ShaderMaterial CreatePixelGridDissolveMaterial()` | — |
| Method | `ShaderMaterial CreatePortraitGlintAdditiveMaterial()` | — |
| Method | `ShaderMaterial CreatePortraitGlintMaterial()` | — |
| Method | `ShaderMaterial CreateScreenSpaceAcrylicBlurMaterial()` | — |
| Method | `ShaderMaterial CreateSteppedNormalMetallicMaterial()` | — |
| Method | `void ClearShaderCache()` | — |
| Field | `const string Atlas2DInstancedShaderCode` | — |
| Field | `const string DualBufferPaletteFxShaderCode` | — |
| Field | `const string DualKawaseBlurShaderCode` | — |
| Field | `const string DualLayerAdditiveGlowShaderCode` | — |
| Field | `const string EntityTintRimFlashShaderCode` | — |
| Field | `const string HitFlashDissolveShaderCode` | — |
| Field | `const string InstancedAtlasRimFlashShaderCode` | — |
| Field | `const string PaletteMaskSwapShaderCode` | — |
| Field | `const string PixelGridDissolveShaderCode` | — |
| Field | `const string PortraitGlintAdditiveShaderCode` | — |
| Field | `const string PortraitGlintShaderCode` | — |
| Field | `const string ScreenSpaceAcrylicBlurShaderCode` | — |
| Field | `const string SteppedNormalMetallicShaderCode` | — |

### `GodotVisualShaders.UniformNames` {#type-gframework-godot-vfx-shaders-godotvisualshaders-uniformnames}

`public static class GodotVisualShaders.UniformNames`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `const string AccentColor` | — |
| Field | `const string AmbientColor` | — |
| Field | `const string AtlasGrid` | — |
| Field | `const string AtlasInsetPx` | — |
| Field | `const string BackdropBrightness` | — |
| Field | `const string BiomeColor` | — |
| Field | `const string BiomeStrength` | — |
| Field | `const string BlurOffset` | — |
| Field | `const string BlurRadiusPx` | — |
| Field | `const string BorderColor` | — |
| Field | `const string BorderWidthPx` | — |
| Field | `const string ClayMode` | — |
| Field | `const string CoolTint` | — |
| Field | `const string CoreColor` | — |
| Field | `const string CoreRadius` | — |
| Field | `const string CornerRadiusPx` | — |
| Field | `const string DesaturateAmount` | — |
| Field | `const string DiffuseSteps` | — |
| Field | `const string DirectionalWeight` | — |
| Field | `const string DissolveAmount` | — |
| Field | `const string DissolveDirection` | — |
| Field | `const string DissolveEdgeColor` | — |
| Field | `const string DissolveEdgeWidth` | — |
| Field | `const string FactionColor` | — |
| Field | `const string FactionStrength` | — |
| Field | `const string FlashAmount` | — |
| Field | `const string FlashColor` | — |
| Field | `const string GlintDarkBoost` | — |
| Field | `const string GlintDir` | — |
| Field | `const string GlintPhase` | — |
| Field | `const string GlintStrength` | — |
| Field | `const string GlintSweepSpan` | — |
| Field | `const string GlintSweepStart` | — |
| Field | `const string GlowColor` | — |
| Field | `const string GlowStrength` | — |
| Field | `const string HaloColor` | — |
| Field | `const string Intensity` | — |
| Field | `const string LightColor` | — |
| Field | `const string LightDir` | — |
| Field | `const string MetallicMap` | — |
| Field | `const string NoiseScale` | — |
| Field | `const string NoiseTexture` | — |
| Field | `const string NormalMap` | — |
| Field | `const string NormalStrength` | — |
| Field | `const string PaletteRamp` | — |
| Field | `const string PassMode` | — |
| Field | `const string PixelBlockSize` | — |
| Field | `const string PrimaryColor` | — |
| Field | `const string PulseAmount` | — |
| Field | `const string PulseSpeed` | — |
| Field | `const string RectSizePx` | — |
| Field | `const string RegionUvRect` | — |
| Field | `const string RimColor` | — |
| Field | `const string RimStrength` | — |
| Field | `const string RimWidthPx` | — |
| Field | `const string ScreenTexture` | — |
| Field | `const string SecondaryColor` | — |
| Field | `const string Shininess` | — |
| Field | `const string Softness` | — |
| Field | `const string SpecularStrength` | — |
| Field | `const string TintColor` | — |
| Field | `const string TintStrength` | — |
| Field | `const string UseMetallicMap` | — |
| Field | `const string UseNoiseTexture` | — |
| Field | `const string UseNormalMap` | — |
| Field | `const string UsePaletteRamp` | — |
| Field | `const string UvFlipY` | — |
| Field | `const string WarmTint` | — |

### `GodotVisualShaders.Uniforms` {#type-gframework-godot-vfx-shaders-godotvisualshaders-uniforms}

`public static class GodotVisualShaders.Uniforms`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `static readonly StringName AccentColor` | — |
| Field | `static readonly StringName AmbientColor` | — |
| Field | `static readonly StringName AtlasGrid` | — |
| Field | `static readonly StringName AtlasInsetPx` | — |
| Field | `static readonly StringName BackdropBrightness` | — |
| Field | `static readonly StringName BiomeColor` | — |
| Field | `static readonly StringName BiomeStrength` | — |
| Field | `static readonly StringName BlurOffset` | — |
| Field | `static readonly StringName BlurRadiusPx` | — |
| Field | `static readonly StringName BorderColor` | — |
| Field | `static readonly StringName BorderWidthPx` | — |
| Field | `static readonly StringName ClayMode` | — |
| Field | `static readonly StringName CoolTint` | — |
| Field | `static readonly StringName CoreColor` | — |
| Field | `static readonly StringName CoreRadius` | — |
| Field | `static readonly StringName CornerRadiusPx` | — |
| Field | `static readonly StringName DesaturateAmount` | — |
| Field | `static readonly StringName DiffuseSteps` | — |
| Field | `static readonly StringName DirectionalWeight` | — |
| Field | `static readonly StringName DissolveAmount` | — |
| Field | `static readonly StringName DissolveDirection` | — |
| Field | `static readonly StringName DissolveEdgeColor` | — |
| Field | `static readonly StringName DissolveEdgeWidth` | — |
| Field | `static readonly StringName FactionColor` | — |
| Field | `static readonly StringName FactionStrength` | — |
| Field | `static readonly StringName FlashAmount` | — |
| Field | `static readonly StringName FlashColor` | — |
| Field | `static readonly StringName GlintDarkBoost` | — |
| Field | `static readonly StringName GlintDir` | — |
| Field | `static readonly StringName GlintPhase` | — |
| Field | `static readonly StringName GlintStrength` | — |
| Field | `static readonly StringName GlintSweepSpan` | — |
| Field | `static readonly StringName GlintSweepStart` | — |
| Field | `static readonly StringName GlowColor` | — |
| Field | `static readonly StringName GlowStrength` | — |
| Field | `static readonly StringName HaloColor` | — |
| Field | `static readonly StringName Intensity` | — |
| Field | `static readonly StringName LightColor` | — |
| Field | `static readonly StringName LightDir` | — |
| Field | `static readonly StringName MetallicMap` | — |
| Field | `static readonly StringName NoiseScale` | — |
| Field | `static readonly StringName NoiseTexture` | — |
| Field | `static readonly StringName NormalMap` | — |
| Field | `static readonly StringName NormalStrength` | — |
| Field | `static readonly StringName PaletteRamp` | — |
| Field | `static readonly StringName PassMode` | — |
| Field | `static readonly StringName PixelBlockSize` | — |
| Field | `static readonly StringName PrimaryColor` | — |
| Field | `static readonly StringName PulseAmount` | — |
| Field | `static readonly StringName PulseSpeed` | — |
| Field | `static readonly StringName RectSizePx` | — |
| Field | `static readonly StringName RegionUvRect` | — |
| Field | `static readonly StringName RimColor` | — |
| Field | `static readonly StringName RimStrength` | — |
| Field | `static readonly StringName RimWidthPx` | — |
| Field | `static readonly StringName ScreenTexture` | — |
| Field | `static readonly StringName SecondaryColor` | — |
| Field | `static readonly StringName Shininess` | — |
| Field | `static readonly StringName Softness` | — |
| Field | `static readonly StringName SpecularStrength` | — |
| Field | `static readonly StringName TintColor` | — |
| Field | `static readonly StringName TintStrength` | — |
| Field | `static readonly StringName UseMetallicMap` | — |
| Field | `static readonly StringName UseNoiseTexture` | — |
| Field | `static readonly StringName UseNormalMap` | — |
| Field | `static readonly StringName UsePaletteRamp` | — |
| Field | `static readonly StringName UvFlipY` | — |
| Field | `static readonly StringName WarmTint` | — |

## `GFramework.Godot.Vfx.Sprites` {#ns-gframework-godot-vfx-sprites}

### `PixelRegionAnimator` {#type-gframework-godot-vfx-sprites-pixelregionanimator}

`public sealed class PixelRegionAnimator`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PixelRegionAnimator(IEnumerable<Rect2> frames, double fps, bool loop, bool pingPong)` | — |
| Constructor | `PixelRegionAnimator(IEnumerable<Rect2> frames, IEnumerable<double> frameDurationsSeconds, bool loop, bool pingPong)` | — |
| Property | `bool HasVariableFrameDurations { get; }` | — |
| Property | `bool IsDirty { get; }` | — |
| Property | `bool IsFinished { get; }` | — |
| Property | `bool Loop { get; set; }` | — |
| Property | `bool PingPong { get; set; }` | — |
| Property | `double CurrentFrameDurationSeconds { get; }` | — |
| Property | `int CurrentFrameIndex { get; }` | — |
| Property | `int FrameCount { get; }` | — |
| Property | `Rect2 CurrentRegion { get; }` | — |
| Method | `bool ApplyDirtyImageUpdate(ref ImageTexture? texture, Image source, ref bool dirty)` | — |
| Method | `bool ConsumeDirty()` | — |
| Method | `bool Update(double deltaSeconds)` | — |
| Method | `double GetFrameDuration(int frameIndex)` | — |
| Method | `void Reset()` | — |
| Method | `void SetFps(double fps)` | — |
| Method | `void SetFrameDurations(IEnumerable<double> frameDurationsSeconds)` | — |

### `SpriteFramesBuilder` {#type-gframework-godot-vfx-sprites-spriteframesbuilder}

`public static class SpriteFramesBuilder`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `SpriteFrames Build(SpriteSheetSpec spec, Texture2D atlas)` | — |

### `SpriteSheetAnimationSpec` {#type-gframework-godot-vfx-sprites-spritesheetanimationspec}

`public sealed class SpriteSheetAnimationSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SpriteSheetAnimationSpec()` | — |
| Property | `bool Loop { get; set; }` | — |
| Property | `float Fps { get; set; }` | — |
| Property | `int FrameCount { get; set; }` | — |
| Property | `int Row { get; set; }` | — |
| Property | `int StartColumn { get; set; }` | — |
| Property | `string Name { get; set; }` | — |
| Method | `void Validate(int columns, int rows, string paramName)` | — |

### `SpriteSheetManifestParser` {#type-gframework-godot-vfx-sprites-spritesheetmanifestparser}

`public static class SpriteSheetManifestParser`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `SpriteSheetSpec Parse(string json)` | — |

### `SpriteSheetSpec` {#type-gframework-godot-vfx-sprites-spritesheetspec}

`public sealed class SpriteSheetSpec`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SpriteSheetSpec()` | — |
| Property | `float PivotX { get; set; }` | — |
| Property | `float PivotY { get; set; }` | — |
| Property | `int Columns { get; set; }` | — |
| Property | `int FrameHeight { get; set; }` | — |
| Property | `int FrameWidth { get; set; }` | — |
| Property | `int Rows { get; set; }` | — |
| Property | `int SchemaVersion { get; set; }` | — |
| Property | `IReadOnlyList<SpriteSheetAnimationSpec> Animations { get; set; }` | — |
| Property | `string TexturePath { get; set; }` | — |
| Method | `void Validate(string paramName)` | — |
| Field | `const int SupportedSchemaVersion` | — |

## `GFramework.Godot.Vfx.Text` {#ns-gframework-godot-vfx-text}

### `FloatingNumberAggregator` {#type-gframework-godot-vfx-text-floatingnumberaggregator}

`public sealed class FloatingNumberAggregator`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FloatingNumberAggregator(int maxEntries, double mergeWindowSeconds, float riseSpeedPxPerSecond)` | — |
| Constructor | `FloatingNumberAggregator(int maxEntries, double mergeWindowSeconds, float riseSpeedPxPerSecond, int maxPerTarget, int maxPerSpatialCluster, float spatialClusterRadiusPx, float radialSeparationPx)` | — |
| Property | `float RadialSeparationPx { get; set; }` | — |
| Property | `float SpatialClusterRadiusPx { get; set; }` | — |
| Property | `int Count { get; }` | — |
| Property | `int MaxPerSpatialCluster { get; set; }` | — |
| Property | `int MaxPerTarget { get; set; }` | — |
| Property | `IReadOnlyList<FloatingTextEntry> Entries { get; }` | — |
| Method | `FloatingTextEntry PushNumber(long targetId, string category, double amount, Vector2 worldPosition, Color color, float scale, double lifetimeSeconds, Func<double, string>? formatter)` | — |
| Method | `FloatingTextEntry PushNumber(long targetId, string category, double amount, Vector2 worldPosition, Color color, FloatingTextStyleOverride styleOverride, float scale, double lifetimeSeconds, Func<double, string>? formatter)` | — |
| Method | `FloatingTextEntry PushText(string text, Vector2 worldPosition, Color color, float scale, double lifetimeSeconds)` | — |
| Method | `FloatingTextEntry PushText(string text, Vector2 worldPosition, Color color, FloatingTextStyleOverride styleOverride, float scale, double lifetimeSeconds)` | — |
| Method | `int CopyActiveTo(Span<FloatingTextSnapshot> destination)` | — |
| Method | `void Clear()` | — |
| Method | `void ForEachActive<TState>(Action<FloatingTextSnapshot, TState> visitor, TState state)` | — |
| Method | `void Update(double deltaSeconds, bool reducedMotion)` | — |

### `FloatingTextEntry` {#type-gframework-godot-vfx-text-floatingtextentry}

`public sealed class FloatingTextEntry`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FloatingTextEntry(long Id, long TargetId, string Category, double Amount, string DisplayText, Vector2 WorldPosition, Color Color, float Scale, double AgeSeconds, double LifetimeSeconds)` | — |
| Property | `bool? DrawOutline { get; init; }` | — |
| Property | `bool? EnablePopOvershoot { get; init; }` | — |
| Property | `bool? UseStringOutline { get; init; }` | — |
| Property | `Color Color { get; init; }` | — |
| Property | `Color? OutlineColor { get; init; }` | — |
| Property | `double AgeSeconds { get; init; }` | — |
| Property | `double Amount { get; init; }` | — |
| Property | `double LifetimeSeconds { get; init; }` | — |
| Property | `float Alpha { get; }` | — |
| Property | `float NormalizedAge { get; }` | — |
| Property | `float Scale { get; init; }` | — |
| Property | `float? OutlineThicknessPx { get; init; }` | — |
| Property | `float? PopDurationNormalized { get; init; }` | — |
| Property | `float? PopOvershootPeakScale { get; init; }` | — |
| Property | `float? PopStartScale { get; init; }` | — |
| Property | `int? OutlineSizePx { get; init; }` | — |
| Property | `long Id { get; init; }` | — |
| Property | `long TargetId { get; init; }` | — |
| Property | `string Category { get; init; }` | — |
| Property | `string DisplayText { get; init; }` | — |
| Property | `Vector2 WorldPosition { get; init; }` | — |
| Method | `FloatingTextEntry WithStyleOverride(FloatingTextStyleOverride styleOverride)` | — |

### `FloatingTextSnapshot` {#type-gframework-godot-vfx-text-floatingtextsnapshot}

`public readonly struct FloatingTextSnapshot`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FloatingTextSnapshot(long Id, long TargetId, string Category, double Amount, string DisplayText, Vector2 WorldPosition, Color Color, float Scale, double AgeSeconds, double LifetimeSeconds, FloatingTextStyleOverride StyleOverride)` | — |
| Property | `Color Color { get; init; }` | — |
| Property | `double AgeSeconds { get; init; }` | — |
| Property | `double Amount { get; init; }` | — |
| Property | `double LifetimeSeconds { get; init; }` | — |
| Property | `float Alpha { get; }` | — |
| Property | `float NormalizedAge { get; }` | — |
| Property | `float Scale { get; init; }` | — |
| Property | `FloatingTextStyleOverride StyleOverride { get; init; }` | — |
| Property | `long Id { get; init; }` | — |
| Property | `long TargetId { get; init; }` | — |
| Property | `string Category { get; init; }` | — |
| Property | `string DisplayText { get; init; }` | — |
| Property | `Vector2 WorldPosition { get; init; }` | — |
| Method | `FloatingTextEntry ToEntry()` | — |

### `FloatingTextStyleOverride` {#type-gframework-godot-vfx-text-floatingtextstyleoverride}

`public readonly struct FloatingTextStyleOverride`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `bool? DrawOutline { get; init; }` | — |
| Property | `bool? EnablePopOvershoot { get; init; }` | — |
| Property | `bool? UseStringOutline { get; init; }` | — |
| Property | `Color? OutlineColor { get; init; }` | — |
| Property | `float? OutlineThicknessPx { get; init; }` | — |
| Property | `float? PopDurationNormalized { get; init; }` | — |
| Property | `float? PopOvershootPeakScale { get; init; }` | — |
| Property | `float? PopStartScale { get; init; }` | — |
| Property | `int? OutlineSizePx { get; init; }` | — |

### `GodotWorldTextControlLayer` {#type-gframework-godot-vfx-text-godotworldtextcontrollayer}

`public class GodotWorldTextControlLayer`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotWorldTextControlLayer()` | — |
| Constructor | `GodotWorldTextControlLayer(FloatingNumberAggregator aggregator)` | — |
| Property | `bool AutoUpdate { get; set; }` | — |
| Property | `bool DrawOutline { get; set; }` | — |
| Property | `bool DrawShadow { get; set; }` | — |
| Property | `bool EnablePopOvershoot { get; set; }` | — |
| Property | `bool ShowNumbers { get; set; }` | — |
| Property | `bool UseStringOutline { get; set; }` | — |
| Property | `Color OutlineColor { get; set; }` | — |
| Property | `float HudAvoidPaddingPx { get; set; }` | — |
| Property | `float OutlineThicknessPx { get; set; }` | — |
| Property | `float PopDurationNormalized { get; set; }` | — |
| Property | `float PopOvershootPeakScale { get; set; }` | — |
| Property | `float PopStartScale { get; set; }` | — |
| Property | `FloatingNumberAggregator Aggregator { get; }` | — |
| Property | `Font? Font { get; set; }` | — |
| Property | `Func<Transform2D>? WorldCanvasTransformProvider { get; set; }` | — |
| Property | `int BaseFontSize { get; set; }` | — |
| Property | `int OutlineSizePx { get; set; }` | — |
| Property | `IReadOnlyList<Rect2> HudAvoidRects { get; set; }` | — |
| Property | `Rect2? ViewportClampRect { get; set; }` | — |
| Method | `Transform2D ComputeViewportSpaceDrawTransform(Transform2D globalTransformWithCanvas)` | — |
| Method | `void _Draw()` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void _Ready()` | Inherited documentation. |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void Step(double deltaSeconds)` | — |
| Method | `void Step(double deltaSeconds, bool reducedMotion)` | — |
| Method | `void Update(float deltaSeconds)` | — |

### `GodotWorldTextControlLayer.GodotInternal` {#type-gframework-godot-vfx-text-godotworldtextcontrollayer-godotinternal}

`protected static class GodotWorldTextControlLayer.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotWorldTextControlLayer.MethodName` {#type-gframework-godot-vfx-text-godotworldtextcontrollayer-methodname}

`public class GodotWorldTextControlLayer.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Draw` | Cached name for the '_Draw' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName _Ready` | Cached name for the '_Ready' method. |
| Field | `static readonly StringName ComputeViewportSpaceDrawTransform` | Cached name for the 'ComputeViewportSpaceDrawTransform' method. |
| Field | `static readonly StringName Step` | Cached name for the 'Step' method. |
| Field | `static readonly StringName Update` | Cached name for the 'Update' method. |

### `GodotWorldTextControlLayer.PropertyName` {#type-gframework-godot-vfx-text-godotworldtextcontrollayer-propertyname}

`public class GodotWorldTextControlLayer.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName AutoUpdate` | Cached name for the 'AutoUpdate' property. |
| Field | `static readonly StringName BaseFontSize` | Cached name for the 'BaseFontSize' property. |
| Field | `static readonly StringName DrawOutline` | Cached name for the 'DrawOutline' property. |
| Field | `static readonly StringName DrawShadow` | Cached name for the 'DrawShadow' property. |
| Field | `static readonly StringName EnablePopOvershoot` | Cached name for the 'EnablePopOvershoot' property. |
| Field | `static readonly StringName Font` | Cached name for the 'Font' property. |
| Field | `static readonly StringName HudAvoidPaddingPx` | Cached name for the 'HudAvoidPaddingPx' property. |
| Field | `static readonly StringName OutlineColor` | Cached name for the 'OutlineColor' property. |
| Field | `static readonly StringName OutlineSizePx` | Cached name for the 'OutlineSizePx' property. |
| Field | `static readonly StringName OutlineThicknessPx` | Cached name for the 'OutlineThicknessPx' property. |
| Field | `static readonly StringName PopDurationNormalized` | Cached name for the 'PopDurationNormalized' property. |
| Field | `static readonly StringName PopOvershootPeakScale` | Cached name for the 'PopOvershootPeakScale' property. |
| Field | `static readonly StringName PopStartScale` | Cached name for the 'PopStartScale' property. |
| Field | `static readonly StringName ShowNumbers` | Cached name for the 'ShowNumbers' property. |
| Field | `static readonly StringName UseStringOutline` | Cached name for the 'UseStringOutline' property. |

### `GodotWorldTextControlLayer.SignalName` {#type-gframework-godot-vfx-text-godotworldtextcontrollayer-signalname}

`public class GodotWorldTextControlLayer.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |

### `GodotWorldTextOverlay` {#type-gframework-godot-vfx-text-godotworldtextoverlay}

`public class GodotWorldTextOverlay`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotWorldTextOverlay()` | — |
| Constructor | `GodotWorldTextOverlay(FloatingNumberAggregator aggregator)` | — |
| Property | `bool AutoUpdate { get; set; }` | — |
| Property | `bool DrawOutline { get; set; }` | — |
| Property | `bool DrawShadow { get; set; }` | — |
| Property | `bool EnablePopOvershoot { get; set; }` | — |
| Property | `bool ShowNumbers { get; set; }` | — |
| Property | `bool UseScreenSpaceProjection { get; set; }` | — |
| Property | `bool UseStringOutline { get; set; }` | — |
| Property | `Color OutlineColor { get; set; }` | — |
| Property | `float HudAvoidPaddingPx { get; set; }` | — |
| Property | `float OutlineThicknessPx { get; set; }` | — |
| Property | `float PopDurationNormalized { get; set; }` | — |
| Property | `float PopOvershootPeakScale { get; set; }` | — |
| Property | `float PopStartScale { get; set; }` | — |
| Property | `FloatingNumberAggregator Aggregator { get; }` | — |
| Property | `Font? Font { get; set; }` | — |
| Property | `int BaseFontSize { get; set; }` | — |
| Property | `int OutlineSizePx { get; set; }` | — |
| Property | `IReadOnlyList<Rect2> HudAvoidRects { get; set; }` | — |
| Property | `Rect2? ViewportClampRect { get; set; }` | — |
| Method | `float EvaluateOvershootPopScale(float normalizedAge, float startScale, float peakScale, float popDurationNormalized, bool reducedMotion)` | — |
| Method | `float ResolveEntryPopScale(FloatingTextEntry entry, bool defaultEnablePopOvershoot, float defaultStartScale, float defaultPeakScale, float defaultPopDurationNormalized, bool reducedMotion)` | — |
| Method | `int ResolveStringOutlineSize(bool useStringOutline, int outlineSizePx, float fallbackThicknessPx)` | — |
| Method | `Rect2 NudgeOutsideAvoidRects(Rect2 textRect, IReadOnlyList<Rect2>? avoidRects, Rect2? clampBounds, float paddingPx)` | — |
| Method | `ValueTuple<int, bool, float, Color> ResolveEntryOutlineStyle(FloatingTextEntry entry, bool defaultUseStringOutline, int defaultOutlineSizePx, bool defaultDrawOutline, float defaultOutlineThicknessPx, Color defaultOutlineColor)` | — |
| Method | `Vector2 NudgeBaselineOriginOutsideAvoidRects(Vector2 baselineOrigin, Vector2 measuredSize, IReadOnlyList<Rect2>? avoidRects, Rect2? clampBounds, float paddingPx)` | — |
| Method | `Vector2 ProjectWorldToCrispScreen(Vector2 worldPosition, Transform2D canvasTransform)` | — |
| Method | `void _Draw()` | Inherited documentation. |
| Method | `void _Process(double delta)` | Inherited documentation. |
| Method | `void GetFourWayOutlineOffsets(float thicknessPx, Span<Vector2> destination)` | — |
| Method | `void RestoreGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void SaveGodotObjectData(GodotSerializationInfo info)` | Inherited documentation. |
| Method | `void Step(double deltaSeconds)` | — |
| Method | `void Step(double deltaSeconds, bool reducedMotion)` | — |
| Method | `void Update(float deltaSeconds)` | — |

### `GodotWorldTextOverlay.GodotInternal` {#type-gframework-godot-vfx-text-godotworldtextoverlay-godotinternal}

`protected static class GodotWorldTextOverlay.GodotInternal`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void GetGodotClassTrampolines(TrampolineCollectors collectors, TrampolineCollectionOptions options)` | Collects the trampolines for all the members visible to Godot. This method is used by Godot to collect the trampolines to call this class's members from the native side. Do not call this method. |
| Method | `void GetGodotMethodTrampolines(MethodTrampolineCollector collector)` | — |
| Method | `void GetGodotPropertyTrampolines(PropertyTrampolineCollector collector)` | — |
| Method | `void GetGodotRaiseSignalTrampolines(RaiseSignalTrampolineCollector collector)` | — |

### `GodotWorldTextOverlay.MethodName` {#type-gframework-godot-vfx-text-godotworldtextoverlay-methodname}

`public class GodotWorldTextOverlay.MethodName`

Cached StringNames for the methods contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `MethodName()` | — |
| Field | `static readonly StringName _Draw` | Cached name for the '_Draw' method. |
| Field | `static readonly StringName _Process` | Cached name for the '_Process' method. |
| Field | `static readonly StringName ClampRectInsideBounds` | Cached name for the 'ClampRectInsideBounds' method. |
| Field | `static readonly StringName ComputeCenteredDrawOrigin` | Cached name for the 'ComputeCenteredDrawOrigin' method. |
| Field | `static readonly StringName EvaluateOvershootPopScale` | Cached name for the 'EvaluateOvershootPopScale' method. |
| Field | `static readonly StringName ProjectWorldToCrispScreen` | Cached name for the 'ProjectWorldToCrispScreen' method. |
| Field | `static readonly StringName ResolveStringOutlineSize` | Cached name for the 'ResolveStringOutlineSize' method. |
| Field | `static readonly StringName Step` | Cached name for the 'Step' method. |
| Field | `static readonly StringName Update` | Cached name for the 'Update' method. |

### `GodotWorldTextOverlay.PropertyName` {#type-gframework-godot-vfx-text-godotworldtextoverlay-propertyname}

`public class GodotWorldTextOverlay.PropertyName`

Cached StringNames for the properties and fields contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `PropertyName()` | — |
| Field | `static readonly StringName AutoUpdate` | Cached name for the 'AutoUpdate' property. |
| Field | `static readonly StringName BaseFontSize` | Cached name for the 'BaseFontSize' property. |
| Field | `static readonly StringName DrawOutline` | Cached name for the 'DrawOutline' property. |
| Field | `static readonly StringName DrawShadow` | Cached name for the 'DrawShadow' property. |
| Field | `static readonly StringName EnablePopOvershoot` | Cached name for the 'EnablePopOvershoot' property. |
| Field | `static readonly StringName Font` | Cached name for the 'Font' property. |
| Field | `static readonly StringName HudAvoidPaddingPx` | Cached name for the 'HudAvoidPaddingPx' property. |
| Field | `static readonly StringName OutlineColor` | Cached name for the 'OutlineColor' property. |
| Field | `static readonly StringName OutlineSizePx` | Cached name for the 'OutlineSizePx' property. |
| Field | `static readonly StringName OutlineThicknessPx` | Cached name for the 'OutlineThicknessPx' property. |
| Field | `static readonly StringName PopDurationNormalized` | Cached name for the 'PopDurationNormalized' property. |
| Field | `static readonly StringName PopOvershootPeakScale` | Cached name for the 'PopOvershootPeakScale' property. |
| Field | `static readonly StringName PopStartScale` | Cached name for the 'PopStartScale' property. |
| Field | `static readonly StringName ShowNumbers` | Cached name for the 'ShowNumbers' property. |
| Field | `static readonly StringName UseScreenSpaceProjection` | Cached name for the 'UseScreenSpaceProjection' property. |
| Field | `static readonly StringName UseStringOutline` | Cached name for the 'UseStringOutline' property. |

### `GodotWorldTextOverlay.SignalName` {#type-gframework-godot-vfx-text-godotworldtextoverlay-signalname}

`public class GodotWorldTextOverlay.SignalName`

Cached StringNames for the signals contained in this class, for fast lookup.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SignalName()` | — |
