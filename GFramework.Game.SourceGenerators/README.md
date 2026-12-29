# GeWuYou.GFramework.Game.SourceGenerators

[简体中文](#简体中文) · [English](#english)

## 简体中文

提供两类编译期 Roslyn 增量源代码生成器（零反射，兼容 NativeAOT）：

- **Schema 配置生成器**：将 `schemas/` 目录下的 JSON Schema 生成为强类型配置模型、只读配置表与一键注册方法 `RegisterAllGeneratedConfigTables`，运行时配合 `GeWuYou.GFramework.Game` 与 `GeWuYou.GFramework.Game.Yaml`（或 `GeWuYou.GFramework.Godot.Yaml`）加载校验。
- **设置数据生成器（`[GenerateSettingsData]` / `[SettingsIgnore]`）**：为实现 `ISettingsData` 的 `partial` 设置类生成零反射递归深拷贝 `Clone()`、`CopyFrom(T)`、`LoadFrom(ISettingsData)`、`Reset()`、`ICloneable` 实现以及可选 `Version` / `LastModified` 成员，并通过编译期诊断 `GF_SettingsData_001`–`GF_SettingsData_006` 拦截非 `partial` 类、未实现接口、缺少无参构造器、非 `partial` 外层容器、不可深拷贝的可变引用属性与未配 `[SetsRequiredMembers]` 的 `required` 成员。

[Schema 配置生成器参考](https://gewuyou.github.io/GFramework/zh-CN/source-generators/schema-config-generator.html) · [配置系统手册](https://gewuyou.github.io/GFramework/zh-CN/game/config-system.html) · [设置数据生成指南](https://gewuyou.github.io/GFramework/zh-CN/godot/setting.html#settings-sourcegen)

## English

Provides two NativeAOT-safe, zero-reflection compile-time Roslyn incremental source generators:

- **Schema Config Generator**: Turns JSON Schemas under `schemas/` into strongly typed config models, read-only tables, and `RegisterAllGeneratedConfigTables` helpers (loaded at runtime with `GeWuYou.GFramework.Game` and `GeWuYou.GFramework.Game.Yaml` or `GeWuYou.GFramework.Godot.Yaml`).
- **Settings Data Generator (`[GenerateSettingsData]` / `[SettingsIgnore]`)**: Emits zero-reflection recursive deep-copy `Clone()`, `CopyFrom(T)`, `LoadFrom(ISettingsData)`, `Reset()`, `ICloneable` wiring, and optional `Version` / `LastModified` members for `partial` `ISettingsData` classes, guarded by compile-time diagnostics `GF_SettingsData_001`–`GF_SettingsData_006` (non-partial class, missing `ISettingsData`, missing parameterless constructor, non-partial containing type, unsupported mutable reference/struct property, and `required` members without `[SetsRequiredMembers]`).

[Schema Config Generator Reference](https://gewuyou.github.io/GFramework/source-generators/schema-config-generator.html) · [Config System Manual](https://gewuyou.github.io/GFramework/game/config-system.html) · [Settings Generation Guide](https://gewuyou.github.io/GFramework/godot/setting.html#settings-sourcegen)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Game.SourceGenerators
```

## 最小示例 · Minimal Examples

```csharp
using GFramework.Game.Config;
using GFramework.Game.Config.Generated;
using GFramework.Game.Yaml.Config;

// Include schemas in your .csproj: <AdditionalFiles Include="schemas\**\*.schema.json" />
var registry = new ConfigRegistry();
var loader = new YamlConfigLoader("config")
    .RegisterAllGeneratedConfigTables();
await loader.LoadAsync(registry);
```

```csharp
using System.Collections.Generic;
using GFramework.Game.Abstractions.Setting;
using GFramework.Game.SourceGenerators.Abstractions;

[GenerateSettingsData(Version = 2)]
public sealed partial class AudioProfileSettings : ISettingsData
{
    public float MasterVolume { get; set; } = 0.85f;
    public List<string> Tags { get; set; } = new() { "default" };

    [SettingsIgnore]
    public string TransientNote { get; set; } = string.Empty;
}
```
