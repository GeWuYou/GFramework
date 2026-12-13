---
title: "扩展已有游戏"
description: "在演进现有 GFramework 游戏时，按场景选择 CQRS 管道、集中不可变状态存储、内容包或代码模组扩展能力。"
packages: ["GeWuYou.GFramework.Core", "GeWuYou.GFramework.Cqrs", "GeWuYou.GFramework.Game"]
host: ".NET 8 / 9 / 10（宿主无关）与 Godot 4.8 .NET"
key_apis: ["ICqrsRuntime", "AddScopedCqrsRuntime", "AddCqrsPipelineBehavior", "StoreBuilder", "IStore", "SaveMigrationGraph"]
difficulty: "advanced"
---

# 扩展已有游戏 {#overview}

为已经可运行的游戏增加新机制、统一横切关注点、支持多视图共享状态或开放玩家自制 DLC 与模组，并不需要推翻重写。先识别现有用例中真实存在的痛点，再引入与之匹配的单个 GFramework 能力即可。

## 扩展能力选型表

| 现有项目中的痛点 | 推荐能力 | 解决的问题 |
| --- | --- | --- |
| 多条命令/查询重复编写日志、追踪、鉴权或请求级作用域逻辑 | [CQRS 管道](../core/cqrs.md)（`GeWuYou.GFramework.Cqrs`） | 用 `IPipelineBehavior<TRequest, TResponse>` 统一包装源生成处理器，避免业务用例膨胀 |
| 多个 HUD 面板、菜单与音效需要响应同一份派生状态 | [集中状态管理](../core/state-management.md)（`StoreBuilder` / `IStore`） | 用不可变快照、纯 Reducer 与选择器订阅替代分散的可变字段 |
| 策划或玩家希望无需重新编译即可新增关卡、敌人与素材 | [内容包](../game/content-packs.md)（`GeWuYou.GFramework.Game`） | 用稳定 ID、清单校验与存档兼容检查管理外部数据与资产 |
| 模组作者需要用 C# 自定义计分或玩法扩展钩子 | [代码模组](../game/code-mods.md) | 将第三方 DLL 隔离在最小化 Mod API 契约与显式玩家授权之后 |

## 模式一：用 CQRS 管道统一作用域与横切逻辑

当项目中出现大量重复的请求校验、结构化日志或请求级资源作用域时，引入 `GeWuYou.GFramework.Cqrs` 并登记开放泛型管道行为（如 `LoggingBehavior<,>`、`ScopeBehavior<,>`）。`Samples/CqrsPipelineDemo/Program.cs` 展示了结合源码生成注册的完整作用域管道：

```csharp
using GFramework.Cqrs;
using GFramework.Cqrs.Abstractions.Cqrs;
using GFramework.Cqrs.Cqrs.Behaviors;
using Microsoft.Extensions.DependencyInjection;

var services = new ServiceCollection();
services.AddScopedCqrsRuntime();
services.AddScoped<RequestScope>();
services.AddCqrsHandlers(GFramework.Generated.Cqrs.CqrsRegistration.CreateRegistry());
services.AddCqrsPipelineBehavior(typeof(LoggingBehavior<,>));
services.AddCqrsPipelineBehavior(typeof(ScopeBehavior<,>), ServiceLifetime.Scoped);
```

在仓库根目录运行示例以验证源生成处理器与作用域自动释放：

```bash
dotnet run --project Samples/CqrsPipelineDemo/CqrsPipelineDemo.csproj -c Release
```

## 模式二：向多个视图共享不可变快照

当多个界面（例如背包界面、快捷栏 HUD 与合成面板）需要共同订阅同一批派生状态时，通过 `StoreBuilder` 与纯 `IReducer` 构建 `Store`，让各视图按需订阅 `IStateSelector` 切片，而不是相互轮询或直接持有彼此引用。临时动画进度和局部输入焦点仍保留在各自 Godot `Control` 内，仅把跨视图共享的应用状态放进 `Store`。

## 模式三：为 DLC 与模组设计稳定的内容标识

在开放[内容包](../game/content-packs.md)或[代码模组](../game/code-mods.md)入口前（可参考 `Samples/DodgeTheCreeps` 与 `Samples/DodgeTheCreeps.Advanced`）：
1. **定义稳定的命名空间 ID**（例如 `"base:yard"`、`"pack:arena_moon"`），让所有存档引用的数据记录与目录路径解耦。
2. **显式处理内容缺失与存档恢复**：当玩家禁用某份存档引用的扩展包时，通过 `PrepareLoadAsync` 与原字节备份弹出恢复确认，而非在恢复世界时直接崩溃。
3. **显式授权第三方代码模组**：加载外部 DLL 前必须经过玩家确认，并将共享 Mod API 工程（如 `Samples/DodgeTheCreeps.ModApi`）保持精简且版本化。

::: tip 渐进式演进
每次只围绕一条具体业务竖切（如一个对话框流程、一块共享状态或一种内容记录）引入新能力，确认测试全部通过后再视需要推广，避免一次性大规模重构。
:::

## 下一步

<NextStepCards :columns="2" :items='[
  { "title": "CQRS 管道", "description": "配置源码生成处理器、通知与管道行为。", "href": "/core/cqrs", "badge": "CQRS" },
  { "title": "集中状态管理", "description": "使用 StoreBuilder、Reducer、中间件与选择器。", "href": "/core/state-management", "badge": "状态" },
  { "title": "内容包", "description": "加载并校验外部关卡、配置记录与资产。", "href": "/game/content-packs", "badge": "DLC" },
  { "title": "按功能组织游戏项目", "description": "让新增扩展清晰落在功能目录与端口边界内。", "href": "/tutorials/large-project-organization", "badge": "架构" }
]' />
