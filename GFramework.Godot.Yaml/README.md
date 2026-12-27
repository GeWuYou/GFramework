# GeWuYou.GFramework.Godot.Yaml

[简体中文](#简体中文) · [English](#english)

## 简体中文

为 Godot 4.8 `.NET` 工程提供可选的 `res://` 与 `user://` YAML 配置表加载适配器，在编辑器模式支持直接读取与热重载，在导出构建中自动完成运行期缓存同步。

- `GodotYamlConfigLoader` 与 `GodotYamlConfigLoaderOptions`（`GFramework.Godot.Config`）。

基于 `GeWuYou.GFramework.Godot` 与 `GeWuYou.GFramework.Game.Yaml` 构建，保持核心 `GeWuYou.GFramework.Godot` 不传递依赖 `YamlDotNet`；也已包含在 `GeWuYou.GFramework.Godot.All` 中。

[Godot 接入总览](https://gewuyou.github.io/GFramework/zh-CN/godot/index.html) · [配置系统手册](https://gewuyou.github.io/GFramework/zh-CN/game/config-system.html) · [内容包指南](https://gewuyou.github.io/GFramework/zh-CN/game/content-packs.html)

## English

Optional Godot 4.8 `.NET` adapter for loading YAML config tables from `res://` and `user://`, supporting direct reads and hot reload in the editor plus runtime cache synchronization in exported builds.

- `GodotYamlConfigLoader` and `GodotYamlConfigLoaderOptions` (`GFramework.Godot.Config`).

Built on `GeWuYou.GFramework.Godot` and `GeWuYou.GFramework.Game.Yaml`, keeping core `GeWuYou.GFramework.Godot` free of `YamlDotNet`. Also included in `GeWuYou.GFramework.Godot.All`.

[Godot Guide](https://gewuyou.github.io/GFramework/godot/index.html) · [Config System Manual](https://gewuyou.github.io/GFramework/game/config-system.html) · [Content Packs Guide](https://gewuyou.github.io/GFramework/game/content-packs.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot.Yaml
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Game.Config;
using GFramework.Godot.Config;

var loader = new GodotYamlConfigLoader(new GodotYamlConfigLoaderOptions
{
    SourceRootPath = "res://",
    TableSources = [new GodotYamlConfigTableSource("items", "config/items")],
    ConfigureLoader = yaml => yaml.RegisterTable<string, ItemConfig>("items", "config/items", x => x.Id),
});
await loader.LoadAsync(new ConfigRegistry());

public sealed class ItemConfig
{
    public string Id { get; init; } = string.Empty;
}
```
