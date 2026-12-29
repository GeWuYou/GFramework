# GeWuYou.GFramework.Godot.All

[简体中文](#简体中文) · [English](#english)

## 简体中文

面向 Godot 4.8 `.NET`（`net10.0`）消费工程的一站式聚合元包，用一条包引用一次性配齐 Godot 全套运行时与编译期工具链，不含自身运行程序集。

- `GeWuYou.GFramework.Godot`：Godot 4.8 宿主、场景与 UI 路由、输入桥接、音频、异步加载、本地化与存储（自动传递 `Game` 与 `Core`）。
- `GeWuYou.GFramework.Godot.Acceptance`：运行时验收隔离、开发脚本回放、UI 可读性审计与内嵌调试控制台。
- `GeWuYou.GFramework.Godot.Vfx`：精灵图集、打击感编排、顿帧/震屏、预算化特效池、`gl_compatibility` 着色器与分层网格立绘。
- `GeWuYou.GFramework.Godot.Networking`：独立 ENet 对等传输与局域网发现（不修改 `SceneTree.Multiplayer`）。
- `GeWuYou.GFramework.Game.SourceGenerators`：配置 Schema 与设置数据（`[GenerateSettingsData]`）编译期源码生成器。
- `GeWuYou.GFramework.Godot.SourceGenerators`：项目元数据、`.po` 本地化、`[SceneTree]`、`[GetNode]` 与信号绑定生成器。
- `GeWuYou.GFramework.Analyzers`：零运行时依赖 Roslyn 静态分析器、7 个 CodeFix 与按需开启的 `GodotGameStrict` / `GodotStrict` / `CoreAot` 预设。

如需 YAML 配置加载与热重载，请按需额外安装 `GeWuYou.GFramework.Godot.Yaml`（保持默认元包不引入 `YamlDotNet` 反射依赖）。仅在最终 Godot 工程安装本元包；纯 C# 领域类库请继续按需引用细粒度运行时或 `.Abstractions` 包。

[安装与选包](https://gewuyou.github.io/GFramework/zh-CN/getting-started/installation.html) · [Godot 接入总览](https://gewuyou.github.io/GFramework/zh-CN/godot/index.html) · [源码生成器](https://gewuyou.github.io/GFramework/zh-CN/source-generators/) · [静态分析器](https://gewuyou.github.io/GFramework/zh-CN/analyzers/)

## English

All-in-one NuGet meta-package for Godot 4.8 `.NET` (`net10.0`) consumer projects, bundling the full Godot runtime stack and compile-time DX toolchain in a single reference with no runtime assembly of its own.

- `GeWuYou.GFramework.Godot`: Godot 4.8 host, scene/UI routing, input bridge, audio, threaded loading, localization, and storage (transitively brings in `Game` and `Core`).
- `GeWuYou.GFramework.Godot.Acceptance`: runtime acceptance isolation, dev-script runner, UI readability probe, and debug console overlay.
- `GeWuYou.GFramework.Godot.Vfx`: sprite-sheet manifests, act choreography, hitstop/camera trauma, budgeted VFX pooling, `gl_compatibility` shaders, and layered mesh portraits.
- `GeWuYou.GFramework.Godot.Networking`: standalone Godot ENet peer transport and LAN discovery without mutating `SceneTree.Multiplayer`.
- `GeWuYou.GFramework.Game.SourceGenerators`: schema-driven config and `[GenerateSettingsData]` compile-time generators.
- `GeWuYou.GFramework.Godot.SourceGenerators`: compile-time project metadata, `.po` localization, `[SceneTree]`, `[GetNode]`, and signal binding generators.
- `GeWuYou.GFramework.Analyzers`: zero-runtime-dependency Roslyn analyzers, 7 CodeFixes, and the opt-in `GodotGameStrict` / `GodotStrict` / `CoreAot` presets.

Add `GeWuYou.GFramework.Godot.Yaml` separately when you need YAML config loading and hot reload (keeping the default meta-package free of `YamlDotNet` reflection dependencies). Install this meta-package only in final Godot consumer projects; keep domain libraries on granular runtime or `.Abstractions` packages.

[Installation & Packages](https://gewuyou.github.io/GFramework/getting-started/installation.html) · [Godot Guide](https://gewuyou.github.io/GFramework/godot/index.html) · [Source Generators](https://gewuyou.github.io/GFramework/source-generators/) · [Roslyn Analyzers](https://gewuyou.github.io/GFramework/analyzers/)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot.All
```

```xml
<PropertyGroup>
  <!-- Optional: enable strict Godot + NativeAOT Roslyn guardrails (GodotGameStrict, GodotStrict, CoreAot) -->
  <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```
