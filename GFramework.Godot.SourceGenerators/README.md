# Godot.SourceGenerators

[简体中文](#简体中文) · [English](#english)

## 简体中文

为 Godot 消费项目生成项目元数据（`AutoLoads`、`InputActions`、`LayerNames`、`AudioBuses`）、`.po` 强类型本地化访问器、`[SceneTree]` 场景访问器、带 `.tscn` 校验的节点查找、信号绑定、场景辅助与集合注册。添加包后按任务选择特性或 `AdditionalFiles` 输入。

`GFramework.Godot.SourceGenerators` 是单独安装的编译期包，已包含 `GFramework.Godot.SourceGenerators.Abstractions` 提供的特性。场景辅助和其他使用框架运行时类型的生成结果可与 `GFramework.Godot` 配合使用。

### MSBuild `AdditionalFiles` 自动收集属性

为避免未启用场景、音频总线或本地化生成的项目承担额外的构建期 `AdditionalFiles` I/O，包内 `.targets` 默认仅自动收集 `project.godot`，其余三类资源均采用按需开关（默认 `false`）：

| MSBuild 属性 | 默认值 | 说明 |
| --- | --- | --- |
| `GFrameworkAutoIncludeGodotProjectFile` | `true` | 是否自动收集 `$(GFrameworkGodotProjectFile)`（默认 `project.godot`） |
| `GFrameworkAutoIncludeGodotScenes` | `false` | 按需自动收集 `$(GFrameworkGodotScenesGlob)`（默认 `**/*.tscn`），供 `[SceneTree]` 与 `[GetNode]` 场景校验使用 |
| `GFrameworkAutoIncludeGodotResources` | `false` | 按需自动收集 `$(GFrameworkGodotResourcesGlob)`（默认 `**/*.tres`），供 `AudioBusLayout` 生成 `AudioBuses` 常量 |
| `GFrameworkAutoIncludeGodotLocalization` | `false` | 按需自动收集 `$(GFrameworkGodotLocalizationGlob)`（默认 `**/*.po`），供强类型本地化键与访问器生成使用 |

```xml
<PropertyGroup>
  <GFrameworkAutoIncludeGodotScenes>true</GFrameworkAutoIncludeGodotScenes>
  <GFrameworkAutoIncludeGodotResources>true</GFrameworkAutoIncludeGodotResources>
  <GFrameworkAutoIncludeGodotLocalization>true</GFrameworkAutoIncludeGodotLocalization>
</PropertyGroup>
```

[查看使用说明](https://gewuyou.github.io/GFramework/zh-CN/source-generators/)

## English

Generate Godot project metadata (`AutoLoads`, `InputActions`, `LayerNames`, `AudioBuses`), strongly typed `.po` localization accessors, `[SceneTree]` scene accessors, `.tscn`-validated node lookups, signal bindings, scene helpers, and collection registration. Add the package and select attributes or `AdditionalFiles` inputs for the task.

`GFramework.Godot.SourceGenerators` is installed separately at build time and includes the attributes from `GFramework.Godot.SourceGenerators.Abstractions`. Use `GFramework.Godot` alongside it for generated scene helpers and other output that uses framework runtime types.

### Opt-In MSBuild `AdditionalFiles` Properties

Only `project.godot` (`GFrameworkAutoIncludeGodotProjectFile`, default `true`) is auto-included by default. Enable `.tscn`, `.tres`, or `.po` auto-discovery explicitly in your `.csproj` when you use those generators so projects that do not need them avoid unnecessary `AdditionalFiles` I/O:

- `GFrameworkAutoIncludeGodotScenes` (`false`) / `GFrameworkGodotScenesGlob` (`**/*.tscn`)
- `GFrameworkAutoIncludeGodotResources` (`false`) / `GFrameworkGodotResourcesGlob` (`**/*.tres`)
- `GFrameworkAutoIncludeGodotLocalization` (`false`) / `GFrameworkGodotLocalizationGlob` (`**/*.po`)

[Read the guide](https://gewuyou.github.io/GFramework/source-generators/)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot.SourceGenerators
```
