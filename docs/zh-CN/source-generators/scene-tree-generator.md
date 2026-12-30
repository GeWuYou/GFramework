---
title: "场景树访问器生成器"
description: "通过 [SceneTree] 解析 .tscn 场景并生成强类型懒缓存 Nodes 属性访问器。"
packages:
  - "GeWuYou.GFramework.Godot.SourceGenerators"
  - "GeWuYou.GFramework.Godot"
host: "godot-4.8"
key_apis:
  - "SceneTreeAttribute"
  - "SceneTreeGenerator"
difficulty: "beginner"
---

# 场景树访问器生成器 {#overview}

场景树访问器生成器在编译期解析与脚本关联的 Godot 4 `.tscn` 场景文件，为标注了 `[SceneTree]` 的顶层 `partial` `Godot.Node` 类生成强类型、带 `GodotObject.IsInstanceValid` 守卫的懒缓存 `Nodes` 属性容器。默认仅映射场景中开启了 `unique_name_in_owner = true`（`%UniqueName`）的节点，可按需同时包含直接子节点。

## 安装与配置 {#install}

在 Godot C# 项目中安装 `GeWuYou.GFramework.Godot.SourceGenerators`，并将需要生成的 `.tscn` 文件加入 `AdditionalFiles`：

```xml
<ItemGroup>
  <AdditionalFiles Include="ui\main_menu.tscn" />
</ItemGroup>
```

## 用法 {#usage}

```csharp
using GFramework.Godot.SourceGenerators.Abstractions;
using Godot;

namespace MyGame.UI;

[SceneTree]
public sealed partial class MainMenu : Control
{
    public override void _Ready()
    {
        Nodes.TitleLabel.Text = "Ready";
        Nodes.PlayButton.Pressed += OnPlayPressed;
    }

    private void OnPlayPressed() { /* ... */ }
}
```

### 场景匹配规则 {#scene-matching}

1. 若显式传入路径（如 `[SceneTree("res://ui/main_menu.tscn")]` 或 `[SceneTree("main_menu.tscn")]`），按路径后缀或文件名匹配。
2. 否则优先匹配根节点 `script` 指向当前 C# 源文件的 `.tscn`。
3. 若未找到根节点脚本匹配，再按同目录同名或蛇形文件名（`MainMenu` → `main_menu.tscn`）匹配。

### 类型推导与可见性 {#type-resolution}

- 当节点挂载了项目内的 C# 脚本时，生成器自动将其属性解析为该 C# 脚本类型（父场景对实例化子场景节点的脚本覆盖优先生效）。
- 外部实例化子场景（`instance=ExtResource(...)`）会自动跟随 `AdditionalFiles` 中的目标 `.tscn`（支持链式继承场景并内置环路保护），推导其根节点 C# 脚本或内置 Godot 节点类型，无需手写强转；仅在目标子场景缺失或存在歧义时回退为 `global::Godot.Node`。
- 普通内置节点映射为对应的 `global::Godot.<Type>`。
- 在 `sealed` 类上生成的 `Nodes` 与 `SceneTreeNodes` 自动使用 `private` 可见性，避免触发 `CS0628`；在非密封类上使用 `protected` 供派生类访问。

## 特性参数 {#options}

命名空间：`GFramework.Godot.SourceGenerators.Abstractions`

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SceneTreeAttribute()` | 构造函数 | — | 自动匹配对应的 `.tscn` 场景。 |
| `SceneTreeAttribute(string scenePath)` | `string` | — | 显式指定 `.tscn` 场景路径或文件名。 |
| `UniqueNamesOnly` | `bool` | `true` | `true` 仅生成 `%UniqueName` 节点；`false` 额外包含直接子节点。 |

## 诊断规则 {#diagnostics}

| 诊断 ID | 级别 | 原因 | 修复方式 |
| --- | --- | --- | --- |
| `GF_Common_001` | Error | 目标类未声明为 `partial` | 添加 `partial` 修饰符 |
| `GF_Common_002` | Error | 类中已存在同名 `Nodes` 或 `SceneTreeNodes` 成员 | 重命名冲突成员 |
| `GF_GodotSceneTree_001` | Error | 在嵌套类中使用 `[SceneTree]` | 将类移至顶层命名空间 |
| `GF_GodotSceneTree_002` | Error | 目标类未继承自 `Godot.Node` | 继承 `Godot.Node` 或其派生类 |
| `GF_GodotSceneTree_003` | Error | 未在 `AdditionalFiles` 中找到匹配的 `.tscn` 文件 | 将 `.tscn` 加入 `AdditionalFiles` 或显式传入路径 |
| `GF_GodotSceneTree_004` | Error | 匹配到多个候选 `.tscn` 文件 | 在 `[SceneTree("...")]` 中提供更精确的相对路径 |
| `GF_GodotSceneTree_005` | Warning | 多个节点名称归一化为同一标识符，已追加稳定数字后缀 | 重命名节点以避免歧义 |

## 相关文档 {#related}

- [节点查找生成器](./get-node-generator.md)
- [节点信号绑定生成器](./bind-node-signal-generator.md)
- [源码生成器概览](./index.md)
