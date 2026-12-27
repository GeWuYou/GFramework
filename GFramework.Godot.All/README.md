# GeWuYou.GFramework.Godot.All

[简体中文](#简体中文) · [English](#english)

## 简体中文

面向 Godot 4.8 `.NET`（`net10.0`）消费工程的一站式聚合元包，用一条包引用一次性配齐 Godot 全套运行时与编译期工具链，不含自身运行程序集。

- `GeWuYou.GFramework.Godot`：Godot 4.8 宿主、场景与 UI 路由、输入桥接、音频、异步加载、本地化与存储（自动传递 `Game` 与 `Core`）。
- `GeWuYou.GFramework.Godot.Vfx`：精灵图集、打击感编排、顿帧/震屏、预算化特效池、`gl_compatibility` 着色器与分层网格立绘。
- `GeWuYou.GFramework.Godot.Yaml`：Godot `res://` / `user://` YAML 配置加载与热重载（自动传递 `Game.Yaml`）。
- `GeWuYou.GFramework.Godot.Networking`：独立 ENet 对等传输与局域网发现（不修改 `SceneTree.Multiplayer`）。
- `GeWuYou.GFramework.Godot.SourceGenerators`：项目元数据、`.po` 本地化、`[SceneTree]`、`[GetNode]` 与信号绑定生成器。
- `GeWuYou.GFramework.Analyzers`：零运行时依赖 Roslyn 静态分析器、5 个 CodeFix 与按需开启的 `GodotStrict` 预设。

仅在最终 Godot 工程安装本元包；纯 C# 领域类库请继续按需引用细粒度运行时或 `.Abstractions` 包。

[安装与选包](https://gewuyou.github.io/GFramework/zh-CN/getting-started/installation.html) · [Godot 接入总览](https://gewuyou.github.io/GFramework/zh-CN/godot/index.html) · [源码生成器](https://gewuyou.github.io/GFramework/zh-CN/source-generators/) · [静态分析器](https://gewuyou.github.io/GFramework/zh-CN/analyzers/)

## English

All-in-one NuGet meta-package for Godot 4.8 `.NET` (`net10.0`) consumer projects, bundling the full Godot runtime stack and compile-time DX toolchain in a single reference with no runtime assembly of its own.

- `GeWuYou.GFramework.Godot`: Godot 4.8 host, scene/UI routing, input bridge, audio, threaded loading, localization, and storage (transitively brings in `Game` and `Core`).
- `GeWuYou.GFramework.Godot.Vfx`: sprite-sheet manifests, act choreography, hitstop/camera trauma, budgeted VFX pooling, `gl_compatibility` shaders, and layered mesh portraits.
- `GeWuYou.GFramework.Godot.Yaml`: `res://` / `user://` YAML config loader with editor hot reload (transitively brings in `Game.Yaml`).
- `GeWuYou.GFramework.Godot.Networking`: standalone Godot ENet peer transport and LAN discovery without mutating `SceneTree.Multiplayer`.
- `GeWuYou.GFramework.Godot.SourceGenerators`: compile-time project metadata, `.po` localization, `[SceneTree]`, `[GetNode]`, and signal binding generators.
- `GeWuYou.GFramework.Analyzers`: zero-runtime-dependency Roslyn analyzers, 5 CodeFixes, and the opt-in `GodotStrict` preset.

Install this meta-package only in final Godot consumer projects; keep domain libraries on granular runtime or `.Abstractions` packages.

[Installation & Packages](https://gewuyou.github.io/GFramework/getting-started/installation.html) · [Godot Guide](https://gewuyou.github.io/GFramework/godot/index.html) · [Source Generators](https://gewuyou.github.io/GFramework/source-generators/) · [Roslyn Analyzers](https://gewuyou.github.io/GFramework/analyzers/)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot.All
```

```xml
<PropertyGroup>
  <!-- Optional: enable strict Godot Roslyn guardrails -->
  <GFrameworkAnalyzerPreset>GodotStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```
