# GeWuYou.GFramework.Godot.Testing

Headless scene-stepping, deterministic input simulation, and scene-tree inspection helpers for Godot 4.8 .NET projects built on GFramework.

## Installation

Add the package to your Godot test or acceptance project (keep it out of shipped game runtime bundles):

```bash
dotnet add package GeWuYou.GFramework.Godot.Testing
```

## Quick Start

```csharp
using GFramework.Godot.Testing;
using Godot;

using var driver = new DeterministicSceneDriver();
using var inputSink = new RecordingInputEventSink();
using var harness = new HeadlessSceneHarness(driver, inputSink);

await harness.Input.TapActionAsync("ui_accept", holdFrames: 2);
var wait = await harness.StepUntilAsync(() => driver.ProcessFrameCount >= 5, maxFrames: 10);
```

In a live Godot headless host (`godot --headless`), pass `new GodotSceneTreeDriver(GetTree())` and `new GodotNativeInputEventSink()` to drive real `SceneTree` frames and `Input.ParseInputEvent` dispatching while keeping all existing `GFramework.Godot` acceptance APIs binary- and source-compatible.
