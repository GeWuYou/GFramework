# GeWuYou.GFramework.Godot.Yaml

[简体中文](#简体中文) · [English](#english)

## 简体中文

为 Godot 4.8 `.NET` 工程提供可选的 `res://` 与 `user://` YAML 配置表加载适配器：编辑器模式支持直接文件系统读取与热重载；导出构建默认通过 `GodotReadOnlyFileProvider` 零拷贝直读 `res://` 打包资产（可选通过 `UseRuntimeCache = true` 启用旧版运行期 `user://` 缓存同步）。

- `GodotYamlConfigLoader`、`GodotYamlConfigLoaderOptions` 与 `GodotReadOnlyFileProvider`（`GFramework.Godot.Yaml.Config`）。

基于 `GeWuYou.GFramework.Godot` 与 `GeWuYou.GFramework.Game.Yaml` 构建，保持核心 `GeWuYou.GFramework.Godot` 与 `GeWuYou.GFramework.Godot.All` 不传递依赖 `YamlDotNet`。

[Godot 接入总览](https://gewuyou.github.io/GFramework/zh-CN/godot/index.html) · [配置系统手册](https://gewuyou.github.io/GFramework/zh-CN/game/config-system.html) · [内容包指南](https://gewuyou.github.io/GFramework/zh-CN/game/content-packs.html)

## English

Optional Godot 4.8 `.NET` adapter for loading YAML config tables from `res://` and `user://`: supports direct filesystem reads and hot reload in the editor, and reads exported `res://` assets directly via `GodotReadOnlyFileProvider` by default with zero `user://` disk copies (set `UseRuntimeCache = true` to opt into legacy runtime cache sync).

- `GodotYamlConfigLoader`, `GodotYamlConfigLoaderOptions`, and `GodotReadOnlyFileProvider` (`GFramework.Godot.Yaml.Config`).

Built on `GeWuYou.GFramework.Godot` and `GeWuYou.GFramework.Game.Yaml`, keeping core `GeWuYou.GFramework.Godot` and `GeWuYou.GFramework.Godot.All` free of `YamlDotNet`.

[Godot Guide](https://gewuyou.github.io/GFramework/godot/index.html) · [Config System Manual](https://gewuyou.github.io/GFramework/game/config-system.html) · [Content Packs Guide](https://gewuyou.github.io/GFramework/game/content-packs.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot.Yaml
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Game.Config;
using GFramework.Godot.Yaml.Config;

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
