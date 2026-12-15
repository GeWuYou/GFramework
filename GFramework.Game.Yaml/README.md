# Game.Yaml

[简体中文](#简体中文) · [English](#english)

## 简体中文

为 `GeWuYou.GFramework.Game` 提供可选的 YAML 配置加载、JSON Schema 校验、热重载与多内容包 YAML 补丁加载能力。仅当项目需要读取 YAML 配置表或 YAML 内容包时安装本包；纯 JSON 或代码内置规则项目可直接只引用 `GeWuYou.GFramework.Game`，无需引入 `YamlDotNet`。

- `YamlConfigLoader`、`GameConfigBootstrap` 与 `GameConfigModule`（命名空间 `GFramework.Game.Config`）
- `YamlConfigSchemaValidator` 与跨表引用校验
- `ContentCatalogLoader` 多包 YAML 内容补丁加载（命名空间 `GFramework.Game.Content`）

[内容包与 YAML 指南](https://gewuyou.github.io/GFramework/zh-CN/game/content-packs) · [v3.0.0 迁移指南](https://gewuyou.github.io/GFramework/zh-CN/guides/migration-v3) · [仓库中文文档](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/game/content-packs.md)

## English

Optional YAML configuration loading, JSON Schema validation, hot reload, and multi-pack YAML content patching for `GeWuYou.GFramework.Game`. Install this package only when your project loads YAML tables or YAML content packs; projects that rely purely on JSON or embedded rules can depend solely on `GeWuYou.GFramework.Game` without pulling `YamlDotNet`.

- `YamlConfigLoader`, `GameConfigBootstrap`, and `GameConfigModule` (`GFramework.Game.Config`)
- `YamlConfigSchemaValidator` and cross-table reference validation
- `ContentCatalogLoader` for multi-pack YAML content patching (`GFramework.Game.Content`)

[Content packs & YAML guide](https://gewuyou.github.io/GFramework/game/content-packs) · [v3.0.0 Migration Guide](https://gewuyou.github.io/GFramework/guides/migration-v3)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Game.Yaml
```

[查看 v3.0.0 迁移说明](https://github.com/GeWuYou/GFramework/blob/main/docs/zh-CN/guides/migration-v3.md)。
