# Godot.Yaml

[简体中文](#简体中文) · [English](#english)

## 简体中文

基于 `GeWuYou.GFramework.Godot` 与 `GeWuYou.GFramework.Game.Yaml` 的可选 Godot `res://` / `user://` YAML 配置加载适配器。仅当 Godot 工程需要加载 YAML 配置表时安装本包；`GeWuYou.GFramework.Godot` 核心包默认不依赖 `YamlDotNet`。

- `GodotYamlConfigLoader`（命名空间 `GFramework.Godot.Config`）：支持编辑器模式直接文件读取与热重载，以及导出构建运行期缓存同步
- `GodotYamlConfigLoaderOptions` 与配置表源描述符

[Godot 接入指南](https://gewuyou.github.io/GFramework/zh-CN/godot/) · [内容包与 YAML 指南](https://gewuyou.github.io/GFramework/zh-CN/game/content-packs) · [v3.0.0 迁移指南](https://gewuyou.github.io/GFramework/zh-CN/guides/migration-v3)

## English

Optional Godot `res://` / `user://` YAML configuration loader adapter built on `GeWuYou.GFramework.Godot` and `GeWuYou.GFramework.Game.Yaml`. Install this package only when a Godot project loads YAML configuration tables; `GeWuYou.GFramework.Godot` itself stays free of `YamlDotNet`.

- `GodotYamlConfigLoader` (`GFramework.Godot.Config`): editor-mode direct filesystem loading with hot reload and exported-build runtime cache synchronization
- `GodotYamlConfigLoaderOptions` and table source descriptors

[Godot integration](https://gewuyou.github.io/GFramework/godot/) · [Content packs & YAML guide](https://gewuyou.github.io/GFramework/game/content-packs) · [v3.0.0 Migration Guide](https://gewuyou.github.io/GFramework/guides/migration-v3)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot.Yaml
```

[查看 Godot 中文指南](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/godot/index.md) · [查看 v3.0.0 迁移说明](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/guides/migration-v3.md)。
