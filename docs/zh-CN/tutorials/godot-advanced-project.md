---
title: "组织进阶 Godot 项目"
description: "将纯 C# 游戏规则与应用用例从 Godot 适配层分离，在单一组合根完成装配，并脱离引擎执行单元测试。"
packages: ["GeWuYou.GFramework.Godot", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Core"]
host: "Godot 4.8 .NET (net10.0) / .NET"
key_apis: ["Architecture", "IAsyncArchitectureHost", "IServiceCollection", "UiService", "SceneRouter", "PauseStackManager", "GodotFileStorage"]
difficulty: "advanced"
---

# 组织进阶 Godot 项目 {#overview}

当项目规模超出单个原型后，把领域规则、存档策略和 Godot `Node` 代码混写在一起会让回归测试成本急剧上升——每次验证都要启动引擎。`Samples/DodgeTheCreeps.Advanced` 展示了如何将纯 C# 规则与用例抽离到引擎无关的类库（`DodgeTheCreeps.Advanced.Core`），用 NUnit 在毫秒级完成测试，并把全部 Godot 适配与容器装配收敛到单一组合根。

```mermaid
flowchart LR
    GodotProj["DodgeTheCreeps.Advanced (Godot 4.8 + GFramework)"] --> CoreProj["DodgeTheCreeps.Advanced.Core (纯 C# 规则与端口)"]
    TestsProj["DodgeTheCreeps.Advanced.Tests (NUnit 单元测试)"] --> CoreProj
```

## 前置条件与目标

- **前置条件**：安装 Godot 4.8 .NET（`net10.0`）与仓库指定的 .NET SDK。
- **学习目标**：构建并运行多工程示例，理解 `RunUseCases` 如何在零引擎依赖下通过 `IRunBoard` 与 `IRunStore` 协调流程，同时运行纯 C# 单测与 Godot 无头自检。

## 运行示例 {#run}

在仓库根目录先准备模组程序集，再构建、导入并启动 Godot 工程：

```bash
bash scripts/prepare-dodge-advanced-mods.sh
dotnet build Samples/DodgeTheCreeps.Advanced/DodgeTheCreeps.Advanced.csproj -c Debug
godot --headless --editor --path Samples/DodgeTheCreeps.Advanced --import
godot --path Samples/DodgeTheCreeps.Advanced
```

## 组织功能 {#features}

按依赖方向划分工程，并在各工程内部按功能域组织代码（`Gameplay`、`Progress`、`Settings`、`Content`、`Modding`、`Presentation`、`Composition`）：

| 工程 | 职责 | 外部依赖 |
| --- | --- | --- |
| `DodgeTheCreeps.Advanced.Core` | 游戏规则（`RunRules`、`SettingsRules`）、会话策略（`GameSession`）、快照（`RunSnapshot`）与端口（`IRunBoard`、`IRunStore`） | **无** — 零 Godot 与零 GFramework 引用（由 `CoreHasNoEngineOrFrameworkReferences` 单测强制守卫） |
| `DodgeTheCreeps.Advanced` | 组合根（`AdvancedGameArchitecture`）、原生 UI/场景适配（`GameBoardAdapter`、`DodgeMenus`）、存档（`SaveService`）、设置（`SettingsService`）与内容/模组适配 | `GeWuYou.GFramework.Godot`、`GodotSharp` |
| `DodgeTheCreeps.Advanced.Tests` | 快速纯 C# NUnit 单元测试，覆盖串行化、保存失败、死亡退役与数值校验 | NUnit + `DodgeTheCreeps.Advanced.Core` |

`RunUseCases` 用单个 `SemaphoreSlim` 串行化局面与存档变更、校验局次代际（`Generation`）与快照不变量，并把交互式 UI 确认窗留在锁外以避免死锁：

<<< ../../../Samples/DodgeTheCreeps.Advanced.Core/Gameplay/RunUseCases.cs{csharp}

## 组合依赖 {#composition}

`AdvancedGameArchitecture` 是**唯一**接触 `IServiceCollection` 和 `IServiceProvider` 的位置。每个业务服务通过构造函数接收显式依赖，启动预载通过带顺序号的组件（`order: -100`）完成，退出时先在 `OnStoppingAsync` 停止应用服务再在 `OnStoppedAsync` 回收原生视图：

<<< ../../../Samples/DodgeTheCreeps.Advanced/Composition/AdvancedGameArchitecture.cs#advanced-composition{csharp}

::: tip 把容器访问挡在业务代码之外
只要每个服务通过构造函数显式声明所需接口（例如 `RunUseCases(GameSession, IRunBoard, IRunStore)`），单元测试就能直接实例化任意功能，无需初始化 DI 容器或启动 Godot 场景树。
:::

## 复核行为 {#verify}

运行纯 C# 单元测试套件（覆盖用例、异常分支与零引擎依赖守卫）：

```bash
dotnet test Samples/DodgeTheCreeps.Advanced.Tests -c Release
```

再运行原生无头自检，并使用首轮输出的标识执行 `--smoke-continue=<id>` 复核跨进程继续：

```bash
godot --headless --path Samples/DodgeTheCreeps.Advanced -- --smoke
```

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "测试游戏规则与用例", "description": "了解 RunUseCasesTests 中的测试替身设计与断言技巧。", "href": "/tutorials/unit-testing", "badge": "测试" },
  { "title": "按功能组织游戏项目", "description": "梳理功能切片目录结构、端口边界与组合根约定。", "href": "/tutorials/large-project-organization", "badge": "架构" },
  { "title": "组织依赖最佳实践", "description": "对比不同项目规模下的依赖组织权衡。", "href": "/best-practices/architecture-patterns", "badge": "最佳实践" }
]' />
