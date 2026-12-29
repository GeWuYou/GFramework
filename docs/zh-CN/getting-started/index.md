---
title: "入门总览"
description: "3 分钟看懂 GFramework v5.0 适合什么游戏、不适合什么场景，并按 Godot 4 游戏开发、纯 .NET 10 规则核或 v4.x 升级三条路线快速起步。"
packages: ["GeWuYou.GFramework.Godot.All", "GeWuYou.GFramework.Core", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Testing"]
host: ".NET 10 & Godot 4.8 .NET"
key_apis: ["Architecture", "AddComponent", "GodotGameHost", "IEventBus", "StateMachine", "TestArchitectureHarness"]
difficulty: "beginner"
---

# 欢迎来到 GFramework v5.0 {#overview}

如果你正在用 **Godot 4（C#）** 或 **纯 .NET** 做一个中小型以上的游戏，大概迟早会遇到同一批头疼的问题：Autoload 单例越写越胖、场景切来切去状态散落一地、暂停菜单叠加设置窗口后时间恢复乱套、存档版本升级怕把玩家旧档读坏，或者想给战斗公式写个单元测试却发现代码死死绑在 `Node` 上跑不起来。

**GFramework v5.0** 就是为了把这些“游戏做到中后期一定会撞上的工程难题”提前整理干净而设计的模块化 C# 框架。它不会接管你的引擎，也不会强迫你把每个普通类都改写成框架子类；你需要哪一层，就只引入哪一层。

## 3 分钟看懂：适合什么游戏，不适合什么场景 {#fit}

在装包之前，先坦诚地判断一下 GFramework 是否契合你手头这个项目：

| 维度 | 非常适合 GFramework v5.0 | 不一定需要 / 建议保持简单 |
| --- | --- | --- |
| **项目规模与生命周期** | 完整独立游戏、多场景/多周目/带存档与设置系统的商业项目、需要长期维护或支持 DLC/模组的作品 | 48 小时 Game Jam 原型、单场景几百行代码的小实验（直接写原生 Godot 脚本更快） |
| **代码与测试诉求** | 希望把核心规则抽成纯 C# 类库、用 `dotnet test` 毫秒级验证战斗/经济/存档逻辑，同时在 Godot 中平滑接线 | 纯 GDScript 团队，或不打算使用 C# 静态类型与自动化测试的项目 |
| **引擎边界偏好** | 认同“**Godot 管场景、物理和渲染；C# 架构管状态、流程、存档和输入手感**”的清晰分工 | 希望框架把 Godot 节点树完全包掉、做成另一套自研引擎壳的场景 |
| **运行形态** | Godot 4.8 `.NET`（`net10.0`）游戏、纯 `.NET 10` 确定性模拟/联机权威服、彻底零反射的 NativeAOT 核心库 | 仍停留在 Godot 3.x 或不打算升级到 Godot 4.8 `.NET`（Godot 4.7 请固定 `1.5.x` 集成包） |

::: tip 一句话判断标准
如果你的游戏只需要一个角色在单屏里跑跳，原生 Godot 已经足够优雅；一旦你开始写**主菜单 + HUD + 暂停叠加设置 + 版本化存档 + 多输入设备手柄字形 + 脱离引擎可测的核心逻辑**，GFramework v5.0 能帮你省下大量返工时间。
:::

## 三条起步路线：找到最适合你的起点 {#tracks}

别试图一口气看完所有模块。根据你现在的目标，直接选下面三条路线之一：

### 路线 1：Godot 4.8 .NET 游戏开发（最常见） {#track-godot}

想在 Godot 4.8 C# 工程里开箱即用整套运行时、验收工具、源码生成器和编译期护栏？

1. 安装一站式聚合包 **`GeWuYou.GFramework.Godot.All`**，并在 `.csproj` 中开启 `<GFrameworkAnalyzerPreset>GodotGameStrict</GFrameworkAnalyzerPreset>`（或 `GodotStrict`）（详见[安装与选包](./installation.md#godot-one-line)）。
2. 先花 5 分钟跑一遍纯 C# 的 [5 分钟快速开始](./quick-start.md)，建立对 `Architecture`、响应式状态、`IEventBus` 和 `StateMachine` 的手感。
3. 接着跟着 [接入 Godot](../tutorials/godot-integration.md) 和 [制作 Godot 小游戏](../tutorials/godot-complete-project.md)，把场景路由、异步加载、手柄输入桥接、设置、存档和零引擎单元测试全部串起来。

### 路线 2：纯 .NET 模拟、服务端或独立规则核 {#track-dotnet}

想写零引擎依赖的战斗数值核、回合制推演器、联机房间权威服，或者要发布 NativeAOT 二进制？

1. 只装 **`GeWuYou.GFramework.Core`**（需要存档/设置/配置再加 `GeWuYou.GFramework.Game`，需要隔离代码模组加 `GeWuYou.GFramework.Game.Modding`；只需纯算法甚至可以只装零 DI 的 `GeWuYou.GFramework.Gameplay.*`）。
2. 如果你计划做 NativeAOT 或严格确定性模拟，加上 `GeWuYou.GFramework.Analyzers` 并启用 `<GFrameworkAnalyzerPreset>CoreAot</GFrameworkAnalyzerPreset>`。
3. 直接从 [5 分钟快速开始](./quick-start.md) 起步，随后按需查阅 [核心系统手册](../core/index.md)、[独立玩法规则包](../game/gameplay-packages.md) 与 [Arch ECS](../ecs/arch.md)。

### 路线 3：从 GFramework v4.x 升级 {#track-upgrade}

已经在项目里用了 v4.x？v5.0 将全部运行时与 `.Abstractions` 包收敛为单一 `net10.0` 基线，彻底清除 CQRS/JSON/网络反射回退，统一全异步 `IStorage` 与 `SettingsModel<UnifiedSettingsDataRepository>`，拆分 `Godot.Acceptance` 与 `Game.Modding`，将源码生成器切换为零运行时 DLL 的 `RegisterPostInitializationOutput`，规范化 97 条 `GF_*` 诊断 ID，并新增 2 项 Roslyn 自动修复（共 7 项）与 `GodotGameStrict` 预设。

- 直接前往 [v5.0.0 迁移指南](../guides/migration-v5.md)，照着顶部的快速升级检查表与诊断 ID 映射表完成平滑迁移。

## 一张图看懂 GFramework 的职责边界 {#mental-model}

很多新手刚接触框架时最担心的是：“引入 GFramework 之后，是不是连角色移动都要塞进框架里？”**完全不是。** GFramework 推崇非常朴素的分层心智模型：

```mermaid
flowchart TB
    subgraph Engine["表现与引擎层（Godot 4.8 节点树 / 控制台宿主）"]
        Node["角色移动 / 物理碰撞 / 动画与着色器 / 场景树节点"]
        Host["GodotGameHost / SceneRouter / GodotUiRoot / GodotUiInputBridge"]
    end

    subgraph App["游戏基础设施层（GFramework.Game + GFramework.Core）"]
        Flow["Architecture 组合根 / StateMachine 阶段流转 / PauseStackManager"]
        Infra["IEventBus / BindableProperty / VersionedDocumentStore / ISettingsSystem / ConfigRegistry"]
    end

    subgraph Domain["纯 C# 玩法规则层（零引擎依赖，毫秒级单测）"]
        Rules["战斗公式 / 波次推进 / 背包经济 / Gameplay.Stats / Gameplay.Timing"]
        Tests["GeWuYou.GFramework.Testing（TestArchitectureHarness / ManualTimeSource / InMemoryStorage）"]
    end

    Node -->|"玩家输入与碰撞事实"| Host
    Host -->|"驱动流程与状态"| Flow
    Flow -->|"编排持久化与通知"| Infra
    Flow -->|"调用纯规则"| Rules
    Infra -.->|"响应式状态 / 事件回推表现"| Node
    Tests -.->|"不启动引擎直接验证"| Rules
    Tests -.->|"注入假时间与假存储"| Infra
```

- **高频率的帧级物理与画面**（比如 `_PhysicsProcess` 里的移动、碰撞盒、粒子动画）留在 Godot 节点里，贴近引擎最快、最直觉。
- **跨场景的流程、状态、暂停、存档、设置和解耦事件**交给 GFramework，告别到处乱飞的全局静态变量。
- **核心数值与业务规则**放在纯 C# 类库里，连 Godot 编辑器都不用打开就能跑完几百个单元测试。

## 按目标直达文档 {#paths}

| 你的当前目标 | 推荐安装的包 | 推荐入口 |
| --- | --- | --- |
| 5 分钟跑通一个真实可玩的小游戏循环（波次、血量、事件与状态机） | `GeWuYou.GFramework.Core` | [5 分钟快速开始](./quick-start.md) |
| 一行命令装好 Godot 4.8 全家桶，或查阅完整选包目录 | `GeWuYou.GFramework.Godot.All` | [安装与选包](./installation.md) |
| 从零搭建一套生产级 Godot 4 项目骨架（含异步加载、手柄、存档与单测） | `GeWuYou.GFramework.Godot.All` | [制作 Godot 小游戏](../tutorials/godot-complete-project.md) |
| 把四层包依赖、组合根规则和核心机制选型彻底吃透 | 全部模块 | [架构与核心概念](./architecture-overview.md) |
| 从 v4.x 升级到 v5.0.0 | 现有包升级至 `5.0.0` | [v5.0.0 迁移指南](../guides/migration-v5.md) |
| 按纯非游戏 DI 宿主视角逐文件拆解 `Samples/MinimalApp` | `GeWuYou.GFramework.Core` | [第一个 C# 应用（7 步教程）](../tutorials/basic/index.md) |
| 按具体任务速查 API，或为 AI 编码助手配置低 Token 文档索引 | 全部模块 | [任务速查与接入指南](../guides/index.md) · [AI 文档接入](../ai-docs.md) |

## 开始前先核对三件事 {#prerequisites}

1. **全部运行时与契约包**（`Core`、`Cqrs`、`Game`、`Game.Modding`、`Game.Yaml`、`Game.Harmony`、`Gameplay.*`、`Ecs.Arch`、`Networking`、`Networking.Steam`、`Testing`、`GeWuYou.GFramework` 及全部 `*.Abstractions`）统一面向 **`net10.0`**。
2. **Godot 集成包**（`GeWuYou.GFramework.Godot.All`、`Godot`、`Godot.Acceptance`、`Godot.Testing`、`Godot.Yaml`、`Godot.Vfx` 与 `Godot.Networking`）随 **Godot .NET 4.8** 基线面向 **`net10.0`**。
3. **源码生成器与静态分析器**面向 `netstandard2.0`，通过 `RegisterPostInitializationOutput` 零运行时 DLL 注入特性，仅在最终消费项目中生效。

::: tip 还在用 Godot 4.7 或更早的 `.NET` 运行时？
如果你的宿主暂时还不打算升级到 Godot 4.8 / `.NET 10`，请先看 [从 Godot 4.7 / 1.x 升级](./installation.md#migration-godot-4-8)，确认版本固定策略后再装包。
:::

## 新手常见踩坑 {#pitfalls}

- **把 `Architecture.Services` 当成全局服务定位器到处传**：`Services` 只应该出现在组合根（比如你的 `GameArchitecture` 或 `GodotGameHost`）里；普通游戏系统请直接用构造函数注入协作依赖。启用 `GeWuYou.GFramework.Analyzers` 后，`GF_Arch_002` 会在编译期帮你守住这条底线。
- **一上来就把每帧移动逻辑塞进 CQRS 命令或事件总线**：CQRS 适合“开始新局”“购买道具”“保存存档”这类低频、需要校验和审计的业务意图；每帧 60 次的移动输入直接留在 Godot 节点或 ECS 系统里就好。
- **在纯规则类库里误装了 `GeWuYou.GFramework.Godot.All`**：`Godot.All` 是给最终 Godot 游戏入口工程准备的；如果你把玩法规则抽成了独立类库，规则库只需要引用 `GeWuYou.GFramework.Core.Abstractions` 或 `GeWuYou.GFramework.Gameplay.*`，这样才能零引擎跑单测。

## 下一步 {#navigation}

<NextStepCards :columns="2" :items='[{"badge":"第 1 步","title":"安装与选包","description":"用一行命令引入 GeWuYou.GFramework.Godot.All，或按需挑选最小 NuGet 包组合与分析器预设。","href":"/getting-started/installation.html"},{"badge":"第 2 步","title":"5 分钟快速开始","description":"动手跑通 Samples/MinimalGameLoop：玩家血量与波次状态、战斗事件订阅与状态机流转。","href":"/getting-started/quick-start.html"},{"badge":"Godot 实战","title":"制作 Godot 小游戏","description":"从零串起 Godot 4 场景路由、异步加载、手柄焦点与字形、设置、存档和零引擎单测。","href":"/tutorials/godot-complete-project.html"},{"badge":"v5.0 升级","title":"v5.0.0 迁移指南","description":"对照 v5.0.0 破坏性变更清单、net10.0 统一基线与 97 条统一诊断 ID 映射表平滑升级。","href":"/guides/migration-v5.html"}]' />
