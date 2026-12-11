---
title: "Player settings"
description: "Load, apply, and save player preferences such as audio and interface options."
---

# Player settings {#overview}

1. Register setting types, locations, applicators, and migrations with `SettingsModel<TRepository>`. Use `DefaultSettingsLocationProvider` for conventional snake_case section keys (with optional explicit overrides).
2. Get the model-owned data through `GetData<T>` and give the applicator the same instance. Built-in data types include `AudioSettings`, `GraphicsSettings`, `LocalizationSettings`, and `InputBindingsSettings`.
3. Await `InitializeAsync` to load stored data, then apply it through `SettingsSystem.ApplyAllAsync`.
4. Call `SaveAllAsync` on explicit confirmation, or use `RequestSaveAsync` during high-frequency UI changes (such as volume sliders) to coalesce overlapping writes and call `FlushAsync` before shutdown. Keep the existing file if loading fails and report an actionable error.

Use `UnifiedSettingsDataRepository` to put multiple sections in one file. Provide a host-thread `IGameDispatcher` for applicators that require thread dispatch and whenever the host mutates settings while a save may be pending so deferred snapshot capture runs on the owning thread (the default `InlineGameDispatcher` runs on the resuming thread). See [Godot settings](../godot/setting.md).
