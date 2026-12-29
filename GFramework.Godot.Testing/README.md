# GeWuYou.GFramework.Godot.Testing

[简体中文](#简体中文) · [English](#english)

## 简体中文

面向 Godot 4.8 .NET 项目的无头场景步进、确定性输入仿真与场景树检查辅助包（建议仅引入测试或验收工程，避免打包进游戏发行运行时）。

- **场景步进脚手架（`HeadlessSceneHarness`）**：统一编排逻辑帧/物理帧步进、`StepUntilAsync` 条件等待、测试节点挂载以及释放时的自动清理，并在异步等待期间保留调用方同步上下文（Godot 主线程安全）。
- **双模式驱动与输入接收端**：在纯 C# 单元测试中使用 `DeterministicSceneDriver` 与 `RecordingInputEventSink`；在真实 `godot --headless` 运行时中通过 `HeadlessSceneHarness.ForSceneTree(GetTree())` 切换至 `GodotSceneTreeDriver` 与 `GodotNativeInputEventSink`。
- **防卡键输入仿真器（`GodotInputSimulator`）**：支持键盘、鼠标、手柄与逻辑动作按下/释放/跨帧轻击，并在 `ResetAll()` 或 `Dispose()` 时自动归零所有按住状态。
- **独立命名空间**：本包专注无头场景测试脚手架（`GFramework.Godot.Testing`），与运行时验收/调试控制台包 `GeWuYou.GFramework.Godot.Acceptance`（`GFramework.Godot.Acceptance`）彻底解耦、零命名空间冲突。

[单元测试与无头测试教程](https://gewuyou.github.io/GFramework/zh-CN/tutorials/unit-testing.html) · [Godot 集成手册](https://gewuyou.github.io/GFramework/zh-CN/godot/) · [可运行 Godot 无头冒烟示例](https://github.com/GeWuYou/GFramework/tree/main/Samples/GodotIntegration)

## English

Headless scene-stepping, deterministic input simulation, and scene-tree inspection helpers for Godot 4.8 .NET projects built on GFramework (reference this package from test or acceptance projects rather than shipped game runtime bundles).

- **Scene-stepping harness (`HeadlessSceneHarness`)**: Coordinates process/physics frame stepping, `StepUntilAsync` predicates, node/scene mounting, and automatic cleanup on disposal while preserving the caller's `SynchronizationContext` for Godot main-thread safety.
- **Dual-mode drivers and input sinks**: Use `DeterministicSceneDriver` and `RecordingInputEventSink` in engine-free unit tests, or call `HeadlessSceneHarness.ForSceneTree(GetTree())` under `godot --headless` to drive live `SceneTree` frames via `GodotSceneTreeDriver` and `GodotNativeInputEventSink`.
- **Leak-free input simulator (`GodotInputSimulator`)**: Dispatches keyboard, mouse, joypad, and action press/release/tap sequences and automatically releases held inputs on `ResetAll()` or `Dispose()`.
- **Clean separation**: this package focuses on headless scene testing (`GFramework.Godot.Testing`) with zero namespace collision against `GeWuYou.GFramework.Godot.Acceptance` (`GFramework.Godot.Acceptance`).

[Unit & Headless Testing Tutorial](https://gewuyou.github.io/GFramework/tutorials/unit-testing.html) · [Godot Manual](https://gewuyou.github.io/GFramework/godot/) · [Runnable Godot Headless Smoke Sample](https://github.com/GeWuYou/GFramework/tree/main/Samples/GodotIntegration)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot.Testing
```

## 快速开始 · Quick Start

```csharp
using GFramework.Godot.Testing;
using Godot;

var driver = new DeterministicSceneDriver();
var inputSink = new RecordingInputEventSink();
using var harness = new HeadlessSceneHarness(driver, inputSink);

await harness.Input.TapActionAsync("ui_accept", holdFrames: 2);
var wait = await harness.StepUntilAsync(() => driver.ProcessFrameCount >= 5, maxFrames: 10);
```

In a live Godot headless host (`godot --headless`), call `HeadlessSceneHarness.ForSceneTree(GetTree())` (or pass `new GodotSceneTreeDriver(GetTree())` and `new GodotNativeInputEventSink()`) to drive real `SceneTree` frames and `Input.ParseInputEvent` dispatching.
