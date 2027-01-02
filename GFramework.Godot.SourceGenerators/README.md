# GeWuYou.GFramework.Godot.SourceGenerators

[简体中文](#简体中文) · [English](#english)

## 简体中文

在编译期消除 Godot 项目中的字符串硬编码节点路径、输入动作名、音频总线名与 `.po` 本地化键，将原本要运行到对应场景才暴露的拼写错误前移到编译期报错。

- **项目元数据与本地化**：从 `project.godot`、`.tres`、`.gdshader`、`*audio_manifest*.json` 与 `.po` 生成强类型 `AutoLoads`、`InputActions`、`LayerNames`、`AudioBuses`、`ThemeVariations` / `ThemeColors` / `ThemeConstants` / `ThemeFontSizes` / `ThemeFonts`（支持 `<GFrameworkPrimaryThemeFile>` 显式主主题与 `GF_GodotTheme_001`–`004` 诊断）、`ShaderParams`（`GF_GodotShader_001`–`002`）、`AudioCues`（`GF_GodotAudio_001`）以及带 `[LocalizationArity(N)]` 元数据的 `LocalizationKeys` / `TypedLocalizationAccessor`。
- **场景与节点辅助**：提供 `[SceneTree]` 强类型场景树（支持跟随 `instance=ExtResource(...)` 实例化子场景自动推导根脚本或内置 Godot 类型）、带 `.tscn` 校验的 `[GetNode]`、`[BindNodeSignal]` 信号绑定、`[AutoScene]` 与导出集合注册。
- **按需 `AdditionalFiles` 收集**：默认仅自动收集 `project.godot`（`GFrameworkAutoIncludeGodotProjectFile=true`）；`.tscn`、`.tres`、`.po`、`.gdshader` 与 `*audio_manifest*.json` 通过下方 MSBuild 开关按需启用以避免多余构建 I/O。

本包为纯编译期增量生成器（零运行时 DLL），通过 `RegisterPostInitializationOutput` 自动注入 `internal` 编译期特性定义；可单独安装或随 `GeWuYou.GFramework.Godot.All` 引入，与 `GeWuYou.GFramework.Godot` 配合使用。

[Godot 源码生成器参考](https://gewuyou.github.io/GFramework/zh-CN/source-generators/) · [项目元数据生成器](https://gewuyou.github.io/GFramework/zh-CN/source-generators/godot-project-generator.html) · [场景树生成器](https://gewuyou.github.io/GFramework/zh-CN/source-generators/scene-tree-generator.html)

## English

Eliminate brittle stringly-typed Godot node paths, input action names, audio buses, and `.po` localization keys by turning typos into compile-time errors.

- **Project metadata & localization**: generates strongly typed `AutoLoads`, `InputActions`, `LayerNames`, `AudioBuses`, `ThemeVariations` / `ThemeColors` / `ThemeConstants` / `ThemeFontSizes` / `ThemeFonts` (supporting `<GFrameworkPrimaryThemeFile>` and `GF_GodotTheme_001`–`004` diagnostics), `ShaderParams` (`GF_GodotShader_001`–`002`), `AudioCues` (`GF_GodotAudio_001`), and `.po` localization `LocalizationKeys` (annotated with `[LocalizationArity(N)]`) / `TypedLocalizationAccessor`.
- **Scene & node helpers**: `[SceneTree]` accessors (resolving `instance=ExtResource(...)` instanced sub-scenes to their concrete C# root script or built-in Godot node type automatically), `.tscn`-validated `[GetNode]`, `[BindNodeSignal]`, `[AutoScene]`, and exported collection registration.
- **Opt-in `AdditionalFiles` discovery**: only `project.godot` is auto-included by default; opt into `.tscn`, `.tres`, `.po`, `.gdshader`, and `*audio_manifest*.json` globs via MSBuild properties to avoid unnecessary build I/O.

Pure build-time incremental generator package with zero runtime DLLs; its `internal` compile-time attributes are emitted automatically via `RegisterPostInitializationOutput`. Install standalone alongside `GeWuYou.GFramework.Godot` or via `GeWuYou.GFramework.Godot.All`.

[Godot Source Generators Reference](https://gewuyou.github.io/GFramework/source-generators/) · [Godot Project Generator](https://gewuyou.github.io/GFramework/source-generators/godot-project-generator.html) · [SceneTree Generator](https://gewuyou.github.io/GFramework/source-generators/scene-tree-generator.html)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot.SourceGenerators
```

```xml
<PropertyGroup>
  <GFrameworkAutoIncludeGodotScenes>true</GFrameworkAutoIncludeGodotScenes>
  <GFrameworkAutoIncludeGodotResources>true</GFrameworkAutoIncludeGodotResources>
  <GFrameworkAutoIncludeGodotLocalization>true</GFrameworkAutoIncludeGodotLocalization>
  <GFrameworkAutoIncludeGodotShaders>true</GFrameworkAutoIncludeGodotShaders>
  <GFrameworkAutoIncludeGodotAudioManifests>true</GFrameworkAutoIncludeGodotAudioManifests>
  <GFrameworkPrimaryThemeFile>res://presentation/game_theme.tres</GFrameworkPrimaryThemeFile>
</PropertyGroup>
```
