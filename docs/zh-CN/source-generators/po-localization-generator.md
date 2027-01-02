---
title: "PO 本地化生成器"
description: "从 gettext .po 翻译目录在编译期生成强类型 LocalizationKeys 常量与参数个数受检的 TypedLocalizationAccessor。"
packages:
  - "GeWuYou.GFramework.Godot.SourceGenerators"
  - "GeWuYou.GFramework.Godot"
host: "godot-4.8"
key_apis:
  - "GFramework.Godot.Generated.LocalizationKeys"
  - "GFramework.Godot.Generated.TypedLocalizationAccessor"
  - "GodotLocalizationServiceGeneratedExtensions.Typed"
difficulty: "beginner"
---

# PO 本地化生成器 {#overview}

PO 本地化生成器在编译期解析消费项目通过 `AdditionalFiles` 提供的 gettext `.po` 翻译目录，生成按点号前缀分组的 `LocalizationKeys` 常量；当项目引用 `GeWuYou.GFramework.Godot` 时，还会同时生成绑定到 `GodotLocalizationService` 的 `TypedLocalizationAccessor`，将键名拼写与复合格式化占位符（`{0}`、`{1:F1}`）的参数个数校验前移到编译期。

## 安装与配置 {#install}

在 Godot C# 项目中安装 `GeWuYou.GFramework.Godot.SourceGenerators`，并将 `.po` 文件注册为 `AdditionalFiles`：

```xml
<ItemGroup>
  <AdditionalFiles Include="localization\**\*.po" />
</ItemGroup>
```

可选 MSBuild 属性（已由包内 `.targets` 暴露为 `CompilerVisibleProperty`）：

| MSBuild 属性 | 默认值 | 用途 |
| --- | --- | --- |
| `GFrameworkLocalizationNamespace` | `GFramework.Godot.Generated` | 指定生成类型所在命名空间。 |
| `GFrameworkLocalizationDefaultLocale` | 优先读取 `project.godot` 的 `locale/fallback`，否则按字母序取首个 locale | 指定校验占位符参数个数的基准语言。 |

## 用法 {#usage}

假设项目包含 `localization/zh_CN/ui.po` 与 `localization/en/ui.po`：

```po
msgid ""
msgstr ""
"Language: zh_CN\n"

msgid "menu.play"
msgstr "开始游戏"

msgid "hud.wave_status"
msgstr "第 {0} 波 · 剩余 {1} 敌军"
```

在 C# 代码中通过 `LocalizationKeys` 或 `service.Typed()` 调用：

```csharp
using GFramework.Godot.Generated;
using GFramework.Godot.Localization;

var service = new GodotLocalizationService();
var typed = service.Typed();

string playLabel = typed.Menu.Play();
string waveText = typed.Hud.WaveStatus(3, 12);
string rawKey = LocalizationKeys.Hud.WaveStatus;
```

## 生成输出 {#generated-output}

- `LocalizationArityAttribute.g.cs`（通过 `RegisterPostInitializationOutput` 注入）：在 `GFramework.Godot.Generated` 命名空间生成零运行时依赖的 `internal sealed class LocalizationArityAttribute(int arity)`。
- `GFramework_Godot_Generated_LocalizationKeys.g.cs`：按首个 `.` 前缀生成 `LocalizationKeys.<Group>.<Key>` 常量（无前缀键归入 `General`），并为每个常量标注 `[LocalizationArity(N)]`（记录参考语言中复合格式占位符的最大索引 + 1，支持 `{0:N1}`、`{1,-5}` 并忽略转义花括号 <code v-pre>{{</code> / <code v-pre>}}</code>，无占位符为 `0`），供 `GF_Godot_008` 在编译期校验格式化实参数量。
- `GFramework_Godot_Generated_LocalizationAccessor.g.cs`（当编译包含 `ILocalizationService` 时）：生成 `service.Typed()` 扩展方法与零分配 `readonly struct` 分组访问器。占位符数量为 `0..8` 时生成定长参数重载；超过 8 个占位符时回退为 `params object?[] args`。

## 诊断规则 {#diagnostics}

| 诊断 ID | 级别 | 原因 | 修复方式 |
| --- | --- | --- | --- |
| `GF_GodotL10n_001` | Warning | 同一 locale 目录下重复声明了相同的 `msgid` | 移除重复词条 |
| `GF_GodotL10n_002` | Warning | 某翻译键在部分 locale 中缺失 | 在缺失语言的 `.po` 文件中补齐对应 `msgid` |
| `GF_GodotL10n_003` | Warning | 同一键在不同 locale 间的复合格式占位符数量不一致 | 统一各语言模板中的 `{0}`..`{N}` 占位符数量 |
| `GF_GodotL10n_004` | Warning | 多个键归一化为同一 C# 标识符，已追加稳定数字后缀 | 如需更清晰的成员名，可调整键命名避免冲突 |
| `GF_GodotL10n_005` | Warning | 译文中存在未闭合或非法的复合格式占位符（如 `{0`、`{0,abc}`、`{0foo}`） | 修正花括号或使用双花括号（<code v-pre>{{</code> / <code v-pre>}}</code>）转义字面花括号 |

## 相关文档 {#related}

- [应用 Godot 设置与本地化](../godot/setting.md)
- [Godot 项目元数据生成器](./godot-project-generator.md)
- [源码生成器概览](./index.md)
