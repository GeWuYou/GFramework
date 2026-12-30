# GeWuYou.GFramework.Game.Yaml

[简体中文](#简体中文) · [English](#english)

## 简体中文

为 `GeWuYou.GFramework.Game` 提供可选的 YAML 配置表加载、JSON Schema 校验、开发期热重载与多内容包 YAML 补丁覆盖能力。

- `YamlConfigLoader`、`IReadOnlyFileProvider` / `PhysicalFileProvider`、`GameConfigBootstrap` 与 `GameConfigModule`（`GFramework.Game.Yaml.Config`）
- `YamlConfigSchemaValidator` 与跨表引用完整性校验
- `ContentCatalogLoader` 多内容包 YAML 补丁合并（`GFramework.Game.Yaml.Content`）

仅当项目读取 YAML 配置或 YAML 内容包时安装本包；纯 JSON 项目可只依赖 `GeWuYou.GFramework.Game`，无需引入 `YamlDotNet`。Godot 项目可另装 `GeWuYou.GFramework.Godot.Yaml`。

[配置系统手册](https://gewuyou.github.io/GFramework/zh-CN/game/config-system.html) · [内容包指南](https://gewuyou.github.io/GFramework/zh-CN/game/content-packs.html)

## English

Optional YAML table loading, JSON Schema validation, hot reload, and multi-pack YAML content patching for `GeWuYou.GFramework.Game`.

- `YamlConfigLoader`, `IReadOnlyFileProvider` / `PhysicalFileProvider`, `GameConfigBootstrap`, and `GameConfigModule` (`GFramework.Game.Yaml.Config`)
- `YamlConfigSchemaValidator` with cross-table reference validation
- `ContentCatalogLoader` for multi-pack YAML content patching (`GFramework.Game.Yaml.Content`)

Install only when your game loads YAML tables or YAML content packs; JSON-only projects can depend solely on `GeWuYou.GFramework.Game` without pulling `YamlDotNet`. For Godot `res://`/`user://` loading, add `GeWuYou.GFramework.Godot.Yaml`.

[Config System Manual](https://gewuyou.github.io/GFramework/game/config-system.html) · [Content Packs Guide](https://gewuyou.github.io/GFramework/game/content-packs.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Game.Yaml
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Game.Config;
using GFramework.Game.Yaml.Config;

var registry = new ConfigRegistry();
var loader = new YamlConfigLoader("config")
    .RegisterTable<string, ItemConfig>("items", "items", item => item.Id);
await loader.LoadAsync(registry);

public sealed class ItemConfig
{
    public string Id { get; init; } = string.Empty;
}
```
