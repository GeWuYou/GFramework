---
title: "GFramework.Godot.Testing API Reference"
description: "Auto-generated XML API reference for GeWuYou.GFramework.Godot.Testing."
packages:
  - "GeWuYou.GFramework.Godot.Testing"
doc_type: "reference"
generated: true
---

# GFramework.Godot.Testing {#overview}

Headless scene-stepping, input simulation, and deterministic acceptance test harness for Godot 4.8 .NET projects using GFramework.

| Property | Value |
| --- | --- |
| NuGet Package | `GeWuYou.GFramework.Godot.Testing` |
| Assembly | `GFramework.Godot.Testing` |
| Target Frameworks | `net10.0` |
| Namespaces | 1 |
| Documented Types | 11 |

::: info Source XML documentation language
Some source XML comments in this assembly are authored in Simplified Chinese. Exact public C# signatures are shown below; see the [Simplified Chinese API reference](/zh-CN/api-reference/packages/gframework-godot-testing) or IDE IntelliSense for those XML notes.
:::

## Namespaces {#namespaces}

| Namespace | Types |
| --- | --- |
| [`GFramework.Godot.Testing`](#ns-gframework-godot-testing) | 11 |

## `GFramework.Godot.Testing` {#ns-gframework-godot-testing}

### `DeterministicSceneDriver` {#type-gframework-godot-testing-deterministicscenedriver}

`public sealed class DeterministicSceneDriver`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `DeterministicSceneDriver(double processDeltaSeconds, double physicsDeltaSeconds, ManualTimeSource? timeSource, Action<long, double>? onProcessFrame, Action<long, double>? onPhysicsFrame)` | — |
| Property | `double ElapsedSeconds { get; }` | Inherited documentation. |
| Property | `long PhysicsFrameCount { get; }` | Inherited documentation. |
| Property | `long ProcessFrameCount { get; }` | Inherited documentation. |
| Property | `ManualTimeSource TimeSource { get; }` | — |
| Method | `bool TryMountNode(Node node)` | Inherited documentation. |
| Method | `Node? FindNode(string nodePath)` | Inherited documentation. |
| Method | `Task StepPhysicsFrameAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task StepProcessFrameAsync(CancellationToken cancellationToken)` | Inherited documentation. |

### `GodotInputSimulator` {#type-gframework-godot-testing-godotinputsimulator}

`public sealed class GodotInputSimulator`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotInputSimulator(IHeadlessSceneDriver driver, IInputEventSink sink)` | — |
| Property | `IReadOnlyCollection<Key> HeldKeys { get; }` | — |
| Property | `IReadOnlyCollection<string> HeldActions { get; }` | — |
| Method | `Task ClickMouseAsync(Vector2 position, MouseButton button, int holdFrames, KeyModifierMask modifiers, CancellationToken cancellationToken)` | — |
| Method | `Task TapActionAsync(string actionName, int holdFrames, float strength, CancellationToken cancellationToken)` | — |
| Method | `Task TapKeyAsync(Key key, int holdFrames, KeyModifierMask modifiers, CancellationToken cancellationToken)` | — |
| Method | `void MoveMouse(Vector2 position, Vector2 relative)` | — |
| Method | `void PressAction(string actionName, float strength)` | — |
| Method | `void PressJoypadButton(JoyButton button, int deviceId)` | — |
| Method | `void PressKey(Key key, KeyModifierMask modifiers)` | — |
| Method | `void ReleaseAction(string actionName)` | — |
| Method | `void ReleaseJoypadButton(JoyButton button, int deviceId)` | — |
| Method | `void ReleaseKey(Key key, KeyModifierMask modifiers)` | — |
| Method | `void ResetAll()` | — |

### `GodotNativeInputEventSink` {#type-gframework-godot-testing-godotnativeinputeventsink}

`public sealed class GodotNativeInputEventSink`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotNativeInputEventSink()` | — |
| Method | `void Dispatch(SimulatedInputRecord record)` | Inherited documentation. |

### `GodotSceneTreeDriver` {#type-gframework-godot-testing-godotscenetreedriver}

`public sealed class GodotSceneTreeDriver`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `GodotSceneTreeDriver(SceneTree sceneTree, Node? mountRoot)` | — |
| Property | `double ElapsedSeconds { get; }` | Inherited documentation. |
| Property | `long PhysicsFrameCount { get; }` | Inherited documentation. |
| Property | `long ProcessFrameCount { get; }` | Inherited documentation. |
| Method | `bool TryMountNode(Node node)` | Inherited documentation. |
| Method | `Node? FindNode(string nodePath)` | Inherited documentation. |
| Method | `Task StepPhysicsFrameAsync(CancellationToken cancellationToken)` | Inherited documentation. |
| Method | `Task StepProcessFrameAsync(CancellationToken cancellationToken)` | Inherited documentation. |

### `HeadlessSceneHarness` {#type-gframework-godot-testing-headlesssceneharness}

`public sealed class HeadlessSceneHarness`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `HeadlessSceneHarness(IHeadlessSceneDriver driver, IInputEventSink inputSink)` | — |
| Property | `GodotInputSimulator Input { get; }` | — |
| Property | `IHeadlessSceneDriver Driver { get; }` | — |
| Method | `HeadlessSceneHarness ForSceneTree(SceneTree sceneTree, Node? mountRoot)` | — |
| Method | `Task StepFramesAsync(int frameCount, CancellationToken cancellationToken)` | — |
| Method | `Task StepPhysicsFramesAsync(int frameCount, CancellationToken cancellationToken)` | — |
| Method | `Task<SceneWaitResult> StepUntilAsync(Func<bool> predicate, int maxFrames, CancellationToken cancellationToken)` | — |
| Method | `TNode MountNode<TNode>(TNode node)` | — |
| Method | `TNode MountPackedScene<TNode>(PackedScene scene)` | — |
| Method | `TNode? FindNode<TNode>(string nodePath)` | — |
| Method | `void Dispose()` | Inherited documentation. |

### `IHeadlessSceneDriver` {#type-gframework-godot-testing-iheadlessscenedriver}

`public interface IHeadlessSceneDriver`

| Kind | Member | Summary |
| --- | --- | --- |
| Property | `double ElapsedSeconds { get; }` | — |
| Property | `long PhysicsFrameCount { get; }` | — |
| Property | `long ProcessFrameCount { get; }` | — |
| Method | `bool TryMountNode(Node node)` | — |
| Method | `Node? FindNode(string nodePath)` | — |
| Method | `Task StepPhysicsFrameAsync(CancellationToken cancellationToken)` | — |
| Method | `Task StepProcessFrameAsync(CancellationToken cancellationToken)` | — |

### `IInputEventSink` {#type-gframework-godot-testing-iinputeventsink}

`public interface IInputEventSink`

| Kind | Member | Summary |
| --- | --- | --- |
| Method | `void Dispatch(SimulatedInputRecord record)` | — |

### `RecordingInputEventSink` {#type-gframework-godot-testing-recordinginputeventsink}

`public sealed class RecordingInputEventSink`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `RecordingInputEventSink()` | — |
| Property | `IReadOnlyList<SimulatedInputRecord> Records { get; }` | — |
| Method | `void Clear()` | — |
| Method | `void Dispatch(SimulatedInputRecord record)` | Inherited documentation. |

### `SceneWaitResult` {#type-gframework-godot-testing-scenewaitresult}

`public sealed class SceneWaitResult`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SceneWaitResult(bool ConditionMet, int FramesStepped, double SimulatedElapsedSeconds)` | — |
| Property | `bool ConditionMet { get; init; }` | — |
| Property | `double SimulatedElapsedSeconds { get; init; }` | — |
| Property | `int FramesStepped { get; init; }` | — |

### `SimulatedInputKind` {#type-gframework-godot-testing-simulatedinputkind}

`public enum SimulatedInputKind`

| Kind | Member | Summary |
| --- | --- | --- |
| Field | `ActionPress` | — |
| Field | `ActionRelease` | — |
| Field | `JoypadButtonPress` | — |
| Field | `JoypadButtonRelease` | — |
| Field | `KeyPress` | — |
| Field | `KeyRelease` | — |
| Field | `MouseButtonPress` | — |
| Field | `MouseButtonRelease` | — |
| Field | `MouseMotion` | — |

### `SimulatedInputRecord` {#type-gframework-godot-testing-simulatedinputrecord}

`public sealed class SimulatedInputRecord`

| Kind | Member | Summary |
| --- | --- | --- |
| Constructor | `SimulatedInputRecord(SimulatedInputKind Kind, Key Key, KeyModifierMask Modifiers, MouseButton MouseButton, Vector2 Position, Vector2 Relative, string ActionName, float Strength, JoyButton JoyButton, int DeviceId)` | — |
| Property | `float Strength { get; init; }` | — |
| Property | `int DeviceId { get; init; }` | — |
| Property | `JoyButton JoyButton { get; init; }` | — |
| Property | `Key Key { get; init; }` | — |
| Property | `KeyModifierMask Modifiers { get; init; }` | — |
| Property | `MouseButton MouseButton { get; init; }` | — |
| Property | `SimulatedInputKind Kind { get; init; }` | — |
| Property | `string ActionName { get; init; }` | — |
| Property | `Vector2 Position { get; init; }` | — |
| Property | `Vector2 Relative { get; init; }` | — |
