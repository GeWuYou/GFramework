# GeWuYou.GFramework.Godot.Yaml

Optional Godot `res://` / `user://` YAML configuration loader adapter built on `GeWuYou.GFramework.Godot` and `GeWuYou.GFramework.Game.Yaml`.

## Included Capabilities

- `GodotYamlConfigLoader` (`GFramework.Godot.Config`): editor-mode direct filesystem loading with hot reload and exported-build runtime cache synchronization.
- `GodotYamlConfigLoaderOptions` and table source descriptors.

Install this package only when a Godot project loads YAML configuration tables from `res://` or `user://`; `GeWuYou.GFramework.Godot` itself stays free of `YamlDotNet`.
