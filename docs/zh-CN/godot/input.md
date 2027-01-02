---
title: "适配 Godot InputMap"
description: "使用 GodotInputBindingStore 在原生 InputMap 上实现按键重绑、冲突交换、设备追踪、恢复默认与持久化。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game"]
host: "Godot 4.8 .NET (net10.0)"
key_apis: ["GodotInputBindingStore", "InputRebindOptions", "InputBindingDescriptor", "InputBindingKind", "GodotInputBindingsSettings", "GodotKeyFormatting", "GodotKeyboardBinding", "GodotImeKeyHelper", "GodotInputActionLabelCache", "GodotInputPromptFormatter", "GodotLocalizedControlBinder", "UiReactiveBindingExtensions"]
difficulty: "intermediate"
---

# 适配 Godot InputMap {#overview}

`GodotInputBindingStore` 将 Godot 全局 `InputMap` 与原生 `InputEvent` 适配到 GFramework 的 `IInputBindingStore` 和 `IInputDeviceTracker` 契约。先在 `project.godot` 定义默认动作，再通过 `GodotInputBindingStore`（可配 `InputRebindOptions` 限定作用域与保留键）完成读取、重绑、冲突交换、快照导入合并、默认重置与当前活跃输入设备识别。

## 持久化与恢复默认

- **作用域与保留键**：在 Godot 主线程初始化默认动作**之后**创建 `GodotInputBindingStore(new InputRebindOptions { AllowedActions = ..., ReservedBindings = ... })`。
- **接入设置系统**：在 `SettingsModel` 中注册 `GodotInputBindingsSettings` 以仅持久化非默认主绑定差量；调用 `TrySetPrimaryBinding(...)` 成功后执行 `SyncFromStore()` 并通过 `SettingsSystem` 保存（详见[应用 Godot 设置](./setting.md#input-rebind-persistence)）。
- **快照与重置**：全量替换使用 `ImportSnapshot(...)`，局部更新使用 `MergeSnapshot(...)`，单动作或全局复位使用 `ResetAction(actionName)` / `ResetAll()`。
- **活跃设备追踪**：将原生输入事件传给 `UpdateDeviceFromInput(inputEvent)`，即可通过 `CurrentDevice`（`InputDeviceContext`）实时切换键鼠/手柄图标提示。

## 键盘编码与精确组合键匹配

键盘快照会完整保留配置的逻辑键码、物理键码及位置（`KeyLocation`）或键面标签，同时保留所需的修饰键（`GodotKeyboardBinding`）：
- 界面展示使用 `InputBindingDescriptor.DisplayName`（或使用 `GodotKeyFormatting.FormatKey` 生成紧凑键帽文本），持久化时原样保存 `InputBindingDescriptor.Code`。
- 旧版未修饰的键盘编码仍按逻辑键码兼容读取。
- 使用 `InputEvent.IsActionPressed(action, exactMatch: true)` 检查按键，即可准确区分裸键与组合键（例如 `R` 与 `Ctrl+R`）。
- 使用 `GodotInputBindingStore.PhysicalKey(key, location)`、`TryGetPhysicalKey(...)` 与 `TryGetKey(...)` 可直接构造与读取纯物理键绑定。若希望保留逻辑键展示并在标准键盘布局下补充 CJK 输入法 `Keycode == Key.None` 物理键兜底，可在 `GodotInputRebindOptions` 中开启 `AppendPhysicalKeyFallbackForLogicalKeys = true`（写入时自动附加独立 `Keycode = Key.None, PhysicalKeycode = key` 兜底事件，读回时自动折叠以保持单槽位与 `ExportOverrides()` 干净；由于伴生事件直接使用逻辑键码作为物理键码，若需在 AZERTY/Dvorak 等非 QWERTY 布局上保持固定物理键位，建议改用显式 `PhysicalKey(...)` 绑定）。若项目未通过 `GodotInputBindingsSettings.ApplyAsync()` 应用绑定，请在注册默认动作并构造 `GodotInputBindingStore` 后主动调用一次 `EnsurePhysicalKeyFallbacks()`。
- 退出文本输入弹窗或进入玩法场景时，可调用 `GodotImeKeyHelper.SanitizeGameplayInputAndFocus(context, actionsToRelease)` 统一释放 GUI 焦点、在非无头环境下关闭窗口 IME（`TryDeactivateWindowIme()`）并清空按住动作；`GodotFocusHelper.RestoreFocusOrFallback(...)` 亦会在焦点离开文本输入控件时自动关闭窗口 IME。
- 交互式录键时可借助 `GodotKeyFormatting.IsModifierKey` 与 `GodotKeyFormatting.IsStandardSystemKey` 过滤纯修饰键或系统保留键；`GodotKeyFormatting.FormatKeyCombo` 与 `GodotKeyFormatting.FormatMouseButton` 支持组合键与鼠标按键紧凑标签；使用 `GodotImeKeyHelper` 识别中文/日文/韩文输入法合成态按键事件，避免误触快捷动作。
- 热路径 UI 提示可使用 `GodotInputActionLabelCache` 订阅 `IInputBindingStore.BindingsChanged` 并以 O(1) 读取缓存后的主按键键帽文本；如需限制特定动作只允许键鼠或手柄绑定，可配置 `InputRebindOptions.AllowedDeviceKinds`。

如需避免手写动作名字符串，可使用[项目元数据生成器](../source-generators/godot-project-generator.md)自动生成 `InputActions` 常量。将打开菜单、确认和返回等语义动作接入[UI 输入分发](./ui.md#navigation)。

## 兼容单键配置 {#single-binding-mode}

仅需要一个快捷键的动作可启用 `InputRebindOptions.SingleBindingPerAction`。

默认情况下重绑会保留次绑定。启用单键模式后：
- 重绑目标与参与冲突交换的动作都只保留新的主绑定。
- 应用差量覆盖时也只写入单个键，且导出差量会包含仅移除次键的修改。
- 快照导入（`ImportSnapshot` / `MergeSnapshot`）与恢复默认值仍按原始内容处理。
- 交换后没有剩余绑定的动作会通过 `InputBindingKind.Unbound` 记录显式清空；该标记只用于差量存储往返，不能直接作为新键分配。

::: warning 务必配合 `AllowedActions` 限定单键作用域
启用 `SingleBindingPerAction = true` 时，请务必通过 `AllowedActions` 明确列出快捷键动作，避免误清空其他玩法动作的手柄或鼠标输入绑定。
:::

```csharp
using GFramework.Game.Abstractions.Input;
using GFramework.Godot.Input;
using Godot;

var bindings = new GodotInputBindingStore(new InputRebindOptions
{
    AllowedActions = ["map", "inventory"],
    SingleBindingPerAction = true,
});

var result = bindings.TrySetPrimaryBinding("map", GodotInputBindingStore.LogicalKey(Key.M));
if (result.Changed)
{
    // 通过 GodotInputBindingsSettings.SyncFromStore() 同步回设置模型并保存
}
```

### 旧格式迁移与设置界面预览

- **读取旧版单键配置**：在 Godot 主线程初始化默认动作后创建绑定存储。对旧文件中的整数键码先校验有效范围与保留键，再通过 `GodotInputBindingStore.LogicalKey(key)` 构造描述并按原顺序调用 `TrySetPrimaryBinding` 以确定性地处理冲突。
- **设置页预览与放弃修改**：设置界面需要先预览并支持取消时，可用 `bindings.ExportSnapshot()` 构造临时 `InputBindingStore` 进行编辑，玩家确认后再用 `MergeSnapshot(...)` 仅更新受管动作。
- **无损写回单键格式**：写回单键字段前先调用 `GodotInputBindingStore.TryGetLogicalKey(descriptor, out var key)` 检查能否无损转换；物理键、键位位置、键面标签或带修饰符的组合会返回 `false`，需要保留完整的 `InputBindingDescriptor`。

## 手柄轮询、设备切换迟滞与动态按键占位符 {#gamepad-hysteresis-and-scoped-bindings}

- **零分配 4 手柄槽位轮询**：使用 `GodotGamepadInputHelper`（`ReadStrongestStick`、`ReadStrongestStickOctant`、`IsJoyButtonHeld`、`PollLeftTrigger` / `PollRightTrigger`）直接轮询固定槽位 `0..3`，避免每帧调用 `Input.GetConnectedJoypads()` 产生托管分配；纯 C# 径向死区/幂曲线整形、45° 八方向量化与 `0.55f`/`0.30f` 扳机迟滞边沿评估位于 `GFramework.Gameplay.Common.Input.GamepadStickMath`。
- **设备切换迟滞与热插拔布局追踪**：将输入事件交给 `GodotInputDeviceHysteresisTracker`（或 `GodotInputBindingStore.UpdateDeviceFromInputWithHysteresis`）并调用 `AttachJoyConnectionChanged()` 订阅热插拔信号，过滤 `< 144px²` 的鼠标微颤与 `< 0.35f` 的摇杆漂移，并在热插拔 Xbox/Steam Deck、PlayStation 与 Nintendo 手柄时同步更新 `ActiveControllerFamily` 与 `CurrentDevice`。
- **次键冲突互换与内置动作隔离**：使用 `RebindWithConflictSwap(actionName, binding, slotIndex)` 无重复互换主/次绑定，使用 `ExportAllSlotOverrides()` / `ApplyAllSlotOverrides(...)` 完整持久化多槽位变更，并通过 `ScopedInputBindingsApplicator` 保护 `ui_accept` 等 `ui_*` 内置动作在合并或异常回退期间绝不被触碰。
- **动态 `%ACTION%` 本地化文案替换**：结合 `GodotGamepadGlyphFormatting`、紧凑键帽/鼠标格式化（`FormatKeyCompact`、`FormatMouseButtonCompact`）与 `GodotInputActionLabelCache.SubstituteActionTokens(...)`，按当前活跃设备与手柄布局实时渲染提示文案：

```csharp
using GFramework.Game.Abstractions.Input;
using GFramework.Godot.Input;

using var trackerSub = inputStore.AttachJoyConnectionChanged();
using var labelCache = new GodotInputActionLabelCache(inputStore, localization);

// 在 _Input(InputEvent @event) 中更新带迟滞滤波的活跃设备：
inputStore.UpdateDeviceFromInputWithHysteresis(@event);

// 按当前活跃设备与手柄家族渲染本地化提示：
var prompt = labelCache.SubstituteActionTokens(
    localization.Get("hud.prompt.interact"), // 例如 "按 %interact% 交互"
    inputStore.CurrentDevice.DeviceKind,
    inputStore.ActiveControllerFamily,
    compact: true);
```

- **跨设备 `{action:<name>}` 提示格式化与保留控件本地化联动**：通过 `GodotInputPromptFormatter`（`FormatInputEvent`、`FormatBinding`、`FormatAction`、`ExpandPrompt`）将 Godot `InputMap` 或 `IInputBindingStore` + `GodotInputDeviceHysteresisTracker` 桥接到无头 `InputPromptTokenExpander`，统一格式化键盘、鼠标按键、手柄按键与手柄轴（兼容键盘 / Xbox / PlayStation / Nintendo 风格）。搭配 `GodotLocalizedControlBinder`（支持 `Func<string>` 动态键/文本重载，控件离树挂起、重入树自动幂等恢复订阅并立即刷新）或 `UiReactiveBindingExtensions.BindLocalizedText`（支持 `RichTextLabel` 与 `Func<object?[]>` 动态格式化参数），即可在语言切换与保留视图重入场景树时保持提示文案同步。

## 核心 API 与契约

| 类型 | 命名空间 | 线程要求 | 职责 |
| --- | --- | --- | --- |
| `GodotInputBindingStore` | `GFramework.Godot.Input` | Godot 主线程 | 将 `InputMap` 适配为 `IInputBindingStore` 与 `IInputDeviceTracker`，并在变更时触发 `BindingsChanged`。 |
| `GodotInputBindingsSettings` | `GFramework.Godot.Setting` | Godot 主线程 | 通过 `ApplyAsync` 与 `SyncFromStore()` 桥接 `SettingsModel` 中的 `InputBindingsSettings`。 |
| `GodotKeyboardBinding` | `GFramework.Godot.Input` | 纯托管 | 编码与解析逻辑键、物理键（含位置）、键面标签及修饰键掩码。 |
| `GodotKeyFormatting` | `GFramework.Godot.Input` | 纯托管 | 紧凑键帽与组合键/鼠标标签格式化（`FormatKey`、`FormatKeyCombo`、`FormatMouseButton`）及修饰键/系统键判断。 |
| `GodotImeKeyHelper` | `GFramework.Godot.Input` | 纯托管 | 识别 IME 输入法合成阶段事件，防止文本输入期间误触快捷键。 |
| `GodotInputActionLabelCache` | `GFramework.Godot.Input` | 纯托管 | 缓存格式化后的主绑定键帽文本并在 `BindingsChanged` 时自动失效。 |
| `GodotInputPromptFormatter` | `GFramework.Godot.Input` | Godot 主线程（原生 `InputMap` / `GodotInputBindingStore`）/ 纯托管（内存 `InputBindingStore`） | 将 `InputMap`、`GodotInputBindingStore` 或 `IInputBindingStore` 与活跃设备追踪器桥接到 `InputPromptTokenExpander`，统一输出键盘及 Xbox/PlayStation/Nintendo 短标签。 |

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "应用 Godot 设置", "description": "通过 GodotInputBindingsSettings 与音频、图形、语言一起持久化按键重绑。", "href": "/godot/setting", "badge": "设置" },
  { "title": "挂载 Godot UI", "description": "用 GodotUiInputBridge 分发语义取消与导航动作。", "href": "/godot/ui", "badge": "UI" },
  { "title": "Godot 项目元数据生成器", "description": "从 project.godot 自动生成强类型 InputActions 常量。", "href": "/source-generators/godot-project-generator", "badge": "生成器" },
  { "title": "运行 Godot 示例", "description": "体验实时改键、保存并在重启后恢复绑定。", "href": "/godot/runtime-sample", "badge": "示例" }
]' />
