---
title: "源码生成器"
description: "按编译期任务选择并配置 GFramework Roslyn 源码生成器。"
doc_type: "reference"
packages:
  - "GeWuYou.GFramework.Core.SourceGenerators"
  - "GeWuYou.GFramework.Game.SourceGenerators"
  - "GeWuYou.GFramework.Cqrs.SourceGenerators"
  - "GeWuYou.GFramework.Godot.SourceGenerators"
host: "any-dotnet-or-godot"
key_apis:
  - "GenerateEnumExtensionsAttribute"
  - "PriorityAttribute"
  - "GeneratedConfigCatalog"
  - "CqrsRegistration.CreateRegistry"
  - "GetNodeAttribute"
  - "BindNodeSignalAttribute"
  - "AutoSceneAttribute"
  - "AutoRegisterExportedCollectionsAttribute"
difficulty: "intermediate"
---

# 源码生成器 {#overview}

手写字符串节点路径（`GetNode<Label>("Panel/Title")`）、遗漏 `-=` 信号解绑、硬编码 `InputMap` 动作名、启动期反射扫描 CQRS 处理器、以及手动维护与 Schema 同步的配置 DTO，都有同一个致命问题：它们只在**运行时**暴露错误，而不是在**编译期**被拦下。

GFramework 通过独立的 `GeWuYou.GFramework.*.SourceGenerators` 包提供增量 Roslyn 源码生成器。对于 Godot 项目，`GeWuYou.GFramework.Godot.All` 仅聚合 Godot 运行时与 Godot 源码生成器；Core、Game 与 CQRS 生成器仍需直接安装在使用它们的项目中。它们在编译期将场景树、`project.godot`、JSON Schema 与 CQRS 处理器转换为对 AOT 友好的 C# 代码与明确的 `GF_*` 编译期诊断。

## 仅在消费项目安装的原则 {#consumer-only}

运行时包（`GeWuYou.GFramework.Core`、`GeWuYou.GFramework.Game`、`GeWuYou.GFramework.Cqrs`、`GeWuYou.GFramework.Godot`）**不会**传递包含源码生成器。请在声明目标类型、处理器、Schema 或 `project.godot` 的消费项目中直接安装对应的生成器包，并保持版本与运行时包一致。

```mermaid
flowchart LR
    P["消费项目 (.csproj)"] --> R["运行时包 (Core / Game / Cqrs / Godot)"]
    P --> G["生成器包 (*.SourceGenerators)"]
    G --> A["内置特性与 MSBuild Targets"]
    G --> S["生成 *.g.cs 与 GF_* 诊断"]
    S --> C["C# 编译结果 (无运行时反射)"]
```

::: warning 保持运行时与生成器版本一致
源码生成器包以 `netstandard2.0` 形式作为 Roslyn 分析器运行，但其生成的代码绑定到特定版本的运行时契约（例如 `ICqrsHandlerRegistry`、`YamlConfigLoader` 或 `SceneBehaviorFactory`）。版本不一致时可能触发编译期契约诊断（例如 `GF_Cqrs_002`）。
:::

## 生成器目录 {#catalog}

| 生成器包 | 适用宿主 | 生成能力 | 指南 |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Core.SourceGenerators` | 任意 .NET（`net10.0`） | 枚举判断扩展（`IsXxx`、`IsIn` 及可选零分配 `ToStringFast` / `TryParseFast` / `IsDefinedFast` / `GetValues`） | [枚举扩展生成器](./enum-generator.md) |
| `GeWuYou.GFramework.Core.SourceGenerators` | 任意 .NET（`net10.0`） | 基于特性的 `IPrioritized` 自动实现 | [优先级属性生成器](./priority-generator.md) |
| `GeWuYou.GFramework.Game.SourceGenerators` | 任意 .NET（`net10.0`） | 从 `*.schema.json` 生成强类型配置类、配置表与 `GeneratedConfigCatalog`，并支持 `[GenerateSettingsData]`（`GF_SettingsData_001..006`） | [Schema 配置生成器](./schema-config-generator.md) |
| `GeWuYou.GFramework.Cqrs.SourceGenerators` | 任意 .NET（`net10.0`） | 程序集级 CQRS 处理器注册表与零反射调用描述符 | [CQRS 处理器注册表生成器](./cqrs-handler-registry-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET（`net10.0`） | 从 `project.godot`、`AudioBusLayout`、`Theme` `.tres`、`.gdshader` 与 `*audio_manifest*.json` 生成 `AutoLoads`、`InputActions`、`LayerNames`、`AudioBuses`、`ThemeVariations` / `ThemeColors` / `ThemeConstants` / `ThemeFontSizes` / `ThemeFonts`（支持 `<GFrameworkPrimaryThemeFile>`）、`ShaderParams` 与 `AudioCues` | [Godot 项目元数据生成器](./godot-project-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET（`net10.0`） | 从 `.po` 目录生成带 `[LocalizationArity(N)]` 元数据的强类型 `LocalizationKeys` 与参数受检的 `TypedLocalizationAccessor` | [PO 本地化生成器](./po-localization-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET（`net10.0`） | 解析 `.tscn` 生成强类型懒缓存 `Nodes` 访问器（`[SceneTree]`） | [场景树访问器生成器](./scene-tree-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET（`net10.0`） | 编译期 `GetNode` / `GetNodeOrNull` 字段注入与 `.tscn` 存在性/类型校验 | [节点查找生成器](./get-node-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET（`net10.0`） | 声明式 Godot CLR 信号订阅与退订代码 | [节点信号绑定生成器](./bind-node-signal-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET（`net10.0`） | 带场景键的 `ISceneBehavior` 包装器（`SceneKeyStr`、`GetScene()`） | [场景包装生成器](./auto-scene-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET（`net10.0`） | 将 `[Export]` 集合批量注册到宿主注册器 | [导出集合注册生成器](./auto-register-exported-collections-generator.md) |

## 查看生成的源码 {#inspect-generated-code}

若需要在磁盘上直接查看编译期生成的 `.g.cs` 文件，可在消费项目的 `.csproj` 中开启编译器输出：

```xml
<PropertyGroup>
  <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
  <CompilerGeneratedFilesOutputPath>$(BaseIntermediateOutputPath)Generated</CompilerGeneratedFilesOutputPath>
</PropertyGroup>
```

在 Rider 或 Visual Studio 中，也可以不落盘，直接展开 **Dependencies → Analyzers** 浏览各生成器输出的文件。

## 公共诊断规则 {#common-diagnostics}

以下结构约束同时适用于多个源码生成器：

| 诊断 ID | 级别 | 原因 | 修复方式 |
| --- | --- | --- | --- |
| `GF_Common_001` | Error | 目标类型未声明为 `partial` | 为该类型的全部声明添加 `partial` 修饰符 |
| `GF_Common_002` | Error | 用户代码中已存在与保留生成成员同名的零参方法或成员（如 `__InjectGetNodes_Generated` 或 `GetScene`） | 重命名或移除冲突成员 |

::: tip 零运行时特性 DLL（`RegisterPostInitializationOutput`）
自 v5.0 起，`GeWuYou.GFramework.Core.SourceGenerators`、`GeWuYou.GFramework.Game.SourceGenerators` 与 `GeWuYou.GFramework.Godot.SourceGenerators` 统一通过 `RegisterPostInitializationOutput` 生成 `internal` 编译期特性源码，不再打包或向构建输出复制任何 `*.SourceGenerators.Abstractions` 程序集。
:::

## 常见踩坑 {#pitfalls}

1. **忘记开启 `.tscn` / `.tres` / `.po` / `.gdshader` / `*audio_manifest*.json` 的 `AdditionalFiles` 自动收集**：`project.godot` 默认自动纳入，但 `.tscn`、`.tres`、`.po`、`.gdshader` 与 `*audio_manifest*.json` 为按需开启（例如 `<GFrameworkAutoIncludeGodotScenes>true</GFrameworkAutoIncludeGodotScenes>`、`<GFrameworkAutoIncludeGodotShaders>true</GFrameworkAutoIncludeGodotShaders>`），以免无需求工程承担额外 I/O。使用 `[SceneTree]`、`[GetNode]` 场景校验、`AudioBuses`、`ShaderParams`、`AudioCues` 或 PO 本地化生成时请打开对应开关或显式声明 `<AdditionalFiles>`。
2. **指望基础库把生成器传递到上层工程**：在 `MyGame.Core` 中安装生成器不会作用于 `MyGame.Godot`。需要在每个声明特性类型或处理器的 `.csproj` 中直接安装生成器包。
3. **修改 `project.godot` 或 `.tscn` 后未重新构建**：增量生成器依赖 Roslyn 监听 `AdditionalFiles` 变化；在 Godot 编辑器中改名节点或输入动作后，请执行一次 C# 构建让 IntelliSense 刷新生成符号。

## 延伸阅读 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"CQRS 处理器注册表生成器","description":"用编译期处理器注册与强类型调用描述符替代运行时程序集扫描。","href":"/zh-CN/source-generators/cqrs-handler-registry-generator","badge":"CQRS"},
  {"title":"Schema 配置生成器","description":"根据 JSON Schema 生成强类型配置模型、查询表与项目配置目录。","href":"/zh-CN/source-generators/schema-config-generator","badge":"Game"},
  {"title":"节点查找生成器","description":"消除 Godot C# 脚本中重复的字符串 GetNode 样板代码。","href":"/zh-CN/source-generators/get-node-generator","badge":"Godot"},
  {"title":"静态分析器","description":"在编译期强制约束模块边界与框架规则。","href":"/zh-CN/analyzers/","badge":"Analyzers"}
]' />
