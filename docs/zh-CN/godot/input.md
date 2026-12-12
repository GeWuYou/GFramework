---
title: "适配 Godot InputMap"
description: "在原生动作表上实现重绑定、恢复和持久化。"
---

# 适配 Godot InputMap {#overview}

在 `project.godot` 定义默认动作。用 `GodotInputBindingStore`（可配 `InputRebindOptions` 限定允许重绑的作用域并拦截保留键）读取和更新 `InputMap`。如需将非默认主绑定差量持久化到 `SettingsModel`，注册 `GodotInputBindingsSettings` 并在调用 `TrySetPrimaryBinding(...)` 后通过 `SyncFromStore()` 同步给设置模型再保存。全量或局部导入使用 `ImportSnapshot` / `MergeSnapshot`，恢复默认时使用存储或设置系统的重置入口。

键盘快照会保留配置的逻辑键码、物理键码及位置或键面标签，同时保留所需的修饰键。界面展示 `InputBindingDescriptor.DisplayName`，持久化时原样存储描述中的 `Code`。旧版未修饰的键盘编码仍按逻辑键码读取。 用 `InputEvent.IsActionPressed` 检查按键时传入 `exactMatch: true`，即可区分裸键和组合键。

如需避免手写动作名，用[项目元数据生成器](../source-generators/godot-project-generator.md)生成 `InputActions`。把打开菜单、确认和返回等动作接到[UI 输入分发](../godot/ui.md)。

## 兼容单键配置

仅需要一个快捷键的动作可使用 `InputRebindOptions.SingleBindingPerAction`。
默认仍保留次绑定。启用后，重绑目标和参与交换的动作只保留新的主绑定，应用差量覆盖时也只写入一个键。
快照导入和恢复默认值仍按原始内容处理。单键模式会导出只移除次键的修改。
交换后没有剩余绑定的动作通过 `InputBindingKind.Unbound` 记录显式清空；这个标记只供差量存储往返，
不能作为新键分配。请用 `AllowedActions` 限定快捷键范围，避免清除其他动作的手柄或鼠标输入。

```csharp
using GFramework.Game.Abstractions.Input;
using GFramework.Godot.Input;
using Godot;

var bindings = new GodotInputBindingStore(new InputRebindOptions
{
    AllowedActions = new[] { "map", "inventory" },
    SingleBindingPerAction = true
});
var result = bindings.TrySetPrimaryBinding("map", GodotInputBindingStore.LogicalKey(Key.M));
```

在 Godot 主线程初始化默认动作之后创建绑定存储。旧文件中的整数键码应先校验有效范围与保留键，
再按原顺序调用 `TrySetPrimaryBinding` 以处理冲突。设置界面需要先预览时，
从快照构造 `InputBindingStore`，确认后用 `MergeSnapshot` 只更新受管动作。
写回单键格式前用 `GodotInputBindingStore.TryGetLogicalKey` 检查能否无损转换；
物理键、键位标签或带修饰符的组合需要保留完整描述。
