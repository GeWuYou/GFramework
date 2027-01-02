---
title: "Godot 项目元数据生成器"
description: "从 project.godot 生成强类型 C# AutoLoads 访问器与 InputActions 常量。"
doc_type: "reference"
packages:
  - "GeWuYou.GFramework.Godot.SourceGenerators"
  - "GeWuYou.GFramework.Godot"
host: "godot-4.8"
key_apis:
  - "AutoLoadAttribute"
  - "GFramework.Godot.Generated.AutoLoads"
  - "GFramework.Godot.Generated.InputActions"
difficulty: "beginner"
---

# Godot 项目元数据生成器 {#overview}

Godot 项目元数据生成器在编译期解析 Godot 工程的 `project.godot`（以及可选的 `AudioBusLayout` `.tres` 资源），为 `[autoload]` 单例、`[input]` 动作名、`[layer_names]` 图层编号/位掩码与音频总线名生成强类型 C# 入口，避免查找 AutoLoad、物理层、音频总线或绑定 `InputMap` 动作时因字符串拼写错误在运行时失败。

## 安装与 MSBuild 配置 {#install}

在 Godot C# 项目（`net10.0`）中安装生成器包：

```bash
dotnet add package GeWuYou.GFramework.Godot.SourceGenerators
```

默认情况下，包的 `.targets` 文件会自动将项目根目录下的 `project.godot` 注册为 `AdditionalFiles`，并在你已显式声明时自动去重。

| MSBuild 属性 | 默认值 | 用途 |
| --- | --- | --- |
| `GFrameworkAutoIncludeGodotProjectFile` | `true` | 设为 `false` 可关闭自动注入，改为手动管理 `AdditionalFiles`。 |
| `GFrameworkGodotProjectFile` | `project.godot` | 相对于 `.csproj` 目录的 `project.godot` 路径；文件名本身必须保持为 `project.godot`。 |
| `GFrameworkPrimaryThemeFile` | *（未设置）* | 显式指定主 `Theme` `.tres` 资源（支持 `res://...`、项目相对路径或绝对路径），优先级高于 `project.godot` 的 `[gui] theme/custom`，命中时可消除多主题 `GF_GodotTheme_004` 歧义告警。 |
| `GFrameworkAutoIncludeGodotShaders` | `false` | 按需启用 `**/*.gdshader` 收集（可通过 `GFrameworkGodotShadersGlob` 定制）以生成 `ShaderParams`。显式 `<AdditionalFiles Include="**/*.gdshader" />` 始终生效。 |
| `GFrameworkAutoIncludeGodotAudioManifests` | `false` | 按需启用 `**/*audio_manifest*.json` 收集（可通过 `GFrameworkGodotAudioManifestsGlob` 定制）以生成 `AudioCues`。显式 `<AdditionalFiles>` 始终生效。 |

当 `.csproj` 位于子目录时（或采用项目引用而非 NuGet 时）：

```xml
<PropertyGroup>
  <GFrameworkGodotProjectFile>..\project.godot</GFrameworkGodotProjectFile>
</PropertyGroup>
```

或改为手动声明 `AdditionalFiles`：

```xml
<PropertyGroup>
  <GFrameworkAutoIncludeGodotProjectFile>false</GFrameworkAutoIncludeGodotProjectFile>
</PropertyGroup>
<ItemGroup>
  <AdditionalFiles Include="project.godot" />
</ItemGroup>
```

## 改造前后对比 {#before-after}

**改造前**（手写输入动作字符串在项目设置改名后静默失效，且在 `GodotStrict` 下会触发 `GF_Godot_002`）：

```csharp
using Godot;

namespace MyGame.Gameplay;

public partial class ManualInputWorld : Node2D
{
    public override void _Process(double delta)
    {
        var direction = Input.GetVector("demo_left", "demo_right", "demo_up", "demo_down");
        Position += direction * (float)(200.0 * delta);
    }
}
```

**改造后**（直接引用由 `Samples/GodotIntegration/project.godot` 编译期生成的 `InputActions`，来自 `Samples/GodotIntegration/DemoWorld.cs`）：

<<< ../../../Samples/GodotIntegration/DemoWorld.cs#dogfood-input-actions{csharp}

## `project.godot` 输入与 `[AutoLoad]` 映射 {#usage}

假设 `project.godot` 包含以下 `[autoload]` 与 `[input]` 配置：

```ini
[autoload]
GameRoot="*res://scripts/GameRoot.cs"
AudioHub="*res://scenes/AudioHub.tscn"

[input]
move_left={ "deadzone": 0.5, "events": [] }
jump={ "deadzone": 0.5, "events": [] }
```

当 AutoLoad 指向 `.tscn` 场景或脚本类名与 AutoLoad 键名不同时，可在对应的 `Godot.Node` 类上添加 `[AutoLoad("AudioHub")]`，让生成的访问器精确返回该 C# 类型而非退化为 `Godot.Node`：

```csharp
using GFramework.Godot.SourceGenerators.Abstractions;
using Godot;

namespace MyGame.Audio;

[AutoLoad("AudioHub")]
public partial class AudioHubNode : Node
{
    public void PlayClick() { /* ... */ }
}
```

## 生成输出 {#generated-output}

所有生成的元数据类都位于 `namespace GFramework.Godot.Generated`：

```csharp
// AutoLoads（节选）
namespace GFramework.Godot.Generated;

public static partial class AutoLoads
{
    public static global::MyGame.Audio.AudioHubNode AudioHub
        => GetRequiredNode<global::MyGame.Audio.AudioHubNode>("AudioHub");

    public static bool TryGetAudioHub(out global::MyGame.Audio.AudioHubNode? value)
        => TryGetNode("AudioHub", out value);
}

// InputActions（节选）
namespace GFramework.Godot.Generated;

public static partial class InputActions
{
    public const string MoveLeft = "move_left";
    public const string Jump = "jump";
}

// LayerNames（从 project.godot [layer_names] 自动生成）
public static partial class LayerNames
{
    public static partial class Physics2D
    {
        public const string World = "World";
        public const int WorldLayer = 1;
        public const uint WorldMask = 1u;
    }
}

// AudioBuses（将 default_bus_layout.tres 加入 AdditionalFiles 时生成）
public static partial class AudioBuses
{
    public const string Master = "Master";
    public const string Music = "Music";
    public static global::System.Collections.Generic.IReadOnlyList<string> All { get; } = [Master, Music];
}

// ThemeVariations / ThemeColors / ThemeConstants / ThemeFontSizes / ThemeFonts
// （将 Theme .tres 加入 AdditionalFiles 或开启 GFrameworkAutoIncludeGodotResources=true 时生成；
//   其中颜色/常量/字号/字体令牌识别 ThemeTokens、UiPalette、UiSpacing、UiTypography 与 UiFonts 类型节）
public static partial class ThemeVariations
{
    public const string PrimaryButtonName = "PrimaryButton";
    public static readonly global::Godot.StringName PrimaryButton = new(PrimaryButtonName);
}

public static partial class ThemeFonts
{
    public const string DisplayName = "display";
    public static readonly global::Godot.StringName Display = new(DisplayName);
}

// ShaderParams（将 .gdshader 加入 AdditionalFiles 或开启 GFrameworkAutoIncludeGodotShaders=true 时生成）
public static partial class ShaderParams
{
    public static partial class Outline
    {
        public const string ResourcePath = "res://shaders/outline.gdshader";
        public const string IntensityName = "intensity";
        public static readonly global::Godot.StringName Intensity = new(IntensityName);
        public static global::System.Collections.Generic.IReadOnlyList<string> AllUniforms { get; } = [IntensityName];
    }
}

// AudioCues（从包含 schemaVersion 与 cues/bgm/ambient 的 *audio_manifest*.json 生成）
public static partial class AudioCues
{
    public const string ManifestResPath = "res://assets/audio/audio_manifest.json";
    public static global::System.Collections.Generic.IReadOnlyList<string> AllSfx { get; } = [Sfx.UiClick];
    public static global::System.Collections.Generic.IReadOnlyList<string> AllBgm { get; } = [Bgm.TitleTheme];
    public static global::System.Collections.Generic.IReadOnlyList<string> AllAmbient { get; } = [];

    public static partial class Sfx { public const string UiClick = "ui.click"; }
    public static partial class Bgm { public const string TitleTheme = "title_theme"; }
    public static partial class Ambient { }
}
```

要启用主题元数据生成，请在 `.csproj` 中显式引入主题资源（如 `<AdditionalFiles Include="presentation\game_theme.tres" />`）或开启 `<GFrameworkAutoIncludeGodotResources>true</GFrameworkAutoIncludeGodotResources>`。生成器从 `ThemeTokens`、`UiPalette`、`UiSpacing`、`UiTypography` 与 `UiFonts` 令牌节提取 `colors`、`constants`、`font_sizes` 与 `fonts` 键名，并仅在存在字体条目时生成 `ThemeFonts`。可通过 `<GFrameworkPrimaryThemeFile>`（最高优先级）或 `project.godot` 的 `[gui] theme/custom` 锁定主主题：未匹配到任何 `Theme` `.tres` 时报告 `GF_GodotTheme_003` 警告而不静默回退；两者均未配置且存在多个 `Theme` `.tres` 时报告 `GF_GodotTheme_004` 歧义警告并按路径字典序确定性选用首个主题。

若需启用着色器参数（`ShaderParams`）与音频清单标识（`AudioCues`）生成，可将 `.gdshader` / `*audio_manifest*.json` 加入 `<AdditionalFiles>` 或开启 `<GFrameworkAutoIncludeGodotShaders>true</GFrameworkAutoIncludeGodotShaders>` / `<GFrameworkAutoIncludeGodotAudioManifests>true</GFrameworkAutoIncludeGodotAudioManifests>`。`AudioManifestGenerator` 严格校验文件名匹配 `*audio_manifest*.json` 且根对象同时包含整型 `schemaVersion` 与至少一个 `cues` / `bgm` / `ambient` 数组，绝不误扫普通规则表或美术清单 JSON；跨目录同名 `.gdshader` 将按相对路径前缀消歧并发射 `GF_GodotShader_001`。

在[适配 Godot InputMap](../godot/input.md) 时直接引用 `InputActions` 常量；若代码可能在无活跃 `SceneTree` 的环境（如单元测试或工具脚本）中执行，请优先使用 `AutoLoads.TryGetAudioHub(out var hub)`。

## 特性参数 {#options}

命名空间：`GFramework.Godot.SourceGenerators.Abstractions`

| 成员 | 类型 | 必填 | 说明 |
| --- | --- | --- | --- |
| `AutoLoadAttribute(string name)` | `string` | 是 | `project.godot` 中 `[autoload]` 节声明的精确键名，不能为空或纯空白。 |

## 约束与注意事项 {#pitfalls}

::: warning 修改 `project.godot` 后需重新构建
在 Godot 编辑器中修改 Project Settings 会直接写回 `project.godot`。新增、删除或重命名 AutoLoad 或 InputMap 动作后，请重新执行构建（`dotnet build` 或 Godot 编辑器 Build）以刷新生成成员。
:::

::: warning 目标文件名必须保持为 `project.godot`
`GFrameworkGodotProjectFile` 允许更改相对目录，但文件名必须保持为 `project.godot`，否则生成器会忽略该文件并输出 MSBuild 警告。
:::

## 诊断规则 {#diagnostics}

| 诊断 ID | 级别 | 原因 | 修复方式 |
| --- | --- | --- | --- |
| `GF_GodotProject_001` | Error | 标注了 `[AutoLoad]` 的类未继承自 `Godot.Node` | 让目标类型继承 `Godot.Node` 或其子类 |
| `GF_GodotProject_002` | Warning | 多个 C# 类型映射到同一个 AutoLoad 名称，生成的访问器退化为 `Godot.Node` | 确保每个 AutoLoad 键至多映射到一个 `[AutoLoad("...")]` 类型 |
| `GF_GodotProject_003` | Warning | 多个 AutoLoad 名称归一化为同一个 C# 标识符，已追加稳定数字后缀 | 如需更清晰的标识符，可重命名其中一个 AutoLoad 键 |
| `GF_GodotProject_004` | Warning | 多个 Input Action 名称归一化为同一个 C# 标识符，已追加稳定数字后缀 | 重命名冲突的动作键以消除歧义 |
| `GF_GodotProject_005` | Warning | `project.godot` 中存在重复的 `[autoload]` 条目，仅采用第一条 | 清理 `project.godot` 中的重复项 |
| `GF_GodotProject_006` | Warning | `project.godot` 中存在重复的 `[input]` 条目，仅采用第一条 | 清理 `project.godot` 中的重复项 |
| `GF_GodotProject_007` | Warning | 同一 `[layer_names]` 分类下多个图层名称归一化为同一标识符，已追加稳定数字后缀 | 重命名图层以消除歧义 |
| `GF_GodotProject_008` | Warning | 多个音频总线名称归一化为同一标识符，已追加稳定数字后缀 | 重命名音频总线以消除歧义 |
| `GF_GodotTheme_001` | Warning | 多个主题变体名称归一化为同一标识符，已追加稳定数字后缀 | 重命名冲突的主题变体以消除歧义 |
| `GF_GodotTheme_002` | Warning | 多个主题令牌键名归一化为同一标识符，已追加稳定数字后缀 | 重命名冲突的主题令牌键以消除歧义 |
| `GF_GodotTheme_003` | Warning | 配置的 `GFrameworkPrimaryThemeFile` 或 `project.godot` `[gui] theme/custom` 未匹配任何 `AdditionalFiles` 中的 `Theme` `.tres`（含无主题资源场景） | 将目标主题 `.tres` 加入 `<AdditionalFiles>` 或修正 `GFrameworkPrimaryThemeFile` / `theme/custom` 路径 |
| `GF_GodotTheme_004` | Warning | 未配置 `GFrameworkPrimaryThemeFile` 或 `[gui] theme/custom` 且 `AdditionalFiles` 中存在多个 `Theme` `.tres`，已按路径字典序确定性选用首个主题 | 配置 `<GFrameworkPrimaryThemeFile>`、在 `project.godot` 配置 `[gui] theme/custom` 或仅将主主题加入 `<AdditionalFiles>` |
| `GF_GodotShader_001` | Warning | 跨目录存在同名 `.gdshader` 文件，已按相对路径前缀消歧 | 重命名其中一个着色器或引用 `ShaderParams` 下消歧后的类名 |
| `GF_GodotShader_002` | Warning | 同一 `.gdshader` 内多个 uniform 名称归一化为同一 C# 标识符，已追加稳定数字后缀 | 重命名冲突的 uniform 名称以获得更清晰的标识符 |
| `GF_GodotAudio_001` | Warning | 同一音频分区内多个音效或音轨标识归一化为同一 C# 标识符，已追加稳定数字后缀 | 调整 `*audio_manifest*.json` 中冲突的标识命名 |

## 相关文档 {#related}

- [适配 Godot InputMap](../godot/input.md)
- [节点查找生成器](./get-node-generator.md)
- [源码生成器概览](./index.md)
