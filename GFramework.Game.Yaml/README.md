# GeWuYou.GFramework.Game.Yaml

Optional YAML configuration loading, JSON Schema validation, hot reload, and YAML content-pack loading for `GeWuYou.GFramework.Game`.

## Included Capabilities

- `YamlConfigLoader`, `GameConfigBootstrap`, and `GameConfigModule` (`GFramework.Game.Config`)
- `YamlConfigSchemaValidator` and cross-table reference validation
- `ContentCatalogLoader` for multi-pack YAML content patching (`GFramework.Game.Content`)

Install this package when your project loads YAML tables or YAML content packs; projects that rely purely on JSON or embedded rules can depend solely on `GeWuYou.GFramework.Game` without pulling `YamlDotNet`.
