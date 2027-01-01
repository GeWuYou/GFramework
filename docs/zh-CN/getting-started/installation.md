---
title: "安装与选包"
description: "通过 GeWuYou.GFramework.Godot.All 一行命令起步，或按需组合 GFramework v5.0 全部 NuGet 包、分析器预设、独立控制台日志与 .NET 10 / Godot 4.8 环境要求。"
packages: ["GeWuYou.GFramework.Godot.All", "GeWuYou.GFramework", "GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Godot.Acceptance", "GeWuYou.GFramework.Game.Modding", "GeWuYou.GFramework.Testing", "GeWuYou.GFramework.Analyzers"]
host: ".NET 10 & Godot 4.8 .NET"
key_apis: ["GFrameworkAnalyzerPreset", "EnableGFrameworkGlobalUsings", "GFrameworkExcludedUsing", "Architecture", "GodotGameHost"]
difficulty: "beginner"
---

# 安装与选包 {#overview}

GFramework v5.0 在 `GeWuYou.GFramework.*` 命名空间下发布统一面向 `net10.0` 的细粒度 NuGet 包。不管你是想**一行命令把 Godot 4 全家桶装齐**，还是只想给纯 C# 规则库挑一个零依赖的小模块，都可以按下面步骤快速配好。

## Godot 4.8 .NET 玩家：一行命令直接起步 {#godot-one-line}

如果你正在开发一个 Godot 4.8 `.NET`（`net10.0`）游戏，不需要一个个核对十几个子包。直接在你的 Godot 游戏工程目录执行这一行：

```bash
dotnet add package GeWuYou.GFramework.Godot.All
```

这一条引用会自动把最终 Godot 游戏工程最常用的整套能力打包带齐：

- **运行时栈**：`Godot`（含传递带入的 `Game` 与 `Core`）、`Godot.Acceptance`（验收隔离、开发脚本、UI 可读性探针与调试控制台）、`Godot.Vfx`（特效/立绘/顿帧）以及 `Godot.Networking`（ENet 传输适配）。如需加载 YAML 配置表，按需额外安装 `GeWuYou.GFramework.Godot.Yaml`（保持默认元包不引入 `YamlDotNet`）。
- **编译期提效与护栏**：`Game.SourceGenerators`（Schema 配置与 `[GenerateSettingsData]`）、`Godot.SourceGenerators`（强类型节点、信号、`InputActions` 与 `LocalizationKeys` 常量生成，通过 `RegisterPostInitializationOutput` 实现零运行时 DLL）与 `GeWuYou.GFramework.Analyzers`（Roslyn 静态检查 + 8 项内置 CodeFix + 随包被动分发的 NuGet AI 技能）。

紧接着，在游戏工程的 `.csproj` 里加上一行推荐的严格分析器预设，让编译器从第一天起就替你挡住反射、确定性、主线程与生命周期坑：

```xml
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="GeWuYou.GFramework.Godot.All" Version="5.5.0" />
  </ItemGroup>
</Project>
```

::: tip 什么时候不要装 `Godot.All`？
如果你的解决方案拆成了**纯 C# 玩法核心库（`MyGame.Core`）** + **Godot 表现工程（`MyGame.Godot`）**，请只把 `GeWuYou.GFramework.Godot.All` 装在 `MyGame.Godot` 里；`MyGame.Core` 保持只引用 `GeWuYou.GFramework.Core`（或 `*.Abstractions` / `Gameplay.*`），这样你的核心规则单测依然可以零 Godot 毫秒级运行。
:::

## 选包决策树 {#decision-tree}

还不确定自己的项目该装哪些包？沿着下面这张决策树走一遍就能定下来：

```mermaid
flowchart TD
    Start["你正在构建什么项目？"] --> Q1{"需要 Godot 4.8 .NET 引擎集成吗？"}
    Q1 -- "是 (net10.0)" --> GodotChoice{"希望一行引入完整 Godot 组合吗？"}
    GodotChoice -- "是（推荐默认）" --> GodotAll["安装 GeWuYou.GFramework.Godot.All"]
    GodotChoice -- "否（精细裁剪）" --> Godot["安装 GeWuYou.GFramework.Godot"]
    Godot --> GodotOpt["按需追加：Godot.Yaml / Godot.Vfx / Godot.SourceGenerators / Analyzers"]
    Godot --> GodotNet{"需要多人联机吗？"}
    GodotNet -- "ENet" --> AddEnet["追加 GeWuYou.GFramework.Networking + Godot.Networking"]
    GodotNet -- "Steam" --> AddSteam["追加 GeWuYou.GFramework.Networking + Networking.Steam"]
    Q1 -- "否 (net10.0)" --> Q2{"需要配置、存档、模组或 UI/场景路由吗？"}
    Q2 -- "是" --> GameOrMeta{"同时需要开箱即用的 CQRS 吗？"}
    GameOrMeta -- "是" --> Meta["安装聚合包 GeWuYou.GFramework"]
    GameOrMeta -- "否" --> Game["安装 GeWuYou.GFramework.Game"]
    Q2 -- "否" --> Q3{"需要 Architecture 生命周期、事件、状态机或协程吗？"}
    Q3 -- "是" --> Core["安装 GeWuYou.GFramework.Core"]
    Core --> CoreOpt["按需追加：Cqrs / Ecs.Arch / Networking / Analyzers"]
    Q3 -- "否（零 DI / 零框架依赖）" --> Gameplay["独立安装 Gameplay.Stats / Timing / Grid / Common"]
```

## 按需组合：完整 NuGet 包目录 {#packages}

### 运行时包与聚合包 {#runtime-packages}

上层运行时会自动传递拉取它依赖的下层核心运行时（`Game` 带入 `Core`，`Godot` 带入 `Game` 与 `Core`），其余可选子系统均保持显式按需安装：

| 包 ID | 目标框架 | 直接依赖 | 职责说明 |
| --- | --- | --- | --- |
| `GeWuYou.GFramework.Godot.All` | `net10.0` | `Godot`、`Godot.Acceptance`、`Godot.Vfx`、`Godot.Networking`、`Game.SourceGenerators`、`Godot.SourceGenerators`、`Analyzers` | **Godot 4.8 一站式聚合包**：单条引用带齐 Godot 运行时、验收工具、源码生成器与静态分析器 |
| `GeWuYou.GFramework` | `net10.0` | `Core`、`Cqrs`、`Cqrs.Abstractions`、`Game` | **引擎无关聚合包**：一次性引入 `Core` + `Cqrs` + `Game`（保持默认 AOT 洁净；按需额外安装 `Game.Yaml` 或 `Game.Modding`） |
| `GeWuYou.GFramework.Core` | `net10.0` | `Core.Abstractions` | `Architecture` 生命周期与 DI 编排、`IEventBus`、HFSM `StateMachine`、`BindableProperty<T>`、`Store<TState>`、协程、资源租约、暂停栈、泛型 `ObjectPool<T>`、BCP-47/CLDR 本地化、`Option`/`Result`（NativeAOT 兼容） |
| `GeWuYou.GFramework.Cqrs` | `net10.0` | `Cqrs.Abstractions`、`Core.Abstractions` | 零反射 `ICqrsRuntime`、命令、查询、通知、流式处理（`IAsyncEnumerable<T>`）、显式强类型注册、性能与可观测性管道行为（NativeAOT 兼容） |
| `GeWuYou.GFramework.Game` | `net10.0` | `Core`、`Game.Abstractions` | `ConfigRegistry`、内容包、版本化存档（`VersionedDocumentStore<T>`、`SaveCatalogStore<TEntry, TPayload>`、`GuardedSaveWorkflow`、`ScopedStorage`）、玩家设置（`SettingsModel<UnifiedSettingsDataRepository>`、`SettingsSystem`）、UI/场景/输入路由（零 `YamlDotNet` 依赖，NativeAOT 兼容） |
| `GeWuYou.GFramework.Game.Modding` | `net10.0` | `Game`、`Game.Abstractions` | 独立桌面代码模组宿主（`GameModHost`、`CodeModAdmission`、`GameModLoadContext`），与纯 AOT 核心解耦 |
| `GeWuYou.GFramework.Game.Yaml` | `net10.0` | `Game`、`Core`、`Game.Abstractions`、`Core.Abstractions` | 可选 YAML 配置加载（`YamlConfigLoader`、`GameConfigBootstrap`）、JSON Schema 与跨表校验、热重载与多内容包 YAML 补丁（`ContentCatalogLoader`） |
| `GeWuYou.GFramework.Game.Harmony` | `net10.0` | `Game.Modding` | 面向运行时代码模组的 Harmony 方法补丁桥接 |
| `GeWuYou.GFramework.Gameplay.Stats` | `net10.0` | 无（完全独立） | 引擎无关的有序属性求值引擎与带脏标记缓存的 `StatContainer` |
| `GeWuYou.GFramework.Gameplay.Timing` | `net10.0` | 无（完全独立） | 固定步长模拟时钟、动作输入缓冲 `InputBuffer<T>` 与土狼时间 `CoyoteTime` |
| `GeWuYou.GFramework.Gameplay.Grid` | `net10.0` | 无（完全独立） | 网格坐标与距离计算 |
| `GeWuYou.GFramework.Gameplay.Common` | `net10.0` | 无（完全独立） | 层级玩法标签（`GameplayTag` / `GameplayTagSet` / `GameplayTagQuery`）、`DirtyFlushDebouncePolicy` 自动存档防抖、零反射内嵌 JSON 数据读取与轻量事件缓冲 |
| `GeWuYou.GFramework.Godot` | `net10.0` | `Game`、`Game.Abstractions`、`Core.Abstractions` | Godot 4.8 `.NET` 宿主（`GodotGameHost`、`GodotRuntimeOptions`）、主线程 `IGameDispatcher`、场景/UI 路由、`GodotThreadedResourceLoader`、`GodotUiInputBridge`、`GodotSafeAreaContainer`、音频/设置/存储/日志 |
| `GeWuYou.GFramework.Godot.Acceptance` | `net10.0` | `Godot`、`Game`、`Core` | 运行时验收隔离（`GodotAcceptance`）、开发脚本回放、UI 可读性探针与调试控制台覆盖层 |
| `GeWuYou.GFramework.Godot.Testing` | `net10.0` | `Godot`、`Testing` | 无头 Godot 场景树驱动与原生输入测试辅助包 |
| `GeWuYou.GFramework.Godot.Yaml` | `net10.0` | `Godot`、`Game.Yaml` | 可选 Godot `res://` / `user://` YAML 配置加载适配器（`GodotYamlConfigLoader`），支持编辑器直读热重载、导出包经由 `GodotReadOnlyFileProvider` 零拷贝直读 `res://` 及可选运行时缓存同步 |
| `GeWuYou.GFramework.Godot.Vfx` | `net10.0` | `Godot`、`Gameplay.Common` | 可选 Godot 4.8 视觉特效、图集清单与帧动画、动作演出、顿帧/镜头震动、世界飘字、`gl_compatibility` 着色器与零 SDK 分层立绘 |
| `GeWuYou.GFramework.Ecs.Arch` | `net10.0` | `Core`、`Ecs.Arch.Abstractions` | Arch ECS 运行时（`ArchEcsModule`、`ArchRuntime`、五阶段更新、`ArchCommandBuffer`、暂停门控与多世界注册表，NativeAOT 兼容） |
| `GeWuYou.GFramework.Networking` | `net10.0` | `Networking.Abstractions` | 引擎无关的主机席位权威、零反射 JSON 封包编解码与内存环回传输（NativeAOT 兼容） |
| `GeWuYou.GFramework.Godot.Networking` | `net10.0` | `Networking.Abstractions` | 独立的 Godot 4.8 ENet 对等传输适配器，不修改 `SceneTree` 多人状态 |
| `GeWuYou.GFramework.Networking.Steam` | `net10.0` | `Networking.Abstractions` | 引擎无关的 Steamworks 对等传输、大厅（含私有大厅与聊天）、Steam Cloud 云存档（`SteamCloudStorage`）、成就/统计、SDR 就绪检测与本机回环测试运行时 |

### 抽象契约包（`.Abstractions`） {#abstraction-packages}

如果你在维护一个纯领域类库或 Mod SDK 共享接口层，只引用对应的 `.Abstractions` 包即可，完全不会把运行时实现拉进来：

| 包 ID | 目标框架 | 用途 |
| --- | --- | --- |
| `GeWuYou.GFramework.Core.Abstractions` | `net10.0` | Core 生命周期、DI、事件总线、状态、协程、全异步 `IStorage` / `StorageSnapshot`、资源、暂停、对象池与本地化接口契约 |
| `GeWuYou.GFramework.Cqrs.Abstractions` | `net10.0` | CQRS 请求、通知、流、处理器、管道行为与 `ICqrsRuntime` 接口契约 |
| `GeWuYou.GFramework.Game.Abstractions` | `net10.0` | 配置、数据与存档、设置、场景、UI、输入与模组接口契约 |
| `GeWuYou.GFramework.Ecs.Arch.Abstractions` | `net10.0` | Arch ECS 运行时、系统生命周期与统计快照接口契约 |
| `GeWuYou.GFramework.Networking.Abstractions` | `net10.0` | 对等传输、封包编解码、大厅与主机席位权威接口契约 |

### 编译期工具包（源码生成器与静态分析器） {#compile-time-packages}

::: warning 仅安装在最终消费项目中
不要在共享契约库里指望传递 `*.SourceGenerators` 或 `GeWuYou.GFramework.Analyzers`。以下五个包均面向 `netstandard2.0`，通过 `RegisterPostInitializationOutput` 自动注入 `internal` 编译期特性（零运行时 DLL），只在 C# 编译期运行（`PrivateAssets="all"`）。（如果你安装了 `GeWuYou.GFramework.Godot.All`，它已显式转发 `Game.SourceGenerators`、`Godot.SourceGenerators` 与 `Analyzers`。）
:::

| 包 ID | 目标框架 | 用途 |
| --- | --- | --- |
| `GeWuYou.GFramework.Core.SourceGenerators` | `netstandard2.0` | 编译期枚举扩展方法与优先级属性生成 |
| `GeWuYou.GFramework.Cqrs.SourceGenerators` | `netstandard2.0` | 编译期 CQRS 处理器注册表生成（消除启动期程序集扫描，支持 NativeAOT） |
| `GeWuYou.GFramework.Game.SourceGenerators` | `netstandard2.0` | 由 JSON Schema 生成强类型 C# 配置加载器与 `[GenerateSettingsData]` |
| `GeWuYou.GFramework.Godot.SourceGenerators` | `netstandard2.0` | Godot 项目元数据、`InputActions` 常量、强类型节点查找、信号绑定、场景包装器与导出集合自动注册 |
| `GeWuYou.GFramework.Analyzers` | `netstandard2.0` | 零运行时依赖的 Roslyn 静态分析器、8 项内置 CodeFix、被动打包的 NuGet AI 能力地图与技能包以及 `GodotStrict`/`CoreAot`/`GodotGameStrict` 预设 |

### 测试替身包（`GeWuYou.GFramework.Testing`） {#testing-package}

**`GeWuYou.GFramework.Testing`**（`net10.0`）是不绑定任何测试框架（NUnit、xUnit、MSTest、TUnit 都能用）且兼容 NativeAOT 的测试辅助包：

- `TestArchitectureHarness`：一行启动静默日志的隔离 `Architecture`，测试结束自动清理。
- `ManualTimeSource`：同时实现 BCL `TimeProvider`、`ITimeSource` 与 `ITimeProvider`，用 `Advance(...)` / `StepFrames(...)` 精确推演冷却与协程，彻底告别 `Task.Delay` 抖动测试。
- `InMemoryStorage`：完整实现全异步 `IStorage` 契约（含一等 `StorageSnapshot` 读写与原子独占新建），内置 `FailNext(...)` / `FaultInjector` 故障注入，用来模拟磁盘满或存档写入中途失败。
- `EventRecorder<TEvent>` 与 `InMemorySettingsRepository`：零样板录制总线事件与内存设置。

### 常用命令行安装组合 {#cli-examples}

```bash
# 1. Godot 4.8 .NET 游戏（推荐一站式）
dotnet add package GeWuYou.GFramework.Godot.All

# 2. Godot 4.8 .NET 游戏（按需精简组合）
dotnet add package GeWuYou.GFramework.Godot
dotnet add package GeWuYou.GFramework.Godot.SourceGenerators
dotnet add package GeWuYou.GFramework.Analyzers

# 3. 最小纯 C# 核心（控制台应用别忘了显式加控制台日志包，见下文）
dotnet add package GeWuYou.GFramework.Core

# 4. 完整引擎无关运行时组合（Core + Cqrs + Game）
dotnet add package GeWuYou.GFramework

# 5. 多人联机（ENet 或 Steam，可单独或同时搭配使用）
dotnet add package GeWuYou.GFramework.Networking
dotnet add package GeWuYou.GFramework.Networking.Steam

# 6. 单元测试工程（无需依赖 Godot）
dotnet add package GeWuYou.GFramework.Testing
```

## 静态分析器预设与 8 项自动修复 {#analyzers}

安装 `GeWuYou.GFramework.Analyzers`（或 `GeWuYou.GFramework.Godot.All`）后，你不需要从零手写几十行 `.editorconfig`。在 `.csproj` 中设置 `<GFrameworkAnalyzerPreset>` 即可一键启用内置 `.globalconfig` 预设（优先级为 `global_level = -10`，你项目自己的 `.editorconfig` 永远可以覆盖它）：

```xml
<PropertyGroup>
  <!-- 可选：GodotStrict、CoreAot、GodotGameStrict，或分号组合 -->
  <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
</PropertyGroup>
```

| 预设名 | 适用工程 | 核心护栏 |
| --- | --- | --- |
| **`GodotStrict`** | Godot 4.8 表现层与宿主工程 | 将组合根越界（`GF_Arch_002`）、句柄/租约泄漏与主线程 `ConfigureAwait(false)`（`GF_Life_001..003`）及 `SetAnchorsPreset`（`GF_Godot_001`）升为编译错误；同时开启硬编码输入动作（`GF_Godot_002`）、内联主题覆写（`GF_Godot_003`）、`_Process`/`_PhysicsProcess` 热路径堆分配与资源加载警告（`GF_Godot_004`）、硬编码本地化键（`GF_Godot_005`）与直接 `System.IO.File` 写入警告（`GF_Godot_006`） |
| **`CoreAot`** | 纯 C# 领域核、模拟库、NativeAOT 工程 | 开启编译期反射门禁（`GF_Reflect_001` 设为错误），开启确定性守卫（`GF_Det_001` 拦截 `Random`/`DateTime.Now`/`Guid.NewGuid`），并严格执行分层边界与句柄释放规则 |
| **`GodotGameStrict`** | 完整 Godot 4.8 + NativeAOT 正式游戏仓库 | 同步将反射门禁（`GF_Reflect_001`）、确定性（`GF_Det_001`）、架构分层（`GF_Arch_001..002`）、生命周期（`GF_Life_001..003`）、配置检查（`GF_Config_001`）与 Godot 规则（`GF_Godot_001..006`）设为 `error`，并启用 `GF_Size_003` 警告 |

在 Rider / Visual Studio / VS Code C# Dev Kit 中，针对 8 类高频诊断可以直接按快捷键一键自动修复（CodeFix）：`GF_Godot_001`（改写为 `SetAnchorsAndOffsetsPreset`）、`GF_Godot_002`（替换为生成的 `InputActions.<Constant>`）、`GF_Godot_005`（替换为生成的 `LocalizationKeys.<Constant>`）、`GF_Life_001`（捕获或提取 `using var` 资源租约）、`GF_Life_002`（捕获句柄或显式 `_ =`）、`GF_Life_003`（移除 `.ConfigureAwait(false)`）、`GF_Det_001`（改写为 `TimeProvider`/`DeterministicRandom` 或可审计 `#pragma`）以及 `GF_Common_001`（自动补全 `partial`）。完整规则清单见 [静态分析器指南](../analyzers/index.md)。

## 独立控制台应用的日志包 {#console-logging}

`GeWuYou.GFramework.Core` **不传递引用 `Microsoft.Extensions.Logging.Console`**，也不在 `Architecture` 内部默认挂载控制台输出线程。

为什么要这样改？因为 Godot 游戏用的是 `GodotLoggerProvider`，移动端和 NativeAOT 应用根本不需要控制台后台线程——把它剥离出来能让发布包更瘦、启动更干净。

如果你正在写一个**独立的 .NET 控制台应用或工具**，希望在终端看到日志输出，只需两步显式补上：

```bash
dotnet add package Microsoft.Extensions.Logging.Console
```

```csharp
using GFramework.Core.Architectures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

internal sealed class MyConsoleArchitecture : Architecture
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddLogging(builder => builder.AddSimpleConsole());
        // 注册你的其他游戏服务……
    }
}
```

## 环境与 SDK 要求 {#requirements}

| 场景 | 要求 | 说明 |
| --- | --- | --- |
| 全部运行时、`.Abstractions` 与 `Testing` 包 | `net10.0` | 涵盖 `Core`、`Cqrs`、`Game`、`Game.Modding`、`Game.Yaml`、`Game.Harmony`、`Gameplay.*`、`Ecs.Arch`、`Networking`、`Networking.Steam`、`Testing`、`GeWuYou.GFramework` 及全部 `*.Abstractions` |
| Godot 集成包 | `net10.0` + **Godot .NET 4.8** | 适用于 `GeWuYou.GFramework.Godot.All`、`Godot`、`Godot.Acceptance`、`Godot.Testing`、`Godot.Yaml`、`Godot.Vfx` 与 `Godot.Networking` |
| 源码生成器与静态分析器 | `netstandard2.0`（仅编译期） | 零运行时 DLL，仅在 Roslyn 编译期运行 |
| 构建本仓库或运行 `Samples/` | .NET SDK `10.0.403`（或 `10.0.4xx` 功能带内较新补丁） | 由仓库根目录 `global.json` 规定（`rollForward: "latestPatch"`） |
| 独立 Python 开发工具（`tools/gframework-game-tools`） | Python 3.11+（`gframework-game-tools 2.1.1` / `gft` CLI） | 可选；详见[开发工具集](../tools/index.md) |

## 从 Godot 4.7 / 1.x 升级 {#migration-godot-4-8}

- **原用法**：`GeWuYou.GFramework.Godot` 与 `GeWuYou.GFramework.Godot.Networking` 的 `1.5.x` 及更早版本面向 Godot .NET 4.7.x 多目标构建。
- **适用条件**：
  - 仍停留在 Godot .NET 4.7.x 的项目，请继续固定在 `1.5.x`（如 `1.5.2`）；需停留在旧 `.NET` 目标框架的项目可继续停留在 `v4.x` 系列。
  - 升级到 **`v5.0.0`** 需全量使用 **`.NET 10`（`net10.0`）**，Godot 集成包同步要求 **Godot .NET 4.8**。
- **迁移示例**：

```xml
<Project Sdk="Godot.NET.Sdk/4.8.0">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>
  </PropertyGroup>
  <ItemGroup>
    <!-- 推荐一站式聚合包，或按需单独引用 GeWuYou.GFramework.Godot -->
    <PackageReference Include="GeWuYou.GFramework.Godot.All" Version="5.5.0" />
  </ItemGroup>
</Project>
```

```ini
; project.godot
config/features=PackedStringArray("4.8", "C#")
```

完成升级后，可按 [接入 Godot](../tutorials/godot-integration.md) 核对场景装配与冒烟验证流程；若从 v4.x 升级到 v5.0.0，请对照 [v5.0.0 迁移指南](../guides/migration-v5.md)。

## 可选包级全局导入 {#generators}

如果你希望在项目中减少高频 `using`，可以在 `.csproj` 中开启包提供的传递全局导入，并在发生命名冲突时单独排除某个命名空间：

```xml
<PropertyGroup>
  <EnableGFrameworkGlobalUsings>true</EnableGFrameworkGlobalUsings>
</PropertyGroup>

<ItemGroup>
  <GFrameworkExcludedUsing Include="GFramework.Core.Extensions" />
</ItemGroup>
```

完整的源码生成器特性与生成入口清单请参阅 [源码生成器指南](../source-generators/index.md)。

## 常见踩坑 {#pitfalls}

- **控制台程序没有任何日志输出**：`GeWuYou.GFramework.Core` 不隐式携带 `Microsoft.Extensions.Logging.Console`。请按上方[独立控制台应用的日志包](#console-logging)显式安装包并调用 `builder.AddSimpleConsole()`。
- **在共享类库里装了 `Godot.All` 导致单元测试工程需要 `Godot.NET.Sdk`**：把 `Godot.All` 只装在最终 Godot 启动工程，共享玩法核只引 `Core` / `*.Abstractions` / `Gameplay.*`，测试工程装 `GeWuYou.GFramework.Testing`。
- **明明在 `.csproj` 里配置了 `<GFrameworkAnalyzerPreset>` 却想关掉其中某条规则**：完全不用放弃整套预设。预设的 `global_level = -10`，只要在你项目根目录的 `.editorconfig` 中写 `dotnet_diagnostic.GF_Godot_003.severity = none` 就能精确覆盖单条规则。

## 下一步 {#next}

<NextStepCards :columns="2" :items='[{"badge":"动手跑通","title":"5 分钟快速开始","description":"运行 Samples/MinimalGameLoop，亲手体验响应式状态、战斗事件订阅与状态机流转。","href":"/getting-started/quick-start.html"},{"badge":"Godot 实战","title":"制作 Godot 小游戏","description":"基于 GeWuYou.GFramework.Godot.All 搭建完整的 Godot 4 项目骨架与零引擎单测。","href":"/tutorials/godot-complete-project.html"},{"badge":"深入护栏","title":"静态分析器指南","description":"查看全部 GF_* 诊断规则、CodeFix 修复动作与分层 .editorconfig 模板。","href":"/analyzers/index.html"},{"badge":"v5 升级","title":"v5.0.0 迁移指南","description":"逐项对照 v5.0.0 破坏性变更、97 条统一诊断 ID 映射与升级检查表。","href":"/guides/migration-v5.html"}]' />
