# Godot.All

[简体中文](#简体中文) · [English](#english)

## 简体中文

`GeWuYou.GFramework.Godot.All` 是面向 Godot 4.8 .NET（`net10.0`）消费工程的一站式聚合包，不包含自身运行时程序集，仅通过 NuGet 依赖一次性引入完整的 Godot 集成能力与编译期开发体验：

- `GeWuYou.GFramework.Godot`：Godot 4.8 `.NET` 宿主、场景与 UI 路由、输入映射、音频、本地化与存储适配（自动传递 `Game` 与 `Core`）
- `GeWuYou.GFramework.Godot.Vfx`：图集清单、动作演出编排、顿帧/镜头震动、预算化特效池、`gl_compatibility` 着色器与分层网格立绘
- `GeWuYou.GFramework.Godot.Yaml`：Godot `res://` / `user://` YAML 配置加载与编辑器热重载适配（自动传递 `Game.Yaml`）
- `GeWuYou.GFramework.Godot.Networking`：独立的 Godot 4.8 ENet 对等传输适配（不修改 `SceneTree` 多人状态）
- `GeWuYou.GFramework.Godot.SourceGenerators`：编译期节点查找、信号绑定、场景包装器与项目元数据源码生成器
- `GeWuYou.GFramework.Analyzers`：零运行时依赖的 Roslyn 静态分析器与代码修复建议

仅在最终 Godot 消费工程中安装本聚合包；纯领域逻辑或共享契约类库应继续直接引用细粒度运行时或 `.Abstractions` 包。若需要 `project.godot` 自动注入为 `AdditionalFiles`（用于项目元数据生成），可在工程中显式添加 `project.godot` 的 `AdditionalFiles` 项或直接引用 `GeWuYou.GFramework.Godot.SourceGenerators`。

[安装与选包](https://gewuyou.github.io/GFramework/zh-CN/getting-started/installation) · [Godot 接入指南](https://gewuyou.github.io/GFramework/zh-CN/godot/) · [源码生成器指南](https://gewuyou.github.io/GFramework/zh-CN/source-generators/) · [静态分析器指南](https://gewuyou.github.io/GFramework/zh-CN/analyzers/)

## English

`GeWuYou.GFramework.Godot.All` is an all-in-one NuGet meta-package for Godot 4.8 .NET (`net10.0`) consumer projects. It ships no runtime assembly of its own and aggregates the full Godot runtime and compile-time DX bundle in a single package reference:

- `GeWuYou.GFramework.Godot`: Godot 4.8 `.NET` host, scene/UI routing, input bindings, audio, localization, and storage adapters (transitively brings in `Game` and `Core`)
- `GeWuYou.GFramework.Godot.Vfx`: sprite-sheet manifests, act choreography, hitstop/camera trauma, budgeted VFX pooling, `gl_compatibility` shaders, and layered mesh portraits
- `GeWuYou.GFramework.Godot.Yaml`: Godot `res://` / `user://` YAML configuration loader with editor hot reload (transitively brings in `Game.Yaml`)
- `GeWuYou.GFramework.Godot.Networking`: standalone Godot 4.8 ENet peer transport adapter without mutating `SceneTree` multiplayer state
- `GeWuYou.GFramework.Godot.SourceGenerators`: compile-time typed node lookup, signal binding, scene wrapper, and project metadata generators
- `GeWuYou.GFramework.Analyzers`: zero-runtime-dependency Roslyn architectural and lifecycle analyzers

Install this meta-package only in final Godot consumer projects; keep domain and shared contract libraries on granular runtime or `.Abstractions` packages. If you also rely on automatic `project.godot` `AdditionalFiles` discovery for project metadata generation, either include `project.godot` as an `AdditionalFiles` item or reference `GeWuYou.GFramework.Godot.SourceGenerators` directly.

[Installation & Packages](https://gewuyou.github.io/GFramework/getting-started/installation) · [Godot integration](https://gewuyou.github.io/GFramework/godot/) · [Source Generators Guide](https://gewuyou.github.io/GFramework/source-generators/) · [Roslyn Analyzers Guide](https://gewuyou.github.io/GFramework/analyzers/)

## 安装 · Install

```bash
dotnet add package GeWuYou.GFramework.Godot.All
```

```xml
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="GeWuYou.GFramework.Godot.All" Version="2.0.0" />
  </ItemGroup>
</Project>
```
