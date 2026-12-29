---
title: "常见问题"
description: "围绕 GFramework 选包、目标框架、DI 边界、CQRS 与 EventBus、存档配置、Godot 4.8 主线程、源码生成器与 AI 文档的常见问题解答。"
packages:
  - "GeWuYou.GFramework"
  - "GeWuYou.GFramework.Godot"
  - "GeWuYou.GFramework.Cqrs"
  - "GeWuYou.GFramework.Analyzers"
host: "any-dotnet-or-godot"
key_apis:
  - "Architecture"
  - "AddComponent"
  - "IEventBus"
  - "ICqrsRuntime"
  - "IGameDispatcher"
difficulty: "beginner"
---

# 常见问题 {#overview}

## 选包与目标框架 {#packages}

### 项目需要哪些包？

按宿主类型从[安装与选包](./getting-started/installation.md)选取最小集合：
- **纯 C# 控制台 / 服务端 / 领域库**：`GeWuYou.GFramework.Core`（如需一次引入 Core + CQRS + Game + Game.Yaml，可直接安装聚合包 `GeWuYou.GFramework`；仅在需要 YAML 配置加载时按需安装 `GeWuYou.GFramework.Game.Yaml`）。
- **Godot 4.8 游戏**：`GeWuYou.GFramework.Godot`（自动传递 `Game` 与 `Core`），并按需选装 `GeWuYou.GFramework.Godot.Yaml`（`res://` YAML 配置加载）、`GeWuYou.GFramework.Godot.Vfx`（视觉特效、打击感编排、着色器与分层立绘）；若需要 `[GetNode]`、`[BindNodeSignal]`、`[SceneTree]`、`PoLocalizationGenerator` 或 `AutoLoads`/`InputActions`，再安装 `GeWuYou.GFramework.Godot.SourceGenerators`。
- **共享领域或模组 API 类库**：仅引用 `GeWuYou.GFramework.*.Abstractions`（`netstandard2.1`）。

### 支持哪些目标框架（TFM）？

- 全部非 Godot 运行时包（`Core`、`Cqrs`、`Game`、`Game.Yaml`、`Game.Harmony`、`Ecs.Arch`、`Gameplay.*`、`Networking`、`Networking.Steam` 与元包 `GFramework`）均多目标支持 **`net8.0;net9.0;net10.0`**。
- 全部 `*.Abstractions` 契约包面向 **`netstandard2.1`**。
- `GeWuYou.GFramework.Godot`、`GeWuYou.GFramework.Godot.Yaml`、`GeWuYou.GFramework.Godot.Vfx` 与 `GeWuYou.GFramework.Godot.Networking` 面向 **`net10.0`**（匹配 Godot 4.8 .NET）。
- 全部 `*.SourceGenerators` 与 `GeWuYou.GFramework.Analyzers` 包作为编译期 Roslyn 分析器面向 **`netstandard2.0`**。

### 运行时包会自动带入源码生成器吗？

不会。GFramework 遵循**消费项目显式安装**原则：请在声明目标类型、CQRS 处理器、Schema 或 `project.godot` 的 `.csproj` 中直接安装对应的 `GeWuYou.GFramework.*.SourceGenerators` 包。详见[源码生成器](./source-generators/index.md)。

## 架构、生命周期与 DI {#lifecycle}

### 每个服务都需要加入生命周期吗？

不需要。普通无状态或标准 DI 管理的服务直接使用 `IServiceCollection` 注册（`AddSingleton`、`AddScoped`、`AddTransient`）即可；只有需要协调启动或停机顺序的组件（实现 `IInitializable` / `IAsyncInitializable` / `IDestroyable` / `IAsyncDestroyable`）才通过 `AddComponent(...)` 显式接入。详见[应用装配与生命周期](./core/architecture.md)。

### 可以在业务服务中注入 `IArchitecture` 或 `IServiceProvider` 吗？

请勿在组合根之外这样做。通过 `IArchitecture.Services` 拉取依赖会退化为服务定位器反模式，隐藏真实依赖并影响单测；启用 `GeWuYou.GFramework.Analyzers` 时还会触发 `GF_Arch_002`。请改为通过构造函数显式注入所需接口。

### 不使用 Godot 可以运行 GFramework 吗？

完全可以。除 Godot 集成包（`GFramework.Godot`、`GFramework.Godot.Yaml`、`GFramework.Godot.Vfx` 与 `GFramework.Godot.Networking`）之外的所有模块均为 100% 引擎无关的纯 C#，可直接运行在控制台应用、专用服务器或 NUnit 测试中。详见[仅使用 Core 装配](./core/architecture.md#core-only)。

## CQRS 与同步事件总线 {#messages}

### 本地事件和 CQRS 请求如何选择？

| 需求场景 | 推荐方案 | 原因 |
| --- | --- | --- |
| 状态提交后立即通知本地观察者（HUD、音效、成就） | [同步事件总线](./core/events.md)（`IEventBus`） | 轻量、无管道开销，支持优先级与传播控制。 |
| 执行带返回值、异步 I/O 或需要统一日志/校验/事务横切管道的用例 | [CQRS](./core/cqrs.md)（`ICqrsRuntime`） | 支持 `ValueTask<TResponse>`、`IAsyncEnumerable<T>`、DI 作用域与 `IPipelineBehavior<TRequest, TResponse>`。 |
| 同一模块内部的简单协作调用 | 普通 C# 方法调用 | 不要把平凡的内部调用过度包装成事件或 CQRS 消息。 |

### 为什么 `GFramework.Core` 不再自动传递 `GFramework.Cqrs`？

拆分后，仅需要基础生命周期与事件总线的 `Core` 用户无需引入 CQRS 抽象与运行时开销；需要开箱即用全家桶的项目仍可直接安装 `GeWuYou.GFramework` 聚合包（包含 `Core`、`Cqrs`、`Cqrs.Abstractions`、`Game` 与 `Game.Yaml`）。

## 存档、配置与模组 {#saves-config}

### 为什么 `SaveRepository<T>` 把准备加载（Prepare）和提交（Commit）拆成两步？

两阶段加载允许游戏在真正覆盖内存状态或磁盘文件**之前**，先检查存档版本差异、执行迁移链路，或弹窗请玩家确认（例如缺少模组或跨版本迁移）。详见[数据与版本化存档](./game/data.md)。

### 为什么 Schema 配置生成器拒绝 `oneOf`、`anyOf` 和开放 `additionalProperties`？

`YamlConfigLoader`、`SchemaConfigGenerator` 与 VS Code 配置工具共用同一套受控 JSON Schema 子集。禁用开放/多态对象形状可以确保生成确定、强类型且无反射依赖的 C# 配置类。需要变体约束时，请使用显式对象属性配合 `if` / `then` / `else`。

### 如何安全地向第三方代码模组开放契约？

建立独立的 `ModApi` 类库（目标 `netstandard2.1` 或 `net8.0`），仅引用 `GeWuYou.GFramework.Game.Abstractions` 与你的游戏公开扩展接口，避免向模组开发者暴露 `GodotSharp` 或游戏内部程序集。详见[代码模组与 Harmony](./game/code-mods.md)。

## Godot 4.8、线程与 UI {#godot-threading}

### 为什么 `await` 之后更新 Godot 节点会报线程错误？

修改 Godot 场景树（如 `AddChild`、更新 `Label.Text`、切换场景）必须在 Godot 主线程执行。在 Godot 节点、UI 视图和场景行为中请勿调用 `ConfigureAwait(false)`（`GF_Life_003` 会给出静态警告），并将后台回调通过 `IGameDispatcher` 切回主线程。详见[Godot 宿主装配](./godot/architecture.md)。

### 如何防止 Godot UI 页面订阅 `IEventBus` 或信号后产生内存泄漏？

- 妥善持有 `IEventBus.Subscribe(...)` 返回的释放句柄（或使用[挂载 Godot UI](./godot/ui.md#page-subscriptions) 中的页面订阅辅助机制），并在页面关闭/退出时释放。
- 对于 Godot 节点信号，推荐使用[`[BindNodeSignal]`](./source-generators/bind-node-signal-generator.md)，确保 `_Ready()` 中的 `__BindNodeSignals_Generated()` 与 `_ExitTree()` 中的 `__UnbindNodeSignals_Generated()` 成对调用。

### 为什么修改 `project.godot` 后必须重新构建？

`GodotProjectMetadataGenerator` 在 C# 编译期读取 `project.godot` 生成 `AutoLoads` 与 `InputActions`。在 Godot Project Settings 中新增或重命名 AutoLoad 或 InputMap 动作后，需要重新构建 C# 项目才能刷新生成成员。

## 源码生成器与 AOT {#generators-aot}

### GFramework 是否适合低反射或裁剪/AOT 导出？

核心架构优先采用编译期代码生成（`CqrsHandlerRegistryGenerator`、`SchemaConfigGenerator`、`GetNodeGenerator`、`BindNodeSignalGenerator`、`GodotProjectMetadataGenerator`）、显式强类型处理器注册（`AddCqrsHandlers`、`AddCqrsRequestHandler`、`AddCqrsNotificationHandler`、`AddCqrsStreamRequestHandler`）与零反射 `IPacketCodec<TEnvelope>`，彻底避免启动期程序集扫描和热路径反射分发。

## AI 文档与 Agent 接入 {#ai-docs}

### AI 编程助手如何高效读取 GFramework 文档？

每个发布页面都提供干净的纯 Markdown 镜像（`.md`），同时提供按领域切分的 `llms-*.txt` 汇总包（`zh-CN/llms-getting-started.txt`、`zh-CN/llms-core.txt`、`zh-CN/llms-game.txt`、`zh-CN/llms-godot.txt`、`zh-CN/llms-tooling.txt`、`zh-CN/llms-networking-ecs.txt`）与机器可读的 `llms-manifest.json`。详见[AI 辅助开发与爬取接入](./ai-docs.md)。
