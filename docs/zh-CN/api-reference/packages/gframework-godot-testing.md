---
title: "GFramework.Godot.Testing API 参考"
description: "GeWuYou.GFramework.Godot.Testing 的自动生成 XML API 参考文档。"
packages:
  - "GeWuYou.GFramework.Godot.Testing"
doc_type: "reference"
generated: true
---

# GFramework.Godot.Testing API 参考 {#overview}

| 属性 | 值 |
| --- | --- |
| NuGet 包 | `GeWuYou.GFramework.Godot.Testing` |
| 程序集 | `GFramework.Godot.Testing` |
| 目标框架 | `net10.0` |
| 命名空间数 | 1 |
| 已记录类型数 | 11 |

## 命名空间索引 {#namespaces}

| 命名空间 | 类型数 |
| --- | --- |
| [`GFramework.Godot.Testing`](#ns-gframework-godot-testing) | 11 |

## `GFramework.Godot.Testing` {#ns-gframework-godot-testing}

### `DeterministicSceneDriver` {#type-gframework-godot-testing-deterministicscenedriver}

`public sealed class DeterministicSceneDriver`

无原生 Godot 进程即可运行的纯内存确定性场景步进驱动器： 每步推进固定逻辑/物理步长并同步推进内置 `ManualTimeSource`，适合在常规 NUnit 套件中测试帧驱动逻辑。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `DeterministicSceneDriver(double processDeltaSeconds, double physicsDeltaSeconds, ManualTimeSource? timeSource, Action<long, double>? onProcessFrame, Action<long, double>? onPhysicsFrame)` | 初始化确定性内存场景步进驱动器。 |
| 属性 | `double ElapsedSeconds { get; }` | 继承自基类或接口文档。 |
| 属性 | `long PhysicsFrameCount { get; }` | 继承自基类或接口文档。 |
| 属性 | `long ProcessFrameCount { get; }` | 继承自基类或接口文档。 |
| 属性 | `ManualTimeSource TimeSource { get; }` | 获取与此驱动器联动的手动时间源。 |
| 方法 | `bool TryMountNode(Node node)` | 继承自基类或接口文档。 |
| 方法 | `Node? FindNode(string nodePath)` | 继承自基类或接口文档。 |
| 方法 | `Task StepPhysicsFrameAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task StepProcessFrameAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `GodotInputSimulator` {#type-gframework-godot-testing-godotinputsimulator}

`public sealed class GodotInputSimulator`

确定性 Godot 输入模拟器：支持键盘、鼠标、手柄与逻辑动作的按下、释放与跨帧轻击， 并追踪所有处于按住状态的输入以便在 `GodotInputSimulator.ResetAll()` 或释放时自动归零，杜绝用例间卡键污染。

> 使用场景步进驱动器与输入接收端初始化输入模拟器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotInputSimulator(IHeadlessSceneDriver driver, IInputEventSink sink)` | 确定性 Godot 输入模拟器：支持键盘、鼠标、手柄与逻辑动作的按下、释放与跨帧轻击， 并追踪所有处于按住状态的输入以便在 `GodotInputSimulator.ResetAll()` 或释放时自动归零，杜绝用例间卡键污染。 |
| 属性 | `IReadOnlyCollection<Key> HeldKeys { get; }` | 获取当前被按住且尚未释放的逻辑键集合。 |
| 属性 | `IReadOnlyCollection<string> HeldActions { get; }` | 获取当前被按住且尚未释放的逻辑动作集合。 |
| 方法 | `Task ClickMouseAsync(Vector2 position, MouseButton button, int holdFrames, KeyModifierMask modifiers, CancellationToken cancellationToken)` | 在指定视口坐标按下并释放鼠标按键。 返回：表示点击完成的异步任务。 |
| 方法 | `Task TapActionAsync(string actionName, int holdFrames, float strength, CancellationToken cancellationToken)` | 按下逻辑输入动作、推进 `holdFrames` 帧后自动释放。 返回：表示动作轻击完成的异步任务。 |
| 方法 | `Task TapKeyAsync(Key key, int holdFrames, KeyModifierMask modifiers, CancellationToken cancellationToken)` | 按下指定键、推进 `holdFrames` 逻辑帧后再自动释放。 返回：表示轻击完成的异步任务。 |
| 方法 | `void MoveMouse(Vector2 position, Vector2 relative)` | 派发鼠标移动事件。 |
| 方法 | `void PressAction(string actionName, float strength)` | 按下指定逻辑输入动作。 |
| 方法 | `void PressJoypadButton(JoyButton button, int deviceId)` | 按下手柄按钮。 |
| 方法 | `void PressKey(Key key, KeyModifierMask modifiers)` | 按下指定键盘逻辑键。 |
| 方法 | `void ReleaseAction(string actionName)` | 释放指定逻辑输入动作。 |
| 方法 | `void ReleaseJoypadButton(JoyButton button, int deviceId)` | 释放手柄按钮。 |
| 方法 | `void ReleaseKey(Key key, KeyModifierMask modifiers)` | 释放指定键盘逻辑键。 |
| 方法 | `void ResetAll()` | 释放当前全部仍处于按住状态的键、逻辑动作与手柄按钮。 |

### `GodotNativeInputEventSink` {#type-gframework-godot-testing-godotnativeinputeventsink}

`public sealed class GodotNativeInputEventSink`

将 `SimulatedInputRecord` 翻译为原生 Godot `InputEvent` 并通过 `Input.ParseInputEvent(InputEvent)` / `Input.ActionPress(StringName, float)` 注入真实无头场景的接收端实现。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotNativeInputEventSink()` | — |
| 方法 | `void Dispatch(SimulatedInputRecord record)` | 继承自基类或接口文档。 |

### `GodotSceneTreeDriver` {#type-gframework-godot-testing-godotscenetreedriver}

`public sealed class GodotSceneTreeDriver`

面向真实 Godot `SceneTree`（含 `godot --headless`）的场景步进驱动器实现。

> 使用活动 `SceneTree` 与可选挂载根节点初始化驱动器。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `GodotSceneTreeDriver(SceneTree sceneTree, Node? mountRoot)` | 面向真实 Godot `SceneTree`（含 `godot --headless`）的场景步进驱动器实现。 |
| 属性 | `double ElapsedSeconds { get; }` | 继承自基类或接口文档。 |
| 属性 | `long PhysicsFrameCount { get; }` | 继承自基类或接口文档。 |
| 属性 | `long ProcessFrameCount { get; }` | 继承自基类或接口文档。 |
| 方法 | `bool TryMountNode(Node node)` | 继承自基类或接口文档。 |
| 方法 | `Node? FindNode(string nodePath)` | 继承自基类或接口文档。 |
| 方法 | `Task StepPhysicsFrameAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |
| 方法 | `Task StepProcessFrameAsync(CancellationToken cancellationToken)` | 继承自基类或接口文档。 |

### `HeadlessSceneHarness` {#type-gframework-godot-testing-headlesssceneharness}

`public sealed class HeadlessSceneHarness`

面向 Godot 无头验收测试与确定性单元测试的场景步进与输入驱动脚手架： 统一编排帧步进、条件等待、场景节点挂载清理与合成输入派发，并在释放时自动归零按住输入与清理已挂载节点。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `HeadlessSceneHarness(IHeadlessSceneDriver driver, IInputEventSink inputSink)` | 使用自定义场景步进驱动器与输入事件接收端初始化无头场景脚手架。 |
| 属性 | `GodotInputSimulator Input { get; }` | 获取绑定到此脚手架的确定性输入模拟器。 |
| 属性 | `IHeadlessSceneDriver Driver { get; }` | 获取底层场景步进驱动器。 |
| 方法 | `HeadlessSceneHarness ForSceneTree(SceneTree sceneTree, Node? mountRoot)` | 为真实 Godot `SceneTree` 快速构造无头验收脚手架。 返回：绑定原生 Godot 驱动与输入接收端的 `HeadlessSceneHarness`。 |
| 方法 | `Task StepFramesAsync(int frameCount, CancellationToken cancellationToken)` | 连续推进指定数量的逻辑处理帧。 返回：表示步进完成的异步任务。 |
| 方法 | `Task StepPhysicsFramesAsync(int frameCount, CancellationToken cancellationToken)` | 连续推进指定数量的物理处理帧。 返回：表示步进完成的异步任务。 |
| 方法 | `Task<SceneWaitResult> StepUntilAsync(Func<bool> predicate, int maxFrames, CancellationToken cancellationToken)` | 每步推进一帧逻辑处理直至 `predicate` 返回 `true` 或达到最大帧数上限。 返回：包含条件达成状态、实际步进帧数与推进模拟时长的结构化结果。 |
| 方法 | `TNode MountNode<TNode>(TNode node)` | 挂载指定测试节点并登记到释放清理列表。 返回：原样返回已挂载的节点实例。 |
| 方法 | `TNode MountPackedScene<TNode>(PackedScene scene)` | 实例化并挂载指定 `PackedScene`，在释放时自动清理。 返回：实例化并已挂载的根节点。 |
| 方法 | `TNode? FindNode<TNode>(string nodePath)` | 按节点名称或相对路径查找指定类型的节点。 返回：匹配节点；未找到或类型不符时返回 `null`。 |
| 方法 | `void Dispose()` | 继承自基类或接口文档。 |

### `IHeadlessSceneDriver` {#type-gframework-godot-testing-iheadlessscenedriver}

`public interface IHeadlessSceneDriver`

抽象无头场景步进驱动器，使 `HeadlessSceneHarness` 既可驱动真实 Godot `SceneTree`， 也能在无原生宿主进程的纯内存单元测试中以确定性帧步进执行。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 属性 | `double ElapsedSeconds { get; }` | 获取驱动器累计推进的模拟时间（秒）。 |
| 属性 | `long PhysicsFrameCount { get; }` | 获取自驱动器创建以来已推进的物理帧数。 |
| 属性 | `long ProcessFrameCount { get; }` | 获取自驱动器创建以来已推进的逻辑处理帧数。 |
| 方法 | `bool TryMountNode(Node node)` | 将测试节点挂载到当前场景根下；若运行在无原生树模式下返回 `false`。 返回：成功挂载返回 `true`。 |
| 方法 | `Node? FindNode(string nodePath)` | 按节点名称或路径在已挂载场景根下查找节点；无原生树或未找到时返回 `null`。 返回：查找到的节点或 `null`。 |
| 方法 | `Task StepPhysicsFrameAsync(CancellationToken cancellationToken)` | 推进一帧物理处理（`PhysicsFrame`）。 返回：表示本物理帧推进完成的异步任务。 |
| 方法 | `Task StepProcessFrameAsync(CancellationToken cancellationToken)` | 推进一帧逻辑处理（`ProcessFrame`）。 返回：表示本帧推进完成的异步任务。 |

### `IInputEventSink` {#type-gframework-godot-testing-iinputeventsink}

`public interface IInputEventSink`

抽象合成输入事件的消费端，用于将 `GodotInputSimulator` 与真实 Godot `Input` 单例解耦。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 方法 | `void Dispatch(SimulatedInputRecord record)` | 派发一条合成输入事件记录。 |

### `RecordingInputEventSink` {#type-gframework-godot-testing-recordinginputeventsink}

`public sealed class RecordingInputEventSink`

纯内存输入事件记录接收端：记录 `GodotInputSimulator` 派发的全部合成输入事件，供单元测试精确断言。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `RecordingInputEventSink()` | — |
| 属性 | `IReadOnlyList<SimulatedInputRecord> Records { get; }` | 获取按派发顺序记录的全部输入事件。 |
| 方法 | `void Clear()` | 清空已记录的全部输入事件。 |
| 方法 | `void Dispatch(SimulatedInputRecord record)` | 继承自基类或接口文档。 |

### `SceneWaitResult` {#type-gframework-godot-testing-scenewaitresult}

`public sealed class SceneWaitResult`

描述 `HeadlessSceneHarness.StepUntilAsync(Func<bool>, int, CancellationToken)` 的条件等待执行结果。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SceneWaitResult(bool ConditionMet, int FramesStepped, double SimulatedElapsedSeconds)` | 描述 `HeadlessSceneHarness.StepUntilAsync(Func<bool>, int, CancellationToken)` 的条件等待执行结果。 |
| 属性 | `bool ConditionMet { get; init; }` | 条件是否在最大帧数预算内达成。 |
| 属性 | `double SimulatedElapsedSeconds { get; init; }` | 本次等待期间驱动器累计推进的模拟秒数。 |
| 属性 | `int FramesStepped { get; init; }` | 本次等待实际推进的帧数。 |

### `SimulatedInputKind` {#type-gframework-godot-testing-simulatedinputkind}

`public enum SimulatedInputKind`

标识 `GodotInputSimulator` 派发的合成输入事件类别。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 字段 | `ActionPress` | 逻辑输入动作按下事件。 |
| 字段 | `ActionRelease` | 逻辑输入动作释放事件。 |
| 字段 | `JoypadButtonPress` | 手柄按钮按下事件。 |
| 字段 | `JoypadButtonRelease` | 手柄按钮抬起事件。 |
| 字段 | `KeyPress` | 键盘按下事件。 |
| 字段 | `KeyRelease` | 键盘抬起事件。 |
| 字段 | `MouseButtonPress` | 鼠标按键按下事件。 |
| 字段 | `MouseButtonRelease` | 鼠标按键抬起事件。 |
| 字段 | `MouseMotion` | 鼠标移动事件。 |

### `SimulatedInputRecord` {#type-gframework-godot-testing-simulatedinputrecord}

`public sealed class SimulatedInputRecord`

描述一条由 `GodotInputSimulator` 产生的确定性输入事件记录， 既可由原生 Godot 接收端转换为 `InputEvent`，也可在无原生宿主的测试中被直接断言。

| 类别 | 成员 | 说明 |
| --- | --- | --- |
| 构造函数 | `SimulatedInputRecord(SimulatedInputKind Kind, Key Key, KeyModifierMask Modifiers, MouseButton MouseButton, Vector2 Position, Vector2 Relative, string ActionName, float Strength, JoyButton JoyButton, int DeviceId)` | 描述一条由 `GodotInputSimulator` 产生的确定性输入事件记录， 既可由原生 Godot 接收端转换为 `InputEvent`，也可在无原生宿主的测试中被直接断言。 |
| 属性 | `float Strength { get; init; }` | 逻辑动作强度（`[0, 1]`）。 |
| 属性 | `int DeviceId { get; init; }` | 设备索引（默认 0）。 |
| 属性 | `JoyButton JoyButton { get; init; }` | 手柄按钮枚举。 |
| 属性 | `Key Key { get; init; }` | 相关键盘逻辑键（非键盘事件时为 `Key.None`）。 |
| 属性 | `KeyModifierMask Modifiers { get; init; }` | 键盘或鼠标修饰键掩码。 |
| 属性 | `MouseButton MouseButton { get; init; }` | 相关鼠标按键（非鼠标按键事件时为 `MouseButton.None`）。 |
| 属性 | `SimulatedInputKind Kind { get; init; }` | 输入事件类别。 |
| 属性 | `string ActionName { get; init; }` | 逻辑动作名称（非动作事件时为空字符串）。 |
| 属性 | `Vector2 Position { get; init; }` | 鼠标屏幕坐标。 |
| 属性 | `Vector2 Relative { get; init; }` | 鼠标相对位移。 |
