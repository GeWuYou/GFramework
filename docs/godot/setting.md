---
title: "Apply Godot settings"
description: "Apply audio, graphics, and language preferences on the engine thread."
---

# Apply Godot settings {#overview}

Create a [settings model](../game/setting.md) and a location provider. Use the host dispatcher when creating the model and `SettingsSystem`. Register `GodotAudioSettings`, `GodotGraphicsSettings`, or `GodotLocalizationSettings` as needed.

Wait for the model to load before applying values to the engine. Update the data from settings UI and save when the player confirms. Verify the audio buses, window configuration, and localization service used by the project.

- `GodotGraphicsSettings` skips native window mutations under headless runtimes and embedded editor windows, preserves windowed geometry when entering fullscreen, and restores it when returning to windowed mode at the same resolution.
- The default `LocalizationMap` accepts both display names (`简体中文`, `English`) and canonical locale codes (such as `zh_CN`, `zh-CN`, `en`, and `en_US`).

See the [pause and settings example](../tutorials/godot-complete-project.md#pause-settings).
