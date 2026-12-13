---
title: "VS Code configuration tool"
description: "Browse configuration domains, edit schema-backed forms, batch-update scalars, and validate GFramework YAML tables in VS Code."
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.SourceGenerators"]
host: "VS Code"
key_apis: ["x-gframework-config-path", "YamlConfigLoader", "ConfigRegistry"]
difficulty: "beginner"
---

# VS Code configuration tool {#overview}

The official **GFramework Config Tool** VS Code extension gives designers and developers a schema-aware explorer, form editor, batch scalar editor, and live diagnostic view directly on top of your `schemas/` and `config/` directories.

Install the extension from the [Visual Studio Marketplace (GeWuYou.gframework-config-tool)](https://marketplace.visualstudio.com/items?itemName=GeWuYou.gframework-config-tool).

## Workspace directory requirements

Open the project root folder that contains both `config/` and `schemas/` as the VS Code workspace root (or as a workspace folder in a multi-root workspace):

```text
your-game-root/
├── schemas/
│   ├── gameplay.schema.json
│   └── potion.schema.json
└── config/
    ├── gameplay/
    │   └── default.yaml
    └── potion/
        └── strength.yaml
```

Each `*.schema.json` file under `schemas/` declares its target record directory via `x-gframework-config-path` (for example, `config/gameplay`). The extension discovers domains automatically from that pairing.

## Editing workflows

| Workflow | Best for | Behavior |
| --- | --- | --- |
| Domain tree navigation | Inspecting all tables and records | Lists every discovered schema domain, its YAML records, and quick links to open the underlying `.schema.json` |
| Schema-backed form editing | Everyday balance tuning | Renders typed form inputs derived from the JSON Schema for supported fields, reducing YAML syntax mistakes |
| Direct YAML editing | Deeply nested objects or complex structures | Opens the raw `.yaml` file directly in VS Code when editing nested values not presented in the form |
| Batch scalar editing | Tuning many records at once | Edits top-level scalar fields or scalar arrays across multiple records within a single configuration domain |

## Validation workflow

1. Open a configuration domain from the extension tree and verify field rules by inspecting its linked JSON Schema.
2. Edit single records via the form or raw YAML, or run a batch update for top-level scalars and scalar arrays within one domain.
3. Save changes and review editor diagnostics for field constraints (types, bounds, required properties) and cross-table references.
4. Run your project's `YamlConfigLoader` / `GameConfigBootstrap` startup flow (or automated config tests) to verify runtime loading end to end.

::: tip Keep editor diagnostics and runtime validation aligned
Always declare `"additionalProperties": false` on schema objects and avoid unsupported dynamic map patterns. Both the VS Code extension and `YamlConfigLoader` validate against the same shared schema subset.
:::

## Next steps

<NextStepCards :columns="2" :items='[
  {"title": "Typed game configuration", "description": "Set up schemas, source generation, runtime loading, and hot reload.", "href": "/game/config-system", "badge": "Runtime"},
  {"title": "Schema config generator reference", "description": "Inspect supported JSON Schema keywords and generator diagnostics.", "href": "/source-generators/schema-config-generator", "badge": "Reference"}
]' />
