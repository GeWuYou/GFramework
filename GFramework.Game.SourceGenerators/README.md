# GeWuYou.GFramework.Game.SourceGenerators

[简体中文](#简体中文) · [English](#english)

## 简体中文

在编译期将 `schemas/` 目录下的 JSON Schema 生成为强类型配置模型、只读配置表与一键注册方法 `RegisterAllGeneratedConfigTables`，避免手写配表解析代码或运行时拼错字段名。

本包负责编译期代码生成，运行时配合 `GeWuYou.GFramework.Game` 与 `GeWuYou.GFramework.Game.Yaml`（或 Godot 端的 `GeWuYou.GFramework.Godot.Yaml`）加载并校验配置数据。

[Schema 配置生成器参考](https://gewuyou.github.io/GFramework/zh-CN/source-generators/schema-config-generator.html) · [配置系统手册](https://gewuyou.github.io/GFramework/zh-CN/game/config-system.html)

## English

Compile-time Roslyn source generator that turns JSON Schemas under `schemas/` into strongly typed config models, read-only tables, and `RegisterAllGeneratedConfigTables` registration helpers.

Generates types at build time while `GeWuYou.GFramework.Game` and `GeWuYou.GFramework.Game.Yaml` (or `GeWuYou.GFramework.Godot.Yaml` in Godot projects) handle runtime loading and validation.

[Schema Config Generator Reference](https://gewuyou.github.io/GFramework/source-generators/schema-config-generator.html) · [Config System Manual](https://gewuyou.github.io/GFramework/game/config-system.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Game.SourceGenerators
```

## 最小示例 · Minimal Example

```csharp
using GFramework.Game.Config;
using GFramework.Game.Config.Generated;

// Include schemas in your .csproj: <AdditionalFiles Include="schemas\**\*.schema.json" />
var registry = new ConfigRegistry();
var loader = new YamlConfigLoader("config")
    .RegisterAllGeneratedConfigTables();
await loader.LoadAsync(registry);
```
