---
title: "源码生成器"
description: "按编译期任务选择并配置 GFramework Roslyn 源码生成器。"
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

GFramework 通过独立的 `GeWuYou.GFramework.*.SourceGenerators` 包提供增量 Roslyn 源码生成器，将反射扫描、字符串路径查找、Schema 建模与 Godot 节点绑定前移到编译期，生成对 AOT 友好的 C# 代码并输出明确的编译期诊断。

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
| `GeWuYou.GFramework.Core.SourceGenerators` | 任意 .NET（`net8.0`–`net10.0`） | 枚举判断扩展（`IsXxx`、`IsIn` 及可选零分配 `ToStringFast` / `TryParseFast` / `IsDefinedFast` / `GetValues`） | [枚举扩展生成器](./enum-generator.md) |
| `GeWuYou.GFramework.Core.SourceGenerators` | 任意 .NET（`net8.0`–`net10.0`） | 基于特性的 `IPrioritized` 自动实现 | [优先级属性生成器](./priority-generator.md) |
| `GeWuYou.GFramework.Game.SourceGenerators` | 任意 .NET（`net8.0`–`net10.0`） | 从 `*.schema.json` 生成强类型配置类、配置表、绑定与 `GeneratedConfigCatalog` | [Schema 配置生成器](./schema-config-generator.md) |
| `GeWuYou.GFramework.Cqrs.SourceGenerators` | 任意 .NET（`net8.0`–`net10.0`） | 程序集级 CQRS 处理器注册表与零反射调用描述符 | [CQRS 处理器注册表生成器](./cqrs-handler-registry-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET（`net10.0`） | 从 `project.godot` 与 `AudioBusLayout` 生成 `AutoLoads`、`InputActions`、`LayerNames` 与 `AudioBuses` | [Godot 项目元数据生成器](./godot-project-generator.md) |
| `GeWuYou.GFramework.Godot.SourceGenerators` | Godot 4.8 .NET（`net10.0`） | 从 `.po` 目录生成强类型 `LocalizationKeys` 与参数受检的 `TypedLocalizationAccessor` | [PO 本地化生成器](./po-localization-generator.md) |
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
| `GF_Common_Class_001` | Error | 目标类型未声明为 `partial` | 为该类型的全部声明添加 `partial` 修饰符 |
| `GF_Common_Class_002` | Error | 用户代码中已存在与保留生成成员同名的零参方法或成员（如 `__InjectGetNodes_Generated` 或 `GetScene`） | 重命名或移除冲突成员 |

::: tip 无需单独引用 `*.SourceGenerators.Abstractions`
特性程序集已经打包在对应的 `GeWuYou.GFramework.*.SourceGenerators` NuGet 包中，不作为独立 NuGet 包发布。
:::

## 延伸阅读 {#next-steps}

<NextStepCards :columns="2" :items='[
  {"title":"CQRS 处理器注册表生成器","description":"用编译期处理器注册与强类型调用描述符替代运行时程序集扫描。","href":"/zh-CN/source-generators/cqrs-handler-registry-generator","badge":"CQRS"},
  {"title":"Schema 配置生成器","description":"根据 JSON Schema 生成强类型配置模型、查询表与项目配置目录。","href":"/zh-CN/source-generators/schema-config-generator","badge":"Game"},
  {"title":"节点查找生成器","description":"消除 Godot C# 脚本中重复的字符串 GetNode 样板代码。","href":"/zh-CN/source-generators/get-node-generator","badge":"Godot"},
  {"title":"静态分析器","description":"在编译期强制约束模块边界与框架规则。","href":"/zh-CN/analyzers/","badge":"Analyzers"}
]' />
