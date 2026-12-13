---
title: "VS Code 配置工具"
description: "在 VS Code 中浏览配置域、用 Schema 表单编辑记录、批量修改顶层标量并实时校验 GFramework YAML 配置表。"
packages: ["GeWuYou.GFramework.Game", "GeWuYou.GFramework.Game.SourceGenerators"]
host: "VS Code"
key_apis: ["x-gframework-config-path", "YamlConfigLoader", "ConfigRegistry"]
difficulty: "beginner"
---

# VS Code 配置工具 {#overview}

官方扩展 **GFramework Config Tool** 直接基于项目的 `schemas/` 与 `config/` 目录，为策划与开发者提供配置域树、Schema 驱动表单、标量批量编辑以及字段与引用诊断视图。

通过 [Visual Studio Marketplace（GeWuYou.gframework-config-tool）](https://marketplace.visualstudio.com/items?itemName=GeWuYou.gframework-config-tool) 安装扩展。

## 工作区目录要求

在 VS Code 中打开同时包含 `config/` 与 `schemas/` 的项目根目录（或在多根工作区中包含该目录）：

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

`schemas/` 下的每个 `*.schema.json` 通过 `x-gframework-config-path` 声明对应记录目录（例如 `config/gameplay`），扩展会自动依据该配对发现全部配置域。

## 编辑工作流

| 工作流 | 适用场景 | 行为说明 |
| --- | --- | --- |
| 配置树浏览 | 查阅全表与定位记录 | 列出已发现的配置域、域内全部 YAML 记录，并可一键打开对应的 `.schema.json` |
| Schema 表单编辑 | 日常数值调优 | 依据 JSON Schema 为受支持字段渲染类型化表单控件，减少手工编辑 YAML 的格式错误 |
| 直接编辑 YAML | 深层嵌套对象或复杂结构 | 表单未呈现的嵌套值可直接打开原始 `.yaml` 文件编辑 |
| 批量标量编辑 | 跨多条记录统一调参 | 面向同一配置域内的多条记录，批量修改顶层标量字段或标量数组字段 |

## 校验流程

1. 从配置树打开目标配置域，必要时打开对应 JSON Schema 核对字段约束。
2. 通过表单或原始 YAML 修改单条记录，或在单一配置域内执行顶层标量/标量数组批量编辑。
3. 保存文件后，检查诊断面板中的字段类型、数值范围、必填项及跨表引用提示。
4. 运行项目的 `YamlConfigLoader` / `GameConfigBootstrap` 加载流程（或自动化配置测试），完成运行时端到端验收。

::: tip 保持编辑器与运行时校验语义一致
请始终在 Schema 对象上显式设置 `"additionalProperties": false`，并避免无类型动态字典。VS Code 扩展与 `YamlConfigLoader` 共用同一套受支持的 Schema 约束子集。
:::

## 下一步

<NextStepCards :columns="2" :items='[
  {"title": "类型化游戏配置", "description": "了解运行时目录约定、源码生成、加载流程与开发期热重载。", "href": "/game/config-system", "badge": "运行时"},
  {"title": "配置生成参考", "description": "查阅支持的 JSON Schema 关键字与生成器诊断代码。", "href": "/source-generators/schema-config-generator", "badge": "参考"}
]' />
