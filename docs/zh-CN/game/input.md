---
title: "输入绑定与 UI 动作"
description: "以作用域保护与冲突互换管理可重绑动作，通过差量覆盖安全持久化玩家改键，并将输入转换为语义 UI 动作。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.Abstractions"]
host: ".NET 10"
key_apis: ["InputBindingStore", "IInputBindingStore", "InputBindingDescriptor", "InputBindingSnapshot", "InputRebindOptions", "InputRebindResult", "InputBindingsSettings", "InputPromptTokenExpander", "InputPromptTokenOptions", "UiInputAction", "IUiInputActionMap", "IUiInputDispatcher"]
difficulty: "intermediate"
---

# 输入绑定与 UI 动作 {#overview}

GFramework 输入层将**逻辑动作绑定**与引擎原生键码及事件循环解耦：玩法与设置界面仅依赖 `InputBindingDescriptor`、`IInputBindingStore` 与 `UiInputAction`，引擎适配层（如 [Godot InputMap 适配](../godot/input.md)）负责在原生输入事件与这些中立描述之间双向转换。

## 核心重绑流程

1. **用中立描述表达按键**：使用 `InputBindingDescriptor(InputDeviceKind, InputBindingKind, code, displayName, axisDirection?)` 描述键盘按键、鼠标按钮或手柄按键/摇杆轴。
2. **初始化 `InputBindingStore`**：传入默认 `InputBindingSnapshot` 与可选的 `InputRebindOptions`：
   - `AllowedActions`：允许重绑、参与冲突互换以及导出/应用差量覆盖的动作白名单（保护引擎内置或调试动作不被误改）。
   - `IsReserved`：保留键谓词（如屏蔽 `Escape` 或单独修饰键），命中时直接拒绝重绑且不改动当前状态。
   - `SingleBindingPerAction`：设为 `true` 时在重绑或应用覆盖时仅保留单一主绑定；默认 `false` 会保留次绑定。
3. **带结构化结果的主键重绑**：调用 `TrySetPrimaryBinding(actionName, newBinding, swapIfTaken: true)`，通过返回的 `InputRebindResult` 获取 `Changed`、`SwappedActionName`、`PreviousBinding` 与 `NewBinding`。
4. **自动刷新 HUD 提示**：订阅 `IInputBindingStore.BindingsChanged`，仅在绑定实际发生变更时刷新屏幕快捷键提示。

```csharp
using GFramework.Game.Abstractions.Input;
using GFramework.Game.Input;

var defaults = new InputBindingSnapshot(
[
    new InputActionBinding("move_up",
        [new InputBindingDescriptor(InputDeviceKind.Keyboard, InputBindingKind.Key, "KeyW", "W")]),
    new InputActionBinding("jump",
        [new InputBindingDescriptor(InputDeviceKind.Keyboard, InputBindingKind.Key, "Space", "Space")])
]);

var options = new InputRebindOptions
{
    AllowedActions = ["move_up", "jump"],
    IsReserved = static b => b.Code is "Escape",
    SingleBindingPerAction = true
};

IInputBindingStore store = new InputBindingStore(defaults, options);
store.BindingsChanged += (_, _) => RefreshHudPrompts(store);

var result = store.TrySetPrimaryBinding(
    "jump",
    new InputBindingDescriptor(InputDeviceKind.Keyboard, InputBindingKind.Key, "KeyW", "W"),
    swapIfTaken: true);

// result.Changed == true, result.SwappedActionName == "move_up"
```

## 安全持久化改键差量

如果后续游戏版本可能新增动作或调整未改键动作的默认键位，应持久化差量覆盖而非全量快照：

| 方法 | 行为 | 适用场景 |
| --- | --- | --- |
| `ExportOverrides()` / `ApplyOverrides(overrides)` | 仅导出偏离默认值的差量主键（显式清空的动作标记为 `InputBindingKind.Unbound`）；应用时先将作用域内动作恢复默认再叠加差量，不破坏未列出或新增动作 | 推荐用于配合 `InputBindingsSettings` 持久化玩家改键 |
| `MergeSnapshot(snapshot)` | 非破坏性地合并 `snapshot` 中出现的动作，保留未列出的现有动作 | 局部运行时更新或预设导入 |
| `ImportSnapshot(snapshot)` | 用 `snapshot` 完整替换当前全部绑定 | 完整配置还原或确定性单元测试 |
| `ResetAction(name)` / `ResetAll()` | 将单个或全部动作恢复为构造时的默认绑定 | 设置界面的“恢复默认键位”按钮 |

## 展开 `{action:<name>}` 输入提示令牌 {#prompt-token-expander}

使用 `InputPromptTokenExpander`（`GFramework.Game.Input`）在纯 C# 层零反射、零正则分配地展开本地化文案中的 `{action:<name>}` 输入提示占位符：

- **可配置语法与富文本装饰**：通过 `InputPromptTokenOptions` 自定义 `OpenDelimiter`、`CloseDelimiter`、`TokenPrefix`、`PrefixCaseSensitive`、`PromptDecorator`（例如包装为 BBCode 键帽或手柄徽章）以及 `UnknownActionFallback` / `UnknownActionFallbackFactory`。
- **安全转义与嵌套处理**：支持 <code v-pre>{{...}}</code> 双分隔符与 `\{...}` 反斜杠转义，原样保留 `{0}` 等复合格式化占位符，遇到嵌套或未闭合占位符与未知动作时安全回退不抛异常。
- **直接联动绑定存储与设备追踪器**：调用 `Expand(template, bindingStore, deviceTracker)` 即可按当前活跃 `InputDeviceKind` 自动挑选对应设备绑定。

## 将逻辑动作映射为语义 UI 动作

通过 `IUiInputActionMap` / `UiInputActionMap` 将逻辑动作映射为 `UiInputAction`（如确认、取消/返回、上下左右导航），并借助 `IUiInputDispatcher` / `UiInputDispatcher` 派发至当前活动 UI 栈。页面与模态对话框因此能够统一响应键盘与手柄导航，无需直接依赖物理键位。

::: warning 单线程访问约束
`InputBindingStore` 内部使用普通集合保存可变状态，不提供内部锁。请在宿主输入/UI 线程或受控的串行配置阶段访问它；若存在跨线程读取需求，需由外层同步协调。
:::

## 核心 API 与契约

| 类型 | 命名空间 | 职责 | 线程与所有权 |
| --- | --- | --- | --- |
| `InputBindingDescriptor` | `GFramework.Game.Abstractions.Input` | 引擎无关的设备族、绑定类型、物理码值、展示标签与可选轴向 | 不可变数据交换模型 |
| `InputBindingStore` | `GFramework.Game.Input` | 默认 `IInputBindingStore` 实现，支持作用域重绑、冲突互换、差量覆盖与 `BindingsChanged` | 非线程安全；在宿主输入/UI 线程访问 |
| `InputRebindOptions` | `GFramework.Game.Abstractions.Input` | 限定 `AllowedActions`、`IsReserved` 与 `SingleBindingPerAction` | 在构造 `InputBindingStore` 时捕获 |
| `InputRebindResult` | `GFramework.Game.Abstractions.Input` | 报告 `Changed`、`ActionName`、`SwappedActionName`、`PreviousBinding` 与 `NewBinding` | 由 `TrySetPrimaryBinding` 返回 |
| `InputPromptTokenExpander` | `GFramework.Game.Input` | 零正则、零反射的 `{action:<name>}` 提示令牌展开器，支持转义、安全回退与富文本装饰 | 构造后无状态且线程安全 |
| `IUiInputDispatcher` | `GFramework.Game.Abstractions.Input` | 将语义 `UiInputAction` 分发至 `IUiService` | 衔接输入适配层与 UI 导航 |

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "Godot InputMap 适配", "description": "将 IInputBindingStore 与 Godot InputMap 同步并跟踪当前输入设备。", "href": "/godot/input", "badge": "Godot"},
  {"title": "玩家设置", "description": "配合 SettingsModel 将 ExportOverrides() 持久化到 InputBindingsSettings。", "href": "/game/setting", "badge": "设置"},
  {"title": "UI 路由与对话框", "description": "在 UiService 中处理语义 UI 动作与世界输入拦截。", "href": "/game/ui", "badge": "UI"}
]' />
