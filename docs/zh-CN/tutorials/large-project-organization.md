---
title: "按功能组织游戏项目"
description: "将中大型 GFramework 与 Godot 解决方案划分为功能切片、零引擎依赖的纯 C# 核心库、显式端口与单一组合根。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Game", "GeWuYou.GFramework.Godot"]
host: "Godot 4.8 .NET (net10.0) / .NET"
key_apis: ["Architecture", "IAsyncArchitectureHost", "IServiceCollection"]
difficulty: "advanced"
---

# 按功能组织游戏项目 {#overview}

如果仅按技术分层（`Scripts/Models`、`Scripts/Systems`、`Scripts/Views`）组织中大型游戏项目，单个功能会被拆散到五六个目录中，依赖流向也极难追踪。采用**按功能切片（Feature Slice）**的目录组织，同时在纯 C# 领域代码与 Godot 适配层之间划清工程边界，既能让高内聚代码集中在一起，又能随着团队与功能扩张保持快速的单元测试反馈。

```mermaid
flowchart TD
    Root["单一组合根 (AdvancedGameArchitecture)"] --> Features["功能适配层 (Gameplay / Progress / Settings / Content / Modding / Presentation)"]
    Features --> Core["纯 C# 领域类库 (规则 / 会话策略 / 快照 / 端口接口)"]
    Features --> Engine["Godot 4.8 .NET 与 GFramework.Godot 适配"]
    Tests["单元测试工程 (NUnit)"] --> Core
```

## 推荐的解决方案目录结构

参考 `Samples/DodgeTheCreeps.Advanced` 的三工程结构：

```text
MyGame/
├── MyGame.Core/                  # 纯 C# 类库；零 Godot 与零 GFramework 引用
│   ├── Gameplay/                 # 规则、GameSession、RunSnapshot、RunUseCases、IRunBoard
│   ├── Progress/                 # IRunStore、存档迁移不变量
│   └── Settings/                 # 偏好 DTO、SettingsRules
├── MyGame.Godot/                 # Godot 4.8 .NET (net10.0) + GeWuYou.GFramework.Godot
│   ├── Composition/              # 单一 Architecture 组合根 + 分组服务聚合记录
│   ├── Gameplay/                 # DodgeWorld、DodgePlayer、GameBoardAdapter、GameSceneFactory
│   ├── Presentation/             # 菜单、HUD、GamePresentationState
│   ├── Progress/                 # SaveService（将 DodgeSaveStore / JsonSaveDocumentCodec 适配到 IRunStore）
│   ├── Settings/                 # SettingsService（适配 GodotSettings 与音频/图形设置）
│   └── Content/                  # 内容包与选择服务
└── MyGame.Tests/                 # 面向 MyGame.Core 的快速纯 C# NUnit 测试
    └── RunUseCasesTests.cs
```

## 保持大型项目可维护的四条原则

1. **收敛到唯一组合根**：仅在 `Composition/*Architecture.cs` 中访问 `IServiceCollection` 或 `IServiceProvider`；业务功能一律通过构造函数显式接收所需依赖。
2. **用小型聚合记录收纳同组依赖**：当顶层协调器（如 `GameApplication`）需要协调多个子系统时，按职责聚合成不可变记录（如 `GameRuntimeServices`、`GameFeatureServices`、`RunServices`），避免 15 参数构造函数，也避免退化为服务定位器。
3. **只在真实边界定义端口接口**：仅当纯 C# 用例需要跨越 Godot 节点、文件系统或网络边界时定义接口（如 `IRunBoard`、`IRunStore`），不要为每个内部类机械创建接口。
4. **用自动化测试守卫依赖方向**：在 `MyGame.Tests` 中保留基于 `Assembly.GetReferencedAssemblies()` 的断言测试，防止在赶进度时误把 `Godot*` 或 `GFramework*` 引用带入纯领域库。

## 验证

参考并运行仓库中的 `Samples/DodgeTheCreeps.Advanced` 单元测试验证这套结构：

```bash
dotnet test Samples/DodgeTheCreeps.Advanced.Tests -c Release
```

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "组织进阶 Godot 项目", "description": "逐段阅读 RunUseCases 与 AdvancedGameArchitecture 的完整实现。", "href": "/tutorials/godot-advanced-project", "badge": "完整示例" },
  { "title": "组织依赖最佳实践", "description": "对比不同项目规模下的装配模式与依赖边界选择。", "href": "/best-practices/architecture-patterns", "badge": "最佳实践" },
  { "title": "测试游戏规则与用例", "description": "学习如何测试纯 Core 用例并守卫程序集依赖方向。", "href": "/tutorials/unit-testing", "badge": "测试" }
]' />
