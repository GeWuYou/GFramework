---
title: "输入绑定与 UI 动作"
description: "保存可重绑的动作，并将输入转换为语义 UI 动作。"
---

# 输入绑定与 UI 动作 {#overview}

用 `InputBindingDescriptor` 描述设备和键码，用 `IInputBindingStore` 查询、重绑主绑定、应用差量覆盖或恢复默认值。通过 `InputRebindOptions` 限定允许重绑和冲突互换的 `AllowedActions` 作用域，并用 `IsReserved` 过滤保留按键。

调用 `TrySetPrimaryBinding` 可获得 `InputRebindResult`，明确得知是否发生变更以及与哪个动作互换。局部更新请使用非破坏性的 `MergeSnapshot`；持久化玩家自定义键位时可配合 `ExportOverrides`、`ApplyOverrides` 与 `InputBindingsSettings` 仅保存偏离默认值的差量，避免清空未列出或版本新增的动作。订阅 `BindingsChanged` 可自动刷新 HUD 快捷键提示。

将逻辑动作映射到 `UiInputAction`，例如确认和返回。使用 `IUiInputDispatcher` 将已映射的操作交给 UI。Godot 项目见[InputMap 适配](../godot/input.md)。
