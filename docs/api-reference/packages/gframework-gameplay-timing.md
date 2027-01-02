---
title: "GFramework.Gameplay.Timing API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Gameplay.Timing."
packages:
  - "GeWuYou.GFramework.Gameplay.Timing"
doc_type: "reference"
generated: true
---

# GFramework.Gameplay.Timing {#overview}

Fixed timing and deterministic simulation steps.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Gameplay.Timing` |
| Assembly | `GFramework.Gameplay.Timing` |
| Target Frameworks | `net10.0` |
| Namespaces | 1 |
| Documented Types | 18 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-gameplay-timing) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Gameplay.Timing`](#ns-gframework-gameplay-timing) | 18 |

## `GFramework.Gameplay.Timing` {#ns-gframework-gameplay-timing}

### `ActionClock<TActorId>` {#type-gframework-gameplay-timing-actionclock-1}

`public sealed class ActionClock<TActorId>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ActionClock(double actionThreshold, IEqualityComparer<TActorId>? comparer)` | — |
| Property | `double ActionThreshold { get; }` | — |
| Property | `int ActorCount { get; }` | — |
| Method | `ActionClockActorState<TActorId>[] CaptureState()` | — |
| Method | `bool AddEnergy(TActorId actorId, double delta)` | — |
| Method | `bool AdvanceToNextActor(out TActorId readyActor, out double elapsedUnits)` | — |
| Method | `bool SetSpeed(TActorId actorId, double speed)` | — |
| Method | `bool Unregister(TActorId actorId)` | — |
| Method | `double GetEnergy(TActorId actorId)` | — |
| Method | `int PeekTurnOrder(Span<TActorId> destination)` | — |
| Method | `void Register(TActorId actorId, double speed, double initialEnergy)` | — |
| Method | `void RestoreState(ReadOnlySpan<ActionClockActorState<TActorId>> states)` | — |

### `ActionClockActorState<TActorId>` {#type-gframework-gameplay-timing-actionclockactorstate-1}

`public readonly struct ActionClockActorState<TActorId>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `ActionClockActorState(TActorId ActorId, double Speed, double Energy, long Order)` | — |
| Property | `double Energy { get; init; }` | — |
| Property | `double Speed { get; init; }` | — |
| Property | `long Order { get; init; }` | — |
| Property | `TActorId ActorId { get; init; }` | — |

### `CooldownSet<TKey>` {#type-gframework-gameplay-timing-cooldownset-1}

`public sealed class CooldownSet<TKey>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CooldownSet(IEqualityComparer<TKey>? comparer)` | — |
| Property | `int ActiveCount { get; }` | — |
| Method | `bool Clear(TKey key)` | — |
| Method | `bool IsReady(TKey key)` | — |
| Method | `bool Reduce(TKey key, double deltaSeconds)` | — |
| Method | `CooldownSnapshot<TKey>[] CaptureState()` | — |
| Method | `double GetNormalizedProgress(TKey key)` | — |
| Method | `double GetRemaining(TKey key)` | — |
| Method | `int Tick(double deltaSeconds, ICollection<TKey>? expiredKeys)` | — |
| Method | `void ClearAll()` | — |
| Method | `void RestoreState(ReadOnlySpan<CooldownSnapshot<TKey>> snapshots)` | — |
| Method | `void Start(TKey key, double durationSeconds)` | — |
| Method | `void StartOrExtend(TKey key, double durationSeconds)` | — |

### `CooldownSnapshot<TKey>` {#type-gframework-gameplay-timing-cooldownsnapshot-1}

`public readonly struct CooldownSnapshot<TKey>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CooldownSnapshot(TKey Key, double RemainingSeconds, double TotalSeconds)` | — |
| Property | `double RemainingSeconds { get; init; }` | — |
| Property | `double TotalSeconds { get; init; }` | — |
| Property | `TKey Key { get; init; }` | — |

### `CoyoteTime` {#type-gframework-gameplay-timing-coyotetime}

`public sealed class CoyoteTime`

Tracks a grace ("coyote time") window immediately after leaving a grounded or valid state, allowing an action such as a jump to trigger cleanly just after stepping off a ledge while preventing double triggers.

> Calling `CoyoteTime.LeaveGround()` while already ungrounded does not reset `CoyoteTime.RemainingTime`. Calling `CoyoteTime.TryConsume()` closes the trigger/grace window until `CoyoteTime.MarkGrounded()` is called again (even if `CoyoteTime.LeaveGround()` occurs on a subsequent tick after consuming while grounded).

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `CoyoteTime(double duration, bool initiallyGrounded)` | Initializes a new `CoyoteTime` tracker with the specified grace window duration. |
| Property | `bool CanTrigger { get; }` | Gets a value indicating whether the action can currently trigger (either grounded and unconsumed, or within an active unconsumed grace window). |
| Property | `bool IsGrounded { get; }` | Gets a value indicating whether the actor is currently grounded. |
| Property | `double Duration { get; }` | Gets the configured grace window duration in seconds. |
| Property | `double RemainingTime { get; }` | Gets the remaining grace time in seconds (`CoyoteTime.Duration` while grounded and unconsumed, decaying to `0` after leaving ground or immediately upon consumption). |
| Method | `bool TryConsume()` | Attempts to consume the grounded or coyote grace window. On success, closes the window until `CoyoteTime.MarkGrounded()` is called again. Returns: `true` if `CoyoteTime.CanTrigger` was `true` and has been consumed; otherwise `false`. |
| Method | `void Advance(double deltaSeconds)` | Advances the grace window timer by `deltaSeconds` when ungrounded. |
| Method | `void LeaveGround()` | Marks the actor as having left the ground. Transitioning from grounded to ungrounded starts the grace window unless the grounded cycle was already consumed; calling this while already ungrounded has no effect. |
| Method | `void MarkGrounded()` | Marks the actor as grounded, re-arming the trigger state and refilling `CoyoteTime.RemainingTime`. |
| Method | `void Reset()` | Resets all state to ungrounded with zero remaining grace time. |

### `FixedTimestepClock` {#type-gframework-gameplay-timing-fixedtimestepclock}

`public sealed class FixedTimestepClock`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FixedTimestepClock(double stepSeconds, int maxStepsPerAdvance)` | — |
| Constructor | `FixedTimestepClock(FixedTimestepOptions options)` | — |
| Property | `bool IsPaused { get; set; }` | — |
| Property | `double Accumulator { get; }` | — |
| Property | `double ElapsedSimulationSeconds { get; }` | — |
| Property | `double InterpolationAlpha { get; }` | — |
| Property | `double StepSeconds { get; }` | — |
| Property | `double TimeScale { get; set; }` | — |
| Property | `int MaxStepsPerAdvance { get; }` | — |
| Property | `long TotalSteps { get; }` | — |
| Method | `double StepOnce()` | — |
| Method | `FixedTimestepState CaptureState()` | — |
| Method | `int Advance(double deltaSeconds)` | — |
| Method | `int Advance(double deltaSeconds, Action<double> onStep)` | — |
| Method | `int Advance(double deltaSeconds, Action<double> onStep, int maxStepsOverride)` | — |
| Method | `int Advance(double deltaSeconds, int maxStepsOverride)` | — |
| Method | `int AdvanceWhile(double deltaSeconds, Func<double, bool> onStep)` | — |
| Method | `int AdvanceWhile(double deltaSeconds, Func<double, bool> onStep, int maxStepsOverride)` | — |
| Method | `void Reset(long totalSteps, double accumulator)` | — |
| Method | `void RestoreState(FixedTimestepState state)` | — |
| Method | `void StepOnce(Action<double> onStep)` | — |

### `FixedTimestepOptions` {#type-gframework-gameplay-timing-fixedtimestepoptions}

`public sealed class FixedTimestepOptions`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FixedTimestepOptions()` | — |
| Property | `bool DrainOnZeroDelta { get; init; }` | — |
| Property | `double MaxDeltaSeconds { get; init; }` | — |
| Property | `double StepSeconds { get; init; }` | — |
| Property | `double ToleranceSeconds { get; init; }` | — |
| Property | `FixedTimestepOverflow Overflow { get; init; }` | — |
| Property | `int MaxStepsPerAdvance { get; init; }` | — |

### `FixedTimestepOverflow` {#type-gframework-gameplay-timing-fixedtimestepoverflow}

`public enum FixedTimestepOverflow`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `ClampBeforeAdvance` | — |
| Field | `DropOverflow` | — |
| Field | `KeepOneStep` | — |

### `FixedTimestepState` {#type-gframework-gameplay-timing-fixedtimestepstate}

`public readonly struct FixedTimestepState`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `FixedTimestepState(long TotalSteps, double Accumulator, double TimeScale, bool IsPaused, double StepSeconds)` | — |
| Property | `bool IsPaused { get; init; }` | — |
| Property | `double Accumulator { get; init; }` | — |
| Property | `double StepSeconds { get; init; }` | — |
| Property | `double TimeScale { get; init; }` | — |
| Property | `long TotalSteps { get; init; }` | — |

### `InputBuffer` {#type-gframework-gameplay-timing-inputbuffer}

`public sealed class InputBuffer`

String-keyed convenience wrapper over `InputBuffer<T>` defaulting to `StringComparer.Ordinal`.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputBuffer(double defaultDurationSeconds, IEqualityComparer<string>? comparer)` | Initializes an empty `InputBuffer` with a positive default expiration window. |
| Constructor | `InputBuffer(IEqualityComparer<string>? comparer)` | Initializes an empty `InputBuffer` without a default expiration window. |
| Property | `double DefaultDurationSeconds { get; }` | Gets the configured default buffer duration in seconds, or `0` if none was specified. |
| Property | `int BufferedCount { get; }` | Gets the number of actions currently buffered and unexpired. |
| Method | `bool Clear(string action)` | Inherited documentation. |
| Method | `bool HasBuffered(string action)` | Inherited documentation. |
| Method | `bool TryConsume(string action)` | Inherited documentation. |
| Method | `double GetRemaining(string action)` | Inherited documentation. |
| Method | `int Advance(double deltaSeconds)` | Inherited documentation. |
| Method | `void Buffer(string action)` | Inherited documentation. |
| Method | `void Buffer(string action, double durationSeconds)` | Inherited documentation. |
| Method | `void Clear()` | Inherited documentation. |

### `InputBuffer<TAction>` {#type-gframework-gameplay-timing-inputbuffer-1}

`public sealed class InputBuffer<TAction>`

Deterministic, zero-steady-state-allocation action input buffer that retains recent action presses for a configurable expiration window until consumed or expired.

> This type has no internal locks; drive it from the owning simulation thread. Steady-state `InputBuffer<T>.Advance(double)` and `InputBuffer<T>.TryConsume(T)` reuse internal storage without managed heap allocations.

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `InputBuffer(double defaultDurationSeconds, IEqualityComparer<TAction>? comparer)` | Initializes an empty `InputBuffer<T>` with a positive default expiration window. |
| Constructor | `InputBuffer(IEqualityComparer<TAction>? comparer)` | Initializes an empty `InputBuffer<T>` without a default buffer window. |
| Property | `double DefaultDurationSeconds { get; }` | Gets the configured default buffer duration in seconds, or `0` if none was specified. |
| Property | `int BufferedCount { get; }` | Gets the number of actions currently buffered and unexpired. |
| Method | `bool Clear(TAction action)` | Clears the buffered state for `action` without consuming it. Returns: `true` if the action was buffered and removed; otherwise `false`. |
| Method | `bool HasBuffered(TAction action)` | Determines whether `action` currently has an unexpired buffered press. Returns: `true` if buffered; otherwise `false`. |
| Method | `bool TryConsume(TAction action)` | Attempts to consume a currently buffered press of `action`. Returns: `true` if `action` was buffered and has now been consumed; otherwise `false`. |
| Method | `double GetRemaining(TAction action)` | Gets the remaining expiration time in seconds for `action`, or `0` if not buffered. Returns: Remaining buffer time in seconds. |
| Method | `int Advance(double deltaSeconds)` | Advances all buffered timers by `deltaSeconds` and removes expired entries. Returns: The number of buffered actions that expired during this step. |
| Method | `void Buffer(TAction action)` | Buffers `action` using `InputBuffer<T>.DefaultDurationSeconds`. |
| Method | `void Buffer(TAction action, double durationSeconds)` | Buffers `action` for `durationSeconds` seconds. If the action is already buffered with a longer remaining window, the longer remaining window is preserved. |
| Method | `void Clear()` | Clears all currently buffered actions. |

### `TimedEffectSlot<TKey, TMetadata>` {#type-gframework-gameplay-timing-timedeffectslot-2}

`public struct TimedEffectSlot<TKey, TMetadata>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TimedEffectSlot(TKey key, int stacks, int maxStacks, double remainingSeconds, double intervalSeconds, double intervalAccumulatorSeconds, TMetadata metadata, bool decayStacksOnTick, int minStacksAfterDecay, long instanceId)` | — |
| Property | `bool DecayStacksOnTick { get; set; }` | — |
| Property | `double IntervalAccumulatorSeconds { get; set; }` | — |
| Property | `double IntervalSeconds { get; set; }` | — |
| Property | `double RemainingSeconds { get; set; }` | — |
| Property | `int MaxStacks { get; set; }` | — |
| Property | `int MinStacksAfterDecay { get; set; }` | — |
| Property | `int Stacks { get; set; }` | — |
| Property | `long InstanceId { get; set; }` | — |
| Property | `TKey Key { get; set; }` | — |
| Property | `TMetadata Metadata { get; set; }` | — |
| Method | `TimedEffectSnapshot<TKey, TMetadata> ToSnapshot()` | — |

### `TimedEffectSnapshot<TKey, TMetadata>` {#type-gframework-gameplay-timing-timedeffectsnapshot-2}

`public readonly struct TimedEffectSnapshot<TKey, TMetadata>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TimedEffectSnapshot(TKey Key, int Stacks, int MaxStacks, double RemainingSeconds, double IntervalSeconds, double IntervalAccumulatorSeconds, TMetadata Metadata)` | — |
| Property | `bool DecayStacksOnTick { get; init; }` | — |
| Property | `double IntervalAccumulatorSeconds { get; init; }` | — |
| Property | `double IntervalSeconds { get; init; }` | — |
| Property | `double RemainingSeconds { get; init; }` | — |
| Property | `int MaxStacks { get; init; }` | — |
| Property | `int MinStacksAfterDecay { get; init; }` | — |
| Property | `int Stacks { get; init; }` | — |
| Property | `TKey Key { get; init; }` | — |
| Property | `TMetadata Metadata { get; init; }` | — |

### `TimedEffectSnapshot<TKey>` {#type-gframework-gameplay-timing-timedeffectsnapshot-1}

`public readonly struct TimedEffectSnapshot<TKey>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TimedEffectSnapshot(TKey Key, int Stacks, int MaxStacks, double RemainingSeconds, double IntervalSeconds, double IntervalAccumulatorSeconds)` | — |
| Property | `bool DecayStacksOnTick { get; init; }` | — |
| Property | `double IntervalAccumulatorSeconds { get; init; }` | — |
| Property | `double IntervalSeconds { get; init; }` | — |
| Property | `double RemainingSeconds { get; init; }` | — |
| Property | `int MaxStacks { get; init; }` | — |
| Property | `int MinStacksAfterDecay { get; init; }` | — |
| Property | `int Stacks { get; init; }` | — |
| Property | `TKey Key { get; init; }` | — |

### `TimedEffectStackPolicy` {#type-gframework-gameplay-timing-timedeffectstackpolicy}

`public enum TimedEffectStackPolicy`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `AddStackAndRefresh` | — |
| Field | `DecayStacksOnTick` | — |
| Field | `ExtendDuration` | — |
| Field | `RefreshDuration` | — |
| Field | `Replace` | — |

### `TimedEffectStepper` {#type-gframework-gameplay-timing-timedeffectstepper}

`public static class TimedEffectStepper`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `bool Remove<TKey, TMetadata>(List<TimedEffectSlot<TKey, TMetadata>> slots, TKey key, IEqualityComparer<TKey>? comparer)` | — |
| Method | `int FindIndex<TKey, TMetadata>(List<TimedEffectSlot<TKey, TMetadata>> slots, TKey key, IEqualityComparer<TKey>? comparer)` | — |
| Method | `int Tick<TKey, TMetadata, TState>(List<TimedEffectSlot<TKey, TMetadata>> slots, double deltaSeconds, TState state, Action<TKey, int, TMetadata, TState>? onPeriodicTick, Action<TKey, TMetadata, TState>? onExpired, IEqualityComparer<TKey>? comparer)` | — |
| Method | `int Tick<TKey, TMetadata>(List<TimedEffectSlot<TKey, TMetadata>> slots, double deltaSeconds, Action<TKey, int, TMetadata>? onPeriodicTick, Action<TKey, TMetadata>? onExpired, IEqualityComparer<TKey>? comparer)` | — |
| Method | `void Apply<TKey, TMetadata>(List<TimedEffectSlot<TKey, TMetadata>> slots, TKey key, double durationSeconds, TMetadata metadata, ref long nextInstanceId, TimedEffectStackPolicy policy, int stacks, int maxStacks, double intervalSeconds, int minStacksAfterDecay, bool updateMetadataOnRefresh, IEqualityComparer<TKey>? comparer)` | — |
| Field | `const double MinimumIntervalSeconds` | — |

### `TimedEffectTracker<TKey, TMetadata>` {#type-gframework-gameplay-timing-timedeffecttracker-2}

`public sealed class TimedEffectTracker<TKey, TMetadata>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TimedEffectTracker(IEqualityComparer<TKey>? comparer)` | — |
| Property | `int ActiveCount { get; }` | — |
| Method | `bool HasEffect(TKey key)` | — |
| Method | `bool Remove(TKey key)` | — |
| Method | `bool TryAdjustStacks(TKey key, int delta)` | — |
| Method | `bool TryAdjustStacks(TKey key, int delta, out int resultingStacks)` | — |
| Method | `bool TryGetMetadata(TKey key, out TMetadata metadata)` | — |
| Method | `bool TrySetMetadata(TKey key, TMetadata metadata)` | — |
| Method | `double GetRemaining(TKey key)` | — |
| Method | `int CopyActiveTo(Span<TimedEffectSnapshot<TKey, TMetadata>> destination)` | — |
| Method | `int GetMinStacksAfterDecay(TKey key)` | — |
| Method | `int GetStacks(TKey key)` | — |
| Method | `int Tick(double deltaSeconds, Action<TKey, int, TMetadata>? onPeriodicTick, Action<TKey, TMetadata>? onExpired)` | — |
| Method | `TimedEffectSnapshot<TKey, TMetadata>[] CaptureState()` | — |
| Method | `TMetadata? GetMetadataOrDefault(TKey key)` | — |
| Method | `void Apply(TKey key, double durationSeconds, TMetadata metadata, TimedEffectStackPolicy policy, int stacks, int maxStacks, double intervalSeconds, int minStacksAfterDecay, bool updateMetadataOnRefresh)` | — |
| Method | `void Clear()` | — |
| Method | `void ForEachActive<TState>(Action<TimedEffectSnapshot<TKey, TMetadata>, TState> visitor, TState state)` | — |
| Method | `void RestoreState(ReadOnlySpan<TimedEffectSnapshot<TKey, TMetadata>> snapshots)` | — |
| Field | `const double MinimumIntervalSeconds` | — |

### `TimedEffectTracker<TKey>` {#type-gframework-gameplay-timing-timedeffecttracker-1}

`public sealed class TimedEffectTracker<TKey>`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `TimedEffectTracker(IEqualityComparer<TKey>? comparer)` | — |
| Property | `int ActiveCount { get; }` | — |
| Method | `bool HasEffect(TKey key)` | — |
| Method | `bool Remove(TKey key)` | — |
| Method | `bool TryAdjustStacks(TKey key, int delta)` | — |
| Method | `bool TryAdjustStacks(TKey key, int delta, out int resultingStacks)` | — |
| Method | `double GetRemaining(TKey key)` | — |
| Method | `int CopyActiveTo(Span<TimedEffectSnapshot<TKey>> destination)` | — |
| Method | `int GetMinStacksAfterDecay(TKey key)` | — |
| Method | `int GetStacks(TKey key)` | — |
| Method | `int Tick(double deltaSeconds, Action<TKey, int>? onPeriodicTick, Action<TKey>? onExpired)` | — |
| Method | `TimedEffectSnapshot<TKey>[] CaptureState()` | — |
| Method | `void Apply(TKey key, double durationSeconds, TimedEffectStackPolicy policy, int stacks, int maxStacks, double intervalSeconds)` | — |
| Method | `void Apply(TKey key, double durationSeconds, TimedEffectStackPolicy policy, int stacks, int maxStacks, double intervalSeconds, int minStacksAfterDecay)` | — |
| Method | `void Clear()` | — |
| Method | `void ForEachActive<TState>(Action<TimedEffectSnapshot<TKey>, TState> visitor, TState state)` | — |
| Method | `void RestoreState(ReadOnlySpan<TimedEffectSnapshot<TKey>> snapshots)` | — |
| Field | `const double MinimumIntervalSeconds` | — |
