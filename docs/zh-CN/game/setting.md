---
title: "玩家设置"
description: "加载、应用和保存音频、界面与其他玩家偏好。"
---

# 玩家设置 {#overview}

1. 通过 `SettingsModel<TRepository>` 登记设置类型、位置、适配器和版本迁移。可使用 `DefaultSettingsLocationProvider` 按约定派生 `snake_case` 分区键，并按需显式覆盖。
2. 用 `GetData<T>` 获取模型持有的数据实例，让 applicator 使用同一实例。内置设置数据包含 `AudioSettings`、`GraphicsSettings`、`LocalizationSettings` 与 `InputBindingsSettings`。
3. 等待 `InitializeAsync` 加载现有数据，再通过 `SettingsSystem.ApplyAllAsync` 应用。
4. 在玩家确认时调用 `SaveAllAsync`；高频修改（如连续拖动音量滑块）可使用 `RequestSaveAsync` 合并并发写盘，并在退出前调用 `FlushAsync` 等待落盘。加载失败时保留原文件，并报告可操作的错误。

多个分区可用 `UnifiedSettingsDataRepository` 聚合到一个文件。需要切换线程的应用器，以及在保存挂起期间仍会修改设置的宿主，均应注入在宿主线程执行的 `IGameDispatcher`，确保延迟快照捕获在拥有线程完成（默认 `InlineGameDispatcher` 直接在恢复线程执行）。参见[Godot 设置](../godot/setting.md)。
