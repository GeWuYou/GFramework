---
title: "安装与选包"
description: "完整的 GFramework NuGet 包目录、选包决策树、目标框架要求、源码生成器、静态分析器及 Godot 4.8 升级指南。"
packages: ["GeWuYou.GFramework", "GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Godot.All", "GeWuYou.GFramework.Testing", "GeWuYou.GFramework.Analyzers"]
host: ".NET 8/9/10 & Godot 4.8 .NET"
key_apis: ["EnableGFrameworkGlobalUsings", "GFrameworkExcludedUsing", "Architecture", "GodotGameHost"]
difficulty: "beginner"
---

# 安装与选包 {#overview}

GFramework 在 `GeWuYou.GFramework.*` 命名空间下发布细粒度 NuGet 包。按项目实际需要安装即可：上层运行时会自动传递下层必需运行时，而源码生成器与静态分析器仅在消费项目中按需显式引入。

## 选包决策树 {#decision-tree}

```mermaid
flowchart TD
    Start["你正在构建什么项目？"] --> Q1{"需要 Godot 4.8 .NET 引擎集成吗？"}
    Q1 -- "是 (net10.0)" --> GodotChoice{"希望通过单个包引入完整 Godot 组合吗？"}
    GodotChoice -- "是（一站式聚合）" --> GodotAll["安装聚合包 GeWuYou.GFramework.Godot.All"]
    GodotChoice -- "否（按需组合）" --> Godot["安装 GeWuYou.GFramework.Godot"]
    Godot --> GodotOpt["可选：Godot.Yaml / Godot.Vfx / Godot.SourceGenerators / Analyzers"]
    Godot --> GodotNet{"需要多人联机吗？"}
    GodotNet -- "ENet" --> AddEnet["增加 GeWuYou.GFramework.Networking + Godot.Networking"]
    GodotNet -- "Steam" --> AddSteam["增加 GeWuYou.GFramework.Networking + Networking.Steam"]
    Q1 -- "否 (net8.0 / net9.0 / net10.0)" --> Q2{"需要配置、存档、模组或 UI/场景路由吗？"}
    Q2 -- "是" --> GameOrMeta{"同时需要开箱即用的 CQRS 吗？"}
    GameOrMeta -- "是" --> Meta["安装聚合包 GeWuYou.GFramework"]
    GameOrMeta -- "否" --> Game["安装 GeWuYou.GFramework.Game"]
    Q2 -- "否" --> Q3{"需要 Architecture 生命周期、事件或协程吗？"}
    Q3 -- "是" --> Core["安装 GeWuYou.GFramework.Core"]
    Core --> CoreOpt["可选：Cqrs / Ecs.Arch / Networking"]
    Q3 -- "否（零 DI / 零框架依赖）" --> Gameplay["独立安装 Gameplay.Stats / Timing / Grid / Common"]
```

## 完整 NuGet 包目录 {#packages}

### 运行时包与聚合包

| 包 ID | 目标框架 | 直接依赖 | 职责说明 |
| --- | --- | --- | --- |
| `GeWuYou.GFramework` | `net8.0;net9.0;net10.0` | `Core`、`Cqrs`、`Cqrs.Abstractions`、`Game`、`Game.Yaml` | 聚合包，一次性引入常用的引擎无关运行时组合（`Core` + `Cqrs` + `Game` + `Game.Yaml`） |
| `GeWuYou.GFramework.Core` | `net8.0;net9.0;net10.0` | `Core.Abstractions`、`Gameplay.Timing` | `Architecture` 生命周期与 DI 编排、`IEventBus`、`StateMachine`、`BindableProperty<T>`、`Store<TState>`、协程、资源租约、暂停栈、对象池、本地化、`Option`/`Result` |
| `GeWuYou.GFramework.Cqrs` | `net8.0;net9.0;net10.0` | `Cqrs.Abstractions`、`Core.Abstractions` | `ICqrsRuntime`、命令、查询、通知、流式处理（`IAsyncEnumerable<T>`）与标准 DI 管道行为 |
| `GeWuYou.GFramework.Game` | `net8.0;net9.0;net10.0` | `Core`、`Game.Abstractions` | `ConfigRegistry`、内容包发现与解析、代码模组、版本化存档（`VersionedDocumentStore<T>`、`SaveRepository<TSaveData>`、`DataRepository`、`IStorageBackup`）、玩家设置、UI/场景/输入路由（不依赖 `YamlDotNet`） |
| `GeWuYou.GFramework.Game.Yaml` | `net8.0;net9.0;net10.0` | `Game`、`Core`、`Game.Abstractions`、`Core.Abstractions` | 可选 YAML 配置加载（`YamlConfigLoader`、`GameConfigBootstrap`、`GameConfigModule`）、JSON Schema 与跨表引用校验、热重载及多内容包 YAML 补丁加载（`ContentCatalogLoader`） |
| `GeWuYou.GFramework.Game.Harmony` | `net8.0;net9.0;net10.0` | `Game` | 面向运行时代码模组的 Harmony 方法补丁桥接 |
| `GeWuYou.GFramework.Gameplay.Stats` | `net8.0;net9.0;net10.0` | 无（完全独立） | 引擎无关的有序游戏属性求值引擎 |
| `GeWuYou.GFramework.Gameplay.Timing` | `net8.0;net9.0;net10.0` | 无（完全独立） | 固定步长与确定性模拟时钟 |
| `GeWuYou.GFramework.Gameplay.Grid` | `net8.0;net9.0;net10.0` | 无（完全独立） | 网格坐标与距离计算 |
| `GeWuYou.GFramework.Gameplay.Common` | `net8.0;net9.0;net10.0` | 无（完全独立） | 内嵌 JSON 数据读取与轻量事件缓冲 |
| `GeWuYou.GFramework.Godot` | `net10.0` | `Game`、`Game.Abstractions`、`Core.Abstractions` | Godot 4.8 `.NET` 宿主（`GodotGameHost`）、主线程 `IGameDispatcher`、场景/UI/开屏挂载、InputMap、信号绑定、节点池、Godot 存储/设置/日志 |
| `GeWuYou.GFramework.Godot.All` | `net10.0` | `Godot`、`Godot.Vfx`、`Godot.Yaml`、`Godot.Networking`、`Godot.SourceGenerators`、`Analyzers` | 面向最终 Godot 4.8 `.NET` 消费工程的一站式聚合包，一次性引入完整 Godot 运行时栈、源码生成器与静态分析器 |
| `GeWuYou.GFramework.Godot.Yaml` | `net10.0` | `Godot`、`Game.Yaml` | 可选 Godot `res://` / `user://` YAML 配置加载适配器（`GodotYamlConfigLoader`），支持编辑器直读热重载与导出构建缓存同步 |
| `GeWuYou.GFramework.Godot.Vfx` | `net10.0` | `Godot`、`Gameplay.Common` | 可选 Godot 4.8 视觉特效、图集清单与帧动画、动作演出编排、局部顿帧/镜头震动、世界飘字、预算化特效池、`gl_compatibility` 着色器与零 SDK 分层立绘 |
| `GeWuYou.GFramework.Ecs.Arch` | `net8.0;net9.0;net10.0` | `Core`、`Ecs.Arch.Abstractions` | Arch ECS 运行时（`ArchEcsModule`、`ArchRuntime`、`AddArch`），支持三阶段更新与确定性关闭 |
| `GeWuYou.GFramework.Networking` | `net8.0;net9.0;net10.0` | `Networking.Abstractions` | 引擎无关的主机席位权威、零反射 JSON 封包编解码与内存环回传输 |
| `GeWuYou.GFramework.Godot.Networking` | `net10.0` | `Networking.Abstractions` | 独立的 Godot 4.8 ENet 对等传输适配器，不修改 `SceneTree` 多人状态 |
| `GeWuYou.GFramework.Networking.Steam` | `net8.0;net9.0;net10.0` | `Networking.Abstractions` | 引擎无关的 Steamworks 对等传输、大厅平台、原生库解析器与本机回环测试运行时 |
| `GeWuYou.GFramework.Testing` | `net8.0;net9.0;net10.0` | `Core`、`Core.Abstractions`、`Game`、`Game.Abstractions` | 测试框架无关、兼容 NativeAOT 的测试替身与宿主（`TestArchitectureHarness`、`ManualTimeSource`、可注入故障的 `InMemoryStorage`、`EventRecorder<TEvent>`、`InMemorySettingsRepository`） |

### 抽象契约包（`.Abstractions`）

纯领域层或共享接口类库可直接引用对应的 `.Abstractions` 包，避免依赖具体运行时实现。

| 包 ID | 目标框架 | 用途 |
| --- | --- | --- |
| `GeWuYou.GFramework.Core.Abstractions` | `netstandard2.1` | Core 生命周期、DI、事件总线、状态、协程、资源、暂停、对象池与本地化接口契约 |
| `GeWuYou.GFramework.Cqrs.Abstractions` | `netstandard2.1` | CQRS 请求、通知、流、处理器、管道行为与 `ICqrsRuntime` 接口契约 |
| `GeWuYou.GFramework.Game.Abstractions` | `netstandard2.1` | 配置、存储、备份快照、数据与存档、设置、场景、UI、输入与模组接口契约 |
| `GeWuYou.GFramework.Ecs.Arch.Abstractions` | `netstandard2.1` | Arch ECS 运行时、系统生命周期与统计快照接口契约 |
| `GeWuYou.GFramework.Networking.Abstractions` | `netstandard2.1` | 对等传输、封包编解码、大厅与主机席位权威接口契约 |

### 编译期工具包（源码生成器与静态分析器）

::: warning 仅安装在消费项目中
切勿从运行时库、契约库或聚合包传递引用 `*.SourceGenerators` 或 `GeWuYou.GFramework.Analyzers`。以下五个包均面向 `netstandard2.0`，仅在 C# 编译期运行（`PrivateAssets="all"`），不引入运行时程序集。
:::

| 包 ID | 目标框架 | 用途 |
| --- | --- | --- |
| `GeWuYou.GFramework.Core.SourceGenerators` | `netstandard2.0` | 编译期枚举扩展方法与优先级属性生成 |
| `GeWuYou.GFramework.Cqrs.SourceGenerators` | `netstandard2.0` | 编译期 CQRS 处理器注册表生成（消除启动期程序集扫描） |
| `GeWuYou.GFramework.Game.SourceGenerators` | `netstandard2.0` | 由 JSON Schema 生成强类型 C# 配置加载器 |
| `GeWuYou.GFramework.Godot.SourceGenerators` | `netstandard2.0` | Godot 项目元数据、强类型节点查找、信号绑定、场景包装器与导出集合自动注册 |
| `GeWuYou.GFramework.Analyzers` | `netstandard2.0` | 零运行时依赖的 Roslyn 静态分析器（`GF_Size_*`、`GF_Arch_*`、`GF_Life_*`、`GF_Godot_*`、`GF_Reflect_001`、`GF_Det_001`、`GF_Config_001`），通过 `.editorconfig` 配置 |

### 命令行安装示例

```bash
# 最小纯 C# 宿主
dotnet add package GeWuYou.GFramework.Core

# 完整引擎无关运行时组合（Core + Cqrs + Game）
dotnet add package GeWuYou.GFramework

# Godot 4.8 .NET 一站式聚合包（Godot + Vfx + Yaml + Networking + SourceGenerators + Analyzers）
dotnet add package GeWuYou.GFramework.Godot.All

# 或按需组合 Godot 4.8 .NET 项目（自动带入 Game 与 Core）
dotnet add package GeWuYou.GFramework.Godot
dotnet add package GeWuYou.GFramework.Godot.SourceGenerators
dotnet add package GeWuYou.GFramework.Analyzers

# 测试项目辅助包（测试框架无关、兼容 AOT）
dotnet add package GeWuYou.GFramework.Testing
```

`Game` 会传递带入 `Core`，`Godot` 会传递带入 `Game`（以及 `Core`）。`Cqrs`、`Game.Yaml`、`Godot.Yaml`、`Godot.Vfx`、`Ecs.Arch`、`Networking`、`Godot.Networking` 与 `Networking.Steam` 均需按需显式安装（聚合包 `GeWuYou.GFramework` 聚合了 `Core`、`Cqrs`、`Game` 与 `Game.Yaml`）。

## 环境要求 {#requirements}

| 场景 | 要求 | 说明 |
| --- | --- | --- |
| 非 Godot 运行时包 | `net8.0`、`net9.0` 或 `net10.0` | 涵盖 `Core`、`Cqrs`、`Game`、`Game.Yaml`、`Game.Harmony`、`Gameplay.*`、`Ecs.Arch`、`Networking`、`Networking.Steam`、`Testing` 与 `GeWuYou.GFramework` |
| Godot 集成包 | `net10.0` + **Godot .NET 4.8** | 适用于 `GeWuYou.GFramework.Godot`、`GeWuYou.GFramework.Godot.All`、`GeWuYou.GFramework.Godot.Yaml`、`GeWuYou.GFramework.Godot.Vfx` 与 `GeWuYou.GFramework.Godot.Networking` |
| 构建本仓库或运行 `Samples/` | .NET SDK `10.0.403`（或 `10.0.4xx` 功能带内较新补丁） | 由仓库根目录 `global.json` 规定（`rollForward: "latestPatch"`） |
| 独立 Python 开发工具（`tools/gframework-game-tools`） | Python 3.11+（仅标准库） | 可选；详见[开发工具集](../tools/index.md) |

现有 Godot 4.7 或 `net8.0` / `net9.0` 的 Godot 项目，请阅读下方的[从 Godot 4.7 / 1.x 升级](#migration-godot-4-8)。

## 从 Godot 4.7 / 1.x 升级 {#migration-godot-4-8}

- **原用法**：`GeWuYou.GFramework.Godot` 与 `GeWuYou.GFramework.Godot.Networking` 的 `1.5.x` 及更早版本面向 Godot .NET 4.7.x，提供 `net8.0`、`net9.0` 与 `net10.0` 多目标框架。
- **适用条件**：
  - 仍停留在 Godot .NET 4.7.x 或 `net8.0` / `net9.0` 的项目，请继续固定在 `1.5.x`（如 `1.5.2`）；非 Godot 运行时包仍保持 `net8.0`、`net9.0` 与 `net10.0` 支持。
  - 升级到 `2.0.0` 及以上版本的 Godot 集成包时，需同步将 Godot 宿主升级至 Godot .NET 4.8，并将 Godot 项目及直接引用 Godot 集成包的项目切换为 `net10.0`。
- **迁移示例**：

```xml
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="GeWuYou.GFramework.Godot" Version="2.0.0" />
    <!-- 如需独立 ENet 传输适配器 -->
    <PackageReference Include="GeWuYou.GFramework.Godot.Networking" Version="2.0.0" />
  </ItemGroup>
</Project>
```

```ini
; project.godot
config/features=PackedStringArray("4.8", "C#")
```

完成升级后，可按[接入 Godot](../tutorials/godot-integration.md)核对场景装配与冒烟验证流程。

## 编译期生成、静态分析与全局导入 {#generators}

### Roslyn 源码生成器

按所用能力在消费项目中加入对应 `.SourceGenerators` 包。完整特性清单与生成入口见[源码生成器指南](../source-generators/index.md)，涵盖枚举扩展、优先级属性、JSON Schema 配置、CQRS 处理器注册表以及 Godot 节点/信号/场景辅助生成。

### 静态分析器

安装 `GeWuYou.GFramework.Analyzers`，即可通过 `.editorconfig` 在编译期约束单文件与 `partial` 类型规模（`GF_Size_001`–`003`）、命名空间分层边界（`GF_Arch_001`）、组合根纪律（`GF_Arch_002`）以及资源租约/订阅/`SynchronizationContext` 安全（`GF_Life_001`–`003`）。详见[静态分析器指南](../analyzers/index.md)。

### 可选包级全局导入

NuGet 消费者可在 `.csproj` 中开启包提供的传递全局导入，并在发生命名冲突时排除单个命名空间：

```xml
<PropertyGroup>
  <EnableGFrameworkGlobalUsings>true</EnableGFrameworkGlobalUsings>
</PropertyGroup>

<ItemGroup>
  <GFrameworkExcludedUsing Include="GFramework.Core.Extensions" />
</ItemGroup>
```

## 下一步 {#next}

<NextStepCards :columns="2" :items='[{"badge":"上手","title":"5 分钟快速开始","description":"运行 Samples/MinimalApp，对照阅读 Program.cs 与 OrderArchitecture.cs。","href":"/getting-started/quick-start.html"},{"badge":"Godot 4.8","title":"接入 Godot","description":"在 Godot 4.8 .NET 中装配 GodotGameHost、强类型 UI 页面与资源索引。","href":"/tutorials/godot-integration.html"}]' />
