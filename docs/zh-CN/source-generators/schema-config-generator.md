---
title: "Schema 配置生成器"
description: "从 JSON Schema 生成强类型 C# 配置模型、查询表、绑定扩展与项目配置目录。"
packages:
  - "GeWuYou.GFramework.Game.SourceGenerators"
  - "GeWuYou.GFramework.Game"
host: "any-dotnet-or-godot"
key_apis:
  - "GeneratedConfigCatalog"
  - "GeneratedConfigRegistrationOptions"
  - "GeneratedConfigRegistrationExtensions.RegisterAllGeneratedConfigTables"
  - "YamlConfigLoader"
difficulty: "intermediate"
---

# Schema 配置生成器 {#overview}

Schema 配置生成器在编译期将游戏项目中的 `*.schema.json` 文件转换为强类型 C# 配置模型、主键查询表包装器、可选二级精确索引、`YamlConfigLoader` 注册扩展以及项目级 `GeneratedConfigCatalog`。

该生成器与运行时 `YamlConfigLoader` 以及 VS Code 配置工具共享同一套受控 JSON Schema 子集，确保不受支持的 Schema 形状在编译期即刻失败，避免工具链、生成代码与运行时之间发生语义漂移。

## 安装与 MSBuild 输入 {#inputs}

在消费项目中安装与 `GeWuYou.GFramework.Game` 版本一致的 `GeWuYou.GFramework.Game.SourceGenerators`：

```bash
dotnet add package GeWuYou.GFramework.Game
dotnet add package GeWuYou.GFramework.Game.SourceGenerators
```

包的 `.targets` 文件会自动将 `$(GFrameworkConfigSchemaDirectory)/**/*.schema.json`（默认目录为 `schemas`）加入 `AdditionalFiles`。如需更换目录，可在 `.csproj` 中覆盖属性：

```xml
<PropertyGroup>
  <GFrameworkConfigSchemaDirectory>assets/config-schemas</GFrameworkConfigSchemaDirectory>
</PropertyGroup>
```

::: info 项目引用方式
如果通过 `<ProjectReference OutputItemType="Analyzer" ReferenceOutputAssembly="false" />` 而非 NuGet 引用生成器，请在消费项目的 `.csproj` 中显式声明 `<AdditionalFiles Include="schemas\**\*.schema.json" />`。
:::

## Schema 示例 {#example}

创建 `schemas/monster.schema.json`：

```json
{
  "type": "object",
  "title": "Monster Config",
  "description": "怪物的战斗属性与生成元数据。",
  "x-gframework-config-path": "monsters",
  "additionalProperties": false,
  "required": ["id", "name", "faction", "hp"],
  "properties": {
    "id": {
      "type": "integer",
      "minimum": 1
    },
    "name": {
      "type": "string",
      "minLength": 1
    },
    "faction": {
      "type": "string",
      "enum": ["undead", "beast", "construct"],
      "x-gframework-index": true
    },
    "hp": {
      "type": "integer",
      "minimum": 1,
      "default": 100
    },
    "drop_table_id": {
      "type": "string",
      "x-gframework-ref-table": "drop_table"
    }
  }
}
```

## 生成产物 {#generated-output}

所有生成类型都位于 `namespace GFramework.Game.Config.Generated`：

| 生成文件 | 主要类型 | 用途 |
| --- | --- | --- |
| `<Entity>Config.g.cs` | `MonsterConfig` | 强类型 CLR 配置模型（嵌套对象生成 `<Property>Config`，必填标量保持非空，约束写入 XML 文档注释） |
| `<Entity>Table.g.cs` | `MonsterTable` | 主键配置表包装器，提供 `Get`、`TryGet`、`All` 及 `x-gframework-index: true` 字段的只读查询索引 |
| `<Entity>ConfigBindings.g.cs` | `MonsterConfigBindings` | 表元数据（`ConfigDomain`、`TableName`、`ConfigRelativePath`、`SchemaRelativePath`）及 `YamlConfigLoader` 的 `RegisterMonsterTable(...)` 扩展 |
| `GeneratedConfigCatalog.g.cs` | `GeneratedConfigCatalog`、`GeneratedConfigRegistrationOptions`、`GeneratedConfigRegistrationExtensions` | 项目级配置表目录与一行式 `loader.RegisterAllGeneratedConfigTables(...)` 启动注册入口 |

### 启动注册示例 {#bootstrap}

```csharp
using GFramework.Game.Config;
using GFramework.Game.Config.Generated;

var loader = new YamlConfigLoader(configRootPath)
    .RegisterAllGeneratedConfigTables();

await loader.LoadAllAsync(cancellationToken);

// 可选：按配置域过滤或指定自定义主键比较器
var subsetLoader = new YamlConfigLoader(configRootPath)
    .RegisterAllGeneratedConfigTables(new GeneratedConfigRegistrationOptions
    {
        IncludedConfigDomains = ["monster"],
        MonsterComparer = EqualityComparer<int>.Default,
    });
```

## GFramework 扩展元数据 {#custom-metadata}

| 扩展关键字 | 位置 | 取值类型 | 说明 |
| --- | --- | --- | --- |
| `x-gframework-config-path` | 根 Schema 对象 | 相对目录路径字符串 | 覆盖相对于配置根目录的 YAML 文件夹路径（默认使用 Schema 文件基名）。 |
| `x-gframework-index` | 顶层必填非主键标量字段 | `true` / `false` | 在 `<Entity>Table` 上生成只读精确匹配查询索引；不可用于 `id`、可选字段、嵌套对象、数组或外键字段。 |
| `x-gframework-ref-table` | 标量字段 | 目标表名字符串 | 声明并校验跨表外键引用关系。 |

## Schema 关键字 {#keywords}

| 分类 | 支持的关键字 | CLR 与生成行为 |
| --- | --- | --- |
| 类型 | `integer`（`int`/`int?`）、`number`（`double`/`double?`）、`boolean`（`bool`/`bool?`）、`string`（`string`/`string?`）、`object`、`array` | 根对象必填 `id` 仅支持 `integer` 或 `string`。 |
| 值约束 | `default`、`enum`、`const`、`not` | 映射默认值初始化器并将约束写入生成文档。 |
| 数值 | `minimum`、`maximum`、`exclusiveMinimum`、`exclusiveMaximum`、`multipleOf` | 保留在 XML 文档中并由运行时/工具链校验器执行。 |
| 字符串 | `minLength`、`maxLength`、`pattern`、`format` | 支持的 `format` 值：`date`、`date-time`、`duration`、`email`、`time`、`uri`、`uuid`。 |
| 数组 | 单一对象值 `items`、`minItems`、`maxItems`、`uniqueItems`、`contains`、`minContains`、`maxContains` | 拒绝元组/开放数组关键字（`prefixItems`、`additionalItems`、`unevaluatedItems`）。 |
| 对象 | `properties`、`required`、`additionalProperties: false`、`minProperties`、`maxProperties`、`dependentRequired`、`dependentSchemas` | 对象字段集闭合；拒绝非 `false` 的 `additionalProperties` 以及 `patternProperties`、`propertyNames`、`unevaluatedProperties`。 |
| 组合与条件 | `allOf`、面向对象的 `if` / `then` / `else` | 拒绝 `oneOf` 和 `anyOf`，确保生成的 CLR 类型形状确定。 |

::: warning 标识符归一化冲突
Schema 属性键会归一化为 PascalCase C# 标识符（例如 `max_hp` → `MaxHp`）。若同一对象下存在两个归一化后同名的键（如 `max_hp` 与 `maxHp`），编译器会报告 `GF_ConfigSchema_014`。
:::

## 诊断规则 {#diagnostics}

| 诊断 ID | 级别 | 原因 |
| --- | --- | --- |
| `GF_ConfigSchema_001` | Error | Schema 文件无法读取或包含非法 JSON 语法 |
| `GF_ConfigSchema_002` | Error | 根 Schema 不是 `"type": "object"` 或缺少 `"properties"` |
| `GF_ConfigSchema_003` | Error | 根 Schema 未声明必填的 `id` 属性 |
| `GF_ConfigSchema_004` | Error | 属性使用了不支持或缺失的 `type`（或非法的 `object-ref`） |
| `GF_ConfigSchema_005` | Error | 根 `id` 属性类型不是 `integer` 或 `string` |
| `GF_ConfigSchema_006` | Error | Schema 文件名或属性键无法转换为合法的 C# 标识符 |
| `GF_ConfigSchema_007` | Error | `x-gframework-config-path` 元数据无效 |
| `GF_ConfigSchema_008` | Error | `x-gframework-index` 元数据无效或标注在不允许建立索引的字段上 |
| `GF_ConfigSchema_009` | Error | 字符串 `format` 元数据无效或不在受支持格式列表中 |
| `GF_ConfigSchema_010` | Error | `dependentRequired` 元数据无效 |
| `GF_ConfigSchema_011` | Error | `dependentSchemas` 元数据无效 |
| `GF_ConfigSchema_012` | Error | `allOf` 元数据无效 |
| `GF_ConfigSchema_013` | Error | `if` / `then` / `else` 条件 Schema 元数据无效 |
| `GF_ConfigSchema_014` | Error | 同级 Schema 属性键在标识符归一化后发生重名冲突 |
| `GF_ConfigSchema_015` | Error | 使用了不支持的组合关键字（`oneOf` 或 `anyOf`） |
| `GF_ConfigSchema_016` | Error | 使用了不支持的开放对象关键字（`additionalProperties != false`、`patternProperties`、`propertyNames`、`unevaluatedProperties`） |
| `GF_ConfigSchema_017` | Error | 使用了不支持的数组形状关键字（`prefixItems`、`additionalItems`、`unevaluatedItems`） |

## 相关文档 {#related}

- [类型化游戏配置](../game/config-system.md)
- [VS Code 配置工具](../game/config-tool.md)
- [DLC 与资料型模组](../game/content-packs.md)
